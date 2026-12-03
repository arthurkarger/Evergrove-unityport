"""Seasonal plaza centrepieces for the village fairs."""
from pathlib import Path
src=Path("tools/blender_creative_horizons.py").read_text()
exec(compile(src.split('selection=os.getenv')[0],"village_workshop","exec"))
for key in ("harvest_pumpkins","winter_snowfolk"):
 reset();random.seed(key)
 if key=="harvest_pumpkins":
  for x,y,r,h in [(-.19,.06,.32,.54),(.30,-.06,.22,.36),(.04,-.26,.14,.23)]:
   # A continuous ribbed skin keeps the silhouette without hidden overlapping shells.
   segments, rings = 60, 10
   verts=[(x,y,.015)];faces=[]
   for i in range(1,rings):
    v=math.pi*i/rings
    for j in range(segments):
     a=math.tau*j/segments
     radius=r*math.sin(v)**.80*(.95+.07*math.cos(10*a))
     verts.append((x+radius*math.cos(a),y+radius*math.sin(a),h*(.50-.48*math.cos(v))))
   tip=len(verts);verts.append((x,y,h*.95))
   for j in range(segments):
    n=(j+1)%segments
    faces.append((0,1+n,1+j))
    for i in range(rings-2):
     k=1+i*segments;faces.append((k+j,k+n,k+n+segments,k+j+segments))
    k=1+(rings-2)*segments;faces.append((k+j,k+n,tip))
   squash=mesh("Ribbed squash",verts,faces,["d18545","d68a47","c87b3b"][int(r*100)%3])
   for face in squash.data.polygons:face.use_smooth=True
   beam("Stem",(x,y,h*.85),(x+.05,y,h*1.15),.065,wood);leaf(x+.09,y,h*.90,.09)
 else:
  for z,r in [(.34,.38),(.80,.24)]:ball("Packed snow",(0,0,z),(r,r*.94,r),"e4ece4")
  lathe("Knitted scarf",0,0,[(.205,.60),(.235,.62),(.222,.69)],rose)
  box("Scarf fringe",(.10,-.22,.51),(.105,.04,.30),rose,.018)
  for x in (-.085,.085):peb("Coal eye",(x,-.21,.86),(.027,.022,.03),metal)
  nose=peb("Carrot",(0,-.25,.79),(.044,.125,.043),"ce824a")
  lathe("Wool hat",0,0,[(.22,.94),(.23,.99),(.16,1.09),(.07,1.15)],sage)
  ball("Pompom",(0,0,1.16),(.07,.07,.07),cream)
  for side in (-1,1):beam("Twig arm",(side*.28,0,.53),(side*.50,0,.69),.035,wood)
 bpy.context.view_layer.update();preview(key);export(key)
