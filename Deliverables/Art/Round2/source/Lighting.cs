using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
namespace Workshop.BArt
{
    public static partial class R2Studio
    {
        const string Day="Assets/Workshop/Art/Parametric/Lantern/Lantern.mat";
        const string Night=Lamps+"LanternNight.mat";
        const string Emission=Lamps+"SilkEmission.png";
        static bool SilkPanel(Vector3 p)
        {
            if(p.y<.268f || p.y>.555f)return false;
            // Apothem of the six 146 mm panels. Excludes stiles, applied grilles, medallions and tassel.
            float plane=Max(Abs(p.z),Abs(p.x)*.8660254f+Abs(p.z)*.5f);
            return Abs(plane-.12644f)<.00023f;
        }
        static void LampMask()
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Lantern.prefab");
            var mesh=model.transform.Find("Visual").GetComponent<MeshFilter>().sharedMesh;
            var v=mesh.vertices;var uv=mesh.uv;var idx=mesh.triangles;
            const int N=2048;
            var pix=new byte[N*N];var solid=new bool[N*N];
            int lit=0,skipped=0;
            for(int t=0;t<idx.Length;t+=3)
            {
                int ia=idx[t],ib=idx[t+1],ic=idx[t+2];
                var p=(v[ia]+v[ib]+v[ic])/3;
                bool silk=SilkPanel(p)&&SilkPanel(v[ia])&&SilkPanel(v[ib])&&SilkPanel(v[ic]);
                if(silk)lit++;else skipped++;
                var a=uv[ia]*N;var b=uv[ib]*N;var c=uv[ic]*N;
                var lo=Vector2.Min(a,Vector2.Min(b,c));var hi=Vector2.Max(a,Vector2.Max(b,c));
                Vector2 e=b-a,f=c-a;
                float area=e.x*f.y-e.y*f.x;
                if(Abs(area)<1e-6f)continue;
                for(int j=FloorToInt(lo.y);j<CeilToInt(hi.y);j++)
                for(int i=FloorToInt(lo.x);i<CeilToInt(hi.x);i++)
                {
                    float x=i+.5f-a.x,y=j+.5f-a.y;
                    float s=(x*f.y-y*f.x)/area,r=(e.x*y-e.y*x)/area;
                    if(s<0||r<0||r+s>1)continue;
                    int key=j*N+i;
                    if(!silk){solid[key]=true;continue;}
                    var q=v[ia]*(1-s-r)+v[ib]*s+v[ic]*r;
                    float vertical=(q.y-.4115f)/.1445f;
                    float side=Max(0,q.x*q.x+q.z*q.z-.12644f*.12644f)/(.073f*.073f);
                    pix[key]=(byte)RoundToInt(Clamp01(.99f-.52f*vertical*vertical-.36f*side+.023f*Sin(q.y*1350))*255);
                }
            }
            int bright=0,protectedPixels=0;
            for(int n=0;n<pix.Length;n++)
            {
                if(solid[n]){pix[n]=0;protectedPixels++;}
                if(pix[n]>0)bright++;
            }
            Require(bright>100000 && protectedPixels>100000,"Lamp UV coverage "+bright+" "+protectedPixels);
            // Extend only into unassigned texels to protect UV boundaries, never onto the wood.
            for(int k=0;k<3;k++)
            {
                var next=(byte[])pix.Clone();
                for(int i=N+1;i<pix.Length-N-1;i++)
                    if(!solid[i] && pix[i]==0)next[i]=(byte)Max(Max(pix[i+1],pix[i-1]),Max(pix[i+N],pix[i-N]));
                pix=next;
            }
            var data=new Color32[pix.Length];
            for(int i=0;i<data.Length;i++)
            {
                Require(!solid[i] || pix[i]==0,"Mask leaked onto structure");
                data[i]=new Color32(pix[i],pix[i],pix[i],255);
            }
            Debug.Log($"[B2] Lamp mask silk={lit} excluded={skipped} lit pixels={bright}, dark geometry pixels={protectedPixels}, bleed=0 (base level)");
            var texture=new Texture2D(N,N,TextureFormat.RGB24,false,true);
            texture.SetPixels32(data);texture.Apply();File.WriteAllBytes(Emission,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            var tex=Texture(Emission,false,false);
            var day=AssetDatabase.LoadAssetAtPath<Material>(Day);
            var night=AssetDatabase.LoadAssetAtPath<Material>(Night);
            if(!night){ night=new Material(day){name="LanternNight"};AssetDatabase.CreateAsset(night,Night); }
            night.CopyPropertiesFromMaterial(day);
            night.SetTexture("_EmissionMap",tex);
            night.SetColor("_EmissionColor",new Color(1.15f,.735f,.29f));
            night.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            night.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(night);AssetDatabase.SaveAssetIfDirty(night);
        }
        static void LanternShots(Camera cam)
        {
            var night=AssetDatabase.LoadAssetAtPath<Material>(Night);
            var day=AssetDatabase.LoadAssetAtPath<Material>(Day);
            Require(night && night.shader==day.shader && night.IsKeywordEnabled("_EMISSION") && !day.IsKeywordEnabled("_EMISSION"),"Night shader");
            Require(night.globalIlluminationFlags==MaterialGlobalIlluminationFlags.RealtimeDirectEmission &&
                AssetDatabase.GetAssetPath(night.GetTexture("_EmissionMap"))==Emission &&
                night.GetTexture("_BaseMap")==day.GetTexture("_BaseMap") &&
                night.GetTexture("_MetallicGlossMap")==day.GetTexture("_MetallicGlossMap"),"Emission binding");
            var t=Spawn(Art+"Lantern.prefab");
            var mr=t.Find("Visual").GetComponent<Renderer>();
            Require(mr.sharedMaterials.Length==1 && mr.sharedMaterial==day,"Lantern/Visual 0");
            var sun=RenderSettings.sun;var rot=sun.transform.rotation;
            float intensity=sun.intensity;var col=sun.color;
            Ortho(cam,new(0,.364f,0),-18,4,.818f);cam.backgroundColor=Hex("c6c5bb");
            Shot(cam,"LanternDay",760,1080);
            mr.sharedMaterial=night;
            sun.transform.rotation=Quaternion.Euler(24,54,0);
            sun.intensity=intensity*.24f;sun.color=new Color(.43f,.57f,.97f);cam.backgroundColor=Hex("172439");
            Shot(cam,"LanternNight",760,1080);
            mr.sharedMaterial=day;sun.transform.rotation=rot;sun.intensity=intensity;sun.color=col;
            cam.backgroundColor=Hex("e8e5d9");Object.DestroyImmediate(t.gameObject);
            Debug.Log("[B2] Lamp day/night/day OK. One renderer, slot 0, no added lights.");
        }
    }
}
