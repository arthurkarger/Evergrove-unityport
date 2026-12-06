"""Run with Blender -b -P tools/clean_fbx_models.py [-- --write]."""
import sys
from pathlib import Path
import numpy as np
from io_scene_fbx import parse_fbx, encode_bin

sys.path.insert(0, str(Path(__file__).resolve().parent))
from clean_packed_models import enclosed_triangles


def children(element):
    return {child.id: child for child in element.elems}


def encoded(element):
    result = encode_bin.FBXElem(element.id)
    methods = dict(B="bool", C="char", Z="int8", Y="int16", I="int32", L="int64",
                   F="float32", D="float64", R="bytes", S="string", i="int32_array",
                   l="int64_array", f="float32_array", d="float64_array",
                   b="bool_array", c="byte_array")
    for kind, value in zip(element.props_type, element.props):
        getattr(result, "add_" + methods[chr(kind)])(value)
    result.elems = [encoded(child) for child in element.elems]
    return result


def clean_geometry(geometry, rigid):
    elements = children(geometry)
    indices = np.array(elements[b"PolygonVertexIndex"].props[0])
    ends = np.flatnonzero(indices < 0)
    starts = np.r_[0,ends[:-1]+1]
    sizes = ends-starts+1
    assert ends[-1]+1 == len(indices) and min(sizes)>=3
    points = np.asarray(elements[b"Vertices"].props[0]).reshape(-1,3)
    ids = np.where(indices<0,~indices,indices)
    polygon = np.repeat(np.arange(len(ends)),sizes)
    face = np.repeat(np.arange(len(ends)),sizes-2)
    offset = np.arange(len(face))-np.repeat(np.cumsum(sizes-2)-(sizes-2),sizes-2)
    tri = np.column_stack((ids[starts[face]],ids[starts[face]+offset+1],ids[starts[face]+offset+2]))
    a,b,c = tri.T
    void = (a==b)|(a==c)|(b==c)
    if rigid:
        corners = points[tri]
        void |= (corners[:,0]==corners[:,1]).all(1)|(corners[:,0]==corners[:,2]).all(1)|(corners[:,1]==corners[:,2]).all(1)
        void |= enclosed_triangles(points,tri)
    keep = np.logical_or.reduceat(~void,np.r_[0,np.cumsum(sizes-2)[:-1]])
    removed = int((sizes[~keep]-2).sum())
    if not removed or not keep.any():
        return len(tri),0
    corner_keep = keep[polygon]
    # Edge entries point at polygon corners. Recover surviving shared edges
    # even when their original representative corner belonged to a removed face.
    successor = np.roll(ids,-1)
    successor[ends] = ids[starts]
    pairs = np.sort(np.column_stack((ids,successor)),axis=1)
    edge_lookup = {tuple(pair):i for i,pair in enumerate(pairs[corner_keep])}
    old_edges = np.asarray(elements[b"Edges"].props[0])
    mapped = [edge_lookup[tuple(p)] for p in pairs[old_edges] if tuple(p) in edge_lookup]
    elements[b"Edges"].props[0] = np.asarray(mapped,dtype=old_edges.dtype)
    elements[b"PolygonVertexIndex"].props[0] = indices[corner_keep]
    for layer in geometry.elems:
        if not layer.id.startswith(b"LayerElement"):
            continue
        props=children(layer)
        mapping=props[b"MappingInformationType"].props[0]
        if mapping==b"AllSame":
            continue
        key={b"LayerElementNormal":b"Normals", b"LayerElementMaterial":b"Materials",
             b"LayerElementSmoothing":b"Smoothing", b"LayerElementUV":b"UVIndex"}[layer.id]
        mask={b"ByPolygonVertex":corner_keep,b"ByPolygon":keep}[mapping]
        prop=props[key];data=np.asarray(prop.props[0])
        prop.props[0]=data.reshape(len(mask),-1)[mask].ravel()
    return len(tri),removed


def scan(path,write):
    root,version=parse_fbx.parse(str(path))
    objects=children(root)[b"Objects"].elems
    plain=not any(x.id in (b"Deformer",b"AnimationStack") for x in objects)
    rigid=plain and path.parent.name in {"VisualRocks","FarmArt","BridgeArt","CoastalArt","VillageArt","BoatArt","RuinArt","PierArt"}
    total=removed=0
    for mesh in objects:
        if mesh.id==b"Geometry" and mesh.props[-1]==b"Mesh":
            n,r=clean_geometry(mesh,rigid)
            total += n
            # Removing collapsed faces can expose a second closed component.
            while r:
                removed += r
                _,r = clean_geometry(mesh,rigid)
    if write and removed:
        temp=path.with_suffix(".tmp")
        encode_bin.write(str(temp),encoded(root),version)
        reread,_=parse_fbx.parse(str(temp))
        def verify(a,b):
            if a.id in (b"FileId",b"CreationTime"):return
            assert a.id==b.id and a.props_type==b.props_type and len(a.elems)==len(b.elems)
            assert all(np.array_equal(i,j) for i,j in zip(a.props,b.props))
            for x,y in zip(a.elems,b.elems):verify(x,y)
        verify(root,reread)
        temp.replace(path)
    return total,removed


if __name__=="__main__":
    paths=sorted(Path("Assets").rglob("*.fbx"))
    results=[scan(p,"--write" in sys.argv) for p in paths]
    print("FBX:",len(paths),"files,",sum(r>0 for _,r in results),"changed,",
          sum(n for n,_ in results),"triangles,",sum(r for _,r in results),"removed")
