"""Generate original seasonal FX meshes and a tileable surface detail texture in Blender."""
import bpy, math, random
from pathlib import Path
from mathutils import noise, Vector
OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/SeasonArt"
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def export(name, vertices, faces):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False)
def blade(name, broad):
    verts=[];faces=[]
    for i in range(11):
        t=i/10
        width=max(.018,math.sin(math.pi*t)**(.65 if broad else 1.15)*(.34 if broad else .27))
        for j in range(5):
            u=(j-2)/2
            verts.append((u*width,t-.5, .12*math.sin(t*math.pi)+.05*(1-u*u)*math.sin(t*math.pi)))
    for i in range(10):
        for j in range(4):
            k=i*5+j;faces.append((k,k+1,k+6,k+5))
    export(name,verts,faces)
blade("autumn_leaf",False)
blade("spring_petal",True)
verts=[];faces=[]
def bar(x,y,dx,dy,width):
    length=math.hypot(dx,dy)
    sx=-dy/length*width;sy=dx/length*width
    k=len(verts)
    verts.extend([(x+sx,y+sy,0),(x-sx,y-sy,0),(x+dx-sx,y+dy-sy,0),(x+dx+sx,y+dy+sy,0)])
    faces.append((k,k+1,k+2,k+3))
for i in range(6):
    a=i*math.tau/6;dx,dy=math.cos(a),math.sin(a)
    bar(0,0,dx*.5,dy*.5,.027)
    for t in (.24,.36):
        for sign in (-1,1):
            b=a+sign*math.pi/3
            bar(dx*t,dy*t,math.cos(b)*.13,math.sin(b)*.13,.018)
export("snowflake",verts,faces)
# RGB masks: fine snow crystals, layered leaf litter, broad snow accumulation.
n=128
img=bpy.data.images.new("Season ground detail",width=n,height=n,alpha=False)
pixels=[]
rng=random.Random(860)
for y in range(n):
    for x in range(n):
        u=x/n*math.tau;v=y/n*math.tau
        a=noise.noise_vector(Vector((math.cos(u)*2.1,math.sin(u)*2.1,math.cos(v)*2.1+math.sin(v)*2.1)))
        b=.5+.25*math.sin(u*13+math.sin(v*9))*math.sin(v*11+math.cos(u*6))
        r=.5+a.x*.23+rng.uniform(-.14,.14)
        g=b+a.y*.16
        z=.5+.22*math.sin(u*3+math.sin(v*2))*.8+.13*a.z
        pixels.extend([max(0,min(1,q)) for q in (r,g,z)]+[1])
img.pixels.foreach_set(pixels)
img.filepath_raw=str(OUT/"ground_detail.png")
img.file_format='PNG'
img.save()
