# 段々の島（site_island.fbx）を作る。座標は Blender（x=右、y=奥、z=上）で、敷地 ×1.5 に広げたあとの位置。
# 使い方: python3 build_island.py   （bpy 5.x）
import bpy, bmesh, math, random, os
from mathutils import Vector, noise
from mathutils.geometry import tessellate_polygon
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'site_island.fbx')
for o in list(bpy.data.objects): bpy.data.objects.remove(o,do_unlink=True)
R=random.Random(20261224)
SEA=-30.0
COL=dict(isl_grass=(.47,.70,.27),isl_grass2=(.55,.76,.32),isl_lip=(.36,.58,.22),isl_rock=(.86,.84,.80),isl_rock2=(.76,.75,.74),
 isl_pave=(.90,.83,.70),isl_pave2=(.80,.71,.57),isl_water=(.38,.78,.84),isl_foam=(.93,.98,.98),isl_shallow=(.30,.70,.76),
 isl_trunk=(.45,.31,.22),isl_leaf=(.20,.50,.27),isl_leaf2=(.36,.62,.24),isl_leaf3=(.13,.40,.28),isl_stone=(.70,.70,.70),
 isl_wood=(.62,.44,.28),isl_flower=(.98,.80,.28),isl_flower2=(.95,.52,.55),
 isl_club1=(.13,.33,.78),isl_club2=(.96,.96,.96),isl_pole=(.24,.29,.33),isl_lamp=(1.0,.93,.70),isl_ballw=(.97,.97,.97),isl_ballb=(.13,.14,.17),
 isl_lot=(.82,.81,.78),isl_lot2=(.77,.76,.74),isl_curb=(.66,.65,.64),isl_turf=(.27,.62,.34),isl_turf2=(.20,.50,.28),
 isl_blue=(.24,.50,.74),isl_blue2=(.17,.38,.60),isl_track=(.80,.40,.31),isl_orange=(.97,.49,.18))
def lin(c): return tuple((v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4) for v in c)
M={}
for k,c in COL.items():
    m=bpy.data.materials.new(k); m.use_nodes=True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*lin(c),1); m.diffuse_color=(*lin(c),1); M[k]=m
class Mesh:
    def __init__(s,name): s.name=name; s.v=[]; s.f=[]; s.m=[]; s.mats=[]
    def mi(s,k):
        if k not in s.mats: s.mats.append(k)
        return s.mats.index(k)
    def face(s,pts,k):
        i=len(s.v); s.v+= [tuple(p) for p in pts]; s.f.append(tuple(range(i,i+len(pts)))); s.m.append(s.mi(k))
    def done(s):
        me=bpy.data.meshes.new(s.name); me.from_pydata(s.v,[],s.f)
        for k in s.mats: me.materials.append(M[k])
        me.polygons.foreach_set('material_index',s.m); me.update()
        o=bpy.data.objects.new(s.name,me); bpy.context.scene.collection.objects.link(o); return o
land=Mesh('isl_land'); green=Mesh('isl_trees'); deco=Mesh('isl_deco'); town=Mesh('isl_town')
def area(p): return sum(p[i][0]*p[(i+1)%len(p)][1]-p[(i+1)%len(p)][0]*p[i][1] for i in range(len(p)))/2
def ccw(p): return p if area(p)>0 else p[::-1]
def subdiv(poly,step,jit):
    out=[]; poly=ccw(poly)
    for i,a in enumerate(poly):
        b=poly[(i+1)%len(poly)]; L=math.dist(a,b); n=max(1,round(L/step)); nx,ny=(b[1]-a[1])/L,-(b[0]-a[0])/L
        for k in range(n):
            t=k/n; j=R.uniform(-jit,jit); out.append((a[0]+(b[0]-a[0])*t+nx*j,a[1]+(b[1]-a[1])*t+ny*j))
    return out
def offset(p,d):
    n=len(p); out=[]
    for i in range(n):
        a,b,c=p[i-1],p[i],p[(i+1)%n]; tx,ty=c[0]-a[0],c[1]-a[1]; L=math.hypot(tx,ty) or 1
        out.append((b[0]+ty/L*d,b[1]-tx/L*d))
    return out
def flat(m,p,z,k):
    p=ccw(p); vs=[Vector((x,y,0)) for x,y in p]
    for t in tessellate_polygon([vs]):
        q=[(p[i][0],p[i][1],z) for i in t]
        if area([(a[0],a[1]) for a in q])<0: q=q[::-1]
        m.face(q,k)
def terrace(poly,top,base,step=7,jit=1.1,bulge=.10):
    p=subdiv(poly,step,jit); n=len(p); H=top-base
    flat(land,p,top,'isl_grass')
    lip=offset(p,.35); lipb=offset(p,.15); lz=top-min(1.3,H*.22)
    rows=[(lip,[top-.02]*n)]
    lows=[lz-R.uniform(0,.9)*min(1,H/9) for _ in range(n)]
    for i in range(n):
        j=(i+1)%n
        land.face([(*p[i],top),(*lip[i],top-.25),(*lip[j],top-.25),(*p[j],top)],'isl_lip')
        land.face([(*lip[i],top-.25),(*lipb[i],lows[i]),(*lipb[j],lows[j]),(*lip[j],top-.25)],'isl_lip')
    # 岩の面：段ごとに出っ張りを変えた大きな面
    lv=[1.0] if H<10 else ([.45,1.0] if H<20 else [.3,.65,1.0])
    prev=[(*offset(p,-.2)[i],lows[i]+.3) for i in range(n)]
    for li,f in enumerate(lv):
        z=top-H*f; o=offset(p,H*f*bulge); cur=[]
        for i in range(n):
            j=R.uniform(-.9,.9); q=offset(p,H*f*bulge+j)[i]
            cur.append((q[0],q[1],z+(R.uniform(-1.6,1.6) if f<1 else -.3)))
        for i in range(n):
            j=(i+1)%n; k='isl_rock2' if R.random()<.28 else 'isl_rock'
            a,b,c,d=prev[i],cur[i],cur[j],prev[j]
            if R.random()<.5: land.face([a,b,c],k); land.face([a,c,d],k)
            else: land.face([a,b,d],k); land.face([b,c,d],k)
        prev=cur
    return p
MAIN=[(-128,-13),(-128,27),(-124,40),(-121,75),(-106,108),(-60,124),(0,129),(60,125),(98,108),(107,70),(99,22),(103,-28),(98,-62),(60,-67),(20,-64),(8,-58),(-3,-33),(-10,-13)]
PRACT=[(-113,-52),(-110,-6),(3,-6),(5,-48),(-8,-55),(-60,-57),(-104,-55)]
TRAIN=[(-122,30),(-53,30),(-51,44),(-50,76),(-117,76)]
B1=[(-117,80),(-62,80),(-50,71),(1,71),(8,77),(16,85),(50,87),(84,86),(93,78),(102,88),(95,106),(60,122),(0,126),(-60,121),(-103,106)]
B2=[(-94,98),(-34,93),(6,96),(50,103),(82,102),(58,119),(0,123),(-56,118)]
B3=[(-76,107),(-30,104),(-14,111),(-28,119),(-60,115)]
Z_MAIN,Z_PR,Z_TR,Z1,Z2,Z3=-.15,-9.15,6.85,12,23,33
main=terrace(MAIN,Z_MAIN,SEA); pr=terrace(PRACT,Z_PR,SEA)
terrace(TRAIN,Z_TR,Z_MAIN,6,.7); terrace(B1,Z1,Z_MAIN); terrace(B2,Z2,Z1); terrace(B3,Z3,Z2)
ISLET=[(-150,-8),(-150,16),(-160,24),(-176,18),(-180,2),(-170,-12)]
islet=terrace(ISLET,Z_MAIN,SEA,6)
# 海の浅瀬
for q in (MAIN,PRACT,ISLET):
    flat(land,offset(subdiv(q,14,1.5),11.5),SEA+.05,'isl_shallow')
    flat(land,offset(subdiv(q,9,1.2),4.4),SEA+.15,'isl_foam')
# 草の色むら
def inpoly(x,y,p):
    c=False
    for i in range(len(p)):
        a,b=p[i],p[i-1]
        if (a[1]>y)!=(b[1]>y) and x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1])+a[0]: c=not c
    return c
def lerp(xs,ys,x):
    if x<=xs[0]: return ys[0]
    for i in range(1,len(xs)):
        if x<=xs[i]: return ys[i-1]+(ys[i]-ys[i-1])*(x-xs[i-1])/(xs[i]-xs[i-1])
    return ys[-1]
# ---- 歩ける所（Main3DLoadTest の WalkTop / WalkBottom と同じ値） ----
TX,TY=[-124,-58,-48,10,18,86],[18,18,42,42,20,20]
BX,BY=[-124,-6,14,86],[-9,-9,-53,-53]
def walk(x,y,m=0): return -124-m<=x<=86+m and lerp(BX,BY,x)-m<=y<=lerp(TX,TY,x)+m
def smooth(p,n=2):
    for _ in range(n):
        q=[]
        for i in range(len(p)):
            a,b=p[i],p[(i+1)%len(p)]; L=math.dist(a,b); t=min(.25,4/L)
            q+=[(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t),(b[0]-(b[0]-a[0])*t,b[1]-(b[1]-a[1])*t)]
        p=q
    return p
W=[(-129,-10.5),(-6.5,-10.5),(13,-55.5),(89,-55.5),(89,22),(19,22),(11.5,44),(-8,44),(-8,49),(-30,49),(-30,44),(-49.5,44),(-59,20),(-129,20)]
def grow(p,d):
    p=ccw(p); n=len(p); out=[]
    for i in range(n):
        a,b,c=[Vector(q) for q in (p[i-1],p[i],p[(i+1)%n])]; u=(b-a).normalized(); v=(c-b).normalized()
        n1=Vector((u.y,-u.x)); n2=Vector((v.y,-v.x)); h=(n1+n2); h=h/h.length_squared*2 if h.length>.1 else n1
        out.append((b.x+h.x*d,b.y+h.y*d))
    return out
flat(land,smooth(grow(W,1.2)),-.06,'isl_pave2'); flat(land,smooth(W),0.0,'isl_pave')
for cx,cy,r in ((-19,14,15),(50,-18,17)):     # 広場の丸い模様
    ring=lambda rr:[(cx+rr*math.cos(a*math.tau/28),cy+rr*math.sin(a*math.tau/28)) for a in range(28)]
    flat(land,ring(r),.035,'isl_pave2'); flat(land,ring(r-1),.07,'isl_pave'); flat(land,ring(r*.42),.105,'isl_pave2'); flat(land,ring(r*.42-.8),.14,'isl_pave')
FOOT=[(-90,40,-51,69,Z_TR),(-34,46,-4,63,Z_MAIN),(17,22,83,81,Z_MAIN),(-97,-49,-12,-17,Z_PR),(-76,20,-64,34,Z_TR),(-110,-28,-99,-10,Z_PR)]   # 段階3の建物の足もと
def busy(x,y,m): return walk(x,y,m) or any(a-m<x<c+m and b-m<y<d+m for a,b,c,d,_ in FOOT)
LV=[(subdiv(B3,99,0),Z3),(subdiv(B2,99,0),Z2),(subdiv(B1,99,0),Z1),(subdiv(TRAIN,99,0),Z_TR),(subdiv(MAIN,99,0),Z_MAIN),(subdiv(ISLET,99,0),Z_MAIN),(subdiv(PRACT,99,0),Z_PR)]
def edge(x,y,p):
    return min(((Vector((x,y))-Vector(a)-(Vector(b)-Vector(a))*max(0,min(1,(Vector((x,y))-Vector(a)).dot(Vector(b)-Vector(a))/(Vector(b)-Vector(a)).length_squared))).length) for a,b in zip(p,p[1:]+p[:1]))
def ground(x,y,m):
    """その場所の段の高さ。段のふちから m 以内なら None"""
    for p,z in LV:
        inside=inpoly(x,y,p); e=edge(x,y,p)
        if inside: return z if e>=m else None
        if e<m*.6+1: return None
    return None
for _ in range(900):
    x,y=R.uniform(-125,105),R.uniform(-64,124); r=R.uniform(2.5,6)
    z=ground(x,y,r+1.5)
    if z is None or busy(x,y,r+1): continue
    a0=R.random()*6; flat(land,[(x+r*R.uniform(.7,1)*math.cos(a0+a*math.tau/7),y+r*R.uniform(.7,1)*math.sin(a0+a*math.tau/7)) for a in range(7)],z+.04,'isl_grass2')
    if _>420: break
# 池と滝（クラブハウスとスタジアムの間）
POND=[(1,51),(8,49),(14,53),(15,62),(12,70),(3,70),(-1,64)]
flat(land,smooth(grow(POND,1.0),1),-.10,'isl_stone'); flat(land,smooth(POND,1),-.04,'isl_water')
fx0,fx1=3.6,9.4
flat(land,[(fx0+1,94),(fx1-1,95),(fx1,80),(fx1,75.4),(fx0,72.5),(fx0,80)],Z1+.08,'isl_water')
land.face([(fx0,72.0,Z1+.1),(fx0-.3,70.2,Z1-1),(fx1+.3,71.6,Z1-1),(fx1,74.6,Z1+.1)],'isl_foam')
land.face([(fx0-.3,70.2,Z1-1),(fx0-.6,68.6,0),(fx1+.6,69.6,0),(fx1+.3,71.6,Z1-1)],'isl_water')
for k in (.25,.62): 
    xa=fx0+(fx1-fx0)*k; land.face([(xa,69.9+k,Z1-1.2),(xa-.2,68.2+k,0),(xa+.7,68.3+k,0),(xa+.5,70.0+k,Z1-1.2)],'isl_foam')
flat(land,[(fx0-1.5,68.8),(fx1+1.2,69.9),(fx1+1.4,67),(6.5,65.6),(fx0-1.6,66.6)],.02,'isl_foam')
# ---- 小物 ----
def box(m,x,y,z,w,d,h,k,rot=0):
    c,s=math.cos(rot),math.sin(rot); P=[(x+a*w/2*c-b*d/2*s,y+a*w/2*s+b*d/2*c) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]
    m.face([(*p,z+h) for p in P],k)
    for i in range(4): j=(i+1)%4; m.face([(*P[i],z),(*P[j],z),(*P[j],z+h),(*P[i],z+h)],k)
def cone(m,x,y,z,r0,r1,h,n,k,a0=0):
    A=[(x+r0*math.cos(a0+i*math.tau/n),y+r0*math.sin(a0+i*math.tau/n),z) for i in range(n)]
    if r1<.01:
        for i in range(n): m.face([A[i],A[(i+1)%n],(x,y,z+h)],k)
    else:
        B=[(x+r1*math.cos(a0+i*math.tau/n),y+r1*math.sin(a0+i*math.tau/n),z+h) for i in range(n)]
        for i in range(n): j=(i+1)%n; m.face([A[i],A[j],B[j],B[i]],k)
        m.face(B,k)
    m.face(A[::-1],k)
def blob(m,x,y,z,r,h,k,sub=1):
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=sub,radius=1); a=R.random()*6
    for v in bm.verts:
        s=R.uniform(.86,1.1); v.co=Vector((v.co.x*r*s,v.co.y*r*s,v.co.z*h*s))
    for f in bm.faces: m.face([(x+v.co.x*math.cos(a)-v.co.y*math.sin(a),y+v.co.x*math.sin(a)+v.co.y*math.cos(a),z+v.co.z) for v in f.verts],k)
    bm.free()
def pine(x,y,z,s):
    k=R.choice(['isl_leaf','isl_leaf3']); a=R.random(); cone(green,x,y,z-.3,.38*s,.3*s,1.9*s,5,'isl_trunk')
    for r,b,h in((2.1,1.3,3.0),(1.65,3.1,2.7),(1.1,4.8,2.6)): cone(green,x,y,z+b*s,r*s,0,h*s,7,k,a); a+=.4
def round_tree(x,y,z,s):
    k=R.choice(['isl_leaf','isl_leaf2','isl_leaf2']); cone(green,x,y,z-.3,.42*s,.3*s,2.4*s,5,'isl_trunk')
    blob(green,x,y,z+3.5*s,2.1*s,1.7*s,k,2 if s>1.5 else 1); 
    if s>1: blob(green,x+1.3*s,y-.3*s,z+2.9*s,1.2*s,1.0*s,k)
placed=[]
# ---- サッカーの街の飾りの場所（どれも歩ける所の外。木や茂みはここをよける） ----
LAMPS=[(x,20.9,1) for x in(-116,-94,-60.5)]+[(-50.5,43.5,1),(9.5,45.2,1)]+[(17,24.2,1),(78.5,23.1,1)]   # スタジアムの正面は、両わきに街灯と旗を 1 本ずつだけ（建物の前には置かない）
LAMPS+=[(x,-11.6,0) for x in(-116,-92,-68,-44,-20)]+[(0,-31,0)]+[(x,-55.9,0) for x in(16,40,64,88)]+[(89,y,0) for y in(-36,-14,8)]
BENCH=[(x,21.4,0) for x in(-105,-84)]+[(-43,45.0,0),(4,45.0,0)]
BENCH+=[(x,-11.3,math.pi) for x in(-80,-56,-32)]+[(x,-55.9,math.pi) for x in(28,52,76)]+[(89.2,-25,-math.pi/2),(89.2,-3,-math.pi/2)]
FLAGS=[(21,24.0,0),(83,24.0,0),(-36.8,46,0),(-1.6,46,1),(-110,21.6,0),(-99.5,21.6,1),(-89,21.6,0),(-78.5,21.6,1)]
BALL=(14.6,42.5); STALL=[(94,-45),(94,-19)]
for x,y,_ in LAMPS+BENCH+FLAGS: placed.append((x,y,1.9))
placed+=[(*BALL,4.2)]+[(x,y,4.6) for x,y in STALL]
def ok(x,y,d): return all((x-a)**2+(y-b)**2>(d+e)**2 for a,b,e in placed)
def scatter(n,smin,smax,cond,kinds,m=2.6):
    c=0
    for _ in range(9000):
        if c>=n: break
        x,y=R.uniform(-178,105),R.uniform(-64,124); s=R.uniform(smin,smax)
        z=ground(x,y,m)
        if z is None or not cond(x,y,z) or busy(x,y,2.4*s+.6) or not ok(x,y,1.55*s) or inpoly(x,y,grow(POND,3)) or (y>68 and 0<x<13): continue
        R.choice(kinds)(x,y,z,s); placed.append((x,y,1.55*s)); c+=1
    return c
scatter(38,1.4,2.3,lambda x,y,z:z>=Z2,[pine,pine,round_tree])
scatter(34,1.2,2.1,lambda x,y,z:z==Z1,[pine,pine,round_tree])
scatter(14,1.0,1.5,lambda x,y,z:z==Z_TR,[pine,round_tree])
scatter(10,1.0,1.5,lambda x,y,z:x<-150,[pine,round_tree],1.8)
scatter(22,1.0,1.5,lambda x,y,z:z==Z_MAIN and y>18,[round_tree,pine])
scatter(12,.7,1.0,lambda x,y,z:z==Z_MAIN and x>86,[round_tree],1.8)
scatter(9,.6,.9,lambda x,y,z:z==Z_MAIN and y<-55,[round_tree],1.6)
scatter(8,.7,1.0,lambda x,y,z:z==Z_PR,[round_tree],1.8)
# 茂み・岩・花
c=0
for _ in range(6000):
    x,y=R.uniform(-126,104),R.uniform(-64,122); z=ground(x,y,1.3)
    if z is None or busy(x,y,3.0) or not ok(x,y,1.2) or inpoly(x,y,POND): continue
    t=R.random()
    if t<.4: blob(deco,x,y,z+.4,1.1,.8,R.choice(['isl_leaf2','isl_leaf']))
    elif t<.6: blob(deco,x,y,z+.25,R.uniform(.7,1.4),.8,'isl_stone')
    else:
        k=R.choice(['isl_flower','isl_flower2','isl_foam'])
        for _i in range(5): cone(deco,x+R.uniform(-1.3,1.3),y+R.uniform(-1.3,1.3),z,.09,R.uniform(.26,.34),R.uniform(.45,.7),5,k)
    placed.append((x,y,1.2)); c+=1
    if c>=120: break
for x,y,r in((-2.5,58,1.6),(16.2,66,1.8),(13.8,49,1.1),(.2,70.2,1.5),(14,70,1.5)): blob(deco,x,y,.4,r,r*.8,'isl_stone')
# 階段：クラブの広場→トレーニング室の段、道→練習場
for i in range(7): box(deco,-70,29.2-i*1.15,Z_MAIN-.1,9,1.2,(7-i),'isl_pave2' if i%2 else 'isl_pave')
for i in range(8): box(deco,-104.5,-13.6-i*1.15,Z_PR,7,1.2,9-(i+1)*1.0,'isl_pave2' if i%2 else 'isl_pave')
# 橋（選手が来る道）
for i in range(22): box(deco,-128.5-i*1.05,4.5,-.45+math.sin((i+.5)/22*math.pi)*.0,.95,13,.4,'isl_wood')
for sy in(-2.2,11.2):
    for i in range(6): box(deco,-129-i*4.4,sy,-.4,.45,.45,2.3,'isl_wood')
    box(deco,-140,sy,1.45,22.4,.3,.3,'isl_wood')
for sx in(-133,-140,-147):
    for sy in(0,9): box(deco,sx,sy,SEA,.9,.9,-SEA-.4,'isl_wood')
flat(land,[(-151,-1.5),(-149.6,-1.5),(-149.6,10.5),(-151,10.5)],.0,'isl_pave2')
flat(land,smooth([(-172,-2),(-150,-1.5),(-150,10.5),(-172,11)]),-.03,'isl_pave')
# ---- サッカーの街の飾り ----
def quad2(p,k):
    # 表と裏の 2 枚。同じ位置だと影が黒く出るので、少しだけ離す
    v=[Vector(q) for q in p]; n=(v[1]-v[0]).cross(v[2]-v[0]).normalized()*.025
    town.face([q+n for q in v],k); town.face([q-n for q in v][::-1],k)
def lamp(x,y,banner):
    z=-.12; cone(town,x,y,z,.62,.45,.7,6,'isl_pole'); cone(town,x,y,z+.7,.20,.15,8.1,5,'isl_pole')
    box(town,x,y,z+8.3,3.3,.18,.18,'isl_pole')
    for sx in(-1.5,1.5):
        cone(town,x+sx,y,z+7.25,.38,.52,.85,6,'isl_lamp'); cone(town,x+sx,y,z+8.1,.72,.1,.5,6,'isl_pole')
    if banner:      # クラブの色の垂れ幕（左右）
        for sx,k in((-1,'isl_club1'),(1,'isl_club2')):
            x0,x1=x+sx*.25,x+sx*1.55; k2='isl_club2' if k=='isl_club1' else 'isl_club1'
            box(town,(x0+x1)/2,y,z+6.7,1.3,.12,.12,'isl_pole')
            quad2([(x0,y-.02,z+4.4),(x1,y-.02,z+4.4),(x1,y-.02,z+6.7),(x0,y-.02,z+6.7)],k)
            quad2([(x0,y-.02,z+3.8),(x1,y-.02,z+3.8),(x1,y-.02,z+4.4),(x0,y-.02,z+4.4)],k2)
def bench(x,y,r):
    c,s_=math.cos(r),math.sin(r); P=lambda a,b:(x+a*c-b*s_,y+a*s_+b*c)
    for dy in(-.55,0,.55): box(town,*P(0,dy-.1),1.15,5.2,.45,.16,'isl_wood',r)
    for h in(1.75,2.35): box(town,*P(0,.85),h,5.2,.16,.42,'isl_wood',r)
    for dx in(-2.1,2.1): box(town,*P(dx,-.1),-.12,.25,1.5,1.27,'isl_pole',r); box(town,*P(dx,.98),1.1,.22,.16,1.7,'isl_pole',r)
def flag(x,y,t):
    z=-.12; H=11.5; cone(town,x,y,z,.55,.4,.5,6,'isl_stone'); cone(town,x,y,z+.5,.16,.11,H,5,'isl_pole'); blob(town,x,y,z+H+.6,.28,.28,'isl_lamp')
    w,h,n=4.6,2.9,6; k,k2=('isl_club1','isl_club2') if t==0 else ('isl_club2','isl_club1')
    wave=lambda i:(x+.12+w*i/n,y+.42*math.sin(i*1.25+x)*i/n,-.10*i+.16*math.sin(i*1.5+x))
    for i in range(n):
        a,b=wave(i),wave(i+1); top=z+H+.2
        for f0,f1,kk in((0,.36,k),(.36,.64,k2),(.64,1,k)):
            quad2([(a[0],a[1],top+a[2]-h*f1),(b[0],b[1],top+b[2]-h*f1),(b[0],b[1],top+b[2]-h*f0),(a[0],a[1],top+a[2]-h*f0)],kk)
def bunting(a,b,sag):
    L=math.dist(a,b); n=max(4,round(L/1.7)); pt=lambda t:Vector((a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t-sag*4*t*(1-t)))
    u=(Vector(b)-Vector(a)); u.z=0; u.normalize(); K=['isl_club1','isl_club2','isl_flower']
    for i in range(n):
        p,q=pt(i/n),pt((i+1)/n); quad2([tuple(p-Vector((0,0,.09))),tuple(q-Vector((0,0,.09))),tuple(q),tuple(p)],'isl_pole')
        m=(p+q)/2; quad2([tuple(m-u*.55),tuple(m-Vector((0,0,1.35))),tuple(m+u*.55)],K[i%3])
for p in LAMPS: lamp(*p)
for p in BENCH: bench(*p)
for p in FLAGS: flag(*p)
bunting((-114.4,20.9,8.1),(-95.6,20.9,8.1),1.4)
# 橋のたもとのゲート（クラブの色の柱と、ボールの飾り）
def football(x,y,z,r):
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=1,radius=1); bm.verts.ensure_lookup_table()
    V=[v.co.copy() for v in bm.verts]; F=[[v.index for v in f.verts] for f in bm.faces]; bm.free()
    g=lambda i,j:(V[i]*2+V[j]).normalized(); put=lambda q:(x+q.x*r,y+q.y*r,z+q.z*r)
    def add(ps,k):
        c=sum(ps,Vector()).normalized()
        for i in range(len(ps)):
            a_,b_=ps[i],ps[(i+1)%len(ps)]; t=[a_,b_,c]
            if (b_-a_).cross(c-a_).dot(c)<0: t=[b_,a_,c]
            town.face([put(q) for q in t],k)
    for i,j,k in F: add([g(i,j),g(j,i),g(j,k),g(k,j),g(k,i),g(i,k)],'isl_ballw')
    for i in range(len(V)):
        nb=sorted({j for f in F if i in f for j in f if j!=i}); n_=V[i]; e=(V[nb[0]]-n_*V[nb[0]].dot(n_)).normalized(); e2=n_.cross(e)
        nb.sort(key=lambda j:math.atan2(V[j].dot(e2),V[j].dot(e))); add([g(i,j) for j in nb],'isl_ballb')
for sy in(-4.0,13.0):
    box(town,-127.3,sy,-.12,1.7,1.7,1.2,'isl_stone')
    for i in range(4): box(town,-127.3,sy,1.08+i*2.2,1.25,1.25,2.2,'isl_club1' if i%2==0 else 'isl_club2')
box(town,-127.3,4.5,9.9,1.0,19.0,1.2,'isl_club1'); box(town,-127.3,4.5,11.1,1.3,19.6,.3,'isl_club2'); football(-127.3,4.5,13.0,1.8)
# 大きなボールの記念碑（クラブハウスとスタジアムの間）
bx,by=BALL; cone(town,bx,by,-.12,3.4,3.1,.7,8,'isl_pave2'); cone(town,bx,by,.58,2.0,1.5,1.9,8,'isl_stone'); football(bx,by,4.95,2.7)
# 売店（しま模様の屋根）
for i,(x,y) in enumerate(STALL):
    z=-.12; box(town,x,y,z,6.4,4.2,2.3,'isl_wood'); box(town,x,y,z+2.3,6.9,4.7,.25,'isl_pave'); box(town,x,y+1.95,z+2.55,6.4,.3,3.4,'isl_pave2')
    for dx in(-3,3): box(town,x+dx,y-2.0,z+2.55,.22,.22,3.0,'isl_pole')
    for j in range(8):
        xa=x-3.8+j*.95; k='isl_club1' if j%2==0 else 'isl_club2'
        quad2([(xa,y-3.2,z+5.3),(xa+.95,y-3.2,z+5.3),(xa+.95,y+2.4,z+6.7),(xa,y+2.4,z+6.7)],k); quad2([(xa,y-3.2,z+4.7),(xa+.95,y-3.2,z+4.7),(xa+.95,y-3.2,z+5.3),(xa,y-3.2,z+5.3)],k)
    if i==0:
        for j in range(3): football(x-1.9+j*1.9,y-1.2,z+3.2,.62)
    else:
        for j in range(4): cone(town,x-2+j*1.3,y-1.3,z+2.55,.3,.42,1.0,6,'isl_flower' if j%2 else 'isl_flower2')
# 歩ける所に入っていないかの確認
for nm,L,m in(('lamp',LAMPS,.4),('bench',BENCH,.7),('flag',FLAGS,.3)):
    for p in L: assert not walk(p[0],p[1],m),(nm,p)
assert not walk(*BALL,2.5) and all(not walk(x,y,3.3) for x,y in STALL)
# ======================================================================
# 施設の敷地：どの段階でも、段階3の広さで舗装する。空いた所は段階1・2だけ出る飾りで埋める
#   段階3はスタジアムだけ、建物を隠さない飾りを足す
#   メッシュの名前 isl_fill_<施設>_<段階>（施設 0:スタジアム 1:クラブハウス 2:トレーニング室 3:練習場）。
#   コード（ApplyIslandFill）が、今の段階のものだけを表示する
# ======================================================================
PAD={0:(19,22.3,81,79.3),1:(-33.2,43.6,-4.8,61.6),2:(-88.2,42.8,-53.6,67.4),3:(-95.6,-48,-13.9,-19)}
BLD={(0,1):(32.1,36,67.9,68),(0,2):(26.8,32.2,73.2,74.3),(1,1):(-26.3,49.5,-10.3,58.8),(1,2):(-29.4,48.8,-8.7,59.8),
     (2,1):(-75.9,50.2,-63,59),(2,2):(-80.6,49.6,-57.1,60.9),(3,1):(-77.2,-43,-50.8,-24),(3,2):(-90,-44,-41,-23)}
PZ={0:-.045,1:-.045,2:6.93,3:-9.06}
def rect(m,x0,y0,x1,y1,z,k): m.face([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],k)
def lot(x0,y0,x1,y1,z,tile=6.0):
    rect(land,x0-.7,y0-.7,x1+.7,y1+.7,z-.04,'isl_curb'); rect(land,x0,y0,x1,y1,z,'isl_lot')
    nx,ny=max(1,round((x1-x0)/tile)),max(1,round((y1-y0)/tile)); w,h=(x1-x0)/nx,(y1-y0)/ny
    for i in range(nx):
        for j in range(ny):
            if (i+j)%2: rect(land,x0+i*w+.12,y0+j*h+.12,x0+(i+1)*w-.12,y0+(j+1)*h-.12,z+.03,'isl_lot2')
for s_ in PAD: lot(*PAD[s_],PZ[s_])
lot(-74.4,30.6,-65.6,41.3,6.92,4); lot(-108.2,-28.5,-97.1,-23.2,-9.06,4)      # 階段までの通路
F=None; FZ=0; FKEY=None; FILLS={}
def begin(s,st):
    global F,FZ,FKEY
    FKEY=(s,st); F=FILLS[FKEY]=Mesh(f'isl_fill_{s}_{st}'); FZ=PZ[s]+.03
def fits(x,y,w,d):
    a,b,c,e=PAD[FKEY[0]]; x0,x1,y0,y1=x-w/2,x+w/2,y-d/2,y+d/2
    assert x0>=a-.05 and x1<=c+.05 and y0>=b-.05 and y1<=e+.05,('敷地の外',FKEY,x,y)
    if FKEY==(0,3):      # 段階3のスタジアムは角の丸い形
        px,py=max(x0-50,50-x1,0),max(y0-52,52-y1,0); assert (px/26.6)**3.2+(py/22.9)**3.2>=1,('建物と重なる',FKEY,x,y)
        return
    p,q,r_,t=BLD[FKEY]
    assert x1<=p+.05 or x0>=r_-.05 or y1<=q+.05 or y0>=t-.05,('建物と重なる',FKEY,x,y)
def planter(x,y,s=1.0,tall=True):
    global green
    fits(x,y,3.2,3.2); box(F,x,y,FZ,3.2,3.2,1.1,'isl_wood'); box(F,x,y,FZ+1.1,2.8,2.8,.1,'isl_grass')
    keep=green; green=F; round_tree(x,y,FZ+1.1,s) if tall else blob(F,x,y,FZ+1.7,1.4,1.1,'isl_leaf2'); green=keep
def bed(x,y,w,d):
    fits(x,y,w,d); box(F,x,y,FZ,w,d,.7,'isl_curb'); box(F,x,y,FZ+.7,w-.5,d-.5,.12,'isl_grass')
    n=max(3,int(w*d/2.2))
    for i in range(n): cone(F,x+R.uniform(-w/2+.6,w/2-.6),y+R.uniform(-d/2+.6,d/2-.6),FZ+.8,.10,R.uniform(.34,.46),R.uniform(.55,.95),5,('isl_flower','isl_flower2','isl_foam')[i%3])
def parasol(x,y,k):
    fits(x,y,5,5); cone(F,x,y,FZ,.14,.12,5.2,5,'isl_pole'); a=[(x+2.9*math.cos(i*math.tau/8),y+2.9*math.sin(i*math.tau/8),FZ+4.6) for i in range(8)]
    for i in range(8): p=[a[i],a[(i+1)%8],(x,y,FZ+5.9)]; F.face(p,k if i%2 else 'isl_club2'); F.face([(q[0],q[1],q[2]-.05) for q in p[::-1]],'isl_club2')
    cone(F,x,y,FZ+1.5,1.25,1.25,.18,8,'isl_wood')
    for i in range(4): t=math.tau*(i+.5)/4; cone(F,x+2*math.cos(t),y+2*math.sin(t),FZ,.5,.5,.95,6,'isl_club1')
def goal(x,y,face,w=4.4,h=2.8):
    for sy in(-w/2,w/2): box(F,x,y+sy,FZ,.22,.22,h,'isl_ballw'); box(F,x-face*1.4,y+sy,FZ,.16,.16,h*.55,'isl_ballw')
    box(F,x,y,FZ+h,.22,w+.22,.22,'isl_ballw'); box(F,x-face*1.4,y,FZ+h*.5,.14,w,.14,'isl_ballw')
def court(x,y,w,d,k,k2):
    """小さなコート（横長）。ゴール2つ・ライン・低い柵"""
    fits(x,y,w,d); rect(F,x-w/2,y-d/2,x+w/2,y+d/2,FZ+.03,k2); rect(F,x-w/2+.8,y-d/2+.8,x+w/2-.8,y+d/2-.8,FZ+.06,k)
    z=FZ+.09; a,b=w/2-1.1,d/2-1.1; L=.18
    for p in((x-a,y-b,x+a,y-b+L),(x-a,y+b-L,x+a,y+b),(x-a,y-b,x-a+L,y+b),(x+a-L,y-b,x+a,y+b),(x-L/2,y-b,x+L/2,y+b)): rect(F,*p,z,'isl_ballw')
    for i in range(16):
        t,u=i*math.tau/16,(i+1)*math.tau/16; r0,r1=d*.17,d*.17+L
        F.face([(x+r*math.cos(v),y+r*math.sin(v),z) for r,v in((r0,t),(r1,t),(r1,u),(r0,u))],'isl_ballw')
    goal(x-a,y,1,min(4.4,d*.42)); goal(x+a,y,-1,min(4.4,d*.42)); 
    global town
    keep=town; town=F; football(x+w*.12,y-d*.12,FZ+.62,.55); town=keep
    for sy in(-1,1):
        for i in range(5): box(F,x-w/2+.2+i*(w-.4)/4,y+sy*(d/2-.1),FZ,.18,.18,1.5,'isl_pole')
        box(F,x,y+sy*(d/2-.1),FZ+1.35,w-.2,.14,.14,'isl_pole'); box(F,x,y+sy*(d/2-.1),FZ+.7,w-.2,.10,.10,'isl_pole')
def tent(x,y,k):
    fits(x,y,6.2,5)
    for dx in(-2.8,2.8):
        for dy in(-2,2): box(F,x+dx,y+dy,FZ,.22,.22,4.0,'isl_pole')
    P=[(x-3.1,y-2.4,FZ+4),(x+3.1,y-2.4,FZ+4),(x+3.1,y+2.4,FZ+4),(x-3.1,y+2.4,FZ+4)]; T=(x,y,FZ+6)
    for i in range(4): F.face([P[i],P[(i+1)%4],T],k if i%2==0 else 'isl_club2')
    F.face([(q[0],q[1],q[2]-.05) for q in P[::-1]],'isl_club2'); box(F,x,y-1.2,FZ,5,1.4,1.7,'isl_wood')
    for j in range(4): box(F,x-1.8+j*1.2,y-1.2,FZ+1.7,.8,.7,.6,('isl_club1','isl_flower','isl_club2','isl_flower2')[j])
def cones(x,y,n,gap):
    fits(x+(n-1)*gap/2,y,(n-1)*gap+1.4,1.4)
    for i in range(n): cone(F,x+i*gap,y+(.35 if i%2 else -.35),FZ,.62,.06,1.35,6,'isl_orange')
def dummies(x,y,n):
    fits(x+(n-1)*.95,y,n*1.9,1)
    for i in range(n): xx=x+i*1.9; box(F,xx,y,FZ,1.0,.8,.2,'isl_pole'); box(F,xx,y,FZ+.2,.9,.24,3.1,'isl_flower'); blob(F,xx,y,FZ+3.8,.5,.55,'isl_flower')
def hurdles(x,y,n,gap):
    fits(x+(n-1)*gap/2,y,(n-1)*gap+.4,3)
    for i in range(n):
        for sy in(-1.2,1.2): box(F,x+i*gap,y+sy,FZ,.18,.18,1.3,'isl_pole')
        box(F,x+i*gap,y,FZ+1.3,.2,2.7,.3,'isl_orange')
def track(x0,x1,y0,lanes):
    d=2.3*lanes; fits((x0+x1)/2,y0+d/2,x1-x0,d); rect(F,x0,y0,x1,y0+d,FZ+.03,'isl_track')
    for i in range(lanes+1): rect(F,x0,y0+i*2.3-.09 if i else y0,x1,y0+i*2.3+.09,FZ+.06,'isl_ballw')
    rect(F,x0+2,y0,x0+2.25,y0+d,FZ+.07,'isl_ballw'); rect(F,x1-2.25,y0,x1-2,y0+d,FZ+.07,'isl_ballw')
def bars(x,y):
    """外の鉄棒（高さ違い3つ）"""
    fits(x,y,8,1.2)
    for i,h in enumerate((3.2,4.4,5.6)):
        x0=x-3.9+i*2.6
        for q in(x0,x0+2.6): box(F,q,y,FZ,.26,.26,h,'isl_club1')
        box(F,x0+1.3,y,FZ+h-.2,2.6,.2,.2,'isl_ballw')
def tires(x,y,n):
    fits(x+(n-1)*1.0,y,2*n+.2,4.2)
    for i in range(n):
        for j in(0,1):
            cx,cy=x+i*2.0,y+(-1 if j else 1)
            for a in range(8):
                t,u=a*math.tau/8,(a+1)*math.tau/8; q=lambda r,v,z:(cx+r*math.cos(v),cy+r*math.sin(v),FZ+z)
                F.face([q(.95,t,0),q(.95,u,0),q(.95,u,.5),q(.95,t,.5)],'isl_ballb'); F.face([q(.95,t,.5),q(.95,u,.5),q(.5,u,.5),q(.5,t,.5)],'isl_ballb'); F.face([q(.5,u,.05),q(.5,t,.05),q(.5,t,.5),q(.5,u,.5)],'isl_ballb')
def balls(x,y):
    fits(x,y,3.6,2.2); global town
    box(F,x,y,FZ+.5,3.4,2.0,.2,'isl_pole'); keep=town; town=F
    for i in range(3):
        for j in range(2): football(x-1.1+i*1.1,y-.5+j*1.0,FZ+1.2,.5)
    town=keep
    for dx in(-1.4,1.4):
        for dy in(-.8,.8): box(F,x+dx,y+dy,FZ,.3,.3,.5,'isl_ballb')
def sbench(x,y,r=0):
    c,s_=math.cos(r),math.sin(r); P=lambda a,b:(x+a*c-b*s_,y+a*s_+b*c)
    for dy in(-.4,.4): box(F,*P(0,dy),FZ+1.1,4.6,.6,.18,'isl_wood',r)
    for dx in(-1.8,1.8): box(F,*P(dx,0),FZ,.3,1.3,1.1,'isl_pole',r)
# --- スタジアム 段階1：左にミニコートと植木、右に応援広場。正面は低い花壇だけ（建物を隠さない） ---
begin(0,1)
for x in range(35,68,8): planter(x,75,1.15)
court(25.3,72,12,11,'isl_turf','isl_turf2'); court(25.3,58.5,12,11,'isl_blue','isl_blue2')
for y in(48.5,40.5): planter(22.6,y,1.05); planter(28.6,y,.9)
for i,y in enumerate((40.5,47.5)): parasol(74.6,y,'isl_club1')
for y in(56,63.5,71): tent(75,y,'isl_club1')
for x in(28.5,71.5): bed(x,30.2,12,3)
for x in(41,59): bed(x,30.2,7,3)
# --- スタジアム 段階2：左右に植木とテント、正面は低い花壇 ---
begin(0,2)
for y in(38,46.5,55): planter(22.9,y,1.1); planter(77.1,y,1.1)
for y in(63,70.5): tent(22.9,y,'isl_club1'); tent(77.1,y,'isl_club1')
for x in(28.5,41,59,71.5): bed(x,28.3,8,2.4)
# --- クラブハウス 段階1・2：左右に植木と休憩の席（扉の前はあける） ---
begin(1,1)
planter(-30.6,59.2,1.0); planter(-7.2,59.2,1.0); parasol(-30,53.2,'isl_club1'); parasol(-7.6,53.2,'isl_club1'); bed(-30,48,4.4,1.8); bed(-7.6,48,4.4,1.8)
begin(1,2)
planter(-31.4,58.8,.85); planter(-6.5,58.8,.85); planter(-31.4,53,.6,False); planter(-6.5,53,.6,False); bed(-31.2,48,3.2,1.8); bed(-6.8,48,3.2,1.8)
# --- トレーニング室 段階1：手前に走るレーン、左に外の運動場、右に休憩の席 ---
begin(2,1)
track(-87.6,-54.2,43.3,2); hurdles(-84,44.45,3,4.5); hurdles(-64.4,46.75,3,3.6)
bars(-82.4,65.2); tires(-86.4,60.2,5); balls(-81,54.5); bed(-82.2,50.6,10,1.6); parasol(-58,54,'isl_club1')
planter(-56,65,1.1); planter(-61,62.4,.9); planter(-72,64.2,1.1); planter(-66.5,64.2,1.0)
begin(2,2)
track(-87.6,-54.2,43.3,2); hurdles(-84,44.45,3,4.5); hurdles(-64.4,46.75,3,3.6)
planter(-85.6,52.5,1.0); planter(-85.6,58.5,1.0); bars(-83.6,65.2); balls(-75.5,65); planter(-68,64.6,1.1); planter(-61.5,64.6,1.1); planter(-55.4,64.6,1.0)
# --- 練習場 段階1：右にミニコート2面、左に基礎練習の場所 ---
begin(3,1)
court(-39.4,-33.6,17,13,'isl_blue','isl_blue2'); court(-22.6,-33.6,15,13,'isl_turf','isl_turf2')
for x in(-46,-37,-28,-19): planter(x,-22,.9)
for x in(-43,-23): bed(x,-44.6,12,2.4)
tent(-33,-44.6,'isl_club1')
planter(-92,-22,.9); planter(-84,-22,.9); dummies(-92.5,-28.5,6); cones(-93.5,-33.5,6,2.7); hurdles(-92.5,-38.2,5,3); balls(-91.5,-43.6); tires(-86.2,-43.6,4)
begin(3,2)
court(-27.5,-33.4,20,13,'isl_blue','isl_blue2')
for x in(-37,-28,-19): planter(x,-22,.9)
bed(-33,-44.4,10,2.4); tent(-20,-44.4,'isl_club1')
# --- スタジアム 段階3：屋根のふちの旗（奥と左右だけ）、正面の壁の垂れ幕、入口への道、低い花壇、角の植木と席 ---
begin(0,3); FZ=.05
def bowl(t,k=1.0):
    c,s_=math.cos(t),math.sin(t); r=(abs(c/26.4)**3.2+abs(s_/22.7)**3.2)**(-1/3.2)*k; return 50+r*c,52+r*s_
def small_flag(x,y,z,k,k2):
    global town
    cone(F,x,y,z,.13,.10,5.2,5,'isl_pole'); keep=town; town=F; w,h,n=3.4,2.1,4
    wv=lambda i:(x+.1+w*i/n,y+.3*math.sin(i*1.4+x)*i/n,-.08*i+.12*math.sin(i*1.7+x))
    for i in range(n):
        a,b=wv(i),wv(i+1); top=z+5.1
        for f0,f1,kk in((0,.5,k),(.5,1,k2)): quad2([(a[0],a[1],top+a[2]-h*f1),(b[0],b[1],top+b[2]-h*f1),(b[0],b[1],top+b[2]-h*f0),(a[0],a[1],top+a[2]-h*f0)],kk)
    town=keep
for i,dg in enumerate((-8,14,33,50,68,90,112,130,147,166,188)):
    x,y=bowl(math.radians(dg),.955); small_flag(x,y,12.7,*(('isl_club1','isl_club2') if i%2==0 else ('isl_club2','isl_club1')))
def on_wall(xc,w,z0,z1,k,k2):
    def yy(x): return 52-22.7*(1-(abs(x-50)/26.4)**3.2)**(1/3.2)-.12
    a,b=xc-w/2,xc+w/2
    F.face([(a,yy(a),z0),(b,yy(b),z0),(b,yy(b),z1),(a,yy(a),z1)],k); zc=z0+(z1-z0)*.28
    F.face([(a,yy(a)-.05,z0),(b,yy(b)-.05,z0),(b,yy(b)-.05,zc),(a,yy(a)-.05,zc)],k2)
for i,dx in enumerate((3.0,10.5,15.2,18.6)):
    for sg in(-1,1): on_wall(50+sg*dx,2.4,2.6,6.3,*(('isl_club1','isl_club2') if i%2==0 else ('isl_club2','isl_club1')))
rect(F,46,22.6,54,29.2,FZ+.02,'isl_club2'); rect(F,46.6,22.6,53.4,29.2,FZ+.05,'isl_club1')
for sg in(-1,1):
    x=lambda d:50+sg*d
    bed(x(9.8),26.4,7,1.9); bed(x(18.4),26.4,7,1.9)
    cone(F,x(5.0),24.4,FZ,.75,.55,1.0,6,'isl_stone'); keep=town; town=F; football(x(5.0),24.4,FZ+1.85,.95); town=keep
    planter(x(25.4),26.4,.95); planter(x(29.2),36.5,.95); parasol(x(27.8),31.4,'isl_club1')
    planter(x(28.6),72.5,1.0); planter(x(28.6),77.2,1.1); planter(x(23.6),77.2,1.1)
print('lamp',len(LAMPS),'banner',sum(p[2] for p in LAMPS),'bench',len(BENCH),'flag',len(FLAGS))
tot=0
for m in(land,green,deco,town,*FILLS.values()):
    o=m.done(); n=sum(len(p.vertices)-2 for p in o.data.polygons); tot+=n; print(m.name,n,len(o.data.vertices))
print('total tris',tot)
bpy.context.scene.unit_settings.scale_length=1.0
bpy.ops.export_scene.fbx(filepath=OUT,use_selection=False,apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},mesh_smooth_type='FACE',add_leaf_bones=False,path_mode='STRIP')
