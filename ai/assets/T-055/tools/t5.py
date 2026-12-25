import view2;from view2 import *
view2.SETS=O+'TheaterSets_interview.csv';view2.SETN='インタビュー'
BL=((40,95,205),(245,245,250),(40,95,205));RD=((200,30,40),(30,30,38),(30,30,38))
K=dict(eye=(0,-3.30,.965),at=(0,0,.84))
frame('night',[('spot中央',dict(hs='m03',hcol=BK,kitc=BL,fc='call'))],**K).save('i1.png')
frame('night',[('spot左',dict(hs='m05',hcol=BR,kitc=RD,fc='smile')),('spot右',dict(hs='w05',hcol=BK,kitc=RD,fc='sparkle'))],**K).save('i2.png')
frame('night',[],**K).save('i0.png')
