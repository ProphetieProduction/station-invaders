"""Run with blender -b --factory-startup --python-exit-code 1 -P build_nef_venus.py."""
import os
import sys
from pathlib import Path
os.environ.setdefault("OPTIX_CACHE_MAXSIZE","0")
sys.path.insert(0,str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from lib import (kit, structure, catwalks, routes, airlock, living, halden, garden,
                 exterior_venus, sport, vents, review, dressing, checks, export)

args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
scene = kit.init()
structure.build()
catwalks.build()
airlock.build()
airlock.suitports()
living.living()
living.offices()
halden.build()
garden.build()
sport.build()
vents.build()
exterior_venus.build()
dressing.build()
print("Fixed positions lacking recovery",routes.mark())
routes.layout()
for batch in kit.batches:
    batch.build()
young = kit.bpy.data.objects["Prop_R12_Silhouette"]
young.parent = kit.bpy.data.objects["Prop_R12_Tank"]
young.location -= young.parent.location
routes.verify()
tris = checks.summary()
review.init(scene)
if "export" not in args:
    review.render(scene,[int(a) for a in args if a.isdigit()] or list(range(1,len(review.shots)+1)),"draft" in args)
if "draft" not in args:
    scene.camera = kit.bpy.data.objects[review.shots[0][0]]
    scene.render.filepath = "//checks/check-01-venus-baie.png"
    for obj in scene.objects:
        obj.hide_render = kit.sets[kit.REF] in list(obj.users_collection)
        if obj.hide_render:
            obj.hide_set(True)
    result = export.deliver(scene)
    assert result["NefTerminus"][1]+result["Exterior_Backdrop"][1]==tris
