using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    // Static CC0 scenery baked by Deliverables/Art/Round3/bake_palace.py.
    // No glTF package, network or mesh conversion is needed in the player.
    [ScriptedImporter(2, "palace")]
    public sealed class PalaceGroundsBuilder : ScriptedImporter
    {
        const string Path = "Assets/Workshop/Art/Round2/PalaceGrounds.palace";
        internal static GameObject Create(Transform root)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            Require(model, "Missing palace scenery. Reimport " + Path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            go.transform.localPosition = new Vector3(0, -1.12f, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go;
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            using var r = new BinaryReader(File.OpenRead(ctx.assetPath));
            if (r.ReadUInt32() != 0x31564150) throw new InvalidDataException("Invalid PAV1 header");
            int count = r.ReadInt32(), batches = r.ReadInt32();
            if (count != 15 || batches < 1 || batches > 128) throw new InvalidDataException();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var materials = new Material[count];
            for (int i = 0; i < count; ++i)
            {
                var mat = materials[i] = new Material(shader) { name = "PalacePalette" + i };
                mat.SetColor("_BaseColor", new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                mat.SetFloat("_Metallic", r.ReadSingle());
                mat.SetFloat("_Smoothness", r.ReadSingle());
                if (i == 9)
                {
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }
                ctx.AddObjectToAsset(mat.name, mat);
            }
            var root = new GameObject("PalaceGrounds");
            ctx.AddObjectToAsset("Grounds", root);
            ctx.SetMainObject(root);
            for (int n = 0; n < batches; n++)
            {
                var zone = Encoding.ASCII.GetString(r.ReadBytes(8)).TrimEnd('\0');
                int m = r.ReadInt32(), size = r.ReadInt32(), countIndices = r.ReadInt32();
                if ((uint)m >= count || size < 1 || size > 65535 || countIndices < 3 ||
                    countIndices > 1200000 || countIndices % 3 != 0) throw new InvalidDataException();
                var v = new Vector3[size];
                var normals = new Vector3[size];
                var indices = new int[countIndices];
                for (int i = 0; i < size; ++i)
                {
                    v[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 1024;
                    normals[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 32767;
                }
                for (int i = 0; i < countIndices; ++i) indices[i] = r.ReadUInt16();
                var mesh = new Mesh { name = zone + "_" + m, vertices = v, normals = normals, triangles = indices };
                mesh.RecalculateBounds();
                ctx.AddObjectToAsset(mesh.name, mesh);
                var go = new GameObject(mesh.name);
                go.transform.SetParent(root.transform, false);
                if (zone == "Hills") go.transform.localScale = Vector3.one * 4;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var view = go.AddComponent<MeshRenderer>();
                view.sharedMaterial = materials[m];
                view.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
