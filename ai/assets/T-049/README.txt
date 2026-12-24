T-049 試合用3Dピッチと観客席（2026-12-24、指示役 Claude が作成。モデルもコードも Unity ではまだ確かめていない。大きさはユーザー確認ずみ）

■ ファイル
match_pitch.fbx   ピッチ一式（約3,060三角形）
pitch_grass.png   芝の絵 512（くり返し。Wrap=Repeat。白に近い絵で、色は材質の色を掛けて出す）
goal_net.png      ネットの絵 256（透明つき。Wrap=Repeat。Alpha Is Transparency をオン）
build_pitch.py    作り方（寸法・色は上のほうの数字を変えて作り直せる）
render_preview.py / preview_match・wide・net.jpg   見本

match_stand.fbx   観客席・屋根・観客・看板（約7,830三角形。うち観客 2,256人＝4,512）
match_crowd.png / match_crowd_mask.png  観客の絵 1024x512（下半分＝ふつう、上半分＝腕を上げた姿）と、服の塗り分け（白い所をクラブの色にする）
ad_board.png      看板の絵 1024x512（4種。架空の名前だけ）
build_stand.py    観客席の作り方
SoccerLifeMatchCrowd.shader / MatchPitchStage.cs / MatchPitchTestController.cs / T-049.patch  Unity に入れるコード

■ 大きさ：1 ＝ 2頭身キャラの背の高さ（髪を除く、adv_*・char2_* の高さ 1.0）。実物の 1m ＝ 0.4
原点＝センターマーク、地面の高さ＝0。Unity で X＝ゴール方向（右のゴールが ＋X）、Z＝奥（＋Z）、Y＝上
（FBX の中の座標で確かめた値。Unity に入れたら goal_right が ＋X にあるかを最初に見る）
  ピッチ                 X ±21.0、Z ±13.6（42.0 × 27.2）。外の芝はさらに 8.0 ずつ
  ペナルティエリア       ゴールラインから 6.6、Z ±8.06
  ゴールエリア           ゴールラインから 2.2、Z ±3.66
  ペナルティマーク       X ±16.6
  センターサークルの半径 3.66
  ゴールの内のり         幅 4.4（Z ±2.2）× 高さ 1.7。奥行きは上 0.55・下 1.35。ポストの半径 0.06
  ※ゴールは実物の比率（2.93×0.98）の約1.5倍の幅。頭の大きいキャラが立っても、シュートを打つ場所が残るようにするため
  ※ラインの太さは 0.06（実物の比率なら 0.048）

■ 部品（オブジェクト）
pitch_ground / goal_right_frame / goal_right_net / goal_left_frame / goal_left_net / corner_flags
・ラインは芝にはめ込んである（重ねていない）ので、チラつかない。高さをずらさなくてよい
・ネットにはブレンドシェイプが3つ：bulge_near（手前）・bulge_center・bulge_far（奥）。0→100 でふくらむ。ゴールの演出用

■ 材質の名前と色（sRGB）。プロジェクトは Gamma なので、FBX の色は使わず下の値をコードで入れる（T-034 と同じ注意）
pitch_grass_a #A3CF6B、pitch_grass_b #92C25F、pitch_apron #84B556 … SoccerLife/Diorama ＋ pitch_grass.png
pitch_line #FBFBF4、goal_post #FFFFFF、flag_pole #F4F4EE … SoccerLife/Diorama（絵なし）
flag_cloth #F2C230 … SoccerLife/Diorama。クラブの色に替えてもよい
goal_net #FFFFFF … 半透明・両面（Cull Off）の材質 ＋ goal_net.png。例：Sprites/Default

■ 観客席（match_stand.fbx）
match_stand（席）/ match_roof（屋根）/ match_crowd（観客）/ match_ads（看板）
・奥と左右のコの字。手前（カメラの側、Z＝-16 より手前）は作っていない。カメラを奥から手前へ向けると何もない
・席の前の壁：X ±26、Z 17.8。席は12段、高さ 5.8、屋根の高さ 8.6〜9.7。看板：奥 Z 15.8、左右 X ±24
・材質：stand_seat・stand_club1 は自分のクラブの1色目。crowd_home は自分、crowd_away（左奥の角の1ブロック）は相手の色
・match_crowd は UV が2組ある。UV2.x＝動きのずれ、UV2.y＝席が埋まる順番。Generate Lightmap UVs をオンにすると UV2 が消えるので必ずオフ

■ 入れていない物：手前の観客席・ベンチ・照明塔・当たり判定（Collider）。ボールは MatchPitchStage.cs が作る
