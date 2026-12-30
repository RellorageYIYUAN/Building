"""Bake the CC0 3DAssets.dev starter court v1 into static indexed URP scenery.
Usage from repo root: python Deliverables/Art/Round3/bake_palace.py [path-to-model.glb]
This reads only the published asset's quantized positions, normals and triangle lists.
"""
from collections import defaultdict
from hashlib import sha256
from math import cos, sin, tau
from pathlib import Path
from struct import pack, unpack_from
from urllib.request import urlopen
import json
import sys

url = 'https://cdn.3dassets.dev/assets/36222/v1/model.glb'
source = Path(sys.argv[1]).read_bytes() if len(sys.argv) > 1 else urlopen(url, timeout=45).read()
if sha256(source).hexdigest() != 'e493f805d664588df64ca784bc545d94a250d5469cb2d60bf32527a697031f33':
    raise ValueError('Unexpected scene revision. Review node names and licence first.')
length = unpack_from('<I', source, 12)[0]
g = json.loads(source[20:20+length])
binary = memoryview(source)[28+length:]
nodes = g['nodes']
roots = nodes[0]['children']
parts = defaultdict(lambda: ([], []))

def values(index):
    a = g['accessors'][index]
    view = g['bufferViews'][a['bufferView']]
    offset = view['byteOffset'] + a.get('byteOffset', 0)
    if a['componentType'] == 5123:
        return unpack_from('<%dH' % a['count'], binary, offset)
    assert a['type'] == 'VEC3' and a['componentType'] == 5122 and a['normalized']
    return [tuple(k / 32767 for k in unpack_from('<hhh', binary, offset + i*view['byteStride']))
            for i in range(a['count'])]

def emit(index, parent, yaw, group, override=None):
    node = nodes[index]
    tx, ty, tz = override if override is not None else node['translation']
    c, s = yaw
    x, y, z = parent[0]+c*tx+s*tz, parent[1]+ty, parent[2]+c*tz-s*tx
    if 'rotation' in node:
        qx, qy, qz, qw = node['rotation']
        assert abs(qx) + abs(qz) < 1e-6
        a, b = 1-2*qy*qy, 2*qw*qy
        c, s = c*a-s*b, s*a+c*b
    for child in node.get('children', []):
        emit(child, (x,y,z), (c,s), group)
    if 'mesh' not in node:
        return
    sx,sy,sz = node.get('scale', [1,1,1])
    for p in g['meshes'][node['mesh']]['primitives']:
        vertices, faces = parts[group, p['material']]
        start = len(vertices)
        for (i,j,k), (u,v,w) in zip(values(p['attributes']['POSITION']), values(p['attributes']['NORMAL'])):
            vertices.append((x+c*i*sx+s*k*sz, y+j*sy, -z+s*i*sx-c*k*sz, c*u+s*w, v, s*u-c*w))
        ids = values(p['indices'])
        for i in range(0,len(ids),3):
            faces.extend((start+ids[i], start+ids[i+2], start+ids[i+1]))

def place(i,x,y,z,group):
    emit(roots[i], (0,0,0), (1,0), group, (x,y,z))

# Open up the central 18 m for the actual playable pavilion and gate.
# Preserve the pond, bridge, flowers, gallery and hall as complete clusters.
for i in range(86,184):
    x,y,z = nodes[roots[i]]['translation']
    if i in (130,166,167):
        z -= 8
    elif i in (131,132,133,168,169,170,171,172,178,179):
        z += 8
    elif i in (99,100) or x < 0:
        x -= 10
    else:
        x += 7
    zone = 'North' if z < -11 else 'South' if z > 11 else 'West' if x < 0 else 'East'
    place(i,x,y,z,zone)
for i in range(60,64):
    x,y,z = nodes[roots[i]]['translation']
    place(i,22 if x>0 else -22,y,22 if z>0 else -22,'Wall')
for n in range(-18,19,4):
    place(64,n,0,-22,'Wall')
    if abs(n)>2: place(82,n,0,22,'Wall')
    place(70,-22,0,n,'Wall')
    place(76,22,0,n,'Wall')

# Frame the initial view with flowering trees on either side of the court.
for x,z in [(-9.8,-8.6),(10.8,-9.1),(12.2,10.2),(-11.7,12.0)]:
    place(146,x,0,z,'East' if x>0 else 'West')

# Low, faceted hills continue past the outer wall in every viewing direction.
# This group uses four metres per unit so the same 16-bit buffer suffices.
for rgb in [(.27,.40,.32), (.30,.47,.47), (.46,.60,.65)]:
    g['materials'].append({'pbrMetallicRoughness': {
        'baseColorFactor': [*rgb,1], 'metallicFactor':0, 'roughnessFactor':1}})
for layer in range(3):
    v, f = parts['Hills',12+layer]
    for n in range(97):
        a = n*tau/96
        ridge = 1.2*sin(5*a+layer)+.7*sin(11*a+layer*3)+.35*cos(23*a)
        for ring in range(3):
            radius = ((32 if layer==0 else 38+layer*11), 41+layer*19+ridge*2, 57+layer*23)[ring]
            height = (-.7, (5.4+layer*4.5)+ridge*(1.45+layer), -2)[ring]
            v.append((radius*cos(a)/4, height/4, radius*sin(a)/4, -.6*cos(a),.8,-.6*sin(a)))
        if n:
            for j in range(2):
                k = (n-1)*3+j
                f.extend((k,k+3,k+1,k+1,k+3,k+4))

v, f = parts['Hills',12]
k = len(v)
v.extend((x,-.24,z,0,1,0) for x,z in [(-14,-14),(-14,14),(14,14),(14,-14)])
f.extend((k,k+1,k+2,k,k+2,k+3))

# Cheap distant paving instead of repeating a bevelled 1,836-triangle module.
v, f = parts['Ground',0]
for i in range(-24,24,2):
    for j in range(-24,24,2):
        if -18 <= i < -10 and -8 <= j < 0: continue
        k = len(v)
        v.extend((i+dx,0,j+dz,0,1,0) for dx,dz in [(0,0),(0,2),(2,2),(2,0)])
        f.extend((k,k+1,k+2,k,k+2,k+3))
# Close the plot edges down to the terrain and add narrow joints between slabs.
for dx,dz in [(1,0),(0,1),(-1,0),(0,-1)]:
    k=len(v)
    for t,h in [(-24,-1.05),(-24,0),(24,0),(24,-1.05)]:
        v.append((24*dx-t*dz,h,24*dz+t*dx,dx,0,dz))
    f.extend((k,k+1,k+2,k,k+2,k+3))
v, f = parts['Ground',11]
for i in range(-24,24,2):
    for j in range(-24,24,2):
        if -18 <= i < -10 and -8 <= j < 0: continue
        for w,d in [(.018,2),(2,.018)]:
            k = len(v)
            v.extend((i+dx,.003,j+dz,0,1,0) for dx,dz in [(0,0),(0,d),(w,d),(w,0)])
            f.extend((k,k+1,k+2,k,k+2,k+3))
out = Path('Assets/Workshop/Art/Round2/PalaceGrounds.palace')
with out.open('wb') as fp:
    fp.write(pack('<4sii',b'PAV1',len(g['materials']),len(parts)))
    for m in g['materials']:
        p = m['pbrMetallicRoughness']
        fp.write(pack('<5f',*p['baseColorFactor'][:3],p['metallicFactor'],1-p.get('roughnessFactor',1)))
    for (zone,mat),(vertices,indices) in sorted(parts.items()):
        fp.write(pack('<8siii',zone.encode(),mat,len(vertices),len(indices)))
        for row in vertices:
            fp.write(pack('<6h',*(round(a*1024) for a in row[:3]),*(round(a*32767) for a in row[3:])))
        assert len(vertices)<65536
        fp.write(pack('<%dH'%len(indices),*indices))
print('Baked',len(parts),'batches,',sum(len(t)//3 for _,t in parts.values()),'triangles.')
