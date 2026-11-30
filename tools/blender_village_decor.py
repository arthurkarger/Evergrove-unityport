"""Blender village furniture. Run from repo root."""
from pathlib import Path
import math
source=Path("tools/blender_farm.py").read_text()
# Use only shared geometry and export helpers; never regenerate existing farm assets.
exec(source.split("def leaf(")[0].replace('OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/FarmArt"','OUT=Path("Assets/Resources/VillageArt")'))
clear()
# Backed plaza bench, rounded slats and iron side supports.
for x in (-.66,.66):
 box((x,0,.25),(.13,.48,.50),"59645e")
 box((x,.25,.68),(.10,.11,.85),"59645e")
for j in range(3):
 box((0,(j-1)*.17,.51),(1.76,.15,.09),"bc8957")
 box((0,.25,.75+j*.16),(1.76,.09,.12),"bc8957")
export("decor_bench")
# Lantern with glass panes, frame and finial.
stem((0,0,0),(0,0,.24),.22,.18,"66746e")
stem((0,0,.2),(0,0,1.51),.065,.045,"4b5854")
box((0,0,1.67),(.30,.30,.34),"f5cf83")
for x in (-.17,.17):
 for y in (-.17,.17):stem((x,y,1.46),(x,y,1.85),.021,.021,"4b5854")
box((0,0,1.46),(.39,.39,.065),"4b5854")
stem((0,0,1.84),(0,0,2.01),.31,.08,"4b5854")
ell((0,0,2.02),(.06,.06,.07),"66746e")
export("decor_lamp")
# Stone fountain: circular masonry rim, water surface and two-tier pedestal.
stem((0,0,0),(0,0,.17),.95,.95,"929d99")
stem((0,0,.17),(0,0,.24),.82,.82,"72b9c2")
for j in range(20):
 a=j*math.tau/20
 o=box((.88*math.cos(a),.88*math.sin(a),.27),(.18,.28,.22),"b8c4bf",.018);o.rotation_euler.z=a
stem((0,0,.24),(0,0,.79),.20,.13,"929d99")
stem((0,0,.78),(0,0,.90),.39,.36,"b8c4bf")
stem((0,0,.90),(0,0,.915),.30,.30,"72b9c2")
stem((0,0,.91),(0,0,1.13),.06,.05,"929d99")
ell((0,0,1.15),(.07,.07,.08),"72b9c2")
export("decor_fountain")
# Signpost, board with raised wooden arrow.
box((0,0,.52),(.13,.13,1.04),"79533b")
box((0,0,.91),(.83,.12,.34),"bc8957")
box((-.08,-.075,.91),(.41,.035,.07),"79533b",.009)
for ang in (-.65,.65):
 o=box((.18,-.075,.91+ang*.095),(.20,.035,.055),"79533b",.007);o.rotation_euler.y=ang
export("decor_sign")
# Terracotta pot, soil, sculpted flowers and leaves.
stem((0,0,0),(0,0,.38),.24,.34,"b97851")
stem((0,0,.35),(0,0,.43),.35,.35,"c9956c")
stem((0,0,.43),(0,0,.445),.30,.30,"624732")
for j in range(5):
 a=j*math.tau/5;x=.15*math.cos(a);y=.15*math.sin(a);z=.68+.08*(j%2)
 stem((x*.5,y*.5,.42),(x,y,z),.018,.012,"66934a")
 for k in range(5):
  b=k*math.tau/5;ell((x+.063*math.cos(b),y+.063*math.sin(b),z),(.045,.045,.024),"edc96c" if j%2==0 else "e2959a")
 ell((x,y,z+.018),(.036,.036,.025),"d89f50")
export("decor_pot")
