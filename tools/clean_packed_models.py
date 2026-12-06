"""Clean Evergrove EVH1 and EVG1 geometry. Run from the project root."""
import argparse
import gzip
import struct
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import ConvexHull, QhullError
from pathlib import Path

U32 = struct.Struct("<I")


def enclosed_triangles(points, triangles):
    """Strictly inside a watertight, consistently outward-facing convex component."""
    unique, ids = np.unique(points, axis=0, return_inverse=True)
    faces = ids[triangles]
    a, b, c = faces.T
    edges = coo_matrix((np.ones(3*len(a)), (np.r_[a,b,c], np.r_[b,c,a])),
                       shape=(len(unique),len(unique)))
    _, parts = connected_components(edges, directed=False)
    labels = parts[a]
    corners = unique[faces]
    lo, hi = corners.min(axis=1), corners.max(axis=1)
    hidden = np.zeros(len(faces),dtype=bool)
    for part in np.unique(labels):
        own = faces[labels == part]
        verts = unique[np.unique(own)]
        if len(verts)<4:
            continue
        candidates = np.flatnonzero((labels!=part) & ~hidden &
                                    (lo>verts.min(axis=0)+1e-6).all(axis=1) &
                                    (hi<verts.max(axis=0)-1e-6).all(axis=1))
        if not len(candidates):
            continue
        directed = np.concatenate([own[:,[0,1]], own[:,[1,2]], own[:,[2,0]]])
        edges, count = np.unique(np.sort(directed,axis=1),axis=0,return_counts=True)
        if not (count==2).all() or len(np.unique(directed,axis=0))!=len(directed):
            continue
        try:
            hull = ConvexHull(verts)
        except QhullError:
            continue
        # Every source triangle must lie on a supporting plane of the shell.
        valid = True
        for face in unique[own]:
            normal = np.cross(face[1]-face[0],face[2]-face[0])
            norm = np.linalg.norm(normal)
            if norm==0 or ((verts-face[0])@(normal/norm)).max()>1e-7:
                valid=False
                break
        if valid:
            for batch in np.array_split(candidates,max(1,len(candidates)//128)):
                dist=corners[batch]@hull.equations[:,:3].T+hull.equations[:,3]
                hidden[batch]=dist.max(axis=(1,2)) < -1e-5
    return hidden


def clean(data, rigid=True):
    compressed = data.startswith(b"\x1f\x8b")
    raw = gzip.decompress(data) if compressed else data
    if raw.startswith(b"\x89PNG"):
        return data, None
    magic, groups = struct.unpack_from("<II", raw)
    stride = {0x45564831: 24, 0x45564731: 30}[magic]
    offset = 8 + groups * 12
    count, = U32.unpack_from(raw, offset)
    offset += 4
    vertices = [raw[i:i + stride] for i in range(offset, offset + count * stride, stride)]
    offset += count * stride
    positions = np.array([struct.unpack_from("<3f",v) for v in vertices])
    groups_indices = []
    cursor = offset
    for _ in range(groups):
        length, = U32.unpack_from(raw,cursor)
        groups_indices.append(np.frombuffer(raw,"<u4",length,cursor+4).reshape(-1,3))
        cursor += 4+length*4
    triangles = np.concatenate(groups_indices)
    hidden = enclosed_triangles(positions,triangles) if rigid and stride==24 else np.zeros(len(triangles),dtype=bool)
    result = bytearray(raw[:offset])
    total = removed = 0
    for _ in range(groups):
        length, = U32.unpack_from(raw, offset)
        offset += 4
        assert length % 3 == 0
        kept = bytearray()
        seen = set()
        for a,b,c in struct.iter_unpack("<III", raw[offset:offset + length * 4]):
            total += 1
            corners = (vertices[a], vertices[b], vertices[c])
            # Match every attribute (including skin weights) and retain winding.
            key = min(corners, corners[1:] + corners[:1], corners[2:] + corners[:2])
            if hidden[total-1] or len({v[:12]+v[24:] for v in corners}) < 3 or key in seen:
                removed += 1
                continue
            seen.add(key)
            kept.extend(struct.pack("<III", a,b,c))
        result.extend(U32.pack(len(kept)//4))
        result.extend(kept)
        offset += length * 4
    assert offset == len(raw)
    if not removed:
        return data, (total,0)
    return (gzip.compress(result,mtime=0) if compressed else bytes(result)), (total,removed)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    examined = changed = total = removed = 0
    for path in sorted(Path("Assets").rglob("*.bytes")):
        data = path.read_bytes()
        rigid = not any(k in path.stem for k in ("swing","hammock","house","cottage","roof"))
        output, counts = clean(data,rigid)
        if counts is None:
            continue
        examined += 1
        total += counts[0]
        removed += counts[1]
        if output != data:
            assert clean(output,False)[0] == output
            changed += 1
            if args.write:
                path.write_bytes(output)
    print(f"{examined} models, {changed} changed, {total} triangles, {removed} redundant")
