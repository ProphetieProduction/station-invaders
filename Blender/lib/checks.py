from .kit import *

def summary():
    limits = {
        "Structure": ((STRUCT,BAY,WALK,STICK,DRY,ZONE),45000),
        "Static": ((PROP,),55000),
        "Interactive": ((ACT,),22000),
        "Reflective": ((RF,),2000),
        "Vents": ((VENT,),10000),
        "Exterior": ((EXT,),10000)
    }
    tris = 0
    used = set()
    for title,(groups,budget) in limits.items():
        count = 0
        for group in groups:
            for ob in sets[group].objects:
                if ob.type!='MESH':
                    continue
                mesh = ob.data
                assert all(abs(a-1)<.00001 for a in ob.scale)
                assert len(mesh.uv_layers)==2
                assert all(0<=min(d.uv) and max(d.uv)<=1 for d in mesh.uv_layers[1].data)
                used.update(m.name for m in mesh.materials)
                count += len(mesh.loop_triangles)
        print("BUDGET",title,count,budget)
        assert count<=budget,title
        tris += count
    print("TOTAL",tris,len(used))
    assert tris<=150000 and len(used)<=12
    assert len(sets[H].objects)==24
    assert sum(ob.name.startswith('Grip_H') for ob in sets[STICK].objects)==48
    return tris
