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
    /// 版 2.09：試合前のロッカールーム（ADV）。試合の日に「試合開始」を押すと、中継のオープニングの前に見せる。
    /// 監督（スーツ）が左に立ち、相手の話 → 今日の作戦 → げき → キャプテン → 「おう！！」の順に話す。
    /// 版 2.10：作戦はプレイヤーが選ばない。監督が自分の得意戦術（Recommended）で決め、GameSession.SetTodayTactic で今日の試合に効く（MatchTactics）。
    /// 作戦の札 3 枚から選ぶ台詞（LockerAsk）は流れから外した（札を描く処理は残してある）。
    /// 手動はタップで次の台詞へ。AUTO は作戦・げき・「おう！！」だけの短い形。
    /// フルオートでは見せない。時間は秒（GameRunner が数える）。
    /// 3D の設定のときは 3D の部屋の劇で見せる（GameRunner.StartLockerTheater。札は DrawLockerCards）。ここの DrawLocker は、2D の設定のときと、劇が作れなかったときの画面。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        public const int LockerSituation = 0;
        public const int LockerAsk = 1;
        public const int LockerExplain = 2;
        public const int LockerCheer = 3;
        public const int LockerCaptain = 4;
        public const int LockerTeam = 5;

        static readonly int[] LockerFull = { LockerSituation, LockerExplain, LockerCheer, LockerCaptain, LockerTeam };
        static readonly int[] LockerShort = { LockerExplain, LockerCheer, LockerTeam };

        /// <summary>見せる台詞の順。AUTO は短い形。</summary>
        public static int[] LockerSequence(bool auto) => auto ? LockerShort : LockerFull;

        // 版 2.10：テンポが速くて話を読めなかったので、文字の出る速さを 1 秒 30 → 18 文字に落とし、
        // AUTO で打ち終わってから次へ進むまでを「2 秒 ＋ 1 文字 0.06 秒」（読む時間）にした（以前は一律 1.3 秒）。
        const float LkTypeDelay = 0.3f;
        const float LkTypeSpeed = 18f;
        const float LkHold = 2f;
        const float LkReadPerChar = 0.06f;
        /// <summary>AUTO のとき、作戦の札を出してからおすすめを選ぶまで（秒）。</summary>
        public const float LockerAutoPick = 2.2f;

        /// <summary>台詞を打ち終わる時刻（秒）。</summary>
        public static float LockerTyped(string text) => LkTypeDelay + (text ?? "").Length / LkTypeSpeed;

        /// <summary>AUTO のときの 1 台詞の長さ（秒）。</summary>
        public static float LockerLineLength(string text) => LockerTyped(text) + LkHold + (text ?? "").Length * LkReadPerChar;

        // ---- 配置（1920×1080）。Figma にはまだ描いていない。
        static readonly Rect LkManagerFigure = new Rect(29f, 27f, 965f, 1188f);
        static readonly Rect LkCaptainFigure = new Rect(947f, 27f, 965f, 1188f);
        static readonly Rect LkBox = new Rect(112f, 830f, 1696f, 210f);
        static readonly Rect LkPlate = new Rect(150f, 790f, 380f, 60f);
        static readonly Rect LkOpponent = new Rect(1120f, 40f, 736f, 170f);
        const float LkOptionX = 1120f;
        const float LkOptionY = 240f;
        const float LkOptionW = 736f;
        const float LkOptionH = 150f;
        const float LkOptionGap = 20f;

        GUIStyle _lkLine;
        GUIStyle _lkName;
        GUIStyle _lkOption;
        GUIStyle _lkSummary;
        GUIStyle _lkTag;
        GUIStyle _lkInfo;
        GUIStyle _lkShout;
        Font _lkFont;
        Texture2D _lkManager;
        string _lkManagerKey;
        Texture2D _lkCaptain;
        string _lkCaptainKey;

        void EnsureLocker()
        {
            EnsurePostShow();
            if (_lkLine != null && _lkFont == _font) return;
            _lkFont = _font;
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
            _lkLine = new GUIStyle(baseStyle) { fontSize = 38, wordWrap = true, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip };
            _lkName = new GUIStyle(baseStyle) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            _lkOption = new GUIStyle(baseStyle) { fontSize = 42 };
            _lkSummary = new GUIStyle(baseStyle) { fontSize = 24 };
            _lkTag = new GUIStyle(baseStyle) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            _lkInfo = new GUIStyle(baseStyle) { fontSize = 26 };
            _lkShout = new GUIStyle(baseStyle) { fontSize = 150, alignment = TextAnchor.MiddleCenter };
        }

        /// <summary>作戦の札の位置（i は 0〜2）。押したかどうかは GameRunner が MouseInReference で見る。</summary>
        public static Rect LockerOptionRect(int i) => new Rect(LkOptionX, LkOptionY + i * (LkOptionH + LkOptionGap), LkOptionW, LkOptionH);

        /// <summary>作戦の札を押せるか（台詞を打ち終わって札が出きったか）。</summary>
        public static bool LockerOptionsReady(LockerTalk talk, int step, float t, PlayingStyle? choice)
        {
            return talk != null && step == LockerAsk && !choice.HasValue && t >= LockerTyped(talk.Line(step, null)) + 0.45f;
        }

        /// <summary>
        /// ロッカールームを描く。step は LockerSituation〜LockerTeam、t はその台詞の経過（秒）。mouse は 1920×1080 の座標（札を明るくする）。
        /// </summary>
        public void DrawLocker(LockerTalk talk, int step, float t, PlayingStyle? choice, bool auto, string info, Vector2 mouse, Font font)
        {
            EnsureStyles(font);
            EnsureArt();
            EnsureLocker();
            GUI.color = Color.white;
            MatchBackdrop.Draw(new Color(0f, 0f, 0f, 0.12f));
            if (talk == null) return;

            string text = talk.Line(step, choice);
            bool managerSpeaks = step <= LockerCheer;
            bool typing = t < LockerTyped(text);

            // 監督（左）。キャプテンが話すときは少し暗くする。
            bool photo = AvatarPhotos.EnabledInMatch;
            var manager = LockerStand(talk.Manager, null, talk.Club, ref _lkManager, ref _lkManagerKey);
            if (manager != null)
            {
                var managerRect = photo ? AvatarPhotos.TalkStandRect(LkManagerFigure) : LkManagerFigure;
                GUI.color = managerSpeaks ? Color.white : new Color(0.7f, 0.7f, 0.7f, 1f);
                GUI.DrawTexture(TalkMotion.Apply(AvatarPhotos.StandArea(managerRect, manager), managerSpeaks && typing), AvatarLibrary.Face(manager, managerSpeaks && typing), ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
            }

            // キャプテン（右）。キャプテンの台詞から右から入る。
            if (step >= LockerCaptain)
            {
                var captain = LockerStand(null, talk.Captain, talk.Club, ref _lkCaptain, ref _lkCaptainKey);
                if (captain != null)
                {
                    float enter = step == LockerCaptain ? Smooth(Mathf.Clamp01(t / 0.35f)) : 1f;
                    var rect = photo ? AvatarPhotos.TalkStandRect(LkCaptainFigure) : LkCaptainFigure;
                    rect.x += (GameRunner.ReferenceWidth + GameRunner.HorizontalEdgeInset - rect.x) * (1f - enter);
                    bool talking = step == LockerCaptain && typing;
                    GUI.DrawTexture(TalkMotion.Apply(AvatarPhotos.StandArea(rect, captain), talking), AvatarLibrary.Face(captain, talking), ScaleMode.StretchToFill, true);
                }
            }

            // 左上：題字と試合の情報。
            BcTex(new Rect(64f, 40f, 900f, 72f), _opTitleBar, BcGold);
            BcFit(new Rect(88f, 40f, 840f, 72f), "LOCKER ROOM　ロッカールーム", _opHeading, BcNavy, 32, 20);
            if (!string.IsNullOrEmpty(info))
            {
                RoundRect(new Rect(64f, 120f, 900f, 48f), new Color(BcNavy.r, BcNavy.g, BcNavy.b, 0.8f), 8f);
                BcFit(new Rect(84f, 120f, 860f, 48f), info, _lkInfo, Color.white, 26, 16);
            }

            // 右上：相手。キャプテンが入ってきたら頭にかかるので消す。
            if (step < LockerCaptain) DrawLockerOpponent(talk);

            // 作戦の札（台詞を打ち終わってから）。
            if (step == LockerAsk && !typing && !choice.HasValue)
                DrawLockerOptions(talk, t - LockerTyped(text), auto, mouse);
            else if (choice.HasValue && step > LockerAsk && step <= LockerCheer)
                DrawLockerChosen(talk, choice.Value);

            // 「おう！！」は画面いっぱいに。
            if (step == LockerTeam) DrawLockerShout(t, 690f); // 顔にかからないよう、2 人の胸のあたり（台詞の枠のすぐ上）

            // 台詞の枠と名前の札。
            RoundRect(LkBox, new Color(1f, 1f, 1f, 0.94f), 14f);
            GUI.color = BcGold;
            GUI.DrawTexture(new Rect(LkBox.x, LkBox.y, 12f, LkBox.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            RoundRect(LkPlate, BcNavy, 10f);
            BcFit(new Rect(LkPlate.x + 16f, LkPlate.y, LkPlate.width - 32f, LkPlate.height), talk.Speaker(step), _lkName, BcGold, 30, 18);
            int shown = Mathf.Clamp(Mathf.FloorToInt((t - LkTypeDelay) * LkTypeSpeed), 0, text.Length);
            Label(new Rect(LkBox.x + 48f, LkBox.y + 34f, LkBox.width - 96f, LkBox.height - 48f), text.Substring(0, shown), _lkLine, BcNavy);
            // 手動のときは、打ち終わったら次へ進める印を出す（作戦を選ぶところは札を押す）。
            if (!auto && !typing && !(step == LockerAsk && !choice.HasValue))
            {
                float bob = Mathf.Abs(Mathf.Sin(UnityEngine.Time.unscaledTime * 4f)) * 8f;
                Label(new Rect(LkBox.xMax - 70f, LkBox.yMax - 60f + bob, 40f, 40f), "▼", _lkTag, BcNavy);
            }

            GUI.color = Color.white;
        }

        // 劇の場面の印
        public const string LockerSceneOpponent = "相手";
        public const string LockerSceneTactic = "作戦";
        public const string LockerSceneTalk = "話";
        public const string LockerSceneTeam = "おう";
        static readonly Rect LkCard = new Rect(1000f, 28f, 652f, 120f);

        /// <summary>ロッカールームの劇の札。左上に試合の情報、右上に相手か作戦、最後に「おう！！」。scene は今の場面の印、t はその場面になってからの秒数。</summary>
        public void DrawLockerCards(LockerTalk talk, string scene, float t, string info, Font font)
        {
            TheaterCards.Title("ロッカールーム", info, font);
            if (scene == LockerSceneOpponent && talk.Opponent != null)
            {
                DrawLockerCard("今日の相手", talk.Opponent.Name, talk.OpponentNote, Emblem(talk.Opponent), font);
            }
            else if (scene == LockerSceneTactic)
            {
                DrawLockerCard("今日の作戦", MatchTactics.Label(talk.Recommended), MatchTactics.Summary(talk.Recommended), null, font);
            }
            else if (scene == LockerSceneTeam)
            {
                EnsureStyles(font);
                EnsureLocker();
                DrawLockerShout(t, 790f); // みんなの足元。顔にかけない
            }
        }

        static void DrawLockerCard(string heading, string name, string note, Texture2D emblem, Font font)
        {
            TheaterCards.Fill(LkCard, TheaterCards.Navy, 32f);
            float x = LkCard.x + 36f;
            if (emblem != null)
            {
                TheaterCards.Fill(new Rect(LkCard.x + 16f, LkCard.y + 12f, 96f, 96f), Color.white, 48f);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(LkCard.x + 28f, LkCard.y + 24f, 72f, 72f), emblem, ScaleMode.ScaleToFit, true);
                x = LkCard.x + 134f;
            }

            float width = LkCard.xMax - 32f - x;
            TheaterCards.Text(new Rect(x, LkCard.y + 10f, width, 32f), heading, 22, 22, TheaterCards.Yellow, TextAnchor.MiddleLeft, font);
            TheaterCards.Text(new Rect(x, LkCard.y + 39f, width, 44f), name, 36, 20, Color.white, TextAnchor.MiddleLeft, font);
            TheaterCards.Text(new Rect(x, LkCard.y + 82f, width, 32f), note, 22, 14, TheaterCards.PaleText, TextAnchor.MiddleLeft, font);
        }

        /// <summary>大きな「おう！！」。少し大きく出て、すぐ元の大きさになる。</summary>
        void DrawLockerShout(float t, float centerY)
        {
            float pop = Smooth(Mathf.Clamp01(t / 0.25f));
            var matrix = GUI.matrix;
            float scale = 1f + 0.3f * (1f - pop);
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), matrix.MultiplyPoint3x4(new Vector2(960f, centerY)));
            Label(new Rect(366f, centerY - 94f, 1200f, 200f), "おう！！", _lkShout, new Color(0f, 0f, 0f, 0.6f * pop));
            Label(new Rect(360f, centerY - 100f, 1200f, 200f), "おう！！", _lkShout, BcAlpha(BcGold, pop));
            GUI.matrix = matrix;
        }

        void DrawLockerOpponent(LockerTalk talk)
        {
            if (talk.Opponent == null) return;
            RoundRect(LkOpponent, new Color(BcNavy.r, BcNavy.g, BcNavy.b, 0.88f), 12f);
            GUI.color = BcKit(talk.Opponent);
            GUI.DrawTexture(new Rect(LkOpponent.x, LkOpponent.y, 14f, LkOpponent.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var emblem = Emblem(talk.Opponent);
            if (emblem != null)
                GUI.DrawTexture(new Rect(LkOpponent.x + 34f, LkOpponent.y + 20f, 130f, 130f), emblem, ScaleMode.ScaleToFit, true);
            _lkTag.alignment = TextAnchor.MiddleLeft;
            Label(new Rect(LkOpponent.x + 190f, LkOpponent.y + 14f, 200f, 34f), "今日の相手", _lkTag, BcGold);
            _lkTag.alignment = TextAnchor.MiddleCenter;
            BcFit(new Rect(LkOpponent.x + 190f, LkOpponent.y + 50f, LkOpponent.width - 220f, 56f), talk.Opponent.Name ?? "", _lkOption, Color.white, 40, 22);
            BcFit(new Rect(LkOpponent.x + 190f, LkOpponent.y + 110f, LkOpponent.width - 220f, 40f), talk.OpponentNote, _lkInfo, new Color(0.85f, 0.88f, 0.95f, 1f), 26, 16);
        }

        void DrawLockerOptions(LockerTalk talk, float since, bool auto, Vector2 mouse)
        {
            for (int i = 0; i < talk.Options.Length; i++)
            {
                float enter = Smooth(Mathf.Clamp01((since - i * 0.08f) / 0.25f));
                if (enter <= 0f) continue;
                var style = talk.Options[i];
                var rect = LockerOptionRect(i);
                rect.x += 160f * (1f - enter);
                bool recommended = style == talk.Recommended;
                bool hover = enter >= 1f && rect.Contains(mouse);
                RoundRect(rect, BcAlpha(hover ? new Color(0.12f, 0.22f, 0.38f, 1f) : BcNavy, 0.94f * enter), 12f);
                if (recommended)
                    RoundOutline(rect, BcAlpha(BcGold, enter), 4f, 12f);
                Label(new Rect(rect.x + 32f, rect.y + 16f, 420f, 60f), MatchTactics.Label(style), _lkOption, BcAlpha(Color.white, enter));
                BcFit(new Rect(rect.x + 32f, rect.y + 86f, rect.width - 64f, 44f), MatchTactics.Summary(style), _lkSummary, BcAlpha(new Color(0.85f, 0.88f, 0.95f, 1f), enter), 24, 16);
                string tag = style == talk.ManagerStyle ? "★ 監督の得意" : style == talk.FitStyle ? "チームに合う" : null;
                if (tag != null)
                {
                    var tagRect = new Rect(rect.xMax - 220f, rect.y + 20f, 196f, 40f);
                    RoundRect(tagRect, BcAlpha(BcGold, enter), 20f);
                    Label(tagRect, tag, _lkTag, BcAlpha(BcNavy, enter));
                }
            }

            if (auto)
            {
                float k = Mathf.Clamp01(since / LockerAutoPick);
                Label(new Rect(LkOptionX, LkOptionY + 3f * (LkOptionH + LkOptionGap), LkOptionW, 36f),
                    "AUTO：おすすめ（" + MatchTactics.Label(talk.Recommended) + "）で進みます" + new string('.', 1 + (int)(k * 3f) % 3), _lkSummary, Color.white);
            }
        }

        void DrawLockerChosen(LockerTalk talk, PlayingStyle style)
        {
            var rect = new Rect(LkOptionX, LkOptionY, LkOptionW, LkOptionH);
            RoundRect(rect, BcAlpha(BcNavy, 0.94f), 12f);
            RoundOutline(rect, BcGold, 4f, 12f);
            Label(new Rect(rect.x + 32f, rect.y + 16f, 200f, 40f), "今日の作戦", _lkSummary, BcGold);
            Label(new Rect(rect.x + 32f, rect.y + 52f, 600f, 60f), MatchTactics.Label(style), _lkOption, Color.white);
            BcFit(new Rect(rect.x + 32f, rect.y + 106f, rect.width - 64f, 36f), MatchTactics.Summary(style), _lkSummary, new Color(0.85f, 0.88f, 0.95f, 1f), 22, 14);
        }

        /// <summary>正面の立ち絵（999）。監督はスーツ、選手はユニフォーム。同じ人なら作り直さない。</summary>
        Texture2D LockerStand(StaffMember staff, Player player, Club club, ref Texture2D cache, ref string cacheKey)
        {
            string id = player != null ? player.Id : staff != null ? staff.Id : null;
            if (string.IsNullOrEmpty(id) || club == null) return null;
            bool photo = AvatarPhotos.EnabledInMatch;
            string key = id + ":" + club.EmblemIndex + (photo ? ":3d" : "");
            if (cache != null && cacheKey == key) return cache;
            if (photo)
            {
                var shot = player != null
                    ? AvatarPhotos.Stand(player.Name, player.Gender, club.EmblemIndex, AvatarLibrary.SheetHeight, true)
                    : AvatarPhotos.Stand(staff, club.EmblemIndex, AvatarLibrary.SheetHeight, AvatarOutfit.Suit, true);
                if (shot != null)
                {
                    if (cache != null) UnityEngine.Object.Destroy(cache);
                    cache = shot;
                    cacheKey = key;
                    return cache;
                }
            }

            if (!_avatars.Ready) _avatars.Load();
            if (!_avatars.Ready) return null;
            if (cache != null) UnityEngine.Object.Destroy(cache);
            var kit = AvatarLibrary.Kit(club.EmblemIndex);
            cache = player != null
                ? _avatars.CreateStand(player.Id, kit, PositionUtility.GroupColor(PositionUtility.GroupOf(player.BestPosition())), AvatarLibrary.SheetHeight, AvatarOutfit.Uniform, talkFace: true, gender: player.Gender)
                : _avatars.CreateStand(staff.Id, kit, AvatarLibrary.NaturalHair(staff.Id), AvatarLibrary.SheetHeight, AvatarOutfit.Suit, talkFace: true, gender: staff.Gender);
            cacheKey = cache != null ? key : null;
            return cache;
        }
    }

    /// <summary>
    /// 版 2.09：ロッカールームで話す内容。試合の日に GameRunner が作る。
    /// 言葉はコードに直書き（InterviewLines と同じ）。足すときは CSV にしてもよい。
    /// </summary>
    public sealed class LockerTalk
    {
        public Club Club;
        public Club Opponent;
        public StaffMember Manager;
        public Player Captain;
        public PlayingStyle ManagerStyle;
        public PlayingStyle FitStyle;
        public PlayingStyle Recommended;
        public PlayingStyle[] Options;
        public string OpponentNote;
        string _situation;
        string _ask;
        string _opponentLead;
        string _cheer;

        public string ManagerName => Manager != null && !string.IsNullOrEmpty(Manager.Name) ? Manager.Name : "監督";

        public string Speaker(int step)
        {
            if (step <= MatchScreenView.LockerCheer) return "監督　" + ManagerName;
            if (step == MatchScreenView.LockerCaptain) return "キャプテン　" + (Captain != null ? Captain.Name ?? "" : "");
            return "選手たち";
        }

        public string Line(int step, PlayingStyle? choice)
        {
            switch (step)
            {
                case MatchScreenView.LockerSituation: return _situation;
                case MatchScreenView.LockerAsk: return _ask;
                case MatchScreenView.LockerExplain: return Explain(choice ?? Recommended);
                case MatchScreenView.LockerCheer: return _cheer;
                case MatchScreenView.LockerCaptain: return "聞いたな、みんな。今日も最後まで走りきるぞ！";
                default: return "おう！！";
            }
        }

        string Explain(PlayingStyle style)
        {
            // 版 2.10：監督が作戦を決めて伝える（相手の得意戦術 → 今日の作戦 → やること）。
            string head = (_opponentLead ?? "") + "今日は" + MatchTactics.Label(style) + "でいく。"
                + (style == ManagerStyle ? "俺のいちばん好きな形だ。" : "");
            switch (style)
            {
                case PlayingStyle.Possession: return head + "ボールを持って、パスで崩すぞ。焦らずにつなげ。";
                case PlayingStyle.Counter: return head + "まずは守る。奪ったら一気に前へ。少ないチャンスを決めきれ。";
                case PlayingStyle.HighPress: return head + "前から追い込んで奪え。前半から飛ばしていく。後半はきついが耐えろ。";
                case PlayingStyle.Direct: return head + "シンプルに前へ運べ。打てると思ったら迷わず打て。";
                default: return head + "いつもどおりだ。攻めも守りも、自分の役目を果たせ。";
            }
        }

        /// <summary>試合の日の話を作る。own・opponentSheet はその日のスタメン（ManagerLineupAi）。</summary>
        public static LockerTalk Build(GameSession session, Fixture fixture, Club club, TeamSheet own, TeamSheet opponentSheet)
        {
            var talk = new LockerTalk { Club = club };
            if (fixture == null || club == null) return talk;
            var opponent = fixture.Home == club ? fixture.Away : fixture.Home;
            talk.Opponent = opponent;
            talk.Manager = club.Team != null ? club.Team.Manager : null;
            talk.ManagerStyle = talk.Manager != null ? talk.Manager.FavoriteStyle : PlayingStyle.Balanced;
            talk.Captain = PickCaptain(own);
            talk.FitStyle = FitOf(own);
            talk.Recommended = talk.ManagerStyle;
            talk.Options = OptionsOf(talk.ManagerStyle, talk.FitStyle, fixture);

            // 相手の順位と得意戦術。
            int rank = 0;
            int ownRank = 0;
            if (session != null && fixture.IsLeague && session.Calendar != null)
            {
                var table = session.Calendar.LeagueTable();
                for (int i = 0; i < table.Count; i++)
                {
                    if (table[i] == opponent) rank = i + 1;
                    if (table[i] == club) ownRank = i + 1;
                }
            }

            var oppManager = opponent != null && opponent.Team != null ? opponent.Team.Manager : null;
            string oppStyle = oppManager != null ? MatchTactics.Label(oppManager.FavoriteStyle) : null;
            talk.OpponentNote = (rank > 0 ? "リーグ " + rank.ToString(CultureInfo.InvariantCulture) + " 位　" : fixture.IsCup ? "カップ戦　" : "")
                                + (oppStyle != null ? "監督の得意：" + oppStyle : "");

            // 力の比べ方：スタメン 11 人の総合力の平均。
            double ownPower = Power(own);
            double oppPower = Power(opponentSheet);
            double ratio = oppPower > 0d ? ownPower / oppPower : 1d;
            string name = opponent != null ? opponent.Name ?? "相手" : "相手";
            int pick = Pick(fixture, 2);

            if (fixture.IsCup)
                talk._situation = "今日はカップ戦だ。負ければそこで終わりの一発勝負。相手は" + name + "。";
            else if (ratio < 0.93d)
                talk._situation = "今日の相手は" + name + (rank > 0 ? "、いま " + rank.ToString(CultureInfo.InvariantCulture) + " 位だ。" : "だ。") + "力は向こうが上。だが、勝てない相手じゃない。";
            else if (ratio > 1.07d)
                talk._situation = "今日の相手は" + name + (rank > 0 ? "、いま " + rank.ToString(CultureInfo.InvariantCulture) + " 位だ。" : "だ。") + "数字の上ではこっちが有利だ。油断だけはするな。";
            else
                talk._situation = "今日の相手は" + name + (rank > 0 ? "、いま " + rank.ToString(CultureInfo.InvariantCulture) + " 位だ。" : "だ。") + "力は互角。最後まで走りきった方が勝つ。";

            talk._opponentLead = oppStyle != null ? "向こうは" + oppStyle + "で来るだろう。" : "";
            talk._ask = talk._opponentLead + "今日の戦い方を決めるぞ。";

            if (fixture.IsCup)
                talk._cheer = pick == 0 ? "一発勝負だ。悔いだけは残すな！" : "次へ進むのは俺たちだ。全部出しきってこい！";
            else if (ownRank == 1)
                talk._cheer = pick == 0 ? "首位の意地を見せろ！追われる側の強さを見せてこい！" : "首位だからこそ、今日も一戦必勝だ！";
            else if (ratio < 0.93d)
                talk._cheer = pick == 0 ? "相手が誰だろうと関係ない。俺たちのサッカーを見せてこい！" : "ジャイアントキリングを起こすぞ！";
            else if (ratio > 1.07d)
                talk._cheer = pick == 0 ? "格下だと思うな。全力で勝ちきってこい！" : "隙を見せるな。90 分、集中を切らすな！";
            else
                talk._cheer = pick == 0 ? "勝って、サポーターと一緒に喜ぼう！" : "最後の一歩で勝負が決まる。走り負けるな！";
            return talk;
        }

        /// <summary>選ぶ 3 つ：監督の得意、チームに合う作戦、そのほか（試合ごとに入れ替わる）。</summary>
        static PlayingStyle[] OptionsOf(PlayingStyle manager, PlayingStyle fit, Fixture fixture)
        {
            var list = new List<PlayingStyle> { manager };
            if (!list.Contains(fit)) list.Add(fit);
            var rest = new List<PlayingStyle>();
            for (int i = 0; i < MatchTactics.All.Length; i++)
                if (!list.Contains(MatchTactics.All[i])) rest.Add(MatchTactics.All[i]);
            int start = Pick(fixture, rest.Count);
            for (int i = 0; list.Count < 3 && i < rest.Count; i++)
                list.Add(rest[(start + i) % rest.Count]);
            return list.ToArray();
        }

        /// <summary>チームに合う作戦：スタメン（GK を除く）の SHT・DRI・PAS・DEF の平均でいちばん目立つもの。</summary>
        static PlayingStyle FitOf(TeamSheet sheet)
        {
            if (sheet == null || sheet.StartingXi == null) return PlayingStyle.Balanced;
            double sht = 0d, dri = 0d, pas = 0d, def = 0d;
            int n = 0;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot?.Player == null || slot.Slot == Position.GK) continue;
                sht += slot.Player.Shoot;
                dri += slot.Player.Dribble;
                pas += slot.Player.Pass;
                def += slot.Player.Defense;
                n++;
            }

            if (n == 0) return PlayingStyle.Balanced;
            // 攻撃は 3 つに分かれているので、守備と比べるときは攻撃の平均を使う。
            double attack = (sht + dri + pas) / 3d;
            if (def > attack * 1.15d) return PlayingStyle.HighPress;
            if (pas >= sht && pas >= dri && pas > attack * 1.05d) return PlayingStyle.Possession;
            if (dri >= sht && dri > attack * 1.05d) return PlayingStyle.Counter;
            if (sht > attack * 1.05d) return PlayingStyle.Direct;
            return PlayingStyle.Balanced;
        }

        static double Power(TeamSheet sheet)
        {
            if (sheet == null || sheet.StartingXi == null) return 0d;
            double sum = 0d;
            int n = 0;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var p = sheet.StartingXi[i]?.Player;
                if (p == null) continue;
                sum += p.Overall;
                n++;
            }

            return n > 0 ? sum / n : 0d;
        }

        /// <summary>キャプテン：スタメンでいちばん総合力の高い選手。</summary>
        static Player PickCaptain(TeamSheet sheet)
        {
            Player best = null;
            if (sheet == null || sheet.StartingXi == null) return null;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var p = sheet.StartingXi[i]?.Player;
                if (p != null && (best == null || p.Overall > best.Overall)) best = p;
            }

            return best;
        }

        static int Pick(Fixture fixture, int count)
        {
            if (count <= 1) return 0;
            string id = fixture != null ? fixture.Id ?? "" : "";
            int h = 17;
            for (int i = 0; i < id.Length; i++) h = h * 31 + id[i];
            return (h & 0x7fffffff) % count;
        }
    }
}
