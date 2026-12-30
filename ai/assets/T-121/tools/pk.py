import vid
from vid import *
# PK 戦：蹴る人・キーパー・見守る 8 人。1 本 4.5 秒。どちらのクラブも同じ（右の）ゴールへ蹴る
SPOT=np.array([16.6,0.,.11]);L=4.5;TS=1.62;TC=TS+.46     # TC＝ボールに当たる
CUT1=1.0;PV=1.9
def foot():
    G,A,_=fk(C['shoot'].at(.46));return R(Z,90)@pt(G,A,12,(-.062,-.075,.045))
BASE=SPOT-foot()-np.array([.10,0,0]);BASE[2]=0           # 当たる瞬間の立ち位置
T0=1.12                                                 # 走り出し
def kpos(t):
    a=BASE+np.array([-.50*(1-math.exp(-.46*3.6)),0,0])   # 蹴る動きに入る位置
    if t>=TS:s=t-TS;return a+np.array([.50*(1-math.exp(-s*3.6)),0,0])
    run=PV*(TS-T0);k=max(0,t-T0)/(TS-T0)
    s0=np.array([-run*.80,-.30,0]);e=k*k*(1.25-.25*k)
    return a+s0*(1-e)
KP=np.array([20.55,0,0])
def hands(d,tt=.42):
    p=C['gk_dive_l'].at(tt)
    if d<0:p=mirror(p)
    G,A,_=fk(p);h=(pt(G,A,13,HD[13])+pt(G,A,14,HD[14]))/2;return R(Z,-90)@h+KP+np.array([-.15,0,.02])
# d＝キーパーの飛ぶ側（動きの左＝+1）。YS＝+1 で飛んだときの y の側
YS=np.sign(hands(1)[1])
FL=.42
K={ # 名前:(行き先, 結果, キーパーの飛ぶ y の側, 飛び始めの早さ)
 'pk_goal_l':(np.array([21.0,1.78,.62]),'goal',-1,.10),
 'pk_goal_r':(np.array([21.0,-1.70,1.20]),'goal',1,.10),
 'pk_goal_top':(np.array([21.0,1.62,1.52]),'goal',1,.02),
 'pk_save_l':(None,'save',1,0),
 'pk_save_r':(None,'save',-1,0),
 'pk_over':(np.array([21.0,.95,2.35]),'over',-1,.06)}
NAME={'pk_goal_l':'成功（奥のすみ・逆を突く）','pk_goal_r':'成功（手前のすみ・逆を突く）','pk_goal_top':'成功（上のすみ）','pk_save_l':'失敗（奥へのセーブ）','pk_save_r':'失敗（手前へのセーブ）','pk_over':'失敗（バーの上）'}
def end(m):
    e,r,d,_=K[m];return hands(d*YS) if r=='save' else e
def fall(p,v,e,g=7.):
    z,vz,rem=p[2],v[2],e
    for _ in range(3):
        td=(vz+math.sqrt(max(0,vz*vz+2*g*(z-.11))))/g
        if rem<=td:z=z+vz*rem-.5*g*rem*rem;break
        vz=(g*td-vz)*.45;z=.11;rem-=td
    else:z=.11
    k=(1-math.exp(-e*1.1))/1.1;return np.array([p[0]+v[0]*k,p[1]+v[1]*k,max(.11,z)])
TH=TC+FL
def ball(m,t):
    e,r,d,_=K[m];E_=end(m)
    if t<TC:return SPOT.copy()
    if r=='over':
        k=(t-TC)/FL
        if k<=1.5:p=SPOT+(E_-SPOT)*k;p[2]=SPOT[2]+(E_[2]-SPOT[2])*k-.3*(k*k-k);return p
        return fall(ball(m,TC+FL*1.5),np.array([1.0,.3,-.5]),t-TC-FL*1.5)
    if t<TH:
        k=(t-TC)/FL;p=SPOT*(1-k)+E_*k;p[2]+=.12*math.sin(math.pi*k);return p
    if r=='save':return fall(E_,np.array([-1.5,2.2*np.sign(E_[1]),1.5]),t-TH)
    s=t-TH;p=E_.copy();p[0]=21+.95*(1-math.exp(-s*14))-.3*sg(.1,.7,s)
    if m=='pk_goal_top':p[0]=min(p[0],21.55)
    z=E_[2]-3.5*s*s
    if z<.11:
        s2=s-math.sqrt((E_[2]-.11)/3.5);z=.11+max(0,.9*s2-3.5*s2*s2) if s2<.257 else .11
    p[2]=z;return p
# 見守る人：センター寄りに横 1 列（青 4・黄 4）
W_=[('m05','bk',BL),('w08','rd',BL),('w05','gy',BL),('m03','gd',BL),('m05','rd',YE),('w01','br',YE),('m03','bk',YE),('w08','gy',YE)]
WY=[.62,1.16,1.70,2.24,-.62,-1.16,-1.70,-2.24]
CUT2=TH+.62
def cam(m,t):
    r=K[m][1]
    if t<CUT1:                                   # 蹴る人の顔。後ろに仲間と相手の列
        k=t/CUT1;p=kpos(0);return p+np.array([2.75-.30*k,-.75,.62]),p+np.array([0,-.10,.62]),34
    if t<CUT2:                                   # 蹴る人のうしろ斜め上から、ゴール全体
        k=sg(CUT1,TH,t);eye=np.array([11.7+.7*k,-2.75+.2*k,2.05]);at=np.array([20.3,.0+.10*k,.72]);sh=0
        if r=='over':at=at+np.array([0,.10,.40])*sg(TC+.05,TH+.05,t)
        return eye,at,29-2.5*k
    u=t-CUT2
    if r=='goal':p=kpos(9);return p+np.array([2.55-.12*u,-.80,.72]),p+np.array([0,0,.80]),39
    if r=='save':
        s=np.sign(end(m)[1]);return np.array([17.75+.12*u,.15*s,.66]),np.array([20.35,1.42*s,.42]),30
    p=kpos(9);return p+np.array([2.6-.10*u,-.80,.50]),p+np.array([.05,0,.62]),34
def scene(m,t):
    e,r,d,lead=K[m];eye,at,fov=cam(m,t);s=Scene(SW,SH,tuple(eye),tuple(at),fov);s.begin()
    if r=='goal':bgn(s,t,e)
    else:stadium(s)
    # 蹴る人
    if t<T0-.02:p=C['idle'].at(t)
    elif t<TS:p=mix(C['idle'].at(t),C['run'].at(t-TS+.44),sg(T0-.02,T0+.12,t))
    else:
        p=C['shoot'].at(min(t-TS,1.35))
        if t<TS+.08:p=mix(C['run'].at(t-TS+.44),p,(t-TS)/.08)
    if r=='goal':
        j=sg(CUT2-.25,CUT2-.02,t);p=mix(p,C['celebrate'].at(t),j)
        f='focus' if t<TC-.12 else 'shout' if t<TH else 'normal' if t<TH+.12 else 'sparkle' if t<CUT2+.9 else 'smile'
    else:
        sl=C['slump'].at(t+.4);sl['hp']-=14;p=mix(p,sl,sg(TH+.42,TH+.62,t))
        f='focus' if t<TC-.12 else 'shout' if t<TH else 'surprise' if t<CUT2+.35 else 'closed'
    s.char(p,kpos(t),90,fc=f,**H2)
    for i,(h,hc,kc) in enumerate(W_):
        bl=kc is BL;q=C['idle'].at(t+i*.31);dl=.08+.05*(i%4);good=bl==(r=='goal')
        if t<TH+dl:fc='focus'
        elif good:fc='sparkle' if i%2 else 'smile';q=mix(q,C['celebrate'].at(t*(.94+.03*i)+i*.17),sg(TH+dl,TH+dl+.2,t))
        else:fc='surprise' if t<TH+.7 else ('tear' if i%2 else 'closed');q=mix(q,C['slump'].at(t+i*.3),sg(TH+.5,TH+.9,t))
        s.char(q,(10.4,WY[i],0),90,hs=h,hcol=HC[hc],kitc=kc,fc=fc)
    # キーパー
    p=C['gk_ready'].at(t);tg=TH-.42-lead
    if t>tg:
        q=C['gk_dive_l'].at(min(1.7,t-tg));q=q if d*YS>0 else mirror(q);p=mix(p,q,min(1,(t-tg)/.08))
    f='focus' if t<tg else 'dive' if t<TH+.45 else 'tear' if r=='goal' else 'relief'
    s.char(p,tuple(KP),-90,hs='w01',hcol=HC['gd'],kitc=GK,fc=f)
    s.flush();b=ball(m,t);s.ball(b,rot=R((0,1,0),(b[0]-SPOT[0])/.11*34));netdraw(s);return s.img(OW,OH)
def bgn(s,t,e):
    n=NET.copy()
    if t>TH:
        q=t-TH;a=.42*math.exp(-q*2.6)*abs(math.cos(q*9)) if q>.03 else 0
        w=np.exp(-((n[:,1]-e[1])**2+(n[:,2]-e[2])**2)/.35)*np.clip((n[:,0]-21.0)/.5,0,1);n[:,0]+=a*w
    stadium(s,nets=n)
# 勝ったクラブの喜び（最後に 1 回）。並び：青 7・キーパー
WN=[('m03','br',17.75,-.42),('w08','rd',17.75,.42),('m05','bk',17.25,-1.05),('w05','gy',17.25,1.05),('w01','br',16.85,-.36),('m03','gd',16.85,.36),('m05','rd',16.45,-1.35)]
def win(t):
    eye=np.array([21.6-.30*t/L,-.55+.25*t/L,.95]);s=Scene(SW,SH,tuple(eye),(17.3,.02,.66),33);s.begin();stadium(s)
    for i,(h,hc,x,y) in enumerate(WN):
        s.char(C['celebrate'].at(t*(.92+.035*i)+i*.19),(x,y,0),90-(y*14),hs=h,hcol=HC[hc],kitc=BL,fc='sparkle' if (i+int(t/1.5))%2 else 'smile')
    s.char(C['celebrate'].at(t+.4),(16.45,1.35,0),70,hs='w01',hcol=HC['gd'],kitc=GK,fc='smile')
    s.flush();s.ball((18.6,.95,.11));netdraw(s);return s.img(OW,OH)
def any_(m,t):return win(t) if m=='pk_win' else scene(m,t)
NAME['pk_win']='勝ったクラブ'
JOBS=[(m,i/30) for m in list(K)+['pk_win'] for i in range(int(L*30))]
def render(j):m,t=JOBS[j];return np.asarray(label(any_(m,t),NAME[m]))
if __name__=='__main__':
    print('TC',TC,'TH',TH,'BASE',BASE,'YS',YS,'hands',hands(1),hands(-1))
    if sys.argv[1]=='still':
        n=[int(x) for x in sys.argv[2:]];W=Image.new('RGB',(640*3,360*((len(n)+2)//3)))
        for i,j in enumerate(n):W.paste(Image.fromarray(render(j)).resize((640,360)),(i%3*640,i//3*360))
        W.save('s.png')
    else:
        from multiprocessing import Pool
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','%dx%d'%(OW,OH),'-r','30','-i','-','-c:v','libx264','-crf','23','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
        with Pool(4) as P:
            for a in P.imap(render,range(len(JOBS)),chunksize=4):p.stdin.write(a.tobytes())
        p.stdin.close();p.wait()
