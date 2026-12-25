# スーツの体：頭と手は adv_body のまま、首から下を新しく作る。座標は体の基準の形（x＝キャラの左、-y＝前、z＝上）
import numpy as np,math
from PIL import Image,ImageDraw
sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1))
B=np.load('/home/claude/motion/body.npz');BV=B['V'].astype(float);BW=B['W'].astype(float);BW/=BW.sum(1,keepdims=True)
TEX='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/adv_body.png'
D=np.array([.0651,0,-.07]);D/=np.linalg.norm(D);O=np.array([.125,0,.37]);NN=np.array([-D[2],0,D[0]])
SW=['jacket','lapel','edge','trouser','tie','tied','shoe','sole','shirt','shirtd','button','pocketsq']
class M:
    def __init__(s):s.P=[];s.N=[];s.C=[];s.W=[]
    def grid(s,G,c,wf,close=False,flip=None,cen=None):
        G=np.asarray(G,float)
        if close:G=np.concatenate([G,G[:,:1]],1)
        J,I=G.shape[:2];du=np.gradient(G,axis=1);dv=np.gradient(G,axis=0)
        if close:du[:,0]=du[:,-1]=(G[:,1]-G[:,-2])/2
        n=np.cross(du,dv);ln=np.linalg.norm(n,axis=2,keepdims=True);n=np.where(ln>1e-12,n/np.maximum(ln,1e-12),0)
        if cen is None:cen=G.reshape(-1,3).mean(0)
        ref=(G-cen) if flip is None else np.broadcast_to(np.asarray(flip,float),G.shape)
        if (n*ref).sum()<0:n=-n
        w=wf(G.reshape(-1,3)).reshape(J,I,11)
        for j in range(J-1):
            for i in range(I-1):
                for t in(((j,i),(j,i+1),(j+1,i+1)),((j,i),(j+1,i+1),(j+1,i))):
                    p=np.array([G[k] for k in t]);m=np.array([n[k] for k in t]);x=np.cross(p[1]-p[0],p[2]-p[0])
                    if np.linalg.norm(x)<1e-10:continue
                    o=[0,1,2] if x@m.sum(0)>=0 else [0,2,1]
                    bad=np.linalg.norm(m,axis=1)<.5;m[bad]=x/np.linalg.norm(x)*(1 if o[1]==1 else -1)
                    s.P.append(p[o]);s.N.append(m[o]);s.C.append(SW.index(c));s.W.append(np.array([w[k] for k in t])[o])
# ---- 胴
PZ=np.array([.148,.175,.215,.26,.30,.34,.375,.395,.408,.418,.428]);PA=np.array([.139,.137,.131,.124,.122,.124,.122,.115,.101,.080,.058]);PF=np.array([-.134,-.133,-.128,-.121,-.115,-.108,-.098,-.089,-.080,-.069,-.057]);PB=np.array([.098,.096,.090,.083,.077,.073,.071,.068,.065,.060,.054])
pr=lambda z:(np.interp(z,PZ,PA),np.interp(z,PZ,PF),np.interp(z,PZ,PB))
EX=2.35
def front(x,z,off=0):
    a,f,b=pr(z);c=(f+b)/2;h=(b-f)/2;u=np.clip(abs(x)/(a+off),0,.999);return np.array([x,c-(h+off)*(1-u**EX)**(1/EX),z])
def w_torso(P):
    w=np.zeros((len(P),11));k=sm(.235,.325,P[:,2]);w[:,1]=k;w[:,0]=1-k
    t=.38*sm(.205,.150,P[:,2]) if False else .38*(1-sm(.150,.205,P[:,2]));l=sm(-.05,.05,P[:,0]);w*=(1-t)[:,None];w[:,7]+=t*l;w[:,9]+=t*(1-l);return w
def ring(z,off=0,n=44,scale=1):
    a,f,b=pr(z);c=(f+b)/2;h=(b-f)/2;R=[]
    for i in range(n):
        t=2*math.pi*i/n;C,S=math.cos(t),math.sin(t);r=(abs(C)**EX+abs(S)**EX)**(-1/EX);R.append([(a+off)*r*C*scale,c+(h+off)*r*S*scale,z])
    return R
def strip(m,zs,xl,xr,off,col,wf=w_torso,nx=6,back=0.0,side=None):
    """前の面に沿う板。xl・xr は z ごとの左右の端"""
    F=[[front(xl(z)+(xr(z)-xl(z))*i/nx,z,off) for i in range(nx+1)] for z in zs];m.grid(F,col,wf,flip=(0,-1,.05))
    for e,sg in((0,-1),(-1,1)):
        x=xl if e==0 else xr;m.grid([[front(x(z),z,back),front(x(z),z,off)] for z in zs],side or col,wf,flip=(sg,-.2,0))
    for z,sg in((zs[0],zs[0]-zs[-1]),(zs[-1],zs[-1]-zs[0])):
        m.grid([[front(xl(z)+(xr(z)-xl(z))*i/nx,z,o) for i in range(nx+1)] for o in(back,off)],side or col,wf,flip=(0,-.2,sg))
def ell(m,c,r,col,wf,nu=10,nv=6):
    m.grid([[np.array(c)+np.array([math.cos(-math.pi/2+math.pi*j/nv)*math.cos(2*math.pi*i/nu)*r[0],math.cos(-math.pi/2+math.pi*j/nv)*math.sin(2*math.pi*i/nu)*r[1],math.sin(-math.pi/2+math.pi*j/nv)*r[2]]) for i in range(nu)] for j in range(nv+1)],col,wf,close=True)
def build():
    m=M();lin=np.linspace
    zz=list(PZ);zz=sorted(set(list(lin(.148,.40,15))+[.409,.418,.424,.428]))
    m.grid([ring(z) for z in zz],'jacket',w_torso,close=True)
    m.grid([ring(.148),ring(.150,-.012),ring(.17,-.02)],'edge',w_torso,close=True,flip=(0,0,-1))
    # シャツの V
    VB=.262;CL=lambda x,z:min(x,.84*pr(z)[0]);vx=lambda z:.050*np.clip((z-VB)/(.418-VB),0,1)**.9
    strip(m,list(lin(VB+.002,.418,12)),lambda z:-vx(z),vx,.0025,'shirt',nx=8,back=-.004)
    # えり（ラペル）：V の外側。上で切れこみ
    def lo(z):
        k=max(0,(z-VB)/(.418-VB));return vx(z)+(.034*math.sin(math.pi*min(1,k*1.12)*.5)**.8 if k<.62 else .034 if k<.63 else .020+.012*(1-k)/.37)
    for sg in(1,-1):
        zs=list(lin(VB-.004,VB+.156*.62,9));a=lambda z,s=sg:s*max(0,vx(z)-.002);b=lambda z,s=sg:s*lo(z)
        strip(m,zs,(a if sg>0 else b),(b if sg>0 else a),.0080,'lapel',nx=4)
        zs=list(lin(VB+.156*.655,.421,6));c=lambda z,s=sg:s*CL(vx(z)-.002,z);d=lambda z,s=sg:s*CL(vx(z)+.030-.012*(z-VB-.1)/.05,z)
        strip(m,zs,(c if sg>0 else d),(d if sg>0 else c),.0080,'lapel',nx=4)
        # シャツのえり
        zs=list(lin(.383,.421,6));p=lambda z,s=sg:s*(.004+.020*(1-(z-.383)/.038));q=lambda z,s=sg:s*CL(.026+.022*(z-.383)/.038,z)
        strip(m,zs,(p if sg>0 else q),(q if sg>0 else p),  .0068,'shirt',nx=4,side='shirtd')
        # ポケットのふた
        x0,x1=.052,.100;strip(m,[.188,.196,.204],(lambda z,s=sg:min(s*x0,s*x1)),(lambda z,s=sg:max(s*x0,s*x1)),.0042,'lapel',nx=5)
    # ネクタイ
    strip(m,list(lin(.378,.402,4)),lambda z:-(.009+.005*(z-.378)/.024),lambda z:.009+.005*(z-.378)/.024,.0105,'tie',nx=4,back=.002)
    strip(m,list(lin(VB,.380,8)),lambda z:-min(.0085+.0095*min(1,(.380-z)/.085),vx(z)+.003),lambda z:min(.0085+.0095*min(1,(.380-z)/.085),vx(z)+.003),.0052,'tie',nx=4,back=.002)
    # 前の合わせ・ボタン・胸のハンカチ
    strip(m,list(lin(.149,VB,8)),lambda z:-.0014,lambda z:.0014,.0016,'edge',nx=1,back=-.001)
    for z in(.240,.206):ell(m,front(.012,z,.002),(.0070,.0042,.0070),'button',w_torso)
    strip(m,list(lin(.322,.336,3)),lambda z:.070,lambda z:.094,.0030,'pocketsq',nx=3)
    # 首もと（シャツ）
    m.grid([[[r*math.cos(2*math.pi*i/28),-.004+r*.92*math.sin(2*math.pi*i/28),z] for i in range(28)] for r,z in((.063,.402),(.065,.418),(.069,.428),(.075,.438),(.080,.456),(.040,.460))],'shirt',w_torso,close=True)
    # そで
    T=np.array([-.052,-.045,-.030,-.012,.01,.035,.06,.085,.11,.13,.146]);RN=np.array([.006,.018,.0315,.0415,.0465,.047,.0445,.041,.038,.0365,.036]);RY=np.array([.006,.020,.034,.043,.047,.046,.0435,.0395,.036,.0345,.034]);CN=np.array([-.004,-.004,-.004,-.006,-.010,-.014,-.018,-.022,-.023,-.024,-.024]);CY=np.array([0,0,0,0,0,-.001,-.003,-.006,-.008,-.009,-.010])
    for sg in(1,-1):
        S=np.array([sg,1,1.])
        def at(t,k=1.,dr=0,n=22):
            c=O+D*t+NN*np.interp(t,T,CN)+np.array([0,np.interp(t,T,CY),0]);rn,ry=np.interp(t,T,RN)*k+dr,np.interp(t,T,RY)*k+dr
            return [(c+NN*rn*math.cos(2*math.pi*i/n)+np.array([0,1,0])*ry*math.sin(2*math.pi*i/n))*S for i in range(n)]
        up,fo=(3,4) if sg>0 else(5,6)
        def w_arm(P):
            t=(P*S-O)@D;w=np.zeros((len(P),11));e=sm(.075,.118,t);h=.55*(1-sm(-.030,.012,t));w[:,fo]=e;w[:,up]=(1-e)*(1-h);w[:,1]=(1-e)*h;return w
        ax=(D*S)
        m.grid([at(t) for t in list(np.concatenate([[-.052,-.045,-.038],lin(-.030,.146,14)]))],'jacket',w_arm,close=True,cen=None)
        m.grid([at(.146),at(.146,1,-.006),at(.138,1,-.010)],'edge',w_arm,close=True,flip=ax)
        m.grid([at(.138,1,-.0052),at(.160,1,-.0045),at(.160,1,-.009),at(.150,1,-.012)],'shirt',w_arm,close=True)
        # 足
        def w_leg(P):
            w=np.zeros((len(P),11));th,sh=(7,8) if sg>0 else(9,10);k=sm(.078,.122,P[:,2]);h=.6*sm(.165,.21,P[:,2]);w[:,sh]=1-k;w[:,th]=k*(1-h);w[:,0]=k*h;return w
        LZ=np.array([.018,.028,.06,.10,.135,.165,.205]);LA=np.array([.0475,.047,.0465,.049,.056,.063,.064]);LB=np.array([.050,.0495,.048,.052,.070,.088,.092]);LC=np.array([-.010,-.010,-.009,-.009,-.012,-.014,-.015]);LX=np.array([.066,.066,.065,.064,.063,.0635,.064])
        lr=lambda z,dr=0,n=24:[[sg*(np.interp(z,LZ,LX)+(np.interp(z,LZ,LA)+dr)*math.cos(2*math.pi*i/n)),np.interp(z,LZ,LC)+(np.interp(z,LZ,LB)+dr)*math.sin(2*math.pi*i/n),z] for i in range(n)]
        m.grid([lr(z) for z in lin(.018,.205,12)],'trouser',w_leg,close=True)
        m.grid([lr(.018),lr(.019,-.008),lr(.03,-.014)],'edge',w_leg,close=True,flip=(0,0,-1))
        # 前の折り目
        m.grid([[[sg*(np.interp(z,LZ,LX)+e),np.interp(z,LZ,LC)-np.interp(z,LZ,LB)-.0012+abs(e)*.6,z] for e in(-.0013,.0013)] for z in lin(.022,.14,7)],'edge',w_leg,flip=(0,-1,0))
        # くつ
        SH=((.000,.040,-.080,.036),(.009,.042,-.083,.038));w_s=w_leg
        sr=lambda z,a,f,b,n=26:[[sg*(.066+a*math.copysign(abs(math.cos(t))**.9,math.cos(t))),(f+b)/2+(b-f)/2*math.sin(t),z] for t in[2*math.pi*i/n for i in range(n)]]
        m.grid([sr(.0005,.004,-.03,-.01),sr(.0005,*SH[0][1:]),sr(.004,.0425,-.0835,.0385),sr(*SH[1])],'sole',w_s,close=True)
        m.grid([sr(.008,.0405,-.0805,.0365),sr(.017,.0405,-.079,.0365),sr(.028,.0375,-.070,.035),sr(.038,.032,-.052,.031),sr(.046,.026,-.034,.026),sr(.048,.004,-.006,.002)],'shoe',w_s,close=True)
    return m
def assemble():
    T=B['T'];hw=BW[:,2];tl=np.zeros(len(BV));
    for sg,(a,b) in((1,(3,4)),(-1,(5,6))):
        k=(BW[:,a]+BW[:,b])>.5;tl[k]=((BV[k]*[sg,1,1]-O)@D)
    keep=(hw[T]>.5).all(1)|(tl[T]>.146).all(1)
    # 首もとに残る、もとのシャツの色の三角形は外す
    tx=np.asarray(Image.open(TEX).convert('RGB')).astype(int);H=len(tx);uv=B['UV'].reshape(-1,3,2)%1.0;c=uv.mean(1);cols=[tx[np.clip(((1-q[:,1])*H).astype(int),0,H-1),np.clip((q[:,0]*H).astype(int),0,H-1)] for q in(c,uv[:,0],uv[:,1],uv[:,2])]
    red=np.any([(q[:,0]>1.5*q[:,1])&(q[:,0]>1.5*q[:,2]) | (q.max(1)<90) for q in cols],0)&(BV[T][:,:,2].max(1)<.47)&(BV[T][:,:,2].min(1)>.36);keep&=~red
    kc=np.repeat(keep,3);P=[BV[T[keep]].reshape(-1,3)];N=[B['N'][kc].astype(float)];U=[B['UV'][kc].astype(float)];Wt=[BW[T[keep]].reshape(-1,11)]
    # 使っていない所に色見本を置く
    S=2048;im=Image.new('L',(S//8,S//8),0);d=ImageDraw.Draw(im);uv=U[0].reshape(-1,3,2)%1.0
    for t in uv:d.polygon([(x*S/8,(1-y)*S/8) for x,y in t],fill=255,outline=255)
    a=np.asarray(im)>0;n=12;best=None
    for y in range(2,S//8-n*1-2):
        for x in range(2,S//8-n*len(SW)-2):
            if not a[y-1:y+n+1,x-1:x+n*len(SW)+1].any():best=(x,y);break
        if best:break
    if not best:
        # 1 色ずつ別の空きに置く
        best=[];occ=a.copy()
        for y in range(1,S//8-n-1,3):
            for x in range(1,S//8-n-1,3):
                if len(best)<len(SW) and not occ[y-1:y+n+1,x-1:x+n+1].any():best.append((x,y));occ[y:y+n,x:x+n]=True
        assert len(best)==len(SW),len(best)
    else:best=[(best[0]+i*n,best[1]) for i in range(len(SW))]
    m=build();t=Image.open(TEX).convert('RGB');d=ImageDraw.Draw(t)
    K=dict(jacket=(255,0,0),lapel=(188,0,0),edge=(110,0,0),trouser=(0,255,0),tie=(0,0,255),tied=(0,0,170),shoe=(255,0,255),sole=(28,26,30),shirt=(250,249,247),shirtd=(205,208,222),button=(38,34,38),pocketsq=(250,249,247))
    for c,(x,y) in zip(SW,best):d.rectangle((x*8,y*8,(x+n)*8-1,(y+n)*8-1),fill=K[c])
    P.append(np.concatenate(m.P));N.append(np.concatenate(m.N));Wt.append(np.concatenate(m.W));U.append(np.repeat(np.array([((best[c][0]+n/2)*8/S,1-(best[c][1]+n/2)*8/S) for c in m.C]),3,0))
    P=np.concatenate(P);N=np.concatenate(N);U=np.concatenate(U);Wt=np.concatenate(Wt)
    # 同じ点をまとめる（位置・骨の重み）
    key=np.round(np.concatenate([P,Wt*.02],1)*20000).astype(int);_,ix,inv=np.unique(key,axis=0,return_index=True,return_inverse=True);inv=inv.ravel()
    return dict(V=P[ix],T=inv.reshape(-1,3),N=N,UV=U,W=Wt[ix]/Wt[ix].sum(1,keepdims=True),kept=int(keep.sum())),t
if __name__=='__main__':
    m,t=assemble();t.save('/home/claude/suit/adv_body_suit.png');np.savez('/home/claude/suit/suit.npz',**m);print({k:getattr(v,'shape',v) for k,v in m.items()})
