# adv_w05.fbx の体をスーツに差し替えて、体と骨だけの adv_suit.fbx を書き出す
import sys;sys.path.insert(0,'/home/claude/suit')
import bpy,numpy as np,suit
m,t=suit.assemble();t.save('/home/claude/suit/adv_body_suit.png')
BN=['hips','spine','head','upperarm.L','forearm.L','upperarm.R','forearm.R','thigh.L','shin.L','thigh.R','shin.R']
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/adv_w05.fbx')
b=bpy.data.objects['adv_body'];I=np.array(b.matrix_world.inverted());V=m['V']@I[:3,:3].T+I[:3,3];R=np.array(b.matrix_world)[:3,:3]
mat=b.data.materials[0];me=bpy.data.meshes.new('adv_body');T=m['T'].astype(int)
# 1 つの三角形に同じ点が 2 つ入っていたら外す
ok=(T[:,0]!=T[:,1])&(T[:,1]!=T[:,2])&(T[:,0]!=T[:,2]);T=T[ok];K=np.repeat(ok,3);N=m['N'][K]@R;N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-12;U=m['UV'][K]
me.from_pydata(V.tolist(),[],T.tolist());uv=me.uv_layers.new(name='UVMap')
order=np.empty(len(me.loops),'i');me.loops.foreach_get('vertex_index',order);assert (order==T.ravel()).all()
uv.data.foreach_set('uv',U.astype('f').ravel());me.materials.append(mat)
for p in me.polygons:p.use_smooth=True
me.normals_split_custom_set(N.tolist());me.validate(clean_customdata=False)
names=[g.name for g in b.vertex_groups];b.vertex_groups.clear();b.data=me
W=m['W'];
for i,n in enumerate(BN):
    g=b.vertex_groups.new(name=n);k=np.nonzero(W[:,i]>.004)[0]
    for j in k:g.add([int(j)],float(W[j,i]),'REPLACE')
for o in list(bpy.data.objects):
    if o.type=='MESH' and o.name!='adv_body':bpy.data.objects.remove(o)
bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath='/home/claude/suit/adv_suit.fbx',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
print('##',names,len(me.vertices),len(me.polygons),[(o.name,o.type) for o in bpy.data.objects])
