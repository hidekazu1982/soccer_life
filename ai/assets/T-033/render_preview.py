import bpy,sys,math,random
from mathutils import Vector
import numpy as np
sys.path.insert(0,'/home/claude/isl'); import crowd
a=sys.argv[1:]; out=a[0]; mode=a[1]; lk=tuple(float(v) for v in a[2].split(',')); dist=float(a[3]); tilt=math.radians(float(a[4])); st=[int(c) for c in a[5]]; W=int(a[6]) if len(a)>6 else 1200
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
D='/home/claude/isl/'
TILE=dict(siding='siding',roof_metal='roof',glass_mullion='glass',panel='panel',solar='solar',wood_deck='wood')
def kind(o):
    n=o.name; x,y=o.matrix_world.translation.x,o.matrix_world.translation.y
    if n.startswith('tree'): return 'T'
    if n.split('.')[0] in('plaza_front','plaza_road','plaza2','plaza_path') or (n.split('.')[0]=='plaza' and -10<y<5): return 'W'
    if x>12 and y>0: return 0
    if -20<=x<=12 and y>15: return 1
    if x<-20 and y>15: return 2
    if y<-10 and x<12: return 3
    return 'T'
H={0:0,1:0,2:7,3:-9} if mode=='new' else {0:0,1:0,2:0,3:0}
for lv in (1,2,3):
    before=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=D+f'site_lv{lv}.fbx'); new=[o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update(); G={}
    for o in new:
        if o.type!='MESH': bpy.data.objects.remove(o); continue
        G.setdefault(kind(o),[]).append(o)
    for k,os_ in G.items():
        if k in('T','W'):
            if mode=='new' or lv!=1:
                for o in os_: bpy.data.objects.remove(o)
            else:
                for o in os_:
                    p=o.location; o.location=(20+(p.x-20)*1.5,-14+(p.y+14)*1.5,p.z)
                    if k=='W':
                        o.location.z+={'plaza2':.03,'plaza_path':.06,'plaza_road':.09}.get(o.name.split('.')[0],0); o.scale=(o.scale.x*1.5,o.scale.y*1.5,o.scale.z)
            continue
        if st[k]!=lv:
            for o in os_: bpy.data.objects.remove(o)
            continue
        c=np.array([o.matrix_world@Vector(b) for o in os_ for b in o.bound_box]); m=(c.min(0)+c.max(0))/2
        d=Vector(((m[0]-20)*.5,(m[1]+14)*.5,H[k]))
        for o in os_: o.location=o.location+d
        print('kind',k,'lv',lv,(c.min(0)+np.array(d)).round(1),(c.max(0)+np.array(d)).round(1))
if mode=='new': 
    b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=D+'site_island.fbx')
    for o in list(bpy.data.objects):
        if o.name.startswith('isl_fill_') and st[int(o.name[9])]!=int(o.name[11]): bpy.data.objects.remove(o)
else:
    bpy.ops.mesh.primitive_plane_add(size=900,location=(0,30,-.15)); g=bpy.context.object; m=bpy.data.materials.new('gr'); m.use_nodes=True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.147,.39,.073,1); g.data.materials.append(m)
for m in bpy.data.materials:
    b=m.node_tree.nodes.get('Principled BSDF') if m.node_tree else None
    if not b: continue
    n=m.name.split('.')[0]; nt=m.node_tree
    for l in list(nt.links):
        if l.to_node==b: nt.links.remove(l)
    b.inputs['Roughness'].default_value=1; b.inputs['Specular IOR Level'].default_value=0; b.inputs['Metallic'].default_value=0
    if n in TILE:
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load('/home/claude/isl/tex/site_%s_tile.png'%TILE[n],check_existing=True); nt.links.new(t.outputs[0],b.inputs['Base Color'])
    if n in('glass','roof_clear','net','fence','ballnet'): b.inputs['Alpha'].default_value=.4
# キャラ
P='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Load3D/'
def chars():
    base=[]
    for f,h,fc in(('char2_m01','char2_hair_m01','char2_face_m'),('char2_w01','char2_hair_w01','char2_face_w')):
        b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=P+f+'.fbx'); new=[o for o in bpy.data.objects if o not in b]
        dg=bpy.context.evaluated_depsgraph_get(); L=[]
        for o in new:
            if o.type!='MESH': continue
            me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); L.append((o.name,me))
            print(f,o.name,[m.name for m in me.materials])
            for i,m in enumerate(me.materials):
                q=m.name.lower()+o.name.lower(); tx=h if 'hair' in m.name.lower() else fc if 'face' in m.name.lower() else 'char2_body'
                mm=bpy.data.materials.new(f+tx); mm.use_nodes=True; bb=mm.node_tree.nodes['Principled BSDF']; bb.inputs['Roughness'].default_value=1; bb.inputs['Specular IOR Level'].default_value=0
                t=mm.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(P+tx+'.png',check_existing=True); mm.node_tree.links.new(t.outputs[0],bb.inputs['Base Color'])
                if tx==fc: mm.node_tree.links.new(t.outputs[1],bb.inputs['Alpha'])
                me.materials[i]=mm
        for o in new: bpy.data.objects.remove(o)
        vs=np.array([v.co for _,me in L for v in me.vertices]); base.append((L,vs[:,2].min(),np.ptp(vs[:,2])))
    crowd.r=np.random.default_rng(11); x1,y1=crowd.samp(crowd.A,24); x2,y2=crowd.samp(crowd.B,22)
    x,y=(crowd.new if mode=='new' else crowd.old)(np.r_[x1,x2],np.r_[y1,y2])
    for i in range(len(x)):
        L,z0,h=base[i%2]; s=6*.98/h
        for n,me in L:
            o=bpy.data.objects.new('c',me); o.scale=(s,s,s); o.location=(x[i],y[i],-z0*s); o.rotation_euler.z=random.Random(i).choice([0,.4,-.5,1.3,-1.3]); bpy.context.scene.collection.objects.link(o)
chars()
import cv2
def fix(im,f):
    n=im.size; a=np.empty(n[0]*n[1]*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(-1,4); f(a); im.pixels.foreach_set(a.ravel()); im.update()
def body(a):
    mx=a[:,:3].max(1); mn=a[:,:3].min(1); sat=(mx-mn)/np.maximum(mx,1e-4)>.72; R_,G_,B_=a[:,0].copy(),a[:,1].copy(),a[:,2].copy()
    for cond,c in(((R_>.4)&(B_<.35)&(G_<.35),(.12,.30,.78)),((G_>.4)&(R_<.4),(.95,.95,.95)),((B_>.4)&(R_<.4),(.95,.95,.95)),((R_>.4)&(B_>.4),(.13,.13,.16))): a[sat&cond,:3]=c
for im in bpy.data.images:
    if 'char2_body' in im.name: fix(im,body)
    if 'char2_hair_m01' in im.name: fix(im,lambda a:a.__setitem__((slice(None),slice(0,3)),np.clip(a[:,:3]*np.array([.62,.42,.30])*1.1,0,1)))
    if 'char2_hair_w01' in im.name: fix(im,lambda a:a.__setitem__((slice(None),slice(0,3)),np.clip(a[:,:3]*np.array([1.25,.95,.55])*1.1,0,1)))
sc=bpy.context.scene; cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co
HT=round(W*9/16); sc.render.resolution_x=W; sc.render.resolution_y=HT; cam.sensor_fit='VERTICAL'; cam.angle=math.radians(30); cam.clip_end=3000
t=Vector((lk[0],lk[1],.5)); co.location=t+Vector((0,-dist*math.cos(tilt),dist*math.sin(tilt))); co.rotation_euler=(t-co.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=14; sc.cycles.use_denoising=True; sc.cycles.max_bounces=3; sc.view_settings.view_transform='Standard'
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; nt=w.node_tree; bg=nt.nodes['Background']; bg.inputs[0].default_value=(.62,.74,.95,1); bg.inputs[1].default_value=.65
bg2=nt.nodes.new('ShaderNodeBackground'); bg2.inputs[0].default_value=(.035,.30,.39,1) if mode=='new' else (.34,.60,.89,1); mx=nt.nodes.new('ShaderNodeMixShader'); lp=nt.nodes.new('ShaderNodeLightPath')
nt.links.new(lp.outputs['Is Camera Ray'],mx.inputs[0]); nt.links.new(bg.outputs[0],mx.inputs[1]); nt.links.new(bg2.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],nt.nodes['World Output'].inputs[0])
sun=bpy.data.lights.new('s','SUN'); sun.energy=2.6; sun.color=(1,.95,.86); sun.angle=.03; so=bpy.data.objects.new('s',sun); sc.collection.objects.link(so)
d=Vector((math.sin(math.radians(35)),math.cos(math.radians(35)),-1.4)); so.rotation_euler=d.to_track_quat('-Z','Y').to_euler()
sc.render.image_settings.file_format='JPEG'; sc.render.filepath=out; bpy.ops.render.render(write_still=True)
