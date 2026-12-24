import bpy,sys,numpy as np
from mathutils import Matrix,Vector
from mathutils.bvhtree import BVHTree
from scipy.spatial import cKDTree
U='/mnt/user-data/uploads/soccer_life/'
def W(o): return np.array([o.matrix_world@v.co for v in o.data.vertices])
def samp(o,n):
    v=W(o); o.data.calc_loop_triangles(); t=np.array([x.vertices[:] for x in o.data.loop_triangles]); a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]
    ar=np.linalg.norm(np.cross(b-a,c-a),axis=1); g=np.random.default_rng(0); i=g.choice(len(a),n,p=ar/ar.sum()); r=np.sqrt(g.random(n))[:,None]; q=g.random(n)[:,None]
    return (1-r)*a[i]+r*(1-q)*b[i]+r*q*c[i]
for c in sys.argv[1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=U+f'Assets/SoccerLife/Resources/Load3D/char2_{c}.fbx')
    lo=[o for o in bpy.data.objects if o.name.startswith('hair2')][0]; lb=[o for o in bpy.data.objects if o.name.startswith('base2')][0]
    L=samp(lo,40000); B=W(lb); print('##',c,'lowbody',B.min(0).round(3),B.max(0).round(3))
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'wigs/hair2_{c}_wig_1k.fbx'); h=[o for o in bpy.data.objects if o.type=='MESH'][0]
    H=samp(h,40000); s=np.mean(np.ptp(L,0)/np.ptp(H,0)); t=L.mean(0)-s*H.mean(0); T=cKDTree(L)
    for _ in range(80):
        X=s*H+t; d,j=T.query(X); k=d<np.percentile(d,85); p,q=H[k],L[j[k]]; pc,qc=p-p.mean(0),q-q.mean(0); s=(pc*qc).sum()/(pc*pc).sum(); t=q.mean(0)-s*p.mean(0)
    d,_=T.query(s*H+t); print('##',c,'scale',round(s,4),'move',t.round(3),'med_mm',round(float(np.median(d))*1000,1),'p95',round(float(np.percentile(d,95))*1000,1))
    M=Matrix(((s,0,0,t[0]),(0,s,0,t[1]),(0,0,s,t[2]),(0,0,0,1)))@h.matrix_world; me=h.data.copy(); me.transform(M)
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=U+'ai/assets/T-032/adv_w05.fbx'); b=bpy.data.objects['adv_body']; bw=[b.matrix_world@v.co for v in b.data.vertices]
    bv=BVHTree.FromPolygons(bw,[p.vertices[:] for p in b.data.polygons]); n=0
    for v in me.vertices:
        if v.co.z<.45: continue
        l,nr,i,ds=bv.find_nearest(v.co)
        if (v.co-l).dot(nr)<.006: v.co=l+nr*.006; n+=1
    hh=bpy.data.objects['adv_hair']; old=hh.data; me.transform(hh.matrix_world.inverted()); me.materials.clear(); me.materials.append(old.materials[0])
    for u in me.uv_layers: u.name='UVMap'
    for p in me.polygons: p.use_smooth=True
    hh.data=me; me.name='adv_hair'
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=f'hairout/adv_{c}.fbx',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    print('##',c,'pushed',n,'tris',len(me.polygons))
    import shutil; shutil.copy(f'wigs/hair2_{c}.png',f'hairout/adv_hair_{c}.png')
