"""Small, geometry-only FBX tree cleanup. Originals remain in git.
Run with Blender: blender -b -t 2 --python-exit-code 1 --python tools/blender_tree_silhouette_optimize.py
Only accept candidates with preserved mesh/material identities, boundary vertices,
bounded sampled surface deviation, and multi-view silhouette parity after FBX reimport.
"""
import bpy, bmesh, math, json, hashlib, tempfile, re, shutil
from pathlib import Path
from collections import Counter
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image, ImageDraw
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
RES=ROOT/"Assets/Resources"
AUDIT=ROOT/"Docs/Tree-Silhouette-Optimization.json"
MAX_REDUCTION=.15
SIZE=384
ANGLES=(.5,1,2,3,4,6,8)
TREE_NAME=re.compile(r"(?:tree|pine|palm|willow|mangrove|birch|oak|banyan|kapok)",re.I)
def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def load(path):
    reset()
    bpy.ops.import_scene.fbx(filepath=str(path),use_custom_normals=True)
    bpy.context.view_layer.update()
    return sorted((o for o in bpy.context.scene.objects if o.type=="MESH"),key=lambda o:o.name)
def mats(o):return tuple(m.name if m else "" for m in o.data.materials)
def triangles(mesh):
    mesh.calc_loop_triangles()
    return [tuple(t.vertices) for t in mesh.loop_triangles]
def signature(o):
    # Boundary coordinates and UVs of open leaf blades; do not dissolve the rim.
    m=o.data
    bm=bmesh.new();bm.from_mesh(m)
    uv=bm.loops.layers.uv.active
    result=Counter()
    for e in bm.edges:
        if not e.is_boundary:continue
        for loop in e.link_loops:
            for l in (loop,loop.link_loop_next):
                key=tuple(round(float(x),5) for x in l.vert.co)
                if uv:key+=tuple(round(float(x),5) for x in l[uv].uv)
                result[key]+=1
    bm.free()
    return result
def snapshot(objects):
    coords=[];faces=[];identity=[]
    for o in objects:
        m=o.data;fs=triangles(m)
        base=len(coords);coords.extend(tuple(o.matrix_world@v.co) for v in m.vertices)
        faces.extend(tuple(base+i for i in f) for f in fs)
        identity.append((o.name,mats(o),tuple((round(float(v),5) for row in o.matrix_world for v in row)),tuple(layer.name for layer in m.uv_layers),tuple(sorted(Counter(m.polygons[t.polygon_index].material_index for t in m.loop_triangles).keys()))))
    return np.asarray(coords,dtype=np.float64),np.asarray(faces,dtype=np.int32),identity
def envelope(a):
    return a.min(axis=0),a.max(axis=0)
def sample_points(v,f,n=3000):
    if len(v)<=n:points=v
    else:points=v[np.linspace(0,len(v)-1,n,dtype=int)]
    inds=np.linspace(0,len(f)-1,min(n,len(f)),dtype=int)
    return np.concatenate((points,v[f[inds]].mean(axis=1)))
def bvh(v,f):
    return BVHTree.FromPolygons([Vector(p) for p in v],[tuple(map(int,t)) for t in f],all_triangles=True)
def deviation(a,fa,b,fb,limit):
    ta,tb=bvh(a,fa),bvh(b,fb)
    worst=0.
    for tree,points in ((ta,sample_points(b,fb)),(tb,sample_points(a,fa))):
        for p in points:
            _,_,_,d=tree.find_nearest(Vector(p))
            if d is None:return float("inf")
            worst=max(worst,d)
            if worst>limit:return worst
    return worst
def view_masks(a,fa,b,fb):
    # Same camera/projection for the original and candidate; silhouettes only.
    lo,hi=envelope(a);center=(lo+hi)/2
    scale=(SIZE-8)/max(1e-8,np.linalg.norm(hi-lo))
    worst=0.
    for elevation in (0,30,-20):
        elev=math.radians(elevation)
        for azimuth in range(0,360,45):
            az=math.radians(azimuth)
            right=np.array([-math.sin(az),math.cos(az),0.])
            up=np.array([-math.cos(az)*math.sin(elev),-math.sin(az)*math.sin(elev),math.cos(elev)])
            def raster(v,f):
                p=np.rint(np.stack(((v-center)@right,(v-center)@up),axis=1)*scale+SIZE/2).astype(np.int32)
                img=Image.new("1",(SIZE,SIZE));draw=ImageDraw.Draw(img)
                for tri in p[f]:draw.polygon([tuple(q) for q in tri],fill=1)
                return np.asarray(img,dtype=bool)
            ma,mb=raster(a,fa),raster(b,fb)
            union=np.count_nonzero(ma|mb)
            if union:worst=max(worst,np.count_nonzero(ma^mb)/union)
            if worst>.005:return worst
    return worst
def check(a,b,check_silhouette=True):
    av,af,ai=a;bv,bf,bi=b
    if not len(bf) or ai!=bi:return None
    lo,hi=envelope(av);blo,bhi=envelope(bv);span=max(1e-8,float(np.linalg.norm(hi-lo)))
    err=float(np.max(np.abs(np.concatenate((lo-blo,hi-bhi)))))/span
    if err>.001:return None
    d=deviation(av,af,bv,bf,span*.0015)
    if d>span*.0015:return None
    s=view_masks(av,af,bv,bf) if check_silhouette else 0.
    if s>.005:return None
    return {"bounds_error_fraction":err,"sampled_surface_error_fraction":d/span,"max_silhouette_difference":s}
def reduce_object(o,angle):
    # Dissolve nearly coplanar subdivisions, never material/UV/sharp seams.
    old=o.data
    new=old.copy()
    bm=bmesh.new();bm.from_mesh(new)
    try:
        bmesh.ops.dissolve_limit(bm,angle_limit=math.radians(angle),use_dissolve_boundaries=False,
                                 verts=list(bm.verts),edges=list(bm.edges),
                                 delimit={"NORMAL","MATERIAL","SEAM","SHARP","UV"})
        bm.to_mesh(new);new.update()
    finally:bm.free()
    o.data=new
    return old,new
def optimize(path):
    original_sha=digest(path)
    objects=load(path)
    if not objects:return {"path":str(path.relative_to(ROOT)),"status":"no_mesh"}
    orig=snapshot(objects);before=len(orig[1])
    row={"path":str(path.relative_to(ROOT)),"source_sha256":original_sha,"triangles_before":before,"triangles_after":before,"status":"kept_original"}
    # Embedded/textured legacy FBX are left untouched if a round trip could
    # invalidate texture references. Shader materials on current trees are untextured.
    if any(o.type not in {"MESH","EMPTY"} for o in bpy.context.scene.objects):
        row["reason"]="non_static_scene";return row
    if any(n.type=="TEX_IMAGE" and n.image for o in objects for m in o.data.materials if m and m.use_nodes for n in m.node_tree.nodes):
        row["reason"]="external_texture_reference";return row
    boundaries=[signature(o) for o in objects]
    # Search conservative angles; choose the largest verified saving <=15%.
    best=None
    with tempfile.TemporaryDirectory() as tmp:
        candidate=Path(tmp)/path.name
        for angle in ANGLES:
            pairs=[]
            try:
                for o in objects:pairs.append((o,*reduce_object(o,angle)))
                cur=snapshot(objects);after=len(cur[1]);reduction=1-after/max(1,before)
                if after>=before or reduction>MAX_REDUCTION or (best and after>=best["triangles_after"]):continue
                if any(signature(o)!=old_boundary for o,old_boundary in zip(objects,boundaries)):continue
                # Preserve visible shape and local surface geometry before exporting.
                metrics=check(orig,cur)
                if metrics is None:continue
                bpy.ops.export_scene.fbx(filepath=str(candidate),use_selection=False,object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,mesh_smooth_type="FACE",use_mesh_modifiers=False,path_mode="RELATIVE")
                saved=Path(tmp)/"best.fbx";shutil.copyfile(candidate,saved)
                best={"triangles_after":after,"angle_degrees":angle,**metrics}
            finally:
                for o,source,reduced in pairs:
                    o.data=source
                    if reduced.users==0:bpy.data.meshes.remove(reduced)
        if best:
            # Export/import can alter transform, UV or material data. Re-check
            # the final FBX rather than trusting Blender's in-memory modifier.
            imported=load(Path(tmp)/"best.fbx")
            final=snapshot(imported)
            metrics=check(orig,final)
            if metrics is not None and len(final[1])==best["triangles_after"] and all(signature(o)==b for o,b in zip(imported,boundaries)):
                shutil.copyfile(Path(tmp)/"best.fbx",path)
                row.update(best);row.update(metrics);row["status"]="optimized";row["output_sha256"]=digest(path)
            else:row["reason"]="roundtrip_validation_failed"
        else:row["reason"]="no_candidate_within_conservative_limits"
    return row
def targets():
    for p in sorted(RES.rglob("*.fbx")):
        rel=p.relative_to(RES)
        if rel.parts[0] in {"TreeArt","TreeLOD"} or (rel.parts[0] in {"BeyondArt","BiomeArt","FarmArt","Generated","Visual011","Visual012"} and TREE_NAME.search(p.stem)):
            yield p
def main():
    paths=list(targets())
    if not paths:raise RuntimeError("No tree assets found")
    rows=[]
    for p in paths:
        try:row=optimize(p)
        except Exception as exc:
            row={"path":str(p.relative_to(ROOT)),"status":"error_kept_original","reason":str(exc)}
        rows.append(row)
        print(json.dumps(row),flush=True)
    before=sum(r.get("triangles_before",0) for r in rows);after=sum(r.get("triangles_after",0) for r in rows)
    audit={"files_reviewed":len(rows),"files_optimized":sum(r["status"]=="optimized" for r in rows),"files_with_errors":sum(r["status"]=="error_kept_original" for r in rows),"triangles_before":before,"triangles_after":after,"reduction_percent":round(100*(1-after/max(1,before)),3),"limits":{"max_reduction_per_file":MAX_REDUCTION,"max_silhouette_difference":.005,"views":24,"resolution":SIZE,"max_surface_error_fraction":.0015},"files":rows}
    AUDIT.write_text(json.dumps(audit,indent=2)+"\n")
    print("TREE AUDIT:",{k:v for k,v in audit.items() if k!="files"},flush=True)
if __name__=="__main__":main()
