import bpy,numpy as np,pickle
A='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/'
out={}
for hs in 'm03 m05 w01 w05 w08 m04 m06 u04 w04 w07 w09 UNI'.split():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=A+('adv_uniform.fbx' if hs=='UNI' else f'adv_{hs}.fbx'))
    for o in bpy.data.objects:
        if o.type!='MESH':continue
        me=o.data;me.calc_loop_triangles();M=np.array(o.matrix_world)
        V=np.array([v.co for v in me.vertices]);V=V@M[:3,:3].T+M[:3,3]
        T=np.array([t.vertices for t in me.loop_triangles]);L=np.array([t.loops for t in me.loop_triangles])
        uv=np.array([u.uv for u in me.uv_layers[0].data]);Q=np.linalg.inv(M[:3,:3]).T
        N=np.array([c.vector for c in me.corner_normals])@Q.T
        out[(hs,o.name)]=dict(V=V,T=T,UV=uv[L],N=N[L])
        if hs in('w05','m03','UNI'):print(hs,o.name,len(V),len(T),V.min(0).round(3),V.max(0).round(3))
pickle.dump(out,open('m.pkl','wb'))
