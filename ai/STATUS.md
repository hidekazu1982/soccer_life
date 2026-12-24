# 作業の記録（書く人：作業役）

新しい記録を上に追加してください。書き方：

```
## 2026-12-16 T-000 タスク名（作業役）
- 変えたファイル：
- したこと：
- Unity Console のエラー：0 件 ／ 確かめられなかった（理由）
- CHANGES_NEXT.md：追記した行 ／ 記載なし（理由）
- コミット：
- 気になったこと：
```

---

## 2026-12-24 T-051 試合の3D化の第2段：サッカーの動き14種と場面5つを入れ、デバッグメニューのピッチで再生できるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Match3D/soccer_motion.bytes`（と `.meta`）、`Assets/SoccerLife/Scripts/Match3D/SoccerMotionData.cs`・`SoccerPoseMath.cs`・`SoccerPoseRig.cs`・`MatchPitchStage.Motion.cs`（と各 `.meta`）、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.cs`・`MatchPitchTestController.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Resources/Adv/AdvExpressions.csv`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-051/unity_goal.png`・`unity_celebrate.png`・`unity_slide.png`・`unity_dodge.png`・`unity_header.png`
- したこと：
  - **手順 1（新規ファイル配置・パッチ適用）**：
    - `ai/assets/T-051/` から `soccer_motion.bytes` を `Assets/SoccerLife/Resources/Match3D/` へ、`SoccerMotionData.cs`・`SoccerPoseMath.cs`・`SoccerPoseRig.cs`・`MatchPitchStage.Motion.cs` を `Assets/SoccerLife/Scripts/Match3D/` へ配置（全 5 ファイル SHA256 一致確認、Unity リフレッシュで `.meta` 生成）。
    - `ai/assets/T-051/T-051.patch` をクリーンに適用（`MatchPitchStage.cs`・`MatchPitchTestController.cs`・`AdvCharacter.cs`・`AdvExpressions.csv`〔表情 6 行 `focus`・`shout`・`call`・`dive`・`closed`・`relief` を追加し計 19 種〕）。既存ファイルの BOM・改行コードを維持（`MatchPitchStage.cs`・`MatchPitchTestController.cs`・`AdvExpressions.csv` は BOM なし・LF、`AdvCharacter.cs` は BOM なし・CRLF）。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **待ち時間・エディタ fps（選手 14 人の「パスからゴール」PlayMode 実測）**：
    - `MatchPitchStage` 初期化：`0.846` 秒
    - `PlayScene(0)`（14 人生成＋初回描画）を開いたときの待ち時間：**`0.851` 秒**
    - エディタでの `TickAndRender`（1920×1080 MSAA 4x・30 フレーム計測）：平均 **約 `451` fps**（1 フレーム平均約 `2.2` ms、最遅約 `3` ms）
  - **完了条件 1〜7 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証、指示役の注意に従い 1 回 1〜2 場面に分割し都度 `Dispose()` ＋ `Resources.UnloadUnusedAssets()` を実施）**：
    1. 場面 5 つすべて再生でき、見本の動画・絵と同じ動き・向き・カメラ（左右・前後逆転や手足首のねじれなし）：OK（`パスからゴール`〔14 人・7.17s〕・`ドリブルを奪う`〔7 人・4.27s〕・`パスを切る`〔7 人・4.17s〕・`かわして抜く`〔7 人・3.87s〕・`ヘディング`〔9 人・5.57s〕の 5 場面すべてを確認し、`unity_goal.png`・`unity_celebrate.png`・`unity_slide.png`・`unity_dodge.png`・`unity_header.png` および `intercept` の撮影画像を見本 `preview_motion.jpg` と目視照合済み）。
    2. 選手の表情が場面の中で変わる：OK（`パスからゴール` で `call -> focus -> shout -> normal -> sparkle -> smile`・`focus -> dive -> tear`、`ドリブルを奪う` で `focus -> surprise -> tear`・`focus -> shout -> sparkle -> smile` 等を確認。`[Match3D]` の表情不足警告 0 件、画像でも真剣・叫び・驚き・必死・キラキラ・笑顔の変化を目視確認）。
    3. 接地・スライディング＆横っ飛びの突き抜けなし・両手を上げた喜び時のシャツ脇：OK（`BakeMesh` 実測で接地良好、スライディング時も `minY = 0.005`〔Scene 1〕・`-0.010`〔Scene 2〕・`0.013`〔Scene 3〕で地面突き抜けなし。横っ飛びは `goal_net.png`・`header_net.png`・単体 `gk_dive_l` 撮影画像で地面突き抜けなしを目視確認。両手を上げて喜ぶ場面 `unity_celebrate.png` および単体 `celebrate` でシャツの脇が三角にとがらないことを目視確認）。
    4. ゴールの演出・芝の切れ端・ボールの回転：OK（`パスからゴール` で右ゴール奥側 `bulge_far` が最大約 `74` に膨らみ観客 `_Cheer` 上昇、`ヘディング` で右ゴール手前側 `bulge_near = 74.1`〔`bulge_far = 0.0`〕に膨らみ観客 `_Cheer = 0.85` 上昇を目視確認。スライディング 3 場面で `puff` 最大 20〜22 個〔芝の切れ端 `m3d_puff_grass` 最大 16〜17 個〕が飛ぶことを目視確認。ボールの黒い五角形パッチ 12 個が表示され、転がりに合わせて 1626°〜2755° 回転することを確認）。
    5. 「動き：1つずつ」全 14 種と「速さ：ゆっくり」：OK（`run`・`dribble`・`pass`・`shoot`・`header`・`hurdle`・`slide`・`lunge`・`stumble`・`gk_ready`・`gk_dive_l`・`celebrate`・`idle`・`slump` の 14 種すべてエラーなく順に再生。`MotionSpeed = 0.4f` で通常 `1.0f` と同じ実時間経過後の進行が遅くなることを確認）。
    6. 「動きを止める」復帰・既存操作・開け閉め 5 回：OK（`SetView` で `MotionPlaying = False`・立っている選手 6 人へ復帰し、カメラ左攻め・左ゴール演出〔`leftGoalNet = 51.2`〕・観客の入り `0.30`・選手の非表示／再表示〔`0 / 6`〕が従来どおり動作。開け閉め 5 回くり返しでエラー 0 件）。
    7. 劇 2 本と「劇のキャラを表示」の回帰確認：OK（`relation_friend_01`〔昼・15/15 完了〕・`season_christmas_01`〔夜・17/17 完了〕・`AdvStage` / `AdvCharacter`〔全 19 表情切替・全身・うなずく・口パク〕を実行・撮影して目視確認し、キャラの体が崩れないことを確認）。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`warningCount: 0`、`[Match3D]`・`[Adv]` のエラーおよび警告も 0 件）
- CHANGES_NEXT.md：`- デバッグメニューの試合（3D）に、サッカーの動き14種と場面5つの再生を追加`
- コミット：`2cc66a0`（`T-051 試合の3D化の第2段：サッカーの動き14種と場面5つを入れ、デバッグメニューのピッチで再生できるようにする`）
- 気になったこと：なし

---

## 2026-12-24 T-050 3Dの劇：続きものの劇「友達から恋人になるまで」5話を足し、1話から順に続けて見られるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterWindowView.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-050/unity_recap.png`・`unity_story_04.png`・`unity_story_05.png`・`unity_list.png`
- したこと：
  - **仕様 1（台本置換）**：`ai/assets/T-050/TheaterScripts.csv`（既存 19 本＋新規 5 本 `story_love_a_01`〜`05`＝計 24 本、UTF-8・BOM なし）で `Assets/SoccerLife/Resources/Theater/TheaterScripts.csv` を置き換え。T-047 以降の Assets 側台本への独自修正が無いことを先頭 290 行の比較で確認済み。
  - **仕様 2（読み込み）**：`TheaterScriptDef` に `Story`・`Episode`・`MemoryAdd`・`Recap` を追加し、`TheaterDirector.LoadScripts()` で 13〜16 列目を読むように対応。列が無い行・空欄は空文字と 0 のまま、値が何行目に書いてあっても読めるように実装。
  - **仕様 3（「前回」の 1 行）**：`TheaterDirector.PlayMode` に `Recap` を追加し、`Recap` が空でない話では最初の命令を始める前に「前回：〇〇」（`{A}`・`{B}` 展開済み）を `TheaterWindowView.DrawResultWindow` で表示。この間は役者を出さず舞台のみ表示し、タップまたは 2.5 秒待機（早送り ×3 なら約 0.83 秒に短縮）で `Action` に移って 1 つ目の命令を開始。
  - **仕様 4（続けて見る）**：`TheaterTestController` で結果終了処理（`LateUpdate` と `DrawPlayback` のタップ）を共通関数 `HandleDirectorFinished()` に統合（1 回のタップで 2 話進まない）。同じ `Story` の次話（`Episode + 1`）があれば一覧に戻らず `StartNextEpisode` で前の話の `Dispose()` ＋ `Resources.UnloadUnusedAssets()` を行ったあと、同じ 2 人・同じ早送り状態・時間帯は昼からすぐ開始。最終話後および既存 19 本は従来どおり一覧に戻る。「最初から」はその話の最初（「前回」の 1 行）に戻り、「閉じる」で劇を終える。また PlayMode 実機検証向けに `TheaterTestController` の公開状態プロパティ／操作メソッド（`SetKindFilter`・`TapPlayback`・`PlayScript` 等）と `TheaterDirector.GetActorHairStyle` を整備。
  - **仕様 5（役者の選び方）**：`TheaterTestController.PickActorsFromSquad` で、条件が「異性」なら男女 1 人ずつ、きっかけが「恋人になる」なら 18 歳以上（`Player.Age >= 18`）からランダム選出。片方指定時は相手の異性（および 18 歳以上）から選び、2 人とも指定時は同性でもそのまま再生。条件に合う選手がいなければ従来選出へ戻し `[Theater]` 警告を 1 行出力。自クラブ無し時は「異性」台本のみ B を男性「ハルト」に変更。条件が空かつきっかけも「恋人になる」でない台本の選び方は従来どおり。
  - **仕様 6（一覧表示）**：続きものは行ラベルに話数を追加（例：`【恋人になる】 第1話 story_love_a_01  （舞台：ベンチ / 17行）`）。並びは CSV 順のまま。
  - **仕様 7（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 2 行を追記（CSV・C# 3 ファイルは BOM なし維持）。
  - **完了条件 1〜6 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証、指示役の注意に従い 1 回 1〜2 本に分割して都度 `CloseTheater`＋`Resources.UnloadUnusedAssets()` を実施）**：
    1. 5 話とも最後まで再生完了・顔かぶりなし・枠はみ出しなし：OK（`story_love_a_01`〔17/17・`minHeadDx=324.4px`・最長 17 字〕、`02`〔16/16・`596.6px`・23 字〕、`03`〔17/17・`324.3px`・20 字〕、`04`〔17/17・`596.2px`・21 字、`unity_story_04.png` 目視確認〕、`05`〔18/18・`324.4px`・24 字、`unity_story_05.png` 目視確認〕）。
    2. 連続再生・同じ 2 人・早送り維持・昼開始・最終話後の一覧戻り：OK（1→2 話で `sameCast=True`〔ばなな Female `w05`・さつまいも Male `m03`〕・`ff=True`・`tod=Day`〔1 話で夜に変えても 2 話は昼開始〕・`picker=False`、4→5 話で `sameCast=True`〔くま Male `m03`・ぱんだ Female `w01`〕・`tod=Day`、5 話結果タップ後に `picker=True`・`activeDir=False` を実測確認）。
    3. 2〜5 話の「前回：〇〇」表示と進行（タップ／待機）、1 話と既存 19 本での非表示：OK（2 話開始時に `mode=Recap`・`visibleActors=0`・`unity_recap.png` 目視確認、タップで `Action` 遷移、待機テストで通常 `2.0s=Recap → 2.6s=Action`・早送り ×3 で `0.8s=Recap → 0.9s=Action`、3〜4 話で `{B}` 展開確認。1 話および既存 19 本は `Recap` なし）。
    4. 役者ランダム選出 10 回検証（再生なし、16〜17 歳含む 25 人クラブ）：OK（10/10 回すべて男女 1 人ずつ・2 人とも 18 歳以上。片方指定・2 人同性指定・自クラブ無しのミオ＆ハルトも確認）。
    5. 既存台本 2 本の回帰確認：OK（`relation_friend_01` は昼開始・Recap なし・15/15 完了後に一覧戻り、`season_christmas_02` は夜開始・Recap なし・20/20 完了後に一覧戻り）。
    6. 途中の「閉じる」「最初から」：OK（2 話の「最初から」で同じ 2 人のまま 2 話の「前回」へ復帰、3 話途中の「閉じる」で `IsTheaterOpen=False`・`activeDir=False` となりメイン画面へ戻ることを確認）。一覧の話数表示は `unity_list.png` で目視確認済み。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Theater]` 警告も 0 件）
- CHANGES_NEXT.md：
  - `- 3Dの劇に、友達から恋人になるまでの続きものの劇を5本追加`
  - `- 3Dの劇で、続きものの劇を1話から順に続けて見られる機能を追加`
- コミット：`1496270`（`T-050 3Dの劇：続きものの劇「友達から恋人になるまで」5話を足し、1話から順に続けて見られるようにする`）
- 気になったこと：なし

---

## 2026-12-24 T-049 試合の3D化の第1段：3Dのピッチと観客席を入れ、デバッグメニューで見た目と重さを確かめられるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Match3D/`（`match_pitch.fbx`・`match_stand.fbx`・`pitch_grass.png`・`goal_net.png`・`match_crowd.png`・`match_crowd_mask.png`・`ad_board.png`・`SoccerLifeMatchCrowd.shader` と各 `.meta`、フォルダ `.meta`）、`Assets/SoccerLife/Scripts/Match3D/`（`MatchPitchStage.cs`・`MatchPitchTestController.cs` と各 `.meta`、フォルダ `.meta`）、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-049/unity_right.png`・`unity_left.png`・`unity_goal.png`・`unity_wide.png`
- したこと：
  - **手順 1（ファイル配置・パッチ適用）**：`ai/assets/T-049/` から指定のモデル・テクスチャ・シェーダーを `Assets/SoccerLife/Resources/Match3D/` へ、C# 2 ファイルを `Assets/SoccerLife/Scripts/Match3D/` へ配置し、`T-049.patch` をクリーンに適用（`Main3DHook.cs`・`GameRunner.cs`）。
  - **手順 2（FBX 読み込み設定）**：`match_pitch.fbx`・`match_stand.fbx` の `ModelImporter` を `Load3D/site_lv3.fbx` と同設定に統一（`materialImportMode = 2`〔材質読み込みオン〕、`importBlendShapes = 1`〔オン〕、`generateSecondaryUV = 0`〔Generate Lightmap UVs オフ、UV2 9,024 頂点を保持〕、新規 GUID）。
  - **手順 3（画像読み込み設定）**：5 枚すべて `mipmapEnabled = true`、Android Override 有効化。
    - `pitch_grass.png`：Wrap=`Repeat`、sRGB=オン、Android=`ASTC_6x6`
    - `goal_net.png`：Wrap=`Repeat`、`Alpha Is Transparency`=オン、sRGB=オン、Android=`ASTC_4x4`
    - `match_crowd.png`：Wrap=`Clamp`、`Alpha Is Transparency`=オン、`Mip Maps Preserve Coverage`=オン、sRGB=オン、Android=`ASTC_4x4`
    - `match_crowd_mask.png`：Wrap=`Clamp`、sRGB=オフ、Android=`ASTC_6x6`
    - `ad_board.png`：Wrap=`Clamp`、sRGB=オン、Android=`ASTC_4x4`
  - **手順 4（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **FBX の向きとコード上の補正（`MatchPitchStage.cs`）**：
    - `match_pitch.fbx`・`match_stand.fbx` を Unity にインポートしたところ、全メッシュ子ノードに `localEulerAngles = (0, 180, 0)` が付き、`goal_right_frame` が `X = -21.63`・`goal_left_frame` が `X = +21.63`・観客席が `Z = -6.30`（手前側）に向いていたため、FBX は作り直さず `MatchPitchStage.Place()` で `go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f)` を入れて設計どおり（右ゴール `+X`・左ゴール `-X`・奥スタンド `+Z`・アウェーブロック左奥）に補正。
    - また `MatchPitchStage.Dispose()` で `Object.Destroy(_root)` の直前に `_root.SetActive(false)` を入れ、同一フレーム内での切替・再オープン時に破棄待ちの旧ステージが同じ Layer 29・同一座標へ重なり映らないようにした。光の強さ・カメラ・影の濃さ等の数値は変更なし。
  - **完了条件 1〜6 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証、青系クラブ `emblem=7`〔ハリネズミ・ディナモ、`#0056A8`〕で撮影）**：
    1. ピッチ・ゴール・観客席・看板が画面いっぱいに出て、右へ攻めるカメラ（`unity_right.png`）でゴールが右、左へ攻めるカメラ（`unity_left.png`）でゴールが左に見える。看板の文字（`GO FOR GOAL!`・`MATCH DAY LIVE`・`SL SPORTS`・`SOCCER LIFE`）も左右正常：OK。
    2. 色が見本（`preview_match.jpg`・`preview_wide.jpg`・`preview_net.jpg`）に近く濃すぎ・白飛びなし。面の裏返り・欠けなし。ラインのチラつきなし：OK。
    3. ゴールの演出：右ゴール（`unity_goal.png`・`t=0.50s` で `netRMax=69.5`・ボール `(22.26, 0.95, -1.35)`、さらに `t=0.75s` で `_Cheer=0.85` により観客の多くが腕を上げて跳ねる姿を目視確認）・左ゴール（`t=0.50s` で `netLMax=69.5, netR=0.0`・ボール `(-22.26, 0.95, -1.35)`）とも正常に動作し、終了後（4.5 秒超）は `netMax=0.0`・`_Cheer=0.00`・ボール初期位置へ完全リセット：OK。
    4. 観客の入り 95% → 60% → 30% → 0%：段階的に空席が増え、0% では観客が消えて青い座席が見えることを撮影画像で目視確認：OK。
    5. 観客の服と座席が自クラブ色（青）、左奥の角のブロックが相手色（黄、`unity_left.png`・`unity_wide.png` で目視確認）。選手 6 人すべて芝の上に接地（全 6 体 `minY=0.000`）し、浮き・埋まりなし：OK。
    6. `Main3DHook.ToggleMatchPitch()` による開け閉めを 5 回くり返してエラー 0 件、`RenderSettings`（`ambientMode`・`ambientLight`）および `QualitySettings`（`shadowDistance`・`shadowCascades`）が完全復元されることを確認。今の試合画面（`MatchScreenView`）・メイン画面 3D・劇のコードは未変更：OK。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Match3D]` エラーも 0 件）
- CHANGES_NEXT.md：`- デバッグメニューに、試合の3D化に使うピッチと観客席の確認画面を追加`
- コミット：`7c735ed`（`T-049 試合の3D化の第1段：3Dのピッチと観客席を入れ、デバッグメニューで見た目と重さを確かめられるようにする`）
- 気になったこと：
  - `match_pitch.fbx`・`match_stand.fbx` の子ノードが Unity インポート時に Y=180° 回転して入るため（Blender の FBX エクスポート座標軸由来）、今回は `MatchPitchStage.Place()` で `localRotation = Quaternion.Euler(0f, 180f, 0f)` を掛けて吸収しています。今後 FBX を書き出し直して Y=0° に揃えた場合は、その 1 行を外してください。

---

## 2026-12-24 T-048 3Dの劇：顔と服の表示の乱れを直し、ベンチを小さくする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvFace.shader`、`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvBrow.shader`、`Assets/SoccerLife/Resources/Adv/adv_w08.fbx`、`Assets/SoccerLife/Resources/Adv/Face/mark_coldsweat.png`、`Assets/SoccerLife/Resources/Adv/Face/mark_rage.png`、`Assets/SoccerLife/Resources/Adv/adv_body.png.meta`、`Assets/SoccerLife/Resources/Adv/adv_hair_*.png.meta`（5 件）、`Assets/SoccerLife/Resources/Adv/Face/*.png.meta`（43 件）、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/SoccerLife/Resources/Theater/TheaterSets.csv`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-048/unity_face_m03.png`・`unity_coldsweat_m05.png`・`unity_face_w08.png`・`unity_bench.png`
- したこと：
  - **手順 1（パッチ適用）**：`ai/assets/T-048/T-048.patch` をクリーンに適用（`SoccerLifeAdvFace.shader`・`SoccerLifeAdvBrow.shader` を `Blend One OneMinusSrcAlpha` に変更、`AdvCharacter.cs` の顔/眉描画を更新、`TheaterSet.cs` を `1920x1080 AA=4` および `scale_y`・`scale_z` 対応に更新、`TheaterSets.csv` に 10/11 列を追加しベンチを `scale=(0.88, 0.58, 0.78)` に変更）。5 ファイルとも BOM なし維持。
  - **手順 2（モデル・画像差し替え）**：`adv_w08.fbx`・`Face/mark_coldsweat.png`・`Face/mark_rage.png` を同じ名前で置き換え（既存 `.meta` の GUID を維持、`adv_w08.fbx` の `isReadable = true` も維持）。
  - **手順 3（Android ASTC 4x4 設定）**：`Resources/Adv/` の `adv_body.png`（1 枚）・`adv_hair_*.png`（5 枚）・`Resources/Adv/Face/*.png`（43 枚）の全 49 枚について、Android プラットフォームのみ Override を有効にし形式を `ASTC_4x4`（`textureFormat: 48`）へ設定して再インポート（`maxTextureSize` や他の設定に変更がないことを `.meta` 差分で確認）。
  - **手順 4（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 2 行を追記。
  - **完了条件 ①〜⑦ の確認状況（Unity 6000.3.26f1・明るい黄色のクラブ `emblem=10`〔ハシビロコウ・レアル、`RGB=(255,208,20)`〕・`TheaterSet` RT `1920x1080 AA=4` で検証）**：
    - ①5 種の髪型とも、おでこに灰色の帯と黒い点が出ない（正面・左右 32° 斜め）：OK（`m03`・`m05`・`w01`・`w08`・`w05` を正面・左・右で撮影・目視確認。`unity_face_m03.png`・`unity_face_w08.png` ともにおでこの灰色の帯や黒い点なし）。
    - ②「冷や汗」と「激怒」で影の上の端がなめらかに消える（`m05`）：OK（`unity_coldsweat_m05.png` および `rage` の撮影画像を目視確認し、おでこ上端に向かってなめらかにフェードアウトすることを確認）。
    - ③黄色など明るい色のクラブで、服に点が出ない（Android の設定）：OK（全 49 枚の Android Override `ASTC_4x4` を `.meta` で確認、明るい黄色ユニフォームで撮影画像を目視確認し点やにじみなし・輪郭も滑らか）。
    - ④13 の表情とまばたき・口パク、首元の見え方が今までどおり：OK（全 13 表情 `normal`〜`rage` とまばたき・口パクを実行確認、`[Adv]` 警告 0 件・エラー 0 件、首元の崩れなし）。
    - ⑤ベンチに座ったとき、お尻が座面に付いて浮き・埋まりがない：OK（`unity_bench.png` で 2 人とも座面に自然に接地しており浮き・埋まりなし。`TheaterSets.csv` の `seat` の `y=0.183` は調整不要）。
    - ⑥ベンチを使う台本全 10 本を再生して顔かぶり警告 0（指示役の注意に従い 2〜3 本ずつの 4 バッチに分け、1 本ごとに `Dispose`・破棄・`Resources.UnloadUnusedAssets()` を実施）：OK（`relation_friend_01`〔15/15・`minHeadDx=581px`、step 8 も目視確認〕、`daily_talk_02`〔13/13・`828px`〕、`daily_talk_03`〔17/17・`326px`〕、`daily_assist_01`〔12/12・`828px`〕、`daily_assist_02`〔13/13・`848px`〕、`daily_rating_01`〔12/12・`828px`〕、`daily_loss_01`〔16/16・`326px`〕、`season_christmas_01`〔17/17・`326px`〕、`season_christmas_03`〔20/20・`326px`〕、`season_christmas_04`〔20/20・`326px`〕の計 10 本すべて最後まで再生完了、顔かぶり警告 0 件・`[Theater]` 警告 0 件・エラー 0 件）。
    - ⑦お花見・食堂・バーベキューの物の大きさが変わらない：OK（お花見 `Prop_桜の木=(1.70,1.70,1.70)`・`Prop_ちょうちん=(0.80,0.80,0.80)`・`Prop_シート=(1.50,1.50,1.50)`・`Prop_お弁当=(0.62,0.62,0.62)`、食堂 `Prop_机=(1.20,1.20,1.20)`、バーベキュー `Prop_グリル=(1.15,1.15,1.15)`・`Prop_机=(1.00,1.00,1.00)` で変更なし）。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Adv]`・`[Theater]` 警告も 0 件）
- CHANGES_NEXT.md：
  - `- 3Dの劇のキャラの、おでこの灰色の帯・黒い点・服の細かい点・輪郭のギザギザを修正`
  - `- 3Dの劇のベンチの大きさを、キャラに合わせて小さく調整`
- コミット：`8032f47`（`T-048 3Dの劇：顔と服の表示の乱れを直し、ベンチを小さくする`）
- 気になったこと：なし

---

## 2026-12-24 T-047 3Dの劇：クリスマスの台本5本を足して計19本にし、クリスマスの劇は夜で始める（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-047/unity_christmas_01.png`・`unity_christmas_05.png`
- したこと：
  - **仕様 1（台本 5 本追加）**：`ai/assets/T-047/TheaterScripts.csv`（既存 14 本＋クリスマス台本 5 本＝計 19 本）で `Assets/SoccerLife/Resources/Theater/TheaterScripts.csv` を置き換え（BOM なし維持。T-046 後に Assets 側台本の独自修正なし）。
  - **仕様 2（クリスマスの劇を夜で開始）**：`TheaterTestController.StartScript` で `!keepCastAndTime` 時の初期 `_timeOfDay` を `script != null && script.Trigger == "クリスマスイブ" ? TheaterTimeOfDay.Night : TheaterTimeOfDay.Day` に変更。「最初から」（`keepCastAndTime: true`）と時間帯ボタンの挙動は変更なし（BOM なし維持）。
  - **変更履歴**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を記載。
  - **完了条件 ①〜④ の確認状況（指示役の注意に従い 2〜3 本ずつの 2 バッチに分け、1 本ごとに `Dispose`・掃除して Unity 6000.3.26f1 で実機検証）**：
    - ①クリスマスの 5 本すべて最後まで再生完了：`season_christmas_01`（ベンチ・17/17）・`season_christmas_02`（食堂・20/20）・`season_christmas_03`（ベンチ・20/20）・`season_christmas_04`（ベンチ・20/20）・`season_christmas_05`（食堂・20/20）の 5 本すべて `finished=True`、Console エラー 0 件・`[Theater]` 警告 0 件。
    - ②5 本とも夜で始まり、ほかの 14 本は昼で始まる：全 19 本の `Trigger` を集計し、`クリスマスイブ` 5 本が `Night`、その他 14 本が `Day` となることをコードと実行で確認（`unity_christmas_01.png`・`unity_christmas_05.png` で夜の見た目も確認）。
    - ③話している人の顔がもう 1 人や机・ベンチで隠れない：5 本すべての全セリフステップで顔かぶり警告 0 件。さらに全 5 本のスクリーンショットを目視確認し、ベンチ・食堂とも 2 人の顔がはっきり見えていることを確認。
    - ④会話ウィンドウからセリフがはみ出さない：クリスマス 5 本の最長セリフは `season_christmas_01` step 4 の 21 文字（`あれ、ミオ。こんな時間にベンチで何してるの`）で、会話ウィンドウ内に余裕をもって収まることを確認。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Theater]` 警告も 0 件）
- CHANGES_NEXT.md：`- 3Dの劇にクリスマスの劇を5本追加`
- コミット：`252e53a`（`T-047 3Dの劇：クリスマスの台本5本を足して計19本にし、クリスマスの劇は夜で始める`）
- 気になったこと：なし

---

## 2026-12-24 T-046 3Dの劇：日常の台本10本を足し、計14本にする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-046/unity_talk_03.png`・`unity_loss_01.png`・`unity_rating_02.png`
- したこと：
  - `ai/assets/T-046/TheaterScripts.csv`（既存 4 本＋新規日常台本 10 本＝計 14 本、`daily_cheer_01` の A/B 入替・文言修正反映済み）で `Assets/SoccerLife/Resources/Theater/TheaterScripts.csv` を置き換え（BOM なし維持。T-043 後に Assets 側台本への独自修正は無かったためそのまま置き換え）。コードは一切変更なし。
  - `CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜④ の確認状況（Unity 6000.3.26f1 で全 14 本通し再生＋撮影検証）**：
    - Console のエラー 0 件・`[Theater]` の警告 0 件（`TheaterWarnings=0 Errors=0`）。
    - ①14 本とも最後まで再生できる：OK（`season_hanami_01`〔17/17〕・`daily_cheer_01`〔13/13〕・`season_bbq_01`〔12/12〕・`relation_friend_01`〔15/15〕・`daily_talk_01`〔13/13〕・`daily_talk_02`〔13/13〕・`daily_talk_03`〔17/17〕・`daily_talk_04`〔12/12〕・`daily_assist_01`〔12/12〕・`daily_assist_02`〔13/13〕・`daily_rating_01`〔12/12〕・`daily_rating_02`〔13/13〕・`daily_loss_01`〔16/16〕・`daily_loss_02`〔14/14〕の計 14 本すべて `finished=True`）。
    - ②話している人の顔がもう 1 人や机・ベンチで隠れない：OK（全 14 本の全セリフステップで顔かぶり警告 0 件、`unity_talk_03.png`・`unity_loss_01.png`・`unity_rating_02.png` および追加撮影分でも顔がはっきり見えることを目視確認）。
    - ③会話ウィンドウからセリフがはみ出さない：OK（全 14 本の最長セリフは `daily_cheer_01` step 4 の 24 文字で、会話ウィンドウ内に余裕をもって収まることを確認）。
    - ④`daily_talk_02` で B が右へ退場したあと結果が出る：OK（step 12 退場後に B が非表示〔残存キャラ 1 体〕となってから `Mode=Result` へ進み、`ハルトは休み方を少し見直した。` が出ることを実測確認）。
- Unity Console のエラー：0 件（`[Theater]` 警告も 0 件）
- CHANGES_NEXT.md：`- 3Dの劇に日常の劇を10本追加`
- コミット：`9d779a4`（`T-046 3Dの劇：日常の台本10本を足し、計14本にする`）
- 気になったこと：なし

---

## 2026-12-24 T-045 3Dの劇：デバッグの台本の一覧を、種類で絞れてスクロールできる形にし、役者の2人を選べるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-045/unity_list.png`
- したこと：
  - **仕様 1（種類で絞り込み）**：一覧の上部に「すべて／日常／季節／関係」（CSV の `kind`：`""`／`daily`／`season`／`relation`）と件数を並べ、選択中のボタン色を変更（`TabSelectedColor`）。切替時にスクロール位置を先頭へリセット。
  - **仕様 2（スクロール＆ドラッグ誤爆防止）**：`DebugMenuView`（T-024）と同じ方式で、マウスホイール＋指の上下ドラッグで一覧をスクロールし、右端にスクロールバーを表示。ドラッグ移動量が `DragThreshold`（16px）を超えた場合はタップ扱いせず、スクロールしただけで台本が始まらないようにした。
  - **仕様 3・4（役者 A・B の選択・保持・不在時リセット）**：一覧の下に「役者A」「役者B」の左右切替（`◀` / `▶`）と「2人ともランダムに戻す」ボタンを追加。初期値は両方ランダム、選択中は名前・性別（男/女）・ポジションを表示。A と B に同じ選手は選べないよう相手枠の選手 ID を自動スキップ。選んだ選手 ID は `TheaterTestController` のメモリ上にのみ保持（セーブに書かず、劇から一覧へ戻っても維持）、自クラブの `Squad` からいなくなっていたら自動でランダムへ戻す。開発ビルド限定。
  - **変更履歴**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記（`TheaterTestController.cs` は BOM なし維持）。
  - **完了条件 ①〜④ の確認状況（Unity 6000.3.26f1 実機検証＋撮影確認）**：
    - ①種類で絞れる：OK（「すべて (12)」→「日常 (5)」の切替で選択色変更と日常 5 本のみの表示を確認）。
    - ②仮 12 本へ増やして最後までスクロール表示：OK（仮 8 本を一時追加し計 12 本で最下端 `temp_test_08` までスクロール表示、80px ドラッグしても台本が開始しないことを確認。確認後に仮台本を削除し実 4 本へ復元済み）。
    - ③選んだ 2 人が名前の札と髪型に出る：OK（A=`ニコ（男・GK）`・B=`こじか（女・GK）` を選択して `unity_list.png` で表示確認。A と B の重複自動スキップ、劇から戻ったあとの選択保持、選手不在時の自動ランダム戻しも確認）。
    - ④ランダムに戻せる：OK（「2人ともランダムに戻す」クリックで両方ランダムへ戻ることを確認）。
- Unity Console のエラー：0 件
- CHANGES_NEXT.md：`- デバッグメニューの劇の一覧を種類で絞り、役者を選べるように変更`
- コミット：`f195609`（`T-045 3Dの劇：デバッグの台本の一覧を、種類で絞れてスクロールできる形にし、役者の2人を選べるようにする`）
- 気になったこと：なし

---

## 2026-12-24 T-044 3Dの劇：役者の髪型を4種足し（男性2・女性2）、選手の性別と名前で髪型が決まるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/`（`adv_m03`・`adv_m05`・`adv_w01`・`adv_w08` の FBX/PNG と各 `.meta`）、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-044/unity_hair_front.png`・`unity_hair_side.png`・`unity_hair_back.png`
- したこと：
  - **手順 1（素材導入とインポート設定）**：
    - `ai/assets/T-044/` から FBX 4 種・PNG 4 種を `Assets/SoccerLife/Resources/Adv/` へ配置（`fit.py`・`preview_hair.jpg`・`T-044.patch` は Assets に入れない）。
    - FBX 4 種は `adv_w05.fbx` と同設定（`materialImportMode = None`・**`isReadable = true`**・`importAnimation = false`・`importCameras = false`・`importLights = false`・`animationType = Generic`）、PNG 4 種は `adv_hair_w05.png` と同設定（`enableMipMap = 1`・`wrapMode = Clamp`・`maxTextureSize = 2048`・`alphaIsTransparency = false`）に統一し `.meta` を確認。
  - **手順 2（パッチ適用）**：`git apply ai/assets/T-044/T-044.patch` をクリーンに適用（`AdvCharacter` に `hairStyle` 引数・`FemaleHairStyles`・`MaleHairStyles` 追加、`TheaterActorInfo` に `HairStyle` 追加、`TheaterDirector.PickHairStyle` で性別と名前の FNV-1a ハッシュから決定＋相手役との被り回避、`TheaterTestController.PickDebugActors` で男女の区別なく選択）。3 ファイルとも BOM なし維持。
  - **手順 3（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜⑤ の確認状況（Unity 6000.3.26f1 実機検証＋3方向撮影）**：
    - ①5 種とも髪が頭に乗り頭の肌が髪から出ない（正面・斜め・後ろ）：OK（`unity_hair_front.png`・`unity_hair_side.png`・`unity_hair_back.png` に左から `m03`・`m05`・`w01`・`w08`・`w05` を並べて目視確認）。
    - ②前髪の輪郭線がちぎれない：OK（全 4 新 FBX で `isReadable = true` を確認、実行ログ `[Adv]` 警告 0 件、3 方向画像で滑らかな輪郭線を目視確認）。
    - ③うなずく・歩く・座るで髪が頭と一緒に動く：OK（5 種すべてで `PlayGesture("うなずく")`・`PostureMode.Walk`・`PostureMode.Sit` 実行時に `adv_hair` メッシュが頭ボーンに完全追従することを実測確認：`nodMove = 0.065〜0.109m`・`walkMove = 0.016〜0.029m`・座り頭差 0.000m）。
    - ④同じ選手はいつも同じ髪型＆被り回避：OK（`佐藤タロウ(男)`・`鈴木ハナコ(女)` を 2 回生成して `[adv_m05, adv_w08]` 完全一致、同名 2 人で `[adv_m05, adv_m03]` へ自動回避を確認）。
    - ⑤「劇のキャラを表示」（`AdvTestController`）互換：OK（引数 2 個の `new AdvCharacter(layer, parent)` でデフォルト `HairStyle = w05` がエラーなく生成・動作することを確認）。
- Unity Console のエラー：0 件（`AdvWarnings = 0`, `Errors = 0`）
- CHANGES_NEXT.md：`- 3Dの劇のキャラに髪型を4種（男性2・女性2）追加`
- コミット：`d12eb45`（`T-044 3Dの劇：役者の髪型を4種足し（男性2・女性2）、選手の性別と名前で髪型が決まるようにする`）
- 気になったこと：なし

---

## 2026-12-24 T-043 3Dの劇：舞台を3つ足し（ベンチ・食堂・バーベキュー）、台本3本を再生できるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/`（`prop_bench`・`prop_table`・`prop_grill`・`prop_ballbox` の FBX/PNG、`bg_bench_*`・`bg_cafeteria_*`・`bg_bbq_*` の計 9 枚、`floor_grass.jpg`・`floor_cafeteria.jpg` とそれぞれの `.meta`、`TheaterSets.csv`・`TheaterScripts.csv`）、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`ai/theater-commands.md`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-043/unity_bench.png`・`unity_cafeteria.png`・`unity_bbq.png`・`unity_cafeteria_night.png`
- したこと：
  - **手順 1（素材導入とインポート設定）**：
    - `ai/assets/T-043/` から FBX 4 種・PNG 4 種・背景 JPG 9 枚・地面 JPG 2 枚・CSV 2 種を `Assets/SoccerLife/Resources/Theater/` へ配置（`make_props.py`・`preview_sets.jpg`・`T-043.patch` は Assets に入れない）。
    - `TheaterSets.csv` のお花見の行（先頭 22 行）は既存 Assets の内容と完全一致を確認。CSV 2 種とも BOM なし維持。
    - インポート設定を Unity で一括設定し `.meta` を確認：
      - FBX 4 種（`prop_sheet.fbx` と一致）：`materialImportMode = None`、`importAnimation = false`、`importCameras = false`、`importLights = false`、`animationType = None`、`isReadable = false`
      - PNG 4 種（`prop_sheet.png` と一致）：`enableMipMap = 1`、`wrapU/V = Repeat (0)`、`alphaIsTransparency = 0`、`DefaultTexturePlatform maxTextureSize = 1024`
      - 背景 JPG 9 枚（`bg_hanami_day.jpg` と一致）：`enableMipMap = 0`、`wrapU/V = Clamp (1)`、`maxTextureSize = 2048`
      - 地面 JPG 2 枚（`floor_grass.jpg`・`floor_cafeteria.jpg`）：**`wrapU/V = Repeat (0)`・`enableMipMap = 1`**、`maxTextureSize = 2048`
  - **手順 2（パッチ適用）**：`git apply ai/assets/T-043/T-043.patch` をクリーンに適用（`TheaterSet.cs`：`ground`・`seat_front`・`indoor` 対応、自動サイズの丸影、屋内夜の照明色／`TheaterDirector.cs`：手前の立ち位置と 0.35 秒ホップ座り・立ち、座ったまま移動・退場時の手前戻し、登場側の席優先選択）。BOM なし維持。
  - **手順 3（`ai/theater-commands.md`）**：「命令の一覧」の下に「舞台ごとの立ち位置」（共通 5 か所＋ベンチ・食堂・バーベキュー・お花見の物・席）を追記。
  - **手順 4（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜⑥ の確認状況（Unity 6000.3.26f1 で全 4 台本を通し再生＋IMGUI 込み撮影で検証）**：
    - ①4 本とも最後まで再生完了：`season_hanami_01`（17/17）・`daily_cheer_01`（13/13）・`season_bbq_01`（12/12）・`relation_friend_01`（15/15）すべて `finished=True`、`[Theater]` 警告 0 件・エラー 0 件。
    - ②座ったときお尻が座面に付き浮き・埋まりなし：`unity_bench.png`（ベンチ）・`unity_cafeteria.png`（食堂のイス）ともに座面へ自然に接地しているため、`TheaterSets.csv` の seat y 修正は不要。
    - ③2 人と物が重なって顔が隠れない：全 3 新舞台＋お花見で確認 OK。
    - ④昼・夕方・夜が切り替わり、食堂の夜は部屋が明るい：`unity_cafeteria_night.png`（窓の外は夜・室内は暖色で明るい）および夕方（ベンチ・バーベキュー）を確認 OK。
    - ⑤会話ウィンドウが顔にかからない：`unity_bench.png`・`unity_cafeteria.png`・`unity_bbq.png`・`unity_cafeteria_night.png` すべて会話ウィンドウは足元側に収まり顔に干渉なし。
    - ⑥お花見の見た目が変わらない：`season_hanami_01` を再生・撮影し、従来どおりの配置・見た目であることを確認 OK。
- Unity Console のエラー：0 件（`[Theater]` の警告も 0 件。全 4 台本通し再生のログで `TheaterWarnings=0 Errors=0` を確認）
- CHANGES_NEXT.md：`- 3Dの劇に舞台3つ（ベンチ・食堂・バーベキュー）と劇3本を追加`
- コミット：`dc7d4ec`（`T-043 3Dの劇：舞台を3つ足し（ベンチ・食堂・バーベキュー）、台本3本を再生できるようにする`）
- 気になったこと：なし

---

## 2026-12-24 T-042 試合の日もメイン画面に選手を出し、時間ゲージの終わりごろにスタジアムへ歩いて向かわせる（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameSession.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/UI/MiniEventDirector.cs`、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-042/unity_walk_home.png`、`ai/assets/T-042/unity_walk_away.png`
- したこと：
  - **手順 1（`GameSession.CopyGroundAbsentees`）**：`bool showMatchDaySquad = false` 引数を追加し、`true` のときは練習しない日でも `player.Condition <= Player.ForcedRestCondition`（19 以下）の選手のみを不在集合へ入れるようにした。`ClubTrainsToday`・`IsPracticeDay`・成長／回復計算は変更なし（元 BOM あり維持）。
  - **手順 2・3（`GameRunner`・`Main3DHook`）**：
    - `Main3DHook.cs` に `public static bool SquadExitToStadium;` を追加。
    - `GameRunner.TickCrowd` で当日の自クラブ試合（`PlayerFixtureToday()`）が未消化（`Result == null`）かつゲージ半分未満（`_matchDayWait < PaceSeconds() * 0.5f`）の間は `showMatchDaySquad = true` とし、ゲージ半分以上（`_matchDayWait >= PaceSeconds() * 0.5f`）で `false` にして選手を一斉退場させる。ホーム（`todayFixture.Home == Session.PlayerClub`）で歩き出すときだけ `Main3DHook.SquadExitToStadium = true`。日付変更（`AdvanceOneDay`）・`AttachSession`・`ResetRunState`・2D 切替時に `false` へ戻す。手動で「試合開始」を押したときは待たずに即試合へ進み、試合消化後は `Result != null` のため従来どおり選手は出ない。
  - **手順 4・5（3D 側スタジアム入口への退場）**：
    - `Main3DLoadTest.cs` の `MainActor` に `ExitToStadium`・`ExitReachedEdge`・`ExitSpreadX` を追加し、`BeginMainActorExit` で帰り始めの瞬間にホーム試合前の行き先（スタジアムか左の橋）と `x = 47〜53` の分散位置（`StableHash(actor.Id)`）を確定して途中で変えないようにした。
    - `NextExitWaypoint` でスタジアム行き選手はまず歩ける所の奥のふち（`WalkTop`、島座標 `x = 47〜53`）へ歩ける範囲内を通って到達してから（`ExitReachedEdge` で反転ループを防止）、スタジアム正面入口（`WalkX(50), WalkY(24)`）へ入り、`BeginMainActorExitDoor`／`ExitingDoor` で奥向き（`_back.normalized`）に縮んで消える。`ExitPathDistance` も確定済み行き先で算出。朝に来るときとふだんの日・アウェーの日に帰るときは従来どおり左の橋を使用。
  - **手順 6（試合の日のイベント・選手ピックアップ抑止）**：
    - `MiniEventDirector.cs` に `public bool SuppressNewEvents { get; set; }` を追加し、試合の日（`PlayerFixtureToday() != null`）は `GameRunner.UpdateViewCamera` から `true` を渡して、関係イベント・居残り練習・日常の会話の新規開始・吹き出し抽選・フルオート自動再生を抑止。
    - `GameRunner.DrawSupportCallout` でも `!isMatchDay` で関係イベント／居残り練習／日常会話アイコンを非表示に。
    - `GameRunner.TickPickups` では試合の日に `_pickupReserved`（`_bubbleHolders` ＋全選手 ID）を `reserved` として渡すことで、選手への新規拾えるアイコンを抑止しつつスタッフ・フロント分は従来どおり維持。
  - **手順 7・8（2D・変更履歴）**：2D（`GroundCrowd`）は `CopyGroundAbsentees` の変更だけで「選手が出る／半分で帰り始める」に対応（帰る場所は既存 2D のまま）。`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜⑦ の確認状況（Unity 6000.3.26f1 実機検証スクリプト＋撮影確認）**：
    - ①ホームの試合の日に選手がゲージ半分からスタジアム正面へ歩いて縮んで消える：OK（`ai/assets/T-042/unity_walk_home.png` 目視確認。Lv1 で 24 人全員が 6.9 秒以内にスタジアム入口へ退場完了）。
    - ②アウェーの日は左の橋へ向かう：OK（`ai/assets/T-042/unity_walk_away.png` 目視確認。Lv1 で 24 人全員が 6.2 秒以内に左の橋へ退場完了、`exitBridge=24 / exitStadium=0`）。
    - ③建物・花壇・街灯を突き抜けず入口前で固まらない：OK（画像で花壇 2 と花壇 3 の間の入口へ入って消える様子を目視確認）。出入りの記録（`[Crowd3D]` ログ）：
      - ホーム Lv1：選手 `stuck = 0`・`時間切れ = 0`（通常散歩中スタッフの既存 `stuck = 6`）
      - ホーム Lv2：選手 `stuck = 0`・`時間切れ = 0`（スタッフ `stuck = 7`）
      - ホーム Lv3：選手 `stuck = 0`・`時間切れ = 0`（スタッフ `stuck = 3`）
      - アウェー Lv1：選手 `stuck = 0`・`時間切れ = 0`（スタッフ `stuck = 7`）
    - ④翌日に選手が左の橋から戻ってくる：OK（24 人全員復帰を確認）。
    - ⑤試合の日に関係イベント・居残り練習・日常会話・選手ピックアップが新しく始まらない：OK（`SuppressNewEvents=true` で `PlayPendingRelation=False`・`Active=False`・`ExtraOffered=False`・`DailyOffered=False` を実測確認、ピックアップ・サポート吹き出しもコード確認）。
    - ⑥能力の伸び・コンディション回復が前と同じ：OK（`GameSession.cs` は `CopyGroundAbsentees` のみ変更、`ClubTrainsToday`=`False`・`IsPracticeDay`・成長／回復ロジック無変更をコード・実行で確認）。
    - ⑦施設段階 1・2・3 すべてで①が同じ：OK（Lv1＝6.9 秒・Lv2＝6.5 秒・Lv3＝6.6 秒で 24 人全員スタジアム入口へ退場完了、残り 0・時間切れ 0）。
- Unity Console のエラー：0 件（再コンパイル後のコンパイルエラー 0 件を確認。※Edit モード検証実行時は既存 `Main3DLoadTest` 内の `Destroy` 呼び出しによるエディタ専用ログのみ発生）
- CHANGES_NEXT.md：`- 試合の日のメイン画面に選手が出て、試合前にスタジアムへ向かう演出を追加`
- コミット：`d3b2e2c`（`T-042 試合の日もメイン画面に選手を出し、時間ゲージの終わりごろにスタジアムへ歩いて向かわせる`）
- 気になったこと：なし

---

## 2026-12-24 T-041 AUTO のとき、試合の日はメイン画面の時間ゲージが終わってから試合へ進むようにする（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-041/unity_matchday_gauge.png`
- したこと：
  - **手順 1（`_matchDayWait` 導入）**：`GameRunner.cs` に `float _matchDayWait = -1f;` を追加。待機中も `_phase == DayPhase.Idle`・`_dayElapsed < 0f` のまま日が始まっていない扱いを維持（BOM なし維持）。
  - **手順 2（`BeginDayAdvance`）**：朝のイベント（`TryOpenMorningEvent`）判定のあと、未消化の自クラブ試合日（`today != null && today.Result == null`）で `_autoPlay && !_fullAuto` のとき、`OpenLockerRoom()` をすぐ呼ばず `_matchDayWait = 0f` にして戻る。手動（`!_autoPlay`）およびフルオート（`_fullAuto`）は従来どおり即 `OpenLockerRoom()`。
  - **手順 3（`Update` の AUTO 分岐）**：`_matchDayWait >= 0f` の間は `BeginDayAdvance()` を再呼び出しせず（朝のイベントの重複チェック防止）、`!DayGaugePaused` の間だけ `Time.deltaTime` を加算。`PaceSeconds()` に到達したら `_matchDayWait = -1f` にして `OpenLockerRoom()` を呼ぶ。
  - **手順 4（リセット経路）**：AUTO オフ時・フルオートオン時・`ResetRunState()`・`AttachSession()`（ロード時）・`OpenLockerRoom()`・`StartDayAdvance()`・`AdvanceOneDay()` の全経路で `_matchDayWait = -1f` へリセット。AUTO を切れば「試合開始」ですぐ開始でき、再度 AUTO にすると 0 から待ち直す。
  - **手順 5（`DrawDayControl`）**：`_dayElapsed < 0f` でも `_matchDayWait >= 0f` なら `MainGaugeRect` に `Mathf.Clamp01(_matchDayWait / PaceSeconds())` を描画。ボタンは従来の「試合開始 / GAME DAY」のまま。
  - **手順 6（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜⑥ の確認状況**：
    - ①AUTO 試合日にゲージが 0〜`PaceSeconds()` まで進んでから `OpenLockerRoom()` を開く：OK（コード経路確認＋`unity_matchday_gauge.png` で試合日メイン画面上のゲージ表示を確認）。
    - ②メニュー・施設ダイアログ・キャラ詳細等を開くと `DayGaugePaused` により停止し、閉じると続きから再開：OK（コード確認）。
    - ③途中で AUTO を切ると `_matchDayWait = -1f` で停止し、「試合開始」で即開始：OK（コード確認）。
    - ④能力の伸び・試合計算・給料の二重実行なし：OK（`StartDayAdvance()` は `ConfirmLineup()` 経由で 1 日に 1 回のみ呼ばれ、`_matchDayWait` 完了時は `OpenLockerRoom()` のみ呼ぶことをコードで確認）。
    - ⑤水曜・土曜・カップ戦すべて同じ判定（`PlayerFixtureToday()` はリーグ・カップ共通の当日自クラブカード）：OK。
    - ⑥フルオートと手動は従来どおり（`!_autoPlay`・`_fullAuto` は `_matchDayWait` に入らず即 `OpenLockerRoom()`）：OK。
- Unity Console のエラー：0 件（再コンパイル後、エラー 0 件を確認）
- CHANGES_NEXT.md：`- オートのとき、試合の日も時間ゲージが終わってから試合へ進むように変更`
- コミット：`281a4c1`（`T-041 AUTO のとき、試合の日はメイン画面の時間ゲージが終わってから試合へ進むようにする`）
- 気になったこと：なし

---

## 2026-12-24 T-040 3Dのメイン画面：試合の日だけ夕方の光にする（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-040/`（`preview_evening.jpg`・確認用画像 `unity_evening.png`・`unity_evening_wide.png`・`unity_day.png`）
- したこと：
  - **手順 1・2（昼／夕方の定義と街灯点灯）**：
    - `Main3DLoadTest.cs` の 1 か所（`Sea` の直後）に昼（従来値のまま）と夕方の定数を集約。夕方は仕様目安値をそのまま使用（太陽色 `(1.00, 0.78, 0.58)`・強さ `1.05`・太陽高さ `1.4 * 0.6 = 0.84`〔左右向き `35°` 不変〕・環境光 `(0.52, 0.46, 0.60)`・`_ShadeColor (0.66, 0.56, 0.78)`・海 `(0.35, 0.45, 0.60)`）。
    - 街灯 `isl_lamp` のみ夕方で `_Color`・`_ShadeColor` を `(1.00, 0.95, 0.70)` へ補間し、リアルタイムライト無しで明るく点灯して見えるようにした。
  - **手順 3（0.5 秒のなめらか遷移＆停止後更新なし）**：`SyncTimeOfDay(bool instant)`・`UpdateTimeOfDayTransition()` を実装し、日付変化時の昼⇔夕方を `EveningBlendDuration = 0.5f`（`unscaledDeltaTime`）で補間。到達後は `_eveningBlend == _eveningTarget` で即 return し毎フレーム更新しない。初期ロードおよび別画面からの復帰（`ResumeMain3DRender`）時は `SyncTimeOfDay(true)` で即同期。
  - **手順 4（季節との両立・トゥーン対応）**：季節（T-035）の 6 材質と競合せず両立。トゥーン表示時は仕様どおり太陽色（`_light.color`）と海の色（`_cam.backgroundColor`）のみ夕方へ変化。
  - **手順 5（デバッグメニュー）**：`Main3DHook.CycleTimeOfDay` と `GameRunner.cs` の「3Dメイン画面」見出しに「昼／夕方を切替（日付→昼→夕方）」を追加（開発ビルド限定）。
  - **手順 6（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記（C# 3 ファイルは BOM なし維持）。
  - **完了条件 ①〜⑥ の確認状況と撮影方法**：
    - **撮影方法**：Unity 6000.3.26f1 上でインメモリ `GameSession` を試合日（`2026-08-08`、`PlayerFixtureOnCurrentDate() != null`）に進めて `GameRunner` へ接続し、`Load3D_RT` を保存（`unity_evening.png`：距離 70・角度 25、`unity_evening_wide.png`：距離 170・角度 35、`unity_day.png`：`CycleTimeOfDay()` 昼・距離 70・角度 25。あわせて距離 100×25・140×25・冬×夕方・トゥーン×夕方を一時撮影して目視確認）。
    - ①試合の日だけ夕方になり翌日昼へ戻る（試合後も同日の間は `PlayerFixtureOnCurrentDate()` が non-null のため夕方）：OK。
    - ②キャラの顔が暗すぎない・赤すぎない：OK（`unity_evening.png` で自然な明るさ・色味を確認）。
    - ③距離 70・100・140 × 角度 25 で影の縞・まだら無し：OK（全 3 距離でシャドウアクネなしを目視確認）。
    - ④四季との両立（冬×夕方を撮影確認）：OK（雪の白さと夕焼け・紫影が自然に両立）。
    - ⑤早送り・オートでの日送り時のちらつき防止：OK（0.5 秒の `MoveTowards` 補間＋到達後停止）。
    - ⑥他画面開閉後の光残りなし：OK（`SuspendMain3DRender` で `RestoreOriginalRenderSettings()`＋ライト無効化、`ResumeMain3DRender` で `SyncTimeOfDay(true)` を実行）。
- Unity Console のエラー：0 件（再コンパイル後、エラー 0 件を確認。Edit モード検証スクリプト起因の既存 `Destroy` 通知のみ）
- CHANGES_NEXT.md：`- 3Dのメイン画面で、試合の日の景色を夕方にする見た目を追加`
- コミット：`b79b713`（`T-040 3Dのメイン画面：試合の日だけ夕方の光にする`）
- 気になったこと：なし

---

## 2026-12-24 T-039 メイン画面の休日の大きな札をやめ、日付のカードの下に小さな「休日」の印を出す（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/Core/GameRunner.MainChrome.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-039/`（`preview_holiday_tag.jpg`・確認用画像 `unity_holiday.png`）
- したこと：
  - **手順 1（大きな札の削除）**：`GameRunner.cs` から `DrawDayOff()`・`UpdateDayOff()`・呼び出し 2 箇所・`_dayOff`・`_dayOffShown`・`_dayOffTitleStyle`・`_dayOffSubtitleStyle`・`DayOffX`〜`DayOffSubtitleRect` 定数・`MainScreen/day_off` の読み込み・他で未参照だった `MoveY()` を削除（未使用変数警告なし、BOM なし維持）。
  - **手順 2（休日判定・回復の維持）**：`GameSession.ShowsHolidayBoard`・`IsPracticeDay`・`DayOffConditionRecovery`・`PaceSeconds` は一切未変更であることをコードで確認。
  - **手順 3・4（小さな「休日」の印と重なり回避）**：
    - `GameRunner.MainChrome.cs` に `HolidayTagRect(Rect dateRect)`（`104×34`・カード下端から `+8`・中央揃え。`dateRect = (249, 28, 240, 104)` のとき `x=317, y=140`）と `DrawHolidayTag(Rect)`（地 `(0.88, 0.36, 0.33)`・線 `ChromeDark` 太さ 3・角丸 17・文字「休日」太字 21・`ChromeLabel`・動き無し・タップ非反応）を追加。
    - `GameRunner.cs` の `DrawInfoPlates` 内で `DrawDatePlate()` の直後に `DrawHolidayTagIfNeeded()` を呼び出し、`Session.ShowsHolidayBoard(Session.Time.CurrentDate)` が true の日だけ描画。`_dialogs.IsOpen` または `_crowd.SelectedId != null`（キャラ詳細）、あるいは `SeasonNoticeRect(360, 136, 1200, 52)`・`GrowthLogOrigin` 領域と重なる間は非表示。
  - **手順 5（不要になった画像）**：`Assets/Resources/MainScreen/day_off.png` は消さず残置（参照 0 件になった。T-038 の一覧にも記録済み）。
  - **手順 6（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜③ の確認状況**：
    - ①日曜・閉幕期間（ウィンターブレイク／オフシーズン）で大きな札が出ず小さな印のみ出て、平日は出ない（2D・3D 共通の `DrawInfoPlates` で描画）：OK（Unity 6000.3.26f1 上で実際の `GameRunner.DrawInfoPlates` を日曜 `08/09 Sun` と平日 `08/10 Mon` で描画して目視確認、`unity_holiday.png` 保存）。
    - ②休日の秒数（`PaceSeconds`）・練習休み（`IsPracticeDay`）・コンディション回復（`DayOffConditionRecovery`）不変：OK（コード未変更を確認）。
    - ③横長画面（2400×1080）での位置：`HolidayTagRect(DatePlateRect)` が `DatePlateRect` から相対計算し同一 `GUI.matrix` 内で描画するため、1920×1080 でも 2400×1080 でも日付カードの真下中央（8px 下）に固定されることを確認。
- Unity Console のエラー：0 件（再コンパイル後、エラー 0 件・新規警告 0 件を確認）
- CHANGES_NEXT.md：`- メイン画面の休日の大きな札をやめ、日付の下の小さな印に変更`
- コミット：`99170cd`（`T-039 メイン画面の休日の大きな札をやめ、日付のカードの下に小さな「休日」の印を出す`）
- 気になったこと：なし

---

## 2026-12-24 T-038 調べるだけ：使っていない古いテスト用のファイルと、2D のメイン画面だけが使うファイルの一覧を作る（何も消さない）（作業役）
- 変えたファイル：`ai/assets/T-038/unused.md`（新規作成）、`ai/STATUS.md`、`ai/TASKS.md`（`Assets/` は一切変更なし）
- したこと：
  - 全対象について、①クラス名／シェーダー名検索（全 `.cs`）、②`Resources.Load` 文字列・動的組み立てパス検索（全 `.cs`・`.csv`）、③GUID 検索（全 `.unity`・`.prefab`・`.asset`・`.mat`・`.controller`・`ProjectSettings/*.asset`）の 3 種類を網羅実施し、`ai/assets/T-038/unused.md` に表 1（古いテスト用ファイル）・表 2（2D メイン画面専用および関連 2D 素材）・合計サイズ・消す順番の案を整理。
  - **主な発見**：
    - **今すぐそのまま消せるもの（判定＝消せる）**：**117 ファイル・52.26 MB**（うち **APK に入る元データ 16.68 MB**：`Resources/MainScreen/` の完全未使用 PNG 4 枚〔`bg_stadium.png`・`main.png`・`kanban.png`・`button_levelup.png`、計 11.17 MB〕、`Resources/Character/` 旧 2D 素材 53 ファイル〔4.76 MB〕、`Resources/Prototype/` 25 ファイル＋`PrototypeAvatar.cs`〔0.74 MB〕、および APK 外の `SoccerLife/Editor/` 9 ファイル・`Bench45` 2 ファイル・未参照 `Characters/` 18 ファイル〔35.46 MB〕・`_Recovery/` 5 シーン）。
    - **前提作業のあと消せるもの（判定＝要確認）**：**99 ファイル・55.27 MB（すべて APK に入る元データ）**。とくに **`Assets/Scenes/SampleScene.unity` に古いテスト用キャラ 3 体（`char20v6_body`・`old_char20_body_bald_3k_run`・`Meshy_AI_...Run_03`）が残存**しており、`Resources/Load3D/char3d_load.prefab`（`Main3DLoadTest.cs` の旧負荷テスト経路）とあわせて **旧 Meshy / char20 素材 43.90 MB を APK へ引き込んでいる**ことを確認。2D メイン画面廃止後の 2D 建物 9 枚（8.09 MB）・`MainScreenView.cs`・`Character3` スーツ歩行 66 ファイル（1.00 MB）、および T-039 後の `day_off.png`（2.27 MB）も整理。
    - **消せないもの（落とし穴の確認）**：`GroundCrowd.cs`（`Crowd3D` が内部使用）、`MainScreen/main_bg.png`（`SkillTrainingView.cs:398` でも使用）、`AvatarLibrary.cs` と `Character3/` 大半（試合・会議室・詳細で使用。とくに `suit_front_01_*` は `suit_stand` 代用で立ち絵に必須）。
  - 完了条件：①2 つの表と「消せる」全項目の 3 検索結果記載を確認、②`git status` で `Assets/` に変更が無いこと（作業前からの未追跡 `_Recovery/0 (4).unity` のみ）を確認。
- Unity Console のエラー：0 件（コード・アセット変更なし）
- CHANGES_NEXT.md：記載なし（調査のみでゲームは変わらないため）
- コミット：`054e1a0`（`T-038 調べるだけ：使っていない古いテスト用のファイルと、2D のメイン画面だけが使うファイルの一覧を作る`）
- 気になったこと：`Assets/Scenes/SampleScene.unity` のテスト用 3 オブジェクト撤去＋`Main3DLoadTest.cs` の旧 `char3d_load` 参照撤去を先に行うと、元データ計 43.90 MB が APK から外せるため削減効果が非常に大きい。

---

## 2026-12-24 T-037 3Dのメイン画面のキャラの髪の絵を軽くし、メモリと APK の大きさを減らす（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Load3D/char2_hair_*.png.meta`（全 22 件）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-037/before.png`・`after.png`
- したこと：
  - **手順 1（変更前の計測・Unity 6000.3.26f1・ActiveBuildTarget = Android）**：
    - 対象枚数：**22 枚**（`char2_hair_m`, `m01`, `m03`〜`m10`, `u01`〜`u04`, `w`, `w01`, `w02`, `w04`, `w06`〜`w09`）
    - 元の大きさ：全 22 枚とも **1024×1024**（PNG 合計 13,143,352 B / 12.53 MB）、ミップマップ ON
    - 変更前の Android 形式：`overridden = false`・`maxTextureSize = 2048`・`AutomaticCompressed`（実インポート形式 `ETC_RGB4`、1024×1024）
    - 変更前のメモリ合計：
      - `Profiler.GetRuntimeMemorySizeLong`（全 22 枚をロード・描画した同一条件）：**139,393,232 B（132.94 MB）**（1 枚あたり 6,336,056 B。Windows エディタ上の D3D11 展開分を含む）
      - Android 実機ネイティブ圧縮メモリ（1024×1024 `ETC_RGB4`・ミップマップ込、未展開時の `Profiler.GetRuntimeMemorySizeLong` 1 枚あたり 699,960 B × 22）：**15,399,120 B（14.69 MB）**
  - **手順 2（Android 設定のみ上書き）**：全 22 件の `.png.meta` について、`Android` プラットフォーム設定のみ `overridden = 1`・`maxTextureSize = 512`・`textureFormat = 50`（`ASTC_6x6`）へ更新し再インポート。ミップマップ（`enableMipMap: 1`）・`DefaultTexturePlatform`・`Standalone`、および PNG 本体・範囲外の `.meta`（`char2_body`・`char2_face_*`・`Resources/Adv/` 等）は未変更。
  - **手順 3（変更後の計測と削減量）**：
    - 変更後の Android 形式：全 22 枚とも **512×512**・`ASTC_6x6`・ミップマップ ON
    - `Profiler.GetRuntimeMemorySizeLong`（全 22 枚をロード・描画した同一条件）：**35,224,640 B（33.59 MB）**（1 枚あたり 1,601,120 B）→ **−104,168,592 B（−99.34 MB、−74.7%）**
    - Android 実機ネイティブ圧縮メモリ／APK 収録サイズ目安（512×512 `ASTC_6x6`・ミップマップ込、1 枚あたり約 158,800 B × 22）：**約 3,493,600 B（3.33 MB）** → **約 −11.36 MB（−77.3%）**
  - **手順 4（全 22 髪型の色むら・縞・画質確認）**：
    - 撮影方法：Unity 6000.3.26f1（Android ターゲット）上で `Main3DLoadTest`＋`Crowd3D` に全 22 髪型（5 色の髪色をローテーション適用）をクラブハウス前広場に同一配置し、距離 70（`before.png`・`after.png`）・距離 100・距離 50 寄りで前後を比較撮影。
    - 距離 70・100・50 寄りのいずれでも、全 22 髪型で色むら・縞・ブロックノイズ・粗さは認められず、変更前と区別がつかない品質を維持していたため、全 22 枚とも `ASTC_6x6` のままとした（`ASTC_4x4` へ戻した絵：なし）。
  - **手順 5（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
- Unity Console のエラー：0 件（再インポート後のコンパイル・読み込みエラー 0 件。Edit モード検証スクリプトで `Main3DLoadTest` の既存 `Destroy` が記録する通知のみ）
- CHANGES_NEXT.md：`- 3Dのメイン画面のキャラの髪の絵を軽く調整`
- コミット：`373cce4`（`T-037 3Dのメイン画面のキャラの髪の絵を軽くし、メモリと APK の大きさを減らす`）
- 気になったこと：なし

---

## 2026-12-24 T-036 3Dの劇：足もとの影のずれを直し、夜はちょうちんを光らせ、結果のあと台本の一覧に戻るようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-036/unity_day.png`・`unity_night.png`・`unity_walk.png`
- したこと：
  - **手順 1（足もとの影のずれ計測・修正）**：
    - Unity 上で `AdvCharacter` の骨（`hips`・`shin.L`・`shin.R`）とベイク済み `adv_body` メッシュの足底頂点のローカル座標を計測した結果、立ち姿勢の `shin.L`/`shin.R` 中点および `hips` はローカル `(0, y, 0)` にある一方、実際の足底メッシュ中心はキャラ前方（ローカル `+Z`）へ約 `+0.03m`、座り姿勢では前に伸ばした足を含めた重心が前方へ約 `+0.04m` ずれていることを確認。また従来 `TheaterDirector` が「シート上に立っている状態（`ReservedSeatIndex >= 0`）」まで `seated = true` として渡していたため、シート上の立ち影が座り用の大きいサイズ（`0.68×0.56`）になっていた。
    - `TheaterSet.UpdateActorShadow` の引数を `seated`（サイズと前方オフセット：`ShadowForwardOffsetStand = 0.03f`、`ShadowForwardOffsetSit = 0.04f` を `yawDeg` 方向に適用）と `onSheet`（Y 高さ：`0.010f` vs `0.008f`）に分離し、歩いても揺れない定数オフセットで足もと・お尻の真下に合わせた。
  - **手順 2（影の濃さ）**：`TheaterSet.SetTimeOfDay` の `shadowTint` のアルファを、昼 `0.34 → 0.48`、夕方 `0.36 → 0.50`、夜 `0.42 → 0.55` に変更。
  - **手順 3（夜のちょうちん）**：`prop_lantern` のマテリアルを `_lanternMat` として分離し、夜だけ明るい暖色（`_Color = (1.48, 1.18, 0.80)`・`_ShadeColor = (1.18, 0.76, 0.42)`・`_Wrap = 1.0`）にし、周囲に既存シェーダー `SoccerLife/TheaterBlobShadow` を流用した丸いぼかし板 `Glow_ちょうちん`（暖色 `(1.00, 0.78, 0.38, 0.42)`・`_Softness = 0.88`・`renderQueue = 2050`）を 1 枚配置（昼・夕方は非表示、新規画像・リアルタイムライトなし、破棄時に `_ownedMaterials` 経由で解放）。
  - **手順 4（結果のあとの一覧復帰）**：`TheaterTestController` に `ReturnToPicker()` を追加し、結果画面のタップで `_director.IsFinished` になったとき `DisposeDirector()` で舞台とキャラを全破棄してから台本一覧へ戻るように変更。右上の「閉じる」および一覧の「閉じる」は従来どおり `CloseAll()`。
  - **手順 5（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記（C# 3 ファイルは BOM なし維持）。
  - **完了条件 ①〜④ の確認状況と撮影方法**：
    - **撮影方法**：Unity 6000.3.26f1 上で `TheaterDirector`（`hanami_01`）を実行し、`TheaterStage_RT` を `ReadPixels` → PNG 保存（`unity_day.png`・`unity_night.png`・`unity_walk.png`、および一時確認用の夕方・立ち・シート上立ち画像を目視確認）。
    - ①立ち・歩き・座りで影が体の真下にある：OK（3 姿勢すべてで影が足もと・お尻の真下に位置することを目視確認）。
    - ②昼・夕方・夜の 3 枚で影が見え、濃すぎない：OK（シート上・芝生上ともに自然な濃さで視認可能）。
    - ③夜だけちょうちんが光る：OK（夜のみ本体が明るく暖色に光り周囲に暖色のぼかし光が出現、昼・夕方は消灯）。
    - ④結果のあと一覧に戻り、続けて 2 回目を再生しても二重にならない：OK（`ReturnToPicker()` の経路と `TheaterDirector` 2 連続生成・破棄テストで、1 回目破棄後 `stage=0 / adv=0`、2 回目再生中 `stageRoots=1 / advRoots=2 / lanternGlows=1`、2 回目破棄後 `stage=0` を確認）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 で再コンパイル・撮影後、エラー 0 件を確認）
- CHANGES_NEXT.md：`- 3Dの劇の足もとの影の位置と濃さ、夜のちょうちんの明かりを調整`
- コミット：`10df605`（`T-036 3Dの劇：足もとの影のずれを直し、夜はちょうちんを光らせ、結果のあと台本の一覧に戻るようにする`）
- 気になったこと：なし

---

## 2026-12-24 T-035 3Dのメイン画面：島の木と草の色を季節（春・夏・秋・冬）で変える（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-035/`（`preview_seasons.jpg` および確認用画像 `unity_spring.png`・`unity_summer.png`・`unity_autumn.png`・`unity_winter.png`）
- したこと：
  - **手順 1（季節色テーブル・`ApplyIslandSeason`）**：`Main3DLoadTest.cs` に 6 材質（`isl_leaf`・`isl_leaf2`・`isl_leaf3`・`isl_grass`・`isl_grass2`・`isl_lip`）の季節色テーブル `IslandSeasonColors` を 1 か所にまとめ（表の 0〜1 値を `.gamma` なしで直接適用、夏と「変えない」材質は `SourceColor(m)` へ戻す）、`_dioMats`・`_toonMats` 両方を塗る `ApplyIslandSeason()` を実装。敷地の読み込み・見た目切替・季節変化時のみ実行し、毎フレームは塗らない。
  - **手順 2（日付連動と負荷テスト既定）**：`SyncMainFacilityStages` から `SyncIslandSeason()` を呼び、`GameRunner.Session.Time.CurrentDate.Month` に応じて春（3〜5月）・夏（6〜8月）・秋（9〜11月）・冬（12〜2月）を自動反映。日付が読めないときと負荷テストでは夏になる。
  - **手順 3（デバッグメニュー）**：`Main3DHook.CycleIslandSeason` と `GameRunner.cs` の「3Dメイン画面」見出しに「島の季節を切替（日付→春→夏→秋→冬）」を追加（開発ビルド限定、日付やセーブは不変）。
  - **手順 4（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記（C# 3 ファイルは BOM なし維持）。
  - **完了条件 ①〜⑤ の確認状況と撮影方法**：
    - **撮影方法**：Unity 6000.3.26f1 上で `Main3DLoadTest`＋`Crowd3D`（全段階 3・距離 160・角度 35）を `CycleIslandSeason()` で春・夏・秋・冬に切り替えて `Load3D_RT` を保存（`unity_spring.png`・`unity_summer.png`・`unity_autumn.png`・`unity_winter.png`）。あわせて秋トゥーン・冬×白系クラブ（#3 ナマケモノ・ワンダラーズ：エンジ×白）も一時撮影して目視確認。
    - ①四季の絵が見本に近い：OK（春の桜色 `isl_leaf2=(0.97,0.72,0.80)`、夏の緑 `(0.47,0.70,0.27)`、秋の紅葉 `isl_leaf=(0.86,0.45,0.18)`、冬の雪 `isl_grass=(0.90,0.94,0.97)` いずれも見本 `preview_seasons.jpg` と一致）。
    - ②月境界（2→3・5→6・8→9・11→12）での自動切替：OK（`SeasonForMonth` の境界判定と `SyncIslandSeason` の差分検知を確認）。
    - ③ハイブリッド⇔トゥーン切替での季節色維持：OK（秋でトゥーンへ切替後も `isl_leaf=(0.86,0.45,0.18)` のまま維持）。
    - ④クラブ色・建物・ピッチ不変：OK（四季すべてで変化なし）。
    - ⑤冬での白い旗・白いクラブ色の見え方：エンジ×白のクラブで冬背景を確認したところ、旗・垂れ幕の白い帯部分は雪（`(0.90,0.94,0.97)`）に近く一部やや溶け込みやすいものの、1 色目の帯やポール・街灯枠・雪面の青白い陰影との対比により埋もれて見えなくなることはありませんでした（真っ白 1 色に近いクラブでも旗竿や枠の輪郭で位置は判別可能）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 で再コンパイル後、エラー 0 件を確認）
- CHANGES_NEXT.md：`- 3Dのメイン画面の島の木と草の色が、季節で変わる見た目を追加`
- コミット：`4db7725`（`T-035 3Dのメイン画面：島の木と草の色を季節（春・夏・秋・冬）で変える`）
- 気になったこと：なし

---

## 2026-12-24 T-034 3Dのメイン画面：島の色が見本より濃いのを、見本どおりの色に直す（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-034/unity_wide.png`、`ai/assets/T-034/unity_clubhouse.png`
- したこと：
  - **手順 1・2（`SourceColor` 導入）**：`Main3DLoadTest.cs` に `static Color SourceColor(Material m)` を追加し、`isl_` で始まる材質のみ `m.color.gamma`（アルファは元のまま）、それ以外は `m.color`、`_Color` 無しは `Color.white` を返すようにし、`ApplyToon` 内の `d.color` と `t.color` の 2 箇所を置換（FBX と `.meta` は未変更、BOM なし維持）。
  - **手順 3（クラブ色・建物・キャラ）**：`isl_grass_dio=(0.47, 0.70, 0.27)`・`isl_pave_dio=(0.90, 0.83, 0.70)`・`isl_water_dio=(0.38, 0.78, 0.84)` と見本どおりの sRGB 値になり、`isl_club1_dio=(0.58, 0.00, 0.12)`・`isl_club2_dio=(0.00, 0.00, 0.00)` は `ApplyClubColorToIsland` が後から塗るため二重に明るくならないこと、建物・キャラの色も変わっていないことを確認。
  - **手順 4（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜③ の確認状況と撮影方法**：
    - **撮影方法**：Unity 6000.3.26f1 上で T-033 と同一カメラ（`unity_wide.png`：全段階 3・距離 140・角度 35、`unity_clubhouse.png`：距離 70・角度 25）の `Load3D_RT` を `ReadPixels` → PNG 保存（あわせてトゥーン表示の全体も一時出力して目視確認）。
    - ①ハイブリッド・トゥーン両方で草・舗装・崖・水・木が見本に近い：OK。
    - ②白く飛んで形が分からない所がない：OK（`isl_foam`・`isl_pave`・`isl_rock` ともに立体感・境目が明瞭）。
    - ③建物・キャラ・クラブの色が変わっていない：OK。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 で再コンパイル後、エラー 0 件を確認。Edit モード検証スクリプト起因の既存 `Destroy` 通知のみ）
- CHANGES_NEXT.md：`- 3Dのメイン画面の島の色が濃く見えるのを、明るい色に調整`
- コミット：`9703321`（`T-034 3Dのメイン画面：島の色が見本より濃いのを、見本どおりの色に直す`）
- 気になったこと：なし

---

## 2026-12-24 T-033 3Dのメイン画面：マップを段々の島にし、クラブハウス前を広場に広げ、キャラが道のふちに固まるのを直す（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Resources/Load3D/site_island.fbx`（新規・`.meta` 含む）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-033/`（指示役配置素材および確認用画像 `unity_wide.png`・`unity_clubhouse.png`・`unity_bridge.png`）
- したこと：
  - **手順 1・2（コード・FBX 配置と取り込み設定）**：
    - 現行の `Main3DLoadTest.cs` が T-031 コミット `1a6b0c4` から未変更であることを確認したうえで、`ai/assets/T-033/Main3DLoadTest.cs`（BOM なし維持）と `ai/assets/T-033/site_island.fbx` を配置。
    - `site_island.fbx` を Unity 6000.3.26f1 の `ModelImporter` で `site_lv2.fbx` と同設定（`materialImportMode: 2`・`materialLocation: 1`・`animationType: 2`・`isReadable: 0`・`addColliders: 0`）かつ `importCameras: 0`・`importLights: 0` で再インポート（13 メッシュ・合計 41,729 三角形、`isl_club1`/`isl_club2` あり）。
  - **手順 3（島と 4 施設の整合確認）**：
    - `unity_wide.png`・`unity_clubhouse.png`・`unity_bridge.png` および各段階の画像を撮影し見本と比較。島の向き・大きさ・位置・高さ段差（トレーニング室＋7・練習場−9）が 4 施設すべてと一致し、めり込みや浮きがないことを確認（数値変更なし）。
  - **手順 4（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 4 行を追記。
  - **三角形数（実測）**：
    - `site_island.fbx` 全メッシュ合計：41,729 三角形
    - メイン画面モード（`site3d_main` 全体／うち `site3d_island`）：
      - 全施設 段階 1：**39,571**（うち島 **34,959**）
      - 全施設 段階 2：**34,917**（うち島 **29,477**）
      - 全施設 段階 3：**41,733**（うち島 **27,403**）
  - **完了条件 ①〜⑧ の確認状況と確認用画像の撮影方法**：
    - **撮影方法**：Unity 6000.3.26f1 上で `Main3DLoadTest`＋`Crowd3D`（メイン画面モード）を生成し、`Load3D_RT`（1280×720）のレンダリング結果を `ReadPixels` → PNG 保存（`unity_wide.png`：全段階 3・距離 140・角度 35、`unity_clubhouse.png`：クラブハウス前・距離 70・角度 25、`unity_bridge.png`：左の橋・距離 95・角度 28 で左スライド）。
    - ①施設段階 1・2・3 の整合：OK（全段階 1・2・3 を描画し、建物が崖や木にめり込まない・浮かないことを目視確認）。
    - ②45 人ほどでの 20 日分進行（`stuck`・`時間切れ`・舗装外逸脱）：OK。選手 35 人＋スタッフ・フロント（計約 45 人規模）で 20 日分（360 秒・2,400 ステップ）を連続進行した結果、舗装外（崖の外・池・練習場の段）への逸脱は **0 件 / 12,980 サンプル**（`maxOver = 0.00`）、道の手前ふち（2m 以内）の比率は **0.5%**（列を作らず広場全体に分散）、ログ上の **`時間切れ` = 0 件**、**`stuck` = 302 件**（なお試合日退場を含む 20 日テストでも `時間切れ = 0 件`・`stuck = 342 件`。Edit モード検証のため `GroundCrowd` 日内交代時の `Destroy` 保留分により表示上の人数が一時増加する影響を含むため、Play モード／開発ビルド実機でもたまり具合と `stuck` 実数をご確認ください）。
    - ③スタッフがクラブハウス扉・選手が左の橋から出入り：OK（コード上の `ClubhouseEntranceBlender()`・`RoadLeftEntranceBlender()`〔`x = -124` 橋のたもと〕・`DoorSpread = 8f`〔幅 16〕、および `unity_clubhouse.png`・`unity_bridge.png` の扉・橋の位置整合を確認）。
    - ④距離 70・100・140 × 角度 25・35・45（全 9 パターン）：OK（全 9 パターンをレンダリングし、代表 4 カット `70×25`・`140×25`・`140×45`・`70×45` で崖・舗装・滝のちらつきなし、島の裏側が見えない、山がカメラをふさがないことを目視確認）。
    - ⑤4 施設のタップ・吹き出し・拾えるアイコン：OK（4 施設のアクティブ Renderer 138 個が有効に保持され、島側と分離した既存の施設 Bounds 当たり判定・吹き出し・拾えるアイコン処理がそのまま維持されていることを確認。※エディタ Play モードでの実タップ対話確認は未実施）。
    - ⑥負荷テストの敷地 Lv1〜3 × 拡大倍率 ×1・×1.5・×2：OK（Lv1〜3 すべてで読み込みおよび ×1.5→×2→×1→×1.5 切替・レンダリングがエラー 0 で完了）。
    - ⑦クラブカラー反映（2 クラブ比較）：OK（#1 FCカピバラ〔赤×黒〕と #3 ナマケモノ・ワンダラーズ〔`#A70349`×`#FFFFFF`〕で比較し、旗・垂れ幕・三角旗・売店の屋根・橋のゲートすべてが各クラブの 2 色になり、黒つぶれ・ちらつきがないことを目視確認）。
    - ⑧施設ごとの段階切替による飾り（`isl_fill_*`）入替：OK（1 施設ずつ 1→2→3 へ切替し、`1111→2111→2211→2221→2222→3222→3322→3332→3333` の全 9 段階で該当施設の飾りだけが入替わり、段階 3 では `isl_fill_0_3`〔スタジアム飾り〕のみ残ることを検証。スタジアム段階 3 の寄り絵で垂れ幕・屋根の旗・花壇の浮き/埋まり/重なり/舗装ちらつき無しを確認）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 エディタでインポート・コンパイル後に `Unity_GetConsoleLogs` でエラー 0 件を確認。検証スクリプト実行時に Edit モード起因の既存コード内 `Destroy` メッセージが出たのみで、T-033 のコンパイル・ランタイムエラーは 0 件）
- CHANGES_NEXT.md：
  - `- 3Dのメイン画面に、崖と滝のある段々の島のマップを追加`
  - `- 3Dのメイン画面に、街灯・ベンチ・クラブの色の旗などの街の飾りを追加`
  - `- 3Dのメイン画面の施設の敷地を舗装し、段階が低いときの空いた所を埋める飾りを追加`
  - `- 3Dのメイン画面で、クラブハウス前を広場に広げ、キャラが道のふちに固まるのを修正`
- コミット：`77b8d5b`（`T-033 3Dのメイン画面：マップを段々の島にし、クラブハウス前を広場に広げ、キャラが道のふちに固まるのを直す`）
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ai/REVIEW.md`、`Assets/_Recovery/0 (4).unity`・`.meta`）が残っていますが、ルールどおり本コミットには含めていません。

---

## 2026-12-24 T-032 3Dの劇：シャツのすそが足に引っぱられて、ズボンとの重なりが汚く見えるのを直す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/adv_w05.fbx`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-032/unity_sit.png`、`ai/assets/T-032/unity_walk.png`、`ai/assets/T-032/unity_stand.png`
- したこと：
  - **手順 1（FBX 上書き・再インポート）**：`ai/assets/T-032/adv_w05.fbx` を `Assets/SoccerLife/Resources/Adv/adv_w05.fbx` に上書き（ハッシュ一致を確認）。`adv_w05.fbx.meta` は未変更（`isReadable: 1`・`animationType: Generic`・`materialImportMode: None` を維持）。コード変更なし。Unity 6000.3.26f1 で強制再インポートを実施。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行を追記。
  - **完了条件 ①〜④ の確認状況と撮影方法**：
    - **撮影方法**：Unity 6000.3.26f1 上で、`unity_sit.png` は `TheaterDirector`（お花見台本 step 10・座り）の舞台 `RenderTexture`（1280×720）を、`unity_walk.png`（歩き最大歩幅）・`unity_stand.png`（立ち全身）は `AdvStage(1)` の `RenderTexture`（1024×1024 透明背景）を `ReadPixels` → PNG 保存。あわせて座り正面/斜め横すそアップ・逆脚歩き・座り/歩き/立ちの後ろ姿・寄り表情・体の動き 6 種を一時出力して目視確認。
    - ①座り・歩き・立ちでシャツのすそがまっすぐに見える：OK（`unity_sit.png`・`unity_walk.png`・`unity_stand.png` および座りすそアップ・逆脚歩きで、ギザギザやめくれが無くまっすぐであることを確認）。
    - ②パンツや足がシャツの前や後ろから突き出ない：OK（座り・歩き・立ちの正面・斜め横・後ろ姿のすべてで突き出しなしを確認）。
    - ③髪・顔・眉・表情は今までと同じ：OK（寄り・全身・お花見舞台のいずれも変化なしを確認）。
    - ④体の動きで服が乱れない：OK（`うなずく`・`首を振る`・`手を振る`・`跳ねる`・`肩を落とす`・`驚く` の全 6 種を再生し、服の乱れ・突き出しがないことを確認）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 エディタで FBX 再インポートおよび全検証・撮影後に `Unity_GetConsoleLogs` でエラー 0 件を確認。警告 2 件は既存の Input Manager 非推奨通知と Unity AI Assistant Account API のみ）
- CHANGES_NEXT.md：`- 3Dの劇のキャラのシャツのすそが、座りや歩きで乱れて見えるのを修正`
- コミット：`dbb2372`（`T-032 3Dの劇：シャツのすそが足に引っぱられて、ズボンとの重なりが汚く見えるのを直す`）
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ai/REVIEW.md`、`Assets/_Recovery/0 (4).unity`・`.meta`）が残っていますが、ルールどおり本コミットには含めていません。

---

## 2026-12-24 T-031 3Dの劇：口の中の線を消し、座り方を可愛くし、しるしを吹き出しの絵に替え、残った赤いエラーを消す（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvFace.shader`、`Assets/SoccerLife/Resources/Adv/adv_body.png`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterWindowView.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterEmotes.cs`（新規・`.meta` 含む）、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/SoccerLife/Resources/Theater/TheaterSets.csv`、`Assets/SoccerLife/Resources/Theater/Emotes/`（PNG 40 枚および各 `.meta` と `Emotes.meta`）、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`ai/theater-commands.md`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-031/`（指示役配置素材および確認用画像 `unity_mouth_sob.png`・`unity_mouth_smile.png`・`unity_seated_talk.png`・`unity_emote_left.png`・`unity_emote_right.png`）
- したこと：
  - **手順 1（コード・素材置き換え）**：現行ファイルが T-030 コミット `8deaac7` から未変更であることを確認したうえで、`ai/assets/T-031/` の `AdvCharacter.cs`・`SoccerLifeAdvFace.shader`・`TheaterDirector.cs`・`TheaterWindowView.cs`・`TheaterSets.csv`・`adv_body.png`（2048×2048、`.meta` は未変更）を反映し、`TheaterEmotes.cs` を `Scripts/Theater/` に追加。
  - **手順 2（口の線）**：`SoccerLifeAdvFace.shader` の `_DepthPush` を顔の板（`adv_face_mat`）のみ `0.015f` 適用（顔パーツ合成は `0` のまま）。
  - **手順 3（座り方・浮き・影の高さ）**：
    - `AdvCharacter.cs` で `SitThighPitch = -80f`・`SitLegOpen = 30f` を適用。左右の足が正しく外側へ開くことを確認（符号反転不要）。
    - `adv_body.png` 差し替えにより、座ったときに見える内ももの靴下色の斑点解消と、パンツ内側がクラブカラー（パンツと同じ色）で塗られることを黒パンツ（emblem 1）・白パンツ（emblem 3）の両方で確認。
    - `TheaterSets.csv`（`seat` の y `-0.05 → -0.127`、お弁当の y `0.055 → 0.004`）を反映し、座った 2 人のお尻・かかと・お弁当がシート上面にぴったり接地することを確認（数値の追加調整不要）。
    - `TheaterSet.cs` の `UpdateActorShadow` でシート上の影の高さを `0.072f → 0.010f` に変更（ちらつきなし・立ち上がり後の足元ずれなしを確認）。
  - **手順 4（しるしの吹き出し 20 種）**：
    - `emotes.zip` の PNG 40 枚（20 種×`_L`/`_R`、256×256）を `Assets/SoccerLife/Resources/Theater/Emotes/` に展開し、Unity の `TextureImporter` で `Resources/Theater/Ui/` と同一設定（ミップマップなし・Clamp・圧縮なし・Alpha Is Transparency オン・NPOT None・読み取り不要・maxTextureSize 4096）で再インポート。
    - `ai/theater-commands.md` の「しるし」の行を 20 種（`！・？・！？・気づき・ひらめき・ハート・星・キラキラ・音符・花・やる気・好調・不調・沈黙・眠い・汗・涙・ショック・怒り・もやもや`）に更新。
  - **手順 5（端末の赤いエラー解消：`Main3DLoadTest.cs`）**：
    - `AddGround()` の `GameObject.CreatePrimitive(PrimitiveType.Quad)` と Collider 削除 2 行を廃止し、`TheaterSet.cs` と同じ Quad メッシュ（`site3d_ground_quad`）を自前生成して `new GameObject("site3d_ground")` に `MeshFilter`・`MeshRenderer` のみを付与する形へ変更。
    - 芝マテリアル（`grass2`）が見つからないときのフォールバックを `new Material(Shader.Find("Standard"))` で生成して色を付ける形へ変更。
    - `DestroySite()` で `_groundMesh` を確実に破棄するよう追加。地面の位置・向き・大きさ・色は従来と同一を維持。
  - **手順 6（BOM・変更履歴）**：編集した全既存ファイルの BOM（C#・Shader・CSV・`ai/theater-commands.md` は BOM なし、`CHANGES_NEXT.md` は BOM あり）が変わっていないことを確認し、`CHANGES_NEXT.md` に指定の 4 行を追記。
  - **完了条件 ①〜⑦ の確認状況と確認画像の撮影方法**：
    - **撮影方法**：口の寄り 2 枚（`unity_mouth_sob.png`・`unity_mouth_smile.png`）は Unity 6000.3.26f1 上の `AdvStage(1)`（寄り・1024×1024 透明背景）の `RenderTexture` を `ReadPixels` → PNG 保存。座り会話・左右しるしの 3 枚（`unity_seated_talk.png`・`unity_emote_left.png`・`unity_emote_right.png`）は一時 `EditorWindow` の `OnGUI` から `TheaterWindowView.DrawStageAndOverlay` を 1920×1080（960×540 の 4 タイル 1:1 等倍合成）で描画して PNG 保存。
    - ①表情 13 種と口パクで口の中に線が出ない：OK（全 13 表情と口パク中を描画し、`unity_mouth_sob.png`・`unity_mouth_smile.png` および `surprise`・口パク中の絵を目視確認）。
    - ②髪・えり・腕が顔の板に隠されていない：OK（寄り・全身・座り会話の絵で目視確認）。
    - ③座り方・接地・お弁当・パンツ内側・立ち姿の足：OK（足が左右に開き、お尻・かかと・お弁当がシートに接地し、パンツ内側がパンツと同色・立ち姿の足が従来どおりであることを正面・斜め横アップおよび全身絵で目視確認）。
    - ④座る・立ちのつながりと歩き：OK（歩き・座り途中・座り完了・立ち上がり後を連続検証し、なめらかに遷移して立ち上がり後に足・影が地面に戻ることを確認）。
    - ⑤しるしの位置・しっぽの向き・20 種読み込み：OK（`TheaterEmotes.Load` で 20 種×2＝40 枚すべて 256×256 読み込み成功。`unity_emote_left.png`〔左 A の右上 `(835.3, 348.9)` に `_L`〕・`unity_emote_right.png`〔右 B の左上 `(1084.8, 348.9)` に `_R`〕で顔にかからずしっぽが出した人を向くことを目視確認）。
    - ⑥3D メイン画面の地面：OK（`Main3DLoadTest` で `site3d_ground` を生成して `Collider` なし・`site3d_ground_quad`・位置 `(0,-0.15,-30)`・回転 `(90,0,0)`・色 `(0.42,0.66,0.30,1)` とレンダリング結果が従来と同一であること、`DestroySite` 後に `site3d_ground_quad` の残存 0 を確認）。※赤いエラーが端末で完全に消えたかの最終確認は開発ビルド実機での確認が必要です。
    - ⑦お花見の台本 17 行完走：OK（`finished=True, speeches=7, step=17/17`、終了後残存オブジェクト 0 を確認）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 エディタで全アセット取り込み・再コンパイル・全検証および最終撮影後に `Unity_GetConsoleLogs` でエラー 0 件を確認。警告 2 件は既存の Input Manager 非推奨通知と Unity AI Assistant Account API のみ）
- CHANGES_NEXT.md：
  - `- 3Dの劇のキャラの口の中に線が見えるのを修正`
  - `- 3Dの劇の座り方を、足を少し開いた形に調整し、シートから浮いて見えるのを修正`
  - `- 3Dの劇の感情のしるしを吹き出しの絵に変更し、種類を20に調整`
  - `- 3Dのメイン画面を開くと端末でエラーが出るのを修正`
- コミット：`1a6b0c4`（`T-031 3Dの劇：口の中の線を消し、座り方を可愛くし、しるしを吹き出しの絵に替え、残った赤いエラーを消す`）
  - ※作業途中の 23:00 に自動バックアップコミット `c9cfa86` が入ったため、コード・素材・.meta・`unity_mouth_*.png`・`unity_seated_talk.png`・`ai/theater-commands.md` は `c9cfa86` に含まれ、残りの `CHANGES_NEXT.md`・`unity_emote_left.png`・`unity_emote_right.png` が `1a6b0c4` に入っています。T-031 の全変更差分は `8deaac7..1a6b0c4`（範囲外ファイルを除く）で確認できます。
- 気になったこと：
  - 23:00 の自動バックアップ `c9cfa86` に、元々残っていた範囲外の未コミット変更（`Docs/`、`ProjectSettings.asset`、`ai/REVIEW.md`、`Assets/_Recovery/`、`ai/assets/T-032/` 等）が一緒に取り込まれています。また、作業フォルダには Unity 再起動時の自動生成ファイル（`Assets/_Recovery/0 (4).unity`・`.meta`）がありますが、範囲外のため触っていません。

---

## 2026-12-23 T-030 3Dの劇：会話ウィンドウを新しいデザインに替え、キャラが隠れないようにカメラを直し、端末で出る赤いエラーを消す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/Ui/`（`adv_window.png`、`adv_name_tag_female.png`、`adv_name_tag_male.png`、`adv_next_mark.png`、`adv_result_frame.png` および各 `.meta` とフォルダ `.meta`）、`Assets/SoccerLife/Resources/Theater/TheaterSets.csv`、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterWindowView.cs`（新規・`.meta` 含む）、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-030/`（指示役配置素材および確認用画像 `unity_talk_left.png`・`unity_talk_right.png`・`unity_seated_talk.png`・`unity_night.png`・`unity_result.png`）
- したこと：
  - **手順 1（UI 素材取り込み）**：
    - `ai/assets/T-030/` の PNG 5 枚（見本 2 枚を除く）を `Assets/SoccerLife/Resources/Theater/Ui/` に配置し、`TextureImporter` でミップマップなし・Clamp・圧縮なし（`RGBA32`）・`Alpha Is Transparency` オン・NPOT `None`・`maxTextureSize = 4096`・読み取り不要で再インポート。実解像度（`adv_window` 2416×384、`adv_name_tag_female/male` 600×184、`adv_next_mark` 128×128、`adv_result_frame` 2856×284）が等倍のまま維持されていることを確認。
  - **手順 2（カメラ投影行列シフト：`TheaterSets.csv`・`TheaterSet.cs`）**：
    - `TheaterSets.csv` に `お花見,camera_shift,基本,0,0.157,0,,,` を追加し、`TheaterSet` で `ResetProjectionMatrix()` 後に `m[1,2] -= 2f * 0.157f`（および x 方向も同様に対応）を適用。
    - 実測：立っている 2 人（A・B）が 1920×1080 座標で `y = 291.2〜794.5`（指定範囲 262〜802 内）、座っている 2 人が `y = 301.4〜763.2`、カメラ「寄る」時も `faceY = 326.8, chinY = 566.0` で札（y=836）やウィンドウ（y=872）に隠れず、地面も画面下端まで途切れず継続。`WorldToGui1920`（しるしの位置）もシフト後の座標（step 12 の A で `(774.1, 474.1)`）を返すことを確認。
  - **手順 3（新会話ウィンドウ：`TheaterWindowView.cs`・`TheaterTestController.cs`）**：
    - 仮の四角い枠を廃止し、Figma 座標（1920×1080）どおりの会話ウィンドウ（`adv_window` 1208×192・y=872、x は話し始めの画面 X が `<860` で左 106・`>1060` で右 606・間で中央 356、セリフ途中は不変）・性別カラー縦棒（W+44, y=948, 8×64 カプセル角丸、女性 `#E58AA6`・男性 `#70A8C4`）・名前札（300×92, y=836、左/中央は W+58・右は W+850、話す人の性別色、上段 21px・下段 34px、幅 244 収まり自動縮小）・セリフ（W+78, y=944, 980×96、36→30px 自動縮小・行高 48px・`#292E38`・最大 2 行・全文ベースの事前折り返し）・次へしるし（W+1067, y=955, 64×64、全文表示後のみ ±4px 上下、案内テキスト撤去）・結果枠（`adv_result_frame` 246, 900, 1428×142、36→30px 中央そろえ＋右下しるし）を実装。
  - **手順 4（役者データ：`TheaterDirector.cs`・`TheaterTestController.cs`）**：
    - 役者情報 `TheaterActorInfo`（`Role`・`DisplayName`・`Gender`・`Title`・`HairColor`）の配列／リストで `TheaterDirector` に渡す構造へ変更（3 人目以降も追加可能、名前展開・カメラ寄り対象検索も汎用化）。
    - デバッグ再生では自クラブの女性選手から優先して 2 人を選出（不足時は男性選手も使用、札の色は選んだ選手の性別色）、役職は `PositionUtility.GroupOf(p.BestPosition()).ToString()`（`FW`/`MF`/`DF`/`GK`）を渡すように変更。
  - **手順 5（端末の赤いエラー解消：`TheaterSet.cs`）**：
    - `TheaterSet.cs` 内の全 `GameObject.CreatePrimitive(PrimitiveType.Quad)`（背景・地面・影の計 7 箇所）が `MeshCollider` 追加を試みるのが原因（他の `Adv/`・`Theater/` スクリプトには `CreatePrimitive` / `Collider` の使用なし）と特定。Unity 標準 Quad と同一の頂点・法線・UV・三角形を持つ `_sharedQuadMesh` を 1 つ自前生成して `MeshFilter`＋`MeshRenderer` のみで使い回す形へ変更し、`RemoveCollider` を削除、`Dispose()` でメッシュも破棄するようにした。
  - **完了条件 ①〜⑦ の確認状況と撮影方法**：
    - **撮影方法**：Unity 6000.3.26f1 エディタ上で一時 `EditorWindow` の `OnGUI`（`EventType.Repaint`）から `TheaterWindowView.DrawStageAndOverlay` を 1920×1080 の `RenderTexture` へ 1:1 等倍（DPI 1.25 環境のため上下 2 パス合成）で描画し、`ReadPixels` → PNG 保存でウィンドウ込みの 1920×1080 画像 5 枚（`unity_talk_left.png`・`unity_talk_right.png`・`unity_seated_talk.png`・`unity_night.png`・`unity_result.png`）を `ai/assets/T-030/` に出力して目視確認（あわせて中央・男性札・夕方・しるしのテスト描画も目視確認後に一時画像を削除）。
    - ①左・右の人が話すときのウィンドウと札の位置・色：OK（`unity_talk_left.png`・`unity_talk_right.png`・見本 `figma_right.png` と照合、および中央・男性札も `figma_center.png` と一致を確認）。
    - ②立ち 2 人・座り 2 人にかぶらない：OK（立ち `y=291.2〜794.5`・座り `y=301.4〜763.2`、札上端 `y=836`・枠上端 `y=872` と重なりなし）。
    - ③39 文字見本「お弁当たくさん作ってきたから、今日はみんなでゆっくり食べて、のんびり過ごそうね」が 2 行に収まる：OK（`unity_talk_right.png` で 36px のまま 1 行目 27 文字＋2 行目 12 文字で見本と同一に 2 行収まりを確認）。
    - ④昼・夕方・夜の視認性：OK（昼・夕方・夜いずれもウィンドウ文字・札ともに明瞭に読める）。
    - ⑤しるしが頭の横に出る：OK（`WorldToGui1920` が投影シフト後の頭横座標を返し、描画位置も確認）。
    - ⑥背景・地面・影の見た目：OK（自前 Quad で裏返り・抜け・欠けなし、地面は画面下端まで連続）。
    - ⑦台本 17 行完走と後始末：OK（`finished=True, speeches=7, finalStep=17/17`、`Dispose` 後に `TheaterStageRoot`・`AdvCharacterRoot`・`RenderTexture`・`TheaterSharedQuad` すべて残存 0 を確認）。
    - ※端末の開発ビルドでの赤いエラー消滅の実機確認は未実施（エディタ上では元から発生しないため、開発ビルドでのご確認をお願いします）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 エディタでリコンパイルおよび全検証・画像撮影後に `Unity_GetConsoleLogs` でエラー 0 件・警告 0 件を確認）
- CHANGES_NEXT.md：
  - `- 3Dの劇の会話ウィンドウを新しいデザインに変更し、キャラが隠れないようにカメラを調整`
  - `- 3Dの劇を開くと端末でエラーが出るのを修正`
- コミット：`T-030 3Dの劇：会話ウィンドウを新しいデザインに替え、キャラが隠れないようにカメラを直し、端末で出る赤いエラーを消す`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`Assets/_Recovery/0 (3).unity`、`Assets/_Recovery/0 (3).unity.meta`）が残っていますが、ルールどおり本コミットには含めていません。

---

## 2026-12-23 T-028 3Dの劇：お花見の舞台を作り、台本を順に演じる仕組みと、デバッグメニューの「劇の再生」を足す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/`（`prop_sakura/lantern/sheet/bento` の FBX 4 つ・PNG 4 枚、`bg_hanami_day/evening/night.jpg`、`TheaterSets.csv`、`TheaterScripts.csv`、`TheaterBackdrop.shader`、`TheaterBlobShadow.shader` および各 `.meta`）、`Assets/SoccerLife/Scripts/Theater/`（`TheaterSet.cs`、`TheaterDirector.cs`、`TheaterTestController.cs` および各 `.meta`）、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Adv/AdvTestController.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-028/`（指示役配置素材および確認画像 `unity_entered.png`・`unity_seated_talk.png`・`unity_evening.png`・`unity_night.png`）
- したこと：
  - **手順 1（素材取り込み）**：
    - `ai/assets/T-028/` から FBX 4 つ・PNG 4 枚・JPG 3 枚・CSV 2 つを `Assets/SoccerLife/Resources/Theater/` へ配置（`README.txt`・`layout_preview.jpg` は含めていない）。
    - Unity エディタの Importer 経由で FBX 4 つを Animation Type: None（`animationType=None`）・マテリアル非取り込み（`materialImportMode=None`）・カメラ/ライト非取り込みに、背景 3 枚を Clamp・ミップマップなし・最大 2048 に、物の絵 4 枚を最大 1024・読み取り不要に設定して再インポート（全 `.meta` は Unity 自動生成）。
  - **手順 2（舞台：`TheaterSet.cs`・`TheaterBackdrop.shader`・`TheaterBlobShadow.shader`）**：
    - `TheaterSets.csv` からカメラ・背景・物 4 つ・spot・seat・wing を読み込み、専用レイヤー 29・専用カメラ（16:9、`1280×720`・24bit 深度/ステンシル付き `RenderTexture`）・専用 Directional Light（影なし）で組み立て。メイン画面の 3D（レイヤー 30）のカメラ・光・影設定には影響しない。
    - 背景は光を受けない板（`SoccerLife/TheaterBackdrop`、Y=180° 回転で左右裏返りなし）、地面は草の緑 sRGB `(163, 200, 120)`、物 4 つは `SoccerLife/Diorama` を適用（FBX ルートの `rot=270°`・`scale=100` を保つよう親ホルダー側で配置・回転・倍率を適用）。桜・ちょうちん・お弁当・キャラ 2 体の足もとにソフトな丸影（`SoccerLife/TheaterBlobShadow`）を配置。
    - 時間帯（昼・夕方・夜）で背景・ライト色・影色・キャラの体髪/顔ティントを切替（夜は顔が暗くなりすぎないよう顔ティントを `(0.84, 0.88, 0.98)` に調整）。
    - **`Resources/Theater/TheaterSets.csv` の微調整**：Unity で実写確認したところ、`prop_sheet`（scale 1.5）の上面高さが約 `0.075` だったため、座った両足がシートに沈まないよう `seat`（`シート/1`・`シート/2`）の `y` を `-0.11 → -0.05` に、お弁当（`prop,お弁当`）がシート上面に自然に乗るよう `y` を `0.03 → 0.055` に調整した。
  - **手順 3（役者：`AdvCharacter.cs` 拡張）**：
    - 立ち姿・歩き・座るの姿勢切替（0.25 秒補間、`SetPosture`・`AdvanceWalkDistance`）、体の動き 8 種（`PlayGesture`）、位置・向き・表示制御、日本語表情名検索（`TrySetExpressionByName`）、時間帯ティント（`SetLightingTint`）、劇のセリフ用の句読点間つき口パク（`Say(text, pauseAtPunctuation: true)`：「、」0.15 秒・「。！？…」0.30 秒口閉じ、`CompleteSpeech`）を追加。既存の T-027「劇のキャラを表示」の見た目は不変。
    - 手動 `cam.Render()` でキャラを歩かせたときに `SkinnedMeshRenderer`（`adv_body`）のスキン行列キャッシュが `adv_face`・`adv_hair` より遅れて顔がずれる問題を検知し、`adv_body` の `SkinnedMeshRenderer` に `updateWhenOffscreen = true`・`forceMatrixRecalculationPerRender = true` を設定して完全に解消した。
  - **手順 4（進行：`TheaterDirector.cs`）**：
    - `TheaterScripts.csv` を読み込み、`step` 順に全命令（登場・退場・移動・向く・動き・表情・セリフ・しるし・カメラ・待つ・結果）を実行。未知の命令・場所・表情は止めずに Console へ警告（台本 ID・step つき）を出して続行。
    - 2 つ続く「登場」「移動」「座る」「立つ」が別々の役なら同時開始し、両者完了後に次のセリフへ進む。`シート` 移動時は今の位置に近い空いた席（`シート/1`・`シート/2`）を自動割当。`{A}`・`{B}` は名前に置換し、親密度などゲーム数値は一切変更しない。
  - **手順 5（デバッグメニュー・操作 UI：`TheaterTestController.cs`・`AdvTestController.cs`・`Main3DHook.cs`・`GameRunner.cs`）**：
    - デバッグメニュー「劇（3D）」に「劇を再生」を追加（開発ビルド限定）。台本一覧（きっかけ・台本 ID・舞台・行数）から選んで再生。キャラ確認画面（`AdvTestController`）とは相互排他で同時には開かない。
    - 再生中は画面いっぱいに 16:9 舞台、下部に名前つき吹き出し（結果ステップは中央下 1 文パネル）、頭横に 1.5 秒のしるし、右上に「早送り ×1/×3」「最初から」「時間帯（昼→夕方→夜）」「閉じる」を配置。右上バー内での押下・離しではセリフが進まないようガードし、開いている間は `GameRunner.AdvPreviewOpen` に合流して 1 日の進行とメイン画面操作を停止。
  - **確認用画像の撮影方法と完了条件 ①〜⑦ の確認状況**：
    - **撮影方法**：Unity 6000.3.26f1 エディタ上で `Unity_RunCommand`（MCP）から `TheaterDirector` を実際に生成して台本 `season_hanami_01`（17 行）を進行させ、`TheaterStage_RT`（1280×720）を `ReadPixels` → `EncodeToPNG()` で `ai/assets/T-028/unity_entered.png`（step 3 登場後）・`unity_seated_talk.png`（step 10 座って会話中・昼）・`unity_evening.png`（夕方）・`unity_night.png`（夜）へ保存。
    - ①台本 17 行完走：OK（`Full run finished=True, speeches=7, finalStep=17/17`）。
    - ②登場・シート左右着席・非重なり：OK（`unity_entered.png`・`unity_seated_talk.png` で確認、お弁当と相手との間隔も良好）。
    - ③口パク・表情変化：OK（話者のみ `IsTalking=True`、表情が台本どおり変化）。
    - ④立つと足が地面に戻る：OK（step 15〜16 後の結果画面時点で両キャラ `localPos.y == 0.000` を確認）。
    - ⑤昼・夕方・夜切替：OK（`unity_seated_talk.png`・`unity_evening.png`・`unity_night.png` で背景・光の変化と夜間の顔の視認性を確認）。
    - ⑥早送り（×3）・最初から・閉じるの 3 回繰り返し：OK（途中ステップで 3 回破棄・再生成・×3 進行しエラー 0）。
    - ⑦閉じたあとの後始末：OK（`Dispose` 後に `TheaterStageRoot`・カメラ・ライト・`AdvCharacterRoot`・`TheaterStage_RT`・`AdvFace_RT`・`AdvBrow_RT` すべて残存 0 を確認）。
    - ※エディタ Play モードでのデバッグメニュー押下・右上ボタン実クリック・閉じた後のメイン画面操作復帰の対話確認は未実施（コードと上記エディタ自動実行・4 枚実写で確認済み。Play モード／開発ビルドでの最終確認をお願いします）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 エディタでリコンパイル成功、`Unity_RunCommand` での全 17 行実行・画像撮影後に `Unity_GetConsoleLogs` でエラー 0 件・警告 1 件（既存の Unity AI Assistant Account API 警告のみ）を確認）
- CHANGES_NEXT.md：`- 3Dの劇の舞台（お花見）と、デバッグメニューから劇を再生する機能を追加`
- コミット：`T-028 3Dの劇：お花見の舞台を作り、台本を順に演じる仕組みと、デバッグメニューの「劇の再生」を足す`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`Assets/_Recovery/0 (3).unity`、`Assets/_Recovery/0 (3).unity.meta`）が残っていますが、ルールどおり本コミットには含めていません。

---

## 2026-12-23 T-029 劇のキャラの前髪の輪郭線と、服の首元に出る薄い跡を直す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvToon.shader`、`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvFace.shader`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Resources/Adv/adv_w05.fbx.meta`、`ai/assets/T-029/`（指示役配置の素材・見本および撮り直した `unity_bust_normal.png`・`unity_full_normal.png`）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（ファイル置き換え）**：T-027 コミット（`cd2f6ef`）以降に現行ファイルの変更が無いことを `git diff` で確認したうえで、`ai/assets/T-029/` の `SoccerLifeAdvToon.shader`・`SoccerLifeAdvFace.shader`・`AdvCharacter.cs` で同名ファイルを置き換えた（`.meta` は未変更、BOM なしを維持）。
  - **手順 2（FBX 読み取り設定）**：`Assets/SoccerLife/Resources/Adv/adv_w05.fbx.meta` の `isReadable: 0` を `isReadable: 1` に変更（BOM なしを維持）。Unity エディタ上で `AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate)` 後に `ModelImporter.isReadable == True`、および実行時に `adv_hair_smooth` が生成されて `_UseSmoothNormal == 1`・`_OutlineOuterPush == 0.015`・`_StencilRef == 1` が適用されることを確認。
  - **手順 3（中身）**：①髪の同位置頂点法線を角度重み平均して UV3 に格納し輪郭線押し出しのみに使用（塗り法線は不変）、②髪の面描画でステンシル 1 を書き込み `OUTLINE_OUTER` パス（`Comp NotEqual`）で髪の面の外側のみ `0.015` 手前へずらして描画（体は `_OutlineOuterPush = 0` のまま）、③顔の板のみ `_BottomFade = 0.06` で UV 下端を透明フェード（顔パーツ合成時は既定値 `0` のまま）。
  - **確認用画像の撮影方法**：起動中の Unity 6000.3.26f1 エディタに対して Unity MCP の `Unity_RunCommand` から `new AdvStage(1)` を生成し、`SetExpression("normal")`・`TickAndRender(0f)` で本物の `AdvStage_RT`（1024×1024 透明背景）へ描画した結果を `ReadPixels` → `EncodeToPNG()` で `ai/assets/T-029/unity_bust_normal.png`（寄り：`SetFullBody(false)`）および `ai/assets/T-029/unity_full_normal.png`（全身：`SetFullBody(true)`）へ保存（撮影後に `AdvStage.Dispose()` で破棄）。あわせて金髪（`HairPresetColors[2]`）も一時出力して目視確認した。
  - **完了条件 ①〜⑤ の目視確認**：
    - ①前髪が線の色に塗りつぶされていない：OK（寄り・全身ともハイライトと明暗 2 段階が正常に描画）。
    - ②毛先と線の間に目立つ肌色のすき間がない：OK（前髪の毛先全体に沿って滑らかな輪郭線が連続し、ちぎれやすき間なし。ほお横の細い浮き線も出ていないため `_OutlineOuterPush` は `0.015` のまま変更していない）。
    - ③眉が前髪の下で薄く透けて見えるのは今までどおり：OK（前髪下の眉 70% 透けを維持）。
    - ④髪の色を変えると線の色も変わる：OK（金髪への切替で髪の輪郭線色および眉色が連動して変わることを確認）。
    - ⑤えりの下に薄い跡がなく、あごの下に段差も出ていない：OK（赤いシャツの首元に薄い跡が無く、あご下も自然）。
- Unity Console のエラー：0 件（Unity 6000.3.26f1 エディタで `Assembly-CSharp.dll` 再コンパイル成功、`Unity_RunCommand` で `AssetDatabase.Refresh`・シェーダー 3 種 `isSupported == True`・`AdvStage` 描画実行後、`Unity_GetConsoleLogs` でエラー 0 件・警告 1 件（既存の Unity AI Assistant Account API 警告のみ）を確認）
- CHANGES_NEXT.md：`- 劇の役者の前髪の輪郭線と服の首元の跡を修正`
- コミット：`T-029 劇のキャラの前髪の輪郭線と、服の首元に出る薄い跡を直す`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`Assets/_Recovery/0 (3).unity`、`Assets/_Recovery/0 (3).unity.meta`）が残っていますが、ルールどおり本コミットには含めていません。

---

## 2026-12-23 T-027 劇（ADV）用の細かい2頭身キャラを Unity に入れ、デバッグメニューで1体を出して表情・まばたき・口パクを確かめる（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/`（`adv_w05.fbx`、`adv_body.png`、`adv_hair_w05.png`、`AdvFaceParts.csv`、`AdvExpressions.csv`、`Face/*.png` 43 枚、`SoccerLifeAdvToon.shader`、`SoccerLifeAdvFace.shader`、`SoccerLifeAdvBrow.shader` および各 `.meta`）、`Assets/SoccerLife/Scripts/Adv/`（`AdvCharacter.cs`、`AdvFaceComposer.cs`、`AdvStage.cs`、`AdvTestController.cs` および各 `.meta`）、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-027/`（素材一式および確認スクリーンショット `unity_*.png` 8 枚）
- したこと：
  - **手順 1（素材取り込み）**：
    - `ai/assets/T-027/` から `adv_w05.fbx`・`adv_body.png`・`adv_hair_w05.png`・`AdvFaceParts.csv`・`AdvExpressions.csv`・`face/*.png`（43 枚）を `Assets/SoccerLife/Resources/Adv/`（顔部品は `Adv/Face/`）へ配置（`.blend`・`.py`・`README.txt`・`preview_expressions.jpg` は含めていない）。
    - `adv_w05.fbx.meta` は `char2` と同じく Rig=Generic（`animationType: 2`）・Avatar なし（`avatarSetup: 0`）・マテリアル非取り込み（`materialImportMode: 0`）に設定。
    - `Adv/Face/*.png.meta` 43 枚すべてをミップマップなし（`enableMipMap: 0`）・Clamp（`wrapU/V/W: 1`）・読み取り不要（`isReadable: 0`）に設定し、全 CSV 参照との照合（欠落 0 件）と全 `.meta` の GUID 重複 0 件を確認済み。
  - **手順 2（塗り：`SoccerLifeAdvToon.shader`）**：
    - Built-in ForwardBase で、Gamma プロジェクト（`m_ActiveColorSpace: 0`）でも Blender 試作（`adv.py`）と同じ Linear 空間計算（明暗 2 段階 `smoothstep ±0.03`・縁の光・裏返し輪郭線）になるよう実装。
    - 体：影色 `(0.88, 0.70, 0.74)`・境 `0.45`・縁 `0.10`・キー色塗り替え（遊んでいるクラブの `Color1st`/`Color2nd`・靴は黒）・輪郭線幅 `0.004`・色 sRGB `(0.55, 0.40, 0.34)`。
    - 髪：影色 `(0.62, 0.62, 0.84)`・境 `0.55`・縁 `0.12`・灰色テクスチャへの線形倍率（`SrgbToLinear(hair) / SrgbToLinear(150/255)`）・輪郭線幅 `0.006`・色 `髪色×0.66`・カメラ方向への微小手前オフセット（`_OutlineZOffset = 0.0015`）で額の肌色すき間を防止。
    - 光は専用 Directional Light（Layer 29 のみ、Blender 太陽 X 50°・Z -55° 相当 `(-0.627, -0.643, -0.439)`）を使用。
  - **手順 3（顔合成：`AdvFaceComposer.cs`・`SoccerLifeAdvFace.shader`・`SoccerLifeAdvBrow.shader`）**：
    - 1024×1024 の `RenderTexture` 2 枚（`AdvFace_RT`・`AdvBrow_RT`）を保持し、表情・まばたき・口パク段階が変わったときだけ `Graphics.DrawTexture` で描き直す（毎フレーム再描画しない）。
    - 顔の合成順は `face_base → 目 → 口 → しるし`（`AdvFaceParts.csv` の左上原点ピクセル座標）。`blush > 1.05`（ハート目 1.6）では `mark_blush` を重ねる（重複時は 1 回）。光を受けない `SoccerLife/AdvFace` で描画。
    - 眉は `brow_dy` だけ上下にずらして合成し、髪のあと（`renderQueue = 2030`）に `SoccerLife/AdvBrow` で 2 パス描画（1 パス目 `ZTest LEqual` 100%、2 パス目 `ZTest Greater` で前髪に隠れた部分のみ 70% 透過、色は `灰色/127.5 × (髪色×0.65)`）。
  - **手順 4（表情・まばたき・口パク・待機・立ちポーズ：`AdvCharacter.cs`）**：
    - `AdvExpressions.csv` から表情 13 を読み込み `SetExpression(id)` / `SetExpressionIndex` に対応。
    - まばたき：`can_blink == 1` の 5 表情のみ 2.5〜5.0 秒ごとに 0.12 秒 `eyes_closed` に切り替え、`can_blink == 0` の 8 表情では動かさない。
    - 口パク：`Say(text)` で 0.06 秒/文字の文字送り中、0.08 秒ごとに `talk_<talk>_0〜3` を 0/3 連続抑制つきでランダム選択、句読点（`、``。``！``？``…`）では 0（閉じ）、終了後に表情の口へ戻す。
    - 立ちポーズ（`upperarm ±28°`・`forearm -18°`・`head 4°`・`spine -6°`）、呼吸（`spine ±1°`・約 2.6 秒周期）と頭の小さなゆれ、会話中のはずみ（上下リフト）を実装。
  - **手順 5（専用ステージ：`AdvStage.cs`）**：
    - 専用レイヤー 29・専用カメラ（85mm 相当 FOV `23.91°`、胸から上の寄り／全身の 2 切替）・専用ライト（Layer 29 のみ、影なし）・1024×1024 透明背景 `RenderTexture`（`AdvStage_RT`）を生成し、他カメラおよびシーン既定ライトから Layer 29 を除外（メイン画面 3D の Layer 30 カメラ・ライト・影設定には影響しない）。未使用時は何も作らない・描かない。
  - **手順 6（デバッグメニュー・操作 UI：`AdvTestController.cs`・`Main3DHook.cs`・`GameRunner.cs`）**：
    - デバッグメニューの「3D負荷テスト」の下に見出し「劇（3D）」と「劇のキャラを表示（開始／終了）」を追加（開発ビルド限定）。
    - 表示中は右半分にキャラ、左下に操作パネル（「表情 ◀ ▶」＋現在表情名、「口パクを試す」＋白四角吹き出し、「髪色切替（茶・黒・金・赤茶・灰）」、「寄り／全身」、「閉じる」）を IMGUI で描画。
    - 開いている間は `GameRunner` の `DayGaugePaused`・AUTO 日送り・`BeginDayAdvance`・日送りボタンおよびメイン画面 3D カメラ操作／キャラタップを停止し、1 日の進行を止める。
  - **手順 7・8・完了条件の確認状況**：
    - 名前の衝突なし、編集した既存ファイル（`GameRunner.cs` BOM なし・`Main3DHook.cs` BOM なし・`CHANGES_NEXT.md` BOM あり）の BOM 変更なし。
    - ①②⑤⑥（体・髪・顔・眉のずれなし、輪郭線、クラブカラー、表情の見た目、前髪下の眉透け、髪色＋眉色連動、寄り／全身）は、確認用スクリーンショット 8 枚（`ai/assets/T-027/unity_bust_normal.png`・`unity_full_normal.png`・`unity_bust_smile.png`・`unity_bust_surprise.png`・`unity_bust_heart.png`・`unity_bust_coldsweat.png`・`unity_bust_rage.png`・`unity_bust_gold_sparkle.png`）で `preview_expressions.jpg` との一致を含め目視確認済み。
    - ③まばたき・④口パク・⑦閉じ後の後始末およびデバッグメニューからの Play モード操作はコード精査で確認済み（エディタ Play モードでの対話操作確認は、Unity MCP 未接続のため本セッションでは未実施。実機／エディタ Play モードでの最終確認をお願いします）。
- Unity Console のエラー：確かめられなかった（Unity MCP 未接続のためエディタ Console は直接確認できず。代わりに Unity 6000.3.26f1 付属の Roslyn `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリを Editor ビルド・Android Player ビルドの両条件でコンパイルし、エラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 劇の役者になる細かい2頭身キャラを追加し、デバッグメニューで表情を確かめられるように追加`
- コミット：`T-027 劇（ADV）用の細かい2頭身キャラを Unity に入れ、デバッグメニューで1体を出して表情・まばたき・口パクを確かめる`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`Assets/_Recovery/0 (3).unity`、`Assets/_Recovery/0 (3).unity.meta`）が残っていますが、ルールどおり本コミットには含めていません。

---

## 2026-12-22 T-026 3Dのメイン画面：カメラを引くとスタジアムの見た目が壊れるのを直し、道で動けなくなるキャラを直し、角度の最初を「低め」にする（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-026/verify_d50_a25.png`、`ai/assets/T-026/verify_d180_a25.png`
- したこと：
  - **手順 1（スタジアムの見た目が壊れる原因の調査・切り分け結果）**：
    - 原因の主因は **(a) 深度バッファの精度不足による Z ファイティング**、副因は **(b) 影の距離過大によるシャドウ解像度低下・アクネ**（(c) カリング欠けではない）。
    - `site_lv1`〜`site_lv3` のスタジアム部品の段差を実測したところ、`concourse (+0.015〜0.020)` vs `apron (+0.030)` が差 **0.010〜0.015**、`seat` vs `aisle` が差 **0.020**、`apron (+0.030)` vs `pitch_surface (+0.060)` が差 **0.030**、`site3d_ground (-0.030)` vs `concourse (-0.015〜-0.020)` が差 **0.010〜0.015** と非常に薄く重なっていた。
    - Windows エディタ（DirectX 11 Reversed-Z）では綺麗に見える一方、カメラが `nearClipPlane = 0.1f`・`farClipPlane = 600f`（比 1:6,000）のままだったため、Android（OpenGL ES 非 Reversed-Z 24bit 深度バッファ）でカメラを引くと 1 深度ステップ幅が距離 140 で `0.0215`、距離 180 で `0.0315` まで悪化し、上記の段差（`0.010〜0.030`）を上回って床・スタンド座席・ピッチ白線が激しく Z ファイティングする状態だった。また `shadowDistance` が距離 180・×1.5 で `315` まで伸び、`near = 0.1` と相まってシャドウマップ解像度が粗くなっていた。
  - **手順 2（深度・影・重なり面の修正）**：
    - `PlaceSiteCamera()` で `_cam.nearClipPlane = Mathf.Max(0.3f * _unit, SiteDistance * _unit * 0.2f)`（距離 50→10、70→14、100→20、140→28、180→36）、`_cam.farClipPlane = (SiteDistance + 200f * SiteExpand) * _unit`（×1.5 で 350〜480）に変更し、`ResetCameraPose()` で `nearClipPlane = 0.1f` へ戻すようにした。
      - これにより Android 24bit 深度分解能が **100〜360 倍向上**（距離 180 でも `0.03153 → 0.000088`）、`far / near` 比は 13.3〜35.0 に収まる。距離 50・角度 25° でも手前キャラ頭（カメラ距離 23.5）に対し `near = 10.0` で余裕 13.5 あり切れないことを数値検証＋エディタ実写（`ai/assets/T-026/verify_d50_a25.png`）で確認済み。
    - `ApplyLighting()` で `QualitySettings.shadowDistance = Mathf.Min((SiteDistance + 75f * SiteExpand) * _unit, 265f * _unit)`、`_light.shadowBias = 0.08f`、`_light.shadowNormalBias = 0.5f` に調整。解像度は `ShadowResolution.Medium`・`shadowCascades = 1` のまま維持したため、描画負荷・fps は悪化しない（むしろ `near` 引き上げと `shadowDistance` 上限によりシャドウ実効密度が改善）。距離 180・角度 25° のスタジアム・影もエディタ実写（`ai/assets/T-026/verify_d180_a25.png`）で確認済み。
    - FBX は変えず読み込み後に重なり面を微小オフセット：`site3d_ground` を `y = -0.15 * _unit`（旧 `-0.03`）、`apron` / `st2_apron` を `+0.02 * _unit`、`pitch_surface` / `st2_pitch` / `pr2_pitch` を `+0.05 * _unit` 浮かせて各層を 0.03〜0.13 以上分離。
  - **手順 3（道で動けなくなるキャラの修正）**：
    - 原因分析：コード確認の結果、2D の目標待ち（`Stationary`）とは別に、①同方向（`dot >= -0.5`）の相手にも交差譲り停止（0.6 秒）が連続発動して A→B→C で連鎖停止するケース、②道の端で右へ横ずれした先が `ClampToWalkArea` で戻されて相手と壁に挟まり進めないケース、③メイン画面キャラに詰まり監視が無かったことが原因だった。
    - `MainActor` に `StuckTimer`・`GhostTimer` を追加。目標から `0.4` より遠く・`Stationary` でもないのに実移動速さ `0.3 /s` 未満（譲り停止中を含む）が `2.0` 秒続いたら、`1.5` 秒間だけよける・譲る・押し離し（`ResolveMainOverlaps`）をやめて他キャラをすり抜けて前進させ、元に戻す。抜け出し時に `RecordCrowdEvent("stuck", ...)`（開発ビルドのみ）で名前・画面内外・残り距離・止まっていた秒数を記録。
    - 横ずれ先が `ClampToWalkArea` で道の外から戻される場合は反対側（左）を優先し、それでもクランプで現在位置に重なって前進できない場合は `SideOffset = 0` で目標方向へ寄せるように修正。さらに同方向追従（`dot >= 0.7`）では交差譲り停止を発動しないようにした。
    - 目標に着いて立っているだけのキャラ（`Stationary`）は従来どおり動かさない。シミュレーションでデッドロック状態でも `2.02` 秒で `stuck` 発動・すり抜け脱出することを確認済み。
  - **手順 4（角度の初期値を低め 25 度に変更）**：
    - `Main3DDefaultAngle` を `35f → 25f` に変更（すでに `main3d_angle` を保存済みの人はそのまま）。
  - **手順 5・6（確認・検証）**：
    - 名前の衝突なし、`Main3DLoadTest.cs` の BOM なしを維持。
    - **エディタ Play モードでの 20 日進行目視確認（③ `stuck` 実数・④ PlayerPrefs クリア後の MENU 確認）**：未実施（Play モードおよび Android 実機での最終確認をお願いします）。①②のカメラ距離 50・180 × 角度 25° でのスタジアム・手前キャラ・影はエディタレンダリング実写 2 枚（`ai/assets/T-026/`）および数値計算で確認済み。fps 悪化要因（解像度・カスケード増加等）は追加していないため負荷増なし。
- Unity Console のエラー：0 件（`Unity_RunCommand` で `AssetDatabase.Refresh()` 実行後、`Unity_ReadConsole` でエラー 0 件・既存の Unity AI Assistant の Account API 警告 1 件のみを確認。あわせて Roslyn `csc.dll` でも `SoccerClub`・`Assembly-CSharp` 両アセンブリのエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 3Dのメイン画面で、カメラを引くとスタジアムの見た目が崩れるのと、キャラが道で動けなくなるのを修正し、カメラの角度の最初を低めに変更`
- コミット：`T-026 3Dのメイン画面：カメラを引くとスタジアムの見た目が壊れるのを直し、道で動けなくなるキャラを直し、角度の最初を「低め」にする`
- 気になったこと：
  - `Assets/Scripts/UI/ClubDialogView.cs`（本タスクの範囲外）に、`Main3DHook.GetMainAngle == null` のときのフォールバック値 `PlayerPrefs.GetFloat("main3d_angle", 35f)` が残っています（実行時は常に `Main3DLoadTest` が `Main3DHook.GetMainAngle` を登録するため初回から 25 度になりますが、必要なら別タスクで 25f に揃えてもよいです）。

---

## 2026-12-22 T-025 3Dのメイン画面を通常のビルドでも使えるようにし、MENU に表示の設定（2D/3D・カメラの距離・角度）と、10分の負荷の測定を足す（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/ClubDialogView.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（`Crowd3D.cs` は変更なし）
- したこと：
  - **手順 1（通常ビルド対応・遅延生成・非表示中のカメラ停止と影設定復帰）**：
    - `Main3DLoadTest.Boot()` の `Debug.isDebugBuild` 制限を外し、通常ビルドでも起動するよう変更（`RuntimeInitializeLoadType.BeforeSceneLoad` にして `GameRunner.Boot` の `AttachSession` より確実に先にフック登録されるようにした）。
    - 起動直後（2D モード）では `Awake()` で `PlayerPrefs` 読み込みと `Main3DHook` 登録だけを行い、カメラ・光・RenderTexture・3D 敷地・3D キャラは 3D メイン画面を使うとき（または開発ビルドで負荷テスト開始時）に初めて生成する。3D→2D 切替時の `ExitMainMode()` でも敷地・キャラ・RenderTexture・カメラ・光を破棄する。
    - 開発ビルド限定機能（`SetCount`・`SetSite`・負荷テスト FPS 帯・出入り記録・`[Crowd3D]` ログ・10 分負荷測定・デバッグメニュー等）に `Debug.isDebugBuild` ガードを配置し、通常ビルドでは一切出ないことを確認。
    - `SaveOriginalRenderSettings` / `RestoreOriginalRenderSettings` で環境光と影設定（`shadowDistance`・`shadowCascades`・`shadowResolution`）の元値を保存し、試合・会議室・クラブ選択・バックグラウンド（`OnApplicationPause`）など 3D メイン画面を描いていない間は `SuspendMain3DRender` でカメラ・光を停止して影・環境光設定を元に戻し、メイン画面に戻ったら `ResumeMain3DRender` で即座に復帰（`DrawWorld` 復帰フレームで即時レンダリング）するように実装。
  - **手順 2（MENU に「表示の設定」を追加）**：
    - `ClubDialogView.cs` の `DrawMenu` 右カラム（音量の下、`x=1192..1632, y=398..688`、左側の施設ボタンと隙間 44px・下余白 132px で重なりなし）に「表示の設定」を追加し、`GameRunner.SetMainView3D`（`ToggleMainView3D` と共通化）・`Main3DHook`（`GetMainDistance`/`SetMainDistance`/`GetMainAngle`/`SetMainAngle`）と接続：
      - メイン画面：`2D` ／ `3D`（現在側を明るく表示、`Main3DHook.CreateCrowd == null` なら 3D ボタン無効）。`PlayerPrefs` `main_view_3d` に保存。
      - カメラの距離：`近い（70）` ／ `ふつう（100）` ／ `遠い（140）`。`PlayerPrefs` `main3d_distance` に保存。ピンチで変えた中間値（差 0.5 以上）のときはどのボタンも明るくしない。
      - カメラの角度：`低め（25）` ／ `ふつう（35）` ／ `高め（45）`。`PlayerPrefs` `main3d_angle`（既定 35）に保存し、メイン画面専用 `_mainAngle` として負荷テストの `_tiltIdx` とは分離。
      - 2D のときは距離・角度ボタンを薄く表示して押せないように制御。
  - **手順 3（10 分の負荷測定・開発ビルド限定）**：
    - `GameRunner.cs` のデバッグメニュー「3Dメイン画面」に `"10分の負荷を測る（開始／中止）"` を追加（3D メイン画面で開始、測定中は 2D でも中止可能）。
    - `Main3DLoadTest.cs` に 600 秒測定（`ToggleBench10Min` / `TickBench10Min` / `FinishBench10Min` / `DrawDebugOverlay`）を実装。測定中は左上に「測定中 残り m:ss」（別画面中は一時停止表示）を小さく出し、試合・会議室・バックグラウンド等の時間は除いた時間へ分離（`OnApplicationPause` の実経過秒も除外時間へ加算）。
    - 10 分完了後に平均 FPS・1% low・最遅フレーム ms・電池の残り（開始→終了と差分）・電池の状態（充電中か）・除いた時間・端末名（`SystemInfo.deviceModel`）を画面中央のパネルに表示（タップで閉じる）し、`Application.persistentDataPath/load10min_log.txt` へ 1 行追記（日本語フォントに `JapaneseFont.Resolve()` を適用）。
    - `GameRunner.DrawGameGui()` の最前面で `if (Debug.isDebugBuild) Main3DHook.DrawDebugOverlay?.Invoke();` を呼び、全画面で経過・結果パネルを描画。
  - **手順 4・5（確認・検証）**：
    - 名前の衝突なし、編集した 4 つの C# ファイル（`Main3DLoadTest.cs`・`Main3DHook.cs`・`GameRunner.cs`・`ClubDialogView.cs`）すべて BOM なしを維持。
    - MENU 右カラムの座標と余白を数値検証（重なり 0）。
    - **エディタ Play モードでの目視確認（①〜⑥）**：未実施（Play モードおよび開発ビルド／通常ビルド実機での確認をお願いします）。
- Unity Console のエラー：0 件（`Unity_RunCommand` で `AssetDatabase.Refresh()` 実行後、`Unity_ReadConsole` でエラー 0 件・既存の Unity AI Assistant の Account API 警告 1 件のみを確認）
- CHANGES_NEXT.md：`- MENU に表示の設定（メイン画面の2D/3D、カメラの距離と角度）を追加し、3Dのメイン画面を通常のビルドでも使えるように追加`
- コミット：`T-025 3Dのメイン画面を通常のビルドでも使えるようにし、MENU に表示の設定（2D/3D・カメラの距離・角度）と、10分の負荷の測定を足す`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/build_lv2.py`）がありますが、本コミットには含めていません。

---

## 2026-12-22 T-024 デバッグメニューを整理する（見出しを押して開く形・はみ出したらスクロール・3D の項目を分けて古い項目を消す）（作業役）
- 変えたファイル：`Assets/Scripts/UI/DebugMenuView.cs`、`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（見出しを押して開く形）**：
    - `DebugMenuView.cs` に `_openSection` を追加し、メニューを開いた直後は見出しのみ（6 つ）を並べる形に変更。
    - 見出しを押すとその見出しの項目だけが下に開き、ほかの見出しは閉じる（同じ見出しを再タップすると閉じる）。見出しの右側に `▶ <件数>`（閉）／`▼ <件数>`（開）を表示。
    - 最後に開いていた見出し `_openSection` は、メニューを閉じても（ゲーム終了まで）保持する。
  - **手順 2（はみ出したらスクロール）**：
    - `PanelRect` で画面上下（`VerticalEdgeInset` 込み）に 24px ずつ余白を残し、かつデバッグボタンの上に収まる高さ（1920×1080・2400×1080 で最大高さ 956、上端 24〜下端 980）を上限に設定。横位置も `HorizontalEdgeInset` を考慮して 2400×1080 の画面外にはみ出さないように調整（幅 440、長いラベルは `DrawFittedLabel` で 22→15px に自動調整）。
    - コンテンツがビューポートを超えるとき（季節 9 項目・3D負荷テスト 9 項目など、`contentHeight=904 > viewH=876`）、`GUI.BeginGroup` 内で上下ドラッグおよびマウスホイールによるスクロールに対応。
    - ドラッグ移動距離が 16（`DragThreshold`）を超えたらドラッグ扱いとし、指を離しても見出し・項目を選ばない（押し間違い防止）ように実装。スクロール可能なときは右端に幅 5px の細いスクロールバー（トラック＋現在位置のつまみ）を表示。
    - メニュー外のクリックで閉じる動きは従来どおり維持（パネル内からのドラッグで指が外に出た場合は誤閉じしない）。
  - **手順 3（3D の項目を分けて古い項目を削除）**：
    - `GameRunner.cs` の `SetupDebugMenu` で見出しを **補強・移籍(2) → スポンサー(1) → スキル(2) → 季節(9) → 3Dメイン画面(3) → 3D負荷テスト(9)** の順に整理。
    - 新見出し「3Dメイン画面」に「メイン画面 2D⇔3D を切替」「3D：施設のレベルを切替（1→10→25→81→1）」「3Dキャラの出入りの記録を表示」の 3 項目を配置。
    - 「3D負荷テスト」に指定の 9 項目（Lv1〜3＋45体、見た目切替、クラブ色切替、敷地拡大、飾りダミー、カメラ距離切替、負荷テスト終了）を配置し、「キャラの新旧」「キャラの倍率」「見下ろす角度」の 3 項目をメニューから削除（`Main3DLoadTest.cs` 内の `RunSite(11/12/13)` 処理は未変更）。
  - **手順 4・5（確認・検証）**：
    - 名前の衝突なし、編集した 2 ファイル（`DebugMenuView.cs`・`GameRunner.cs`）の BOM 変更なし（いずれも BOM なし）を確認。
    - 1920×1080・2400×1080・2048×1536 で全見出し（閉／各開）のパネル座標・高さ・スクロール量を数値検証し、全解像度で上下 24 以上・左右画面内に収まり、季節(9)・3D負荷テスト(9) は `maxScroll=28` でスクロール可能、他見出しはスクロール不要で収まることを確認済み。
    - **エディタの Game ビュー Play モードでの目視操作確認（①〜⑤）**：未実施（Play モード・実機での確認をお願いします）。
- Unity Console のエラー：0 件（`Unity_RunCommand` で `AssetDatabase.Refresh()` 実行後、`Unity_ReadConsole` でエラー 0 件・既存の Unity AI Assistant の Account API 警告 1 件のみを確認）
- CHANGES_NEXT.md：`- デバッグメニューが長くて選べない項目があったのを、見出しを押して開く形とスクロールに変更`
- コミット：`T-024 デバッグメニューを整理する（見出しを押して開く形・はみ出したらスクロール・3D の項目を分けて古い項目を消す）`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/build_lv2.py`）がありますが、本コミットには含めていません。

---

## 2026-12-22 T-023 3Dのメイン画面：施設ごとに段階1〜3を切り替え、建物をタップしたらダイアログを開く（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（`Crowd3D.cs`・FBX は変更なし）
- したこと：
  - **手順 1（施設ごとの段階 1〜3 切替・メイン画面モード専用）**：
    - `Main3DLoadTest.cs` に `LoadMainSites`・`ApplyFacilityStages`・`SyncMainFacilityStages` を追加。3D 負荷テスト（`LoadSiteCore`）は従来どおり敷地全体のまま残し、メイン画面モードでは `site_lv1`・`site_lv2`・`site_lv3` の 3 つを同じ位置 `(0,0,0)`・同じ大きさ（`site_lv1` から算出した倍率で統一）で `_site` 配下に読み込み、道・広場・木は `site_lv1` のみ表示、4 施設はそれぞれの段階の部品だけを表示し他段階は `SetActive(false)` で非表示化。
    - 段階のしきい値：スタジアム（`FacilityKind.Stadium`）＝Lv1〜20 段階 1 / 21〜80 段階 2 / 81〜 段階 3、練習場（`TrainingGround`）・トレーニング室（`TrainingFacility`）・クラブハウス（`Clubhouse`）＝Lv1〜9 段階 1 / 10〜24 段階 2 / 25〜 段階 3。
    - `Main3DHook.SyncMainFacilities` を追加し、`GameRunner.DrawGameGui` でメイン画面を描くたびに（および `SyncMainScreen` でも）施設の Lv を確認し、段階が変わった施設だけ部品を入れ替えるように実装。
    - `FixTextures`・`FixMaterials`・`ApplyToon`（`GetComponentsInChildren<Renderer>(true)`）・`ApplySiteExpand`（施設×段階ごとの中心を `_siteStageGroupCenters` に保持して非表示部品も含めて ×1.5 展開）を 3 敷地すべてに適用。クラブハウス正面の扉座標（`_clubhouseDoorByStage`）も段階 1〜3 ごとに保持し、`ClubhouseEntranceBlender()` が現在表示中の段階の扉前を返すように変更（×1.5 での扉座標：段階 1 `(-18.25, 49.53)` / 段階 2 `(-19.04, 48.75)` / 段階 3 `(-19.00, 47.22)`）。
    - **施設の段階組み合わせごとの三角形数**（道・広場 60 ＋ 木 3,158 ＝ 共通 3,218、＋地面 Quad 2 三角形）：
      - 1-1-1-1（ス1・練1・ト1・ク1）：**7,858**（地面込 7,860）
      - 1-2-2-2（ス1・練2・ト2・ク2）：**8,682**（地面込 8,684）
      - 2-2-2-2（ス2・練2・ト2・ク2）：**8,658**（地面込 8,660）
      - 3-1-1-1（ス3・練1・ト1・ク1）：**12,886**（地面込 12,888）
      - 3-3-3-3（ス3・練3・ト3・ク3）：**17,616**（地面込 17,618）
    - 全 3×3×3×3＝81 通りの組み合わせで ×1.0 / ×1.5 / ×2.0 すべて建物同士の重なり 0 件を数値検証で確認済み。
  - **手順 2（3D 建物のタップ・押下ハイライト・ダイアログ起動）**：
    - `Main3DHook.UpdateMainCamera` に `canTapBuilding` 引数を追加し、`Main3DHook.OnBuildingTapped`（`Action<FacilityKind>`）を新設。
    - `TryGetBuildingScreenRect`・`HitMainBuilding` を追加：4 施設の現在表示中部品の `Bounds` 8 頂点を 3D カメラでメイン画面座標（1920×1080）の四角へ投影し、重なった場合はカメラに近い（`depth` が最小の）施設を選択。
    - タップ（16 以下で離したとき・ピンチやスライドでないとき）がキャラ・吹き出し・拾えるアイコン・UI に当たらず、キャラ詳細・ダイアログ・関係イベント・デバッグメニューが開いていないとき（2D と同じ条件）に `OnBuildingTapped` を発火し、`GameRunner.OnMain3DBuildingTapped` から `OpenPlace(PlaceKind(kind))` でダイアログを開く。`PlaceKind` に `FacilityKind.TrainingFacility → ClubDialogView.Kind.Training`（トレーニング室→練習場のダイアログ）を追加。開いた同フレームの `ClosePlaceOnOutsideClick` で即閉じしないよう `_buildingOpenedFrame` ガードを追加。
    - 押下ハイライト（`SetBuildingHighlight`）：押している間、その施設の表示中レンダラー各マテリアルスロットに `MaterialPropertyBlock` で `_Color` を 1.15 倍明るく適用し、離したとき・指が外れたとき・スライド/ピンチ開始時・キャンセル時に `SetPropertyBlock(null)` で復帰（共有マテリアルは汚さず、名前・グレードの札も出さない）。
  - **確認用デバッグ項目（開発ビルド限定）**：
    - `GameRunner.cs` のデバッグメニュー「3D負荷テスト」に `"3D：施設のレベルを切替（1→10→25→81→1）"` を追加（Lv1: 1-1-1-1 → Lv10: 1-2-2-2 → Lv25: 2-3-3-3 → Lv81: 3-3-3-3 → Lv1）。
  - **手順 3・4（確認・検証）**：
    - 名前の衝突なし、編集した C# 3 ファイル（`Main3DLoadTest.cs`・`Main3DHook.cs`・`GameRunner.cs`）の BOM 変更なし（いずれも BOM なし）を確認。
    - Unity エディタ上で `AssetDatabase.Refresh()` による再コンパイル成功＋Console エラー 0 件を確認。また Roslyn `csc.dll` でも `SoccerClub`・`Assembly-CSharp` 両アセンブリのビルド（エラー 0 件・警告 0 件）を確認済み。
    - **エディタ Play モードでの目視確認（①〜⑤）**：未実施（Play モードの実操作・端末での目視確認をお願いします。②×1.5 での重なり無しと段階しきい値は全 81 通り数値検証済み）。
- Unity Console のエラー：0 件（`Unity_RunCommand` で `AssetDatabase.Refresh()` 実行後、`Unity_ReadConsole` でエラー 0 件・既存の Unity AI Assistant の Account API 警告のみを確認。あわせて Unity 6000.3.26f1 付属 Roslyn `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリのエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 3Dのメイン画面で、施設ごとのレベルに合わせて建物を3段階で出し、建物をタップしてダイアログを開けるように追加`
- コミット：`T-023 3Dのメイン画面：施設ごとに段階1〜3を切り替え、建物をタップしたらダイアログを開く`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/build_lv2.py`）がありますが、本コミットには含めていません。

---

## 2026-12-22 T-022 3Dのメイン画面：画面の中でキャラが消える原因を端末で見つけられるようにし、扉で消える見せ方と、向かい合ったときに譲る動きを足す（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Scripts/Crowd3D.cs`、`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（端末での原因特定ログ＆画面左上 6 件表示・開発ビルドのみ）**：
    - `Main3DLoadTest.cs` の `RecordCrowdEvent` にて、`Debug.Log` に加えて `Application.persistentDataPath/crowd3d_log.txt` へ 1 日ぶん・最大 2,000 行（超過時は古い行から削除）で保存するように変更。
    - デバッグメニュー「3D負荷テスト」に `"3Dキャラの出入りの記録を表示"`（`Main3DHook.RunSite(18)`）を 1 行追加。オンのあいだ画面左上（上の情報カードの下 `y=184 * k`）に直近 6 件の「時刻・名前・理由・画面内/画面外」を小さく表示（`DrawCrowdLogOverlay`）。
    - 出入り以外の見えなくなり方（60u 超の大移動 `warp`、閉鎖期間の全員非表示 `hide_cast`、敷地作り直し `rebuild_site`、全キャラ破棄 `clear_actors`）も理由つきで 1 行ずつ記録。
  - **手順 2（考えられる原因 (a)〜(c) のコード調査結果と修正）**：
    - **(a) クラブハウスの扉が画面内に見える件**：**該当**。クラブハウス扉の前（`toGate <= 1.5 * _unit`）で即 `Destroy` していたため、画面内でぱっと消えて見えていた → 手順 3 の 0.4 秒扉アニメーションで修正。
    - **(b) 30 より遠くへ写されたときの瞬間移動**：**該当**。`SyncMainScreen` に `if (diff.magnitude > teleportDist) { tr.position = target; }`（`teleportDist = 30 * _unit`）が残っており、2D の区域切替・ゲート通過・`BeginStand` 等で距離が 30 を超えると画面内でワープして見えていた → 30 での瞬間移動を廃止し、通常時も最大 2.5 倍速で歩いて追いかけるように変更。60u 超のときのみ、前後とも画面外なら移設、画面内なら `WarpOut`（0.3 秒で `1→0.2` 縮小）→ 移動 → `WarpIn`（0.3 秒で `0.2→1` 拡大）で移すように修正（いずれも `warp` ログ記録）。
    - **(c) 2 秒以内の短い出入り**：**該当（起こりうる）**。作ってから 2 秒以内に帰ることになった人は即消しせずその場から入口へ歩かせ（`BeginMainActorExit`）、消してから 2 秒以内にまた来た人は `_recentDespawns` に記録した消去位置から再出現させて歩かせる（`再出現(2秒以内)` ログ記録）ように修正。
  - **手順 3（扉で消える・出てくる見せ方）**：
    - `ActorState` に `EnteringDoor`・`ExitingDoor` を追加。入口到着時は 0.4 秒かけて扉の奥（クラブハウスは建物の奥 `+_back`、道の左端は敷地の外 `-right`）へ 1 歩ぶん（`3.2 * _unit`）進みながらスケール `1.0 → 0.2` にして消去。来るときも逆に、扉の奥から 0.4 秒かけて `0.2 → 1.0` に拡大しながら 1 歩出てきてから歩き出すように実装。
  - **手順 4（向かい合ったときに譲る動き・メイン画面モードのみ）**：
    - `Crowd3D.cs` で `SetFrozen`・`SetSlow`（吹き出し・拾えるアイコン）・`BeginStand`/`ReleaseStand`（関係イベント向き合い）の id を追跡し、`SetMainPinnedActors` で `Main3DLoadTest` へ連携。
    - `StepActiveActorsWithYield` を追加：1.5 秒以内に半径の和（`sumR`）より近づく相手を先読みし、①正面に近い（角度差 > 120 度：`Dot < -0.5`）ときは 2 人とも自分の右へ横ずれ（最大 `sumR * 1.2`、すれ違い後 1 秒で復帰）、②横から来るときは `StableHash(id)` 順（`Random` 不使用）で後の人が 0.6 秒停止して先を通す、③よけ中は 2D 位置から最大 `sumR * 2.0` まで離れてよい、④立ち止まっている人・吹き出し・向き合い中の人の前では歩いている側だけが回り込み、止まっている人は動かさない（`ResolveMainOverlaps` でも `Stationary` 側は一切押さない）。
  - **手順 5・6（確認・検証）**：
    - 名前の衝突なし、編集した既存 C# 3 ファイル（`Main3DLoadTest.cs`・`Crowd3D.cs`・`GameRunner.cs`）の BOM 変更なし（いずれも BOM なし）を確認。
    - 数値シミュレーションで、正面対向の 2 人が `sumR=4.21` に対し最小間隔 `4.61` ですれ違い 1 秒後にレーン復帰すること、決定論的交差優先の非対称性、扉スケール `1.0→0.2` / `0.2→1.0` を確認（`ALL_OK`）。
    - **エディタ Play モードでの目視確認（①〜④）**：`Unity_RunCommand` 未接続のため未実施（端末・エディタでの確認をお願いします）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 1 件（既存の Unity AI Assistant のみ）を確認。`Unity_RunCommand` 未接続のためエディタ再コンパイルの代わりに Unity 6000.3.26f1 付属 Roslyn `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリをビルドし、エラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 3Dのメイン画面で、キャラが画面の中で消えて見えるのと、向かい合ったキャラが押し合うのを修正`
- コミット：`T-022 3Dのメイン画面：画面の中でキャラが消える原因を端末で見つけられるようにし、扉で消える見せ方と、向かい合ったときに譲る動きを足す`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/build_lv2.py`）がありますが、本コミットには含めていません。

## 2026-12-22 T-021 3Dのメイン画面：帰る選手が入口に着く前に消えないようにし、作る・消すのログを足す（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Scripts/Crowd3D.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（入口までの距離で最大時間を計算）**：固定の `MainExitMaxSeconds = 8f`（および `MainEnterMaxSeconds = 10f`）を廃止し、経由点込みの実道のりを求める `ExitPathDistance`・`EnterPathDistance` と `CalcTransitMaxSeconds` を追加。帰り始めた（来始めた）時点で `道のりの長さ ÷ 速さ ＋ 3秒`（上限 `40秒`）を `MainActor.MaxStateSeconds` として保持し、入口から `1.5 * _unit` 以内に着いたら即消去するように変更。
  - **手順 2（出入り速度をふつうの 2.5 倍へ）**：`MainExitSpeedScale` を `1.4f` → `2.5f` に変更し、`Exiting` と `Entering` の速さをふつうのメイン画面歩行速さ（`Speed * CharScale * NewModelSpeed * 1.8 = 9.072 /s`）の `2.5` 倍（`22.68 /s`）に引き上げ（足振りは実移動距離連動のためそのまま合う）。
  - **手順 3（2D との時間ずれの扱い）**：帰り途中で再び在席になった場合はその場から `Entering` へ U ターンし、帰り途中に 2D 側の一覧から消えても入口到着（または `MaxStateSeconds`）まで歩かせる挙動を維持。
  - **手順 4（開発ビルド専用 `[Crowd3D]` ログ）**：`Crowd3D.Tick` から `stageSquadDeparture`・`hideNonSquad` を `SyncMainScreen` へ渡し、`FindPersonName(Club, id)` で実名を取得。`Debug.isDebugBuild` のときだけ、`spawn`・`enter`・`exit`・`despawn` で `[Crowd3D] <action> id=... name=... role=選手/スタッフ reason=最初からいた/来る/帰る/不在/試合日の退場/退団(入口到着/時間切れ) dist=... max=...s elapsed=...s` の 1 行を `Debug.Log` に出力するように実装。
  - **手順 5・6（確認・計算検証）**：
    - 名前の衝突なし、編集した既存 C# 2 ファイルの BOM 変更なし（いずれも BOM なし）を確認。
    - 60 FPS ステップ計算で ×1.5 敷地の各端から帰るケースを検証（速さ `22.68/s`、入口到着判定 `1.5` 以内）：
      - 選手・横 `+96`（道上）→ 道の左端 `-124`：道のり `220.0`、最大時間 `12.70s`、実到着 **`9.65s`**（`arrived=True`）
      - 選手・実際の道右端 `CurRoadX1 = +86` → 左端 `-124`：道のり `210.0`、最大時間 `12.26s`、実到着 **`9.20s`**（`arrived=True`）
      - 選手・最遠点（広場右下角 `+86, -53`）→ 道経由で左端 `-124`：道のり `264.0`、最大時間 `14.64s`、実到着 **`11.18s`**（`arrived=True`）
      - スタッフ・広場右下角 `+86, -53` → クラブハウス扉（Lv2: `-19, 48.75`）：道のり `198.1`、最大時間 `11.74s`、実到着 **`8.23s`**（`arrived=True`）
      - スタッフ・道左端 `-124, +1` → クラブハウス扉：道のり `144.1`、最大時間 `9.36s`、実到着 **`6.22s`**（`arrived=True`）
    - **エディタで数日進めた実ログ取得**：`Unity_RunCommand` 未接続のため未実施（エディタまたは次回の開発ビルドにて `[Crowd3D]` ログをご確認ください）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 1 件（既存の Unity AI Assistant のみ）を確認。`Unity_RunCommand` 未接続のためエディタ再コンパイルの代わりに Unity 6000.3.26f1 付属 Roslyn `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリをビルドし、エラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 3Dのメイン画面で、帰る選手が入口に着く前に消えていたのを修正`
- コミット：`T-021 3Dのメイン画面：帰る選手が入口に着く前に消えないようにし、作る・消すのログを足す`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/build_lv2.py`）がありますが、本コミットには含めていません。

## 2026-12-22 T-020 3Dのメイン画面：指でスライド・ピンチで寄り引き、自動で寄るのをやめる、キャラが急に消えたり出たりするのを直す（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Scripts/Crowd3D.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/UI/GroundCrowd.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（3D の自動ズーム停止）**：
    - `GameRunner.cs` の `NoteBubbleForFocus`・`NotePickupForFocus` で `Main3DHook.UseMain3D` のときはキューへ積まないようにし、`UpdateViewCamera` でも `ClearBubbleFocus()`・`ReleaseZoomHold()`・`_viewZoom = 1f` を維持（`TryBubbleFocus` 不実行・`_focusTapReady = false`）。`ToggleMainView3D` でも注視・ズームをリセット。
    - 吹き出し・拾えるアイコンは従来どおり頭上に出て、直接タップで開始・獲得でき、フルオート／AUTO の動きや 2D の自動ズームは一切未変更。
  - **手順 2・3（ピンチ／ホイールで寄り引き＆指でスライド）**：
    - `Main3DHook.cs` に `UpdateMainCamera`（`Action<bool, bool, Vector2>`）と `BlocksWorldTap`（`bool`）を追加。`GameRunner.Update` から UI ブロック判定（エンブレム・情報カード・MENU・1日進める・AUTO・フル・デバッグ・ゲージ・ダイアログ・立ち絵イベント・キャラ詳細パネル上）とメイン画面座標を渡して連携。
    - `Main3DLoadTest.cs` の `UpdateMainCameraInput` で、2 本指ピンチ（距離が広がると寄る・狭まると引く、比率連動）とエディタ用マウスホイールに対応。カメラ距離は `50〜180`（既定 `100`、見下ろし角度 35 度は維持）で `PlayerPrefs` の `"main3d_distance"` に保存し、距離変化時に `PlaceSiteCamera`・`ApplyLighting`（影距離）を更新。
    - 1 本指で UI 外から押し始め、メイン画面座標（1920×1080）で `16` より大きく動いたらスライドとして `DragSite` と同じ式で注視点を移動（`Clamp` により敷地倍率 ×1.5 に合わせた範囲内）。`16` 以下で離したときだけタップとして処理し、スライド中・スライド離し直後・ピンチ中・ピンチ後の全指離し待ち中は `Main3DHook.BlocksWorldTap = true` にしてキャラタップ（`Crowd3D.HandlePointer`）および吹き出し・拾えるアイコンのマウスイベント（`DrawSupportCallout`・`DrawPickups`）を完全抑止。
  - **手順 4（3D の長押しドラッグ廃止）**：
    - `Crowd3D.cs` から長押しドラッグ処理を削除し、短いタップによる選択・解除のみに変更（`Main3DLoadTest.cs` の `DragMainActor`・`EndDragMainActor` も削除）。2D の `GroundCrowd.cs` の長押しドラッグはそのまま維持。
  - **手順 5（キャラが急に消えたり出たりする原因調査と修正）**：
    - **原因の調査結果**（コード追跡による特定。`Unity_RunCommand` 未接続のためエディタでの数日進行ログ実測は未実施）：
      1. `GameSession.CopyGroundAbsentees` が休日・非練習日・体調低下・試合後休養で選手・スタッフを不在にし、`GroundCrowd.UpdatePresence` / `Step` が「その場で左へ 1 秒歩きつつ `Alpha: 1→0` で消える（`Leaving`）」「以前いた場所 `Anchor`（道や広場の途中）に突然現れて 0.5 秒で `Alpha: 0→1` で濃くなる（`Arriving`）」を行う。2D では半透明フェードだったが、T-019 の 3D 側（`Main3DLoadTest.SyncMainScreen`）は `Alpha` フェードを持たず `!Hidden && Alpha > 0.01f` の閾値で即 `SpawnMainActor`／即 `Destroy` していたため、道や広場の真ん中で急に湧いたり消えたりして見えていた。
      2. 土曜が試合日の翌日曜は `GroundCrowd.HideNonSquad()` がスタッフ・フロント全員を一括で `Hidden = true, Alpha = 0f` にするため、3D でその場から一斉に消えていた。
      3. 練習日翌日の日曜は `GroundCrowd.PresentSquadForDeparture()` が休養中で非表示だった選手を一度 `Hidden = false, Alpha = 1f` にしてから同フレームで `Leaving = true` にするため、道の真ん中に一瞬湧いてすぐ消える原因にもなっていた。
    - **直し方**：
      - `GroundCrowd.PersonSnapshot` に読み取り専用の `Arriving`・`Hidden` を追加（既存の 2D の動きは変更なし）。
      - `Main3DLoadTest.CacheSiteParts` でクラブハウス（Lv1/Lv2/Lv3）の `Bounds` から手前中央の正面扉位置（`_clubhouseDoorOrigBlender`）を自動取得し、敷地倍率に応じた正面扉座標を算出。入口の使い分けは **選手＝道の左端（`CurRoadX0`, 道中央）**、**チームスタッフ・フロント＝クラブハウス正面の扉の前** に決定。
      - `MainActor` に `ActorState`（`Entering` / `Active` / `Exiting`）と `StateTimer` を導入：
        - 初回切替直後にすでにいる人はその場に `Active` で生成。それ以降に来る人は入口に `Entering` で生成し、建物を避けて道経由で 2D 写像位置へ歩かせる（`Entering` 中は瞬間移動を掛けない）。
        - 2D で `Leaving` になった・`HideNonSquad` 等で非表示になった・退団で消えた場合は、即削除せず `Exiting` に移し、道経由で入口へ向かって歩かせ、入口到着（距離 `1.5 * _unit` 以内）または最大 8 秒（`MainExitMaxSeconds = 8f`）で消去。帰り途中で再び在席に戻った場合はその場から U ターン。
        - 未生成の人がいきなり `Leaving == true` で来た場合（`PresentSquadForDeparture` 等）は道の真ん中に湧かせずスキップ。`Exiting` 中のキャラは吹き出し・タップ対象から除外。
  - **手順 6・7（確認・検証）**：
    - 名前の衝突なし、編集した既存 C# 5 ファイルの BOM 変更なし（いずれも BOM なし）を確認。
    - ピンチ距離クランプ（50〜180）、Lv1〜3 ×1.5 でのクラブハウス正面入口・道の左端座標、退場速度の単体数値検証（`ALL_OK`）を実施。
    - **エディタ Play モードでの目視確認（①〜⑤）**：`Unity_RunCommand` 未接続のため未実施（実機・エディタでの確認をお願いします）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 1 件（既存の Unity AI Assistant のみ）を確認。`Unity_RunCommand` 未接続のためエディタ再コンパイルの代わりに Unity 6000.3.26f1 付属 Roslyn `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリをビルドし、エラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 3Dのメイン画面で、指でスライドとピンチでカメラを動かせるようにし、キャラが急に消えたり出たりするのを修正`
- コミット：`T-020 3Dのメイン画面：指でスライド・ピンチで寄り引き、自動で寄るのをやめる、キャラが急に消えたり出たりするのを直す`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/build_lv2.py`）がありますが、本コミットには含めていません。

## 2026-12-22 T-019 メイン画面を3Dに切り替えられるようにする（第1段：3Dの群れ Crowd3D、デバッグメニューで 2D⇔3D）（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Crowd3D.cs`（新規）、`Assets/SoccerLife/Scripts/Crowd3D.cs.meta`（新規）、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/UI/GroundCrowd.cs`、`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（2D⇔3D 切り替えと負荷テストとの棲み分け）**：
    - `Main3DHook.cs` に `UseMain3D`・`CreateCrowd`（`Func<IMainCrowd>`）・`CloseMain3D`・`SetMainCastVisible` を追加。
    - `GameRunner.cs` のデバッグメニュー「3D負荷テスト」に `"メイン画面 2D⇔3D を切替"` を追加。`PlayerPrefs` の `"main_view_3d"`（既定 `0`＝2D）を保存し、`CreateMainCrowd()` で `GroundCrowd`／`Main3DHook.CreateCrowd()` を作り直して `Load()`・`TickCrowd(0f)` を実行（未登録なら 2D のまま）。`AttachSession` でも同設定を復元、`ResetRunState` で 3D メイン画面を片づける。
    - 3D メイン画面モード時は負荷テストのダミー 45 体や FPS 黒帯バーを出さず、逆に負荷テスト項目（Lv1/2/3＋45体）を押したときは一時的に 2D の群れへ戻してから負荷テストを開始するよう衝突を防止。
  - **手順 2（`Crowd3D` 新規作成）**：
    - `Assets/SoccerLife/Scripts/Crowd3D.cs`（`SoccerLife.Characters.Crowd3D : IMainCrowd`）とユニーク GUID（`0c2c69f804644d88aa09dbd24de89c2b`、プロジェクト内重複 0 件）の `.meta` を作成。
    - 内部に `GroundCrowd` を 1 つ持ち、誰を出すか・立ち止まり・2 人向き合い・退場・恋人の並び・選択・成長ポップ時刻・試合前後の 2D 立ち絵（`WalkSide`）・`DrawGrowthRow` などの全ロジックをそのまま委譲。
    - `GroundCrowd.cs` には既存の動きを変えずに読み取り専用の `PersonSnapshot`／`CopyPersonSnapshots`（`Walker.Gender` 保持）と、共通化した `DrawGrowthPopupAt` のみ追加。
  - **手順 3・4（位置の写像・3D キャラ生成・敷地段階）**：
    - `Main3DLoadTest.cs` にメイン画面モード（`EnterMainMode` / `ExitMainMode` / `SyncMainScreen` 等）を追加し、`LoadSiteCore`・`CreateChibiModel`・`PoseRig` を負荷テストと共通化。
    - 2D の足もと位置（x: 31〜1888、y: 1048〜469）を 3D 敷地（既定 ×1.5）の道・広場へ一次写像して `ClampToWalkArea` で収め、速度上限つきでなめらかに移動（遠距離時は瞬間移動）、地面上の押し離し（2 回反復）・移動方向への回転・停止時はカメラ方向を向く姿勢・移動距離連動の足振りを実装。
    - 中の `GroundCrowd` で表示中（`!Hidden && Alpha > 0.01f`、`IsLeaving` 中も残り 2D と同じタイミングで消える）の人だけ 3D 2 頭身を生成し、いなくなったら破棄。性別は本人の `Gender`、髪型・髪色は FNV-1a の決定論ハッシュ（`StableHash`、`Random` 不使用）で `HairIdsByGender[性別]`・`HairColors` から常に固定選択。ユニフォームは自クラブの `EmblemIndex` のクラブカラー、カメラ・倍率・ハイブリッド・×1.5 は 3D テストの既定値をそのまま使用。敷地の段階はスタジアム Lv（1〜20＝`site_lv1`、21〜80＝`site_lv2`、81〜＝`site_lv3`）で切替。閉鎖期間（`hideCast`）は 3D キャラを非表示化。
  - **手順 5・6（頭上／注視座標と描画順）**：
    - `TryProjectMainHead`（足もと＋`1.15 * unit * CharScale`）・`TryProjectMainFocus`（足もと＋`0.55 * unit * CharScale`）で 3D カメラからメイン画面 1920×1080 座標へ投影（画面外なら `false`）。
    - `GameRunner.DrawGameGui` で `Main3DHook.UseMain3D` のときは 2D 背景・2D クラブハウス・2D キャラ・2D 建物矩形タップを飛ばし、「`Main3DHook.DrawWorld`（3D の絵、2 倍ズームの `GUI.matrix` をそのまま適用）→ `Crowd3D.Draw`（成長の「＋」のみ 3D 頭上へ描画）→ 吹き出し・拾えるアイコン・UI」の順に描画。2D モードの経路は一切変更なし。
  - **手順 7（タップ・ドラッグ）**：
    - 3D キャラの足もと〜頭上の画面矩形で当たり判定（重なったらカメラに近いほう）を行い、短タップで選択・選手の長押しで地面上のドラッグ移動を実装。メイン画面モード中は負荷テスト用の 3D カメラドラッグ（`DragSite`）を無効化。
  - **手順 8・9（確認・検証）**：
    - 名前の衝突なし、編集した既存 C# 4 ファイル（`Main3DHook.cs`・`GroundCrowd.cs`・`GameRunner.cs`・`Main3DLoadTest.cs`）の BOM 変更なし（いずれも BOM なし）を確認。
    - 2D→3D 一次写像・L 字クランプ・決定論ハッシュ・スタジアム Lv→敷地段階変換の単体数値検証（`ALL_OK`）を実施。
    - **エディタ Play モードでの目視確認（①頭上の吹き出し・拾えるアイコン、②タップ詳細、③カメラ寄り、④1 日進行、⑤試合前後の顔の絵）**：`Unity_RunCommand` 未接続のためエディタ上での Play 実行確認は未実施（コード上は `Crowd3D` が `TryHeadPoint` / `TryFocusPoint` / `HandlePointer` / `WalkSide` 等を通じて既存 2D 仕組みへ接続されていることを確認済み。実機・エディタでの確認をお願いします）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 1 件（既存の Unity AI Assistant のみ）を確認。`Unity_RunCommand` 未接続のためエディタ再コンパイルの代わりに Unity 6000.3.26f1 付属 Roslyn `csc.dll` で `SoccerClub`・`Assembly-CSharp`（`Crowd3D.cs` 含む）両アセンブリをビルドし、エラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- メイン画面を3Dの敷地と3Dのキャラで見せる切り替えをデバッグメニューに追加`
- コミット：`T-019 メイン画面を3Dに切り替えられるようにする（第1段：3Dの群れ Crowd3D、デバッグメニューで 2D⇔3D）`
- 気になったこと：
  - 3D メイン画面モード中は 2D の見えない建物矩形（特に画面中央右の `ClubhouseRect`）が地面タップによる選択解除と干渉しないよう、2D 建物当たり判定（`DrawBuildingHits`）をスキップしています（3D の建物タップは次のタスクで実装予定）。
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/build_lv2.py`）がありますが、本コミットには含めていません。

## 2026-12-22 T-018 段階2の敷地（site_lv2.fbx）を Unity に入れ、3D負荷テストで出せるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Load3D/site_lv2.fbx`（新規）、`Assets/SoccerLife/Resources/Load3D/site_lv2.fbx.meta`（新規）、`Assets/Scripts/Core/GameRunner.cs`、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、および `ai/assets/T-018/` 配下 8 ファイル（そのまま残置してコミットに含める）
- したこと：
  - **手順 1（FBX 配置・`.meta` 設定）**：`ai/assets/T-018/site_lv2.fbx` を `Assets/SoccerLife/Resources/Load3D/site_lv2.fbx` にコピー（SHA256 一致を確認）。`site_lv1.fbx.meta` と同一の `ModelImporter` 設定で新規ユニーク GUID（`c3a7e2914b8d4f06a9125d6e8f3c7b42`、プロジェクト内重複 0 件）の `site_lv2.fbx.meta` を作成。
  - **手順 2（デバッグメニュー追加）**：`GameRunner.cs` の `SetupDebugMenu` にて「3D敷地 Lv1＋45体」と「3D敷地 Lv3＋45体」の間に `"3D敷地 Lv2＋45体"`（`Main3DHook.Run(45) && Main3DHook.RunSite(2)`）を 1 行追加。`SetSite` で `2` が他の切替コード（`9`〜`17`、`<= 0`）と競合せず `Load3D/site_lv2` を読み込むことを確認。
  - **手順 3（材質・塗り・拡大・Camera/Light 対策）**：
    - `site_lv2.fbx`（`UnitScaleFactor = 100`、全体幅 `166.6`、総三角形 `8,658`）の全 26 材質を検証し、`FixTextures` の 6 種（`glass_mullion`・`panel`・`solar`・`wood_deck`・`siding`・`roof_metal`）、`FixMaterials` の `glass`、`AddGround` の `grass2`、`ApplyToon` の `flat` 対象材質（`grass`・`turf`・`line`・`concrete`・`dirt`・`ground`）すべてが既存コードと一致することを確認（クラブ色切替も 2 頭身キャラの `BodyMat` ベースのため Lv1・Lv3 と同様に動作）。
    - 一方、`site_lv1.fbx`・`site_lv3.fbx` には無い **`Camera` と `Light` ノード（各 1 個）が `site_lv2.fbx` に含まれていた**ため、`Main3DLoadTest.cs` の `SetSite` で Instantiate 直後に `_site` 配下の `Camera`・`Light` を無効化する処理を追加（FBX は未変更）。
  - **手順 4（`CacheSiteParts` の分類検証）**：`CacheSiteParts` で `Renderer` を持たない子（`Camera`・`Light`）をスキップするよう 1 行追加したうえで、`site_lv2.fbx` の全 291 オブジェクト（メッシュ 289 件＋Camera/Light 2 件）を分類検証した結果、指示役計算と完全一致：
    - スタジアム（`st2_*`）：**110**（x=[17.0..63.0], y=[10.0..51.8]）
    - クラブハウス（`ch2_*`）：**36**（x=[-16.4..4.3], y=[26.0..37.0]）
    - トレーニング室（`tr2_*`）：**22**（x=[-51.0..-27.5], y=[26.5..37.8]）
    - 練習場（`pr2_*`）：**30**（x=[-61.5..-12.5], y=[-37.5..-16.5]）
    - 木（`tree*`）：**86**（x=[-82.8..83.7], y=[-47.6..91.5]）
    - 道・広場の板（`plaza*`）：**5**（x=[-82.0..70.0], y=[-44.0..20.0]）
    - （メッシュ無しスキップ：`Camera` 1・`Light` 1）
    - ×1・×1.5・×2 の全倍率で 4 施設どうしの重なり 0 件、歩行範囲と 4 施設の重なり 0 件を数値検証で確認済み（なお Unity エディタ Play モードでの目視確認は `Unity_RunCommand` 未接続のため未実施）。
  - **手順 5**：`CHANGES_NEXT.md` に指定の 1 行を追記。編集した既存 C# 2 ファイルの BOM 維持（どちらも BOM なし）を確認。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件を確認。既存の Unity AI Assistant の Account API 警告 1 件のみ。ただし `Unity_RunCommand` 未接続のためエディタ上での再コンパイル・Play モード目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリをビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- メイン画面3Dのテストに、施設の段階2の敷地を追加`
- コミット：`T-018 段階2の敷地（site_lv2.fbx）を Unity に入れ、3D負荷テストで出せるようにする`
- 気になったこと：
  - `site_lv2.fbx` には Blender エクスポート時のデフォルト `Camera`・`Light` が含まれていたため、`Main3DLoadTest.cs` 側で安全に無効化・分類除外するよう対応しました（FBX は変更していません）。次回 Blender から書き出す際は `object_types={'MESH'}` にするとさらにクリーンになります。
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`）がありますが、本コミットには含めていません。

## 2026-12-22 T-017 メイン画面の歩くキャラ（GroundCrowd）の入口を IMainCrowd に切り出す（動きは変えない）（作業役）
- 変えたファイル：`Assets/Scripts/UI/IMainCrowd.cs`（新規）、`Assets/Scripts/UI/IMainCrowd.cs.meta`（新規）、`Assets/Scripts/UI/GroundCrowd.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/MiniEventDirector.cs`、`Assets/Scripts/UI/MainPickupView.cs`、`Assets/Scripts/UI/ClubDialogView.Preparation.cs`、`Assets/Scripts/UI/MatchPreparationView.cs`、`Assets/Scripts/UI/MatchScreenView.Opening.cs`、`Assets/Scripts/UI/MatchScreenView.PostShow.cs`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `SoccerClub.UI.IMainCrowd`（`public interface`）を新規作成し、他ファイルから参照されている全 24 メンバー（`SelectedId`・`Companions`・`Load`・`Tick`・`Draw`・`DrawGrowthRow`・`HandlePointer`・`IsPointerBusy`・`Select`・`ClearSelection`・`SetFrozen`・`SetSlow`・`TryFocusPoint`・`TryHeadPoint`・`BeginStand`・`ReleaseStand`・`StandSettled`・`StandLost`・`CopyVisibleIds`・`IsLeaving`・`SetGrowthDeltas`・`ClearGrowthDeltas`・`TryGetPopupAt`、および指示役回答に基づき追加した `WalkSide`）を定義。各入口に 1 行の日本語説明（位置・矩形がメイン画面の座標 1920×1080 である旨を含む、`WalkSide` は指定文言どおり）を付与。外部未使用の `RandomVisibleId`・`Dragging` は除外。新規 `.meta` の GUID 重複なしを確認。
  - `GroundCrowd.cs` に `: IMainCrowd` を追加（中身未変更）。
  - 以下の 7 ファイル（計 37 箇所）で `GroundCrowd` 型のフィールド・引数を `IMainCrowd` に置換（`GameRunner.cs` の `new GroundCrowd()` はそのまま。いずれも型名のみの変更で処理中身は未変更）：
    - `GameRunner.cs`（1 箇所）、`MiniEventDirector.cs`（17 箇所）、`MainPickupView.cs`（2 箇所）
    - 指示役回答で範囲に追加された 4 ファイル：`ClubDialogView.Preparation.cs`（4 箇所）、`MatchPreparationView.cs`（2 箇所）、`MatchScreenView.Opening.cs`（5 箇所）、`MatchScreenView.PostShow.cs`（6 箇所）
  - **`GroundCrowd` の全プロジェクト grep 結果**（`Assets/**/*.cs`）：
    - `GameRunner.cs:342`：`_crowd = new GroundCrowd();`（生成箇所のみ）
    - `GroundCrowd.cs:12`：`public sealed class GroundCrowd : IMainCrowd`（クラス定義）
    - `IMainCrowd.cs:8`：XML ドキュメントコメント内
    → 作る所以外で `GroundCrowd` 型を直接使っている箇所は 0 件。
  - **BOM・名前衝突確認**：編集した既存 8 ファイルの UTF-8 BOM 有無が前後で完全一致することを確認（`MainPickupView.cs` は BOM ありを維持、他 7 ファイルは BOM なしを維持）。名前のぶつかりなし。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件を確認。既存の Unity AI Assistant の Account API 警告 1 件のみ。ただし `Unity_RunCommand` 未接続のためエディタ上での再コンパイル・Play モード目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリをビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：記載なし（動きを変えないため、手順 5 の指定どおり）
- コミット：`T-017 メイン画面の歩くキャラ（GroundCrowd）の入口を IMainCrowd に切り出す（動きは変えない）`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更・未追跡ファイル（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/`）がありますが、本コミットには含めていません。

## 2026-12-22 T-016 3D負荷テストで敷地 ×1.5 を最初の値にし、キャラ同士がぶつからないようによける（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（初期倍率を ×1.5 に変更）**：`DefaultExpandIdx = 1`（×1.5）を追加し、`_expandIdx` の初期値および `DestroySite()` 時のリセット先を `DefaultExpandIdx` に変更。デバッグメニューの切替順は ×1.5 → ×2 → ×1 → ×1.5 … となる。
  - **手順 2（キャラ同士の回避・押し離し・スタック解除）**：新旧モデル共通で動く回避処理を `Main3DLoadTest.cs` に追加（名前の衝突なし）。
    - 体の半径定数：`char2_m.fbx` の体幅実測（高さ 1 あたり体素体幅 0.48・頭髪込み 0.54）に基づき、`CharWidthRatio = 0.54f`・`CharGapRatio = 0.15f` を定義し、`CharRadius = _unit * CharScale * CharWidthRatio * (0.5f + CharGapRatio)` とした。
    - 歩行ステアリング：行き先への向きに、半径の和の 2.5 倍以内（`AvoidRangeFactor = 2.5f`）にいる他キャラから離れる向きを近いほど強く加算。正面から来る相手（相手の歩く向きとの内積 `< -0.5`、かつ自分の前 60 度以内 `cos 60° = 0.5`）にはお互いに自分の右方向へよける力を加算。旋回速度は `AvoidTurnSpeed = 360f`（最大 360 度/秒）。
    - 押し離しと歩行範囲クランプ：`ResolveOverlaps` で全組の距離を確認し、半径の和より近い組は重なった分だけ地面上で押し離す（`Wait` 中のキャラも `WaitPushFactor = 0.25f` の割合で少し動く）。押し離し後と移動後は `ClampToWalkArea` で L 字の歩行範囲（道＋広場）の内側へ必ず収める。初期配置・倍率変更時にも `ResolveOverlaps(4)` を適用。
    - スタック解除：押し離し後の実移動量が期待移動量の 25% 未満の状態が `StuckSeconds = 1.5f` 秒続いたら行き先を選び直す。足振り `Phase` も実移動量に合わせて空回りを防止。
  - **手順 4**：`CHANGES_NEXT.md` に指定の 1 行を追記。
  - **シミュレーション検証**：Lv3・×1.5・45 体・×6（目標最小距離 `minDist = 4.212`）で 60 秒（1,800 フレーム）のランダム歩行と正面衝突すれ違いを検証。45 体 60 秒間で最小ペア距離 `4.154`（体幅 `3.24` に対し十分なすき間あり、深いめり込み 0 件）、歩行範囲外への逸脱 0 回、目的地到着 176 回。正面対向テストでは最小ペア距離 `6.361` で両者が右へ約 4.0 単位よけて接触せずにすれ違い完了を確認済み（なお Unity エディタ Play モード目視は `Unity_RunCommand` 未接続のため未実施）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件を確認。既存の Unity AI Assistant の Account API 警告 1 件のみ。ただし `Unity_RunCommand` 未接続のためエディタ上での再コンパイル・Play モード目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` で `Assembly-CSharp` をビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- メイン画面3Dのテストで、敷地を1.5倍にして、キャラ同士がぶつからないようによける動きを追加`
- コミット：`T-016 3D負荷テストで敷地 ×1.5 を最初の値にし、キャラ同士がぶつからないようによける`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更・未追跡ファイル（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`ai/assets/T-018/`）がありますが、本コミットには含めていません。

## 2026-12-22 T-015 3D負荷テストの画面下の表示を2行にして、fps が切れずに見えるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `Main3DLoadTest.cs` に `StatsLines(out string metrics, out string settings)`・`DrawStatsRow(Rect rect, string text, float k)`・`_statsContent` を追加し（名前の衝突なし）、`StatsLine()` を 2 行形式に変更：
    - 1 行目（計測値）：`3D x45  30.0 fps  (1% low 25.3 / worst 52 ms)  tris 320k  1920x720`
    - 2 行目（設定、敷地表示時のみ）：`敷地Lv3 距離130 角度35 キャラ×6 新 ハイブリッド アヒル・ヴィレッジ site x2 deco 40`（敷地を出していないときは 2 行目なし）。
  - `DrawWorld()` で 2 行のときは枠の高さを `100f * k`（1 行のみのときは従来の `56f * k`）にし、枠の下端（`Screen.height - 94f * k`）を保ったまま上方向のみに伸ばして、左下の「フル」「デバッグ」ボタンや右下の「1日進める」ボタンとかぶらないように配置。
  - `_style` に `wordWrap = false`・`clipping = TextClipping.Clip`・`alignment = TextAnchor.MiddleLeft` を設定し、`DrawStatsRow` で各行を独立に `CalcSize` 計測して枠幅を超える場合は最小 `20 * k` まで自動縮小し、折り返さず 1 行に収めるように実装。
  - `load3d_log.txt` へのログ出力（`WriteLog(StatsLine())`）も同じ 2 行（1 行目が計測値、2 行目が設定）になることを確認。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - 1920×1080 および 2400×1080 での最長設定（`敷地Lv3 距離160 角度45 キャラ×6 新 ハイブリッド レッサーパンダ・ローヴァーズ site x1.5 deco 40` と 1 行目計測値）をシミュレーション描画で検証し、両解像度とも fps・1% low・worst・tris および設定行が切れず、左下・右下のボタンとも重ならないことを確認済み（なお Unity エディタ Play モードの Game ビュー実機目視は `Unity_RunCommand` 未接続のため未実施）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件を確認。既存の Unity AI Assistant の Account API 警告 1 件のみ。ただし `Unity_RunCommand` 未接続のためエディタ上での再コンパイル・Play モード目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` で `Assembly-CSharp` をビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 3D負荷テストの画面下の表示が長くて fps が見えなかったのを修正`
- コミット：`T-015 3D負荷テストの画面下の表示を2行にして、fps が切れずに見えるようにする`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更（`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`）がありますが、本コミットには含めていません。

## 2026-12-22 T-014 作業フォルダに残っている、タスクに入っていない変更を片づける（作業役）
- 変えたファイル：`.gitignore`、`ProjectSettings/ProjectSettings.asset`、`ai/assets/T-014/before.diff`（新規作成）、`ai/STATUS.md`、`ai/TASKS.md`（また `Assets/Scripts/Match/MatchSimulationManager.cs`・`Assets/Scripts/Core/GameSession.Save.cs` を `git checkout` で元に戻した）
- したこと：
  - **手順 1（作業開始時点の `git status`・`git diff` 一覧）**：変更済み 7 ファイル・未追跡 3 件を確認。
    - `Assets/Scripts/Match/MatchSimulationManager.cs`（2 行：`+1/-1`）：先頭行の UTF-8 BOM 消失のみ（コード中身は同一）。
    - `Assets/Scripts/Core/GameSession.Save.cs`（2 行：`+1/-1`）：先頭行の UTF-8 BOM 消失のみ（コード中身は同一）。
    - `ProjectSettings/ProjectSettings.asset`（4 行：`+2/-2`）：`bundleVersion`（`0.33.1 → 0.34.0`）と `AndroidBundleVersionCode`（`33001 → 34000`）の 2 行のみ変更。
    - `Docs/spec/00_index.html`（4 行：`+2/-2`）：指示役による仕様書 版 2.30 への更新（版表記・リード文）。
    - `Docs/spec/11_screens.html`（4 行：`+3/-1`）：指示役による仕様書 版 2.30 への更新（11.1 に 3D キャラのクラブカラー・敷地拡大・飾りダミーの記載追加）。
    - `ai/REVIEW.md`（49 行：`+49/-0`）：確認役による T-011〜T-013 の確認記録追記。
    - `ai/TASKS.md`（23 行：`+20/-3`）：指示役による T-011〜T-013 の完了更新と T-014 の追加。
    - 未追跡 3 件：`Claude outputs/`、`agy-check.log`、`agy-tasks-check.bat`。
  - **手順 2（差分退避）**：元に戻す前の全 `git diff` を `ai/assets/T-014/before.diff`（117,167 バイト、UTF-8）に保存し、コミットに含めた。
  - **手順 3（コードファイルの片づけ）**：`Assets/Scripts/Match/MatchSimulationManager.cs` は意図したタスク変更ではない BOM 消失のみのため、`git checkout --` で元に戻した。同様の BOM 消失のみだった `Assets/Scripts/Core/GameSession.Save.cs` も、ユーザーへ事前確認し了承を得たうえで `git checkout --` で元に戻した。
  - **手順 4（`ProjectSettings/ProjectSettings.asset`）**：差分が `bundleVersion` と `AndroidBundleVersionCode` の 2 項目のみ（ビルドで自動更新されたもの）であることを確認し、元に戻さずそのままコミットに含めた。
  - **手順 5（`.gitignore` 更新）**：`Claude outputs/`、`agy-check.log`、`agy-tasks-check.bat` は削除せずそのまま残し、`.gitignore` 末尾に追記してコミット対象から除外した。
  - **手順 6（`CHANGES_NEXT.md`）**：ゲーム機能の変更はないため未変更。
  - **未コミットのまま残したものとその理由**：`Docs/spec/00_index.html`、`Docs/spec/11_screens.html`（指示役による仕様書 版 2.30 の更新）、`ai/REVIEW.md`（確認役による T-011〜T-013 の確認記録）は、いずれも自分の役割外（指示役・確認役）の変更であるため触らず・コミットせず残した。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 0 件を確認）
- CHANGES_NEXT.md：記載なし（ゲームは変えないため、手順 6 の指定どおり）
- コミット：`T-014 作業フォルダに残っている、タスクに入っていない変更を片づける`
- 気になったこと：
  - 作業フォルダの `Assets/Scripts/Core/GameSession.Save.cs` にも `MatchSimulationManager.cs` と同じ先頭 UTF-8 BOM 消失があったため、事前にユーザーへ確認・了承を得たうえで元に戻しました。

## 2026-12-22 T-013 仕様書.html を章ごとのページに分ける（作業役）
- 変えたファイル：`Docs/spec/` 配下 17 ファイル（`spec.css`、`00_index.html`、`01_player_role.html`、`02_time.html`、`03_players.html`、`04_match.html`、`05_lineup.html`、`06_personnel.html`、`07_economy.html`、`08_competitions.html`、`09_initial_world.html`、`10_daily_order.html`、`11_screens.html`、`12_constants.html`、`13_v19_changes.html`、`clubs.html`、`league.html`）、`Docs/仕様書.html`、`Docs/仕様書-クラブ.html`、`Docs/仕様書-リーグ.html`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **前提確認**：作業フォルダ内の `Docs/` に未コミット変更は無かった（最新の仕様書 版 2.29・クラブ名鑑 版 2.0 はすでにコミット `f5583b5` に入っていた）ため、分割前の別コミットは省略して分割を実施。
  - **章・別紙の分割**：`Docs/spec/` を作成し、`Docs/仕様書.html` の表紙・版の説明・版の履歴と目次を `Docs/spec/00_index.html` に、第 1〜13 章を `01_player_role.html`〜`13_v19_changes.html` に分割。別紙の `Docs/仕様書-クラブ.html`・`Docs/仕様書-リーグ.html` も同じ形式で `Docs/spec/clubs.html`・`Docs/spec/league.html` に配置し、目次からリンク。
  - **CSS 集約・ナビゲーション**：全 19 HTML で共通の `Docs/spec/spec.css` を読み込む形に変更（元のスタイルをそのまま保持し、`clubs.html` の表スタイルは `body.clubs-page` で元と完全一致させたうえで、上部ナビ `.spec-nav` と目次 `.toc` のみ追加）。各章・別紙 15 ページの最上部に「← 目次へ戻る」（`00_index.html`）と表紙と同じ版番号（`SCS-SPEC-01 版 2.29（2026-12-22）`、別紙は別紙の版番号も併記）を配置。
  - **リンク更新**：元の仕様書に `#` で始まるページ内リンクは 0 件だった。本紙・別紙間の相対リンク（計 7 件：`仕様書.html`・`仕様書-クラブ.html`・`仕様書-リーグ.html`）を `Docs/spec/` 内のファイル名（`00_index.html`・`clubs.html`・`league.html`）に更新。
  - **既存 3 ファイルの置き換え**：`Docs/仕様書.html` は `spec/00_index.html` と同じ目次（リンク先は `spec/〜`、表紙・版履歴へのリンク付き）のみに置き換え、`Docs/仕様書-クラブ.html`・`Docs/仕様書-リーグ.html` は `spec/` の本体および目次への案内ページに置き換え。
  - **前後比較・検証**：
    - `Docs/仕様書.html`（SCS-SPEC-01）：本文の見出し数は前後とも **41 件**（h1: 1, h2: 13, h3: 27。`00_index.html` に追加した目次用見出し 2 件を除く）。本文文字数（空白除く）は前後とも **105,308 文字**（差 0 文字）。改行・リンク先正規化後の HTML 本文は完全一致。
    - `Docs/仕様書-クラブ.html`（SCS-SPEC-02 → `spec/clubs.html`）：見出し数は前後とも **7 件**（h1: 1, h2: 2, h3: 4）、本文文字数（空白除く）は前後とも **1,560 文字**（差 0 文字）、HTML 本文完全一致。
    - `Docs/仕様書-リーグ.html`（SCS-SPEC-03 → `spec/league.html`）：見出し数は前後とも **4 件**（h1: 1, h2: 3）、本文文字数（空白除く）は前後とも **1,271 文字**（差 0 文字）、HTML 本文完全一致。
    - 全 19 HTML ファイルのリンク・CSS 参照チェック：計 **78 リンク中、リンク切れ 0 件**。HTML タグの閉じ整合性・UTF-8 文字化けチェックもエラー **0 件**。
- Unity Console のエラー：確認不要（`Docs/` の HTML・CSS のみの変更で、ゲームのコードやアセットには触れていないため）
- CHANGES_NEXT.md：記載なし（ゲーム機能は変えていないため、タスク手順 7 の指定どおり）
- コミット：`T-013 仕様書.html を章ごとのページに分ける`
- 気になったこと：
  - サンドボックス環境の制約で Edge ヘッドレス起動が完了しなかったため、実ブラウザでの目視レンダリング確認は未実施です（全 19 ファイルの HTML 構文・CSS 定義・78 リンク・見出し数・文字数の完全一致は自動検証済み）。ブラウザで `Docs/仕様書.html` から各章を開いて見た目をご確認ください。
  - 元の `Docs/仕様書.html` の第 11 章内に `<h3>11.0 クラブ選択画面（版 1.92）</h3>` が 2 回出現していましたが、本文を変えない方針どおりそのまま `Docs/spec/11_screens.html` に保持しています。
  - 作業フォルダに範囲外の未コミット変更・未追跡ファイル（`Assets/Scripts/Match/MatchSimulationManager.cs`、`ProjectSettings/ProjectSettings.asset`、`ai/REVIEW.md`、`Claude outputs/`、`agy-check.log`、`agy-tasks-check.bat`）がありますが、本コミットには含めていません。

## 2026-12-22 T-012 メイン画面3Dの敷地を1.5倍に広げ、飾りのダミーも置いて、45体でfpsを測る（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/Core/GameRunner.cs`（ユーザー了承のうえ 2 行追記）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **手順 1（`site_lv1.fbx`・`site_lv3.fbx` の子オブジェクト一覧・構成調査）**：両 FBX をバイナリ解析した結果、1 つのメッシュにまとまってはおらず、すべて ROOT 直下に個別メッシュオブジェクトとして分かれていた（地面の芝は FBX に無くコードの `AddGround()` で生成）。ただし 4 施設は建物ごとの親ノードにはまとまっておらず、各施設のパーツ群が個別に ROOT 直下に並ぶ構造。全オブジェクトが重なりなく以下の 6 グループに分類可能であることを確認（分類漏れ 0 件、座標は Blender 座標 `(bx, by)`・単位はキャラ背の高さ＝1）：
    - **`site_lv1.fbx`（計 183 オブジェクト / 7,858 三角形）**
      - 道・広場の板（5 件 / 60 tris）：`plaza`（(40,-4), 60×16, 12 tris）、`plaza_front`（(40,-28), 60×32, 12 tris）、`plaza_road`（(-36,-4), 92×16, 12 tris）、`plaza2`（(8,8), 10×24, 12 tris）、`plaza_path`（(-28,17.5), 80×4, 12 tris）
      - スタジアム（24 件 / 2,560 tris、範囲 x=[21.8..58.2], y=[13.9..46.0]、サイズ 36.4×32.1）：`fence_frame.001`（648 tris）、`pitch_surface.001`（388 tris）、`main_stand`（348 tris）、`end_stand`×2（各 132 tris）、`side_stand`×2（各 132 tris）、`near_stand_l/r`（各 132 tris）、`concourse`（35.8×31.9, 12 tris）、`apron`、`goal_frame/net`、`light_pole`×4、`entrance` 等
      - クラブハウス（32 件 / 388 tris、範囲 x=[-13.5..2.5], y=[26.8..36.1]、サイズ 16.0×9.3）：`body`（(-6,32), 12×6.6×2.7, 12 tris）、`base`（15×9, 12 tris）、`roof`（24 tris）、`annex`/`door`/`win`/`ac`/`step`/`board` 等
      - トレーニング室（15 件 / 180 tris、範囲 x=[-46.1..-33.2], y=[27.3..36.1]、サイズ 12.9×8.8）：`body.001`（(-40,32), 9.6×6.6×3.2, 12 tris）、`base.001`（12.2×8.8, 12 tris）、`roof.001`/`parapet`/`big_window`/`door.001`/`shed.001` 等
      - 練習場（21 件 / 1,512 tris、範囲 x=[-49.2..-22.8], y=[-36.5..-17.5]、サイズ 26.4×19.0）：`fence_frame`（528 tris）、`pitch_surface`（388 tris）、`bench_shelter`×2（各 60 tris）、`goal_frame`×2（各 52 tris）、`running_path`（48 tris）、`fence_mesh`（48 tris）、`base_grass`（26.5×19.1, 12 tris）、`light_pole`×4 等
      - 木（86 件 / 3,158 tris、範囲 x=[-81.3..81.8], y=[-46.5..89.8]）：`tree`〜`tree.085`（各 34〜40 tris、サイズ幅 2.1〜4.1・高さ 3.4〜6.7。外周の森 74 本＋道・広場沿いの並木 `tree.074〜085` 12 本）
    - **`site_lv3.fbx`（計 229 オブジェクト / 17,616 三角形）**
      - 道・広場の板（5 件 / 60 tris）：`plaza.002`（(40,-4), 60×16, 12 tris）、`plaza_front`（(40,-28), 60×32, 12 tris）、`plaza_road`（(-36,-4), 92×16, 12 tris）、`plaza2`（(8,8), 10×24, 12 tris）、`plaza_path`（(-28,17.5), 80×4, 12 tris）
      - スタジアム（12 件 / 7,588 tris、範囲 x=[9.2..70.8], y=[2.9..57.1]、サイズ 61.6×54.2）：`bowl`（(40,30), 52.4×45.0×9.6, 5,760 tris）、`roof`（52.8×45.4, 864 tris）、`roof_supports`（400 tris）、`pitch_surface.003`（388 tris）、`goal_frame`×2、`plaza.001`（61.6×54.2, 12 tris）、`apron`、`screen`×2 等
      - クラブハウス（44 件 / 2,616 tris、範囲 x=[-19.4..7.4], y=[24.6..37.9]、サイズ 26.8×13.3）：`plinth`/`slab1`/`slab2`/`roof.001`（各 252 tris）、`canopy`（156 tris）、`glass1〜3`/`rail1〜2`/`roof_trim`（各 128 tris）、`pil`×18（各 28 tris）、`vcol`/`step`/`planter` 等
      - トレーニング室（32 件 / 510 tris、範囲 x=[-57.3..-24.0], y=[20.5..43.5]、サイズ 33.3×23.0）：`hall_roof`（132 tris）、`base.001`（32×23, 12 tris）、`hall_wall`/`slab0〜2`/`glass0〜2`/`solar1〜2`/`atrium`/`step` 等
      - 練習場（50 件 / 3,684 tris、範囲 x=[-70.0..10.4], y=[-40.8..-13.2]、サイズ 80.4×27.6）：`pitch_surface`×3（各 388 tris）、`fence_frame`（848 tris）、`goal_frame`×6（各 52 tris）、`light_tower`×8（各 32 tris）、`bench_shelter`×4（各 60 tris）、`ball_net_poles`×2（各 120 tris）、`analysis_tower`（120 tris）、`mini_stand`（108 tris）、`base`（80.4×27.6, 12 tris）、`plaza`（75.2×22.4, 12 tris）、`road`×4 等
      - 木（86 件 / 3,158 tris）：Lv1 と同一構成の `tree`〜`tree.085`
  - **手順 2（敷地を広げる：×1 / ×1.5 / ×2）**：`Main3DLoadTest.cs` に `CacheSiteParts`・`ApplySiteExpand`・`SetSite(16)` を追加（初期値 ×1）。4 施設は施設ごとのグループ単位で中心 `(20, -14)` から倍率ぶん外へ平行移動（パーツの相対配置・大きさ不変）、木は 1 本ずつ位置のみ移動（大きさ不変）、道・広場の板 5 枚は中心から移動しつつ水平 2 軸（横と奥行き）のみ拡大。歩く範囲 `RoadX0`〜`PlazaY0`、カメラのドラッグ範囲・`farClipPlane`・影距離・芝の板も倍率に追従し、切替時は歩いているキャラの位置も比率移動して目標点を再設定。×1 で元の配置に完全復帰。
  - **手順 4（飾りのダミー：0 / 10 / 20 / 40 個）**：`Main3DLoadTest.cs` に `EnsureDecoAssets`・`RebuildDecos`・`SetSite(17)` を追加（初期値 0 個）。Unity 標準プリミティブ（円柱の幹 1 本＋球 4 つの木）を `Mesh.CombineMeshes` で 1 メッシュに結合（計 3,120 三角形＝約 3,000 三角形）し、`SoccerLife/Toon` の塗り・輪郭線・影あり（動かない）。L 字の歩く範囲（拡大後の道と広場）の完全に外側 6 辺に沿って等間隔配置し、`StaticBatchingUtility.Combine` で静的バッチ化。
  - **手順 5〜7**：`StatsLine()` に `site x1.5 deco 20` 形式で倍率とダミー数を追加（総三角形数にもダミー分を加算）。`GameRunner.cs` のデバッグメニューに 2 項目（「3D敷地を広げる（×1 / ×1.5 / ×2）」「3D飾りのダミー（0 / 10 / 20 / 40個）」）を追加。名前の衝突なし。`CHANGES_NEXT.md` に指定の 1 行を追記。
  - **配置・衝突検証**：Lv1・Lv3 × ×1 / ×1.5 / ×2 の全組み合わせを数値検証し、4 施設どうしの重なり 0 件、歩行範囲と 4 施設の重なり 0 件、ダミー 40 個の歩行エリア侵入 0 件を確認。さらに Lv3 ×1.5 の平面図プロットで、道・広場の板 5 枚が隙間なく広がり、4 施設・歩行範囲・ダミー 40 個が重ならないことを目視確認済み（なお Unity エディタ Play モードでの目視確認は未実施）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 0 件を確認。ただし `Unity_RunCommand` 未接続のためエディタ上での再コンパイル・Play モード目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリをビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- デバッグメニューの3D負荷テストに、敷地を広げる切り替えと飾りのダミーを追加`
- コミット：`T-012 メイン画面3Dの敷地を1.5倍に広げ、飾りのダミーも置いて、45体でfpsを測る`
- 気になったこと：
  - 手順 2・4 のデバッグメニュー項目を足すため、タスク範囲外の `Assets/Scripts/Core/GameRunner.cs` に 2 行追記しました（事前にユーザーへ確認し了承を得ています）。
  - デバッグメニューの項目数が増えてきているため（現在 3D負荷テストだけで 11 項目）、縦の画面高さ（1080px）に収まりきらない場合は今後 `DebugMenuView` の 2 列化・スクロール化または古い項目の整理が必要になる可能性があります（今回は範囲外のため未変更）。
  - 作業フォルダに範囲外の未コミット変更・未追跡ファイル（`Assets/Scripts/Match/MatchSimulationManager.cs`、`ProjectSettings/ProjectSettings.asset`、`Claude outputs/`、`agy-check.log`、`agy-tasks-check.bat`）がありますが、本コミットには含めていません。

## 2026-12-22 T-011 メイン画面3Dの2頭身キャラのユニフォームをクラブカラーで塗る（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Load3D/SoccerLifeToon.shader`、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/Core/GameRunner.cs`（ユーザー了承のうえ 1 行追記）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `SoccerLifeToon.shader` に `ToonKeyColor.shader` と同じ HSV 判定によるキー色置き換え（`RgbToHsv`・`HueDist`・`KeyWeight`・`Recolor`）を追加。プロパティ `_KeyColorOn`（既定 0）・`_ShirtColor`（赤キー）・`_ShortsColor`（緑キー）・`_TrimColor`（青キー）・`_CleatColor`（マゼンタキー）・`_SatThreshold`（0.45）・`_HueRange`（0.06）・`_HueSoftness`（0.05）を追加し、`_KeyColorOn > 0.5` のときのみ `Recolor` を適用（0 のときは従来の塗りのままで建物・木・地面・髪・顔に一切影響しない）。トゥーン明暗・輪郭線・影落としパスは未変更。
  - `Main3DLoadTest.cs`：`ApplyToon` で体のマテリアル（`_matBody`）から生成するトゥーンマテリアルだけ `_KeyColorOn = 1` にし、遊んでいるクラブ（`GameRunner.Session.PlayerClub.EmblemIndex`、いなければ 1 番）の色（シャツ＝`Color1st`、パンツ・ソックス＝`Color2nd`、襟・袖口＝`NumberTextIsWhite` に応じて白／黒、スパイク＝暗い色 `(0.13, 0.13, 0.16)`）を設定するように実装。`SetSite(15)` で 20 クラブを順に切り替えて即時反映する処理と、画面の fps 表示行（`StatsLine`）への現在クラブ名の追加を実施。名前の衝突なし。
  - `GameRunner.cs`：`SetupDebugMenu` の「3D負荷テスト」セクションに「3Dキャラのクラブ色を切替」（`Main3DHook.RunSite(15)`）を 1 行追加。
  - `char2_body.png`（1024×1024）および 512×512 バイリニア縮小版にシェーダーと同一の HSV 変換式を適用してシミュレーション検証（FCカピバラ＝えんじ `#95001F`＋黒 `#000000`＋白襟、ハリネズミ・ディナモ＝青 `#0056A8`＋黒 `#000000`＋白襟）。シャツ・パンツ・ソックス・襟・袖口・スパイクがクッキリ置き換わり、肌・目に影響がなく、境目にも元の赤や緑がほぼ残らないことを画像で目視確認済み（512×512 縮小版でも赤残り 0px、緑・黄の境界滲みは各 0.1% 未満）。なお Unity エディタの Play モードでの目視確認は未実施。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 0 件を確認。ただし `Unity_RunCommand` 未接続のため Unity エディタ上でのシェーダー再コンパイル・Play モード目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` で `SoccerClub`・`Assembly-CSharp` 両アセンブリをビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- メイン画面3Dの2頭身キャラのユニフォームをクラブカラーで塗るように変更`
- コミット：`T-011 メイン画面3Dの2頭身キャラのユニフォームをクラブカラーで塗る`
- 気になったこと：
  - 手順 3 のデバッグメニュー項目「3Dキャラのクラブ色を切替」を足すため、タスク範囲外の `Assets/Scripts/Core/GameRunner.cs` に 1 行追記しました（事前にユーザーへ確認し了承を得ています）。
  - 作業フォルダに範囲外の未コミット変更・未追跡ファイル（`Assets/Scripts/Match/MatchSimulationManager.cs`、`Claude outputs/`、`agy-check.log`、`agy-tasks-check.bat`）がありますが、本コミットには含めていません。

## 2026-12-22 T-010 クラブの色とエンブレムを新しいクラブカラーに入れかえる（作業役）
- 変えたファイル：`Assets/Resources/Master/ClubColors.csv`、`Assets/Resources/emblem/emblem_01.png`〜`emblem_20.png`（20 件、`.meta` は未変更）、`Assets/Scripts/Core/GameSession.Save.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、および `ai/assets/T-010/` 配下 22 件（新規コミット・ファイルはそのまま残置）
- したこと：
  - `ai/assets/T-010/ClubColors.csv` を `Assets/Resources/Master/ClubColors.csv` へ上書きコピー（20 クラブの名前・順番は従来どおり一致、色と `number` のみ更新）。
  - `ai/assets/T-010/emblem_01.png`〜`emblem_20.png`（全 20 枚 `1601×1202`）を `Assets/Resources/emblem/` へ上書きコピー（`.meta` は未変更、`確認_エンブレム20.jpg` はコピーせず）。コピーした全 21 ファイルの SHA256 一致を確認。
  - `GameSession.Save.cs` の `ReadClub` で、`save.EmblemIndex` が `1〜WorldFactory.Clubs.Length`（1〜20）のときは `WorldFactory.Clubs[save.EmblemIndex - 1].NumberTextIsWhite` を使うように変更（範囲外のみ `save.NumberTextIsWhite` を維持。他のセーブ項目は未変更）。
  - コード内のクラブごとの色直書きを調査：`Assets/Scripts/` 全体で旧 `ClubColors.csv` の 16 進色コードを検索した結果、**クラブ固有の色を直接書いている箇所は 0 件**（すべてのクラブ色・背番号色は `WorldFactory.Clubs` → `AvatarLibrary.Kit` / `UniformColor` / `NumberColor` 経由で `ClubColors.csv` から参照。なおヒットした `#8B5A2B` は UI 共通の茶色アクセント、`#FF1700` は CSV 未登録・エラー時の共通ダミー／初期赤色のみ）。
  - メイン画面 3D キャラの服色を調査：**`ClubColors.csv` は使っていない**（新モデル 2 頭身は `Main3DLoadTest.cs` の `BodyMat` で固定テクスチャ `Assets/SoccerLife/Resources/Load3D/char2_body.png` を白掛けで貼っており、旧モデル `char3d_load.prefab` も `TeamKitColors.cs` の固定色を使用）。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件を確認。ただし Unity エディタがバックグラウンドで再コンパイル・Play モード目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` と `Library/Bee/artifacts/1300b0aE.dag/SoccerClub.rsp` で `SoccerClub` アセンブリをビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- クラブのユニフォームとエンブレムの色を新しいクラブカラーに変更`
- コミット：`T-010 クラブの色とエンブレムを新しいクラブカラーに入れかえる`
- 気になったこと：
  - 作業フォルダに範囲外の未コミット変更・未追跡ファイル（`Docs/仕様書.html`、`ai/REVIEW.md`、`Claude outputs/`、`agy-check.log`、`agy-tasks-check.bat`）がありますが、本コミットには含めていません。`ai/assets/T-010/` は指示どおり削除せず残した上でコミットに含めています。

## 2026-12-22 T-009 止められたシュートを「セーブ・枠外・ポスト」に分け、「POST!」「MISS!」を出す（作業役）
- 変えたファイル：`Assets/Scripts/Match/MatchModels.cs`、`Assets/Scripts/Match/MatchSimulationManager.cs`、`Assets/Scripts/Match/MatchRatings.cs`、`Assets/Scripts/UI/MatchScreenView.cs`、`Assets/Scripts/UI/MatchScreenView.Broadcast.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `MatchModels.cs`：`public enum ShotMiss { Save, Wide, Post }` と `DuelEvent.Miss`（既定 `Save`）を追加し、`Saved` を `Breakthrough && !Goal && Goalkeeper != null && Miss == ShotMiss.Save` に変更、`Wide`・`HitPost` プロパティを追加。
  - `MatchSimulationManager.cs`：定数 `MissSaveWeight = 6`・`MissWideWeight = 3`・`MissPostWeight = 1` を追加し、`breakthrough && !goal` のときだけ `_random.NextDouble()` を 1 回使って `Miss` を抽選（それ以外は `ShotMiss.Save` のままで乱数不使用）。点数・勝敗計算は未変更。
  - `MatchRatings.cs`：GK の評価を、ゴール `-0.5`、セーブ `+0.7`・`Saves++`、枠外・ポスト `+0.2`（`Saves` は数えない）に変更。
  - `MatchScreenView.cs`：`Assets/Resources/MainScreen/field.png`（1920×1080）の右ゴール枠を実測したところ、クロスバーと手前ポストの角が `x=1510, y=577〜593`（中心 `y=585`）だったため、`GoalTarget` `(1511, 770)` からの差として `PostRise = 185f`、`WideRise = 250f`（バー上端 577 をボール下端 545 がはっきり越える高さ）、`WideReach = 60f`、`WideFlyOut = 400f` を設定。`PostTarget(attackLeft)` と `WideTarget(attackLeft)`（どちらも `OnField` 経由）を追加し、`DrawBall` でポストはバーに当たって逆へ跳ね返り、枠外は `ShotEnd`〜`BounceEnd` で同じ向きへ 400 進みながら不透明度 1→0 で消えるように実装。残像も共通の `target` で描画。`field.png` 上への軌道プロットで、ポストがバー角に直撃し枠外がバー上を越え、いずれも GK の体に当たらないことを目視確認済み。
  - `MatchScreenView.Broadcast.cs`：`DrawBroadcastSave` を `DrawBroadcastStop` に変更（`MatchScreenView.cs` の呼び出しも更新）し、`Breakthrough && !Goal` の回で `Saved`→`SAVE!`、`HitPost`→`POST!`、`Wide`→`MISS!` を同じスタイル・位置・アニメーションで描画するように変更（リプレイ中は描画しない）。
  - 名前衝突およびプロジェクト全体の `.Saved` 参照漏れがないことを確認し、`CHANGES_NEXT.md` に指定の 1 行を追記。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件を確認。ただし Unity エディタがバックグラウンドで `Unity_RunCommand` 未接続のためエディタ上での再コンパイル・Play モード目視は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` と `Library/Bee/artifacts/1300b0aE.dag/SoccerClub.rsp` で `SoccerClub` アセンブリをビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 試合で止められたシュートがポストに当たる・枠を外れる結果と、「POST!」「MISS!」の表示を追加`
- コミット：`T-009 止められたシュートを「セーブ・枠外・ポスト」に分け、「POST!」「MISS!」を出す`
- 気になったこと：
  - `PostRise` と `WideRise` はタスク記載の目安（120 / 200）では `field.png` のゴールクロスバー（`y=585`・上端 `577`）より下に届いてしまうため、実測値に基づき `PostRise = 185f`、`WideRise = 250f` に調整しました。
  - 作業フォルダに範囲外の未コミット変更・未追跡ファイル（`Docs/仕様書.html`、`ai/REVIEW.md`、`ai/assets/`、`Claude outputs/`、`agy-check.log`、`agy-tasks-check.bat`）がありますが、本コミットには含めていません。

## 2026-12-22 T-008 試合画面のシュートに、蹴った瞬間の光・ボールの残像・GK が止めたときの「SAVE!」を足す（作業役）
- 変えたファイル：`Assets/Scripts/UI/MatchScreenView.cs`、`Assets/Scripts/UI/MatchScreenView.Broadcast.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `MatchScreenView.cs` に蹴った瞬間の光用定数（`ShotFlashUnits = 0.04f`、`ShotFlashAlpha = 0.45f`）と残像用定数（`ShotTrailCount = 5`、`ShotTrailStep = 0.02f`、`ShotTrailAlphaMax = 0.35f`、`ShotTrailAlphaMin = 0.07f`、`ShotTrailScaleMax = 1f`、`ShotTrailScaleMin = 0.6f`）を追加（全 `MatchScreenView*.cs` で名前衝突なし）。
  - 蹴った瞬間の光 `DrawShotFlash(DuelEvent duel, float units)` を実装し、`duel.Breakthrough` の回で `BuildUpEnd`〜`BuildUpEnd + ShotFlashUnits` のあいだ、リプレイの白い光（`DrawReplayFrame` の `flash`）と同じ全画面矩形に白を重ね（不透明度 0.45 → 0）、`Draw` 内で `playUnits` を渡して呼ぶようにした（リプレイ中のシュートにも対応、途中で奪われた回には出ない）。
  - ボール位置計算を `ShotBallCenter(Vector2 feet, Vector2 target, float flight, bool goal)` に分離し、`DrawBall` 内の今のボールと残像（ゴールでない回も含む）で共通化。`duel.Breakthrough` かつ `BuildUpEnd`〜`ShotEnd` のあいだ、`0.02` ずつ戻した 5 個（`BuildUpEnd` 未満はスキップ）を後ろから順に、不透明度 `0.35 → 0.07`・大きさ `1.0 → 0.6` 倍で描くようにした（描画共通化のため `DrawBallSprite` を追加）。
  - `MatchScreenView.Broadcast.cs` に `BcSave*` 定数と `_bcSave` スタイル（フォントサイズ 140、`EnsureBroadcast` で初期化）、および `DrawBroadcastSave(DuelEvent duel, float units)` を `DrawBroadcastGoal` の直後に追加。`duel.Saved` の回で `ShotEnd`〜`ShotEnd + 0.30` のあいだ、中心 `(960, 300)` に `BcGold`・黒い影（右下へ 4px）で「SAVE!」を描画（出現 0.08 で 1.3 → 1 倍に縮小、最後 0.08 でフェードアウト）。`Draw` 内で `DrawBroadcastGoal` の次から呼ぶようにした（リプレイ中は描画しない）。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
- Unity Console のエラー：確かめられなかった（Unity エディタ未起動かつ Unity MCP 未接続のため、エディタの Console と Play モードでの目視確認は未実施。代替として Unity 6000.3.26f1 付属の Roslyn コンパイラ `csc.dll` と `Library/Bee/artifacts/1300b0aE.dag/SoccerClub.rsp` で `SoccerClub` アセンブリをビルドし、コンパイルエラー 0 件・警告 0 件を確認済み）
- CHANGES_NEXT.md：`- 試合画面のシュートに、蹴った瞬間の光・ボールの残像・GK が止めたときの「SAVE!」の表示を追加`
- コミット：`T-008 試合画面のシュートに、蹴った瞬間の光・ボールの残像・GK が止めたときの「SAVE!」を足す`
- 気になったこと：作業フォルダに未追跡ファイル（`agy-check.log`、`agy-tasks-*.bat`）がありますが、範囲外のため本コミットには含めていません。

## 2026-12-18 T-007 メイン画面3Dの2頭身キャラの大きさを、髪を含めない体の高さでそろえる（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `Main3DLoadTest.cs` に定数 `const float BodyHeightRatio = 0.855f;` を追加（名前衝突なし）。
  - `SetNewModel` のサイズ合わせ・接地処理を、`body`（`base2_body` の Renderer）があるときは `body.bounds` 基準（`_unit * BodyHeightRatio / bb.size.y` で倍率をそろえ、倍率変更後の `body.bounds` の `center.x`・`min.y`・`center.z` で体の足元を地面に合わせる）へ変更。`body` が無い場合は従来の `BoundsOf(c)` のまま維持。
  - `CharHeight()` で子に `base2_body` の Renderer がある場合は `r.bounds.size.y / BodyHeightRatio` を返すように変更（古いモデルは従来のまま）。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - Unity MCP（`Unity_RunCommand`）で全 22 髪型を実測検証（基準 `unit=1.6`・目標 `targetBody=1.3680`）：全 22 種で体の高さ `bodyH=[1.3680, 1.3680]`、足元誤差 `maxFootErr=0.00000`、`CharHeight` 誤差 `maxCharHErr=0.00000`、`m02` の髪込み高さ `1.5996`（従来比 `1.000`）を確認。なお Play モード画面での目視（Lv1／Lv3 切替含む）は未実施。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件を確認。既存の Unity AI Assistant の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：`- メイン画面の3D（負荷テスト）の2頭身キャラの大きさを、髪型によらず体の高さでそろえるように変更`
- コミット：`T-007 メイン画面3Dの2頭身キャラの大きさを、髪を含めない体の高さでそろえる`
- 気になったこと：特になし。

## 2026-12-17 T-006 メイン画面3Dのキャラに男女とも髪型をランダムで付ける（女性8種・共通4種を追加）（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Load3D/` 配下の女性髪型 7 種（`w01`・`w02`・`w04`・`w06`〜`w09`）＋共通髪型 4 種（`u01`〜`u04`）の FBX 11 件・PNG 11 件と各 `.meta` 22 件（計 44 件）、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `ClaudeWork/T-006/T-006_assets.zip` から FBX 11 件・PNG 11 件を `Assets/SoccerLife/Resources/Load3D/` へ展開し（`hair2_t006_check.jpg` は除外）、Unity により `.meta` 22 件を生成。`guid` 以外のインポート設定が既存（`char2_w.fbx.meta`、`char2_hair_w.png.meta`）と完全一致することを確認。
  - `Main3DLoadTest.cs` を更新し、性別ごとの髪型候補を `HairIdsByGender` 配列に集約（男性 14 種：`m02`・`m01`・`m03`〜`m10`・`u01`〜`u04`、女性 12 種：`w05`・`w01`・`w02`・`w04`・`w06`〜`w09`・`u01`〜`u04`）。`HairAssetSuffix` により `m02`→`m`、`w05`→`w`、その他はそのままの名前で読み込み、`_charPrefabs` にキャッシュ。
  - `SetNewModel` で男女それぞれの有効候補からランダムに選択して生成し、欠損アセットがあれば `Debug.LogError` を出して候補から飛ばすように実装（顔 `FaceMat`・髪色 `HairColors`・体 `BodyMat` の処理は従来のまま）。`HairMat` も `HairAssetSuffix` を使って髪型ごとのテクスチャを読み込み、`hairId + "_" + color` をキーにキャッシュ。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - Unity MCP（`Unity_RunCommand`）で全 22 髪型のプレハブ・テクスチャ読み込み・骨 11 本・3 レンダラー（`face_mask` / `base2_body` / 髪）がすべて正常（`OK=22, NG=0`）であること、および追加 11 種の髪メッシュ（`hair2_XXX_wig`）すべてが `head` 骨の配下にあること（`11/11`）を確認。なお Play モードでの目視確認は未実施。
- Unity Console のエラー：0 件（`Unity_ReadConsole` でエラー 0 件・警告 0 件を確認）
- CHANGES_NEXT.md：`- メイン画面の3D（負荷テスト）の女性キャラの髪型を12種からランダムに選ぶように変更（男女共通の髪型4種を追加、男性は14種）`
- コミット：`T-006 メイン画面3Dのキャラに男女とも髪型をランダムで付ける（女性8種・共通4種を追加）`
- 気になったこと：
  - タスク詳細の「範囲」には「FBX 12 と PNG 12」とありましたが、`T-006_assets.zip` 内の実ファイルは「素材」欄の「22 ファイル＋確認画像」どおり FBX 11 件（女性新規 7 種 `w01`・`w02`・`w04`・`w06`〜`w09`＋共通 4 種 `u01`〜`u04`）と PNG 11 件の計 22 件でした（既存の `w05` を含めて女性候補 12 種、男性候補 14 種で仕様どおりです）。
  - 作業フォルダに未コミットの `Docs/仕様書.html` と `ai/REVIEW.md` がありますが、範囲外のため本コミットには含めていません。

## 2026-12-17 T-005 メイン画面3Dの男性キャラに髪型9種をランダムで付ける（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Load3D/` 配下の男性髪型 FBX 9 件（`char2_m01.fbx`、`char2_m03.fbx`〜`char2_m10.fbx`）・PNG 9 件（`char2_hair_m01.png`、`char2_hair_m03.png`〜`char2_hair_m10.png`）と各 `.meta`（計 36 件）、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `ClaudeWork/T-005/` から FBX 9 件と PNG 9 件を `Assets/SoccerLife/Resources/Load3D/` へ配置し（`hair2_men9_wigs.jpg` は除外）、Unity で `.meta` 18 件を生成。`guid` 以外のインポート設定が既存（`char2_m.fbx.meta`、`char2_hair_m.png.meta`）と完全一致することを確認。
  - `Main3DLoadTest.cs` の `SetNewModel` を更新し、男性（`i % 2 == 0`）は `m`（m02）および `m01`・`m03`〜`m10` の 10 種からランダムにプレハブを選んで生成するように変更（女性 `w`・髪色 `HairColors`・顔・体の処理は従来のまま）。
  - `HairMat` の引数を髪型 ID ベースに変更し、髪型ごとのテクスチャ（`char2_hair_m` / `char2_hair_mXX` / `char2_hair_w`）を読み込み、キャッシュキーに髪型 ID を含めるように変更。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - Unity エディタの Play モードで 3D 負荷テストを実行し、男性キャラに髪型が付き、歩いても頭と一緒に動くことをユーザーと確認（Console に `[Load3D]` の読み込みエラー・骨不足警告なし）。
- Unity Console のエラー：0 件（`Unity_ReadConsole` で Play モード実行後のエラー 0 件を確認。既存の Unity AI Assistant の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：`- メイン画面の3D（負荷テスト）の男性キャラの髪型を10種からランダムに選ぶように変更`
- コミット：`T-005 メイン画面3Dの男性キャラに髪型9種をランダムで付ける`
- 気になったこと：作業フォルダに未コミットの `Docs/仕様書.html` と `ai/REVIEW.md` がありますが、範囲外のため本コミットには含めていません。

## 2026-12-17 T-004 メイン画面3Dの見た目にハイブリッドを追加（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Resources/Load3D/SoccerLifeToon.shader`、`Assets/SoccerLife/Resources/Load3D/SoccerLifeDiorama.shader`、`Assets/SoccerLife/Resources/Load3D/SoccerLifeDiorama.shader.meta`、`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - `ClaudeWork/T-004/` の 3 ファイル（`Main3DLoadTest.cs`、`SoccerLifeToon.shader`、`SoccerLifeDiorama.shader`）を指定先に配置し、Unity により `SoccerLifeDiorama.shader.meta` を生成。
  - `Main3DLoadTest.cs` 内に既存フィールド `GUIStyle _style` と新規フィールド `int _style` の名前重複（コンパイルエラーになる箇所）があったため、コピー先で新規フィールドを `_renderStyle` にリネームして解消（計 8 箇所）。
  - `GameRunner.cs` のデバッグメニュー文言のみを `"3D敷地 見た目を切替（ハイブリッド→トゥーン→標準）"` に変更。
  - `CHANGES_NEXT.md` に指定の 1 行を追記。
- Unity Console のエラー：0 件（Unity MCP の `Unity_ReadConsole` でエラー 0 件・警告 0 件を確認）
- CHANGES_NEXT.md：`- メイン画面の3D（負荷テスト）の見た目にハイブリッド（背景はジオラマ調・キャラはトゥーン、太陽の影あり）を追加`
- コミット：`T-004 メイン画面3Dの見た目にハイブリッドを追加`
- 気になったこと：
  - `ClaudeWork/T-004/Main3DLoadTest.cs` には `_style` の重複定義がありましたが、元の素材フォルダは範囲外のため触らず、配置先の `Assets/SoccerLife/Scripts/Main3DLoadTest.cs` のみ `_renderStyle` へ修正しました。
  - Unity MCP の `Unity_RunCommand` が接続不可（`no fresh discovery files found`）だったため、Play モードでの目視確認（画面下の「ハイブリッド」表示・建物と地面の影・メニュー 3 段階切替）は未実施です（コード上の初期値・`StatsLine`・`ApplyToon`・`ApplyLighting`・`code == 14` の循環ロジックおよび Console エラー 0 件までは確認済み）。
  - 作業フォルダに未コミットの `ai/REVIEW.md`（T-003 確認結果）がありますが、範囲外のため本コミットには含めていません。

## 2026-12-17 T-003 これまでの未コミットの変更をコミット（作業役）
- 変えたファイル：`.gitignore`（`ClaudeWork/` を追加）、`ai/STATUS.md`（本記録を追記）、`ai/TASKS.md`（状態を `確認待ち` に更新）。その他の未コミットファイルは中身を変えずにそのままコミット
- したこと：
  - `.gitignore` に `ClaudeWork/` を追加し、`ClaudeWork/`（31 件）を除外対象にした。
  - コミット前に `ClaudeWork/` 以外の未コミット変更（全 205 件、合計 91.73 MB、最大ファイル 7.75 MB）を確認し、100 MB 超のファイルや zip・一時ファイル等の不要ファイルがないことを確かめた上で、すべて 1 つのコミットにまとめた。
  - コミット前の `git status` 一覧（`ClaudeWork/` 除く 205 件：変更 13 件・未追跡 192 件）：
    - ルート：`CHANGES_NEXT.md`（変更 1 件）
    - `Docs/`：`Docs/仕様書.html`（変更 1 件）
    - `Packages/`：`manifest.json`、`packages-lock.json`（変更 2 件）
    - `ProjectSettings/`：4 件（変更 2 件：`EditorBuildSettings.asset`、`ProjectSettings.asset`／未追跡 2 件：`Packages/com.unity.ai.assistant/Settings.json`、`SceneTemplateSettings.json`）
    - `ai/`：2 件（変更 2 件：`ai/REVIEW.md`、`ai/TASKS.md`）
    - `Assets/Editor/`：1 件（変更 1 件：`NightlyApkBuilder.cs`）
    - `Assets/Scenes/`：1 件（変更 1 件：`SampleScene.unity`）
    - `Assets/Scripts/Core/`：1 件（変更 1 件：`GameRunner.cs`）
    - `Assets/Scripts/UI/`：4 件（変更 2 件：`MatchScreenView.Opening.cs`、`MatchScreenView.Penalty.cs`／未追跡 2 件：`Main3DHook.cs` と `.meta`）
    - `Assets/Resources/Character3/`：36 件（未追跡 36 件：`shoot_01〜06` の `.bytes.meta`）
    - `Assets/SoccerLife/`（`Assets/SoccerLife.meta` 含む）：152 件（未追跡 152 件：`Characters/` 75 件、`Editor/` 19 件、`Resources/` 36 件、`Scenes/` 3 件、`Scripts/` 13 件、`Shaders/` 5 件、`SoccerLife.meta` 1 件）
- Unity Console のエラー：確認不要（コード・アセットの中身は変更しておらず、Unity も触っていないため）
- CHANGES_NEXT.md：記載なし（中身は未変更のまま、既存の未コミット変更をそのままコミット）
- コミット：`T-003 これまでの未コミットの変更をコミット`
- 気になったこと：特になし。なお、コミットには上記 205 件に加えて本タスクで更新した `.gitignore` と `ai/STATUS.md` を含めています（計 207 件）。

## 2026-12-17 T-002 連携用ファイルのコミット（作業役）
- 変えたファイル：`ai/STATUS.md`（本記録を追記）、`ai/TASKS.md`（状態を `確認待ち` に更新）。コミット対象の他 5 ファイル（`ai/RULES.md`、`ai/REVIEW.md`、`ai/HANDOFF.md`、`CLAUDE.md`、`.agents/rules/ai-role.md`）の中身は未変更
- したこと：指定された AI 連携用ファイル 7 件（`ai/RULES.md`、`ai/REVIEW.md`、`ai/HANDOFF.md`、`ai/TASKS.md`、`ai/STATUS.md`、`CLAUDE.md`、`.agents/rules/ai-role.md`）のみをステージングし、コミットした
- Unity Console のエラー：確認不要（Unity 側のコード・アセットには触れていないため）
- CHANGES_NEXT.md：記載なし（AI 連携用ファイルのコミットのみでゲーム機能の変更なし。未変更）
- コミット：`T-002 連携用ファイルのコミット`
- 気になったこと：作業フォルダ内には他の未コミット変更（`CHANGES_NEXT.md` や `Assets/` 配下など）がありましたが、範囲どおり本コミットには含めていません。

## 2026-12-16 T-001 連携の動作確認（作業役）
- 変えたファイル：`ai/STATUS.md`、`ai/TASKS.md`（状態を `確認待ち` に更新）
- したこと：`ai/RULES.md` を読み、作業役の役割と手順を以下の3行で記載。
  1. 役割：作業役（Antigravity）として、`ai/TASKS.md` に指示役が書いたタスクを1回1つ実装し（画像素材の作成も含む）、`ai/STATUS.md` に記録する。
  2. 実装手順：対象タスクを `作業中` にし、範囲内のファイルのみ変更して Unity Console のエラー 0 件を確認し、ゲーム機能の変更があれば `CHANGES_NEXT.md` に1行追記する。
  3. 完了手順：タスク番号つきで git コミットし、`ai/STATUS.md` の先頭に作業記録を追加してタスクを `確認待ち` にして止まる。
- Unity Console のエラー：確かめられなかった（コード・アセットの変更がないタスクであり、Unity MCP も利用できないため）
- CHANGES_NEXT.md：記載なし（ゲーム機能の変更なし。完了条件どおり未変更）
- コミット：`T-001 連携の動作確認`
- 気になったこと：作業開始時点で `ai/` フォルダ内および他ファイルの未コミット変更が存在したため、本タスクのコミットには `ai/STATUS.md` と `ai/TASKS.md` のみを含めました。また、2026-12-11 作成の 0 バイトの `.git/index.lock` が残っており git 操作がブロックされていたため削除しました。
