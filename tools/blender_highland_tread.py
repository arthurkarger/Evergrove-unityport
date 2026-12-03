"""Rounded, split sandstone tread. Run Blender in background from the project root."""
from pathlib import Path
exec(compile(Path("tools/blender_creative_horizons.py").read_text().split("selection=os.getenv")[0],"workshop","exec"))
reset()
# Long faces are irregular in plan. Two warm stone tones break up repeated courses.
for name,left,right,shade in [("Long slab",-1.18,.26,"a69a82"),("End stone",.276,1.18,"bcaa91")]:
 outline=[(left+.05,-.28),(right-.04,-.28),(right,-.23),(right,.23),
          (right-.07,.28),(left+.06,.28),(left,.22),(left,-.21)]
 n=len(outline)
 vertices=[(x,y,h) for h in (-.36,0) for x,y in outline]
 faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
 faces.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
 slab=mesh(name,vertices,faces,shade)
 bevel=slab.modifiers.new("Worn nosing","BEVEL");bevel.width=.024;bevel.segments=2
bpy.context.view_layer.update()
preview("highland_tread")
export("highland_tread")
