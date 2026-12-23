import numpy as np
r=np.random.default_rng(3)
A=[(371,528,1517,266),(67,617,328,177),(827,469,369,83)]; B=[(31,853,1857,195),(31,821,1295,56)]
def samp(Z,n):
    a=np.array([z[2]*z[3] for z in Z],float); k=r.choice(len(Z),n,p=a/a.sum()); z=np.array(Z)[k]
    return z[:,0]+r.random(n)*z[:,2], z[:,1]+r.random(n)*z[:,3]
def old(x,y):
    tx=np.clip((x-31)/1857,0,1); ty=np.clip((1048-y)/579,0,1)
    bx=-124+tx*210; by=-53+ty*63
    left=bx<11
    by=np.where(left,np.clip(by,-8,10),by); return bx,by
KX=[-124,-58,-48,10,18,86]; KT=[18,18,42,42,20,20]
MX=[-124,-6,14,86]; MB=[-9,-9,-53,-53]
def new(x,y):
    tx=np.clip((x-31)/1857,0,1); ty=np.clip((1048-y)/(1048-500),0,1)
    bx=-124+tx*210; lo=np.interp(bx,MX,MB); hi=np.interp(bx,KX,KT); return bx,lo+(hi-lo)*ty
if __name__=='__main__':
    for nm,f in(('old',old),('new',new)):
        c=[];ln=[]
        for t in range(400):
            x1,y1=samp(A,24); x2,y2=samp(B,22); x,y=f(np.r_[x1,x2],np.r_[y1,y2])
            d=np.hypot(x[:,None]-x,y[:,None]-y); np.fill_diagonal(d,99); c.append((d.min(1)<4.2).mean()); ln.append(((y<=-7.99)&(y>=-8.01)).mean())
        print(nm,'重なり',np.mean(c),'線上',np.mean(ln))
