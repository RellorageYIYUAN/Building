"""Prepare disposable in-memory Unity inspection meshes. No changes to source assets."""
from measure import ROOT, struct, np, json, palace
WORK=ROOT.parents[3]/'.local/MeshyMcpCheck/Retopo'
WORK.mkdir(parents=True,exist_ok=True)
def export(name,pos,norm,uv,ix,base):
    # GLB is right-handed. Mirror Z for Unity and reverse each winding.
    pos=pos.copy()
    pos[:,2]*=-1
    norm=norm.copy()
    norm[:,2]*=-1
    uv=uv.copy()
    uv[:,1]=1-uv[:,1]
    with (WORK/(name+'.bin')).open('wb') as out:
        out.write(struct.pack('<iii',len(pos),ix.size,len(base)))
        for stream in [pos,norm,uv]:out.write(stream.astype('<f4').tobytes())
        out.write(ix[:,::-1].astype('<i4').tobytes())
        out.write(base)
    print(name,len(pos),len(ix),len(base))
def make(name,file):
    buf=file.read_bytes()
    n=struct.unpack_from('<I',buf,12)[0]
    g=json.loads(buf[20:20+n])
    def blob(num):
        v=g['bufferViews'][num]
        off=28+n+v.get('byteOffset',0)
        return memoryview(buf)[off:off+v['byteLength']]
    def data(num):
        acc=g['accessors'][num]
        assert not acc.get('byteOffset')
        return np.frombuffer(blob(acc['bufferView']),{5123:'<u2',5125:'<u4',5126:'<f4'}[acc['componentType']]).reshape(acc['count'],-1)
    p=g['meshes'][0]['primitives'][0]
    a=p['attributes']
    tex=g['materials'][p['material']]['pbrMetallicRoughness']['baseColorTexture']['index']
    color=blob(g['images'][g['textures'][tex]['source']]['bufferView'])
    export(name,data(a['POSITION']),data(a['NORMAL']),data(a['TEXCOORD_0']),data(p['indices']).reshape(-1,3),color)

palace.bracket()
pos=np.array([t[:3] for t in palace.mesh],dtype=np.float32).reshape(-1,3)
pos[:,2]*=-1
export('Reference',pos,np.zeros_like(pos),np.zeros_like(pos[:,:2]),np.arange(len(pos)).reshape(-1,3),b'')
make('Original', ROOT.parent/'Bracket_01/Bracket_01.glb')
make('High',ROOT/'Bracket_High/Bracket_High.glb')
make('Low',ROOT/'Bracket_Low24k/Bracket_Low24k.glb')
make('ClearCenter',ROOT/'Bracket_Low24k/Bracket_ClearCenter.glb')
