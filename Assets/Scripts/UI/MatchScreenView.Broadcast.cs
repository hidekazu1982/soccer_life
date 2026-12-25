using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 試合中のテレビ中継風の表示（版 2.00。Figma「4. 試合」の game_broadcast_*、部品は「部品」ページの broadcast）。
    /// ・左上のスコアバグ（クラブカラーの帯・クラブ名・スコア）と、その下の時間タブ（前半／後半・n'）
    /// ・右上のチャンネルロゴ（SL SPORTS）と LIVE
    /// ・ゴール：上下の黒帯 → 白・ゴールド・ネイビー（ネット模様）の帯が横切る → GOAL!! → 左上（時間タブの下）の得点者テロップ
    /// ・交代：左上（時間タブの下）に「交代 n'」の札と IN／OUT の行
    /// ・チャンスの切り替わり：ネイビーの帯が画面を覆い、攻めるクラブの色の帯とエンブレム・「〇〇の攻撃」を見せる
    /// 素材は Resources/Broadcast（2 倍の大きさの PNG）。数字と英字のフォントは Resources/Fonts の
    /// BarlowCondensed-Bold があればそれを、無ければ Anton-Regular を使う。日本語は今までのフォント。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        static readonly Color BcNavy = new Color(14f / 255f, 26f / 255f, 43f / 255f, 1f);
        static readonly Color BcGold = new Color(1f, 200f / 255f, 61f / 255f, 1f);
        static readonly Color BcGreen = new Color(46f / 255f, 170f / 255f, 90f / 255f, 1f);
        static readonly Color BcRed = new Color(229f / 255f, 57f / 255f, 53f / 255f, 1f);
        static readonly Color BcFace = new Color(0.86f, 0.93f, 0.85f, 1f);

        // ---- 位置（Figma の 1920×1080 のまま） ----
        static readonly Rect BcBug = new Rect(64f, 40f, 560f, 72f);
        static readonly Rect BcClockTab = new Rect(64f, 112f, 200f, 34f);
        static readonly Rect BcNetwork = new Rect(1920f - 64f - 310f, 40f, 310f, 72f);
        static readonly Rect BcLive = new Rect(1920f - 64f - 96f - 14f, 118f, 96f, 30f);
        // 版 2.01：選手（y 635〜980）にかぶらないよう、テロップは時間タブの下の空いている上の段（y 176〜）に出す。
        static readonly Rect BcTelop = new Rect(64f, 176f, 1100f, 150f);
        const float BcSubTop = 176f;
        const float BcSubRowHeight = 56f;
        const float BcSubRowGap = 8f;

        // ---- ゴール（回の進みの単位。シュートが入った ShotEnd から） ----
        const float BcWipeIn = 0.25f;
        const float BcWipeHold = 0.35f;
        const float BcWipeOut = 0.20f;
        const float BcCinemaBar = 120f;
        const float BcBandY = 230f;
        const float BcBandWidth = 2400f;
        const float BcBandHeight = 620f;
        const float BcScorerStart = 0.75f;
        const float BcScorerLength = 1.3f;
        const float BcTelopSlide = 0.12f;

        // ---- セーブ（回の進みの単位。GK が止めた ShotEnd から） ----
        const float BcSaveLength = 0.30f;
        const float BcSaveIn = 0.08f;
        const float BcSaveOut = 0.08f;
        const float BcSaveCenterX = 860f; // 右の勝負の札（x 1056 から）に重ならない所
        const float BcSaveCenterY = 300f;
        const float BcSaveShadow = 4f;
        const int BcSaveFontSize = 140;

        // ---- チャンスの切り替わりの帯 ----
        const float BcSweepTan = 0.364f; // tan 20°
        // チャンスの切り替わりの帯の素材（2400×960）の縦横比。縦横を同じ倍率で伸ばし、ネット模様を潰さない。
        const float BcSweepAspect = 2.5f;

        Texture2D _bcBug;
        Texture2D _bcBugHome;
        Texture2D _bcBugAway;
        Texture2D _bcClock;
        Texture2D _bcBadge;
        Texture2D _bcTelop;
        Texture2D _bcTelopAccent;
        Texture2D _bcSubRow;
        Texture2D _bcTag;
        Texture2D _bcChip;
        Texture2D _bcWipeNavy;
        Texture2D _bcWipeMask;
        Texture2D _bcSweepNavy;
        Texture2D _bcSweepMask;
        Texture2D _bcSweepNet;
        Texture2D _bcLogo;
        Texture2D _bcGoal;
        bool _bcLoaded;
        Font _bcNumFont;
        Font _bcStyleFont;
        GUIStyle _bcClub;
        GUIStyle _bcScore;
        GUIStyle _bcHalf;
        GUIStyle _bcMinute;
        GUIStyle _bcLiveText;
        GUIStyle _bcTelopName;
        GUIStyle _bcTelopInfo;
        GUIStyle _bcSubName;
        GUIStyle _bcSubTag;
        GUIStyle _bcInOut;
        GUIStyle _bcChipText;
        GUIStyle _bcSweepName;
        GUIStyle _bcSave;

        void EnsureBroadcast()
        {
            if (!_bcLoaded)
            {
                _bcLoaded = true;
                _bcBug = Resources.Load<Texture2D>("Broadcast/bc_scorebug_base");
                _bcBugHome = Resources.Load<Texture2D>("Broadcast/bc_scorebug_home_mask");
                _bcBugAway = Resources.Load<Texture2D>("Broadcast/bc_scorebug_away_mask");
                _bcClock = Resources.Load<Texture2D>("Broadcast/bc_clock_tab");
                _bcBadge = Resources.Load<Texture2D>("Broadcast/bc_badge_red");
                _bcTelop = Resources.Load<Texture2D>("Broadcast/bc_telop_base");
                _bcTelopAccent = Resources.Load<Texture2D>("Broadcast/bc_telop_accent_mask");
                _bcSubRow = Resources.Load<Texture2D>("Broadcast/bc_sub_row");
                _bcTag = Resources.Load<Texture2D>("Broadcast/bc_tag_gold");
                _bcChip = Resources.Load<Texture2D>("Broadcast/bc_chip_gold");
                _bcWipeNavy = Resources.Load<Texture2D>("Broadcast/bc_wipe_band_navy");
                _bcWipeMask = Resources.Load<Texture2D>("Broadcast/bc_wipe_band_mask");
                _bcSweepNavy = Resources.Load<Texture2D>("Broadcast/bc_sweep_band_navy");
                _bcSweepMask = Resources.Load<Texture2D>("Broadcast/bc_sweep_band_mask");
                _bcSweepNet = Resources.Load<Texture2D>("Broadcast/bc_sweep_band_net");
                _bcLogo = Resources.Load<Texture2D>("Broadcast/bc_logo_sl_sports");
                _bcGoal = Resources.Load<Texture2D>("Broadcast/bc_goal_logo");
                _bcNumFont = Resources.Load<Font>("Fonts/BarlowCondensed-Bold");
                if (_bcNumFont == null) _bcNumFont = Resources.Load<Font>("Fonts/Anton-Regular");
            }

            if (_bcClub != null && _bcStyleFont == _font) return;
            _bcStyleFont = _font;
            var num = _bcNumFont != null ? _bcNumFont : _font;
            var baseStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _bcClub = new GUIStyle(baseStyle) { fontSize = 26 };
            _bcScore = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 46 };
            _bcHalf = new GUIStyle(baseStyle) { fontSize = 16 };
            _bcMinute = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 24 };
            _bcLiveText = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 20, alignment = TextAnchor.MiddleLeft };
            _bcTelopName = new GUIStyle(baseStyle) { fontSize = 44, alignment = TextAnchor.MiddleLeft };
            _bcTelopInfo = new GUIStyle(baseStyle) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            _bcSubName = new GUIStyle(baseStyle) { fontSize = 26, alignment = TextAnchor.MiddleLeft };
            _bcSubTag = new GUIStyle(baseStyle) { fontSize = 22, alignment = TextAnchor.MiddleLeft };
            _bcInOut = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 24, alignment = TextAnchor.MiddleLeft };
            _bcChipText = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 18 };
            _bcSweepName = new GUIStyle(baseStyle) { fontSize = 52 };
            _bcSave = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = BcSaveFontSize };
        }

        static void BcTex(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null) return;
            GUI.color = color;
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }

        static Color BcKit(Club club)
        {
            if (club == null) return BcRed;
            Color c = AvatarLibrary.Kit(club.EmblemIndex).First;
            c.a = 1f;
            return c;
        }

        static Color BcAlpha(Color c, float alpha)
        {
            c.a *= alpha;
            return c;
        }

        /// <summary>幅に収まらないときは文字を小さくする。</summary>
        static void BcFit(Rect rect, string text, GUIStyle style, Color color, int size, int min)
        {
            style.fontSize = size;
            while (style.fontSize > min && style.CalcSize(new GUIContent(text)).x > rect.width)
                style.fontSize--;
            Label(rect, text, style, color);
            style.fontSize = size;
        }

        // =========================================================== スコアバグ・時計・ロゴ

        /// <summary>左上のスコアバグと右上のロゴ・LIVE（版 2.00。今までの中央のスコア札と左右のエンブレムの代わり）。</summary>
        void DrawBroadcastHeader(Fixture fixture, int home, int away, bool homePop, bool awayPop, float pop)
        {
            EnsureBroadcast();
            var homeClub = fixture != null ? fixture.Home : null;
            var awayClub = fixture != null ? fixture.Away : null;
            BcTex(BcBug, _bcBug, Color.white);
            BcTex(BcBug, _bcBugHome, BcKit(homeClub));
            BcTex(BcBug, _bcBugAway, BcKit(awayClub));
            BcFit(new Rect(BcBug.x + 46f, BcBug.y, 136f, BcBug.height), homeClub != null ? homeClub.Name ?? "" : "", _bcClub, Color.white, 26, 14);
            BcFit(new Rect(BcBug.x + 378f, BcBug.y, 136f, BcBug.height), awayClub != null ? awayClub.Name ?? "" : "", _bcClub, Color.white, 26, 14);
            BcScoreFigure(new Rect(BcBug.x + 192f, BcBug.y + 6f, 80f, 60f), home, homePop, pop);
            BcScoreFigure(new Rect(BcBug.x + 288f, BcBug.y + 6f, 80f, 60f), away, awayPop, pop);

            BcTex(BcNetwork, _bcLogo, Color.white);
            // 版 2.03：リプレイ中は LIVE の代わりに REPLAY の札。
            if (_bcReplay)
            {
                DrawReplayBadge();
                return;
            }

            BcTex(BcLive, _bcBadge, Color.white);
            float blink = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(UnityEngine.Time.unscaledTime * 2.2f));
            RoundRect(new Rect(BcLive.x + 16f, BcLive.y + 10f, 10f, 10f), new Color(1f, 1f, 1f, blink), 5f);
            Label(new Rect(BcLive.x + 32f, BcLive.y, 56f, BcLive.height), "LIVE", _bcLiveText, Color.white);
        }

        void BcScoreFigure(Rect rect, int value, bool pop, float t)
        {
            string text = value.ToString(CultureInfo.InvariantCulture);
            if (!pop)
            {
                Label(rect, text, _bcScore, BcNavy);
                return;
            }

            // 点が入ったら、数字を一度大きくしてゴールドに光らせ、戻す。
            float punch = 1.45f - 0.45f * Mathf.SmoothStep(0f, 1f, t);
            var matrix = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(punch, punch), matrix.MultiplyPoint3x4(rect.center));
            Color c = Color.Lerp(new Color(0.85f, 0.55f, 0f, 1f), BcNavy, Mathf.SmoothStep(0f, 1f, t));
            Label(rect, text, _bcScore, c);
            GUI.matrix = matrix;
        }

        /// <summary>スコアバグの下の時間タブ：左に「前半／後半」、右に「n'」。</summary>
        void DrawBroadcastClock(Fixture fixture, List<DuelEvent> events, int round)
        {
            if (events == null || events.Count == 0) return;
            EnsureBroadcast();
            var minutes = MinutesOf(fixture, events.Count);
            int index = Mathf.Clamp(round, 0, events.Count - 1);
            BcTex(BcClockTab, _bcClock, Color.white);
            Label(new Rect(BcClockTab.x + 4f, BcClockTab.y + 4f, 64f, 26f), FirstHalf(index, events.Count) ? "前半" : "後半", _bcHalf, Color.white);
            Label(new Rect(BcClockTab.x + 74f, BcClockTab.y, 110f, BcClockTab.height), MinuteText(minutes[index]), _bcMinute, BcNavy);
        }

        // =========================================================== ゴール

        /// <summary>
        /// シュートが入ったら：上下に黒帯、白・ゴールド・ネイビー（ネット模様）の帯が左から右へ横切り、真ん中に GOAL!! を弾ませる。
        /// 帯が抜けたあと、左上に得点者のテロップ（顔・名前・分・アシスト）を出す。
        /// </summary>
        void DrawBroadcastGoal(Fixture fixture, MatchResult result, int round, DuelEvent duel, float units)
        {
            if (duel == null || !duel.Goal || units < ShotEnd) return;
            EnsureBroadcast();
            float t = units - ShotEnd;
            float wipeEnd = BcWipeIn + BcWipeHold + BcWipeOut;
            if (t <= wipeEnd)
            {
                float inset = GameRunner.HorizontalEdgeInset;
                float vertical = GameRunner.VerticalEdgeInset;
                float fullWidth = GameRunner.ReferenceWidth + inset * 2f;
                float barIn = Smooth(Mathf.Clamp01(t / 0.12f));
                float barOut = 1f - Smooth(Mathf.Clamp01((t - wipeEnd + 0.15f) / 0.15f));
                float bar = (BcCinemaBar + vertical) * barIn * barOut;
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(-inset, -vertical, fullWidth, bar), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(-inset, GameRunner.ReferenceHeight + vertical - bar, fullWidth, bar), Texture2D.whiteTexture);
                GUI.color = Color.white;

                float enter = Smooth(Mathf.Clamp01(t / BcWipeIn));
                float leave = Smooth(Mathf.Clamp01((t - BcWipeIn - BcWipeHold) / BcWipeOut));
                float navyX = Mathf.Lerp(-inset - BcBandWidth - 400f, -inset - 240f, enter) + (fullWidth + BcBandWidth) * leave;
                BcTex(new Rect(navyX + 400f, BcBandY, BcBandWidth, BcBandHeight), _bcWipeMask, Color.white);
                BcTex(new Rect(navyX + 220f, BcBandY, BcBandWidth, BcBandHeight), _bcWipeMask, BcGold);
                BcTex(new Rect(navyX, BcBandY, BcBandWidth, BcBandHeight), _bcWipeNavy, Color.white);

                float logoIn = Mathf.Clamp01((t - BcWipeIn * 0.6f) / 0.18f);
                float logoAlpha = Smooth(logoIn) * (1f - leave);
                if (_bcGoal != null && logoAlpha > 0.01f)
                {
                    float scale = 1.6f * (1f + 0.35f * (1f - Smooth(logoIn)));
                    float w = 569f * scale;
                    float h = 360f * scale;
                    BcTex(new Rect(960f - w * 0.5f, 540f - h * 0.5f, w, h), _bcGoal, new Color(1f, 1f, 1f, logoAlpha));
                }
            }

            DrawScorerTelop(fixture, result, round, duel, t);
        }

        /// <summary>シュートが入らなかったら、画面の上の真ん中に「SAVE!」「POST!」「MISS!」を弾ませて出し、消す。</summary>
        void DrawBroadcastStop(DuelEvent duel, float units)
        {
            if (_bcReplay || duel == null || !duel.Breakthrough || duel.Goal) return;
            string text = duel.Saved ? "SAVE!" : duel.HitPost ? "POST!" : duel.Wide ? "MISS!" : null;
            if (text == null) return;
            float t = units - ShotEnd;
            if (t < 0f || t > BcSaveLength) return;
            EnsureBroadcast();
            float enter = Smooth(Mathf.Clamp01(t / BcSaveIn));
            float scale = Mathf.Lerp(1.3f, 1f, enter);
            float alpha = 1f - Mathf.Clamp01((t - (BcSaveLength - BcSaveOut)) / BcSaveOut);
            if (alpha <= 0.01f) return;

            const float width = 800f;
            const float height = 200f;
            var rect = new Rect(BcSaveCenterX - width * 0.5f, BcSaveCenterY - height * 0.5f, width, height);
            var matrix = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), matrix.MultiplyPoint3x4(rect.center));
            Label(new Rect(rect.x + BcSaveShadow, rect.y + BcSaveShadow, rect.width, rect.height), text, _bcSave, new Color(0f, 0f, 0f, alpha));
            Label(rect, text, _bcSave, BcAlpha(BcGold, alpha));
            GUI.matrix = matrix;
        }

        void DrawScorerTelop(Fixture fixture, MatchResult result, int round, DuelEvent duel, float t)
        {
            float local = t - BcScorerStart;
            if (local < 0f || local > BcScorerLength) return;
            var shooter = ShooterOf(duel);
            if (shooter == null) return;
            float slide = 1f - Smooth(Mathf.Clamp01(local / BcTelopSlide));
            float alpha = 1f - Mathf.Clamp01((local - (BcScorerLength - 0.15f)) / 0.15f);
            var minutes = MinutesOf(fixture, result.Events.Count);
            string minute = MinuteText(minutes[Mathf.Clamp(round, 0, minutes.Length - 1)]);
            string info = "GOAL!!  " + minute;
            if (duel.Assister != null && !string.IsNullOrEmpty(duel.Assister.Name))
                info += "　アシスト：" + duel.Assister.Name;
            DrawTelop(duel.AttackClub, shooter, shooter.PreferredPosition, shooter.Name ?? "", info, slide, alpha);
        }

        /// <summary>左上のテロップ（bc_telop。版 2.01 で左下から移した）。左端の色帯はクラブカラー、金の枠に顔、白い行に名前、紺の行に説明。</summary>
        void DrawTelop(Club club, Player player, Position position, string name, string info, float slide, float alpha)
        {
            if (alpha <= 0.01f) return;
            var rect = new Rect(BcTelop.x - 1300f * slide, BcTelop.y, BcTelop.width, BcTelop.height);
            BcTex(rect, _bcTelop, new Color(1f, 1f, 1f, alpha));
            BcTex(rect, _bcTelopAccent, BcAlpha(BcKit(club), alpha));
            var face = new Rect(rect.x + 42f, rect.y + 10f, 130f, 130f);
            GUI.color = BcAlpha(BcFace, alpha);
            GUI.DrawTexture(face, Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (player != null) BcDrawFace(face, player, position, club, alpha);
            BcFit(new Rect(rect.x + 210f, rect.y + 8f, 780f, 84f), name, _bcTelopName, BcAlpha(BcNavy, alpha), 44, 26);
            BcFit(new Rect(rect.x + 210f, rect.y + 92f, 760f, 50f), info, _bcTelopInfo, new Color(1f, 1f, 1f, alpha), 24, 16);
        }

        /// <summary>顔の枠に、横歩きの 1 コマを頭と上半身が入るように描く（上部の 11 人のカードと同じ切り方）。</summary>
        void BcDrawFace(Rect area, Player player, Position position, Club club, float alpha, float scale = 0.8f)
        {
            if (DrawMatchPhoto(area, player, club, alpha)) return;
            var frames = Frames(player, position, club);
            var walk = frames != null ? frames.WalkSide : null;
            if (walk == null || walk.Length == 0) return;
            var texture = walk[Mathf.Min(ElevenWalkFrame, walk.Length - 1)];
            if (texture == null) return;
            float frame = FrameSize * scale;
            float shift = (area.width - frame) * 0.5f;
            GUI.BeginGroup(area);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(shift + SheetLeft * scale, SheetTop * scale, SheetWidth * scale, SheetHeight * scale), texture, ScaleMode.StretchToFill, true);
            GUI.EndGroup();
            GUI.color = Color.white;
        }

        // =========================================================== 交代

        /// <summary>前の回のあとに交代があれば、この回の頭に左上へ「交代 n'」の札と IN／OUT の行を出す。何人もいれば下に積む。</summary>
        void DrawBroadcastSubstitutions(Fixture fixture, MatchResult result, int round, float units)
        {
            if (result == null || result.Substitutions == null || round <= 0) return;
            // 3D では出さない回があるので、前に見せた回からあとの交代をまとめて出す。
            int from = Use3D ? PreviousScene3D(result.Events, round) : round - 1;
            if (from < 0) from = 0;
            if (units < SubStart || units > SubStart + SubLength) return;
            EnsureBroadcast();
            var subs = new List<Substitution>();
            for (int i = 0; i < result.Substitutions.Count; i++)
            {
                var sub = result.Substitutions[i];
                if (sub != null && sub.Round >= from && sub.Round < round) subs.Add(sub);
            }

            if (subs.Count == 0) return;
            var minutes = MinutesOf(fixture, result.Events.Count);
            int minute = (minutes[round - 1] + minutes[Mathf.Min(round, minutes.Length - 1)]) / 2;
            float t = (units - SubStart) / SubLength;
            float enter = Smooth(Mathf.Clamp01((units - SubStart) / SubSlide));
            float alpha = enter * (1f - Mathf.Clamp01((t - 0.85f) / 0.15f));
            float dx = -700f * (1f - enter);
            float pair = BcSubRowHeight * 2f + BcSubRowGap * 2f;
            float y = BcSubTop; // 上から下へ積む
            for (int i = 0; i < subs.Count; i++)
            {
                var sub = subs[i];
                var club = sub.Home ? result.Home : result.Away;
                var tag = new Rect(64f + dx, y, 300f, 44f);
                BcTex(new Rect(tag.x, tag.y, 300f, 44f), _bcTag, new Color(1f, 1f, 1f, alpha));
                GUI.color = BcAlpha(BcKit(club), alpha);
                GUI.DrawTexture(new Rect(tag.x, tag.y, 10f, 44f + pair), Texture2D.whiteTexture);
                GUI.color = Color.white;
                BcFit(new Rect(tag.x + 22f, tag.y, 270f, 44f), "交代　" + MinuteText(minute) + "　" + (club != null ? club.Name ?? "" : ""), _bcSubTag, BcAlpha(BcNavy, alpha), 22, 14);
                DrawSubRow(new Rect(64f + dx, y + 50f, 640f, BcSubRowHeight), true, sub.In, alpha);
                DrawSubRow(new Rect(64f + dx, y + 50f + BcSubRowHeight + BcSubRowGap, 640f, BcSubRowHeight), false, sub.Out, alpha);
                y += pair + 44f + 16f;
            }
        }

        void DrawSubRow(Rect row, bool isIn, Player player, float alpha)
        {
            BcTex(row, _bcSubRow, new Color(1f, 1f, 1f, alpha));
            Color mark = BcAlpha(isIn ? BcGreen : BcRed, alpha);
            Label(new Rect(row.x + 18f, row.y, 30f, row.height), isIn ? "▲" : "▼", _bcSubTag, mark);
            Label(new Rect(row.x + 52f, row.y, 60f, row.height), isIn ? "IN" : "OUT", _bcInOut, mark);
            if (player == null) return;
            var chip = new Rect(row.x + 116f, row.y + 14f, 56f, 28f);
            BcTex(chip, _bcChip, new Color(1f, 1f, 1f, alpha));
            Label(new Rect(chip.x, chip.y, 52f, chip.height), player.PreferredPosition.ToString(), _bcChipText, BcAlpha(BcNavy, alpha));
            BcFit(new Rect(row.x + 186f, row.y, 420f, row.height), player.Name ?? "", _bcSubName, new Color(1f, 1f, 1f, alpha), 26, 16);
        }

        // =========================================================== チャンスの切り替わり

        /// <summary>
        /// チャンスの切り替わりの幕（版 2.00 で中継風に変更）。回の終わりに、攻めるクラブの色の帯・ゴールドの帯・
        /// ネイビー（ネット模様）の帯が左から画面を覆い、覆っている間は真ん中にエンブレムと「〇〇の攻撃」を出し、次の回の頭で右へ抜ける。
        /// 時間の割り振りは今までの DrawTransition と同じ。
        /// </summary>
        void DrawBroadcastTransition(List<DuelEvent> events, int round, float units, float progress)
        {
            if (events == null || events.Count < 2 || progress <= 0f || progress >= 1f) return;
            float weight = RoundWeight(events, round);
            float cover;
            bool closing;
            Club club;
            float holdStart = weight - TransitionHold;
            // 3D では出さない回があるので、次に見せる回のクラブを出す。
            int next = Use3D ? CurtainTo3D(events, round) : round < events.Count - 1 ? round + 1 : -1;
            bool opens = Use3D ? CurtainFrom3D(events, round) : round > 0;
            if (next >= 0 && units > holdStart - TransitionUnits)
            {
                cover = Mathf.Clamp01((units - (holdStart - TransitionUnits)) / TransitionUnits);
                closing = true;
                club = events[next].AttackClub;
            }
            else if (opens && units < TransitionUnits)
            {
                cover = 1f - Mathf.Clamp01(units / TransitionUnits);
                closing = false;
                club = events[round].AttackClub;
            }
            else
            {
                return;
            }

            EnsureBroadcast();
            float eased = Smooth(cover);
            float inset = GameRunner.HorizontalEdgeInset;
            float vertical = GameRunner.VerticalEdgeInset;
            float width = GameRunner.ReferenceWidth + inset * 2f;
            float screenHeight = GameRunner.ReferenceHeight + vertical * 2f + 40f;
            // 版 2.00 の直し：素材の縦横比を保ったまま、画面を覆いきれる大きさにする（以前は縦横を別々に伸ばしてネット模様が潰れていた）。
            float height = Mathf.Max(screenHeight, (width + 200f) / (BcSweepAspect - BcSweepTan * 2f));
            float bandWidth = height * BcSweepAspect;
            float slant = height * BcSweepTan;
            // 覆いきると帯の左上の角が画面の左端より左、右下の角が画面の右端より右に来る。
            float covered = -inset - slant - 50f;
            float x = closing
                ? Mathf.Lerp(-inset - bandWidth - 600f, covered, eased)
                : Mathf.Lerp(covered, width - inset + 600f, 1f - eased);
            float y = GameRunner.ReferenceHeight * 0.5f - height * 0.5f;
            var kit = BcKit(club);
            // 版 2.02：いちばん手前の大きな帯をクラブの色にし、ネット模様（bc_sweep_band_net、白い線だけ）を重ねる。
            // 先に走る細い帯はネイビーとゴールド。明るいクラブの色では、網目と文字を紺にする。
            bool light = BcTextOn(kit) == BcNavy;
            var bandRect = new Rect(x, y, bandWidth, height);
            BcTex(new Rect(x + 360f, y, bandWidth, height), _bcSweepMask, BcNavy);
            BcTex(new Rect(x + 180f, y, bandWidth, height), _bcSweepMask, BcGold);
            BcTex(bandRect, _bcSweepMask, kit);
            BcTex(bandRect, _bcSweepNet, light ? new Color(BcNavy.r, BcNavy.g, BcNavy.b, 0.22f) : new Color(1f, 1f, 1f, 0.28f));

            float show = Mathf.Clamp01((cover - 0.7f) / 0.3f);
            float hold = closing ? Mathf.Clamp01((units - holdStart) / TransitionHold) : 1f;
            float bump = closing && hold > 0f ? Mathf.Sin(Mathf.Clamp01(hold / 0.35f) * Mathf.PI) * 0.1f : 0f;
            if (show <= 0f) return;
            var emblem = Emblem(club);
            if (emblem != null)
            {
                // 版 2.00 の直し：エンブレムは横長（4:3）なので、比率を保って枠に収める。
                float w = 640f * (1f + bump);
                float h = 480f * (1f + bump);
                GUI.color = new Color(1f, 1f, 1f, show);
                GUI.DrawTexture(new Rect(960f - w * 0.5f, 410f - h * 0.5f, w, h), emblem, ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
            }

            string name = club != null ? (club.Name ?? "") + "　の攻撃" : "";
            var plate = new Rect(460f, 660f, 1000f, 84f);
            // 背景がクラブの色になったので、名前の下の線はゴールドにする。
            GUI.color = BcAlpha(BcGold, show);
            GUI.DrawTexture(new Rect(plate.x + 300f, plate.yMax + 4f, 400f, 8f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            BcFit(plate, name, _bcSweepName, BcAlpha(light ? BcNavy : Color.white, show), 52, 28);
        }
    }
}
