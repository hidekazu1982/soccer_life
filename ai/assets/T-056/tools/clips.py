from eng import *
C={}
def add(c):C[c.name]=c
def cyc(T,legs,arm,base):
    """right leg keys (phase 0..1); left = half cycle later"""
    K=[]
    for ph,kw in legs:
        K.append((ph*T,{'lR'+k:v for k,v in kw.items()}));K.append((((ph+.5)%1)*T,{'lL'+k:v for k,v in kw.items()}))
    for ph,kw in arm: # arm same phase keys as right leg -> left arm
        K.append((ph*T,{'aL'+k:v for k,v in kw.items()}));K.append((((ph+.5)%1)*T,{'aR'+k:v for k,v in kw.items()}))
    K+= [(ph*T,kw) for ph,kw in base]
    return sorted(K,key=lambda x:x[0])
# phase 0 = right foot strikes ahead
T=.44
add(Clip('run',T,True,cyc(T,[(0,dict(s=42,k=8,f=-12)),(.20,dict(s=0,k=22,f=0)),(.42,dict(s=-48,k=18,f=30)),(.62,dict(s=-22,k=100,f=25)),(.82,dict(s=48,k=72,f=0))],
 [(0,dict(s=62,r=22,e=85)),(.5,dict(s=-58,r=26,e=70))],
 [(0,dict(pp=9,sp=7,sy=-14,pyaw=9,hp=-12,hy=5,py=.012)),(.12,dict(py=0)),(.30,dict(py=.05)),(.5,dict(sy=14,pyaw=-9,hy=-5,py=.012)),(.62,dict(py=0)),(.80,dict(py=.05))]),speed=1.9))
T=.52
add(Clip('dribble',T,True,cyc(T,[(0,dict(s=30,k=8,f=-8)),(.22,dict(s=0,k=18,f=0)),(.45,dict(s=-34,k=16,f=22)),(.65,dict(s=-12,k=72,f=18)),(.85,dict(s=36,k=38,f=10))],
 [(0,dict(s=34,r=38,e=60)),(.5,dict(s=-34,r=42,e=48))],
 [(0,dict(pp=8,sp=9,sy=-9,pyaw=6,hp=-8,hy=3,py=.006)),(.12,dict(py=0)),(.30,dict(py=.025)),(.5,dict(sy=9,pyaw=-6,hy=-3,py=.006)),(.62,dict(py=0)),(.80,dict(py=.025))]),speed=1.35,touch=.92*T))
add(Clip('pass',.90,False,[
 (0,dict(pp=6,sp=6,lRs=-10,lRk=20,lLs=15,lLk=10,aLs=25,aRs=-25,aLe=45,aRe=45,aLr=25,aRr=25)),
 (.16,dict(pp=4,sp=4,lRs=-42,lRk=52,lRt=20,lRf=0,lLs=20,lLk=16,sy=-12,pyaw=-10,aLs=40,aLr=48,aRs=-35,aRr=35,hp=8)),
 (.30,dict(pp=0,sp=6,lRs=8,lRk=22,lRt=68,lRo=4,lRf=-14,lLs=2,lLk=22,sy=2,pyaw=4,aLs=5,aLr=58,aRs=10,aRr=46,hp=8)),
 (.42,dict(pp=-4,sp=6,lRs=50,lRk=8,lRt=62,lRo=6,lRf=-14,lLs=-8,lLk=12,sy=12,pyaw=14,aLs=-30,aLr=52,aRs=35,aRr=40,hp=0)),
 (.62,dict(pp=0,sp=4,lRs=26,lRk=22,lRt=28,lRo=2,lLs=-6,lLk=10,sy=6,pyaw=7,aLs=-12,aLr=30,aRs=15,aRr=28,hp=-3)),
 (.90,dict(pp=0,sp=0,lRs=0,lRk=0,lRt=0,lRo=0,lRf=0,lLs=0,lLk=0,sy=0,pyaw=0,aLs=0,aLr=16,aRs=0,aRr=16,aLe=12,aRe=12,hp=0))],contact=.30))
add(Clip('shoot',1.35,False,[
 (0,dict(pp=9,sp=7,lRs=42,lRk=8,lLs=-30,lLk=40,aLs=50,aRs=-50,aLe=75,aRe=75,aLr=24,aRr=24,py=0,hp=-8)),
 (.14,dict(pp=4,sp=2,lRs=-8,lRk=20,lLs=52,lLk=48,aLs=-15,aRs=20,aLr=50,aRr=40,py=.05,sy=6)),
 (.30,dict(pp=-10,sp=-6,sr=-6,lRs=-62,lRk=112,lRf=30,lLs=40,lLk=10,lLf=-14,sy=-26,pyaw=-24,aLs=62,aLr=92,aLe=18,aRs=-62,aRr=55,aRe=30,py=0,hp=12,hy=30)),
 (.38,dict(pp=-6,sp=-2,sr=-9,lRs=-40,lRk=118,lRf=36,lLs=18,lLk=24,lLf=0,sy=-20,pyaw=-14,aLs=50,aLr=96,aRs=-55,aRr=58,py=0,hp=14,hy=22)),
 (.46,dict(pp=-2,sp=10,sr=-10,lRs=22,lRk=20,lRf=36,lLs=0,lLk=22,sy=8,pyaw=8,aLs=5,aLr=86,aRs=-5,aRr=62,py=0,hp=14,hy=-6)),
 (.58,dict(pp=-20,sp=4,sr=-6,lRs=106,lRk=4,lRf=28,lLs=-4,lLk=6,lLf=26,sy=26,pyaw=24,aLs=-48,aLr=58,aLe=40,aRs=52,aRr=62,aRe=25,py=.07,hp=4,hy=-24)),
 (.72,dict(pp=-14,lRs=92,lRk=26,lRf=15,lLs=-10,lLk=30,lLf=10,py=.06,sy=22,pyaw=20,sp=6,sr=-3)),
 (.90,dict(pp=6,sp=12,lRs=34,lRk=30,lRf=0,lLs=-20,lLk=48,lLf=20,py=0,sy=8,pyaw=8,aLs=-30,aLr=36,aRs=30,aRr=38,hp=-6,hy=-8,sr=0)),
 (1.08,dict(pp=5,sp=8,lRs=16,lRk=34,lLs=-6,lLk=24,lLf=4,py=0,aLs=-8,aLr=28,aRs=8,aRr=28,hp=-8)),
 (1.35,dict(pp=2,sp=3,lRs=8,lRk=10,lLs=-4,lLk=8,lLf=0,sy=0,pyaw=0,aLs=0,aLr=22,aLe=30,aRs=0,aRr=22,aRe=30,hp=-3,hy=0))],contact=.46))
R0=dict(pp=16,sp=10,hp=-20,lRs=46,lRk=58,lRo=16,lRf=-6,lLs=46,lLk=58,lLo=16,lLf=-6,aLs=42,aLr=52,aLe=42,aRs=42,aRr=52,aRe=42)
T=.8
add(Clip('gk_ready',T,True,[(0,dict(R0,px=-.02,py=.0,pr=-3,hr=3)),(T*.25,dict(py=.02,lRs=38,lRk=46,lLs=38,lLk=46)),(T*.5,dict(R0,px=.02,pr=3,hr=-3,py=0)),(T*.75,dict(py=.02,lRs=38,lRk=46,lLs=38,lLk=46))]))
add(Clip('gk_dive_l',1.7,False,[
 (0,dict(R0,px=0,py=0)),
 (.14,dict(pr=16,px=.05,pp=14,sp=12,lLs=56,lLk=84,lLo=26,lRs=40,lRk=60,lRo=2,aLs=20,aLr=60,aRs=10,aRr=60,py=0,hp=-14)),
 (.27,dict(pr=46,px=.34,pz=0,pp=4,sp=2,sr=8,lLs=6,lLk=10,lLo=24,lLf=30,lRs=30,lRk=50,lRo=0,aLs=84,aLr=46,aLe=6,aRs=96,aRr=40,aRe=6,py=.10,hp=-8,hr=8)),
 (.42,dict(pr=80,px=.86,pp=0,sp=0,sr=6,lLs=-14,lLk=26,lLo=8,lLf=30,lRs=26,lRk=66,lRo=14,lRf=20,aLs=100,aLr=30,aLe=4,aRs=108,aRr=26,aRe=4,py=.42,hp=-4,hr=10)),
 (.56,dict(pr=92,px=1.24,sr=0,py=.26,lLs=-18,lLk=32,lRs=14,lRk=52,lRo=22)),
 (.70,dict(pr=78,px=1.46,sr=-6,py=0,lLs=0,lLk=36,lLo=2,lRs=26,lRk=60,lRo=14,aLs=88,aLr=50,aLe=20,aRs=84,aRr=30,aRe=24,hr=2,hp=0)),
 (.86,dict(pr=73,px=1.56,py=.0,lLs=20,lLk=60,lRs=40,lRk=78,lRo=6,aLe=46,aRe=50,hp=8)),
 (1.7,dict(pr=73,px=1.60,py=0,lLs=30,lLk=70,lLo=0,lRs=48,lRk=84,lRo=2,aLs=70,aLr=44,aLe=50,aRs=62,aRr=30,aRe=50,hp=14,hr=-2,pp=0,sp=6))],contact=.42))
T=.62
add(Clip('celebrate',T,True,[
 (0,dict(pp=6,sp=10,lRs=38,lRk=66,lLs=38,lLk=66,lRo=10,lLo=10,aLs=20,aLr=60,aLe=70,aRs=20,aRr=60,aRe=70,py=0,hp=4)),
 (.16,dict(pp=-4,sp=-6,lRs=0,lRk=4,lLs=0,lLk=4,lRf=30,lLf=30,lRo=12,lLo=12,aLs=18,aLr=142,aLe=8,aRs=18,aRr=142,aRe=8,py=.10,hp=-14)),
 (.32,dict(pp=-4,sp=-6,lRs=-10,lRk=62,lLs=-10,lLk=62,lRf=34,lLf=34,lRo=20,lLo=20,py=.36,aLs=18,aLr=150,aRs=18,aRr=150,hp=-14)),
 (.48,dict(pp=0,sp=0,lRs=8,lRk=10,lLs=8,lLk=10,lRf=12,lLf=12,py=.08,aLr=128,aRr=128,hp=-6))]))
T=1.1
add(Clip('idle',T,True,[(0,dict(pp=5,sp=5,hp=-9,lRs=16,lRk=24,lRo=7,lLs=16,lLk=24,lLo=7,aLs=14,aLr=28,aLe=48,aRs=14,aRr=28,aRe=48,py=0,px=-.008,pr=-1.5)),(T/2,dict(lRs=12,lRk=17,lLs=12,lLk=17,sp=3,aLr=31,aRr=31,px=.008,pr=1.5))]))
T=1.6
add(Clip('slump',T,True,[(0,dict(pp=4,sp=20,hp=20,lRs=6,lRk=12,lLs=6,lLk=12,aLs=16,aLr=9,aLe=5,aRs=16,aRr=9,aRe=5)),(T/2,dict(sp=23,hp=24))]))
add(Clip('slide',1.75,False,[
 (0,dict(pp=9,sp=8,lLs=-35,lLk=45,lRs=42,lRk=10,aLs=50,aRs=-50,aLe=70,aRe=70,aLr=26,aRr=26,pz=0,py=0,hp=-10)),
 (.12,dict(pp=-8,sp=4,pr=6,lRs=60,lRk=30,lLs=20,lLk=78,lLo=10,aLs=-10,aLr=50,aRs=10,aRr=60,pz=.24,py=.03,hp=2)),
 (.24,dict(pp=-58,sp=6,pr=14,pyaw=-12,sy=-6,lRs=30,lRk=6,lRf=0,lRo=3,lLs=8,lLk=142,lLo=26,lLf=34,aLs=-52,aLr=44,aLe=8,aRs=40,aRr=92,aRe=14,pz=.62,py=0,hp=36,hr=-8)),
 (.40,dict(pp=-66,sp=2,pr=18,pyaw=-16,lRs=22,lRk=0,lRf=10,lLs=2,lLk=146,aLs=-66,aLr=48,aRs=56,aRr=104,pz=1.12,hp=44,hr=-12)),
 (.64,dict(pp=-64,sp=4,pr=16,lRs=22,lRk=6,lLs=4,lLk=146,aRs=36,aRr=90,pz=1.56,hp=42)),
 (.86,dict(pp=-48,sp=16,pr=12,pyaw=-10,lRs=36,lRk=34,lRf=0,lLs=12,lLk=138,lLo=22,lLf=24,aLs=-52,aLr=38,aLe=16,aRs=20,aRr=60,aRe=30,pz=1.66,hp=28,hr=-6)),
 (1.12,dict(pp=14,sp=24,pr=4,pyaw=-4,lRs=66,lRk=84,lRo=8,lRf=-6,lLs=30,lLk=98,lLo=10,lLf=16,aLs=20,aLr=36,aLe=30,aRs=30,aRr=36,aRe=40,pz=1.70,hp=-16,hr=0)),
 (1.40,dict(pp=8,sp=10,pr=0,pyaw=0,sy=0,lRs=28,lRk=40,lLs=22,lLk=36,lLf=0,lRf=0,aLs=16,aRs=16,aLr=28,aRr=28,pz=1.72,hp=-12)),
 (1.75,dict(pp=5,sp=5,hp=-9,lRs=16,lRk=24,lRo=7,lLs=16,lLk=24,lLo=7,aLs=14,aLr=28,aLe=48,aRs=14,aRr=28,aRe=48,pz=1.72))],contact=.36))
add(Clip('stumble',1.5,False,[
 (0,dict(pp=9,sp=8,lRs=30,lRk=8,lLs=-34,lLk=20,aLs=34,aRs=-34,aLr=38,aRr=40,aLe=55,aRe=50,py=0,hp=-8)),
 (.14,dict(pp=24,sp=14,lRs=-20,lRk=70,lLs=10,lLk=60,aLs=70,aLr=80,aRs=40,aRr=100,aLe=10,aRe=10,py=.10,hp=-22,pr=-6)),
 (.30,dict(pp=34,sp=16,lRs=-46,lRk=50,lLs=52,lLk=40,aLs=96,aLr=70,aRs=-30,aRr=110,py=.16,hp=-32,pr=-10,hr=8)),
 (.46,dict(pp=30,sp=20,lRs=-30,lRk=70,lLs=56,lLk=30,aLs=30,aLr=100,aRs=80,aRr=80,py=0,hp=-28,pr=-4)),
 (.64,dict(pp=24,sp=18,lRs=62,lRk=40,lLs=-20,lLk=50,aLs=80,aLr=70,aRs=0,aRr=96,py=.03,hp=-20,pr=8,hr=-8)),
 (.84,dict(pp=14,sp=12,lRs=24,lRk=30,lLs=40,lLk=50,aLs=20,aLr=76,aRs=30,aRr=70,py=0,hp=-14,pr=2,hr=0)),
 (1.10,dict(pp=6,sp=8,lRs=18,lRk=28,lLs=16,lLk=26,aLs=14,aLr=40,aRs=14,aRr=40,aLe=30,aRe=30,hp=-8,pr=0)),
 (1.5,dict(pp=5,sp=6,lRs=14,lRk=22,lLs=14,lLk=22,aLr=28,aRr=28,aLe=40,aRe=40,hp=-6))]))
add(Clip('lunge',1.05,False,[
 (0,dict(R0,py=0)),
 (.12,dict(pp=18,sp=8,lRs=30,lRk=70,lLs=40,lLk=62,aLs=10,aRs=30,aLr=60,aRr=50)),
 (.28,dict(pp=-10,sp=22,sy=10,pyaw=16,lRs=58,lRk=4,lRo=8,lRf=-4,lLs=-6,lLk=60,lLo=10,aLs=60,aLr=64,aLe=16,aRs=-50,aRr=70,aRe=16,hp=2)),
 (.44,dict(pp=-8,sp=22,sy=10,pyaw=14,lRs=52,lRk=6,lRo=-2,lLs=-8,lLk=58,aLs=50,aRs=-40)),
 (.72,dict(pp=8,sp=12,sy=0,pyaw=2,lRs=36,lRk=44,lLs=20,lLk=48,aLs=20,aLr=40,aRs=10,aRr=40,aLe=40,aRe=40,hp=-12)),
 (1.05,dict(pp=5,sp=5,hp=-9,lRs=16,lRk=24,lRo=7,lRf=0,lLs=16,lLk=24,lLo=7,lLf=0,aLs=14,aLr=28,aLe=48,aRs=14,aRr=28,aRe=48,pyaw=0,sy=0))],contact=.28))
add(Clip('header',1.35,False,[
 (0,dict(pp=9,sp=8,lRs=42,lRk=10,lLs=-36,lLk=40,aLs=50,aRs=-50,aLe=75,aRe=75,aLr=24,aRr=24,py=0,hp=-14)),
 (.15,dict(pp=16,sp=14,lRs=44,lRk=66,lLs=34,lLk=62,aLs=-46,aRs=-46,aLr=34,aRr=34,aLe=30,aRe=30,py=0,hp=-30)),
 (.27,dict(pp=-4,sp=-6,lRs=-4,lRk=8,lRf=30,lLs=-8,lLk=14,lLf=30,aLs=60,aRs=60,aLr=70,aRr=70,aLe=30,aRe=30,py=.14,hp=-20)),
 (.40,dict(pp=-16,sp=-18,lRs=-26,lRk=52,lLs=-34,lLk=72,lRf=34,lLf=34,aLs=40,aRs=40,aLr=96,aRr=96,aLe=20,aRe=20,py=.40,hp=-22)),
 (.50,dict(pp=8,sp=26,lRs=14,lRk=34,lLs=6,lLk=50,aLs=-30,aRs=-30,aLr=70,aRr=70,aLe=40,aRe=40,py=.45,hp=20)),
 (.62,dict(pp=14,sp=30,lRs=26,lRk=26,lLs=14,lLk=34,aLs=-52,aRs=-52,aLr=60,aRr=60,py=.34,hp=18)),
 (.80,dict(pp=14,sp=16,lRs=40,lRk=62,lLs=36,lLk=62,lRf=-4,lLf=-4,lRo=8,lLo=8,aLs=10,aRs=10,aLr=56,aRr=56,py=0,hp=-12)),
 (1.02,dict(pp=7,sp=8,lRs=22,lRk=34,lLs=20,lLk=32,aLr=34,aRr=34,hp=-12)),
 (1.35,dict(pp=5,sp=5,hp=-9,lRs=16,lRk=24,lRo=7,lRf=0,lLs=16,lLk=24,lLo=7,lLf=0,aLs=14,aLr=28,aLe=48,aRs=14,aRr=28,aRe=48,py=0))],contact=.50))
add(Clip('hurdle',.95,False,[
 (0,dict(pp=8,sp=9,lRs=30,lRk=8,lLs=-34,lLk=20,aLs=34,aRs=-34,aLr=40,aRr=40,aLe=55,aRe=50,py=0,hp=-6)),
 (.13,dict(pp=12,sp=12,lRs=44,lRk=30,lRf=-14,lLs=8,lLk=44,aLs=-30,aRs=-10,aLr=50,aRr=50,py=0,hp=0)),
 (.28,dict(pp=2,sp=8,lRs=84,lRk=70,lRo=10,lRf=10,lLs=40,lLk=86,lLo=10,lLf=20,aLs=30,aRs=30,aLr=96,aRr=96,aLe=14,aRe=14,py=.30,hp=2)),
 (.45,dict(pp=0,sp=10,lRs=88,lRk=66,lLs=66,lLk=96,aLr=108,aRr=108,py=.38,hp=4)),
 (.62,dict(pp=4,sp=10,lRs=48,lRk=22,lRo=2,lRf=-6,lLs=20,lLk=70,lLo=2,lLf=16,aLr=80,aRr=80,aLs=-10,aRs=20,aLe=30,aRe=30,py=.14,hp=-2)),
 (.74,dict(pp=14,sp=14,lRs=22,lRk=48,lRf=0,lLs=-26,lLk=60,py=0,aLr=50,aRr=50,hp=-10)),
 (.95,dict(pp=8,sp=9,lRs=-34,lRk=16,lLs=30,lLk=8,lLf=0,aLs=-34,aRs=34,aLr=40,aRr=40,aLe=50,aRe=60,hp=-6))]))
