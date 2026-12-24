# 試合用3Dピッチ（T-049）。使い方: python3 build_pitch.py   （pip: bpy shapely mapbox_earcut numpy pillow）
# 単位: 1 = 2頭身キャラの背の高さ（髪を除く）。実物の 1m = 0.4。ゴールとラインの太さだけ見やすさのため大きめ。
# 座標(Blender): x=ゴール方向 / y=奥 / z=上 → Unity では X=x, Z=y, Y=z になるように書き出す。
import bpy, math, os
import numpy as np
from mathutils import Vector
from shapely.geometry import Polygon, Point, LineString, box
from shapely.ops import unary_union, polygonize
import mapbox_earcut as earcut
from PIL import Image
OUT=os.path.dirname(os.path.abspath(__file__))
S=.4; HX,HY=105*S/2,68*S/2                 # 21.0, 13.6
LW=.06                                      # ラインの太さ
MARGIN=8.0                                  # ラインの外の芝
GW,GH,GD0,GD1=4.4,1.7,.55,1.35              # ゴール: 内のり幅, 高さ, 上の奥行き, 下の奥行き
PR,SR=.06,.032                              # ポストの半径, 後ろの細い枠の半径
TILE=6.0                                    # 芝の絵1枚の大きさ
COL=dict(pitch_grass_a='#A3CF6B',pitch_grass_b='#92C25F',pitch_apron='#84B556',pitch_line='#FBFBF4',
         goal_post='#FFFFFF',goal_net='#FFFFFF',flag_pole='#F4F4EE',flag_cloth='#F2C230')
bpy.ops.wm.read_factory_settings(use_empty=True)
def lin(h): return [((c/12.92) if c<=.04045 else ((c+.055)/1.055)**2.4) for c in (int(h[i:i+2],16)/255 for i in(1,3,5))]
MAT={}
for n,h in COL.items():
    m=bpy.data.materials.new(n); m.use_nodes=True; m.diffuse_color=(*lin(h),1)
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*lin(h),1); MAT[n]=m
def make(name,V,F,mats,mi,uv=None,smooth=False):
    me=bpy.data.meshes.new(name); me.from_pydata(V,[],F)
    for k in mats: me.materials.append(MAT[k])
    for p,i in zip(me.polygons,mi): p.material_index=i; p.use_smooth=smooth
    l=me.uv_layers.new(name='UVMap')
    for p in me.polygons:
        for li in p.loop_indices:
            vi=me.loops[li].vertex_index; l.data[li].uv=uv[vi] if uv is not None else (0,0)
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o

# ---- 地面: ラインを芝に「はめ込む」（重ねないのでチラつかない） ----
def ring(c,r,n=64,a0=0,a1=2*math.pi):
    pts=[(c[0]+r*math.cos(a0+(a1-a0)*i/n),c[1]+r*math.sin(a0+(a1-a0)*i/n)) for i in range(n+1)]
    return LineString(pts).buffer(LW/2,cap_style=2,join_style=2)
def frame(x0,y0,x1,y1): return box(x0,y0,x1,y1).difference(box(x0+LW,y0+LW,x1-LW,y1-LW))   # 外のり
L=[frame(-HX,-HY,HX,HY),box(-LW/2,-HY,LW/2,HY),ring((0,0),9.15*S-LW/2),Point(0,0).buffer(.09,quad_segs=5)]
field=box(-HX,-HY,HX,HY)
for s in(-1,1):
    def b(d,w): return box(*sorted((s*HX,s*(HX-d)))[:1],-w/2,sorted((s*HX,s*(HX-d)))[1],w/2)
    pa,ga=b(16.5*S,40.32*S),b(5.5*S,18.32*S)
    for q in(pa,ga): L.append(frame(*q.bounds))
    sp=(s*(HX-11*S),0); L.append(Point(sp).buffer(.08,quad_segs=5)); L.append(ring(sp,9.15*S-LW/2).difference(pa))
    for t in(-1,1): L.append(ring((s*HX,t*HY),1*S,32).intersection(field))
lines=unary_union(L).buffer(0)
xs=[-HX]+[-HX+2.2*i for i in(1,2,3)]+[-HX+6.6+2.4*i for i in range(1,13)]+[HX-2.2*i for i in(2,1,0)]   # しま18本。箱の線とそろう
outer=box(-HX-MARGIN,-HY-MARGIN,HX+MARGIN,HY+MARGIN)
cuts=[outer.boundary,lines.boundary]+[LineString([(x,-HY),(x,HY)]) for x in xs[1:-1]]
idx={};V=[];F=[];M=[]
def vid(p):
    k=(round(p[0],5),round(p[1],5))
    if k not in idx: idx[k]=len(V); V.append((k[0],k[1],0.))
    return idx[k]
for f in polygonize(unary_union(cuts)):
    c=f.representative_point()
    if lines.contains(c): m=3
    elif not field.contains(c): m=2
    else: m=sum(c.x>x for x in xs[1:-1])%2
    rings=[list(f.exterior.coords)[:-1]]+[list(r.coords)[:-1] for r in f.interiors]
    pts=np.array([p[:2] for r in rings for p in r],dtype=np.float64)
    tri=earcut.triangulate_float64(pts,np.cumsum([len(r) for r in rings]).astype(np.uint32)).reshape(-1,3)
    for t in tri:
        a,b_,c_=(pts[i] for i in t); ar=(b_[0]-a[0])*(c_[1]-a[1])-(b_[1]-a[1])*(c_[0]-a[0])
        ids=[vid(p) for p in((a,b_,c_) if ar>0 else (a,c_,b_))]
        if len(set(ids))==3: F.append(ids); M.append(m)
area=sum(abs((V[b][0]-V[a][0])*(V[c][1]-V[a][1])-(V[b][1]-V[a][1])*(V[c][0]-V[a][0]))/2 for a,b,c in F)
assert abs(area-outer.area)<.01,(area,outer.area)       # すき間も重なりもない
make('pitch_ground',V,F,['pitch_grass_a','pitch_grass_b','pitch_apron','pitch_line'],M,[(v[0]/TILE,v[1]/TILE) for v in V])

# ---- ゴール ----
def tube(V,F,path,r,n):
    P=[Vector(p) for p in path]; rings=[]
    d=[(P[i+1]-P[i]).normalized() for i in range(len(P)-1)]
    ref=d[0].cross(d[1]).normalized() if len(d)>1 else d[0].orthogonal().normalized()
    for i,p in enumerate(P):
        if i==0: t=d[0];k=1
        elif i==len(P)-1: t=d[-1];k=1
        else: t=(d[i-1]+d[i]).normalized(); k=1/max(.3,t.dot(d[i]))
        u=ref; w=t.cross(u).normalized(); base=len(V)
        for j in range(n): a=2*math.pi*j/n; V.append(tuple(p+u*math.cos(a)*r+w*math.sin(a)*r*k))
        rings.append(base)
    for a,b in zip(rings,rings[1:]):
        for j in range(n): F.append([a+j,a+(j+1)%n,b+(j+1)%n,b+j])
    F.append([rings[0]+j for j in reversed(range(n))]); F.append([rings[-1]+j for j in range(n)])
def fixnormals(o):
    import bmesh
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free()
NU,NT,NS=22,3,9                              # ネットの分割: 横, 上の面, 後ろの面
def goal(s,name):
    X=lambda d:s*(HX-LW/2+d); w=GW/2+PR      # ポストの芯。d=ゴールラインから奥へ
    V=[];F=[]
    tube(V,F,[(X(0),-w,0),(X(0),-w,GH+PR),(X(0),w,GH+PR),(X(0),w,0)],PR,12)
    for t in(-1,1):
        tube(V,F,[(X(0),t*w,GH+PR),(X(GD0),t*w,GH+PR),(X(GD1),t*w,SR)],SR,8)
        tube(V,F,[(X(0),t*w,SR),(X(GD1),t*w,SR)],SR,8)
    tube(V,F,[(X(GD1),-w,SR),(X(GD1),w,SR)],SR,8)
    o=make(name+'_frame',V,F,['goal_post'],[0]*len(F),smooth=True); fixnormals(o)
    for p in o.data.polygons: p.use_smooth=len(p.vertices)==4
    # ネット（天井＋後ろ＝1枚の帯、左右の面）。絵1枚=0.5
    H=GH+PR; prof=[(GD0*i/NT,H) for i in range(NT+1)]+[(GD0+(GD1-GD0)*i/NS,H+(SR-H)*i/NS) for i in range(1,NS+1)]
    ln=[0]
    for a,b in zip(prof,prof[1:]): ln.append(ln[-1]+math.dist(a,b))
    V=[];F=[];UV=[];info=[]
    for i,(d,z) in enumerate(prof):
        for j in range(NU+1):
            v=j/NU; y=-w+2*w*v; edge=math.sin(math.pi*v)*math.sin(math.pi*i/(len(prof)-1))
            sag=.05*edge*(1 if i<=NT else .4)
            V.append((X(d),y,z-sag)); UV.append((y*2,ln[i]*2)); info.append((v,i/(len(prof)-1),edge,'b'))
    for i in range(len(prof)-1):
        for j in range(NU): a=i*(NU+1)+j; F.append([a,a+1,a+NU+2,a+NU+1])
    for t in(-1,1):
        base=len(V); N=6
        for i in range(NS+1):
            d1,z=prof[NT+i]
            for j in range(N+1): V.append((X(d1*j/N),t*w,z)); UV.append((d1*j/N*2,z*2)); info.append((j/N,i/NS,math.sin(math.pi*j/N)*math.sin(math.pi*i/NS),t))
        for i in range(NS):
            for j in range(N): a=base+i*(N+1)+j; F.append([a,a+1,a+N+2,a+N+1])
    n=make(name+'_net',V,F,['goal_net'],[0]*len(F),UV,True)
    n.shape_key_add(name='Basis')
    # ふくらみ: カメラ(手前=-y)から見て near=手前 / center=真ん中 / far=奥
    for key,yc in(('bulge_near',-1.35),('bulge_center',0),('bulge_far',1.35)):
        k=n.shape_key_add(name=key)
        for i,(v,p,e,side) in enumerate(info):
            x,y,z=V[i]
            if side=='b':
                g=min(1,e*2.2)*math.exp(-((y-yc)/.95)**2-((z-.85)/.75)**2)
                k.data[i].co=(x+s*.55*g,y,z+.10*g)
            elif yc*side>0: k.data[i].co=(x,y+side*.16*e,z)
    return o,n
goal(1,'goal_right'); goal(-1,'goal_left')

# ---- コーナーフラッグ ----
V=[];F=[];M=[]
for sx in(-1,1):
    for sy in(-1,1):
        x,y=sx*HX,sy*HY; a=len(F); tube(V,F,[(x,y,0),(x,y,.80)],.02,6); M+=[0]*(len(F)-a)
        b=len(V); d=-sx
        for q in((0,.79),(d*.17,.75+.015),(d*.34,.70),(0,.53),(d*.17,.60)): V.append((x+q[0],y+(.03 if abs(q[0])==.17 else 0),q[1]))
        for f in([b,b+1,b+4,b+3],[b+1,b+2,b+4]): F.append(f); F.append([i for i in reversed(f)]); M+=[1,1]
make('corner_flags',V,F,['flag_pole','flag_cloth'],M)

# ---- 絵 ----
R=np.random.default_rng(49)
def noise(n,sig):
    f=np.fft.fft2(R.standard_normal((n,n))); k=np.fft.fftfreq(n)*n; g=np.exp(-(k[:,None]**2+k[None]**2)/(2*sig**2)); a=np.fft.ifft2(f*g).real; return (a-a.mean())/a.std()
N=512; g=np.full((N,N),.955)
g+=.018*np.tanh(noise(N,5)*2.5)+.010*np.tanh(noise(N,13)*2.5)+.006*noise(N,70)
import cairocffi as cairo
sf=cairo.ImageSurface(cairo.FORMAT_A8,N,N); c=cairo.Context(sf); c.set_line_cap(cairo.LINE_CAP_ROUND)
for _ in range(26):                          # 短い草の筆あと（端でつながる）
    x,y=R.uniform(0,N,2); le,q=R.uniform(-3,7),R.uniform(.55,1)
    for j in range(R.integers(2,4)):
        for ox in(-N,0,N):
            for oy in(-N,0,N):
                c.set_source_rgba(0,0,0,.55); c.set_line_width(2.2); c.move_to(x+j*6*q+ox,y+oy); c.line_to(x+j*6*q+((j-1)*5+le)*q+ox,y-(13-3*abs(j-1))*q+oy); c.stroke()
bl=np.ndarray((N,N),np.uint8,sf.get_data(),strides=(sf.get_stride(),1))/255
g=g*(1-bl*.13); g=np.clip(g,0,1)
Image.fromarray((np.stack([g**1.08,g,g**1.15],-1)*255).round().astype(np.uint8)).save(OUT+'/pitch_grass.png')
n=256; q=n//4; yy,xx=np.mgrid[:n,:n]+.5         # 1枚に4×4マス
dl=np.minimum(np.minimum(xx%q,q-xx%q),np.minimum(yy%q,q-yy%q)); al=np.clip(4.2-dl,0,1)
Image.fromarray(np.dstack([np.full((n,n,3),255,np.uint8),(al*235).astype(np.uint8)])).save(OUT+'/goal_net.png')

tot=0
for o in bpy.data.objects:
    t=sum(len(p.vertices)-2 for p in o.data.polygons); tot+=t; print(f'{o.name:18}{t:6} tris {len(o.data.vertices):5} verts')
print('total',tot,'| pitch',2*HX,'x',2*HY,'| penalty area',16.5*S,'x',40.32*S)
bpy.context.scene.unit_settings.scale_length=1
bpy.ops.export_scene.fbx(filepath=OUT+'/match_pitch.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_UNITS',axis_forward='Z',axis_up='Y',bake_space_transform=True,use_mesh_modifiers=False,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/match_pitch.blend')
