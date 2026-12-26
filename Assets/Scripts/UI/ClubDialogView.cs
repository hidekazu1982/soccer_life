using System;
using System.Collections.Generic;
using System.Globalization;
using BigInteger = System.Numerics.BigInteger;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Personnel;
using SoccerClub.Time;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// スタジアム、練習場、クラブハウス、MENU の詳細ダイアログ。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        public enum Kind
        {
            None,
            Menu,
            Stadium,
            Training,
            Clubhouse
        }

        enum ClubPage
        {
            Players,
            Staff,
            Front,
            Facility
        }

        enum StadiumPage
        {
            Schedule,
            Results,
            Table,
            Goals,
            Ratings,
            Assists
        }

        public static readonly Rect Bounds = new Rect(240f, 188f, 1420f, 690f);

        // 版 2.10：顔の絵の元にする立ち絵の高さ。以前は歩きと同じ 168 で、詳細の顔の枠（約 238）や丸い顔で伸ばして荒かった。
        // 1440 の高さの画面でも縮小で描けるよう 480 にする。
        const int PortraitPixels = 480;
        static readonly Color CardGray = new Color(217f / 255f, 217f / 255f, 217f / 255f, 1f);

        readonly List<Fixture> _fixtures = new List<Fixture>();
        readonly List<CupScheduleLine> _pendingCup = new List<CupScheduleLine>();
        readonly List<ScheduleRow> _rows = new List<ScheduleRow>();
        Kind _kind;
        ClubPage _page;
        StadiumPage _stadiumPage;
        readonly List<SeasonLine> _ranks = new List<SeasonLine>();
        bool _confirmReset;

        /// <summary>メニューの音量ゲージが操作する BGM。GameRunner が渡す。</summary>
        public ScreenBgm Bgm;
        /// <summary>メニューの表示設定からメイン画面 2D/3D を切り替える。GameRunner が渡す。</summary>
        public Action<bool> OnSetMainView3D;
        // 音量ゲージ。日送りゲージと同じ画像（599x87 の比率）を使う。
        const float VolumeGaugeWidth = 440f;
        const float VolumeGaugeHeight = VolumeGaugeWidth * 87f / 599f;
        Texture2D _gaugeTrack;
        Texture2D _gaugeFill;
        Texture2D _gaugeFrame;
        bool _volumeDragging;
        bool _resetRequested;
        Vector2 _scroll;
        GUIStyle _title;
        GUIStyle _body;
        GUIStyle _small;
        GUIStyle _button;
        GUIStyle _tab;
        GUIStyle _hit;
        Font _font;
        string _notice;
        readonly Texture2D[] _conditions = new Texture2D[6];
        readonly Texture2D[] _emblems = new Texture2D[LeagueService.TeamCount];
        enum PlayerSort
        {
            None,
            Position,
            Name,
            Age,
            Overall,
            Condition,
            Salary
        }

        readonly List<Player> _roster = new List<Player>();
        PlayerSort _playerSort = PlayerSort.Position;
        bool _playerSortAsc = true;
        bool _playerPress;
        bool _playerDragging;
        Vector2 _playerPressPos;
        float _playerDragLastY;
        readonly AvatarLibrary _avatars = new AvatarLibrary();
        string _selectedPlayerId;
        float _playerScroll;
        bool _playerThumbDrag;
        float _playerThumbGrab;
        string _portraitId;
        int _portraitEmblem = -1;
        int _portraitGroup = -1;
        Texture2D _portrait;
        GUIStyle _tableHead;
        GUIStyle _tableHeadLeft;
        GUIStyle _tableNum;
        GUIStyle _tableClub;
        GUIStyle _tableMine;
        readonly List<StaffMember> _frontListed = new List<StaffMember>();
        bool _frontMarket;
        bool _frontConfirm;
        int _frontTargetSlot = -1;
        string _frontSelectedId;
        string _frontConfirmId;
        float _frontScroll;

        public Kind Current => _kind;
        public bool IsOpen => _kind != Kind.None;
        public Rect ActiveBounds => UsesFullScreenFlat ? FlatScreenRect() : _kind == Kind.Stadium || _kind == Kind.Training ? NcDialog : Bounds;

        public void Load()
        {
            for (int i = 0; i < _conditions.Length; i++)
                _conditions[i] = Resources.Load<Texture2D>("MainScreen/condition_" + (i + 1).ToString("00"));
            _avatars.Load();
            for (int i = 0; i < _emblems.Length; i++)
                _emblems[i] = Resources.Load<Texture2D>("emblem/emblem_" + (i + 1).ToString("00"));
        }

        public void Open(Kind kind)
        {
            _kind = kind;
            _scroll = Vector2.zero;
            _page = ClubPage.Players;
            _stadiumPage = StadiumPage.Table;
            ResetNewStadium();
            _notice = "";
            _confirmReset = false;
            _selectedPlayerId = null;
            _playerScroll = 0f;
            ResetFront();
            ResetFlatFacility();
            ResetFlatTabs();
            _playerThumbDrag = false;
            _playerPress = false;
            _playerDragging = false;
            _playerSort = PlayerSort.Position;
            _playerSortAsc = true;
            ReleasePortrait();
        }

        public void Close()
        {
            _kind = Kind.None;
            _confirmReset = false;
            _volumeDragging = false;
            _playerThumbDrag = false;
            _playerPress = false;
            _playerDragging = false;
            ReleasePortrait();
        }

        /// <summary>データリセットの確定を一度だけ取り出す。</summary>
        public bool TakeResetRequest()
        {
            if (!_resetRequested) return false;
            _resetRequested = false;
            return true;
        }

        public void Draw(GameSession session, Font font, string status, Action<string> setStatus, Action<string> focusCharacter)
        {
            if (_kind == Kind.None || session == null) return;
            EnsureStyles(font);
            if (_kind == Kind.Clubhouse)
            {
                DrawNewClubhouse(session, session.PlayerClub, setStatus);
                return;
            }

            // スタジアムは Figma の main_stadium_dialog（ClubDialogView.NewStadium.cs）。
            if (_kind == Kind.Stadium)
            {
                DrawNewStadium(session, session.PlayerClub);
                return;
            }

            // 練習場は Figma の main_training_ground_dialog（ClubDialogView.NewTraining.cs、版 1.97）。特訓中の選手を見せる。
            if (_kind == Kind.Training)
            {
                DrawNewTraining(session, session.PlayerClub);
                return;
            }

            UseText(Color.white);
            GUI.color = new Color(0.04f, 0.06f, 0.05f, 0.45f);
            GUI.DrawTexture(new Rect(0f, 0f, GameRunner.ReferenceWidth, GameRunner.ReferenceHeight), Texture2D.whiteTexture);
            GUI.color = new Color(0.10f, 0.14f, 0.12f, 0.96f);
            GUI.DrawTexture(Bounds, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var club = session.PlayerClub;
            float x = Bounds.x + 28f;
            float y = Bounds.y + 18f;
            float width = Bounds.width - 56f;
            GUI.Label(new Rect(x, y, width - 120f, 44f), Title(_kind), _title);
            if (GUI.Button(new Rect(Bounds.xMax - 128f, y, 96f, 36f), "閉じる", _button))
                Close();

            if (session.GameOver)
                GUI.Label(new Rect(x, y + 46f, width, 32f), "資金ショートのためゲームオーバーです。", _body);

            var content = new Rect(x, Bounds.y + 78f, width, Bounds.height - 136f);
            switch (_kind)
            {
                case Kind.Menu:
                    DrawMenu(session, club, content, status);
                    break;
                case Kind.Stadium:
                    DrawStadium(session, club, content, setStatus);
                    break;
                case Kind.Training:
                    DrawTraining(session, club, content, setStatus);
                    break;
            }

            GUI.Label(new Rect(x, Bounds.yMax - 48f, width, 32f), status ?? "", _small);
        }

        void DrawMenu(GameSession session, Club club, Rect area, string status)
        {
            if (_confirmReset)
            {
                DrawResetConfirm(area);
                return;
            }

            float rightX = area.xMax - VolumeGaugeWidth;
            float leftWidth = Mathf.Max(300f, rightX - area.x - 24f);
            float volumeHeight = 36f + 8f + VolumeGaugeHeight;
            DrawVolume(new Rect(rightX, area.y, VolumeGaugeWidth, volumeHeight));
            DrawDisplaySettings(new Rect(rightX, area.y + volumeHeight + 24f, VolumeGaugeWidth, area.height - volumeHeight - 24f));

            float y = area.y;
            GUI.Label(new Rect(area.x, y, leftWidth, 36f), "クラブ: " + club.Name, _body);
            y += 40f;
            GUI.Label(new Rect(area.x, y, leftWidth, 36f), "資金: " + MoneyText.Format(club.Coins), _body);
            y += 40f;
            GUI.Label(
                new Rect(area.x, y, leftWidth, 36f),
                "リーグLV" + session.LeagueLevel + "  "
                + club.LeaguePoints + "点  " + club.Wins + "勝 " + club.Draws + "分 " + club.Losses + "敗",
                _body);
            y += 40f;
            GUI.Label(new Rect(area.x, y, leftWidth, 36f), "総合力: " + FormatRating(club), _body);
            y += 40f;
            GUI.Label(new Rect(area.x, y, leftWidth, 36f), "選手人数: " + club.Squad.Count, _body);
            y += 40f;
            GUI.Label(new Rect(area.x, y, leftWidth, 36f), SecretaryLine(session, club), _body);
            y += 48f;
            GUI.Label(new Rect(area.x, y, leftWidth, 64f), status ?? "", _small);
            y += 80f;
            if (GUI.Button(new Rect(area.x, y, 280f, 52f), "スタジアム", _button))
                Open(Kind.Stadium);
            if (GUI.Button(new Rect(area.x + 300f, y, 280f, 52f), "練習場", _button))
                Open(Kind.Training);
            if (GUI.Button(new Rect(area.x + 600f, y, 280f, 52f), "クラブハウス", _button))
                Open(Kind.Clubhouse);
            y += 72f;
            GUI.Label(new Rect(area.x, y, leftWidth, 32f), "進行は自動で保存されます。", _small);
            y += 40f;
            if (GUI.Button(new Rect(area.x, y, 280f, 52f), "データをリセット", _button))
                _confirmReset = true;
        }

        static readonly float[] DistancePresets = { 70f, 100f, 140f };
        static readonly string[] DistanceLabels = { "近い", "ふつう", "遠い" };
        static readonly float[] AnglePresets = { 25f, 35f, 45f };
        static readonly string[] AngleLabels = { "低め", "ふつう", "高め" };

        /// <summary>メニュー右側（音量の下）の表示設定：メイン画面 2D/3D、カメラの距離・角度。</summary>
        void DrawDisplaySettings(Rect area)
        {
            float y = area.y;
            GUI.Label(new Rect(area.x, y, area.width, 34f), "表示の設定", _body);
            y += 40f;

            bool has3d = Main3DHook.CreateCrowd != null;
            bool is3d = Main3DHook.UseMain3D;
            const float btnH = 44f;

            // 1. メイン画面：2D ／ 3D
            GUI.Label(new Rect(area.x, y, area.width, 28f), "メイン画面", _small);
            y += 30f;
            float w2 = (area.width - 12f) * 0.5f;
            if (DrawSettingButton(new Rect(area.x, y, w2, btnH), "2D", !is3d, true))
            {
                ReleasePortrait();
                OnSetMainView3D?.Invoke(false);
            }
            if (DrawSettingButton(new Rect(area.x + w2 + 12f, y, w2, btnH), "3D", is3d, has3d))
            {
                ReleasePortrait();
                OnSetMainView3D?.Invoke(true);
            }
            y += btnH + 14f;

            // 2. カメラの距離：近い（70）／ ふつう（100）／ 遠い（140）
            float curDist = Main3DHook.GetMainDistance != null
                ? Main3DHook.GetMainDistance()
                : PlayerPrefs.GetFloat("main3d_distance", 100f);
            bool camEnabled = is3d && has3d;
            GUI.Label(new Rect(area.x, y, area.width, 28f), "カメラの距離", _small);
            y += 30f;
            float w3 = (area.width - 20f) / 3f;
            for (int i = 0; i < DistancePresets.Length; i++)
            {
                bool active = camEnabled && Mathf.Abs(curDist - DistancePresets[i]) < 0.5f;
                var r = new Rect(area.x + i * (w3 + 10f), y, w3, btnH);
                if (DrawSettingButton(r, DistanceLabels[i], active, camEnabled))
                    Main3DHook.SetMainDistance?.Invoke(DistancePresets[i]);
            }
            y += btnH + 14f;

            // 3. カメラの角度：低め（25）／ ふつう（35）／ 高め（45）
            float curAngle = Main3DHook.GetMainAngle != null
                ? Main3DHook.GetMainAngle()
                : PlayerPrefs.GetFloat("main3d_angle", 35f);
            GUI.Label(new Rect(area.x, y, area.width, 28f), "カメラの角度", _small);
            y += 30f;
            for (int i = 0; i < AnglePresets.Length; i++)
            {
                bool active = camEnabled && Mathf.Abs(curAngle - AnglePresets[i]) < 0.5f;
                var r = new Rect(area.x + i * (w3 + 10f), y, w3, btnH);
                if (DrawSettingButton(r, AngleLabels[i], active, camEnabled))
                    Main3DHook.SetMainAngle?.Invoke(AnglePresets[i]);
            }
            y += btnH + 14f;

            // 4. 試合画面：2D ／ 3D（次の試合から）
            bool hasMatch3d = Main3DHook.MatchScene != null;
            bool match3d = MatchScreenView.Wants3D();
            GUI.Label(new Rect(area.x, y, area.width, 28f), "試合画面（次の試合から）", _small);
            y += 30f;
            if (DrawSettingButton(new Rect(area.x, y, w2, btnH), "2D", !match3d, true))
                SetMatchView3D(false);
            if (DrawSettingButton(new Rect(area.x + w2 + 12f, y, w2, btnH), "3D", match3d, hasMatch3d))
                SetMatchView3D(true);
        }

        static void SetMatchView3D(bool on)
        {
            PlayerPrefs.SetInt(MatchScreenView.View3DPrefKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        bool DrawSettingButton(Rect rect, string label, bool selected, bool enabled)
        {
            var prevEnabled = GUI.enabled;
            var prevColor = GUI.color;
            var prevBg = GUI.backgroundColor;

            GUI.enabled = enabled;
            if (!enabled)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.42f);
                GUI.backgroundColor = new Color(0.55f, 0.58f, 0.60f, 1f);
            }
            else if (selected)
            {
                GUI.color = Color.white;
                GUI.backgroundColor = new Color(0.32f, 0.92f, 0.56f, 1f);
            }
            else
            {
                GUI.color = new Color(0.88f, 0.90f, 0.92f, 1f);
                GUI.backgroundColor = new Color(0.52f, 0.56f, 0.60f, 1f);
            }

            bool clicked = GUI.Button(rect, label, _button) && enabled;

            GUI.backgroundColor = prevBg;
            GUI.color = prevColor;
            GUI.enabled = prevEnabled;
            return clicked;
        }

        /// <summary>メニュー右上の音量。ゲージをクリック、またはドラッグして変える。</summary>
        void DrawVolume(Rect area)
        {
            if (Bgm == null) return;
            if (_gaugeTrack == null) _gaugeTrack = Resources.Load<Texture2D>("MainScreen/gage_framebg_nextday");
            if (_gaugeFill == null) _gaugeFill = Resources.Load<Texture2D>("MainScreen/gage_bar_nextday");
            if (_gaugeFrame == null) _gaugeFrame = Resources.Load<Texture2D>("MainScreen/gage_frame_nextday");

            int percent = Mathf.RoundToInt(Bgm.UserVolume * 100f);
            GUI.Label(new Rect(area.x, area.y, area.width, 36f), "音量  " + percent + "%", _body);
            var gauge = new Rect(area.x, area.y + 44f, VolumeGaugeWidth, VolumeGaugeHeight);
            float scale = gauge.width / 599f;
            float origin = 51f * scale;
            float span = 498f * scale;

            if (_gaugeTrack != null)
                GUI.DrawTexture(gauge, _gaugeTrack, ScaleMode.StretchToFill, true);
            float shown = origin + span * Mathf.Clamp01(Bgm.UserVolume);
            if (_gaugeFill != null && shown > origin)
            {
                GUI.BeginGroup(new Rect(gauge.x, gauge.y, shown, gauge.height));
                GUI.DrawTexture(new Rect(0f, 0f, gauge.width, gauge.height), _gaugeFill, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
            }

            if (_gaugeFrame != null)
                GUI.DrawTexture(gauge, _gaugeFrame, ScaleMode.StretchToFill, true);

            var pointer = Event.current;
            if (pointer == null) return;
            var mouse = pointer.mousePosition;
            if (pointer.type == EventType.MouseDown && pointer.button == 0 && gauge.Contains(mouse))
            {
                _volumeDragging = true;
                Bgm.SetUserVolume((mouse.x - gauge.x - origin) / span);
                pointer.Use();
            }
            else if (_volumeDragging && pointer.button == 0 && (pointer.type == EventType.MouseDrag || pointer.type == EventType.MouseUp))
            {
                Bgm.SetUserVolume((mouse.x - gauge.x - origin) / span);
                if (pointer.type == EventType.MouseUp) _volumeDragging = false;
                pointer.Use();
            }
            else if (_volumeDragging && !Input.GetMouseButton(0))
            {
                _volumeDragging = false;
            }
        }

        void DrawResetConfirm(Rect area)
        {
            GUI.Label(new Rect(area.x, area.y, area.width, 40f), "セーブデータを消して、クラブ選択からやり直します。", _body);
            GUI.Label(new Rect(area.x, area.y + 44f, area.width, 36f), "この操作は取り消せません。", _body);
            if (GUI.Button(new Rect(area.x, area.y + 108f, 220f, 52f), "消去する", _button))
            {
                _confirmReset = false;
                _resetRequested = true;
                Close();
            }

            if (GUI.Button(new Rect(area.x + 240f, area.y + 108f, 220f, 52f), "キャンセル", _button))
                _confirmReset = false;
        }

        void DrawStandings(GameSession session, Rect area)
        {
            var table = session.League.Table();
            const float rowH = 24f;
            const float rankW = 56f;
            const float emblemW = 32f;
            const float ptsW = 72f;
            const float playedW = 64f;
            const float resultW = 56f;
            const float goalsW = 72f;
            const float gdW = 80f;
            float nameW = area.width - (rankW + emblemW + ptsW + playedW + resultW * 3f + goalsW * 2f + gdW);
            if (nameW < 180f) nameW = 180f;

            float y = area.y;
            DrawStandingsHeader(area.x, y, rowH, rankW, emblemW, nameW, ptsW, playedW, resultW, goalsW, gdW);
            y += rowH;
            var player = session.PlayerClub;
            for (int i = 0; i < table.Count; i++)
            {
                DrawStandingsRow(
                    table[i], i + 1, player != null && table[i] == player,
                    area.x, y, rowH, rankW, emblemW, nameW, ptsW, playedW, resultW, goalsW, gdW);
                y += rowH;
            }
        }

        void DrawStandingsHeader(
            float x, float y, float rowH,
            float rankW, float emblemW, float nameW, float ptsW, float playedW, float resultW, float goalsW, float gdW)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(new Rect(x, y, rankW + emblemW + nameW + ptsW + playedW + resultW * 3f + goalsW * 2f + gdW, rowH), Texture2D.whiteTexture);
            GUI.color = Color.white;
            Cell(ref x, y, rowH, rankW, "順", _tableHead);
            x += emblemW;
            Cell(ref x, y, rowH, nameW, "クラブ", _tableHeadLeft);
            Cell(ref x, y, rowH, ptsW, "勝点", _tableHead);
            Cell(ref x, y, rowH, playedW, "試合", _tableHead);
            Cell(ref x, y, rowH, resultW, "勝", _tableHead);
            Cell(ref x, y, rowH, resultW, "分", _tableHead);
            Cell(ref x, y, rowH, resultW, "敗", _tableHead);
            Cell(ref x, y, rowH, goalsW, "得点", _tableHead);
            Cell(ref x, y, rowH, goalsW, "失点", _tableHead);
            Cell(ref x, y, rowH, gdW, "得失", _tableHead);
        }

        void DrawStandingsRow(
            Club club, int rank, bool mine,
            float x, float y, float rowH,
            float rankW, float emblemW, float nameW, float ptsW, float playedW, float resultW, float goalsW, float gdW)
        {
            float width = rankW + emblemW + nameW + ptsW + playedW + resultW * 3f + goalsW * 2f + gdW;
            if (mine)
                GUI.color = new Color(0.95f, 0.78f, 0.28f, 0.38f);
            else if ((rank & 1) == 0)
                GUI.color = new Color(1f, 1f, 1f, 0.06f);
            if (mine || (rank & 1) == 0)
                GUI.DrawTexture(new Rect(x, y, width, rowH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var nameStyle = mine ? _tableMine : _tableClub;
            Cell(ref x, y, rowH, rankW, rank.ToString(CultureInfo.InvariantCulture), _tableNum);
            var emblem = EmblemOf(club);
            if (emblem != null)
            {
                float size = rowH - 4f;
                GUI.DrawTexture(new Rect(x + (emblemW - size) * 0.5f, y + 2f, size, size), emblem, ScaleMode.ScaleToFit, true);
            }

            x += emblemW;
            Cell(ref x, y, rowH, nameW, club.Name, nameStyle);
            Cell(ref x, y, rowH, ptsW, club.LeaguePoints.ToString(CultureInfo.InvariantCulture), _tableNum);
            int played = club.Wins + club.Draws + club.Losses;
            Cell(ref x, y, rowH, playedW, played.ToString(CultureInfo.InvariantCulture), _tableNum);
            Cell(ref x, y, rowH, resultW, club.Wins.ToString(CultureInfo.InvariantCulture), _tableNum);
            Cell(ref x, y, rowH, resultW, club.Draws.ToString(CultureInfo.InvariantCulture), _tableNum);
            Cell(ref x, y, rowH, resultW, club.Losses.ToString(CultureInfo.InvariantCulture), _tableNum);
            Cell(ref x, y, rowH, goalsW, club.GoalsFor.ToString(CultureInfo.InvariantCulture), _tableNum);
            Cell(ref x, y, rowH, goalsW, club.GoalsAgainst.ToString(CultureInfo.InvariantCulture), _tableNum);
            int gd = club.GoalDifference;
            var previous = _tableNum.normal.textColor;
            _tableNum.normal.textColor = gd > 0
                ? new Color(0.65f, 0.9f, 0.55f, 1f)
                : gd < 0
                    ? new Color(0.95f, 0.55f, 0.5f, 1f)
                    : Color.white;
            Cell(ref x, y, rowH, gdW, (gd > 0 ? "+" : "") + gd.ToString(CultureInfo.InvariantCulture), _tableNum);
            _tableNum.normal.textColor = previous;
        }

        static void Cell(ref float x, float y, float rowH, float width, string text, GUIStyle style)
        {
            GUI.Label(new Rect(x, y, width, rowH), text, style);
            x += width;
        }

        Texture2D EmblemOf(Club club)
        {
            if (club == null) return null;
            int index = club.EmblemIndex - 1;
            if (index < 0 || index >= _emblems.Length) return null;
            return _emblems[index];
        }

        void DrawStadium(GameSession session, Club club, Rect area, Action<string> setStatus)
        {
            StadiumTab(area, 0f, 110f, StadiumPage.Schedule, "予定");
            StadiumTab(area, 118f, 110f, StadiumPage.Results, "結果");
            StadiumTab(area, 236f, 140f, StadiumPage.Table, "順位表");
            StadiumTab(area, 384f, 200f, StadiumPage.Goals, "得点ランキング");
            StadiumTab(area, 592f, 220f, StadiumPage.Ratings, "評価点ランキング");

            var body = new Rect(area.x, area.y + 48f, area.width, area.height - 48f);
            if (_stadiumPage == StadiumPage.Table)
            {
                DrawStandings(session, body);
                return;
            }

            if (_stadiumPage == StadiumPage.Goals)
            {
                DrawGoalRanking(session, body);
                return;
            }

            if (_stadiumPage == StadiumPage.Ratings)
            {
                DrawRatingRanking(session, body);
                return;
            }

            float leftW = 460f;
            DrawUpgrade(session, club, FacilityKind.Stadium, body.x, body.y, leftW, StadiumEffect(club), setStatus, upgradable: false);
            var schedule = new Rect(body.x + leftW + 28f, body.y, body.width - leftW - 28f, body.height);
            DrawSchedule(session, club, schedule);
        }

        void StadiumTab(Rect area, float x, float width, StadiumPage page, string label)
        {
            bool on = _stadiumPage == page;
            if (!GUI.Button(new Rect(area.x + x, area.y, width, 36f), on ? "● " + label : label, _tab))
                return;
            if (_stadiumPage == page) return;
            _stadiumPage = page;
            _scroll = Vector2.zero;
        }

        void DrawGoalRanking(GameSession session, Rect area)
        {
            FillRanks(session, true);
            DrawRankTable(area, true, "まだ得点はありません。");
        }

        void DrawRatingRanking(GameSession session, Rect area)
        {
            FillRanks(session, false);
            DrawRankTable(area, false, "まだ評価はありません。");
        }

        void FillRanks(GameSession session, bool goals)
        {
            _ranks.Clear();
            if (session == null || session.Clubs == null) return;
            var mine = session.PlayerClub;
            for (int c = 0; c < session.Clubs.Count; c++)
            {
                var club = session.Clubs[c];
                if (club == null || club.Squad == null) continue;
                for (int i = 0; i < club.Squad.Count; i++)
                {
                    var player = club.Squad[i];
                    if (player == null) continue;
                    if (goals && player.SeasonGoals <= 0) continue;
                    if (!goals && player.SeasonRatedMatches <= 0) continue;
                    _ranks.Add(new SeasonLine
                    {
                        Name = player.Name ?? "",
                        ClubName = club.Name ?? "",
                        Goals = player.SeasonGoals,
                        Matches = player.SeasonRatedMatches,
                        Average = player.SeasonRatedMatches > 0 ? player.SeasonRatingSum / player.SeasonRatedMatches : 0d,
                        Own = club == mine
                    });
                }
            }

            if (goals) _ranks.Sort(CompareGoals);
            else _ranks.Sort(CompareRatings);
        }

        static int CompareGoals(SeasonLine a, SeasonLine b)
        {
            int goals = b.Goals.CompareTo(a.Goals);
            if (goals != 0) return goals;
            return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
        }

        static int CompareRatings(SeasonLine a, SeasonLine b)
        {
            int average = b.Average.CompareTo(a.Average);
            if (average != 0) return average;
            int matches = b.Matches.CompareTo(a.Matches);
            if (matches != 0) return matches;
            return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
        }

        void DrawRankTable(Rect area, bool goals, string empty)
        {
            const float rowH = 28f;
            const float rankW = 64f;
            const float valueW = 110f;
            float extra = goals ? valueW : valueW * 2f;
            float flex = area.width - 24f - rankW - extra;
            if (flex < 240f) flex = 240f;
            float nameW = flex * 0.46f;
            float clubW = flex - nameW;
            float y = area.y;
            float x = area.x;
            Cell(ref x, y, rowH, rankW, "順", _tableHead);
            Cell(ref x, y, rowH, nameW, "選手", _tableHeadLeft);
            Cell(ref x, y, rowH, clubW, "クラブ", _tableHeadLeft);
            Cell(ref x, y, rowH, valueW, goals ? "得点" : "評価", _tableHead);
            if (!goals)
                Cell(ref x, y, rowH, valueW, "試合", _tableHead);

            var list = new Rect(area.x, area.y + rowH, area.width, area.height - rowH);
            if (_ranks.Count == 0)
            {
                GUI.Label(list, empty, _body);
                return;
            }

            float width = rankW + nameW + clubW + extra;
            _scroll = GUI.BeginScrollView(list, _scroll, new Rect(0f, 0f, width, _ranks.Count * rowH));
            for (int i = 0; i < _ranks.Count; i++)
            {
                var line = _ranks[i];
                float rowY = i * rowH;
                if (line.Own)
                    GUI.color = new Color(0.95f, 0.78f, 0.28f, 0.38f);
                else if ((i & 1) == 1)
                    GUI.color = new Color(1f, 1f, 1f, 0.06f);
                if (line.Own || (i & 1) == 1)
                    GUI.DrawTexture(new Rect(0f, rowY, width, rowH), Texture2D.whiteTexture);
                GUI.color = Color.white;
                float cx = 0f;
                var nameStyle = line.Own ? _tableMine : _tableClub;
                Cell(ref cx, rowY, rowH, rankW, (i + 1).ToString(CultureInfo.InvariantCulture), _tableNum);
                Cell(ref cx, rowY, rowH, nameW, line.Name, nameStyle);
                Cell(ref cx, rowY, rowH, clubW, line.ClubName, nameStyle);
                string value = goals
                    ? line.Goals.ToString(CultureInfo.InvariantCulture)
                    : line.Average.ToString("0.00", CultureInfo.InvariantCulture);
                Cell(ref cx, rowY, rowH, valueW, value, _tableNum);
                if (!goals)
                    Cell(ref cx, rowY, rowH, valueW, line.Matches.ToString(CultureInfo.InvariantCulture), _tableNum);
            }

            GUI.EndScrollView();
        }

        sealed class SeasonLine
        {
            public string Name;
            public string ClubName;
            public int Goals;
            public int Matches;
            public double Average;
            public bool Own;
        }

        void DrawTraining(GameSession session, Club club, Rect area, Action<string> setStatus)
        {
            float width = Mathf.Min(640f, area.width);
            DrawUpgrade(session, club, FacilityKind.TrainingGround, area.x, area.y, width, TrainingGroundEffect(club), setStatus, upgradable: false);
        }

        static void DrawTex(Rect rect, Texture2D texture)
        {
            if (texture != null)
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        }

        void SetPage(ClubPage page)
        {
            if (_page == page) return;
            _page = page;
            _scroll = Vector2.zero;
            _notice = "";
            _flatProfileScroll = 0f;
            ClearNcTalk();
            ResetFront();
            if (page == ClubPage.Facility)
                ResetFlatFacility();
        }

        void ResetFront()
        {
            _frontMarket = false;
            _frontConfirm = false;
            _frontTargetSlot = -1;
            _frontSelectedId = null;
            _frontConfirmId = null;
            _frontScroll = 0f;
        }

        /// <summary>upgradable が false なら費用だけ見せて、レベルアップは事業部への相談に案内する。</summary>
        float DrawUpgrade(GameSession session, Club club, FacilityKind kind, float x, float y, float width, string effect, Action<string> setStatus, bool light = false, bool upgradable = true)
        {
            var facility = club.Facilities.Get(kind);
            var card = new Rect(x, y, width, 196f);
            GUI.color = light ? CardGray : new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTexture(card, Texture2D.whiteTexture);
            GUI.color = Color.white;
            float tx = x + 16f;
            float ty = y + 12f;
            float tw = width - 32f;
            GUI.Label(new Rect(tx, ty, tw, 34f), FacilityLabel(kind) + "  Lv" + facility.Level + GradeSuffix(kind, facility.Level), _body);
            ty += 36f;
            GUI.Label(new Rect(tx, ty, tw, 32f), effect, _small);
            ty += 32f;
            GUI.Label(new Rect(tx, ty, tw, 28f), "資金  " + MoneyText.Format(club.Coins), _small);
            ty += 30f;
            if (FrontLevelCap.CanUpgradeFacility(club, facility))
            {
                GUI.Label(new Rect(tx, ty, tw - 150f, 28f), "次の費用  " + MoneyText.Format(facility.NextUpgradeCost()), _small);
                if (!upgradable)
                {
                    ty += 30f;
                    GUI.Label(new Rect(tx, ty, tw, 28f), "レベルアップは事業部に相談してください。", _small);
                }
                else if (GUI.Button(new Rect(tx + tw - 140f, ty - 4f, 140f, 40f), "Lvアップ", _button))
                    TryUpgrade(session, kind, setStatus);
            }
            else
            {
                GUI.Label(new Rect(tx, ty, tw, 28f), "レベル上限です（リーグLVで解放）。", _small);
            }

            return y + 208f;
        }

        void DrawSchedule(GameSession session, Club club, Rect area)
        {
            bool results = _stadiumPage == StadiumPage.Results;
            CollectFixtures(session, club, results);
            var list = area;
            int breakAt = WinterBreakRowIndex(session);
            if (_rows.Count == 0 && breakAt < 0)
            {
                GUI.Label(list, results ? "結果はまだありません。" : "予定の試合はありません。", _body);
                return;
            }

            const float rowH = 36f;
            int rows = _rows.Count + (breakAt >= 0 ? 1 : 0);
            _scroll = GUI.BeginScrollView(list, _scroll, new Rect(0f, 0f, list.width - 24f, rows * rowH));
            int line = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (i == breakAt)
                {
                    GUI.Label(new Rect(0f, line * rowH, list.width - 24f, rowH), WinterBreakLabel(session.CurrentSeasonStart), _small);
                    line++;
                }

                GUI.Label(new Rect(0f, line * rowH, list.width - 24f, rowH), _rows[i].Label, _small);
                line++;
            }

            GUI.EndScrollView();
        }

        int WinterBreakRowIndex(GameSession session)
        {
            if (_stadiumPage != StadiumPage.Schedule || session == null) return -1;
            var seasonStart = session.CurrentSeasonStart;
            var opener = WinterBreak.SecondHalfOpener(seasonStart);
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Date.Date < opener) continue;
                if (i == 0)
                    return WinterBreak.Contains(seasonStart, session.Time.CurrentDate) ? 0 : -1;
                if (_rows[i - 1].Date.Date <= WinterBreak.LastFirstHalf(seasonStart))
                    return i;
                return -1;
            }

            return -1;
        }

        static string WinterBreakLabel(DateTime seasonStart)
        {
            var start = WinterBreak.Start(seasonStart);
            var end = WinterBreak.End(seasonStart);
            return start.ToString("MM/dd", CultureInfo.InvariantCulture)
                   + " - "
                   + end.ToString("MM/dd", CultureInfo.InvariantCulture)
                   + "  ウィンターブレイク";
        }

        struct ProfilePerson
        {
            public string Name;
            public string Club;
        }

        static Dictionary<string, ProfilePerson> ProfilePeople(GameSession session)
        {
            var result = new Dictionary<string, ProfilePerson>();
            if (session == null) return result;
            for (int c = 0; c < session.Clubs.Count; c++)
            {
                var club = session.Clubs[c];
                if (club == null) continue;
                AddProfilePeople(result, club.Squad, club.Name);
                AddProfilePeople(result, club.Academy, club.Name + "・アカデミー");
            }

            var all = session.AllPlayers();
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p != null && !string.IsNullOrEmpty(p.Id) && !result.ContainsKey(p.Id))
                    result[p.Id] = new ProfilePerson { Name = p.Name, Club = "無所属" };
            }

            return result;
        }

        static void AddProfilePeople(Dictionary<string, ProfilePerson> dest, List<Player> roster, string clubName)
        {
            if (roster == null) return;
            for (int i = 0; i < roster.Count; i++)
            {
                var p = roster[i];
                if (p != null && !string.IsNullOrEmpty(p.Id))
                    dest[p.Id] = new ProfilePerson { Name = p.Name, Club = clubName };
            }
        }

        static string StageLabel(RelationStage stage)
        {
            switch (stage)
            {
                case RelationStage.Friend: return "友達";
                case RelationStage.BestFriend: return "親友";
                case RelationStage.Lover: return "恋人";
                case RelationStage.Married: return "夫婦";
                default: return "知り合い";
            }
        }

        void CollectRoster(Club club)
        {
            _roster.Clear();
            var squad = club == null ? null : club.Squad;
            if (squad == null) return;
            for (int i = 0; i < squad.Count; i++)
            {
                if (squad[i] != null) _roster.Add(squad[i]);
            }

            if (_playerSort != PlayerSort.None)
                _roster.Sort(CompareRoster);
        }

        void TogglePlayerSort(PlayerSort sort)
        {
            if (_playerSort == sort)
                _playerSortAsc = !_playerSortAsc;
            else
            {
                _playerSort = sort;
                _playerSortAsc = true;
            }
        }

        int CompareRoster(Player a, Player b)
        {
            if (ReferenceEquals(a, b)) return 0;
            if (a == null) return 1;
            if (b == null) return -1;
            int sign = _playerSortAsc ? 1 : -1;
            int compared = 0;
            switch (_playerSort)
            {
                case PlayerSort.Position:
                    compared = ((int)a.BestPosition()).CompareTo((int)b.BestPosition());
                    break;
                case PlayerSort.Name:
                    compared = string.Compare(a.Name, b.Name, StringComparison.Ordinal);
                    break;
                case PlayerSort.Age:
                    compared = a.Age.CompareTo(b.Age);
                    break;
                case PlayerSort.Overall:
                    compared = a.Overall.CompareTo(b.Overall);
                    break;
                case PlayerSort.Condition:
                    compared = a.Condition.CompareTo(b.Condition);
                    break;
                case PlayerSort.Salary:
                    compared = a.AnnualSalary.CompareTo(b.AnnualSalary);
                    break;
            }

            if (compared != 0) return compared * sign;
            int overall = b.Overall.CompareTo(a.Overall);
            if (overall != 0) return overall;
            return string.CompareOrdinal(a.Id, b.Id);
        }

        Player SelectedPlayer()
        {
            for (int i = 0; i < _roster.Count; i++)
            {
                if (_roster[i].Id == _selectedPlayerId) return _roster[i];
            }

            if (_roster.Count == 0)
            {
                _selectedPlayerId = null;
                return null;
            }

            _selectedPlayerId = _roster[0].Id;
            return _roster[0];
        }

        Texture2D PortraitOf(Player player, Club club, bool keepSize = false)
        {
            if (player == null || club == null) return null;
            int group = (int)PositionUtility.GroupOf(player.BestPosition());
            int cacheGroup = group + (AvatarPhotos.Enabled ? (keepSize ? 200 : 100) : 0);
            if (_portrait != null && _portraitId == player.Id && _portraitEmblem == club.EmblemIndex && _portraitGroup == cacheGroup)
                return _portrait;
            ReleasePortrait();
            var stand = AvatarPhotos.Enabled ? AvatarPhotos.Stand(player.Name, player.Gender, club.EmblemIndex, PortraitPixels, false, keepSize) : null;
            if (stand == null)
            {
                if (!_avatars.Ready) _avatars.Load();
                if (!_avatars.Ready) return null;
                var hair = PositionUtility.GroupColor((PositionGroup)group);
                stand = _avatars.CreateStand(player.Id, AvatarLibrary.Kit(club.EmblemIndex), hair, PortraitPixels, gender: player.Gender);
            }

            if (stand == null) return null;

            _portrait = stand;
            _portraitId = player.Id;
            _portraitEmblem = club.EmblemIndex;
            _portraitGroup = cacheGroup;
            return _portrait;
        }

        /// <summary>怪我中は 06。それ以外は 80 以上から 20 点刻みで 01〜05。</summary>
        Texture2D ConditionIcon(Player player)
        {
            int index;
            if (player.InjuryDays > 0) index = 5;
            else if (player.Condition >= 80) index = 0;
            else if (player.Condition >= 60) index = 1;
            else if (player.Condition >= 40) index = 2;
            else if (player.Condition >= 20) index = 3;
            else index = 4;
            return _conditions[index];
        }

        void ReleasePortrait()
        {
            if (_portrait != null) UnityEngine.Object.Destroy(_portrait);
            _portrait = null;
            _portraitId = null;
            _portraitEmblem = -1;
            _portraitGroup = -1;
        }

        void BuildFrontList(GameSession session, Club club)
        {
            _frontListed.Clear();
            if (club == null || club.Front == null) return;
            if (!_frontMarket)
            {
                for (int i = 0; i < FrontOffice.SlotCount; i++)
                    _frontListed.Add(club.Front.GetAt(i));
                return;
            }

            if (_frontTargetSlot < 0 || _frontTargetSlot >= FrontOffice.SlotCount)
            {
                _frontMarket = false;
                for (int i = 0; i < FrontOffice.SlotCount; i++)
                    _frontListed.Add(club.Front.GetAt(i));
                return;
            }

            var role = FrontOffice.RoleAt(_frontTargetSlot);
            var market = session != null ? session.FrontMarket : null;
            if (market == null) return;
            for (int i = 0; i < market.Count; i++)
            {
                var staff = market[i];
                if (staff == null || staff.FrontRole != role) continue;
                if (!FrontLevelCap.MarketAllows(club, staff.Level)) continue;
                _frontListed.Add(staff);
            }
        }

        StaffMember ResolveFrontSelection()
        {
            StaffMember first = null;
            for (int i = 0; i < _frontListed.Count; i++)
            {
                var staff = _frontListed[i];
                if (staff == null) continue;
                if (first == null) first = staff;
                if (staff.Id == _frontSelectedId) return staff;
            }

            if (first == null)
            {
                _frontSelectedId = null;
                return null;
            }

            _frontSelectedId = first.Id;
            return first;
        }

        void OpenFrontMarket(int slot)
        {
            _frontMarket = true;
            _frontTargetSlot = slot;
            _frontScroll = 0f;
            _frontConfirm = false;
            _frontConfirmId = null;
            _frontSelectedId = null;
        }

        void LeaveFrontMarket(Club club)
        {
            StaffMember current = club != null && club.Front != null ? club.Front.GetAt(_frontTargetSlot) : null;
            _frontSelectedId = current != null ? current.Id : null;
            _frontMarket = false;
            _frontConfirm = false;
            _frontConfirmId = null;
            _frontScroll = 0f;
            _notice = "";
        }

        int FrontSlotOf(StaffMember staff)
        {
            if (staff == null || _frontMarket) return -1;
            for (int i = 0; i < _frontListed.Count; i++)
            {
                if (_frontListed[i] == staff) return i;
            }

            return -1;
        }

        void CommitFrontContract(GameSession session, StaffMember candidate, StaffMember current, Action<string> setStatus)
        {
            StaffMember dismissed;
            if (session != null && session.OwnerContractsFront(candidate, _frontTargetSlot, out dismissed))
            {
                string role = FrontRoleLabel(candidate.FrontRole);
                setStatus(current != null
                    ? current.Name + "を解雇し、" + candidate.Name + "を" + role + "として契約しました。"
                    : candidate.Name + "を" + role + "として契約しました。");
                _notice = "";
                _frontSelectedId = candidate.Id;
                _frontMarket = false;
                _frontConfirm = false;
                _frontConfirmId = null;
                _frontScroll = 0f;
                return;
            }

            const string failMsg = "契約できません。資金が足りません。";
            _notice = failMsg;
            setStatus(failMsg);
            _frontConfirm = false;
        }

        StaffMember FrontById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _frontListed.Count; i++)
            {
                if (_frontListed[i] != null && _frontListed[i].Id == id) return _frontListed[i];
            }

            return null;
        }

        void CollectFixtures(GameSession session, Club club, bool results)
        {
            _fixtures.Clear();
            _rows.Clear();
            AddFixtures(session, session.League.Fixtures, club, results);
            AddFixtures(session, session.Cup.Fixtures, club, results);
            _fixtures.Sort((a, b) => results ? b.Date.CompareTo(a.Date) : a.Date.CompareTo(b.Date));
            for (int i = 0; i < _fixtures.Count; i++)
                _rows.Add(ScheduleRow.FromFixture(club, _fixtures[i]));

            if (results || session.Cup == null) return;
            _pendingCup.Clear();
            session.Cup.AppendPending(club, session.Time.CurrentDate, _pendingCup);
            for (int i = 0; i < _pendingCup.Count; i++)
                _rows.Add(ScheduleRow.FromPending(_pendingCup[i]));
            _rows.Sort((a, b) => a.Date.CompareTo(b.Date));
        }

        void AddFixtures(GameSession session, IReadOnlyList<Fixture> source, Club club, bool results)
        {
            if (source == null) return;
            for (int i = 0; i < source.Count; i++)
            {
                var fixture = source[i];
                if (fixture == null || (fixture.Home != club && fixture.Away != club)) continue;
                if ((fixture.Result != null) != results) continue;
                if (!results && fixture.Date.Date < session.Time.CurrentDate.Date) continue;
                _fixtures.Add(fixture);
            }
        }

        void TryUpgrade(GameSession session, FacilityKind kind, Action<string> setStatus)
        {
            TryUpgradeNamed(session, kind, FacilityLabel(kind), setStatus);
        }

        void TryUpgradeNamed(GameSession session, FacilityKind kind, string label, Action<string> setStatus)
        {
            var before = session.PlayerClub.Facilities.Get(kind).Level;
            string message = session.OwnerApprovesFacilityUpgrade(kind)
                ? label + " を Lv" + (before + 1) + " にしました。"
                : label + " は強化できません。資金か上限を確認してください。";
            _notice = message;
            setStatus(message);
        }

        static string StadiumEffect(Club club)
        {
            return "収容 " + club.Facilities.StadiumCapacity()
                   + "  コア " + club.CoreSupporters
                   + "  ライト " + club.LightSupporters;
        }

        static string MarketRangeLabel(Club club)
        {
            int min = FrontLevelCap.MarketFloor(club);
            int max = FrontLevelCap.MarketCap(club);
            if (min == max) return "採用できるレベル Lv" + max;
            return "採用できるレベル Lv" + min + "〜Lv" + max;
        }

        static string FormatTrainingBonus(double percent)
        {
            return "+" + percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        static string TrainingGroundEffect(Club club)
        {
            return "攻守の練習効果 " + FormatTrainingBonus(club.Facilities.TrainingGroundBonusPercent());
        }

        static string SecretaryLine(GameSession session, Club club)
        {
            FacilityKind kind;
            if (club.Front == null || club.Front.Secretary == null)
                return "秘書は不在です。";
            if (!session.Facilities.SecretarySuggestsUpgrade(club, out kind))
                return "秘書の提案: いま支払える施設強化はありません。";
            return "秘書の提案: " + FacilityLabel(kind) + " をレベルアップできます。";
        }

        public static string FormatRating(Club club)
        {
            long sum = 0;
            var squad = club.Squad;
            for (int i = 0; i < squad.Count; i++)
            {
                if (squad[i] != null) sum += squad[i].DisplayOverall;
            }

            return sum.ToString("N0", CultureInfo.InvariantCulture);
        }

        static string Title(Kind kind)
        {
            switch (kind)
            {
                case Kind.Menu: return "MENU";
                case Kind.Stadium: return "スタジアム";
                case Kind.Training: return "練習場";
                default: return "クラブハウス";
            }
        }

        static string MatchKind(Fixture fixture)
        {
            if (fixture.IsLeague) return "リーグ";
            return "カップ" + fixture.CupRound + " 第" + fixture.Leg + "戦";
        }

        struct ScheduleRow
        {
            public DateTime Date;
            public string Label;

            public static ScheduleRow FromFixture(Club club, Fixture fixture)
            {
                bool home = fixture.Home == club;
                string side = home ? "ホーム" : "アウェイ";
                string opponent = home ? fixture.Away.Name : fixture.Home.Name;
                string score = "";
                if (fixture.Result != null)
                {
                    int mine = home ? fixture.Result.HomeGoals : fixture.Result.AwayGoals;
                    int theirs = home ? fixture.Result.AwayGoals : fixture.Result.HomeGoals;
                    score = "  " + mine + " - " + theirs;
                    if (fixture.Result.DecidedByPenalty) score += " " + fixture.Result.PenaltyText(club);
                }

                return new ScheduleRow
                {
                    Date = fixture.Date,
                    Label = GameSession.FormatCalendarDate(fixture.Date) + "  " + MatchKind(fixture) + "  " + side + score + "  " + opponent
                };
            }

            public static ScheduleRow FromPending(CupScheduleLine line)
            {
                string side = line.Home ? "ホーム" : "アウェイ";
                return new ScheduleRow
                {
                    Date = line.Date,
                    Label = GameSession.FormatCalendarDate(line.Date)
                            + "  カップ" + line.Round + " 第" + line.Leg + "戦  " + side + "  " + line.Opponent
                };
            }
        }

        static string GradeSuffix(FacilityKind kind, int level)
        {
            if (kind != FacilityKind.Stadium && kind != FacilityKind.TrainingGround && kind != FacilityKind.Clubhouse)
                return "";
            return "  グレード" + MainScreenView.GradeForLevel(level);
        }

        static string FacilityLabel(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium: return "スタジアム";
                case FacilityKind.Transport: return "交通機関";
                case FacilityKind.TrainingGround: return "練習場";
                case FacilityKind.TrainingFacility: return "トレーニング室";
                default: return "クラブハウス";
            }
        }

        static string FrontRoleLabel(FrontRole role)
        {
            switch (role)
            {
                case FrontRole.Secretary: return "秘書";
                case FrontRole.GeneralManager: return "GM";
                case FrontRole.Strengthening: return "強化部";
                case FrontRole.Sales: return "営業";
                case FrontRole.PublicRelations: return "広報";
                case FrontRole.Business: return "事業";
                case FrontRole.Academy: return "アカデミー";
                default: return "フロント";
            }
        }

        void EnsureStyles(Font font)
        {
            if (_title != null && _font == font) return;
            _font = font;
            _title = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _body = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 24,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            _small = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 22,
                wordWrap = true,
                richText = true,
                normal = { textColor = Color.white }
            };
            _button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 22 };
            _tab = new GUIStyle(GUI.skin.button) { font = font, fontSize = 20 };
            var empty = new RectOffset(0, 0, 0, 0);
            _hit = new GUIStyle
            {
                margin = empty,
                padding = empty,
                border = empty
            };
            var tight = new RectOffset(2, 2, 0, 0);
            _tableHead = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = tight,
                normal = { textColor = new Color(0.82f, 0.86f, 0.84f, 1f) }
            };
            _tableHeadLeft = new GUIStyle(_tableHead) { alignment = TextAnchor.MiddleLeft };
            _tableNum = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                padding = tight,
                normal = { textColor = Color.white }
            };
            _tableClub = new GUIStyle(_tableNum)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };
            _tableMine = new GUIStyle(_tableClub)
            {
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.93f, 0.62f, 1f) }
            };
        }

        void UseText(Color color)
        {
            _body.normal.textColor = color;
            _small.normal.textColor = color;
        }
    }
}
