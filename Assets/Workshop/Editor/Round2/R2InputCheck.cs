using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using Workshop.Round2;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    // Batch simulator: supply a repeatable aim and contact trajectory. XRI decides
    // which button, slider or object receives the real trigger / grip transitions.
    internal static class R2InputCheck
    {
        static T Field<T>(MonoBehaviour flow, string key) where T : Component
        {
            using var data = new SerializedObject(flow);
            var field = data.FindProperty(key);
            Require(field != null, "Missing panel binding " + key);
            if (field.isArray) field = field.GetArrayElementAtIndex(0);
            var value = field.objectReferenceValue as T;
            Require(value, "Empty panel binding " + key);
            return value;
        }

        internal static Task Press(MonoBehaviour flow, string key)
        {
            var button = Field<Button>(flow, key);
            Require(button.isActiveAndEnabled && button.IsInteractable(), "Inactive panel control " + key);
            return Trigger(button, key);
        }

        internal static async Task StartVisit(MonoBehaviour flow, R2World world)
        {
            var replay = WorkshopPlayCheck.ActiveButton("Replay");
            await Press(flow, "resultEnterHall");
            Require(world.TravelBusy && world.Area == R2Area.Court, "Missed the delayed departure window.");

            // A tracked double click must not reach Replay. A callback already queued on
            // another pointer must also be harmless even if it bypasses ray filtering.
            await Trigger(replay, "Replay", blocked: true);
            Require(world.TravelBusy && (bool)flow.GetType().GetProperty("BlocksBaseInput").GetValue(flow),
                "Base input unlocked before arrival.");
            replay.onClick.Invoke();
            replay.onClick.Invoke();
            Require(world.TravelBusy && !world.TryTravel(R2Area.Gate), "Duplicate request accepted.");
        }

        internal static void CheckReplayAvailable()
        {
            var replay = WorkshopPlayCheck.ActiveButton("Replay");
            Require(replay.targetGraphic.raycastTarget &&
                replay.GetComponentsInParent<CanvasGroup>().All(group => group.blocksRaycasts),
                "Replay raycasts still blocked on the result screen.");
        }

        internal static string GateInstruction(MonoBehaviour flow)
        {
            var label = Field<Text>(flow, "gateInstruction");
            Require(label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(label.text), "Missing gate instruction.");
            return label.text;
        }

        static async Task Trigger(Button button, string key, bool blocked = false)
        {
            var hand = Camera.main.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>()
                .GetComponentsInChildren<NearFarInteractor>().Single(h => h.handedness == InteractorHandedness.Left);
            var caster = (CurveInteractionCaster)hand.farInteractionCaster;
            var old = caster.castOrigin;
            bool stable = caster.enableStabilization;
            var aim = new GameObject("Panel aim").transform;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int count = 0;
            void Count() => ++count;
            button.onClick.AddListener(Count);
            try
            {
                Canvas.ForceUpdateCanvases();
                aim.position = Camera.main.transform.position;
                aim.LookAt(button.transform);
                caster.enableStabilization = false;
                caster.castOrigin = aim;
                await Keys(keyboard);
                hand.TryGetCurrentUIRaycastResult(out var hit);
                for (int i = 0; i < (blocked ? 2 : 1); i++)
                {
                    await Keys(keyboard, Key.LeftShift, Key.T);
                    await Keys(keyboard);
                }
                Require(count == (blocked ? 0 : 1), $"Tracked {key} clicks={count}, hit={hit.gameObject}.");
                Debug.Log(blocked ? "[R2] REPLAY_BLOCKED attempts=2 clicks=0" : "[R2] BUTTON_PASS " + key);
            }
            finally
            {
                button.onClick.RemoveListener(Count);
                caster.castOrigin = old;
                caster.enableStabilization = stable;
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(aim.gameObject);
            }
        }

        internal static async Task Controls(Transform extension, NearFarInteractor[] hands, MonoBehaviour flow,
            bool time = false)
        {
            var panel = extension.GetComponentInChildren<R2TestPanel>();
            if ((!panel && !flow) || !Application.isBatchMode) return;
            var button = flow ? Field<Button>(flow, "openingStudy") :
                panel.GetComponentsInChildren<Button>().Single(b => b.name == "Study");
            var slider = flow ? Field<Slider>(flow, time ? "timeSlider" : "studySlider") :
                panel.GetComponentsInChildren<Slider>().Single(s => s.name == (time ? "Time" : "Separation"));
            var hand = hands.Single(h => h.handedness == InteractorHandedness.Left);
            var caster = (CurveInteractionCaster)hand.farInteractionCaster;
            var old = caster.castOrigin;
            bool stable = caster.enableStabilization;
            var aim = new GameObject("Tracked aim").transform;
            aim.position = hand.curveOrigin.position;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                caster.enableStabilization = false;
                caster.castOrigin = aim;
                var study = extension.Find("Desk/Study");
                if (!time)
                {
                    aim.LookAt(button.transform);
                    await Keys(keyboard);
                    await Keys(keyboard, Key.LeftShift, Key.T);
                    await Keys(keyboard);
                    Require(study.gameObject.activeInHierarchy, "Tracked Study button missed.");
                }
                aim.LookAt(slider.handleRect);
                await Keys(keyboard);
                await Keys(keyboard, Key.LeftShift, Key.T);
                var track = (RectTransform)slider.handleRect.parent;
                for (int i = 1; i <= 12; i++)
                {
                    aim.LookAt(track.TransformPoint(new Vector3(track.rect.xMin + track.rect.width * i * .075f, 0, 0)));
                    await Awaitable.NextFrameAsync();
                }
                await Frames(5);
                await Keys(keyboard);
                Require(slider.value > .75f && (time || study.Find("Ridge_01").localPosition.y > .58f) &&
                    !hand.hasSelection, $"Tracked slider={slider.value}, grabbed={hand.hasSelection}.");
                Debug.Log($"[R2] SLIDER_PASS {(flow ? "R2Panel" : "sandbox")} left trigger, {slider.name}={slider.value:F2}.");
            }
            finally
            {
                caster.castOrigin = old;
                caster.enableStabilization = stable;
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(aim.gameObject);
            }
        }

        internal static async Task Inspect(NearFarInteractor hand, XRSimpleInteractable target)
        {
            var caster = (CurveInteractionCaster)hand.farInteractionCaster;
            var old = caster.castOrigin;
            bool stable = caster.enableStabilization;
            var aim = new GameObject("Inspection aim").transform;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                aim.position = hand.transform.position;
                aim.LookAt(target.transform);
                caster.enableStabilization = false;
                caster.castOrigin = aim;
                await Keys(keyboard);
                Require(hand.IsHovering(target) && !target.isSelected, $"Inspection ray missed {target.name}.");
                await Keys(keyboard, Key.LeftShift, Key.G);
                await Keys(keyboard);
                Require(!target.isSelected, "Inspection did not release " + target.name);
                Debug.Log("[R2] INSPECTION_RAY_PASS " + target.name);
            }
            finally
            {
                caster.castOrigin = old;
                caster.enableStabilization = stable;
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(aim.gameObject);
            }
        }

        internal static async Task MousePick(Transform target)
        {
            var pick = target.GetComponent<XRSimpleInteractable>();
            // Aim at the visible face above the stand, not through the centre of the slab.
            var point = target.name == "Base_01" ? target.TransformPoint(new Vector3(0, .033f, .15f)) :
                target.GetComponents<BoxCollider>()[0].bounds.center;
            var hand = Camera.main.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>()
                .GetComponentsInChildren<NearFarInteractor>().Single(h => h.handedness == InteractorHandedness.Right);
            var mouse = InputSystem.AddDevice<Mouse>();
            var state = new MouseState { position = Camera.main.WorldToScreenPoint(point) };
            int count = 0;
            void Count(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs _) => ++count;
            pick.selectEntered.AddListener(Count);
            try
            {
                // The stabilized far ray can still hover the previous piece for several
                // physics ticks even when a headless player has advanced dozens of frames.
                float deadline = Time.realtimeSinceStartup + 1.25f;
                InputSystem.QueueStateEvent(mouse, state);
                await Frames(5);
                while (!hand.IsHovering(pick) && Time.realtimeSinceStartup < deadline)
                    await Awaitable.NextFrameAsync();
                string hover = hand.interactablesHovered.FirstOrDefault()?.transform.name ?? "none";
                Require(count == 0, "Hover counted as a selection.");
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
                await Frames(5);
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
                await Frames(6);
                Require(count == 1 && !pick.isSelected, $"Mouse hit {target.name} {count} times at {point}, hovered {hover}.");
                Debug.Log("[R2] MOUSE_PICK_PASS " + target.name);
            }
            finally
            {
                pick.selectEntered.RemoveListener(Count);
                InputSystem.RemoveDevice(mouse);
            }
        }

        internal static async Task Pad(Transform player, R2Landing pad, bool locked)
        {
            var ray = player.GetComponentsInChildren<XRRayInteractor>(true)
                .Single(r => r.handedness == InteractorHandedness.Right);
            var original = ray.rayOriginTransform;
            var aim = new GameObject("Teleport aim").transform;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                // Low ballistic arc for the Starter Assets projectile. Triggering the
                // actual stick release also covers cancellation of an unselected pad.
                aim.position = Camera.main.transform.position;
                Vector3 delta = pad.transform.position - aim.position;
                Vector3 horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
                float v2 = ray.velocity * ray.velocity, g = ray.acceleration, d = horizontal.magnitude;
                float slope = (v2 - Mathf.Sqrt(Mathf.Max(0, v2*v2 - g*(g*d*d + 2*delta.y*v2)))) / (g*d);
                aim.forward = horizontal.normalized + Vector3.up * slope;
                ray.rayOriginTransform = aim;
                await Keys(keyboard, Key.I);
                Require(ray.isActiveAndEnabled && (locked ? !ray.hasSelection : ray.IsSelecting(pad)),
                    $"Teleport aim {pad.name}, locked={locked}, hit={ray.firstInteractableSelected}.");
                await Keys(keyboard);
                await Frames(4);
                Debug.Log($"[R2] PAD_PASS {pad.name} locked={locked}");
            }
            finally
            {
                ray.rayOriginTransform = original;
                Object.Destroy(aim.gameObject);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        internal static async Task Push(NearFarInteractor hand, R2Gate gate, R2Recording clip, params float[] strokes)
        {
            var caster = hand.nearInteractionCaster;
            var old = caster.castOrigin;
            var aim = new GameObject("Simulated near hand").transform;
            bool left = hand.handedness == InteractorHandedness.Left;
            var grip = gate.transform.Find("PalaceGate/LeafPivot/" + (left ? "HandleAnchor" : "PushAnchor"));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                aim.position = grip.position - gate.transform.forward;
                caster.castOrigin = aim;
                await Keys(keyboard);
                Require(!gate.IsSelectableBy((IXRSelectInteractor)hand), "Far ray accepted.");
                aim.position = grip.position - gate.transform.forward * .10f;
                await Frames(6);
                Require(hand.IsHovering(gate), $"Near {hand.handedness} hand did not reach {grip.name}.");
                if (left) await Keys(keyboard, Key.LeftShift, Key.G);
                else await Keys(keyboard, Key.G);
                Require(hand.IsSelecting(gate), $"Simulator missed {hand.handedness} grip.");
                var start = aim.position;
                float total = 0;
                foreach (float stroke in strokes)
                {
                    int steps = Mathf.Max(5, Mathf.CeilToInt(Mathf.Abs(stroke) * .6f));
                    for (int i = 1; i <= steps; i++)
                    {
                        aim.position = start + gate.transform.forward * ((total + stroke * i / steps) * .35f / 75f);
                        await Awaitable.NextFrameAsync();
                        Require(hand.IsSelecting(gate), "Swing detached the held hand.");
                        clip?.Gate(1);
                    }
                    total += stroke;
                }
                await Keys(keyboard);
                Require(!gate.isSelected, "Gate did not release.");
                clip?.Gate(12);
                Debug.Log($"[R2] GRIP_PASS {hand.handedness} {grip.name} angle={gate.Angle:F2}");
            }
            finally
            {
                caster.castOrigin = old;
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(aim.gameObject);
            }
        }

        static async Task Keys(Keyboard keyboard, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            await Frames(5);
        }

        static async Task Frames(int count)
        {
            for (int i = 0; i < count; ++i) await Awaitable.NextFrameAsync();
        }
    }
}
