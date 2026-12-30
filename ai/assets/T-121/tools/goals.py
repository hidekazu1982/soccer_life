import vid3
from vid3 import *
# ゴールの新しい形 4 つ。並びはどれも、攻撃の 1 人目＝A（助けた人）、2 人目＝B（決めた人）
def sft(yaw):
    G,A,_=fk(C['shoot'].at(.46));q=R(Z,yaw)@pt(G,A,12,(-.062,-.075,.045))+fw(yaw)*.10;q[2]=.11;return q
KP=np.array([20.35,.12,0])
def khand(side):
    p=C['gk_dive_l'].at(.42);p=p if side<0 else mirror(p);G,A,_=fk(p)
    return R(Z,-90)@((pt(G,A,13,HD[13])+pt(G,A,14,HD[14]))/2)+KP+np.array([-.15,0,.02])
def innet(tg,s):
    p=tg.copy();p[0]=21+1.0*(1-math.exp(-s*14))-.32*sg(.1,.7,s);z=tg[2]-3.5*s*s
    if z<.11:
        s2=s-math.sqrt(max(0,tg[2]-.11)/3.5);z=.11+max(0,.9*s2-3.5*s2*s2) if s2<.257 else .11
    p[2]=z;return p
def kd(t,tg,side):
    p=C['gk_ready'].at(t)
    if t>tg:
        q=C['gk_dive_l'].at(min(1.7,t-tg));q=q if side<0 else mirror(q);p=mix(p,q,min(1,(t-tg)/.08))
    return p
class G:                                              # 1 つのゴールの場面
    tail=3.95
    def fin(s,x):                                     # 決めた人のまわりへ集まる道のり
        b=s.Bpos(9);return b
    def ready(s):
        s.TC=s.TS+.46;s.TG=s.TC+s.fl;s.T=s.TG+s.tail;s.CUT=s.TG+1.2;s.P0=s.ball(s.TC-1e-6);s.M=s.men()
        for m in s.M:m.bake(s.ball,s.T)
    def shot(s,t,p0):                                 # 当たってからのボール
        if t<s.TG:
            k=(t-s.TC)/s.fl;p=p0*(1-k)+s.tgt*k;p[2]+=4*s.arc*k*(1-k);return p
        return innet(s.tgt,t-s.TG)
    def shooter(s,t,pre):                             # 蹴ってから喜ぶまで
        if t<s.TS:p=pre
        else:
            p=C['shoot'].at(min(t-s.TS,1.35))
            if t<s.TS+.1:p=mix(pre,p,(t-s.TS)/.1)
        y=s.yb;tc=s.TS+1.4
        if t>tc:p=mix(C['shoot'].at(1.35),C['celebrate'].at(t-tc),sg(0,.12,t-tc));y=s.yb+(8-s.yb)*sg(tc,tc+.35,t)
        f=s.fpre(t) if t<s.TC-.12 else 'shout' if t<s.TC+.32 else 'normal' if t<s.TG+.1 else 'sparkle' if t<s.CUT+1.1 else 'smile'
        return p,y,f
    def fpre(s,t):return 'focus'
    def draw(s,t):
        if t<s.CUT:e,a,f=s.cam(t)
        else:
            b=s.Bpos(9);k=t-s.CUT;e,a,f=b+np.array([.35-.08*k,-4.5+.15*k,1.10]),b+np.array([0,0,.64]),30
        c=Scene(SW,SH,tuple(e),tuple(a),f);c.begin();n=NET.copy()
        if t>s.TG+.03:
            q=t-s.TG;h=.42*math.exp(-q*2.6)*abs(math.cos(q*9));w=np.exp(-((n[:,1]-s.tgt[1])**2+(n[:,2]-s.tgt[2])**2)/.35)*np.clip((n[:,0]-21)/.5,0,1);n[:,0]+=h*w
        stadium(c,nets=n);s.act(c,t)
        for i,m in enumerate(s.M):
            pp,ps,yy=m.pose(t);bl=m.kw['kitc'] is BL;d=s.TG+.08+.05*(i%4);w=1-min(1,m_speed(m,t)/1.2)
            if t>d:
                pp=mix(pp,C['celebrate'].at(t*(.94+.03*i)+i*.17) if bl else C['slump'].at(t+i*.3),(sg(d,d+.2,t) if bl else sg(s.TG+.5,s.TG+.9,t))*w)
                if bl and t>s.CUT-.3:yy=yy+((12-5*i-yy+180)%360-180)*w
            fc=('call' if bl else 'focus') if t<s.TC else ('normal' if bl else 'surprise') if t<d else ('sparkle' if t<s.CUT+.6 else 'smile') if bl else ('surprise' if t<s.TG+.7 else 'tear' if i%2 else 'closed')
            c.char(pp,ps,yy,fc=fc,**m.kw)
        c.flush();b=s.ball(t);c.ball(b,rot=R((0,1,0),b[0]/.11*40));s.fx(c,t);netdraw(c);return c.img(OW,OH)
    def fx(s,c,t):pass
def m_speed(m,t):
    f=lambda u:np.array(m.pose(max(0,u))[1],float);return np.linalg.norm(f(t+.03)-f(t-.03))/.06
def after(b0,yb,s):return b0+fw(yb)*.50*(1-math.exp(-s*3.6))
def gather(b,k,T,TG):                                 # 味方が集まる先
    o=[(-.92,.18),(.92,.30),(1.75,.62),(-1.72,.70)][k];return (TG+1.75+.1*k,b[0]+o[0],b[1]+o[1])
# ---- 1 ドリブルで抜いてゴール
class Solo(G):
    fl=.40;arc=.05;yb=90;TS=2.62;tgt=np.array([21.0,-1.78,.42]);O=np.array([15.0,.45,0])
    def Bpos(s,t):return s.O+XA(t) if t<s.TS else after(s.O+XA(s.TS),90,t-s.TS)
    def ball(s,t):
        pc=after(s.O+XA(s.TS),90,.46)+sft(90)
        if t<s.TC:
            k=sg(s.TS-.35,s.TS+.25,t);return (s.O+ballA(min(t,s.TS+.1)))*(1-k)+pc*k
        return s.shot(t,pc)
    def men(s):
        b=s.Bpos(9)
        return [Man('w05','rd',BL,[(0,12.0,3.6),(2.6,16.2,3.4),(3.2,16.6,3.1),gather(b,1,0,s.TG),(9,b[0]+.92,b[1]+.30)],.2),Man('w01','br',BL,[(0,11.2,-2.4),(2.6,14.9,-2.5),(3.2,15.3,-2.1),gather(b,3,0,s.TG),(9,b[0]-1.72,b[1]+.70)],.4),
          Man('m03','bk',YE,[(0,18.2,-2.9),(2.0,18.45,-2.65),(3.6,18.5,-2.65),(4.6,20.3,-3.0),(9,20.5,-3.0)],.4),Man('m03','gd',YE,[(0,13.2,2.5),(2.4,15.9,1.9),(3.4,16.6,1.7),(9,16.7,1.8)],.6),Man('w08','bk',YE,[(0,18.6,2.4),(2.4,18.7,1.7),(9,18.8,1.6)],.5)]
    def cam(s,t):x=13.4+4.6*sg(.7,2.7,t);return np.array([x-.7,-9.2,2.9]),np.array([x+.2,.35,.72]),24.5
    def act(s,c,t):
        b=s.Bpos(9);ta=s.TG+1.7;k=sg(.2,ta,t);a=np.array([12.2,-1.2,0])*(1-k)+np.array([b[0]-.92,b[1]+.18,0])*k;w=1-sg(ta-.3,ta,t)
        c.char(mix(C['celebrate'].at(t+.21),C['run'].at(t+.1),w),a,90-74*(1-w),fc='call' if t<s.TG else 'sparkle' if t<s.CUT else 'smile',**H1)
        pre=C['dribble'].at(t);u=t-TJ
        if 0<=u<.95:pre=mix(pre,C['hurdle'].at(u),min(1,u/.08)*(1-sg(.80,.95,u)))
        p,y,f=s.shooter(t,pre);c.char(p,s.Bpos(t),y,fc=('focus' if t<TJ+.1 else 'shout' if t<TJ+.55 else 'focus') if t<s.TC-.12 else f,**H2)
        e=t-TSD
        if e<0:q=C['run'].at(t);ps=DD-FD_*2.0*(TSD-t)
        else:q=mix(C['run'].at(t),SL.at(min(e,1.75)),min(1,e/.08));ps=DD.copy()
        if e>1.4:q=mix(q,{**C['slump'].at(t),'pz':1.72},sg(1.4,1.75,e))
        c.char(q,s.O+ps,PSD,hs='m05',hcol=HC['gy'],kitc=YE,fc='focus' if e<.05 else 'shout' if e<.45 else 'surprise' if e<1.4 else 'tear')
        tg=s.TC+.06;c.char(kd(t,tg,-1),KP,-90,hs='w01',hcol=HC['gd'],kitc=vid.GK,fc='focus' if t<tg else 'dive' if t<s.TG+.5 else 'tear')
    def fx(s,c,t):
        if t>TSD:puffs(c,lambda u:s.O+DD+FD_*float(SL.at(u-TSD)['pz']),FD_,TSD+.16,t,seed=7)
# ---- 2 ミドルシュート
class Long(G):
    fl=.66;arc=.16;yb=82;TS=1.72;tgt=np.array([21.0,1.70,1.50]);b0=np.array([10.3,-.75,0])
    def Bpos(s,t):
        p=lambda u:s.b0+np.array([1.35*u,0,0]);return p(t) if t<s.TS else after(p(s.TS),s.yb,t-s.TS)
    def ball(s,t):
        pc=after(s.b0+np.array([1.35*s.TS,0,0]),s.yb,.46)+sft(s.yb)
        if t<s.TC:
            k=sg(s.TS-.3,s.TS+.2,t);u=min(t,s.TS);return (s.Bpos(u)+np.array([dball(u,.52),-.05,.11]))*(1-k)+pc*k
        return s.shot(t,pc)
    def men(s):
        b=s.Bpos(9)
        return [Man('w05','rd',BL,[(0,13.4,3.2),(1.8,16.4,2.7),(2.7,16.9,2.4),gather(b,1,0,s.TG),(9,b[0]+.92,b[1]+.30)],.2),Man('w08','gy',BL,[(0,14.0,-3.0),(1.8,16.6,-2.5),(2.7,17.0,-2.2),gather(b,2,0,s.TG),(9,b[0]+1.75,b[1]+.62)],.4),
          Man('m03','bk',YE,[(0,16.9,-1.4),(1.8,17.1,-1.1),(9,17.3,-1.0)],.4),Man('m05','rd',YE,[(0,15.8,1.9),(1.8,16.9,1.6),(9,17.1,1.6)],.6),Man('w01','br',YE,[(0,18.8,.9),(1.8,18.5,.75),(9,18.7,.8)],.5)]
    def cam(s,t):x=12.6+5.9*sg(s.TC-.35,s.TG+.05,t);return np.array([x-1.3,-10.0,3.3]),np.array([x+.3,.2,.85]),25
    def act(s,c,t):
        b=s.Bpos(9);ta=s.TG+1.7;k=sg(s.TG,ta,t);a=np.array([8.9+1.0*min(t,2.2),1.5,0]);a=a*(1-k)+np.array([b[0]-.92,b[1]+.18,0])*k;w=1-sg(ta-.3,ta,t)
        q=mix(C['celebrate'].at(t+.21),mix(C['idle'].at(t),C['run'].at(t+.1),1-sg(1.9,2.3,t)+sg(s.TG,s.TG+.2,t)),w);c.char(q,a,90-74*(1-w),fc='call' if t<s.TG else 'sparkle' if t<s.CUT else 'smile',**H1)
        p,y,f=s.shooter(t,C['dribble'].at(t));c.char(p,s.Bpos(t),y,fc=f,**H2)
        tl=s.TC-.10;q=C['gk_ready'].at(t)
        if t>tl:q=mix(q,C['lunge'].at(min(1.05,t-tl)),min(1,(t-tl)/.08))
        q=mix(q,C['slump'].at(t),sg(s.TG+.5,s.TG+.9,t));c.char(q,(14.6-.30*sg(.8,1.9,t)+2.4*sg(s.TG+.1,s.CUT+.2,t),.12,0),-90,hs='m05',hcol=HC['gy'],kitc=YE,fc='focus' if t<tl else 'shout' if t<s.TC+.2 else 'surprise' if t<s.TG+.7 else 'closed')
        tg=s.TG-.46;c.char(kd(t,tg,1),KP,-90,hs='w01',hcol=HC['gd'],kitc=vid.GK,fc='focus' if t<tg else 'dive' if t<s.TG+.5 else 'tear')
# ---- 3 ループシュート（飛び出したキーパーの上を越す）
class Loop(G):
    fl=.98;arc=1.42;yb=90;TS=1.90;tgt=np.array([21.0,.20,.55]);b0=np.array([12.7,.25,0])
    Bpos=Long.Bpos;ball=Long.ball
    def men(s):
        b=s.Bpos(9)
        return [Man('w05','rd',BL,[(0,12.6,3.7),(2.0,15.6,3.3),(3.0,16.2,3.0),gather(b,1,0,s.TG),(9,b[0]+.92,b[1]+.30)],.2),Man('w01','br',BL,[(0,11.4,-2.5),(2.0,14.0,-2.4),(3.0,14.6,-2.1),gather(b,3,0,s.TG),(9,b[0]-1.72,b[1]+.70)],.4),
          Man('m03','bk',YE,[(0,12.3,-1.3),(2.0,14.0,-1.3),(2.8,14.3,-1.3),(4.5,12.7,-1.0),(9,12.6,-1.0)],.4),Man('m05','rd',YE,[(0,11.6,1.8),(2.0,14.0,1.5),(3.0,14.6,1.5),(9,14.8,1.5)],.6)]
    def cam(s,t):x=14.6+3.6*sg(.6,s.TG-.1,t);return np.array([x-.9,-9.8,2.7]),np.array([x+.35,.2,1.0]),25.5
    def act(s,c,t):
        b=s.Bpos(9);ta=s.TG+1.7;k=sg(.2,ta,t);a=np.array([10.6,1.0,0])*(1-k)+np.array([b[0]-.92,b[1]+.18,0])*k;w=1-sg(ta-.3,ta,t)
        c.char(mix(C['celebrate'].at(t+.21),C['run'].at(t+.1),w),a,90-74*(1-w),fc='call' if t<s.TG else 'sparkle' if t<s.CUT else 'smile',**H1)
        p,y,f=s.shooter(t,C['dribble'].at(t));c.char(p,s.Bpos(t),y,fc=f,**H2)
        k=sg(.55,s.TC-.05,t);kp=KP*(1-k)+np.array([17.5,.22,0])*k;r=sg(.5,.7,t)*(1-sg(s.TC-.35,s.TC-.1,t));q=mix(C['gk_ready'].at(t),C['run'].at(t),r)
        j=t-(s.TC+.12);yk=-90
        if j>0:                                       # 跳んで手を伸ばすが届かない
            u=C['celebrate'].at(min(.32,j));u=dict(u);u['py']*=.8;q=mix(q,u,min(1,j/.08)*(1-sg(.42,.62,j)))
        if j>.55:yk=-90+175*sg(.55,.95,j);q=mix(q,C['slump'].at(t),sg(.95,1.3,j))
        c.char(q,kp,yk,hs='w01',hcol=HC['gd'],kitc=vid.GK,fc='focus' if j<0 else 'dive' if j<.45 else 'surprise' if t<s.TG+.5 else 'tear')
# ---- 4 こぼれ球を押し込む（A のシュートをキーパーがはじき、B が決める）
class Reb(G):
    fl=.30;arc=.02;TA0=.85;yb=47;tgt=np.array([21.0,-.75,.40]);SH_=khand(1);DR=np.array([18.55,1.62,.11])
    TA1=.85+.46;TH1=TA1+.46;TS=TH1+.62-.46+.10;a0=np.array([13.2,-1.15,0]);ya=94
    def Apos(s,t):p=lambda u:s.a0+np.array([1.5*u,0,0]);return p(t) if t<s.TA0 else after(p(s.TA0),s.ya,t-s.TA0)
    def Bpos(s,t):
        e=s.DR-sft(s.yb);e[2]=0;st=e-fw(s.yb)*.50*(1-math.exp(-.46*3.6))
        if t>=s.TS:return after(st,s.yb,t-s.TS)
        k=t/s.TS;a=np.array([14.6,2.9,0]);return a*(1-k)+st*k
    def ball(s,t):
        pc=s.Apos(s.TA1)+sft(s.ya)
        if t<s.TA1:k=sg(s.TA0-.3,s.TA0+.2,t);u=min(t,s.TA0);return (s.Apos(u)+np.array([dball(u,.52),-.05,.11]))*(1-k)+pc*k
        if t<s.TH1:k=(t-s.TA1)/(s.TH1-s.TA1);p=pc*(1-k)+s.SH_*k;p[2]+=.2*math.sin(math.pi*k);return p
        if t<s.TC:
            k=(t-s.TH1)/(s.TC-s.TH1);p=s.SH_*(1-k)+s.DR*k
            h=s.SH_[2]*(1-(k/.55)**2)+.5*4*(k/.55)*(1-k/.55)*.4 if k<.55 else .22*4*((k-.55)/.45)*(1-(k-.55)/.45);p[2]=.11+max(0,h);return p
        return s.shot(t,s.DR.copy())
    def men(s):
        b=s.Bpos(9)
        return [Man('w05','rd',BL,[(0,13.6,4.6),(2.0,15.8,4.4),(2.6,16.2,4.0),gather(b,3,0,s.TG),(9,b[0]-1.72,b[1]+.70)],.2),Man('w08','gy',BL,[(0,14.2,-3.5),(2.0,16.3,-3.0),(2.6,16.7,-2.6),gather(b,1,0,s.TG),(9,b[0]+.92,b[1]+.30)],.4),
          Man('m03','bk',YE,[(0,16.6,-2.6),(1.8,16.6,-2.3),(2.8,16.3,-2.3),(4.0,15.0,-2.4),(9,14.9,-2.4)],.4),Man('m05','rd',YE,[(0,15.0,.6),(1.8,16.4,.5),(2.6,16.7,.5),(4.0,15.4,.0),(9,15.3,.0)],.6),Man('m03','br',YE,[(0,17.2,3.6),(1.8,18.0,3.0),(9,18.2,2.9)],.5)]
    def cam(s,t):x=15.6+2.6*sg(.8,1.9,t);return np.array([x-1.0,-9.4,3.1]),np.array([x+.2,.45,.72]),24.5
    def fpre(s,t):return 'call' if t<s.TA1 else 'focus'
    def act(s,c,t):
        if t<s.TA0:q=C['dribble'].at(t)
        else:
            q=C['shoot'].at(min(t-s.TA0,1.35))
            if t<s.TA0+.1:q=mix(C['dribble'].at(t),q,(t-s.TA0)/.1)
        b=s.Bpos(9);ta=s.TG+1.7;k=sg(s.TG+.1,ta,t);w=sg(s.TG+.05,s.TG+.25,t)*(1-sg(ta-.3,ta,t));e=sg(ta-.3,ta,t)
        q=mix(mix(q,C['run'].at(t),w),C['celebrate'].at(t+.21),e);a=s.Apos(t)*(1-k)+np.array([b[0]-.92,b[1]+.18,0])*k
        c.char(q,a,s.ya-(s.ya-16)*e,fc='focus' if t<s.TA1-.1 else 'shout' if t<s.TH1 else 'surprise' if t<s.TG else 'sparkle' if t<s.CUT else 'smile',**H1)
        p,y,f=s.shooter(t,C['run'].at(t+.13));y0=yawto(s.Bpos(s.TS)-s.Bpos(0));y=y if t>=s.TS else y0+(s.yb-y0)*sg(s.TS-.25,s.TS,t);c.char(p,s.Bpos(t),y,fc=f,**H2)
        tg=s.TH1-.42;c.char(kd(t,tg,1),KP,-90,hs='w01',hcol=HC['gd'],kitc=vid.GK,fc='focus' if t<tg else 'dive' if t<s.TH1+.3 else 'surprise' if t<s.TG+.4 else 'tear')
GO={'goal_solo':(Solo(),'ドリブルで抜いてゴール'),'goal_long':(Long(),'ミドルシュート'),'goal_loop':(Loop(),'ループシュート'),'goal_reb':(Reb(),'こぼれ球を押し込む')}
for g,_ in GO.values():g.ready()
JOBS=[(k,i/30) for k,(g,_) in GO.items() for i in range(int(g.T*30))]
def render(j):k,t=JOBS[j];return np.asarray(label(GO[k][0].draw(t),GO[k][1]))
if __name__=='__main__':
    o=0
    for k,(g,_) in GO.items():print(k,'start',o,'TC %.3f TG %.3f T %.2f'%(g.TC,g.TG,g.T),'ball',g.P0.round(2),'shooter',g.Bpos(g.TC).round(2));o+=int(g.T*30)
    if sys.argv[1]=='still':
        n=[]
        for a in sys.argv[2:]:
            k,u=a.split(':');b=0
            for q,(g,_) in GO.items():
                if q=='goal_'+k:n.append(b+int((g.TC+float(u))*30));break
                b+=int(g.T*30)
        W_=Image.new('RGB',(640*3,360*((len(n)+2)//3)))
        for i,j in enumerate(n):W_.paste(Image.fromarray(render(j)).resize((640,360)),(i%3*640,i//3*360))
        W_.save('g.png')
    else:
        from multiprocessing import Pool
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','%dx%d'%(OW,OH),'-r','30','-i','-','-c:v','libx264','-crf','23','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
        with Pool(3) as P:
            for a in P.imap(render,range(len(JOBS)),chunksize=4):p.stdin.write(a.tobytes())
        p.stdin.close();p.wait()
