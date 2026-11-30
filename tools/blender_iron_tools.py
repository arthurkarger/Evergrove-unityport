"""Generate three hand-held iron tools in Blender, Z-up, handle extending along -Y."""
import bpy, math
from pathlib import Path
from mathutils import Vector
OUT=Path("Assets/Resources/IronArt");OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(hex):
 m=bpy.data.materials.get("C"+hex)
 if not m:
  m=bpy.data.materials.new("C"+hex);m.diffuse_color=tuple(int(hex[i:i+2],16)/255 for i in (0,2,4))+(1,)
 return m
def finish(o,color):
 o.data.materials.append(mat(color));return o
def rod(a,b,r1,r2,color):
 a,b=Vector(a),Vector(b);d=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=16,radius1=r1,radius2=r2,depth=d.length,location=(a+b)/2)
 o=bpy.context.object;o.rotation_mode="QUATERNION";o.rotation_quaternion=d.to_track_quat("Z","Y")
 finish(o,color)
 for face in o.data.polygons:face.use_smooth=len(face.vertices)==4
 return o
def plate(name,outline,depth,color,z=0):
 n=len(outline);verts=[(x,y,z+s*depth/2) for s in (-1,1) for x,y in outline]
 faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
 o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);finish(o,color)
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 mod=o.modifiers.new("Forged rounded edges","BEVEL");mod.width=.004;mod.segments=2
 bpy.ops.object.modifier_apply(modifier=mod.name)
 o.select_set(False)
 return o
def common():
 rod((0,.06,0),(0,-.45,0),.027,.021,"79543a")
 rod((0,.045,0),(0,-.09,0),.030,.030,"4d382a")
 for j in range(5):
  y=.04-j*.025;rod((0,y,0),(0,y-.006,0),.031,.031,"a47d57")
 rod((0,-.36,0),(0,-.45,0),.039,.039,"586c76")
def export(name):
 bpy.ops.object.select_all(action="SELECT");obs=[o for o in bpy.context.selected_objects if o.type=="MESH"];bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join()
 o=bpy.context.object;o.name=name;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type="ORIGIN_CURSOR");bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
 o.data.calc_loop_triangles();assert 100<len(o.data.loop_triangles)<5500
 bpy.ops.export_scene.fbx(filepath=str((OUT/(name+".fbx")).resolve()),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False)
 bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
for name in ("iron_axe","iron_pick","iron_hoe"):
 common()
 if name=="iron_axe":
  plate("Forged axe head",[(.045,-.36),(-.05,-.36),(-.17,-.31),(-.22,-.40),(-.20,-.53),(-.07,-.48),(.045,-.48)],.065,"8196a1")
  plate("Polished axe edge",[(-.17,-.31),(-.22,-.40),(-.20,-.53),(-.174,-.51),(-.195,-.40),(-.15,-.325)],.067,"dbe7eb")
 elif name=="iron_pick":
  plate("Curved forged pick",[(-.27,-.53),(-.22,-.43),(-.10,-.38),(0,-.37),(.10,-.38),(.22,-.43),(.27,-.53),(.16,-.47),(.07,-.45),(-.07,-.45),(-.16,-.47)],.06,"8196a1")
  for s in (-1,1):plate("Polished point",[(s*.27,-.53),(s*.22,-.43),(s*.195,-.46)],.062,"dbe7eb")
 else:
  rod((0,-.42,0),(0,-.47,-.09),.036,.029,"586c76")
  plate("Broad hoe blade",[(-.14,-.43),(.14,-.43),(.16,-.51),(-.16,-.51)],.038,"8196a1",-.09)
  plate("Honed hoe edge",[(-.16,-.51),(.16,-.51),(.14,-.525),(-.14,-.525)],.039,"dbe7eb",-.09)
 export(name)
