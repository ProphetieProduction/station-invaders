"""Planar material trims and independent padded charts for static lighting."""
import math
from mathutils import Vector

def pack(rects):
    order = sorted(range(len(rects)),key=lambda i:-rects[i][1])
    margin = .002
    lo,hi = 0.,1/max(max(r) for r in rects)
    for iteration in range(18):
        scale = (lo+hi)/2
        x = y = height = 0.
        trial = {}
        for idx in order:
            w,h = (scale*t + 2*margin for t in rects[idx])
            if x+w>1:
                x,y,height = 0., y+height, 0.
            if y+h>1:
                hi = scale
                break
            trial[idx] = (x+margin,y+margin)
            x += w
            height = max(h,height)
        else:
            lo, positions = scale, trial
    return lo,positions

def unwrap(mesh, verts, faces, info):
    layer = mesh.uv_layers.new(name="UV0")
    rects, charts, base = [],[],[]
    for poly,ids,(mat,style,_) in zip(mesh.polygons,faces,info):
        n = poly.normal
        assert n.length>.95, (mesh.name,poly.index)
        u = (Vector((0,0,1)) if abs(n.z)<.99 else Vector((0,1,0))).cross(n).normalized()
        v = n.cross(u)
        xy = [(verts[j].dot(u),verts[j].dot(v)) for j in ids]
        x0,y0 = map(min,zip(*xy))
        w,h = (max(a)-min(a) for a in zip(*xy))
        chart = [(x-x0,y-y0) for x,y in xy]
        charts.append(chart)
        rects.append((w,h))
        # Explicit loop UVs for the sky and the curved pieces on the beacon atlas.
        if mat=="k" or isinstance(style,list):
            assert len(style)==len(ids)
            base.extend(style)
            continue
        a,b,s,t = .01,.01,.46,.46
        if style=="panel" and min(w,h)>.085:
            a,b,s,t = .006,.506,.988,.488
        elif isinstance(style,int) and min(w,h)>.016:
            a,b,s,t = .51,.01+.06*style,.48,.055
        elif mat=="e":
            a,b,s,t = {"display":(.01,.51,.98,.48),"mint":(.77,.27,.09,.083),
                       "white":(.65,.27,.08,.083),"gold":(.9,.27,.08,.083),
                       "dock":(.502,.377,.121,.121)}.get(style,(.52,.27,.08,.083))
        base.extend((a+x/w*s,b+y/h*t) for x,y in chart)
    layer.data.foreach_set("uv",[x for p in base for x in p])
    scale, pos = pack(rects)
    lm = mesh.uv_layers.new(name="UV1")
    lm.data.foreach_set("uv",[val for i,chart in enumerate(charts) for x,y in chart
                              for val in (pos[i][0]+x*scale,pos[i][1]+y*scale)])
    mesh.uv_layers.active_index = 0
    mesh.uv_layers[0].active_render = True
