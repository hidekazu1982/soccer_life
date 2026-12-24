# 試合用3Dの観客席・観客・看板（T-049）。使い方: python3 build_stand.py   （pip: bpy numpy pillow cairocffi）
# ピッチ(build_pitch.py)と同じ単位・原点・向き。奥と左右のコの字。手前(カメラ側)は作らない。
import bpy, math, os
import numpy as np
import cairocffi as cairo
from PIL import Image
OUT=os.path.dirname(os.path.abspath(__file__))
HX,HY=21.0,13.6
IX,IY,NEAR,RC=HX+5.0,HY+4.2,-16.0,5.0       # 席の前の壁: 左右 x, 奥 y, 手前の端 y, 角の丸み
ROWS,T,RISE=12,.72,.42                       # 段の数, 奥行き, 高さ
AISLE,BLOCK=.9,7.0                           # 通路の幅, 1ブロックの長さ
SPACE=.62                                    # 観客の間隔
ROOF=True
COL=dict(stand_concrete='#C9CDD2',stand_dark='#6E7680',stand_seat='#2F62C9',stand_club1='#2F62C9',stand_roof='#EEF1F4',
         ad_board='#FFFFFF',ad_back='#59616B',crowd_home='#FFFFFF',crowd_away='#FFFFFF')
bpy.ops.wm.read_factory_settings(use_empty=True)
R=np.random.default_rng(49)
def lin(h): return [((c/12.92) if c<=.04045 else ((c+.055)/1.055)**2.4) for c in (int(h[i:i+2],16)/255 for i in(1,3,5))]
MAT={}
for n,h in COL.items():
    m=bpy.data.materials.new(n); m.use_nodes=True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*lin(h),1); m.diffuse_color=(*lin(h),1); MAT[n]=m
class Mesh:
    def __init__(s,name): s.n=name; s.V=[]; s.F=[]; s.M=[]; s.U=[]; s.U2=[]
    def quad(s,ps,mat,uv=((0,0),(1,0),(1,1),(0,1)),uv2=(0,0)):
        b=len(s.V); s.V+=ps; s.F.append([b,b+1,b+2,b+3]); s.M.append(mat); s.U+=list(uv); s.U2+=[uv2]*4
    def done(s,second=False):
        me=bpy.data.meshes.new(s.n); me.from_pydata(s.V,[],s.F); mats=list(dict.fromkeys(s.M))
        for k in mats: me.materials.append(MAT[k])
        me.polygons.foreach_set('material_index',[mats.index(k) for k in s.M])
        me.uv_layers.new(name='UVMap').data.foreach_set('uv',np.array(s.U,np.float32).ravel())
        if second: me.uv_layers.new(name='UV2').data.foreach_set('uv',np.array(s.U2,np.float32).ravel())
        o=bpy.data.objects.new(s.n,me); bpy.context.scene.collection.objects.link(o); print(f'{s.n:16}{2*len(s.F):6} tris'); return o
# ---- 席の前の線: 左手前 → 左奥 → 右奥 → 右手前。(位置, 外向き, 次の区間が通路か, 種類) ----
st=[]
def straight(p0,p1,n,tag):
    L=math.dist(p0,p1); k=max(1,round(L/BLOCK)); cuts=[(0,False)]
    for i in range(1,k): cuts+=[(L*i/k-AISLE/2,True),(L*i/k+AISLE/2,False)]
    for d,a in cuts: st.append((p0[0]+(p1[0]-p0[0])*d/L,p0[1]+(p1[1]-p0[1])*d/L,n[0],n[1],a,tag))
def corner(cx,cy,a0,a1,tag,k=8):
    for i in range(k): a=a0+(a1-a0)*i/k; st.append((cx+RC*math.cos(a),cy+RC*math.sin(a),math.cos(a),math.sin(a),False,tag))
straight((-IX,NEAR),(-IX,IY-RC),(-1,0),'end'); corner(-IX+RC,IY-RC,math.pi,math.pi/2,'away')
straight((-IX+RC,IY),(IX-RC,IY),(0,1),'far');   corner(IX-RC,IY-RC,math.pi/2,0,'cornerR')
straight((IX,IY-RC),(IX,NEAR),(1,0),'end'); st.append((IX,NEAR,1,0,False,'stop'))
at=lambda s,r,z:(s[0]+s[2]*r,s[1]+s[3]*r,z)
# ---- 断面 (外へ r, 高さ z, 次の面の材質)。seat は通路ではコンクリートになる ----
prof=[(0,0,'stand_concrete'),(0,.22,'stand_club1'),(0,.80,'stand_concrete'),(0,.95,'stand_concrete'),(.12,.95,'stand_concrete'),(.12,.75,'stand_concrete')]
r,z=1.0,.75; tread=[]
for i in range(ROWS):
    prof.append((r,z,'stand_seat')); z+=RISE; prof.append((r,z,'stand_concrete')); tread.append((r+.40,z)); r+=T
RB,ZB=r+.9,z
prof+=[(RB,ZB,'stand_dark'),(RB,8.6,'stand_roof'),(RB+.25,8.6,'stand_concrete'),(RB+.25,0,None)]
stand=Mesh('match_stand')
for a,b in zip(st,st[1:]):
    for p,q in zip(prof,prof[1:]):
        k=p[2]; k='stand_concrete' if k=='stand_seat' and a[4] else k
        stand.quad([at(a,p[0],p[1]),at(b,p[0],p[1]),at(b,q[0],q[1]),at(a,q[0],q[1])],k)
for s,flip in((st[0],0),(st[-1],1)):             # 手前の切り口
    pts=[(p[0],p[1]) for p in prof]
    for p,q in zip(pts,pts[1:]):
        if q[0]-p[0]<1e-6: continue
        zt=min(p[1],q[1]) if p[1]<8 else 8.6
        f=[at(s,p[0],0),at(s,q[0],0),at(s,q[0],zt),at(s,p[0],zt)]; stand.quad(f[::-1] if flip else f,'stand_dark')
if ROOF:
    roof=Mesh('match_roof'); rf=[(3.4,9.0),(3.4,9.65),(RB+.7,8.95),(RB+.7,8.6)]
    for a,b in zip(st,st[1:]):
        for (p,q,k) in((rf[0],rf[1],'stand_club1'),(rf[1],rf[2],'stand_roof'),(rf[2],rf[3],'stand_roof'),(rf[3],rf[0],'stand_dark')):
            roof.quad([at(a,*p),at(b,*p),at(b,*q),at(a,*q)],k)
    for s,flip in((st[0],0),(st[-1],1)): f=[at(s,*p) for p in(rf[0],rf[3],rf[2],rf[1])]; roof.quad(f[::-1] if flip else f,'stand_club1')
    roof.done()
stand.done()
# ---- 観客: 1人＝板1枚。UV2 = (動きのずれ, 席が埋まる順番)。どれも 0〜1 の乱数 ----
crowd=Mesh('match_crowd'); PW,PH=.80,1.60; prev=-1; n=0
for i,(rr,zz) in enumerate(tread):
    for a,b in zip(st,st[1:]):
        if a[4]: continue
        p,q=np.array(at(a,rr,zz)),np.array(at(b,rr,zz)); L=np.linalg.norm(q-p); d=(q-p)/L
        cn=a[5] in('away','cornerR'); m=max(1,int(round(L/SPACE))) if cn else int((L-.1)/SPACE)
        for j in range(m):
            c=p+d*(L*(j+.5)/m+R.uniform(-.06,.06)); f=np.array([c[0]*.35-c[0],-24-c[1]]); f/=np.linalg.norm(f); u=np.array([-f[1],f[0],0])*PW/2
            u=-u if u[0]<0 else u
            w=int(R.integers(0,8)); w=(w+1)%8 if w==prev else w; prev=w; h=PH*R.uniform(.94,1.05); up=np.array([0,0,h]); U0,U1=w/8+.002,(w+1)/8-.002
            crowd.quad([tuple(c-u),tuple(c+u),tuple(c+u+up),tuple(c-u+up)],'crowd_away' if a[5]=='away' else 'crowd_home',((U0,.002),(U1,.002),(U1,.498),(U0,.498)),(R.random(),R.random())); n+=1
crowd.done(True); print('people',n)
# ---- 看板 ----
ads=Mesh('match_ads'); AH,AT=.58,.10; k=0
def board(p0,p1,nrm):
    global k
    a,b=np.array([*p0,0.]),np.array([*p1,0.]); o=np.array([*nrm,0.]); z=np.array([0,0,1.]); e=(b-a)/np.linalg.norm(b-a)*.03; a=a+e; b=b-e; bk=-o*AT
    v0,v1=1-(k%4+1)/4+.004,1-(k%4)/4-.004; k+=1; t=lambda *x:[tuple(i) for i in x]; lo,hi=z*.03,z*AH
    ads.quad(t(a+lo,b+lo,b+hi+bk*.35,a+hi+bk*.35),'ad_board',((0,v0),(1,v0),(1,v1),(0,v1)))
    ads.quad(t(a+hi+bk*.35,b+hi+bk*.35,b+hi+bk,a+hi+bk),'ad_back'); ads.quad(t(b+bk,a+bk,a+hi+bk,b+hi+bk),'ad_back')
    ads.quad(t(a+bk,a+lo,a+hi+bk*.35,a+hi+bk),'ad_back'); ads.quad(t(b+lo,b+bk,b+hi+bk,b+hi+bk*.35),'ad_back')
for i in range(10): board((-21+4.2*i,HY+2.2),(-21+4.2*(i+1),HY+2.2),(0,-1))
for i in range(6): board((HX+3.0,12.6-4.2*i),(HX+3.0,12.6-4.2*(i+1)),(-1,0))
for i in range(6): board((-HX-3.0,-12.6+4.2*i),(-HX-3.0,-12.6+4.2*(i+1)),(1,0))
ads.done()
# 面の向きをそろえて確かめる（席・屋根は断面の順で決まるので法線で検査）
def flip_if(o,test):
    me=o.data; bad=[p.index for p in me.polygons if not test(p)]
    if bad:
        import bmesh; bm=bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bmesh.ops.reverse_faces(bm,faces=[bm.faces[i] for i in bad]); bm.to_mesh(me); bm.free()
    print(o.name,'flipped',len(bad),'/',len(me.polygons))
from mathutils import Vector
def out(p):                                      # 外向きの方向
    x,y=p.center.x,p.center.y; cx=max(-IX+RC,min(IX-RC,x)); cy=min(IY-RC,y); return Vector((x-cx,y-cy,0)).normalized()
def st_ok(p):
    n=p.normal; rr=(p.center.xy-Vector((max(-IX+RC,min(IX-RC,p.center.x)),min(IY-RC,p.center.y)))).length-RC
    if abs(n.y)>.99 and abs(p.center.y-NEAR)<1e-3: return n.y<0
    if abs(n.z)>.5: return n.z>0
    d=n.dot(out(p)); return d>0 if (rr>RB+.2 or abs(rr-.12)<.02) else d<0
flip_if(bpy.data.objects['match_stand'],st_ok)
def rf_ok(p):
    n=p.normal
    if abs(p.center.y-NEAR)<1e-3 and abs(n.y)>.99: return n.y<0
    if abs(n.z)>.5: return (n.z>0)==(MAT['stand_dark']!=p.id_data.materials[p.material_index])
    return n.dot(out(p))*(1 if p.id_data.materials[p.material_index]==MAT['stand_roof'] else -1)>0
if ROOF: flip_if(bpy.data.objects['match_roof'],rf_ok)
flip_if(bpy.data.objects['match_crowd'],lambda p:p.normal.y<0)

# ==== 絵 ====
def ctx(w,h,fmt=cairo.FORMAT_ARGB32): s=cairo.ImageSurface(fmt,w,h); return s,cairo.Context(s)
def rgb(h): return [int(h[i:i+2],16)/255 for i in(1,3,5)]
S=2; W,H=1024*S,512*S; sf,c=ctx(W,H); ms,mc=ctx(W,H); LINE='#4A3B3A'
HAIR=['#5A3A2A','#2C2A30','#C98F45','#7A4632','#3A3336','#A8673A','#8A8C94','#4B3128']
SHIRT=['club','club','#F2F2F2','club','club','#46506A','club','#E9C46A']
STYLE=[0,1,2,3,1,2,0,3]
def person(i,row):
    x=(i+.5)*128*S; base=(row+1)*256*S; q=100*S/1.0*1.0; q=160*S  # 1.0(背の高さ)=160px（1.6 = 256px）
    P=lambda u,v:(x+u*q,base-v*q)
    def shape(path,fill,mask=False,lw=2.2):
        for cc in(c,mc):
            cc.new_path(); path(cc); cc.close_path()
            if cc is c: cc.set_source_rgb(*rgb(fill)); cc.fill_preserve(); cc.set_source_rgb(*rgb(LINE)); cc.set_line_width(lw*S); cc.set_line_join(cairo.LINE_JOIN_ROUND); cc.stroke()
            else: cc.set_source_rgb(*([1,1,1] if mask else [0,0,0])); cc.fill_preserve(); cc.set_line_width(lw*S); cc.set_source_rgb(0,0,0); cc.stroke()
    def poly(*pp): return lambda cc:[(cc.move_to if k==0 else cc.line_to)(*P(*p)) for k,p in enumerate(pp)]
    def ell(u,v,a,b,a0=0,a1=2*math.pi):
        def f(cc):
            cc.save(); cc.translate(*P(u,v)); cc.scale(a*q,b*q); cc.arc(0,0,1,a0,a1); cc.restore()
        return f
    sk='#F8D7BE'; club=SHIRT[i]=='club'; sh='#FFFFFF' if club else SHIRT[i]
    shape(poly((-.13,.0),(-.13,.2),(.13,.2),(.13,.0),(.02,0),(0,.1),(-.02,0)),'#3B4252')
    if row==0:                                   # row 0 は絵の上半分 = 腕を上げた姿
        for s in(-1,1): shape(poly((s*.12,.40),(s*.27,.88),(s*.35,.86),(s*.20,.33)),sh,club); shape(ell(s*.32,.92,.055,.055),sk)
    else:
        for s in(-1,1): shape(poly((s*.12,.42),(s*.23,.22),(s*.17,.17),(s*.08,.30)),sh,club); shape(ell(s*.19,.18,.045,.045),sk)
    shape(poly((-.15,.17),(-.15,.42),(.15,.42),(.15,.17)),sh,club)
    if i%3==0:                                   # マフラー
        shape(poly((-.14,.42),(-.14,.355),(.14,.355),(.14,.42)),'#FFFFFF',True); shape(poly((.04,.36),(.04,.22),(.11,.22),(.11,.36)),'#FFFFFF',True)
    hc=HAIR[i]; sty=STYLE[i]
    if sty==2: shape(poly((-.29,.72),(-.31,.40),(-.17,.34),(.17,.34),(.31,.40),(.29,.72)),hc)
    shape(ell(0,.70,.285,.31),hc); shape(ell(0,.62,.245,.215),sk)
    if sty==0: hairf=poly((-.27,.68),(-.17,.76),(-.05,.69),(.07,.77),(.17,.69),(.27,.68),(.24,.92),(0,1.01),(-.24,.92))
    elif sty==1: hairf=poly((-.27,.66),(-.20,.79),(.05,.80),(.22,.76),(.27,.66),(.25,.92),(.10,1.04),(-.05,.99),(-.22,.93))
    elif sty==2: hairf=poly((-.28,.56),(-.22,.70),(-.08,.71),(.08,.71),(.22,.70),(.28,.56),(.26,.90),(0,1.01),(-.26,.90))
    else: hairf=poly((-.27,.60),(-.18,.78),(0,.72),(.20,.78),(.27,.60),(.25,.92),(0,1.02),(-.25,.92))
    shape(hairf,hc)
    c.set_source_rgb(*rgb('#3A2C2C'))
    for s in(-1,1): c.new_path(); ell(s*.105,.60,.028,.045)(c); c.fill()
    c.set_source_rgba(.95,.45,.45,.45)
    for s in(-1,1): c.new_path(); ell(s*.165,.535,.035,.02)(c); c.fill()
    c.new_path()
    if row==0: ell(0,.525,.05,.055,0,math.pi)(c); c.set_source_rgb(*rgb('#B23A3A')); c.fill()
    else: ell(0,.535,.035,.02,0,math.pi)(c); c.set_source_rgb(*rgb('#8A4A44')); c.set_line_width(2.2*S); c.stroke()
for row in(0,1):
    for i in range(8): person(i,row)
def arr(s): a=np.ndarray((H,W,4),np.uint8,s.get_data()).copy(); return a[...,[2,1,0,3]]
a=arr(sf).astype(np.float32); al=a[...,3:]/255; a=a.reshape(H//S,S,W//S,S,4).mean((1,3)); m=arr(ms)[...,0].astype(np.float32).reshape(H//S,S,W//S,S).mean((1,3))
A=a[...,3:4]; rgbv=np.where(A>0,a[...,:3]*255/np.maximum(A,1),0)
import cv2                                          # 透明な所にも近くの色を広げ、ふちの黒ずみを防ぐ
hole=(A[...,0]<8).astype(np.uint8); _,lab=cv2.distanceTransformWithLabels(hole,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL); ys,xs=np.where(hole==0); lut=np.zeros((lab.max()+1,2),int); lut[lab[ys,xs]]=np.c_[ys,xs]; q_=lut[lab]; rgbv=rgbv[q_[...,0],q_[...,1]]
Image.fromarray(np.dstack([rgbv,A]).clip(0,255).round().astype(np.uint8),'RGBA').save(OUT+'/match_crowd.png')
Image.fromarray(m.clip(0,255).round().astype(np.uint8)).save(OUT+'/match_crowd_mask.png')
sf,c=ctx(1024,512)
FONT=os.environ.get('ADFONT','Poppins'); c.select_font_face(FONT,cairo.FONT_SLANT_ITALIC,cairo.FONT_WEIGHT_BOLD)
def ballicon(x,y,r):
    c.set_source_rgb(1,1,1); c.arc(x,y,r,0,7); c.fill(); c.set_source_rgb(.1,.14,.25); penta=lambda X,Y,q,t:[(c.move_to if k==0 else c.line_to)(X+q*math.sin(t+k*2*math.pi/5),Y-q*math.cos(t+k*2*math.pi/5)) for k in range(5)]
    c.save(); c.arc(x,y,r,0,7); c.clip(); penta(x,y,r*.38,0); c.fill()
    for k in range(5): t=k*2*math.pi/5; penta(x+r*.98*math.sin(t),y-r*.98*math.cos(t),r*.36,t+math.pi); c.fill()
    c.restore()
for k,(txt,bg,fg,ac) in enumerate((('SL SPORTS','#14264B','#FFFFFF','#E2B33C'),('SOCCER LIFE','#FFFFFF','#14264B','#3E9B57'),('GO FOR GOAL!','#3E9B57','#FFFFFF','#F6E27A'),('MATCH DAY LIVE','#E2B33C','#14264B','#FFFFFF'))):
    y=k*128; c.set_source_rgb(*rgb(bg)); c.rectangle(0,y,1024,128); c.fill(); c.set_source_rgb(*rgb(ac))
    for x in(0,944): c.move_to(x+20,y+128); c.line_to(x+50,y); c.line_to(x+80,y); c.line_to(x+50,y+128); c.fill()
    c.set_font_size(88); e=c.text_extents(txt); sc=min(1,690/e[2]); c.set_font_size(88*sc); e=c.text_extents(txt); x0=512-(e[2]+110)/2
    ballicon(x0+40,y+64,40); c.set_source_rgb(*rgb(fg)); c.move_to(x0+110-e[0],y+64-e[1]-e[3]/2); c.show_text(txt)
Image.fromarray(np.ndarray((512,1024,4),np.uint8,sf.get_data())[...,[2,1,0]].copy()).save(OUT+'/ad_board.png')
bpy.context.scene.unit_settings.scale_length=1
bpy.ops.export_scene.fbx(filepath=OUT+'/match_stand.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_UNITS',axis_forward='Z',axis_up='Y',bake_space_transform=True,use_mesh_modifiers=False,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
