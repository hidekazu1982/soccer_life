import goals,vid4
from goals import *
from vid4 import fall
# 外すパターン 5 つ。シュートを打つまでは、決まる場面と同じ
class Cap:
    def __init__(s):s.q=[]
    def char(s,p,pos=(0,0,0),yaw=0,**k):s.q.append([p,np.array(pos,float),yaw,k])
def hold(ms,t0):                                       # ゴールのあとに集まる道のりをやめて、その場に残る
    for m in ms:
        w=[x for x in m.w if x[0]<=t0] or [m.w[0]]
        if len(w)==len(m.w):continue
        n=m.w[len(w)];l=w[-1];k=min(1,.55/max(.01,n[0]-l[0]));e=(l[0]+.8,l[1]+(n[1]-l[1])*k*.5,l[2]+(n[2]-l[2])*k*.5);m.w=w+[e,(9,e[1]+.02,e[2])]
    return ms
class Miss:
    kind='save';vel=(-1.7,-2.3,1.6);over=1.0;cut=.62
    def ready(s):
        s.TC=s.TS+.46;s.TG=s.TC+s.fl;s.T=s.TG+1.62;s.CUT=s.TG+s.cut;s.M=hold(s.men(),s.TC+.2)
        for m in s.M:m.bake(s.ball,s.T)
    def shot(s,t,p0):
        k=(t-s.TC)/s.fl
        if k<=s.over+1e-6:p=p0*(1-k)+s.tgt*k;p[2]+=4*s.arc*k*(1-k);return p
        e0=s.shot(s.TC+s.fl*s.over,p0);return fall(e0,np.array(s.vel,float),t-s.TC-s.fl*s.over)
    def shooter(s,t,pre):
        if t<s.TS:p=pre
        else:
            p=C['shoot'].at(min(t-s.TS,1.35))
            if t<s.TS+.1:p=mix(pre,p,(t-s.TS)/.1)
        sl=C['slump'].at(t+.4);sl['hp']-=14 if s.kind=='miss' else 0;p=mix(p,sl,sg(s.TG+.35,s.TG+.75,t))
        y=s.yb if not(s.kind=='miss' and t>=s.CUT) else 28
        return p,y,s.fpre(t) if t<s.TC-.12 else 'shout' if t<s.TG else 'surprise' if t<s.TG+.7 else 'closed'
    def keeper(s,t):
        tg=s.TG-.42;return kd(t,tg,s.side),KP,-90,'focus' if t<tg else 'dive' if t<s.TG+.42 else 'relief'
    def close(s,t):
        u=t-s.CUT;y=s.tgt[1]
        if s.kind=='save':return np.array([17.6+.12*u,y*.12,.64]),np.array([20.25,y*1.32,.42]),30
        b=s.Bpos(9);return b+np.array([1.2,-3.2+.1*u,1.0]),b+np.array([.05,0,.64]),29
    def draw(s,t):
        if t<s.CUT or s.kind=='post':
            e,a,f=s.cam(t);z=sg(s.TG+.1,s.TG+.8,t)
            if s.kind=='post':
                q=t-s.TG;sh=.05*math.exp(-q*9)*math.sin(q*70) if q>0 else 0;a=a+np.array([.3,.45,.12+sh])*z+np.array([0,0,sh]);e=e+np.array([.2,1.2,-.4])*z
            if s.kind=='miss':a=a+np.array([.2,0,.35])*sg(s.TC+.3,s.TG,t)
        else:e,a,f=s.close(t)
        c=Scene(SW,SH,tuple(e),tuple(a),f);c.begin();stadium(c);x,y=Cap(),Cap();t0=s.TG+.2;s.act(x,min(t,t0));s.act(y,t);w=sg(s.TG+.15,s.TG+.55,t)
        for i,(l,n) in enumerate(zip(x.q,y.q)):
            p,pos,yw,k=l if i!=1 else n;k=dict(k);kit=k.get('kitc')
            if i==0:p=mix(p,C['slump'].at(t+.2),w);k['fc']='call' if t<s.TG else 'surprise' if t<s.TG+.6 else 'closed'
            elif i>1 and kit is YE:
                p=n[0] if t<s.TG+.45 else mix(n[0],C['idle'].at(t),sg(s.TG+.45,s.TG+.8,t));k['fc']=k['fc'] if t<s.TG+.1 else 'relief'
            elif i>1:p,pos,yw,k['fc']=s.keeper(t)
            c.char(p,pos,yw,**k)
        for i,m in enumerate(s.M):
            pp,ps,yy=m.pose(t);bl=m.kw['kitc'] is BL;d=s.TG+.08+.05*(i%4);w=1-min(1,m_speed(m,min(t,s.T-.05))/1.2)
            if bl:pp=mix(pp,C['slump'].at(t+i*.3),sg(s.TG+.45,s.TG+.85,t)*w)
            fc=('call' if bl else 'focus') if t<s.TC else ('normal' if bl else 'surprise') if t<d else ('surprise' if t<s.TG+.7 else 'closed') if bl else ('relief' if i%2 else 'call')
            c.char(pp,ps,yy,fc=fc,**m.kw)
        c.flush();b=s.ball(t);c.ball(b,rot=R((0,1,0),b[0]/.11*34));s.fx(c,t);netdraw(c);return c.img(OW,OH)
class SoloSave(Miss,Solo):
    side=-1;fl=.42;arc=.05;tgt=khand(-1);vel=(-1.0,-2.0,1.6)
class LongPost(Miss,Long):
    kind='post';side=1;tgt=np.array([20.93,1.25,1.80]);vel=(-3.3,.9,2.1);arc=.14
    def keeper(s,t):
        tg=s.TG-.40;return kd(t,tg,1),KP,-90,'focus' if t<tg else 'dive' if t<s.TG+.2 else 'surprise' if t<s.TG+.7 else 'relief'
class LoopMiss(Miss,Loop):
    kind='miss';tgt=np.array([21.0,.22,2.28]);arc=1.02;fl=.92;over=1.28;vel=(1.2,.05,-2.6);cut=.75
    def keeper(s,t):
        x=Cap();Loop.act(s,x,min(t,s.TC+1.06));p,pos,y,k=x.q[2];return mix(p,C['idle'].at(t),sg(s.TC+.9,s.TC+1.2,t)),pos,y,k['fc'] if t<s.TG+.2 else 'relief'
class RebSave(Miss,Reb):
    side=1;yb=80;tgt=np.array([20.02,1.36,.50]);fl=.22;arc=.03;vel=(-1.5,-2.3,2.5);cut=.55;KY=1.30
    def keeper(s,t):
        tg=s.TH1-.42;p=kd(t,tg,1);k=sg(s.TH1+.28,s.TC-.02,t);q=C['gk_ready'].at(t);u=sg(s.TC-.15,s.TC+.05,t)*(1-sg(s.TG+.35,s.TG+.7,t))
        for a in('aL','aR'):
            for n,v in(('s',84),('r',24),('e',14)):q[a+n]=q[a+n]*(1-u)+v*u
        p=mix(p,q,k);return p,KP+np.array([0,(s.KY-KP[1])*k,0]),-90,'focus' if t<tg else 'dive' if t<s.TH1+.35 else 'focus' if t<s.TC-.1 else 'shout' if t<s.TG+.35 else 'relief'
    def close(s,t):u=t-s.CUT;return np.array([18.35+.06*u,-.55,.72]),np.array([20.3,1.28,.55]),29
class HeadSave(Miss):
    TS=THS;fl=.42;arc=.03;KQ=np.array([20.4,.15,0]);tgt=khand(-1)+np.array([.05,.03,0]);yb=YH;side=-1
    def ready(s):
        s.TC=THC;s.TG=s.TC+s.fl;s.T=s.TG+1.62;s.CUT=s.TG+s.cut
        s.M=[Man('m05','bk',BL,[(0,13.4,2.6),(1.9,16.6,2.2),(9,17.0,2.0)],.2),Man('w05','rd',BL,[(0,12.9,-.6),(2.0,15.9,-.5),(9,16.3,-.3)],.4),Man('m03','br',YE,[(0,19.3,-3.6),(.9,18.7,-3.0),(2.2,18.9,-2.6),(9,19.0,-2.5)],.6),Man('w08','gy',YE,[(0,17.6,2.6),(1.8,18.9,2.0),(9,19.1,1.9)],.1),Man('w01','bk',YE,[(0,14.3,-1.5),(1.9,16.6,-1.5),(9,16.8,-1.5)],.5)]
        for m in s.M:m.bake(s.ball,s.T)
    def ball(s,t):return ballH(t) if t<THC else s.shot(t,BH)
    def cam(s,t):x=17.4+.9*sg(.6,1.9,t);return np.array([x-1.0,-10.2,3.5]),np.array([x+.1,.05,.85]),25.5
    def fx(s,c,t):pass
    def act(s,c,t):
        q=mix(C['idle'].at(t),C['shoot'].at(max(0,min(1.35,t-TKS))),sg(TKS-.1,TKS+.05,t));c.char(q,CP,YC,hs='w08',hcol=HC['br'],kitc=BL,fc='call')
        u=t-THS;q=C['run'].at(t) if u<0 else mix(C['run'].at(t),C['header'].at(min(1.35,u)),min(1,u/.08));q=mix(q,C['slump'].at(t),sg(THS+1.05,THS+1.45,t))
        c.char(q,Bp(t),YH,fc='call' if u<-.35 else 'focus' if u<.36 else 'dive' if u<.62 else 'surprise' if t<s.TG+.7 else 'closed',**H2)
        d=t-THS-.10;dp=HB+np.array([.75,.75,0]);q=C['run'].at(t+.2) if d<0 else mix(C['run'].at(t+.2),C['header'].at(min(1.35,d)),min(1,d/.08))
        c.char(q,dp-np.array([.9,.1,0])*max(0,-d)*1.4,95-120*sg(THS-.5,THS,t),hs='m05',hcol=HC['gd'],kitc=YE,fc='focus' if d<.3 else 'surprise')
        c.char(C['idle'].at(t),s.KQ,-90,hs='w01',hcol=HC['gd'],kitc=vid.GK,fc='focus')
    def keeper(s,t):p,_,y,f=Miss.keeper(s,t);return p,s.KQ,y,f
MI={'save_solo':(SoloSave(),'ドリブルで抜く→セーブ'),'post_long':(LongPost(),'ミドル→バー'),'miss_loop':(LoopMiss(),'ループ→枠の上'),'save_reb':(RebSave(),'こぼれ球→キーパーが起きて止める'),'save_header':(HeadSave(),'ヘディング→セーブ')}
for g,_ in MI.values():g.ready()
JOBS=[(k,i/30) for k,(g,_) in MI.items() for i in range(int(g.T*30))]
def render(j):k,t=JOBS[j];return np.asarray(label(MI[k][0].draw(t),MI[k][1]))
if __name__=='__main__':
    for k,(g,_) in MI.items():print(k,'TC %.3f TG %.3f T %.2f'%(g.TC,g.TG,g.T),'ball',g.ball(g.TC-1e-6).round(2),'end',np.round(g.tgt,2))
    if sys.argv[1]=='still':
        n=[]
        for k,(g,_) in MI.items():
            b=sum(1 for q in JOBS[:next(i for i,x in enumerate(JOBS) if x[0]==k)])
            n+=[b+int(max(0,min(g.T-.05,u))*30) for u in(g.TC-.45,g.TC,g.TC+g.fl*.6,g.TG,g.TG+.3,g.TG+1.4)]
        W_=Image.new('RGB',(480*6,270*5))
        for i,j in enumerate(n):W_.paste(Image.fromarray(render(j)).resize((480,270)),(i%6*480,i//6*270))
        W_.save('m.png')
    else:
        from multiprocessing import Pool
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','%dx%d'%(OW,OH),'-r','30','-i','-','-c:v','libx264','-crf','25','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
        with Pool(3) as P:
            for a in P.imap(render,range(len(JOBS)),chunksize=4):p.stdin.write(a.tobytes())
        p.stdin.close();p.wait()
