"""New Evergrove biomes: Blender-generated low-poly trees and props."""
from pathlib import Path
import math, random
src=Path("tools/blender_farm.py").read_text()
exec(src.split("def leaf(")[0])
OUT=Path("Assets/Resources/BeyondArt");OUT.mkdir(parents=True,exist_ok=True)
clear()
# Curved, layered leaf fans, not spherical foliage clumps. One combined mesh per model.
def leaf_fan(center,length,width,angle,tilt,col):
    x,y,z=center;dx,dy=math.cos(angle),math.sin(angle);px,py=-dy,dx
    v=[(x,y,z),(x+dx*length*.42+px*width,y+dy*length*.42+py*width,z+tilt*.42),
       (x+dx*length,y+dy*length,z+tilt),(x+dx*length*.42-px*width,y+dy*length*.42-py*width,z+tilt*.42),
       (x+dx*length*.45,y+dy*length*.45,z+tilt*.45+width*.29)]
    m=bpy.data.meshes.new("Leaf");m.from_pydata(v,[],[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(4,1,0),(4,2,1),(4,3,2),(4,0,3)]);m.update()
    o=bpy.data.objects.new("Leaf",m);bpy.context.collection.objects.link(o);finish(o,col)
def tree(name,h,seed,kind,pal,bark):
    rng=random.Random(seed);lean=.20 if kind=="birch" else .52 if kind=="swamp" else .10
    r=h*(.052 if kind=="birch" else .075)
    points=[(0,0,0),(0,0,h*.25),(lean*.5,.10,h*.52),(lean,0,h*.79),(lean*.8,0,h*.92)]
    for i in range(4):stem(points[i],points[i+1],r*(1-i*.23),r*(.77-i*.21),bark)
    for j in range(6):
        a=j*math.tau/6;stem((0,0,h*.12),(math.cos(a)*r*2.8,math.sin(a)*r*2.8,.025),r*.55,r*.10,bark)
    branches=5
    for j in range(branches):
        a=j*math.tau/branches+.4;spread=h*(.21 if kind=="birch" else .28)
        end=(lean+math.cos(a)*spread,math.sin(a)*spread,h*(.70+.06*(j%2)))
        stem(points[2],end,r*.50,r*.12,bark)
        for k in range(6):
            ring=k/5;radius=spread*(.75*math.sin(math.pi*(ring*.86+.09))+.16)
            for m in range(10):
                t=m*math.tau/10+k*.28;cx=end[0]+math.cos(t)*radius*.52;cy=end[1]+math.sin(t)*radius*.52;cz=end[2]+h*(ring-.5)*.24
                leaf_fan((cx,cy,cz),spread*(.62+rng.random()*.15),spread*.21,t+rng.uniform(-.2,.2),(-h*.12 if kind=="swamp" else h*.03),pal[(k+m)%3])
        if kind=="swamp":
            for m in range(8):
                a2=m*math.tau/8;px=end[0]+math.cos(a2)*spread*.6;py=end[1]+math.sin(a2)*spread*.6
                for k in range(4):leaf_fan((px,py,end[2]-.14-k*h*.055),spread*.30,spread*.10,a2,-h*.11,pal[k%3])
    export(name)
tree("isle_golden_oak",3.8,31,"oak",("a9552d","d38b31","ebba55"),"8b5f41")
tree("isle_golden_birch",4.4,32,"birch",("b47b2e","d9a83c","f2cf6a"),"c8b6a0")
tree("isle_swamp_willow",4.3,33,"swamp",("355f43","5d8f56","87ad69"),"82634b")
tree("isle_swamp_twisted",3.6,34,"swamp",("335c4a","4e7d56","739c66"),"665440")
def shrub(name,pal):
    for j in range(8):
        a=j*math.tau/8;stem((0,0,0),(math.cos(a)*.22,math.sin(a)*.22,.28),.018,.008,"866448")
        for k in range(5):leaf_fan((math.cos(a)*.12,math.sin(a)*.12,.09+k*.055),.32,.11,a+k*.25,.07,pal[k%3])
    export(name)
shrub("isle_autumn_shrub",("b96d34","d59445","d9b35f"))
shrub("isle_swamp_fern",("426d48","648c56","85a969"))
for x,y,h in [(-.13,.03,.22),(.10,-.10,.15),(.14,.13,.29)]:
    stem((x,y,0),(x,y,h),.035,.028,"e5d2b1")
    ell((x,y,h),(.12,.11,.06),"bc603c")
    ell((x-.035,y-.035,h+.045),(.02,.025,.012),"f1ddc6")
export("isle_mushroom_cluster")
for j in range(19):
    a=j*2.4;r=.035*j
    leaf_fan((math.cos(a)*r*.35,math.sin(a)*r*.35,.022+j*.002),.19,.07,a,.013,("b76531","d89138","dabb5b")[j%3])
export("isle_leaf_pile")
def rock(name,moss):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(0,0,.21));o=bpy.context.object;o.scale=(.44,.32,.29);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,"75746b")
    for i in range(7):
        a=i*2.4;ell((math.cos(a)*.23,math.sin(a)*.16,.37),(.14,.10,.045),moss[i%len(moss)])
    export(name)
rock("isle_autumn_rock",("b87c39","c7a455"))
rock("isle_swamp_moss",("55794b","71935c","879e61"))
for j in range(10):
    a=j*2.4;x=math.cos(a)*.16;y=math.sin(a)*.16;h=.44+(j%4)*.08
    stem((x,y,0),(x+.055,y,h),.012,.009,"698b52")
    leaf_fan((x,y,.14),.38,.035,a,.27,"7da063")
    if j%3==0:stem((x+.055,y,h-.05),(x+.055,y,h+.11),.032,.028,"93633f")
export("isle_swamp_reeds")
stem((-.53,0,.13),(.53,0,.13),.19,.16,"73583f")
for j in range(4):ell((-.31+j*.19,0,.29),(.14,.13,.04),"75915a")
export("isle_swamp_log")
# Open notch in a lily pad, a small cream blossom.
verts=[(0,0,.018)];faces=[]
for j in range(25):
    a=.28+j*(math.tau-.56)/24;verts.append((.31*math.cos(a),.27*math.sin(a),.025))
for j in range(1,25):faces.append((0,j,j+1));faces.append((0,j+1,j))
m=bpy.data.meshes.new("Lily pad");m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new("Lily pad",m);bpy.context.collection.objects.link(o);finish(o,"658f4f")
for j in range(7):
    a=j*math.tau/7;ell((-.065+.065*math.cos(a),.04+.065*math.sin(a),.085),(.060,.031,.027),"f6e8ce",(0,0,a))
ell((-.065,.04,.10),(.035,.035,.025),"e6bc5d")
export("isle_lily_pad")
