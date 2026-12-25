import sys;from props import *
W1=flat('#EEF1F4',.006);ST=flat('#C3CAD6',.005)
def sheet(col,line):
    b,l=rgb(col),rgb(line)
    def f(c,w,h,r):
        grad(c,w,h,b,1.02,.93)
        if w>.5:
            for i in range(int(w/.17)):
                x=r.uniform(.05,.95)*w;y=r.uniform(.1,.5)*h;c.move_to(x,y);c.curve_to(x+.02,y+h*.12,x-.015,y+h*.25,x+.01,y+h*r.uniform(.3,.45));c.set_line_width(.003);c.set_source_rgba(*mul(b,.84),.45);c.stroke()
        c.rectangle(0,h-.035,w,.012);c.set_source_rgb(*l);c.fill()
    return f
def bed():
    m=M(420,1024,21);W=1.75;D=.66;H=.40
    for x in(-W/2+.03,W/2-.03):
        hd=.80 if x<0 else .62
        for y in(-D/2+.03,D/2-.03):
            m.box((x,y,hd/2+.03),(.036,.036,hd-.06),ST,low=('z-',));m.lathe((x-.013,y,.028),[(0,0),(.027,0),(.027,.026),(0,.026)],flat('#33394A',.003),n=10,k=.6,axis='x')
        m.box((x,0,hd-.01),(.040,D,.040),ST);m.box((x,0,(hd+.36)/2),(.022,D-.08,hd-.42),W1)
    m.box((0,0,.245),(W-.08,D-.04,.05),ST,low=('y+','z-'))
    m.blob((0,0,.335),(W-.10,D-.02,.13),sheet('#F4F6F8','#C9D2DE'),.18,nu=24,nv=8)
    m.blob((-W/2+.24,.02,.425),(.32,.46,.10),flat('#FBFBF9',.004),.5)
    # たたんだ毛布（足もと）
    m.blob((W/2-.34,.185,.425),(.46,.24,.085),towel('#8CC5B4','#F4F6F8'),.22,nu=20)
    m.finish('prop_bed',ao=.5)
def partition():
    m=M(420,1024,23);H=1.36
    def cur(c,w,h,r):
        b=rgb('#CFE9E0');grad(c,w,h,b,1.05,.93);n=9
        for i in range(n):
            x=w*(i+.5)/n;g=C.LinearGradient(x-w/n/2,0,x+w/n/2,0);g.add_color_stop_rgba(0,*mul(b,.72),.55);g.add_color_stop_rgba(.35,1,1,1,.35);g.add_color_stop_rgba(1,*mul(b,.80),.35);c.rectangle(x-w/n/2,0,w/n,h);c.set_source(g);c.fill()
        c.rectangle(0,0,w,.03);c.rectangle(0,h-.03,w,.03);c.set_source_rgb(*mul(b,.86));c.fill()
    w=.50;P=[(-.70,.10),(-.235,-.07),(.235,.07),(.70,-.10)]
    for i in range(3):
        a,b=np.array(P[i]),np.array(P[i+1]);d=b-a;L=np.linalg.norm(d);Q=rz(math.degrees(math.atan2(d[1],d[0])));c=(a+b)/2
        m.box((c[0],c[1],H/2+.10),(L-.05,.012,H-.30),cur,rot=Q,bev=.002,low=('x+','x-','z+','z-'),over={'y+':W1})
        for z in(H-.02,.22):m.box((c[0],c[1],z),(L,.022,.022),ST,rot=Q)
    for i,p in enumerate(P):
        m.box((p[0],p[1],H/2+.03),(.030,.030,H-.04),ST);m.box((p[0],p[1],.045),(.034,.26,.024),ST,low=('z-',))
        for y in(-.11,.11):m.lathe((p[0]-.012,p[1]+y,.024),[(0,0),(.023,0),(.023,.024),(0,.024)],flat('#33394A',.003),n=8,k=.6,axis='x')
    m.finish('prop_partition',ao=.45)
def stool():
    m=M(700,512,25);H=.313
    m.lathe((0,0,H-.058),[(0,0),(.155,0),(.172,.014),(.172,.040),(.155,.056),(0,.058)],flat('#5FA893',.004),n=20)
    m.lathe((0,0,.07),[(0,0),(.022,0),(.022,H-.128),(0,H-.128)],ST,n=10);m.lathe((0,0,.15),[(0,0),(.036,0),(.036,.05),(0,.05)],flat('#5B6478',.003),n=10)
    for i in range(5):
        q=rz(72*i+18);p=q@np.array([.085,0,0]);m.box((p[0],p[1],.060),(.17,.034,.024),ST,rot=q,low=('z-',));p=q@np.array([.155,0,0]);m.lathe((p[0]-.012,p[1],.026),[(0,0),(.025,0),(.025,.024),(0,.024)],flat('#33394A',.003),n=8,axis='x')
    m.finish('prop_stool',ao=.5)
def medshelf():
    m=M(430,1024,27);W=.92;D=.34;H=1.28;t=.026
    def inn(c,w,h,r):grad(c,w,h,rgb('#B9CBD3'),.95,1.03)
    def door(c,w,h,r):
        grad(c,w,h,rgb('#EEF1F4'));edge(c,w,h,rgb('#EEF1F4'),.007);rrect(c,.022,.022,w-.044,h-.044,.012);c.set_source_rgb(*mul(rgb('#EEF1F4'),.86));c.set_line_width(.005);c.stroke()
    def cross(c,w,h,r):
        grad(c,w,h,rgb('#F7F8F8'));edge(c,w,h,rgb('#EEF1F4'),.006);k=h*.30;c.set_source_rgb(*rgb('#3FA37C'))
        c.rectangle(w/2-k,h/2-k*.34,2*k,k*.68);c.rectangle(w/2-k*.34,h/2-k,k*.68,2*k);c.fill()
    m.box((0,0,.03),(W-.04,D-.04,.06),flat('#8A97A8'))
    for x in(-W/2+t/2,W/2-t/2):m.box((x,0,.06+(H-.06)/2),(t,D,H-.06),W1,low=('y+','z-'))
    m.box((0,0,H),(W+.02,D+.02,.034),W1);m.box((0,D/2-.012,.68),(W-.05,.016,1.18),W1,over={'y-':inn},low=('x+','x-','y+','z+','z-'))
    for z in(.075,.50,.78,1.045):m.box((0,.0,z),(W-2*t,D-.03,.024),W1)
    for s in(-1,1):m.box((s*(W/4-t/4),-D/2+.012,.288),(W/2-t-.006,.022,.39),W1,over={'y-':door});m.box((s*.045,-D/2-.006,.32),(.014,.018,.09),ST)
    # 中の物
    def jar(x,z,col,s=1.):m.lathe((x,-.03,z),[(0,0),(.036*s,0),(.038*s,.01),(.038*s,.085*s),(.028*s,.10*s)],lambda c,w,h,r:(grad(c,w,h,rgb(col),1.1,.92),c.rectangle(0,h*.35,w,h*.35),c.set_source_rgb(.98,.98,.97),c.fill()),n=12);m.lathe((x,-.03,z+.098*s),[(.030*s,0),(.030*s,.026),(0,.028)],flat('#F7F8F8',.002),n=10)
    Z1,Z2,Z3=.512,.792,1.057
    for x,c_ in((-.34,'#C98F5B'),(-.24,'#C98F5B'),(-.14,'#7FB6D6')):jar(x,Z2,c_)
    m.box((.20,-.01,Z2+.065),(.36,.20,.13),W1,over={'y-':cross});m.box((.20,-.01,Z2+.145),(.10,.03,.03),ST)
    m.blob((-.24,-.01,Z1+.035),(.30,.22,.07),towel('#F4F6F8','#8CC5B4'),.3);m.blob((-.24,-.01,Z1+.10),(.29,.21,.06),towel('#DCEFE8','#5FA893'),.3)
    for i,(x,c_) in enumerate(((.08,'#F1D9A8'),(.16,'#F4F6F8'),(.24,'#F1D9A8'))):m.lathe((x,-.05,Z1),[(.014,0),(.034,0),(.034,.05),(.014,.05)],flat(c_,.003),n=12)
    jar(.36,Z1,'#8CC5B4',1.15);jar(-.33,Z3,'#8CC5B4',1.05);jar(-.22,Z3,'#E8A0A0',1.05)
    m.box((.02,.0,Z3+.05),(.20,.16,.10),flat('#F1D9A8',.006));m.box((.28,.0,Z3+.04),(.22,.18,.08),flat('#9DB7D9',.006))
    m.finish('prop_medshelf',ao=.55)
# --- 帰り道
def railing():
    m=M(420,1024,31);W=2.40;c1=flat('#E9EDF0',.006);n=2
    for i in range(n+1):
        x=-W/2+W*i/n;
        if i==n:continue
        x+=W/n/2;m.box((x,0,.32),(.052,.052,.64),c1,low=('y+','z-'));m.lathe((x,0,.64),[(.030,0),(.034,.012),(.022,.040),(0,.050)],c1,n=10);m.lathe((x,0,0),[(.055,0),(.055,.016),(.034,.024)],c1,n=10)
    def bar(c,w,h,r):b=rgb('#E9EDF0');grad(c,w,h,b,1.06,.86)
    for z,h in((.60,.050),(.40,.030),(.20,.030)):m.box((0,0,z),(W+.01,.030 if h<.05 else .046,h),bar,low=('z-','x+','x-'),bev=.010)
    m.finish('prop_railing',ao=.4)
def streetlamp():
    m=M(560,1024,33);g=flat('#4A5B5E',.004);n=12
    m.lathe((0,0,0),[(0,0),(.105,0),(.105,.035),(.080,.055),(.072,.16),(.044,.20),(.036,.24),(.030,.70),(.038,.71),(.038,.735),(.028,.745),(.023,1.36),(.036,1.375),(.036,1.40),(.060,1.43),(.060,1.445),(0,1.445)],g,n=n)
    for i in range(4):
        q=rz(45+90*i);m.box(tuple(q@np.array([.071,0,0])+np.array([0,0,1.53])),(.010,.012,.18),g,rot=q@(lambda a:np.array([[math.cos(a),0,math.sin(a)],[0,1,0],[-math.sin(a),0,math.cos(a)]]))(.21),bev=.002)
    m.lathe((0,0,1.612),[(0,0),(.112,0),(.108,.016),(.060,.070),(.020,.092),(.020,.112),(.012,.125),(0,.130)],g,n=16)
    m.finish('prop_streetlamp',ao=.35)
def lampglow():
    m=M(560,256,34)
    def glass(c,w,h,r):
        gg=C.LinearGradient(0,0,0,h);gg.add_color_stop_rgb(0,1,.93,.74);gg.add_color_stop_rgb(.5,1,.98,.90);gg.add_color_stop_rgb(1,1,.92,.70);c.set_source(gg);c.paint()
    m.lathe((0,0,1.445),[(0,0),(.050,0),(.084,.17),(0,.171)],glass,n=16,k=1.4)
    m.finish('prop_streetlamp_glow',ao=0)
if __name__=='__main__':
    for a in sys.argv[1:]:globals()[a]()
