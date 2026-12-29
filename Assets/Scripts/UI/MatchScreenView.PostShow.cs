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
    /// 試合後の中継（版 2.05）。試合終了のボードのあと、同じピッチの上で
    /// ① 選手評価 → ② MOM のヒーローインタビュー → ③ 監督インタビュー → ④ 順位表と今後の日程
    /// の順に見せ、そのあと試合運営結果（今までの試合リザルトの画面）へ進む。時間は秒（GameRunner が数える）。
    /// 選手評価と MOM は自クラブの選手（MatchRatings.ForClub の一番上）。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        public const int PostShowSteps = 4;
        const float PsRatingsLength = 5.0f;
        const float PsInterviewPair = 3.8f;
        const float PsRankingLength = 5.5f;
        const float PsTypeSpeed = 22f; // 答えの文字の出る速さ（1 秒あたり）

        /// <summary>場面の長さ（秒）。手動のときは最後で止まり「次へ」を待つ。</summary>
        public static float PostShowLength(int step)
        {
            switch (step)
            {
                case 0: return PsRatingsLength;
                case 1:
                case 2: return PsInterviewPair * 2f;
                default: return PsRankingLength;
            }
        }

        /// <summary>画面をタップしたときに進める先。インタビューは次の問いの頭へ、ほかは場面の最後へ。</summary>
        public static float PostShowSkip(int step, float t)
        {
            float length = PostShowLength(step);
            if ((step == 1 || step == 2) && t < PsInterviewPair) return PsInterviewPair;
            return length;
        }

        GUIStyle _psRowName;
        GUIStyle _psScore;
        GUIStyle _psSmall;
        GUIStyle _psQuestion;
        GUIStyle _psAnswer;
        GUIStyle _psPlate;
        GUIStyle _psTable;
        GUIStyle _psTableRight;
        GUIStyle _psRating;
        GUIStyle _psInfo;
        Font _psFont;
        Texture2D _psInterviewBoard;
        Texture2D _psInterviewMic;

        /// <summary>インタビューの後ろのボード（Resources/MainScreen/bg_interview）を画面いっぱいに描く。絵が無ければ false。</summary>
        bool DrawInterviewBoard()
        {
            if (_psInterviewBoard == null) _psInterviewBoard = Resources.Load<Texture2D>("MainScreen/bg_interview");
            if (_psInterviewBoard == null) return false;
            float x = GameRunner.HorizontalEdgeInset;
            float y = GameRunner.VerticalEdgeInset;
            var canvas = new Rect(-x, -y, GameRunner.ReferenceWidth + x * 2f, GameRunner.ReferenceHeight + y * 2f);
            GUI.color = Color.white;
            GUI.DrawTexture(canvas, _psInterviewBoard, ScaleMode.ScaleAndCrop, false);
            OpDim(0.22f); // 手前の人と文字を目立たせる
            return true;
        }

        void EnsurePostShow()
        {
            EnsureOpening();
            if (_psRowName != null && _psFont == _font) return;
            _psFont = _font;
            var num = _bcNumFont != null ? _bcNumFont : _font;
            var baseStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _psRowName = new GUIStyle(baseStyle) { fontSize = 26 };
            _psScore = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 40, alignment = TextAnchor.MiddleRight };
            _psSmall = new GUIStyle(baseStyle) { fontSize = 20 };
            _psQuestion = new GUIStyle(baseStyle) { fontSize = 28, wordWrap = true, clipping = TextClipping.Clip };
            _psAnswer = new GUIStyle(baseStyle) { fontSize = 34, wordWrap = true, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip };
            _psPlate = new GUIStyle(baseStyle) { fontSize = 36, alignment = TextAnchor.MiddleCenter };
            _psTable = new GUIStyle(baseStyle) { fontSize = 24 };
            _psTableRight = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 26, alignment = TextAnchor.MiddleCenter };
            _psRating = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 72, alignment = TextAnchor.MiddleLeft };
            _psInfo = new GUIStyle(baseStyle) { fontSize = 26 };
        }

        /// <summary>試合後の中継の 1 場面を描く。step は 0〜3、t はその場面の経過（秒）。</summary>
        public void DrawPostShow(GameSession session, Fixture fixture, Club viewer, IMainCrowd crowd, int step, float t, Font font)
        {
            EnsureStyles(font);
            EnsureArt();
            if (fixture == null || fixture.Result == null) return;
            RememberFixture(fixture);
            if (fixture.Home != null) _standsKit = AvatarLibrary.Kit(fixture.Home.EmblemIndex);
            EnsurePostShow();
            _bcReplay = false;
            GUI.color = Color.white;
            // インタビュー（1＝ヒーロー、2＝監督）は会社の名前が並ぶボードの前。絵が無ければ今までどおりピッチ
            if ((step != 1 && step != 2) || !DrawInterviewBoard())
            {
                DrawEmptyPitch(fixture);
                OpDim(0.35f);
            }
            else if (Wants3D())
            {
                Main3DHook.MatchScene.RenderPitch(fixture.Home, fixture.Away); // 次の順位のボードで作り直さないように、開いたままにする
            }

            float alpha = Smooth(Mathf.Clamp01(t / OpIn));
            switch (step)
            {
                case 0:
                    DrawRatingsBoard(fixture, viewer, crowd, t, alpha);
                    break;
                case 1:
                    DrawHeroInterview(session, fixture, viewer, crowd, t);
                    break;
                case 2:
                    DrawManagerInterview(session, fixture, viewer, crowd, t);
                    break;
                default:
                    DrawStandingsBoard(session, fixture, viewer, alpha);
                    break;
            }

            GUI.color = Color.white;
        }

        // =========================================================== 共通

        /// <summary>試合結果の行（「2-1 勝ち」）。club から見た点と勝敗。</summary>
        static string ResultLine(Fixture fixture, Club club)
        {
            var result = fixture.Result;
            bool home = club == fixture.Home;
            int mine = home ? result.HomeGoals : result.AwayGoals;
            int theirs = home ? result.AwayGoals : result.HomeGoals;
            int outcome = result.OutcomeFor(club);
            string word = outcome > 0 ? "勝ち" : outcome < 0 ? "負け" : "引き分け";
            string pk = result.PenaltyText(club);
            return mine.ToString(CultureInfo.InvariantCulture) + "-" + theirs.ToString(CultureInfo.InvariantCulture)
                   + (string.IsNullOrEmpty(pk) ? "" : "（" + pk + "）") + "　" + word;
        }

        /// <summary>ボードの枠（bc_lineup_board と同じ形）。左上 origin、題字と右の帯の文字。</summary>
        void DrawPsBoard(Vector2 o, string title, string sub, float alpha)
        {
            var white = new Color(1f, 1f, 1f, alpha);
            OpDim(0.3f * alpha);
            BcTex(new Rect(o.x, o.y + 60f, 1400f, 800f), _opLineup, white);
            BcTex(new Rect(o.x, o.y, 640f, 72f), _opTitleBar, BcAlpha(BcGold, alpha));
            BcFit(new Rect(o.x + 24f, o.y, 580f, 72f), title, _opHeading, BcAlpha(BcNavy, alpha), 32, 20);
            BcTex(new Rect(o.x + 640f, o.y + 10f, 560f, 52f), _opClubBar, BcAlpha(BcBoardStatsBack, alpha));
            BcFit(new Rect(o.x + 660f, o.y + 10f, 520f, 52f), sub, _opClub, white, 24, 14);
        }

        /// <summary>顔の大きな枠（ゴールドの縁）。自クラブはメイン画面の絵、無ければ試合の絵。</summary>
        void DrawPsBust(Rect frame, Player player, Position position, Club club, IMainCrowd crowd, float alpha)
        {
            GUI.color = BcAlpha(BcGold, alpha);
            GUI.DrawTexture(frame, Texture2D.whiteTexture);
            GUI.color = BcAlpha(BcFace, alpha);
            var inner = new Rect(frame.x + 12f, frame.y + 12f, frame.width - 24f, frame.height - 24f);
            GUI.DrawTexture(inner, Texture2D.whiteTexture);
            GUI.color = Color.white;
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

        // =========================================================== ① 選手評価

        void DrawRatingsBoard(Fixture fixture, Club club, IMainCrowd crowd, float t, float alpha)
        {
            var o = new Vector2(260f - 80f * (1f - alpha), 60f);
            DrawPsBoard(o, "PLAYER RATINGS　選手評価", (club != null ? club.Name ?? "" : "") + "　" + ResultLine(fixture, club), alpha);
            var ratings = MatchRatings.ForClub(fixture, club);
            if (ratings.Count == 0) return;
            var mom = ratings[0];
            var result = fixture.Result;
            bool home = club == fixture.Home;
            var xi = home ? result.HomeXi : result.AwayXi;
            int shown = Mathf.Min(ratings.Count, 14);
            for (int i = 0; i < shown; i++)
            {
                var row = ratings[i];
                int column = i / 7;
                int line = i % 7;
                // Figma post_1_ratings：列は 600 おき、行は 560（右の列がボードの斜めの端からはみ出さない幅）。
                // 上から順に少しずつ遅れて出す。
                float pop = Smooth(Mathf.Clamp01((t - 0.2f - i * 0.08f) / 0.2f)) * alpha;
                if (pop <= 0.01f) continue;
                var rect = new Rect(o.x + 40f + column * 600f + 30f * (1f - pop), o.y + 110f + line * 96f, 560f, 76f);
                bool isMom = row == mom;
                BcTex(rect, _opBench, BcAlpha(isMom ? BcGold : BcBoardStatsBack, pop));
                var text = isMom ? BcNavy : Color.white;
                var position = PositionOf(row.Player, xi);
                // 版 2.07：ポジションの札はポジションの色（GK 赤・DF 青・MF 黄・FW 緑）。
                var chip = new Rect(rect.x + 14f, rect.y + 22f, 56f, 32f);
                Color group = PositionUtility.GroupColor(PositionUtility.GroupOf(position));
                BcTex(chip, _opPos, BcAlpha(group, pop));
                Label(new Rect(chip.x, chip.y, 50f, chip.height), ShortPosition(position), _opPosText, BcAlpha(BcTextOn(group), pop));
                BcFit(new Rect(rect.x + 84f, rect.y, 300f, rect.height), row.Player != null ? row.Player.Name ?? "" : "", _psRowName, BcAlpha(text, pop), 26, 16);
                string stats = (row.Goals > 0 ? "G" + row.Goals.ToString(CultureInfo.InvariantCulture) + " " : "")
                               + (row.Assists > 0 ? "A" + row.Assists.ToString(CultureInfo.InvariantCulture) + " " : "")
                               + (row.Saves > 0 ? "S" + row.Saves.ToString(CultureInfo.InvariantCulture) : "");
                Label(new Rect(rect.x + 330f, rect.y, 110f, rect.height), isMom ? "MOM " + stats : stats, _psSmall, BcAlpha(isMom ? BcNavy : BcGold, pop));
                Color scoreColor = isMom ? BcNavy : row.Score >= 7.5d ? BcGold : row.Score < 5.5d ? new Color(0.75f, 0.78f, 0.82f, 1f) : Color.white;
                Label(new Rect(rect.x + 410f, rect.y, 110f, rect.height), row.Score.ToString("0.0", CultureInfo.InvariantCulture), _psScore, BcAlpha(scoreColor, pop));
            }
        }

        static Position PositionOf(Player player, LineupSlot[] xi)
        {
            if (player == null) return Position.CF;
            if (xi != null)
                for (int i = 0; i < xi.Length; i++)
                    if (xi[i] != null && xi[i].Player == player) return xi[i].Slot;
            return player.PreferredPosition;
        }

        // =========================================================== ②③ インタビュー

        void DrawHeroInterview(GameSession session, Fixture fixture, Club club, IMainCrowd crowd, float t)
        {
            var ratings = MatchRatings.ForClub(fixture, club);
            if (ratings.Count == 0 || ratings[0].Player == null) return;
            var mom = ratings[0];
            var result = fixture.Result;
            var xi = club == fixture.Home ? result.HomeXi : result.AwayXi;
            var position = PositionOf(mom.Player, xi);
            string[] lines = InterviewLines.Hero(mom, fixture, club, position == Position.GK);
            string plate = mom.Player.Name ?? "";
            string info = "MOM"
                          + (mom.Goals > 0 ? "　" + mom.Goals.ToString(CultureInfo.InvariantCulture) + "得点" : "")
                          + (mom.Assists > 0 ? "　" + mom.Assists.ToString(CultureInfo.InvariantCulture) + "アシスト" : "")
                          + (mom.Saves > 0 ? "　" + mom.Saves.ToString(CultureInfo.InvariantCulture) + "セーブ" : "");
            string score = mom.Score.ToString("0.0", CultureInfo.InvariantCulture);
            DrawInterview("HERO INTERVIEW　ヒーローインタビュー", mom.Player, position, club, crowd, plate, info, lines, t, null, score, InterviewFace(fixture, club, true));
        }

        void DrawManagerInterview(GameSession session, Fixture fixture, Club club, IMainCrowd crowd, float t)
        {
            var manager = club != null && club.Team != null ? club.Team.Manager : null;
            string name = manager != null && !string.IsNullOrEmpty(manager.Name) ? manager.Name : "監督";
            int rank = 0;
            int teams = 0;
            if (session != null && fixture.IsLeague && session.Calendar != null)
            {
                var table = session.Calendar.LeagueTable();
                teams = table.Count;
                for (int i = 0; i < table.Count; i++)
                    if (table[i] == club) rank = i + 1;
            }

            string[] lines = InterviewLines.Manager(fixture, club, name, rank, teams);
            string info = (club != null ? club.Name ?? "" : "") + "　監督" + (rank > 0 ? "　現在 " + rank.ToString(CultureInfo.InvariantCulture) + " 位" : "");
            DrawInterview("MANAGER INTERVIEW　監督インタビュー", null, Position.CF, club, crowd, name, info, lines, t, manager, null, InterviewFace(fixture, club, false));
        }

        /// <summary>
        /// インタビューの表情（AdvExpressions.csv の id。版 2.79）。台詞と同じ勝ち負け（PK 戦も）で選ぶ。
        /// 勝ち＝笑顔、引き分け＝真剣、負け＝くやしい、3 点差以上の負けの選手＝涙。
        /// </summary>
        static string InterviewFace(Fixture fixture, Club club, bool player)
        {
            var result = fixture != null ? fixture.Result : null;
            if (result == null || club == null) return null;
            int outcome = result.OutcomeFor(club);
            if (outcome > 0) return "smile";
            if (outcome == 0) return "focus";
            int gap = Mathf.Abs(result.HomeGoals - result.AwayGoals);
            return player && gap >= 3 ? "tear" : "regret";
        }

        /// <summary>
        /// インタビューの画面：左上に題字、右に話す人の顔（大きな枠）と名前の札、左に「Q」の帯（インタビュアー）と答えの白い板。
        /// lines は Q1・A1・Q2・A2。前半（0〜PsInterviewPair）は 1 問目、後半は 2 問目。答えは 1 文字ずつ出す。
        /// </summary>
        Texture2D _psStand;
        string _psStandKey;

        /// <summary>インタビューの立ち絵（正面・999 の高さ）。同じ人なら作り直さない。選手はユニフォーム、監督（スタッフ）はスーツ。</summary>
        Texture2D PsStand(Player player, Position position, StaffMember staff, Club club, string expression = null)
        {
            string id = player != null ? player.Id : staff != null ? staff.Id : null;
            if (string.IsNullOrEmpty(id) || club == null) return null;
            string key = id + ":" + club.EmblemIndex + ":" + (player != null ? ((int)PositionUtility.GroupOf(position)).ToString() : "suit");
            bool photo = AvatarPhotos.EnabledInMatch;
            if (photo) key += ":3d:" + expression;
            if (_psStand != null && _psStandKey == key) return _psStand;
            if (photo)
            {
                var shot = player != null
                    ? AvatarPhotos.Stand(player.Name, player.Gender, club.EmblemIndex, AvatarLibrary.SheetHeight, true, false, expression)
                    : AvatarPhotos.Stand(staff, club.EmblemIndex, AvatarLibrary.SheetHeight, AvatarOutfit.Suit, true, false, expression);
                if (shot != null)
                {
                    if (_psStand != null) UnityEngine.Object.Destroy(_psStand);
                    _psStand = shot;
                    _psStandKey = key;
                    return _psStand;
                }
            }

            if (!_avatars.Ready) _avatars.Load();
            if (!_avatars.Ready) return null;
            if (_psStand != null) UnityEngine.Object.Destroy(_psStand);
            var kit = AvatarLibrary.Kit(club.EmblemIndex);
            _psStand = player != null
                ? _avatars.CreateStand(player.Id, kit, PositionUtility.GroupColor(PositionUtility.GroupOf(position)), AvatarLibrary.SheetHeight, AvatarOutfit.Uniform, talkFace: true, gender: player.Gender)
                : _avatars.CreateStand(staff.Id, kit, AvatarLibrary.NaturalHair(staff.Id), AvatarLibrary.SheetHeight, AvatarOutfit.Suit, talkFace: true, gender: staff.Gender);
            _psStandKey = _psStand != null ? key : null;
            return _psStand;
        }

        void DrawInterview(string title, Player player, Position position, Club club, IMainCrowd crowd, string plate, string info, string[] lines, float t, StaffMember staff = null, string score = null, string expression = null)
        {
            float alpha = Smooth(Mathf.Clamp01(t / OpIn));
            var white = new Color(1f, 1f, 1f, alpha);

            // Figma post_2_hero / post_3_manager：題字の帯は 900（英語と日本語の題字が 1 行に入る幅）。
            BcTex(new Rect(64f, 176f, 900f, 72f), _opTitleBar, BcAlpha(BcGold, alpha));
            BcFit(new Rect(88f, 176f, 840f, 72f), title, _opHeading, BcAlpha(BcNavy, alpha), 32, 20);

            // 話す人（右）。版 2.07：枠には入れず、キャラクターを胸から上（バストアップ）で大きく出す。
            // 版 2.08：歩きの小さな絵（168）を伸ばすと荒いので、会議室と同じ正面の立ち絵（999）を作って使う。監督はスーツ。答えを出している間は口パク。
            var texture = PsStand(player, position, staff, club, expression);
            bool usePhoto = AvatarPhotos.EnabledInMatch && texture != null;
            bool talking = false;
            if (lines != null && lines.Length >= 4)
            {
                float lt = t >= PsInterviewPair ? t - PsInterviewPair : t;
                string ans = t >= PsInterviewPair ? lines[3] : lines[1];
                talking = lt >= 0.7f && (lt - 0.7f) * PsTypeSpeed < (ans ?? "").Length;
            }
            if (texture != null) texture = AvatarLibrary.Face(texture, talking);
            if (usePhoto)
            {
                var figure = new Rect(1013f + 120f * (1f - alpha), 29f, 1030f, 1268f);
                GUI.color = white;
                GUI.DrawTexture(AvatarPhotos.StandArea(figure, texture), texture, ScaleMode.StretchToFill, true);
                if (_psInterviewMic == null) _psInterviewMic = Resources.Load<Texture2D>("MainScreen/interview_mic");
                if (_psInterviewMic != null)
                    GUI.DrawTexture(new Rect(198f, 658f, 1200f, 1200f), _psInterviewMic, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
            }
            else
            {
                var bust = new Rect(1180f + 120f * (1f - alpha), 110f, 700f, 700f);
                if (texture != null)
                {
                    // 絵の上から 75% ほど（頭から胸まで。キャラクターは頭が大きいので多めに）が枠の高さに入るように伸ばし、下を切る。
                    // ウサ耳などで絵が上に長い人は、大きさを変えず、枠を上へ広げて描く。
                    float tall = AvatarPhotos.StandTall(texture);
                    float h = bust.height / 0.75f;
                    float over = h * (tall - 1f);
                    h *= tall;
                    float w = h * (texture.width / (float)texture.height);
                    GUI.BeginGroup(new Rect(bust.x, bust.y - over, bust.width, bust.height + over));
                    GUI.color = white;
                    GUI.DrawTexture(new Rect((bust.width - w) * 0.5f, 0f, w, h), texture, ScaleMode.StretchToFill, true);
                    GUI.EndGroup();
                    GUI.color = Color.white;
                }
                else if (player != null)
                {
                    BcDrawFace(bust, player, position, club, alpha, 0.8f * bust.height / 130f * 0.75f);
                }
                else
                {
                    var emblem = Emblem(club);
                    if (emblem != null)
                    {
                        GUI.color = white;
                        GUI.DrawTexture(new Rect(bust.x + 120f, bust.y + 160f, bust.width - 240f, bust.height - 320f), emblem, ScaleMode.ScaleToFit, true);
                        GUI.color = Color.white;
                    }
                }
            }

            // 名前の札：名前、その下に評価（大きく）と MOM・得点など。監督は所属と順位。
            var plateRect = usePhoto
                ? new Rect(64f - 120f * (1f - alpha), 744f, 620f, 170f)
                : new Rect(1220f + 120f * (1f - alpha), 760f, 620f, 170f);
            BcTex(plateRect, _opBench, BcAlpha(BcNavy, alpha));
            BcFit(new Rect(plateRect.x + 20f, plateRect.y + 6f, plateRect.width - 60f, 64f), plate, _psPlate, white, 40, 22);
            if (!string.IsNullOrEmpty(score))
            {
                Label(new Rect(plateRect.x + 40f, plateRect.y + 74f, 120f, 84f), "評価", _psSmall, BcAlpha(BcGold, alpha));
                Label(new Rect(plateRect.x + 110f, plateRect.y + 70f, 170f, 90f), score, _psRating, BcAlpha(BcGold, alpha));
                BcFit(new Rect(plateRect.x + 290f, plateRect.y + 74f, plateRect.width - 330f, 84f), info, _psInfo, white, 26, 16);
            }
            else
            {
                BcFit(new Rect(plateRect.x + 20f, plateRect.y + 74f, plateRect.width - 60f, 84f), info, _psPlate, BcAlpha(BcGold, alpha), 28, 16);
            }

            if (lines == null || lines.Length < 4) return;
            bool second = t >= PsInterviewPair;
            float local = second ? t - PsInterviewPair : t;
            string question = second ? lines[2] : lines[0];
            string answer = second ? lines[3] : lines[1];
            float qIn = Smooth(Mathf.Clamp01((local - 0.15f) / 0.25f));
            float pairFade = second ? 1f : 1f - Mathf.Clamp01((t - (PsInterviewPair - 0.2f)) / 0.2f);

            // 問い（インタビュアー）。
            var q = new Rect(64f - 300f * (1f - qIn), 300f, 1120f, 96f);
            float qa = qIn * pairFade * alpha;
            BcTex(q, _opBench, BcAlpha(BcBoardStatsBack, qa));
            var chip = new Rect(q.x + 20f, q.y + 22f, 64f, 52f);
            BcTex(chip, _opPos, BcAlpha(BcGold, qa));
            Label(new Rect(chip.x, chip.y, 58f, chip.height), "Q", _bcTelopName, BcAlpha(BcNavy, qa));
            // 問いは長いので 2 行まで折り返す。
            Label(new Rect(q.x + 104f, q.y + 6f, 980f, q.height - 12f), question, _psQuestion, BcAlpha(Color.white, qa));

            // 答え（白い板に 1 文字ずつ）。
            float aStart = 0.7f;
            float aIn = Smooth(Mathf.Clamp01((local - aStart) / 0.2f));
            if (aIn <= 0f) return;
            float aa = aIn * pairFade * alpha;
            var a = new Rect(64f, 420f, 1120f, 300f);
            RoundRect(a, new Color(1f, 1f, 1f, 0.95f * aa), 14f);
            GUI.color = BcAlpha(BcGold, aa);
            GUI.DrawTexture(new Rect(a.x, a.y, 12f, a.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            Label(new Rect(a.x + 36f, a.y + 16f, 600f, 40f), plate, _psSmall, BcAlpha(BcBoardGold, aa));
            int shown = Mathf.Clamp(Mathf.FloorToInt((local - aStart) * PsTypeSpeed), 0, answer.Length);
            Label(new Rect(a.x + 36f, a.y + 60f, a.width - 72f, a.height - 76f), answer.Substring(0, shown), _psAnswer, BcAlpha(BcNavy, aa));
        }

        // =========================================================== ④ 順位表と今後の日程

        void DrawStandingsBoard(GameSession session, Fixture fixture, Club club, float alpha)
        {
            var o = new Vector2(260f - 80f * (1f - alpha), 60f);
            string sub = fixture.IsLeague
                ? "リーグLV " + (session != null ? session.LeagueLevel.ToString(CultureInfo.InvariantCulture) : "") + "　" + ClubDialogView.CompetitionLabel(session, fixture, club) + " 終了"
                : ClubDialogView.CompetitionLabel(session, fixture, club) + " 終了";
            DrawPsBoard(o, "STANDINGS　順位表", sub, alpha);
            var white = new Color(1f, 1f, 1f, alpha);
            if (session == null) return;

            // 左：順位表（自クラブのまわり 10 クラブ）。
            var table = session.Calendar.LeagueTable();
            int mine = 0;
            for (int i = 0; i < table.Count; i++)
                if (table[i] == club) mine = i;
            int first = Mathf.Clamp(mine - 4, 0, Mathf.Max(0, table.Count - 10));
            var head = new Rect(o.x + 40f, o.y + 96f, 860f, 40f);
            Label(new Rect(head.x + 10f, head.y, 60f, head.height), "順位", _psSmall, BcAlpha(BcGold, alpha));
            Label(new Rect(head.x + 90f, head.y, 300f, head.height), "クラブ", _psSmall, BcAlpha(BcGold, alpha));
            string[] heads = { "試合", "勝", "分", "負", "得失", "勝点" };
            for (int c = 0; c < heads.Length; c++)
                Label(new Rect(head.x + 420f + c * 72f, head.y, 72f, head.height), heads[c], _psSmall, BcAlpha(BcGold, alpha));

            for (int r = 0; r < 10 && first + r < table.Count; r++)
            {
                var team = table[first + r];
                bool isMine = team == club;
                var row = new Rect(head.x, head.yMax + 6f + r * 64f, 860f, 58f);
                BcTex(row, _opBench, BcAlpha(isMine ? BcGold : BcBoardStatsBack, alpha));
                var text = isMine ? BcNavy : Color.white;
                Label(new Rect(row.x + 10f, row.y, 60f, row.height), (first + r + 1).ToString(CultureInfo.InvariantCulture), _psTableRight, BcAlpha(text, alpha));
                var emblem = Emblem(team);
                if (emblem != null)
                {
                    GUI.color = white;
                    GUI.DrawTexture(new Rect(row.x + 80f, row.y + 6f, 60f, 46f), emblem, ScaleMode.ScaleToFit, true);
                    GUI.color = Color.white;
                }

                BcFit(new Rect(row.x + 150f, row.y, 260f, row.height), team != null ? team.Name ?? "" : "", _psTable, BcAlpha(text, alpha), 24, 14);
                if (team == null) continue;
                int played = team.Wins + team.Draws + team.Losses;
                int[] values = { played, team.Wins, team.Draws, team.Losses, team.GoalDifference, team.LeaguePoints };
                for (int c = 0; c < values.Length; c++)
                {
                    string value = c == 4 && values[c] > 0 ? "+" + values[c].ToString(CultureInfo.InvariantCulture) : values[c].ToString(CultureInfo.InvariantCulture);
                    Label(new Rect(row.x + 420f + c * 72f, row.y, 72f, row.height), value, _psTableRight, BcAlpha(text, alpha));
                }
            }

            // 右：今後の日程（自クラブのリーグの次の 4 試合）。
            Label(new Rect(o.x + 960f, o.y + 96f, 380f, 40f), "今後の日程", _opHeading, BcAlpha(BcGold, alpha));
            var next = new List<Fixture>();
            var fixtures = session.League.Fixtures;
            for (int i = 0; i < fixtures.Count; i++)
            {
                var f = fixtures[i];
                if (f == null || f.Result != null || (f.Home != club && f.Away != club)) continue;
                if (f.Date.Date <= fixture.Date.Date) continue;
                next.Add(f);
            }

            next.Sort((a, b) => a.Date.CompareTo(b.Date));
            if (next.Count == 0)
                Label(new Rect(o.x + 960f, o.y + 160f, 380f, 60f), "今季のリーグ戦は終わりました", _psSmall, white);
            for (int i = 0; i < next.Count && i < 4; i++)
            {
                var f = next[i];
                bool home = f.Home == club;
                var opponent = home ? f.Away : f.Home;
                // Figma post_4_standings：幅 320（ボードの斜めの端からはみ出さない）。
                var row = new Rect(o.x + 960f, o.y + 150f + i * 110f, 320f, 96f);
                BcTex(row, _opBench, BcAlpha(BcBoardStatsBack, alpha));
                Label(new Rect(row.x + 16f, row.y + 6f, 200f, 40f), f.Date.ToString("MM/dd", CultureInfo.InvariantCulture), _psTableRight, BcAlpha(BcGold, alpha));
                var tag = new Rect(row.x + 190f, row.y + 12f, 100f, 30f);
                BcTex(tag, _opPos, BcAlpha(home ? BcGold : BcBoardGold, alpha));
                Label(new Rect(tag.x, tag.y, 94f, tag.height), home ? "HOME" : "AWAY", _opPosText, BcAlpha(BcNavy, alpha));
                BcFit(new Rect(row.x + 16f, row.y + 48f, 290f, 44f), "vs　" + (opponent != null ? opponent.Name ?? "" : ""), _psTable, white, 24, 14);
            }
        }
    }

    /// <summary>
    /// 試合後のインタビューの言葉（版 2.05）。状況（勝ち・引き分け・負け、得点・アシスト・セーブ、点差、順位）で選ぶ。
    /// 返すのは [問い1, 答え1, 問い2, 答え2]。同じ状況でも試合ごとに少し変わるよう、試合の Id で選ぶ。
    /// </summary>
    public static class InterviewLines
    {
        static string Pick(string[] options, string seed)
        {
            if (options == null || options.Length == 0) return "";
            int hash = 17;
            if (seed != null)
                for (int i = 0; i < seed.Length; i++) hash = hash * 31 + seed[i];
            return options[(hash & 0x7fffffff) % options.Length];
        }

        public static string[] Hero(PlayerMatchRating mom, Fixture fixture, Club club, bool keeper)
        {
            string name = mom.Player != null ? mom.Player.Name ?? "" : "";
            string seed = (fixture.Id ?? "") + name;
            int outcome = fixture.Result.OutcomeFor(club);
            string reason = mom.Goals >= 2 ? mom.Goals + "ゴールの大活躍"
                : mom.Goals == 1 ? "見事なゴール"
                : mom.Assists > 0 ? "ゴールを生んだアシスト"
                : keeper && mom.Saves > 0 ? "チームを救う好セーブ"
                : "攻守にわたる活躍";

            string q1 = outcome > 0
                ? "今日のヒーローは" + name + "選手です！" + reason + "でした、おめでとうございます！"
                : outcome == 0
                    ? "今日のマン・オブ・ザ・マッチは" + name + "選手です。" + reason + "でした！"
                    : "敗れはしましたが、今日のマン・オブ・ザ・マッチは" + name + "選手です。";

            string a1;
            if (outcome > 0)
                a1 = mom.Goals > 0
                    ? Pick(new[] { "ありがとうございます！みんながつないでくれたボールなので、決めるだけでした！", "最高です！練習してきた形が出せてうれしいです！", "ずっと狙っていたので、入った瞬間は鳥肌が立ちました！" }, seed)
                    : keeper
                        ? Pick(new[] { "ありがとうございます！最後まで集中を切らさずに守れました！", "みんなが体を張ってくれたおかげです！" }, seed)
                        : Pick(new[] { "ありがとうございます！チーム全員で勝ち取った勝利です！", "自分の役目を果たせてよかったです！" }, seed);
            else if (outcome == 0)
                a1 = Pick(new[] { "ありがとうございます。でも、勝ちきれなかったのが悔しいです。", "いい場面もありましたが、もう一歩でした。" }, seed);
            else
                a1 = Pick(new[] { "結果がすべてなので、悔しいです。", "チームを勝たせられなかったのが残念です。" }, seed);

            string q2 = "最後に、サポーターの皆さんに一言お願いします！";
            string a2 = outcome > 0
                ? Pick(new[] { "いつも応援ありがとうございます！次の試合も勝ちます！", "皆さんの声が力になりました！次もよろしくお願いします！" }, seed)
                : outcome == 0
                    ? Pick(new[] { "応援ありがとうございました！次こそ勝利を届けます！", "次は必ず勝ち点3を取ります！" }, seed)
                    : Pick(new[] { "今日は申し訳ないです。次は必ず勝ちます！", "下を向かずに、次の試合で取り返します！" }, seed);
            return new[] { q1, a1, q2, a2 };
        }

        public static string[] Manager(Fixture fixture, Club club, string name, int rank, int teams)
        {
            string seed = (fixture.Id ?? "") + name;
            var result = fixture.Result;
            bool home = club == fixture.Home;
            int mine = home ? result.HomeGoals : result.AwayGoals;
            int theirs = home ? result.AwayGoals : result.HomeGoals;
            int outcome = result.OutcomeFor(club);
            string q1 = name + "監督です。今日の試合を振り返っていかがでしたか？";
            string a1;
            if (outcome > 0 && mine - theirs >= 3)
                a1 = Pick(new[] { "選手たちが最初から最後まで攻め続けてくれました。文句なしの内容です。", "狙いどおりの試合ができました。選手たちを褒めたいです。" }, seed);
            else if (outcome > 0)
                a1 = Pick(new[] { "苦しい時間もありましたが、粘り強く戦ってくれました。", "全員で守り、少ないチャンスを決めきれたのが大きいです。" }, seed);
            else if (outcome == 0)
                a1 = Pick(new[] { "勝ち点1を前向きにとらえたいです。ただ、決めるべきところで決めたかった。", "内容は悪くありませんでした。あとは決めきる力ですね。" }, seed);
            else if (theirs - mine >= 3)
                a1 = Pick(new[] { "完敗です。もう一度、守備から見直します。", "相手が上でした。私の責任です。" }, seed);
            else
                a1 = Pick(new[] { "悔しい結果です。細かいところの差が出ました。", "チャンスは作れていたので、そこを決めきれるようにします。" }, seed);

            string q2 = rank > 0 ? "現在 " + rank + " 位です。次の試合に向けて一言お願いします。" : "次の試合に向けて一言お願いします。";
            string a2;
            if (rank == 1)
                a2 = Pick(new[] { "首位にいますが、追われる立場です。一戦一戦、油断せずに戦います。", "この位置を最後まで守れるよう、準備します。" }, seed);
            else if (rank > 0 && rank <= 4)
                a2 = Pick(new[] { "上との差は小さいです。一つずつ勝って、上を狙います。", "優勝争いに食らいついていきます。" }, seed);
            else if (rank > 0 && teams > 0 && rank > teams - 4)
                a2 = Pick(new[] { "苦しい順位ですが、選手を信じて立て直します。", "ここからが勝負です。全員で巻き返します。" }, seed);
            else
                a2 = Pick(new[] { "いい準備をして、次も勝ち点を取りにいきます。", "今日の反省を生かして、次の試合に臨みます。" }, seed);
            return new[] { q1, a1, q2, a2 };
        }
    }
}
