"""Paths and the approved B art dimensions in millimetres."""
from pathlib import Path
import sys, json
import numpy as np
HERE=Path(__file__).resolve().parent
OUT=HERE.parent
ART=OUT.parent
PROJECT=ART.parents[1]
TMP=PROJECT/'.local/PalaceTools/cache'
ASSETS=PROJECT/'Assets/Workshop/Art/Parametric'
MODELS=OUT/'Models'
sys.path.insert(0,str(ART/'Tripo_B/source'))
import palace, court, geometry as geo
NAMES=['Base','Pillar','Frame','Bracket','Roof','Ridge','Paving','Wall','Workbench','Rack','Lantern','Sign','Stand']
DIM=dict(zip(NAMES,[(524,44,364),(54,132,54),(438,30,286),(507,48,355),(600,106,420),(292,40,25),(1200,70,800),(2000,2400,542),(1480,800,800),(1300,1000,920),(328,728,284),(1380,1742,430),(920,760,760)]))
SIZES=dict(zip(NAMES,[1024,1024,2048,2048,2048,1024,1024,2048,2048,2048,2048,1024,1024]))
def names():
    return [k for k in (sys.argv[1:] or NAMES) if k!='Bracket']
