using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Workshop.Assembly
{
    [DisallowMultipleComponent]
    public sealed class BuildSocket : MonoBehaviour, IXRSelectFilter, IXRHoverFilter
    {
        [SerializeField] string slotId;
        [SerializeField] PartKind kind;
        [SerializeField] XRSocketInteractor socket;
        [SerializeField] GameObject hint;

        public string Id => slotId;
        public PartKind Kind => kind;
        public XRSocketInteractor Socket => socket;
        public GameObject Hint => hint;
        internal BuildManager Manager { get; set; }
        internal BuildPiece Occupant => Manager ? Manager.OccupantOf(this) : null;

        public void Configure(string slotId, PartKind kind, XRSocketInteractor socket, GameObject hint)
        {
            this.slotId = slotId;
            this.kind = kind;
            this.socket = socket;
            this.hint = hint;
        }

        void OnEnable()
        {
            if (!socket) return;
            socket.selectFilters.Add(this);
            socket.hoverFilters.Add(this);
            socket.selectEntered.AddListener(Placed);
            socket.hoverEntered.AddListener(HoverChanged);
            socket.hoverExited.AddListener(HoverChanged);
        }

        void OnDisable()
        {
            if (!socket) return;
            socket.selectFilters.Remove(this);
            socket.hoverFilters.Remove(this);
            socket.selectEntered.RemoveListener(Placed);
            socket.hoverEntered.RemoveListener(HoverChanged);
            socket.hoverExited.RemoveListener(HoverChanged);
        }

        public bool canProcess => isActiveAndEnabled;

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
            => Accepts(interactable);

        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
            => Accepts(interactable);

        bool Accepts(IXRInteractable target)
        {
            // XRI rechecks both hover and selection. Preserve the seated pair and its grab transformer.
            if (!Manager || Manager.Resetting) return false;
            if (Occupant) return ReferenceEquals(Occupant.Grab, target);
            return Manager && target is XRGrabInteractable grab && grab.TryGetComponent(out BuildPiece piece)
                && piece.Manager == Manager && Manager.CanPlace(slotId, piece.Id);
        }

        void Placed(SelectEnterEventArgs args)
        {
            if (Manager && ReferenceEquals(args.interactorObject, socket) &&
                args.interactableObject is XRGrabInteractable grab &&
                grab.TryGetComponent(out BuildPiece piece) && piece.Manager == Manager)
                Manager.OnPlaced(slotId, piece.Id);
        }

        void HoverChanged(BaseInteractionEventArgs args)
        {
            if (Manager) Manager.RefreshHint(this);
        }
    }
}
