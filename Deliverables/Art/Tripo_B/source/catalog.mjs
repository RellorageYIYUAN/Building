// Run with Node from any directory. The output also works from file:// without a web server.
import { readFileSync, writeFileSync } from 'node:fs';

const root = new URL('../', import.meta.url);
const data = JSON.parse(readFileSync(new URL('assets.json', root), 'utf8').replace(/^\uFEFF/, ''));
const markup = String.raw`<!doctype html>
<html lang="zh-CN">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>紫禁营造师 · 建模图录</title>
<style>
:root{--paper:#f7f5ef;--ink:#212a28;--muted:#626960;--line:#dcd9ce;--red:#a13a27;--jade:#20574f;--serif:"Songti SC","Noto Serif CJK SC","STSong","SimSun",serif;--head:76px;--side:238px;--gap:clamp(20px,2.1vw,40px)}
*{box-sizing:border-box}
body{margin:0;color:var(--ink);background:var(--paper);font:14px/1.65 -apple-system,BlinkMacSystemFont,"Segoe UI","PingFang SC","Microsoft YaHei",sans-serif}
button,a{font:inherit;color:inherit;-webkit-tap-highlight-color:transparent}
button{cursor:pointer;border:none;background:none;padding:0}
a{text-decoration:none}
button:hover,a:hover{color:var(--red)}
a:focus-visible,button:focus-visible{outline:2px solid var(--jade);outline-offset:3px}
svg{flex:none;display:inline-block;vertical-align:middle;width:17px;height:17px;stroke:currentColor;stroke-width:1.65;stroke-linejoin:round;stroke-linecap:round;fill:none}
[hidden]{display:none!important}
.wrap{max-width:1780px;padding:0 clamp(18px,3vw,60px);margin:auto}
header{border-bottom:1px solid var(--line)}
header .wrap,.brand,.resources,.title,.actions,.row,.text-link,.copy,.tabset,.toggle{display:flex;align-items:center}
header .wrap,.title,.row,.toggle{justify-content:space-between}
header .wrap{min-height:var(--head);gap:12px}
.brand{gap:15px;white-space:nowrap}
.brand svg{width:38px;height:38px;stroke:#fff9e8;background:var(--red);border-radius:3px;stroke-width:1.4}
.brand strong{font:700 23px var(--serif);letter-spacing:.1em}
.brand span{border-left:1px solid #cac6b9;padding-left:17px;font-size:14px;letter-spacing:.09em;color:var(--muted)}
.resources{gap:26px;font-size:13px}
.resources a,.text-link,.copy{display:inline-flex;align-items:center;gap:7px}
main.wrap{display:grid;grid-template-columns:var(--side) minmax(0,1fr) clamp(320px,24vw,400px);gap:var(--gap);align-items:start}
aside{position:sticky;top:0;padding:22px 15px 28px 0;border-right:1px solid var(--line);max-height:calc(100vh - var(--head));overflow:auto;scrollbar-width:thin;scrollbar-color:#c9c6bb transparent}
.toggle{display:none}
.group{display:flex;align-items:baseline;gap:9px;margin:19px 0 9px 6px;color:var(--muted);font-size:12px;letter-spacing:.14em;font-weight:500}
.entry{display:flex;gap:10px;align-items:center;width:100%;padding:5px 7px;font-size:14px;border-radius:3px;line-height:1.3}
.entry+.entry{margin-top:2px}
.entry img{width:clamp(34px,4.65vh,52px);aspect-ratio:1;object-fit:contain;background:white;border-radius:2px}
.entry i{font:12px "Consolas",monospace;color:#77796f}
.entry:hover{background:#eeeae0}
.entry[aria-current]{color:var(--red);background:#eee3d8;box-shadow:inset 3px 0 var(--red);font-weight:600}
.entry[aria-current] i{color:inherit}
.entry.palace{font-weight:600;border:1px solid var(--line)}
.viewer,.detail{padding:clamp(19px,3vh,38px) 0 32px;min-width:0}
.title{gap:12px;flex-wrap:wrap;margin:0 0 17px}
.title>div:first-child{flex:1;min-width:min(100%,220px)}
.eyebrow{font:12px/1.5 Georgia,serif;color:var(--red);text-transform:uppercase;letter-spacing:.11em;overflow-wrap:anywhere}
h1{margin:5px 0 0;font:700 clamp(26px,2.25vw,40px)/1.28 var(--serif);letter-spacing:.035em}
.actions{gap:17px;font-size:13px}
.actions .save{border:1px solid #bebdb3;padding:7px 12px;border-radius:3px}
.actions .save:hover{border-color:var(--red)}
.stage{position:relative;display:flex;justify-content:center;align-items:center;background:white;border:1px solid #e8e5dd}
.stage a{display:block;width:100%;cursor:zoom-in}
#image{display:block;width:100%;height:clamp(328px,calc(100vh - 375px),780px);object-fit:contain}
.angles{display:grid;grid-template-columns:repeat(7,minmax(0,1fr));gap:clamp(5px,.72vw,13px);margin-top:15px}
.angles button{color:var(--muted);font-size:13px}
.angles img{display:block;width:100%;height:clamp(50px,7.7vh,90px);object-fit:contain;background:white;border:1px solid #e3e1d9;border-radius:3px;margin-bottom:5px}
.angles button:hover img{border-color:#ba8b7a}
.angles button[aria-pressed="true"]{color:var(--red);font-weight:600}
.angles button[aria-pressed="true"] img{border:2px solid var(--red)}
.legend{font-size:13px;color:var(--muted);margin:16px 0 0;line-height:1.65}
.detail>section{padding:20px 0;border-bottom:1px solid var(--line)}
.detail>section:first-child{padding-top:0}
.detail>section:last-child{border:0}
h2,h3,p{margin:0}
h2{font:700 19px/1.4 var(--serif);letter-spacing:.035em}
.minor{font-size:12px;color:var(--muted)}
.sizes{display:grid;grid-template-columns:repeat(3,1fr);margin-top:13px}
.sizes div+div{border-left:1px solid var(--line);padding-left:18px}
.sizes b{display:block;font:25px/1.25 Georgia,serif}
.sizes span{font-size:12px;color:var(--muted)}
.note{display:grid;grid-template-columns:max-content 1fr;gap:9px;margin-top:13px;font-size:13px}
.note strong{color:var(--jade)}
.note span{white-space:pre-line}
.link{color:var(--jade);font-size:13px;text-decoration:underline;text-underline-offset:3px}
.explain{margin:10px 0 12px;font-size:13px}
.path{font-size:13px;color:var(--red)}
.tabset{font-size:13px;border:1px solid #d3d0c5;border-radius:3px;overflow:hidden}
.tabset button{padding:3px 10px}
.tabset button[aria-pressed="true"]{background:#314b45;color:white}
#prompt{padding:13px 15px;background:#fff;border:1px solid #e3e1d9;border-radius:3px;line-height:1.76;white-space:pre-line;overflow-wrap:anywhere;margin:13px 0;user-select:text}
.copy{justify-content:center;background:var(--red);color:white;width:100%;padding:10px;font-size:14px;border-radius:3px;letter-spacing:.035em}
.copy:hover{background:#822f21;color:white}
.file{font-size:13px;color:var(--muted)}
.pieces{margin:10px 0}
.pieces a{display:block;border-top:1px solid var(--line);padding:10px 0}
.pieces span{font:14px Georgia,serif;color:var(--red);margin-right:12px}
#toast{position:fixed;bottom:28px;left:50%;transform:translateX(-50%);z-index:5;background:#203b33;color:white;padding:10px 21px;border-radius:4px;box-shadow:0 5px 18px #142f2626;width:max-content;max-width:90%}
dialog{max-width:min(92vw,540px);width:100%;border:0;background:var(--paper);color:var(--ink);padding:24px}
dialog::backdrop{background:#152b2660}
textarea{display:block;width:100%;font:inherit;min-height:145px;margin:16px 0;padding:12px}
@media(min-width:1101px) and (max-height:810px){
 :root{--head:62px}
 aside{padding-top:12px}
 .entry{padding-block:3px}.group{margin-block:11px 6px}
 .viewer,.detail{padding-top:17px}
 #image{height:clamp(288px,calc(100vh - 315px),530px)}
 .detail>section{padding-block:14px}.detail>section:first-child{padding-top:0}
}
@media(max-width:1290px){
 :root{--side:200px;--gap:18px}
 .wrap{padding-inline:20px}
 aside{padding-right:10px}.entry{gap:7px;font-size:13px}
 .title{margin-bottom:13px}.actions{gap:11px}
}
@media(max-width:1100px){
 main.wrap{grid-template-columns:var(--side) minmax(0,1fr);column-gap:25px;row-gap:0}
 aside{grid-row:1/3;max-height:100vh}
 .detail{grid-column:2;display:grid;grid-template-columns:1fr 1fr;gap:0 26px;padding-top:15px;border-top:1px solid var(--line)}
 .detail>section{padding:12px 0;border:0}.detail>section:first-child{padding-top:12px}
 .detail #textSection{grid-area:1/2/3/3}
 .viewer{padding-bottom:20px}
 #image{height:clamp(310px,51vh,600px)}
 .resources{gap:15px}.resources svg{display:none}
}
@media(max-width:800px){
 :root{--head:60px}
 header .wrap{padding-block:12px;flex-wrap:wrap}.wrap{padding-inline:16px}
 .brand{gap:10px}.brand strong{font-size:20px}.brand span{padding-left:10px;font-size:12px}.brand svg{width:31px;height:31px}
 main.wrap{display:block}
 aside{position:static;padding:0;border:none;max-height:none;overflow:visible}
 .toggle{display:flex;width:100%;padding:11px 0;border-bottom:1px solid var(--line);font-size:13px;color:var(--jade)}
 .toggle[aria-expanded="true"] svg{transform:rotate(180deg)}
 .toggle[aria-expanded="false"]+nav{display:none}
 #nav{max-height:60vh;overflow:auto;border-bottom:1px solid var(--line);padding:10px 0}
 .viewer{padding-top:15px}#image{height:clamp(250px,82vw,470px)}
 .title{gap:8px}.title>div:first-child{min-width:150px}
 .eyebrow{font-size:10px;letter-spacing:.05em}
 .angles{margin-top:10px}.angles img{height:clamp(38px,11.5vw,74px)}
 .angles button{font-size:12px}.legend{font-size:12px;margin-top:10px}
 .actions{gap:9px;font-size:12px}.actions .save{padding:5px 8px}
 .actions svg{display:none}
}
@media(max-width:600px){
 .detail{display:block;padding-top:2px}.detail>section{border-bottom:1px solid var(--line);padding:17px 0}
 .resources{font-size:12px;gap:20px}header .wrap{gap:7px}
}
</style>
</head>
<body>
<svg aria-hidden="true" style="display:none"><defs>
<symbol id="open" viewBox="0 0 24 24"><path d="M14 4h6v6m0-6-10 10m0-9H5v14h14v-5"/></symbol>
<symbol id="down" viewBox="0 0 24 24"><path d="M12 3v12m-5-5 5 5 5-5M4 15v5h16v-5"/></symbol>
<symbol id="clip" viewBox="0 0 24 24"><rect x="8" y="8" width="12" height="13" rx="1.5"/><path d="M15 5V3H4v13h1"/></symbol>
<symbol id="grid" viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="16" rx="1"/><path d="M3 10h18M3 15h18M10 4v16"/></symbol>
<symbol id="book" viewBox="0 0 24 24"><path d="M5 18c0-1.5.8-2.3 2.5-2.3H19V3H7.5C6 3 5 4 5 5.5V18c0 1.4 1 2.5 2.5 2.5H19V19M9 7h6m-6 4h4"/></symbol>
</defs></svg>
<header><div class="wrap">
  <div class="brand">
    <svg viewBox="0 0 40 40" aria-hidden="true"><path d="M4 4h32v32H4ZM14 10h12m-10 0c-1 3-4 5-7 4h22c-3 1-6-1-7-4m-12 5v2h16v-2m-14 2c-2 2-4 3-7 2l2 2h22l2-2c-3 1-5 0-7-2M11 24h18m-16 0v6m14-6v6m-9-1v-3h4v3M9 31h22"/></svg>
    <strong>紫禁营造师</strong><span>分工 B · 建模图录</span>
  </div>
  <nav class="resources" aria-label="配套文件">
    <a href="placement.csv" download><svg><use href="#grid"/></svg>摆放坐标</a>
    <a href="sources.csv" download><svg><use href="#grid"/></svg>素材来源</a>
    <a href="README.md" target="_blank" rel="noopener"><svg><use href="#book"/></svg>使用说明</a>
  </nav>
</div></header>
<main class="wrap">
  <aside>
    <button id="toggle" class="toggle" aria-expanded="false" aria-controls="nav"><span>切换模型</span><svg viewBox="0 0 24 24"><path d="m6 9 6 6 6-6"/></svg></button>
    <nav id="nav" aria-label="模型目录"></nav>
  </aside>
  <article class="viewer">
    <div class="title">
      <div><div class="eyebrow" id="subtitle"></div><h1 id="name"></h1></div>
      <div class="actions">
        <a class="text-link" id="original" target="_blank" rel="noopener"><svg><use href="#open"/></svg>原图</a>
        <a class="text-link save" id="save" download><svg><use href="#down"/></svg>保存此图</a>
      </div>
    </div>
    <div class="stage"><a id="enlarge" target="_blank" rel="noopener" title="在新标签页查看原图"><img id="image" alt=""></a></div>
    <div class="angles" id="angles" role="group" aria-label="切换视角"></div>
    <p class="legend" id="legend"></p>
  </article>
  <div class="detail">
    <section id="spec">
      <div class="row"><h2>建议尺寸</h2><span class="minor">毫米 · mm</span></div>
      <div class="sizes"><div><b id="w"></b><span>宽 X</span></div><div><b id="h"></b><span>高 Y</span></div><div><b id="d"></b><span>深 Z</span></div></div>
      <p class="note"><strong>摆放</strong><span id="usage"></span></p>
      <p class="note"><strong>核对</strong><span id="check"></span></p>
    </section>
    <section id="upload">
      <div class="row"><h2>Tripo 传图</h2><a href="https://www.tripo3d.ai/product-doc/studio/model-generation/multi-view-to-3d" target="_blank" rel="noopener noreferrer" class="link">官方说明 ↗</a></div>
      <p id="suggest" class="explain"></p>
      <button class="text-link path" id="path"><svg><use href="#clip"/></svg><span></span></button>
    </section>
    <section id="textSection">
      <div class="row">
        <h2>文生 3D 提示词</h2>
        <div class="tabset" role="group" aria-label="提示词语言"><button id="cn">中文</button><button id="en">EN</button></div>
      </div>
      <p id="prompt"></p>
      <button class="copy" id="copy"><svg><use href="#clip"/></svg>复制提示词</button>
      <div class="row" style="margin-top:9px"><span class="minor">多视图模式不支持文本输入</span><a id="txt" download class="file text-link"><svg><use href="#down"/></svg>TXT</a></div>
    </section>
    <section id="assembly" hidden>
      <h2>六步拼装 · 共九件</h2>
      <p class="explain">用同一根朱柱复制出四个实例，其他各一件。按下列顺序查看分件。</p>
      <nav class="pieces" id="steps" aria-label="拼装顺序"></nav>
      <p class="explain">四根柱子可以互换。重檐顶安装后应保留脊座，最后放上整条正脊与两端正吻。</p>
      <a class="link" href="placement.csv" download>下载摆放坐标表</a>
      <p class="explain">核对九件起始位置</p>
      <a class="link" href="reference/Rack_Left.png" target="_blank" rel="noopener">左架摆放</a>　<a class="link" href="reference/Rack_Right.png" target="_blank" rel="noopener">右架摆放</a>
      <p class="explain"><a class="link" href="Overview.png" target="_blank" rel="noopener">全部模型总览</a>　<a class="link" href="reference/Concept.png" target="_blank" rel="noopener">小院配色参考</a></p>
    </section>
  </div>
</main>
<div id="toast" hidden role="status"></div>
<dialog id="manual"><form method="dialog">
  <h2>请手动复制选中的内容</h2>
  <textarea readonly aria-label="待复制内容"></textarea>
  <button class="copy">关闭</button>
</form></dialog>
`;

function catalog(items) {
  const get = id => document.getElementById(id);
  const text = (id, value) => { get(id).textContent = value; };
  const palace = { id:'Palace', name:'整殿参照', en:'Palace · Assembly' };
  const views = [
    ['Single','斜视','Single.png'], ['Front','正视','Multi/Front.png'],
    ['Left','左视','Multi/Left.png'], ['Back','背视','Multi/Back.png'],
    ['Right','右视','Multi/Right.png'], ['Top','俯视','Top.png'], ['Sheet','三视图','Sheet.png']
  ];
  const all = [palace, ...items];
  const num = item => item.id.split('_')[0];
  const base = item => 'models/' + item.id + '/';
  const modelViews = item => item === palace
    ? [['Single','斜视','reference/Palace.png'],['Sheet','三视图','reference/Palace_Sheet.png']]
    : views.map(([key,name,file]) => [key,name,base(item) + file]);
  let current, language = 'en', timer;
  const nav = get('nav');
  for (const item of all) {
    if (item === items[0] || item === items[6]) {
      const group = document.createElement('h2');
      group.className = 'group';
      group.textContent = item === items[0] ? '殿宇拼装 · 6 种' : '小院陈设 · 7 种';
      nav.append(group);
    }
    const a = document.createElement('a');
    a.className = 'entry';
    a.href = '#' + item.id;
    a.dataset.id = item.id;
    const img = new Image();
    img.src = modelViews(item)[0][2];
    img.alt = '';
    a.append(img);
    if (item !== palace) {
      const i = document.createElement('i');
      i.textContent = num(item);
      a.append(i);
    } else a.classList.add('palace');
    a.append(document.createTextNode(item.name));
    nav.append(a);
  }
  for (const [i, item] of items.slice(0,6).entries()) {
    const a = document.createElement('a');
    a.href = '#' + item.id;
    const n = document.createElement('span');
    n.textContent = num(item);
    a.append(n, item.name + (i === 1 ? ' × 4' : ''));
    get('steps').append(a);
  }

  function changeLanguage(lang) {
    language = lang;
    const cn = lang === 'cn';
    get('cn').setAttribute('aria-pressed', String(cn));
    get('en').setAttribute('aria-pressed', String(!cn));
    get('prompt').lang = cn ? 'zh-CN' : 'en';
    text('prompt', cn ? current.cn : current.prompt);
    get('txt').href = base(current) + lang.toUpperCase() + '.txt';
    get('txt').download = current.id + '_' + lang.toUpperCase() + '.txt';
  }
  function render() {
    const [id,key] = location.hash.slice(1).split('/');
    const item = all.find(x => x.id === id) || items[4];
    const ref = item === palace;
    const angles = modelViews(item);
    const [selected, caption, src] = angles.find(v => v[0] === key) || angles[0];
    if (current !== item) {
      current = item;
      document.title = item.name + ' · 紫禁营造师';
      text('subtitle', (ref ? '' : num(item) + '  /  ') + item.en);
      text('name', item.name);
      get('toggle').querySelector('span').textContent = '切换模型　·　' + item.name;
      nav.querySelectorAll('a').forEach(a => {
        if (a.dataset.id === item.id) a.setAttribute('aria-current','page');
        else a.removeAttribute('aria-current');
      });
      get('angles').replaceChildren();
      for (const [title, label, file] of angles) {
        const button = document.createElement('button');
        const img = new Image();
        img.src = file;
        img.alt = '';
        button.dataset.view = title;
        button.title = file;
        button.append(img,label);
        button.onclick = () => { location.hash = item.id + '/' + title; };
        get('angles').append(button);
      }
      for (const section of ['spec','upload','textSection']) get(section).hidden = ref;
      get('assembly').hidden = !ref;
      if (!ref) {
        ['w','h','d'].forEach((name,i) => text(name,item.size[i]));
        text('usage',item.usage);
        text('check',item.check);
        const single = item.mode === 'single';
        text('suggest', single ? '建议先用单图模式上传 Single.png，斜视能同时展现顶部和侧面。' :
          '建议使用 Multi-view。将 Multi 目录内的 Front、Left、Back、Right 分别放到正、左、背、右槽。');
        get('path').querySelector('span').textContent = single ? '复制单图路径' : '复制多视图目录路径';
        changeLanguage(language);
      }
    }
    get('angles').querySelectorAll('button').forEach(b => b.setAttribute('aria-pressed',String(b.dataset.view === selected)));
    get('image').src = src;
    get('image').alt = item.name + ' · ' + caption;
    for (const id of ['original','enlarge','save']) get(id).href = src;
    get('save').download = item.id + '_' + selected + '.png';
    text('legend', ref ? '整殿供核对装配比例。请分别生成六种构件，保留九个独立拼装件。' :
      '斜视供单图生成。多视图只传同一件的正、左、背、右图。俯视与三视图仅供校核。');
  }
  function report(message) {
    clearTimeout(timer);
    text('toast',message);
    get('toast').hidden = false;
    timer = setTimeout(() => { get('toast').hidden = true; },2400);
  }
  async function copy(value, message) {
    try {
      await navigator.clipboard.writeText(value);
    } catch {
      const temp = document.createElement('textarea');
      temp.value = value;
      temp.style.cssText = 'position:fixed;left:-9999px;top:0';
      document.body.append(temp);
      temp.select();
      let copied = false;
      try { copied = document.execCommand('copy'); } catch { /* Manual selection below. */ }
      temp.remove();
      if (!copied) {
        const box = get('manual'), area = box.querySelector('textarea');
        area.value = value;
        box.showModal();
        area.select();
        return;
      }
    }
    report(message);
  }
  get('copy').onclick = () => copy(get('prompt').textContent, '已复制' + (language === 'cn' ? '中文' : '英文') + '提示词');
  get('path').onclick = () => {
    const url = new URL(base(current) + (current.mode === 'single' ? 'Single.png' : 'Multi/'), location.href);
    let path = url.href;
    if (url.protocol === 'file:') {
      path = decodeURIComponent(url.pathname);
      if (url.host) path = '//' + url.host + path;
      if (/^\/[a-z]:\//i.test(path) || url.host) path = path.replace(/^\/(?=[a-z]:)/i,'').replaceAll('/','\\');
    }
    copy(path, '路径已复制，可粘贴到文件选择框');
  };
  const toggle = get('toggle');
  toggle.onclick = () => toggle.setAttribute('aria-expanded', String(toggle.getAttribute('aria-expanded') !== 'true'));
  nav.onclick = e => { if (e.target.closest('a')) toggle.setAttribute('aria-expanded','false'); };
  get('cn').onclick = () => changeLanguage('cn');
  get('en').onclick = () => changeLanguage('en');
  addEventListener('hashchange', () => {
    const previous = current;
    render();
    if (previous !== current) window.scrollTo(0,0);
  });
  render();
}

const content = JSON.stringify(data).replaceAll('<', '\\u003c');
writeFileSync(new URL('index.html', root), markup + '<script>\n(' + catalog.toString() + ')(' + content + ');\n</script>\n</body></html>\n');
