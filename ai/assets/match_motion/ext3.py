exec(open('ext.py').read().split("out={}")[0])
def load(f):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=f)
    return {o.name:o for o in bpy.data.objects if o.type=='MESH'}
for h in ['w05','w08']: np.savez('hair_%s.npz'%h,**grab(load(R+'Adv/adv_%s.fbx'%h)['adv_hair']))
o=load(R+'Adv/adv_m03.fbx')
for k in('adv_face','adv_brow'):
    d=grab(o[k]);np.savez(k+'.npz',**d);print(k,d['UV'].min(0),d['UV'].max(0))
