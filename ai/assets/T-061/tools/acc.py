# キャラの装飾（頭の骨に付ける）。座標は体の基準の形（x＝キャラの左、-y＝前、z＝上、1＝背の高さ）
import sys;sys.path.insert(0,'/home/claude/motion')
import view2;from view2 import *
import eng
norm=lambda v:np.asarray(v,float)/np.linalg.norm(v)
PAL=dict(hair=None,pink='#F7A9B8',white='#FAF7F2',black='#2B2D3A',red='#E0444F',redd='#B92F3C',yellow='#FFD23F',petal='#FF9EC0',navy='#2F4B8A',gold='#E8B93A',lens='#CFE8FF')
class Mesh_:
    def __init__(s):s.parts={}
    def add(s,key,P,N):
        a=s.parts.setdefault(key,([],[]));a[0].append(np.asarray(P,float));a[1].append(np.asarray(N,float))
    def grid(s,key,G,close=True):
        """G[j][i]：なめらかな面。外向きは中心から見て決める"""
        G=np.asarray(G,float);J,I=G.shape[:2]
        if close:G=np.concatenate([G,G[:,:1]],1);I+=1
        du=np.gradient(G,axis=1)
        if close:du[:,0]=du[:,-1]=(G[:,1]-G[:,-2])/2
        dv=np.gradient(G,axis=0);N=np.cross(du,dv);c=G.reshape(-1,3).mean(0)
        l=np.linalg.norm(N,axis=2,keepdims=True)
        for j in range(J):
            bad=l[j,:,0]<1e-9
            if bad.any():N[j,bad]=(G[j,bad]-c)
        N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-12
        sg=np.sign((N*(G-c)).sum()) or 1;N*=sg
        for j in range(J-1):
            for i in range(I-1):
                q=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
                for t in((0,1,2),(0,2,3)):
                    z=[q[k] for k in t];p=np.array([G[k] for k in z]);n=np.array([N[k] for k in z])
                    if np.linalg.norm(np.cross(p[1]-p[0],p[2]-p[0]))<1e-10:continue
                    if np.cross(p[1]-p[0],p[2]-p[0])@n.sum(0)<0:p,n=p[::-1],n[::-1]
                    s.add(key,p,n)
    def tube(s,key,path,r,n=6,close=False,flat=1.):
        P=np.asarray(path,float);m=len(P);G=[]
        for j in range(m):
            t=P[(j+1)%m]-P[j-1] if close else P[min(m-1,j+1)]-P[max(0,j-1)];t=norm(t);a=norm(np.cross(t,(0,1,0)) if abs(t[1])<.9 else np.cross(t,(0,0,1)));b=np.cross(t,a)
            G.append([P[j]+r*(math.cos(2*math.pi*i/n)*a+flat*math.sin(2*math.pi*i/n)*b) for i in range(n)])
        if close:G.append(G[0])
        G=np.array(G);N=G-np.concatenate([P,P[:1]] if close else [P])[:,None];N/=np.linalg.norm(N,axis=2,keepdims=True)
        for j in range(len(G)-1):
            for i in range(n):
                q=[(j,i),(j,(i+1)%n),(j+1,(i+1)%n),(j+1,i)]
                for t in((0,1,2),(0,2,3)):
                    z=[q[k] for k in t];p=np.array([G[k] for k in z]);nn=np.array([N[k] for k in z])
                    if np.cross(p[1]-p[0],p[2]-p[0])@nn.sum(0)<0:p,nn=p[::-1],nn[::-1]
                    s.add(key,p,nn)
        if not close:
            for e in(0,-1):s.ball(key,P[e],(r,r,r),6,4)
    def ball(s,key,c,d,nu=16,nv=10,F=None):
        """だ円の玉。F＝(右,前,上) の向き"""
        F=np.eye(3) if F is None else np.array(F,float);d=np.array(d,float);G=[]
        for j in range(nv+1):
            f=-math.pi/2+math.pi*j/nv;G.append([np.array(c)+(np.array([math.cos(f)*math.cos(2*math.pi*i/nu),math.cos(f)*math.sin(2*math.pi*i/nu),math.sin(f)])*d)@F for i in range(nu)])
        s.grid(key,G)
    def ear(s,key,c,F,h,w,d,prof,bend=0,nv=12,nu=18,front=0,sc=1.):
        """耳：prof(v)→幅の割合、bend＝先を外へ曲げる"""
        r,f,u=map(np.asarray,F);G=[]
        for j in range(nv+1):
            v=j/nv;k=max(1e-3,prof(v));o=np.asarray(c)+u*h*v*sc+r*bend*v*v+f*front
            G.append([o+r*w*sc*k*math.cos(2*math.pi*i/nu)+f*d*sc*k**.6*math.sin(2*math.pi*i/nu) for i in range(nu)])
        s.grid(key,G)
HC0=np.array([0,-.01,.70])
def surf(hs,d,ang=9,q=80):
    """頭の中心から向き d に見た、髪の表面の点"""
    v=hair[hs]['V']-HC0;l=np.linalg.norm(v,axis=1);d=norm(d);m=(v@d)/l>math.cos(math.radians(ang));
    while m.sum()<6:ang+=4;m=(v@d)/l>math.cos(math.radians(ang))
    return HC0+d*np.percentile(l[m],q)
def frame3(up,fwd=(0,-1,0)):
    u=norm(up);f=np.asarray(fwd,float);f=norm(f-u*(f@u));r=np.cross(f,u);return r,f,u
EARUP={('cat','m04'):.02,('bear','m04'):.04,('bunny','m04'):-.03}
def ears(kind,hs):
    m=Mesh_()
    for sx in(1,-1):
        a={'cat':36,'bear':42,'bunny':17}[kind];dr=lambda q:np.array((q*math.sin(math.radians(a)),0,math.cos(math.radians(a))));up=dr(sx)
        # 左右の高さをそろえる（とがった髪だと、髪の表面の高さが左右で違うため）
        L=[np.linalg.norm(surf(hs,dr(q))-HC0) for q in(1,-1)];b=HC0+up*(min(L)+EARUP.get((kind,hs),0))
        t={'cat':20,'bear':42,'bunny':7}[kind];F=frame3((sx*math.sin(math.radians(t)),.04,math.cos(math.radians(t))));c=b-np.array(up)*.045
        if kind=='cat':
            pf=lambda v:(1-v)**.72*(1-.10*math.sin(math.pi*v));m.ear('hair',c,F,.215,.098,.045,pf);m.ear('pink',c+F[2]*.045,F,.140,.060,.012,pf,front=.036)
        elif kind=='bear':
            m.ball('hair',c+F[2]*.050,(.088,.045,.088),18,12,F);m.ball('pink',c+F[2]*.056+F[1]*.030,(.054,.024,.054),16,10,F)
        else:
            pf=lambda v:(math.sin(math.pi*min(1,(.20+.80*v))))**.55*(.78+.30*math.sin(math.pi*min(1,v*1.05))) if v<1 else 0
            m.ear('white',c,F,.37,.062,.036,pf,bend=sx*.045 if sx>0 else sx*.045*-1*-1);m.ear('pink',c+F[2]*.055,F,.265,.036,.012,pf,front=.029,bend=sx*.034)
    return m
def glasses(kind,hs=None):
    long=hs and hs[0]=='w'  # 横の髪が長いときは、つるを髪の手前で切る
    m=Mesh_();key='black' if kind=='round' else 'navy';X,Z0=.112,.606;n=24
    Yf=lambda x:-.300+1.05*x*x
    for sx in(1,-1):
        P=[]
        for i in range(n):
            t=2*math.pi*i/n
            if kind=='round':dx,dz=.079*math.cos(t),.079*math.sin(t)
            else:
                e=.45;q=lambda z:math.copysign(abs(z)**e,z);dx,dz=.086*q(math.cos(t)),.060*q(math.sin(t))
            x=sx*X+dx;P.append((x,Yf(x),Z0+dz))
        m.tube(key,P,.0058,close=True)
        o=sx*(X+(.079 if kind=='round' else .086));m.tube(key,[(o,Yf(o),Z0+.012),(o+sx*.012,Yf(o)+.020,Z0+.013),(o+sx*.016,Yf(o)+.050,Z0+.013)] if long else [(o,Yf(o),Z0+.012),(o+sx*.030,Yf(o)+.035,Z0+.014),(sx*.255,-.13,Z0+.012),(sx*.262,-.04,Z0+.005)],.0054)
    a=X-(.079 if kind=='round' else .086);m.tube(key,[(-a,Yf(a),Z0+.014),(0,Yf(0)-.004,Z0+.026),(a,Yf(a),Z0+.014)],.0056);return m
def face_on(d,hs,lift=0,q=80,roll=0):
    """髪の表面に貼る飾りの置き場所：(位置, 右, 外, 上)"""
    p=surf(hs,d,7,q);f=norm(d);r,_,u=(lambda f:(norm(np.cross(f,(0,0,1))),0,0))(f)[0],0,0;u=norm(np.cross(r,f));c,s_=math.cos(roll),math.sin(roll)
    return p+f*lift,r*c+u*s_,f,u*c-r*s_
def ribbon(hs):
    m=Mesh_();p,r,f,u=face_on((.40,-.60,.66),hs,.022,q=95,roll=-.32)
    for sx in(1,-1):
        G=[]
        for j in range(13):
            v=j/12;w=.018+.066*math.sin(math.pi*.60*v)**1.2;x=.012+.125*v;k=1 if v<.93 else (1-(v-.93)/.07)**.5*1+.0
            G.append([p+r*sx*x+u*w*max(k,.02)*math.cos(2*math.pi*i/16)+f*(.030*(.45+.75*math.sin(math.pi*v))*max(k,.02)*math.sin(2*math.pi*i/16)+.012) for i in range(16)])
        m.grid('red',G)
        T=[]
        for j in range(9):
            v=j/8;x=.008+.050*v;w=.016+.018*v
            T.append([p+r*sx*(x+w*math.cos(2*math.pi*i/10))-u*(.015+.105*v)+f*(.010*math.sin(2*math.pi*i/10)-.004-.020*v) for i in range(10)])
        m.grid('redd',T)
    m.ball('redd',p+f*.020,(.026,.024,.032),14,9,(r,f,u));return m
def flower(hs):
    m=Mesh_()
    for d,k,key in(((.58,-.66,.40),1.35,'petal'),((.80,-.52,.17),.85,'white')):
        p,r,f,u=face_on(d,hs,.018,q=95)
        for i in range(5):
            a=2*math.pi*i/5+.3;o=r*math.cos(a)+u*math.sin(a);t=-r*math.sin(a)+u*math.cos(a);m.ball(key,p+o*.040*k+f*.004,(.034*k,.012*k,.030*k),12,8,(o,f,t))
        m.ball('yellow',p+f*.012*k,(.021*k,.014*k,.021*k),12,8,(r,f,u))
    return m
def star(hs):
    m=Mesh_();p,r,f,u=face_on((-.50,-.76,.38),hs,.020,q=95,roll=.25);n=10
    ring=[(r*math.cos(math.pi/2+math.pi*i/5)+u*math.sin(math.pi/2+math.pi*i/5))*(.074 if i%2==0 else .036) for i in range(n)]
    for sg in(1,-1):
        c=p+f*(.018*sg+.004)
        for i in range(n):
            a,b=p+ring[i]+f*.004,p+ring[(i+1)%n]+f*.004;t=np.array([c,a,b]);nn=np.cross(a-c,b-c)
            if nn@f*sg<0:t=t[::-1];nn=-nn
            m.add('yellow',t,np.tile(norm(norm(nn)+f*sg*.4),(3,1)))
    q=[p-r*.105-f*.004+u*.0,p-r*.02-f*.002,p+r*.095-f*.004];m.tube('gold',q,.0085);return m
ACC={'メガネ（丸）':lambda h:glasses('round',h),'メガネ（四角）':lambda h:glasses('square',h),'猫耳':lambda h:ears('cat',h),'熊耳':lambda h:ears('bear',h),'ウサ耳':lambda h:ears('bunny',h),'リボン':ribbon,'花':flower,'星のヘアピン':star}
_c={}
def put(s,p,pos,yaw,kw,name):
    s.char(p,pos,yaw,**kw)
    if not name:return
    k=(name,kw['hs'])
    if k not in _c:_c[k]={a:(np.concatenate(b[0]),np.concatenate(b[1])) for a,b in ACC[name](kw['hs']).parts.items()}
    G,A,_=eng.fk(p);Q=R(Z,yaw);H=Q@G[2];o=Q@A[2]+np.array(pos,float);s.ac=getattr(s,'ac',[]);s.ac.append((_c[k],H,o,np.array(kw.get('hcol'))))
def flush(s):
    s.flush()
    for parts,H,o,hc in getattr(s,'ac',[]):
        for key,(V_,N_) in parts.items():
            c=np.minimum(1,hc*1.12) if key=='hair' else np.array(rgbh(PAL[key]));v=V_@H.T+o;n=N_@H.T
            s.tri(v,c,None,n,None,c*0+np.array((.66,.62,.76)));s.tri(v+n*.0055,c*.42,mode=1,cull=2)
rgbh=lambda h:tuple(int(h[i:i+2],16)/255 for i in(1,3,5))
if __name__=='__main__':
    from PIL import ImageDraw,ImageFont
    import vid;F=ImageFont.truetype(vid.FN,30)
    J=[('メガネ（丸）','m03',BR,'smile',8),('メガネ（四角）','m05',BK,'normal',-14),('猫耳','w01',BK,'call',12),('熊耳','m03',(.72,.32,.27),'smile',-12),('ウサ耳','w05',(.88,.72,.40),'sparkle',10),('リボン','w05',(.72,.32,.27),'smile',-10),('花','w08',BR,'smile',-10),('星のヘアピン','w01',(.60,.62,.68),'normal',14)]
    w,h=480,600;W_=Image.new('RGB',(w*4,h*2))
    for i,(n,hs,hc,fc,yaw) in enumerate(J):
        s=Scene(w*2,h*2,(0,-5.0,.86),(0,0,.70),17,sky=(.93,.95,.98));s.begin();put(s,dict(NEU),(0,0,0),yaw,dict(hs=hs,hcol=hc,fc=fc,kitc=((40,95,205),(245,245,250),(40,95,205))),n);flush(s)
        im=s.img(w,h);d=ImageDraw.Draw(im);d.rounded_rectangle((w/2-d.textlength(n,font=F)/2-18,h-58,w/2+d.textlength(n,font=F)/2+18,h-12),12,fill=(20,30,60));d.text((w/2-d.textlength(n,font=F)/2,h-54),n,font=F,fill=(255,255,255));W_.paste(im,(i%4*w,i//4*h))
    W_.save('acc.png')
