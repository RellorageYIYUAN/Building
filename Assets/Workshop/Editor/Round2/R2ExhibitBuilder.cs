using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Workshop.Round2;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    public static class R2ExhibitBuilder
    {
        const string Folder = "Assets/Workshop/Prefabs/Round2/World/";
        const string Art = "Assets/Workshop/Prefabs/Art/";
        const string UI = "Assets/Workshop/Art/UI/Round2/";
        const string Stamp = "Workshop.Round2.Exhibits/";

        public static R2Exhibits Create(Transform world, Transform extensions, Transform visit,
            Transform walkAndInspect, Transform referenceAssembly)
        {
            ValidatePoints(referenceAssembly, false);
            Require(VisualOnly(referenceAssembly), "Round 2 copies require a visual-only AssemblyRoot.");
            var source = File.Exists(Art + "PalaceReference.prefab")
                ? Revision(Art + "PalaceReference.prefab")
                : string.Join("/", Parts.Select(p => Revision(Art + p.Kind + ".prefab") +
                    Revision(Art + p.Kind + "_01.prefab")));
            var desk = Instance("Desk", extensions, source + Revision(UI + "SealPassed.png"), root =>
            {
                MakeModel(root, "Study", 0, 1, true);
                MakeModel(root, "CompareLeft", -.23f, .65f, false);
                MakeModel(root, "CompareRight", .23f, .65f, true);
                void MakeModel(Transform parent, string name, float offset, float scale, bool interactive)
                {
                    var model = Node(parent, name, Vector3.right * offset);
                    model.localScale = Vector3.one * scale;
                    // Offset the front and rear pillars in the player's line of sight.
                    // Both samples use the same yaw. Their footprints stay within the stand.
                    if (offset != 0) model.localRotation = Quaternion.Euler(0, -16, 0);
                    Populate(model, referenceAssembly, interactive, name == "CompareRight");
                    model.gameObject.SetActive(false);
                }
            });
            desk.SetPositionAndRotation(referenceAssembly.position, referenceAssembly.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(desk);
            var inspection = Instance("Inspection", walkAndInspect, Revision(UI + "MarkerNeutral.png"), MakeInspection);

            // Same poses as the nine sockets: the four interchangeable pillars use one master mesh.
            var hall = Node(visit, "HallVisual", new(0, 0, 32));
            hall.localScale = Vector3.one * 25;
            Populate(hall, referenceAssembly, false, false);
            foreach (string name in new[] { "EaveLiner", "RoofUnderlay" })
            {
                string path = Art + "Round2/" + name + ".prefab";
                if (!File.Exists(path)) continue;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Require(asset && asset.name == name && asset.transform.localScale == Vector3.one &&
                    VisualOnly(asset.transform), "Invalid hall lining: " + path);
                PrefabUtility.InstantiatePrefab(asset, hall);
            }
            var result = world.gameObject.AddComponent<R2Exhibits>();
            result.Configure(referenceAssembly, desk, hall, inspection);
            return result;
        }

        static bool VisualOnly(Transform root) => root.GetComponentsInChildren<Component>(true)
            .All(c => c is Transform or Renderer or MeshFilter or LODGroup);

        static string Revision(string path)
            => File.Exists(path) ? AssetDatabase.GetAssetDependencyHash(path).ToString() : "-";

        // Keep source revisions on the generated assets, never on B's files. Unchanged
        // prefabs are instantiated directly so regeneration doesn't touch other scenes.
        static Transform Instance(string name, Transform parent, string inputs, System.Action<Transform> build)
        {
            string path = Folder + name + ".prefab";
            string version = Stamp + Hash128.Compute("3/" + inputs);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var importer = AssetImporter.GetAtPath(path);
            Require(!File.Exists(path) || asset && importer && importer.userData?.StartsWith(Stamp) == true,
                "Refusing to replace an unmarked exhibit prefab: " + path);
            if (!asset || importer.userData != version)
            {
                var temp = new GameObject(name);
                try
                {
                    build(temp.transform);
                    asset = PrefabUtility.SaveAsPrefabAsset(temp, path);
                    Require(asset, "Could not save " + path);
                    importer = AssetImporter.GetAtPath(path);
                    importer.userData = version;
                    AssetDatabase.WriteImportSettingsIfDirty(path);
                }
                finally { Object.DestroyImmediate(temp); }
            }
            return ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
        }

        static void Populate(Transform group, Transform source, bool interactive, bool comparison)
        {
            foreach (var part in Parts)
            {
                var pose = source.Find(part.Id);
                var root = Node(group, part.Id, pose.localPosition);
                root.localRotation = pose.localRotation;
                CopyVisual(pose, root);
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (!interactive) continue;
                PickVolume(root, part);
                if (comparison)
                {
                    // Only C can reveal a mark. The missing pillar keeps its own pick volume.
                    var local = new Vector3(0, part.Size.y * .5f, -.5f * part.Size.z - .012f);
                    if (part.Kind == "Base")
                    {
                        local.z *= -1; // the base turns by 180 degrees
                        local.y = part.Size.y; // keep the entire ring above the display surface
                    }
                    var mark = Ring(root, "SealPassed", local, .066f);
                    mark.gameObject.SetActive(false);
                }
            }
        }

        static void PickVolume(Transform target, Part part)
        {
            // NearFarInteractor ignores triggers. Use several non-overlapping, solid
            // pick volumes instead of masking the whole opening or the ridge with one box.
            var size = part.Size;
            switch (part.Kind)
            {
                case "Frame":
                case "Bracket":
                    float beam = part.Kind == "Frame" ? .058f : .082f;
                    foreach (int sign in new[] { -1, 1 })
                    {
                        Box(new(0, size.y / 2, sign * (size.z - beam) / 2), new(size.x, size.y, beam));
                        Box(new(sign * (size.x - beam) / 2, size.y / 2, 0),
                            new(beam, size.y, size.z - beam * 2));
                    }
                    break;
                case "Roof":
                    Box(new(0, .017f, 0), new(.59f, .034f, .40f));
                    Box(new(0, .051f, 0), new(.48f, .034f, .29f));
                    Box(new(0, .087f, 0), new(.36f, .038f, .12f));
                    break;
                case "Ridge":
                    Box(new(0, .028f, 0), new(size.x, .056f, .052f));
                    break;
                case "Base":
                    Box(new(0, .022f, .02f), new(size.x, size.y, .324f));
                    Box(new(0, .014f, -.162f), new(.16f, .028f, .04f));
                    break;
                default:
                    Box(Vector3.up * (size.y * .5f), size);
                    break;
            }
            Selectable(target);

            void Box(Vector3 center, Vector3 dimensions)
            {
                var collider = target.gameObject.AddComponent<BoxCollider>();
                collider.center = center;
                collider.size = dimensions;
            }
        }

        static void Selectable(Transform target)
        {
            var pick = target.gameObject.AddComponent<XRSimpleInteractable>();
            pick.interactionLayers = 1;
            pick.selectMode = InteractableSelectMode.Single;
            pick.colliders.Clear();
            pick.colliders.AddRange(target.GetComponents<Collider>());
        }

        static void MakeInspection(Transform root)
        {
            // The front beam starts at z=28.425. Keep its entire empty course visible
            // from the inside landing (z=23.5), with the roof ring just below the eave.
            Marker("Pillar_01", new(-4.25f, 2.90f, 28.55f));
            Marker("Bracket_01", new(-1.95f, 5.72f, 27.95f));
            Marker("Roof_01", new(2.15f, 6.02f, 27.32f));
            root.gameObject.SetActive(false);

            void Marker(string id, Vector3 position)
            {
                var target = Node(root, id, position);
                target.gameObject.AddComponent<SphereCollider>().radius = .36f;
                Selectable(target);
                Ring(target, "MarkerNeutral", Vector3.zero, .60f);
            }
        }

        static Transform Ring(Transform parent, string artName, Vector3 position, float diameter)
        {
            var mark = Node(parent, "Mark", position);
            var path = UI + artName + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Require(sprite || !File.Exists(path), "Expected a Sprite at " + path);
            if (sprite)
            {
                mark.gameObject.AddComponent<SpriteRenderer>().sprite = sprite;
                mark.localScale = Vector3.one * (diameter / sprite.bounds.size.x);
                return mark;
            }
            var line = mark.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = WorkshopBlockout.MaterialFor("Gold", new Color32(242, 184, 68, 255));
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.useWorldSpace = false;
            line.generateLightingData = true;
            line.loop = true;
            line.widthMultiplier = diameter * .10f;
            line.positionCount = 24;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2 / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (diameter * .45f));
            }
            return mark;
        }

        internal static void ValidateInspection(Transform root)
        {
            const string path = UI + "MarkerNeutral.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Require(sprite || !File.Exists(path), "Cannot load " + path);
            foreach (var id in new[] { "Pillar_01", "Bracket_01", "Roof_01" })
            {
                var target = root.Find(id);
                Require(target && target.GetComponent<SphereCollider>() && target.GetComponent<XRSimpleInteractable>(),
                    "Missing inspection target " + id);
                if (sprite)
                    Require(target.Find("Mark")?.GetComponent<SpriteRenderer>()?.sprite == sprite,
                        "Stale MarkerNeutral binding at " + id + ". Regenerate Workshop.");
            }
        }
    }
}
