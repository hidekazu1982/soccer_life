# 魔女の帽子（ハロウィンの装飾）。oni.py と同じ仕組みで AdvAccessories.bytes に足す
import sys;sys.path.insert(0,'/home/claude/oni')
import oni;from oni import *
oni.NEW.update(hat='#4B3672',hatd='#33244F',band='#F08A2C')
def hat(hs):
    m=Mesh_();top=surf(hs,(0,.02,1),14,60)[2];u=norm((.20,.06,1));r=norm(np.cross((0,-1,0),u));r=r if r[0]>0 else -r;f=norm(np.cross(r,u));f=f if f[1]<0 else -f
    c=np.array([.055,.01,top-.045+dict(m03=.030,u04=.035,m04=.015).get(hs,0)]);n=26;R=lambda a,q,h,ov=(0,0):c+(r*math.cos(a)+f*math.sin(a))*q+u*h+r*ov[0]+f*ov[1]
    T=[2*math.pi*i/n for i in range(n)]
    # つば（波うつ）
    wv=lambda a,q:.016*math.sin(2*a+.6)*(q/.235)**2-.030*(q/.235)**3+.018
    m.grid('hat',[[R(a,q,wv(a,q)+d) for a in T] for q,d in((.10,.000),(.16,.000),(.21,0),(.235,.002),(.240,-.003),(.235,-.008),(.20,-.009),(.12,-.010),(.09,-.010))])
    # とんがり（先が横に折れる）
    G=[]
    for k in range(13):
        v=k/12;q=.128*(1-v)**.85+.004;h=.010+.300*v*(1-.22*v);ov=.105*max(0,v-.42)**1.5*2.2;G.append([R(a,q,h,(ov,.0)) for a in T])
    G.append([R(0,0,.010+.300*.78,(.105*.58**1.5*2.2,0))]*n);m.grid('hat',G)
    # 帯とバックル
    q=lambda v:.128*(1-v)**.85+.004
    m.grid('band',[[R(a,q(v)+d,.010+.300*v*(1-.22*v)) for a in T] for v,d in((.045,0),(.05,.006),(.19,.006),(.195,0))])
    h0,h1=.030,.066
    for (x0,z0,x1,z1) in((-.026,h0-.006,.026,h0-.006),(-.026,h1+.004,.026,h1+.004),(-.026,h0-.006,-.026,h1+.004),(.026,h0-.006,.026,h1+.004)):
        P=[c+f*(.130-.32*(z0+(z1-z0)*t-.03))+r*(x0+(x1-x0)*t)+u*(z0+(z1-z0)*t) for t in(0,.5,1)];m.tube('horn',P,.0052,5)
    return m
oni.IDS['hat_witch']=hat
if __name__=='__main__':
    A='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/'
    s=open('/home/claude/oni/oni.py').read();oni.export(A+'AdvAccessories.bytes','/home/claude/oni/AdvAccessories.bytes');oni.check('/home/claude/oni/AdvAccessories.bytes')
