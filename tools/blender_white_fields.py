"""White Fields v2: curved opaque leaf ribbons and tapered seed plumes."""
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
    def ribbon(points,side,widths,ws,cs):
        a,b,c,d=points
        def offset(p,w):return (p[0]+side[0]*w,p[1]+side[1]*w,p[2])
        l0,r0=offset(a,-widths[0]),offset(a,widths[0])
        l1,r1=offset(b,-widths[1]),offset(b,widths[1])
        l2,r2=offset(c,-widths[2]),offset(c,widths[2])
        u,v,w,x=ws;root,mid,tip=cs
        tri([l0,r0,r1],[u,u,v],[root,root,mid])
        tri([l0,r1,l1],[u,v,v],[root,mid,mid])
        tri([l1,r1,r2],[v,v,w],[mid,mid,tip])
        tri([l1,r2,l2],[v,w,w],[mid,tip,mid])
        tri([l2,r2,d],[w,w,x],[mid,tip,tip])
    for i in range(4):
        a=i*math.pi/2+rng.uniform(-.3,.3);sx,sy=math.cos(a),math.sin(a);lx,ly=-sy,sx
        length=rng.uniform(.70,1.05)
        def p(lean,z):return (lx*lean*length,ly*lean*length,z)
        ribbon([p(0,0),p(.15,.24),p(.42,.40),p(.80,.32)],(sx,sy),[.025,.067,.043],[0,.24,.40,.38],[0,1,1])
    for i in range(2):
        a=i*2.4+rng.uniform(-.2,.2);sx,sy=math.cos(a),math.sin(a);lx,ly=-sy,sx
        tall=rng.uniform(.76,1.03);base=(i-.5)*.18
        def p(side,lean,z):return (sx*side+lx*(base+lean),sy*side+ly*(base+lean),z*tall)
        head=p(0,.12,.65)
        tri([p(-.02,0,0),p(.02,0,0),head],[0,0,.65],[0,0,1])
        points=[head,p(0,.25,.81),p(0,.40,.94),p(0,.57,1)]
        for side in [(sx,sy),(lx,ly)]:
            ribbon(points,side,[.025,.082,.055],[.65,.81,.94,1],[3,2,2])
    name=f"white_plume_v2_{variant}"
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);obj.location.x=variant*2
    palette=[(.263,.388,.192,1),(.518,.631,.306,1),(.910,.882,.784,1),(.663,.690,.537,1)]
    attr=mesh.color_attributes.new(name="Plume colors",type="FLOAT_COLOR",domain="POINT")
    for i,index in enumerate(colors):attr.data[i].color=palette[index]
    mesh.calc_loop_triangles()
    verts=[round(float(q),5) for v in mesh.vertices for q in (v.co.x,v.co.z,v.co.y)]
    tris=[j for t in mesh.loop_triangles for j in (t.vertices[0],t.vertices[2],t.vertices[1])]
    assert len(tris)//3==42 and len(vertices)==126
    models.append(dict(vertices=verts,triangles=tris,weights=weights,colors=colors))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/"white_fields_v2.blend"))
(OUT/"tufts_v2.json").write_text(json.dumps(dict(models=models),separators=(",",":")),encoding="utf-8")
print("4 curved white plume models, 42 triangles each")
