import vid;from vid import *
OW,OH=1280,720
HC=vid.HC;BL,YE=vid.BL,vid.YE
def yawto(d):return math.degrees(math.atan2(d[0],-d[1]))
def ctoe(cn,t,loc=(-.062,-.085,.03)):
    G,A,_=fk(C[cn].at(t));return pt(G,A,12,loc)
def puffs(s,o,fwd,t0,t,n=22,seed=1):
    r=np.random.RandomState(seed)
    for i in range(n):
        b=t0+r.rand()*.42;e=t-b
        v=np.array([*(fwd[:2]*(1.0+1.3*r.rand())+r.randn(2)*.5),1.1+1.3*r.rand()]);sd=.35+.9*(b-t0)/.42
        if e<0 or e>.55:continue
        p=o(b)+fwd*.30+v*e+np.array([0,0,-3.2*e*e+.03]);
        if p[2]<0:continue
        k=r.rand();rad=(.018+.022*r.rand())*(1-e/.6)
        s.tri(BALL[0][::1]*rad+p,(.98,.98,.92) if k<.3 else (.50,.72,.28),None,None,None,None,cull=1)
class Man:
    """道のり w（t,x,y）で走り、あとは立つ。look＝見る先"""
    def __init__(s,h,hc,k,w,off=0):
        s.kw=dict(hs=h,hcol=HC[hc],kitc=k);s.w=w;s.off=off
    def bake(s,ball,T1):
        s.o=[];yaw=None;ph=s.off;T_=[q[0] for q in s.w]
        f=lambda u:np.array([float(pchip(T_,[q[1] for q in s.w],u)),float(pchip(T_,[q[2] for q in s.w],u)),0.])
        for i in range(int(T1*30)+8):
            t=i/30;p=f(t);v=(f(t+.03)-f(t-.03))/.06;sp=np.linalg.norm(v)
            want=yawto(v) if sp>.4 else yawto(ball(t)-p)
            if yaw is None:yaw=want
            yaw+=np.clip(((want-yaw+180)%360-180)*.22,-16,16);ph+=sp/1.9/30;s.o.append((p,sp,yaw,ph))
        return s
    def pose(s,t):
        p,sp,y,ph=s.o[int(round(t*30))];return mix(C['idle'].at(t+s.off*3),C['run'].at(ph*.44),min(1,sp/1.3)),p,y
# ---------- 場面1：ドリブルをスライディングで奪う
T1=4.3;TC=1.52;PSI=-62;F1_=fw(PSI);SL=C['slide'];TS1=TC-SL.meta['contact']
A0=np.array([-3.0,-.05,0])
def Apos1(t):
    if t<TC:return A0+np.array([1.35*t,0,0])
    s=t-TC;return A0+np.array([1.35*TC+1.25*(1-math.exp(-s*2.2)),-1.0*sg(-.02,.38,s),0])
BC1=Apos1(TC)+np.array([.40,-.02,.11])
RT=R(Z,PSI)@ctoe('slide',SL.meta['contact']);D0=BC1-RT-F1_*.09;D0[2]=0   # 体の位置（足が球に届く）
def ball1(t):
    if t<TC:
        p=Apos1(t)+np.array([dball(t,.52),-.05,.11]);k=sg(TC-.18,TC,t);return p*(1-k)+BC1*k
    e=t-TC;q=BC1+np.array([1.0,-.98,0])*2.05*(1-math.exp(-e*1.7));q[2]=.11+max(0,.9*e-2.6*e*e);return q
def Dpos1(t):
    if t<TS1:return D0-F1_*2.0*(TS1-t)
    return D0.copy()
def after(m,t,t0,p,face):
    """倒れたあと・よろけたあとに、道のり m で走って試合に戻る。t0 から .25 秒でつなぐ"""
    pp,ps,yy=m.pose(t);return mix(p,pp,sg(t0,t0+.25,t)),ps,yy
def carry(m,t,t0):
    """ボールを持って運ぶ人（t0 からドリブル）"""
    pp,ps,yy=m.pose(t);k=sg(t0,t0+.25,t);d=C['dribble'].at(t);d['hy']+=24*k;return mix(pp,d,k),ps,yy
def lead(m,t,ps,yy):
    return ps+fw(yy)*dball(t,.52)+np.array([0,-.05,.11])
T1=5.6;TG1=2.75
P1S=D0+F1_*1.72;TU1=TS1+1.45
M1=[Man('w01','gy',YE,[(0,3.6,-2.9),(1.6,2.7,-2.5),(2.45,1.85,-2.05),(2.85,1.66,-2.03),(3.2,1.25,-2.05),(5.6,-1.95,-2.25)],.2),
    Man('m03','gd',BL,[(0,-3.6,2.9),(1.7,-.6,2.8),(2.6,.1,2.4),(3.2,-.3,1.9),(5.6,-2.9,.3)],.5),
    Man('w05','bk',YE,[(0,-1.2,3.7),(2.0,1.4,3.3),(2.9,1.1,3.2),(5.6,-2.6,2.7)],.7),
    Man('w08','rd',BL,[(0,-5.0,-1.2),(2.0,-3.1,-.6),(3.0,-3.0,-.7),(5.6,-4.3,-1.2)],.3),
    Man('m03','br',YE,[(0,4.6,2.5),(1.5,3.9,2.2),(2.9,3.3,1.9),(5.6,.4,1.2)],.1)]
S1A=Man('m05','rd',YE,[(0,*P1S[:2]),(TU1+.10,*P1S[:2]),(TU1+.7,P1S[0]-.7,P1S[1]+.0),(5.6,P1S[0]-3.1,P1S[1]+.25)],.4)
_e=Apos1(3.0);H1A=Man('m05','bk',BL,[(0,*_e[:2]),(3.0,*_e[:2]),(3.7,_e[0]-.5,_e[1]+.0),(5.6,_e[0]-3.0,_e[1]+.25)],.6)
_b1=ball1
def ball1(t):
    if t<TG1:return _b1(t)
    p,ps,yy=carry(M1[0],t,TG1);k=sg(TG1,TG1+.35,t);return _b1(t)*(1-k)+lead(M1[0],t,ps,yy)*k
for m in M1+[S1A,H1A]:m.bake(_b1,T1)
def scene1(t):
    k=sg(2.3,3.5,t);x=-.7+.7*sg(.2,2.2,t)-2.0*sg(2.9,5.6,t)
    s=Scene(SW,SH,(x+3.3-6.3*k,-7.3,2.35),(x+.2-.5*k,.1-.9*k,.58),24+1.5*k);s.begin();stadium(s)
    p=C['dribble'].at(t);p['hy']-=24
    if t>TC+.02:p=mix(p,C['stumble'].at(min(1.5,t-TC-.02)),min(1,(t-TC)/.08))
    pos,y=Apos1(t),90.
    if t>3.0:
        p,pos,y2=after(H1A,t,3.0,p,0);y=90-190*sg(3.0,3.5,t) if t<3.5 else y2
        if t>=3.5:y=((y+180)%360)-180
    s.char(p,pos,y,fc='focus' if t<TC-.1 else 'surprise' if t<3.1 else 'focus',**H1)
    e=t-TS1;q=C['run'].at(t) if e<0 else SL.at(min(e,1.75));y=PSI;pos=Dpos1(t)
    if 0<=e<.08:q=mix(C['run'].at(t),q,e/.08)
    if e>1.3:q['pz']=q['px']=0;pos=P1S.copy()
    if t>TU1:q,pos,y2=after(S1A,t,TU1,q,0);j=sg(TU1,TU1+.4,t);y=PSI*(1-j)+(-90)*j if t<TU1+.7 else y2
    s.char(q,pos,y,hs='m05',hcol=HC['rd'],kitc=YE,fc='focus' if e<.05 else 'shout' if e<.95 else 'call' if t<3.6 else 'normal')
    for i,m in enumerate(M1):
        pp,ps,yy=m.pose(t) if i else carry(m,t,TG1);bl=m.kw['kitc'] is BL;g=TC+.12+.05*i<t<3.0
        s.char(pp,ps,yy,fc=('surprise' if bl else 'call') if g else ('focus' if i==0 or bl==(t>3) else 'call'),**m.kw)
    s.flush();b=ball1(t);s.ball(b,rot=R((0,1,0),b[0]/.11*40))
    if e>0:puffs(s,lambda u:D0+F1_*float(SL.at(u-TS1)['pz']),F1_,TS1+.16,t)
    return s.img(OW,OH)
# ---------- 場面2：パスをスライディングで切る
T2=4.2;TP=.55;TK=TP+.30;TC2=TK+.52;PS2=-22;F2_=fw(PS2);TS2=TC2-SL.meta['contact']
AP=np.array([-2.5,-.75,0]);R1=np.array([2.3,.85,.11])
yp=yawto(R1-AP);fo=R(Z,yp)@ctoe('pass',.30,(-.062,-.03,.045))+AP+fw(yp)*.12;fo[2]=.11
BC2=fo+(R1-fo)*.50;BC2[2]=.11
E0=BC2-R(Z,PS2)@ctoe('slide',SL.meta['contact'])-F2_*.09;E0[2]=0
def ball2(t):
    if t<TK:return fo
    if t<TC2:return fo+(BC2-fo)*((t-TK)/(TC2-TK))
    e=t-TC2;q=BC2+np.array([1.15,-.72,0])*1.5*(1-math.exp(-e*1.7));q[2]=.11+max(0,1.5*e-3.4*e*e);return q
T2=5.4;TG2=2.65;P2S=E0+F2_*1.72;TU2=TS2+1.45
M2=[Man('w05','rd',BL,[(0,.9,1.5),(1.3,2.6,1.05),(1.8,2.9,.9),(2.7,2.85,.8),(5.4,.2,.0)],.2),
    Man('m03','bk',YE,[(0,3.4,-1.6),(1.5,2.9,-1.6),(2.35,2.05,-1.05),(2.75,1.86,-1.08),(3.1,1.45,-1.25),(5.4,-1.45,-2.35)],.4),
    Man('m03','gd',BL,[(0,-1.7,3.3),(2.2,.6,3.2),(2.8,.5,3.0),(5.4,-2.4,1.5)],.6),
    Man('w01','br',YE,[(0,-4.4,1.4),(1.2,-3.6,.9),(2.7,-3.6,.9),(5.4,-5.4,.6)],.1),
    Man('w08','bk',YE,[(0,4.6,2.9),(1.8,3.8,2.4),(2.8,3.5,2.3),(5.4,.6,2.0)],.5)]
S2A=Man('w08','gy',YE,[(0,*P2S[:2]),(TU2+.1,*P2S[:2]),(TU2+.7,P2S[0]-.6,P2S[1]+.1),(5.4,P2S[0]-3.2,P2S[1]+.7)],.4)
H2A=Man('m05','bk',BL,[(0,*AP[:2]),(2.7,*AP[:2]),(3.4,AP[0]+.25,AP[1]-.15),(5.4,AP[0]-.7,AP[1]-.55)],.6)
_b2=ball2
def ball2(t):
    if t<TG2:return _b2(t)
    p,ps,yy=carry(M2[1],t,TG2);k=sg(TG2,TG2+.35,t);return _b2(t)*(1-k)+lead(M2[1],t,ps,yy)*k
for m in M2+[S2A]:m.bake(_b2,T2)
H2A.bake(ball2,T2)
def scene2(t):
    k=sg(2.2,3.4,t);x=-1.5*sg(2.9,5.4,t)
    s=Scene(SW,SH,(1.9-4.6*k+x,-7.7,2.4),(-.02-.3*k+x,.15-.6*k,.56),26);s.begin();stadium(s)
    q=mix(C['idle'].at(t),C['pass'].at(max(0,min(.9,t-TP))),sg(TP-.15,TP+.03,t));q['hy']-=20*(1-sg(1.2,1.6,t));pos,y=AP,yp
    if t>2.3:q,pos,y2=after(H2A,t,2.3,q,0);j=sg(2.3,2.8,t);y=yp+((y2-yp+180)%360-180)*j
    s.char(q,pos,y,fc='focus' if t<TK else 'call' if t<TC2 else 'surprise' if t<2.7 else 'focus',**H1)
    e=t-TS2
    if e<0:q=C['run'].at(t);ps=E0-F2_*2.0*(TS2-t);y=PS2
    elif e<1.3:q=SL.at(e);q=mix(C['run'].at(t),q,min(1,e/.08));ps=E0;y=PS2
    else:q=SL.at(min(e,1.75));q['pz']=q['px']=0;ps=P2S;y=PS2
    if t>TU2:q,ps,y2=after(S2A,t,TU2,q,0);j=sg(TU2,TU2+.45,t);y=PS2+(-90-PS2)*j if t<TU2+.7 else y2
    s.char(q,ps,y,hs='w08',hcol=HC['gy'],kitc=YE,fc='focus' if e<.05 else 'shout' if e<.95 else 'call' if t<3.6 else 'normal')
    for i,m in enumerate(M2):
        pp,ps,yy=carry(m,t,TG2) if i==1 else m.pose(t);bl=m.kw['kitc'] is BL;g=TC2+.12+.05*i<t<2.9
        s.char(pp,ps,yy,fc=('surprise' if bl else 'call') if g else ('focus' if i==1 or bl==(t>2.9) else 'call'),**m.kw)
    s.flush();b=ball2(t);s.ball(b,rot=R((0,1,0),b[0]/.11*40))
    if e>0:puffs(s,lambda u:E0+F2_*float(SL.at(u-TS2)['pz']),F2_,TS2+.16,t,seed=4)
    return s.img(OW,OH)
SOL=[('スライディング','slide',2.7,-66),('足を伸ばしてカット','lunge',2.0,56),('かわされて よろける','stumble',2.2,62)]
def solo(i,t):
    nm,cn,du,yaw=SOL[i];c=C[cn];tt=max(0,min(c.dur,(t-.3)*.68));p=c.at(tt);F=fw(yaw);base=np.zeros(3);b=None
    if cn=='slide':
        base=np.array([1.1,.1,0]);pre=t<.3
        if pre:p=C['run'].at(t);base=base-F*1.9*(.3-t)*.68
        f=R(Z,yaw)@ctoe('slide',.36)+np.array([1.1,.1,0])+F*.10;f[2]=.11;e=tt-.36;b=f if e<0 else f+F*2.6*(1-math.exp(-1.6*e))+np.array([0,-.5*e,max(0,1.3*e-3*e*e)])
    elif cn=='lunge':
        f=R(Z,yaw)@ctoe('lunge',.28)+F*.10;f[2]=.11;tc=.28
        b=f+np.array([1.9,-.9,0])*max(0,(tc-tt))*3 if tt<tc else f+np.array([1.2,-1.3,0])*1.6*(1-math.exp(-1.8*(tt-tc)))
    else:base=F*(.75*(1-math.exp(-2.2*tt)))-np.array([.3,0,0])
    s=Scene(SW,SH,(0.05,-4.5,1.05),(.05,0,.50),27);s.begin();stadium(s)
    fc={'slide':'focus' if tt<.08 else 'shout' if tt<1.0 else 'smile','lunge':'focus' if tt<.16 else 'shout' if tt<.6 else 'smile','stumble':'surprise' if tt<.95 else 'tear'}[cn]
    kw=dict(hs='m05',hcol=HC['rd'],kitc=YE) if cn=='slide' else dict(hs='w08',hcol=HC['gy'],kitc=YE) if cn=='lunge' else H1
    s.char(p,base,yaw,fc=fc,**kw);s.flush()
    if b is not None:s.ball(b,rot=R((0,1,0),b[0]/.11*40))
    if cn=='slide':puffs(s,lambda u:np.array([1.1,.1,0])+F*float(c.at(u)['pz']),F,.16,tt)
    return label(s.img(OW,OH),nm+'（ゆっくり）')
JOBS=[('1',i/30) for i in range(int(T1*30))]+[('2',i/30) for i in range(int(T2*30))]
for i,q in enumerate(SOL):JOBS+=[(i,k/30) for k in range(int(q[2]*30))]
def render(j):
    a,t=JOBS[j];im=scene1(t) if a=='1' else scene2(t) if a=='2' else solo(a,t);return np.asarray(im)
if __name__=='__main__':
    if sys.argv[1]=='still':
        n=[int(x) for x in sys.argv[2:]];W_=Image.new('RGB',(640*3,360*((len(n)+2)//3)))
        for i,j in enumerate(n):W_.paste(Image.fromarray(render(j)).resize((640,360)),(i%3*640,i//3*360))
        W_.save('s.png')
    else:
        from multiprocessing import Pool
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','%dx%d'%(OW,OH),'-r','30','-i','-','-c:v','libx264','-crf','19','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
        with Pool(2) as P:
            for a in P.imap(render,range(len(JOBS)),chunksize=4):p.stdin.write(a.tobytes())
        p.stdin.close();p.wait();print(len(JOBS))
