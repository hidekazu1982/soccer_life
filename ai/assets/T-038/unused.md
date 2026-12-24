# 不要ファイル・2D メイン画面専用ファイル調査一覧（T-038）

- 調査日：2026-12-24
- 方針：**調査のみ（`Assets/` のファイルは一切削除・移動・変更していない）**
- 参照確認の方法（全項目で以下 3 種類を実施）：
  1. **クラス名・識別子・シェーダー名検索**：`Assets/` 配下の全 `.cs` ファイルを検索
  2. **`Resources.Load` 文字列検索**：`Assets/` 配下の全 `.cs` および `.csv` でパス文字列・動的組み立て（`"char2_hair_" + ...`・`"MainScreen/clubhouse_" + ...`・`Folder + name` 等）を検索
  3. **GUID 検索**：各ファイルの `.meta` の `guid:` を、`Assets/` 配下の全 `.unity`・`.prefab`・`.asset`・`.mat`・`.controller` および `ProjectSettings/*.asset`（`EditorBuildSettings.asset`・`GraphicsSettings.asset` を含む）から検索
- 補足（APK に入る条件）：
  - `ProjectSettings/EditorBuildSettings.asset` に登録されているシーンは `Assets/Scenes/SampleScene.unity` のみ。
  - `Resources/` 配下のアセット（およびそこから参照されるアセット）、`SampleScene.unity` から参照されるアセット、および `Editor/` 外の全 `.cs`（コンパイル結果）が APK に入る。`Assets/SoccerLife/Editor/` 配下、`Assets/_Recovery/`、`Bench45.unity`、および `Resources/`・`SampleScene.unity` のいずれからも参照されない `Characters/` ファイルは APK に入らない。
  - **重要な発見**：`Assets/Scenes/SampleScene.unity` に古いテスト用キャラ 3 体（`char20v6_body`・`old_char20_body_bald_3k_run`・`Meshy_AI_Little_Soccer_Star_20261209_animated_mixamo_Run_03`）が配置されたまま残っており、さらに `Assets/SoccerLife/Resources/Load3D/char3d_load.prefab` が `Resources/` にあるため、**古い Meshy / char20 系素材約 43.8 MB（元ファイル合計）が現在も APK ビルドへ引き込まれている**。

---

## 表 1：使っていない見込みの古いテスト用ファイル

| ファイル（またはフォルダ） | 大きさ | APK に入るか | どこから使われているか（3 検索の結果） | 判定（消せる／消せない／要確認） | 理由 |
|---|---:|:---:|---|:---:|---|
| `Assets/SoccerLife/Editor/Bench45Editor.cs` | 3.8 KB | いいえ（Editor） | クラス検索：他 `.cs` から 0 件（`Bench45Runner`・`Bench45.unity` を参照する側）／`Resources.Load`：0 件／GUID：0 件 | **消せる** | 初期の 45 体ベンチマーク専用エディタメニュー。ゲーム本体・現行 3D 機能から未参照 |
| `Assets/SoccerLife/Editor/Char20Preview.cs` | 3.5 KB | いいえ（Editor） | クラス検索：他 `.cs` から 0 件／`Resources.Load`：0 件／GUID：0 件 | **消せる** | 旧 char20 モデルのプレビュー撮影専用エディタツール |
| `Assets/SoccerLife/Editor/Char20Setup.cs` | 3.1 KB | いいえ（Editor） | クラス検索：他 `.cs` から 0 件／`Resources.Load`：0 件／GUID：0 件 | **消せる** | 旧 char20 モデルの顔セットアップ専用エディタツール |
| `Assets/SoccerLife/Editor/Char20Tuner.cs` | 7.1 KB | いいえ（Editor） | クラス検索：他 `.cs` から 0 件／`Resources.Load`：0 件／GUID：0 件（`AssetPostprocessor` だが `Characters/_preview/char20_params.json` のみ対象） | **消せる** | 旧 char20 の見た目調整専用エディタツール。現行 `Resources/Load3D/`・`Adv/` には無関係 |
| `Assets/SoccerLife/Editor/Char20v5Setup.cs` | 0.2 KB | いいえ（Editor） | クラス検索：他 `.cs` から 0 件／`Resources.Load`：0 件／GUID：0 件 | **消せる** | 旧 char20v5 用の空・移行ラッパースクリプト |
| `Assets/SoccerLife/Editor/Char20v6Setup.cs` | 6.6 KB | いいえ（Editor） | クラス検索：`Char20v5Setup.cs` のみ（同テスト群）／`Resources.Load`：0 件／GUID：0 件 | **消せる** | 旧 char20v6 のセットアップ専用。現行 `char2_*` では不使用 |
| `Assets/SoccerLife/Editor/FaceAtlasImporter.cs` | 0.9 KB | いいえ（Editor） | クラス検索：他 `.cs` から 0 件／`Resources.Load`：0 件／GUID：0 件（`AssetPostprocessor` の対象は `Assets/SoccerLife/Characters/Face/` のみ） | **消せる** | 旧 `Characters/Face/` 専用インポータ。現行 `Resources/Load3D/`・`Adv/` には無関係 |
| `Assets/SoccerLife/Editor/MeshyCharacterImporter.cs` | 3.6 KB | いいえ（Editor） | クラス検索：他 `.cs` から 0 件／`Resources.Load`：0 件／GUID：0 件（`AssetPostprocessor` の対象は `Assets/SoccerLife/Characters/Meshy/` のみ） | **消せる** | 旧 Meshy FBX 専用インポータ。現行 `Resources/Load3D/`・`Adv/` には無関係 |
| `Assets/SoccerLife/Editor/MeshyFaceCleaner.cs` | 15.7 KB | いいえ（Editor） | クラス検索：`Char20v6Setup.cs` のみ（同テスト群）／`Resources.Load`：0 件／GUID：0 件 | **消せる** | 旧 Meshy モデルの顔面メッシュ加工用エディタツール |
| `Assets/SoccerLife/Scenes/Bench45.unity` | 9.5 KB | いいえ（BuildSettings 外） | クラス検索：`Bench45Editor.cs`・`Bench45Runner.cs` のみ／`Resources.Load`：0 件／GUID：0 件（`EditorBuildSettings.asset` 未登録） | **消せる** | 45 体ベンチマーク専用シーン。ビルド対象外で、同テスト群のみから参照 |
| `Assets/SoccerLife/Scripts/Bench45Runner.cs` | 7.9 KB | はい（スクリプト） | クラス検索：`Bench45Editor.cs` のみ／`Resources.Load`：0 件／GUID：`Bench45.unity` のみ | **消せる** | `Bench45.unity` と `Bench45Editor.cs` を同時に消せば参照 0。本体ゲームでは不使用 |
| `Assets/SoccerLife/Scripts/BodyTexture25.cs` | 1.1 KB | はい（スクリプト） | クラス検索：`Char20v6Setup.cs` のみ／`Resources.Load`：0 件／GUID：`SampleScene.unity`・`char3d_load.prefab`・`char20v6_bench.prefab`・`_Recovery/0 (3,4).unity` | **要確認** | 旧 char20 用の体テクスチャ切替。**`SampleScene.unity` のテスト 3 体と `char3d_load.prefab` を外せば消せる**（外さず消すと Missing Script になる） |
| `Assets/SoccerLife/Scripts/FaceParts25.cs` | 20.3 KB | はい（スクリプト） | クラス検索：`Char20Setup.cs`・`Char20Tuner.cs`・`Char20v6Setup.cs`・`MeshyCharacterImporter.cs` のみ／`Resources.Load`：0 件／GUID：`SampleScene.unity`・`char3d_load.prefab`・`char20v6_bench.prefab`・`_Recovery/0 (3,4).unity` | **要確認** | 旧 char20 用の 2.5 頭身顔パーツ配置。**`SampleScene.unity` と `char3d_load.prefab` を外せば消せる** |
| `Assets/SoccerLife/Scripts/HairAttach25.cs` | 6.6 KB | はい（スクリプト） | クラス検索：`Char20Tuner.cs`・`Char20v6Setup.cs` のみ／`Resources.Load`：0 件／GUID：`SampleScene.unity`・`char3d_load.prefab`・`char20v6_bench.prefab`・`_Recovery/0 (3,4).unity` | **要確認** | 旧 char20 用のカツラ追従スクリプト。**`SampleScene.unity` と `char3d_load.prefab` を外せば消せる** |
| `Assets/SoccerLife/Scripts/TeamKitColors.cs` | 2.5 KB | はい（スクリプト） | クラス検索：`Char20v6Setup.cs`・`HairAttach25.cs` のみ／`Resources.Load`：0 件／GUID：`SampleScene.unity`・`char3d_load.prefab`・`char20v6_bench.prefab`・`_Recovery/0 (3,4).unity` | **要確認** | 旧 char20 用のチーム色スクリプト（現行 3D キャラは `Main3DLoadTest.cs` が直接適用）。**`SampleScene.unity` と `char3d_load.prefab` を外せば消せる** |
| `Assets/SoccerLife/Shaders/FaceDecal25.shader` | 4.4 KB | はい（マテリアル経由） | クラス／シェーダー名検索：`FaceParts25.cs` のみ（`SoccerLife/FaceDecal25` は他から 0 件）／`Resources.Load`：0 件／GUID：`M_Face20.mat`・`M_Face25.mat`（`AlwaysIncludedShaders` には未登録） | **要確認** | 旧 char20 顔マテリアル専用。**`SampleScene.unity` と `char3d_load.prefab` を外せば消せる** |
| `Assets/SoccerLife/Shaders/ToonKeyColor.shader` | 10.0 KB | はい（マテリアル経由） | クラス／シェーダー名検索：`TeamKitColors.cs`・`HairAttach25.cs` のみ（`SoccerLife/ToonKeyColor` は `TeamKitColors.cs` のみ）／`Resources.Load`：0 件／GUID：`M_SoccerChar.mat`（`AlwaysIncludedShaders` には未登録） | **要確認** | 旧 char20 マテリアル専用（現行 3D は `Resources/Load3D/SoccerLifeDiorama.shader`・`SoccerLifeToon.shader` を使用）。**`SampleScene.unity` と `char3d_load.prefab` を外せば消せる** |
| `Assets/SoccerLife/Resources/Load3D/char3d_load.prefab` | 7.2 KB（＋依存素材約 16 MB） | はい（`Resources/`） | クラス／文字列検索：`Main3DLoadTest.cs:20,448`（`Resources.Load<GameObject>("Load3D/char3d_load")`）／GUID：他アセットから 0 件 | **要確認** | デバッグの「3D 負荷テスト」の旧モデル切替経路でのみ使用（本番の 3D メイン画面 `Crowd3D` では不使用）。`Main3DLoadTest.cs` から旧モデル負荷テスト（`PrefabPath`／`ShowOldModel`）を外せば削除でき、依存する旧 char20v6 素材も APK から完全に外せる |
| `Assets/SoccerLife/Characters/` うち**未参照 18 ファイル**（`Face/FaceAtlas25.png`・`M_Face25.mat`、`Meshy/Meshy_AI_...character_mixamo.fbx`、`Meshy/char20/char20_body_3k.*`、`Meshy/char20v5/*`、`Meshy/char20v6/char20v6_bench.prefab`・`char20_body_bald6_2k.png`、`Meshy/char25_3k/*`、`_preview/*`） | **35.46 MB**（18 ファイル） | いいえ（`Resources/` 外・ビルドシーン外） | クラス検索：Editor テスト群・`Bench45` 以外から 0 件／`Resources.Load`：0 件／GUID：`SampleScene.unity`・`char3d_load.prefab` 等からの参照 0 件（`char20v6_bench.prefab` のみ `Bench45.unity` から参照） | **消せる** | 現行ゲーム・ビルドシーンのいずれからも参照されていない旧試作 FBX・PNG・プレビュー出力 |
| `Assets/SoccerLife/Characters/` うち **`SampleScene.unity`／`char3d_load.prefab` 参照中 15 ファイル**（`Face/FaceAtlas20.png`・`M_Face20.mat`、`Hair/char20_hair_1k.*`・`char20_hair_3k.*`、`Meshy/AC_Run.controller`・`Meshy_AI_...Run_03.*`・`M_SoccerChar.mat`、`Meshy/char20/char20_body_bald_3k.*`、`Meshy/char20v6/char20_body_bald6_2k_clean.png`・`char20_body_bald6_2k_run.fbx`・`char20_body_bald6_2k_run_clean.asset`） | **43.84 MB**（15 ファイル） | **はい**（`SampleScene.unity` および `char3d_load.prefab` 経由で APK に入る） | クラス検索：Editor テスト群・旧 `BodyTexture25`/`HairAttach25` 以外から 0 件／`Resources.Load`：0 件（`char3d_load.prefab` 経由で間接読込）／GUID：`SampleScene.unity`・`char3d_load.prefab`・`char20v6_bench.prefab`・`_Recovery/0 (3,4).unity` | **要確認** | 旧 3D キャラ試作の本体・髪・アニメ。**`SampleScene.unity` のテスト配置 3 体と `char3d_load.prefab` を外した直後に全削除可能**（APK サイズ削減効果が最も大きい） |
| `Assets/_Recovery/`（`0.unity`・`0 (1).unity`・`0 (2).unity`・`0 (3).unity`・`0 (4).unity`） | 68.9 KB（5 ファイル） | いいえ（BuildSettings 外） | クラス検索：0 件／`Resources.Load`：0 件／GUID：0 件（`EditorBuildSettings.asset` 未登録） | **消せる** | Unity クラッシュ時の自動退避シーン。`0 (3)`・`0 (4)` は `SampleScene` の旧複製。現在未参照 |
| （参考・残す）`Assets/SoccerLife/Resources/Load3D/` の現行アセット（`char2_*` 47 件、`site_island.fbx`、`site_lv1〜3.fbx`、`site_*_tile.png` 5 件、`SoccerLifeDiorama.shader`、`SoccerLifeToon.shader`） | 26.86 MB（58 ファイル） | はい（`Resources/`） | クラス／`Resources.Load`：`Main3DLoadTest.cs` が動的パス `"Load3D/char2_" + suffix`・`"Load3D/char2_hair_" + suffix`・`"Load3D/site_lv" + code`・`"Load3D/site_island"`・`"Load3D/" + tex` で読み込み。`SoccerLife/Diorama` は `TheaterSet.cs` からも使用 | **消せない** | 現行の 3D メイン画面・3D 劇の本番アセット |
| （参考・残す）`Assets/SoccerLife/Scripts/Crowd3D.cs`・`Main3DLoadTest.cs`、`Adv/*`、`Theater/*` | 350.6 KB（10 ファイル） | はい（スクリプト） | クラス検索：`GameRunner.cs`・`Main3DHook.cs` 等から参照 | **消せない** | 現行の 3D メイン画面・3D 劇の本番スクリプト |

---

## 表 2：2D のメイン画面だけが使うファイル（および関連する 2D 背景・キャラ絵）

| ファイル（またはフォルダ） | 大きさ | APK に入るか | どこから使われているか（3 検索の結果） | 判定（消せる／消せない／要確認） | 理由 |
|---|---:|:---:|---|:---:|---|
| `Assets/Scripts/UI/GroundCrowd.cs` | 51.4 KB | はい（スクリプト） | クラス検索：`GameRunner.cs`・`Crowd3D.cs`・`Main3DLoadTest.cs`・`IMainCrowd.cs`／`Resources.Load`：なし（`AvatarLibrary` 経由）／GUID：0 件 | **消せない** | **3D の群れ（`Crowd3D`）が内部で `GroundCrowd` を動かして歩行・出入り・立ち話・成長行を計算しているためファイル自体は消せない**。3D 一本化時は 2D 描画処理（`DrawWalker`・`_library.Create` 等）の整理にとどめる |
| `Assets/Scripts/UI/IMainCrowd.cs`・`Main3DHook.cs` | 10.2 KB（2 ファイル） | はい（スクリプト） | クラス検索：`GameRunner.cs`・`Crowd3D.cs`・`Main3DLoadTest.cs`・`MiniEventDirector.cs`・`MainPickupView.cs`・`MatchScreenView.*`・`ClubDialogView.*`・`TheaterTestController.cs`・`AdvTestController.cs`／GUID：0 件 | **消せない** | 3D メイン画面・3D 劇・各画面との橋渡しインターフェース |
| `Assets/Scripts/UI/MainScreenView.cs` | 5.5 KB | はい（スクリプト） | クラス検索：`GameRunner.cs`（2D メイン画面描画）、`ClubDialogView.cs:2475`（`MainScreenView.GradeForLevel(level)`）、`GroundCrowd.cs:1273`（`MainScreenView.ClubhouseRect`）／GUID：0 件 | **要確認** | 2D メイン画面の背景・施設描画クラス。3D 一本化時に `GradeForLevel` と `ClubhouseRect` を別所へ移し、`GameRunner.cs` の 2D 分岐を消せば削除可能 |
| `Assets/Resources/MainScreen/clubhouse_01.png`〜`03.png`、`stadium_01.png`〜`03.png`、`training_01.png`〜`03.png`（計 9 枚） | **8.09 MB**（9 ファイル） | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：`MainScreenView.cs:43-45`（`"MainScreen/stadium_" + suffix`・`"training_"`・`"clubhouse_"`）のみ／GUID：0 件 | **要確認** | **2D メイン画面の施設絵専用**。現在も 2D 表示切替時に使用されるため今は残すが、**2D メイン画面廃止と同時に全 9 枚削除可能** |
| `Assets/Resources/MainScreen/main_bg.png` | **2.67 MB** | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：`MainScreenView.cs:39` **および `SkillTrainingView.cs:398`**（`"MainScreen/main_bg"`）／GUID：0 件 | **消せない** | 2D メイン画面だけでなく**特訓画面（`SkillTrainingView.cs`）の背景でも使用中**。特訓画面の背景を差し替えないかぎり消せない |
| `Assets/Resources/MainScreen/day_off.png` | **2.27 MB** | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：`GameRunner.cs:277`（`"MainScreen/day_off"`）のみ／GUID：0 件 | **要確認** | 現在は休日の大きな札で使用中。**T-039（休日の大きな札廃止）完了後に参照 0 となり削除可能** |
| `Assets/Resources/MainScreen/bg_stadium.png` | **6.17 MB** | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：0 件（`.cs`・`.csv` とも 0 件）／GUID：0 件 | **消せる** | どこからも読み込まれていない未使用の大容量 PNG（APK に入っている） |
| `Assets/Resources/MainScreen/main.png` | **2.67 MB** | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：0 件（`"MainScreen/main"` は 0 件。現行は `main_bg`）／GUID：0 件 | **消せる** | 差し替え前の旧メイン背景 PNG と見られ、どこからも未参照（APK に入っている） |
| `Assets/Resources/MainScreen/kanban.png` | **2.27 MB** | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：0 件（`.cs`・`.csv` とも 0 件）／GUID：0 件 | **消せる** | `day_off.png` と同サイズ（2,378,467 B）の未使用 PNG。どこからも未参照（APK に入っている） |
| `Assets/Resources/MainScreen/button_levelup.png` | 59.8 KB | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：0 件（`.cs`・`.csv` とも 0 件）／GUID：0 件 | **消せる** | どこからも読み込まれていない未使用のボタン画像（APK に入っている） |
| `Assets/Resources/MainScreen/` のその他 UI・試合・会議室用素材（45 ファイル：`bg_locker_room`, `bg_match_stands*`, `bg_meeting_room`, `ball`, `field`, `button_01/auto_*/close/gameday/nextday`, `condition_01..06`, `dialog_01`, `frame_*`, `gage_*`, `icon_*`, `scrollbar_*`, `tab_*`, `title_clubhouse`） | 11.79 MB（45 ファイル） | はい（`Resources/`） | `Resources.Load`：`GameRunner.cs`（3D メイン画面でも共通の HUD）、`ClubDialogView.cs`、`ClubSelectView.cs`、`MatchScreenView*.cs`、`MatchBackdrop.cs`、`MeetingRoomView.cs`、`SupportEventView.cs`、`SponsorOfferView.cs`、`RankingView.cs`、`GrowthLogView.cs`、`MainPickupView.cs` で使用 | **消せない** | 3D メイン画面の HUD・施設ダイアログ・試合画面・会議室・成長ログで現役使用中 |
| `Assets/Scripts/UI/AvatarLibrary.cs` | 41.4 KB | はい（スクリプト） | クラス検索：19 ファイル（`MatchScreenView*`・`MeetingRoomView`・`ClubDialogView*`・`ClubSelectView`・`SkillTrainingView`・`MiniEventSpotlight`・`SupportEventView`・`SponsorOfferView`・`ClubEventView`・`GroundCrowd`・`GameRunner` 等）／GUID：0 件 | **消せない** | 試合画面の選手描画、選手詳細・ロッカー・会議室・イベント等の 2D 立ち絵／顔アイコン全体を担当 |
| `Assets/Resources/Character3/` うち **スーツ歩行 2〜6 コマ・横歩き（`suit_front_02..06_*`・`suit_side_01..06_*`、計 66 ファイル）** | **1.00 MB**（66 ファイル） | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：`AvatarLibrary.cs:159-160`（`LoadSeries(layout, "suit_front_")`・`"suit_side_"`）で読込。スーツで `Create()`（歩行）を呼ぶのは `GroundCrowd.cs:626,650` のみ（`MatchScreenView.cs:1215` は `Uniform` のみ）／GUID：0 件 | **要確認** | **2D メイン画面のフロント・スタッフ歩行専用**。3D 一本化時に `GroundCrowd` の 2D 描画と `AvatarLibrary` のスーツ歩行読込を外せば削除可能（※`suit_front_01_*` の 6 ファイル＝96.4 KB は `suit_stand` の代用として会議室・詳細・ロッカーの立ち絵に使うため**消せない**） |
| `Assets/Resources/Character3/` のその他（187 ファイル：`head_*`・`eyes*`・`brows*`・`mouth*`・`stand_*`・`front_01..06_*`・`side_01..06_*`・`shoot_01..06_*`・`suit_front_01_*`・`layout.csv`） | 4.18 MB（187 ファイル） | はい（`Resources/`） | `Resources.Load`：`AvatarLibrary.cs` が読み込み、`MatchScreenView.cs`（試合の歩行・シュート：`front_*`・`side_*`・`shoot_*`）、`ClubDialogView`・`MeetingRoomView`・`MatchScreenView.Locker`・`ClubEventView` 等（立ち絵・顔：`stand_*`・`suit_front_01_*`・`head_*`・顔パーツ）で使用 | **消せない** | 試合画面・会議室・選手詳細・スタッフ詳細・イベント等で現役使用中 |
| `Assets/Resources/Character/`（全 53 ファイル：`eye_*`・`eyebrows_*`・`hair_*`・`hair_color_*`・`hoho_01`・`mouth_*`・`pose_stand`・`pose_walk_*`・`uniform_*` の `.bytes`） | **4.76 MB**（53 ファイル） | はい（`Resources/`） | クラス検索：0 件／`Resources.Load`：`"Character/"` は `.cs`・`.csv` とも 0 件（現行 `AvatarLibrary.cs:63` は `"Character3/"`）／GUID：0 件 | **消せる** | `Character3/` への移行前に使っていた旧 2D キャラ素材一式。完全未参照だが `Resources/` にあるため APK に入っている |
| `Assets/Resources/Prototype/`（全 25 ファイル）＋`Assets/Scripts/UI/PrototypeAvatar.cs` | **0.74 MB**（26 ファイル） | はい（`Resources/`＋スクリプト） | クラス検索：`PrototypeAvatar` は自身の定義（`PrototypeAvatar.cs:10`）のみで他 `.cs` から 0 件／`Resources.Load`：`PrototypeAvatar.cs` からのみ 7 箇所／GUID：0 件 | **消せる** | 初期試作の 2D 歩行アバターと素材一式。どこからも呼ばれていないが `Resources/` にあるため APK に入っている |

---

## 消せるものの合計サイズ

※大きさはいずれも元ファイル（`.meta` を除く）の合計。APK 収録時は Unity のテクスチャ圧縮・ZIP 圧縮により実増減は変動する。

| 区分 | ファイル数 | 合計サイズ | うち APK に入る元データ |
|---|---:|---:|---:|
| **A. 今すぐそのまま消せるもの（判定＝消せる）** | **117** | **52.26 MB** | **16.68 MB** |
| └ 内訳：表 1（Editor 9・Bench45 2・未参照 Characters 18・`_Recovery` 5） | 34 | 35.59 MB | 0.01 MB |
| └ 内訳：表 2（`MainScreen` 未使用 PNG 4・`Resources/Character/` 53・`Resources/Prototype/`＋`PrototypeAvatar.cs` 26） | 83 | 16.67 MB | 16.67 MB |
| **B. 前提作業のあと消せるもの（判定＝要確認）** | **99** | **55.27 MB** | **55.27 MB** |
| └ B1：`SampleScene.unity` テスト 3 体＋`Main3DLoadTest.cs` の `char3d_load` 参照撤去後（旧 4 スクリプト・旧 2 シェーダー・`char3d_load.prefab`・Characters 15 ファイル） | 22 | 43.90 MB | 43.90 MB |
| └ B2：2D メイン画面廃止・3D 一本化後（`MainScreen` 2D 建物 9 枚・`MainScreenView.cs`・`Character3` スーツ歩行 66 ファイル） | 76 | 9.10 MB | 9.10 MB |
| └ B3：T-039（休日の大きな札廃止）完了後（`MainScreen/day_off.png`） | 1 | 2.27 MB | 2.27 MB |
| **合計（A＋B）** | **216** | **107.53 MB** | **71.95 MB** |

---

## 消す順番の案

安全度が高く、かつ APK 容量への効果が大きい順に 4 段階へ分けることを提案する。

1. **第 1 段（コード変更なし・即削除可能／APK 元データ −16.67 MB、リポジトリ −52.26 MB）**
   - `Assets/Resources/MainScreen/` の完全未使用 PNG 4 枚（`bg_stadium.png`・`main.png`・`kanban.png`・`button_levelup.png`）
   - `Assets/Resources/Character/`（旧 2D キャラ 53 ファイル）
   - `Assets/Resources/Prototype/`（25 ファイル）＋`Assets/Scripts/UI/PrototypeAvatar.cs`
   - `Assets/SoccerLife/Editor/`（9 ファイル）、`Assets/SoccerLife/Scenes/Bench45.unity`、`Assets/SoccerLife/Scripts/Bench45Runner.cs`、`Assets/_Recovery/`（5 シーン）
   - `Assets/SoccerLife/Characters/` のうち未参照 18 ファイル
2. **第 2 段（APK 削減効果が最大／APK 元データ −43.90 MB）**
   - `Assets/Scenes/SampleScene.unity` から古いテスト配置オブジェクト 3 体（`char20v6_body`・`old_char20_body_bald_3k_run`・`Meshy_AI_Little_Soccer_Star_20261209_animated_mixamo_Run_03`）を削除して保存。
   - `Assets/SoccerLife/Scripts/Main3DLoadTest.cs` から旧モデル負荷テスト経路（`Load3D/char3d_load`・`ShowOldModel`）を削除（負荷テストは現行 `char2_*` のみに統一）。
   - そのうえで、`char3d_load.prefab`、旧 4 スクリプト（`BodyTexture25`・`FaceParts25`・`HairAttach25`・`TeamKitColors`）、旧 2 シェーダー（`FaceDecal25`・`ToonKeyColor`）、および `Assets/SoccerLife/Characters/` の残り 15 ファイル（フォルダごと）を削除。
3. **第 3 段（T-039 完了後／APK 元データ −2.27 MB）**
   - `Assets/Resources/MainScreen/day_off.png` を削除。
4. **第 4 段（2D メイン画面廃止・3D 一本化と同時／APK 元データ −9.10 MB）**
   - `MainScreenView.GradeForLevel`（`ClubDialogView.cs` で使用）と `ClubhouseRect`（`GroundCrowd.cs` で使用）を移設・整理し、`GameRunner.cs` の 2D メイン画面分岐を撤去したうえで、`MainScreenView.cs` と `MainScreen/` の建物絵 9 枚（`clubhouse_01〜03`・`stadium_01〜03`・`training_01〜03`）を削除。
   - `GroundCrowd.cs` から 2D 歩行スプライト生成・描画を外し、`AvatarLibrary.cs` から `suit_front_02〜06`・`suit_side_01〜06` の読み込みを外したうえで、該当 66 ファイルを削除（`suit_front_01_*` は立ち絵代用のため残す）。
   - **注意**：`MainScreen/main_bg.png` は `SkillTrainingView.cs` でも使っているため、特訓画面の背景を別途差し替えるまでは消さないこと。
