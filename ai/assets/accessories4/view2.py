import math,numpy as np,pickle
_m=pickle.load(open('/home/claude/acc/m.pkl','rb'))
hair={hs:dict(V=_m[(hs,'adv_hair')]['V']) for hs in 'm03 m05 w01 w05 w08 m04 m06 u04 w04 w07 w09'.split()}
