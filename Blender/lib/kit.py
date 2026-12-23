"""Metre-native geometry. Each batch produces one mesh, one slot per finish."""
import math
from math import pi, sin, cos
from pathlib import Path
import bpy
from mathutils import Vector as V, Matrix
from . import materials, uv

ROOT = Path(__file__).resolve().parents[1]
STRUCT, BAY, WALK, STICK, DRY, RF, ACT, PROP, VENT, EXT, H, LIGHT, COL, REF, ZONE = (
    "Env_Structure Modules_Bays Catwalks Sticky_Surfaces NonSticky_Surfaces "
    "Reflective_Surfaces Props_Interactive Props_Static Vents_Routes Exterior_Backdrop "
    "Perches Lighting_Refs Colliders Refs_Scale Zones").split()
NAME = "StationInvaders_NefTerminus_Venus"
D, G, S, R, I, O, M, A, C, K, L, E = "dgsriomackle"
sets = {}
batches = []
proxies = []
X, Y, Z = (V(p) for p in ((1,0,0),(0,1,0),(0,0,1)))
rot = Matrix.Rotation

def init():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.name = NAME
    s.unit_settings.system = 'METRIC'
    s.unit_settings.scale_length = 1
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.preferences.filepaths.file_preview_type = 'NONE'
    root = bpy.data.collections.new(NAME)
    s.collection.children.link(root)
    for group in (STRUCT,BAY,WALK,STICK,DRY,RF,ACT,PROP,VENT,EXT,H,LIGHT,COL,REF,ZONE):
        sets[group] = bpy.data.collections.new(group)
        (sets[STRUCT] if group == ZONE else root).children.link(sets[group])
    materials.make(ROOT)
    return s

def place(group, name, data, p=(0,0,0)):
    ob = bpy.data.objects.new(name, data)
    sets[group].objects.link(ob)
    ob.location = p
    if data is None:
        ob.empty_display_type = 'SPHERE'
        ob.empty_display_size = .04
    return ob

def collider(name, p, size, orient=None, owner=""):
    proxies.append((name, V(p), V(size), orient, owner))

def axis(direction):
    z = V(direction).normalized()
    x = (Y if abs(z.y)<.95 else Z).cross(z).normalized()
    return Matrix((x,z.cross(x),z)).transposed()

def circle(n, phase=0):
    return [(cos(2*pi*i/n+phase),sin(2*pi*i/n+phase)) for i in range(n)]

class Batch:
    def __init__(self, group, name, pivot=(0,0,0)):
        self.group = group
        self.name = ("SM_"+group+"_"+name+"_01" if not name.startswith(
            ("SM_","Zone_","Prop_","Char_","REF_","COL_")) else name)
        self.pivot = V(pivot)
        self.v, self.f, self.surfaces, self.copies = [], [], [], []
        batches.append(self)

    def face(self, ids, mat, style=None, soft=False):
        self.f.append(tuple(ids))
        self.surfaces.append((mat,style,soft))

    def loop(self, points):
        start = len(self.v)
        self.v.extend(V(p)-self.pivot for p in points)
        return list(range(start,len(self.v)))

    def strip(self, a, b, mat, soft=False, style=None):
        for i in range(len(a)):
            self.face([a[i-1],a[i],b[i],b[i-1]],mat,style,soft)

    def quad(self, mat, corners, style=None):
        self.face(self.loop(corners),mat,style)

    def box(self, mat, p, dims, bevel=0, q=None, style=None, col=None, cut=0):
        a,b,c = (n*.5 for n in dims)
        assert min(a,b,c)>0, (p,dims)
        if col:
            collider(col,p,dims,q,self.name)
        q = q if q is not None else Matrix.Identity(3)
        d = min(bevel,.75*min(a,b,c))
        cut = min(max(cut,1.6*d),.85*min(a,b))
        loops = []
        for z,inset in ([(-c,d),(-c+d,0),(c-d,0),(c,d)] if d else [(-c,0),(c,0)]):
            u,w,k = a-inset,b-inset,cut-inset*.65
            pts = [(-u,-w),(u,-w),(u,w),(-u,w)] if not cut else [
                (-u+k,-w),(u-k,-w),(u,-w+k),(u,w-k),(u-k,w),(-u+k,w),(-u,w-k),(-u,-w+k)]
            ring = self.loop(V(p)+q@V((x,y,z)) for x,y in pts)
            if loops:
                self.strip(loops[-1],ring,mat,style=style if z==c-d else None)
            loops.append(ring)
        self.face(loops[0][::-1],mat,style)
        self.face(loops[-1],mat,style)

    def lathe(self, mat, p, profile, n=16, direction=Z, closed=False, soft=True, phase=0):
        q, pts = axis(direction),circle(n,phase)
        loops = [self.loop(V(p)+q@V((r*x,r*y,h)) for x,y in pts) for r,h in profile]
        for a,b in zip(loops,loops[1:]):
            self.strip(a,b,mat,soft)
        if closed:
            self.strip(loops[-1],loops[0],mat,soft)
        else:
            self.face(loops[0][::-1],mat)
            self.face(loops[-1],mat)

    def cyl(self, mat, p, radius, length, direction=Z, n=16, bevel=0, top=None):
        h, r = length/2, radius
        b = min(h*.85,r*.6,bevel)
        profile = [(r,-h),(r if top is None else top,h)]
        if b:
            profile = [(r-b,-h),(r,-h+b),(r,h-b),(r-b,h)]
        self.lathe(mat,p,profile,n,direction,soft=not b and n>8)

    def ring(self, mat, p, r, inner, length, direction=Z, n=20):
        h = length/2
        self.lathe(mat,p,[(r,-h),(r,h),(inner,h),(inner,-h)],n,direction,True,False)

    def ball(self, mat, p, radii, n=12, rows=7, q=None):
        q = q if q is not None else Matrix.Identity(3)
        a,b,c = radii if isinstance(radii,tuple) else (radii,)*3
        arcs = circle(n)
        prev = self.loop([V(p)-q@Z*c])[0]
        for j in range(1,rows):
            t = pi*j/rows
            cur = self.loop(V(p)+q@V((x*a*sin(t),y*b*sin(t),-c*cos(t))) for x,y in arcs)
            if j==1:
                for i in range(n):
                    self.face([prev,cur[i],cur[i-1]],mat,soft=True)
            else:
                self.strip(prev,cur,mat,True)
            prev = cur
        end = self.loop([V(p)+q@Z*c])[0]
        for i in range(n):
            self.face([prev[i-1],prev[i],end],mat,soft=True)

    def pipe(self, mat, pts, r=.025, n=8):
        points = list(map(V,pts))
        for a,b in zip(points,points[1:]):
            self.cyl(mat,(a+b)/2,r,(a-b).length,b-a,n)

    def beam(self, mat, a, b, w, depth=None, col=None):
        vec = V(b)-V(a)
        self.box(mat,(V(a)+V(b))/2,(w,depth or w,vec.length),q=axis(vec),col=col)

    def link(self, delta):
        self.copies.append(V(delta))

    def build(self):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.v,[],self.f)
        mesh.update()
        slots = list(dict.fromkeys(k for k,_,_ in self.surfaces))
        for k in slots:
            mesh.materials.append(materials.mats[k])
        for f,(k,_,soft) in zip(mesh.polygons,self.surfaces):
            f.material_index = slots.index(k)
            f.use_smooth = soft
        uv.unwrap(mesh,self.v,self.f,self.surfaces)
        obj = place(self.group,self.name,mesh,self.pivot)
        for i,offset in enumerate(self.copies,2):
            place(self.group,self.name[:-2]+f"{i:02d}",mesh,self.pivot+offset)
        return obj
