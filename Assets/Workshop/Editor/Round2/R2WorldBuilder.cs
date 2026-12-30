using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Workshop.Round2;
using static Workshop.Integration.Editor.WorkshopLayout;
using Object = UnityEngine.Object;

namespace Workshop.Integration.Editor
{
    internal static class R2WorldBuilder
    {
        internal const string RootName = "WorkshopExtensions";
        internal const string TestPath = "Assets/Workshop/Scenes/R2WorldTest.unity";
        const string PanelPath = "Assets/Workshop/Prefabs/UI/Round2/R2Panel.prefab";
        const string NightPath = "Assets/Workshop/Art/Round2/Lighting/LanternNight.mat";
        const string Folder = "Assets/Workshop/Prefabs/Round2/World/";
        const string Operation = "Rebind Workshop extensions";
        static readonly string[] Owned = { "World", "Desk", "Visit", "Anchors", "R2Panel", "R2TestPanel", "PalaceGrounds" };

        // Called inside WorkshopGenerator's Undo group. Retain the root and unrelated siblings.
        internal static void Rebind(WorkshopAssembly assembly, Transform reference, Camera camera, bool sandbox = false)
        {
            var scene = assembly.gameObject.scene;
            var existing = scene.GetRootGameObjects().Where(r => r.name == RootName).ToArray();
            Require(existing.Length <= 1, "Duplicate WorkshopExtensions.");
            Transform root;
            if (existing.Length == 0)
            {
                root = Node(null, RootName);
                Undo.RegisterCreatedObjectUndo(root.gameObject, Operation);
            }
            else
            {
                root = existing[0].transform;
                Require(root.Find("World") && root.Find("World").GetComponent<R2World>() &&
                    root.position == Vector3.zero && root.rotation == Quaternion.identity &&
                    root.localScale == Vector3.one && root.gameObject.activeSelf,
                    "Refusing to replace unmarked, moved or disabled WorkshopExtensions.");
                var children = root.Cast<Transform>().Where(c => Owned.Contains(c.name)).ToArray();
                Require(children.Select(c => c.name).Distinct().Count() == children.Length,
                    "Duplicate owned extension child.");
                foreach (var child in children) Undo.DestroyObjectImmediate(child.gameObject);
            }

            // Build detached until every optional delivery has been validated.
            var staging = Node(null, "Extensions_Staging");
            try
            {
                var world = Node(staging, "World");
                var api = world.gameObject.AddComponent<R2World>();
                var travel = world.gameObject.AddComponent<R2Travel>();
                var visit = Node(staging, "Visit");
                var walk = Node(visit, "WalkAndInspect");
                var anchors = Node(staging, "Anchors");
                var yard = assembly.transform.Find("Courtyard");
                var service = WorkshopGenerator.Root(scene, "WorkshopPlayer").GetComponentInChildren<TeleportationProvider>();
                var gate = R2GateBuilder.Create(visit);
                gate.transform.localPosition = new Vector3(0, 0, 21);
                PrefabUtility.RecordPrefabInstancePropertyModifications(gate.transform);
                var outside = Node(gate.transform, "Outside", new(.34f, 0, -.48f));
                var court = Node(anchors, "CourtReturn", new(0, 0, -2.18f));
                // Leave the start sign and both credit boards inside the initial 16:9 view.
                var courtUI = Anchor("CourtUI", court.position, new(-2.09f, 1.70f, 2.79f));
                var gateUI = Anchor("GateUI", outside.position, new(1.62f, 1.47f, -.28f));
                Floors(walk);
                var pads = Node(walk, "Landings");
                var inside = Pad("Inside", new(0, 0, 23.5f));
                Pad("Pillars", new(0, 1.10f, 30.7f));
                Pad("Eaves", new(1.7f, 1.10f, 28.35f));
                var hallUI = Anchor("HallUI", inside.transform.position, new(1.46f, 1.48f, .92f));
                travel.Configure(service, yard.Find("Travel").gameObject, court, visit.gameObject, gate, outside,
                    pads.gameObject, inside, hallUI);
                var models = R2ExhibitBuilder.Create(world, staging, visit, walk, reference);
                // Put the raised floor exactly under the existing workshop, keeping
                // every socket, seated rigidbody and all first-round anchors untouched.
                var offset = -visit.Find("HallVisual").localPosition - Vector3.up * 1.10f;
                visit.localPosition += offset;
                gateUI.localPosition += offset;
                hallUI.localPosition += offset;
                travel.ConfigurePavilion(yard, yard.Cast<Transform>().Where(t => t.name is "Paving" or "Wall")
                    .Select(t => t.gameObject).ToArray());
                world.gameObject.AddComponent<R2WalkBounds>().Configure(service.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(),
                    travel, gate.transform, yard);
                world.gameObject.AddComponent<R2RayControls>().Configure(travel, service, yard.Find("Travel"), pads);
                world.gameObject.AddComponent<R2DeskSwap>().Configure(assembly, staging.Find("Desk"));
                var grounds = PalaceGroundsBuilder.Create(staging);
                var lights = Lighting(world, yard);
                lights.ConfigureExterior(GateLamps(walk), grounds.GetComponentsInChildren<Renderer>()
                    .Where(r => r.name.EndsWith("_9", StringComparison.Ordinal)).ToArray());
                PrefabUtility.RecordPrefabInstancePropertyModifications(lights);
                api.Configure(assembly, models, travel, lights);
                pads.gameObject.SetActive(false);
                visit.gameObject.SetActive(false);
                if (sandbox)
                    Node(staging, "R2TestPanel").gameObject.AddComponent<R2TestPanel>()
                        .Configure(api, camera, courtUI, gateUI, hallUI);
                else
                    BindPanel(staging, api, camera, courtUI, gateUI, hallUI);

                while (staging.childCount > 0)
                {
                    var child = staging.GetChild(0);
                    child.SetParent(root, false);
                    Undo.RegisterCreatedObjectUndo(child.gameObject, Operation);
                }
                Validate(scene, sandbox);

                Transform Anchor(string name, Vector3 feet, Vector3 offset)
                {
                    var point = Node(anchors, name, feet + offset);
                    point.rotation = Quaternion.LookRotation(new Vector3(offset.x, 0, offset.z));
                    return point;
                }

                R2Landing Pad(string name, Vector3 feet)
                {
                    var point = Node(pads, name, feet);
                    var edge = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(edge.GetComponent<Collider>());
                    edge.transform.SetParent(point, false);
                    edge.name = "Inlay";
                    edge.transform.localScale = new Vector3(.84f, .008f, .84f);
                    edge.GetComponent<Renderer>().sharedMaterial = WorkshopBlockout.MaterialFor("Jade", Color.cyan);
                    var mesh = edge.AddComponent<MeshCollider>();
                    mesh.sharedMesh = edge.GetComponent<MeshFilter>().sharedMesh;
                    var pad = point.gameObject.AddComponent<R2Landing>();
                    pad.interactionLayers = WorkshopRig.TeleportMask;
                    pad.colliders.Add(mesh);
                    pad.Configure(travel, service);
                    return pad;
                }
            }
            finally { Object.DestroyImmediate(staging.gameObject); }
        }

        static Renderer[] GateLamps(Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Workshop/Prefabs/Art/Lantern.prefab");
            var pair = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                var lamp = ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
                lamp.localPosition = new Vector3(i == 0 ? -1.25f : 1.25f, 2.82f, 20.48f) -
                                     lamp.Find("HangAnchor").localPosition;
                PrefabUtility.RecordPrefabInstancePropertyModifications(lamp);
                pair[i] = lamp.Find("Visual").GetComponent<Renderer>();
            }
            return pair;
        }

        static void Floors(Transform parent)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "GateFloor";
            floor.transform.SetParent(parent, false);
            floor.transform.localScale = new Vector3(18.1f, .12f, 22);
            floor.transform.localPosition = new Vector3(0, -.06f, 28);
            floor.GetComponent<Renderer>().sharedMaterial = WorkshopBlockout.MaterialFor("Slate", Color.gray);
            var platform = Node(parent, "HallFloor", new(0, .55f, 32)).gameObject.AddComponent<BoxCollider>();
            platform.size = new Vector3(13.1f, 1.1f, 8.1f);
            var wall = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Workshop/Prefabs/Art/Wall.prefab");
            Require(wall, "The entrance needs the delivered palace wall.");
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 1; i <= 4; ++i) Wall(new(side * i * 2, 0, 21), 180);
                for (int i = 0; i < 11; ++i) Wall(new(side * 9, 0, 18 + i * 2), -90 * side);
                for (int i = 0; i < 5; ++i) Wall(new(side * (1 + 2 * i), 0, 39), 0);
                foreach (int z in new[] { -1, 1 })
                {
                    var pillar = Node(parent, "Column", new(4.75f * side, 2.75f, 32 + z * 2.85f));
                    var capsule = pillar.gameObject.AddComponent<CapsuleCollider>();
                    capsule.height = 3.30f;
                    capsule.radius = .46f;
                }
            }
            void Wall(Vector3 pos, float yaw)
            {
                var segment = (GameObject)PrefabUtility.InstantiatePrefab(wall, parent);
                segment.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                PrefabUtility.RecordPrefabInstancePropertyModifications(segment.transform);
                var box = segment.AddComponent<BoxCollider>();
                box.center = new(0, 1.2f, 0);
                box.size = new(2.01f, 2.4f, .32f);
            }
        }

        static R2Lighting Lighting(Transform world, Transform yard)
        {
            var lanterns = yard.Cast<Transform>().Where(t => t.name == "Lantern")
                .Select(t => t.Find("Visual").GetComponent<Renderer>()).ToArray();
            Require(lanterns.Length == 2 && lanterns.All(l => l && l.sharedMaterial), "Check both Lantern/Visual slots.");
            var night = AssetDatabase.LoadAssetAtPath<Material>(NightPath);
            if (!night)
            {
                Require(!File.Exists(NightPath), "Unreadable night material.");
                const string path = Folder + "LanternPreview.mat";
                night = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!night)
                {
                    night = new Material(lanterns[0].sharedMaterial) { name = "LanternPreview" };
                    night.SetTexture("_EmissionMap", night.GetTexture("_BaseMap"));
                    night.SetColor("_EmissionColor", new Color(2.1f, 1.18f, .4f));
                    AssetDatabase.CreateAsset(night, path);
                }
                // URP 17.7 derives _EMISSION from RealtimeDirectEmission on asset reload.
                const MaterialGlobalIlluminationFlags emission = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
                if (!night.IsKeywordEnabled("_EMISSION") || night.globalIlluminationFlags != emission)
                {
                    night.globalIlluminationFlags = emission;
                    night.EnableKeyword("_EMISSION");
                    EditorUtility.SetDirty(night);
                    AssetDatabase.SaveAssetIfDirty(night);
                }
            }
            const string prefab = Folder + "Lighting.prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
            if (!asset)
            {
                Require(!File.Exists(prefab), "Unreadable lighting prefab.");
                var template = new GameObject("Lighting", typeof(R2Lighting));
                try { asset = PrefabUtility.SaveAsPrefabAsset(template, prefab); }
                finally { Object.DestroyImmediate(template); }
            }
            var light = ((GameObject)PrefabUtility.InstantiatePrefab(asset, world)).GetComponent<R2Lighting>();
            light.Configure(yard.Find("Sun").GetComponent<Light>(), lanterns, night);
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            return light;
        }

        static void BindPanel(Transform root, R2World api, Camera camera, Transform court, Transform gate, Transform hall)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
            if (!asset)
            {
                Require(!File.Exists(PanelPath), "Unreadable R2Panel prefab.");
                Debug.Log("[R2] R2Panel pending. Test controls are available only in R2WorldTest.");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            var flow = instance.GetComponents<MonoBehaviour>().SingleOrDefault(c => c && c.GetType().Name == "R2Flow");
            Require(flow && flow.enabled && instance.activeSelf, "R2Panel requires an active R2Flow on its root.");
            var method = flow.GetType().GetMethod("Configure", new[] { typeof(R2World), typeof(Camera),
                typeof(Transform), typeof(Transform), typeof(Transform) });
            Require(method != null, "R2Flow.Configure does not match R2 v1.");
            method.Invoke(flow, new object[] { api, camera, court, gate, hall });
            PrefabUtility.RecordPrefabInstancePropertyModifications(flow);
            EditorUtility.SetDirty(flow);
            foreach (var canvas in instance.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas))
            {
                Require(canvas.renderMode == RenderMode.WorldSpace && canvas.GetComponent<TrackedDeviceGraphicRaycaster>(),
                    "R2Panel requires a tracked world-space canvas.");
                canvas.worldCamera = camera;
                PrefabUtility.RecordPrefabInstancePropertyModifications(canvas);
                if (!canvas.GetComponent<GraphicRaycaster>()) canvas.gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        internal static void Validate(Scene scene, bool sandbox)
        {
            var root = WorkshopGenerator.Root(scene, RootName);
            var world = root.Find("World");
            var assembly = WorkshopGenerator.Root(scene, "GeneratedWorkshop");
            var yard = assembly.Find("Courtyard");
            Require(world.GetComponent<R2DeskSwap>() && world.GetComponent<R2WalkBounds>() &&
                world.GetComponent<R2RayControls>() && root.Find("PalaceGrounds") &&
                root.Find("Visit/HallVisual").position == Vector3.down * 1.10f &&
                yard.Cast<Transform>().Count(c => c.name == "Wall" && c.GetComponent<BoxCollider>()) == 14,
                "Missing play-area boundaries, palace, desk swap or direct ray controls.");
            Require(root.GetComponentsInChildren<R2World>(true).Length == 1 &&
                root.GetComponentsInChildren<R2Gate>(true).Length == 1 &&
                !root.Find("Visit").gameObject.activeSelf && root.Find("Desk") &&
                root.GetComponentsInChildren<XRGrabInteractable>(true).Length == 0 &&
                root.GetComponentsInChildren<XRSocketInteractor>(true).Length == 0, "Invalid R2 hierarchy.");
            R2GateBuilder.ValidateBinding(root.GetComponentInChildren<R2Gate>(true));
            R2ExhibitBuilder.ValidateInspection(root.Find("Visit/WalkAndInspect/Inspection"));
            var pads = root.GetComponentsInChildren<R2Landing>(true);
            Require(pads.Length == 3 && pads.All(p => p.interactionLayers.value == WorkshopRig.TeleportMask &&
                p.teleportationProvider && !p.isActiveAndEnabled && p.GetComponentInChildren<Collider>(true)),
                "Check all three gated landing targets.");
            Require((bool)root.Find("R2TestPanel") == sandbox && (sandbox ||
                    (bool)root.Find("R2Panel") == File.Exists(PanelPath)), "Check test/production panel isolation.");
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "Missing R2 script " + t.name);
            foreach (string name in new[] { "CourtUI", "GateUI", "HallUI" })
                Require(root.Find("Anchors/" + name).lossyScale == Vector3.one, "Scaled UI anchor " + name);

            using var api = new SerializedObject(world.GetComponent<R2World>());
            using var routes = new SerializedObject(world.GetComponent<R2Travel>());
            Require(api.FindProperty("travel").objectReferenceValue == routes.targetObject &&
                routes.FindProperty("gate").objectReferenceValue == root.GetComponentInChildren<R2Gate>(true),
                "Travel status must come from this scene's gate and R2Travel.");
            using var models = new SerializedObject(world.GetComponent<R2Exhibits>());
            using var light = new SerializedObject(world.GetComponentInChildren<R2Lighting>());
            var shades = light.FindProperty("lanterns");
            if (File.Exists(NightPath))
                Require(light.FindProperty("night").objectReferenceValue is Material night &&
                    AssetDatabase.GetAssetPath(night) == NightPath && night.IsKeywordEnabled("_EMISSION"),
                    "Check the LanternNight material binding and URP emission after reloading.");
            Require(api.FindProperty("assembly").objectReferenceValue == assembly.GetComponent<WorkshopAssembly>() &&
                models.FindProperty("reference").objectReferenceValue is Transform reference &&
                reference && reference.name == "AssemblyRoot" && reference.IsChildOf(yard) &&
                models.FindProperty("targets").arraySize == 21 &&
                light.FindProperty("sun").objectReferenceValue == yard.Find("Sun").GetComponent<Light>() &&
                light.FindProperty("night").objectReferenceValue && shades.arraySize == 2 &&
                Enumerable.Range(0, 2).All(i => shades.GetArrayElementAtIndex(i).objectReferenceValue is Renderer r &&
                    r && r.transform.IsChildOf(yard)), "Stale manager, exhibit, sun or lantern binding.");
            var panel = root.Find("R2Panel");
            if (panel)
            {
                var canvas = panel.GetComponent<Canvas>();
                var camera = WorkshopGenerator.Root(scene, "WorkshopPlayer").GetComponentInChildren<Camera>();
                Require(canvas && canvas.worldCamera == camera && panel.GetComponent<TrackedDeviceGraphicRaycaster>() &&
                    panel.GetComponent<GraphicRaycaster>(), "Check both R2Panel raycasters and the XR camera.");
                var flow = panel.GetComponents<MonoBehaviour>().SingleOrDefault(c => c && c.GetType().Name == "R2Flow");
                Require(flow && flow.isActiveAndEnabled, "Missing or inactive R2Flow on the production panel.");
                using var binding = new SerializedObject(flow);
                Require(binding.FindProperty("world")?.objectReferenceValue == api.targetObject &&
                    binding.FindProperty("xrCamera")?.objectReferenceValue == camera &&
                    binding.FindProperty("courtUI")?.objectReferenceValue == root.Find("Anchors/CourtUI") &&
                    binding.FindProperty("gateUI")?.objectReferenceValue == root.Find("Anchors/GateUI") &&
                    binding.FindProperty("hallUI")?.objectReferenceValue == root.Find("Anchors/HallUI"),
                    "R2Panel must reference the current world, camera and all three anchors.");
            }
        }
    }
}
