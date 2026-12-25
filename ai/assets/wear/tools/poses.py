import shot
from PIL import Image
X,Y,Z=(1,0,0),(0,1,0),(0,0,1);A={'upperarm.L':(Y,38),'upperarm.R':(Y,-38)}
SIT={**A,'thigh.L':[(X,-80),(Z,30)],'thigh.R':[(X,-80),(Z,-30)],'move':((0,0,-.12),0)}
W1={**A,'thigh.L':(X,-30),'thigh.R':(X,30)};W2={**A,'thigh.L':(X,-21),'thigh.R':(X,21),'shin.R':(X,28)};W3={**A,'thigh.L':(X,21),'thigh.R':(X,-21),'shin.L':(X,28)}
NOD={**A,'head':(X,12)}
C=dict(uniform=((200,40,50),(200,40,50),(250,250,250),(40,40,48)),suit=((44,56,92),(44,56,92),(200,40,50),(30,28,32)),track=((36,86,160),(28,34,52),(240,176,32),(244,244,246)),hoodie=((92,128,104),(70,96,150),(250,249,247),(236,236,238)),knit=((226,150,140),(92,80,120),(110,60,74),(110,70,50)))
H=dict(uniform='u04',suit='u04',track='u04',hoodie='m05',knit='w01')
def sheet(kinds,out):
    im=Image.new('RGB',(6*340,len(kinds)*340))
    for j,k in enumerate(kinds):
        for i,(p,y,z,f,e) in enumerate(((A,0,.40,4.2,.05),(NOD,40,.40,4.2,.05),(SIT,0,.13,5.2,.4),(SIT,45,.13,5.2,.4),(W1,75,.20,5.2,.1),(W2,30,.20,5.2,.1))):
            n=f'/home/claude/wear/q_{k}_{i}.png';shot.shot(n,k,H[k],(74,58,48),C[k],yaw=y,pose=p,w=340,h=340,z=z,fov=f,spp=16,elev=e);im.paste(Image.open(n).convert('RGB'),(i*340,j*340))
    im.save(out)
if __name__=='__main__':
    import sys;sheet(sys.argv[2:],sys.argv[1])
