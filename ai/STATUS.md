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
