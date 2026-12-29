using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace Workshop.BArt
{
    public static partial class R2Studio
    {
        const string Folder="Assets/Workshop/Art/Round2/Gate/";
        const string Art="Assets/Workshop/Prefabs/Art/";
        const string Door=Art+"Round2/PalaceGate.prefab";
        const int Red=0, Shadow=1, Vermilion=2, Wood=3, Jade=4, Blue=5, Ink=6,
            Stone=7, Brass=8, Gilt=9, Patina=10, Black=11, Ochre=12, Cream=13, Pale=14, Silk=15;
        // One UV cell per finish. All coordinates are in metres.
        class Form
        {
            public List<Vector3> pts=new List<Vector3>();
            readonly List<int> idx=new List<int>();
            readonly List<Vector2> uvs=new List<Vector2>();
            public void Face(int col,Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool triangle=false)
            {
                int s=pts.Count;
                pts.Add(a);pts.Add(b);pts.Add(c);
                if(!triangle)pts.Add(d);
                var n=Vector3.Cross(b-a,c-a);
                if(n.sqrMagnitude<1e-21f)throw new Exception("Degenerate gate face");
                for(int i=s;i<pts.Count;i++)
                {
                    var p=pts[i];
                    float h=Abs(n.x)>Abs(n.z)?p.z:p.x;
                    float v=Abs(n.y)>Abs(n.z)&&Abs(n.y)>Abs(n.x)?p.z+.6f:p.y;
                    uvs.Add(new Vector2((col%4+.07f+(h+1.2f)*.285f)*.25f,(col/4+.066f+(v+.17f)*.25f)*.25f));
                }
                idx.Add(s);idx.Add(s+1);idx.Add(s+2);
                if(!triangle){idx.Add(s);idx.Add(s+2);idx.Add(s+3);}
            }
            void Cap(int k,Vector3[] ring,bool reverse)
            {
                for(int i=1;i<ring.Length-1;i++)
                    Face(k,ring[0],ring[reverse?i+1:i],ring[reverse?i:i+1],default,true);
            }
            void Join(int k,Vector3[] a,Vector3[] b)
            {
                for(int i=0;i<a.Length;i++)
                {
                    int j=(i+1)%a.Length;
                    Face(k,a[i],a[j],b[j],b[i]);
                }
            }
            public void Box(int k,float x,float y,float z,float w,float h,float d,float b=0,float cut=0)
            {
                Vector3[] Section(float q,float dz)
                {
                    float u=w*.5f-q,v=h*.5f-q,r=Max(.0004f,cut-.6f*q);
                    Vector3 P(float i,float j)=>new Vector3(x+i,y+j,z+dz);
                    return cut==0?new[]{P(-u,-v),P(u,-v),P(u,v),P(-u,v)}:
                    new[]{P(-u+r,-v),P(u-r,-v),P(u,-v+r),P(u,v-r),P(u-r,v),P(-u+r,v),P(-u,v-r),P(-u,-v+r)};
                }
                float half=d*.5f;
                var front=Section(b,-half);var back=Section(b,half);
                Cap(k,front,true);Cap(k,back,false);
                if(b>0)
                {
                    var r1=Section(0,b-half);var r2=Section(0,half-b);
                    Join(k,front,r1); Join(k,r1,r2); Join(k,r2,back);
                }
                else Join(k,front,back);
            }
            public void Rod(int k,Vector3 a,Vector3 b,float r,int n=8)
            {
                var dir=(b-a).normalized;
                var u=Vector3.Cross(dir,Abs(dir.z)<.99f?Vector3.forward:Vector3.up).normalized*r;
                var v=Vector3.Cross(dir,u);
                var f=new Vector3[n];var g=new Vector3[n];
                for(int j=0;j<n;j++){float angle=2*PI*j/n;var p=u*Cos(angle)+v*Sin(angle); f[j]=a+p; g[j]=b+p;}
                Cap(k,f,true);Join(k,f,g);Cap(k,g,false);
            }
            public void Boss(float x,float y,float z,float r)
            {
                Vector3[] Layer(float t,float u)
                {
                    var ring=new Vector3[12];
                    for(int j=0;j<12;j++)ring[j]=new Vector3(x+r*t*Cos(j*PI/6),y+r*t*Sin(j*PI/6),z+r*u);
                    return ring;
                }
                var a=Layer(.24f,-.86f);var b=Layer(.69f,-.66f);var c=Layer(.88f,-.33f);
                var d=Layer(1,-.23f);var e=Layer(1,.05f);
                Cap(Gilt,a,true);Join(Brass,a,b);Join(Brass,b,c);Join(Gilt,c,d);Join(Patina,d,e);Cap(Patina,e,false);
            }
            public void Loop(int k,float radius,float section,int n,int seg)
            {
                Vector3[] Row(int i)
                {
                    float a=i*2*PI/n;
                    var points=new Vector3[seg];
                    for(int j=0;j<seg;j++)
                    {
                        float b=-j*2*PI/seg,r=radius+section*Cos(b);
                        points[j]=new Vector3(Cos(a)*r,Sin(a)*r,Sin(b)*section);
                    }
                    return points;
                }
                for(int i=0;i<n;i++) Join(k,Row(i),Row((i+1)%n));
            }
            public void DrawOnly(Transform t,Material paint)
            {
                var m=new Mesh { hideFlags=HideFlags.HideAndDontSave };
                m.SetVertices(pts);m.SetTriangles(idx,0);m.RecalculateNormals();m.RecalculateBounds();
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paint;
            }
            public void Apply(Transform parent,string asset,Material mat,bool white)
            {
                var path=Folder+asset+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!m){m=new Mesh {name=asset};AssetDatabase.CreateAsset(m,path);}
                m.Clear();
                m.SetVertices(pts);m.SetTriangles(idx,0);m.SetUVs(0,uvs);
                m.RecalculateBounds();m.RecalculateNormals();
                EditorUtility.SetDirty(m);
                parent.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                parent.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
                Debug.Log($"[B2] {asset} {idx.Count/3} triangles {m.bounds} draft={white}");
            }
        }
        static Transform Node(Transform root,string name,Vector3 p=default)
        {
            var t=new GameObject(name).transform;
            t.SetParent(root,false);t.localPosition=p;
            return t;
        }
        static void Gate(bool draft)
        {
            var root=Node(null,"PalaceGate");
            var fixedRoot=Node(root,"Frame");var pivot=Node(root,"LeafPivot",new(-.8f,0,0));
            var panel=Node(pivot,"Leaf");
            var grip=new Vector3(1.32f,1.12f,-.1f);
            Node(pivot,"HandleAnchor",grip);Node(pivot,"PushAnchor",new(1.10f,1.12f,-.05f));
            var hoop=Node(panel,"Ring",grip);
            var f=new Form();var l=new Form();var ring=new Form();
            // The left jamb is rebated on the courtyard side only, leaving the front sightline intact.
            f.Box(Wood,-.89f,1.30f,-.045f,.18f,2.60f,.09f);
            f.Box(Wood,-.922f,1.30f,.045f,.116f,2.60f,.09f);
            f.Box(Wood,.89f,1.3f,0,.18f,2.6f,.18f,.005f);
            f.Box(Blue,0,2.71f,0,1.96f,.22f,.22f,.006f);
            l.Box(Red,.80f,1.30f,0,1.56f,2.54f,.08f,.007f);
            l.Box(Brass,1.10f,1.12f,-.044f,.18f,.28f,.012f,.003f,.024f);
            l.Rod(Brass,new(1.32f,1.187f,-.038f),new(1.32f,1.187f,-.112f),.024f,16);
            ring.Loop(Brass,.068f,.012f,48,14);
            if(!draft)Carve(f,l);
            var paint=Finish(draft);
            f.Apply(fixedRoot,"Portal",paint,draft); l.Apply(panel,"Shutter",paint,draft);ring.Apply(hoop,"Knocker",paint,draft);
            Require(PrefabUtility.SaveAsPrefabAsset(root.gameObject,Door),"Gate save");
            Object.DestroyImmediate(root.gameObject);
            AssetDatabase.SaveAssets();
        }
    }
}
