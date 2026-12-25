import bpy,sys,glob,shutil,numpy as np,os
from mathutils import Matrix
from mathutils.bvhtree import BVHTree
from scipy.spatial import cKDTree
U='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/';os.makedirs('out',exist_ok=True)
def verts(o):
    v=np.empty(len(o.data.vertices)*3,'f');o.data.vertices.foreach_get('co',v);M=np.array(o.matrix_world);return v.reshape(-1,3)@M[:3,:3].T+M[:3,3]
def samp(o,n):
    v=verts(o);o.data.calc_loop_triangles();t=np.empty(len(o.data.loop_triangles)*3,'i');o.data.loop_triangles.foreach_get('vertices',t);t=t.reshape(-1,3);a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]
    ar=np.linalg.norm(np.cross(b-a,c-a),axis=1);g=np.random.default_rng(0);i=g.choice(len(a),n,p=ar/ar.sum());r=np.sqrt(g.random(n))[:,None];q=g.random(n)[:,None]
    return (1-r)*a[i]+r*(1-q)*b[i]+r*q*c[i]
imp=lambda f:bpy.ops.import_scene.fbx(filepath=f)
for c in sys.argv[1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True);imp(U+f'Load3D/char2_{c}.fbx')
    L=samp([o for o in bpy.data.objects if o.name.startswith('hair2')][0],40000)
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    imp(glob.glob(f'src_{c}/**/*.fbx',recursive=True)[0])
    ms=[o for o in bpy.data.objects if o.type=='MESH'];h=max(ms,key=lambda o:verts(o)[:,2].min())
    H=samp(h,40000);s=np.mean(np.ptp(L,0)/np.ptp(H,0));t=L.mean(0)-s*H.mean(0);T=cKDTree(L)
    for _ in range(80):
        X=s*H+t;d,j=T.query(X);k=d<np.percentile(d,85);p,q=H[k],L[j[k]];pc,qc=p-p.mean(0),q-q.mean(0);s=(pc*qc).sum()/(pc*pc).sum();t=q.mean(0)-s*p.mean(0)
    d,_=T.query(s*H+t);print('##',c,'med_mm',round(float(np.median(d))*1000,1),'p95',round(float(np.percentile(d,95))*1000,1))
    M=Matrix(((s,0,0,t[0]),(0,s,0,t[1]),(0,0,s,t[2]),(0,0,0,1)))@h.matrix_world
    bpy.ops.object.select_all(action='DESELECT');h.select_set(True);bpy.context.view_layer.objects.active=h
    # 同じ場所の点をまとめてから減らす
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.remove_doubles(threshold=1e-7);bpy.ops.object.mode_set(mode='OBJECT')
    m=h.modifiers.new('d','DECIMATE');m.ratio=12000/len(h.data.polygons);m.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier='d')
    me=h.data.copy();me.transform(M)
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    imp(U+'Adv/adv_w05.fbx');b=bpy.data.objects['adv_body'];bw=[b.matrix_world@v.co for v in b.data.vertices];bv=BVHTree.FromPolygons(bw,[p.vertices[:] for p in b.data.polygons]);n=0
    for v in me.vertices:
        if v.co.z<.45:continue
        l,nr,i,ds=bv.find_nearest(v.co)
        if (v.co-l).dot(nr)<.006 and ds<.06:v.co=l+nr*.006;n+=1
    hh=bpy.data.objects['adv_hair'];old=hh.data;me.transform(hh.matrix_world.inverted());me.materials.clear();me.materials.append(old.materials[0])
    for u in me.uv_layers:u.name='UVMap'
    for p in me.polygons:p.use_smooth=True
    hh.data=me;me.name='adv_hair';bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=f'out/adv_{c}.fbx',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    print('##',c,'pushed',n,'tris',len(me.polygons),'verts',len(me.vertices));shutil.copy(U+f'Load3D/char2_hair_{c}.png',f'out/adv_hair_{c}.png')
