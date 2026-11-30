"""Convert the supplied Hunyuan tree GLB without simplifying its geometry."""
import json
import struct
from pathlib import Path
import bpy

root = Path.cwd()
source = root / "tools/Evergrove_arvore_10k.glb"
out = root / "Assets/Resources/VisualHunyuan"
out.mkdir(parents=True, exist_ok=True)
raw = source.read_bytes()
magic, version, total = struct.unpack_from("<4sII", raw, 0)
assert magic == b"glTF" and version == 2 and total == len(raw)
json_size, json_type = struct.unpack_from("<II", raw, 12)
assert json_type == 0x4E4F534A
doc = json.loads(raw[20:20 + json_size])
offset = 20 + json_size
bin_size, bin_type = struct.unpack_from("<II", raw, offset)
assert bin_type == 0x004E4942
binary = raw[offset+8:offset+8+bin_size]
material = doc["materials"][0]
for name, tex in [
    ("tree_base", material["pbrMetallicRoughness"]["baseColorTexture"]),
    ("tree_normal", material["normalTexture"]),
]:
    image = doc["images"][doc["textures"][tex["index"]]["source"]]
    assert image["mimeType"] == "image/png"
    view = doc["bufferViews"][image["bufferView"]]
    start = view.get("byteOffset", 0)
    (out / (name + ".png")).write_bytes(binary[start:start+view["byteLength"]])

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
assert meshes
triangles = 0
for obj in meshes:
    obj.data.calc_loop_triangles()
    triangles += len(obj.data.loop_triangles)
assert triangles == 10000, f"Unexpected triangle count: {triangles}"
bpy.ops.object.select_all(action="DESELECT")
for obj in meshes:
    obj.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.export_scene.fbx(filepath=str(out / "hunyuan_tree.fbx"), use_selection=True,
                         object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                         bake_anim=False, path_mode="STRIP")
print(f"Exported Hunyuan tree with {triangles} triangles")
