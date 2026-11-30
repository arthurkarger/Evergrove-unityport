"""Original modular wooden bridge: Blender background FBX export."""
import bpy, math, random
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/BridgeArt"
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

# +Z in Blender is up, +Y is along the bridge, walking deck is at height zero.
palette = ["c69a63","b98a54","d0a36c","bd905c","c89b60"]
for i in range(5):
    y = -.4 + .2*i
    timber("Rounded plank", (0,y,-.075), (1.82,.193,.15),palette[i],.022)
    for side in (-1,1):
        # Small iron nail heads set flush into the deck.
        for offset in (-.055,.055):
            bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=.018,depth=.009,location=(side*.70,y+offset,.003))
            bpy.context.object.name="Iron fastener"
            bpy.context.object.data.materials.append(material("66594c"))
for side in (-1,1):
    x=side*.86
    timber("Handrail", (x,0,.41),(.115,1.0,.13),"986b43",.025)
    timber("Lower rail", (x,0,.15),(.075,1.0,.075),"ab7c50",.012)
    timber("Rail post", (x,0,.19),(.145,.145,.52),"93613d",.025)
    timber("Post cap", (x,0,.47),(.18,.18,.055),"b58958",.018)
    timber("Long supporting beam",(side*.68,0,-.22),(.17,1,.19),"865d3e",.023)
    timber("Pier",(side*.69,0,-.95),(.19,.24,1.55),"80593c",.028)
timber("Cross beam",(0,0,-.37),(1.65,.17,.16),"94683e",.018)

# Single joined mesh, preserving material slots for stylized wood variation.
bpy.ops.object.select_all(action="SELECT")
bpy.context.view_layer.objects.active=next(iter(bpy.context.selected_objects))
bpy.ops.object.join()
obj=bpy.context.object
obj.name="wood_bridge_segment"
bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bpy.ops.export_scene.fbx(filepath=str(OUT/"wood_bridge_segment.fbx"),
    use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",
    apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
print("Wooden bridge exported:",len(obj.data.vertices),"vertices")
