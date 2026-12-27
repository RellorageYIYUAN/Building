import math, wave, struct, random
from pathlib import Path
folder=Path('Assets/Workshop/Prefabs/UI/Audio')
rng=random.Random(621)
for name,sec,modes in [('Joint',.19,[(374,31,1),(789,47,.56),(1361,70,.38)]),('Seal',1.25,[(708,4.8,1),(1424,5.9,.35),(1850,10,.25),(3005,13,.11)])]:
    buf=[]
    for n in range(int(44100*sec)):
        t=n/44100
        v=sum(math.sin(math.tau*f*t)*math.exp(-d*t)*gain for f,d,gain in modes)
        v+=rng.uniform(-1,1)*math.exp(-180*t)*.4
        v*=min(t/.001,1)*min((sec-t)/.03,1)
        buf.append(v)
    with wave.open(str(folder/(name+'.wav')),'wb') as out:
        out.setparams((1,2,44100,0,'NONE','not compressed'))
        scale=16000/max(map(abs,buf))
        out.writeframes(b''.join(struct.pack('<h',int(v*scale)) for v in buf))

