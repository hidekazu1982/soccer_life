# 見本：髪型ごとに面を付けて描く
import sys;sys.path[:0]=['/home/claude/wear','/home/claude/season','/home/claude/oni']
import shot,bpy,oni,numpy as np
from mathutils import Vector
from PIL import Image
def addacc(parts,shade=(.70,.66,.78),M=None,tint=(1,1,1)):
    ln=shot.line();PAL={**oni.PAL,**oni.NEW}
    for key,(a,c) in parts.items():
        P=np.concatenate(a);N=np.concatenate(c);me=bpy.data.meshes.new(key);me.from_pydata(P.tolist(),[],[(i,i+1,i+2) for i in range(0,len(P),3)]);me.polygons.foreach_set('use_smooth',[True]*len(me.polygons));me.normals_split_custom_set(N.tolist())
        o=bpy.data.objects.new(key,me);bpy.context.scene.collection.objects.link(o);t=f'/tmp/c_{key}.png';Image.new('RGB',(4,4),tuple(int(int(PAL[key][i:i+2],16)*tint[(i-1)//2]) for i in(1,3,5))).save(t);me.uv_layers.new();o.data.materials.append(shot.mat(key,t,shade=shade))
        # 線
        V,ix=np.unique(np.c_[P].round(5),axis=0,return_inverse=True);nn=np.zeros_like(V);np.add.at(nn,ix.ravel(),N);nn/=np.linalg.norm(nn,axis=1,keepdims=True)+1e-9;m2=bpy.data.meshes.new(key+'l');F=ix.reshape(-1,3)[:,::-1];m2.from_pydata((V+nn*.0032).tolist(),[],[tuple(int(x) for x in f) for f in F if len(set(f.tolist()))==3]);l=bpy.data.objects.new(key+'l',m2);bpy.context.scene.collection.objects.link(l);m2.materials.append(ln)
        if M is not None:o.matrix_world=M@o.matrix_world;l.matrix_world=M@l.matrix_world
if __name__=='__main__':
    s=open('/home/claude/wear/shot.py').read()
    J=[('m05','oni_red',0),('w01','oni_blue',0),('u04','oni_red',-30),('w08','oni_blue',0),('w04','oni_red',20),('m03','oni_blue',150),('m05','oni_red_face',0),('w01','oni_blue_face',25)]
    if len(sys.argv)>1:J=[(h,i,y) for h in oni.HS for i,y in(('oni_red',0),('oni_blue',150))]
    src=s.replace("    a=math.radians(yaw);dist=5","    HOOK()\n    a=math.radians(yaw);dist=5",1);import types;g=types.ModuleType('sh');exec(compile(src,'sh','exec'),g.__dict__)
    n=4;W=Image.new('RGB',(n*360,-(-len(J)//n)*400))
    for k,(h,i,y) in enumerate(J):
        g.HOOK=lambda:addacc(oni.IDS[i](h).parts);f=f'/tmp/o{k}.png'
        g.shot(f,'uniform',h,(74,58,48),((36,86,160),(28,34,52),(250,250,250),(40,40,48)),yaw=y,pose=__import__('poses').A,w=360,h=400,z=.62,fov=13.5,spp=12,elev=.15);W.paste(Image.open(f).convert('RGB'),(k%n*360,k//n*400))
    W.save('prev.png' if len(sys.argv)<2 else 'prevall.png')
