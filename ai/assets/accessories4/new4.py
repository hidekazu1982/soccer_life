# 装飾 4 種の追加：鹿の角・王冠・アヒルのくちばし（形）と、猫の口（顔の絵）
import hats,oni;from hats import *
from PIL import Image,ImageDraw
oni.NEW.update(antler='#9A6B43',antlerd='#6F4A2E',antlert='#E9D3AE',crown='#F2C230',crownd='#C98F1C',ruby='#D8324A',sapph='#3566C9',bill='#F9B02E',billd='#E08A1E',billl='#5A3420')
def taper(m,key,P,R,n=8,tip=None):
    """太さの変わる管。tip があれば先のほうの色を変える"""
    P=np.asarray(P,float);k=len(P);G=[];a=None
    for j in range(k):
        t=norm(P[min(k-1,j+1)]-P[max(0,j-1)])
        a=norm(np.cross(t,(0,1,0))) if a is None else norm(a-t*(a@t));b=np.cross(t,a)
        G.append([P[j]+R[j]*(math.cos(2*math.pi*i/n)*a+math.sin(2*math.pi*i/n)*b) for i in range(n)])
    cut=k if tip is None else tip
    m.grid(key,G[:cut+1] if cut<k else G)
    if cut<k:m.grid('antlert',G[cut:])
    e=P[-1];r=R[-1];m.ball(key if tip is None else 'antlert',e,(r,r,r),7,5)
def bez(p,q=9):
    p=np.asarray(p,float);n=len(p)-1;return np.array([sum(math.comb(n,i)*(1-t)**(n-i)*t**i*p[i] for i in range(n+1)) for t in np.linspace(0,1,q)])
def antlers(hs):
    m=Mesh_();A=25
    dr=lambda q:np.array((q*math.sin(math.radians(A)),0,math.cos(math.radians(A))));L=[np.linalg.norm(surf(hs,dr(q))-HC0) for q in(1,-1)]
    for sx in(1,-1):
        c=HC0+dr(sx)*(min(L)+{'m04':.0}.get(hs,0)-.035);X=lambda x,y,z:c+np.array((sx*x,y,z))
        M=bez([X(0,0,0),X(.05,.01,.09),X(.165,.02,.13),X(.135,.0,.275)],13);taper(m,'antler',M,np.linspace(.0215,.0100,13),9,tip=10)
        b=M[4];taper(m,'antler',bez([b,b+np.array((-sx*.012,-.035,.045)),b+np.array((-sx*.022,-.045,.105))],8),np.linspace(.0150,.0080,8),8,tip=6)
        b=M[8];taper(m,'antler',bez([b,b+np.array((sx*.045,-.004,.020)),b+np.array((sx*.072,-.006,.085))],8),np.linspace(.0135,.0078,8),8,tip=6)
        t=norm(M[1]-M[0]);r=norm(np.cross(t,(0,1,0)));f=np.cross(r,t);m.ball('antlerd',M[0]+t*.036,(.031,.031,.013),12,6,(r,f,t))
    return m
def crown(hs):
    m=Mesh_();S=Seat(hs,(.17,.0,1),.045,-.02,.030);R0,H=.118,.052;K=5;n=60
    pk=lambda i:abs(((i/n*K)%1)-.5)*2          # 1＝とがった先、0＝谷
    top=lambda i:H+.078*pk(i)**1.15
    rad=lambda h:R0+.16*h                       # 上へ少し開く
    P=lambda i,h,d=0:S.p(FR+2*math.pi*i/n,rad(h)+d,h)
    V=(0,.25,.5,.75,1)
    out=[[P(i,top(i)*v) for i in range(n)] for v in V];inn=[[P(i,top(i)*v,-.011) for i in range(n)] for v in V]
    def wall(key,G,s):
        G=np.array(G);G=np.concatenate([G,G[:,:1]],1);N=G-S.c;N=N-(N@S.u)[...,None]*S.u;open_(m,key,G,N*s)
    wall('crown',out,1);wall('crownd',inn,-1)
    E=np.array([out[-1],inn[-1]]);E=np.concatenate([E,E[:,:1]],1);open_(m,'crown',E,S.u)
    m.tube('crownd',[P(i,.002,-.004) for i in range(0,n,2)],.0085,6,close=True);m.tube('crownd',[P(i,.046,.001) for i in range(0,n,2)],.0042,5,close=True)
    for j in range(K):
        i=j*n/K;m.ball('crown',P(i,top(0)+.010,-.005),(.0165,.0165,.0165),12,8)
        for o,key in((0,'ruby'),(n/K/2,'sapph')):
            q=i+o;a=FR+2*math.pi*q/n;d=S.r*math.cos(a)+S.f*math.sin(a);t=-S.r*math.sin(a)+S.f*math.cos(a);z=.0125 if key=='ruby' else .0095;m.ball(key,P(q,.025,.003),(z,.0065,z),10,6,(t,d,S.u))
    return m
BC=np.array([0,-.250,.487])  # 口の絵のまん中より少し上
def bill(hs=None):
    """平たくて先の広いくちばし。上は付け根が高く、先で少し反る。下は小さめ"""
    m=Mesh_();n=26;J=16
    def half(L,W,top,bot,z0,key):
        G=[]
        for j in range(J):
            v=j/(J-1);s=1-(1-v)**1.6;y=.045-(L+.045)*s
            e=(max(0,1-max(0,(s-.62)/.38)**2.2))**.5 if v<1 else 0
            w=W*(.86+.20*math.sin(math.pi*min(1,s)*.80)**2)*e;zc=z0+.012-.050*s+.026*s**3
            t=(top*(1-s)**1.25+.013)*min(1,e*1.3);b=bot*(1-.35*s)*min(1,e*1.3)
            G.append([BC+np.array((w*math.cos(a),y,zc+.016*math.cos(a)**2*(1-.5*s)+(t if math.sin(a)>0 else b)*math.sin(a))) for a in(2*math.pi*i/n for i in range(n))])
        m.grid(key,G)
    half(.150,.100,.072,.008,.010,'bill');half(.112,.074,.004,.024,-.012,'billd')
    for s in(-1,1):m.ball('billl',BC+np.array((s*.026,-.052,.0470)),(.0050,.0085,.0040),8,5)
    return m
def catmouth(step,whisk):
    """猫の口（顔の絵 1024）。step 0＝閉じた ω、1〜3＝開いていく。返り値は (絵, x, y)"""
    K=4;W,H=(420,200) if whisk else (190,190);im=Image.new('RGBA',(W*K,H*K));d=ImageDraw.Draw(im);cx,cy=W/2,(64 if whisk else 50);INK=(48,46,48,255)
    q=lambda P:[(x*K,y*K) for x,y in P]
    def line(P,w):
        d.line(q(P),fill=INK,width=int(w*K),joint='curve')
        for x,y in(P[0],P[-1]):d.ellipse(((x-w/2)*K,(y-w/2)*K,(x+w/2)*K,(y+w/2)*K),fill=INK)
    R=33;arc=lambda s:[(cx+s*R+R*math.cos(t),cy+.80*R*math.sin(t)) for t in np.linspace(math.pi if s>0 else 0,0 if s>0 else math.pi,25)]
    if step:
        h={1:20,2:42,3:66}[step];w=R*1.02
        U=[p for p in arc(-1)[::-1] if p[0]>cx-w] if 0 else [(x,y) for x,y in sorted(arc(-1)+arc(1)) if abs(x-cx)<=w]
        y0=U[0][1];Lw=[(cx+w*math.cos(t),y0+h*math.sin(t)**.85) for t in np.linspace(0,math.pi,30)]
        d.polygon(q(U+Lw),fill=(107,26,32,255));mk=Image.new('L',im.size);ImageDraw.Draw(mk).polygon(q(U+Lw),fill=255)
        tg=Image.new('RGBA',im.size);r=w*.62;ty=y0+h;ImageDraw.Draw(tg).ellipse(((cx-r)*K,(ty-h*.42)*K,(cx+r)*K,(ty+h*.5)*K),fill=(238,120,128,255));im.paste(tg,(0,0),Image.fromarray(np.minimum(np.asarray(mk),np.asarray(tg)[...,3])));d=ImageDraw.Draw(im);line(Lw,5.5)
    line(arc(-1),6.5);line(arc(1),6.5)
    ny=cy-17;d.polygon(q([(cx-14,ny-9),(cx+14,ny-9),(cx+4,ny+7),(cx-4,ny+7)]),fill=(232,118,130,255));d.ellipse(((cx-17)*K,(ny-13)*K,(cx+17)*K,(ny+1)*K),fill=(232,118,130,255));d.line(q([(cx,ny+6),(cx,cy+1)]),fill=INK,width=int(5*K))
    if whisk:
        for s in(-1,1):
            for x0,y0,x1,y1 in((108,-10,186,-26),(112,10,194,8),(108,30,184,44)):line([(cx+s*x0,cy+y0),(cx+s*(x0+x1)/2,cy+(y0+y1)/2-2),(cx+s*x1,cy+y1)],4.2)
    return im.resize((W,H),1),int(512-W/2),int(878-cy)
NEW4={'antlers_deer':antlers,'crown':crown,'bill_duck':bill}
