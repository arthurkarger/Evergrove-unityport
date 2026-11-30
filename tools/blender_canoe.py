"""Hand-shaped wooden canoe and paddle for Evergrove, Blender FBX."""
from pathlib import Path
import math
exec(Path("tools/blender_farm.py").read_text().split("def leaf(")[0])
OUT=Path("Assets/Resources/BoatArt");OUT.mkdir(parents=True,exist_ok=True)
clear()
# Hollow shell: bow/stern taper, raised gunwale and visible interior.
n=32;v=[];f=[]
for ring in range(4):
    for i in range(n):
        a=i*math.tau/n;long=math.cos(a);wide=math.sin(a)*(1-.33*abs(long))
        length=(1.24,1.50,1.43,1.16)[ring];width=(.31,.60,.50,.27)[ring]
        z=(-.14,.35,.32,.015)[ring]+(.20 if ring in (1,2) else .06)*abs(long)**3
        v.append((wide*width,long*length,z))
for ring in range(3):
    for i in range(n):
        j=(i+1)%n;f.append((ring*n+i,ring*n+j,(ring+1)*n+j,(ring+1)*n+i))
f.append(tuple(reversed(range(n))));f.append(tuple(range(3*n,4*n)))
m=bpy.data.meshes.new("Hollow canoe hull");m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new("Canoe hull",m);bpy.context.collection.objects.link(o);finish(o,"a16f42")
for i in range(n):
    a=v[n+i];b=v[n+(i+1)%n];stem(a,b,.032,.032,"714b32")
for y in (-.76,0,.76):
    box((0,y,.25),(.84 if y==0 else .61,.20,.075),"d2a06a",.025)
for i in range(5):
    x=(i-2)*.095;box((x,0,.055),(.077,1.85-.13*abs(i-2),.045),"bd8b58",.009)
export("canoe")
# Paddle modeled separately for animated rowing.
stem((0,0,-.69),(0,0,.58),.026,.026,"a47443")
box((0,0,.59),(.19,.075,.055),"835a36",.025)
ell((0,0,-.72),(.105,.035,.27),"c69456")
export("canoe_paddle")
