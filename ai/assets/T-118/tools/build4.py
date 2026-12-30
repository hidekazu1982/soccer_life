import struct,csv
from rast import *
O='/mnt/user-data/outputs/T-118/';import os;os.makedirs(O,exist_ok=True)
HS='m03 m05 w01 w05 w08 m04 m06 u04 w04 w07 w09'.split()
KEYS=('antler','antlerd','antlert','crown','crownd','ruby','sapph','silver','silverd','gem','gemb')
b=open(A+'AdvAccessories.bytes','rb').read();n=b[4];q=5+3*n;cnt=struct.unpack_from('<H',b,q)[0]
OLDC=[tuple(b[5+3*i:8+3*i]) for i in range(n)];rg=lambda h:tuple(int(h[i:i+2],16) for i in(1,3,5))
white=OLDC.index(rg('#FAF7F2'));idx={k:n+i for i,k in enumerate(KEYS)};idx['white']=white
o=b'SLA1'+struct.pack('<B',n+len(KEYS))+b[5:q]+b''.join(bytes(rg(oni.NEW[k])) for k in KEYS)+struct.pack('<H',cnt+3*len(HS))+b[q+2:]
st=lambda s:struct.pack('<B',len(s))+s.encode();top={}
for i,fn in new4.NEW4.items():
    for hs in HS:
        vm={};V=[];I=[]
        for key,(a,c) in fn(hs).parts.items():
            for p,q_ in zip(np.concatenate(a),np.concatenate(c)):
                z=(round(-p[0]*20000),round(p[2]*20000),round(-p[1]*20000),round(-q_[0]*120),round(q_[2]*120),round(-q_[1]*120),idx[key])
                if z not in vm:vm[z]=len(V);V.append(z)
                I.append(vm[z])
        I=np.array(I).reshape(-1,3)[:,::-1].ravel();assert len(V)<65535 and max(abs(v[j]) for v in V for j in range(3))<32767
        top.setdefault(i,[]).append(max(v[1] for v in V)/20000)
        o+=st(i)+st(hs)+struct.pack('<HI',len(V),len(I))+b''.join(struct.pack('<hhhbbbB',*v) for v in V)+struct.pack('<%dH'%len(I),*I)
        if hs=='w05':print(i,len(V),'点',len(I)//3,'三角形')
open(O+'AdvAccessories.bytes','wb').write(o);oni.check(O+'AdvAccessories.bytes');assert o[5:5+3*n]==b[5:q]
# 今までの装飾の高さと比べる
q=5+3*o[4]+2;H={}
for _ in range(cnt+33):
    t=[]
    for _ in range(2):l=o[q];t.append(o[q+1:q+1+l].decode());q+=1+l
    v,i=struct.unpack_from('<HI',o,q);q+=6;H.setdefault(t[0],[]).append(max(struct.unpack_from('<h',o,q+10*k+2)[0] for k in range(v))/20000);q+=10*v+2*i
for k,v in H.items():print(k,round(min(v),3),round(max(v),3))
# 表と猫の口
t=open(A+'AdvAccessoryTable.csv',encoding='utf-8',newline='').read();nl='\r\n' if '\r\n' in t else '\n';t=t.rstrip('\r\n')+nl+nl.join(['antlers_deer,鹿の角,2,2','crown,王冠,1,1','mouth_cat,猫の口,3,3','tiara,ティアラ,0,3'])+nl;open(O+'AdvAccessoryTable.csv','w',encoding='utf-8',newline='').write(t);print(t[-120:])
f=open(A+'AdvFaceParts.csv',encoding='utf-8',newline='').read();nl='\r\n' if '\r\n' in f else '\n';R=[]
for k in range(4):
    im,x,y=catmouth(k,0);bx=im.getbbox();bx=(bx[0]-2,bx[1]-2,bx[2]+2,bx[3]+2);im=im.crop(bx);im.save(O+f'mouth_cat_{k}.png');R.append(f'mouth,mouth_cat_{k},{x+bx[0]},{y+bx[1]},{im.width},{im.height}')
open(O+'AdvFaceParts.csv','w',encoding='utf-8',newline='').write(f.rstrip('\r\n')+nl+nl.join(R)+nl);print(R)
rows=[list(csv.reader([l]))[0] for l in t.split('\n')[1:] if l.strip()];print('男性',sum(int(r[2]) for r in rows),'女性',sum(int(r[3]) for r in rows))
# 全部の髪型での見え方
K=dict(look=(0,0,.86),fov=11.5,W=230,H=250,ss=2);W=Image.new('RGB',(230*11,750))
for i,h in enumerate(HS):
    for j,(ac,mo) in enumerate(((antlers,'mouth_w02'),(crown,'mouth_w02'),(tiara,'mouth_w02'))):W.paste(render(h,ac,0 if j else 12,mo,**K),(230*i,250*j))
W.save('all.png')
