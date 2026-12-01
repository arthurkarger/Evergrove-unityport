"""Abandoned coastal lighthouse, stylized weathered masonry and dark lantern.
Blender Z-up, meters. Exports joined meshes with palette-coded materials."""
import bpy, math, random
from pathlib import Path
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/CoastalArt"
OUT.mkdir(parents=True,exist_ok=True)
rng=random.Random(91529)
TAU=math.tau
def material(code):
    name="C"+code
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color=tuple(int(code[i:i+2],16)/255 for i in (0,2,4))+(1,)
    return m
def attach(o,code):
    o.data.materials.append(material(code));return o
def box(name,loc,size,code,bevel=.02,rotation=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object;o.name=name;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        m=o.modifiers.new("Soft weathered edges","BEVEL");m.width=bevel;m.segments=2
        bpy.ops.object.modifier_apply(modifier=m.name)
    o.rotation_euler.z=rotation
    return attach(o,code)
def lathe(name,profile,code,n=48):
    verts=[(r*math.cos(a*TAU/n),r*math.sin(a*TAU/n),z) for r,z in profile for a in range(n)]
    faces=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(profile)-1) for i in range(n)]
    faces += [tuple(reversed(range(n))),tuple((len(profile)-1)*n+i for i in range(n))]
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);attach(o,code)
    for p in mesh.polygons:p.use_smooth=len(p.vertices)==4
    return o
def radial_box(name,r,a,z,width,depth,height,code,bevel=.015):
    return box(name,(r*math.cos(a),r*math.sin(a),z),(depth,width,height),code,bevel,a)
def rod(name,p,q,r,code):
    from mathutils import Vector
    p,q=Vector(p),Vector(q);d=q-p
    bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=r,depth=d.length,location=(p+q)*.5)
    o=bpy.context.object;o.name=name;o.rotation_mode="QUATERNION";o.rotation_quaternion=d.to_track_quat("Z","Y")
    return attach(o,code)
def reset():
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
reset()
# Thick weathered foundation; tapered, segmented tower with faded red bands.
lathe("Stone foundation",[(1.73,0),(1.73,.17),(1.56,.23),(1.53,.43),(1.40,.48)],"8a887a",48)
lathe("Lower limewashed masonry",[(1.33,.48),(1.29,.64),(1.12,2.23)],"d6cbb1",64)
lathe("Faded brick red band",[(1.12,2.23),(1.00,3.18)],"a96a59",64)
lathe("Upper limewashed masonry",[(1.00,3.18),(.87,4.57)],"e0d3b8",64)
lathe("Faded upper stripe",[(.87,4.57),(.80,5.18)],"ad705c",64)
lathe("Crown stone",[(.8,5.18),(.94,5.24),(.94,5.38),(1.33,5.43),(1.35,5.56),(1.23,5.61)],"979084",48)
# Broken masonry patches, lintels and blocked slit windows.
for j in range(10):
    z=.73+j*.42;r=1.29-(z-.64)*.116
    for i in range(3):
        a=rng.uniform(0,TAU)
        radial_box("Exposed stone",r+.005,a,z+rng.uniform(-.14,.14),rng.uniform(.17,.35),.035,rng.uniform(.12,.21),rng.choice(["aaa18d","c0ad93","b8b09b","95776a"]),.018)
for z,a in [(2.0,1.6),(3.65,0.15),(4.4,3.95)]:
    r=1.29-(z-.64)*.116
    radial_box("Window stone frame",r+.015,a,z,.38,.12,.65,"978a74",.035)
    radial_box("Dark slit",r+.09,a,z,.23,.045,.47,"354340",.025)
    radial_box("Weathered shutter",r+.12,a,z+.03,.10,.045,.48,"806c54",.012)
# Entrance faces local -Y, closed boards, cracked step.
a=-math.pi/2
radial_box("Recessed entrance",1.30,a,1.12,.82,.16,1.38,"837866",.055)
radial_box("Sealed dark doorway",1.40,a,1.13,.61,.065,1.18,"443d34",.03)
for i in range(4):
    box("Old vertical door plank",(-.23+i*.15,-1.475,1.10),(.135,.075,1.12),rng.choice(["81705a","72614d","97846b"]),.014)
board=box("Broken diagonal board",(0,-1.53,1.12),(.95,.07,.14),"a18b6e",.018)
board.rotation_euler.y=.24
box("Stone threshold",(0,-1.52,.15),(1.04,.74,.24),"989281",.04)
# Lantern room: old dark unlit glazing, metal ribs and missing panes.
lathe("Lantern floor",[(1.10,5.60),(1.10,5.72),(.92,5.78)],"6b7771",40)
lathe("Lantern lower wall",[(.85,5.75),(.85,5.95)],"65736d",32)
for i in range(12):
    a=i*TAU/12
    radial_box("Iron mullion",.84,a,6.36,.065,.07,.90,"52635e",.012)
    if i not in (1,2,8):
        radial_box("Cloudy dark glazing",.819,a+TAU/24,6.35,.405,.035,.77,rng.choice(["536c6c","607777","74847b"]),.012)
# Old unlit lamp apparatus, no emissive surface or light source.
lathe("Rusty lamp base",[(.26,5.78),(.26,5.91),(.15,6.04),(.18,6.14)],"716550",24)
lathe("Dark lens",[(.18,6.14),(.25,6.25),(.25,6.48),(.18,6.59)],"a29877",32)
lathe("Roof trim",[(.88,6.77),(1.06,6.79),(1.06,6.90),(.99,6.94)],"4c6059",48)
lathe("Oxidized copper roof",[(.99,6.94),(.84,7.17),(.55,7.40),(.23,7.56),(.07,7.61)],"56746b",48)
lathe("Roof finial",[(.08,7.6),(.10,7.69),(.045,7.76),(.015,7.92)],"697b6b",24)
# Gaps in balcony railing and broken posts.
for i in range(16):
    a=i*TAU/16;b=(i+1)*TAU/16
    if i in (3,4,10):continue
    height=.36 if i==9 else .60
    radial_box("Rusty railing post",1.22,a,5.61+height/2,.06,.06,height,"64685d",.009)
    if i not in (2,8,9,15):
        rod("Balcony rail",(1.22*math.cos(a),1.22*math.sin(a),6.20),(1.22*math.cos(b),1.22*math.sin(b),6.20),.026,"77796b")
# Damp foundation growth, vines and detached masonry around the entrance.
for side in (-1,1):
    points=[]
    for i in range(11):
        z=.28+i*.17;a=-1.05 if side>0 else -2.12
        a+=.09*math.sin(i*.8)
        r=1.37-(z-.48)*.09
        p=(r*math.cos(a),r*math.sin(a),z);points.append(p)
        if i:
            rod("Climbing root",points[-2],p,.017,"6c6b4b")
        if i%2==0:
            radial_box("Coastal ivy",r+.018,a,z,.17,.035,.13,rng.choice(["778c57","8b9a63","61794d"]),.015)
for i in range(8):
    a=rng.uniform(0,TAU);r=rng.uniform(1.42,1.60)
    radial_box("Moss at stone foot",r,a,.23,.29,.13,.14,rng.choice(["7c8c5c","8d9468","6d8054"]),.035)
bpy.ops.object.select_all(action="SELECT")
bpy.context.view_layer.objects.active=next(o for o in bpy.context.scene.objects if o.type=="MESH")
bpy.ops.object.join()
o=bpy.context.object;o.name="abandoned_lighthouse"
bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
o.data.calc_loop_triangles()
assert 3500 < len(o.data.loop_triangles) < 28000, len(o.data.loop_triangles)
assert 7.8<o.dimensions.z<8.1 and 3.3<o.dimensions.x<3.7, tuple(o.dimensions)
op=bpy.ops.export_scene.fbx
supported={p.identifier for p in op.get_rna_type().properties}
def export(name):
    p=OUT/(name+".fbx")
    args=dict(filepath=str(p),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
    assert "FINISHED" in op(**{k:v for k,v in args.items() if k in supported})
    assert p.stat().st_size>1024 and p.open("rb").read(23).startswith(b"Kaydara FBX Binary")
    print(name,len(o.data.loop_triangles),"triangles",tuple(o.dimensions),flush=True)
export("abandoned_lighthouse")
mod=o.modifiers.new("Distant coastal silhouette","DECIMATE");mod.ratio=.34
bpy.ops.object.modifier_apply(modifier=mod.name);o.data.calc_loop_triangles()
export("abandoned_lighthouse_lod")
