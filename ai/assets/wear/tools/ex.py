import bpy,numpy as np
BN=['hips','spine','head','upperarm.L','forearm.L','upperarm.R','forearm.R','thigh.L','shin.L','thigh.R','shin.R']
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/adv_w05.fbx')
for o in bpy.data.objects:print('##',o.name,o.type,len(o.data.polygons) if o.type=='MESH' else '',[m.name for m in o.data.materials] if o.type=='MESH' else '')
b=bpy.data.objects['adv_body'];M=np.array(b.matrix_world);me=b.data;n=len(me.vertices)
V=np.empty(n*3);me.vertices.foreach_get('co',V);V=V.reshape(-1,3)@M[:3,:3].T+M[:3,3]
T=np.empty(len(me.loops),'i');me.loops.foreach_get('vertex_index',T)
N=np.array([c.vector for c in me.corner_normals])@np.linalg.inv(M[:3,:3]);N/=np.linalg.norm(N,axis=1,keepdims=True)
U=np.empty(len(me.loops)*2);me.uv_layers[0].data.foreach_get('uv',U)
W=np.zeros((n,11));g={x.index:BN.index(x.name) for x in b.vertex_groups if x.name in BN}
for v in me.vertices:
    for q in v.groups:
        if q.group in g:W[v.index,g[q.group]]=q.weight
print('##',V.min(0),V.max(0),len(T)//3,W.sum(1).min())
np.savez('/home/claude/motion/body.npz',V=V,T=T.reshape(-1,3),N=N,UV=U.reshape(-1,2),W=W)
a=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
for q in a.data.bones:print('##',q.name,np.round(np.array(a.matrix_world@q.head_local),3),np.round(np.array(a.matrix_world@q.tail_local),3))
