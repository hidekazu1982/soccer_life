# 髪から耳が突き出る所だけ、まわりの髪を外へふくらませる
import bpy,sys,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
c=sys.argv[1];bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=f'out/adv_{c}.fbx')
b=bpy.data.objects['adv_body'];h=bpy.data.objects['adv_hair'];M=h.matrix_world;W=np.array([M@v.co for v in h.data.vertices]);F=[p.vertices[:] for p in h.data.polygons]
E=np.array([b.matrix_world@v.co for v in b.data.vertices]);E=E[(abs(E[:,0])>.255)&(E[:,2]>.45)&(E[:,2]<.75)];print('##ear',len(E),E.min(0),E.max(0))
for it in range(8):
    t=BVHTree.FromPolygons([Vector(w) for w in W],F);n=0;D=np.zeros(len(W))
    for e in E:
        s=np.sign(e[0]);l,_,_,d=t.ray_cast(Vector((s*1.,e[1],e[2])),Vector((-s,0,0)))
        if l is None or abs(l.x)<.2:continue
        g=abs(e[0])+.008-abs(l.x)
        if g>0:
            n+=1;r=np.linalg.norm(W[:,1:]-e[1:],axis=1);k=np.exp(-(r/.035)**2)*((W[:,0]*s)>.2);D=np.maximum(D,g*k*1.1)
    print('##',it,n,D.max().round(4))
    if not n:break
    W[:,0]+=np.sign(W[:,0])*D
I=M.inverted()
for v,w in zip(h.data.vertices,W):v.co=I@Vector(w)
bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=f'out/adv_{c}.fbx',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
