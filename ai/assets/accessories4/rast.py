import numpy as np,math,pickle
from numba import njit
from PIL import Image
import new4;from new4 import *
import oni
A='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/'
MM=pickle.load(open('m.pkl','rb'));lin=lambda c:np.asarray(c)**2.2
tx={}
def tex(p,mode='RGBA'):
    if p not in tx:tx[p]=np.asarray(Image.open(p).convert(mode),np.float32)/255
    return tx[p]
def face(sex='w',mouth=None,brow=(75,50,38),eyes=None,iris=(107,68,41)):
    C=Image.new('RGBA',(1024,1024));import csv;P={r['id']:r for r in csv.DictReader(open(A+'AdvFaceParts.csv'))}
    def put(id,im=None,tint=None):
        r=P.get(id);im=im or Image.open(A+'Face/'+id+'.png').convert('RGBA')
        if tint:
            a=np.asarray(im,np.float32).copy();a[...,:3]=np.minimum(255,a[...,:3]*np.array(tint));im=Image.fromarray(a.astype('uint8'),'RGBA')
        L=Image.new('RGBA',C.size);L.paste(im.resize((int(r['w']),int(r['h'])),1),(int(r['x']),int(r['y'])));C.alpha_composite(L)
    e=eyes or('w05' if sex=='w' else 'm02');put('face_base');put('eyes_'+e);put('iris_'+e,tint=tuple(np.array(iris)/204))
    if isinstance(mouth,tuple):
        im,x,y=mouth;L=Image.new('RGBA',C.size);L.paste(im,(x,y));C.alpha_composite(L)
    elif mouth:put(mouth)
    B=Image.new('RGBA',(1024,1024));r=P['brow_01'];im=Image.open(A+'Face/brow_01.png').convert('RGBA');a=np.asarray(im,np.float32).copy();a[...,:3]=np.minimum(255,a[...,:3]/127.5*np.array(brow));B.paste(Image.fromarray(a.astype('uint8'),'RGBA'),(int(r['x']),int(r['y'])))
    return np.asarray(C,np.float32)/255,np.asarray(B,np.float32)/255
@njit(cache=True)
def tri(img,zb,sv,uv,nr,fl,T,mode,base,shade,thr,ld,hid,mark,alpha):
    H,W=zb.shape
    for k in range(len(sv)):
        a,b,c=sv[k,0],sv[k,1],sv[k,2];ar=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        if abs(ar)<1e-9:continue
        front=ar<0
        if (mode==1)==front:continue
        x0=max(0,int(min(a[0],b[0],c[0])));x1=min(W-1,int(max(a[0],b[0],c[0]))+1);y0=max(0,int(min(a[1],b[1],c[1])));y1=min(H-1,int(max(a[1],b[1],c[1]))+1)
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                px,py=x+.5,y+.5
                w0=((b[0]-px)*(c[1]-py)-(b[1]-py)*(c[0]-px))/ar;w1=((c[0]-px)*(a[1]-py)-(c[1]-py)*(a[0]-px))/ar;w2=1-w0-w1
                if w0<0 or w1<0 or w2<0:continue
                iz=w0*a[2]+w1*b[2]+w2*c[2]  # 1/depth
                if mode==3:
                    if not(mark[y,x]==1 and iz<=zb[y,x]):continue
                elif iz<zb[y,x]:continue
                if mode==1:
                    img[y,x]=base;zb[y,x]=iz;continue
                z=1/iz;u=(w0*uv[k,0,0]*a[2]+w1*uv[k,1,0]*b[2]+w2*uv[k,2,0]*c[2])*z;v=(w0*uv[k,0,1]*a[2]+w1*uv[k,1,1]*b[2]+w2*uv[k,2,1]*c[2])*z
                TH,TW=T.shape[:2];tx_=min(TW-1,max(0,int(u*TW)));ty=min(TH-1,max(0,int((1-v)*TH)));t=T[ty,tx_]
                if mode>=2:
                    q=t[3]*alpha
                    if mode==2 and v<.075:q*=max(0.,(v-.045)/.03)
                    for i in range(3):img[y,x,i]=img[y,x,i]*(1-q)+t[i]*q
                    continue
                n0=w0*nr[k,0,0]+w1*nr[k,1,0]+w2*nr[k,2,0];n1=w0*nr[k,0,1]+w1*nr[k,1,1]+w2*nr[k,2,1];n2=w0*nr[k,0,2]+w1*nr[k,1,2]+w2*nr[k,2,2];l=(n0*n0+n1*n1+n2*n2)**.5+1e-9
                d=(n0*ld[0]+n1*ld[1]+n2*ld[2])/l*.5+.5;s=min(1.,max(0.,(d-thr+.03)/.06));s=s*s*(3-2*s)
                if fl[k]:s=1.
                for i in range(3):img[y,x,i]=t[i]*base[i]*(shade[i]+(1-shade[i])*s)
                zb[y,x]=iz;mark[y,x]=hid
def cam(yaw,pitch,look,dist,fov,W,H):
    y,p=math.radians(yaw),math.radians(pitch);e=np.array(look)+dist*np.array((math.sin(y)*math.cos(p),-math.cos(y)*math.cos(p),math.sin(p)));f=norm(np.array(look)-e);r=norm(np.cross(f,(0,0,1)));u=np.cross(r,f);s=H/2/math.tan(math.radians(fov/2))
    def go(V):
        q=V-e;z=q@f;return np.stack([W/2+q@r/z*s,H/2-q@u/z*s,1/z],-1)
    return go,e
KEY=dict(red=(47,95,190),green=(30,36,60))
def body():
    m=MM[('UNI','adv_body')]
    if 'tex' not in m:
        t=tex(A+'adv_body_uniform.png').copy();c=t[...,:3];mx=c.max(-1);mn=c.min(-1);sat=(mx-mn)/(mx+1e-6);r,g,b=c[...,0],c[...,1],c[...,2]
        for cond,col in(((r==mx)&(g<.45*r)&(b<.45*r),(47,95,190)),((g==mx),(30,36,60)),((b==mx)&(r<.6*b),(47,95,190)),((r>.5)&(b>.5)&(g<.5*r),(40,40,48))):
            k=cond&(sat>.45);t[k,:3]=np.array(col)/255*(mx[k][:,None]*.35+.65)
        m['tex']=t
    return m
def render(hs,acc=None,yaw=0,mouth='mouth_w02',hc=(92,66,52),look=(0,0,.72),dist=5.,fov=16,W=480,H=520,ss=2,pitch=2,bg=(238,242,249),extra=None,sex=None):
    W*=ss;H*=ss;img=np.empty((H,W,3),np.float32);img[:]=np.array(bg)/255;zb=np.zeros((H,W),np.float32);mk=np.zeros((H,W),np.int32);go,e=cam(yaw,pitch,look,dist,fov,W,H);ld=norm(np.array((-.35,-.8,.75)));ld=ld.astype(np.float64)
    F,B=face(sex or hs[0].replace('u','m'),mouth,brow=tuple(np.array(hc)*.65));dum=np.ones((1,1,4),np.float32);z3=np.zeros
    def dr(V,T,UV,N,tx_,mode,base=(1,1,1),shade=(1,1,1),thr=.45,mark=0,al=1.,push=0,flat=None):
        V=V+(norm_(e-V)*push if push else 0);s=go(V)[T] if T is not None else go(V.reshape(-1,3)).reshape(-1,3,3)
        tri(img,zb,s.astype(np.float64),UV.astype(np.float64),N.astype(np.float64),flat if flat is not None else z3(len(s),np.bool_),tx_.astype(np.float32),mode,np.array(base,np.float64),np.array(shade,np.float64),thr,ld,mark,mk,al)
    norm_=lambda a:a/np.linalg.norm(a,axis=-1,keepdims=True)
    def line(V,T,N,w,col,push=0):
        vn=np.zeros_like(V);np.add.at(vn,T.ravel(),N.reshape(-1,3));vn=norm_(vn+1e-12);dr(V+vn*w,T,z3((len(T),3,2)),N,dum,1,col,push=push)
    b=body();fc=b['UV'];c=b['V'][b['T']].mean(1);nn=b['N'].mean(1);flat=(c[:,2]>.40)&(nn[:,1]<-.1)&(c[:,1]<-.1)
    dr(b['V'],b['T'],fc,b['N'],b['tex'],0,shade=(.90,.78,.80),flat=flat);line(b['V'],b['T'],b['N'],.004,(.55,.40,.34))
    f=MM[(hs,'adv_face')];dr(f['V'],f['T'],f['UV'],f['N'],F,2,push=.015)
    h=MM[(hs,'adv_hair')];p=A+f'adv_hair_{hs}.png'
    try:ht=tex(p)
    except Exception:ht=np.full((1,1,4),.588,np.float32)
    dr(h['V'],h['T'],h['UV'],h['N'],np.minimum(ht/.588,1.5),0,np.array(hc)/255,(.70,.68,.80),.5,1);line(h['V'],h['T'],h['N'],.006,tuple(np.array(hc)/255*.55),.0015)
    br=MM[(hs,'adv_brow')];dr(br['V'],br['T'],br['UV'],br['N'],B,3,al=.7);dr(br['V'],br['T'],br['UV'],br['N'],B,2)
    if acc:
        ms=acc(hs) if callable(acc) else acc;AL=[]
        for key,(a,n) in ms.parts.items():
            v=np.concatenate(a).reshape(-1,3,3);n=np.concatenate(n).reshape(-1,3,3)
            if key=='hair':col=np.minimum(1,np.array(hc)/255*1.1)
            else:q=(oni.NEW.get(key) or PAL[key]);col=np.array([int(q[i:i+2],16)/255 for i in(1,3,5)])
            for md in(0,1):
                P=v+(n*.0045 if md else 0);s=go(P.reshape(-1,3)).reshape(-1,3,3);AL.append((md,s,n,col))
        for md,s,n,col in AL:
            # 向きをそろえる（法線の側が表）
            tri(img,zb,s.astype(np.float64),z3((len(s),3,2)),n.astype(np.float64),z3(len(s),np.bool_),dum,md,np.array((.27,.20,.23) if md else col,np.float64),np.array((.80,.76,.84)),.40,ld,0,mk,1.)
    return Image.fromarray((np.clip(img,0,1)*255).astype('uint8')).resize((W//ss,H//ss),1)
if __name__=='__main__':
    W=Image.new('RGB',(480*4,520))
    for i,(hs,ac,yw,mo) in enumerate((('m05',antlers,0,'mouth_m02'),('w08',crown,25,'mouth_w02'),('m03',bill,0,None),('w05',bill,40,None))):W.paste(render(hs,ac,yw,mo),(480*i,0))
    W.save('t1.png')
