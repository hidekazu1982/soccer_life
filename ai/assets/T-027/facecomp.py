import os
import json,numpy as np
from PIL import Image
SK=(249,222,204)
EM=json.load(open('/home/claude/face4/meta.json')); BM=json.load(open('/home/claude/face6/meta.json')); MM=json.load(open('/home/claude/face5/meta.json'))
def tint(im,rgb,eye=None):
    a=np.array(im).astype(float); L=a[...,:3].mean(-1); sat=a[...,:3].max(-1)-a[...,:3].min(-1)
    m=(sat<22)&(L>55)&(L<215)&(a[...,3]>0)
    if eye:
        yy,xx=np.mgrid[0:a.shape[0],0:a.shape[1]]; m&=(((xx-eye[0])/(a.shape[1]*0.3))**2+((yy-eye[1])/(a.shape[0]*0.48))**2)<=1
    k=(L/160.0)[...,None]; c=np.clip(np.array(rgb)[None,None,:]*k,0,255); a[...,:3][m]=c[m]; return Image.fromarray(a.astype(np.uint8))
def pair(c,im,w,h,ax,ay,cx,cy,X,left,im2=None):
    im=im.resize((round(w),round(h)),Image.LANCZOS); w,h=im.size
    im2=im2.resize((w,h),Image.LANCZOS) if im2 is not None else im   # 画面の右側の目だけ別の絵（ウインクなど）
    if left: c.alpha_composite(im,(round(cx-X-ax),round(cy-ay))); c.alpha_composite(im2.transpose(Image.FLIP_LEFT_RIGHT),(round(cx+X-(w-ax)),round(cy-ay)))
    else: c.alpha_composite(im,(round(cx+X-ax),round(cy-ay))); c.alpha_composite(im.transpose(Image.FLIP_LEFT_RIGHT),(round(cx-X-(w-ax)),round(cy-ay)))
yy,xx=np.mgrid[0:2048,0:2048]; r=np.sqrt(((xx-1024)/1000)**2+((yy-1450)/620)**2); AL=(np.clip((1.0-r)/0.18,0,1)*255).astype(np.uint8)
cfg=dict(eye='eye2_w05',brow=__import__('os').environ.get('BROW','brow2_01'),mouth='mouth2_02',eye_x=400,eye_y=1372,eye_width=620,eye_stretch=1,brow_x=412,brow_y=int(__import__('os').environ.get('BROWY','900')),brow_scale=1.0122,mouth_y=1800,mouth_scale=0.7428)
parts=Image.new('RGBA',(2048,2048),(0,0,0,0)); c=Image.new('RGBA',(2048,2048),SK+(255,))
# 頬の赤み（いつも入れる。2026-12-16 ユーザー指定）：目の下に薄いピンクのぼかし
if os.environ.get('NOBLUSH')!='1':
    _yy,_xx=np.mgrid[0:2048,0:2048].astype(np.float32); _bl=np.zeros((2048,2048),np.float32)
    for _cx in (1024-430,1024+430):
        _r=np.sqrt(((_xx-_cx)/230)**2+((_yy-1640)/120)**2); _bl=np.maximum(_bl,np.clip(1-_r,0,1)**1.6)
    _a=(_bl*float(os.environ.get('BLUSH','0.45'))*255).astype(np.uint8)
    _p=np.zeros((2048,2048,4),np.uint8); _p[...,0]=255; _p[...,1]=128; _p[...,2]=140; _p[...,3]=_a
    c.alpha_composite(Image.fromarray(_p))
k=cfg['eye']; mt=EM[k]; s=cfg['eye_width']/mt['w']
EYEIMG=os.environ.get('EYEIMG'); EYEOVER=os.environ.get('EYEOVER')
_eim=Image.open(EYEIMG).convert('RGBA') if EYEIMG else tint(Image.open(f'/home/claude/face4/{k}.png'),(95,60,40),(mt['ax'],mt['ay']))
if EYEOVER: _eim.alpha_composite(Image.open(EYEOVER).convert('RGBA'))
_eim2=None
if os.environ.get('EYEIMG_R'):
    _eim2=Image.open(os.environ['EYEIMG_R']).convert('RGBA') if os.environ['EYEIMG_R']!='base' else tint(Image.open(f'/home/claude/face4/{k}.png'),(95,60,40),(mt['ax'],mt['ay']))
pair(c,_eim,mt['w']*s,mt['h']*s*cfg['eye_stretch'],mt['ax']*s,mt['ay']*s*cfg['eye_stretch'],1024,cfg['eye_y'],cfg['eye_x'],True,_eim2)
k=cfg['brow']; mt=BM[k]; w=mt['w']*cfg['brow_scale']; h=mt['h']*cfg['brow_scale']
import os
def browtint(im,rgb):
    # 眉：線も含めて全部を眉の色で塗り直す。暗い線は眉の色の LINE 倍（1に近いほど線が目立たない）、青い縁も消える
    a=np.array(im).astype(float); L=a[...,:3].mean(-1); LINE=float(os.environ.get('BLINE','0.86'))
    k=np.maximum(L/160.0, LINE)[...,None]; a[...,:3]=np.clip(np.array(rgb)[None,None,:]*k,0,255)
    er=int(os.environ.get('BERODE','2'))
    if er:
        from scipy.ndimage import grey_erosion
        a[...,3]=grey_erosion(a[...,3],size=(2*er+1,2*er+1))
    return Image.fromarray(a.astype(np.uint8))
BR=Image.new('RGBA',(2048,2048),(0,0,0,0)); pair(BR,browtint(Image.open(f'/home/claude/face6/{k}.png'),tuple(float(x) for x in os.environ['BROWRGB'].split(',')) if os.environ.get('BROWRGB') else tuple(255*float(x)*0.65 for x in os.environ.get('HAIR','0.78,0.54,0.40').split(','))),w,h,w/2,h/2,1024,cfg['brow_y'],cfg['brow_x'],False); BR.save('/home/claude/adv/brow_adv_w.png')   # 眉は別の板（前髪に透かす）
k=cfg['mouth']; mt=MM[k]; w,h=round(mt['w']*cfg['mouth_scale']),round(mt['h']*cfg['mouth_scale'])
MI=os.environ.get('MOUTHIMG')
if MI:
    _m=Image.open(MI).convert('RGBA'); c.alpha_composite(_m,(1024-_m.size[0]//2,cfg['mouth_y']-_m.size[1]//2+int(os.environ.get('MOUTHDY','0'))))
else: c.alpha_composite(Image.open(f'/home/claude/face5/{k}.png').resize((w,h),Image.LANCZOS),(1024-w//2,cfg['mouth_y']-h//2))
if os.environ.get('FACEOVER'): c.alpha_composite(Image.open(os.environ['FACEOVER']).convert('RGBA'))
a=np.array(c); diff=np.abs(a[...,:3].astype(int)-np.array(SK)).max(-1); PA=np.clip(diff*4,0,255).astype(np.uint8); a[...,3]=np.maximum(AL,PA); Image.fromarray(a).save(os.environ.get('FACEOUT','/home/claude/adv/face_adv_w.png'))
