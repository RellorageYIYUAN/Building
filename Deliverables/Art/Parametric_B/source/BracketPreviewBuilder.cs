using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Workshop.Art
{
    // For a rebuild, copy this file into an Editor directory. Explicit batch use only.
    public static class BracketPreviewBuilder
    {
        const string Source = "Assets/Workshop/Art/Parametric/Bracket/";
        const string Output = "Deliverables/Art/Parametric_B/";
        const string Prefabs = "Assets/Workshop/Prefabs/Art/";
        const string Prefab = Prefabs + "Bracket.prefab";
        const string SceneFile = "Assets/Workshop/Scenes/BracketPreview.unity";
        static readonly Vector3 Size = new(.507f, .048f, .355f);
        static void Check(bool ok, string msg)
        {
            if (!ok) throw new InvalidOperationException("[Bracket] " + msg);
        }
        static Texture2D Map(string file, bool srgb = false)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(file);
            Check(imp, "Missing " + file);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.maxTextureSize = 2048;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.alphaSource = srgb ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            imp.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.alphaIsTransparency = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }


        static Material MaterialAt(string name, Color color)
        {
            var path = Source + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Check(shader && shader.isSupported, "URP/Lit missing");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void Model()
        {
            string path = Source + "Bracket.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Check(importer,"No FBX importer");
            importer.importAnimation = importer.importLights = importer.importCameras = importer.addCollider = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.SaveAndReimport();
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Check(fbx,"FBX import failed");
            var filter = fbx.GetComponentInChildren<MeshFilter>();
            Check(filter && filter.sharedMesh,"The FBX has no imported mesh");
            var mesh = filter.sharedMesh;
            Debug.Log($"[Bracket] Imported {mesh.vertexCount} vertices, {mesh.GetIndexCount(0)/3} triangles, dimensions {mesh.bounds.size:F6}, min {mesh.bounds.min:F6}");
            var color = Map(Source + "Bracket_BaseColor.png", true);
            var mask = Map(Source + "Bracket_Mask.png");
            var mat = MaterialAt("Bracket", Color.white);
            mat.SetTexture("_BaseMap",color);
            mat.SetTexture("_MetallicGlossMap",mask);
            mat.SetTexture("_OcclusionMap",mask);
            mat.SetFloat("_Metallic",1f);
            mat.SetFloat("_Smoothness",1f);
            mat.SetFloat("_OcclusionStrength",.82f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(mat);
            var root = new GameObject("Bracket");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform,false);
            visual.AddComponent<MeshFilter>().sharedMesh=mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterial=mat;
            var b=mesh.bounds;
            visual.transform.localScale=new Vector3(Size.x/b.size.x,Size.y/b.size.y,Size.z/b.size.z);
            visual.transform.localPosition=-Vector3.Scale(visual.transform.localScale,new Vector3(b.center.x,b.min.y,b.center.z));
            Check(PrefabUtility.SaveAsPrefabAsset(root,Prefab),"Saving Bracket.prefab failed");
            Object.DestroyImmediate(root);
        }

        static GameObject Piece(string id, Vector3 position)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + id + ".prefab"));
            piece.transform.position = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece.transform);
            return piece;
        }

        static Light Lamp(Transform parent, string name, Vector3 euler, float intensity, Color color)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent);
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.transform.rotation = Quaternion.Euler(euler);
            return light;
        }

        static void Frame(Camera camera, Vector3 center, float yaw, float pitch, float height)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            camera.transform.SetPositionAndRotation(center - rot * Vector3.forward * 1.6f, rot);
            camera.orthographicSize = height * .5f;
        }


        public static void Build()
        {
            Check(Application.isBatchMode,"Batch only");
            Check(!File.Exists(SceneFile) && !File.Exists(Prefab),"Use VerifyAndPack for existing assets");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Model();
            var piece=Piece("Bracket",Vector3.zero);
            piece.name="Bracket_01";
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece);
            var studio = new GameObject("BracketStudio").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Backdrop";
            floor.transform.SetParent(studio);
            floor.transform.localScale = new Vector3(8, .01f, 8);
            floor.transform.position = new Vector3(0,-.0053f,0);
            Object.DestroyImmediate(floor.GetComponent<BoxCollider>());
            floor.GetComponent<Renderer>().sharedMaterial = MaterialAt("StudioFloor",new Color(.78f,.79f,.78f));
            var sun = Lamp(studio,"Key",new Vector3(54,32,0),.74f,new Color(1,.961f,.90f));
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.63f;
            sun.shadowNormalBias=.12f;
            sun.shadowBias=.03f;
            Lamp(studio,"Fill",new Vector3(22,-48,0),.50f,new Color(.86f,.934f,1f));
            Lamp(studio,"Rim",new Vector3(39,-142,0),.31f,new Color(1,.973f,.91f));
            RenderSettings.sun=sun;
            RenderSettings.skybox=null;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.54f,.56f,.59f);
            RenderSettings.reflectionIntensity=.5f;
            RenderSettings.fog=false;
            var cam=new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.transform.SetParent(studio);
            cam.tag="MainCamera";
            cam.orthographic=true;
            cam.nearClipPlane=.015f;
            cam.farClipPlane=6;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.90f,.92f,.93f);
            cam.allowHDR=true;
            var extra=cam.GetUniversalAdditionalCameraData();
            extra.allowXRRendering=false;
            extra.renderPostProcessing=false;
            Frame(cam,Vector3.up*.022f,-26,16,.339f);
            AssetDatabase.SaveAssets();
            Check(EditorSceneManager.SaveScene(scene,SceneFile),"Scene save failed");
            VerifyAndPack();
        }

        static void Render(Camera camera, string name, int w = 1800, int h = 1000)
        {
            var aa = RenderTexture.GetTemporary(2*w, 2*h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var final = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            var image = new Texture2D(w, h, TextureFormat.RGB24, false, false);
            try
            {
                camera.aspect = w/(float)h;
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = aa };
                // Warm up the camera and SRP material bindings before reading back the frame.
                RenderPipeline.SubmitRenderRequest(camera, req);
                RenderPipeline.SubmitRenderRequest(camera, req);
                aa.filterMode = FilterMode.Bilinear;
                Graphics.Blit(aa, final);
                RenderTexture.active = final;
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                image.Apply();
                var path = Output + "Unity/" + name + ".png";
                File.WriteAllBytes(path, image.EncodeToPNG());
                Debug.Log("[Bracket] Rendered " + path);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(final);
                RenderTexture.ReleaseTemporary(aa);
                Object.DestroyImmediate(image);
            }
        }

        static bool Through(Vector3 point, Vector3 dir, Vector3[] v, int[] tri)
        {
            // Double-sided line-triangle intersection, coordinates in millimetres.
            for (int i=0; i<tri.Length; i+=3)
            {
                var a=v[tri[i]];
                var u=v[tri[i+1]]-a;
                var w=v[tri[i+2]]-a;
                var p=Vector3.Cross(dir,w);
                var det=Vector3.Dot(p,u);
                if (Mathf.Abs(det)<1e-7f) continue;
                var x=Vector3.Dot(point-a,p)/det;
                if (x<0 || x>1) continue;
                var y=Vector3.Dot(dir,Vector3.Cross(point-a,u))/det;
                if (y>=0 && x+y<=1) return false;
            }
            return true;
        }

        static void Verify(GameObject piece)
        {
            Check(piece && piece.transform.parent==null && piece.transform.localPosition==Vector3.zero &&
                  piece.transform.localScale==Vector3.one && piece.transform.localRotation==Quaternion.identity,"Root transform");
            Check(piece.GetComponentsInChildren<Component>(true).All(c=>c is Transform || c is MeshFilter || c is MeshRenderer),"Non-visual components");
            var visual=piece.transform.Find("Visual");
            var r=visual.GetComponent<MeshRenderer>();
            var bounds=r.bounds;
            Check((bounds.size-Size).magnitude<.00001f && (bounds.center-Vector3.up*.024f).magnitude<.00001f,"Bounds");
            var m=visual.GetComponent<MeshFilter>().sharedMesh;
            Check(m && m.subMeshCount==1 && m.GetIndexCount(0)==29154*3 && m.uv.Length==m.vertexCount && m.normals.Length==m.vertexCount,"Geometry");
            var mat=r.sharedMaterial;
            Check(mat && mat.shader.name=="Universal Render Pipeline/Lit" && mat.shader.isSupported,"Shader");
            foreach(string slot in new[]{"_BaseMap","_MetallicGlossMap","_OcclusionMap"})
            {
                var map=mat.GetTexture(slot);
                Check(map && map.width==2048 && map.height==2048,slot);
            }
            var v=m.vertices.Select(a=>visual.TransformPoint(a)*1000f).ToArray();
            var tri=m.triangles;
            int mismatched=0;
            var ns=m.normals;
            for(int j=0;j<tri.Length;j+=3)
            {
                int a=tri[j],b=tri[j+1],c=tri[j+2];
                if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),ns[a])<=0f)mismatched++;
            }
            Debug.Log($"[Bracket] Winding errors {mismatched}");
            Check(mismatched==0,"Normals disagree with winding");
            int open=0;
            foreach(float h in new[]{13f,34f})
            {
                foreach(float x in new[]{-142.5f,-47.5f,47.5f,142.5f})
                    if(Through(new Vector3(x,h,0),Vector3.forward,v,tri))open++;
                foreach(float z in new[]{-57f,57f})
                    if(Through(new Vector3(0,h,z),Vector3.right,v,tri))open++;
            }
            Check(open==12 && Through(Vector3.zero,Vector3.up,v,tri),"Occluded opening");
            Debug.Log($"[Bracket] Verified {open}/12 + central opening, {tri.Length/3} triangles, {m.vertexCount} vertices, 1 renderer, size {bounds.size:F5}, origin {bounds.min.y:F6}, {mat.shader.name}");
        }

        public static void VerifyAndPack()
        {
            Check(Application.isBatchMode,"Batch only");
            EditorSceneManager.OpenScene(SceneFile,OpenSceneMode.Single);
            var item=GameObject.Find("Bracket_01");
            Verify(item);
            var cam=GameObject.Find("PreviewCamera").GetComponent<Camera>();
            var floor=GameObject.Find("Backdrop");
            Directory.CreateDirectory(Output+"Unity");
            var old=ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation=false;
                Render(cam,"Bracket",2000,1090);
                Frame(cam,new Vector3(.146f,.024f,-.140f),-22,11,.124f);
                Render(cam,"Detail",1760,920);
                floor.SetActive(false);
                Frame(cam,Vector3.up*.024f,0,0,.122f);
                Render(cam,"Front",2160,480);
                Frame(cam,Vector3.up*.024f,90,0,.127f);
                Render(cam,"Side",1660,540);
                Frame(cam,Vector3.up*.024f,0,90,.395f);
                Render(cam,"Top",1550,1100);
                if(File.Exists(Prefabs+"Bracket_01.prefab"))
                {
                    var previous=Piece("Bracket_01",Vector3.up*.094f);
                    Frame(cam,Vector3.up*.071f,0,0,.187f);
                    Render(cam,"Compare",2048,700);
                    previous.SetActive(false);
                }
                if(File.Exists(Prefabs+"Roof_01.prefab"))
                {
                    floor.SetActive(true);
                    var roof=Piece("Roof_01",Vector3.up*.048f);
                    var b=roof.GetComponentInChildren<MeshRenderer>().bounds;
                    Check(Mathf.Abs(b.min.y-.048f)<.0002f,"Roof alignment");
                    Frame(cam,Vector3.up*.072f,-24,11,.421f);
                    Render(cam,"Together");
                    floor.SetActive(false);
                    Frame(cam,Vector3.up*.077f,0,0,.234f);
                    Render(cam,"Together_Front",1800,640);
                    roof.SetActive(false);
                }
            }
            finally { ShaderUtil.allowAsyncCompilation=old; }
            var paths=AssetDatabase.GetDependencies(SceneFile,true).Where(p=>p==SceneFile || p==Prefab || p.StartsWith(Source,StringComparison.Ordinal)).ToArray();
            Check(paths.Length==7 && paths.Count(x=>x.EndsWith(".png"))==2 && paths.Contains(Prefab),"Package dependency error "+string.Join(", ",paths));
            UnityEditor.AssetPackage.Package.Export(new UnityEditor.AssetPackage.ExportPackageParameters(
                paths,Output+"Bracket_URP.unitypackage","",ExportPackageOptions.Default));
            Debug.Log("[Bracket] PASS. Exported "+paths.Length+" assets");
        }
    }
}
