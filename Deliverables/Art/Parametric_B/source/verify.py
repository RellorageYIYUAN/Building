"""Check the exported GLB and its actual triangle openings, without Unity."""
from solid import ART,OUT,np,sys,ASSETS
import json,struct
sys.path.insert(0,str(ART/'Meshy_B/Bracket_Retopo'))
from measure import read_glb,measure
tri=read_glb(OUT/'Bracket.glb')
assert np.allclose(tri.min((0,1)),[-.2535,0,-.1775],atol=1.e-6)
assert np.allclose(tri.max((0,1)),[.2535,.048,.1775],atol=1.e-6)
a,b,c=tri.transpose(1,0,2)
vectors=np.cross(b-a,c-a)
assert (np.linalg.norm(vectors,axis=1)>1.e-11).all()
volume=np.einsum('ij,ij->i',a,np.cross(b,c)).sum()/6
assert volume>0
# Weld only by identical XYZ for checking. Keep the exported UV and hard normal splits.
v,ix=np.unique(tri.reshape(-1,3),axis=0,return_inverse=True)
graph=[set() for _ in v]
edges=set()
for face in ix.reshape(-1,3).tolist():
    for i,j in zip(face,face[1:]+face[:1]):
        assert (i,j) not in edges and i!=j
        edges.add((i,j)); graph[i].add(j)
assert all((j,i) in edges for i,j in edges)
seen=set();stack=[0]
while stack:
    k=stack.pop()
    if k in seen:continue
    seen.add(k)
    stack.extend(graph[k]-seen)
assert len(seen)==len(v)
buf=(OUT/'Bracket.glb').read_bytes()
n=struct.unpack_from('<I',buf,12)[0]
doc=json.loads(buf[20:20+n])
assert len(doc['images'])==2 and len(doc['materials'])==1
for image in doc['images']:
    view=doc['bufferViews'][image['bufferView']]
    offset=28+n+view.get('byteOffset',0)
    assert struct.unpack_from('>II',buf,offset+16)==(2048,2048)
stats=measure('Bracket',tri.copy())
assert stats['open_count']==12 and min(stats['center_mm'])>190
stats.update(connected_components=1,unpaired_edges=0,flipped_or_degenerate_faces=0,
             dimensions_mm=[507,48,355],material_count=1,embedded_maps=2)
(OUT/'checks.json').write_text(json.dumps(stats,indent=2)+'\n',encoding='utf8')
print('GLB closed, single connected component, positive signed volume, 12/12 open')
