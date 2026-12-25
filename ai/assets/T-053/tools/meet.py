import sys;from props import *
def meettable():
    m=M(480,1024,11);W=1.36;D=.62;H=.50;top=wood('#E3C79B')
    m.box((0,0,H-.022),(W,D,.044),top,bev=.012,over={'z+':top})
    for s in(-1,1):
        m.box((s*(W/2-.20),0,.255),(.05,D-.16,.43),flat('#5B6478'),low=('y+','z-','z+'));m.box((s*(W/2-.20),0,.02),(.10,D-.06,.04),flat('#4B566E'),low=('y+','z-'))
    m.box((0,.05,.32),(W-.42,.024,.24),wood('#CFA06C'),low=('y+','z-','z+'))
    def paper(kind):
        def f(c,w,h,r):
            c.set_source_rgb(.99,.99,.97);c.paint();c.set_source_rgb(*rgb('#8E9BB5'));c.set_line_width(.005)
            if kind:
                for i in range(6):c.move_to(w*.12,h*(.2+.12*i));c.line_to(w*r.uniform(.6,.9),h*(.2+.12*i))
                c.stroke()
            else:
                c.rectangle(w*.1,h*.12,w*.8,h*.45);c.move_to(w*.5,h*.12);c.line_to(w*.5,h*.57);c.stroke()
                for i,v in enumerate((.2,.3,.16,.26)):c.rectangle(w*(.14+.19*i),h*.92-h*v,w*.12,h*v);c.set_source_rgb(*rgb(('#5F7FA8','#E0893B')[i%2]));c.fill()
            edge(c,w,h,(.85,.86,.88),.004)
        return f
    for x,y,a,k in((-.40,-.10,-8,1),(-.36,-.05,6,0),(.40,-.12,10,0)):m.box((x,y,H+.005+.004*k),(.17,.23,.006),paper(k),rot=rz(a),bev=.001,low=('z-','y+','x+','x-','y-'))
    # ノートパソコン（画面は左の席の人の方）
    Q=rz(200)
    m.box((.04,.03,H+.010),(.30,.21,.018),flat('#C3CAD6'),rot=Q)
    m.box(tuple(np.array([.04,.03,H+.105])+Q@np.array([0,.125,0])),(.30,.014,.20),flat('#C3CAD6'),rot=Q@rx(-14),over={'y+':flat('#AEB8C9')},low=('z-',))
    for x,y,c_ in((-.20,.14,'#F6F3EC'),(.56,.10,'#D9544D')):
        m.lathe((x,y,H),[(0,0),(.030,0),(.037,.075),(.031,.075),(.028,.055),(0,.055)],flat(c_,.004),n=12)
    bottle(m,(.30,.16,H),'#5FB3D9',1.05)
    m.finish('prop_meettable',ao=.5)
def meetchair():
    m=M(700,1024,13);H=.313;S='#5C6E92';s=flat('#C3CAD6',.004)
    def cush(col):
        b=rgb(col)
        def f(c,w,h,r):
            grad(c,w,h,b,1.12,.90)
            for y in(.30,.70):c.rectangle(0,h*y,w,.004);c.set_source_rgba(*mul(b,.66),.8);c.fill()
        return f
    m.blob((0,-.01,H-.032),(.44,.42,.064),cush(S),.28,nu=20);
    def bend(q):q=q.copy();q[1]+=.35*q[0]**2*-1.6;return q
    m.blob((0,.20,H+.255),(.42,.055,.33),cush(S),.30,nu=20,rot=rx(-8),sag=bend)
    for x in(-1,1):
        m.box((x*.185,-.16,(H-.05)/2),(.028,.028,H-.05),s,low=('z+','z-'));m.box((x*.185,.17,(H+.12)/2),(.028,.028,H+.12),s,low=('z-',))
        m.box((x*.185,0,.10),(.018,.32,.018),s,low=('y+','y-','z-'))
        for y in(-.16,.17):m.box((x*.185,y,.010),(.036,.036,.020),flat('#33394A',.003),low=('z+','z-'))
    m.box((0,.17,.17),(.36,.018,.018),s)
    m.finish('prop_meetchair',ao=.5)
def screen(c,w,h,r):
    c.set_source_rgb(*rgb('#1E2A44'));c.paint();J='Noto Sans CJK JP'
    c.rectangle(0,0,w,h*.13);c.set_source_rgb(*rgb('#2F416A'));c.fill();text(c,'次の試合の分析',.05,h*.065,.052,(.97,.97,.98),J,al=0)
    # 左：コートと熱の色
    x0,y0,W,H=.05,h*.19,w*.55,h*.73;c.save();c.rectangle(x0,y0,W,H);c.clip();c.set_source_rgb(*rgb('#2E7D5B'));c.paint()
    for i in range(0,8,2):c.rectangle(x0+W*i/8,y0,W/8,H);c.set_source_rgba(1,1,1,.06);c.fill()
    for x,y,k,co in((.68,.25,.20,'#F2C53D'),(.72,.24,.11,'#E8643C'),(.45,.55,.20,'#F2C53D'),(.74,.76,.16,'#F2C53D'),(.42,.58,.09,'#E8643C'),(.22,.40,.13,'#B8D95B')):
        g=C.RadialGradient(x0+x*W,y0+y*H,0,x0+x*W,y0+y*H,k);z=rgb(co);g.add_color_stop_rgba(0,*z,.90);g.add_color_stop_rgba(.5,*z,.55);g.add_color_stop_rgba(1,*z,0);c.set_source(g);c.paint()
    c.restore();c.set_source_rgba(1,1,1,.9);c.set_line_width(.006);c.rectangle(x0,y0,W,H);c.move_to(x0+W/2,y0);c.line_to(x0+W/2,y0+H);c.stroke();c.arc(x0+W/2,y0+H/2,H*.15,0,7);c.stroke()
    for s in(0,1):c.rectangle(x0+(0 if s==0 else W*.845),y0+H*.22,W*.155,H*.56);c.stroke()
    # 右：支配率と棒
    cx,cy,R=w*.80,h*.37,h*.135;c.set_line_width(.036)
    c.arc(cx,cy,R,0,7);c.set_source_rgb(*rgb('#4A5B85'));c.stroke();c.arc(cx,cy,R,-math.pi/2,-math.pi/2+2*math.pi*.58);c.set_source_rgb(*rgb('#5FC3E8'));c.stroke();text(c,'58%',cx,cy,.066,(.97,.97,.98))
    for i,(n,a) in enumerate((('パス',.82),('走力',.66),('守備',.74))):
        y=h*(.63+.115*i);text(c,n,w*.655,y,.042,(.88,.91,.97),J,al=0);c.rectangle(w*.745,y-.014,w*.205,.028);c.set_source_rgb(*rgb('#4A5B85'));c.fill();c.rectangle(w*.745,y-.014,w*.205*a,.028);c.set_source_rgb(*rgb(('#F2C53D','#5FC3E8','#7ED09A')[i]));c.fill()
    c.move_to(w*.70,h);c.line_to(w*.86,0);c.line_to(w*.95,0);c.line_to(w*.79,h);c.close_path();c.set_source_rgba(1,1,1,.045);c.fill()
def monitor():
    m=M(560,1024,17);W=1.24;H=.74;zb=.64;dk=flat('#2C3344',.005);s=flat('#5B6478')
    m.box((0,0,zb+H/2),(W,.050,H),dk,bev=.012);m.box((0,-.027,zb+H/2+.004),(W-.06,.006,H-.07),dk,over={'y-':screen},low=('y+','x+','x-','z+','z-'),bev=.001)
    m.box((0,.045,zb+H/2),(.44,.05,.34),dk,low=('y-','y+','z-'))
    for x in(-.17,.17):m.box((x,.06,.62),(.055,.045,1.12),s)
    m.box((0,.02,.40),(.62,.30,.026),s,low=('y+',))
    m.box((-.10,.0,.440),(.26,.20,.050),flat('#33394A'));m.box((.17,-.02,.422),(.13,.05,.016),flat('#C3CAD6',.003))
    for x in(-.32,.32):
        m.box((x,.02,.075),(.05,.48,.045),s)
        for y in(-.19,.23):m.lathe((x-.016,y,.030),[(0,0),(.030,0),(.030,.032),(0,.032)],flat('#33394A',.003),n=10,k=.6,axis='x')
    m.box((0,.06,.085),(.62,.05,.045),s)
    m.finish('prop_monitor',ao=.45)
if __name__=='__main__':
    for a in sys.argv[1:]:globals()[a]()
