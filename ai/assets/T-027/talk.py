# 口パク（ふつう／笑顔 × 閉じる・小・中・大）。顔の絵 2048 で (1024, 1800) を中心に置く大きさで描く。線と色は今の口に合わせる
import cairocffi as cairo, math
LINE = (0.19, 0.19, 0.19)
W, H = 400, 320
def surf():
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); return s, cairo.Context(s)
def openm(c, hw, h, lift, flat):
    cx, top = W/2, H/2 - h*0.45
    def path():
        c.move_to(cx - hw, top - lift)                                     # 口角（ふつうは少し上がる）
        c.curve_to(cx - hw*0.4, top + flat, cx + hw*0.4, top + flat, cx + hw, top - lift)
        c.curve_to(cx + hw*0.95, top + h*0.75, cx + hw*0.5, top + h, cx, top + h)
        c.curve_to(cx - hw*0.5, top + h, cx - hw*0.95, top + h*0.75, cx - hw, top - lift); c.close_path()
    path(); c.set_source_rgb(0.42, 0.10, 0.12); c.fill()
    c.save(); path(); c.clip(); c.save(); c.translate(cx, top + h + 6); c.scale(hw*0.62, max(h*0.38, 14)); c.arc(0, 0, 1, 0, 2*math.pi); c.restore()
    c.set_source_rgb(0.93, 0.47, 0.50); c.fill(); c.restore()
    path(); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_width(13); c.set_source_rgb(*LINE); c.stroke()
def closed(c, hw, bend):
    c.move_to(W/2 - hw, H/2 - bend*0.4); c.curve_to(W/2 - hw*0.4, H/2 + bend, W/2 + hw*0.4, H/2 + bend, W/2 + hw, H/2 - bend*0.4)
    c.set_line_width(13); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_source_rgb(*LINE); c.stroke()
for name, hw, h, lift, flat in (('normal', 120, 0, 0, 0), ('normal', 105, 45, 10, 10), ('normal', 118, 105, 14, 14), ('normal', 132, 165, 16, 18),
                                ('smile', 140, 0, 0, 0), ('smile', 128, 70, 22, 4), ('smile', 140, 140, 24, 6), ('smile', 150, 205, 26, 8)):
    s, c = surf()
    if h == 0: closed(c, hw, 22 if name == 'normal' else 40)
    else: openm(c, hw, h, lift, flat)
    idx = {0: 0, 45: 1, 105: 2, 165: 3, 70: 1, 140: 2, 205: 3}[h]
    s.write_to_png(f'mouthT_{name}_{idx}.png')
print('ok')
