using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop.Round2.Testing
{
    // Offline stand-in for A's R2World, used only by R2RulesTest.unity. It keeps the R2 v1 contract and a small
    // deterministic imitation of the real world's guards so C's rules can be exercised without the main scene.
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class R2MockWorld : MonoBehaviour, IR2WorldPort
    {
        [SerializeField] R2Flow flow;
        [SerializeField] Camera xrCamera;
        [SerializeField] Transform courtUI, gateUI, hallUI;

        public R2Area Area { get; private set; } = R2Area.Court;
        public R2Desk Desk { get; private set; } = R2Desk.Normal;
        public float AppliedTime { get; private set; } = 0.5f;
        public float Separation { get; private set; }
        public bool FaultVisible { get; private set; }
        public bool GateOpen { get; private set; }
        public bool Busy { get; private set; }
        public bool TravelBusy => Busy;
        public bool GrabsLocked { get; private set; }
        public bool IsBuilding => building;
        public bool OrdinaryComplete => ordinaryComplete;
        public bool IsRaceRound => race;
        public int PlacedTotal { get; private set; }
        public float LastElapsed { get; private set; }
        public float NextFinishElapsed = -1f;
        public float TravelDelay = 0.12f;
        public bool FailNextTravel;
        public bool LastTravelResult { get; private set; }

        public readonly List<string> Calls = new List<string>();
        public readonly List<string> Marked = new List<string>();
        public readonly List<R2Desk> AcceptedDesk = new List<R2Desk>();
        public readonly List<float> AcceptedTimes = new List<float>();
        public readonly List<string> AcceptedMarks = new List<string>();
        public int ResetEvents { get; private set; }
        public int BeginRaceApplied { get; private set; }
        public int FaultOnCount { get; private set; }
        public int ProgressEvents { get; private set; }
        public int CompletedEvents { get; private set; }

        bool building, race, ordinaryComplete, resetting;
        float started, raceStarted, deadline;
        R2Area requested;

        public event Action<R2Area> Arrived;
        public event Action<R2Area> TravelFailed;
        public event Action<bool> GatePassable;
        public event Action<R2Station, string> Selected;
        public event Action<int, int, int, int> ProgressChanged;
        public event Action<float> Completed;
        public event Action ResetPerformed;

        void Awake()
        {
            if (flow) flow.ConfigureOffline(this, xrCamera, courtUI, gateUI, hallUI);
        }

        void Update()
        {
            if (!Busy) return;
            if (Time.unscaledTime < deadline) return;
            Busy = false;
            var destination = requested;
            if (FailNextTravel)
            {
                FailNextTravel = false;
                TravelFailed?.Invoke(destination);
                return;
            }
            Area = destination;
            if (destination == R2Area.Court)
            {
                FaultVisible = false;
                Marked.Clear();
                GateOpen = false;
            }
            else if (destination == R2Area.Gate)
            {
                GateOpen = false;
            }
            Arrived?.Invoke(destination);
        }

        // ---------- IR2WorldPort ----------
        public void SetDesk(R2Desk mode)
        {
            Calls.Add("SetDesk:" + mode);
            if (mode != R2Desk.Normal && (Area != R2Area.Court || Busy || building)) return;
            if (mode == R2Desk.RaceView)
            {
                if (ordinaryComplete || GrabsLocked) return;
                GrabsLocked = true;
                AppliedTime = 0.5f;
                AcceptedTimes.Add(0.5f);
            }
            else GrabsLocked = false;
            Desk = mode;
            Separation = 0f;             // R2Exhibits.SetDesk restores every layer pose
            Marked.Clear();
            AcceptedDesk.Add(mode);
        }

        public void SetSeparation(float value01)
        {
            Calls.Add("SetSeparation:" + value01.ToString("0.###"));
            if (Desk == R2Desk.Study) Separation = Mathf.Clamp01(value01);
        }

        public void SetTimeOfDay(float value01)
        {
            Calls.Add("SetTimeOfDay:" + value01.ToString("0.###"));
            if (Desk == R2Desk.RaceView || Desk == R2Desk.Covered) return;
            AppliedTime = Mathf.Clamp01(value01);
            AcceptedTimes.Add(AppliedTime);
        }

        public bool TryTravel(R2Area destination)
        {
            Calls.Add("TryTravel:" + destination);
            bool ok;
            if (Busy) ok = false;
            else if (destination == R2Area.Gate) ok = Area == R2Area.Court && ordinaryComplete && Desk == R2Desk.Normal && !building && !race;
            else if (destination == R2Area.Court) ok = Area != R2Area.Court;
            else ok = Area == R2Area.Gate && GateOpen;
            LastTravelResult = ok;
            if (!ok) return false;
            Busy = true;
            requested = destination;
            deadline = Time.unscaledTime + TravelDelay;
            return true;
        }

        public void SetInspectionFault(bool missingBracket)
        {
            Calls.Add("SetInspectionFault:" + missingBracket);
            if (!missingBracket || Area == R2Area.Hall)
            {
                FaultVisible = missingBracket;
                if (missingBracket) FaultOnCount++;
            }
        }

        public void MarkDifference(string partId)
        {
            Calls.Add("MarkDifference:" + partId);
            if (Desk != R2Desk.Compare || string.IsNullOrEmpty(partId)) return;
            if (!Marked.Contains(partId)) Marked.Add(partId);
            AcceptedMarks.Add(partId);
        }

        public void ResetForRace()
        {
            Calls.Add("ResetForRace");
            if (Area != R2Area.Court || Busy || resetting) return;
            ResetInternal();
        }

        public void BeginRaceBuild()
        {
            Calls.Add("BeginRaceBuild");
            if (resetting || building || race || ordinaryComplete || Desk != R2Desk.Covered || Area != R2Area.Court) return;
            race = true;
            raceStarted = Time.unscaledTime;
            building = true;
            PlacedTotal = 0;
            BeginRaceApplied++;
            RaiseProgress(1, 0, 1, 0);
        }

        // ---------- simulated first-round signals for the offline panel ----------
        public bool StartOrdinary()
        {
            Calls.Add("StartOrdinary");
            if (building || resetting || race || PlacedTotal != 0 || Area != R2Area.Court) return false;
            ordinaryComplete = false;
            building = true;
            started = Time.unscaledTime;
            RaiseProgress(1, 0, 1, 0);
            return true;
        }

        public bool PlaceNext(float forcedElapsed = -1f)
        {
            if (!building || resetting || PlacedTotal >= 9) return false;
            int n = ++PlacedTotal;
            int step, inStep, required;
            if (n == 1) { step = 2; inStep = 0; required = 4; }
            else if (n <= 4) { step = 2; inStep = n - 1; required = 4; }
            else if (n == 5) { step = 3; inStep = 0; required = 1; }
            else if (n == 6) { step = 4; inStep = 0; required = 1; }
            else if (n == 7) { step = 5; inStep = 0; required = 1; }
            else if (n == 8) { step = 6; inStep = 0; required = 1; }
            else { step = 6; inStep = 1; required = 1; }
            RaiseProgress(step, inStep, required, n);
            if (n == 9)
            {
                building = false;
                float fallback = forcedElapsed >= 0f ? forcedElapsed : NextFinishElapsed >= 0f ? NextFinishElapsed : race
                    ? Mathf.Max(0.001f, (float)(Time.unscaledTime - raceStarted)) : Mathf.Max(0.001f, (float)(Time.unscaledTime - started));
                NextFinishElapsed = -1f;
                LastElapsed = fallback;
                if (!race) ordinaryComplete = true;
                CompletedEvents++;
                Completed?.Invoke(LastElapsed);
            }
            return true;
        }

        public void FinishAt(float elapsed, int remaining)
        {
            NextFinishElapsed = elapsed;
            int guard = 0;
            while (building && guard++ < 12) PlaceNext();
        }

        public bool OrdinaryReset()
        {
            Calls.Add("OrdinaryReset");
            if (resetting) return false;
            ResetInternal();
            return true;
        }

        public bool ReplayOrdinary() => OrdinaryReset() && StartOrdinary();

        void ResetInternal()
        {
            resetting = true;
            try
            {
                ResetEvents++;
                race = building = ordinaryComplete = false;
                PlacedTotal = 0;
                LastElapsed = 0f;
                GrabsLocked = false;
                Desk = R2Desk.Normal;
                AcceptedDesk.Add(R2Desk.Normal);
                Separation = 0f;
                Marked.Clear();
                AppliedTime = 0.5f;
                AcceptedTimes.Add(0.5f);
                ResetPerformed?.Invoke();
            }
            finally { resetting = false; }
        }

        void RaiseProgress(int step, int placed, int required, int total)
        {
            ProgressEvents++;
            ProgressChanged?.Invoke(step, placed, required, total);
        }

        public void RaiseSelected(R2Station station, string id)
        {
            Calls.Add("Selected:" + station + ":" + id);
            Selected?.Invoke(station, id);
        }

        public void RaiseGate(bool open)
        {
            Calls.Add("GatePassable:" + open);
            GateOpen = open;
            GatePassable?.Invoke(open);
        }

        // Stepping onto the gated landing inside the gate; the real world reaches Hall without R2Flow calling TryTravel.
        public bool StepOnHallLanding()
        {
            Calls.Add("Landing:Hall");
            if (Area != R2Area.Gate || !GateOpen || Busy) return false;
            Area = R2Area.Hall;
            Arrived?.Invoke(R2Area.Hall);
            return true;
        }

        public void ClearLog()
        {
            Calls.Clear();
            Marked.Clear();
            AcceptedDesk.Clear();
            AcceptedTimes.Clear();
            AcceptedMarks.Clear();
        }
    }
}
