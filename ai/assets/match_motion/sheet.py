from clips import *;import sys
from PIL import ImageDraw
def sheet(name,n,yaw,fn,cam=((0,-4.2,1.0),(0,0,.5),24),hs='m03',tw=300,th=300,xoff=0):
    c=C[name];ims=[]
    for i in range(n):
        t=c.dur*i/(n if c.loop else n-1);s=Scene(tw*2,th*2,cam[0],cam[1],cam[2]);s.begin();stadium(s)
        s.char(c.at(t),(xoff,0,0),yaw,hs=hs,fc='w' if hs[0]=='w' else 'm');s.flush();im=s.img(tw,th);ImageDraw.Draw(im).text((6,4),'%s %.2f'%(name,t),fill=(0,0,0));ims.append(im)
    cl=min(n,6);W=Image.new('RGB',(cl*tw,((n+cl-1)//cl)*th))
    for i,m in enumerate(ims):W.paste(m,((i%cl)*tw,i//cl*th))
    W.save(fn)
for a in sys.argv[1:]:
    n,yaw,k=a.split(':');cam=((0,-4.2,1.0),(0,0,.5),24);x=0
    if n=='gk_dive_l':cam=((0,-5.2,1.1),(0,0,.55),32);x=-.8
    sheet(n,int(k),float(yaw),'s_%s.png'%n,cam,xoff=x)
