"""Village workshop miniatures. Run from the project root with Blender in background mode."""
import os, random
from pathlib import Path
exec(compile(Path("tools/blender_home_interiors.py").read_text().split("def window(")[0],"mesh_tools","exec"))
OUT=Path("Assets/Resources/CreativeArt"); OUT.mkdir(exist_ok=True)
icons=Path("Assets/Resources/CottageIcons")
wood="89664d";trim="cfaa78";stone="b5ada0";metal="52635f";cream="efe4ce";sage="879b61";rose="ce897e";gold="efcb80";roof="b57560"
keys="festoon garden_lantern hanging_lantern candle_ring vine curved_hedge flower_arch ornamental_tree blossom_shrub produce_stall showcase shop_awning florist_cart coffee_kiosk swing hammock picnic_table garden_chair birdbath pergola gazebo fieldstone_wall footbridge lotus_fountain mailbox signpost sorting_bin plaza_clock community_board".split()
def peb(name,p,scale,color):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2 if name=="Leaf cluster" else 1,location=p);o=bpy.context.object;o.name=name;o.scale=scale;o.data.materials.append(mat(color))
 for f in o.data.polygons:f.use_smooth=True
 return o
def lathe(name,x,y,profile,color,n=16):
 verts=[(x+r*math.cos(j*math.tau/n),y+r*math.sin(j*math.tau/n),z) for r,z in profile for j in range(n)]
 faces=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(profile)-1) for j in range(n)]
 return mesh(name,verts,[tuple(reversed(range(n)))]+faces+[tuple(range(len(verts)-n,len(verts)))],color)
def post(x,y,h):
 lathe("Turned cedar post",x,y,[(.10,0),(.105,.10),(.067,.15),(.06,h-.12),(.082,h-.10),(.06,h)],wood,10)
def lantern(x,y,z):
 lathe("Copper skirt",x,y,[(.09,z),(.15,z+.06),(.13,z+.10)],metal,8)
 lathe("Amber panes",x,y,[(.105,z+.08),(.135,z+.30)],gold,8)
 lathe("Flared cap",x,y,[(.17,z+.30),(.18,z+.33),(.045,z+.44)],metal,8)
def flower(x,y,z):
 for j in range(5):
  a=j*math.tau/5;peb("Petal",(x+.052*math.cos(a),y+.052*math.sin(a),z),(.059,.053,.04),rose)
 peb("Pollen",(x,y,z+.02),(.036,.036,.035),gold)
def leaf(x,y,z,r):
 o=peb("Leaf cluster",(x,y,z),(r,r*.79,r*.68),random.choice([sage,"789160","91a773"]));o.rotation_euler.z=random.random()*3
def canopy(w,d,h):
 for i in range(9):
  x=(i-4)*w/9
  for side in (-1,1):
   o=box("Linen stripe",(x,side*d*.25,h-.10),(w/9+.003,d*.56,.045),sage if i%2 else cream,.012);o.rotation_euler.x=-side*math.atan2(.20,d*.5)
   peb("Scalloped hem",(x,side*d*.51,h-.21),(w/18,.035,.09),sage if i%2 else cream)
def planks(w,d,h):
 for j in range(4):box("Oiled planking",(0,(j-1.5)*d/4,h),(w,d/4-.009,.075),trim,.012)
def board(x,y,z,w,h):
 box("Rebated frame",(x,y,z),(w,.11,h),wood,.025);box("Inset surface",(x,y-.065,z),(w-.09,.035,h-.09),cream,.012)
def build(k):
 if k in keys[:4]:
  if k=="festoon":
   for x in (-1,1):post(x,0,1.9)
   pts=[(i/5,0,1.48+.39*(i/5)**2) for i in range(-5,6)]
   for a,b in zip(pts,pts[1:]):beam("Braided cable",a,b,.027,metal)
   for x,y,z in pts[1::2]:peb("Honey bulb",(x,y,z-.09),(.075,.075,.10),gold)
  elif k=="candle_ring":
   lathe("Earthen saucer",0,0,[(.25,0),(.33,.065),(.29,.10)],roof)
   for x,y,h in [(-.12,0,.36),(.10,.07,.50),(.10,-.12,.26)]:
    cyl("Beeswax",(x,y,h/2+.08),.074,h,cream,12);peb("Flame",(x,y,h+.11),(.035,.035,.07),gold)
  else:
   h=.65 if k=="garden_lantern" else 1.6;post(0,0,h)
   if h>1:beam("Bracket",(0,0,h),(.42,0,h),.07,metal);beam("Brace",(0,0,h-.3),(.31,0,h),.045,metal);lantern(.39,0,h-.45)
   else:lantern(0,0,h)
 elif k in keys[4:9]:
  if k=="flower_arch":
   pts=[(.93*math.cos(j*math.pi/14),0,1.15+.85*math.sin(j*math.pi/14)) for j in range(15)]
   for x in (-.93,.93):post(x,0,1.19)
   for a,b in zip(pts,pts[1:]):beam("Bent willow",a,b,.10,wood)
   for x,y,z in pts[::2]:leaf(x,0,z,.16);flower(x,-.12,z)
  elif k=="vine":
   for x in (-.38,.38):post(x,0,1.62)
   for j in range(4):beam("Trellis",(-.38,0,.26+j*.33),(.38,0,.26+j*.33),.04,trim)
   for j in range(10):
    x=.28*math.sin(j*.70);leaf(x,-.06,.18+j*.145,.15)
    if j%3==1:flower(x,-.15,.18+j*.145)
  elif k=="ornamental_tree":
   post(0,0,1.14)
   for j in range(9):
    a=j*2.4;r=.46 if j<6 else .23;x=r*math.cos(a);y=r*math.sin(a);z=1.30+j*.068
    beam("Bough",(0,0,.7),(x,y,z),.08,wood);leaf(x,y,z,.43);flower(x,y-.31,z+.18)
  else:
   for j in range(9):
    a=j*.24;x=(j-4)*.18 if k=="curved_hedge" else .34*math.cos(j*2.4);y=.32*math.cos(a) if k=="curved_hedge" else .3*math.sin(j*2.4)
    leaf(x,y,.28+.07*math.sin(j),.40)
    if k=="blossom_shrub":flower(x,y-.24,.51)
 elif k in keys[9:14]:
  for x in (-.76,.76):
   for y in (-.40,.40):post(x,y,1.80 if k not in ("showcase","florist_cart") else .89)
  if k!="shop_awning":
   planks(1.72,.93,.68)
   for j in range(9):box("Front panel",((j-4)*.18,-.40,.39),(.175,.09,.51),wood,.014)
  if k not in ("showcase","florist_cart"):canopy(1.94,1.16,1.87)
  if k=="showcase":
   for z in (1.02,1.35):planks(1.58,.54,z)
   for x in (-.72,.72):beam("Shelf upright",(x,.20,.68),(x,.20,1.40),.08,metal)
   for x in (-.53,0,.52):lathe("Display vase",x,0,[(.09,1.38),(.12,1.52),(.065,1.58)],roof)
  elif k=="florist_cart":
   for x in (-.75,.75):
    o=cyl("Wagon wheel",(x,0,.27),.27,.075,metal,16);o.rotation_euler.y=math.pi/2
   for j in range(9):
    x=(j%3-1)*.38;y=(j//3-1)*.22;leaf(x,y,.79,.17);flower(x,y,.93)
  elif k=="produce_stall":
   for j in range(12):peb("Produce",((j%6-2.5)*.21,(j//6-.5)*.24,.80),(.105,.11,.105),roof if j%2 else sage)
  elif k=="coffee_kiosk":
   lathe("Copper urn",.43,0,[(.13,.72),(.18,.82),(.17,1.10),(.10,1.17)],roof)
   for x in (-.44,-.17):lathe("Cup",x,-.18,[(.065,.72),(.093,.87),(.071,.87)],cream)
 elif k in ("swing","hammock","pergola","gazebo"):
  w=1.24;h=2.12
  for x in (-w,w):
   for y in (-.68,.68):post(x,y,h);beam("Knee brace",(x,y,h-.42),(x*.72,y,h),.095,trim)
   beam("Side lintel",(x,-.72,h),(x,.72,h),.12,wood)
  for y in (-.68,.68):beam("Lintel",(-w-.12,y,h),(w+.12,y,h),.14,wood)
  if k=="gazebo":lathe("Octagonal pavilion roof",0,0,[(1.60,h),(1.65,h+.08),(.36,h+.65),(.09,h+.76)],sage,8);planks(2.55,1.52,.10)
  elif k=="pergola":
   for j in range(7):beam("Rafter",((j-3)*.39,-.91,h+.10),((j-3)*.39,.91,h+.10),.095,trim)
  elif k=="swing":
   beam("Axle",(-w,0,h),(w,0,h),.13,wood);planks(.94,.43,.49)
   for x in (-.40,.40):beam("Hemp rope",(x,0,h),(x,0,.52),.034,trim)
  else:
   for j in range(7):
    y=(j-3)*.075
    pts=[(i*.20,y*(1-(i/6)**2),.55+.74*(i/6)**2) for i in range(-6,7)]
    for a,b in zip(pts,pts[1:]):beam("Woven sling",a,b,.077,cream if j%2 else sage)
   for x in (-w,w):beam("Hammock support",(x,-.68,1.36),(x,.68,1.36),.10,wood)
 elif k in ("picnic_table","garden_chair"):
  chair=k=="garden_chair";w=.65 if chair else 1.72;h=.46 if chair else .79
  planks(w,.62,h)
  for x in (-w*.39,w*.39):
   for y in (-.25,.25):beam("Splayed leg",(x,y*1.4,.03),(x*.88,y*.76,h),.095,wood)
  if chair:
   for x in (-.25,.25):beam("Back stile",(x,.24,.43),(x,.36,1.06),.08,wood)
   for j in range(3):box("Back slat",(0,.30+j*.018,.70+j*.13),(.64,.067,.105),sage,.022)
  else:
   for y in (-.58,.58):box("Bench seat",(0,y,.44),(1.78,.28,.09),sage);beam("Seat bearer",(-.6,y,.05),(-.6,y,.44),.1,wood);beam("Seat bearer",(.6,y,.05),(.6,y,.44),.1,wood)
 elif k in ("birdbath","lotus_fountain"):
  R=.49 if k=="birdbath" else .85
  lathe("Carved basin",0,0,[(R*.55,0),(R*.62,.08),(.15,.19),(.12,.54),(.23,.66),(R,.77),(R,.85),(R*.85,.87),(R*.66,.77)],stone,32)
  cyl("Pool", (0,0,.81),R*.81,.012,"76aaa0",32)
  if k=="lotus_fountain":
   for j in range(9):
    a=j*math.tau/9;o=peb("Lotus petal",(.19*math.cos(a),.19*math.sin(a),.94),(.24,.10,.14),rose);o.rotation_euler.z=a
   lathe("Spout",0,0,[(.11,.80),(.085,1.06),(.05,1.19)],metal)
 elif k in ("fieldstone_wall","footbridge"):
  if k=="fieldstone_wall":
   for row in range(3):
    for j in range(5):box("Tumbled masonry",((j-2)*.33+(.06 if row%2 else 0),.02*math.sin(j),row*.21+.12),(.335,.35,.23),random.choice([stone,"a29888","c1b6a0"]),.048)
  else:
   for j in range(11):
    x=(j-5)*.17;box("Arched deck",(x,0,.12+.24*(1-(j/5-1)**2)),(.165,.78,.10),trim,.015)
   for y in (-.37,.37):
    for x in (-.85,0,.85):post(x,y,.70 if x else .92)
    for x in (-.85,.85):beam("Handrail",(x,y,.66),(0,y,.89),.07,wood)
 else:
  h=1.65 if k=="plaza_clock" else 1.06
  if k!="sorting_bin":post(0,0,h)
  if k=="mailbox":
   box("Mailbox",(0,0,h),(.57,.41,.37),sage,.08);box("Mail slot",(0,-.215,h+.035),(.35,.018,.047),metal,.005);box("Flag",(.29,0,h+.14),(.045,.19,.13),rose,.012)
  elif k=="sorting_bin":
   lathe("Slatted basket",0,0,[(.31,0),(.35,.05),(.34,.78),(.38,.82),(.33,.93),(.21,.94)],sage);cyl("Opening",(0,0,.94),.19,.01,metal)
  elif k=="plaza_clock":
   for y,r,col in [(0,.37,metal),(-.10,.31,cream)]:
    o=cyl("Dial",(0,y,h+.22),r,.10,col,32);o.rotation_euler.x=math.pi/2
   for j in range(12):
    a=j*math.pi/6;peb("Hour mark",(.26*math.sin(a),-.163,h+.22+.26*math.cos(a)),(.017,.009,.017),gold)
   for x,z in [(.14,.13),(-.11,.05)]:beam("Clock hand",(0,-.173,h+.22),(x,-.173,h+.22+z),.023,metal)
  else:
   board(0,0,h,1.28 if k=="community_board" else .78,.74 if k=="community_board" else .36)
   if k=="community_board":
    canopy(1.51,.52,1.60)
    for x in (-.35,0,.35):box("Pinned notice",(x,-.09,h),(.26,.018,.33),gold if x==0 else sage,.008)
def preview(key):
 scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.samples=8;scene.cycles.use_denoising=False
 scene.world=bpy.data.worlds.new("Skylight");scene.world.color=(.7,.7,.7)
 meshobjs=list(scene.objects);points=[o.matrix_world@Vector(v) for o in meshobjs for v in o.bound_box]
 lo=Vector(tuple(min(p[i] for p in points) for i in range(3)));hi=Vector(tuple(max(p[i] for p in points) for i in range(3)));mid=(lo+hi)/2
 bpy.ops.object.light_add(type="AREA",location=mid+Vector((-3,-4,6)));o=bpy.context.object;o.data.energy=520;o.data.size=4;o.rotation_euler=(mid-o.location).to_track_quat("-Z","Y").to_euler()
 bpy.ops.object.camera_add(location=mid+Vector((3,-5,2.5)));o=bpy.context.object;o.rotation_euler=(mid-o.location).to_track_quat("-Z","Y").to_euler();o.data.type="ORTHO";o.data.ortho_scale=max((hi-lo).length*.83,.7);scene.camera=o
 scene.render.resolution_x=scene.render.resolution_y=160;scene.render.resolution_percentage=100;scene.render.film_transparent=True
 scene.render.filepath="/tmp/creative_"+key+".png";bpy.ops.render.render(write_still=True)
 if key in keys:(icons/("ch_"+key+".bytes")).write_bytes(Path(scene.render.filepath).read_bytes())
def porch_detail(key):
 if key=="ch_porchtop":
  for x in (-.68,.68):post(x,0,1.86)
  box("Porch lintel",(0,0,1.89),(1.47,.12,.13),trim)
  canopy(1.55,.50,2.08)
 elif key=="ch_steps":
  box("Stone landing",(0,0,.07),(1.36,.47,.14),stone,.048)
  box("Inset tread",(0,.08,.18),(1.16,.29,.10),cream,.035)
 else:
  box("Cedar trough",(0,0,.15),(.72,.28,.30),wood,.04)
  for j in range(4):leaf((j-1.5)*.16,0,.33,.135);flower((j-1.5)*.16,-.07,.41)
def refine_bevels():
 # Retain round corners on large masonry and mailbox details, reduce tiny chamfers.
 for obj in bpy.context.scene.objects:
  for mod in obj.modifiers:
   if mod.type=="BEVEL":
    mod.segments=min(mod.segments,1 if mod.width<=.016 else 2 if mod.width<=.05 else 3)

selection=os.getenv("EVERGROVE_DECOR_ITEM","")
for accessory in ("ch_porchtop","ch_steps","ch_windowbox"):
 if selection and selection!=accessory:continue
 reset();porch_detail(accessory)
 if accessory!="ch_windowbox":refine_bevels()
 bpy.context.view_layer.update();preview(accessory);export(accessory)
for key in keys:
 if selection and key!=selection:continue
 reset();random.seed(key);build(key);refine_bevels();bpy.context.view_layer.update()
 # Small bevels occupy less than a pixel on the gameplay camera.
 for obj in bpy.context.scene.objects:
  for mod in obj.modifiers:
   if key=="hammock" and mod.type=="BEVEL":mod.segments=1
 preview(key);export("ch_"+key)
 if key in ("hammock","produce_stall","coffee_kiosk","community_board","showcase"):
  for obj in bpy.context.scene.objects:
   if obj.type!="MESH":continue
   for mod in obj.modifiers:
    if mod.type=="BEVEL":mod.show_viewport=False
   if len(obj.data.polygons)>40:
    reduce=obj.modifiers.new("Distant silhouette","DECIMATE");reduce.ratio=.48
  bpy.context.view_layer.update();export("ch_"+key+"_lod")
