"""Rebuild the bracket from the drawing code. Model coordinates are in mm."""
from pathlib import Path
import sys
import numpy as np
import manifold3d as m
HERE = Path(__file__).resolve().parent
OUT = HERE.parent
ART = OUT.parent
PROJECT = ART.parents[1]
TMP = PROJECT / '.local/BracketTools/cache'
ASSETS = PROJECT / 'Assets/Workshop/Art/Parametric/Bracket'
sys.path.insert(0, str(ART / 'Tripo_B/source'))
import geometry as geo
import palace

def primitives():
    # Record spans before palace.place() transforms their contents. Do not edit
    # the shared drawing code or its color constants.
    groups = []
    original_box, original_plate = geo.box, geo.plate
    def box(x,y,z,w,h,d,color,b=.6,ch=0):
        # Separate flush gold covers from their supporting arms by 0.20 mm.
        if color == geo.gold and abs(d-17.6)<.01:
            h += .2
        if color==geo.gold and w==18 and d==2:
            # Keep the 45-degree brass edging away from the corner chamfer.
            w,h,b = 17.62,8.75,.32
        if color==geo.jade and w==18:
            b=.75
        start = len(geo.mesh)
        original_box(x,y,z,w,h,d,color,b,ch)
        groups.append((start,len(geo.mesh),'box',color))
    def plate(points,z,d,color):
        start = len(geo.mesh)
        original_plate(points,z,d,color)
        groups.append((start,len(geo.mesh),'plate',color))
    geo.mesh.clear()
    geo.box = palace.box = box
    palace.plate = plate
    try:
        palace.bracket()
    finally:
        geo.box = palace.box = original_box
        palace.plate = original_plate
    assert sum(e-s for s,e,_,_ in groups) == len(geo.mesh)
    print(len(groups),'drawing primitives,',len(geo.mesh),'input triangles')
    for start,end,kind,color in groups:
        tri = np.array([t[:3] for t in geo.mesh[start:end]],np.float64).round(7)
        # Source drawing is two-sided. Make the winding outward per solid.
        if kind=='box':
            assert len(tri)==60
            tri[6:]=tri[6:,::-1].copy()
        else:
            assert len(tri)==52
            tri[28::2]=tri[28::2,::-1].copy()
        xyz,index = np.unique(tri.reshape(-1,3),axis=0,return_inverse=True)
        shell=m.Manifold(m.Mesh64(xyz,index.reshape(-1,3).astype(np.uint64)))
        assert shell.status()==m.Error.NoError and shell.volume()>0,(kind,start,shell.status())
        yield shell,color

def build():
    colors={}
    parts=[]
    for part,color in primitives():
        part=part.as_original()
        colors[part.original_id()] = color
        parts.append(part)
    body=m.Manifold.batch_boolean(parts,m.OpType.Add).simplify(.12)
    print('Union',body.status(),body.num_tri(),body.num_vert(),body.surface_area(),body.bounding_box())
    solids=body.decompose()
    print('Connected components',len(solids),[(round(s.volume(),3), s.num_tri(),s.genus()) for s in solids[:15]])
    assert body.status()==m.Error.NoError
    result=body.to_mesh64()
    v=np.asarray(result.vert_properties)[:,:3].copy()
    f=np.asarray(result.tri_verts).astype(np.int32)
    c=np.repeat([colors[i] for i in result.run_original_id],(np.diff(result.run_index)//3).astype(int)).astype(np.uint32)
    assert len(c)==len(f)
    # Preserve the two flat assembly surfaces after sub-millimetre simplification.
    v[v[:,1]<.15,1]=0
    v[v[:,1]>47.85,1]=48
    assert len(solids)==1 and len(np.unique(v.astype(np.float32),axis=0))==len(v)
    v-=v.min(0)
    v*=np.array([507,48,355])/v.max(0)
    v-=[253.5,0,177.5]
    return v,f,c

if __name__=='__main__':
    v,f,c=build()
    TMP.mkdir(parents=True,exist_ok=True)
    np.savez(TMP/'geometry.npz',v=v,f=f,c=c)
    print('Exported',len(f),'triangles. Materials',np.unique(c,return_counts=True))
