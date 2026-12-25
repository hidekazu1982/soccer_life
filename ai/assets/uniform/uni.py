# ユニフォームの胴と半袖を作り直す。頭・手・腕（袖口から先）・パンツ・ソックス・靴は今の形と絵のまま
from wear import *
import wear
COLU=dict(jk=(255,0,0),jkd=(165,0,0),lin=(120,0,0),skin=SKIN,shorts=(0,150,0))
T1=.047
TS=np.array([-.054,-.044,-.030,-.012,.006,.024,T1+.003]);TOP=np.array([-.002,.0075,.0170,.0252,.0290,.0290,.0295]);LOW=np.array([.006,-.004,-.018,-.034,-.046,-.055,-.0625]);RYS=np.array([.018,.031,.037,.0405,.043,.0455,.0485])
P_=dict(H0=.75,LIFT=.0195,SC=.019)
def sleeve_u(m,sg):
    SS=np.array([sg,1,1.]);up,fo=(3,4) if sg>0 else(5,6)
    def at(t,dr=0,n=32):
        lo,up_=np.interp(t,TS,LOW)-dr,np.interp(t,TS,TOP)+dr;ry=np.interp(t,TS,RYS)+dr;c=O+D*t+NN*(up_+lo)/2+np.array([0,-.003,0]);rn=(up_-lo)/2;e=2.2
        f=lambda a:(abs(math.cos(a))**e+abs(math.sin(a))**e)**(-1/e)
        return [(c+NN*rn*math.cos(a)*f(a)+np.array([0,1,0])*ry*math.sin(a)*f(a))*SS for a in[2*math.pi*i/n for i in range(n)]]
    def w(P):
        t=(P*SS-O)@D;W=np.zeros((len(P),11));h=P_['H0']*(1-sm(-.045,.010,t));W[:,up]=1-h;W[:,1]=h;return W
    m.tag='sleeve';m.grid([at(t) for t in list(np.concatenate([[-.054,-.050,-.044,-.037],lin(-.030,T1,11)]))],'jk',w,close=True)
    m.grid([at(T1),at(T1+.002,-.0015),at(T1+.0005,-.0045)],'jkd',w,close=True);m.grid([at(T1+.0005,-.0045),at(T1-.012,-.0055),at(T1-.030,-.007),at(T1-.045,-.012)],'lin',w,close=True,flip=D*SS)
    # 袖の中の腕（はだ）
    def arm(t,r):
        c=O+D*t+NN*-.0195;return [(c+NN*r*math.cos(a)+np.array([0,1,0])*r*1.03*math.sin(a))*SS for a in[2*math.pi*i/20 for i in range(20)]]
    m.grid([arm(t,r) for t,r in((.010,.020),(.022,.0275),(.034,.029),(.046,.0290),(.050,.0280))],'skin',w,close=True)
def uniform(m):
    m.tag='leg';m.grid([ring(z,-.020) for z in(.212,.235,.265,.285)],'shorts',w_torso,close=True)
    m.tag='torso';zz=sorted(set(list(lin(.228,.40,14))+[.409,.418,.424,.428]))
    def rg(z):
        k=1-.050*sm(.226,.275,z)*(1-sm(.325,.385,z));return [[p[0]*k,p[1]*(1-(1-k)*.5),p[2]] for p in ring(z,0)]
    m.grid([rg(z) for z in zz],'jk',w_torso,close=True)
    m.grid([ring(.228,0),ring(.2255,-.001),ring(.2265,-.004)],'jkd',w_torso,close=True);m.grid([ring(.2265,-.004),ring(.236,-.007),ring(.262,-.010)],'lin',w_torso,close=True,flip=(0,0,-1))
    neck(m,'jkd',((.070,.4125),(.0715,.4185),(.0700,.4235),(.0660,.4250),(.0600,.4225),(.056,.4150)))
    for sg in(1,-1):sleeve_u(m,sg)
LIFT['uniform2']=(0,0)
def assemble_u():
    K=COLU;S.SW=list(K);m=MM();uniform(m);
    def wn(P):
        W=np.zeros((len(P),11));k=sm(.425,.458,P[:,2]);W[:,2]=k;W[:,1]=1-k;return W
    for i,(p,t) in enumerate(zip(m.P,m.TG)):
        if t!='leg':p=p.copy();p[:,2]+=P_['LIFT']*sm(.37,.42,p[:,2])*(1-sm(.060,.128,abs(p[:,0])));p[:,2]-=P_['SC']*(1-sm(-.075,.010,p[:,1]))*sm(.395,.436,p[:,2])*(1-sm(.052,.082,abs(p[:,0])));m.P[i]=p
    m.tag='neck';m.grid([[[r*math.cos(2*math.pi*i/28),.002+r*math.sin(2*math.pi*i/28),z] for i in range(28)] for r,z in((.058,.405),(.054,.418),(.049,.435),(.047,.450),(.050,.470))],'skin',wn,close=True)
    B=S.B;BV,BW=S.BV,S.BW.copy();T=B['T'];hw=BW[:,2];tl=np.full(len(BV),-9.)
    for sg,(a,b) in((1,(3,4)),(-1,(5,6))):
        k=(BW[:,a]+BW[:,b])>.5;tl[k]=((BV[k]*[sg,1,1]-O)@D)
        rr=BV*[sg,1,1]-O;t=rr@D;n=rr@NN;tl[k&((n<-.056)|(n>.02))&(t<.12)]=-9
    lo=(BV[:,2]<.236)&(tl<0)&(BV[:,2]>.10)
    s=BW[lo][:,3:7].sum(1);BW[lo,3:7]=0;q=np.where(lo)[0];BW[q,0]+=s
    tx=np.asarray(Image.open('/home/claude/wear/adv_body_uniform.png').convert('RGB')).astype(int);H=len(tx);uv=B['UV'].reshape(-1,3,2)%1.0
    cols=[tx[np.clip(((1-q[:,1])*H).astype(int),0,H-1),np.clip((q[:,0]*H).astype(int),0,H-1)] for q in(uv.mean(1),*(uv.mean(1)*.4+uv[:,i]*.6 for i in range(3)))]
    PT=BV[T];z=PT[:,:,2]
    bad=np.any([(q[:,0]>1.5*q[:,1])&(q[:,0]>1.5*q[:,2])|(q.max(1)<90) for q in cols],0)
    head=(hw[T]>.5).all(1)&~(bad&(z.max(1)<.47)&(z.min(1)>.36))&(z.max(1)>.445)&~((z.mean(1)<.447)&(abs(PT[:,:,0]).max(1)>.052)&(PT[:,:,1].mean(1)>-.045));arm=(tl[T]>.036).all(1)&~(bad&(tl[T].max(1)<.10))
    redc=np.any([(q[:,0]>1.5*q[:,1])&(q[:,0]>1.5*q[:,2]) for q in cols],0)
    low=(z.max(1)<.236)&(tl[T]<0).all(1)&~(redc&(z.min(1)>.19));keep=head|arm|low
    kc=np.repeat(keep,3);N=B['N'][kc].astype(float);U=B['UV'][kc].astype(float)
    s8=2048;im=Image.new('L',(s8//8,)*2,0);d=ImageDraw.Draw(im)
    for t in B['UV'][kc].reshape(-1,3,2)%1.0:d.polygon([(x*s8/8,(1-y)*s8/8) for x,y in t],fill=255,outline=255)
    occ=(np.asarray(im)>0).copy();n=12;best=[]
    for y in range(2,s8//8-n-2,3):
        for x in range(2,s8//8-n-2,3):
            if len(best)<len(K) and not occ[y-1:y+n+1,x-1:x+n+1].any():best.append((x,y));occ[y:y+n,x:x+n]=True
    assert len(best)==len(K)
    t=Image.open('/home/claude/wear/adv_body_uniform.png').convert('RGB');d=ImageDraw.Draw(t)
    for c,(x,y) in zip(S.SW,best):d.rectangle((x*8,y*8,(x+n)*8-1,(y+n)*8-1),fill=K[c])
    P=np.concatenate([BV[T[keep]].reshape(-1,3)]+m.P);N=np.concatenate([N]+m.N);Wt=np.concatenate([BW[T[keep]].reshape(-1,11)]+m.W);U=np.concatenate([U,np.repeat(np.array([((best[c][0]+n/2)*8/s8,1-(best[c][1]+n/2)*8/s8) for c in m.C]),3,0)])
    key=np.round(np.concatenate([P,Wt*.02],1)*20000).astype(int);_,ix,inv=np.unique(key,axis=0,return_index=True,return_inverse=True);inv=inv.ravel()
    print('tris',len(P)//3);return dict(V=P[ix],T=inv.reshape(-1,3),N=N,UV=U,W=Wt[ix]/Wt[ix].sum(1,keepdims=True)),t
