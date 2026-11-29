"""Generate asymmetric sculpted rock assets in Blender."""
import bpy
import bmesh
import math
import random
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "VisualRocks"
OUT.mkdir(parents=True, exist_ok=True)

def mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    return m

MATS = [mat("Stone", (.45,.47,.43)), mat("StoneDark", (.34,.36,.33)),
        mat("StoneLight", (.56,.57,.52)), mat("StoneIron", (.49,.54,.61))]

def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

def rock(seed, loc, size, iron=False):
    rng = random.Random(seed)
    w,d,h = size
    n = rng.choice([9,10,11])
    phase = rng.random()*math.tau
    points = []
    for layer,(height,rad) in enumerate([(0,.69),(.20,.97),(.53,1.0),(.81,.78),(.98,.40)]):
        for i in range(n):
            a = phase + math.tau*i/n + (layer%2)*.13
            r = rad*(1+rng.uniform(-.13,.13))
            zz = height*h if layer==0 else min(h, max(.03*h,(height+rng.uniform(-.055,.045))*h))
            points.append((math.cos(a)*r*w*.5+height*w*.065, math.sin(a)*r*d*.5-height*d*.045, zz))
    bm=bmesh.new()
    for v in points:
        bm.verts.new(v)
    bmesh.ops.convex_hull(bm,input=list(bm.verts),use_existing_faces=False)
    unused=[v for v in bm.verts if not v.link_faces]
    if unused:
        bmesh.ops.delete(bm,geom=unused,context="VERTS")
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    mesh=bpy.data.meshes.new("Sculpted stone")
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj=bpy.data.objects.new("Rounded irregular stone",mesh)
    bpy.context.collection.objects.link(obj)
    obj.location=loc
    for m in MATS: mesh.materials.append(m)
    for f in mesh.polygons:
        f.material_index=1 if f.normal.z<-.25 else 2 if f.normal.z>.65 and rng.random()<.5 else 0
        f.use_smooth=True
    if iron:
        candidates=[f for f in mesh.polygons if -.3<f.normal.z<.75 and f.area>h*h*.012]
        candidates.sort(key=lambda f: f.normal.y)
        for f in candidates[:max(2,len(candidates)//5)] + candidates[-max(1,len(candidates)//7):]:
            f.material_index=3
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    if hasattr(mesh, "use_auto_smooth"):
        mesh.use_auto_smooth = True
        mesh.auto_smooth_angle = math.pi
    bevel=obj.modifiers.new("Soft eroded edges","BEVEL")
    bevel.width=min(w,d,h)*.035
    bevel.segments=2
    bevel.limit_method="ANGLE"
    bevel.angle_limit=.24
    bevel.harden_normals=True
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    normals=obj.modifiers.new("Broad sculpted face normals","WEIGHTED_NORMAL")
    normals.keep_sharp=True
    normals.weight=50
    bpy.ops.object.modifier_apply(modifier=normals.name)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(island_margin=.025)
    bpy.ops.object.mode_set(mode="OBJECT")
    return obj

def export(name):
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    assert meshes and all(len(o.data.polygons)>0 for o in meshes), name
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:o.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0]
    if len(meshes)>1:bpy.ops.object.join()
    o=bpy.context.object
    o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",
        add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE",use_mesh_modifiers=True)
    print("EXPORTED",name,len(o.data.polygons),"polygons")
    clear()

clear()
sizes=[(1.10,.93,.94),(1.00,1.09,1.00),(1.16,.92,.91)]
for i,size in enumerate(sizes):
    rock(821+i*91,(0,0,0),size)
    export("rock_boulder_"+str(i))
    rock(821+i*91,(0,0,0),size,True)
    export("rock_iron_"+str(i))
    for j,(x,y,w,d,h) in enumerate([(-.17,.015,.29,.24,.18),(.13,-.045,.25,.21,.15),(.025,.18,.16,.14,.10)]):
        rock(1201+i*43+j*17,(x,y,0),(w,d,h))
    export("rock_pebbles_"+str(i))
rock(39,(0,0,0),(.30,.25,.20))
export("rock_stone_drop")
rock(71,(0,0,0),(.31,.28,.22),True)
export("rock_ore_drop")
assert len(list(OUT.glob("rock_*.fbx")))==11
