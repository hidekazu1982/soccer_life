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
M1=[Man('w01','gy',YE,[(0,3.6,-2.9),(1.6,2.7,-2.6),(2.55,1.55,-1.98),(4.3,1.50,-1.95)],.2),
    Man('m03','gd',BL,[(0,-3.6,2.9),(1.7,-.6,2.8),(2.6,.1,2.4),(4.3,.2,2.3)],.5),
    Man('w05','bk',YE,[(0,-1.2,3.7),(2.0,1.4,3.3),(4.3,1.6,3.2)],.7),
    Man('w08','rd',BL,[(0,-5.0,-1.2),(2.0,-2.7,-1.0),(4.3,-2.4,-.9)],.3),
    Man('m03','br',YE,[(0,4.6,2.5),(1.5,3.9,2.2),(4.3,3.5,1.9)],.1)]
for m in M1:m.bake(ball1,T1)
def scene1(t):
    x=-.7+.7*sg(.2,2.2,t);s=Scene(SW,SH,(x+.2,-8.0,2.5),(x+.2,.2,.58),24);s.begin();stadium(s)
    p=C['dribble'].at(t)
    if t>TC+.02:p=mix(p,C['stumble'].at(min(1.5,t-TC-.02)),min(1,(t-TC)/.08))
    s.char(p,Apos1(t),90-(0 if t<2.9 else 0)-40*sg(2.5,3.0,t),fc='focus' if t<TC-.1 else 'surprise' if t<TC+1.15 else 'tear',**H1)
    e=t-TS1;q=C['run'].at(t) if e<0 else SL.at(min(e,1.75))
    if 0<=e<.08:q=mix(C['run'].at(t),q,e/.08)
    y=PSI
    if e>1.45:j=sg(1.45,1.75,e);q=mix(q,C['celebrate'].at(e-1.45),j) if e<2.75 else q;y=PSI+(12-PSI)*sg(1.3,1.8,e)
    pos=Dpos1(t);s.char(q,pos if e<1.45 else pos+F1_*0,y if e<1.3 else y,hs='m05',hcol=HC['rd'],kitc=YE,fc='focus' if e<.05 else 'shout' if e<.95 else 'sparkle') if e<1.3 else s.char({**q,'pz':0,'px':0},pos+F1_*1.72,y,hs='m05',hcol=HC['rd'],kitc=YE,fc='sparkle' if e<2.1 else 'smile')
    for i,m in enumerate(M1):
        pp,ps,yy=m.pose(t);bl=m.kw['kitc'] is BL;g=t>TC+.12+.05*i
        s.char(pp,ps,yy,fc=('surprise' if bl else 'call') if g else ('call' if bl else 'focus'),**m.kw)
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
M2=[Man('w05','rd',BL,[(0,.9,1.5),(1.3,2.6,1.05),(1.8,2.9,.9),(4.2,2.95,.85)],.2),
    Man('m03','bk',YE,[(0,3.4,-1.6),(1.5,2.9,-1.7),(2.5,1.95,-1.0),(4.2,1.9,-1.0)],.4),
    Man('m03','gd',BL,[(0,-1.7,3.3),(2.2,.6,3.2),(4.2,.8,3.1)],.6),
    Man('w01','br',YE,[(0,-1.0,-2.4),(1.2,-1.8,-2.0),(4.2,-1.9,-1.9)],.1),
    Man('w08','bk',YE,[(0,4.6,2.9),(1.8,3.8,2.4),(4.2,3.7,2.3)],.5)]
M2[3].w=[(0,-4.4,1.4),(1.2,-3.6,.5),(4.2,-3.5,.4)]
for m in M2:m.bake(ball2,T2)
def scene2(t):
    s=Scene(SW,SH,(-.02,-8.0,2.5),(-.02,.15,.56),26);s.begin();stadium(s)
    q=mix(C['idle'].at(t),C['pass'].at(max(0,min(.9,t-TP))),sg(TP-.15,TP+.03,t));q=mix(q,C['slump'].at(t),sg(2.4,2.8,t))
    s.char(q,AP,yp-55*sg(2.3,2.8,t),fc='focus' if t<TK else 'call' if t<TC2 else 'surprise' if t<2.4 else 'closed',**H1)
    e=t-TS2
    if e<0:q=C['run'].at(t);ps=E0-F2_*2.0*(TS2-t);y=PS2
    elif e<1.3:q=SL.at(e);q=mix(C['run'].at(t),q,min(1,e/.08));ps=E0;y=PS2
    else:q=SL.at(min(e,1.75));q['pz']=q['px']=0;q=mix(q,C['celebrate'].at(e-1.45),sg(1.45,1.75,e));ps=E0+F2_*1.72;y=PS2+30*sg(1.3,1.8,e)
    s.char(q,ps,y,hs='w08',hcol=HC['gy'],kitc=YE,fc='focus' if e<.05 else 'shout' if e<.95 else 'sparkle' if e<2 else 'smile')
    for i,m in enumerate(M2):
        pp,ps,yy=m.pose(t);bl=m.kw['kitc'] is BL;g=t>TC2+.12+.05*i
        s.char(pp,ps,yy,fc=('surprise' if bl else 'call') if g else ('call' if bl else 'focus'),**m.kw)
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
