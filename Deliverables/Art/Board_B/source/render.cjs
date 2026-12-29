// Read only the six project GLBs and the placement table. The cache is disposable.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');
const {execFileSync} = require('node:child_process');
const assert = require('node:assert/strict');
const art = path.resolve(__dirname, '../..');
const tmp = path.resolve(art, '../../.local/board');
const bin = path.join(tmp, process.platform === 'win32' ? 'layers.exe' : 'layers');
const quality = process.argv.includes('--proof') ? 2 : 7;
const az = 24*Math.PI/180, el = 14*Math.PI/180;
const sin = Math.sin, cos = Math.cos;
const list=fs.readFileSync(path.join(art,'Palace_B/placement.csv'),'utf8').trim().split(/\r?\n/).slice(1).map(r=>r.split(','));
const meshDir=path.join(art,'Palace_B/Models');
const info={az,el,ppm:quality};
fs.mkdirSync(tmp,{recursive:true});
function compile(){
  execFileSync(process.env.CXX||'g++',['-std=c++17','-O3',path.join(__dirname,'layers.cpp'),'-o',bin],{stdio:'inherit'});
}

async function draw(name){
  const source=fs.readFileSync(path.join(meshDir,name+'.glb'));
  assert.equal(source.toString('ascii',0,4),'glTF');
  const end=20+source.readUInt32LE(12),g=JSON.parse(source.toString('utf8',20,end));
  const buf=i=>{let view=g.bufferViews[i], start=end+8+(view.byteOffset||0); return source.subarray(start,start+view.byteLength)};
  const mesh=g.meshes[0].primitives[0], att=mesh.attributes;
  function data(i){
    const a=g.accessors[i], b=buf(a.bufferView);
    assert(!a.byteOffset&&!g.bufferViews[a.bufferView].byteStride);
    const T={5126:Float32Array,5123:Uint16Array,5125:Uint32Array}[a.componentType];
    return new T(b.buffer,b.byteOffset,b.length/T.BYTES_PER_ELEMENT);
  }
  const pos=data(att.POSITION),normal=data(att.NORMAL),uv=data(att.TEXCOORD_0),faces=data(mesh.indices);
  const count=pos.length/3;
  const nodes=list.filter(r=>r[1].endsWith('_'+name));
  assert.equal(nodes.length,name==='Pillar'?4:1);
  const vertices = new Float32Array(count*8*nodes.length),indices=new Uint32Array(faces.length*nodes.length);
  let tx=0,ty=0;
  nodes.forEach((r,id)=>{
    for(let i=0;i<count;i++){
      const x=(pos[3*i]+Number(r[2]))*1000,y=pos[3*i+1]*1000,z=(pos[3*i+2]-Number(r[4]))*1000;
      vertices.set([x,y,z,normal[i*3],normal[i*3+1],normal[i*3+2],uv[i*2],uv[i*2+1]],(id*count+i)*8);
      tx=Math.max(tx,Math.abs(x*cos(az)-z*sin(az)));
      ty=Math.max(ty,Math.abs(y*cos(el)-(sin(az)*x+cos(az)*z)*sin(el)));
    }
    for(let i=0;i<faces.length;i++)indices[id*faces.length+i]=faces[i]+count*id;
  });
  const [albedo,orm]=await Promise.all(g.images.map(i=>sharp(buf(i.bufferView)).removeAlpha().toColourspace('srgb').raw().toBuffer({resolveWithObject:true})));
  const [tw,th]=[albedo.info.width,albedo.info.height];
  assert.equal(albedo.data.length,tw*th*3);assert.equal(orm.data.length,tw*th*3);
  const header=Uint32Array.of(count*nodes.length,indices.length/3,tw,th);
  const input=path.join(tmp,'layer.bin'),output=path.join(tmp,'layer.rgba');
  fs.writeFileSync(input,Buffer.concat([Buffer.from(header.buffer),Buffer.from(vertices.buffer),Buffer.from(indices.buffer),albedo.data,orm.data]));
  const k=quality*2, width=Math.ceil(tx+1)*2*k,height=Math.ceil(ty+1)*2*k;
  execFileSync(bin,[input,output,width,height,az,el,k].map(String),{stdio:'inherit'});
  const b=fs.readFileSync(output);
  let left=width,right=0,top=height,bottom=0;
  for(let y=0;y<height;y++)for(let x=0;x<width;x++){
    if(!b[4*(y*width+x)+3])continue;
    left=Math.min(left,x);right=Math.max(right,x);top=Math.min(top,y);bottom=Math.max(bottom,y);
  }
  left-=left%2;top-=top%2;
  const w=Math.ceil((right-left+1)/2),h=Math.ceil((bottom-top+1)/2);
  await sharp(b,{raw:{width,height,channels:4}}).extract({left,top,width:w*2,height:h*2})
    .resize(w,h).png({compressionLevel:8}).toFile(path.join(tmp,name+'.png'));
  info[name]={x:(left-width/2)/k,y:(top-height/2)/k,w:w/quality,h:h/quality};
  console.log(name, info[name]);
}
(async()=>{
  compile();
  for(const n of ['Ridge','Roof','Bracket','Frame','Pillar','Base'])await draw(n);
  fs.writeFileSync(path.join(tmp,'layout.json'),JSON.stringify(info,null,2));
  for(const f of ['layer.bin','layer.rgba'])fs.unlinkSync(path.join(tmp,f));
})().catch(e=>{console.error(e);process.exitCode=1});
