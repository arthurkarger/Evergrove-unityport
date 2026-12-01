"""Detailed player sculpt and tools; EVG1 player rig, EVH1 static tool meshes."""
import ast, math, struct
from pathlib import Path
source=Path("tools/blender_approved_character.py").read_text()
marker="# Convert curves for GLB compatibility"
extra=r'''
# Preserve the original player's face and colors; sculpt additional individual hair locks,
# tailored seams, pockets and boots. All accessory weights use the existing eight-bone rig.
for s in (-1,1):
 for j in range(3):
  x=s*(.46+j*.085)
  lock("Hair detail side %s %s"%(s,j),[(x,.21,3.28),(x+s*.035,-.04,3.12),(x+s*.05,-.20,2.96),(x-s*.04,-.26,2.81)],[.095,.13,.09,.006],hair2 if j==1 else hair)
 ell("Sleeve cuff knitted edge",(s*.60,0,1.34),(.192,.174,.048),cuff,(0,s*.45,0))
 line("Boot welt",[(s*.23+.195*math.cos(math.tau*j/20),-.12+.26*math.sin(math.tau*j/20),.095) for j in range(21)],.014,sole)
 ell("Boot toe cap",(s*.23,-.27,.15),(.18,.13,.11),boot)
 for j in range(2):
  ell("Boot lace eyelet",(s*.23+(-.07 if j==0 else .07),-.243,.33),(.022,.014,.022),gold)
 # Hip stitching and softly raised denim pockets
 line("Overalls shorts side seam",[(s*.39,-.04,1.42),(s*.40,-.07,1.21),(s*.39,-.09,.99)],.010,stitch)
 ell("Overalls shorts back pocket",(s*.17,.275,1.13),(.14,.05,.13),cuff)
ell("Front pocket reinforced edge",(0,-.379,1.50),(.15,.025,.032),cuff)
line("Bib tailored seam",[(-.25,-.33,1.75),(-.26,-.35,1.42),(0,-.36,1.25),(.26,-.35,1.42),(.25,-.33,1.75)],.011,stitch)
for s in (-1,1):
 ell("Backpack strap clasp",(s*.23,-.34,1.57),(.047,.025,.06),gold)
 ell("Backpack side pocket",(s*.30,.41,1.32),(.09,.12,.18),sole)
line("Backpack piping",[(-.23,.52,1.79),(-.29,.58,1.50),(0,.60,1.12),(.29,.58,1.50),(.23,.52,1.79)],.018,sole)
ell("Backpack brass clasp",(0,.61,1.43),(.072,.029,.06),gold)
'''
code=source.replace('out/"villager.bytes"','out/"villager_v2.bytes"')
code=code.replace(marker,extra+"\n"+marker)
code=code.replace('cu.bevel_resolution=3;cu.resolution_u=16','cu.bevel_resolution=2;cu.resolution_u=10')
ast.parse(code);exec(compile(code,"detailed_player.py","exec"),{})
# Use the established house export format (positions in Unity coordinates).
exec(compile(Path("tools/blender_home_interiors.py").read_text().split("def window(")[0],"tool_mesh_library.py","exec"))
OUT=Path("Assets/Resources/ToolArtV2");OUT.mkdir(parents=True,exist_ok=True)
# All tools point along Blender -Y (=Unity +Z). The origin is the grip.
def pt(x,y,z):return (x,-z,y)
def part(name,x,y,z,sx,sy,sz,col,b=.008):
 return box(name,pt(x,y,z),(sx,sz,sy),col,b)
def link(name,a,b,r,col):
 from mathutils import Vector
 a,b=Vector(pt(*a)),Vector(pt(*b));d=b-a
 bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=r,depth=d.length,location=(a+b)/2)
 o=bpy.context.object;o.name=name;o.rotation_euler=d.to_track_quat("Z","Y").to_euler();o.data.materials.append(mat(col));return o
def lathe_tool(name,profile,col,n=20):
 verts=[pt(r*math.cos(j*math.tau/n),r*math.sin(j*math.tau/n),z) for z,r in profile for j in range(n)]
 faces=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(profile)-1) for j in range(n)]
 faces.extend([tuple(reversed(range(n))),tuple((len(profile)-1)*n+j for j in range(n))])
 ob=mesh(name,verts,faces,col)
 # pt maps tool (x,y,z) to Blender (x,-z,y), proper rotation.
 for f in ob.data.polygons:f.use_smooth=len(f.vertices)==4
 return ob
def blade(name,outline,thickness,col):
 # Outline in tool X/Z plane; solid beveled cutting edge.
 n=len(outline);verts=[pt(x,y,z) for y in (-thickness/2,thickness/2) for x,z in outline]
 faces=[tuple(range(n)),tuple(reversed([n+i for i in range(n)]))]+[(i,n+i,n+(i+1)%n,(i+1)%n) for i in range(n)]
 o=mesh(name,verts,faces,col);m=o.modifiers.new("Forged bevel","BEVEL");m.width=.009;m.segments=2
 return o
def handle(length,iron=False):
 lathe_tool("Carved hickory shaft",[(-.055,.025),(-.04,.032),(.08,.032),(.19,.024),(length-.065,.023),(length,.028)],"9a633a" if iron else "b48451")
 for j in range(5):
  lathe_tool("Leather grip wrap",[(j*.025-.035,.033),(j*.025-.019,.033)],"674631" if j%2 else "77533a",16)
 if iron:lathe_tool("Metal collar",[(length-.09,.035),(length-.035,.035)],"65727a")
def lash(z):
 for j in range(4):lathe_tool("Woven binding",[(z+j*.018,.038),(z+j*.018+.013,.038)],"bfa17b",16)
for kind in ("axe","pick","hoe","iron_axe","iron_pick","iron_hoe","shovel"):
 reset();iron=kind.startswith("iron_");base=kind.replace("iron_","");length=.44 if base!="shovel" else .39
 handle(length,iron);metal="a4b6c0" if iron else "8b928b";edge="dce5e6" if iron else "b8b9a8"
 if base=="axe":
  blade("Sculpted axe head",[(-.025,.35),(.067,.35),(.08,.47),(-.015,.49),(-.13,.54),(-.21,.51),(-.23,.34),(-.17,.29)],.075,metal)
  blade("Honed cutting edge",[(-.17,.29),(-.23,.34),(-.21,.51),(-.17,.53),(-.18,.40),(-.14,.32)],.035,edge)
 elif base=="pick":
  blade("Curved pick head",[(-.25,.37),(-.18,.49),(-.06,.53),(.07,.53),(.20,.47),(.25,.36),(.15,.43),(.06,.45),(-.06,.45),(-.16,.43)],.067,metal)
  blade("Pick edge left",[(-.25,.37),(-.18,.49),(-.15,.47),(-.16,.43)],.042,edge)
  blade("Pick edge right",[(.25,.36),(.20,.47),(.17,.46),(.15,.43)],.042,edge)
 elif base=="hoe":
  part("Forged collar",0,0,.45,.09,.09,.08,metal)
  o=part("Hoe blade",0,-.065,.46,.28,.18,.063,metal,.018);o.rotation_euler.x=.14
  part("Honed edge",0,-.15,.45,.27,.025,.06,edge,.006)
 else:
  blade("Rounded shovel scoop",[(-.035,.36),(.035,.36),(.10,.42),(.11,.54),(.07,.61),(0,.65),(-.07,.61),(-.11,.54),(-.10,.42)],.055,metal)
  part("Raised center rib",0,.031,.49,.035,.018,.20,edge)
 if not iron and base!="shovel":lash(.36)
 export(kind)
# Galvanized watering can with curved handle, spout and holes suggested by raised dimples.
reset();part("Watering can shell",0,-.035,.17,.25,.25,.27,"86aaa7",.055)
part("Rolled bottom seam",0,-.15,.17,.24,.035,.25,"5d8988",.016)
link("Spout",(.0,-.045,.25),(0,.07,.41),.033,"86aaa7")
part("Sprinkler rose",0,.08,.43,.105,.105,.043,"c0b89a",.014)
for i in range(7):
 a=i*math.tau/7;part("Sprinkler perforation",.035*math.cos(a),.08+.035*math.sin(a),.455,.012,.012,.008,"677e78",.003)
for i in range(12):
 a=math.pi*i/12;b=math.pi*(i+1)/12
 link("Rounded carry handle",(0,.065+.13*math.sin(a),.17+.12*math.cos(a)),(0,.065+.13*math.sin(b),.17+.12*math.cos(b)),.017,"648987")
export("water")
# Three rods retain exact gameplay tip lengths. Rings are open, not solid discs.
for tier,length in enumerate((1.05,1.34,1.62)):
 reset();shaft=("a47848","426f73","344957")[tier];trim=("bb9b65","b8d6db","d9b26d")[tier]
 lathe_tool("Cork handle",[(-.05,.028),(0,.035),(.20,.035),(.23,.023)],"a27b54")
 lathe_tool("Tapered rod blank",[(.22,.020),(.40,.016),(length*.70,.011),(length,.005)],shaft,20)
 for i in range(4+tier):
  z=.30+(length-.30)*i/(3+tier)
  r=.024-(.013*i/(3+tier))
  for j in range(12):
   a=math.tau*j/12;b=math.tau*(j+1)/12
   link("Line guide",(r*math.cos(a),-.025+r*math.sin(a),z),(r*math.cos(b),-.025+r*math.sin(b),z),.004,trim)
 part("Reel stem",.035,-.045,.24,.052,.066,.06,shaft)
 o=cyl("Reel spool",pt(.075,-.055,.24),.065,.075,trim,24);o.rotation_euler.y=math.pi/2
 o=cyl("Reel end cap",pt(.12,-.055,.24),.052,.018,shaft,24);o.rotation_euler.y=math.pi/2
 link("Reel crank",(.12,-.055,.24),(.16,-.025,.28),.012,trim)
 part("Reel grip",.17,-.022,.28,.045,.035,.05,shaft)
 export("rod_"+str(tier))
# Insect net: actual open hoop and thin woven bag, rather than an opaque sphere.
reset();handle(.66);r=.225;z=.76
for j in range(36):
 a=math.tau*j/36;b=math.tau*(j+1)/36
 link("Net hoop",(r*math.cos(a),r*math.sin(a),z),(r*math.cos(b),r*math.sin(b),z),.013,"c6ab78")
for j in range(16):
 a=math.tau*j/16
 for k in range(4):
  u=k/4;v=(k+1)/4
  link("Net mesh strand",(r*(1-u)*math.cos(a+u*.4),r*(1-u)*math.sin(a+u*.4),z+.26*u),(r*(1-v)*math.cos(a+v*.4),r*(1-v)*math.sin(a+v*.4),z+.26*v),.0035,"e0d6b5")
for k in range(1,4):
 rr=r*(1-k/4);zz=z+.26*k/4
 for j in range(16):
  a=math.tau*j/16;b=math.tau*(j+1)/16
  link("Net cross weave",(rr*math.cos(a),rr*math.sin(a),zz),(rr*math.cos(b),rr*math.sin(b),zz),.0035,"e0d6b5")
export("net")
