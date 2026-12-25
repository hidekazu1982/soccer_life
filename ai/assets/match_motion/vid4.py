import vid,vid2;from vid import *
# シュートの結果ちがい3つ（セーブ・ポスト・枠外）と、守備の短い版2つ。シュートを打つまでは「パスからゴール」と同じ
TFS=.50;TH=TCS+TFS                       # ボールが手・バー・ゴールの上に届く時刻
GKP=np.array([20.35,.12,0]);GD=mirror(C['gk_dive_l'].at(.42))
def hands():
    G,A,_=fk(GD);h=(pt(G,A,13,HD[13])+pt(G,A,14,HD[14]))/2;return R(Z,-90)@h+GKP+np.array([-.16,0,.02])
HP=hands();BAR=np.array([20.93,1.25,1.80]);OVER=np.array([21.0,1.75,2.55])
END={'save':HP,'post':BAR,'miss':OVER}
VEL={'save':np.array([-1.7,2.5,1.7]),'post':np.array([-3.3,.9,2.1]),'miss':None}
def fall(p,v,e,g=7.):
    """落ちて2回はずみ、転がって止まる"""
    z,vz,rem=p[2],v[2],e
    for _ in range(3):
        td=(vz+math.sqrt(max(0,vz*vz+2*g*(z-.11))))/g
        if rem<=td:z=z+vz*rem-.5*g*rem*rem;break
        vz=(g*td-vz)*.45;z=.11;rem-=td
    else:z=.11
    k=(1-math.exp(-e*1.1))/1.1;return np.array([p[0]+v[0]*k,p[1]+v[1]*k,max(.11,z)])
def ballr(m,t):
    if t<TCS:return ballpos(t)
    if m=='miss':
        k=(t-TCS)/TFS
        if k<=1.62:p=PSH+(OVER-PSH)*k;p[2]=PSH[2]+(OVER[2]-PSH[2])*k-.5*1.0*(k*k-k)*.6;return p
        p=ballr(m,TCS+TFS*1.62);return fall(p,np.array([1.0,.3,-.5]),t-TCS-TFS*1.62)
    if t<TH:
        k=(t-TCS)/TFS;p=PSH*(1-k)+END[m]*k;p[2]+=.22*math.sin(math.pi*k);return p
    return fall(END[m],VEL[m],t-TH)
RT_=5.6
def exr(m):
    e=[list(x) for x in EX];o=[]
    q=fall(END[m],VEL[m],9) if m!='miss' else None
    for n,h,hc,k,w in e:
        w=[x for x in w if x[0]<=3.35]
        if n=='C':w=[(0,12.6,4.9),(2.7,16.6,4.5),(3.6,17.0,4.4),(RT_+1,17.0,4.4)]
        elif n=='D':w=w+[(RT_+1,16.3,-2.3)]
        elif n=='E':w=w+[(RT_+1,11.6,.9)]
        elif n=='d' and m!='miss':w=[(0,15.6,4.2),(2.6,18.0,3.5 if m=='post' else 3.7),(TH+.25,18.2,3.4),(TH+1.7,q[0]+.35,q[1]+.12),(RT_+1,q[0]+.35,q[1]+.12)]
        else:w=w+[(RT_+1,w[-1][1]+.1,w[-1][2])]
        o.append((n,h,hc,k,w))
    return o
_bp=vid.ballpos;TR={}
for m in END:
    vid.ballpos=lambda t,m=m:ballr(m,t);TR[m]=(exr(m),{x[0]:track(x[4]) for x in exr(m)})
vid.ballpos=_bp
def trr(m,n,t):o=TR[m][1][n][1];return o[min(len(o)-1,int(round((t+.2)*30)))]
TCUT={'save':TH+.62,'miss':TH+.75}
def scene(m,t):
    cx=11.6+6.4*sg(1.2,2.75,t);k=sg(1.0,2.5,t);z=sg(TH+.15,TH+1.0,t);sh=0
    eye=np.array([cx+3.7-4.9*k,-9.3-.9*k,2.9+.6*k]);at=np.array([cx+.1-.5*(1-k),.55-.7*(1-k),.8])
    fov=24;b_=Bpos(t);u=t-TCUT.get(m,99)
    if u>=0:
        if m=='save':eye=np.array([17.55+.12*u,.35,.62]);at=np.array([20.2,1.55,.42]);fov=30
        else:eye=b_+np.array([1.15,-3.15+.10*u,1.0]);at=b_+np.array([.05,0,.62]);fov=27
    elif m=='post':at=at+np.array([.4,.5,.10])*z;eye=eye+np.array([.2,1.2,-.4])*z;e=t-TH;sh=.05*math.exp(-e*9)*math.sin(e*70) if e>0 else 0
    elif m=='miss':at=at+np.array([.3,0,.35])*sg(TCS+.1,TH+.1,t)
    at=at+np.array([0,0,sh]);s=Scene(SW,SH,tuple(eye),tuple(at),fov);s.begin();bg(s,None,t,99)
    # A：パスを出した人
    p=C['dribble'].at(t) if t<TA else C['pass'].at(min(t-TA,.9))
    if TA<=t<TA+.1:p=mix(C['dribble'].at(t),p,(t-TA)/.1)
    if t<TA+.3:p=dict(p);p['hy']-=24*(1-sg(TA-.15,TA+.25,t))
    bad=sg(TH+.35,TH+.75,t);p=mix(p,C['slump'].at(t),bad)
    s.char(p,Apos(t),90+(YP-90)*sg(TA-.05,TA+.22,t),fc='normal' if t<1.35 else 'focus' if t<TCP+.1 else 'call' if t<TH else 'surprise' if t<TH+.6 else 'closed',**H1)
    # B：打った人
    if t<TS:p=C['run'].at(t+.13)
    else:
        p=C['shoot'].at(min(t-TS,1.35))
        if t<TS+.1:p=mix(C['run'].at(t+.13),p,(t-TS)/.1)
    yb=90;j=sg(TS+1.25,TS+1.65,t);sl=C['slump'].at(t+.4);sl['hp']-=(16 if m=='miss' else 0);p=mix(p,sl,j)
    if m=='miss' and t>=TCUT[m]:yb=30
    s.char(p,Bpos(t),yb,fc='call' if t<1.7 else 'focus' if t<TCS-.12 else 'shout' if t<TH else 'surprise' if t<TH+.65 else 'closed',**H2)
    # キーパー
    tg=TH-.42 if m=='save' else TCS+.16;p=C['gk_ready'].at(t);yk=-90
    if m=='miss':p=mix(p,C['idle'].at(t),sg(TH+.3,TH+.7,t));p['hp']-=22*sg(TCS+.15,TH,t)*(1-sg(TH+.25,TH+.6,t))
    elif t>tg:p=mix(p,mirror(C['gk_dive_l'].at(min(1.7,t-tg))),min(1,(t-tg)/.08))
    fk_='focus' if t<tg else 'dive' if t<TH+(.45 if m=='save' else .2) else 'surprise' if m=='post' and t<TH+.7 else 'relief'
    if m=='miss':fk_='focus' if t<TCS+.1 else 'surprise' if t<TH+.35 else 'relief'
    s.char(p,tuple(GKP),yk,hs='w01',hcol=HC['gd'],kitc=GK,fc=fk_)
    for i,(n,h,hc,k_,w_) in enumerate(TR[m][0]):
        q,sp,yw,ph=trr(m,n,t);w=min(1,sp/1.3);bl=k_ is BL;p=mix(C['idle'].at(t+i*.37),C['run'].at(ph*.44+i*.11),w);d=.08+.05*(i%4)
        if t<TCS:f='call' if bl else 'focus'
        elif t<TH+d:f='normal' if bl else 'surprise'
        elif bl:f='surprise' if t<TH+.7 else 'closed';p=mix(p,C['slump'].at(t+i*.3),sg(TH+.5+d,TH+.9+d,t)*(1-w))
        else:f='surprise' if t<TH+.4 and m!='save' else ('focus' if n=='d' and m!='miss' else 'relief' if i%2 else 'call')
        s.char(p,q,yw,hs=h,hcol=HC[hc],kitc=k_,fc=f)
    s.flush();b=ballr(m,t);s.ball(b,rot=R((0,1,0),b[0]/.11*34));netdraw(s);return s.img(OW,OH)
TSV=TH+1.6
save=lambda t:scene('save',t)
post=lambda t:scene('post',t)
miss=lambda t:scene('miss',t)
# 短い版：奪う・切るの前後だけ（約2秒）
S1,L1=.75,2.2;S2,L2=.45,2.1
tackle_s=lambda t:vid2.scene1(t+S1)
cut_s=lambda t:vid2.scene2(t+S2)
JOBS=[(f,i/30,n) for f,T,n in((save,TSV,'セーブ'),(post,TSV,'ポスト（バー）'),(miss,TSV,'枠外'),(tackle_s,L1,'短い版：ドリブルを奪う'),(cut_s,L2,'短い版：パスを切る')) for i in range(int(T*30))]
def render(j):f,t,n=JOBS[j];return np.asarray(label(f(t),n))
if __name__=='__main__':
    print('TCS',TCS,'TH',TH,'HP',HP,'len',TSV,len(JOBS))
    if sys.argv[1]=='still':
        n=[int(x) for x in sys.argv[2:]];W_=Image.new('RGB',(640*3,360*((len(n)+2)//3)))
        for i,j in enumerate(n):W_.paste(Image.fromarray(render(j)).resize((640,360)),(i%3*640,i//3*360))
        W_.save('s.png')
    else:
        from multiprocessing import Pool
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','%dx%d'%(OW,OH),'-r','30','-i','-','-c:v','libx264','-crf','21','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
        with Pool(2) as P:
            for a in P.imap(render,range(len(JOBS)),chunksize=4):p.stdin.write(a.tobytes())
        p.stdin.close();p.wait()
