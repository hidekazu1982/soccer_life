import bpy, sys, math
from mathutils import Vector
f=sys.argv[sys.argv.index('--')+1]; out=sys.argv[sys.argv.index('--')+2]; mode=sys.argv[sys.argv.index('--')+3]
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=f)
for o in list(bpy.data.objects):
    if o.type in ('CAMERA','LIGHT'): bpy.data.objects.remove(o)
# ground
bpy.ops.mesh.primitive_plane_add(size=600, location=(0,0,-0.05))
g=bpy.context.object; m=bpy.data.materials.new('g'); m.diffuse_color=(0.56,0.8,0.42,1); g.data.materials.append(m)
for m in bpy.data.materials:
    try:
        b=m.node_tree.nodes.get('Principled BSDF'); c=b.inputs['Base Color'].default_value
        if m.name.split('.')[0] in ('siding','roof_metal','glass_mullion','panel','solar','wood_deck'):
            c=dict(siding=(0.86,0.84,0.8,1),roof_metal=(0.55,0.58,0.62,1),glass_mullion=(0.55,0.7,0.82,1),panel=(0.8,0.8,0.82,1),solar=(0.2,0.25,0.4,1),wood_deck=(0.6,0.45,0.3,1))[m.name.split('.')[0]]
        m.diffuse_color=tuple(c)
        for l in list(m.node_tree.links):
            if l.to_node==b and l.to_socket.name=='Base Color': m.node_tree.links.remove(l)
        b.inputs['Base Color'].default_value=tuple(c)
        b.inputs['Roughness'].default_value=0.8
    except Exception: pass
mg=bpy.data.materials['g']; mg.use_nodes=True; mg.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(0.56,0.8,0.42,1)
cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); bpy.context.scene.collection.objects.link(co)
if mode=='game':
    t=Vector(tuple(float(v) for v in sys.argv[sys.argv.index('--')+4].split(','))) if len(sys.argv)>sys.argv.index('--')+4 else Vector((20,-14,0)); dist=float(sys.argv[sys.argv.index('--')+5]) if len(sys.argv)>sys.argv.index('--')+5 else 100; tilt=math.radians(35); cam.angle_y=math.radians(30)
    co.location=t+Vector((0,-dist*math.cos(tilt),dist*math.sin(tilt)))
else:
    t=Vector((0,8,0)); co.location=Vector((0,-110,150)); cam.angle=math.radians(50)
d=t-co.location; co.rotation_euler=d.to_track_quat('-Z','Y').to_euler()
bpy.context.scene.camera=co
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=12; sc.cycles.use_denoising=False
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0.62,0.8,0.95,1); w.node_tree.nodes['Background'].inputs[1].default_value=0.6
sun=bpy.data.lights.new('s','SUN'); sun.energy=3.5; so=bpy.data.objects.new('s',sun); so.rotation_euler=(math.radians(40),math.radians(15),math.radians(-30)); sc.collection.objects.link(so)
sc.render.resolution_x=1200; sc.render.resolution_y=675 if mode=='game' else 750
sc.render.filepath=out; bpy.ops.render.render(write_still=True)
