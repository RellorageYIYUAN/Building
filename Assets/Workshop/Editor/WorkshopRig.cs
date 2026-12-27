using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Workshop.Integration.Editor
{
    internal static class WorkshopRig
    {
        const string Samples = "Assets/Samples/XR Interaction Toolkit/3.7.0/";
        internal const int TeleportMask = 1 << 31;

        // Called only when creating the scene. All overrides belong to the instance.
        internal static Camera Create(Transform parent)
        {
            GameObject Instantiate(string path)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Samples + path);
                if (!prefab) throw new InvalidOperationException("Missing XRI sample: " + path);
                return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            }

            var rig = Instantiate("Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
            rig.transform.SetLocalPositionAndRotation(new Vector3(0, 0, -2.25f), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);

            foreach (var controller in rig.GetComponentsInChildren<ControllerInputActionManager>(true))
            {
                // The sample's left hand defaults to smooth motion. Its public setters also
                // enable/disable the shared action asset, so edit serialized fields in Edit Mode.
                using var settings = new SerializedObject(controller);
                settings.FindProperty("m_SmoothMotionEnabled").boolValue = false;
                settings.FindProperty("m_SmoothTurnEnabled").boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            }
            foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>(true))
            {
                if (provider is ContinuousMoveProvider or ContinuousTurnProvider or JumpProvider or ClimbProvider)
                {
                    provider.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(provider);
                }
            }

            var simulator = Instantiate("XR Interaction Simulator/XR Interaction Simulator.prefab");
            simulator.tag = "EditorOnly";
            PrefabUtility.RecordPrefabInstancePropertyModifications(simulator);

            var manager = new GameObject("XR Interaction Manager");
            manager.transform.SetParent(parent, false);
            manager.AddComponent<XRInteractionManager>();
            var events = new GameObject("EventSystem");
            events.transform.SetParent(parent, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<XRUIInputModule>().enableXRInput = true;

            Validate(parent);
            return rig.GetComponent<XROrigin>().Camera;
        }

        internal static void Validate(Transform parent)
        {
            // Count inactive duplicates too, but never inspect an unrelated additively open scene.
            var roots = parent.gameObject.scene.GetRootGameObjects();
            T Unique<T>() where T : Behaviour
            {
                var found = roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
                Require(found.Length == 1 && found[0].transform.IsChildOf(parent) && found[0].enabled &&
                    found[0].gameObject.activeInHierarchy,
                    $"Expected one active {typeof(T).Name} under {parent.name}, found {found.Length} in scene.");
                return found[0];
            }

            var origin = Unique<XROrigin>();
            Require(origin.Camera == Unique<Camera>() && origin.Camera.CompareTag("MainCamera"), "Check XR camera.");
            Require(origin.TryGetComponent<InputActionManager>(out var input) && input.enabled &&
                input.actionAssets?.Any(a => a) == true, "Missing XRI input actions.");
            Unique<XRInteractionManager>();
            Require(Unique<XRInteractionSimulator>().CompareTag("EditorOnly"), "Simulator must be EditorOnly.");
            Require(Unique<BaseInputModule>() is XRUIInputModule ui && ui.enableXRInput &&
                ui.gameObject == Unique<EventSystem>().gameObject, "Check XR UI event routing.");

            Unique<LocomotionMediator>();
            Unique<XRBodyTransformer>();
            Unique<TeleportationProvider>();
            var turn = Unique<SnapTurnProvider>();
            Require(turn.enableTurnLeftRight && turn.turnAmount > 0 &&
                turn.leftHandTurnInput.inputActionReference && turn.rightHandTurnInput.inputActionReference,
                "Check snap turn controls.");
            Require(!origin.GetComponentsInChildren<ContinuousMoveProvider>().Any(p => p.enabled) &&
                !origin.GetComponentsInChildren<ContinuousTurnProvider>().Any(p => p.enabled),
                "Disable smooth locomotion.");
            Require(InteractionLayerMask.NameToLayer("Teleport") == 31, "XRI Teleport layer must be 31.");

            var hands = origin.GetComponentsInChildren<ControllerInputActionManager>(true);
            Require(hands.Length == 2, "Expected exactly two XR controller inputs.");
            foreach (var side in new[] { InteractorHandedness.Left, InteractorHandedness.Right })
            {
                var hand = hands.SingleOrDefault(h =>
                    h.GetComponentInChildren<NearFarInteractor>(true)?.handedness == side);
                Require(hand && hand.enabled && !hand.smoothMotionEnabled && !hand.smoothTurnEnabled,
                    $"Check {side} controller locomotion.");
                var grab = hand.GetComponentInChildren<NearFarInteractor>(true);
                var teleport = hand.GetComponentInChildren<XRRayInteractor>(true);
                Require(grab.enabled && grab.enableNearCasting && grab.enableFarCasting && grab.enableUIInteraction &&
                    grab.interactionLayers.value == 1 && grab.selectInput.inputActionReferencePerformed?.action?.name == "Select" &&
                    grab.uiPressInput.inputActionReferencePerformed?.action?.name == "UI Press",
                    $"Check {side} grab and UI trigger.");
                Require(teleport && teleport.enabled && teleport.handedness == side && !teleport.enableUIInteraction &&
                    teleport.interactionLayers.value == TeleportMask &&
                    teleport.selectInput.inputActionReferencePerformed?.action?.name == "Teleport Mode",
                    $"Check {side} teleport ray and stick input.");
            }
        }

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
    }
}
