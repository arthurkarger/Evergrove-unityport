"""Evergrove two-tier carved limestone fountain, based on the supplied reference.
Blender metres; Z up. Unity keeps the old 2.1 x 2.1 m placement footprint.
Water levels (Unity Y): lower .72, upper 1.53; nozzle 1.82.
"""
import bpy, math
from pathlib import Path
OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/VillageArt"
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
MAT={}
COLORS=["c9c0ad","e5dcc9","a69d8d","f1e9d8","4daebd","73cfda","827c70"]
def material(hexcolor):
    if hexcolor not in MAT:
        m=bpy.data.materials.new("C"+hexcolor)
        m.diffuse_color=tuple(int(hexcolor[i:i+2],16)/255 for i in (0,2,4))+(1,)
        MAT[hexcolor]=m
    return MAT[hexcolor]
def lathe(name,profile,segments=64,flutes=0):
    # Profile: radius, height, flute amplitude, material index for next band.
    vertices=[];faces=[]
    for r,z,amp,_ in profile:
        for j in range(segments):
            a=math.tau*j/segments
            # Rounded ribs rather than polygonal crenellations.
            rib=(.5+.5*math.cos(flutes*a))**1.65 if flutes else 0
            rr=r+amp*rib
            vertices.append((rr*math.cos(a),rr*math.sin(a),z))
    for i in range(len(profile)-1):
        for j in range(segments):
            k=(j+1)%segments
            faces.append((i*segments+j,i*segments+k,(i+1)*segments+k,(i+1)*segments+j))
    faces.append(tuple(range(segments-1,-1,-1)))
    faces.append(tuple((len(profile)-1)*segments+j for j in range(segments)))
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    for c in COLORS:mesh.materials.append(material(c))
    for p in mesh.polygons:
        band=min(p.index//segments,len(profile)-1)
        p.material_index=profile[band][3]
        p.use_smooth=p.index<(len(profile)-1)*segments
    return obj
# Wide stepped plinth, tapered fluted foot, rounded mouldings.
lathe("Fluted limestone pedestal",[
 (.001,.012,0,2),(.47,.012,0,0),(.53,.030,0,0),(.54,.085,0,0),(.52,.13,0,1),
 (.46,.15,0,3),(.43,.17,0,0),(.39,.19,.018,0),(.32,.23,.027,0),
 (.26,.30,.032,0),(.22,.36,.026,0),(.22,.40,0,1),(.26,.42,0,3),
 (.27,.45,0,0),(.24,.47,0,0),(.001,.47,0,0)
],64,16)
def bowl(name,z,scale):
    # Closed bowl cross section: sculpted exterior, rim, interior and floor.
    # Upper rim = z + .35*scale; lower outer radius .98.
    profile=[
      (.001,0,0,2),(.24,0,0,0),(.36,.018,0,0),(.53,.055,.013,0),
      (.66,.105,.027,0),(.78,.165,.035,0),(.85,.225,.032,0),
      (.90,.275,.020,0),(.92,.303,0,2),(.95,.312,0,1),
      (.98,.337,0,3),(.98,.355,0,3),(.95,.372,0,1),
      (.90,.374,0,1),(.87,.35,0,2),(.86,.31,0,2),
      (.81,.24,0,0),(.70,.17,0,0),(.48,.105,0,0),(.001,.09,0,0)]
    return lathe(name,[(r*scale,z+h*scale,amp*scale,m) for r,h,amp,m in profile],80,20)
bowl("Lower carved shell basin",.39,1)
# The upper bowl is ~72% the lower diameter and sits above a baluster.
lathe("Turned central baluster",[
 (.001,.49,0,0),(.24,.49,0,0),(.24,.65,0,0),(.18,.73,0,0),
 (.15,.81,0,0),(.19,.87,0,1),(.25,.92,0,1),(.28,.99,0,1),
 (.26,1.06,0,1),(.21,1.11,0,0),(.15,1.15,0,0),(.17,1.21,0,0),
 (.23,1.26,0,1),(.27,1.29,0,0),(.001,1.29,0,0)
],64)
bowl("Upper carved shell basin",1.29,.72)
# Turquoise surfaces inside both hollow bowls (water animation is driven by Unity).
for name,r,y in [("Lower water",.855,.72),("Upper water",.615,1.53)]:
    lathe(name,[(.001,y-.015,0,4),(r,y-.015,0,4),(r,y,0,4),(.001,y,0,5)],80)
lathe("Central nozzle",[
 (.001,1.48,0,6),(.13,1.48,0,6),(.13,1.53,0,6),(.092,1.55,0,6),
 (.075,1.75,0,6),(.11,1.77,0,2),(.11,1.80,0,6),(.065,1.82,0,6),(.001,1.82,0,6)
],48)
# Combine into a single model; no external textures, one shared mesh with material slots.
meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
bpy.ops.object.select_all(action="DESELECT")
for o in meshes:o.select_set(True)
bpy.context.view_layer.objects.active=meshes[0]
bpy.ops.object.join()
o=bpy.context.object;o.name="decor_fountain_v2"
bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
o.data.calc_loop_triangles()
assert 5000<=len(o.data.loop_triangles)<=18000,len(o.data.loop_triangles)
assert 1.9<o.dimensions.x<2.01 and 1.79<o.dimensions.z<1.84,tuple(o.dimensions)
bpy.ops.export_scene.fbx(filepath=str(OUT/"decor_fountain_v2.fbx"),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE")
print("Exported",o.name,len(o.data.loop_triangles),"triangles",flush=True)
