"""Four original cozy cottage variations inspired by the supplied cottage references.
Uses the existing EVH1 format; front -Y in Blender, +Z in Unity."""
import os
import bmesh
from pathlib import Path
exec(compile(Path("tools/blender_home_interiors.py").read_text().split("def window(")[0],"house_mesh_library.py","exec"))
# Use two bevel segments for furniture-sized exterior details.
base_box=box
def box(name,p,s,h,b=.025,rot=0):
 o=base_box(name,p,s,h,b,rot)
 for mod in o.modifiers:
  if mod.type=="BEVEL":mod.segments=2
 return o
def outline_prism(name,points,y,depth,color):
 n=len(points)
 v=[(x,y+d,z) for d in (-depth/2,depth/2) for x,z in points]
 faces=[tuple(reversed(range(n))),tuple(n+i for i in range(n))]
 faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 o=mesh(name,v,faces,color)
 bevel=o.modifiers.new("Rounded edges","BEVEL");bevel.width=.015;bevel.segments=2
 return o
def archshape(name,x,y,bottom,width,height,color,depth=.09):
 r=width/2;spring=bottom+height-r
 points=[(x-r,bottom),(x+r,bottom)]+[(x+r*math.cos(math.pi*i/20),spring+r*math.sin(math.pi*i/20)) for i in range(21)]
 return outline_prism(name,points,y,depth,color)
def archdoor(y,door,trim,planks=False):
 archshape("Stone arched surround",0,y,.23,1.18,1.77,trim,.13)
 archshape("Dark door reveal",0,y-.075,.28,1.00,1.58,"514e42",.05)
 archshape("Rounded painted door",0,y-.12,.28,.91,1.54,door,.08)
 if planks:
  for x in (-.27,-.09,.09,.27):
   top=1.82-.455+math.sqrt(.455**2-x*x)
   box("Plank seam",(x,y-.168,(.32+top-.03)/2),(.014,.012,top-.35),"b27b61",.003)
  for z in (.53,1.43):box("Door cross brace",(0,y-.19,z),(.83,.085,.12),door,.025)
 else:
  archshape("Raised arch panel",0,y-.17,.41,.70,1.17,door,.035)
  box("Lower panel",(0,y-.19,.56),(.59,.035,.19),door,.015)
 ball("Brass knob",(-.30,y-.22,.98),(.055,.045,.055),"c6a05a")
def window(name,x,y,z,trim,arched=False):
 if arched:
  archshape(name+" surround",x,y,z-.32,.66,.76,trim,.10)
  archshape(name+" dark glass",x,y-.065,z-.24,.48,.59,"415e58",.04)
 else:
  box(name+" frame",(x,y,z),(.65,.12,.67),trim,.035)
  box(name+" glass",(x,y-.08,z),(.49,.045,.51),"415e58",.02)
 box("Window rail",(x,y-.12,z),(.49,.045,.055),trim,.009)
 if not arched:box("Window mullion",(x,y-.12,z),(.052,.045,.51),trim,.009)
 box("Window sill",(x,y-.09,z-.36),(.75,.24,.11),trim,.025)
def lantern(x,y,z):
 box("Lantern bracket",(x,y,z+.20),(.09,.12,.12),"504b3c",.015)
 box("Lantern frame",(x,y-.09,z),(.23,.19,.28),"524d3c",.025)
 box("Warm lantern pane",(x,y-.195,z),(.15,.026,.18),"f5dfa0",.01)
 box("Lantern cap",(x,y-.09,z+.17),(.26,.22,.08),"504b3c",.022)
def stonework(wall,y,z0=0.40):
 for i in range(22):
  x=-1.40+(i%7)*.44;z=z0+(i//7)*.46
  if abs(x)<.67 and z<1.95:continue
  if i%3==0:box("Subtle exposed stone",(x,y,z),(.29,.025,.12),wall,.012)
def step():
 box("Wide stone step",(0,-1.66,.105),(1.27,.57,.21),"a49d8c",.045)
 box("Upper stone step",(0,-1.53,.21),(1.09,.40,.14),"bcb4a0",.035)
def tile(name,center,width,length,thickness,color,pitch,side):
 # Rounded scalloped lower edge, thickness and visible overlap.
 x,y,z=center
 profile=[(-width/2,-length/2+.07),(-width*.36,-length/2+.025),(0,-length/2),(width*.36,-length/2+.025),(width/2,-length/2+.07),(width/2,length/2),(-width/2,length/2)]
 n=len(profile);v=[]
 for dz in (0,thickness):
  for u,t in profile:v.append((x+u,y-side*t*math.cos(pitch),z+t*math.sin(pitch)+dz))
 faces=[tuple(reversed(range(n))),tuple(n+i for i in range(n))]
 faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 o=mesh(name,v,faces,color)
 m=o.modifiers.new("Tile soft edge","BEVEL");m.width=.012;m.segments=2
def hiproof(roof,accent,trim,raised=True):
 # Side-to-side ridge; broad front-facing tiled slopes.
 eave=2.16;ridge=3.25;depth=1.70
 pitch=math.atan2(ridge-eave,depth)
 for side in (-1,1):
  for row in range(5):
   y=side*(1.47-row*.32);z=ridge-abs(y)*math.tan(pitch)
   for col in range(9):
    x=-1.59+col*.395
    lift=(.18*max(0,1-(x/.92)**2)*(1-row/5)) if side==-1 and raised else 0
    tile("Scalloped overlapping shingle",(x,y,z+lift),.405,.43,.09,accent if (row+col)%5==0 else roof,pitch,side)
  box("Roof underlay",(0,side*.86,2.60),(3.60,1.98,.14),roof,.035).rotation_euler.x=side*pitch*-1
 for side in (-1,1):
  outline_prism("Side gable infill",[(0,2.16),(0,3.25),(0,2.16)],0,.02,trim) if False else None
  verts=[(side*1.52,-1.36,2.12),(side*1.52,1.36,2.12),(side*1.52,0,3.23),(side*1.40,-1.36,2.12),(side*1.40,1.36,2.12),(side*1.40,0,3.23)]
  mesh("Closed side gable",verts,[(0,1,2),(3,5,4),(0,3,4,1),(0,2,5,3),(1,4,5,2)],trim)
 for side in (-1,1):
  beam("Side rake",(side*1.74,-1.71,2.17),(side*1.74,0,3.27),.12,trim)
  beam("Side rake",(side*1.74,1.71,2.17),(side*1.74,0,3.27),.12,trim)
 beam("Ridge cap",(-1.72,0,3.29),(1.72,0,3.29),.15,roof)
 # Rounded front fascia follows the raised entrance.
 for i in range(20):
  x=-1.77+i*3.54/20;xx=-1.77+(i+1)*3.54/20
  def f(a):return 2.18+(.18*max(0,1-(a/.92)**2) if raised else 0)
  beam("Curved eave trim",(x,-1.69,f(x)),(xx,-1.69,f(xx)),.12,trim)
def chimney(color):
 box("Masonry chimney",(1.03,.65,2.96),(.37,.39,.88),color,.032)
 for j in range(3):box("Masonry seam",(1.03,.447,2.70+j*.18),(.34,.018,.018),"817e73",.003)
 box("Chimney cap",(1.03,.65,3.43),(.49,.51,.12),color,.025)
def common(wall,foundation):
 box("Foundation",(0,0,.17),(3.26,2.95,.34),foundation,.07)
 box("Soft plaster walls",(0,0,1.21),(3.03,2.68,1.95),wall,.11)
def sign(x,color):
 box("Wood sign post",(x,-1.70,.41),(.075,.075,.77),color,.012)
 box("Hanging sign",(x+.18,-1.72,.47),(.43,.07,.28),color,.02)
 box("Sign inset",(x+.18,-1.765,.47),(.31,.025,.15),"c7b08b",.014)
def finish(name, wood, leaf, bloom, porch=False):
 # Keep the entrance and everything a player can collide with inside the original lot.
 x = .98
 y = -1.28 if "round" in name else -1.54
 box("Cedar window box",(x,y,.70),(.76,.27,.25),wood,.035)
 box("Rolled planter lip",(x,y,.84),(.82,.31,.065),wood,.014)
 for i in range(5):
  xx=x+(i-2)*.138
  for label,loc,scale,color in [
      ("Herb cushion",(xx,y,.91+(.035 if i%2 else 0)),(.13,.10,.12),leaf),
      ("Flower head",(xx-.04,y-.045,1.02+(.04 if i%2 else 0)),(.058,.055,.052),bloom)]:
   bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,location=loc)
   o=bpy.context.object;o.name=label;o.scale=scale;o.data.materials.append(mat(color))
 if porch:
  for side in (-1,1):
   box("Porch upright",(side*.66,-1.87,1.06),(.09,.10,1.72),wood,.015)
   beam("Carved porch knee",(side*.66,-1.86,1.59),(side*.44,-1.86,1.88),.065,wood)
  box("Porch copper hood",(0,-1.70,1.98),(1.52,.57,.11),wood,.035).rotation_euler.x=.14
 # A side light gives the cottages a readable silhouette from the trailer camera.
 from mathutils import Matrix
 roundhouse="round" in name
 before=set(bpy.context.scene.objects)
 window("Garden window",0,-(1.40 if roundhouse else 1.54),1.30,wood,roundhouse)
 bpy.context.view_layer.update()
 turn=Matrix.Rotation(math.pi/2,4,"Z")
 for detail in set(bpy.context.scene.objects)-before:
  detail.matrix_world=turn@detail.matrix_world
 for obj in bpy.context.scene.objects:
  if obj.type!="MESH":continue
  bm=bmesh.new();bm.from_mesh(obj.data)
  bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
  bm.to_mesh(obj.data);bm.free()
 if os.getenv("EVERGROVE_COTTAGE_PREVIEWS"):
  render_preview(name)
 export(name)

def render_preview(name):
 scene=bpy.context.scene
 scene.render.engine="CYCLES";scene.cycles.samples=12;scene.cycles.use_denoising=False
 scene.world=bpy.data.worlds.new("Overcast daylight");scene.world.color=(.55,.59,.65)
 bpy.ops.object.light_add(type="AREA",location=(-3,-5,7))
 lamp=bpy.context.object;lamp.data.energy=650;lamp.data.shape="DISK";lamp.data.size=5
 lamp.rotation_euler=(-lamp.location).to_track_quat("-Z","Y").to_euler()
 bpy.ops.object.camera_add(location=(4,-7,4.5))
 camera=bpy.context.object
 camera.rotation_euler=(Vector((0,0,1.58))-camera.location).to_track_quat("-Z","Y").to_euler()
 camera.data.type="ORTHO";camera.data.ortho_scale=5.5;scene.camera=camera
 scene.render.resolution_x=440;scene.render.resolution_y=400;scene.render.resolution_percentage=100
 scene.render.filepath=str(Path(os.environ["EVERGROVE_COTTAGE_PREVIEWS"]).resolve()/(name+".png"))
 bpy.ops.render.render(write_still=True)

# 1: round white plaster cottage with tiered cream cone and rose door.
reset()
cyl("Round stone plinth",(0,0,.17),1.52,.34,"b7b2a4",64)
cyl("Round plaster cottage",(0,0,1.23),1.38,1.98,"eee8d6",64)
box("Rounded entry projection",(0,-1.10,1.16),(1.51,.66,1.86),"eee8d6",.13)
for i in range(5):
 r0=1.72-i*.31;r1=max(.045,r0-.35);z=2.13+i*.235
 for j in range(28):
  a=j*math.tau/28;b=(j+1)*math.tau/28-.013
  v=[(r*math.cos(t),r*math.sin(t),h+dz) for dz in (0,.075) for r,t,h in ((r0,a,z),(r0,b,z),(r1,b,z+.28),(r1,a,z+.28))]
  mesh("Tiered cream roof panel",v,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],"e3dac5" if j%4 else "d4dcd4")
cyl("Roof finial",(0,0,3.40),.09,.14,"e6deca",24)
archdoor(-1.44,"d29a84","d5cdb9",True);step();window("Round cottage window",-1.02,-.96,1.22,"a7805c",True);lantern(-.65,-1.47,1.83);sign(-1.20,"9a7a45")
cyl("Dark chimney",(.72,.40,2.95),.14,.82,"4b4b40",24);cyl("Chimney lip",(.72,.40,3.39),.19,.13,"4b4b40",24)
finish("cottage_cream_round","997956","77895b","deb2a3")
# 2: blue scalloped tiles, grey sage masonry and coral door.
reset();common("b6c9c3","b3afa2");hiproof("397b91","48859b","d2cbb7");archdoor(-1.40,"bc7b68","d8d4c4");step();window("Coastal window",-1.04,-1.38,1.19,"d5d0be");window("Coastal window",1.04,-1.38,1.19,"d5d0be");lantern(0,-1.51,2.06);stonework("c6ccc2",-1.35);chimney("a69d8a");sign(-1.23,"887e6e");finish("cottage_blue_scallop","847663","729785","e5d394")
# 3: golden roof and honey timber posts.
reset();common("efe1bc","9e6352");hiproof("e7ad3c","f0c351","a1784a");archdoor(-1.40,"b97c2c","b49362",True);step();window("Golden cottage window",-1.03,-1.38,1.21,"a87d52");window("Golden cottage window",1.03,-1.38,1.21,"a87d52");lantern(0,-1.49,2.06)
for x in (-1.43,1.43):box("Honey timber post",(x,-1.35,1.18),(.19,.20,1.90),"b7824c",.045)
chimney("a29c8e");sign(-1.23,"967b54");finish("cottage_golden_scallop","996e47","758a51","e7a489",True)
# 4: red tiled cottage with prominent timber front gable.
reset();common("f0dfc1","928b7e");hiproof("c95140","db6851","ad7849",False)
outline_prism("Front projecting gable",[(-1.18,2.12),(0,3.46),(1.18,2.12)],-1.45,.32,"f0dfc1")
for side in (-1,1):
 beam("Timber gable rake",(side*1.25,-1.66,2.13),(0,-1.66,3.52),.16,"b67e49")
 beam("Red gable roof",(side*1.29,-1.70,2.21),(0,-1.70,3.60),.16,"d45b48")
 box("Front timber post",(side*.78,-1.40,1.22),(.15,.17,2.03),"b67e49",.025)
beam("Gable tie",(-1.13,-1.64,2.16),(1.13,-1.64,2.16),.14,"b67e49");beam("Gable king post",(0,-1.64,2.20),(0,-1.64,3.40),.12,"b67e49")
archdoor(-1.42,"cb6851","ba814d");step();window("Attic window",0,-1.64,2.68,"b67e49");window("Side window",-1.10,-1.38,1.20,"b67e49");window("Side window",1.10,-1.38,1.20,"b67e49");lantern(-.65,-1.48,1.75);lantern(.65,-1.48,1.75);chimney("98968b");finish("cottage_red_gable","855c47","818f61","efc383",True)
