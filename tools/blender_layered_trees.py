"""Evergrove: sculpted, overlapping leaf geometry, no foliage spheres.
Blender background export. All trees share three/four leaf materials and bark UVs.
"""
import bpy, math, random
from mathutils import Vector
from pathlib import Path
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/TreeArt"
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
TAU=math.tau
class Builder:
    def __init__(self): self.groups={}
    def add(self,mat,verts,faces,uv):
        v,f,u=self.groups.setdefault(mat,([],[],[])); base=len(v)
        v.extend(verts);f.extend(tuple(base+i for i in face) for face in faces);u.extend(uv)
    def tube(self,points,radii,color,seed=0,n=16):
        # Connected tapered cross sections; irregular flared roots and textured bark.
        pts=[Vector(p) for p in points];v=[];uv=[];f=[]
        for k,p in enumerate(pts):
            axis=(pts[min(k+1,len(pts)-1)]-pts[max(0,k-1)]).normalized()
            side=axis.cross(Vector((0,1,0)))
            if side.length<.01:side=axis.cross(Vector((1,0,0)))
            side.normalize();up=axis.cross(side).normalized()
            for j in range(n+1):
                a=j*TAU/n;rr=radii[k]*(1+.075*math.sin(5*a+seed)+.035*math.cos(9*a+seed))
                v.append(tuple(p+(side*math.cos(a)+up*math.sin(a))*rr))
                uv.append((j/n,k/max(1,len(pts)-1)))
        for k in range(len(pts)-1):
            for j in range(n):
                i=k*(n+1)+j;f.append((i,i+1,i+n+2,i+n+1))
        f.extend([tuple(reversed(range(n))),tuple((len(pts)-1)*(n+1)+j for j in range(n))])
        self.add("FWood_"+color,v,f,uv)
    def leaf(self,origin,direction,width,length,color,bend=.18,lobes=2):
        # A convex curved blade with a pointed tip, scalloped shoulders and raised midrib.
        o=Vector(origin);d=Vector(direction).normalized()
        side=d.cross(Vector((0,0,1)))
        if side.length<.01:side=d.cross(Vector((0,1,0)))
        side.normalize();normal=side.cross(d).normalized()
        if normal.z<0:normal=-normal
        v=[];uv=[];f=[];rows=9;cols=5
        for k in range(rows):
            t=k/(rows-1);shape=math.sin(math.pi*t)**.72
            scallop=1+.10*math.sin(t*TAU*lobes) if lobes else 1
            w=max(.003,width*shape*scallop)
            center=o+d*length*t+normal*(length*bend*math.sin(math.pi*t)-length*.075*t*t)
            for j in range(cols):
                u=j/(cols-1);s=2*u-1
                p=center+side*w*s+normal*(width*.25*(1-s*s)*shape)
                v.append(tuple(p));uv.append((u,t))
        for k in range(rows-1):
            for j in range(cols-1):
                i=k*cols+j;f.append((i,i+cols,i+cols+1,i+1))
        # Ensure top normals point toward the convex face.
        a,b,c=(Vector(v[i]) for i in f[0][:3])
        if (b-a).cross(c-a).dot(normal)<0:f=[tuple(reversed(face)) for face in f]
        self.add("FLeaf_"+color,v,f,uv)
    def fruit(self,center,r,color):
        # Sculpted fruit only; foliage never uses spheres.
        v=[];uv=[];f=[];c=Vector(center)
        for k in range(9):
            t=k*math.pi/8
            for j in range(17):
                a=j*TAU/16;s=r*math.sin(t)*(1+.035*math.cos(5*a))
                v.append(tuple(c+Vector((s*math.cos(a),s*math.sin(a),r*.92*math.cos(t)))))
                uv.append((j/16,k/8))
        for k in range(8):
            for j in range(16):
                i=k*17+j;f.append((i,i+1,i+18,i+17))
        self.add("FFruit_"+color,v,f,uv)
    def export(self,name):
        bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
        count=0
        for key,(v,f,u) in self.groups.items():
            mesh=bpy.data.meshes.new(key);mesh.from_pydata(v,[],f);mesh.update()
            uv=mesh.uv_layers.new(name="UVMap")
            for p in mesh.polygons:
                p.use_smooth=True
                for li in p.loop_indices:uv.data[li].uv=u[mesh.loops[li].vertex_index]
            mat=bpy.data.materials.get(key)
            if not mat:
                mat=bpy.data.materials.new(key);mat.diffuse_color=tuple(int(key.split("_")[1][i:i+2],16)/255 for i in (0,2,4))+(1,)
            mesh.materials.append(mat)
            obj=bpy.data.objects.new(key,mesh);bpy.context.collection.objects.link(obj)
            obj.select_set(True);mesh.calc_loop_triangles();count+=len(mesh.loop_triangles)
        assert count>1000,(name,count)
        # One FBX with separately grouped material meshes and grounded origin.
        bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
        bpy.ops.object.join();o=bpy.context.object;o.name=name
        bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
        bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
        print(name,count,"triangles",flush=True)

def roots(b,h,r,bark,rng,tropical=False):
    for i in range(6 if tropical else 5):
        a=i*TAU/(6 if tropical else 5)+rng.uniform(-.2,.2);x,y=math.cos(a),math.sin(a)
        spread=r*(2.8 if tropical else 1.95)
        b.tube([(x*r*.35,y*r*.35,h*.115),(x*r*.8,y*r*.8,h*.055),(x*spread,y*spread,.035)],[r*.58,r*.43,r*.055],bark,i,12)

def crown(b,center,rx,ry,rz,pal,rng,lobes=2,droop=1):
    # Shingled leaves distributed along a rounded envelope, never spherical mesh clumps.
    c=Vector(center); rings=8
    for row in range(rings):
        theta=.16+(math.pi*.91-.16)*row/(rings-1)
        count=max(5,round(17*math.sin(theta)))
        for i in range(count):
            a=(i+.5*(row%2))*TAU/count+rng.uniform(-.085,.085)
            radial=Vector((math.cos(a),math.sin(a),0))
            normal=Vector((math.sin(theta)*math.cos(a)/rx,math.sin(theta)*math.sin(a)/ry,math.cos(theta)/rz)).normalized()
            pos=c+Vector((rx*math.sin(theta)*math.cos(a),ry*math.sin(theta)*math.sin(a),rz*math.cos(theta)))
            tangent=Vector((rx*math.cos(theta)*math.cos(a),ry*math.cos(theta)*math.sin(a),-rz*math.sin(theta))).normalized()
            direction=(tangent+normal*.20+radial*.09).normalized()
            # Blades overlap the next ring and cover their attachment points.
            length=max(rx,rz)*(.48+rng.uniform(-.035,.06))*droop
            width=max(rx,ry)*(.205+rng.uniform(-.02,.015))
            shade=0 if row>=6 else 2 if row<=2 else 1
            if rng.random()<.23:shade=max(0,min(2,shade+rng.choice((-1,1))))
            b.leaf(pos-normal*.085-direction*length*.23,direction,width,length,pal[shade],.19,lobes)

def broad(name,kind,h,seed):
    rng=random.Random(seed);b=Builder()
    tropical=kind in ("kapok","banyan","tropical")
    bark="b9a992" if kind=="birch" else "8c6346" if tropical else "a7794a"
    palette={
     "oak":("355d39","538347","78a957"),"birch":("52783c","7b9c4d","a8bf65"),
     "meadow":("53783b","84a655","b5c96f"),"coastal":("4b7148","719c59","a1b779"),
     "river":("356652","4e8970","79ab86"),"willow":("3b6e52","64976b","91b575"),
     "kapok":("28593e","397c48","64a35c"),"banyan":("2d6044","487e4e","74a45c"),
     "tropical":("2d6240","4a8b50","76ac5d"),"fruit":("3b653b","5c9348","8fba60"),
     "tall":("385d3b","588747","7da65a")}[kind]
    r=h*(.075 if tropical else .073 if kind!="birch" else .047)
    lean=.13*h if kind=="coastal" else .045*h if kind=="willow" else .018*h
    b.tube([(0,0,0),(0,0,h*.09),(lean*.25,0,h*.34),(lean*.8,0,h*.58),(lean,0,h*.85)], [r*1.45,r,r*.8,r*.52,r*.12],bark,seed,24)
    roots(b,h,r,bark,rng,tropical)
    spread=h*(.245 if tropical else .205 if kind!="birch" else .15)
    if kind=="tall":spread*=.83
    if kind=="meadow":spread*=.95
    branches=5 if tropical else 3
    for i in range(branches):
        a=i*TAU/branches+.43+rng.uniform(-.13,.13)
        z=h*(.67+(i%2)*.045);p=(lean+spread*math.cos(a),spread*math.sin(a),z)
        b.tube([(lean*.3,0,h*.38),(p[0]*.55,p[1]*.55,h*.56),p],[r*.56,r*.34,r*.09],bark,i,14)
        rx=h*(.225 if tropical else .235 if kind!="birch" else .17)
        rz=h*(.12 if tropical else .185 if kind!="willow" else .21)
        crown(b,p,rx,rx*.92,rz,palette,rng,3 if tropical else 2,1.18 if kind=="willow" else 1)
        if kind=="willow":
            for j in range(9):
                ang=j*TAU/9;edge=Vector(p)+Vector((math.cos(ang)*rx*.80,math.sin(ang)*rx*.80,-rz*.38))
                for k in range(4):
                    b.leaf(edge+Vector((0,0,-h*.055*k)),(math.cos(ang)*.23,math.sin(ang)*.23,-1),h*.034,h*.115,palette[k%3],.09,0)
        if kind=="banyan":
            for j in range(2):
                x=p[0]+rng.uniform(-rx*.45,rx*.45);y=p[1]+rng.uniform(-rx*.45,rx*.45)
                b.tube([(x,y,z),(x+.06,y-.04,z*.48),(x+.04,y+.03,.04)],[r*.12,r*.08,r*.12],bark,j,8)
    crown(b,(lean,0,h*.86),h*(.23 if tropical else .215),h*.20,h*.15,palette,rng,3 if tropical else 2)
    if kind=="fruit":
        for i in range(8):
            a=i*TAU/8;z=h*(.60+.045*(i%3));rr=spread+h*.14
            b.fruit((math.cos(a)*rr,math.sin(a)*rr,z),h*.035,"d56c3b")
    if kind=="birch":
        for i in range(9):
            a=i*2.4;z=h*(.09+i*.045);rr=r*(1-z/h)
            b.tube([(math.cos(a-.28)*rr,math.sin(a-.28)*rr,z),(math.cos(a+.28)*rr,math.sin(a+.28)*rr,z+.025)],[r*.12,r*.10],"655c4f",i,8)
    b.export(name)

def pine(name,h,seed):
    rng=random.Random(seed);b=Builder();r=h*.058;bark="95613f";pal=("2c5744","3c7751","60945e")
    b.tube([(0,0,0),(0,0,h*.11),(0,0,h*.45),(0,0,h*.85),(0,0,h*.98)],[r*1.35,r,r*.64,r*.24,r*.035],bark,seed,24)
    roots(b,h,r,bark,rng)
    # Five conical tiers composed entirely of overlapping curved needle fans.
    for tier in range(5):
        base=h*(.27+tier*.125);rad=h*(.32-tier*.055);height=h*(.29-tier*.027)
        for row in range(5):
            u=row/4;z=base+height*u;rr=rad*(1-u*.84)
            count=max(8,round(26*(1-u*.65)))
            for i in range(count):
                a=(i+(row%2)*.5)*TAU/count+tier*.39
                d=Vector((math.cos(a),math.sin(a),-.68-.30*u)).normalized()
                origin=(math.cos(a)*rr*.55,math.sin(a)*rr*.55,z+height*.13)
                b.leaf(origin,d,rad*(.16+.025*rng.random()),rad*.64+height*.16,pal[0 if row==0 else 1 if row<3 else 2],.12,3)
    b.export(name)

def palm(name,h,seed):
    rng=random.Random(seed);b=Builder();r=h*.038;bark="a88b63";pal=("376b42","63954f","91b563")
    top=Vector((h*.13,0,h*.88))
    b.tube([(0,0,0),(0,0,h*.17),(h*.025,0,h*.43),(h*.075,0,h*.7),top],[r*1.3,r,r*.8,r*.7,r*.53],bark,seed,20)
    roots(b,h,r,bark,rng)
    for i in range(13):
        a=i*TAU/13;d=Vector((math.cos(a),math.sin(a),0));side=Vector((-math.sin(a),math.cos(a),0));length=h*(.43+rng.uniform(-.04,.04))
        def spine(t):return top+d*length*t+Vector((0,0,length*(.31*math.sin(math.pi*t)-.36*t*t)))
        pts=[spine(j/9) for j in range(10)]
        b.tube(pts,[max(.004,r*.19*(1-j/10)) for j in range(10)],"829a54",i,8)
        for j in range(1,12):
            t=j/12;w=length*.29*math.sin(math.pi*t)**.68
            for sign in (-1,1):
                direction=(d*.67+side*sign-Vector((0,0,.42))).normalized()
                b.leaf(spine(t),direction,w*.23,w,pal[(j+i)%3],.12,0)
        b.leaf(spine(.84),d+Vector((0,0,-.6)),length*.07,length*.23,pal[1],.08,0)
    for i in range(3):
        a=i*TAU/3;b.fruit(top+Vector((math.cos(a)*r*1.3,math.sin(a)*r*1.3,-r*.9)),r*.65,"8b6941")
    b.export(name)

for i,(name,kind,h) in enumerate([
 ("tree","oak",4.0),("tree_alt","tall",4.7),("fruit_tree","fruit",3.7),
 ("isle_oak","oak",4.1),("isle_birch","birch",4.6),("isle_meadow_tree","meadow",3.2),
 ("isle_coastal_tree","coastal",3.4),("isle_river_tree","river",3.9),("isle_willow","willow",4.5),
 ("isle_kapok","kapok",6.0),("isle_banyan","banyan",5.3),("isle_tropical_tree","tropical",5.5)]):
    broad(name,kind,h,310+i)
pine("pine",4.5,422);pine("isle_pine",4.7,423)
palm("isle_palm",3.8,529);palm("biome_palm",3.8,530)
