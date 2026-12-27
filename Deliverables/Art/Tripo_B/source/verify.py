"""Read-only checks of illustrations and rack / assembly dimensions."""
from pathlib import Path
from PIL import Image,ImageChops
import itertools as it
import json,csv,re
items=json.loads(Path('assets.json').read_text(encoding='utf8'))
assert len(items)==len({x['id'] for x in items})==13
views=['Multi/Front','Multi/Left','Multi/Back','Multi/Right','Top','Single']
sizes={x['id']:x['size'] for x in items}
checks=0
def check_set(folder,size):
    global checks
    w,h,d=size
    span=max(size)
    dims=[]
    for tag,(a,b) in zip(views,[(w,h),(d,h),(w,h),(d,h),(w,d),(0,0)],strict=True):
        path=Path(folder)/(tag+'.png')
        with Image.open(path) as im:
            assert im.size==(1536,1536) and im.mode=='RGB',path
            assert path.stat().st_size < 20*1024**2
            l,t,r,bottom=ImageChops.difference(im,Image.new('RGB',im.size,'white')).getbbox()
            assert min(l,t,1536-r,1536-bottom)>=80 and abs(1536-r-l)<4 and abs(1536-bottom-t)<4,path
            x,y=r-l,bottom-t
            dims.append((x,y))
            if a:
                assert abs(a/span*1536*.88-x)<4 and abs(b/span*1536*.88-y)<4,(path,dims)
            checks+=1
    f,l,ba,r,t,_=dims
    assert f==ba and l==r and f[0]==t[0] and l[0]==t[1] and f[1]==l[1],(folder,dims)
    print(folder,'front/right/top',f,r,t)
for asset in items:
    p=Path('models')/asset['id']
    assert sorted(x.name for x in (p/'Multi').iterdir())==['Back.png','Front.png','Left.png','Right.png']
    check_set(p,asset['size'])
    with Image.open(p/'Sheet.png')as im:
        assert im.width==2400
        im.verify()
    for lang,key in [('CN','cn'),('EN','prompt')]:
        assert (p/(lang+'.txt')).read_text('utf-8').strip()==asset[key]
        assert 80<len(asset[key])<1000
        assert asset[key] in Path('index.html').read_text(encoding='utf8')
        assert asset[key] in Path('Prompts.md').read_text(encoding='utf8')
check_set('reference/Palace',[600,400,420])
for path in Path('reference').glob('*.png'):
    with Image.open(path)as im:im.verify()
for page in ['Prompts.md','README.md']:
    for src in re.findall(r'\]\((.*?)\)',Path(page).read_text(encoding='utf8')):
        if not src.startswith('https://'):assert Path(src).exists(),src
r=list(csv.DictReader(Path('placement.csv').open(encoding='utf-8-sig')))
assert [v['id']for v in r]==['Base_01','Pillar_01','Pillar_02','Pillar_03','Pillar_04','Frame_01','Bracket_01','Roof_01','Ridge_01']
def mm(row,key):return round(float(row[key+'_m'])*1000)
def bounds(row,root):
    x,y,z=[mm(row,root+'_'+c)for c in 'xyz'];w,h,d=sizes[row['model']]
    return ((x-w/2,x+w/2),(y,y+h),(z-d/2,z+d/2))
for root in ('tray','assembly'):
    for a,b in it.combinations(r,2):
        assert any(u<=v or s<=t for (t,u),(v,s) in zip(bounds(a,root),bounds(b,root))),(root,a,b)
for row in r:
    (x1,x2),(y1,y2),(z1,z2)=bounds(row,'rack_local')
    assert -628<x1<x2<628
    if y1==710:
        assert -441<z1<z2<1 and (x1>-556 and x2<556 or z2 < -14)
    else:
        assert y1==925 and 39<z1<z2<434
    assert mm(row,'tray_x')==mm(row,'rack_local_x')+(1600 if row['rack']=='Right'else -1600)
    assert all(mm(row,'tray_'+axis)==mm(row,'rack_local_'+axis) for axis in 'yz')
for i,j in [(0,1),(1,5),(5,6),(6,7),(7,8)]:assert bounds(r[i],'assembly')[1][1]==bounds(r[j],'assembly')[1][0]
assert bounds(r[8],'assembly')[1][1]==400
assert mm(r[0],'assembly_z')==-20
assert {(mm(v,'assembly_x'),mm(v,'assembly_z'))for v in r[1:5]}==set(it.product([-190,190],[-114,114]))
assert len(list(csv.reader(Path('sources.csv').open(encoding='utf-8-sig'))))==16
print('PASS 13 boards,',checks,'uncaptioned views including reference, 26 prompts, placement, dimensions, rack limits, links and sources')
