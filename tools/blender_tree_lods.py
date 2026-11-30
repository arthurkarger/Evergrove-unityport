"""Regenerate the exact original trees with identical seeded leaves and bark,
but fewer subdivisions per blade. Original detailed FBX files are never changed."""
from pathlib import Path
import ast
source=Path("tools/blender_layered_trees.py").read_text()
assert source.count("rows=9;cols=5")==1
assert source.count('OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/TreeArt"')==1
for level,rows,cols in [("medium",5,5),("far",5,3)]:
 variant=source.replace('OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/TreeArt"',f'OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/TreeLOD/{level}"')
 variant=variant.replace("rows=9;cols=5",f"rows={rows};cols={cols}")
 # Exact original RNG sequence and sample coordinates at every retained leaf vertex.
 ast.parse(variant)
 exec(compile(variant,"layered_tree_"+level+".py","exec"),{"__file__":__file__,"__name__":"__main__"})
