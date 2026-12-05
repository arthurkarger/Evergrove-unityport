"""Build the cutaway rooms and fittings. Run from the project root with Blender -b -P."""
import numpy as np
import bpy
import bmesh
import gzip
import math
import struct
from collections import defaultdict
from functools import lru_cache
from pathlib import Path
from mathutils import Vector, Matrix

OUT = Path("Assets/Resources/InteriorArt")
OUT.mkdir(parents=True, exist_ok=True)
vertices, groups = [], defaultdict(list)
solid_cores = []
oak, honey, dark, ivory = "ac7953", "d6a878", "665045", "f6e8cd"
sage, pine, clay, gold, blue = "91ab88", "536f63", "ba7765", "dca95e", "63899b"

@lru_cache(None)
def shape(kind, dimensions, bevel):
    bm = bmesh.new()
    if kind == "box":
        bmesh.ops.create_cube(bm, size=1)
    elif kind == "round":
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=6, radius=.5)
    else:
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12,
                              radius1=.5, radius2=.5*float(kind), depth=1)
    for v in bm.verts:
        for i in range(3):
            v.co[i] *= dimensions[i]
    if bevel:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel,min(dimensions)*.43),
                        segments=2, affect='EDGES')
    bm.normal_update()
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bm.normal_update()
    triangles = [[(v.co.copy(), v.normal.copy() if kind=="round" else f.normal.copy())
                  for v in f.verts] for f in bm.faces]
    bm.free()
    return triangles

# Components use X, depth into the room, and height above the floor.
def part(kind, p, size, color, bevel=0, tilt=0, yaw=0):
    rotation=Matrix.Rotation(yaw,3,'Z') @ Matrix.Rotation(tilt,3,'Y')
    offset=Vector((p[0],-p[1],p[2]))
    if kind=="box" and not tilt and not yaw:
        # A box inset on every side by its bevel is strictly inside the mesh.
        center=np.array((p[0],p[2],p[1]))
        half=np.array((size[0],size[2],size[1]))*.5-min(bevel,min(size)*.43)-.00002
        if np.all(half>0):solid_cores.append((center-half,center+half))
    cache={}
    for triangle in shape(kind,tuple(size),bevel):
        for point,normal in triangle:
            pos=rotation@point+offset
            n=rotation@normal
            key=tuple(round(a,5) for a in (pos.x,pos.z,-pos.y,n.x,n.z,-n.y))
            if key not in cache:
                cache[key]=len(vertices); vertices.append(key)
            groups[color].append(cache[key])

def box(p,s,c,b=.025,**kw):part("box",p,s,c,b,**kw)
def oval(p,s,c,**kw):part("round",p,s,c,**kw)
def pot(p,s,c,taper=1):part(str(taper),p,s,c)
def prune_enclosed_faces():
    points=np.array(vertices)[:,:3]
    for color,indices in groups.items():
        triangles=np.array(indices).reshape(-1,3)
        corners=points[triangles]
        lo,hi=corners.min(axis=1),corners.max(axis=1)
        keep=np.ones(len(triangles),dtype=bool)
        for lower,upper in solid_cores:
            keep &= ~((lo>lower).all(axis=1)&(hi<upper).all(axis=1))
        groups[color]=triangles[keep].ravel().tolist()
    used=sorted({index for indices in groups.values() for index in indices})
    remap={old:new for new,old in enumerate(used)}
    vertices[:]=[vertices[index] for index in used]
    for color,indices in groups.items():
        groups[color]=[remap[index] for index in indices]
    solid_cores.clear()

def save(name):
    prune_enclosed_faces()
    data=bytearray(struct.pack('<II',0x45564831,len(groups)))
    for color in groups:
        data+=struct.pack('<3f',*((int(color[i:i+2],16)/255)**2.2 for i in (0,2,4)))
    data+=struct.pack('<I',len(vertices))
    for v in vertices:data+=struct.pack('<6f',*v)
    for indices in groups.values():
        data+=struct.pack('<I',len(indices))+struct.pack('<%dI'%len(indices),*indices)
    (OUT/(name+'.bytes')).write_bytes(gzip.compress(data,mtime=0))
    print(name,len(vertices),sum(map(len,groups.values()))//3)
    vertices.clear();groups.clear()

def plant(x,d,z,s=1):
    pot((x,d,z+.16*s),(.36*s,.36*s,.32*s),clay,1.22)
    pot((x,d,z+.31*s),(.46*s,.46*s,.07*s),honey)
    for i in range(7):
        a=i*2.4
        oval((x+.12*s*math.cos(a),d+.12*s*math.sin(a),z+(.48+.05*(i%3))*s),
             (.16*s,.10*s,.42*s),pine if i%2 else sage,tilt=.55,yaw=-a)

def books(x,d,z):
    for i,(w,h,c) in enumerate([(.09,.34,clay),(.11,.40,blue),(.09,.32,ivory),(.11,.37,sage)]):
        xx=x+i*.115
        box((xx,d,z+h/2),(w,.23,h),c,.009)
        box((xx,d-.119,z+h*.7),(w*.78,.009,.018),gold,.002)

def legs(w,d,h):
    for a in (-1,1):
        for b in (-1,1):box((a*w,b*d,h/2),(.105,.11,h),oak,.024,tilt=a*.055)

def frame(x,d,z,w,h):
    box((x,d,z),(w,.065,h),dark)
    box((x,d-.04,z),(w-.08,.025,h-.08),ivory)
def rug():
    for y,w,l,c in [(.004,2.5,1.62,oak),(.009,2.42,1.54,ivory),(.014,2.22,1.34,clay)]:
        box((0,-.65,y),(w,l,.005),c,.001)
    for x in [-.73,-.36,0,.36,.73]:
        box((x,-.65,.018),(.19,.19,.004),ivory,.001,yaw=.785)
    for x in [-1.29,1.29]:
        for i in range(12):box((x,-1.35+i*.126,.006),(.09,.034,.009),ivory,.002)

def room(style):
    wall=["f3e6cf","b9d4d4","e0e4c2","e6cfc4"][style]
    trim=[honey,"d3b697","b79c73","be9a7a"][style]
    box((0,0,-.17),(8.05,6.53,.31),dark,.055)
    # A narrow mortar/seam layer shows through gaps between boards and tiles.
    for row in range([12,7,4,9][style]):
        rows=[12,7,4,9][style]; depth=6.46/rows
        step=[2.1,1.15,2,1.55][style]; left=-4
        for j in range(10):
            right=min(4,left+(step*.53 if j==0 and row%2 and style!=2 else step))
            c=[["ca9c74","d1a67c","d9ae84"],["bd9f87","cdad8f","bba58e"],["c5b985","d2c999","b9b78b"],["dec3a4","c3a58c","d9b79a"]][style][(row+2*j)%3]
            box(((left+right)/2,-3.23+(row+.5)*depth,-.013),(right-left-.012,depth-.012,.024),c,.003)
            if style==3 and (row+j)%2==0 and right-left>.5:
                mid=(left+right)/2
                for dx in (-.088,.088):
                    box((mid+dx,-3.23+(row+.5)*depth,.0005),(.105,.105,.002),"bd9380",0,yaw=.785)
            if style==2:box((left+.045,-3.23+(row+.5)*depth,.0005),(.065,depth-.016,.003),pine,.001)
            if right==4:break
            left=right
    box((0,3.22,1.55),(8,.14,3.1),wall)
    for sign in (-1,1):
        box((sign*3.98,0,.72),(.14,6.46,1.44),wall)
        box((sign*3.98,0,1.45),(.19,6.46,.085),trim)
        box((sign*3.88,0,.10),(.10,6.45,.2),trim)
    box((0,3.12,.43),(7.92,.09,.86),trim)
    for i in range(21):box((-3.8+i*.38,3.06,.43),(.046,.035,.76),honey,.01)
    for z in (.12,.89,3.05):box((0,3.03,z),(7.98,.15,.10),oak)
    for sign in (-1,1):box((sign*3.84,3.06,1.55),(.15,.16,3.04),trim)
    if style==1:
        for z in (1.14,1.45,1.76,2.07,2.38,2.69):
            box((0,3.137,z),(7.65,.016,.019),ivory,.002)
    if style in (2,3):
        for i in range(19):
            for j in range(4):
                x=-3.6+i*.40;z=1.2+j*.48+(i%2)*.1
                if abs(x)>1.12:box((x,3.133,z),(.058,.015,.11),trim,.004,tilt=.53)
    # Deep central casement, blue glazing, divided lights and gathered drapes.
    box((0,3.04,1.99),(2.25,.13,1.57),dark,.045)
    box((0,2.96,1.99),(2.09,.05,1.43),"a8cbd0",.02)
    oval((.63,2.921,2.38),(.24,.020,.24),"f0dba2")
    for i in range(3):
        oval((-.62+i*.59,2.918-i*.012,1.77),(.75,.024,.36+(i%2)*.13),"aac0b4")
    box((0,2.872,1.52),(2.07,.025,.45),"c0d0b6",.008)
    for x in (-1.04,0,1.04):box((x,2.88,1.99),(.07,.08,1.50),ivory)
    for z in (1.25,2.12,2.73):box((0,2.87,z),(2.15,.10,.07),ivory)
    box((0,2.81,1.21),(2.49,.32,.11),oak)
    box((0,2.83,2.84),(2.75,.09,.08),dark)
    for sign in (-1,1):
        for i in range(4):
            x=sign*(.95+i*.082)
            oval((x,2.79-(i%2)*.04,2.06),(.19,.14,1.52),ivory if i%2 else "dfd1b4",tilt=sign*.09)
        box((sign*1.11,2.70,1.79),(.34,.06,.075),clay)
    plant(-.83,2.76,1.28,.52)
    rug();save('room_'+str(style))

for i in range(4):room(i)
legs(.56,.88,.32)
box((0,0,.32),(1.39,2.05,.24),oak,.07)
box((0,.92,.75),(1.38,.14,.98),honey,.065)
for x in (-.57,-.29,0,.29,.57):box((x,.83,.88),(.13,.045,.55),oak)
box((0,0,.53),(1.34,1.96,.28),ivory,.10)
oval((0,.56,.72),(1.11,.51,.24),"fff3dd")
box((0,-.30,.72),(1.38,1.19,.22),sage,.085)
for i in range(5):
    for j in range(3):
        box(((i-2)*.23,-.68+j*.29,.836),(.115,.115,.012),ivory if (i+j)%2 else pine,.004,yaw=.785)
box((0,.16,.83),(1.35,.18,.055),pine);save('bed')
legs(.28,.27,.47);box((0,0,.49),(.75,.76,.13),honey,.06)
box((0,-.03,.57),(.66,.60,.12),sage,.05)
for x in (-.29,-.1,.1,.29):box((x,.31,.82),(.07,.09,.64),oak,.02)
box((0,.31,1.10),(.75,.14,.18),honey,.06);save('chair')
legs(.59,.36,.78);box((0,0,.72),(1.31,.83,.23),oak)
box((0,0,.89),(1.54,1.03,.16),honey,.065)
box((.16,0,.979),(.35,1,.012),ivory,.002)
pot((.22,.14,1.034),(.25,.25,.10),clay,1.3);pot((-.28,-.08,.994),(.30,.30,.035),ivory)
save('table')
legs(.79,.33,.23);box((0,0,.37),(1.96,.98,.36),pine,.12)
box((0,.36,.77),(1.85,.28,.81),sage,.12)
for sign in (-1,1):
    box((sign*.87,0,.59),(.27,.96,.53),sage,.10)
    box((sign*.40,-.07,.60),(.78,.71,.20),"bec9ab",.08)
    box((sign*.52,.17,.87),(.42,.19,.42),clay if sign<0 else ivory,.08,tilt=sign*.19)
save('sofa')
def cabinet(w,h):
    box((0,0,h/2),(w,.64,h),oak,.045)
    for k in (-1,1):
        box((k*w*.24,-.32,h*.50),(w*.455,.055,h*.82),honey,.03)
        pot((k*.09,-.37,h*.60),(.065,.065,.065),gold)
    box((0,0,h),(w+.04,.69,.09),dark)
cabinet(1.45,.67)
for x in (-.69,.69):box((x,.025,1.33),(.09,.62,1.29),honey)
for z in (.75,1.28,1.93):box((0,.03,z),(1.48,.65,.10),oak)
books(-.55,-.03,.81);books(-.20,.03,1.34);plant(.43,.03,.8,.67);save('shelf')
pot((0,0,.07),(.54,.54,.14),dark);pot((0,0,.79),(.08,.08,1.46),honey)
pot((0,0,1.61),(.58,.58,.40),ivory,.58);pot((0,0,1.415),(.58,.58,.04),gold);save('lamp')
cabinet(1.48,.86)
# Cast iron range, enamel sink with a recessed dark basin and brass mixer.
box((-.38,0,.93),(.70,.61,.055),dark)
pot((-.38,.02,1.04),(.34,.34,.18),clay);pot((-.38,.02,1.145),(.35,.35,.04),ivory)
box((.38,0,.93),(.62,.52,.07),ivory);box((.38,0,.966),(.47,.36,.018),blue)
pot((.61,.20,1.08),(.05,.05,.29),gold);box((.54,.20,1.22),(.18,.05,.05),gold)
box((-.38,-.36,.48),(.51,.035,.37),dark);box((-.38,-.386,.50),(.36,.018,.22),"837c72")
save('range')
cabinet(.95,1.48);box((0,0,1.57),(.99,.67,.13),honey,.05);save('wardrobe')
box((0,0,.25),(1.02,.56,.46),oak,.045);box((0,0,.53),(1.04,.58,.18),honey,.075)
for x in (-.34,.34):box((x,-.005,.53),(.085,.59,.19),dark,.025)
box((0,-.30,.42),(.12,.04,.14),gold);save('trunk')

# Wall collections are independent of the saved floor plan. The furniture
# below them remains movable and the doorway remains free.
for theme in ("coast","garden","joiner","kitchen","study","hearth"):
    box((2.50,2.99,2.13),(1.76,.30,.085),oak)
    for x in (1.90,3.08):box((x,3.00,2.01),(.08,.22,.24),honey)
    frame(-2.50,3.05,2.02,1.62,1.12)
    if theme=="coast":
        oval((-2.48,2.97,2.05),(.77,.065,.31),blue)
        box((-2.96,2.975,2.04),(.24,.045,.24),pine,tilt=.78)
        oval((-2.23,2.925,2.09),(.05,.025,.05),dark)
        for i,c in enumerate((clay,blue,ivory)):
            oval((2+i*.40,2.92,2.36),(.20,.16,.37),c)
            pot((2+i*.40,2.92,2.56),(.045,.045,.10),oak)
    elif theme=="garden":
        for i in range(5):
            x=-3+i*.25
            box((x,2.978,1.97),(.022,.018,.52),pine,tilt=.08)
            for j in range(3):oval((x+(-1)**j*.06,2.95,1.80+.12*j),(.09,.035,.16),sage,tilt=(-1)**j*.6)
            oval((x,2.95,2.24),(.16,.035,.14),clay if i%2 else gold)
        for i in range(3):plant(1.94+i*.56,2.91,2.18,.67+i*.12)
        for j in range(4):
            pot((3.06,2.91,2.25+.059*j),(.37+.02*j,.37+.02*j,.042),honey if j%2 else oak)
    elif theme=="joiner":
        for i in range(3):
            x=-2.97+i*.46
            box((x,2.96,1.97),(.07,.07,.54),oak,tilt=.12)
            box((x+.026,2.94,2.21),(.29 if i==0 else .13,.09,.15+i*.045),dark)
        for i in range(4):box((2.2,2.92,2.2+i*.065),(.71-i*.05,.21,.06),honey if i%2 else oak)
        pot((2.92,2.96,2.33),(.22,.22,.30),pine)
        for i in range(3):box((2.84+i*.065,2.95,2.56),(.035,.035,.30),honey,tilt=(i-1)*.18)
    elif theme=="kitchen":
        for i in range(3):
            x=-2.96+i*.46
            box((x,2.96,2.14),(.05,.045,.37),oak)
            oval((x,2.94,1.89),(.23,.06,.25),clay if i==0 else dark)
        for i in range(4):pot((2.07,2.90,2.20+i*.045),(.42,.38,.05),ivory,1.1)
        for i in range(2):
            pot((2.64+i*.31,2.94,2.32),(.23,.23,.29),sage if i==0 else clay)
            pot((2.64+i*.31,2.94,2.48),(.24,.24,.05),oak)
    elif theme=="study":
        for i in range(3):
            x=-2.98+i*.47
            for sign in (-1,1):
                oval((x+sign*.08,2.96,2.08),(.17,.035,.24),[blue,gold,clay][i],tilt=sign*.62)
                oval((x+sign*.065,2.96,1.94),(.11,.035,.14),sage)
            box((x,2.93,2.01),(.026,.025,.23),dark)
        books(1.84,2.92,2.18);books(2.4,2.92,2.18);plant(3.03,2.94,2.18,.56)
    else:
        oval((-2.83,2.969,2.23),(.23,.04,.23),gold)
        for i in range(3):
            x=-2.78+i*.32
            box((x,2.96,1.93),(.065,.04,.39),oak)
            oval((x,2.94,2.08),(.31,.05,.37),sage if i%2 else pine)
        books(1.86,2.94,2.18);plant(2.97,2.94,2.18,.70)
        pot((2.53,2.94,2.29),(.16,.16,.24),ivory)
        oval((2.53,2.94,2.45),(.045,.04,.085),gold)
    save('wall_'+theme)
