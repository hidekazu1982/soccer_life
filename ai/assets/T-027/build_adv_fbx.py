# T-027：ADV 用の2頭身（体 約2万＋髪 w05 約1.2万＋顔の板＋眉の板＋骨11本）を FBX にする。
# adv.py（2026-12-16 試作、ユーザー確認済みの見た目）の「骨と重み」までをそのまま使い、立ちポーズはかけずに書き出す。
import os, bpy
src = open('/home/claude/adv/adv.py', encoding='utf-8').read().split('# ---- 立ちポーズ')[0]
exec(src)
OUT = '/home/claude/t027/out'
for o in bpy.data.objects: print('OBJ', o.name, o.type, (tris(o) if o.type == 'MESH' else ''))
# 名前を Unity で探しやすくする
body.name = 'adv_body'; hair.name = 'adv_hair'; face.name = 'adv_face'; brow.name = 'adv_brow'; ao.name = 'adv_rig'
# 顔と眉の板の絵は Unity で合成するので、仮の絵の名前にする
face.data.materials[0].name = 'adv_face'; brow.data.materials[0].name = 'adv_brow'
for m in body.data.materials: m.name = 'adv_body'
for m in hair.data.materials: m.name = 'adv_hair'
# 絵を書き出す（体・髪）
for o, n in ((body, 'adv_body.png'), (hair, 'adv_hair_w05.png')):
    for m in o.data.materials:
        for nd in m.node_tree.nodes:
            if nd.type == 'TEX_IMAGE' and nd.image:
                im = nd.image; im.filepath_raw = os.path.join(OUT, n); im.file_format = 'PNG'; im.save(); print('TEX', n, im.size[:])
                break
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'adv_w05.fbx'), use_selection=False, object_types={'MESH', 'ARMATURE'},
    axis_forward='-Z', axis_up='Y', path_mode='STRIP', embed_textures=False, apply_unit_scale=True,
    bake_space_transform=False, add_leaf_bones=False, bake_anim=False, use_armature_deform_only=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'adv_w05.blend'))
print('DONE')
