'use strict'
// Check original exported alpha, content boxes and serialised Unity sprite settings from the project root.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const sharp=require('sharp')
const ui=path.join(process.argv[2]||'.','Assets/Workshop/Art/UI/Round2')
const kinds=['Base','Pillar','Frame','Bracket','Roof','Ridge'].map(k=>'Codex_'+k)
async function main(){
 const names=[...kinds,'BadgeLocked','MarkerNeutral','SealPassed']
 const info=[]
 for (const name of names){
  const file=path.join(ui,name+'.png')
  const size=kinds.includes(name)?512:name==='SealPassed'?256:128
  const yaml=fs.readFileSync(file+'.meta','utf8')
  assert.match(yaml,/spriteMode: 1\b/); assert.match(yaml,/sRGBTexture: 1\b/)
  assert.match(yaml,/alphaIsTransparency: 1\b/); assert.match(yaml,/textureType: 8\b/)
  const {data,info:meta}=await sharp(file).raw().toBuffer({resolveWithObject:true})
  assert.deepEqual([meta.width,meta.height,meta.channels],[size,size,4])
  let l=size,t=size,r=-1,b=-1,soft=0,solid=0
  for(let y=0;y<size;y++)for(let x=0;x<size;x++){
   const a=data[(y*size+x)*4+3]
   if(!a) continue
   if(a===255)solid++;else soft++
   l=Math.min(l,x);t=Math.min(t,y);r=Math.max(r,x);b=Math.max(b,y)
  }
  const center=data[(size*size/2+size/2)*4+3]
  if(['MarkerNeutral','Codex_Frame','Codex_Bracket'].includes(name))assert.equal(center,0)
  assert(soft>0 && solid>0 && l>0 && t>0 && r<size-1 && b<size-1,name+' touches image boundary')
  if(kinds.includes(name))assert(Math.abs(Math.max(r-l+1,b-t+1)-459)<=4,name)
  info.push({name,size,bounds:[l,t,r,b],soft,solid,center})
 }
 console.table(info)
 fs.writeFileSync(path.join(__dirname,'../sprites.json'),JSON.stringify(info,null,2)+'\n')
}
main().catch(e=>{console.error(e);process.exitCode=1})
