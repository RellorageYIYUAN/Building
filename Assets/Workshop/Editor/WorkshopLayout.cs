using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

namespace Workshop.Integration.Editor
{
    // B's two data sets have independent origins. Never derive the tray from a moving part.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class WorkshopLayout
    {
        const string Art = "Assets/Workshop/Prefabs/Art/";
        internal readonly struct Part
        {
            public readonly string Id, Kind;
            public readonly Vector3 Size, Pose, Home;
            public Part(string id, Vector3 size, Vector3 pose, Vector3 home)
            {
                Id = id;
                Kind = id.Split('_')[0];
                Size = size * .001f;
                Pose = pose * .001f;
                Home = home * .001f;
            }
        }

        // Millimetres, matching the approved tray and assembly drawings. Used only for missing inputs.
        internal static readonly Part[] Parts =
        {
            new("Base_01",    new(524, 44,364), new(   0,  0, -20), new(-1600,710,-220)),
            new("Pillar_01",  new( 54,132, 54), new(-190, 44,-114), new(-1960,925, 240)),
            new("Pillar_02",  new( 54,132, 54), new( 190, 44,-114), new(-1720,925, 240)),
            new("Pillar_03",  new( 54,132, 54), new(-190, 44, 114), new(-1480,925, 240)),
            new("Pillar_04",  new( 54,132, 54), new( 190, 44, 114), new(-1240,925, 240)),
            new("Frame_01",   new(438, 30,286), new(   0,176,   0), new( 1910,710,-220)),
            new("Bracket_01", new(507, 48,355), new(   0,206,   0), new( 1345,925, 240)),
            new("Roof_01",    new(600,106,420), new(   0,254,   0), new( 1360,710,-220)),
            new("Ridge_01",   new(292, 40, 25), new(   0,360,   0), new( 1900,925, 240))
        };

        internal static void Require(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException("[Workshop] " + message);
        }

        internal static Transform Node(Transform parent, string name, Vector3 position = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        static GameObject Load(string key)
        {
            string path = Art + key + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                Require(!File.Exists(path), "Unreadable prefab " + path);
                return null;
            }
            Require(prefab.name == key && prefab.activeSelf && prefab.transform.localScale == Vector3.one &&
                    !prefab.GetComponentsInChildren<Component>(true).Any(c =>
                        c is not (Transform or Renderer or MeshFilter or LODGroup)),
                path + " must have the expected name, unit scale and visual components only.");
            return prefab;
        }

        static Transform Anchor(Transform root, string name)
        {
            var matches = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
            Require(matches.Length == 1 && matches[0].lossyScale == Vector3.one,
                root.name + " needs one unit-scale " + name);
            return matches[0];
        }

        internal static void ValidatePoints(Transform points, bool tray)
        {
            Require(points && points.childCount == Parts.Length, "AssemblyRoot and TrayRoot each need nine direct children.");
            foreach (var part in Parts)
            {
                var point = points.Find(part.Id);
                Require(point && point.localScale == Vector3.one && point.gameObject.activeSelf,
                    $"Missing, duplicate or scaled {points.name}/{part.Id}");
                if (tray)
                    Require(point.childCount == 0 && point.GetComponents<Component>().Length == 1,
                        $"Expected an empty home at {points.name}/{part.Id}");
                else
                    Require(point.GetComponentInChildren<MeshFilter>()?.sharedMesh && point.GetComponentInChildren<Renderer>(),
                        $"Expected a visual at {points.name}/{part.Id}");
            }
        }

        // Malformed deliveries are errors. Only a genuinely absent prefab gets a stand-in.
        internal static void ValidateInputs()
        {
            var reference = Load("PalaceReference");
            if (reference)
            {
                var origin = Anchor(reference.transform, "AssemblyRoot");
                Require(origin.parent == reference.transform && origin.localPosition == Vector3.zero &&
                    origin.localRotation == Quaternion.identity, "AssemblyRoot must be at the reference origin.");
                ValidatePoints(origin, false);
            }
            var tray = Load("TrayRoot");
            if (tray) ValidatePoints(tray.transform, true);
        }

        static Transform Place(GameObject prefab, string key, Transform parent, Vector3 position, float yaw = 0)
        {
            var go = prefab ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
                            : WorkshopBlockout.Create(key, parent);
            go.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            if (prefab) PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go.transform;
        }

        static Transform Visual(string key, Transform parent, Vector3 position, float yaw = 0)
            => Place(Load(key), key, parent, position, yaw);

        internal static (Transform tray, Transform reference) Supply(Transform root, Transform display)
        {
            var homes = Load("TrayRoot");
            var tray = homes ? Place(homes, "TrayRoot", root, default) : Node(root, "TrayRoot");
            if (!homes)
                foreach (var part in Parts) Node(tray, part.Id, part.Home);

            var palace = Load("PalaceReference");
            var reference = palace ? Anchor(Place(palace, "PalaceReference", display, default), "AssemblyRoot")
                                   : Node(display, "AssemblyRoot");
            if (!palace)
            {
                foreach (var part in Parts)
                {
                    var marker = Node(reference, part.Id, part.Pose);
                    var model = Load(part.Kind) ?? Load(part.Kind + "_01");
                    Place(model, part.Kind, marker, default);
                }
            }
            ValidatePoints(reference, false);
            ValidatePoints(tray, true);
            Debug.Log($"[Workshop] AssemblyRoot: {(palace ? "B" : "A layout")}, TrayRoot: {(homes ? "B" : "A layout")}");
            return (tray, reference);
        }

        internal static void CopyVisual(Transform source, Transform target)
        {
            // Preserve the reference's local visual overrides; the grab root only inherits the home pose.
            var visual = Object.Instantiate(source.gameObject, target, false);
            visual.name = "Model";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        static void Box(Transform model, Vector3 size, Vector3 center)
        {
            var box = model.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            box.center = center;
        }

        internal static (Transform work, Transform display, Transform sign, Light finish) Courtyard(Transform root)
        {
            var yard = Node(root, "Courtyard");
            var floor = Node(yard, "Paving");
            for (int x = -3; x < 3; x++)
            for (int z = -4; z < 4; z++)
                Visual("Paving", floor, new((x + .5f) * 1.2f, -.07f, (z + .5f) * .8f));
            Box(floor, new(7.2f, .07f, 6.4f), new(0, -.035f, 0));
            foreach (int side in new[] { -1, 1 })
            {
                for (int n = -2; n < 2; n++)
                    Wall(new(2*n+1, 0, 3*side), side == 1 ? 0 : 180);
                for (int n = -1; n <= 1; n++)
                    Wall(new(3.5f*side, 0, 2*n), -90*side);
                var lantern = Visual("Lantern", yard, default);
                var hook = new Vector3(2.32f * side, 2.14f, 2.58f);
                lantern.position += yard.TransformPoint(hook) - Anchor(lantern, "HangAnchor").position;
                LanternStand(yard, hook, side);
                if (PrefabUtility.IsPartOfPrefabInstance(lantern))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(lantern);
                var rack = Visual("Rack", yard, new(1.6f*side, 0, 0));
                Box(rack, new(1.30f, .710f, .920f), new(0, .355f, 0));
                Box(rack, new(1.30f, .215f, .450f), new(0, .8175f, .226f));
            }
            var bench = Visual("Workbench", yard, default);
            Box(bench, new(1.48f, .8f, .8f), new(0, .4f, 0));
            var sign = Elevated("Sign", new(-.91f, .28f, 1.14f), -19, new(1.46f, .28f, .52f));
            var stand = Elevated("Stand", new(.90f, .22f, 1.10f), 18, new(.98f, .22f, .82f));
            Box(stand, new(.92f, .76f, .76f), new(0, .38f, 0));
            var pads = Node(yard, "Travel");
            foreach (var pos in new Vector3[] { new(-1.6f,0,-1.03f), new(0,0,-.94f),
                         new(1.6f,0,-1.03f), new(0,0,-2.18f), new(-2.80f,0,.12f), new(2.80f,0,.12f),
                         new(0,0,2.20f) })
            {
                var pad = Disc(pads, "Teleport", pos, .40f, .004f, "Pad", new(.16f,.42f,.42f));
                pad.gameObject.AddComponent<MeshCollider>().sharedMesh = pad.GetComponent<MeshFilter>().sharedMesh;
                var area = pad.gameObject.AddComponent<TeleportationArea>();
                area.interactionLayers = WorkshopRig.TeleportMask;
                Disc(pad, "Inlay", Vector3.up*1.1f, .82f, .1f, "Ivory", Color.white);
            }

            var sun = Node(yard, "Sun").gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52, -32, 0);
            sun.intensity = .98f;
            sun.shadows = LightShadows.Soft;
            var finish = Node(yard, "CompletionLight", new(0, 1.5f, -.43f)).gameObject.AddComponent<Light>();
            finish.type = LightType.Point;
            finish.range = 1.55f;
            finish.color = new Color(1f,.72f,.35f);
            finish.intensity = .21f;
            finish.enabled = false;
            return (Anchor(bench, "AssemblyAnchor"), Anchor(stand, "DisplayAnchor"),
                Anchor(sign, "SignAnchor"), finish);

            void Wall(Vector3 point, float yaw)
            {
                // A low parapet leaves the outer roofs and gardens visible at eye height.
                var segment = Visual("Wall", yard, point - Vector3.up * 1.16f, yaw);
                Box(segment, new(2, 2.4f, .32f), new(0, 1.2f, 0));
            }

            Transform Elevated(string key, Vector3 position, float yaw, Vector3 size)
            {
                var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plinth.name = key + "Plinth";
                plinth.transform.SetParent(yard, false);
                plinth.transform.SetLocalPositionAndRotation(position - Vector3.up * (size.y / 2), Quaternion.Euler(0,yaw,0));
                plinth.transform.localScale = size;
                plinth.GetComponent<Renderer>().sharedMaterial = WorkshopBlockout.MaterialFor("Plinth", new(.37f,.43f,.45f));
                return Visual(key, yard, position, yaw);
            }
        }

        // These freestanding lamps remain under the eaves when the courtyard walls
        // disappear. The mirrored arms point inward and clear the rear travel pad.
        static void LanternStand(Transform yard, Vector3 hook, int side)
        {
            var stand = Node(yard, "LanternStand", new(hook.x + .26f * side, 0, hook.z));
            var stone = WorkshopBlockout.MaterialFor("Stone", new Color32(184, 185, 180, 255));
            var lacquer = WorkshopBlockout.MaterialFor("Vermilion", new Color32(179, 66, 51, 255));
            var ink = WorkshopBlockout.MaterialFor("Ink", new Color32(32, 63, 71, 255));
            var brass = WorkshopBlockout.MaterialFor("Gold", new Color32(242, 184, 68, 255));
            const float post = .26f;
            float top = hook.y;
            Timber("StoneFoot", stone, post, .05f, .25f, .10f, .25f);
            Timber("FootCap", stone, post, .135f, .185f, .07f, .185f);
            Timber("Post", lacquer, post, .17f + top / 2, .10f, top, .10f);
            Timber("Shoe", ink, post, .235f, .125f, .13f, .125f);
            Timber("Collar", brass, post, .31f, .122f, .022f, .122f);
            Timber("Brace", lacquer, post - .129f, top - .129f, .405f, .055f, .065f, -45f);
            Timber("Arm", ink, -.02f, top + .045f, .77f, .09f, .12f);
            Timber("Lip", brass, -.02f, top + .101f, .78f, .022f, .125f);
            Timber("Cap", ink, post, top + .17f, .16f, .06f, .16f);
            Timber("Finial", brass, post, top + .214f, .095f, .028f, .095f);
            // One upper clearance box for the lamp and arm, one for the post.
            // Keep the space below the shade open to rays instead of a solid slab.
            Box(stand, new(.89f, .93f, .34f), new(0, top - .235f, 0));
            Box(stand, new(.13f, top, .13f), new(post * side, top * .5f, 0));

            void Timber(string name, Material material, float x, float y, float w, float h, float d, float angle = 0)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.name = name;
                piece.transform.SetParent(stand, false);
                piece.transform.SetLocalPositionAndRotation(new Vector3(x * side, y, 0), Quaternion.Euler(0, 0, angle * side));
                piece.transform.localScale = new Vector3(w, h, d);
                piece.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        static Transform Disc(Transform parent, string name, Vector3 position, float diameter,
            float height, string material, Color color)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.name = name;
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = position;
            disc.transform.localScale = new Vector3(diameter, height, diameter);
            disc.GetComponent<Renderer>().sharedMaterial = WorkshopBlockout.MaterialFor(material, color);
            return disc.transform;
        }
    }
}
