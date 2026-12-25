from mk import *
W,H=2048,1152;K=256.
def bg(tod):
    su=C.ImageSurface(C.FORMAT_RGB24,W,H);c=C.Context(su);c.scale(K,K);r=random.Random(4)
    pal=dict(day=('#F1ECE2','#8E9DB8','#BFE3F5','#EAF6FB'),evening=('#F3DCC2','#A08C99','#F4A65E','#FBDDA6'),night=('#EBDFCB','#7F88A2','#1F2B4F','#3A4A7A'))[tod]
    wall,low,s1,s2=map(rgb,pal);Y=lambda y:4.23-y
    g=C.LinearGradient(0,Y(2.6),0,Y(.6));g.add_color_stop_rgb(0,*mul(wall,1.02));g.add_color_stop_rgb(1,*mul(wall,.94));c.set_source(g);c.paint()
    # 壁のブロックのうすい目地
    c.set_line_width(.006);c.set_source_rgba(*mul(wall,.80),.55);j=0;y=.80
    while y<2.75:
        c.move_to(0,Y(y));c.line_to(8,Y(y));x=(.25 if j%2 else 0)
        while x<8:c.move_to(x,Y(y));c.line_to(x,Y(y+.24));x+=.5
        y+=.24;j+=1
    c.stroke()
    for _ in range(46):
        x,y=r.randrange(16)*.5+(.25 if (yy:=r.randrange(8))%2 else 0),.80+.24*yy;c.rectangle(x+.01,Y(y+.24)+.01,.48,.22);c.set_source_rgba(*(mul(wall,1.06) if r.random()<.5 else mul(wall,.90)),.22);c.fill()
    # 腰壁
    c.rectangle(0,Y(.78),8,1.2);g=C.LinearGradient(0,Y(.78),0,Y(0));g.add_color_stop_rgb(0,*mul(low,1.05));g.add_color_stop_rgb(1,*mul(low,.86));c.set_source(g);c.fill()
    c.rectangle(0,Y(.82),8,.05);c.set_source_rgb(*mixc(low,(1,1,1),.38));c.fill();c.rectangle(0,Y(.77),8,.012);c.set_source_rgb(*mul(low,.62));c.fill()
    c.rectangle(0,Y(.10),8,.45);c.set_source_rgb(*mul(low,.52));c.fill();c.rectangle(0,Y(.10),8,.012);c.set_source_rgb(*mul(low,.95));c.fill()
    # 高い窓（ロッカーの上）
    for x,w in((.35,1.7),(2.25,1.7),(4.30,2.75)):
        y1,y0=2.60,1.08;c.save();c.rectangle(x,Y(y1),w,y1-y0);c.clip();g=C.LinearGradient(0,Y(y1),0,Y(y0));g.add_color_stop_rgb(0,*s1);g.add_color_stop_rgb(1,*s2);c.set_source(g);c.paint()
        for q in range(5):
            cx,cy=x+r.random()*w,y0+.34+r.random()*.40
            for k in range(5):c.arc(cx+k*.07-.14,cy+(.0 if k in(0,4) else -.0),.06+.03*(k%3),0,7)
            c.set_source_rgba(*mixc(s2,(1,1,1),.6 if tod!='night' else .08),.55);c.fill()
        t=rgb(dict(day='#7FB07A',evening='#8A6A4E',night='#1B2A3E')[tod])
        for q in range(int(w*9)):c.arc(x+w*q/int(w*9-1),Y(y0)+.02,.15+.10*r.random(),0,7);c.set_source_rgb(*mul(t,r.uniform(.9,1.12)));c.fill()
        c.move_to(x+w*.15,Y(y0));c.line_to(x+w*.45,Y(y1));c.line_to(x+w*.58,Y(y1));c.line_to(x+w*.28,Y(y0));c.close_path();c.set_source_rgba(1,1,1,.16);c.fill();c.restore()
        fr=rgb('#AEB6C4' if tod=='day' else '#A89A98' if tod=='evening' else '#9097AA')
        for a in((x,Y(y1),w,y1-y0),):
            c.rectangle(*a);c.set_line_width(.075);c.set_source_rgb(*mul(fr,.62));c.stroke_preserve();c.set_line_width(.058);c.set_source_rgb(*fr);c.stroke()
        for q in((1/3,2/3) if w>2 else (.5,)):
            c.rectangle(x+w*q-.026,Y(y1),.052,y1-y0);c.set_source_rgb(*fr);c.fill();c.rectangle(x+w*q+.020,Y(y1),.006,y1-y0);c.set_source_rgb(*mul(fr,.62));c.fill()
        c.rectangle(x-.07,Y(y0)-.005,w+.14,.055);c.set_source_rgb(*mul(wall,.82));c.fill();c.rectangle(x-.07,Y(y0)+.05,w+.14,.008);c.set_source_rgb(*mul(wall,.55));c.fill()
    # 扉（右の端）
    c.set_line_cap(C.LINE_CAP_BUTT)
    a=np.frombuffer(su.get_data(),'u1').reshape(H,W,4)[...,2::-1].copy();Image.fromarray(a).save(f'out/bg_locker_{tod}.jpg',quality=90,subsampling=0)
def floor():
    S=1024;su=C.ImageSurface(C.FORMAT_RGB24,S,S);c=C.Context(su);c.scale(S/4,S/4);r=random.Random(9);b=rgb('#A9B4C6')
    for i in range(4):
        for j in range(4):
            k=r.uniform(.965,1.035)*(1.02 if (i+j)%2 else .985);c.rectangle(i,j,1,1);c.set_source_rgb(*mul(b,k));c.fill()
            c.save();c.rectangle(i,j,1,1);c.clip()
            for _ in range(16):
                x,y,l=i+r.random(),j+r.random(),r.uniform(.05,.22);c.move_to(x,y);c.curve_to(x+l*.3,y-.01,x+l*.6,y+.012,x+l,y);c.set_line_width(r.choice([.006,.010,.016]));c.set_source_rgba(*mul(b,r.choice([.90,1.09])),.45);c.stroke()
            c.restore()
    for i in range(5):
        for a in(0,1):
            for o,k,w in((0,.80,.011),(.010,1.12,.007)):
                (c.move_to(i+o,0),c.line_to(i+o,4)) if a else (c.move_to(0,i+o),c.line_to(4,i+o));c.set_line_width(w);c.set_source_rgba(*mul(b,k),.8);c.stroke()
    a=np.frombuffer(su.get_data(),'u1').reshape(S,S,4)[...,2::-1].copy();Image.fromarray(a).save('out/floor_locker.jpg',quality=90,subsampling=0)
if __name__=='__main__':
    for t in('day','evening','night'):bg(t)
    floor()
