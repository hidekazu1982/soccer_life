# 今の soccer_motion.bytes の後ろに PK の 7 場面を足す（前の場面と動きは 1 バイトも変えない）
import re,sys,struct
SRC,DST,MODE=sys.argv[1:4]
src=open('export2.py').read();i=src.index("b=b'SLM1'")
sys.argv=['x','/dev/null'];exec(src[:i])
import pk,goals,misses
for m in(pk,goals,misses,vid4,vid3,vid2):m.Scene=Rec;m.stadium=lambda s,**k:None;m.netdraw=lambda s:None
o=open(SRC,'rb').read();p=5
def txt(p):n=o[p];return o[p+1:p+1+n].decode(),p+1+n
NP=len(PRM)*2
for _ in range(o[4]):
    n,p=txt(p);l,p=txt(p);N=struct.unpack_from('<H',o,p+9)[0];p+=12+N*NP
at=p;cnt=o[p];p+=1
for _ in range(cnt):
    n,p=txt(p);l,p=txt(p);F,tg,sd,na=struct.unpack_from('<HfbB',o,p);p+=8+na*3
    for _ in range(F):
        p+=20;k=o[p];p+=1+k*9+na*(9+NP)
    print(n,F,na)
assert p==len(o),(p,len(o))
def enc(m,label_,draw,T,tg,side):
    F=[]
    for i in range(int(round(T*30))+1):draw(i/30);F.append(Rec.last)
    a=F[0].ch;assert all(len(x.ch)==len(a) and all(u[3:6]==w[3:6] for u,w in zip(x.ch,a)) for x in F)
    b=st(m)+st(label_)+struct.pack('<HfbB',len(F),tg,side,len(a))
    for u in a:b+=struct.pack('<BBB',u[3],u[4],u[5])
    for x in F:
        b+=b''.join(q(v,1000) for v in x.cam[:6])+q(x.cam[6],100)+b''.join(q(v,1000) for v in x.b)
        b+=struct.pack('<B',len(x.pf))+b''.join(b''.join(q(v,1000) for v in z[:3])+q(z[3],10000)+struct.pack('<B',z[4]) for z in x.pf)
        for u in x.ch:b+=b''.join(q(v,1000) for v in u[1])+q((u[2]+180)%360-180,100)+struct.pack('<B',u[6])+pose(u[0])
    print(m,'len %.3f'%((len(F)-1)/30),'goal %.3f'%tg,side,[u[3] for u in a],max(len(x.pf) for x in F));return b
b=b'';N=0
if MODE=='pk':
    for m in list(pk.K)+['pk_win']:
        g=m.startswith('pk_goal');b+=enc(m,'PK：'+pk.NAME[m],lambda t,m=m:pk.any_(m,t),pk.L,pk.TH if g else -1,0 if not g else 1 if pk.K[m][0][1]>0 else -1);N+=1
else:
    for k,(g,l) in goals.GO.items():b+=enc(k,'ゴール：'+l,g.draw,int(g.T*30)/30,g.TG,1 if g.tgt[1]>0 else -1);N+=1;print('  contact %.3f'%g.TC)
    for k,(g,l) in misses.MI.items():b+=enc(k,'外す：'+l,g.draw,int(g.T*30)/30,-1,0);N+=1;print('  contact %.3f event %.3f'%(g.TC,g.TG))
r=o[:at]+bytes([cnt+N])+o[at+1:]+b;open(DST,'wb').write(r);print(len(o),len(r))
