"""v3 coordinates in metres. Routes use centres, markers use contact points."""
from math import dist
from .kit import *

WINDOW_VIEW = (-7.39,1.641,9.069)
points = [(-10.5,-1,1.05),(-9,-2.5,1.6),(-9.5,2,4),(-8,.5,7.8),(-7.5,1.2,8.5),
          (-4,0,11.2),(-7,-4.5,4.2),(-9.5,-5.5,1),(-3,-5.8,1.7),(-2,-4.8,4.6),
          (-8,4.5,7.5),(-2,6.6,8.8),(2,5.2,4.9),(5,-5.5,2.4),(7.5,-4,3.2),
          (6,-2,8),(10.5,-3,1.8),(9,1,11),(3,.5,6.5),(0,0,8.2),
          (-11.6,0,1.2),(-8.8,-5.6,1.1),(-5,-5.2,1.4),(4.2,-5.3,1.6)]

def mark():
    for i,p in enumerate(points,1):
        ob = place(H,f"H{i:02d}",None,p)
        ob["nearby_H"] = ",".join(f"H{j:02d}" for j,t in enumerate(points,1) if 0<dist(p,t)<=3)
    return sum(min(dist(t,p) for t in points if p!=t)>1 for p in points)

def courses():
    start = [(-11.6,0,1.24),(-10.61,.19,1.47),(-10.5,-1,1.09)]
    finish = [(-8,-.09,7.99),(-8,.5,7.84),(-7.5,.73,8.63),(-7.5,1.2,8.54)]
    return {
        "Lab":start+[(-9.8,-.81,1.53),(-9,-2.5,1.64),(-7.85,-1.65,2.21)]+finish,
        "Nursery":start+[(-9.76,-.74,1.85),(-5,-4.68,2.09),(-5,-5.2,1.44),
                          (-5,-4.42,1.89),(-7,-3.95,4.33),(-7,-4.5,4.24),(-7,-3.87,4.61)]+finish,
        "Miss": [(-8.44,.31,7.87),(-8,.5,7.84)]+finish[2:],
        "Long": [(-5,-4.42,1.89),(2,2.45,3.13)],
        # Leave the lip before climbing past the lock / coffee dispenser.
        "Window": [finish[-1],(-7.34,1.25,8.71),WINDOW_VIEW],
        "Pip": [(-8.8,-5.6,1.14),(-8.8,-5.38,1.25),(-8.76,-5.44,1.905)]
    }

def simulate(contact):
    log = []
    for name,pts in courses().items():
        lengths = [dist(a,b) for a,b in zip(pts,pts[1:])]
        fail = []
        for i,(a,b) in enumerate(zip(pts,pts[1:])):
            n = math.ceil(lengths[i]/.01)
            for j in range(n+1):
                p = V(a).lerp(V(b),j/n)
                hit = contact(p,.03)
                if hit:
                    fail.append((i,tuple(round(v,3) for v in p),hit))
                    break
        log.append((name,round(sum(lengths),2),round(max(lengths),2),fail))
    assert not any(row[-1] for row in log),log
    return log

def layout():
    def check(p,r):
        for name,c,size,q,_ in proxies:
            v = p-c if q is None else q.transposed()@(p-c)
            if sum(max(0,abs(d)-s/2)**2 for d,s in zip(v,size)) < r*r:
                return name
    print("Proxy routes",simulate(check))

def verify():
    from mathutils.bvhtree import BVHTree
    verts,faces,names = [],[],[]
    bpy.context.view_layer.update()
    for group in (STRUCT,BAY,WALK,STICK,DRY,ZONE,PROP,ACT,VENT,RF):
        for ob in sets[group].objects:
            n = len(verts)
            verts.extend(ob.matrix_world@v.co for v in ob.data.vertices)
            for f in ob.data.polygons:
                faces.append([n+j for j in f.vertices])
                names.append(ob.name)
    tree = BVHTree.FromPolygons(verts,faces)
    def check(p,r):
        hit,normal,idx,d = tree.find_nearest(p,r)
        if hit is not None:
            return names[idx]
    print("Mesh routes",simulate(check))
    # Probe normal and lateral offsets on the actual landing surfaces.
    for i,p in enumerate(points,1):
        name = f"H{i:02d}"
        normal = -Z if i in (6,18) else Z
        center = V(p)+normal*.036
        support,_,j,d = tree.ray_cast(center,-normal,.082)
        assert support is not None and not check(center,.03), (name,check(center,.03),support)
        found = []
        for radius in (.177,.24,.323,.46,.67,.9):
            for dx,dy in circle(12):
                a = center+V((dx,dy,0))*radius
                hit,_,idx,d = tree.ray_cast(a,-normal,.285)
                if hit is None or d<.03 or any((hit-t).length<.27 for t in found):
                    continue
                goal = hit+normal*.036
                if any(all(not check(center.lerp(goal,k/40)+normal*lift*sin(k*pi/40),.03)
                           for k in range(1,41)) for lift in (0,.12,.27)):
                    found.append(hit)
                    marker = place(STICK,f"Grip_{name}_{len(found)}",None,hit)
                    marker["support"] = names[idx]
                    if len(found)==2:
                        break
            if len(found)==2:
                break
        assert len(found)==2 and max((t-V(p)).length for t in found)<1,name
    for r in (.03,.013):
        blocked = any(check(V((9.19,1.2+j*.01,.068)),r) for j in range(109))
        assert blocked == (r==.03)
        print("Shortcut radius",r,"blocked",blocked)
    exposure()

def exposure():
    # Point-distance calculation only, with two hypothetical guard locations.
    refuges = [((-9.997,-5.735,.97),1),((-4.804,-5.578,1.04),1),
               ((-5,-5.471,1.222),2.5),((7.05,-4.65,1.9),2.5),((1.33,-5.87,4.82),2.5)]
    for name in ("Lab","Nursery"):
        path = courses()[name]
        for guard in ((-8.4,-1,2),(-8.7,-5,1.5)):
            for speed in (.3,1.5):
                exposed = longest = 0.
                for a,b in zip(path,path[1:]):
                    n = math.ceil(dist(a,b)/.01)
                    for j in range(n):
                        p = V(a).lerp(V(b),(j+.5)/n)
                        near = any(dist(p,c)<=r for c,r in refuges+[(guard,3)])
                        exposed = 0 if near else exposed+dist(a,b)/n/speed
                        longest = max(longest,exposed)
                print("EXPOSURE",name,guard,speed,round(longest,2))
