using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Workshop.Round2;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    public static class R2GateBuilder
    {
        const string ArtPath = "Assets/Workshop/Prefabs/Art/Round2/PalaceGate.prefab";
        const string ShellPath = "Assets/Workshop/Prefabs/Round2/World/Gate.prefab";

        public static R2Gate Create(Transform parent)
        {
            var art = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPath);
            Require(art || !File.Exists(ArtPath), "Unreadable gate art: " + ArtPath);
            if (art)
            {
                Require(art.name == "PalaceGate" && art.transform.localPosition == Vector3.zero &&
                    art.GetComponentsInChildren<Component>(true).All(c => c is Transform or Renderer or MeshFilter or LODGroup),
                    "PalaceGate must be a visual-only prefab at the opening origin.");
                Validate(art.transform);
            }

            var shell = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
            Require(!File.Exists(ShellPath) || (shell && shell.GetComponent<R2Gate>()),
                "Refusing to replace an unmarked gate prefab: " + ShellPath);
            var visual = shell ? shell.transform.Find("PalaceGate") : null;
            // Reuse the shell on regeneration. A delivered gate replaces the blockout
            // with a nested prefab and keeps B's mesh and material links intact.
            if (!shell)
                shell = BuildShell(art);
            else
            {
                Require(visual, "Gate shell has lost its visual. Restore its source before regenerating.");
                if (PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject) != art)
                {
                    Require(art && visual.Find("LeafPivot/Leaf/Ring/Arc0") && visual.Find("LeafPivot/Leaf/PushPlate") &&
                        !PrefabUtility.IsPartOfPrefabInstance(visual),
                        "Only the generated gate blockout can be replaced. Check the existing nested PalaceGate.");
                    shell = BuildShell(art);
                }
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(shell, parent);
            return instance.GetComponent<R2Gate>();
        }

        internal static void ValidateBinding(R2Gate gate)
        {
            var visual = gate.transform.Find("PalaceGate");
            Require(visual, "Missing PalaceGate visual.");
            Validate(visual);
            var pivot = visual.Find("LeafPivot");
            using var data = new SerializedObject(gate);
            Require(data.FindProperty("leafPivot").objectReferenceValue == pivot &&
                pivot.Find("LeafCollision")?.GetComponent<BoxCollider>() && gate.colliders.Count == 2,
                "Gate interaction or leaf collision detached from the hinge.");
            foreach (var name in new[] { "HandleAnchor", "PushAnchor" })
                Require(gate.colliders.Count(c => c is SphereCollider && c.transform.parent == pivot.Find(name) &&
                    c.transform.localPosition == Vector3.zero) == 1, "Check the moving grip on " + name);
            if (File.Exists(ArtPath))
                Require(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(visual.gameObject) == ArtPath,
                    "Delivered PalaceGate is not linked to Gate.prefab. Regenerate Workshop.");
        }

        static GameObject BuildShell(GameObject art)
        {
            var root = new GameObject("Gate");
            try
            {
                var gate = root.AddComponent<R2Gate>();
                var visual = art ? ((GameObject)PrefabUtility.InstantiatePrefab(art, root.transform)).transform
                                 : Blockout(root.transform);
                var pivot = visual.Find("LeafPivot");
                if (art)
                {
                    // B's jamb is recessed 64 mm on the hall side of the hinge.
                    // A single 180 mm box cuts through the swinging leaf from 27°.
                    Box(root.transform, "LeftPost", new(-.89f, 1.30f, -.045f), new(.18f, 2.60f, .09f));
                    Box(root.transform, "LeftPostRear", new(-.922f, 1.30f, .045f), new(.116f, 2.60f, .09f));
                }
                else Box(root.transform, "LeftPost", new(-.89f, 1.30f, 0), new(.18f, 2.60f, .18f));
                Box(root.transform, "RightPost", new(.89f, 1.30f, 0), new(.18f, 2.60f, .18f));
                Box(root.transform, "Lintel", new(0, 2.71f, 0), new(1.96f, .22f, .22f));
                Box(pivot, "LeafCollision", new(.80f, 1.30f, 0), new(1.56f, 2.54f, .08f));
                gate.Configure(pivot, Grip("HandleAnchor"), Grip("PushAnchor"));

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
                Require(prefab, "Could not save " + ShellPath);
                return prefab;

                SphereCollider Grip(string name)
                {
                    // Starter Assets' near caster ignores triggers. Only these two
                    // moving contacts are registered with XRI, never the frame or leaf.
                    var grip = Node(pivot.Find(name), name + "Contact").gameObject.AddComponent<SphereCollider>();
                    grip.radius = .115f;
                    return grip;
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static void Validate(Transform root)
        {
            foreach (string path in new[] { "", "Frame", "LeafPivot", "LeafPivot/Leaf",
                         "LeafPivot/HandleAnchor", "LeafPivot/PushAnchor" })
            {
                var node = path.Length == 0 ? root : root.Find(path);
                Require(node && node.gameObject.activeSelf && node.localScale == Vector3.one &&
                    node.localRotation == Quaternion.identity, "Missing, scaled or rotated PalaceGate/" + path);
            }
            Require(Vector3.Distance(root.Find("LeafPivot").localPosition, new(-.80f, 0, 0)) < .001f,
                "PalaceGate hinge must be at the left edge (-0.80, 0, 0).");
        }

        static void Box(Transform parent, string name, Vector3 center, Vector3 size)
            => Node(parent, name, center).gameObject.AddComponent<BoxCollider>().size = size;

        static Transform Blockout(Transform parent)
        {
            var root = Node(parent, "PalaceGate");
            var frame = Node(root, "Frame");
            var pivot = Node(root, "LeafPivot", new(-.80f, 0, 0));
            var leaf = Node(pivot, "Leaf");
            Node(pivot, "HandleAnchor", new(1.32f, 1.12f, -.10f));
            Node(pivot, "PushAnchor", new(1.10f, 1.12f, -.05f));
            var timber = WorkshopBlockout.MaterialFor("Timber", new Color32(103, 62, 52, 255));
            var red = WorkshopBlockout.MaterialFor("Vermilion", new Color32(179, 66, 51, 255));
            var brass = WorkshopBlockout.MaterialFor("Gold", new Color32(242, 184, 68, 255));
            Beam(frame, "Left", new(-.89f, 1.30f, 0), new(.18f, 2.60f, .18f), timber);
            Beam(frame, "Right", new(.89f, 1.30f, 0), new(.18f, 2.60f, .18f), timber);
            Beam(frame, "Top", new(0, 2.71f, 0), new(1.96f, .22f, .22f), timber);
            Beam(leaf, "Panel", new(.80f, 1.30f, 0), new(1.56f, 2.54f, .08f), red);
            Beam(leaf, "PushPlate", new(1.10f, 1.12f, -.045f), new(.18f, .28f, .01f), brass);
            Beam(leaf, "Hook", new(1.32f, 1.20f, -.07f), new(.045f, .04f, .06f), brass);
            var ring = Node(leaf, "Ring", new(1.32f, 1.12f, -.10f));
            for (int i = 0; i < 12; i++)
            {
                var rotation = Quaternion.Euler(0, 0, 30 * i);
                Beam(ring, "Arc" + i, rotation * (Vector3.up * .07f), new(.043f, .02f, .02f), brass)
                    .localRotation = rotation;
            }
            return root;
        }

        static Transform Beam(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }
    }
}
