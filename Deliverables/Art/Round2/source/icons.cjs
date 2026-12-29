const fs=require('node:fs'),path=require('node:path'),sharp=require('sharp')
const dst=path.join(process.argv[2],'Assets/Workshop/Art/UI/Round2')
if(!fs.existsSync(path.join(process.argv[2],'B-art-sandbox'))) throw Error('Use the marked art sandbox')
fs.mkdirSync(dst,{recursive:true})
function draw(name,dim,body){
 const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${dim}" height="${dim}" viewBox="-4 -4 136 136">${body}</svg>`
 fs.writeFileSync(path.join(__dirname,name+'.svg'),svg)
 return sharp(Buffer.from(svg)).png().toFile(path.join(dst,name+'.png'))
}
const four=shape=>[0,90,180,270].map(deg=>`<g transform="rotate(${deg} 64 64)">${shape}</g>`).join('')
Promise.all([
draw('MarkerNeutral',128,`<g fill="none"><circle cx="64" cy="64" r="49" stroke="#182f35" stroke-width="12"/><circle cx="64" cy="64" r="49" stroke="#fffbea" stroke-width="6"/></g>
${four('<path d="M64 2L76 14 64 26 52 14Z" fill="#fffbea" stroke="#182f35" stroke-width="3"/><path fill="#315358" d="M64 9L69 14 64 19 59 14Z"/>')}`),
draw('BadgeLocked',128,`<path d="M37 55V40a27 27 0 0 1 54 0v15" fill="none" stroke="#e3cb91" stroke-width="19"/>
<path d="M37 55V40a27 27 0 0 1 54 0v15" fill="none" stroke="#213d3e" stroke-width="13"/>
<path fill="#213d3e" fill-rule="evenodd" stroke="#e3cb91" stroke-width="3.2" d="M28 47H100L111 58V101L100 112H28L17 101V58Z M64 63a10 10 0 0 0-5 19l-3 15h16l-3-15a10 10 0 0 0-5-19Z"/>
<g stroke="#c7b991" fill="none" stroke-width="3.8"><path d="M44 57H33l-6 6v12m57-18h11l6 6v12M44 102H33l-6-6V84m57 18h11l6-6V84"/></g>`),
draw('SealPassed',256,`<g transform="rotate(-8,64,64)"><path fill="#a32a1b" stroke="#fff1c4" stroke-width="4.5" d="M25 7H103L121 25V103L103 121H25L7 103V25Z"/><path fill="none" stroke="#ffdf8e" stroke-width="3" d="M29 16H99L112 29V99L99 112H29L16 99V29Z"/>
${four('<path d="M46 23H32l-9 9v14m8-8v-5h7" fill="none" stroke="#ffdf8e" stroke-width="3"/>')}
<path d="M28 64l10-8 19 16L88 37l11 8L58 94Z" fill="#fff7dd"/></g>`)
]).then(()=>console.log('Three sprites written')).catch(e=>{console.error(e);process.exitCode=1})
