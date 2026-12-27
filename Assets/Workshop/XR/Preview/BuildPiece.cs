using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Workshop.Integration.Preview
{
    public enum PartKind { Base, Pillar, Frame, Bracket, Roof, Ridge }

    [DisallowMultipleComponent]
    public sealed class BuildPiece : MonoBehaviour, IXRSelectFilter
    {
        [SerializeField] string pieceId;
        [SerializeField] PartKind kind;
        [SerializeField] XRGrabInteractable grab;
        [SerializeField] Transform home;

        public string Id => pieceId;
        public PartKind Kind => kind;
        public XRGrabInteractable Grab => grab;
        public Transform Home => home;
        internal BuildManager Manager { get; set; }
        internal BuildSocket Seat { get; set; }
        double lastReturnTick = -1;

        public void Configure(string pieceId, PartKind kind, XRGrabInteractable grab, Transform home)
        {
            this.pieceId = pieceId;
            this.kind = kind;
            this.grab = grab;
            this.home = home;
        }

        void OnEnable()
        {
            if (grab) grab.selectFilters.Add(this);
        }

        void OnDisable()
        {
            if (grab) grab.selectFilters.Remove(this);
        }

        public bool canProcess => isActiveAndEnabled;

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            // Trigger contacts can still refer to the previous position until the next physics tick.
            if (lastReturnTick == Time.fixedTimeAsDouble) return false;
            if (Seat) return ReferenceEquals(interactor, Seat.Socket);
            return !grab.isSelected || grab.IsSelected(interactor);
        }

        internal void ReturnHome()
        {
            lastReturnTick = Time.fixedTimeAsDouble;
            if (grab.isSelected) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            Seat = null;
            var body = grab.GetComponent<Rigidbody>();
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            // Drop restores the parent and XRI can still apply a queued target in this frame.
            grab.SetTargetPose(new Pose(home.position, home.rotation));
            transform.SetPositionAndRotation(home.position, home.rotation);
            body.position = home.position;
            body.rotation = home.rotation;
        }
    }
}
