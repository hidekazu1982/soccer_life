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

## 2026-12-28 T-106 選手交代で、キーパーはキーパーとだけ交代する（作業役：今回だけ Claude Code。コードと記録まで。**Unity での確認はまだ**）
- 変えたファイル：`Assets/Scripts/Match/MatchSimulationManager.cs`（`TrySubstitute` と、そこから分けた 2 つの関数）、`Assets/Scripts/Match/ManagerLineupAi.cs`（控えの選び方だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`
- したこと：
  1. GK の枠の代わりは控えのキーパーだけ。GK でない枠に、控えのキーパーは出さない。
  2. いちばん疲れた人が GK で、代わりのキーパーがいないときは、次に疲れた人（45% より下）を見る。
  3. 控えの 7 人にキーパーがいなければ、残りのキーパーの並び順でいちばん上の人を、後ろから見て約束していない人と入れ替える。
- 確かめたこと（Unity の外。本物の試合のコードを、変える前と後で、同じクラブ・同じ乱数の種で動かした）：
  - 全 .cs のコンパイルで、新しいエラー・警告 0（T-101 と同じやり方）。
  - 完了条件 1・2：下の表の 8 通り、合わせて 16 万試合で、GK の枠にキーパーでない人が入る交代も、キーパーがほかの枠に入る交代も 0 回。選べるキーパーがいるのに控えにいないことも 0 回（控えの 7 人全員が約束した選手のときを除く。決まりのとおり）。約束した選手が控えから外れたことも 0 回。
  - 完了条件 3：1 試合の平均（両クラブの合計。各 2 万試合）

    | 場合 | 得点：前 → 後 | 変化 | 交代の人数：前 → 後 | GK の枠の交代：前 → 後 | うちキーパーでない人が入った：前 → 後 |
    |---|---|---|---|---|---|
    | ふつう | 1.742 → 1.670 | **−4.2%** | 9.99 → 9.99 | 1.22 → 1.21 | 0.75 → 0 |
    | 控えの GK が 1 人けが | 1.805 → 1.715 | −5.0% | 10.00 → 9.99 | 1.23 → 1.21 | 0.94 → 0 |
    | 控えの GK が 2 人ともけが | 1.810 → 1.988 | +9.8% | 10.00 → 10.00 | 1.23 → 0 | 1.23 → 0 |
    | GK が全員けが | 2.315 → 2.522 | +9.0% | 10.00 → 10.00 | 1.03 → 0 | 1.03 → 0 |
    | 約束した選手が 1〜3 人 | 1.747 → 1.660 | −5.0% | 9.99 → 9.99 | 1.22 → 1.20 | 0.74 → 0 |
    | 約束した選手が 7〜9 人（控えが全員約束） | 1.808 → 1.983 | +9.7% | 10.00 → 10.00 | 1.22 → 0 | 1.22 → 0 |
    | 選べる選手が 12〜17 人（控えが 7 人未満） | 1.495 → 1.495 | 0.0% | 4.50 → 4.50 | 1.16 → 1.16 | 0.00 → 0 |
    | 先発の GK だけスタミナがとても低い | 1.984 → 1.779 | −10.3% | 10.00 → 10.00 | 2.37 → 2.06 | 1.61 → 0 |

  - ゲームの日送り（`HeadlessSimulator`、5 年 × 60 通り、リーグ 11.4 万試合ずつ）でも比べた。1 試合の得点は 2.087 → 1.984 で **−4.9%（ぶれ ±0.4）**。自クラブの勝率は 27.9% → 29.0% で、差はぶれの中（±1.0 ポイント）。
- **指示役に決めてほしいこと**：得点の平均の変化は、ふつうの試合で −4.2%、5 年の日送りで −4.9%。決まりの「5%」の内側だが、ぶれを入れるとほぼ 5% なので、直さずに相談に書いた。減る理由は、疲れたキーパーのあとに、守備の低いフィールドの選手が GK の枠に入ることが無くなったため。
- Unity Console のエラー：未確認（Unity を動かせないため）
- **未確認**：完了条件 4（スタメン紹介の控えの一覧にキーパーが出ること）、本物の試合の交代の場面
- CHANGES_NEXT.md：`- 選手交代で、キーパーがフィールドの選手と交代しないように修正`
- コミット：未（`ai/SOUDAN.md` で指示役に相談中）
- 気になったこと：控えにキーパーがいないと、疲れた先発のキーパーが最後まで出るので、得点が 1 割ほど増える（表の +9〜10%）。けがが重なったときだけ起きる。

---

## 2026-12-28 T-105 シュートの正面カメラで、耳や帽子が切れず、ヘディングのボールが顔に重ならないようにする（作業役：今回だけ Claude Code。コードと記録まで。**Unity での確認はまだ**）
- 変えたファイル：`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Match.cs`（正面のカメラの所だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`
- したこと：
  1. 打つ人の装飾（`AccessoryId`）で、見る高さと画角を 3 段（なし・中くらい・高い）から選ぶ。場面の間は変わらない。
  2. ヘディングのカメラを、前 1.93・横 0.70・高さ 0.30 にした。
- **表から変えた値**：ヘディングの「中くらい」の画角を 44 → **45**。44 だと、髪型 m04 のニット帽と魔女の帽子の先が 0.794・0.795 で、見える端（0.792）を少し超えたため。45 で 0.779・0.780 になる（輪郭線の太さも足した値）。ほかは表のまま。
- 確かめたこと（Unity の外）：
  - 全 .cs のコンパイルで、新しいエラー・警告 0（T-101 と同じやり方）。
  - 動きのデータと `AdvAccessories.bytes` で、装飾 17 種 × 髪型 11 種を計算した。当たる 0.7 秒前から当たるまで、5 つの場面、右攻めと左攻め。数字は、絵の真ん中から上の端までを 1 とした、いちばん高い所（0.792 より下なら 2424×1080 で切れない）。

    | 装飾（いちばん高い組） | 足：前 → 後 | ヘディング：前 → 後 |
    |---|---|---|
    | ウサ耳 | 1.30 → 0.74 | 1.41 → 0.73 |
    | ニット帽 | 1.16 → 0.74 | 1.20 → 0.78 |
    | 麦わら帽子 | 1.04 → 0.65 | 1.03 → 0.69 以下 |
    | キャップ | 1.02 → 0.63 | 0.99 → 0.66 以下 |
    | 猫耳 | 0.97 → 0.59 | 0.92 → 0.66 以下 |

  - ヘディングで止まる瞬間、ボールの中心から目と口までの近さは、ボールの半径の 0.40 倍 → 1.13 倍（1 より大きければ重ならない）。FBX の顔の形と、目・口の絵の場所で計算した。右攻めと左攻めの両方で、目と口はボールにもほかの人にも隠れない。髪型 m05 は、前髪が目の端に少しかかる（前のカメラでも同じ）。
  - 装飾の無い人の足のシュートは、カメラの位置・見る高さ・画角とも前と同じ値。
- Unity Console のエラー：未確認（Unity を動かせないため）
- **未確認**：完了条件 1〜4 の画面での確認の全部。低いカメラから見た芝とスタンドの見え方。`ai/assets/T-105/` の画像は撮っていない
- CHANGES_NEXT.md：`- シュートの正面からの場面で、耳や帽子が画面の上で切れないように修正`、`- ヘディングの瞬間に、ボールが顔に重ならないように調整`
- コミット：未（`ai/SOUDAN.md` で指示役に相談中）
- 気になったこと（完了条件 3 に合わせ、直していない）：**装飾の無い人でも、髪の先が 2424×1080 で切れる計算になる髪型がある**。足のシュートで m04（0.96）・w07（0.91）・m03（0.84）・w04（0.84）、ヘディングで m04（0.93）。

---

## 2026-12-28 T-104 シュートを正面から映し、蹴る瞬間に一瞬止める（作業役：今回だけ Claude Code。コードと記録まで。**Unity での確認はまだ**）
- 変えたファイル：`Assets/SoccerLife/Scripts/Match3D/MatchScene3D.cs`、`MatchPitchStage.Match.cs`、`MatchPitchStage.Motion.cs`、`Assets/Scripts/UI/IMatchScene3D.cs`、`MatchScreenView.Scene3D.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`
- したこと：
  1. `goal`・`save`・`post`・`miss`・`header` で、当たる 0.7 秒前に正面のカメラへ切り替え、当たった瞬間に 0.2 秒止め、横のカメラへ戻す。止めた頭で白く光らせる（0.35 → 0.12 秒で 0）。
  2. 止める 0.2 秒は `MatchScene3D` の中で受け持ち、場面の長さと決着の時刻に足した。止めている間は、まばたきも進めない。
  3. リプレイは、正面のカメラも止める所も使わない。
- 正面のカメラの値：タスクの初めの値のまま。ヘディングで見る所は、首の付け根から 0.28 上（顔の真ん中）。
- 決めたこと：正面から映している間は、「勝負」の札を出さない（打つ人の髪とおでこに重なり、完了条件 1 に合わなくなるため）。横のカメラに戻ると、続きから出る。
- 確かめたこと（Unity の外）：
  - 全 .cs のコンパイルで、新しいエラー・警告 0（T-101 と同じやり方）。
  - 本物の時刻の計算を 0.005 秒ごとに動かした。止まるのは 1 回で約 0.2 秒、時刻は戻らず、止めたあとも飛ばない。決着の瞬間に映る動きは、前と同じ時刻（`goal` 3.21、`save`・`post`・`miss` 3.25、`header` 2.33）。リプレイも同じ時刻を映す。`tackle_s`・`cut_s` は変わらない。
  - 動きのデータから計算した見積もりでは、5 つの場面とも、打つ人の頭は画面の横の真ん中、当たる瞬間にボールも映り、あいだに人は入らない。とても高い耳や髪は、上の端に近い。
- Unity Console のエラー：未確認（Unity を動かせないため）
- **未確認**：完了条件 1〜4 の画面での確認の全部（右攻めと左攻め、髪・帽子・耳、文字の出る時、リプレイ）。正面のカメラから見えるスタンドの見た目。`ai/assets/T-104/` の画像は撮っていない
- CHANGES_NEXT.md：`- シュートの場面に、選手を正面から映して一瞬止める演出を追加`
- コミット：未（`ai/SOUDAN.md` で指示役に相談中）
- 気になったこと：なし

---

## 2026-12-28 T-103 交代の場面とリプレイを、画面タップで飛ばせるようにする（作業役：今回だけ Claude Code。コードと記録まで。**Unity での確認はまだ**）
- 変えたファイル：`Assets/Scripts/UI/MatchScreenView.cs`、`MatchScreenView.Replay.cs`、`MatchScreenView.Substitution.cs`、`Assets/Scripts/Core/GameRunner.cs`（試合画面のタップの所だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`
- したこと：
  1. `MatchScreenView.SkipTarget`：今の時刻から飛ぶ先の時刻を返す（飛べないときは −1）。場面が出てから 0.2 秒は −1。日の終わりは越えない。
  2. `GameRunner`：「AUTO」「フル」のボタンのあとでタップを受け、`_dayElapsed` を飛ぶ先へ進める。成長は、今までどおり Update が進んだ分を足す。
  3. 2 つの場面の間、下の真ん中に「タップでスキップ」を出す（リプレイは下の黒帯の中）。2D はリプレイだけ。
- 確かめたこと（Unity の外）：
  - 全 .cs のコンパイルで、新しいエラー・警告 0（T-101 と同じやり方）。
  - 作り物の試合 150 通りを 0.031 秒ごとに調べた（飛べる時刻 約 9.3 万か所、3D と 2D）。飛ぶ先は、いつも場面の終わりの 0.005 秒あと。プレー中・ボード・PK 戦と、出てから 0.2 秒の間は飛ばない。続けて 2 回タップしても、その先は飛ばない。
- Unity Console のエラー：未確認（Unity を動かせないため）
- **未確認**：本物のタップでの動き、「AUTO」「フル」を押したときに飛ばないこと、スコア・得点者・成長の合計が飛ばさないときと同じこと（どれもコードを読んだだけ）。`ai/assets/T-103/unity_replay.png` は撮っていない
- CHANGES_NEXT.md：`- 試合の交代の場面とゴールのリプレイを、画面タップで飛ばせる機能を追加`
- コミット：未（`ai/SOUDAN.md` で指示役に相談中）
- 気になったこと：T-102 に書いた、成長の列との重なり

---

## 2026-12-28 T-102 試合の交代を、プレーとは別の場面で見せる（作業役：今回だけ Claude Code。コードと記録まで。**Unity での確認はまだ**）
- 変えたファイル：新しい `Assets/Scripts/UI/MatchScreenView.Substitution.cs` と .meta、`MatchScreenView.Scene3D.cs`、`MatchScreenView.Broadcast.cs`、`Assets/Scripts/Core/GameRunner.cs`（日を進める頭の 1 行だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`
- したこと：
  1. 交代がある回は、幕が開いたあと、止めたピッチの絵を暗くして交代だけの場面を出し、終わったらプレーを始める。まとめ方は前の札と同じ（前に見せた回から、この回まで）。
  2. 回の長さに交代の分を足し、プレー・リプレイ・ボードには、その分を引いた時刻を渡す。
  3. 左上の交代の札は、2D の設定のときだけにした。
  4. フルオートでは出さない（`SubstitutionScenes`。リプレイと同じく日を進める頭で決める）。
- 決めたこと：長さの式（2.4 秒＋1 行ごとに 0.3 秒、上限 3.6 秒）は、幕が開ききってから数える。幕から始まる回は、幕が開く 0.36 秒が別に足される。
- 確かめたこと（Unity の外）：
  - 全 .cs のコンパイルで、新しいエラー・警告 0（T-101 と同じやり方）。
  - 作り物の試合 150 通り（交代 0〜5 人ずつ、PK 戦あり・なし、3D と 2D）で、本物の計算のコードを動かした。試合の長さは、交代の場面の分だけ増える。場面が出るのは交代がある回だけ。いちばん長い場面は 3.6 秒（幕を除く）。
- Unity Console のエラー：未確認（Unity を動かせないため）
- **未確認**：見本との見比べ、2424×1080 ではみ出さないか、5 組ずつ・片方だけの見た目、名前と顔が合っているか、スコア・時間・ボードの出る時を画面で見ること。`ai/assets/T-102/` の `unity_…` の画像は撮っていない
- CHANGES_NEXT.md：`- 試合の選手交代を、プレーとは別の場面で見せる機能を追加`
- コミット：未（`ai/SOUDAN.md` で指示役に相談中）
- 気になったこと：
  - `GameRunner` が試合の上に重ねて描く成長の列（左下、縦 880〜1030）が、5 組目の行や「タップでスキップ」に重なるかもしれない。範囲の外なので触っていない。
  - 最後に見せた場面よりあとの交代は、前の札と同じで、どこにも出ない。

---

## 2026-12-28 T-101 試合前のロッカールームで、選手が監督のほうを向いて話を聞く（作業役：今回だけ Claude Code。コードと記録まで。**Unity での確認はまだ**）
- 変えたファイル：`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`（首の向きを足す所だけ）、`Assets/Scripts/Core/GameRunner.Theater.cs`（`StartLockerTheater` だけ）、`ai/theater-commands.md`（「向く」の行）、`CHANGES_NEXT.md`、`ai/STATUS.md`
- したこと：
  1. 命令「向く」の値に、役の名前（例：`監督`）を書けるようにした。正面から 60 度まで。座っている人は、体は 35 度までで、残りは首で向く。「相手・正面・左・右」は今までどおり。
  2. 首は `AdvCharacter.SetHeadLook`（1 秒に 180 度）。うなずく・息の動きに足す。座る・立つ・登場・退場・移動・ほかの「向く」で 0 に戻す。
  3. ロッカールーム：幕の前に 3 人が監督を向く → キャプテンが立って話す間は、キャプテンは正面、ほかの 3 人はキャプテンを向く → 「おう！！」の前に全員が正面。AUTO の短い形では、キャプテンの所だけ飛ばす。
- 確かめたこと（Unity の外）：
  - 全 .cs のコンパイルで、新しいエラー・警告 0（UnityEngine 2021.3 の部品を使った確かめ。Unity 6 の Console ではない）。
  - 計算では、監督を向く角度は、キャプテンと選手 1 が −60 度（体 −35・首 −25）、選手 2 が ＋60 度。3 人とも上限の 60 度で止まる。
- Unity Console のエラー：未確認（Unity を動かせないため）
- **未確認**：完了条件 1〜3 の画面での確認の全部（顔が見えるか、足や腰が長いすに刺さらないか、ほかの劇の向き）。`ai/assets/T-101/` の画像は撮っていない
- CHANGES_NEXT.md：`- 試合前のロッカールームで、選手が監督のほうを向いて話を聞くように修正`
- コミット：未（作業役の環境に git が無い。`ai/SOUDAN.md` で指示役に相談中）
- 気になったこと：なし

---

## 2026-12-28 T-100 メイン画面を歩く人の顔も、目・眉・口を人ごとに変える（作業役：今回だけ Claude Code。コードと記録まで。**コミットと Unity での確認はまだ**）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Scripts/Adv/AdvFaceComposer.cs`（`BakeFace` と、顔の板を持たない作り方だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）
- したこと：
  1. `AdvFaceComposer.BakeFace`：肌の色 → 目 → 黒目 → 眉 → 口を 1024 で重ね、半分ずつ縮めて 256×256（mipmap あり）の `Texture2D` に写す。CPU 側のコピーは捨てる。目の重ね方は T-099 と同じコード。
  2. 1 コマに 1 人だけ作る。できるまでと、名前が分からない人・画像が無いときは、今の男女の顔のまま。
  3. 材質も人ごとに 1 つ（トゥーン用の写しも 1 つ）。敷地を作り直すときは、先に元の材質へ戻してからトゥーンを当て直す。
  4. 人が消えるとき・画面を出るとき・作り直すときに、絵と材質を両方とも消す。顔を作る道具も、全員ぶん終わったら片づける。
  5. 選手は `FaceLookup`、監督・コーチ・フロントはクラブの名簿の名前と性別（写真の `StaffLook` と同じ元）で決める。
- 決めたこと：眉の色は、歩いている姿の髪の色 × 0.65。スタッフの髪の色は、前から歩く姿と詳細で違うので（範囲の外）、眉の色も詳細と違うことがある。形は同じ。
- 確かめたこと（Unity の外）：
  - 全 .cs のコンパイルで、新しいエラー・警告 0（T-099 と同じやり方）。
  - 同じ重ね方を Python で作り、今の `char2_face_m`・`char2_face_w` と並べて見た。肌の色は同じ (249,222,204)、目と口の位置もそろっている。**眉は、詳細と同じ `AdvFaceParts.csv` の位置なので、今の歩く人より少し高い。**
  - 計算では、絵は 1 人 約 0.33MB、45 人で約 15MB（部品の絵は別。上限は 20MB）。
- Unity Console のエラー：未確認（Unity を動かせないため）
- **未確認**：完了条件のすべて（画面の見た目、昼・夕方・夜、fps・いちばん長い 1 コマ・メモリの前と後、10 回出入り）。`ai/assets/T-100/` の画像は撮っていない
- CHANGES_NEXT.md：`- メイン画面を歩くキャラの顔を、人ごとに変わるように変更`
- コミット：未（`ai/SOUDAN.md` で指示役に相談）

---

## 2026-12-28 T-099 3D のキャラの目・眉・口を人ごとに変え、口パクをふだんの口に合わせる（作業役：今回だけ Claude Code。コード・素材・記録まで。**コミットと Unity での確認はまだ**）
- 変えたファイル：`Assets/SoccerLife/Scripts/Adv/` の `AdvLook.cs`・`AdvFaceComposer.cs`・`AdvCharacter.cs`・`AdvPortraitStudio.cs`、`Theater/` の `TheaterDirector.cs`・`AwardScene.cs`、`Match3D/` の `MatchSceneCast.cs`・`MatchPitchStage.cs`・`MatchPitchStage.Match.cs`・`MatchPitchStage.Motion.cs`、`Resources/Adv/AdvFaceParts.csv`、`Resources/Adv/Face/` に画像 60 枚とその .meta、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）
- したこと：
  1. 名前から目の形・目の色・眉・口を決める `AdvLook.FaceFor`。割合の表と 8 色も `AdvLook.cs` の 1 か所にまとめた。
  2. 目の絵 → 黒目（色を掛ける）→ ハートや星の順に重ねる。ウインクは本人の目の右半分と、閉じた線。掛けた色は、描いたあと必ず白に戻す。
  3. 口パクは、ふだんの口（01〜08）ごとの表にした。ふだん開いている人は、閉じるところから話し始める。
  4. 写真・動く姿・劇・優勝の場面・試合の場面・両チーム入場につないだ。試合の体は使い回すので、`Acquire` で必ず顔を付け直す。入場も同じ `Acquire` を通ることを確かめた。
  5. 画像の .meta は、`eyes_normal.png.meta` の写しで、guid だけ新しい番号にした（Unity が作る前に置いたので、設定ははじめから同じ）。
- 決めたこと：「ほかの表情は今のまま」なので、新しい段階の選び方（同じ段階を続けない・3 回で必ず閉じる）は、口が `normal` の表情だけにした。確認画面の見本の選手（名前なし）は、装飾と同じように「見本＋番号」から顔を決めた。
- 確かめたこと（Unity の外）：
  - 全 .cs を別の環境の .NET（Unity 2021.3 の参照）でコンパイルし、新しいエラー・警告 0。`TitleScreenView.cs` 149 行目（Unity 6 だけの機能。触っていない）は除いた。
  - `FaceFor` を男女 1,000 人ずつ、作った名前で数えた。表とのずれは、いちばん大きい所で 3 人／100 人。男性に `w`、女性に `m` の目は 0。同じ名前は 2 回起動しても同じ顔。

    | 項目 | 男性（％） | 女性（％） |
    |---|---|---|
    | 目の形（01 から順） | 10.9, 12.2, 8.5, 10.9, 11.7, 6.8, 10.6, 5.9, 5.3, 5.7, 5.4, 6.1 | 15.4, 17.0, 19.8, 13.7, 19.1, 15.0 |
    | 目の色（黒・茶・ヘーゼル・緑・青・灰・紫・金） | 25.7, 37.2, 8.4, 6.8, 9.8, 5.3, 2.6, 4.2 | 24.2, 36.7, 11.1, 6.7, 8.0, 6.6, 3.4, 3.3 |
    | 眉（01・02・03・04・07・08） | 24.4, 13.0, 12.5, 25.6, 5.7, 18.8 | 32.1, 4.9, 30.3, 17.2, 12.8, 2.7 |
    | 口（01〜08） | 24.5, 21.0, 15.2, 3.4, 14.9, 6.1, 10.2, 4.7 | 25.3, 18.9, 15.6, 3.9, 11.8, 7.2, 12.6, 4.7 |

  - 段階を選ぶ所だけを取り出して 10 万回ずつ動かした。同じ段階の続きは 0 回、閉じない続きは最大 3 回。
  - 同じ重ね方を Python で作り、画像を目で見た（ゲームの画面ではない）。見本の色と形に合い、`m06`・`m10`・`m09`・`w06`・`w02` のウインク・ハート・キラキラに、色のはみ出しは見えない。
- Unity Console のエラー：未確認（フォルダの読み書きだけで、Unity を動かせないため）
- **未確認**：ゲームの画面での見た目すべて（完了条件 1・2・4・5）、選手一覧を開いたときのいちばん長い 1 コマとメモリ（完了条件 6。変える前の数字も未）。`unity_….png` は撮っていない
- CHANGES_NEXT.md：`- 3Dのキャラの目・眉・口が、選手ごとに変わる機能を追加`、`- 話すときの口の動きを、ふだんの口の形に合わせるように調整`
- コミット：未（`ai/SOUDAN.md` で指示役に相談）
- 気になったこと：顔を決めていない人の顔（`w05`・茶）は、前の `eyes_normal` と少し違う。前の絵はまつ毛のまわりに白い所が残っていて、新しい絵には無い。

---

## 2026-12-27 T-098 新しいスポンサーとの契約の画面を、3D の劇にする（作業役：今回だけ Claude Code。コードと記録まで。**コミットと Unity での確認はまだ**）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/ITheaterStage.cs`、`Assets/Scripts/UI/SponsorOfferView.cs`、`Assets/Scripts/UI/TheaterCards.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterWindowView.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）
- したこと：
  1. 組み立てた劇に、選ばれるまで待つ命令「選ぶ」を足した。続きの命令は `ITheaterStage.Choose` で渡す。
  2. 契約の札に、今の契約書の項目を全部出す。「契約する」「見送る」は、言葉が出きってから出る。
  3. 契約・見送りの処理とセーブは、ボタンを押したときに行う。
  4. 今までの画面の「キャンセル」も「見送る」に変えた。
- 確かめたこと（Unity の外）：全 .cs を別の環境の .NET（Unity 2021.3 の参照）でコンパイルし、エラー 0。`TitleScreenView.cs` 149 行目（Unity 6 だけの機能。触っていない）は除いた。
- Unity Console のエラー：未確認（フォルダの読み書きだけで、Unity を動かせないため）
- **未確認**：完了条件のすべて。`ai/assets/` の画像は撮っていない
- CHANGES_NEXT.md：`- 新しいスポンサーとの契約を、3Dの劇で見せる機能を追加`
- コミット：未（PC で行う）

---

## 2026-12-27 T-097 スポンサー打ち切りの報告を、3D の劇にする（作業役：今回だけ Claude Code。コードと記録まで。**コミットと Unity での確認はまだ**）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/MeetingRoomView.cs`、`Assets/Scripts/UI/TheaterCards.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）
- したこと：
  1. クラブ会議室で営業部の人が立って報告し、秘書が座って聞く。秘書がいないとき・秘書が報告するときは 1 人で進める。
  2. 言葉と報告する人の選び方は `MeetingRoomView` のものを共通で使う。打ち切りになった会社の札を出す。
  3. 最後まで見たら `DismissSponsorCut` を呼ぶ。タイトル画面が消えてから始まる。
  4. フルオート・2D の設定・作れなかったときは今までの画面。デバッグメニューに見るだけの 1 社・5 社を足した。
- 確かめたこと（Unity の外）：全 .cs を別の環境の .NET（Unity 2021.3 の参照）でコンパイルし、エラー 0。`TitleScreenView.cs` 149 行目（Unity 6 だけの機能。触っていない）は除いた。
- Unity Console のエラー：未確認（フォルダの読み書きだけで、Unity を動かせないため）
- **未確認**：完了条件のすべて。`ai/assets/` の画像は撮っていない
- CHANGES_NEXT.md：`- スポンサー打ち切りの報告を、3Dの劇で見せる機能を追加`
- コミット：未（PC で行う）

---

## 2026-12-27 T-096 試合前のロッカールームを、3D の部屋の劇にする（作業役：今回だけ Claude Code。コードと記録まで。**コミットと Unity での確認はまだ**）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/ITheaterStage.cs`、`Assets/Scripts/UI/MatchScreenView.Locker.cs`、`Assets/Scripts/UI/TheaterCards.cs`、`Assets/SoccerLife/Resources/Theater/TheaterSets.csv`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterWindowView.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）
- したこと：
  1. 本編で台本を組み立てて劇を始める入口 `ITheaterStage.TryStartBuilt` を足した。足した命令は「腕」（上げる・下げる）。札を描く `TheaterCards.cs` は新しいファイル。
  2. 役者は写真と同じ `AdvPortraitStudio.DressPlayer`・`DressAsStaff` で着せ、黒い幕の間に 1 コマ 1 人ずつ作る。
  3. 言葉は今の `LockerTalk` のままで、長い言葉は文の切れ目で分ける。AUTO は作戦・げき・「おう！！」だけ。
  4. 立ち位置「ボードの右」は x −1.78。目安の −1.85 だと、計算では頭が 16:9 の右端から少し切れるため。
  5. 試合の 3D（`Prepare3D`）は劇と同じレイヤー 29 の光を使うので、劇が閉じてから用意する。
  6. 2D の設定・作れなかったときは今までの画面。デバッグメニューに「試合前のロッカールーム」を足した。
- 確かめたこと（Unity の外）：全 .cs を別の環境の .NET（Unity 2021.3 の参照）でコンパイルし、エラー 0。`TitleScreenView.cs` 149 行目（Unity 6 だけの機能。触っていない）は除いた。
- 計算だけのこと（画面では未確認）：AUTO の長さは 13〜14.3 秒。5 つの作戦の言葉は、どれも 2 回に分かれる
- Unity Console のエラー：未確認（フォルダの読み書きだけで、Unity を動かせないため）
- **未確認**：完了条件のすべて。`ai/assets/` の画像は撮っていない
- CHANGES_NEXT.md：`- 試合前のロッカールームを、3Dの部屋の劇で見せる機能を追加`
- コミット：未（PC で行う）

---

## 2026-12-27 T-096 劇の会話の窓・名前の札・倍速をフラットにし、横長の画面の黒い帯をなくす（作業役：今回だけ Claude Code。コードと記録まで。**コミットと Unity での確認はまだ**）
- 変えたファイル：`Assets/SoccerLife/Scripts/Theater/AwardScene.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterWindowView.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）
- したこと：
  1. 会話の窓・名前の札・次へのしるし・倍速・結果の文・前回のあらすじを、フラットな見た目にした（`TheaterWindowView.cs`・`TheaterStage.cs`）。倍速を押せる広さは前と同じ（216×72）。
  2. 舞台の絵を画面と同じ縦横比で描く。縦に見える広さは変えず、横だけ広くした（`TheaterSet.cs`）。
  3. 背景の端が見えない、いちばん横長の比を舞台ごとに計算し、そこで止める。優勝の場面の帯と幕も広げた（`AwardScene.cs`）。
  4. **`TheaterSet.cs` と `AwardScene.cs` は T-096 の「範囲」の一覧に無い。ユーザーに聞き、「2 つとも直す」の返事をもらって直した（2026-12-27）。**
- 確かめたこと（Unity の外）：全 .cs を別の環境の .NET（Unity 2021.3 の参照）でコンパイルし、エラー 0。`TitleScreenView.cs` 149 行目（Unity 6 だけの機能。触っていない）は除いた。
- 計算だけのこと（画面では未確認）：2424×1080 では、優勝の場面だけ左右に約 65px ずつ黒い帯が残る。ほかの舞台は背景の端が見えない
- Unity Console のエラー：未確認（フォルダの読み書きだけで、Unity を動かせないため）
- **未確認**：完了条件のすべて。`ai/assets/` の画像は撮っていない
- CHANGES_NEXT.md：`- 劇の会話の窓を、フラットな見た目に変更` / `- 横長の画面で、劇の左右に出ていた黒い帯をなくすように修正`
- コミット：未（PC で行う）

---

## 2026-12-27 T-095 キャラの詳細の全身の姿を、動く 3D にする（作業役：今回だけ Claude Code。コードと記録まで。**Unity の画面での確認はまだ**）
- 変えたファイル：
  - 新しいファイル：`Assets/SoccerLife/Scripts/Adv/AdvLiveStand.cs`（動く姿）、`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvUnmix.shader`（ふちの色を戻す）。.meta は Unity が作った
  - 直したファイル：`Assets/SoccerLife/Scripts/Adv/AdvPortraitStudio.cs`、`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/ClubDialogView.Flat.cs`、`ClubDialogView.MainDetail.cs`、`ClubDialogView.cs`
  - 記録：`CHANGES_NEXT.md`、`ai/STATUS.md`。`ai/TASKS.md`（状態だけ）
  - 範囲にある `ClubDialogView.NewFront.cs`・`ClubDialogView.Voice.cs` は、直す所が無かった
- したこと：
  1. いつも：呼吸・頭のゆれ・まばたき（`AdvCharacter.Tick` をそのまま使う。`AdvCharacter.cs` は変えていない）。
  2. 選んだとき：手を振る（調子 40 未満・けが中は肩を落とす）＋口を約 1.5 秒。タブを開き直したとき・詳細を開き直したときも出る。
  3. 情報の行（スキル・プロフィール）をタップして説明に変わったとき：口を約 1.5 秒。
  4. キャラをタップ：手を振る → うなずく → 跳ねる の順。動いている間は受け付けない。人が替わると最初に戻る。
  5. 何もしないとき：8〜12 秒に 1 回、うなずくか手を振る（調子 40 未満・けが中は無し）。
  6. 体・カメラ・光は写真とは別に 1 組。服と色・カメラと光の作り方・枠の高さは、`AdvPortraitStudio` のコードを分けて両方で使う。写真の撮り方の順番と数字は変えていない。
  7. カメラの位置は写真と同じにし、写す範囲だけ左右 0.25・上 0.16・下 0.04（背の高さを 1 として）広げた。下にも足したのは、肩を落とすと体が 0.018 下がり、写真の足元の余白 0.0165 をこえるため。
  8. 毎秒 30 回まで、`LateUpdate` で 1 コマ 1 回描く。人を替えたコマだけは、その場でもう 1 回描く（前の人の姿が 1 コマ残らないように）。0.5 秒で止め、20 秒で片づける。光を探すのは 1 秒に 1 回。
  9. 動く姿が出るときは、写真は撮らない（切り替えの時間を足さないため）。用意できないときだけ写真を出す。2D の設定では今までどおり 2D の絵。
- 確かめたこと（Unity の外）：
  - `Assets/Scripts` と `Assets/SoccerLife/Scripts` の全 .cs を、別の環境の .NET（Unity 2021.3 の参照）でコンパイルした。`TitleScreenView.cs` 149 行目（Unity 6 だけの機能。今回は触っていない）を除いてエラー 0。警告は前からある `MiniEventDirector.cs` の 2 件だけで、直す前と同じ。シェーダーはコンパイルしていない。
  - 式の計算では、写真と動く姿の足元のずれは 0.01px、背の高さのちがいは最大 0.43%、幅は最大 0.15%（枠の高さ 1.175〜1.7 の 5 通り）。**これは計算で、Unity の画面で測った数字ではない。**
- Unity Console のエラー：未確認（フォルダの読み書きだけで、Unity を動かせないため）
- **未確認**：Unity でのコンパイル（C# とシェーダー）、完了条件 1〜5 のすべて（4 か所の動き、画面での大きさと足元、手や耳の切れ、黒い縁、1 コマの時間と切り替えの時間、20 秒後の片づけと 10 回の開け閉め、ほかの写真が前と同じか）。`ai/assets/T-095/` の 4 枚は撮っていない。シーンの開き直しもしていない。
- CHANGES_NEXT.md：`- キャラの詳細で、全身のキャラが動く見た目を追加`
- コミット：T-095 だけのコミットは無い。コードは 23:01 の自動バックアップ `ce50b93` に、ほかの変更といっしょに入った（push するしくみなので、作り直しはしない）
- 追記（23 時すぎ）：12/27 22:55 の APK v0.51.0（開発ビルド）が、T-095 のファイルを含めて `SUCCESS` になっていた（`Builds/nightly-status.txt` とリリースノートで見た）。画面・Console・警告は見ていない。
- 気になったこと：
  - 毎コマのメモリの確保は、描く所では無くした。ただし、まばたきと口の形が変わるコマだけ、前からある `AdvCharacter.RefreshFace` が文字列を少し作る（範囲の外なので変えていない）。光を探す 1 秒に 1 回も少し確保する。
  - `CHANGES_NEXT.md` は、12/27 の朝に中身が空に戻った変更（APK を作ったあとの片づけと思われる）が未コミットで残っていた。T-095 の 1 行はその上に足したので、コミットすると両方が入る。

---

## 2026-12-27 T-094 メイン画面のエンブレムと矢印を、見本の大きさにする（作業役：今回だけ Claude Code）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.MainChrome.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/GrowthLogView.cs`（コメントだけ）、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）。エンブレムの余白の表と描く関数 `DrawFitEmblem` は、T-091 で `ClubDialogView.Flat.cs` に入れたものを使う（新しいファイルは無し）
- したこと：
  1. エンブレム：余白を除いた部分を 132 に、比を変えずに収め、真ん中にそろえた。絵は読み取りできない設定なので、20 個分の数字を表で持つ。`emblem_10`・`emblem_16` のふちにある細い線のごみは、数えず描かない。
     - 132 いっぱいだと角が丸から出る絵があるので、いちばん遠い点が丸の半径の 96.5% をこえないように小さくする。小さくなるのは `emblem_05`（123×110）・`emblem_14`（118×130）・`emblem_19`（120×98）の 3 つ。
  2. 相手のエンブレム：同じやり方で、丸 88 の中の 74。
  3. `flat_next`：見える矢印の幅を 38 にし、矢印の中心を丸の中心に合わせた（絵は 76 で描く。84 いっぱいで描くと、見える幅は 42 になるため）。
  4. 日送り・試合開始の札は、AUTO 中もうすくしない。押せないことは前と同じ。
  5. 「フル」「デバッグ」は、メイン画面でキャラの詳細を開いている間は描かず、当たりも無くした。デバッグのメニューを開いたまま詳細を開いたときは、メニューを閉じる。
  6. `GrowthLogView.cs` のコメントを `Flat/flat_pickup_*` に直した。
- 確かめたこと（Unity の外）：
  - `Assets/Scripts` の全 .cs を、別の環境の .NET（Unity 2021.3 の参照）でコンパイルした。`TitleScreenView.cs` 149 行目（Unity 6 だけの機能。今回は触っていない）を除いてエラー 0、警告は前からある `MiniEventDirector.cs` の 2 件だけ。
  - 元の絵とコードの表を使い、20 個を計算どおりに並べた絵を作って見た。全部丸の中に収まり、真ん中にある。**これは Unity の画面ではない。**
- Unity Console のエラー：確かめられなかった（フォルダの読み書きだけで、Unity を動かせないため）
- **確かめていないこと**：Unity でのコンパイル、完了条件 1・2 の Unity の画面、AUTO 中の札の色、詳細を開いたときの「フル」「デバッグ」。`ai/assets/T-094/` の 3 枚は撮っていない。シーンの開き直しもしていない。
- CHANGES_NEXT.md：記載なし（指示どおり）
- コミット：`T-094 …` の 1 つ（2026-12-27、ユーザーの了承をもらって、指示役が PC で実行）
- 気になったこと：エンブレムの絵を差し替えたら、`ClubDialogView.Flat.cs` の表 `EmblemArtBounds` も直す必要がある。

---

## 2026-12-27 T-091 MENU の画面を、フラットデザインにする（作業役：Antigravity の続きを、今回だけ Claude Code）
- 変えたファイル：`Assets/Scripts/UI/ClubDialogView.FlatMenu.cs`（新規。.meta あり）、`Assets/Scripts/UI/ClubDialogView.cs`、`Assets/Scripts/UI/ClubDialogView.Flat.cs`、`Assets/Scripts/Core/GameRunner.cs`（お知らせを隠す所だけ）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`（状態だけ）
- したこと：
  - Antigravity が残したコードを、最後のコミット（`479f80c`）の `DrawMenu`・`DrawDisplaySettings`・`DrawVolume`・`DrawResetConfirm` と読み比べた。音量（タップと引きずり）・2D／3D・距離・角度・試合画面・行き先 3 つ・リセットは、呼ぶものと押せる条件が前と同じ。位置と大きさの数字は、タスクの指示と合っている。
  - 足した直し 2 つ：
    - MENU のエンブレムも絵の余白で小さかった（白い丸 200 の中で約 130×124）。余白を除いて 164 に収める `DrawFitEmblem` を `ClubDialogView.Flat.cs` に作って使った（見本に合わせた大きさ）。
    - シーズンのお知らせ (360, 136, 1200×64) が MENU のクラブ名と音量に重なるので、MENU を開いている間は描かない。閉じるとまた出る。
  - リセットの「消去する」は、コードを読んで、前と同じ 3 つ（確認を閉じる・`_resetRequested`・`Close`）だけをすることを確かめた。押していない。
- 確かめたこと（Unity の外）：T-094 と同じ方法で、T-091 だけの状態もコンパイルした（結果も同じ）。Antigravity が残したコードは、12/26 23:03 ごろに Unity が作った `SoccerClub.dll` に入っていたので、直しを足す前のものは Unity でコンパイルできている。
- Unity Console のエラー：確かめられなかった（フォルダの読み書きだけで、Unity を動かせないため）
- **確かめていないこと**：足した直しの Unity でのコンパイル、完了条件 1〜3 の画面と操作（見本との並び、いちばん長いクラブ名・秘書の文、音量・切り替え・行き先・キャンセルを実際に押すこと）。`ai/assets/T-091/` の 2 枚は撮っていない。シーンの開き直しもしていない。
- CHANGES_NEXT.md：`- MENUの画面を、フラットな見た目に変更`（前回追記ずみ）
- コミット：`T-091 …` の 1 つ（2026-12-27、ユーザーの了承をもらって、指示役が PC で実行）
- 気になったこと：
  - `GameRunner.cs` には T-091 と T-094 の両方の変更がある。T-091 の分は「T-091：MENU は画面いっぱいなので」のコメントと、その下の `if` だけ。
  - クラブハウスを開いている間も、シーズンのお知らせが上に重なって描かれる作りになっている（範囲の外なので変えていない）。

---

## 2026-12-26 T-090 メイン画面のキャラの詳細を、フラットデザインにする（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/ClubDialogView.MainDetail.cs`、`Assets/Scripts/UI/ClubDialogView.Flat.cs`、`Assets/Scripts/UI/ClubDialogView.NewFront.cs`、`Assets/Scripts/UI/ClubDialogView.NewClubhouse.cs`、`Assets/Scripts/UI/ClubDialogView.Voice.cs`、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`（3D メイン画面のカメラ）、`CHANGES_NEXT.md`、`ai/assets/T-090/unity_detail_player.png`、`ai/assets/T-090/unity_detail_business.png`、`ai/STATUS.md`、`ai/TASKS.md`（`ai/TASKS.md` は指示役の未コミット変更を混ぜないよう作業ツリーのみ更新）
- したこと：
  - **実装・旧詳細コードの削除（コンパイル OK）**：
    - `ClubDialogView.MainDetail.cs`・`ClubDialogView.Flat.cs`・`ClubDialogView.NewFront.cs`：クラブハウスの左の面（`DrawFlatPlayerLeft`・`DrawFlatStaffLeft`・`DrawFlatFrontLeftBody`）をそのまま使い回すフラット詳細に統一。面は `(0, 96)` から下（上の帯の下にもぐる）、名前は `x=204`・幅 `560`（エンブレムを避ける）、✕ は白い丸 `(788, 108, 64)`。ネストした `GUI.BeginGroup` を使いスクロール・行タップ・吹き出しの座標ズレを防ぎつつ、✕ ボタンはグループ外の chrome 座標で描いて横長画面でも ✕ マークの回転中心が丸の中央に収まるようにした。
    - 横長画面では `MainDetailOriginX() = Min(0, -hx + LeftCameraInset)` で左端に寄せ、左余白を面の帯の色で埋める。`HitsMainDetail` で斜めの面＋左余白の当たりを判定し、面の上を押しても後ろのキャラや建物に反応しないようにした。
    - 姿の大きさは T-093 と共通（ウサ耳や帽子も体の大きさをそろえ、エンブレムの後ろに重なってよい）。
    - フロントの「交代する」「解雇する」は出さず、事業部の人だけ下に黄色の丸いボタン「施設のレベルアップを相談する」(56, 1000, 480×64) を出し、中身の箱を `216px` に縮める。
    - `GameRunner.cs`：詳細を開くたびに `ResetMainDetail()` で小タブ・スクロール・吹き出し説明を初期状態へ戻し、3D メイン画面なら `Main3DHook.FocusMainDetail` を呼ぶ。成長ログは詳細表示中は隠したまま、上の帯・MENU・AUTO・日送りは出したまま。旧 `DrawPlayerDetail`・`DrawStaffDetail`・`DetailRect` を削除。
    - `Main3DHook.cs`・`Main3DLoadTest.cs`：詳細を開いたとき、選んだキャラ（体の中心）が画面の左 45% にいれば見えている右側の真ん中（`0.725`）へ 0.30 秒でなめらかに移動する `FocusMainDetailCamera` / `TickDetailCameraPan` を追加（実際の奥行距離 `vp.z / _unit` で算出、島の端は `Clamp` で止める）。右側（`0.45..1.0`）に見えていれば動かさず、閉じたときも勝手に元の位置へ戻さない。手動スライド・ピンチ開始で即座にパンを停止。
    - `ClubDialogView.NewClubhouse.cs`・`ClubDialogView.NewFront.cs`・`ClubDialogView.Voice.cs`：使わなくなった古い詳細の描き方（`DrawNcDetail`・`DrawNcStaffDetail`・`DrawNcDetailCommon`・`DrawNcDetailPanel`・`DrawNcInfo`・`UpdateNcInfoScroll`・`NcBand`・`NcRowBox`・`NcEffectRow`・`NcButton`・`DrawNcVoiceArea`・`DrawNcVoice` 等、計 634 行）を削除。スタジアム・練習場・試合後・イベント画面が使う `Nc…`（`DrawNcFrame`・`NcBox`・`NcRound`・`NcPortraitBackground` 等）はすべて維持。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜4 の検証結果（Unity 6000.3.26f1 PlayMode 実機確認・撮影・目視照合）**：
    1. **選手・監督・フロント・事業部の 4 とおり**：OK
       - `ai/assets/T-090/unity_detail_player.png`（こーひー・DF CB・青面）、`ai/assets/T-090/unity_detail_business.png`（そう・事業部・紫面＋「施設のレベルアップを相談する」黄色ボタン＋箱の縮小）、および監督（こーら・MGR・緑青面）・フロント（ジョン・秘書・紫面、ボタンなし）の 4 とおりすべて見本（`mihon_detail.png`）と同じ並びで、はみ出し・重なりなしを確認。
    2. **3D カメラ追従（左で動く／右で動かない／閉じても戻らない）**：OK
       - 右側のキャラ（`club-11-p2`, `vx0=0.791`）：カメラ移動 `diff=0.0000`（動かず）。
       - 左側のキャラ（`club-11-gk2`, `vx0=0.382`）：カメラが `(-9.26, 8.00)` → `(-55.27, 8.00)`（`diff=46.0121`）へ動き、キャラが **`vxAfter=0.703`**（右側中央付近）に表示。
       - 詳細を閉じたとき（`ClearSelection`）：カメラ移動 `diff=0.0000`（勝手に元の位置へ戻らない）。
    3. **「施設のレベルアップを相談する」の動作**：OK
       - 事業部スタッフ（そう）で `CanConsultBusiness=True`、`ConsultBusiness()` で `_supportOpen=False → True`・`_supportOffer != null` となり、従来どおり施設レベルアップ相談画面が開くことを確認。
    4. **横長（2424×1080）の表示・当たり判定**：OK
       - 2424×1080 で監督（こーら）の詳細を一時撮影して目視確認。面が画面の左端から帯色でつながって出て、エンブレムと名前「こーら」が重ならず、✕ マークも丸の中央に収まることを確認。`HitsMainDetail` も左端 `(-240, 500)=True`・面内 `(200, 500)=True`・面外 `(900, 500)=False`。
  - **後処理**：GameView 解像度を 1920×1080 に戻し、PlayMode を止め、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isPlaying=False`, `isDirty=False` を確認。
- Unity Console のエラー：0 件（新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- メイン画面でキャラを押したときの詳細を、クラブハウスと同じ見た目に変更`
- コミット：（途中コミット `c7e8d48` へ ✕ マーク修正・撮影 2 枚・`ai/STATUS.md` を統合して T-090 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-089 メイン画面のボタン・札・吹き出しを、フラットデザインにする（作業役）
- 変えたファイル：`Assets/Resources/Flat/`（18 枚＋meta 追加）、`Assets/Resources/Bubble/`（9 枚＋meta・フォルダ削除）、`Assets/Resources/MainScreen/`（旧 6 枚＋meta 削除）、`Assets/Resources/Stats/`（`icon_pickup_*` 5 枚＋meta 削除）、`Assets/Scripts/Core/GameRunner.MainChrome.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/HeadBubbleView.cs`、`Assets/Scripts/UI/MainPickupView.cs`、`Assets/Scripts/UI/GrowthLogView.cs`、`Assets/Scripts/UI/MiniEventDirector.cs`、`CHANGES_NEXT.md`、`ai/assets/T-089/unity_home.png`、`ai/assets/T-089/unity_matchday.png`、`ai/assets/T-089/unity_home_wide.png`、`ai/assets/T-089/unity_bubbles.png`、`ai/STATUS.md`、`ai/TASKS.md`（`ai/TASKS.md` は指示役の未コミット変更を混ぜないよう作業ツリーのみ更新）
- したこと：
  - **実装・素材配置・不要リソース整理（コンパイル OK）**：
    - `Assets/Resources/Flat/` に `flat_bubble_*`（10 枚）・`flat_pickup_*`（6 枚）・`flat_dateslab.png`・`flat_next.png` の計 18 枚を配置し、全 18 枚に `alphaIsTransparency=true`・`mipmapEnabled=false`・`npotScale=None`・`maxTextureSize=2048`・Android `ASTC_6x6` を設定。
    - `GameRunner.MainChrome.cs`・`GameRunner.cs`：上の帯（`#22304A`・高さ 96・横長は左右端まで）・日付の面（`#3A4A68`＋`flat_dateslab`）・2 段文字（日付・総合力・資金・総年俸、細い斜め区切り、ウィンターブレイクや最大桁の自動縮小）・エンブレム白丸 (26, 12, 160 の中に 132、インカメラ避け)・MENU（1712, 30, 170 白ふち 8・黄色丸・三本線）・日送り（1540, 924, 348×124、`flat_next`／試合日は `#E5484D`＋白丸相手エンブレム、AUTO 中はうすく）・AUTO（1732, 846, 156×64、他画面は 119×60 収まり）・ゲージ（1540, 864, 176×28、他画面枠維持）・休日の印（112×40、`#E5484D` ふちなし）・シーズンのお知らせ（360, 136, 1200×64、`#22304A`＋黄丸「！」）・帯全体の当たり判定を実装。
    - `HeadBubbleView.cs`：`Resources/Flat/flat_bubble_*`（特訓含む 10 種）へ切替、丸 112・しっぽ先位置維持・影なし。
    - `MainPickupView.cs`：`Resources/Flat/flat_pickup_*`（6 種）を 80 で描画、上がる文字を能力 `#2E7BE6`・お金 `#35A853` に白いふちどり。
    - `GrowthLogView.cs`：白い丸い行（高さ 42、線・影なし）・左に `flat_pickup_*` を 38・伸び `#2E7BE6`・下がり `#D2432F`・名前 `#22304A`。
    - `MiniEventDirector.cs`：`Draw` と `EnsureArt` を白い角丸 32 の箱（線なし）・黄色丸い名前札（`#22304A` 文字）へ変更。
    - 他で未参照であることを確認した T-089 で使わなくなった旧絵 20 枚（`Resources/Bubble/bubble_*.png` 9 枚、`MainScreen/{icon_nextday,icon_pickup_money,button_auto_off,button_auto_on,button_gameday,frame_00}.png` 6 枚、`Stats/icon_pickup_{def,dri,pas,sht,sta}.png` 5 枚）と不要な読み込みフィールド・`StatIcons.Pickup` を削除。
    - 迷うもの／他画面で使用中のため残した絵：`MainScreen/gage_{frame,framebg,bar}_nextday.png`（`ClubDialogView.cs` 音量で使用中）、`MainScreen/button_nextday.png`（`ClubSelectView.cs` で使用中）、`Stats/icon_{def,dri,pas,sht,sta}.png`（`StatIcons.Draw` で使用中）、`MainScreen/day_off.png` など T-089 以前から未使用だったもの。
  - **完了条件 1〜5 の検証結果（Unity 6000.3.26f1 PlayMode 実機確認・撮影 4 枚・目視照合）**：
    1. **見本照合・最大桁**：OK
       - `ai/assets/T-089/unity_home.png`（1920×1080・通常日）および `ai/assets/T-089/unity_matchday.png`（1920×1080・試合日＋AUTO オン＋ゲージ＋相手エンブレム）で見本（`mihon_home.png`・`mihon_matchday.png`）と同じ並び・色・はみ出しなしを確認。
       - 資金・総年俸に `9999億9999万円` を入れた表示も自動縮小して区切り・MENU と重ならないことを確認（確認後復元）。
    2. **当たり判定・帯の貫通防止**：OK
       - `HitsInfoPlate(960, 48)=True`・`(960, 120)=False`、`HitsMainDayButton(1714, 986)=True`、`HitsMainAutoButton(1810, 878)=True`、`HitsMainControls` が MENU `(1797, 115)` および上の帯 `(600, 50)` で `True` となり後ろのキャラへ貫通しないことを確認。
    3. **10 種の吹き出し・6 種の拾えるアイコン・成長ログ・休日の印・お知らせ**：OK
       - `Flat/` 新規 18 枚すべてロード確認（18/18）。`ai/assets/T-089/unity_bubbles.png` で吹き出し・拾えるアイコン・上がる文字（青・緑の白ふちどり）・成長ログの白い丸い行・シーズンのお知らせが見本（`mihon_parts.png`）どおりに出ることを確認。
    4. **横長（2424×1080）と縦長（1440×1080）**：OK
       - `ai/assets/T-089/unity_home_wide.png`（2424×1080）で上の帯・日付の面が左右端まで伸び、エンブレムがインカメラ避け、MENU・日送り・AUTO が右端に収まりすき間なし。
       - 縦長（1440×1080）でも一時撮影し、上下左右の端に合いすき間がないことを確認（一時ファイルは削除済み）。
    5. **試合前・会議・スポンサーの他画面**：OK
       - 置き場所と大きさを変更していない `LineupGaugeRect`/`LineupAutoRect`/`LineupDayButtonRect`、`MeetingGaugeRect`/`MeetingAutoRect`、`SponsorGaugeRect`/`SponsorAutoRect` の重なり `False`、`DrawFlatAutoButton` のコンパクト幅（119×60）収まりを確認。
  - **後処理**：PlayMode を止め、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isPlaying=False`, `isDirty=False` を確認。
- Unity Console のエラー：0 件（新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- メイン画面の上の帯・ボタン・吹き出しを、フラットな見た目に変更`
- コミット：（途中コミット `21e6964` へ撮影 4 枚・`CHANGES_NEXT.md`・`ai/STATUS.md` を統合して T-089 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-093 クラブハウスの全身の姿を、ウサ耳や帽子の人も同じ大きさにする（作業役）
- 変えたファイル：`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/ClubDialogView.cs`、`Assets/Scripts/UI/ClubDialogView.Flat.cs`、`Assets/Scripts/UI/ClubDialogView.NewFront.cs`、`ai/assets/T-093/unity_player_rabbit.png`、`ai/assets/T-093/unity_player_normal.png`、`ai/assets/T-093/unity_player_hat.png`、`ai/STATUS.md`、`ai/TASKS.md`（`ai/TASKS.md` は指示役の未コミット変更を混ぜないよう作業ツリーのみ更新）
- したこと：
  - **実装（コンパイル OK）**：
    - `AvatarPhotos.cs`：選手・スタッフ両方の `Stand` に `bool keepSize = false` 引数を追加し、`uniformSize = talkFace || keepSize` で `AdvPortraitStudio.Stand`／`StaffStand` を呼ぶように変更。`talkFace == false` のときは口開き・まばたきの追加撮影を行わない。既存の 5 引数呼び出し（会話の画面など）の結果は未変更。
    - `ClubDialogView.cs`：`PortraitOf` に `bool keepSize = false` を追加し、キャッシュキーに `keepSize` の区別を含めた（2D フォールバックは従来のまま）。
    - `ClubDialogView.Flat.cs`：
      - `DrawFlatStand(Rect box, Texture2D stand, bool uniformSize)` を変更し、3D 写真（`uniformSize == true`）のときは装飾の無い人（`AvatarLibrary.SheetWidth × SheetHeight`）が枠 `(56, 268, 310×420)` に収まる倍率を全員に使い、`AvatarPhotos.StandArea` で足元（下端と中心）をそろえて背の高い絵を上へはみ出させるようにした。2D 設定の立ち絵は従来のまま。
      - `DrawFlatPlayerLeft` と `DrawFlatStaffHeaderBlock` で、姿を名前・ポジション／役職の札・性別の丸・メタ文字・ひとことより先に描く順番に変更（上の紺の帯はもともと最後）。
      - `FlatStaffStand` でも `keepSize = true` で撮るように統一し、スタッフとフロントも選手と同じ体の大きさにした。
    - `ClubDialogView.NewFront.cs`：フロント左の「役職・誕生日」の行用に `FlatFrontRoleLabel` を追加し、営業部・強化部・広報部・事業部（GM・秘書・アカデミーはそのまま、丸い札と一覧は短い形のまま）に統一。`NcFrontEffect` 内の「Lv」4 か所を「LV」に統一（クラブハウス内から「Lv」表記を一掃）。
  - **完了条件 1〜3 の検証結果（Unity 6000.3.26f1 PlayMode 実測・撮影・目視照合）**：
    1. **4 人の大きさ一致（1920×1080 画面上のピクセル実測）**：OK（ちがい 3% 以内）
       - ふつうの髪（`えびふらい`・`m06`・装飾なし）：`390×480`（`tall=1.000`）、足元〜目 `202.33px`、シャツ幅 `104.92px`、最上端 `y=325.2`
       - とがった髪（`しおん`・`m04`・装飾なし）：`390×528`（`tall=1.099`）、足元〜目 `201.18px`（-0.57%）、シャツ幅 `104.92px`（0.00%）、最上端 `y=284.2`
       - ウサ耳（`みのり`・`w05`・`ears_bunny`）：`390×592`（`tall=1.232`）、足元〜目 `200.05px`（-1.13%）、シャツ幅 `104.92px`（0.00%）、最上端 `y=227.0`
       - 帽子（`あいす`・`m03`・`hat_knit`）：`390×564`（`tall=1.174`）、足元〜目 `200.32px`（-0.99%）、シャツ幅 `104.92px`（0.00%）、最上端 `y=249.2`
       - 最大差：足元〜目 **1.13%**、シャツ幅 **0.00%**。口開き・まばたき未登録も確認（`AvatarLibrary.Face(tex, true) == tex`）。
    2. **切れ・重なり・可読性の目視確認**：OK
       - `ai/assets/T-093/unity_player_normal.png`・`unity_player_rabbit.png`・`unity_player_hat.png` を撮影・目視確認。ウサ耳とニット帽の先は切れず（`clipped=False`）、上の紺の帯（`y=88`）や「ひとこと」にかぶらず、ウサ耳はポジション札・性別の丸の後ろへ回り札の文字がくっきり読める。
    3. **スタッフ・フロントの大きさ、会話・一覧の顔**：OK
       - スタッフ（`こーら`・ジャージ）：足元〜目 `203.54px`（+0.60%）、フロント（`ジョン`・スーツ）：足元〜目 `201.91px`（-0.21%）と選手と同等。
       - 会話の画面（`talkFace=true`）と一覧の顔（`Bust`）の撮影処理は未変更。
  - **後処理**：PlayMode を止め、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isPlaying=False`, `isDirty=False` を確認。
- Unity Console のエラー：0 件（新しい警告 0 件）
- CHANGES_NEXT.md：記載なし（指示どおり。選手のタブの新しい見た目がまだ APK に入っていないため）
- コミット：（途中コミット `352c563` へ撮影 3 枚と `ai/STATUS.md` を統合して T-093 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-088 クラブハウスのスタッフとフロントのタブを、フラットデザインにする（作業役）
- 変えたファイル：`Assets/Scripts/UI/ClubDialogView.Flat.cs`、`Assets/Scripts/UI/ClubDialogView.NewFront.cs`、`Assets/Scripts/UI/ClubDialogView.NewClubhouse.cs`、`Assets/Scripts/UI/ClubDialogView.cs`、`CHANGES_NEXT.md`、`ai/assets/T-088/unity_staff.png`、`ai/assets/T-088/unity_front.png`、`ai/assets/T-088/unity_front_market.png`、`ai/STATUS.md`、`ai/TASKS.md`（`ai/TASKS.md` は指示役の未コミット変更を混ぜないよう作業ツリーのみ更新）
- したこと：
  - **実装・旧クラブハウス専用コードの削除（コンパイル OK）**：
    - `ClubDialogView.Flat.cs`：`UsesFullScreenFlat` をクラブハウス全 4 タブ（`_kind == Kind.Clubhouse`）に広げ、スタッフ・フロント共通の左の面部品（`FlatStaffStand`・`DrawFlatStaffHeaderBlock`・`DrawFlatWorkSubTabs`・`DrawFlatWorkRows`・`DrawFlatPillButton`・`DrawFlatStaffListRow`）およびスタッフタブ（`DrawFlatStaff`・`DrawFlatStaffLeft`・`DrawFlatStaffList`・`DrawFlatStaffHeader`）を実装。
      - 面の色はスタッフ `#189A94`（帯 `#37B3AC`）、フロント `#5661D8`（帯 `#727CE6`）。一覧左の札も同じ色で、役職の略号・部署名を 1 行で表示。
      - 左の面は総合力の代わりに LV、試合数の代わりに在籍（`NcTenure`、候補時は「候補」）、姿は `AvatarPhotos.Stand`（`AvatarLibrary.OutfitOf` 準拠で現場スタッフはジャージ・フロントはスーツ、2D 設定時は 2D 立ち絵へフォールバック）、小タブは「しごと」「プロフィール」。
      - スタッフの「しごと」は役職＋`NcStaffTraits` の各行で箱を等分し、間に `#D5E1E8` の 2px 線。一覧は M/F 以外の 5 列（役職・名前・年齢・LV・年俸）で並べ替え可能、空き枠は「（空き）」で選択不可。
    - `ClubDialogView.NewFront.cs`：フロントタブのフラットデザイン（`DrawFlatFront`・`DrawFlatFrontList`・`DrawFlatFrontLeft`・`DrawFlatFrontConfirm`）を実装。箱の高さ 232、下に「交代する」(56, 1016, 300×54、黄色)・「解雇する」(372, 1016, 300×54、白に `#D2432F`)。候補一覧（「○○の候補」・「戻る」・「契約する」）および契約確認モーダル（「契約の確認」・角丸 40・線 `#22304A` 6px・「やめる」・「契約する」）もフラットデザインに統一し、部署最後の 1 人は解雇不可の判定と文言を維持。一覧は並べ替えなし、空き枠は「（空き）　タップで採用」。メイン画面詳細（`MainDetail.cs`）が使う `NcEffectRow`・`NcButton` 等は維持。
    - `ClubDialogView.NewClubhouse.cs`・`ClubDialogView.cs`：クラブハウスの 4 タブすべてがフラット化したため、クラブハウス専用だった古い分割枠・一覧・詳細・旧 v1 クラブハウス（`DrawClubhouseDialog`・`DrawPlayers`・`DrawTeamStaff`・`DrawFront`・`DrawRadar`・`DrawNcPlayerList`・`DrawNcStaffList`・`DrawNcSplitFrame` 等）を削除。`DrawMainDetail` およびスタジアム・練習場・試合後等が使う `Nc…` 部品はそのまま維持。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜4 の検証結果（Unity 6000.3.26f1 PlayMode 実機確認・撮影・目視照合）**：
    1. **見本照合・長文＆はみ出し確認**：OK
       - `ai/assets/T-088/unity_staff.png`（1920×1080・こーら MGR 選択・`役職 ▲`）と `ai/assets/T-088/unity_front.png`（1920×1080・そうた 営業選択・空き枠「（空き）　タップで採用」表示）で見本（`mihon_staff.png`・`mihon_front.png`）と同じ並び・色・はみ出しなしを確認。
    2. **フロントの採用・交代・解雇（確認画面・断る文）・空き枠から候補一覧＆戻る**：OK
       - `ai/assets/T-088/unity_front_market.png`（1920×1080・「営業の候補」・ユウト選択・「戻る」「契約する」・契約金表示）を確認。
       - 分離セッションで、最後の 1 人の解雇不可（`CanDismissFront=False`＋断る文）・2 人目の解雇成功・空き枠から市場遷移・`LeaveFrontMarket` での復帰・`CommitFrontContract` による採用／交代が前と同じに働くことを確認。
    3. **スタッフの空き枠と 0 人役職**：OK
       - 空き枠は選択不可。ドクター・コーチ空枠および全スタッフ空の状態でもエラーなし、5 列（役職・名前・年齢・LV・年俸）の並べ替えすべて正常。
    4. **メイン画面の詳細・スタジアム・試合後の見た目**：OK
       - PlayMode でスタジアム（`Kind.Stadium`, `UsesFullScreenFlat=False`）およびメイン画面の事業部詳細（`DrawMainDetail`、「施設のレベルアップを相談する」ボタン付き）を表示・撮影して前と同じ見た目であることを確認。試合後・練習場・月次報告等が使う `Nc…` も未変更。
  - **後処理**：検証用の一時ファイルを削除し、PlayMode 停止後に `Assets/Scenes/SampleScene.unity` を保存せず開き直して `isPlaying=False`, `isDirty=False` を確認。
- Unity Console のエラー：0 件（新しい警告 0 件）
- CHANGES_NEXT.md：
  - `- クラブハウスのスタッフとフロントのタブを、フラットな見た目に変更`
- コミット：（途中コミット `befa515` へ撮影 3 枚と `ai/STATUS.md` を統合して T-088 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-087 クラブハウスの選手のタブを、フラットデザインにする（作業役）
- 変えたファイル：`Assets/Scripts/UI/ClubDialogView.Flat.cs`、`Assets/Scripts/UI/ClubDialogView.cs`、`Assets/Scripts/UI/ClubDialogView.NewClubhouse.cs`、`CHANGES_NEXT.md`、`ai/assets/T-087/unity_player_fw.png`、`ai/assets/T-087/unity_player_gk.png`、`ai/assets/T-087/unity_player_profile.png`、`ai/STATUS.md`、`ai/TASKS.md`（`ai/TASKS.md` は指示役の未コミット変更を混ぜないよう作業ツリーのみ更新）
- したこと：
  - **実装・コンパイル OK**：
    - `ClubDialogView.Flat.cs`：`UsesFullScreenFlat` に `ClubPage.Players` を追加し、選手タブのフラットデザイン（`DrawFlatPlayers`・`DrawFlatPlayerLeft`・`DrawFlatPlayerList` および T-088／T-090 で再利用する共通部品 `DrawFlatStand`・`DrawFlatSpeechBubble`・`DrawFlatWrappedText`・`DrawFlatProfileRows`・`DrawFlatScrollbar`）を実装。
      - 左の面の色はポジション別（GK `#E5484D`/帯 `#EE6F73`・DF `#2E7BE6`/帯 `#4A91F2`・MF `#F2B21B`/帯 `#F7C54D`・FW `#35A853`/帯 `#52BE6E`）。一覧のポジション札は MF のみ文字 `#22304A`、ほかは白。
      - 名前・ポジションの札（GK は 1 語、ほかは `FW CF` 等）・性別の丸・タイプ／誕生日／年齢・全身の姿（`PortraitOf` で `AvatarPhotos.Stand(..., talkFace: false)` を取得し `(56, 268, 310×420)` に縦横比維持・下揃えで収める。2D 設定時は既存 2D 立ち絵へフォールバック）・ひとこと吹き出し（`flat_tail`・折返し自動縮小）・総合力・年俸・試合数・小タブ（「能力」「スキル」「プロフィール」。選手切替で維持し、クラブハウス開き直しで「能力」へ戻す）・中身の箱を実装。
      - 能力タブ：5 行（GK はディフェンスを「セービング」）、自クラブの最大値（GK のセービングは GK どうし、フィールドのディフェンスは非 GK どうし。0 除算なし）に対するゲージと `Display…` の値を表示。
      - スキルタブ：`AddNcSkillRows` と同じ 3 行を表示し、タップで `DetailTalkCatalog.Explain` をひとこと箱へ表示、箱タップで元に戻す。
      - プロフィールタブ：関係・趣味・好きな食べ物・苦手な食べ物・子どもを表示し、箱内スクロールと行タップ説明・箱タップ復帰を実装。
      - 右の一覧：見出し 6 列（並べ替え中の列は `#22304A` ＋ `▲▼`）、行（x 900・幅 964・高さ 116・角丸 58、選択行は x 868・幅 996・`#22304A`＋黄色 `flat_arrow`）、ポジション札 2 段（GK は 1 段）・性別の丸・名前・年齢・総合力・年俸・調子アイコン・スクロールバーを実装。
    - `ClubDialogView.NewClubhouse.cs`：`DrawNewClubhouse` で `ClubPage.Players` を `DrawFlatPlayers` へ振り分け、`UpdateNcScroll` と `NcThumbHeight` に一覧の矩形・トラック・行高さを渡せるオーバーロードを追加（既存のスタッフ・フロント・スタジアムの呼び出しは変更なし）。
    - `ClubDialogView.cs`：`Open` で小タブとスクロールを初期化する `ResetFlatPlayer()` を呼び、`PortraitOf` のキャッシュキーに 2D/3D モードを含めた。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜5 の検証結果（Unity 6000.3.26f1 PlayMode 実機確認・撮影・目視照合）**：
    1. **見本照合・長文＆最大桁**：OK
       - `ai/assets/T-087/unity_player_fw.png`（1920×1080・くじゃく FW/CF・`総合力 ▼`）で見本（`mihon_player.png`）と同じ並びを確認。長名（20 文字）・高能力値（5 桁）・3 人編成でもはみ出し・重なり・エラーなし。
    2. **4 ポジション色＆札・GK セービング・ウサ耳**：OK
       - `ai/assets/T-087/unity_player_gk.png`（くり GK・赤面・`GK` 札・`セービング` 表示・`ポジション ▲`）、`unity_player_fw.png`（緑面・`FW CF`、一覧に DF 青・FW 緑・MF 黄＋紺文字 `#22304A` を確認）、`unity_player_profile.png`（みのり DF/LSB・青面・ウサ耳 `ears_bunny` が `(56, 268, 310×420)` の枠内に収まり下揃え）。
    3. **一覧スクロール・並べ替え・行選択・小タブ・情報タップ・7 人未満**：OK
       - ドラッグ・ホイール・つまみドラッグ・6 列の並べ替え・行選択・スキル／プロフィール小タブ切替・行タップによる吹き出し説明表示（`unity_player_profile.png` で「友達 けい」タップ時の黄色強調と吹き出し説明を確認）・吹き出しタップでの復帰・3 人編成（7 人未満）での表示をすべて確認。
    4. **選手を続けて切り替えたときの 1 コマの時間（エディタ・PlayMode・全身 3D 写真撮影込み）**：
       - 7 人を連続切替した実測：**最長 1 コマ `319.38 ms`**（平均 `122.44 ms`）。
    5. **メイン画面のキャラの詳細**：OK（`DrawMainDetail` は既存の `DrawNcDetail` をそのまま使用し、見た目・動作とも未変更であることをコードおよび PlayMode 呼び出しで確認）。
  - **後処理**：PlayMode を停止し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isPlaying=False`, `isDirty=False` を確認。
- Unity Console のエラー：0 件（新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- クラブハウスの選手のタブを、全身の姿と能力のゲージが見えるフラットな見た目に変更`
- コミット：（途中コミット `360eb55` へ撮影 3 枚・最終記録を統合して T-087 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-086 クラブハウスをフラットデザインにする その1：新しい枠と、施設のタブ（作業役）
- 変えたファイル：`Assets/Scripts/Data/Facility.cs`、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/Scripts/UI/ClubDialogView.Flat.cs`（新規）、`Assets/Scripts/UI/ClubDialogView.FlatFacility.cs`（新規）、`Assets/Scripts/UI/ClubDialogView.cs`、`Assets/Scripts/UI/ClubDialogView.NewClubhouse.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Resources/Flat/`（5 枚＋meta）、`Assets/Resources/Facility/`（12 枚＋meta）、`CHANGES_NEXT.md`、`ai/assets/T-086/unity_facility_stadium.png`、`ai/assets/T-086/unity_facility_ground.png`、`ai/assets/T-086/unity_facility_wide.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装・素材配置・コンパイル OK**：
    - `Assets/Resources/Flat/`（`flat_slab.png`・`flat_slab_band.png`・`flat_bg_band.png`・`flat_arrow.png`・`flat_tail.png`）と `Assets/Resources/Facility/`（`fac_{stadium,ground,gym,clubhouse}_{1..3}.png`）の計 17 枚を配置し、全 17 枚に `alphaIsTransparency=true`・`mipmapEnabled=false`・`npotScale=None`・`maxTextureSize=2048`・Android `ASTC_6x6` 圧縮を設定。
    - `Facility.cs` に見た目の段階の決まり（スタジアム LV21・81、ほか LV10・25：`AppearanceStage`・`NextAppearanceLevel`）を集約し、`Main3DLoadTest.cs` から共通利用するように統一。
    - `ClubDialogView.Flat.cs`：フラットデザイン共通枠（上の帯・4 タブ・資金・✕、左の面と帯、右の地と帯、横長・縦長の余白埋め、`UsesFullScreenFlat`・`FlatScreenRect`）を実装。横長（2424×1080）・縦長（1440×1080）の確認で `GUIUtility.RotateAroundPivot` により ✕ マークが中心からずれる不具合を見つけたため、`prevMatrix` の右側からローカル中心回転行列を掛ける形に修正し、全解像度で丸の中央に描かれることを確認。
    - `ClubDialogView.FlatFacility.cs`：施設タブ（スタジアム・練習場・トレーニング室・クラブハウスの 4 施設、左の面・右上 4 行・右下「次のレベルにすると」窓・上限メッセージ・既存計算呼び出し）を実装。施設 LV を書き換えずに次の LV の効果を出す `FlatFacilityProbe` を用意。
    - `ClubDialogView.cs`・`ClubDialogView.NewClubhouse.cs`・`GameRunner.cs`：施設タブのみ新フラット枠で出し、他の 3 タブは既存枠のまま維持。`UsesFullScreenFlat` 中は `ActiveBounds` を画面全体にし、`GameRunner` で上の札・エンブレム・MENU・AUTO・日送り・デバッグを描画せず押せないようにした。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜4 の検証結果（Unity 6000.3.26f1 PlayMode 実機確認・撮影・目視照合）**：
    1. **見本照合・4 施設切替・最大桁**：OK
       - `ai/assets/T-086/unity_facility_stadium.png`（1920×1080・スタジアム選択）および `unity_facility_ground.png`（1920×1080・練習場選択）で見本（`mihon_facility.png`）と同じ並びを確認。トレーニング室・クラブハウスも実画面で切替・色・絵・効果・説明窓を確認。
       - 最大桁（資金 9999億9999万円・スタジアム LV199→200 で収容 99,525 → 100,000人・費用 1兆6億7876万円・段階 3「いちばん大きな姿です」）でもはみ出し・重なりなし（確認後元の値へ復元）。
    2. **計算・段階の一致＆上限文**：OK
       - 段階の決まり一致（`STAGE_OK=True`）：スタジアム 20→1, 21→2, 80→2, 81→3、成長施設 9→1, 10→2, 24→2, 25→3。
       - 4 施設で「次の LV の値」と実際に `Upgrade()` したあとの値が一致（確認後元に戻し）：
         - スタジアム LV24→25：`16,400` → `16,875人`（一致）
         - 練習場 LV14→15：`+13.0%` → `+16.0%`（一致）
         - トレーニング室 LV12→13：`+7.0%` → `+10.0%`（一致）
         - クラブハウス LV11→12：`LV6〜11` → `LV7〜12`（一致）
       - 上限文：クラブハウス LV12（上限 12）で「いまの上限です。リーグLVが上がると、もっと上げられます。」、スタジアム LV200（`Facility.StadiumMaxLevel`）で「これ以上は上がりません。」を確認（確認後元の値へ復元）。
    3. **横長（2424×1080）・縦長（1440×1080）**：OK
       - `ai/assets/T-086/unity_facility_wide.png`（2424×1080、`ActiveBounds=(-252, 0, 2424, 1080)`）で上の帯・左の帯色・右の地が左右端まで伸び、✕ マークも中央に収まり、端にメイン画面が見えないことを確認。
       - 縦長（1440×1080）でも上は帯色、下は左が面色・右が地色で埋まり、メイン画面が見えないことを確認。
    4. **タブ行き来・✕・選手タブ戻り・隠したボタン非反応**：OK
       - Facility(`flat=True`) → Players(`flat=False`) → Staff → Front → Close(`!IsOpen`) → Facility の遷移と、選手タブへ戻ったときの既存画面の見た目を目視確認。
       - 施設タブ中は `hideChrome = flatDialog` により MENU・AUTO・日送り・上の札・エンブレム・デバッグが描画・当たり判定ともに無効、`ActiveBounds` が画面全体のため外クリックでも閉じないことを確認。
  - **後処理**：PlayMode を停止し、GameView 解像度を 1920×1080 に戻し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isPlaying=False`, `isDirty=False` を確認。
- Unity Console のエラー：0 件（新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- クラブハウスに、施設のレベルと効果が見られる施設タブを追加`
- コミット：（途中コミット `da92575` へ ✕ マーク修正・撮影 3 枚・最終記録を統合して T-086 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-085 強化費の予算の画面の金額を、決めたあとの本当の額に合わせる（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameSession.Window.cs`、`Assets/Scripts/UI/ClubEventView.cs`、`CHANGES_NEXT.md`、`ai/assets/T-085/unity_budget_up.png`、`ai/assets/T-085/unity_budget_down.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装（コンパイル OK）**：
    - `GameSession.Window.cs`：配り直し後の資産・強化費を値を変えずに返す `public void ReinforcementAfter(int percent, out BigInteger coins, out BigInteger reinforcement)` を追加し、`AllocateReinforcement` もこの関数を使うように統一（0 未満や資産超の扱いを含めて既存と完全に同一）。`MakeBudget` の案内 1 行目の「資産の10%単位で」を「10%単位で」に修正（他箇所に同一文言なし）。
    - `ClubEventView.cs`：`DrawBudgetBody` で自前の掛け算をやめ、`session.ReinforcementAfter` の戻り値だけを表示するように変更。大きい箱を見出し「補強に使える強化費」・金額＝配り直し後の強化費・下の文「資産と強化費を合わせた額の N%」、左下「残る資産」＝配り直し後の資産、右下を増えるときは「今の強化費との差」＋「＋金額」、同じときは「今の強化費との差」＋「0円」、減るときは「資産へ戻す強化費」＋「金額」に変更。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜3 の検証結果（すべて OK・1 円まで完全一致）**：
    - `ReinforcementAfter` の予測値・`ContinueStory()` 実行後の実額・変更前の `AllocateReinforcement` の式の 3 者が全条件で 1 円まで一致（`ALL_MATCH=True`、`ReinforcementAfter` 呼び出しによる元値の変更なし）：
      - **A：強化費 0 円（資産 1,000,000,000 円・強化費 0 円）**
        - 0%：残る資産 `1,000,000,000`・強化費 `0`（右下：今の強化費との差 `0円`）
        - 50%：残る資産 `500,000,000`・強化費 `500,000,000`（右下：今の強化費との差 `＋500,000,000`）
        - 100%：残る資産 `0`・強化費 `1,000,000,000`（右下：今の強化費との差 `＋1,000,000,000`）
      - **B：強化費が残っている（資産 1,387,840,000 円・強化費 429,670,000 円）**
        - 0%：残る資産 `1,817,510,000`・強化費 `0`（右下：資産へ戻す強化費 `429,670,000`）
        - 50%：残る資産 `908,755,000`・強化費 `908,755,000`（右下：今の強化費との差 `＋479,085,000`）
        - 100%：残る資産 `0`・強化費 `1,817,510,000`（右下：今の強化費との差 `＋1,387,840,000`）
      - **C：強化費のほうが資産より多い（資産 300,000,000 円・強化費 700,000,000 円）**
        - 0%：残る資産 `1,000,000,000`・強化費 `0`（右下：資産へ戻す強化費 `700,000,000`）
        - 50%：残る資産 `500,000,000`・強化費 `500,000,000`（右下：資産へ戻す強化費 `200,000,000`）
        - 100%：残る資産 `0`・強化費 `1,000,000,000`（右下：今の強化費との差 `＋300,000,000`）
      - **参考（赤字エッジケース）**：D（資産 `-100,000,000`・強化費 `300,000,000`）および E（資産 `-300,000,000`・強化費 `100,000,000`）の 0%・50%・100% もすべて変更前と 1 円まで一致。
  - **実画面撮影・目視確認（1920×1080）**：
    - `ai/assets/T-085/unity_budget_up.png`（資産 13億8784万円・強化費 4億2967万円・50%）：見出し「補強に使える強化費」9億875万円・残る資産 9億875万円・今の強化費との差 ＋4億7908万円・下の文「資産と強化費を合わせた額の 50%」。はみ出し・重なりなし。
    - `ai/assets/T-085/unity_budget_down.png`（同条件・10%）：見出し「補強に使える強化費」1億8175万円・残る資産 16億3575万円・右下「資産へ戻す強化費」2億4791万円。はみ出し・重なりなし。
  - **後処理**：PlayMode を止め、開いているシーン（`Assets/Scenes/SampleScene.unity`）を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 強化費の予算の画面で、決めたあとの金額が正しく出るように修正`
- コミット：（途中コミット `b3708e6` へ撮影 2 枚・記録を統合して T-085 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-092 相手クラブが居残り練習のスキルを覚える割合を、12 分の 7 から 12 分の 4 に下げる（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameSession.ExtraPractice.cs`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装（コンパイル OK）**：
    - `Assets/Scripts/Core/GameSession.ExtraPractice.cs` の `RivalMonthlyLearnNumerator` を `7` → `4`（12 分の 4）に変更し、該当コメントも更新。日付とクラブ名のハッシュによる抽選方法・乱数系列・自クラブの仕様は未変更。
  - **完了条件 1〜3 の検証結果（`HeadlessSimulator`・各 30 シーズン・1,140 試合・3 種比較）**：
    - `seed=1001`：
      - スキルなし：優勝 **9 回**、589 勝 239 分 312 敗、勝率 **51.67%**、1 試合の得点 **1.428**（失点 0.882）
      - 12 分の 4：優勝 **6 回**（-3）、475 勝 251 分 414 敗、勝率 **41.67%**（-10.00 pt）、1 試合の得点 **1.132**（-0.296、失点 0.997）、1 年に覚えた人数：自クラブ **4.27 人/年**（計 128 人）、相手クラブ **3.87 人/クラブ/年**（計 2,207 人）
    - `seed=2002`：
      - スキルなし：優勝 **8 回**、492 勝 263 分 385 敗、勝率 **43.16%**、1 試合の得点 **1.259**（失点 1.038）
      - 12 分の 4：優勝 **9 回**（+1）、567 勝 249 分 324 敗、勝率 **49.74%**（+6.58 pt）、1 試合の得点 **1.481**（+0.222、失点 0.987）、1 年に覚えた人数：自クラブ **3.47 人/年**（計 104 人）、相手クラブ **3.88 人/クラブ/年**（計 2,210 人）
    - `seed=3003`：
      - スキルなし：優勝 **9 回**、642 勝 200 分 298 敗、勝率 **56.32%**、1 試合の得点 **1.646**（失点 0.859）
      - 12 分の 4：優勝 **10 回**（+1）、609 勝 236 分 295 敗、勝率 **53.42%**（-2.90 pt）、1 試合の得点 **1.561**（-0.085、失点 0.876）、1 年に覚えた人数：自クラブ **3.87 人/年**（計 116 人）、相手クラブ **3.88 人/クラブ/年**（計 2,209 人）
    - **3 種平均（計 90 シーズン・3,420 試合）**：
      - 優勝回数：スキルなし **8.67 回**（計 26 回） → 12 分の 4 **8.33 回**（計 25 回、差 -0.33 回）
      - 勝率：スキルなし **50.38%**（1,723/3,420） → 12 分の 4 **48.27%**（1,651/3,420、差 **-2.11 ポイント**）
      - 1 試合の得点：スキルなし **1.444** → 12 分の 4 **1.391**（差 -0.053）
      - 1 年に覚えた人数：自クラブ **3.87 人/年**（計 348 人）、相手クラブ **3.88 人/クラブ/年**（計 6,626 人） → 条件 2 の「年 3〜4 人」を満たし、自クラブとほぼ一致。
    - **完了条件 3 のお知らせ**：3 種の平均勝率の差が **-2.11 ポイント** で、2 ポイントよりわずかに大きくずれたため、指示どおり数字は直さずに報告します（種ごとのぶれは -10.00 / +6.58 / -2.90 pt と大きく、習得人数は自クラブ 3.87 人/年 vs 相手 3.88 人/クラブ/年、優勝回数も 8.67 vs 8.33 回とほぼ拮抗しています）。
  - **後処理**：PlayMode は未使用（`isPlaying=False`）、シーン未変更（`Assets/Scenes/SampleScene.unity isDirty=False`）。
- Unity Console のエラー：0 件（プロジェクト由来の新しい警告 0 件）
- CHANGES_NEXT.md：記載なし（T-083 がまだ APK に入っていないため、指示どおり未記載）
- コミット：（途中コミット `e60ff39` へ `ai/STATUS.md` を統合して T-092 の 1 コミットにまとめた）
- 気になったこと：
  - 残り 4 本（`seed=2002`・`3003` × 2 条件）を `EditorApplication.update` キューで起動した際、`Unity_RunCommand` の応答が 3 分タイムアウトしましたが、`Builds/agy-status.txt` に `UNITY RESTARTED` はなく、裏で 4 本とも完走（計 184.62 秒）していました。軽い `Unity_ReadConsole` で接続回復と全ログを確認しました。

---

## 2026-12-26 T-084 居残り練習を 5 回の続きものの劇で見せる（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`、`Assets/Scripts/UI/ITheaterStage.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`Assets/Scripts/Core/GameRunner.Theater.cs`、`CHANGES_NEXT.md`、`ai/assets/T-084/unity_practice_story_01.png`、`ai/assets/T-084/unity_practice_story_05.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装完了・コンパイル OK**：
    - `Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`：既存の先頭 69 本（65,497 文字）が `ai/assets/T-084/TheaterScripts.csv`（84 本・80,879 文字）の先頭と完全一致することを確認して置き換え（SHA256 一致：`DBFAC724257C1283E533AEF3AA4943AB9FF20853C5031049AAECC5120B5C29BE`）。
    - `ITheaterStage.cs`・`TheaterStage.cs`：`HasScript(string scriptId)` を追加（既存の `TryStart` の `scriptId` 直接再生と `Pick` の `!string.IsNullOrEmpty(s.Story)` 除外はそのまま活用）。
    - `GameRunner.Theater.cs`：`ExtraPracticeSeriesScriptId(int stat, int step)` を追加し、`StartExtraPracticeTheater` で `info.IsSeries` のときに `story_practice_{offense|defense|stamina}_{01..05}` を `ScriptId` 指定で再生するように変更。台本が見つからないときは `[Theater]` の警告を 1 回出して単体の台本へフォールバック（日は止めない）。2D 設定や再生不可時は警告を出さずに従来通り `false`。
    - `CHANGES_NEXT.md` に指定の 1 行を追記済み。
  - **完了条件 1〜6 の検証結果（すべて OK）**：
    - 台本合計 **84 本**、`GameSession.StoryEpisodeCount("story_practice_offense"/"defense"/"stamina") == 0`（注目の組と分離）、`HasScript("story_practice_offense_01") == True`・`HasScript("story_practice_offense_99") == False`。
    1. **15 本すべて通し再生・重なり・座り確認**：OK
       - `story_practice_offense_01`〜`05`：全 5 本完走（最小距離 `1.70m`〜`2.70m`、座り 3 本すべて `maxHeadY=365`、1 回目 recap 空・2〜5 回目 recap に名前展開確認）。
       - `story_practice_defense_01`〜`05`：全 5 本完走（最小距離 `1.70m`〜`2.70m`、座り 2 本すべて `maxHeadY=365`、1 回目 recap 空・2〜5 回目 recap に名前展開確認）。
       - `story_practice_stamina_01`〜`05`：全 5 本完走（最小距離 `1.70m`〜`2.70m`、座り 2 本すべて `maxHeadY=365`、1 回目 recap 空・2〜5 回目 recap に名前展開確認）。
    2. **攻撃・守備・スタミナの 1〜5 回目順＋単体はさみ＋5 回目習得 2 人分**：OK
       - 攻撃（`seed=1002`）：`S1 → T → S2 → S3 → T → S4 → S5`（全回同一 A・B・`HasScript=True`、5 回目締めで `PendingLearnedSkill` 2 人分確認）。
       - 守備（`seed=1001`）：`T → S1 → S2 → T → S3 → S4 → T → S5`（同上）。
       - スタミナ（`seed=1005`）：`S1 → T → S2 → T → S3 → S4 → T → S5`（同上）。
    3. **「前回：」の 1 行**：1 回目は空、2〜5 回目は `前回：...` が出て `{A}`・`{B}` が選手名に展開されることを確認。
    4. **5 回目締めの「スキルを覚えた！」2 人分**：上記 2 で 3 種とも 2 人分キューを確認（実画面表示は T-083 と共通経路）。
    5. **セーブ＆ロードと片方移籍**：OK
       - 2 回目終了後に `CaptureSave` → JSON 往復 → `RestoreSave` し、次の続きものが同一ペアで `step=3`（`story_practice_offense_03`）になることを確認。
       - 元のセッションで A をスカッド離脱させて日送りすると、次の続きもの組は `step=1`（`story_practice_offense_01`）から開始することを確認。
    6. **1 年（365 日）進行での非混入**：OK（`seed=2026` で続きもの 11 回・単体 7 回・日常 52 回、単体と日常の `TheaterStage.Pick` に `story_practice_*` 混入 **0 回**）。
  - **実画面撮影・目視確認（1920×1080・タイトル画面なし・倍速 ×1）**：
    - `ai/assets/T-084/unity_practice_story_01.png`：`story_practice_offense_01`（ベンチに座るこーひー＋右で笑顔のくじゃく「こーひー、少しだけ残って攻めの練習しない？」、顔くっきり・重なりなし）。
    - `ai/assets/T-084/unity_practice_story_05.png`：`story_practice_offense_05`（同じ 2 人で 5 回目「続けようって決めた日から、やっとだね」、顔くっきり・重なりなし）。
  - **後処理**：PlayMode を停止し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認済み。
- Unity Console のエラー：0 件（`[Theater]` 警告 0 件、プロジェクト由来の新しい警告 0 件）
- CHANGES_NEXT.md：
  - `- 居残り練習を5回続ける2人の、続きものの3Dの劇を追加`
- コミット：（途中コミット `cbb198d` へ撮影 2 枚と最終記録を統合して T-084 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-083 同じ 2 人が居残り練習を 5 回続けると、2 人ともポジションに合ったスキルを 1 つ覚える（作業役）
- 変えたファイル：`Assets/Scripts/Data/SkillCatalog.cs`、`Assets/Scripts/Core/GameSession.ExtraPractice.cs`、`Assets/Scripts/Core/GameSession.cs`、`Assets/Scripts/Core/GameSaveData.cs`、`Assets/Scripts/Core/HeadlessSimulator.cs`、`Assets/Scripts/UI/SkillTrainingView.cs`、`Assets/Scripts/UI/ClubDialogView.NewClubhouse.cs`、`Assets/Scripts/Core/GameRunner.cs`、`CHANGES_NEXT.md`、`ai/assets/T-083/unity_skill_learned.png`、`ai/assets/T-083/unity_detail_practice.png`、`ai/STATUS.md`、`ai/TASKS.md`
  - （範囲の補足：`GameSession.cs` は月初めの相手クラブ習得呼び出しと日送りの組チェックの 2 行、`GameSaveData.cs` はセーブ項目追加、`HeadlessSimulator.cs` はシミュレーターで「スキルを覚えた！」を出さないための `DismissLearnedSkill` 1 行のみ。いずれも指示の仕様を実現するための最小限の変更）
- したこと：
  - **実装（コンパイル OK・エラー 0 件・新しい警告 0 件）**：
    - `SkillCatalog.cs`：`ForPosition`（`PlayerTypes.csv` と `Skills.csv` からポジション別候補を動的に取得）・`HasSkill`・`FindEmptyLearnSlot`・`PickPracticeSkill`・`LearnPracticeSkill` を追加。自分のタイプ＋種類一致 → 同ポジション他タイプ＋種類一致 → 自分のタイプ残り → 同ポジション残りの順で、id と枠から決定論的に選出（乱数未使用）。攻撃練習の GK は DEF、守備練習の DEF なし MF/FW は DRI→PAS、スタミナ練習の LSH/RSH は運動量・その他非 GK は鉄人、「強心臓」「キャプテンシー」は除外。2・3 枠目の効果倍率は既存の `SlotScale`（1.0 倍）で通常 %。
    - `GameSession.ExtraPractice.cs`：練習中の組（1 組：`PlayerIdA`・`PlayerIdB`・`Stat`・`Count`）と順番カウンタ（続きもの・続きもの・単体の 3 回周期）、組み合わせに応じた種類と役 A・B の固定決定、不在時の単体振替、単体時の続きもの 2 人除外、5 回目の日の締めでの 2 人習得＆通知キュー（`PendingLearnedSkill` / `DismissLearnedSkill`）、離脱・ベテラン化・空き枠なしでの組解除、毎月 1 日の相手クラブ習得（12 分の 7・日付とクラブ名から決定論的）、進捗取得 `TryGetExtraPracticeProgress`、セーブ・ロード（古いセーブは組なし・通知なしで互換）を実装。`ExtraPracticeInfo` に `IsSeries`・`SeriesStep` も用意。
    - `SkillTrainingView.cs`・`GameRunner.cs`：`DrawLearnedSkill`（「スキルを覚えた！」看板、スキル名・通常 % 効果・説明文、居残り練習用のひとこと 3 パターン）を追加し、メイン画面に戻ったときに 2 人分続けて表示（フルオート・`HeadlessSimulator` では非表示）。
    - `ClubDialogView.NewClubhouse.cs`：`AddNcSkillRows` で練習中の 2 人の次の空き枠に `居残り練習中 N/5` を表示。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 実機検証・撮影・目視確認）**：
    1. **13 ポジション全 37 タイプ × 2 回習得テスト**：OK（候補外 **0**、重複 **0**、強心臓/キャプテンシー **0**）
       - CF: Striker(潜=決定力→ゴールへの嗅覚,鉄人) / PostPlayer(体の強さ→ポストプレー,鉄人) / Dribbler(突破力→キープ力,鉄人)
       - LW・RW: Dribbler(突破力→キープ力,鉄人) / Finisher(決定力→ワンタッチ,鉄人) / ChanceMaker(スルーパス→視野,鉄人)
       - LSH・RSH: Dribbler(突破力→キープ力,運動量) / ChanceMaker(スルーパス→視野,運動量) / HardWorker(献身→キープ力/視野,運動量)
       - AM: PlayMaker(ゲームメイク→視野,鉄人) / Shadow(二列目の一撃→飛び出し,鉄人) / Dribbler(キープ力→突破力,鉄人)
       - DM: BallHunter(読み→配球,鉄人) / Regista(配球→展開力,鉄人)
       - LSB・RSB・LWB・RWB: Stopper(カバーリング→対人守備,鉄人) / Dribbler(突破力→対人守備,鉄人) / Crosser(精度→カバーリング,鉄人)
       - CB: Stopper(カバーリング→対人守備,鉄人) / Libero(攻撃参加→カバーリング,鉄人)
       - GK: ShotStopper(ビッグセーブ→1対1,統率) / Sweeper(ロングフィード→コーチング,1対1) / Commander(統率→コーチング,ビッグセーブ)
    2. **異ポジション組み合わせの習得確認**：OK
       - GK＋FW 攻撃練習：`GK → ビッグセーブ(Defense)`、`FW → 決定力(Shoot)`
       - DF＋FW 守備練習：`DF → 対人守備(Defense)`、`FW → 体の強さ(Dribble)`
    3. **同じ 2 人で 5 回連続・単体 2:1・セーブ往復・途中移籍・古いセーブ**：OK
       - 進行順：`T#1 → S#1(step=1) → S#2(step=2) → T#2 → S#3(step=3) → S#4(step=4) → T#3 → S#5(step=5)`（単体で回数不変 `True`、単体から続きもの 2 人を除外 `True`、5 回目未満の習得 `0`、5 回目で 2 人とも習得し組解除 `True`）。
       - 3 回目終了後のセーブ→JSON 往復→復元で組・種類・回数 `3` が一致して 5 回目まで継続 `True`。途中移籍（A 離脱後の日送り）で止まらず組解除 `True`。古いセーブ読込 `True`。
    4. **シミュレーター 30 年比較（`HeadlessSimulator`・`seed=1001`・30 シーズン・1,140 試合）**：
       - **入れる前（2・3 枠目スキルなし対照群）**：リーグ優勝 **9 回**、589 勝 239 分 312 敗、勝率 **51.67%**、1 試合の得点 **1.428**（失点 0.882）
       - **入れた後（T-083）**：リーグ優勝 **7 回**（-2）、485 勝 236 分 419 敗、勝率 **42.54%**（**-9.13 ポイント**）、1 試合の得点 **1.250**（-0.178、失点 1.098）
       - **1 年に覚えた人数**：自クラブ **3.73 人/年**（30 年計 112 人）、相手クラブ平均 **6.03 人/クラブ/年**（30 年×19 クラブ計 3,437 人）
       - **お知らせ（勝率差 2 ポイント超）**：指示どおり数字は直さず報告します。相手クラブは 12 分の 7（実測 6.03 人/年）で増える一方、自クラブの居残り練習はウィンターブレイク・試合日・練習不在による単体振替などの影響で実測 3.73 人/年となり、相手クラブのほうが約 1.6 倍速くスキルが増えたため、勝率が -9.13 ポイント低下しました。
  - **実画面撮影・目視確認（1920×1080）**：
    - `ai/assets/T-083/unity_skill_learned.png`：「スキルを覚えた！」画面（くじゃく CF・スキル習得「ポストプレー」・通常 5% 効果・説明文・居残り練習用ひとこと）。
    - `ai/assets/T-083/unity_detail_practice.png`：選手詳細（えびふらい GK）の 2 枠目に「居残り練習中 3/5」、3 枠目に薄い「なし」が表示されていることを確認。
  - **後処理**：PlayMode を止め、開いているシーンを保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・新しい警告 0 件）
- CHANGES_NEXT.md：
  - `- 同じ2人で居残り練習を続けると、ポジションに合ったスキルを覚える機能を追加`
- コミット：（途中コミット `ef8e028` へ撮影 2 枚と最終記録を統合して T-083 の 1 コミットにまとめた）
- 気になったこと：
  - 上記 4 のとおり、30 年シミュレーターで自クラブの年間スキル習得数（3.73 人/年）より相手クラブ（6.03 人/クラブ/年）が多く、勝率が -9.13 ポイント下がっています（指示どおり数字は変更せず報告）。相手クラブの月次確率（現在 7/12）を 4/12〜5/12 程度へ下げるか、自クラブの居残り頻度・必要回数を調整するかご検討ください。

---

## 2026-12-26 T-082 3D の劇の台本を 20 本足す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`、`CHANGES_NEXT.md`、`ai/assets/T-082/unity_practice.png`、`ai/assets/T-082/unity_story_friend_01.png`、`ai/assets/T-082/unity_story_friend_04.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **CSV 置き換え・読み込み確認**：
    - 既存の `Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`（49 本・47,426 文字）が `ai/assets/T-082/TheaterScripts.csv`（69 本・65,497 文字）の先頭と完全一致することを確認したうえで置き換え（SHA256 一致：`95F922864B75B438893830CBA89BEC4CA25A86F24D99DAA078ABE92165B1CEB8`）。コードは未変更。
    - `AssetDatabase.Refresh()` 後、`TheaterDirector.LoadScripts()` で合計 **69 本**（追加 20 本すべて読み込み）、`[Theater]` 警告 0 件、`GameSession.HasStory(BestFriend)=True`・`StoryEpisodeCount("story_friend_a")=4`・`GameRunner.HasExtraPracticeTheater(0/1/2)=True` を確認。
    - `CHANGES_NEXT.md` に指定の 2 行を追記。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 実機検証・撮影・目視確認）**：
    1. **追加 20 本の通し再生・重なり・座り確認**：OK
       - 居残り練習 6 本（`daily_practice_offense_01/02`・`defense_01/02`・`stamina_01/02`）、親友になるまで 4 話（`story_friend_a_01`〜`04`）、日常 10 本（`daily_talk_05`〜`08`・`daily_assist_03/04`・`daily_rating_03/04`・`daily_loss_03/04`）の全 20 本を `TheaterDirector` で完走（すべて `IsFinished=True`）。
       - 2 人の最小水平距離は全 20 本で **`0.78m`〜`2.70m`**（重なりなし）。座る台本 12 本すべてで頭部の画面 Y 座標は `433`〜`599`（セリフ窓の上で顔が隠れない）。
    2. **居残り練習の 3D 劇開始（攻撃・守備・スタミナ）**：OK
       - PlayMode で 3 種とも `HasExtraPracticeTheater=True`、`TheaterStage.TryStart` で `daily_practice_offense_01`・`daily_practice_defense_02`・`daily_practice_stamina_02` が開始し、結果追記行（`攻撃／守備／スタミナが上がった！　親密度が上がった！`）が付くことを確認。
    3. **同性友達の注目の組 → `story_friend_a_01`〜`04` → 親友昇格＆昔の会話抑止**：OK
       - 同性ペア（こじか・ことね）を友達にすると注目の組（`Target=BestFriend`, `StoryId=story_friend_a`, `NextEpisode=1`）が選出され、66 日（3+21+21+21 日）で 1〜4 話が順に再生。
       - 1 話目は `recap=''`、2 話目 `前回：落ち込んだら声をかけ合おうと約束した。`、3 話目 `前回：落ち込むことねの隣を、こじかが黙って歩いた。`、4 話目 `前回：気まずさを、正直に話し合えた。` が出て、4 話後に `Friend → BestFriend` に昇格。別の同性友達ペア（親密度 70）では `HasStory(BestFriend)=True` により `PendingRelation=null` で昔の会話が出ないことを確認。
    4. **3D 設定で 1 年（365 日）進行**：OK
       - 3D 劇の再生：日常 **52 回**、居残り練習 **19 回**（攻撃 3・守備 10・スタミナ 6）、友達になる **33 回**、続きもの **21 回**（親友 13・恋人 5・夫婦 3）。
       - 昔の会話（`MiniEventDirector.Spotlight`）：**0 回**（居残り練習 0・日常 0・続きもの 0・関係イベント 0）。
  - **実画面撮影・目視確認（1920×1080・タイトル画面なし）**：
    - `ai/assets/T-082/unity_practice.png`：`daily_practice_offense_01`（ベンチに座ったえびふらい＋立って話すくり、顔くっきり・重なりなし）。
    - `ai/assets/T-082/unity_story_friend_01.png`：`story_friend_a_01`（ロッカールームで同性のくり・けい、顔くっきり・重なりなし）。
    - `ai/assets/T-082/unity_story_friend_04.png`：`story_friend_a_04`（ベンチにくり・けいが並んで座って笑顔で会話、顔が隠れず重なりなし）。
  - **後処理**：PlayMode を止め、開いているシーンを保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・`[Theater]` 警告 0 件・新しい警告 0 件）
- CHANGES_NEXT.md：
  - `- 親友になるまでの続きものの3Dの劇を4話追加`
  - `- 居残り練習と日常の3Dの劇を16本追加`
- コミット：（途中コミット `1ce680f` へ撮影 3 枚と記録を統合して T-082 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-081 昔の会話の画面をなくし、居残り練習・友達・日常も全部 3D の劇で見せる（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/UI/MiniEventDirector.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装（コンパイル OK・エラー 0 件・新しい警告 0 件）**：
    - `TheaterStage.cs`：`Pick` で合う台本を未視聴（`exactFresh`→`anyoneFresh`）と視聴済み（`exactStale`→`anyoneStale`）に分け、どちらかに未視聴があればそちらを優先し、合う台本がすべて「最近見た」に入っているときは null を返さず、`exactStale`→`anyoneStale` の優先順で `recent` の中でいちばん前に見たものを返すように変更（季節と続きものは未変更）。
    - `GameRunner.Theater.cs`：居残り練習を 3D 劇で始める `StartExtraPracticeTheater`（種類 `Daily`、きっかけ `Stat` 0＝「居残り攻撃」・1＝「居残り守備」・2＝「居残りスタミナ」、結果追記 `攻撃／守備／スタミナが上がった！　親密度が上がった！`）と、CSV に単体台本が 1 本以上あるか調べる `HasExtraPracticeTheater` を追加し、`UpdateTheater` で `MiniEventDirector` へ接続。
    - `MiniEventDirector.cs`：`PlayExtraPractice` で `TheaterExtraPractice` を先に試すように変更。3D 設定（`AvatarPhotos.WantsMain3D()`）で劇が始められないときは、台本待ちの例外（居残り練習の該当きっかけ台本が CSV にまだ無い間、および `HasStory` が false の目標＝親友）を除き、昔の会話（`MiniEventSpotlight`）へ落とさずに**何も出さずに進める**方式にした（日常・居残り練習は `_seen` に記録して日の締めで反映、友達になる・続きものは進行を反映して日が止まらないようにした）。2D 設定（`!AvatarPhotos.WantsMain3D()`）では従来の昔の会話をすべて維持。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 実機検証）**：
    1. `TheaterStage.Pick` の最古フォールバック（EditMode）：OK
       - 友達になる 6 本（すべて `recent` 済み）：先頭（最古）`relation_friend_03 → 01 → 05 → 02 → 06 → 04 → 03 → 01` の順で返り、2 回連続なし（`FriendOldestFirst=True, FriendConsec=False`）。
       - 日常（きっかけ「なし」5 本・すべて `recent` 済み）：最古から順に返り 2 回連続なし（`DailyOldestMatch=True, DailyConsec=False`）。
       - 段階一致（`exact`）が既読でも「誰でも」（`anyone`）に未読があれば未読が先（`FreshAnyoneFirst=True`）、両方既読なら段階一致が先（`BothStaleExactFirst=True`）。
    2. 居残り練習の劇・試し台本検証（PlayMode）：OK
       - 台本なし（現 CSV、`HasCsv=False`）：`PlayExtraPractice` で従来の昔の会話が開始（`EP3DNoScriptLegacy=True`）。
       - 試しの台本（`daily_practice_test_01`・`居残り攻撃`・メモリ上のみ、未コミット）を 1 本追加：`PlayExtraPractice` で 3D 劇が開始（`TheaterWithScript=True`）、結果追記 `'攻撃が上がった！　親密度が上がった！'`。劇の再生中・終了直後は未反映（`Applied=False`・親密度 `45→45`）、次の `AdvanceDay()` の日の締めで 1 回だけ反映（`Applied=True`・親密度 `45→50` (+5)・攻撃 `+2.00`・日付進行 `True`）。
       - 3D 設定で劇が開始できない場合（`Main3DHook.Theater = null` 模擬）：昔の会話を出さずに進行（`Daily3DFailNoLegacy=True`）。
    3. 3D 設定で 1 年（365 日）進行したときの昔の会話の回数と理由（PlayMode）：OK
       - 3D 劇の再生：日常 **52 回**、友達になる **49 回**、続きもの **7 回**、居残り練習 **0 回**（CSV に台本未投入のため）。
       - 昔の会話が出た回数：**居残り練習 1 回**（台本待ちの例外）・**親友になる 14 回**（台本待ちの例外）。**日常 0 回・友達になる 0 回・続きもの 0 回・その他 0 回**（台本待ちの例外以外は 0 回）。
    4. 2D 設定（`main_view_3d = 0`）での昔の会話（PlayMode）：OK
       - 居残り練習・日常・友達になる・続きもの最終話のすべてで従来の昔の会話が開始することを確認（`EP=True, Daily=True, Friend=True, StoryLast=True`）。確認後 `main_view_3d = 1` へ復元。
  - **後処理**：PlayMode を停止し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・新しい警告 0 件）
- CHANGES_NEXT.md：
  - `- 友達や日常のできごとで、昔の会話画面が出ないように変更`
- コミット：（途中コミット `5c280e6` へ最終記録を統合して T-081 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-080 続きものの劇で親友・恋人・夫婦になるようにし、昔の会話で進むのを止める（作業役）
- 変えたファイル：`Assets/Scripts/UI/ITheaterStage.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/MiniEventDirector.cs`、`Assets/Scripts/Core/GameSession.cs`、`CHANGES_NEXT.md`、`ai/assets/T-080/unity_story_bubble.png`、`ai/assets/T-080/unity_story_last.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装完了・コンパイル OK（エラー 0 件・新しい警告 0 件）**：
    - `ITheaterStage.cs`・`TheaterStage.cs`：`TheaterRequest.ScriptId` を追加し、台本 id 指定時は `Pick` の抽選と「最近見た 8 本」を通さずに該当台本を直接再生するように変更。
    - `GameRunner.Theater.cs`：`StartStoryTheater`（途中話は結果に「親密度が上がった！」、最終話は台本の文のみ、完了時の `FinishTheater` で `ViewStoryEpisode` を呼ぶ）、同日競合回避 `StoryDeferredToday`（試合の日・日常の劇・季節の劇・同日劇再生済みは翌日回し）、2D 設定など 3D 劇を始められないときの途中話自動進行 `AdvanceFallbackStoryEpisodes` を実装。
    - `GameRunner.cs`：メイン画面で `Session.ReadyStory()` の 1 人目の頭上に関係イベントと同じ吹き出しを表示（見るまで消えない、タップで `PlayReadyStory`）、`AttachSession` で同日劇記録を初期化。
    - `MiniEventDirector.cs`：`TryRelation` から `HasStory(next)` の目標を除外、`TheaterStory`・`DeferStoryToday`・`PlayReadyStory`（フルオート自動開始、2D フォールバック時の途中話自動進行＋最終話の `RelationEventCatalog` 会話＆完了時 `ViewStoryEpisode` 呼び出し）を実装。
    - `GameSession.cs`：古いセーブで `HasStory` 対象の `PendingRelation` が残っていた場合にクリアする処理を追加。
    - `CHANGES_NEXT.md` に指定の 1 行を追記。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 PlayMode 実機検証・撮影・目視照合）**：
    1. 恋章・夫婦章の全 10 話進行：OK
       - 恋章：`story_love_a_01`〜`05` が同じ A・B で順に再生（1 話目 recap 空、2 話目 `前回：鼻歌を聞かれて、少し仲良くなった。`、1 話目 note `親密度が上がった！`、5 話目 note 空）→ 5 話後に `Lover` になり、同じ A・B のまま夫婦章（`story_love_b` 1 話目）へ継続。
       - 夫婦章：`story_love_b_01`〜`05` が同じ A・B で順に再生（1 話目 `前回：告白が実り、恋人になった。`、1 話目 note `親密度が上がった！`、5 話目 note 空）→ 5 話後に `Married` を確認。
    2. 昔の会話の抑止：OK
       - `MiniEventDirector` で異性ペア（親密度 70）は `Lover` の昔の会話に出ず（`loverOfferedOld=False`）、同性ペア（親密度 70・台本なし）は `BestFriend` の昔の会話に出る（`bfOfferedOld=True`）ことを確認。
    3. 吹き出し残存・フルオート実フレーム完走・途中セーブ＆ロード：OK
       - 5 日経過しても `ReadyStory` が消えずに残ること、3 話目途中でセーブ→JSON 往復→復元して同じ組・同じ話から続くことを確認。
       - フルオート実フレーム（PlayMode）で `story_love_a_05` がタップなしに自動開始し、スキップせず最後まで流れて `ViewStoryEpisode` により `Friend → Lover` に昇格し、同じ 2 人（くり・えびふらい）のまま夫婦章 `story_love_b#1`（Target=`Married`）へ継続することを確認。
    4. 2D 設定フォールバック：OK
       - `main_view_3d = 0` で 1〜4 話が自動で進み、5 話目は `PlayReadyStory` で昔の会話が始まり、最終 beat で `Lover` に昇格して夫婦章へ進むことを確認。
  - **実画面撮影・目視確認（1920×1080・タイトル画面なし）**：
    - `ai/assets/T-080/unity_story_bubble.png`：平日の 3D メイン画面で、注目の組の 1 人目（くり）の頭上に恋の関係イベントと同じハートの吹き出しが表示されていることを目視確認。
    - `ai/assets/T-080/unity_story_last.png`：`story_love_a_05` の最終結果画面（「くりとえびふらいは恋人になった。」・追記行なし、タイトル画面なし、倍速 ×1）を目視確認。
  - **後処理**：PlayMode を停止し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・プロジェクト由来の新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 親友・恋人・夫婦になるまでを、続きものの3Dの劇で見せる機能を追加`
- コミット：（途中コミット `7fe091b` へ撮影 2 枚と最終記録を統合して T-080 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-079 続きものの劇の「注目の組」のしくみとセーブ（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameSession.Story.cs`、`Assets/Scripts/Core/GameSession.Story.cs.meta`、`Assets/Scripts/Core/GameSession.cs`、`Assets/Scripts/Core/GameSession.Save.cs`、`Assets/Scripts/Core/GameSaveData.cs`、`Assets/Scripts/Personnel/RelationshipService.cs`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装**：
    - `Assets/Scripts/Core/GameSession.Story.cs` を新設。
      - 定数を 1 か所に集約（`MaxLoveStories = 1`・`MaxFriendshipStories = 1`・`StoryFirstEpisodeDays = 3`・`StoryIntervalDays = 21`・`StoryMarriedIntervalDays = 60`・`StoryEpisodeAffinityGain = 6`）。
      - `Resources/Theater/TheaterScripts.csv` の `kind == "relation"` かつ `story`・`episode` が入っている行から物語カタログを読み込み、`HasStory(RelationStage)`・`TryGetNextStoryScript`・`StoryEpisodeCount` を実装（現 CSV では `Lover=True`, `Married=True`, `BestFriend=False`）。
      - 注目の組（`FeaturedStory`：選手 A・B の id、目標、物語 id、次の話、最後に見た日、見た話の思い出）を管理。空きがあれば毎月 1 日（`AdvanceDay` の `MonthlyUpdate` 後）と友達が新しくできた日（`CompleteRelationEvent`）、および途中終了による補充時に、親密度と相性（`RelationshipService.ExpectedMonthlyGain`）が高い組を決定論的に選出（乱数未使用、1 人が 2 組に入らない、2 人の役 A・B は id から一意に決めて固定）。
      - `CanViewStoryEpisode`・`ReadyStory`・`ViewStoryEpisode` を実装：1 話目は選ばれた 3 日後から、以降は恋・親友 21 日／夫婦 60 日後、最終話は `EventCandidates` にその 2 人と目標があるとき視聴可能。途中の話は親密度 +6 と思い出追加、最終話は `PromoteByEvent` で段階を進め、恋人成立時は同じ A・B のまま夫婦章（`story_love_b`）へ継続、親友・夫婦成立時は物語を終えて組を空ける。
      - クラブ離脱・段階後退・別れ・別の相手成立時は静かに終了して次を選出。`ResetFreeAgentCareer` の `Forget` 呼び出しでも `ForgetStory` で消去。
      - 画面を通さないシミュレーター（`SimulateRelationEvent`）では、注目の組は見られるようになった日に話を見たことにし、台本のある目標（`HasStory` が true）は注目の組だけで進むように変更。本編の吹き出し・劇・昔の会話は未変更。
    - `RelationshipService.cs`：読むだけの関数 `ExpectedMonthlyGain(Player a, Player b)` を追加。
    - `GameSaveData.cs`・`GameSession.Save.cs`：`RelationshipSave` と同じ所に `StorySlotSave` と `GameSaveFile.FeaturedStories` を追加し、セーブ／ロードを実装（古いセーブは組なしで開始）。
  - **完了条件 1〜3 の確認結果（Unity 6000.3.26f1 実機検証）**：
    1. **シミュレーター 5 年進行の比較（自クラブ所属同士の成立回数）**：OK
       - `seed=1001`（5 年・1824 日）：
         - 変更前：友達 59、親友 19、恋人 9、夫婦 6（最終時点 F=11, BF=6, L=1, M=2）
         - 変更後：友達 63、親友 17、恋人 6、夫婦 2（最終時点 F=11, BF=7, L=1, M=0）
       - `seed=2002`（5 年・1824 日）：
         - 変更前：友達 64、親友 24、恋人 12、夫婦 6（最終時点 F=7, BF=9, L=1, M=2）
         - 変更後：友達 65、親友 21、恋人 5、夫婦 3（最終時点 F=6, BF=9, L=1, M=2）
       - 台本のある目標（恋人・夫婦）は注目の組だけが進むため減少し、台本のまだ無い親友は従来どおり進行することを確認。
    2. **不変条件（重複なし・話数飛びなし・移籍後の残存なし）と進行詳細**：OK
       - 上記 2 シード計 10 年（3,648 日）の毎日検証で、1 人の重複 `0`、話数飛び `0`、クラブ外選手の残存 `0`。
       - 個別検証で、1 話目（3 日後）→ 2〜4 話（20 日目は不可、21 日目で可、各話で親密度 +6 と思い出追加）→ 5 話目（親密度 55 は不可、65 で可、恋人成立後に同じ A・B のまま `story_love_b` 1 話目へ継続）→ A のスカッド離脱後の日送りで組が即座に消えることを確認。
    3. **セーブ・ロードおよび古いセーブ互換**：OK
       - 2 話視聴済み（`NextEpisode=3`、`LastViewedDate=2026-08-27`、`Memories` 2 件）の状態で `CaptureSave` → JSON 往復 → `RestoreSave` し、A・B・Target・StoryId・NextEpisode・LastViewedDate・Memories の完全一致を確認。
       - `FeaturedStories = null` にした古いセーブを `RestoreSave` し、エラーなく組なし（`FeaturedStories.Count == 0`）で読み込めることを確認。
  - **後処理**：PlayMode 停止・`Assets/Scenes/SampleScene.unity` の `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・プロジェクト由来の新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：記載なし（見た目も動きも変わらないため、仕様どおり未記載）
- コミット：（直前の途中コミット `8f4b28b` へ `ai/STATUS.md` を統合して T-079 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-078 契約更新・強化費の予算・スタッフ交代の仮の画面を、木の看板の枠の画面にする（作業役）
- 変えたファイル：`Assets/Scripts/UI/ClubEventView.cs`、`CHANGES_NEXT.md`、`ai/assets/T-078/unity_renewal.png`、`ai/assets/T-078/unity_budget.png`、`ai/assets/T-078/unity_staff.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装（`ClubEventView.cs`）**：
    - 非パーティ画面（契約更新・強化費の予算・スタッフ交代・スタッフ採用・その他お知らせ）を、パーティ招待と同じ木の看板の枠の UI に置き換え（パーティ招待 `DrawPartyInvite` は未変更）。
    - 背景：`MatchBackdrop.FullScreen()` の範囲に `AvatarPhotos.MeetingRoomBackground()` を `ScaleAndCrop` で描き、黒 40% を重ねる形に変更（左右の水色帯なし）。
    - 枠：`(460, 180, 1000, 720)` クリーム・線 6・角丸 36、ステッチ `(476, 196, 968, 688)`、看板 `(700, 158, 520, 76)`（題字 38）、黄色 `PtButton`（「確認」「次へ」`(760, 790, 400, 72)`・「この予算で進める」`(710, 790, 500, 72)`）。
    - 契約更新（`ClubStoryKind.Renewal`）：1 行目を案内として `(520, 258, 880, 48)` に 26 で中央表示。その下に見出し（幅 250：「フロント・スタッフ」「スタッフの交代」「契約満了の選手」）＋中身の行を高さ 118・132 おき（y 326 から）で配置。`RenewalBody` の文は減らさず、2 文ある行は主文（27 太字）＋補足（22）の 2 段、長い行は高さ自動拡張（ボタン `y=790` にかからない上限 `y=774`）＋折り返し・文字縮小で収める。
    - 強化費の予算（`story.Budget`）：案内 2 行（26・22）、大きい箱 `(520, 344, 880, 250)` に「資産から強化費へ」・金額（54）・10 個の目盛り（`x=662` から `61` おき、`52×44`、直接タップで 10%〜100% 切替）・左右「−」「＋」（`84×72`、0%・100% で停止）・「資産の N%」、下に「残る資産」「強化費の合計」の 2 箱。金額計算と AUTO 進行は未変更。
    - スタッフ交代・採用・その他お知らせ：本文の各行を箱に分けて均等配置し、折り返し＋文字縮小でボタンにかからないように描画。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 PlayMode 実画面撮影・目視照合・操作検証）**：
    1. **各画面のレイアウト・はみ出し・ボタン重なり確認**：OK
       - 契約更新（満了なし：`ai/assets/T-078/unity_renewal.png`／満了 4 人＋ほか 2 人：確認撮影）：案内・3 見出し・主文＋補足とも枠内に収まり、ボタンとの重なりなし。
       - 強化費の予算（50%：`ai/assets/T-078/unity_budget.png`／0%・100%：確認撮影）：見本どおりの配置。0% で「−」、100% で「＋」が薄く表示され、文字はみ出し・重なりなし。
       - スタッフ交代（7 行：`ai/assets/T-078/unity_staff.png`）・スタッフ採用（4 行：確認撮影）：各行が箱に分かれて収まり、ボタンとの重なりなし。
    2. **横長画面（2424×1080）の背景確認**：OK
       - 2424×1080 で撮影・目視確認し、会議室背景＋黒 40% が左右端まで全面表示され、左右の水色帯なし（左端・右端の水色ピクセル数 `cyanL=0`, `cyanR=0`）。確認後 1920×1080 へ復元。
    3. **「＋」「−」・目盛りタップ・強化費反映・AUTO 動作**：OK
       - `ClubEventView.Draw` への実 IMGUI クリック検証で `50% → ＋(60%) → −(50%) → 目盛り3(30%) → 目盛り10(100%) → ＋@100%(100%で停止) → −@0%(0%で停止) → 目盛り7(70%)` の全操作を確認。
       - PlayMode で資産 10 億・強化費 0 円・40% 設定で AUTO を有効にし、止まらず自動で進行して `coins=600,000,000`・`reinforcement=400,000,000`・`story=null`・`phase=Advancing` へ移ることを確認。
    4. **残っている標準ボタン・暗い四角の画面の調査（デバッグメニュー除く）**：
       - `Assets/Scripts/UI/*.cs` を全検索した結果、通常プレイで表示される暗い四角＋標準灰色ボタン（`GUI.skin.button`）の仮画面は **`ClubDialogView.cs` の `Kind.Menu`（MENU ダイアログ：クラブ情報・施設ボタン・表示の設定 `DrawDisplaySettings`・データリセット確認 `DrawResetConfirm`）** のみ（`ClubDialogView.cs` 内に旧クラブハウス用のフォールバックコードもあるが、`UsesNewClubhouse` が有効な通常動作では使われない）。範囲外のため変更せず記録のみ。
  - **後処理**：`CHANGES_NEXT.md` に指定の 1 行を追記。PlayMode を終了し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・プロジェクト由来の新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 契約更新・強化費の予算・スタッフ交代の画面を、ほかの画面と同じ見た目に変更`
- コミット：（途中コミット `8d7bd6d` へ検証結果・撮影 3 枚・`CHANGES_NEXT.md`・`ai/STATUS.md` を統合して T-078 の 1 コミットにまとめた）
- 気になったこと：
  - 強化費の予算画面の金額表示は仕様どおり従来の式（`coins * percent / 100`、残る資産 `coins - amount`、強化費の合計 `reinforcement + amount`）を維持していますが、確定時の `GameSession.AllocateReinforcement` は以前から `(coins + reinforcement) * percent / 100` に再配分する計算になっているため、すでに強化費に使い残りがある状態では画面の予測値と確定後の移動額に差が出ます（既存仕様のまま未変更）。

---

## 2026-12-26 T-077 劇と会話のキャラにまばたきをさせ、イベントの親密度・コンディションを数字でなく「上がった／下がった」にする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/AdvExpressions.csv`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Adv/AdvPortraitStudio.cs`、`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/AvatarLibrary.cs`、`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/Core/GameSession.Seasonal.cs`、`Assets/Scripts/Core/GameSession.Negotiation.cs`、`Assets/Resources/Master/MeetingNotice.csv`、`Assets/Scripts/UI/MeetingRoomView.cs`、`CHANGES_NEXT.md`、`ai/assets/T-077/unity_blink_theater.png`、`ai/assets/T-077/unity_blink_talk.png`、`ai/assets/T-077/unity_result.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **しくみ 1（3D の劇のまばたき）**：
    - `AdvExpressions.csv`：`surprise`（驚き）・`tear`（涙）・`shout`（気合い）の `can_blink` を `1` に変更。
    - `AdvCharacter.cs`：間隔 2.0〜4.0 秒・閉じ時間 0.13 秒・約 20%（5 回に 1 回）で 2 回連続まばたき（間隔 0.12 秒）を実装。`SetExpressionIndex` で同表情指定時は数え直さず、表情変更時はまばたき途中だけ終わらせて残り時間を引き継ぎ、閉眼表情から開眼表情へ変わったとき残り時間が 1.5 秒超なら 0.6〜1.5 秒へ短縮。`CurrentExpression` の `_expIndex == -1` 境界チェックも修正。
    - `PoseForPhoto(bool mouthOpen, bool eyesClosed = false)` で「ふつう」の目だけを `eyes_closed` にした閉眼写真に対応。また PlayMode 検証中に、`SetExpression("normal")` が同表情スキップするようになった結果、2 人目以降の通常立ち絵（`mouthOpen=false, eyesClosed=false`）で直前の閉眼／口開きが残る不具合を発見し、`PoseForPhoto` で毎回 `RefreshFace()` を呼ぶように修正（`AdvFaceComposer` 側のキャッシュにより同一状態なら再描画ゼロ）。
  - **しくみ 2（会話の画面の写真のまばたき）**：
    - `IPortraitStudio`（`AvatarPhotos.cs`）と `AdvPortraitStudio.cs` の `Stand`・`StaffStand` に `bool eyesClosed = false` を追加。
    - `AvatarPhotos.Stand`（選手・スタッフとも `talkFace == true` 時）で 3 枚目として閉眼写真を撮り、`AvatarLibrary.RegisterBlinkFace` に登録（元の立ち絵が Destroy されたら `PruneTalkFaces` で一緒に破棄）。
    - `AvatarLibrary.Face(stand, talking)` で時刻 `Time.unscaledTime` と絵ごとのシードのみから決定論的に 2.0〜4.0 秒間隔・0.13 秒閉眼を返すように実装（話していても黙っていても返す、1 コマ内で同じ答え、2 人同時にならない、2D 絵・未登録時はそのまま返す）。
  - **しくみ 3（イベント結果の数字を「上がった／下がった」に変更）**：
    - `GameRunner.Theater.cs`：日常＝「親密度が上がった！　コンディションが上がった！」、季節＝「親密度が上がった！」。
    - `GameSession.Seasonal.cs`：`SeasonalResult` の末尾「（親密度 +N）」を削除。
    - 約束の不満：`MeetingNotice.csv`・`MeetingRoomView.cs` の `promise.2` と `GameSession.Negotiation.cs` を「コンディションが下がってしまいました。」に変更（`{down}` 差し込み辞書は維持）。ほかにイベント・劇・会議で親密度・コンディション・体力を数字で出している文が無いことも全検索で確認済み。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 PlayMode 実機検証・撮影・目視照合）**：
    1. **日常の劇 1 本のまばたき回数・間隔（`daily_talk_03`・`21.65s` 完走）＋撮影**：OK
       - 新規 `can_blink=1` の 3 表情（`surprise`・`tear`・`shout`）すべてでまばたき発生を確認。
       - 役者 A（くり）：**6 回**、発生時刻 `[1.70, 3.90, 6.65, 6.95, 10.60, 14.15]s`、間隔 **`[2.20, 2.75, 0.30（2連続）, 3.65, 3.55]s`**。
       - 役者 B（えびふらい）：開眼区間中に **3 回**、発生時刻 `[0.35, 2.90, 3.20]s`、間隔 **`[2.55, 0.30（2連続）]s`**（後半は笑顔＝閉眼表情）。
       - `ai/assets/T-077/unity_blink_theater.png`（1920×1080）：ベンチに座った 2 人のうち「えびふらい」が「ふつう」表情でまばたきして目を閉じている瞬間を撮影・目視確認。
    2. **会話画面 4 種（2 人の会話・会議室・ロッカールーム・試合後のインタビュー）でのまばたき・位置ズレ 0**：OK
       - 4 画面すべてが `AvatarPhotos.Stand(..., talkFace: true)`＋`AvatarLibrary.Face(tex, talking)` 経由で描画されることを確認。
       - 実時間 `6.36s`（901 コマ）の 2 人会話で、聞いている人 A（`talking=false`）が **2 回**、話している人 B（`talking=true`）が **3 回** まばたきし、**同時閉眼フレーム `0`**・同一フレーム内の返り値一致・2D 絵フォールバック（`Fallback2D=True`）を確認。
       - 開眼 vs 閉眼のピクセル比較（4 パターンすべてサイズ・非透明バウンズが 1 ピクセルまで完全一致、差分は目の領域のみ・体や髪のズレ 0 px）：
         - 通常選手（くり）：`811×999`、bounds `(133,4,571,922)` 完全一致、差分 `24,215 px`（目の箱 `x=225..594, y=479..616` のみ）
         - ウサ耳選手（みのり）：`811×1232`、bounds `(150,4,554,1206)` 完全一致、差分 `22,638 px`（目の箱 `x=233..590, y=475..611` のみ）
         - スーツスタッフ（こーら）：`811×999`、bounds `(142,2,585,952)` 完全一致、差分 `24,785 px`（目の箱 `x=214..610, y=479..616` のみ）
         - ジャージスタッフ（こーら）：`811×999`、bounds `(142,2,585,952)` 完全一致、差分 `24,785 px`（目の箱 `x=214..610, y=479..616` のみ）
       - `ai/assets/T-077/unity_blink_talk.png`（1920×1080）：左の「くり」がまばたきで目を閉じ、右のウサ耳「みのり」が話している瞬間を撮影・目視確認（ズレなし）。
    3. **会話画面が開くときの立ち絵生成 1 コマ最大時間（キャッシュ温め後の 5 ペア比較・エディタ計測）**：OK
       - 変更前相当（2 人×2 枚）：平均 **`86.88 ms`**、最大 **`191.37 ms`**
       - 変更後（2 人×3 枚）：平均 **`132.94 ms`**、最大 **`242.54 ms`**（差：平均 `+46.06 ms`、最大 `+51.17 ms`。1 人あたり約 +23 ms。エディタ計測のため実機の重さは端末で確認）
    4. **七夕の劇・日常の劇・約束の不満の結果文言（数字なし）＋撮影**：OK
       - 七夕の 3D 劇（`season_tanabata_01`）：`くりとえびふらいは天の川に願いごとをした。 / 親密度が上がった！`（数字なし）
       - 日常の 3D 劇（`daily_talk_03`・`ai/assets/T-077/unity_result.png`）：`くりとえびふらいは苦手なことも笑い合えた。 / 親密度が上がった！　コンディションが上がった！`（数字なし・目視確認済み）
       - 約束の不満：`PromiseBroken` 朝イベント実発火で `ニコが、出場機会の約束が守られていないと不満を漏らしています。 / コンディションが下がってしまいました。`（数字なし）、`MeetingNotice.csv` `promise.2` も `気持ちが落ちて、コンディションが下がってしまいました。`（数字・`{down}` なし）。
  - **後処理**：`CHANGES_NEXT.md` に指定の 2 行を追記。PlayMode を終了し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（PlayMode 終了・シーン開き直し後の最終 `Unity_ReadConsole` でエラー 0 件・新しい警告 0 件を確認）
- CHANGES_NEXT.md：
  - `- 3Dの劇と会話の画面で、キャラがまばたきするように修正`
  - `- イベントの結果を、数字ではなく「上がった」「下がった」の表示に変更`
- コミット：（直前の途中コミット `8478a87` へ `AdvCharacter.cs` の `PoseForPhoto` 修正・撮影 3 枚・`CHANGES_NEXT.md`・`ai/STATUS.md` を統合して T-077 の 1 コミットにまとめた）
- 気になったこと：なし

---

## 2026-12-26 T-076 3D のメイン画面で、フロントはスーツ、監督・コーチなどはジャージで歩くようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Resources/Load3D/char2_body.png`、`Assets/SoccerLife/Resources/Load3D/char2_body_suit.fbx`、`Assets/SoccerLife/Resources/Load3D/char2_body_suit.fbx.meta`、`Assets/SoccerLife/Resources/Load3D/char2_body_track.fbx`、`Assets/SoccerLife/Resources/Load3D/char2_body_track.fbx.meta`、`CHANGES_NEXT.md`、`ai/assets/T-076/unity_main.png`、`ai/assets/T-076/unity_suit.png`、`ai/assets/T-076/unity_track.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **素材配置**：`ai/assets/T-076/` の `char2_body_suit.fbx`（と `.meta`）・`char2_body_track.fbx`（と `.meta`）を `Assets/SoccerLife/Resources/Load3D/` へ配置（既存 `.meta` と GUID 重複 0 件）。`char2_body.png` を置き換え（`.meta` は維持）。
  - **実装（`Main3DLoadTest.cs`）**：
    - `FindStaffMember`・`ResolveMainOutfit` を追加し、`SpawnMainActor` で `snap.Id` からスタッフを引いて、フロント（`IsFrontOffice`）＝スーツ、チームスタッフ＝ジャージ、選手＝ユニフォームを判定。
    - `CreateChibiModel` に `MainBodyOutfit` と `personId`（既定値 `Uniform`・`null` で負荷テストに影響なし）を追加し、`body.bounds` による高さそろえの前に `ReplaceBodyMesh` で `sharedMesh` を差し替え、服側の `bones` 名の順でキャラの骨を名前引きして `bones`・`rootBone`・`localBounds` を再設定。
    - 材質の使い回しを実装：ユニフォーム 1 種（`_matBody`）、ジャージ 1 種（`_matTrackBody`、`AdvLook.TrackColorsFor` の色）、スーツは `(SuitColor, SuitShoeColor)` ごとに 1 種（`_matSuitBodies`・`_suitMatPalettes`、ネクタイはクラブ 1 色目）。`ApplyToon`・`ApplyClubColor` で全種を更新し、`_toonMats.Clear()` 後の再生成にも対応。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 PlayMode 実機検証・撮影・目視照合）**：
    1. メイン画面での服の割り当て（人数）：OK
       - 計 45 人：**フロント 12 人＝全員スーツ**（2,704 三角形）、**チームスタッフ 8 人＝全員ジャージ**（3,106 三角形）、**選手 25 人＝全員ユニフォーム**（1,990 三角形）、ミスマッチ `0`。
       - ユニーク材質数：ユニフォーム `1`、スーツ `4`（12 人で 4 パレットを使い回し）、ジャージ `1`（8 人で 1 材質を使い回し）。
    2. 立つ・歩くの見た目、足元・背の高さ、ジャージ肩：OK
       - `ai/assets/T-076/unity_main.png`（1920×1080・メイン画面）・`unity_suit.png`（茶スーツ＋黄ネクタイの歩行寄り）・`unity_track.png`（黄＋黒肩＋紺ズボン＋白靴のジャージ寄り）を撮影し目視確認。手足のねじれ・体の穴なし。ジャージの肩（黒）に下の黄色の点なし。
       - 体の高さ（`base2_body.bounds.size.y`）：選手 **`5.1300`** / スーツ **`5.1300`** / ジャージ **`5.1300`**（全 45 人で小数第 4 位まで完全一致）。
       - 足元オフセット（`bounds.min.y - root.position.y`）：選手 `[0.0000..0.1199]` / スーツ `[0.0000..0.1200]` / ジャージ `[0.0274..0.1195]`（立ち時 `0.0000`、歩行上下動 `0.1200` で一致）。
    3. 選手のユニフォーム・クラブ色切替：OK
       - 選手のユニフォームは従来どおり（黄色シャツ・黒パンツ・靴）。
       - クラブ切替（`Main3DHook.Site(15)`）で、スーツ本体色は維持（`sameSuit=True`）のままネクタイが `FBFF00 → D0006A` に変化し、ジャージ上着が `FBFF00 → D0006A`、肩が `000000 → 1E2A80`、ユニフォームが `FBFF00 → D0006A` へ変化することを確認。
    4. 前後の三角形の合計・SetPass・fps：
       - **変更前**：45 人キャラ全三角形 **`143,838`**（体 `89,550`）、`UnityStats.triangles`=`28,104`、`UnityStats.setPassCalls`=`314`、`UnityStats` fps=`91.5〜92.1`
       - **変更後**：45 人キャラ全三角形 **`161,334`**（体 `107,046`、+17,496＝スーツ12×714＋ジャージ8×1,116）、`UnityStats.triangles`=`28,104`、`UnityStats.setPassCalls`=`314`、`UnityStats` fps=`89.6`（参考：変更後 `Load3DCamera` 40 コマ平均描画時間 `2.677 ms` = `373.5 camFps`。エディタ計測のため実機の重さは端末で確認）。
  - **後処理**：`CHANGES_NEXT.md` に指定の 1 行を追記。PlayMode を終了し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（PlayMode 終了・シーン開き直し後の最終 `Unity_ReadConsole` でエラー 0 件・新しい警告 0 件を確認）
- CHANGES_NEXT.md：
  - `- メイン画面を歩くフロントのスーツ姿と、監督・コーチのジャージ姿を追加`
- コミット：（直前の途中コミット `7266c3e` へ撮影 3 枚・`CHANGES_NEXT.md`・`ai/STATUS.md` を統合して T-076 の 1 コミットにまとめた）
- 気になったこと：
  - `char2_body_suit.fbx` をごく近くから斜め上に見下ろすと（最初の寄り撮影で確認）、スーツの肩の合わせ目に中の白シャツがごく小さな白い点として覗く角度があります（メイン画面の距離 `unity_main.png` および通常の歩行寄り `unity_suit.png` では目立ちません）。指示役の素材そのままのため、メッシュは変更していません。

---

## 2026-12-26 T-075 試合前の「両チーム入場」を 3D にする（作業役）
- 変えたファイル：`Assets/Scripts/UI/IMatchScene3D.cs`、`Assets/Scripts/UI/MatchScreenView.Opening.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Match3D/SoccerPoseRig.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchSceneCast.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Match.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Motion.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchScene3D.cs`、`CHANGES_NEXT.md`、`ai/assets/T-075/unity_enter_walk.png`、`ai/assets/T-075/unity_enter_line.png`、`ai/assets/T-075/unity_enter_kickoff.png`、`ai/STATUS.md`、`ai/TASKS.md`
- したこと：
  - **実装完了・コンパイル確認済み（エラー 0 件・新しい警告 0 件）**：
    - `AdvCharacter.cs` に最小限の `EndExternalPose()` を追加し、`BeginExternalPose` のコメントを更新（既存の歩き・座り・ジェスチャー計算は未変更）。
    - `SoccerPoseRig.cs` に `Reset()`（腰位置と追加 4 本の骨 `foot.L`・`foot.R`・`hand.L`・`hand.R` を初期ローカル姿勢に戻し `EndExternalPose()` を呼ぶ）と、再 `Apply` 時の `BeginExternalPose()` し直しを追加。
    - `IMatchScene3D` に `RenderEntrance(Club home, Club away, LineupSlot[] homeFive, LineupSlot[] awayFive, float seconds)` を追加し、`MatchScene3D`・`MatchPitchStage`（`ShowEntrance`・`SeekEntrance`・`ActorCapacity` で 10 人以上保証）・`MatchSceneCast.LookOf` を実装。入場開始時に `_result = null; _round = -1;` で次の試合場面を初期化。
    - `MatchScreenView.Opening.cs` の `DrawEntrance` を 3D 対応（`PickEntranceFive` で各チーム前の選手 4 人＋GK 1 人を選出、`Wants3D()` かつ `RenderEntrance` が non-null なら 3D 描画、2D 設定または null なら従来の 2D 入場を描画）。
  - **PlayMode 実画面撮影（1920×1080・本物の `MatchScreenView.DrawOpening` 経由）完了・目視確認済み**：
    - `ai/assets/T-075/unity_enter_walk.png`（歩き途中 `t=15.25s`・「両チーム入場」テロップ付き）：左右から重なりなく歩き、テロップが顔にかからないことを確認。
    - `ai/assets/T-075/unity_enter_line.png`（横 1 列正面立ち `t=16.25s`・「両チーム入場」テロップ付き）：アヒル・ヴィレッジ（黄・左端 GK 赤）とコアラ・アスレチック（青・右端 GK 赤）の 10 人全員の顔・体・装飾が 16:9 に収まり、足元 y≈905・頭上 y≈500 付近で見本どおりであることを確認。
    - `ai/assets/T-075/unity_enter_kickoff.png`（キックオフ `t=17.20s`・スコアバグと時間タブ付き）：並んだままスコアバグ・時間タブ・SL SPORTS LIVE が出ることを確認。
  - **完了条件 ①〜⑤ すべて確認完了**：
    - ① 姿勢の往復・入場 → 最初の試合場面：OK（`Reset` のあと腰のずれ `0.00000`・足した骨 `0.0000` 度、歩きの太もも `15.25` 度、もう一度 `Apply` すると腰 `0.0033`・骨 `35.00` 度で最初と同じ。入場 → 最初の試合の場面も 10 人・いちばん近い 2 人の間 `0.540 m` で正常遷移）。
    - ② 10 人の髪型・装飾・服の色：OK（全員取得済み。ホーム `FBFF00`・アウェー `95001F`・GK `11C2FE`。近い色の入れ替えは働き、ふつうの色では入れ替わらない）。
    - ③ 2D 設定とスキップ：OK（PlayMode・`Main3DHook.MatchScene` ありの状態で、`match_view_3d=0` で `Wants3D()=False`・`match_view_3d=1` で `Wants3D()=True` を確認。`OpeningSkipTarget` も対戦カード `4.9`・スタメン `-1`・注目選手/入場/キックオフすべて `17.5` (`OpeningLength`) で試合開始へ遷移することを確認）。
    - ④ 入場中の 1 コマ最大時間（PlayMode・`MatchPitchStage`・10 人入場）：OK
      - 事前準備（`PrepareNextActor` 25 ステップ合計）：`19.2 ms`
      - 入場初回フレーム（`ShowEntrance` + `SeekEntrance(0)` + `TickAndRender`）：**`8.54 ms`**
      - 入場中 36 コマ（0.05s 刻み、`SeekEntrance` + `TickAndRender`）：平均 **`0.80 ms`**、最大 **`1.33 ms`**（大きな引っかかりなし。エディタ計測のため実機の重さは端末で確認）。
    - ⑤ 3D 劇の確認（歩く台本 1 本・座る台本 1 本・PlayMode）：OK
      - 歩く台本 `daily_talk_02`（ベンチ・13 ステップ）：全 13/13 ステップ完走（249 ticks）、歩行・立ち・退場の姿勢と表示を撮影して目視確認、従来と同じ。
      - 座る台本 `daily_talk_03`（ベンチ・17 ステップ）：全 17/17 ステップ完走（231 ticks）、2 人がベンチに座った状態を撮影して目視確認、姿勢・すそ・足元とも従来と同じ。
  - **後処理**：`CHANGES_NEXT.md` に指定の 1 行を追記。PlayMode を終了し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（PlayMode 終了・シーン開き直し後の最終 `Unity_ReadConsole` でエラー 0 件・新しい警告 0 件を確認）
- CHANGES_NEXT.md：
  - `- 試合前の両チーム入場に3Dの場面を追加`
- コミット：（直前の途中コミット `28128b6` を統合して T-075 の 1 コミットにまとめた）
- 気になったこと：なし（前回発生していた MCP の `NamedPipeTransport` タイムアウトは、今回の Unity 再起動後には解消し、すべてのコマンドが正常に応答しました）

---

## 2026-12-26 T-074 会話の画面の立ち絵を窓の上に上げ、試合後のインタビューを決めた構図に直す（作業役）
- 変えたファイル：`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/MiniEventSpotlight.cs`、`Assets/Scripts/UI/MatchScreenView.Locker.cs`、`Assets/Scripts/UI/MatchScreenView.PostShow.cs`、`Assets/Scripts/UI/MeetingRoomView.cs`、`Assets/Scripts/UI/SkillTrainingView.cs`、`Assets/Scripts/UI/SponsorOfferView.cs`、`Assets/Scripts/UI/SupportEventView.cs`、`Assets/Resources/MainScreen/interview_mic.png`、`Assets/Resources/MainScreen/interview_mic.png.meta`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-074/unity_locker_manager.png`、`ai/assets/T-074/unity_locker_captain.png`、`ai/assets/T-074/unity_interview.png`、`ai/assets/T-074/unity_interview_manager.png`、`ai/assets/T-074/unity_meeting.png`、`ai/assets/T-074/unity_training.png`、`ai/assets/T-074/unity_sponsor.png`、`ai/assets/T-074/unity_support.png`
- したこと：
  - **事前確認（既存の会話画面の窓隠れチェック）**：
    - 変更前の実画面（会議室 `T-072/unity_meeting.png`・スポンサー契約 `T-063/unity_sponsor.png`・施設提案 `T-063/unity_support.png`・スキル特訓 `T-065/unity_track.png`・ロッカールーム `T-063/unity_locker.png`）を確認。いずれも 2D 用の枠 `(29, 27, 965, 1188)`（および右側同高さ）を使っており、3D 立ち絵の体（胸元〜腰）がメッセージ窓と名前の札に隠れていたため、全 5 画面とも対象とした（`SupportEventView.CalloutCharacter` の小さい呼び出しは変更なし）。
  - **しくみ 1（会話の画面の立ち絵配置）**：
    - `AvatarPhotos.TalkStandRect(Rect sheet)` を新設（高さ 764・下端 936・幅 `764 × SheetWidth ÷ SheetHeight`、横中心は元の枠と同一）。`MiniEventSpotlight` の重複計算を `AvatarPhotos.TalkStandRect` 呼び出しへ統一。
    - 3D の写真のときだけ `AvatarPhotos.TalkStandRect` を使うよう変更：`MatchScreenView.Locker`（監督・キャプテン、キャプテンの右スライドインは維持、`AvatarPhotos.EnabledInMatch` 判定）、`MeetingRoomView.DrawFigure`、`SkillTrainingView`（`DrawProposal`・`DrawAwakening`）、`SponsorOfferView.Draw`、`SupportEventView.Draw`（大きい立ち絵のみ、`CalloutCharacter` は未変更）。
  - **しくみ 2（試合後のインタビュー構図・マイク配置）**：
    - `ai/assets/T-074/interview_mic.png` を `Assets/Resources/MainScreen/interview_mic.png` に配置し、インポート設定を `bg_interview.jpg` と同一（`maxTextureSize: 2048`・`enableMipMap: 1`・Android 設定一致）かつ `alphaIsTransparency: 1` に設定。
    - `MatchScreenView.PostShow.DrawInterview` で 3D 写真（`AvatarPhotos.EnabledInMatch && texture != null`）のとき、選手・監督の枠を `(1013 + 120*(1-alpha), 29, 1030, 1268)` にして `StandArea`・右からの入り・口パクを維持しつつ下端は画面端で自然に切れる形に変更。
    - マイクを `(198, 658, 1200, 1200)` に選手より手前・札と文字の板より奥で描画（頭の先が口の左下に来て顔にかからないことを実機確認したため位置の修正は不要）。
    - 名前と評価の札を `(64 - 120*(1-alpha), 744, 620, 170)` へ移し、左から入る動きに変更。題字・問い・答えの板は未変更。
  - **完了条件 1〜3 の確認結果（Unity 6000.3.26f1 PlayMode 1920×1080 実機撮影・目視照合）**：
    1. ロッカールーム（`unity_locker_manager.png`・`unity_locker_captain.png` および `LockerTeam` 確認撮影）：OK
       - 監督（スーツ）・キャプテン（ウサ耳 `みのり`・ユニフォーム）とも胸元〜腰が名前の札より上にくっきり見え、頭が左上の題字・試合情報にかからないことを確認。
       - `LockerTeam`（「おう！！」の文字）を撮影して確認し、2 人の間の胸の高さに収まりどちらの顔にもかからないため文字位置はそのまま維持。
    2. 試合後のインタビュー（`unity_interview.png`・`unity_interview_manager.png` およびウサ耳選手 `みのり` 確認撮影）：OK
       - 通常選手（`くり`）・ウサ耳選手（`みのり`）・監督（`こーら`）のすべてで、顔が文字の板や「次へ ▶」ボタン（`(1330, 984, 210, 68)`）に隠れず、マイクの頭が口の左下に来て顔にかからず、左の名前・評価の札とも重ならないことを確認。
    3. 2D の設定および他画面の確認（`unity_meeting.png`・`unity_training.png`・`unity_sponsor.png`・`unity_support.png` および潜在スキル目覚め・2D 設定確認撮影）：OK
       - `match_view_3d = 0`（2D 設定）でロッカールームとインタビューを撮影し、立ち絵・バストアップ・名前札が従来の位置に出ること（マイクなし）を確認（確認後 `1` に復元）。
       - 会議室・スキル特訓（提案および潜在スキルの目覚め）・スポンサー契約・施設提案のすべてで、胸元〜腰がメッセージ窓と名前札の上に出ることを確認。
  - **後処理**：`CHANGES_NEXT.md`（BOM あり・LF 維持）へ指定の 2 行を追記。PlayMode 終了後、`main_view_3d=1`, `match_view_3d=1` を確認し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・プロジェクト由来の新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- ロッカールームなどの会話で、体がメッセージの窓に隠れないように位置と大きさを調整`
  - `- 試合後のインタビューを、選手を大きく見せてマイクを向ける構図に変更`
- コミット：（直後に仮コミット `b5d119c` へスクリーンショット 8 枚・`CHANGES_NEXT.md`・`ai/STATUS.md`・`ai/TASKS.md` を統合して T-074 の 1 コミットにする）
- 気になったこと：なし

---

## 2026-12-26 T-073 3D の劇「友達になる」の台本を 5 本足す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-073/unity_friend_02.png`、`ai/assets/T-073/unity_friend_03.png`、`ai/assets/T-073/unity_friend_04.png`、`ai/assets/T-073/unity_friend_05.png`、`ai/assets/T-073/unity_friend_06.png`
- したこと：
  - **手順 1（CSV 比較・置き換え・再読み込み）**：
    - `Assets/SoccerLife/Resources/Theater/TheaterScripts.csv`（659 行・44 本・LF・BOM なし）と `ai/assets/T-073/TheaterScripts.csv`（736 行・49 本・LF・BOM なし）を比較し、先頭 659 行（44 本）が 1 文字も違わず完全一致（`prefixDiffCount=0`）することを確認したうえで置き換え（SHA-256 `B30EFA3B2F355FB9BCDBB7A0FE0C31C906A228E1AFBD685F5B29167018955936` 一致、`.meta`・コードは未変更）。
    - Unity で `AssetDatabase.ImportAsset(..., ForceUpdate)` を実行し、`TheaterDirector.LoadScripts()` の合計が **49 本**（`relation_friend_01`〜`06` の 6 本が `Kind=relation`, `Trigger=友達になる`, `Stage=知り合い` として読み込み済み）であることを確認。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 1 行を追記。
  - **手順 3（後処理）**：PlayMode 終了後、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
  - **完了条件 1〜2 の確認結果（Unity 6000.3.26f1 PlayMode 実機検証・目視照合）**：
    1. 5 本それぞれの通し再生・重なり・座り・撮影（1 回の実行で 1 本・1 枚ずつ、`TheaterStage.TryStart` 経由で実クラブ「アヒル・ヴィレッジ」の選手ペアで再生）：OK
       - `relation_friend_02`（食堂・15 ステップ・`unity_friend_02.png`）：A=`くり`(Female, `w08`) / B=`えびふらい`(Male, `m06`)。全 15 ステップ完走（`sawResult=True`, `4.83s`）、最小役者間距離 `1.440m`（重なりなし）。食堂の机の左右のいすに 2 人が座り、顔が髪で隠れないことを目視確認。
       - `relation_friend_03`（帰り道・夕方・15 ステップ・`unity_friend_03.png`）：A=`こーひー`(Male, `m06`) / B=`けい`(Female, `w07`)。全 15 ステップ完走（`sawResult=True`, `7.77s`）、最小役者間距離 `0.851m`（重なりなし）。夕方の帰り道で 2 人が並んで会話することを目視確認。
       - `relation_friend_04`（ロッカールーム・15 ステップ・`unity_friend_04.png`）：A=`みつき`(Female, `w09`) / B=`みのり`(Female, `w05`)。全 15 ステップ完走（`sawResult=True`, `8.62s`）、最小役者間距離 `0.750m`（重なりなし）。ロッカールームで 2 人が重ならず並んで話すことを目視確認。
       - `relation_friend_05`（公園・私服・16 ステップ・`unity_friend_05.png`）：A=`むぎちゃ`(Female, `w01`) / B=`さく`(Male, `u04`)。全 16 ステップ完走（`sawResult=True`, `7.67s`）、最小役者間距離 `0.780m`（重なりなし）。公園のベンチに私服の 2 人が並んで座り、顔が髪で隠れないことを目視確認。
       - `relation_friend_06`（ベンチ・16 ステップ・`unity_friend_06.png`）：A=`さくや`(Male, `m05`) / B=`はるな`(Female, `w01`)。全 16 ステップ完走（`sawResult=True`, `9.66s`）、最小役者間距離 `0.780m`（重なりなし）。練習場のベンチに 2 人が並んで座り、顔が髪で隠れないことを目視確認。
    2. `TheaterStage.Pick` 検証：OK
       - `recent` に `relation_friend_01` を入れて乱数 `0..4` で呼ぶと、`relation_friend_02`, `relation_friend_03`, `relation_friend_04`, `relation_friend_05`, `relation_friend_06` のすべてが選ばれ、`01` は選ばれないことを確認。
       - `recent` に `relation_friend_01`〜`06` の 6 本すべてを入れると `null`（今までの会話へフォールバック）が返ることを確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件、`[Theater]` の警告 0 件、プロジェクト由来の新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 選手が友達になる 3D の劇を 5 本追加`
- コミット：（直後に仮コミット `10b2b01` へスクリーンショット 5 枚・`ai/STATUS.md`・`ai/TASKS.md` を統合して T-073 の 1 コミットにする）
- 気になったこと：なし

---

## 2026-12-26 T-072 会話の画面の立ち絵：ウサ耳や帽子でキャラが小さくなるのをやめ、2 人の会話で体が窓に隠れないようにする（作業役）
- 変えたファイル：`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/MatchScreenView.Locker.cs`、`Assets/Scripts/UI/MatchScreenView.PostShow.cs`、`Assets/Scripts/UI/MeetingRoomView.cs`、`Assets/Scripts/UI/MiniEventSpotlight.cs`、`Assets/Scripts/UI/SkillTrainingView.cs`、`Assets/Scripts/UI/SponsorOfferView.cs`、`Assets/Scripts/UI/SupportEventView.cs`、`Assets/SoccerLife/Scripts/Adv/AdvPortraitStudio.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-072/unity_talk_left.png`、`ai/assets/T-072/unity_talk_both.png`、`ai/assets/T-072/unity_meeting.png`、`ai/assets/T-072/unity_interview.png`
- したこと：
  - **手順 1（パッチ適用・改行コードと BOM 維持・コンパイル）**：
    - `ai/assets/T-072/T-072.patch` を 9 ファイルへ適用し、改行コードと BOM を既存ファイルに合わせて維持（`AdvPortraitStudio.cs` は CRLF・BOM なし、`SponsorOfferView.cs` は LF・BOM あり、ほか 7 ファイルは LF・BOM なし）。
    - Unity で `AssetDatabase.Refresh` を実行し、エラー 0 件・新しい警告 0 件でコンパイル成功を確認。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **手順 3（後処理）**：PlayMode 終了後、`PlayerPrefs` の `main_view_3d=1` を確認し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
  - **完了条件 1〜6 の確認結果（Unity 6000.3.26f1 PlayMode 実機検証・目視照合・ピクセル計測）**：
    1. 2 人の会話での顔の大きさ比較（ウサ耳 vs 耳無し・`unity_talk_left.png`）：OK（差 3% 以内）
       - 所属選手の耳無し（`くり` / `hair=w08` / `acc=`）とウサ耳（`みのり` / `hair=w05` / `acc=ears_bunny`）で立ち絵を生成：`くり` `811×999`（`StandTall=1.0000`）、`みのり` `811×1232`（`StandTall=1.2332`）。帽子持ち（`けんた13`）も `811×1055`（`StandTall=1.0561`）でキャラ本体を縮めずに上へ伸びることを確認。
       - 実画面 `unity_talk_left.png`（1920×1080）上で左右の瞳中心間距離を計測：左（耳無し `くり`）**`151.48 px`**、右（ウサ耳 `みのり`）**`152.26 px`**、差 **`0.78 px`（`0.51%` ≤ 3%）**。単体 Stand テクスチャ（`811×999` vs `811×1232`）上でも瞳中心間距離 `208.67 px` vs `203.56 px`（差 `2.45%` ≤ 3%、変更前の縮小版 `talkFace=false` は `162.31 px` で差 `22.2%`）。
    2. 窓の上の胸元表示（左だけ話す・右が返事をする・結果の 3 場面・`unity_talk_left.png`・`unity_talk_both.png`）：OK
       - 左だけ話す（beat=0・`unity_talk_left.png`）・右が返事をする（beat=1・`unity_talk_both.png`）・結果（beat=2・確認用撮影）の 3 場面とも、メッセージ窓の上に 2 人とも黄色いシャツの胸元〜腰（ズボン上端）がしっかり見えることを確認。
       - 足元が見える場面（左だけ話すときの右の人、結果のときの両方の人）の見え方：足元下端が `y=936`（画面下端 1080 から 144px 上）にあり、3D の広場背景の上に靴底が見える。広場の段差や芝の上に靴が重なるとわずかに浮いて見える箇所はあるものの、立ち絵としての配置バランスは自然で見本どおり（大きく不自然には見えない）。
    3. 口パクと話すときの伸び縮み（ウサ耳含む）：OK
       - ウサ耳（`みのり`）の口閉じ vs 口開き（`AvatarLibrary.Face(stand, true)`）：どちらも `811×1232`（`StandTall=1.2332`）、非透明領域バウンズは `x=[150,703], y=[4,1209]` で完全一致、口以外の領域（上部 `y>559`・下部 `y<299`）のピクセル差はともに **`0 px`** でずれなし。耳無し（`くり`）も `811×999`・バウンズ `x=[133,703], y=[4,925]` で完全一致。
       - `TalkMotion.Apply(AvatarPhotos.StandArea(baseRect, tBunny), true)`：`StandArea` が足元 `yMax=936.00` と幅 `620.14` を保ったまま上へ広がり（`height=942.19`）、`TalkMotion.Apply` 後も `yMaxDiff=0.0000`, `cxDiff=0.0000` で足元・中央基準のまま伸び縮みし、絵のずれや大きさ変化なし。
    4. 会議室・試合後インタビュー・スポンサー契約（`unity_meeting.png`・`unity_interview.png`）：OK
       - 会議室（`unity_meeting.png`）：ウサ耳の選手（`みのり`）と耳無しの GM（スーツ）が同じ大きさで並び、横・縦のつぶれなし。ウサ耳の先は仕様どおり画面上端で自然に切れる。
       - 試合後のヒーローインタビュー（`unity_interview.png`）：ウサ耳の選手（`みのり`）が耳の無い選手と同じ大きさ・比率で表示され、横や縦につぶれないことを確認。
       - スポンサー契約（営業部 `そうた`・耳無し・確認用撮影）：従来と同じ大きさ・位置・見え方であることを目視確認。
    5. クラブハウスの選手詳細（ウサ耳）：OK
       - `AvatarPhotos.Stand(みのり, ..., talkFace=false)` が `811×999`（`StandTall=1.0000`）で枠内に収まることを確認。また実 `ClubDialogView.DrawMainDetail`（`みのり`）を撮影して目視確認し、前と同じように詳細パネルの枠内にきれいに収まることを確認。
    6. 設定を 2D にしたときの 2 人の会話：OK
       - `PlayerPrefs` `main_view_3d = 0` にすると `AvatarPhotos.Enabled == false` になり、`MiniEventSpotlight` で 2D の立ち絵が従来位置（`LeftCharacter`・`RightCharacter`）に出ることを撮影・目視確認（確認後 `main_view_3d = 1` に復元）。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・プロジェクト由来の新しい警告 0 件。Unity AI Assistant パッケージの Account API 警告 1 件および PlayMode 遷移時の MCP Handshake キャンセル警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 会話の画面で、ウサギ耳や帽子の選手だけ小さく見えるのを修正`
  - `- 2人の会話で、選手の体がメッセージの窓に隠れないように位置と大きさを調整`
- コミット：（直後に `67f10ed` へスクリーンショット 4 枚・`ai/STATUS.md`・`ai/TASKS.md` を統合して T-072 の 1 コミットにする）
- 気になったこと：
  - PlayMode 遷移直後に最初の計測コマンドを続けて送った際、ドメインリロードと重なり MCP 応答が 3 分タイムアウトしました（`Builds/agy-status.txt` に `UNITY RESTARTED` なし）。決まりどおり `Unity_ReadConsole` で疎通を確認してから続け、以降はすべて正常に完了しました。

---

## 2026-12-26 T-071 あごの下の穴をふさぎ、髪型 w09 のおでこをふさぐ余分な髪を取る（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/adv_uniform.fbx`、`Assets/SoccerLife/Resources/Adv/adv_w09.fbx`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-071/unity_chin.png`、`ai/assets/T-071/unity_w09.png`
- したこと：
  - **手順 1（FBX 2 ファイルの置き換え・再インポート確認）**：
    - `ai/assets/T-071/adv_uniform.fbx`・`adv_w09.fbx` を `Assets/SoccerLife/Resources/Adv/` に置き換え（`.meta` は一切変更せず維持。コード・シェーダー・髪の色・影・ほかの髪型は未変更、`T-071.patch` は未使用）。
    - Unity で `AssetDatabase.ImportAsset(..., ForceUpdate)` と `Refresh` を実行し、メッシュ更新を確認：
      - `adv_uniform.fbx`：`adv_body` が `verts=16,010 → 16,025`, `tris=24,255 → 24,268`（+13 三角形）、`bones=11`, `readable=True`。
      - `adv_w09.fbx`：`adv_hair` のみ `verts=12,676 → 13,565`, `tris=12,000 → 13,339`（`readable=True`）。`adv_body`（`14,054 / 20,000`, `bones=11`）・`adv_face`（`1,548 / 2,648`）・`adv_brow`（`123 / 171`）は変更なし。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **手順 3（後処理）**：PlayMode 終了後、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
  - **完了条件 1〜4 の確認結果（Unity 6000.3.26f1 PlayMode 実機検証・目視照合）**：
    1. 横っ飛びキーパーのあご下（髪型 4 種・`ai/assets/T-071/unity_chin.png`）：OK
       - `SoccerPoseRig`＋`gk_dive_l`（`t=0.55s`）の横っ飛びキーパーを足のほうから見上げて、髪型 4 種（`w09` 赤茶・`m03` 黒・`w05` 赤茶・`u04` 茶）を撮影・目視確認。いずれの髪型でもあごの下に髪の色のかけらや穴が一切出ず、足した所の色もまわりの肌とまったく同じ均一な肌色であることを確認。
    2. 立つ・歩く・横っ飛び・喜ぶのユニフォームの形・色・首元：OK
       - `AdvCharacter`（Stand 赤・Walk 黄）および `SoccerPoseRig`（`gk_dive_l` 紫・`celebrate` 黒赤）の 4 姿勢を撮影・目視確認。ユニフォームの体の形・色・袖のつながり・首元が前と同じであることを確認。
       - 立ちポーズの `BakeMesh` バウンズは `minY=-0.2933, maxY=0.2933, size=(0.6586, 0.5867, 1.0232)` で変更前（T-068）と小数点以下 4 桁まで完全一致。
    3. 髪型 w09 の見た目・切り口・眉（`ai/assets/T-071/unity_w09.png`）：OK
       - 髪の色 `#3B2A20` の実 `AdvPortraitStudio.StaffBust` スーツ写真（営業部「ゆな」想定）と、金髪の選手（`HairPresetColors[2]`・ユニフォーム正面）を撮影し、前髪の間からおでこが見えて `見本_髪.png` と同じ形であることを確認。
       - 正面（`normal` および眉を上げた `surprise` 表情）・ななめ左（+38°）・ななめ右（-38°）・上から（俯角 38°）を撮影・目視確認し、切り口に線の乱れ・すき間・髪の裏が見えないことと、左右の眉が正しく出ることを確認。
    4. w09 の装飾の位置（帽子・動物の耳・髪飾り・メガネ）：OK
       - 置き換え前後で `hat_cap`・`ears_cat`・`glasses_round` の `localPos`（`(0.0000, -0.0042, 0.0000)`）・`localRot`（`(0.00, 0.00, 0.00)`）・`worldBounds` が小数点以下 4 桁まで完全一致することを確認（`hat_cap`: `Center(-0.0976, 1.0341, 0.0986)`, `ears_cat`: `Center(-0.0478, 1.0143, 0.0108)`, `glasses_round`: `Center(0.0116, 0.6076, 0.2565)`）。
       - さらに `hat_beret`・`ears_bunny`・`ribbon`・`flower`・`star_pin` も同一基準で正常装着を確認し、`hat_cap`・`ears_cat`・`ribbon`・`glasses_round` の 4 種を描画目視して位置が前と同じであることを確認。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 試合で下から見たときに、選手のあごの下に髪の色のかけらが見えるのを修正`
  - `- ウェーブのロングの髪型で、前髪の下のおでこが髪でふさがって黒く見えるのを修正`
- コミット：（直後に `ee2273a` へスクリーンショット 2 枚・`ai/STATUS.md`・`ai/TASKS.md` を統合して T-071 の 1 コミットにする）
- 気になったこと：
  - `unity_w09.png` 撮影時の `Unity_RunCommand` で MCP 応答が 3 分タイムアウトしましたが、`Logs/traces.jsonl` 上では約 1 分 18 秒で正常完了し `unity_w09.png` も生成済みでした（`Builds/agy-status.txt` に `UNITY RESTARTED` なし）。決まりどおり `Unity_ReadConsole` で疎通回復を確認してから続きを進め、以降のコマンドは正常に完了しました。

---

## 2026-12-25 T-070 優勝の集合の場面のあとに「CHAMPIONS」画面を出す（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/Core/GameRunner.Champions.cs`（と `.meta`）、`Assets/Scripts/UI/ChampionsView.cs`（と `.meta`）、`Assets/Resources/Champions.meta`、`Assets/Resources/Champions/`（`champ_bg.png`・`champ_rays.png`・`champ_glow.png`・`champ_cup.png`・`champ_title.png`・`champ_band.png` と各 `.meta` 6 組）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-070/unity_league.png`、`ai/assets/T-070/unity_cup.png`、`ai/assets/T-070/unity_long.png`
- したこと：
  - **手順 1（パッチ適用・改行コード統一・素材配置・コンパイル）**：
    - `ai/assets/T-070/T-070.patch` を 4 ファイル（既存 2・新規 2）へクリーンに適用し、BOM なし・改行コードを仕様どおり統一（`GameRunner.cs` は CRLF、`GameRunner.Theater.cs`・`GameRunner.Champions.cs`・`ChampionsView.cs` は LF）。
    - `ai/assets/T-070/champ_*` の 6 組（12 ファイル）を `Assets/Resources/Champions/` に配置し、既存 `.meta` との GUID 重複 `0` 件を確認。
    - Unity で `AssetDatabase.Refresh` を実行し、`GameRunner.Champions.cs.meta`・`ChampionsView.cs.meta`・`Champions.meta` の生成とエラー 0 件・警告 0 件でのコンパイル成功を確認。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 1 行を追記。
  - **手順 3（後処理）**：PlayMode 終了後、解像度を 1920×1080・`main_view_3d=1` に戻し、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
  - **完了条件 1〜6 の確認結果（Unity 6000.3.26f1 PlayMode 実機検証・目視照合）**：
    1. デバッグメニュー「劇（3D）」の「優勝の場面（リーグ）」「（カップ）」からの遷移：OK
       - `DebugPlayAward(ClubTitle.League)` / `DebugPlayAward(ClubTitle.Cup)` とも集合の場面（`theater=True`）の開始時に `_championsCard` が用意され、集合の場面終了直後（`Update()` 実行前）の時点で `ChampionsCovers=True` になるため、間に試合リザルトやメイン画面が 1 コマも見えないことを確認。
       - 次の `Update()` で `_championsOpen=True`, `_championsAdvancesDay=False` として CHAMPIONS 画面が開き、閉じると元の画面（`phase=MonthReport`）へ戻り、日付は進まない（`2026-10-06 → 2026-10-06`）ことを確認。
    2. 本編の流れ（`Settlement` で `StartAward` を直接呼んで検証）：OK
       - 通しプレイではなく `phase=Settlement` で `StartAward` を直接呼び出して検証。
       - リーグ優勝（`ClubTitle.League`）：集合の場面 → CHAMPIONS 画面（`adv=True`）→ 閉じると日付が **1 日だけ** 進む（`2026-10-06 → 2026-10-07`）。
       - カップ優勝（`ClubTitle.Cup`・決勝第 1 戦 2-1・第 2 戦 1-2・PK 5-3）：`Kind="カップ　優勝"`, `Line1="1年目　決勝 合計 3 - 3（PK 5 - 3）"`, `Line2="対 FCカピバラ"` が正しく作られ、集合の場面 → CHAMPIONS 画面 → 閉じると日付が **1 日だけ** 進む（`2026-10-07 → 2026-10-08`）。
    3. タップ・AUTO・フルオート・ガード・裏への非貫通：OK
       - `t=0.20s`（0.35s 未満）のタップ：無視されて開いたまま（`open=True, t=0.209`）。集合の場面を閉じた直後のタップで飛ばない。
       - `t=0.50s`（出そろう前）のタップ：出そろった時刻へ進み開いたまま（`open=True, t=1.700`）。
       - `t=1.70s`（出そろった後）のタップ：閉じる（`open=False`）。
       - AUTO（`_autoPlay=true`）およびフルオート（`_fullAuto=true`）：どちらも `t=3.85s` で開いたまま（`True`）、`t=4.00s` で閉じる（`False`）。
       - 裏のメイン画面ボタンへの非貫通：`DrawGameGui()` は `ChampionsCovers` の間 `DrawChampions()` のみ実行して `DrawGameGuiCore()` を呼ばず return し、`DrawChampions()` 内で `current.isMouse` を `current.Use()` で全消費することを確認。
    4. 2D 設定・非優勝試合：OK
       - メイン画面の設定を 2D（`main_view_3d = 0`）にして `StartAward(ClubTitle.League)` を呼ぶと、集合の場面は出ず（`theater=False`）CHAMPIONS 画面だけが開き（`open=True, adv=True`）、閉じると日付が 1 日だけ進む（`2026-10-08 → 2026-10-09`）ことを確認（確認後 `main_view_3d = 1` に復元）。
       - 優勝していない試合（`ClubTitle.None`）では 3D・2D とも `StartAward` が `False` を返し、何も出ないことを確認。
    5. 16:9 と 20:9 の見た目・最長クラブ名・横長エンブレム 16・19・20 番：OK
       - 実 PlayMode で 16:9（1920×1080：`unity_league.png`・`unity_cup.png`・16:9 長名確認）と 20:9（2400×1080：`unity_long.png` およびエンブレム 19・20 番確認）を撮影して目視確認。
       - 最長クラブ名 `レッサーパンダ・ローヴァーズ`（14 文字）の `Fit` 算出幅：`name(38px)=575.2/576`, リーグ `l1(40px)=324.4`, `l2(40px)=463.2`, カップ最長 `l1(30px)=563.8`, `l2(34px)=550.7`, 帯 `kind(50px)=442.9/880`。はみ出し 0。
       - 横長エンブレム 16・19・20 番（キャンバス 1601×1202、描画枠幅 439.5px）とも実画像を目視し、クラブ名・成績と重ならないこと、16:9・20:9 とも左右の端まで背景と上下の帯があることを確認。
    6. 2 回連続表示の初期化・画面の fps：OK
       - リーグ優勝（`Line2="5勝 3分 1敗　勝点 18"`）の直後にカップ優勝（デバッグ・`Line2=""`）を連続表示し、前の回の文字が残らず空にリセットされることを確認。
       - 画面の fps（PlayMode 1920×1080・紙吹雪 90 枚＋後光回転＋IMGUI 全描画中、ウォームアップ 5 コマ＋実フレーム 40 コマ計測）：**`123.6 fps`**（平均 **`8.089 ms/f`**、最小 `6.798 ms/f`、最大 `9.588 ms/f`。エディタ計測のため実機の重さは端末で確認）。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件・新しい警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 優勝の集合の場面のあとに、クラブとカップを大きく見せる「CHAMPIONS」画面を追加`
- コミット：（直後に `5378b9b` へスクリーンショット 3 枚・`ai/STATUS.md`・`ai/TASKS.md` を統合して T-070 の 1 コミットにする）
- 気になったこと：
  - 横長エンブレム 20 番（`emblem_20` / BAKU DREAMS）では、クラブ名・成績との重なりやはみ出しは無いものの、右側の雲のふちと 1 行目（「10年目…」）の間が数 px ほど近く、またエンブレム下部の紺文字「BAKU DREAMS」は紺背景の上でやや沈んで見えます（エンブレム 16・19 番は十分な余白あり）。決まりどおりコード・素材は変更していません。

---

## 2026-12-25 T-069 優勝の場面：カップを両手で抱えたままにし、選手をスポットライトで照らす。髪を上げた子のおでこの濃い影も直す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvToon.shader`、`Assets/SoccerLife/Resources/Theater/TheaterBeam.shader`（と `.meta`）、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Theater/AwardScene.cs`、`Assets/SoccerLife/Scripts/Theater/StageBeams.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-069/unity_start.png`、`ai/assets/T-069/unity_cheer.png`、`ai/assets/T-069/unity_forehead.png`
- したこと：
  - **手順 1（パッチ適用・改行コード統一・コンパイル）**：
    - `ai/assets/T-069/T-069.patch` を 6 ファイル（既存 4・新規 2）へクリーンに適用し、BOM なし・改行コードを既存ファイルに統一（`AdvCharacter.cs`・`TheaterSet.cs` は CRLF、`SoccerLifeAdvToon.shader`・`AwardScene.cs` および新規の `TheaterBeam.shader`・`StageBeams.cs` は LF）。
    - Unity で `AssetDatabase.Refresh` を実行し、新規 2 ファイルの `.meta` 生成とエラー 0 件でのコンパイル成功を確認。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **手順 3（後処理）**：PlayMode 終了後、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False` を確認。
  - **完了条件 1〜7 の確認結果（Unity 6000.3.26f1 実機検証・目視照合）**：
    1. カップの位置・両手との追従・跳ね追従：OK
       - キャプテン（`けんた3` / `u04`）の `prop_trophy` が `hips` に付き、始まり（`unity_start.png`）で `trophyX=[1999.860, 2000.140]`, `trophyY=[0.470, 0.833]`, `trophyZ=[0.160, 0.354]`、`forearm.L=(1999.870, 0.752, 0.106)`, `forearm.R=(2000.130, 0.752, 0.106)` と両手の間に収まり、体や顔（`headY=0.840`）に埋まらないことを確認。
       - 喜び中（`unity_cheer.png`）にキャプテンもみんなと一緒に跳ねた際、`maxHipsDy=0.0899`, `maxTrophyDy=0.0899`, `maxRelYDrift=0.0000`, `maxHandDrift=0.0013` で始まりから終わりまでカップが両手から離れずに一緒に動くことを確認。
    2. 明るさ・スポットライト・文字・板のふち：OK
       - `unity_start.png`・`unity_cheer.png` を目視確認。選手・台・ボードが暖かい光（`lightColor=RGBA(1.000, 0.970, 0.900, 1.000)`）で明るく照らされ、背景と芝は夜のまま。
       - 光のすじは選手の顔を白くせず、「CHAMPIONS」の文字もくっきり読め、光の板の四角いふちも見えないことを確認。
       - ほかの夜の劇（`TheaterSet("七夕")`・夜）のライト色は `RGBA(0.620, 0.680, 0.950, 1.000)` のままで、`UseStageLights` が他劇に影響しないことも確認。
    3. 光の広がり・帽子／動物の耳のキャプテン：OK
       - 始まり（`unity_start.png`）では後ろ 5 本の光のすじがキャプテンへ集まり（角度 `[32.6, 16.9, -1.2, -17.6, -30.6]`）、喜び始めると（`unity_cheer.png`）外へ広がる（`[-13.5, -11.1, -1.3, 10.4, 15.7]`）ことを数値と目視で確認。
       - 帽子キャプテン（`れん1` / `hat_cap`）・動物の耳キャプテン（`ゆい3` / `ears_bear`）ともに装飾が外されず（`kept=True`）、カップと干渉せず自然な形であることを目視・ログ確認。
    4. タップ・AUTO・倍速・2 回連続での光の後始末：OK
       - 手動タップ：構築前タップ無視（`True`）、1 回目タップで喜び開始（`True`）、喜び後 0.5s タップで終了せず（`True`）、1.1s タップで終了（`True`）。
       - AUTO：2.3s で未喜び（`True`）、2.5s で喜び（`True`）、喜び後 6.4s で未終了（`True`）、6.6s で終了（`True`）。
       - 倍速：`TheaterStage.TickAward` で T-067 どおり `dt * (_fast ? 2f : 1f)` 動作を確認。
       - 2 回連続実行で 1 回目 `Dispose` 後の残存 `StageBeam`=`0`、2 回目生成数=`8`、2 回目 `Dispose` 後=`0` で前の回の光が残らないことを確認。
    5. おでこ（髪を上げた髪型 × 昼・夕方・夜、前髪あり・横顔・耳・首・スーツ・浴衣）：OK
       - `ai/assets/T-069/unity_forehead.png`（`u04`・`m05`・`m04`・`w07` × 昼・夕方・夜）を撮影し目視確認。全時間帯・全髪型でおでこに濃い影や色の境目が出ないことを確認。
       - 別撮影で前髪あり（`w05`・`m06`）、横顔（`u04` ±55° 昼・夜）、スーツ（昼・夜）、浴衣（男女・夜）を目視確認。横顔・耳・首の影と前髪ありの見え方は従来どおりで、スーツ・浴衣でもおでこがきれいに出ることを確認。
    6. 選手の写真（顔・立ち絵）と試合の 3D：OK
       - PlayMode で実 `AvatarPhotos.Studio`（`AdvPortraitStudio`）から `u04`・`m05` の顔（`Bust` 512×512）と立ち絵（`Stand` 高さ 512）を撮影し目視確認。おでこがきれいでほかに変わった所が無いことを確認。
       - PlayMode で `MatchPitchStage(11, 0, false)` の `"goal"` 場面（14 人全員を `u04`・`m05` に設定、`t=3.6s`）を撮影し目視確認。試合 3D でもおでこがきれいでほかに変わった所が無いことを確認。
    7. 場面の fps と 3 回くり返し前後のメモリ・メッシュ・材質数：OK（増え続けない）
       - 場面の fps（スポットライト広がり＋11 人跳ね＋テープ 84 本＋1920×1080 描画中、ウォームアップ 4 コマ＋計測 36 コマ）：**`590.4 fps`**（平均 `1.694 ms/f`、最大 `2.265 ms/f`。エディタ計測のため実機の重さは端末で確認）。
       - 3 回くり返し前後（ウォームアップ後、`UnloadUnusedAssets`＋`GC.Collect` 後）：
         - 開始前：メモリ **`872.41 MB`**（GC `890.09 MB`） / Mesh **`193`** / Material **`154`** / Texture2D `2,229`
         - 3 回後：メモリ **`873.71 MB`**（GC `887.05 MB`） / Mesh **`193`** / Material **`154`** / Texture2D `2,229`
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件、`[Adv]`・`[Theater]`・`[Match3D]` の警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 優勝の場面を、スポットライトで照らし、カップを胸の前に抱える形に変更`
  - `- 髪を上げた選手のおでこに濃い影が出るのを修正`
- コミット：（直後に `4664053` へスクリーンショット 3 枚と `ai/STATUS.md` を統合して T-069 の 1 コミットにする）
- 気になったこと：なし

---

## 2026-12-25 T-067 リーグ優勝とカップ優勝の場面を、3D で見せる（作業役）
- 変えたファイル：`Assets/Scripts/Competition/CupService.cs`、`Assets/Scripts/Core/GameRunner.Theater.cs`、`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/Core/GameSession.Title.cs`（と `.meta`）、`Assets/Scripts/UI/ITheaterStage.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Theater/AwardScene.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-067/unity_hold.png`、`ai/assets/T-067/unity_lift.png`、`ai/assets/T-067/unity_banner_cup.png`
- したこと：
  - **手順 1（パッチ適用・改行コード統一・コンパイル修正）**：
    - `ai/assets/T-067/T-067.patch` を 9 ファイル（既存 7・新規 2）へ適用し、BOM なし・改行コードを既存ファイルに統一（`CupService.cs`・`GameRunner.cs`・`TheaterSet.cs`・`AdvCharacter.cs` は CRLF、ほか 5 ファイルは LF）。Unity で新規 2 ファイルの `.meta` を生成。
    - 実 Unity コンパイル時に `AwardScene.cs(101,42): error CS0103: The name 'Gender' does not exist in the current context` が発生したため、`AwardScene.cs` の先頭に `using SoccerClub.Core;` を 1 行追加して解決（`enum Gender` は `SoccerClub.Core` 定義）。再コンパイル成功・エラー 0 件を確認。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 1 行を追記。
  - **手順 3（後処理）**：PlayMode 終了後、`Assets/Scenes/SampleScene.unity` を保存せず開き直して `isDirty=False`, `isPlaying=False`、`PlayerPrefs`（`main_view_3d=1`, `match_view_3d=1`, `theater_speed=(unset)`）を確認。
  - **完了条件 1〜7 の確認結果（Unity 6000.3.26f1 実機検証・目視照合）**：
    1. キャプテン一致・11 人の立ち位置と重なり：OK
       - `GameRunner.AwardPlayers` のキャプテン選出（先発で `Overall` 最大）がロッカールームの `MatchScreenView.PickCaptain` と同一ロジックであることを確認（実クラブ例：FCカピバラ＝このは OVR 236.1、アヒル・ヴィレッジ＝みのり）。
       - `unity_hold.png`・`unity_lift.png`・`unity_banner_cup.png` を 1 枚ずつ撮影して目視確認。11 人が台の上に立ち足が台に埋まったり浮いたりせず、前の列の頭で後ろの列の顔が隠れないことを確認。
    2. カップ・手の寄り確認・小物と跳ね追従：OK
       - **胸に持つ形（引き＋まん中の人の寄り）**：両手がカップの持ち手にぴったり添えられ破綻なし（`trophyX=[1999.860, 2000.140]`, `trophyY=[0.470, 0.833]`, `trophyZ=[0.160, 0.354]`、`forearm.L=(1999.870, 0.752, 0.106)`, `forearm.R=(2000.130, 0.752, 0.106)`）。
       - **掲げる軌跡と頭上停止（引き＋まん中の人の寄り）**：掲げ途中は `local(0, 0.05, 0.24) → (0, 0.17, 0.29) → (0, 0.44, 0.36) → (0, 0.74, 0.24) → (0, 0.95, 0.05) → (0, 0.99, 0.02)` と前へ膨らんで顔・頭を突き抜けずに頭上で停止（`head Y=0.840`, `trophyY=[1.405, 1.855]`, `forearm.L/R Y=0.807`）。T-068 の腕の上げ方変更後の寄り絵でも肩・袖の破綻はなく、2 頭身表現として見本（`優勝の見本.png` の下）と同様に両手は顔の横でバンザイ・カップは頭上に乗る形になっていることを確認（コード未変更）。
       - メダル・丸い板・賞状が体に埋まらず、跳ねたときに `hips`/`spine` に追従して一緒に動くことを確認（`plateMaxDy=0.089m`, `certMaxDy=0.089m`）。
    3. テープ・帯の文字：OK
       - 金と銀のテープ 84 本が降り続け、顔の前（`z > 0` かつ `|x| < 1.85`）を通る本数が `0` 本であることを数値および `unity_lift.png`・`unity_banner_cup.png` で目視確認。
       - PlayMode 実画面（1920×1080）で `unity_banner_cup.png` を撮影し、「カップ優勝！」とクラブ名および「▼」・右上「倍速 ×1」がきれいに出ることを確認。文字幅実測：`カップ優勝！` `488 px`、全クラブ最長名 `レッサーパンダ・ローヴァーズ`（14 文字）`539 px`、18 文字テスト名 `スーパーウルトラミラクルワンダフルFC` `702 px`（いずれも帯幅 1920 px 内に余裕で収まりはみ出さない）。
    4. タップ・AUTO・倍速・離す保護：OK
       - 手動タップ：構築前タップ無視（`True`）、1 回目タップで即掲げ（`True`）、掲げて 0.5s のタップで終わらない（`True`）、掲げて 1.1s のタップで終了（`True`）。
       - AUTO：2.3s で未掲げ（`True`）、2.5s で掲げ（`True`）、掲げて 6.4s で未終了（`True`）、6.6s で終了（`True`）。
       - 倍速：`TheaterStage.TickAward` で `dt * (_fast ? 2f : 1f)` が掛かり、PlayMode 実画面（`unity_banner_cup.png`）右上に「倍速 ×1」ボタンが表示されることを確認。
       - 始めたタップの「離す」保護：`TheaterStage.TryStartAward` で `_pressed = false` にリセットし、`MouseDown` 後の `MouseUp` のみ `OnTap()` を呼ぶことを確認。
    5. 本編の判定・日付進行・月末収支・スポンサー：OK
       - 実 `GameSession` で `TitleWonIn` を全ケース検証：リーグ途中=`None`、リーグ最終戦 1 位=`League`、リーグ最終戦 2 位=`None`、カップ準決勝（Round 4 Leg 2 勝ち）=`None`、カップ決勝 第 1 戦（Round 5 Leg 1 勝ち）=`None`、カップ決勝 第 2 戦勝ち=`Cup`（`Cup.Champion == PlayerClub`）、カップ決勝 第 2 戦負け=`None`。
       - `GameRunner` の `Settlement` 終了時に `StartAward` が `true` の場合は `FinishAdvancedDay()` を保留し、優勝場面終了時の `FinishTheater()` で 1 回だけ `FinishAdvancedDay()` を呼ぶため日付は 1 日だけ進み（実 `AdvanceDay` で +1 日確認）、同関数内の `TryCreateSponsorOffer`・`HasMonthReport`（実月末跨ぎで `True` 確認）・`OpenSponsorNotice` も従来どおり動作することを確認。
    6. 2D 設定：OK
       - `PlayerPrefs` `main_view_3d = 0` のとき `AvatarPhotos.WantsMain3D() == false` となり、`PlayAward` が `false` を返して優勝場面を出さずに従来どおり `FinishAdvancedDay()` へ進むことを確認（確認後 `main_view_3d = 1` に復元）。
    7. 構築 1 コマ時間・fps・5 回くり返しメモリとテクスチャ数：OK（増え続けない）
       - 始まりで 1 コマが止まる時間（最大コマ）：初回（リソース初回読み込み含む）コンストラクタ `90.0 ms`、12 コマ構築の最大 **`287.8 ms`**（step 0＝1 人目生成。全 12 コマ：`287.8, 127.8, 9.4, 40.2, 44.4, 54.1, 34.7, 3.1, 44.9, 2.5, 37.8, 19.7 ms`）。2 回目以降（キャッシュ後）の最大 **`2.7 ms`**（step 11＝テープ構築）。
       - 場面の fps（掲げてテープ 84 本＋全員跳ね＋1920×1080 描画中の最も重い状態、ウォームアップ 4 コマ＋計測 36 コマ）：平均 **`0.56 ms/f`（`1787.1 fps`）**・最大 `0.87 ms/f`（エディタ計測のため実機の重さは端末で確認）。
       - 5 回くり返し前後（`UnloadUnusedAssets`＋`GC.Collect` 後）：
         - 開始前：**`712.09 MB`** / Texture2D **`1,592`** / Material `142` / Mesh `151`
         - 5 回後：**`713.19 MB`** / Texture2D **`1,592`** / Material `142` / Mesh `151`
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件、`[Adv]`・`[Theater]` の警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- リーグ優勝とカップ優勝の表彰式を 3D で見せる場面を追加`
- コミット：（直後に `f871ca7` へスクリーンショット 3 枚・`ai/STATUS.md`・`ai/TASKS.md` を統合して 1 コミットにする）
- 気になったこと：
  - 指示役へ：`ai/assets/T-067/T-067.patch` の `AwardScene.cs` に `using SoccerClub.Core;` が抜けており、`Gender.Male` で CS0103 コンパイルエラーが出たため、先頭に 1 行追加して直しています。
  - カップを掲げた状態のまん中の人の寄り確認では、2 頭身キャラの頭が大きいため手（顔の横、`forearm.L/R Y=0.807`）と頭上のカップ（`trophyY=[1.405, 1.855]`）は頭 1 個分ほど離れていますが、見本（`優勝の見本.png` の下）と同じ配置であり、T-068 の腕の上げ方変更後も肩・袖の破綻はなく自然なバンザイ姿勢になっているためコードは変えていません。

---

## 2026-12-25 T-068 ユニフォームを、胴と袖がつながった 1 枚の布に作り直す。腕の上げ方も直す（作業役・残り確認完了）
- 変えたファイル：`ai/assets/T-068/unity_save.png`、`ai/STATUS.md`、`ai/TASKS.md`（コード・素材・`CHANGES_NEXT.md`・既存スクリーンショット 4 枚は途中コミット `f0fca0b` と同一。`unity_save.png` を加えて T-068 の 1 コミット `8c7cb41` に統合）
- したこと：
  - 指示役の注意（2026-12-25 21:15）の順に従い、残りの 4 項目をすべて完了。済んだ条件 1〜5 はやり直しなし。
  - **1. 手順 3（シーン開き直し・Console 確認）**：OK
    - 開始時および全確認終了後に `Assets/Scenes/SampleScene.unity` を保存せず開き直し、`isDirty=False`, `isPlaying=False`、`PlayerPrefs`（`main_view_3d=1`, `match_view_3d=1`, `theater_speed=(unset)`）を確認。
    - Console のエラー 0 件、`[Adv]`・`[Theater]`・`[Match3D]` の警告 0 件（Unity 標準の Account API 警告 1 件のみ）。
  - **2. 条件 7（`AdvPortraitStudio` の顔・立ち絵）**：OK
    - PlayMode で実 `AvatarPhotos.Studio`（`SoccerLife.Adv.AdvPortraitStudio`）から顔（`Bust("あおい", false, 11, false, 512)`・512×512）と立ち絵（`Stand("たくみ", true, 1, 1024, false)`・831×1024）を 1 枚ずつ撮影し目視確認。えりと肩に白っぽい跡や段差がなく、あご下・袖のつながりともきれいに出ることを確認。
  - **3. 条件 6（横っ飛びのセーブ `unity_save.png`・両クラブ色・足首と手首）**：OK
    - PlayMode で `MatchPitchStage(11, 0, false)` の `"save"` 場面（14 人・`t=3.367s`）を撮影し、`unity_match.png` は作り直さず `ai/assets/T-068/unity_save.png` として配置。ホーム（赤）・アウェイ（水色）・GK（黄）の 3 クラブ色が正しく分かれ、横っ飛びでボールを止める GK の姿勢が崩れないことを目視確認。
    - あわせて `gk_dive_l` クリップ（`t=0.60s`）の寄り画像でも、横っ飛び中の脇・袖・肩のつながりおよび手首・足首の向きが自然で破綻がないことを確認。
  - **4. 条件 8（試合 3D の fps：入れる前と後）**：OK
    - 入れる前（途中コミット時の実測：`goal` 場面 14 人・1920×1080・120 コマ × 3 回）：run 1 `1.494 ms/f`（`669.4 fps`）／run 2 `1.454 ms/f`（`687.8 fps`）／run 3 `1.730 ms/f`（`578.0 fps`）、平均 **`1.559 ms/f`（`641.3 fps`）**・中央値 **`669.4 fps`**。
    - 入れた後（PlayMode `MatchPitchStage(11, 0, false)` `"goal"` 場面 14 人・1920×1080・ウォームアップ 4 コマ＋計測 36 コマ＝計 40 コマ × 3 回）：
      - run 1：`2.442 ms/f`（`409.5 fps`、`total=87.92 ms`）
      - run 2：`1.266 ms/f`（`789.9 fps`、`total=45.58 ms`）
      - run 3：`0.839 ms/f`（`1192.1 fps`、`total=30.20 ms`）
      - 3 回平均（計 108 コマ）：**`1.516 ms/f`（`659.7 fps`）**・中央値 **`789.9 fps`**（変更前とほぼ同等。エディタ計測のため実機の重さは端末で確認）。
- Unity Console のエラー：0 件（最終 `Unity_ReadConsole` でエラー 0 件、`[Adv]`・`[Theater]`・`[Match3D]` の警告 0 件。環境由来の Account API 警告 1 件のみ）
- CHANGES_NEXT.md：コミット `8c7cb41` にて指定の 2 行を追記済み
  - `- ユニフォームの形を、腕を上げても肩と袖が離れて見えないように変更`
  - `- 手を振る動きを、手のひらを前に向けてひじから先を振る形に変更`
- コミット：`8c7cb41`（`T-068 ユニフォームを、胴と袖がつながった 1 枚の布に作り直す。腕の上げ方も直す`、`f0fca0b` に `ai/assets/T-068/unity_save.png` を加えて 1 コミットに統合）
- 気になったこと：なし

---

## 2026-12-25 T-068 ユニフォームを、胴と袖がつながった 1 枚の布に作り直す。腕の上げ方も直す（作業役・Unity MCP 未接続のため中断）
- 変えたファイル：`ai/STATUS.md`、`ai/TASKS.md`（コード・素材・`CHANGES_NEXT.md`・スクリーンショットは途中コミット `f0fca0b` から変更なし）
- したこと：
  - T-068 の残り 4 項目（手順 3・条件 7・条件 6・条件 8）に着手しようとしたが、今回の Antigravity セッションに `unity-mcp` のツールが 1 つも登録されておらず（`Unity_ReadConsole`・`Unity_RunCommand` 等が 0 件、`mcp/unity-mcp` フォルダも空、`EnableMCPTools: true` のサブエージェントでも 0 件）、Unity エディタ上の確認・撮影・シーン開き直しを実行できなかった。
  - `ai/RULES.md` に従い Unity の終了操作は行わず、状態を `未着手（続きから）` に戻して停止した。
  - **済んだ条件**：途中コミット `f0fca0b` および前回の記録と同一（変更なし）。
  - **残りの条件（次の回で Unity MCP 接続後に確認すること）**：指示役の注意（2026-12-25 21:15）の順番どおり以下 4 点を実施。
    1. 手順 3：開いているシーンを開き直して変更の印を消し（保存しない）、Console を確認。
    2. 条件 7：`AdvPortraitStudio` の写真（顔と立ち絵を 1 枚ずつ）を確認。
    3. 条件 6：横っ飛びのセーブを 1 枚撮影し、`unity_match.png` は作り直さず `ai/assets/T-068/unity_save.png` として配置。両クラブ色・足首・手首の動きを最終確認。
    4. 条件 8：試合 3D の変更後 fps を 1 回 40 コマまで × 3 回に分けて計測（数字は `string.Format` で文字列化してログ出力。2 回続けて返事が来なければ計測はやめ、「測れなかった」と書いて確認待ちにする）。
- Unity Console のエラー：確かめられなかった（今回のセッションで `unity-mcp` ツールが 0 件のため `Unity_ReadConsole` 等を呼び出せなかった）
- CHANGES_NEXT.md：途中コミット `f0fca0b` にて指定の 2 行を追記済み（今回追加変更なし）
- コミット：`f0fca0b`（途中コミットのまま維持。今回コード・素材の変更なし）
- 気になったこと：
  - **セッション起動時の Unity MCP ツール未登録**：`Logs/traces.jsonl` を確認したところ、`2026-12-25 21:13:21`（`12:13:21Z`）に `Client connected: NamedPipe-4`、`21:13:44` に `MCP client info: antigravity-client vv1.0.0`、`21:13:48` に `Sent handshake (unity-mcp protocol v2.0, tools=8)` および `Connection auto-approved: previously accepted by user` が記録されていますが、その後の MCP 通信はなく、Antigravity 側のツール一覧には `unity-mcp` のツールが 0 件の状態でセッションが開始されていました。`Client connected` からハンドシェイク完了まで約 27 秒（`START` の `21:12:46` から約 62 秒）かかっており、クライアント側の MCP 起動時タイムアウトでツール一覧取得前に打ち切られた可能性があります。

---

## 2026-12-25 T-068 ユニフォームを、胴と袖がつながった 1 枚の布に作り直す。腕の上げ方も直す（作業役・続きの確認中断）
- 変えたファイル：`ai/STATUS.md`、`ai/TASKS.md`（コード・素材・`CHANGES_NEXT.md`・スクリーンショットは途中コミット `f0fca0b` から変更なし）
- したこと：
  - T-068 の残りの条件（条件 8 の変更後 fps・条件 6 のセーブ差し替え・条件 7 の `AdvPortraitStudio` 確認・手順 3 の後処理）の確認に着手。
  - 開始直後の `Unity_GetConsoleLogs` が 3 分タイムアウトしたため、`ai/RULES.md` に従い 5 分待機後に `Builds/agy-status.txt` を確認（`UNITY RESTARTED` なし）。その後 `Unity_ReadConsole` で疎通回復し、エラー 0 件（環境由来の Account API 警告 1 件のみ）を確認。
  - 条件 8（変更後の試合 3D fps 計測：14 人 `adv_body_soccer` `verts=16,010, tris=24,255`・1920×1080 RenderTexture・120 フレーム × 3 回）の 1 回目実行は成功したが、`result.Log` の書式指定子 `{2:F3}` が展開されず数値が出力されなかったため、`string.Format` へ直して 2 回目を実行したところ 3 分タイムアウトが発生。直後の `Unity_ReadConsole` も 3 分タイムアウトし、`Builds/agy-status.txt` にも `UNITY RESTARTED` は記録されなかった。
  - 開始から約 20 分が経過し 22 分リミットが近いため、`ai/RULES.md` に従い Unity の終了操作は行わず、状態を `未着手（続きから）` に戻して停止。
  - **済んだ条件**：途中コミット `f0fca0b` の記録と同一（条件 1〜5 完了、条件 6・7・8 は一部完了。今回追加で、変更後の試合 3D が新ユニフォームのメッシュ `adv_body_soccer` `verts=16,010, tris=24,255` 14 人構成で 120×3 フレーム完走しエラーが出ないことまで確認）。
  - **残りの条件（次の回で確認すること）**：
    - 条件 8 の残り：**入れた後**の試合 3D の fps 数値取得（次回は同じ 120×3 一括ループを再実行せず、1 回あたり 30〜60 フレーム程度に軽く分けるか `EditorApplication.update` で分散計測する）。
    - 条件 6 の残り：`unity_match.png` のセーブコマを横っ飛びセーブへ差し替え、両クラブ色と足首・手首の動きを最終確認する。
    - 条件 7 の残り：本編の選手写真（`AdvPortraitStudio`）の顔・立ち絵を最終確認する。
    - 手順 3（後処理）＆最終 Console 確認：開いているシーン（`Assets/Scenes/SampleScene.unity`）を保存せず開き直して `isDirty=False` を確認、PlayMode 終了確認、最終の Console でエラー 0・`[Adv]`・`[Theater]`・`[Match3D]` の警告 0 を確認し、差し替えた絵を含めてコミットを T-068 の 1 つにまとめる。
- Unity Console のエラー：0 件（5 分待機後の `Unity_ReadConsole` 時点。環境由来の Account API 警告 1 件のみ。最終再確認は次回実施）
- CHANGES_NEXT.md：途中コミット `f0fca0b` にて指定の 2 行を追記済み（今回追加変更なし）
- コミット：`f0fca0b`（途中コミットのまま維持。今回コード・素材の変更なし）
- 気になったこと：
  - **Unity MCP の応答停止**：EditMode の `Unity_RunCommand` で「14 人の `AdvCharacter` + `SoccerPoseRig` を生成し 1920×1080 RenderTexture へ `cam.Render()` を 370 回（ウォームアップ 10＋120×3）実行する」スクリプトを 2 回続けて実行したところ、2 回目で 3 分タイムアウトし、直後の `Unity_ReadConsole` も 3 分タイムアウトしました。`Builds/agy-status.txt` に `UNITY RESTARTED` の記録は出ていないため、Unity プロセス自体は `Responding` のまま MCP 側（またはエディタのドメイン再読み込み・メインスレッド）が応答を返さなくなっている可能性があります。次回は同じ 370 回一括レンダリングの形では動かさず、フレーム数を軽く分割して計測します。

---

## 2026-12-25 T-068 ユニフォームを、胴と袖がつながった 1 枚の布に作り直す。腕の上げ方も直す（作業役・途中コミット）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/SoccerLifeAdvFace.shader`、`Assets/SoccerLife/Resources/Adv/adv_uniform.fbx`、`Assets/SoccerLife/Resources/Adv/adv_body_uniform.png`、`Assets/SoccerLife/Resources/Adv/adv_body_uniform.png.meta`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Match3D/SoccerPoseMath.cs`、`Assets/SoccerLife/Scripts/Match3D/SoccerPoseRig.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-068/unity_wave.png`、`ai/assets/T-068/unity_stand_walk_sit.png`、`ai/assets/T-068/unity_colors.png`、`ai/assets/T-068/unity_match.png`
- したこと：
  - **手順 1（zip 展開・パッチ適用・改行コード統一）**：
    - `ai/assets/T-068/T-068.zip` を展開し、`adv_uniform.fbx` を差し替え（既存 `adv_uniform.fbx.meta` は変更せず維持：`isReadable: 1`・`animationType: 2`・`guid: bd1ca176e52a45daaa6eef13e7dec114`）、新規の `adv_body_uniform.png` と `.meta` を配置（`adv_body.png.meta` と GUID 以外完全一致・GUID 重複 0 件）。
    - `ai/assets/T-068/T-068.patch` を 4 ファイルへクリーンに適用し、BOM なし・改行コードを既存ファイルどおり統一（`SoccerLifeAdvFace.shader`・`AdvCharacter.cs` は CRLF、`SoccerPoseMath.cs`・`SoccerPoseRig.cs` は LF）。
    - Unity で `AssetDatabase.Refresh`・コンパイル成功を確認（エラー 0 件・警告 0 件）。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **時間配分ルール（22 分経過）による途中コミット**：実装・コンパイル・下記「済んだ条件」および 4 枚のスクリーンショット撮影まで完了した状態で途中コミットを作成し、状態を `未着手（続きから）` にして停止。
  - **済んだ条件（Unity 6000.3.26f1 実機検証・目視照合）**：
    1. 立つ・歩く・座る・うなずく・手を振るの見た目：OK
       - `unity_stand_walk_sit.png`（立つ・歩く・座る・うなずく × 正面・斜め）および `unity_wave.png`（振る両端 × 正面・斜め）を撮影し目視確認。肩と袖が 1 枚の布で滑らかにつながり、すき間・折れた線・とがり・すその引っ張りがないことを確認（見本と同じ形）。
    2. 手を振る動き：OK
       - `unity_wave.png` および 15 コマ連続画像（約 15 fps、`0.00s〜1.00s`）を目視確認。手のひらが前・親指が顔側を向き、ひじが反って見えず、始まり・途中・終わりで腕の急な回転や跳びがなく、手が顔に埋まらないことを確認。
    3. えり・肩・あご下の見た目（髪型 11 種・男女・スーツ・浴衣）：OK
       - 髪型 11 種（男女・ユニフォーム）＋スーツ（男女）＋浴衣（男女）の計 15 パネルの首元・肩アップを撮影し目視確認。えりと肩に白っぽい跡が出ず、あごの下に肌の色の段や切れ目が出ないことを確認。
    4. 色（明るい色・白・黒を含む 4 通り）：OK
       - `unity_colors.png`（明るい黄色 `#FBFF00`〔club12〕・白 `#FFFFFF`〔club3 swap〕・黒 `#000000`〔club1 swap〕・赤 `#C11A37`〔club11〕の全身＋手振りアップ）を撮影し目視確認。胴・袖・えり・パンツ・ソックス・靴の色が正しく、袖とえりのふちがシャツより少し暗い色になっていることを確認。
    5. 服の切り替え復元・足元の高さ・背の高さ：OK
       - 新 `adv_uniform_shared`：`verts=16,010`, `tris=24,255`（仕様どおり約 24,300 三角形）。
       - `BakeMesh` のバウンズ：変更前 `minY=-0.2933, maxY=0.2933, size=(0.6639, 0.5867, 1.0232)` → 変更後 `minY=-0.2933, maxY=0.2933, size=(0.6586, 0.5867, 1.0232)` で足元の高さ・背の高さとも完全一致。
       - `Uniform → YukataFemale → Uniform`（`maxD=0, changedPx=0`）および `Uniform → Suit → Uniform`（`maxD=0, changedPx=0`）で形・絵とも完全に元に戻ることを確認。
    6. 試合の 3D（一部完了）：
       - `unity_match.png`（走る・パス・シュート・ヘディング・GK・喜ぶ）および 14 人試合場面（`goal`）を撮影し、脇・袖・肩の崩れがないことと、ホーム／アウェイのクラブカラー表示を目視確認。ただし `unity_match.png` のセーブコマが横っ飛びではなく構えクリップになっていたため、次の回で横っ飛びセーブと両クラブ色がよりはっきり分かる形に差し替え予定。
    7. 本編の選手の写真（顔・立ち絵）（一部完了）：
       - `AdvPortraitStudio` と同一の画角・光設定（`Fov=14`, `BustYaw=18`, `SunTravelDir`）で顔・立ち絵を撮影し、えりと肩がきれいに出ることを目視確認（実 `AdvPortraitStudio` 経由の PlayMode 確認は次回の残り）。
    8. 試合の 3D の fps（入れる前のみ計測済み）：
       - **入れる前**（`goal` 場面 14 人・1920×1080 RenderTexture・`SoccerPoseRig.Apply`＋`Camera.Render()` 120 フレーム × 3 回実測）：run 1 `1.494 ms/f`（`669.4 fps`）／run 2 `1.454 ms/f`（`687.8 fps`）／run 3 `1.730 ms/f`（`578.0 fps`）、平均 **`1.559 ms/f`（`641.3 fps`）**・中央値 **`669.4 fps`**。
  - **残りの条件（次の回で確認すること）**：
    - 条件 8 の残り：**入れた後**の試合 3D の fps を、入れる前と同じ条件（`goal` 場面 14 人・1920×1080・120 フレーム）で単体計測して STATUS に追記する。
    - 条件 6 の残り：`unity_match.png` のセーブコマを横っ飛びセーブへ差し替え、両クラブ色と足首・手首の動きを最終確認する。
    - 条件 7 の残り：本編の選手写真（`AdvPortraitStudio`）の顔・立ち絵を最終確認する。
    - 手順 3（後処理）＆最終 Console 確認：開いているシーン（`Assets/Scenes/SampleScene.unity`）を保存せず開き直して `isDirty=False` を確認、PlayMode 終了確認、最終の `Unity_GetConsoleLogs` でエラー 0・`[Adv]`・`[Theater]`・`[Match3D]` の警告 0 を確認する。
- Unity Console のエラー：0 件（パッチ適用・リフレッシュ後の `Unity_GetConsoleLogs` でエラー 0 件・警告 0 件。最終再確認は次回実施）
- CHANGES_NEXT.md：
  - `- ユニフォームの形を、腕を上げても肩と袖が離れて見えないように変更`
  - `- 手を振る動きを、手のひらを前に向けてひじから先を振る形に変更`
- コミット：（直後に作成する途中コミット）
- 気になったこと：
  - **バッチ 3 実行時のタイムアウト**：試合 3D の fps 計測＋6 動作撮影＋14 人シーン撮影＋ポートレート撮影を 1 回の `Unity_RunCommand` にまとめたところ、全画像（`unity_match.png` 等）のファイル書き出し完了直後に 3 分タイムアウトが発生しました（Unity の終了操作は行っていません）。次回は `ai/RULES.md` に従い、同じ形の複合コマンドを動かさず、fps 計測・セーブ撮影・後処理を 1 つずつ軽いコマンドに分けて実行します。
  - **PlayMode 遷移の挙動**：`Unity_RunCommand` 内で `EditorApplication.isPlaying = true`（または `EnterPlaymode`）を実行して PlayMode に入った直後、次の `Unity_RunCommand` 実行時の `RefreshV2` タイミングで PlayMode が終了して EditMode に戻る現象がありました（そのため試合 3D の変更前 fps は `MatchPitchStage` と同じ 14 人＋ピッチ＋観客席＋`SoccerPoseRig`＋1920×1080 RenderTexture 構成を EditMode で組んで計測しています）。

---

## 2026-12-25 T-066 季節の舞台・浴衣・仮装・鬼の面・帽子を入れ、ユニフォームの腕の付け根を直す（作業役・残り確認完了）
- 変えたファイル：`ai/STATUS.md`、`ai/TASKS.md`（コード・素材・`CHANGES_NEXT.md`・`ai/theater-commands.md`・スクリーンショット 9 枚はコミット `9368554` から変更なし）
- したこと：
  - 指示役の「続きの回への注意（2026-12-25 18:20）」および `ai/RULES.md` の「Unity を固まらせない決まり」に従い、残っていた **条件 7（夏祭り・ハロウィン）** と **手順 4** を Unity 6000.3.26f1 の PlayMode で 1 本ずつ・別フレームに分けて検証完了（済んだ条件および腕・袖の直し〔T-068 へ移行〕はやり直しなし、`T-066_arm.patch` は未適用）。
  - **条件 7（夏祭り・ハロウィン）の確認結果**：OK
    - **夏祭り**（`DebugOpenSeasonal("summer")` → 別コマンドで上限付き再生 → 別フレームで `UpdateTheater`）：
      - 開始：`frame=14425`, `playing=True`, `script=season_summer_01`, `set=夏祭り`, `tod=Night`, `story=Seasonal:夏祭り`
      - 再生：`frame=15714`, `iter=47`, `finished=True`, `step=19`, `mode=Finished`
      - 終了遷移：`frame=16645`, `playingBefore=False`（`LateUpdate` で自動クローズ済み）, `beforeStory=Seasonal:夏祭り` → `afterStory=(null)`（正常に次へ遷移）
      - ※前回 `storyCleared=False` になった原因は、コードの不具合ではなく、テスト側で節分と夏祭りの `FinishMeeting()` を同一フレーム内で連続呼び出ししたため `_storyStepFrame == UnityEngine.Time.frameCount` に掛かっていたためと確認。
    - **ハロウィン**（`DebugOpenSeasonal("halloween")` → 別コマンドで上限付き再生 → 別フレームで `UpdateTheater`）：
      - 開始：`frame=18848`, `playing=True`, `script=season_halloween_01`, `set=ハロウィン`, `tod=Night`, `story=Seasonal:ハロウィン`
      - 再生：`frame=19759`, `iter=39`, `elapsed=34ms`, `finished=True`, `step=17`, `mode=Finished`
      - 終了遷移：`frame=20545`, `playingBefore=False`, `beforeStory=Seasonal:ハロウィン` → `afterStory=(null)`（正常に次へ遷移）
  - **手順 4（後処理）**：OK
    - PlayMode を終了し、`Assets/Scenes/SampleScene.unity` を保存せず `EditorSceneManager.OpenScene` で開き直して `isPlaying=False`, `isDirty=False` を確認。
    - `PlayerPrefs` は変更しておらず `main_view_3d=1`, `theater_speed=(unset)` のまま維持。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Adv]`・`[Theater]` の警告 0 件。環境由来の Unity AI Toolkit Account API タイムアウト警告 1 件のみ）
- CHANGES_NEXT.md：コミット `9368554` にて指定の 4 行を追記済み（今回追加変更なし）
- コミット：`9368554`（`T-066 季節の舞台・浴衣・仮装・鬼の面・帽子を入れ、ユニフォームの腕の付け根を直す`、コード・素材等の変更なしのため T-066 のコミットは 1 つのまま維持）
- 気になったこと：なし

---

## 2026-12-25 T-066 季節の舞台・浴衣・仮装・鬼の面・帽子を入れ、ユニフォームの腕の付け根を直す（作業役・途中コミット）
- 変えたファイル：`Assets/SoccerLife/Scripts/Adv/AdvAccessory.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Adv/AdvLook.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`Assets/SoccerLife/Resources/Adv/`（新規 `adv_uniform.fbx`・`adv_yukataf.fbx`・`adv_yukatam.fbx`・`adv_witch.fbx`・`adv_vampire.fbx`・`adv_body_yukataf.png`・`adv_body_yukatam.png`・`adv_body_witch.png`・`adv_body_vampire.png` と各 `.meta` 9 つ、入れ替え `AdvAccessories.bytes`・`AdvAccessoryTable.csv`）、`Assets/SoccerLife/Resources/Theater/`（新規の季節・優勝の舞台素材および各 `.meta`、入れ替え `TheaterSets.csv`・`TheaterScripts.csv`）、`CHANGES_NEXT.md`、`ai/theater-commands.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-066/unity_setsubun.png`・`unity_valentine.png`・`unity_tanabata.png`・`unity_summer.png`・`unity_halloween.png`・`unity_newyearseve.png`・`unity_xmas_bench.png`・`unity_xmas_cafeteria.png`・`unity_arm.png`
- したこと：
  - **手順 1（zip 展開・パッチ適用・改行コード統一・`.fbx.meta` の設定修正）**：
    - 入れ替え対象 4 ファイル（`TheaterSets.csv`・`TheaterScripts.csv`・`AdvAccessories.bytes`・`AdvAccessoryTable.csv`）が T-065 コミットから未変更であることを `git diff HEAD` で確認したうえで、`T-066_theater.zip` と `T-066_adv.zip` を展開し、既存 `.meta` との GUID 重複 `0` 件を確認。
    - `T-066.patch` を全 6 ファイルへクリーンに適用し、BOM なし・改行コードを既存ファイルに統一（`TheaterStage.cs`・`TheaterScripts.csv`・`AdvAccessoryTable.csv` は LF、ほか 5 つの `.cs` と `TheaterSets.csv` は CRLF）。
    - **重要修正**：zip 同梱の服モデル 5 件の `.meta`（`adv_uniform.fbx.meta`・`adv_yukataf.fbx.meta`・`adv_yukatam.fbx.meta`・`adv_witch.fbx.meta`・`adv_vampire.fbx.meta`）が `isReadable: 0`・`animationType: 0`（None）となっており、初回実行時に `[Adv] 服 yukataf の体が使えないので、今の服のままにします` 等の警告が出て服が差し替わらなかったため、既存の服 `.meta`（`adv_hoodie.fbx.meta` 等）と同じ `isReadable: 1`・`animationType: 2`（Generic）に修正して再インポートし、5 件すべて `SkinnedMeshRenderer` として正常に差し替わることを確認。
  - **手順 2・3（変更履歴と命令一覧）**：
    - `CHANGES_NEXT.md` に指定の 4 行を追記。
    - `ai/theater-commands.md` に舞台 9 つの名前と立ち位置、および命令「面」を追記。
  - **時間配分ルール（22 分経過）による途中コミット**：実装・コンパイル・下記「済んだ条件」および 9 枚のスクリーンショット撮影まで完了した状態でコミットを作成し、状態を `未着手（続きから）` にして停止。
  - **済んだ条件（Unity 6000.3.26f1 実機検証・目視照合）**：
    1. 新しい 6 本＋クリスマス 5 本の完走と 8 舞台の見た目：OK
       - `TheaterScripts.csv` 全 44 本読み込み確認。新しい 6 本（`season_setsubun_01`〔昼・17/17〕、`season_valentine_01`〔夕方・15/15〕、`season_tanabata_01`〔夜・18/18〕、`season_summer_01`〔夜・19/19〕、`season_halloween_01`〔夜・17/17〕、`season_newyearseve_01`〔夜・16/16〕）とクリスマス 5 本（`season_christmas_01`〜`05`〔いずれも夜・17/17〜20/20〕）がすべて最後まで完了。
       - 8 枚（`unity_setsubun.png`・`unity_valentine.png`・`unity_tanabata.png`・`unity_summer.png`・`unity_halloween.png`・`unity_newyearseve.png`・`unity_xmas_bench.png`・`unity_xmas_cafeteria.png`）を撮影し、舞台・時間帯・物の置き場所が見本どおりで浮き・埋まりがないことを目視確認。
    2. ユニフォームの肩・袖・すそ（4 動作）：OK
       - `unity_arm.png`（手を振るピークの正面・斜め 35° アップ・全身）および 4 動作（手を振る・跳ねる・歩く・座る）を撮影して目視確認。すそが一切引っ張られず、袖が体に埋まらず肩とつながって見えることを確認（細部の所見は「気になったこと」参照）。
    3. ユニフォームの体・色・足元高さ・服の戻し・試合 3D：OK
       - `adv_uniform_shared` の `BakeMesh` で `minY=-0.2938, maxY=0.2933, size=(0.6640, 0.5870, 1.0232)`（浴衣・魔女・吸血鬼と完全一致）。
       - クラブカラー切替（1 vs 2：`d=100, px=20092`）、`Uniform → YukataFemale → Uniform`（`d=0, px=0`）・`Uniform → YukataMale → Uniform`（`d=0, px=0`）で完全に元に戻ることを確認。
       - PlayMode で `MatchPitchStage(1, 2, false)` の `PlayScene(0)`（パスからゴール）を 25 コマ再生・レンダリングし、試合の 3D の動きが今までどおりであることを目視確認（新帽子の着用も確認）。
    4. 私服・浴衣（男女）・魔女・吸血鬼の色 4 か所・首元・座席高さ：OK
       - `TheaterDirector.WearsCasual` が true になるのは 15 本（クリスマス 5 本・大みそか 1 本・デート 4 本・恋人帰り道 5 本）のみ。
       - 4 服の 4 か所色替え差分：
         - `YukataFemale`：`Top(d=218,px=64098) Bot(d=219,px=13372) Acc(d=213,px=2946) Shoes(d=212,px=31)`
         - `YukataMale`：`Top(d=218,px=73774) Bot(d=219,px=6520) Acc(d=207,px=7259) Shoes(d=212,px=31)`
         - `Witch`：`Top(d=218,px=65702) Bot(d=219,px=9710) Acc(d=207,px=1540) Shoes(d=218,px=6281)`
         - `Vampire`：`Top(d=218,px=17665) Bot(d=219,px=32865) Acc(d=207,px=273) Shoes(d=218,px=3031)`
       - 4 服とも正面・斜め 35° の首元アップで首が浮かないことを目視確認。
       - 座り高さ：`xmasCaf=0.2100`, `newYear=0.2100`（食堂と同じ `0.21`）、`normBench=0.1830`, `xmasBench=0.1830` で完全一致。
    5. 節分の鬼の面：OK
       - `season_setsubun_01` で開始時（step 5）に右の B が `adv_accessory_oni_red_face_m03`（赤鬼をかぶる）、左の A が `adv_accessory_oni_blue_w08`（青鬼をのせる）で始まり、step 12 の命令「面：赤鬼をのせる」後に B が `adv_accessory_oni_red_m03` に変わることをログおよび前後 2 枚の画像で目視確認。
    6. 決定性・ふだんの装飾・帽子 4 種 × 髪型 11 種・吹き出し非重なり：OK
       - `AdvLook.CostumeFor`・`SeasonColorsFor`・`AdvAccessory.PickFor` の 50 回決定性 `detOk=True`。
       - `daily_talk_01` でユニフォーム（`adv_uniform_shared`）・面/仮装なしを確認。
       - `AdvAccessory.PickFor` を 10,000 人分走査し、面 4 種と `hat_witch` は `0` 件（`forbidden=0`）、帽子 4 種は `hat_cap:290, hat_knit:285, hat_beret:258, hat_straw:187` で出現。
       - 帽子 4 種 × 髪型 11 種の全 `44/44` メッシュ読み込み OK、全 44 通りを 1 枚に並べて撮影し、見本どおりちょこんと乗って浮き・大きな沈みがないことを目視確認。
       - 帽子 4 種それぞれのキャラに実際の感情の吹き出し（`TheaterEmotes`）を合成して撮影し、4 種とも吹き出しと重ならないことを目視確認。
    7. 本編の季節の朝（一部完了）：
       - PlayMode で `GameRunner`（クラブ：アヒル・ヴィレッジ）の `DebugOpenSeasonal` → `OpenStoryPhase` → `TryStartSeasonTheater` を実行し、**節分**（`started=True script=season_setsubun_01 set=節分 tod=Day fin=True closed=True storyCleared=True`）が劇になって終わると次へ進むことを確認。
       - **夏祭り**も `started=True script=season_summer_01 set=夏祭り tod=Night fin=True closed=True` まで確認（直後に `storyCleared=False` となったため追加確認中にタイムアウト）。
    8. 舞台を 5 回替えた前後のメモリとテクスチャ数：OK（増え続けない）
       - 開始前ベースライン（`UnloadUnusedAssets`＋`GC.Collect` 後）：**`2681.52` MB** / Texture2D **`20,608`** / Mesh `674` / Material `160`
       - 5 回切替後（節分→バレンタイン→七夕→夏祭り→ハロウィン）：**`2681.47` MB** / Texture2D **`20,608`** / Mesh `674` / Material `160`
       - 10 回切替後（＋大みそか→クリスマス食堂→クリスマスベンチ→優勝→夏祭り）：**`2668.02` MB** / Texture2D **`20,611`** / Mesh `676` / Material `160`
  - **残りの条件（次の回で確認すること）**：
    - 条件 7 の残り：本編の季節の朝で **夏祭り**（終了後に次へ進むこと・なぜ直前に `storyCleared=False` になったか）と **ハロウィン**（劇になり終わると次へ進むこと）の確認。
    - 手順 4：Unity エディタの PlayMode を終了し、開いているシーン（`SampleScene.unity`）を保存せず開き直して変更の印を消すこと、および最終の `Unity_GetConsoleLogs` でエラー 0 を確認すること。（※今回の末尾でテストスクリプト内の `while (runner.Session.CurrentStory != null)` に上限を付け忘れたため Unity エディタが応答停止状態になりました。次の回で Unity エディタを再起動してから上記 2 点だけ確認すれば完了です）
- Unity Console のエラー：0 件（`.fbx.meta` 修正後のバッチ 1・バッチ 2・バッチ 3a 実行時点でエラー 0 件、`[Adv]`・`[Theater]` の警告 0 件。最終再確認は Unity 再起動後に実施）
- CHANGES_NEXT.md：
  - `- 節分・バレンタイン・七夕・夏祭り・ハロウィン・大みそかの 3D の劇と舞台を追加`
  - `- 夏祭りの浴衣とハロウィンの仮装、節分の鬼の面を追加`
  - `- 腕を上げたときのユニフォームの肩とすその見た目を修正`
  - `- 選手の装飾にキャップ・ニット帽・ベレー帽・麦わら帽子を追加`
- コミット：`T-066 季節の舞台・浴衣・仮装・鬼の面・帽子を入れ、ユニフォームの腕の付け根を直す`（途中コミット）
- 気になったこと：
  - **zip 同梱 `.fbx.meta` のインポート設定修正**：`T-066_adv.zip` に入っていた 5 つの服モデル（`adv_uniform.fbx`・`adv_yukataf.fbx`・`adv_yukatam.fbx`・`adv_witch.fbx`・`adv_vampire.fbx`）の `.meta` が `isReadable: 0`・`animationType: 0`（None）になっており、`SkinnedMeshRenderer` が生成されず服の差し替えが失敗する状態でした。既存服（`adv_hoodie.fbx.meta` 等）に合わせて `isReadable: 1`・`animationType: 2` に修正して正常動作を確認しています。
  - **手を振る最大角での肩上部の見た目**：`unity_arm.png` のクローズアップで確認したところ、すそは一切引っ張られず袖も体に埋まりませんが、`手を振る` のピーク角（約 127°）付近のみ袖の上の付け根にわずかな折れ込み線（輪郭線）が見えます（右パネルの全身・劇サイズでは目立ちません）。

---

## 2026-12-25 T-065 ジャージと私服を入れ、スーツの首元とすそを直す。フロントの詳細も 3D の写真にする（作業役・途中コミット）
- 変えたファイル：`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/ClubDialogView.MainDetail.cs`、`Assets/Scripts/UI/ClubDialogView.NewFront.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Adv/AdvLook.cs`、`Assets/SoccerLife/Scripts/Adv/AdvPortraitStudio.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Resources/Adv/`（新規 `adv_track.fbx`・`adv_hoodie.fbx`・`adv_knit.fbx`・`adv_body_track.png`・`adv_body_hoodie.png`・`adv_body_knit.png` と各 `.meta` 6 つ、入れ替え `adv_suit.fbx`・`adv_body_suit.png`）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-065/unity_track.png`・`unity_front.png`・`unity_suit_neck.png`・`unity_casual_stand.png`・`unity_casual_walk.png`・`unity_casual_sit.png`
- したこと：
  - **手順 1（素材・`.meta` 配置とパッチ適用・改行コード統一）**：
    - `ai/assets/wear/` から新規素材 6 件＋`wear/meta/` の `.meta` 6 件、入れ替え素材 2 件（`adv_suit.fbx`・`adv_body_suit.png`、既存 `.meta` 維持）の計 14 ファイルを `Assets/SoccerLife/Resources/Adv/` に配置。既存 `.meta` との GUID 重複 `0` 件、Unity リフレッシュ後も 14 ファイルすべて原本と SHA256 完全一致（`HASH_DIFF_COUNT=0`）を確認。
    - `ai/assets/T-065/T-065.patch` を全 7 ファイルへクリーンに適用し、BOM・改行コードを既存ファイルどおり統一（`ClubDialogView.MainDetail.cs` は BOM あり・LF、`AvatarPhotos.cs`・`ClubDialogView.NewFront.cs` は BOM なし・LF、`AdvCharacter.cs`・`AdvLook.cs`・`AdvPortraitStudio.cs`・`TheaterDirector.cs` は BOM なし・CRLF）。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md` に指定の 3 行を追記。
  - **手順 3（後処理）**：テストで切り替えた `PlayerPrefs`（`main_view_3d`）を元の値へ復元し、PlayMode 終了後に開いているシーン（`Assets/Scenes/SampleScene.unity`）を保存せず開き直して `isDirty=False` を確認。
  - **時間配分ルール（25 分経過）による途中コミット**：実装・コンパイル・下記「済んだ条件」および 6 枚のスクリーンショット撮影まで完了した状態でコミット `10d9432` を作成し、状態を `未着手（続きから）` にして停止。
  - **済んだ条件（Unity 6000.3.26f1・EditMode & PlayMode 実機検証・1920×1080 目視照合）**：
    1. 4 つの服の形状・大きさ・足元の高さ・4 か所の色替え：OK
       - `BakeMesh`（モデルローカル cm 単位、実寸 ×0.01）：ユニフォーム `minY=0.0021, maxY=99.9238, size=(55.7510, 99.9217, 52.9450)` に対し、スーツ・ジャージ・男性私服・女性私服はいずれも `minY=0.0500, maxY=99.9238, size=(55.7510, 99.8738, 52.9451)`（足元差 `0.00048 m`、上端・幅・奥行一致）。
       - 4 か所の色替え（Top / Bottom / Accent / Shoes）差分検出：
         - `Suit`：`Top(d=205,px=11531) Bot(d=192,px=5661) Acc(d=205,px=615) Shoes(d=205,px=808)`
         - `Track`：`Top(d=205,px=8111) Bot(d=192,px=5669) Acc(d=205,px=3901) Shoes(d=205,px=913)`
         - `CasualFemale`：`Top(d=201,px=10822) Bot(d=188,px=5278) Acc(d=205,px=570) Shoes(d=205,px=2069)`
         - `CasualMale`：`Top(d=205,px=12563) Bot(d=192,px=5884) Shoes(d=205,px=798)`、中の T シャツ `Acc` は正面やや下からのアップで `d=174,px=9` を確認（あご下の首元に小さく見える構造）。
    2. 首と頭の間のすき間・首の浮きなし：OK
       - `unity_suit_neck.png`（正面・斜め 35°・うなずき前傾ピークの首元アップ 3 面＋全身 3 面）および `unity_casual_stand.png` で、正面・斜め・うなずきともすき間や首の浮きがないことを目視確認。
    3. 歩く・座る（床・ベンチ・いす）のすそ・突き抜け・浮き沈み：OK
       - `unity_casual_walk.png`（男性私服・女性私服・スーツ・ジャージの斜め 45°・真横 85° の歩きピーク）ですそが足に引っ張られず、太ももやお尻の突き抜けがないことを目視確認。
       - `unity_casual_sit.png`（床 4 服・公園ベンチ男女私服・クラブ会議室長机いすスーツ 2 人・食堂机いす男女私服）で、すその引っ張りや突き抜けがなく、床・ベンチ・いす座面から浮いたり沈んだりしないことを目視確認。
    4. ジャージ vs スーツの使い分け（一部完了）：
       - コーチの特訓（`SkillTrainingView`、`unity_track.png`：ヘッドコーチとまとがジャージ全身）・キャンプのお知らせ（`MeetingRoomView` `ClubStoryKind.Camp`：監督しかがジャージ全身）でジャージ表示を実画面目視確認。
       - ロッカールーム（`MatchScreenView.DrawLocker`：監督しかがスーツ）・監督インタビュー（`MatchScreenView.DrawPostShow`：監督しかがスーツ）・会議室（`MeetingRoomView` `ClubStoryKind.NewYear`：秘書すずめがスーツ）・メイン画面からのフロント詳細（`unity_front.png`：秘書すずめがスーツ）でスーツ表示を実画面目視確認。
    5. フロントの 3D 顔・2D 戻し（一部完了）：
       - メイン画面からのフロント詳細（`ClubDialogView.DrawMainDetail`、`unity_front.png`）で 3D スーツ顔が出ること、`main_view_3d=0` で従来の 2D の絵に戻ることを実画面で目視確認。
    6. 私服の劇の条件と色の決定性：OK
       - `TheaterScripts.csv` 全 38 本を走査し、`TheaterDirector.WearsCasual` が true になるのはデートの劇 4 本（`date_park_01`・`date_funpark_01`・`date_aquarium_01`・`date_shopping_01`）と続きもの「恋人から夫婦になるまで」5 話（`story_love_b_01`〜`05`）の計 9 本のみ、ほかの 29 本（`daily_road_01` 含む）はユニフォームであることを確認。実 `TheaterDirector` 生成でも `adv_hoodie_shared` / `adv_knit_shared` と `adv_body` の切り分け、および `AdvLook.CasualColorsFor` の決定性（50 回一致）を確認。
    7. 連続切替での形・色・装飾の混在なし：OK
       - 同一 `AdvCharacter` で `Suit(glasses_square) -> Track(star_pin) -> Uniform(ears_cat) -> CasualMale(ribbon) -> CasualFemale -> Suit(glasses_square)` の前後画素差 `maxDiff=1, changedPx=0`。
       - PlayMode の `AdvPortraitStudio` 経由でも `Suit -> Track -> Uniform -> Suit` の前後画素差 `maxDiff=0, changedPx=0`。
    8. 服を 10 回替えた前後のメモリとテクスチャ数：OK
       - `AdvCharacter.SetOutfit` 10 回＋追加 10 回（5 種循環、前後 `UnloadUnusedAssets`＋`GC.Collect`）：
         - 開始前：**`2452.56` MB** / Texture2D **`19,247`** / Mesh `548` / Material `148`
         - 10 回後：**`2452.56` MB** / Texture2D **`19,247`** / Mesh `548` / Material `148`
         - 20 回後：**`2452.56` MB** / Texture2D **`19,247`** / Mesh `548` / Material `148`
       - PlayMode `AdvPortraitStudio` 経由で 10 回＋追加 10 回切替撮影（生成テクスチャ破棄後）：
         - 開始前：**`2902.26` MB** / Texture2D **`20,625`**
         - 10 回後：**`2902.24` MB** / Texture2D **`20,625`**
         - 20 回後：**`2902.46` MB** / Texture2D **`20,625`**
         - いずれもメモリ・テクスチャ数とも増え続けないことを確認。
  - **残りの条件（次の回で確認すること）**：
    - 条件 4 の残り：クラブハウスの「スタッフ」タブを開いた実画面で、チームスタッフの詳細がジャージの 3D 顔になることの確認。
    - 条件 5 の残り：クラブハウスの「フロント」タブ（一覧＋詳細、および「交代」で開く採用の候補）を実画面で開いて 3D スーツ顔が出ること・2D 設定で戻ることの確認（あわせて `ai/assets/T-065/unity_front.png` をクラブハウス「フロント」タブ実画面へ差し替えるか判断。現在はメイン画面フロント詳細の 3D 顔画面を配置済み）。※今回は `OnGUI` への合成マウスクリックがタブボタンに届かず切替できなかったため時間配分規程に従い一旦コミットして停止しました。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`warningCount: 0`、`[Adv]`・`[Theater]` の警告 0 件）
- CHANGES_NEXT.md：
  - `- スタッフのジャージと、デートの劇の私服を追加`
  - `- スーツの首元とすその見た目を修正`
  - `- フロントの詳細の顔を 3D のキャラに変更`
- コミット：`10d9432`（`T-065 ジャージと私服を入れ、スーツの首元とすそを直す。フロントの詳細も 3D の写真にする`）
- 気になったこと：
  - なし（4 つの服とも首元・すそ・歩き・座りで目立つ破綻はありませんでした）。

---

## 2026-12-25 T-064 日常・季節・「友達になる」を、本編で 3D の劇にする（倍速つき）（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/Core/GameRunner.Theater.cs`（と `.meta`）、`Assets/Scripts/Core/GameSession.DailyTalk.cs`、`Assets/Scripts/UI/ITheaterStage.cs`（と `.meta`）、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/UI/MiniEventDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterStage.cs`（と `.meta`）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-064/unity_daily.png`・`unity_daily_result.png`・`unity_friend.png`・`unity_season.png`・`unity_fast.png`
- したこと：
  - **手順 1（パッチ適用・改行コード統一・`.meta` 生成）**：
    - `ai/assets/T-064/T-064.patch` を全 8 ファイル（既存 5・新規 3）へクリーンに適用し、BOM なし・改行コードを既存ファイルに統一（`GameRunner.cs`・`Main3DHook.cs`・`TheaterDirector.cs` は CRLF、ほか 5 ファイルは LF）。Unity のリフレッシュで新規 3 ファイルの `.meta` を生成。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **手順 3（後処理）**：テストで変更した `PlayerPrefs`（`theater_speed`・`theater_recent`・`main_view_3d`）を元に戻し、PlayMode 終了後に開いているシーン（`SampleScene.unity`）を保存せず `EditorSceneManager.OpenScene` で開き直して `isDirty=False` を確認。
  - **完了条件 1〜10 の確認状況（Unity 6000.3.26f1・EditMode & PlayMode 実機検証・1920×1080 目視照合）**：
    1. 「話」の吹き出しから劇開始・離すで飛ばない・完走してメイン画面に戻る：OK
       - 非試合日の `PlayDailyTalk` で `daily_rating_01` が開始（`IsPlaying=True`）。最初のセリフ表示中に未押下からの `MouseUp` 単独を送っても `step 3->3`・`revealing True->True` で飛ばないことを確認。`unity_daily.png`・`unity_daily_result.png` を撮影後、最後のタップで `IsPlaying=False` となりメイン画面へ戻ることを確認。
    2. 劇中の日付・ゲージ停止と、戻ったあとの復帰：OK
       - 劇中に 2.0 秒待機しても `date 2026-09-17->2026-09-17`・`dayElapsed 0.250->0.250` で一切進まないことを確認。
       - 戻ったあと、3D メイン画面のライト明るさが完全一致（`Directional Light:1.000(1.00,1.00,1.00); Load3DLight:1.050(1.00,0.96,0.88) | amb=(0.50,0.56,0.66)`）、キャラの歩き（`movedChars=5/5`）、AUTO 日送り（`maxDayElapsedSeen=0.528`）が元どおり動くことを確認。
    3. 「友達になる」の劇と関係進行のタイミング：OK
       - 知り合い 2 人の親密度を上げて `PendingRelation`（`Next=Friend`）が立つことを確認し、`relation_friend_01` を再生・`unity_friend.png` を撮影。劇の途中では `StageBetween=None` のまま進まないことを確認。劇終了後の `GameRunner.FinishTheater()` でのみ `Session.CompleteRelationEvent(a, b, RelationStage.Friend)` が呼ばれる構成を確認。
    4. 季節の朝（お花見・バーベキュー・クリスマスイブ）と他季節・親密度の二重上昇なし：OK
       - お花見（`hanami`）：`season_hanami_01`・`Day`、`unity_season.png` 撮影。終了後 `phase=Advancing`・`storyCleared=True`、親密度 `+8`（期待 8）・終了時 `29->29`（`doubleAdd=False`）。
       - バーベキュー（`bbq`）：`season_bbq_01`・`Day`、終了後 `Advancing`・`storyCleared=True`、親密度 `+8`（期待 8）・終了時 `37->37`（`doubleAdd=False`）。
       - クリスマスイブ（`christmas`）：`season_christmas_01`・`Night`、終了後 `Advancing`・`storyCleared=True`、親密度 `+12`（期待 12）・終了時 `12->12`（`doubleAdd=False`）。
       - ほかの季節（夏祭り `summer`）：`theater=False`・`phase=Story` で従来の会話になることを確認。
    5. AUTO・フルオートでの自動完走と、手動での停止：OK
       - 手動：セリフ全文表示後に 2.0 秒待機しても `step 3->3` で進まない。
       - AUTO：お花見・バーベキュー・クリスマスイブ各劇を一切タップせず最後まで自動完走して次へ進むことを確認。
       - フルオート：日常イベント日に自動で吹き出しを押したものとして `daily_assist_01` が開始（`autoStarted=True`）、一切タップせず `13.43s` で最後まで進んで終了。
    6. 倍速（×2）の動作・タップ非進行・設定保持：OK
       - 右上「倍速 ×1」ボタン押下で `fast=True`・`PlayerPrefs("theater_speed")=2` に切り替わり、同じステップのままセリフが進まない（`step 3->3`）ことを確認し、`unity_fast.png`（オレンジ「倍速 ×2」）を撮影。
       - 実測の `AutoSpeechWait` が ×1=`1.940s` → ×2=`0.731s`（比 `2.66`、エディタフレーム揺らぎ込みで約 2 倍速、`dt * 2f` が `_director.Tick` と `TickAuto` の双方に掛かることを確認）。次の劇開始時も `SpeedKeptFast=True` で同じ速さが維持されることを確認。
    7. 週 1 回化と日の締めでの親密度・コンディション +5（100 上限）：OK
       - `DailyTalksPerWeek=1`・`DailyTalkCondition=5`、4 週間で計 4 回・週最大 1 回。
       - 日の締め（`AdvanceDay`）で親密度が期待どおり上昇（`affOk=3/3`）、コンディション 98→100 で 100 を超えない（`over100=0`）。結果画面の下に「`親密度 +5　コンディション +5`」が出ることを `unity_daily_result.png` で目視確認。
    8. 2D 設定への切り替え：OK
       - `main_view_3d=0`（`WantsMain3D=False`）の状態で、日常イベント・友達になる・お花見のいずれも `theater=False` となり従来の会話へ戻ることを確認。
    9. 2 人に合う台本のみ選択・続きもの除外：OK
       - `TheaterStage.Pick` を全 38 本・6,000 パターン（全種類・全きっかけ・全関係段階・17 歳/20 歳・同性/異性）で走査し、`badDate=0`（恋人でない組・18 歳未満・同性にデート台本なし）、`storyPicked=0`（続きもの除外）、`bannedDaily=0`（`daily_medical_01`・`daily_interview_01` 除外）、`adultMinorViolation=0`、`adultLoverDates=10` を確認。
       - 関係専用の優先と最近 8 本除外（`daily_talk_02(友達) -> daily_locker_01(友達) -> daily_meeting_01`）および季節が最近履歴を無視することを確認。
    10. 開始コマ時間・5 回くり返し前後のメモリとテクスチャ数（Unity エディタ PlayMode 実測）：
       - **劇が始まるコマの時間（`TryStart`＋初回 `Tick`）**：1 回目 **`708.39` ms**、2〜5 回目 **`264.16` ms / `238.93` ms / `290.05` ms / `279.35` ms**（2〜5 回目平均 **`268.12` ms**）。
       - **5 回くり返し前後のメモリ・テクスチャ数（各回終了後に `UnloadUnusedAssets`＋`GC.Collect`）**：
         - 開始前ベースライン：メモリ **`2718.07` MB**、Texture2D **`19,353`**、Mesh `1,311`、Material `506`
         - 1 回目後：`2709.82 MB` / Texture2D **`19,346`** / Mesh `1,309` / Material `501`
         - 2 回目後：`2709.87 MB` / Texture2D **`19,346`** / Mesh `1,309` / Material `500`
         - 3 回目後：`2709.99 MB` / Texture2D **`19,347`** / Mesh `1,309` / Material `500`
         - 4 回目後：`2710.06 MB` / Texture2D **`19,347`** / Mesh `1,309` / Material `500`
         - 5 回目後：`2710.14 MB` / Texture2D **`19,347`** / Mesh `1,309` / Material `500`
         - 5 回くり返してもメモリ・テクスチャ数・メッシュ・材質とも増え続けないことを確認。
- Unity Console のエラー：0 件（`[Theater]`・`[Adv]` の警告も 0 件。環境由来の Unity AI Toolkit アカウント API タイムアウト警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 日常・季節・友達になるイベントを 3D の劇で見せる機能を追加`
  - `- 日常のイベントを週1回にし、2人のコンディションも上がるように変更`
- コミット：`f8c86e8`（`T-064 日常・季節・「友達になる」を、本編で 3D の劇にする（倍速つき）`）
- 気になったこと：
  - 任意項目の「100 年シミュレーターを 20 年ほど回し、恋人・夫婦になった組の数を変更前後で比較」は、1 回 30 分の時間制限内に全完了条件と 5 枚のスクリーンショット確認を確実に収めるため未実施です。

---

## 2026-12-25 T-063 スーツの体とクラブ会議室を入れる。会議室・スポンサー・施設の提案・ロッカールーム・監督インタビュー・スタッフの絵を 3D の写真に替える（作業役）
- 変えたファイル：`Assets/Scripts/UI/AvatarLibrary.cs`、`Assets/Scripts/UI/AvatarPhotos.cs`、`Assets/Scripts/UI/ClubDialogView.NewClubhouse.cs`、`Assets/Scripts/UI/ClubDialogView.cs`、`Assets/Scripts/UI/MatchScreenView.Locker.cs`、`Assets/Scripts/UI/MatchScreenView.PostShow.cs`、`Assets/Scripts/UI/MeetingRoomView.cs`、`Assets/Scripts/UI/SkillTrainingView.cs`、`Assets/Scripts/UI/SponsorOfferView.cs`、`Assets/Scripts/UI/SupportEventView.cs`、`Assets/SoccerLife/Resources/Theater/TheaterSets.csv`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Adv/AdvPortraitStudio.cs`、`Assets/SoccerLife/Resources/Adv/`（`adv_suit.fbx`・`adv_body_suit.png` と各 `.meta`）、`Assets/SoccerLife/Resources/Theater/`（`bg_boardroom_day/evening/night.jpg`・`floor_boardroom.jpg`・`prop_boardtable`・`prop_officechair`・`prop_trophycabinet` の `.fbx`/`.png` と各 `.meta`）、`Assets/Resources/MainScreen/bg_meeting_room_3d.jpg`（と `.meta`）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-063/unity_meeting.png`・`unity_sponsor.png`・`unity_support.png`・`unity_locker.png`・`unity_manager.png`・`unity_staff.png`・`unity_boardroom.png`
- したこと：
  - **手順 1（素材・`.meta` 配置とパッチ適用・改行コード統一）**：
    - `ai/assets/T-063/` から素材 13 件と `.meta` 13 件（計 26 ファイル）を指定フォルダへ配置。既存 `.meta` との GUID 重複 0 件、Unity リフレッシュ後も 26 ファイルすべて原本と SHA256 完全一致（`HASH_DIFF_COUNT=0`）を確認。
    - `ai/assets/T-063/T-063.patch` を 13 ファイルへクリーンに適用し、BOM・改行コードを既存ファイルに合わせて統一（`SponsorOfferView.cs` は BOM あり・LF、`TheaterSets.csv`・`AdvCharacter.cs`・`AdvPortraitStudio.cs` は BOM なし・CRLF、ほか 9 ファイルは BOM なし・LF）。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **手順 3・4（舞台確認と後処理）**：
    - `TheaterScripts.csv` の `daily_meeting_01` を一時的に「クラブ会議室」・「作戦ボード」に書き換えて確認し、直ちに元のバイト列へ復元・再インポート（`git diff` 差分 0 件を確認）。
    - PlayMode 終了後、`SampleScene.unity` を保存せず `EditorSceneManager.OpenScene` で開き直し、`isDirty=False` を確認。
  - **完了条件 1〜8 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証・1920×1080 目視照合）**：
    1. スーツの体の形状・大きさ・足元・首と手：OK
       - 同一 `AdvCharacter` の `BakeMesh` 計測（モデルローカル cm 単位、実寸は ×0.01）：ユニフォーム `minY=0.0021, maxY=99.9238, size=(55.7510, 99.9217, 52.9450)` に対し、スーツ `minY=0.0500, maxY=99.9238, size=(55.7510, 99.8738, 52.9450)`（足元差 `0.00048 m`、高さ上端・幅・奥行は完全一致）。`SetSuit(false)` 戻し後も `minY=0.0021, maxY=99.9238` で完全復元。
       - 目視確認で体がつぶれたりねじれたりせず、首元はワイシャツの襟が自然につながり、手元にもすき間やユニフォームの残りがないことを確認。
    2. 「替える所」の 3D 写真・枠切れなし・話し手のみ口パク：OK（※クラブハウスの新フロントタブについては下記「気になったこと」参照）
       - 目視確認：会議室の会話（`unity_meeting.png`：秘書すずめの紺スーツ＋3D 会議室背景）、スポンサー提案（`unity_sponsor.png`：営業部つむぎの黒スーツ）、施設提案（`unity_support.png`：事業部いとのグレースーツ、メイン画面左下の呼びかけも 3D スーツで一致）、ロッカールーム（`unity_locker.png`：監督しかの茶スーツ〔黙っていて暗く口閉じ〕＋キャプテンこなつの赤ユニフォーム〔話していて明るく口開き〕）、監督インタビュー（`unity_manager.png`：監督しかの茶スーツ＋ボード背景）、クラブハウスのスタッフ詳細（`unity_staff.png`：監督しかの赤ユニフォーム）、潜在スキルの特訓提案（ヘッドコーチとまとの赤ユニフォーム）。
       - スタッフ 6 名の立ち絵・顔チェック：`clipped=0/6`、`mouthOk=6/6`（口閉じ/口開き差分あり、`gmBustOk=True`）。
    3. スーツ⇔選手 交互撮影で服・色・装飾が混ざらない：OK
       - メガネ付き名前（こなつ：`glasses_square`）・メガネ以外装飾付き名前（ニコ：`star_pin`）を使い、`スーツ(メガネ) → 選手(星ピン) → スーツ(55歳灰髪・星ピン除去) → 選手(星ピン) → チームスタッフ(Bust) → スーツ(Bust) → 選手(Bust) → スーツ再撮` を連続撮影。
       - 初回と再撮の最大画素差：`diffS1=0`, `diffP1=1`, `diffS2=1`（混在なし）。スタッフ側ではメガネのみ残り星ピンは消え、選手側では星ピン・ユニフォームが正しく復元されることを目視確認。55 歳以上灰髪も 54 歳 vs 55 歳（同 ID・同名前）で `age54vs55Diff=166` を確認。
    4. 同一選手・同一スタッフの髪型・髪色・装飾の一致：OK
       - 監督「しか」がロッカールーム（`unity_locker.png`）・監督インタビュー（`unity_manager.png`）・クラブハウスのスタッフ詳細（`unity_staff.png`）で同じウェーブのロング茶髪（ロッカールーム＆インタビューは茶スーツ、クラブハウスはチームスタッフのため赤ユニフォーム）で一致。事業部「いと」も施設提案（`unity_support.png`）と左下呼びかけで一致。選手「ニコ」もクラブハウス・単体撮影で一致。
    5. 会議室の 3D 背景と文字の札・ボタンの視認性：OK
       - `unity_meeting.png`・`unity_sponsor.png`・`unity_support.png` いずれも背景が `bg_meeting_room_3d` になり、部署名・名前・台詞の札、契約書・提案書、「キャンセル」「契約する」「レベルアップ」のボタンがはっきり読めることを目視確認。
    6. 設定 2D 戻し：OK
       - `main_view_3d=0`・`match_view_3d=0` で `AvatarPhotos.Enabled=False`・`EnabledInMatch=False`・`MeetingRoomBackground()=bg_meeting_room` となり、会議室の人物と背景およびロッカールームの監督・キャプテンが従来の 2D の絵に戻ることをスクリーンショットで目視確認（テスト後に `PlayerPrefs` を元へ復元）。
    7. 劇の舞台「クラブ会議室」：OK
       - 一時変更した `daily_meeting_01` が 12/12 ステップ完走し、昼・夕方・夜の背景（窓の外の青空・夕日・夜空と部屋の色味）が切り替わり、作戦ボードの前に立てることを目視確認。
       - 2 人が長机のいす（`長机/1`・`長机/2`）に座る場面（`unity_boardroom.png`）で、机やいすに体がめり込まないことを目視確認。
    8. 会議室の会話が始まるコマの時間（人数分の写真を一度に撮る）と 10 回くり返し前後のテクスチャ数（Unity エディタ PlayMode・`NewYear`：GM・強化部・秘書の 3 人×口開閉 2 枚＝計 6 枚一括撮影）：
       - **会話が始まる最初のコマの時間**：初回（スタジオ初回立ち上げ含む）**`303.65` ms**（Part B 初回）。別計測 10 回くり返しでは 2〜10 回目平均 **`148.3` ms**・最小 **`76.9` ms**・最大 **`234.1` ms**（10 回内訳：`8058.2`〔エディタ非フォーカス GC 込み初回〕, `234.1, 160.9, 163.3, 174.6, 170.6, 111.9, 205.0, 76.9, 77.4` ms）。
       - **10 回くり返し前後のテクスチャ数（`Texture2D`）**：
         - 開始前：**`18,759`**
         - 10 回終了直後（直前の会話の立ち絵を保持中）：**`18,764`**（+5）
         - 10 回終了後 `Clear()`＋`UnloadUnusedAssets()` 後：**`18,757`**
         - さらに 5 回（計 15 回）終了後 `Clear()`＋`UnloadUnusedAssets()` 後：**`18,757`**（増え続けないことを確認）
- Unity Console のエラー：T-063 の変更によるエラー 0 件・`[Adv]` の警告 0 件（既存の `MeetingRoomView.BuildCutLines` が存在しない `Master/MeetingSponsorCut` を読むエラー 1 件、および Unity AI Toolkit / VideoTexture の環境警告 2 件のみ）
- CHANGES_NEXT.md：
  - `- スーツ姿の 3D キャラと 3D の会議室を追加`
  - `- ロッカールームの監督・監督インタビュー・スタッフの顔を 3D のキャラに変更`
- コミット：`7aec2a3`（`T-063 スーツの体とクラブ会議室を入れる。会議室・スポンサー・施設の提案・ロッカールーム・監督インタビュー・スタッフの絵を 3D の写真に替える`）
- 気になったこと：
  - **範囲外の未対応箇所（クラブハウスの新フロントタブとメイン画面のフロント詳細）**：パッチは `ClubDialogView.NewClubhouse.cs`（チームスタッフ詳細）と `ClubDialogView.cs`（旧フロントの丸い顔 `PortraitOfStaff`）を変更していますが、現在の新クラブハウスの「フロント」タブ（`Assets/Scripts/UI/ClubDialogView.NewFront.cs:114`）およびメイン画面からフロントをタップした詳細（`Assets/Scripts/UI/ClubDialogView.MainDetail.cs:86`）では引き続き `NcStaffStand(staff, club)` が使われており、2D の絵が表示されます。範囲外ファイルのため手は入れていません。次タスク等で `staffPhoto` を渡すかご確認ください。
  - **既存エラー**：スポンサー契約終了画面（`MeetingRoomView.DrawSponsorCut`）を検証した際、`Master/MeetingSponsorCut` が見つからない既存の `LogError` が 1 件出ました（T-063 以前からの既存箇所）。

---

## 2026-12-25 T-062 選手の顔と立ち絵を 3D の写真に替える。メイン画面の初めの設定も 3D にする（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/AvatarLibrary.cs`、`Assets/Scripts/UI/AvatarPhotos.cs`（と `.meta`）、`Assets/Scripts/UI/ClubDialogView.ClubSelect.cs`、`Assets/Scripts/UI/ClubDialogView.NewClubhouse.cs`、`Assets/Scripts/UI/ClubDialogView.cs`、`Assets/Scripts/UI/ClubEventView.cs`、`Assets/Scripts/UI/IMatchScene3D.cs`、`Assets/Scripts/UI/MatchScreenView.Broadcast.cs`、`Assets/Scripts/UI/MatchScreenView.Opening.cs`、`Assets/Scripts/UI/MatchScreenView.Overlay.cs`、`Assets/Scripts/UI/MatchScreenView.PostShow.cs`、`Assets/Scripts/UI/MatchScreenView.cs`、`Assets/Scripts/UI/MiniEventSpotlight.cs`、`Assets/Scripts/UI/SkillTrainingView.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Adv/AdvPortraitStudio.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Main3DLoadTest.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Match.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchScene3D.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-062/unity_talk.png`・`unity_clubhouse.png`・`unity_party.png`・`unity_lineup.png`・`unity_duel.png`・`unity_ratings.png`
- したこと：
  - **手順 1（パッチ適用・改行コード統一・コンパイル修正）**：
    - `ai/assets/T-062/T-062.patch` を 20 ファイルへクリーンに適用し、BOM・改行コードを既存ファイルに合わせて統一（`GameRunner.cs`・`AdvCharacter.cs`・`AdvPortraitStudio.cs` は BOM なし・CRLF、ほか 17 ファイルは BOM なし・LF）。
    - 実 Unity でのコンパイル時に `Assets/Scripts/UI/AvatarPhotos.cs`（79・81 行）で `Time.frameCount` が `SoccerClub.Time` 名前空間と衝突する CS0234 エラーが出たため、`UnityEngine.Time.frameCount` に修正してコンパイル成功・新規 2 ファイルの `.meta` を生成。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 3 行を追記。
  - **完了条件 1〜7 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証・目視照合）**：
    1. 替える所の 3D 写真・画質・替えない所の 2D 維持・`SAVE!` 位置：OK
       - 10 選手分の立ち絵・顔テクスチャの自動検査：`cornerOpaque=0`・`badRatio=0`・`flipped=0`・`clippedTop=0`・`clippedBottom=0`・`edgeDark=0`（枠切れなし、上下左右正常、透過背景で黒背景なし、ふちの黒線・白線なし）。
       - 目視確認：日常会話（`unity_talk.png`）、クラブハウス選手詳細（`unity_clubhouse.png`）、季節のパーティ（`unity_party.png`）、スタメン紹介（`unity_lineup.png`）、試合中の勝負の札＋`SAVE!`（`unity_duel.png`：`SAVE!` が左へ 100 ずれて右の勝負の札に重ならないことを確認）、選手評価ボード（`unity_ratings.png`）。あわせて注目選手・ヒーローインタビュー・クラブ選択・潜在スキルの目覚めでも 3D 写真が出ることをスクリーンショットで目視確認。
       - 替えない所：選手とスタッフの会話、監督インタビューがいずれも 2D のまま（絵の種類が混ざらない）であることを目視確認。
    2. 会話とインタビューの口パク：OK
       - 立ち絵 10 人分の口閉じ／口開きテクスチャ比較で `mouthDiffOk=10/10`（口元帯に明確な差分あり）。
       - `unity_talk.png`（左のニコが話し中で口開き・右のこじかは待機）およびヒーローインタビューの `t=0.4s`（口閉じ）vs `t=1.0s`（口開き）で顔領域差分 **`2,132` px** を確認。
    3. 髪型・髪色・装飾の一致：OK
       - メイン画面 3D の `Resources/Load3D/char2_*` が全 11 髪型（`m03, m04, m05, m06, u04, w(=w05), w01, w04, w07, w08, w09`）すべて存在し、`Main3DLoadTest.SpawnMainActor` が `AdvLook.HairStyleFor` / `HairColorIndexFor` を共通使用することを確認。
       - 同一選手（例：ニコの星ヘアピン＆金マッシュが `unity_talk.png`・`unity_clubhouse.png`・`unity_party.png` で一致、こなつのメガネ＆おだんごやえびの髪型が `unity_duel.png` のピッチ上 3D 選手と勝負の札で一致）を目視確認。
    4. 試合途中の撮影による試合 3D への影響なし：OK
       - `MatchPitchStage` で `goal` 場面を描画 → 途中で `Bust` と `Stand` を撮影 → 直後および次フレーム相当で再描画した画像比較で、最大画素差 **`1`〜`4` / 255**（明るさや色の変化なし、試合ライトの復帰正常）。
    5. アウェイ色入れ替えの反映：OK
       - `ナマケモノ・ワンダラーズ(3)` vs `FCカピバラ(1)` で `AwaySwapped=True`。FCカピバラ選手の `Bust` シャツ領域平均 RGB が通常 `(0.65, 0.21, 0.27)`（赤）→ 入れ替え `(0.24, 0.21, 0.19)`（黒）へ変化し、`unity_duel.png` の勝負の札（こなつ）もピッチ上の黒ユニフォームと一致することを目視確認。
    6. 設定 2D 戻し・初期値 3D：OK
       - `main_view_3d`・`match_view_3d` を削除した状態で PlayMode 起動 → `AvatarPhotos.WantsMain3D()=True`・`Enabled=True`・`EnabledInMatch=True`・`Main3DHook.UseMain3D=True`（メイン画面 3D で起動）。
       - `main_view_3d=0` / `match_view_3d=0` で `Enabled=False`・`EnabledInMatch=False` となり、クラブハウス・スタメン紹介が従来の 2D の絵に戻ることをスクリーンショットで目視確認。
    7. 性能・メモリ・テクスチャ数（Unity エディタ PlayMode 実測）：
       - **写真 1 枚にかかる時間**（10 選手計測）：
         - 立ち絵（`Stand`・高さ 999）：初回 **`163.85` ms**（スタジオ初期化込み）、2〜10 枚目平均 **`35.71` ms**・最大 **`48.62` ms**
         - 顔（`Bust`・256×256）：初回 **`24.86` ms**、2〜10 枚目平均 **`16.08` ms**・最大 **`25.65` ms**
       - **スタメン紹介のいちばん長い 1 コマの時間**（`DrawOpening`・1 コマ最大 2 人撮影のフレーム分散）：
         - 描画（Repaint）処理時間：1 コマ目（ボード初回＋2 人撮影）**`23.2` ms**、2 コマ目以降最大 **`2.99` ms**（各コマ `23.2, 2.5, 2.6, 2.6, 2.8, 2.5, 2.7, 2.8, 2.9, 2.8, 2.7, 2.8, 3.0, 2.8` ms）
         - 壁時計の 1 フレーム最大時間：**`109.33` ms**（エディタ非フォーカス変動含む）
       - **クラブハウスで選手を 25 人続けて選んだ前後のメモリとテクスチャ数**（1 人 1 コマずつ選択）：
         - 選択前：メモリ **`2593.97` MB**、Texture2D **`18,068`**
         - 25 人連続選択後：メモリ **`2592.69` MB**、Texture2D **`18,092`**（+24 枚）
         - 同じ 25 人を再選択後：メモリ **`2592.67` MB**、Texture2D **`18,092`**（キャッシュヒット、増加 0）
         - さらに 90 人目まで選択後（上限 80 枚到達）：メモリ **`2601.00` MB**、Texture2D **`18,110`**
         - さらに 25 人追加（115 人目）＋GC/Unload 後：メモリ **`2598.81` MB**、Texture2D **`18,110`**（上限 80 枚で古いものが破棄され、増え続けないことを確認）
  - **後処理**：テスト後に `PlayerPrefs` の `main_view_3d`・`match_view_3d` を元の未設定状態へ戻し、PlayMode を終了したうえで `SampleScene.unity` を保存せず `EditorSceneManager.OpenScene` で開き直し、`isDirty=False`（変更の印 `*` なし）を確認。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Adv]`・`[Match3D]` の警告 0 件。Unity AI Toolkit のアカウント API タイムアウト警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 選手の顔と立ち絵を 3D のキャラで見せる機能を追加`
  - `- メイン画面の初めの設定を 3D に変更`
  - `- 試合の「SAVE!」などの文字が勝負の札に重なるのを修正`
- コミット：`df4939d`（`T-062 選手の顔と立ち絵を 3D の写真に替える。メイン画面の初めの設定も 3D にする`）
- 気になったこと：
  - `T-062.patch` の `Assets/Scripts/UI/AvatarPhotos.cs` で `Time.frameCount` が `SoccerClub.Time` 名前空間と衝突するコンパイルエラー（CS0234）が出たため、`UnityEngine.Time.frameCount` に修正しました。
  - 選手評価ボード（`MatchScreenView.PostShow.cs` の `DrawRatingsBoard`、`unity_ratings.png`）にはもともと顔枠が無い構成のため、試合後の 3D 立ち絵・口パクはヒーローインタビュー画面（`DrawHeroInterview`）でも別途撮影・目視確認しました。

---

## 2026-12-25 T-061 髪型を 6 種増やす（5 → 11 種）。動物の耳の左右の高さをそろえる。試合の全員を本人の髪型で出す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/`（`adv_m04`・`adv_m06`・`adv_u04`・`adv_w04`・`adv_w07`・`adv_w09` の `.fbx`/`.png` と各 `.meta` 計 24 件、`AdvAccessories.bytes` 差し替え）、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Match.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Motion.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchSceneCast.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-061/unity_hair_1.png`・`unity_hair_2.png`・`unity_ears.png`・`unity_match_hair.png`
- したこと：
  - **手順 1（素材配置・パッチ適用・改行コード統一）**：
    - `ai/assets/T-061/` から新髪型 6 種の `.fbx`/`.png`/`.meta`（計 24 件）を `Assets/SoccerLife/Resources/Adv/` に配置し、`AdvAccessories.bytes`（SHA256 `C4CFD5A3…`、既存 `.meta` は維持）を差し替え。Unity リフレッシュ後も全 12 件の `.meta` が `adv_m03.fbx.meta` / `adv_hair_m03.png.meta` と GUID 以外差分 0 件、既存と GUID 重複 0 件、全アセット原本と SHA256 一致を確認。
    - `ai/assets/T-061/T-061.patch` を 4 ファイルへクリーンに適用（`AdvCharacter.cs` は BOM なし・CRLF、`MatchPitchStage.Match.cs`・`MatchPitchStage.Motion.cs`・`MatchSceneCast.cs` は BOM なし・LF を維持）。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **完了条件 1〜7 の確認状況（Unity 6000.3.26f1 実機検証）**：
    1. 新 6 種の見た目・点の有無・髪色 5 色：OK（`unity_hair_1.png`〔`m04` ツンツン・`m06` マッシュ・`u04` 前髪上げ〕・`unity_hair_2.png`〔`w04` ツインテール・`w07` 大きなおだんご・`w09` ウェーブのロング〕を正面・斜め・横・後ろで撮影し、見本と一致・おでこや耳に髪や肌の点なしを目視確認。6 種 × 5 色〔茶・黒・金・赤茶・灰〕すべて distinct `6/6` で塗れることを確認）。
    2. 動物の耳の左右高さ：OK（装飾 8 種 × 髪型 11 ＝ `88/88` メッシュ読み込み完了。猫耳・熊耳・ウサ耳 × 11 髪型の全 33 通りで左右頂点の Y 最小値・最大値・平均値の差がいずれも **`0.000000 m`** で完全一致。`unity_ears.png`〔ツンツンに耳 3 種・正面＆斜め〕でも左右の高さが揃っていることを目視確認）。
    3. 劇での動作と `w04`・`w09` のめり込み確認：OK（`TheaterDirector` で新 6 種すべてを 3 ペアに分けて `date_park_01`〔14/14〕・`daily_cheer_01`〔13/13〕・`story_love_a_02`〔16/16〕で完走確認。`w04` ツインテール・`w09` ウェーブのロングについて、立つ・歩く・座る・うなずく・跳ねるの 5 動作を斜め前・横から撮影して目視確認し、体や腕への大きなめり込みはなし）。
    4. 試合の全員本人髪型・一貫性・劇との一致・切替残留なし：OK（`GameSession` 生成の 5 試合 28 場面で、新 6 種すべて出場〔`6/6`〕、`unity_match_hair.png` でマッシュ・前髪上げ・ツインテール・熊耳ロング等が並ぶゴール場面を目視確認。同一選手〔`Player.Id`〕の見た目一致 `25/25`〔不一致 `0`〕、`TheaterDirector` との一致 `6/6`。場面切替 28 回すべてでアクティブ選手の髪メッシュ・テクスチャ・装飾が期待と完全一致し残留 `0/28`）。
    5. `SetHairStyle` 切替後の輪郭線：OK（1 体のキャラで 11 髪型すべてに連続切替し、`smoothOk=11/11`〔`adv_hair_smooth_<style>`・UV3 全頂点・`_UseSmoothNormal=1`〕・装飾位置合わせ `accRefitOk=11/11` を確認、切替後レンダリングでも輪郭線のちぎれなし）。
    6. 5 試合分の準備時間・場面切替 1 コマ時間・メモリ（Unity エディタ PlayMode・フレーム分割実測、T-059 との比較）：
       - **T-059（参考・髪型 5 種）**：ベースライン `2065.45 MB / 材質 137 / メッシュ 227`、準備 `16〜17 コマ`（1 回最大 `20.5〜31.1 ms`）、場面切替最大 `5.38〜8.05 ms`（全 5 試合最大 `8.05 ms`）、試合中 `2077.66〜2078.08 MB / 材質 237〜242` → 終了後 `2065.22〜2065.54 MB / 材質 137` 一定
       - **T-061（今回・髪型 11 種、エディタ非フォーカス PlayMode フレーム分割実測）**：
         - 試合前ベースライン：メモリ **`2247.17 MB`**、材質 **`123`**、メッシュ `335`
         - 試合 1（FCカピバラ vs アルパカ・ユナイテッド 0-0）：準備 25 コマ（14 体＋11 髪型、ctor `188.0 ms`・合計 `1099.9 ms`・1 回最大 **`381.61 ms`**）、切替最大 **`149.02 ms`**（R0 `tackle_s`）、中 `2300.40 MB / 材質 239 / メッシュ 417` → 後 **`2265.15 MB / 材質 122 / メッシュ 365`**
         - 試合 2（ナマケモノ・ワンダラーズ vs FCカピバラ 2-0）：準備 25 コマ（ctor `324.3 ms`・合計 `734.7 ms`・最大 `324.31 ms`）、切替最大 `56.83 ms`（R0 `goal`）、中 `2297.59 MB / 材質 240 / メッシュ 425` → 後 **`2265.36 MB / 材質 122 / メッシュ 373`**
         - 試合 3（FCカピバラ vs ペンギン・シティFC 1-0）：準備 25 コマ（ctor `151.6 ms`・合計 `450.3 ms`・最大 `151.61 ms`）、切替最大 `25.83 ms`（R0 `goal`）、中 `2297.58 MB / 材質 238 / メッシュ 427` → 後 **`2265.40 MB / 材質 122 / メッシュ 375`**
         - 試合 4（スポルティング・シマエナガ vs FCカピバラ 0-0）：準備 25 コマ（ctor `127.4 ms`・合計 `403.7 ms`・最大 `137.52 ms`）、切替最大 `21.76 ms`（R0 `cut_s`）、中 `2297.86 MB / 材質 242 / メッシュ 435` → 後 **`2265.62 MB / 材質 122 / メッシュ 383`**
         - 試合 5（FCカピバラ vs カワウソ・オリンピック 1-0）：準備 25 コマ（ctor `114.7 ms`・合計 `489.4 ms`・最大 `173.11 ms`）、切替最大 `30.08 ms`（R0 `post`）、中 `2298.06 MB / 材質 243 / メッシュ 440` → 後 **`2265.83 MB / 材質 122 / メッシュ 388`**
         - ※試合 1 後の `+18 MB` は全 11 髪型の使い回し用 `SmoothHairMeshes`・`HairTextures` 等の静的キャッシュ常駐分。試合 1→5 の終了後は**材質 `122` で完全一定**、メモリも `2265.15〜2265.83 MB`（計 `+0.68 MB`）と増え続けない。終了後メッシュの微小増（`365→388`）は未読込の装飾キャッシュ（最大 88 個で頭打ち）が順次追加される分。なお非フォーカス時の OS 省電力影響を含む値で、同期連続計測（2 試合目）では準備最大 `27.00 ms`・切替最大 `10.16 ms` であった。
    7. 「パスからゴール」（14 人、うち装飾あり 5 人）の fps 再計測（装飾なし→あり→なし→あり、各 90 フレーム、エディタ PlayMode）：
       - **実フレーム時間（1 フレーム全体）**：なし(1) `95.5 fps`（`10.472 ms`）→ あり(1) `112.8 fps`（`8.864 ms`）→ なし(2) `108.0 fps`（`9.260 ms`）→ あり(2) `120.6 fps`（`8.289 ms`）
         - **平均**：装飾なし **`101.4 fps`**（`9.866 ms`） ／ 装飾あり **`116.6 fps`**（`8.576 ms`）
       - **3D 描画単独（`SeekMatchScene`＋`TickAndRender`）**：なし(1) `489.3 fps`（`2.044 ms`）→ あり(1) `707.8 fps`（`1.413 ms`）→ なし(2) `698.8 fps`（`1.431 ms`）→ あり(2) `834.7 fps`（`1.198 ms`）
         - **平均**：装飾なし **`575.6 fps`**（`1.737 ms`） ／ 装飾あり **`766.0 fps`**（`1.305 ms`）
       - 交互計測で装飾ありによる低下は見られず、T-060 の `256→168 fps` の差は測定順・エディタ揺らぎによるものと確認。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Adv]`・`[Theater]`・`[Match3D]` の警告も 0 件。Unity AI Toolkit のアカウント API タイムアウト警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 3Dキャラの髪型を6種追加（ツンツン・マッシュ・前髪上げ・ツインテール・大きなおだんご・ウェーブのロング）`
  - `- 3Dキャラの猫耳・熊耳・ウサ耳の左右の高さがずれることがあるのを修正`
- コミット：`63e16ec`（`T-061 髪型を 6 種増やす（5 → 11 種）。動物の耳の左右の高さをそろえる。試合の全員を本人の髪型で出す`）
- 気になったこと：なし

---

## 2026-12-25 T-059 本番の試合画面を 3D に入れ替える（設定で 2D にも戻せる）（作業役）
- 変えたファイル：`Assets/Scripts/Core/GameRunner.cs`、`Assets/Scripts/UI/ClubDialogView.cs`、`Assets/Scripts/UI/IMatchScene3D.cs`（と `.meta`）、`Assets/Scripts/UI/Main3DHook.cs`、`Assets/Scripts/UI/MatchScreenView.Board.cs`、`Assets/Scripts/UI/MatchScreenView.Broadcast.cs`、`Assets/Scripts/UI/MatchScreenView.Scene3D.cs`（と `.meta`）、`Assets/Scripts/UI/MatchScreenView.Ticker.cs`、`Assets/Scripts/UI/MatchScreenView.cs`、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Adv/AdvLook.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Match.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Motion.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchScene3D.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Match3D/MatchSceneCast.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-059/unity_goal.png`・`unity_save.png`・`unity_steal.png`・`unity_replay.png`・`unity_board.png`・`unity_setting.png`
- したこと：
  - **手順 1（パッチ適用・改行コード統一）**：
    - `ai/assets/T-059/T-059.patch`（全 17 ファイル、うち新規 5 ファイル）をクリーンに適用。各ファイルの BOM なし・改行コード（`GameRunner.cs`・`Main3DHook.cs`・`AdvCharacter.cs`・`AdvLook.cs`・`TheaterDirector.cs` は CRLF、その他 12 ファイルは LF）を既存ファイルに合わせて統一し、Unity リフレッシュで新規 5 ファイルの `.meta` を生成。
  - **手順 2（メニュー表示設定の枠はみ出し確認）**：
    - `ClubDialogView.DrawDisplaySettings` の合計高さを計算（見出し 40 + 項目 1〜3 各 88 + 新規項目 4「試合画面（次の試合から）」74 ＝ `378 px`、音量ゲージ込みの残り領域 `422.09 px` 内、`yMax = 775.91 <= Bounds.yMax = 878`）。音量ゲージ込みの実画面（`unity_setting.png`）でも枠内に十分な余白をもって収まることを目視確認（間を詰める調整は不要）。
  - **手順 3（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 1 行を追記。
  - **完了条件 1〜9 の確認状況（Unity 6000.3.26f1・PlayMode で本物の `GameSession`・`MatchScreenView`・`MatchScene3D` を動かして検証）**：
    1. ホーム・アウェイ 1 本ずつの 3D 通し再生・テロップ整合・GOAL!! のタイミング：OK（ホーム試合・アウェイ試合とも `progress 0.0 -> 1.0` 完走。`unity_goal.png` でボールが入ったあと `Goal3DTelopDelay` 後に `GOAL!!` が出ること、`unity_save.png` で `SAVE!` と勝負テロップ・スコア・時計、`unity_steal.png` で短い奪われ場面と勝負テロップが食い違わないことを目視確認）。
    2. 奪われた回の間引き・ボードだけの回の非黒：OK（本物の `GameSession` 55 試合でシュート回 `235/235` 全表示、奪われ 5 回の試合は `13/13` 試合とも 2 回だけ表示。ボードだけの回 6 回すべて輝度検査で非黒 `black=0`、`unity_board.png` でハーフタイムボードの背後に 3D ピッチと選手が映っていることを目視確認）。
    3. 攻撃方向と 20 クラブ全組の色差：OK（ホーム攻撃＝右ゴール〔`unity_replay.png`〕、アウェイ攻撃＝左ゴール〔`unity_save.png`〕。全 20 クラブ 190 組〔ホーム/アウェイ 380 方向〕を `NeedsAwaySwap` で検査した結果、39 方向でアウェイの色入れ替えが発動。入れ替え後も `ColorGap < 0.10` のまま近い組は **15 組**〔いずれも `Color1st == Color2nd` の単色クラブがアウェイ側になった方向〕）：
       - 両方向とも近い（4 組）：`#4 ペンギン・シティFC vs #5 スポルティング・シマエナガ`（0.0176）、`#4 ペンギン vs #20 バク・ドリームス`（0.0264）、`#5 シマエナガ vs #20 バク`（0.0199）、`#18 ラッコ・シーサイド vs #20 バク`（0.0478）
       - 片方向（単色側がアウェイ）のみ近い（11 組）：`#2 アルパカ・ユナイテッド(A) vs #3 ナマケモノ・ワンダラーズ(H)`（0.0770）、`#4 ペンギン(A) vs #9 コアラ・アスレチック(H)`（0.0917）、`#5 シマエナガ(A) vs #9 コアラ(H)`（0.0708）、`#8 レッサーパンダ・ローヴァーズ(A) vs #6 カワウソ・オリンピック(H)`（0.0573）、`#18 ラッコ(A) vs #7 ハリネズミ・ディナモ(H)`（0.0185）、`#20 バク(A) vs #7 ハリネズミ(H)`（0.0832）、`#8 レッサーパンダ(A) vs #11 FCウォンバット(H)`（0.0439）、`#18 ラッコ(A) vs #9 コアラ(H)`（0.0102）、`#20 バク(A) vs #9 コアラ(H)`（0.0202）、`#18 ラッコ(A) vs #19 FCモモンガ(H)`（0.0183）、`#20 バク(A) vs #19 FCモモンガ(H)`（0.0481）。※なお反対方向（2 色持ちがアウェイ）ではすべて色入れ替えにより `0.22〜2.40` へ大きく分離。
    4. 打った人・得点者の見た目一貫性・劇との一致：OK（5 試合 23 回の攻撃主役チェックで同一選手の不一致 `0`、`TheaterDirector` 3 名検証で髪型一致 `3/3`、髪色 `AdvLook.HairColorFor`・装飾 `AdvAccessory.PickFor` 共通）。
    5. 3D リプレイとフルオート：OK（`unity_replay.png` で上下の黒帯・四隅ゴールドかぎ・右上 `REPLAY` 札と 3D スロー再生を目視確認。`ReplayEnabled = false`〔フルオート〕時はリプレイ分だけ試合時間が短縮〔例：`79.44s -> 62.64s`〕）。
    6. 2D/3D 設定切替：OK（初期値 `Wants3D() == true`、`PlayerPrefs=0` で `false`〔2D 試合 `0.0 -> 1.0` 完走・長さも従来どおり `14.40s〜25.20s`〕、`PlayerPrefs=1` で `true` へ復帰）。
    7. PK 戦と試合後の中継：OK（`ラッコ・シーサイド vs FCカピバラ (1-2 PK)` で 3D 通常ラウンド → 2D PK 戦 `progress 0.0 -> 1.0` → `DrawPostShow` 4 ステップまでエラーなく完走）。
    8. 5 試合分の長さ・場面切替最大 1 コマ時間・メモリ＆材質推移（Unity エディタ PlayMode 実測、各試合で 1 コマ 1 人ずつ `Prepare` → 全場面フレーム分割 `Render` → 3 秒未使用で自動 `Close`）：
       - 試合前ベースライン：メモリ **`2065.45 MB`**、材質 **`137`**、メッシュ `227`
       - 試合 1（AWAY バク・ドリームス vs FCカピバラ 3-0）：長さ **`73.55` 秒**、準備 17 コマ（最大 31.1ms）、場面切替最大 **`7.54` ms**、試合中 `2077.98 MB / 材質 239` → 終了後 **`2065.54 MB / 材質 137`**
       - 試合 2（AWAY ナマケモノ・ワンダラーズ vs FCカピバラ 1-1）：長さ **`53.22` 秒**、準備 16 コマ（最大 21.5ms）、場面切替最大 **`5.38` ms**、試合中 `2078.08 MB / 材質 237` → 終了後 **`2065.22 MB / 材質 137`**
       - 試合 3（HOME FCカピバラ vs スポルティング・シマエナガ 3-0）：長さ **`80.13` 秒**、準備 16 コマ（最大 21.2ms）、場面切替最大 **`6.53` ms**、試合中 `2077.69 MB / 材質 242` → 終了後 **`2065.29 MB / 材質 137`**
       - 試合 4（AWAY ハリネズミ・ディナモ vs FCカピバラ 0-0）：長さ **`38.40` 秒**、準備 16 コマ（最大 20.5ms）、場面切替最大 **`8.05` ms**、試合中 `2077.66 MB / 材質 238` → 終了後 **`2065.26 MB / 材質 137`**
       - 試合 5（HOME FCカピバラ vs ラッコ・シーサイド 1-2）：長さ **`66.33` 秒**、準備 16 コマ（最大 21.5ms）、場面切替最大 **`7.44` ms**、試合中 `2077.67 MB / 材質 237` → 終了後 **`2065.25 MB / 材質 137`**
       - 場面切替のいちばん長い 1 コマの時間（全 5 試合最大）：**`8.05` ms**（試合 4 R1 `miss`）。5 回くり返しても終了後のメモリ（`2065.22〜2065.54 MB`）と材質数（**5 回とも `137` 一定**）は増え続けない。
    9. 横長画面（2400×1080）：OK（`MatchScreenView.Scene3D.cs` の `canvas` へ 1920×1080 RenderTexture を `ScaleMode.ScaleAndCrop` で描画し、幅 2400・高さ 1350 に拡大して上下をトリムする構成のため左右の水平画角は広がらず観客席の無い所は映らない。実描画トリム検証でも左右端ピクセルとも `108/108` 非黒で端まで絵があることを確認）。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`・`warningCount: 0`、`[Match3D]`・`[Adv]` の警告も 0 件）
- CHANGES_NEXT.md：`- 試合画面を 3D に変更する機能を追加（表示の設定で 2D にも戻せる）`
- コミット：`0879f25`（`T-059 本番の試合画面を 3D に入れ替える（設定で 2D にも戻せる）`）
- 気になったこと：なし

---

## 2026-12-25 T-060 キャラの装飾8種（メガネ・猫耳・熊耳・ウサ耳・リボン・花・星のヘアピン）を、3Dの劇と試合の3Dのキャラに付ける（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Adv/AdvAccessories.bytes`（と `.meta`）、`Assets/SoccerLife/Resources/Adv/AdvAccessoryTable.csv`（と `.meta`）、`Assets/SoccerLife/Scripts/Adv/AdvAccessory.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Adv/AdvCharacter.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Motion.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-060/unity_acc_1.png`・`unity_acc_2.png`・`unity_match_acc.png`・`unity_bunny_emote.png`
- したこと：
  - **手順 1〜3（1 回目の続きからの確認・後片づけ）**：
    - 1 回目で配置・適用済みの `AdvAccessories.bytes`・`AdvAccessoryTable.csv`（原本と SHA256 完全一致）、`T-060.patch`（`AdvAccessory.cs`・`AdvCharacter.cs`・`TheaterDirector.cs`・`MatchPitchStage.Motion.cs`）、`TheaterTestController.cs`（役者 A・B の装飾 ◀▶ 選択 UI：おまかせ `null` → なし `""` → 8 種、続きの話への引き継ぎ、セーブ非保存）、`CHANGES_NEXT.md` の 1 行、および各ファイルの改行コード・BOM を確認。
    - 1 回目で残っていた一時スクリプト `Assets/SoccerLife/Editor/T060TempBench.cs`（と `.meta`）および `SampleScene` 上の一時 GameObject（`MatchPitchStageRoot`×3）を削除し、Unity を非再生・エラー 0 のクリーンな状態に戻した。
  - **確認用の絵**：
    - `unity_acc_1.png`・`unity_acc_2.png`・`unity_match_acc.png` は 1 回目撮影分（指示役確認済み）を保持。
    - `unity_bunny_emote.png` はタイトル画面（`TitleScreenView`）を完全に閉じた状態で撮り直し、題字の重なりなしで感情の吹き出し（`！`）とウサ耳がはっきり見えることを確認。
  - **完了条件 1〜6 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証）**：
    1. 40 通り（装飾 8 × 髪型 5）の組み合わせと見た目：OK（40/40 メッシュ読み込み完了。`unity_acc_1.png`・`unity_acc_2.png`・`unity_match_acc.png` で位置・左右前後・面の向き・メガネの線越しに目が見えることを目視確認）。
    2. 動きへの追従：OK（`AdvCharacter` の立つ・歩く・座る・うなずく・首を振る・跳ねるの 6 動作、および試合 3D の `gk_dive_l`・`header`・`slide` の 3 動作すべてで `parentOk=True`・`maxLocalErr=0.000000`・`maxDistErr<=0.000095`、頭から離れずに追従）。
    3. 髪色連動と舞台の色味変化：OK（髪色スウォッチ 0 番を使用するのは `ears_cat`・`ears_bear` のみで髪色変更に連動〔`swatch0Diff=1.186`・他スウォッチ `0.0000`〕、ほか 6 種は不変。ベンチの昼・夕方〔`1.000, 0.860, 0.740`〕・夜〔`0.700, 0.750, 0.960`〕および水族館〔`0.880, 0.940, 1.000`〕すべてで体と装飾の `_Color` 差 `0.000000`）。
    4. ウサ耳と感情の吹き出し・会話ウィンドウのかぶり：OK（`unity_bunny_emote.png` で吹き出し `！` との重なり `0.0 px`〔X 方向非重複〕。会話ウィンドウ〔上端 `Y=836/872`〕とウサ耳〔下端 `Y=227.9 / 316.8`〕も大きく離れておりかぶりなし）。
    5. 切り替え・決定性・連続再生・10 回開閉リーク確認：OK
       - ◀▶ 循環：`null`（おまかせ）→ `""`（なし）→ 8 種 → `null`、逆方向ラップも含め正常動作。
       - 同じ名前での決定性：男女とも複数回呼び出しで同一装飾を返すことを確認。
       - 続きの話（`story_love_a_01 → 02`）：明示指定 `("ears_cat", "")` およびおまかせ `(null, null)`（`[,star_pin]`）ともに第 2 話へ同じ装飾のまま引き継ぎ（`match=True`）。
       - 劇を開いて閉じるのを 10 回くり返し（毎回 `Dispose()`＋`UnloadUnusedAssets()`＋`GC.Collect()`）：1 回目〜10 回目まで **`Mesh=157`・`Material=113`・`Texture2D=12299`** で完全に一定（増加 0）。
    6. 「パスからゴール」（14 人）の fps（エディタ PlayMode・90 フレーム計測、同一ステージ・同一フレーム数で比較）：
       - 付ける前（装飾 `0/14` 人）：平均 **`256.1` fps**（1 フレーム平均 `3.905` ms／最大 `24.609` ms）
       - 付けた後（装飾 `5/14` 人：`star_pin`・`flower`×2・`ears_bear`・`ears_cat`）：平均 **`167.9` fps**（1 フレーム平均 `5.955` ms／最大 `41.528` ms）
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`・`warningCount: 0`、`[Adv]`・`[Theater]`・`[Match3D]` の警告も 0 件）
- CHANGES_NEXT.md：`- 3Dの劇と試合（3D）のキャラに、メガネ・動物の耳・髪飾りの装飾を追加`
- コミット：`7762b46`（`T-060 キャラの装飾8種（メガネ・猫耳・熊耳・ウサ耳・リボン・花・星のヘアピン）を、3Dの劇と試合の3Dのキャラに付ける`）
- 気になったこと：なし

---

## 2026-12-25 T-058 試合の3D化の第3段：本番の試合で使う準備（セーブ・枠外・ポスト・短い場面、左へ攻める向き、両クラブの色、場面の選び方）（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Match3D/soccer_motion.bytes`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Motion.cs`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Match.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Match3D/MatchScenePlan.cs`（と `.meta`）、`Assets/SoccerLife/Scripts/Match3D/MatchPitchTestController.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`ProjectSettings/QualitySettings.asset`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-058/unity_save.png`・`unity_post.png`・`unity_miss.png`・`unity_left_goal.png`
- したこと：
  - **手順 1（素材差し替え・パッチ適用）**：
    - `ai/assets/T-058/soccer_motion.bytes`（SHA256 一致確認、場面 5 → 10：`save`・`post`・`miss`・`tackle_s`・`cut_s` 追加）で `Assets/SoccerLife/Resources/Match3D/soccer_motion.bytes` を差し替え。
    - `ai/assets/T-058/T-058.patch` をクリーンに適用（`MatchPitchStage.cs`・`MatchPitchStage.Motion.cs` 更新、`MatchPitchStage.Match.cs`・`MatchScenePlan.cs` 新規作成。いずれも BOM なし・LF に統一、Unity リフレッシュで `.meta` 生成）。
  - **手順 2（デバッグ「ピッチを表示」UI 追加）**：
    - `MatchPitchTestController.cs`（BOM なし・LF 維持）に「左へ攻める：オン／オフ」切り替えを追加（オン時は `ShowMatchScene(id, false)` で出し、`LateUpdate` で `SeekMatchScene` により時刻を進めて終わり＋ホールド後に最初から再生。再生中の切替にも対応）。
    - 場面ボタンを 1 行 5 列の折り返しレイアウト（10 場面なら 2 行、将来増えても自動折り返し）に変更し、画面からはみ出さないようにした。
  - **手順 3（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **手順 4（`ProjectSettings/QualitySettings.asset` 影復元）**：
    - Ultra の影 3 項目を元の値（`shadowResolution: 2`・`shadowCascades: 4`・`shadowDistance: 150`）へ戻した（BOM なし・LF 維持）。
    - Unity でピッチ（`MatchPitchStage`）を開いて閉じたあとも `QualitySettings` が `High(2)`・`4`・`150` のまま変わらないことを確認済み。
  - **手順 5（恋愛の劇の 18 歳以上限定）**：
    - `TheaterTestController.cs`（BOM なし・CRLF 維持）で `RequiresAdultActors` を導入し、きっかけが「恋人になる」「夫婦になる」または関係の段階が「恋人」「夫婦」の全 16 本（`season_christmas_04`・`05`、`story_love_a_01`〜`05`、`date_park_01`・`date_funpark_01`・`date_aquarium_01`・`date_shopping_01`、`story_love_b_01`〜`05`）に `requireAdult` を適用。
    - 役者 A・B を手で選んだ場合も、恋愛の劇では 18 歳未満の指定を 18 歳以上の選手へ置き換えるように変更（役者選択欄にも年齢を表示）。
    - 18 歳以上の男女（または 2 人）がそろわないときは再生せず、台本一覧に理由バー（例：`18歳以上の男女がそろっていないため再生できません。`）を表示するようにした。
    - 18 歳未満を含むクラブ（16 歳男女・17 歳男女・18 歳男女・22 歳男女）で全 16 本を検証：ランダム選出 160 回中 18 歳未満 0 回、手動 18 歳未満指定 80 回中違反 0 回。18 歳未満のみのクラブで 16/16 本ブロック、18 歳以上男性のみのクラブで異性条件 14/14 本ブロックを確認。
  - **完了条件 1〜5 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証、1 回の実行あたり 1〜2 場面に分割し都度 `Dispose()`＋`Resources.UnloadUnusedAssets()` を実施）**：
    1. 新しい 5 場面と既存 5 場面の見た目・動き：OK（`save`〔`unity_save.png`：横っ飛びの手に当たって外へはじく〕、`post`〔`unity_post.png`：バーに当たって `Y=2.09` へ上にはねる〕、`miss`〔`unity_miss.png`：バー `GoalHeight=1.70` の上 `Y=2.48` を越える〕、`tackle_s`〔2.17s〕、`cut_s`〔2.07s〕を見本 `shot_results_preview.mp4` と目視照合し一致。既存場面 `goal`・`header`・`dodge` 等も従来どおり動作）。
    2. 「左へ攻める」全 10 場面の左右反転・看板・ゆがみ・左ネット・手前側：OK（`unity_left_goal.png` および `cut_s` 左攻めを目視確認し、看板文字〔`SL SPORTS`・`SOCCER LIFE`・`GO FOR GOAL!`・`MATCH DAY LIVE`〕が左右逆にならず、体のゆがみなし。左ゴールネットのみ膨らむことを確認：`goal` 左攻め `netL=74.1, netR=0.0`、`header` 左攻め `netL=74.1, netR=0.0`。全 10 場面・全 1,395 フレーム検査で手前側映り込み `negLookZ=0`、`MirrorPose` 対合誤差 `0`）。
    3. アウェイ攻撃の色とホーム観客の盛り上がり：OK（ホーム=青 `emblem=7`・アウェイ=黄 `emblem=10` で、アウェイ攻撃時は攻める側が黄・守る側が青になることを `unity_left_goal.png`・`cut_s` 左攻めで目視確認。アウェイのゴールではホーム観客 `homeCheer=0.000`、ホームのゴールでは `homeCheer=0.850`〔`netR=74.1, netL=0.0`〕を確認）。
    4. `PrepareNextActor()` の事前作成と場面切替待ち時間（エディタ PlayMode 実測）：
       - 作った人数：**`14` 人**
       - 全員を作るのにかかった合計時間：**`176.1` ms**（1 人あたり最大 **`26.6` ms**）
       - 事前作成後の場面切替＋初回描画の待ち時間：初回切替（`goal` 左攻め）**`19.36` ms**、2 回目切替（`goal` 右攻め）**`4.43` ms**（いずれも目標 50ms 以内）。
    5. `MatchScenePlan.Build` の 20 試合分検証（`MatchSimulationManager` で生成）：
       - 奪われた回が 5 回なら 2 回だけ残る：`ShownCount(5) = 2`、20 試合中の該当試合 1/1、全 20 試合で `lostRuleOk = True`。
       - シュートまで行った回は全部残る：**`79 / 79`**（100%）。
       - 同じ試合なら何度呼んでも同じ：**`det = True`**（20/20 試合一致）。
       - 1 試合の場面の合計時間：平均 **`28.47` 秒**・最短 **`13.27` 秒**・最長 **`45.90` 秒**（場面数：平均 `6.30`・最短 `5`・最長 `9`）。内訳：`goal=37, save=25, tackle_s=25, cut_s=22, miss=11, header=4, post=2`。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`・`warningCount: 0`、`[Match3D]` 警告も 0 件）
- CHANGES_NEXT.md：
  - `- 試合の3D化の準備として、セーブ・枠外・ポストなどの場面を追加（デバッグメニューのピッチで見られる）`
  - `- 恋愛の劇の役者を、必ず18歳以上から選ぶように修正`
- コミット：`7a68f18`（`T-058 試合の3D化の第3段：本番の試合で使う準備（セーブ・枠外・ポスト・短い場面、左へ攻める向き、両クラブの色、場面の選び方）`）
- 気になったこと：なし

---

## 2026-12-25 T-057 3Dの劇：デートスポットの舞台4つ（公園・遊園地・水族館・ショッピング）を足す（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/`（`prop_fountain`・`prop_flowerbed`・`prop_teacup`・`prop_popcorn`・`prop_sofa`・`prop_jellytank`・`prop_clothesrack`・`prop_giftbags` の `.fbx`/`.png`、`bg_park_*`・`bg_funpark_*`・`bg_mall_*`・`bg_aquarium`・`floor_funpark`・`floor_mall`・`floor_aquarium`・`floor_interview` の `.jpg` と各 `.meta` 計 60 件、`TheaterSets.csv`・`TheaterScripts.csv`）、`Assets/SoccerLife/Scripts/Theater/TheaterTestController.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-057/unity_love_b_05.png`・`unity_park.png`・`unity_funpark.png`・`unity_funpark_night.png`・`unity_aquarium.png`・`unity_shopping.png`
- したこと：
  - **手順 1（素材配置・CSV 更新・読み込み設定）**：
    - `ai/assets/T-057/` から物 FBX 8 種・物 PNG 8 枚・背景 JPG 10 枚・床 JPG 4 枚・CSV 2 種（計 32 ファイル）を `Assets/SoccerLife/Resources/Theater/` へ配置（全ファイル SHA256 一致確認）。
    - `TheaterSets.csv` は既存 1〜178 行（T-056 までの席角度修正含む）が完全一致することを確認のうえ置き換え（BOM なし・CRLF 維持。インタビューの床を `floor_interview`＋`light_fixed,昼` に更新し、4 舞台を追加して計 13 舞台）。
    - `TheaterScripts.csv` は既存 1〜437 行（29 本）が完全一致することを確認のうえ置き換え（BOM なし・LF 維持。デート確認用 4 本＋`story_love_b_01`〜`05` の計 9 本を追加して全 38 本）。
    - Unity 上で参照アセットから読み込み設定をコピーして再インポートし、`.meta` 差分 0 件を確認（FBX 8 種＝`prop_table.fbx`〔法線 Import〕、物 PNG 6 枚＝`prop_table.png`、`prop_fountain.png`・`prop_teacup.png`＝`prop_locker.png`〔Default/Standalone/Android とも Max Size 2048〕、背景 JPG 10 枚＝`bg_cafeteria_day.jpg`、床 JPG 4 枚＝`floor_cafeteria.jpg`、いずれも新規 GUID）。
  - **手順 2（コード・変更履歴）**：
    - `TheaterTestController.StartScriptInternal`（BOM なし・CRLF 維持）で、舞台が「帰り道」のときは時間帯を `TheaterTimeOfDay.Evening` で始めるように変更（`StartNextEpisode` の連続再生でも 5 話「帰り道」が夕方で始まるように対応。時間帯切り替えボタンおよび「最初から」は従来どおり）。
    - `CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **完了条件 1〜6 の確認状況（Unity 6000.3.26f1 実機検証・目視照合。1 回の実行あたり 1〜3 本に分割し都度 `Dispose()`＋`Resources.UnloadUnusedAssets()` を実施、RenderTexture からタイトル画面の重なりなしで撮影）**：
    1. 新舞台 4 本の再生・見た目・文字向き・面裏返りなし：OK（`date_park_01`〔14/14〕・`date_funpark_01`〔14/14〕・`date_aquarium_01`〔12/12〕・`date_shopping_01`〔10/10〕すべて最後まで再生完了。`unity_park.png`・`unity_funpark.png`・`unity_funpark_night.png`・`unity_aquarium.png`・`unity_shopping.png` を見本 4 枚と目視照合し、配置・色一致、看板文字〔`アイス`・`クレープ`・`ポップコーン`・`ふくや`・`くつの店`・`ざっか店`〕すべて左右正常、面の裏返り・欠けなし）。
    2. 2 人着席・コーヒーカップの隠れと乗り降り：OK（公園ベンチ〔`unity_park.png`〕・遊園地コーヒーカップ〔`unity_funpark.png`〕・水族館ソファ〔`unity_aquarium.png`〕・ショッピング長いす〔`story_love_b_04` step 7 で確認〕すべて 2 人が重ならず自然に着席。コーヒーカップでは腰から下がカップに隠れ前の面を突き抜けず、乗車・降車のジャンプ途中フレーム〔`story_love_b_03` step 6・`date_funpark_01` step 8〜11〕でも大きなめり込みなしを目視確認）。
    3. 光固定（水族館・インタビュー）と他舞台の時間帯変化：OK（水族館は昼/夕/夜で最大画素差 `0 / 1`・`tintEqual=True`、インタビューは最大画素差 `0 / 0`・`tintEqual=True` で光・色不変。一方、公園・遊園地〔`unity_funpark_night.png`〕・ショッピング〔最大画素差 `110 / 174`〕は従来どおり昼・夕方・夜で変化）。
    4. インタビュー「カメラ：寄る」の床：OK（`FocusActor` で寄った画面を撮影・目視確認し、下端の床が暗い紺〔`RGBA(0.153, 0.157, 0.192)`〕でボードになじみ目立たないことを確認）。
    5. 既存劇 2 本の回帰確認：OK（`relation_friend_01`〔15/15〕・`daily_meeting_01`〔12/12〕ともにエラー・警告なく従来どおり完了）。
    6. `story_love_b` 5 話連続再生・全 38 本読み込み・帰り道の夕方開始：OK（`TheaterDirector.LoadScripts()` で全 38 本が `[Theater]` 警告 0 件で読み込み完了。`TheaterTestController` で `story_love_b_01 → 02 → 03 → 04 → 05 → 一覧` を連続再生し、全 5 話とも同じ 2 人〔名前・性別・髪型一致〕・早送り維持・各話の「前回：〇〇」表示を確認、5 話終了後に `IsPickerOpen=True`・`ActiveDirector=null` で一覧へ復帰。帰り道の `daily_road_01` および `story_love_b_05`〔プロポーズ場面 `unity_love_b_05.png` を撮影〕がいずれも `Evening` で始まり、時間帯切替も動作することを確認）。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Theater]` 警告 0 件。Unity AI Toolkit のアカウント API タイムアウト警告 1 件のみ）
- CHANGES_NEXT.md：
  - `- 3Dの劇に、恋人から夫婦になるまでの続きものの話を5話追加`
  - `- 3Dの劇に、デートスポットの舞台（公園・遊園地・水族館・ショッピング）を追加`
- コミット：`84e411a`（`T-057 3Dの劇：デートスポットの舞台4つ（公園・遊園地・水族館・ショッピング）を足す`）
- 気になったこと：
  - `TheaterTestController.PickActorsFromSquad` の 18 歳以上条件（`requireAdult`）は現在 `script.Trigger == "恋人になる"` のみ対象で、`story_love_b` の `Trigger == "夫婦になる"` には掛かっていません（`Condition == "異性"` は掛かります）。今回コードの変更範囲外のため未変更ですが、デバッグのランダム選出でも 18 歳以上にする場合は調整をご検討ください。

---

## 2026-12-25 T-056 端末確認の直し：試合の動き（キーパー・カメラ・カットのあと）と、3Dの劇（席の向き・最初から場面にいる）（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Match3D/soccer_motion.bytes`、`Assets/SoccerLife/Resources/Theater/TheaterSets.csv`、`Assets/SoccerLife/Scripts/Match3D/MatchPitchStage.Motion.cs`、`Assets/SoccerLife/Scripts/Match3D/SoccerPoseRig.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterDirector.cs`、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-056/unity_gk.png`・`unity_dribble.png`・`unity_after_cut.png`・`unity_seat.png`
- したこと：
  - **手順 1（差し替え・パッチ適用）**：
    - `ai/assets/T-056/soccer_motion.bytes`（SHA256 一致確認）と `TheaterSets.csv`（食堂・会議室・医務室の席の角度 5 か所のみ変更、BOM なし・CRLF 維持）を差し替え。
    - `ai/assets/T-056/T-056.patch` を 4 ファイル（`MatchPitchStage.Motion.cs`・`SoccerPoseRig.cs`〔BOM なし・LF 維持、`ai/assets/T-056/` 内の同名ファイルと完全一致〕、`TheaterDirector.cs`・`TheaterSet.cs`〔BOM なし・CRLF 維持〕）へクリーンに適用。
  - **手順 2（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 3 行を追記。
  - **完了条件 1〜6 の確認状況（Unity 6000.3.26f1・PlayMode 実機検証。1 回あたり 1〜2 本に分割し都度 `Dispose()`＋`Resources.UnloadUnusedAssets()` を実施、RenderTexture からタイトル画面の重なりなしで撮影）**：
    1. キーパー接地・影の位置：OK（「パスからゴール」横っ飛びのあと `unity_gk.png` でキーパーの体が芝に付き、横になり大きくなった丸影が頭と腰の中点の真下に出ていることを目視確認。走る人〔`unity_dribble.png`〕・スライディングの人〔「ドリブルを奪う」`t=1.5s`〕の影も体の真下に出ることを確認）。
    2. ドリブルの顔とカメラ：OK（「パスからゴール」ドリブル中〔`unity_dribble.png`〕・「ドリブルを奪う」・「かわして抜く」の 3 場面とも斜め前カメラでドリブルする人の両目がはっきり見えることを目視確認。全フレーム解析で観客席の無い手前側が映るフレーム `negLookZ = 0`、ドリブル系 3 場面でカメラの急な飛び `cuts = 0`〔「パスからゴール」のカットはゴール後の喜びシーン切替 1 回のみ〕を確認）。
    3. カット後の流れ：OK（「ドリブルを奪う」〔`dur=5.57s`、`unity_after_cut.png`〕・「パスを切る」〔`dur=5.37s`〕とも後半の表情に `smile`/`sparkle` が出ず、味方がボールを拾ってドリブルし全員が走って試合を続けることを目視確認。最小選手間距離 `1.007`／`0.854`、最大 1 コマ向き変化 `19.0°`／`16.0°` ですり抜けや急な向き変化なし）。
    4. 食堂などの席の向き：OK（`story_love_a_02`〔`unity_seat.png`〕および `story_love_a_04` で右の席に髪型 `w01` のボブを座らせて確認し、両目と口がはっきり見え、いすや机へのめり込みが無いことを目視確認。医務室の丸いす〔`daily_medical_01`〕および会議室の長机〔`daily_meeting_01`〕でも自然に着席しめり込みが無いことを確認）。
    5. 劇開始時の初期配置と待ち時間：OK（全 5 本で開始瞬間にキャラが場面におり〔座る台本では着席済み〕、`t=0.4s` で Action 継続 → `t=0.6s` で最初のセリフへ移行することを確認。開始時の待ち時間〔エディタ PlayMode 実測〕は、`story_love_a_02` が ctor `167.8 ms`・Recap 終了後の初期配置 `13.8 ms`、`story_love_a_04` が ctor `29.9 ms`・Recap 後配置 `1.6 ms`、`daily_medical_01` が `285.6 ms`、`daily_cheer_01` が `51.5 ms`、`relation_friend_01` が `153.8 ms`、`season_hanami_01` が `78.7 ms`〔初回キャッシュなし単体で `470.3 ms`〕で、長く固まることはなし）。
    6. 操作・途中入退場・全 29 本読み込み：OK（`TheaterDirector.LoadScripts()` で全 29 本が警告 0 で読み込み完了。`daily_talk_01` の途中登場〔step 4〕はワープせず歩いて登場し 13/13 完了。`TheaterTestController` 経由の `daily_talk_02` で「早送り」「最初から」「閉じる」および途中退場〔step 12〕を含む完了後の一覧戻りがすべて従来どおり動作することを確認）。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`warningCount: 0`、`[Match3D]`・`[Theater]` の警告も 0 件）
- CHANGES_NEXT.md：
  - `- 試合（3D）の動きで、キーパーが浮いて見える所と、ドリブルのカメラ、ボールを奪ったあとの流れを調整`
  - `- 3Dの劇で、食堂などに座った人の顔が隠れないように向きを調整`
  - `- 3Dの劇が始まるとき、キャラクターが最初から場面にいるように変更`
- コミット：`d1f77f9`（`T-056 端末確認の直し：試合の動き（キーパー・カメラ・カットのあと）と、3Dの劇（席の向き・最初から場面にいる）`）
- 気になったこと：なし

---

## 2026-12-25 T-053 3Dの劇：舞台4つ（会議室・医務室・帰り道・インタビュー）を足し、試合後のインタビュー画面の後ろを会社の名前が並ぶボードにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/`（会議室 `prop_meettable`・`prop_meetchair`・`prop_monitor`・`bg_meeting_*`・`floor_meeting`、医務室＆帰り道 `prop_bed`・`prop_partition`・`prop_stool`・`prop_medshelf`・`prop_railing`・`prop_streetlamp`・`prop_streetlamp_glow`・`bg_medical_*`・`bg_road_*`・`floor_medical`・`floor_road`、インタビュー `bg_interview`・`prop_mic` の各素材および `.meta`、`TheaterSets.csv`・`TheaterScripts.csv`）、`Assets/SoccerLife/Scripts/Theater/TheaterSet.cs`、`Assets/Resources/MainScreen/bg_interview.jpg`（と `.meta`）、`Assets/Scripts/UI/MatchScreenView.PostShow.cs`、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-053/unity_meeting.png`・`unity_medical.png`・`unity_road_evening.png`・`unity_road_night.png`・`unity_interview.png`・`unity_hero2d.png`
- したこと：
  - **手順 1（素材配置・CSV 更新）**：
    - `ai/assets/T-053/`・`T-054/`・`T-055/` から FBX 11 種・PNG 11 種・背景 JPG 10 枚・床 JPG 3 枚を `Assets/SoccerLife/Resources/Theater/` へ配置し、`bg_interview.jpg` を `Assets/Resources/MainScreen/` にも配置。
    - `TheaterSets.csv` は先頭 103 行（T-052 までの 5 舞台）が完全一致することを確認のうえ、4 舞台追加版（計 9 舞台、BOM なし・CRLF 維持）に更新。
    - `TheaterScripts.csv` は `ai/assets/T-053/TheaterScripts.csv` に T-052 の `daily_locker_01` が含まれていなかったため、現行の 25 本（`daily_locker_01` 含む）を残した末尾に新規 4 本（`daily_meeting_01`・`daily_medical_01`・`daily_road_01`・`daily_interview_01`）を追記し、仕様どおり計 29 本とした（BOM なし・LF 維持）。
  - **手順 2（読み込み設定）**：Unity 上で参照アセットから設定をコピーして再インポートし、`.meta` 差分 0 件を確認（FBX 11 種は `prop_table.fbx`〔法線 Import〕、物 PNG 11 種は `prop_table.png`、背景 JPG 10 枚は `bg_cafeteria_day.jpg`、床 JPG 3 枚は `floor_cafeteria.jpg`、`Assets/Resources/MainScreen/bg_interview.jpg` は `bg_locker_room.png` とそれぞれ同一設定・新規 GUID）。
  - **手順 3（パッチ適用）**：`ai/assets/T-054/T-054.patch`（`TheaterSet.cs`、BOM なし・CRLF 維持）および `ai/assets/T-055/interview2d.patch`（`MatchScreenView.PostShow.cs`、BOM なし・LF 維持）をクリーンに適用。
  - **手順 4（変更履歴）**：`CHANGES_NEXT.md`（BOM あり・LF 維持）に指定の 2 行を追記。
  - **完了条件 1〜7 の確認状況（Unity 6000.3.26f1 実機検証・目視照合。1 回の実行あたり 1〜2 本に分割し都度 `Dispose()`＋`Resources.UnloadUnusedAssets()` を実施、タイトル画面が重ならない状態で撮影）**：
    1. 台本 4 本の再生・配置・文字向き・面裏返りなし：OK（`daily_meeting_01`〔12/12〕・`daily_medical_01`〔12/12〕・`daily_road_01`〔12/12〕・`daily_interview_01`〔9/9〕すべて最後まで再生完了。モニターの文字〔`次の試合の分析`・`58%`・`パス`・`走力`・`守備`〕およびボードの文字〔`ドスコイ運送`・`モグモグ製パン`・`コツコツ銀行`・`ゴクゴク牧場`・`SOCCER LIFE`・`MATCH DAY LIVE`・`SL SPORTS`〕すべて左右正常、面の裏返り・欠けなし）。
    2. 会議室・医務室の着席と空き席 2 人着席：OK（会議室の長机左右のいす 2 脚、医務室のベッド 2 席および丸いすで着席を確認。お尻が座面に付き、いすの背や机へのめり込み・2 人着席時の重なりなし）。
    3. 帰り道の街灯の明かり：OK（夜に `prop_streetlamp_glow` が明るく見え、背景の光のにじみと位置一致〔丸影なし〕。昼と夕方も不自然に光りすぎないことを 3 時間帯すべて目視確認）。
    4. インタビューの舞台：基本カメラ（`unity_interview.png`・会話ウィンドウ付き）では 2 人の顔とマイクが会話枠に隠れず、画面の下と左右に床やボードの切れ目は一切見えない。ただし **「カメラ：寄る」を使った場合**、画面下端（高さ約 50〜60px 付近）にボードの下端と床タイル（`floor_meeting`）の境目がわずかに見え、会話ウィンドウ左右の隙間に露出する（`気になったこと` にも記載）。
    5. 笑顔の口の拡大確認：OK（インタビュー舞台の基本および「カメラ：寄る」の笑顔の口を拡大クロップして確認し、口の中に線や点は見えず前髪への顔はみ出しもなし。`_DepthPush` は現行値 `0.015f` のままで変更なし）。
    6. 試合後の中継（2D）：OK（PlayMode で `GameSession` により試合結果を生成し `MatchScreenView.DrawPostShow` 全 4 場面を 1920×1080 で撮影・目視確認。step 1 ヒーローインタビュー〔`unity_hero2d.png`〕・step 2 監督インタビューで後ろがボード＋黒 22% となり、問い・答え・名札の文字が読みやすい。step 0 選手評価・step 3 順位表は従来どおりピッチ背景。横長 2400×1080 では `HorizontalEdgeInset = 240` により `canvas = Rect(-240, 0, 2400, 1080)` へ `ScaleMode.ScaleAndCrop` で描画し `OpDim(0.22f)` も同範囲を覆うため端まで埋まることを確認）。
    7. 既存劇 2 本の回帰確認：OK（`season_hanami_01` の夜〔17/17・ちょうちんの明かり点灯を目視確認〕・`daily_cheer_01`〔13/13〕ともにエラー・警告なく従来どおり完了）。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`warningCount: 0`、`[Theater]` の警告も 0 件）
- CHANGES_NEXT.md：
  - `- 3Dの劇に、会議室・医務室・帰り道・インタビューの舞台を追加`
  - `- 試合後のヒーローインタビューと監督インタビューに、会社の名前が並ぶボードの背景を追加`
- コミット：`8f83dcc`（`T-053 3Dの劇：舞台4つ（会議室・医務室・帰り道・インタビュー）を足し、試合後のインタビュー画面の後ろを会社の名前が並ぶボードにする`）
- 気になったこと：
  - `ai/assets/T-053/TheaterScripts.csv` には T-052 の `daily_locker_01` が抜けて 28 本になっていたため、現行の 25 本に新規 4 本を足して計 29 本としています。
  - インタビューの舞台で「カメラ：寄る」を使うと、画面下端に高さ約 50〜60px ほどボードの下端の切れ目（床のタイル `floor_meeting` との境目）が見えます（基本カメラでは見えません）。必要であればボードの `y` 位置か幅を少し下方向へ広げる調整をご検討ください。

---

## 2026-12-25 T-052 3Dの劇：舞台「ロッカールーム」（ロッカー・長いす・作戦ボード）を足し、デバッグの劇で見られるようにする（作業役）
- 変えたファイル：`Assets/SoccerLife/Resources/Theater/`（`prop_locker`・`prop_longbench`・`prop_tacticboard` の `.fbx`/`.png`、`bg_locker_day`・`_evening`・`_night`、`floor_locker` の `.jpg` と各 `.meta`、`TheaterSets.csv`・`TheaterScripts.csv`）、`CHANGES_NEXT.md`、`ai/STATUS.md`、`ai/TASKS.md`、`ai/assets/T-052/unity_locker_day.png`・`unity_locker_evening.png`・`unity_locker_night.png`（コードは未変更）
- したこと：
  - **手順 1・2（素材・CSV・読み込み設定の確認）**：
    - 1 回目で配置済みの FBX 3 種・PNG 3 種・JPG 4 種・CSV 2 種（計 12 ファイル）が `ai/assets/T-052/` の原本と SHA256 完全一致であることを確認（CSV 2 種は BOM なし維持、`TheaterScripts.csv` は計 25 本）。
    - `.meta` の読み込み設定を比較確認：FBX 3 種は `prop_table.fbx.meta` と同一（法線 `normalImportMode: 0`〔Import〕）、`prop_longbench.png`・`prop_tacticboard.png` は `prop_table.png.meta` と同一、`prop_locker.png` は Default／Standalone／Android すべて `maxTextureSize: 2048`、背景 3 枚は `bg_cafeteria_day.jpg.meta` と同一、床 1 枚は `floor_cafeteria.jpg.meta` と同一（いずれも新規 GUID）。
  - **手順 3（変更履歴）**：`CHANGES_NEXT.md`（BOM あり維持）に指定の 1 行が入っていることを確認。
  - **確認用の絵 3 枚の撮り直し**：`TheaterSet` の RenderTexture（1920×1080 MSAA 4x）から、`daily_locker_01` のステップ 8（A が作戦ボードの前でセリフを話し、B が長いすに座っている場面）を昼・夕方・夜で撮影し、`ai/assets/T-052/unity_locker_day.png`・`unity_locker_evening.png`・`unity_locker_night.png` に保存（タイトル画面の重なりなし）。
  - **完了条件 1〜6 の確認状況（Unity 6000.3.26f1 実機検証・目視照合）**：
    1. 最後まで再生でき一覧に戻る＆昼・夕方・夜の切替：OK（`daily_locker_01` を全 17/17 ステップ最後まで再生完了〔セリフ 7 回・最長 19 字・結果「ハルトとミオは作戦の話で盛り上がった」〕。`TheaterTestController` で結果タップ後に `IsPickerOpen = True`・`ActiveDirector = null` で一覧へ戻ることを確認。昼・夕方・夜で窓の外と部屋の色が変わることを 3 枚の画像で目視確認）。
    2. 配置・文字の向き・面裏返りなし：OK（左にロッカー・右に作戦ボード。ロッカー番号は左から `5`・`10`・`7`・`11`、ユニフォームの `10`、作戦ボードの矢印いずれも左右正常。面の裏返り・欠けなし）。
    3. 長いすの着席と 2 人目の空き席確認：OK（着席した役のお尻が座面にぴったり付き浮き・埋まりなし。長いすの 2 席に 2 人同時に座る確認も実施し、2 人とも座面に自然に接地して互いに重ならないことを目視確認）。
    4. 頭のかぶりなし：OK（作戦ボード前の立ち役の頭でボードの絵の大部分が隠れず、座った役の顔も隠れないことを目視確認）。
    5. 長いすの席と立ち位置の調整：調整不要（`TheaterSets.csv` の指示役の数値のままで問題なし）。
    6. 既存劇 2 本の回帰確認：OK（`relation_friend_01`〔15/15 完了〕・`daily_cheer_01`〔13/13 完了〕ともにエラー・警告なく最後まで再生完了）。
- Unity Console のエラー：0 件（`Unity_GetConsoleLogs` で `errorCount: 0`、`[Theater]` の警告も 0 件）
- CHANGES_NEXT.md：`- 3Dの劇に、ロッカールームの舞台を追加`
- コミット：`54a9a9d`（`T-052 3Dの劇：舞台「ロッカールーム」（ロッカー・長いす・作戦ボード）を足し、デバッグの劇で見られるようにする`）
- 気になったこと：なし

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
