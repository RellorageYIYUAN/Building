"""Run from the kit folder with Python 3.12 + numpy, and a compiled renderer."""
from pathlib import Path
import argparse, subprocess, os
from palace import *
try:
    from court import scenery
except ModuleNotFoundError:
    scenery=[]
ids=['01_Base','02_Pillar','03_Frame','04_Bracket','05_Roof','06_Ridge','07_Paving','08_Wall','09_Workbench','10_Rack','11_Lantern','12_Sign','13_Stand','Palace']
angles=[28,14,30,9,16,16,33,17,24,27,12,13,24,12]
def render(index,opts):
    s=ids[index]
    fn=complete if index==13 else (components+scenery)[index]
    mesh.clear()
    fn()
    out=opts.dest/('models' if index<13 else 'reference')/s
    (out/'Multi').mkdir(parents=True,exist_ok=True)
    binary=opts.tmp/(s+'.bin')
    lo,hi=dump(mesh,binary)
    print(s,len(mesh),'min',lo,'max',hi,'size',hi-lo,flush=True)
    if opts.geometry:return
    cmd=[str(opts.tmp.resolve()/'render.exe'),str(binary),str(out),str(opts.res),str(opts.aa),str(angles[index])]
    if opts.view:cmd.append(opts.view)
    subprocess.run(cmd,check=True,env={**os.environ,'OMP_NUM_THREADS':os.environ.get('OMP_NUM_THREADS','12')})
if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('ids',type=int,nargs='*')
    p.add_argument('--tmp',type=Path,default=Path('../../../.local/TripoB'))
    p.add_argument('--dest',type=Path,default=Path('.'))
    p.add_argument('--res',type=int,default=1536)
    p.add_argument('--aa',type=int,default=2)
    p.add_argument('--view')
    p.add_argument('--geometry',action='store_true')
    opts=p.parse_args()
    for i in opts.ids or range(1,15):render(i-1,opts)
