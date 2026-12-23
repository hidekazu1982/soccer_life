import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath='/home/claude/t027/out/adv_w05.fbx')
for o in bpy.data.objects:
    bb=[o.matrix_world @ __import__('mathutils').Vector(c) for c in o.bound_box]
    print(o.name,o.type,o.parent.name if o.parent else None,o.parent_type,o.parent_bone, [round(min(v[i] for v in bb),3) for i in range(3)],[round(max(v[i] for v in bb),3) for i in range(3)], [m.name for m in (o.data.materials if o.type=='MESH' else [])], len(o.vertex_groups) if o.type=='MESH' else [b.name for b in o.data.bones])
