using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Workshop.BArt
{
    public static partial class R2Studio
    {
        static void Setup()
        {
            var cam=Studio();
            cam.backgroundColor=Hex("dbe5e9");
            var stage=Node(null,"B_Review");
            Spawn(Door,new(0,0,21),stage);
            var temple=Spawn(Art+"PalaceReference.prefab",new(0,0,32),stage);
            temple.localScale=Vector3.one*25;
            PrefabUtility.RecordPrefabInstancePropertyModifications(temple);
            var floor=Node(stage,"Paving");
            for(int x=-3;x<3;x++)for(int z=-2;z<9;z++)
            {
                var tile=Spawn(Art+"Paving.prefab",new(3*(x+.5f),-.175f,21+2*z),floor);
                tile.localScale=Vector3.one*2.5f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
            }
            var walls=Node(stage,"GateWings");
            foreach(int side in new int[]{-1,1})
            {
                for(int j=0;j<4;j++)
                    Spawn(Art+"Wall.prefab",new(side*(1.98f+2*j),0,21),walls);
                var lamp=Spawn(Art+"Lantern.prefab",new(side*1.34f,1.27f,20.62f),walls);
                if(side>0)
                {
                    var r=lamp.GetComponentInChildren<Renderer>();
                    r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Night);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
            }
            Focus(cam,new(.18f,1.47f,17.42f),new(0,1.61f,21),53);
            Require(EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),ScenePath),"Preview scene save");
        }
        static void InspectOpening(Transform assembly)
        {
            // Weld only the UV seams; a single unpaired edge is a failure. Test both view directions.
            var seen=new HashSet<Mesh>();
            int tris=0;
            foreach(var filter in assembly.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=filter.sharedMesh;
                if(!seen.Add(mesh))continue;
                var verts=mesh.vertices;var ix=mesh.triangles;
                var weld=new Dictionary<Vector3,int>();
                var edges=new HashSet<(int,int)>();
                int Id(int i)
                {
                    var v=verts[i];if(!weld.TryGetValue(v,out int id))weld.Add(v,id=weld.Count);
                    return id;
                }
                for(int j=0;j<ix.Length;j+=3)
                {
                    int a=Id(ix[j]),b=Id(ix[j+1]),c=Id(ix[j+2]);
                    Require(a!=b && a!=c && b!=c && edges.Add((a,b)) && edges.Add((b,c)) && edges.Add((c,a)),mesh.name+" welded edge");
                }
                Require(edges.All(e=>edges.Contains((e.Item2,e.Item1))),mesh.name+" opening");
                tris+=ix.Length/3;
                Debug.Log($"[B2] {mesh.name} {ix.Length/3} triangles, open edges 0");
            }
            Require(seen.Count==6 && assembly.childCount==9,"Six meshes, nine pieces");
            Debug.Log($"[B2] Six meshes: {tris} triangles. Stage has {assembly.GetComponentsInChildren<MeshFilter>().Sum(m=>(int)m.sharedMesh.GetIndexCount(0)/3)} triangles");
        }
        static void Shots()
        {
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var stage=GameObject.Find("B_Review").transform;
            var cam=GameObject.Find("ArtCamera").GetComponent<Camera>();
            var building=stage.Find("PalaceReference");
            var parts=building.Find("AssemblyRoot");
            var gate=stage.Find("PalaceGate");
            Require(building.position==new Vector3(0,0,32) && building.localScale==25*Vector3.one && parts.childCount==9,"25x palace");
            Require(gate.position==new Vector3(0,0,21) && gate.Find("LeafPivot").localRotation==Quaternion.identity,"Scene door closed");
            Require(stage.GetComponentsInChildren<Component>(true).All(x=>x is Transform or MeshRenderer or MeshFilter),"Unexpected gameplay component");
            Require(stage.GetComponentsInChildren<MeshRenderer>().All(x=>x.sharedMaterial && x.sharedMaterial.shader.isSupported),"Lost shader");
            foreach(var obj in stage.Find("GateWings").GetComponentsInChildren<MeshRenderer>().Where(r=>r.transform.parent.name=="Lantern"))
                Require(obj.sharedMaterial==AssetDatabase.LoadAssetAtPath<Material>(obj.transform.position.x>0?Night:Day),"Scene lamp");
            Shot(cam,"Entry",1560,1100);
            Focus(cam,new(2.27f,1.55f,16.55f),new(0,2.6f,22.3f),56);
            Shot(cam,"Courtyard",1600,1060);
            Focus(cam,new(.34f,1.52f,20.52f),new(.405f,1.12f,20.92f),63);
            Shot(cam,"Reach",1224,920);
            gate.Find("LeafPivot").localRotation=Quaternion.Euler(0,-95,0);
            Focus(cam,new(.34f,1.60f,20.52f),new(.1f,2.30f,30.7f),82);
            Shot(cam,"ThroughGate",1500,1000);
            Focus(cam,new(0,1.60f,23.5f),new(0,4.4f,31),96);Shot(cam,"Inside",1500,1000);
            Focus(cam,new(0,2.7f,30.7f),new(4.73f,4.07f,29.15f),63);Shot(cam,"Pillars",1500,1000);
            Focus(cam,new(1.7f,2.7f,28.35f),new(2.2f,5.75f,28.12f),88);Shot(cam,"Eaves",1500,1000);
            Focus(cam,new(1.7f,2.7f,28.35f),new(.1f,5.55f,30.05f),78);Shot(cam,"Ceiling",1500,1000);
            InspectOpening(parts);
            stage.gameObject.SetActive(false);
            cam.backgroundColor=Hex("dedfd7");
            var pair=Node(null,"Compare");
            foreach(int sign in new[]{-1,1})
            {
                var ex=Spawn(Art+"PalaceReference.prefab",new(.23f*sign,0,0),pair);
                ex.localScale=Vector3.one*.65f;
                ex.localRotation=Quaternion.Euler(0,-16,0);
                var p=ex.Find("AssemblyRoot");
                if(sign==1)
                {
                    p.Find("Pillar_02").gameObject.SetActive(false);
                    p.Find("Base_01").localRotation=Quaternion.Euler(0,180,0);
                    p.Find("Ridge_01").localPosition+=Vector3.right*.06f;
                }
            }
            Ortho(cam,new(0,.12f,0),0,11,.418f);
            Shot(cam,"Compare",1920,800);
            Focus(cam,new(0,.60f,-1.05f),new(0,.12f,0),28);
            Shot(cam,"CompareEye",1840,960);
            Object.DestroyImmediate(pair.gameObject);
            var sample=Spawn(Art+"PalaceReference.prefab");
            foreach(Transform p in sample.Find("AssemblyRoot"))
            {
                var layer=Array.IndexOf(new[]{"Base","Pillar","Frame","Bracket","Roof","Ridge"},p.name.Split('_')[0]);
                p.localPosition+=Vector3.up*(.06f*layer);
            }
            Ortho(cam,new(0,.344f,0),-28,19,.971f);Shot(cam,"LayersTop",1152,1400);
            Ortho(cam,new(0,.37f,0),-28,-19,.971f);Shot(cam,"LayersBelow",1152,1400);
            Object.DestroyImmediate(sample.gameObject);
        }
        static void Sheet(Camera cam)
        {
            const int w=1056,h=663;
            var sheet=(RectTransform)new GameObject("Icon proof",typeof(RectTransform),typeof(Canvas)).transform;
            var canvas=sheet.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=cam;
            sheet.sizeDelta=new Vector2(w,h);
            sheet.localScale=Vector3.one*.001f;
            Ortho(cam,Vector3.zero,0,0,h*.001f);
            cam.backgroundColor=Hex("fff4d9");
            void Picture(string id,int pixels,float x,float y,float size)
            {
                var sp=AssetDatabase.LoadAssetAtPath<Sprite>(Icons+id+".png");
                var imp=(TextureImporter)AssetImporter.GetAtPath(Icons+id+".png");
                Require(imp.spriteImportMode==SpriteImportMode.Single && imp.alphaIsTransparency && imp.sRGBTexture && !imp.isReadable,"Import "+id);
                Require(sp && sp.rect.size==Vector2.one*pixels && sp.pivot==Vector2.one*(pixels*.5f),"Sprite "+id);
                var rt=(RectTransform)new GameObject(id,typeof(RectTransform),typeof(Image)).transform;
                rt.SetParent(sheet,false);rt.sizeDelta=Vector2.one*size;rt.anchoredPosition=new Vector2(x,y);
                var image=rt.GetComponent<Image>();image.sprite=sp;image.raycastTarget=false;
            }
            var kinds=new[]{"Base","Pillar","Frame","Bracket","Roof","Ridge"};
            for(int i=0;i<6;i++)Picture("Codex_"+kinds[i],512,(i%3-1)*325,205-239*(i/3),229);
            for(int i=0;i<6;i++)Picture("Codex_"+kinds[i],512,-447+115*i,-237,108);
            Picture("BadgeLocked",128,237,-237,72);Picture("MarkerNeutral",128,335,-237,76);
            Picture("SealPassed",256,447,-237,112);
            Canvas.ForceUpdateCanvases();
            Shot(cam,"Codex",w,h);
            cam.backgroundColor=Hex("253c49");
            Shot(cam,"CodexDark",w,h);
            Object.DestroyImmediate(sheet.gameObject);
            Debug.Log("[B2] PASS 9 single sprites. Thumbnail sizes 512, icons 128/128/256. Proof at 108, 72, 112 px.");
        }
        public static void Preview()
        {
            Prepare();Setup();Check();
        }
        public static void Check()
        {
            Prepare();
            var cam=Studio();
            var gate=Spawn(Door);
            GateTest(gate);GateViews(cam,gate,"Gate");GatePlan(cam,gate);
            Object.DestroyImmediate(gate.gameObject);
            LanternShots(cam);Sheet(cam);Shots();
            Debug.Log("[B2] All visual verification checks PASS");
        }
    }
}
