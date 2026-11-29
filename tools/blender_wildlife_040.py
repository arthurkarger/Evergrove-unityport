import bpy, math, os
from mathutils import Vector
OUT=os.path.join(os.getcwd(),"Assets/Resources/Wildlife040")
os.makedirs(OUT,exist_ok=True)
def reset():
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
def mat(i):
    n='C'+str(i)
    return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def ell(loc,scale,i,segments=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=8,location=loc)
    o=bpy.context.object;o.scale=scale;o.data.materials.append(mat(i))
    for f in o.data.polygons:f.use_smooth=True
    return o
def cyl(a,b,r,i):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=r,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_mode='QUATERNION';o.rotation_quaternion=d.to_track_quat('Z','Y');o.data.materials.append(mat(i));return o
def export(name):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,name+'.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False)
# Blender coordinates: Z up, -Y forward; Unity imports FBX.
reset();cyl((0,0,0),(0,-.9,0),.022,0);cyl((0,-.9,0),(0,-1.15,.12),.012,0);ell((.07,-.22,0),(.07,.07,.07),9);export('rod')
reset();cyl((0,0,0),(0,-.65,0),.025,0)
for j in range(16):
    a=j*math.tau/16;b=(j+1)*math.tau/16
    p=(.24*math.cos(a),-.75,.24*math.sin(a));q=(.24*math.cos(b),-.75,.24*math.sin(b))
    cyl(p,q,.016,7);cyl(p,(0,-1.0,0),.006,7)
export('net')
reset();ell((0,0,0),(.08,.08,.10),5);ell((0,0,.065),(.075,.075,.045),7);export('bobber')
for name,color,ground in [('butterfly_yellow',1,False),('butterfly_blue',2,False),('dragonfly',3,False),('beetle',4,True),('ladybug',5,True),('dragonfly_gold',6,False)]:
    reset();ell((0,0,0),(.045,.10,.045),8)
    if ground:
        ell((0,.015,.035),(.09,.12,.07),color)
        for s in [-1,1]:
            for j in [-1,0,1]:cyl((s*.03,j*.06,0),(s*.12,j*.08,-.03),.01,8)
        if name=='ladybug':
            for x in [-.04,.04]:
                for y in [-.03,.045]:ell((x,y,.09),(.018,.018,.012),8)
    else:
        for s in [-1,1]:
            for j in [-1,1]:
                o=ell((s*.12,j*.045,.035),(.15,.09 if 'butterfly' in name else .045,.016),color);o.rotation_euler[1]=s*.17
    export(name)
# Six fish silhouettes, all low-poly with individual proportions and color accents.
for name,color,length,depth in [('fish_lambari',9,.40,.12),('fish_carpa',1,.54,.22),('fish_perca',3,.48,.22),('fish_truta',4,.56,.16),('fish_sardinha',9,.43,.12),('fish_atum',2,.69,.24)]:
    reset()
    ell((0,0,0),(length*.5,depth*.36,depth*.5),color)
    ell((length*.12,0,-depth*.12),(length*.32,depth*.31,depth*.30),7)
    for side in [-1,1]:
        ell((length*.31,side*depth*.31,depth*.1),(.024,.019,.024),8)
    for sign in [-1,1]:
        o=ell((-length*.53,0,sign*depth*.27),(length*.21,.023,depth*.25),color);o.rotation_euler[1]=sign*.45
    ell((-length*.10,0,depth*.42),(length*.19,.024,depth*.22),color)
    export(name)
print('Wildlife models generated')
