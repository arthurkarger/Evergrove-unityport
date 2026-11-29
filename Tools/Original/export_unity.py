"""Run the original Godot Blender asset generator, exporting FBX for Unity."""
from pathlib import Path
import sys
source=Path("Tools/Original/generate_blender_assets.py").read_text()
start=source.index("def export(name):")
end=source.index("def preview(",start)
replacement='''
def export(name):
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0]
    if len(meshes)>1: bpy.ops.object.join()
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    folder=Path("Assets/Resources/Generated")/name
    folder.mkdir(parents=True,exist_ok=True)
    # Make packed procedural maps available to the FBX exporter.
    for img in bpy.data.images:
        if img.type=="RENDER_RESULT" or not img.has_data: continue
        img.filepath_raw=str((folder/(img.name+".png")).resolve())
        img.file_format="PNG"
        img.save()
    path=folder/(name+".fbx")
    bpy.ops.export_scene.fbx(filepath=str(path.resolve()),use_selection=True,
        axis_forward="-Z",axis_up="Y",apply_unit_scale=True,
        path_mode="COPY",embed_textures=True,add_leaf_bones=False)
    assert path.stat().st_size>1000
    print("Unity model:",path)

'''
sys.argv.append("--game-assets")
exec(compile(source[:start]+replacement+source[end:],"original_generator","exec"))
