exec(open('ext.py').read().split("out={}")[0])
def load(f):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=f)
    return {o.name:o for o in bpy.data.objects if o.type=='MESH'}
for h in ['m05','w01']:
    np.savez('hair_%s.npz'%h,**grab(load(R+'Adv/adv_%s.fbx'%h)['adv_hair']))
o=load('/mnt/user-data/uploads/soccer_life/ai/assets/T-049/match_stand.fbx')
for k,v in o.items():
    d=grab(v,False);np.savez('stand_%s.npz'%k,**d);print(k,d['V'].min(0),d['V'].max(0),d['mats'],len(d['T']))
