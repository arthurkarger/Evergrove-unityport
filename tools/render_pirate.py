"""Render the exact EVG1 pirate mesh shipped in Unity, not a concept image."""
import bpy, struct, math
from pathlib import Path
from mathutils import Vector
data=Path("Assets/Resources/HousingArt/pirate.bytes").read_bytes()
magic,count=struct.unpack_from("<II",data)
assert magic==0x45564731
pos=8
palette=[]
for i in range(count):
 palette.append(struct.unpack_from("<3f",data,pos));pos+=12
n,=struct.unpack_from("<I",data,pos);pos+=4
verts=[]
for i in range(n):
 x,y,z,nx,ny,nz,a,b,w=struct.unpack_from("<6f2Bf",data,pos);pos+=30
 verts.append((x,-z,y))
faces=[];indices=[]
for i in range(count):
 k,=struct.unpack_from("<I",data,pos);pos+=4
 for j in range(k//3):
  a,b,c=struct.unpack_from("<III",data,pos);pos+=12
  faces.append((a,c,b));indices.append(i)
assert pos==len(data)
bpy.ops.wm.read_factory_settings(use_empty=True)
def material(name,color):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=(*color,1);p.inputs["Roughness"].default_value=.74
 return m
mesh=bpy.data.meshes.new("Published pirate mesh");mesh.from_pydata(verts,[],faces);mesh.update()
obj=bpy.data.objects.new("Actual Evergrove pirate",mesh);bpy.context.collection.objects.link(obj)
for i,c in enumerate(palette):mesh.materials.append(material("Game material %02d"%i,c))
for p,i in zip(mesh.polygons,indices):p.material_index=i;p.use_smooth=True
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.015))
bpy.context.object.data.materials.append(material("Studio background",(.22,.29,.33)))
def aim(o,target):
 o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,position,power,size,color):
 bpy.ops.object.light_add(type='AREA',location=position);o=bpy.context.object;o.name=name
 o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.data.color=color;aim(o,(0,0,.9))
area("Key",(-3,-4,5),340,4,(1,.88,.74))
area("Fill",(3,-2,3),190,3,(.74,.86,1))
area("Rim",(1,3,4),300,3,(1,.88,.72))
bpy.ops.object.camera_add(location=(2.7,-7,2.3));cam=bpy.context.object;aim(cam,(0,0,.91));cam.data.type='ORTHO';cam.data.ortho_scale=2.25
scene=bpy.context.scene;scene.camera=cam;scene.world=bpy.data.worlds.new("Studio")
scene.world.use_nodes=True;scene.world.node_tree.nodes.get("Background").inputs[0].default_value=(.27,.31,.36,1);scene.world.node_tree.nodes.get("Background").inputs[1].default_value=.35
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGB'
out=Path("Docs/Previews/pirate.png");out.parent.mkdir(parents=True,exist_ok=True)
scene.render.filepath=str(out.resolve())
bpy.ops.render.render(write_still=True)
