"""Pose and animate the existing EVG1 Traveler sculpt in Blender.
Exports the same animation samples used by the Unity articulated character.
Run from repo root: blender -b --python-exit-code 1 --python tools/blender_traveler_sleep.py
"""
import bpy, math, struct, json
from pathlib import Path
from mathutils import Vector, Quaternion

OUT=Path("Assets/Resources/HousingArt")
SRC=OUT/"traveler.bytes"
assert SRC.is_file(), "Generate traveler.bytes using blender_housing.py first"
bpy.ops.wm.read_factory_settings(use_empty=True)
with SRC.open("rb") as f:
    def read(fmt):
        return struct.unpack("<"+fmt,f.read(struct.calcsize("<"+fmt)))
    magic,count=read("II")
    assert magic==0x45564731 and 0<count<=64
    palette=[read("3f") for i in range(count)]
    n,=read("I")
    assert 0<n<200000
    data=[read("6f2Bf") for _ in range(n)]
    faces=[];slots=[]
    for i in range(count):
        k,=read("I")
        indices=read(str(k)+"I") if k else ()
        for j in range(0,k,3):
            a,b,c=indices[j:j+3]
            faces.append((a,c,b));slots.append(i)
def basis(v):return Vector((v[0],-v[2],v[1]))
mesh=bpy.data.meshes.new("Traveler continuous sculpt")
mesh.from_pydata([basis(v[:3]) for v in data],[],faces);mesh.update()
body=bpy.data.objects.new("Traveler",mesh);bpy.context.collection.objects.link(body)
for i,color in enumerate(palette):
    m=bpy.data.materials.new("Traveler material %02d"%i);m.diffuse_color=(*color,1);mesh.materials.append(m)
for p,i in zip(mesh.polygons,slots):
    p.material_index=i;p.use_smooth=True
S=1.75/3.69
names=["body","head","leftArm","rightArm","leftLeg","rightLeg","eyeL","eyeR"]
pivots=[(0,0,0),(0,2.02,0),(-.29,1.77,0),(.29,1.77,0),(-.18,1.14,0),(.18,1.14,0),(-.275,2.66,.516),(.275,2.66,.516)]
arm=bpy.data.armatures.new("Traveler sleep skeleton")
rig=bpy.data.objects.new("Traveler rig",arm);bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
for i,name in enumerate(names):
    bone=arm.edit_bones.new(name);bone.head=basis(pivots[i])*S;bone.tail=bone.head+Vector((0,.15,0))
    if i:bone.parent=arm.edit_bones[names[1 if i>=6 else 0]]
bpy.ops.object.mode_set(mode="OBJECT")
groups=[body.vertex_groups.new(name=name) for name in names]
for i,v in enumerate(data):
    a,b,w=v[6:];groups[a].add([i],w,"REPLACE")
    if b!=a and w<1:groups[b].add([i],1-w,"REPLACE")
mod=body.modifiers.new("Articulated Traveler","ARMATURE");mod.object=rig
# Each joint uses the existing Unity pivot and Euler convention; keyframe
# interpolation is evaluated in Blender and exported at 30 fps.
def vec(v):return dict(zip(("x","y","z"),v))
z=(0,0,0)
p=(-.69,.46,0);b=(0,0,-90);h=(-5,0,7)
la=(-45,0,30);ra=(-68,0,-23);ll=(-24,0,-10);rl=(-43,0,13)
def key(t,p,b,h,la,ra,ll,rl,eyes):return (t,p,b,h,la,ra,ll,rl,eyes)
sleep=[key(0,p,b,h,la,ra,ll,rl,.035),key(1.4,(-.69,.474,0),b,(-3,0,7),la,ra,ll,rl,.035),key(2.8,p,b,h,la,ra,ll,rl,.035)]
wake=[key(0,p,b,h,la,ra,ll,rl,.035),
 key(.30,(-.69,.485,0),(0,0,-85),(-16,0,12),(-62,0,38),ra,ll,rl,.10),
 key(.73,(-.33,.27,0),(12,0,-50),(-12,0,0),(-30,0,38),(-53,0,-33),(-55,0,-9),(-60,0,9),.8),
 key(1.15,(-.10,-.09,0),(18,0,-12),(-9,0,0),(-30,0,14),(-35,0,-14),(-27,0,-4),(-32,0,4),1),
 key(1.62,z,(-5,0,0),(-9,0,0),(-118,0,30),(-118,0,-30),z,z,1),
 key(2.10,z,z,z,(0,0,6),(0,0,-6),(0,0,-2),(0,0,2),1)]
# Use an auxiliary action to bake author-authored curves without changing bone
# axes or requiring Unity to import a second skinned character.
control=bpy.data.objects.new("Unity pose curves",None);bpy.context.collection.objects.link(control)
fields=["position","body","head","leftArm","rightArm","leftLeg","rightLeg"]
scene=bpy.context.scene;scene.render.fps=30
C=Quaternion((1,0,0),math.pi/2)
def unity_quat(e):
    x,y,z=map(math.radians,e)
    return Quaternion((0,1,0),y)@Quaternion((1,0,0),x)@Quaternion((0,0,1),z)
def pose(values,eyes,frame):
    for i,name in enumerate(names):
        bone=rig.pose.bones[name];bone.rotation_mode="QUATERNION"
        bone.rotation_quaternion=C@unity_quat(values[i+1])@C.inverted() if i<6 else Quaternion()
        bone.location=basis(values[0]) if i==0 else (0,0,0)
        bone.scale=(1,1,eyes) if i>=6 else (1,1,1)
        for prop in ("rotation_quaternion","location","scale"):bone.keyframe_insert(prop,frame=frame)
def bake(label,keys,start):
    control.animation_data_clear()
    for row in keys:
        frame=1+row[0]*30
        for name,v in zip(fields,row[1:8]):
            for axis,value in enumerate(v):
                k=name+str(axis);control[k]=float(value);control.keyframe_insert(data_path='["'+k+'"]',frame=frame)
        control["eyes"]=float(row[-1]);control.keyframe_insert(data_path='["eyes"]',frame=frame)
    frames=[]
    total=round(keys[-1][0]*30)
    for i in range(total+1):
        scene.frame_set(i+1)
        vals=[tuple(float(control[name+str(j)]) for j in range(3)) for name in fields]
        eyes=float(control["eyes"])
        frames.append(dict(time=i/30,eyes=eyes,**{name:vec(v) for name,v in zip(fields,vals)}))
        pose(vals,eyes,start+i)
    return frames
result={"sleep":bake("Sleep",sleep,1),"wake":bake("Wake",wake,90)}
(OUT/"traveler_sleep_motion.json").write_text(json.dumps(result,separators=(",",":")),encoding="utf8")
scene.frame_start=1;scene.frame_end=153;scene.timeline_markers.new("Sleeping / breathing",frame=1);scene.timeline_markers.new("Wake / sit / stretch",frame=90)
scene.frame_set(1)
body.select_set(True);bpy.context.view_layer.objects.active=body
preview=Path("blender-output");preview.mkdir(exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str((preview/"traveler_sleep.blend").resolve()))
print("Traveler sleep/wake:",len(result["sleep"]),len(result["wake"]),"frames;",len(faces),"triangles")
