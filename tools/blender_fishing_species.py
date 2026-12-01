"""Blender-authored seven new Evergrove fish, with distinct profiles and palette."""
from pathlib import Path
import bpy
import math
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/Wildlife040"
OUT.mkdir(parents=True,exist_ok=True)

def reset():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

def export(name):
    # Blender 4.x and 5.x expose different FBX operator properties.
    # The scene is cleared for every fish, so selection filtering is optional.
    bpy.ops.object.select_all(action="SELECT")
    operator=bpy.ops.export_scene.fbx
    supported={p.identifier for p in operator.get_rna_type().properties}
    requested=dict(filepath=str(OUT/(name+".fbx")),use_selection=True,
                   object_types={"MESH"},axis_forward="-Z",axis_up="Y",
                   apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,
                   mesh_smooth_type="FACE")
    options={k:v for k,v in requested.items() if k in supported}
    if "filepath" not in options:
        raise RuntimeError("FBX exporter has no filepath property")
    result=operator(**options)
    if "FINISHED" not in result:
        raise RuntimeError("FBX export failed: "+name+" "+str(result))
    output=OUT/(name+".fbx")
    if not output.is_file() or output.stat().st_size<=1024:
        raise RuntimeError("Missing or incomplete FBX: "+name)
    with output.open("rb") as handle:
        if not handle.read(23).startswith(b"Kaydara FBX Binary"):
            raise RuntimeError("Invalid binary FBX: "+name)
    print("Exported",name,output.stat().st_size,"bytes",flush=True)

def color(code):
    m=bpy.data.materials.get("C"+code) or bpy.data.materials.new("C"+code)
    m.diffuse_color=tuple(int(code[i:i+2],16)/255 for i in (0,2,4))+(1,)
    return m
def shape(loc,scale,hexcolor,segments=20):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=12,location=loc)
    o=bpy.context.object;o.scale=scale;o.data.materials.append(color(hexcolor))
    for f in o.data.polygons:f.use_smooth=True
    return o
def fin(name,vertices,hexcolor):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],[tuple(range(len(vertices)))]);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    mesh.materials.append(color(hexcolor));solid=obj.modifiers.new("Fin thickness","SOLIDIFY");solid.thickness=.008
    return obj
species=[
 ("fish_tilapia","809797","bfccbf",.49,.23,.15),
 ("fish_dourado","d6ac43","f6da8c",.68,.20,.20),
 ("fish_piranha","929d98","b85643",.43,.26,.13),
 ("fish_koi","eee3d0","ef845c",.61,.23,.17),
 ("fish_salmon","8b999e","e8a391",.71,.19,.19),
 ("fish_moon","a1b7ce","d1e0e5",.61,.53,.12),
 ("fish_ghost","bad9e7","819fb6",.67,.19,.21)]
for name,body,belly,L,H,T in species:
    reset();shape((0,0,0),(L*.5,H*.34,H*.5),body)
    shape((L*.07,0,-H*.13),(L*.40,H*.30,H*.31),belly)
    for side in (-1,1):
        shape((L*.30,side*H*.285,H*.13),(.025,.019,.025),"24342f",12)
        shape((L*.307,side*H*.30,H*.138),(.009,.007,.009),"f1f4e7",8)
        fin("Pectoral fin",[(L*.13,side*H*.22,0),(-L*.16,side*H*.60,-H*.18),(-L*.22,side*H*.34,-H*.25)],body)
    if name=="fish_moon":
        fin("Tall dorsal",[(L*.05,0,H*.43),(-L*.09,0,H*.96),(-L*.29,0,H*.28)],body)
        fin("Tall ventral",[(L*.05,0,-H*.43),(-L*.09,0,-H*.96),(-L*.29,0,-H*.28)],body)
    else:
        fin("Dorsal fin",[(L*.22,0,H*.31),(L*.04,0,H*.75),(-L*.28,0,H*.37)],body)
        fin("Ventral fin",[(L*.03,0,-H*.37),(-L*.18,0,-H*.61),(-L*.29,0,-H*.30)],body)
    for sign in (-1,1):
        fin("Tail lobe",[(-L*.42,0,0),(-L*.52-T,0,sign*H*.55),(-L*.52-T*.80,0,sign*H*.10),(-L*.47,0,0)],body)
    if name=="fish_koi":
        for side in (-1,1):
            for x,z,s in [(.09,.03,.075),(-.11,-.018,.085),(.21,.015,.045)]:
                shape((x,side*H*.275,z),(s,.012,s*.68),"e8754b",14)
    if name=="fish_salmon":
        for side in (-1,1):
            for j in range(6):
                shape((L*(.25-j*.085),side*H*.31,H*.19),(.009,.005,.009),"5d6b71",8)
    if name=="fish_dourado":
        for side in (-1,1):
            shape((-.02,side*H*.32,.035),(L*.34,.01,.025),"b98731",20)
    export(name)
    assert (Path(OUT)/(name+".fbx")).stat().st_size>1024
