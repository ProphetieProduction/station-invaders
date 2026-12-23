"""Render controls. All staging objects live outside export collections."""
from .kit import *
from . import routes

shots = [
    ("venus-baie",(3.704,-3.686,6.088),(-4.63,-.963,5.485),14.25),
    ("living-corner",(-8.364,-3.535,1.735),(-9.635,-5.787,1.51),25),
    ("glue-egg-scale",(-9.722,-5.12,.94),(-9.623,-5.556,.949),37),
    ("sample-airlock",(-6.796,1.471,2.44),(-11.774,-.408,1.652),25),
    ("r12-cleaner",(-5.556,.744,9.431),(-7.631,1.681,8.957),27),
    ("section",(0,37,7.03),(0,0,6),-26.7),
    ("top",(0,0,37),(0,0,0),-27.3),
    ("upper-garden",(.784,2.1,5.794),(5.097,-4.959,2.461),19),
    ("cloud-deck",(.326,.617,5.66),(-5.581,10.224,5.431),18),
    ("r12-window",routes.WINDOW_VIEW,(-7.527,1.65,9.065),32),
    ("pip-guardian",(-8.438,-4.825,2.19),(-8.82,-5.90,1.95),34)
]

def init(scene):
    scene.render.engine = 'CYCLES'
    prefs = bpy.context.preferences.addons["cycles"].preferences
    for kind in ('OPTIX','CUDA'):
        try:
            prefs.compute_device_type = kind
            prefs.refresh_devices()
            if any(d.type==kind for d in prefs.devices):
                for d in prefs.devices:
                    d.use = d.type==kind
                scene.cycles.device = 'GPU'
                break
        except (TypeError,RuntimeError):
            continue
    scene.cycles.samples = 36
    scene.cycles.use_denoising = True
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.adaptive_threshold = .029
    scene.cycles.max_bounces = 6
    scene.cycles.transparent_max_bounces = 14
    scene.cycles.sample_clamp_indirect = 5
    scene.render.resolution_x,scene.render.resolution_y = 1920,1080
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.view_settings.exposure = .02
    scene.world = bpy.data.worlds.new("Orbit")
    scene.world.color = (.092,.113,.145)
    for name,p,color,power in [("Venus",(4,12,11),(1,.788,.527),4.14),
                               ("Habitat",(-7,-3.94,3.48),(1,.915,.776),142),
                               ("Inspection",(-6.443,.517,9.971),(1,.888,.769),72)]:
        lamp = bpy.data.lights.new(name,'SUN' if name=="Venus" else 'POINT')
        lamp.color,lamp.energy = color,power
        ob = place(LIGHT,name,lamp,p)
        if lamp.type=='SUN':
            ob.rotation_euler = V((-.43,-1,-.36)).to_track_quat('-Z','Y').to_euler()
            lamp.angle = .16
        else:
            lamp.shadow_soft_size = .631
    for ob in sets[EXT].objects:
        if "Atmosphere" in ob.name:
            ob.visible_shadow = False
    for name,p,t,lens in shots:
        data = bpy.data.cameras.new(name)
        data.clip_start = .005
        data.clip_end = 300
        if lens<0:
            data.type = 'ORTHO'
            data.ortho_scale = -lens
        else:
            data.lens = lens
        ob = place(LIGHT,name,data,p)
        ob.rotation_euler = (V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
    scene.camera = bpy.data.objects[shots[0][0]]
    b = Batch(REF,"REF_Egg",(-9.636,-5.484,.91))
    b.ball(L,b.pivot,.03,32,16)
    b.build()
    for name,size in (("Human",1.75),("Young",.03)):
        ob = place(REF,"REF_"+name,None,(0,0,size/2))
        ob.empty_display_type = 'CUBE'
        ob.empty_display_size = size/2
        ob.scale = (.31,.22,1) if name=="Human" else (1,1,1)
    robot = bpy.data.objects["Prop_CleanerBot_PoseNef"]
    for name,pos in (("Wall",(3,-6.918,3.617)),("Floor",(-6.608,-1.412,0))):
        ob = place(REF,"REF_Sweeper_"+name,robot.data,pos)
        if name=="Wall":
            ob.rotation_euler.x = -pi/2
    for ob in sets[REF].objects:
        ob.hide_render = True
        ob.hide_set(True)
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective = 'CAMERA'
            area.spaces.active.overlay.show_overlays = False
            area.spaces.active.shading.color_type = 'MATERIAL'

def annotations():
    for i,(x,y,z) in enumerate(routes.points,1):
        name = f"H{i:02d}"
        font = bpy.data.curves.new("Label"+name,'FONT')
        font.body = name
        font.align_x = font.align_y = 'CENTER'
        font.size = .308
        font.materials.append(materials.mats[E])
        # Font UVs span the entire atlas by default. Sample only the white lamp tile.
        temp = place(REF,"Typeset",font)
        mesh = bpy.data.meshes.new_from_object(temp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(temp,do_unlink=True)
        bpy.data.curves.remove(font)
        layer = mesh.uv_layers.active or mesh.uv_layers.new(name="UV0")
        layer.data.foreach_set("uv",[.69,.31]*len(mesh.loops))
        place(REF,"Label"+name,mesh,(x,y,13.1))
        b = Batch(REF,"REF_Pin"+name,(x,y,13))
        b.box(G,b.pivot,(.774,.432,.04),cut=.075)
        b.build()

def proof(scene,i):
    """Blender 5 compositor for the inspection pair and restrained optical bloom."""
    if i not in (2,5,11):
        bpy.ops.render.render(write_still=True)
        return
    detail = scene.copy() if i==5 else None
    tree = bpy.data.node_groups.new("Proof","CompositorNodeTree")
    scene.compositing_node_group = tree
    tree.interface.new_socket(name="Image",in_out='OUTPUT',socket_type='NodeSocketColor')
    out = tree.nodes.new('NodeGroupOutput')
    link = tree.links.new
    main = tree.nodes.new('CompositorNodeRLayers')
    main.scene = scene
    if detail:
        # Same geometry and illumination, two real cameras. Only shift the film gates.
        detail.camera = bpy.data.objects["r12-window"]
        scene.camera.data.shift_x = .215
        detail.camera.data.shift_x = -.285
        macro = tree.nodes.new('CompositorNodeRLayers')
        macro.scene = detail
        fx = tree.nodes.new('CompositorNodeSplit')
        fx.inputs['Position'].default_value = (.57,.5)
        fx.inputs['Rotation'].default_value = pi/2
        link(main.outputs['Image'],fx.inputs[2])
        link(macro.outputs['Image'],fx.inputs[3])
    else:
        fx = tree.nodes.new('CompositorNodeGlare')
        fx.inputs['Type'].default_value = 'Fog Glow'
        fx.inputs['Threshold'].default_value = .94
        fx.inputs['Size'].default_value = .36
        fx.inputs['Strength'].default_value = .42
        link(main.outputs['Image'],fx.inputs['Image'])
    link(fx.outputs[0],out.inputs[0])
    bpy.ops.render.render(write_still=True)
    if detail:
        scene.camera.data.shift_x = detail.camera.data.shift_x = 0
        bpy.data.scenes.remove(detail)
    bpy.data.node_groups.remove(tree)

def render(scene,indices,preview):
    if preview:
        scene.render.resolution_percentage = 40
        scene.cycles.samples = 4
    if 7 in indices:
        annotations()
    for i in indices:
        name = shots[i-1][0]
        scene.camera = bpy.data.objects[name]
        for ob in sets[REF].objects:
            ob.hide_render = not ((i==3 and ob.name=="REF_Egg") or
                                  (i==7 and ob.name.startswith(("Label","REF_Pin"))))
        for ob in list(sets[EXT].objects)+list(sets[BAY].objects)+list(sets[DRY].objects)+list(sets[STRUCT].objects)+list(sets[RF].objects):
            ob.hide_render = ((i in (6,7) and EXT in [g.name for g in ob.users_collection]) or
                              (i==6 and any(tag in ob.name for tag in ("Starboard","Seal","RF5","Crown"))) or
                              (i==7 and ('Crown' in ob.name or 'PortArch' in ob.name)))
        for ob in list(sets[PROP].objects)+list(sets[WALK].objects):
            ob.hide_render = i==7 and any(x in ob.name for x in ("Cargo","Concourse"))
        scene.render.filepath = str(ROOT/"checks"/f"{'draft' if preview else 'check'}-{i:02d}-{name}.png")
        proof(scene,i)
