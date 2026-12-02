"""Generate original cottagecore geometry from independently authored model recipes."""
import bpy, json, math, random, struct, zlib, os, hashlib
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/"Assets/Resources/CottageArt";OUT.mkdir(parents=True,exist_ok=True)
TEX=OUT/"Textures";TEX.mkdir(exist_ok=True)
catalog=json.loads((ROOT/"tools/cottagecore_catalog.json").read_text())
all_catalog=catalog
batch=os.environ.get("COTTAGE_BATCH","all")
assert batch in ("all","1","2"),batch
if batch!="all":catalog=catalog[:26] if batch=="1" else catalog[26:]
item_id=os.environ.get("COTTAGE_ITEM")
if item_id:
    catalog=[item for item in catalog if item["id"]==item_id]
    assert len(catalog)==1,item_id
bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(hex,kind):
    name="C"+hex+"_"+kind
    m=bpy.data.materials.get(name)
    if m is None:
        m=bpy.data.materials.new(name)
        m.diffuse_color=tuple(int(hex[i:i+2],16)/255 for i in (0,2,4))+(1,)
    return m
def finish(o,hex,kind,smooth=False):
    o.data.materials.append(mat(hex,kind))
    if smooth:
        for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
def part(s):
    if s[0]=="b":
        _,x,y,z,w,d,h,hex,kind,rot=s
        bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
        o=bpy.context.object;o.dimensions=(w,d,h)
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        o.rotation_euler.y=rot
        width=min(.018,min(w,d,h)*.17)
        if width>.002 and min(w,d,h)>.055:
            m=o.modifiers.new("Soft silhouette","BEVEL");m.width=width;m.segments=1
            bpy.ops.object.modifier_apply(modifier=m.name)
        finish(o,hex,kind)
    elif s[0]=="e":
        _,x,y,z,w,d,h,hex,kind=s
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,location=(x,y,z))
        o=bpy.context.object;o.scale=(w,d,h);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        finish(o,hex,kind,True)
    else:
        _,x,y,z,X,Y,Z,a,c,hex,kind=s
        v=Vector((x,y,z));u=Vector((X,Y,Z));q=u-v
        if q.length<.001:return
        bpy.ops.mesh.primitive_cone_add(vertices=12,radius1=a,radius2=c,depth=q.length,location=(v+u)/2)
        o=bpy.context.object;o.rotation_mode="QUATERNION";o.rotation_quaternion=q.to_track_quat("Z","Y")
        finish(o,hex,kind,True)
def png(path,kind):
    n=256;rng=random.Random(217+sum(map(ord,kind)))
    def sample(x,y):
        u=x/n*math.tau;v=y/n*math.tau
        if kind=="wood":f=.94+.035*math.sin(18*u+2*math.sin(v)+.6*math.sin(3*v))+.025*math.cos(8*u+math.sin(v))
        elif kind=="linen":f=.94+.034*math.cos(64*u)*math.cos(64*v)
        elif kind=="brick":f=.94-.18*(x%64<3 or (y+(x//64%2)*32)%64<3)
        elif kind in ("stone","soil","bread"):f=.94+.025*math.sin(13*u+11*v)+.025*math.cos(8*v-6*u)
        elif kind=="metal":f=.96+.025*math.sin(32*v)
        else:f=.97+.012*math.cos(4*u+5*v)
        return int(max(0,min(255,(f+rng.uniform(-.025,.025))*255)))
    raw=b"".join(b"\0"+bytes(sample(x,y) for x in range(n)) for y in range(n))
    def chunk(t,d):return struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d)&0xffffffff)
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",n,n,8,0,0,0,0))+chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b""))
for kind in sorted({s[8] if s[0] in ("e","b") else s[10] for a in all_catalog for s in a["parts"]}):
    if kind!="plain" and not (TEX/(kind+".png")).is_file():png(TEX/(kind+".png"),kind)
audit={}
for item in catalog:
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
    for s in item["parts"]:part(s)
    obs=[o for o in bpy.context.scene.objects if o.type=="MESH"];assert obs,item["id"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join()
    o=bpy.context.object;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    o.name="cottage_"+item["id"];o.data.calc_loop_triangles()
    count=len(o.data.loop_triangles);assert count<=6500,(o.name,count)
    audit[item["id"]]={"triangles":count,"materials":len(o.data.materials)}
    final=OUT/(o.name+".fbx")
    tmp=OUT/(o.name+".tmp.fbx")
    try:
        bpy.ops.export_scene.fbx(filepath=str(tmp),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False)
        assert tmp.stat().st_size>100 and tmp.read_bytes().startswith(b"Kaydara FBX Binary"),o.name
        tmp.replace(final)
    finally:
        if tmp.exists():tmp.unlink()
    audit[item["id"]]["model_sha256"]=hashlib.sha256(final.read_bytes()).hexdigest()
    print(o.name,count,flush=True)
if item_id:
    records=OUT/"Audit";records.mkdir(exist_ok=True)
    (records/(item_id+".json")).write_text(json.dumps(audit[item_id],indent=2)+"\n")
else:
    (OUT/("audit.json" if batch=="all" else "audit_batch_"+batch+".json")).write_text(json.dumps(audit,indent=2)+"\n")
