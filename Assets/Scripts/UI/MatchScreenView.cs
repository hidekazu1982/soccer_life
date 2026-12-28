using System.Collections.Generic;
using System.Globalization;
using BigInteger = System.Numerics.BigInteger;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 試合日にメイン画面から切り替える、10回抽選の再生画面（Figma game2）。
    /// ホームは左、アウェイは右。攻撃側を左に置いた配置が基準で、アウェイの攻撃では左右を反転する。
    /// 左から 1〜3 が攻撃側（3 がシュートを打つ）、4〜6 が守備側（6 が GK）。
    /// 上端には自クラブのピッチ上の 11 人を並べ、交代があったらその回から入った選手に切り替える（Figma game の eleven）。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        // 攻撃側が左のときの 1〜6 の位置（character3 の 244 角の左上）。
        static readonly Vector2[] SlotOrigins =
        {
            new Vector2(273f, 710f),
            new Vector2(436f, 635f),
            new Vector2(605f, 710f),
            new Vector2(937f, 635f),
            new Vector2(1104f, 710f),
            new Vector2(1269f, 635f)
        };
        const int ShooterSlot = 2;

        /// <summary>
        /// 版 1.83：攻撃側の index 番目（ボールを持った順）の位置。最後に持つ人（シュートを打つ人）が一番前（ShooterSlot）、
        /// 最初の持ち主が一番後ろ。以前は最初の持ち主が一番前だった。
        /// </summary>
        static int AttackerSlot(int index, int count)
        {
            count = Mathf.Clamp(count, 1, 3);
            return ShooterSlot - Mathf.Clamp(count - 1 - index, 0, ShooterSlot);
        }
        const int FirstDefenderSlot = 3;
        const int GoalkeeperSlot = 5;
        const float FrameSize = 244f;
        // 244 角（2048 キャンバスの 0.119 倍）の中で、シート 811x999 が占める位置。
        const float SheetLeft = 25.26f;
        const float SheetTop = 5.48f;
        const float SheetWidth = 193.2f;
        const float SheetHeight = 238f;
        // 名前は 24px、244 角の中心の下（中心 x +122、中心 y +254.5）。
        const float NameCenterX = 122f;
        const float NameCenterY = 254.5f;
        // ボール 50 角。3 の選手の足元（3 の左上から +138, +194）。
        const float BallSize = 50f;
        static readonly Vector2 BallAtFeet = new Vector2(138f, 194f);
        // 体の中心（ボールを当てる位置）。244 角の左上から。
        static readonly Vector2 BodyCenter = new Vector2(122f, 125f);
        // home_emblem（179:345 / 179:347）。上端に 11 人を並べたので下へずらした。左右の高さは 229 にそろえる。
        static readonly Rect HomeEmblem = new Rect(32f, 229f, 293f, 220f);
        static readonly Rect AwayEmblem = new Rect(1597f, 229f, 293f, 220f);
        // score（179:372）。ホームは右端 930、「-」は中心 960、アウェイは左端 990。上端 266、高さ 155、128px。
        const float ScoreCenterY = 266f + 155f * 0.5f;

        // eleven（203:78）。160 角のカードを 40,32 から 168 間隔で 11 枚。地は #D9D9D9。
        // カードの中は character3（244 角）を左へ 41 ずらして上をそろえ、カードの外は切る。名前は 20px、中心 y 206。
        const float ElevenLeft = 40f;
        const float ElevenTop = 32f;
        const float ElevenCard = 160f;
        const float ElevenStep = 168f;
        const float ElevenFrameShift = -41f;
        const float ElevenNameCenterY = 206f;
        const float ElevenNameHeight = 24f;
        const int ElevenNameFont = 20;
        const int ElevenNameMinFont = 12;
        // 顔に使う横歩きのコマ（Figma は side_walk_06）。
        const int ElevenWalkFrame = 5;
        static readonly Color ElevenCardColor = new Color(0xD9 / 255f, 0xD9 / 255f, 0xD9 / 255f, 1f);
        const float ScoreHeight = 155f;
        // 試合後の画面で、背景の絵に重ねる色の濃さ。
        const float BoardOverlayAlpha = 0.78f;
        // 観客席のもやの濃さ。bg_match_stands に焼き込んだ値（make_bg.py の HAZE_A）と同じにする。
        const float StandsHaze = 0.30f;

        const float WalkFrameSeconds = 0.1f;
        // 版 2.07：テンポが速すぎたので 2 → 3（試合の動き・演出がすべて 1.5 倍の長さになる。1 単位はおよそ 3 秒）。
        const float MatchLengthScale = 3f;
        // 版 2.00：ゴール速報と得点者テロップを入れるため 2 → 2.6 に延ばした（ゴール 1 本で約 1.2 秒長くなる）。
        const float GoalRoundWeight = 2.6f;

        // 1 回の抽選の中の時間割（単位は「回」。ゴールの回は 2 回分の長さがある）。
        const float BuildUpEnd = 0.30f;
        const float FirstLossAt = 0.08f;
        const float LossSeconds = 0.06f;
        const float ShotEnd = 0.50f;
        const float ShotFlashUnits = 0.04f;
        const float ShotFlashAlpha = 0.45f;
        const int ShotTrailCount = 5;
        const float ShotTrailStep = 0.02f;
        const float ShotTrailAlphaMax = 0.35f;
        const float ShotTrailAlphaMin = 0.07f;
        const float ShotTrailScaleMax = 1f;
        const float ShotTrailScaleMin = 0.6f;
        const float SettleEnd = 0.65f;
        const float BounceEnd = 0.80f;
        // ポスト（バー）と枠外の到達点（1920×1080 の GoalTarget からのずれ。field.png のクロスバー実測 y=585 基準）。
        const float PostRise = 185f;
        const float WideRise = 250f;
        const float WideReach = 60f;
        const float WideFlyOut = 400f;
        const float ScorePopLength = 0.5f;
        // チャンスの切り替わりのトランジション（版 1.59、タメは版 1.61）。回の終わりに TransitionUnits かけて幕が左から覆い、
        // 覆いきったまま TransitionHold だけ止めてエンブレムを見せ、次の回の最初の TransitionUnits で右へ抜ける。
        // 単位は回の進み（1 回＝1、ゴールの回＝2。どちらにもタメの分 TransitionHold を足す）。1 単位はおよそ 2 秒。
        const float TransitionUnits = 0.12f;
        const float TransitionHold = 0.30f;
        const float TransitionTilt = -12f;
        const float TransitionEdge = 26f;

        GUIStyle _title;
        GUIStyle _score;
        GUIStyle _body;
        GUIStyle _row;
        GUIStyle _scoreRight;
        GUIStyle _name;
        GUIStyle _elevenName;
        GUIStyle _bigScore;
        GUIStyle _bigScoreLeft;
        GUIStyle _bigScoreRight;
        Font _font;
        Vector2 _statsScroll;
        Texture2D _field;
        Texture2D _stands;
        Texture2D _standsTint1;
        Texture2D _standsTint2;
        // スタンドのサポーターの色。ホームクラブのユニフォーム（1st シャツ、2nd パンツ）。
        UniformKit _standsKit = new UniformKit(new Color32(0xFF, 0x17, 0x00, 255), new Color32(0xFF, 0x17, 0x00, 255), new Color32(0xFF, 0x17, 0x00, 255));
        Texture2D _ball;
        Texture2D _ballFallback;
        readonly AvatarLibrary _avatars = new AvatarLibrary();
        readonly Dictionary<string, AvatarFrames> _figures = new Dictionary<string, AvatarFrames>();
        // 版 2.12：シュートを打つ人のシュートのコマ（キーは _figures と同じ）。
        readonly Dictionary<string, Texture2D[]> _shootFrames = new Dictionary<string, Texture2D[]>();
        string _figureKey;

        public static float Duration(Fixture fixture, float daySeconds)
        {
            var events = fixture != null && fixture.Result != null ? fixture.Result.Events : null;
            if (events == null || events.Count == 0) return daySeconds * MatchLengthScale;
            // 3D の場面は動きの速さが決まっているので、曜日で速さを変えない。
            if (Use3D) return Scene3DDuration(fixture.Result);
            float weight = 0f;
            for (int i = 0; i < events.Count; i++)
                weight += RoundWeight(events, i);
            // PK 戦があれば、その長さ（回の単位）を足す。
            weight += PenaltyWeight(fixture.Result);
            return daySeconds * MatchLengthScale * (weight / Mathf.Max(1, events.Count));
        }

        // 場面が出てから、タップを受け付けるまで（秒）。前の場面のタップで飛ばないように。
        const float SkipGuardSeconds = 0.2f;
        // 飛んだ先が、計算の丸めで場面の終わりの手前に残らないように足す分（秒）。
        const float SkipMarginSeconds = 0.005f;

        /// <summary>
        /// 画面タップで飛ばす先（T-103）。elapsed と戻り値は試合の頭からの秒。
        /// 交代の場面はプレーの頭、ゴールのリプレイはその終わりへ。どちらでもないときは -1。
        /// </summary>
        public static float SkipTarget(Fixture fixture, float elapsed, float daySeconds)
        {
            var result = fixture != null ? fixture.Result : null;
            var events = result != null ? result.Events : null;
            if (events == null || events.Count == 0 || elapsed < 0f) return -1f;
            float total = Duration(fixture, daySeconds);
            float weight = PenaltyWeight(result);
            for (int i = 0; i < events.Count; i++) weight += RoundWeight(events, i);
            if (total <= 0f || weight <= 0f) return -1f;

            float unitSeconds = total / weight;
            float units = elapsed / unitSeconds;
            float start = 0f;
            for (int i = 0; i < events.Count; i++)
            {
                float length = RoundWeight(events, i);
                if (units >= start + length)
                {
                    start += length;
                    continue;
                }

                float from;
                float to;
                if (!SkippablePart(events, i, units - start, out from, out to)) return -1f;
                if ((units - start - from) * unitSeconds < SkipGuardSeconds) return -1f;
                return Mathf.Min((start + to) * unitSeconds + SkipMarginSeconds, total);
            }

            return -1f;
        }

        /// <summary>回の中の units が、飛ばせる場面（交代・リプレイ）の中なら true と、その始まりと終わり。</summary>
        static bool SkippablePart(List<DuelEvent> events, int round, float units, out float from, out float to)
        {
            float play = GoalRoundWeight;
            from = 0f;
            to = 0f;
            if (Use3D)
            {
                to = SubstitutionWeight3D(events, round);
                if (units < to)
                {
                    from = SubstitutionLead3D(events, round);
                    return true;
                }

                if (SceneId3D(events, round).Length == 0) return false;
                play = to + SceneWeight3D(events, round);
            }

            float replay = ReplayWeightOf(events[round]);
            from = play;
            to = play + replay;
            return replay > 0f && units >= from && units < to;
        }

        /// <summary>飛ばせる場面の間、下の真ん中に小さく出す文字。</summary>
        void DrawSkipHint(float centerY, float alpha)
        {
            EnsureBroadcast();
            Label(new Rect(660f, centerY - 20f, 600f, 40f), "タップでスキップ", _bcClub, new Color(1f, 1f, 1f, 0.85f * alpha));
        }

        public void Draw(Fixture fixture, float progress, Club viewer, Font font)
        {
            EnsureStyles(font);
            EnsureArt();
            _bcReplay = false;
            if (fixture != null) RememberFixture(fixture);
            if (fixture != null && fixture.Home != null) _standsKit = AvatarLibrary.Kit(fixture.Home.EmblemIndex);
            GUI.color = Color.white;

            var result = fixture != null ? fixture.Result : null;
            var events = result != null ? result.Events : null;
            if (events == null || events.Count == 0)
            {
                DrawField(true);
                DrawHeader(fixture, 0, 0, false, false, 0f);
                return;
            }

            // PK 戦があれば、試合の 10 回のあとに続けて見せる。
            float penaltyWeight = PenaltyWeight(result);
            if (penaltyWeight > 0f)
            {
                float matchWeight = 0f;
                for (int i = 0; i < events.Count; i++)
                    matchWeight += RoundWeight(events, i);
                float share = matchWeight / (matchWeight + penaltyWeight);
                if (progress >= share)
                {
                    float penaltyUnits = share >= 1f ? penaltyWeight : (progress - share) / (1f - share) * penaltyWeight;
                    DrawPenalty(fixture, result, viewer, penaltyUnits);
                    GUI.color = Color.white;
                    return;
                }

                progress = share <= 0f ? 1f : progress / share;
            }

            int round;
            float local;
            if (progress <= 0f)
            {
                round = 0;
                local = 0f;
            }
            else
            {
                Locate(events, progress, out round, out local);
            }

            var duel = events[round];
            bool attackLeft = duel.AttackClub == fixture.Home;
            float units = local * RoundWeight(events, round);
            if (Use3D)
            {
                DrawScene3D(fixture, result, events, round, units, progress);
                GUI.color = Color.white;
                return;
            }

            // 版 2.03：ゴールの回の得点者テロップのあとはリプレイ。選手とボールはシュートの直前からゆっくりもう一度動かす。
            float playUnits;
            float replayLocal;
            _bcReplay = ReplayUnits(duel, units, out playUnits, out replayLocal);
            // 版 2.03：リプレイ中はカメラをゴールの場面へ寄せる（ピッチと選手とボールだけ。テロップは寄せない）。
            var cameraMatrix = GUI.matrix;
            if (_bcReplay) ApplyReplayCamera(attackLeft, replayLocal);
            DrawField(attackLeft);
            DrawPlay(duel, attackLeft, playUnits);
            GUI.matrix = cameraMatrix;

            int homeGoals = GoalsBefore(result, round);
            int awayGoals = GoalsBefore(result, round, false);
            bool scored = duel.Goal && progress > 0f && units >= ShotEnd;
            if (scored)
            {
                if (attackLeft) homeGoals++;
                else awayGoals++;
            }

            if (progress >= 1f && result.DecidedByPenalty)
            {
                homeGoals = result.HomeGoals;
                awayGoals = result.AwayGoals;
            }

            float pop = scored ? Mathf.Clamp01((units - ShotEnd) / ScorePopLength) : 1f;
            bool popping = scored && pop < 1f;
            // 版 2.00：テレビ中継風（MatchScreenView.Broadcast.cs）。上部の 11 人のカードと、エンブレムの下のゴールの記録は出さない。
            // 版 2.05：リプレイ中はスコアバグ・時間タブ・ロゴ・他会場を出さない（シネマの黒帯の下から時間タブがはみ出していた）。
            if (!_bcReplay)
            {
                DrawHeader(fixture, homeGoals, awayGoals, popping && attackLeft, popping && !attackLeft, pop);
                DrawBroadcastClock(fixture, events, round);
            }
            // 版 2.04：いちばん下に他会場の途中経過（MatchScreenView.Ticker.cs）。リプレイの黒帯・ボード・切り替わりの帯はこの上に重なる。
            if (!_bcReplay) DrawBroadcastTicker(events, round, units);
            // 版 2.01：勝負テロップ（下の真ん中）と、ハーフタイム・試合終了のボード（MatchScreenView.Board.cs）。
            DrawBroadcastDuel(result, duel, round, units);
            DrawBroadcastSubstitutions(fixture, result, round, units);
            DrawBroadcastGoal(fixture, result, round, duel, units);
            DrawBroadcastStop(duel, units);
            DrawShotFlash(duel, playUnits);
            if (_bcReplay) DrawReplayFrame(replayLocal);
            DrawBroadcastBoard(fixture, result, events, round, units);
            // 版 1.62 から幕はいちばん上に描き、覆っている間はエンブレム以外（スコア・時計など）をすべて隠す。
            DrawBroadcastTransition(events, round, units, progress);
            GUI.color = Color.white;
        }

        /// <summary>
        /// チャンスの切り替わりに挟む幕。次に攻めるクラブのユニフォームの色（1st）の斜めの幕が左から画面を覆い、
        /// 覆いきったところでそのクラブのエンブレムを出し、次の回の頭で右へ抜ける。
        /// 版 1.62 から画面のいちばん上に描き、覆っている間はエンブレムだけを見せる。最初の回の頭と最後の回の終わりには挟まない。
        /// </summary>
        void DrawTransition(List<DuelEvent> events, int round, float units, float progress)
        {
            if (events == null || events.Count < 2 || progress <= 0f || progress >= 1f) return;
            float weight = RoundWeight(events, round);
            float cover;
            bool closing;
            Club club;
            float holdStart = weight - TransitionHold;
            if (round < events.Count - 1 && units > holdStart - TransitionUnits)
            {
                cover = Mathf.Clamp01((units - (holdStart - TransitionUnits)) / TransitionUnits);
                closing = true;
                club = events[round + 1].AttackClub;
            }
            else if (round > 0 && units < TransitionUnits)
            {
                cover = 1f - Mathf.Clamp01(units / TransitionUnits);
                closing = false;
                club = events[round].AttackClub;
            }
            else
            {
                return;
            }

            float eased = Smooth(cover);
            float inset = GameRunner.HorizontalEdgeInset;
            float vertical = GameRunner.VerticalEdgeInset;
            float width = GameRunner.ReferenceWidth + inset * 2f;
            float height = GameRunner.ReferenceHeight + vertical * 2f;
            // 傾けても画面の角が空かないよう、幕は画面より大きくとる。
            float panelWidth = width + 700f;
            float panelHeight = height + 900f;
            float centerY = GameRunner.ReferenceHeight * 0.5f;
            float leftEdge = closing
                ? Mathf.Lerp(-inset - panelWidth - 200f, -inset - 350f, eased)
                : Mathf.Lerp(-inset - 350f, width + 200f, 1f - eased);
            var panel = new Rect(leftEdge, centerY - panelHeight * 0.5f, panelWidth, panelHeight);

            var kit = club != null ? AvatarLibrary.Kit(club.EmblemIndex) : _standsKit;
            Color main = kit.First;
            main.a = 1f;
            Color dark = new Color(main.r * 0.55f, main.g * 0.55f, main.b * 0.55f, 1f);

            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(TransitionTilt, matrix.MultiplyPoint3x4(panel.center));
            GUI.color = dark;
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = main;
            GUI.DrawTexture(new Rect(panel.x + TransitionEdge * 2f, panel.y, panel.width - TransitionEdge * 4f, panel.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(panel.xMax - TransitionEdge * 2f, panel.y, TransitionEdge * 0.5f, panel.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panel.x + TransitionEdge * 1.5f, panel.y, TransitionEdge * 0.5f, panel.height), Texture2D.whiteTexture);
            GUI.matrix = matrix;

            // 覆いきる前後とタメの間だけ、次に攻めるクラブのエンブレムを出す。タメの頭で少し弾ませる。
            float emblemAlpha = Mathf.Clamp01((cover - 0.7f) / 0.3f);
            float hold = closing ? Mathf.Clamp01((units - holdStart) / TransitionHold) : 1f;
            float bump = closing && hold > 0f ? Mathf.Sin(Mathf.Clamp01(hold / 0.35f) * Mathf.PI) * 0.12f : 0f;
            var emblem = Emblem(club);
            if (emblem != null && emblemAlpha > 0f)
            {
                // 版 1.62 で 260〜300 角から 480〜540 角に拡大し、画面の真ん中に置く。
                float size = (480f + 60f * emblemAlpha) * (1f + bump);
                var rect = new Rect(GameRunner.ReferenceWidth * 0.5f - size * 0.5f, GameRunner.ReferenceHeight * 0.5f - size * 0.5f, size, size);
                GUI.color = new Color(1f, 1f, 1f, emblemAlpha);
                GUI.DrawTexture(rect, emblem, ScaleMode.ScaleToFit, true);
            }

            GUI.color = Color.white;
        }

        public void ResetStatsScroll()
        {
            _statsScroll = Vector2.zero;
        }

        // ---- 背景、エンブレム、スコア ----

        /// <summary>
        /// field は攻撃側が左の絵。攻撃側が右のときは左右を反転する。画面の端まで覆う。
        /// 絵の上半分（空）は透明なので、先に観客席（スタンド）の絵を描く。スタンドは反転しない（広告の文字があるため）。
        /// </summary>
        void DrawField(bool attackLeft)
        {
            float x = GameRunner.HorizontalEdgeInset;
            float y = GameRunner.VerticalEdgeInset;
            var canvas = new Rect(-x, -y, GameRunner.ReferenceWidth + x * 2f, GameRunner.ReferenceHeight + y * 2f);
            // 版 2.05：ピッチの絵は画面いっぱいに切り抜いて伸ばすので、横長のスマホでは 1920×1080 のときより大きく写り、
            // ゴールが外へずれる。その倍率を覚えておき、ゴールの的と GK の位置を絵に合わせる（OnField）。
            s_fieldScale = 1f;
            if (_field != null && _field.width > 0 && _field.height > 0)
            {
                float fit = Mathf.Max(canvas.width / _field.width, canvas.height / _field.height);
                float design = Mathf.Max(GameRunner.ReferenceWidth / (float)_field.width, GameRunner.ReferenceHeight / (float)_field.height);
                s_fieldScale = design > 0f ? fit / design : 1f;
            }

            DrawStands(canvas);
            if (_field == null)
            {
                GUI.color = new Color(0.55f, 0.72f, 0.42f, 1f);
                GUI.DrawTexture(canvas, Texture2D.whiteTexture);
                GUI.color = Color.white;
                return;
            }

            DrawMaybeFlipped(canvas, _field, !attackLeft, ScaleMode.ScaleAndCrop);
        }

        /// <summary>
        /// 観客席。bg_match_stands はサポーターの服・旗などが白い絵（もや込み）。
        /// その上に tint1（シャツの色）と tint2（パンツの色）を重ねて、ホームクラブの色に塗る。
        /// tint は白〜灰の陰影なので、GUI.color を掛けると影が残る。不透明度はもやの分だけ下げる。
        /// 絵が無いときは今までどおり白で塗る。
        /// </summary>
        void DrawStands(Rect canvas)
        {
            GUI.color = Color.white;
            if (_stands == null)
            {
                GUI.DrawTexture(canvas, Texture2D.whiteTexture);
                return;
            }

            GUI.DrawTexture(canvas, _stands, ScaleMode.ScaleAndCrop, false);
            DrawStandsTint(canvas, _standsTint1, _standsKit.First);
            DrawStandsTint(canvas, _standsTint2, _standsKit.Second);
            GUI.color = Color.white;
        }

        static void DrawStandsTint(Rect canvas, Texture2D tint, Color32 color)
        {
            if (tint == null) return;
            Color c = color;
            c.a = 1f - StandsHaze;
            GUI.color = c;
            GUI.DrawTexture(canvas, tint, ScaleMode.ScaleAndCrop, true);
        }

        void DrawHeader(Fixture fixture, int home, int away, bool homePop, bool awayPop, float pop)
        {
            // 版 2.00：中央のスコア札と左右のエンブレムをやめ、左上のスコアバグと右上のロゴ・LIVE にした。
            DrawBroadcastHeader(fixture, home, away, homePop, awayPop, pop);
        }

        void DrawScoreFigure(Rect rect, int value, bool pop, float t, GUIStyle style)
        {
            string text = value.ToString(CultureInfo.InvariantCulture);
            if (!pop)
            {
                GUI.Label(rect, text, style);
                return;
            }

            float punch = 1.35f - 0.35f * Mathf.SmoothStep(0f, 1f, t);
            var matrix = GUI.matrix;
            var pivot = new Vector2(style.alignment == TextAnchor.MiddleRight ? rect.xMax - 70f : rect.x + 70f, rect.center.y);
            GUIUtility.ScaleAroundPivot(new Vector2(punch, punch), matrix.MultiplyPoint3x4(pivot));
            GUI.Label(rect, text, style);
            GUI.matrix = matrix;
        }

        // ---- ピッチ上の 11 人 ----

        readonly LineupSlot[] _eleven = new LineupSlot[11];

        /// <summary>
        /// 自クラブ（viewer）のピッチ上の 11 人を上端に並べる。並びは先発の枠の順。
        /// 交代は抽選の回のあとに起きるので、round 回目より前の交代を当てはめる。試合が終わったら全部当てはめる。
        /// </summary>
        // 交代のカードの入れ替え（版 1.62。回の進みの単位）。交代の次の回の SwapStart から SwapLength かけて、
        // 前半で OUT の選手のカードが上へ抜け、後半で IN の選手のカードが上から入る。
        const float SwapStart = 0.12f;
        const float SwapLength = 0.40f;
        readonly Player[] _swapOut = new Player[11];

        void DrawEleven(MatchResult result, Club viewer, int round, bool finished, float units)
        {
            if (result == null) return;
            bool home = viewer == null || viewer != result.Away;
            var xi = home ? result.HomeXi : result.AwayXi;
            var club = home ? result.Home : result.Away;
            if (xi == null || club == null) return;

            for (int i = 0; i < _eleven.Length; i++)
            {
                var slot = i < xi.Length ? xi[i] : null;
                _eleven[i] = slot == null ? null : new LineupSlot { Slot = slot.Slot, Player = slot.Player };
            }

            for (int i = 0; i < _swapOut.Length; i++)
                _swapOut[i] = null;

            var subs = result.Substitutions;
            if (subs != null)
            {
                for (int i = 0; i < subs.Count; i++)
                {
                    var sub = subs[i];
                    if (sub == null || sub.Home != home) continue;
                    if (!finished && sub.Round >= round) continue;
                    if (sub.SlotIndex < 0 || sub.SlotIndex >= _eleven.Length || _eleven[sub.SlotIndex] == null) continue;
                    // 直前の回のあとの交代は、この回の頭でカードを入れ替える。
                    if (!finished && sub.Round == round - 1)
                        _swapOut[sub.SlotIndex] = _eleven[sub.SlotIndex].Player;
                    _eleven[sub.SlotIndex].Player = sub.In;
                }
            }

            float t = Mathf.Clamp01((units - SwapStart) / SwapLength);
            for (int i = 0; i < _eleven.Length; i++)
            {
                var slot = _eleven[i];
                var outPlayer = _swapOut[i];
                if (outPlayer == null || slot == null || t >= 1f)
                {
                    DrawPlayerCard(i, slot, club, 0f);
                    continue;
                }

                // 抜ける距離はカードの下端が画面の上の外へ出るまで。
                float travel = ElevenTop + CardHeight + GameRunner.VerticalEdgeInset + 20f;
                if (t < 0.5f)
                {
                    float k = Smooth(t / 0.5f);
                    DrawPlayerCard(i, new LineupSlot { Slot = slot.Slot, Player = outPlayer }, club, -travel * k, OutPink);
                }
                else
                {
                    float k = Smooth((t - 0.5f) / 0.5f);
                    DrawPlayerCard(i, slot, club, -travel * (1f - k), InGreen);
                }
            }
        }

        void DrawElevenCard(int index, LineupSlot slot, Club club)
        {
            var card = new Rect(ElevenLeft + ElevenStep * index, ElevenTop, ElevenCard, ElevenCard);
            GUI.color = Color.white;
            GUI.DrawTexture(card, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, ElevenCardColor, 0f, 0f);
            if (slot == null || slot.Player == null) return;

            var frames = Frames(slot.Player, slot.Slot, club);
            var walk = frames != null ? frames.WalkSide : null;
            if (walk != null && walk.Length > 0)
            {
                var texture = walk[Mathf.Min(ElevenWalkFrame, walk.Length - 1)];
                if (texture != null)
                {
                    // カードの外を切るため、カードを原点にしたグループの中で 244 角の枠を描く。
                    GUI.BeginGroup(card);
                    GUI.DrawTexture(
                        new Rect(ElevenFrameShift + SheetLeft, SheetTop, SheetWidth, SheetHeight),
                        texture,
                        ScaleMode.StretchToFill,
                        true);
                    GUI.EndGroup();
                }
            }

            string name = slot.Player.Name ?? "";
            _elevenName.fontSize = ElevenNameFont;
            float width = _elevenName.CalcSize(new GUIContent(name)).x;
            if (width > ElevenCard && width > 0f)
                _elevenName.fontSize = Mathf.Max(ElevenNameMinFont, Mathf.FloorToInt(ElevenNameFont * ElevenCard / width));
            GUI.Label(
                new Rect(card.x - 20f, ElevenNameCenterY - ElevenNameHeight * 0.5f, ElevenCard + 40f, ElevenNameHeight),
                name,
                _elevenName);
            _elevenName.fontSize = ElevenNameFont;
        }

        // ---- 選手とボール ----

        sealed class Figure
        {
            public Player Player;
            public Position Position;
            public Club Club;
            public int Slot;
            public bool Offense;
            public float Alpha;
            public float Sink;
            /// <summary>Attackers または DefenseLine の番号。</summary>
            public int Index;
            /// <summary>版 1.79：攻める向きへのずれ（ドリブルで前に出る、抜かれてよろける）。</summary>
            public float Shift;
            /// <summary>版 1.79：上下のずれ（ドリブルのジグザグ）。</summary>
            public float Lift;
        }

        // 版 1.79：ドリブル・パスの動き。
        const float DribbleLead = 0.05f;       // 勝負の少し前から動き始める
        // 版 2.12：シュートのモーション。蹴る（ボールが足を離れる BuildUpEnd）前の ShootWindup で助走と振り上げ、
        // 蹴ったあと ShootKickHold だけ蹴ったコマ、ShotEnd までフォロースルー。
        const float ShootWindup = 0.16f;
        const float ShootKickHold = 0.08f;
        // 素材 shoot_01〜06 を見せる順（0 始まり）。助走 4 コマ → 蹴る → フォロースルー。
        static readonly int[] ShootOrder = { 0, 1, 3, 2, 5, 4 };
        const float DribbleAdvance = 70f;      // ドリブルで前に出る量
        const float DribbleZigzag = 16f;       // ジグザグの上下
        const float StumbleBack = 26f;         // 抜かれた守備者が下がる量
        const float StumbleSink = 14f;         // 抜かれた守備者が沈む量
        const float ReceiveStep = 24f;         // パスを受けた人が前に出る量
        const float PassArc = 80f;             // パスの弧の高さ

        readonly List<Figure> _cast = new List<Figure>();

        void DrawPlay(DuelEvent duel, bool attackLeft, float units)
        {
            BuildCast(duel, units);

            // 奥の列（y の小さい方）から描く。
            _cast.Sort((a, b) =>
            {
                int byY = SlotOrigins[a.Slot].y.CompareTo(SlotOrigins[b.Slot].y);
                return byY != 0 ? byY : a.Slot.CompareTo(b.Slot);
            });
            float clock = UnityEngine.Time.time;
            for (int i = 0; i < _cast.Count; i++)
                ApplyMotion(duel, _cast[i], units);
            for (int i = 0; i < _cast.Count; i++)
                DrawFigure(_cast[i], attackLeft, clock, duel, units);

            DrawBall(duel, attackLeft, units, clock);

            for (int i = 0; i < _cast.Count; i++)
                DrawName(_cast[i], attackLeft);

            DrawActionLabel(duel, attackLeft, units);
        }

        /// <summary>勝負 step の動きの始まりと終わり（最後の 1 手より前）。</summary>
        static void StepWindow(int step, int steps, out float start, out float end)
        {
            float at = LossTime(step, steps);
            start = Mathf.Max(0f, at - DribbleLead);
            end = at + LossSeconds;
        }

        static float WindowProgress(float units, float start, float end)
        {
            return Mathf.Clamp01((units - start) / Mathf.Max(0.0001f, end - start));
        }

        /// <summary>
        /// 版 1.79：ドリブルで勝った持ち主は、ジグザグしながら前に出る（そのまま残る）。
        /// 抜かれた守備者は後ろへよろけて沈む。パスを受けた人は少し前に出る。
        /// </summary>
        void ApplyMotion(DuelEvent duel, Figure figure, float units)
        {
            figure.Shift = 0f;
            figure.Lift = 0f;
            int steps = StepCount(duel);
            if (duel.StepHolder == null || duel.StepPass == null) return;
            for (int s = 0; s < steps - 1 && s < duel.StepHolder.Length && s < duel.StepPass.Length; s++)
            {
                if (duel.StepAttackerLost[s]) continue;
                float start;
                float end;
                StepWindow(s, steps, out start, out end);
                float p = WindowProgress(units, start, end);
                if (p <= 0f) continue;
                bool pass = duel.StepPass[s];
                if (figure.Offense)
                {
                    if (!pass && figure.Index == duel.StepHolder[s])
                    {
                        figure.Shift += DribbleAdvance * Smooth(p);
                        if (p < 1f) figure.Lift += Mathf.Sin(p * Mathf.PI * 2f) * DribbleZigzag;
                    }
                    else if (pass && s + 1 < duel.StepHolder.Length && figure.Index == duel.StepHolder[s + 1])
                    {
                        figure.Shift += ReceiveStep * Smooth(p);
                    }
                }
                else if (!pass && figure.Index == duel.StepIndex[s])
                {
                    figure.Shift -= StumbleBack * Smooth(p);
                    figure.Sink += StumbleSink * Smooth(p);
                }
            }
        }

        /// <summary>
        /// 版 1.79：勝負のたびに、持ち主の頭の上へ「ドリブル！」「パス！」「シュート！」を短く出す。
        /// </summary>
        void DrawActionLabel(DuelEvent duel, bool attackLeft, float units)
        {
            int steps = StepCount(duel);
            if (steps <= 0 || duel.StepHolder == null || duel.StepHolder.Length < steps) return;
            int step = -1;
            float p = 0f;
            for (int s = 0; s < steps - 1; s++)
            {
                float start;
                float end;
                StepWindow(s, steps, out start, out end);
                end += 0.02f;
                if (units >= start && units <= end)
                {
                    step = s;
                    p = WindowProgress(units, start, end);
                }
            }

            int last = steps - 1;
            if (units >= BuildUpEnd - DribbleLead && units <= ShotEnd)
            {
                step = last;
                p = WindowProgress(units, BuildUpEnd - DribbleLead, ShotEnd);
            }

            if (step < 0) return;
            bool shot = step == last && duel.Breakthrough;
            bool pass = !shot && duel.StepPass != null && step < duel.StepPass.Length && duel.StepPass[step];
            string text = shot ? "シュート！" : pass ? "パス！" : "ドリブル！";

            int holderIndex = duel.StepHolder[step];
            Figure holder = null;
            for (int i = 0; i < _cast.Count; i++)
                if (_cast[i].Offense && _cast[i].Index == holderIndex) holder = _cast[i];
            if (holder == null) return;

            EnsureActionStyle();
            var origin = SlotOrigin(holder.Slot, attackLeft);
            float dir = attackLeft ? 1f : -1f;
            float pop = 1f + 0.35f * (1f - Smooth(Mathf.Clamp01(p * 4f)));
            float alpha = 1f - Mathf.Clamp01((p - 0.75f) / 0.25f);
            var rect = new Rect(origin.x + holder.Shift * dir + NameCenterX - 160f, origin.y - 34f - 10f * Smooth(Mathf.Clamp01(p * 3f)), 320f, 60f);
            var matrix = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), matrix.MultiplyPoint3x4(rect.center));
            var outline = new Color(0.29f, 0.18f, 0.08f, alpha);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                {
                    _action.normal.textColor = outline;
                    GUI.Label(new Rect(rect.x + dx * 3f, rect.y + dy * 3f, rect.width, rect.height), text, _action);
                }

            _action.normal.textColor = shot ? new Color(1f, 0.85f, 0.25f, alpha) : new Color(1f, 1f, 1f, alpha);
            GUI.Label(rect, text, _action);
            GUI.matrix = matrix;
        }

        GUIStyle _action;

        void EnsureActionStyle()
        {
            if (_action != null && _action.font == _font) return;
            _action = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 40,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0)
            };
        }

        /// <summary>
        /// 攻撃側はボールを持った順に後ろから並べ、最後の持ち主（シュートを打つ人）を 3 に置く（版 1.83）。守備側は GK を 6、フィールドの守備者を 4、5 に置く。
        /// 抽選に負けた選手も消さずに残す。攻撃側が負けたときは、ボールが次の選手の足元へ移る。
        /// </summary>
        void BuildCast(DuelEvent duel, float units)
        {
            _cast.Clear();
            var attackers = duel.Attackers ?? new Player[0];
            int attackerCount = Mathf.Min(3, attackers.Length);
            for (int i = 0; i < attackers.Length && i < 3; i++)
            {
                if (attackers[i] == null) continue;
                var position = duel.AttackerSlots != null && i < duel.AttackerSlots.Length ? duel.AttackerSlots[i] : attackers[i].PreferredPosition;
                AddFigure(duel, attackers[i], position, duel.AttackClub, AttackerSlot(i, attackerCount), true, i, units);
            }

            var line = duel.DefenseLine ?? new Player[0];
            int field = 0;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == null) continue;
                bool keeper = i == line.Length - 1 && (duel.Goalkeeper == null || line[i] == duel.Goalkeeper);
                int slot = keeper ? GoalkeeperSlot : FirstDefenderSlot + field;
                if (!keeper)
                {
                    if (field >= 2) continue;
                    field++;
                }

                var position = duel.DefenseSlots != null && i < duel.DefenseSlots.Length ? duel.DefenseSlots[i] : line[i].PreferredPosition;
                AddFigure(duel, line[i], position, duel.DefenseClub, slot, false, i, units);
            }
        }

        void AddFigure(DuelEvent duel, Player player, Position position, Club club, int slot, bool offense, int index, float units)
        {
            // 抽選に負けた選手も消さずに残す（攻撃側も守備側も）。
            _cast.Add(new Figure { Player = player, Position = position, Club = club, Slot = slot, Offense = offense, Alpha = 1f, Sink = 0f, Index = index });
        }

        void DrawFigure(Figure figure, bool attackLeft, float clock, DuelEvent duel, float units)
        {
            var frames = Frames(figure.Player, figure.Position, figure.Club);
            if (frames == null || frames.WalkSide == null || frames.WalkSide.Length == 0) return;
            int frame = (int)((clock + figure.Slot * 0.17f) / WalkFrameSeconds);
            var texture = frames.WalkSide[((frame % frames.WalkSide.Length) + frames.WalkSide.Length) % frames.WalkSide.Length];
            var shoot = ShootTexture(figure, duel, units);
            if (shoot != null) texture = shoot;
            if (texture == null) return;

            var origin = SlotOrigin(figure.Slot, attackLeft) + FigureOffset(figure, attackLeft);
            var rect = new Rect(origin.x + SheetLeft, origin.y + SheetTop + figure.Sink, SheetWidth, SheetHeight);
            // 横歩きの原画は左向き。攻撃側は守備側へ、守備側は攻撃側へ向ける。
            bool faceRight = figure.Offense == attackLeft;
            GUI.color = new Color(1f, 1f, 1f, figure.Alpha);
            DrawMaybeFlipped(rect, texture, faceRight, ScaleMode.StretchToFill);
            GUI.color = Color.white;
        }

        /// <summary>
        /// 版 2.12：シュートを打つ人（最後の持ち主で、守備を破った回）なら、いまのシュートのコマ。ほかは null（歩きのまま）。
        /// </summary>
        Texture2D ShootTexture(Figure figure, DuelEvent duel, float units)
        {
            if (duel == null || !duel.Breakthrough || !figure.Offense) return null;
            int steps = StepCount(duel);
            if (steps <= 0 || duel.StepHolder == null || duel.StepHolder.Length < steps) return null;
            if (figure.Index != duel.StepHolder[steps - 1]) return null;
            float start = BuildUpEnd - ShootWindup;
            if (units < start || units >= ShotEnd) return null;
            var shoot = ShootFrames(figure.Player, figure.Position, figure.Club);
            if (shoot == null || shoot.Length < ShootOrder.Length) return null;
            int step;
            if (units < BuildUpEnd)
                step = Mathf.Min(3, (int)((units - start) / ShootWindup * 4f));
            else
                step = units < BuildUpEnd + ShootKickHold ? 4 : 5;
            return shoot[ShootOrder[step]];
        }

        Texture2D[] ShootFrames(Player player, Position position, Club club)
        {
            if (player == null || club == null || !_avatars.Ready || !_avatars.HasShoot) return null;
            var group = PositionUtility.GroupOf(position);
            string key = player.Id + ":" + club.EmblemIndex + ":" + (int)group;
            Texture2D[] cached;
            if (_shootFrames.TryGetValue(key, out cached)) return cached;
            var frames = _avatars.CreateShoot(
                player.Id,
                AvatarLibrary.Kit(club.EmblemIndex),
                PositionUtility.GroupColor(group),
                Mathf.RoundToInt(SheetHeight));
            _shootFrames[key] = frames;
            return frames;
        }

        void DrawName(Figure figure, bool attackLeft)
        {
            if (figure.Player == null) return;
            var origin = SlotOrigin(figure.Slot, attackLeft) + FigureOffset(figure, attackLeft);
            var rect = new Rect(origin.x + NameCenterX - 150f, origin.y + NameCenterY - 18f + figure.Sink, 300f, 36f);
            GUI.color = new Color(1f, 1f, 1f, figure.Alpha);
            GUI.Label(rect, figure.Player.Name ?? "", _name);
            GUI.color = Color.white;
        }

        /// <summary>動き（Shift・Lift）による描く位置のずれ。Shift は攻める向き。</summary>
        static Vector2 FigureOffset(Figure figure, bool attackLeft)
        {
            float dir = attackLeft ? 1f : -1f;
            // 守備側は攻撃側と逆を向いているので、Shift の正は守備側から見て後ろ（自陣のゴール側）。
            return new Vector2(figure.Shift * dir * (figure.Offense ? 1f : -1f), figure.Lift);
        }

        /// <summary>攻撃側 index の選手の、今の足元のずれ（x だけ。ボールは地面を転がる）。</summary>
        Vector2 FeetShift(int index, bool attackLeft)
        {
            for (int i = 0; i < _cast.Count; i++)
                if (_cast[i].Offense && _cast[i].Index == index)
                    return new Vector2(FigureOffset(_cast[i], attackLeft).x, 0f);
            return Vector2.zero;
        }

        /// <summary>
        /// ボールは持っている選手の足元で転がり、最後の 1 手でシュートする。
        /// ゴールなら GK のボール 1 個分先へ飛んで止まる。止められたら、止めた選手に当たって逆へ飛んで消える。
        /// </summary>
        void DrawBall(DuelEvent duel, bool attackLeft, float units, float clock)
        {
            var texture = _ball != null ? _ball : _ballFallback;
            if (texture == null) return;
            int steps = StepCount(duel);
            int attackerCount = duel.Attackers != null ? Mathf.Min(3, duel.Attackers.Length) : 0;
            if (attackerCount == 0) return;

            // 版 1.75：最後の 1 手より前に、パスで勝ったらボールが受け手の足元へ移る。
            int holder = HolderAt(duel, 0, attackerCount);
            int previous = holder;
            float handOff = 1f;
            for (int s = 0; s < steps - 1; s++)
            {
                int next = HolderAt(duel, s + 1, attackerCount);
                if (next == holder) continue;
                float at = LossTime(s, steps);
                if (units < at) break;
                previous = holder;
                holder = next;
                handOff = Mathf.Clamp01((units - at) / LossSeconds);
            }

            // 版 1.79：パスは弧を描いて受け手の足元へ。持ち主がドリブルで前に出たら、ボールもついていく。
            Vector2 from = FeetBall(AttackerSlot(previous, attackerCount), attackLeft) + FeetShift(previous, attackLeft);
            Vector2 to = FeetBall(AttackerSlot(holder, attackerCount), attackLeft) + FeetShift(holder, attackLeft);
            Vector2 feet = previous == holder ? to : Arc(from, to, Smooth(handOff), PassArc);
            float direction = attackLeft ? 1f : -1f;
            Vector2 center;
            float angle;
            float alpha = 1f;

            if (units < BuildUpEnd)
            {
                center = feet;
                angle = clock * 240f * direction;
            }
            else
            {
                Vector2 target = duel.Goal ? GoalTarget(attackLeft)
                    : duel.HitPost ? PostTarget(attackLeft)
                    : duel.Wide ? WideTarget(attackLeft)
                    : BlockTarget(duel, attackLeft);
                float flight = Mathf.Clamp01((units - BuildUpEnd) / (ShotEnd - BuildUpEnd));
                float spin = (clock * 240f + flight * 900f) * direction;
                if (units < ShotEnd)
                {
                    if (duel.Breakthrough)
                    {
                        for (int i = ShotTrailCount; i >= 1; i--)
                        {
                            float pastUnits = units - ShotTrailStep * i;
                            if (pastUnits < BuildUpEnd) continue;
                            float pastFlight = Mathf.Clamp01((pastUnits - BuildUpEnd) / (ShotEnd - BuildUpEnd));
                            float k = (i - 1) / (float)(ShotTrailCount - 1);
                            float pastAlpha = Mathf.Lerp(ShotTrailAlphaMax, ShotTrailAlphaMin, k);
                            float pastScale = Mathf.Lerp(ShotTrailScaleMax, ShotTrailScaleMin, k);
                            Vector2 pastCenter = ShotBallCenter(feet, target, pastFlight, duel.Goal);
                            float pastAngle = (clock * 240f + pastFlight * 900f) * direction;
                            DrawBallSprite(texture, pastCenter, BallSize * pastScale, pastAngle, pastAlpha);
                        }
                    }

                    center = ShotBallCenter(feet, target, flight, duel.Goal);
                    angle = spin;
                }
                else if (duel.Goal)
                {
                    // ネットに当たって少し落ちて止まる。
                    float settle = Mathf.Clamp01((units - ShotEnd) / (SettleEnd - ShotEnd));
                    var rest = new Vector2(target.x + 12f * direction, target.y + 70f);
                    center = Vector2.Lerp(target, rest, Smooth(settle));
                    center.y -= Mathf.Sin(settle * Mathf.PI) * 20f;
                    angle = (900f + settle * 180f) * direction;
                }
                else if (duel.Wide)
                {
                    // バーの上を越えてそのまま外へ飛び続け、消える。
                    float fly = Mathf.Clamp01((units - ShotEnd) / (BounceEnd - ShotEnd));
                    Vector2 dir = target - feet;
                    dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : new Vector2(direction, -0.45f).normalized;
                    center = target + dir * (WideFlyOut * fly);
                    angle = (900f + fly * 720f) * direction;
                    alpha = 1f - fly;
                }
                else
                {
                    // 当たって逆方向へ、放物線で飛んで消える（セーブ・ポスト・途中奪取）。
                    float bounce = Mathf.Clamp01((units - ShotEnd) / (BounceEnd - ShotEnd));
                    center = new Vector2(
                        target.x - 620f * bounce * direction,
                        target.y - 260f * bounce + 420f * bounce * bounce);
                    angle = (900f - bounce * 1080f) * direction;
                    alpha = 1f - Mathf.Clamp01((bounce - 0.6f) / 0.4f);
                }
            }

            DrawBallSprite(texture, center, BallSize, angle, alpha);
        }

        /// <summary>シュート中のボール位置（flight 0〜1 から画面座標を出す）。今のボールと残像で同じ計算を使う。</summary>
        static Vector2 ShotBallCenter(Vector2 feet, Vector2 target, float flight, bool goal)
        {
            return Arc(feet, target, Smooth(flight), goal ? 90f : 60f);
        }

        static void DrawBallSprite(Texture2D texture, Vector2 center, float size, float angle, float alpha)
        {
            if (alpha <= 0.01f) return;
            var rect = new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, matrix.MultiplyPoint3x4(rect.center));
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            GUI.matrix = matrix;
        }

        /// <summary>シュートを蹴った瞬間（BuildUpEnd から ShotFlashUnits のあいだ）、画面全体に白い光を重ねる。</summary>
        static void DrawShotFlash(DuelEvent duel, float units)
        {
            if (duel == null || !duel.Breakthrough) return;
            if (units < BuildUpEnd || units >= BuildUpEnd + ShotFlashUnits) return;
            float flash = 1f - Mathf.Clamp01((units - BuildUpEnd) / ShotFlashUnits);
            if (flash <= 0f) return;
            float inset = GameRunner.HorizontalEdgeInset;
            float vertical = GameRunner.VerticalEdgeInset;
            GUI.color = new Color(1f, 1f, 1f, ShotFlashAlpha * flash);
            GUI.DrawTexture(
                new Rect(-inset, -vertical, GameRunner.ReferenceWidth + inset * 2f, GameRunner.ReferenceHeight + vertical * 2f),
                Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        /// <summary>
        /// ゴールの到達点。1920×1080 のときの GK の体の中心から、ボール 1 個分ほど奥（ゴール側）を、
        /// 版 2.05 からピッチの絵の写り方（OnField）に合わせる。以前は横長のスマホでネットの手前に落ちていた。
        /// </summary>
        static Vector2 GoalTarget(bool attackLeft)
        {
            var keeper = DesignSlotOrigin(GoalkeeperSlot, attackLeft) + BodyCenter;
            float side = attackLeft ? 1f : -1f;
            return OnField(new Vector2(keeper.x + side * (70f + BallSize), keeper.y + 10f));
        }

        /// <summary>ポスト（ゴールの絵の上の枠・バー）の到達点。</summary>
        static Vector2 PostTarget(bool attackLeft)
        {
            var keeper = DesignSlotOrigin(GoalkeeperSlot, attackLeft) + BodyCenter;
            float side = attackLeft ? 1f : -1f;
            return OnField(new Vector2(keeper.x + side * (70f + BallSize), keeper.y + 10f - PostRise));
        }

        /// <summary>枠外（バーの上を越えて奥へ抜ける）の到達点。</summary>
        static Vector2 WideTarget(bool attackLeft)
        {
            var keeper = DesignSlotOrigin(GoalkeeperSlot, attackLeft) + BodyCenter;
            float side = attackLeft ? 1f : -1f;
            return OnField(new Vector2(keeper.x + side * (70f + BallSize + WideReach), keeper.y + 10f - WideRise));
        }

        /// <summary>ピッチの絵の倍率（1920×1080 のときを 1）。DrawField が毎回決める。</summary>
        static float s_fieldScale = 1f;

        /// <summary>1920×1080 のときのピッチの絵の上の点を、今の画面での位置にする（絵は画面の真ん中を中心に伸びる）。</summary>
        static Vector2 OnField(Vector2 point)
        {
            float cx = GameRunner.ReferenceWidth * 0.5f;
            float cy = GameRunner.ReferenceHeight * 0.5f;
            return new Vector2(cx + (point.x - cx) * s_fieldScale, cy + (point.y - cy) * s_fieldScale);
        }

        /// <summary>止めた選手（最後まで残った守備側）の体。</summary>
        Vector2 BlockTarget(DuelEvent duel, bool attackLeft)
        {
            int defenderLosses = 0;
            int steps = StepCount(duel);
            for (int s = 0; s < steps; s++)
                if (!duel.StepAttackerLost[s]) defenderLosses++;
            int slot = GoalkeeperSlot;
            for (int i = 0; i < _cast.Count; i++)
            {
                var figure = _cast[i];
                if (figure.Offense) continue;
                int index = DefenseIndex(duel, figure.Player);
                if (index == defenderLosses)
                {
                    slot = figure.Slot;
                    break;
                }
            }

            var body = SlotOrigin(slot, attackLeft) + BodyCenter;
            float side = attackLeft ? -1f : 1f;
            return new Vector2(body.x + side * 40f, body.y);
        }

        static int DefenseIndex(DuelEvent duel, Player player)
        {
            if (duel.DefenseLine == null) return -1;
            for (int i = 0; i < duel.DefenseLine.Length; i++)
                if (duel.DefenseLine[i] == player) return i;
            return -1;
        }

        static Vector2 FeetBall(int slot, bool attackLeft)
        {
            slot = Mathf.Clamp(slot, 0, SlotOrigins.Length - 1);
            var origin = SlotOrigins[slot];
            float x = origin.x + BallAtFeet.x + BallSize * 0.5f;
            if (!attackLeft) x = GameRunner.ReferenceWidth - x;
            return new Vector2(x, origin.y + BallAtFeet.y + BallSize * 0.5f);
        }

        /// <summary>
        /// 攻撃側が右のときは、左右を反転した位置。版 2.05：GK だけはゴールの前に立つよう、横の位置をピッチの絵に合わせる
        /// （横長のスマホでゴールが外へずれても、GK がゴールから離れないように）。
        /// </summary>
        static Vector2 SlotOrigin(int slot, bool attackLeft)
        {
            var origin = DesignSlotOrigin(slot, attackLeft);
            if (slot != GoalkeeperSlot) return origin;
            float center = OnField(new Vector2(origin.x + FrameSize * 0.5f, 0f)).x;
            return new Vector2(center - FrameSize * 0.5f, origin.y);
        }

        static Vector2 DesignSlotOrigin(int slot, bool attackLeft)
        {
            var origin = SlotOrigins[Mathf.Clamp(slot, 0, SlotOrigins.Length - 1)];
            if (attackLeft) return origin;
            return new Vector2(GameRunner.ReferenceWidth - origin.x - FrameSize, origin.y);
        }

        /// <summary>最後の 1 手より前の脱落 step の時刻。積み上げの時間の中に等間隔で置く。</summary>
        static float LossTime(int step, int steps)
        {
            int earlier = Mathf.Max(1, steps - 1);
            float span = BuildUpEnd - FirstLossAt - LossSeconds;
            return FirstLossAt + span * step / earlier;
        }

        static Vector2 Arc(Vector2 from, Vector2 to, float t, float height)
        {
            var point = Vector2.Lerp(from, to, t);
            point.y -= Mathf.Sin(t * Mathf.PI) * height;
            return point;
        }

        static float Smooth(float t)
        {
            return Mathf.SmoothStep(0f, 1f, t);
        }

        static void DrawMaybeFlipped(Rect rect, Texture texture, bool flip, ScaleMode mode)
        {
            if (!flip)
            {
                GUI.DrawTexture(rect, texture, mode, true);
                return;
            }

            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(rect.xMax, 0f, 0f), Quaternion.identity, new Vector3(-1f, 1f, 1f));
            GUI.DrawTexture(new Rect(0f, rect.y, rect.width, rect.height), texture, mode, true);
            GUI.matrix = matrix;
        }

        // ---- 抽選の時間割 ----

        static int GoalsBefore(MatchResult result, int round, bool home = true)
        {
            int goals = 0;
            for (int i = 0; i < round && i < result.Events.Count; i++)
            {
                var duel = result.Events[i];
                if (duel == null || !duel.Goal) continue;
                bool attackHome = duel.AttackClub == result.Home;
                if (attackHome == home) goals++;
            }

            return goals;
        }

        // 回の長さ RoundWeight(events, round) は MatchScreenView.Board.cs（版 2.01 でハーフタイムと試合終了のボードの分を足した）。

        static void Locate(List<DuelEvent> events, float progress, out int round, out float local)
        {
            float weightSum = 0f;
            for (int i = 0; i < events.Count; i++)
                weightSum += RoundWeight(events, i);
            float cursor = Mathf.Clamp01(progress) * weightSum;
            round = events.Count - 1;
            local = 1f;
            for (int i = 0; i < events.Count; i++)
            {
                float weight = RoundWeight(events, i);
                if (cursor < weight || i == events.Count - 1)
                {
                    round = i;
                    local = weight <= 0f ? 1f : Mathf.Clamp01(cursor / weight);
                    if (progress >= 1f)
                    {
                        round = events.Count - 1;
                        local = 1f;
                    }

                    return;
                }

                cursor -= weight;
            }
        }

        /// <summary>step の勝負でボールを持っていた人（Attackers の番号、3 人まで）。</summary>
        static int HolderAt(DuelEvent duel, int step, int attackerCount)
        {
            if (duel == null || duel.StepHolder == null || step < 0 || step >= duel.StepHolder.Length) return 0;
            return Mathf.Clamp(duel.StepHolder[step], 0, Mathf.Max(0, attackerCount - 1));
        }

        static int StepCount(DuelEvent duel)
        {
            if (duel == null || duel.StepIndex == null || duel.StepAttackerLost == null) return 0;
            return Mathf.Min(duel.StepIndex.Length, duel.StepAttackerLost.Length);
        }

        static int LostStep(DuelEvent duel, bool attacker, int index)
        {
            int count = StepCount(duel);
            for (int i = 0; i < count; i++)
            {
                if (duel.StepAttackerLost[i] == attacker && duel.StepIndex[i] == index) return i;
            }

            return -1;
        }

        // ---- 素材 ----

        /// <summary>アウェイの色を入れ替えている試合の、アウェイのクラブ（顔の写真も同じ色で撮る）。</summary>
        Club _photoAway;

        /// <summary>試合画面が 3D のとき、顔の枠に 3D の写真を描く。2D のときは何もせず false。</summary>
        bool DrawMatchPhoto(Rect area, Player player, Club club, float alpha)
        {
            if (!AvatarPhotos.EnabledInMatch || player == null || club == null) return false;
            AvatarPhotos.DrawBust(area, player, club, alpha, club == _photoAway);
            return true;
        }

        void RememberFixture(Fixture fixture)
        {
            string key = fixture.Id ?? "";
            if (_figureKey == key) return;
            foreach (var pair in _figures)
                DestroyFrames(pair.Value);
            _figures.Clear();
            foreach (var pair in _shootFrames)
                DestroyAll(pair.Value);
            _shootFrames.Clear();
            _photoAway = null;
            if (AvatarPhotos.EnabledInMatch && Main3DHook.MatchScene.AwaySwapped(fixture.Home, fixture.Away)) _photoAway = fixture.Away;
            _figureKey = key;
        }

        AvatarFrames Frames(Player player, Position position, Club club)
        {
            if (player == null || club == null) return null;
            if (!_avatars.Ready) _avatars.Load();
            if (!_avatars.Ready) return null;
            var group = PositionUtility.GroupOf(position);
            string key = player.Id + ":" + club.EmblemIndex + ":" + (int)group;
            AvatarFrames cached;
            if (_figures.TryGetValue(key, out cached) && cached != null) return cached;
            var frames = _avatars.Create(
                player.Id,
                AvatarLibrary.Kit(club.EmblemIndex),
                PositionUtility.GroupColor(group),
                Mathf.RoundToInt(SheetHeight));
            if (frames != null) _figures[key] = frames;
            return frames;
        }

        static void DestroyFrames(AvatarFrames frames)
        {
            if (frames == null) return;
            if (frames.Stand != null) UnityEngine.Object.Destroy(frames.Stand);
            DestroyAll(frames.WalkFront);
            DestroyAll(frames.WalkSide);
        }

        static void DestroyAll(Texture2D[] textures)
        {
            if (textures == null) return;
            for (int i = 0; i < textures.Length; i++)
                if (textures[i] != null) UnityEngine.Object.Destroy(textures[i]);
        }

        Texture2D Emblem(Club club)
        {
            if (club == null || club.EmblemIndex <= 0) return null;
            return Resources.Load<Texture2D>("emblem/emblem_" + club.EmblemIndex.ToString("00"));
        }

        void EnsureArt()
        {
            if (_field == null) _field = Resources.Load<Texture2D>("MainScreen/field");
            if (_stands == null) _stands = Resources.Load<Texture2D>("MainScreen/bg_match_stands");
            if (_standsTint1 == null) _standsTint1 = Resources.Load<Texture2D>("MainScreen/bg_match_stands_tint1");
            if (_standsTint2 == null) _standsTint2 = Resources.Load<Texture2D>("MainScreen/bg_match_stands_tint2");
            if (_ball == null) _ball = Resources.Load<Texture2D>("MainScreen/ball");
            if (_ball != null || _ballFallback != null) return;

            // ball.png が無いときの仮のボール。白い円に黒い縁。
            const int size = 64;
            _ballFallback = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _ballFallback.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color32[size * size];
            float radius = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f;
                    float dy = y + 0.5f - size * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > radius) continue;
                    bool rim = d > radius - 4f;
                    bool patch = Mathf.Abs(dx) < 9f && Mathf.Abs(dy) < 9f;
                    pixels[y * size + x] = rim || patch ? new Color32(30, 30, 30, 255) : new Color32(255, 255, 255, 255);
                }
            }

            _ballFallback.SetPixels32(pixels);
            _ballFallback.Apply(false, true);
        }

        public void DrawStats(Fixture fixture, Club player, Font font)
        {
            EnsureStyles(font);
            DrawBoard(new Color(0.08f, 0.24f, 0.16f, 1f));
            DrawHeading(fixture, player, "試合スタッツ");
            var ratings = MatchRatings.ForClub(fixture, player);
            var list = new Rect(120f, 250f, 1680f, 620f);
            if (ratings.Count == 0)
            {
                GUI.Label(list, "出場した選手はいません。", _body);
                return;
            }

            const float rowH = 36f;
            float width = list.width - 24f;
            _statsScroll = GUI.BeginScrollView(list, _statsScroll, new Rect(0f, 0f, width, (ratings.Count + 1) * rowH));
            DrawRatingRow(0f, width, rowH, "ポジション", "選手", "得点", "評価", _title);
            for (int i = 0; i < ratings.Count; i++)
            {
                var row = ratings[i];
                var person = row.Player;
                DrawRatingRow(
                    (i + 1) * rowH,
                    width,
                    rowH,
                    person != null ? person.PreferredPosition.ToString() : "",
                    person != null ? person.Name : "",
                    row.Goals.ToString(CultureInfo.InvariantCulture),
                    row.Score.ToString("0.0", CultureInfo.InvariantCulture),
                    _row);
            }

            GUI.EndScrollView();
        }

        public void DrawSettlement(Fixture fixture, Club player, int coreDelta, int lightDelta, Font font)
        {
            EnsureStyles(font);
            DrawBoard(new Color(0.10f, 0.14f, 0.22f, 1f));
            DrawHeading(fixture, player, "試合リザルト");
            float y = 270f;
            y = AttendanceLine(fixture, y);
            bool home = player != null && fixture.Home == player;
            var appearance = home ? fixture.HomeAppearancePaid : fixture.AwayAppearancePaid;
            var win = home ? fixture.HomeWinPaid : fixture.AwayWinPaid;
            if (!home)
            {
                GUI.Label(new Rect(160f, y, 1400f, 40f), "アウェイのため、入場料・広告費・運営費はありません。", _body);
                y += 56f;
                y = MoneyLine(y, "出場給", appearance, false);
                y = MoneyLine(y, "勝利給", win, false);
            }
            else
            {
                y = MoneyLine(y, "入場料", fixture.GateIncome, true);
                y = MoneyLine(y, "広告費", fixture.AdvertisingSpent, false);
                float operatingY = y;
                y = MoneyLine(y, "運営費", fixture.OperatingPaid, false);
                GUI.Label(new Rect(980f, operatingY, 520f, 40f), "必要 " + Money(fixture.OperatingRequired), _body);
                y = MoneyLine(y, "出場給", appearance, false);
                y = MoneyLine(y, "勝利給", win, false);
                var net = fixture.GateIncome - fixture.AdvertisingSpent - fixture.OperatingPaid - appearance - win;
                y = MoneyLine(y, "収支", net, net >= 0);
                if (fixture.OperatingPaid < fixture.OperatingRequired)
                {
                    GUI.Label(new Rect(160f, y, 1400f, 36f), "運営費が不足しているため、サポーターがさらに減ります。", _body);
                    y += 48f;
                }
            }

            int core = player != null ? player.CoreSupporters : 0;
            int light = player != null ? player.LightSupporters : 0;
            GUI.Label(new Rect(160f, y, 1400f, 40f), SupporterLine("コア", core, coreDelta), _body);
            y += 48f;
            GUI.Label(new Rect(160f, y, 1400f, 40f), SupporterLine("ライト", light, lightDelta), _body);
        }

        /// <summary>試合後の画面の地。ロッカールームの絵に、画面ごとの色を重ねて白い文字を読みやすくする。</summary>
        void DrawBoard(Color color)
        {
            color.a = BoardOverlayAlpha;
            MatchBackdrop.Draw(color);
            GUI.color = new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTexture(new Rect(80f, 150f, 1760f, 740f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawHeading(Fixture fixture, Club player, string title)
        {
            var result = fixture.Result;
            string kind = fixture.IsLeague ? "リーグ" : "カップ";
            GUI.Label(new Rect(120f, 28f, 800f, 48f), title, _title);
            GUI.Label(new Rect(120f, 78f, 800f, 36f), kind + "  " + fixture.Date.ToString("M月d日"), _body);
            int homeGoals = result != null ? result.HomeGoals : 0;
            int awayGoals = result != null ? result.AwayGoals : 0;
            string pk = result != null && result.DecidedByPenalty ? "   " + result.PenaltyText(fixture.Home) : "";
            GUI.Label(
                new Rect(120f, 150f, 1680f, 64f),
                fixture.Home.Name + "   " + homeGoals + "  -  " + awayGoals + "   " + fixture.Away.Name + pk,
                _score);
            if (player == null || result == null) return;
            int sign = result.OutcomeFor(player);
            string outcome = sign > 0 ? "勝ち" : sign < 0 ? "負け" : "引き分け";
            if (result.DecidedByPenalty && sign != 0) outcome = "PK" + outcome;
            GUI.Label(new Rect(120f, 214f, 400f, 36f), outcome, _title);
        }

        static void DrawRatingRow(float y, float width, float rowH, string position, string name, string goals, string rating, GUIStyle style)
        {
            GUI.Label(new Rect(0f, y, 160f, rowH), position, style);
            GUI.Label(new Rect(170f, y, width - 420f, rowH), name, style);
            GUI.Label(new Rect(width - 240f, y, 100f, rowH), goals, style);
            GUI.Label(new Rect(width - 120f, y, 120f, rowH), rating, style);
        }

        void DrawOpponentRating(Fixture fixture, Club viewer)
        {
            if (fixture == null || viewer == null) return;
            var opponent = fixture.Home == viewer ? fixture.Away : fixture.Away == viewer ? fixture.Home : null;
            if (opponent == null) return;
            GUI.Label(new Rect(1180f, 78f, 680f, 40f), "相手総合力", _title);
            GUI.Label(new Rect(1180f, 122f, 680f, 56f), ClubDialogView.FormatRating(opponent), _score);
            GUI.Label(new Rect(1180f, 182f, 680f, 36f), opponent.Name, _body);
        }

        float AttendanceLine(Fixture fixture, float y)
        {
            if (fixture == null || fixture.StadiumCapacity <= 0) return y;
            double rate = 100d * fixture.Attendance / fixture.StadiumCapacity;
            GUI.Label(
                new Rect(160f, y, 1500f, 40f),
                "入場者  " + fixture.Attendance.ToString("N0", CultureInfo.InvariantCulture)
                + " / " + fixture.StadiumCapacity.ToString("N0", CultureInfo.InvariantCulture)
                + "    収容率 " + rate.ToString("0.0", CultureInfo.InvariantCulture) + "%",
                _body);
            return y + 48f;
        }

        float MoneyLine(float y, string label, BigInteger amount, bool income)
        {
            string text = "0";
            if (amount != 0)
            {
                string digits = Money(BigInteger.Abs(amount));
                text = income && amount > 0 ? "+" + digits : "-" + digits;
            }

            GUI.Label(new Rect(160f, y, 340f, 40f), label, _body);
            GUI.Label(new Rect(520f, y, 400f, 40f), text, _scoreRight);
            return y + 48f;
        }

        static string SupporterLine(string label, int before, int delta)
        {
            return label + "  " + before.ToString("N0", CultureInfo.InvariantCulture)
                + " → " + (before + delta).ToString("N0", CultureInfo.InvariantCulture)
                + "  （" + Signed(delta) + "）";
        }

        static string Signed(int value)
        {
            if (value > 0) return "+" + value.ToString(CultureInfo.InvariantCulture);
            return value.ToString(CultureInfo.InvariantCulture);
        }

        static string Money(BigInteger amount)
        {
            if (amount < 0) amount = -amount;
            return MoneyText.Format(amount);
        }

        void EnsureStyles(Font font)
        {
            if (_title != null && _font == font) return;
            _font = font;
            _title = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _score = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                wordWrap = false,
                normal = { textColor = Color.white }
            };
            _body = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 24,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            _row = new GUIStyle(_body)
            {
                fontSize = 22,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _scoreRight = new GUIStyle(_body)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _name = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Color.black }
            };
            _elevenName = new GUIStyle(_name) { fontSize = ElevenNameFont };
            _bigScore = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 128,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Color.black }
            };
            _bigScoreRight = new GUIStyle(_bigScore) { alignment = TextAnchor.MiddleRight };
            _bigScoreLeft = new GUIStyle(_bigScore) { alignment = TextAnchor.MiddleLeft };
        }
    }
}
