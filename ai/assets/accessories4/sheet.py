from rast import *
from PIL import ImageFont,ImageDraw
import subprocess
fn=subprocess.run("fc-list :lang=ja file | head -1",shell=True,capture_output=True,text=True).stdout.strip().rstrip(':');print(fn)
F=ImageFont.truetype(fn,30) if fn else None
BK=(62,56,66);BR=(92,66,52);GD=(206,164,92);RD=(150,78,64);GY=(140,142,156)
kw=dict(look=(0,0,.775),fov=13.6,W=400,H=440)
rows=[('鹿の角',[('m05',antlers,0,'mouth_m02',BR),('w05',antlers,-28,'mouth_w02',GD)]),('王冠',[('m04',crown,0,'mouth_m02',GD),('w08',crown,28,'mouth_w02',BK)]),
('アヒルのくちばし',[('m03',bill,0,None,BR),('w01',bill,38,None,RD)]),('猫の口 A（口と鼻）',[('w07',None,0,catmouth(0,0),BR),('m06',None,-22,catmouth(3,0),BK)]),('猫の口 B（ひげ付き）',[('w07',None,0,catmouth(0,1),BR),('m06',None,-22,catmouth(3,1),BK)])]
W=Image.new('RGB',(1660,3*510),(255,255,255));d=ImageDraw.Draw(W)
for i,(n,js) in enumerate(rows):
    x,y=(i%2)*830,(i//2)*510;d.text((x+16,y+10),n,font=F,fill=(28,34,60))
    for j,(hs,ac,yw,mo,hc) in enumerate(js):W.paste(render(hs,ac,yw,mo,hc,**kw),(x+10+j*405,y+58))
x,y=830,1020;d.text((x+16,y+10),'猫の口の口パク（4段階）',font=F,fill=(28,34,60))
for k in range(4):W.paste(render('w04',None,0,catmouth(k,0),BR,look=(0,0,.53),fov=5.2,W=200,H=200),(x+10+(k%2)*205+0,y+58+(k//2)*205))
W.save('accessory_samples.png')
