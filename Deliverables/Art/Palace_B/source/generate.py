"""Turn the B drawing primitives into oriented game meshes, preserving the six assembly interfaces."""
from kit import *
import manifold3d as m
from math import sin,cos,tau
from contextlib import contextmanager

def collect(name):
    groups=[]
    # The kit places shapes by transforming the triangle list at group exit.
    # Capture index spans first and orient them after the final transformation.
    def track(start,color,kind):
        groups.append((start,len(geo.mesh),color,kind))
    rawloft,rawplate,rawtube,rawball,rawbox=geo.loft,geo.plate,geo.tube,geo.ball,geo.box
    def loft(rings,color):
        start=len(geo.mesh)
        rawloft(rings,color)
        cap=len(rings[0])-2
        for i in range(start,start+cap):
            a,b,c,q=geo.mesh[i]
            geo.mesh[i]=(a,c,b,q)
        track(start,color,'loft')
    def plate(points,z,d,color):
        if sum(x*v-y*u for (x,y),(u,v) in zip(points,points[1:]+points[:1]))<0:
            points=points[::-1]
        if name=='Sign' and color==geo.gold and d==8: d=14
        if name=='Frame' and color==geo.gold and d==1.2: d=1.65
        start=len(geo.mesh)
        rawplate(points,z,d,color)
        for i in range(start+2*len(points),len(geo.mesh),2):
            a,b,c,q=geo.mesh[i]
            geo.mesh[i]=(a,c,b,q)
        track(start,color,'plate')
    def tube(path,r,color,n=12):
        if name=='Lantern' and np.linalg.norm(np.asarray(path[0])-path[-1])<1e-6 and len(path)>20:
            start=len(geo.mesh)
            loops=[]
            for x,y,z in path[:-1]:
                loops.append([(x+(x/32)*r*cos(tau*i/n), y+((y-690)/32)*r*cos(tau*i/n), z+r*sin(tau*i/n)) for i in range(n)])
            for k in range(len(loops)):geo.connect(loops[k-1],loops[k],color)
            track(start,color,'loop')
            return
        if name=='Roof':
            if r==2.85:
                path=[path[i] for i in (0,2,5,8,10)]
                n=7
            elif r==3.5:n=10
            elif r==.85:n=5
        elif name=='Wall': n=min(10,n)
        elif name=='Frame' and len(path)==36:path=path[::2]+path[-1:]
        rawtube(path,r,color,n)
    def ball(x,y,z,a,b,c,color,n=14,k=9):
        if name=='Roof':
            if c<1:return
            # Octagonal end tiles, with a raised central coin.
            tube([(x,y,z-2.5),(x,y,z+1.7)],3.55,color,8)
            tube([(x,y,z-2.84),(x,y,z-2.28)],1.88,geo.sun,7)
            return
        if name=='Wall':
            # Turned end discs in place of dense overlapping ellipsoids.
            s=np.sign(z)
            tube([(x,y,z-s*c*.84),(x,y,z+s*c)],a,color,10 if a>16 else 8)
            return
        if name=='Pillar':n,k=9,6
        elif name=='Ridge':n,k=9,5
        rawball(x,y,z,a,b,c,color,n,k)
    def box(x,y,z,w,h,d,color,b=.6,ch=0):
        if name=='Roof' and y in (30,97):
            y-=3.5;h+=3.5
        if name=='Workbench' and y>799:
            y=799.6;h=.45
        if name=='Sign' and w==12 and color==geo.gold:
            d=11
        if name=='Lantern' and w==16 and d==5:
            d=5.6
        if name=='Rack' and y==-3 and h==3:
            # Gold edge sits on the wood lip, not hidden inside it.
            y=9.35;h=.95
        rawbox(x,y,z,w,h,d,color,b,ch)
    def plane(W,D,w,d,low,high,lift,step):
        # Same parametric roof as palace.roofplane, with one joined shell.
        start=len(geo.mesh); ribs=[]
        n=36; courses=7
        for angle,L,B in geo.sides(W,D):
            M,C=(w,d) if L==W else (d,w)
            A=L/2-3.5; end=M/2-2; Z=B/2-3.5; rear=C/2-2
            def p(u,t,off=0):
                y=low+(high-low)*(.42*t+.58*t*t)+lift*abs(u)**5*(1-t)**2
                x=u*(A+(end-A)*t)
                z=-Z+(Z-rear)*t
                return [x*cos(angle)-z*sin(angle), y+off, x*sin(angle)+z*cos(angle)]
            for i in range(n):
                f=i*2/n-1;g=(i+1)*2/n-1
                for a,b,color in [(-6,-2,geo.wine),(-2,0,geo.amber)]:
                    geo.quad(p(f,0,a),p(f,0,b),p(g,0,b),p(g,0,a),color)
                for j in range(courses):
                    t=j/courses;e=(j+1)/courses
                    geo.quad(p(f,t,-6),p(g,t,-6),p(g,e,-6),p(f,e,-6),geo.wine)
                    geo.quad(p(f,t),p(f,e),p(g,e),p(g,t),geo.glaze)
                geo.quad(p(f,1,-6),p(g,1,-6),p(g,1),p(f,1),geo.wine)
            ribs.append(('line',[p(u,0,-4.8) for u in np.linspace(-1,1,n+1)],.85,geo.gold,8))
            for u in np.linspace(-1,1,round(A*2/step)+1)[1:-1]:
                stop=min(1.,(1-abs(u))*A/(A-end))
                path=[p(u*A/(A+(end-A)*t),t,.15) for t in np.linspace(0,stop,11)]
                ribs.append(('line',path,2.85,geo.sun,12))
                ribs.append(('coin',path[0],angle))
            ribs.append(('line',[p(1,t,1) for t in np.linspace(0,1,20)],3.5,geo.gold,14))
        track(start,None,'roof')
        for obj in ribs:
            if obj[0]=='line':tube(*obj[1:])
            else:
                x,y,z=obj[1]
                with geo.place(x,y-.6,z,obj[2]):
                    ball(0,0,-.7,3.55,3.55,2.7,geo.glaze)
    # Bind both the shared helpers and the imported names. Always restore.
    changes=[]
    geo.mesh.clear()
    try:
        for mod in (geo,palace,court):
            for k,fn in dict(box=box,loft=loft,tube=tube,ball=ball,plate=plate,roofplane=plane).items():
                if hasattr(mod,k):
                    changes.append((mod,k,getattr(mod,k)))
                    setattr(mod,k,fn)
        (palace.components+court.scenery)[NAMES.index(name)]()
    finally:
        for mod,k,fn in changes:setattr(mod,k,fn)
    assert sum(b-a for a,b,_,_ in groups)==len(geo.mesh)
    for start,end,col,kind in groups:
        chunk=geo.mesh[start:end]
        t=np.array([x[:3] for x in chunk],float).round(6)
        colors=np.array([x[3] for x in chunk],np.uint32)
        v,idx=np.unique(t.reshape(-1,3),axis=0,return_inverse=True)
        f=idx.reshape(-1,3)
        valid=(f[:,0]!=f[:,1])&(f[:,1]!=f[:,2])&(f[:,0]!=f[:,2])
        f=f[valid];colors=colors[valid]
        a,b,c=v[f].transpose(1,0,2)
        vol=np.einsum('ij,ij->i',a,np.cross(b,c)).sum()
        if vol<0:f=f[:,::-1].copy()
        yield v,f,colors,kind

def union(raw,tol):
    parts=[]
    for j,(v,f,c,kind) in enumerate(raw):
        # Face IDs carry the palette through the CSG, including the two-sided
        # eave shells that contain more than one lacquer color.
        mesh=m.Mesh64(v,np.ascontiguousarray(f,np.uint64),
            run_original_id=np.array([m.Manifold.reserve_ids(1)],np.uint32),
            run_index=np.array([0,len(f)*3],np.uint64),face_id=c.astype(np.uint64))
        part=m.Manifold(mesh)
        if part.status()!=m.Error.NoError or part.volume()<=0:
            raise RuntimeError((j,kind,part.status(),part.volume()))
        parts.append(part)
    b=m.Manifold.batch_boolean(parts,m.OpType.Add).simplify(tol)
    assert b.status()==m.Error.NoError
    mesh=b.to_mesh64()
    assert len(b.decompose())==1
    return mesh.vert_properties.copy(),mesh.tri_verts.astype(np.int32),np.array(mesh.face_id,np.uint32)

def fit(name,v):
    size=np.array(DIM[name],float)
    # Keep datum planes exact while removing submillimetre simplifier drift.
    for axis,L in enumerate(size):
        lower=0 if axis==1 else -L*.5
        upper=lower+L
        p=v[:,axis]
        if axis==1 and name not in ('Wall',):
            p[np.abs(p-lower)<.15]=lower
            p[np.abs(p-upper)<.12]=upper
        if name=='Roof' and axis!=1:
            far=np.abs(p)>(.46*L)
            p[far]*=upper/abs(p).max()
        elif name=='Wall' and axis==0:
            p[np.abs(p-lower)<.45]=lower
            p[np.abs(p-upper)<.45]=upper
        elif name=='Rack' and axis==1:
            for y in (710.,925.):p[abs(p-y)<.14]=y
        p-=p.min()
        p*=L/p.max()
        p+=lower

def area2(v,f):
    a,b,c=v[f].transpose(1,0,2)
    return np.linalg.norm(np.cross(b-a,c-a),axis=-1)
def clean(v,f,c):
    # Local repair of near-collinear triangles at CSG seams. Avoid collapsing
    # the edge of any aperture: flip a diagonal if that is sufficient.
    for passno in range(16):
        bad=np.where(area2(v,f)<.0004)[0]
        if len(bad)==0:break
        sides={}
        for i,(x,y,z) in enumerate(f.tolist()):
            sides[(x,y)]=(i,z);sides[(y,z)]=(i,x);sides[(z,x)]=(i,y)
        changed=set()
        for i in bad:
            if i in changed:continue
            face=f[i].tolist()
            r=np.argmax([np.linalg.norm(v[face[k]]-v[face[(k+1)%3]]) for k in range(3)])
            a,b,p=face[r:]+face[:r]
            j,q=sides[b,a]
            if j in changed or p==q or (p,q) in sides:continue
            pair=np.array([[a,q,p],[q,b,p]])
            if area2(v,pair).min()<.0005:continue
            f[[i,j]]=pair
            c[i]=c[j]
            changed.update((i,j))
        if not changed:break
    # Merge subpixel slivers if they share exactly two common neighbors.
    for _ in range(8):
        mask=area2(v,f)<.0001
        if not mask.any():break
        moved=0
        for face in f[mask]:
            if len(set(face))<3:continue
            r=np.argmin([np.linalg.norm(v[face[k]]-v[face[(k+1)%3]]) for k in range(3)])
            a,b=face[r],face[(r+1)%3]
            fa=f[(f==a).any(1)];fb=f[(f==b).any(1)]
            if np.linalg.norm(v[a]-v[b])>.15 or len(set(fa.flat)&set(fb.flat))!=4:continue
            f[f==a]=b;moved+=1
        keep=(f!=np.roll(f,1,axis=1)).all(1)
        f=f[keep];c=c[keep]
        if not moved:break
    used,rev=np.unique(f.ravel(),return_inverse=True)
    v=v[used];f=rev.reshape(-1,3)
    return v,f,c

def make(name):
    raw=list(collect(name))
    tol={'Base':.045,'Pillar':.055,'Frame':.065,'Roof':.42,'Ridge':.055,'Paving':.15,'Wall':.45,'Workbench':.26,'Rack':.23,'Lantern':.14,'Sign':.35,'Stand':.24}
    v,f,c=union(raw,tol[name])
    fit(name,v)
    v,f,c=clean(v,f,c)
    if name=='Base':
        # Remove the sealed negative-volume void between the stair and podium.
        labels=np.arange(len(v))
        while True:
            old=labels.copy()
            np.minimum.at(labels,f,labels[f].min(1)[:,None])
            labels=labels[labels]
            if np.array_equal(labels,old):break
        a,b,d=v[f].transpose(1,0,2)
        vols=np.bincount(labels[f[:,0]],np.einsum('ij,ij->i',a,np.cross(b,d)))
        assert (vols>0).sum()==1
        keep=vols[labels[f[:,0]]]>0
        used,rev=np.unique(f[keep].ravel(),return_inverse=True)
        v,f,c=v[used],rev.reshape(-1,3),c[keep]
    if name=='Roof':
        # Keep a full, square bearing plane under both ends of the ridge.
        top=v[:,1]>105.9
        assert top.sum()==4
        for axis,limit in [(0,142),(2,12)]:v[top,axis]=np.sign(v[top,axis])*limit
    path=TMP/name;path.mkdir(exist_ok=True,parents=True)
    np.savez(path/'geometry.npz',v=v,f=f,c=c)
    print(name,len(f),'triangles, min area2',area2((v*.001).astype(np.float32),f).min()*1e6,'duplicate xyz',len(v)-len(np.unique(v.astype(np.float32),axis=0)))
    assert area2((v*.001).astype(np.float32),f).min()>1e-12
    assert len(v)==len(np.unique(v.astype(np.float32),axis=0))
if __name__=='__main__':
    for name in names():make(name)
