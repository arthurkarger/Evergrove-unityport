"""Reference-driven decorative meshes, generated in Blender with grounded origins."""
import bpy, math, random, os, json, hashlib
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi
ROOT=Path(__file__).resolve().parents[1]
KEY=os.environ["COTTAGE_ITEM"]
R=random.Random(831)
V=[]; F=[]; M=[]; colors=[]
def face(points, color, kind="plain"):
    key="C"+color+"_"+kind
    if key not in colors: colors.append(key)
    i=len(V); V.extend(tuple(p) for p in points)
    F.append(tuple(range(i,i+len(points)))); M.append(colors.index(key))
def basis(n):
    n=Vector(n).normalized()
    u=n.cross(Vector((0,0,1)) if abs(n.z)<.9 else Vector((0,1,0))).normalized()
    return u,n.cross(u)
def tube(points,radii,color,kind="wood",sides=12):
    rings=[]
    for i,p in enumerate(points):
        p=Vector(p); n=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(i-1,0)])
        u,v=basis(n)
        rings.append([p+radii[i]*(u*cos(2*pi*j/sides)+v*sin(2*pi*j/sides)) for j in range(sides)])
    for a,b in zip(rings,rings[1:]):
        for j in range(sides): face([a[j],a[(j+1)%sides],b[(j+1)%sides],b[j]],color,kind)
    face(rings[0][::-1],color,kind);face(rings[-1],color,kind)
def lathe(profile,color,kind="ceramic",sides=40):
    rings=[[(r*cos(2*pi*j/sides),r*sin(2*pi*j/sides),z) for j in range(sides)] for z,r in profile]
    for a,b in zip(rings,rings[1:]):
        for j in range(sides): face([a[j],a[(j+1)%sides],b[(j+1)%sides],b[j]],color,kind)
    if profile[0][1]>0: face(rings[0][::-1],color,kind)
    if profile[-1][1]>0: face(rings[-1],color,kind)
def blade(p,n,length,width,color,angle=0,kind="plain"):
    # Closed, curved leaf or petal with a raised central vein and pointed tip.
    p=Vector(p); n=Vector(n).normalized();u,v=basis(n)
    a=u*cos(angle)+v*sin(angle); b=n.cross(a)
    outline=[(-.50,0),(-.30,-.68),(.06,-1),(.34,-.60),(.50,0),(.34,.60),(.06,1),(-.30,.68)]
    ring=[p+a*(x*length)+b*(y*width*.5) for x,y in outline]
    top=p+n*(width*.19); bot=p-n*(width*.055)
    for i in range(8):
        j=(i+1)%8;face([ring[i],ring[j],top],color,kind);face([ring[j],ring[i],bot],color,kind)
def flower(p,n,size,palette):
    n=Vector(n).normalized();u,v=basis(n);p=Vector(p);offset=R.random()*pi
    for j in range(5):
        a=offset+2*pi*j/5;d=u*cos(a)+v*sin(a)
        nn=(n+d*.20).normalized(); bu,bv=basis(nn)
        blade(p+d*size*.52,nn,size*1.04,size*.69,R.choice(palette),math.atan2(d.dot(bv),d.dot(bu)))
    # Golden center, small raised disc with stamens.
    tube([p,p+n*size*.22],[size*.21,size*.17],"e7b35a","plain",8)
def pot(r,h,clay,trim):
    lathe([(0,r*.69),(.025,r*.78),(.045,r*.80),(h*.80,r*.92),(h*.88,r),(h,r),(h+.008,r*.90),(h*.92,r*.83),(h*.85,r*.81)],clay)
    lathe([(h*.76,r*.92),(h*.79,r*.95),(h*.81,r*.94)],trim)
    lathe([(h*.89,r*.82),(h*.90,r*.82)],"61452e","soil")
def foliage(p,n,l,w):
    blade(p,n,l,w,R.choice(["416b32","547e36","67933e","82a64b"]),R.random()*2*pi)
def sphere_cluster(center,radius,palette,count):
    c=Vector(center)
    for k in range(count):
        z=1-2*(k+.5)/count; a=k*2.399963+R.uniform(-.15,.15)
        n=Vector((math.sqrt(1-z*z)*cos(a),math.sqrt(1-z*z)*sin(a),z))
        flower(c+n*radius*.80,n,radius*.33,palette)
def flowerpot():
    pot(.325,.36,"b97750","d79667")
    for x,y,z,pal in [(-.14,0,.72,["e88fa5","f7b8c7"]),(.02,.045,.82,["edc76b","ffe09a"]),(.15,-.025,.70,["e88fa5","f7b8c7"])]:
        tube([(x*.35,y,.33),(x*.8,y,.51),(x,y,z)],[.018,.014,.009],"527b3b","plain")
        for a in (-1,1):
            foliage((x+a*.075,y,.49),(a*.25,-.2,1),.18,.085)
        sphere_cluster((x,y,z),.105,pal,27)
def bonsai():
    pot(.25,.20,"e9dbc0","729b9c")
    trunk=[(.03,0,.18),(.10,0,.29),(.085,.015,.40),(-.055,0,.49),(-.105,-.015,.59),(-.045,0,.70),(.045,.01,.83),(.02,0,.91)]
    tube(trunk,[.075,.064,.052,.048,.039,.029,.019,.010],"745039","wood",16)
    for j in range(5):
        a=j*2*pi/5
        tube([(.03,0,.25),(.07*cos(a),.07*sin(a),.21),(.16*cos(a),.16*sin(a),.19)],[.032,.024,.006],"856044","wood",9)
    for branch in [[trunk[2],(-.13,-.02,.44),(-.23,-.03,.48),(-.31,-.035,.55)],[trunk[4],(.08,.03,.57),(.22,.05,.61),(.31,.05,.70)],[trunk[5],(-.17,.025,.69),(-.27,.025,.77)],[trunk[6],(.14,-.04,.85),(.19,-.04,.91)],[trunk[-2],(-.06,.02,.89),(-.11,.02,.98)]]:
        tube(branch,[.034*(1-i/len(branch)) for i in range(len(branch))],"79553b","wood",11)
        c=Vector(branch[-1])
        for j in range(11):
            a=j*2.39996;rr=R.uniform(.018,.094);p=c+Vector((cos(a)*rr,sin(a)*rr,R.uniform(-.025,.045)))
            tube([c,p],[.006,.003],"856044","wood",6) if (p-c).length>.005 else None
            foliage(p+Vector((.018,0,-.014)),(.2,.1,1),.06,.026)
            flower(p,(R.uniform(-.5,.5),R.uniform(-.65,.65),1),R.uniform(.026,.038),["efa4b8","f8c2cb","df829b"])
    for i in range(20):
        a=R.random()*2*pi;rr=R.uniform(.07,.19);foliage((rr*cos(a),rr*sin(a),.19),(0,0,1),.045,.028)
def hedge():
    # Continuous hedge, no repeated exposed spheres. Jittered layered leaf surfaces.
    for sign in (-1,1):
        for row in range(8):
            z=.065+row*.073
            for col in range(20):
                x=-.60+col*.063+R.uniform(-.017,.017)
                y=sign*(.19-.025*((z-.30)/.30)**2)+R.uniform(-.012,.012)
                foliage((x,y,z),(R.uniform(-.3,.3),sign,R.uniform(.05,.6)),R.uniform(.095,.14),R.uniform(.064,.087))
    for row in range(6):
        for col in range(20):
            x=-.60+col*.063+R.uniform(-.018,.018);y=-.19+row*.076
            foliage((x,y,.58+R.uniform(-.025,.025)),(R.uniform(-.2,.2),R.uniform(-.3,.3),1),.125,.086)
    for sign in (-1,1):
        for row in range(8):
            for col in range(5):
                foliage((sign*(.60+R.uniform(-.018,.015)),-.17+col*.085,.06+row*.073),(sign,R.uniform(-.3,.3),.3),.12,.08)
    # Inner leaf volume closes gaps without a visible spherical silhouette.
    for z in (.16,.35,.49):
        for x in range(11):
            for side in (-1,1): foliage((-.55+x*.11,side*.12,z),(0,side,.2),.21,.15)
def lamp():
    dark="343a35"; edge="54594c"
    lathe([(0,.205),(.025,.222),(.055,.222),(.075,.18),(.12,.17),(.14,.14),(.31,.09),(.34,.11),(.37,.11),(.39,.07),(.44,.065),(1.38,.042),(1.43,.065),(1.48,.068),(1.50,.10)],dark,"metal",32)
    for z,r in [(.08,.18),(.31,.095),(.39,.075),(1.37,.049),(1.45,.072)]:
        lathe([(z,r),(z+.017,r+.007),(z+.033,r)],edge,"metal",32)
    def square(z,r):return [Vector((x*r,y*r,z)) for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    a=square(1.50,.105); b=square(1.88,.18)
    for i in range(4):
        j=(i+1)%4
        face([a[i],a[j],b[j],b[i]],"f5dfad","ceramic")
        face([a[j],a[i],b[i],b[j]],"f5dfad","ceramic")
        tube([a[i],b[i]],[.019,.018],dark,"metal",8)
        tube([a[i],a[j]],[.020,.020],dark,"metal",8)
        tube([b[i],b[j]],[.023,.023],dark,"metal",8)
    rings=[square(z,r) for z,r in [(1.89,.205),(1.92,.205),(1.95,.175),(2.00,.135),(2.035,.075),(2.055,.045)]]
    for a,b in zip(rings,rings[1:]):
        for i in range(4):
            j=(i+1)%4;face([a[i],a[j],b[j],b[i]],dark,"metal")
    lathe([(2.04,.047),(2.08,.055),(2.105,.035),(2.14,.023),(2.19,.004)],dark,"metal",20)
builders={"decor_pot":flowerpot,"decor_lamp":lamp,"cherry_bonsai":bonsai,"hedge":hedge}
bpy.ops.wm.read_factory_settings(use_empty=True)
builders[KEY]()
import bmesh
mesh=bpy.data.meshes.new(KEY);mesh.from_pydata(V,[],F);mesh.update()
for name in colors:
    m=bpy.data.materials.new(name);m.diffuse_color=tuple(int(name[i:i+2],16)/255 for i in (1,3,5))+(1,);mesh.materials.append(m)
for p,mi in zip(mesh.polygons,M):p.material_index=mi
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001);bm.to_mesh(mesh);bm.free();mesh.update()
uv=mesh.uv_layers.new(name="UVMap")
for p in mesh.polygons:
    kind=colors[p.material_index].split("_",1)[1]
    p.use_smooth=kind in ("wood","ceramic","metal") and len(p.vertices)==4
    n=p.normal
    for li in p.loop_indices:
        x,y,z=mesh.vertices[mesh.loops[li].vertex_index].co
        uv.data[li].uv=(x*2,y*2) if abs(n.z)>.75 else ((x if abs(n.y)>abs(n.x) else y)*2,z*2)
base=KEY.startswith("decor_")
name=KEY if base else "cottage_"+KEY
o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.select_set(True);bpy.context.view_layer.objects.active=o
mesh.calc_loop_triangles();count=len(mesh.loop_triangles)
assert 0<count<=18000,(KEY,count)
bottom=min(v.co.z for v in mesh.vertices)
for v in mesh.vertices:v.co.z-=bottom
mesh.update()
assert abs(min(v.co.z for v in mesh.vertices))<.001,KEY
OUT=ROOT/("Assets/Resources/VillageArt" if base else "Assets/Resources/CottageArt")
OUT.mkdir(parents=True,exist_ok=True)
dst=OUT/(name+".fbx");tmp=OUT/(name+".tmp.fbx")
try:
    bpy.ops.export_scene.fbx(filepath=str(tmp),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False)
    assert tmp.read_bytes().startswith(b"Kaydara FBX Binary")
    tmp.replace(dst)
finally:
    if tmp.exists():tmp.unlink()
if not base:
    audit=OUT/"Audit";audit.mkdir(exist_ok=True)
    (audit/(KEY+".json")).write_text(json.dumps({"triangles":count,"materials":len(colors),"model_sha256":hashlib.sha256(dst.read_bytes()).hexdigest()},indent=2)+"\n")
print(name,count,"triangles",len(colors),"materials",flush=True)
