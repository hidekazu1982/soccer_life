# 小さな自作モデラー：面ごとに絵の区画（パッチ）を割り当て、cairo で手描き風に塗る
import math,random,numpy as np,cairocffi as C
from PIL import Image
def rgb(h):return tuple(int(h[i:i+2],16)/255 for i in(1,3,5))
def mul(c,k):return tuple(max(0,min(1,x*k)) for x in c)
def mixc(a,b,t):return tuple(x*(1-t)+y*t for x,y in zip(a,b))
def rrect(c,x,y,w,h,r):
    r=min(r,w/2,h/2);c.new_sub_path();c.arc(x+w-r,y+r,r,-math.pi/2,0);c.arc(x+w-r,y+h-r,r,0,math.pi/2);c.arc(x+r,y+h-r,r,math.pi/2,math.pi);c.arc(x+r,y+r,r,math.pi,1.5*math.pi);c.close_path()
# --- 塗り（単位＝モデルの長さ。y は上から下）
def edge(c,w,h,col,e=.012):
    c.rectangle(e/2,e/2,w-e,h-e);c.set_source_rgba(*mul(col,1.22),.85);c.set_line_width(e);c.stroke()
    c.rectangle(0,0,w,h);c.set_source_rgba(*mul(col,.62),.75);c.set_line_width(.005);c.stroke()
def grad(c,w,h,col,a=1.05,b=.93):
    g=C.LinearGradient(0,0,0,h);g.add_color_stop_rgb(0,*mul(col,a));g.add_color_stop_rgb(1,*mul(col,b));c.set_source(g);c.paint()
def flat(col,e=.010):
    col=rgb(col)
    def f(c,w,h,r):grad(c,w,h,col);edge(c,w,h,col,e)
    return f
def wood(col,e=.012,dens=1.):
    col=rgb(col)
    def f(c,w,h,r):
        grad(c,w,h,mul(col,r.uniform(.97,1.03)));c.save()
        if h>w:c.translate(w,0);c.rotate(math.pi/2);L,B=h,w
        else:L,B=w,h
        dk=mul(col,.74);n=max(2,int(B/.030*dens))
        c.set_line_cap(C.LINE_CAP_ROUND)
        for i in range(n):
            y=(i+r.uniform(.2,.8))*B/n;x=r.uniform(-.2,.15);a1=r.uniform(-.006,.006)
            while x<L:
                l=r.uniform(.18,.5);c.move_to(x,y);c.curve_to(x+l*.33,y+a1+r.uniform(-.008,.008),x+l*.66,y+r.uniform(-.008,.008),x+l,y+r.uniform(-.004,.004))
                c.set_line_width(r.choice([.0025,.0035,.005]));c.set_source_rgba(*dk,r.uniform(.35,.75));c.stroke();x+=l+r.uniform(.05,.3)
        for i in range(int(L*B*7+r.random()*.7)):
            x,y=r.uniform(.1,max(.11,L-.1)),r.uniform(.3,.7)*B
            for k in(1,.6,.28):
                c.save();c.translate(x,y);c.scale(.055*k,min(.016,B*.2)*k);c.arc(0,0,1,0,7);c.restore();c.set_line_width(.003);c.set_source_rgba(*dk,.65);c.stroke()
        c.restore();edge(c,w,h,col,e)
    return f
def text(c,s,x,y,size,col,font='Poppins',bold=True,al=.5):
    c.select_font_face(font,C.FONT_SLANT_NORMAL,C.FONT_WEIGHT_BOLD if bold else C.FONT_WEIGHT_NORMAL);c.set_font_size(size)
    e=c.text_extents(s);c.move_to(x-e[2]*al-e[0],y-e[1]-e[3]/2);c.set_source_rgb(*col);c.show_text(s)
def plate(n):
    base=rgb('#33415C')
    def f(c,w,h,r):
        grad(c,w,h,base,1.12,.92);edge(c,w,h,base,.008)
        c.rectangle(0,h*.86,w,h*.05);c.set_source_rgb(*rgb('#E9C46A'));c.fill()
        text(c,n,w/2,h*.43,h*.60,(.98,.98,.97))
    return f
class M:
    def __init__(s,dens,size,seed=1):s.V=[];s.F=[];s.P=[];s.d=dens;s.size=size;s.r=random.Random(seed)
    def patch(s,w,h,paint,k=1.):s.P.append([w,h,paint,k,s.r.random()]);return len(s.P)-1
    def face(s,p,uv,pid,n):
        i=len(s.V);s.V+=[tuple(map(float,q)) for q in p];s.F.append((list(range(i,i+len(p))),uv,pid,[tuple(map(float,q)) for q in n]))
    def box(s,c,d,paint,rot=None,bev=.008,over={},low=('y+','z-'),k=1.):
        """c=中心, d=大きさ。over={'y-':別の塗り}。low の面は絵を小さくする"""
        c=np.array(c,float);h=np.array(d,float)/2;b=min(bev,h.min()*.45);Q=np.eye(3) if rot is None else rot
        A={'x+':(0,1),'x-':(0,-1),'y+':(1,1),'y-':(1,-1),'z+':(2,1),'z-':(2,-1)};pid={}
        fr={'x+':((0,1,0),(0,0,1)),'x-':((0,-1,0),(0,0,1)),'y+':((-1,0,0),(0,0,1)),'y-':((1,0,0),(0,0,1)),'z+':((1,0,0),(0,1,0)),'z-':((1,0,0),(0,-1,0))}
        T=lambda q:Q@np.array(q)+c
        def corner(nm,su,sv):
            a,sg=A[nm];u,v=map(np.array,fr[nm]);p=np.zeros(3);p[a]=sg*h[a];hu=abs(u)@h;hv=abs(v)@h
            return p+u*su*(hu-b)+v*sv*(hv-b)
        uvb={}
        for nm,(a,sg) in A.items():
            u,v=map(np.array,fr[nm]);w_,h_=2*abs(u)@h,2*abs(v)@h;n=np.zeros(3);n[a]=sg
            pid[nm]=s.patch(w_,h_,over.get(nm,paint),k*(.22 if nm in low and nm not in over else 1))
            bu,bv=b/w_,b/h_;uvb[nm]=lambda su,sv,o=0,bu=bu,bv=bv:((1-bu*(1-o) if su>0 else bu*(1-o)) if su else .5,(1-bv*(1-o) if sv>0 else bv*(1-o)) if sv else .5)
            q=[(-1,-1),(1,-1),(1,1),(-1,1)];s.face([T(corner(nm,*z)) for z in q],[uvb[nm](*z) for z in q],pid[nm],[Q@n]*4)
        nv={nm:Q@(np.eye(3)[a]*sg) for nm,(a,sg) in A.items()}
        def key(p,nm):return None
        cor={}
        for nm in A:
            u,v=map(np.array,fr[nm]);a,sg=A[nm]
            for su in(-1,1):
                for sv in(-1,1):
                    o=np.zeros(3);o[a]=sg;o=o+u*su+v*sv;cor[(nm,tuple(o.astype(int)))]=(corner(nm,su,sv),su,sv)
        nms=list(A)
        for i,m in enumerate(nms):
            for n2 in nms[i+1:]:
                a,b2=A[m][0],A[n2][0]
                if a==b2:continue
                t=3-a-b2;o=[0,0,0];o[a]=A[m][1];o[b2]=A[n2][1];P=[]
                for e in(-1,1):o[t]=e;P.append(tuple(o))
                p=[cor[(m,P[0])],cor[(m,P[1])],cor[(n2,P[1])],cor[(n2,P[0])]]
                uv=[uvb[m](p[0][1],p[0][2]),uvb[m](p[1][1],p[1][2]),uvb[m](p[1][1],p[1][2],.7),uvb[m](p[0][1],p[0][2],.7)]
                N=[nv[m],nv[m],nv[n2],nv[n2]];pp=[q[0] for q in p]
                if np.cross(pp[1]-pp[0],pp[2]-pp[0])@(Q.T@(nv[m]+nv[n2]))<0:pp,uv,N=pp[::-1],uv[::-1],N[::-1]
                s.face([T(q) for q in pp],uv,pid[m],N)
        for sx in(-1,1):
            for sy in(-1,1):
                for sz in(-1,1):
                    o=(sx,sy,sz);f=['x+' if sx>0 else 'x-','y+' if sy>0 else 'y-','z+' if sz>0 else 'z-']
                    p=[cor[(q,o)] for q in f];uv=[uvb[f[2]](p[2][1],p[2][2])]*3;N=[nv[q] for q in f];pp=[q[0] for q in p]
                    if np.cross(pp[1]-pp[0],pp[2]-pp[0])@np.array(o)<0:pp,N=pp[::-1],N[::-1]
                    s.face([T(q) for q in pp],uv,pid[f[2]],N)
    def grid(s,P,uvf,pid,flip=False):
        """P[j][i] の点の網（なめらかな法線）"""
        P=np.array(P,float);J,I=P.shape[:2];clo=np.allclose(P[:,0],P[:,-1]);N=np.zeros_like(P)
        for j in range(J-1):
            for i in range(I-1):
                a,b,c,d=P[j,i],P[j,i+1],P[j+1,i+1],P[j+1,i];n=np.cross(c-a,d-b)*(-1 if flip else 1)
                for q in((j,i),(j,i+1),(j+1,i+1),(j+1,i)):N[q]+=n
        if clo:N[:,0]+=N[:,-1];N[:,-1]=N[:,0]
        for j in(0,J-1):
            if np.allclose(P[j],P[j,0]):N[j]=N[j].sum(0)
        N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-12
        for j in range(J-1):
            for i in range(I-1):
                q=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)];
                if flip:q=q[::-1]
                r=[]
                for z in q:
                    if not any(np.allclose(P[z],P[y],atol=1e-7) for y in r):r.append(z)
                if len(r)>2:s.face([P[z] for z in r],[uvf(z[1]/(I-1),z[0]/(J-1)) for z in r],pid,[N[z] for z in r])
    def lathe(s,c,prof,paint,n=10,k=1.,axis='z'):
        """prof=[(半径,高さ)…]（下から上）"""
        c=np.array(c,float);L=sum(math.dist(prof[i],prof[i+1]) for i in range(len(prof)-1));R=max(p[0] for p in prof);pid=s.patch(2*math.pi*R,L,paint,k)
        P=[[(lambda x,y,z:{'z':(x,y,z),'x':(z,x,y),'y':(y,z,x)}[axis])(r*math.cos(t),r*math.sin(t),h) for t in [2*math.pi*i/n-math.pi/2 for i in range(n)]] for r,h in prof]
        P=[[np.array(q)+c for q in row+row[:1]] for row in P];s.grid(P,lambda u,v:(u,v),pid)
    def blob(s,c,d,paint,e=.45,nu=16,nv=8,rot=None,k=1.,flatb=True,sag=None):
        """角の丸い箱（かばん・畳んだ服）。絵は正面(-y)が u=0.5"""
        c=np.array(c,float);h=np.array(d,float)/2;Q=np.eye(3) if rot is None else rot;sp=lambda x:math.copysign(abs(x)**e,x)
        pid=s.patch(2*(d[0]+d[1]),d[2]+d[1]*.8,paint,k);P=[]
        for j in range(nv+1):
            f=-math.pi/2+math.pi*j/nv;row=[]
            for i in range(nu+1):
                t=2*math.pi*i/nu+math.pi/2;q=np.array([sp(math.cos(f))*sp(math.cos(t))*h[0],sp(math.cos(f))*sp(math.sin(t))*h[1],sp(math.sin(f))*h[2]])
                if sag:q=sag(q)
                row.append(Q@q+c)
            P.append(row)
        s.grid(P,lambda u,v:(u,v),pid)
    def cloth(s,c,w,h,out,paint,puff=.05,back=True,k=1.):
        """out(v)->(左,右) の幅（-.5〜.5）。前にふくらんだ服の板"""
        c=np.array(c,float);pid=s.patch(w,h,paint,k);I,J=10,12
        for sg in((-1,1) if back else(-1,)):
            P=[]
            for j in range(J+1):
                v=j/J;l,r=out(v);P.append([(c[0]+w*(l+(r-l)*i/I),c[1]+sg*puff*(1-(2*i/I-1)**4)**.5*(.55+.45*math.sin(math.pi*min(1,v*1.1+.1))),c[2]+h*(v-.5)) for i in range(I+1)])
            s.grid(P,lambda u,v,out=out:(.5+out(v)[0]+(out(v)[1]-out(v)[0])*u,v),pid,flip=sg>0)
    def pack(s):
        S=s.size;G=5
        for k0 in np.arange(1.3,.15,-.01):
            R=sorted(range(len(s.P)),key=lambda i:-min(s.P[i][:2]))
            sz={i:(max(4,round(s.P[i][0]*s.d*k0*s.P[i][3])),max(4,round(s.P[i][1]*s.d*k0*s.P[i][3]))) for i in R};pos={};x=y=G;row=0;ok=True
            R=sorted(R,key=lambda i:-min(sz[i]))
            for i in R:
                w,h=sz[i];ro=h>w;a,b=(h,w) if ro else(w,h)
                if x+a+G>S:x=G;y+=row+G;row=0
                if a+2*G>S or y+b+G>S:ok=False;break
                pos[i]=(x,y,ro);x+=a+G;row=max(row,b)
            if ok:break
        assert ok;s.k0=k0;s.pos,s.sz=pos,sz
        su=C.ImageSurface(C.FORMAT_RGB24,S,S);cx=C.Context(su);cx.set_source_rgb(.4,.4,.45);cx.paint();
        for i,(x,y,ro) in pos.items():
            w,h=sz[i];W,H,paint,k,seed=s.P[i]
            t=C.ImageSurface(C.FORMAT_RGB24,w,h);c=C.Context(t);c.scale(w/W,h/H);paint(c,W,H,random.Random(seed))
            a,b=(h,w) if ro else(w,h);cx.save();cx.translate(x,y)
            cx.rectangle(-G//2-1,-G//2-1,a+G+1,b+G+1);cx.clip()
            if ro:cx.translate(a,0);cx.rotate(math.pi/2)
            p=C.SurfacePattern(t);p.set_extend(C.EXTEND_PAD);cx.set_source(p);cx.paint();cx.restore()
        s.img=np.frombuffer(su.get_data(),'u1').reshape(S,S,4)[...,2::-1].copy()
    def uv(s,pid,u,v):
        x,y,ro=s.pos[pid];w,h=s.sz[pid];px,py=min(max(u*w,.6),w-.6),min(max((1-v)*h,.6),h-.6)
        if ro:X,Y=x+h-py,y+px
        else:X,Y=x+px,y+py
        return X/s.size,1-Y/s.size
    def finish(s,name,ao=.65,dist=.22,tint=(.42,.36,.46)):
        import bpy
        s.pack();bpy.ops.wm.read_factory_settings(use_empty=True)
        me=bpy.data.meshes.new(name);me.from_pydata(s.V,[],[f[0] for f in s.F]);ul=me.uv_layers.new(name='UVMap');N=[];k=0
        for f in s.F:
            for (u,v),n in zip(f[1],f[3]):ul.data[k].uv=s.uv(f[2],u,v);N.append(n);k+=1
        assert len(me.loops)==k;me.polygons.foreach_set('use_smooth',[True]*len(me.polygons));me.normals_split_custom_set(N);me.update()
        o=bpy.data.objects.new(name,me);sc=bpy.context.scene;sc.collection.objects.link(o)
        fl=bpy.data.meshes.new('fl');fl.from_pydata([(-9,-9,0),(9,-9,0),(9,9,0),(-9,9,0)],[],[(0,1,2,3)]);fo=bpy.data.objects.new('fl',fl);sc.collection.objects.link(fo)
        mt=bpy.data.materials.new(name);mt.use_nodes=True;im=bpy.data.images.new('ao',s.size//2,s.size//2,float_buffer=True,is_data=True)
        nd=mt.node_tree.nodes.new('ShaderNodeTexImage');nd.image=im;mt.node_tree.nodes.active=nd;me.materials.append(mt)
        sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.samples=24
        w=bpy.data.worlds.new('w');sc.world=w;w.light_settings.distance=dist
        bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.bake(type='AO',margin=4)
        a=np.array(im.pixels[:],'f').reshape(s.size//2,s.size//2,4)[::-1,:,0];import cv2
        a=cv2.resize(cv2.GaussianBlur(np.clip(a,0,1),(0,0),1.0),(s.size,s.size));a=(1-ao)+ao*np.clip(a*1.15,0,1);a=a[...,None]
        T=s.img/255*(np.array(tint)*(1-a)+a);Image.fromarray((np.clip(T,0,1)*255+.5).astype('u1')).save(f'out/{name}.png')
        bpy.data.objects.remove(fo);me.calc_loop_triangles()
        t=np.array([x.vertices[:] for x in me.loop_triangles]);lp=np.array([x.loops[:] for x in me.loop_triangles]).ravel()
        U=np.array([ul.data[i].uv[:] for i in lp],'f');Nn=np.array([me.corner_normals[i].vector[:] for i in lp],'f')
        np.savez(f'out/{name}.npz',V=np.array(s.V),T=t,UV=U,N=Nn)
        vv=np.array(s.V);print('##',name,'tris',len(t),'size',vv.min(0).round(3),vv.max(0).round(3),'dens',round(s.d*s.k0),'px/unit')
        mt.node_tree.nodes.clear();me.materials.clear();me.materials.append(bpy.data.materials.new(name))
        # 同じ場所・同じ法線の頂点をまとめる（重さを減らす）
        bpy.ops.export_scene.fbx(filepath=f'out/{name}.fbx',use_selection=False,object_types={'MESH'},path_mode='STRIP',add_leaf_bones=False)
