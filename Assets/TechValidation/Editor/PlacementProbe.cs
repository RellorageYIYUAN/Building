using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace Workshop.Validation
{
    public static class PlacementProbe
    {
        public const string Path = "Assets/TechValidation/PlacementProbe.unity";
        const string Sample = "Assets/Samples/XR Interaction Toolkit/3.7.0/";
        const string RigPath = Sample + "Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const string SimulatorPath = Sample + "XR Interaction Simulator/XR Interaction Simulator.prefab";
        const string ZoneName = "GeneratedProbe";
        static readonly Vector3[] Pair = { new(-.16f, .955f, .09f), new(.16f, .955f, .09f) };
        static readonly string[] Shapes = { "Square", "Round" };

        public static void Bootstrap()
        {
            WorkshopEnvironment.Configure();
            // Unity starts batch mode with a transient, untitled scene. Additive
            // creation requires a saved scene, so open the URP template first.
            if (Application.isBatchMode && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            Generate();
            Generate();
            VerifyFromDisk();
        }

        [MenuItem("Workshop/Validation/Generate Placement Probe")]
        public static void Generate()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode first.");
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            var sim = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPath);
            Require(rig && sim, "Import matching XRI 3.7.0 Starter Assets and XR Interaction Simulator.");
            var scene = SceneManager.GetSceneByPath(Path);
            bool exists = System.IO.File.Exists(Path);
            if (!scene.isLoaded)
            {
                scene = exists ? EditorSceneManager.OpenScene(Path, OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            }
            Require(!exists || !scene.isDirty, "Save manual probe changes before running again.");
            SceneManager.SetActiveScene(scene);
            var old = scene.GetRootGameObjects().SingleOrDefault(x => x.name == ZoneName);
            Require(!exists || (old && old.GetComponent<ProbeRoot>()), "Refusing to replace an unmarked scene.");
            var manual = scene.GetRootGameObjects().SingleOrDefault(x => x.name == "ManualKeep");
            if (!exists) manual = new GameObject("ManualKeep");
            Require(manual, "ManualKeep sentinel is missing.");
            var before = manual.transform.localToWorldMatrix;
            var next = new GameObject(ZoneName + "_Staging");
            next.AddComponent<ProbeRoot>();
            try
            {
                Build(next.transform, rig, sim);
                Check(next);
            }
            catch
            {
                Object.DestroyImmediate(next);
                throw;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Refresh isolated placement probe");
            if (old) Undo.DestroyObjectImmediate(old);
            next.name = ZoneName;
            Undo.RegisterCreatedObjectUndo(next, "Place probe objects");
            Undo.CollapseUndoOperations(group);
            Require(manual && manual.transform.localToWorldMatrix == before, "Manual object changed.");
            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene, Path), "Probe scene was not saved.");
            AssetDatabase.SaveAssets();
            Debug.Log("[Workshop] Placement pass saved. ManualKeep unchanged.");
        }

        static void Build(Transform root, GameObject rig, GameObject simulator)
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(rig, root);
            // Leave the tabletop visible in the simulator's level starting view.
            player.transform.localPosition = new Vector3(0, 0, -1.28f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            var sim = (GameObject)PrefabUtility.InstantiatePrefab(simulator, root);
            sim.tag = "EditorOnly";
            PrefabUtility.RecordPrefabInstancePropertyModifications(sim);
            if (!root.GetComponentInChildren<XRInteractionManager>(true))
                Child(root, "Interaction Manager").AddComponent<XRInteractionManager>();
            if (!root.GetComponentInChildren<EventSystem>(true))
            {
                var ui = Child(root, "XR UI");
                ui.AddComponent<EventSystem>();
                ui.AddComponent<XRUIInputModule>();
            }
            var light = Child(root, "Key").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.4f;
            light.transform.rotation = Quaternion.Euler(52, -32, 0);
            var fill = Child(root, "Fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(.8f, .9f, 1);
            fill.intensity = .55f;
            fill.transform.rotation = Quaternion.Euler(38, 148, 0);

            var stone = Mat("Slate", "#42556D");
            var dark = Mat("Indigo", "#193243");
            var brass = Mat("Brass", "#EDBE6B");
            var pale = Mat("Ivory", "#F8EDD3");
            var colors = new[] { Mat("Coral", "#F16C49"), Mat("Jade", "#3AC1A7") };
            Solid(root, "Floor", new(0, -.04f, 0), new(5, .08f, 5), stone);
            Solid(root, "Bench", new(0, .84f, 0), new(1.28f, .08f, .64f), dark);
            Solid(root, "Trim", new(0, .837f, -.323f), new(1.25f, .012f, .006f), brass, false);
            // Four independent markers make the local-axis and symmetry check visible.
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                Solid(root, $"Support_{x}_{z}", new(.55f*x, .4f, .24f*z), new(.065f, .8f, .065f), dark);
            foreach (int side in new[] { -1, 1 })
            {
                var pad = Solid(root, "Teleport_" + side, new(.85f*side, .003f, -.91f),
                    new(.74f, .006f, .75f), pale);
                pad.AddComponent<TeleportationArea>().interactionLayers = 1 << 31;
            }
            for (int i = 0; i < 2; ++i)
            {
                string shape = Shapes[i];
                int mask = 1 << (27+i);
                var type = i == 0 ? PrimitiveType.Cube : PrimitiveType.Cylinder;
                var piece = Solid(root, "Piece_" + shape, new((i*2-1)*.40f, .958f, -.14f),
                    new(.14f, i == 0 ? .15f : .075f, .14f), colors[i], true, type);
                var body = piece.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.isKinematic = true;
                var grab = piece.AddComponent<XRGrabInteractable>();
                grab.interactionLayers = mask | 1;
                grab.throwOnDetach = false;
                grab.movementType = XRBaseInteractable.MovementType.Kinematic;
                var socket = Child(root, "Socket_" + shape);
                socket.transform.localPosition = Pair[i];
                var trigger = socket.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(.16f, .18f, .16f);
                var site = socket.AddComponent<XRSocketInteractor>();
                site.interactionLayers = mask;
                site.showInteractableHoverMeshes = false;
                site.attachTransform = Child(socket.transform, "Target").transform;
                Solid(root, "Guide_" + shape, new(Pair[i].x, .881f, Pair[i].z),
                    new(.2f, .002f, .2f), colors[i], false, type);
                Solid(root, "Inset_" + shape, new(Pair[i].x, .884f, Pair[i].z),
                    new(.16f, .002f, .16f), dark, false, type);
            }
        }

        static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject Solid(Transform parent, string name, Vector3 pos, Vector3 size,
            Material material, bool collision = true, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Material Mat(string label, string hex)
        {
            string path = $"Assets/TechValidation/Settings/{label}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Require(shader, "Missing URP Lit shader.");
            Require(ColorUtility.TryParseHtmlString(hex, out Color tint), "Invalid swatch.");
            material = new Material(shader) { color = tint };
            material.SetFloat("_Smoothness", .27f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static void VerifyFromDisk()
        {
            var scene = SceneManager.GetSceneByPath(Path);
            if (scene.isLoaded)
            {
                Require(!scene.isDirty, "Save probe changes first.");
                if (SceneManager.sceneCount == 1)
                {
                    EditorSceneManager.OpenScene(Path, OpenSceneMode.Single);
                    VerifyActive();
                    return;
                }
                Require(EditorSceneManager.CloseScene(scene, true), "Could not close probe.");
            }
            scene = EditorSceneManager.OpenScene(Path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            VerifyActive();
            Debug.Log("[Workshop] RELOAD_PASS: one generated zone, four supports, two pieces, two sockets, two teleport pads.");
        }

        public static string VerifyActive()
        {
            var scene = SceneManager.GetActiveScene();
            Require(scene.path == Path, "Activate only the validation scene.");
            WorkshopEnvironment.Verify();
            var roots = scene.GetRootGameObjects();
            Require(roots.Count(x => x.name == "ManualKeep") == 1, "Manual sentinel lost.");
            Check(roots.Single(x => x.name == ZoneName));
            return "PLACEMENT_PASS";
        }

        static void Check(GameObject root)
        {
            Require(root.GetComponent<ProbeRoot>(), "Missing generation marker.");
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0,
                    "Missing script on " + t.name);
            void Count<T>(int n) where T : Component
            {
                int actual = root.GetComponentsInChildren<T>(true).Length;
                Require(actual == n, $"{typeof(T).Name}: expected {n}, found {actual}");
            }
            Count<XRInteractionManager>(1);
            Count<XRInteractionSimulator>(1);
            Count<XRUIInputModule>(1);
            Count<XRGrabInteractable>(2);
            Count<XRSocketInteractor>(2);
            Count<TeleportationArea>(2);
            Require(root.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Support_")) == 4,
                "Check symmetry markers.");
            for (int i = 0; i < 2; ++i)
            {
                var slot = root.transform.Find("Socket_" + Shapes[i]).GetComponent<XRSocketInteractor>();
                var block = root.transform.Find("Piece_" + Shapes[i]).GetComponent<XRGrabInteractable>();
                int mask = 1 << (27+i);
                Require((slot.transform.localPosition-Pair[i]).sqrMagnitude < .000001f
                    && slot.interactionLayers.value == mask && block.interactionLayers.value == (1|mask)
                    && slot.GetComponent<BoxCollider>().isTrigger && block.GetComponent<Rigidbody>()
                    && slot.attachTransform, "Transform, layer or component mismatch on " + Shapes[i]);
            }
        }

        static void Require(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
    }
}
