"""Conservative, component-aware simplification of the exact published player EVG1.
No remodeling, material changes, re-rigging, or changes to NPCs/tools.
Run inside Blender; --check is plain Python and verifies source/output digests.
"""
import hashlib, json, math, struct, sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/"Assets/Resources/CharacterApproved/villager_v2.bytes"
DST=SRC.with_name("villager_v2_optimized.bytes")
AUDIT=ROOT/"docs/player_mesh_optimization.json"
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
if "--check" in sys.argv:
    try:
        a=json.loads(AUDIT.read_text())
        assert a["source_sha256"]==digest(SRC) and a["output_sha256"]==digest(DST)
        assert a["triangles_after"]<a["triangles_before"]
        assert a["optimizer_sha256"]==digest(Path(__file__))
        print("Verified optimized player:",a["triangles_before"],"->",a["triangles_after"],"triangles")
    except (OSError,ValueError,KeyError,AssertionError):
        sys.exit(1)
    sys.exit(0)
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from collections import defaultdict
data=SRC.read_bytes()
magic,count=struct.unpack_from("<II",data)
assert magic==0x45564731 and 1<=count<=64
palette=data[8:8+12*count];offset=8+12*count
n,=struct.unpack_from("<I",data,offset);offset+=4
assert 0<n<200000
original=list(struct.iter_unpack("<6f2Bf",data[offset:offset+30*n]));offset+=30*n
groups=[]
for _ in range(count):
    k,=struct.unpack_from("<I",data,offset);offset+=4
    assert k%3==0
    groups.append(struct.unpack_from("<%dI"%k,data,offset));offset+=4*k
assert offset==len(data)
def components(indices):
    # Preserve independent accessories, hair locks, facial islands and clothing pieces.
    parents={}
    def root(x):
        while parents[x]!=x:
            parents[x]=parents[parents[x]];x=parents[x]
        return x
    faces=list(zip(indices[::3],indices[1::3],indices[2::3]))
    for a,b,c in faces:
        for v in (a,b,c):parents.setdefault(v,v)
        ra,rb,rc=root(a),root(b),root(c)
        parents[rb]=ra;parents[rc]=ra
    parts=defaultdict(list)
    for a,b,c in faces:parts[root(a)].append((a,b,c))
    return list(parts.values())
def bounds(coords):
    return [min(v[i] for v in coords) for i in range(3)],[max(v[i] for v in coords) for i in range(3)]
def nearest_error(tree,points,limit):
    worst=0.
    for p in points:
        _,_,_,dist=tree.find_nearest(p)
        if dist is None:return float("inf")
        worst=max(worst,dist)
        if worst>limit:return worst
    return worst
def weight_dict(v):
    d=defaultdict(float);d[v[6]]+=v[8];d[v[7]]+=1-v[8]
    return d
def weight_diff(a,b):
    a,b=weight_dict(a),weight_dict(b)
    return sum(abs(a[k]-b[k]) for k in set(a)|set(b))*.5
out=[];result=[];details=[];max_error=0.
for material,indices in enumerate(groups):
    dest=[]
    for faces0 in components(indices):
        ids=sorted(set(v for face in faces0 for v in face))
        remap={v:i for i,v in enumerate(ids)}
        coords=[Vector(original[i][:3]) for i in ids]
        faces=[(remap[a],remap[c],remap[b]) for a,b,c in faces0]
        low,high=bounds(coords);size=max(b-a for a,b in zip(low,high))
        # Face/catchlights/freckles and other very small sculpted details are protected
        # more strongly than broad smooth regions. No component is ever discarded.
        rigid=all(original[i][6]==original[ids[0]][6] and original[i][8]>.999 for i in ids)
        face_detail=high[1]>.99 and size<.26
        limit=min(.003,max(.00065,size*.009))
        if face_detail:limit=min(limit,.0009)
        if not rigid:limit=min(limit,.0018)
        before=len(faces);chosen=None
        if before>100 and size>.008:
            source_bvh=BVHTree.FromPolygons(coords,faces,all_triangles=True)
            kd=KDTree(len(ids))
            for i,v in enumerate(coords):kd.insert(v,i)
            kd.balance()
            ratios=(.45,.60,.76,.90) if not rigid or face_detail else (.30,.45,.60,.76,.90)
            for ratio in ratios:
                mesh=bpy.data.meshes.new("Player source island")
                mesh.from_pydata(coords,[],faces);mesh.update()
                ob=bpy.data.objects.new("Player source island",mesh);bpy.context.collection.objects.link(ob)
                bpy.context.view_layer.objects.active=ob;ob.select_set(True)
                for p in mesh.polygons:p.use_smooth=True
                mod=ob.modifiers.new("Conservative mobile collapse","DECIMATE")
                mod.ratio=ratio;mod.use_collapse_triangulate=True
                bpy.ops.object.modifier_apply(modifier=mod.name)
                mesh=ob.data;mesh.calc_loop_triangles()
                cv=[v.co.copy() for v in mesh.vertices]
                cf=[tuple(t.vertices) for t in mesh.loop_triangles]
                if len(cv)>3 and 0<len(cf)<before and all(len(set(t))==3 for t in cf):
                    a,b=bounds(cv)
                    bound_error=max(abs(x-y) for x,y in zip(low+high,a+b))
                    if bound_error<=limit:
                        reduced_bvh=BVHTree.FromPolygons(cv,cf,all_triangles=True)
                        err=max(nearest_error(reduced_bvh,coords,limit),nearest_error(source_bvh,cv,limit))
                        # Also probe original triangle centroids to detect collapse across curved surfaces.
                        if err<=limit:
                            centroids=((coords[a]+coords[b]+coords[c])/3 for a,b,c in faces)
                            err=max(err,nearest_error(reduced_bvh,centroids,limit))
                        if err<=limit:
                            verts=[];valid=True
                            for v in cv:
                                _,i,dist=kd.find(v);old=original[ids[i]]
                                # Keep exactly the original normalized weights and smooth shading normals.
                                # At articulated joints, reject ambiguous transfers.
                                if not rigid:
                                    for _,j,d in kd.find_n(v,3):
                                        if d<=dist+.0007 and weight_diff(old,original[ids[j]])>.12:
                                            valid=False;break
                                if not valid:break
                                verts.append((*v,*old[3:]))
                            if valid:chosen=(verts,cf,err)
                bpy.data.objects.remove(ob,do_unlink=True)
                if mesh.users==0:bpy.data.meshes.remove(mesh)
                if chosen is not None:break
        base=len(out)
        if chosen is None:
            out.extend(original[i] for i in ids)
            dest.extend(base+remap[v] for face in faces0 for v in face)
            after=before;err=0.
        else:
            verts,cf,err=chosen;out.extend(verts)
            for a,b,c in cf:dest.extend((base+a,base+c,base+b))
            after=len(cf);max_error=max(max_error,err)
        details.append({"material":material,"before":before,"after":after,"max_sampled_error_m":round(err,7),"face_detail":face_detail})
    result.append(dest)
before=sum(len(g)//3 for g in groups);after=sum(len(g)//3 for g in result)
assert 0<after<before and 0<len(out)<=n
assert all(math.isfinite(v) for row in out for v in (*row[:6],row[8]))
assert all(0<=row[6]<=7 and 0<=row[7]<=7 and 0<=row[8]<=1 for row in out)
assert all(0<=idx<len(out) for g in result for idx in g)
assert all(bool(g)==bool(old) for g,old in zip(result,groups))
tmp=DST.with_suffix(".tmp")
with tmp.open("wb") as f:
    f.write(struct.pack("<II",magic,count));f.write(palette);f.write(struct.pack("<I",len(out)))
    for v in out:f.write(struct.pack("<6f2Bf",*v))
    for g in result:
        f.write(struct.pack("<I",len(g)))
        if g:f.write(struct.pack("<%dI"%len(g),*g))
tmp.replace(DST)
audit={"source_sha256":digest(SRC),"output_sha256":digest(DST),"optimizer_sha256":digest(Path(__file__)),"vertices_before":n,"vertices_after":len(out),"triangles_before":before,"triangles_after":after,"reduction_percent":round(100*(1-after/before),2),"materials":count,"components":len(details),"max_sampled_error_m":round(max_error,7),"detail":details}
AUDIT.parent.mkdir(exist_ok=True);AUDIT.write_text(json.dumps(audit,indent=2)+"\n")
print("PLAYER OPTIMIZATION:",before,"->",after,"triangles;",n,"->",len(out),"vertices;",audit["reduction_percent"],"% reduced; maximum sampled deviation",max_error,flush=True)
