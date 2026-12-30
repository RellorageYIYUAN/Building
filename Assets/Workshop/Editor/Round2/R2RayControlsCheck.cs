using System.Linq;
using System.Threading.Tasks;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Workshop.Round2;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    // Call inside WorkshopInputCheck.Run's batch input scope, before playing any rounds.
    public static class R2RayControlsCheck
    {
        public static async Task Run()
        {
            Require(Application.isPlaying && Application.isBatchMode, "Use batch Play Mode for simulated input.");
            var rig = GameObject.Find("WorkshopPlayer").GetComponentInChildren<XROrigin>();
            var world = Object.FindAnyObjectByType<R2RayControls>();
            Require(world, "Regenerate Workshop to bind R2RayControls.");
            var travel = world.GetComponent<R2Travel>();
            var controller = rig.GetComponentsInChildren<NearFarInteractor>()
                .Single(h => h.handedness == InteractorHandedness.Left);
            var caster = (CurveInteractionCaster)controller.farInteractionCaster;
            var original = caster.castOrigin;
            bool stabilized = caster.enableStabilization;
            var start = new Pose(rig.transform.position, rig.transform.rotation);
            var aim = new GameObject("Straight ray check").transform;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var assembly = GameObject.Find("GeneratedWorkshop").GetComponent<WorkshopAssembly>();
            try
            {
                await Frames(6);
                caster.enableStabilization = false;
                caster.castOrigin = aim;
                aim.position = rig.Camera.transform.position;
                var piece = assembly.transform.Find("Pieces/Base_01").GetComponent<XRGrabInteractable>();
                aim.LookAt(piece.GetComponent<BoxCollider>().bounds.center);
                await Frames(6);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.G));
                await Frames(6);
                var attach = controller.interactionAttachController;
                Require(controller.IsSelecting(piece) && attach.hasOffset, "Simulator did not grip Base_01 from afar.");
                var anchor = attach.GetOrCreateAnchorTransform();
                float before = anchor.localPosition.magnitude;
                await Wheel(-120f);
                float closer = anchor.localPosition.magnitude;
                await Wheel(1f);
                float farther = anchor.localPosition.magnitude;
                Require(before - closer > .07f && farther - closer > .07f && controller.IsSelecting(piece),
                    $"Wheel did not change grip depth in both directions {before:F3}/{closer:F3}/{farther:F3}.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames(6);
                Require(!piece.isSelected && !attach.hasOffset, "Grip offset was not released.");
                assembly.Manager.RecallLoosePieces();
                Debug.Log($"[R2] WHEEL_PASS {before:F3}/{closer:F3}/{farther:F3}");

                var pad = assembly.GetComponentsInChildren<TeleportationArea>()
                    .Single(p => Mathf.Abs(p.transform.localPosition.z + .94f) < .01f);
                // Point outside the old 20 cm collider but inside the visible footprint.
                aim.LookAt(pad.transform.position + new Vector3(.30f, .012f, 0));
                await Frames(6);
                var icon = pad.GetComponentInChildren<SpriteRenderer>();
                Require(icon && icon.sprite && icon.sprite.name.StartsWith("Floor_Highlighted"),
                    $"No direct pad feedback, hover={controller.hasHover}, icon={icon?.sprite}.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.T));
                await Frames(6);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames(6);
                await CheckLanding(pad, "DIRECT_PAD_PASS");

                // Clear the left aim. Only Point and Click should highlight the pad now.
                aim.forward = Vector3.up;
                rig.transform.SetPositionAndRotation(start.position, start.rotation);
                Physics.SyncTransforms();
                await Frames(6);
                var state = new MouseState
                {
                    position = rig.Camera.WorldToScreenPoint(pad.transform.position + new Vector3(-.27f, .012f, 0))
                };
                InputSystem.QueueStateEvent(mouse, state);
                await Frames(8);
                Require(icon.sprite.name.StartsWith("Floor_Highlighted"), "Point and Click did not highlight a footprint.");
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
                await Frames(5);
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
                await Frames(6);
                await CheckLanding(pad, "MOUSE_PAD_PASS");
            }
            finally
            {
                caster.castOrigin = original;
                caster.enableStabilization = stabilized;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(aim.gameObject);
                rig.transform.SetPositionAndRotation(start.position, start.rotation);
                Physics.SyncTransforms();
            }

            async Task Wheel(float input)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { scroll = Vector2.up * input });
                await Frames(4);
            }

            async Task CheckLanding(TeleportationArea target, string label)
            {
                float deadline = Time.realtimeSinceStartup + 3f;
                while (travel.Busy && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
                var feet = rig.Camera.transform.position;
                feet.y = target.transform.position.y;
                Require(!travel.Busy && Vector3.Distance(feet, target.transform.position) < .08f,
                    $"{label} landed at {feet}, expected {target.transform.position}.");
                Debug.Log("[R2] " + label + " outer ring " + feet);
            }
        }

        static async Task Frames(int count)
        {
            for (int i = 0; i < count; ++i) await Awaitable.NextFrameAsync();
        }
    }
}
