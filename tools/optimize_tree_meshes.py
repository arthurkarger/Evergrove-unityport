"""Conservative high-LOD retessellation for all 23 forest FBX assets.
Run from repository root: blender -b -t 2 --python-exit-code 1 --python tools/optimize_tree_meshes.py
Add -- --apply to replace high FBXs only after every asset passes validation.
Original medium/far meshes, IDs, seeds, palettes, UVs, fruit and roots remain intact.
"""
import bpy
import json
import math
import shutil
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

ROOT = Path.cwd()
RES = ROOT / "Assets/Resources"
LAYERED = ("tree", "tree_alt", "fruit_tree", "isle_oak", "isle_birch",
           "isle_meadow_tree", "isle_coastal_tree", "isle_river_tree", "isle_willow",
           "isle_kapok", "isle_banyan", "isle_tropical_tree", "pine", "isle_pine",
           "isle_palm", "biome_palm")
SWAMP = ("isle_swamp_willow", "isle_swamp_twisted", "isle_swamp_mangrove")
BEYOND = ("isle_golden_oak", "isle_golden_birch", "isle_swamp_willow", "isle_swamp_twisted")

def replace_once(source, old, new):
    assert source.count(old) == 1, old
    return source.replace(old, new)

def execute(source, path):
    exec(compile(source, str(path), "exec"), {"__file__": str(path), "__name__": "__main__"})

def generate(stage):
    path = ROOT / "tools/blender_layered_trees.py"
    src = path.read_text()
    src = replace_once(src, 'OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/TreeArt"',
                       "OUT=Path(" + repr(str(stage / "TreeArt")) + ")")
    src = replace_once(src, "rows=9;cols=5", "rows=7;cols=5")
    execute(src, path)
    path = ROOT / "tools/blender_mangrove_v2.py"
    src = path.read_text()
    src = replace_once(src, 'ROOT=Path("Assets/Resources")', "ROOT=Path(" + repr(str(stage)) + ")")
    src = replace_once(src, 'None:(9,5)', 'None:(7,5)')
    src = replace_once(src, 'for level in (None,"medium","far"):', 'for level in (None,):')
    execute(src, path)
    path = ROOT / "tools/blender_beyond.py"
    src = path.read_text().split("def shrub(name,pal):")[0]
    src = replace_once(src, 'OUT=Path("Assets/Resources/BeyondArt")', "OUT=Path(" + repr(str(stage / "BeyondArt")) + ")")
    src = replace_once(src, 'None:(27000,31000)', 'None:(1000,31000)')
    src = replace_once(src, '[(None,11,7),("medium",6,7),("far",6,4)]', '[(None,9,5)]')
    execute(src, path)

def mesh_stats(path):
    assert path.is_file(), path
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    assert len(objs) == 1, (str(path), len(objs))
    obj = objs[0]
    mesh = obj.data
    mesh.calc_loop_triangles()
    xyz = [obj.matrix_world @ v.co for v in mesh.vertices]
    assert xyz and all(math.isfinite(c) for v in xyz for c in v), path
    lo = [min(v[i] for v in xyz) for i in range(3)]
    hi = [max(v[i] for v in xyz) for i in range(3)]
    return {"triangles": len(mesh.loop_triangles), "vertices": len(mesh.vertices),
            "materials": sorted(m.name for m in mesh.materials), "uv_layers": len(mesh.uv_layers),
            "center": [(a+b)/2 for a,b in zip(lo,hi)], "size": [b-a for a,b in zip(lo,hi)]}

def distance(a,b):
    return math.sqrt(sum((x-y)**2 for x,y in zip(a,b)))

def main():
    apply = "--" in sys.argv and "--apply" in sys.argv[sys.argv.index("--")+1:]
    names = [("TreeArt", name) for name in LAYERED + SWAMP] + [("BeyondArt", name) for name in BEYOND]
    assert len(names) == len(set(names)) == 23
    with TemporaryDirectory() as tmp:
        stage = Path(tmp)
        generate(stage)
        report = []
        for folder, name in names:
            rel = Path(folder) / (name + ".fbx")
            original = mesh_stats(RES / rel)
            optimized = mesh_stats(stage / rel)
            lod = RES / ("TreeLOD" if folder == "TreeArt" else "BeyondArt/LOD")
            medium = mesh_stats(lod / "medium" / (name + ".fbx"))
            far = mesh_stats(lod / "far" / (name + ".fbx"))
            scale = math.sqrt(sum(x*x for x in original["size"]))
            assert scale > 0, rel
            assert optimized["materials"] == original["materials"] == medium["materials"] == far["materials"], rel
            assert optimized["uv_layers"] == original["uv_layers"], rel
            assert distance(original["center"], optimized["center"]) <= scale*.025, rel
            assert distance(original["size"], optimized["size"]) <= scale*.045, rel
            assert far["triangles"] < medium["triangles"] < optimized["triangles"] <= original["triangles"]*.90, (rel, original, optimized, medium, far)
            assert far["vertices"] < optimized["vertices"] and medium["vertices"] < optimized["vertices"], rel
            for lower in (medium, far):
                assert distance(lower["center"], optimized["center"]) < scale*.05, rel
                assert distance(lower["size"], optimized["size"]) < scale*.09, rel
            report.append({"asset": str(rel), "before": original["triangles"],
                           "after": optimized["triangles"], "medium": medium["triangles"],
                           "far": far["triangles"], "reduction_percent": round(100*(1-optimized["triangles"]/original["triangles"]),2)})
        target = ROOT / "tree-optimization-output"
        target.mkdir(exist_ok=True)
        (target / "report.json").write_text(json.dumps(report, indent=2))
        for folder, name in names:
            rel = Path(folder) / (name + ".fbx")
            out = target / rel
            out.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(stage / rel, out)
        if apply:
            for folder, name in names:
                rel = Path(folder) / (name + ".fbx")
                shutil.copy2(stage / rel, RES / rel)
        print(json.dumps(report, indent=2), flush=True)

if __name__ == "__main__":
    main()
