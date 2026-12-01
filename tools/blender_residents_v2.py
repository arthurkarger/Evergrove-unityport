"""Eight individually sculpted Evergrove residents, compatible with the existing EVG1 rig."""
import ast, sys
from pathlib import Path
source=Path("tools/blender_approved_character.py").read_text()
marker="# Convert curves for GLB compatibility"
assert source.count(marker)==1
roles={
 "traveler":((.79,.46,.26),(.25,.09,.035),(.62,.43,.20),(.24,.39,.27),(.31,.18,.09),(.97,1.03,1.00)),
 "fisher":((.68,.37,.19),(.28,.23,.17),(.20,.38,.48),(.57,.35,.12),(.12,.19,.21),(1.10,.94,1.15)),
 "gardener":((.86,.51,.32),(.38,.13,.046),(.83,.62,.29),(.25,.43,.19),(.33,.20,.09),(1.04,1.00,1.05)),
 "carpenter":((.72,.37,.20),(.19,.075,.028),(.36,.24,.15),(.16,.28,.37),(.28,.14,.065),(1.08,.96,1.20)),
 "cook":((.87,.49,.29),(.23,.084,.048),(.92,.86,.71),(.54,.14,.09),(.25,.13,.075),(1.08,.98,1.24)),
 "entomologist":((.81,.49,.30),(.18,.13,.075),(.55,.64,.36),(.31,.36,.14),(.28,.20,.095),(.91,1.06,.90)),
 "pirate":((.64,.33,.16),(.09,.038,.025),(.53,.075,.06),(.09,.13,.20),(.085,.045,.035),(1.03,1.04,1.13)),
 "merchant":((.76,.42,.25),(.17,.075,.035),(.74,.51,.27),(.38,.21,.10),(.26,.12,.05),(1.06,.97,1.16))
}
addition=r'''
# Change the sculpt, not just the colors. Preserve the welded anatomy and joint coordinates.
import random
rng=random.Random(1231+sum(map(ord,role)))
skincol,haircol,shirtcol,pantscol,bootcol,shape=profile
for name,c in {"Peach":skincol,"Chestnut":haircol,"Chestnut highlights":tuple(min(1,v*1.35+.018) for v in haircol),"Oat knit":shirtcol,"Moss fabric":pantscol,"Olive hem":tuple(min(1,v*1.24) for v in pantscol),"Leather":bootcol,"Sole":tuple(min(1,v*1.3+.035) for v in bootcol),"Terracotta":tuple(v*.85 for v in skincol)}.items():
 m=bpy.data.materials[name];m.diffuse_color=(*c,1);m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(*c,1)
# Remove shared overall details, common backpack and original swept hairstyle.
for ob in list(bpy.context.scene.objects):
 if ob.name.startswith(("Swept lock","Hair cap","Back hair","Bib","Suspender","Button","Front pocket","Pocket seam","Leaf stem","Leaf badge","Backpack","Lace","Brow","Smile","Freckle")):
  bpy.data.objects.remove(ob,do_unlink=True)
# Heads and faces: custom hair silhouette, brows and mouth; blinkable eyes remain on original bones.
haircap=ell("Hair sculpt cap",(0,.14,3.00),(.72,.58,.43),hair)
ell("Back hair sculpt",(0,.30,2.78),(.70,.42,.49),hair)
def mh(n,c):return mat(n,c)
def head(n,p,s,m,rot=None):return ell("HairDetail "+n,p,s,m,rot)
def torso(n,p,s,m,rot=None):return ell("Costume "+n,p,s,m,rot)
def seam(n,pts,r,m):return line("Costume "+n,pts,r,m)
def face(n,pts,r,m):return line("HairDetail "+n,pts,r,m)
def fringe(n,pts,w,m):return lock("HairDetail "+n,pts,w,m)
def ring(n,center,rx,rz,r,m):
 x,y,z=center
 return face(n,[(x+rx*math.cos(math.tau*j/24),y,z+rz*math.sin(math.tau*j/24)) for j in range(25)],r,m)
def hat(brim,crown,band,width=.85,depth=.69,height=.24):
 head("hat brim",(0,.025,3.34),(width,depth,.075),brim)
 head("hat crown",(0,.035,3.49),(.60,.51,height),crown)
 head("hat band",(0,.035,3.39),(.62,.53,.065),band)
def button(x,z,material=gold):torso("fastener",(x,-.36,z),(.033,.022,.033),material)
def belt(material,buckle=gold):
 torso("waist belt",(0,0,1.21),(.445,.34,.075),material)
 torso("buckle",(0,-.35,1.21),(.085,.027,.060),buckle)
def scarf(material):
 torso("scarf collar",(0,0,1.96),(.25,.235,.10),material)
 torso("scarf knot",(.02,-.26,1.91),(.10,.08,.10),material)
 torso("scarf end",(.10,-.30,1.77),(.09,.047,.18),material,(0,-.38,0))
def vest(material,edge):
 for s in (-1,1):
  torso("vest panel",(s*.17,-.245,1.57),(.22,.115,.39),material,(0,s*.12,0))
  seam("vest seam",[(s*.18,-.32,1.88),(s*.09,-.365,1.63),(s*.13,-.35,1.28)],.014,edge)
  for z in (1.37,1.50,1.63):button(s*.09,z)
def pack(material,flap):
 torso("travel pack",(0,.35,1.48),(.35,.25,.43),material)
 torso("pack flap",(0,.55,1.64),(.32,.10,.19),flap)
 for s in (-1,1):
  seam("shoulder strap",[(s*.24,.33,1.34),(s*.24,.21,1.83),(s*.24,-.22,1.84),(s*.24,-.32,1.40)],.037,material)
  torso("pack buckle",(s*.13,.65,1.54),(.047,.025,.06),gold)
def pocket(x,z,material):
 torso("patch pocket",(x,-.365,z),(.115,.045,.13),material)
 seam("pocket stitch",[(x-.09,-.40,z+.08),(x-.09,-.405,z-.075),(x+.09,-.405,z-.075),(x+.09,-.40,z+.08)],.009,cream)
# Individual expression: eyebrow shape, smile curvature, eye proportions and freckles.
browTilt={"traveler":.06,"fisher":.018,"gardener":.075,"carpenter":-.055,"cook":.07,"entomologist":.045,"pirate":-.035,"merchant":.08}[role]
mouthWidth={"traveler":.14,"fisher":.10,"gardener":.16,"carpenter":.10,"cook":.18,"entomologist":.09,"pirate":.14,"merchant":.16}[role]
smileDepth={"traveler":.055,"fisher":.025,"gardener":.065,"carpenter":.015,"cook":.075,"entomologist":.035,"pirate":.045,"merchant":.07}[role]
for side in (-1,1):
 x=side*.275
 face("expressive brow",[(x-.14,-.52,2.91-side*browTilt),(x,-.55,2.96+max(0,browTilt)),(x+.14,-.52,2.91+side*browTilt)],.027 if role in ("carpenter","pirate","fisher") else .018,hair)
 if role in ("traveler","gardener","cook"):
  for j in range(3):
   head("freckle",(side*(.38+j*.065),-.53+j*.015,2.43+(.015 if j%2 else -.018)),(.017,.010,.017),blush)
face("smile",[(-mouthWidth,-.585,2.36),(-mouthWidth*.5,-.61,2.36-smileDepth*.7),(0,-.62,2.36-smileDepth),(mouthWidth*.5,-.61,2.36-smileDepth*.7),(mouthWidth,-.585,2.36)],.020,iris)
# Reduce pupil/eye height in more reserved characters, enlarge the friendly characters' eyes mildly.
for o in bpy.context.scene.objects:
 if o.name.startswith(("Eye white","Iris","Catchlight")):
  o.scale.z*= {"fisher":.82,"carpenter":.86,"cook":.93,"entomologist":1.06}.get(role,1)
if role=="traveler":
 canvas=mh("Traveler canvas",(.50,.28,.10));olive=mh("Traveler moss",(.18,.33,.20));red=mh("Rust scarf",(.57,.16,.07))
 fringe("windblown forelock",[(.35,-.14,3.34),(.02,-.46,3.31),(-.40,-.59,3.10),(-.62,-.40,3.04)],[.11,.24,.18,.006],hair2)
 hat(canvas,canvas,olive,.82,.70,.19);scarf(red);pack(boot,canvas);vest(olive,boot);belt(boot)
 torso("rolled map",(.33,.55,1.72),(.085,.10,.30),cream,(0,.28,0))
 torso("compass",(0,-.41,1.55),(.08,.03,.08),gold)
elif role=="fisher":
 navy=mh("Faded ocean knit",(.09,.24,.32));yellow=mh("Waterproof mustard",(.68,.43,.11));grey=mh("Salt and pepper",(.40,.36,.29))
 head("beanie",(0,.05,3.32),(.70,.59,.32),navy);head("beanie folded cuff",(0,.035,3.18),(.73,.61,.13),navy)
 for s in (-1,1):
  head("grey sideburn",(s*.61,-.10,2.53),(.10,.15,.18),grey)
  head("moustache",(s*.12,-.62,2.40),(.15,.046,.055),grey,(0,s*.22,0))
 head("small chin beard",(0,-.26,2.25),(.29,.22,.15),grey)
 vest(yellow,navy);belt(navy)
 for x in (-.19,.19):pocket(x,1.39,yellow)
 for s in (-1,1):
  ell("Boot waterproof shaft",(s*.23,0,.49),(.20,.20,.31),navy)
 torso("Float clipped to vest",(.24,-.43,1.69),(.05,.044,.085),mh("Float coral",(.83,.20,.13)))
elif role=="gardener":
 moss=mh("Garden sage",(.28,.47,.24));straw=mh("Woven straw",(.83,.62,.26));rose=mh("Garden blossom",(.80,.28,.30))
 for s in (-1,1):
  fringe("soft curl",[(s*.50,.05,3.27),(s*.69,-.13,3.09),(s*.66,-.35,2.83),(s*.54,-.31,2.66)],[.15,.20,.18,.012],hair2)
 hat(straw,straw,moss,.91,.75,.21)
 for j in range(5):
  a=math.tau*j/5;head("hat flower petal",(.47+.075*math.cos(a),-.50,3.42+.075*math.sin(a)),(.07,.035,.065),rose)
 head("flower center",(.47,-.535,3.42),(.037,.025,.037),gold)
 torso("Garden apron",(0,-.30,1.42),(.36,.085,.43),moss);pocket(.13,1.25,cream);belt(boot)
 for s in (-1,1):seam("apron strap",[(s*.20,-.34,1.60),(s*.23,-.25,1.89),(s*.20,.17,1.89)],.033,moss)
 torso("seed packet",(.13,-.41,1.37),(.075,.028,.10),straw)
elif role=="carpenter":
 leather=mh("Heavy tool leather",(.35,.16,.065));denim=mh("Workshop denim",(.13,.24,.33));steel=mh("Tool steel",(.42,.45,.44))
 for j in range(5):
  x=(j-2)*.22
  fringe("short coarse hair",[(x,.12,3.36),(x-.04,-.30,3.39),(x-.13,-.49,3.18)],[.14,.18,.007],hair)
 for s in (-1,1):head("square sideburn",(s*.58,-.10,2.51),(.12,.16,.20),hair)
 head("short beard",(0,-.19,2.25),(.37,.25,.18),hair)
 torso("work apron",(0,-.30,1.38),(.38,.10,.44),leather);belt(leather)
 for x in (-.19,.18):pocket(x,1.25,denim)
 torso("hammer handle",(.22,-.43,1.37),(.032,.035,.20),boot)
 torso("hammer steel head",(.22,-.43,1.55),(.12,.06,.055),steel)
 torso("folded tape measure",(-.27,-.39,1.18),(.10,.06,.09),gold)
 head("pencil behind ear",(.69,-.13,2.72),(.025,.025,.20),gold,(0,.36,0))
elif role=="cook":
 ivory=mh("Chef cotton",(.96,.90,.80));red=mh("Chef neckerchief",(.65,.09,.065));dark=mh("Chef dark apron",(.25,.10,.075))
 head("chef hat band",(0,0,3.31),(.65,.55,.15),ivory)
 for j in range(6):
  a=math.tau*j/6;head("toque fold",(.29*math.cos(a),.26*math.sin(a),3.57),(.32,.30,.30),ivory)
 head("toque crown",(0,0,3.69),(.39,.36,.24),ivory)
 for s in (-1,1):head("curled moustache",(s*.12,-.625,2.41),(.155,.05,.055),hair,(0,s*.33,0))
 scarf(red);torso("Chef bib apron",(0,-.34,1.42),(.36,.085,.44),ivory);belt(dark)
 for s in (-1,1):
  for j in range(3):button(s*.12,1.45+j*.11,dark)
 pocket(.20,1.22,ivory);torso("Wooden spoon",(.23,-.44,1.39),(.034,.032,.19),boot);torso("Spoon bowl",(.23,-.44,1.57),(.072,.038,.085),boot)
elif role=="entomologist":
 khaki=mh("Field khaki",(.55,.48,.23));green2=mh("Fern field vest",(.20,.35,.18));frame=mh("Round spectacle brass",(.34,.23,.10))
 fringe("asymmetric fringe",[(.34,.02,3.39),(.20,-.34,3.36),(-.18,-.53,3.11),(-.42,-.49,3.00)],[.14,.20,.18,.006],hair2)
 head("small field cap",(0,.05,3.31),(.67,.56,.20),khaki);head("cap visor",(0,-.49,3.23),(.56,.38,.055),khaki)
 for s in (-1,1):ring("round spectacle",(s*.275,-.65,2.66),.215,.234,.019,frame)
 face("spectacle bridge",[(-.07,-.65,2.72),(0,-.67,2.76),(.07,-.65,2.72)],.018,frame)
 vest(green2,khaki);pocket(-.19,1.33,khaki);pocket(.19,1.33,khaki);pack(khaki,green2)
 torso("Field notebook",(.18,-.42,1.47),(.10,.03,.14),mh("Notebook bark",(.42,.22,.10)))
 torso("Magnifier handle",(-.23,-.43,1.43),(.027,.028,.13),boot,(0,.25,0))
 seam("Magnifier rim",[(-.23+.075*math.cos(math.tau*j/20),-.45,1.58+.075*math.sin(math.tau*j/20)) for j in range(21)],.018,gold)
elif role=="pirate":
 felt=mh("Tricorn charcoal",(.065,.045,.055));red=mh("Captain burgundy",(.35,.035,.046));edge=mh("Aged brass trim",(.65,.37,.10))
 # Three lifted corners with a continuous sculpted rim.
 n=60;vs=[];fs=[]
 for r in (.58,1.00):
  for j in range(n):
   a=math.tau*j/n;z=3.30 if r<.6 else 3.29+.33*(.5+.5*math.cos(3*(a+math.pi/2)))**1.7
   vs.append((r*math.cos(a),r*.77*math.sin(a),z))
 for j in range(n):fs.append((j,(j+1)%n,(j+1)%n+n,j+n))
 me=bpy.data.meshes.new("Tricorn");me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new("HairDetail Tricorn",me);bpy.context.collection.objects.link(o);me.materials.append(felt);m=o.modifiers.new("Felt thickness","SOLIDIFY");m.thickness=.075
 head("hat crown",(0,.02,3.45),(.63,.53,.25),felt)
 face("gold piping",[(math.cos(a),.77*math.sin(a),3.33+.33*(.5+.5*math.cos(3*(a+math.pi/2)))**1.7) for a in [math.tau*j/36 for j in range(37)]],.020,edge)
 for ob in list(bpy.context.scene.objects):
  if ob.name.startswith(("Eye white","Iris","Catchlight")) and ob.location.x>0:bpy.data.objects.remove(ob,do_unlink=True)
 head("eye patch",(.29,-.61,2.67),(.21,.061,.22),felt)
 face("patch strap",[(-.69,-.28,2.91),(-.36,-.52,2.82),(.29,-.66,2.75),(.68,-.27,2.60),(.73,.18,2.66)],.027,felt)
 head("pointed beard",(0,-.26,2.23),(.36,.30,.28),hair)
 for s in (-1,1):
  head("moustache",(s*.13,-.62,2.41),(.17,.06,.055),hair,(0,s*.25,0))
  ring("earring",(s*.79,-.02,2.42),.064,.098,.019,gold)
 vest(red,edge);scarf(red);belt(felt);torso("Captain sash",(0,0,1.30),(.46,.35,.085),red)
 for s in (-1,1):
  seam("coat lapel",[(s*.10,-.32,1.98),(s*.29,-.36,1.75),(s*.13,-.40,1.49)],.025,edge)
else:
 plum=mh("Merchant plum coat",(.32,.13,.20));cream2=mh("Merchant cream linen",(.83,.69,.43));cloth=mh("Rolled fabric teal",(.18,.37,.34));hatbrown=mh("Merchant felt",(.37,.20,.09))
 hat(hatbrown,hatbrown,plum,.92,.75,.30)
 for s in (-1,1):
  head("side curl",(s*.63,-.18,2.91),(.17,.20,.21),hair2)
  head("moustache",(s*.11,-.62,2.41),(.135,.043,.043),hair,(0,s*.25,0))
 vest(plum,cream2);scarf(cream2);belt(boot);pack(boot,plum)
 torso("Travel satchel",(.40,.08,1.13),(.18,.24,.23),boot)
 torso("Satchel clasp",(.44,-.12,1.20),(.055,.025,.05),gold)
 for x in (-.18,.18):
  torso("Rolled textile",(x,.60,1.88),(.15,.14,.15),cloth)
  torso("Textile strap",(x,.70,1.88),(.045,.055,.15),boot)
# The exporter applies modest shape differences while preserving the common rig's joints.
def character_shape(p,n):
 x,y,z=p;hw,hh,tw=shape
 if z>2.08:
  blend=min(1,(z-2.08)/.38)
  sx=1+(hw-1)*blend;sz=1+(hh-1)*blend
  p.x*=sx;p.z=2.55+(z-2.55)*sz
  n.x/=sx;n.z/=sz
 elif .92<z<1.86 and abs(x)<.50:
  blend=max(0,1-abs(z-1.39)/.47)*max(0,1-abs(x)/.50)
  s=1+(tw-1)*blend
  p.x*=s;p.y*=s;n.x/=s;n.y/=s
 n.normalize()
 return p,n
'''
# Build a separate asset name per role; no changes to the player mesh.
assert 'p=ev.matrix_world@v.co;n=(normal_matrix@v.normal).normalized();b0,b1,w=weights(o.name,p)' in source
for role,profile in roles.items():
 if len(sys.argv)>1 and "--" in sys.argv and role not in sys.argv[sys.argv.index("--")+1:]:continue
 code=source.replace('Path("Assets/Resources/CharacterApproved")','Path("Assets/Resources/ResidentArtV2")').replace('out/"villager.bytes"','out/"'+role+'.bytes"')
 code=code.replace('("Hair","Back hair","Swept lock","Brow","Freckle","Nose","Smile")','("HairDetail","Hair","Back hair","Swept lock","Brow","Freckle","Nose","Smile")')
 code=code.replace('segments=32,ring_count=20','segments=24,ring_count=16').replace('cu.bevel_resolution=3;cu.resolution_u=16','cu.bevel_resolution=2;cu.resolution_u=8')
 code=code.replace(marker,repr(role).join(["role=","\n"])+"profile="+repr(profile)+"\n"+addition+"\n"+marker)
 code=code.replace('b0,b1,w=weights(o.name,p)\n  vertices.append','b0,b1,w=weights(o.name,p);p,n=character_shape(p,n)\n  vertices.append')
 code=code.replace('assert len(vertices)>1000 and len(vertices)<200000','assert 1000<len(vertices)<200000 and 0<len(palette)<=64')
 code=code.replace('print("Approved villager:"','print("Resident '+role+':"')
 ast.parse(code);exec(compile(code,role+"_sculpt.py","exec"),{})
