"""Blender-authored Evergrove farming assets. Run with Blender in background."""
import bpy, math
from mathutils import Vector
from pathlib import Path
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/FarmArt"
OUT.mkdir(parents=True,exist_ok=True)
M={}
def material(hex):
    if hex not in M:
        m=bpy.data.materials.new("C"+hex)
        m.diffuse_color=tuple(int(hex[i:i+2],16)/255 for i in (0,2,4))+(1,)
        M[hex]=m
    return M[hex]
def finish(o,col):
    o.data.materials.append(material(col))
    for p in o.data.polygons:p.use_smooth=True
    return o
def ell(p,s,c,rot=(0,0,0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10,ring_count=6,location=p)
    o=bpy.context.object;o.scale=s;o.rotation_euler=rot
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,c)
def box(p,s,c,bevel=.02):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object;o.dimensions=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=o.modifiers.new("Soft edges","BEVEL");b.width=bevel;b.segments=2
    bpy.ops.object.modifier_apply(modifier=b.name)
    return finish(o,c)
def stem(a,b,r1,r2,c):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=9,radius1=r1,radius2=r2,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_mode="QUATERNION";o.rotation_quaternion=d.to_track_quat("Z","Y")
    return finish(o,c)
def clear():
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
def export(name):
    obs=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    assert obs
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join()
    o=bpy.context.object
    bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    o.name=name
    o.data.calc_loop_triangles()
    assert len(o.data.loop_triangles)<=5500,(name,len(o.data.loop_triangles))
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False)
    print(name,len(o.data.loop_triangles))
    clear()
def leaf(x,y,z,a,size,tilt=.65):
    ell((x,y,z),(.047*size,.16*size,.022*size),"6b9950",(tilt,0,a))
def crop(c,stage):
    scale=(.35,.60,.82,1)[stage];h=(.26,.60,.30,.59,.78,.32,.46)[c]*scale
    for j in range(3 if c in (0,1,2,6) else 2):
        a=j*math.tau/3+.35;x=.15*math.cos(a);y=.15*math.sin(a)
        stem((x,y,.05),(x,y,h+.08),.014,.009,"4e823f")
        for k in range(2 if stage==0 else 4):
            ang=a+k*2.4;z=.10+h*(k+1)/5
            leaf(x+.06*scale*math.cos(ang),y+.06*scale*math.sin(ang),z,ang,scale)
        if stage==3:
            if c==0:
                ell((x,y,.105),(.06,.055,.09),"e69445")
            elif c==1:
                for k in range(4):
                    for side in (-1,1):
                        ell((x+side*.025,y,h-.035+k*.036),(.024,.022,.047),"dfb857",(0,side*.5,0))
            elif c==2:
                ell((x,y,.085),(.082,.065,.043),"b89565")
            elif c in (3,5):
                for k in range(3):
                    angle=k*2.1+a;xx=x+.07*math.cos(angle);yy=y+.07*math.sin(angle)
                    ell((xx,yy,h*.55+.08+k*.035),(.062,.06,.065 if c==3 else .077),"d6614b" if c==3 else "d94853")
                    if c==5:
                        for v in range(4):ell((xx+.049*math.cos(v*math.pi/2),yy+.049*math.sin(v*math.pi/2),h*.55+.065+k*.035),(.007,.007,.01),"f5d6a2")
            elif c==4:
                ell((x+.045,y,h*.70),(.057,.055,.13),"eac35c",(0,.2,0))
            elif c==6:
                for k in range(5):
                    ang=k*math.tau/5;ell((x+.052*math.cos(ang),y+.052*math.sin(ang),h+.08),(.041,.036,.018),"f2d9a9")
                ell((x,y,h+.09),(.039,.039,.025),"dca74a")
    export("crop_%d_%d"%(c,stage))
clear()
for wet in (False,True):
    box((0,0,.034),(.87,.87,.068),"634934" if wet else "9b714a")
    for x in (-.25,0,.25):
        ell((x,0,.064),(.10,.36,.027),"72543b" if wet else "ab8256")
    export("soil_wet" if wet else "soil_dry")
for c in range(7):
    for s in range(4):crop(c,s)
# Blender Z-up, tool extends toward Unity +Z after FBX conversion.
for name in ("hoe","shovel","water"):
    if name=="water":
        ell((0,-.16,-.055),(.16,.18,.13),"8bafb0")
        stem((0,-.24,0),(0,-.40,.12),.06,.032,"8bafb0")
        ell((0,-.40,.12),(.065,.04,.05),"b1c7be")
        for i in range(8):
            a=i*math.tau/8
            ell((0,.02+.10*math.cos(a),.02+.10*math.sin(a)),(.035,.038,.038),"71989a")
    else:
        stem((0,0,0),(0,-.45,0),.026,.022,"a7794c")
        if name=="hoe":box((0,-.44,-.05),(.27,.11,.08),"afc0b9")
        else:ell((0,-.49,0),(.115,.14,.034),"afc0b9")
    export(name)

# Event assets, authored in Blender; share the existing FarmArt resource pipeline.
# All exported models are triangulation-budget validated by export().
clear()
# faceted star: alternating points with a solid thickness
verts=[]
for z in (.04,.20):
    for i in range(10):
        a=math.pi/2+i*math.pi/5
        r=.19 if i%2==0 else .085
        verts.append((math.cos(a)*r,math.sin(a)*r,z))
faces=[tuple(reversed(range(10))),tuple(range(10,20))]+[(i,(i+1)%10,(i+1)%10+10,i+10) for i in range(10)]
mesh=bpy.data.meshes.new("Star fragment");mesh.from_pydata(verts,[],faces);mesh.update()
o=bpy.data.objects.new("Star fragment",mesh);bpy.context.collection.objects.link(o);o.data.materials.append(material("f6c86b"))
export("event_star")
# mushroom cluster
for x,y,s in ((0,0,1),(.19,.06,.65),(-.15,.09,.55)):
    stem((x,y,.02),(x,y,.25*s),.047*s,.028*s,"b8dfca")
    ell((x,y,.27*s),(.18*s,.18*s,.085*s),"65c6bf")
    for a in range(4):
        ang=a*math.tau/4
        ell((x+.09*s*math.cos(ang),y+.09*s*math.sin(ang),.33*s),(.022*s,.022*s,.008*s),"ddf6d9")
export("event_mushroom")
# bottle with parchment and cork
ell((0,0,.15),(.09,.09,.16),"75b2a5")
stem((0,0,.23),(0,0,.37),.046,.035,"6aa495")
stem((0,0,.37),(0,0,.405),.034,.038,"c19564")
box((0,-.081,.16),(.11,.018,.11),"e9d9ac",.005)
export("event_bottle")
# chest with banded lid and latch
box((0,0,.16),(.58,.39,.32),"936039",.035)
box((0,0,.35),(.61,.41,.15),"bc8752",.045)
for x in (-.21,.21):
    box((x,-.20,.24),(.048,.025,.37),"b6a074",.006)
    box((x,0,.43),(.048,.40,.022),"b6a074",.006)
box((0,-.22,.28),(.095,.035,.09),"e2bd72",.009)
export("event_treasure")
# wreck: ribbed hull, broken planks and cargo
for i in range(9):
    y=(i-4)*.18;w=.46*(1-.075*abs(i-4))
    box((0,y,.12),(.75*w/.46,.17,.16),"976341",.025)
    for side in (-1,1):
        stem((side*w*.68,y,.10),(side*w,y,.46),.045,.036,"b27f53")
for side in (-1,1):
    for k in range(3):
        for j in range(2):
            box((side*(.28+.06*k),-.40+j*.72,.20+k*.105),(.105,.68,.12),"a16c43",.02)
stem((.06,.15,.16),(.21,.28,.87),.062,.036,"805033")
box((-.05,-.25,.34),(.31,.29,.29),"bc8d56",.02)
export("event_wreck")
# market: wheeled cart with canopy, goods and a handcrafted merchant
box((0,0,.64),(1.27,.65,.13),"a77547",.035)
for x in (-.5,.5):
    for y in (-.25,.25):
        stem((x,y,.1),(x,y,1.51),.035,.035,"86603d")
    ell((x,0,.24),(.085,.23,.23),"705239")
for j in range(7):
    box((-.54+j*.18,0,1.53),(.18,.89,.07),"e2b769" if j%2==0 else "a95e54",.02)
for j in range(5):
    ell((-.48+j*.22,-.19,.76),(.075,.075,.075),"d48c50" if j%2==0 else "769f5f")
ell((0,.17,1.12),(.19,.15,.23),"5e8d83")
ell((0,.15,1.39),(.19,.17,.18),"d7aa83")
ell((0,.15,1.51),(.23,.20,.055),"a88049")
for x in (-.067,.067):ell((x,-.009,1.40),(.015,.012,.018),"473a31")
export("event_merchant")

# Wild Horizons: original Blender meshes for the five biomes and collectible resources.
clear()
# Continuous upright trunk, with a restrained natural curve and root at Z=0.
levels=18
sides=12
height=3.35
verts=[]
faces=[]
for j in range(levels+1):
    t=j/levels
    z=height*t
    cx=.16*t*t
    cy=.055*math.sin(t*math.pi)
    r=(.145-.063*t)*(1+.055*math.sin(j*2.1))
    if j==0:r*=1.20
    for k in range(sides):
        a=k*math.tau/sides
        verts.append((cx+r*math.cos(a),cy+r*math.sin(a),z))
for j in range(levels):
    for k in range(sides):
        a=j*sides+k;b=j*sides+(k+1)%sides
        faces.append((a,b,b+sides,a+sides))
faces.append(tuple(reversed(range(sides))))
faces.append(tuple(levels*sides+k for k in range(sides)))
mesh=bpy.data.meshes.new("Palm trunk");mesh.from_pydata(verts,[],faces);mesh.update()
o=bpy.data.objects.new("Upright palm trunk",mesh);bpy.context.collection.objects.link(o)
for col in ("9c7950","8b6845","aa865a"):mesh.materials.append(material(col))
for poly in mesh.polygons:
    poly.use_smooth=True
    poly.material_index=1 if poly.index//sides%4==1 else 2 if poly.index//sides%4==2 else 0
# Curved fronds with pointed tips and a central ridge; no stacked ellipsoid segments.
for j in range(10):
    angle=j*math.tau/10
    forward=Vector((math.cos(angle),math.sin(angle),0))
    side=Vector((-math.sin(angle),math.cos(angle),0))
    origin=Vector((.16,0,height-.015))
    length=1.26 if j%2==0 else 1.06
    points=[];faces=[]
    for k in range(13):
        t=k/12
        z=.40*math.sin(t*math.pi)-.35*t*t
        center=origin+forward*(t*length)+Vector((0,0,z))
        width=max(.006,.20*math.sin(math.pi*t)**.85)
        points.extend([tuple(center-side*width),tuple(center+Vector((0,0,.045*math.sin(math.pi*t)))),tuple(center+side*width)])
    for k in range(12):
        a=k*3
        faces.extend([(a,a+3,a+4,a+1),(a+1,a+4,a+5,a+2)])
    mesh=bpy.data.meshes.new("Palm frond");mesh.from_pydata(points,[],faces);mesh.update()
    leaf=bpy.data.objects.new("Curved frond",mesh);bpy.context.collection.objects.link(leaf)
    finish(leaf,("527f45","72994f","8aac5d")[j%3])
    bpy.context.view_layer.objects.active=leaf;leaf.select_set(True)
    modifier=leaf.modifiers.new("Leaf thickness","SOLIDIFY");modifier.thickness=.018
    bpy.ops.object.modifier_apply(modifier=modifier.name);leaf.select_set(False)
for j in range(3):
    a=j*math.tau/3
    ell((.16+.15*math.cos(a),.15*math.sin(a),height-.18),(.12,.12,.15),"876043")
export("biome_palm")
for j in range(7):
    a=j*math.tau/7
    for k in range(4):
        r=.09+k*.10
        ell((r*math.cos(a),r*math.sin(a),.12+.07*k),(.14,.055,.027),"6e9e53" if k%2 else "427c46",(0,-.3,a))
export("biome_fern")
for j in range(5):
    a=j*math.tau/5;x=.20*math.cos(a);y=.20*math.sin(a);h=.24+.08*(j%3)
    stem((x,y,0),(x,y,h),.018,.012,"56864c")
    for k in range(5):
        b=k*math.tau/5
        ell((x+.065*math.cos(b),y+.065*math.sin(b),h),(.060,.037,.025),["e9bd83","e7a6b0","eae2b4"][j%3],(0,0,b))
    ell((x,y,h+.018),(.035,.035,.026),"d2a44e")
export("biome_wildflowers")
for j in range(7):
    a=j*math.tau/7;x=.17*math.cos(a);y=.17*math.sin(a);h=.55+.15*(j%3)
    stem((x,y,0),(x*1.4,y*1.4,h),.016,.009,"72945b")
    ell((x*1.4,y*1.4,h),(.034,.034,.10),"79583e")
    ell((x*1.4+.08,y*1.4,.22),(.14,.032,.035),"779d5b",(0,-.7,a))
export("biome_reeds")
for j in range(4):
    a=j*math.tau/4
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,location=(.18*math.cos(a),.18*math.sin(a),.23+.07*(j%2)))
    o=bpy.context.object;o.scale=(.35,.28,.29+.05*j);o.rotation_euler=(.13*j,.25*j,a)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    finish(o,["90958a","757f78","a7aa99"][j%3])
export("biome_rock")
ell((0,0,.13),(.15,.14,.13),"90613e",(0,.15,.3))
for j in range(3):ell((.035*math.cos(j*2.1),.035*math.sin(j*2.1),.248),(.014,.014,.008),"523a29")
export("biome_coconut")
stem((-.19,0,.10),(.19,0,.10),.10,.093,"765038")
for s in (-1,1):
    stem((s*.19,0,.10),(s*.195,0,.10),.086,.086,"c89d6e")
    stem((s*.195,0,.10),(s*.199,0,.10),.055,.055,"a6754c")
export("biome_hardwood")
for j in range(5):
    a=j*math.tau/5
    stem((0,0,0),(.1*math.cos(a),.1*math.sin(a),.20),.012,.007,"4c7444")
    ell((.1*math.cos(a),.1*math.sin(a),.20),(.105,.048,.022),"80ad5d",(0,-.4,a))
export("biome_herb")
for j in range(3):
    ell((.08*math.cos(j*2.1),.08*math.sin(j*2.1),.07),(.12,.10,.075),["b77559","cc9274","9e624c"][j],(0,.2*j,j))
export("biome_clay")
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,location=(0,0,.11))
o=bpy.context.object;o.scale=(.16,.13,.12);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,"686f69")
for j in range(5):
    a=j*math.tau/5
    ell((.095*math.cos(a),.095*math.sin(a),.16),(.054,.04,.052),["b6754e","d99460","a66747"][j%3],(0,.4,a))
export("biome_copper")
