"""Rebuild mangroves using Evergrove's existing layered-leaf sculpt library.
Original and two reduced levels retain matching materials, roots and vine silhouettes."""
from pathlib import Path
import math, random
src=Path("tools/blender_layered_trees.py").read_text().split("for i,(name,kind,h) in enumerate([")[0]
# Change tessellation, not crown positions. The same seed produces matching LODs.
src=src.replace("rows=9;cols=5","rows=LEAF_ROWS;cols=LEAF_COLS")
exec(compile(src,"layered_tree_library.py","exec"),globals())
ROOT=Path("Assets/Resources")
def vine(b,points,radii,color,seed,n):
    # Generate a curved tube with its own foliage material to sway gently.
    helper=Builder();helper.tube(points,radii,color,seed,n)
    v,f,u=helper.groups["FWood_"+color]
    b.add("FVine_"+color,v,f,u)
def mangrove(name,h,seed,style,level):
    global OUT,LEAF_ROWS,LEAF_COLS
    LEAF_ROWS,LEAF_COLS={None:(9,5),"medium":(6,4),"far":(4,3)}[level]
    OUT=ROOT/"TreeArt" if level is None else ROOT/"TreeLOD"/level
    OUT.mkdir(parents=True,exist_ok=True)
    rng=random.Random(seed);b=Builder()
    bark=("725740","624936","80654d")[style];pal=(("275d47","407c53","6da65f"),("2d6048","4c8150","78aa65"),("315f49","4b885e","7cb16b"))[style]
    r=h*(.073,.092,.066)[style];lean=h*(.06,.14,-.09)[style]
    trunk=[(0,0,0),(0,0,h*.11),(lean*.30,-h*.025,h*.33),(lean*.85,h*.025,h*.58),(lean,0,h*.87)]
    b.tube(trunk,[r*1.34,r*.95,r*.79,r*.51,r*.14],bark,seed,20)
    # Arching prop roots originate visibly above the ground.
    for j in range(7):
        a=j*TAU/7+rng.uniform(-.12,.12);x,y=math.cos(a),math.sin(a);reach=r*rng.uniform(2.7,3.6)
        b.tube([(x*r*.35,y*r*.35,h*.23),(x*r*1.10,y*r*1.10,h*.155),(x*reach*.75,y*reach*.75,h*.055),(x*reach,y*reach,.018)],
               [r*.40,r*.30,r*.16,r*.045],bark,j,12)
    spread=h*(.17,.24,.19)[style];branches=3
    centers=[]
    for j in range(branches):
        a=j*TAU/branches+.5+rng.uniform(-.18,.18)
        p=Vector((lean+spread*math.cos(a),spread*math.sin(a),h*(.67+.045*(j%2))))
        b.tube([(lean*.30,0,h*.39),(p.x*.59,p.y*.59,h*.57),p],[r*.53,r*.31,r*.08],bark,j,12)
        rx=h*(.225,.25,.205)[style];rz=h*(.17,.145,.205)[style]
        crown(b,p,rx,rx*.91,rz,pal,rng,1,1.10)
        centers.append((p,rx,rz))
    crown(b,(lean,0,h*.85),h*.205,h*.19,h*.145,pal,rng,1,1.05)
    # Distinct cascades of living vines with tapered cords and alternating small leaves.
    for j,(p,rx,rz) in enumerate(centers):
        for k in range((4,5,6)[style]):
            a=(k+.35*j)*TAU/(4,5,6)[style];x,y=math.cos(a),math.sin(a)
            start=p+Vector((rx*.77*x,rx*.72*y,-rz*.23))
            length=h*rng.uniform(.22,.38)
            phase=rng.uniform(0,TAU);bend=h*rng.uniform(.018,.04)
            def curve(t):
                return start+Vector((bend*math.sin(phase+t*5)*t,bend*math.cos(phase+t*4)*t,-length*t))
            pts=[curve(i/8) for i in range(9)]
            vine(b,pts,[max(.003,h*.0055*(1-i/9)) for i in range(9)],"547447",k,8)
            for q in range(5):
                t=.10+.15*q;side=-1 if q%2 else 1
                d=Vector((x*.28-y*side*.9,y*.28+x*side*.9,-.60))
                b.leaf(curve(t),d,h*.022,h*.072,pal[(q+k)%3],.12,0)
    b.export(name)
for style,(name,h,seed) in enumerate((("isle_swamp_willow",4.3,33),("isle_swamp_twisted",3.6,34),("isle_swamp_mangrove",4.0,35))):
    for level in (None,"medium","far"):mangrove(name,h,seed,style,level)
