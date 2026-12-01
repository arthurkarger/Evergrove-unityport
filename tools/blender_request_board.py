"""Author the low-poly Evergrove community noticeboard in Blender."""
import bpy, math
from pathlib import Path
out=Path(__file__).resolve().parents[1]/"Assets/Resources/VillageArt"
out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
materials={}
def material(hexcolor):
    if hexcolor not in materials:
        m=bpy.data.materials.new("C"+hexcolor)
        rgb=tuple(int(hexcolor[i:i+2],16)/255 for i in (0,2,4))
        m.diffuse_color=(*rgb,1)
        materials[hexcolor]=m
    return materials[hexcolor]
def box(name,x,y,z,w,d,h,color,tilt=0,bevel=.018):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    o=bpy.context.object;o.name=name;o.dimensions=(w,d,h)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.rotation_euler.y=math.radians(tilt)
    o.data.materials.append(material(color))
    if bevel:
        b=o.modifiers.new("Rounded handcrafted edges","BEVEL");b.width=bevel;b.segments=2
        bpy.ops.object.modifier_apply(modifier=b.name)
        n=o.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
        bpy.ops.object.modifier_apply(modifier=n.name)
    return o
for x in (-.65,.65):
    box("Cedar post",x,0,.85,.15,.18,1.7,"79533b")
    box("Stone foot",x,0,.08,.23,.25,.16,"89918a")
box("Backboard",0,0,1.23,1.65,.15,.95,"a87549")
box("Cork panel",0,-.09,1.23,1.44,.035,.75,"c49b69")
for x,z,w,h,angle,col in [(-.43,1.35,.31,.42,-8,"f4e5c8"),(.02,1.19,.30,.41,5,"eee0bd"),(.43,1.35,.27,.36,-4,"dbe7bf")]:
    box("Pinned request",x,-.119,z,w,.012,h,col,angle,.003)
    for j in range(3):
        box("Handwritten line",x,-.128,z+.055-j*.065,w*.67,.004,.012,"9b8f77",angle,.001)
    box("Brass pin",x,-.14,z+h*.36,.036,.025,.036,"c7a15a",0,.006)
box("Rain canopy",0,0,1.78,1.84,.52,.13,"58806b")
box("Canopy trim",0,-.255,1.74,1.86,.06,.08,"456555")
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(out/"request_board.fbx"),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
assert (out/"request_board.fbx").stat().st_size>1024
print("Exported noticeboard FBX")
