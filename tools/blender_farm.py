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
