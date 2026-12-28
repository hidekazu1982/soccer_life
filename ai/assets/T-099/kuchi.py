import sys,random; sys.path.insert(0,'/home/claude/fv')
from compose import *
from PIL import ImageDraw,ImageFont
import glob,csv as C
O={r['id']:r for r in C.DictReader(open('/mnt/user-data/uploads/soccer_life/Assets/SoccerLife/Resources/Adv/AdvFaceParts.csv',encoding='utf-8-sig'))}
TD='/mnt/user-data/uploads/soccer_life/ai/assets/T-027/face/'
fp=[f for f in glob.glob('/usr/share/fonts/**/*CJK*old.ttc',recursive=True)][0]; T=lambda s:ImageFont.truetype(fp,s)
# 口 → 段階 0..3 の絵。本人の口は own
CL=[1,3,6,7]; OP=[2,5,4,8]
def frames(m):
    k='smile' if m in(1,5,2) else 'normal'
    if m in CL: return ['own',f'{k}_1',f'{k}_2',f'{k}_3']
    if m==8: return ['normal_0','normal_1','own','own']
    if m==4: return ['normal_0','normal_1','normal_2','own']
    return ['smile_0' if m==5 else 'normal_0',f'{k}_1',f'{k}_2','own']
who={1:('m02','茶',1),3:('m10','紫',3),6:('m05','青',4),7:('m03','金',4),2:('w05','茶',1),5:('w02','緑',3),4:('w04','青',4),8:('w03','灰',7)}
def draw(m,fr):
    e,c,b=who[m]; f=Image.open(F).convert('RGBA'); part(f,'eyes_'+e); part(f,'iris_'+e,[v/160 for v in EC[c]])
    if fr=='own': part(f,f'mouth_{e[0]}{m:02d}')
    else: r=O['mouth_talk_'+fr]; f.alpha_composite(Image.open(TD+f'mouth_talk_{fr}.png').convert('RGBA'),(int(r['x']),int(r['y'])))
    f.alpha_composite(brow(f'brow_{b:02d}',(.62,.42,.3))); bg=Image.new('RGBA',f.size,(249,222,204,255)); bg.alpha_composite(f)
    return bg.crop((92,390,932,1000)).convert('RGB').resize((270,196),Image.LANCZOS)
cache={(m,fr):draw(m,fr) for m in who for fr in set(frames(m)+['own'])}
random.seed(4)
def seq():
    s=[-1]*9; prev=0
    def talk(n):
        o=[];p=0
        for i in range(n):
            ch=[x for x in ((0,1,2,3) if p!=0 else (1,2,3)) if x!=p]; w={0:3,1:3,2:3,3:3}
            if len(o)>=3 and 0 not in o[-3:]: ch=[0]
            p=random.choice(ch); o.append(p)
        return o
    s+=talk(13)+[0]*4+talk(13)+[-1]*12; return s
S=seq(); fr=[]
for t in range(len(S)):
    o=Image.new('RGB',(1160,600),'white'); d=ImageDraw.Draw(o)
    for r,(tt,L,col) in enumerate((('ふだん 閉じている人：話すときに 開く',CL,(40,80,150)),('ふだん 開いている人：話すときに 閉じる',OP,(170,60,90)))):
        y=10+r*295; d.text((20,y),tt,fill=col,font=T(26))
        for i,m in enumerate(L):
            f='own' if S[t]<0 else frames(m)[S[t]]; o.paste(cache[(m,f)],(20+i*285,y+44)); d.text((155+i*285,y+262),f'口 {m}',fill=(60,60,70),font=T(20),anchor='mm')
    d.text((1140,28),'話している' if S[t]>=0 else 'ふだん',fill=(220,90,40) if S[t]>=0 else (120,120,130),font=T(24),anchor='ra' if False else 'rm'); fr.append(o)
P=[f.quantize(128,dither=0) for f in fr]; P[0].save('/home/claude/fv/out/kuchipaku_mihon.gif',save_all=True,append_images=P[1:],duration=80,loop=0,disposal=1)
c=Image.new('RGB',(1160,1800)); [c.paste(fr[[i for i,x in enumerate(S) if x==v][0]],(0,j*600)) for j,v in enumerate((-1,0,3))]; c.save('/tmp/k.png'); print(S)
