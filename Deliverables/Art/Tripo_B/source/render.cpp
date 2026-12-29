// Orthographic triangle renderer for the dimensioned model drawings. g++ -O3 -std=c++17 -fopenmp render.cpp -o render.exe -lz
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <fstream>
#include <vector>
#include <string>
#include <zlib.h>
using namespace std;
struct V{
 float x,y,z;
 V operator+(V b)const{return {x+b.x,y+b.y,z+b.z};}
 V operator-(V b)const{return {x-b.x,y-b.y,z-b.z};}
 V operator*(float t)const{return {x*t,y*t,z*t};}
 float dot(V b)const{return x*b.x+y*b.y+z*b.z;}
 V cross(V b)const{return {y*b.z-z*b.y,z*b.x-x*b.z,x*b.y-y*b.x};}
 V unit()const{return *this*(1.f/sqrtf(max(1.e-25f,dot(*this))));}
};
struct Tri{V a,b,c;uint32_t col;};
struct Camera{
 V right,up,toeye,o;float k;
 Camera(V eye,V u,V center,float s,int size){
  toeye=eye.unit();right=u.cross(toeye)*-1.f;right=right.unit();up=right.cross(toeye);
  k=size/s; o=center;
 }
 V proj(V v,int n)const{
  v=v-o; return {right.dot(v)*k+n*.5f-.5f, -up.dot(v)*k+n*.5f-.5f,toeye.dot(v)*k};
 }
 V unproj(int x,int y,float z,int n)const{return o+(right*(x+.5f-n*.5f)+up*(n*.5f-.5f-y)+toeye*z)*(1.f/k);}
};
void raster(const vector<Tri>&mesh,const Camera&cam,int n,float*depth,int*id){
 for(int j=0;j<(int)mesh.size();j++){
  auto &t=mesh[j];V a=cam.proj(t.a,n),b=cam.proj(t.b,n),c=cam.proj(t.c,n);
  int l=max(0,(int)ceilf(min({a.x,b.x,c.x}))),r=min(n-1,(int)floorf(max({a.x,b.x,c.x})));
  int u=max(0,(int)ceilf(min({a.y,b.y,c.y}))),d=min(n-1,(int)floorf(max({a.y,b.y,c.y})));
  if(l>r||u>d)continue;
  b=b-a;c=c-a;float det=b.x*c.y-c.x*b.y;if(fabs(det)<1e-6f)continue;
  float q=1/det,sx=c.y*q,sy=-c.x*q,tx=-b.y*q,ty=b.x*q;
  for(int y=u;y<=d;y++)for(int x=l;x<=r;x++){
   float s=(x-a.x)*sx+(y-a.y)*sy,v=(x-a.x)*tx+(y-a.y)*ty;
   if(min({s,v,1-s-v})<-.00004f)continue;
   float z=a.z+s*b.z+v*c.z;int p=y*n+x;
   if(z>depth[p]){depth[p]=z;if(id)id[p]=j;}
  }
 }
}
float rnd(int x,int y,int z){
 unsigned h=uint32_t(x)*19349663u+uint32_t(y)*73856093u+uint32_t(z)*83492791u;
 h=(h^(h>>16))*0x7feb352du; h=(h^(h>>15))*0x846ca68bu; h^=h>>16;
 return float(h&65535u)*(1.f/65535.f)-.5f;
}
float noise(V p){
 int x=floorf(p.x),y=floorf(p.y),z=floorf(p.z);float dx=p.x-x,dy=p.y-y,dz=p.z-z;
 float a=0;
 for(int i=0;i<2;i++)for(int j=0;j<2;j++)for(int k=0;k<2;k++)
 a+=rnd(x+i,y+j,z+k)*(i?dx:1-dx)*(j?dy:1-dy)*(k?dz:1-dz);
 return a;
}
struct Sky{Camera cam;vector<float>z;};
const int NS=48;
int ss=1280;
V shade(const vector<Sky>&sky,V pos,V n,const Camera &cam,uint32_t col,float range){
 V dir=cam.toeye,up=cam.up,rt=cam.right;
 if(n.dot(dir)<0)n=n*(-1.f);
 V key=(rt*(-.51f)+up*.78f+dir*.58f+V{0,.32f,0}).unit();
 float total=0,vis=0;
 for(const auto &s:sky){
  float w=n.dot(s.cam.toeye);
  if(w<=.01f)continue;
  w*=1.f+.65f*s.cam.toeye.y+.85f*max(0.f,s.cam.toeye.dot(key));
  total+=w;
  V p=s.cam.proj(pos,ss);
  int x=int(p.x+.5f),y=int(p.y+.5f);
  if(x<0||x>=ss||y<0||y>=ss){vis+=w;continue;}
  float dz=s.z[y*ss+x]-p.z;
  if(dz<.25f+.79f/w*1.35f)vis+=w;
  else vis+=w*min(.44f,dz/ss*1.5f);
 }
 float ao=vis/max(.01f,total);
 int mat=col>>24;V c={float((col>>16)&255),float((col>>8)&255),float(col&255)};
 float nv=max(0.f,n.dot(dir));
 float nk=n.dot(key);
 float diff=.66f+.32f*max(0.f,nk)+.105f*n.y+.077f*nv+.055f*n.dot(up);
 float spec=powf(max(0.f,n.dot((dir+key).unit())),24.f)*.57f
           +powf(max(0.f,n.dot((dir+rt*.82f+up*.07f).unit())),35.f)*.33f
           +powf(max(0.f,n.dot((dir-rt*.55f).unit())),50.f)*.26f;
 float gloss=16.f,detail=1.f;
 if(mat==1||mat==2){ // wood, along horizontal/vertical
   V q=pos*(38.f/range);
   float t=(mat==2?q.x+q.z:q.y+(fabs(n.y)>.6f?q.z:0.f))+.48f*noise(q*.29f)+.105f*noise(q*1.05f);
   detail+=.026f*sinf(17*t)+.10f*noise({t*3.2f,q.x*.07f,q.y*.05f})+.08f*noise({t*.6f,q.z*.08f,0});
   gloss=28;
 }else if(mat==3){ // stone
   V q=pos*(31.f/range);
   detail+=.082f*noise(q*.53f)+.08f*noise(q*2.3f)+.092f*noise(q*10.9f)+.07f*noise(q*36.f);
   detail*=.937f;gloss=9;
 }else if(mat==4){gloss=94;detail=.96f+.09f*n.y;}
 else if(mat==5)gloss=68;
 else if(mat==6){diff=.87f+.17f*max(0.f,nk)+.045f*n.y;gloss=26;detail+=.06f*noise(pos*(530/range));}
 else if(mat==7){detail+=.068f*noise(pos*(62.f/range))+.08f*noise(pos*(460/range));gloss=6;}
 float edge=powf(1.f-nv,3.f);
 auto base=c*(detail*diff*(.48f+.52f*ao));
 V shiny=V{1.f,.965f,.88f}*(spec*gloss*ao+edge*12*ao);
 return base+shiny+V{4.f,4.f,6.f}*(1.f-ao);
}
void be32(vector<unsigned char>&bytes,unsigned v){for(int i=24;i>=0;i-=8)bytes.push_back((v>>i)&255);}
void chunk(vector<unsigned char>&bytes,const string&tag,const vector<unsigned char>&data){
 be32(bytes,data.size());size_t start=bytes.size();bytes.insert(bytes.end(),tag.begin(),tag.end());
 bytes.insert(bytes.end(),data.begin(),data.end());be32(bytes,crc32(0,bytes.data()+start,data.size()+4));
}
void png(const string&path,int n,const vector<unsigned char>&data){
 vector<unsigned char> bytes{137,80,78,71,13,10,26,10},header;
 be32(header,n);be32(header,n);header.insert(header.end(),{8,2,0,0,0});chunk(bytes,"IHDR",header);
 uLongf len=compressBound(data.size());vector<unsigned char> z(len);
 compress2(z.data(),&len,data.data(),data.size(),6);z.resize(len);chunk(bytes,"IDAT",z);chunk(bytes,"IEND",{});
 ofstream f(path,ios::binary);f.write((const char*)bytes.data(),bytes.size());if(!f)exit(4);
}
struct View{string name;V eye,up;};
int main(int argc,char**argv){
 if(argc<6)return 1;
 string path=argv[2];int size=atoi(argv[3]),aa=atoi(argv[4]),N=size*aa;
 if(size<800)ss=768;
 ifstream file(argv[1],ios::binary|ios::ate);if(!file)return 2;
 vector<Tri> mesh(file.tellg()/sizeof(Tri));file.seekg(0);file.read((char*)mesh.data(),mesh.size()*sizeof(Tri));
 V lo={1e6f,1e6f,1e6f},hi=lo*-1.f;
 vector<V> normals;
 for(auto&t:mesh){
  for(V v:{t.a,t.b,t.c}){
   lo={min(lo.x,v.x),min(lo.y,v.y),min(lo.z,v.z)};hi={max(hi.x,v.x),max(hi.y,v.y),max(hi.z,v.z)};
  }
  normals.push_back((t.b-t.a).cross(t.c-t.a).unit());
 }
 V ctr=(lo+hi)*.5f,d=hi-lo;
 float span=max({d.x,d.y,d.z}),diag=sqrtf(d.dot(d));
 vector<Sky> sky;
 for(int i=0;i<NS;i++){
  float y=(i+.5f)*2/NS-1,r=sqrtf(1-y*y),a=i*2.39996323f;
  sky.push_back({Camera({r*cosf(a),y,r*sinf(a)},{0,1,0},ctr,diag*1.01f,ss),vector<float>(ss*ss,-1e6f)});
 }
 #pragma omp parallel for schedule(dynamic)
 for(int i=0;i<NS;i++)raster(mesh,sky[i].cam,ss,sky[i].z.data(),nullptr);
 float angle=atof(argv[5])*.017453293f;
 V up={0,1,0};
 vector<View> views={{"Single",{.47f*cosf(angle),sinf(angle),-.88267f*cosf(angle)},up},{"Multi/Front",{0,0,-1},up},{"Multi/Right",{1,0,0},up},{"Top",{0,1,0},{0,0,1}},{"Multi/Back",{0,0,1},up},{"Multi/Left",{-1,0,0},up}};
 for(auto&view:views){
  if(argc>6 && view.name!=argv[6])continue;
  bool oblique=view.name=="Single";
  Camera cam(view.eye,view.up,ctr,span/.88f,N);
  if(oblique){
   float x=1e6f,y=x,X=-x,Y=-x;
   for(auto&t:mesh)for(V v:{t.a,t.b,t.c}){
    float a=v.dot(cam.right),b=v.dot(cam.up);x=min(x,a);X=max(X,a);y=min(y,b);Y=max(Y,b);
   }
   cam.k=N*.88f/max(X-x,Y-y);
   cam.o=cam.right*((x+X)*.5f)+cam.up*((y+Y)*.5f)+cam.toeye*ctr.dot(cam.toeye);
  }
  vector<int> ids(N*N,-1);vector<float> depth(N*N,-1.e6f);
  raster(mesh,cam,N,depth.data(),ids.data());
  vector<unsigned char> result(size*(size*3+1));
  #pragma omp parallel for schedule(dynamic,4)
  for(int y=0;y<size;y++){
   int prev[3]={0,0,0};int line=y*(size*3+1);result[line]=1;
   for(int x=0;x<size;x++){
    V c={};
    for(int u=x*aa;u<(x+1)*aa;u++)for(int v=y*aa;v<(y+1)*aa;v++){
     int i=v*N+u,id=ids[i];
     if(id<0){c=c+V{255,255,255};continue;}
     V pos=cam.unproj(u,v,depth[i],N);
     V col=shade(sky,pos,normals[id],cam,mesh[id].col,span);
     c=c+V{min(255.f,col.x),min(255.f,col.y),min(255.f,col.z)};
    }
    int k=0;for(float channel:{c.x,c.y,c.z}){
     int val=clamp(int(.5f+channel/(aa*aa)),0,255);result[line+1+x*3+k]=val-prev[k];prev[k++]=val;
    }
   }
  }
  png(path+"/"+view.name+".png",size,result);
 }
 return 0;
}
