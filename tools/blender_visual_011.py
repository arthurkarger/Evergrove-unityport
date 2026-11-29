"""Generate Evergrove 0.1.1 low-poly, smoothly shaded Blender FBX assets.
Run: blender -b -t 2 --python tools/blender_visual_011.py
Output is imported directly from Unity Resources/Visual011.
"""
import bpy
import math
import random
from pathlib import Path
from mathutils import Vector

OUT = Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "Visual011"
OUT.mkdir(parents=True, exist_ok=True)
rng = random.Random(731)
materials = {}
def mat(name, color):
    if name not in materials:
        m = bpy.data.materials.new(name)
        m.diffuse_color = (*color, 1)
        materials[name] = m
    return materials[name]

WOOD = mat("Wood", (.32,.18,.09))
LEAF = mat("Leaf", (.22,.43,.10))
LIGHT = mat("LeafLight", (.37,.58,.17))
NEEDLES = [mat("Needles"+str(i), c) for i,c in enumerate([(.15,.30,.15),(.23,.42,.19),(.32,.52,.22)])]
APPLE = mat("Apple", (.73,.18,.075))
PINK = mat("PetalPink", (.91,.43,.48))
CREAM = mat("PetalCream", (.94,.85,.60))
GOLD = mat("FlowerCenter", (.93,.58,.12))
STONE = mat("Stone", (.46,.48,.43))
HAIR = mat("Hair", (.22,.105,.045))

def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

def finish(o, material):
    o.data.materials.append(material)
    for p in o.data.polygons:
        p.use_smooth = True
    return o

def ellipsoid(loc, scale, material, seg=16, rings=10, rot=(0,0,0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, location=loc)
    o=bpy.context.object
    o.scale=scale
    o.rotation_euler=rot
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, material)

def branch(a,b,r1,r2,material,verts=12):
    a,b=Vector(a),Vector(b)
    d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=verts,radius1=r1,radius2=r2,depth=d.length,location=(a+b)/2)
    o=bpy.context.object
    o.rotation_mode="QUATERNION"
    o.rotation_quaternion=d.to_track_quat("Z","Y")
    return finish(o,material)

def export(name):
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    if not meshes:
        raise RuntimeError("empty asset "+name)
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0]
    bpy.ops.object.join()
    o=bpy.context.object
    o.name=name
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",
        add_leaf_bones=False,bake_anim=False,mesh_smooth_type="OFF",use_mesh_modifiers=True)
    print("EXPORTED",name,len(o.data.polygons),"faces")
    clear()

def broadleaf(name, fruit=False):
    branch((0,0,0),(.03,.01,1.55),.18,.095,WOOD)
    for a in [0,2.1,4.2]:
        branch((0,0,1.05),(.49*math.cos(a),.49*math.sin(a),1.91),.075,.035,WOOD)
    ellipsoid((0,0,2.05),(.88,.81,.85),LEAF,20,12)
    for i in range(6):
        a=i*math.tau/6+.16
        z=1.90+.12*math.sin(i*2.1)
        ellipsoid((.55*math.cos(a),.53*math.sin(a),z),(.58,.54,.62),LIGHT if i%3==0 else LEAF,16,10)
    ellipsoid((-.19,.1,2.59),(.56,.52,.51),LIGHT,16,10)
    if fruit:
        for i in range(5):
            a=i*math.tau/5
            ellipsoid((.94*math.cos(a),.88*math.sin(a),1.87+.18*math.sin(i)),(.115,.115,.125),APPLE,12,8)
    export(name)

def pine_tier(z,r,h,material,phase):
    # Rounded, gently scalloped silhouette, not a sharp cone.
    profile=[(0,.72),(.10,1),(.23,.93),(.43,.68),(.64,.43),(.83,.20),(1,.025)]
    n=24
    vs=[]; fs=[]
    for y,rad in profile:
        for i in range(n):
            a=i*math.tau/n
            scallop=1+.035*math.sin(a*5+phase)*(1-y)
            vs.append((r*rad*scallop*math.cos(a),r*rad*scallop*math.sin(a),z+y*h))
    fs.append(tuple(reversed(range(n))))
    for j in range(len(profile)-1):
        for i in range(n):
            fs.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
    fs.append(tuple(range((len(profile)-1)*n,len(profile)*n)))
    mesh=bpy.data.meshes.new("Pine tier");mesh.from_pydata(vs,[],fs);mesh.update()
    o=bpy.data.objects.new("Pine tier",mesh);bpy.context.collection.objects.link(o)
    finish(o,material)

def pine():
    branch((0,0,0),(0,0,2.55),.16,.065,WOOD)
    for i,(z,r,h) in enumerate([(.6,.95,1.35),(1.17,.74,1.22),(1.72,.54,1.14)]):
        pine_tier(z,r,h,NEEDLES[i],i*.8)
    export("pine")

def shrub():
    for i in range(5):
        a=i*math.tau/5
        ellipsoid((.23*math.cos(a),.23*math.sin(a),.29),(.34,.34,.32),LIGHT if i%2==0 else LEAF,14,8)
    ellipsoid((0,0,.46),(.36,.36,.34),LEAF,16,10)
    export("shrub")

def flowers():
    for i in range(4):
        a=i*math.tau/4
        x,y=.13*math.cos(a),.13*math.sin(a)
        h=.29+rng.random()*.14
        branch((x,y,0),(x+.02,y,h),.013,.009,LEAF,8)
        ellipsoid((x+.045,y,.14),(.09,.028,.019),LEAF,10,6,rot=(0,.38,a))
        for j in range(5):
            ang=j*math.tau/5
            ellipsoid((x+.02+.052*math.cos(ang),y+.052*math.sin(ang),h),(.055,.033,.018),PINK if i%2==0 else CREAM,10,6,rot=(0,0,ang))
        ellipsoid((x+.02,y,h+.012),(.033,.033,.024),GOLD,10,6)
    export("wildflowers")

def stones():
    for i in range(3):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(i*.19-.19,math.sin(i*1.9)*.09,.08+i*.017))
        o=bpy.context.object
        o.scale=(.13+i*.015,.12,.085+i*.018)
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        finish(o,STONE)
    export("river_stones")

def hair():
    # Swept, rounded cap with layered sculpted locks; -Y is the character front.
    ellipsoid((0,.025,.10),(.40,.36,.24),HAIR,24,14)
    ellipsoid((0,.14,-.015),(.37,.23,.23),HAIR,20,12)
    for i in range(5):
        x=-.26+i*.13
        ellipsoid((x,-.21,.095+(.04 if i==2 else 0)),(.145,.20,.12),HAIR,16,10,rot=(0,.15,-.22))
    ellipsoid((-.32,.02,-.06),(.095,.18,.19),HAIR,16,10)
    ellipsoid((.32,.02,-.04),(.09,.18,.16),HAIR,16,10)
    export("character_hair")

clear()
broadleaf("tree")
broadleaf("fruit_tree",True)
pine()
shrub()
flowers()
stones()
hair()
print("Evergrove Blender visual assets generated:",OUT)
