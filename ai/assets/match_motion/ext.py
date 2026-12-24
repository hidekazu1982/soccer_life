import bpy,numpy as np
R='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/'
BN=['hips','spine','head','upperarm.L','forearm.L','upperarm.R','forearm.R','thigh.L','shin.L','thigh.R','shin.R']
def grab(o,bones=True):
    me=o.data;me.calc_loop_triangles();M=np.array(o.matrix_world)
    V=np.empty(len(me.vertices)*3,'f');me.vertices.foreach_get('co',V);V=V.reshape(-1,3)@M[:3,:3].T+M[:3,3]
    n=len(me.loop_triangles);T=np.empty(n*3,'i');me.loop_triangles.foreach_get('vertices',T)
    L=np.empty(n*3,'i');me.loop_triangles.foreach_get('loops',L)
    mi=np.empty(n,'i');me.loop_triangles.foreach_get('material_index',mi)
    uvs=[]
    for ul in me.uv_layers:
        U=np.empty(len(me.loops)*2,'f');ul.data.foreach_get('uv',U);uvs.append(U.reshape(-1,2)[L])
    cn=np.empty(len(me.loops)*3,'f');me.corner_normals.foreach_get('vector',cn);N=cn.reshape(-1,3)[L]@np.linalg.inv(M[:3,:3])
    d=dict(V=V.astype('f'),T=T.reshape(-1,3),mi=mi,UV=uvs[0].astype('f'),N=N.astype('f'),mats=np.array([m.name for m in me.materials]))
    if bones:
        W=np.zeros((len(V),11),'f')
        g={x.index:BN.index(x.name) for x in o.vertex_groups if x.name in BN}
        for i,v in enumerate(me.vertices):
            for e in v.groups:
                if e.group in g: W[i,g[e.group]]=e.weight
        d['W']=W;d['par']=str(o.parent_bone)
    return d
out={}
def load(f):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=f)
    return {o.name:o for o in bpy.data.objects if o.type=='MESH'}
for h in ['m03']:
    o=load(R+'Adv/adv_%s.fbx'%h)
    np.savez('/home/claude/motion/body.npz',**grab(o['adv_body']));np.savez('/home/claude/motion/hair_%s.npz'%h,**grab(o['adv_hair']))
    print([ (k,v.parent_type,v.parent_bone) for k,v in o.items()])
o=load(R+'Load3D/char2_m03.fbx');np.savez('/home/claude/motion/face.npz',**grab(o['face_mask']))
o=load('/mnt/user-data/uploads/soccer_life/ai/assets/T-049/match_pitch.fbx')
for k,v in o.items():
    d=grab(v,False);np.savez('/home/claude/motion/pitch_%s.npz'%k,**d);print(k,d['V'].min(0),d['V'].max(0),d['mats'],len(d['T']))
A='/mnt/user-data/uploads/soccer_life/ai/assets/T-049/'
