"""Evergrove cave interior kit. Run: blender -b -t 2 --python-exit-code 1 --python tools/blender_cave_interiors.py."""
import bpy, bmesh, json, math, random
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/CaveInteriorArt"
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
models = []

def make(name, kind, seed, sides, rings, budget):
    rng = random.Random(seed)
    vertices, faces = [], []
    angles = [2*math.pi*j/sides+rng.uniform(-.12,.12) for j in range(sides)]
    profile = [rng.uniform(.82,1.16) for j in range(sides)]
    phase = rng.uniform(-.4,.4)
    for k,(z, radius, dx, dy) in enumerate(rings):
        for j,a in enumerate(angles):
            a += .13*math.sin(k*.9+phase)
            r=radius*profile[j]*rng.uniform(.89,1.11)
            vertices.append((dx+r*math.cos(a),dy+r*math.sin(a),z+rng.uniform(-.045,.045) if k else z))
    for k in range(len(rings)-1):
        for j in range(sides):
            a=k*sides+j;b=k*sides+(j+1)%sides;c=b+sides;d=a+sides
            # Break up large rock planes while retaining a clear silhouette.
            if (k+j+seed)%4==0: faces.extend([(a,b,d),(b,c,d)])
            else: faces.append((a,b,c,d))
    # Closed end caps; the base is omitted (always buried in other rock or floor).
    z,r,dx,dy=rings[-1]; tip=len(vertices)
    vertices.append((dx,dy,z+.035))
    for j in range(sides): faces.append(((len(rings)-1)*sides+j,(len(rings)-1)*sides+(j+1)%sides,tip))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    mesh.calc_loop_triangles()
    # Blender Z-up -> Unity Y-up (reflection, so reverse each triangle).
    verts=[]
    for v in mesh.vertices:
        x,y,z=v.co;verts.extend(round(float(t),5) for t in (x,z,y))
    triangles=[]
    for t in mesh.loop_triangles:
        a,b,c=t.vertices;triangles.extend((a,c,b))
    assert len(triangles)//3 <= budget,(name,len(triangles)//3)
    assert all(math.isfinite(x) for x in verts)
    models.append(dict(name=name,kind=kind,vertices=verts,triangles=triangles))
    print(name,len(triangles)//3,"triangles",flush=True)

for i in range(5):
    make("boulder_%d"%i,"rock",401+i*31,7+i%2,[(0,.67,0,0),(.20,1,0,0),(.59,.86,.12*(-1)**i,.03),(.86,.38,.19*(-1)**i,.10),(.96,.16,.17,.08)],80)
for i in range(3):
    make("column_%d"%i,"column",881+i*67,8,[(0,.96,0,0),(.12,1,0,0),(.32,.68,.13,0),(.54,.79,.05,-.1),(.72,.57,-.15,.02),(.93,.83,-.12,.06),(1,.68,-.05,.02)],120)
for i in range(3):
    make("stalactite_%d"%i,"hanging",704+i*79,6,[(0,.91,0,0),(.18,.74,.04,0),(.47,.48,.10,.03),(.76,.21,.14,-.06),(.96,.055,.11,-.05)],65)
# Preserve an editable source scene alongside the runtime data as a workflow artifact.
for i,obj in enumerate(bpy.context.scene.objects):
    obj.location.x=(i%5)*3;obj.location.y=(i//5)*3
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/"cave_interior_kit.blend"))
(OUT/"cave_interior_kit.json").write_text(json.dumps(dict(models=models),separators=(",",":")),encoding="utf-8")
assert len(models)==11
print("TOTAL",sum(len(m["triangles"])//3 for m in models),"triangles in library",flush=True)
