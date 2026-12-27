"""Run the local light-occlusion and surface bake. No service access."""
from kit import *
import subprocess,os
if __name__=='__main__':
    for name in names():
        size=DIM[name]
        dst=ASSETS/name
        dst.mkdir(parents=True,exist_ok=True)
        print(name,flush=True)
        subprocess.run([str(TMP.parent/'bake.exe'),str(TMP/name),str(dst),str(SIZES[name]),str(size[1]),str(np.linalg.norm(size)*1.025),name],
                       check=True,env={**os.environ,'OMP_NUM_THREADS':'8'})
