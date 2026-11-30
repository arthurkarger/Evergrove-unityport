"""Evergrove biome art, Blender 3.6+; deterministic low-poly meshes with authored silhouettes."""
import bpy, math, random
from mathutils import Vector
from pathlib import Path
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/BiomeArt"
OUT.mkdir(parents=True,exist_ok=True)
M={}
def mat(c):
    if c not in M:
        m=bpy.data.materials.new("C"+c)
        m.diffuse_color=tuple(int(c[i:i+2],16)/255 for i in (0,2,4))+(1,)
        M[c]=m
    return M[c]
def finish(o,c,smooth=True):
    o.data.materials.append(mat(c))
    for p in o.data.polygons:p.use_smooth=smooth
    return o
def clear():
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
def stem(a,b,r1,r2,c,n=8):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r1,radius2=r2,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_mode="QUATERNION";o.rotation_quaternion=d.to_track_quat("Z","Y")
    return finish(o,c)
def ell(p,s,c,rot=(0,0,0),sub=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,location=p)
    o=bpy.context.object;o.scale=s;o.rotation_euler=rot
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,c)
def taper(points,radii,c,n=9):
    verts=[];faces=[]
    for p,r in zip(points,radii):
        for j in range(n):
            a=j*math.tau/n
            verts.append((p[0]+r*math.cos(a),p[1]+r*math.sin(a),p[2]))
    for k in range(len(points)-1):
        for j in range(n):
            a=k*n+j;b=k*n+(j+1)%n
            faces.append((a,b,b+n,a+n))
    faces.extend([tuple(reversed(range(n))),tuple((len(points)-1)*n+j for j in range(n))])
    mesh=bpy.data.meshes.new("Tapered trunk");mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new("Trunk",mesh);bpy.context.collection.objects.link(o);return finish(o,c)
def blade(origin,a,length,width,rise,droop,c,split=False):
    # Curved, ridged leaf with a real two-sided silhouette; split edges for monstera.
    origin=Vector(origin);forward=Vector((math.cos(a),math.sin(a),0));side=Vector((-math.sin(a),math.cos(a),0))
    verts=[];faces=[];n=7
    for k in range(n+1):
        t=k/n;center=origin+forward*(length*t)+Vector((0,0,rise*math.sin(t*math.pi*.8)-droop*t*t))
        w=max(.003,width*math.sin(math.pi*t)**.72)
        if split and k in (2,4,6):w*=.30
        verts.extend([tuple(center-side*w),tuple(center+Vector((0,0,.035*math.sin(math.pi*t)))),tuple(center+side*w)])
    for k in range(n):
        j=k*3
        faces.extend([(j,j+3,j+4,j+1),(j+1,j+4,j+5,j+2)])
    mesh=bpy.data.meshes.new("Leaf");mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new("Curved blade",mesh);bpy.context.collection.objects.link(o);finish(o,c)
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    mod=o.modifiers.new("Leaf thickness","SOLIDIFY");mod.thickness=.009
    bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
def export(name,limit=9000):
    obs=[o for o in bpy.context.scene.objects if o.type=="MESH"];assert obs,name
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join()
    o=bpy.context.object;bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR");bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    o.name=name;o.data.calc_loop_triangles();n=len(o.data.loop_triangles)
    assert 0<n<=limit,(name,n)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False)
    print("BIOME",name,n);clear()
def canopy(p,s,palette,r,count=8):
    ell(p,s,palette[0])
    for j in range(count):
        a=j*math.tau/count+r.uniform(-.35,.35)
        x=p[0]+math.cos(a)*s[0]*.65;y=p[1]+math.sin(a)*s[1]*.65
        z=p[2]+r.uniform(-.35,.40)*s[2]
        scale=r.uniform(.47,.72)
        ell((x,y,z),(s[0]*scale,s[1]*scale,s[2]*scale),palette[j%len(palette)],(0,r.uniform(-.25,.25),a))
def tree(name,kind,seed):
    r=random.Random(seed)
    if kind=="palm":
        pts=[(0,0,0),(.02,0,1),(.18,0,2.1),(.48,0,3.25)]
        taper(pts,[.17,.12,.095,.06],"917454",10)
        for j in range(11):blade(pts[-1],j*math.tau/11,1.35+(j%3)*.16,.23,.40,.68,["3f7746","6c9b50","8eb260"][j%3],True)
        for j in range(3):ell((.48+.13*math.cos(j*2.1),.13*math.sin(j*2.1),3.12),(.10,.10,.13),"8c693e")
    elif kind=="pine":
        taper([(0,0,0),(0,0,1.7),(.02,0,3.9)],[.18,.12,.025],"846047")
        for i in range(4):
            z=1.05+i*.66;s=1.0-i*.18
            canopy((0,0,z),(s,s,.55),["365b42","4e7850","73965e"],r,5)
    else:
        h={"coastal":2.8,"oak":3.8,"birch":4.3,"meadow":2.7,"willow":3.9,"river":3.6,"kapok":5.9,"banyan":5.0,"tropical":5.2}[kind]
        tropical=kind in ("kapok","banyan","tropical")
        bark="c1b7a0" if kind=="birch" else "6c5940" if tropical else "836348"
        rad=.39 if kind=="kapok" else .31 if kind=="banyan" else .18
        shift=.28 if kind in ("coastal","willow") else .10
        taper([(0,0,0),(shift*.4,0,h*.32),(shift,0,h*.68),(shift*.8,.04,h*.93)],[rad,rad*.71,rad*.48,rad*.18],bark,12)
        if tropical:
            # Buttress roots: radial triangular tapered fins and spreading surface roots.
            for j in range(6):
                a=j*math.tau/6+r.uniform(-.2,.2);x,y=math.cos(a),math.sin(a)
                verts=[(x*.10,y*.10,1.15),(x*.76,y*.76,.02),(x*.18-y*.14,y*.18+x*.14,.02),(x*.18+y*.14,y*.18-x*.14,.02)]
                me=bpy.data.meshes.new("Buttress");me.from_pydata(verts,[],[(0,1,2),(0,3,1),(0,2,3),(1,3,2)]);me.update()
                ob=bpy.data.objects.new("Root fin",me);bpy.context.collection.objects.link(ob);finish(ob,bark,False)
                stem((x*.3,y*.3,.10),(x*1.05,y*1.05,.035),.085,.025,bark)
        pal={"coastal":["648b55","89a866","b1bc73"],"oak":["4e7b40","719a4b","96ad5d"],"birch":["718f44","a6b85c","d1c47a"],"meadow":["7d9d51","b1bd69","c0ce80"],"willow":["4c7966","709b75","93b38b"],"river":["427d68","649d80","84b49a"],"kapok":["285c35","417f42","67964b"],"banyan":["285b38","3f794b","6c9c54"],"tropical":["326b43","55964d","86ac55"]}[kind]
        for j in range(5 if tropical else 4):
            a=j*math.tau/(5 if tropical else 4)+r.uniform(-.25,.25)
            spread=(1.45 if tropical else .78)*r.uniform(.8,1.2)
            z=h*(.68+.055*(j%3));end=(math.cos(a)*spread,math.sin(a)*spread,z)
            stem((shift,0,h*.48),end,rad*.48,rad*.12,bark)
            s=1.05 if tropical else .72
            if kind=="willow":s=1.03
            canopy((end[0],end[1],z+.25),(s,s,.48 if tropical else .64),pal,r,5)
            if kind in ("willow","banyan"):
                for k in range(3):
                    xx=end[0]+r.uniform(-.55,.55);yy=end[1]+r.uniform(-.55,.55);length=r.uniform(.65,1.5)
                    stem((xx,yy,z),(xx+.08,yy,z-length),.029,.009,"638b58" if kind=="willow" else "806c46",6)
                    if kind=="willow":
                        for n in range(3):blade((xx,yy,z-length*(n+1)/3),a+n,.25,.065,.01,.17,pal[n])
            if kind=="kapok":
                for k in range(3):
                    xx=end[0]+r.uniform(-.5,.5);yy=end[1]+r.uniform(-.5,.5)
                    stem((xx,yy,z),(xx+.15,yy-.1,z-1.25),.024,.014,"537343",6)
        canopy((shift,0,h*.91),(1.22 if tropical else .88,1.12 if tropical else .78,.65),pal,r,7)
        if kind=="birch":
            for i in range(6):
                z=.36+i*.41;stem((-.14,-.11,z),(.10,-.13,z+.04),.026,.013,"514d44",6)
    export(name)
def plant(name,kind,seed):
    r=random.Random(seed)
    if kind in ("rock","moss"):
        palette=["8d9490","aaa79a","727c75"] if kind=="rock" else ["5a6d54","708b53","456b44"]
        for j in range(4):
            a=j*2.4;s=r.uniform(.23,.43)
            ell((math.cos(a)*.24,math.sin(a)*.24,s*.55),(s,s*.85,s*.7),palette[j%3],(a*.25,a*.16,a))
            if kind=="moss":ell((math.cos(a)*.24,math.sin(a)*.24,s*1.10),(s*.78,s*.66,s*.20),"75994c")
    elif kind in ("fern","junglefern","monstera"):
        big=1.30 if kind!="fern" else .72
        for j in range(7):
            a=j*math.tau/7+r.uniform(-.12,.12)
            if kind=="monstera":
                end=(.26*math.cos(a),.26*math.sin(a),.38+(.12*(j%3)))
                stem((0,0,0),end,.021,.009,"477d3e")
                blade(end,a,.60,.24,.22,.12,["387844","589b49","79aa53"][j%3],True)
            else:
                for k in range(6):
                    t=(k+1)/7;z=.15+big*.38*math.sin(t*math.pi*.8)
                    o=(math.cos(a)*big*t,math.sin(a)*big*t,z)
                    for side in (-1,1):blade(o,a+side*1.02,big*.30*(1-t*.65),big*.065,.04,.10,["427f47","669d4d","84ae58"][k%3])
                stem((0,0,.02),(math.cos(a)*big*.92,math.sin(a)*big*.92,.18),.012,.006,"4a7d3e",6)
    elif kind in ("flowers","heliconia"):
        for j in range(6 if kind=="flowers" else 3):
            a=j*2.4;x=.18*math.cos(a);y=.18*math.sin(a);h=r.uniform(.24,.46) if kind=="flowers" else r.uniform(.65,.95)
            stem((x,y,0),(x,y,h),.013,.008,"568645")
            if kind=="flowers":
                for k in range(5):
                    b=k*math.tau/5;ell((x+.06*math.cos(b),y+.06*math.sin(b),h),(.048,.030,.021),["e4bc72","cda9d2","f2e4bd"][j%3],(0,0,b),1)
                ell((x,y,h+.013),(.029,.029,.019),"d39c41",sub=1)
            else:
                for k in range(4):blade((x,y,h*.6+k*.085),a+(k%2)*math.pi,.18,.075,.03,.01,["e17b35","c94b37"][k%2])
                for k in range(3):blade((x,y,.15+k*.16),a+k*2.4,.51,.13,.27,.06,"569247")
    else:
        for j in range(10):
            a=j*2.4;h=r.uniform(.32,.72)
            blade((.08*math.cos(a),.08*math.sin(a),.02),a,.20,.034,h,.06,["7b9958","a4b76a","567e49"][j%3])
            if kind=="reeds":
                x=.16*math.cos(a);y=.16*math.sin(a)
                stem((x,y,0),(x,y,h+.1),.011,.006,"7a9b5b",6)
                if j%2==0:ell((x,y,h+.1),(.024,.024,.071),"79583c",sub=1)
    export(name)
clear()
for i,(name,kind) in enumerate([("palm","palm"),("coastal_tree","coastal"),("oak","oak"),("birch","birch"),("pine","pine"),("meadow_tree","meadow"),("willow","willow"),("river_tree","river"),("kapok","kapok"),("banyan","banyan"),("tropical_tree","tropical")]):
    tree("isle_"+name,kind,314+i)
for i,(name,kind) in enumerate([("dune_grass","grass"),("coastal_rock","rock"),("wood_fern","fern"),("wood_rock","moss"),("wood_flowers","flowers"),("meadow_flowers","flowers"),("meadow_grass","grass"),("river_reeds","reeds"),("river_rock","rock"),("jungle_fern","junglefern"),("monstera","monstera"),("heliconia","heliconia"),("moss_rock","moss")]):
    plant("isle_"+name,kind,891+i)
assert len(list(OUT.glob("isle_*.fbx")))==24
