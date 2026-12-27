// Bake the exposed surfaces of the generated geometry. Reuse the original
// drawing program's orthographic depth rasterizer for ambient visibility.
#pragma GCC diagnostic push
#pragma GCC diagnostic ignored "-Wreturn-type"
#define main drawing_program_main
#include "../../Tripo_B/source/render.cpp"
#undef main
#pragma GCC diagnostic pop
#include <iostream>
#include <cstring>
#include <cassert>
struct Point {
 float x,y;
 Point operator-(Point b) const {return {x-b.x,y-b.y};}
 Point operator+(Point b) const {return {x+b.x,y+b.y};}
 Point operator*(float s) const {return {x*s,y*s};}
 float dot(Point b)const{return x*b.x+y*b.y;}
 float det(Point b)const{return x*b.y-y*b.x;}
};
struct Face {Tri t; Point uv[3];int group;};
struct Pixel {float d=50.f; int face=-1; V p;};
int N=2048;
constexpr int NDIR=88;
constexpr int RES=1536;
void project(const Face&f,int j,vector<Pixel>&texels){
 auto a=f.uv[0],b=f.uv[1],c=f.uv[2];
 float den=(b-a).det(c-a);
 V v[3]={f.t.a,f.t.b,f.t.c};
 int l=max(0,int(floor(min({a.x,b.x,c.x})))-4);
 int r=min(N-1,int(ceil(max({a.x,b.x,c.x})))+4);
 int u=max(0,int(floor(min({a.y,b.y,c.y})))-4);
 int d=min(N-1,int(ceil(max({a.y,b.y,c.y})))+4);
 for(int y=u;y<=d;y++)for(int x=l;x<=r;x++){
   Pixel &p=texels[y*N+x];
   if(p.d<=0)continue;
   Point q={float(x),float(y)};
   if(fabs(den)>1e-9f){
     float s=(q-a).det(c-a)/den,t=(b-a).det(q-a)/den;
     if(min({s,t,1-s-t})>=0){p={0,j,v[0]*(1-s-t)+v[1]*s+v[2]*t};continue;}
   }
   for(int e=0;e<3;e++){
     int k=(e+1)%3;
     Point edge=f.uv[k]-f.uv[e],pq=q-f.uv[e];
     float t=clamp(pq.dot(edge)/max(1e-12f,edge.dot(edge)),0.f,1.f);
     Point diff=pq-edge*t;
     float dsq=diff.dot(diff);
     if(dsq<p.d)p={dsq,j,v[e]*(1-t)+v[k]*t};
   }
 }
}
void savePNG(const string&path,const vector<array<unsigned char,4>>&data,int channels){
 vector<unsigned char> bytes{137,80,78,71,13,10,26,10},head;
 be32(head,N);be32(head,N);head.insert(head.end(),{8,(unsigned char)(channels==4?6:2),0,0,0});chunk(bytes,"IHDR",head);
 vector<unsigned char> raw(N*(N*channels+1));
 for(int y=0;y<N;y++){
   int off=y*(N*channels+1);raw[off++]=1;
   for(int x=0;x<N;x++)for(int k=0;k<channels;k++){
     int i=y*N+x;raw[off++]=data[i][k]-(x?data[i-1][k]:0);
   }
 }
 uLongf len=compressBound(raw.size());vector<unsigned char> z(len);
 compress2(z.data(),&len,raw.data(),raw.size(),5);z.resize(len);chunk(bytes,"IDAT",z);chunk(bytes,"IEND",{});
 ofstream out(path,ios::binary);out.write((const char*)bytes.data(),bytes.size());if(!out)exit(4);
}
unsigned char byteval(float x){return (unsigned char)clamp(int(.5f+x),0,255);}
int main(int argc,char**argv){
 static_assert(sizeof(Face)==68);
 if(argc!=7)return 1;
 N=atoi(argv[3]);float H=atof(argv[4]),range=atof(argv[5]);string name=argv[6];
 string work=argv[1],dst=argv[2];
 ifstream in(work+"/atlas.bin",ios::binary|ios::ate);
 if(!in||in.tellg()%sizeof(Face)!=0)return 2;
 vector<Face> faces(in.tellg()/sizeof(Face));
 in.seekg(0);in.read((char*)faces.data(),faces.size()*sizeof(Face));
 vector<Tri> mesh;vector<V> normals;
 vector<Pixel> texels(N*N);
 for(size_t j=0;j<faces.size();j++){
   auto&t=faces[j].t;mesh.push_back(t);
   normals.push_back((t.b-t.a).cross(t.c-t.a).unit());
   project(faces[j],j,texels);
 }
 vector<Sky> depths;
 for(int i=0;i<NDIR;i++){
   float y=2*(i+.5f)/NDIR-1,r=sqrtf(1-y*y),a=i*2.39996323f;
   depths.push_back({Camera({r*cosf(a),y,r*sinf(a)},{0,1,0},{0,H*.5f,0},range,RES),vector<float>(RES*RES,-1e6f)});
 }
 #pragma omp parallel for schedule(dynamic)
 for(int i=0;i<NDIR;i++)raster(mesh,depths[i].cam,RES,depths[i].z.data(),nullptr);
 vector<array<unsigned char,4>> rgb(N*N),mask(N*N),orm(N*N);
 #pragma omp parallel for schedule(dynamic,512)
 for(int i=0;i<N*N;i++){
   auto&p=texels[i]; if(p.face<0)continue;
   V at=p.p,n=normals[p.face];
   float sum=0,lit=0;
   for(auto& view:depths){
     float cosTheta=n.dot(view.cam.toeye);
     if(cosTheta<=.03f)continue;
     sum+=cosTheta;
     V q=view.cam.proj(at,RES);
     float dz=view.z[int(q.y+.5f)*RES+int(q.x+.5f)]-q.z;
     if(dz<.32f+.74f/cosTheta)lit+=cosTheta;
   }
   float ao=clamp(lit/max(sum,.001f),0.f,1.f);
   unsigned col=mesh[p.face].col;
   unsigned mat=col>>24;
   bool gold=mat==4;
   bool stone=mat==3, timber=mat==1, silk=mat==6, tile=mat==5;
   V base={float((col>>16)&255),float((col>>8)&255),float(col&255)};
   V unit=at*(620.f/range);
   float grain=noise(unit*.39f);
   float wave=noise({unit.x*.031f,unit.y*.43f,unit.z*.031f});
   // Lacquer retains a quiet surface variation. Metal and gloss stay linear.
   float factor=(.71f+.29f*sqrtf(ao))*(1.f+.038f*grain+.024f*wave);
   if(stone)factor*=1.f+.09f*noise(unit*.07f)+.065f*grain+.03f*noise(unit*1.2f);
   if(timber){
     bool upright=(mat==1&&((col&0xffffff)==0x693327));
     V g=upright?V{unit.y,unit.x,unit.z}:unit;
     float edge=g.y+.7f*g.z+1.2f*noise(g*.08f);
     factor*=1.f+.057f*noise({g.x*.024f,edge*.65f,g.z*.17f})+.020f*sin(edge*2.43f+.6f*grain);
   }
   if(silk)factor*=1.f+.025f*sinf(at.y*1.7f);
   if(name=="Lantern" && silk)factor*=1.09f;
   V color=base*factor;
   auto metal=byteval(gold?142:0),smooth=byteval((gold?145:stone?40:silk?47:tile?121:timber?73:91)+grain*15+wave*9);
   auto occ=byteval(255*(.34f+.66f*ao));
   rgb[i]={byteval(color.x),byteval(color.y),byteval(color.z),255};
   mask[i]={metal,occ,0,smooth};
   orm[i]={occ,(unsigned char)(255-smooth),metal,255};
 }
 // Extend filled islands into the unused atlas region to protect distant mip levels.
 vector<int> nearest(N*N);
 for(int i=0;i<N*N;i++)nearest[i]=(texels[i].face>=0)?i:-1;
 auto spread=[&](int x,int y){
   int i=y*N+x;
   if(nearest[i]>=0)return;
   for(int j:{i-1,i+1,i-N,i+N}){
    if(j<0||j>=N*N||abs(j%N-x)>1||nearest[j]<0)continue;
    nearest[i]=nearest[j];return;
   }
 };
 for(int y=0;y<N;y++)for(int x=0;x<N;x++)spread(x,y);
 for(int y=N-1;y>=0;y--)for(int x=N-1;x>=0;x--)spread(x,y);
 for(int i=0;i<N*N;i++)if(nearest[i]!=i&&nearest[i]>=0){
    int j=nearest[i];rgb[i]=rgb[j];mask[i]=mask[j];orm[i]=orm[j];
 }
 savePNG(dst+"/"+name+"_BaseColor.png",rgb,3);
 savePNG(dst+"/"+name+"_Mask.png",mask,4);
 savePNG(work+"/"+name+"_ORM.png",orm,3);
 cout<<"Baked "<<faces.size()<<" triangles with "<<NDIR<<" visibility directions at "<<N<<" px"<<endl;
}
