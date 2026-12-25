# 確認の結果（書く人：確認役）

新しい記録を上に追加してください。書き方：

```
## 2026-12-16 T-000 タスク名（確認役）
- 判定：OK ／ 差し戻し
- 見たもの：コミット（番号）、STATUS.md の記録
- 完了条件：満たしている ／ 満たしていない（どこが）
- 直してほしい点：（差し戻しのとき、具体的に）
- 気になったこと（直さなくてよいもの）：
```

---

## 2026-12-25 T-069 優勝の場面：カップを両手で抱えたままにし、選手をスポットライトで照らす。髪を上げた子のおでこの濃い影も直す（確認役）
- 判定：OK
- 見たもの：
  - コミット f13d454（親 ab2bf78＝T-067 との差分。途中コミット 4664053 に絵 3 枚と STATUS を足して作り直した 1 つ）
  - `ai/STATUS.md` の記録
  - 絵 3 枚：`unity_start.png`・`unity_cheer.png`・`unity_forehead.png`
- 完了条件：満たしている
  - 指示役の `T-069.patch`（6 ファイル）を親コミットのファイルに当てると、6 ファイルともコミットと同じ中身になった。AdvCharacter・TheaterSet は CRLF にして当て、git の中はどれも LF。作業役が足したものや直したものは無い。
  - 新しいファイルの `.meta` 2 つ（`TheaterBeam.shader.meta`・`StageBeams.cs.meta`）はある。
  - `CHANGES_NEXT.md` には指定の 2 行が入っている。前からあった 17 行が消えているが、これは v0.47.0 の APK ビルド（12/25 22:16）でリリースノートに移ったもの。`Builds/RELEASE_NOTES.txt` に 17 行そのまま入っているのを確かめた。
  - 絵 3 枚の LFS ポインタは、作業フォルダの絵の sha256 と同じ。
  - 絵で見たこと：
    - キャプテン（前の列のまん中）は、始まりも喜びも、カップを胸の前で両手に抱えている。T-067 のように頭に乗って見えることはなくなった。
    - 台・ボード・選手は明るい金色に照らされ、背景の空と観客席は夜のまま。
    - 後ろの光のすじは、始まりではまん中に寄り、喜ぶときには外へ開いている。顔は白く飛んでおらず、「CHAMPIONS」も読める。板の四角いふちは見えない。
    - `unity_forehead`（u04・m05・m04・w07 × 昼・夕方・夜）では、どれもおでこに濃い影や色の境目は無い。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - `unity_forehead` の m05（2 列目）と w07（4 列目）では、前髪の上に眉がうすく透けて見える。アニメの絵ではよくある描き方で、今回の変更で起きたものかどうかは絵だけでは分からない。気になるかどうかは、ユーザーに端末で見てもらう。
  - fps 590 はエディタで測った数字なので、重さは端末で見てもらう。
  - Assets/_Recovery のシーン 2 つはまだ残っている（前回と同じ）。

## 2026-12-25 T-067 リーグ優勝とカップ優勝の場面を 3D で見せる（確認役）
- 判定：OK
- 見たもの：
  - コミット ab2bf78（親 8c7cb41＝T-068 との差分。cdf8aee → f871ca7 → ab2bf78 と 2 回作り直した最後の 1 つ）
  - `ai/STATUS.md` の記録
  - 絵 3 枚：`unity_hold.png`・`unity_lift.png`・`unity_banner_cup.png`
- 完了条件：満たしている
  - 指示役の `T-067.patch`（9 ファイル）を親コミットのファイルに当てると、8 ファイルはコミットと同じ中身になった（改行だけ違う。CupService・GameRunner・TheaterSet・AdvCharacter は CRLF にして当てた）。
  - 残る `AwardScene.cs` の違いは、先頭の `using SoccerClub.Core;` の 1 行だけ。パッチのままだと `Gender` が見つからず CS0103 になるので、作業役の足し方は正しい。
  - 新しいファイルの `.meta` 2 つ（`GameSession.Title.cs.meta`・`AwardScene.cs.meta`）はある。
  - `CHANGES_NEXT.md` に足されたのは 1 行（`- リーグ優勝とカップ優勝の表彰式を 3D で見せる場面を追加`）だけ。
  - 絵 3 枚の LFS ポインタは、作業フォルダの絵の sha256 と同じ。
  - 絵で見たこと：
    - 赤いシャツのリーグ優勝は、2 段の台に 11 人が並び、メダル・賞状・「優勝」の盾・紙吹雪がある。
    - 黄色いシャツのカップ優勝は、下に「カップ優勝！／アヒル・ヴィレッジ」の帯と「倍速 ×1」の表示がある。
    - `unity_hold` は、前の列のまん中の選手が胸の前でカップを持っている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - `unity_lift` では、カップが前の列のまん中の選手の頭の真上に乗っているように見える。手と腕は頭に隠れて見えないので、「持ち上げている」より「頭に乗っている」に見えるかもしれない。STATUS では、手とカップの間は頭 1 つ分で見本どおりとある。気になるかどうかは、ユーザーに端末で見てもらう。
  - 場面を作る最初のコマが最大 287.8 ms かかる（2 回目からは 2.7 ms）。優勝のときに一瞬止まって見えないか、端末で見てもらう。
  - 指示役のパッチには `using` が 1 行足りなかった（次から渡す前にコンパイルを通すとよい）。
  - Assets/_Recovery のシーン 2 つはまだ残っている（前回と同じ）。

## 2026-12-25 T-068 ユニフォームを、胴と袖がつながった 1 枚の布に作り直す。腕の上げ方も直す（確認役）
- 判定：OK
- 見たもの：
  - コミット 8c7cb41（親 9368554＝T-066 との差分。途中コミット f0fca0b に `unity_save.png` を足して作り直した 1 つ）
  - `ai/STATUS.md` の記録（3 回分）
  - 絵：`unity_wave.png`・`unity_stand_walk_sit.png`・`unity_colors.png`・`unity_match.png`・`unity_save.png`（見本 `見本.png` と見比べ）
- 完了条件：満たしている（1〜3・5〜8 の数字と連続の絵は STATUS の実測）
  - 範囲：変わったのは次のものだけ。ほかの服の素材・試合の動きのデータは変わっていない。
    - zip の 3 ファイル（入れ替えた `adv_uniform.fbx`、新しい `adv_body_uniform.png` と .meta）
    - パッチの 4 ファイル
    - `CHANGES_NEXT.md`
    - `ai/assets/T-068/` の絵 5 枚
  - 素材：
    - `adv_uniform.fbx`・`adv_body_uniform.png` は、LFS の sha256 が zip の中のファイルと同じ。`adv_body_uniform.png.meta` も zip と同じ。
    - `adv_uniform.fbx.meta` は T-066 のまま（`isReadable: 1`・`animationType: 2`）。
    - `adv_body_uniform.png.meta` は、`adv_body.png.meta` と guid 以外が同じ。
  - パッチ：`T-068.patch` を当てた。
    - `SoccerLifeAdvFace.shader`・`AdvCharacter.cs` は CRLF にすると当たる。
    - 4 ファイルすべて、コミットと同じ中身になった。
  - `CHANGES_NEXT.md`：決まりの 2 行がある。
  - 絵：
    - 手を振る：振りの両端（正面と斜め）で、肩と袖がつながっている。すき間や折れた線は見えない。
    - 立つ・歩く・座る：正面と斜めで、すそが引っぱられていない。袖も体に埋まっていない。
    - 色：黄・白・黒・赤の 4 通りで、シャツ・パンツ・ソックスの色が替わっている。えりと肩に白っぽい跡は無い。
    - 試合：走る・シュート・喜ぶなど 6 つの動きで、脇と袖が崩れていない。
    - セーブ：ホームが赤、アウェイが水色、キーパーが黄で分かれている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - `unity_save.png` は引きの絵で、横っ飛びのキーパーが小さい。脇や袖の形はこの絵では見分けられない。寄りの絵（`gk_dive_l`）は STATUS の記録だけ。
  - fps の「入れる前」と「入れた後」は、測り方が違う。前は EditMode で 120 コマ × 3 回、後は PlayMode で 40 コマ × 3 回。後の 3 回は 409〜1192 fps とばらつきが大きく、平均がほぼ同じでも比べる材料としては弱い。端末で試合の重さが変わらないかを、次の APK で見てもらうとよい。
  - 黒いシャツでは、袖とえりのふちを「シャツより少し暗い色」にしても見分けられない（白・黄・赤では分かる）。

## 2026-12-25 T-066 季節の舞台・浴衣・仮装・鬼の面・帽子を入れ、ユニフォームの腕の付け根を直す（確認役）
- 判定：OK（腕と袖の付け根の直しは、指示役の決めたとおり T-068 へ移った）
- 見たもの：
  - コミット 9368554（親 10d9432＝T-065 との差分）
  - `ai/STATUS.md` の記録（途中の回と、残りを確かめた回の 2 つ）
  - 絵：`unity_setsubun.png`・`unity_valentine.png`・`unity_tanabata.png`・`unity_summer.png`・`unity_halloween.png`・`unity_newyearseve.png`・`unity_xmas_bench.png`・`unity_xmas_cafeteria.png`・`unity_arm.png`
- 完了条件：満たしている（3〜8 の数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。台本のセリフ・2D の会話・優勝の場面は変わっていない。`T-066_arm.patch` は当てられていない。
    - zip 2 つの中身 144 ファイル（舞台の物と背景、服 4 つと `adv_uniform.fbx`、CSV 3 つと `AdvAccessories.bytes`、どれも .meta つき）
    - パッチの 6 ファイル
    - `CHANGES_NEXT.md`・`ai/theater-commands.md`
    - `ai/assets/T-066/` の絵 9 枚
  - zip：144 ファイルのうち 139 は、コミットと同じ（LFS の物は sha256、ほかは中身で比べた）。
    - 残りの 5 つは、服の FBX 5 つの .meta。どれも `isReadable` が 0 → 1、`animationType` が 0 → 2 の 2 行だけ違う。作業役が書いたとおり、zip の .meta のままでは服を差し替えられないための直しで、正しい。今の `adv_hoodie.fbx.meta` とは guid 以外が同じになった。
    - 指示役へ：次に服の .meta を作るときは、この 2 つの値にすること。
  - CSV：
    - `TheaterScripts.csv`：消えた 97 行は、クリスマス 5 本の舞台の列が「クリスマスベンチ」「クリスマス食堂」に変わった行だけ。ほかは足した行。
    - `TheaterSets.csv`・`AdvAccessoryTable.csv`：足した行だけで、消えた行は無い。
  - パッチ：`T-066.patch` を当てた。
    - `TheaterStage.cs` 以外の 5 ファイルは、CRLF にすると当たる。
    - 6 ファイルすべて、コミットと同じ中身になった。
  - `CHANGES_NEXT.md`：決まりの 4 行がある。`ai/theater-commands.md` に、命令「面」と舞台 9 つの立ち位置が足されている。
  - 絵：
    - 節分：右の人が赤鬼の面をかぶり、左の人は青鬼を頭にのせている。「鬼は外」「福は内」の札。
    - バレンタイン：夕方のベンチ。2 人が座り、ハートの風船とプレゼント。
    - 七夕：夜。笹と、ちょうちんと、ほたる。
    - 夏祭り：夜。たこ焼きとかき氷の屋台。女性は花の髪飾りつきの白い浴衣、男性は縞の浴衣。
    - ハロウィン：夜。男性は吸血鬼、女性は帽子つきの魔女。かぼちゃとお菓子の机。
    - 大みそか・クリスマス食堂・クリスマスベンチ：私服で座っている。机やベンチに埋まっていない。
    - 腕：手を振ると、すそは引っぱられず、袖も体に埋まっていない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 腕を一番上げたとき、袖の上の付け根に小さな折れ線が見える（作業役の記録、`unity_arm.png`）。ユーザーの「袖の付け根は直して」を受けて、T-068 でユニフォームを作り直す。
  - 帽子 4 種 × 髪型 11 種の絵と、吹き出しと重ならない絵は、STATUS の記録だけでファイルは無い。
  - 夏祭りで `storyCleared=False` になったのは、テストで 2 本を同じフレームで続けて閉じたためと分かった。1 本ずつフレームを分けると、夏祭りもハロウィンも次へ進んだ。

## 2026-12-25 T-065 ジャージと私服を入れ、スーツの首元とすそを直す。フロントの詳細も 3D の写真にする（確認役）
- 判定：OK（条件 4 の「スタッフ」タブと条件 5 の「フロント」タブは、指示役の決めたとおり次の開発ビルドでユーザーが見る）
- 見たもの：
  - コミット 10d9432（親 f8c86e8＝T-064 との差分）
  - `ai/STATUS.md` の記録
  - 絵：`unity_track.png`・`unity_front.png`・`unity_suit_neck.png`・`unity_casual_stand.png`・`unity_casual_walk.png`・`unity_casual_sit.png`（見本 `wear/ジャージと私服の見本.png` と見比べ）
- 完了条件：エディタで見られる所は満たしている（1・6・7・8 の数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。台本・メイン画面を歩く小さいキャラ・`wear/` の素材は変わっていない。
    - 新しい素材 6 個と .meta 6 個
    - 入れ替えた `adv_suit.fbx`・`adv_body_suit.png`（2 つ一緒。.meta は前のまま）
    - パッチの 7 ファイル
    - `CHANGES_NEXT.md`
    - `ai/assets/T-065/` の絵 6 枚
  - 素材：
    - FBX 4・PNG 4 は、LFS の sha256 が `ai/assets/wear/` のファイルと同じ。
    - 新しい .meta 6 個は `wear/meta/` と同じ（改行だけ無視して比べた）。
  - パッチ：`T-065.patch` を当てた。
    - `AdvCharacter.cs`・`AdvLook.cs`・`AdvPortraitStudio.cs`・`TheaterDirector.cs` は CRLF にすると当たる。
    - 7 ファイルすべて、コミットと同じ中身になった。`ClubDialogView.MainDetail.cs` の BOM も残っている。
  - フロント：`ClubDialogView.NewFront.cs:114` と `ClubDialogView.MainDetail.cs:86` は同じ直し方。3D のときは 2D の絵を渡さず、`staffPhoto` を渡す。
  - `CHANGES_NEXT.md`：決まりの 3 行がある。
  - 絵：
    - コーチの特訓：ヘッドコーチの胸元に、白いファスナーのジャージが見える。
    - フロントの詳細（メイン画面から）：秘書の顔が 3D で、紺のスーツ。
    - スーツの首元：正面・斜め・うなずきのアップで、首と頭の間にすき間が無い。
    - 私服：男性はパーカーとズボン、女性はニットとキュロット。人ごとに色が違う。
    - 歩き：私服・スーツ・ジャージとも、すそが足に引っぱられていない。
    - 座り：床・公園のベンチ・会議室のいす・食堂のいすで、突き抜けや浮き沈みは見えない。
- 直してほしい点：なし
- 残り（ユーザーが開発ビルドで見る）：
  - クラブハウスの「スタッフ」タブで、チームスタッフの詳細がジャージの顔になるか。
  - クラブハウスの「フロント」タブ（一覧・詳細・採用の候補）で 3D の顔が出るか。設定を 2D にしたら元の絵に戻るか。
  - エディタでは、作業役のクリックがタブに届かず開けなかった。コードはメイン画面のフロント詳細と同じ直し方なので、出ると見ている。採用の候補が同じ所を通るかは、コードからは決めていない。
- 気になったこと（直さなくてよいもの）：
  - `unity_front.png` は、クラブハウスのフロントタブではなく、メイン画面からのフロント詳細の絵。

## 2026-12-25 T-064 日常・季節・「友達になる」を、本編で 3D の劇にする（倍速つき）（確認役）
- 判定：OK
- 見たもの：
  - コミット f8c86e8（親 7aec2a3＝T-063 との差分）
  - `ai/STATUS.md` の記録
  - 絵：`unity_daily.png`・`unity_daily_result.png`・`unity_friend.png`・`unity_season.png`・`unity_fast.png`
- 完了条件：満たしている（1〜10 の数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。台本（`TheaterScripts.csv`）・親友より先の関係イベント・2D の会話・デバッグの劇は変わっていない。`ai/assets/season/` もコミットに入っていない。
    - パッチの 8 ファイル
    - 新しい 3 ファイルの .meta（guid だけの形）
    - `CHANGES_NEXT.md`
    - `ai/assets/T-064/` の絵 5 枚
  - パッチ：`T-064.patch` を当てた。
    - `GameRunner.cs`・`Main3DHook.cs`・`TheaterDirector.cs` は CRLF にすると当たる。
    - 8 ファイルすべて、コミットと同じ中身になった。
  - 通常のビルド：`TheaterStage` と、そこから呼ぶ `TheaterTestController.RequiresAdultActors` には `#if` が無い。デバッグ用でないビルドでも使える。
  - `GameSession.DailyTalk.cs`：週 2 回から週 1 回になり、日の締めで 2 人のコンディションが +5。能力は変えていない。
  - `CHANGES_NEXT.md`：決まりの 2 行がある。
  - 絵：
    - 日常の劇：練習場で 2 人が話す。右上に「倍速 ×1」。
    - 結果：「親密度 +5　コンディション +5」が下に出る。
    - 倍速：ボタンがオレンジの「倍速 ×2」になり、セリフは同じ行のまま進んでいない。
    - 友達になる：1 人がベンチに座り、もう 1 人が立って話す。
    - お花見：桜・シート・ちょうちんの舞台で始まる。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 劇が始まるコマは、2 回目から平均 268ms、初回は 708ms（エディタでの数字）。会議室の会話（T-063）より重い。メモリとテクスチャの数は 5 回くり返しても増えない。端末で吹き出しを押したときに引っかからないかは、次の APK で見てもらうとよい。
  - 時間があればの「100 年シミュレーターで恋人・夫婦の組の数を比べる」はしていない。週 1 回にした影響は、まだ数字が無い。
  - `ai/STATUS.md`・`ai/TASKS.md` は、このコミットに入っていない。いつもどおり次のコミットに入る形。

## 2026-12-25 T-063 スーツの体とクラブ会議室を入れる。会議室・スポンサー・施設の提案・ロッカールーム・監督インタビュー・スタッフの絵を 3D の写真に替える（確認役）
- 判定：OK
- 見たもの：
  - コミット 7aec2a3（親 df4939d＝T-062 との差分）
  - `ai/STATUS.md` の記録
  - 絵：`unity_meeting.png`・`unity_sponsor.png`・`unity_support.png`・`unity_locker.png`・`unity_manager.png`・`unity_staff.png`・`unity_boardroom.png`（見本 `スーツの体の見本.png` と見比べ）
- 完了条件：満たしている（1・3・6・8 の数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。`TheaterScripts.csv`・2D の絵と部品・会話の文・試合の計算は変わっていない。
    - 素材 13 個と .meta 13 個
    - パッチの 13 ファイル
    - `CHANGES_NEXT.md`
    - `ai/assets/T-063/` の絵 7 枚
  - 素材：
    - FBX・PNG・JPG の 13 個は、LFS の sha256 が `ai/assets/T-063/`（`room/` を含む）のファイルと同じ。
    - .meta 13 個は `meta/` と同じ（改行だけ無視して比べた）。
  - パッチ：`T-063.patch` を当てた。
    - `TheaterSets.csv`・`AdvCharacter.cs`・`AdvPortraitStudio.cs` は CRLF にすると当たる。
    - 13 ファイルすべて、コミットと同じ中身になった。`SponsorOfferView.cs` の BOM も残っている。
  - `TheaterSets.csv`：末尾に足された 27 行は `room/TheaterSets_board.csv`（見出しの行を除く）と同じ。ほかの行は変わっていない。
  - `CHANGES_NEXT.md`：決まりの 2 行がある。
  - 絵：
    - 会議室：秘書が紺のスーツ。後ろは 3D の部屋で、札と文字が読める。
    - スポンサー：営業部が黒のスーツ。契約書とボタンが読める。
    - 施設の提案：事業部がグレーのスーツ。
    - ロッカールーム：監督が茶のスーツ、キャプテンは赤のユニフォーム。話しているキャプテンのほうが明るい。
    - 監督インタビュー：同じ監督が同じ髪と茶のスーツ。顔は枠から切れていない。
    - クラブハウス：監督はチームスタッフなのでユニフォーム。髪はほかの画面と同じ。「フロントはスーツ、チームスタッフはユニフォーム」の決まりどおり。
    - クラブ会議室の舞台：長机・いす・トロフィー棚・作戦ボードがあり、2 人がいすに座って、机にめり込んでいない。
    - スーツの首元・手元にすき間やユニフォームの残りは見えない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 指示役へ：「替える所」の「フロントの丸い顔」は、古いフロントの画面（`ClubDialogView.cs`）だけが替わった。今使われている新しいクラブハウスの「フロント」タブ（`ClubDialogView.NewFront.cs:114`）と、メイン画面からフロントを開いた詳細（`ClubDialogView.MainDetail.cs:86`）は 2D のまま。どちらもパッチの範囲外なので、作業役が手を入れなかったのは正しい。次のパッチで入れるか決めること。
  - スポンサー契約終了の画面で、`Master/MeetingSponsorCut` が無いというエラーが 1 件出る。T-063 より前からあるもの。
  - 「作戦ボードの前に立つ」場面と昼・夕方・夜の背景は、絵が無く STATUS の記録だけ。
  - 会議室の会話の最初のコマは、2 回目から平均 148ms・最大 234ms、初回は 303ms（エディタでの数字）。テクスチャの数は 18,757 から増えない。端末で会話の入りが引っかからないかは、次の APK で見てもらうとよい。

## 2026-12-25 T-062 選手の顔と立ち絵を 3D の写真に替える。メイン画面の初めの設定も 3D にする（確認役）
- 判定：OK
- 見たもの：
  - コミット df4939d（親 63e16ec＝T-061 との差分）
  - `ai/STATUS.md` の記録
  - 絵：`unity_talk.png`・`unity_clubhouse.png`・`unity_party.png`・`unity_lineup.png`・`unity_duel.png`・`unity_ratings.png`（見本 `顔と立ち絵の3D写真の見本.png` と見比べ）
- 完了条件：満たしている（2〜7の数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。試合の計算・スタッフの絵・2D の絵の部品は変わっていない。
    - パッチの20ファイル（新しい2つの .meta を含む）
    - `CHANGES_NEXT.md`
    - `ai/assets/T-062/` の絵
  - パッチ：`T-062.patch` を当てた。
    - `GameRunner.cs`・`AdvCharacter.cs` は CRLF にすると当たる。
    - 19ファイルは、コミットと同じ中身になった。
    - 残りの `AvatarPhotos.cs` の違いは、79・81行目の `Time.frameCount` を `UnityEngine.Time.frameCount` にした2か所だけ。作業役が書いたとおり、`SoccerClub.Time` と名前がぶつかってコンパイルできなかった所の直しで、正しい。
  - `CHANGES_NEXT.md`：APK で消えたあとに、決まりの3行がある。
  - 絵：
    - 会話：2人とも 3D の立ち絵。星のヘアピンや髪の色が出ている。
    - クラブハウス：選手の詳細の顔が 3D。
    - お花見パーティ：選手の一覧の顔が全部 3D で、メガネ・猫耳なども付いている。
    - スタメン：ピッチ図の顔と控えの顔が 3D。
    - 勝負の札：両方の顔が 3D。負けた側は暗くなる。シュートの人はアウェイの入れ替え後の黒いシャツで、ピッチの選手と同じ。
    - SAVE!：左にずれて、札と重なっていない。
    - 枠：顔が切れたり、逆さまになったり、背景が黒くなったりしていない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 指示役へ：今の `AvatarPhotos.cs` は `UnityEngine.Time.frameCount` に直っている。次にこのファイルのパッチを作るときは、こちらを元にすること。
  - 「替える所」に入っていた選手評価のボードには、もともと顔の枠が無い（絵 `unity_ratings.png` も名前と点数だけ）。顔を出すかどうかは指示役が決めること。試合後の 3D の顔は、ヒーローインタビューで確かめてある（STATUS）。
  - スタメン紹介の 1コマは描く処理だけなら最大 23ms。壁時計で 109ms のコマもあったが、作業役はエディタを前に出していなかったためと見ている。端末で入りが引っかからないかは、次の APK で見てもらうとよい。

## 2026-12-25 T-061 髪型を 6 種増やす（5 → 11 種）。動物の耳の左右の高さをそろえる。試合の全員を本人の髪型で出す（確認役）
- 判定：OK
- 見たもの：
  - コミット 63e16ec（親 0879f25＝T-059 との差分）
  - `ai/STATUS.md` の記録
  - 絵：`unity_hair_1.png`・`unity_hair_2.png`・`unity_ears.png`・`unity_match_hair.png`（見本 `髪型6種の見本.png`・`ツンツンの耳 直す前と後.png` と見比べ）
- 完了条件：満たしている（2〜7の数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。`soccer_motion.bytes`・メイン画面のキャラ・2D の絵は変わっていない。
    - `Resources/Adv/` の新しい髪型 6種の FBX・PNG と .meta（24個）
    - `AdvAccessories.bytes`
    - パッチの4ファイル
    - `CHANGES_NEXT.md`
    - `ai/assets/T-061/` の絵
  - 素材：
    - FBX 6・PNG 6 は、LFS の sha256 が `ai/assets/T-061/` のファイルと同じ。
    - `AdvAccessories.bytes` は、git の中身の sha256 が指示役のファイルと同じ（c4cfd5a3…）。.meta は今までのまま。
    - .meta 12個は、指示役が置いた .meta と1文字も違わない（guid も同じ）。
  - パッチ：`T-061.patch` を当てると、4ファイルともコミットと同じ中身になった。
    - `AdvCharacter.cs` は CRLF にすると当たる。
    - `MatchPitchStage.Match.cs`・`MatchPitchStage.Motion.cs`・`MatchSceneCast.cs` はそのまま当たる。
  - `CHANGES_NEXT.md` に決まりの2行がある。
  - 絵：
    - 男性3種（ツンツン・マッシュ・前髪上げ）と女性3種（ツインテール・大きなおだんご・ウェーブのロング）は、正面・斜め・横・後ろとも見本と同じ形。
    - おでこや耳に点は見えない。
    - ツンツンに付けた猫耳・熊耳・ウサ耳は、正面でも斜めでも左右の高さがそろっていて、見本の「直した後」と同じ。
    - 試合の絵では、ツインテールの人や前髪上げの人など、髪型の違う選手が並んでいる。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 試合の準備と場面の切り替えの時間が、T-059 より長い。
    - 1試合目：準備の1コマが最大 382ms、場面の切り替えが最大 149ms（T-059 は 31ms・8ms）。
    - 作業役の説明では、Unity の画面を前に出していないときの数字で、続けて測った2試合目は 27ms・10ms。
    - 髪型 11種の形を最初に作る分が、1試合目に乗っていると思われる。
    - 端末で最初の試合の入りが引っかからないかを、次の APK で見てもらうとよい。
  - fps の測り直しは「装飾ありのほうが速い」という結果で、エディタの数字は揺れが大きい。T-060 の 256→168 も、測る順番のせいだったと見てよい。重さは端末で確かめるのが確実。
  - メモリの始まりの値（2247MB）が T-059（2065MB）と違うのは、エディタの状態の違い。5試合くり返しても、材質は 122 のまま増えていない。

## 2026-12-25 T-059 本番の試合画面を 3D に入れ替える（設定で 2D にも戻せる）（確認役）
- 判定：OK
- 見たもの：
  - コミット 0879f25（親 7762b46＝T-060 との差分）
  - `ai/STATUS.md` の記録
  - 絵：`unity_goal.png`・`unity_save.png`・`unity_steal.png`・`unity_replay.png`・`unity_board.png`・`unity_setting.png`
- 完了条件：満たしている（1〜9の通し再生・数字・メモリ・色の組は STATUS の実測）
  - 範囲：変わったのは次のものだけ。
    - パッチの17ファイル（新しい5つの .meta を含む）
    - `CHANGES_NEXT.md`
    - `ai/assets/T-059/` の絵
    - 試合の計算（`Match/`）は変わっていない。
  - パッチ：`T-059.patch` を T-060 のあとのファイルに当てた。
    - `GameRunner.cs`・`Main3DHook.cs`・`AdvCharacter.cs`・`TheaterDirector.cs` は、作業フォルダと同じ CRLF にすると当たる。
    - ほかはそのまま当たる。
    - 17ファイルとも、コミットと同じ中身になった。
  - `CHANGES_NEXT.md` に決まりの1行がある。
  - 絵：
    - ゴール：GOAL!! の札が出ている。
    - セーブ：アウェイの攻撃で左のゴールへ攻め、キーパーが跳んでいる。SAVE! と勝負の札（シュート対キーパー）、スコア、時計が出ている。
    - 奪う場面：短い場面で、勝負の札（パス対ディフェンス）が出ている。
    - リプレイ：ホームの攻撃で右のゴールへ攻めている。上下の黒帯、四すみの金のかぎ、REPLAY の札が出ている。
    - ハーフタイム：ボードの後ろに 3D のピッチと選手が映っていて、黒くなっていない。
    - 設定：表示の設定に「試合画面（次の試合から）2D／3D」があり、枠の中に収まっている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 色の入れ替えのあとでも近いクラブの組が 15 あり、どれも1色だけのクラブがアウェイの側にいる（STATUS）。とくに近いのは次の組。
    - ラッコ（アウェイ）対コアラ：0.010
    - ペンギン対シマエナガ：0.018
    - ラッコ（アウェイ）対モモンガ：0.018
    - ラッコ（アウェイ）対ハリネズミ：0.019
  - 端末で見分けにくいようなら、1色のクラブに2つ目の色を決めるかどうかを指示役が決めること。
  - 長さ・メモリ・待ち時間は、エディタで測った数字。試合のあとはメモリが元に戻り、材質も 137 のまま。端末での fps とメモリは、次の APK で見てもらうとよい。

## 2026-12-25 T-060 キャラの装飾8種（メガネ・猫耳・熊耳・ウサ耳・リボン・花・星のヘアピン）を、3Dの劇と試合の3Dのキャラに付ける（確認役）
- 判定：OK
- 見たもの：
  - コミット 7762b46（親 7a68f18＝T-058 との差分）
  - `ai/STATUS.md` の記録
  - 絵：`unity_acc_1.png`・`unity_acc_2.png`・`unity_match_acc.png`・`unity_bunny_emote.png`（見本 `accessories_preview.jpg` と見比べ）
- 完了条件：満たしている（2・3・5・6の数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。メイン画面のキャラ・2D の絵には手を入れていない。
    - `Resources/Adv/` の2つ（と .meta）
    - パッチの4ファイル（新しい `AdvAccessory.cs` の .meta を含む）
    - `TheaterTestController.cs`
    - `CHANGES_NEXT.md`
    - `ai/assets/T-060/` の絵
  - 素材：
    - `AdvAccessories.bytes` は、sha256 が指示役のファイルと同じ（8925e2c2…）。
    - `AdvAccessoryTable.csv` も同じ中身。
  - パッチ：`T-060.patch` を当てた。
    - `AdvCharacter.cs`・`TheaterDirector.cs` は CRLF にすると当たる。
    - 4ファイルとも、コミットと同じ中身になった。
  - `TheaterTestController.cs`：
    - 役者A・B の欄の右に「装飾 ◀ ▶」があり、おまかせ（null）→なし（空）→8種の順に回る。
    - 選んだ装飾は `TheaterActorInfo.Accessory` に入る。
    - 続きの話は役者を作り直さないので、同じ装飾のまま。
    - 「2人ともランダムに戻す」で装飾もおまかせに戻る。
    - セーブには書いていない。
  - `CHANGES_NEXT.md`：APK で消えたあとに、決まりの1行がある。
  - 絵：
    - 8種とも見本と同じ位置と向きに付いている。
    - メガネの線の奥に目が見える。
    - 試合の絵では猫耳・熊耳・メガネの選手が見分けられる。
    - ウサ耳と「！」の吹き出しは重なっていない。題字も出ていない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 「パスからゴール」の fps は、エディタで 256→168（1コマ 3.9ms→6.0ms）。装飾を付けたのは 14人中 5人。数は少ないのに 2ms 増えているので、端末で fps が落ちていないかを次の APK で見てもらうとよい。

## 2026-12-25 T-058 試合の3D化の第3段：本番の試合で使う準備（セーブ・枠外・ポスト・短い場面、左へ攻める向き、両クラブの色、場面の選び方）（確認役）
- 判定：OK
- 見たもの：コミット 7a68f18（親 84e411a＝T-057 との差分）、`ai/STATUS.md` の記録、`unity_save.png`・`unity_post.png`・`unity_miss.png`・`unity_left_goal.png`。
- 完了条件：満たしている（動きの見比べ、1〜5の数字、待ち時間、20試合の検証は STATUS の実測）
  - 範囲：変わったのは次のものだけ。`MatchScreenView` と試合の計算は変わっていない。
    - `soccer_motion.bytes`
    - パッチの4ファイル（新しい2つの .meta を含む）
    - `MatchPitchTestController.cs`・`TheaterTestController.cs`
    - `QualitySettings.asset`
    - `CHANGES_NEXT.md`
    - `ai/assets/T-058/` の絵
  - `soccer_motion.bytes`：git の中身の sha256 が `ai/assets/T-058/soccer_motion.bytes` と同じ（b0011533…）。
  - パッチ：`T-058.patch` は前のコミットのファイルにそのまま当たる。結果の4ファイル（`MatchPitchStage.cs`・`MatchPitchStage.Motion.cs`・新しい `MatchPitchStage.Match.cs`・`MatchScenePlan.cs`）は、コミットと同じ中身。
  - `MatchPitchTestController.cs`：
    - 「左へ攻める」は、オンのとき `ShowMatchScene(id, false)` で出し、`SeekMatchScene` で時刻を進める。場面の長さに 0.8秒を足した所で最初に戻る。再生中に切り替えると、同じ場面を出し直す。
    - 場面のボタンは1行5つで折り返し、その下の行に切り替えと動きのボタンが並ぶ。行が増えると、枠は上へ伸びる。
  - `QualitySettings.asset`：Ultra の影の3つが `2`・`4`・`150` に戻った。中身は、自動バックアップ b30e2d8 の前のファイルと同じ（64f8aba）。
  - `TheaterTestController.cs`（18歳以上）：
    - `RequiresAdultActors` は、きっかけが「恋人になる」「夫婦になる」、または段階が「恋人」「夫婦」のとき true。
    - 手で選んだ人が18歳未満なら、外して選び直す。
    - 18歳以上がそろわないときは再生しない。台本一覧に赤い帯で理由を出す。
    - 役者を選ぶ欄に年齢も出る。
  - `CHANGES_NEXT.md` に決まりの2行がある。
  - 絵：
    - セーブ：横っ飛びしたキーパーの手の所にボールがある。
    - ポスト：ボールがバーより上にはねている。
    - 枠外：ボールがバーの上を越えている。
    - 左へ攻めるゴール：左のゴールの網にボールが入っている。看板の文字（SL SPORTS・SOCCER LIFE・GO FOR GOAL）は正しい向き。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 選手のいないクラブ（squad が空）では、今までどおり名前だけの仮の2人（年齢なし）で再生される。デバッグだけの話なので問題ない。
  - 前回の確認で指摘した `Assets/_Recovery/` の復元用シーン2つは、まだ残っている。
  - 場面の合計時間は、1試合で平均 28秒・最長 46秒（STATUS）。T-059 で本番の画面に入れたときに、長さが合っているかをユーザーに見てもらうとよい。

## 2026-12-25 T-057 3Dの劇：デートスポットの舞台4つ（公園・遊園地・水族館・ショッピング）を足す（確認役）
- 判定：OK
- 見たもの：コミット 84e411a（親 d1f77f9＝T-056 との差分）、`ai/STATUS.md` の記録、`unity_park.png`・`unity_funpark.png`・`unity_funpark_night.png`・`unity_aquarium.png`・`unity_shopping.png`・`unity_love_b_05.png`（見本 `preview_park.jpg`・`preview_fun.jpg`・`preview_aq.jpg`・`preview_mall.jpg` と見比べ）。
- 完了条件：満たしている（1〜6の再生と数字は STATUS の実測）
  - 範囲：変わったのは次のものだけ。
    - `Resources/Theater/` の素材 30個と .meta 30個、CSV 2つ
    - `TheaterTestController.cs`
    - `CHANGES_NEXT.md`
    - `ai/assets/T-057/` の絵
  - 素材：FBX 8・PNG 8・背景 10・床 4 とも、LFS の sha256 が `ai/assets/T-057/` のファイルと同じ。
  - 読み込み設定：guid のほかは、決まりの見本と1行も違わない。
    - FBX 8個：`prop_table.fbx.meta`
    - PNG 6枚：`prop_table.png.meta`
    - `prop_fountain.png`・`prop_teacup.png`：`prop_locker.png.meta`（どれも最大 2048）
    - 背景 10枚：`bg_cafeteria_day.jpg.meta`
    - 床 4枚：`floor_cafeteria.jpg.meta`
    - guid の重なりは無い。
  - CSV：どちらも `ai/assets/T-057/` と同じ中身（改行の違いは除く）。
    - `TheaterSets.csv`：T-056 までの行の変更は、インタビューの床を `floor_interview` にした行と `light_fixed,昼` の行だけ。そのあとに4つの舞台を足してある。
    - `TheaterScripts.csv`：今の 437行（29本）をそのまま頭に残し、38本にしてある。
  - コード：`StartScriptInternal` で、舞台が「帰り道」なら時間帯を夕方で始める。
    - 続けて見る（`forceDay`）でも夕方になる。
    - `keepTime`（「最初から」）のときは今までどおり時間帯を変えない。
    - 書き方はクリスマスイブの所と同じ。
  - `CHANGES_NEXT.md` に決まりの2行がある。
  - 絵：
    - 公園・遊園地・水族館・ショッピングとも、見本と同じ配置と色。
    - 看板の文字（アイス・クレープ・ポップコーン・ふくや・くつの店・ざっか店）は左右逆になっていない。
    - コーヒーカップでは、2人の腰から下がカップに隠れている。
    - ベンチ・ソファには、2人が重ならずに座れている。
    - 遊園地の夜は、電球とライトが光っている。
    - `story_love_b_05`（帰り道）は夕方で始まっている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 作業役のメモにあるとおり、デバッグで役者を選ぶときの「18歳以上」は、`Trigger` が「恋人になる」のときだけ掛かる。「夫婦になる」の `story_love_b` にも掛けるかどうかは、指示役が決めること。
  - ショッピングの長いすに座った絵は無い（STATUS では `story_love_b_04` の step 7 で確かめた）。

## 2026-12-25 T-056 端末確認の直し：試合の動き（キーパー・カメラ・カットのあと）と、3Dの劇（席の向き・最初から場面にいる）（確認役）
- 判定：OK
- 見たもの：コミット d1f77f9（親 8f83dcc＝T-053 との差分）、`ai/STATUS.md` の記録、`unity_gk.png`・`unity_dribble.png`・`unity_after_cut.png`・`unity_seat.png`（見本 `preview_seat.jpg` と見比べ）。
- 完了条件：満たしている（1〜6の再生・数字・待ち時間は STATUS の実測）
  - 範囲：変わったのは次のものだけ。
    - `soccer_motion.bytes`
    - `TheaterSets.csv`
    - パッチの4ファイル
    - `CHANGES_NEXT.md`
    - `ai/assets/T-056/` の絵
  - `soccer_motion.bytes`：git の中身の sha256 が `ai/assets/T-056/soccer_motion.bytes` と同じ（8beb038e…）。
  - `TheaterSets.csv`：`ai/assets/T-056/` と同じ中身。変わったのは席の角度 5か所だけ。
    - 食堂：-60→-45、60→34
    - 会議室：-55→-45、55→34
    - 医務室の丸いす：50→34
  - パッチ：前のコミットのファイルに当てると、結果は4つともコミットと同じ中身になった。
    - `TheaterDirector.cs`・`TheaterSet.cs` は、作業フォルダと同じ CRLF にすると当たる。
    - `SoccerPoseRig.cs`・`MatchPitchStage.Motion.cs` は、`ai/assets/T-056/` の同じ名前のファイルとも同じ。
  - パッチの中身：
    - 影は、頭と腰の真ん中の真下に出る。横になっているときは大きくなる。
    - 「向く：相手」は 45度で止まる。
    - 最初のセリフより前の「登場・移動・向く・表情・座る・立つ」は、画面に出す前に終わらせ、0.5秒の間を置く。
    - `light_fixed` を読む行が入った（T-057 の準備）。
  - `CHANGES_NEXT.md` に決まりの3行がある。
  - 絵：
    - 横っ飛びのあとのキーパーは、ゴール前の芝の上で横になっている。
    - ドリブルの絵は斜め前から映していて、ドリブルする人の両目が見える。
    - カットのあとの絵は、喜ぶ人がいない。みんなが走って試合が続いている。
    - 食堂では、右の席の人（ボブ）の両目と口が見え、見本の「直したあと」と同じ向き。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 劇が始まるときの待ち時間は、エディタで最大 0.29秒（`season_hanami_01` を最初に開いたときだけ 0.47秒）。端末ではもう少し長くなるかもしれないので、次の端末確認で見てもらうとよい。

## 2026-12-25 T-053 3Dの劇：舞台4つ（会議室・医務室・帰り道・インタビュー）を足し、試合後のインタビュー画面の後ろを会社の名前が並ぶボードにする（確認役）
- 判定：OK
- 見たもの：コミット 8f83dcc（親 54a9a9d＝T-052 との差分）、`ai/STATUS.md` の記録、`unity_meeting.png`・`unity_medical.png`・`unity_road_evening.png`・`unity_road_night.png`・`unity_interview.png`・`unity_hero2d.png`（見本 `preview_interview.jpg` と見比べ）。
- 完了条件：満たしている（1〜7の再生と数字は STATUS の実測）
  - 範囲：変わったのは `Resources/Theater/` の素材 35個と .meta、CSV 2つ、`TheaterSet.cs`、`Resources/MainScreen/bg_interview.jpg`（と .meta）、`MatchScreenView.PostShow.cs`、`CHANGES_NEXT.md`、`ai/assets/T-053/` の絵だけ。
  - 素材：FBX 11・PNG 11・背景 10・床 3 とも、LFS の sha256 が `ai/assets/T-053/`・`T-054/`・`T-055/` のファイルと同じ。2か所に置いた `bg_interview.jpg` も同じ。
  - 読み込み設定：guid のほかは、FBX 11個が `prop_table.fbx.meta`、物の PNG 11枚が `prop_table.png.meta`、背景 10枚が `bg_cafeteria_day.jpg.meta`、床 3枚が `floor_cafeteria.jpg.meta` と同じ。`MainScreen/bg_interview.jpg.meta` は `bg_locker_room.png.meta` と同じ。
  - `TheaterSets.csv`：`ai/assets/T-053/TheaterSets.csv` と同じ中身（git の中では改行が LF）。
  - `TheaterScripts.csv`：作業役の見たとおり、指示役の CSV には T-052 の `daily_locker_01` が抜けていた（28本）。コミットの CSV は、T-052 までの 25本をそのまま残し、後ろに指示役の新しい4本の行（45行）をそのまま足した 29本。指示役の CSV のほかの24本は、今の物と同じ。
  - パッチ：`T-054.patch` は `TheaterSet.cs` を作業フォルダと同じ CRLF にすると当たり、`interview2d.patch` はそのまま当たる。結果はどちらもコミットと同じ中身。`interview2d.patch` は step 1・2 だけボードを描いて 22% 暗くし、絵が無ければ今までのピッチに戻る。
  - `CHANGES_NEXT.md` に決まりの2行がある。
  - 絵：
    - 会議室：モニターの文字が左右逆になっていない。いすに座った人は座面に付いている。
    - 医務室：ベッドと丸いすに座れている。
    - 帰り道：夕方は街灯がまぶしすぎず、夜は街灯が光って見える。
    - インタビュー：ボードの文字は正しい向きで、2人の顔とマイクも見える。
    - 2D のヒーローインタビュー：後ろがボードになり、問い・答え・名札が読める。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - インタビューの舞台で「カメラ：寄る」を使うと、画面の下にボードの下の端と床の境目が少し見える（STATUS）。完了条件4のとおり STATUS に書いてあるので、ボードを下へ伸ばすかどうかは指示役が決めること。
  - 指示役の `ai/assets/T-053/TheaterScripts.csv` は `daily_locker_01` が抜けた古い版だった。次に全部入りの CSV を作るときは、今の Assets の CSV から作ること。

## 2026-12-25 T-052 3Dの劇：舞台「ロッカールーム」（ロッカー・長いす・作戦ボード）を足し、デバッグの劇で見られるようにする（確認役）
- 判定：OK
- 見たもの：コミット 54a9a9d（親 b30e2d8＝23:00 の自動バックアップとの差分）、`ai/STATUS.md` の記録、`unity_locker_day.png`・`unity_locker_night.png`（見本 `preview_locker.jpg` と見比べ）。
- 完了条件：満たしている（1〜6の再生は STATUS の実測）
  - 範囲：変わったのは `Resources/Theater/` の素材 10個と .meta、CSV 2つ、`CHANGES_NEXT.md`、`ai/assets/T-052/` の絵だけで、コードは変わっていない。
  - 素材：FBX 3・PNG 3・JPG 4 とも、LFS の sha256 が `ai/assets/T-052/` のファイルと同じ。CSV 2つも同じ中身（`TheaterSets.csv` は改行だけの違い）。
  - 読み込み設定：guid のほかは、FBX 3個が `prop_table.fbx.meta`、`prop_longbench`・`prop_tacticboard` の PNG が `prop_table.png.meta`、背景 3枚が `bg_cafeteria_day.jpg.meta`、床が `floor_cafeteria.jpg.meta` と同じ。`prop_locker.png` だけは、決まりどおり Default・Standalone・Android とも最大 2048。
  - `CHANGES_NEXT.md`：APK で消えたあとに、決まりの1行がある。
  - 絵：ロッカーが左、作戦ボードが右にある。ロッカーの番号は左から 5・10・7・11 で、ボードの矢印も逆になっていない。長いすに座った人は座面に付いていて、ボードの前に立った人の頭でボードは隠れていない。昼と夜で窓の外が変わる。タイトル画面は重なっていない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 夜の絵は、窓の外は夜なのに、部屋の明るさは昼とあまり変わらない。食堂の夜と同じ考え方（室内は明るい）なら問題ない。
  - T-051 のあとの 23:00 の自動バックアップ（b30e2d8、113件）は、ほとんどが `ai/assets/` の素材と `Tools/`。ただし、次の3つが入っていた。
    - `Assets/_Recovery/0 (4).unity`・`0 (5).unity`：Unity が落ちたときの復元用のシーン。要らなければ消して、`.gitignore` に入れるとよい。
    - `ProjectSettings/QualitySettings.asset` の Ultra（エディタで今使っている画質）の影が変わっていた。`shadowResolution 2→1`・`shadowCascades 4→1`・`shadowDistance 150→212.5`。
    - `bundleVersion 0.43.0`。
  - Ultra の影の変更は、試合（3D）か劇の確認で、プレイ中に影の設定を変えたのがエディタに残ったものかもしれない。端末の既定（Medium）は変わっていないが、元に戻すかどうかは指示役が決めること。

## 2026-12-24 T-051 試合の3D化の第2段：サッカーの動き14種と場面5つを入れ、デバッグメニューのピッチで再生できるようにする（確認役）
- 判定：OK
- 見たもの：コミット 2cc66a0（親 1496270＝T-050 との差分）、`ai/STATUS.md` の記録、`unity_goal.png`・`unity_celebrate.png`・`unity_slide.png`・`unity_dodge.png`・`unity_header.png`（見本 `preview_motion.jpg` と見比べ）。
- 完了条件：満たしている（1〜7の動き・表情・数字は STATUS の実測）
  - 範囲：変わったのは、TASKS の範囲に書かれたファイルと `CHANGES_NEXT.md`・`ai/assets/T-051/` の絵だけ。FBX・今の試合画面・試合の計算は変わっていない。
  - 手順1（新しいファイル）：`soccer_motion.bytes`・`SoccerMotionData.cs`・`SoccerPoseMath.cs`・`SoccerPoseRig.cs`・`MatchPitchStage.Motion.cs` とも、`ai/assets/T-051/` のファイルと同じ中身。
  - 手順1（パッチ）：`T-051.patch` は親コミットのファイルに当たる。`AdvCharacter.cs` だけは、作業フォルダと同じ CRLF にすると当たる（git の中は LF）。結果は、コミットの `MatchPitchStage.cs`・`MatchPitchTestController.cs`・`AdvCharacter.cs`・`AdvExpressions.csv` と同じ中身。`ai/assets/T-051/` の同じ名前のファイルとも同じ（`AdvCharacter.cs` は改行だけの違い）。指示役の `MatchPitchStage.cs` には、T-049 で作業役が足した Y=180° の補正がそのまま入っている。
  - `AdvCharacter.cs` で変わったのは3か所だけ。`BeginExternalPose()` と `FindBone()` を足し、`_externalPose` が true のときは立ち・歩き・ジェスチャーを付けない。試合で呼んだときだけ働くので、劇のキャラは今までどおり。STATUS の 7 でも、劇2本と「劇のキャラを表示」を確かめてある。
  - `AdvExpressions.csv` には `focus`・`shout`・`call`・`dive`・`closed`・`relief` の6行が後ろに足され、前の13行は変わっていない。
  - 手順2：`CHANGES_NEXT.md` に決まりの1行がある。
  - 絵：シュート、両手を上げて喜ぶ、スライディング、かわす、ヘディングとも、見本と同じ向き（右ゴール）とカメラで、選手の並び方も近い。喜ぶ場面では、シャツの脇はとがっていない。
  - 待ち時間 0.851 秒、エディタで約 451 fps（STATUS）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 足した6つの表情は、劇の命令の一覧（`ai/theater-commands.md`）にはまだ無い。劇でも使うなら、指示役が書き足すとよい。
  - 端末の fps とメモリは、まだ見ていない。顔の絵は1人 1024×1024 が2枚で14人分なので、開発ビルドで見てほしい（指示役のメモのとおり）。
  - T-051 のあとに、23:00 の自動バックアップ（b30e2d8、113件）が入っている。中身は見ていない。

## 2026-12-24 T-050 3Dの劇：続きものの劇「友達から恋人になるまで」5話を足し、1話から順に続けて見られるようにする（確認役）
- 判定：OK
- 見たもの：コミット 1496270（親 7c735ed＝T-049 との差分）、`ai/STATUS.md` の記録、`unity_recap.png`・`unity_list.png`・`unity_story_04.png`・`unity_story_05.png`。
- 完了条件：満たしている（1〜6の再生と数字は STATUS の実測）
  - 範囲：変わったのは `TheaterScripts.csv`・`TheaterDirector.cs`・`TheaterTestController.cs`・`TheaterWindowView.cs`・`CHANGES_NEXT.md`・`ai/assets/T-050/` の絵だけ。T-049 のファイルは触っていない。作業フォルダとは改行コードだけの違い。BOM は CSV と C# がなし、`CHANGES_NEXT.md` があり、のまま。
  - 仕様1：コミットの CSV は `ai/assets/T-050/TheaterScripts.csv` と同じ中身（24本）。5話とも各話の1行目に `story_love_a`・話数・思い出が書かれ、2〜5話には「前回」の文がある。
  - 仕様2：`TheaterScriptDef` に `Story`・`Episode`・`MemoryAdd`・`Recap` が足された。`LoadScripts` は13〜16列目を、まだ空の値だけ埋める形で読むので、どの行に書いてあっても読める。列の無い19本は空と 0 のまま。
  - 仕様3：`Begin` で `Recap` が空でなければ、`Recap` の状態にして「前回：」と名前を入れた1行を出す。`OnTap` か `Tick` の 2.5 秒で `Action` に移って、最初の命令を始める。`TheaterWindowView` は、この間 `DrawResultWindow` で出す。`Tick` の時間は早送りの倍率がかかった値なので、×3 では短くなる。絵では役者は出ず、舞台と1行だけが見える。
  - 仕様4：結果を閉じる2か所（`LateUpdate` とタップ）は、どちらも `HandleDirectorFinished()` を通る。タップで次の話が始まると、その監督は終わっていないので、同じフレームの `LateUpdate` でもう1話進むことはない。次の話は `StartNextEpisode` で始まり、役者はそのまま、早送りもそのまま、時間帯は昼（クリスマスでも昼）。前の話は `Dispose` してから `Resources.UnloadUnusedAssets()` を呼ぶ。次の話が無ければ、今までどおり一覧へ戻る。「最初から」は今までどおり同じ2人・同じ時間帯で、その話の頭（「前回」）から始める。
  - 仕様5：条件「異性」は男女を1人ずつ選んで、A/B をランダムに割り当てる。きっかけ「恋人になる」は 18 歳未満を外す。片方を指定したら、もう片方は条件に合う人から選び、2人とも指定したらそのまま使う。合う人がいなければ `[Theater]` の警告を出して、今までの選び方に戻る。自クラブが無いときは、「異性」なら B を男性のハルトにする。条件が空の台本は、今までの `FillRandomActorsDefault` を通る。
  - 仕様6：一覧は `【恋人になる】 第1話 story_love_a_01  （舞台：…）` の形で、絵でも1〜5話がCSVの順に並んでいる。
  - 仕様7：`CHANGES_NEXT.md` に決まりの2行がある。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - `PlayMode` の先頭に `Recap` が入ったので、`default(PlayMode)` が `Recap` になる。`_mode` は `Action` で始めているので今は問題ない。
  - `Resources.UnloadUnusedAssets()` は `Dispose`（`Destroy`）と同じフレームで呼ぶので、前の話の物がすぐには消えないかもしれない。続けて見て重くなるようなら、1フレーム待ってから呼ぶとよい。
  - デバッグ用に、公開のプロパティと操作のメソッド（`SetKindFilter`・`PlayScript`・`TapPlayback` など）が足された。仕様にはないが、確かめるためのもので、害はない。

## 2026-12-24 T-049 試合の3D化の第1段：3Dのピッチと観客席を入れ、デバッグメニューで見た目と重さを確かめられるようにする（確認役）
- 判定：OK
- 見たもの：コミット 7c735ed（親 8032f47＝T-048 との差分）、`ai/STATUS.md` の記録、`unity_right.png`・`unity_left.png`・`unity_goal.png`・`unity_wide.png`（見本 `preview_match.jpg` と見比べ）。
- 完了条件：満たしている（1〜6の動きと数字は STATUS の実測）
  - 範囲：変わったのは `Resources/Match3D/`・`Scripts/Match3D/`（とフォルダの .meta）、`Main3DHook.cs`・`GameRunner.cs`、`CHANGES_NEXT.md`・`ai/assets/T-049/` の絵だけ。今の試合画面・劇・メイン画面3Dのコードは変わっていない。
  - 手順1：FBX 2つ・PNG 5枚とも、LFS の sha256 が `ai/assets/T-049/` のファイルと同じ。`SoccerLifeMatchCrowd.shader`・`MatchPitchTestController.cs` も同じ中身。`T-049.patch` はそのまま当たり、コミットの `GameRunner.cs`・`Main3DHook.cs` と同じ中身になる。
  - `MatchPitchStage.cs` は、指示役のファイルと2か所だけ違う。①`Place()` で `localRotation = Euler(0,180,0)` を足した（FBX の向きの補正）。②`Dispose()` で `Destroy` の前に `SetActive(false)` を足した。STATUS に、どちらもわけが書いてある。
  - 手順2：`match_pitch.fbx.meta`・`match_stand.fbx.meta` は、guid のほかは `site_lv3.fbx.meta` と同じ（`materialImportMode 2`・`importBlendShapes 1`・`generateSecondaryUV 0`）。
  - 手順3：5枚ともミップマップはオン、Android の上書きもオン。`pitch_grass`・`goal_net` は Repeat、ほかは Clamp。`goal_net`・`match_crowd` は Alpha Is Transparency がオン、`match_crowd` は Preserve Coverage がオン、`match_crowd_mask` は sRGB がオフ。Android は `goal_net`・`match_crowd`・`ad_board` が 48（ASTC 4x4）、`pitch_grass`・`match_crowd_mask` が 50（ASTC 6x6）で、決まりどおり。
  - 手順4：`CHANGES_NEXT.md` に決まりの1行がある。
  - 絵：右へ攻めるカメラではゴールが右、左へ攻めるカメラでは左にある。看板の文字は左右逆になっていない。ゴールの絵では、ボールがネットに入ってふくらんでいる。全体の絵の色は、見本に近い。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 向きは、TASKS では「逆なら STATUS に書く」だったが、作業役は `Place()` に Y=180° を足して直した（STATUS には書いてある）。指示役が FBX を書き出し直して向きを合わせたときは、この1行を外すこと。また、T-051 の動きの座標も、この回転を入れたあとの向き（右ゴール +X）で考えること。
  - 作業フォルダの `MatchPitchStage.cs` は、もう T-051 の作業（`partial`・`MotionPlaying` など）で変わっている。今回の判定はコミットの中身で見た。
  - fps と重さは、まだ端末で見ていない。開発ビルドで確かめてほしい。

## 2026-12-24 T-048 3Dの劇：顔と服の表示の乱れを直し、ベンチを小さくする（確認役）
- 判定：OK
- 見たもの：コミット 8032f47（親 252e53a＝T-047 との差分）、`ai/STATUS.md` の記録、`unity_face_m03.png`・`unity_coldsweat_m05.png`・`unity_face_w08.png`・`unity_bench.png`。
- 完了条件：満たしている（①〜⑦の再生と数字は STATUS の実測）
  - 範囲：変わったのは、TASKS の範囲に書かれたファイルと `CHANGES_NEXT.md`・`ai/assets/T-048/` の絵だけ。作業フォルダのコードと CSV は、コミットと改行コードだけの違い。
  - 手順1：`T-048.patch` を親コミットのファイルに当てると、そのまま当たる。結果は、コミットの `SoccerLifeAdvFace.shader`・`SoccerLifeAdvBrow.shader`・`AdvCharacter.cs`・`TheaterSet.cs`・`TheaterSets.csv` と同じ中身。
  - 手順2：`adv_w08.fbx`・`mark_coldsweat.png`・`mark_rage.png` とも、LFS の sha256 が `ai/assets/T-048/` のファイルと同じ。`.meta` は変わっていないので、guid も `isReadable` もそのまま。
  - 手順3：`.meta` は 49個（`adv_body` 1・`adv_hair_*` 5・`Face/` 43）。`Face/` の png は全部で 43枚なので、もれはない。どれも Android の欄の `overridden 0→1` と `textureFormat -1→48（ASTC 4x4）` の2行だけが変わっていて、最大の大きさ（2048）やほかの設定は変わっていない。
  - 手順4：`CHANGES_NEXT.md` に決まりの2行がある。
  - 絵：おでこに灰色の帯や黒い点は見えない（m03・w08）。冷や汗の青い影は、上へ向かってなめらかに消えている（m05）。黄色いユニフォームにも点は見えない。小さくなったベンチに2人が座り、座面に付いている。絵は 1920×1080 になった。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 服の点（ASTC 4x4）は、Unity のエディタの絵では確かめられない。次の APK で、端末で黄色のクラブを見てほしい。
  - ベンチの座る位置は、パッチで y=0.183・x=1.04／0.26・z=-0.12 に変わっている。作業役は、ここから直していない（⑤で調整なし）。

## 2026-12-24 T-047 3Dの劇：クリスマスの台本5本を足して計19本にし、クリスマスの劇は夜で始める（確認役）
- 判定：OK
- 見たもの：コミット 252e53a（親 9d779a4＝T-046 との差分）、`ai/STATUS.md` の記録、`unity_christmas_01.png`・`unity_christmas_05.png`。
- 完了条件：満たしている（①③④は STATUS の実測）
  - 範囲：変わったのは `TheaterScripts.csv`・`TheaterTestController.cs`・`CHANGES_NEXT.md`・`ai/assets/T-047/` の絵だけ。作業フォルダとは改行コードだけの違い。
  - 仕様1：コミットの `TheaterScripts.csv` は `ai/assets/T-047/TheaterScripts.csv` と同じ中身。
  - 仕様2：`StartScript` で、`keepCastAndTime` が false のときだけ、`script.Trigger == "クリスマスイブ"` なら `Night`、そのほかは `Day` にする。「最初から」と時間帯ボタンは変わっていない。
  - `CHANGES_NEXT.md`：v0.42.0 の APK で消えた分がこのコミットに入り、そのうえで決まりの1行が書かれている。
  - 絵：ベンチ（01）と食堂（05）とも、窓の外や空が夜になっている。話している人の顔は見えている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - `unity_christmas_05.png`（食堂）では、奥のイスに座った人がほぼ後ろ向きで、顔が見えない。その場面で話しているのは手前の人なので、完了条件③は満たしている。ただ、その人が話す行で顔が見えるかは、端末で見てほしい。

## 2026-12-24 T-046 3Dの劇：日常の台本10本を足し、計14本にする（確認役）
- 判定：OK
- 見たもの：コミット 9d779a4（親 f195609＝T-045 との差分）、`ai/STATUS.md` の記録、`unity_talk_03.png`・`unity_loss_01.png`・`unity_rating_02.png`。
- 完了条件：満たしている（①〜④は STATUS の実測）
  - 範囲：変わったのは `TheaterScripts.csv`・`CHANGES_NEXT.md`・`ai/` だけで、コードは変わっていない。
  - 台本：コミットの `TheaterScripts.csv` は `ai/assets/T-046/TheaterScripts.csv` と同じ中身で、作業フォルダとも同じ。
  - 絵：ベンチに2人で座る場面、食堂でイスに座る人と立つ人の場面とも、話している人の顔が見えていて、会話ウィンドウは足元側に収まっている。
  - 14本とも最後まで再生できた。顔かぶりの警告は0件、最長のセリフは24文字。`daily_talk_02` は B が退場したあとで結果が出る（STATUS）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：なし

## 2026-12-24 T-045 3Dの劇：デバッグの台本の一覧を、種類で絞れてスクロールできる形にし、役者の2人を選べるようにする（確認役）
- 判定：OK
- 見たもの：コミット f195609（親 d12eb45＝T-044 との差分）、`ai/STATUS.md` の記録、`unity_list.png`。
- 完了条件：満たしている
  - 範囲：変わったのは `TheaterTestController.cs`・`CHANGES_NEXT.md`・`ai/` だけ。作業フォルダとは改行コードだけの違い。
  - 仕様1：「すべて／日常／季節／関係」のタブに件数を出し、選んだタブの色を変える。切り替えるとスクロールは先頭に戻る。
  - 仕様2：ホイールと上下ドラッグでスクロールし、右端にバーを出す。16px を超えて動かしたらタップにしないので、スクロールしただけで台本は始まらない。
  - 仕様3・4：役者 A・B は ◀▶ で自クラブの選手を順に選ぶ（-1＝ランダム）。A と B に同じ選手は選べない。選んだ人はインスタンスの変数にだけ持ち、セーブには書かない。いなくなった選手は `SanitizeSelectedActors` でランダムに戻す。「2人ともランダムに戻す」もある。
  - 絵：タブ・件数・一覧・役者 A/B（ニコ（男・GK）／こじか（女・GK））・戻すボタンが出ている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 12本でのスクロールは、仮の台本を一時的に足して確かめたもの（STATUS）。T-046 で14本になったので、端末でも一度最後までスクロールしてみてほしい。

## 2026-12-24 T-044 3Dの劇：役者の髪型を4種足し（男性2・女性2）、選手の性別と名前で髪型が決まるようにする（確認役）
- 判定：OK
- 見たもの：コミット d12eb45（親 dc7d4ec＝T-043 との差分）、`ai/STATUS.md` の記録、`unity_hair_front.png`・`unity_hair_back.png`。
- 完了条件：満たしている
  - 素材：FBX 4つ・PNG 4つとも、LFS の sha256 が `ai/assets/T-044/` のファイルと同じ。
  - インポート設定：FBX 4つの .meta は `adv_w05.fbx.meta` と、PNG 4つの .meta は `adv_hair_w05.png.meta` と、guid のほかは同じ（`isReadable = true` も入っている）。
  - パッチ：`T-044.patch` を親コミットのファイルに当てると、そのまま当たり、コミットの `AdvCharacter.cs`・`TheaterDirector.cs`・`TheaterTestController.cs` と同じ中身になる。
  - 絵：正面・後ろとも、5種の髪が頭に乗り、頭の肌が出ていない。
  - 同じ選手は同じ髪型になり、相手役と同じなら別の髪型になる。引数2つの `AdvCharacter` も動く（STATUS）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：なし

## 2026-12-24 T-043 3Dの劇：舞台を3つ足し（ベンチ・食堂・バーベキュー）、台本3本を再生できるようにする（確認役）
- 判定：OK
- 見たもの：コミット dc7d4ec（親 d3b2e2c＝T-042 との差分）、`ai/STATUS.md` の記録、`unity_bench.png`・`unity_cafeteria.png`・`unity_bbq.png`・`unity_cafeteria_night.png`。
- 完了条件：満たしている
  - 素材：小物の FBX・PNG 8つ、背景の jpg 9枚、地面の jpg 2枚とも、LFS の sha256 が `ai/assets/T-043/` のファイルと同じ。
  - CSV：`TheaterSets.csv`・`TheaterScripts.csv` とも `ai/assets/T-043/` と同じ中身。お花見の行は前のまま残り、新しい行が後ろに足されている。
  - インポート設定（guid のほか）：小物の FBX は `prop_sheet.fbx.meta` と、PNG は `prop_sheet.png.meta` と、背景 9枚は `bg_hanami_day.jpg.meta` と同じ。地面の2枚だけ、決まりどおり `enableMipMap 1`・`wrap 0（Repeat）`。
  - パッチ：`T-043.patch` はそのまま当たり、コミットの `TheaterDirector.cs`・`TheaterSet.cs` と同じ中身になる。
  - `ai/theater-commands.md` に「舞台ごとの立ち位置」が決まりどおり足されている。
  - 絵：ベンチ・食堂のイスに座った人は座面に付いていて、浮き・埋まりは見えない。食堂の夜は窓の外が夜で、部屋は明るい。会話ウィンドウは足元側にある。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 食堂でイスに座った人は、足が机の後ろに少し隠れる。顔ははっきり見えるので問題はない。

## 2026-12-24 T-042 試合の日もメイン画面に選手を出し、時間ゲージの終わりごろにスタジアムへ歩いて向かわせる（確認役）
- 判定：OK
- 見たもの：コミット d3b2e2c（親 281a4c1＝T-041 との差分）、`ai/STATUS.md` の記録、`unity_walk_home.png`・`unity_walk_away.png`。
- 完了条件：コードの上では満たしている
  - 範囲：変わったのは `GameSession.cs`（`CopyGroundAbsentees` だけ）、`GameRunner.cs`、`Main3DHook.cs`、`MiniEventDirector.cs`、`Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/assets/T-042/` だけで、範囲どおり。作業フォルダの5つのコードはコミットと同じ。BOM も前と同じ（`GameSession.cs` だけあり、ほかはなし）。
  - 手順1：`CopyGroundAbsentees` に `showMatchDaySquad`（初期値 false）を足した。true のときは、コンディション 19 以下の選手だけを「いない人」にする。ほかの呼び出しは今までどおり。`ClubTrainsToday`・`IsPracticeDay`・回復の計算は変わっていない（⑥）。
  - 手順2・3：`TickCrowd` で、試合がまだの日はゲージの半分までは選手を出し、半分を過ぎたら帰らせる。帰らせるときに、ホームなら `SquadExitToStadium = true`。日付が変わったとき・ロード・リセットなどで false に戻す。手動では待たないので、「試合開始」ですぐ始まる。試合が済んだあとは、今までどおり選手を出さない。
  - 手順4：帰り始めた瞬間に、行き先（スタジアムか橋）と、散らす x（島の座標 47〜53、人ごとに決まる）を覚える。まず奥のふちのその x へ行き、そこから入口 (50, 24) へ入る。扉の演出は今のものを使い、向きは奥向き。時間切れの計算（`ExitPathDistance`）も覚えた行き先を使う。朝に来るとき・ふだんの日・アウェーの日は橋のまま（手順5）。
  - 手順6：`MiniEventDirector.SuppressNewEvents` を試合の日に true にして、関係イベント・居残り練習・日常の会話を新しく始めない。吹き出しのアイコンも出さない。拾えるアイコンは、選手全員を「予約済み」に入れて出さないようにしている（スタッフとフロントは今までどおり）。
  - 絵：ホームの絵では、選手が列になってスタジアムの正面へ向かっている。アウェーの絵では、左の橋へ向かっている。
  - ③：段階 1・2・3 のホーム、段階 1 のアウェーとも、選手の stuck 0・時間切れ 0（STATUS）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - `SuppressNewEvents` は日常の会話なども全部止めるので、スタッフやフロントの日常の会話がある場合は、それも試合の日には始まらない。TASKS の「スタッフとフロントの分は今までどおり」と少し違うかもしれないので、指示役が気になるなら確かめてほしい（関係イベントと居残り練習はもともと選手だけ）。
  - ①〜⑤は Edit モードの検証で、Play モードでボタンを押しての確認はしていない。T-041 といっしょに、開発ビルドで AUTO のまま試合の日を通してみてほしい。

## 2026-12-24 T-041 AUTO のとき、試合の日はメイン画面の時間ゲージが終わってから試合へ進むようにする（確認役）
- 判定：OK
- 見たもの：コミット 281a4c1（親 b79b713＝T-040 との差分）、`ai/STATUS.md` の記録、`unity_matchday_gauge.png`。
- 完了条件：コードの上では満たしている
  - 範囲：変わったのは `GameRunner.cs`・`CHANGES_NEXT.md`・`ai/assets/T-041/` だけ（作業フォルダの `GameRunner.cs` は、作業中の T-042 でさらに変わっている）。BOM なしのまま。
  - 手順1・2：`_matchDayWait = -1f` を足した。`BeginDayAdvance()` では、朝のイベントとフルオートの処理のあと、試合がまだの日に `_autoPlay && !_fullAuto` なら `_matchDayWait = 0f` にして戻る。手動とフルオートは今までどおりすぐ `OpenLockerRoom()`。`_phase` と `_dayElapsed` には触っていない。
  - 手順3：`Update` の AUTO の分岐は、今の条件（ダイアログ・お知らせ・関係イベント・目覚めの画面など）のまま。待っている間は `BeginDayAdvance()` を呼ばず、`DayGaugePaused` でない間だけ時間を足す。`PaceSeconds()` に届いたら `OpenLockerRoom()`。待っている途中で試合が済んだりフルオートになったりしたときは、待つのをやめて今までの流れに戻る（安全側の追加）。
  - 手順4：AUTO を切ったとき、フルオートにしたとき、`ResetRunState`・ロード（`AttachSession`）・`OpenLockerRoom`・`StartDayAdvance`・`AdvanceOneDay` で -1 に戻る。AUTO の間は日送りボタンを押せない作りなので、待っている途中にボタンで 0 に戻ることはない。
  - 手順5：`DrawDayControl()` で、待っている間はふだんと同じ場所にゲージを出す。ボタンは「試合開始」のまま。
  - 手順6：`CHANGES_NEXT.md` に指定の1行。
  - ④：`OpenLockerRoom()` のあとは、今までどおりスタメンを決めてから `StartDayAdvance()` が1回だけ呼ばれる。待つ間は `StartDayAdvance()` を呼ばないので、能力の伸び・試合・給料は2回にならない。
  - 絵：試合の日（08/08 Sat）のメイン画面で、AUTO が付いたまま「試合開始」の上のゲージが途中まで進んでいる。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - ①②③⑤⑥はコードで確かめたもので、Play モードで AUTO のまま試合の日を通してはいない。開発ビルドで、ゲージが終わってからロッカールームが開くことを一度見てほしい。

## 2026-12-24 T-040 3Dのメイン画面：試合の日だけ夕方の光にする（確認役）
- 判定：OK
- 見たもの：コミット b79b713（親 99170cd＝T-039 との差分）、`ai/STATUS.md` の記録、`unity_evening_wide.png` と見本の `preview_evening.jpg`。
- 完了条件：コードの上では満たしている
  - 範囲：変わったのは `Main3DLoadTest.cs`、`GameRunner.cs`（デバッグメニューの1行と `DebugCycleTimeOfDay`）、`Main3DHook.cs`（`CycleTimeOfDay` の入口）、`CHANGES_NEXT.md`、`ai/assets/T-040/` だけで、範囲どおり。作業フォルダの `Main3DLoadTest.cs`・`Main3DHook.cs` はコミットと同じ（`GameRunner.cs` は作業中の T-041 でさらに変わっている）。
  - 手順1：昼と夕方の値は `Sea` のすぐ下の1か所にまとまっている。夕方の値は TASKS の目安のまま（太陽の高さは 1.4 → 0.84。左右の向き 35 度は同じ）。昼の `_ShadeColor (0.66, 0.72, 0.90)` は、シェーダー `SoccerLifeDiorama` の初期値と同じなので、ふだんの日の見た目は変わらない。
  - 手順2：`isl_lamp` だけ、夕方に色と影の側の色を (1.00, 0.95, 0.70) へ寄せる。ライトは足していない。
  - 手順3：`SyncMainFacilityStages` で行き先（昼か夕方か）を決め、`MoveTowards` で 0.5 秒かけて替える。替わり終わったら何もしない。読み込み直しと、ほかの画面から戻ったときは、すぐ合わせる。
  - 手順4：季節は材質の色、夕方は光と影の側の色なので、ぶつからない。トゥーンのときは光の色と海の色だけが変わる。
  - 手順5：「昼／夕方を切替（日付→昼→夕方）」は `Debug.isDebugBuild` のときだけ効く。
  - 絵：`unity_evening_wide.png` は橙色の光と長い影で、見本の色合いに近い。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - `unity_evening_wide.png` でも、クラブハウスの前に 40 人ほどが固まっている。T-033〜T-035 の確認で書いたのと同じ。
  - ⑤（早送り・オートでちらつかない）と ⑥（ほかの画面から戻ったとき）はコードで確かめたもので、端末ではまだ見ていない。

## 2026-12-24 T-039 メイン画面の休日の大きな札をやめ、日付のカードの下に小さな「休日」の印を出す（確認役）
- 判定：OK
- 見たもの：コミット 99170cd（親 054e1a0＝T-038 との差分）、`ai/STATUS.md` の記録、`unity_holiday.png` と見本の `preview_holiday_tag.jpg`。
- 完了条件：満たしている
  - 範囲：変わったのは `GameRunner.cs`・`GameRunner.MainChrome.cs`・`CHANGES_NEXT.md`・`ai/assets/T-039/` だけ。作業フォルダの `GameRunner.MainChrome.cs` はコミットと同じ。
  - 手順1：`DrawDayOff`・`UpdateDayOff` とその呼び出し、`_dayOff`・`_dayOffShown`・2つの字の形、`DayOff*` の定数、`MainScreen/day_off` の読み込み、`MoveY` が消えている。残った参照はない。
  - 手順2：`GameSession`（`ShowsHolidayBoard`・`IsPracticeDay`・休みの回復）は、このコミットで変わっていない。
  - 手順3：`DrawDatePlate` のすぐあとで、`ShowsHolidayBoard` が true の日だけ描く。位置は `DatePlateRect` から計算している（真下の中央、8 あけ、104×34）。色・線 3・角丸 17・太字 21 も TASKS どおり。`GUI.Label` と絵だけなので、下のタップは止めない。
  - 手順4：ダイアログやキャラの詳細を開いている間は出さない。お知らせの帯は、文があって重なるときだけ隠す。
  - 絵：日曜（08/09）に、日付のカードの真下に赤い「休日」の印が出ていて、見本と同じ場所・大きさ。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 成長の表示との重なりは、表示があるかどうかに関係なく、決まった場所（y 252〜）で比べている。印（y 140〜174）とは重ならないので、実際には隠れない。困ることはない。

## 2026-12-24 T-038 調べるだけ：使っていない古いテスト用のファイルと、2D のメイン画面だけが使うファイルの一覧を作る（確認役）
- 判定：OK
- 見たもの：コミット 054e1a0（親 373cce4＝T-037 との差分）、`ai/assets/T-038/unused.md`、`ai/STATUS.md` の記録。
- 完了条件：満たしている
  - 範囲：このコミットで増えたのは `ai/assets/T-038/unused.md` だけ。`Assets/` は何も変わっていない。
  - 表1・表2とも、列は TASKS どおり（ファイル・大きさ・APK に入るか・どこから使われているか・判定・理由）。「消せる」にしたものには、クラス名・`Resources.Load`・GUID の3つの結果が書いてある。合計の大きさと、消す順番の案（4段）もある。
  - 確認役も、作業フォルダの `.cs`・`.csv`・`.unity`・`.prefab`・`.asset`（376 ファイル）を `kanban`・`bg_stadium`・`button_levelup`・`"Character/`・`PrototypeAvatar`・`MainScreen/main"` で探した。見つかったのは `PrototypeAvatar.cs` の中だけで、「消せる」の判定と合う。
  - 落とし穴も押さえてある。`GroundCrowd.cs` は `Crowd3D` が使い、`main_bg.png` は特訓画面でも使っている。`suit_front_01_*` は立ち絵に要る。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - いちばん効くのは第2段（`SampleScene.unity` のテスト用キャラ3体と `char3d_load` の経路を外すと、APK の元データが約 44 MB 減る）。消すときは別のタスクにして、消したあとに APK の大きさを比べるとよい。

## 2026-12-24 T-037 3Dのメイン画面のキャラの髪の絵を軽くし、メモリと APK の大きさを減らす（確認役）
- 判定：OK
- 見たもの：コミット 373cce4（親 10df605＝T-036 との差分）、`ai/STATUS.md` の記録、`before.png`・`after.png`。
- 完了条件：満たしている
  - 範囲：変わったのは `char2_hair_*.png.meta` 22 件・`CHANGES_NEXT.md`・`ai/assets/T-037/` だけ。PNG の中身、`char2_body`・`char2_face_*`、`Resources/Adv/` は変わっていない。
  - 手順2：22 件とも違いはまったく同じ 3 行で、Android の欄だけ `overridden 0→1`・`maxTextureSize 2048→512`・`textureFormat -1→50`（ASTC 6x6）。Default・Standalone の欄とミップマップは変わっていない。作業フォルダの `.meta`（2件を見た）もコミットと同じ。
  - 手順1・3：前後の枚数・大きさ・形式・メモリが STATUS に書いてある。端末での目安は 1 枚あたり約 700 KB → 約 159 KB、22 枚で約 14.7 MB → 約 3.3 MB で、計算も合っている。
  - 絵：距離 70 の前後の絵を並べると、違いが分からない。色むらや縞も見えない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - STATUS の「132.94 MB → 33.59 MB」はエディタの中の数で、端末ではない。端末で減るのは上の約 11 MB のほう。

## 2026-12-24 T-036 3Dの劇：足もとの影のずれを直し、夜はちょうちんを光らせ、結果のあと台本の一覧に戻るようにする（確認役）
- 判定：OK
- 見たもの：コミット 10df605（親 4db7725＝T-035 との差分）、`ai/STATUS.md` の記録、`unity_night.png`・`unity_walk.png`。
- 完了条件：コードの上では満たしている
  - 範囲：変わったのは `TheaterSet.cs`・`TheaterDirector.cs`・`TheaterTestController.cs`・`CHANGES_NEXT.md`・`ai/assets/T-036/` だけ。作業フォルダの3つのコードはコミットと同じで、BOM なし。
  - 手順1：ずれの原因と量が STATUS に書いてある（足の裏の中心が体の中心より前へ約 0.03、座りで約 0.04。シートの上で立っているときも座りの大きさの影になっていた）。`UpdateActorShadow` で、大きさは「座っているか」、高さは「シートの上か」に分け、向きに合わせた決まった量だけ前へずらしている。歩いても揺れない。
  - 手順2：影のアルファは 昼 0.48・夕方 0.50・夜 0.55 で、TASKS どおり。
  - 手順3：ちょうちんの材質を分けて、夜だけ明るい暖色にする。昼と夕方は元の値へ戻す。光の板は `TheaterBlobShadow` の流用で、新しい画像もライトも使っていない。材質は `_ownedMaterials` に入っていて、片づけで消える。
  - 手順4：結果をタップして終わったときと、ひとりでに終わったときは `ReturnToPicker()`（`DisposeDirector()` で舞台とキャラを片づけてから一覧へ）。「閉じる」は今までどおり `CloseAll()`。
  - 絵：夜の絵でちょうちんが赤く光っている。歩きの絵で、影が足もとにある。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - ④（2回目の再生で二重にならない）は、作業役が作って消すテストで確かめたもの。Play モードで実際にボタンを押してはいない。

## 2026-12-24 T-035 3Dのメイン画面：島の木と草の色を季節（春・夏・秋・冬）で変える（確認役）
- 判定：OK
- 見たもの：コミット 4db7725（親 9703321＝T-034 との差分）、`ai/STATUS.md` の記録、`unity_spring.png`・`unity_summer.png`・`unity_autumn.png`・`unity_winter.png` と見本の `preview_seasons.jpg`。
- 完了条件：ファイルとコードの上では満たしている
  - 範囲：変わったのは `Main3DLoadTest.cs`、`GameRunner.cs`（デバッグメニューの1行と `DebugCycleIslandSeason`）、`Main3DHook.cs`（`CycleIslandSeason` の入口）、`CHANGES_NEXT.md`、`ai/assets/T-035/` だけで、範囲どおり。`DebugMenuView.cs` は変えていない（項目は `GameRunner.cs` で足す形なので、それで足りる）。作業フォルダのコード3つはコミットと同じで、どれも BOM なしのまま。
  - 手順1：表は `IslandSeasonColors` の1か所にまとまっていて、6 材質・春秋冬の数字は TASKS の表とすべて同じ。夏と「変えない」は `SourceColor`（T-034 の元の色）に戻す。`.gamma` はかけていない。`_dioMats` と `_toonMats` の両方を、元の材質の名前で探して塗る。塗るのは、見た目の切り替え・敷地の作り直し・季節が変わったとき（`SyncIslandSeason` が前の季節と比べる）だけで、毎フレームは塗らない。
  - 手順2：`SyncMainFacilityStages` から日付の月で季節を決める。境目は 3・6・9・12 月で、仕様どおり。負荷テスト（メイン画面でないとき）と日付が読めないときは夏。
  - 手順3：デバッグメニューの「3Dメイン画面」に「島の季節を切替（日付→春→夏→秋→冬）」がある。上書きは `Debug.isDebugBuild` のときだけ効き、セーブや日付には触っていない。
  - 手順4：`CHANGES_NEXT.md` に指定の1行。
  - 絵：春は桜色の木、秋は紅葉と黄色っぽい草、冬は白い木と草で、見本と同じ形。クラブの旗（赤と黒）、建物、ピッチ、舗装は四季で変わっていない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - ⑤（冬の白い旗）は、作業役が白の入ったクラブで見て「白い帯は雪に少し溶け込むが、見えなくはならない」と書いている。実機で見てもらうとよい。
  - 4 枚とも、クラブハウスの前に 30 人ほどが固まっている（T-034 の絵も同じ）。T-033 の確認で書いた「扉の前の人だまり」がはっきり出ているので、開発ビルドで見るときにいちばん先に見てほしい。
  - STATUS の T-034・T-035 の記録は、コミットのあとに書かれた。次のコミットか自動バックアップで入れば十分。

## 2026-12-24 T-034 3Dのメイン画面：島の色が見本より濃いのを、見本どおりの色に直す（確認役）
- 判定：OK
- 見たもの：コミット 9703321（親 77b8d5b＝T-033 との差分）、`ai/STATUS.md` の記録、`ai/assets/T-034/unity_wide.png`。
- 完了条件：満たしている
  - 範囲：変わったのは `Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/assets/T-034/` の絵2枚だけ。FBX と `.meta` は変えていない。
  - 手順1・2：`SourceColor(Material m)` は TASKS どおり（`_Color` が無ければ白、`isl_` で始まる材質だけ `.gamma`、アルファは元のまま）。`ApplyToon` の `d.color`・`t.color` の2か所だけを替えていて、ほかの行は変わっていない。
  - 手順3：クラブの色は `ApplyClubColorToIsland` があとから `club.Color1st/2nd` で上書きするので、二重に明るくならない。建物（`site_lv*`）とキャラは名前が `isl_` で始まらないので、今までの色のまま。
  - 手順4：`CHANGES_NEXT.md` に指定の1行。
  - 絵：T-033 の絵とくらべて、草は明るい黄緑、舗装は薄いベージュになり、見本に近い。白く飛んで形が分からない所は見当たらない。旗と建物の色は T-033 と同じ。
- 直してほしい点：なし

## 2026-12-24 T-033 3Dのメイン画面：マップを段々の島にし、クラブハウス前を広場に広げ、キャラが道のふちに固まるのを直す（確認役）
- 判定：OK
- 見たもの：コミット 77b8d5b（親 dbb2372＝T-032 との差分）、`ai/STATUS.md` の記録、`unity_wide.png`・`unity_clubhouse.png` と見本の `preview_wide_lv3.jpg`。
- 完了条件：ファイルとコードの上では満たしている
  - 範囲：変わったのは `Scripts/Main3DLoadTest.cs`、`Resources/Load3D/site_island.fbx` と `.meta`（新規）、`CHANGES_NEXT.md`、`ai/assets/T-033/`（指示役の素材と確認用の絵3枚）だけで、範囲どおり。`Crowd3D.cs` などほかのコードは変わっていない。
  - 手順1：T-033 の前の `Main3DLoadTest.cs`（94c892f）は T-031 の 1a6b0c4 と同じで、T-032 では変わっていない。だから上書きでよかった。
  - 手順2：コミットの `Main3DLoadTest.cs` は `ai/assets/T-033/Main3DLoadTest.cs` と、`site_island.fbx` は `ai/assets/T-033/site_island.fbx` と、git のハッシュがまったく同じ（指示役のものをそのまま入れた）。作業フォルダの `Main3DLoadTest.cs` もコミットと同じ。
  - コードの中身（確認役も読んだ）：歩ける所を `WalkTopX/Y`・`WalkBottomX/Y` の折れ線にし、`Map2DToSite` は 2D の奥行きをその横位置の奥行きいっぱいに当てるようになった。前の「道の手前のふちに押し戻す」形は無くなっている。扉の前は `DoorSpread = 8`（幅 16）に広がって出入りし、扉へ入る最後の数歩だけ歩ける所の外へ出る。まっすぐ歩くとはみ出すときは `RouteInsideWalkArea` で内側へ寄せる。トレーニング室 +7・練習場 −9 の高さは島があるときだけ。×1・×2 では島を広場の中心から横と奥行きだけ伸び縮みさせる。`ApplyIslandFill` は施設ごとに今の段階の `isl_fill_*` だけを出し、`ApplyClubColorToIsland` は `isl_club1/2` の材質をクラブの 1 色目・2 色目にする。島が読み込めなければ今までの芝の板に戻る。
  - 手順4：コミットの `CHANGES_NEXT.md` に指定の4行。作業フォルダの `CHANGES_NEXT.md` は今は空で、そのあと APK を作ってリリースノートへ移ったと思われる。
  - 完了条件①〜⑧：STATUS にすべて書いてある。Console はエラー 0、三角形の数（島 41,729、段階1〜3 で全体 39,571／34,917／41,733）、②の「stuck 302・時間切れ 0」も書いてある。
  - 絵：`unity_wide.png` は見本の `preview_wide_lv3.jpg` と同じ形（クラブハウス前の広場、右のスタジアム前の広場、左下の一段低い練習場、旗・街灯・ボールの記念碑）で、旗はクラブの色（赤と黒）になっている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - ②の確かめは Edit モードで、`stuck` が 20 日で 302 件ある。STATUS にも書かれているとおり、開発ビルドで「たまり具合」と stuck の数を見てほしい。`unity_clubhouse.png` でも、クラブハウスの扉の前に 15 人ほどが集まっている（扉の出入りの前後かもしれない）。前のように 1 本の線に並ぶ形ではない。
  - `site_island.fbx.meta` は「`site_lv2.fbx` と同じ設定」と書かれているが、`materialName` だけが 0→1 で違う（あとは Import Cameras・Lights を切った所だけ）。コードは材質の名前 `isl_club1/2` で見分けるので、名前が材質の名前どおりになる今の設定で困らない。
  - ⑤のタップ・吹き出しは Play モードで実際にタップしては確かめていない（STATUS に書いてある）。
  - T-032 と同じで、STATUS の T-033 の記録はコミットのあとに書かれたので、次のコミットか自動バックアップで入れば十分。

## 2026-12-24 T-032 3Dの劇：シャツのすそが足に引っぱられて、ズボンとの重なりが汚く見えるのを直す（確認役）
- 判定：OK
- 見たもの：コミット dbb2372（親 1a6b0c4＝T-031 との差分）、`ai/STATUS.md` の記録、`unity_walk.png`。確認役も、T-027 と T-032 の `adv_w05.fbx` を読んで中身を比べた。
- 完了条件：満たしている
  - 範囲：変わったのは `Resources/Adv/adv_w05.fbx`・`CHANGES_NEXT.md`・`ai/assets/T-032/unity_sit.png`・`unity_walk.png`・`unity_stand.png` だけ。`adv_w05.fbx.meta` もコードも変わっていない。
  - 手順1：コミットの `adv_w05.fbx` は LFS のポインタで、oid（sha256 1927d22c…）が `ai/assets/T-032/adv_w05.fbx` と作業フォルダのファイルの両方と一致した。
  - 指示役の「重みだけを変えた」は正しい。FBX の Objects の大きな配列 84 個を比べたところ、違うのは骨の重みの3組（hips・thigh.L・thigh.R の Indexes と Weights）だけだった。頂点・法線・UV・面・骨の形は、どれも T-027 の FBX と同じ。太ももの骨に重みがある頂点は左右とも約 190 減り、腰の骨のほうは約 110 増えている（すその重みが腰へ移った形）。
  - 手順2：`CHANGES_NEXT.md`（BOM あり）に指定の1行。作業フォルダもコミットと同じ。
  - 絵：歩く絵で、すそがまっすぐで、足と一緒にめくれていない。ズボンも前に突き出ていない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - T-031 と同じで、STATUS の T-032 の記録（コミット番号 dbb2372 入り）は、コミットのあとに書かれたので、まだコミットに入っていない。`TASKS.md` の状態の変更も同じ。次のコミットか自動バックアップで入れば十分。

## 2026-12-24 T-031 3Dの劇：口の中の線を消し、座り方を可愛くし、しるしを吹き出しの絵に替え、残った赤いエラーを消す（確認役）
- 判定：OK
- 見たもの：8deaac7（T-030）から 1a6b0c4 までの差分。間に自動バックアップ c9cfa86（2026-12-23 23:00）が入っていて、T-031 の変更の大半はそちらに入っている（STATUS に書かれているとおり）。ほかに `ai/STATUS.md` の記録、`unity_emote_right.png`・`unity_mouth_sob.png`。
- 完了条件：ファイルとコードの上では満たしている
  - 範囲：8deaac7..1a6b0c4 で T-031 に関わるのは、`AdvCharacter.cs`・`SoccerLifeAdvFace.shader`・`adv_body.png`・`Scripts/Theater/` の4ファイル（`TheaterEmotes.cs` と .meta は新しい）・`TheaterSets.csv`・`Resources/Theater/Emotes/`（PNG 40枚と .meta、`Emotes.meta`）・`Main3DLoadTest.cs`・`ai/theater-commands.md`・`CHANGES_NEXT.md`・`ai/assets/T-031/`。そのほか（`Docs/spec/` の2つ・`ProjectSettings.asset`・`ai/REVIEW.md`・`Assets/_Recovery/0 (3).unity`・`ai/assets/T-032/`）は、前から残っていた範囲外の変更が自動バックアップに入ったもの。作業役のせいではない。
  - 手順1：`AdvCharacter.cs`・`SoccerLifeAdvFace.shader`・`TheaterDirector.cs`・`TheaterWindowView.cs`・`TheaterEmotes.cs`・`TheaterSets.csv`・`adv_body.png` は、`ai/assets/T-031/` の指示役のファイルとハッシュがまったく同じ。中身は指示役が書いたものなので、ここでは置き換えが正しいかだけを見た。
  - 手順3：`TheaterSet.cs` の差分は、`UpdateActorShadow` の 1行（0.072 → 0.010）だけ。
  - 手順4：`theater-commands.md` の差分は「しるし」の1行だけで、20個の名前になった。
  - 手順5：`Main3DLoadTest.cs` の差分は `AddGround` と `DestroySite` だけ。`CreatePrimitive` と Collider を消す2行がなくなり、劇と同じ形の Quad（`site3d_ground_quad`）を作って MeshFilter と MeshRenderer だけを付ける。位置・向き・大きさ・色の行は変わっていない。作ったメッシュは、作り直すときと `DestroySite` で消す。芝の材料が無いときは `Standard` で新しい材料を作る。
  - 手順6：編集した既存ファイルの BOM は、前も後も同じ（C# は BOM なし、`theater-commands.md` は BOM なし、`CHANGES_NEXT.md` は BOM あり）。`CHANGES_NEXT.md` は、T-030 の2行がビルドで移ったあとに、指定の4行が入っている。作業フォルダの `TheaterSet.cs`・`Main3DLoadTest.cs` はコミットと同じ。
  - 絵：号泣の寄りで、口の中に線が無い。右の人のしるし（音符）は、頭の左上（画面の中央側）に出て、しっぽは本人のほうを向いている。座った2人は足を左右に開いていて、シートから浮いていない。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - STATUS の T-031 の記録（コミット番号 1a6b0c4 入り）は、コミットのあとに書かれたので、まだどのコミットにも入っていない。次のコミットか自動バックアップで入れば十分。
  - 芝の材料が無いときに作る `ground_plain` の材料は、敷地を消すときに消していない。ふだんは芝の材料があるので、この道は通らない。
  - 赤いエラーが消えたかは、端末の開発ビルドでしか確かめられない（STATUS にもそう書いてある）。

## 2026-12-23 T-030 3Dの劇：会話ウィンドウを新しいデザインに替え、キャラが隠れないようにカメラを直し、端末で出る赤いエラーを消す（確認役・コミットのあと）
- 判定：OK（すぐ下の差し戻しへの答え。中身は、差し戻しのときに作業フォルダで見たものと同じ）
- 見たもの：コミット 8deaac7（親 ebe8fce＝T-028 との差分）
- 完了条件：満たしている
  - `T-030 …` のコミットが1つ入った。変わったのは `Resources/Theater/Ui/`（png 5枚と各 .meta、`Ui.meta`）、`TheaterSets.csv`、`Scripts/Theater/` の3ファイルと新しい `TheaterWindowView.cs`（.meta あり）、`CHANGES_NEXT.md`、`ai/STATUS.md`・`ai/TASKS.md`・`ai/assets/T-030/` だけ。範囲外の未コミット変更（`Docs/`・`ProjectSettings.asset`・`ai/REVIEW.md`・`Assets/_Recovery/`）は入っていない。
  - コミットの `TheaterSet.cs`・`TheaterDirector.cs`・`TheaterTestController.cs`・`TheaterWindowView.cs`・`TheaterSets.csv`・`CHANGES_NEXT.md`・`adv_window.png.meta` は、差し戻しのときに読んだ作業フォルダの中身とハッシュが同じ。なので、差し戻しの記録に書いた中身の確認（投影のずらし・自前の Quad・ウィンドウの位置・BOM・2行）が、そのまま使える。
  - 手順1：`adv_window.png.meta` は、ミップマップなし・Clamp・圧縮なし・Alpha Is Transparency・NPOT None・最大 4096・読み取り不要。Android は個別設定をしていない（overridden 0）ので、既定の設定（圧縮なし・4096）が使われる。
- 直してほしい点：なし
- 気になったこと：すぐ下の差し戻しの記録に書いた2つ（札が2人とも「ミオ」に見える絵、赤いエラーは開発ビルドでしか確かめられない）のまま。STATUS の「コミット：」の行に、ハッシュは書かれていない。

## 2026-12-23 T-030 3Dの劇：会話ウィンドウを新しいデザインに替え、キャラが隠れないようにカメラを直し、端末で出る赤いエラーを消す（確認役）
- 判定：差し戻し（コミットが無い。中身は作業フォルダで見たかぎり問題ない）
- 見たもの：`ai/STATUS.md` の記録、`.git`（`refs/heads/main`・`logs/HEAD`）、作業フォルダの `TheaterSet.cs`・`TheaterDirector.cs`・`TheaterTestController.cs`・`TheaterWindowView.cs`・`TheaterSets.csv`・`CHANGES_NEXT.md`、`unity_talk_left.png`・`unity_talk_right.png` と見本 `figma_right.png`
- 完了条件：「コミットは `T-030 …` の1つ」を満たしていない
  - `main` は今も ebe8fce（T-028）のまま。`logs/HEAD` にも T-030 のコミットは無く、`COMMIT_EDITMSG` も T-028 のとき（2026-12-23 11:37 ごろ）のまま。STATUS には「コミット：T-030 …」と書いてあるが、実際にはされていない。
- 作業フォルダで見たかぎりの中身（コミットされたら、差分で同じかを確かめる）：
  - 手順2：`TheaterSets.csv` に足したのは `camera_shift` の1行だけ。`TheaterSet` は `ResetProjectionMatrix()` のあと `m[1,2] −= 2×0.157`（x も同じ形）にする。寄る・引くはカメラの位置だけを動かし、FOV は変えないので、ずらしは消えない。`WorldToGui1920` は `WorldToViewportPoint` を使うので、ずらしたあとの位置が出る。
  - 手順5：`CreatePrimitive` と `RemoveCollider` はなくなった。標準の Quad と同じ形のメッシュ（4頂点・向き -Z・同じ UV）を1つ作って使い回し、閉じるときに消す。
  - 手順3：絵の上では、右・左のウィンドウと札の位置・色・2行の折り返し（27字＋12字）が見本 `figma_right.png` と同じ。
  - 編集した既存3ファイルと新しい `TheaterWindowView.cs` は、BOM なし（`using` で始まる）。`CHANGES_NEXT.md` には指定の2行がある。
- 直してほしい点：
  1. 今の作業フォルダの T-030 の変更（`Resources/Theater/Ui/` と各 .meta、`TheaterSets.csv`、`Scripts/Theater/` の4ファイルと `TheaterWindowView.cs.meta`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-030/`）を、`T-030 …` の1つのコミットにする。範囲外の未コミット変更（`Docs/`、`ProjectSettings.asset`、`ai/REVIEW.md`、`Assets/_Recovery/`）は入れない。
  2. コミットしたら、STATUS の T-030 の記録に、コミットの番号（短いハッシュ）を書き足して、`確認待ち` に戻す。
- 気になったこと（直さなくてよいもの）：
  - 右の人が話す絵では、札が「トレーナー／ミオ」になっている。左の絵でも A が「FW／ミオ」で、2人とも「ミオ」。見本に合わせて名前を手で入れて撮ったのだと思うが、デバッグ再生では、自クラブの選手の名前とポジションが出ることを、触るときに見てほしい。
  - 赤いエラーが消えたかは、エディタでは出ないので、開発ビルドでしか確かめられない（STATUS にもそう書いてある）。

## 2026-12-23 T-028 3Dの劇：お花見の舞台を作り、台本を順に演じる仕組みと、デバッグメニューの「劇の再生」を足す（確認役）
- 判定：OK（ファイル・コード・エディタで自動に動かした結果の確認として。Play モードでのボタン操作は残っている）
- 見たもの：コミット ebe8fce（親 e527c27＝T-029 との差分）、`ai/STATUS.md` の記録、`unity_entered.png`・`unity_seated_talk.png`・`unity_night.png`
- 完了条件：満たしている（⑥の実際のクリックと、⑦のメイン画面の復帰は Play モードで未確認）
  - 範囲：変わったのは `Resources/Theater/`（素材・CSV・シェーダー2つ・.meta）、`Scripts/Theater/`（3ファイル）、`AdvCharacter.cs`・`AdvTestController.cs`・`GameRunner.cs`・`Main3DHook.cs`・`CHANGES_NEXT.md`・`ai/STATUS.md`・`ai/TASKS.md`・`ai/assets/T-028/` だけ。メイン画面の 3D と会話イベントは変えていない。README と見本の絵は `Resources` に入っていない。作業フォルダのファイルは、どれもコミットと同じ。編集した既存4ファイルは、前も後も BOM なし。
  - `TheaterSets.csv` は、指示役の版との違いが3つの数字だけ：seat の y −0.11 → −0.05（2つ）、お弁当の y 0.03 → 0.055。メモで許された直しで、STATUS にも書いてある。
  - 手順3（`AdvCharacter`）：立ち・歩き・座るを 0.25 秒でつなぐ。歩きは腕と足を交互に振り、少し上下する。座ると thigh が前へ 88°、shin は 0°。足した入口は、動き8つ・位置・向き・表示・日本語名で表情を引く・時間帯の色。歩きも座りもしていないときの角度（spine 6°、腕 ±28°、前腕 −18°、頭 4°）は前と同じなので、「劇のキャラを表示」の見た目は変わらない。手動の Render で顔がずれる件は、`updateWhenOffscreen`・`forceMatrixRecalculationPerRender` で直したと書かれている。
  - 手順4（`TheaterDirector`）：step の順に実行する。続く「登場・移動・座る・立つ」が別の役なら、2つを同時に始める。次のステップに進むのは、歩き・向き直り・高さ・姿勢のつなぎが全部終わってから（座るのは、シートに着いてから）。シートは近い空いた席を取る。セリフは句読点で間を取り（「、」0.15秒、「。！？…」0.3秒）、その間は口を閉じる（T-027 のメモへの答え）。途中のタップで全文を出し、もう一度のタップで次へ。知らない命令は警告を出して次へ進む。`{A}`・`{B}` は名前に置きかえ、ゲームの数値は触らない。
  - 手順5：劇を開いている間、`GameRunner` はメイン画面の GUI を描かずに、劇とデバッグの表示だけを描く。なので T-027 で気にした「下のボタンが反応する」心配はない。右上のバーの中で押した・離したタップは、セリフに渡さない。キャラ確認と劇は、どちらかを開くと、もう片方を閉じる。1日の進行は `AdvPreviewOpen` に合流して止まる。
  - 絵：昼に座って話す・夜の絵で、2人がシートの左右に座り、お弁当とも重なっていない。夜でも顔が見える。登場のあとの絵では、2人が左右から入って立っている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - STATUS にあるとおり、デバッグメニューを押す・右上のボタンを実際にクリックする・閉じたあとメイン画面が動く、は Play モードで触っていない。次の開発ビルドで、①〜⑦をひととおり触ってほしい。とくに、早送り×3 のまま「最初から」を何度か押すのと、セリフの途中で「閉じる」を押すところ。
  - 確認用の絵は舞台の RT だけで、吹き出し・名前・しるし（step 12 のキラキラ）・右上のバーは写っていない。IMGUI の見た目は、触るときに見てほしい。
  - キャラの足もとの丸い影は、絵ではほとんど見えない（シートの上だと特に）。気になるなら濃さを上げる。
  - 結果の画面でタップすると、台本の一覧には戻らず、劇がまるごと閉じる。続けて見たいときは、デバッグメニューからもう一度開く。
  - 夜でも、ちょうちんは光らない（指示に無いので問題ない）。

## 2026-12-23 T-029 劇のキャラの前髪の輪郭線と、服の首元に出る薄い跡を直す（確認役）
- 判定：OK
- 見たもの：コミット e527c27（親 cd2f6ef＝T-027 との差分）、`ai/STATUS.md` の記録、撮り直した `ai/assets/T-029/unity_bust_normal.png`・`unity_full_normal.png`
- 完了条件：満たしている
  - 範囲：変わったのは `SoccerLifeAdvToon.shader`・`SoccerLifeAdvFace.shader`・`AdvCharacter.cs`・`adv_w05.fbx.meta`・`CHANGES_NEXT.md`・`ai/STATUS.md`・`ai/TASKS.md`・`ai/assets/T-029/` だけ。
  - 手順1：コミットした3ファイルは、`ai/assets/T-029/` の指示役のファイルと中身がまったく同じ（git のハッシュが一致）。作業フォルダの3ファイル・.meta・`CHANGES_NEXT.md` もコミットと同じ。.meta（シェーダー・スクリプトのほう）は変わっていない。BOM なしのまま。
  - 手順2：`adv_w05.fbx.meta` の差分は `isReadable: 0 → 1` の1行だけ。
  - 手順3：①髪の頂点を同じ位置どうしで法線を平均し、UV3 に入れる。線をふくらませるときだけ使う（`_UseSmoothNormal`）。②髪の面でステンシル 1 を書き、`OUTLINE_OUTER`（Comp NotEqual）で 0.015 手前へずらして描く。体は `_OutlineOuterPush` が 0 なので、このパスは描かない。③顔の板だけ `_BottomFade` 0.06。合成用のマテリアルは既定値の 0 のまま。作った髪のメッシュは、閉じるときに消している。
  - 手順4：`CHANGES_NEXT.md` に指定の1行。
  - 絵：今回は Unity で本物の `AdvStage_RT` を ReadPixels で撮った、と撮り方も書かれている（背景も透明になっている）。確認役も2枚を見た。前髪は線の色で塗りつぶされていない。毛先の線は続いていて、肌色のすき間はない。眉は前髪の下で薄く透ける。えりの下の跡は消え、あごの下に段差もない。④（髪色で線の色が変わる）は、金髪で一時的に出して見たと書かれているが、その絵は置かれていない。
  - Console：今回は Unity MCP がつながり、エラー 0 を確かめている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 寄りの絵では、右のほおの横（顔の右の端と髪の間）に、細い線が少し見える気がする。指示役のメモにあった「ほお横の細い線」かもしれない。目立つようなら `_OutlineOuterPush` を 0.010 に下げる。
  - 髪がスキンメッシュなら、UV3 の法線は骨の動きで回らない。頭のかたむきは 4〜5°くらいなので、線の太さがほとんど変わらないうちは問題ない。T-028 で頭を大きく動かすときは見てほしい。
  - `isReadable: 1` は FBX 全体にかかるので、体のメッシュの分もメモリが増える。2〜3体ならたいしたことはない。

## 2026-12-23 T-027 劇（ADV）用の細かい2頭身キャラを Unity に入れ、デバッグメニューで1体を出して表情・まばたき・口パクを確かめる（確認役）
- 判定：OK（ファイルとコードの確認として。エディタの Play モードでの操作と Console の確認は残っている）
- 見たもの：コミット cd2f6ef（親 b8d6b3d＝T-026 との差分）、`ai/STATUS.md` の記録、確認用の絵 `unity_bust_normal.png`・`unity_full_normal.png` と `preview_expressions.jpg`
- 完了条件：ファイルとコードの上では満たしている
  - 範囲：変わったのは `Resources/Adv/`（素材・シェーダー3つ・.meta）、`Scripts/Adv/`（4ファイル）、`GameRunner.cs`、`Main3DHook.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`・`ai/TASKS.md`・`ai/assets/T-027/` だけ。Main3DLoadTest・Crowd3D は触っていない。作業フォルダのスクリプト・シェーダー・`adv_w05.fbx.meta`・`GameRunner.cs`・`Main3DHook.cs`・`CHANGES_NEXT.md` は、どれもコミットとまったく同じ。`.blend`・`.py`・README・見本の絵は `Resources` に入っていない。
  - 手順1：FBX は Generic・Avatar なし・マテリアルを取り込まない。顔の部品はミップマップなし・Clamp・読み取り不要（例として `eyes_normal.png.meta` を見た）。
  - 手順2：`SoccerLifeAdvToon` は明暗2段階（smoothstep ±0.03）・縁の光・キー色の塗り替え（体）・髪色の倍率（髪色の線形 ÷ 150/255 の線形）・裏返しの輪郭線。数値（影の色・境・縁・太さ・輪郭線の色）は指定どおり。Gamma のプロジェクトでも線形で計算している。光はレイヤー29だけに当たる専用のもの。
  - 手順3：顔と眉の RenderTexture（1024）を、表情・まばたき・口が変わったときだけ描き直す（前回と同じなら描かない）。合成の順は face_base → 目 → 口 → しるし。ハート目は mark が blush なので、重ねるのは1回。眉は `灰色×2×髪色×0.65` で、`brow_dy` だけずらす。描く順は髪のあと（2030）で、2回目は ZTest Greater・70%。
  - 手順4：まばたきは can_blink=1 の5つだけ（2.5〜5秒ごと、0.12秒）。表情を変えるとまばたきは止まり、間かくを取り直す。口パクは 1文字 0.06秒、口は 0.08秒ごと、0 と 3 が続いたら 1〜2 にする。句読点で 0、話し終わったら表情の口に戻る。呼吸・頭のゆれ・話すときのはずみ・立ちポーズもある。
  - 手順5：レイヤー29・専用カメラ（FOV 23.91°＝85mm 相当）・透明背景の RT。ほかのカメラとライトからはレイヤー29を外す。閉じると、キャラ・マテリアル・RT 3枚・ルートを全部消す（⑦はコードの上では満たしている）。
  - 手順6：見出し「劇（3D）」と項目を「3D負荷テスト」の下に足した（開発ビルドだけ）。開いている間は、AUTO の日送り・日送りボタン・日のゲージ・朝のイベント・メイン画面 3D の操作とタップを止める。
  - 手順7・8：既存の2ファイルは、前も後も BOM なし（`using` で始まる）。`CHANGES_NEXT.md` には指定の1行。T-026 の行が消えているのは、v0.39.1 のビルドでリリースノートへ移ったため（RELEASE_NOTES で確かめた）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 作業役も書いているとおり、③まばたき・④口パク・⑦閉じたあとの後始末と、デバッグメニューからの操作は、Play モードで動かしていない（コードを読んだだけ）。Console も見ておらず、代わりに csc でコンパイルしてエラー 0 を確かめている。次にエディタか開発ビルドで、開く → 表情を 13 回送る → 口パク → 髪色 → 寄り／全身 → 閉じる、をひととおり触ってほしい。
  - 確認用の絵 `unity_*.png` の背景は薄い水色で、透明ではない。Unity につながっていないのにどう撮ったかが STATUS に書かれていない。①②⑤⑥（ずれ・表情・眉の透け・髪色）が、実際の Unity の絵で確かめられているのかははっきりしない。絵の上では、顔・眉の透け・輪郭線は見本と合っている。
  - カメラが試作と少し違う：寄りは注視点 0.68・距離 2.15、全身は 0.54・3.05（指示は 0.62・3.0）。絵で見て合わせたものなら問題ない。
  - 背骨のひねりはコードでは +6°（指示は −6°）。Blender と Unity で向きが逆になるためだと思われる。絵では自然に見える。
  - 句読点で口が閉じるのは、次の文字が出るまでの 0.06 秒だけ（句読点で間を取っていない）。閉じたのが見えにくいかもしれない。間を取るかどうかは T-028（台本）で決めればよい。
  - 操作パネルは `DrawGameGui` の最後に描いている。IMGUI では先に描いたボタンが先にタップを受けるので、パネルの下にメイン画面のボタン（MENU など）があると、そちらが反応するかもしれない。触って確かめてほしい。
  - ほかのカメラ・ライトからレイヤー29を外す処理は、閉じても元に戻さない。レイヤー29はほかで使っていないので、害はない。

## 2026-12-22 T-026 3Dのメイン画面：カメラを引くとスタジアムの見た目が壊れるのを直し、道で動けなくなるキャラを直し、角度の最初を「低め」にする（確認役）
- 判定：OK（ファイルとコードの確認として。端末での目視と、エディタで20日進めた確認は残っている）
- 見たもの：コミット b8d6b3d（親 b6f444d「自動バックアップ 2026-12-22 23:00」との差分）、`ai/STATUS.md` の記録、site_lv1〜3.fbx の平らな部品の高さ（確認役が FBX を読んで確かめた）
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-026/` の確認用の絵2枚だけで、範囲どおり。作業フォルダの `Main3DLoadTest.cs`・`CHANGES_NEXT.md` はコミットとまったく同じ。間の自動バックアップのコミットには、範囲外で残っていた変更（仕様書2ページ、`ProjectSettings.asset`、`REVIEW.md`、`build_lv2.py` など）が入っている。
  - 手順1：原因は (a) 深度の精度不足で、(b) 影の距離が広すぎることが重なっていた、と STATUS に書かれている。near 0.1・far 600（比 1:6,000）で、端末の 24 ビット深度だと遠くで1段の幅が 0.02〜0.03 になる。重なっている面の差（0.01〜0.03）より大きいので筋が通る。
  - 手順2：`PlaceSiteCamera` で near を「距離×0.2（最小 0.3）」（距離 50→10、180→36）、far を「距離＋200×倍率」にした。テスト用の `ResetCameraPose` では near を 0.1 に戻す。影は `shadowDistance` を「距離＋75×倍率、上限 265」にし、bias を 0.08・0.5 にした。解像度とカスケードは変えていない。部品は読み込んだあとで、apron を +0.02、pitch_surface・st2_pitch・pr2_pitch を +0.05 上げ、地面を −0.03 から −0.15 に下げた。確認役が FBX で高さを見たところ、上げたあとの上の面は、コンコースや広場 0.015〜0.02、エプロン 0.04〜0.05、ピッチ 0.08〜0.11、地面 −0.15 で、どれも 0.03 以上離れる。白線はピッチの絵柄で、別の部品ではないので、ピッチを上げても隠れない。ずらすのは敷地を読み込んだときに1回だけなので、上がり続けることはない。
  - 手順3：`StuckTimer` で見張る。目標から 0.4 より遠く、`Stationary` でもないのに、毎秒 0.3 も進めない状態が 2 秒続いたら、1.5 秒だけ `GhostTimer` にする。その間は、よける・譲る・押し離しをやめ、ほかの人の先読みからも外す。抜けたときは `stuck` を記録する（開発ビルドだけ）。そのほか3つ直した。向かい合って右へずれる先が道の外なら左を選ぶ。ずれた先が今の位置と重なって進めないときは、目標へまっすぐ向かう。同じ向きについて行くとき（向きの差の cos が 0.7 以上）は、譲って止まらない。
  - 手順4：`Main3DDefaultAngle` を 25 にした。覚えている値はそのまま。
  - 手順5：`Main3DLoadTest.cs` の先頭は、前も後も BOM なしで変わっていない。手順6：`CHANGES_NEXT.md` は指定の1行。Console はエラー 0。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 完了条件の③（20 日進めて道で 3 秒以上止まりっぱなしの人がいないか、`stuck` の数）と④（`main3d_angle` を消して MENU が「低め」になるか）は、未実施と STATUS に書かれている。①②は、距離 50 と 180 で角度 25 の絵2枚と、計算だけで確かめている。ほかの角度（35・45）と、端末（Android）での見た目は、次の開発ビルドで見てほしい。
  - 席（seat）と通路（aisle）の差 0.02 は、部品を動かさず、深度の精度を上げることで直している。端末でスタンドの段に筋が残るなら、ここを見る。
  - 作業役も書いているとおり、`ClubDialogView.cs` の、登録が無いときの角度の初期値が 35 のまま残っている。ふだんは `Main3DLoadTest` が登録するので、表に出ることはない。
  - 詰まりの見張りでは、譲って止まっている時間も「進めていない」に数える。混んでいる所では、2 秒ごとに誰かがすり抜けて重なって見えることがある。目視のときに見てほしい。

## 2026-12-22 T-025 3Dのメイン画面を通常のビルドでも使えるようにし、MENU に表示の設定（2D/3D・カメラの距離・角度）と、10分の負荷の測定を足す（確認役）
- 判定：OK（ファイルとコードの確認として。エディタ・端末での目視①〜⑥と、通常のビルドでの確認は残っている）
- 見たもの：コミット b018066（親 b0b847b「T-024」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `Main3DLoadTest.cs`、`Main3DHook.cs`、`GameRunner.cs`、`ClubDialogView.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけで、範囲の中（`Crowd3D.cs` は変えていない）。作業フォルダのコード4つと `CHANGES_NEXT.md` は、コミットの中身とまったく同じ。
  - 手順1：`Boot` の `Debug.isDebugBuild` の止めを外した（バッチモードだけ止める）。起動を `BeforeSceneLoad` にして `DontDestroyOnLoad`。`Awake` では PlayerPrefs を読んで `Main3DHook` に登録するだけで、カメラ・光・敷地・キャラは `EnterMainMode`（3D を使うとき）か負荷テストを始めたときに作る。2D に戻すと（`ExitMainMode`）、敷地・キャラ・テクスチャに加えて、カメラと光も壊す（前は止めるだけだった）。敷地・キャラ・絵柄は `Resources/Load3D` から読むので、通常のビルドにも入る。開発ビルドだけのものは、その場所で `Debug.isDebugBuild` を確かめている：`SetCount`、`SetSite`（出入りの記録の表示 18 を含む）、`[Crowd3D]` のログ、FPS の帯、10分の測定、施設のレベルの切替。メイン画面を2フレーム描かなかったとき（試合・会議室など）と、アプリが後ろに回ったとき（`OnApplicationPause`）は `SuspendMain3DRender` でカメラと光を止め、環境光と影（`shadowDistance`・`shadowCascades`・`shadowResolution`）を元に戻す。戻ったら `ResumeMain3DRender` で 3D の設定にして、すぐに1枚描く。
  - 手順2：MENU の音量の下に「表示の設定」を足した。「2D／3D」は `GameRunner.SetMainView3D` を使い、`ToggleMainView3D` もこれを呼ぶように共通にした。`CreateCrowd` が無いと 3D は押せない。距離（70／100／140）は `main3d_distance` に、角度（25／35／45）は新しい `main3d_angle` に覚える。角度はメイン画面モードだけ `_mainAngle` を使い、負荷テストの `_tiltIdx` とは別。今の値と 0.5 以上ずれていれば、どのボタンも明るくしない。2D のときは、距離と角度を薄くして押せなくする。左の文字（クラブ名など）は、右の列にかからない幅に縮めた。
  - 手順3：デバッグメニュー「3Dメイン画面」に「10分の負荷を測る（開始／中止）」を足した（3D のときだけ始められる）。600 秒ぶん、メイン画面の 3D を描いているフレームだけ数え、それ以外（別の画面、アプリが後ろにいた時間）は「除いた時間」に足す。結果は、平均 fps・1% low・最遅・フレーム数・電池（初め→終わりと差）・電池の状態・除いた時間・端末名。画面の真ん中に出し（タップで閉じる）、`load10min_log.txt` に距離・角度・GPU 名と一緒に1行足す。測っている間は左上に「測定中 残り m:ss」（別の画面では「一時停止」）。
  - 手順4：編集した4つの .cs の先頭は、前も後も BOM なしで変わっていない。手順5：`CHANGES_NEXT.md` は指定の1行。Console はエラー 0（エディタの再コンパイル後）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - エディタでの①〜⑥（とくに ④2D のときに Hierarchy に 3D の物が無い、⑤試合中は 3D のカメラが止まる）は未実施。指示役が予定している通常のビルドでの確認と一緒に見てほしい。
  - 10分の結果の画面は、ゲームの画面を全部描いた後に描いて、そのタップをそこで使い切っている。そのため、閉じるタップがその前に、下にあるボタンやキャラ・建物（Update で見ているもの）にも届くことがある。測定は開発ビルドだけなので、閉じるときは何も無い所をタップすればよい。
  - 「1% low」は、遅いほうから 1% の所のフレーム時間（99 パーセンタイル）を fps にしたもの。遅い 1% の平均ではないので、ほかの計測ツールより少し良い数字になることがある。
  - 通常のビルドでも `Main3DLoadTest` は毎フレーム `Update` を通る（2D のときは何もせずに戻る）。重さはほぼ無い。

## 2026-12-22 T-024 デバッグメニューを整理する（見出しを押して開く形・はみ出したらスクロール・3D の項目を分けて古い項目を消す）（確認役）
- 判定：OK（ファイルとコードの確認として。Game ビューと端末での目視①〜⑤は残っている）
- 見たもの：コミット b0b847b（親 a9ede27「T-023」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `DebugMenuView.cs`、`GameRunner.cs`（`_debugMenu.Add` の所だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけで、範囲どおり。作業フォルダの `GameRunner.cs`・`CHANGES_NEXT.md` はコミットとまったく同じ。`DebugMenuView.cs` は、作業フォルダが CRLF、コミットが LF で、改行を除けば同じ。
  - 手順1：開いた直後は見出しだけを並べ、見出しを押すとその見出しの項目だけが開く（ほかは閉じ、同じ見出しをもう一度押すと閉じる）。右に「▶ 件数」／「▼ 件数」。開いていた見出し（`_openSection`）は、メニューを閉じても消さない。外から使う入口（`IsOpen`・`Close`・`Add`・`Hits`・`Draw`）の形は前と同じ。
  - 手順2：パネルは、画面の上下に 24 ずつ残し、デバッグボタンの上に収まる高さまで。中身が長いときは、パネルの中の上下ドラッグとホイールでスクロールでき、右の端に幅 5 の印（つまみ）を出す。押してから 16 より動いたら、離しても見出し・項目を選ばない。パネルの中で押して外で離しても閉じない。外で押して離したときは、前と同じく閉じるだけ。見出しを開くと、その見出しが見える所までスクロールする。長い名前は文字を 22 から 15 まで小さくして収める。
  - 手順3：見出しの並びは「補強・移籍 → スポンサー → スキル → 季節 → 3Dメイン画面 → 3D負荷テスト」（見出しは最初に `Add` した順に並ぶ作り）。「3Dメイン画面」に指定の3つ、「3D負荷テスト」に指定の9つ。「キャラの新旧」「キャラの倍率」「見下ろす角度」はメニューから消えた。`RunSite(11)`〜`(13)` の処理は残っている。
  - 手順4：編集した2つの .cs の先頭は、前も後も BOM なしで変わっていない。手順5：`CHANGES_NEXT.md` は指定の1行（v0.38.0 の APK で前の2行はリリースノートへ移った）。Console はエラー 0（エディタの再コンパイル後）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Game ビュー（1920×1080・2400×1080）と端末での目視（①見出しだけが並ぶ、②どの見出しでも全部押せる、③スクロールのドラッグで押されない、④項目が前どおり動く、⑤外を押すと閉じる）は、ユーザーの次の開発ビルドで見てほしい。作業役の計算では、スクロールが要るのは「季節」と「3D負荷テスト」を開いたときだけで、28 ぶんだけ動く。
  - パネルの中で指を下ろした瞬間に、そのイベントを使い切るようにした（前は使わなかった）。パネルの下にあるほかのボタンが反応しなくなるだけなので、よい方向の違い。

## 2026-12-22 T-023 3Dのメイン画面：施設ごとに段階1〜3を切り替え、建物をタップしたらダイアログを開く（確認役）
- 判定：OK（ファイルとコードの確認として。Play と端末での目視①〜⑤は残っている）
- 見たもの：コミット a9ede27（親 b21ceae「T-022」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `Main3DLoadTest.cs`、`Main3DHook.cs`、`GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけで、範囲の中（`Crowd3D.cs` と FBX は変えていない）。作業フォルダのこのコード3つと `CHANGES_NEXT.md` は、コミットの中身とまったく同じ。
  - 手順1：メイン画面モードだけ、`LoadMainSites` で site_lv1〜3 を同じ位置・site_lv1 の大きさで読み込む。道・広場・木は lv1 だけを出し、4施設はそれぞれの段階の部品だけを出す。段階の決め方（`StageForStadiumLevel`：21・81 で切り替え、`StageForGrowthLevel`：10・25 で切り替え）と、施設の対応（練習場＝`TrainingGround`、トレーニング室＝`TrainingFacility`）は指定どおり。`GameRunner.DrawGameGui` から毎回 `SyncMainFacilities` を呼び、4つの段階が前と同じなら何もしない。変わったときだけ部品を入れ替える。クラブハウスの扉は、出している段階の扉を使う。負荷テストの「3D敷地 Lv1〜3＋45体」は今までどおり敷地全体。三角形の数（1-1-1-1 は 7,858、3-3-3-3 は 17,616 など）は STATUS に書かれている（確認役は数えていない）。
  - 手順2：建物の当たりは、出している部品のまとまりの Bounds の8つの角を 3D カメラで写した四角で、重なればカメラに近いほう。押したときにキャラ・吹き出し・アイコン（`_bubbleRects`）・UI に当たらず、キャラの詳細が出ていないときだけ建物を押せる。16 より動けばスライドになって押すのをやめる。離したときにまだその建物の上なら、`OnBuildingTapped` → `OpenPlace(PlaceKind(kind))` でダイアログを開く。`PlaceKind` に「トレーニング室→練習場のダイアログ」を足した。開いた同じフレームに外側のタップで閉じないよう、ガードもある。GameRunner 側でも、ダイアログ・関係イベント・デバッグメニュー・キャラの詳細の間は開かない。押している間は、`MaterialPropertyBlock` で `_Color` を 1.15 倍にし、離したら戻す（共有のマテリアルは変えない）。札は出さない。
  - 確認用に、デバッグメニュー「3D：施設のレベルを切替（1→10→25→81→1）」が足された（指示役のメモで許されている。`Debug.isDebugBuild` のときだけ）。
  - 手順3：編集した3つの .cs の先頭は、前も後も BOM なしで変わっていない。手順4：`CHANGES_NEXT.md` は指定の1行。Console はエラー 0（今回はエディタでの再コンパイルもできたと STATUS にある）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 「施設のレベルを切替」は、遊んでいるクラブの4施設の本当のレベルを書き換える。セーブすると残るので、確かめるときは試し用のセーブで使ってほしい。81 はスタジアム以外の施設の上限を超えるかもしれない（上限の値はこのコミットの範囲では確かめていない）。
  - 押している間の明るさは `_Color` を書き換えている。トゥーンやハイブリッドの塗りで色が別の名前のプロパティにあると、明るくならない。目視のときに見てほしい。
  - 建物の当たりの四角は Bounds を画面に写したものなので、斜めに見えるクラブハウスなどは、建物の手前の道まで当たりになることがある。キャラと吹き出しが先に当たるので、困ることは少ないと思う。

## 2026-12-22 T-022 3Dのメイン画面：画面の中でキャラが消える原因を端末で見つけられるようにし、扉で消える見せ方と、向かい合ったときに譲る動きを足す（確認役）
- 判定：OK（ファイルとコードの確認として。Play と端末での目視①〜④は残っている）
- 見たもの：コミット b21ceae（親 c21721a「T-021」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `Main3DLoadTest.cs`、`Crowd3D.cs`、`GameRunner.cs`（デバッグメニュー1行）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけで、範囲どおり。`Crowd3D.cs` の作業フォルダの中身は、このコミットと同じ（ほかのファイルは T-023 でさらに変わっている）。
  - 手順1：`RecordCrowdEvent`（開発ビルドだけ）で、`Debug.Log` に加えて `persistentDataPath/crowd3d_log.txt` に書く。その日の行だけを残し、2,000 行を超えたら古い行から消す。デバッグメニュー「3Dキャラの出入りの記録を表示」（`RunSite(18)`）で、左上（y=184）に直近6件（時刻・名前・理由・画面内か外か）を出す。出入りのほかにも、大移動（`warp`）、閉鎖期間の全員非表示（`hide_cast`）、敷地の作り直し（`rebuild_site`）、全員の作り直し（`clear_actors`）を記録している。
  - 手順2：(a) 扉の前で `Destroy` していた → 手順3で直した。(b) 30 より遠いと瞬間移動していた → やめて、2D の位置から離れているときは 2.5 倍の速さで追いかける。60 より遠いときだけ、前後とも画面の外ならそのまま移し、画面の中なら 0.3 秒で小さく→移す→0.3 秒で大きく。(c) 作って2秒以内に帰る人は、もともと `Exiting` で入口へ歩く。消して2秒以内にまた来た人は、`_recentDespawns` の消した所から歩かせる。どれもコードで確かめた。
  - 手順3：`EnteringDoor`・`ExitingDoor` を足した。扉では 0.4 秒で、扉の奥（クラブハウスは奥 `_back`、道の左の端は外側）へ 3.2 進みながら大きさ 1→0.2 にして消す。来るときはその逆。大きさは `AnimScale` を倍率に掛けて変える。
  - 手順4：`StepActiveActorsWithYield` で、1.5 秒先までに半径の和の 1.15 倍より近づく相手を探す。向きの差が 120 度より大きければ、2人とも自分の右へずれる（最大で半径の和の 1.2 倍、戻りは 1 秒）。横から来るときは `StableHash(id)` の順で、後の人が 0.6 秒止まる。2D の位置から離れてよいのは半径の和の 2 倍まで。止まっている人と、`SetFrozen`・`SetSlow`・`BeginStand` の人（`Crowd3D` で集めて渡す）は動かさない。押し離しでも、止まっている側は押さない。
  - 手順5：編集した3つの .cs の先頭は、前も後も BOM なしで変わっていない。手順6：`CHANGES_NEXT.md` は指定の1行（v0.37.1 の APK で前の行はリリースノートへ移った）。Console はエラー 0。Unity 付属のコンパイラでもエラー・警告 0。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 出入りの記録の表示は、3D の絵を描く所（`DrawWorld`）で描いているので、その後に描く吹き出しや上の UI の下になることがある。端末で読めるか見てほしい。
  - 横から来る人の「0.6 秒止まる」は、止まり終わってもまだ当たりそうなら、また止まる。混んでいる所で、同じ人が何度も止まって見えないか、目視のときに見てほしい。
  - `BeginStand` で集めた id は `ReleaseStand` で外す。`ReleaseStand` を呼ばずに終わる流れがあると、その2人はずっと「動かさない人」のままになる（2D の群れの位置へも歩かなくなる）。GameRunner はふつう `ReleaseStand` を呼んでいるので、念のための指摘。

## 2026-12-22 T-021 3Dのメイン画面：帰る選手が入口に着く前に消えないようにし、作る・消すのログを足す（確認役）
- 判定：OK（ファイルとコードと計算の確認として。端末での目視とエディタのログは残っている）
- 見たもの：コミット c21721a（親 d95c96a「T-020」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `Main3DLoadTest.cs`、`Crowd3D.cs`（`SyncMainScreen` に `stageSquadDeparture`・`hideNonSquad` を渡す1行）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけで、範囲どおり。作業フォルダのコード2つと `CHANGES_NEXT.md` は、コミットの中身とまったく同じ。
  - 手順1：固定の 8 秒と 10 秒をやめた。帰り始めたとき（来始めたとき）に、経由点を含めた入口までの道のり（`ExitPathDistance`・`EnterPathDistance`）を求め、「道のり ÷ 速さ ＋ 3 秒、上限 40 秒」をその人の `MaxStateSeconds` にしている。道のりは、歩かせるときの経由点（`NextExitWaypoint`・`NextEnterWaypoint`）と同じ順で足している。入口から 1.5 以内に着いたらすぐ消すのは前と同じ。
  - 手順2：帰る人と来る人の速さは、メイン画面でふつうに歩く速さ（1.4×倍率6×0.6×1.8＝毎秒 9.072）の 2.5 倍で、毎秒 22.68。
  - 計算：確認役でも同じ式で計算した。横 +96 から道の左の端（−124）までの道のり 220 なら、上限 12.70 秒に対して 9.63 秒で入口から 1.5 の所に着く。広場の右下の角から道を通る道のり 264 でも、上限 14.64 秒で、着くほうが先。作業役の数字（9.65 秒、11.18 秒など）と合っている。
  - 手順3：帰る途中で 2D でまた来る人になったら、その場から引き返し、その時の位置から上限を求め直す。一覧から消えた人も、着くか上限になるまで歩かせる。
  - 手順4：`Debug.isDebugBuild` のときだけ、`[Crowd3D]` で始まる1行を出す。出すのは作った（`spawn`）・来始めた（`enter`）・帰り始めた（`exit`）・消した（`despawn`）とき。中身は id、名前（選手・監督とコーチ・フロントの名簿から探す）、選手かスタッフか、理由、入口までの距離、上限、かかった秒数。理由は、最初からいた／来る／帰る／不在／試合日の退場／退団と、消したときの（入口到着）か（時間切れ）。
  - 手順5：編集した2つの .cs の先頭は、前も後も BOM なしで変わっていない。手順6：`CHANGES_NEXT.md` は指定の1行。
  - Console はエラー 0。Unity 付属のコンパイラでもエラー・警告 0。エディタで数日進めたログは、作業役の `Unity_RunCommand` がつながらず未実施と STATUS に書かれている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 手順2の「ふつうに歩く速さの 2.5 倍（今は 1.8 倍）」は、2通りに読める。作業役は、メイン画面の歩く速さ（すでに 1.8 倍）のさらに 2.5 倍と読んだ。そのため、帰る人と来る人は、テストのキャラの元の歩く速さの 4.5 倍、前（毎秒 12.7）の約 1.8 倍で、かなり速い。もう一方の読み方（元の速さの 2.5 倍、毎秒 12.6）だと前とほぼ変わらず、いちばん右から帰る選手は 17 秒ほどかかる。どちらにしても上限が距離で決まるので、途中では消えない。走って見えすぎるなら、目視のあとで `MainExitSpeedScale` を下げればよい。
  - 理由「退団」は、日が変わって一覧から消えた人にも付く。また、試合日には、隠れたスタッフや帰る選手がみな「試合日の退場」になる。どちらもログの字だけの話で、動きには関係ない。
  - `CHANGES_NEXT.md` の前の行と新しい行の間に、また空の行が1つ入った。害はない。
  - 端末での目視（T-020 の①〜⑤と、道の真ん中で消えないか）は、指示役のメモどおり、次の開発ビルドでまとめて見てほしい。そのとき、`[Crowd3D]` のログが Console（または logcat）で見られる。

## 2026-12-22 T-020 3Dのメイン画面：指でスライド・ピンチで寄り引き、自動で寄るのをやめる、キャラが急に消えたり出たりするのを直す（確認役）
- 判定：OK（ファイルとコードの確認として。Play での目視①〜⑤は残っている。下の「気になったこと」2つ目と3つ目は指示役に見てほしい）
- 見たもの：コミット d95c96a（親 8b3aa43「T-019」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `Main3DLoadTest.cs`、`Crowd3D.cs`、`GameRunner.cs`、`Main3DHook.cs`、`GroundCrowd.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけで、範囲どおり。作業フォルダのコード5つと `CHANGES_NEXT.md` は、コミットの中身とまったく同じ。
  - 手順1：3D のときは `NoteBubbleForFocus`・`NotePickupForFocus` が何も積まず、`UpdateViewCamera` で注視を消して `_viewZoom = 1`。`TryBubbleFocus` を呼ばないので `_focusTapReady` も立たず、「どこをタップしても吹き出しを押した扱い」も無い。`_focusBubbleHolders`・`_zoomHold` は寄りのためだけに使われているので、AUTO・フルオートの待ち方は変わらない。2D の経路はそのまま。
  - 手順2：2本指の間の距離の比でカメラの距離を変え（広がると寄る）、50〜180 に収める。最初は 100、角度は変えない。ホイールでも同じ（0.9 のべき）。`PlayerPrefs` の `main3d_distance` に覚え、起動時とメイン画面モードに入るときに読む。ピンチ中と、ピンチのあと全部の指が離れるまでは `BlocksWorldTap = true`。
  - 手順3：UI の外で押した1本指が、メイン画面の座標で 16 より動いたらスライドにし、`DragSite` と同じ式で注視点を動かす。範囲は `Clamp`（テストの範囲を `ExpandX`・`ExpandY` で倍率に合わせたもの）。スライド中と、離したそのフレームは `BlocksWorldTap = true`。そのあいだ、キャラには「離した・止める」だけを渡し、吹き出し・拾えるアイコンはマウスのイベントを受けない（絵は描く）。UI の上（上の情報・MENU・日送り・AUTO・デバッグ・ダイアログ・キャラの詳細）で始まった指はスライドにしない。
  - 手順4：`Crowd3D` から長押しのドラッグを消し、`DragMainActor`・`EndDragMainActor` も消えた。2D の `GroundCrowd` のドラッグはそのまま。
  - 手順5：原因は、2D で帰る人がその場から薄れて消え、来る人が前にいた所（道や広場の途中）に薄れて出るのを、3D では薄れずにすぐ作る・すぐ消していたため、と STATUS に書かれている。`GroundCrowd.UpdatePresence` で確認役も同じ動きを確かめた（帰るときは `Anchor = Feet`、その場から）。直し方は、`PersonSnapshot` に読むだけの `Arriving`・`Hidden` を足し、3D のキャラに「入ってくる／いる／帰る」の3つの状態を持たせた。切り替えた直後にいる人はその場に出し、それより後に来た人は入口に作って道を通って歩かせる。帰る人、`HideNonSquad` で隠れた人、名簿から消えた人は、入口まで歩いてから消す（最大 8 秒）。入口は、選手が道の左の端、スタッフとフロントがクラブハウスの正面（建物の大きさから手前の真ん中を求める）。帰る途中で戻ってきた人は、その場から引き返す。`PresentSquadForDeparture` のように、出てすぐ帰る人は 3D には作らない。帰る人はタップと吹き出しの対象にしない。
  - 手順6：編集した5つの .cs の先頭は、前も後も BOM なしで変わっていない。手順7：`CHANGES_NEXT.md` は指定の1行（v0.37.0 の APK で、T-019 の行はリリースノートへ移っている）。
  - Console はエラー 0。Unity 付属のコンパイラでもエラー・警告 0。Play での目視①〜⑤と、エディタで数日進めた調べは、作業役の `Unity_RunCommand` がつながらず未実施と STATUS に書かれている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Play と端末での目視（①吹き出しが出ても寄らない、②ピンチ・ホイールで 50〜180、③スライドで見て回れて短いタップは効く、④数日進めても道や広場の真ん中で急に消えたり出たりしない、⑤2D に戻すと前と同じ）は、ユーザーの次の開発ビルドで見てほしい。
  - 最大 8 秒が、選手には短いかもしれない（計算での見立て）。メイン画面モードでは帰る速さが毎秒約 12.7（1.4×倍率6×0.6×1.8×1.4）なので、8 秒で約 100 しか進めない。選手の入口（道の左の端）は ×1.5 で横 −124 にあるので、横 −24 より右から帰る選手（ほとんど全員）は、着く前に道の途中で消える。最初のカメラ（距離 100、注視 (20, −14)）では画面の左の端が横 −28 くらいなので、横 70 より右から帰る選手は、画面の中で消えそう。目視で気になるなら、選手は帰る速さを上げるか、上限を長くするのがよい。
  - 手順5の「作った・消したときに id と理由をログに出す」は入っていない（コードを追って原因を決めた）。原因はコードで説明がつくが、目視で直りきらないときのために、ログを足すかは指示役が決めてほしい。
  - 入ってくる人は 10 秒たつと「いる」に変わる。そのとき 2D の位置まで 30 より遠いと、瞬間移動する。めったに無いと思う。
  - ピンチ・ホイールで決めた距離は、デバッグメニューの「3D敷地 カメラの距離を切替」を押すと、その段階の距離で上書きされる。テスト用の項目なので害はない。

## 2026-12-22 T-019 メイン画面を3Dに切り替えられるようにする（第1段：3Dの群れ Crowd3D、デバッグメニューで 2D⇔3D）（確認役）
- 判定：OK（ファイルとコードの確認として。Play での目視①〜⑤は残っている。下の「気になったこと」1つ目と2つ目は指示役に見てほしい）
- 見たもの：コミット 8b3aa43（親 19c676c「T-018」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - 変わったのは `Crowd3D.cs`（新規）と `.meta`、`Main3DLoadTest.cs`、`Main3DHook.cs`、`GroundCrowd.cs`、`GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけで、範囲どおり。作業フォルダのこの7つのファイルは、コミットの中身とまったく同じ。
  - 手順1：デバッグメニューの「3D負荷テスト」の先頭に「メイン画面 2D⇔3D を切替」が入った。`PlayerPrefs` の `main_view_3d`（既定 0）を覚え、`CreateMainCrowd()` で `GroundCrowd`／`Main3DHook.CreateCrowd()` を作り直して `Load()`・`TickCrowd(0f)`。登録が無ければ 2D。起動時（`AttachSession`）も同じ関数で作る。3D のときはダミー45体と FPS の帯を出さず、「3D敷地 Lv1〜3＋45体」を押すと先に 2D の群れへ戻してから負荷テストを始める（`main_view_3d` は変えないので、次の起動は 3D のまま）。
  - 手順2：`Crowd3D` は中に `GroundCrowd` を1つ持ち、指定の18個（`Load`〜`WalkSide`）はそのまま中へ渡している。
  - 手順3：写し方は x 31〜1888 → 道の横の端から端（`CurRoadX0`〜`CurRoadX1`）、y 1048〜469 → 手前の広場（`CurPlazaY0`）から奥の帯（`CurStripY1`）で、2D の上ほど奥になる向きも合っている。外は `ClampToWalkArea`。速さの上限つきで向かい、30 単位より遠ければ瞬間移動。押し離しは見た目の位置だけ（2回）。向きは動く向き（毎秒 360° まで）、止まるとカメラのほう。足は進んだ距離に合わせる。
  - 手順4：中の `GroundCrowd` で見えている人（`!Hidden && Alpha > 0.01`）だけ作り、いなくなったら消す。去っていく人は 2D で薄れて消えるときに一緒に消える。性別は本人の `Gender`（`Walker` に性別を持たせ、作る所2か所とも入れている）。髪型と髪の色は id の FNV-1a ハッシュで選び、`Random` は使っていない。服は自クラブの `EmblemIndex` の色。敷地はスタジアム Lv 1〜20／21〜80／81〜 で lv1／lv2／lv3。
  - 手順5：`TryHeadPoint`（足もと＋1.15）・`TryFocusPoint`（足もと＋0.55）を 3D カメラで 1920×1080 に写し、画面の外や薄いとき（Alpha 0.35 未満）は false。
  - 手順6：3D のときは 2D の背景・クラブハウス・2D のキャラを描かず、「`DrawWorld`（3D の絵）→ `Crowd3D.Draw`（＋だけ）→ 吹き出しなど」の順。＋の描き方は `GroundCrowd` の中で `DrawGrowthLabelAt` に分け、2D は同じ式のまま。2D のときの描く順は前と同じ。
  - 手順7：当たりは足もと〜頭上の画面の四角（幅は高さの 0.65、最小 28）で、重なればカメラに近いほう。短いタップで中の `Select`。メイン画面モードではカメラのドラッグ（`DragSite`）は効かない。
  - 手順8：編集した既存の4ファイルの先頭は、前も後も BOM なしで変わっていない。`Crowd3D.cs.meta` の guid は `0c2c69f8…`（重なりが無いことは作業役が確かめた）。手順9：`CHANGES_NEXT.md` は指定の1行（v0.36.0 の APK で前の2行がリリースノートへ移った後なので、2行が消えているのは正しい）。
  - Console はエラー 0。Unity 付属のコンパイラでもエラー・警告 0。Play での目視①〜⑤は、作業役の `Unity_RunCommand` がつながらず未実施と STATUS に書かれている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Play と端末での目視（3D に切り替えて人が歩く、もう一度押すと 2D、①吹き出しと拾えるアイコンが頭の上でタップできる、②タップで詳細、③カメラの寄り、④1日進めても止まらない、⑤試合前後の顔の絵）は、ユーザーの次の開発ビルドで見てほしい。
  - 長押しのドラッグが 2D と少し違う。2D では押した人がその場で止まり、ドラッグで置いた所から次の行き先へ歩き出す。3D では動くのは 3D のキャラだけで、中の `GroundCrowd` の人は止まらず位置も変わらない。そのため、指を離すと元の 2D の位置へ歩いて戻る（遠ければ瞬間移動）。手順7の「長押しの扱いも今と同じ」とは少しずれるが、`GroundCrowd` には読む入口しか足せない決まりなので、直すには「押している人を止める／置いた位置を伝える」入口が要る。次のタスク（3Dのキャラが自分で歩く）でまとめて決めるのでよいと思う。STATUS には書かれていなかった。
  - 写す先の四角のうち、左下（道の左側の手前、広場の外）は歩けない所なので、2D でそのあたりにいる人は 3D では帯や広場の縁に寄せられる。人が縁に集まって見えないか、目視のときに見てほしい。
  - `AttachSession` で `_companionRefresh = 0f` が足され、2D でも起動直後に恋人の並びがすぐ決まるようになった（前は最大1秒あとだった）。害はない。
  - `CHANGES_NEXT.md` の説明の行と新しい行の間に、空の行が1つ入った。害はない。
  - `Crowd3D` が作られるのは `Main3DLoadTest` が登録したあと。起動の順番で登録が間に合わないと、`main_view_3d` が 1 でも黙って 2D になる（指定どおり）。

## 2026-12-22 T-018 段階2の敷地（site_lv2.fbx）を Unity に入れ、3D負荷テストで出せるようにする（確認役）
- 判定：OK（ファイルとコードの確認として。Play での目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット 19c676c（親 acac923「T-017」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - このコミットで変わったのは、新しい `site_lv2.fbx` と `.meta`、`GameRunner.cs`（デバッグメニューの1行）、`Main3DLoadTest.cs`（4行）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-018/` の 8 ファイル。範囲どおり。作業フォルダのファイルはコミットの中身と同じ。
  - 手順1：`Assets/.../site_lv2.fbx` は `ai/assets/T-018/site_lv2.fbx` とまったく同じ（git LFS の指す sha256 も一致）。`site_lv2.fbx.meta` は `site_lv1.fbx.meta` と guid の1行だけが違い、読み込みの設定は同じ。guid がほかと重なっていないことは作業役が確かめた。
  - 手順2：「3D敷地 Lv2＋45体」が Lv1 と Lv3 の間に、指定どおりの形で入った。`SetSite` で 2 を使う切り替えはほかに無い（9〜17 と 0 以下だけ）ので、2 で `site_lv2` を読む。
  - 手順3：`site_lv2.fbx` には、Lv1・Lv3 に無い Camera と Light が1つずつ入っていた。作業役はこれを、敷地を作った直後に無効にする2行を足して対応した（FBX は変えていない）。入れたままだと、FBX のカメラが画面に映ったり明るさが変わったりするおそれがあったので、正しい対応。材質の名前は既存の処理（絵柄 6 種・ガラス・芝・平らな塗り）と合っていると STATUS にある。
  - 手順4：`CacheSiteParts` で、Renderer を持たない子（Camera・Light）は飛ばすようにした。FBX の中のオブジェクトを確認役でも数えた：全 291 個で、`st2_` 110・`ch2_` 36・`tr2_` 22・`pr2_` 30・`tree` 86・`plaza` 5・Camera 1・Light 1。指示役の計算と同じ。
  - `CHANGES_NEXT.md` は指定の1行。Console はエラー 0、Unity 付属のコンパイラでもエラー・警告 0。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Play での目視はまだ。段階2の建物が出るか、絵柄が白くならないか、×1.5 で重ならないかは、作業役の数値の確かめだけなので、次の開発ビルドで見てほしい。
  - Renderer の無い子を飛ばす1行は、Lv1・Lv3 にも効く。今の Lv1・Lv3 は全部の子に形があるので影響はないが、あとで空の親だけの部品を入れたときは、その部品が広げても動かなくなる点に気をつける。
  - 指示役へ：次に Blender から書き出すときは、メッシュだけを書き出すとよい（作業役の提案どおり）。

## 2026-12-22 T-017 メイン画面の歩くキャラ（GroundCrowd）の入口を IMainCrowd に切り出す（動きは変えない）（確認役）
- 判定：OK
- 見たもの：コミット acac923（親 4d5bd91「T-016」との差分）、`ai/STATUS.md` の記録、TASKS の「確認事項」と指示役の「回答」
- 完了条件：コードの上では満たしている
  - このコミットで変わったのは、新しい `IMainCrowd.cs`（と `.meta`）、`GroundCrowd.cs`、`GameRunner.cs`、`MiniEventDirector.cs`、`MainPickupView.cs`、指示役の回答で範囲に足された `ClubDialogView.Preparation.cs`・`MatchPreparationView.cs`・`MatchScreenView.Opening.cs`・`MatchScreenView.PostShow.cs`、`ai/STATUS.md`、`ai/TASKS.md` だけ。作業フォルダのファイルはコミットの中身と同じ（改行コードを除く）。
  - 差分を1行ずつ見た：`GroundCrowd.cs` は `: IMainCrowd` を足しただけ。ほかの 7 ファイルは、`GroundCrowd` と書いてあった型の名前が `IMainCrowd` に変わっただけで、処理は1文字も変わっていない。`new GroundCrowd()` の所はそのまま。
  - `IMainCrowd` には外から使われている 23 の入口と、回答どおりの `WalkSide` が入っていて、それぞれ1行の日本語の説明がある。位置と四角はメイン画面の座標（1920×1080）と書いてある。`Draw` の `talkingId = null` も `GroundCrowd` と同じ既定値。
  - `.meta` の GUID はプロジェクトの中でほかと重なっていない。
  - BOM：変えた 8 ファイルとも、前と後で BOM のある・なしが同じ（`MainPickupView.cs` だけ BOM あり）。T-014 の件は起きていない。
  - `CHANGES_NEXT.md` は変えていない（指定どおり）。Console はエラー 0、Unity 付属のコンパイラでもエラー・警告 0。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 型の名前を変えただけなので、ゲームの動きは変わらないはず。念のため、次の開発ビルドでメイン画面のキャラ・吹き出し・拾えるアイコン・タップの詳細・試合前後の顔の絵が前と同じかを軽く見てほしい。

## 2026-12-22 T-016 3D負荷テストで敷地 ×1.5 を最初の値にし、キャラ同士がぶつからないようによける（確認役）
- 判定：OK（コードの確認として。Play での目視と端末の fps は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット 4d5bd91（親 da209c9「T-015」との差分）、`ai/STATUS.md` の記録
- 完了条件：コードの上では満たしている
  - このコミットで変わったのは `Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。範囲どおり。作業フォルダのファイルはコミットの中身と同じ。
  - 手順1：`DefaultExpandIdx = 1` で、最初の値と敷地を消したときの戻り先が ×1.5。切り替えは `(_expandIdx + 1) % 3` のままなので ×1.5 → ×2 → ×1 → ×1.5 の順になる。
  - 手順2：
    - 半径は `_unit × CharScale × 0.54 × (0.5 + 0.15)`。体の幅の半分＋幅の 0.15 倍のすき間で、定数で持っている。
    - 毎フレーム全部の組を見て、半径の和より近い組を重なった分だけ押し離す（`ResolveOverlaps`、1フレーム 2 回まで）。押したあとは `ClampToWalkArea` で道と広場の L 字の中に戻すので、歩ける所の外には出ない。
    - 歩く向きは、行き先への向き＋半径の和の 2.5 倍以内の相手から離れる向き（近いほど強い）。正面から来る相手（向きの内積 < −0.5、かつ前 60 度以内）には自分の右へよける力を足す。お互いが同じ決まりで動くので、どちらも右へよける。向きを変える速さは 1 秒で 360 度まで。
    - 実際に進んだ量が予定の 25% 未満の時間が 1.5 秒たまったら、行き先を選び直す。
    - 立ち止まっている（`Wait` 中の）キャラは、歩いているキャラに押されると 0.25 の割合で動く（止まっている同士なら半分ずつ）。
    - 歩きの足の振りは、実際に進んだ量に合わせるので、押されて止まっているのに足だけ動くことはない。
  - 名前のぶつかりは無い。`CHANGES_NEXT.md` は指定の1行。
  - Console はエラー 0、Unity 付属のコンパイラでもエラー・警告 0。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Play での目視はまだ。作業役が同じ計算をまねして動かした結果は、45 体・60 秒で深いめり込み 0、歩ける所の外 0、向かい合ったときは右へよけてすれ違えた。端末で、よけ方が自然か、fps が落ちていないかを見てほしい。
  - 体の幅は、指定の「体の幅」より少し広い「頭と髪を含めた幅」（0.54）を使っている。2頭身は頭がいちばん広いので、見た目で重ならないためには、こちらのほうがよい。
  - 歩ける所の角では、押し離したあとに L 字の中へ戻すため、少し重なりが残ることがある（次のフレームでまた押し離される）。
  - 作業フォルダの `ai/assets/T-018/` は未追跡で、指示役の T-018 の素材だと思われる。T-018 のコミットで入るはず。

## 2026-12-22 T-015 3D負荷テストの画面下の表示を2行にして、fps が切れずに見えるようにする（確認役）
- 判定：OK（コードの確認として。Game ビューでの目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット da209c9（親 c655f63「T-014」との差分）、`ai/STATUS.md` の記録
- 完了条件：コードの上では満たしている
  - このコミットで変わったのは `Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。範囲どおり。作業フォルダのファイルはコミットの中身と同じ。
  - 手順1：`StatsLines` で、1行目＝計測（`3D x45  30.0 fps  (1% low 25.3 / worst 52 ms)  tris 320k  1920x720` の形）、2行目＝設定（敷地Lv〜deco）に分けた。敷地を出していないときは2行目なし。指定の形と同じ。
  - 手順2：2行のときは枠の高さ 100、1行のときは前と同じ 56。枠の下端は前と同じ `Screen.height - 94 * k` のままで、上へ伸ばしているので、左下・右下のボタンとの位置関係は変わらない。各行は折り返さず（`wordWrap = false`）、幅を超えると文字を小さくして収める（最大 30、最小 20。どちらも画面の高さに合わせて `k` 倍）。
  - 手順3：`load3d_log.txt` には `StatsLine()` で同じ2行（1行目が計測）が書かれる。
  - 名前のぶつかりは無い。`CHANGES_NEXT.md` は指定の1行（v0.35.0 の APK でそれまでの行は移っている）。
  - Console はエラー 0、Unity 付属のコンパイラでもエラー・警告 0。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Game ビュー（1920×1080・2400×1080）での目視は、作業役の手元の描画のまねで確かめただけで、Unity の画面では見ていない。次の開発ビルドの端末で、2行とも切れずに見えるかを見てほしい。目安では、1920×1080 のとき2行目は 23 くらいの大きさまで小さくなる（最小 20 なので収まる）。
  - ログの2行目は、時刻が付かず、行の終わりに端末名が付く形になる（`時刻 1行目` の次の行に `2行目  [端末名]`）。読むのに困るほどではない。
  - 作業フォルダの `ProjectSettings.asset` が、また v0.35.0 のビルドで未コミットになっている。T-014 と同じく、バージョンの行だけならコミットしてよい。

## 2026-12-22 T-014 作業フォルダに残っている、タスクに入っていない変更を片づける（確認役）
- 判定：OK
- 見たもの：コミット c655f63（親 68b268d「T-013」との差分）、`ai/STATUS.md` の記録、`ai/assets/T-014/before.diff`
- 完了条件：満たしている
  - このコミットで変わったのは `.gitignore`、`ProjectSettings/ProjectSettings.asset`、`ai/assets/T-014/before.diff`（新しく作ったもの）、`ai/STATUS.md`、`ai/TASKS.md` だけ。作業フォルダのファイルはコミットの中身と同じ。ゲームのコードは変えていない。`CHANGES_NEXT.md` も変えていない（指定どおり）。
  - 手順1・2：未コミットの変更 7 ファイルと未追跡 3 件の一覧が STATUS にあり、戻す前の差分が `before.diff` に入っている（7 ファイル分。あとで戻せる）。
  - 手順3：`MatchSimulationManager.cs` は先頭の BOM が消えただけだったので元に戻した。作業フォルダの今のファイルは、コミットされている中身と同じ（改行コードの違いだけ）。同じく BOM が消えただけの `GameSession.Save.cs` も、ユーザーに聞いたうえで元に戻した。こちらも今はコミットの中身と同じ。
  - 手順4：`ProjectSettings.asset` の変更は `bundleVersion`（0.33.1→0.34.0）と `AndroidBundleVersionCode`（33001→34000）の2行だけで、`before.diff` でも確かめた。v0.34.0 の APK ビルドで進んだものなので、コミットしたのは正しい。
  - 手順5：`Claude outputs/`・`agy-check.log`・`agy-tasks-check.bat` は消さずに、`.gitignore` に足して外した。
  - 残っている未コミットの変更は、`Docs/spec/00_index.html`・`Docs/spec/11_screens.html`（指示役の仕様書 版 2.30）と `ai/REVIEW.md`（確認役の記録）だけ。どれも作業役の役割の外なので触らなかった理由が STATUS にある。ゲームのファイルではないので、APK には入らない。
  - Console はエラー・警告 0。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 仕様書 版 2.30 の2ファイルと `ai/REVIEW.md` は、指示役が次にコミットするときに入れるとよい。
  - BOM が消える変更が2つのファイルで起きていた。作業役がファイルを書き直すときの道具の設定で BOM が落ちている可能性があるので、次から気をつけるとよい（ゲームの動きには影響しない）。

## 2026-12-22 T-013 仕様書.html を章ごとのページに分ける（確認役）
- 判定：OK（ファイルの中身の確認として。ブラウザでの見た目は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット 68b268d（親 429530f「T-012」との差分）、`ai/STATUS.md` の記録
- 完了条件：満たしている（ブラウザでの目視を除く）
  - このコミットで変わったのは `Docs/spec/` の 17 ファイル（新しく作ったもの）、`Docs/仕様書.html`・`仕様書-クラブ.html`・`仕様書-リーグ.html`、`ai/STATUS.md`、`ai/TASKS.md` だけ。範囲どおりで、ゲームのコードは触っていない。作業フォルダの 20 ファイルはコミットの中身と同じ。`CHANGES_NEXT.md` は変えていない（指定どおり）。
  - 分割前の別コミットを省いた理由（`Docs/` に未コミットの変更が無く、版 2.29 はもう f5583b5 に入っていた）は STATUS にあり、筋が通っている。
  - 本文がもれなく入っているか、確認役でも自分で比べた。元の `仕様書.html`（f5583b5 の版）の本文と、`00_index.html`〜`13_v19_changes.html` の本文（「目次へ戻る」の帯と目次を除く）をつなげたものは、空白を除いた文字数がどちらも 105,305 文字で、文字の並びも完全に同じ。見出し（h1〜h3）は前後とも 41 個で、文と順番も同じ。別紙のクラブ（1,560 文字）とリーグ（1,271 文字）も、`clubs.html`・`league.html` と完全に同じ。（作業役の数え方とは 3 文字違うが、数え方の違い。中身は一致している）
  - リンク切れ：`Docs/spec/` の全ページと、置きかえた3つのファイルにあるリンク・CSS の参照を全部たどった結果、切れているものは 0。
  - 見た目：元の `<style>` の決まりは、すべて `spec.css` に入っている。違いは、`html, body` に白い背景を足したこと（もともと白なので変わらない）、クラブ名鑑だけ違った表の決まりを `body.clubs-page` に分けたこと、リーグの `ul` を本紙の `ul, ol` とまとめたこと（中身は同じ）だけ。
  - 章のページのいちばん上に「← 目次へ戻る」と版の番号（SCS-SPEC-01 版 2.29）がある。`仕様書.html` は目次だけ、`仕様書-クラブ.html`・`仕様書-リーグ.html` は `spec/` への案内だけになっている（A 案どおり）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - ブラウザで開いての見た目の確認は、作業役も確認役もしていない。`Docs/仕様書.html` から各章を開いて、前と同じに見えるかを一度見てほしい。
  - 元の本紙の 11 章に「11.0 クラブ選択画面（版 1.92）」の見出しが2回ある（前からそうで、中身を変えない決まりどおり、そのまま残してある）。指示役が次に 11 章を直すときに整理するとよい。
  - これからは、仕様を直すとき `Docs/spec/` のその章と `00_index.html` の版を直す（指示役のメモどおり）。各章の帯の版番号は 15 ページに書いてあるので、版を上げるたびに全部直すか、帯から版の番号を外すかを決めておくとよい。

## 2026-12-22 T-012 メイン画面3Dの敷地を1.5倍に広げ、飾りのダミーも置いて、45体でfpsを測る（確認役）
- 判定：OK（コードと数値の確認として。Play での目視と端末の fps は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット 429530f（親 d98e52f「T-011」との差分）、`ai/STATUS.md` の記録
- 完了条件：コードの上では満たしている
  - このコミットで変わったのは `Main3DLoadTest.cs`、`GameRunner.cs`（デバッグメニューの2行だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`。FBX は変えていない。作業フォルダのファイルはコミットの中身と同じ。
  - 手順1：`site_lv1`（183 個・7,858 三角形）と `site_lv3`（229 個・17,616 三角形）の子の一覧が STATUS にある。1つにまとまってはおらず別々のオブジェクトなので、手順2をやったのは正しい（施設ごとの親は無く、名前と位置で6つに分けている）。
  - 手順2：「3D敷地を広げる（×1 / ×1.5 / ×2）」で、施設は施設ごとにまとめて、木は1本ずつ、中心 (20,-14) から位置だけ外へ動かす。大きさは変えない。道と広場の板5枚は、横と奥行きだけ伸ばす。歩く範囲（`RoadX0`〜`PlazaY0`）は `CurRoadX0` などで同じ倍率がかかる。芝の板・カメラの動く範囲・遠くの描画距離・影の距離も倍率に合わせている。×1 に戻すと、元の位置と大きさに戻る。最初は ×1 で、敷地を作り直すと ×1 に戻る。
  - 手順4：「3D飾りのダミー（0 / 10 / 20 / 40個）」で、円柱1本と球4つを1つのメッシュにまとめた木（3,120 三角形）を、`SoccerLife/Toon`（輪郭線・影あり）で、歩く範囲の外側を囲む線の上に等間隔に置く。同じメッシュを使い回し、`StaticBatchingUtility.Combine` でまとめて描く。最初は 0 個。
  - 手順5：fps の行に `site x1.5 deco 20` の形で倍率と数が出る。三角形の数にもダミーの分を足している。
  - 名前のぶつかりは無い。`CHANGES_NEXT.md` は指定の1行（v0.34.0 の APK でそれまでの行はリリースノートに移っている）。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Console はエラー・警告 0 で、Unity 付属のコンパイラでもエラー・警告 0。施設どうし・施設と歩く範囲が重ならないこと、ダミーが歩く範囲に入らないことは、作業役が数値と平面図で確かめた。ただし Play での目視はまだ。×1.5 で建物を突き抜けないか、×1 で元の見た目に戻るかは、端末で見てほしい（fps の比べ方は指示役のメモどおり）。
  - 作業役の確認には「ダミーと建物・今ある並木が重ならないか」が入っていない。ダミーは歩く範囲のすぐ外（道の奥側は帯の 1.2 先）に並ぶので、Lv3 の ×1 ではスタジアムの床板のふちや並木と重なる所があるかもしれない。重さを測るためのダミーなので、見た目は気にしなくてよい。
  - 施設の分け方は名前と位置で決めている（`plaza` は位置で道か施設か見分ける）。今の2つの FBX では分け漏れ 0 件だが、FBX を作り直したら分け方も見直す必要がある。
  - `GameRunner.cs` は範囲の外だが、デバッグメニューに項目を足すには必要な2行で、STATUS に「ユーザー了承済み」とある（T-011 も同じ）。指示役は次から範囲に `GameRunner.cs` のメニューの行も入れておくとよい。
  - 作業フォルダの `MatchSimulationManager.cs` が未コミットで変わっているが、先頭の BOM が消えただけで中身は同じ。害はない。

## 2026-12-22 T-011 メイン画面3Dの2頭身キャラのユニフォームをクラブカラーで塗る（確認役）
- 判定：OK（コードの確認として。Play での目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット d98e52f（親 f5583b5「T-009・T-010 完了」との差分）、`ai/STATUS.md` の記録
- 完了条件：コードの上では満たしている
  - このコミットで変わったのは `SoccerLifeToon.shader`、`Main3DLoadTest.cs`、`GameRunner.cs`（デバッグメニューの1行だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`。
  - シェーダー：`ToonKeyColor.shader` と同じ HSV の見分け方（`RgbToHsv`・`HueDist`・`KeyWeight`・`Recolor`、しきい値も同じ）を足し、`_KeyColorOn > 0.5` のときだけ置きかえる。既定は 0 なので、建物・髪・顔・木は今までどおり。入力は `_ShirtColor`（赤）・`_ShortsColor`（緑）・`_TrimColor`（青）・`_CleatColor`（マゼンタ）。明暗・輪郭線・影のパスは変えていない。
  - `Main3DLoadTest.cs`：体のトゥーンマテリアル（`_matBody` から作ったもの）だけ `_KeyColorOn = 1`。色は遊んでいるクラブ（いなければ1番）で、シャツ＝color_1st、パンツとソックス＝color_2nd、襟・袖口＝背番号の色（白／黒）、スパイク＝暗い色 (0.13, 0.13, 0.16)。
  - 「3Dキャラのクラブ色を切替」で20クラブを順に変え、fps の行にクラブ名が出る。3D負荷テストを終えると、遊んでいるクラブの色に戻る。
  - 名前のぶつかりは無い。`CHANGES_NEXT.md` の1行は v0.34.0 のリリースノートに入っている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Console はエラー・警告 0 で、作業役が `char2_body.png` に同じ式をかけた画像で、境目に赤や緑がほぼ残らないことを確かめた。ただし Play での目視はまだなので、端末で見てほしい。
  - 見た目を「標準」にしたときは体が元のマテリアルに戻るので、ユニフォームは赤と緑のキー色のまま見える（前からそうで、確認用の切り替えなので問題ではない）。
  - `ToonKeyColor.shader` にある黄色のキーは入れていない（タスクの指定どおり）。作業役の画像の確かめでは、緑と黄色の境目のにじみは 0.1% 未満だった。

## 2026-12-22 T-010 クラブの色とエンブレムを新しいクラブカラーに入れかえる（確認役）
- 判定：OK（ファイルとコードの確認として。画面での目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット c2b7f38（親 ad4ab00「T-009」との差分）、`ai/STATUS.md` の記録
- 完了条件：ファイルとコードの上では満たしている
  - このコミットで変わったのは `Assets/Resources/Master/ClubColors.csv`、`Assets/Resources/emblem/emblem_01.png`〜`emblem_20.png`、`Assets/Scripts/Core/GameSession.Save.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、それと新しく入った `ai/assets/T-010/` の 22 件だけ。範囲どおり。エンブレムの `.meta` は変わっていない。
  - `ClubColors.csv` と `emblem_01〜20.png` は、コミットの中身が `ai/assets/T-010/` の同じ名前のファイルとまったく同じ（git のハッシュが一致）。
  - `ClubColors.csv`：20 行で、クラブ名と順番は前と同じ。色と背番号の色だけが変わっている。例に挙がっている色も合っている（FCカピバラ＝えんじ 95001F＋黒、ペンギン・シティ＝紺 00025A、シマエナガ＝紺 00224F、ナマケモノ＝えんじ A70349、ハリネズミ＝青 0056A8、カワウソ＝赤 ED1A49）。
  - `GameSession.Save.cs`：`ReadClub` で、`EmblemIndex` が 1〜`WorldFactory.Clubs.Length` なら `WorldFactory.Clubs[EmblemIndex - 1].NumberTextIsWhite` を使う。範囲の外のときは、セーブの値のまま。`using SoccerClub.World;` を足しただけで、ほかの読み込みは変えていない。ユニフォームの色はセーブに入っておらず、`ClubColors.csv` から読むので、古いセーブでも新しい色になる。
  - 色の直書き：`STATUS` に「クラブごとの色を直接書いている所は 0 件」とある（直していない）。メイン画面の3Dキャラの服は `ClubColors.csv` を使っていないことも書いてある。指示どおり。
  - `CHANGES_NEXT.md`：指定の1行が入っている。`ai/assets/T-010/` は消さずに残してある。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Console はエラー 0（`Unity_ReadConsole`）で、Unity 付属のコンパイラでもエラー・警告 0。ただし、クラブ選択画面・試合画面での色の目視と、古いセーブの読み込みは試していない。次の開発ビルドで端末で見てほしい。
  - 紺に近いシャツが 4 つある（ペンギン・シティ 00025A、シマエナガ 00224F、バク 002373、モモンガ 292199）。とくにペンギン・シティとシマエナガはほとんど同じ色なので、この2つが試合で当たると見分けにくいかもしれない（色はユーザーが決めたもので、このタスクの範囲の外）。

## 2026-12-22 T-009 止められたシュートを「セーブ・枠外・ポスト」に分け、「POST!」「MISS!」を出す（確認役）
- 判定：OK（コードの確認として。Play での目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット ad4ab00（親 7054295「T-008」との差分）、`ai/STATUS.md` の記録
- 完了条件：コードの上では満たしている
  - このコミットで変わったのは `MatchModels.cs`、`MatchSimulationManager.cs`、`MatchRatings.cs`、`MatchScreenView.cs`、`MatchScreenView.Broadcast.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。範囲どおり。作業フォルダのファイルはコミットの中身と同じ（`MatchModels.cs` は改行コードが CRLF なだけで、中身は同じ）。
  - `MatchModels.cs`：`ShotMiss { Save, Wide, Post }`、`DuelEvent.Miss`（既定 `Save`）、`Saved`・`Wide`・`HitPost` が指定どおり。
  - `MatchSimulationManager.cs`：`goal` を決めたあと、`breakthrough && !goal` のときだけ `_random.NextDouble()` を1回使い、重み 6：3：1 で選ぶ。それ以外は乱数を使わず `Save`。`Breakthrough`・`Goal`・点数の決め方は変えていない。`new DuelEvent` に `Miss = miss` がある。
  - `MatchRatings.cs`：ゴール −0.5、セーブ +0.7 と `Saves++`、枠外・ポスト +0.2（`Saves` は数えない）。前と同じく、セーブは +0.7。
  - `MatchScreenView.cs`：`PostTarget`・`WideTarget` は `GoalTarget` と同じ点から上へ `PostRise`（185）・`WideRise`（250）、枠外は奥へ `WideReach`（60）動かし、`OnField` を通している。ポストは今の「逆へ跳ね返って消える」動き、枠外は `ShotEnd`〜`BounceEnd` で同じ向きへ 400 進みながら不透明度 1→0。残像も同じ `target` を使う。セーブと途中で奪われた回は前と同じ `BlockTarget`。
  - `MatchScreenView.Broadcast.cs`：`DrawBroadcastStop` に名前を変え、呼ぶ所も直してある。`Breakthrough && !Goal` の回で、SAVE!／POST!／MISS! を同じ大きさ・色・影・出方・時間で出す。リプレイ中は出さない。
  - 名前のぶつかり：足した名前はほかに無い。`.Saved` を使っているのは `MatchRatings.cs` とテロップだけ。試合後の画面（`PostShow`）の「○セーブ」「好セーブ」は `Saves` を見るので、枠外・ポストは数えられない（GK が止めていないので、正しい）。
  - `CHANGES_NEXT.md`：指定の1行が T-008 の行の下に入っている。書き方の決まりにも合っている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Console はエラー 0（`Unity_ReadConsole`）で、Unity 付属のコンパイラでもエラー・警告 0。ただし Play での目視は未実施。ポストと枠外のボールの位置がゴールの絵と合っているかは、作業役が `field.png` の上に軌道を描いて確かめただけなので、次の開発ビルドで端末で見てほしい（とくに横長のスマホ）。
  - `PostRise`・`WideRise` は目安（120・200）より大きい 185・250。作業役が絵のクロスバー（y=585、上端 577）を測って決めた値で、タスクの「ピッチの絵の上で確かめて決める」に合っている。
  - 枠外のボールは、ゴールの上を越えたあと「蹴った所から到達点へのまっすぐな向き」に飛んでいく。弧の向きとは少し違うので、見て不自然なら調整してよい。
  - 乱数を1回足したので、同じセーブから進めた試合は前と違う結果になる（指示役のメモどおり。勝ちやすさは変わらない）。

## 2026-12-22 T-008 試合画面のシュートに、蹴った瞬間の光・ボールの残像・GK が止めたときの「SAVE!」を足す（確認役）
- 判定：OK（コードの確認として。エディタの Console と Play での目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット 7054295（親 15dee2f「自動バックアップ 2026-12-21 03:17」との差分）、`ai/STATUS.md` の記録
- 完了条件：コードの上では満たしている
  - このコミットで変わったのは `MatchScreenView.cs`、`MatchScreenView.Broadcast.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。範囲どおりで、試合の結果や記録（`MatchSimulationManager` など）は触っていない。作業フォルダの5つのファイルはコミットの中身と同じ。
  - 蹴った瞬間の光：`DrawShotFlash` は `duel.Breakthrough` の回だけ、`BuildUpEnd`〜`BuildUpEnd + 0.04` のあいだ、白を 0.45 から 0 へ下げて重ねる。塗る四角は `DrawReplayFrame` の光と同じ形（端の余白 `HorizontalEdgeInset`・`VerticalEdgeInset` 込み）。定数 `ShotFlashUnits`・`ShotFlashAlpha` も指定どおり。
  - ボールの残像：ボールの位置の計算を `ShotBallCenter` に分け、今のボールと残像で同じ計算を使っている。`duel.Breakthrough` かつ `BuildUpEnd`〜`ShotEnd` のあいだ、0.02 ずつ戻した 5 個を、遠いほうから不透明度 0.35→0.07・大きさ 1.0→0.6 倍で描く。`BuildUpEnd` より前に戻る残像は描かない。ゴールでない回も同じ。描き方は `DrawBallSprite` にまとめ、今のボールの描き方は前と同じ。
  - 「SAVE!」：`DrawBroadcastSave` を `DrawBroadcastGoal` の近くに作り、呼ぶ所もその次。`duel.Saved` の回で `ShotEnd`〜`ShotEnd + 0.30`、中心 (960, 300)、大きさ 140、`BcGold`、黒い影（右下へ 4px）、最初の 0.08 で 1.3→1 倍、最後の 0.08 で消える。リプレイ中は描かない。
  - 途中で奪われた回は、光・残像・SAVE! のどれも `Breakthrough`／`Saved` で止まるので出ない。GOAL!! のロゴ・得点者テロップ・リプレイの処理は変えていない。光と残像は `playUnits` で動くので、リプレイ中のシュートにも（ゆっくり）出る。これは完了条件で許されている。
  - 名前のぶつかり：足した定数・関数・`_bcSave` は、ほかの `MatchScreenView*.cs` に無い。
  - `CHANGES_NEXT.md`：指定の1行だけが入っている（前の行は APK でリリースノートへ移ったあと）。書き方の決まりにも合っている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - Console のエラー 0 と Play での目視は確かめられていない（Unity が起動していなかったため）。作業役は Unity 付属のコンパイラで `SoccerClub` アセンブリをビルドし、エラー・警告 0 を確かめている。光・残像・SAVE! の見え方は、次の開発ビルドで端末で見てほしい。
  - 「SAVE!」の字は `BarlowCondensed-Bold`（スコアや LIVE と同じ数字用の英字フォント）。指定には無かったが、英語のテロップには合う選び方。
  - リプレイ中はボールがゆっくり動くので、蹴った瞬間の光も通常より長め（およそ 2.7 倍）に光る。気になるなら、あとで調整するとよい。
  - 作業フォルダに未追跡の `agy-check.log`・`agy-tasks-*.bat` がある（範囲外なのでコミットされていない。消すかどうかはユーザーの判断）。

## 2026-12-18 T-007 メイン画面3Dの2頭身キャラの大きさを、髪を含めない体の高さでそろえる（確認役）
- 判定：OK（コードと実測の確認として。Play モードでの目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット f47a73c（親 ea3c602「自動バックアップ 2026-12-17 23:01」との差分）、`ai/STATUS.md` の記録
- 完了条件：コードと実測の上では満たしている
  - このコミットで変わったのは `Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。範囲どおり。（`Docs/仕様書.html` と `ProjectSettings.asset` の変更は、間の自動バックアップのコミットに入っている）
  - 定数 `BodyHeightRatio = 0.855f` を指定どおり追加。`BodyHeightRatio`・`bb` の名前はほかに無く、ぶつかっていない。
  - `SetNewModel`：`body`（`base2_body`）があるときは、体の高さを `_unit × 0.855` にそろえ、倍率を変えたあとの体の足元を地面に付ける。`body` が無いときは今までの処理のまま。コメントも指定どおり。
  - `CharHeight()`：新しいモデルは「体の高さ ÷ 0.855」を返すので、敷地の大きさは先頭のキャラの髪型で変わらない。古いモデルは今のまま。
  - `CHANGES_NEXT.md`：v0.33.0 の APK でそれまでの行がリリースノートに移り（`Builds/RELEASE_NOTES.txt` で確認）、T-007 の1行だけが指定どおり入っている。
  - 作業役の Unity MCP での実測：22 髪型すべてで体の高さが同じ（1.3680）、足元のずれ 0、m02 の髪込みの高さは前と同じ（比 1.000）。Console のエラー 0 件。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 完了条件のうち、Play モードでの目視（髪型が違っても体が同じ大きさに見える、敷地を Lv1／Lv3 に切り替えても敷地の大きさが変わらない）は、まだ誰も見ていない。数字では確かめてあるので、指示役が `完了` にする前にユーザーが一度見てもらえば十分。
  - `CharHeight()` は体の Renderer の bounds（いまのポーズの箱）を使う。歩いている途中に敷地を切り替えると、ポーズによってほんの少し値が変わる可能性がある。前の「髪込みの高さ」でも同じことだったので、今まで以上の問題ではない。

## 2026-12-17 T-006 メイン画面3Dのキャラに男女とも髪型をランダムで付ける（女性8種・共通4種を追加）（確認役）
- 判定：OK（コードと素材の確認として。Play モードでの目視は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット 3ce3e34（親 af203aa との差分）、`ClaudeWork/T-006/T-006_assets.zip` の中身、`ai/STATUS.md` の記録
- 完了条件：コードと素材の上では満たしている
  - 変わったのは、`Load3D/` の FBX 11・PNG 11 とその `.meta` 22（計44）、`Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。確認画像 `hair2_t006_check.jpg` は入っていない。
  - FBX・PNG は git LFS で入っている。22 ファイルとも、LFS の記録（sha256・大きさ）が zip の中身と一致した（2つは中身のハッシュまで照合、残りは大きさで照合）。
  - `.meta` は、見本にした `u01`・`w09` の FBX と PNG が、`guid` 以外 `char2_w.fbx.meta`・`char2_hair_w.png.meta` と同じ。
  - 素材の数：「範囲」には「FBX 12 と PNG 12」とあるが、zip の中身は 11 と 11（w05 は前からある）。作業役の判断どおりで、候補は男性 14 種・女性 12 種と仕様どおり。範囲の書き間違いと判断した。
  - `HairIdsByGender` に男女の候補が1か所にまとまっていて、髪型を足すときは配列に1つ足すだけで済む。`m02`→`char2_m`、`w05`→`char2_w`、ほかは `char2_〈髪型〉` で読み、プレハブは `_charPrefabs` にキャッシュする。髪の絵も同じ名前の決まりで切り替え、キャッシュのキーは「髪型＿色」。
  - 読めないプレハブは `Debug.LogError` を出して候補から外す（ゲームは止まらない）。顔（`FaceMat`）・体・髪の色の選び方は変わっていない。
  - `CHANGES_NEXT.md` の行は指定どおり。
  - Console のエラー 0 件。作業役は Unity MCP で、22 髪型すべてが読めて骨が11本あり、新しい髪が head の骨の下にあることを確かめている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 完了条件の「Play モードで男女とも複数の髪型が出て、歩いても髪が頭と一緒に動く」は、まだ目では見ていない（骨の付き方は確かめ済みなので、動きは大丈夫なはず）。指示役が `完了` にする前に、ユーザーが一度エディタで見てもらうとよい。指示役のメモにある「u01 は首の後ろに肌が少し見える」もそのとき見られる。
  - キャラの大きさは「髪を含めた高さ」を前のキャラにそろえている（前からある処理）。髪型が増えたので、背の高い髪型（まとめ髪など）のキャラは体が少し小さく見えるかもしれない。気になるなら、あとで「体の高さ」でそろえる形に変えるとよい。
  - 片方の性別の候補が全部読めなかったときは、そのキャラは新しいモデルが作られず、古いモデルも隠れるので見えなくなる。素材がそろっている今は起きない。

## 2026-12-17 T-005 メイン画面3Dの男性キャラに髪型9種をランダムで付ける（確認役）
- 判定：OK
- 見たもの：コミット af203aa「T-005 メイン画面3Dの男性キャラに髪型9種をランダムで付ける」（親 76890ec との差分）、`ClaudeWork/T-005/` の素材、`ai/STATUS.md` の記録
- 完了条件：満たしている
  - 変わったのは、`Load3D/` の FBX 9つ・PNG 9つとその `.meta` 18（計36）、`Main3DLoadTest.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。確認用の `hair2_men9_wigs.jpg` は入っていない。範囲の外は変えていない。
  - FBX と PNG の大きさは `ClaudeWork/T-005/` の素材と一致。`.meta` は、見本にした `char2_m01`・`char2_m10`・`char2_hair_m01`・`char2_hair_m10` が、`guid` 以外 `char2_m.fbx.meta`・`char2_hair_m.png.meta` と同じ（インポート設定が同じ）。
  - `SetNewModel`：男性（`i % 2 == 0`）は `m`（m02）と `m01`・`m03`〜`m10` の10種からランダムに選ぶ。読み込めなかった髪型はエラーを出して候補から外す。女性は `char2_w` のまま。髪の色（`HairColors`）、顔（`FaceMat`）、体（`BodyMat`）の処理は変わっていない。
  - `HairMat`：髪の絵は `char2_hair_` ＋髪型（m02 は `char2_hair_m`、女性は `char2_hair_w` で今までと同じ）。キャッシュのキーは「髪型＿色」で、髪型ごとに分かれる。
  - `CHANGES_NEXT.md` の行は指定どおりで、書き方の決まり（「〜を変更」）も守っている。
  - Console のエラー 0 件と、Play モードで髪が頭に乗って一緒に動くことは、作業役がユーザーと確かめている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 男性の髪型ごとに髪の絵とマテリアルができるので、メモリは前より増える（PNG 9枚で約4.8MB、読み込み後はもっと大きい）。負荷テストなので問題ないが、本番のメイン画面に入れるときは絵の大きさを見直すとよい。
  - 髪型のマテリアルは、最初の色・髪型の組み合わせが出たときに作られる。最大で 11 髪型 × 色の数。

## 2026-12-17 T-004 メイン画面3Dの見た目にハイブリッドを追加（確認役）
- 判定：OK（コードの確認として。画面での確認は残っている。下の「気になったこと」1つ目）
- 見たもの：コミット 76890ec「T-004 メイン画面3Dの見た目にハイブリッドを追加」（親 615d956 との差分）、`ClaudeWork/T-004/` の素材3つ、`ai/STATUS.md` の記録
- 完了条件：コードの上では満たしている
  - 変わったのは `Main3DLoadTest.cs`、`SoccerLifeToon.shader`、`SoccerLifeDiorama.shader` と `.meta`、`GameRunner.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md` だけ。範囲の外は変えていない（`ai/REVIEW.md` を入れなかったのも正しい）。
  - 2つのシェーダーは `ClaudeWork/T-004/` の素材とまったく同じ。`SoccerLifeDiorama.shader` は `Resources/Load3D/` の下にあり、`Shader.Find("SoccerLife/Diorama")` で見つかる。
  - `GameRunner.cs` は、デバッグメニューの文字1行だけが変わっている。
  - 見た目の最初の値は 0（ハイブリッド）。メニュー（code 14）で 0→1→2→0 と回り、画面下の表示は `StyleNames`（ハイブリッド／トゥーン／標準）から出る。ハイブリッドのときだけ太陽の影（Soft）が出て、建物・地面はジオラマ調、キャラはトゥーンのまま。
  - `CHANGES_NEXT.md` の行は指定どおりで、書き方の決まり（「〜を追加」、禁止の言葉なし）も守っている。
  - Console のエラー 0 件は、作業役が Unity MCP で確かめている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 完了条件のうち、画面で見る確認（画面下が「ハイブリッド」、建物と地面に影、メニューで3つ切り替わる）は、作業役の Unity MCP がつながらず、まだ誰もしていない。指示役が `完了` にする前に、ユーザーがエディタか APK で一度見てもらうのがよい。
  - 指示役の素材 `ClaudeWork/T-004/Main3DLoadTest.cs` は、もとからある `GUIStyle _style` と新しい `int _style` の名前がぶつかっていて、そのままではコンパイルできなかった。作業役が配置先で `_renderStyle` に名前を変えた（8か所）。確かめたところ、変えたのは名前だけで、残っている `_style` はすべて `GUIStyle` の方。正しい直し方だと思う。指示役は、次から素材をコンパイルできるか確かめてから渡すとよい。
  - 置き換えた `Main3DLoadTest.cs` は、ファイルの先頭の BOM（文字コードの目印）がなくなった（素材の方にはあった）。Unity は BOM なしの UTF-8 も読めるので、動きには関係ない。
  - Android の画質の初期値は「Medium」で、影は Hard だけ。コードは Soft を指定しているが、スマホでは硬い影になる（影は出る）。
  - `ApplyLighting()` の `QualitySettings.shadowDistance` などはゲーム全体の設定で、敷地を消しても元に戻さない。今は 3D 負荷テストだけなので問題ないが、本番のメイン画面に入れるときは戻すようにした方がよい。
  - `SetSite` の中の `_light.intensity = 0.85f;` は、すぐあとの `ApplyLighting()` で上書きされるので、もう効いていない（害はない）。

## 2026-12-17 T-003 これまでの未コミットの変更をコミット（確認役）
- 判定：OK
- 見たもの：コミット 615d956「T-003 これまでの未コミットの変更をコミット」（親 700125d）、コミット直後の git の索引（`.git/index`）、作業フォルダのファイル一覧、`ai/STATUS.md` の記録
- 完了条件：満たしている
  - `Assets/` の 1,482 ファイルは、どれも索引と大きさ・更新時刻が一致し、コミットされていないファイルは 0 件。`ProjectSettings/`・`Packages/`・`Docs/`・`ai/`・`Tools/` も、作業フォルダのファイルがすべて索引に入っている。
  - コミットの `.gitignore` と `CHANGES_NEXT.md` は作業フォルダの中身と同じ（ハッシュで照合）。`.gitignore` の最後に `ClaudeWork/` がある。
  - `ClaudeWork/` のファイルは索引にもコミットにも入っていない。
  - `CHANGES_NEXT.md` は作業フォルダの中身をそのままコミットしている（中身は変えていない）。
  - `STATUS.md` に `git status` のフォルダごとの件数と、100MB を超えるファイルがないことの確認が書かれている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - コミットに入った `CHANGES_NEXT.md` は見出しだけで、変更の行はない（前の APK でリリースノートに移されたあとの状態）。T-004・T-005 で1行ずつ足していく形になる。
  - 確認は、索引と作業フォルダの大きさ・更新時刻の照合で行った（`git status` と同じ考え方）。デバイスで git を動かせないため、ファイル全部の中身の照合まではしていない。

## 2026-12-17 T-002 連携用ファイルのコミット（確認役）
- 判定：OK
- 見たもの：コミット 700125d「T-002 連携用ファイルのコミット」（親 78ab4d3 との差分）、`ai/STATUS.md` の記録
- 完了条件：満たしている
  - コミットで変わったのは `ai/RULES.md`、`ai/REVIEW.md`、`ai/HANDOFF.md`、`ai/TASKS.md`、`ai/STATUS.md`、`CLAUDE.md`、`.agents/rules/ai-role.md` の7つだけ。ほかのファイル（`Assets/` など）は親コミットと同じ。
  - 7つとも、コミットの中身が作業フォルダのファイルと同じ（ハッシュで照合）。
  - `CHANGES_NEXT.md` は親コミットと同じ中身のまま（変えていない）。
  - `STATUS.md` の記録に、Console の確認が不要な理由が書かれている。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 作業フォルダには、`CHANGES_NEXT.md` や `Assets/` の未コミットの変更がまだ残っている（範囲どおり、このコミットには入っていない）。いつ・どのタスクで入れるかは指示役が決めてください。

## 2026-12-16 T-001 連携の動作確認（確認役）
- 判定：OK
- 見たもの：コミット 78ab4d3「T-001 連携の動作確認」（親 5aa81eb との差分）、`ai/STATUS.md` の記録
- 完了条件：満たしている
  - コミットで増えたのは `ai/STATUS.md` と `ai/TASKS.md` の2つだけ。コード・アセットは変わっていない。
  - `STATUS.md` に作業役の記録があり、役割と手順が3行で書かれている。内容は `RULES.md` の作業役の手順と合っている。
  - `CHANGES_NEXT.md` は親コミットと同じ中身のまま（変えていない）。
  - 作業フォルダの `STATUS.md`・`TASKS.md` は、コミットの中身と同じ。
- 直してほしい点：なし
- 気になったこと（直さなくてよいもの）：
  - 範囲は「`STATUS.md` と `REVIEW.md` だけ」だが、`TASKS.md` も変えている。状態を `確認待ち` にするのは `RULES.md` で作業役の役目なので、問題なしと判断した。次のタスクからは、範囲に「`TASKS.md` の状態の欄」も書いておくと迷わない。
  - 2026-12-11 からの空の `.git/index.lock` を消したのは範囲外の操作。結果に害はないが、範囲外のファイルを消す前にはユーザーに一言聞く決まりを `RULES.md` に足す案（指示役が検討中）に賛成。
  - `ai/RULES.md`、`ai/REVIEW.md`、`CLAUDE.md`、`.agents/rules/ai-role.md`、`ai/HANDOFF.md` はまだコミットされていない。

