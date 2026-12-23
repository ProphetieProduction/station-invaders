"""Habitation, reading pod, personal terminals and galley. Front faces +Y."""
from .kit import *
from . import guardian

def photo(b,x,y,z,w=.175):
    # A cut-paper group against a sunset. No source portraits.
    b.box(I,(x,y,z),(w,.006,w*.84))
    b.box(D,(x,y+.005,z+.007),(w*.88,.004,w*.63))
    for i in (-1,0,1):
        p = V((x+i*w*.22,y+.009,z+(0 if i else -.018)))
        b.cyl(G,p,w*.082,.006,Y,10)
        b.box(G,p-Z*w*.161,(w*.18,.006,w*.18))
    for i in (-1,1):
        b.box(S,(x+i*w*.455,y+.012,z+i*.019),(w*.32,.006,w*.207),q=rot(.17*i,3,'Y'))

def chair(b,x,y,z,photo_on=False,width=.68):
    b.box(G,(x,y,z+.18),(width+.085,.74,.36),.03,col="Seat")
    b.box(S,(x,y-.28,z+.74),(width+.065,.19,1.23),.044)
    for h,sz in ((.421,.107),(.692,.4),(1.041,.26),(1.275,.172)):
        if h==.421:
            b.box(D,(x,y+.067,z+h),(width,.61,sz),.035,cut=.085)
        else:
            b.box(D,(x,y-.139,z+h),(width,.177,sz),.047,cut=.058)
    for side in (-1,1):
        a = x+side*width*.51
        b.box(S,(a,y+.04,z+.515),(.105,.62,.275),.029)
        b.box(D,(a,y+.047,z+.66),(.114,.6,.068),.02)
        b.box(R,(x+side*width*.327,y-.038,z+.869),(.058,.02,.766))
        b.box(S,(x+side*width*.327,y-.019,z+.738),(.066,.021,.081))
        b.box(R,(x+side*width*.204,y+.073,z+.489),(width*.397,.102,.03),
              q=rot(.12*side,3,'Z'))
    b.box(S,(x,y+.076,z+.5),(.113,.099,.045),.009)
    b.box(G,(x,y+.083,z+.528),(.069,.075,.018))
    if photo_on:
        b.box(S,(x,y-.029,z+.905),(.363,.033,.276),.01,style="panel")
        photo(b,x,y-.009,z+.906,.214)

def screen(b,x,y,z,dark=False,w=.79):
    b.box(G,(x,y,z),(w,.085,.51),.023,style="panel",col="Monitor")
    b.box(S,(x,y+.048,z),(w-.053,.019,.46),cut=.019)
    if dark:
        b.box(R,(x,y+.06,z),(w-.08,.008,.43))
        Batch(RF,"SM_REFL_RF1",(x,y+.072,z)).box(A,(x,y+.073,z),(w-.076,.015,.43))
    else:
        b.box(E,(x,y+.065,z),(w-.081,.008,.414),style="display")
    b.box(E,(x+.31,y+.06,z-.238),(.046,.012,.009),style="mint")

def desk(b,x,y,z,w):
    b.box(G,(x,y,z-.397),(w-.095,.71,.791),.046,style="panel",col="Cabinet")
    b.box(S,(x,y,z-.042),(w,.92,.084),.014,style="panel",col="Desk")
    for side in (-1,1):
        xx = x+side*w*.243
        b.box(I,(xx,y+.358,z-.43),(w*.459,.051,.59),.015,style="panel")
        b.box(G,(xx,y+.4,z-.253),(.32,.044,.059))
        b.box(S,(xx,y+.426,z-.253),(.224,.019,.015))
        for v in (-.18,.18):
            b.cyl(G,(xx+v,y+.462,z-.041),.016,.009,Y,8)

def offices():
    b = Batch(PROP,"T23_Offices")
    for j,x in enumerate((-6.76,-5.51,-4.25,-3)):
        desk(b,x,-5.98,.94,1.23)
        b.box(S,(x,-6.058,1.262),(.16,.16,.654))
        screen(b,x,-5.83,1.445,j==3)
        b.box(G,(x,-5.644,.969),(.631,.204,.049),.011)
        for k in range(4):
            b.box(I,(x,-5.575-k*.041,.998),(.543,.023,.013))
        for i in (-1,1):
            b.pipe(R,[(x,-5.92,1.39),(x+i*.36,-6.12,1.19),
                      (x+i*.42,-5.95,.98),(x+i*.21,-5.79,.967)],.012,6)
        photo(b,x+.482,-5.724,1.072,.15)
    desk(b,-2,-5.77,4.56,2.4)
    screen(b,-2,-5.95,4.995)
    b.box(S,(-3,-5.858,1.685),(.842,.146,.03),.005,col="ScreenRim")
    b.box(S,(-2,-5.18,4.559),(1.19,.913,.082),.015,col="Post")
    for i,x in enumerate((-8.7,2.4,8.35)):
        chair(b,x,-5.96,4,width=.62+i*.078)
    for x in (-5.4,-2.6,3.4,7.6):
        desk(b,x,-6.045,8.76,2.07)
        screen(b,x,-6.12,9.13)
        screen(b,x+.79,-6.12,9.13,w=.72)

def living():
    b = Batch(PROP,"T12_Saloon")
    desk(b,-9.023,-5.908,.88,2.12)
    chair(b,-10.604,-5.68,.6,True,.784)
    chair(b,-7.57,-5.662,.6,width=.574)
    b.box(S,(-10.555,-6.407,2.26),(1.153,.15,.67),.024)
    Batch(RF,"SM_REFL_RF4",(-10.555,-6.316,2.26)).box(M,(-10.555,-6.309,2.26),(1.026,.033,.562),cut=.038)
    guardian.dock(b)
    for x in (-10.49,-8.68):
        b.box(G,(x,-6.221,2.801),(1.34,.45,.12),.022)
        b.box(E,(x,-6.147,2.73),(1.16,.157,.025),style="white")
    # Suspended reader, separate from the main corridor.
    b.box(S,(-7,-4.815,4.135),(1.452,1.178,.13),.032,col="Reading")
    chair(b,-7,-4.97,4.2)
    for dx in (-.627,.627):
        b.pipe(R,[(-7+dx,-4.34,4.11),(-7+dx,-5.24,7.78)],.023)
        b.pipe(R,[(-7+dx,-5.31,4.1),(-7+dx,-5.74,7.78)],.023)
        b.box(I,(-7+dx*.74,-4.53,4.81),(.216,.267,.032),q=rot(dx*.25,3,'Y'))
    guardian.orb()
    coffee()

def coffee():
    b = Batch(ACT,"Prop_CoffeeStation",(-8.8,-5.922,.88))
    x,y = -8.8,-5.92
    b.box(R,(x,y,.918),(.63,.52,.076),.019,style="panel",col="BrewerFoot")
    b.box(D,(x,y-.124,1.213),(.58,.254,.535),.055,style="panel",col="Brewer")
    b.box(S,(x,y+.042,1.425),(.602,.476,.154),.032,style="panel")
    b.box(G,(x,y+.29,1.43),(.501,.022,.086),.006)
    for i in range(4):
        b.cyl(O if i==0 else E,(x+.176-i*.07,y+.309,1.432),.019,.021,Y,12)
    b.cyl(S,(x,y+.2,1.306),.061,.095,Z,20,.008)
    b.cyl(G,(x,y+.2,1.238),.022,.066,Z,16)
    b.cyl(A,(x-.377,y,1.164),.116,.434,Z,20)
    b.cyl(C,(x-.377,y,1.074),.107,.236,Z,20)
    for h in (.947,1.394):
        b.cyl(S,(x-.377,y,h),.129,.046,Z,20,.008)
    b.box(S,(x,y+.26,1.073),(.501,.204,.054),.01,col="BrewerLip")
    for i in range(9):
        b.box(R,(x-.196+.049*i,y+.257,1.101),(.023,.16,.002))
    for side in (-1,1):
        b.box(S,(x+.22*side,y+.084,1.007),(.043,.083,.154))
    for x,y in ((-9.5,-5.538),(-8.43,-5.585)):
        b.cyl(I,(x,y,.936),.034,.112,Z,32,top=.043)
        b.cyl(D,(x,y,.934),.041,.042,Z,32,top=.044)
        b.cyl(R,(x,y,.993),.046,.014,Z,32,.003)
        b.ring(G,(x,y,1),.044,.039,.004,Z,32)
        b.cyl(C,(x,y+.032,1.001),.005,.002,Z,10)
    p = V((-9.759,-5.582,.88))
    mirror = Batch(RF,"SM_REFL_RF2",p)
    mirror.lathe(M,p,[(.035,0),(.039,.003),(.039,.148),(.037,.151),(.035,.147),(.035,.012)],48)
    for h in (.009,.137,.143):
        b.ring(S,p+Z*h,.0396,.038,.002,Z,40)
    b.cyl(C,p+Z*.131,.0348,.004,Z,32)
    b.cyl(C,(-9.061,-5.596,1.145),.012,.022,Z,12)
    puddle = Batch(ACT,"Prop_CoffeePuddle",(-9.31,-5.564,.88))
    for dx,dy,sz in ((0,0,.041),(.035,.014,.024),(-.05,-.027,.009),(.065,.035,.006)):
        puddle.ball(C,puddle.pivot+V((dx,dy,.0017)),(sz,sz*.69,.0019),14,4)
