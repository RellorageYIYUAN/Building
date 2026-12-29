using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Workshop.Round2
{
    // Keep XRI's release/cancellation and ray hit checks. A pad and a UI request
    // share one queue, one gate check and one arrival notification.
    public sealed class R2Landing : TeleportationAnchor
    {
        [SerializeField] R2Travel travel;

        public void Configure(R2Travel owner, TeleportationProvider provider)
        {
            travel = owner;
            teleportationProvider = provider;
            teleportAnchorTransform = transform;
            matchOrientation = MatchOrientation.None;
        }

        protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit hit,
            ref TeleportRequest request)
        {
            if (isActiveAndEnabled) travel.RequestPad(this);
            return false; // R2Travel owns the enqueue. Do not submit a second request.
        }
    }
}
