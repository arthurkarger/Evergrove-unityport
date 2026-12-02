"""Cottagecore V2: individually revised recipes, rounded meshes and material-specific textures."""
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
        width=min(.045 if kind=="linen" else .032,min(w,d,h)*(.32 if kind=="linen" else .22))
        if width>.002 and min(w,d,h)>.055:
            m=o.modifiers.new("Soft silhouette","BEVEL");m.width=width;m.segments=3
            bpy.ops.object.modifier_apply(modifier=m.name)
        finish(o,hex,kind)
        for face in o.data.polygons:face.use_smooth=True
        m=o.modifiers.new("Weighted surface normals","WEIGHTED_NORMAL");m.keep_sharp=True
        bpy.ops.object.modifier_apply(modifier=m.name)
    elif s[0]=="e":
        _,x,y,z,w,d,h,hex,kind=s
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24 if max(w,d,h)>.075 else 16,ring_count=12 if max(w,d,h)>.075 else 8,location=(x,y,z))
        o=bpy.context.object;o.scale=(w,d,h);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        finish(o,hex,kind,True)
    else:
        _,x,y,z,X,Y,Z,a,c,hex,kind=s
        v=Vector((x,y,z));u=Vector((X,Y,Z));q=u-v
        if q.length<.001:return
        bpy.ops.mesh.primitive_cone_add(vertices=24 if max(a,c)>.045 else 16,radius1=a,radius2=c,depth=q.length,location=(v+u)/2)
        o=bpy.context.object;o.rotation_mode="QUATERNION";o.rotation_quaternion=q.to_track_quat("Z","Y")
        finish(o,hex,kind,True)
        if max(a,c)>.025 and q.length>.035:
            m=o.modifiers.new("Rounded rim","BEVEL");m.width=min(.012,max(a,c)*.15,q.length*.12);m.segments=2
            bpy.ops.object.modifier_apply(modifier=m.name)
            m=o.modifiers.new("Weighted normals","WEIGHTED_NORMAL");m.keep_sharp=True
            bpy.ops.object.modifier_apply(modifier=m.name)
def png(path,kind):
    n=512;rng=random.Random(1247+sum(map(ord,kind)))
    def sample(x,y):
        u=x/n*math.tau;v=y/n*math.tau
        if kind=="wood":
            warp=.85*math.sin(v)+.3*math.sin(3*v)+.15*math.cos(5*u+v)
            f=.91+.045*math.sin(12*u+warp)+.018*math.cos(36*u+2*warp)+.014*math.cos(5*u-2*v)
        elif kind=="linen":
            f=.93+.027*math.cos(72*u)*math.cos(72*v)+.012*math.cos(144*u)+.012*math.cos(144*v)
        elif kind=="brick":
            mortar=(y%64<3 or (x+(y//64%2)*64)%128<3)
            f=.90-.13*mortar+.025*math.sin(9*u+7*v)+.015*math.cos(31*u-13*v)
        elif kind=="stone":
            f=.91+.034*math.sin(3*u+4*v)+.018*math.cos(11*u-7*v)+.012*math.sin(29*u+19*v)
        elif kind=="soil":
            f=.88+.045*math.sin(11*u+13*v)+.025*math.cos(23*u-17*v)
        elif kind=="bread":
            f=.92+.035*math.sin(7*u+9*v)+.022*math.cos(21*u-17*v)
        elif kind=="metal":
            f=.96+.018*math.sin(68*v)+.01*math.cos(3*u)
        elif kind=="paper":
            f=.96+.018*math.sin(96*v)+.006*math.cos(7*u)
        elif kind=="ceramic":
            f=.97+.016*math.sin(4*u+3*v)+.008*math.cos(16*u-11*v)
        else:f=.98
        return int(max(0,min(255,(f+rng.uniform(-.009,.009))*255)))
    raw=b"".join(b"\0"+bytes(sample(x,y) for x in range(n)) for y in range(n))
    def chunk(t,d):return struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d)&0xffffffff)
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",n,n,8,0,0,0,0))+chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b""))
for kind in sorted({s[8] if s[0] in ("e","b") else s[10] for a in all_catalog for s in a["parts"]}):
    if kind!="plain" and not (TEX/(kind+"_v2.png")).is_file():png(TEX/(kind+"_v2.png"),kind)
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
    count=len(o.data.loop_triangles)
    if count>18000:
        m=o.modifiers.new("Mobile triangle budget","DECIMATE");m.ratio=17500/count
        bpy.ops.object.modifier_apply(modifier=m.name);o.data.calc_loop_triangles();count=len(o.data.loop_triangles)
    assert 0<count<=18000,(o.name,count)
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
