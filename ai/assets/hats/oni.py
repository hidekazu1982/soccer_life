# 鬼の面（節分の装飾）。acc.py の道具で作り、今の AdvAccessories.bytes の後ろに足す
import struct,sys;sys.path.insert(0,'/home/claude/oni')
from acc import *
NEW=dict(onired='#E2503F',onireds='#B93A30',oniblue='#4A86D8',oniblues='#2F62AE',horn='#F7D774',hornd='#C9983A',curl='#3B2D2E',mouth='#6E1F26',cord='#D9443C')
def mask(kind,p,F,k,deep):
    """面。F＝(右,外,上)。横 .27×k、高さ .28×k"""
    m=Mesh_();r,f,u=map(np.asarray,F);C1,C2=('onired','onireds') if kind=='red' else ('oniblue','oniblues')
    W,H,D=.130*k,.128*k,deep
    def at(x,z,lift=0):
        q=max(0,1-(x*k/W)**2-(z*k/H)**2)**.5;return p+r*x*k+u*z*k+f*(D*q+lift*k)
    def fr(x,z):
        n=f/D*max(.25,(1-min(.94,(x*k/W)**2+(z*k/H)**2))**.5)+r*(x*k/W**2)+u*(z*k/H**2);n=norm(n);a=norm(r-n*(r@n));return a,n,norm(u-n*(u@n)-a*(u@a))
    def blob(key,x,z,d,lift=0,rot=0,nu=10,nv=6):
        a,n,b=fr(x,z);c,s=math.cos(rot),math.sin(rot);m.ball(key,at(x,z,lift),(d[0]*k,d[2]*k,d[1]*k),nu,nv,(a*c+b*s,n,b*c-a*s))
    m.ball(C1,p,(W,D,H),20,12,(r,f,u))
    for s in(-1,1):blob(C1,s*.128,-.005,(.022,.030,.018),nu=10,nv=7)
    # 角
    for s in((-1,1) if kind=='red' else(0,)):
        b=p+r*s*.062*k+u*.096*k+f*D*.35;F2=(norm(r-u*s*.35),f,norm(u+r*s*.35));w=.030 if s else .036;h=.105 if s else .125
        m.ear('horn',b,F2,h*k,w*k,w*k*.85,lambda v:(1-v)**.85*.98+.02*(v<1),nv=6,nu=9)
        for v in(.30,.55):
            q=(1-v)**.85*1.06;o=b+F2[2]*h*k*v;P=[o+F2[0]*w*k*q*math.cos(2*math.pi*i/9)+f*w*k*.85*q*math.sin(2*math.pi*i/9) for i in range(9)];m.tube('hornd',P,.0036*k,4,close=True)
    # くるくるの髪
    m.ball('curl',p+u*.066*k+f*D*.18,(.112*k,D*.62,.062*k),16,9,(r,f,u))
    for i in range(9):
        t=math.pi*(.06+.88*i/8);x,z=.118*math.cos(t),.040+.078*math.sin(t);m.ball('curl',p+r*x*k+u*z*k+f*D*.38,(.030*k,.024*k,.028*k),9,6,(r,f,u))
    for i in range(5):x=-.060+.030*i;blob('curl',x,.074-.010*abs(i-2)/2,(.021,.020,.017),0,0,8,5)
    # 眉・目・鼻・口・牙
    for s in(-1,1):
        P=[at(s*x,z,.006) for x,z in((.020,.022),(.044,.038),(.074,.050),(.092,.046))];m.tube('curl',P,.0095*k,6)
        blob('white',s*.047,.004,(.027,.025,.010));blob('black',s*.043,.002,(.011,.014,.007),.009,0,10,6)
        blob(C2,s*.080,-.035,(.018,.010,.005),0,0,10,6)
    blob(C2,0,-.022,(.023,.016,.017),.002)
    blob('mouth',0,-.066,(.054,.022,.009),0)
    for s in(-1,1):
        q=at(s*.034,-.082,.007);a,n,b=fr(s*.034,-.082);m.ear('white',q,(a,n,b),.036*k,.0105*k,.007*k,lambda v:(1-v)**.8+.02*(v<1),nv=5,nu=7)
    for x in(-.012,.012):blob('white',x,-.052,(.011,.008,.006),.006,0,10,6)
    return m
LIFT={}
def onhead(kind,hs):
    """頭の横上にずらしてかぶる（顔が見える）"""
    s=1 if kind=='red' else -1;d=norm((s*.50,-.62,.72));p=surf(hs,d,10,88);fz=norm((s*.42,-.80,.46));r=norm(np.cross(fz,(0,0,1)));u=np.cross(r,fz);a=-s*.24;c,q=math.cos(a),math.sin(a)
    if r[0]<0:r=-r
    u=norm(np.cross(r,fz));u=u if u[2]>0 else -u;R_=r*c+u*q;U=u*c-r*q
    m=mask(kind,p-fz*.012,(R_,fz,U),1.0,.060)
    # ひも：面の端から頭の後ろへ回す
    P=[]
    e0=p-R_*.120+U*.0;e1=p+R_*.120
    # 面の端の高さから、頭の後ろの真ん中（少し上向き）へなだらかに下ろす
    az=lambda q:(math.atan2(q[0],-q[1]),math.atan2(q[2],math.hypot(q[0],q[1])));(a1,b1),(a0,b0)=az(e1-HC0),az(e0-HC0)
    if a0<=a1:a0+=2*math.pi
    cap=.335 if hs=='w04' else 9
    for i in range(31):
        t=i/30;k=.5-.5*math.cos(2*math.pi*t);k=k**.7;a=a1+(a0-a1)*t;b=(b1*(1-t)+b0*t)*(1-k)+math.radians(4)*k;w=np.array((math.sin(a)*math.cos(b),-math.cos(a)*math.cos(b),math.sin(b)));P.append(HC0+w*(min(cap,np.linalg.norm(surf(hs,w,8,98)-HC0))+.006))
    P=np.array(P)
    for _ in range(3):P[1:-1]=(P[:-2]+2*P[1:-1]+P[2:])/4
    m.tube('cord',P,.0065,5);return m
def onface(kind,hs):
    """顔にすっぽりかぶる（鬼の役）。表情は見えない"""
    return mask(kind,np.array([0,-.205,.612]),((1,0,0),(0,-1,0),(0,0,1)),1.72,.150)
IDS={'oni_red':lambda h:onhead('red',h),'oni_blue':lambda h:onhead('blue',h),'oni_red_face':lambda h:onface('red',h),'oni_blue_face':lambda h:onface('blue',h)}
HS='m03 m05 w01 w05 w08 m04 m06 u04 w04 w07 w09'.split()
OLD=['hair','pink','white','black','red','redd','yellow','petal','navy','gold']
def export(src,dst):
    b=open(src,'rb').read();assert b[:4]==b'SLA1' and b[4]==len(OLD);n=b[4];q=5+3*n;cnt=struct.unpack_from('<H',b,q)[0];keys=OLD+list(NEW)
    o=b'SLA1'+struct.pack('<B',len(keys))+b[5:q]+b''.join(bytes(int(NEW[k][i:i+2],16) for i in(1,3,5)) for k in NEW)+struct.pack('<H',cnt+sum(1 if i.endswith("_face") else len(HS) for i in IDS))+b[q+2:];st=lambda s:struct.pack('<B',len(s))+s.encode()
    for i,fn in IDS.items():
        for hs in (['*'] if i.endswith('_face') else HS):
            vm={};V=[];I=[]
            for key,(a,c) in fn(hs).parts.items():
                for p,q_ in zip(np.concatenate(a),np.concatenate(c)):
                    z=(round(-p[0]*20000),round(p[2]*20000),round(-p[1]*20000),round(-q_[0]*120),round(q_[2]*120),round(-q_[1]*120),keys.index(key))
                    if z not in vm:vm[z]=len(V);V.append(z)
                    I.append(vm[z])
            I=np.array(I).reshape(-1,3)[:,::-1].ravel();assert len(V)<65535 and max(abs(v[j]) for v in V for j in range(3))<32767
            o+=st(i)+st(hs)+struct.pack('<HI',len(V),len(I))+b''.join(struct.pack('<hhhbbbB',*v) for v in V)+struct.pack('<%dH'%len(I),*I)
            if hs in('m05','*'):print(i,len(V),'点',len(I)//3,'三角形')
    open(dst,'wb').write(o);return o
def check(f):
    b=open(f,'rb').read();n=b[4];q=5+3*n;cnt=struct.unpack_from('<H',b,q)[0];q+=2;K=[]
    for _ in range(cnt):
        t=[]
        for _ in range(2):l=b[q];t.append(b[q+1:q+1+l].decode());q+=1+l
        v,i=struct.unpack_from('<HI',b,q);q+=6+v*10;ix=struct.unpack_from('<%dH'%i,b,q);assert max(ix)<v;q+=2*i;K.append('/'.join(t))
    assert q==len(b) and len(set(K))==cnt;print('読み直し OK',n,'色',cnt,'個',len(b),'bytes')
if __name__=='__main__':
    A='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/';export(A+'AdvAccessories.bytes','AdvAccessories.bytes');check('AdvAccessories.bytes')
