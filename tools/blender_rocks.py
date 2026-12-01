"""Evergrove geological rock overhaul. Blender-authored watertight high-detail FBX meshes."""
import bpy, bmesh, math, random
from mathutils import Vector, noise
from pathlib import Path

OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/VisualRocks"
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

def material(name,rgb):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*rgb,1)
    m.roughness=.87
    return m

MATS=[
    material("Stone",(.49,.49,.46)),
    material("StoneDark",(.31,.33,.32)),
    material("StoneLight",(.64,.62,.56)),
    material("StoneIron",(.43,.49,.55)),
    material("StoneCap",(.57,.58,.55)),
    material("StoneMoss",(.30,.39,.20)),
    material("StoneCrack",(.25,.27,.26)),
    material("StoneCopper",(.49,.22,.095)),
    material("StoneCopperLight",(.78,.39,.16)),
]

def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

def smoothstep(a,b,x):
    t=max(0,min(1,(x-a)/(b-a)))
    return t*t*(3-2*t)

def smin(a,b,k):
    h=max(k-abs(a-b),0)/k
    return min(a,b)-h*h*k*.25

def rock(seed,loc,size,style="granite",iron=False,detail=5,copper=False):
    rng=random.Random(seed)
    w,d,h=size
    offset=Vector((rng.uniform(-40,40),rng.uniform(-40,40),rng.uniform(-40,40)))
    axis=Vector((rng.uniform(-.35,.35),rng.uniform(-.35,.35),1)).normalized()
    phase=rng.uniform(0,math.tau)
    seam_axis=Vector((math.cos(phase)*.7,math.sin(phase)*.7,.75)).normalized()
    ore_axis=Vector((math.cos(phase+1.1),math.sin(phase+1.1),.15)).normalized()
    planes=[]
    rounded=style in ("river","coast","pebble")
    for i in range(7):
        a=phase+math.tau*i/7+rng.uniform(-.19,.19)
        normal=Vector((math.cos(a),math.sin(a),rng.uniform(-.35,.65))).normalized()
        planes.append((normal,rng.uniform(.78,.95) if not rounded else rng.uniform(.92,1.06)))
    planes.append((axis,.79 if not rounded else .91))
    bm=bmesh.new()
    bmesh.ops.create_icosphere(bm,subdivisions=detail,radius=1)
    bm.verts.ensure_lookup_table()
    for v in bm.verts:
        n=v.co.normalized()
        p=n*2.2+offset
        broad=noise.noise_vector(p).x
        medium=noise.noise_vector(n*7.5+offset).y
        fine=noise.noise_vector(n*25+offset).z
        radius=1+broad*(.15 if not rounded else .10)+medium*.035+fine*.009
        for normal,dist in planes:
            dot=n.dot(normal)
            if dot>.2:
                radius=smin(radius,dist/dot,.11 if rounded else .065)
        q=n*radius
        # Localized eroded grooves follow winding geological layers.
        band=q.dot(seam_axis)+.036*noise.noise(q*7+offset)
        groove=math.exp(-((band-.13)/.036)**2)
        local=smoothstep(-.38,.25,q.dot(ore_axis))
        radius-=groove*local*(.028 if rounded else .056)
        q=n*radius
        q.x+=.12*q.z+.035*q.z*q.z
        q.y-=.065*q.z
        v.co=Vector((q.x*w*.5,q.y*d*.5,q.z*h*.5))
    # Flat stable contact with the terrain; preserve the requested exported dimensions.
    mins=[min(v.co[i] for v in bm.verts) for i in range(3)]
    maxs=[max(v.co[i] for v in bm.verts) for i in range(3)]
    for v in bm.verts:
        v.co.x=(v.co.x-(mins[0]+maxs[0])*.5)*w/(maxs[0]-mins[0])
        v.co.y=(v.co.y-(mins[1]+maxs[1])*.5)*d/(maxs[1]-mins[1])
        v.co.z=max(0,((v.co.z-mins[2])/(maxs[2]-mins[2])-.035)/.965)*h
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    mesh=bpy.data.meshes.new("Eroded geological surface")
    bm.to_mesh(mesh);bm.free();mesh.update()
    for m in MATS:mesh.materials.append(m)
    for f in mesh.polygons:
        c=f.center
        q=Vector((c.x/w*2,c.y/d*2,c.z/h*2-1))
        variation=noise.noise(q*4.3+offset)
        grain=noise.noise(q*13+offset)
        band=q.dot(seam_axis)+.045*noise.noise(q*7+offset)
        ore=noise.noise(q*5.2+offset)
        idx=0
        if f.normal.z>.46 and c.z>h*.58:idx=4
        elif f.normal.z<-.21 or variation<-.27:idx=1
        elif variation>.32:idx=2
        if style in ("moss","forest") and f.normal.z>.05 and c.z>h*.22 and variation+grain*.20>.02:idx=5
        if not rounded and abs(band-.13)<.045 and q.dot(ore_axis)>-.15 and f.normal.z<.67:idx=6
        # Coherent iron-bearing veins, not random metallic triangles.
        if iron and abs(q.dot(ore_axis)+.11*noise.noise(q*8+offset)-.17)<.16 and ore>-.15 and f.normal.z>-.45:
            idx=3
        if copper and f.normal.z>-.45:
            # Two winding mineral seams, varying thickness with the surface grain.
            vein=q.dot(ore_axis)+.13*noise.noise(q*7+offset)
            cross=q.dot(seam_axis)-.22+.10*noise.noise(q*6+offset)
            band1=abs(vein-.16)<.145+.045*grain and ore>-.36
            band2=abs(cross)<.095 and q.dot(ore_axis)<.43 and variation>-.25
            if band1 or band2:
                idx=8 if grain>.14 or abs(vein-.16)<.045 else 7
        f.material_index=idx
        f.use_smooth=True
    obj=bpy.data.objects.new("Sculpted "+style,mesh)
    bpy.context.collection.objects.link(obj)
    obj.location=loc
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(island_margin=.012)
    bpy.ops.object.mode_set(mode="OBJECT")
    return obj

def export(name,min_tris):
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    assert meshes,name
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:o.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0]
    if len(meshes)>1:bpy.ops.object.join()
    o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    o.data.calc_loop_triangles()
    n=len(o.data.loop_triangles)
    assert min_tris<=n<=12000,(name,n)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",
        add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE",use_mesh_modifiers=True)
    print("EXPORTED",name,n,"triangles",flush=True)
    clear()

sizes=[(1.10,.93,.94),(1.00,1.09,1.00),(1.16,.92,.91)]
for i,size in enumerate(sizes):
    rock(821+i*91,(0,0,0),size,style=("granite","slate","granite")[i])
    export("rock_boulder_"+str(i),5000)
    rock(821+i*91,(0,0,0),size,style=("granite","slate","granite")[i],iron=True)
    export("rock_iron_"+str(i),5000)
    for j,(x,y,w,d,h) in enumerate([(-.17,.015,.29,.24,.18),(.13,-.045,.25,.21,.15),(.025,.18,.16,.14,.10)]):
        rock(1201+i*43+j*17,(x,y,0),(w,d,h),style="pebble",detail=4)
    export("rock_pebbles_"+str(i),3800)
rock(39,(0,0,0),(.30,.25,.20),detail=4)
export("rock_stone_drop",1200)
rock(71,(0,0,0),(.31,.28,.22),iron=True,detail=4)
export("rock_ore_drop",1200)
for i,(name,style,size) in enumerate([
    ("rock_coastal","coast",(.82,.61,.42)),
    ("rock_wood","forest",(.71,.59,.53)),
    ("rock_river","river",(.76,.60,.39)),
    ("rock_moss","moss",(.84,.67,.58)),
    ("rock_biome","granite",(.69,.58,.49)),
]):
    rock(1771+i*143,(0,0,0),size,style=style,detail=4)
    export(name,1200)
for i,size in enumerate(sizes):
    rock(2061+i*173,(0,0,0),size,style=("granite","slate","granite")[i],copper=True)
    export("rock_copper_"+str(i),5000)
rock(2941,(0,0,0),(.31,.28,.22),detail=4,copper=True)
export("rock_copper_drop",1200)
assert len(list(OUT.glob("rock_*.fbx")))==20
