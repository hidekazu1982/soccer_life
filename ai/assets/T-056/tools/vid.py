from clips import *;import sys,subprocess
from PIL import ImageDraw,ImageFont
import cv2
OW,OH=1280,720;SW,SH=1920,1080
FN=subprocess.run("fc-list :lang=ja file | grep -iE 'bold|black' | head -1",shell=True,capture_output=True,text=True).stdout.split(':')[0] or subprocess.run("fc-list :lang=ja file | head -1",shell=True,capture_output=True,text=True).stdout.split(':')[0]
F1=ImageFont.truetype(FN,44)
fw=lambda y:np.array([math.sin(math.radians(y)),-math.cos(math.radians(y)),0])
sg=lambda a,b,x:(lambda t:t*t*(3-2*t))(min(1,max(0,(x-a)/(b-a))))
H1=dict(hs='m05',hcol=(.24,.23,.29));H2=dict(hs='m03',hcol=(.75,.50,.36));HG=dict(hs='w01',hcol=(.88,.72,.40),kitc=((40,170,110),(30,40,45),(40,170,110)))
def dball(t,T): # ball lead in dribble
    u=((t-C['dribble'].meta['touch'])%T)/T;return .27+.20*math.sin(math.pi*u)**.8
NET=load('pitch_goal_right_net.npz')['V'].astype(float)
TA=1.56;TS=2.29;TCP=TA+.30;TCS=TS+.46
Adir=0;B0=np.array([10.45,2.1,0])
def Bpos(t):
    v=1.9
    if t<TS:return B0+np.array([v*t,-.20*t,0])
    s=t-TS;return B0+np.array([v*TS+.50*(1-math.exp(-s*3.6)),-.20*TS,0])
def Apos(t):
    a=np.array([9.3,-1.4,0])
    if t<TA:return a+np.array([1.35*t,0,0])
    s=t-TA;return a+np.array([1.35*TA+.22*(1-math.exp(-s*5)),.06*sg(0,.3,s),0])
Q90=R(Z,90)
def shootfoot(t): # world pos of right toe at contact
    G,A,_=fk(C['shoot'].at(.46));return Q90@pt(G,A,12,(-.062,-.075,.045))+Bpos(t)
PSH=shootfoot(TCS)+np.array([.10,0,0]);PSH[2]=.11
YP=math.degrees(math.atan2(PSH[0]-Apos(TCP)[0],-(PSH[1]-Apos(TCP)[1])))
def passfoot():
    G,A,_=fk(C['pass'].at(.30));p=R(Z,YP)@pt(G,A,12,(-.062,-.03,.045))+Apos(TCP)+fw(YP)*.12;p[2]=.11;return p
PPS=passfoot();TGT=np.array([21.0,1.72,1.22]);TFL=.46;TG=TCS+TFL
def ballpos(t):
    if t<TA:
        return Apos(t)+np.array([dball(t,.52),-.05,.11])
    if t<TCP:
        k=sg(TA,TCP,t);return (Apos(TA)+np.array([dball(TA,.52),-.05,.11]))*(1-k)+PPS*k
    if t<TCS:
        k=(t-TCP)/(TCS-TCP);k=1-(1-k)**1.25;return PPS*(1-k)+PSH*k
    if t<TG:
        k=(t-TCS)/TFL;p=PSH*(1-k)+TGT*k;p[2]+=.28*math.sin(math.pi*k);return p
    s=t-TG;p=TGT.copy();p[0]=21+1.02*(1-math.exp(-s*14))-.35*sg(.1,.7,s);z=TGT[2]-.5*7*s*s;p[1]=1.72-.1*sg(0,.6,s)
    if z<.11:
        s2=s-math.sqrt(2*(TGT[2]-.11)/7);z=.11+max(0,.9*s2-3.5*s2*s2) if s2<.257 else .11
    p[2]=z;return p
def roll(t,ax=(0,1,0)):
    return R(ax,t)
HC=dict(br=(.75,.50,.36),bk=(.24,.23,.29),gd=(.88,.72,.40),rd=(.72,.32,.27),gy=(.60,.62,.68))
BL=((30,90,200),(245,245,250),(30,90,200));YE=((245,200,30),(35,35,45),(245,200,30));GK=((40,170,110),(30,40,45),(40,170,110))
BEND=Bpos(9)
# 名前, 髪, 色, 服, 道のり [(t,x,y)...]
EX=[
('C','w05','rd',BL,[(0,12.6,4.9),(2.7,16.9,4.3),(3.3,17.2,4.0),(4.75,BEND[0]+.92,BEND[1]+.30),(7.4,BEND[0]+.92,BEND[1]+.30)]),
('D','w08','gy',BL,[(0,8.1,-3.1),(1.3,11.0,-3.3),(2.6,14.6,-2.9),(3.3,16.0,-2.3),(5.3,BEND[0]+1.78,BEND[1]+.62),(7.4,BEND[0]+1.78,BEND[1]+.62)]),
('E','w01','br',BL,[(0,6.9,1.0),(2.4,10.2,.9),(3.3,10.9,.9),(5.2,BEND[0]-1.75,BEND[1]+.75),(7.4,BEND[0]-1.75,BEND[1]+.75)]),
('F','m03','gd',BL,[(0,6.3,4.6),(3.0,9.6,4.9),(7.4,10.6,4.6)]),
('a','m03','bk',YE,[(0,13.7,-2.7),(1.2,12.95,-2.5),(2.0,12.9,-2.35),(3.0,13.5,-1.9),(7.4,13.7,-1.8)]),
('b','m05','rd',YE,[(0,10.9,3.3),(2.3,13.7,2.9),(2.9,14.1,2.85),(4.3,14.2,3.3),(7.4,14.3,3.4)]),
('c','w01','gy',YE,[(0,16.2,-1.2),(1.6,16.7,-.5),(2.7,17.0,.45),(3.1,17.05,.6),(7.4,17.1,.6)]),
('d','m03','br',YE,[(0,15.6,4.2),(2.6,18.0,3.7),(7.4,18.1,3.6)]),
('e','w08','bk',YE,[(0,14.4,-3.9),(2.6,17.5,-2.2),(3.2,17.8,-1.9),(7.4,17.8,-1.9)]),
('f','m05','gd',YE,[(0,7.6,-.3),(1.7,10.0,-.35),(2.8,11.9,.25),(3.3,12.1,.3),(7.4,12.1,.3)]),
('g','w05','bk',YE,[(0,9.3,5.9),(2.8,12.8,5.4),(7.4,13.2,5.3)]),
]
APTH=[(TG+.25,)+tuple(Apos(9)[:2]),(4.5,BEND[0]-.92,BEND[1]+.18),(7.4,BEND[0]-.92,BEND[1]+.18)]
def path(w,t):
    T_=[q[0] for q in w];f=lambda u:np.array([float(pchip(T_,[q[1] for q in w],u)),float(pchip(T_,[q[2] for q in w],u)),0.])
    return f(t),(f(t+.03)-f(t-.03))/.06
def track(w):
    ts=np.arange(-.2,7.6,1/30);P=[];ph=0;yaw=None;o=[]
    for t in ts:
        p,v=path(w,t);sp=np.linalg.norm(v);tb=ballpos(max(0,t))-p
        want=math.degrees(math.atan2(v[0],-v[1])) if sp>.45 else math.degrees(math.atan2(tb[0],-tb[1]))
        if yaw is None:yaw=want
        d=(want-yaw+180)%360-180;yaw+=np.clip(d*.22,-16,16);ph+=max(sp,.0)/1.9/30;o.append((p,sp,yaw,ph))
    return ts,o
TRK={e[0]:track(e[4]) for e in EX};TRK['A']=track(APTH)
def tr(n,t):ts,o=TRK[n];return o[min(len(o)-1,max(0,int(round((t+.2)*30))))]
def frame_story(t):
    CUT=4.45
    if t<CUT:
        cx=11.6+6.4*sg(1.2,2.75,t);k=sg(1.0,2.5,t);s=Scene(SW,SH,(cx+3.7-4.9*k,-9.3-.9*k,2.9+.6*k),(cx+.1-.5*(1-k),.55-.7*(1-k),.8),24)
    else:
        b=BEND;k=t-CUT;s=Scene(SW,SH,b+np.array([.35-.10*k,-4.7+.18*k,1.12]),b+np.array([0,0,.62]),29)
    s.begin();bg(s,None,t,TG)
    if t<TG+.3:
        pa=C['dribble'].at(t) if t<TA else C['pass'].at(min(t-TA,.9))
        if TA<=t<TA+.1:pa=mix(C['dribble'].at(t),pa,(t-TA)/.1)
        ya=90+(YP-90)*sg(TA-.05,TA+.22,t)
        if t<TA+.3:pa=dict(pa);pa['hy']-=24*(1-sg(TA-.15,TA+.25,t))
        fa='normal' if t<1.35 else 'focus' if t<TCP+.1 else 'call' if t<TG else 'sparkle'
        s.char(pa,Apos(t),ya,fc=fa,**H1)
    else:
        p,sp,yw,ph=tr('A',t);w=min(1,sp/1.4);j=sg(4.35,4.55,t);q=mix(mix(C['idle'].at(t),C['run'].at(ph*C['run'].dur/.44*.44),w),C['celebrate'].at(t+.21),j)
        s.char(q,p,yw*(1-j)+20*j,fc='smile',**H1)
    if t<TS:pb=C['run'].at(t+.13)
    else:
        pb=C['shoot'].at(min(t-TS,1.35))
        if t<TS+.1:pb=mix(C['run'].at(t+.13),pb,(t-TS)/.1)
    yb=90;tc=TS+1.5
    if t>tc:pb=mix(C['shoot'].at(1.35),C['celebrate'].at(t-tc),sg(0,.12,t-tc));yb=90-84*sg(tc,tc+.35,t)
    fb='call' if t<1.7 else 'focus' if t<TCS-.12 else 'shout' if t<TCS+.35 else 'normal' if t<TG+.12 else 'sparkle' if t<5.3 else 'smile'
    s.char(pb,Bpos(t),yb,fc=fb,**H2)
    tg=TCS+.16;pg=C['gk_ready'].at(t)
    if t>tg:pg=mix(pg,mirror(C['gk_dive_l'].at(min(1.7,t-tg))),min(1,(t-tg)/.08))
    s.char(pg,(20.35,.12,0),-90,hs='w01',hcol=HC['gd'],kitc=GK,fc='focus' if t<tg else 'dive' if t<TG+.55 else 'tear')
    for i,(n,h,hc,k,w_) in enumerate(EX):
        p,sp,yw,ph=tr(n,t);w=min(1,sp/1.3);bl=k is BL
        q=mix(C['idle'].at(t+i*.37),C['run'].at(ph*.44+i*.11),w)
        dl=.10+.05*(i%4)
        if t>TG+dl:
            if bl:
                f='sparkle' if t<4.2 else 'smile';near=sp<.5;j=sg(TG+dl,TG+dl+.2,t)*(1-w)
                q=mix(q,C['celebrate'].at(t*(.94+.03*i)+i*.17),j)
                if t>=CUT and near:yw=yw+((14-6*i-yw+180)%360-180)
            else:
                f='surprise' if t<TG+.65 else ('tear' if i%2 else 'closed');q=mix(q,C['slump'].at(t+i*.3),sg(TG+.55,TG+.95,t)*(1-w))
        else:f=('call' if bl else 'focus') if t<TCS else ('normal' if bl else 'surprise')
        s.char(q,p,yw,hs=h,hcol=HC[hc],kitc=k,fc=f)
    s.flush();s.ball(ballpos(t),rot=R((0,1,0),ballpos(t)[0]/.11*57.3*.6));netdraw(s)
    return s.img(OW,OH)
def bg(s,key,t,tg):
    n=NET.copy();
    if t>tg:
        e=t-tg;a=.42*math.exp(-e*2.6)*abs(math.cos(e*9)) if e>.03 else 0
        d=((n[:,1]-1.72)**2+(n[:,2]-1.1)**2);w=np.exp(-d/.35)*np.clip((n[:,0]-21.0)/.5,0,1);n[:,0]+=a*w
    stadium(s,nets=n)
def label(im,txt):
    d=ImageDraw.Draw(im,'RGBA');w=d.textlength(txt,font=F1);d.rounded_rectangle((40,36,40+w+56,110),16,fill=(16,28,60,225));d.rectangle((40,54,48,92),fill=(245,200,40,255));d.text((68,43),txt,font=F1,fill=(255,255,255));return im
SOLO=[('走る','run',1.8,64),('ドリブル','dribble',2.1,58),('パス','pass',1.9,62),('シュート','shoot',2.6,62),('キーパーの構え','gk_ready',1.6,-12),('セーブ','gk_dive_l',2.3,-4),('ゴールの喜び','celebrate',1.9,14)]
def face_solo(cn,t,tt):
    if cn=='run':return 'normal'
    if cn=='dribble':return 'focus' if t<1.0 else 'call'
    if cn=='pass':return 'focus' if tt<.36 else 'call'
    if cn=='shoot':return 'focus' if tt<.32 else 'shout' if tt<.85 else 'sparkle'
    if cn=='gk_ready':return 'focus' if t<1.0 else 'shout'
    if cn=='gk_dive_l':return ('focus' if tt<.10 else 'dive' if tt<.95 else 'relief')
    return 'sparkle' if t<.95 else 'smile'
def frame_solo(i,t):
    nm,cn,du,yaw=SOLO[i];c=C[cn];gk=cn.startswith('gk');base=np.array([0,0,0.])
    x=0;b=None;tt=t;hero=dict(HG) if gk else (dict(H2) if cn in('shoot','celebrate','run') else dict(H1))
    cam=[(.0,-4.3,1.05),(0,0,.52),27]
    if c.loop:
        p=c.at(t);v=c.meta.get('speed',0);d=fw(yaw)*v*t;base=d*1.0;cam[0]=tuple(np.array(cam[0])+d);cam[1]=tuple(np.array(cam[1])+d)
        if cn=='dribble':q=base+fw(yaw)*dball(t,c.dur)+np.array([0,0,.11]);b=(q,q[0])
    else:
        st=.35 if cn!='gk_dive_l' else .5;slow=.6 if cn!='gk_dive_l' else .75
        tt=max(0,(t-st)*slow);tt=min(tt,c.dur);p=c.at(tt)
        if cn=='gk_dive_l':
            if t<st:p=C['gk_ready'].at(t+.3)
            elif t<st+.12:p=mix(C['gk_ready'].at(t+.3),p,(t-st)/.12)
            cam=[(.75,-4.9,1.0),(.75,0,.62),30]
            G,A,_=fk(c.at(.42));hc=(pt(G,A,13,HD[13])+pt(G,A,14,HD[14]))/2+np.array([.02,-.17,.02])
            if tt<.42:k=tt/.42;s0=np.array([-.3,-5.6,.25]);q=s0*(1-k)+hc*k;q[2]+=.25*math.sin(math.pi*k)
            else:e=tt-.42;q=hc+np.array([.9*e,-2.4*e,1.5*e-3.2*e*e]);q[2]=max(.11,q[2])
            b=(q,q[1]*2) if t>=st else None
        else:
            tc=c.meta['contact'];G,A,_=fk(c.at(tc));Qy=R(Z,yaw);f=Qy@pt(G,A,12,(-.062,-.075,.045))+fw(yaw)*(.10 if cn=='shoot' else .11);f[2]=.11
            if tt<tc:q=f
            else:e=tt-tc;q=f+fw(yaw)*(9*e if cn=='shoot' else 4.2*e);q[2]=.11+(2.2*e if cn=='shoot' else 0)
            b=(q,q[0])
    s=Scene(SW,SH,*cam);s.begin();stadium(s);s.char(p,base,yaw,fc=face_solo(cn,t,tt),**hero);s.flush()
    if b is not None:s.ball(b[0],rot=R((0,1,0),b[1]/.11*57.3))
    im=s.img(OW,OH)
    return label(im,nm+('（ゆっくり）' if not c.loop else ''))
FPS=30;ST=7.2
JOBS=[('s',i/FPS) for i in range(int(ST*FPS))]
for i,(a,b,du,y) in enumerate(SOLO):JOBS+=[(i,k/FPS) for k in range(int(du*FPS))]
def render(j):
    a,t=JOBS[j];im=frame_story(t) if a=='s' else frame_solo(a,t)
    return np.asarray(im)
if __name__=='__main__':
    if sys.argv[1]=='still':
        n=[int(x) for x in sys.argv[2:]];W_=Image.new('RGB',(640*3,360*((len(n)+2)//3)))
        for i,j in enumerate(n):W_.paste(Image.fromarray(render(j)).resize((640,360)),(i%3*640,i//3*360))
        W_.save('s.png')
    else:
        from multiprocessing import Pool
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','%dx%d'%(OW,OH),'-r','30','-i','-','-c:v','libx264','-crf','19','-preset','medium','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
        with Pool(2) as P:
            for a in P.imap(render,range(len(JOBS)),chunksize=4):p.stdin.write(a.tobytes())
        p.stdin.close();p.wait();print(len(JOBS))
