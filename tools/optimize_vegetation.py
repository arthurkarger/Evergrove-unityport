"""Conservative vegetation retessellation using the original seeded Blender art.
Run with system Python from the repository root: python3 tools/optimize_vegetation.py
Only matching FBX assets are replaced; no mesh processing runs in the game.
"""
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
RESOURCE = Path("Assets/Resources")
BLENDER = os.environ.get("BLENDER", "blender")

def replace_once(source, old, new):
    if source.count(old) != 1:
        raise RuntimeError("Vegetation source changed: " + old)
    return source.replace(old, new, 1)

def run_blender(script, cwd, *args):
    subprocess.run([BLENDER, "-b", "-t", "2", "--python-exit-code", "1",
                    "--python", str(script), "--", *map(str, args)], cwd=cwd, check=True)

def main():
    with tempfile.TemporaryDirectory(prefix="evergrove-vegetation-") as tmp:
        stage = Path(tmp)
        shutil.copytree(ROOT / "tools", stage / "tools")
        def source(name):
            return (ROOT / "tools" / name).read_text(encoding="utf-8")
        def generate(name, code):
            script = stage / "tools" / name
            compile(code, str(script), "exec")
            script.write_text(code, encoding="utf-8")
            run_blender(script, stage)
        # 64 -> 56 triangles per leaf, no removed leaves or changes in RNG,
        # crown layout, root/branch profiles, texture coordinates or palette.
        layered = source("blender_layered_trees.py")
        generate("blender_layered_trees.py", replace_once(layered, "rows=9;cols=5", "rows=8;cols=5"))
        # Mangrove generator reads the original library and changes its own
        # near tessellation. Keep existing medium/far assets untouched.
        (stage / "tools" / "blender_layered_trees.py").write_text(layered, encoding="utf-8")
        mangrove = replace_once(source("blender_mangrove_v2.py"), "None:(9,5)", "None:(8,5)")
        mangrove = replace_once(mangrove, 'for level in (None,"medium","far"):', 'for level in (None,):')
        generate("blender_mangrove_v2.py", mangrove)
        # Golden tree leaves: 108 -> 96 triangles, preserve all leaf positions.
        beyond = replace_once(source("blender_beyond.py"), "(None,11,7)", "(None,10,7)")
        beyond = replace_once(beyond, '[(None,10,7),("medium",6,7),("far",6,4)]', '[(None,10,7)]')
        beyond = replace_once(beyond, "None:(27000,31000)", "None:(23500,31000)")
        # Small round/stem details, not already minimal leaf fans.
        farm = source("blender_farm.py")
        lighter_farm = replace_once(farm, "segments=10,ring_count=6", "segments=9,ring_count=6")
        lighter_farm = replace_once(lighter_farm, "vertices=9,radius1", "vertices=8,radius1")
        (stage / "tools" / "blender_farm.py").write_text(lighter_farm, encoding="utf-8")
        generate("blender_beyond.py", beyond)
        # Maintain every blade and the original notch locations on split leaves.
        biome = replace_once(source("blender_biomes.py"), "verts=[];faces=[];n=7", "verts=[];faces=[];n=7 if split else 6")
        biome = replace_once(biome, "def stem(a,b,r1,r2,c,n=8):", "def stem(a,b,r1,r2,c,n=7):")
        generate("blender_biomes.py", biome)
        for name in ("blender_visual_011.py", "blender_visual_012.py"):
            code = replace_once(source(name), "segments=seg, ring_count=rings", "segments=max(8,seg-2), ring_count=rings")
            # Earlier tree generation must remain in place for the flower RNG.
            code = code[:code.rindex("\nflowers()")+len("\nflowers()")] + "\n"
            generate(name, code)
        # Farm foliage only: do not regenerate crops, props or gameplay items.
        start = lighter_farm.index("for j in range(7):\n    a=j*math.tau/7\n    for k in range(4):")
        end = lighter_farm.index('export("biome_reeds")') + len('export("biome_reeds")')
        herb_end = lighter_farm.index('export("biome_herb")') + len('export("biome_herb")')
        herb_start = lighter_farm.rindex("for j in range(5):", 0, herb_end)
        generate("blender_farm.py", lighter_farm.split("def leaf(")[0] + "\nclear()\n" +
                 lighter_farm[start:end] + "\n" + lighter_farm[herb_start:herb_end] + "\n")
        # Audit before copying. Keep source FBXs intact in Git; this produces
        # deterministic replacement art in the build workspace or local editor.
        pairs = []
        for folder, names in {
            "TreeArt": None,
            "BeyondArt": ("isle_golden_oak", "isle_golden_birch", "isle_swamp_willow", "isle_swamp_twisted",
                          "isle_autumn_shrub", "isle_swamp_fern", "isle_swamp_reeds", "isle_lily_pad"),
            "BiomeArt": ("isle_palm", "isle_coastal_tree", "isle_oak", "isle_birch", "isle_pine",
                         "isle_meadow_tree", "isle_willow", "isle_river_tree", "isle_kapok", "isle_banyan",
                         "isle_tropical_tree", "isle_dune_grass", "isle_wood_fern", "isle_wood_flowers",
                         "isle_meadow_flowers", "isle_meadow_grass", "isle_river_reeds", "isle_jungle_fern",
                         "isle_monstera", "isle_heliconia"),
            "Visual011": ("shrub", "wildflowers"),
            "Visual012": ("shrub", "wildflowers"),
            "FarmArt": ("biome_fern", "biome_wildflowers", "biome_reeds", "biome_herb"),
        }.items():
            folder_path = stage / RESOURCE / folder
            candidates = sorted(folder_path.glob("*.fbx")) if names is None else [folder_path / (n+".fbx") for n in names]
            if not candidates:
                raise RuntimeError("No generated vegetation in "+folder)
            for new in candidates:
                old = ROOT / RESOURCE / folder / new.name
                if not new.is_file():
                    raise RuntimeError("Missing generated model: "+str(new))
                if old.is_file():
                    pairs.append((str(old), str(new)))
                else:
                    print("Not replacing missing optional original:", old.relative_to(ROOT), flush=True)
        manifest = stage / "vegetation_pairs.json"
        manifest.write_text(json.dumps(pairs), encoding="utf-8")
        report = stage / "vegetation_report.json"
        audit = stage / "audit_vegetation.py"
        audit.write_text(AUDIT, encoding="utf-8")
        run_blender(audit, stage, manifest, report)
        results = json.loads(report.read_text(encoding="utf-8"))
        accepted = [r for r in results if r["accepted"]]
        if not any(Path(r["old"]).parent.name == "TreeArt" for r in accepted):
            raise RuntimeError("No detailed trees passed conservative geometry audit")
        for r in accepted:
            shutil.copyfile(r["new"], r["old"])
        for r in results:
            print(Path(r["old"]).relative_to(ROOT), r["before"], "->", r["after"],
                  "accepted" if r["accepted"] else "kept original: "+r["reason"], flush=True)
        print("Vegetation audit:", len(accepted), "/", len(results), "models accepted", flush=True)

AUDIT = r"""
import bpy, json, sys
from pathlib import Path
from mathutils import Vector

def inspect(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    low = Vector((float("inf"),)*3)
    high = Vector((-float("inf"),)*3)
    count = 0
    materials = set()
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        mesh = obj.data
        mesh.calc_loop_triangles()
        count += len(mesh.loop_triangles)
        materials.update(m.name for m in mesh.materials if m)
        for corner in obj.bound_box:
            p = obj.matrix_world @ Vector(corner)
            for i in range(3):
                low[i] = min(low[i], p[i])
                high[i] = max(high[i], p[i])
    if not count:
        raise ValueError("empty mesh: "+path)
    return count, low, high, materials

manifest, report = sys.argv[sys.argv.index("--")+1:]
results = []
for old, new in json.loads(Path(manifest).read_text()):
    before, lo, hi, mats = inspect(old)
    after, lo2, hi2, mats2 = inspect(new)
    extent = max(hi-lo)
    error = max(max(abs(lo[i]-lo2[i]),abs(hi[i]-hi2[i])) for i in range(3))
    # Never accept drastic reductions, material changes or changed outer bounds.
    # These checks are guards, not a substitute for visual regression testing.
    reason = ""
    if after >= before or after < before*.70:
        reason = "triangle reduction outside conservative range"
    elif mats != mats2:
        reason = "material names differ"
    elif extent <= 0 or error > extent*.025:
        reason = "outer bounds differ"
    results.append(dict(old=old,new=new,before=before,after=after,accepted=not reason,reason=reason))
Path(report).write_text(json.dumps(results))
"""

if __name__ == "__main__":
    main()
