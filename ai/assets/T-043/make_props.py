import bpy,glob
from mathutils import Vector,Matrix
from PIL import Image
S={'prop_bench':(glob.glob('bench_x/*/*.fbx')[0],1.75),'prop_table':('table.glb',1.5),'prop_grill':('grill.glb',1.0),'prop_ballbox':('ballbox.glb',0.7)}
for n,(f,w) in S.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.gltf if f.endswith('glb') else bpy.ops.import_scene.fbx)(filepath=f)
    o=[o for o in bpy.data.objects if o.type=='MESH'][0]
    if n!='prop_bench':
        mat=o.material_slots[0].material; nt=mat.node_tree
        p=[x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'][0]
        l=p.inputs['Base Color'].links[0].from_node
        while l.type!='TEX_IMAGE': l=[i.links[0].from_node for i in l.inputs if i.links][0]
        im=l.image; im.filepath_raw=f'/tmp/{n}.png'; im.file_format='PNG'; im.save(); src=f'/tmp/{n}.png'
    else: src=glob.glob('bench_x/*/*texture.png')[0]
    Image.open(src).convert('RGB').resize((1024,1024),Image.LANCZOS).save(f'out/{n}.png')
    mw=o.matrix_world.copy(); o.parent=None; o.data.transform(mw); o.matrix_world=Matrix()
    bpy.context.view_layer.objects.active=o; o.select_set(True)
    t=len(o.data.loop_triangles) or (o.data.calc_loop_triangles() or len(o.data.loop_triangles))
    if t>3100:
        m=o.modifiers.new('d','DECIMATE'); m.ratio=3000/t; bpy.ops.object.modifier_apply(modifier='d')
    vs=[v.co for v in o.data.vertices]
    lo=Vector(min(v[i] for v in vs) for i in range(3)); hi=Vector(max(v[i] for v in vs) for i in range(3))
    s=w/(hi.x-lo.x)
    o.data.transform(Matrix.Scale(s,4)@Matrix.Translation(Vector((-(lo.x+hi.x)/2,-(lo.y+hi.y)/2,-lo.z))))
    for x in list(bpy.data.objects):
        if x is not o: bpy.data.objects.remove(x)
    o.name=o.data.name=n; o.data.materials.clear(); mt=bpy.data.materials.new(n); o.data.materials.append(mt)
    bpy.ops.object.shade_smooth()
    o.data.calc_loop_triangles(); print('##',n,len(o.data.loop_triangles),[round(x*s,3) for x in hi-lo])
    bpy.ops.export_scene.fbx(filepath=f'out/{n}.fbx',use_selection=False,object_types={'MESH'},path_mode='STRIP',add_leaf_bones=False)
