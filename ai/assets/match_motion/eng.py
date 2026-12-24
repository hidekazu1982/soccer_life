import numpy as np,ctypes,math
from PIL import Image
D='/home/claude/motion/';RS='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/';AS='/mnt/user-data/uploads/soccer_life/ai/assets/T-049/'
lib=ctypes.CDLL(D+'ras.so');fp=lambda a:None if a is None else a.ctypes.data_as(ctypes.c_void_p)
BN=['hips','spine','head','upperarm.L','forearm.L','upperarm.R','forearm.R','thigh.L','shin.L','thigh.R','shin.R','foot.L','foot.R','hand.L','hand.R']
PAR=[-1,0,1,1,3,1,5,0,7,0,9,8,10,4,6]
HD=np.array([[0,0,.19],[0,0,.29],[0,0,.42],[.125,0,.37],[.19,0,.3],[-.125,0,.37],[-.19,0,.3],[.062,0,.19],[.062,0,.1],[-.062,0,.19],[-.062,0,.1],[.062,.012,.045],[-.062,.012,.045],[.232,0,.255],[-.232,0,.255]],float)
def R(ax,deg):
    ax=np.asarray(ax,float);ax=ax/np.linalg.norm(ax);a=math.radians(deg);K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]])
    return np.eye(3)+math.sin(a)*K+(1-math.cos(a))*K@K
X,Y,Z=(1,0,0),(0,1,0),(0,0,1)
def load(n): return {k:v for k,v in np.load(D+n,allow_pickle=True).items()}
body=load('body.npz');face=load('face.npz')
_c=face['V'][face['T']][:,:,2].min(1)>.445;face['T']=face['T'][_c];face['UV']=face['UV'][np.repeat(_c,3)]
hair={h:load('hair_%s.npz'%h) for h in ['m03','m05','w01','w05','w08']}
FP=load('adv_face.npz');BP=load('adv_brow.npz')
# --- 15 bones: split feet and hands
W=np.zeros((len(body['V']),15));W[:,:11]=body['W'];W/=W.sum(1,keepdims=True)
sm=lambda e0,e1,x:(lambda t:t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
V=body['V'].astype(float)
for sh,ft in((8,11),(10,12)):
    k=1-sm(.034,.062,V[:,2]);m=W[:,sh]*k;W[:,ft]=m;W[:,sh]-=m
for fo,ha,s in((4,13,1),(6,14,-1)):
    d=np.array([s*.0651,0,-.07]);d/=np.linalg.norm(d);k=sm(-.012,.012,(V-HD[ha])@d);m=W[:,fo]*k;W[:,ha]=m;W[:,fo]-=m
# shirt side vertices that were stuck to the arms -> spine
for s_,(u_,f_,h_) in((1,(3,4,13)),(-1,(5,6,14))):
    q=V-np.array([s_*.125,0,.37]);d=np.array([s_*.0651,0,-.07]);d/=np.linalg.norm(d);n_=np.array([-d[2]*s_,0,d[0]*s_])
    al=q@d;pe=q@n_
    lim=-.062-.0*al;bad=(1-sm(-.070,-.055,pe))*(V[:,0]*s_>0)
    for b in(u_,f_,h_): m=W[:,b]*bad;W[:,b]-=m;W[:,1]+=m
def tex(p,recol=None):
    a=np.asarray(Image.open(p).convert('RGBA')).copy()
    if recol: a=recol(a)
    return np.ascontiguousarray(a)
def kit(c1,c2,c3,boot=(33,33,41)):
    def f(a):
        x=a[...,:3].astype(np.float32);mx=x.max(-1);mn=x.min(-1);r,g,b=x[...,0],x[...,1],x[...,2]
        sat=(mx-mn)>.55*np.maximum(mx,1)
        for cond,c in(((r>g*1.8)&(r>b*1.8),c1),((g>r*1.8)&(g>b*1.8),c2),((b>r*1.8)&(b>g*1.8),c3),((r>g*1.8)&(b>g*1.8),boot)):
            m=cond&sat;l=(mx/255)[...,None];y=np.array(c,np.float32)*(.35+.65*l);x[m]=y[m]
        a[...,:3]=np.clip(x,0,255);return a
    return f
Tface={'m':tex(RS+'Load3D/char2_face_m.png'),'w':tex(RS+'Load3D/char2_face_w.png')}
Thair={h:tex(RS+'Adv/adv_hair_%s.png'%h) for h in hair}
_k={}
import csv
FD=RS+'Adv/Face/';PARTS={r['id']:tuple(int(r[k]) for k in'xywh') for r in csv.DictReader(open(RS+'Adv/AdvFaceParts.csv',encoding='utf-8-sig'))}
# 名前: 目, 眉, 眉の上下, 口, しるし
FACES=dict(normal=('normal','01',0,'normal',''),focus=('normal','05',0,'hen',''),shout=('normal','05',0,'rage',''),kick=('rage','05',0,'rage',''),call=('normal','01',-20,'laugh',''),
 smile=('smile','01',0,'laugh','blush'),sparkle=('sparkle','01',0,'laugh',''),surprise=('surprise','01',-30,'scream_square','sweat_surprise'),dive=('squeeze','05',0,'scream_square',''),
 tear=('teary','06',0,'wobble','teary_drip'),wail=('squeeze','06',0,'scream_square','wail'),closed=('closed','06',0,'wobble',''),relief=('smile','01',0,'open_small','blush'))
_f={}
def part(cv,id,dy=0):
    x,y,w,h=PARTS[id];im=Image.open(FD+id+'.png').convert('RGBA').resize((w,h),Image.LANCZOS);l=Image.new('RGBA',(1024,1024));l.paste(im,(x,y+dy));return Image.alpha_composite(cv,l)
def Tf(name):
    if name not in _f:
        e_,b_,dy,m_,k_=FACES[name];c=part(Image.new('RGBA',(1024,1024)),'face_base');c=part(c,'eyes_'+e_);c=part(c,'mouth_'+m_)
        if k_:c=part(c,'mark_'+k_)
        a=np.asarray(c).copy();v=1-(np.arange(1024)+.5)/1024;a[...,3]=(a[...,3]*sm(0,.06,v)[:,None]).astype('u1')
        _f[name]=(np.ascontiguousarray(a),np.ascontiguousarray(np.asarray(part(Image.new('RGBA',(1024,1024)),'brow_'+b_,dy)).copy()))
    return _f[name]
def Tbody(c):
    if c not in _k:_k[c]=tex(RS+'Adv/adv_body.png',kit(*c))
    return _k[c]
# smooth normals for outline
def vn(m):
    v=m['V'].astype(float);t=m['T'];n=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]);o=np.zeros_like(v)
    for i in range(3):np.add.at(o,t[:,i],n)
    key=np.round(v,5);u,inv=np.unique(key,axis=0,return_inverse=True);s=np.zeros((len(u),3));np.add.at(s,inv.ravel(),o);o=s[inv.ravel()]
    return o/(np.linalg.norm(o,axis=1,keepdims=True)+1e-12)
for m in [body,*hair.values()]: m['VN']=vn(m)
PRM='px py pz pp pr pyaw sp sr sy hp hr hy aLs aLr aLe aRs aRr aRe lLs lLo lLk lLf lLt lRs lRo lRk lRf lRt'.split()
NEU=dict.fromkeys(PRM,0.);NEU.update(aLr=16,aRr=16,aLe=12,aRe=12)
def fk(p,ground=True):
    L=[np.eye(3)]*15
    L[0]=R(Z,p['pyaw'])@R(Y,p['pr'])@R(X,p['pp'])
    L[1]=R(Z,p['sy'])@R(Y,p['sr'])@R(X,p['sp'])
    L[2]=R(Z,p['hy'])@R(Y,p['hr'])@R(X,p['hp'])
    for s,u,f,a in((1,3,4,'aL'),(-1,5,6,'aR')):
        # rest is 43deg from down; raise r, swing forward +
        L[u]=R(X,-p[a+'s'])@R(Y,-s*(p[a+'r']-43))
        d=np.array([s*.0651,0,-.07]);L[f]=R(np.cross(d,(0,-1,0)),p[a+'e'])
    for s,t,k,ft,a in((1,7,8,11,'lL'),(-1,9,10,12,'lR')):
        L[t]=R(X,-p[a+'s'])@R(Y,-s*p[a+'o'])@R(Z,s*p[a+'t'])
        L[k]=R(X,p[a+'k']);L[ft]=R(X,p[a+'f'])   # f + : toe down
    G=[None]*15;T=[None]*15
    for i in range(15):
        if PAR[i]<0:G[i]=L[i];T[i]=HD[i]-0
        else:q=PAR[i];G[i]=G[q]@L[i];T[i]=T[q]+G[q]@(HD[i]-HD[q])
    A=np.array([T[i]-G[i]@HD[i] for i in range(15)]);G=np.array(G)
    if ground:
        v=skin(V[::3],W[::3],G,A);A=A+np.array([p['px'],-p['pz'],p['py']-v[:,2].min()])
    return G,A,L
def skin(v,w,G,A):
    M=np.einsum('vb,bij->vij',w,G);return np.einsum('vij,vj->vi',M,v)+w@A
def pt(G,A,b,x):return G[b]@np.asarray(x,float)+A[b]
# ---- curves
def pchip(ts,vs,t,loop=None):
    ts=np.asarray(ts,float);vs=np.asarray(vs,float)
    if loop:
        t=t%loop
        if ts[-1]<loop-1e-6: ts=np.append(ts,loop+ts[0]);vs=np.append(vs,vs[0])
        T0=ts[-1]-ts[0]
        ts=np.concatenate([ts[:-1]-T0,ts,ts[1:]+T0]);vs=np.concatenate([vs[:-1],vs,vs[1:]])
    if t<=ts[0]:return vs[0]
    if t>=ts[-1]:return vs[-1]
    h=np.diff(ts);d=np.diff(vs)/h;m=np.zeros(len(ts))
    for i in range(1,len(ts)-1):
        if d[i-1]*d[i]>0:w1=2*h[i]+h[i-1];w2=h[i]+2*h[i-1];m[i]=(w1+w2)/(w1/d[i-1]+w2/d[i])
    i=np.searchsorted(ts,t)-1;s=(t-ts[i])/h[i]
    return (2*s**3-3*s*s+1)*vs[i]+(s**3-2*s*s+s)*h[i]*m[i]+(-2*s**3+3*s*s)*vs[i+1]+(s**3-s*s)*h[i]*m[i+1]
class Clip:
    def __init__(s,name,dur,loop,keys,**meta):
        s.name,s.dur,s.loop,s.meta=name,dur,loop,meta
        s.tr={}
        for t,kw in keys:
            for k,v in kw.items(): assert k in NEU,k;s.tr.setdefault(k,[]).append((t,v))
    def at(s,t):
        p=dict(NEU)
        for k,l in s.tr.items():p[k]=float(pchip([a for a,_ in l],[b for _,b in l],t,s.dur if s.loop else None))
        return p
def mix(a,b,w):return {k:a[k]*(1-w)+b[k]*w for k in a}
def mirror(p):
    q=dict(p)
    for k in PRM:
        if k[:2] in('aL','lL'):o=k[0]+'R'+k[2:];q[k],q[o]=p[o],p[k]
    for k in('px','pr','pyaw','sr','sy','hr','hy'):q[k]=-p[k]
    return q
# ---- renderer
SKSH=np.array([.80,.64,.70],'f');HSH=np.array([.60,.60,.80],'f')
class Scene:
    def __init__(s,W_,H_,eye,at,fov,sky=(.62,.80,.95)):
        s.W,s.H=W_,H_;s.eye=np.array(eye,float);f=np.array(at,float)-s.eye;f/=np.linalg.norm(f);r=np.cross(f,(0,0,1));r/=np.linalg.norm(r);u=np.cross(r,f)
        s.M=np.stack([r,u,f]);s.f=H_/2/math.tan(math.radians(fov)/2)
        s.col=np.zeros((H_,W_,3),'u1');s.col[:]=(np.array(sky)*255).astype('u1');s.z=np.full((H_,W_),1e9,'f');s.st=np.zeros((H_,W_),'u1')
        s.Lw=np.array([-.45,-.62,.72]);s.Lw/=np.linalg.norm(s.Lw)
    def tri(s,P3,rgb,UV=None,N=None,tex=None,shade=None,mode=0,cull=1,bias=0.,L=None):
        C=np.ascontiguousarray((P3.reshape(-1,3)-s.eye)@s.M.T,'f');Lc=np.ascontiguousarray(s.M@(s.Lw if L is None else L),'f')
        UV=None if UV is None else np.ascontiguousarray(UV,'f')
        if N is not None:N=np.ascontiguousarray(N@s.M.T,'f')
        rgb=np.asarray(rgb,'f');sh=None if shade is None else np.asarray(shade,'f')
        lib.draw(len(C)//3,fp(C),fp(UV),fp(N),s.W,s.H,ctypes.c_float(s.f),fp(s.col),fp(s.z),fp(s.st),fp(tex),0 if tex is None else tex.shape[1],0 if tex is None else tex.shape[0],fp(rgb),fp(sh),fp(Lc),mode,cull,ctypes.c_float(bias))
    def char(s,p,pos=(0,0,0),yaw=0,kitc=((30,90,200),(245,245,250),(30,90,200)),hs='m03',hcol=(.75,.50,.36),fc='normal'):
        G,A,_=fk(p);Q=R(Z,yaw);pos=np.array(pos,float)
        w=lambda v:v@Q.T+pos
        b=skin(V,W,G,A);Mv=np.einsum('vb,bij->vij',W,G);bn=np.einsum('vij,vj->vi',Mv,body['VN'])@Q.T
        Mt=Mv[body['T'].reshape(-1)];cn=np.einsum('vij,vj->vi',Mt,body['N'].astype(float))@Q.T
        wb=w(b);Hh=G[2]@Q.T if 0 else Q@G[2];ho=Q@A[2]+pos
        hd=hair[hs];hv=hd['V']@Hh.T+ho;fv=FP['V']@Hh.T+ho;bv=BP['V']@Hh.T+ho
        # shadow
        for v,m in((wb,body),(hv,hd)):
            q=v-s.Lw*((v[:,2:]-.004)/s.Lw[2]);s.sh.append(q[m['T'].reshape(-1)])
        s.q.append((wb,bn,cn,hv,hd['VN']@Hh.T,hd['N']@Hh.T,fv,hd,Tbody(kitc),Thair[hs],np.array(hcol),Tf(fc),bv))
        return lambda bone,x:Q@pt(G,A,bone,x)+pos
    def begin(s):s.sh=[];s.q=[]
    def flush(s):
        for q in s.sh:s.tri(q,(.70,.72,.80),mode=3,cull=0,bias=.02)
        for wb,bn,cn,hv,hn,hcn,fv,hd,tb,th,hc,tf,bv in s.q:
            bt,ht=body['T'].reshape(-1),hd['T'].reshape(-1)
            s.tri(wb[bt],(1,1,1),body['UV'],cn,tb,SKSH)
            s.tri(fv[FP['T'].reshape(-1)],(1,1,1),FP['UV'],None,tf[0],mode=4,cull=1,bias=.016)
            s.tri(hv[ht],hc*1.7,hd['UV'],hcn,th,HSH,cull=0)
            s.tri(bv[BP['T'].reshape(-1)],np.minimum(1,hc*.9+.05),BP['UV'],None,tf[1],mode=5,cull=1,bias=.016)
            s.tri((wb+bn*.0045)[bt],(.50,.35,.30),mode=1,cull=2)
            s.tri((hv+hn*.0065)[ht],hc*.45,mode=1,cull=2)
    def ball(s,c,r=.11,rot=None):
        s.tri(BALL[0]*r+np.array(c),(1,1,1),None,BALL[0],None,(.72,.76,.88))
        rot=np.eye(3) if rot is None else rot
        s.tri(BALL[1]@rot.T*r*1.03+np.array(c),(.12,.13,.18),mode=1,cull=1)
        s.tri(BALL[0]*(r+.006)+np.array(c),(.25,.27,.35),mode=1,cull=2)
        g=BALL[0]*r+np.array(c);s.tri(g-s.Lw*((g[:,2:]-.004)/s.Lw[2]),(.70,.72,.80),mode=3,cull=0,bias=.02)
    def img(s,w,h):
        return Image.fromarray(s.col).resize((w,h),Image.BOX)
def sphere():
    n,m=24,14;P=[]
    f=lambda i,j:np.array([math.sin(math.pi*j/m)*math.cos(2*math.pi*i/n),math.sin(math.pi*j/m)*math.sin(2*math.pi*i/n),math.cos(math.pi*j/m)])
    for j in range(m):
        for i in range(n):a,b,c,d=f(i,j),f(i,j+1),f(i+1,j+1),f(i+1,j);P+= [a,b,c,a,c,d]
    S=np.array(P);ph=(1+5**.5)/2;I=[];  # 12 pentagon patches
    for a in(-1,1):
        for b in(-ph,ph):I+=[(0,a,b),(a,b,0),(b,0,a)]
    Q=[]
    for c in I:
        c=np.array(c);c=c/np.linalg.norm(c);u=np.cross(c,(.3,.5,.81));u/=np.linalg.norm(u);v=np.cross(c,u)
        r=[c*math.cos(.34)+math.sin(.34)*(u*math.cos(k*2*math.pi/5)+v*math.sin(k*2*math.pi/5)) for k in range(6)]
        for k in range(5):Q+=[c,r[k],r[k+1]]
    return S,np.array(Q)
BALL=sphere()
hexc=lambda h:tuple(int(h[i:i+2],16)/255 for i in(1,3,5))
PC={'pitch_grass_a':'#A3CF6B','pitch_grass_b':'#92C25F','pitch_apron':'#84B556','pitch_line':'#FBFBF4','goal_post':'#FFFFFF','flag_pole':'#F4F4EE','flag_cloth':'#F2C230','stand_concrete':'#C9CEDA','stand_club1':'#1E5AC8','stand_seat':'#1E5AC8','stand_dark':'#5A6478','stand_roof':'#DDE2EA','ad_board':'#FFFFFF','ad_back':'#5A6478'}
_st=None
def stadium(s,nets=None,crowd=True):
    global _st
    if _st is None:
        g=tex(AS+'pitch_grass.png');n=tex(AS+'goal_net.png');ad=tex(AS+'ad_board.png')
        c=np.asarray(Image.open(AS+'match_crowd.png').convert('RGBA')).astype('f');mk=np.asarray(Image.open(AS+'match_crowd_mask.png').convert('L').resize((c.shape[1],c.shape[0]))).astype('f')[...,None]/255
        def cc(k):o=c.copy();o[...,:3]=o[...,:3]*(1-mk)+o[...,:3]*mk*np.array(k)/255;return np.ascontiguousarray(o.astype('u1'))
        _st=([(k,load(k+'.npz')) for k in['pitch_pitch_ground','pitch_goal_right_frame','pitch_corner_flags','pitch_goal_right_net']+(['stand_match_stand','stand_match_ads','stand_match_crowd','stand_match_roof'])],g,n,ad,cc((40,95,205)),cc((240,200,40)))
    L,g,n,ad,ca,cb=_st
    for k,m in L:
        for i,mn in enumerate(m['mats']):
            sel=m['mi']==i
            if not sel.any():continue
            P3=(nets if(nets is not None and k.endswith('net')) else m['V'].astype(float))[m['T'][sel].reshape(-1)];c3=np.repeat(sel,3);uv=m['UV'][c3];N=m['N'][c3]
            mn=str(mn)
            if mn=='goal_net':s.net=(P3,uv,n)
            elif mn.startswith('crowd'):
                s.tri(P3,(.93,.94,.98),uv,None,ca if mn=='crowd_home' else cb,mode=2,cull=0)
            elif mn.startswith('pitch') and mn!='pitch_line':s.tri(P3,hexc(PC[mn]),uv,None,g,cull=0)
            elif mn=='ad_board':s.tri(P3,(1,1,1),uv,None,ad,cull=0)
            else:s.tri(P3,hexc(PC.get(mn,'#cccccc')),None,N,None,(.80,.83,.92),cull=0)
def netdraw(s):
    P3,uv,n=s.net;s.tri(P3,(.97,.98,1),uv,None,n,mode=2,cull=0)
