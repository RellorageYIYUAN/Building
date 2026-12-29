using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace Workshop.BArt
{
    public static partial class R2Studio
    {
        const string Icons="Assets/Workshop/Art/UI/Round2/";
        const string Out="Deliverables/Art/Round2/";
        const string ScenePath="Assets/Workshop/Scenes/R2ArtPreview.unity";
        const string Lamps="Assets/Workshop/Art/Round2/Lighting/";
        static void Require(bool test,string detail)
        {
            if(!test)throw new InvalidOperationException("[B2] "+detail);
        }
        static void Prepare()
        {
            Require(Application.isBatchMode && File.Exists("B-art-sandbox"), "Run only inside the marked, disposable art copy");
            foreach(string s in new[]{Out,Folder,Art+"Round2",Icons,Lamps})Directory.CreateDirectory(s);
            AssetDatabase.Refresh();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            ShaderUtil.allowAsyncCompilation=false;
        }
        static Transform Spawn(string path,Vector3 position=default,Transform parent=null)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(prefab,"Prefab "+path);
            var t=((GameObject)PrefabUtility.InstantiatePrefab(prefab,parent)).transform;
            t.localPosition=position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            return t;
        }
        static Color Hex(string c)
        {
            Require(ColorUtility.TryParseHtmlString("#"+c,out var col),c);
            return col;
        }
        static Camera Studio()
        {
            var root=Node(null,"Studio");
            var l=Node(root,"Key").gameObject.AddComponent<Light>();
            l.type=LightType.Directional;l.intensity=1.18f;l.color=Hex("fff0d6");
            l.transform.rotation=Quaternion.Euler(38,32,0);
            l.shadows=LightShadows.Soft;l.shadowStrength=.5f;l.shadowNormalBias=.08f;l.shadowBias=.04f;
            RenderSettings.sun=l;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=Hex("989da4");
            RenderSettings.skybox=null;RenderSettings.fog=false;
            var cam=Node(root,"ArtCamera").gameObject.AddComponent<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Hex("e8e5d9");
            cam.nearClipPlane=.01f;cam.farClipPlane=80;cam.allowHDR=false;
            var d=cam.GetUniversalAdditionalCameraData();
            d.allowXRRendering=false;d.renderPostProcessing=false;
            return cam;
        }
        static void Focus(Camera cam,Vector3 pos,Vector3 target,float fov)
        {
            cam.orthographic=false;cam.fieldOfView=fov;
            cam.transform.position=pos;cam.transform.LookAt(target);
        }
        static void Ortho(Camera cam,Vector3 center,float yaw,float pitch,float height)
        {
            var q=Quaternion.Euler(pitch,yaw,0);
            cam.orthographic=true;cam.orthographicSize=height*.5f;
            cam.transform.SetPositionAndRotation(center-q*Vector3.forward*8,q);
        }
        static Texture2D Photo(Camera camera,int w,int h,bool linear=false,int aa=2)
        {
            var space=linear?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB;
            var big=RenderTexture.GetTemporary(w*aa,h*aa,24,RenderTextureFormat.ARGB32,space);
            var small=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,space);
            var old=RenderTexture.active;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false,linear);
            try
            {
                camera.aspect=w/(float)h;
                var req=new UniversalRenderPipeline.SingleCameraRequest{destination=big};
                RenderPipeline.SubmitRenderRequest(camera,req);RenderPipeline.SubmitRenderRequest(camera,req);
                big.filterMode=FilterMode.Bilinear;Graphics.Blit(big,small);
                RenderTexture.active=small;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();return tex;
            }
            finally {RenderTexture.active=old;RenderTexture.ReleaseTemporary(small);RenderTexture.ReleaseTemporary(big);}
        }
        static void Shot(Camera c,string file,int w=1440,int h=1080)
        {
            var t=Photo(c,w,h);File.WriteAllBytes(Out+file+".png",t.EncodeToPNG());Object.DestroyImmediate(t);
            Debug.Log("[B2] Rendered "+file);
        }
        static Texture2D Texture(string file,bool sprite=false,bool srgb=true)
        {
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(file);
            imp.textureType=sprite?TextureImporterType.Sprite:TextureImporterType.Default;
            if(sprite)
            {
                imp.spriteImportMode=SpriteImportMode.Single;
                imp.spritePixelsPerUnit=100;
                var ts=new TextureImporterSettings();imp.ReadTextureSettings(ts);
                ts.spriteMeshType=SpriteMeshType.FullRect;ts.spriteAlignment=(int)SpriteAlignment.Center;
                ts.spriteGenerateFallbackPhysicsOutline=false;imp.SetTextureSettings(ts);
            }
            imp.alphaSource=TextureImporterAlphaSource.FromInput;
            imp.sRGBTexture=srgb;imp.alphaIsTransparency=sprite;imp.npotScale=TextureImporterNPOTScale.None;
            imp.maxTextureSize=2048;imp.isReadable=false;imp.mipmapEnabled=!sprite;
            imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=sprite?FilterMode.Bilinear:FilterMode.Trilinear;
            imp.textureCompression=sprite?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }
        static void Thumb(Camera cam,string kind,float yaw,float angle)
        {
            var part=Spawn(Art+kind+".prefab");
            var q=Quaternion.Euler(angle,yaw,0);var inv=Quaternion.Inverse(q);
            var low=Vector3.one*999;var high=-low;
            foreach(var m in part.GetComponentsInChildren<MeshFilter>())
                foreach(var v in m.sharedMesh.vertices)
                {
                    var p=inv*m.transform.TransformPoint(v);
                    low=Vector3.Min(low,p);high=Vector3.Max(high,p);
                }
            var dim=high-low;Ortho(cam,q*((low+high)*.5f),yaw,angle,Mathf.Max(dim.x,dim.y)*1.116f);
            // Reconstruct coverage in linear space from two clear colours. No floor, shadow plane or matte.
            Color32[] Pass(Color background)
            {
                cam.backgroundColor=background;var t=Photo(cam,1024,1024,true);
                var pixels=t.GetPixels32();Object.DestroyImmediate(t);return pixels;
            }
            var dark=Pass(Color.black);var light=Pass(Color.white);
            var result=new Texture2D(512,512,TextureFormat.RGBA32,false);
            var output=new Color32[512*512];
            for(int y=0;y<512;y++)for(int x=0;x<512;x++)
            {
                Color bg=Color.clear,wg=Color.clear;
                for(int k=0;k<4;k++)
                {
                    int j=1024*(2*y+k/2)+2*x+k%2;
                    bg+=(Color)dark[j];wg+=(Color)light[j];
                }
                var delta=(wg-bg)*.25f;
                float a=Mathf.Clamp01(1-(delta.r+delta.g+delta.b)/3);
                if(a<.012f)continue;
                Color color=(bg*(.25f/a)).gamma;
                color.a=a;output[y*512+x]=color;
            }
            Require(output[0].a==0 && output.Any(p=>p.a>250),"Alpha "+kind);
            if(kind=="Frame"||kind=="Bracket")Require(output[256*512+256].a==0,"Opening "+kind);
            result.SetPixels32(output);result.Apply();
            string path=Icons+"Codex_"+kind+".png";
            File.WriteAllBytes(path,result.EncodeToPNG());Object.DestroyImmediate(result);
            Object.DestroyImmediate(part.gameObject);
            Texture(path,true);
            Debug.Log("[B2] Transparent thumbnail "+kind);
            cam.backgroundColor=Hex("e8e5d9");
        }
        static void GateViews(Camera cam,Transform root,string prefix)
        {
            var pivot=root.Find("LeafPivot");
            Ortho(cam,root.position+Vector3.up*1.5f,0,0,3.4f);Shot(cam,prefix+"Closed",1120,1360);
            pivot.localRotation=Quaternion.Euler(0,-65,0);
            Ortho(cam,root.position+new Vector3(0,1.45f,.15f),11,16,3.8f);
            Shot(cam,prefix+"Open65",1220,1320);
            pivot.localRotation=Quaternion.Euler(0,-95,0);
            Ortho(cam,root.position+new Vector3(0,1.5f,.4f),24,21,4);
            Shot(cam,prefix+"Open95",1220,1320);
            pivot.localRotation=Quaternion.identity;
        }
        public static void First()
        {
            Prepare(); Gate(true);
            var c=Studio();var obj=Spawn(Door);
            GateViews(c,obj,"Draft");
            Object.DestroyImmediate(obj.gameObject);
            Thumb(c,"Frame",-25,32);Texture(Icons+"MarkerNeutral.png",true);
            Debug.Log("[B2] Sample PASS");
        }
    }
}
