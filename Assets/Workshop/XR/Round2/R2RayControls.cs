using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Workshop.Round2
{
    // The starter rig uses a separate projectile ray on the Teleport interaction layer.
    // Supplement it with straight aiming, keeping those colliders off the normal grab layer.
    [DisallowMultipleComponent]
    public sealed class R2RayControls : MonoBehaviour
    {
        [SerializeField] R2Travel travel;
        [SerializeField] TeleportationProvider provider;
        [SerializeField] BaseTeleportationInteractable[] pads;
        [SerializeField] Sprite normal, highlighted, pressed;
        [SerializeField, Range(.03f, .25f)] float metersPerTick = .12f;

        XROrigin origin;
        NearFarInteractor[] hands;
        SpriteRenderer[] marks;
        readonly RaycastHit[] occluders = new RaycastHit[24];

#if UNITY_EDITOR
        public void Configure(R2Travel routes, TeleportationProvider service, Transform court, Transform hall)
        {
            travel = routes;
            provider = service;
            var yard = court.GetComponentsInChildren<TeleportationArea>(true);
            var inside = hall.GetComponentsInChildren<R2Landing>(true);
            pads = new BaseTeleportationInteractable[yard.Length + inside.Length];
            yard.CopyTo(pads, 0);
            inside.CopyTo(pads, yard.Length);
            normal = Icon("Normal");
            highlighted = Icon("Highlighted");
            pressed = Icon("Pressed");

            static Sprite Icon(string state)
            {
                string path = "Assets/Workshop/Art/UI/Floor_" + state + ".png";
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!asset) throw new System.InvalidOperationException("Missing footprint sprite " + path);
                return asset;
            }
        }
#endif

        static float Radius(BaseTeleportationInteractable pad) => pad is R2Landing ? .46f : .38f;

        void Start()
        {
            origin = provider.mediator.xrOrigin;
            hands = origin.GetComponentsInChildren<NearFarInteractor>(true);
            marks = new SpriteRenderer[pads.Length];
            for (int i = 0; i < pads.Length; ++i)
            {
                var pad = pads[i];
                // The original pad is a very flat cylinder. Put the decal in world
                // units so its visible edge and the straight ray tolerance match.
                var mark = new GameObject("Footprints").AddComponent<SpriteRenderer>();
                mark.sprite = normal;
                mark.transform.SetPositionAndRotation(pad.transform.position + Vector3.up * .012f,
                    pad.transform.rotation * Quaternion.Euler(90, 0, 0));
                mark.transform.localScale = Vector3.one * (2f * Radius(pad) / normal.bounds.size.x);
                mark.transform.SetParent(pad.transform, true);
                marks[i] = mark;
            }
        }

        void OnDisable()
        {
            if (marks == null) return;
            foreach (var mark in marks)
                if (mark) mark.sprite = normal;
        }

        void LateUpdate()
        {
            if (!travel || !travel.isActiveAndEnabled || travel.Busy) return;
            var simulator = XRInteractionSimulator.instance;
            bool holding = false;
            foreach (var hand in hands)
                if (hand.isActiveAndEnabled && hand.hasSelection) holding = true;

            if (holding && simulator && simulator.isActiveAndEnabled && Mouse.current != null)
                AdjustDistance(simulator);

            // Evaluate after XRI and the UI module. A grip, a UI control or a
            // dedicated teleport ray must never also start a straight-ray trip.
            int hovered = 0;
            int selected = -1;
            if (!holding)
            {
                foreach (var hand in hands)
                {
                    if (!hand.isActiveAndEnabled || !hand.enableFarCasting || hand.hasHover ||
                        hand.TryGetCurrentUIRaycastResult(out _)) continue;
                    var cast = hand.curveOrigin;
                    var ray = new Ray(cast.position, cast.forward);
                    bool mouse = simulator && simulator.isActiveAndEnabled && simulator.pointAndClickActive &&
                        Mouse.current != null && Manipulating(simulator, hand);
                    bool grip = hand.selectInput.ReadWasPerformedThisFrame();
                    bool trigger = hand.uiPressInput.ReadWasPerformedThisFrame();
                    if (mouse && !simulator.toggleMouseInput.ReadIsPerformed())
                    {
                        // Point and Click maps a world click to grip and UI to trigger.
                        // Avoid stabilization lag when clicking a new position.
                        bool click = Mouse.current.leftButton.isPressed;
                        if (click && !grip) trigger = false;
                        if (click || (!grip && !trigger))
                            ray = origin.Camera.ScreenPointToRay(Mouse.current.position.ReadValue());
                    }
                    int index = Target(ray);
                    if (index < 0) continue;
                    hovered |= 1 << index;
                    if (trigger || grip) selected = index;
                }
            }
            for (int i = 0; i < pads.Length; ++i)
            {
                var icon = selected == i || pads[i].isSelected ? pressed :
                    (hovered & (1 << i)) != 0 || pads[i].isHovered ? highlighted : normal;
                if (marks[i].sprite != icon) marks[i].sprite = icon;
            }
            if (selected < 0) return;
            if (pads[selected] is R2Landing landing) travel.RequestPad(landing);
            else travel.RequestCourtPad(pads[selected].transform);
        }

        int Target(Ray ray)
        {
            if (ray.direction.y >= -.001f) return -1;
            for (int i = 0; i < pads.Length; ++i)
            {
                var pad = pads[i];
                if (!pad.isActiveAndEnabled) continue;
                var center = pad.transform.position;
                float distance = (center.y + .012f - ray.origin.y) / ray.direction.y;
                if (distance <= 0f) continue;
                var delta = ray.GetPoint(distance) - center;
                float radius = Radius(pad);
                if (delta.x * delta.x + delta.z * delta.z > radius * radius) continue;
                // A wall or table in front of the footprint blocks it. The player's
                // own body and non-solid socket volumes do not.
                int count = Physics.RaycastNonAlloc(ray, occluders, distance - .01f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (count == occluders.Length) return -1;
                for (int n = 0; n < count; ++n)
                    if (!occluders[n].transform.IsChildOf(origin.transform)) return -1;
                return i;
            }
            return -1;
        }

        static bool Manipulating(XRInteractionSimulator simulator, NearFarInteractor hand) =>
            hand.handedness == InteractorHandedness.Left
                ? simulator.currentState.manipulatingLeftController
                : simulator.currentState.manipulatingRightController;

        void AdjustDistance(XRInteractionSimulator simulator)
        {
            // Preserve the simulator's own mouse-look/translation shortcut.
            if (simulator.toggleMouseInput.ReadIsPerformed()) return;
            float ticks = Mouse.current.scroll.y.ReadValue();
            if (Mathf.Abs(ticks) < .001f) return;
            if (Mathf.Abs(ticks) >= 120f) ticks /= 120f;
            NearFarInteractor chosen = null;
            foreach (var hand in hands)
            {
                if (!hand.isActiveAndEnabled || hand.firstInteractableSelected is not XRGrabInteractable ||
                    !hand.interactionAttachController.hasOffset) continue;
                chosen = hand;
                if (Manipulating(simulator, hand)) break;
            }
            if (!chosen) return;
            // Drive XRI's own attach offset, retaining the hit direction, rotation,
            // dynamic grasp point and normal release / socket handoff.
            var controller = chosen.interactionAttachController;
            var offset = controller.GetOrCreateAnchorTransform().localPosition;
            float distance = offset.magnitude;
            float target = Mathf.Clamp(distance + Mathf.Clamp(ticks, -6f, 6f) * metersPerTick, .24f, 5f);
            if ((target - distance) * ticks > 0f)
                controller.ApplyLocalPositionOffset(offset.normalized * (target - distance));
        }
    }
}
