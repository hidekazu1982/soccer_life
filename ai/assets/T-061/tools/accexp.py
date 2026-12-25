import acc,struct;from acc import *
IDS=['glasses_round','glasses_square','ears_cat','ears_bear','ears_bunny','ribbon','flower','star_pin']
KEYS=['hair','pink','white','black','red','redd','yellow','petal','navy','gold'];HS=['m03','m05','w01','w05','w08','m04','m06','u04','w04','w07','w09']
def st(s):return struct.pack('<B',len(s))+s.encode()
b=b'SLA1'+struct.pack('<B',len(KEYS))
for k in KEYS:
    c=(150,150,150) if k=='hair' else tuple(int(PAL[k][i:i+2],16) for i in(1,3,5));b+=bytes(c)
b+=struct.pack('<H',len(IDS)*len(HS));tot=[]
for i,n in zip(IDS,ACC):
    for hs in HS:
        P=ACC[n](hs).parts;vm={};V=[];I=[]
        for key,(a,c) in P.items():
            for p,q in zip(np.concatenate(a),np.concatenate(c)):
                z=(round(-p[0]*20000),round(p[2]*20000),round(-p[1]*20000),round(-q[0]*120),round(q[2]*120),round(-q[1]*120),KEYS.index(key))
                if z not in vm:vm[z]=len(V);V.append(z)
                I.append(vm[z])
        I=np.array(I).reshape(-1,3)[:,::-1].ravel()
        assert len(V)<65535 and max(abs(v[j]) for v in V for j in range(3))<32767
        b+=st(i)+st(hs)+struct.pack('<HI',len(V),len(I))+b''.join(struct.pack('<hhhbbbB',*v) for v in V)+struct.pack('<%dH'%len(I),*I);tot.append((i,hs,len(V),len(I)//3))
import os;os.makedirs('/mnt/user-data/outputs/t61',exist_ok=True)
open('/mnt/user-data/outputs/t61/AdvAccessories.bytes','wb').write(b);print(len(b));print([t for t in tot if t[1]=='m04'])
