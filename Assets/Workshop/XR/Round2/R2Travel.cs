using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Workshop.Round2
{
    [DisallowMultipleComponent]
    public sealed class R2Travel : MonoBehaviour
    {
        [SerializeField] TeleportationProvider provider;
        [SerializeField] GameObject courtPads, visit, hallPads;
        [SerializeField] Transform court, outside, hallUI;
        [SerializeField] R2Landing inside;
        [SerializeField] R2Gate gate;

        public R2Area Area { get; private set; }
        public bool Busy { get; private set; }
        public bool GateOpen => gate && gate.IsPassable;
        public bool TravelBusy => Busy;
        public event Action<R2Area> Arrived;
        public event Action<R2Area> TravelFailed;
        public event Action<bool> GatePassable;

        R2Area requested;
        Vector3 destination, departure;
        float deadline;
        bool returnPending;

        public void Configure(TeleportationProvider service, GameObject originalPads, Transform returnPoint,
            GameObject zone, R2Gate door, Transform gatePoint, GameObject pads, R2Landing hallEntry,
            Transform panel)
        {
            provider = service;
            courtPads = originalPads;
            court = returnPoint;
            visit = zone;
            gate = door;
            outside = gatePoint;
            hallPads = pads;
            inside = hallEntry;
            hallUI = panel;
        }

        void OnEnable()
        {
            gate.PassableChanged += GateChanged;
            RefreshTargets();
        }

        void OnDisable()
        {
            if (gate) gate.PassableChanged -= GateChanged;
            if (!Busy) return;
            // On scene unload the other roots can already be gone. Don't reactivate
            // their pads or notify a panel that is itself being destroyed.
            if (!gameObject.scene.isLoaded || !courtPads || !visit || !hallPads || !hallUI || !gate)
            {
                Busy = returnPending = false;
                return;
            }
            Finish(AtDestination());
        }

        void GateChanged(bool open)
        {
            RefreshTargets();
            GatePassable?.Invoke(open);
        }

        void RefreshTargets()
        {
            courtPads.SetActive(!Busy && Area == R2Area.Court);
            hallPads.SetActive(!Busy && Area != R2Area.Court && gate.IsPassable);
            gate.SetInteraction(!Busy && Area == R2Area.Gate);
        }

        internal bool Request(R2Area area) => area switch
        {
            R2Area.Gate when Area == R2Area.Court => Begin(area, outside.position),
            R2Area.Court when Area != R2Area.Court => Begin(area, court.position),
            R2Area.Hall when Area == R2Area.Gate => RequestPad(inside),
            _ => false
        };

        internal bool RequestPad(R2Landing pad) =>
            Area != R2Area.Court && gate.IsPassable && pad.isActiveAndEnabled &&
            pad.transform.IsChildOf(hallPads.transform) && Begin(R2Area.Hall, pad.transform.position);

        internal void ReturnWhenReady()
        {
            if (Busy) returnPending = requested != R2Area.Court;
            else Request(R2Area.Court);
        }

        bool Ready => provider && provider.isActiveAndEnabled &&
            provider.mediator && provider.mediator.isActiveAndEnabled &&
            provider.mediator.bodyTransformer && provider.mediator.bodyTransformer.isActiveAndEnabled &&
            provider.mediator.xrOrigin;

        Vector3 Feet()
        {
            var body = provider.mediator.bodyTransformer;
            return body.bodyPositionEvaluator.GetBodyGroundWorldPosition(body.xrOrigin);
        }

        static TeleportRequest Target(Vector3 point) => new()
        {
            destinationPosition = point, destinationRotation = Quaternion.identity,
            matchOrientation = MatchOrientation.None, requestTime = Time.time
        };

        bool Begin(R2Area next, Vector3 point)
        {
            if (!isActiveAndEnabled || Busy || !Ready || provider.isLocomotionActive) return false;
            departure = Feet();
            if (!provider.QueueTeleportRequest(Target(point))) return false;
            Busy = true;
            requested = next;
            destination = point;
            deadline = Time.unscaledTime + provider.delayTime + 2f;
            // Never withdraw the floor while the player still stands on it.
            if (next == R2Area.Gate) visit.SetActive(true);
            RefreshTargets();
            return true;
        }

        bool AtDestination() => Ready && (Feet() - destination).sqrMagnitude < .08f * .08f;

        void LateUpdate()
        {
            if (!Busy) return;
            // QueueTeleportRequest only stores a request. The body transformer applies it later.
            if (AtDestination() && !provider.isLocomotionActive) Finish(true);
            else if (!Ready || Time.unscaledTime > deadline) Finish(false);
        }

        void Finish(bool success)
        {
            var next = requested;
            bool changedArea = next != Area;
            Busy = false;
            if (success)
            {
                Area = next;
                if (Area == R2Area.Hall) hallUI.position = destination + new Vector3(1.46f, 1.48f, .92f);
                if (Area == R2Area.Court) gate.ResetGate();
            }
            else if (provider)
            {
                // XRI 3.7 has a single pending slot and no cancellation API. Neutralize
                // both the queued request and any deferred body step before re-enabling it.
                provider.positionTransformation.targetPosition = departure;
                provider.QueueTeleportRequest(Target(departure));
            }
            visit.SetActive(Area != R2Area.Court);
            RefreshTargets();
            bool goBack = returnPending;
            returnPending = false;
            // A step between two Hall pads must not restart C's current inspection.
            if (changedArea)
            {
                if (success) Arrived?.Invoke(next);
                else TravelFailed?.Invoke(next);
            }
            if (goBack && Area != R2Area.Court) Request(R2Area.Court);
        }
    }
}
