using UnityEngine;
using UnityEngine.EventSystems;

namespace Workshop.Round2
{
    // Press-and-hold control for "看修复前". Release, cancel, pointer exit or losing focus all restore the repaired view.
    public sealed class R2HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler,
        IDeselectHandler, ICancelHandler
    {
        [SerializeField] R2Flow flow;
        bool held;

        public void Configure(R2Flow owner) => flow = owner ? owner : GetComponentInParent<R2Flow>();

        void Awake()
        {
            if (!flow) flow = GetComponentInParent<R2Flow>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Flow owns the real guard. Focus loss may have released the sample while this pointer was still down,
            // so a fresh press must always be allowed to ask again instead of trusting a stale local flag.
            held = true;
            if (flow) flow.PressCompareHold();
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();
        public void OnDeselect(BaseEventData eventData) => Release();
        public void OnCancel(BaseEventData eventData) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!held) return;
            held = false;
            if (flow) flow.ReleaseCompareHold();
        }
    }
}
