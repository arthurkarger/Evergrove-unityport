"""Detailed village bench and directional sign. Blender 4.x, metres, Z up."""
import bpy, math, os
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/"Assets/Resources/VillageArt"
OUT.mkdir(parents=True,exist_ok=True)
KEY=os.environ["VILLAGE_ITEM"]
assert KEY in ("decor_bench","decor_sign")
bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(color,kind):
    key="C"+color+"_"+kind
    m=bpy.data.materials.get(key)
    if m is None:
        m=bpy.data.materials.new(key)
        m.diffuse_color=tuple(int(color[i:i+2],16)/255 for i in (0,2,4))+(1,)
    return m
def finish(o,color,kind,bevel=0):
    o.data.materials.append(mat(color,kind))
    if bevel:
        b=o.modifiers.new("Rounded edges","BEVEL");b.width=bevel;b.segments=3
        bpy.ops.object.modifier_apply(modifier=b.name)
    for p in o.data.polygons:p.use_smooth=True
    n=o.modifiers.new("Weighted normals","WEIGHTED_NORMAL");n.keep_sharp=True
    bpy.ops.object.modifier_apply(modifier=n.name)
    return o
def box(p,size,color,kind="wood",bevel=.012,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.rotation_euler.x=rot
    return finish(o,color,kind,min(bevel,min(size)*.24))
def beam(a,b,w,d,color,kind="metal",bevel=.01):
    a,b=Vector(a),Vector(b)
    o=box((a+b)/2,(w,d,(b-a).length),color,kind,bevel)
    o.rotation_mode="QUATERNION";o.rotation_quaternion=(b-a).to_track_quat("Z","Y")
    return o
def pin(a,b,r,color="93856b",kind="metal"):
    a,b=Vector(a),Vector(b)
    bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=r,depth=(b-a).length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_mode="QUATERNION";o.rotation_quaternion=(b-a).to_track_quat("Z","Y")
    return finish(o,color,kind,min(.003,r*.2))
def curve(points,r,color="343c36",kind="metal"):
    cu=bpy.data.curves.new("Forged curve","CURVE");cu.dimensions="3D";cu.resolution_u=8;cu.bevel_depth=r;cu.bevel_resolution=2;cu.use_fill_caps=True
    sp=cu.splines.new("BEZIER");sp.bezier_points.add(len(points)-1)
    for p,co in zip(sp.bezier_points,points):
        p.co=co;p.handle_left_type="AUTO";p.handle_right_type="AUTO"
    ob=bpy.data.objects.new("Forged curve",cu);bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action="DESELECT");ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.object.convert(target="MESH")
    ob=bpy.context.object;ob.data.materials.append(mat(color,kind))
    for p in ob.data.polygons:p.use_smooth=True
    return ob
def bench():
    dark="343c36";trim="50594c"
    # Five separate, slightly rounded timber slats with varied warm wood.
    palette=["b98653","c28e59","b6804e","c49360","bb8553"]
    for i,y in enumerate((-.27,-.14,-.01,.12,.25)):
        z=.50+.018*((y+.03)/.30)**2
        box((0,y,z),(1.76,.119,.075),palette[i],bevel=.016)
        for x in (-.70,.70):
            pin((x,y,z+.037),(x,y,z+.043),.016)
    # Leaned backrest: separate slats, shaped side frames, armrests.
    for i in range(4):
        z=.66+i*.125;y=.29+(z-.66)*.24
        box((0,y,z),(1.76,.063,.111),palette[(i+1)%5],bevel=.015,rot=-.235)
        for x in (-.70,.70):pin((x,y-.035,z),(x,y-.043,z),.015)
    for x in (-.70,.70):
        box((x,-.25,.026),(.19,.20,.052),dark,"metal")
        box((x,.29,.026),(.19,.20,.052),dark,"metal")
        curve([(x,-.25,.045),(x,-.20,.22),(x,-.10,.42),(x,.0,.46)],.048,dark)
        curve([(x,.29,.045),(x,.23,.22),(x,.12,.41),(x,.0,.46)],.048,dark)
        beam((x,-.32,.44),(x,.34,.44),.11,.065,dark)
        curve([(x,.22,.43),(x,.31,.67),(x,.39,.94),(x,.40,1.07)],.043,dark)
        curve([(x,-.27,.49),(x,-.26,.67),(x,-.08,.73),(x,.22,.74),(x,.30,.64)],.033,trim)
        curve([(x,-.16,.31),(x,.02,.20),(x,.19,.31)],.023,trim)
        box((x,-.03,.754),(.10,.35,.046),"a77446","wood",.016)
        for y in (-.25,.29):pin((x,y,.051),(x,y,.06),.018)
    beam((-.70,.10,.26),(.70,.10,.26),.05,.055,dark)
def prism(outline,y0,y1,color,kind="wood",bevel=.008):
    n=len(outline);verts=[(x,y,z) for y in (y0,y1) for x,z in outline]
    faces=[tuple(range(n)),tuple(range(n,2*n))[::-1]]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    mesh=bpy.data.meshes.new("Carved timber");mesh.from_pydata(verts,[],faces);mesh.update()
    # Recalculate normals and create usable projected UVs before bevel.
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    uv=mesh.uv_layers.new(name="UVMap")
    for p in mesh.polygons:
        for li in p.loop_indices:
            x,y,z=mesh.vertices[mesh.loops[li].vertex_index].co
            uv.data[li].uv=(x*2,z*2)
    o=bpy.data.objects.new("Carved timber",mesh);bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT");o.select_set(True);bpy.context.view_layer.objects.active=o
    return finish(o,color,kind,bevel)
def sign():
    box((0,0,.49),(.135,.135,.98),"795339",bevel=.018)
    box((0,0,.065),(.17,.17,.12),"654831",bevel=.013)
    box((0,0,.99),(.18,.18,.07),"9f744b",bevel=.015)
    # Real silhouette of an arrow rather than a rectangular board with painted arrow.
    shape=[(-.45,.78),(.21,.78),(.21,.72),(.46,.92),(.21,1.12),(.21,1.06),(-.45,1.06)]
    prism(shape,-.075,.055,"ae7947",bevel=.014)
    inset=[(-.407,.814),(.245,.814),(.245,.795),(.402,.92),(.245,1.045),(.245,1.026),(-.407,1.026)]
    prism(inset,-.087,-.076,"c49560",bevel=.004)
    # Raised carved direction symbol and brass fasteners.
    arrow=[(-.23,.895),(.085,.895),(.085,.852),(.24,.92),(.085,.988),(.085,.945),(-.23,.945)]
    prism(arrow,-.096,-.088,"785234",bevel=.003)
    for x in (-.34,.02):
        pin((x,-.086,.848),(x,-.101,.848),.014,"a78a5c")
        pin((x,-.086,.992),(x,-.101,.992),.014,"a78a5c")
    # Rear cross brace and small iron strap bands.
    beam((0,.085,.59),(-.25,.06,.79),.055,.05,"865b39","wood")
    beam((0,.085,.59),(.25,.06,.79),.055,.05,"865b39","wood")
    for z in (.19,.68):
        box((0,0,z),(.145,.145,.028),"4d5145","metal",.004)
{"decor_bench":bench,"decor_sign":sign}[KEY]()
obs=[o for o in bpy.context.scene.objects if o.type=="MESH"]
assert obs
bpy.ops.object.select_all(action="DESELECT")
for o in obs:o.select_set(True)
bpy.context.view_layer.objects.active=obs[0]
bpy.ops.object.join()
o=bpy.context.object
bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
bottom=min(v.co.z for v in o.data.vertices)
for v in o.data.vertices:v.co.z-=bottom
o.data.update();o.name=KEY
o.data.calc_loop_triangles();count=len(o.data.loop_triangles)
if count>18000:
    mod=o.modifiers.new('Mobile triangle budget','DECIMATE');mod.ratio=17000/count
    bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.calc_loop_triangles();count=len(o.data.loop_triangles)
assert 0<count<=18000,(KEY,count)
assert abs(min(v.co.z for v in o.data.vertices))<.0001
dst=OUT/(KEY+".fbx");tmp=OUT/(KEY+".tmp.fbx")
try:
    bpy.ops.export_scene.fbx(filepath=str(tmp),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False)
    assert tmp.stat().st_size>100 and tmp.read_bytes().startswith(b"Kaydara FBX Binary")
    tmp.replace(dst)
finally:
    if tmp.exists():tmp.unlink()
print(KEY,count,"triangles",len(o.data.materials),"materials",flush=True)
