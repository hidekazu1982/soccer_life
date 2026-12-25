import sys;from props import *
J='Noto Sans CJK JP Black'
def ball(c,x,y,R,ink='#1B2850'):
    c.new_sub_path();c.arc(x,y,R,0,7);c.set_source_rgb(1,1,1);c.fill_preserve();c.set_source_rgb(*rgb(ink));c.set_line_width(R*.09);c.stroke();c.save();c.new_sub_path();c.arc(x,y,R,0,7);c.clip()
    def pen(px,py,r,a0):
        for i in range(5):a=a0+i*2*math.pi/5;(c.move_to if i==0 else c.line_to)(px+r*math.cos(a),py+r*math.sin(a))
        c.close_path();c.set_source_rgb(*rgb(ink));c.fill()
    pen(x,y,R*.36,-math.pi/2)
    for i in range(5):a=-math.pi/2+i*2*math.pi/5;pen(x+R*.98*math.cos(a),y+R*.98*math.sin(a),R*.36,a+math.pi);c.move_to(x+.36*R*math.cos(a),y+.36*R*math.sin(a));c.line_to(x+.7*R*math.cos(a),y+.7*R*math.sin(a));c.set_line_width(R*.07);c.stroke()
    c.restore()
def T(c,s,x,y,size,col,f=J,al=.5,sk=0):
    c.save();c.translate(x,y);
    if sk:c.transform(C.Matrix(1,0,-sk,1,0,0))
    text(c,s,0,0,size,rgb(col),f,al=al);c.restore()
def t_sl(c,w,h):
    ball(c,w*.19,h*.5,h*.25);T(c,'SL',w*.62,h*.32,h*.31,'#F6C945','Poppins',sk=.18);T(c,'SPORTS',w*.62,h*.67,h*.27,'#FFFFFF','Poppins',sk=.18)
def t_life(c,w,h):
    ball(c,w*.17,h*.5,h*.24);T(c,'SOCCER',w*.62,h*.34,h*.27,'#1B2850','Poppins',sk=.18);T(c,'LIFE',w*.62,h*.66,h*.27,'#3F9B58','Poppins',sk=.18)
def t_live(c,w,h):
    T(c,'MATCH DAY',w*.5,h*.33,h*.25,'#1B2850','Poppins',sk=.18);rrect(c,w*.27,h*.50,w*.46,h*.32,h*.07);c.set_source_rgb(*rgb('#1B2850'));c.fill();T(c,'LIVE',w*.5,h*.66,h*.25,'#F6C945','Poppins',sk=.18)
def t_truck(c,w,h):
    x,y=w*.5,h*.33;c.set_source_rgb(*rgb('#D8432F'));rrect(c,x-w*.17,y-h*.17,w*.21,h*.29,h*.03);c.fill();rrect(c,x+w*.05,y-h*.09,w*.11,h*.21,h*.05);c.fill();c.set_source_rgb(1,1,1);rrect(c,x+w*.09,y-h*.05,w*.05,h*.08,h*.02);c.fill()
    for a in(-.10,.10):c.new_sub_path();c.arc(x+w*a,y+h*.14,h*.065,0,7);c.set_source_rgb(*rgb('#2A2F3C'));c.fill();c.new_sub_path();c.arc(x+w*a,y+h*.14,h*.028,0,7);c.set_source_rgb(1,1,1);c.fill()
    T(c,'ドスコイ運送',w*.5,h*.74,h*.22,'#D8432F')
def t_bread(c,w,h):
    x,y=w*.5,h*.32;c.set_source_rgb(*rgb('#FFF3DC'))
    for a in(-.09,0,.09):c.new_sub_path();c.arc(x+w*a,y-h*.03,h*.15,0,7);c.fill()
    rrect(c,x-w*.155,y-h*.02,w*.31,h*.18,h*.05);c.fill()
    for a in(-.05,.05):c.new_sub_path();c.arc(x+w*a,y+h*.03,h*.022,0,7);c.set_source_rgb(*rgb('#8A4B1E'));c.fill()
    c.new_sub_path();c.arc(x,y+h*.045,h*.045,.2,math.pi-.2);c.set_line_width(h*.022);c.stroke();T(c,'モグモグ製パン',w*.5,h*.74,h*.20,'#FFFFFF')
def t_bank(c,w,h):
    x,y=w*.5,h*.33;c.set_line_width(h*.03)
    for i,k in enumerate((.10,.17,.24)):rrect(c,x-w*.13+i*w*.092,y+h*.15-h*k*1.25,w*.075,h*k*1.25,h*.02);c.set_source_rgb(*rgb(('#8FD0B4','#4FB08A','#1F7F62')[i]));c.fill()
    T(c,'コツコツ銀行',w*.5,h*.74,h*.22,'#1F7F62')
def t_milk(c,w,h):
    x,y=w*.5,h*.32;c.move_to(x-w*.06,y-h*.18);c.line_to(x+w*.06,y-h*.18);c.line_to(x+w*.06,y-h*.12);c.curve_to(x+w*.10,y-h*.05,x+w*.10,y-h*.02,x+w*.10,y+h*.17);c.line_to(x-w*.10,y+h*.17);c.curve_to(x-w*.10,y-h*.02,x-w*.10,y-h*.05,x-w*.06,y-h*.12);c.close_path();c.set_source_rgb(1,1,1);c.fill()
    for a,b,r_ in((-.05,.04,.045),(.045,.09,.05),(.02,-.04,.03)):c.new_sub_path();c.arc(x+w*a,y+h*b,h*r_*1.2,0,7);c.set_source_rgb(*rgb('#2E5EA8'));c.fill()
    T(c,'ゴクゴク牧場',w*.5,h*.74,h*.22,'#FFFFFF')
TL=[('#2F5BC0',t_sl),('#FFFFFF',t_truck),('#E0893B',t_bread),('#FFFFFF',t_life),('#FFFFFF',t_bank),('#F6C945',t_live),('#5AAEDD',t_milk)]
def board():
    W,H=1920,1080;su=C.ImageSurface(C.FORMAT_RGB24,W,H);c=C.Context(su)
    g=C.LinearGradient(0,0,W,H);g.add_color_stop_rgb(0,*rgb('#22356F'));g.add_color_stop_rgb(.5,*rgb('#1A2858'));g.add_color_stop_rgb(1,*rgb('#141E45'));c.set_source(g);c.paint()
    for i in range(-6,30):c.move_to(i*90,H);c.line_to(i*90+520,0);c.set_line_width(22);c.set_source_rgba(.45,.58,1,.055);c.stroke()
    w,h,gx,gy=262,142,26,24;y=-52;j=0
    while y<H:
        x=-150-(j%2)*(w+gx)/2;i=0
        while x<W:
            k=(i+j*3)%7;col,f=TL[k];rrect(c,x+3,y+5,w,h,12);c.set_source_rgba(0,0,.08,.30);c.fill();rrect(c,x,y,w,h,12);b=rgb(col);q=C.LinearGradient(0,y,0,y+h);q.add_color_stop_rgb(0,*mul(b,1.03));q.add_color_stop_rgb(1,*mul(b,.94));c.set_source(q);c.fill();c.save();c.translate(x,y);f(c,w,h);c.restore();x+=w+gx;i+=1
        y+=h+gy;j+=1
    # 照明のむら（真ん中が明るく、はしが少し暗い）
    q=C.RadialGradient(W*.5,H*.40,200,W*.5,H*.45,1250);q.add_color_stop_rgba(0,1,1,1,.07);q.add_color_stop_rgba(.45,1,1,1,0);q.add_color_stop_rgba(1,0,0,.10,.42);c.set_source(q);c.paint()
    a=np.frombuffer(su.get_data(),'u1').reshape(H,W,4)[...,2::-1].copy();im=Image.fromarray(a);im.save('out/bg_interview.jpg',quality=92,subsampling=0);im.save('out/bg_interview.png')
def floor():
    from bg3 import save
def mic():
    # 左下からのびるマイクと手（そでは黒いスーツ）。先（スポンジ）が原点の上
    m=M(900,512,41);ax=np.array([-.50,-.12,-.86]);ax/=np.linalg.norm(ax);z=-ax;x=np.cross((0,1,0),z);x/=np.linalg.norm(x);y=np.cross(z,x);Q=np.stack([x,y,z],1)
    def foam(c,w,h,r):
        b=rgb('#3A3F4D');c.set_source_rgb(*b);c.paint()
        for _ in range(500):c.new_sub_path();c.arc(r.random()*w,r.random()*h,.004,0,7);c.set_source_rgba(*mul(b,r.choice([.75,1.3])),.6);c.fill()
    def lat(p,paint,n=16,k=1.):
        n0=len(m.V);m.lathe((0,0,0),p,paint,n=n,k=k)
        for i in range(n0,len(m.V)):m.V[i]=tuple(Q@np.array(m.V[i]))
        for i,f in enumerate(m.F):
            if f[0][0]>=n0:m.F[i]=(f[0],f[1],f[2],[tuple(Q@np.array(v)) for v in f[3]])
    lat([(0,0),(.040,0),(.058,.022),(.066,.055),(.062,.090),(.044,.116),(.020,.128),(0,.130)],foam)
    lat([(0,-.050),(.040,-.050),(.045,-.046),(.045,.004),(.040,.008),(0,.008)],lambda c,w,h,r:(c.set_source_rgb(*rgb('#22356F')),c.paint(),c.rectangle(0,h*.42,w,h*.16),c.set_source_rgb(*rgb('#F6C945')),c.fill()))
    lat([(0,-.34),(.020,-.34),(.023,-.30),(.027,-.05),(0,-.045)],flat('#23262F',.002),n=12)
    sk=flat('#F9D9C0',.001);P=lambda a,b,c_:tuple(Q@np.array([a,b,c_]))
    m.blob(P(-.012,.022,-.215),(.105,.095,.110),sk,.75,rot=Q)
    for i in range(3):m.blob(P(.010,-.034,-.178-.034*i),(.080,.040,.036),sk,.8,nu=12,nv=6,rot=Q)
    m.blob(P(-.040,-.022,-.150),(.034,.044,.070),sk,.8,nu=12,nv=6,rot=Q)
    # 手首とそで（左下へ）
    d=np.array([-.80,.02,-.60]);d/=np.linalg.norm(d);zz=-d;xx=np.cross((0,1,0),zz);xx/=np.linalg.norm(xx);R2=np.stack([xx,np.cross(zz,xx),zz],1);o=Q@np.array([-.02,.02,-.225])
    def tube(p,paint):
        n0=len(m.V);m.lathe((0,0,0),p,paint,n=14)
        for i in range(n0,len(m.V)):m.V[i]=tuple(R2@np.array(m.V[i])+o)
        for i,f in enumerate(m.F):
            if f[0][0]>=n0:m.F[i]=(f[0],f[1],f[2],[tuple(R2@np.array(v)) for v in f[3]])
    tube([(0,-.14),(.036,-.14),(.040,-.02),(0,.0)],sk);tube([(0,-.17),(.052,-.17),(.052,-.115),(.047,-.105),(0,-.105)],flat('#F7F8FA',.002));tube([(0,-.95),(.092,-.95),(.062,-.145),(.056,-.135),(0,-.135)],flat('#343B52',.003))
    m.finish('prop_mic',ao=.35)
board();mic()
