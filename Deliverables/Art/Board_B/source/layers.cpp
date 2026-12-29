// Orthographic plate renderer for the project's GLB vertices and baked textures.
// Input layout is written by render.cjs. Right-handed, millimetres, camera on +Z.
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <fstream>
#include <iostream>
#include <limits>
#include <stdexcept>
#include <vector>
using namespace std;

struct V {
    float x,y,z;
    V operator+(V b) const {return {x+b.x,y+b.y,z+b.z};}
    V operator-(V b) const {return {x-b.x,y-b.y,z-b.z};}
    V operator*(float a) const {return {x*a,y*a,z*a};}
    V cross(V b) const {return {y*b.z-z*b.y,z*b.x-x*b.z,x*b.y-y*b.x};}
    float dot(V b) const {return x*b.x+y*b.y+z*b.z;}
    V norm() const {return *this*(1.f/sqrtf(max(1e-20f,dot(*this))));}
};
using Bytes=vector<uint8_t>;
struct Tex {
    int w,h;
    Bytes data;
    V texel(int x,int y) const {
        int i=(clamp(y,0,h-1)*w+clamp(x,0,w-1))*3;
        return {float(data[i]),float(data[i+1]),float(data[i+2])};
    }
    V read(float u,float v) const {
        float x=u*w-.5f,y=v*h-.5f;
        int i=floorf(x), j=floorf(y); float a=x-i,b=y-j;
        return (texel(i,j)*(1-a)+texel(i+1,j)*a)*(1-b)
              +(texel(i,j+1)*(1-a)+texel(i+1,j+1)*a)*b;
    }
};
struct Vertex {V p,n; float u,v;};
struct Tri {uint32_t a,b,c;};
template<class T> vector<T> readArray(ifstream &f,int count){
    vector<T> data(count);
    f.read(reinterpret_cast<char*>(data.data()),count*sizeof(T));
    if(!f)throw runtime_error("truncated mesh");
    return data;
}
struct Ortho {
    V eye,r,t; float k;
    int w,h;
    Ortho(V view,float ppm,int width,int height):eye(view.norm()),k(ppm),w(width),h(height) {
        r=V{0,1,0}.cross(eye).norm();t=eye.cross(r);
    }
    V project(V v) const {return {v.dot(r)*k+w*.5f-.5f,-v.dot(t)*k+h*.5f-.5f,v.dot(eye)};}
};
template<typename Func>
void raster(const Ortho &cam,const vector<Vertex>&vs,const vector<Tri>&faces,Func sample) {
    for(auto f:faces){
        Vertex A=vs[f.a], B=vs[f.b], C=vs[f.c];
        V a=cam.project(A.p), b=cam.project(B.p), c=cam.project(C.p);
        int x0=max(0,(int)ceilf(min({a.x,b.x,c.x}))), x1=min(cam.w-1,(int)floorf(max({a.x,b.x,c.x})));
        int y0=max(0,(int)ceilf(min({a.y,b.y,c.y}))), y1=min(cam.h-1,(int)floorf(max({a.y,b.y,c.y})));
        b=b-a;c=c-a;
        float det=b.x*c.y-c.x*b.y;
        if(fabsf(det)<1e-7f)continue;
        float sx=c.y/det,sy=-c.x/det,tx=-b.y/det,ty=b.x/det;
        for(int y=y0;y<=y1;++y)for(int x=x0;x<=x1;++x) {
            float s=(x-a.x)*sx+(y-a.y)*sy, t=(x-a.x)*tx+(y-a.y)*ty;
            if(min({s,t,1-s-t})<-.00001f)continue;
            sample(y*cam.w+x,a.z+b.z*s+c.z*t,A,B,C,s,t);
        }
    }
}
int main(int argc,char**argv) {
    if(argc!=8)return 1;
    ifstream input(argv[1],ios::binary);
    auto hdr=readArray<uint32_t>(input,4);
    int n=hdr[0], nf=hdr[1],tw=hdr[2],th=hdr[3];
    if(n<1||nf<1||n>1500000||nf>1500000||tw<1||tw>8192||th<1||th>8192)return 2;
    auto vs=readArray<Vertex>(input,n);
    auto fs=readArray<Tri>(input,nf);
    Tex albedo{tw,th,readArray<uint8_t>(input,tw*th*3)},orm{tw,th,readArray<uint8_t>(input,tw*th*3)};
    int w=stoi(argv[3]),h=stoi(argv[4]);float az=stof(argv[5]),el=stof(argv[6]);
    Ortho cam({sinf(az)*cosf(el),sinf(el),cosf(az)*cosf(el)},stof(argv[7]),w,h);
    V L=V{-.54f,.87f,.53f}.norm(),cool=V{.93f,.36f,-.74f}.norm();
    Ortho sun(L,4.f,3400,3400);
    vector<float> shadow(sun.w*sun.h,-1e6f),zbuf(w*h,-1e6f);
    raster(sun,vs,fs,[&](int p,float z,auto&,auto&,auto&,float,float){shadow[p]=max(shadow[p],z);});
    Bytes pixels(w*h*4,0);
    auto shine=[&](V n,V l,float e){return powf(max(0.f,n.dot((l+cam.eye).norm())),e);};
    raster(cam,vs,fs,[&](int p,float z,const Vertex&A,const Vertex&B,const Vertex&C,float s,float t){
        if(z<=zbuf[p])return;
        zbuf[p]=z;
        float a=1-s-t;
        V n=(A.n*a+B.n*s+C.n*t).norm(),pt=A.p*a+B.p*s+C.p*t;
        if(n.dot(cam.eye)<0)n=n*(-1.f);
        V lit=sun.project(pt);
        float ndl=max(0.f,n.dot(L)), sh=0;
        float bias=min(1.4f,.14f+.27f/max(.1f,ndl));
        for(int j=-1;j<=1;++j)for(int i=-1;i<=1;++i){
            int idx=clamp(int(lit.y+.5f)+j,0,sun.h-1)*sun.w+clamp(int(lit.x+.5f)+i,0,sun.w-1);
            sh+=shadow[idx]<=lit.z+bias?1.f/9:0;
        }
        float u=A.u*a+B.u*s+C.u*t,v=A.v*a+B.v*s+C.v*t;
        V col=albedo.read(u,v), m=orm.read(u,v)*(1.f/255);
        float nv=max(0.f,n.dot(cam.eye)),ao=.41f+.59f*m.x;
        float diffuse=(.75f+.11f*n.y+.29f*ndl*sh+.06f*nv+.075f*max(0.f,n.dot(cool)))*ao;
        float gloss=1.f-m.y,shineAmt=16+gloss*42+m.z*34;
        float spec=shineAmt*ao*(shine(n,L,20+48*gloss)*sh+.68f*shine(n,cool,34)+.25f*shine(n,cam.r*(-1.f),36));
        float rim=powf(1.f-nv,3)*14;
        V rgb=col*diffuse+V{1.f,.94f,.80f}*spec+V{.81f,.92f,1.f}*(rim+(1.f-ndl*sh)*4);
        auto byte=[](float x){return (uint8_t)clamp(int(x+.5f),0,255);};
        pixels[p*4]=byte(rgb.x);pixels[p*4+1]=byte(rgb.y);pixels[p*4+2]=byte(rgb.z);pixels[p*4+3]=255;
    });
    ofstream out(argv[2],ios::binary);
    out.write(reinterpret_cast<const char*>(pixels.data()),pixels.size());
    return out?0:3;
}
