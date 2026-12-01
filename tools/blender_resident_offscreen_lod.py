"""Generate lower-cost offscreen skinned NPC meshes from published EVG1 originals.
High resolution resources are never modified. Preserve palette and eight-bone weights."""
import bpy, struct, math
from pathlib import Path
from mathutils import Vector, kdtree
from collections import defaultdict
SRC=Path("Assets/Resources/ResidentArtV2")
DST=Path("Assets/Resources/ResidentOffscreenLOD");DST.mkdir(parents=True,exist_ok=True)
ROLES=("traveler","fisher","gardener","carpenter","cook","entomologist","pirate","merchant")
for role in ROLES:
 data=(SRC/(role+".bytes")).read_bytes()
 magic,count=struct.unpack_from("<II",data);assert magic==0x45564731 and 0<count<=64
 palette=data[8:8+12*count];offset=8+12*count
 n,=struct.unpack_from("<I",data,offset);offset+=4
 original=list(struct.iter_unpack("<6f2Bf",data[offset:offset+30*n]));offset+=30*n
 groups=[]
 for _ in range(count):
  k,=struct.unpack_from("<I",data,offset);offset+=4
  groups.append(struct.unpack_from("<%dI"%k,data,offset));offset+=4*k
 assert offset==len(data)
 out=[];tris=[]
 for material,indices in enumerate(groups):
  if not indices:tris.append([]);continue
  ids=sorted(set(indices));remap={v:i for i,v in enumerate(ids)}
  coords=[original[i][:3] for i in ids]
  faces=[(remap[a],remap[c],remap[b]) for a,b,c in zip(indices[::3],indices[1::3],indices[2::3])]
  mesh=bpy.data.meshes.new("LOD");mesh.from_pydata(coords,[],faces);mesh.update()
  ob=bpy.data.objects.new("LOD",mesh);bpy.context.collection.objects.link(ob)
  for p in mesh.polygons:p.use_smooth=True
  # Closest original vertex supplies exact normalized original skin weights and
  # shading normal; do not invent new bones or alter palette.
  tree=kdtree.KDTree(len(ids))
  for i,co in enumerate(coords):tree.insert(Vector(co),i)
  tree.balance()
  bpy.context.view_layer.objects.active=ob;ob.select_set(True)
  if len(faces)>96:
   mod=ob.modifiers.new("Offscreen reduction","DECIMATE");mod.ratio=.34
   bpy.ops.object.modifier_apply(modifier=mod.name)
  mesh=ob.data;mesh.calc_loop_triangles();base=len(out)
  for v in mesh.vertices:
   _,idx,_=tree.find(v.co);old=original[ids[idx]]
   out.append((*v.co,*old[3:]))
  g=[]
  for t in mesh.loop_triangles:
   a,b,c=t.vertices;g.extend((base+a,base+c,base+b))
  tris.append(g)
  bpy.data.objects.remove(ob,do_unlink=True);bpy.data.meshes.remove(mesh)
 high=sum(len(g)//3 for g in groups);low=sum(len(g)//3 for g in tris)
 assert 0<low<high and 0<len(out)<n,(role,n,len(out),high,low)
 with (DST/(role+".bytes")).open("wb") as f:
  f.write(struct.pack("<II",magic,count));f.write(palette);f.write(struct.pack("<I",len(out)))
  for v in out:f.write(struct.pack("<6f2Bf",*v))
  for g in tris:
   f.write(struct.pack("<I",len(g)))
   if g:f.write(struct.pack("<%dI"%len(g),*g))
 print(role,high,"->",low,"triangles; high original untouched",flush=True)
