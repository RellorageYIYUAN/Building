"""Remove only the isolated center panel in this specific Meshy low model."""
from measure import ROOT, read_glb, np, struct, json
import hashlib
src=ROOT/'Bracket_Low24k/Bracket_Low24k.glb'
dst=ROOT/'Bracket_Low24k/Bracket_ClearCenter.glb'
buf=src.read_bytes()
if hashlib.sha256(buf).hexdigest()!='b9d8849690babfc51e5b2dd386806bd6e571a43936c60f99afec0e3aebbb9cb8': raise ValueError('Unexpected low model')
n=struct.unpack_from('<I',buf,12)[0]
doc=json.loads(buf[20:20+n])
raw=memoryview(buf)[28+n:]
tri=read_glb(src)
lo=tri.min((0,1)); hi=tri.max((0,1))
xyz=(tri-(hi+lo)*.5)*([507,48,355]/(hi-lo))
inside=(abs(xyz[:,:,0])<168)&(abs(xyz[:,:,2])<92)
keep=~inside.any(1)
assert len(keep)==24000 and (~keep).sum()==588 and (inside.all(1)==~keep).all()
# The cut is only allowed across empty space. No cut triangles or shared vertices.
assert np.max(abs(xyz[~keep][:,:,[0,2]])-[168,92])<-8
assert np.min(np.max(abs(xyz[keep][:,:,[0,2]])-[168,92],axis=2))>8
prim=doc['meshes'][0]['primitives'][0]
def data(bv):
    offset=bv.get('byteOffset',0)
    return raw[offset:offset+bv['byteLength']]
def array(acc):
    assert not acc.get('byteOffset') and acc['componentType'] in (5125,5126)
    view=doc['bufferViews'][acc['bufferView']]
    assert 'byteStride' not in view
    return np.frombuffer(data(view),dtype='<u4' if acc['componentType']==5125 else '<f4').reshape(acc['count'],-1)
ind=doc['accessors'][prim['indices']]
ix=array(ind).reshape(-1,3)
used,rev=np.unique(ix[keep].ravel(),return_inverse=True)
assert not np.intersect1d(used,ix[~keep]).size
changed={ind['bufferView']:rev.astype('<u4').tobytes()}
ind['count']=rev.size
for idx in prim['attributes'].values():
    acc=doc['accessors'][idx]
    arr=array(acc)[used]
    acc['count']=len(arr)
    if 'min' in acc:acc['min']=arr.min(0).tolist()
    if 'max' in acc:acc['max']=arr.max(0).tolist()
    changed[acc['bufferView']]=arr.tobytes()
payload=bytearray()
for i,view in enumerate(doc['bufferViews']):
    piece=changed.get(i,data(view))
    view.update(byteOffset=len(payload),byteLength=len(piece))
    payload+=piece
    payload+=b'\0'*(-len(payload)%4)
doc['buffers'][0]['byteLength']=len(payload)
head=json.dumps(doc,separators=(',',':')).encode()
head+=b' '*(-len(head)%4)
output=struct.pack('<4sIII4s',b'glTF',2,len(head)+len(payload)+28,len(head),b'JSON')+head+struct.pack('<I4s',len(payload),b'BIN\0')+payload
if dst.exists(): assert dst.read_bytes()==output
else: dst.write_bytes(output)
assert np.array_equal(read_glb(dst),tri[keep])
print('Isolated panel removed. 23412 faces preserved without changes.')
