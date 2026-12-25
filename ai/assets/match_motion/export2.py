import struct,sys,vid,vid2,vid3,vid4
from clips import *
OUT=sys.argv[1]
FACE=['normal','focus','shout','call','smile','sparkle','surprise','dive','tear','closed','relief']
HAIR=['m03','m05','w01','w05','w08'];HCI=[(.75,.50,.36),(.24,.23,.29),(.88,.72,.40),(.72,.32,.27),(.60,.62,.68)]
class Rec:
    def __init__(s,W,H,eye,at,fov,sky=None):s.cam=(*eye,*at,fov);s.ch=[];s.pf=[];s.b=None;Rec.last=s;s.net=(np.zeros((3,3)),None,None)
    def begin(s):pass
    def flush(s):pass
    def tri(s,P3,rgb,UV=None,N=None,tex=None,shade=None,mode=0,cull=1,bias=0.,L=None):
        c=P3.mean(0);r=np.abs(P3-c).max();s.pf.append((*c,r,0 if rgb[0]>.9 else 1))
    def char(s,p,pos=(0,0,0),yaw=0,kitc=None,hs='m03',hcol=(.75,.50,.36),fc='normal'):
        k=0 if kitc in(None,vid.BL) else 1 if kitc==vid.YE else 2
        if kitc is None:k=0
        s.ch.append((p,np.array(pos,float),yaw,k,HAIR.index(hs),min(range(5),key=lambda i:sum((a-b)**2 for a,b in zip(HCI[i],hcol))),FACE.index(fc)))
    def ball(s,c,r=.11,rot=None):s.b=tuple(c)
    def img(s,w,h):return None
for m in(vid,vid2,vid3,vid4):m.Scene=Rec;m.stadium=lambda s,**k:None;m.netdraw=lambda s:None
q=lambda v,k:struct.pack('<h',int(max(-32767,min(32767,round(v*k)))))
def pose(p):
    p=dict(p);G,A,L=fk({**p,'py':0},False);v=skin(V[::2],W[::2],G,A);lift=p['py']-v[:,2].min()
    return b''.join(q(lift if k=='py' else p[k],5000 if k in('px','py','pz') else 100) for k in PRM)
st=lambda s:struct.pack('<B',len(s.encode()))+s.encode()
b=b'SLM1'
CL=[('run','走る'),('dribble','ドリブル'),('pass','パス'),('shoot','シュート'),('header','ヘディング'),('hurdle','かわす'),('slide','スライディング'),('lunge','足を伸ばしてカット'),('stumble','よろける'),('gk_ready','キーパーの構え'),('gk_dive_l','横っ飛び'),('celebrate','喜び'),('idle','立つ'),('slump','肩を落とす')]
CF=dict(run='normal',dribble='focus',header='focus',hurdle='shout',slide='shout',lunge='shout',stumble='surprise',gk_ready='focus',gk_dive_l='dive',celebrate='smile',slump='tear',shoot='shout')
CF['pass']='focus'
b+=struct.pack('<B',len(CL))
for n,l in CL:
    c=C[n];N=max(2,int(round(c.dur*30))+1);b+=st(n)+st(l)+struct.pack('<BffHB',int(c.loop),c.dur,c.meta.get('contact',-1),N,FACE.index(CF.get(n,'normal')))
    for i in range(N):b+=pose(c.at(c.dur*i/(N-1)))
SC=[('goal','パスからゴール',vid.frame_story,vid.ST,vid.TG,1),('tackle','ドリブルを奪う',vid2.scene1,vid2.T1,-1,0),('intercept','パスを切る',vid2.scene2,vid2.T2,-1,0),('dodge','かわして抜く',vid3.sceneA,vid3.T1,-1,0),('header','ヘディング',vid3.sceneH,vid3.T2,vid3.TG,-1),('save','セーブ',vid4.save,vid4.TSV,-1,0),('post','ポスト',vid4.post,vid4.TSV,-1,0),('miss','枠外',vid4.miss,vid4.TSV,-1,0),('tackle_s','ドリブルを奪う（短い）',vid4.tackle_s,vid4.L1,-1,0),('cut_s','パスを切る（短い）',vid4.cut_s,vid4.L2,-1,0)]
b+=struct.pack('<B',len(SC))
for n,l,f,T,tg,side in SC:
    F=[]
    for i in range(int(T*30)):f(i/30);F.append(Rec.last)
    a=F[0].ch;assert all(len(x.ch)==len(a) and all(u[3:6]==w[3:6] for u,w in zip(x.ch,a)) for x in F),n
    b+=st(n)+st(l)+struct.pack('<HfbB',len(F),tg,side,len(a))
    for u in a:b+=struct.pack('<BBB',u[3],u[4],u[5])
    for x in F:
        b+=b''.join(q(v,1000) for v in x.cam[:6])+q(x.cam[6],100)+b''.join(q(v,1000) for v in x.b)
        b+=struct.pack('<B',len(x.pf))+b''.join(b''.join(q(v,1000) for v in z[:3])+q(z[3],10000)+struct.pack('<B',z[4]) for z in x.pf)
        for u in x.ch:b+=b''.join(q(v,1000) for v in u[1])+q((u[2]+180)%360-180,100)+struct.pack('<B',u[6])+pose(u[0])
    print(n,len(F),len(a),max(len(x.pf) for x in F))
open(OUT,'wb').write(b);print(len(b))
