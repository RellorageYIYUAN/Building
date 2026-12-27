'use strict';
// Rebuild from the repository root using Node + sharp. The palace painting is an independent layer.
const fs=require('node:fs'),path=require('node:path'),sharp=require('sharp');
const source=__dirname, root=path.resolve(source,'../../../..');
const app=process.env.UI_PROJECT ? path.resolve(process.env.UI_PROJECT):root;
const assets=path.join(app,'Assets/Workshop/Art/UI');
const vector=path.join(source,'vector');
for(const d of [assets,vector])fs.mkdirSync(d,{recursive:true});
const list=[],jobs=[];
function add(name,kind,w,h,border,label,defs,content,usage) {
  const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">
<title>${label}</title>
<defs>${defs}</defs>
${content}
</svg>`;
  fs.writeFileSync(path.join(vector,name+'.svg'),svg);
  jobs.push(sharp(Buffer.from(svg)).png({compressionLevel:9}).toFile(path.join(assets,name+'.png')));
  list.push({name,kind,width:w,height:h,border,label,usage});
}
const ls=(qty,render)=>Array.from({length:qty},(_,i)=>render(i)).join('\n');
const group=(a,body)=>`<g ${a}>${body}</g>`;
const move=(x,y,body,sx=1,sy=sx)=>group(`transform="translate(${x} ${y}) scale(${sx} ${sy})"`,body);
const p=(d,fill='none',stroke='none',b=1,more='')=>`<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${b}" ${more}/>`;
const circle=(x,y,r,fill,stroke='none',b=1)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" stroke-width="${b}"/>`;
const diamond=(x,y,r,f,s='none',b=1)=>p(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,f,s,b);
const cut=(x,y,w,h,a)=>`M${x+a} ${y}h${w-2*a}l${a} ${a}v${h-2*a}l-${a} ${a}h-${w-2*a}l-${a} -${a}v-${h-2*a}Z`;
function gradient(id,stops,horizontal=false){
  return `<linearGradient id="${id}" x1="0" y1="0" x2="${horizontal?1:0}" y2="${horizontal?0:1}">${stops.map((c,i)=>`<stop offset="${i/(stops.length-1)}" stop-color="${c}"/>`).join('')}</linearGradient>`;
}
const gold=gradient('gold',['#996433','#e8b858','#fff1a6','#d69636','#ffe8a0','#ae7732'],true);
const brass=gradient('brass',['#ffeca8','#d29445','#ffe8a3','#c58032']);
const corners=(w,h,s)=>move(0,0,s)+move(w,0,s,-1,1)+move(0,h,s,1,-1)+move(w,h,s,-1,-1);
const sides=(w,s)=>s+move(w,0,s,-1,1);
const still=[0,0,0,0];
const cloud=`M0 28 C32 29 34 16 54 19 C60 3 75 6 79 12 C91 -4 114 2 116 17 C132 17 138 29 152 29 C139 32 137 36 123 34 C117 42 102 45 92 38 C64 28 60 42 41 38 C11 33 16 27 0 28Z M81 16 C88 6 103 9 102 20 C101 30 88 29 89 22 C90 17 94 19 95 21 M104 34 C112 35 121 29 116 24 C112 19 105 24 110 28 M21 28 C42 30 55 19 63 24 C72 29 60 34 56 29`;
function cloudBand(accent){
  return `<g stroke-linejoin="round" stroke-linecap="round" opacity=".36">`+
   move(32,102,p(cloud,'#fae5bc',accent,1.8),1.12,1.12)+
   move(114,75,p(cloud,'#ffefd3',accent,1.9),.7,.7)+
   move(65,169,p('M0 0h37m11 0h16m49 -12h47m-39 -64h55m-42 0h12m72 27h22','none',accent,1.5))+`</g>`;
}
function panel(name,label,edge,accent,pale,paper,mode){
  const w=1100,h=800;
  const frame=(i,r,c,s,b)=>p(cut(i,i,w-2*i,h-2*i,r),c,s,b);
  const grain=`<pattern id="silk" width="32" height="32" patternUnits="userSpaceOnUse"><path d="M0 16L16 0 32 16 16 32Z M9 16L16 9 23 16 16 23Z" fill="none" stroke="${accent}" opacity=".058" stroke-width=".85"/></pattern>`;
  const paperTone=`<radialGradient id="paper" r=".71"><stop offset="0" stop-color="${pale}"/><stop offset=".64" stop-color="${pale}"/><stop offset=".91" stop-color="${paper}"/><stop offset="1" stop-color="#e2bf86"/></radialGradient>`;
  const edgeTrim=p('M20 122V40L40 20H160L152 28H92L85 35H48L35 48V85L28 92V114Z',edge,'#f4ce79',1.6)+
      p('M33 145V95H46V73H62V58H75V45H96V33H161 M58 77V96H77V78H92V62H113V48H152L160 40 M96 33H120V56H138V44H131 M44 96V120H57V106H51','none',accent,2.7)+
      p('M73 31H47L31 47V72L42 61V47H58Z','#ffdc82')+
      diamond(45,45,21,edge,'#e4b863',2)+diamond(45,45,12,'#e7b767')+diamond(45,45,6,edge)+
      diamond(164,33,5,accent)+diamond(33,147,5,accent);
  // All ornamental paths are confined to the corner quadrants. The central slice stays plain.
  const top=cloudBand(accent);
  const fan=move(110,699,group('opacity=".5"',p(cloud,'#fff3d0',accent,1.7)),.94,.94);
  const back=frame(3,28,'#54301f','#c28c43',3)+frame(6,26,edge,'#ffe39c',3)+frame(16,21,'url(#brass)','#462922',2)+frame(21,19,'url(#paper)',edge,3)+frame(24,18,'url(#silk)','none',0);
  const guide=frame(32,14,'none',accent,2)+frame(37,12,'none','#c6a168',1.1);
  const decor=(mode===1?'':sides(w,top+fan))+corners(w,h,edgeTrim);
  add(name,'panel',w,h,[320,167,320,186],label,gold+brass+grain+paperTone,back+guide+decor,'1100 × 800 · Image.Sliced');
}
panel('PanelOpening','开场 · 云阙','#1d575a','#b17c36','#fff6df','#f9e6c2',0);
panel('PanelOrder','工单 · 青绘','#12504d','#58827a','#fffae9','#f3e9ce',1);
panel('PanelComplete','完成 · 朱金','#912f21','#bb7938','#fff4d8','#fae0b5',2);
const states=['Normal','Highlighted','Pressed'],cn=['普通','悬停','按下'];
function button(jade,i){
  const w=580,h=148,focus=i===1,down=i===2;
  const colors=jade?
    [['#21706a','#115453','#0d4344'],['#25847b','#196c68','#125855'],['#072e34','#0a4347','#155657']]:
    [['#bd4126','#a22e1d','#871f16'],['#d64d26','#bb341f','#a62e18'],['#641c18','#801d15','#9b291a']];
  const ink=jade?'#082f34':'#662015',lit=jade?'#97ffec':'#ffeb99',tone=focus?lit:'#ffdb8d';
  const outline=(m,n,f,s,a)=>p(cut(m,n,w-2*m,h-2*n,Math.max(6,31-m*.67)),f,s,a);
  const base=outline(5,6,ink,focus?lit:'#694027',focus?8:3);
  const d=down?5:0;
  const face=outline(9+d,10+d,'url(#paint)','url(#brass)',focus?7:4)+
             outline(17+d,18+d,'none',tone,focus?3:1.7);
  const ornament=move(d+1,0,p('M61 21 H46 L21 46 V58 M21 90 V102 L46 127 H61 M29 54 V48L49 28H62 M29 94V100L49 120H62','none',tone,2.7)+
    diamond(40,74,17,ink,tone,2)+diamond(40,74,9,focus?'#fff5c8':'url(#brass)')+
    p(`M57 58l16 16-16 16 8-16Z`,tone)+(focus?p('M70 58l16 16-16 16 8-16Z','#fff8d9'):''));
  const content=base+face+sides(w,move(5,0,ornament,.755,1));
  add(`Button${jade?'Jade':'Red'}_${states[i]}`,'button',w,h,[96,51,96,51],
    (jade?'青绿':'朱漆')+' · '+cn[i],brass+gradient('paint',colors[i]),content,'580 × 148 / 286 × 148 · Image.Sliced');
}
for(let i=0;i<3;i++){button(false,i);button(true,i)}
function hint(info){
  const w=1000,h=info?248:120,tone=info?'#245b57':'#b7732f';
  const rule=(n,r,f,s,a)=>p(cut(n,n,w-2*n,h-2*n,r),f,s,a);
  const corner=p('M11 35V26L26 11H65L57 18H30L18 30V36Z',tone)+diamond(30,30,5,'#c78b35');
  const arrow=move(24,h/2,diamond(0,0,12,'#fae5b1',tone,2)+diamond(0,0,6,tone));
  const content=rule(3,20,'url(#wash)',tone,3)+rule(10,16,'none',tone,1.4)+corners(w,h,corner)+sides(w,arrow);
  add(info?'KnowledgeCard':'HintBox','hint',w,h,[76,47,76,47],info?'知识卡 · 玉版':'提示框 · 杏笺',
    gradient('wash',info?['#edf4df','#f7f7e4','#d6e7da']:['#ffe8b8','#fff0ce','#fae1ac']),content,info?'1000 × 248 · Image.Sliced':'1000 × 120 · Image.Sliced');
}
hint(false);hint(true);
// Small overlays for variable-length labels and progress. No dynamic content is baked into the sprite.
const scroll=p('M5 38C35 38 50 35 70 28C86 22 88 35 101 34C113 33 118 10 135 12C144 0 171 0 176 23C195 20 192 38 209 38H307L279 41H227C193 41 191 61 169 53C152 74 122 54 118 49C101 41 70 42 5 38Z M132 33C124 37 120 26 135 26C150 27 136 47 155 48C170 49 180 26 164 18C148 10 140 31 153 34C162 37 161 25 155 26 M173 38C178 29 194 34 185 41 M57 38H116','none','#b88136',2.2);
add('Auspice','ornament',320,64,still,'如意云肩','',scroll+diamond(308,38,8,'#a73320'),'320 × 64 · Simple');
for(let i=0;i<2;i++){
 const motif=diamond(24,24,22,i?'#99612b':'#8a744c')+diamond(24,24,18,i?'#b2321d':'#f8eac5','#ffedb8',2)+
 (i?p('M14 24l7 7 13-15','none','#fff5cd',4.4):diamond(24,24,7,'#ccb682'));
 add(i?'StepFilled':'StepEmpty','ornament',48,48,still,i?'进度 · 已装':'进度 · 待装','',motif,'32 × 32 · Image.Simple');
}
function mark(i){
  const light=['#f5cf82','#adfff0','#ffd575'][i],ink=['#0c4547','#075153','#16353a'][i];
  const color=['#236961','#07897d','#87411d'][i];
  const ring=(r,f,s='none',t=0)=>circle(256,256,r,f,s,t);
  const radiate=(n,el)=>ls(n,k=>group(`transform="rotate(${360*k/n} 256 256)"`,el));
  const trim=ring(247,ink,i===1?'#63ffe3':light,i===1?11:5)+ring(231,color,light,4)+ring(182,ink,light,5)+ring(166,'none',color,4);
  const band=radiate(8,diamond(256,49,17,light,ink,2.5)+diamond(256,49,8,ink)+
    p('M277 39 Q340 45 394 88 L381 104 Q335 69 276 61 L278 50 Q307 53 328 61','none',light,5,'stroke-linejoin="round"')+
    p('M357 63L378 78L371 85','none',light,4));
  // Paired boot soles with a small heel gap, arch and a forward-facing double chevron.
  const shoe=p('M201 172C176 168 158 186 157 212C154 239 169 265 175 290L219 286C215 263 237 236 233 205C230 186 218 175 201 172ZM176 302L220 298 L224 316C227 345 180 349 178 324Z','#fff6d4');
  const pair=group('transform="rotate(-9 199 252)"',shoe)+move(512,34,group('transform="rotate(-9 199 252)"',shoe),-1,1);
  const focus=radiate(4,move(256,113,p('M-48 18L0 -9 48 18 0 6Z',light)+p('M-26 27L0 15 26 27 0 26Z',light)));
  const emblem=i===2?p('M173 262L235 319L342 191','none','#fff0bd',33,'stroke-linecap="round" stroke-linejoin="round"'):pair;
  const accents=i===1?ring(155,'none','#69ffdc',8):'';
  add('Floor_'+states[i],'floor',512,512,still,'停靠标记 · '+['普通','选中','确认'][i],'',trim+band+focus+accents+emblem,'0.40 m · Floor');
}
for(let i=0;i<3;i++)mark(i);
async function finish(){
  await Promise.all(jobs);
  const original=path.join(source,'PalaceCloud.png');
  const {width,height}=await sharp(original).metadata();
  fs.copyFileSync(original,path.join(assets,'PalaceCloud.png'));
  list.push({name:'PalaceCloud',kind:'ornament',width,height,border:still,label:'重檐云阙 · 题花',usage:'690 × 230 · Image.Simple'});
  fs.writeFileSync(path.join(source,'../sprites.json'),JSON.stringify(list,null,2)+'\n');
  console.log(`Exported ${list.length} PNG sprites into ${assets}`);
}
finish().catch(err=>{console.error(err);process.exitCode=1});
