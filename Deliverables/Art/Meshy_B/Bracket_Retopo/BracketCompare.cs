using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Workshop.Art
{
    // Copy to an Editor directory only for batch inspection. Meshes stay in memory.
    public static class BracketCompare
    {
        const string Output = "Deliverables/Art/Meshy_B/Bracket_Retopo/Unity/";
        const string Input = ".local/MeshyMcpCheck/Retopo/";
        static readonly Vector3 Size = new(.507f, .048f, .355f);
        static readonly string[] Names = { "Reference", "Original", "High", "Low", "ClearCenter" };
        static readonly int[] Tris = { 32496, 24000, 1895018, 24000, 23412 };
        static readonly MeshRenderer[] Parts = new MeshRenderer[5];
        static readonly Material[] Colors = new Material[5];

        static void Load(int i)
        {
            using var rd = new BinaryReader(File.OpenRead(Input + Names[i] + ".bin"));
            int n = rd.ReadInt32(), len = rd.ReadInt32(), texSize = rd.ReadInt32();
            if (len != Tris[i] * 3 || n < 1 || n > 1500000 || texSize < 0 || texSize > 32000000)
                throw new InvalidDataException(Names[i]);
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = Names[i] };
            mesh.vertices = MemoryMarshal.Cast<byte, Vector3>(rd.ReadBytes(n*12).AsSpan()).ToArray();
            mesh.normals = MemoryMarshal.Cast<byte, Vector3>(rd.ReadBytes(n*12).AsSpan()).ToArray();
            mesh.uv = MemoryMarshal.Cast<byte, Vector2>(rd.ReadBytes(n*8).AsSpan()).ToArray();
            mesh.triangles = MemoryMarshal.Cast<byte, int>(rd.ReadBytes(len*4).AsSpan()).ToArray();
            mesh.RecalculateBounds();
            var model = new GameObject(Names[i]);
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = model.AddComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var b = mesh.bounds;
            model.transform.localScale = new Vector3(Size.x/b.size.x,Size.y/b.size.y,Size.z/b.size.z);
            model.transform.position = -Vector3.Scale(model.transform.localScale, b.center);
            if ((r.bounds.size-Size).magnitude>.0001f || r.bounds.center.magnitude>.0001f)
                throw new InvalidDataException("Check scale " + Names[i]);
            if (texSize > 0)
            {
                var tex = new Texture2D(2,2,TextureFormat.RGBA32,true,false);
                if (!tex.LoadImage(rd.ReadBytes(texSize))) throw new InvalidDataException("Base color");
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetTexture("_BaseMap",tex);
                m.SetFloat("_Smoothness",.19f);
                m.SetFloat("_Cull",0f);
                r.sharedMaterial = Colors[i] = m;
                Debug.Log($"[BracketStudy] {Names[i]} {len/3} triangles, color {tex.width} x {tex.height}, size {r.bounds.size:F4}");
            }
            Parts[i] = r;
            model.SetActive(false);
        }

        static void Shot(Camera cam,string label,int w,int h,float yaw,float pitch,float height)
        {
            Quaternion rot = Quaternion.Euler(pitch,yaw,0);
            cam.transform.SetPositionAndRotation(rot*Vector3.back*1.6f,rot);
            cam.aspect = (float)w/h;
            cam.orthographicSize = height*.5f;
            var aa = RenderTexture.GetTemporary(2*w,2*h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var small = RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            var image = new Texture2D(w,h,TextureFormat.RGB24,false,false);
            try
            {
                var req = new UniversalRenderPipeline.SingleCameraRequest {destination = aa};
                RenderPipeline.SubmitRenderRequest(cam,req);
                RenderPipeline.SubmitRenderRequest(cam,req);
                aa.filterMode = FilterMode.Bilinear;
                Graphics.Blit(aa,small);
                RenderTexture.active = small;
                image.ReadPixels(new Rect(0,0,w,h),0,0);
                image.Apply();
                File.WriteAllBytes(Output+label+".png",image.EncodeToPNG());
                Debug.Log("[BracketStudy] Rendered " + label);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(aa);
                RenderTexture.ReleaseTemporary(small);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }

        public static void Compare()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            EditorSceneManager.OpenScene("Assets/Workshop/Scenes/ArtPreview.unity",OpenSceneMode.Single);
            GameObject.Find("Roof_01").SetActive(false);
            GameObject.Find("Bracket_01").SetActive(false);
            GameObject.Find("MeshyPreview_Studio").transform.Find("Backdrop").gameObject.SetActive(false);
            var cam = GameObject.Find("PreviewCamera").GetComponent<Camera>();
            cam.backgroundColor = new Color(.93f,.94f,.95f);
            Directory.CreateDirectory(Output);
            bool old = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                for (int i=0;i<5;i++) Load(i);
                var solid = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                solid.SetFloat("_Cull",0f);
                solid.SetColor("_BaseColor",new Color(.019f,.089f,.112f));
                for (int i=0;i<4;i++)
                {
                    Parts[i].sharedMaterial = solid;
                    Parts[i].gameObject.SetActive(true);
                    Parts[i].transform.position += Vector3.up*((1.5f-i)*.068f);
                }
                Shot(cam,"Front_Reference_Old_High_Low",1600,800,0,0,.27f);
                Shot(cam,"Side_Reference_Old_High_Low",1200,840,90,0,.27f);
                for (int i=0;i<4;i++)
                {
                    Parts[i].transform.position -= Vector3.up*((1.5f-i)*.068f);
                    Parts[i].gameObject.SetActive(false);
                }
                for (int i=1;i<5;i++)
                {
                    Parts[i].sharedMaterial = Colors[i];
                    Parts[i].gameObject.SetActive(true);
                    Shot(cam,Names[i],1560,780,-24,25,.336f);
                    Parts[i].gameObject.SetActive(false);
                }
                for (int i=1;i<5;i++)
                {
                    Parts[i].gameObject.SetActive(true);
                    Parts[i].transform.position += Vector3.right*((i-2.5f)*.54f);
                }
                Shot(cam,"Top_Old_High_Low_ClearCenter",2240,420,0,90,.405f);
                Debug.Log("[BracketStudy] PASS");
            }
            finally {ShaderUtil.allowAsyncCompilation=old;}
        }
    }
}
