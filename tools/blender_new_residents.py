import ast
from pathlib import Path
source=Path("tools/blender_approved_character.py").read_text()
marker="# Convert curves for GLB compatibility"
for role,palette,accessory in [
 ("carpenter",{"Oat knit":(.38,.24,.12),"Moss fabric":(.18,.32,.42),"Chestnut":(.27,.095,.035)},'''
ell("Hat crown",(0,0,3.42),(.64,.54,.19),mat("Ochre canvas",(.63,.37,.12)))
ell("Hat brim",(0,-.44,3.31),(.57,.43,.055),mat("Canvas visor",(.47,.25,.07)))
ell("Tool apron",(0,-.31,1.34),(.34,.085,.38),mat("Leather apron",(.39,.20,.09)))
ell("Tool pocket",(.17,-.40,1.25),(.13,.045,.14),mat("Pocket",(.56,.33,.16)))
segment("Hammer handle",(.19,-.44,1.13),(.19,-.44,1.55),.025,.025,boot)
ell("Hammer head",(.19,-.44,1.55),(.12,.055,.065),mat("Steel",(.35,.39,.42)))
'''),
 ("cook",{"Oat knit":(.94,.91,.80),"Moss fabric":(.38,.075,.045),"Chestnut":(.12,.052,.03)},'''
whitehat=mat("Chef ivory",(.96,.94,.86))
ell("Hat band",(0,0,3.34),(.60,.51,.17),whitehat)
for i in range(6):
 a=i*math.tau/6
 ell("Hat puff",(.30*math.cos(a),.27*math.sin(a),3.60),(.32,.30,.31),whitehat)
ell("Hat top",(0,0,3.69),(.39,.35,.24),whitehat)
ell("Chef apron",(0,-.32,1.34),(.33,.085,.41),whitehat)
ell("Neck scarf",(0,-.08,1.96),(.25,.24,.085),mat("Red scarf",(.66,.10,.07)))
'''),
 ("entomologist",{"Oat knit":(.55,.63,.32),"Moss fabric":(.22,.32,.10),"Chestnut":(.45,.23,.06)},'''
straw=mat("Straw",(.74,.51,.18));band=mat("Forest ribbon",(.14,.30,.13))
ell("Hat brim",(0,0,3.35),(.91,.78,.07),straw)
ell("Hat crown",(0,0,3.49),(.59,.50,.24),straw)
ell("Hat ribbon",(0,0,3.40),(.60,.51,.075),band)
for side in (-1,1):
 ell("Field pocket",(side*.18,-.36,1.42),(.13,.04,.14),band)
ell("Field notebook",(.20,-.42,1.47),(.11,.035,.13),mat("Notebook",(.47,.29,.14)))
''')
]:
 variant=source.replace('Path("Assets/Resources/CharacterApproved")','Path("Assets/Resources/HousingArt")').replace('out/"villager.bytes"','out/"'+role+'.bytes"').replace('("Hair","Back hair"','("Hat","Hair","Back hair"')
 addition="for obj in list(bpy.context.scene.objects):\n if obj.name.startswith('Swept lock'): bpy.data.objects.remove(obj,do_unlink=True)\n"
 for name,c in palette.items():addition+=f"m=bpy.data.materials.get({name!r}); m.diffuse_color=({c[0]},{c[1]},{c[2]},1)\n"
 variant=variant.replace(marker,addition+accessory+"\n"+marker)
 ast.parse(variant);exec(compile(variant,role+".py","exec"),{})
# Import just the reusable cottage/model definitions, not the original asset generation.
home=Path("tools/blender_home_interiors.py").read_text().split('cottage("new_player_house"')[0]
exec(compile(home,"cottage_library.py","exec"),globals())
cottage("new_carpenter_house","d7b18a","78513a","f0d3a8","68412a","aa7953",3)
cottage("new_cook_house","f2debb","b46045","fff0d6","7b5544","d78a61",0)
cottage("new_entomologist_house","e3dfb4","567d50","e8d7a7","72894f","92a864",2)
reset()
for x in (-.37,.37):
 for y in (-.27,.27):box("Hive stand",(x,y,.20),(.12,.12,.40),"815c39")
box("Hive base",(0,0,.43),(1.01,.77,.13),"b68b55")
for j in range(3):
 box("Honey super",(0,0,.55+j*.20),(.90,.68,.19),"d6a85e",.025)
 box("Grip",(0,-.355,.55+j*.20),(.33,.05,.065),"a77d40",.012)
box("Entrance",(0,-.36,.48),(.40,.04,.04),"56391e",.008)
box("Rain lid",(0,0,1.10),(1.10,.85,.19),"8b7656",.05)
export("apiary")
