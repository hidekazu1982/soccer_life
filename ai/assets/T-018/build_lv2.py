# 段階2（Lv2）の敷地 site_lv2.fbx を作る。
# site_lv1.fbx を土台に、4施設を段階2に作り替える。道・広場・木・カメラ・ライトは lv1 のまま。
# 座標は Blender（x=右、y=奥、z=上、単位はキャラの背の高さ=1）。手前は -y。
import bpy, bmesh, math, sys, os
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'site_lv2.fbx')

# ---- 読み込み -----------------------------------------------------------
bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, 'site_lv1.fbx'))
lv1 = set(o.name for o in bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, 'site_lv3.fbx'))
for o in list(bpy.data.objects):
    if o.name not in lv1:
        bpy.data.objects.remove(o, do_unlink=True)

def mat(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.get(name + '.001')
    if m is None:
        raise KeyError(name)
    return m

KEEP = {'plaza', 'plaza_front', 'plaza_road', 'plaza2', 'plaza_path', 'Camera', 'Light'}
def is_shared(o):
    return o.name in KEEP or o.name.startswith('tree')

src = {o.name: o for o in bpy.data.objects if not is_shared(o)}   # lv1 の施設の部品（複製の元）
col = bpy.context.scene.collection
made = []

# ---- 形を作る道具 ---------------------------------------------------------
TILE = {'siding': 1.2, 'roof_metal': 2.0, 'glass_mullion': 1.5, 'panel': 1.5, 'wood_deck': 1.0, 'solar': 1.5}

def uv_box(bm, tile):
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = l.vert.co
            if ax == 0:   u, v = p.y, p.z
            elif ax == 1: u, v = p.x, p.z
            else:         u, v = p.x, p.y
            l[uv].uv = (u / tile, v / tile)

def new_obj(name, bm, m, origin):
    me = bpy.data.meshes.new(name)
    uv_box(bm, TILE.get(m.name.split('.')[0], 1.0))
    bm.to_mesh(me); bm.free()
    me.materials.append(m)
    o = bpy.data.objects.new(name, me)
    o.location = origin
    col.objects.link(o)
    made.append(o)
    return o

def box(name, cx, cy, w, d, z0, h, m):
    """中心 (cx,cy)、幅 w（x）・奥行き d（y）、下 z0・高さ h の箱。原点は底の中心。"""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= w; v.co.y *= d; v.co.z = (v.co.z + 0.5) * h
    return new_obj(name, bm, mat(m), Vector((cx, cy, z0)))

def gable(name, cx, cy, w, d, z0, h, m, ridge_along_x=True):
    """切妻の三角屋根（三角柱）。底の大きさ w×d、高さ h。"""
    bm = bmesh.new()
    if ridge_along_x:
        pts = [(-w/2, -d/2, 0), (w/2, -d/2, 0), (w/2, d/2, 0), (-w/2, d/2, 0), (-w/2, 0, h), (w/2, 0, h)]
        vs = [bm.verts.new(p) for p in pts]
        for f in [(0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)]:
            bm.faces.new([vs[i] for i in f])
    else:
        pts = [(-w/2, -d/2, 0), (w/2, -d/2, 0), (w/2, d/2, 0), (-w/2, d/2, 0), (0, -d/2, h), (0, d/2, h)]
        vs = [bm.verts.new(p) for p in pts]
        for f in [(0, 1, 4), (2, 3, 5), (1, 2, 5, 4), (3, 0, 4, 5), (0, 3, 2, 1)]:
            bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return new_obj(name, bm, mat(m), Vector((cx, cy, z0)))

def bbox_center(o):
    ws = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector(((min(v.x for v in ws) + max(v.x for v in ws)) / 2,
                   (min(v.y for v in ws) + max(v.y for v in ws)) / 2,
                   min(v.z for v in ws)))

def dup(srcname, name, cx, cy, sx=1.0, sy=1.0, sz=1.0, rot=None, swap=None):
    """lv1 の部品を複製し、底の中心が (cx,cy) に来るように置く。swap で材質を入れ替える。"""
    s = src[srcname]
    o = s.copy()
    o.data = s.data.copy()
    o.name = name
    col.objects.link(o)
    # 原点を底の中心へ移す（大きさを変えても位置がずれないように）
    c = bbox_center(o)
    local = o.matrix_world.inverted() @ c
    o.data.transform(__import__('mathutils').Matrix.Translation(-local))
    o.location = c
    if rot is not None:
        o.rotation_euler.z = rot
    o.scale = (s.scale[0] * sx, s.scale[1] * sy, s.scale[2] * sz)
    o.location = Vector((cx, cy, c.z))
    if swap:
        for i, m in enumerate(o.data.materials):
            if m and m.name.split('.')[0] in swap:
                o.data.materials[i] = mat(swap[m.name.split('.')[0]])
    made.append(o)
    return o

# ======================================================================
# スタジアム 段階2（中心 (40,30)）。収容 4.3 万人まで。屋根は奥の長辺のスタンドだけ
# （手前に屋根があると固定カメラでピッチが隠れるため）。足もとの広さ 46×40。
# ======================================================================
SX, SY = 40.0, 30.0
box('st2_concourse', SX, SY, 46.0, 40.0, -0.02, 0.04, 'concrete')
box('st2_apron', SX, SY, 26.0, 18.6, -0.01, 0.04, 'grass2')
dup('pitch_surface.001', 'st2_pitch', SX, SY)
dup('goal_frame.002', 'st2_goal_frame', SX - 10.5, SY)
dup('goal_frame.003', 'st2_goal_frame.001', SX + 10.5, SY)
dup('goal_net.002', 'st2_goal_net', SX - 11.0, SY)
dup('goal_net.003', 'st2_goal_net.001', SX + 11.0, SY)

def stand(prefix, cx, cy, length, depth, tiers, top, facing, aisles=3):
    """段々のスタンド。facing はピッチの向き（'-y' ならピッチは手前＝-y 側）。
    段ごとに、コンクリートの段と、上面の座席（クラブ色）を重ねる。"""
    step_d = depth / tiers
    step_h = top / tiers
    for i in range(tiers):
        # ピッチ側の段が低く、外側ほど高い
        off = (i + 0.5) * step_d - depth / 2
        h = step_h * (i + 1)
        if facing in ('-y', '+y'):
            sgn = 1 if facing == '-y' else -1
            x, y, w, d = cx, cy + sgn * off, length, step_d
        else:
            sgn = 1 if facing == '-x' else -1
            x, y, w, d = cx + sgn * off, cy, step_d, length
        box(f'{prefix}_tier{i}', x, y, w, d, 0.0, h - 0.12, 'concrete')
        box(f'{prefix}_seat{i}', x, y, w * (0.98 if w > d else 0.8), d * (0.8 if w > d else 0.98), h - 0.12, 0.12, 'club_seat')
    # 通路（階段）：段ごとに少しだけ高い細い帯（座席の列を区切る）
    for a in range(aisles):
        t = (a + 1) / (aisles + 1) - 0.5
        for i in range(tiers):
            off = (i + 0.5) * step_d - depth / 2
            h = step_h * (i + 1)
            if facing in ('-y', '+y'):
                sgn = 1 if facing == '-y' else -1
                box(f'{prefix}_aisle{a}_{i}', cx + t * length, cy + sgn * off, 0.6, step_d * 0.96, 0.0, h + 0.02, 'concrete')
            else:
                sgn = 1 if facing == '-x' else -1
                box(f'{prefix}_aisle{a}_{i}', cx + sgn * off, cy + t * length, step_d * 0.96, 0.6, 0.0, h + 0.02, 'concrete')
    # 外側の壁
    if facing in ('-y', '+y'):
        sgn = 1 if facing == '-y' else -1
        box(f'{prefix}_back', cx, cy + sgn * (depth / 2 + 0.15), length, 0.3, 0.0, top + 0.4, 'concrete_dark')
    else:
        sgn = 1 if facing == '-x' else -1
        box(f'{prefix}_back', cx + sgn * (depth / 2 + 0.15), cy, 0.3, length, 0.0, top + 0.4, 'concrete_dark')

# 奥のメインスタンド（屋根つき）
stand('st2_main', SX, SY + 9.6 + 4.0, 30.0, 8.0, 6, 5.4, '-y', aisles=4)
box('st2_roof', SX, SY + 14.0, 31.0, 7.6, 7.2, 0.3, 'white')
box('st2_roof_trim', SX, SY + 10.15, 31.0, 0.12, 7.0, 0.5, 'club_trim')
for k, x in enumerate([-15.0, -5.0, 5.0, 15.0]):
    box(f'st2_roof_col{k}', SX + x, SY + 17.6, 0.4, 0.4, 0.0, 7.2, 'steel')
# 手前のスタンド（低く、屋根なし。ピッチが見えるように）
stand('st2_near', SX, SY - 9.6 - 2.3, 26.0, 4.6, 3, 1.8, '+y', aisles=3)
# 左右のゴール裏スタンド
stand('st2_end', SX - 13.3 - 3.0, SY, 18.0, 6.0, 4, 3.4, '+x', aisles=2)
stand('st2_end.001', SX + 13.3 + 3.0, SY, 18.0, 6.0, 4, 3.4, '-x', aisles=2)
# 外周の柵（lv1 の柵を足もとの広さに合わせて伸ばす）
dup('fence_frame.001', 'st2_fence_frame', SX, SY, 46.4 / 35.9, 40.4 / 32.0, 1.0)
dup('fence_mesh.001', 'st2_fence_mesh', SX, SY, 46.4 / 35.8, 40.4 / 32.0, 1.0)
# 照明（四すみ、lv1 より高く）
for k, (dx, dy) in enumerate([(-21.0, -18.0), (-21.0, 18.0), (21.0, -18.0), (21.0, 18.0)]):
    dup('light_pole.004', f'st2_light_pole{k}', SX + dx, SY + dy, 1.0, 1.0, 1.25)
# 得点板（ゴール裏スタンドの上）と入口（奥）
dup('scoreboard.001', 'st2_scoreboard', SX + 19.5, SY + 8.0, 1.3, 1.0, 1.3)
dup('sb_leg.002', 'st2_sb_leg', SX + 19.5, SY + 8.0, 1.0, 1.0, 1.75)
dup('entrance', 'st2_entrance', SX, SY + 20.6, 1.4, 1.0, 1.0)
dup('entrance_door', 'st2_entrance_door', SX, SY + 21.8, 1.4, 1.0, 1.0)

# ======================================================================
# 練習場 段階2：ピッチ2面（天然芝と人工芝）。足もと 49×21、中心 (-37,-27)
# ======================================================================
PX, PY = -37.0, -27.0
box('pr2_base_grass', PX, PY, 49.0, 21.0, -0.02, 0.04, 'ground')
dup('pitch_surface', 'pr2_pitch', PX - 12.0, PY)
dup('pitch_surface', 'pr2_pitch_turf', PX + 12.0, PY, swap={'grass': 'turf', 'grass2': 'turf2'})
dup('running_path', 'pr2_running_path', PX - 12.0, PY, 0.92, 1.0, 1.0)
for k, x in enumerate([-22.5, -1.5, 1.5, 22.5]):
    dup('goal_frame' if x < 0 else 'goal_frame.001', f'pr2_goal_frame{k}', PX + x, PY)
    dup('goal_net' if x < 0 else 'goal_net.001', f'pr2_goal_net{k}', PX + x + (-0.5 if x < 0 else 0.5), PY)
dup('mini_goal', 'pr2_mini_goal', PX + 17.0, PY - 1.8)
dup('mini_goal.001', 'pr2_mini_goal.001', PX + 17.0, PY + 1.8)
dup('fence_frame', 'pr2_fence_frame', PX, PY, 48.4 / 25.6, 20.4 / 18.2, 1.0)
dup('fence_mesh', 'pr2_fence_mesh', PX, PY, 48.4 / 25.5, 20.4 / 18.1, 1.0)
for k, (dx, dy) in enumerate([(-23.5, -9.4), (-23.5, 9.4), (0.0, -9.4), (0.0, 9.4), (23.5, -9.4), (23.5, 9.4)]):
    dup('light_pole', f'pr2_light_pole{k}', PX + dx, PY + dy, 1.0, 1.0, 1.15)
for k, x in enumerate([-16.0, -9.0, 9.0, 16.0]):
    dup('bench_shelter', f'pr2_bench_shelter{k}', PX + x, PY + 8.3)
dup('scoreboard', 'pr2_scoreboard', PX - 5.0, PY + 8.6)
dup('sb_leg', 'pr2_sb_leg', PX - 5.8, PY + 8.6)
dup('sb_leg.001', 'pr2_sb_leg.001', PX - 4.2, PY + 8.6)
dup('shed', 'pr2_shed', PX + 21.5, PY - 8.0)

# ======================================================================
# クラブハウス 段階2：2階建て。中心 (-6,32)、正面（手前）は y=28
# ======================================================================
CX, CY = -6.0, 32.0
box('ch2_plinth', CX, CY, 19.0, 10.0, 0.0, 0.2, 'concrete')
box('ch2_body', CX, CY, 17.0, 8.0, 0.2, 2.7, 'siding')
box('ch2_slab', CX, CY, 17.6, 8.6, 2.9, 0.3, 'white')
box('ch2_body2', CX, CY + 0.3, 16.4, 7.4, 3.2, 2.4, 'white')
box('ch2_glass2', CX, CY - 3.42, 15.6, 0.1, 3.5, 1.7, 'glass_mullion')
box('ch2_roof', CX, CY + 0.3, 17.2, 8.2, 5.6, 0.3, 'concrete_dark')
box('ch2_roof_trim', CX, CY - 3.82, 17.2, 0.12, 5.55, 0.45, 'club_trim')
for k, x in enumerate([-6.0, -3.0, 3.0, 6.0]):
    box(f'ch2_win{k}', CX + x, CY - 4.04, 1.8, 0.1, 1.1, 1.2, 'glass_mullion')
    box(f'ch2_sill{k}', CX + x, CY - 4.12, 2.0, 0.2, 1.0, 0.08, 'concrete_dark')
box('ch2_door', CX, CY - 4.04, 2.2, 0.1, 0.2, 2.1, 'glass_mullion')
box('ch2_canopy', CX, CY - 5.0, 5.0, 2.0, 2.45, 0.18, 'white')
box('ch2_canopy_post', CX - 2.2, CY - 5.8, 0.2, 0.2, 0.2, 2.25, 'steel')
box('ch2_canopy_post.001', CX + 2.2, CY - 5.8, 0.2, 0.2, 0.2, 2.25, 'steel')
for k in range(3):
    box(f'ch2_step{k}', CX, CY - 5.3 + k * 0.3, 3.2 - k * 0.4, 0.6, 0.0, 0.1 * (k + 1), 'concrete')
box('ch2_win_side', CX - 8.54, CY, 0.1, 2.0, 1.1, 1.2, 'glass_mullion')
box('ch2_win_side.001', CX + 8.54, CY, 0.1, 2.0, 1.1, 1.2, 'glass_mullion')
box('ch2_rooftop_unit', CX - 4.0, CY + 1.5, 1.6, 1.1, 5.9, 0.5, 'concrete_dark')
box('ch2_rooftop_unit.001', CX + 3.5, CY + 1.8, 1.2, 0.9, 5.9, 0.4, 'concrete_dark')
for k, x in enumerate([-7.5, 7.5]):
    box(f'ch2_planter{k}', CX + x, CY - 4.6, 2.4, 0.8, 0.0, 0.45, 'wood_deck')
    box(f'ch2_planter_green{k}', CX + x, CY - 4.6, 2.2, 0.6, 0.45, 0.12, 'grass')
dup('ac', 'ch2_ac', CX - 10.0, CY - 2.0)
dup('ac_fan', 'ch2_ac_fan', CX - 10.0, CY - 2.2)
dup('board', 'ch2_board', CX + 9.6, CY - 5.0)
dup('board_leg', 'ch2_board_leg', CX + 9.0, CY - 5.0)
dup('board_leg.001', 'ch2_board_leg.001', CX + 10.2, CY - 5.0)
dup('board_roof', 'ch2_board_roof', CX + 9.6, CY - 5.0)

# ======================================================================
# トレーニング室 段階2：2階建ての棟と、切妻屋根の小さな体育館。中心 (-40,32)
# ======================================================================
TX, TY = -40.0, 32.0
box('tr2_base', TX, TY, 22.0, 11.0, 0.0, 0.2, 'concrete')
# 棟（左）
AX = TX - 4.5
box('tr2_body', AX, TY, 11.0, 8.0, 0.2, 4.8, 'panel')
box('tr2_slab', AX, TY, 11.4, 8.4, 2.5, 0.25, 'white')
box('tr2_glass0', AX, TY - 4.04, 9.4, 0.1, 0.9, 1.4, 'glass_mullion')
box('tr2_glass1', AX, TY - 4.04, 9.4, 0.1, 3.2, 1.4, 'glass_mullion')
box('tr2_roof', AX, TY, 11.2, 8.2, 5.0, 0.2, 'concrete_dark')
box('tr2_parapet', AX, TY, 11.6, 8.6, 5.0, 0.45, 'white')
box('tr2_fascia', AX, TY - 4.32, 11.6, 0.1, 4.6, 0.4, 'club_trim')
box('tr2_door', AX - 3.6, TY - 4.06, 1.6, 0.1, 0.2, 2.1, 'glass_mullion')
box('tr2_hood', AX - 3.6, TY - 4.5, 2.2, 0.9, 2.35, 0.12, 'concrete_dark')
box('tr2_solar', AX - 2.4, TY + 0.8, 3.6, 2.2, 5.3, 0.25, 'solar')
box('tr2_solar.001', AX + 2.0, TY + 0.8, 3.6, 2.2, 5.3, 0.25, 'solar')
# 体育館（右）
HX = TX + 6.0
box('tr2_hall_wall', HX, TY + 0.5, 8.0, 10.0, 0.2, 3.6, 'siding')
gable('tr2_hall_roof', HX, TY + 0.5, 8.6, 10.6, 3.8, 1.4, 'roof_metal', ridge_along_x=False)
box('tr2_hall_eave', HX, TY + 0.5, 8.6, 10.6, 3.72, 0.1, 'roof_metal')
box('tr2_hall_glass', HX, TY - 4.54, 6.4, 0.1, 2.2, 1.1, 'glass_mullion')
box('tr2_hall_door', HX, TY - 4.56, 2.0, 0.1, 0.2, 1.9, 'concrete_dark')
box('tr2_hall_trim', HX, TY - 4.6, 8.0, 0.1, 3.45, 0.3, 'club_trim')
dup('ac.002', 'tr2_ac', TX - 10.0, TY + 2.5)
dup('ac_fan.002', 'tr2_ac_fan', TX - 10.2, TY + 2.5)
dup('shed.001', 'tr2_shed', TX + 11.5, TY + 3.0)
dup('shed_roof', 'tr2_shed_roof', TX + 11.5, TY + 3.0)

# ---- lv1 の施設の部品を消して書き出す ------------------------------------------
for o in list(src.values()):
    bpy.data.objects.remove(o, do_unlink=True)
for m in list(bpy.data.meshes):
    if m.users == 0:
        bpy.data.meshes.remove(m)

tris = 0
for o in bpy.data.objects:
    if o.type == 'MESH':
        tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
print('objects', len(bpy.data.objects), 'tris', tris)
print('unit scale before', bpy.context.scene.unit_settings.scale_length)
bpy.context.scene.unit_settings.scale_length = 1.0
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=False, apply_scale_options='FBX_SCALE_UNITS', object_types={'MESH', 'CAMERA', 'LIGHT'},
                         mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
print('wrote', OUT)
