import bpy, sys, json
from collections import Counter
def load(p):
    [bpy.data.objects.remove(o) for o in list(bpy.data.objects)]
    bpy.ops.import_scene.fbx(filepath=p)
    out=[]
    for o in bpy.context.scene.objects:
        if o.type!='MESH': out.append((o.name,o.type)); continue
        me=o.data; tris=sum(len(p.vertices)-2 for p in me.polygons)
        import mathutils
        bb=[o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
        xs=[v.x for v in bb]; ys=[v.y for v in bb]; zs=[v.z for v in bb]
        mats=[m.name for m in me.materials if m]
        out.append((o.name, tris, round((min(xs)+max(xs))/2,1), round((min(ys)+max(ys))/2,1), round(max(xs)-min(xs),1), round(max(ys)-min(ys),1), round(min(zs),2), round(max(zs),2), mats, o.parent.name if o.parent else None))
    return out
for p in sys.argv[sys.argv.index('--')+1:]:
    r=load(p); json.dump(r,open(p+'.json','w'),ensure_ascii=False)
    print(p,len(r))
