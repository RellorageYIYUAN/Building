using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Workshop.Integration.Editor.WorkshopBlockout.Tone;

namespace Workshop.Integration.Editor
{
    // A-only stand-ins. Measurements below are in mm, matching B's handoff sheet.
    internal static class WorkshopBlockout
    {
        const string Folder = "Assets/Workshop/XR/BlockoutMaterials";

        internal enum Tone
        {
            Ivory = 0xEEE6D4, Stone = 0xB8B9B4, Slate = 0x848F96, Timber = 0x673E34,
            Vermilion = 0xB34233, Jade = 0x297773, Ink = 0x203F47, Gold = 0xF2B844, Ochre = 0xB97124
        }

        internal static Material MaterialFor(string name, Color color)
        {
            EnsureFolder();
            string path = $"{Folder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit shader missing.");
            var material = new Material(shader) { name = name, color = color, enableInstancing = true };
            material.SetFloat("_Smoothness", .25f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Workshop/XR"))
                AssetDatabase.CreateFolder("Assets/Workshop", "XR");
            AssetDatabase.CreateFolder("Assets/Workshop/XR", "BlockoutMaterials");
        }

        static Transform Child(Transform parent, string name, float y = 0, float z = 0)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = new Vector3(0, y, z);
            return child;
        }

        internal static GameObject Create(string key, Transform parent)
        {
            var shape = new Shape();
            switch (key)
            {
                case "Base": shape.Base(); break;
                case "Pillar": shape.Pillar(); break;
                case "Frame": shape.Frame(); break;
                case "Bracket": shape.Bracket(); break;
                case "Roof": shape.Roof(); break;
                case "Ridge": shape.Ridge(); break;
                case "Paving": shape.Paving(); break;
                case "Wall": shape.Wall(); break;
                case "Workbench": shape.Workbench(); break;
                case "Rack": shape.Rack(); break;
                case "Lantern": shape.Lantern(); break;
                case "Sign": shape.Sign(); break;
                case "Stand": shape.Stand(); break;
                default: throw new ArgumentException($"Unknown workshop stand-in: {key}", nameof(key));
            }

            var root = Child(parent, key);
            shape.Attach(key, Child(root, "Visual").gameObject);
            switch (key)
            {
                case "Workbench": Child(root, "AssemblyAnchor", .8f); break;
                case "Stand": Child(root, "DisplayAnchor", .76f); break;
                case "Sign": Child(root, "SignAnchor", 1.2f, -.066f); break;
                case "Lantern": Child(root, "HangAnchor", .69f); break;
            }
            return root.gameObject;
        }

        // One shared mesh per model, one submesh per shade. No primitive colliders or runtime scripts.
        sealed class Shape
        {
            static readonly int[] Signs = { -1, 1 };
            readonly List<Vector3> vertices = new();
            readonly SortedDictionary<Tone, List<int>> indices = new();

            internal void Attach(string key, GameObject visual)
            {
                EnsureFolder();
                string path = $"{Folder}/{key}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh)
                {
                    mesh = new Mesh { name = key, subMeshCount = indices.Count };
                    mesh.SetVertices(vertices);
                    int submesh = 0;
                    foreach (var triangles in indices.Values)
                        mesh.SetTriangles(triangles, submesh++);
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(mesh, path);
                }
                if (mesh.subMeshCount != indices.Count)
                    throw new InvalidOperationException($"Check outdated blockout mesh: {path}");
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                visual.AddComponent<MeshRenderer>().sharedMaterials = indices.Keys.Select(tone =>
                {
                    int rgb = (int)tone;
                    return MaterialFor(tone.ToString(), new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                }).ToArray();
            }

            // Convex caps and sides use separate vertices for hard edges.
            void Face(Tone tone, params Vector3[] points)
            {
                if (!indices.TryGetValue(tone, out var triangles))
                    indices.Add(tone, triangles = new List<int>());
                int start = vertices.Count;
                foreach (var point in points) vertices.Add(point * .001f);
                for (int i = 2; i < points.Length; ++i)
                {
                    triangles.Add(start);
                    triangles.Add(start + i - 1);
                    triangles.Add(start + i);
                }
            }

            void Tier(Tone tone, float bottom, float top, float width, float depth,
                float x = 0, float z = 0, float capWidth = 0, float capDepth = 0, int sides = 4)
            {
                Vector3[] Section(float y, float w, float d)
                {
                    float a = w / 2, b = d / 2;
                    if (sides == 4)
                        return new Vector3[] { new(x-a, y, z-b), new(x-a, y, z+b),
                            new(x+a, y, z+b), new(x+a, y, z-b) };
                    var ring = new Vector3[sides];
                    if (sides == 6) b /= Mathf.Sin(Mathf.PI / 3);
                    for (int i = 0; i < sides; ++i)
                    {
                        float angle = i * 2 * Mathf.PI / sides;
                        ring[i] = new Vector3(x + a * Mathf.Cos(angle), y, z - b * Mathf.Sin(angle));
                    }
                    return ring;
                }

                var low = Section(bottom, width, depth);
                var high = Section(top, capWidth > 0 ? capWidth : width, capDepth > 0 ? capDepth : depth);
                for (int i = 0; i < sides; ++i)
                {
                    int j = (i + 1) % sides;
                    Face(tone, low[i], low[j], high[j], high[i]);
                }
                Array.Reverse(low);
                Face(tone, low);
                Face(tone, high);
            }

            internal void Base()
            {
                // Base_01 is placed at z = -20 mm. The column centres stay on the assembly axes.
                Tier(Stone, 0, 10, 524, 324, z: 20);
                Tier(Ivory, 10, 33, 504, 306, z: 20);
                Tier(Stone, 33, 37, 516, 314, z: 20);
                Tier(Ivory, 37, 43.5f, 524, 324, z: 20);
                Tier(Stone, 0, 14, 160, 40, z: -162);
                Tier(Ivory, 14, 29, 148, 30, z: -148);
                foreach (int x in Signs)
                foreach (int z in Signs)
                    Tier(Stone, 43.5f, 44, 54, 54, x * 190, 20 + z * 114, sides: 12);
            }

            internal void Pillar()
            {
                Tier(Ivory, 0, 9, 54, 54, sides: 12);
                Tier(Stone, 9, 17, 52, 52, capWidth: 39, capDepth: 39, sides: 12);
                Tier(Gold, 17, 21, 39, 39, sides: 12);
                Tier(Vermilion, 21, 122, 35, 35, capWidth: 31, capDepth: 31, sides: 12);
                Tier(Gold, 122, 126, 36, 36, sides: 12);
                Tier(Vermilion, 126, 132, 46, 46);
            }

            void Ring(Tone tone, float bottom, float top, float width, float depth, float beam)
            {
                foreach (int side in Signs)
                {
                    Tier(tone, bottom, top, width + beam, beam, z: side * depth / 2);
                    Tier(tone, bottom, top, beam, depth - beam, x: side * width / 2);
                }
            }

            internal void Frame()
            {
                Ring(Ink, 0, 5, 380, 228, 54);
                Ring(Vermilion, 5, 24, 380, 228, 58);
                Ring(Gold, 24, 27, 380, 228, 58);
                Ring(Jade, 27, 30, 380, 228, 58);
            }

            internal void Bracket()
            {
                for (int i = -2; i <= 2; ++i)
                for (int j = -1; j <= 1; ++j)
                {
                    if (j == 0 && Math.Abs(i) != 2) continue;
                    int x = i * 95, z = j * 114;
                    Tier(Jade, 0, 12, 33, 33, x, z, 45, 45);
                    Tier(Ink, 12, 19, 58, 32, x, z);
                    Tier(Gold, 19, 26, 26, 60, x, z);
                    Tier(Jade, 26, 37, 44, 44, x, z, 67, 67);
                }
                Ring(Jade, 37, 44, 440, 288, 67);
                Ring(Gold, 44, 48, 440, 288, 56);
            }

            internal void Roof()
            {
                Tier(Ink, 0, 6, 540, 390);
                Tier(Ochre, 6, 10, 600, 420);
                Tier(Gold, 10, 37, 600, 420, capWidth: 415, capDepth: 235);
                Tier(Vermilion, 37, 50, 415, 235);
                Tier(Jade, 50, 55, 456, 276);
                Tier(Ochre, 55, 60, 516, 336);
                Tier(Gold, 60, 102, 516, 336, capWidth: 284, capDepth: 24);
                Tier(Ochre, 102, 106, 284, 24);
            }

            internal void Ridge()
            {
                Tier(Ochre, 0, 9, 280, 22);
                Tier(Gold, 9, 21, 272, 18, capWidth: 260, capDepth: 12);
                foreach (int side in Signs)
                {
                    Tier(Ochre, 9, 34, 26, 25, side * 133, 0, 22, 21);
                    Tier(Gold, 34, 40, 34, 16, side * 120, 0, 28, 11);
                }
            }

            internal void Paving()
            {
                Tier(Slate, 0, 66, 1200, 800);
                Tier(Stone, 66, 70, 1200, 800, capWidth: 1188, capDepth: 788);
            }

            internal void Wall()
            {
                Tier(Slate, 0, 210, 2000, 380);
                Tier(Stone, 210, 260, 2000, 410);
                Tier(Vermilion, 260, 2040, 2000, 300);
                Tier(Ink, 2040, 2110, 2000, 420);
                Tier(Ochre, 2110, 2160, 2000, 542);
                Tier(Gold, 2160, 2360, 2000, 542, capDepth: 100);
                Tier(Ochre, 2360, 2400, 2000, 115);
            }

            internal void Workbench()
            {
                foreach (int x in Signs)
                foreach (int z in Signs)
                {
                    Tier(Stone, 0, 95, 145, 145, x * 610, z * 288);
                    Tier(Timber, 95, 620, 94, 94, x * 610, z * 288);
                }
                Tier(Timber, 620, 734, 1350, 685);
                Tier(Gold, 734, 746, 1410, 730);
                Tier(Ink, 746, 800, 1480, 800);
            }

            internal void Rack()
            {
                foreach (int x in Signs)
                foreach (int z in Signs)
                    Tier(Timber, 0, 610, 84, 84, x * 555, z * 375);
                Tier(Timber, 610, 664, 1240, 890);
                Tier(Ochre, 664, 674, 1300, 920);
                Tier(Ink, 674, 710, 1300, 920);
                // 442 mm clear shelf centred at -220 mm. Roof leaves 11 mm either side.
                Tier(Timber, 710, 884, 1260, 438, z: 232);
                Tier(Ink, 884, 925, 1300, 450, z: 226);
                Tier(Timber, 710, 1000, 1300, 9, z: 455.5f);
            }

            internal void Stand()
            {
                Tier(Stone, 0, 96, 920, 760, capWidth: 824, capDepth: 664);
                Tier(Ivory, 96, 650, 738, 578);
                Tier(Jade, 650, 674, 800, 640);
                Tier(Gold, 674, 690, 840, 680);
                Tier(Ink, 690, 760, 920, 760);
            }

            internal void Sign()
            {
                foreach (int side in Signs)
                {
                    Tier(Stone, 0, 124, 160, 430, side * 610);
                    Tier(Timber, 124, 1647, 80, 144, side * 610);
                }
                Tier(Timber, 753, 1647, 1140, 100);
                Tier(Gold, 772, 1628, 1132, 10, z: -55);
                Tier(Ivory, 792, 1608, 1116, 4, z: -62);
                Tier(Ink, 1647, 1676, 1380, 292);
                Tier(Gold, 1676, 1742, 1380, 292, capWidth: 1220, capDepth: 100);
            }

            internal void Lantern()
            {
                Tier(Vermilion, 0, 200, 66, 66, capWidth: 34, capDepth: 34, sides: 8);
                Tier(Gold, 200, 248, 42, 42, sides: 8);
                Tier(Timber, 248, 278, 248, 215, sides: 6);
                Tier(Gold, 278, 330, 248, 215, capWidth: 328, capDepth: 284, sides: 6);
                Tier(Vermilion, 330, 554, 328, 284, sides: 6);
                Tier(Gold, 554, 610, 328, 284, capWidth: 248, capDepth: 215, sides: 6);
                Tier(Timber, 610, 653, 248, 215, sides: 6);
                foreach (int side in Signs) Tier(Gold, 653, 716, 12, 12, side * 32);
                Tier(Gold, 716, 728, 76, 12);
            }
        }
    }
}
