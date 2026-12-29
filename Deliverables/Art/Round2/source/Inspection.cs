using System;
using System.Linq;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Workshop.BArt
{
    public static partial class R2Studio
    {
        // Upper bounds on the visual geometry in hinge-local XZ. The rebate faces +Z.
        // Every triangle must belong to at least one box. No physics objects are created.
        struct Zone
        {
            public float x0,x1,z0,z1;
            public Zone(float left,float right,float back,float front)
            {x0=left;x1=right;z0=back;z1=front;}
            public bool Contains(Vector3 v)=>v.x>=x0-1e-5f&&v.x<=x1+1e-5f&&v.z>=z0-1e-5f&&v.z<=z1+1e-5f;
            public Vector2 Center=>new((x0+x1)*.5f,(z0+z1)*.5f);
            public float X=>(x1-x0)*.5f;
            public float Z=>(z1-z0)*.5f;
            public float Gap(Zone fixedPart,float degrees)
            {
                float c=Cos(degrees*Deg2Rad),s=Sin(degrees*Deg2Rad);
                var u=new Vector2(c,s);var v=new Vector2(-s,c);
                var diff=u*Center.x+v*Center.y-fixedPart.Center;
                float gap=Max(Abs(diff.x)-fixedPart.X-X*Abs(c)-Z*Abs(s),
                              Abs(diff.y)-fixedPart.Z-X*Abs(s)-Z*Abs(c));
                gap=Max(gap,Abs(Vector2.Dot(diff,u))-X-fixedPart.X*Abs(c)-fixedPart.Z*Abs(s));
                return Max(gap,Abs(Vector2.Dot(diff,v))-Z-fixedPart.X*Abs(s)-fixedPart.Z*Abs(c));
            }
        }
        static void GateTest(Transform door)
        {
            Require(door.name=="PalaceGate" && door.localPosition==Vector3.zero &&
                    door.GetComponentsInChildren<Component>(true).All(c=>c is Transform || c is MeshFilter || c is MeshRenderer),"Pure art root");
            var frame=door.Find("Frame");var pivot=door.Find("LeafPivot");
            var leaf=pivot.Find("Leaf");var ring=leaf.Find("Ring");
            var grip=pivot.Find("HandleAnchor");var pad=pivot.Find("PushAnchor");
            foreach(var t in new[]{door,frame,pivot,leaf,ring,grip,pad})
                Require(t && t.gameObject.activeSelf && t.localRotation==Quaternion.identity && t.localScale==Vector3.one,t+" local TRS");
            foreach(var t in new[]{grip,pad})Require(t.childCount==0 && t.GetComponents<Component>().Length==1,"Anchor "+t);
            var handle=new Vector3(1.32f,1.12f,-.10f);var push=new Vector3(1.10f,1.12f,-.05f);
            Require(pivot.localPosition==new Vector3(-.8f,0,0) && grip.localPosition==handle && pad.localPosition==push,"Contact poses");
            Require(ring.localPosition==handle && Abs(ring.GetComponent<MeshFilter>().sharedMesh.bounds.size.x-.16f)<.00001f,"Ring diameter");
            var stationary=new[]{new Zone(-.23f,0,-.16f,0),new Zone(-.18f,-.064f,0,.09f),new Zone(1.60f,1.83f,-.16f,.09f)};
            var moving=new[]{new Zone(.02f,1.58f,-.13f,.04f),new Zone(.16f,1.56f,.03f,.10f)};
            void CheckMesh(Transform root,Zone[] boxes,bool movable)
            {
                foreach(var m in root.GetComponentsInChildren<MeshFilter>())
                {
                    var points=m.sharedMesh.vertices.Select(v=>pivot.InverseTransformPoint(m.transform.TransformPoint(v))).ToArray();
                    var ind=m.sharedMesh.triangles;
                    Require(points.Length>0 && m.GetComponent<Renderer>().sharedMaterial.shader.isSupported,"Mesh "+m.name);
                    for(int k=0;k<ind.Length;k+=3)
                    {
                        var a=points[ind[k]];var b=points[ind[k+1]];var c=points[ind[k+2]];
                        float lo=Min(a.y,Min(b.y,c.y)),hi=Max(a.y,Max(b.y,c.y));
                        if(!movable && lo>=2.59999f)continue;
                        if(movable)Require(lo>=.02999f && hi<=2.57001f,"Door top or foot");
                        if(!boxes.Any(z=>z.Contains(a)&&z.Contains(b)&&z.Contains(c)))
                            throw new Exception($"Envelope {m.name} {k} {a:F4}, {b:F4}, {c:F4}");
                    }
                }
            }
            CheckMesh(frame,stationary,false);CheckMesh(leaf,moving,true);
            var oldFrame=frame.localToWorldMatrix;
            var csv=new StringBuilder("local_Y_deg,min_separation_mm,handle_x,handle_y,handle_z,push_x,push_y,push_z,ring_error_mm\n");
            float minimum=1,drift=0;
            for(int i=0;i<=950;i++)
            {
                float d=i*.1f;
                pivot.localRotation=Quaternion.Euler(0,-d,0);
                var center=ring.TransformPoint(ring.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                float err=Vector3.Distance(grip.position,center);
                drift=Max(drift,err);
                Require(err<.00001f && frame.localToWorldMatrix==oldFrame && (i==0||grip.position.z>handle.z),"Pose "+d);
                float gap=1;
                foreach(var a in moving)foreach(var b in stationary)gap=Min(gap,a.Gap(b,d));
                minimum=Min(minimum,gap);
                var g=grip.position;var p=pad.position;
                csv.AppendLine(FormattableString.Invariant($"{-d:F1},{gap*1000:F3},{g.x:F5},{g.y:F5},{g.z:F5},{p.x:F5},{p.y:F5},{p.z:F5},{err*1000:F5}"));
                if(i==0 || i==650 || i==950)Debug.Log($"[B2] Hinge {-d:F0} deg grip {g:F5} push {p:F5} separation >= {gap*1000:F2} mm");
            }
            // Between samples the maximum travel is bounded by radius times 0.05 degrees in radians.
            float step=1.60f*Deg2Rad*.05f;
            Require(minimum>step,"Sweep intersects jamb");
            Debug.Log($"[B2] PASS sweep n=951 minimum projected gap {minimum*1000:F3} mm, sampling margin {step*1000:F3} mm, grip drift {drift*1000:F5} mm. Foot/lintel 30 mm.");
            File.WriteAllText(Out+"sweep.csv",csv.ToString());
            pivot.localRotation=Quaternion.identity;
        }
        static void GatePlan(Camera cam,Transform gate)
        {
            var pivot=gate.Find("LeafPivot");
            var frame=gate.Find("Frame");
            frame.gameObject.SetActive(false);
            var figures=Node(null,"Plan only");
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor",Hex("236860"));
            void Overlay(Form form,string label)
            {
                var t=Node(figures,label);
                form.DrawOnly(t,material);
            }
            var arc=new Form();
            for(int k=0;k<95;k+=3)
            {
                Vector3 Pt(float d)=>new(-.8f+1.58f*Cos(d*Deg2Rad),.01f,1.58f*Sin(d*Deg2Rad));
                arc.Rod(Ink,Pt(k),Pt(Min(k+1.8f,95f)),.008f);
            }
            arc.Rod(Ink,new(-.8f,2.70f,0),new(-.8f,2.71f,0),.035f,36);
            foreach(int k in new[]{-1,1})arc.Box(Ink,k*.89f,.2f,0,.18f,.4f,.18f);
            Overlay(arc,"Posts and arc");
            foreach(float d in new[]{65f,95f})
            {
                var ghost=Object.Instantiate(pivot.gameObject,figures).transform;
                ghost.localRotation=Quaternion.Euler(0,-d,0);
            }
            Ortho(cam,new(0,0,.73f),0,90,2.1f);
            Shot(cam,"GatePlan",1280,1080);
            Object.DestroyImmediate(figures.gameObject);
            Object.DestroyImmediate(material);
            frame.gameObject.SetActive(true);
            Ortho(cam,new(.4f,1.12f,0),-12,7,.445f);
            Shot(cam,"Contact",1120,760);
            var dots=Node(null,"Anchors");
            var paint=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            paint.SetColor("_BaseColor",Hex("68ffdf"));
            foreach(string id in new[]{"HandleAnchor","PushAnchor"})
            {
                var pos=pivot.Find(id).position;
                var mark=new Form();var facing=cam.transform.forward;
                mark.Rod(0,pos-facing*.002f,pos-facing*.008f,.009f,20);
                mark.DrawOnly(Node(dots,id),paint);
            }
            Shot(cam,"ContactAnchors",1120,760);
            Object.DestroyImmediate(dots.gameObject);Object.DestroyImmediate(paint);
        }
    }
}
