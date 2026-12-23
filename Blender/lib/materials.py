"""Shared 1K trim sheets. Linear colours, engraved panel edges, screws and wear."""
import bpy
import numpy as np

mats = {}
palette = {
    "d": ("Enamel_Red",(.395,.041,.019),.19,.38),
    "g": ("Graphite",(.033,.029,.026),.4,.43),
    "s": ("Steel_Brushed",(.58,.56,.51),.81,.31),
    "r": ("Rubber_Dark",(.02,.019,.018),.04,.68),
    "i": ("Ivory",(.73,.67,.55),.22,.41),
    "o": ("Signal",(.68,.063,.018),.27,.28),
    "m": ("Chrome_Mirror",(.81,.79,.76),1,.115),
    "a": ("Glass_Dark",(.24,.41,.46),.5,.085),
    "c": ("Coffee",(.116,.037,.011),.08,.16),
    "k": ("Venus_Clouds",(1,1,1),0,1),
    "l": ("Botanic",(.112,.36,.045),.05,.48),
    "e": ("Beacon",(1,.55,.18),.1,.27)}
# Five-column stencil alphabet for equipment plates only.
glyph = dict(zip("0123456789ABCEHILMNOPRSTUV- ",
    ("3e5151493e","00427f4000","6249514946","2249494936","1814127f10","2745454539",
     "3e49494932","0171090503","3649494936","264949493e","7e1111117e","7f49494936",
     "3e41414122","7f49494941","7f0808087f","00417f4100","7f40404040","7f020c027f",
     "7f0408107f","3e4141413e","7f09090906","7f09192946","4649494931","01017f0101",
     "3f4040403f","1f2040201f","0808080808","0000000000")))
glyph['D'] = '7f4141221c'
labels = ["R-12","S-07","HALDEN INSTRUMENTS","TERMINUS","BROMO","01","02","03"]

def beacon_tiles(board):
    """Lower half of the instruments atlas. Emission strength is shared (5)."""
    from .guardian import PIP
    def channel(name):
        src = bpy.data.images.load(str(PIP.parent/"textures"/("T_Pip_"+name+"_Emission.png")))
        assert tuple(src.size)==(512,512)
        rgba = np.empty((512,512,4),np.float32)
        src.pixels.foreach_get(rgba.ravel())
        bpy.data.images.remove(src)
        return rgba[:,:,0]

    # CP-04's joints and resting expression, with a golden diffuser on the shell.
    joints = channel("Shell")
    v = (np.arange(512)[:,None]+.5)/512
    gold = (.135+.31*v**1.6+.115*np.exp(-((v-.32)/.09)**2))
    shell = gold[:,:,None]*(1,.434,.022) + joints[:,:,None]*(.68,.43,.072)
    shell[236:276] = (.026,.013,.004)
    board[:512,:512] = shell
    face = channel("Face")[:256,:256]
    board[:256,512:768] = (.0006,.0005,.0004)+face[:,:,None]*(1,.57,.105)
    # Backlight behind the sample. Keep the centre below clipping in AgX.
    y,x = np.mgrid[-128:128,-128:128]+.5
    r = np.hypot(x,y)/116
    light = np.exp(-1.85*r*r)
    board[:256,768:] = ((.019,.064,.061)+light[:,:,None]*(.46,.54,.39)
                        +np.exp(-((r-.914)/.014)**2)[:,:,None]*(.16,.33,.27))
    board[256:384,512:640] = (1,.55,.17)
    board[256:384,640:768] = (1,.83,.6)
    board[256:384,768:896] = (.23,.98,.37)
    board[256:384,896:] = (1,.51,.043)
    y,x = np.mgrid[-64:64,0:128]/64
    # Bake the soft pool of light against the rear of the charging recess.
    pool = np.exp(-3*((x-1)**2+1.42*y*y))
    board[384:512,512:640] = (.001,.0008,.0006)+pool[:,:,None]*(.235,.081,.003)
    # The young is nearly opaque at the centre with a cool, thin transmitted edge.
    rim = np.exp(-((y+.008)/.38)**2)
    board[384:512,896:] = ((.0008,.006,.009)+x[:,:,None]*(.0008,.004,.004)
                           +rim[:,:,None]*(.009,.079,.061))

def image(root,name,arr,normal=False):
    path = str(root/"textures"/(name+".png"))
    img = bpy.data.images.new(name,width=1024,height=1024,alpha=False,float_buffer=False)
    if normal:
        img.colorspace_settings.name = 'Non-Color'
    rgba = np.ones((1024,1024,4),np.float32)
    rgba[:,:,:3] = arr.clip(0,1)
    if not normal:
        rgb = rgba[:,:,:3]
        rgb[:] = np.where(rgb<=.0031308,12.92*rgb,1.055*rgb**(1/2.4)-.055)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    bpy.context.scene.render.image_settings.color_depth = '8'
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    img = bpy.data.images.load(path)
    if normal:
        img.colorspace_settings.name = 'Non-Color'
    img.pack()
    return img

def sheets(root):
    rng = np.random.default_rng(2049)
    y,x = np.mgrid[:1024,:1024].astype(np.float32)
    u,v = np.minimum(x,1023-x),np.minimum(y-512,1023-y)
    dist = np.minimum(u,v)
    edge = (dist>16)&(dist<21)
    seam = np.exp(-((dist-19)/2)**2)
    radius = np.hypot(u-47,v-43)
    screw = radius<11
    grain = rng.standard_normal(x.shape)*.023
    brush = rng.standard_normal((1024,1))*.038
    dirt = np.zeros_like(x)
    for _ in range(1900):
        a,b = rng.integers(1,1010,2)
        dirt[a:a+2,b:b+rng.integers(1,18)] += rng.random()**3*.29
    albedo = (1+grain-dirt-.52*seam-.24*np.exp(-np.abs(dist-19)/23)
              -.65*edge-.5*screw+.8*((radius<8)&(v>42)))
    height = grain*.45-.64*seam-.27*screw-.16*dirt
    out = {}
    for key in "dgsir":
        color = np.array(palette[key][1])
        color = np.maximum(color*1.1-.1*color.mean(),.008)
        img = (albedo+(brush if key=="s" else 0))[:,:,None]*color
        for j,name in enumerate(labels):
            bottom = int((.01+j*.06)*1024)
            img[bottom-3:bottom+59,515:] = (.025,.022,.018)
            pitch = 4 if j==2 else 7
            left = 768-3*pitch*len(name)
            for i,char in enumerate(name):
                for dx,byte in enumerate(bytes.fromhex(glyph[char])):
                    for dy in range(7):
                        if byte & (1<<dy):
                            a,b = bottom+7+6*(6-dy),left+pitch*(6*i+dx)
                            img[a:a+6,b:b+pitch] = (.94,.83,.6)
            img[bottom+6:bottom+49,540:549] = (.82,.14,.022)
        out[key] = image(root,"Trim_"+key,img)
    for key,src in (("normal",height),("brush",height+brush*.54)):
        dy,dx = np.gradient(src)
        normals = np.stack([-dx,-dy,np.ones_like(x)],axis=-1)
        normals /= np.linalg.norm(normals,axis=-1,keepdims=True)
        out[key] = image(root,key,.5+.5*normals,True)
    board = np.zeros((1024,1024,3),np.float32)
    beacon_tiles(board)
    board[512:] = (.005,.016,.03)
    board[512:,:][((x%42<2)|(y%42<2))[512:]] = (.03,.06,.078)
    for i in range(11):
        a = 552+i*39
        for j in (54,242,748):
            board[a:a+6,j:j+rng.integers(45,160)] = (.14,.25,.35)
        board[a:a+14,710:728] = (.38,.19,.036)
    for r in (52,105,133,174):
        board[abs(np.hypot(x-512,y-767)-r)<2] = (.24,.42,.6)
    board[(abs(y-767-54*np.sin(x/41)-33*np.sin(x/17))<3)&(x>302)&(x<690)] = (.84,.52,.11)
    out["e"] = image(root,"Beacon",board)
    out["k"] = bpy.data.images.load(str(root/"textures"/"Venus.png"))
    out["k"].pack()
    return out

def make(root):
    textures = sheets(root)
    for k,(name,c,metal,rough) in palette.items():
        m = mats[k] = bpy.data.materials.new("M_"+name)
        m.use_nodes = True
        m.diffuse_color = (*c,.13 if k=="a" else 1.)
        nodes,link = m.node_tree.nodes,m.node_tree.links.new
        bs = next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
        bs.inputs["Base Color"].default_value = (*c,1)
        bs.inputs["Roughness"].default_value = rough
        bs.inputs["Metallic"].default_value = metal
        if k in textures:
            tex = nodes.new("ShaderNodeTexImage")
            tex.location = (-640,360)
            tex.image = textures[k]
            if k=='k':
                bs.inputs['Base Color'].default_value = (0,0,0,1)
            else:
                link(tex.outputs[0],bs.inputs['Base Color'])
            if k in "ek":
                link(tex.outputs[0],bs.inputs["Emission Color"])
                bs.inputs["Emission Strength"].default_value = 5 if k=="e" else 1.98
        if k in "dgsir":
            bump = nodes.new("ShaderNodeNormalMap")
            bump.location = (-350,-340)
            bump.inputs["Strength"].default_value = .68
            tex = nodes.new("ShaderNodeTexImage")
            tex.location = (-660,-300)
            tex.image = textures["brush" if k=="s" else "normal"]
            link(tex.outputs[0],bump.inputs["Color"])
            link(bump.outputs[0],bs.inputs["Normal"])
        if k=="l":
            bs.inputs["Emission Color"].default_value = (.12,.36,.022,1)
            bs.inputs["Emission Strength"].default_value = .45
        if k=="a":
            bs.inputs["Alpha"].default_value = .064
            m.surface_render_method = 'BLENDED'
            m.use_transparency_overlap = False
