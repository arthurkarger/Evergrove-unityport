"""Create opaque, low-poly white plume tufts in Blender; export game-ready batched geometry."""
import bpy, math, random, json
from pathlib import Path
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/WhiteFieldsArt"
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
models=[]
for variant in range(4):
    rng=random.Random(1477+variant*53)
    vertices=[];faces=[];weights=[];colors=[]
    def tri(points,ws,cs):
        k=len(vertices);vertices.extend(points);weights.extend(ws);colors.extend(cs);faces.append((k,k+1,k+2))
    for i in range(3):
        a=i*2*math.pi/3+rng.uniform(-.24,.24)
        sx,sy=math.cos(a),math.sin(a);lx,ly=-sy,sx
        x,y=lx*(i-1)*.12,ly*(i-1)*.12
        h=rng.uniform(.72,.95);lean=rng.uniform(.16,.28)
        def pt(side,along,z):return (x+sx*side+lx*along,y+sy*side+ly*along,z)
        tri([pt(-.045,0,0),pt(.045,0,0),pt(0,lean,h)], [0,0,.82],[0,0,1])
        tri([pt(-.06,.04,.24),pt(.06,.04,.24),pt(0,.55,.53)], [.24,.24,.53],[0,1,1])
        b=pt(0,lean,h-.11);tip=pt(0,lean+.16,h+.25)
        for cross in range(2):
            w=rng.uniform(.17,.25)
            left=pt(-w,lean+.04,h+.045) if cross==0 else pt(0,lean+.04-w,h+.045)
            right=pt(w,lean+.04,h+.045) if cross==0 else pt(0,lean+.04+w,h+.045)
            tri([b,left,tip],[.72,.9,1],[3,2,2])
            tri([b,tip,right],[.72,1,.9],[3,2,3])
    name=f"white_plume_{variant}"
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);obj.location.x=variant*2
    palette=[(.40,.56,.31,1),(.60,.71,.44,1),(.96,.95,.87,1),(.82,.85,.75,1)]
    attr=mesh.color_attributes.new(name="Plume colors",type="FLOAT_COLOR",domain="POINT")
    for i,index in enumerate(colors):attr.data[i].color=palette[index]
    mesh.calc_loop_triangles()
    verts=[round(float(q),5) for v in mesh.vertices for q in (v.co.x,v.co.z,v.co.y)]
    tris=[j for t in mesh.loop_triangles for j in (t.vertices[0],t.vertices[2],t.vertices[1])]
    assert len(tris)//3==18
    models.append(dict(vertices=verts,triangles=tris,weights=weights,colors=colors))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/"white_fields.blend"))
(OUT/"tufts.json").write_text(json.dumps(dict(models=models),separators=(",",":")),encoding="utf-8")
print("4 white plume models, 18 triangles each")
