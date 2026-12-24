# 見本の絵。python3 render_preview.py 出力.jpg {match|wide|net}   （キャラは Assets/SoccerLife/Resources/Load3D の char2_* を借りる）
import bpy,sys,math,os,random
import numpy as np
from mathutils import Vector
H=os.path.dirname(os.path.abspath(__file__)); P=os.environ.get('LOAD3D','/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Load3D/')
out,mode=sys.argv[1:3]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=H+'/match_pitch.fbx',axis_forward='Z',axis_up='Y',use_manual_orientation=True)
sc=bpy.context.scene
bpy.ops.import_scene.fbx(filepath=H+'/match_stand.fbx',axis_forward='Z',axis_up='Y',use_manual_orientation=True)
for m in bpy.data.materials:
    m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=1; b.inputs['Specular IOR Level'].default_value=0; b.inputs['Metallic'].default_value=0; b.inputs['Alpha'].default_value=1
    if m.name.startswith('pitch') and m.name!='pitch_line':
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(H+'/pitch_grass.png',check_existing=True)
        x=nt.nodes.new('ShaderNodeVectorMath'); x.operation='MULTIPLY'; x.inputs[1].default_value=b.inputs['Base Color'].default_value[:3]
        nt.links.new(t.outputs[0],x.inputs[0]); nt.links.new(x.outputs[0],b.inputs['Base Color'])
    if m.name=='goal_net':
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(H+'/goal_net.png'); nt.links.new(t.outputs[1],b.inputs['Alpha'])
HOME,AWAY=(.0,.10,.55),(.62,.02,.03)
for n in('stand_seat','stand_club1'): bpy.data.materials[n].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*HOME,1)
def tex(nt,f):
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(H+'/'+f,check_existing=True); return t
nt=bpy.data.materials['ad_board'].node_tree; nt.links.new(tex(nt,'ad_board.png').outputs[0],nt.nodes['Principled BSDF'].inputs['Base Color'])
for n,cl in(('crowd_home',HOME),('crowd_away',AWAY)):      # Unity の MatchCrowd シェーダーと同じ考え方（光の影響なし）
    nt=bpy.data.materials[n].node_tree; t=tex(nt,'match_crowd.png'); k=tex(nt,'match_crowd_mask.png'); k.image.colorspace_settings.name='Non-Color'
    mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['B'].default_value=(*cl,1) if 0 else (*cl,1)
    nt.links.new(k.outputs[0],mx.inputs['Factor']); nt.links.new(t.outputs[0],mx.inputs['A']); e=nt.nodes.new('ShaderNodeEmission'); e.inputs[1].default_value=1; hz=nt.nodes.new('ShaderNodeMix'); hz.data_type='RGBA'; hz.inputs['Factor'].default_value=.34; hz.inputs['B'].default_value=(.055,.084,.18,1); nt.links.new(mx.outputs['Result'],hz.inputs['A']); nt.links.new(hz.outputs['Result'],e.inputs[0])
    tr=nt.nodes.new('ShaderNodeBsdfTransparent'); ms=nt.nodes.new('ShaderNodeMixShader'); nt.links.new(t.outputs[1],ms.inputs[0]); nt.links.new(tr.outputs[0],ms.inputs[1]); nt.links.new(e.outputs[0],ms.inputs[2]); nt.links.new(ms.outputs[0],nt.nodes['Material Output'].inputs[0])
cw=bpy.data.objects['match_crowd'].data; u1,u2=cw.uv_layers[0].data,cw.uv_layers[1].data; FILL,CHEER=float(os.environ.get('FILL','.95')),float(os.environ.get('CHEER','0'))
for p in cw.polygons:
    ph,fi=u2[p.loop_start].uv
    if fi>FILL:
        for v in p.vertices: cw.vertices[v].co=(0,0,-50)
    elif CHEER and (ph*7.3)%1<CHEER:
        for l in p.loop_indices: u1[l].uv.y+=.5
        j=abs(math.sin(ph*6.283))*.22
        for v in p.vertices: cw.vertices[v].co.z+=j
def char(f,hair,face,x,y,rot,shirt,run=0,hc=(1,1,1),gk=False):
    b4=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=P+f+'.fbx'); new=[o for o in bpy.data.objects if o not in b4]
    arm=[o for o in new if o.type=='ARMATURE'][0]
    from mathutils import Matrix
    def rb(n,ax,deg):
        pb=arm.pose.bones[n]; bpy.context.view_layer.update(); h=pb.matrix.translation.copy()
        pb.matrix=Matrix.Translation(h)@Matrix.Rotation(math.radians(deg),4,ax)@Matrix.Translation(-h)@pb.matrix; bpy.context.view_layer.update()
    if gk: rb('upperarm.L','Y',-55); rb('upperarm.R','Y',55); rb('thigh.L','Y',-14); rb('thigh.R','Y',14)
    else:
        for s,k in(('L',1),('R',-1)):
            rb('upperarm.'+s,'X',k*run*1.0); rb('thigh.'+s,'X',-k*run)
            if k*run<0: rb('shin.'+s,'X',abs(run)*1.3)
    for o in new:
        if o.type!='MESH': continue
        for i,m in enumerate(o.data.materials):
            tx=hair if 'hair' in o.name else face if 'face' in o.name else 'char2_body'
            mm=bpy.data.materials.new('c'); mm.use_nodes=True; nt=mm.node_tree; bb=nt.nodes['Principled BSDF']; bb.inputs['Roughness'].default_value=1; bb.inputs['Specular IOR Level'].default_value=0
            im=bpy.data.images.load(P+tx+'.png'); n=im.size[0]*im.size[1]*4; a=np.empty(n,np.float32); im.pixels.foreach_get(a); a=a.reshape(-1,4)
            if tx=='char2_body':
                mx=a[:,:3].max(1); mn=a[:,:3].min(1); sat=(mx-mn)/np.maximum(mx,1e-4)>.72; r,g,bl=a[:,0].copy(),a[:,1].copy(),a[:,2].copy()
                for cond,c in(((r>.4)&(bl<.35)&(g<.35),shirt),((g>.4)&(r<.4),(.95,.95,.95)),((bl>.4)&(r<.4),(.95,.95,.95)),((r>.4)&(bl>.4),(.13,.13,.16))): a[sat&cond,:3]=c
            elif tx==hair: a[:,:3]=np.clip(a[:,:3]*np.array(hc),0,1)
            im.pixels.foreach_set(a.ravel()); im.update()
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=im; nt.links.new(t.outputs[0],bb.inputs['Base Color'])
            if tx==face: nt.links.new(t.outputs[1],bb.inputs['Alpha'])
            o.data.materials[i]=mm
    arm.rotation_mode='XYZ'; arm.rotation_euler=(0,0,math.radians(rot)); arm.location=(x,y,0)
BL,RD,GK=(.12,.30,.78),(.80,.13,.16),(.95,.75,.15); BR,GO,DK=(.68,.46,.33),(1.3,1.0,.6),(.4,.36,.38)
M=('char2_m','char2_hair_m','char2_face_m'); W=('char2_w','char2_hair_w','char2_face_w')
def ball(x,y,z=.11):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.11,location=(x,y,z),segments=24,ring_count=12); o=bpy.context.object
    m=bpy.data.materials.new('ball'); m.use_nodes=True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.95,.95,.95,1); o.data.materials.append(m)
if mode!='net':
    char(*W,14.2,-.6,65,BL,24,GO); char(*M,11.6,1.6,75,BL,-22,BR); char(*W,10.2,-2.6,70,BL,20,DK)
    char(*M,16.3,.5,-65,RD,-14,DK); char(*M,17.3,-2.4,-70,RD,18,GO); char(*M,20.4,0,-80,GK,0,BR,gk=True); ball(14.75,-.85)
    if mode=='wide':
        for i,(x,y) in enumerate([(-20.4,0),(-9,-7),(-10,0),(-9,7),(-2,-9),(-1,3),(3,-5),(4,8),(12,-8),(12,8),(-14,-3),(7,1)]): char(*(M if i%3 else W),x,y,80 if i%2 else -80,BL if i%2 else RD,20*(-1)**i,(BR,GO,DK)[i%3])
else:
    bpy.data.objects['goal_right_net'].data.shape_keys.key_blocks['bulge_near'].value=1; ball(22.45,-1.25,.95); char(*M,20.5,.7,-80,GK,0,BR,gk=True)
cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co; cam.sensor_fit='VERTICAL'
t,p,fov={'match':((17.0,.2,1.25),(15.2,-15.2,4.3),30),'wide':((0,1.5,0),(0,-46,33),36),'net':((21.4,0,.85),(16.0,-6.6,2.6),30)}[mode]
t,p=Vector(t),Vector(p); co.location=p; co.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); cam.angle=math.radians(fov)
sc.render.engine='CYCLES'; sc.cycles.samples=28; sc.cycles.use_denoising=True; sc.cycles.max_bounces=3; sc.cycles.transparent_max_bounces=48; sc.view_settings.view_transform='Standard'; sc.render.resolution_x,sc.render.resolution_y=1280,720
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; nt=w.node_tree; bg=nt.nodes.get('Background') or nt.nodes.new('ShaderNodeBackground'); bg.inputs[0].default_value=(.62,.74,.95,1); bg.inputs[1].default_value=.6
bg2=nt.nodes.new('ShaderNodeBackground'); bg2.inputs[0].default_value=(.36,.62,.88,1); mx=nt.nodes.new('ShaderNodeMixShader'); lp=nt.nodes.new('ShaderNodeLightPath'); ou=nt.nodes.get('World Output') or nt.nodes.new('ShaderNodeOutputWorld')
nt.links.new(lp.outputs['Is Camera Ray'],mx.inputs[0]); nt.links.new(bg.outputs[0],mx.inputs[1]); nt.links.new(bg2.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],ou.inputs[0])
sun=bpy.data.lights.new('s','SUN'); sun.energy=2.3; sun.color=(1,.95,.86); sun.angle=.03; so=bpy.data.objects.new('s',sun); sc.collection.objects.link(so)
so.rotation_euler=Vector((.45,.45,-1.4)).to_track_quat('-Z','Y').to_euler()
sc.render.image_settings.file_format='JPEG'; sc.render.image_settings.quality=92; sc.render.filepath=out; bpy.ops.render.render(write_still=True)
