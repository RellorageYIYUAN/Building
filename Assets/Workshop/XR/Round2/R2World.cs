using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Workshop.Integration;
#if WORKSHOP_USE_C
using Workshop.Assembly;
#else
using Workshop.Integration.Preview;
#endif

namespace Workshop.Round2
{
    public enum R2Area { Court, Gate, Hall }
    public enum R2Desk { Normal, Study, Compare, RaceView, Covered }
    public enum R2Station { Study, Inspection, Difference }

    // Single source for the panel. Never listen to a socket or count an action here.
    [DisallowMultipleComponent]
    public sealed class R2World : MonoBehaviour
    {
        [SerializeField] WorkshopAssembly assembly;
        [SerializeField] R2Exhibits exhibits;
        [SerializeField] R2Travel travel;
        [SerializeField] R2Lighting lighting;
        [SerializeField] XRGrabInteractable[] pieces;

        public event Action<R2Area> Arrived;
        public event Action<R2Area> TravelFailed;
        public event Action<bool> GatePassable;
        public event Action<R2Station, string> Selected;
        public event Action<int, int, int, int> ProgressChanged;
        public event Action<float> Completed;
        public event Action ResetPerformed;

        BuildManager source;
        bool[] wasEnabled;
        bool race, building, ordinaryComplete, inReset;
        R2Desk desk;
        R2DeskSwap swap;
        public R2Area Area => travel ? travel.Area : R2Area.Court;
        public bool GateOpen => travel && travel.GateOpen;
        public bool TravelBusy => travel && travel.TravelBusy;

        public void Configure(WorkshopAssembly owner, R2Exhibits models, R2Travel routes, R2Lighting sun)
        {
            assembly = owner;
            exhibits = models;
            travel = routes;
            lighting = sun;
            pieces = owner.GetComponentsInChildren<XRGrabInteractable>(true);
        }

        void OnEnable()
        {
            swap = GetComponent<R2DeskSwap>();
            if (!assembly || !assembly.Manager || !exhibits || !travel || !lighting)
            {
                Debug.LogError("Regenerate Workshop to bind the Round 2 world.", this);
                return;
            }
            source = assembly.Manager;
            source.ProgressChanged += ForwardProgress;
            source.Completed += Finish;
            source.ResetPerformed += ResetRound;
            exhibits.Selected += Select;
            travel.Arrived += Landed;
            travel.TravelFailed += Failed;
            travel.GatePassable += Passable;
        }

        void OnDisable()
        {
            if (source)
            {
                source.ProgressChanged -= ForwardProgress;
                source.Completed -= Finish;
                source.ResetPerformed -= ResetRound;
            }
            if (exhibits) exhibits.Selected -= Select;
            if (travel)
            {
                travel.Arrived -= Landed;
                travel.TravelFailed -= Failed;
                travel.GatePassable -= Passable;
            }
            RestoreGrabs();
            if (swap) swap.RestoreNow();
            source = null;
        }

        void ForwardProgress(int step, int placed, int required, int total)
        {
            building = total < 9;
            if (total == 0 && !race && desk != R2Desk.Normal) SetDesk(R2Desk.Normal);
            if (total == 0 && swap) swap.RestoreNow();
            ProgressChanged?.Invoke(step, placed, required, total);
        }

        void Finish(float elapsed)
        {
            building = false;
            ordinaryComplete = !race;
            Completed?.Invoke(elapsed);
        }

        void ResetRound()
        {
            inReset = true;
            try
            {
                ordinaryComplete = building = race = false;
                SetDesk(R2Desk.Normal);
                if (swap) swap.RestoreNow();
                lighting.Apply(.5f);
                if (travel.Busy || Area != R2Area.Court) travel.ReturnWhenReady();
                // C can enter RaceView synchronously. Do not undo that choice after the callback.
                ResetPerformed?.Invoke();
            }
            finally { inReset = false; }
        }

        public void SetDesk(R2Desk mode)
        {
            if (mode != R2Desk.Normal && (Area != R2Area.Court || travel.Busy || building)) return;
            if (mode == R2Desk.RaceView)
            {
                if (ordinaryComplete || wasEnabled != null) return;
                wasEnabled = new bool[pieces.Length];
                for (int i = 0; i < pieces.Length; i++)
                {
                    wasEnabled[i] = pieces[i].enabled;
                    pieces[i].enabled = false;
                }
                lighting.Apply(.5f);
            }
            else RestoreGrabs();
            desk = mode;
            exhibits.SetDesk(mode);
            if (swap) swap.SetDesk(mode);
        }

        void RestoreGrabs()
        {
            if (wasEnabled == null) return;
            for (int i = 0; i < pieces.Length; i++)
                if (pieces[i]) pieces[i].enabled = wasEnabled[i];
            wasEnabled = null;
        }

        public void SetSeparation(float value01)
        {
            if (desk == R2Desk.Study) exhibits.SetSeparation(Mathf.Clamp01(value01));
        }

        public void SetTimeOfDay(float value01)
        {
            if (desk is not (R2Desk.RaceView or R2Desk.Covered)) lighting.Apply(Mathf.Clamp01(value01));
        }

        public bool TryTravel(R2Area destination)
        {
            if (!source || (destination == R2Area.Gate && (!ordinaryComplete || desk != R2Desk.Normal))) return false;
            return travel.Request(destination);
        }

        void Passable(bool open) => GatePassable?.Invoke(open);
        void Failed(R2Area destination) => TravelFailed?.Invoke(destination);
        void Landed(R2Area destination)
        {
            if (destination == R2Area.Court) exhibits.SetInspectionFault(false);
            Arrived?.Invoke(destination);
        }

        void Select(R2Station station, string id)
        {
            if (travel.Busy) return;
            if (Area == R2Area.Hall && station == R2Station.Inspection ||
                Area == R2Area.Court && (station == R2Station.Study && desk == R2Desk.Study ||
                                        station == R2Station.Difference && desk == R2Desk.Compare))
                Selected?.Invoke(station, id);
        }

        public void SetInspectionFault(bool missingBracket)
        {
            if (!missingBracket || Area == R2Area.Hall) exhibits.SetInspectionFault(missingBracket);
        }

        public void MarkDifference(string partId)
        {
            if (desk == R2Desk.Compare) exhibits.MarkDifference(partId);
        }

        public void ResetForRace()
        {
            if (source && !inReset && Area == R2Area.Court && !travel.Busy) source.ResetBuild();
        }

        public void BeginRaceBuild()
        {
            if (!source || inReset || building || race || ordinaryComplete || desk != R2Desk.Covered) return;
            race = true;
            source.StartBuild();
        }
    }
}
