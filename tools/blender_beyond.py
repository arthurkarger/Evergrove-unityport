"""Evergrove Beyond biomes: detailed Blender trees with matched mobile LODs."""
from pathlib import Path
import math, random
src=Path("tools/blender_farm.py").read_text()
exec(src.split("def leaf(")[0])
OUT=Path("Assets/Resources/BeyondArt");OUT.mkdir(parents=True,exist_ok=True)
clear()
# Curved, layered leaf fans, not spherical foliage clumps. One combined mesh per model.
def leaf_fan(center,length,width,angle,tilt,col):
    x,y,z=center;dx,dy=math.cos(angle),math.sin(angle);px,py=-dy,dx
    v=[(x,y,z),(x+dx*length*.42+px*width,y+dy*length*.42+py*width,z+tilt*.42),
       (x+dx*length,y+dy*length,z+tilt),(x+dx*length*.42-px*width,y+dy*length*.42-py*width,z+tilt*.42),
       (x+dx*length*.45,y+dy*length*.45,z+tilt*.45+width*.29)]
    m=bpy.data.meshes.new("Leaf");m.from_pydata(v,[],[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(4,1,0),(4,2,1),(4,3,2),(4,0,3)]);m.update()
    o=bpy.data.objects.new("Leaf",m);bpy.context.collection.objects.link(o);finish(o,col)
# Reference-driven crowns: real rounded leaf blades over hidden canopy volumes.
# Keep the original four resource IDs, height proportions, palette and FBX exporter.
def layered_crown(center, radii, rng, pal, droop=False, rows=11, cols=7):
    cx,cy,cz=center; rx,ry,rz=radii
    ell(center,(rx*.86,ry*.86,rz*.83),pal[0])
    verts=[]; faces=[]; colors=[]
    rings=[(.08,5),(.36,8),(.67,12),(.98,15),(1.29,15),(1.60,13),(1.91,10),(2.22,7)]
    def surface(theta,phi):
        return Vector((cx+rx*math.sin(theta)*math.cos(phi),
                       cy+ry*math.sin(theta)*math.sin(phi),
                       cz+rz*math.cos(theta)))
    def normal(theta,phi):
        return Vector((math.sin(theta)*math.cos(phi)/rx,
                       math.sin(theta)*math.sin(phi)/ry,
                       math.cos(theta)/rz)).normalized()
    for k,(theta,count) in enumerate(rings):
        for j in range(count):
            phi=(j+(k%2)*.5)*math.tau/count+rng.uniform(-.09,.09)
            start=theta+rng.uniform(-.055,.055)
            span=rng.uniform(.55,.72) if not droop else rng.uniform(.76,.97)
            w=(rx+ry)*(.115 if not droop else .090)*rng.uniform(.88,1.17)
            outward=normal(min(2.8,start+span*.5),phi)
            side=Vector((-math.sin(phi),math.cos(phi),0))
            base=len(verts)
            # Sample a genuinely curved, lobed blade; lower LODs use the same
            # leaf positions and continuous surface with fewer samples.
            local=[]; row_indices=[]
            for i in range(rows):
                t=i/(rows-1)
                profile=math.sin(math.pi*t)**.72
                if not droop:profile*=1+.09*math.sin(t*math.tau*3)
                a=min(3.02,start+span*t)
                nn=normal(a,phi)
                p=surface(a,phi)+nn*(.025+rx*.055*math.sin(math.pi*t))
                if droop:
                    p.z-=rz*.52*t*t*(.40+.60*math.sin(min(theta,math.pi/2)))
                indices=[]
                for j in range(1 if i in (0,rows-1) else cols):
                    u=0 if i in (0,rows-1) else 2*j/(cols-1)-1
                    q=p+side*(w*profile*u)+nn*(w*.26*profile*(1-u*u))
                    indices.append(len(verts)-base);verts.append(tuple(q))
                row_indices.append(indices)
            for i in range(rows-1):
                left,right=row_indices[i],row_indices[i+1]
                if len(left)==1:
                    for j in range(cols-1):local.append((left[0],right[j],right[j+1]))
                elif len(right)==1:
                    for j in range(cols-1):local.append((left[j],right[0],left[j+1]))
                else:
                    for j in range(cols-1):
                        local.extend(((left[j],right[j],right[j+1]),(left[j],right[j+1],left[j+1])))
            shade=2 if k<2 else 1 if k<5 else 0
            if rng.random()<.23:shade=max(0,min(2,shade+rng.choice((-1,1))))
            for face in local:
                a,b,c=(Vector(verts[base+i]) for i in face)
                if (b-a).cross(c-a).dot(outward)<0:face=face[::-1]
                faces.append(tuple(base+i for i in face));colors.append(shade)
    mesh=bpy.data.meshes.new("Sculpted layered foliage")
    mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new("Rounded overlapping leaf blades",mesh)
    bpy.context.collection.objects.link(obj)
    for col in pal:mesh.materials.append(material(col))
    for poly,shade in zip(mesh.polygons,colors):
        poly.material_index=shade;poly.use_smooth=True

def sculpted_trunk(h,r,lean,bark,rng,swamp):
    # Continuous tapered trunk with a flared, lobed root collar and curved silhouette.
    rings=[(0,1.66),(.045,1.40),(.13,1.02),(.29,.86),(.47,.68),(.64,.48),(.82,.19)]
    n=12;verts=[];faces=[]
    for k,(t,scale) in enumerate(rings):
        for j in range(n):
            a=j*math.tau/n
            flare=1+(.23 if k<2 else .065)*math.cos(a*5+.35)
            rr=r*scale*flare
            verts.append((lean*(t**1.35)+rr*math.cos(a),
                          (math.sin(t*math.pi*1.4)*r*.35 if swamp else 0)+rr*math.sin(a),h*t))
    faces.append(tuple(reversed(range(n))))
    for k in range(len(rings)-1):
        for j in range(n):
            a=k*n+j;b=k*n+(j+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(range((len(rings)-1)*n,len(rings)*n)))
    mesh=bpy.data.meshes.new("Continuous root and trunk");mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new("Sculpted trunk",mesh);bpy.context.collection.objects.link(obj);finish(obj,bark)
    for j in range(5):
        a=j*math.tau/5+rng.uniform(-.13,.13)
        reach=r*(2.0 if swamp else 1.8)
        ell((math.cos(a)*r*.77,math.sin(a)*r*.77,r*.26),(reach,r*.46,r*.44),bark,(0,.12,a))

def tree(name,h,seed,kind,pal,bark,rows=11,cols=7,level=None):
    rng=random.Random(seed)
    swamp=kind=="swamp";birch=kind=="birch";twisted="twisted" in name
    r=h*(.052 if birch else .074 if not swamp else .079)
    lean=h*(.15 if twisted else .085 if swamp else .035)
    sculpted_trunk(h,r,lean,bark,rng,swamp)
    # Three main crowns, arranged asymmetrically rather than five identical balls.
    if swamp:
        crowns=[(lean,0,.76,.24,.24,.24),(-.205,-.035,.55,.245,.23,.29),(.25,.06,.60,.25,.235,.29)]
    elif birch:
        crowns=[(lean,0,.79,.205,.20,.21),(-.18,-.04,.65,.22,.205,.20),(.17,.08,.62,.225,.21,.20)]
    else:
        crowns=[(lean,0,.77,.25,.235,.23),(-.23,-.035,.62,.265,.25,.215),(.235,.065,.64,.265,.25,.215)]
    for j,(x,y,z,rx,ry,rz) in enumerate(crowns):
        center=(x if j==0 else x*h,y*h,z*h)
        stem((lean*.44,0,h*.43),center,r*.58,r*.14,bark)
        layered_crown(center,(rx*h,ry*h,rz*h),rng,pal,swamp,rows,cols)
    export_tree(name,level)
def export_tree(name,level):
    # The shared farm exporter retains its 5500-triangle cap for small props.
    # Only these four trees receive the higher detailed-tree budget.
    objects=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    assert objects
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join()
    o=bpy.context.object;o.name=name
    bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    o.data.calc_loop_triangles();count=len(o.data.loop_triangles)
    lower,upper={None:(27000,31000),"medium":(12000,14500),"far":(6000,8500)}[level]
    assert lower<=count<=upper,(name,level,count)
    folder=OUT if level is None else OUT/"LOD"/level
    folder.mkdir(parents=True,exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+".fbx")),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
    print(name,level or "high",count,"triangles",flush=True)
    clear()

TREE_SPECS=[
    ("isle_golden_oak",3.8,31,"oak",("a9552d","d38b31","ebba55"),"8b5f41"),
    ("isle_golden_birch",4.4,32,"birch",("b47b2e","d9a83c","f2cf6a"),"c8b6a0"),
    ("isle_swamp_willow",4.3,33,"swamp",("28705a","479c55","8ac65d"),"82634b"),
    ("isle_swamp_twisted",3.6,34,"swamp",("315f49","508a4f","79aa59"),"665440"),
]
for spec in TREE_SPECS:
    for level,rows,cols in [(None,11,7),("medium",6,7),("far",6,4)]:
        tree(*spec,rows=rows,cols=cols,level=level)
def shrub(name,pal):
    for j in range(8):
        a=j*math.tau/8;stem((0,0,0),(math.cos(a)*.22,math.sin(a)*.22,.28),.018,.008,"866448")
        for k in range(5):leaf_fan((math.cos(a)*.12,math.sin(a)*.12,.09+k*.055),.32,.11,a+k*.25,.07,pal[k%3])
    export(name)
shrub("isle_autumn_shrub",("b96d34","d59445","d9b35f"))
shrub("isle_swamp_fern",("426d48","648c56","85a969"))
for x,y,h in [(-.13,.03,.22),(.10,-.10,.15),(.14,.13,.29)]:
    stem((x,y,0),(x,y,h),.035,.028,"e5d2b1")
    ell((x,y,h),(.12,.11,.06),"bc603c")
    ell((x-.035,y-.035,h+.045),(.02,.025,.012),"f1ddc6")
export("isle_mushroom_cluster")
for j in range(19):
    a=j*2.4;r=.035*j
    leaf_fan((math.cos(a)*r*.35,math.sin(a)*r*.35,.022+j*.002),.19,.07,a,.013,("b76531","d89138","dabb5b")[j%3])
export("isle_leaf_pile")
def rock(name,moss):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(0,0,.21));o=bpy.context.object;o.scale=(.44,.32,.29);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,"75746b")
    for i in range(7):
        a=i*2.4;ell((math.cos(a)*.23,math.sin(a)*.16,.37),(.14,.10,.045),moss[i%len(moss)])
    export(name)
rock("isle_autumn_rock",("b87c39","c7a455"))
rock("isle_swamp_moss",("55794b","71935c","879e61"))
for j in range(10):
    a=j*2.4;x=math.cos(a)*.16;y=math.sin(a)*.16;h=.44+(j%4)*.08
    stem((x,y,0),(x+.055,y,h),.012,.009,"698b52")
    leaf_fan((x,y,.14),.38,.035,a,.27,"7da063")
    if j%3==0:stem((x+.055,y,h-.05),(x+.055,y,h+.11),.032,.028,"93633f")
export("isle_swamp_reeds")
stem((-.53,0,.13),(.53,0,.13),.19,.16,"73583f")
for j in range(4):ell((-.31+j*.19,0,.29),(.14,.13,.04),"75915a")
export("isle_swamp_log")
# Open notch in a lily pad, a small cream blossom.
verts=[(0,0,.018)];faces=[]
for j in range(25):
    a=.28+j*(math.tau-.56)/24;verts.append((.31*math.cos(a),.27*math.sin(a),.025))
for j in range(1,25):faces.append((0,j,j+1));faces.append((0,j+1,j))
m=bpy.data.meshes.new("Lily pad");m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new("Lily pad",m);bpy.context.collection.objects.link(o);finish(o,"658f4f")
for j in range(7):
    a=j*math.tau/7;ell((-.065+.065*math.cos(a),.04+.065*math.sin(a),.085),(.060,.031,.027),"f6e8ce",(0,0,a))
ell((-.065,.04,.10),(.035,.035,.025),"e6bc5d")
export("isle_lily_pad")
