"""Millimetres, Unity-style y-up, observer at -z. Closed primitives for illustration."""
from math import sin,cos,sqrt,pi,tau,atan2
from contextlib import contextmanager
import numpy as np
import struct
stone=0x03E1D8C6
pale=0x03F0E7D2
grey=0x03AEA79C
darkstone=0x036F7980
blue=0x00325774
navy=0x00193048
jade=0x00288980
light=0x0043A499
ink=0x00194E52
gold=0x04F6B852
honey=0x04CA7622
glaze=0x05F4A622
sun=0x05FFBC3A
amber=0x05B65A0D
red=0x05C53521
wine=0x05852A1A
wood=0x0182442D
bark=0x01552921
oak=0x01A35A37
beam=0x02693223
ebony=0x013F211E
velvet=0x001B5556
paper=0x07F6E4BE
S=(-1,1)
mesh=[]
# Transforms operate on segments of the drawing.
@contextmanager
def place(x=0,y=0,z=0,a=0,s=1,reflect=1):
    start=len(mesh)
    yield
    u,v=cos(a)*s,sin(a)*s
    def f(p):
        X,Y,Z=p
        return (x+X*u*reflect-Z*v,y+Y*s,z+X*v*reflect+Z*u)
    for i in range(start,len(mesh)):
        A,B,C,c=mesh[i]
        mesh[i]=f(A),f(B),f(C),c

def tri(a,b,c,m):mesh.append((a,b,c,m))
def quad(a,b,c,d,m):
    tri(a,b,c,m);tri(c,d,a,m)
def connect(a,b,m):
    for i in range(len(a)):quad(a[i-1],a[i],b[i],b[i-1],m)
def cap(a,m):
    for i in range(1,len(a)-1):tri(a[0],a[i],a[i+1],m)
def loft(rings,m):
    cap(rings[0],m);cap(rings[-1],m)
    for l,r in zip(rings,rings[1:]):connect(l,r,m)
def rect(x,y,z,w,d,ch):
    a,b=w/2,d/2;t=min(a*.99,b*.99,ch)
    return [(x+u,y,z+v) for u,v in ((-a+t,-b),(a-t,-b),(a,-b+t),(a,b-t),(a-t,b),(-a+t,b),(-a,b-t),(-a,-b+t))]
def box(x,y,z,w,h,d,m,b=.6,ch=0):
    b=min(b,h*.45,d*.24,w*.24)
    steps=[(y,b),(y+b,0),(y+h-b,0),(y+h,b)] if b else [(y,0),(y+h,0)]
    loft([rect(x,k,z,w-2*t,d-2*t,max(.001,max(ch,b)-.59*t)) for k,t in steps],m)
def roundbody(x,z,profile,m,n=48,phase=0):
    loft([[(x+r*cos(tau*i/n+phase),y,z+r*sin(tau*i/n+phase)) for i in range(n)] for y,r in profile],m)
def disk(x,y,z,r,h,m,b=.4,n=48,phase=0):
    b=min(b,.48*h,.8*r)
    roundbody(x,z,[(y,r-b),(y+b,r),(y+h-b,r),(y+h,r-b)],m,n,phase)
def ball(x,y,z,a,b,c,m,n=14,k=9):
    loft([[(x+a*cos(tau*i/n)*sin(j*pi/k),y+b*cos(j*pi/k),z+c*sin(tau*i/n)*sin(j*pi/k)) for i in range(n)]for j in range(k+1)],m)
def tube(path,r,m,n=10):
    P=np.array(path,float);D=np.empty_like(P)
    D[1:-1]=P[2:]-P[:-2];D[0]=P[1]-P[0];D[-1]=P[-1]-P[-2]
    D/=np.maximum(np.linalg.norm(D,axis=1,keepdims=True),1.e-8)
    ref=np.eye(3)[np.argmin(np.max(abs(D),axis=0))]
    U=np.cross(D,ref);U/=np.maximum(np.linalg.norm(U,axis=1,keepdims=True),1.e-8)
    V=np.cross(D,U)
    ang=np.arange(n)*tau/n
    pts=(U[:,None,:]*np.cos(ang)[None,:,None]+V[:,None,:]*np.sin(ang)[None,:,None])
    loft((P[:,None,:]+pts*np.asarray(r).reshape((-1,1,1))).tolist(),m)
def plate(points,z,d,m):
    # Ear clipping handles concave fretwork.
    a=[(x,y,z-d/2)for x,y in points];b=[(x,y,z+d/2)for x,y in points];connect(a,b,m)
    def area(i,j,k):return (a[j][0]-a[i][0])*(a[k][1]-a[i][1])-(a[j][1]-a[i][1])*(a[k][0]-a[i][0])
    ids=list(range(len(a)))
    if sum(area(0,i-1,i) for i in ids[2:])<0:ids.reverse()
    while len(ids)>2:
        for p,j in enumerate(ids):
            i,k=ids[p-1],ids[(p+1)%len(ids)]
            if area(i,j,k)<1.e-6:continue
            if any(min(area(i,j,l),area(j,k,l),area(k,i,l))>=-1.e-6 for l in ids if l not in (i,j,k)):continue
            tri(a[i],a[j],a[k],m);tri(b[i],b[j],b[k],m)
            ids.pop(p);break
        else:break
def diamond(x,y,z,w,h,t,m):
    plate([(x-w/2,y),(x,y+h/2),(x+w/2,y),(x,y-h/2)],z,t,m)
def sides(x,z):
    for i in range(4):yield (i*pi/2, x if i%2==0 else z, z if i%2==0 else x)
def frame(w,d,y,h,t,m,b=.5):
    for f in S:
        box(0,y,f*(d-t)/2,w,h,t,m,b)
        box(f*(w-t)/2,y,0,t,h,d-2*t,m,b)
def dump(tris,path):
    rec=struct.Struct('<9fI')
    with open(path,'wb') as f:
        for a,b,c,m in tris:f.write(rec.pack(*a,*b,*c,m))
    ar=np.fromfile(path,dtype=[('xyz','<f',(3,3)),('col','<u4')])['xyz'].reshape(-1,3)
    lo=ar.min(axis=0);hi=ar.max(axis=0)
    return lo,hi
