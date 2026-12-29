using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using System.IO;
using Object=UnityEngine.Object;
namespace Workshop.BArt
{
    public static partial class R2Studio
    {
        static Material Finish(bool draft)
        {
            string path=Folder+"Gate.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            if(draft)return mat;
            var tones=new[]{"AB2719","671C13","C63521","793526","248078","194353","112E38","9E9484",
                "EEAE45","FFD978","AD6127","331D19","DA771F","FFF0BE","D5CABA","3B9A86"};
            int n=1024;
            var color=new Texture2D(n,n,TextureFormat.RGBA32,false);
            var mask=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
            for(int i=0;i<16;i++)
            {
                Color tint=Hex(tones[i]);bool metal=i>=8&&i<=10;
                for(int v=0;v<256;v++)for(int u=0;u<256;u++)
                {
                    int x=u+(i%4)*256,y=v+(i/4)*256;
                    float noise=PerlinNoise(x*.34f,y*.69f)-.5f;
                    float g=PerlinNoise(x*.26f+Sin(y*.047f)*.33f,y*.021f)-.5f;
                    float m=1+noise*(metal?.13f:.061f)+g*(i<4?.19f:.065f);
                    Color col=tint*m;col.a=1;
                    color.SetPixel(x,y,col);
                    mask.SetPixel(x,y,new Color(metal?.64f:0,1,0,(metal?.61f:i==7?.15f:.34f)+noise*.12f));
                }
            }
            Texture2D Map(Texture2D t,string suffix,bool srgb)
            {
                string dst=Folder+suffix+".png";File.WriteAllBytes(dst,t.EncodeToPNG());
                Object.DestroyImmediate(t);return Texture(dst,false,srgb);
            }
            mat.SetTexture("_BaseMap",Map(color,"Lacquer",true));
            mat.SetTexture("_MetallicGlossMap",Map(mask,"Fittings",false));
            mat.SetFloat("_Metallic",1);mat.SetFloat("_Smoothness",1);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.enableInstancing=true;EditorUtility.SetDirty(mat);
            return mat;
        }
        static void Carve(Form f,Form l)
        {
            // A thin raised face, staggered rails and a second set of battens behind the leaf.
            for(int j=0;j<12;j++)
                l.Box(j%3==0?Red:Vermilion,.8f+(j-5.5f)*.128f,1.30f,-.0405f,.1275f,2.505f,.003f,.0011f);
            foreach(int sign in new[]{-1,1})
            {
                float x=.89f*sign;
                f.Box(Red,x,1.32f,-.091f,.166f,2.54f,.026f,.006f);
                f.Box(Shadow,x,.171f,-.103f,.174f,.342f,.024f,.005f);
                f.Box(Stone,x+sign*.011f,.126f,-.113f,.196f,.252f,.055f,.009f,.014f);
                f.Box(Pale,x+sign*.011f,.248f,-.115f,.2f,.035f,.069f,.007f);
                f.Box(Patina,x,.312f,-.12f,.175f,.028f,.015f,.004f);
                f.Box(Jade,x,2.49f,-.104f,.17f,.22f,.038f,.005f);
                foreach(float y in new[]{2.382f,2.565f})
                    f.Box(Brass,x,y,-.125f,.176f,.017f,.019f,.003f);
                for(int k=-1;k<2;k+=2)
                    f.Box(Brass,x+k*.063f,1.366f,-.105f,.005f,1.99f,.006f,.001f);
                l.Box(Shadow,.8f+sign*.735f,1.3f,-.043f,.081f,2.51f,.018f,.004f);
                l.Box(Patina,.8f+sign*.71f,1.3f,-.053f,.007f,2.491f,.004f,.001f);
                l.Box(Brass,.8f+sign*.674f,1.303f,-.042f,.006f,2.267f,.004f,.001f);
                for(int k=0;k<2;k++)
                {
                    float y=k==0?.12f:2.477f;
                    l.Box(Shadow,.8f,y,-.044f,1.392f,.14f,.02f,.004f);
                    float edge=k==0?1:-1;
                    l.Box(Patina,.8f,y+edge*.043f,-.055f,1.4f,.009f,.006f,.001f);
                    l.Box(Brass,.8f+sign*.686f,y,-.055f,.166f,.102f,.018f,.004f,.023f);
                    l.Boss(.8f+sign*.686f,y,-.064f,.024f);
                }
            }
            // Painted head beam, gilt lozenges, and glazed coping with individual rounded tile ends.
            f.Box(Shadow,0,2.814f,0,2.115f,.061f,.315f,.008f);
            f.Box(Jade,0,2.713f,-.113f,1.95f,.131f,.021f,.007f);
            f.Box(Blue,0,2.713f,-.124f,1.69f,.102f,.01f,.003f,.035f);
            foreach(float y in new[]{2.626f,2.795f})f.Box(Brass,0,y,-.114f,1.966f,.014f,.027f,.003f);
            void Diamond(float x,float y,float r,int k,float z)
            {
                var a=new Vector3(x,y+r,z);
                for(int i=1;i<=4;i++)
                {
                    var b=new Vector3(x+r*Sin(i*PI/2),y+r*Cos(i*PI/2),z);
                    f.Rod(k,a,b,.005f);a=b;
                }
            }
            for(int k=-6;k<=6;k++)
            {
                float y=2.712f,x=k*.144f;
                Diamond(x,y,k%2==0?.041f:.026f,Brass,-.13f);
                if(k%2==0)Diamond(x,y,.022f,Silk,-.132f);
            }
            f.Box(Ochre,0,2.86f,0,2.18f,.052f,.45f,.009f);
            for(int j=-15;j<=15;j++)
            {
                float x=j*.07f;
                foreach(float direction in new[]{-1f,1f})
                {
                    f.Rod(Brass,new(x,2.86f,direction*.234f),new(x,2.925f,0),.033f,10);
                    f.Rod(Ochre,new(x,2.858f,direction*.232f),new(x,2.858f,direction*.244f),.031f,12);
                    f.Rod(Gilt,new(x,2.858f,direction*.242f),new(x,2.858f,direction*.247f),.017f,10);
                }
            }
            f.Rod(Ochre,new(-1.1f,2.928f,0),new(1.1f,2.928f,0),.044f,12);
            for(int j=-1;j<=1;j++)
            {
                float y=1.3f+j*.89f;
                l.Box(Wood,.86f,y,.058f,1.35f,.122f,.047f,.007f,.013f);
                l.Box(Patina,.279f,y,.083f,.224f,.071f,.014f,.005f,.018f);
                l.Box(Patina,.087f,y,-.054f,.129f,.087f,.02f,.004f,.015f);
                l.Boss(.068f,y,-.064f,.021f);
            }
            for(int j=0;j<7;j++)
                for(int k=0;k<7;k++)
                {
                    float x=.8f+(k-3)*.199f,y=.32f+j*.327f;
                    if(x>.975f&&y>.91f&&y<1.36f)continue;
                    l.Boss(x,y,-.042f,.033f);
                }
            // Clear brass push pad. Its real face and the anchor are both at Z = -0.050.
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                l.Boss(1.10f+.066f*a,1.12f+.114f*b,-.05f,.007f);
            void Disk(int k,float y,float front,float depth,float size,int sides)
                =>l.Rod(k,new(1.32f,y,-front),new(1.32f,y,-front+depth),size,sides);
            Disk(Patina,1.185f,.055f,.016f,.099f,16);
            Disk(Gilt,1.185f,.058f,.005f,.091f,16);
            Disk(Patina,1.185f,.062f,.006f,.08f,24);
            for(int k=0;k<12;k++)l.Boss(1.32f+.064f*Cos(k*PI/6),1.185f+.064f*Sin(k*PI/6),-.062f,.012f);
            Disk(Brass,1.187f,.076f,.016f,.048f,24);
            Disk(Brass,1.187f,.122f,.014f,.027f,24);
            Disk(Gilt,1.187f,.125f,.005f,.018f,24);
        }
    }
}
