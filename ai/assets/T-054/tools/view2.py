import sys,csv,ctypes;sys.path.insert(0,'/home/claude/motion')
import eng;from eng import *
L2=ctypes.CDLL('/home/claude/locker/ras2.so');eng.lib=L2;O='/home/claude/locker/out/'
_fk=eng.fk
def fk2(p,ground=True):
    if p.get('sit'):
        G,A,L=_fk(p,False);return G,A+np.array([0,0,p['sit']]),L
    return _fk(p,ground)
eng.fk=fk2
def SIT(y):return {**NEU,'sit':y,'lLs':80,'lRs':80,'lLo':30,'lRo':30,'aLr':18,'aRr':18}
SUN=np.array([-.627,-.439,.643]);SUN/=np.linalg.norm(SUN)
LT=dict(day=((1,1,1),(.66,.72,.88),(1,1,1)),evening=((1,.82,.68),(.68,.54,.58),(1,.86,.74)),night=((1,.95,.86),(.72,.66,.66),(1,.95,.87)))
SETS=O+'TheaterSets_locker.csv';SETN='ロッカールーム';_t={}
def T_(n):
    if n not in _t:_t[n]=tex(O+n)
    return _t[n]
def blob(s,x,y,sx,sy,z=.006):
    n=28
    for k in np.linspace(1,.25,9):
        P=[]
        for i in range(n):
            a,b=2*math.pi*i/n,2*math.pi*(i+1)/n
            P+=[(x,y,z),(x+sx/2*k*math.cos(a),y+sy/2*k*math.sin(a),z),(x+sx/2*k*math.cos(b),y+sy/2*k*math.sin(b),z)]
        s.st[:]=0;s.tri(np.array(P),(.945,.95,.965),mode=3,cull=0,bias=.02)
    s.st[:]=0
def frame(tod,actors,eye=None,at=None,ss=2,W=1920,H=1080,shift=.157):
    rows=[r for r in csv.DictReader(open(SETS,encoding='utf-8-sig')) if r['set']==SETN];g=lambda r,k:float(r[k] or 0)
    lit,shd,act=LT[tod];Ws,Hs=W*ss,H*ss;off=int(round(shift*Hs))
    s=Scene(Ws,Hs+2*off,eye or (0,-7.6,1.35),at or (0,0,.82),19);s.f=Hs/2/math.tan(math.radians(19)/2)
    s.Lw=SUN
    def quad(p,uv):return np.array([p[i] for i in(0,1,2,0,2,3)],float),np.array([uv[i] for i in(0,1,2,0,2,3)],float)
    b=[r for r in rows if r['type']=='background' and r['name']==dict(day='昼',evening='夕方',night='夜')[tod]][0];w=g(b,'scale');h=w*9/16;yb,zc=-g(b,'z'),g(b,'y')
    P,U=quad([(-w/2,yb,zc-h/2),(w/2,yb,zc-h/2),(w/2,yb,zc+h/2),(-w/2,yb,zc+h/2)],[(0,0),(1,0),(1,1),(0,1)]);s.tri(P,(1,1,1),U,None,T_(b['asset']+'.jpg'),cull=0)
    gr=[r for r in rows if r['type']=='ground'][0];t=g(gr,'scale')
    P,U=quad([(-11,-9.5,0),(11,-9.5,0),(11,6.5,0),(-11,6.5,0)],[(0,0),(22/t,0),(22/t,16/t),(0,16/t)]);N=np.tile([0,0,1.],(6,1));s.tri(P,lit,U,N,T_(gr['asset']+'.jpg'),shd,mode=6,cull=0,L=SUN)
    s.begin();pr=[]
    for r in rows:
        if r['type']!='prop':continue
        m=np.load(O+r['asset']+'.npz');k=g(r,'scale');sc=np.array([k,float(r['scale_z'] or k),float(r['scale_y'] or k)]);Q=R(Z,-g(r,'yaw'));v=(m['V']*sc)@Q.T;po=np.array([-g(r,'x'),-g(r,'z'),g(r,'y')])
        gl=r['asset'].endswith('_glow');d=v.max(0)-v.min(0);gl or blob(s,po[0],po[1],d[0]*1.15,d[1]*1.25)
        s.tri((v+po)[m['T'].ravel()],dict(day=(.93,.95,.94),evening=(1,.96,.86),night=(1,1,1))[tod],m['UV'],None,T_(r['asset']+'.png'),cull=1) if gl else s.tri((v+po)[m['T'].ravel()],lit,m['UV'],(m['N']/sc)@Q.T,T_(r['asset']+'.png'),shd,mode=6,cull=1,L=SUN)
    A={r['type']+r['name']:r for r in rows}
    for key,kw in actors:
        r=A[key];kw=dict(kw);p=kw.pop('p',None);sh=key.startswith('seat')
        p=p or (SIT(g(r,'y')) if sh else dict(NEU));x,y=-g(r,'x'),-g(r,'z');blob(s,x,y,.5,.36,.006 if not sh else .319)
        kw['hcol']=np.array(kw.get('hcol',(.75,.5,.36)))*act
        s.char(p,(x,y,0),kw.pop('yaw',-g(r,'yaw')),**kw)
    s.sh=[];s.flush();a=s.col[2*off:]
    return Image.fromarray(np.ascontiguousarray(a)).resize((W,H),Image.BOX)
YE=((246,184,28),(16,140,60),(16,140,60));BK=(.20,.19,.27);BR=(.75,.50,.36)
