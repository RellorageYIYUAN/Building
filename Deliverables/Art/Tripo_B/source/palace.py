"""Six assembly shapes. All figures in millimetres."""
from geometry import *
def base():
    # offset 20 mm away from the steps, preserving the footprint centre
    for y,w,d,h,m,b in [(0,524,324,8,stone,1.5),(8,516,316,4,pale,1),(12,506,306,4,grey,1),(16,498,298,14,stone,1),(30,504,304,3,grey,.7),(33,512,312,3,stone,.7),(36,524,324,8,pale,1.3)]:
        box(0,y,20,w,h-(.25 if y==36 else 0),d,m,b,2)
    with place(z=20):
        for a,w,d in sides(498,298):
            with place(a=a):
                for i in range(-int(w/96),int(w/96)+1):
                    box(i*43,18,-d/2,34,10,1.3,grey,.5,1)
                    box(i*43,19,-d/2-.7,31,8,1.2,stone,.5)
        for i in S:
            for j in S:
                x,z=i*190,j*114
                disk(x,43,z,29,.86,darkstone,.03)
                disk(x,43.5,z,27,.40,stone,.03)
                disk(x,43.6,z,24,.35,grey,.03)
                disk(x,43.7,z,22,.3,pale,.03)
        for i in S:
            box(0,43.75,144*i,476,.25,.9,grey,.08)
            box(i*238,43.75,0,.9,.25,288,grey,.08)
        for i in (-1,0,1):
            box(i*78,43.72,0,.45,.28,288,0x03CFC5B1,.06)
    for i in range(4):
        box(0,0,-160+6*i,158,11*(i+1),44-12*i,pale,1.15)
    for s in S:
        with place(x=87*s,a=pi/2):
            plate([(-182,0),(-182,10),(-143,44),(-127,44),(-127,0)],0,17,stone)
            tube([(-180,10,0),(-143,42,0)],1.6,pale)
def pillar():
    disk(0,0,0,27,4,pale,1)
    roundbody(0,0,[(4,23),(6,24),(7,24),(8,22),(10,22),(14,23),(16,21),(18,18)],stone)
    for i in range(20):
        with place(a=tau*i/20):ball(0,11,-21.5,3.35,4.7,2.25,pale,12,8)
    disk(0,16,0,20,2,grey)
    disk(0,18,0,20,3,gold,.8)
    roundbody(0,0,[(20,18),(30,18),(108,16.9),(131,17)],red,80)
    for y,r,h,m in [(21,18.6,2,wine),(23,18.35,1,gold),(112,17.5,1,gold),(113,18.3,2,wine),(115,19,2.4,gold),(117.4,19,9,blue),(126.4,19,2,gold),(128.4,20.5,3.6,jade)]:
        disk(0,y,0,r,h,m)
    for i in range(12):
        with place(a=tau*i/12):
            diamond(0,122,-19,7.5,6.8,1,gold)
            diamond(0,122,-19.6,4.8,4,.65,jade)
def lintel():
    frame(430,278,0,4,50,wine,.7)
    frame(430,278,4,23,50,navy,.75)
    frame(430,278,27,3,50,jade,.65)
    for a,w,d in sides(430,278):
        with place(a=a):
            z=-d/2
            for y in (4,25.5):box(0,y,z,w,1.4,1.6,gold,.35)
            box(0,6,z,w-16,19,1.4,blue,.5)
            for s in S:
                x=s*(w/2-24)
                box(x,5,z-1,32,21,2.5,ink,.5)
                for f in S:box(x+f*14.8,5,z-2,1.3,21,1,gold,.3)
                diamond(x,15.5,z-2,23,18,2,gold)
                diamond(x,15.5,z-3,17,13,1.2,jade)
                diamond(x,15.5,z-3.6,8,6,.8,gold)
            L=(w-96)*.25
            for mult,tint,dz in [(1,gold,1.35),(.95,ink,2.2)]:
                h=9.7*mult;l=L*mult
                points=[(x,15.5+y) for x,y in ((-l-8,0),(-l,-h), (l,-h),(l+8,0),(l,h),(-l,h))]
                plate(points,z-dz,1.2,tint)
            for s in S:
                for yy in (-1,1):
                    pts=[(s*(4+u*(L-7)),15.5+yy*(2.6+2.5*sin(2*tau*u)),z-3.1) for u in np.linspace(0,1,36)]
                    tube(pts,.6,gold,6)
                for j in range(3):
                    x=s*(L+18+j*(L-30)/2)
                    diamond(x,15.5,z-1.1,12,10,1.4,light)
                    diamond(x,15.5,z-2,6,5,.8,gold)
            diamond(0,15.5,z-3.5,10,11,1.4,gold)
def arm(y,w,h,depth,m):
    l=w/2
    pts=[(-l,h),(-l,h*.6),(-l+3,h*.6),(-l+5,h*.25),(-l+10,0),(l-10,0),(l-5,h*.25),(l-3,h*.6),(l,h*.6),(l,h),(.22*w,h),(.16*w,h*.62),(-.16*w,h*.62),(-.22*w,h)]
    plate([(x,y+v) for x,v in pts],0,depth,m)
    for s in S:
        box(s*(l-8),y+h-1.4,0,15,1.4,depth+.6,gold,.24)
def bracket():
    frame(408,256,0,6,28,ink,.75)
    frame(436,284,20,7,28,blue)
    frame(470,318,41,5,21,navy)
    frame(478,326,46,2,24,jade)
    for a,w,d in sides(380,228):
        with place(a=a):
            ct=5 if w==380 else 3
            for i in range(ct):
                x=(i-(ct-1)/2)*w/(ct-1)
                with place(x=x,z=-d/2):
                    box(0,1,0,29,10,30,blue,1)
                    for j in range(3):
                        y=6+12*j
                        with place(z=-(12+16*j)):
                            arm(y,50+17*j,10,17,(jade,light,jade)[j])
                            box(0,y+2,7,14,9,34,blue,1)
                            box(0,y+3,-10,15,8,3,gold,.5)
                            box(0,y+4,-11.5,11,6,1.6,jade,.3)
                            for side in S:
                                box(side*(18+j*8.5),y+9,0,14,5,16,light if j==1 else jade,.7)
                                box(side*(18+j*8.5),y+13,0,15,1.4,16.5,gold,.4)
    for i in S:
        for j in S:
            with place(190*i,0,114*j,atan2(i,-j)):
                for k in range(3):
                    box(0,7+12*k,-(15+11*k),18,11,50+18*k,jade,.8)
                    box(0,9+12*k,-(40+20*k),18,9,2,gold,.4)
                    box(0,10+12*k,-(41+20*k),15,7,1.4,blue,.4)
def roofplane(W,D,w,d,low,high,lift,step):
    # Continuous ruled hip surfaces, sweeping eave, fitted tile ribs and hip rolls.
    for a,L,B in sides(W,D):
        M,C=(w,d) if L==W else (d,w)
        A=L/2-3.5;end=M/2-2;Z=B/2-3.5;rear=C/2-2
        with place(a=a):
            def p(u,t,off=0):
                y=low+(high-low)*(.42*t+.58*t*t)+lift*abs(u)**5*(1-t)**2
                return [u*(A+(end-A)*t),y+off,-Z+(Z-rear)*t]
            N=48
            for i in range(N):
                f=i*2/N-1;g=(i+1)*2/N-1
                quad(p(f,0,-6),p(g,0,-6),p(g,0,-2),p(f,0,-2),wine)
                quad(p(f,0,-2),p(g,0,-2),p(g,0),p(f,0),amber)
                for j in range(10):
                    t=j/10;e=(j+1)/10
                    quad(p(f,t,-6),p(g,t,-6),p(g,e,-6),p(f,e,-6),wine)
                    quad(p(f,t),p(g,t),p(g,e),p(f,e),glaze)
            tube([p(u,0,-4.8)for u in np.linspace(-1,1,49)],.85,gold,8)
            tiles=round(A*2/step)
            for u in np.linspace(-1,1,tiles+1)[1:-1]:
                stop=min(1.,(1-abs(u))*A/(A-end))
                def rib(t):return p(u*A/(A+(end-A)*t),t,.15)
                tube([rib(t) for t in np.linspace(0,stop,11)],2.85,sun,12)
                x,y,z=rib(0)
                ball(x,y-.6,z-.7,3.55,3.55,2.7,glaze,12,8)
                ball(x,y-.6,z-2.7,1.9,1.9,.78,sun,10,6)
            tube([p(1,t,1)for t in np.linspace(0,1,20)],3.5,gold,14)
def roof():
    box(0,0,0,502,6,350,navy,.6)
    box(0,4,0,536,4,376,wine,1)
    roofplane(600,420,396,216,7,33,13,12.8)
    for y,w,d,h,m in [(30,399,219,5,amber),(35,400,220,2,gold),(37,396,216,12,blue),(49,431,251,4,ink),(53,449,269,2,gold)]:
        box(0,y,0,w,h,d,m,.45)
    for a,w,d in sides(396,216):
        with place(a=a):
            for x in np.linspace(-w/2+5,w/2-5,9 if w==396 else 5):
                with place(x=x,z=-d/2-5):
                    box(0,37,0,14,7,14,ink,.8)
                    box(0,41,-2,24,5,15,jade,.8)
                    box(0,46,-4,35,6,16,light,.8)
                    box(0,48,-12,8,4,3,gold,.35)
    roofplane(496,316,280,22,54,100,14,12.6)
    box(0,97,0,284,9,24,honey,.6)
def ridge():
    box(0,0,0,280,6,20,amber,.65)
    box(0,1.8,0,280,2,21,gold,.45)
    box(0,5,0,274,8,15,glaze,.8)
    tube([(-136,13,0),(136,13,0)],4.2,sun,18)
    for x in range(-108,109,18):
        box(x,5,0,1.3,8,16,honey,.28)
        tube([(x-.55,13,0),(x+.55,13,0)],4.6,gold,16)
    for s in S:
        with place(x=140*s,reflect=s):
            # Paired inward-facing chiwen, with swept tails, brow, jaw and whorls.
            outline=[(-25,0),(0,0),(2,9),(6,18),(6,25),(3,33),(-3,38),(-9,40),(-15,39),(-9,36),(-7,32),(-7,28),(-11,24),(-16,25),(-22,29),(-21,24),(-28,22),(-29,18),(-20,17),(-16,12),(-23,8)]
            plate(outline,0,18,glaze)
            for f in S:
                with place(a=0):
                    def filigree(points,r,m=gold):
                        tube([(x,y,9.05*f)for x,y in points],r,m,10)
                    filigree([(-1,4),(3,17),(3,26),(0,32),(-5,36),(-11,38)],1.35)
                    filigree([(-5,6),(-2,16),(-2,25),(-5,30)],1.2,honey)
                    filigree([(-24,20),(-19,21),(-14,20),(-10,17),(-9,12),(-11,8),(-16,6),(-20,6)],1.2)
                    filigree([(-18,3),(-9,4),(-5,10),(-6,18),(-12,23)],1.05,amber)
                    ball(-16,20,9.5*f,3.7,3.4,1.7,honey)
                    ball(-16,20,11*f,2.6,2.5,1.45,sun)
                    ball(-16.5,20.2,12*f,1.15,1.25,.7,navy)
                    filigree([(-26,18),(-22,17.6),(-17,16),(-14,12)],.85,amber)
                    for j in range(4):ball(-2.4+j*.9,9+j*4,9.1*f,1.8,1.5,1.15,sun,10,6)
            box(-13,0,0,26,3,22,gold,.7)
components=[base,pillar,lintel,bracket,roof,ridge]
positions=[(0,0,0,-20)]+[(1,x,44,z)for z in (-114,114)for x in (-190,190)]+[(2,0,176,0),(3,0,206,0),(4,0,254,0),(5,0,360,0)]
def complete():
    for i,x,y,z in positions:
        with place(x,y,z):components[i]()
