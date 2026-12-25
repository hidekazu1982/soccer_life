# 見本の絵。出来上がった fbx をそのまま読み、Cycles（光なしのトゥーン）で描く
import sys,json,math,bpy,numpy as np
from mathutils import Vector,Quaternion,Matrix
from PIL import Image
A='/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/';W='/home/claude/wear/'
def face():
    f=Image.open(A+'Face/face_base.png').convert('RGBA').resize((1024,1024))
    for n,x,y,w,h in(('mark_blush',249,794,521,52),('eyes_normal',114,562,796,228),('mouth_laugh',434,847,156,117)):
        p=Image.open(A+f'Face/{n}.png').convert('RGBA').resize((w,h),Image.LANCZOS);l=Image.new('RGBA',f.size);l.paste(p,(x,y));f=Image.alpha_composite(f,l)
    q=np.asarray(f).copy();k=np.clip((1023-np.arange(1024))/1023/.06,0,1);q[...,3]=(q[...,3]*k[:,None]).astype('u1');f=Image.fromarray(q);f.save(W+'face.png');l=Image.new('RGBA',(1024,1024));p=Image.open(A+'Face/brow_01.png').convert('RGBA').resize((658,71));l.paste(p,(183,415));l.save(W+'brow.png')
def kit(src,dst,cs,hair=False):
    x=np.asarray(Image.open(src).convert('RGB')).astype('f');r,g,b=x[...,0],x[...,1],x[...,2];mx=x.max(-1);y=x.copy()
    if hair:
        l=x.mean(-1,keepdims=True)/max(1,np.percentile(x.mean(-1),70));y=np.clip(np.array(cs[0],'f')*l,0,255)
    else:
        sat=(mx-x.min(-1))>.55*np.maximum(mx,1)
        for c,k in zip(cs,((r>g*1.8)&(r>b*1.8),(g>r*1.8)&(g>b*1.8),(b>r*1.8)&(b>g*1.8),(r>g*1.8)&(b>g*1.8))):k=k&sat;y[k]=np.array(c,'f')*(mx[k]/255)[:,None]
    Image.fromarray(y.astype('u1')).save(dst)
def mat(name,img,alpha=False,L=(-.45,-.65,.6),toon=True,shade=(.70,.66,.78)):
    m=bpy.data.materials.new(name);m.use_nodes=True;t=m.node_tree;t.nodes.clear();N=t.nodes.new;K=t.links.new
    tx=N('ShaderNodeTexImage');tx.image=bpy.data.images.load(img,check_existing=False);tx.extension='CLIP' if alpha else 'REPEAT';em=N('ShaderNodeEmission');o=N('ShaderNodeOutputMaterial');src=tx.outputs[0]
    if toon:
        g=N('ShaderNodeNewGeometry');d=N('ShaderNodeVectorMath');d.operation='DOT_PRODUCT';d.inputs[1].default_value=Vector(L).normalized();K(g.outputs['Normal'],d.inputs[0])
        r=N('ShaderNodeMapRange');r.inputs[1].default_value=-.06;r.inputs[2].default_value=.02;K(d.outputs['Value'],r.inputs[0])
        mx=N('ShaderNodeMix');mx.data_type='RGBA';mx.inputs[6].default_value=(*shade,1);mx.inputs[7].default_value=(1,1,1,1);K(r.outputs[0],mx.inputs[0])
        mu=N('ShaderNodeMix');mu.data_type='RGBA';mu.blend_type='MULTIPLY';mu.inputs[0].default_value=1;K(src,mu.inputs[6]);K(mx.outputs[2],mu.inputs[7]);src=mu.outputs[2]
    K(src,em.inputs[0]);s=em.outputs[0]
    if alpha:tr=N('ShaderNodeBsdfTransparent');ms=N('ShaderNodeMixShader');K(tx.outputs[1],ms.inputs[0]);K(tr.outputs[0],ms.inputs[1]);K(s,ms.inputs[2]);s=ms.outputs[0]
    K(s,o.inputs[0]);return m
def line():
    m=bpy.data.materials.new('line');m.use_nodes=True;t=m.node_tree;t.nodes.clear();N=t.nodes.new;K=t.links.new;g=N('ShaderNodeNewGeometry');e=N('ShaderNodeEmission');e.inputs[0].default_value=(.05,.028,.03,1);tr=N('ShaderNodeBsdfTransparent');ms=N('ShaderNodeMixShader');o=N('ShaderNodeOutputMaterial');K(g.outputs['Backfacing'],ms.inputs[0]);K(e.outputs[0],ms.inputs[1]);K(tr.outputs[0],ms.inputs[2]);K(ms.outputs[0],o.inputs[0]);return m
def shot(out,kind,hair,hc,cs,yaw=0,pose=None,w=400,h=520,z=.54,fov=15,spp=24,elev=.25,cx=0):
    bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
    bpy.ops.import_scene.fbx(filepath=A+f'adv_{hair}.fbx');rig=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];head={o.name:o for o in bpy.data.objects if o.type=='MESH'};bpy.data.objects.remove(head.pop('adv_body'))
    old=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=W+f'adv_{kind}.fbx');new=set(bpy.data.objects)-old;body=[o for o in new if o.type=='MESH' and o.name.startswith('adv_body')][0];[bpy.data.objects.remove(o) for o in list(new) if o.type=='MESH' and o!=body];new=[o for o in bpy.data.objects if o not in old]
    rig2=[o for o in new if o.type=='ARMATURE'][0]
    kit(W+f'adv_body_{kind}.png',W+'_b.png',cs);kit(A+f'adv_hair_{hair}.png',W+'_h.png',[hc],True)
    for o,m in((body,mat('b',W+'_b.png')),(head['adv_hair'],mat('h',W+'_h.png')),(head['adv_face'],mat('f',W+'face.png',True,toon=False)),(head['adv_brow'],mat('w',W+'brow.png',True,toon=False))):
        o.data.materials.clear();o.data.materials.append(m)
    ln=line()
    for o,th in((body,.0032),(head['adv_hair'],.0040)):
        sx=o.matrix_world.to_scale()[0];o.data.materials.append(ln);s=o.modifiers.new('s','SOLIDIFY');s.thickness=th/sx;s.offset=1;s.use_flip_normals=True;s.use_rim=False;s.material_offset=1
    for r in(rig,rig2):
        for n,v in(pose or {}).items():
            if n=='move':r.location+=Vector(v[0]);continue
            v=v if isinstance(v,list) else [v]
            pb=r.pose.bones[n];R=(r.matrix_world.to_3x3()@pb.bone.matrix_local.to_3x3()).normalized();q=Quaternion()
            for ax,d in v:q=Quaternion(R.inverted()@Vector(ax),math.radians(d))@q
            pb.rotation_mode='QUATERNION';pb.rotation_quaternion=q
    a=math.radians(yaw);dist=5
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;p=Vector((math.sin(a)*dist+cx*math.cos(a),-math.cos(a)*dist+cx*math.sin(a),z+elev));cam.location=p;cam.rotation_euler=(Vector((cx*math.cos(a),cx*math.sin(a),z))-p).to_track_quat('-Z','Y').to_euler();cam.data.sensor_fit='VERTICAL';cam.data.angle=math.radians(fov)
    wd=bpy.data.worlds.new('w');sc.world=wd;wd.use_nodes=True;wd.node_tree.nodes['Background'].inputs[0].default_value=(.85,.88,.94,1)
    sc.render.engine='CYCLES';sc.cycles.samples=spp;sc.cycles.use_denoising=False;sc.cycles.max_bounces=0;sc.cycles.transparent_max_bounces=12;sc.view_settings.view_transform='Standard';sc.render.resolution_x=w;sc.render.resolution_y=h;sc.render.filepath=out;bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    face();N=(30,38,66)
    J=dict(track=[('u04',(74,58,48),((36,86,160),(28,34,52),(240,176,32),(244,244,246))),0],hoodie=[('m05',(48,42,60),((92,128,104),(70,96,150),(250,249,247),(60,60,70))),0],knit=[('w01',(140,92,58),((226,150,140),(92,80,120),(90,60,70),(110,70,50))),0])
    for k in(sys.argv[1:] or J):
        h=J[k][0]
        for i,y in enumerate((0,40,180)):shot(W+f's_{k}_{i}.png',k,*h,yaw=y)
