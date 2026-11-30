"""Create the Evergrove pirate from the approved continuous sculpt in Blender.
Run from the repo root: blender -b -t 4 --python-exit-code 1 --python tools/blender_pirate.py
The game uses the existing EVG1 skinned-mesh format and eight-bone animation rig.
"""
from pathlib import Path
import ast

source = Path("tools/blender_approved_character.py").read_text()
source = source.replace('Path("Assets/Resources/CharacterApproved")','Path("Assets/Resources/HousingArt")')
source = source.replace('out/"villager.bytes"','out/"pirate.bytes"')
source = source.replace('("Hair","Back hair","Swept lock","Brow","Freckle","Nose","Smile")',
                        '("Pirate head","Hair","Back hair","Swept lock","Brow","Freckle","Nose","Smile")')
source = source.replace('("Knit shirt","BODY_continuous")','("Pirate coat sleeve","Knit shirt","BODY_continuous")')
addition = r'''
# Preserve the welded body and the facial proportions; replace the outfit and hair silhouette.
remove_prefixes = ("Swept lock", "Backpack", "Bib", "Suspender", "Button", "Front pocket",
                   "Pocket seam", "Leaf stem", "Leaf badge", "Lace")
for obj in list(bpy.context.scene.objects):
 if obj.name.startswith(remove_prefixes):
  bpy.data.objects.remove(obj, do_unlink=True)
# Replace material palettes in both viewport and rendered preview.
for name, color in {
 "Peach":(.64,.32,.17), "Chestnut":(.105,.045,.025), "Chestnut highlights":(.18,.075,.04),
 "Oat knit":(.64,.075,.053), "Moss fabric":(.075,.11,.16), "Olive hem":(.14,.18,.23),
 "Leather":(.075,.046,.036), "Sole":(.13,.085,.055), "Terracotta":(.61,.20,.10)
}.items():
 m=bpy.data.materials[name];m.diffuse_color=(*color,1)
 m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(*color,1)
hat=mat("Pirate charcoal felt",(.055,.042,.053))
hatEdge=mat("Weathered gold trim",(.65,.37,.095),.52)
lining=mat("Burgundy lining",(.28,.035,.047))
linen=mat("Ivory linen",(.79,.71,.52))
coat=mat("Dark crimson coat",(.35,.035,.028))
belt=mat("Dark worn leather",(.08,.043,.023))
beard=mat("Dark chestnut beard",(.115,.046,.022))
patch=mat("Eye patch leather",(.028,.023,.028))
# Three lifted corners, not a flat disc: handmade continuous hat brim surface.
N=96
def brim_z(a):
 return 3.29+.34*(.5+.5*math.cos(3*(a+math.pi/2)))**1.7
vertices=[];faces=[]
for ring in range(4):
 for j in range(N):
  a=math.tau*j/N
  inner=(ring%2==0)
  radius=.58 if inner else 1.00
  z=3.30 if inner else brim_z(a)
  z+=.038 if ring<2 else -.038
  vertices.append((radius*math.cos(a),radius*.77*math.sin(a)+.025,z))
for j in range(N):
 k=(j+1)%N
 faces += [(j,N+j,N+k,k),(2*N+j,2*N+k,3*N+k,3*N+j),
           (N+j,3*N+j,3*N+k,N+k),(j,k,2*N+k,2*N+j)]
me=bpy.data.meshes.new("Tricorn felt mesh");me.from_pydata(vertices,[],faces);me.update()
o=bpy.data.objects.new("Pirate head tricorn brim",me);bpy.context.collection.objects.link(o)
o.data.materials.append(hat);o.data.materials.append(lining)
for f in me.polygons:
 f.use_smooth=True
 if f.index%4==1:f.material_index=1
ell("Pirate head hat crown",(0,.025,3.43),(.64,.53,.26),hat)
ell("Pirate head hat band",(0,.025,3.35),(.65,.54,.075),lining)
trimpts=[(1.00*math.cos(a),.77*math.sin(a)+.025,brim_z(a)+.04) for a in [math.tau*j/48 for j in range(49)]]
line("Pirate head tricorn gold piping",trimpts,.019,hatEdge)
# Stylized skull and crossed bones on the front, sculpted rather than textured.
ell("Pirate head hat badge",(0,-.57,3.49),(.115,.045,.09),linen)
ell("Pirate head badge jaw",(0,-.58,3.43),(.060,.033,.042),linen)
for s in [-1,1]:
 ell("Pirate head badge socket",(s*.046,-.612,3.505),(.022,.012,.024),hat)
 line("Pirate head crossed bones",[(s*.12,-.58,3.41),(-s*.12,-.58,3.36)],.018,linen)
# Eye patch follows the head, not the animated eyelid.
for obj in list(bpy.context.scene.objects):
 if obj.name.startswith(("Eye white","Iris","Catchlight")) and obj.location.x>0:
  bpy.data.objects.remove(obj,do_unlink=True)
ell("Pirate head eye patch",(.29,-.605,2.67),(.212,.064,.22),patch,(0,-.14,0))
line("Pirate head patch strap",[(-.69,-.28,2.91),(-.36,-.52,2.82),(.29,-.655,2.75),(.68,-.27,2.60),(.73,.18,2.66)],.031,patch)
# Soft sculpted beard and moustache, preserving the rounded cheeks and visible smile.
ell("Pirate head chin beard",(0,-.245,2.24),(.39,.33,.27),beard)
for s in [-1,1]:
 ell("Pirate head sideburn",(s*.59,-.15,2.43),(.13,.20,.25),beard)
 ell("Pirate head moustache",(s*.13,-.59,2.40),(.18,.072,.059),beard,(0,s*.26,0))
 line("Pirate head earring",[(s*.82,-.025,2.53),(s*.87,-.035,2.42),(s*.82,-.025,2.33),(s*.76,-.025,2.42),(s*.82,-.025,2.53)],.025,gold)
# Coat lapels, neck scarf, sash and buckle use distinct forms and colors.
ell("Pirate linen shirt front",(0,-.293,1.71),(.19,.055,.25),linen)
for s in [-1,1]:
 line("Pirate coat lapel",[(s*.10,-.27,1.99),(s*.29,-.30,1.76),(s*.13,-.35,1.48)],.067,coat)
 line("Pirate coat gold piping",[(s*.10,-.333,1.99),(s*.28,-.365,1.76),(s*.13,-.40,1.48)],.014,hatEdge)
 for j in range(3):
  ell("Pirate coat brass button",(s*.21,-.344,1.28+j*.105),(.037,.022,.037),gold)
ell("Pirate neck scarf",(0,-.06,1.97),(.255,.24,.10),lining)
ell("Pirate scarf knot",(.03,-.26,1.92),(.10,.10,.11),lining)
ell("Pirate waist sash",(0,0,1.24),(.452,.34,.105),lining)
ell("Pirate belt",(0,0,1.17),(.457,.35,.075),belt)
line("Pirate belt buckle",[(-.105,-.36,1.24),(.105,-.36,1.24),(.105,-.36,1.10),(-.105,-.36,1.10),(-.105,-.36,1.24)],.027,gold)
line("Pirate buckle pin",[(0,-.39,1.17),(.11,-.39,1.17)],.015,gold)
'''
marker="# Convert curves for GLB compatibility"
assert source.count(marker)==1
source=source.replace(marker,addition+"\n"+marker)
ast.parse(source)
exec(compile(source,"pirate_sculpt.py","exec"),{})
# Save the editable Blender sculpt as a separate artifact (not bundled in the APK).
import bpy
preview=Path("character-preview");preview.mkdir(exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str((preview/"pirate.blend").resolve()))
