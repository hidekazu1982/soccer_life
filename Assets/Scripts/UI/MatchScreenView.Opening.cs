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
    /// 試合前の中継オープニング（版 2.02。今までのスタメン紹介の画面の代わり。Figma「4. 試合」の match_opening_1〜6、
    /// 部品は bc_opening_band・bc_matchup_title・bc_lineup_board・bc_focus_card）。試合と同じピッチの上で、
    /// ① SL SPORTS の帯 → ② 対戦カード → ③ スタメン（手動のときはここで止まり「相手のスタメン」を待つ）
    /// → ③' 相手のスタメン（版 2.11。手動のときはここで止まり「キックオフ」を待つ）→ ④ 注目選手 → ⑤ 両チーム入場（選手が左右から歩いて入る） → ⑥ キックオフ（スコアバグと時間タブが上から入る）
    /// の順に見せ、そのまま試合の画面につなぐ。時間は秒（GameRunner が数える）。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        // ---- 場面の区切り（秒） ----
        // 版 2.08：対戦カードが一瞬で消えて読めなかったので、2 秒 → 3.5 秒にした（あとの場面は 1.5 秒ずつ後ろへ）。
        const float OpLogoEnd = 1.4f;
        const float OpTitleEnd = 4.9f;
        const float OpLineupEnd = 8.9f;
        // 版 2.11：自クラブのスタメンのあとに、相手のスタメン（4 秒）を足した。あとの場面は 4 秒ずつ後ろへ。
        const float OpOpponentEnd = 12.9f;
        const float OpFocusEnd = 14.7f;
        const float OpEntranceEnd = 16.5f;
        /// <summary>オープニングの長さ。ここで試合を始める。</summary>
        public const float OpeningLength = 17.5f;

        /// <summary>スタメンの場面の番号（0＝自クラブ、1＝相手）。スタメンの場面でなければ -1。</summary>
        public static int OpeningLineupIndex(float t)
        {
            if (t >= OpTitleEnd && t < OpLineupEnd) return 0;
            if (t >= OpLineupEnd && t < OpOpponentEnd) return 1;
            return -1;
        }

        /// <summary>手動のときに止める時刻（index 番目のスタメンが出きったところ）。止める所が残っていなければ -1。</summary>
        public static float OpeningHoldAt(int index)
        {
            if (index == 0) return OpTitleEnd + 0.5f;
            if (index == 1) return OpLineupEnd + 0.5f;
            return -1f;
        }

        /// <summary>止まっているスタメンのボタンを押したら、ここ（そのスタメンが引っ込み始めるところ）へ進める。</summary>
        public static float OpeningReleaseAt(int index) => index == 0 ? OpLineupEnd - 0.3f : OpOpponentEnd - 0.3f;

        /// <summary>スタメンの場面で出すボタンの文字。</summary>
        public static string OpeningButtonLabel(int index) => index == 0 ? "相手のスタメン" : "キックオフ";
        const float OpIn = 0.3f;
        const float OpOut = 0.25f;
        const float OpWalk = 1.4f;

        /// <summary>今の時刻でスタメン（キックオフのボタンを出す場面）か。</summary>
        public static bool OpeningShowsLineup(float t) => OpeningLineupIndex(t) >= 0;

        /// <summary>画面をタップしたときに進める先。スタメンより前ならスタメンの頭へ、スタメンのあとなら最後へ。スタメン中は進めない（-1）。</summary>
        public static float OpeningSkipTarget(float t)
        {
            if (t < OpTitleEnd) return OpTitleEnd;
            if (t >= OpOpponentEnd) return OpeningLength;
            return -1f;
        }

        Texture2D _opBand;
        Texture2D _opBandInner;
        Texture2D _opTitle;
        Texture2D _opTitleColor;
        Texture2D _opTitleInfo;
        Texture2D _opRing;
        Texture2D _opLineup;
        Texture2D _opTitleBar;
        Texture2D _opClubBar;
        Texture2D _opPos;
        Texture2D _opNameBar;
        Texture2D _opBench;
        Texture2D _opFocus;
        Texture2D _opFocusTag;
        readonly Texture2D[] _opConditions = new Texture2D[6];
        bool _opLoaded;
        Font _opStyleFont;
        GUIStyle _opTitleName;
        GUIStyle _opInfo;
        GUIStyle _opHeading;
        GUIStyle _opClub;
        GUIStyle _opPosText;
        GUIStyle _opName;
        GUIStyle _opOverall;
        GUIStyle _opBenchName;
        GUIStyle _opFocusName;
        GUIStyle _opFocusLine;
        GUIStyle _opTag;
        readonly List<Figure> _opCast = new List<Figure>();

        void EnsureOpening()
        {
            EnsureBoard();
            if (!_opLoaded)
            {
                _opLoaded = true;
                _opBand = Resources.Load<Texture2D>("Broadcast/bc_op_band_mask");
                _opBandInner = Resources.Load<Texture2D>("Broadcast/bc_op_band_inner_mask");
                _opTitle = Resources.Load<Texture2D>("Broadcast/bc_title_base");
                _opTitleColor = Resources.Load<Texture2D>("Broadcast/bc_title_color_mask");
                _opTitleInfo = Resources.Load<Texture2D>("Broadcast/bc_title_info_mask");
                _opRing = Resources.Load<Texture2D>("Broadcast/bc_title_ring");
                _opLineup = Resources.Load<Texture2D>("Broadcast/bc_lineup_base");
                _opTitleBar = Resources.Load<Texture2D>("Broadcast/bc_lineup_titlebar_mask");
                _opClubBar = Resources.Load<Texture2D>("Broadcast/bc_lineup_clubbar_mask");
                _opPos = Resources.Load<Texture2D>("Broadcast/bc_lineup_pos_mask");
                _opNameBar = Resources.Load<Texture2D>("Broadcast/bc_lineup_namebar_mask");
                _opBench = Resources.Load<Texture2D>("Broadcast/bc_lineup_bench_mask");
                _opFocus = Resources.Load<Texture2D>("Broadcast/bc_focus_base");
                _opFocusTag = Resources.Load<Texture2D>("Broadcast/bc_focus_tag_mask");
                // 版 2.11：クラブハウスの選手一覧と同じコンディションのアイコン（01〜05＝調子 80 以上から 20 点刻み、06＝怪我）。
                for (int i = 0; i < _opConditions.Length; i++)
                    _opConditions[i] = Resources.Load<Texture2D>("MainScreen/condition_" + (i + 1).ToString("00"));
            }

            if (_opTitleName != null && _opStyleFont == _font) return;
            _opStyleFont = _font;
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
            _opTitleName = new GUIStyle(baseStyle) { fontSize = 48 };
            _opInfo = new GUIStyle(baseStyle) { fontSize = 28 };
            _opHeading = new GUIStyle(baseStyle) { fontSize = 32, alignment = TextAnchor.MiddleLeft };
            _opClub = new GUIStyle(baseStyle) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            _opPosText = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 20 };
            _opName = new GUIStyle(baseStyle) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            _opOverall = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 20 };
            _opBenchName = new GUIStyle(baseStyle) { fontSize = 22, alignment = TextAnchor.MiddleLeft };
            _opFocusName = new GUIStyle(baseStyle) { fontSize = 56, alignment = TextAnchor.MiddleLeft };
            _opFocusLine = new GUIStyle(baseStyle) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            _opTag = new GUIStyle(baseStyle) { fontSize = 20 };
        }

        /// <summary>
        /// オープニングを描く。viewerSheet は自クラブ、opponentSheet は相手のスタメン（GameRunner の OpenLineup で組んだもの）。
        /// info は対戦カードの下の帯の文字（大会・節・日付など）。
        /// </summary>
        public void DrawOpening(Fixture fixture, Club viewer, TeamSheet viewerSheet, TeamSheet opponentSheet, IMainCrowd crowd, string info, float t, Font font)
        {
            EnsureStyles(font);
            EnsureArt();
            if (fixture == null) return;
            RememberFixture(fixture);
            if (fixture.Home != null) _standsKit = AvatarLibrary.Kit(fixture.Home.EmblemIndex);
            EnsureOpening();
            GUI.color = Color.white;
            if (t < OpFocusEnd || !Wants3D()) DrawEmptyPitch(fixture); // 3D の入場は、画面いっぱいの絵を自分で描く

            bool viewerHome = fixture.Home == viewer;
            var homeSheet = viewerHome ? viewerSheet : opponentSheet;
            var awaySheet = viewerHome ? opponentSheet : viewerSheet;
            if (t >= OpFocusEnd) DrawEntrance(fixture, homeSheet, awaySheet, t - OpFocusEnd);
            // 版 2.10：注目選手の立ち絵（999 の高さ）は作るのに少しかかるので、対戦カードの場面のうちに作っておく。
            if (t >= OpLogoEnd && t < OpFocusEnd) WarmFocusStand(viewer, viewerSheet);

            if (t < OpLogoEnd) DrawOpeningBand(t);
            else if (t < OpTitleEnd) DrawMatchupTitle(fixture, info, SceneAlpha(t, OpLogoEnd, OpTitleEnd), 1f, 0f, 0.35f);
            else if (t < OpLineupEnd) DrawLineupBoard(viewer, viewerSheet, crowd, t - OpTitleEnd, OpLineupEnd - OpTitleEnd, false);
            else if (t < OpOpponentEnd) DrawLineupBoard(viewerHome ? fixture.Away : fixture.Home, opponentSheet, crowd, t - OpLineupEnd, OpOpponentEnd - OpLineupEnd, true);
            else if (t < OpFocusEnd) DrawFocusCard(viewer, viewerSheet, crowd, SceneAlpha(t, OpOpponentEnd, OpFocusEnd));
            else if (t < OpEntranceEnd) DrawEntranceTelop(fixture, info, t - OpFocusEnd, OpEntranceEnd - OpFocusEnd);
            else DrawKickoff(fixture, info, t - OpEntranceEnd, OpeningLength - OpEntranceEnd);
            GUI.color = Color.white;
        }

        static float SceneAlpha(float t, float start, float end)
        {
            float enter = Smooth(Mathf.Clamp01((t - start) / OpIn));
            float leave = Smooth(Mathf.Clamp01((t - (end - OpOut)) / OpOut));
            return enter * (1f - leave);
        }

        void OpDim(float alpha)
        {
            if (alpha <= 0f) return;
            float inset = GameRunner.HorizontalEdgeInset;
            float vertical = GameRunner.VerticalEdgeInset;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(-inset, -vertical, GameRunner.ReferenceWidth + inset * 2f, GameRunner.ReferenceHeight + vertical * 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // =========================================================== ① SL SPORTS の帯

        void DrawOpeningBand(float t)
        {
            float alpha = SceneAlpha(t, 0f, OpLogoEnd);
            OpDim(0.25f * alpha);
            float enter = Smooth(Mathf.Clamp01(t / OpIn));
            float leave = Smooth(Mathf.Clamp01((t - (OpLogoEnd - OpOut)) / OpOut));
            float x = Mathf.Lerp(-2700f, -240f, enter) + 2700f * leave;
            BcTex(new Rect(x, 390f, 2400f, 300f), _opBand, BcGold);
            BcTex(new Rect(x + 60f, 420f, 2400f, 240f), _opBandInner, BcNavy);
            float logoIn = Smooth(Mathf.Clamp01((t - OpIn * 0.7f) / 0.2f)) * (1f - leave);
            if (logoIn > 0f)
            {
                float scale = 1f + 0.25f * (1f - logoIn);
                float w = 682f * scale;
                float h = 158f * scale;
                BcTex(new Rect(960f - w * 0.5f, 540f - h * 0.5f, w, h), _bcLogo, new Color(1f, 1f, 1f, logoIn));
            }
        }

        // =========================================================== ② 対戦カード

        /// <summary>bc_matchup_title（1600×420、左上 160,330）。scale と lift で ⑥ の縮みながら上へ動く形にも使う。</summary>
        void DrawMatchupTitle(Fixture fixture, string info, float alpha, float scale, float lift, float dim)
        {
            if (alpha <= 0.01f) return;
            OpDim(dim * alpha);
            var matrix = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), matrix.MultiplyPoint3x4(new Vector2(960f, 540f)));
            var o = new Vector2(160f, 330f - lift + 30f * (1f - Mathf.Min(1f, alpha * 2f)));
            var white = new Color(1f, 1f, 1f, alpha);
            BcTex(new Rect(o.x, o.y + 40f, 1600f, 300f), _opTitle, white);
            BcTex(new Rect(o.x + 60f, o.y + 40f, 88f, 300f), _opTitleColor, BcAlpha(BcKit(fixture.Home), alpha));
            BcTex(new Rect(o.x + 1500f, o.y + 40f, 88f, 300f), _opTitleColor, BcAlpha(BcKit(fixture.Away), alpha));
            // 版 2.07：クラブ名が長いと小さくなりすぎたので、エンブレムを 180 にして、名前をエンブレムの下（幅 600）に出す（Figma の bc_matchup_title と同じ）。
            DrawTitleEmblem(new Rect(o.x + 185f, o.y + 48f, 180f, 180f), fixture.Home, alpha);
            DrawTitleEmblem(new Rect(o.x + 1235f, o.y + 48f, 180f, 180f), fixture.Away, alpha);
            _opTitleName.alignment = TextAnchor.MiddleLeft;
            BcFit(new Rect(o.x + 185f, o.y + 232f, 600f, 80f), fixture.Home != null ? fixture.Home.Name ?? "" : "", _opTitleName, white, 44, 26);
            _opTitleName.alignment = TextAnchor.MiddleRight;
            BcFit(new Rect(o.x + 815f, o.y + 232f, 600f, 80f), fixture.Away != null ? fixture.Away.Name ?? "" : "", _opTitleName, white, 44, 26);
            _opTitleName.alignment = TextAnchor.MiddleCenter;
            BcTex(new Rect(o.x + 730f, o.y + 80f, 140f, 140f), _bcDuelVs, white);
            BcTex(new Rect(o.x + 300f, o.y + 340f, 1000f, 64f), _opTitleInfo, BcAlpha(BcGold, alpha));
            BcFit(new Rect(o.x + 320f, o.y + 340f, 960f, 64f), info ?? "", _opInfo, BcAlpha(BcNavy, alpha), 28, 18);
            GUI.matrix = matrix;
        }

        void DrawTitleEmblem(Rect ring, Club club, float alpha)
        {
            BcTex(ring, _opRing, new Color(1f, 1f, 1f, alpha));
            var emblem = Emblem(club);
            if (emblem == null) return;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(ring.x + 20f, ring.y + 20f, ring.width - 40f, ring.height - 40f), emblem, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
        }

        // =========================================================== ③ スタメン

        /// <summary>
        /// bc_lineup_board（1400×860、左上 64,60）。左にピッチの上の 11 人、右に控え。
        /// 版 2.11：顔の右上にコンディションのアイコン、クラブ名の右にスタメンの総合力（11 人の合計）。opponent なら相手のスタメン（右から入る）。
        /// </summary>
        void DrawLineupBoard(Club club, TeamSheet sheet, IMainCrowd crowd, float local, float length, bool opponent)
        {
            float enter = Smooth(Mathf.Clamp01(local / OpIn));
            float leave = Smooth(Mathf.Clamp01((local - (length - OpOut)) / OpOut));
            float alpha = enter * (1f - leave);
            if (alpha <= 0.01f) return;
            OpDim(0.45f * alpha);
            float side = opponent ? -1f : 1f;
            var o = new Vector2(64f - side * 80f * (1f - enter) - side * 80f * leave, 60f);
            var white = new Color(1f, 1f, 1f, alpha);
            BcTex(new Rect(o.x, o.y + 60f, 1400f, 800f), _opLineup, white);
            BcTex(new Rect(o.x, o.y, 640f, 72f), _opTitleBar, BcAlpha(BcGold, alpha));
            BcFit(new Rect(o.x + 24f, o.y, 580f, 72f), opponent ? "STARTING XI　相手のスタメン" : "STARTING XI　スタメン", _opHeading, BcAlpha(BcNavy, alpha), 32, 20);
            BcTex(new Rect(o.x + 640f, o.y + 10f, 500f, 52f), _opClubBar, BcAlpha(BcBoardStatsBack, alpha));
            string clubLine = (club != null ? club.Name ?? "" : "") + (sheet != null && sheet.Formation != null ? "　" + FormationShortName(sheet.Formation) : "");
            BcFit(new Rect(o.x + 660f, o.y + 10f, 460f, 52f), clubLine, _opClub, white, 24, 16);
            // スタメンの総合力（11 人の総合力の合計）。
            var power = new Rect(o.x + 1150f, o.y + 10f, 250f, 52f);
            RoundRect(power, BcAlpha(BcGold, alpha), 10f);
            _opClub.alignment = TextAnchor.MiddleCenter;
            BcFit(power, "総合力 " + StartingPower(sheet).ToString("N0", CultureInfo.InvariantCulture), _opClub, BcAlpha(BcNavy, alpha), 24, 14);
            _opClub.alignment = TextAnchor.MiddleLeft;

            var pitch = new Rect(o.x + 40f, o.y + 100f, 900f, 730f);
            GUI.color = new Color(46f / 255f, 110f / 255f, 64f / 255f, alpha);
            GUI.DrawTexture(pitch, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var lines = new Color(1f, 1f, 1f, 0.85f * alpha);
            RoundOutline(new Rect(pitch.x + 16f, pitch.y + 16f, pitch.width - 32f, pitch.height - 32f), lines, 3f, 0f);
            RoundOutline(new Rect(pitch.x + 250f, pitch.yMax - 166f, 400f, 150f), lines, 3f, 0f);
            if (sheet == null || sheet.Formation == null || sheet.StartingXi == null) return;

            var slots = sheet.Formation.Slots;
            for (int i = 0; i < sheet.StartingXi.Length && i < slots.Length; i++)
            {
                var lineup = sheet.StartingXi[i];
                if (lineup == null || lineup.Player == null) continue;
                var card = FormationLayout.Card(sheet.Formation.Type, i);
                float cx = pitch.x + 110f + Mathf.Clamp01((card.x + 130f - 424f) / 1072f) * (pitch.width - 220f);
                float cy = pitch.y + 70f + Mathf.Clamp01((card.y + 88f - 172f) / 737f) * (pitch.height - 190f);
                // 下の段（GK）から順に少しずつ遅れて出す。
                float pop = Smooth(Mathf.Clamp01((local - 0.15f - (1f - (cy - pitch.y) / pitch.height) * 0.35f) / 0.2f));
                DrawLineupEntry(new Vector2(cx, cy), lineup.Slot, lineup.Player, club, crowd, alpha * pop);
            }

            var bench = sheet.Bench ?? new Player[0];
            Label(new Rect(o.x + 980f, o.y + 110f, 380f, 50f), "控え", _opHeading, BcAlpha(BcGold, alpha));
            for (int i = 0; i < bench.Length && i < 7; i++)
            {
                var player = bench[i];
                if (player == null) continue;
                var row = new Rect(o.x + 980f, o.y + 170f + i * 92f, 380f, 76f);
                BcTex(row, _opBench, BcAlpha(BcBoardStatsBack, alpha));
                var face = new Rect(row.x + 12f, row.y + 8f, 60f, 60f);
                DrawOpFace(face, player, player.BestPosition(), club, crowd, alpha);
                BcFit(new Rect(row.x + 86f, row.y, 230f, row.height), player.BestPosition() + "  " + (player.Name ?? ""), _opBenchName, white, 22, 14);
                DrawOpCondition(new Rect(row.xMax - 52f, row.y + 19f, 38f, 39f), player, alpha);
            }
        }

        /// <summary>スタメン 11 人の総合力（表示の値）の合計。</summary>
        static int StartingPower(TeamSheet sheet)
        {
            if (sheet == null || sheet.StartingXi == null) return 0;
            int sum = 0;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot != null && slot.Player != null) sum += slot.Player.DisplayOverall;
            }

            return sum;
        }

        /// <summary>コンディションのアイコン。怪我は 06、それ以外は 80 以上から 20 点刻みで 01〜05（クラブハウスと同じ）。</summary>
        void DrawOpCondition(Rect rect, Player player, float alpha)
        {
            if (player == null || alpha <= 0.01f) return;
            int index;
            if (player.InjuryDays > 0) index = 5;
            else if (player.Condition >= 80) index = 0;
            else if (player.Condition >= 60) index = 1;
            else if (player.Condition >= 40) index = 2;
            else if (player.Condition >= 20) index = 3;
            else index = 4;
            var icon = _opConditions[index];
            if (icon == null) return;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
        }

        void DrawLineupEntry(Vector2 center, Position position, Player player, Club club, IMainCrowd crowd, float alpha)
        {
            if (alpha <= 0.01f) return;
            var face = new Rect(center.x - 42f, center.y - 42f, 84f, 84f);
            DrawOpFace(face, player, position, club, crowd, alpha);
            DrawOpCondition(new Rect(center.x + 22f, center.y - 54f, 38f, 39f), player, alpha);
            var pos = new Rect(center.x - 70f, center.y + 40f, 44f, 30f);
            // 版 2.07：ポジションの札はポジションの色（PositionUtility.GroupColor）。
            Color group = PositionUtility.GroupColor(PositionUtility.GroupOf(position));
            BcTex(pos, _opPos, BcAlpha(group, alpha));
            Label(new Rect(pos.x, pos.y, 40f, 30f), ShortPosition(position), _opPosText, BcAlpha(BcTextOn(group), alpha));
            var bar = new Rect(center.x - 26f, center.y + 40f, 120f, 30f);
            BcTex(bar, _opNameBar, BcAlpha(BcNavy, alpha));
            BcFit(new Rect(bar.x + 4f, bar.y, 108f, 30f), player.Name ?? "", _opName, new Color(1f, 1f, 1f, alpha), 18, 11);
            Label(new Rect(center.x - 70f, center.y + 70f, 140f, 24f), player.DisplayOverall.ToString("N0", CultureInfo.InvariantCulture), _opOverall, new Color(1f, 1f, 1f, alpha));
        }

        /// <summary>ゴールドの縁の顔枠。自クラブはメイン画面の絵（crowd）、無ければ試合の絵で、頭と肩が入るように描く。</summary>
        void DrawOpFace(Rect face, Player player, Position position, Club club, IMainCrowd crowd, float alpha)
        {
            RoundRect(face, BcAlpha(BcGold, alpha), 12f);
            var inner = new Rect(face.x + 4f, face.y + 4f, face.width - 8f, face.height - 8f);
            RoundRect(inner, BcAlpha(BcFace, alpha), 9f);
            if (player == null) return;
            if (DrawMatchPhoto(inner, player, club, alpha)) return;
            var texture = crowd != null ? crowd.WalkSide(player.Id) : null;
            if (texture != null)
            {
                float h = inner.height * 1.8f;
                float w = h * (texture.width / (float)texture.height);
                GUI.BeginGroup(inner);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect((inner.width - w) * 0.5f, inner.height * 0.02f, w, h), texture, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
                GUI.color = Color.white;
                return;
            }

            BcDrawFace(inner, player, position, club, alpha, 0.8f * inner.height / 130f);
        }

        /// <summary>フォーメーション名の「4-4-2 A」の A を外す。</summary>
        static string FormationShortName(Formation formation)
        {
            string name = formation.DisplayName ?? "";
            int space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }

        static string ShortPosition(Position position)
        {
            string text = position.ToString();
            return text.Length > 3 ? text.Substring(0, 3) : text;
        }

        // =========================================================== ④ 注目選手

        /// <summary>注目選手：自クラブのスタメン（GK 以外）で今季の得点が一番多い選手。誰も得点していなければ総合力が一番高い選手。</summary>
        void WarmFocusStand(Club club, TeamSheet sheet)
        {
            Position position;
            var player = FocusPlayer(sheet, out position);
            if (player == null) return;
            if (AvatarPhotos.EnabledInMatch) AvatarPhotos.Bust(player, club, club == _photoAway);
            else PsStand(player, position, null, club);
        }

        static Player FocusPlayer(TeamSheet sheet, out Position position)
        {
            position = Position.CF;
            Player best = null;
            if (sheet == null || sheet.StartingXi == null) return null;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot == null || slot.Player == null || slot.Slot == Position.GK) continue;
                var p = slot.Player;
                if (best == null
                    || p.SeasonGoals > best.SeasonGoals
                    || (p.SeasonGoals == best.SeasonGoals && p.Overall > best.Overall))
                {
                    best = p;
                    position = slot.Slot;
                }
            }

            return best;
        }

        /// <summary>bc_focus_card（900×300、左上 64,720。この場面はまだ選手がピッチにいないので Figma の位置のまま）。</summary>
        void DrawFocusCard(Club club, TeamSheet sheet, IMainCrowd crowd, float alpha)
        {
            Position position;
            var player = FocusPlayer(sheet, out position);
            if (player == null || alpha <= 0.01f) return;
            float slide = 1f - Mathf.Min(1f, alpha * 1.5f);
            var o = new Vector2(64f - 300f * slide, 720f);
            var white = new Color(1f, 1f, 1f, alpha);
            BcTex(new Rect(o.x, o.y + 20f, 900f, 260f), _opFocus, white);
            var frame = new Rect(o.x + 30f, o.y, 260f, 260f);
            GUI.color = BcAlpha(BcGold, alpha);
            GUI.DrawTexture(frame, Texture2D.whiteTexture);
            GUI.color = BcAlpha(BcFace, alpha);
            var inner = new Rect(frame.x + 12f, frame.y + 12f, 236f, 236f);
            GUI.DrawTexture(inner, Texture2D.whiteTexture);
            GUI.color = Color.white;
            // 版 2.10：メイン画面の歩きの絵（168 の高さ）を 2.5 倍に伸ばしていて荒かったので、
            // インタビューと同じ正面の立ち絵（999 の高さ）を使う。作れないときだけ歩きの絵。
            bool photo = DrawMatchPhoto(inner, player, club, alpha);
            var texture = photo ? null : PsStand(player, position, null, club);
            if (!photo && texture == null && crowd != null) texture = crowd.WalkSide(player.Id);
            if (texture != null)
            {
                float h = inner.height * 1.8f;
                float w = h * (texture.width / (float)texture.height);
                GUI.BeginGroup(inner);
                GUI.color = white;
                GUI.DrawTexture(new Rect((inner.width - w) * 0.5f, inner.height * 0.02f, w, h), texture, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
                GUI.color = Color.white;
            }
            else if (!photo)
            {
                BcDrawFace(inner, player, position, club, alpha, 0.8f * inner.height / 130f);
            }

            BcTex(new Rect(o.x + 310f, o.y + 40f, 220f, 40f), _opFocusTag, BcAlpha(BcGold, alpha));
            Label(new Rect(o.x + 310f, o.y + 40f, 200f, 40f), "注目選手", _opTag, BcAlpha(BcNavy, alpha));
            BcFit(new Rect(o.x + 310f, o.y + 86f, 560f, 84f), player.Name ?? "", _opFocusName, white, 56, 30);
            string type = PlayerTypeCatalog.Label(player.Type);
            BcFit(new Rect(o.x + 310f, o.y + 170f, 540f, 40f), position + (string.IsNullOrEmpty(type) ? "" : "　｜　" + type), _opFocusLine, BcAlpha(BcGold, alpha), 24, 16);
            string season = "今季 " + player.SeasonGoals.ToString(CultureInfo.InvariantCulture) + " 得点　"
                            + player.SeasonAssists.ToString(CultureInfo.InvariantCulture) + " アシスト　総合力 "
                            + player.DisplayOverall.ToString("N0", CultureInfo.InvariantCulture);
            BcFit(new Rect(o.x + 310f, o.y + 214f, 540f, 40f), season, _opFocusLine, white, 22, 14);
        }

        // =========================================================== ⑤ 両チーム入場

        /// <summary>選手が左右から歩いて入り、試合と同じ位置に立つ。3D の設定なら 3D で描き、2D か用意できないときは 2D を描く。</summary>
        void DrawEntrance(Fixture fixture, TeamSheet homeSheet, TeamSheet awaySheet, float local)
        {
            if (Wants3D())
            {
                var homeFive = PickEntranceFive(homeSheet);
                var awayFive = PickEntranceFive(awaySheet);
                Texture picture = Main3DHook.MatchScene.RenderEntrance(fixture.Home, fixture.Away, homeFive, awayFive, local);
                if (picture != null)
                {
                    float x = GameRunner.HorizontalEdgeInset;
                    float y = GameRunner.VerticalEdgeInset;
                    var canvas = new Rect(-x, -y, GameRunner.ReferenceWidth + x * 2f, GameRunner.ReferenceHeight + y * 2f);
                    GUI.color = Color.white;
                    GUI.DrawTexture(canvas, picture, ScaleMode.ScaleAndCrop, false);
                    return;
                }
            }

            if (Wants3D()) DrawField(true); // 3D の絵が用意できなかったとき
            _opCast.Clear();
            var home = PickFront(homeSheet, 3);
            for (int i = 0; i < home.Count; i++)
                _opCast.Add(new Figure { Player = home[i].Player, Position = home[i].Slot, Club = fixture.Home, Slot = AttackerSlot(i, home.Count), Offense = true, Alpha = 1f, Index = i });
            var away = PickBack(awaySheet);
            for (int i = 0; i < away.Count; i++)
            {
                bool keeper = away[i].Slot == Position.GK;
                _opCast.Add(new Figure { Player = away[i].Player, Position = away[i].Slot, Club = fixture.Away, Slot = keeper ? GoalkeeperSlot : FirstDefenderSlot + i, Offense = false, Alpha = 1f, Index = i });
            }

            for (int i = 0; i < _opCast.Count; i++)
            {
                // 並びの番号で少しずつ遅らせて、左右の外から歩いて入る。
                float p = Mathf.Clamp01((local - _opCast[i].Slot * 0.08f) / OpWalk);
                _opCast[i].Shift = -1100f * (1f - Smooth(p));
            }

            _opCast.Sort((a, b) =>
            {
                int byY = SlotOrigins[a.Slot].y.CompareTo(SlotOrigins[b.Slot].y);
                return byY != 0 ? byY : a.Slot.CompareTo(b.Slot);
            });
            float clock = UnityEngine.Time.time;
            for (int i = 0; i < _opCast.Count; i++)
                DrawFigure(_opCast[i], true, clock, null, 0f);
            for (int i = 0; i < _opCast.Count; i++)
                DrawName(_opCast[i], true);
        }

        /// <summary>3D 入場用の 5 人（前の選手から 4 人と GK 1 人）。人が足りなければ、いる人数だけ返す。</summary>
        static LineupSlot[] PickEntranceFive(TeamSheet sheet)
        {
            var list = new List<LineupSlot>(5);
            if (sheet == null || sheet.StartingXi == null) return list.ToArray();
            var order = new[] { PositionGroup.FW, PositionGroup.MF, PositionGroup.DF };
            for (int g = 0; g < order.Length && list.Count < 4; g++)
                for (int i = 0; i < sheet.StartingXi.Length && list.Count < 4; i++)
                {
                    var slot = sheet.StartingXi[i];
                    if (slot == null || slot.Player == null || slot.Slot == Position.GK) continue;
                    if (PositionUtility.GroupOf(slot.Slot) != order[g]) continue;
                    if (!ContainsPlayer(list, slot.Player)) list.Add(slot);
                }

            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot != null && slot.Player != null && slot.Slot == Position.GK && !ContainsPlayer(list, slot.Player))
                {
                    list.Add(slot);
                    break;
                }
            }

            return list.ToArray();
        }

        static bool ContainsPlayer(List<LineupSlot> list, Player player)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Player == player) return true;
            return false;
        }

        /// <summary>前の線（FW → MF → DF）から count 人。</summary>
        static List<LineupSlot> PickFront(TeamSheet sheet, int count)
        {
            var list = new List<LineupSlot>();
            if (sheet == null || sheet.StartingXi == null) return list;
            var order = new[] { PositionGroup.FW, PositionGroup.MF, PositionGroup.DF };
            for (int g = 0; g < order.Length && list.Count < count; g++)
                for (int i = 0; i < sheet.StartingXi.Length && list.Count < count; i++)
                {
                    var slot = sheet.StartingXi[i];
                    if (slot != null && slot.Player != null && PositionUtility.GroupOf(slot.Slot) == order[g]) list.Add(slot);
                }

            return list;
        }

        /// <summary>守備の 2 人（DF → MF）と GK。GK は最後。</summary>
        static List<LineupSlot> PickBack(TeamSheet sheet)
        {
            var list = new List<LineupSlot>();
            if (sheet == null || sheet.StartingXi == null) return list;
            var order = new[] { PositionGroup.DF, PositionGroup.MF, PositionGroup.FW };
            for (int g = 0; g < order.Length && list.Count < 2; g++)
                for (int i = 0; i < sheet.StartingXi.Length && list.Count < 2; i++)
                {
                    var slot = sheet.StartingXi[i];
                    if (slot != null && slot.Player != null && slot.Slot != Position.GK && PositionUtility.GroupOf(slot.Slot) == order[g]) list.Add(slot);
                }

            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot != null && slot.Player != null && slot.Slot == Position.GK)
                {
                    list.Add(slot);
                    break;
                }
            }

            return list;
        }

        /// <summary>「両チーム入場」のテロップ（左上の時間タブの下の位置。選手にかぶらないように）。</summary>
        void DrawEntranceTelop(Fixture fixture, string info, float local, float length)
        {
            float enter = Smooth(Mathf.Clamp01((local - 0.2f) / BcTelopSlide));
            float alpha = 1f - Mathf.Clamp01((local - (length - 0.2f)) / 0.2f);
            if (enter <= 0f || alpha <= 0.01f) return;
            var rect = new Rect(BcTelop.x - 1300f * (1f - enter), BcTelop.y, BcTelop.width, BcTelop.height);
            BcTex(rect, _bcTelop, new Color(1f, 1f, 1f, alpha));
            BcTex(rect, _bcTelopAccent, BcAlpha(BcGold, alpha));
            BcFit(new Rect(rect.x + 210f, rect.y + 8f, 780f, 84f), "両チーム入場", _bcTelopName, BcAlpha(BcNavy, alpha), 44, 26);
            string line = (fixture.Home != null ? fixture.Home.Name ?? "" : "") + "　vs　" + (fixture.Away != null ? fixture.Away.Name ?? "" : "")
                          + (string.IsNullOrEmpty(info) ? "" : "　｜　" + info);
            BcFit(new Rect(rect.x + 210f, rect.y + 92f, 760f, 50f), line, _bcTelopInfo, new Color(1f, 1f, 1f, alpha), 24, 14);
        }

        // =========================================================== ⑥ キックオフ

        /// <summary>スコアバグと時間タブ・ロゴ・LIVE が上から入る。最後の形は試合の最初の画面と同じ。</summary>
        /// <remarks>版 2.08：以前はここで対戦カードをもう一度出して 0.6 秒で縮ませていたが、入場のあとに急に出て一瞬で消える表示に見えたのでやめた。</remarks>
        void DrawKickoff(Fixture fixture, string info, float local, float length)
        {
            float drop = 160f * (1f - Smooth(Mathf.Clamp01((local - 0.2f) / 0.4f)));
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.Translate(new Vector3(0f, -drop, 0f));
            DrawBroadcastHeader(fixture, 0, 0, false, false, 1f);
            BcTex(BcClockTab, _bcClock, Color.white);
            Label(new Rect(BcClockTab.x + 4f, BcClockTab.y + 4f, 64f, 26f), "前半", _bcHalf, Color.white);
            Label(new Rect(BcClockTab.x + 74f, BcClockTab.y, 110f, BcClockTab.height), MinuteText(0), _bcMinute, BcNavy);
            GUI.matrix = matrix;
        }
    }
}
