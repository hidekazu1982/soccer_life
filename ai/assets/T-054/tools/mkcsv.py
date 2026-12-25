H=open('out/TheaterSets_locker.csv').read().split('\n')[0]
base=lambda n,b,f,z,t:[f'{n},camera,基本,0,1.35,7.6,,19,,,',f'{n},camera_target,基本,0,0.82,0,,,,,',f'{n},camera_shift,基本,0,0.157,0,,,,,',f'{n},ground,基本,0,0,0,,{t},{f},,']+[f'{n},background,{j},0,1.98,{z},,8,{b}_{e},,' for j,e in(('昼','day'),('夕方','evening'),('夜','night'))]
wing=lambda n:[f'{n},wing,左,3.2,0,1.0,,,,,',f'{n},wing,右,-3.2,0,1.0,,,,,']
n='医務室'
m=base(n,'bg_medical','floor_medical',-1.9,3.2)+[f'{n},prop,{x}' for x in('ベッド,1.00,0,-0.25,0,1,prop_bed,,','丸いす,-0.28,0,0.05,0,1,prop_stool,,','薬の棚,-0.50,0,-1.45,0,1,prop_medshelf,,','ついたて,-1.62,0,-0.75,6,0.92,prop_partition,,')]+[f'{n},spot,{x},,,,' for x in('左端,1.75,0,1.0,-35','左,0.85,0,1.0,-35','中央,-0.35,0,1.0,30','右,-1.0,0,1.0,35','右端,-1.75,0,1.0,35')]+[f'{n},indoor,基本,0,0,0,,,,,']+[f'{n},{x},,,,' for x in('seat,ベッド/1,1.30,0.265,-0.12,-12','seat,ベッド/2,0.56,0.265,-0.12,12','seat,丸いす/1,-0.28,0.183,0.05,50','seat_front,ベッド/1,1.30,0,0.55,-12','seat_front,ベッド/2,0.56,0,0.55,12','seat_front,丸いす/1,-0.28,0,0.55,40')]+wing(n)
open('out/TheaterSets_medical.csv','w').write('\n'.join([H]+m)+'\n')
n='帰り道'
m=base(n,'bg_road','floor_road',-1.9,3.6)+[f'{n},prop,{x}' for x in('手すり左,2.4,0,-1.35,0,1,prop_railing,,','手すり中,0,0,-1.35,0,1,prop_railing,,','手すり右,-2.4,0,-1.35,0,1,prop_railing,,','街灯,-1.62,0,-1.0,0,1,prop_streetlamp,,','街灯の明かり,-1.62,0,-1.0,0,1,prop_streetlamp_glow,,')]+[f'{n},spot,{x},,,,' for x in('左端,1.6,0,1.0,-35','左,0.85,0,1.0,-35','中央,0,0,1.05,0','右,-0.85,0,1.0,35','右端,-1.6,0,1.0,35','街灯,-1.12,0,-0.35,25','手すり,0.55,0,-0.85,-15')]+wing(n)
open('out/TheaterSets_road.csv','w').write('\n'.join([H]+m)+'\n')
