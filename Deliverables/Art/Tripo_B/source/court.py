from geometry import *

def paving():
    box(0,0,0,1200,52,800,0x03556063,1)
    for j in range(4):
        xs=[-600,-200,200,600] if j%2==0 else [-600,-400,0,400,600]
        for i,(l,r) in enumerate(zip(xs,xs[1:])):
            m=[0x03939E9E,0x038E999A,0x039FA8A6,0x03959E9F,0x03879192][(i*2+j)%5]
            box((l+r)/2,51,-300+200*j,r-l-1.5,19,198.5,m,2,1.9)
def wall():
    box(0,0,0,2000,105,410,darkstone,2)
    for j in range(3):
        xs=[-1000,-500,0,500,1000] if j%2==0 else [-1000,-750,-250,250,750,1000]
        for i,(l,r) in enumerate(zip(xs,xs[1:])):
            box((l+r)/2,105+98*j,0,r-l,98,356,[0x03677579,0x03777F80,0x03717E81][(i+j)%3],2)
    for y,h,d,m in [(399,38,384,grey),(437,1600,300,0x07C14630),(2037,42,340,wine),(2079,42,390,wood),(2121,23,424,gold),(2144,55,500,wine)]:
        box(0,y,0,2000,h,d,m,1.5)
    with place(a=pi/2):
        plate([(-249,2196),(-249,2205),(-10,2357),(10,2357),(249,2205),(249,2196)],0,2000,glaze)
    for j in range(25):
        for s in S:
            x=-960+j*80
            tube([(x,2205,248*s),(x,2358,8*s)],24,sun,14)
            ball(x,2202,s*251,26,26,15,glaze)
            ball(x,2202,s*264,17,17,5,gold)
            ball(x,2202,s*268,8,8,3,amber)
    box(0,2346,0,2000,40,56,honey,4)
    tube([(-1000,2377,0),(1000,2377,0)],23,sun,16)
def scroll(length,height,depth):
    # Corner braces with a stepped scalloped edge, mirrored around each apron.
    with place(s=height/100):
        t=depth*100/height
        plate([(0,0),(25,0),(35,9),(35,27),(42,36),(67,36),(80,44),(80,55),(91,66),(115,66),(126,78),(137,78),(147,89),(162,89),(162,100),(0,100)],0,t,wood)
        for f in S:
            tube([(x,y,f*t/2) for x,y in ((12,5),(12,38),(21,47),(57,47),(64,54),(64,66),(73,77),(113,77))],2.8,oak,8)
def desk():
    for y,w,h,d,m,b in [(709,1410,18,730,bark,4),(727,1460,14,780,wood,3),(741,1462,4,782,gold,1),(745,1480,55,800,wood,7)]:
        box(0,y,0,w,h,d,m,b)
    # Flat, uninterrupted top inlaid flush to the frame.
    for w,d,m,t,y in [(1406,726,honey,3,799.96),(1384,704,bark,6,799.94)]:
        frame(w,d,y,.1,t,m,.03)
    for s in S:
        for f in S:
            x,z=s*638,f*298
            for y,w,h,m,b in [(0,100,30,bark,4),(30,105,8,honey,2),(38,96,16,wood,3),(54,89,610,beam,7),(654,99,63,bark,4)]:
                box(x,y,z,w,h,w,m,b)
            for y in (54,608,632):box(x,y,z,91,6,91,wood,1)
    for a,w,d in sides(1276,596):
        with place(a=a):
            z=-d/2
            box(0,633,z,w-56,80,66,wood,4)
            box(0,643,z-32,w-122,58,7,bark,2)
            box(0,650,z-35,w-144,44,8,wood,2)
            box(0,624,z,w-70,14,75,oak,3)
            for f in S:
                with place(x=(w/2-38)*f,y=481,z=z,reflect=-f):
                    scroll(200,145,61)
            if w<800:box(0,178,z,w-60,46,52,wood,4)
def rack():
    for s in S:
        for z,h in [(-405,663),(20,884),(396,884)]:
            x=s*590
            box(x,0,z,80,30,80,bark,3)
            box(x,30,z,75,7,75,honey,2)
            box(x,37,z,68,h-33,68,beam,4)
        box(s*590,185,0,40,46,808,wood,4)
        box(s*590,757,214,42,44,402,wood,3)
    box(0,185,396,1180,46,44,wood,4)
    # Two exposed ledges, each with one continuous cloth bed and a shallow edge.
    for y,z,d in [(710,-220,480),(925,240,440)]:
        box(0,y-110,z,1220,68,d-76,wood,4)
        box(0,y-53,z,1276,20,d-24,bark,4)
        box(0,y-37,z,1300,32,d,wood,4)
        box(0,y-5,z,1256,5,d-38,velvet,1)
        with place(y=y,z=z):
            frame(1300,d,-5,15,18,oak,2)
            frame(1300,d,-3,3,6,gold,.65)
            for f in S:
                with place(x=f*560,y=-207,z=-d/2+60,reflect=-f):
                    scroll(181,100,40)
    box(0,934,447,1300,61,26,wood,3)
    box(0,988,447,1300,12,26,oak,2)
def lantern():
    # Hexagonal silk body, structural corner stiles, a single flared tassel.
    disk(0,0,0,30,6,red,1,32)
    roundbody(0,0,[(4,30),(35,26),(120,18),(137,14)],0x06C82B19,36)
    for i in range(20):
        a=i*tau/20
        tube([(r*cos(a),y,r*sin(a)) for r,y in [(29,4),(25.7,35),(17.5,118),(14,135)]],1.35,0x06F45226,7)
    for y,r,h,c in [(130,19,12,gold),(142,16,11,red),(153,21,9,gold),(174,8,32,bark)]:
        disk(0,y,0,r,h,c,2)
    ball(0,172,0,16,16,16,red)
    phase=0
    for y,r,h,c in [(198,59,16,honey),(211,104,19,wood),(230,151,14,gold),(244,164,23,bark),(267,146,289,0x06DE381C),(556,164,23,bark),(579,152,11,gold),(590,119,16,wood)]:
        disk(0,y,0,r,h,c,2,6,phase)
    roundbody(0,0,[(606,120),(625,72),(644,53),(650,26)],wood,6)
    for i in range(6):
        with place(a=i*tau/6):
            disk(150,263,0,10,300,beam,1,8)
            for y in (267,539):disk(150,y,0,11,18,gold,1,8)
            for y in (283,493):
                box(0,y,-127,147,9,6,wood,1)
                box(0,y+36,-127,147,9,6,wood,1)
                for j in range(-2,3):
                    x=j*27
                    box(x-11,y+9,-127,4,19,5,wood,.6)
                    box(x+2,y+17,-127,4,19,5,wood,.6)
                    box(x-4.5,y+17,-127,16,4,5,wood,.6)
            for y in (328,486):box(0,y,-127,148,5,4,gold,.65)
            diamond(0,408,-127,93,127,2,gold)
            diamond(0,408,-129,84,115,2,0x06C82F19)
            for j in range(8):
                a=tau*j/8
                tube([(sin(a+u)*r,408+cos(a+u)*r,-131) for r,u in ((6,0),(18,.29),(32,0),(18,-.29),(6,0))],1.75,gold,7)
            ball(0,408,-131,8,8,3,gold)
    disk(0,641,0,29,22,gold,3)
    tube([(32*cos(t),690+32*sin(t),0)for t in np.linspace(0,tau,37)],6,honey,12)
def sign():
    for s in S:
        x=s*523
        for y,w,h,d,m in [(0,185,51,430,darkstone),(51,161,31,385,grey),(82,145,72,198,stone),(154,149,14,203,pale),(168,110,28,149,bark),(196,83,1454,86,beam),(1650,100,34,110,gold),(1684,116,58,121,wood)]:
            box(x,y,0,w,h,d,m,5)
        for y in (196,233,720,1565):box(x,y,0,87,12,90,honey,2)
        with place(x=x,y=501,reflect=-s):scroll(224,150,60)
    box(0,365,0,1010,66,70,wood,5)
    box(0,650,0,1300,998,90,bark,6)
    box(0,672,-43,1252,953,21,wood,4)
    box(0,713,-54,1172,872,9,gold,2)
    box(0,722,-61,1154,854,8,velvet,1)
    box(0,741,-65,1116,816,7,paper,1)
    for s in S:
        box(s*602,676,-54,12,944,8,gold,1)
        for y in (692,1606):
            with place(s*602,y,-64):
                diamond(0,0,0,64,64,8,gold)
                diamond(0,0,-5,45,45,7,ink)
                ball(0,0,-9,9,9,6,gold)
    for y in (686,1600):box(0,y,-54,1200,11,7,gold,1)
    for y,w,h,d,m in [(618,1344,35,116,wood),(1644,1330,23,138,ink),(1667,1356,11,158,gold),(1678,1380,47,182,wood)]:
        box(0,y,0,w,h,d,m,4)
    for x in (-500,-250,0,250,500):box(x,705,46,46,900,14,wood,3)
def stand():
    for y,w,h,d,m,ch in [(0,920,48,760,darkstone,110),(48,882,31,722,grey,99),(79,843,42,683,stone,92),(121,779,29,619,bark,82),(150,779,10,619,gold,82),(160,720,461,560,wood,80),(621,768,16,608,gold,88),(637,789,32,629,bark,96),(669,850,28,690,wood,108),(697,920,39,760,bark,108),(736,910,10,750,gold,100),(746,882,14,722,velvet,92)]:
        box(0,y,0,w,h,d,m,3,ch)
    for a,w,d in sides(720,560):
        with place(a=a):
            box(0,194,-d/2,w-190,394,13,bark,3,8)
            box(0,202,-d/2-7,w-206,378,7,honey,2,9)
            box(0,207,-d/2-10,w-216,368,8,ink,2,7)
            diamond(0,391,-d/2-16,238,238,8,gold)
            diamond(0,391,-d/2-21,216,216,6,velvet)
            for j in range(8):
                u=tau*j/8
                tube([(sin(u+t)*r,391+cos(u+t)*r,-d/2-25) for r,t in ((16,0),(45,.32),(72,0),(45,-.32),(16,0))],3,gold)
            ball(0,391,-d/2-26,18,18,6,gold)
scenery=[paving,wall,desk,rack,lantern,sign,stand]
