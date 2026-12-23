"""Octagonal pressure hull. Service pockets behind the lower port-side chine."""
from .kit import *

def build():
    floor = Batch(STICK,"Hull_Deck")
    roof = Batch(STRUCT,"Hull_Crown")
    port_arch = Batch(STRUCT,"Hull_PortArch")
    back = Batch(BAY,"Hull_Port")
    front = Batch(BAY,"Hull_Starboard")
    ends = Batch(STRUCT,"Hull_Caps")
    def skin(b, x, width, y1,z1,y2,z2, count, name):
        length = math.hypot(y2-y1,z2-z1)
        q = rot(math.atan2(z2-z1,y2-y1),3,'X')
        mid = V((x,(y1+y2)/2,(z1+z2)/2))
        b.box(G,mid-q@Z*.066,(width,length,.072),q=q)
        collider(name,mid-q@Z*.051,(width,length,.102),q)
        for j in range(count):
            p = mid+q@Y*((j+.5)/count-.5)*length
            b.box(I,p-q@Z*.014,(width-.024,length/count-.019,.028),
                  q=q,style="panel",cut=.045)
    for i in range(6):
        x = 4*i-10
        for a in (x-1,x+1):
            skin(floor,a,2,-4,0,4,0,5,"Floor")
        skin(roof,x,4,4,12,-4,12,5,"Roof")
        skin(port_arch,x,4,-4,12,-7,9,3,"Crown")
        skin(roof,x,4,7,9,4,12,3,"Crown")
        skin(back,x,4,-7,9,-7,3,4,"Side")
        if i<5:
            # Clear the 0.88 m counter and rack bases. Keep a 1:1 toe and shoulder.
            skin(back,x,4,-7,3,-6.54,2.54,1,"Recess")
            skin(back,x,4,-6.54,2.54,-6.54,.6,2,"Recess")
            skin(back,x,4,-6.54,.6,-4.6,.6,1,"Sill")
            skin(back,x,4,-4.6,.6,-4,0,1,"Toe")
        else:
            skin(back,x,4,-7,3,-4,0,3,"Chine")
        skin(front,x,4,4,0,6,2,2,"Chine")
        if i in (0,5):
            a = -10.5 if i==0 else 10.5
            skin(front,a,3,6,2,7,3,1,"Chine")
            skin(front,a,3,7,3,7,9,4,"Side")
        for y in (-3.61,-1.65,1.65,3.61):
            floor.box(G,(x,y,.003),(4,.16,.008))
            for dy in (-.053,.053):
                floor.box(S,(x,y+dy,.014),(4,.018,.021))
        for y in (-6.93,6.93):
            if y<0 or abs(x)>9:
                for z in (3.18,7.16,8.8):
                    b = front if y>0 else back
                    b.box(D,(x,y,z),(4,.09,.112))
        for side in (-1,1):
            q = rot(side*pi/4,3,'X')
            p = V((x,side*5.91,9.82))
            roof.box(G,p,(3.25,.54,.21),.033,q)
            roof.box(E,p-q@Z*.112,(2.86,.23,.024),q=q,style="white")
            for dx in (-1,0,1):
                roof.box(S,p+X*dx-q@Z*.14,(.054,.45,.056),q=q)
        for y in (-3.42,3.42):
            roof.cyl(G,(x,y,11.64),.18,4,X,12)
            roof.cyl(D,(x,y*.91,11.72),.088,4,X,10)
            for dx in (-1.75,0,1.75):
                roof.cyl(S,(x+dx,y,11.64),.21,.1,X,12)
    for x in range(-12,13,4):
        for b,points in [(port_arch,[(-7,9),(-4,12)]),
                         (roof,[(-4,12),(4,12),(7,9)]),
                         (back,[(-6.98,3),(-6.98,9)]),
                         (front,[(4,0),(6,2)]),
                         (floor,[(-4,0),(4,0)])]:
            for a,t in zip(points,points[1:]):
                p1,p2 = V((x,*a)),V((x,*t))
                depth = .055 if b is floor else .29
                b.beam(G,p1,p2,.28,depth)
                b.beam(S,p1,p2,.17,depth+.018)
                for j in (.14,.47,.87):
                    p = p1.lerp(p2,j)
                    b.beam(G,p,p+(p2-p1).normalized()*.16,.3,depth+.04)
    # Caps tiled around a cylindrical throat, clear at the sample transfer shelf.
    for side in (-1,1):
        x = side*12
        for y,z,w,h in ((0,7.55,8,8.9),(-5.5,6,3,6),(5.5,6,3,6),
                        (-2.76,1.55,2.48,3.1),(2.76,1.55,2.48,3.1)):
            ends.box(I,(x,y,z),(.12,w,h),style="panel",col="Bulkhead")
        for sy in (-1,1):
            for z,d in ((3,-3),(9,3)):
                pts = [(x,sy*4,z),(x,sy*7,z),(x,sy*4,z+d)]
                ends.quad(I,pts if d*side*sy<0 else pts[::-1])
            for z in (3.45,7.4,10.9):
                ends.box(G,(x-side*.09,sy*2,z),(.14,4,.16))
            for y in (1.83,3.94,5.8):
                ends.box(S,(x-side*.12,sy*y,6),(.18,.12,5.99))
        for y in (-1.36,1.36):
            collider("HatchJamb",(x,y,1.54),(.18,.32,2.48))
        for z,h in ((.15,.30),(2.94,.32)):
            ends.box(G,(x,0,z),(.12,3.04,h),col='Lintel')
        # The circular cut must include the four exact corners of the surround.
        alpha = math.atan2(1.24,1.52)
        angles = sorted([2*pi*j/32 for j in range(32)]+[alpha,pi-alpha,pi+alpha,2*pi-alpha])
        for j in range(len(angles)):
            def edge(k,r):
                t = angles[k%len(angles)]
                r = r or min(1.52/abs(cos(t)+1e-9),1.24/abs(sin(t)+1e-9))
                return (x,r*cos(t),1.54+r*sin(t))
            corners = [edge(j,1.19),edge(j,0),edge(j+1,0),edge(j+1,1.19)]
            ends.quad(G,corners if side<0 else corners[::-1])
    for x in (-12,8):
        ends.quad(I,[(x,-4.6,.6),(x,-6.54,.6),(x,-6.54,2.54)])
        collider("Pocket",(x,-5.57,1.52),(.084,1.94,1.84))
    window(front)

def window(front):
    glass = Batch(RF,"SM_REFL_RF5",(0,6.95,5.5))
    frame = Batch(DRY,"Bay_Seal")
    def pt(x,z):
        return V((x,6.97-.83*(x/9)**2-max(0,3-z)*(.97-.83*(x/9)**2),z))
    for j in range(18):
        x = j-9
        for a,b in ((2,3),(3,9)):
            corners = [pt(x,a),pt(x+1,a),pt(x+1,b),pt(x,b)]
            glass.quad(A,corners)
            glass.quad(A,[p+Y*.068 for p in reversed(corners)])
            u = corners[1]-corners[0]
            v = corners[2]-corners[1]
            w = u.cross(v).normalized()
            q = Matrix((u.normalized(),w.cross(u).normalized(),w)).transposed()
            collider("Glass",sum(corners,V())*.25+Y*.034,(u.length+.06,v.length,.098),q)
        for z in (2,9):
            a,b = pt(x,z),pt(x+1,z)
            frame.beam(G,a,b,.45,.44)
            frame.beam(S,a-Y*.2,b-Y*.2,.21,.15)
            frame.beam(D,a-Y*.28,b-Y*.28,.052)
        if j%6==0 and j:
            frame.pipe(S,[pt(x,z) for z in (2,3,9)],.039)
    for side in (-1,1):
        x = side*9
        front.box(I,(x,6.57,6),(.12,.86,6),col='GlassJamb')
        front.quad(I,[(x,6,2),(x,7,3),(x,6.14,3)])
        for z,sgn in ((2,1),(9,-1)):
            arc = [pt(side*(7.65+1.35*sin(t*pi/16)),z+sgn*1.35*(1-cos(t*pi/16)))
                   for t in range(9)]
            for a,b in zip(arc,arc[1:]):
                frame.quad(G,[a,b,pt(x,z)])
            for mat,r,offset in ((G,.27,.04),(S,.155,.24),(D,.04,.39)):
                frame.pipe(mat,[p-Y*offset for p in arc],r,10)
        for mat,r,offset in ((G,.27,.04),(S,.155,.24),(D,.04,.39)):
            frame.pipe(mat,[pt(x,z)-Y*offset for z in (3.35,7.65)],r,12)
    frame.box(S,(-2,6.56,8.76),(1.18,.47,.08),col="TopLip")
