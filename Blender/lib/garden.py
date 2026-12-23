"""Bio-refuges, electrical contact, computation and overhead storage."""
from .kit import *

def plant(b,p,w,count=13):
    # Folded lanceolate leaves, alternating phyllotaxis.
    for j in range(count):
        t = j*2.39996
        d = V((sin(t),cos(t),0))
        h = Z.cross(d)
        u = j/count
        stem = V(p)+Z*w*u*.3
        tip = stem+w*(d*(1-u*.68)+Z*(.44+1.32*u))
        mid = stem.lerp(tip,.56)+Z*w*.19
        spine = mid+h*w*.05+Z*w*.088
        pts = b.loop((stem,mid-h*w*.208,tip,mid+h*w*.208,spine))
        for k in range(4):
            b.face((pts[k],pts[(k+1)%4],pts[-1]),L if j%4 else I)
    b.cyl(L,V(p)+Z*w*.436,.036*w,w*.92,Z,6)

def jar(name,x,y,z,w):
    b = Batch(PROP,name,(x,y,z))
    p = b.pivot
    b.lathe(A,p,[(w*.94,0),(w,.13*w),(w,2.21*w),(.872*w,2.38*w),(.87*w,2.59*w)],18)
    for h in (.069,2.46,2.57):
        b.ring(S,p+Z*w*h,w*(1.024 if h<1 else .923),.82*w,.084*w,Z,16)
    b.cyl(C,p+Z*.23*w,w*.932,w*.456,Z,16)
    b.cyl(E,p+Z*.469*w,.937*w,.028*w,Z,16)
    plant(b,p+Z*.48*w,w*.891)
    collider("Jar",p+Z*1.3*w,(w*2,w*2,w*2.6),owner=b.name)

def greenhouse():
    jar("Prop_BioPlant",-9.997,-5.735,.88,.089)
    jar("Prop_BioPlant_Post",-4.804,-5.578,.94,.084)
    b = Batch(PROP,"Zone_Greenhouse",(7.05,-4.65,.6))
    for x,y,z,w,d,h,levels in ((7.05,-4.65,.6,1.82,1.46,2.6,3),
                               (-5,-5.471,1.044,.75,.693,.356,1),
                               (1.33,-5.87,4,.998,.866,1.641,2)):
        p = V((x,y,z))
        b.box(A,p+Z*(h/2),(w-.082,d-.079,h-.11),cut=.12,col="Glasshouse")
        for dx in (-1,1):
            for dy in (-1,1):
                b.cyl(S,p+V((dx*(w/2-.095),dy*(d/2-.085),h*.5)),.038,h,Z,10)
        for j in range(levels+1):
            level = p+Z*(.039+j*(h-.078)/levels)
            b.box(G,level,(w,d,.078),.016,cut=.125)
            b.box(S,level,(w+.024,d+.025,.036),cut=.132)
            if j>0:
                b.box(E,level-Z*.049,(w-.2,d-.169,.023),style="mint",cut=.12)
            if j<levels:
                for sign in (-1,1):
                    plant(b,level+X*w*.187*sign+Z*.064,min(w*.215,h/levels*.376),20)
                    if levels==3:
                        plant(b,level+X*w*.28*sign+Y*.4+Z*.04,.211,13)
        if levels==3:
            b.box(G,(x,y,.31),(w-.24,d-.13,.62),.045,style="panel")
    b.box(S,(-5,-5.545,1.006),(.838,.65,.076),.012)

def build():
    greenhouse()
    rack = Batch(PROP,"T45_Bromo",(1.04,-5.94,.6))
    p = rack.pivot
    rack.box(G,p+Z*.9,(1.194,1.123,1.8),.052,style="panel")
    for sign in (-1,1):
        rack.box(S,p+X*.558*sign+Z*.9+Y*.568,(.062,.065,1.707),.012)
    for j in range(9):
        a = p+Y*.572+Z*(.171+.176*j)
        rack.box(S if j%3==1 else G,a,(1.035,.072,.165),style="panel",cut=.021)
        rack.box(R,a+Y*.046,(.776,.025,.121))
        for k in range(3):
            rack.box(S,a+V((.083,.064,.029*(k-1))),(.442,.014,.009))
        rack.box(E,a+V((-.32,.07,0)),(.079,.019,.023),style="mint" if j%4 else None)
    rack.box(I,p+V((0,.581,1.698)),(.58,.034,.077),style=4)
    for i in range(4):
        if i:
            rack.link((1.285*i,0,0))
        collider("Rack",p+V((1.285*i,0,.9)),(1.194,1.123,1.8))
    node = Batch(ACT,"Prop_ElecNode",(4.2,-5.3,1.6))
    node.box(G,(4.2,-5.18,1.438),(.635,.346,.324),.032,style="panel",col="Contact")
    node.box(O,(4.2,-4.991,1.441),(.347,.066,.217),.014)
    for i in (-1,1):
        node.cyl(G,(4.2+i*.092,-4.95,1.439),.068,.045,Y,16)
        node.cyl(S,(4.2+i*.092,-4.914,1.439),.043,.049,Y,16)
        node.cyl(E,(4.2+i*.092,-4.887,1.439),.023,.007,Y,12)
        node.pipe(R,[(4.2+i*.15,-5.158,1.334),(4.2+i*.227,-5.19,1.07),
                     (4.478+i*.32,-5.224,.872),(4.794+i*.278,-5.41,1.03)],.023)
    cargo()

def cargo():
    b = Batch(PROP,"T46_Cargo")
    for j in range(9):
        x = -9.7+j*2.4
        y = 2.4 if j%2 else -2.4
        b.box(I,(x,y,11.458),(2.23,.943,.91),.086,style="panel",cut=.185,col="Bundle")
        for k in (-.846,-.39,0,.39,.846):
            b.box(R,(x+k,y,11.46),(.068,.961,.945),cut=.026)
        for dy in (-.256,.256):
            b.box(G,(x,y+dy,10.989),(2.26,.048,.045))
    b.box(D,(-4,0,11.622),(1.693,1.62,.72),.058,style="panel",col="Cargo")
    for j in range(7):
        b.box(R,(-4+.25*(j-3),0,11.224),(.041,1.651,.027))
        b.box(R,(-4,.244*(j-3),11.215),(1.762,.041,.03))
    for x,z in ((-10,6),(-6,6.3),(-3,6.18),(3,6),(6.4,6.22),(9,6.26)):
        b.box(I,(x,-6.58,z),(1.862,.717,1.25),.066,style="panel",col="Stow")
        for i in (-.61,0,.61):
            b.box(R,(x+i,-6.569,z),(.061,.777,1.302))
        for dz in (-.36,.36):
            b.box(G,(x,-6.174,z+dz),(1.87,.046,.04))
    for x in (-1,3,7):
        b.box(D,(x,-6.838,3.53),(1.643,.191,.87),.044,style="panel")
        b.box(S,(x,-6.701,3.53),(.308,.11,.077))
    for x in (8.917,9.991,11.065):
        b.box(I,(x,-4.398,1.454),(.987,.698,1.465),.04,style="panel",col="Stow")
        b.box(G,(x,-4.03,1.81),(.28,.052,.087))
        b.box(D,(x,-4.009,1.811),(.22,.041,.044))
