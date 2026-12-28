"""Build the playable fitting of Terminus. Station axes X=longitudinal, Y=window, Z=up.
The original Blender study and its reusable modules remain untouched.
"""
import sys, struct
from pathlib import Path
base=Path(__file__).resolve().parent
sys.path.insert(0,str(base))
sys.dont_write_bytecode=True
from lib import structure, airlock, living, dressing, exterior_venus, garden
from lib.kit import *
bpy.ops.wm.read_factory_settings(use_empty=True)
for group in (STRUCT,BAY,WALK,STICK,DRY,RF,ACT,PROP,VENT,EXT,H,LIGHT,COL,REF,ZONE):
    sets[group]=bpy.context.scene.collection
for key,(name,*_) in materials.palette.items():materials.mats[key]=bpy.data.materials.new(name)

# Reuse the bulkhead, dock tender, pressure hatch and service machinery.
structure.build()
dressing.build()
exterior_venus.build()
airlock.suitports()
batches[:]=[b for b in batches if any(k in b.name for k in
   ('Hull_Caps','Caps_Service','EVA_Ports','Dock_Tender','Port_Trunk'))]
b=Batch(STRUCT,'Intake')
airlock.hatch(b,-12,1)
b.cyl(D,(-12,0,1.54),1.2,.15,X,48)
b.ring(I,(-11.89,0,1.54),.52,.34,.11,X,40)
b.cyl(G,(-11.79,0,1.54),.34,.13,X,36)
b.cyl(E,(-11.72,0,1.54),.24,.03,X,32)
for side in (-1,1):
    for z in (4,8):
        x=side*10.65
        b=Batch(WALK,f'Docking_{side}_{z}')
        b.box(G,(x,0,z-.108),(1.55,10,.216),.028)
        for y in range(-4,5):
            b.box(S,(x,y,z-.03),(1.54,.99,.06),.012,style='panel')
            b.cyl(S,(x-side*.73,y,z+.46),.023,.92)
            b.box(I,(x-side*.77,y,z-.14),(.095,.985,.203),.01,style='panel')
            if y%2==0:b.box(E,(x-side*.78,y,z-.255),(.06,.73,.032),style="white")
        for h in (.45,.94):b.cyl(D if h>.8 else S,(x-side*.73,0,z+h),.028,9.35,Y)
        b.box(D,(side*11.63,0,z+1.13),(.14,1.97,2.26),.057,style="panel")
        b.ring(G,(side*11.549,0,z+1.52),.382,.284,.125,X,32)
        b.cyl(S,(side*11.552,0,z+1.52),.29,.1,X,32)
        b.box(E,(side*11.54,0,z+2.37),(.12,.74,.046),style="mint")
        for j in (-1,1):
            for y in (1.45,2.39,3.33):
                b.box(G,(side*11.432,j*y,z+.427),(.65,.91,.854),.04,style="panel")
                for h in (.2,.48,.72):
                    b.box(I,(side*11.112,j*y,z+h),(.083,.88,.206),.013,style="panel")
                    b.box(S,(side*11.05,j*y,z+h),(.05,.35,.033))
                if y==1.45 or (y==3.33 and side*j<0):
                    b.box(G,(side*11.24,j*y,z+1.29),(.084,.89,.57),.035)
                    b.box(E,(side*11.19,j*y,z+1.29),(.026,.81,.47),style="display")
# Touchable deck panels with etched perimeter, flush service plates and fasteners at glue scale.
for zone in range(6):
    x=zone*4-10
    b=Batch(STICK,'Floor'+str(zone))
    b.box(G,(x,0,-.052),(4,14,.09))
    for j in range(-7,7):
        for i in range(-2,2):
            p=V((x+i+.5,j+.5,-.012))
            b.box(I if j not in [-3,2] else S,p,(.996,.996,.024),.002,cut=.015,style='panel')
            for dx,dy in ((.46,.46),(-.46,-.46)):
                b.cyl(G,p+V((dx,dy,.012)),.012,.0016,Z,8)
                b.cyl(S,p+V((dx,dy,.013)),.0074,.0012,Z,6)
            if j in (-3,2):
                b.box(G,p+Z*.012,(.68,.134,.002),cut=.019)
                for l in range(12): b.box(S,p+V((l*.054-.298,0,.014)),(.026,.128,.002))
    for s in (-1,1):
        b.box(G,(x,1.23*s,.0004),(3.999,.11,.0008))
        b.box(S,(x,1.23*s,.001),(3.999,.074,.001))
        for t in (-1.875,1.875):
            b.box(O,(x+t,1.23*s,.002),(.16,.106,.002))
    # Three inhabited heights. Curved cable trunks, equipment racks and alternating bay lights.
    b=Batch(STRUCT,'Hull'+str(zone))
    for j in range(-3,4):
        b.box(I,(x,2*j,12.062),(3.98,1.977,.125),.034,style="panel")
    for s in (-1,1):
        for z in range(1,12,2):
            if s==1 and z in (3,5,7) and zone not in (0,5):continue
            width=3 if s==1 and z in (3,5,7) else 4
            b.box(I,(x+(.5*(1 if x>0 else -1) if width==3 else 0),s*7.061,z),(width-.015,.122,1.99),.02,style='panel')
        for z in [4,8]:
            if s==1 and z==8 and zone not in (0,5):continue
            if s==-1 and z==8 and zone==1: continue
            # Leave clear space for the lift.
            extent=2.2 if z==4 else 1.6
            y=s*(7-extent*.5)
            b.box(G,(x,y,z-.085),(4,extent,.164))
            for k in range(-2,2):
                b.box(S,(x+k+.5,y,z-.018),(.997,extent,.036),.005,style='panel')
                b.box(I,(x+k+.5,s*(7-extent),z-.09),(.98,.083,.172),.011,style='panel')
                b.box(D,(x+k+.5,s*(7-extent-.043),z-.081),(.26,.018,.037))
                if k%2==0:b.box(E,(x+k+.5,s*(7-extent+.06),z-.175),(.72,.101,.024),style="white")
            for t in (-1.94,.02,1.94):
                b.cyl(G,(x+t,s*(7-extent+.09),z+.47),.028,.94)
                b.cyl(S,(x+t,s*(7-extent+.09),z+.15),.043,.3)
            for h in (.39,.94):
                b.cyl(S if h<.9 else D,(x,s*(7-extent+.09),z+h),.024,4,X,12)
        for i in range(3):
            b.cyl([G,D,S][i],(x,s*(.92+i*.31),11.72),.099,4,X,16)
            for dx in (-1.8,0,1.8):
                b.cyl(S if i!=2 else G,(x+dx,s*(.92+i*.31),11.72),.117,.11,X)
            b.box(I,(x,s*(6.7-.6*i),11.1+.3*i), (3.98,.597,1.8-.6*i),.031,style='panel')
        for t in (-1.55,1.55):
            b.beam(G,(x+t,s*6.9,8.94),(x+t,s*4.04,11.8),.177)
            b.beam(S,(x+t,s*6.9,8.91),(x+t,s*4.02,11.77),.083)
        b.box(G,(x,3.5*s,11.86),(3.24,.57,.26),.061,style='panel')
        b.box(E,(x,3.5*s,11.719),(3,.34,.026),style='white')
        for j in range(-5,6): b.box(S,(x+j*.28,3.5*s,11.69),(.031,.49,.04))
        b.cyl(D,(x,s*2.7,10.72),.149,4,X)
        for j in (-1.72,0,1.72):
            b.cyl(G,(x+j,s*2.7,10.72),.18,.16,X)
            b.cyl(S,(x+j,s*2.7,11.4),.043,1.13)
        # Deck service drops are hung from cantilever brackets.
        b.cyl(G,(x-1.52,s*4.732,3.569),.076,.751)
        b.beam(S,(x-1.52,s*4.73,3.9),(x-1.52,s*3.243,3.23),.074)
        b.box(G,(x-1.52,s*4.73,3.88),(.31,.35,.12),.03,style='panel')
        b.cyl(G,(x-1.52,s*3.72,3.21),.096,2.16,Y)
        b.cyl(S,(x-1.52,s*2.69,2.7),.066,1.05)
        for h in (2.21,3.13):b.cyl(D,(x-1.52,s*2.69,h),.078,.15)
        b.cyl(E,(x-1.52,s*2.69,2.12),.069,.035,Z)
    # The crescent of the main observatory stays open towards Venus.
    if zone not in (0,5):
        for z in (1.01,8.96):
            for j,m in enumerate((G,S,D)):
                b.cyl(m,(x,6.91-.125*j,z),.166-j*.041,4.03,X)
    if zone in (0,5):
        for z in (1.01,8.96):
            b.cyl(G,(9*(1 if x>0 else -1),6.91,z),.165,1,X)
        b.cyl(G,(9*(1 if x>0 else -1),6.96,5),.13,8)
    if zone not in (0,1):
        for j in range(-2,2):
            living.desk(b,x+j+.5,-6.42,4.87,.992)
            if j in (-2,1):living.screen(b,x+j+.5,-6.61,5.31,w=.85)
            for h in (8.46,9.34):
                b.box(I if j%2 else D,(x+j+.5,-6.429,h),(.957,.924,.839),.072,style='panel')
                for dx in (-.288,.288):
                    b.box(R,(x+j+.5+dx,-5.941,h),(.055,.052,.827))
                b.box(G,(x+j+.5,-5.932,h),(.31,.051,.15))
                b.box(E,(x+j+.5,-5.899,h),(.16,.01,.018),style='gold')
# Hydroponics in three sizes, including the two refuges beside the sample lift.
for n,(x,y,z) in enumerate([(-10.6,.99,0),(-8,-5.9,4),(-7.62,-6,8.5),(-1.96,-4.6,0),
    (3.08,5.85,0),(-4,5.95,0),(6.1,-4.68,0),(7.74,-4.68,0),(9.38,-4.68,0),
    (0,-5.85,4),(7,-5.85,4),(8,6.4,0)]):
    b=Batch(PROP,"Grow"+str(n))
    p=V((x,y,z))
    for dx in (-.401,.401):
        for dy in (-.258,.258):
            b.cyl(G,p+V((dx,dy,.7)),.027,1.4)
            b.cyl(S,p+V((dx,dy,.7)),.033,.26)
    for j in range(3):
        q=p+Z*(.067+j*.632)
        b.box(I,q,(.91,.61,.13),.022,style='panel',cut=.075)
        b.box(G,q+Z*.007,(.922,.62,.057),cut=.08)
        if j:b.box(E,q-Z*.069,(.73,.47,.021),style='mint')
        if j<2:
            for sign in (-1,1):
                at=q+X*.197*sign+Z*.106
                b.cyl(C,at,.166,.087,Z,14,.017)
                garden.plant(b,at+Z*.04,.197,25)
                garden.plant(b,at+Y*.125,.096,12)
                garden.plant(b,at-Y*.12,.106,14)
    b.box(E,p+V((-.456,0,.694)),(.014,.18,.032),style='mint')
garden.jar("Prop_Herb",-7.98,-3.66,0,.118)
garden.jar("Prop_Basil",-7.54,3.98,0,.118)
# Sleeping bays with latches, umbilicals, pressure indicator and porthole.
b=Batch(PROP,'Cabins')
for i in range(3):
    x=-5.4+i*1.1
    b.box(G,(x,-5.76,1.08),(1.086,2.4,2.16),.09,cut=.18,style="panel")
    b.box(I,(x,-4.62,1.08),(1.02,.145,2.07),.026,style="panel")
    b.box(D,(x,-4.54,1.76),(.966,.038,.188),.012)
    b.ring(G,(x,-4.53,1.345),.309,.227,.074,Y,32)
    b.ring(S,(x,-4.493,1.345),.256,.214,.055,Y,32)
    b.cyl(R,(x,-4.53,1.345),.219,.044,Y,32)
    b.box(E,(x,-4.513,1.77),(.41,.022,.032),style='gold')
    b.box(G,(x,-4.54,.339),(.693,.045,.386),.012)
    for j in range(6):b.box(S,(x,-4.51,.206+.052*j),(.664,.026,.016))
    b.pipe(D,[(x-.25,-4.537,.788),(x-.25,-4.443,.788),(x+.25,-4.443,.788),(x+.25,-4.537,.788)],.023)
    b.box(G,(x,-4.53,.962),(.45,.034,.099),style=5+i)
    b.box(I,(x,-5.74,2.48),(.983,1.98,.612),.06,style="panel")
    for j in (-1,1):b.box(R,(x+.32*j,-5.74,2.48),(.062,1.998,.64))
# Dining, consoles, supplies.
b=Batch(PROP,'Living')
for j in range(3):
    x=1.75+j*1.55
    living.desk(b,x,-5.92,.902,1.23)
    living.screen(b,x,-6.119,1.379,w=.97)
    living.photo(b,x+.442,-5.756,.906)
    b.box(G,(x,-5.68,.92),(.58,.24,.032),.009,style="panel")
    living.desk(b,x,-6.52,2.285,1.366)
for j in range(3):
    x=6.35+j*1.64
    b.box(R,(x,-6.3,1),(1.058,.86,2),.06)
    for i in range(7):
        h=.157+i*.28
        b.box(S,(x,-5.855,h),(.94,.076,.25),.013,style="panel")
        for dx in (-.37,.37):
            b.cyl(G,(x+dx,-5.802,h),.08,.065,Y,16)
            b.ring(I,(x+dx,-5.771,h),.072,.062,.016,Y)
        for k in range(5):
            b.box(G,(x,-5.809,h-.072+.037*k),(.46,.02,.017))
        b.box(E,(x+.255,-5.804,h),(.024,.026,.037),style='gold')
    b.box(D,(x,-6.31,2.21),(1.014,.68,.35),.041,style='panel')
for x,y,z in ((-.7,-4,.76),(-.7,-6.32,.911)):
    for i in (-1,0,1):
        p=V((x+.21*i,y,z))
        b.cyl(S,p+Z*.069,.05,.138,Z,20,.009)
        b.cyl(G,p+Z*.072,.051,.064)
        b.cyl(D,p+Z*.14,.054,.021)
        b.box(I,p+V((0,.052,.081)),(.035,.003,.035))
    for i in range(4): b.box(I if i%2 else D,(x+.291+.023*i,y+.107,z+.009+.003*i),(.095,.063,.003))
# Gym and sensory cabinet.
b=Batch(PROP,'Sports')
for dx in (-1,1):
    x=-6+dx*.633
    b.box(G,(x,4.95,.208),(.1,2.306,.236),.025,style="panel")
    b.box(D,(x,4.95,.327),(.069,1.96,.018))
    for y in [3.89,6.01]:
        b.cyl(S,(x,y,.208),.083,.144,X)
        b.cyl(G,(x,y,.208),.049,.167,X,8)
    b.pipe(S,[(x,5.92,.29),(x,5.734,1.16),(x,5.364,1.33),(x,4.68,1.33)],.042,12)
    b.cyl(R,(x,4.89,1.33),.048,.527,Y)
    b.pipe(D,[(x,5.93,.304),(x,5.93,2.3),(x,5.6,2.63),(x,4.092,2.63),(x,3.882,2.28),(x,3.882,.35)],.024)
b.box(G,(-6,5.81,1.43),(1.032,.127,.481),.021,style="panel")
b.box(E,(-6,5.74,1.43),(.704,.034,.36),style="display")
b.box(S,(-4,5.33,.61),(1.2,1.07,1.22),.041,style="panel")
for h in (.19,.49,.727,1.072):
    b.box(I,(-4,4.793,h),(1.114,.051,.192 if h!=.727 else .132),.011,style='panel')
    b.box(G,(-4,4.76,h),(.31,.043,.067))
    b.box(D,(-4,4.733,h),(.25,.022,.016))
b.box(R,(-4,4.793,.89),(1.061,.025,.123))
# Rear observation lab and intake chiller, including recessed expansion seals at floor height.
b=Batch(PROP,'LabB')
for i in range(4):
    x=5.895+i*1.738
    b.box(I,(x,3,1.592),(1.739,.165,3.18),.02,style='panel')
    for y in (2.91,3.09):
        b.box(G,(x,y,1.62),(1.544,.04,1.106),.014)
        b.box(E,(x,y+(.03 if y>3 else -.03),1.62),(1.194,.028,.69),style='display')
        b.box(D,(x,y,.29),(1.731,.022,.134))
    for j in range(6):b.box(S,(x,2.883,2.426+j*.066),(1.266,.064,.025))
for y in (3.68,6.32):
    b.box(I,(5,y,1.58),(.17,1.36,3.16),.02,style='panel')
    b.box(G,(4.9,y,1.55),(.08,.65,.855),.012)
    b.box(E,(4.848,y,1.62),(.04,.548,.63),style="display")
    for j in range(5):b.box(S,(4.882,y,.358+.071*j),(.091,.85,.027))
    b.box(D,(4.913,y,2.749),(.044,1.359,.494))
for x,y,w,h in [(-10.1,-1.8,1.2,1.2),(5,5,1.29,2.4)]:
    for s in (-1,1):
        b.box(G,(x-.097,y+s*(w/2+.034),h*.5),(.087,.136,h),.014)
        b.cyl(S,(x-.147,y+s*(w/2+.039),h*.5),.035,h)
        b.box(E,(x-.192,y+s*(w/2+.039),.162),(.023,.057,.22),style='mint')
        b.box(I,(x-.138,y+s*(w/2+.044),.467),(.144,.167,.141),.023)
    b.box(G,(x-.122,y,h),(.208,w+.232,.098),.015)
for z in (.357,.831):
    b.box(I,(-10.174,-1.8,z),(.052,1.16,.427),.009,style="panel")
    for s in (-1,1):
        b.cyl(D,(-10.203,-1.8+s*.482,z),.041,.025,X,12)
b.box(G,(-10.202,-1.8,.832),(.047,.68,.39),.013)
b.box(E,(-10.233,-1.8,.831),(.024,.602,.336),style="display")
for j in range(5): b.box(S,(-10.208,-1.8,.164+.031*j),(.032,.671,.017))
# R-12 and its matched culture. Both retain the clickable observation volume.
for i,(x,y,z) in enumerate([(8,5,.36),(-7,-4.6,8.5)]):
    b=Batch(PROP,'Chamber'+str(i))
    p=V((x,y,z))
    for dz in (.063,.518):
        b.cyl(G,p+Z*dz,.283,.112,Z,32,.019)
        b.cyl(I,p+Z*dz,.291,.052,Z,32)
        b.ring(D,p+Z*(dz+.034),.293,.28,.018,Z,32)
    for dx,dy in circle(6):
        if abs(dy)<.1:continue
        b.cyl(S,p+V((dx*.245,dy*.245,.278)),.016,.412)
    for j in range(4):
        b.ring(S,p+Z*(.58+j*.028),.183,.149,.017,Z,32)
    b.box(G,p+V((0,-.387,.436)),(.324,.174,.864),.036,style='panel')
    b.box(E,p+V((0,-.29,.734)),(.248,.041,.16),style='display')
    b.cyl(E,p+Z*.133,.218,.019,Z,32)
    b.cyl(G,p+Z*.586,.14,.101,Z,32,.014)
    for s in (-1,1):
        b.pipe(D,[p+Z*.645,p+Z*.687,p+Y*.32*s+Z*.687,p+Y*.32*s+Z*.112],.019)
b=Batch(PROP,'Instruments')
for x,y in [(-7,-4.9)]:
    living.desk(b,x,y,.999,.96)
    living.screen(b,x,y-.17,1.372,w=.87)
for i in range(7):
    b.box(S,(-8.9,-5.5,.66+i*1.14),(.3,.595,1.081),.017,style='panel')
    b.box(D,(-8.729,-5.5,.66+i*1.14),(.071,.412,.102))
for sign in (-1,1):
    b.cyl(S,(-9.012,-4.23+sign*.643,4.284),.061,8.57)
    b.cyl(G,(-9.046,-4.23+sign*.643,4.284),.083,8.52)
for k in range(8):
    b.box(G,(-9.1,-4.23,k+.491),(.115,1.45,.095))
    b.box(E,(-9.023,-4.23,k+.491),(.055,.36,.036),style='mint')
# Transfer beacon under the bridge, storage bins and lateral inspection lights.
b=Batch(PROP,'Transit')
for i in range(-4,5):
    b.box(I,(1.2,i,3.941),(1.38,.989,.14),.018,style="panel")
    for s in (-1,1):
        b.box(G,(1.2+s*.602,i,3.84),(.18,.994,.082),.015)
        b.box(E,(1.2+s*.602,i,3.794),(.058,.667,.023),style='white')
        b.cyl(S,(1.2+s*.59,i,4.445),.021,.89)
for s in [-1,1]:b.cyl(D,(1.2+s*.59,0,4.904),.031,9.48,Y)
for i in range(3):
    x=9.36+i*.9
    b.box(I,(x,6.14,.42),(.835,.924,.84),.052,style="panel")
    for j in (-1,1):
        b.box(R,(x+j*.24,6.14,.422),(.071,.952,.855))
    b.box(D,(x,5.648,.455),(.374,.057,.135),style=2)
# Second pressure skin behind the corners and cabinets. The outer tender stays in sunlight.
b=Batch(STRUCT,'CapLiner')
for side in (-1,1):
    b.box(G,(12.16*side,0,6),(.15,14.3,12.3))
    for dy in (-1,1):
        for z in [.73,2.18,10.05,11.4]:
            b.box(I,(11.968*side,5.55*dy,z),(.092,3.08,1.452),style='panel')
            b.box(S,(11.91*side,5.55*dy,z+.61),(.108,3,.043))
    for i in range(4):
        b.box(I,(10.5*side,6.99,2+i*2),(3.02,.122,1.979),style='panel')
# Wrap the low frost cabinet in visible pipework so the lit gasket reads from the launch.
b=Batch(PROP,'Chiller')
for s in (-1,1):
    y=-1.8+s*.722
    b.box(S,(-9.5,y,.598),(1.337,.043,1.199),.009,style='panel')
    for z in [.099,1.091]:
        b.box(G,(-9.5,y+.023*s,z),(1.326,.038,.164),.011)
        b.box(D,(-9.5,y+.046*s,z),(1.248,.015,.084))
    for j in range(11):
        b.box(G,(-9.61,y+.034*s,.298+.044*j),(.642,.031,.023))
    for x in [-9.041,-10.02]:
        b.pipe(S,[(x,y,.058),(x,y+.083*s,.16),(x,y+.083*s,.984),(x,y,1.12)],.033,12)
        b.cyl(O,(x,y+.083*s,.295),.046,.1)
        b.cyl(G,(x,y+.083*s,.764),.043,.157)
    b.box(E,(-9.55,y+.034*s,.867),(.494,.022,.039),style='mint')
    for x in [-9.105,-9.914]:
        for z in [.099,.899]:b.cyl(S,(x,y+.064*s,z),.026,.026,Y,8)
for x in [-9.22,-9.78]:
    b.box(R,(x,-1.8,1.281),(.118,1.394,.046))
    b.box(G,(x,-1.09,1.302),(.168,.046,.079))
for i in range(8):
    b.box(S,(-9.919+i*.111,-1.802,.003),(.041,.827,.006),cut=.009)
# Inspection seal, foot-level gauge and a cylinder with three illuminated roots.
b=Batch(PROP,'BioScope')
b.box(I,(8,5,.177),(1.169,1.169,.352),.028,style='panel')
for h in [.037,.333]:
    b.box(G,(8,5,h),(1.18,1.18,.039),cut=.07)
b.box(G,(7.4,5,.189),(.038,.438,.18),.01)
b.box(E,(7.379,5,.189),(.009,.376,.149),style='display')
for s in [-1,1]:
    b.cyl(D,(7.411,5+s*.433,.185),.047,.106,X,16)
    b.box(S,(8,5+s*.497,.357),(.97,.065,.032))
    for dz in [.091,.187,.276]:
        b.box(G,(8,5+s*.59,dz),(.93,.012,.018))
for x in [5.89,7.55,9.21,10.87]:
    b.box(I,(x,5,3.184),(1.642,3.86,.078),style="panel")
    b.box(G,(x,5,3.119),(.57,2.073,.105),.021)
    b.box(E,(x,5,3.059),(.366,1.941,.024),style="white")
# Sorting station, with a bottle return at crew height and a second opening at glue height.
b=Batch(PROP,'Reclaimer')
b.box(I,(2,5.85,.51),(1.012,.701,1.04),.058,style="panel")
for h in [.09,.75]:
    b.box(G,(2,5.475,h),(.78,.095,.154 if h<.2 else .374),.021,style="panel")
    b.box(R,(2,5.417,h),(.604,.029,.087 if h<.2 else .216))
    b.box(E,(2,5.408,h+.052 if h<.2 else h+.124),(.422,.024,.021),style='mint')
# Grounded laboratory slide and paired analog pressure gauges
b=Batch(PROP,'Comparator')
for s in [-1,1]:
    x=-7+s*.536
    b.box(S,(x,-3.55,.029),(.046,1.058,.058),.009)
    b.box(G,(x,-3.55,.054),(.02,.976,.013))
    b.cyl(S,(-7,-3.55+s*.411,.032),.021,.921,X)
b.box(D,(-7,-3.963,.122),(.84,.047,.233),.011)
for j in range(4):
    b.cyl(S,(-7.29+j*.193,-3.921,.146),.071,.061,Y)
    b.cyl(R,(-7.29+j*.193,-3.887,.146),.054,.012,Y)
b=Batch(PROP,'EVA_Store')
for j in range(7):
    b.box(S,(10.557,-2.8,.154+j*.275),(.079,.973,.245),.012,style="panel")
    b.box(G,(10.514,-2.8,.155+j*.275),(.014,.47,.049))
    b.box(E,(10.488,-2.486,.155+j*.275),(.013,.076,.022),style='gold')
# Overhead ecology breaks the rows of identical terminals.
for i,x in enumerate([-2.55,1.47,5.45,8.54]):
    b=Batch(PROP,'Nursery'+str(i))
    for z in (4.92,5.62,6.32):
        b.box(G,(x,-6.24,z),(1.717,.782,.102),.019,style='panel')
        b.box(E,(x,-6.24,z-.058),(1.448,.531,.026),style='mint')
        if z<6:
            for k in range(-1,2):
                garden.plant(b,V((x+k*.481,-6.203,z+.075)),.295,27)
    for dx in (-.83,.83):
        b.cyl(D,(x+dx,-5.87,5.579),.033,1.45)
# Moving pieces share their pivots with their Unity colliders.
b=Batch(PROP,'SM_PulseDrawer')
b.box(S,(-4,5.22,.887),(1,1.10,.078),.008,style="panel",cut=.018)
b.box(R,(-4,5.22,.929),(.934,1.021,.006),cut=.043)
b.box(D,(-4,4.669,.89),(.953,.027,.073),.006)
b.box(G,(-4,4.651,.884),(.237,.035,.048),.008)
b.box(E,(-4,4.631,.884),(.169,.006,.017),style='mint')
for k in (-1,1):
    for y in [4.726,5.691]:
        b.cyl(S,(-4+.439*k,y,.933),.013,.005,Z,8)
    b.box(G,(-4+.485*k,5.223,.909),(.028,1.065,.038),.004)
    b.box(O,(-4+.336*k,4.96,.933),(.018,.486,.003))
    for i in range(3):
        y=5.341+.085*i
        b.box(G,(-4+.202*k,y,.938),(.376,.059,.012),.005)
        b.cyl(I,(-4+.202*k,y,.953),.02,.322,X,16)
        b.cyl(D,(-4+.086*k,y,.953),.021,.043,X,16)
for i in range(22):
    b.box(I,(-4.282+i*.026,4.768,.933),(.004,.045 if i%5==0 else .018,.002))
b.ring(E,(-4,5,.933),.118,.113,.002,Z,48)
b=Batch(PROP,'SM_PulseForceps')
for s in (-1,1):
    x=-4+.037*s
    b.box(I,(x,5,.953),(.024,.166,.036),.005,style='panel')
    b.box(S,(x,5,.973),(.019,.129,.009),.003)
    b.cyl(G,(x,4.938,.973),.012,.009)
    b.cyl(E,(x,4.938,.979),.009,.005)
    b.cyl(D,(x,5.058,.966),.012,.041)
    b.pipe(S,[(x,5.071,.961),(-4+.026*s,5.105,.963),(-4+.015*s,5.105,.966)],.007,10)
b.cyl(G,(-4,5.02,.968),.031,.062,X,20)
b.cyl(E,(-4,5.02,.968),.032,.036,X,20)
b=Batch(PROP,'SM_GasVial')
p=V((-9.62,-1.8,.046))
b.cyl(I,p,.043,.138,Y,28,.009)
b.cyl(E,p,.044,.081,Y,28)
for s in (-1,1):
    b.cyl(G,p+Y*.065*s,.046,.021,Y,24,.004)
    b.cyl(S,p+Y*.08*s,.022,.022,Y,24)
    b.cyl(D,p+Y*.093*s,.014,.011,Y,12)
b.ring(S,p,.047,.04,.014,Y,28)
b=Batch(PROP,'SM_HaldenCar')
p=V((-8.52,-4.23,.045))
b.box(G,p,(.87,1.18,.088),.009,style="panel")
b.box(S,p+Z*.041,(.789,1.085,.008),style='panel',cut=.043)
b.ring(D,p+Z*.046,.292,.266,.002,Z,48)
b.ring(E,p+Z*.046,.245,.239,.002,Z,48)
for s in (-1,1):
    b.box(O,p+Y*.571*s+Z*.042,(.833,.039,.006))
    b.box(D,p+X*.42*s+Z*.044,(.029,1.083,.006))
    for k in range(6):
        b.box(R,p+X*(k*.101-.257)+Y*.408*s+Z*.046,(.048,.186,.003),cut=.011)
    b.box(G,p-X*.446+Y*.513*s+Z*.068,(.079,.149,.219),.011)
    b.cyl(D,p-X*.426+Y*.513*s+Z*.159,.046,.096,X)
    b.cyl(E,p-X*.371+Y*.513*s+Z*.159,.026,.019,X)
b=Batch(PROP,'SM_SterileLeaf')
b.box(I,(5,5,1.214),(.149,1.276,2.372),.014,style='panel')
for s in (-1,1):
    x=5+.08*s
    b.box(D,(x,5,1.96),(.019,1.25,.25))
    for h in (.086,.496,2.29):
        b.box(G,(x,5,h),(.02,1.24,.078),.006,style='panel')
        for j in range(8):
            b.cyl(S,(x+.014*s,4.483+j*.148,h),.016,.014,X,8)
    for j in range(7):
        b.box(S,(x,5,.193+j*.039),(.031,.682,.024),.004)
    b.ring(G,(x,5,1.399),.274,.213,.061,X,36)
    b.cyl(R,(x,5,1.399),.218,.048,X,36)
    b.ring(S,(x+.034*s,5,1.399),.244,.213,.012,X,36)
    b.box(E,(x+.027*s,5,.579),(.025,.46,.034),style='mint')
b=Batch(PROP,'UpperLanding')
for j in range(3):
    for k in range(3):
        b.box(S,(-7.574+j*1.025,-6.411+k*1.166,8.474),(1.023,1.164,.051),.003,style="panel")
    b.box(G,(-7.574+j*1.025,-3.512,8.426),(1.024,.038,.16))
    b.box(O,(-7.574+j*1.025,-3.57,8.499),(1.015,.09,.002))
for h in (.087,.254,.414):
    b.box(S,(-6.98,-5.275,8.5+h),(2.972,.089,.119),.016,style='panel')
for x in (-6,-8):
    b.cyl(D,(x,-5.219,8.955),.053,.831)
    b.cyl(G,(x,-5.219,8.955),.068,.26)
    b.cyl(E,(x,-5.219,9.061),.071,.028)
# The crew's carbon scrubber leaves a clear landing strip for Pip.
b=Batch(PROP,'Canopy')
for s in (-1,1):
    p=V((-2.74,.618*s,11.718))
    b.box(G,p,(1.72,.311,.149),.023,style='panel')
    b.box(S,p+Z*.057,(1.66,.319,.035),.007,style='panel')
    b.box(E,p-Z*.076,(1.42,.068,.013),style="mint")
    for j in (-.744,.744):
        b.cyl(D,p+X*j+Z*.142,.045,.27)
    for j in range(-4,5):
        garden.plant(b,p+X*j*.16+Z*.074,.106,16)
# Expose a neutral, indexed surface stream. Unity makes native Mesh assets from each module.
path=base/'export/TerminusInterior.bin'
path.parent.mkdir(exist_ok=True)
def write(fmt,*vals): out.write(struct.pack('<'+fmt,*vals))
with path.open('wb') as out:
    write('i',len(batches))
    for b in batches:
        mesh=b.build().data
        mesh.calc_loop_triangles()
        write('i',len(b.name));out.write(b.name.encode())
        texture=mesh.uv_layers[0].data
        ids={}
        groups={}
        for tris in mesh.loop_triangles:
            key=b.surfaces[tris.polygon_index][0]
            faces=groups.setdefault(key,[])
            for l in tris.loops:
                a=mesh.vertices[mesh.loops[l].vertex_index].co+b.pivot
                n=mesh.corner_normals[l].vector
                data=(a.y,a.z,a.x,n.y,n.z,n.x,*texture[l].uv)
                faces.append(ids.setdefault(data,len(ids)))
        write('ii',len(ids),len(groups))
        for data in ids: write('8f',*data)
        for key,indices in groups.items():
            write('Bi',ord(key),len(indices))
            write(str(len(indices))+'i',*indices)
        print('SECTION',b.name,len(mesh.loop_triangles))
print('INTERIOR',path.stat().st_size)
