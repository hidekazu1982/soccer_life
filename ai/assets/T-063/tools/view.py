import sys;sys.path[:0]=['/home/claude/locker','/home/claude/motion','/home/claude/suit']
import acc;from acc import *;import eng,suit
ORIG=(eng.body,eng.V,eng.W)
_s,_=None,None
def load():
    m,t=suit.assemble();t.save('/home/claude/suit/adv_body_suit.png');w=np.zeros((len(m['V']),15));w[:,:11]=m['W'];m['VN']=eng.vn(m);return m,w
SUIT,SWT=load();_b={}
def kit2(c1,c2,c3,c4):
    def f(a):
        x=a[...,:3].astype(np.float32);r,g,b=x[...,0],x[...,1],x[...,2];mx=x.max(-1);sat=(mx-x.min(-1))>.55*np.maximum(mx,1)
        for cond,c in(((r>g*1.8)&(r>b*1.8),c1),((g>r*1.8)&(g>b*1.8),c2),((b>r*1.8)&(b>g*1.8),c3),((r>g*1.8)&(b>g*1.8),c4)):
            k=cond&sat;y=np.array(c,np.float32)*(mx/255)[...,None];x[k]=y[k]
        a[...,:3]=np.clip(x,0,255);return a
    return f
otb=eng.Tbody
def put_suit(s,p,pos,yaw,kw,cols,acc_=None):
    if cols not in _b:_b[cols]=eng.tex('/home/claude/suit/adv_body_suit.png',kit2(*cols))
    eng.body,eng.V,eng.W=SUIT,SUIT['V'],SWT;eng.Tbody=lambda c:_b[cols]
    n=len(s.q);acc.put(s,p,pos,yaw,kw,acc_);s.q[-1]=s.q[-1]+(SUIT,);eng.body,eng.V,eng.W=ORIG;eng.Tbody=otb
def flush2(s):
    # 体ごとに描く
    q,sh=s.q,s.sh
    for v in sh:s.tri(v,(.70,.72,.80),mode=3,cull=0,bias=.02)
    s.sh=[]
    for it in q:
        eng.body=it[13] if len(it)>13 else ORIG[0];s.q=[it[:13]];s.flush();eng.body=ORIG[0]
    ac=getattr(s,'ac',[]);s.q=[];acc.flush(s)
NAVY=((44,56,92),(44,56,92),(200,40,50),(30,28,32));GRAY=((112,116,126),(112,116,126),(40,90,200),(60,40,30));BLACK=((40,40,48),(40,40,48),(230,180,40),(26,26,30));BROWN=((112,78,54),(112,78,54),(40,120,80),(60,40,30))
def fig(hs,hc,cols,yaw,w,h,p=None,eye=.60,fov=14.5,acc_=None,z=.56,fc='normal'):
    s=Scene(w*2,h*2,(0,-5.0,z+.06),(0,0,z),fov,sky=(.93,.95,.98));s.begin();put_suit(s,dict(p or NEU),(0,0,0),yaw,dict(hs=hs,hcol=hc,fc=fc),cols,acc_);flush2(s);return s.img(w,h)
if __name__=='__main__':
    W=Image.new('RGB',(4*420,2*560))
    for i,y in enumerate((0,35,90,180)):W.paste(fig('u04',(.30,.24,.20),NAVY,y,420,560),(i*420,0))
    s=[('m05',BK,GRAY,0),('w07',(.35,.22,.18),BLACK,-30)]
    for i,(h,c,k,y) in enumerate(s):W.paste(fig(h,c,k,y,420,560),(i*420,560))
    W.paste(fig('u04',(.30,.24,.20),NAVY,0,840,560,z=.28,fov=5.6),(840,560))
    W.save('v1.png')
