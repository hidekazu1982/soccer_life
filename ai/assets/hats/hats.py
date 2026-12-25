# 帽子 4 種（キャップ・ニット帽・ベレー帽・麦わら帽子）。小さめの帽子を、頭の上に少しかたむけてちょこんと乗せる（ユーザー決定 2026-12-25 16:41）
import sys;sys.path.insert(0,'/home/claude/oni')
import hat,oni;from oni import *
oni.NEW.update(cap='#2F5FA8',capd='#234A86',capw='#F4F1EA',knit='#C8504A',knitd='#A83E3A',pom='#F7F2E8',beret='#8A4A5C',beretd='#6B3646',straw='#EBCB86',strawd='#D3AC62',sband='#3F6FB0')
UPZ=dict(m03=.030,u04=.035,m04=.015)
class Seat:
    """頭のてっぺん（少し横）に置いた座標。a＝向き（90°が前）、q＝半径、h＝高さ"""
    def __init__(s,hs,tilt=(.20,.02,1),x=.055,y=-.02,sink=.040):
        top=surf(hs,(0,.02,1),14,60)[2];s.u=norm(tilt);r=norm(np.cross((0,-1,0),s.u));s.r=r if r[0]>0 else -r;f=np.cross(s.r,s.u);s.f=norm(f if f[1]<0 else -f);s.c=np.array([x,y,top-sink+UPZ.get(hs,0)])
    def p(s,a,q,h):return s.c+(s.r*math.cos(a)+s.f*math.sin(a))*q+s.u*h
    def ring(s,q,h,n=28,fn=None):return [s.p(2*math.pi*i/n,q*(1 if fn is None else fn(i)),h) for i in range(n)]
def dome(R,H,k=9,e=2.3):
    """(半径,高さ)。下から上へ"""
    return [(R*max(0,1-(j/k)**e)**(1/e),H*j/k) for j in range(k)]+[(R*.12,H*.997),(.0005,H)]
FR=math.pi/2
def open_(m,key,G,out):
    G=np.asarray(G,float);du,dv=np.gradient(G,axis=1),np.gradient(G,axis=0);N=np.cross(du,dv);N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-12
    if (N*np.asarray(out)).sum()<0:N=-N
    J,I=G.shape[:2]
    for j in range(J-1):
        for i in range(I-1):
            q=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
            for t in((0,1,2),(0,2,3)):
                p=np.array([G[q[k]] for k in t]);n=np.array([N[q[k]] for k in t])
                if np.linalg.norm(np.cross(p[1]-p[0],p[2]-p[0]))<1e-10:continue
                if np.cross(p[1]-p[0],p[2]-p[0])@n.sum(0)<0:p,n=p[::-1],n[::-1]
                m.add(key,p,n)
def cap_(hs):
    m=Mesh_();S=Seat(hs);R,H=.150,.135;P=dome(R,H);m.grid('cap',[S.ring(R*.94,-.012)]+[S.ring(q,h) for q,h in P]);m.grid('capd',[S.ring(.001,-.010),S.ring(R*.8,-.012),S.ring(R*.95,-.011)])
    rad=lambda h:R*max(0,1-(h/H)**2.3)**(1/2.3)
    A=np.linspace(FR-.62,FR+.62,9);G=[[S.p(a,rad(h)+.0035,h+.002) for a in A] for h in np.linspace(.012,.098,6)];open_(m,'capw',G,np.array(G)-S.c)
    n=16;sp=1.05;T=[]
    for k in range(6):
        t=k/5;row=[]
        for i in range(n+1):
            x=(-1+2*i/n)*sp;w=math.cos(x/sp*math.pi/2)**.6;a=FR+x;row.append(S.p(a,rad(.006)-.002,.008)+(S.f*.85+(S.r*math.cos(a)+S.f*math.sin(a))*.3)*.128*w*t-S.u*(.022*t*t-.010*w*math.sin(math.pi*t/2)))
        T.append(row)
    T=np.array(T);B=T-S.u*.009;open_(m,'cap',T,S.u);open_(m,'capd',B,-S.u);m.tube('capd',[(T[-1][i]+B[-1][i])/2 for i in range(n+1)],.0055,5)
    m.ball('capd',S.p(0,0,H),(.016,.016,.010),9,5)
    for a in(-FR,-FR+1.05,-FR-1.05,FR+.95,FR-.95):m.tube('capd',[S.p(a,rad(h)+.0015,h) for h in np.linspace(.004,H*.985,8)],.0026,4)
    c=S.p(FR,rad(.058)+.006,.058);nn=norm(S.f+S.u*.55);u=norm(S.u-nn*(S.u@nn));K=[(S.r*math.cos(FR+math.pi*i/5)+u*math.sin(FR+math.pi*i/5))*(.034 if i%2==0 else .015) for i in range(10)]
    for i in range(10):
        t=np.array([c+nn*.006,c+K[i],c+K[(i+1)%10]]);t=t if np.cross(t[1]-t[0],t[2]-t[0])@nn>0 else t[::-1];m.add('cap',t,np.tile(nn,(3,1)))
    return m
def knit(hs):
    m=Mesh_();S=Seat(hs);R,H=.138,.165;n=36;rb=lambda i:1+.018*math.cos(math.pi*i);m.grid('knit',[S.ring(q,h+.02,n,rb if q>.03 else None) for q,h in dome(R,H-.02,9,2.0)])
    m.grid('knitd',[S.ring(q,h,n,rb) for q,h in((.120,-.014),(.146,-.014),(.156,-.004),(.158,.022),(.154,.040),(.146,.046),(.130,.044))]);m.grid('knitd',[S.ring(.001,-.012),S.ring(.122,-.013)])
    m.ball('pom',S.p(0,0,H+.030),(.048,.048,.045),14,9,(S.r,S.f,S.u));return m
def beret(hs):
    m=Mesh_();S=Seat(hs,(.34,.02,1),.075,-.01,.045)
    m.grid('beret',[S.ring(q,h) for q,h in((.118,.012),(.150,.020),(.178,.038),(.186,.058),(.172,.080),(.135,.097),(.085,.106),(.035,.109),(.0005,.110))]);m.grid('beretd',[S.ring(q,h) for q,h in((.100,-.012),(.119,-.012),(.123,.000),(.120,.014),(.108,.016))]);m.grid('beretd',[S.ring(.001,-.010),S.ring(.102,-.011)])
    t=S.p(0,0,.106);m.tube('beretd',[t,t+S.u*.022+S.r*.004,t+S.u*.036+S.r*.012],.0065,6);return m
def straw(hs):
    m=Mesh_();S=Seat(hs,(.20,.09,1),sink=.030)
    # つばが髪に沈まない高さまで持ち上げる（お団子は数えない）
    P=hair[hs]['V']-S.c;h=P@S.u;q=np.linalg.norm(P-h[:,None]*S.u,axis=1);k=(q>.11)&(q<.225)&(h>-.2)&(h<.09);S.c=S.c+S.u*min(.045,max(0,np.percentile(h[k],98)+.014-.012))
    R,H=.118,.105;m.grid('straw',[S.ring(q,h) for q,h in dome(R,H,9,3.0)]);rad=lambda h:R*max(0,1-(h/H)**3)**(1/3)
    m.grid('sband',[S.ring(rad(h)+o,h) for h,o in((.004,.001),(.005,.007),(.040,.007),(.042,.001))])
    n=32;w=lambda a,k:-.022*k*k+.010*math.sin(2*a+.5)*k
    B=lambda q,k,d:[S.p(2*math.pi*i/n,q,w(2*math.pi*i/n,k)+d) for i in range(n)]
    m.grid('straw',[B(.09,0,.001),B(.13,.1,.001),B(.175,.5,.001),B(.215,.92,.001),B(.221,1,-.004),B(.215,.92,-.009),B(.175,.5,-.009),B(.11,.05,-.010),B(.001,0,-.010)])
    for q,k in((.150,.28),(.185,.6)):m.tube('strawd',B(q,k,.002),.0026,4,close=True)
    m.tube('strawd',B(.221,1,-.004),.0052,5,close=True);return m
HATS={'hat_cap':cap_,'hat_knit':knit,'hat_beret':beret,'hat_straw':straw}
oni.IDS.update(HATS)
if __name__=='__main__':
    A='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/';oni.export(A+'AdvAccessories.bytes','/home/claude/oni/AdvAccessories.bytes');oni.check('/home/claude/oni/AdvAccessories.bytes')
