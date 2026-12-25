import shot,math
from PIL import Image,ImageDraw,ImageFont
shot.face();W=shot.W
X,Y=(1,0,0),(0,1,0)
def P(*a,**k):
    d={'upperarm.L':(Y,38),'upperarm.R':(Y,-38)};d.update(k.get('d',{}));return d
import poses as Q
IDLE=Q.A;WALK=Q.W1;W2=Q.W2;SIT=Q.SIT;NOD=Q.NOD
def mk(k,h,hc,cs,yaw,pose,name):shot.shot(W+name,k,h,hc,cs,yaw=yaw,pose=pose,w=380,h=480,z=.52,fov=13.6,spp=32);return Image.open(W+name).convert('RGB')
R=[('スタッフのジャージ','track',[('u04',(74,58,48),((36,86,160),(28,34,52),(240,176,32),(244,244,246))),('w01',(96,66,52),((176,32,44),(34,34,40),(244,240,236),(60,60,70)))]),
('スーツ（首元とすそを直した版）','suit',[('u04',(74,58,48),((44,56,92),(44,56,92),(200,40,50),(30,28,32))),('w07',(96,60,50),((40,40,48),(40,40,48),(230,180,40),(26,26,30)))]),
('男性の私服：パーカーとジーンズ','hoodie',[('m05',(48,42,60),((92,128,104),(70,96,150),(250,249,247),(236,236,238))),('u04',(150,104,60),((226,186,92),(58,66,92),(250,249,247),(176,60,52)))]),
('女性の私服：ニットとキュロット','knit',[('w01',(140,92,58),((226,150,140),(92,80,120),(110,60,74),(110,70,50))),('w05',(60,52,66),((240,226,200),(150,96,72),(60,84,130),(70,52,48)))])]
F=lambda s:ImageFont.truetype(FONT,s)
import subprocess;FONT=subprocess.run("fc-list :lang=ja file | head -1 | cut -d: -f1",shell=True,capture_output=True,text=True).stdout.strip()
im=Image.new('RGB',(380*5,4*540),(255,255,255));d=ImageDraw.Draw(im)
for j,(t,k,c) in enumerate(R):
    d.text((20,j*540+14),t,font=F(28),fill=(30,38,60))
    a,b=c
    for i,(q,y,p) in enumerate(((a,0,IDLE),(b,-35,NOD),(a,60,WALK),(b,0,SIT),(a,45,SIT))):im.paste(mk(k,*q,y,p,f'p_{k}_{i}.png'),(i*380,j*540+60))
im.save(W+'v3.png');print(FONT)
