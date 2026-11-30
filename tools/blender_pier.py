"""Original coastal wooden pier module: Blender background FBX export."""
import bpy, math, random
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/PierArt"
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = random.Random(7349)
materials = {}
def material(hex_color):
    if hex_color not in materials:
        m = bpy.data.materials.new("C" + hex_color)
        rgb = tuple(int(hex_color[i:i+2],16)/255 for i in (0,2,4))
        m.diffuse_color = (*rgb, 1)
        materials[hex_color] = m
    return materials[hex_color]

def timber(name, loc, size, color, bevel=.025, rotation=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    obj.rotation_euler[2] = rotation
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material(color))
    mod = obj.modifiers.new("Rounded carved edges", "BEVEL")
    mod.width = bevel
    mod.segments = 3
    bpy.ops.object.modifier_apply(modifier=mod.name)
    if hasattr(obj.data, "use_auto_smooth"):
        obj.data.use_auto_smooth = True
        obj.data.auto_smooth_angle = math.radians(60)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    normal = obj.modifiers.new("Soft weighted normals", "WEIGHTED_NORMAL")
    bpy.ops.object.modifier_apply(modifier=normal.name)
    return obj

# Deck top at z=0; module length 1, width 1.84, no rail at the end.
# Weathered oak decking, rounded corners, supporting piles and low side rails.
palette=["b88d62","c3a078","ad8059","cfab80","be966c"]
for i in range(5):
    y=-.4+.2*i
    timber("Weathered deck plank",(0,y,-.075),(1.84,.193,.15),palette[i],.018)
    for sign in (-1,1):
        bpy.ops.mesh.primitive_cylinder_add(vertices=8,radius=.017,depth=.008,location=(sign*.72,y,.003))
        bpy.context.object.name="Iron peg"
        bpy.context.object.data.materials.append(material("6c655c"))
for sign in (-1,1):
    x=sign*.86
    timber("Low coastal rail",(x,0,.37),(.11,1,.10),"a57b52",.018)
    timber("Rail upright",(x,0,.14),(.14,.15,.46),"8a6144",.022)
    timber("Post cap",(x,0,.39),(.17,.18,.065),"bf9a70",.016)
    timber("Longitudinal beam",(sign*.64,0,-.22),(.18,1,.20),"9b704c",.02)
    timber("Deep water pile",(sign*.64,0,-1.25),(.22,.24,2.1),"77583e",.028)
    timber("Pile iron collar",(sign*.64,0,-.44),(.235,.255,.07),"6c655c",.006)
timber("Cross brace",(0,0,-.40),(1.66,.18,.18),"936846",.018)
bpy.ops.object.select_all(action="SELECT")
bpy.context.view_layer.objects.active=next(iter(bpy.context.selected_objects))
bpy.ops.object.join()
obj=bpy.context.object
obj.name="wood_pier_segment"
bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
obj.data.calc_loop_triangles()
assert len(obj.data.loop_triangles)<12000
bpy.ops.export_scene.fbx(filepath=str(OUT/"wood_pier_segment.fbx"),
    use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",
    apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
print("Coastal pier exported:",len(obj.data.loop_triangles),"triangles")
