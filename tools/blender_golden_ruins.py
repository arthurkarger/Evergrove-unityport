"""Modular golden woodland sanctuary: chipped ashlar, gothic windows, climbing ivy, treasure chest."""
import bpy, math, random
from pathlib import Path
from mathutils import Vector
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/RuinArt"
OUT.mkdir(parents=True,exist_ok=True)
rng=random.Random(73019)
STONE=["908c7d","a39c89","817d70","b0a48c","938875"]
MOSS=["62784b","7c8b51","8b945e"]
def mat(hex):
    key="C"+hex
    m=bpy.data.materials.get(key) or bpy.data.materials.new(key)
    m.diffuse_color=tuple(int(hex[i:i+2],16)/255 for i in (0,2,4))+(1,)
    return m
def reset():
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
def box(name,loc,dim,col,bevel=.025,angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object;o.name=name;o.dimensions=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        m=o.modifiers.new("Worn stone edge","BEVEL");m.width=bevel;m.segments=2
        bpy.ops.object.modifier_apply(modifier=m.name)
    o.rotation_euler.z=angle;o.data.materials.append(mat(col))
    return o
def tube(points,r,col):
    cu=bpy.data.curves.new("Root vine","CURVE");cu.dimensions="3D";cu.bevel_depth=r;cu.bevel_resolution=1;cu.resolution_u=1
    sp=cu.splines.new("POLY");sp.points.add(len(points)-1)
    for p,co in zip(sp.points,points):p.co=(*co,1)
    ob=bpy.data.objects.new("Climbing vine",cu);bpy.context.collection.objects.link(ob);ob.data.materials.append(mat(col))
    bpy.context.view_layer.objects.active=ob;ob.select_set(True);bpy.ops.object.convert(target="MESH");ob.select_set(False)
def arch(cx,cy,z0,r,depth,thickness,segments=11):
    for i in range(segments):
        a=math.pi*i/segments+.015;b=math.pi*(i+1)/segments-.015
        vs=[(cx+rr*math.cos(t),cy+dy,z0+rr*math.sin(t)) for dy in (-depth/2,depth/2) for rr,t in ((r,a),(r+thickness,a),(r+thickness,b),(r,b))]
        m=bpy.data.meshes.new("Voussoir");m.from_pydata(vs,[],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]);m.update()
        o=bpy.data.objects.new("Carved arch stone",m);bpy.context.collection.objects.link(o);m.materials.append(mat(rng.choice(STONE)))
        bevel=o.modifiers.new("Chipped edge","BEVEL");bevel.width=.018;bevel.segments=2
        bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=bevel.name)
def ivy(x,y,height):
    pts=[]
    for i in range(12):
        z=.13+height*i/11;xx=x+.12*math.sin(i*.88);pts.append((xx,y,z))
        if i%2==0:
            for side in (-1,1):
                leaf=box("Ivy leaf",(xx+side*.075,y-.016,z),(.15,.024,.13),rng.choice(MOSS),.012)
                leaf.rotation_euler.y=side*.55
    tube(pts,.022,"645843")
def export(name):
    bpy.ops.object.select_all(action="SELECT")
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    bpy.context.view_layer.objects.active=meshes[0];bpy.ops.object.join()
    o=bpy.context.object;o.name=name
    bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type="ORIGIN_CURSOR");bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    o.data.calc_loop_triangles();print(name,len(o.data.loop_triangles),"triangles")
    op=bpy.ops.export_scene.fbx;keys={p.identifier for p in op.get_rna_type().properties}
    p=OUT/(name+".fbx")
    args=dict(filepath=str(p),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
    assert "FINISHED" in op(**{k:v for k,v in args.items() if k in keys})
    assert p.stat().st_size>1024 and p.open("rb").read(23).startswith(b"Kaydara FBX Binary")
# Back wall: two open arched bays with weathered mouldings and broken top courses.
reset()
for row in range(8):
    z=.20+row*.36
    for x in (-2.24,-1.96,0,1.96,2.24):
        if row>=6 and (x==2.24 or (row==7 and x in (-1.96,0))):continue
        w=.29 if abs(x)>1 else .36
        box("Ashlar",(x,0,z),(w,.48,.34),rng.choice(STONE),.035)
for cx in (-1.03,1.03):
    arch(cx,0,1.49,.73,.48,.23)
    for x in (cx-.84,cx+.84):
        for j in range(4):box("Window jamb",(x,0,.18+j*.36),(.22,.56,.34),rng.choice(STONE),.018)
    box("Window sill",(cx,0,.11),(1.71,.63,.22),"a39c89",.035)
for x in (-2.13,0,2.13):
    box("Plinth",(x,0,.12),(.60,.75,.24),"817d70",.04)
    box("Capital",(x,0,1.45),(.54,.64,.15),"a39c89",.025)
for x,z in [(-2.12,2.85),(-1.72,2.64),(-.44,2.63),(.28,2.75),(1.72,2.66)]:
    box("Broken coping",(x,0,z),(.49,.57,.25),rng.choice(STONE),.05)
ivy(-2.08,-.30,2.38);ivy(1.87,-.30,1.9)
export("ruin_arch_wall")
# Short crumbling wall, usable at a right angle.
reset()
for row in range(5):
    for j in range(5-row//2):
        x=-.84+j*.42+(.09 if row%2 else 0)
        box("Broken ashlar",(x,0,.15+row*.30),(.40,.48,.285),rng.choice(STONE),.035)
box("Wall foot",(0,0,.07),(2.05,.65,.14),"817d70")
ivy(-.72,-.26,1.15)
export("ruin_side_wall")
reset()
for i in range(5):
    box("Worn stair",(0,-.58+i*.29,.065+i*.065),(1.60, .36, .13+i*.13),rng.choice(STONE),.045)
export("ruin_steps")
reset()
for i in range(7):
    box("Fallen masonry",((rng.random()-.5)*1.2,(rng.random()-.5)*.70,.13),(.24+rng.random()*.26,.23+rng.random()*.22,.24),rng.choice(STONE),.035,rng.random()*2)
export("ruin_rubble")
# Chest meshes have common ground pivot: visible opened state with hinged wooden lid.
for opened in (False,True):
    reset()
    box("Cedar chest",(0,0,.27),(.87,.52,.48),"80553c",.065)
    for x in (-.30,.30):
        box("Bronze strap",(x,-.268,.27),(.085,.035,.46),"bd965b",.012)
    box("Bronze latch",(0,-.28,.40),(.13,.045,.13),"e1b96a",.018)
    if opened:
        box("Dark interior",(0,0,.515),(.72,.40,.055),"392d26",.025)
        lid=box("Raised lid",(0,.31,.77),(.89,.55,.16),"9d6b44",.06);lid.rotation_euler.x=1.20
    else:
        box("Rounded lid",(0,0,.57),(.91,.56,.20),"9d6b44",.085)
    export("ruin_chest_open" if opened else "ruin_chest_closed")
# White meadow flower clump, multiple flower heads in one mesh.
reset()
for i in range(8):
    x=(rng.random()-.5)*.65;y=(rng.random()-.5)*.60;h=.19+rng.random()*.22
    tube([(x,y,0),(x+.02,y,h)],.011,"68844d")
    for j in range(5):
        a=j*math.tau/5
        o=box("White petal",(x+.02+math.cos(a)*.043,y+math.sin(a)*.043,h),(.073,.045,.023),"f5f0d9",.009);o.rotation_euler.z=a
    box("Flower center",(x+.02,y,h+.013),(.042,.042,.024),"e6bf70",.009)
export("ruin_white_flowers")
