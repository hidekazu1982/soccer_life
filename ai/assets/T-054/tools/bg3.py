from mk import *
W,H=2048,1152;K=256.
def ctx():
    su=C.ImageSurface(C.FORMAT_RGB24,W,H);c=C.Context(su);c.scale(K,K);return su,c
def save(su,n,w=W,h=H):a=np.frombuffer(su.get_data(),'u1').reshape(h,w,4)[...,2::-1].copy();Image.fromarray(a).save('out/'+n+'.jpg',quality=90,subsampling=0)
Y=lambda y:4.23-y
def vg(c,y1,y0,cs):
    g=C.LinearGradient(0,Y(y1),0,Y(y0))
    for i,q in enumerate(cs):g.add_color_stop_rgb(i/(len(cs)-1),*q)
    c.set_source(g)
def med(tod):
    su,c=ctx();r=random.Random(12)
    wall,s1,s2,t,cu=map(rgb,dict(day=('#F3F6F4','#BFE3F5','#EAF6FB','#7FB07A','#FBFDFC'),evening=('#F8E2CC','#F4A65E','#FBDDA6','#8A6A4E','#FBE6CF'),night=('#EFE8DA','#1F2B4F','#3A4A7A','#1B2A3E','#E9E2D6'))[tod])
    k=dict(day=0,evening=.16,night=.14)[tod];lo=mixc(rgb('#A9D3C6'),dict(day=(1,1,1),evening=(.85,.5,.35),night=(.6,.5,.45))[tod],k)
    vg(c,2.4,.7,[mul(wall,1.02),mul(wall,.96)]);c.paint()
    c.rectangle(0,Y(.72),8,1.2);vg(c,.72,0,[mul(lo,1.04),mul(lo,.88)]);c.fill()
    c.set_line_width(.007);c.set_source_rgba(*mul(lo,.80),.6)
    for i in range(33):c.move_to(i*.25,Y(.70));c.line_to(i*.25,Y(.08))
    for y in(.24,.47):c.move_to(0,Y(y));c.line_to(8,Y(y))
    c.stroke()
    for _ in range(16):c.rectangle(r.randrange(32)*.25+.01,Y(r.choice([.24,.47,.70]))+.01,.23,.21);c.set_source_rgba(1,1,1,r.uniform(.05,.16));c.fill()
    c.rectangle(0,Y(.75),8,.05);c.set_source_rgb(*mixc(lo,(1,1,1),.55));c.fill();c.rectangle(0,Y(.70),8,.010);c.set_source_rgb(*mul(lo,.62));c.fill();c.rectangle(0,Y(.085),8,.5);c.set_source_rgb(*mul(lo,.58));c.fill()
    x,w,y0,y1=1.55,2.05,.95,2.6;c.save();c.rectangle(x,Y(y1),w,y1-y0);c.clip();vg(c,2.0,y0,[s1,s2]);c.paint()
    for q in range(5):
        cx,cy=x+r.random()*w,y0+.35+r.random()*.35
        for j in range(5):c.new_sub_path();c.arc(cx+j*.08-.16,Y(cy),.05+.03*(2-abs(j-2)),0,7)
        c.set_source_rgba(*mixc(s2,(1,1,1),.6 if tod!='night' else .08),.6);c.fill()
    for q in range(21):c.arc(x+w*q/20,Y(y0)-.02,.13+.10*r.random(),0,7);c.set_source_rgb(*mul(t,r.uniform(.88,1.12)));c.fill()
    c.move_to(x+w*.3,Y(y0));c.line_to(x+w*.5,Y(y1));c.line_to(x+w*.6,Y(y1));c.line_to(x+w*.4,Y(y0));c.close_path();c.set_source_rgba(1,1,1,.15);c.fill();c.restore()
    fr=mul(wall,.93)
    for q in(0,.5,1):c.rectangle(x+w*q-.03,Y(y1),.06,y1-y0);c.set_source_rgb(*fr);c.fill_preserve();c.set_line_width(.007);c.set_source_rgb(*mul(fr,.68));c.stroke()
    c.rectangle(x-.08,Y(y0)-.03,w+.16,.075);c.set_source_rgb(*fr);c.fill_preserve();c.set_source_rgb(*mul(fr,.62));c.stroke()
    # カーテン
    for a,b,s in((x-.22,x+.36,1),(x+w-.36,x+w+.22,-1)):
        c.move_to(a,Y(2.7));c.line_to(b,Y(2.7));
        if s>0:c.curve_to(b,Y(1.9),b-.10,Y(1.5),b-.22,Y(.86));c.line_to(a-.02,Y(.84))
        else:c.line_to(b+.02,Y(.84));c.line_to(a+.22,Y(.86));c.curve_to(a+.10,Y(1.5),a,Y(1.9),a,Y(2.7))
        c.close_path();c.set_source_rgb(*mixc(cu,lo,.18));c.fill_preserve();c.save();c.clip()
        for i in range(6):q=a+(b-a)*(i+.5)/6;c.move_to(q,Y(2.7));c.curve_to(q,Y(1.8),q-.04*s,Y(1.4),q-.10*s,Y(.8));c.set_line_width(.028);c.set_source_rgba(*mul(cu,.78),.35);c.stroke()
        c.restore()
    # ポスター（からだのストレッチ）と時計
    px,py=4.21,1.71;pw,ph=.68,.32;c.rectangle(px+.015,Y(py)+.02,pw,ph);c.set_source_rgba(.2,.2,.25,.16);c.fill();c.rectangle(px,Y(py),pw,ph);c.set_source_rgb(*mixc((1,1,1),wall,.3));c.fill();c.rectangle(px,Y(py),pw,.055);c.set_source_rgb(*rgb('#5FA893'));c.fill()
    c.set_line_cap(C.LINE_CAP_ROUND)
    for i,ax in enumerate((.12,.34,.56)):
        X_,Y_=px+ax,Y(py)+.19;c.set_source_rgb(*rgb(('#E0893B','#5F7FA8','#3FA37C')[i]));c.new_sub_path();c.arc(X_,Y_-.075,.026,0,7);c.fill();c.set_line_width(.026)
        L=[[[(0,-.035),(0,.025)],[(0,-.03),(-.065,-.065)],[(0,-.03),(.065,-.065)],[(0,.025),(-.045,.085)],[(0,.025),(.045,.085)]],[[(0,-.035),(.015,.025)],[(0,-.03),(.070,0)],[(.015,.025),(-.05,.075)],[(.015,.025),(.06,.085)]],[[(0,-.035),(0,.025)],[(0,-.03),(.07,-.03)],[(0,-.03),(-.07,-.03)],[(0,.025),(0,.085)],[(0,.025),(.07,.03)]]][i]
        for p,q_ in L:c.move_to(X_+p[0],Y_+p[1]);c.line_to(X_+q_[0],Y_+q_[1])
        c.stroke()
    save(su,'bg_medical_'+tod)
def fmed():
    S=1024;su=C.ImageSurface(C.FORMAT_RGB24,S,S);c=C.Context(su);c.scale(S/4,S/4);r=random.Random(6);b=rgb('#CDDAD6')
    for i in range(8):
        for j in range(8):
            c.rectangle(i*.5,j*.5,.5,.5);c.set_source_rgb(*mul(b,(1.03 if (i+j)%2 else .95)*r.uniform(.99,1.01)));c.fill()
            if r.random()<.6:x,y=i*.5+r.uniform(.05,.25),j*.5+r.uniform(.08,.42);c.move_to(x,y);c.line_to(x+r.uniform(.06,.2),y);c.set_line_width(.010);c.set_source_rgba(1,1,1,.30);c.stroke()
    for i in range(9):
        for a in(0,1):(c.move_to(i*.5,0),c.line_to(i*.5,4)) if a else (c.move_to(0,i*.5),c.line_to(4,i*.5));c.set_line_width(.008);c.set_source_rgba(*mul(b,.82),.7);c.stroke()
    save(su,'floor_medical',S,S)
LX=4+1.62*(9.5/8.6)  # 街灯の後ろ（背景の板の上での位置）
def road(tod):
    su,c=ctx();r=random.Random(21);D=dict(
      day=dict(sky=['#7FC3EC','#B9E0F4','#E8F5F8'],cl='#FFFFFF',hill='#8FB7B5',town='#C2D0D8',win='#A5B7C4',tree='#79AE72',wat=['#A9D6EA','#6FB2D6'],gr='#8CC063',sun=None),
      evening=dict(sky=['#6E6BA8','#E58A6B','#FBCB82','#FFE7B0'],cl='#F6A77C',hill='#A2708A',town='#8A6684',win='#FFD98A',tree='#7A5A5C',wat=['#F6BE86','#B87A92'],gr='#A08A50',sun='#FFF3CF'),
      night=dict(sky=['#141D3E','#25366A','#43568C'],cl='#33457A',hill='#26345C',town='#1E2A4D',win='#FFDE8C',tree='#1D2D44',wat=['#32477C','#1C2B55'],gr='#2C4A50',sun=None))[tod]
    q=lambda k:rgb(D[k]);vg(c,2.6,.95,[rgb(x) for x in D['sky']]);c.paint()
    if tod=='night':
        for _ in range(110):c.arc(r.random()*8,Y(r.uniform(1.25,2.6)),r.choice([.005,.007,.010]),0,7);c.set_source_rgba(1,1,.9,r.uniform(.4,1));c.fill()
        c.arc(2.35,Y(1.55),.13,0,7);c.set_source_rgb(1,.97,.82);c.fill();c.arc(2.41,Y(1.58),.115,0,7);c.set_source_rgb(*mixc(rgb(D['sky'][0]),rgb(D['sky'][1]),.6));c.fill()
    if D['sun']:
        for R,a in((.75,.14),(.5,.20),(.32,.35)):c.arc(4.35,Y(1.18),R,0,7);c.set_source_rgba(1,.93,.72,a);c.fill()
        c.arc(4.35,Y(1.18),.19,0,7);c.set_source_rgb(*q('sun'));c.fill()
    for _ in range(9):
        x,y,s=r.random()*8,r.uniform(1.48,2.2),r.uniform(.45,.9)
        for i in range(7):c.arc(x+(i-3)*.13*s,Y(y+.04*s*(3-abs(i-3))*r.uniform(.4,1)),(.05+.03*(3-abs(i-3)))*s,0,7);c.new_sub_path()
        c.new_sub_path();rrect(c,x-.52*s,Y(y)+.0,1.04*s,.075*s,.037*s);c.set_source_rgba(*q('cl'),.80 if tod!='night' else .5);c.fill()
    c.move_to(0,Y(.9));x=0
    while x<=8.01:c.line_to(x,Y(1.12+.10*math.sin(x*1.3+1)+.06*math.sin(x*2.9)));x+=.05
    c.line_to(8,Y(.9));c.close_path();c.set_source_rgb(*q('hill'));c.fill()
    # 向こう岸の町
    x=0
    while x<8:
        w=r.uniform(.10,.30);h=r.uniform(.05,.22);k=mul(q('town'),r.uniform(.90,1.08));c.rectangle(x,Y(.95+h),w,h+.05);c.set_source_rgb(*k);c.fill()
        if h<.12:c.move_to(x-.015,Y(.95+h));c.line_to(x+w/2,Y(.95+h+.06));c.line_to(x+w+.015,Y(.95+h));c.close_path();c.set_source_rgb(*mul(k,.82));c.fill()
        for a in np.arange(x+.025,x+w-.03,.045):
            for b in np.arange(.985,.95+h-.02,.045):
                if r.random()<(.55 if tod!='day' else .8):c.rectangle(a,Y(b)-.012,.020,.020);c.set_source_rgba(*q('win'),.95 if tod!='day' else .7);c.fill()
        x+=w+r.uniform(0,.05)
    for i in range(110):c.arc(i*8/109,Y(.945),.030+.035*r.random(),0,7);c.set_source_rgb(*mul(q('tree'),r.uniform(.88,1.12)));c.fill()
    # 川
    c.rectangle(0,Y(.93),8,.7);vg(c,.93,.42,[rgb(x) for x in D['wat']]);c.fill();c.rectangle(0,Y(.93),8,.018);c.set_source_rgba(*mul(q('tree'),.7),.8);c.fill()
    for _ in range(150):
        y=.44+.46*r.random()**1.0;l=r.uniform(.05,.30)*(1.3-y);x=r.random()*8;c.rectangle(x,Y(y),l,.006+.008*(1-y));c.set_source_rgba(1,1,1 if tod!='evening' else .85,(.10 if tod=='night' else .38)*r.uniform(.5,1));c.fill()
    if D['sun'] :
        for _ in range(60):y=.43+.47*r.random();l=r.uniform(.05,.22)*(1.4-y);c.rectangle(4.35-l/2+r.uniform(-.10,.10),Y(y),l,.012);c.set_source_rgba(1,.95,.75,.75);c.fill()
    if tod=='night':
        for _ in range(26):
            x=r.random()*8
            for j in range(5):y=.88-.055*j-r.random()*.02;c.rectangle(x+r.uniform(-.015,.015),Y(y),.035,.009);c.set_source_rgba(1,.86,.55,.55-.09*j);c.fill()
    # 手前の土手
    g=q('gr');c.move_to(0,Y(.44));x=0
    while x<=8.01:c.line_to(x,Y(.44+.018*math.sin(x*2.1)+.012*math.sin(x*5.3)));x+=.05
    c.line_to(8,Y(-.27));c.line_to(0,Y(-.27));c.close_path();vg(c,.46,0,[mul(g,1.10),mul(g,.82)]);c.fill()
    for _ in range(1300):
        y=.46*r.random()-.02;x=r.random()*8;h=.03+.06*(.5-y);c.move_to(x,Y(y));c.curve_to(x,Y(y+h*.5),x+r.uniform(-.02,.02),Y(y+h*.8),x+r.uniform(-.035,.035),Y(y+h));c.set_line_width(r.choice([.005,.008]));c.set_source_rgba(*mul(g,r.choice([.72,.85,1.18,1.28])),.8);c.stroke()
    for _ in range(46):
        x,y=r.random()*8,r.uniform(.05,.40)
        for i in range(5):c.arc(x+.013*math.cos(i*1.257),Y(y)+.013*math.sin(i*1.257),.009,0,7);c.new_sub_path()
        k=dict(day=1,evening=.92,night=.55)[tod];c.set_source_rgb(*mul(r.choice([(1,1,1),(1,.86,.35),(1,.70,.80)]),k));c.fill()
    if tod=='night':
        g=C.RadialGradient(LX,Y(1.47),.02,LX,Y(1.47),1.05);g.add_color_stop_rgba(0,1,.90,.60,.95);g.add_color_stop_rgba(.12,1,.86,.52,.62);g.add_color_stop_rgba(.4,1,.80,.45,.20);g.add_color_stop_rgba(1,1,.8,.45,0);c.set_source(g);c.paint()
    save(su,'bg_road_'+tod)
def froad():
    S=1024;su=C.ImageSurface(C.FORMAT_RGB24,S,S);c=C.Context(su);c.scale(S/4,S/4);r=random.Random(15);b=rgb('#C9BBA6');bw,bh=.5,.25
    c.set_source_rgb(*mul(b,.76));c.paint()
    for j in range(16):
        for i in range(-1,8):
            x=i*bw+(bw/2 if j%2 else 0);rr=random.Random((i%8)*100+j);k=mul(mixc(b,rgb('#C4A48C') if rr.random()<.3 else rgb('#B9B7AE'),rr.uniform(0,.5)),rr.uniform(.95,1.06))
            rrect(c,x+.007,j*bh+.007,bw-.014,bh-.014,.018);c.set_source_rgb(*k);c.fill_preserve();c.set_source_rgba(*mul(k,1.10),.8);c.set_line_width(.007);c.stroke()
            for _ in range(5):a,d=x+rr.uniform(.04,.40),j*bh+rr.uniform(.05,.20);c.move_to(a,d);c.line_to(a+rr.uniform(.02,.07),d+rr.uniform(-.004,.004));c.set_line_width(.007);c.set_source_rgba(*mul(k,rr.choice([.88,1.09])),.55);c.stroke()
    save(su,'floor_road',S,S)
for t in('day','evening','night'):med(t);road(t)
fmed();froad()
