using System;
using System.IO;
using System.Collections.Generic;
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
    // Copy into an Editor directory in a working copy. Run Build or VerifyAndPack explicitly in batch mode.
    public static class PalaceArtBuilder
    {
        const string Art="Assets/Workshop/Art/Parametric/";
        const string Prefabs="Assets/Workshop/Prefabs/Art/";
        const string SceneFile="Assets/Workshop/Scenes/PalaceArtPreview.unity";
        const string Output="Deliverables/Art/Palace_B/";
        const string Log="[PalaceArt] ";
        readonly struct Item
        {
            public readonly string Name;
            public readonly Vector3 Size;
            public readonly int Tris, Resolution;
            public Item(string name,int x,int y,int z,int tris,int res)
            {
                Name=name; Size=new Vector3(x,y,z)*.001f; Tris=tris; Resolution=res;
            }
        }
        readonly struct Spot
        {
            public readonly string Id, Name;
            public readonly Vector3 Seat, Home;
            public Spot(string id,Vector3 seat, Vector3 home)
            {
                Id=id; Name=id.Split('_')[0]; Seat=seat; Home=home;
            }
        }
        static Item[] Items => new Item[]{
            new("Base", 524, 44, 364, 7308, 1024),
            new("Pillar", 54, 132, 54, 7604, 1024),
            new("Frame", 438, 30, 286, 8380, 2048),
            new("Bracket", 507, 48, 355, 29154, 2048),
            new("Roof", 600, 106, 420, 51866, 2048),
            new("Ridge", 292, 40, 25, 6368, 1024),
            new("Paving", 1200, 70, 800, 978, 1024),
            new("Wall", 2000, 2400, 542, 9542, 2048),
            new("Workbench", 1480, 800, 800, 5206, 2048),
            new("Rack", 1300, 1000, 920, 4082, 2048),
            new("Lantern", 328, 728, 284, 19804, 2048),
            new("Sign", 1380, 1742, 430, 3160, 1024),
            new("Stand", 920, 760, 760, 5700, 1024)
        };
        static Spot[] Spots => new Spot[]{
            new("Base_01", new(0.0f, 0.0f, -0.02f), new(-1.6f, 0.71f, -0.22f)),
            new("Pillar_01", new(-0.19f, 0.044f, -0.114f), new(-1.96f, 0.925f, 0.24f)),
            new("Pillar_02", new(0.19f, 0.044f, -0.114f), new(-1.72f, 0.925f, 0.24f)),
            new("Pillar_03", new(-0.19f, 0.044f, 0.114f), new(-1.48f, 0.925f, 0.24f)),
            new("Pillar_04", new(0.19f, 0.044f, 0.114f), new(-1.24f, 0.925f, 0.24f)),
            new("Frame_01", new(0.0f, 0.176f, 0.0f), new(1.91f, 0.71f, -0.22f)),
            new("Bracket_01", new(0.0f, 0.206f, 0.0f), new(1.345f, 0.925f, 0.24f)),
            new("Roof_01", new(0.0f, 0.254f, 0.0f), new(1.36f, 0.71f, -0.22f)),
            new("Ridge_01", new(0.0f, 0.36f, 0.0f), new(1.9f, 0.925f, 0.24f))
        };
        static Dictionary<string,(string,Vector3)> Markers => new(){
            {"Workbench",("AssemblyAnchor",new Vector3(0,.800f,0))},
            {"Sign",("SignAnchor",new Vector3(0,1.149f,-.072f))},
            {"Lantern",("HangAnchor",new Vector3(0,.690f,0))},
            {"Stand",("DisplayAnchor",new Vector3(0,.760f,0))}
        };
        static void Check(bool ok,string msg)
        {
            if(!ok) throw new InvalidOperationException(Log+msg);
        }
        static Transform Node(string name,Transform parent=null, Vector3 pos=default)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=pos;
            return t;
        }
        static GameObject Get(string name)
        {
            var obj=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+name+".prefab");
            Check(obj,"Missing "+name);
            return obj;
        }
        static Transform Place(string kind,Transform parent,Vector3 position,string id=null,float yaw=0)
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(Get(kind),parent);
            if(id!=null) obj.name=id;
            var t=obj.transform;
            t.SetLocalPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            return t;
        }
        static void Save(Transform t)
        {
            string path=Prefabs+t.name+".prefab";
            Check(!File.Exists(path),"Preserving existing prefab: "+path);
            Check(PrefabUtility.SaveAsPrefabAsset(t.gameObject,path),"Save failed: "+path);
            Object.DestroyImmediate(t.gameObject);
        }
        static Texture2D Map(string file, int pixels, bool srgb)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(file);
            Check(imp, "Missing " + file);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.maxTextureSize = pixels;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.alphaSource = srgb ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            imp.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.alphaIsTransparency = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }


        static void Make(Item item)
        {
            string id=item.Name, prefix=Art+id+"/"+id;
            if(id=="Bracket" || File.Exists(Prefabs+id+".prefab")){Verify(item);return;}
            var importer=AssetImporter.GetAtPath(prefix+".fbx") as ModelImporter;
            Check(importer,"FBX "+id);
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importTangents=ModelImporterTangents.None;
            importer.importAnimation=importer.importCameras=importer.importLights=importer.addCollider=false;
            importer.isReadable=false;
            importer.meshCompression=ModelImporterMeshCompression.Off;
            importer.SaveAndReimport();
            var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+".fbx");
            Check(fbx && fbx.GetComponentInChildren<MeshFilter>(),"Invalid FBX "+id);
            var mesh=fbx.GetComponentInChildren<MeshFilter>().sharedMesh;
            Check(mesh&&mesh.subMeshCount==1,"Missing mesh "+id);
            var color=Map(prefix+"_BaseColor.png",item.Resolution,true);
            var mask=Map(prefix+"_Mask.png",item.Resolution,false);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(prefix+".mat");
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,prefix+".mat");
            }
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BaseMap",color);
            mat.SetTexture("_MetallicGlossMap",mask);
            mat.SetTexture("_OcclusionMap",mask);
            mat.SetFloat("_Metallic",1f);
            mat.SetFloat("_Smoothness",1f);
            mat.SetFloat("_OcclusionStrength",.82f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            mat.enableInstancing=true;
            EditorUtility.SetDirty(mat);
            var root=Node(id);
            var visual=Node("Visual",root);
            visual.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            visual.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(Markers.TryGetValue(id,out var m)) Node(m.Item1,root,m.Item2);
            Save(root);
            Verify(item);
        }

        static void VisualOnly(Transform root)
        {
            Check(root.gameObject.activeSelf && root.localScale==Vector3.one &&
                  root.localPosition==Vector3.zero && root.localRotation==Quaternion.identity,root.name+" transform");
            Check(root.GetComponentsInChildren<Component>(true).All(x=>x is Transform || x is MeshRenderer || x is MeshFilter),root.name+" component");
        }
        static void Verify(Item item)
        {
            var root=Get(item.Name).transform;
            VisualOnly(root);
            var visual=root.Find("Visual");
            Check(visual && root.GetComponentsInChildren<MeshRenderer>().Length==1,item.Name+" Visual");
            var r=visual.GetComponent<MeshRenderer>();
            var mesh=visual.GetComponent<MeshFilter>().sharedMesh;
            var mat=r.sharedMaterial;
            Check(mesh && mesh.subMeshCount==1 && mesh.GetIndexCount(0)==item.Tris*3,item.Name+" triangle count");
            Check(mesh.normals.Length==mesh.vertexCount && mesh.uv.Length==mesh.vertexCount,item.Name+" mesh data");
            Check(mat && mat.shader.isSupported && mat.shader.name=="Universal Render Pipeline/Lit",item.Name+" material");
            foreach(string key in new[]{"_BaseMap","_MetallicGlossMap","_OcclusionMap"})
            {
                var map=mat.GetTexture(key);
                Check(map && map.name.StartsWith(item.Name+"_",StringComparison.Ordinal) && map.width==item.Resolution && map.height==item.Resolution,item.Name+" "+key);
            }
            var b=mesh.bounds;
            var min=visual.TransformPoint(b.min);
            Check((Vector3.Scale(b.size,visual.lossyScale)-item.Size).magnitude<.000025f &&
                (min+new Vector3(item.Size.x*.5f,0,item.Size.z*.5f)).magnitude<.000025f,item.Name+" dimensions "+b);
            if(Markers.TryGetValue(item.Name,out var m))
            {
                var anchor=root.Find(m.Item1);
                Check(anchor && anchor.localPosition==m.Item2 && anchor.lossyScale==Vector3.one && anchor.childCount==0 && anchor.GetComponents<Component>().Length==1,m.Item1);
            }
            Debug.Log(Log+$"OK {item.Name}: {mesh.GetIndexCount(0)/3} triangles, {mesh.vertexCount} vertices, {b.size:F5}, {item.Resolution} px");
        }
        static void Provide()
        {
            if(!File.Exists(Prefabs+"PalaceReference.prefab"))
            {
                var root=Node("PalaceReference");
                var parent=Node("AssemblyRoot",root);
                foreach(var p in Spots) Place(p.Name,parent,p.Seat,p.Id);
                Save(root);
            }
            if(!File.Exists(Prefabs+"TrayRoot.prefab"))
            {
                var tray=Node("TrayRoot");
                foreach(var p in Spots) Node(p.Id,tray,p.Home);
                Save(tray);
            }
        }
        static void VerifySet()
        {
            var palace=Get("PalaceReference").transform;
            var tray=Get("TrayRoot").transform;
            var root=palace.Find("AssemblyRoot");
            VisualOnly(palace);VisualOnly(tray);VisualOnly(root);
            Check(root.childCount==9 && tray.childCount==9,"Nine IDs per root");
            foreach(var part in Spots)
            {
                var a=root.Find(part.Id);var h=tray.Find(part.Id);
                Check(a && h && a.localPosition==part.Seat && h.localPosition==part.Home && a.localScale==Vector3.one &&
                    h.localScale==Vector3.one && a.localRotation==Quaternion.identity && h.localRotation==Quaternion.identity &&
                    h.childCount==0 && h.GetComponents<Component>().Length==1,part.Id+" positioning");
                var original=PrefabUtility.GetCorrespondingObjectFromSource(a.gameObject);
                Check(original && AssetDatabase.GetAssetPath(original)==Prefabs+part.Name+".prefab",part.Id+" link");
            }
            var type=typeof(PalaceArtBuilder).Assembly.GetType("Workshop.Integration.Editor.WorkshopLayout");
            var validate=type?.GetMethod("ValidateInputs",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
            if(validate!=null){validate.Invoke(null,null); Debug.Log(Log+"WorkshopLayout.ValidateInputs passed");}
            Debug.Log(Log+"Nine nested instances, nine empty homes and four anchors verified");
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
            camera.transform.SetPositionAndRotation(center - rot * Vector3.forward * 6.2f, rot);
            camera.orthographic = true;
            camera.orthographicSize = height * .5f;
        }


        static void Room()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var yard=Node("Courtyard");
            var tile=Node("Paving",yard);
            for(int x=-3;x<3;x++)for(int z=-5;z<4;z++)
                Place("Paving",tile,new Vector3((x+.5f)*1.2f,-.07f,(z+.5f)*.8f));
            var walls=Node("Walls",yard);
            for(int j=-2;j<2;j++)Place("Wall",walls,new Vector3(2*j+1,0,3));
            foreach(int sign in new[]{-1,1})
            {
                for(int j=-1;j<=1;j++)Place("Wall",walls,new Vector3(3.5f*sign,0,2*j),null,-90*sign);
                Place("Lantern",yard,new Vector3(2.32f*sign,1.45f,2.58f));
            }
            var stand=Place("Stand",yard,new Vector3(.90f,0,1.14f),"Stand",18);
            Place("PalaceReference",yard,stand.Find("DisplayAnchor").position,"DisplayPalace",18);
            Place("Sign",yard,new Vector3(-.91f,0,1.14f),"Sign",-19);
            var racks=Node("Racks");
            Place("Rack",racks,new Vector3(-1.6f,0,0),"Left");
            Place("Rack",racks,new Vector3(1.6f,0,0),"Right");
            var tray=Place("TrayRoot",null,Vector3.zero);
            var homePieces=Node("Pieces",racks);
            foreach(var p in Spots) Place(p.Name,homePieces,tray.Find(p.Id).position,p.Id);
            var table=Place("Workbench",null,Vector3.zero);
            Place("PalaceReference",null,table.Find("AssemblyAnchor").position);
            var studio=Node("PreviewLighting");
            var key=Lamp(studio,"Key",new Vector3(44,29,0),.79f,new Color(1,.96f,.89f));
            key.shadows=LightShadows.Soft;
            key.shadowStrength=.65f;
            key.shadowNormalBias=.14f;
            key.shadowBias=.045f;
            Lamp(studio,"Fill",new Vector3(19,-51,0),.46f,new Color(.84f,.93f,1f));
            Lamp(studio,"Rim",new Vector3(41,-141,0),.31f,new Color(1,.94f,.84f));
            RenderSettings.sun=key;
            RenderSettings.skybox=null;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.49f,.51f,.56f);
            RenderSettings.reflectionIntensity=.42f;
            RenderSettings.fog=false;
            var cam=Node("PreviewCamera",studio).gameObject.AddComponent<Camera>();
            cam.tag="MainCamera";
            cam.nearClipPlane=.015f;
            cam.farClipPlane=20f;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.86f,.90f,.93f);
            cam.allowHDR=true;
            var extra=cam.GetUniversalAdditionalCameraData();
            extra.allowXRRendering=false;
            extra.renderPostProcessing=false;
            SetView(cam);
            Check(EditorSceneManager.SaveScene(scene,SceneFile),"Save scene");
        }
        static void SetView(Camera cam)
        {
            cam.orthographic=false;
            cam.fieldOfView=40;
            cam.transform.position=new Vector3(0,1.89f,-4.05f);
            cam.transform.LookAt(new Vector3(0,.825f,.36f));
        }

        static void Fit(Camera cam,Transform obj,float yaw,float pitch,float aspect,float margin=1.13f)
        {
            var rot=Quaternion.Euler(pitch,yaw,0);
            var inverse=Quaternion.Inverse(rot);
            var low=Vector3.one*1e6f;var high=-low;
            foreach(var m in obj.GetComponentsInChildren<MeshFilter>())
            {
                var matrix=Matrix4x4.Rotate(inverse)*m.transform.localToWorldMatrix;
                foreach(var p in m.sharedMesh.vertices)
                {
                    var q=matrix.MultiplyPoint3x4(p);
                    low=Vector3.Min(low,q);high=Vector3.Max(high,q);
                }
            }
            var size=high-low;
            Frame(cam,rot*((high+low)*.5f),yaw,pitch,Mathf.Max(size.x/aspect,size.y)*margin);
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
                Debug.Log("[PalaceArt] Rendered " + path);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(final);
                RenderTexture.ReleaseTemporary(aa);
                Object.DestroyImmediate(image);
            }
        }


        static void Capture()
        {
            Directory.CreateDirectory(Output+"Unity/Items");
            EditorSceneManager.OpenScene(SceneFile,OpenSceneMode.Single);
            var cam=GameObject.Find("PreviewCamera").GetComponent<Camera>();
            var palace=GameObject.Find("PalaceReference").transform;
            var parts=palace.Find("AssemblyRoot");
            var yard=GameObject.Find("Courtyard");
            var racks=GameObject.Find("Racks");
            var bench=GameObject.Find("Workbench");
            var prev=ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation=false;
                Check(palace.position==new Vector3(0,.8f,0),"Bench offset");
                foreach(var spot in Spots)
                {
                    var placed=parts.Find(spot.Id);
                    var home=racks.transform.Find("Pieces/"+spot.Id);
                    Check(placed && home && placed.localPosition==spot.Seat && home.position==spot.Home,"Preview pose "+spot.Id);
                    var seated=placed.GetComponentInChildren<Renderer>().bounds;
                    var tray=home.GetComponentInChildren<Renderer>().bounds;
                    Check(Mathf.Abs(seated.min.y-.8f-spot.Seat.y)<.00005f && Mathf.Abs(tray.min.y-spot.Home.y)<.00005f,"Footing "+spot.Id);
                }
                SetView(cam);
                Render(cam,"Courtyard",2112,1188);
                yard.SetActive(false);
                var bg=GameObject.CreatePrimitive(PrimitiveType.Cube);
                bg.name="TemporaryBackdrop";
                bg.transform.localScale=new Vector3(60,.02f,60);
                bg.transform.position=new Vector3(0,-.0102f,0);
                var matte=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                matte.SetColor("_BaseColor",new Color(.80f,.82f,.81f));matte.SetFloat("_Smoothness",.06f);
                bg.GetComponent<MeshRenderer>().sharedMaterial=matte;
                Frame(cam,new Vector3(0,.52f,0),0,19,1.84f);
                Render(cam,"Racks",2400,900);
                Frame(cam,new Vector3(0,.56f,0),0,90,1.52f);
                Render(cam,"TrayTop",2400,760);
                foreach(var side in new[]{-1,1})
                {
                    Frame(cam,new Vector3(side*1.6f,.54f,0),-16*side,21,1.48f);
                    Render(cam,side<0?"RackLeft":"RackRight",1440,1220);
                }
                racks.SetActive(false);bench.SetActive(false);
                palace.position=Vector3.zero;
                Fit(cam,palace,-24,17,1.4f,1.16f);
                Render(cam,"Palace",2100,1500);
                bg.SetActive(false);
                Fit(cam,palace,0,0,1.6f);
                Render(cam,"Front",1920,1200);
                Fit(cam,palace,90,0,1.25f);
                Render(cam,"Side",1500,1200);
                bg.SetActive(true);
                foreach(var spot in Spots)
                {
                    float lift=Array.FindIndex(Items,i=>i.Name==spot.Name)*.088f;
                    parts.Find(spot.Id).localPosition+=Vector3.up*lift;
                }
                Fit(cam,palace,-23,14,.88f,1.10f);
                Render(cam,"Exploded",1584,1800);
                palace.gameObject.SetActive(false);
                foreach(var item in Items)
                {
                    var obj=Place(item.Name,null,Vector3.zero);
                    float angle=item.Name switch{"Paving"=>40,"Base"=>29,"Roof"=>22,"Frame"=>20,"Sign"=>6,"Ridge"=>8,"Wall"=>12,"Lantern"=>6,"Pillar"=>9,"Workbench"=>22,_=>16};
                    float yaw=item.Name switch{"Sign"=>-12,"Ridge"=>-17,"Wall"=>-23,"Pillar"=>-11,_=>-26};
                    Fit(cam,obj,yaw,angle,4f/3f,1.14f);
                    Render(cam,"Items/"+item.Name,1440,1080);
                    Object.DestroyImmediate(obj.gameObject);
                }
                Object.DestroyImmediate(matte);Object.DestroyImmediate(bg);
            }
            finally { ShaderUtil.allowAsyncCompilation=prev; }
        }
        public static void Build()
        {
            Check(Application.isBatchMode,"Batch only");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            foreach(var item in Items)Make(item);
            Provide();
            AssetDatabase.SaveAssets();
            VerifySet();
            if(!File.Exists(SceneFile)) Room();
            VerifyAndPack();
        }
        public static void VerifyAndPack()
        {
            Check(Application.isBatchMode,"Batch only");
            foreach(var item in Items)Verify(item);
            VerifySet();
            Capture();
            var paths=AssetDatabase.GetDependencies(SceneFile,true)
              .Where(p=>p==SceneFile||p.StartsWith(Art,StringComparison.Ordinal)||p.StartsWith(Prefabs,StringComparison.Ordinal))
              .Where(p=>!p.EndsWith(".cs")).Distinct().ToArray();
            Check(paths.Length==68 && paths.Count(p=>p.EndsWith(".prefab"))==15 && paths.Count(p=>p.EndsWith(".fbx"))==13 &&
                paths.Count(p=>p.EndsWith(".png"))==26 && paths.Count(p=>p.EndsWith(".mat"))==13,"Unexpected dependencies "+string.Join(", ",paths));
            UnityEditor.AssetPackage.Package.Export(new UnityEditor.AssetPackage.ExportPackageParameters(
                paths,Output+"Palace_B_URP.unitypackage","",ExportPackageOptions.Default));
            Debug.Log(Log+"PASS | Exported "+paths.Length+" assets");
        }
    }
}
