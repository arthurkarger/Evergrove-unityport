"""Low-poly Evergrove natural rock caves. Run with Blender in background."""
import bpy, bmesh, math, random
from pathlib import Path
from mathutils import Vector
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/CaveArt"
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
PALETTES=[("8c9183","657746","292d2b"),("b29a78","9a914b","38322c"),("788b82","496e54","252f2e")]

def make_mat(h):
    m=bpy.data.materials.get("C"+h) or bpy.data.materials.new("C"+h)
    m.diffuse_color=tuple(int(h[i:i+2],16)/255 for i in (0,2,4))+(1,)
    return m

def cave(variant,lod):
    rng=random.Random(2187+variant*73)
    mats=[make_mat(h) for h in PALETTES[variant]]
    n=12 if lod==0 else 8
    verts=[]; faces=[]; mids=[]
    # Connected arch: actual recessed mouth, thick stone lip, sloping closed back.
    # Blender -Y is the front. Ground sits at Z=0.
    rings=[(1.06,1.91,-1.68),(2.15,2.92,-1.64),(2.38,3.22,-.38),(1.95,2.55,1.16),(1.20,1.58,1.65),(.70,1.14,.82),(.91,1.65,-.46)]
    phase=variant*.9
    for ri,(w,h,y) in enumerate(rings):
        for j in range(n+1):
            a=math.pi*j/n
            f=1+.055*math.sin(3*a+phase)+.035*math.cos(7*a+ri*.7+phase)
            # Low-frequency irregularity keeps the silhouette in both LODs.
            verts.append((w*math.cos(a)*f,y+.10*math.sin(4*a+phase),max(-.12,h*math.sin(a)*f-.12)))
    for ri in range(len(rings)):
        nxt=(ri+1)%len(rings)
        for j in range(n):
            a=ri*(n+1)+j;b=nxt*(n+1)+j
            faces.append((a,a+1,b+1,b))
            mids.append(2 if ri>=4 else (1 if ri in (1,2) and j in range(n//4,3*n//4) and (j+variant+ri)%3==0 else 0))
    # Close the back visually with a recessed dark rock wall, not a flat front decal.
    offset=5*(n+1); center=len(verts);verts.append((0,.82,.15))
    for j in range(n):
        faces.append((center,offset+j,offset+j+1));mids.append(2)
    mesh=bpy.data.meshes.new("Cave arch")
    mesh.from_pydata(verts,[],faces);mesh.update()
    for m in mats:mesh.materials.append(m)
    for p,mi in zip(mesh.polygons,mids):p.material_index=mi;p.use_smooth=True
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    obj=bpy.data.objects.new("Rock shell",mesh);bpy.context.collection.objects.link(obj)
    # Small asymmetric stones on the outside; leave the entrance clear.
    stones=[(-1.68,-1.23,.52,.72,.48,.63),(1.62,-1.10,.44,.64,.49,.53),
            (-2.04,.20,.48,.64,.75,.52),(1.99,.45,.40,.60,.58,.48)]
    if lod==0:stones += [(-1.31,-1.81,.14,.28,.21,.19),(1.43,-1.71,.12,.23,.19,.17),(-1.08,-1.89,.07,.16,.13,.11)]
    for k,(x,y,z,sx,sy,sz) in enumerate(stones):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2 if lod==0 else 1,radius=1,location=(x,y,z-.15))
        rock=bpy.context.object
        for v in rock.data.vertices:
            f=1+rng.uniform(-.10,.10)
            v.co.x*=sx*f;v.co.y*=sy*f;v.co.z*=sz*f
        for m in mats:rock.data.materials.append(m)
        for p in rock.data.polygons:
            p.use_smooth=True;p.material_index=1 if p.center.z>sz*.24 and (k+variant)%3!=1 else 0
    bpy.ops.object.select_all(action="DESELECT")
    for o in list(bpy.context.scene.objects):
        if o.type=="MESH":o.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.join()
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    # Rebuild material slots: join may preserve duplicate indices.
    mesh=obj.data
    indices=[mats.index(mesh.materials[p.material_index]) for p in mesh.polygons]
    mesh.materials.clear()
    for m in mats:mesh.materials.append(m)
    for p,mi in zip(mesh.polygons,indices):p.material_index=mi
    mesh.calc_loop_triangles()
    tris=len(mesh.loop_triangles);assert tris<= (850 if lod==0 else 250),(variant,lod,tris)
    name=f"cave_{variant}_lod{lod}";obj.name=name
    marker=bpy.data.objects.new("CaveMouthMarker",None)
    bpy.context.collection.objects.link(marker);marker.location=(0,-2.0,0)
    marker.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
    print("CAVE",name,tris,"triangles",flush=True)
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)

for v in range(3):
    for l in range(2):cave(v,l)
assert all((OUT/f"cave_{v}_lod{l}.fbx").stat().st_size>0 for v in range(3) for l in range(2))
