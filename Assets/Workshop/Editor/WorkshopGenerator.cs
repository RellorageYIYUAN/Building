using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using static Workshop.Integration.Editor.WorkshopLayout;
#if WORKSHOP_USE_C
using Workshop.Assembly;
#else
using Workshop.Integration.Preview;
#endif

namespace Workshop.Integration.Editor
{
    public static class WorkshopGenerator
    {
        public const string Path = "Assets/Workshop/Scenes/Workshop.unity";
        const string Zone = "GeneratedWorkshop";
        const string Operation = "Regenerate Workshop";
        const string Menu = "Workshop/Integration/Generate Workshop";
        const string Prefabs = "Assets/Workshop/Prefabs/";

        [MenuItem(Menu, true)]
        static bool CanGenerate() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        public static void Generate()
        {
            Require(CanGenerate(), "Exit Play Mode first.");
            ValidateInputs();
#if WORKSHOP_USE_C
            Require(Prefab<BuildManager>("BuildSystem") && Prefab<WorkshopUI>("UI/WorkshopUI"),
                "C must deliver both prefabs before switching providers.");
#endif
            bool create = !File.Exists(Path);
            var scene = SceneManager.GetSceneByPath(Path);
            if (!scene.isLoaded)
            {
                Require(Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo(),
                    "Generation cancelled.");
                scene = create ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                               : EditorSceneManager.OpenScene(Path);
            }
            Require(create || !scene.isDirty, "Save manual Workshop edits first.");
            Require(SceneManager.sceneCount == 1 && scene == SceneManager.GetActiveScene(),
                $"Open Workshop alone before generating. Scene count: {SceneManager.sceneCount}.");
            if (create)
            {
                Node(null, "ManualDecor");
                WorkshopRig.Create(Node(null, "WorkshopPlayer"));
                Node(null, "WorkshopUI").gameObject.AddComponent<WorkshopSetup>();
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.75f, .77f, .80f);
            }
            var old = scene.GetRootGameObjects().Where(g => g.name == Zone).ToArray();
            Require(create ? old.Length == 0 : old.Length == 1 && old[0].GetComponent<WorkshopAssembly>(),
                "Refusing to replace missing, duplicate or unmarked GeneratedWorkshop.");
            var player = Root(scene, "WorkshopPlayer");
            WorkshopRig.Validate(player);
            var manual = Root(scene, "ManualDecor");
            var ui = Root(scene, "WorkshopUI").GetComponent<WorkshopSetup>();
            Require(ui && !string.IsNullOrWhiteSpace(ui.projectTitle) && ui.memberNames?.Length == 5 &&
                ui.memberNames.All(name => !string.IsNullOrWhiteSpace(name) && !name.Contains("待填")),
                "WorkshopUI needs a project title and five names in presentation order.");
            var camera = player.GetComponentInChildren<Camera>();
            var snapshot = manual.localToWorldMatrix;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Operation);
            var staging = new GameObject(Zone + "_Staging");
            try
            {
                var marker = staging.AddComponent<WorkshopAssembly>();
                var (work, display, sign, lamp) = Courtyard(staging.transform);
                var (tray, reference) = Supply(staging.transform, display);
                var manager = Assemble(staging.transform, work, reference, tray);
                marker.Configure(manager, lamp);
                ValidateArea(marker);
                // All destructive operations are in the same undo group as the UI rebind.
                staging.name = Zone;
                Undo.RegisterCreatedObjectUndo(staging, Operation);
                BindUI(ui, camera, manager, sign);
                if (!create) Undo.DestroyObjectImmediate(old[0]);
                R2WorldBuilder.Rebind(marker, reference, camera);
                Require(manual && manual.localToWorldMatrix == snapshot, "ManualDecor changed.");
                ValidateScene(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                Require(EditorSceneManager.SaveScene(scene, Path), "Workshop could not be saved.");
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                if (staging) UnityEngine.Object.DestroyImmediate(staging);
                throw;
            }
            Debug.Log($"[Workshop] Saved {Path}, 9 pieces, 9 sockets, provider {typeof(BuildManager).Namespace}.");
        }

        internal static Transform Root(Scene scene, string name)
        {
            var found = scene.GetRootGameObjects().Where(g => g.name == name).ToArray();
            Require(found.Length == 1, "Expected a single root named " + name);
            return found[0].transform;
        }

        static BuildManager Assemble(Transform root, Transform work, Transform reference, Transform tray)
        {
            var loose = Node(root, "Pieces");
            var sockets = Node(root, "Sockets");
            sockets.SetPositionAndRotation(work.position, work.rotation);
            var pieces = new BuildPiece[Parts.Length];
            var slots = new BuildSocket[Parts.Length];
            for (int i = 0; i < Parts.Length; i++)
            {
                var part = Parts[i];
                var model = reference.Find(part.Id);
                var home = tray.Find(part.Id);
                var kind = (PartKind)Enum.Parse(typeof(PartKind), part.Kind);
                var piece = Node(loose, part.Id);
                piece.SetPositionAndRotation(home.position, home.rotation);
                CopyVisual(model, piece);
                var box = piece.gameObject.AddComponent<BoxCollider>();
                box.center = Vector3.up * (part.Size.y * .5f);
                box.size = part.Size;
                var body = piece.gameObject.AddComponent<Rigidbody>();
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                var grab = piece.gameObject.AddComponent<XRGrabInteractable>();
                grab.interactionLayers = 1;
                grab.selectMode = InteractableSelectMode.Single;
                grab.movementType = XRBaseInteractable.MovementType.Kinematic;
                grab.throwOnDetach = false;
                grab.useDynamicAttach = true;
                grab.attachTransform = Node(piece, "Bottom");
                pieces[i] = piece.gameObject.AddComponent<BuildPiece>();
                pieces[i].Configure(part.Id, kind, grab, home);

                var slot = Node(sockets, part.Id, model.localPosition);
                slot.localRotation = model.localRotation;
                var trigger = slot.gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = box.center;
                // Small central target for the large flat parts. The pillar volumes never overlap.
                trigger.size = new Vector3(.085f, part.Size.y + .058f, .085f);
                var socket = slot.gameObject.AddComponent<XRSocketInteractor>();
                socket.interactionLayers = 1;
                socket.attachTransform = Node(slot, "Bottom");
                socket.showInteractableHoverMeshes = false;
                socket.hoverSocketSnapping = false;
                socket.recycleDelayTime = 0;
                slots[i] = slot.gameObject.AddComponent<BuildSocket>();
                slots[i].Configure(part.Id, kind, socket, Outline(slot, part.Size));
            }
#if WORKSHOP_USE_C
            var manager = Spawn<BuildManager>("BuildSystem", root);
#else
            var manager = Node(root, "BuildSystem").gameObject.AddComponent<BuildManager>();
#endif
            manager.Configure(pieces, slots);
            Record(manager);
            return manager;
        }

        static GameObject Outline(Transform parent, Vector3 size)
        {
            var hint = Node(parent, "Hint", Vector3.up * .005f);
            var color = WorkshopBlockout.MaterialFor("Hint", new Color(.1f, 1f, .79f));
            foreach (int side in new[] { -1, 1 })
            {
                Bar(new(0, 0, side*size.z*.5f), new(size.x+.008f,.009f,.008f));
                Bar(new(side*size.x*.5f, 0, 0), new(.008f,.009f,size.z));
            }
            hint.gameObject.SetActive(false);
            return hint.gameObject;

            void Bar(Vector3 center, Vector3 dimensions)
            {
                var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(edge.GetComponent<Collider>());
                edge.name = "Edge";
                edge.transform.SetParent(hint, false);
                edge.transform.localPosition = center;
                edge.transform.localScale = dimensions;
                edge.GetComponent<Renderer>().sharedMaterial = color;
            }
        }

#if WORKSHOP_USE_C
        static GameObject Prefab<T>(string key) where T : Component
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + key + ".prefab");
            Require(asset && asset.GetComponent<T>(), "Missing C prefab or root component: " + key);
            return asset;
        }

        static T Spawn<T>(string key, Transform parent) where T : Component
            => ((GameObject)PrefabUtility.InstantiatePrefab(Prefab<T>(key), parent)).GetComponent<T>();
#endif

        static void BindUI(WorkshopSetup setup, Camera camera, BuildManager manager, Transform sign)
        {
            Undo.RegisterFullObjectHierarchyUndo(setup.gameObject, Operation);
            setup.transform.SetPositionAndRotation(sign.position, sign.rotation);
            var ui = setup.GetComponentsInChildren<WorkshopUI>(true).SingleOrDefault();
#if WORKSHOP_USE_C
            var preview = setup.GetComponentInChildren<Preview.WorkshopUI>(true);
            if (preview) preview.gameObject.SetActive(false);
            if (!ui)
            {
                ui = Spawn<WorkshopUI>("UI/WorkshopUI", setup.transform);
                Undo.RegisterCreatedObjectUndo(ui.gameObject, Operation);
            }
#else
            Require(!setup.transform.Find("WorkshopUI"), "Enable WORKSHOP_USE_C for C's WorkshopUI.");
            if (!ui)
            {
                var go = new GameObject("PreviewUI", typeof(RectTransform));
                go.transform.SetParent(setup.transform, false);
                ui = go.AddComponent<WorkshopUI>();
                Undo.RegisterCreatedObjectUndo(go, Operation);
            }
#endif
            ui.Configure(manager, camera, setup.projectTitle, setup.memberNames);
            Record(ui);
        }

        static void Record(Component component)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorUtility.SetDirty(component);
        }

        internal static WorkshopAssembly ValidateScene(Scene scene)
        {
            var marker = Root(scene, Zone).GetComponent<WorkshopAssembly>();
            WorkshopRig.Validate(Root(scene, "WorkshopPlayer"));
            Root(scene, "ManualDecor");
            var ui = Root(scene, "WorkshopUI").GetComponentsInChildren<WorkshopUI>(true);
            Require(ui.Length == 1 && ui[0].isActiveAndEnabled, "Missing or duplicate bound UI.");
            Require(scene.GetRootGameObjects().Sum(t => t.GetComponentsInChildren<BuildManager>(true).Length) == 1,
                "Use only one BuildManager.");
            ValidateArea(marker);
            return marker;
        }

        static void ValidateArea(WorkshopAssembly marker)
        {
            Require(marker && marker.Manager && marker.FinishLight && !marker.FinishLight.enabled,
                "Workshop has missing system references or light is already on.");
            foreach (var t in marker.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0,
                    "Missing script on " + t.name);
            Require(marker.GetComponentsInChildren<XRGrabInteractable>(true).Length == 9 &&
                    marker.GetComponentsInChildren<XRSocketInteractor>(true).Length == 9,
                "Expected nine grabs and nine sockets.");
            var tray = marker.transform.Find("TrayRoot");
            var reference = marker.GetComponentsInChildren<Transform>(true).Single(t => t.name == "AssemblyRoot");
            ValidatePoints(tray, true);
            ValidatePoints(reference, false);
            foreach (var part in Parts)
            {
                var piece = marker.transform.Find("Pieces/" + part.Id);
                var slot = marker.transform.Find("Sockets/" + part.Id);
                var home = tray.Find(part.Id);
                var pose = reference.Find(part.Id);
                Require(piece && slot && piece.position == home.position && piece.rotation == home.rotation &&
                        slot.localPosition == pose.localPosition && slot.localRotation == pose.localRotation &&
                        piece.GetComponent<BuildPiece>() && slot.GetComponent<BuildSocket>() &&
                        piece.GetComponent<Rigidbody>() && piece.GetComponent<XRGrabInteractable>().attachTransform &&
                        slot.GetComponent<BoxCollider>().isTrigger &&
                        slot.GetComponent<XRSocketInteractor>().attachTransform && !slot.Find("Hint").gameObject.activeSelf,
                    "Invalid placement or reference for " + part.Id);
            }
            Physics.SyncTransforms();
            var obstacles = marker.transform.Find("Courtyard").GetComponentsInChildren<BoxCollider>()
                .Where(b => b.name != "Paving").ToArray();
            var pads = marker.GetComponentsInChildren<TeleportationArea>();
            Require(pads.Length == 7, "Expected seven travel pads.");
            foreach (var pad in pads)
            {
                var bounds = pad.GetComponent<Collider>().bounds;
                bounds.Expand(new Vector3(.65f, 1f, .65f));
                Require(pad.interactionLayers.value == WorkshopRig.TeleportMask, "Incorrect travel layer.");
                foreach (var obstacle in obstacles)
                    if (obstacle.bounds.Intersects(bounds))
                        throw new InvalidOperationException($"Travel pad {bounds} intersects {obstacle.name} {obstacle.bounds}.");
            }
        }
    }
}
