import bpy, math, struct
from pathlib import Path
from collections import defaultdict
from mathutils import Vector
OUT=Path("Assets/Resources/HousingArt"); OUT.mkdir(parents=True,exist_ok=True)
# Reuse the approved continuous sculpt, with distinct material palettes and headwear.
source=Path("tools/blender_approved_character.py").read_text()
for role,colors,hat in [
 ("traveler",{"Oat knit":(.80,.59,.25),"Moss fabric":(.18,.32,.23),"Olive hem":(.30,.40,.22),"Leather":(.27,.13,.06)},'ell("Hat crown",(0,.06,3.47),(.62,.51,.20),mat("Traveler hat",(.37,.22,.09)))\nell("Hat brim",(0,-.03,3.33),(.84,.72,.07),mat("Brim",(.55,.37,.16)))\n'),
 ("fisher",{"Oat knit":(.22,.40,.49),"Moss fabric":(.68,.45,.13),"Olive hem":(.47,.32,.10),"Leather":(.13,.19,.20),"Chestnut":(.12,.12,.10),"Chestnut highlights":(.24,.23,.19)},'ell("Hat crown",(0,.03,3.43),(.66,.54,.22),mat("Fishing cap",(.12,.31,.36)))\nell("Hat brim",(0,-.47,3.30),(.55,.47,.065),mat("Cap brim",(.10,.25,.30)))\n')
]:
 variant=source.replace('Path("Assets/Resources/CharacterApproved")','Path("Assets/Resources/HousingArt")').replace('out/"villager.bytes"', 'out/"'+role+'.bytes"').replace('("Hair","Back hair"','("Hat","Hair","Back hair"')
 # Rename output and apply palette before mesh export. Remove highest hair locks to fit hat.
 marker="# Convert curves for GLB compatibility"
 addition="for obj in list(bpy.context.scene.objects):\n if obj.name.startswith('Swept lock'): bpy.data.objects.remove(obj,do_unlink=True)\n"
 for name,c in colors.items():
  addition+=f"m=bpy.data.materials.get({name!r}); m.diffuse_color=({c[0]},{c[1]},{c[2]},1)\n"
 variant=variant.replace(marker,addition+hat+"\n"+marker)
 exec(compile(variant,role+".py","exec"),{})
def material(name,c):
 m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);return m
def cube(name,p,s,m,rot=0,bevel=.045):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=name;o.dimensions=s
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler.y=rot;o.data.materials.append(m)
 if bevel:
  mod=o.modifiers.new("Soft edges","BEVEL");mod.width=bevel;mod.segments=2
  mod=o.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
 return o
def beam(name,a,b,width,m):
 a,b=Vector(a),Vector(b);d=b-a
 o=cube(name,(a+b)/2,(width,width,d.length),m,bevel=.018);o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return o
def export(name):
 palette=[];lookup={};verts=[];groups=defaultdict(list)
 deps=bpy.context.evaluated_depsgraph_get()
 for o in bpy.context.scene.objects:
  if o.type!="MESH":continue
  ev=o.evaluated_get(deps);me=ev.to_mesh();me.calc_loop_triangles()
  start=len(verts);nm=ev.matrix_world.to_3x3().inverted().transposed()
  for v in me.vertices:
   p=ev.matrix_world@v.co;n=(nm@v.normal).normalized();verts.append((p.x,p.z,-p.y,n.x,n.z,-n.y))
  for t in me.loop_triangles:
   m=me.materials[t.material_index]
   if m.name not in lookup:lookup[m.name]=len(palette);palette.append(tuple(m.diffuse_color[:3]))
   a,b,c=t.vertices;groups[lookup[m.name]].extend((start+a,start+c,start+b))
  ev.to_mesh_clear()
 assert 0<len(verts)<150000
 with (OUT/(name+".bytes")).open("wb") as f:
  f.write(struct.pack("<II",0x45564831,len(palette)))
  for c in palette:f.write(struct.pack("<3f",*c))
  f.write(struct.pack("<I",len(verts)))
  for v in verts:f.write(struct.pack("<6f",*v))
  for i in range(len(palette)):
   g=groups[i];f.write(struct.pack("<I",len(g)));f.write(struct.pack("<%dI"%len(g),*g))
 print(name,len(verts),"vertices")
for name in ("lot","construction","traveler_house","fisher_house"):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 dirt=material("Warm earth",(.42,.28,.14));wood=material("Honey timber",(.46,.24,.10));stone=material("Foundation stone",(.42,.43,.37));cream=material("Plaster",(.84,.72,.47));dark=material("Door",(.24,.13,.055));glass=material("Blue glass",(.23,.48,.54));roof=material("Roof",(.17,.36,.42) if name=="fisher_house" else (.46,.19,.095));trim=material("Ivory trim",(.93,.80,.56));cloth=material("Work tarp",(.60,.47,.22))
 cube("Plot",(0,0,.07),(3.85,3.85,.14),dirt)
 if name=="lot":
  for x in (-1.65,1.65):
   for y in (-1.65,1.65):cube("Survey stake",(x,y,.42),(.14,.14,.75),wood)
  for y in (-1.65,1.65):beam("Survey rope",(-1.65,y,.57),(1.65,y,.57),.045,trim)
  for x in (-1.65,1.65):beam("Survey rope",(x,-1.65,.57),(x,1.65,.57),.045,trim)
  cube("Reserved sign",(-1.2,-1.62,.75),(.65,.12,.46),trim)
  cube("Sign post",(-1.2,-1.62,.38),(.10,.10,.65),wood)
 else:
  cube("Foundation",(0,0,.24),(3.05,2.80,.34),stone)
  if name=="construction":
   for x in (-1.36,1.36):
    for y in (-1.24,1.24):beam("Timber stud",(x,y,.40),(x,y,2.22),.17,wood)
   for y in (-1.24,1.24):
    beam("Header",(-1.42,y,2.19),(1.42,y,2.19),.18,wood)
    beam("Rafter",(-1.44,y,2.20),(0,y,3.02),.16,wood)
    beam("Rafter",(1.44,y,2.20),(0,y,3.02),.16,wood)
   beam("Ridge",(0,-1.36,3.02),(0,1.36,3.02),.18,wood)
   for x in (-1.36,1.36):
    for y in (-.60,0,.60):beam("Wall stud",(x,y,.40),(x,y,2.18),.12,wood)
   for k in range(5):cube("Stacked boards",(1.59,0,.18+k*.095),(.34,1.35,.085),wood)
   cube("Tool crate",(-1.55,-1.44,.38),(.48,.48,.48),wood)
   for k in range(6):cube("Partial wall",(-1.36,.38,.48+k*.18),(.14,1.55,.17),wood)
  else:
   cube("Rounded walls",(0,0,1.27),(2.95,2.67,1.84),cream,bevel=.10)
   for x in (-1.39,1.39):
    for y in (-1.29,1.29):cube("Corner trim",(x,y,1.28),(.15,.15,1.84),trim)
   # Roof panels slope across x; front is negative Blender Y.
   for side in (-1,1):
    for k in range(7):
     y=-1.48+k*.48
     cube("Roof shingle",(side*.78,y,2.55),(1.80,.52,.16),roof,rot=side*math.radians(30),bevel=.045)
   beam("Roof ridge",(0,-1.65,3.01),(0,1.65,3.01),.18,roof)
   cube("Door frame",(0,-1.36,1.02),(.84,.13,1.37),trim)
   cube("Door",(0,-1.44,1.00),(.68,.10,1.23),dark)
   cube("Brass handle",(.24,-1.51,1.03),(.075,.075,.075),wood)
   for x in (-.95,.95):
    cube("Window casing",(x,-1.37,1.45),(.59,.13,.62),trim)
    cube("Window glass",(x,-1.45,1.45),(.46,.08,.48),glass)
    cube("Window cross",(x,-1.50,1.45),(.055,.045,.48),trim)
    cube("Window bar",(x,-1.50,1.45),(.46,.045,.055),trim)
   cube("Step",(0,-1.62,.20),(1.08,.54,.22),stone)
   cube("Chimney",(.92,.68,2.66),(.40,.42,1.0),stone)
   cube("Chimney cap",(.92,.68,3.17),(.53,.55,.14),stone)
   if name=="fisher_house":
    cube("Fishing sign",(-1.15,-1.48,.77),(.45,.10,.25),roof)
    beam("Fishing pole",(1.52,-1.35,.15),(1.52,-1.35,1.75),.055,wood)
   else:
    cube("Travel trunk",(1.38,-1.60,.33),(.55,.40,.46),wood)
    cube("Trunk strap",(1.38,-1.60,.57),(.12,.40,.05),trim)
 export(name)
