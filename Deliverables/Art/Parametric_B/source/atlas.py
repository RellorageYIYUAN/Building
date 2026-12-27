"""Pack planar islands with an independent margin for each lacquer color."""
from solid import TMP, ASSETS, np
import json
SIZE=2048
GAP=4
def basis(v,f,c):
    t=v[f]
    n=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    lengths=np.linalg.norm(n,axis=-1)
    assert lengths.min()>1e-5
    n/=lengths[:,None]
    axis=np.argmax(abs(n),axis=1)
    sign=np.sign(n[np.arange(len(f)),axis]).astype(int)
    direction=sign*(axis+1)
    charts=np.full(len(f),-1,np.int32)
    adjacency=[[] for _ in f]
    edges={}
    for j,face in enumerate(f.tolist()):
        for left,right in zip(face,face[1:]+face[:1]):
            if (right,left) in edges:
                k=edges.pop((right,left))
                if direction[j]==direction[k] and c[j]==c[k]:
                    adjacency[j].append(k);adjacency[k].append(j)
            else:
                assert (left,right) not in edges
                edges[left,right]=j
    assert not edges
    count=0
    for i in range(len(f)):
        if charts[i]>=0: continue
        stack=[i];charts[i]=count
        while stack:
            for k in adjacency[stack.pop()]:
                if charts[k]<0:
                    charts[k]=count
                    stack.append(k)
        count+=1
    print(count,'UV islands')
    u=t[np.arange(len(f))[:,None],np.arange(3),(axis[:,None]+1)%3]*sign[:,None]
    w=t[np.arange(len(f))[:,None],np.arange(3),(axis[:,None]+2)%3]
    coords=np.stack((u,w),axis=-1)
    lo=np.full((count,2),np.inf)
    np.minimum.at(lo,charts,coords.min(1))
    coords-=lo[charts,None,:]
    dims=np.zeros((count,2))
    np.maximum.at(dims,charts,coords.max(1))
    # Put long edges along the shelf. A 90 degree turn keeps winding intact.
    turn=dims[:,1]>dims[:,0]
    dims[turn]=dims[turn,::-1]
    pick=turn[charts]
    coords[pick]=coords[pick,:,::-1]
    coords[pick,:,1]=dims[charts[pick],None,1]-coords[pick,:,1]
    return n,coords,charts,dims

def pack(dims):
    for steps in range(60,15,-1):
        scale=steps/20
        dims_px=np.ceil(dims*scale).astype(int)+2*GAP+1
        if (dims_px[:,0]*dims_px[:,1]).sum()>SIZE**2: continue
        shelves=[]
        start=np.empty_like(dims_px)
        for k in np.lexsort((-dims_px[:,0],-dims_px[:,1])):
            w,h=dims_px[k]
            if w>SIZE:break
            for row in shelves:
                if row[0]+w<=SIZE:
                    start[k]=row[0],row[1]
                    row[0]+=w
                    break
            else:
                y=shelves[-1][1]+shelves[-1][2] if shelves else 0
                if y+h>SIZE:break
                shelves.append([w,y,h]);start[k]=0,y
        else:
            print('Texels/mm',scale,'height',shelves[-1][1]+shelves[-1][2])
            return scale,start
    raise ValueError('Unable to pack UV islands')

def main():
    data=np.load(TMP/'geometry.npz')
    v,f,c=data['v'],data['f'],data['c']
    n,coords,charts,dims=basis(v,f,c)
    scale,start=pack(dims)
    xy=coords*scale+start[charts,None,:]+GAP+.5
    uv=xy/SIZE
    assert uv.min()>0 and uv.max()<1
    tri=np.empty(len(f),dtype=[('pos','<f4',(3,3)),('color','<u4'),('uv','<f4',(3,2)),('island','<i4')])
    tri['pos']=v[f];tri['color']=c;tri['uv']=xy-.5;tri['island']=charts
    tri.tofile(TMP/'atlas.bin')
    np.savez(TMP/'mesh.npz',v=v,f=f,c=c,n=n,uv=uv)
    (TMP/'bake.json').write_text(json.dumps({'islands':len(dims),'texels_per_mm':scale,'padding':GAP}))
if __name__=='__main__': main()
