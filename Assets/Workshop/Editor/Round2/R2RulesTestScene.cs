using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Workshop.Round2.Testing;

namespace Workshop.Round2.Editor
{
    // Builds C's isolated rule/UI sandbox. Only the sandbox scene references R2MockWorld and R2OfflineConsole.
    public static class R2RulesTestScene
    {
        public const string ScenePath = "Assets/Workshop/Scenes/R2RulesTest.unity";

        [MenuItem("Workshop/Round 2/Generate R2RulesTest")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            if (!File.Exists(R2PanelBuilder.PanelPath)) R2PanelBuilder.Build();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("TestCamera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            cameraGo.transform.position = new Vector3(0, 1.5f, -1.1f);
            cameraGo.transform.rotation = Quaternion.identity;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.09f, 0.13f, 0.16f, 1f);
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            cameraGo.AddComponent<AudioListener>();
            cameraGo.AddComponent<UniversalAdditionalCameraData>();

            var anchors = new GameObject("Anchors").transform;
            Transform Anchor(string name)
            {
                var go = new GameObject(name);
                go.transform.SetParent(anchors, false);
                go.transform.SetPositionAndRotation(new Vector3(0, 1.5f, 1.15f), Quaternion.identity);
                return go.transform;
            }
            var court = Anchor("CourtUI");
            var gate = Anchor("GateUI");
            var hall = Anchor("HallUI");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(R2PanelBuilder.PanelPath);
            if (!prefab) throw new InvalidOperationException("Missing R2Panel prefab. Run Generate R2Panel first.");
            var panel = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            panel.name = "R2Panel";
            panel.transform.SetPositionAndRotation(court.position, court.rotation);
            var flow = panel.GetComponent<R2Flow>();
            if (!flow) throw new InvalidOperationException("R2Panel root has no R2Flow.");

            var sandbox = new GameObject("Sandbox");
            var mock = sandbox.AddComponent<R2MockWorld>();
            var data = new SerializedObject(mock);
            data.FindProperty("flow").objectReferenceValue = flow;
            data.FindProperty("xrCamera").objectReferenceValue = camera;
            data.FindProperty("courtUI").objectReferenceValue = court;
            data.FindProperty("gateUI").objectReferenceValue = gate;
            data.FindProperty("hallUI").objectReferenceValue = hall;
            data.ApplyModifiedPropertiesWithoutUndo();

            var consoleGo = new GameObject("OfflineConsole", typeof(RectTransform));
            var crt = (RectTransform)consoleGo.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(900, 800);
            crt.SetPositionAndRotation(new Vector3(1.5f, 1.5f, 1.15f), Quaternion.identity);
            crt.localScale = new Vector3(0.001f, 0.001f, 0.001f);
            var consoleCanvas = consoleGo.AddComponent<Canvas>();
            consoleCanvas.renderMode = RenderMode.WorldSpace;
            consoleCanvas.worldCamera = camera;
            consoleCanvas.sortingOrder = 41;
            var raycaster = consoleGo.AddComponent<GraphicRaycaster>();
            raycaster.ignoreReversedGraphics = true;
            var tracked = consoleGo.AddComponent<TrackedDeviceGraphicRaycaster>();
            tracked.ignoreReversedGraphics = true;
            consoleGo.AddComponent<R2OfflineConsole>().Configure(mock, flow);

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<XRUIInputModule>();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save " + ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[R2] RULES_TEST_SCENE_PASS " + ScenePath);
        }
    }
}
