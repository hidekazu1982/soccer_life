# ADV 試作：2頭身の細かいモデル（体 約2万＋髪 約1.2万三角形）、ブルアカ寄りのトゥーン、顔パーツ 2K、胸から上の寄り
import bpy, bmesh, glob, math, os, numpy as np
from mathutils import Vector, Matrix, Quaternion
LOW = os.environ.get('LOW')            # 1 ならメイン画面用の低いモデルで同じ絵を作る（比較用）
OUT = os.environ.get('OUT', '/home/claude/adv/adv_w.png')
HAIR_RGB = tuple(float(x) for x in os.environ.get('HAIR', '0.62,0.42,0.30').split(','))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
def sel(o):
    for x in bpy.data.objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
def V(o):
    a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
if LOW:
    with bpy.data.libraries.load('/home/claude/face/face_B_w.blend') as (s_, d_): d_.objects = [n for n in s_.objects]
    for o in d_.objects:
        if o and o.type == 'MESH': sc.collection.objects.link(o)
    for o in list(bpy.data.objects):
        if o.name.startswith('hair2_m'): bpy.data.objects.remove(o)
    body = bpy.data.objects['base2_body']; hair = next(o for o in bpy.data.objects if o.name.startswith('hair2_w05'))
    face = bpy.data.objects['face_mask']
else:
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=glob.glob('/home/claude/mesh/base/*/*.fbx')[0])
    body = [o for o in bpy.data.objects if o not in before and o.type == 'MESH'][0]; body.name = 'adv_body'
    sel(body); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    v = V(body); s0 = 1.0 / (v[:, 2].max() - v[:, 2].min())
    body.matrix_world = Matrix.Diagonal((s0, s0, s0, 1)) @ Matrix.Translation((-(v[:, 0].max() + v[:, 0].min()) / 2, -(v[:, 1].max() + v[:, 1].min()) / 2, -v[:, 2].min()))
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    print('BODY_SRC', tris(body))
    m = body.modifiers.new('d', 'DECIMATE'); m.ratio = 20000 / tris(body); bpy.ops.object.modifier_apply(modifier='d')
    for p in body.data.polygons: p.use_smooth = True
    print('BODY', tris(body))
    with bpy.data.libraries.load('/home/claude/h42/out/hair2_w05_wig.blend') as (s_, d_): d_.objects = ['hair2_w05_wig']
    hair = d_.objects[0]; sc.collection.objects.link(hair); print('HAIR', tris(hair))
    # メイン画面用のカツラ（ユーザーが見て問題なかった位置）に合わせる：拡大と移動だけの ICP
    from scipy.spatial import cKDTree
    with bpy.data.libraries.load('/home/claude/face/face_B_w.blend') as (s_, d_): d_.objects = [n for n in s_.objects if n.startswith('hair2_w05')]
    lowh = d_.objects[0]; LV = np.array([lowh.matrix_world @ v.co for v in lowh.data.vertices])
    # 低いカツラの面を細かく点にして比べる
    bm = bmesh.new(); bm.from_mesh(lowh.data); bm.transform(lowh.matrix_world); pts = []
    rng = np.random.default_rng(1)
    for f in bm.faces:
        vs = [np.array(l.vert.co) for l in f.loops]
        for _ in range(6):
            w = rng.dirichlet(np.ones(len(vs))); pts.append(sum(a * b for a, b in zip(w, vs)))
    bm.free(); LP = np.array(pts); lt = cKDTree(LP)
    HV = V(hair); A = HV[rng.choice(len(HV), min(20000, len(HV)), replace=False)]
    sc_, t_ = 1.0, LP.mean(0) - A.mean(0)
    for it in range(60):
        X = sc_ * A + t_; d, idx = lt.query(X); keep = d < np.percentile(d, 85)
        P, Q = A[keep], LP[idx[keep]]; mp, mq = P.mean(0), Q.mean(0); Pc, Qc = P - mp, Q - mq
        sc_ = (Pc * Qc).sum() / (Pc ** 2).sum(); t_ = mq - sc_ * mp
    d, _ = lt.query(sc_ * A + t_)
    print('HAIR_FIT scale', round(sc_, 4), 'move', np.round(t_, 4), 'med_mm', round(float(np.median(d)) * 1000, 1))
    M = Matrix.Identity(4)
    for i in range(3): M[i][i] = sc_; M[i][3] = t_[i]
    hair.matrix_world = M @ hair.matrix_world; sel(hair); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.data.objects.remove(lowh)
    # 顔の板：体の顔の範囲を写し、正面からの平面投影で 2K の顔を貼る（窓は幅0.6、中心の高さ0.72）
    face = body.copy(); face.data = body.data.copy(); face.name = 'face_mask'; sc.collection.objects.link(face)
    for md in list(face.modifiers): face.modifiers.remove(md)
    bm = bmesh.new(); bm.from_mesh(face.data)
    def px(co): return 512 + co.x / 0.6 * 1024, 512 - (co.z - 0.72) / 0.6 * 1024
    kill = []
    for f in bm.faces:
        c = f.calc_center_median(); x, y = px(c); r = math.sqrt(((x - 512) / 520) ** 2 + ((y - 725) / 335) ** 2)
        if not (r < 1.0 and f.normal.y < -0.15 and c.y < 0): kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    for vv in bm.verts: vv.co += vv.normal * 0.0015
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new()
    for f in bm.faces:
        for l in f.loops: x, y = px(l.vert.co); l[uv].uv = (x / 1024, 1 - y / 1024)
    bm.to_mesh(face.data); bm.free()
    fm = bpy.data.materials.new('face'); fm.use_nodes = True; nt = fm.node_tree; b = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load('/home/claude/adv/face_adv_w.png'); t.extension = 'CLIP'
    nt.links.new(t.outputs['Color'], b.inputs['Base Color']); nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
    face.data.materials.clear(); face.data.materials.append(fm)
    # 眉の板：体の前面のうち眉の絵がある所だけを写して 2.3mm 前に出す（顔の板の範囲に縛られない）
    from PIL import Image as _PI
    _ba = np.asarray(_PI.open('/home/claude/adv/brow_adv_w.png'))[..., 3]
    brow = body.copy(); brow.data = body.data.copy(); brow.name = 'brow'; sc.collection.objects.link(brow)
    for md_ in list(brow.modifiers): brow.modifiers.remove(md_)
    bm2 = bmesh.new(); bm2.from_mesh(brow.data)
    def _has(f):
        if not (f.normal.y < -0.1 and f.calc_center_median().y < 0): return False
        xs, ys = zip(*(px(l.vert.co) for l in f.loops))
        x0, x1, y0, y1 = (min(max(int(v * 2), 0), 2048) for v in (min(xs) - 6, max(xs) + 6, min(ys) - 6, max(ys) + 6))
        return x1 > x0 and y1 > y0 and _ba[y0:y1, x0:x1].max() > 0
    bmesh.ops.delete(bm2, geom=[f for f in bm2.faces if not _has(f)], context='FACES')
    for vv in bm2.verts: vv.co += vv.normal * 0.0023
    uvb = bm2.loops.layers.uv.active or bm2.loops.layers.uv.new()
    for f in bm2.faces:
        for l in f.loops: x, y = px(l.vert.co); l[uvb].uv = (x / 1024, 1 - y / 1024)
    bm2.to_mesh(brow.data); bm2.free()
    bmat = fm.copy(); bmat.name = 'brow'; bmat.node_tree.nodes['Image Texture'].image = bpy.data.images.load('/home/claude/adv/brow_adv_w.png')
    brow.data.materials.clear(); brow.data.materials.append(bmat)
    bmat = fm.copy(); bmat.name = 'brow'; bmat.node_tree.nodes['Image Texture'].image = bpy.data.images.load('/home/claude/adv/brow_adv_w.png')
    brow.data.materials.clear(); brow.data.materials.append(bmat)
# ---- 骨（rig.py と同じ11本）と重み
arm = bpy.data.armatures.new('rig'); ao = bpy.data.objects.new('rig', arm); sc.collection.objects.link(ao)
sel(ao); bpy.ops.object.mode_set(mode='EDIT'); B = {}
def bone(n, h, t, p=None):
    b = arm.edit_bones.new(n); b.head = Vector(h); b.tail = Vector(t)
    if p: b.parent = B[p]
    B[n] = b
bone('hips', (0, 0, 0.19), (0, 0, 0.29)); bone('spine', (0, 0, 0.29), (0, 0, 0.42), 'hips'); bone('head', (0, 0, 0.42), (0, 0, 0.95), 'spine')
for s, x in (('L', 1), ('R', -1)):
    bone('thigh.' + s, (0.062 * x, 0, 0.19), (0.062 * x, 0, 0.10), 'hips'); bone('shin.' + s, (0.062 * x, 0, 0.10), (0.062 * x, 0, 0.015), 'thigh.' + s)
    bone('upperarm.' + s, (0.125 * x, 0, 0.37), (0.19 * x, 0, 0.30), 'spine'); bone('forearm.' + s, (0.19 * x, 0, 0.30), (0.255 * x, 0, 0.23), 'upperarm.' + s)
segs = {n: (b.head.copy(), b.tail.copy()) for n, b in B.items()}
bpy.ops.object.mode_set(mode='OBJECT')
def dseg(p, a, b):
    ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
vg = {n: body.vertex_groups.get(n) or body.vertex_groups.new(name=n) for n in segs}
for vv in body.data.vertices:
    p = body.matrix_world @ vv.co
    if p.z > 0.445: w = {'head': 1.0}
    else:
        side = 'L' if p.x > 0 else 'R'; cand = ['hips', 'spine', 'head']
        if p.z < 0.24: cand += ['thigh.' + side, 'shin.' + side]
        if abs(p.x) > 0.10 and p.z > 0.19: cand += ['upperarm.' + side, 'forearm.' + side]
        d = {n: max(dseg(p, *segs[n]), 0.004) for n in cand}
        if p.z < 0.15: d.pop('spine', None); d.pop('head', None)
        if p.z < 0.37: d.pop('head', None)
        if abs(p.x) < 0.115: d.pop('upperarm.' + side, None); d.pop('forearm.' + side, None)
        raw = {n: 1 / dd ** 4 for n, dd in d.items()}; top = sorted(raw.items(), key=lambda kv: -kv[1])[:2]; s = sum(x for _, x in top)
        w = {n: x / s for n, x in top}
    for n, x in w.items(): vg[n].add([vv.index], x, 'REPLACE')
md = body.modifiers.new('arm', 'ARMATURE'); md.object = ao
for o in ([face, hair] + ([brow] if not LOW else [])):
    mw = o.matrix_world.copy(); o.parent = ao; o.parent_type = 'BONE'; o.parent_bone = 'head'; o.matrix_world = mw
# ---- 立ちポーズ：腕を下ろし、頭を少し傾ける
def rot(name, axis, deg):
    pb = ao.pose.bones[name]; M = pb.bone.matrix_local.to_3x3(); R = Quaternion(axis, math.radians(deg)).to_matrix()
    pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (M.inverted() @ R @ M).to_quaternion()
Y = Vector((0, 1, 0)); X = Vector((1, 0, 0))
rot('upperarm.L', Y, 28); rot('upperarm.R', Y, -28); rot('forearm.L', X, -18); rot('forearm.R', X, -18)
rot('head', Y, float(os.environ.get('TILT', '4'))); rot('spine', Vector((0, 0, 1)), -6)
bpy.context.view_layer.update()
# ---- トゥーン（ブルアカ寄り）：明暗2段階（境はやや柔らかい）、肌の影は赤み、髪と服の影は青み、縁の光、細い輪郭線
eng = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
def toon(mat, shade, tint=None, rim=0.35, thr=0.42, face=False):
    nt = mat.node_tree; P = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    bc = P.inputs['Base Color']; src = bc.links[0].from_socket if bc.links else None
    alpha_src = P.inputs['Alpha'].links[0].from_socket if P.inputs['Alpha'].links else None
    base = src
    if tint:
        mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs['Factor'].default_value = 1
        if src: nt.links.new(src, mx.inputs['A'])
        else: mx.inputs['A'].default_value = bc.default_value
        mx.inputs['B'].default_value = tint + (1,); base = mx.outputs['Result']
    em = nt.nodes.new('ShaderNodeEmission')
    if face:
        if base: nt.links.new(base, em.inputs['Color'])
    else:
        d = nt.nodes.new('ShaderNodeBsdfDiffuse'); s2r = nt.nodes.new('ShaderNodeShaderToRGB'); nt.links.new(d.outputs[0], s2r.inputs[0])
        bw = nt.nodes.new('ShaderNodeRGBToBW'); nt.links.new(s2r.outputs['Color'], bw.inputs[0])
        ramp = nt.nodes.new('ShaderNodeValToRGB'); cr = ramp.color_ramp; cr.interpolation = 'EASE'
        cr.elements[0].position = thr - 0.03; cr.elements[0].color = shade + (1,); cr.elements[1].position = thr + 0.03; cr.elements[1].color = (1, 1, 1, 1)
        nt.links.new(bw.outputs[0], ramp.inputs['Fac'])
        mul = nt.nodes.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs['Factor'].default_value = 1
        if base: nt.links.new(base, mul.inputs['A'])
        else: mul.inputs['A'].default_value = bc.default_value
        nt.links.new(ramp.outputs['Color'], mul.inputs['B'])
        lw = nt.nodes.new('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value = 0.18
        rr = nt.nodes.new('ShaderNodeValToRGB'); rc = rr.color_ramp; rc.interpolation = 'CONSTANT'; rc.elements[0].color = (0, 0, 0, 1); rc.elements[1].position = 0.55; rc.elements[1].color = (rim, rim, rim * 1.05, 1)
        nt.links.new(lw.outputs['Facing'], rr.inputs['Fac'])
        add = nt.nodes.new('ShaderNodeMix'); add.data_type = 'RGBA'; add.blend_type = 'ADD'; add.inputs['Factor'].default_value = 1
        nt.links.new(mul.outputs['Result'], add.inputs['A']); nt.links.new(rr.outputs['Color'], add.inputs['B'])
        nt.links.new(add.outputs['Result'], em.inputs['Color'])
    if alpha_src:
        tr = nt.nodes.new('ShaderNodeBsdfTransparent'); ms = nt.nodes.new('ShaderNodeMixShader')
        nt.links.new(alpha_src, ms.inputs[0]); nt.links.new(tr.outputs[0], ms.inputs[1]); nt.links.new(em.outputs[0], ms.inputs[2]); nt.links.new(ms.outputs[0], out.inputs['Surface'])
        mat.blend_method = 'BLEND' if hasattr(mat, 'blend_method') else None
        try: mat.surface_render_method = 'BLENDED'
        except Exception: pass
    else: nt.links.new(em.outputs[0], out.inputs['Surface'])
# ユニフォームの仮の色：キー色（赤＝シャツ、緑＝パンツ、青＝ソックス、マゼンタ＝靴）を置き換える
UNI = {'r': (0.16, 0.30, 0.72), 'g': (0.96, 0.96, 0.97), 'b': (0.16, 0.30, 0.72), 'm': (0.13, 0.13, 0.16)}
for im in list(bpy.data.images):
    if im.users == 0 or im.size[0] < 512 or im.name.startswith(('face', 'hair2')): continue
    W, H = im.size; px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4); rgb = px[..., :3]
    mx = rgb.max(-1); mn = rgb.min(-1); sat = (mx - mn) / np.maximum(mx, 1e-4); r, g, b_ = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    key = sat > 0.55
    for k, msk in (('r', key & (r > g * 1.6) & (r > b_ * 1.6)), ('g', key & (g > r * 1.4) & (g > b_ * 1.4)), ('b', key & (b_ > r * 1.4) & (b_ > g * 1.2)), ('m', key & (r > g * 1.4) & (b_ > g * 1.4))):
        L = (mx[msk] / np.median(mx[msk]) if msk.any() else 1)
        for ch in range(3): rgb[..., ch][msk] = np.clip(UNI[k][ch] * L, 0, 1)
    px[..., :3] = rgb; im.pixels.foreach_set(px.ravel()); im.update(); print('UNI', im.name)
for m in body.data.materials: toon(m, (0.88, 0.70, 0.74), rim=0.10, thr=0.45)          # 肌と服：影は赤み（服は肌の範囲外でも暖かい影になる）
lin = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
HT = tuple(lin(c) / lin(150 / 255) for c in HAIR_RGB)   # 灰色（中央値150）が狙いの色になる倍率
for m in hair.data.materials: toon(m, (0.62, 0.62, 0.84), tint=HT, rim=0.12, thr=0.55)
for m in face.data.materials: toon(m, (1, 1, 1), face=True)
if not LOW:
    for m in brow.data.materials: toon(m, (1, 1, 1), face=True)
# 輪郭線（裏返し）：体・髪だけ
def outline(o, th, col):
    lm = bpy.data.materials.new('line_' + o.name); lm.use_nodes = True; nt = lm.node_tree
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL': nt.nodes.remove(n)
    e = nt.nodes.new('ShaderNodeEmission'); e.inputs['Color'].default_value = col + (1,); nt.links.new(e.outputs[0], nt.nodes['Material Output'].inputs['Surface'])
    lm.use_backface_culling = True; o.data.materials.append(lm)
    s = o.modifiers.new('line', 'SOLIDIFY'); s.thickness = th; s.offset = 1; s.use_flip_normals = True; s.material_offset = len(o.data.materials) - 1
    for m in o.data.materials[:-1]: m.use_backface_culling = True
L2 = lambda c: tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) for x in c)   # sRGB の色で指定
outline(body, float(os.environ.get('LB', '0.004')), L2(tuple(float(x) for x in os.environ.get('LBC', '0.55,0.40,0.34').split(',')))); outline(hair, float(os.environ.get('LH', '0.006')), L2(tuple(c * float(os.environ.get('LHK', '0.66')) for c in HAIR_RGB)))
# ---- 光・カメラ
sun_d = bpy.data.lights.new('sun', 'SUN'); sun_d.energy = 3; sun = bpy.data.objects.new('sun', sun_d); sc.collection.objects.link(sun)
sun.rotation_euler = (math.radians(float(os.environ.get('SUNX', '50'))), 0, math.radians(float(os.environ.get('SUNZ', '-55'))))
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 0
camd = bpy.data.cameras.new('cam'); camd.lens = 85; cam = bpy.data.objects.new('cam', camd); sc.collection.objects.link(cam); sc.camera = cam
tgt = Vector((0, 0, float(os.environ.get('TZ', '0.62')))); cam.location = tgt + Vector((0.12, -1, 0.05)).normalized() * float(os.environ.get('DIST', '3.0'))
cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = int(os.environ.get('RX', 900)); sc.render.resolution_y = int(os.environ.get('RY', 1000))
sc.render.filepath = OUT; bpy.ops.render.render(write_still=True)
if not LOW:
    # 前髪に隠れた眉を 70% で透かす：①全部（眉を含む）②眉だけ ③眉だけ・カツラで隠す → ①に「②−③」を70%で重ねる
    import shutil
    vis = {o: o.hide_render for o in bpy.data.objects}
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o not in (brow,)
    sc.render.filepath = OUT + '.brow_all.png'; bpy.ops.render.render(write_still=True)
    hair.hide_render = False; hair.is_holdout = True
    sc.render.filepath = OUT + '.brow_vis.png'; bpy.ops.render.render(write_still=True)
    from PIL import Image as PI
    base = np.asarray(PI.open(OUT).convert('RGBA')).astype(np.float32) / 255
    ba = np.asarray(PI.open(OUT + '.brow_all.png').convert('RGBA')).astype(np.float32) / 255
    bv = np.asarray(PI.open(OUT + '.brow_vis.png').convert('RGBA')).astype(np.float32) / 255
    hid = np.clip(ba[..., 3] - bv[..., 3], 0, 1) * 0.7
    out = base.copy()
    out[..., :3] = base[..., :3] * (1 - hid[..., None]) + ba[..., :3] * hid[..., None]
    out[..., 3] = np.maximum(base[..., 3], hid)
    # 髪の線：髪とその線だけを描いた絵から線の画素を拾い、本番の絵で肌が見えている所に重ねる
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o is not hair
    hair.is_holdout = False
    sc.render.filepath = OUT + '.hair.png'; bpy.ops.render.render(write_still=True)
    hh = np.asarray(PI.open(OUT + '.hair.png').convert('RGBA')).astype(np.float32) / 255
    lc = np.array([c * float(os.environ.get('LHK', '0.66')) for c in HAIR_RGB], np.float32)
    isline = (np.abs(hh[..., :3] - lc).max(-1) < 0.06) & (hh[..., 3] > 0.5)
    r_, g_, b_ = out[..., 0], out[..., 1], out[..., 2]
    skin = (r_ > 0.75) & (r_ > g_) & (g_ > b_) & (out[..., 3] > 0.5)
    from scipy.ndimage import binary_dilation
    hv = (hh[..., 3] > 0.5) & (np.abs(out[..., :3] - hh[..., :3]).max(-1) < 0.03) & ~isline   # 本番の絵で見えている髪
    m_ = isline & skin & binary_dilation(hv, iterations=max(3, int(sc.render.resolution_x / 110)))
    out[m_, :3] = hh[m_, :3]
    PI.fromarray((out * 255).astype(np.uint8)).save(OUT)
if not LOW: bpy.ops.wm.save_as_mainfile(filepath='/home/claude/adv/adv_w.blend')
print('DONE', OUT)
