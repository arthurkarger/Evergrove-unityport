"""Sculpt an upright travelling merchant using Evergrove's continuous Blender villager body."""
from pathlib import Path
import ast

source=Path("tools/blender_approved_character.py").read_text()
source=source.replace('Path("Assets/Resources/CharacterApproved")','Path("Assets/Resources/HousingArt")')
source=source.replace('out/"villager.bytes"','out/"merchant.bytes"')
source=source.replace('("Hair","Back hair","Swept lock","Brow","Freckle","Nose","Smile")',
                      '("Merchant head","Hair","Back hair","Swept lock","Brow","Freckle","Nose","Smile")')
addition=r'''
# Reuse the welded anatomy, original eyes and expression, with a distinct travelling outfit.
for obj in list(bpy.context.scene.objects):
 if obj.name.startswith(("Swept lock","Leaf stem","Leaf badge","Bib","Suspender","Button","Front pocket","Pocket seam")):
  bpy.data.objects.remove(obj,do_unlink=True)
 elif obj.name.startswith("Hair cap"):
  obj.location.z=2.92;obj.scale.z=.75
for name,color in {
 "Peach":(.72,.38,.21),"Chestnut":(.13,.055,.025),"Chestnut highlights":(.22,.10,.035),
 "Oat knit":(.82,.68,.47),"Moss fabric":(.26,.15,.075),"Olive hem":(.35,.22,.11),
 "Leather":(.17,.075,.035),"Sole":(.35,.21,.11),"Terracotta":(.65,.24,.10)
}.items():
 m=bpy.data.materials[name];m.diffuse_color=(*color,1)
 m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(*color,1)
straw=mat("Honey straw",(.70,.45,.16)); strawLight=mat("Woven straw piping",(.91,.68,.32))
red=mat("Terracotta neckerchief",(.46,.075,.035)); vest=mat("Warm tobacco suede",(.32,.15,.065))
leather=mat("Saddle leather",(.22,.09,.035)); cloth=mat("Sage bedroll",(.28,.35,.17))
# Broad brim and rounded crown are modelled in Blender's Z-up coordinate space.
ell("Merchant head hat brim",(0,.02,3.34),(.96,.78,.075),straw,(.035,0,0))
ell("Merchant head hat crown",(0,.025,3.48),(.65,.56,.31),straw)
ell("Merchant head hat ribbon",(0,.025,3.43),(.662,.575,.067),red)
for z in [3.325,3.36]:
 line("Merchant head woven rim",[(.93*math.cos(math.tau*j/48),.755*math.sin(math.tau*j/48)+.02,z) for j in range(49)],.013,strawLight)
# Soft fringe and moustache leave both eyes and the friendly smile unobstructed.
for s in [-1,1]:
 ell("Merchant head side curl",(s*.63,-.17,2.91),(.17,.20,.21),hair)
 ell("Merchant head moustache",(s*.092,-.615,2.40),(.12,.045,.036),hair,(0,s*.18,0))
 ell("Merchant head sideburn",(s*.64,-.08,2.45),(.09,.14,.16),hair)
# Distinct vest panels, scarf, leather belt and travel satchel.
for s in [-1,1]:
 ell("Merchant vest panel",(s*.18,-.245,1.58),(.215,.11,.39),vest,(0,s*.10,0))
 line("Merchant vest edge",[(s*.16,-.31,1.91),(s*.09,-.37,1.64),(s*.12,-.35,1.26)],.023,leather)
 for j in range(2):ell("Merchant brass fastener",(s*.09,-.37,1.40+j*.12),(.032,.018,.032),gold)
 line("Merchant shoulder strap",[(s*.25,-.32,1.50),(s*.25,-.27,1.80),(s*.25,0,1.90),(s*.25,.29,1.67)],.042,leather)
ell("Merchant scarf",(0,0,1.97),(.25,.23,.10),red)
ell("Merchant scarf knot",(0,-.245,1.91),(.10,.07,.085),red)
ell("Merchant belt",(0,0,1.21),(.45,.335,.065),leather)
ell("Merchant belt buckle",(0,-.34,1.21),(.082,.025,.060),gold)
ell("Merchant satchel",(.39,.12,1.15),(.15,.22,.23),leather)
ell("Merchant satchel flap",(.43,-.025,1.22),(.12,.08,.12),vest)
segment("Merchant bedroll",(-.30,.49,1.86),(.30,.49,1.86),.14,.14,cloth)
for x in [-.21,.21]:
 ell("Merchant bedroll strap",(x,.49,1.86),(.041,.16,.16),leather)
'''
marker="# Convert curves for GLB compatibility"
assert source.count(marker)==1
source=source.replace(marker,addition+"\n"+marker)
ast.parse(source)
exec(compile(source,"merchant_sculpt.py","exec"),{})
import bpy
preview=Path("character-preview");preview.mkdir(exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str((preview/"merchant.blend").resolve()))
