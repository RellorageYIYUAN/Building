using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace Workshop.Art
{
    // Explicit, editor-only batch procedure. No scene is written or attached to the game.
    public static class UISkinCheck
    {
        const string Src = "Assets/Workshop/Art/UI/";
        const string Out = "Deliverables/Art/UI_B/";
        const string Images = Out + "Unity/";
        [Serializable] class Spec
        {
            public string name = "", kind = "";
            public int width = 0, height = 0;
            public int[] border = null;
            public Vector4 Border => new Vector4(border[0],border[1],border[2],border[3]);
            public string Path => Src + name + ".png";
        }
        [Serializable] class Doc { public Spec[] sprites = null; }
        static void Require(bool ok, string info)
        {
            if (!ok) throw new InvalidOperationException("[UI_B] " + info);
        }
        static Spec[] Read()
        {
            Require(Application.isBatchMode,"Batch use only");
            var a = JsonUtility.FromJson<Doc>("{\"sprites\":" + File.ReadAllText(Out+"sprites.json") + "}").sprites;
            Require(a.Length==18 && a.Select(z=>z.name).Distinct().Count()==18, "Bad manifest");
            return a;
        }
        static void Import(Spec s)
        {
            var imp = AssetImporter.GetAtPath(s.Path) as TextureImporter;
            Require(imp, s.Path);
            imp.textureType=TextureImporterType.Sprite;
            imp.spriteImportMode=SpriteImportMode.Single;
            imp.alphaSource=TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency=true;
            imp.sRGBTexture=true;
            imp.npotScale=TextureImporterNPOTScale.None;
            imp.maxTextureSize=Mathf.Max(256,Mathf.NextPowerOfTwo(Mathf.Max(s.width,s.height)));
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.wrapMode=TextureWrapMode.Clamp;
            imp.isReadable=false;
            imp.mipmapEnabled=true;
            imp.mipmapFilter=TextureImporterMipFilter.BoxFilter;
            imp.filterMode=FilterMode.Trilinear;
            imp.anisoLevel=s.kind=="floor"?8:2;
            var t = new TextureImporterSettings();
            imp.ReadTextureSettings(t);
            t.spriteMeshType=SpriteMeshType.FullRect;
            t.spriteGenerateFallbackPhysicsOutline=false;
            t.spriteAlignment=(int)SpriteAlignment.Center;
            imp.SetTextureSettings(t);
            imp.spritePixelsPerUnit=100;
            imp.spriteBorder=s.Border;
            imp.SaveAndReimport();
        }
        static void Verify(Spec s)
        {
            var imp=AssetImporter.GetAtPath(s.Path) as TextureImporter;
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(s.Path);
            Require(imp && sprite && sprite.texture && imp.spriteImportMode==SpriteImportMode.Single, "Import "+s.name);
            Require(sprite.texture.width==s.width && sprite.texture.height==s.height && sprite.rect.size==new Vector2(s.width,s.height),"Size "+s.name);
            Require(sprite.border==s.Border && sprite.pixelsPerUnit==100 && sprite.vertices.Length==4, "Border or quad "+s.name);
            Require(imp.alphaIsTransparency && imp.sRGBTexture && imp.mipmapEnabled && !imp.isReadable && imp.wrapMode==TextureWrapMode.Clamp && imp.DoesSourceTextureHaveAlpha(),"Import flags "+s.name);
            Debug.Log($"[UI_B] OK {s.name} {s.width}x{s.height} {sprite.border}  {sprite.texture.format}");
        }
        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.gameObject.layer=5;
            t.sizeDelta=new Vector2(w,h);
            t.anchoredPosition=new Vector2(x,-y);
            return t;
        }
        static Image Put(Transform parent,string name,float x,float y,float w,float h)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Src+name+".png");
            Require(sprite,name);
            var img=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            img.sprite=sprite;
            img.type=sprite.border==Vector4.zero?Image.Type.Simple:Image.Type.Sliced;
            img.raycastTarget=false;
            if(img.type==Image.Type.Sliced)
                Require(w>sprite.border.x+sprite.border.z && h>sprite.border.y+sprite.border.w,name+" center collapsed");
            return img;
        }
        static Color Col(string hex)
        {
            Require(ColorUtility.TryParseHtmlString("#"+hex,out var c),hex);
            return c;
        }
        sealed class Demo
        {
            public Font Regular, Serif;
            public Camera Cam;
            public RectTransform Root;
            public void Sheet(int w,int h)
            {
                if(Root)Object.DestroyImmediate(Root.gameObject);
                Root=Rect(null,"Temporary UI",0,0,w,h);
                var canvas=Root.gameObject.AddComponent<Canvas>();
                canvas.renderMode=RenderMode.WorldSpace;
                canvas.worldCamera=Cam;
                canvas.referencePixelsPerUnit=100;
                Root.localScale=Vector3.one*.001f;
                Cam.transform.SetPositionAndRotation(new Vector3(0,0,-1.5f),Quaternion.identity);
                Cam.orthographic=true;
                Cam.orthographicSize=h*.0005f;
                Cam.backgroundColor=Col("E6E0CE");
            }
            public Text Type(Transform group, string s, float x, float y, int size, int width,
                string color="193F41",bool headline=false)
            {
                var txt=Rect(group,"Sample text",x,y,width,size*1.6f).gameObject.AddComponent<Text>();
                txt.font=headline?Serif:Regular;
                txt.fontStyle=headline?FontStyle.Bold:FontStyle.Normal;
                txt.fontSize=size;
                txt.text=s;
                txt.color=Col(color);
                txt.alignment=TextAnchor.MiddleCenter;
                txt.raycastTarget=false;
                txt.horizontalOverflow=HorizontalWrapMode.Overflow;
                txt.verticalOverflow=VerticalWrapMode.Overflow;
                Require(txt.preferredWidth<=width+2,$"Label overflow {s} ({txt.preferredWidth}/{width})");
                return txt;
            }
            public void Button(Transform t,string text,string scheme,float x,float y,int width,string mode="Normal")
            {
                Put(t,"Button"+scheme+"_"+mode,x,y,width,148);
                Type(t,text,x,y-2,width>300?62:60,width-136,"FFFFFF");
            }
            public void Board(Transform t, int view)
            {
                Put(t,new[]{"PanelOpening","PanelOrder","PanelComplete"}[view],0,0,1100,800);
                if(view==1)
                {
                    Put(t,"Auspice",-316,-313,225,45);
                    Put(t,"Auspice",316,-313,225,45).rectTransform.localScale=new Vector3(-1,1,1);
                    Type(t,"营 造 工 单",0,-313,39,370,"A03426");
                    Type(t,"连额枋",0,-199,99,780,"193F41",true);
                    Type(t,"第 3 / 6 步     ·     已装 5 / 9",0,-85,47,800,"983722");
                    for(int k=0;k<9;k++) Put(t,k<5?"StepFilled":"StepEmpty",(k-4)*57,-11,34,34);
                    Put(t,"HintBox",0,103,1000,120);
                    Type(t,"哪一件能把四根柱子横向连起来？",0,103,48,900);
                    Button(t,"提示","Jade",-330,263,286,"Highlighted");
                    Button(t,"找回","Jade",0,263,286);
                    Button(t,"重置","Red",330,263,286);
                }
                else
                {
                    bool opening=view==0;
                    Put(t,"PalaceCloud",0,-244,690,230);
                    Type(t,opening?"紫禁营造师":"营造完成",0,-59,106,880,"193F41",true);
                    Type(t,opening?"宫 廷 营 造 工 坊":"已装 9 / 9     ·     用时 02′ 16″",0,52,46,880,"9F3222");
                    Type(t,opening?"握持取件，松手入槽，扳机点选":"正脊就位，绕到另一侧看看吧。",0,133,43,940);
                    Button(t,opening?"开始营造":"再来一轮","Red",0,263,580);
                }
            }
            public void Render(string name,int w,int h)
            {
                Canvas.ForceUpdateCanvases();
                foreach(var txt in Root.GetComponentsInChildren<Text>())
                    Require(txt.font && txt.preferredWidth>1 && txt.canvasRenderer.materialCount>0,"Missing sample label: "+txt.text);
                foreach(var img in Root.GetComponentsInChildren<Image>())
                    Require(img.sprite && img.canvasRenderer.materialCount>0 && !img.raycastTarget, "Image "+img.name);
                var aa=RenderTexture.GetTemporary(2*w,2*h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var dst=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var old=RenderTexture.active;
                var image=new Texture2D(w,h,TextureFormat.RGB24,false,false);
                try
                {
                    Cam.aspect=w/(float)h;
                    var request=new UniversalRenderPipeline.SingleCameraRequest{destination=aa};
                    RenderPipeline.SubmitRenderRequest(Cam,request);
                    Canvas.ForceUpdateCanvases();
                    RenderPipeline.SubmitRenderRequest(Cam,request);
                    aa.filterMode=FilterMode.Bilinear;
                    Graphics.Blit(aa,dst);
                    RenderTexture.active=dst;
                    image.ReadPixels(new Rect(0,0,w,h),0,0);
                    image.Apply();
                    File.WriteAllBytes(Images+name+".png",image.EncodeToPNG());
                    Debug.Log("[UI_B] Rendered "+name);
                }
                finally
                {
                    RenderTexture.active=old;
                    RenderTexture.ReleaseTemporary(dst);RenderTexture.ReleaseTemporary(aa);
                    Object.DestroyImmediate(image);
                }
            }

            public void Triptych()
            {
                Sheet(2300,1220);
                Board(Rect(Root,"Opening",-562,-172,1100,800),0);
                Board(Rect(Root,"Order",562,-172,1100,800),1);
                for(int k=0;k<3;k++)
                {
                    var m=new[]{"Normal","Highlighted","Pressed"}[k];
                    int x=(k-1)*748;
                    Button(Root,"提示","Jade",x-195,363,286,m);
                    Button(Root,"重置","Red",x-195,519,286,m);
                    Put(Root,"Floor_"+m,x+142,417,256,256);
                    Type(Root,new[]{"普通","悬停","按下"}[k],x+142,571,28,280);
                }
                Render("Overview",2300,1220);
                Sheet(1240,920);
                for(int i=0;i<3;i++)
                {
                    var t=Rect(Root,"Sample",0,0,1100,800);
                    Board(t,i);
                    Render(new[]{"Opening","Order","Complete"}[i],1240,920);
                    Object.DestroyImmediate(t.gameObject);
                }
                Put(Root,"PanelOrder",0,0,1100,800);
                Type(Root,"构件小识",0,-285,67,740,"193F41",true);
                Put(Root,"KnowledgeCard",0,-64,1000,248);
                Type(Root,"斗栱",0,-116,60,820,"9C3722",true);
                Type(Root,"斗与栱层层出挑，托住向外伸出的屋檐。",0,-18,43,905);
                Put(Root,"HintBox",0,155,1000,120);
                Type(Root,"额枋连接柱头，正吻立于正脊两端。",0,155,46,900);
                Put(Root,"Auspice",0,281,288,58);
                Render("Knowledge",1240,920);
            }
            public void AtSign()
            {
                // Work only in the optional, unsaved B art preview.
                var scene="Assets/Workshop/Scenes/PalaceArtPreview.unity";
                if(!File.Exists(scene))return;
                EditorSceneManager.OpenScene(scene,OpenSceneMode.Single);
                // Scene changes may release the transient OS font objects.
                Fonts();
                Cam=GameObject.Find("PreviewCamera").GetComponent<Camera>();
                var sign=GameObject.Find("Courtyard/Sign").transform;
                // Match the display plinth height in WorkshopLayout for this in-memory test only.
                sign.position+=Vector3.up*.28f;
                var anchor=sign.Find("SignAnchor");
                Require(anchor && anchor.localPosition==new Vector3(0,1.149f,-.072f),"SignAnchor mismatch");
                Sheet(1100,800);
                Root.SetParent(anchor,false);
                Root.localPosition=new Vector3(0,0,-.0015f);
                Root.localRotation=Quaternion.identity;
                Cam.orthographic=false;
                Cam.fieldOfView=38;
                Cam.transform.position=anchor.TransformPoint(new Vector3(.108f,.19f,-1.64f));
                Cam.transform.LookAt(anchor.position);
                Board(Root,1);
                Render("Sign",1728,1152);
                Object.DestroyImmediate(Root.gameObject);
                Sheet(1100,800);
                Root.SetParent(anchor,false);
                Root.localPosition=new Vector3(0,0,-.0015f);
                Root.localRotation=Quaternion.identity;
                Board(Root,0);
                Cam.orthographic=false;
                Cam.fieldOfView=39;
                Cam.transform.position=anchor.TransformPoint(new Vector3(.23f,.18f,-1.74f));
                Cam.transform.LookAt(anchor.position);
                Render("SignOpening",1728,1152);
                Object.DestroyImmediate(Root.gameObject);
                Sheet(1700,580);
                Root.localRotation=Quaternion.Euler(90,0,0);
                Root.localPosition=new Vector3(0,.006f,-1.55f);
                for(int k=0;k<3;k++) Put(Root,new[]{"Floor_Normal","Floor_Highlighted","Floor_Pressed"}[k],(k-1)*558,0,400,400);
                Cam.transform.position=new Vector3(0,1.18f,-2.35f);
                Cam.transform.LookAt(Root.position);
                Cam.orthographic=true;
                Cam.orthographicSize=.34f;
                Render("Floor",1800,680);
            }
            public void Fonts()
            {
                if(Regular) Object.DestroyImmediate(Regular);
                if(Serif) Object.DestroyImmediate(Serif);
                Regular=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Noto Sans CJK SC"},60);
                Serif=Font.CreateDynamicFontFromOSFont(new[]{"SimSun","Microsoft YaHei","Noto Serif CJK SC"},96);
                Require(Regular && Serif,"Missing Chinese fonts");
            }
        }
        public static void Build()
        {
            var entries=Read();
            foreach(var s in entries)Import(s);
            AssetDatabase.SaveAssets();
            VerifyAndPack();
        }
        public static void VerifyAndPack()
        {
            var entries=Read();
            foreach(var s in entries)Verify(s);
            Directory.CreateDirectory(Images);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var asyncShaders=ShaderUtil.allowAsyncCompilation;
            var demo=new Demo();
            try
            {
                ShaderUtil.allowAsyncCompilation=false;
                demo.Fonts();
                demo.Cam=new GameObject("UICamera").AddComponent<Camera>();
                demo.Cam.clearFlags=CameraClearFlags.SolidColor;
                demo.Cam.nearClipPlane=.01f;
                demo.Cam.farClipPlane=16f;
                var extra=demo.Cam.GetUniversalAdditionalCameraData();
                extra.allowXRRendering=false;
                extra.renderPostProcessing=false;
                demo.Triptych();
                demo.AtSign();
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation=asyncShaders;
                if(demo.Root)Object.DestroyImmediate(demo.Root.gameObject);
                if(demo.Regular)Object.DestroyImmediate(demo.Regular);
                if(demo.Serif)Object.DestroyImmediate(demo.Serif);
            }
            UnityEditor.AssetPackage.Package.Export(new UnityEditor.AssetPackage.ExportPackageParameters(
                entries.Select(s=>s.Path).ToArray(),Out+"UI_B_URP.unitypackage","",ExportPackageOptions.Default));
            Debug.Log("[UI_B] PASS 18 sprites and metadata. No scenes or scripts included.");
        }
    }
}
