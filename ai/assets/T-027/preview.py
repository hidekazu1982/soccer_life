# Unity の合成と同じ手順で 13 表情を並べる（AdvFaceParts.csv と AdvExpressions.csv だけを使う）
import csv
from PIL import Image, ImageDraw, ImageFont
P = {r['id']: r for r in csv.DictReader(open('out/AdvFaceParts.csv', encoding='utf-8'))}
def put(c, pid, dy=0, tint=None, alpha=1.0):
    r = P[pid]; im = Image.open(f"out/face/{pid}.png").convert('RGBA')
    if tint:
        import numpy as np; a = np.array(im).astype(float); a[..., :3] = np.clip(a[..., :3] / 127.5 * np.array(tint)[None, None], 0, 255); im = Image.fromarray(a.astype('uint8'))
    if alpha != 1.0:
        import numpy as np; a = np.array(im); a[..., 3] = (a[..., 3] * alpha).astype('uint8'); im = Image.fromarray(a)
    c.alpha_composite(im, (int(r['x']), int(r['y']) + dy))
HAIR = (0.62, 0.42, 0.30); BROW = tuple(255 * x * 0.65 for x in HAIR)
E = list(csv.DictReader(open('out/AdvExpressions.csv', encoding='utf-8')))
cell = 360; sheet = Image.new('RGBA', (cell * 7, (cell + 40) * 2), (255, 255, 255, 255)); d = ImageDraw.Draw(sheet)
try: font = ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc', 28)
except Exception: font = None
for i, e in enumerate(E):
    c = Image.new('RGBA', (1024, 1024), (0, 0, 0, 0)); put(c, 'face_base')
    put(c, 'eyes_' + e['eyes']); put(c, 'brow_' + e['brow'], int(e['brow_dy']), BROW); put(c, 'mouth_' + e['mouth'])
    if e['mark']: put(c, 'mark_' + e['mark'])
    c = c.crop((112, 240, 912, 1024)).resize((cell - 20, int((cell - 20) * 784 / 800)))
    x, y = (i % 7) * cell, (i // 7) * (cell + 40); sheet.alpha_composite(c, (x + 10, y + 10)); d.text((x + 20, y + cell + 2), e['name'], fill=(0, 0, 0), font=font)
sheet.convert('RGB').save('out/preview_expressions.jpg', quality=90)
