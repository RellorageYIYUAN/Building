using UnityEngine;
using UnityEngine.EventSystems;

namespace Workshop.Round2
{
    // Press-and-hold control for "看修复前". Only the pointer that started the comparison may end it by leaving or lifting;
    // cancel, deselect, disable and lost application focus always restore the repaired view.
    public sealed class R2HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler,
        IDeselectHandler, ICancelHandler
    {
        [SerializeField] R2Flow flow;
        const int NoPointer = int.MinValue;
        int heldPointer = NoPointer;

        public bool IsHolding => heldPointer != NoPointer;

        public void Configure(R2Flow owner) => flow = owner ? owner : GetComponentInParent<R2Flow>();

        void Awake()
        {
            if (!flow) flow = GetComponentInParent<R2Flow>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!flow) return;
            int pointerId = eventData != null ? eventData.pointerId : 0;
            if (heldPointer != NoPointer)
            {
                // A second finger or tracked hand down on the same control while the owner still holds changes nothing.
                if (flow.IsCompareHeld) return;
                // Focus loss or a pause already released the sample while the old pointer was down; a fresh press starts again.
                heldPointer = NoPointer;
            }
            flow.PressCompareHold();
            if (flow.IsCompareHeld) heldPointer = pointerId;
        }

        public void OnPointerUp(PointerEventData eventData) => ReleaseFrom(eventData != null ? eventData.pointerId : int.MinValue);
        public void OnPointerExit(PointerEventData eventData) => ReleaseFrom(eventData != null ? eventData.pointerId : int.MinValue);
        public void OnDeselect(BaseEventData eventData) => Release();
        public void OnCancel(BaseEventData eventData) => Release();

        void OnDisable() => Release();

        // Lift or exit of any other pointer is ignored while the owning pointer is still holding.
        void ReleaseFrom(int pointerId)
        {
            if (heldPointer == NoPointer || heldPointer != pointerId) return;
            Release();
        }

        void Release()
        {
            if (heldPointer == NoPointer) return;
            heldPointer = NoPointer;
            if (flow) flow.ReleaseCompareHold();
        }
    }
}
