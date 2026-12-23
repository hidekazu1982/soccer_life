T-027 ADV（劇）用の2頭身キャラの素材（2026-12-23 指示役 Claude が Blender で作成）

■ モデル
- adv_w05.fbx：体（adv_body 20,000三角形）＋髪 w05（adv_hair 11,940）＋顔の板（adv_face 2,648）＋眉の板（adv_brow 171）＋骨11本（adv_rig：hips, spine, head, upperarm/forearm/thigh/shin の .L/.R。メイン画面の char2 と同じ名前・同じ形）。
  身長 1.0（足もと 0、頭のてっぺん 1.0、髪の上 1.087）。Blender の Z 上・-Y が正面。書き出しは char2 と同じ設定（axis_forward -Z, axis_up Y, apply_unit_scale）。
  髪・顔の板・眉の板は head の骨の子（骨に付いて動く）。体は骨の重みで動く。立ちポーズ（腕を下ろす）はかけていない＝骨の回転はコードで付ける（char2 と同じ）。
  絵は FBX に入れていない（STRIP）。adv_body.png（2048、ユニフォームはキー色：赤＝シャツ・緑＝パンツ・青＝ソックス・マゼンタ＝靴）、adv_hair_w05.png（1024、灰色。髪色を掛ける）。
- adv_w05.blend：同じ物の Blender ファイル（確認用）。

■ 顔（Unity で合成する）
- face/*.png：顔の窓 1024×1024 の上に置く部品の切り抜き。置く位置は AdvFaceParts.csv（kind,id,x,y,w,h。左上が 0,0 のピクセル）。顔の板の UV は顔の窓の 0〜1 にそのまま対応する（u = x/1024, v = 1 - y/1024）。
  - face_base：肌の色＋いつも入れる頬のピンク。端はぼかしてある（アルファ）。
  - eyes_*：両目をまとめた1枚（normal・closed（まばたき）・smile・squeeze・surprise・swirl・wink・heart・sparkle・teary・smug・rage）。
  - brow_01 / 05 / 06：眉（両方まとめた1枚）。眉の板に貼る。灰色で、色 = 灰色/127.5 × (髪色×0.65)。brow_dy は上下にずらす量（1024 のピクセル、マイナスが上）。
  - mouth_*：口。talk_normal_0〜3・talk_smile_0〜3 は口パク（0 閉じる・1 小・2 中・3 大）。
  - mark_*：しるし（青ざめ・怒りの影などは顔の窓いっぱいの絵）。
- AdvExpressions.csv：表情 13（id,name,eyes,brow,brow_dy,mouth,mark,blush,can_blink,talk）。blush は頬の赤みの濃さの倍率（face_base の頬は 1 のとき。ハート目だけ 1.6 で、mark_blush を重ねる）。
- preview_expressions.jpg：上の2つの CSV だけで 13 表情を合成した確認の絵（Unity の合成と同じ順：face_base → 目 → 口 → しるし。眉は別の板）。

■ 作り方（作り直すとき）
- build_adv_fbx.py（adv.py の骨と重みまでを使って FBX にする）、face_parts.py（facecomp.py と同じ置き方で部品を書き出す）、talk.py（口パクの口 8 枚を描く）、preview.py。
- 元の作業ファイルは ClaudeWork/claude_work_20261217.zip.part00〜07（/home/claude に戻す）。

■ 見た目の決まり（2026-12-16〜17 ユーザー決定、claude/adv-chibi-3d-prototype.md）
- 塗り：明暗2段階（境は少しやわらかい）。体（肌・服）の影色 (0.88,0.70,0.74)・境 0.45・縁の光 0.10、髪の影色 (0.62,0.62,0.84)・境 0.55・縁の光 0.12。
- 髪色：灰色（中央値150）に掛ける倍率を線形の色で計算（狙いの色 / 150/255 を、両方とも線形にしてから割る）。
- 輪郭線（裏返し）：体 0.004・色 sRGB (0.55,0.40,0.34)、髪 0.006・色 髪色×0.66。髪の線は奥行きを少し手前へずらす（額に隠れて肌色のすき間が出ないように）。
- 眉は前髪に隠れた所だけ不透明度 70% で透かす。顔の板と眉の板は光を受けない（絵の色そのまま）。
