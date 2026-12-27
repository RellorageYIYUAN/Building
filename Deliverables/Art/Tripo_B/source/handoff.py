"""Produce TXT prompts, CSV placement in metres and rack drawings."""
from draw import *
import csv,json
items=json.loads(Path('assets.json').read_text('utf-8'))
names=['Base_01']+[f'Pillar_{n:02d}'for n in range(1,5)]+['Frame_01','Bracket_01','Roof_01','Ridge_01']
trays=[(0,-1,0,710,-220)]+[(1,-1,x,925,240)for x in (-360,-120,120,360)]+[(2,1,310,710,-220),(3,1,-255,925,240),(4,1,-240,710,-220),(5,1,300,925,240)]
offset=1600
def sheet_csv(name,values):
    with open(name,'w',encoding='utf-8-sig',newline='')as f:csv.writer(f).writerows(values)
def documents():
    rows=[['id','model','assembly_x_m','assembly_y_m','assembly_z_m','tray_x_m','tray_y_m','tray_z_m','rack','rack_local_x_m','rack_local_y_m','rack_local_z_m','euler_x','euler_y','euler_z','scale']]
    for key,(idx,x,y,z),(j,s,a,b,c) in zip(names,positions,trays,strict=True):
        assert j==idx
        rows.append([key,ids[idx],x/1000,y/1000,z/1000,(s*offset+a)/1000,b/1000,c/1000,'Left' if s<0 else 'Right',a/1000,b/1000,c/1000,0,0,0,1])
    sheet_csv('placement.csv',rows)
    records=[['编号','资产','负责人','设计依据','制作工具与来源','AI 参与范围','制作与修改','源文件','Tripo 任务链接或编号','导出模型与后续人工修改']]
    body=['# 紫禁营造师 · 分工 B 的 13 组 Tripo 提示词','',
          '每次选择单件的一种语言复制到 [Text to 3D](https://www.tripo3d.ai/product-doc/studio/model-generation/text-to-3d)。走多视图或单图模式时只上传图片。宽、高、深按 X、Y、Z 排列，尺寸均为设计建议。','',
          '[打开离线图录](index.html)　·　[查看总览](Overview.png)　·　[查看使用说明](README.md)','']
    for it in items:
        key=it['id'];root=Path('models')/key
        (root/'CN.txt').write_text(it['cn']+'\n','utf-8')
        (root/'EN.txt').write_text(it['prompt']+'\n','utf-8')
        prefer='先试单图' if it['mode']=='single' else '先试多视图'
        base=root.as_posix()
        body+=['## '+key+' · '+it['name'],'',' × '.join(map(str,it['size']))+' mm　·　'+prefer,'',
               f'[三视图]({base}/Sheet.png)　[单图]({base}/Single.png)　'+'　'.join(f'[{n}]({base}/Multi/{n}.png)'for n in ['Front','Left','Back','Right']),'',it['usage']+' '+it['check'],'',
               '~~~text',it['prompt'],'~~~','','~~~text',it['cn'],'~~~','']
        records.append([key,it['name'],'B（姓名待填）','项目计划书 §3–4、三人分工单 B','OpenAI Codex、Python / C++ 参数化制图，本地生成','构件设计、制图代码、配色与中英提示词','同一几何投影，统一朝向与比例，制作图板。'+it['check'],
            'source/'+('palace.py' if int(key[:2])<=6 else 'court.py')+' + source/geometry.py + source/render.cpp + assets.json → '+base,'未提交','待实际建模后补记'])
    records.append(['REF','工坊氛围参考','B（姓名待填）','项目计划书 §1–4','OpenAI 内置图像生成工具 image_gen','概念图与英文描述','仅参考色彩和材质，构件以图板为准','reference/Concept.png + reference/Concept.txt','不适用','未作为网格或贴图'])
    records.append(['ASM','九件合体及左右架布局','B（姓名待填）','三人分工单 B','OpenAI Codex、本地参数化制图','布局、坐标与代码','复用上列模型，校核构件配合与托盘占地','source/palace.py + source/handoff.py → reference/','不适用','供交接参考'])
    sheet_csv('sources.csv',records)
    Path('Prompts.md').write_text('\n'.join(body),'utf-8')
def racks(tmp):
    for side in [-1,1]:
        mesh.clear()
        scenery[3]()
        for j,s,a,b,c in trays:
            if s==side:
                with place(a,b,c):components[j]()
        name='Rack_Left' if side<0 else 'Rack_Right'
        out=tmp/name
        out.mkdir(parents=True,exist_ok=True)
        binary=tmp/(name+'.bin')
        dump(mesh,binary)
        subprocess.run([str(tmp.resolve()/'render.exe'),str(binary),str(out),'1536','2','31','Single'],check=True,env={**os.environ,'OMP_NUM_THREADS':'12'})
        Path('reference/'+name+'.png').write_bytes((out/'Single.png').read_bytes())
if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--tmp',type=Path,default=Path('../../../.local/TripoB'))
    p.add_argument('--skip-racks',action='store_true')
    opt=p.parse_args()
    documents()
    Path('reference/Palace.png').write_bytes(Path('reference/Palace/Single.png').read_bytes())
    if not opt.skip_racks:racks(opt.tmp)
