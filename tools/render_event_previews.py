import bpy, math
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[1]
out=root/"docs"/"event-previews"
out.mkdir(parents=True,exist_ok=True)
def aim(obj, target):
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
def light(name, pos, power, size, color):
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object;o.name=name;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.data.color=color;aim(o,(0,0,.65))
for name in ("event_star","event_mushroom","event_bottle","event_treasure","event_wreck","event_merchant"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(root/"Assets/Resources/FarmArt"/(name+".fbx")))
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    assert meshes,name
    pts=[o.matrix_world@Vector(v) for o in meshes for v in o.bound_box]
    lo=Vector(tuple(min(p[i] for p in pts) for i in range(3)))
    hi=Vector(tuple(max(p[i] for p in pts) for i in range(3)))
    center=(lo+hi)/2
    scale=1.6/max(hi-lo)
    for o in meshes:
        for m in o.data.materials:
            if not m: continue
            n=m.name
            try: c=tuple(int(n[i:i+2],16)/255 for i in (1,3,5)) if n.startswith("C") else tuple(m.diffuse_color[:3])
            except ValueError: c=tuple(m.diffuse_color[:3])
            m.use_nodes=True
            bs=m.node_tree.nodes.get("Principled BSDF")
            if bs:
                bs.inputs["Base Color"].default_value=(*c,1)
                bs.inputs["Roughness"].default_value=.65
                if name in ("event_star","event_mushroom"):
                    e=bs.inputs.get("Emission Color") or bs.inputs.get("Emission")
                    if e is not None:e.default_value=(*c,1)
                    strength=bs.inputs.get("Emission Strength")
                    if strength is not None:strength.default_value=.15
    parents=[o for o in bpy.context.scene.objects if o.parent is None]
    for o in parents:
        o.location=(o.location-center)*scale
        o.scale*=scale
        o.location.z+=(hi.z-lo.z)*scale/2
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.012))
    m=bpy.data.materials.new("Studio");m.diffuse_color=(.19,.24,.23,1);bpy.context.object.data.materials.append(m)
    bpy.ops.object.camera_add(location=(3.6,-5.8,3.5))
    camera=bpy.context.object;camera.data.type='ORTHO';camera.data.ortho_scale=2.55;aim(camera,(0,0,.62));bpy.context.scene.camera=camera
    light("Key",(3,-4,5),400,4,(1,.85,.72))
    light("Fill",(-4,-1,3),250,4,(.74,.85,1))
    light("Rim",(1,4,4),350,3,(1,.95,.82))
    scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False;scene.cycles.device='CPU'
    scene.render.resolution_x=640;scene.render.resolution_y=640;scene.render.resolution_percentage=100
    scene.world=bpy.data.worlds.new("Studio World");scene.world.color=(.2,.2,.2)
    scene.render.image_settings.file_format="PNG";scene.render.filepath=str(out/(name+".png"))
    bpy.ops.render.render(write_still=True)
