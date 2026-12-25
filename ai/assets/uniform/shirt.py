# 胴と袖をつながった1枚の布にする。腕を水平に上げた形（T の形）で丸くつなぎ、重みを付けてから体の基準の形へ戻す
import sys;sys.path[:0]=['/home/claude/suit','/home/claude/wear']
import numpy as np,math
from wear import O,D,NN,ring,sm
from scipy.interpolate import RegularGridInterpolator as RGI
TH=math.atan2(-D[2],D[0])          # 水平まで上げる角度
K=dict(k=.034,x0=.066,x1=.142,z0=.291,z1=.334,vox=.0042)
TS=np.array([-.075,-.045,-.012,.010,.028,.050]);TOP=np.array([.020,.024,.0265,.0275,.0285,.0290]);LOW=np.array([-.036,-.041,-.046,-.050,-.0545,-.0605]);RY=np.array([.036,.040,.0425,.0445,.0465,.0490])
def rg(z):
    k=1-.050*sm(.226,.275,z)*(1-sm(.325,.385,z));k*=1-.035*sm(.33,.39,z);return np.array([[p[0]*k,p[1]*(1-(1-k)*.5)] for p in ring(min(z,.428),0)])
def field():
    v=K['vox'];x=np.arange(0,.20,v);y=np.arange(-.15,.13,v);z=np.arange(.205,.450,v);X,Y=np.meshgrid(x,y,indexing='ij');F=np.zeros((len(x),len(y),len(z)))
    for i,zz in enumerate(z):
        R=rg(zz);c=np.array([0,R[:,1].mean()]);q=R-c;a=np.arctan2(q[:,1],q[:,0]);o=np.argsort(a);a=a[o];r=np.hypot(*q.T)[o];a=np.r_[a[-3:]-2*np.pi,a,a[:3]+2*np.pi];r=np.r_[r[-3:],r,r[:3]]
        aa=np.arctan2(Y-c[1],X);F[:,:,i]=np.hypot(X,Y-c[1])-np.interp(aa,a,r)
    XX,YY,ZZ=np.meshgrid(x,y,z,indexing='ij');t=XX-O[0];n=ZZ-O[2];hi=np.interp(t,TS,TOP);lo=np.interp(t,TS,LOW);ry=np.interp(t,TS,RY);cz=(hi+lo)/2;rz=(hi-lo)/2;e=2.25
    G=((np.abs((n-cz)/rz)**e+np.abs((YY+.003)/ry)**e)**(1/e)-1)*np.minimum(rz,ry);G=np.maximum(G,(-.075-t)*.8)
    k=K['k'];h=np.clip(.5+.5*(F-G)/k,0,1);S=F*(1-h)+G*h-k*h*(1-h)*.75
    return x,y,z,S
def weight(P):
    x=np.abs(P[:,0]);f=sm(K['z0'],K['z1'],P[:,2]);g=sm(.128,.160,x);return np.maximum(sm(K['x0'],K['x1'],x)*(f*(1-g)+g),0)*(1-0)+(x>.164)*(1-sm(K['x0'],K['x1'],x))
def build(ntri=5200,cut_z=.2275,cut_x=.047,top_z=.4235):
    from skimage.measure import marching_cubes;import bpy,bmesh
    x,y,z,S=field();S=np.concatenate([S[:0:-1],S],0);V,F,_,_=marching_cubes(S,0,spacing=(K['vox'],)*3);V+=np.array([-x[-1],y[0],z[0]])
    me=bpy.data.meshes.new('s');me.from_pydata(V.tolist(),[],F.tolist());bm=bmesh.new();bm.from_mesh(me)
    for i in range(6):bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if v.co.z>.215 and v.co.z<.444 and abs(v.co.x)<.192],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    for co,no in(((0,0,cut_z),(0,0,-1)),((0,0,top_z),(0,0,1)),((O[0]+cut_x,0,0),(1,0,0)),((-O[0]-cut_x,0,0),(-1,0,0))):bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],dist=1e-6,plane_co=co,plane_no=no,clear_outer=True)
    bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.0009);bmesh.ops.triangulate(bm,faces=bm.faces[:]);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me);bm.free()
    o=bpy.data.objects.new('s',me);bpy.context.scene.collection.objects.link(o)
    g=o.vertex_groups.new(name='g');bd=set()
    m=o.modifiers.new('d','DECIMATE');m.ratio=min(1,ntri/len(me.polygons));m.use_symmetry=True;m.symmetry_axis='X';dg=bpy.context.evaluated_depsgraph_get();e=o.evaluated_get(dg).to_mesh();e.calc_loop_triangles()
    P=np.array([v.co for v in e.vertices]);T=np.array([t.vertices[:] for t in e.loop_triangles])
    N=np.array([v.normal for v in e.vertices]);
    if (N*(P-np.array([0,-.01,.33]))).sum()<0:T=T[:,::-1];N=-N
    return P,T,N
def unpose(P,N,w):
    """T の形 → 体の基準の形（重みのとおりに逆に解く）"""
    s=np.sign(P[:,0]);s[s==0]=1;c,q=math.cos(TH),math.sin(TH);a=1-w+w*c;b=w*q     # 上げる回転 (dx,dz)->(c dx - q dz, q dx + c dz)
    X=np.abs(P[:,0])-O[0];Z=P[:,2]-O[2];det=a*a+b*b;x=(a*X+b*Z)/det;z=(-b*X+a*Z)/det
    nx,nz=N[:,0]*s,N[:,2];mx=a*nx+b*nz;mz=-b*nx+a*nz;M=np.stack([mx*s,N[:,1],mz],1);return np.stack([(x+O[0])*s,P[:,1],z+O[2]],1),M/np.linalg.norm(M,axis=1,keepdims=True)
if __name__=='__main__':
    P,T,N=build();print(len(P),len(T),P.min(0),P.max(0))
