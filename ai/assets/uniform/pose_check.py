import sys;sys.path.insert(0,'/home/claude/season');from wave import *
import bodyfix
def P(up,fo,lift=0,roll=0,both=False,pitch=-30):
    p=pose(up,fo,pitch)
    if both:
        for S,q in(('L',-1),('R',1)):p['upperarm.'+S]=(Y,q*up);p['forearm.'+S]=(Y,q*fo)
    if roll:p.update({'spine':(Y,roll),'head':(Y,-roll*.7)})
    p['_l']=lift;return p
REST={'upperarm.L':(Y,28),'upperarm.R':(Y,-28)}
def run(V,out,kind='uniform2',s=480,rows=((0,.36,6.5),(-35,.33,5)),cx=-.05):
    im=Image.new('RGB',(s*len(V),s*len(rows)))
    for i,p in enumerate(V):
        p=dict(p);bodyfix.LIFT=p.pop('_l',0);k=p.pop('_k',kind)
        for j,(y,z,f) in enumerate(rows):
            n=f'/tmp/cm{i}{j}.png';shot.shot(n,k,'m05',(150,100,60),C,yaw=y,pose=p,w=s,h=s,z=z,fov=f,spp=12,elev=.05,cx=cx);im.paste(Image.open(n).convert('RGB'),(i*s,j*s))
    im.save(out)
from cmp import *
from mathutils import Quaternion as Q,Vector as V3
import math
def arm(S,up,el,tu,tf,fwd=0,fpitch=0):
    """up=上腕を上げる角度 el=ひじで上げる角度 tu/tf=上腕/前腕までのねじり(手のひらを前へ) fwd=腕全体を前へ fpitch=前腕を前へ"""
    q=1 if S=='R' else -1;D=V3((-.681*q,0,-.732));r=math.radians
    Wu=Q((1,0,0),r(-fwd))@Q((0,1,0),r(q*up))@Q(D,r(q*tu));Wf=Q((1,0,0),r(-fwd-fpitch))@Q((0,1,0),r(q*(up+el)))@Q(D,r(q*tf));L=Wu.inverted()@Wf
    f=lambda k:(tuple(k.axis),math.degrees(k.angle));return {'upperarm.'+S:[f(Wu)],'forearm.'+S:[f(L)]}
def wv(up,el,tu,tf,fwd=0,fp=0,lift=.008,roll=5):
    p={'upperarm.L':(Y,28)};p.update(arm('R',up,el,tu,tf,fwd,fp))
    if roll:p.update({'spine':(Y,roll),'head':(Y,-roll*.7)})
    p['_l']=lift;return p
