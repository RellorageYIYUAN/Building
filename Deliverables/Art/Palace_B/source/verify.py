"""Verify persisted assets, exact assembly datums and watertightness after export."""
from kit import *
import struct,csv
sys.path.insert(0,str(ART/'Meshy_B/Bracket_Retopo'))
from measure import measure,opening,intervals

def load(name):
    data=(MODELS/(name+'.glb')).read_bytes()
    magic,version,size,n,info=struct.unpack_from('<4sIII4s',data)
    assert magic==b'glTF' and version==2 and size==len(data)
    doc=json.loads(data[20:20+n])
    def view(i):
        v=doc['bufferViews'][i];lo=28+n+v.get('byteOffset',0)
        return memoryview(data)[lo:lo+v['byteLength']]
    def access(index):
        a=doc['accessors'][index]
        return np.frombuffer(view(a['bufferView']),dtype={5126:'<f4',5123:'<u2',5125:'<u4'}[a['componentType']]).reshape(a['count'],-1)
    for image in doc['images']:
        assert struct.unpack_from('>II',view(image['bufferView']),16)==(SIZES[name],)*2
    assert len(doc['images'])==2 and len(doc['materials'])==1
    v,n,uv,ix=[access(i) for i in range(4)]
    assert np.isfinite(v).all() and np.isfinite(n).all() and (abs(uv-.5)<=.5).all()
    assert np.max(abs(np.linalg.norm(n,axis=1)-1))<.001
    return v*1000,n,ix.reshape(-1,3)

def inspect(name):
    v,n,ix=load(name)
    size=np.array(DIM[name])
    assert np.allclose(v.min(0),[-size[0]/2,0,-size[2]/2],atol=.003)
    assert np.allclose(v.max(0),[size[0]/2,size[1],size[2]/2],atol=.003)
    xyz,inv=np.unique(v,axis=0,return_inverse=True)
    faces=inv.ravel()[ix]
    edges=set(); adj=[[] for _ in xyz]
    for a,b,c in faces.tolist():
        for u,w in ((a,b),(b,c),(c,a)):
            assert u!=w and (u,w) not in edges,(name,u,w)
            edges.add((u,w));adj[u].append(w)
    assert all((w,u) in edges for u,w in edges)
    visited=set();stack=[0]
    while stack:
        node=stack.pop()
        if node in visited:continue
        visited.add(node);stack.extend(adj[node])
    assert len(visited)==len(xyz)
    a,b,c=v[ix].transpose(1,0,2)
    area=np.cross(b-a,c-a)
    assert np.linalg.norm(area,axis=-1).min()>1e-7
    facing=np.einsum('ij,ij->i',area,n[ix].mean(1))
    assert np.einsum('ij,ij->i',a,area).sum()>0
    stats=dict(name=name,size_mm=size.tolist(),triangles=len(ix),map_size=SIZES[name],open_edges=0,connected_shells=1,normal_errors=int((facing<=0).sum()))
    if name=='Bracket':
        tests=measure(name,v[ix].copy())
        assert tests['open_count']==12
        stats['open_count']=tests['open_count']
        stats['opening_mm']=tests['center_mm']
    if name=='Frame':
        stats['opening_mm']=[opening(intervals(v[ix],x,z,0),0) for x,z in ((0,2),(2,0))]
        assert min(stats['opening_mm'])>170
    if name in ('Ridge','Roof'):
        foot=xyz[abs(xyz[:,1]-(106 if name=='Roof' else 0))<.05]
        stats['joint_mm']=np.round(np.ptp(foot,axis=0)[[0,2]].astype(float),3).tolist()
        contact=foot[:,[0,2]]
        if name=='Roof':
            for x in (-142,142):
                for z in (-12,12):
                    assert np.linalg.norm(contact-[x,z],axis=1).min()<.005
        else:assert (np.abs(contact)<=[140.005,11.005]).all()
    print(name,len(ix),'faces, normal errors',stats['normal_errors'],stats.get('joint_mm',''))
    return stats
def layout(checks):
    with (ART/'Tripo_B/placement.csv').open(encoding='utf-8-sig') as file:
        rows=list(csv.DictReader(file))
    assert len(rows)==len(set(r['id'] for r in rows))==9
    sizes={i['name']:np.array(i['size_mm']) for i in checks}
    bounds={'assembly':[],'tray':[]}
    for row in rows:
        name=row['id'].rsplit('_',1)[0]
        w,h,d=sizes[name]
        for mode,boxes in bounds.items():
            p=np.array([float(row[f'{mode}_{axis}_m']) for axis in 'xyz'])*1000
            lo,hi=p-[w/2,0,d/2],p+[w/2,h,d/2]
            for a,b in boxes:
                assert np.min(np.minimum(hi,b)-np.maximum(lo,a))<.005, (row['id'],mode)
            boxes.append((lo,hi))
            if mode=='tray':
                center=-1600 if row['rack']=='Left' else 1600
                back=p[2]>0
                assert abs(p[1]-(925 if back else 710))<.005
                assert abs(p[0]-center)+w/2<=628
                assert abs(p[2]-(240 if back else -220))+d/2<=(201 if back else 221)
    assert np.allclose(np.ptp(np.vstack(bounds['assembly']),axis=0),[600,400,420])
    print('Nine seats, assembly and tray dimensions verified.')

if __name__=='__main__':
    checks=[inspect(name) for name in NAMES]
    assert not any(item['normal_errors'] for item in checks)
    layout(checks)
    (OUT/'checks.json').write_text(json.dumps(checks,indent=2)+'\n',encoding='utf8')
