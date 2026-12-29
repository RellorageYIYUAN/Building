"""Lay out the 900 x 1600 mm plate, with exactly the same geometry in SVG and PDF.
Run after render.cjs. No Unity import, no network calls and no project settings.
"""
from __future__ import annotations
import argparse, base64, hashlib, html, json, math, os, shutil, subprocess
from pathlib import Path
from xml.etree import ElementTree as ET
from fontTools import subset
from fontTools.ttLib import TTFont as OpenFont
from fontTools.varLib.instancer import instantiateVariableFont
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen.canvas import Canvas
from reportlab.lib.colors import HexColor
from reportlab.lib.units import mm
from reportlab.lib.utils import ImageReader

HERE = Path(__file__).resolve().parent
OUT = HERE.parent
ROOT = HERE.parents[3]
TMP = ROOT / '.local/board'
ART = OUT.parent
W, H = 900, 1600
SEA, DARK, INK, RED = '#103e40', '#0d3435', '#163c3b', '#a73524'
GOLD, PALE, PAPER, WHITE = '#b18443', '#e3bd7d', '#faf3df', '#fff9e9'
TYPE = {'title':('Noto Serif SC',900), 'display':('Noto Serif SC',750),
        'sans':('Noto Sans SC',500), 'bold':('Noto Sans SC',680)}
LAYERS = ['Ridge','Roof','Bracket','Frame','Pillar','Base']
def num(x): return f'{x:.4f}'.rstrip('0').rstrip('.')
def encode(p): return base64.b64encode(p.read_bytes()).decode('ascii')
def esc(v): return html.escape(str(v),quote=True)

def prepare_fonts(fontdir, texts):
    """Subset before instancing: keep text live, embed only the used glyphs in PDF."""
    resources={}
    for role,(family,weight) in TYPE.items():
        original=fontdir/(family.replace(' ','')+'-VF.ttf')
        chars=''.join(sorted(set(texts[role]+' 0123456789')))
        key=hashlib.sha256(original.read_bytes()+(chars+str(weight)+'-v2').encode()).hexdigest()[:12]
        small=TMP/f'{role}-{key}.ttf'
        if not small.exists():
            f=OpenFont(original,recalcTimestamp=False)
            absent=set(chars)-set(map(chr,f.getBestCmap()))
            if absent: raise ValueError(f'{family} 缺字 {absent}')
            options=subset.Options()
            options.name_IDs += [13,14]
            sub=subset.Subsetter(options=options)
            sub.populate(text=chars)
            sub.subset(f)
            instantiateVariableFont(f,{'wght':weight},inplace=True)
            # Use distinct PS names so ReportLab doesn't alias weights after subsetting.
            for idx,val in ((1,role),(2,'Regular'),(4,role),(6,'Board-'+role)):
                f['name'].setName(val,idx,3,1,0x409)
            f.save(small)
        pdfmetrics.registerFont(TTFont(role,str(small)))
        resources[role]=small
    return resources

class Plate:
    def __init__(self):
        self.ops=[]
        self.texts={k:'' for k in TYPE}
    def group(self,k): self.ops.append(('group',k))
    def line(self,points,color=GOLD,w=1,dash=None):
        self.ops.append(('path',[('M',*points[0])]+[('L',*p) for p in points[1:]],None,color,w,dash))
    def path(self,d,fill=None,stroke=None,w=1):self.ops.append(('path',d,fill,stroke,w,None))
    def poly(self,points,fill,stroke=None,w=1):
        self.path([('M',*points[0])]+[('L',*p) for p in points[1:]]+[('Z',)],fill,stroke,w)
    def rect(self,x,y,w,h,fill,stroke=None,width=1):
        self.poly([(x,y),(x+w,y),(x+w,y+h),(x,y+h)],fill,stroke,width)
    def ellipse(self,x,y,r,t,fill,stroke=None,width=1):
        self.ops.append(('ellipse',x,y,r,t,fill,stroke,width))
    def dot(self,x,y,r,fill,stroke=None,w=1):self.ellipse(x,y,r,r,fill,stroke,w)
    def diamond(self,x,y,r,color):
        self.poly([(x-r,y),(x,y-r),(x+r,y),(x,y+r)],color)
    def text(self,x,y,txt,size,f='sans',color=INK,align='middle',spacing=0,field='',maxwidth=0):
        self.texts[f]+=txt
        self.ops.append(('text',x,y,txt,size,f,color,align,spacing,field,maxwidth))
    def image(self,path,x,y,w,h):
        self.ops.append(('image',path,x,y,w,h))
    def draw(self,stem,fonts):
        resources=prepare_fonts(fonts,self.texts)
        svg=['<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="900mm" height="1600mm" viewBox="0 0 900 1600">',
             '<title>紫禁营造师 · 沉浸式古建筑营造工坊</title>',
             '<desc>项目三维模型分解图。从台基向上，立四柱、连额枋、架斗栱、盖重檐顶，最后安放正脊。下方为小院及成品画面。</desc>']
        svg.append('<defs><style>')
        for key,file in resources.items():
            svg.append(f'@font-face{{font-family:Board-{key};font-weight:{TYPE[key][1]};src:url(data:font/ttf;base64,{encode(file)}) format("truetype")}}')
        svg.append('</style></defs>')
        c=Canvas(str(stem.with_suffix('.pdf')),pagesize=(W*mm,H*mm),pageCompression=1,invariant=1)
        c.setTitle('紫禁营造师 · 沉浸式古建筑营造工坊')
        c.setAuthor('紫禁营造师项目组')
        c.setCreator('紫禁营造师 · 古建工坊')
        c.setSubject('六道工序与九件积木的分层示意')
        c.scale(mm,mm)
        c.setLineJoin(1);c.setLineCap(1)
        def paint(fill,stroke,width,dash=None):
            attrs=f' fill="{fill or "none"}" stroke="{stroke or "none"}" stroke-width="{num(width)}"'
            if fill:c.setFillColor(HexColor(fill))
            if stroke:c.setStrokeColor(HexColor(stroke))
            c.setLineWidth(width)
            c.setDash(dash or [])
            if dash:attrs+=' stroke-dasharray="'+' '.join(map(num,dash))+'"'
            return attrs
        groups=0
        for op,*a in self.ops:
            if op=='group':
                if groups:svg.append('</g>')
                groups+=1
                svg.append(f'<g id="{a[0]}" stroke-linejoin="round" stroke-linecap="round">')
            elif op=='path':
                d,fill,stroke,width,dash=a
                attrs=paint(fill,stroke,width,dash)
                p=c.beginPath()
                for cmd,*v in d:
                    for i in range(1,len(v),2):v[i]=H-v[i]
                    {'M':p.moveTo,'L':p.lineTo,'C':p.curveTo,'Z':p.close}[cmd](*v)
                c.drawPath(p,stroke=int(bool(stroke)),fill=int(bool(fill)),fillMode=1)
                coords=' '.join(cmd+' '.join(map(num,v)) for cmd,*v in d)
                svg.append(f'<path d="{coords}"{attrs}/>')
            elif op=='ellipse':
                x,y,rx,ry,fill,stroke,width=a
                attrs=paint(fill,stroke,width)
                c.ellipse(x-rx,H-y-ry,x+rx,H-y+ry,stroke=int(bool(stroke)),fill=int(bool(fill)))
                svg.append(f'<ellipse cx="{num(x)}" cy="{num(y)}" rx="{num(rx)}" ry="{num(ry)}"{attrs}/>')
            elif op=='text':
                x,y,t,size,f,color,align,space,field,maxwidth=a
                family,weight=TYPE[f]
                factor={'start':0,'end':1,'middle':.5}[align]
                length=pdfmetrics.stringWidth(t,f,size)+max(0,len(t)-1)*space
                if maxwidth and length>maxwidth:
                    size*=(maxwidth-(len(t)-1)*space)/(length-(len(t)-1)*space)
                    if size<11:raise ValueError('署名过长，请用短名或缩写')
                    length=maxwidth
                assert x-length*factor>=0 and x+length*(1-factor)<=W,t
                obj=c.beginText(x-length*factor,H-y)
                obj.setFont(f,size);obj.setFillColor(HexColor(color));obj.setCharSpace(space)
                obj.textOut(t);obj.setCharSpace(0);c.drawText(obj)
                attrs=f' id="{field}" data-width="{maxwidth}"' if field else ''
                prefix='' if field else f'Board-{f}, '
                svg.append(f'<text{attrs} x="{num(x+space*factor)}" y="{num(y)}" font-family="{prefix}{family}, {family.replace(" ","")}, Microsoft YaHei, sans-serif" font-weight="{weight}" font-size="{num(size)}" fill="{color}" letter-spacing="{num(space)}" text-anchor="{align}">{esc(t)}</text>')
            elif op=='image':
                p,x,y,w,h=a
                c.drawImage(ImageReader(str(p)),x,H-y-h,width=w,height=h,mask='auto')
                svg.append(f'<image id="img-{p.stem}" x="{num(x)}" y="{num(y)}" width="{num(w)}" height="{num(h)}" preserveAspectRatio="none" xlink:href="data:image/png;base64,{encode(p)}"/>')
        svg.extend(['</g>','</svg>'])
        c.showPage();c.save()
        s='\n'.join(svg)
        ET.fromstring(s)
        stem.with_suffix('.svg').write_text(s,encoding='utf-8')
        return s

def blend(a,b,t):
    return '#'+''.join('%02x'%round(int(a[k:k+2],16)*(1-t)+int(b[k:k+2],16)*t) for k in (1,3,5))

def meander(p,x,y,sx,sy,color):
    for route,w in [
        ([(0,73),(0,0),(73,0)],1.8),
        ([(0,53),(9,53),(9,30),(29,30),(29,10),(53,10),(53,0)],1.25),
        ([(0,23),(16,23),(16,16),(9,16),(9,9),(22,9),(22,23),(0,23)],1.3),
        ([(0,38),(16,38),(16,53),(9,53)],1.2),
        ([(38,0),(38,16),(53,16),(53,9)],1.2)]:
        p.line([(x+sx*i,y+sy*j) for i,j in route],color,w)
    p.diamond(x+sx*29,y+sy*30,3.2,color)

def cloud(p,x,y,sx,sy,col,weight=1):
    # Nested contours with curled ends and long tapered tails, mirrored at the edges.
    curves=[
    [('M',0,0),('C',38,0,40,-19,67,-12),('C',77,-34,102,-41,117,-27),
     ('C',134,-52,176,-47,181,-18),('C',201,-25,207,-1,231,0),('L',299,0),
     ('C',256,5,221,1,200,13),('C',182,24,176,14,167,16),
     ('C',144,36,132,22,121,18),('C',96,29,102,6,63,4),('Z',)],
    [('M',40,0),('C',65,-9,80,4,94,-14),('C',105,-25,115,-18,124,-15),
     ('C',131,-35,157,-40,167,-22),('C',174,-8,160,5,149,-3),
     ('C',142,-8,149,-17,154,-12)],
    [('M',209,3),('C',180,-7,179,15,155,15),('C',137,15,132,4,122,-1),
     ('C',105,-12,100,7,111,10),('C',118,12,118,6,115,5)],
    [('M',48,12),('C',73,10,79,13,89,20),('C',105,32,113,28,119,28)],
    [('M',83,31),('L',32,31)], [('M',94,40),('L',195,40)]]
    for curve in curves:
        p.path([(c,*[x+v*sx if i%2==0 else y+v*sy for i,v in enumerate(nums)]) for c,*nums in curve],None,col,weight)

def plate(team,names):
    p=Plate()
    p.group('paper')
    p.rect(0,0,W,H,PAPER)
    p.rect(0,1126,W,H-1126,DARK)
    p.rect(0,1126,W,5,'#a73420')
    p.rect(0,1131,W,1.7,PALE)
    p.rect(0,0,W,9,RED)
    p.rect(0,H-9,W,9,RED)
    # Rising sun and horizontal engraved bands.
    p.group('solar-disc')
    cy=429
    for r in (178,174):p.dot(450,cy,r,None,'#d5ab65',.9 if r==178 else .5)
    p.dot(450,cy,166,'#be4329')
    for i in range(48):
        yy=-83+i*5.25
        r=math.sqrt(166**2-yy*yy)
        p.line([(450-r,cy+yy),(450+r,cy+yy)],PAPER,.25+4.9*(i/47)**.83)
    p.group('clouds')
    for x,y,k in [(4,279,.82),(905,231,-.68),(29,556,.66),(888,703,-.64),(10,879,.49),(912,993,-.69)]:
        cloud(p,x,y,k,abs(k),'#ddbf83',.85)
    cloud(p,178,380,.72,.56,'#eed399',1)
    cloud(p,756,359,-.64,.61,'#efd595',1)
    p.group('frame')
    for x,sx in [(22,1),(878,-1)]:
        p.line([(x,31),(x,1126)],GOLD,1.2)
        p.line([(x,1134),(x,1569)],PALE,1.2)
        meander(p,x,30,sx,1,GOLD)
        meander(p,x,1570,sx,-1,PALE)
    p.line([(22,30),(878,30)],GOLD,1.2)
    p.line([(22,1570),(878,1570)],PALE,1.2)
    p.group('title')
    for s in [-1,1]:
        p.line([(450+s*156,67),(450+s*307,67)],GOLD,.85)
        p.diamond(450+s*155,67,4,RED);p.diamond(450+s*309,67,2.4,GOLD)
    p.text(450,73,'沉浸式古建筑营造工坊',18.5,'bold',RED,spacing=7.2)
    p.text(420,182,'紫禁营造师',106,'title',INK,spacing=12)
    p.rect(726,101,46,77,RED)
    p.rect(729,104,40,71,None,PAPER,1.1)
    for i,ch in enumerate('木作'):p.text(749,135+i*31,ch,27,'display',PAPER)
    p.text(450,228,'在 VR 小院里，用九件积木分六步搭起一座重檐殿宇。',17,'sans',INK,spacing=1.45)
    p.group('alignment-guides')
    data=json.loads((TMP/'layout.json').read_text())
    z=.88; az=data['az'];el=data['el']
    heights=dict(zip(LAYERS,[307,445,589,725,924,1050]))
    def project(x,y,f):
        return (450+z*(math.cos(az)*x-math.sin(az)*f),y+z*math.sin(el)*(math.sin(az)*x+math.cos(az)*f))
    for x in (-190,190):
        for f in (-114,114):
            p.line([project(x,heights['Roof'],f),project(x,heights['Base']-36,f)],'#ae884d',.9,[4.5,5])
    for x in (-130,130):
        p.line([project(x,heights['Ridge'],0),project(x,heights['Roof']-83,0)],'#f2ce84',1,[3,3])
    for i in range(42):
        t=i/42
        p.ellipse(454,1081,253-186*t,31-24*t,blend(PAPER,'#c6b08b',t))
    for k in reversed(LAYERS):
        p.group('component-'+k)
        d=data[k]
        p.image(TMP/(k+'.png'),450+z*d['x'],heights[k]+z*d['y'],d['w']*z,d['h']*z)
    def label(n,x,y,a,b,tx,ty,left):
        p.group('step-'+str(n))
        p.dot(x+14,y-9,14,RED)
        p.text(x+14,y-3,str(n).zfill(2),14,'bold',WHITE)
        p.text(x+37,y,a,25,'display',INK,'start',1)
        p.text(x,y+33,b,14.6,'sans',INK,'start',.35)
        x1=max(x+133,tx-abs(ty-y-10)) if left else min(x-6,tx+abs(ty-y-10))
        end=x if left else x+136
        line=[(end,y+10),(x1,y+10),(tx,ty)]
        p.line(line,PAPER,2.3)
        p.line(line,RED,1.12)
        p.dot(tx,ty,4.3,RED,PAPER,1.35)
    label(6,696,287,'安正脊','两端正吻相向',561,300,False)
    label(5,66,337,'盖屋顶','双层黄瓦向外出檐',246,401,True)
    label(4,696,592,'架斗栱','在檐下层层出挑',651,559,False)
    label(3,66,644,'连额枋','横向连接四根立柱',248,711,True)
    label(2,696,810,'立四柱','四角各立一根朱柱',638,879,False)
    label(1,66,941,'安台基','前阶朝向自己',250,1028,True)
    p.group('workshop')
    p.text(60,1194,'营造工单',28,'display',PALE,'start',2)
    p.line([(207,1164),(207,1202)],PALE,1.2)
    p.text(232,1192,'四柱已立，请寻找能够将四根立柱横向连接起来的构件。',20,'display',WHITE,'start',1.8)
    for i,(photo,title,explain) in enumerate([
        (ART/'Palace_B/Unity/Courtyard.png','小院取件','左架取台基与朱柱，右架取其余四件。'),
        (ROOT/'docs/Workshop-Finished.png','正脊落位','对准槽位松手，正脊就位后整殿亮起。')]):
        x=61+i*402; y=1230
        p.image(photo,x,y,376,211.5)
        p.rect(x-3,y-3,382,217.5,None,PALE,1.15)
        p.diamond(x+4,1478,4.6,PALE)
        p.text(x+18,1485,title,18.5,'display',PALE,'start',.65)
        p.text(x+104,1484,explain,14.1,'sans',WHITE,'start')
    p.group('credits')
    p.line([(62,1508),(838,1508)],'#947f54',.95)
    p.text(95,1547,'组号',16,'bold',PALE,'start',2)
    p.line([(152,1552),(253,1552)],'#a99269',.8)
    p.text(202.5,1547,team,17,'sans',WHITE,'middle',0,'team',100)
    p.text(304,1547,'成员',16,'bold',PALE,'start',2)
    p.line([(360,1552),(799,1552)],'#a99269',.8)
    p.text(579.5,1547,names,17,'sans',WHITE,'middle',0,'members',437)
    return p

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('--fonts',type=Path,default=Path(os.environ.get('WINDIR','C:/Windows'))/'Fonts')
    ap.add_argument('--team',default='')
    ap.add_argument('--members',default='')
    ap.add_argument('--proof',action='store_true')
    args=ap.parse_args()
    stem=(TMP if args.proof else OUT)/'Board'
    s=plate(args.team,args.members).draw(stem,args.fonts)
    print('Board SVG and PDF:',stem)
    editor=HERE/'editor.html'
    if editor.is_file():
        stem.with_name('签名与导出.html').write_text(editor.read_text(encoding='utf8').replace('<!--BOARD-->',s),encoding='utf8')
    ppm=shutil.which('pdftoppm')
    if not ppm: raise RuntimeError('Please put Poppler pdftoppm on PATH')
    for pixels,suffix,quality in ([(1170,'-preview',94)] if args.proof else [(1170,'-preview',94),(5400,'',96)]):
        subprocess.run([ppm,'-singlefile','-jpeg','-jpegopt',f'quality={quality},optimize=y','-r',str(pixels*25.4/W),
                        str(stem.with_suffix('.pdf')),str(stem)+suffix],check=True)
        # JFIF density is integral. Use a centimetre field so the 90 x 160 cm size is exact.
        f=stem.with_name(stem.name+suffix+'.jpg')
        with f.open('r+b') as fp:
            head=fp.read(20)
            if head[6:11]==b'JFIF\x00':
                fp.seek(13);fp.write(b'\x02'+int(pixels//90).to_bytes(2,'big')*2)
if __name__=='__main__':main()
