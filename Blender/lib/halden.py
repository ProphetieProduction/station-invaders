from .kit import *

def build():
    b = Batch(PROP,"T1_Metrology")
    b.box(G,(-10.51,-1.85,.48),(1.143,2.06,.96),.049,style="panel",col="Lab")
    b.box(S,(-10.51,-1.85,1.008),(1.24,2.19,.084),.017,style="panel",col="S07Lip")
    b.box(I,(-9.31,-2.87,.435),(1.841,1.05,.87),.062,style="panel",col="Bench")
    b.box(S,(-9.31,-2.87,.923),(1.901,1.13,.106),.02,style="panel",col="Counter")
    b.box(I,(-9,-2.749,1.288),(.584,.58,.624),.038,style="panel",col="Meter")
    b.box(G,(-9,-2.45,1.346),(.502,.025,.367),.01)
    b.box(E,(-9,-2.431,1.388),(.386,.014,.184),style="display")
    for dx in (-.17,-.06,.049,.158):
        b.cyl(S,(-9+dx,-2.414,1.227),.029,.049,Y,10)
    for dx in (-.091,0,.091):
        b.cyl(S,(-9.625+dx,-2.97,1.128),.038,.304,Z,12)
        b.cyl(D,(-9.625+dx,-2.97,1.25),.04,.037,Z,12)
    b.box(I,(-9.624,-2.547,.984),(.305,.221,.014),q=rot(.12,3,'Z'))
    for j in range(6):
        b.box(G,(-9.638,-2.591+.016*j,.993),(.142,.005,.004))
    # Open gel tube with the cap set aside.
    b.cyl(I,(-9.411,-2.399,1.013),.035,.214,X,12,top=.019)
    b.ring(S,(-9.283,-2.399,1.013),.018,.012,.053,X,12)
    b.cyl(D,(-9.224,-2.487,.995),.021,.038,Z,12)
    b.box(I,(-10.55,-1.79,1.468),(.93,.822,.835),.076,style="panel",col="SampleCase")
    b.box(G,(-10.55,-1.358,1.463),(.785,.066,.707),.023)
    b.box(S,(-10.55,-1.319,1.432),(.677,.019,.526),cut=.059)
    b.box(G,(-10.55,-1.30,1.747),(.365,.028,.081),style=1)
    lid = Batch(ACT,"Prop_S07_Lid",(-10.951,-1.308,1.463))
    q = rot(.265,3,'Z')
    p = lid.pivot+q@X*.397
    for t in (-1,1):
        lid.box(S,p+q@X*t*.36,(.067,.048,.674),.011,q)
        lid.box(S,p+q@Z*t*.303,(.7,.048,.072),.011,q)
        lid.cyl(G,lid.pivot+Z*t*.22,.057,.106,Z,12)
    Batch(RF,"SM_REFL_RF3",p).box(A,p,(.686,.022,.564),q=q)
    b.box(G,(-11.72,-2.526,2.8),(.36,1.68,.452),.067)
    b.box(I,(-11.517,-2.526,2.8),(.063,1.49,.249),style=2)
    tank()
    robot()

def tank():
    b = Batch(ACT,"Prop_R12_Tank",(-7.97,1.65,8))
    b.box(G,(-7.97,1.65,8.215),(1.28,1.316,.43),.069,style="panel",col="R12Base")
    b.box(S,(-7.846,1.65,8.458),(1.482,1.409,.084),.019,style="panel",col="R12Lip")
    b.box(I,(-8.112,1.65,9.069),(.932,1.179,1.138),.084,style="panel",col="R12Body",cut=.2)
    for i in (-1,1):
        y = 1.65+i*.561
        b.box(D,(-8.126,y,9.064),(.662,.092,1.098),.031,style="panel")
        b.pipe(S,[(-8.414,y,9.504),(-8.341,y,9.714),(-7.91,y,9.714),(-7.814,y,9.504)],.032)
        for z in (8.676,9.446):
            b.box(G,(-7.614,1.65+i*.457,z),(.146,.121,.167),.015)
            b.cyl(S,(-7.53,1.65+i*.457,z),.031,.033,X,8)
    c = V((-7.63,1.65,9.065))
    for mat,dx,r,r2,h in ((G,.009,.443,.307,.094),(S,.075,.393,.312,.087),
                          (D,.111,.349,.307,.044),(G,.109,.308,.282,.035)):
        b.ring(mat,c+X*dx,r,r2,h,X,36)
    b.cyl(G,c+X*.036,.306,.02,X,40)
    for j,(y,z) in enumerate(circle(16)):
        b.cyl(G,c+V((.122,y*.371,z*.371)),.013,.017,X,6)
    b.cyl(A,c+X*.137,.309,.012,X,40)
    for sign in (-1,1):
        b.box(S,c+V((.067,sign*.132,0)),(.07,.026,.395),.009)
        b.box(E,c+V((.083,0,sign*.169)),(.049,.25,.015),style="mint")
    sample(b,c)
    b.box(G,c+V((.078,0,.478)),(.064,.473,.107),style=0)
    latch = Batch(ACT,"Prop_R12_Lock",(-7.553,1.46,8.602))
    latch.box(G,(-7.553,1.65,8.602),(.163,.458,.169),.02)
    latch.box(O,(-7.451,1.612,8.603),(.067,.233,.103),.011)
    latch.cyl(E,(-7.463,1.813,8.601),.037,.035,X,16)
    for y in (1.561,1.65):
        latch.cyl(S,(-7.403,y,8.603),.015,.04,X,10)

def sample(b,c):
    # Optical cassette. The inspection camera stays outside BOTH faces of the glass.
    b.cyl(G,c+X*.067,.114,.023,X,48,.004)
    b.ring(S,c+X*.08,.112,.107,.006,X,48)
    b.ring(S,c+X*.085,.046,.038,.013,X,48)
    b.ring(R,c+X*.088,.038,.033,.01,X,48)
    b.ring(S,c+X*.09,.033,.031,.005,X,48)
    for j,(y,z) in enumerate(circle(24)):
        major = j%3==0
        b.box(S,c+V((.082,.061*y,.061*z)),(.003,.014 if major else .006,.002),
              q=rot(j*pi/12,3,'X'))
    # Radial mint diffuser, mapped as one disk rather than one tile per triangle.
    rim = circle(48)
    b.face(b.loop(c+V((.083,.033*y,.033*z)) for y,z in rim),E,
           [((896+116*y)/1024,(128+116*z)/1024) for y,z in rim])
    silhouette(c+X*.103)

def silhouette(p):
    """One smooth, closed relief. Control points in mm seen from outside (+X)."""
    # Two crown buds, an arm reaching upwards, a trailing arm and soft foot lobes.
    contour = [(11,-5),(11.9,-2.8),(15.6,-1.6),(17.6,1.6),(17.4,4.3),
               (15.6,5.3),(14,4.4),(13,1.9),(11.7,2.1),(11.7,6.4),
               (9.3,9.2),(10,11.6),(8.7,12.8),(6.6,11.2),(4.2,13.6),
               (.4,14.4),(-3.7,13.9),(-6,12.1),(-7.2,12.4),(-9,13.5),
               (-9.8,11.6),(-9,10),(-11.6,7.4),(-12.1,3.5),(-11.8,-.6),
               (-13.1,-3.2),(-16,-3.5),(-17.4,-5.2),(-16.9,-7.3),(-14.4,-8),
               (-11.4,-6.5),(-10,-6.7),(-9.3,-9.9),(-10.6,-12.2),(-9,-14.2),
               (-6.2,-14.4),(-4.2,-11.5),(-2.1,-12),(-1.8,-15.2),(.6,-16.1),
               (3.1,-15.1),(3.4,-11.9),(5.3,-11.2),(7.4,-13.9),(10.4,-13),
               (10.9,-10.6),(9.4,-8.8),(10.4,-6.7)]
    # Uniform cubic B-spline. Radial lobes fade into a round core towards both poles.
    outline = []
    for i in range(len(contour)):
        for t in (0,1/3,2/3):
            weights = ((1-t)**3,4-6*t*t+3*t**3,1+3*t+3*t*t-3*t**3,t**3)
            point = sum((w*V(contour[i+j-3]) for j,w in enumerate(weights)),V((0,0)))
            outline.append(point/6000)
    body = Batch(ACT,"Prop_R12_Silhouette",p)
    n = len(outline)
    core = [V(pt)*.0115 for pt in circle(n,-.68)]
    rows = []
    for j in range(-6,7):
        d,r = sin(j*pi/14),cos(j*pi/14)
        section = [a.lerp(b,r**5)*r for a,b in zip(core,outline)]
        rows.append(body.loop(p+V((.009*d,y,z)) for y,z in section))
    # Unroll the edge gradient along the circumference, splitting UVs at the seam.
    for a,b in zip(rows,rows[1:]):
        for i in range(n):
            u = .884+.107*i/n
            ids = [a[i-1],a[i],b[i],b[i-1]]
            uv = [(s,.4375+body.v[k].x*5.5) for k,s in zip(ids,(u,u+.107/n,u+.107/n,u))]
            body.face(ids,E,uv,True)
    for cap in (rows[0][::-1],rows[-1]):
        body.face(cap,E,[(.9375+body.v[k].y*4,.4375+body.v[k].x*5.5+body.v[k].z)
                         for k in cap],True)

def robot():
    b = Batch(ACT,"Prop_CleanerBot_PoseNef",(-7.322,1.99,8.5))
    p = b.pivot
    for m,z,r,h in ((R,.035,.216,.042),(G,.071,.225,.063),(S,.102,.215,.028),
                    (I,.119,.189,.023),(G,.137,.117,.026)):
        b.cyl(m,p+Z*z,r,h,Z,40,.006)
    for z in (.049,.08):
        b.ring(R,p+Z*z,.225,.22,.007,Z,36)
    for i,(x,y) in enumerate(circle(15)):
        b.box(R,p+V((x*.196,y*.196,.013)),(.046,.061,.026),q=rot(i*2*pi/15,3,'Z'))
    b.cyl(E,p+Z*.148,.037,.004,Z,24)
    for sign in (-1,1):
        b.box(E,p+V((.204,sign*.082,.086)),(.014,.038,.008),q=rot(sign*.36,3,'Z'))
    collider("Sweeper",p+Z*.075,(.45,.45,.15),owner=b.name)
