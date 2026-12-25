# 舞台「クラブ会議室」：今の2Dの会議室の絵をもとにした、大きな窓・作戦ボード・トロフィー棚の部屋
import sys;from props import *
W,H=2048,1152;K=256.
TODS=('day','evening','night')
def bg(tod):
    i_=TODS.index(tod);su=C.ImageSurface(C.FORMAT_RGB24,W,H);c=C.Context(su);c.scale(K,K);r=random.Random(21);Y=lambda y:4.23-y
    pk=lambda *a:rgb(a[i_])
    wall=pk('#F6E9DD','#F3D3B4','#E9D8C6');fr=pk('#8C8F98','#8A7672','#6E7285');s1=pk('#A9D8F2','#F29F5C','#18244A');s2=pk('#E8F6FC','#FCE2AE','#3B4B7E');wd=pk('#B98A5C','#A9744A','#94714F')
    g=C.LinearGradient(0,Y(2.6),0,Y(0));g.add_color_stop_rgb(0,*mul(wall,1.02));g.add_color_stop_rgb(1,*mul(wall,.95));c.set_source(g);c.paint()
    # 窓：床から天井近くまで
    x,w,y0,y1=.35,3.55,.16,2.48;c.save();c.rectangle(x,Y(y1),w,y1-y0);c.clip();g=C.LinearGradient(0,Y(2.3),0,Y(.9));g.add_color_stop_rgb(0,*s1);g.add_color_stop_rgb(1,*s2);c.set_source(g);c.paint()
    if tod=='night':
        for _ in range(40):c.arc(x+r.random()*w,Y(r.uniform(1.4,2.45)),r.uniform(.004,.010),0,7);c.set_source_rgba(1,1,.9,r.uniform(.4,.9));c.fill()
        c.arc(x+.9,Y(2.12),.11,0,7);c.set_source_rgb(1,.96,.80);c.fill()
    if tod=='evening':c.arc(x+2.6,Y(1.42),.20,0,7);c.set_source_rgba(1,.93,.70,.95);c.fill()
    for cx,cy,k in((.95,1.80,.9),(2.25,1.92,.75),(3.1,1.66,.6)):
        for a,b,q in((-.22,0,.09),(-.10,.05,.13),(.05,.04,.12),(.18,0,.09)):c.arc(x+cx+a*k,Y(cy+b*k),q*k,0,7)
        c.set_source_rgba(*mixc(s2,(1,1,1),(.85,.45,.10)[i_]),(.95,.8,.35)[i_]);c.fill()
    # 山・丘
    def hill(base,amp,col,seed,n=6):
        q=random.Random(seed);c.move_to(x,Y(0));P=[(x+w*i/n,base+amp*q.uniform(-.5,1)) for i in range(n+1)];c.line_to(*[P[0][0],Y(P[0][1])])
        for a,b in zip(P,P[1:]):m_=(a[0]+b[0])/2;c.curve_to(m_,Y(a[1]),m_,Y(b[1]),b[0],Y(b[1]))
        c.line_to(x+w,Y(0));c.close_path();c.set_source_rgb(*col);c.fill()
    hill(1.32,.30,pk('#9CC7B4','#B98468','#26345A'),3);hill(1.10,.20,pk('#8FC486','#A77A52','#22304C'),5);hill(.86,.14,pk('#A8D48C','#B8875A','#1F2E44'),9,4)
    tg=pk('#5E9C68','#7A5F44','#17263A')
    for q in range(26):
        a=r.random();tx=x+w*(a if a<.33 or a>.6 else r.choice([.1,.85])+r.uniform(-.1,.1));b=r.uniform(.70,.95);h=r.uniform(.28,.52);k=mul(tg,r.uniform(.85,1.18))
        for j in range(3):yy=b+h*(.12+.27*j);ww=.13*(1-.24*j)*h/.4;c.move_to(tx-ww,Y(yy));c.line_to(tx+ww,Y(yy));c.line_to(tx,Y(yy+h*.42));c.close_path();c.set_source_rgb(*mul(k,1+.05*j));c.fill()
    # ベランダ
    dk=pk('#D9C2A6','#C39A76','#4A4E66');c.rectangle(x,Y(.46),w,.4);c.set_source_rgb(*dk);c.fill()
    for q in range(12):c.move_to(x+w*q/11,Y(.46));c.line_to(x+w*(q/11*1.5-.25),Y(.1));c.set_line_width(.007);c.set_source_rgb(*mul(dk,.8));c.stroke()
    ra=pk('#A6A9B2','#9C8578','#5A6078');c.rectangle(x,Y(.98),w,.040);c.set_source_rgb(*ra);c.fill()
    for q in range(9):c.rectangle(x+w*q/8-.012,Y(.98),.024,.55);c.set_source_rgb(*ra);c.fill()
    c.rectangle(x,Y(.94),w,.48);c.set_source_rgba(1,1,1,(.16,.12,.05)[i_]);c.fill()
    for a in(.05,.40,.74):c.move_to(x+w*a,Y(y0));c.line_to(x+w*(a+.17),Y(y1));c.line_to(x+w*(a+.24),Y(y1));c.line_to(x+w*(a+.07),Y(y0));c.close_path();c.set_source_rgba(1,1,1,(.20,.14,.05)[i_]);c.fill()
    c.restore()
    for q in(0,1/3,2/3,1):c.rectangle(x+w*q-.040,Y(y1),.080,y1-y0);c.set_source_rgb(*fr);c.fill_preserve();c.set_line_width(.007);c.set_source_rgb(*mul(fr,.62));c.stroke()
    for yy,h in((y1+.04,.09),(y0+.04,.08)):c.rectangle(x-.04,Y(yy),w+.08,h);c.set_source_rgb(*fr);c.fill_preserve();c.set_source_rgb(*mul(fr,.62));c.stroke()
    # はばき
    c.rectangle(x+w+.04,Y(.12),5,.12);c.set_source_rgb(*mul(wd,.72));c.fill();c.rectangle(x+w+.04,Y(.125),5,.012);c.set_source_rgb(*mul(wd,1.1));c.fill()
    def sh(a,b,ww,hh):c.rectangle(a+.025,Y(b)+.03,ww,hh);c.set_source_rgba(.35,.22,.2,.16);c.fill()
    # 作戦ボード
    a,b,ww,hh=4.22,1.72,1.30,.82;sh(a,b,ww,hh);c.rectangle(a,Y(b),ww,hh);c.set_source_rgb(*pk('#A9AEB9','#A8948A','#8C90A0'));c.fill_preserve();c.set_line_width(.006);c.set_source_rgb(*mul(fr,.6));c.stroke();c.rectangle(a+.04,Y(b)+.04,ww-.08,hh-.08);c.set_source_rgb(*mixc((1,1,1),wall,.35));c.fill()
    c.save();c.translate(a+.12,Y(b)+.11);PW,PH=ww-.24,hh-.22;c.set_source_rgb(*rgb('#6A7A92'));c.set_line_width(.007);c.rectangle(0,0,PW,PH);c.move_to(PW/2,0);c.line_to(PW/2,PH);c.stroke();c.arc(PW/2,PH/2,.11,0,7);c.stroke()
    for q in(0,1):c.rectangle(0 if q==0 else PW*.87,PH*.22,PW*.13,PH*.56);c.stroke()
    for u,v in((.20,.25),(.22,.70),(.36,.48),(.44,.18),(.40,.82),(.60,.35)):c.arc(PW*u,PH*v,.022,0,7);c.set_source_rgb(*rgb('#D9544D'));c.fill()
    for u,v in((.70,.20),(.72,.55),(.66,.82),(.86,.48)):
        c.set_source_rgb(*rgb('#3E6FB0'));c.set_line_width(.011)
        for t in(-1,1):c.move_to(PW*u-.02,PH*v-.02*t);c.line_to(PW*u+.02,PH*v+.02*t)
        c.stroke()
    c.set_source_rgb(*rgb('#2F3B55'));c.set_line_width(.009)
    for p in(((.22,.25),(.34,.02),(.50,.08),(.62,.28)),((.38,.48),(.50,.60),(.58,.60),(.68,.48)),((.24,.70),(.34,1.0),(.50,.95),(.60,.76))):
        q=[(PW*u,PH*v) for u,v in p];c.move_to(*q[0]);c.curve_to(*q[1],*q[2],*q[3]);c.stroke();dx,dy=q[3][0]-q[2][0],q[3][1]-q[2][1];l=math.hypot(dx,dy);dx,dy=dx/l,dy/l
        c.move_to(q[3][0]+dx*.03,q[3][1]+dy*.03);c.line_to(q[3][0]-dy*.02,q[3][1]+dx*.02);c.line_to(q[3][0]+dy*.02,q[3][1]-dx*.02);c.close_path();c.fill()
    c.restore();c.rectangle(a+.15,Y(b-hh)-.005,ww-.3,.035);c.set_source_rgb(*mul(fr,1.05));c.fill()
    for q,k in enumerate(('#D9544D','#3E6FB0','#33394A')):c.rectangle(a+.35+.14*q,Y(b-hh)-.022,.10,.018);c.set_source_rgb(*rgb(k));c.fill()
    # ペナント（文字なし）
    def pen(px,py,l,h,k1,k2,ang):
        c.save();c.translate(px,Y(py));c.rotate(math.radians(ang));c.move_to(.02,.025);c.line_to(l+.02,h/2+.025);c.line_to(.02,h+.025);c.close_path();c.set_source_rgba(.35,.22,.2,.16);c.fill()
        c.move_to(0,0);c.line_to(l,h/2);c.line_to(0,h);c.close_path();c.set_source_rgb(*rgb(k1));c.fill_preserve();c.set_line_width(.006);c.set_source_rgb(*mul(rgb(k1),.6));c.stroke();c.rectangle(0,-.005,.05,h+.01);c.set_source_rgb(*rgb(k2));c.fill()
        c.arc(l*.30,h/2,h*.20,0,7);c.set_source_rgb(*rgb(k2));c.fill();c.restore()
    pen(5.66,1.93,.44,.20,'#3E6FB0','#F2D27A',-6);pen(6.22,1.95,.44,.19,'#C9554B','#F6EBD8',5);pen(4.26,1.96,.56,.18,'#4F8F68','#F2D27A',3)
    # 額：ユニフォームと集合写真
    def fr_(a,b,ww,hh,f):
        sh(a,b,ww,hh);c.rectangle(a,Y(b),ww,hh);c.set_source_rgb(*mul(wd,.72));c.fill();c.rectangle(a+.035,Y(b)+.035,ww-.07,hh-.07);c.set_source_rgb(*mixc((1,1,1),wall,.45));c.fill();c.save();c.rectangle(a+.035,Y(b)+.035,ww-.07,hh-.07);c.clip();c.translate(a+ww/2,Y(b)+hh/2);f();c.restore()
    def sht():
        for d in(1,):
            c.move_to(-.08,-.20);c.curve_to(-.04,-.16,.04,-.16,.08,-.20);c.line_to(.21,-.11);c.line_to(.165,-.02);c.line_to(.115,-.05);c.line_to(.115,.20);c.line_to(-.115,.20);c.line_to(-.115,-.05);c.line_to(-.165,-.02);c.line_to(-.21,-.11);c.close_path();c.set_source_rgb(*rgb('#3E6FB0'));c.fill_preserve();c.set_line_width(.007);c.set_source_rgb(*rgb('#27446E'));c.stroke()
        c.rectangle(-.112,.02,.224,.05);c.set_source_rgb(*rgb('#F6EBD8'));c.fill()
    fr_(5.66,1.66,.48,.56,sht)
    def team():
        c.rectangle(-.4,.02,.8,.4);c.set_source_rgb(*rgb('#8FC486'));c.fill();c.rectangle(-.4,-.4,.8,.42);c.set_source_rgb(*rgb('#CFE8F2'));c.fill();q=random.Random(4)
        for row,(yy,n) in enumerate(((-.03,7),(.07,6))):
            for k in range(n):
                xx=(k-(n-1)/2)*.080;c.rectangle(xx-.028,yy,.056,.09);c.set_source_rgb(*rgb('#3E6FB0'));c.fill();c.arc(xx,yy-.022,.030,0,7);c.set_source_rgb(*rgb('#FBE0CF'));c.fill();c.arc(xx,yy-.028,.031,math.pi,0);c.set_source_rgb(*rgb(q.choice(['#4A3B36','#7A4E2D','#2B2422','#C9A35A'])));c.fill()
    fr_(6.24,1.64,.62,.40,team)
    # 天井の明かり
    for lx in(1.9,4.9):
        c.rectangle(lx-.006,0,.012,Y(2.62)-.10);c.set_source_rgb(*mul(fr,.6));c.fill();c.move_to(lx-.20,Y(2.52));c.curve_to(lx-.18,Y(2.70),lx+.18,Y(2.70),lx+.20,Y(2.52));c.close_path();c.set_source_rgb(*pk('#E9C46A','#E0A94E','#D9A64E'));c.fill_preserve();c.set_line_width(.007);c.set_source_rgb(*rgb('#8A6430'));c.stroke()
        c.arc(lx,Y(2.52),.07,0,math.pi);c.set_source_rgb(1,.97,.85);c.fill()
        g=C.RadialGradient(lx,Y(2.48),.02,lx,Y(2.48),.7);g.add_color_stop_rgba(0,1,.95,.75,(.18,.35,.55)[i_]);g.add_color_stop_rgba(1,1,.95,.75,0);c.set_source(g);c.paint()
    # 植木（左のすみ）
    px=1.62;c.move_to(px-.15,Y(.36));c.line_to(px+.15,Y(.36));c.line_to(px+.11,Y(0));c.line_to(px-.11,Y(0));c.close_path();c.set_source_rgb(*pk('#F2EFE8','#E6D0BC','#CFC8C0'));c.fill_preserve();c.set_line_width(.010);c.set_source_rgb(*mul(wd,.5));c.stroke()
    gr=pk('#5E9E62','#7F8450','#47705A')
    for q in range(17):
        a=-1.2+2.4*q/16+r.uniform(-.08,.08);l=r.uniform(.42,.78);ex,ey=px+math.sin(a)*l*.62,.36+math.cos(a)*l;nx,ny=math.cos(a)*.065,math.sin(a)*.065;mx,my=(px+ex)/2,(.36+ey)/2+.05
        c.move_to(px,Y(.36));c.curve_to(mx-nx,Y(my+ny),mx-nx,Y(my+ny),ex,Y(ey));c.curve_to(mx+nx,Y(my-ny),mx+nx,Y(my-ny),px,Y(.36));c.set_source_rgb(*mul(gr,r.uniform(.85,1.18)));c.fill_preserve();c.set_line_width(.005);c.set_source_rgb(*mul(gr,.55));c.stroke()
    a=np.frombuffer(su.get_data(),'u1').reshape(H,W,4)[...,2::-1].copy();Image.fromarray(a).save(f'out/bg_boardroom_{tod}.jpg',quality=91,subsampling=0)
def floor():
    S=1024;su=C.ImageSurface(C.FORMAT_RGB24,S,S);c=C.Context(su);c.scale(S/4,S/4);r=random.Random(6);b=rgb('#C9B9AE')
    c.set_source_rgb(*b);c.paint()
    for _ in range(5200):
        x,y=r.random()*4,r.random()*4;l=r.uniform(.02,.06);a=r.uniform(0,3.14);c.move_to(x,y);c.line_to(x+l*math.cos(a),y+l*math.sin(a));c.set_line_width(.008);c.set_source_rgba(*mul(b,r.choice([.93,1.05])),.55);c.stroke()
    a=np.frombuffer(su.get_data(),'u1').reshape(S,S,4)[...,2::-1].copy();Image.fromarray(a).save('out/floor_boardroom.jpg',quality=90,subsampling=0)
def cupp(m,c,s,col='#E3B23C',base='#5A4636'):
    x,y,z=c;g=flat(col,.004);m.box((x,y,z+.02*s),(.10*s,.10*s,.04*s),flat(base,.004),k=.6)
    m.lathe((x,y,z+.04*s),[(0,0),(.035*s,0),(.012*s,.03*s),(.012*s,.06*s),(.05*s,.09*s),(.068*s,.15*s),(.070*s,.19*s),(.058*s,.19*s),(.045*s,.13*s),(0,.11*s)],g,n=14,k=.8)
    for q in(-1,1):
        for a in range(11):
            t=-1.25+2.5*a/10;m.box((x+q*(.066+.030*math.cos(t))*s,y,z+(.175+.036*math.sin(t))*s),(.013*s,.013*s,.013*s),g,k=.4,bev=.002)
def ballp(m,c,R):
    def f(c_,w,h,r):
        c_.set_source_rgb(.98,.98,.97);c_.paint();c_.set_source_rgb(*rgb('#2B2F3D'))
        for i in range(5):
            for v,o in((.30,0),(.68,.5)):
                X,Y=w*((i+o)/5+.05),h*v;c_.new_path()
                for k in range(5):a=k*2*math.pi/5;c_.line_to(X+R*.42*math.cos(a),Y+R*.42*math.sin(a))
                c_.close_path();c_.fill()
        c_.rectangle(0,0,w,h*.09);c_.rectangle(0,h*.93,w,h*.07);c_.fill()
    m.blob(c,(2*R,2*R,2*R),f,e=1.,nu=18,nv=10,k=1.2)
def boardtable():
    m=M(420,1024,31);W_=1.72;D=.70;H_=.50;top=wood('#C98F58');leg=wood('#A8713F')
    m.box((0,0,H_-.028),(W_,D,.056),top,bev=.014,over={'z+':top})
    for s in(-1,1):
        for t in(-1,1):m.box((s*(W_/2-.10),t*(D/2-.09),(H_-.056)/2),(.075,.075,H_-.056),leg,low=('z+','z-'))
    m.box((0,-D/2+.09,H_-.085),(W_-.28,.022,.07),leg,low=('y+','z+','z-'));m.box((0,D/2-.09,H_-.085),(W_-.28,.022,.07),leg,low=('y-','z+','z-'))
    def paper(c,w,h,r):
        c.set_source_rgb(.99,.99,.97);c.paint();c.set_source_rgb(*rgb('#8E9BB5'));c.set_line_width(.005)
        c.rectangle(w*.12,h*.12,w*.76,h*.34);c.stroke()
        for i in range(4):c.move_to(w*.12,h*(.56+.11*i));c.line_to(w*r.uniform(.6,.9),h*(.56+.11*i))
        c.stroke();edge(c,w,h,(.85,.86,.88),.004)
    lo=('z-','y+','x+','x-','y-')
    for x,y,a in((-.52,-.14,-14),(-.44,-.06,7),(.46,-.16,12)):m.box((x,y,H_+.004),(.17,.23,.006),paper,rot=rz(a),bev=.001,low=lo)
    m.box((-.16,-.17,H_+.012),(.20,.15,.022),flat('#3E5C8F'),rot=rz(-10));m.box((.64,.12,H_+.014),(.22,.16,.026),flat('#8A4B42'),rot=rz(18))
    Q=rz(178);m.box((.14,.00,H_+.010),(.32,.22,.018),flat('#C3CAD6'),rot=Q);m.box(tuple(np.array([.14,.00,H_+.110])+Q@np.array([0,.130,0])),(.32,.014,.21),flat('#C3CAD6'),rot=Q@rx(-14),over={'y+':flat('#AEB8C9')},low=('z-',))
    bottle(m,(-.30,.13,H_),'#5FB3D9',1.05);ballp(m,(.40,.10,H_+.075),.075)
    m.lathe((-.66,.12,H_),[(0,0),(.030,0),(.037,.075),(.031,.075),(.028,.055),(0,.055)],flat('#F6F3EC',.004),n=12)
    m.finish('prop_boardtable',ao=.5)
def officechair():
    m=M(700,1024,33);H_=.313;s=flat('#6E7484',.004);dk=flat('#3A4050',.004)
    def cush(c,w,h,r):
        b=rgb('#8A8178');grad(c,w,h,b,1.12,.90)
        for y in(.28,.72):c.rectangle(0,h*y,w,.004);c.set_source_rgba(*mul(b,.66),.8);c.fill()
    m.blob((0,-.01,H_-.035),(.44,.42,.075),cush,.32,nu=20)
    def bend(q):q=q.copy();q[1]-=.75*q[0]**2;return q
    m.blob((0,.21,H_+.24),(.43,.065,.36),cush,.36,nu=20,rot=rx(-8),sag=bend)
    m.box((0,.245,H_+.03),(.06,.03,.22),dk)
    for x in(-1,1):
        m.box((x*.225,.02,H_+.115),(.045,.26,.028),dk,bev=.010);m.box((x*.225,.05,H_+.045),(.026,.04,.12),s)
    m.lathe((0,0,.07),[(0,0),(.030,0),(.026,.09),(.022,.09),(.022,H_-.13),(0,H_-.13)],s,n=10)
    for k in range(5):
        a=k*72+18;R_=rz(a);m.box(tuple(R_@np.array([.115,0,.062])),(.21,.040,.026),dk,rot=R_@np.array([[math.cos(.10),0,math.sin(.10)],[0,1,0],[-math.sin(.10),0,math.cos(.10)]]))
        p=R_@np.array([.205,0,.024]);m.blob(tuple(p),(.045,.045,.048),dk,.8,nu=10,nv=6)
    m.finish('prop_officechair',ao=.5)
def cabinet():
    m=M(520,1024,35);w_=wood('#B98A5C');W_=1.30;D=.34;H_=.56
    def door(c,w,h,r):
        wood('#C4966A')(c,w,h,r);b=rgb('#8A5E38');n=3
        for i in range(n):
            c.rectangle(w*(i+.06)/n,h*.10,w*.88/n,h*.80);c.set_line_width(.008);c.set_source_rgb(*b);c.stroke();c.rectangle(w*(i+(.84 if i!=1 else .10))/n,h*.42,.018,.09);c.set_source_rgb(*rgb('#E9C46A'));c.fill()
    m.box((0,0,H_/2+.02),(W_,D,H_-.04),w_,over={'y-':door},low=('y+','z-','z+'));m.box((0,0,H_+.012),(W_+.05,D+.04,.034),w_,over={'z+':w_});m.box((0,.01,.02),(W_-.06,D-.05,.04),flat('#6B4A30'))
    z=H_+.030;cupp(m,(-.02,.02,z),1.35);cupp(m,(.34,.0,z),1.05,'#C9CED8');cupp(m,(-.36,.03,z),1.0,'#C98A52')
    ballp(m,(.55,-.02,z+.070),.070);m.box((-.57,.04,z+.085),(.13,.018,.17),wood('#8A5E38'),rot=rx(-10),over={'y-':flat('#E9C46A')})
    m.finish('prop_trophycabinet',ao=.5)
def csv_():
    S='クラブ会議室';R=[l for l in open('out/TheaterSets_meeting.csv',encoding='utf-8-sig').read().split('\n') if l.startswith('会議室') and ',prop,' not in l]
    R=[l.replace('会議室',S,1).replace('floor_meeting','floor_boardroom').replace('bg_meeting','bg_boardroom').replace('モニター','作戦ボード') for l in R]
    P=['長机,0.66,0,-0.10,0,1,prop_boardtable','いす左,1.76,0,-0.12,-72,1,prop_officechair','いす右,-0.44,0,-0.12,72,1,prop_officechair','いす奥1,1.20,0,-0.72,10,1,prop_officechair','いす奥2,0.66,0,-0.76,0,1,prop_officechair','いす奥3,0.12,0,-0.72,-10,1,prop_officechair','トロフィー棚,-1.78,0,-1.20,4,0.88,prop_trophycabinet']
    out=[]
    for l in R:
        f=l.split(',')
        if f[1] in('seat','seat_front') :f[3]=str({'長机/1':1.74,'長机/2':-.42}[f[2]]) if len(f)>3 else f[3]
        if f[1]=='spot' and f[2]=='作戦ボード':f[3]='-1.05';f[5]='0.1'
        out.append(','.join(f))
    k=[i for i,l in enumerate(out) if ',spot,' in l][0];out[k:k]=[f'{S},prop,{p},,' for p in P]
    open('out/TheaterSets_board.csv','w',encoding='utf-8-sig').write('set,type,name,x,y,z,yaw,scale,asset,scale_y,scale_z\n'+'\n'.join(out)+'\n')
if __name__=='__main__':
    for t in TODS:bg(t)
    floor();boardtable();officechair();cabinet();csv_()
