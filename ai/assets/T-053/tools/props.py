import sys;from mk import *
BIR='#DDB583';BIR2='#CFA06C';STEEL='#5B6478';IN='#7D8AA3';NAVY='#3E4C68'
rz=lambda d:(lambda a:np.array([[math.cos(a),-math.sin(a),0],[math.sin(a),math.cos(a),0],[0,0,1]]))(math.radians(d))
rx=lambda d:(lambda a:np.array([[1,0,0],[0,math.cos(a),-math.sin(a)],[0,math.sin(a),math.cos(a)]]))(math.radians(d))
def fold(c,w,h,col,lines):
    for a,b,e,f in lines:
        c.move_to(a*w,b*h);c.curve_to(a*w+(e-a)*w*.4,b*h+(f-b)*h*.1,e*w,b*h+(f-b)*h*.6,e*w,f*h);c.set_source_rgba(*mul(col,.72),.8);c.set_line_width(.006);c.stroke()
def shirtp(col,trim,num=None,crest=False,stripe=False):
    col,trim=rgb(col),rgb(trim)
    def f(c,w,h,r):
        grad(c,w,h,col,1.03,.90)
        if stripe:c.rectangle(0,h*.42,w,h*.10);c.set_source_rgb(*trim);c.fill()
        c.rectangle(0,h*.955,w,h*.05);c.set_source_rgba(*trim,1);c.fill()
        for s in(0,1):c.rectangle(0 if s==0 else w*.94,h*.0,w*.06,h*.5);c.set_source_rgb(*trim);c.fill()
        c.move_to(w*.36,0);c.curve_to(w*.42,h*.13,w*.58,h*.13,w*.64,0);c.set_source_rgb(*mul(col,.45));c.fill_preserve();c.set_source_rgb(*trim);c.set_line_width(.016);c.stroke()
        if num:text(c,num,w/2,h*.42,h*.30,trim)
        if crest:rrect(c,w*.60,h*.22,w*.09,h*.10,.01);c.set_source_rgb(*trim);c.fill()
        fold(c,w,h,col,[(.25,.55,.33,.93),(.72,.5,.66,.9),(.24,.30,.36,.46),(.78,.28,.66,.42),(.5,.72,.47,.95)])
        c.rectangle(0,0,w*.18,h);g=C.LinearGradient(0,0,w*.18,0);g.add_color_stop_rgba(0,.2,.2,.35,.25);g.add_color_stop_rgba(1,.2,.2,.35,0);c.set_source(g);c.fill()
    return f
def shape(v): # 下0→上1。袖つきシャツの幅
    if v<.52:return(-.31,.31)
    if v<.60:k=(v-.52)/.08;return(-.31-.17*k,.31+.17*k)
    if v<.88:k=(v-.60)/.28;return(-.48+.16*k,.48-.16*k)
    k=(v-.88)/.12;return(-.32+.19*k,.32-.19*k)
def bagp(col,strap):
    col,strap=rgb(col),rgb(strap)
    def f(c,w,h,r):
        grad(c,w,h,col,1.12,.85)
        for u in(.36,.64,.0,1.):c.rectangle(w*u-.014,0,.028,h);c.set_source_rgb(*strap);c.fill();c.rectangle(w*u-.017,0,.003,h);c.rectangle(w*u+.014,0,.003,h);c.set_source_rgba(*mul(strap,.6),1);c.fill()
        c.rectangle(0,h*.30,w,.008);c.set_source_rgb(*mul(col,.6));c.fill()
        rrect(c,w*.44,h*.45,w*.12,h*.24,.012);c.set_source_rgb(*mul(col,.88));c.fill_preserve();c.set_source_rgb(*mul(col,.6));c.set_line_width(.004);c.stroke()
        c.arc(w*.5,h*.57,.016,0,7);c.set_source_rgb(*strap);c.fill()
    return f
def towel(col,st):
    col,st=rgb(col),rgb(st)
    def f(c,w,h,r):
        grad(c,w,h,col,1.03,.9);c.rectangle(0,h*.42,w,h*.10);c.set_source_rgb(*st);c.fill();c.rectangle(0,h*.68,w,.005);c.rectangle(0,h*.58,w,.005);c.set_source_rgba(*mul(col,.68),1);c.fill()
    return f
def bottle(m,p,col,s=1.):
    x,y,z=p;m.lathe((x,y,z),[(0,0),(.028*s,0),(.031*s,.012*s),(.031*s,.10*s),(.020*s,.125*s)],lambda c,w,h,r:(grad(c,w,h,rgb(col),1.15,.9),c.rectangle(0,h*.38,w,h*.24),c.set_source_rgb(.97,.97,.97),c.fill(),c.rectangle(w*.2,h*.1,w*.05,h*.75),c.set_source_rgba(1,1,1,.55),c.fill()),n=10)
    m.lathe((x,y,z+.118*s),[(.019*s,0),(.021*s,.006),(.019*s,.022*s),(.009*s,.026*s),(.008*s,.042*s),(0,.044*s)],flat('#F4F4F2',.002),n=8)
def boot(m,p,yaw,col,sole):
    c0=np.array(p,float);Q=rz(yaw);L=.17;P=[];col_=rgb(col)
    def paint(c,w,h,r):
        grad(c,w,h,col_,1.15,.85);c.rectangle(0,h*.80,w,h*.2);c.set_source_rgb(*rgb(sole));c.fill()
        for i in range(4):c.move_to(w*(.40+.05*i),h*.18);c.line_to(w*(.44+.05*i),h*.45);c.move_to(w*(.60-.05*i),h*.18);c.line_to(w*(.56-.05*i),h*.45)
        c.set_source_rgb(.97,.97,.97);c.set_line_width(.006);c.stroke()
        for u in(.25,.75):c.move_to(w*(u-.05),h*.70);c.line_to(w*(u+.03),h*.35);c.set_line_width(.014);c.set_source_rgb(.97,.97,.97);c.stroke()
    pid=m.patch(.42,.10,paint);n=14
    def ring(sx,sy,oy,z,top=False):
        r=[]
        for i in range(n+1):
            t=2*math.pi*i/n+math.pi/2;y=-math.sin(t+0)*-1;x=math.cos(t);yy=math.sin(t)
            zz=z*(1-.42*max(0,-yy)) if top else z
            r.append(Q@np.array([x*sx*(1-.18*max(0,-yy)),yy*sy+oy,zz])+c0)
        return r
    P=[ring(0,0,0,.0),ring(.034,.082,0,.0),ring(.038,.086,0,.018),ring(.036,.080,.004,.045,True),ring(.027,.050,.022,.072,True),ring(.020,.030,.036,.078,True),ring(.015,.022,.038,.060)]
    m.grid(P,lambda u,v:(u,v),pid)
def locker():
    m=M(400,2048,3);n=4;BW=.66;D=.42;H=1.46;t=.035;W=n*BW+t;x0=-W/2
    side=wood(BIR);sh=wood(BIR2)
    # 台・背板・天板
    m.box((0,0,.04),(W+.02,D-.03,.08),flat('#4B566E'),low=('y+','z-','z+'))
    def backp(c,w,h,r):
        b=rgb(IN);grad(c,w,h,b,.92,1.06)
        for i in range(1,int(w/.11)+1):x=i*w/6;c.rectangle(x-.003,0,.006,h);c.set_source_rgba(*mul(b,.70),.75);c.fill();c.rectangle(x+.003,0,.003,h);c.set_source_rgba(*mul(b,1.25),.6);c.fill()
    for i in range(n+1):m.box((x0+t/2+i*BW,0,.08+(H-.08)/2),(t,D,H-.08),side,low=('y+','z-') if i in(0,n) else('y+','z-','z+'))
    m.box((0,-.01,H+.02),(W+.05,D+.05,.045),side)
    N=['5','10','7','11']
    for i in range(n):
        cx=x0+t/2+(i+.5)*BW;w=BW-t
        m.box((cx,D/2-.02,.08+(H-.08)/2),(w,.02,H-.08),flat(IN),over={'y-':backp},low=('x+','x-','y+','z+','z-'))
        m.box((cx,-D/2+.030,H-.085),(w,.03,.165),flat(NAVY),over={'y-':plate(N[i])},low=('y+','x+','x-'))
        for z in(.095,.40,1.075):m.box((cx,.005,z),(w,D-.05,.028),sh)
        # ハンガーの棒
        m.lathe((cx-w/2,.02,1.02),[(.0095,0),(.0095,w)],flat('#C9CFDA',.002),n=6,k=.5,axis='x')
    X=[x0+t/2+(i+.5)*BW for i in range(n)]
    S=[('#F3F4F6','#43506B',None,True,False),('#5E6B86','#F1F2F4','10',False,False),('#F3F4F6','#E0893B',None,False,True),('#8C96A8','#F5F5F3',None,True,False)]
    for i,q in enumerate(S):
        z=.735;m.cloth((X[i]+[.02,0,-.02,.01][i],-.03,z),.52,.50,shape,shirtp(q[0],q[1],q[2],q[3],q[4]),puff=.055)
        m.lathe((X[i]+[.02,0,-.02,.01][i],-.03,.975),[(.0,0),(.008,.002),(.007,.045),(.0,.055)],flat('#8A93A5',.002),n=6,k=.5)
    F1,F2=.109,.414;U=1.089
    # 上の棚
    m.blob((X[0]-.10,0,U+.035),(.26,.24,.07),towel('#F6F3EC','#6E86B8'),.3);m.blob((X[0]-.10,0,U+.10),(.25,.23,.06),towel('#F1D9A8','#D08B4C'),.3);bottle(m,(X[0]+.17,-.04,U),'#5FB3D9',1.1)
    m.blob((X[1],.0,U+.085),(.44,.25,.17),bagp('#4A5570','#D8DCE4'),.5)
    m.blob((X[2]+.10,0,U+.035),(.26,.24,.07),towel('#DDE7F0','#5F7FA8'),.3);bottle(m,(X[2]-.13,-.05,U),'#F0A04B',1.1);bottle(m,(X[2]-.21,-.02,U),'#5FB3D9',1.1)
    m.blob((X[3]-.08,0,U+.035),(.28,.24,.07),towel('#EFE9DD','#8E9BB5'),.3);m.blob((X[3]-.08,0,U+.10),(.26,.23,.06),towel('#F6F3EC','#C96B5B'),.3);m.blob((X[3]-.08,0,U+.155),(.25,.22,.05),towel('#DDE7F0','#5F7FA8'),.3)
    # 中の棚
    m.blob((X[0]+.02,-.02,F2+.032),(.30,.25,.064),towel('#DDE7F0','#5F7FA8'),.3)
    m.blob((X[2]-.02,-.01,F2+.032),(.28,.25,.064),towel('#F6F3EC','#C96B5B'),.3)
    # 下の段
    boot(m,(X[0]-.10,-.05,F1),8,'#D9544D','#F3F3F0');boot(m,(X[0]+.02,-.05,F1),-4,'#D9544D','#F3F3F0')
    m.blob((X[1],.02,F1+.10),(.46,.26,.20),bagp('#B5794A','#5B3E2B'),.5)
    boot(m,(X[2]-.03,-.05,F1),6,'#3C7FC0','#F3F3F0');boot(m,(X[2]+.09,-.05,F1),-6,'#3C7FC0','#F3F3F0')
    boot(m,(X[3]-.15,-.05,F1),4,'#F2C53D','#3A3F4B');boot(m,(X[3]-.03,-.05,F1),-3,'#F2C53D','#3A3F4B');m.blob((X[3]+.18,.0,F1+.07),(.17,.22,.14),bagp('#5A6D5C','#D9D6C8'),.55)
    m.finish('prop_locker')
def longbench():
    m=M(420,1024,5);W=1.55;H=.313;D=.40;n=4;sw=D/n
    for i in range(n):m.box((0,-D/2+sw*(i+.5),H-.024),(W,sw-.012,.048),wood('#C98F5B'),bev=.010,low=('y+','z-') if i==n-1 else('y+','z-','y-') if i else('y+','z-'))
    s=flat(STEEL)
    for x in(-W/2+.17,W/2-.17):
        m.box((x,0,H-.063),(.055,D-.05,.032),s)
        for y in(-D/2+.055,D/2-.055):m.box((x,y,(H-.075)/2+.012),(.050,.050,H-.095),s,low=('y+','z-','z+'))
        m.box((x,0,.018),(.062,D-.01,.036),s)
    m.box((0,0,.10),(W-.36,.036,.036),s)
    # 置いてあるタオル（右の端。席の人と重ならない）
    m.blob((W/2-.12,.0,H+.026),(.20,.26,.052),towel('#F6F3EC','#6E86B8'),.3)
    m.finish('prop_longbench',ao=.55)
def pitchp(c,w,h,r):
    base=rgb('#FAFBF9');c.set_source_rgb(*base);c.paint()
    m=.05;W,H=w-2*m,h-2*m;c.translate(m,m);ln=rgb('#4C9A6A');c.set_source_rgb(*rgb('#E4F2E6'));c.rectangle(0,0,W,H);c.fill()
    for i in range(0,8,2):c.rectangle(W*i/8,0,W/8,H);c.set_source_rgb(*rgb('#D7ECDB'));c.fill()
    c.set_source_rgb(*ln);c.set_line_width(.009);c.rectangle(0,0,W,H);c.move_to(W/2,0);c.line_to(W/2,H);c.stroke();c.arc(W/2,H/2,H*.15,0,7);c.stroke();c.arc(W/2,H/2,.010,0,7);c.fill()
    for s in(0,1):
        x=lambda a:(a if s==0 else W-a);
        for a,b in((.155,.56),(.055,.27)):c.move_to(x(0),H*(.5-b/2));c.line_to(x(a*W),H*(.5-b/2));c.line_to(x(a*W),H*(.5+b/2));c.line_to(x(0),H*(.5+b/2));c.stroke()
    def arrow(p,col,d=False):
        c.move_to(p[0][0]*W,p[0][1]*H);c.curve_to(*[q for z in p[1:] for q in(z[0]*W,z[1]*H)]);c.set_source_rgb(*rgb(col));c.set_line_width(.013);c.set_line_cap(C.LINE_CAP_ROUND);c.set_dash([.03,.028] if d else []);c.stroke();c.set_dash([])
        a=np.array([(p[3][0]-p[2][0])*W,(p[3][1]-p[2][1])*H]);a/=np.linalg.norm(a);e=np.array([p[3][0]*W,p[3][1]*H])+a*.02;q=np.array([-a[1],a[0]])
        c.move_to(*e);c.line_to(*(e-a*.048+q*.028));c.line_to(*(e-a*.048-q*.028));c.close_path();c.fill()
    arrow([(.37,.72),(.45,.95),(.60,.95),(.70,.78)],'#E8643C');arrow([(.37,.28),(.48,.10),(.62,.10),(.76,.26)],'#E8643C');arrow([(.60,.52),(.68,.50),(.74,.50),(.82,.47)],'#E8643C',True)
    def mag(x,y,col):
        c.arc(x*W+.004,y*H+.006,.027,0,7);c.set_source_rgba(.2,.25,.3,.35);c.fill();c.arc(x*W,y*H,.026,0,7);c.set_source_rgb(*rgb(col));c.fill_preserve();c.set_source_rgb(*mul(rgb(col),.65));c.set_line_width(.005);c.stroke();c.arc(x*W-.008,y*H-.009,.007,0,7);c.set_source_rgba(1,1,1,.8);c.fill()
    for x,y in[(.035,.5),(.17,.18),(.15,.40),(.15,.62),(.17,.84),(.33,.28),(.29,.51),(.33,.72),(.50,.30),(.56,.52),(.50,.72)]:mag(x,y,'#3B74C4')
    for x,y in[(.965,.5),(.83,.20),(.86,.40),(.86,.62),(.83,.82),(.70,.34),(.67,.62),(.70,.90),(.42,.42),(.43,.60),(.66,.13)]:mag(x,y,'#F0B429')
    c.translate(-m,-m);c.rectangle(0,0,w,h);c.set_source_rgba(*rgb('#8A93A5'),1);c.set_line_width(.012);c.stroke()
def board():
    m=M(520,1024,7);W=1.24;H=.80;zb=.58;s=flat('#C3CAD6');dk=flat('#4B566E')
    m.box((0,0,zb+H/2),(W-.03,.026,H-.03),flat('#E8EBEF'),over={'y-':pitchp},low=('y+','x+','x-','z+','z-'),bev=.002)
    for z,h in((zb,.040),(zb+H,.040)):m.box((0,-.004,z),(W+.02,.050,h),s)
    for x in(-W/2,W/2):
        m.box((x,-.004,zb+H/2),(.040,.050,H+.02),s)
        m.box((x,.035,.60),(.040,.036,1.06),dk)
        m.box((x,.02,.075),(.046,.44,.040),dk)
        for y in(-.17,.21):m.lathe((x-.016,y,.030),[(0,0),(.030,0),(.030,.032),(0,.032)],flat('#33394A',.003),n=10,k=.6,axis='x');
    m.box((0,.035,.24),(W-.03,.030,.036),dk)
    # ペン置き
    m.box((0,-.050,zb-.020),(.62,.085,.018),s)
    for x,c in((-.18,'#D9544D'),(-.05,'#3B74C4'),(.08,'#33394A')):m.lathe((x,-.055,zb+.0),[(0,0),(.011,0),(.011,.085),(.007,.10),(0,.10)],flat(c,.002),n=6,k=.7,axis='x')
    m.box((.235,-.052,zb+.008),(.10,.05,.035),flat('#5E6B86'),over={'z+':flat('#F1D9A8')})
    m.finish('prop_tacticboard',ao=.5)
if __name__=="__main__":
    for a in sys.argv[1:]:globals()[a]()
