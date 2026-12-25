from mk import *
W,H=2048,1152;K=256.
def bg(tod):
    su=C.ImageSurface(C.FORMAT_RGB24,W,H);c=C.Context(su);c.scale(K,K);r=random.Random(8);Y=lambda y:4.23-y
    wall,s1,s2,t,fr=map(rgb,dict(day=('#F4EFE6','#BFE3F5','#EAF6FB','#7FB07A','#E9EBEF'),evening=('#F6DEC4','#F4A65E','#FBDDA6','#8A6A4E','#E3CDBB'),night=('#EFE2CD','#1F2B4F','#3A4A7A','#1B2A3E','#D8D3CC'))[tod])
    wd=mixc(rgb('#B98A5C'),dict(day=(1,1,1),evening=(.8,.42,.25),night=(.55,.42,.35))[tod],dict(day=0,evening=.18,night=.16)[tod])
    g=C.LinearGradient(0,Y(2.4),0,Y(.6));g.add_color_stop_rgb(0,*mul(wall,1.02));g.add_color_stop_rgb(1,*mul(wall,.95));c.set_source(g);c.paint()
    for i in range(1,8):c.rectangle(i*1.0+.62,0,.006,5);c.set_source_rgba(*mul(wall,.82),.5);c.fill()
    # 腰の板
    x=0
    while x<8:
        k=r.uniform(.96,1.05);c.rectangle(x,Y(.66),.25,.70);c.set_source_rgb(*mul(wd,k));c.fill()
        for _ in range(6):
            a,b=x+r.uniform(.03,.22),r.uniform(.05,.5);l=r.uniform(.08,.25);c.move_to(a,Y(b));c.curve_to(a+.008,Y(b+l*.3),a-.008,Y(b+l*.6),a,Y(b+l));c.set_line_width(r.choice([.004,.007]));c.set_source_rgba(*mul(wd,.80),.6);c.stroke()
        c.rectangle(x,Y(.66),.010,.70);c.set_source_rgb(*mul(wd,.66));c.fill();c.rectangle(x+.010,Y(.66),.006,.70);c.set_source_rgb(*mul(wd,1.16));c.fill();x+=.25
    c.rectangle(0,Y(.71),8,.06);c.set_source_rgb(*mul(wd,1.18));c.fill();c.rectangle(0,Y(.655),8,.012);c.set_source_rgb(*mul(wd,.58));c.fill()
    c.rectangle(0,Y(.09),8,.5);c.set_source_rgb(*mul(wd,.52));c.fill()
    # 大きな窓とブラインド
    x,w,y0,y1=1.0,3.45,.92,2.5;c.save();c.rectangle(x,Y(y1),w,y1-y0);c.clip();g=C.LinearGradient(0,Y(2.0),0,Y(y0));g.add_color_stop_rgb(0,*s1);g.add_color_stop_rgb(1,*s2);c.set_source(g);c.paint()
    for q in range(7):
        cx,cy=x+r.random()*w,y0+.30+r.random()*.35
        for k in range(5):c.arc(cx+k*.08-.16,cy,.05+.03*(2-abs(k-2)),0,7)
        c.set_source_rgba(*mixc(s2,(1,1,1),.6 if tod!='night' else .08),.6);c.fill()
    for q in range(34):c.arc(x+w*q/33,Y(y0)-.02,.13+.10*r.random(),0,7);c.set_source_rgb(*mul(t,r.uniform(.88,1.12)));c.fill()
    if tod=='night':
        for q in range(16):c.arc(x+r.random()*w,Y(y0+r.uniform(.08,.25)),.010,0,7);c.set_source_rgba(1,.85,.5,.9);c.fill()
    for a in(.12,.55):c.move_to(x+w*a,Y(y0));c.line_to(x+w*(a+.12),Y(y1));c.line_to(x+w*(a+.17),Y(y1));c.line_to(x+w*(a+.05),Y(y0));c.close_path();c.set_source_rgba(1,1,1,.14);c.fill()
    y=y1
    while y>1.56:c.rectangle(x,Y(y),w,.040);c.set_source_rgb(*mul(fr,1.03));c.fill();c.rectangle(x,Y(y)+.040,w,.010);c.set_source_rgb(*mul(fr,.70));c.fill();y-=.055
    c.rectangle(x,Y(y),w,.035);c.set_source_rgb(*mul(fr,.90));c.fill();c.restore()
    for q in(0,1/3,2/3,1):c.rectangle(x+w*q-.030,Y(y1),.060,y1-y0);c.set_source_rgb(*mul(fr,.97));c.fill_preserve();c.set_line_width(.007);c.set_source_rgb(*mul(fr,.66));c.stroke()
    c.rectangle(x-.08,Y(y0)-.03,w+.16,.075);c.set_source_rgb(*mul(fr,1.0));c.fill_preserve();c.set_source_rgb(*mul(fr,.62));c.stroke()
    # 額（優勝旗の絵）と時計
    def frame(x,y,w,h,f):
        c.rectangle(x+.02,Y(y)+.025,w,h);c.set_source_rgba(.25,.2,.25,.20);c.fill();c.rectangle(x,Y(y),w,h);c.set_source_rgb(*mul(wd,.80));c.fill();c.rectangle(x+.035,Y(y)+.035,w-.07,h-.07);c.set_source_rgb(*mixc((1,1,1),wall,.4));c.fill();c.save();c.translate(x+w/2,Y(y)+h/2);f();c.restore()
    def cup():
        c.set_source_rgb(*rgb('#D9A93A'));c.move_to(-.09,-.13);c.line_to(.09,-.13);c.curve_to(.09,.02,.04,.05,.018,.06);c.line_to(.018,.10);c.line_to(.06,.13);c.line_to(-.06,.13);c.line_to(-.018,.10);c.line_to(-.018,.06);c.curve_to(-.04,.05,-.09,.02,-.09,-.13);c.fill()
        c.set_line_width(.016)
        for s in(-1,1):c.new_sub_path();c.arc(s*.095,-.07,.04,0,7)
        c.stroke();c.rectangle(-.055,-.11,.018,.10);c.set_source_rgba(1,1,1,.6);c.fill()
    frame(6.38,1.64,.40,.48,cup)
    # 植木（右のすみ）
    px,py=6.48,.0;c.move_to(px-.13,Y(.30));c.line_to(px+.13,Y(.30));c.line_to(px+.10,Y(-.02));c.line_to(px-.10,Y(-.02));c.close_path();c.set_source_rgb(*rgb('#F2EFE8' if tod=='day' else '#E6D0BC' if tod=='evening' else '#DDD5C8'));c.fill_preserve();c.set_line_width(.010);c.set_source_rgb(*mul(wd,.5));c.stroke()
    gr=mixc(rgb('#5E9E62'),(.7,.4,.25) if tod=='evening' else (.2,.25,.35),0 if tod=='day' else .25)
    for k in range(15):
        a=-1.25+2.5*k/14+r.uniform(-.08,.08);l=r.uniform(.38,.62);ex,ey=px+math.sin(a)*l*.75,.30+math.cos(a)*l;nx,ny=math.cos(a)*.055,math.sin(a)*.055;mx,my=(px+ex)/2,(.30+ey)/2+.05
        c.move_to(px,Y(.30));c.curve_to(mx-nx,Y(my+ny),mx-nx,Y(my+ny),ex,Y(ey));c.curve_to(mx+nx,Y(my-ny),mx+nx,Y(my-ny),px,Y(.30));c.set_source_rgb(*mul(gr,r.uniform(.85,1.18)));c.fill_preserve();c.set_line_width(.005);c.set_source_rgb(*mul(gr,.55));c.stroke()
    a=np.frombuffer(su.get_data(),'u1').reshape(H,W,4)[...,2::-1].copy();Image.fromarray(a).save(f'out/bg_meeting_{tod}.jpg',quality=90,subsampling=0)
def floor():
    S=1024;su=C.ImageSurface(C.FORMAT_RGB24,S,S);c=C.Context(su);c.scale(S/4,S/4);r=random.Random(5);b=rgb('#8FA0A8')
    for i in range(4):
        for j in range(4):
            c.save();c.rectangle(i,j,1,1);c.clip();c.set_source_rgb(*mul(b,(1.03 if (i+j)%2 else .97)*r.uniform(.99,1.01)));c.paint()
            for _ in range(150):
                x,y,l=i+r.random(),j+r.random(),r.uniform(.03,.09);d=(l,0) if (i+j)%2 else (0,l);c.move_to(x,y);c.line_to(x+d[0],y+d[1]);c.set_line_width(.007);c.set_source_rgba(*mul(b,r.choice([.90,1.10])),.40);c.stroke()
            c.restore()
            c.rectangle(i,j,1,1);c.set_line_width(.007);c.set_source_rgba(*mul(b,.84),.7);c.stroke()
    a=np.frombuffer(su.get_data(),'u1').reshape(S,S,4)[...,2::-1].copy();Image.fromarray(a).save('out/floor_meeting.jpg',quality=90,subsampling=0)
for t in('day','evening','night'):bg(t)
floor()
