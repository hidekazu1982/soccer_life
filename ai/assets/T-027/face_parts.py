# T-027：顔の部品を、Unity で合成できる形（顔の窓 1024×1024 の上の位置つき、切り抜き PNG）で書き出す。
# 置き方は facecomp.py（ユーザー確認済み）と同じ。2048 で合成してから半分にする。
import json, os, csv, numpy as np
from PIL import Image
exec(open('/home/claude/adv/facecomp.py').read().split("k=cfg['eye']")[0].replace("c.alpha_composite(Image.fromarray(_p))", "BLUSHL=Image.fromarray(_p)"))
OUT = '/home/claude/t027/out/face'; X = '/home/claude/expr'
rows = []
def save(name, im2048, kind):
    im = im2048.resize((1024, 1024), Image.LANCZOS); bb = im.getbbox()
    if bb is None: print('EMPTY', name); return
    bb = (max(bb[0] - 2, 0), max(bb[1] - 2, 0), min(bb[2] + 2, 1024), min(bb[3] + 2, 1024))
    im.crop(bb).save(os.path.join(OUT, name + '.png')); rows.append((kind, name, bb[0], bb[1], bb[2] - bb[0], bb[3] - bb[1])); 
# 1) 土台：肌の色＋いつもの頬のピンク。端は AL でぼかす（facecomp.py と同じ）
base = Image.new('RGBA', (2048, 2048), SK + (255,)); base.alpha_composite(BLUSHL)
a = np.array(base); a[..., 3] = AL; base = Image.fromarray(a)
base.resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, 'face_base.png')); rows.append(('base', 'face_base', 0, 0, 1024, 1024))
# 2) 目（両目をまとめて1枚）
mt = EM['eye2_w05']; s = cfg['eye_width'] / mt['w']
def normal_eye(): return tint(Image.open('/home/claude/face4/eye2_w05.png'), (95, 60, 40), (mt['ax'], mt['ay']))
def eyes(name, left, right=None, over=None):
    c = Image.new('RGBA', (2048, 2048), (0, 0, 0, 0))
    L = left.copy(); R = right.copy() if right is not None else None
    if over is not None:
        o = Image.open(over).convert('RGBA'); L.alpha_composite(o)
        if R is not None: R.alpha_composite(o)
    pair(c, L, mt['w'] * s, mt['h'] * s * cfg['eye_stretch'], mt['ax'] * s, mt['ay'] * s * cfg['eye_stretch'], 1024, cfg['eye_y'], cfg['eye_x'], True, R)
    save('eyes_' + name, c, 'eyes')
E = lambda f: Image.open(f'{X}/{f}.png').convert('RGBA')
eyes('normal', normal_eye())
eyes('closed', E('eyeX_01_closed'))          # まばたき
eyes('smile', E('eyeX_02_smile'))
eyes('squeeze', E('eyeX_03_squeeze'))
eyes('surprise', E('eyeX_04_surprise'))
eyes('swirl', E('eyeX_05_swirl'))
eyes('wink', E('eyeX_07_wink'), normal_eye())
eyes('heart', normal_eye(), None, f'{X}/eyeO_heart.png')
eyes('sparkle', normal_eye(), None, f'{X}/eyeO_sparkle.png')
eyes('teary', E('eyeX_08_teary'))
eyes('smug', E('eyeX_09_smug'))
eyes('rage', E('eyeX_10_rage'))
# 3) 眉（眉の板に貼る。色は灰色で、Unity で 髪色×0.65 を掛ける：灰色 g/127.5 が掛ける倍率＝facecomp の max(L/160, 0.86)）
from scipy.ndimage import grey_erosion
for b in ('brow2_01', 'brow2_05', 'brow2_06'):
    im = Image.open(f'/home/claude/face6/{b}.png').convert('RGBA'); a = np.array(im).astype(float); L = a[..., :3].mean(-1)
    k = np.maximum(L / 160.0, 0.86); g = np.clip(k * 127.5, 0, 255); a[..., 0] = a[..., 1] = a[..., 2] = g
    a[..., 3] = grey_erosion(a[..., 3], size=(5, 5)); im = Image.fromarray(a.astype(np.uint8))
    w = BM[b]['w'] * cfg['brow_scale']; h = BM[b]['h'] * cfg['brow_scale']
    c = Image.new('RGBA', (2048, 2048), (0, 0, 0, 0)); pair(c, im, w, h, w / 2, h / 2, 1024, cfg['brow_y'], cfg['brow_x'], False)
    save('brow_' + b[-2:], c, 'brow')
# 4) 口（(1024,1800) が中心）
def mouth(name, im, dy=0):
    c = Image.new('RGBA', (2048, 2048), (0, 0, 0, 0)); c.alpha_composite(im, (1024 - im.size[0] // 2, cfg['mouth_y'] - im.size[1] // 2 + dy)); save('mouth_' + name, c, 'mouth')
mt2 = MM['mouth2_02']; w, h = round(mt2['w'] * cfg['mouth_scale']), round(mt2['h'] * cfg['mouth_scale'])
mouth('normal', Image.open('/home/claude/face5/mouth2_02.png').convert('RGBA').resize((w, h), Image.LANCZOS))
for f in ('laugh', 'scream_square', 'open_small', 'o_small', 'cry', 'hen', 'wavy', 'smug', 'rage', 'wobble'): mouth(f, E('mouthX_' + f))
for n in ('normal', 'smile'):
    for i in range(4): mouth(f'talk_{n}_{i}', E(f'mouthT_{n}_{i}'))
# 5) しるし（2048 の全面の絵）
for f in ('blush', 'sweat_surprise', 'teary_drip', 'anger', 'coldsweat', 'smug', 'wail', 'rage'): save('mark_' + f, E('markX_' + f), 'mark')
with open('/home/claude/t027/out/AdvFaceParts.csv', 'w', newline='', encoding='utf-8') as fp:
    w_ = csv.writer(fp); w_.writerow(['kind', 'id', 'x', 'y', 'w', 'h']); w_.writerows(rows)
print(len(rows), 'parts')
