"""Evergrove original cozy cottages, cutaway interiors and detailed furniture."""
import bpy, math, struct, random
from pathlib import Path
from collections import defaultdict
from mathutils import Vector
OUT=Path("Assets/Resources/HousingArt"); OUT.mkdir(parents=True,exist_ok=True)
def mat(h):
 m=bpy.data.materials.get(h)
 if m is None:
  m=bpy.data.materials.new(h);m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
 return m
def box(name,p,s,h,b=.035,rot=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=name;o.dimensions=s
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler.y=rot;o.data.materials.append(mat(h))
 if b:
  mod=o.modifiers.new("Soft sculpted edge","BEVEL");mod.width=b;mod.segments=4
 return o
def ball(name,p,s,h):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,location=p);o=bpy.context.object;o.name=name;o.scale=s;o.data.materials.append(mat(h))
 for f in o.data.polygons:f.use_smooth=True
 return o
def cyl(name,p,r,depth,h,vertices=40):
 bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=r,depth=depth,location=p);o=bpy.context.object;o.name=name;o.data.materials.append(mat(h))
 mod=o.modifiers.new("Rounded","BEVEL");mod.width=min(.025,r*.15);mod.segments=3
 return o
def beam(name,a,b,w,h):
 a,b=Vector(a),Vector(b);d=b-a;o=box(name,(a+b)/2,(w,w,d.length),h,w*.18);o.rotation_euler=d.to_track_quat("Z","Y").to_euler();return o
def mesh(name,verts,faces,h):
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);me.materials.append(mat(h));return o
def reset():bpy.ops.wm.read_factory_settings(use_empty=True)
def export(name):
 palette=[];lookup={};verts=[];groups=defaultdict(list);deps=bpy.context.evaluated_depsgraph_get()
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
 assert 0<len(verts)<150000 and len(palette)<=64,(name,len(verts),len(palette))
 with (OUT/(name+".bytes")).open("wb") as f:
  f.write(struct.pack("<II",0x45564831,len(palette)))
  for c in palette:f.write(struct.pack("<3f",*c))
  f.write(struct.pack("<I",len(verts)))
  for v in verts:f.write(struct.pack("<6f",*v))
  for i in range(len(palette)):
   g=groups[i];f.write(struct.pack("<I",len(g)));f.write(struct.pack("<%dI"%len(g),*g))
 print(name,len(verts),"vertices")
def window(x,y,z,trim,glass,wide=.63):
 box("Window frame",(x,y,z),(wide,.15,.72),trim,.045)
 box("Recessed glass",(x,y-.09,z),(wide-.14,.035,.55),glass,.024)
 box("Mullion",(x,y-.115,z),(.052,.04,.57),trim,.012)
 box("Crossbar",(x,y-.115,z),(wide-.12,.04,.052),trim,.012)
 box("Sill",(x,y-.12,z-.40),(wide+.12,.27,.10),trim,.025)
def flowerbox(x,y,z):
 box("Planter",(x,y,z),(.63,.23,.22),"966849")
 for k in range(5):
  xx=x+(k-2)*.12
  ball("Foliage",(xx,y,z+.17),(.10,.08,.13),"71965c")
  ball("Flower",(xx,y-.03,z+.27),(.075,.075,.065),["e9a2a0","e8ca80","e8e0bb"][k%3])
def cottage(name,wall,roof,trim,door,accent,variant):
 reset()
 box("Rounded stone foundation",(0,0,.17),(3.44,3.05,.34),"a4a198",.085)
 box("Main plaster body",(0,0,1.23),(3.05,2.72,1.98),wall,.13)
 # filled gables and thick eaves; front negative Y.
 mesh("Closed gable",[(-1.54,-1.36,2.16),(1.54,-1.36,2.16),(0,-1.36,3.24),(-1.54,1.36,2.16),(1.54,1.36,2.16),(0,1.36,3.24)],[(0,2,1),(3,4,5),(0,3,5,2),(1,2,5,4),(0,1,4,3)],wall)
 pitch=math.atan2(1.08,1.54)
 for side in (-1,1):
  box("Roof foundation",(side*.86,0,2.69),(2.12,3.30,.16),roof,.06,side*pitch)
  for row in range(5):
   x=side*(.17+row*.34);z=3.25-abs(x)*math.tan(pitch)
   for col in range(8):
    y=-1.48+col*.42
    box("Rounded overlapping tile",(x,y,z),(.43,.44,.11),roof if (row+col)%3 else accent,.028,side*pitch)
  beam("Front fascia",(side*1.78,-1.69,2.10),(0,-1.69,3.35),.14,trim)
  beam("Rear fascia",(side*1.78,1.69,2.10),(0,1.69,3.35),.14,trim)
 beam("Roof ridge",(0,-1.72,3.32),(0,1.72,3.32),.20,roof)
 for x in (-1.45,1.45):
  for y in (-1.32,1.32):box("Corner moulding",(x,y,1.23),(.13,.14,1.98),trim)
 box("Door surround",(0,-1.39,.99),(.86,.16,1.57),trim,.10)
 box("Inset door",(0,-1.49,.97),(.68,.10,1.40),door,.08)
 for x in (-.22,0,.22):box("Door raised panels",(x,-1.55,.83),(.15,.025,.72),door,.014)
 ball("Door knob",(.24,-1.58,1.01),(.055,.035,.055),"d3b36b")
 box("Porch step",(0,-1.71,.12),(1.12,.44,.24),"b7ac98",.05)
 for x in (-1.02,1.02):
  window(x,-1.38,1.36,trim,"679aa5")
  if variant in (0,2):flowerbox(x,-1.61,.82)
  if variant==1:
   for dx in (-.42,.42):box("Coastal shutter",(x+dx,-1.39,1.36),(.20,.10,.69),door)
 if variant!=1:
  box("Chimney",(1.02,.64,2.81),(.43,.47,1.03),"9a8373",.045)
  for i in range(4):box("Brick joint",(1.02,.40,2.46+i*.19),(.42,.028,.025),"bba798",.006)
  box("Chimney crown",(1.02,.64,3.37),(.58,.59,.14),"716b65")
 else:
  box("Fishing plaque",(0,-1.45,2.42),(.65,.07,.26),door)
  ball("Carved fish",(0,-1.51,2.42),(.20,.025,.075),"dfd2af")
 if variant==3:
  for x in (-1.28,1.28):box("Porch column",(x,-1.63,1.0),(.15,.15,1.70),trim)
  box("Porch canopy",(0,-1.59,1.95),(2.87,.54,.16),roof)
 export(name)
cottage("new_player_house","e5caa0","a95c49","f1e3c4","597b65","bb7055",0)
cottage("new_fisher_house","cbdcd8","4d8491","f3e8ce","3c6577","659ca4",1)
cottage("new_gardener_house","ead5b3","718c54","e6d3a3","8b6547","849d64",2)
cottage("new_traveler_house","d6b99a","89604d","eee0bd","714e3c","9e7256",3)
for style,(floor,wall,trim,accent) in enumerate([("ba9268","eadbc2","9e734d","a67f55"),("d9c7a7","bdd8d5","a1b7b1","c6b79c"),("ac805a","d9dfb9","876449","bc936c")]):
 reset()
 box("Room foundation",(0,0,-.17),(8.05,6.52,.28),trim,.045)
 for z in range(13):
  for x in range(8):
   box("Floor plank",(-3.5+x,-3+z*.5,-.035),(.985,.493,.07),floor if (x+z)%4 else accent,.009)
 box("Rear wall",(0,-3.22,1.43),(8,.18,2.86),wall,.035)
 for x in (-3.94,3.94):box("Cutaway side wall",(x,0,1.03),(.17,6.45,2.06),wall,.035)
 for x in (-3.81,3.81):box("Side skirting",(x,0,.13),(.09,6.38,.26),trim,.02)
 box("Rear skirting",(0,-3.09,.13),(7.8,.10,.26),trim)
 box("Rear chair rail",(0,-3.08,1.03),(7.8,.10,.11),trim)
 for x in (-2.1,2.1):
  # Windows face the room (positive Y).
  box("Interior window frame",(x,-3.08,1.91),(1.27,.13,1.03),trim,.04)
  box("Window pane",(x,-3,1.91),(1.08,.04,.83),"8eb5bb",.025)
  box("Window mullion",(x,-2.97,1.91),(.06,.04,.85),trim)
  box("Window rail",(x,-2.97,1.91),(1.08,.04,.06),trim)
  for side in (-1,1):
   for j in range(4):box("Curtain fold",(x+side*(.60+j*.06),-2.90,1.92),(.09,.09,1.09),"f0e6d1",.03)
 box("Entry threshold",(0,3.20,.015),(1.4,.25,.035),trim,.014)
 export("interior_"+str(style))
def legs(x,z,y,h="956d49"):
 for i in (-1,1):
  for j in (-1,1):box("Rounded leg",(i*x,j*z,y/2),(.12,.12,y),h,.027)
reset();legs(.57,.85,.28);box("Bed frame",(0,0,.32),(1.40,2.00,.28),"a87a50",.08)
box("Mattress",(0,0,.52),(1.34,1.94,.27),"f0e5d3",.11);box("Headboard",(0,-.94,.67),(1.42,.15,1.12),"a87a50",.085)
box("Pillow",(0,-.62,.72),(.97,.43,.18),"faf0db",.075);box("Duvet",(0,.31,.71),(1.36,1.17,.22),"789e90",.095)
for x in (-.42,0,.42):box("Quilt stitch",(x,.31,.825),(.014,1.06,.008),"a4c0af",.002)
export("home_bed")
reset();legs(.28,.28,.43);box("Seat",(0,0,.48),(.76,.77,.16),"c4a070",.065)
for x in (-.29,.29):box("Back upright",(x,-.32,.78),(.12,.12,.73),"946b48")
box("Backrest",(0,-.32,1.02),(.71,.13,.35),"ba9265",.07);export("home_chair")
reset();legs(.61,.39,.83);box("Table apron",(0,0,.75),(1.32,.86,.22),"a27850",.045)
box("Rounded table top",(0,0,.94),(1.54,1.02,.19),"c8a06a",.085);export("home_table")
reset();legs(.80,.36,.13);box("Sofa base",(0,0,.33),(2.0,1.0,.42),"77998b",.14)
box("Upholstered back",(0,-.39,.77),(1.87,.31,.82),"88a89b",.13)
for x in (-.86,.86):box("Soft arm",(x,0,.62),(.29,1.0,.59),"88a89b",.14)
for x in (-.42,.42):
 box("Seat cushion",(x,.06,.62),(.78,.72,.20),"a5bbab",.09)
 box("Back cushion",(x,-.23,.91),(.77,.20,.49),"a5bbab",.09)
export("home_sofa")
reset();box("Cabinet back",(0,-.29,1.0),(1.44,.12,1.98),"906b49")
for x in (-.70,.70):box("Shelf side",(x,0,1.0),(.12,.68,2.0),"b18a5b")
for k in range(5):box("Shelf board",(0,0,.08+k*.47),(1.48,.68,.12),"bd9866")
for j in range(3):
 for k in range(5):
  x=-.53+k*.17;h=.21+(k%3)*.045
  box("Book",(x,0,.18+j*.47+h/2),(.13,.31,h),["9a6659","a6b49a","678a93","d4b36f","a28373"][k],.012)
export("home_shelf")
reset();cyl("Lamp base",(0,0,.055),.28,.11,"aa865c");cyl("Stand",(0,0,.88),.045,1.65,"aa865c")
bpy.ops.mesh.primitive_cone_add(vertices=64,radius1=.29,radius2=.17,depth=.42,location=(0,0,1.72));bpy.context.object.data.materials.append(mat("ead4a5"))
ball("Finial",(0,0,1.96),(.05,.05,.05),"aa865c");export("home_lamp")
