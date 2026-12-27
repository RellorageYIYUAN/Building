"""Export each kit piece as a binary FBX for Unity and a self-contained PBR GLB."""
from kit import *
import shutil
import struct,zlib,json
from io import BytesIO
pack=struct.pack
def glb(name,v,f,n,uv):
    blob=bytearray()
    views=[]; acc=[]
    def store(data,target=None):
        while len(blob)%4:blob.append(0)
        view={'buffer':0,'byteLength':len(data),'byteOffset':len(blob)}
        if target: view['target']=target
        views.append(view);blob.extend(data)
        return len(views)-1
    def attr(data,kind):
        dt,typ,target=('<f4',5126,34962) if kind!='SCALAR' else (('<u2',5123,34963) if data.max()<65535 else ('<u4',5125,34963))
        data=data.astype(dt)
        obj={'bufferView':store(data.tobytes(),target),'componentType':typ,'count':len(data),'type':kind}
        if len(acc)==0: obj.update(min=data.min(0).tolist(),max=data.max(0).tolist())
        acc.append(obj)
        return len(acc)-1
    # Reflection to glTF front +Z. Reverse winding after the reflection.
    flip=np.array([1.,1.,-1.])
    pos=(v*flip*.001)[f[:,::-1]].reshape(-1,3)
    norm=(n.reshape(-1,3,3)[:,::-1].reshape(-1,3)*flip).round(6)
    rows,ix=np.unique(np.c_[pos,norm,uv[:,::-1].reshape(-1,2)].astype('<f4'),axis=0,return_inverse=True)
    attrs={'POSITION':attr(rows[:,:3],'VEC3'),'NORMAL':attr(rows[:,3:6],'VEC3'),'TEXCOORD_0':attr(rows[:,6:],'VEC2')}
    primitive={'attributes':attrs,'indices':attr(ix.ravel(),'SCALAR'),'material':0}
    images=[{'mimeType':'image/png','bufferView':store(path.read_bytes())} for path in
            (ASSETS/name/(name+'_BaseColor.png'),TMP/name/(name+'_ORM.png'))]
    mat={'name':'Palace Workshop URP','pbrMetallicRoughness':{'baseColorTexture':{'index':0},'metallicRoughnessTexture':{'index':1}},
         'occlusionTexture':{'index':1,'strength':.82}}
    while len(blob)%4:blob.append(0)
    doc={'asset':{'version':'2.0','generator':'Palace Workshop / procedural kit'},'scene':0,
         'scenes':[{'nodes':[0]}],'nodes':[{'name':name,'mesh':0}],'meshes':[{'name':name,'primitives':[primitive]}],
         'accessors':acc,'bufferViews':views,'buffers':[{'byteLength':len(blob)}],
         'materials':[mat],'images':images,'textures':[{'source':0},{'source':1}]}
    h=json.dumps(doc,separators=(',',':')).encode()
    h+=b' '*(-len(h)%4)
    (MODELS/(name+'.glb')).write_bytes(pack('<4sIII4s',b'glTF',2,28+len(h)+len(blob),len(h),b'JSON')+h+pack('<I4s',len(blob),b'BIN\0')+blob)
    print('GLB vertices',len(rows))

class Long(int):pass
def prop(x):
    if isinstance(x,Long):return b'L'+pack('<q',x)
    if isinstance(x,int):return b'I'+pack('<i',x)
    if isinstance(x,float):return b'D'+pack('<d',x)
    if isinstance(x,str):
        a=x.encode()
        return b'S'+pack('<I',len(a))+a
    if isinstance(x,bytes):return b'R'+pack('<I',len(x))+x
    if isinstance(x,np.ndarray):
        c,dt=(b'd','<f8') if x.dtype.kind=='f' else (b'i','<i4')
        b=zlib.compress(x.astype(dt).tobytes())
        return c+pack('<III',x.size,1,len(b))+b
    raise TypeError(type(x))
def node(name,*args,sub=()):return (name.encode(),args,sub)
def write_node(file,record):
    name,args,sub=record
    start=file.tell()
    attrs=b''.join(map(prop,args))
    file.write(pack('<IIIB',0,len(args),len(attrs),len(name))+name+attrs)
    for item in sub:write_node(file,item)
    if sub:file.write(bytes(13))
    end=file.tell()
    file.seek(start);file.write(pack('<I',end));file.seek(end)
def fbx(name,v,f,n,uv):
    # FBX's right-handed, Y-up basis. Units are centimetres.
    G,M,A=Long(11001),Long(11002),Long(11003)
    P=lambda key,kind,*values:node('P',key,kind,'','',*values)
    props=lambda *args:node('Properties70',sub=args)
    header=node('FBXHeaderExtension',sub=[node('FBXHeaderVersion',1003),node('FBXVersion',7400),
        node('EncryptionType',0),
        node('CreationTimeStamp',sub=[node('Version',1000),node('Year',1970),node('Month',1),node('Day',1),
            node('Hour',10),node('Minute',0),node('Second',0),node('Millisecond',0)]),
        node('Creator','Palace Workshop')])
    documents=node('Documents',sub=[node('Count',1),node('Document',Long(1000),'Scene','Scene',sub=[
        props(P('ActiveAnimStackName','KString','')),node('RootNode',Long(0))])])
    settings=node('GlobalSettings',sub=[node('Version',1000),props(
        P('UpAxis','int',1),P('UpAxisSign','int',1),P('FrontAxis','int',2),P('FrontAxisSign','int',-1),
        P('CoordAxis','int',0),P('CoordAxisSign','int',1),P('OriginalUpAxis','int',1),
        P('OriginalUpAxisSign','int',1),P('UnitScaleFactor','double',1.),P('OriginalUnitScaleFactor','double',1.))])
    defs=node('Definitions',sub=[node('Version',100),node('Count',4)]+[node('ObjectType',key,sub=[node('Count',1)]) for key in ('GlobalSettings','Geometry','Model','Material')])
    flip=np.array([-1.,1.,1.])
    idx=f[:,::-1].copy()
    idx[:,-1]=-idx[:,-1]-1
    uv=uv[:,::-1].copy()
    uv[:,:,1]=1-uv[:,:,1]
    def layer(kind,mapping,ref,*items):
        return node('LayerElement'+kind,0,sub=[node('Version',101),node('Name','UVMap' if kind=='UV' else ''),
           node('MappingInformationType',mapping),node('ReferenceInformationType',ref),*items])
    geometry=node('Geometry',G,name+'\0\1Geometry','Mesh',sub=[
        node('GeometryVersion',124),node('Vertices',v*flip*.1),node('PolygonVertexIndex',idx),
        layer('Normal','ByPolygonVertex','Direct',node('Normals',n.reshape(-1,3,3)[:,::-1].reshape(-1,3)*flip)),
        layer('UV','ByPolygonVertex','IndexToDirect',node('UV',uv),node('UVIndex',np.arange(idx.size))),
        layer('Material','AllSame','IndexToDirect',node('Materials',np.array([0]))),
        node('Layer',0,sub=[node('Version',100)]+[node('LayerElement',sub=[node('Type','LayerElement'+kind),node('TypedIndex',0)]) for kind in ('Normal','Material','UV')])])
    model=node('Model',M,name+'\0\1Model','Mesh',sub=[node('Version',232),props(
        P('Lcl Translation','Lcl Translation',0.,0.,0.),P('Lcl Rotation','Lcl Rotation',0.,0.,0.),P('Lcl Scaling','Lcl Scaling',1.,1.,1.)),
        node('Shading','Y'),node('Culling','CullingOff')])
    mat=node('Material',A,name+'\0\1Material','',sub=[node('Version',102),node('ShadingModel','phong'),
        props(P('DiffuseColor','Color',1.,1.,1.))])
    objs=node('Objects',sub=[geometry,model,mat])
    links=node('Connections',sub=[node('C','OO',M,Long(0)),node('C','OO',G,M),node('C','OO',A,M)])
    file=BytesIO()
    file.write(b'Kaydara FBX Binary  \x00\x1a\x00'+pack('<I',7400))
    for item in (header,node('FileId',bytes.fromhex('28b32aebb624ccc2bfc8b02aa92bfcf1')),
                 node('CreationTime','1970-01-01 10:00:00:000'),node('Creator','Palace Workshop'),
                 settings,documents,node('References'),defs,objs,links):
        write_node(file,item)
    file.write(bytes(13)+bytes.fromhex('fabcab09d0c8d466b176fb831cf7267e'))
    file.write(bytes(16-file.tell()%16)+bytes(4)+pack('<I',7400)+bytes(120)+bytes.fromhex('f85a8c6adef5d97eece90ce3758f290b'))
    (ASSETS/name/(name+'.fbx')).write_bytes(file.getvalue())
    print('FBX bytes',file.tell())

if __name__=='__main__':
    MODELS.mkdir(exist_ok=True,parents=True)
    shutil.copyfile(ART/'Parametric_B/Bracket.glb',MODELS/'Bracket.glb')
    for name in names():
        print(name,end=' ')
        d=np.load(TMP/name/'mesh.npz')
        args=[d[k] for k in ('v','f','n','uv')]
        glb(name,*args)
        fbx(name,*args)
