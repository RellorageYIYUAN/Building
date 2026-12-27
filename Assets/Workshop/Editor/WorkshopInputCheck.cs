using System.Linq;
using System.Threading.Tasks;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    // Batch-only. Drive the installed simulator through a virtual keyboard, leaving physical input untouched.
    internal static class WorkshopInputCheck
    {
        internal static async Task Run(Transform parent, System.Func<Task> runRounds)
        {
            Require(Application.isPlaying && Application.isBatchMode, "Run the input check in batch Play Mode.");
            var background = Application.runInBackground;
            var settings = InputSystem.settings;
            var oldFocus = settings.backgroundBehavior;
            var oldRouting = settings.editorInputBehaviorInPlayMode;
            try
            {
                // Batch Play has no focused Game view. Restore just these flags after the whole run.
                Application.runInBackground = true;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                await Check(parent);
                await runRounds();
            }
            finally
            {
                settings.backgroundBehavior = oldFocus;
                settings.editorInputBehaviorInPlayMode = oldRouting;
                Application.runInBackground = background;
            }
        }

        static async Task Check(Transform parent)
        {
            await Frames(8);
            WorkshopRig.Validate(parent);
            Require(InputSystem.devices.Count(d => d is XRSimulatedHMD) == 1 &&
                    InputSystem.devices.Count(d => d is XRSimulatedController) == 2,
                "Expected one simulated HMD and two controllers.");
            var origin = parent.GetComponentInChildren<XROrigin>();
            var rig = origin.transform;
            var start = new Pose(rig.position, rig.rotation);
            var pads = GameObject.Find("GeneratedWorkshop").GetComponentsInChildren<TeleportationArea>();
            int teleports = 0;
            void CountTravel(TeleportingEventArgs _) => teleports++;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                await Keys(keyboard);
                var hands = origin.GetComponentsInChildren<NearFarInteractor>(true);
                var left = hands.Single(h => h.handedness == InteractorHandedness.Left);
                var right = hands.Single(h => h.handedness == InteractorHandedness.Right);
                Require(left.isActiveAndEnabled && right.isActiveAndEnabled &&
                    InputSystem.devices.OfType<XRSimulatedController>().All(d => d.isTracked.isPressed),
                    "Simulated controllers did not activate or acquire tracking.");
                foreach (var pad in pads) pad.teleporting.AddListener(CountTravel);
#if !WORKSHOP_USE_C
                await MouseButtons(parent, right, origin.Camera);
                await ClickStart(keyboard, left);
                await Awaitable.FixedUpdateAsync();
                await Frames(4);
#endif
                await Grip(keyboard, left, "Pillar_01");
                await Grip(keyboard, right, "Base_01");
                Require(teleports == 0, "Unexpected teleport while grabbing or clicking UI.");

                await Keys(keyboard, Key.L);
                await Keys(keyboard);
                float yaw = Quaternion.Angle(rig.rotation, start.rotation);
                Require(Mathf.Abs(yaw - origin.GetComponentInChildren<SnapTurnProvider>().turnAmount) < .5f,
                    $"Unexpected snap turn: {yaw} degrees.");
                rig.SetPositionAndRotation(start.position, start.rotation);
                await Travel(keyboard, origin);
                Require(teleports == 1, $"Expected one teleport, got {teleports}.");
                Debug.Log($"[Workshop] INPUT_PASS HMD=1 controllers=2 grips=2 turn={yaw:F0} teleports=1");
            }
            finally
            {
                foreach (var pad in pads) pad.teleporting.RemoveListener(CountTravel);
                InputSystem.RemoveDevice(keyboard);
                rig.SetPositionAndRotation(start.position, start.rotation);
                Physics.SyncTransforms();
            }
        }

        static async Task Grip(Keyboard keyboard, NearFarInteractor hand, string id)
        {
            var piece = GameObject.Find("GeneratedWorkshop/Pieces/" + id).GetComponent<XRGrabInteractable>();
            var body = piece.GetComponent<Rigidbody>();
            var home = new Pose(body.position, body.rotation);
            bool kinematic = body.isKinematic;
            try
            {
                body.isKinematic = true;
                var point = hand.nearInteractionCaster.effectiveCastOrigin.position;
                piece.SetTargetPose(new Pose(point, home.rotation));
                piece.transform.position = body.position = point;
                Physics.SyncTransforms();
                await Awaitable.FixedUpdateAsync();
                await Frames(4);
                // XRI 3.7 routes shortcuts to the left device while Shift is held.
                bool left = hand.handedness == InteractorHandedness.Left;
                if (left) await Keys(keyboard, Key.LeftShift, Key.G);
                else await Keys(keyboard, Key.G);
                Require(hand.IsSelecting(piece) && piece.interactorsSelecting.Count == 1,
                    $"{hand.handedness} grip did not select {id} at {body.position}, hand {point}. Hover={hand.IsHovering(piece)}");
                await Keys(keyboard);
                Require(!piece.isSelected, "Grip failed to release " + id);
            }
            finally
            {
                if (piece.isSelected) piece.interactionManager.CancelInteractableSelection((IXRSelectInteractable)piece);
                piece.SetTargetPose(home);
                piece.transform.SetPositionAndRotation(home.position, home.rotation);
                body.position = home.position;
                body.rotation = home.rotation;
                body.isKinematic = kinematic;
                if (!kinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
                Physics.SyncTransforms();
            }
        }

#if !WORKSHOP_USE_C
        static async Task MouseButtons(Transform parent, NearFarInteractor right, Camera camera)
        {
            var simulator = parent.GetComponentInChildren<XRInteractionSimulator>();
            Require(simulator.pointAndClickActive && simulator.currentState.manipulatingRightController,
                "Start the simulator with the default right controller in point-and-click mode.");
            var mouse = InputSystem.AddDevice<Mouse>();
            var rules = GameObject.Find("GeneratedWorkshop").GetComponent<WorkshopAssembly>().Manager;
            try
            {
                await Click("Start");
                Require(rules.CanPlace("Base_01", "Base_01"), "Mouse did not start assembly.");
                await Click("Hint");
                Require(GameObject.Find("GeneratedWorkshop/Sockets/Base_01/Hint"), "Hint did not activate.");
                await Click("Recall");
                await Click("Reset");
                Require(!rules.CanPlace("Base_01", "Base_01"), "Mouse reset did not return to opening.");
                Debug.Log("[Workshop] MOUSE_PASS right controller, Start/Hint/Recall/Reset clicked once each.");
            }
            finally { InputSystem.RemoveDevice(mouse); }

            async Task Click(string name)
            {
                var button = GameObject.Find("WorkshopUI/PreviewUI/" + name).GetComponent<Button>();
                var position = (Vector2)camera.WorldToScreenPoint(button.transform.position);
                var state = new MouseState { position = position };
                int clicks = 0;
                void Count() => clicks++;
                button.onClick.AddListener(Count);
                try
                {
                    InputSystem.QueueStateEvent(mouse, state);
                    float deadline = Time.realtimeSinceStartup + 1f;
                    await Frames(5);
                    while (Time.realtimeSinceStartup < deadline &&
                           (!right.TryGetCurrentUIRaycastResult(out var hit) || hit.gameObject != button.gameObject))
                        await Awaitable.NextFrameAsync();
                    right.TryGetCurrentUIRaycastResult(out var hover);
                    InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
                    await Frames(4);
                    InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
                    await Frames(5);
                    Require(clicks == 1 && !right.hasSelection,
                        $"Right mouse {name} at {position}: clicks={clicks}, hovered={hover.gameObject}, grabbed={right.hasSelection}.");
                }
                finally { button.onClick.RemoveListener(Count); }
            }
        }

        static async Task ClickStart(Keyboard keyboard, NearFarInteractor hand)
        {
            // Aim from the real controller at the opening sign, without moving the UI or the rig.
            var start = GameObject.Find("WorkshopUI/PreviewUI/Start").GetComponent<Button>();
            var rules = GameObject.Find("GeneratedWorkshop").GetComponent<WorkshopAssembly>().Manager;
            var caster = (CurveInteractionCaster)hand.farInteractionCaster;
            var original = caster.castOrigin;
            bool stabilized = caster.enableStabilization;
            var aim = new GameObject("InputCheckAim").transform;
            aim.position = hand.curveOrigin.position;
            aim.LookAt(start.transform.position);
            int clicks = 0;
            void Count() => clicks++;
            start.onClick.AddListener(Count);
            try
            {
                // The stabilizer tracks the physical controller, not the temporary test aim.
                caster.enableStabilization = false;
                caster.castOrigin = aim;
                Canvas.ForceUpdateCanvases();
                await Frames(4);
                for (int i = 0; !hand.TryGetCurrentUIRaycastResult(out var hit) || hit.gameObject != start.gameObject; i++)
                {
                    if (i >= 60)
                    {
                        hand.TryGetUIModel(out var model);
                        var endpoint = hand.farInteractionCaster.lastSamplePoint;
                        var delta = Vector3.Angle(hand.curveOrigin.forward, aim.forward);
                        var hits = Physics.RaycastAll(aim.position, aim.forward, 4);
                        throw new System.InvalidOperationException(
                            $"XR Start unreachable: {aim.position} to {start.transform.position}, endpoint {endpoint}, " +
                            $"delta={delta}, aim={aim.forward}, hover={hand.hasHover}, active={hand.isActiveAndEnabled}, UI={model.currentRaycast.gameObject}, hits={string.Join(",", hits.Select(h => h.collider.name))}");
                    }
                    await Awaitable.NextFrameAsync();
                }
                await Keys(keyboard, Key.LeftShift, Key.T);
                await Keys(keyboard);
                Require(clicks == 1 && rules.CanPlace("Base_01", "Base_01"), $"Failed to start, clicks={clicks}.");
                Debug.Log("[Workshop] SIGN_PASS actual Start button via simulated left trigger.");
                rules.ResetBuild();
            }
            finally
            {
                caster.castOrigin = original;
                caster.enableStabilization = stabilized;
                start.onClick.RemoveListener(Count);
                Object.Destroy(aim.gameObject);
            }
        }
#endif

        static async Task Travel(Keyboard keyboard, XROrigin origin)
        {
            var ray = origin.GetComponentsInChildren<XRRayInteractor>(true)
                .Single(r => r.handedness == InteractorHandedness.Right);
            var original = ray.rayOriginTransform;
            var aim = new GameObject("InputCheckAim").transform;
            try
            {
                // Keep the projectile ray and its real input bindings. Only the aim is deterministic.
                var target = new Vector3(0, 0, -.94f);
                aim.position = origin.Camera.transform.position;
                aim.LookAt(target + Vector3.up * .14f);
                ray.rayOriginTransform = aim;
                await Keys(keyboard, Key.I);
                Require(ray.isActiveAndEnabled && ray.firstInteractableSelected is TeleportationArea,
                    "Teleport stick did not select a travel pad.");
                await Keys(keyboard);
                await Frames(4);
                var landed = origin.Camera.transform.position;
                landed.y = 0;
                Require(Vector3.Distance(landed, target) < .22f, $"Expected landing at {target}, got {landed}.");
            }
            finally
            {
                ray.rayOriginTransform = original;
                Object.Destroy(aim.gameObject);
            }
        }

        static async Task Keys(Keyboard keyboard, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            await Frames(4);
        }

        static async Task Frames(int count)
        {
            for (int i = 0; i < count; ++i) await Awaitable.NextFrameAsync();
        }
    }
}
