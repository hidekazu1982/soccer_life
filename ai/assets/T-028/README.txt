T-028 お花見の舞台の素材（2026-12-23 指示役 Claude が用意）
・元：Drive「07_劇の舞台」の Meshy 製の物（prop_sakura / prop_lantern / prop_picnic の 3k_1k.glb）と Gemini の背景。picnic はお弁当とシートに分けた。
・FBX：prop_sakura 2,994 / prop_lantern 2,998 / prop_bento 1,850 / prop_sheet 1,250 三角形。底が高さ 0・真ん中が原点。書き出しの設定は adv_w05.fbx と同じ。絵は同じ名前の png（1024）。
・TheaterSets.csv：舞台の配置。Unity の座標（キャラの正面は +Z、カメラは +Z 側から -Z を見る）。画面の右は -X なので注意。
  camera の scale は縦の視野角（19度）、background の scale は板の横幅（縦は 9/16）。seat は座ったときの体の足もとの位置（y は負＝骨の付け根がシートに乗る高さ）。wing は画面の外の出入り口。
・TheaterScripts.csv：Muse の scripts_hanami_v2.csv（17行）を、ai/theater-commands.md の列に直した物。文は変えていない。
・layout_preview.jpg：同じ配置を Blender で描いた見本（左上 立つ、右上 座る、左下 夕方、右下 夜）。キャラの顔・ユニフォームの色・輪郭線は入れていない。夕方と夜の光の色も付けていない。下の2枚は座る高さを直す前の絵。
