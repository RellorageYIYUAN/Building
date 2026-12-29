"""Compare corridor widths and projected apertures in a 507 x 48 x 355 mm bracket.
Start from project root in Python with NumPy. All inputs are local, no Meshy calls.
"""
from pathlib import Path
import json,struct,sys
import numpy as np
ROOT=Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT.parent.parent/'Tripo_B/source'))
import palace

def read_glb(file):
    buf=file.read_bytes()
    tag,v,size,n,fmt=struct.unpack_from('<4sIII4s',buf)
    assert tag==b'glTF' and v==2 and size==len(buf) and fmt==b'JSON'
    g=json.loads(buf[20:20+n])
    def access(key):
        acc=g['accessors'][key]
        bv=g['bufferViews'][acc['bufferView']]
        typ={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[acc['componentType']]
        dim={'SCALAR':1,'VEC3':3}[acc['type']]
        off=28+n+bv.get('byteOffset',0)+acc.get('byteOffset',0)
        assert bv.get('byteStride',0) in (0,np.dtype(typ).itemsize*dim) and 'sparse' not in acc
        return np.frombuffer(buf,dtype=typ,count=dim*acc['count'],offset=off).reshape(-1,dim)
    rows=[]
    for node in g['nodes']:
        assert 'matrix' not in node or np.allclose(np.asarray(node['matrix']).reshape(4,4),np.eye(4))
        assert node.get('rotation',[0,0,0,1])==[0,0,0,1] and node.get('scale',[1,1,1])==[1,1,1] and node.get('translation',[0,0,0])==[0,0,0]
        if 'mesh' not in node: continue
        for p in g['meshes'][node['mesh']]['primitives']:
            assert p.get('mode',4)==4
            rows.append(access(p['attributes']['POSITION'])[access(p['indices']).reshape(-1,3)])
    a=np.concatenate(rows,axis=0)
    assert np.ptp(a[:,:,0])>np.ptp(a[:,:,2])>np.ptp(a[:,:,1])
    return a

def intervals(tri,axis,up,h):
    # Intersect every triangle with the chosen plane. Both faces block the ray.
    a=tri[:,:,up]
    tri=tri[(a.min(1)<=h)&(a.max(1)>h)]
    a=tri[:,:,up]
    b=np.roll(a,1,axis=1)
    cross=(a>h)!=(b>h)
    x=tri[:,:,axis]; y=np.roll(x,1,axis=1)
    t=(h-a[cross])/(b[cross]-a[cross])
    hits=(x[cross]+(y[cross]-x[cross])*t).reshape(-1,2)
    hits.sort(axis=1);hits=hits[hits[:,0].argsort()]
    ends=np.maximum.accumulate(hits[:,1])
    if not len(ends):return []
    split=np.nonzero(hits[1:,0]>ends[:-1]+.001)[0]
    return list(zip(hits[np.r_[0,split+1],0],ends[np.r_[split,len(ends)-1]]))

def opening(walls,c):
    for (_,a),(b,_) in zip(walls,walls[1:]):
        if a<c<b:return round(float(b-a),2)
    return 0.0

def measure(name,tri):
    a=tri.reshape(-1,3)
    lo=a.min(0);hi=a.max(0)
    a-=lo
    a*=[507,48,355]/(hi-lo)
    a-=[253.5,0,177.5]
    record={'name':name,'triangles':len(tri),'center_mm':[opening(intervals(tri,x,z,0),0) for x,z in [(0,2),(2,0)]]}
    for axis,centers,side in [(0,[-142.5,-47.5,47.5,142.5],'front'),(2,[-57,57],'side')]:
        for h in (13,34):
            walls=intervals(tri,axis,1,h)
            record[f'{side}_{h}_mm']=[opening(walls,c) for c in centers]
    record['open_count']=sum(w>=2 for key,widths in record.items() if key.startswith(('front_','side_')) for w in widths)
    print(record,flush=True)
    return record

def main():
    palace.bracket()
    records=[measure('Reference',np.array([t[:3] for t in palace.mesh],dtype=np.float32))]
    for name in ['Bracket_01','Bracket_High','Bracket_Low24k']:
        file=(ROOT.parent if name=='Bracket_01' else ROOT)/name/(name+'.glb')
        if file.is_file(): records.append(measure(name,read_glb(file)))
    corrected=ROOT/'Bracket_Low24k/Bracket_ClearCenter.glb'
    if corrected.exists(): records.append(measure('Bracket_ClearCenter',read_glb(corrected)))
    (ROOT/'openings.json').write_text(json.dumps(records,indent=2)+'\n',encoding='utf-8')

if __name__=='__main__': main()
