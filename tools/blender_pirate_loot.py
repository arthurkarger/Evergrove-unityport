"""Blender-authored low-poly Evergrove cotton and pirate items."""
from pathlib import Path
import math
source=Path("tools/blender_farm.py").read_text()
exec(source.split("def leaf(")[0])
clear()
# Cotton sprig: short stems, soft cotton bolls and leaves.
for x,y,z in [(-.12,.01,.22),(.10,-.04,.27),(0,.09,.32)]:
    stem((0,0,.015),(x,y,z),.018,.012,"64834c")
    ell((x,y,z),(.084,.077,.072),"e5dec9")
    for j in range(3):
        a=j*math.tau/3
        ell((x+.038*math.cos(a),y+.038*math.sin(a),z+.025),(.058,.055,.05),"f9f2df")
ell((-.08,.025,.10),(.10,.037,.025),"7aa35a",(0,.3,.45))
ell((.08,-.02,.15),(.095,.033,.022),"7aa35a",(0,-.3,-.5))
export("cotton")
# Folded textile.
for j in range(3): box((0,0,.04+j*.055),(.32,.25,.065),"eadcc0" if j%2==0 else "cdbb99",.022)
export("fabric")
# Raw gold-bearing rock.
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(0,0,.13))
o=bpy.context.object;o.scale=(.19,.16,.14);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,"646962")
for p,s in [((-.08,-.06,.23),(.07,.06,.05)),((.09,-.10,.14),(.07,.045,.05)),((.10,.05,.22),(.05,.06,.055))]:
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=p)
    o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,"e5b349")
export("gold_ore")
# Wooden ship wheel, vertical in world.
bpy.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=6,location=(0,0,.37),rotation=(math.pi/2,0,0),major_radius=.23,minor_radius=.035)
finish(bpy.context.object,"b9864e")
for i in range(8):
    a=i*math.tau/8;dx,dz=math.cos(a),math.sin(a)
    stem((dx*.05,0,.37+dz*.05),(dx*.32,0,.37+dz*.32),.022,.028,"90623d")
    ell((dx*.32,0,.37+dz*.32),(.032,.032,.035),"c39256")
stem((0,-.045,.37),(0,.045,.37),.075,.075,"bb8c52")
export("helm")
# Treasure map scroll prop.
box((0,0,.035),(.32,.22,.035),"e8cea0",.015)
for x in (-.155,.155): stem((x,-.13,.045),(x,.13,.045),.025,.025,"bb9056")
export("treasure_map")
OUT=Path("Assets/Resources/VillageArt");OUT.mkdir(parents=True,exist_ok=True)
# Pirate flag, subtly waving cloth and skull insignia.
stem((-.30,0,0),(-.30,0,1.8),.065,.044,"956842")
ell((-.30,0,1.81),(.072,.072,.075),"d3a968")
verts=[];faces=[]
for row in range(5):
    for col in range(9):
        u=col/8;v=row/4
        verts.append((-.25+u*.80,math.sin(u*math.pi*2)*.045,1.70-v*.51+(0.045*math.sin(u*8) if row==4 else 0)))
for row in range(4):
    for col in range(8):
        i=row*9+col;faces.append((i,i+1,i+10,i+9))
mesh=bpy.data.meshes.new("Waving cloth");mesh.from_pydata(verts,[],faces);mesh.update();o=bpy.data.objects.new("Flag",mesh);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o;finish(o,"303a37")
bpy.ops.object.select_all(action="DESELECT")
o.select_set(True);mod=o.modifiers.new("Cloth thickness","SOLIDIFY");mod.thickness=.012;bpy.ops.object.modifier_apply(modifier=mod.name)
for side in (-1,1):
    y=side*.052
    ell((.12,y,1.46),(.105,.014,.10),"eae1c8")
    box((.12,y,1.375),(.11,.018,.065),"eae1c8",.008)
    for dx in (-.039,.039):ell((.12+dx,y+side*.012,1.47),(.025,.008,.027),"303a37")
    for d in (-1,1):stem((.025,y,1.31+d*.065),(.215,y,1.31-d*.065),.016,.016,"eae1c8")
export("pirate_flag")
# Open decorative chest with timber planks and non-interactive imitation gold coins.
box((0,0,.065),(1.12,.73,.13),"714b30",.025)
for x in (-.52,.52):box((x,0,.26),(.10,.73,.40),"98623d",.02)
for y in (-.32,.32):box((0,y,.26),(1.04,.09,.40),"a36d43",.02)
for x in (-.40,.40):
    box((x,-.375,.27),(.075,.025,.40),"c49752",.007)
    box((x,.375,.27),(.075,.025,.40),"c49752",.007)
box((0,.36,.67),(1.12,.11,.51),"a36d43",.035)
for x in (-.40,.40):box((x,.295,.67),(.08,.025,.49),"d0a35a",.007)
box((0,-.385,.28),(.15,.04,.15),"d7aa5d",.015)
for j in range(18):
    x=-.43+(j%6)*.17;y=-.22+(j//6)*.19;z=.40+.06*math.sin(j*2.1)
    stem((x,y,z),(x,y,z+.035),.09,.09,"f0c65d" if j%3 else "dca747")
export("fake_chest")
