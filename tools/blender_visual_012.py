"""Generate Evergrove 0.1.2 low-poly, smoothly shaded Blender FBX assets.
Run: blender -b -t 2 --python tools/blender_visual_012.py
Output is imported directly from Unity Resources/Visual012.
"""
import bpy
import math
import random
from pathlib import Path
from mathutils import Vector

OUT = Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "Visual012"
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
DARK = mat("LeafDark", (.12,.29,.10))
ROOF = mat("Roof", (.20,.36,.42))
PLASTER = mat("Plaster", (.83,.67,.42))
GLASS = mat("Glass", (.32,.58,.65))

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

def organic_blob(loc, scale, material, phase):
    o=ellipsoid(loc,scale,material,16,10)
    for v in o.data.vertices:
        p=v.co
        factor=1+.045*math.sin(p.x*13+phase)*math.cos(p.z*11+phase)+.03*math.sin(p.y*17+p.z*5)
        v.co*=factor
    return o

def broadleaf(name, fruit=False, tall=False):
    height=1.68 if tall else 1.48
    branch((0,0,-.04),(.04,.02,height),.20,.09,WOOD)
    for i in range(5):
        a=i*math.tau/5
        branch((0,0,.22),(.32*math.cos(a),.32*math.sin(a),.025),.09,.035,WOOD,9)
        branch((0,0,height*.65),(.53*math.cos(a),.53*math.sin(a),height+.3),.08,.035,WOOD,9)
    organic_blob((0,0,height+.60),(.87,.81,.85),LEAF,.2)
    for i in range(9):
        a=i*math.tau/9+.2
        z=height+.38+.20*math.sin(i*1.7)
        organic_blob((.59*math.cos(a),.53*math.sin(a),z),(.52,.48,.53),LEAF if i%4 else DARK,i*.6)
    for i in range(5):
        a=i*math.tau/5
        organic_blob((.36*math.cos(a),.35*math.sin(a),height+1.04+.1*math.sin(i)),(.43,.42,.49),LIGHT if i%3==0 else LEAF,i)
    if fruit:
        for i in range(5):
            a=i*math.tau/5
            ellipsoid((.95*math.cos(a),.87*math.sin(a),height+.34+.13*math.sin(i)),(.13,.125,.12),APPLE,12,8)
            branch((.95*math.cos(a),.87*math.sin(a),height+.43+.13*math.sin(i)),(.95*math.cos(a)+.02,.87*math.sin(a),height+.52+.13*math.sin(i)),.017,.012,WOOD,7)
    export(name)

def pine_tier(z,r,h,material,phase):
    # Rounded, gently scalloped silhouette, not a sharp cone.
    profile=[(0,.72),(.10,1),(.23,.93),(.43,.68),(.64,.43),(.83,.20),(1,.025)]
    n=24
    vs=[]; fs=[]
    for y,rad in profile:
        for i in range(n):
            a=i*math.tau/n
            scallop=1+.07*math.sin(a*7+phase)*(1-y)+.025*math.cos(a*3+phase)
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
    for i,(z,r,h) in enumerate([(.52,.98,1.23),(1.04,.79,1.15),(1.55,.58,1.1),(2.0,.36,.87)]):
        pine_tier(z,r,h,NEEDLES[min(i,2)],i*.8)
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
    for i in range(6):
        x=-.27+i*.108
        ellipsoid((x,-.23,.11+.045*math.sin(i*.7)),(.115,.23,.13),HAIR,16,10,rot=(0,.24,-.32))
    ellipsoid((-.32,.02,-.06),(.095,.18,.19),HAIR,16,10)
    ellipsoid((.32,.02,-.04),(.09,.18,.16),HAIR,16,10)
    export("character_hair")

def box(loc, size, material, bevel=.025, rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object
    o.dimensions=size
    o.rotation_euler=rot
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new("Rounded edges","BEVEL");mod.width=bevel;mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(o,material)

def cottage(name, width, depth, accent):
    # A complete small house with a visible front, modeled rather than texture-only.
    box((0,0,.14),(width+.16,depth+.16,.28),STONE,.045)
    box((0,0,1.10),(width,depth,1.92),PLASTER,.055)
    top=2.02
    vs=[(-width/2,-depth/2,top),(width/2,-depth/2,top),(0,-depth/2,top+.83),
        (-width/2,depth/2,top),(width/2,depth/2,top),(0,depth/2,top+.83)]
    mesh=bpy.data.meshes.new("Gable");mesh.from_pydata(vs,[],[(0,1,2),(5,4,3),(0,3,4,1),(0,2,5,3),(1,4,5,2)]);mesh.update()
    o=bpy.data.objects.new("Gable",mesh);bpy.context.collection.objects.link(o);o.data.materials.append(PLASTER)
    angle=math.atan2(.83,width/2)
    slope=math.sqrt((width/2)**2+.83**2)+.26
    for side in [-1,1]:
        box((side*width/4,0,top+.42),(slope,depth+.36,.14),ROOF,.025,rot=(0,side*angle,0))
        for row in range(4):
            frac=(row+.5)/4
            x=side*width/2*frac
            z=top+.83*(1-frac)+.095
            box((x,0,z),(.10,depth+.37,.05),ROOF,.014,rot=(0,side*angle,0))
    box((0,0,top+.88),(.14,depth+.4,.12),ROOF,.025)
    for x in [-width/2+.08,width/2-.08]:
        for y in [-depth/2+.03,depth/2-.03]:
            box((x,y,1.14),(.14,.15,1.91),WOOD,.02)
    box((0,-depth/2-.035,.89),(.66,.11,1.43),WOOD,.05)
    box((0,-depth/2-.11,.89),(.53,.08,1.28),WOOD,.035)
    ellipsoid((.18,-depth/2-.17,.89),(.048,.038,.048),STONE,10,6)
    box((0,-depth/2-.27,.11),(.91,.49,.20),STONE,.04)
    for x in [-width*.31,width*.31]:
        box((x,-depth/2-.055,1.31),(.61,.10,.62),WOOD,.028)
        box((x,-depth/2-.115,1.31),(.47,.035,.47),GLASS,.014)
        box((x,-depth/2-.14,1.31),(.045,.04,.48),WOOD,.006)
        box((x,-depth/2-.14,1.31),(.48,.04,.045),WOOD,.006)
        box((x,-depth/2-.15,.98),(.69,.28,.11),WOOD,.018)
    box((width*.28,depth*.21,top+.55),(.34,.34,.72),STONE,.035)
    box((width*.28,depth*.21,top+.94),(.44,.44,.12),STONE,.025)
    export(name)

clear()
broadleaf("tree")
broadleaf("tree_alt",tall=True)
broadleaf("fruit_tree",True)
pine()
shrub()
flowers()
stones()
hair()
cottage("house_628693",2.55,2.15,0)
cottage("house_b76349",2.75,2.00,1)
cottage("house_577453",2.40,2.35,2)
print("Evergrove Blender visual assets generated:",OUT)
