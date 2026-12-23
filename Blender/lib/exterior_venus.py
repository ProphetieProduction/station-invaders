from .kit import *

def build():
    sky = Batch(EXT,"Venus_Atmosphere")
    def vert(i,j):
        t,h = pi*(i/32-1),pi*(j/24-.5)
        return V((0,0,6))+145*V((sin(t)*cos(h),cos(t)*cos(h),sin(h)))
    # Reflect the plate beyond the lateral meridians. Seam stays out of the view.
    def uv(i,j):
        u = .5+(i-32)/32
        return (1-abs((u%2)-1),.5+.497*math.tanh((j-10.55)*.238))
    for i in range(64):
        for j in range(24):
            ids = [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
            if j==0:
                ids.pop(0)
            if j==23:
                ids.pop()
            sky.quad(K,[vert(*p) for p in ids],[uv(*p) for p in ids])
    b = Batch(EXT,"Dock_Tender",(-7.495,12.92,5.715))
    q = rot(-.136,3,'Z')
    def loc(x,y=0,z=0):
        return b.pivot+q@V((x,y,z))
    b.lathe(I,b.pivot,[(.575,-3.4),(1.21,-2.71),(1.21,2.45),(.86,3.16),(.6,3.31)],20,q@X)
    for x in (-2.58,-1.46,-1.24,.16,1.55,2.324):
        b.cyl(G,loc(x),1.266,.095,q@X,20)
        b.cyl(S,loc(x),1.292,.055,q@X,20)
    for x in (-1.86,.823):
        b.cyl(D,loc(x),1.219,.195,q@X,20)
    for i,(a,c) in enumerate(circle(10)):
        o = q@rot(i*pi/5,3,'X')
        for x in (-.53,1.923):
            b.box(S,loc(x,a*1.216,c*1.216),(.549,.088,.264),q=o,style="panel")
        b.box(G,loc(-.11,a*1.246,c*1.246),(4.867,.043,.042),q=o)
    for dx,r,mat in ((3.14,.918,G),(3.31,.756,S),(3.48,.71,G),(3.59,.486,D)):
        b.cyl(mat,loc(dx),r,.222,q@X,20)
    for i,(a,c) in enumerate(circle(6)):
        b.cyl(S,loc(-3.22,a*.721,c*.721),.174,.61,q@X,10,top=.116)
    for j,(y,z) in enumerate(circle(16)):
        b.cyl(S,loc(3.566,y*.653,z*.653),.038,.092,q@X,8)
    b.ring(S,loc(3.69),.536,.412,.066,q@X,24)
    b.cyl(G,loc(3.692),.4,.082,q@X,20)
    b.ring(S,loc(3.748),.321,.212,.062,q@X,24)
    for j,(y,z) in enumerate(circle(8)):
        o = q@rot(j*pi/4,3,'X')
        b.box(I,loc(2.805,y*1.063,z*1.063),(.646,.171,.205),q=o@rot(-.421,3,"Z"))
        b.box(G,loc(.16,y*1.291,z*1.291),(.128,.177,.204),q=o)
        b.box(S,loc(.16,y*1.373,z*1.373),(.072,.083,.103),q=o)
    for sign in (-1,1):
        b.box(S,loc(-1.382,0,sign*1.47),(.194,.223,1.14),q=q)
        b.box(G,loc(-1.382,0,sign*2.104),(.993,.217,.31),q=q)
        b.box(E,loc(-1.382,0,sign*2.104),(.061,.236,.329),q=q)
    b.box(G,(0,8.74,1.19),(18.84,2.88,.46),style="panel")
    for x in range(-9,10,2):
        b.box(S,(x,8.736,1.461),(1.966,2.864,.168),style="panel")
        b.box(E,(x,9.852,1.57),(.44,.099,.064))
    for x in (-8,0):
        pts = [(x,7.12,1.31),(x,9.41,2.894),(x-1.12,10.74,2.298),
               loc(-2.48 if x<0 else 2.341,-1.045,-.39)]
        for a,t in zip(pts,pts[1:]):
            b.beam(I,a,t,.431,.383)
            b.beam(S,V(a)-Z*.247,V(t)-Z*.247,.107)
        for p in pts:
            b.cyl(G,p,.414,.471,X,12)
            b.cyl(S,p,.329,.54,X,12)
            b.cyl(D,p,.215,.597,X,12)
