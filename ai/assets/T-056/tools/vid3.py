import vid2;from vid2 import *
OW,OH=1280,720
def dive_pose(t,tg,left):
    pg=C['gk_ready'].at(t)
    if t>tg:
        d=C['gk_dive_l'].at(min(1.7,t-tg));pg=mix(pg,d if left else mirror(d),min(1,(t-tg)/.08))
    return pg
def crowd(s,M,t,tev,good):
    for i,m in enumerate(M):
        pp,ps,yy=m.pose(t);bl=m.kw['kitc'] is BL;g=t>tev+.1+.05*i;win=(bl==good)
        if g and t>tev+.5: pp=mix(pp,C['celebrate'].at(t+i*.17) if win else C['slump'].at(t+i*.3),sg(tev+.5,tev+.85,t)*GOALCEL)
        if GOALCEL and win and t>tev+.9: yy=yy+((12-yy+180)%360-180)*sg(tev+.9,tev+1.2,t)
        s.char(pp,ps,yy,fc=('smile' if GOALCEL and win and t>tev+.9 else 'call' if win else 'surprise') if g else ('call' if bl else 'focus'),**m.kw)
GOALCEL=0
# ---- 場面1 かわす
T1=3.9;V=1.7;TX=1.50;PSD=-14;FD_=fw(PSD);SL=C['slide'];TSD=TX-.36
XA=lambda t:np.array([-2.75+V*t,-.05,0])
FT=XA(TX)+np.array([.10,-.02,0])
DD=FT-R(Z,PSD)@ctoe('slide',.36);DD[2]=0
TJ=TX-.30
def ballA(t):
    lead=lambda u:XA(u)+np.array([dball(u,.52),-.04,.11])
    TL=TJ+.74
    if t<TJ+.12:
        k=sg(TJ-.1,TJ+.12,t);return lead(t)*(1-k)+(XA(t)+np.array([.24,-.04,.11]))*k
    a=XA(TJ+.12)+np.array([.24,-.04,.11])
    if t<TL:
        k=(t-TJ-.12)/(TL-TJ-.12);b=lead(TL);p=a*(1-k)+b*k;p[2]=.11+4*.68*k*(1-k);return p
    return lead(t)
MA=[Man('w05','rd',BL,[(0,-3.4,2.9),(3.9,2.6,2.7)],.2),Man('m03','bk',YE,[(0,4.7,1.3),(1.8,3.9,1.2),(3.9,5.0,.9)],.4),Man('m03','gd',YE,[(0,-1.9,2.1),(1.7,.6,2.0),(3.9,2.0,1.3)],.6),Man('w01','br',BL,[(0,-3.6,-2.1),(3.9,1.6,-2.5)],.1),Man('w08','bk',YE,[(0,4.6,2.6),(2.2,4.0,1.9),(3.9,4.4,1.2)],.5)]
for m in MA:m.bake(ballA,T1)
def sceneA(t):
    x=-1.0+2.5*sg(.7,3.2,t);s=Scene(SW,SH,(x+3.5,-7.2,2.3),(x+.2,.10,.58),25);s.begin();stadium(s)
    p=C['dribble'].at(t);u=t-TJ;p['hy']-=24
    if 0<=u<.95:
        h=C['hurdle'].at(u);p=mix(p,h,min(1,u/.08)*(1-sg(.80,.95,u)))
    s.char(p,XA(t),90,fc='focus' if u<.1 else 'shout' if u<.55 else 'smile' if u<1.7 else 'call',**H1)
    e=t-TSD
    if e<0:q=C['run'].at(t);ps=DD-FD_*2.0*(TSD-t)
    else:q=mix(C['run'].at(t),SL.at(min(e,1.75)),min(1,e/.08));ps=DD.copy();
    if e>1.4:q=mix(q,{**C['slump'].at(t),'pz':1.72},sg(1.4,1.75,e))
    s.char(q,ps,PSD,hs='m05',hcol=HC['gy'],kitc=YE,fc='focus' if e<.05 else 'shout' if e<.45 else 'surprise' if e<1.4 else 'tear')
    crowd(s,MA,t,TX+.1,True);s.flush();b=ballA(t);s.ball(b,rot=R((0,1,0),b[0]/.11*40))
    if e>0:puffs(s,lambda u:DD+FD_*float(SL.at(u-TSD)['pz']),FD_,TSD+.16,t,seed=7)
    return s.img(OW,OH)
# ---- 場面2 クロス→ヘディング
T2=5.6;TKC=.95;TKS=TKC-.46;THC=TKC+1.02;THS=THC-.50;YH=66
CP=np.array([17.2,-3.3,0]);YC=yawto(np.array([18.3,.5,0])-CP)
HV=fw(YH)
def headpt():
    G,A,_=fk(C['header'].at(.50));return R(Z,YH)@pt(G,A,2,(0,-.27,.80))
HB=np.array([18.0,.75,0]);BH=HB+headpt()+HV*.08
def Bp(t):
    if t<THS:return HB-HV*.55-HV*1.9*(THS-t)
    return HB-HV*.55+HV*.55*min(1.55,(t-THS)/.50) if t<THS+.80 else HB+HV*.55*.6
CB=CP+R(Z,YC)@ctoe('shoot',.46)+fw(YC)*.10;CB[2]=.11
TGT=np.array([21.0,-1.35,.95]);TF=.36;TG=THC+TF
vid.TGY=0
def ballH(t):
    if t<TKC:return CB
    if t<THC:
        k=(t-TKC)/(THC-TKC);p=CB*(1-k)+BH*k;p[2]+=4*1.25*k*(1-k);return p
    if t<TG:k=(t-THC)/TF;return BH*(1-k)+TGT*k
    s=t-TG;p=TGT.copy();p[0]=21+1.0*(1-math.exp(-s*14))-.3*sg(.1,.7,s);z=.95-3.5*s*s
    if z<.11:z=.11
    p[2]=z;return p
ME=[Man('m05','bk',BL,[(0,13.4,2.6),(1.9,16.6,2.2),(2.6,17.0,2.0),(4.0,HB[0]-.55,HB[1]+.55),(5.6,HB[0]-.55,HB[1]+.55)],.2),
    Man('w05','rd',BL,[(0,12.9,-.6),(2.0,15.9,-.5),(2.6,16.3,-.3),(3.9,HB[0]-.62,HB[1]-.55),(5.6,HB[0]-.62,HB[1]-.55)],.4),
    Man('m03','br',YE,[(0,19.3,-3.6),(.9,18.7,-3.0),(2.2,18.9,-2.6),(5.6,19.0,-2.5)],.6),
    Man('w08','gy',YE,[(0,17.6,2.6),(1.8,18.9,2.0),(5.6,19.1,1.9)],.1),
    Man('w01','bk',YE,[(0,14.7,.9),(1.9,16.9,.45),(5.6,17.0,.4)],.5)]
ME[4].w=[(0,14.3,-1.5),(1.9,16.6,-1.5),(5.6,16.8,-1.5)]
for m in ME:m.bake(ballH,T2)
NT=NET
def sceneH(t):
    global GOALCEL
    CUT=TG+.95
    if t<CUT:x=17.4+.9*sg(.6,1.9,t);s=Scene(SW,SH,(x-1.0,-10.2,3.5),(x+.1,.05,.85),25.5)
    else:k=t-CUT;b=Bp(9);s=Scene(SW,SH,b+np.array([.4-.1*k,-4.4+.15*k,1.1]),b+np.array([-.1,0,.62]),28)
    s.begin();n=NET.copy()
    if t>TG+.03:
        e=t-TG;a=.42*math.exp(-e*2.6)*abs(math.cos(e*9));w=np.exp(-((n[:,1]+1.35)**2+(n[:,2]-.9)**2)/.35)*np.clip((n[:,0]-21)/.5,0,1);n[:,0]+=a*w
    stadium(s,nets=n)
    q=mix(C['idle'].at(t),C['shoot'].at(max(0,min(1.35,t-TKS))),sg(TKS-.1,TKS+.05,t));q=mix(q,C['celebrate'].at(t),sg(TG+.2,TG+.5,t))
    s.char(q,CP,YC,hs='w08',hcol=HC['br'],kitc=BL,fc='focus' if t<TKC-.1 else 'shout' if t<TKC+.3 else 'call' if t<TG else 'smile')
    u=t-THS;q=C['run'].at(t) if u<0 else mix(C['run'].at(t),C['header'].at(min(1.35,u)),min(1,u/.08));y=YH
    tc=THS+1.1
    if t>tc:j=sg(tc,tc+.2,t);q=mix(q,C['celebrate'].at(t-tc),j);y=YH-(YH-10)*sg(tc,tc+.35,t)
    s.char(q,Bp(t),y,fc='call' if u<-.35 else 'focus' if u<.36 else 'dive' if u<.62 else 'normal' if t<TG+.1 else 'sparkle' if t<TG+1.8 else 'smile',**H2)
    # 競り合う守備
    d=t-THS-.10;dp=HB+np.array([.75,.75,0]);q=C['run'].at(t+.2) if d<0 else mix(C['run'].at(t+.2),C['header'].at(min(1.35,d)),min(1,d/.08));q=mix(q,C['slump'].at(t),sg(TG+.6,TG+1.0,t))
    s.char(q,dp-np.array([.9,.1,0])*max(0,-d)*1.4,95-120*sg(THS-.5,THS,t),hs='m05',hcol=HC['gd'],kitc=YE,fc='focus' if d<.3 else 'surprise' if t<TG+.7 else 'closed')
    s.char(dive_pose(t,THC+.10,True),(20.4,.15,0),-90,hs='w01',hcol=HC['gd'],kitc=vid.GK,fc='focus' if t<THC+.1 else 'dive' if t<TG+.5 else 'tear')
    GOALCEL=1;crowd(s,ME,t,TG,True);GOALCEL=0
    s.flush();b=ballH(t);s.ball(b,rot=R((0,1,0),b[0]/.11*40));netdraw(s);return s.img(OW,OH)
SOL=[('スライディングをかわす','hurdle',1.9,66),('ヘディングシュート','header',2.5,62)]
def solo(i,t):
    nm,cn,du,yaw=SOL[i];c=C[cn];tt=max(0,min(c.dur,(t-.3)*.62));p=c.at(tt);F=fw(yaw)
    if cn=='hurdle':
        base=F*(1.25*tt-.65);k=max(0,min(1,(tt-.13)/.61));a=F*(.13*1.25-.65+.26);b=a+F*(1.02*k);b[2]=.11+4*.62*k*(1-k);b=b if tt>.13 else np.append((base+F*.26)[:2],.11)
        if tt>.74:b=np.append((base+F*(.36))[:2],.11)
    else:
        base=np.zeros(3);G,A,_=fk(c.at(.5));h=R(Z,yaw)@pt(G,A,2,(0,-.27,.80))+F*.08;e=tt-.5
        b=h+np.array([-.2,-1.9,.6])*(-e)*2.2+np.array([0,0,-3*e*e]) if e<0 else h+F*6*e+np.array([0,0,-1.5*e])
    s=Scene(SW,SH,(0.05,-4.9,1.15),(.05,0,.66),29);s.begin();stadium(s)
    fc=('focus' if tt<.12 else 'shout' if tt<.6 else 'smile') if cn=='hurdle' else ('focus' if tt<.38 else 'dive' if tt<.62 else 'sparkle')
    s.char(p,base,yaw,fc=fc,**(H1 if cn=='hurdle' else H2));s.flush();s.ball(b,rot=R((0,1,0),b[0]/.11*40));return label(s.img(OW,OH),nm+'（ゆっくり）')
JOBS=[('1',i/30) for i in range(int(T1*30))]+[('2',i/30) for i in range(int(T2*30))]
for i,q in enumerate(SOL):JOBS+=[(i,k/30) for k in range(int(q[2]*30))]
def render(j):
    a,t=JOBS[j];return np.asarray(sceneA(t) if a=='1' else sceneH(t) if a=='2' else solo(a,t))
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
