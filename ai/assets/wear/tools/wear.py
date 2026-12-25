# ジャージ（スタッフ用）・私服（男性＝パーカー、女性＝ニットとキュロット）。頭と手は adv_body のまま、首から下を新しく作る。
# 道具は T-063 の suit.py を使う。座標は体の基準の形（x＝キャラの左、-y＝前、z＝上）
import sys;sys.path.insert(0,'/home/claude/suit')
import numpy as np,math,suit as S
from PIL import Image,ImageDraw
sm,lin,front,ring,strip,ell,w_torso,pr=S.sm,np.linspace,S.front,S.ring,S.strip,S.ell,S.w_torso,S.pr
D,O,NN=S.D,S.O,S.NN
WH=(250,249,247)
SKIN=(254,226,209)
COL=dict(
 suit=dict(jacket=(255,0,0),lapel=(188,0,0),edge=(110,0,0),trouser=(0,255,0),tie=(0,0,255),tied=(0,0,170),shoe=(255,0,255),sole=(28,26,30),shirt=WH,shirtd=(205,208,222),button=(38,34,38),pocketsq=WH),
 track=dict(jk=(255,0,0),jkd=(165,0,0),yoke=(0,0,255),pipe=WH,zip=(196,198,206),pants=(0,255,0),pantsd=(0,160,0),shoe=(255,0,255),shoed=(150,0,150),sole=(244,243,240),inner=(232,233,240)),
 hoodie=dict(jk=(238,0,0),jkd=(170,0,0),hood=(255,0,0),cord=WH,tee=(0,0,255),pants=(0,214,0),pantsd=(0,140,0),cuff=(0,255,0),shoe=(255,0,255),shoed=(150,0,150),sole=(244,243,240)),
 knit=dict(jk=(250,0,0),jkd=(186,0,0),shirt=WH,shirtd=(208,210,224),bow=(0,0,255),bowd=(0,0,170),skirt=(0,250,0),skirtd=(0,165,0),tights=(62,56,68),shoe=(255,0,255),shoed=(150,0,150),sole=(70,52,44)))
T0=np.array([-.052,-.045,-.030,-.012,.01,.035,.06,.085,.11,.13,.146]);RN0=np.array([.006,.018,.0315,.0415,.0465,.047,.0445,.041,.038,.0365,.036]);RY0=np.array([.006,.020,.034,.043,.047,.046,.0435,.0395,.036,.0345,.034]);CN=np.array([-.004,-.004,-.004,-.006,-.010,-.014,-.018,-.022,-.023,-.024,-.024]);CY=np.array([0,0,0,0,0,-.001,-.003,-.006,-.008,-.009,-.010])
def sleeve(m,sg,col,cuff,puff=0.,stripe=None,cap=None):
    SS=np.array([sg,1,1.]);bump=puff*np.exp(-((T0-.098)/.030)**2)
    RN,RY=RN0+bump,RY0+bump
    def at(t,k=1.,dr=0,n=24,a0=None,a1=None):
        c=O+D*t+NN*np.interp(t,T0,CN)+np.array([0,np.interp(t,T0,CY),0]);rn,ry=np.interp(t,T0,RN)*k+dr,np.interp(t,T0,RY)*k+dr
        A=[2*math.pi*i/n for i in range(n)] if a0 is None else lin(a0,a1,5)
        return [(c+NN*rn*math.cos(a)+np.array([0,1,0])*ry*math.sin(a))*SS for a in A]
    up,fo=(3,4) if sg>0 else(5,6)
    def w(P):
        t=(P*SS-O)@D;W=np.zeros((len(P),11));e=sm(.075,.118,t);h=.55*(1-sm(-.030,.012,t));W[:,fo]=e;W[:,up]=(1-e)*(1-h);W[:,1]=(1-e)*h;return W
    ax=D*SS
    old,m.tag=m.tag,'sleeve'
    m.grid([at(t) for t in list(np.concatenate([[-.052,-.045,-.038],lin(-.030,.132,13)]))],col,w,close=True)
    m.grid([at(.130,1,.001),at(.134,1,-.0015),at(.150,1,-.0025),at(.153,1,-.004),at(.150,1,-.009),at(.138,1,-.012)],cuff,w,close=True)
    if cap:m.grid([at(t,1,.0016) for t in lin(-.0515,.004,8)],cap,w,close=True)
    if stripe:
        for a,b in((.10,.27),(-.27,-.10)):m.grid([at(t,1,.0018,a0=a,a1=b) for t in lin(.008 if cap else -.02,.130,11)],stripe,w,flip=NN*SS)
    m.tag=old
def w_legs(sg,k0=.078,k1=.122):
    def w(P):
        W=np.zeros((len(P),11));th,sh=(7,8) if sg>0 else(9,10);k=sm(k0,k1,P[:,2]);W[:,sh]=1-k;W[:,th]=k;return W
    return w
LZ=np.array([.018,.028,.06,.10,.135,.165,.205]);LA0=np.array([.0475,.047,.0465,.049,.056,.063,.064]);LB0=np.array([.050,.0490,.0465,.0470,.054,.065,.069]);LC=np.array([-.010,-.0095,-.006,-.002,.002,.006,.006]);LX=np.array([.066,.066,.065,.064,.063,.0635,.064])
def leg(m,sg,col,z0,z1,LA=LA0,LB=LB0,hem=None,stripe=None,w=None):
    w=w or w_legs(sg);m.tag='leg'
    def lr(z,dr=0,n=26,a0=None,a1=None):
        A=[2*math.pi*i/n for i in range(n)] if a0 is None else lin(a0,a1,5)
        return [[sg*(np.interp(z,LZ,LX)+(np.interp(z,LZ,LA)+dr)*math.cos(a)),np.interp(z,LZ,LC)+(np.interp(z,LZ,LB)+dr)*math.sin(a),z] for a in A]
    m.grid([lr(z) for z in lin(z0,z1,13)],col,w,close=True)
    if hem:m.grid([lr(z0),lr(z0+.001,-.008),lr(z0+.012,-.014)],hem,w,close=True,flip=(0,0,-1))
    if stripe:
        for a,b in((.10,.26),(-.26,-.10)):m.grid([lr(z,.0018,a0=a,a1=b) for z in lin(z0+.004,.150,10)],stripe,w,flip=(sg,0,0))
    return lr
def shoe(m,sg,sneaker=True,shaft=0.):
    m.tag='leg'
    w=w_legs(sg)
    sr=lambda z,a,f,b,n=28:[[sg*(.066+a*math.copysign(abs(math.cos(t))**.9,math.cos(t))),(f+b)/2+(b-f)/2*math.sin(t),z] for t in[2*math.pi*i/n for i in range(n)]]
    h=.013 if sneaker else .009
    m.grid([sr(.0005,.00005,-.0231,-.0229),sr(.0005,.020,-.05,.008),sr(.0005,.041,-.083,.037),sr(.004,.0435,-.0865,.0395),sr(h,.0435,-.0865,.0395)],'sole',w,close=True)
    m.grid([sr(h-.001,.0415,-.0835,.0375),sr(.021,.0415,-.081,.0375),sr(.031,.0385,-.071,.036),sr(.040,.034,-.054,.033),sr(.048,.029,-.036,.029),sr(.050,.004,-.006,.002)],'shoe',w,close=True)
    if sneaker: # くつひも
        for z,y in((.0345,-.066),(.040,-.0565)):m.grid([[[sg*.066+x,y+e*.6-abs(x)*-.25,z+.0025+e*.35] for x in lin(-.016,.016,5)] for e in(-.0035,.0035)],'sole',w,flip=(0,-1,1))
    if shaft:m.grid([sr(z,a,-b-.008,b-.008) for z,a,b in((.030,.0395,.043),(.045,.0405,.0425),(shaft-.004,.0425,.0435),(shaft,.0415,.0425),(shaft-.006,.036,.037))],'shoe',w,close=True);m.grid([sr(z,.0435,-.0525,.0365) for z in(shaft-.008,shaft-.003)],'shoed',w,close=True)
def neck(m,col,rs):m.grid([[[r*math.cos(2*math.pi*i/30),-.004+r*.92*math.sin(2*math.pi*i/30),z] for i in range(30)] for r,z in rs],col,w_torso,close=True)
def torso(m,col,rib,z0=.148,rz=.168,off=0.):
    zz=sorted(set(list(lin(rz,.40,14))+[.409,.418,.424,.428]));m.grid([ring(z,off) for z in zz],col,w_torso,close=True)
    m.grid([ring(rz+.002,off+.0004),ring(rz-.002,off-.0035),ring((z0+rz)/2,off-.002),ring(z0,off-.0045),ring(z0+.002,-.014),ring(z0+.02,-.022)],rib,w_torso,close=True)
def track(m):
    m.tag='leg';pelvis(m,'pants');m.tag='torso'
    torso(m,'jk','jkd')
    m.grid([ring(z,.0022) for z in list(lin(.352,.40,6))+[.409,.418,.424,.428]],'yoke',w_torso,close=True)
    m.grid([ring(z,o) for z,o in((.3465,.001),(.3475,.0034),(.3525,.0034),(.3535,.001))],'pipe',w_torso,close=True)
    neck(m,'yoke',((.066,.414),(.070,.422),(.072,.434),(.0725,.447),(.0705,.4495),(.064,.447)));neck(m,'inner',((.065,.4475),(.061,.441),(.045,.436)))
    strip(m,list(lin(.150,.418,16)),lambda z:-.0032,lambda z:.0032,.0042,'zip',nx=2,back=-.001)
    m.grid([[[x,-.004-math.sqrt(max(0,(r*.92)**2-x*x))-.0016,z] for x in lin(-.0032,.0032,3)] for r,z in((.0695,.420),(.0715,.430),(.0728,.440),(.0728,.4475))],'zip',w_torso,flip=(0,-1,0))
    ell(m,front(0,.402,.007)+np.array([0,0,0]),(.0036,.003,.0075),'zip',w_torso)
    strip(m,list(lin(.300,.324,4)),lambda z:.058,lambda z:.084,.0030,'pipe',nx=3);strip(m,list(lin(.304,.320,3)),lambda z:.062,lambda z:.080,.0040,'yoke',nx=3)
    for sg in(1,-1):
        m.tag='torso'
        strip(m,list(lin(.190,.232,5)),(lambda z,s=sg:min(s*(.088-.35*(z-.19)),s*(.0925-.35*(z-.19)))),(lambda z,s=sg:max(s*(.088-.35*(z-.19)),s*(.0925-.35*(z-.19)))),.0030,'pipe',nx=2)
        sleeve(m,sg,'jk','jkd',stripe='pipe',cap='yoke');leg(m,sg,'pants',.026,.205,LA=LA0*np.array([.93,.96,1,1,1,1,1]),LB=LB0*np.array([.90,.95,1,1,1,1,1]),hem='pantsd',stripe='pipe');shoe(m,sg)
def hoodie(m):
    m.tag='leg';pelvis(m,'pants');m.tag='torso'
    torso(m,'jk','jkd',off=.002)
    neck(m,'tee',((.058,.402),(.060,.416),(.061,.426),(.060,.432),(.052,.433)))
    n=36;G=[]
    for i in range(n):   # フード：首のまわりの太い輪。後ろほど大きく垂れる
        a=2*math.pi*i/n;bk=(1+math.sin(a))/2;f=bk**1.5;r=.0135+.0165*f;cz=.413+.013*f;dx,dy=math.cos(a),math.sin(a);c=np.array([(.072+.008*f)*dx,-.004+(.070+.014*f)*dy,cz-.012*(1-bk)**3])
        G.append([c+np.array([dx,dy,0])*r*math.cos(b)+np.array([0,0,1])*r*(1.0+.25*f)*math.sin(b) for b in[2*math.pi*k/12 for k in range(12)]])
    G=np.array(G);G=np.concatenate([G,G[:1]]);C=G.mean(1,keepdims=True)
    # 輪は閉じた管なので、向きは管の中心から外
    q=np.concatenate([G,G[:,:1]],1)
    for i in range(n):m.grid(q[i:i+2],'hood',w_torso,cen=C[i:i+2].mean((0,1)))
    strip(m,list(lin(.186,.244,6)),lambda z:-(.074-.42*max(0,z-.206)),lambda z:.074-.42*max(0,z-.206),.0062,'jk',nx=8,side='jkd')
    for sg in(1,-1):
        m.tag='torso'
        strip(m,list(lin(.206,.244,4)),(lambda z,s=sg:min(s*(.074-.42*(z-.206)),s*(.070-.42*(z-.206)))),(lambda z,s=sg:max(s*(.074-.42*(z-.206)),s*(.070-.42*(z-.206)))),.0070,'jkd',nx=1)
        strip(m,list(lin(.322,.398,8)),(lambda z,s=sg:s*.019-.0026),(lambda z,s=sg:s*.019+.0026),.0072,'cord',nx=2);ell(m,front(sg*.019,.318,.006),(.0038,.0035,.007),'cord',w_torso)
        sleeve(m,sg,'jk','jkd',puff=.004);lr=leg(m,sg,'pants',.040,.205)
        m.grid([lr(.042,-.001),lr(.043,.0035),lr(.029,.0035),lr(.028,.001),lr(.030,-.008),lr(.040,-.012)],'cuff',w_legs(sg),close=True);shoe(m,sg)
        m.grid([lr(z,.0010,a0=-.05,a1=.05) for z in lin(.044,.150,8)],'pantsd',w_legs(sg),flip=(sg,0,0))
def knit(m):
    m.tag='leg';pelvis(m,'skirt');m.tag='torso'
    torso(m,'jk','jkd',z0=.158,rz=.180,off=.002)
    neck(m,'shirt',((.062,.402),(.063,.418),(.064,.428),(.064,.435),(.056,.437)));neck(m,'jkd',((.074,.414),(.078,.419),(.077,.425),(.071,.4265),(.064,.423)))
    for sg in(1,-1):
        m.tag='torso'
        zs=list(lin(.372,.421,8));p=lambda z,s=sg:s*(.004+.012*max(0,1-(z-.372)/.049));q=lambda z,s=sg:s*min(.030+.030*(z-.372)/.049,.84*pr(z)[0]);strip(m,zs,(p if sg>0 else q),(q if sg>0 else p),.0085,'shirt',nx=5,side='shirtd')
        c=front(sg*.019,.391,.0125);ell(m,c,(.0185,.0075,.0125),'bow',w_torso,nu=14,nv=8)
        strip(m,list(lin(.350,.388,5)),(lambda z,s=sg:min(s*(.002+.25*(.388-z)),s*(.012+.32*(.388-z)))),(lambda z,s=sg:max(s*(.002+.25*(.388-z)),s*(.012+.32*(.388-z)))),.0100,'bowd',nx=2,back=.004)
        sleeve(m,sg,'jk','jkd',puff=.008)
        w=w_legs(sg,.030,.070)
        CA=np.array([.067,.067,.067,.0665,.066,.065,.065]);CB=np.array([.050,.050,.050,.052,.059,.065,.069])
        lr=leg(m,sg,'skirt',.092,.205,LA=CA,LB=CB,w=w);m.grid([lr(.0925),lr(.0915,.0008),lr(.086,.0008),lr(.0855,-.002)],'skirtd',w,close=True);m.grid([lr(.0856,-.001),lr(.088,-.014),lr(.090,-.045)],'skirtd',w,close=True,flip=(0,0,-1))
        for a in(-1.05,-1.57,-2.09):m.grid([lr(z,.0010,a0=a-.022,a1=a+.022) for z in lin(.094,.150,6)],'skirtd',w,flip=(0,-1,0)) # ひだ
        leg(m,sg,'tights',.030,.150,LA=np.array([.034,.034,.036,.039,.046,.05,.05]),LB=np.array([.035,.035,.037,.041,.05,.06,.06]));shoe(m,sg,False,shaft=.066)
    m.tag='torso';ell(m,front(0,.391,.0165),(.0075,.0055,.0085),'bowd',w_torso)
def suit_(m):
    src=open(S.__file__).read();a=src.index('def build():');b=src.index('        # 足');src=src[a:b].replace('def build():\n    m=M();lin=np.linspace','def build(m):\n    lin=np.linspace')
    src=src.replace('((.063,.402),(.065,.418),(.069,.428),(.075,.438),(.080,.456),(.040,.460))','((.062,.402),(.063,.418),(.064,.428),(.064,.435),(.056,.437))').replace('VB+.156*.62,9','VB+.156*.648,9')
    g=dict(vars(S));exec(src,g);g['w_torso']=S.w_torso
    g['build'](m);m.tag='leg'
    pelvis(m,'trouser')
    for sg in(1,-1):
        lr=leg(m,sg,'trouser',.018,.205,hem='edge');w=w_legs(sg);m.grid([lr(z,.0010,a0=-1.60,a1=-1.54) for z in lin(.022,.15,8)],'edge',w,flip=(0,-1,0))
        sr=lambda z,a,f,b,n=26:[[sg*(.066+a*math.copysign(abs(math.cos(t))**.9,math.cos(t))),(f+b)/2+(b-f)/2*math.sin(t),z] for t in[2*math.pi*i/n for i in range(n)]]
        m.grid([sr(.0005,.00005,-.0201,-.0199),sr(.0005,.020,-.05,.008),sr(.0005,.040,-.080,.036),sr(.004,.0425,-.0835,.0385),sr(.009,.042,-.083,.038)],'sole',w,close=True)
        m.grid([sr(.008,.0405,-.0805,.0365),sr(.017,.0405,-.079,.0365),sr(.028,.0375,-.070,.035),sr(.038,.032,-.052,.031),sr(.046,.026,-.034,.026),sr(.048,.004,-.006,.002)],'shoe',w,close=True)
def pelvis(m,col):
    # 腰：すその下からのぞく所。足の付け根のすき間をふさぐ
    A=((.131,.0002,-.0052,-.0050),(.131,.040,-.028,.030),(.138,.080,-.042,.052),(.155,.102,-.053,.066),(.180,.112,-.064,.076),(.215,.114,-.080,.080))
    m.grid([[[a*math.copysign(abs(math.cos(t))**.85,math.cos(t)),(f+b)/2+(b-f)/2*math.copysign(abs(math.sin(t))**.85,math.sin(t)),z] for t in[2*math.pi*i/36 for i in range(36)]] for z,a,f,b in A],col,lambda P:np.eye(11)[np.zeros(len(P),int)],close=True)
def w_body(P):   # 胴は腰と背だけ。足には引っぱられない
    W=np.zeros((len(P),11));k=sm(.235,.325,P[:,2]);W[:,1]=k;W[:,0]=1-k;return W
S.w_torso=w_torso=w_body
strip.__defaults__=tuple(w_body if callable(d) and getattr(d,'__name__','')=='w_torso' else d for d in strip.__defaults__)
LIFT=dict(track=(.046,.030),hoodie=(.046,.030),knit=(.056,.034),suit=(.040,.014))
def finish(m,kind):
    # 首（はだ）：背から頭へなめらかにつながる
    def wn(P):
        W=np.zeros((len(P),11));k=sm(.425,.458,P[:,2]);W[:,2]=k;W[:,1]=1-k;return W
    m.tag='neck';m.grid([[[r*math.cos(2*math.pi*i/28),.002+r*math.sin(2*math.pi*i/28),z] for i in range(28)] for r,z in((.050,.395),(.049,.415),(.047,.435),(.047,.450),(.050,.470))],'skin',wn,close=True)
    f,b=LIFT[kind]
    for i,(p,t) in enumerate(zip(m.P,m.TG)):
        q=p.copy()
        if t!='leg':q[:,2]+=.021*sm(.36,.43,p[:,2])*(1-sm(.065,.125,abs(p[:,0])))   # 肩から首への坂を上げて、あごに近づける
        if t=='torso':q[:,2]+=(f+(b-f)*sm(-.09,.07,p[:,1]))*(1-sm(.150,.300,p[:,2]))   # すそを上げる（前を高く）
        m.P[i]=q
class MM(S.M):
    def __init__(s):super().__init__();s.TG=[];s.tag='torso'
    def grid(s,*a,**k):
        super().grid(*a,**k);s.TG+=[s.tag]*(len(s.P)-len(s.TG))
BUILD=dict(track=track,hoodie=hoodie,knit=knit,suit=suit_)
def assemble(kind):
    K=dict(COL[kind],skin=SKIN);S.SW=list(K);m=MM();BUILD[kind](m);finish(m,kind)
    B=S.B;BV,BW=S.BV,S.BW;T=B['T'];hw=BW[:,2];tl=np.zeros(len(BV))
    for sg,(a,b) in((1,(3,4)),(-1,(5,6))):k=(BW[:,a]+BW[:,b])>.5;tl[k]=((BV[k]*[sg,1,1]-O)@D)
    keep=(hw[T]>.5).all(1)|(tl[T]>.143).all(1)
    tx=np.asarray(Image.open(S.TEX).convert('RGB')).astype(int);H=len(tx);uv=B['UV'].reshape(-1,3,2)%1.0;cols=[tx[np.clip(((1-q[:,1])*H).astype(int),0,H-1),np.clip((q[:,0]*H).astype(int),0,H-1)] for q in(uv.mean(1),uv[:,0],uv[:,1],uv[:,2])]
    red=np.any([(q[:,0]>1.5*q[:,1])&(q[:,0]>1.5*q[:,2])|(q.max(1)<90) for q in cols],0)&(BV[T][:,:,2].max(1)<.47)&(BV[T][:,:,2].min(1)>.36);keep&=~red
    kc=np.repeat(keep,3);N=B['N'][kc].astype(float);U=B['UV'][kc].astype(float)
    s8=2048;im=Image.new('L',(s8//8,)*2,0);d=ImageDraw.Draw(im)
    for t in U.reshape(-1,3,2)%1.0:d.polygon([(x*s8/8,(1-y)*s8/8) for x,y in t],fill=255,outline=255)
    occ=np.asarray(im)>0;occ=occ.copy();n=12;best=[]
    for y in range(2,s8//8-n-2,3):
        for x in range(2,s8//8-n-2,3):
            if len(best)<len(K) and not occ[y-1:y+n+1,x-1:x+n+1].any():best.append((x,y));occ[y:y+n,x:x+n]=True
    assert len(best)==len(K)
    t=Image.open(S.TEX).convert('RGB');d=ImageDraw.Draw(t)
    for c,(x,y) in zip(S.SW,best):d.rectangle((x*8,y*8,(x+n)*8-1,(y+n)*8-1),fill=K[c])
    P=np.concatenate([BV[T[keep]].reshape(-1,3)]+m.P);N=np.concatenate([N]+m.N);Wt=np.concatenate([BW[T[keep]].reshape(-1,11)]+m.W);U=np.concatenate([U,np.repeat(np.array([((best[c][0]+n/2)*8/s8,1-(best[c][1]+n/2)*8/s8) for c in m.C]),3,0)])
    key=np.round(np.concatenate([P,Wt*.02],1)*20000).astype(int);_,ix,inv=np.unique(key,axis=0,return_index=True,return_inverse=True);inv=inv.ravel()
    return dict(V=P[ix],T=inv.reshape(-1,3),N=N,UV=U,W=Wt[ix]/Wt[ix].sum(1,keepdims=True)),t
