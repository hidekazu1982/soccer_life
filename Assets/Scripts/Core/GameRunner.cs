using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Competition;
using SoccerClub.Data;
using SoccerClub.Match;
using SoccerClub.Time;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// Play 開始時にクラブを選び、メイン画面とオーナー操作を出す。
    /// </summary>
    public sealed partial class GameRunner : MonoBehaviour
    {
        public const int ReferenceWidth = 1920;
        public const int ReferenceHeight = 1080;
        const float DayAdvanceSeconds = 10f;
        const float SeasonHolidayAdvanceSeconds = 5f;
        const float ClosedPeriodAdvanceSeconds = 1f;
        const float ReviewSeconds = 5f;
        const float FullAutoNextSeconds = 0.45f;
        const string MainView3DPrefKey = AvatarPhotos.MainView3DPrefKey;
        /// <summary>オート中にシーズンのお知らせ（優勝・リーグLV）を見せてから次の日へ進むまでの秒数。</summary>
        const float SeasonNoticeAutoSeconds = 5f;

        enum DayPhase
        {
            Idle,
            Lineup,
            Advancing,
            Stats,
            Ranking,
            Settlement,
            MonthReport,
            SponsorCut,
            SponsorOffer,
            Story,
            // 版 2.09：試合前のロッカールーム（中継のオープニングの前）。
            LockerRoom
        }

        // 版 1.73：エンブレムはヘッダーの一番左に置く（293×220 の比のまま）。
        // 版 1.74：情報カードの高さ（104）の 1.5 倍に大きくし、上下の中心をカードより少し下（10〜166）にする。
        static readonly Rect EmblemDesign = new Rect(31f, 10f, 208f, 156f);
        // 横長のスマホでは左端のインカメラに被るので、log と同じだけ右へずらす。
        static Rect EmblemRect
        {
            get
            {
                var rect = ShiftLeft(PinTop(EmblemDesign));
                rect.x += LeftCameraInset;
                // 版 1.73：インカメラを避けてずらしても、右の情報カードには重ねない。
                rect.x = Mathf.Min(rect.x, CardRect(0).x - 6f - rect.width);
                return rect;
            }
        }
        // main2 の frame_00。247 / 606 / 965 / 1324、高さ 100、幅 349、間隔 10。
        const float InfoFrameHeight = 100f;
        const float InfoFrameWidth = 349f;
        const float InfoFrameGap = 10f;
        const float InfoFrameTop = 32f;
        const float InfoRowX = 247f;
        // 版 1.65 から main_redesign の info_bar（GameRunner.MainChrome.cs の CardRect）。
        static Rect DatePlateRect => CardRect(0);
        static Rect RatingPlateRect => CardRect(1);
        static Rect FundsPlateRect => CardRect(2);
        static Rect SalaryPlateRect => CardRect(3);
        static Rect MenuButtonRect => PinTop(new Rect(ReferenceWidth - 48f - 156f, 36f, 156f, 156f));
        const float DayChromeScale = 0.5f;
        const float DayButtonWidth = 599f * DayChromeScale;
        const float DayButtonHeight = 235f * DayChromeScale;
        const float DayGaugeWidth = 599f * DayChromeScale;
        const float DayGaugeHeight = 87f * DayChromeScale;
        const float DayGaugeFillOrigin = 51f * DayChromeScale;
        const float DayGaugeFillSpan = 498f * DayChromeScale;
        static readonly Rect SeasonNoticeRect = new Rect(360f, 136f, 1200f, 52f);
        static readonly Rect DayButtonDesign = new Rect(ReferenceWidth - 36f - DayButtonWidth, ReferenceHeight - 20f - DayButtonHeight, DayButtonWidth, DayButtonHeight);
        static Rect DayButtonRect => PinBottom(DayButtonDesign);
        // main2 の日送り。1557,865 / 1557,918 / 1422,988。試合画面とリザルトは DayButtonRect のまま。
        // main の auto（176:44）。ゲージ 1557,879 / 212×30.7、AUTO はその右 1769,850。
        // 版 1.65 の main_redesign：黄色の札 1557,930 / 331×112、その上にゲージ 1557,887 と AUTO 1769,858。
        static Rect MainGaugeRect => ShiftRight(PinBottom(new Rect(1557f, 887f, 212f, 30.74f)));
        static Rect MainDayButtonRect => ShiftRight(PinBottom(new Rect(1557f, 930f, 331f, 112f)));
        static Rect MainAutoRect => ShiftRight(PinBottom(new Rect(1769f, 858f, 119f, 60f)));
        // デバッグビルドだけの「フル」と「デバッグ」。どの画面でも左下に並べる（フル 36,992、デバッグはその右）。
        static Rect DebugFullAutoRect => ShiftLeft(PinBottom(new Rect(36f, 992f, 119f, 60f)));
        static Rect DebugButtonRect => ShiftLeft(PinBottom(new Rect(36f + 119f + AutoDesignGap, 992f, 119f, 60f)));
        // 以前の配置で渡していた基準。FullAutoRect は位置を無視して DebugFullAutoRect を返す。
        static Rect MainFullAutoAnchor => MainAutoRect;
        // game2（試合中）の auto。ゲージ 1559,1017 / 212×30.7、AUTO はその右 1771,988。
        static Rect MatchGaugeRect => ShiftRight(PinBottom(new Rect(1559f, 1017f, 212f, 30.74f)));
        static Rect MatchAutoRect => ShiftRight(PinBottom(new Rect(1771f, 988f, 119f, 60f)));
        // meeting_event の auto（172:258）。ゲージ 1557,1017 / 212×30.7、AUTO はその右 1769,988（sponsor と同じ）。
        static Rect MeetingAutoRect => ShiftRight(PinBottom(new Rect(1769f, 988f, 119f, 60f)));
        static Rect MeetingGaugeRect => ShiftRight(PinBottom(new Rect(1557f, 1017f, 212f, 30.74f)));
        // sponsor の auto。ゲージ 1557,1017 / 212×30.7、AUTO はその右 1769,988。
        static Rect SponsorGaugeRect => ShiftRight(PinBottom(new Rect(1557f, 1017f, 212f, 30.74f)));
        static Rect SponsorAutoRect => ShiftRight(PinBottom(new Rect(1769f, 988f, 119f, 60f)));
        static Rect SponsorFullAutoAnchor => ShiftRight(PinBottom(new Rect(1557f, 988f, 119f, 60f)));
        // match_preparation の日送り。Figma の 1573,879 / 1573,932 / 1438,1002。
        // 版 1.65 の match_preparation_redesign：キックオフ 1588,966 / 300×84、AUTO 1453,978、ゲージ 1225,984。
        static Rect LineupGaugeRect => ShiftRight(PinBottom(new Rect(1225f, 984f, 212f, 30.74f)));
        static Rect LineupDayButtonRect => ShiftRight(PinBottom(new Rect(1588f, 966f, 300f, 84f)));
        static Rect LineupAutoRect => ShiftRight(PinBottom(new Rect(1453f, 978f, 119f, 60f)));
        static Rect DayBarRect => new Rect(DayButtonRect.x, DayButtonRect.y - 8f * DayChromeScale - DayGaugeHeight, DayGaugeWidth, DayGaugeHeight);
        // button_gameday の中身。枠そのものは日送りボタンと同じ DayButtonRect。
        const float GameDayDesignWidth = 331f;
        const float GameDayDesignHeight = 130f;
        // button_auto は日送りボタンの左。Figma では下端を揃え、間隔は 16。
        const float AutoDesignWidth = 119f;
        const float AutoDesignHeight = 60f;
        const float AutoDesignGap = 16f;
        static readonly Color GameDayTextColor = new Color(58f / 255f, 6f / 255f, 0f, 1f);
        // キャラ詳細（版 1.61 からクラブハウスの詳細枠 568×596）。上と右の 24〜30 は ✕ ボタンのはみ出し分。
        // 版 1.73：詳細枠を縦に広げた（596 → 814）ので、ヘッダーの下（枠の上端 160）から置く。
        static readonly Rect DetailDesign = new Rect(36f, 136f, 598f, 838f);
        const float DetailPanelTop = 24f;
        static Rect DetailRect => KeepOnScreen(DetailDesign);

        public GameSession Session { get; private set; }

        string _status = "右下の「1日進める」で日が進みます。シーズン中の休日は5秒、ウィンターブレイクとオフシーズンは1秒です。";
        float _dayElapsed = -1f;
        float _matchDayWait = -1f; // AUTO の試合日に、ロッカールームへ進む前にメイン画面で待つ時間（-1＝待っていない）
        float _growthCursor;
        bool _matchScreen;
        DayPhase _phase;
        int _coreDelta;
        int _lightDelta;
        int _postMatchStepFrame = -1;
        Fixture _liveFixture;
        DateTime _playerFixtureDate;
        bool _playerFixtureCached;
        Fixture _playerFixture;
        readonly Dictionary<string, int> _dayDeltas = new Dictionary<string, int>();
        readonly HashSet<string> _groundAbsentees = new HashSet<string>();
        DateTime _squadDepartureDate;
        readonly MatchScreenView _matchScreenView = new MatchScreenView();
        readonly MatchPreparationView _lineupView = new MatchPreparationView();
        TeamSheet _lineupSheet;
        // 版 2.02：試合前の中継オープニングの経過（秒）と、手動のときに「キックオフ」を押したか。
        float _openingTime;
        // 版 2.11：手動で止まったスタメンの場面を、ボタンで何回先へ進めたか（0＝自クラブで止まる、1＝相手で止まる、2＝もう止まらない）。
        int _openingReleases;
        // 版 2.05：試合後の中継（選手評価・ヒーローインタビュー・監督インタビュー・順位表）の場面と経過（秒）。
        int _postStep;
        float _postTime;
        // 試合前の画面で相手のスタメン総合力を出すための、相手の監督が組むスタメン。
        TeamSheet _opponentSheet;
        readonly MonthReportView _monthReportView = new MonthReportView();
        readonly SponsorOfferView _sponsorOfferView = new SponsorOfferView();
        readonly RankingView _rankingView = new RankingView();
        // サポートキャラ。main の左下に出て、タップで support_event を開く。開いている間は日送りを止める。
        readonly SupportEventView _supportView = new SupportEventView();
        bool _supportOpen;
        SupportSuggestion _supportOffer;
        // 版 1.82：コーチの特訓の提案（頭上の吹き出しから開く）と、潜在スキルの目覚め（終わった日に自動で開く）。開いている間は日送りを止める。
        readonly SkillTrainingView _trainingView = new SkillTrainingView();
        bool _trainingOpen;
        bool _awakeOpen;
        // スポンサーの提案も同じ吹き出しで営業部が出てくる。タップで sponsor（契約書）を開き、開いている間は日送りを止める。
        bool _sponsorOpen;
        readonly GrowthLogView _growthLog = new GrowthLogView();
        readonly MainPickupView _pickups = new MainPickupView();
        bool _pickupHooked;
        // その日のうちにログへ出す予定。グラウンドの増減ポップと同じ時刻に出す。
        readonly List<GrowthLogItem> _growthLogQueue = new List<GrowthLogItem>();

        struct GrowthLogItem
        {
            public float At;
            public string Name;
            public GrowthStat Stat;
            public int Delta;
        }
        readonly SponsorCutView _sponsorCutView = new SponsorCutView();
        // スポンサー打ち切りの会議室（営業部の報告）を始めた時刻。
        float _cutStarted;
        readonly ClubEventView _eventView = new ClubEventView();
        readonly DebugMenuView _debugMenu = new DebugMenuView();
        readonly MeetingRoomView _meeting = new MeetingRoomView();
        bool _meetingClock;
        bool _meetingSuccess;
        // 版 1.98：交渉の選択肢を出している秒数（AUTO で待つ）。
        float _negotiationWait;
        // 版 1.98：交渉中に選手詳細を左に出しているか。
        bool _negotiationDetail;
        const float NegotiationAutoSeconds = 4f;
        int _storyStepFrame = -1;
        int _buildingOpenedFrame = -1;
        readonly ClubDialogView _dialogs = new ClubDialogView();
        bool _suppressOwnerOpen;
        readonly ClubSelectView _clubSelect = new ClubSelectView();
        readonly ScreenBgm _bgm = new ScreenBgm();
        MainScreenView _mainScreen;
        IMainCrowd _crowd;
        GUIStyle _titleStyle;
        GUIStyle _bodyStyle;
        GUIStyle _smallStyle;
        GUIStyle _buttonStyle;
        GUIStyle _plateLabelStyle;
        GUIStyle _plateLabelLeft;
        GUIStyle _plateLabelRight;
        GUIStyle _plateValueStyle;
        GUIStyle _noticeStyle;
        GUIStyle _dayButtonStyle;
        GUIStyle _gameDayTitleStyle;
        GUIStyle _gameDaySubtitleStyle;
        GUIStyle _volumeLabelStyle;
        Texture2D _infoFrame;
        Texture2D _circleTex;
        Texture2D _nextDayButton;
        Texture2D _gameDayButton;
        Texture2D _autoOff;
        Texture2D _autoOn;
        bool _autoPlay;
        bool _fullAuto;
        float _seasonNoticeElapsed;
        System.Numerics.BigInteger _payrollBeforeGrowth;
        bool _holdPayroll;
        Texture2D _dayGaugeFrame;
        Texture2D _dayGaugeTrack;
        Texture2D _dayGaugeFill;
        float _viewZoom = 1f;
        Vector2 _viewOrigin;
        readonly MiniEventDirector _miniEvents = new MiniEventDirector();
        readonly MiniEventSpotlight _spotlight = new MiniEventSpotlight();
        Font _font;
        string _bootError;
        bool _worldUiReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.isBatchMode) return;
            if (FindAnyObjectByType<GameRunner>() != null) return;
            var go = new GameObject("SoccerClubSession");
            DontDestroyOnLoad(go);
            go.AddComponent<GameRunner>();
        }

        void Awake()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if !UNITY_EDITOR && !UNITY_ANDROID
            var res = Screen.currentResolution;
            if (res.width > 0 && res.height > 0)
                Screen.SetResolution(res.width, res.height, FullScreenMode.FullScreenWindow);
#endif
            try
            {
                _font = JapaneseFont.Resolve();
                _clubSelect.Load();
                SetupDebugMenu();
                Main3DHook.OnBuildingTapped = OnMain3DBuildingTapped;
                _mainScreen = new MainScreenView();
                _infoFrame = Resources.Load<Texture2D>("MainScreen/frame_00");
                _nextDayButton = Resources.Load<Texture2D>("MainScreen/button_nextday");
                _gameDayButton = Resources.Load<Texture2D>("MainScreen/button_gameday");
                _autoOff = Resources.Load<Texture2D>("MainScreen/button_auto_off");
                _autoOn = Resources.Load<Texture2D>("MainScreen/button_auto_on");
                _dayGaugeFrame = Resources.Load<Texture2D>("MainScreen/gage_frame_nextday");
                _dayGaugeTrack = Resources.Load<Texture2D>("MainScreen/gage_framebg_nextday");
                _dayGaugeFill = Resources.Load<Texture2D>("MainScreen/gage_bar_nextday");
                if (GameSaveStore.TryRead(out var restored))
                {
                    AttachSession(restored);
                    _status = "前回の続きから始めます。";
                    Debug.Log("SoccerClub: restored " + Session.PlayerClub.Name + "  coins=" + Session.PlayerClub.Coins);
                }

                // 版 2.10：メイン画面（またはクラブ選択）の前面にタイトル画面を出す。
                OpenTitle();
            }
            catch (Exception exception)
            {
                _bootError = exception.ToString();
                Debug.LogException(exception);
            }
        }

        void EnsureWorldUi()
        {
            if (_worldUiReady) return;
            if (_mainScreen == null)
                _mainScreen = new MainScreenView();
            _mainScreen.Load();
            _dialogs.Load();
            _dialogs.OnSetMainView3D = use3d => SetMainView3D(use3d);
            _worldUiReady = true;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) TryAutoSave();
        }

        void OnApplicationQuit()
        {
            TryAutoSave();
        }

        void OnDestroy()
        {
            if (Main3DHook.OnBuildingTapped == (Action<FacilityKind>)OnMain3DBuildingTapped)
                Main3DHook.OnBuildingTapped = null;
        }

        void OnMain3DBuildingTapped(FacilityKind kind)
        {
            if (Session == null || CoveringScreen || _title.Active || _dialogs.IsOpen || MiniEventBlocksWorld || _debugMenu.IsOpen) return;
            if (_crowd != null && _crowd.SelectedId != null) return;
            _buildingOpenedFrame = UnityEngine.Time.frameCount;
            OpenPlace(PlaceKind(kind));
        }

        void BeginGame(int clubIndex)
        {
            try
            {
                AttachSession(GameSession.CreateNew(clubIndex));
                if (!GameSaveStore.Write(Session))
                    _status = "オートセーブに失敗しました。";
                Debug.Log("SoccerClub: " + Session.PlayerClub.Name + "  coins=" + Session.PlayerClub.Coins);
            }
            catch (Exception exception)
            {
                _bootError = exception.ToString();
                Debug.LogException(exception);
            }
        }

        void AttachSession(GameSession session)
        {
            EnsureWorldUi();
            if (Session != null) Session.StateChanged -= OnSessionChanged;
            Session = session;
            // 版 1.86：アバターを作るとき、選手の顔のパーツを id から引けるようにする。
            AvatarLibrary.FaceLookup = id => Session != null ? Session.PlayerById(id) : null;
            CloseSupport();
            CloseSponsorOffer();
            _growthLog.Clear();
            _growthLogQueue.Clear();
            Session.StateChanged += OnSessionChanged;
            _playerFixtureCached = false;
            _matchDayWait = -1f;
            _theaterPlayedDate = default;
            _theaterStoryA = null;
            _theaterStoryB = null;
            Main3DHook.SquadExitToStadium = false;
            _squadDepartureDate = DateTime.MinValue;
            _crowd = CreateMainCrowd();
            _crowd.Load();
            _companionRefresh = 0f;
            TickCrowd(0f);
            if (Session.HasMonthReport)
            {
                _phase = DayPhase.MonthReport;
                _dayElapsed = -1f;
                _status = "収支報告";
            }
            else if (Session.HasSponsorCut)
            {
                _phase = DayPhase.SponsorCut;
                _dayElapsed = -1f;
                _cutStarted = UnityEngine.Time.unscaledTime;
                _status = "スポンサー打ち切り";
            }
        }

        void OnSessionChanged()
        {
            TryAutoSave();
        }

        void TryAutoSave()
        {
            if (Session == null || _dayElapsed >= 0f || _phase != DayPhase.Idle) return;
            if (!GameSaveStore.Write(Session))
                _status = "オートセーブに失敗しました。";
        }

        void ReturnToClubSelect()
        {
            GameSaveStore.Delete();
            if (GameSaveStore.Exists)
            {
                _status = "セーブデータを消去できませんでした。";
                _dialogs.Open(ClubDialogView.Kind.Menu);
                return;
            }

            ResetRunState();
        }

        /// <summary>今のセッションを外し、日送りの状態を最初に戻す（セーブは触らない）。</summary>
        void ResetRunState()
        {
            CloseChampions();
            if (Session != null) Session.StateChanged -= OnSessionChanged;
            Session = null;
            _choosingNewClub = false;
            _crowd = null;
            Main3DHook.UseMain3D = false;
            Main3DHook.SquadExitToStadium = false;
            Main3DHook.CloseMain3D?.Invoke();
            _squadDepartureDate = DateTime.MinValue;
            _dayElapsed = -1f;
            _matchDayWait = -1f;
            _growthCursor = 0f;
            _autoPlay = false;
            _fullAuto = false;
            _holdPayroll = false;
            _matchScreen = false;
            _phase = DayPhase.Idle;
            _lineupSheet = null;
            _liveFixture = null;
            _playerFixtureCached = false;
            _dayDeltas.Clear();
            CloseSupport();
            CloseSponsorOffer();
            _dialogs.Close();
            _status = "右下の「1日進める」で日が進みます。シーズン中の休日は5秒、ウィンターブレイクとオフシーズンは1秒です。";
        }

        static IMainCrowd CreateMainCrowd()
        {
            if (AvatarPhotos.WantsMain3D() && Main3DHook.CreateCrowd != null)
            {
                Main3DHook.UseMain3D = true;
                return Main3DHook.CreateCrowd();
            }

            Main3DHook.UseMain3D = false;
            Main3DHook.SquadExitToStadium = false;
            Main3DHook.CloseMain3D?.Invoke();
            return new GroundCrowd();
        }

        float _companionRefresh;

        void TickCrowd(float deltaTime)
        {
            if (_crowd == null || Session == null) return;
            if (Session.IsClosedPeriod(Session.Time.CurrentDate))
            {
                _crowd.ClearSelection();
                if (Main3DHook.UseMain3D) Main3DHook.SetMainCastVisible?.Invoke(false);
                return;
            }
            if (Main3DHook.UseMain3D) Main3DHook.SetMainCastVisible?.Invoke(true);

            var date = Session.Time.CurrentDate.Date;
            bool stageDeparture = false;
            bool hideNonSquad = false;
            if (date.DayOfWeek == DayOfWeek.Sunday && _squadDepartureDate != date)
            {
                _squadDepartureDate = date;
                // 前日の土曜が練習日のときだけ、選手を出してから退場させる。試合日の翌日は選手もスタッフも最初から退場済み。
                bool matchYesterday = Session.ClubHasMatchOn(Session.PlayerClub, date.AddDays(-1));
                stageDeparture = !matchYesterday;
                hideNonSquad = matchYesterday;
            }

            var todayFixture = PlayerFixtureToday();
            bool preMatch = todayFixture != null && todayFixture.Result == null;
            bool matchHalfPassed = _matchDayWait >= 0f && _matchDayWait >= PaceSeconds() * 0.5f;
            bool showMatchDaySquad = preMatch && !matchHalfPassed;
            Main3DHook.SquadExitToStadium = preMatch && matchHalfPassed && todayFixture.Home == Session.PlayerClub;

            Session.CopyGroundAbsentees(Session.PlayerClub, _groundAbsentees, showMatchDaySquad);
            // 恋人・夫婦の組は1秒ごとに取り直す（関係イベントや移籍で変わる）。
            _companionRefresh -= deltaTime;
            if (_companionRefresh <= 0f)
            {
                _companionRefresh = 1f;
                Session.Relations.CopyCouples(Session.PlayerClub, _crowd.Companions);
            }

            _crowd.Tick(deltaTime, Session.PlayerClub, _groundAbsentees, stageDeparture, hideNonSquad);
        }

        void UpdateBgm()
        {
            if (_bootError != null) return;
            _bgm.Ensure(gameObject);
            _dialogs.Bgm = _bgm;
            // スタッツを挟んでも、試合の再生からリザルトまで同じ曲を止めない。
            bool match = Session != null
                && (_phase == DayPhase.Lineup || _phase == DayPhase.LockerRoom
                    || (_liveFixture != null
                        && ((_matchScreen && _phase == DayPhase.Advancing)
                            || _phase == DayPhase.Stats
                            || _phase == DayPhase.Ranking
                            || _phase == DayPhase.Settlement)));
            _bgm.Tick(match, UnityEngine.Time.deltaTime);
        }

        void Update()
        {
            UpdateBgm();
            // 版 2.10：タイトル画面を出している間は、日送りとメイン画面の操作を止める。
            if (UpdateTitle()) return;
            // 版 2.10：はじめからのクラブ選択中は、裏の（前のセーブの）メイン画面を止めておく。
            if (_choosingNewClub) return;
            // 本編の劇（3D）の間は、日送りとメイン画面を止める。
            if (UpdateTheater()) return;
            // 優勝の「CHAMPIONS」画面の間も同じ。
            if (UpdateChampions()) return;
            UpdateViewCamera(UnityEngine.Time.deltaTime);
            if (TheaterPlaying) return;
            // support_event を開いている間は、日送り（オートも含む）と成長を止めて待つ。
            if (_supportOpen)
            {
                if (Session != null && _supportOffer != null) return;
                CloseSupport();
            }

            if (_sponsorOpen)
            {
                if (Session != null && Session.HasSponsorOffer) return;
                CloseSponsorOffer();
            }

            if (_trainingOpen)
            {
                if (Session != null && Session.CurrentTrainingProposal != null) return;
                CloseTraining();
            }

            if (_awakeOpen)
            {
                if (Session != null && (Session.PendingAwakening != null || Session.PendingLearnedSkill != null)) return;
                CloseAwakening();
            }

            if (CanOpenAwakening())
            {
                _awakeOpen = true;
                return;
            }

            if (_crowd != null && Session != null)
            {
                TickCrowd(UnityEngine.Time.deltaTime);
                bool hideCast = Session.IsClosedPeriod(Session.Time.CurrentDate);
                if (Main3DHook.UseMain3D)
                {
                    _pinChrome = false;
                    bool canControl3d = !CoveringScreen && !_title.Active && !AdvPreviewOpen;
                    var world3d = ScreenTo(MainViewMatrix(), Input.mousePosition);
                    var chrome3d = ScreenTo(UiFitMatrix(), Input.mousePosition);
                    bool uiBlocked3d = HitsMainChromeForCamera(chrome3d) || AdvPreviewOpen;
                    bool canTapBuilding3d = canControl3d
                        && !uiBlocked3d
                        && !HitsSupportCallout(chrome3d)
                        && (_crowd == null || _crowd.SelectedId == null)
                        && (hideCast || _crowd == null || !_crowd.IsPointerBusy(world3d));
                    Main3DHook.UpdateMainCamera?.Invoke(canControl3d, uiBlocked3d, canTapBuilding3d, world3d);
                }
                if (!CoveringScreen && !hideCast && !_title.Active && !AdvPreviewOpen)
                {
                    _pinChrome = false;
                    var world = ScreenTo(MainViewMatrix(), Input.mousePosition);
                    var chrome = ScreenTo(UiFitMatrix(), Input.mousePosition);
                    bool down = Input.GetMouseButtonDown(0);
                    bool held = Input.GetMouseButton(0);
                    bool up = Input.GetMouseButtonUp(0);
                    UpdateFocusTap(chrome, down, up);
                    UpdateZoomRelease(chrome, down, up);
                    if (down)
                        _suppressOwnerOpen = ShouldSuppressOwnerOpen(chrome, world);
                    else if (!held && !up)
                        _suppressOwnerOpen = false;
                    if (Main3DHook.UseMain3D && Main3DHook.BlocksWorldTap)
                        _crowd.HandlePointer(world, false, false, true, true);
                    else
                        _crowd.HandlePointer(world, down, held, up, PointerBlocked(chrome, world));
                }
                else if (!Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0))
                {
                    _suppressOwnerOpen = false;
                }
            }
            if (Session == null || (Session.GameOver && _phase != DayPhase.MonthReport && _phase != DayPhase.SponsorCut))
            {
                _dayElapsed = -1f;
                _phase = DayPhase.Idle;
                _matchScreen = false;
                _lineupSheet = null;
                _holdPayroll = false;
                return;
            }

            if (_fullAuto && _dialogs.IsOpen)
                _dialogs.Close();

            if (_phase == DayPhase.LockerRoom)
            {
                UpdateLockerRoom();
            }
            else if (_phase == DayPhase.Lineup)
            {
                // 版 2.02：中継オープニング。手動のときはスタメンで止まり、「キックオフ」で先へ進む。フルオートは見せない。
                float before = _openingTime;
                // 版 2.08：試合前の画面を作った直後のフレームは重く、deltaTime が大きくなって対戦カードを飛ばしていた。1 フレームで進めるのは 1/20 秒まで。
                _openingTime += Mathf.Min(UnityEngine.Time.deltaTime, 0.05f);
                if (_fullAuto)
                {
                    if (_openingTime >= FullAutoNextSeconds) ConfirmLineup();
                }
                else
                {
                    float holdAt = MatchScreenView.OpeningHoldAt(_openingReleases);
                    if (!_autoPlay && holdAt >= 0f && before <= holdAt)
                        _openingTime = Mathf.Min(_openingTime, holdAt);
                    if (_openingTime >= MatchScreenView.OpeningLength)
                        ConfirmLineup();
                }
            }
            else if (_phase == DayPhase.Story)
            {
                if (IsMeetingRoom())
                {
                    BeginMeetingClock();
                    if (!HoldForNegotiation())
                        _dayElapsed += UnityEngine.Time.deltaTime;
                    if (_dayElapsed >= MeetingResultAt())
                    {
                        Session.ApplyOpenStory();
                        _meetingSuccess = IsExpiryMeeting() || IsNewYearMeeting() || IsSeasonalMeeting() || IsNoticeMeeting() || IsPartyMeeting()
                            || (IsTransferMeeting()
                                ? Session.TransferDeparted()
                                : Session.SigningJoined());
                    }

                    // パーティは、AUTO でなければ最後の場面で止めて「次へ」を待つ（版 1.62）。
                    if (IsPartyMeeting() && !_autoPlay)
                        _dayElapsed = Mathf.Min(_dayElapsed, MeetingDuration());
                    else if (_dayElapsed >= MeetingDuration())
                        FinishMeeting();
                }
                else if (_autoPlay)
                {
                    if (_dayElapsed < 0f) _dayElapsed = 0f;
                    _dayElapsed += UnityEngine.Time.deltaTime;
                    float wait = _fullAuto && NeedsManualNext() ? FullAutoNextSeconds : StorySeconds();
                    if (_dayElapsed >= wait)
                    {
                        // パーティの招待で誰も選んでいなければ、おまかせで選んでから決める（版 1.62）。
                        if (IsPartyInvite() && Session.CurrentStory.Invited.Count == 0)
                            Session.RecommendPartyGuests(Session.CurrentStory);
                        AdvanceAutoStory();
                    }
                }
            }
            else if (_phase == DayPhase.Stats)
            {
                // 版 2.05：試合後の中継。手動のときは場面の最後で止まり「次へ」を待つ。
                _postTime += UnityEngine.Time.deltaTime;
                float length = MatchScreenView.PostShowLength(_postStep);
                if (_autoPlay)
                {
                    if (_postTime >= (_fullAuto ? FullAutoNextSeconds : length + 0.6f))
                        ContinuePostMatch();
                }
                else if (_postTime > length)
                {
                    _postTime = length;
                }
            }
            else if (_phase == DayPhase.Ranking || _phase == DayPhase.Settlement)
            {
                if (_autoPlay)
                {
                    if (_dayElapsed < 0f) _dayElapsed = 0f;
                    _dayElapsed += UnityEngine.Time.deltaTime;
                    if (_dayElapsed >= NextSeconds(ReviewSeconds))
                        ContinuePostMatch();
                }
            }
            else if (_phase == DayPhase.MonthReport || _phase == DayPhase.SponsorCut)
            {
                if (_autoPlay)
                {
                    if (_dayElapsed < 0f) _dayElapsed = 0f;
                    _dayElapsed += UnityEngine.Time.deltaTime;
                    if (_dayElapsed >= ReportWaitSeconds())
                        ContinuePostMatch();
                }
            }
            else if (_phase == DayPhase.Advancing && _dayElapsed >= 0f)
            {
                // 版 1.96：メイン画面でイベントやメニュー類を開いている間は、進行ゲージ（と成長）を止める。
                if (!DayGaugePaused) _dayElapsed += UnityEngine.Time.deltaTime;
                float progressed = Mathf.Clamp01(_dayElapsed / AdvanceSeconds());
                float slice = progressed - _growthCursor;
                if (slice > 0f)
                {
                    Session.ApplyGrowth(slice);
                    _growthCursor = progressed;
                }

                FlushGrowthLog(_dayElapsed);

                // 関係イベントの再生中は日の終わりで待つ。日が終わるとスポンサー契約や収支報告などが開いて、イベントが途中で消えてしまうため。
                if (_dayElapsed >= AdvanceSeconds() && _miniEvents.HoldsDay)
                    _dayElapsed = AdvanceSeconds();
                else if (_dayElapsed >= AdvanceSeconds())
                {
                    _dayElapsed = AdvanceSeconds();
                    if (_growthCursor < 1f)
                    {
                        Session.ApplyGrowth(1f - _growthCursor);
                        _growthCursor = 1f;
                    }

                    FlushGrowthLog(float.MaxValue);

                    _holdPayroll = false;
                    if (_matchScreen && _liveFixture != null && _liveFixture.Result != null)
                        BeginStats();
                    else
                        FinishAdvancedDay();
                }
            }

            bool seasonNotice = Session != null && !string.IsNullOrEmpty(Session.SeasonNotice);
            bool holdDialog = _dialogs.IsOpen && !_fullAuto;
            // お知らせは手動なら次の日を押すまで出す。オート中は少し見せてから自動で進める（オートは止めない）。
            if (!seasonNotice) _seasonNoticeElapsed = 0f;
            else if (_autoPlay && _phase == DayPhase.Idle && !holdDialog) _seasonNoticeElapsed += UnityEngine.Time.deltaTime;
            bool holdNotice = seasonNotice && !_fullAuto && (!_autoPlay || _seasonNoticeElapsed < SeasonNoticeAutoSeconds);
            // 関係イベント（友達・親友・恋人・夫婦）の再生中は、ほかのイベントを割り込ませない。
            if (_phase == DayPhase.Idle && Session != null && Session.CurrentStory != null && !_dialogs.IsOpen && !_miniEvents.HoldsDay)
                OpenStoryPhase();
            // 版 1.100：潜在スキルが目覚めた選手がいれば、次の日を始めずに目覚めの画面を先に出す
            // （以前は AUTO だと同じフレームで次の日が始まり、何も止まらない日が来るまで出なかった）。
            else if (_autoPlay && _phase == DayPhase.Idle && _dayElapsed < 0f && !holdDialog && !holdNotice && !_miniEvents.HoldsDay
                     && !AdvPreviewOpen && !CanOpenAwakening())
            {
                if (_matchDayWait >= 0f)
                {
                    var today = PlayerFixtureToday();
                    if (today == null || today.Result != null || _fullAuto)
                    {
                        _matchDayWait = -1f;
                        BeginDayAdvance();
                    }
                    else if (!DayGaugePaused)
                    {
                        _matchDayWait += UnityEngine.Time.deltaTime;
                        if (_matchDayWait >= PaceSeconds())
                        {
                            _matchDayWait = -1f;
                            OpenLockerRoom();
                        }
                    }
                }
                else
                {
                    BeginDayAdvance();
                }
            }
        }

        static bool AdvPreviewOpen =>
            (Main3DHook.IsAdvPreviewOpen != null && Main3DHook.IsAdvPreviewOpen())
            || (Main3DHook.IsTheaterOpen != null && Main3DHook.IsTheaterOpen())
            || (Main3DHook.IsMatchPitchOpen != null && Main3DHook.IsMatchPitchOpen());

        /// <summary>
        /// メイン画面の 1 日の進行を止めるとき（版 1.96）。ダイアログ（メニュー・施設・クラブハウスなど）、
        /// 関係イベント・日常の会話・居残り練習（立ち絵の画面と、2 人が歩み寄る間）、キャラの詳細を開いている間。
        /// 施設・人事・スポンサー・特訓の提案は、開いている間 Update の先頭で止めている。試合画面は止めない。
        /// </summary>
        bool DayGaugePaused =>
            !_matchScreen
            && (_dialogs.IsOpen
                || _miniEvents.Spotlight
                || _miniEvents.HoldsDay
                || AdvPreviewOpen
                || (_crowd != null && _crowd.SelectedId != null));

        bool CoveringScreen =>
            _phase == DayPhase.Lineup || _phase == DayPhase.LockerRoom || _phase == DayPhase.Stats || _phase == DayPhase.Ranking || _phase == DayPhase.Settlement || _phase == DayPhase.MonthReport
            || _phase == DayPhase.SponsorCut || _phase == DayPhase.Story || _matchScreen
            || _supportOpen || _sponsorOpen || _trainingOpen || _awakeOpen;

        float PaceSeconds()
        {
            if (Session == null) return DayAdvanceSeconds;
            var date = Session.Time.CurrentDate;
            if (Session.IsClosedPeriod(date)) return ClosedPeriodAdvanceSeconds;
            if (date.DayOfWeek == DayOfWeek.Sunday) return SeasonHolidayAdvanceSeconds;
            return DayAdvanceSeconds;
        }

        float AdvanceSeconds()
        {
            if (_matchScreen && _liveFixture != null)
                return MatchScreenView.Duration(_liveFixture, PaceSeconds());
            return PaceSeconds();
        }

        float StorySeconds()
        {
            var story = Session != null ? Session.CurrentStory : null;
            if (story != null && (story.Kind == ClubStoryKind.Transfer
                || story.Kind == ClubStoryKind.Signing
                || story.Kind == ClubStoryKind.ContractExpiry
                || story.Kind == ClubStoryKind.Seasonal
                || story.Kind == ClubStoryKind.NewYear))
                return ReviewSeconds;
            return DayAdvanceSeconds;
        }

        bool CanAutoStory()
        {
            var story = Session != null ? Session.CurrentStory : null;
            return story != null
                && (story.Kind == ClubStoryKind.Transfer
                    || story.Kind == ClubStoryKind.Signing
                    || story.Kind == ClubStoryKind.ContractExpiry
                    || story.Kind == ClubStoryKind.Seasonal
                    || story.Kind == ClubStoryKind.NewYear);
        }

        bool NeedsManualNext()
        {
            return Session != null && Session.CurrentStory != null && !CanAutoStory() && !IsMeetingRoom();
        }

        float NextSeconds(float normal)
        {
            return _fullAuto ? FullAutoNextSeconds : normal;
        }

        void AdvanceAutoStory()
        {
            AdvanceOpenStory();
        }

        // 版 2.10：OnGUI はタイトル画面（GameRunner.Title.cs）が受け、ゲームの画面はここで描く。
        void DrawGameGui()
        {
            if (Debug.isDebugBuild && Main3DHook.IsMatchPitchOpen != null && Main3DHook.IsMatchPitchOpen())
            {
                Main3DHook.DrawMatchPitch?.Invoke();
                Main3DHook.DrawDebugOverlay?.Invoke();
                return;
            }
            if (Debug.isDebugBuild && Main3DHook.IsTheaterOpen != null && Main3DHook.IsTheaterOpen())
            {
                Main3DHook.DrawTheater?.Invoke();
                Main3DHook.DrawDebugOverlay?.Invoke();
                return;
            }
            if (TheaterPlaying)
            {
                Main3DHook.Theater.Draw();
                if (Debug.isDebugBuild) Main3DHook.DrawDebugOverlay?.Invoke();
                return;
            }
            if (ChampionsCovers)
            {
                DrawChampions();
                if (Debug.isDebugBuild) Main3DHook.DrawDebugOverlay?.Invoke();
                return;
            }
            DrawGameGuiCore();
            if (Debug.isDebugBuild)
            {
                Main3DHook.DrawAdvPreview?.Invoke();
                Main3DHook.DrawDebugOverlay?.Invoke();
            }
        }

        void DrawGameGuiCore()
        {
            if (_bootError != null)
            {
                GUI.Label(new Rect(24f, 24f, Screen.width - 48f, Screen.height - 48f), _bootError);
                return;
            }

            EnsureStyles();
            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;

            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(0.74f, 0.86f, 0.93f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 版 2.10：タイトルの「はじめから」では、セーブを残したままクラブ選択を出す（Session は前のセーブのまま）。
            if (Session == null || _choosingNewClub)
            {
                UseUiScreen();
                var action = _dialogs.DrawClubSelect(_font, _clubSelect.EmblemTexture, TitleSaveInfo(), out int chosen);
                if (action == ClubDialogView.ClubSelectAction.Start)
                    StartChosenClub(chosen);
                else if (action == ClubDialogView.ClubSelectAction.BackToTitle)
                {
                    // 版 2.10：タイトルの裏はメイン画面に戻す（セーブが無いときは緑の地）。
                    _choosingNewClub = false;
                    _title.Reopen();
                }
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            var club = Session.PlayerClub;
            if (_supportOpen && _supportOffer != null)
            {
                UseUiScreen();
                var supportChoice = _supportView.Draw(_supportOffer, Session, _font);
                DrawAutoButton(SponsorAutoRect);
                if (supportChoice != SupportChoice.None) ResolveSupport(supportChoice);
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_trainingOpen && Session.CurrentTrainingProposal != null)
            {
                UseUiScreen();
                Player picked;
                var trainingChoice = _trainingView.DrawProposal(Session, Session.CurrentTrainingProposal, _font, out picked);
                DrawAutoButton(SponsorAutoRect);
                if (trainingChoice != TrainingChoice.None) ResolveTraining(trainingChoice, picked);
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_awakeOpen && (Session.PendingAwakening != null || Session.PendingLearnedSkill != null))
            {
                UseUiScreen();
                if (Session.PendingAwakening != null)
                {
                    if (_trainingView.DrawAwakening(Session, Session.PendingAwakening, _font))
                    {
                        Session.DismissAwakening();
                        _trainingView.Clear();
                        if (Session.PendingAwakening == null && Session.PendingLearnedSkill == null) CloseAwakening();
                        TryAutoSave();
                    }
                }
                else
                {
                    var learned = Session.PendingLearnedSkill;
                    var learnedPlayer = learned != null ? Session.PlayerById(learned.PlayerId) : null;
                    var learnedSkill = learned != null ? SkillCatalog.Find(learned.SkillId) : null;
                    if (_trainingView.DrawLearnedSkill(Session, learnedPlayer, learnedSkill, _font))
                    {
                        Session.DismissLearnedSkill();
                        _trainingView.Clear();
                        if (Session.PendingAwakening == null && Session.PendingLearnedSkill == null) CloseAwakening();
                        TryAutoSave();
                    }
                }

                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_sponsorOpen && Session.PendingSponsorOffer != null)
            {
                UseUiScreen();
                var sponsorChoice = _sponsorOfferView.Draw(Session.PendingSponsorOffer, Session, _font);
                DrawAutoButton(SponsorAutoRect);
                if (sponsorChoice == SponsorChoice.Accept) AcceptSponsorOffer();
                else if (sponsorChoice == SponsorChoice.Decline) DeclineSponsorOffer();
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.LockerRoom)
            {
                UseUiScreen();
                DrawLockerRoom(club);
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.Lineup)
            {
                UseUiScreen();
                // 版 2.02 から試合前の中継オープニング（MatchScreenView.Opening.cs）。以前は match_preparation_redesign の枠。
                var openingFixture = PlayerFixtureToday();
                MatchScreenView.Prepare3D(openingFixture);
                // フルオートではオープニングを見せない（0.45 秒で試合に入るので、帯などが一瞬だけ見えないよう t=0 のまま描く）。
                _matchScreenView.DrawOpening(openingFixture, club, _lineupSheet, _opponentSheet, _crowd, OpeningInfo(openingFixture, club), _fullAuto ? 0f : _openingTime, _font);
                DrawLineupChrome();
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.Stats && _liveFixture != null)
            {
                UseUiScreen();
                // 版 2.05：試合後の中継（MatchScreenView.PostShow.cs）。以前は試合結果（評価）と順位表の 2 画面。
                _matchScreenView.DrawPostShow(Session, _liveFixture, club, _crowd, _postStep, _postTime, _font);
                DrawPostShowChrome();
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.Ranking && _liveFixture != null)
            {
                UseUiScreen();
                _dialogs.DrawPostMatchRanking(Session, _liveFixture, club, _font);
                DrawRankingChrome();
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.Settlement && _liveFixture != null)
            {
                UseUiScreen();
                _dialogs.DrawPostMatchInfo(Session, _liveFixture, club, _coreDelta, _lightDelta, _font);
                DrawRankingChrome();
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.MonthReport && Session.PendingMonthReport != null)
            {
                UseUiScreen();
                // 版 1.65 から Figma の month_report（試合後の画面と同じ枠）。
                _dialogs.DrawMonthReport(Session, Session.PendingMonthReport, _font);
                DrawMonthReportChrome();
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.SponsorCut && Session.PendingSponsorCut != null)
            {
                UseUiScreen();
                float cutElapsed = UnityEngine.Time.unscaledTime - _cutStarted;
                _meeting.DrawSponsorCut(Session.PendingSponsorCut, Session, _font, cutElapsed);
                DrawReviewChrome();
                // 版 1.66：ボタン以外をタップしたら、台詞を待たずに次へ（最後の台詞のあとは「次へ」で閉じる）。
                if (TakeScreenTap())
                {
                    var cutMarks = MeetingRoomView.SponsorCutTimeline();
                    float next = MeetingRoomView.NextMark(cutMarks, cutElapsed);
                    if (next > cutElapsed) _cutStarted -= next - cutElapsed;
                }
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (_phase == DayPhase.Story)
            {
                if (Session.CurrentStory == null)
                    _phase = DayPhase.Idle;
                else if (IsMeetingRoom())
                {
                    UseUiScreen();
                    float elapsed = _dayElapsed < 0f ? 0f : _dayElapsed;
                    bool outcome = _meetingClock ? _meetingSuccess : PredictedMeetingOutcome();
                    _meeting.Draw(Session.CurrentStory, Session, _font, elapsed, outcome);
                    // 版 1.98：移籍・補強の交渉。選択肢を出している間は、画面のタップで台詞を飛ばさない。
                    bool negotiating = NegotiationShowing(elapsed);
                    if (negotiating)
                    {
                        float autoLeft = _autoPlay && !_fullAuto ? Mathf.Max(0f, NegotiationAutoSeconds - _negotiationWait) : -1f;
                        if (_negotiationDetail)
                            DrawNegotiationDetail();
                        string pick = _meeting.DrawNegotiation(Session.CurrentStory, Session, _font, autoLeft, _negotiationDetail);
                        if (pick == MeetingRoomView.NegotiationDetailId)
                            _negotiationDetail = !_negotiationDetail;
                        else if (pick == MeetingRoomView.NegotiationEndId)
                            Session.EndNegotiation();
                        else if (pick != null)
                            Session.ChooseNegotiation(pick);
                        if (pick != null && pick != MeetingRoomView.NegotiationDetailId)
                        {
                            _negotiationWait = 0f;
                            _negotiationDetail = false;
                            _meetingSuccess = PredictedMeetingOutcome();
                        }
                    }

                    float duration = IsPartyMeeting()
                        ? MeetingRoomView.PartyDuration(Session.CurrentStory)
                        : IsNoticeMeeting()
                        ? MeetingRoomView.NoticeDuration
                        : IsSeasonalMeeting()
                        ? MeetingRoomView.SeasonalDuration(Session.CurrentStory)
                        : IsNewYearMeeting()
                        ? MeetingRoomView.NewYearDuration
                        : IsExpiryMeeting()
                        ? MeetingRoomView.ExpiryDuration
                        : IsTransferMeeting()
                            ? MeetingRoomView.TransferDuration(outcome)
                            : MeetingRoomView.Duration(outcome);
                    DrawDayGauge(MeetingGaugeRect, duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration));
                    DrawAutoButton(MeetingAutoRect);
                    DrawFullAutoButton(MeetingAutoRect);
                    // パーティは、AUTO でないときゲージの左に「次へ」を出す（試合後の画面と同じ）。
                    if (IsPartyMeeting() && !_autoPlay && _dialogs.DrawPostMatchNext(RankingNextRect, _font))
                        FinishMeeting();
                    // 版 1.66：ボタン以外をタップしたら、台詞を待たずに次へ。
                    else if (TakeScreenTap() && !negotiating)
                        SkipMeetingLine();
                    GUI.matrix = previousMatrix;
                    GUI.color = previousColor;
                    return;
                }
                else
                {
                    UseUiScreen();
                    if (_eventView.Draw(Session.CurrentStory, Session, _font))
                        AdvanceOpenStory();
                    // パーティの招待画面にも AUTO とゲージを出す（版 1.62）。AUTO でないときは「決定」で進む。
                    if (CanAutoStory() || IsPartyInvite())
                        DrawPersonnelAuto();
                    GUI.matrix = previousMatrix;
                    GUI.color = previousColor;
                    return;
                }
            }

            if (_matchScreen && _phase == DayPhase.Advancing && _dayElapsed >= 0f && _liveFixture != null)
            {
                UseUiScreen();
                float progress = _dayElapsed <= 0f ? 0f : Mathf.Clamp01(_dayElapsed / AdvanceSeconds());
                _matchScreenView.Draw(_liveFixture, progress, club, _font);
                if (_crowd != null)
                    // 版 2.04：下の他会場の途中経過（y 1032〜）に重ならないよう 20 上げた。
                    _crowd.DrawGrowthRow(new Rect(48f, 880f, 1120f, 150f), _dayElapsed);
                DrawDayGauge(MatchGaugeRect, Mathf.Clamp01(_dayElapsed / AdvanceSeconds()));
                DrawAutoButton(MatchAutoRect);
                DrawFullAutoButton(MatchAutoRect);
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            UseMainWorld();
            bool hideCast = Session.IsClosedPeriod(Session.Time.CurrentDate);
            // 関係イベントは立ち絵で見せるので、歩いているキャラは話す動きをさせない。
            string talking = _miniEvents.Active && !_miniEvents.Spotlight ? _miniEvents.SpeakerId : null;
            if (Main3DHook.UseMain3D)
            {
                Main3DHook.SyncMainFacilities?.Invoke(club);
                Main3DHook.SetMainCastVisible?.Invoke(!hideCast);
                Main3DHook.DrawWorld?.Invoke();
                if (_crowd != null && !hideCast)
                    _crowd.Draw(_dayElapsed, false, talking);
            }
            else
            {
                _mainScreen.DrawScenery(club);
                if (_crowd != null && !hideCast)
                    _crowd.Draw(_dayElapsed, true, talking);
                _mainScreen.DrawClubhouse(club);
                if (_crowd != null && !hideCast)
                    _crowd.Draw(_dayElapsed, false, talking);
                // 3D キャラの負荷テスト（デバッグメニュー）。テストしていなければ何も描かない。
                Main3DHook.DrawWorld?.Invoke();
            }
            var worldMouse = MouseInReference();
            // 版 2.10：タイトルの裏では、キャラと建物だけを見せる。
            if (TitleHidesMainChrome)
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            UseMainChrome();
            var chromeMouse = MouseInReference();
            bool dialogOpen = _dialogs.IsOpen;
            bool overDialog = false;
            if (dialogOpen)
            {
                UseUiScreen();
                overDialog = _dialogs.ActiveBounds.Contains(MouseInReference());
                UseMainChrome();
            }

            bool overPlayer = !hideCast && _crowd != null && _crowd.IsPointerBusy(worldMouse);
            bool overDetail = !dialogOpen && _crowd != null && _crowd.SelectedId != null && DetailRect.Contains(chromeMouse);
            bool overChrome = EmblemRect.Contains(chromeMouse)
                || HitsInfoPlate(chromeMouse)
                || MenuButtonRect.Contains(chromeMouse)
                || HitsMainDayButton(chromeMouse)
                || HitsMainAutoButton(chromeMouse)
                || HitsMainFullAutoButton(chromeMouse)
                || HitsDebugMenu(chromeMouse)
                || HitsMainDayGauge(chromeMouse)
                || HitsSupportCallout(chromeMouse)
                || overPlayer
                || overDetail
                || overDialog;
            if (!dialogOpen && !_suppressOwnerOpen && !overChrome && !MiniEventBlocksWorld && !Main3DHook.UseMain3D)
            {
                UseMainWorld();
                if (_mainScreen.DrawBuildingHits(club, out var picked))
                    OpenPlace(PlaceKind(picked));
                UseMainChrome();
            }

            bool openBefore = dialogOpen;
            if (!_dialogs.IsOpen && _crowd != null && _crowd.SelectedId != null)
                DrawCharacterDetail(club, _crowd.SelectedId);

            bool clubhouseDialog = _dialogs.Current == ClubDialogView.Kind.Clubhouse;
            bool flatDialog = _dialogs.UsesFullScreenFlat;
            if (Event.current.type == EventType.Repaint)
                _growthLog.Tick(UnityEngine.Time.unscaledDeltaTime);
            // 版 2.11：居残り練習を見せている間、およびフラットデザインの全面画面の間は、メイン画面の UI を隠す。
            bool hideChrome = _miniEvents.PracticeShowing || flatDialog;
            if (!hideChrome)
            {
                if (!_dialogs.IsOpen && (_crowd == null || _crowd.SelectedId == null))
                    _growthLog.Draw(GrowthLogOrigin, _font);
                DrawEmblem(club);
                if (!hideCast)
                    DrawCharacterMessage(club);
                DrawSupportCallout();
                DrawPickups();
                if (!clubhouseDialog)
                    DrawInfoPlates(club);
                DrawMenuButton();
                DrawAutoButton(MainAutoRect);
                DrawFullAutoButton(MainFullAutoAnchor);
                DrawDebugMenu();
                DrawDayControl();
            }
            if (!hideCast)
                DrawMiniEventSpotlight();
            if (_dialogs.IsOpen)
            {
                UseUiScreen();
                _dialogs.Draw(Session, _font, _status, message => _status = message, FocusCharacter);
                UseMainChrome();
            }
            if (_dialogs.TakeResetRequest())
            {
                ReturnToClubSelect();
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            if (clubhouseDialog && !flatDialog)
                DrawInfoPlates(club);
            DrawSeasonNotice();
            ClosePlaceOnOutsideClick(openBefore);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        void OpenPlace(ClubDialogView.Kind kind)
        {
            _dialogs.Open(kind);
            if (_crowd != null) _crowd.ClearSelection();
        }

        void FocusCharacter(string id)
        {
            _dialogs.Close();
            if (_crowd != null) _crowd.Select(id);
        }

        static ClubDialogView.Kind PlaceKind(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium: return ClubDialogView.Kind.Stadium;
                case FacilityKind.TrainingGround:
                case FacilityKind.TrainingFacility:
                    return ClubDialogView.Kind.Training;
                default: return ClubDialogView.Kind.Clubhouse;
            }
        }

        void ClosePlaceOnOutsideClick(bool wasOpen)
        {
            if (!wasOpen || !_dialogs.IsOpen || _buildingOpenedFrame == UnityEngine.Time.frameCount) return;
            var click = Event.current;
            if (click.type != EventType.MouseUp || click.button != 0) return;
            var ui = ScreenTo(UiFitMatrix(), Input.mousePosition);
            if (_dialogs.ActiveBounds.Contains(ui)) return;
            var chrome = ui;
            if (MenuButtonRect.Contains(chrome) || HitsMainDayButton(chrome) || HitsMainAutoButton(chrome) || HitsMainFullAutoButton(chrome))
                return;
            if (HitsMainDayGauge(chrome)) return;
            _dialogs.Close();
            click.Use();
        }

        /// <summary>
        /// メイン画面の地面（1920×1080）を画面いっぱいに敷く倍率。隙間が出ないよう、縦横の大きいほうに合わせる。
        /// 16:9 より横長（スマホ）は横幅に合わせて上下が少し隠れ、
        /// 16:9 より縦長（3:2 や 4:3 のタブレット）は高さに合わせて左右が少し隠れる。
        /// </summary>
        internal static float WorldScale
        {
            get
            {
                if (Screen.width <= 0 || Screen.height <= 0) return 1f;
                return Mathf.Max(Screen.width / (float)ReferenceWidth, Screen.height / (float)ReferenceHeight);
            }
        }

        /// <summary>縦長の画面で、地面の左右がそれぞれ何 px（基準座標）隠れているか。16:9 以上の横長では 0。</summary>
        internal static float WorldSideInset
        {
            get
            {
                float scale = WorldScale;
                if (scale <= 0f) return 0f;
                float visible = Screen.width / scale;
                return Mathf.Max(0f, (ReferenceWidth - visible) * 0.5f);
            }
        }

        /// <summary>
        /// 地面を画面いっぱいに敷き、中央に置く（<see cref="WorldScale"/>）。
        /// UI は <see cref="UiFitMatrix"/> で画面の中に収め、上下・左右の端に寄せるものは Pin / Shift で寄せる。
        /// </summary>
        internal static Matrix4x4 GuiScaleMatrix()
        {
            float scale = WorldScale;
            float ox = (Screen.width - ReferenceWidth * scale) * 0.5f;
            float oy = (Screen.height - ReferenceHeight * scale) * 0.5f;
            return Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
        }

        /// <summary>
        /// 上下が隠れる割合だけ UI を均一に縮小し、画面の中に収める。
        /// 横幅 1920 の絵は <see cref="GuiScaleMatrix"/> 側で左右の端に合わせたままにする。
        /// </summary>
        internal static Matrix4x4 UiFitMatrix()
        {
            float scale = Mathf.Min(Screen.width / (float)ReferenceWidth, Screen.height / (float)ReferenceHeight);
            float ox = (Screen.width - ReferenceWidth * scale) * 0.5f;
            float oy = (Screen.height - ReferenceHeight * scale) * 0.5f;
            return Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
        }

        Matrix4x4 MainViewMatrix()
        {
            var view = GuiScaleMatrix();
            if (_viewZoom <= 1.001f) return view;
            float zoom = _viewZoom;
            var pan = Matrix4x4.TRS(
                new Vector3(-_viewOrigin.x * zoom, -_viewOrigin.y * zoom, 0f),
                Quaternion.identity,
                new Vector3(zoom, zoom, 1f));
            return view * pan;
        }

        /// <summary>地面の基準座標を、ズームしていない UI 座標へ変換する。</summary>
        Vector2 WorldToChrome(Vector2 world)
        {
            float zoom = Mathf.Max(1f, _viewZoom);
            float wx = (world.x - _viewOrigin.x) * zoom;
            float wy = (world.y - _viewOrigin.y) * zoom;
            float worldScale = WorldScale;
            float worldOffsetX = (Screen.width - ReferenceWidth * worldScale) * 0.5f;
            float worldOffsetY = (Screen.height - ReferenceHeight * worldScale) * 0.5f;
            float screenX = worldOffsetX + wx * worldScale;
            float screenY = worldOffsetY + wy * worldScale;
            float uiScale = Mathf.Min(Screen.width / (float)ReferenceWidth, Screen.height / (float)ReferenceHeight);
            if (uiScale <= 0f) return world;
            float offsetX = (Screen.width - ReferenceWidth * uiScale) * 0.5f;
            float offsetY = (Screen.height - ReferenceHeight * uiScale) * 0.5f;
            return new Vector2((screenX - offsetX) / uiScale, (screenY - offsetY) / uiScale);
        }

        /// <summary>友達・親友・恋人・夫婦のイベント（mini_event_sp）。メイン画面の上に2人の立ち絵を重ねる。</summary>
        void DrawMiniEventSpotlight()
        {
            var cue = _miniEvents.CurrentSpotlight;
            if (cue == null)
            {
                _spotlight.Clear();
                return;
            }

            _spotlight.Draw(Session, cue, _font);
            // 版 1.66：ボタン以外をタップしたら、台詞を待たずに次へ。
            if (TakeScreenTap()) _miniEvents.SkipLine();
        }

        /// <summary>
        /// ボタンなどに使われなかった画面タップ（左ボタンを離した）を 1 回受け取る。台詞を飛ばすのに使う（版 1.66）。
        /// ボタンは先に描いた順にイベントを使うので、ボタンを描いたあとに呼ぶ。
        /// </summary>
        static bool TakeScreenTap()
        {
            var e = Event.current;
            if (e == null || e.type != EventType.MouseUp || e.button != 0) return false;
            e.Use();
            return true;
        }

        /// <summary>会議室の今の区切り。MeetingDuration と同じ分け方。</summary>
        MeetingRoomView.Marks MeetingMarks()
        {
            var story = Session.CurrentStory;
            if (IsPartyMeeting()) return MeetingRoomView.PartyTimeline(story);
            if (IsNoticeMeeting()) return MeetingRoomView.NoticeTimeline();
            if (IsSeasonalMeeting()) return MeetingRoomView.SeasonalMarks(story);

            if (IsNewYearMeeting()) return MeetingRoomView.NewYearTimeline();
            if (IsExpiryMeeting()) return MeetingRoomView.ExpiryTimeline();
            bool outcome = _meetingClock ? _meetingSuccess : PredictedMeetingOutcome();
            return IsTransferMeeting() ? MeetingRoomView.TransferTimeline(outcome) : MeetingRoomView.Timeline(outcome);
        }

        /// <summary>会議室の台詞を飛ばして、次の区切りまで時計を進める。最後なら次の Update で終わる。</summary>
        void SkipMeetingLine()
        {
            BeginMeetingClock();
            float next = MeetingRoomView.NextMark(MeetingMarks(), _dayElapsed < 0f ? 0f : _dayElapsed);
            // 版 1.98：交渉の選択肢より先へは飛ばさない。
            if (Session != null && Session.NegotiationOpen && (IsTransferMeeting() || IsSigningMeeting()))
                next = Mathf.Min(next, MeetingRoomView.ChoiceAt(IsTransferMeeting()));
            _dayElapsed = next;
        }

        /// <summary>版 1.98：交渉中の選手詳細。メイン画面の詳細と同じ枠を左に出す。✕ で閉じる。</summary>
        void DrawNegotiationDetail()
        {
            var story = Session != null ? Session.CurrentStory : null;
            if (story == null) return;
            var club = Session.PlayerClub;
            var player = story.Kind == ClubStoryKind.Signing ? story.Incoming : FindPlayer(club, story.PlayerId);
            if (player == null)
            {
                _negotiationDetail = false;
                return;
            }

            var rect = DetailRect;
            bool close;
            bool acted;
            _dialogs.DrawMainDetail(Session, _font, club, player, null, new Vector2(rect.x, rect.y + DetailPanelTop), null, out close, out acted);
            if (close) _negotiationDetail = false;
        }

        /// <summary>交渉の選択肢を出す場面か（移籍・補強で、時計が ChoiceAt に着いていて、まだ交渉を終えていない）。</summary>
        bool NegotiationShowing(float elapsed)
        {
            if (Session == null || !Session.NegotiationOpen) return false;
            if (!IsTransferMeeting() && !IsSigningMeeting()) return false;
            return elapsed >= MeetingRoomView.ChoiceAt(IsTransferMeeting()) - 0.001f;
        }

        /// <summary>
        /// 版 1.98：交渉の選択肢のところで時計を止める。フルオートは選ばずに結果へ。
        /// AUTO は NegotiationAutoSeconds 待って、選ばれなければそのまま結果へ（おまかせ）。止めているあいだは true。
        /// </summary>
        bool HoldForNegotiation()
        {
            if (Session == null || !Session.NegotiationOpen) return false;
            if (!IsTransferMeeting() && !IsSigningMeeting()) return false;
            float choiceAt = MeetingRoomView.ChoiceAt(IsTransferMeeting());
            if (_dayElapsed < choiceAt) return false;
            if (_fullAuto)
            {
                Session.EndNegotiation();
                _meetingSuccess = PredictedMeetingOutcome();
                return false;
            }

            _dayElapsed = choiceAt;
            // 選手詳細を見ている間は、AUTO でも待つ。
            if (_autoPlay && !_negotiationDetail)
            {
                _negotiationWait += UnityEngine.Time.deltaTime;
                if (_negotiationWait >= NegotiationAutoSeconds)
                {
                    _negotiationWait = 0f;
                    Session.EndNegotiation();
                    _meetingSuccess = PredictedMeetingOutcome();
                    return false;
                }
            }
            else
            {
                _negotiationWait = 0f;
            }

            return true;
        }

        void DrawCharacterMessage(Club club)
        {
            if (club == null || _crowd == null || !_miniEvents.Active || _miniEvents.Spotlight) return;
            Vector2 head;
            if (!_crowd.TryHeadPoint(_miniEvents.SpeakerId, out head)) return;
            // 版 1.67：提案などの吹き出しにカメラが寄って、話している人が画面の外に出たら、吹き出しは出さない。
            // 出すと画面の端に寄せて描くため、キャラから離れた場所に浮いてしまう。話はそのまま進み、カメラが戻れば見える。
            var chromeHead = WorldToChrome(head);
            float edge = HorizontalEdgeInset;
            if (chromeHead.x < -edge || chromeHead.x > ReferenceWidth + edge || chromeHead.y < 0f || chromeHead.y > ReferenceHeight) return;
            _miniEvents.Draw(
                chromeHead,
                _font,
                AvatarLibrary.UniformColor(club.EmblemIndex),
                AvatarLibrary.NumberColor(club.EmblemIndex));
        }

        /// <summary>上下が隠れているとき、基準座標で上下それぞれ何 px 分か。</summary>
        internal static float VerticalInset
        {
            get
            {
                if (Screen.width <= 0) return 0f;
                float scale = WorldScale;
                float visible = Screen.height / scale;
                return Mathf.Max(0f, (ReferenceHeight - visible) * 0.5f);
            }
        }

        static bool _pinChrome = true;

        void UseUiScreen()
        {
            _pinChrome = false;
            GUI.matrix = UiFitMatrix();
        }

        void UseMainWorld()
        {
            _pinChrome = true;
            GUI.matrix = MainViewMatrix();
        }

        void UseMainChrome()
        {
            _pinChrome = false;
            GUI.matrix = UiFitMatrix();
        }

        /// <summary>
        /// 背景を画面の左右端へ合わせたとき、UI の中央寄せとの差。16:9 ちょうどでは 0。
        /// </summary>
        internal static float VerticalEdgeInset
        {
            get
            {
                if (Screen.width <= 0 || Screen.height <= 0) return 0f;
                float uiScale = Mathf.Min(Screen.width / (float)ReferenceWidth, Screen.height / (float)ReferenceHeight);
                if (uiScale <= 0f) return 0f;
                float oy = (Screen.height - ReferenceHeight * uiScale) * 0.5f;
                return Mathf.Max(0f, oy / uiScale);
            }
        }

        internal static float HorizontalEdgeInset
        {
            get
            {
                if (Screen.width <= 0 || Screen.height <= 0) return 0f;
                float uiScale = Mathf.Min(Screen.width / (float)ReferenceWidth, Screen.height / (float)ReferenceHeight);
                if (uiScale <= 0f) return 0f;
                float ox = (Screen.width - ReferenceWidth * uiScale) * 0.5f;
                return Mathf.Max(0f, ox / uiScale);
            }
        }

        static Rect ShiftLeft(Rect rect)
        {
            float inset = HorizontalEdgeInset;
            return inset <= 0f ? rect : new Rect(rect.x - inset, rect.y, rect.width, rect.height);
        }

        static Rect ShiftRight(Rect rect)
        {
            float inset = HorizontalEdgeInset;
            return inset <= 0f ? rect : new Rect(rect.x + inset, rect.y, rect.width, rect.height);
        }

        /// <summary>
        /// 上端に寄せる。地面の上（_pinChrome）では隠れた分だけ下げ、
        /// UI ではタブレットなど縦長の画面で空いた分だけ上げて、画面の上端に付ける。
        /// </summary>
        internal static Rect PinTop(Rect rect)
        {
            if (_pinChrome)
            {
                float hidden = VerticalInset;
                return hidden <= 0f ? rect : new Rect(rect.x, rect.y + hidden, rect.width, rect.height);
            }

            float spare = VerticalEdgeInset;
            return spare <= 0f ? rect : new Rect(rect.x, rect.y - spare, rect.width, rect.height);
        }

        /// <summary>下端に寄せる。考え方は <see cref="PinTop"/> と同じ。</summary>
        internal static Rect PinBottom(Rect rect)
        {
            if (_pinChrome)
            {
                float hidden = VerticalInset;
                return hidden <= 0f ? rect : new Rect(rect.x, rect.y - hidden, rect.width, rect.height);
            }

            float spare = VerticalEdgeInset;
            return spare <= 0f ? rect : new Rect(rect.x, rect.y + spare, rect.width, rect.height);
        }

        static Rect KeepOnScreen(Rect rect)
        {
            if (!_pinChrome) return rect;
            float top = VerticalInset;
            float bottom = ReferenceHeight - top;
            if (rect.y >= top && rect.yMax <= bottom) return rect;
            float y = rect.y;
            if (rect.yMax > bottom) y -= rect.yMax - bottom;
            if (y < top) y = top;
            return new Rect(rect.x, y, rect.width, rect.height);
        }

        void DrawEmblem(Club club)
        {
            if (club == null) return;
            var texture = _clubSelect.EmblemTexture(club.EmblemIndex - 1);
            if (texture == null) return;
            GUI.DrawTexture(EmblemRect, texture, ScaleMode.StretchToFill, true);
        }

        void DrawInfoPlates(Club club)
        {
            DrawDatePlate();
            DrawHolidayTagIfNeeded();
            DrawRatingPlate(club);
            DrawFundsPlate(club);
            DrawSalaryPlate(club);
        }

        void DrawHolidayTagIfNeeded()
        {
            if (Session == null || !Session.ShowsHolidayBoard(Session.Time.CurrentDate)) return;
            if (_dialogs.IsOpen || (_crowd != null && _crowd.SelectedId != null)) return;
            var tagRect = HolidayTagRect(DatePlateRect);
            if (!string.IsNullOrEmpty(Session.SeasonNotice) && tagRect.Overlaps(SeasonNoticeRect)) return;
            var growthOrigin = GrowthLogOrigin;
            if (tagRect.Overlaps(new Rect(growthOrigin.x, growthOrigin.y, 405f, 368f))) return;
            DrawHolidayTag(tagRect);
        }

        void DrawDatePlate()
        {
            var date = Session.Time.CurrentDate;
            bool winterBreak = WinterBreak.Contains(Session.CurrentSeasonStart, date);
            string heading = winterBreak ? "ウィンターブレイク" : ClubYear(date) + "年目";
            heading += "  LV" + Session.LeagueLevel;
            DrawInfoCard(DatePlateRect, heading, GameSession.FormatCalendarDate(date));
        }

        void DrawRatingPlate(Club club)
        {
            int count = SquadSize(club);
            string label = "総合力  " + count.ToString(CultureInfo.InvariantCulture) + " / " + ClubMath.SquadLimit.ToString(CultureInfo.InvariantCulture) + "人";
            DrawInfoCard(RatingPlateRect, label, ClubDialogView.FormatRating(club));
        }

        void DrawFundsPlate(Club club)
        {
            DrawInfoCard(FundsPlateRect, "資金", MoneyText.Format(club.Coins));
        }

        void DrawSalaryPlate(Club club)
        {
            var payroll = _holdPayroll ? _payrollBeforeGrowth : ClubMath.RenewalAnnual(club);
            DrawInfoCard(SalaryPlateRect, "総年俸", MoneyText.Format(payroll));
        }

        static int SquadSize(Club club)
        {
            if (club == null || club.Squad == null) return 0;
            int count = 0;
            for (int i = 0; i < club.Squad.Count; i++)
            {
                if (club.Squad[i] != null) count++;
            }

            return count;
        }

        void DrawInfoFrame(Rect rect)
        {
            if (_infoFrame == null) return;
            GUI.DrawTexture(rect, _infoFrame, ScaleMode.StretchToFill, true);
        }

        void DrawInfoFrameText(Rect plate, string label, string value)
        {
            const float labelHeight = 30f;
            const float valueHeight = 38f;
            const float pad = 24f;
            float y = plate.y + (plate.height - labelHeight - valueHeight) * 0.5f;
            var labelRect = new Rect(plate.x + pad, y, plate.width - pad * 2f, labelHeight);
            var valueRect = new Rect(plate.x + pad, y + labelHeight, plate.width - pad * 2f, valueHeight);
            GUI.Label(labelRect, label, _plateLabelStyle);
            GUI.Label(valueRect, value, _plateValueStyle);
        }

        void DrawSeasonNotice()
        {
            if (Session == null || string.IsNullOrEmpty(Session.SeasonNotice) || _noticeStyle == null) return;
            var rect = SeasonNoticeRect;
            GUI.color = new Color(0.05f, 0.16f, 0.10f, 0.94f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(rect, Session.SeasonNotice, _noticeStyle);
        }

        void DrawMenuButton()
        {
            var mouse = MouseInReference();
            bool over = InCircle(MenuButtonRect, mouse);
            var rim = Expand(MenuButtonRect, 8f);
            GUI.color = new Color(0.22f, 0.16f, 0.05f, 1f);
            GUI.DrawTexture(rim, _circleTex);
            GUI.color = over
                ? new Color(1f, 0.92f, 0.28f, 1f)
                : new Color(1f, 0.84f, 0.1f, 1f);
            GUI.DrawTexture(MenuButtonRect, _circleTex);
            GUI.color = Color.white;
            GUI.Label(MenuButtonRect, "MENU", _dayButtonStyle);

            var click = Event.current;
            if (over && click.type == EventType.MouseUp && click.button == 0)
            {
                if (_dialogs.Current == ClubDialogView.Kind.Menu)
                    _dialogs.Close();
                else
                    OpenPlace(ClubDialogView.Kind.Menu);
                click.Use();
            }
        }

        void DrawDayControl()
        {
            if (_dayElapsed >= 0f)
                DrawDayGauge(MainGaugeRect, Mathf.Clamp01(_dayElapsed / PaceSeconds()));
            else if (_matchDayWait >= 0f)
                DrawDayGauge(MainGaugeRect, Mathf.Clamp01(_matchDayWait / PaceSeconds()));

            var fixture = PlayerFixtureToday();
            if (fixture != null && fixture.Result == null)
                DrawGameDayButton(fixture);
            else
                DrawNextDayButton(MainDayButtonRect);

            if (_dialogs.IsOpen || _autoPlay || AdvPreviewOpen) return;

            var click = Event.current;
            if (HitsMainDayButton(MouseInReference()) && click.type == EventType.MouseUp && click.button == 0)
            {
                BeginDayAdvance();
                click.Use();
            }
        }

        /// <summary>試合の日の日送り。黄色の丸い札に、相手のエンブレムと「試合開始」「GAME DAY」（版 1.65）。</summary>
        void DrawGameDayButton(Fixture fixture)
        {
            var club = Session.PlayerClub;
            var opponent = fixture.Home == club ? fixture.Away : fixture.Home;
            Texture2D emblem = opponent != null ? _clubSelect.EmblemTexture(opponent.EmblemIndex - 1) : null;
            float aspect = emblem != null && emblem.height > 0 ? emblem.width / (float)emblem.height : 1f;
            DrawDayPill(MainDayButtonRect, emblem, aspect, "試合開始", "GAME DAY", _autoPlay);
        }

        Fixture PlayerFixtureToday()
        {
            if (Session == null) return null;
            var date = Session.Time.CurrentDate.Date;
            if (_playerFixtureCached && _playerFixtureDate == date)
                return _playerFixture;

            _playerFixtureDate = date;
            _playerFixtureCached = true;
            _playerFixture = Session.PlayerFixtureOnCurrentDate();
            return _playerFixture;
        }

        void DrawDayGauge(float progress)
        {
            DrawDayGauge(DayBarRect, progress);
        }

        void DrawDayGauge(Rect rect, float progress)
        {
            if (_dayGaugeTrack != null)
                GUI.DrawTexture(rect, _dayGaugeTrack, ScaleMode.StretchToFill, true);
            float scale = rect.width / 599f;
            float origin = 51f * scale;
            float shown = origin + 498f * scale * Mathf.Clamp01(progress);
            if (_dayGaugeFill != null && shown > origin)
            {
                GUI.BeginGroup(new Rect(rect.x, rect.y, shown, rect.height));
                GUI.DrawTexture(new Rect(0f, 0f, rect.width, rect.height), _dayGaugeFill, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
            }

            if (_dayGaugeFrame != null)
                GUI.DrawTexture(rect, _dayGaugeFrame, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }

        static bool HitsInfoPlate(Vector2 mouse)
        {
            return DatePlateRect.Contains(mouse) || RatingPlateRect.Contains(mouse) || FundsPlateRect.Contains(mouse) || SalaryPlateRect.Contains(mouse);
        }

        static bool HitsDayButton(Vector2 mouse)
        {
            return InCapsule(DayButtonRect, mouse);
        }

        static bool HitsMainDayButton(Vector2 mouse)
        {
            return InCapsule(MainDayButtonRect, mouse);
        }

        static bool HitsMainAutoButton(Vector2 mouse)
        {
            return InCapsule(MainAutoRect, mouse);
        }

        static bool HitsMainFullAutoButton(Vector2 mouse)
        {
            return ShowFullAuto && InCapsule(FullAutoRect(MainFullAutoAnchor), mouse);
        }

        // デバッグビルドだけ。左下の「フル」の右に「デバッグ」ボタンを 1 つ置き、上にメニューを開く。
        static Rect DebugMenuRect
        {
            get
            {
                return DebugButtonRect;
            }
        }

        bool HitsDebugMenu(Vector2 mouse)
        {
            return ShowFullAuto && _debugMenu.Hits(DebugMenuRect, mouse);
        }

        /// <summary>デバッグメニューの項目。増やすときはここに Add する。</summary>
        void SetupDebugMenu()
        {
            var signing = new Color(0.25f, 0.45f, 0.72f, 1f);
            var transfer = new Color(0.72f, 0.42f, 0.22f, 1f);
            var sponsor = new Color(0.22f, 0.58f, 0.40f, 1f);

            _debugMenu.Add("補強・移籍", "補強交渉（仮選手）", signing, DebugOpenSigning);
            _debugMenu.Add("補強・移籍", "移籍オファー（所属選手）", transfer, DebugOpenTransfer);
            _debugMenu.Add("スポンサー", "スポンサー契約", sponsor, DebugOpenSponsorOffer);
            var skill = new Color(0.79f, 0.55f, 0.12f, 1f);
            _debugMenu.Add("スキル", "コーチの特訓の提案", skill, DebugOpenTraining);
            _debugMenu.Add("スキル", "潜在スキルの目覚め", skill, () => Session != null && Session.DebugAwakenOne());

            // 季節のイベントは Seasons.csv に並んでいる分だけ出す（行を足せばメニューにも増える）。パーティは版 1.88 で廃止。
            var seasonal = new Color(0.70f, 0.30f, 0.42f, 1f);
            var seasons = SoccerClub.Data.SeasonalCatalog.All;
            for (int i = 0; i < seasons.Count; i++)
            {
                string id = seasons[i].Id;
                _debugMenu.Add("季節", seasons[i].Title, seasonal, () => DebugOpenSeasonal(id));
            }

            // 3D メイン画面：ふだんのメイン画面の 3D 切替・施設レベル・出入り記録・10 分負荷測定。
            var main3d = new Color(0.18f, 0.56f, 0.54f, 1f);
            _debugMenu.Add("3Dメイン画面", "メイン画面 2D⇔3D を切替", main3d, ToggleMainView3D);
            _debugMenu.Add("3Dメイン画面", "3D：施設のレベルを切替（1→10→25→81→1）", main3d, DebugCycleFacilityLevels);
            _debugMenu.Add("3Dメイン画面", "3Dキャラの出入りの記録を表示", main3d, () => Main3DHook.RunSite(18));
            _debugMenu.Add("3Dメイン画面", "10分の負荷を測る（開始／中止）", main3d, DebugToggleBench10Min);
            _debugMenu.Add("3Dメイン画面", "島の季節を切替（日付→春→夏→秋→冬）", main3d, DebugCycleIslandSeason);
            _debugMenu.Add("3Dメイン画面", "昼／夕方を切替（日付→昼→夕方）", main3d, DebugCycleTimeOfDay);

            // 3D キャラの負荷テスト：メイン画面に 3D キャラを歩かせて FPS を出す（Main3DLoadTest）。
            var load3d = new Color(0.20f, 0.48f, 0.58f, 1f);
            _debugMenu.Add("3D負荷テスト", "3D敷地 Lv1＋45体", load3d, () => DebugStartLoad3DSite(1));
            _debugMenu.Add("3D負荷テスト", "3D敷地 Lv2＋45体", load3d, () => DebugStartLoad3DSite(2));
            _debugMenu.Add("3D負荷テスト", "3D敷地 Lv3＋45体", load3d, () => DebugStartLoad3DSite(3));
            _debugMenu.Add("3D負荷テスト", "3D敷地 見た目を切替（ハイブリッド→トゥーン→標準）", load3d, () => Main3DHook.RunSite(14));
            _debugMenu.Add("3D負荷テスト", "3Dキャラのクラブ色を切替", load3d, () => Main3DHook.RunSite(15));
            _debugMenu.Add("3D負荷テスト", "3D敷地を広げる（×1 / ×1.5 / ×2）", load3d, () => Main3DHook.RunSite(16));
            _debugMenu.Add("3D負荷テスト", "3D飾りのダミー（0 / 10 / 20 / 40個）", load3d, () => Main3DHook.RunSite(17));
            _debugMenu.Add("3D負荷テスト", "3D敷地 カメラの距離を切替", load3d, () => Main3DHook.RunSite(10));
            _debugMenu.Add("3D負荷テスト", "3D負荷テストを終える", load3d, () => Main3DHook.Run(-1));

            // 劇（3D）：会話イベント用の細かい 2 頭身キャラの確認と劇の再生。
            var adv3d = new Color(0.56f, 0.34f, 0.68f, 1f);
            _debugMenu.Add("劇（3D）", "劇のキャラを表示（開始／終了）", adv3d, DebugToggleAdvPreview);
            _debugMenu.Add("劇（3D）", "劇を再生", adv3d, DebugOpenTheater);
            _debugMenu.Add("劇（3D）", "優勝の場面（リーグ）", adv3d, () => DebugPlayAward(ClubTitle.League));
            _debugMenu.Add("劇（3D）", "優勝の場面（カップ）", adv3d, () => DebugPlayAward(ClubTitle.Cup));

            // 試合（3D）：ピッチ・観客席の見た目と重さの確認。
            var match3d = new Color(0.24f, 0.55f, 0.32f, 1f);
            _debugMenu.Add("試合（3D）", "ピッチを表示", match3d, DebugToggleMatchPitch);
        }

        bool DebugToggleAdvPreview()
        {
            if (!Debug.isDebugBuild || Main3DHook.ToggleAdvPreview == null) return false;
            bool opened = Main3DHook.ToggleAdvPreview();
            _status = opened ? "劇（3D）のキャラ確認を開きました。" : "劇（3D）のキャラ確認を閉じました。";
            return true;
        }

        bool DebugCycleIslandSeason()
        {
            if (!Debug.isDebugBuild || Main3DHook.CycleIslandSeason == null) return false;
            string label = Main3DHook.CycleIslandSeason();
            _status = "島の季節：" + label;
            return true;
        }

        bool DebugCycleTimeOfDay()
        {
            if (!Debug.isDebugBuild || Main3DHook.CycleTimeOfDay == null) return false;
            string label = Main3DHook.CycleTimeOfDay();
            _status = "3D時間帯：" + label;
            return true;
        }

        bool DebugToggleMatchPitch()
        {
            if (!Debug.isDebugBuild || Main3DHook.ToggleMatchPitch == null) return false;
            bool opened = Main3DHook.ToggleMatchPitch();
            _status = opened ? "試合（3D）のピッチを開きました。" : "試合（3D）のピッチを閉じました。";
            return true;
        }

        bool DebugOpenTheater()
        {
            if (!Debug.isDebugBuild || Main3DHook.OpenTheaterList == null) return false;
            bool opened = Main3DHook.OpenTheaterList();
            _status = opened ? "劇（3D）の台本一覧を開きました。" : "劇（3D）を閉じました。";
            return true;
        }

        bool ToggleMainView3D()
        {
            return SetMainView3D(!Main3DHook.UseMain3D);
        }

        bool SetMainView3D(bool next3d)
        {
            if (Session == null) return false;
            if (next3d && Main3DHook.CreateCrowd == null) return false;
            if (Main3DHook.UseMain3D == next3d) return true;
            PlayerPrefs.SetInt(MainView3DPrefKey, next3d ? 1 : 0);
            PlayerPrefs.Save();
            ClearBubbleFocus();
            ResetViewCamera();
            _crowd = CreateMainCrowd();
            _crowd.Load();
            _companionRefresh = 0f;
            TickCrowd(0f);
            _status = next3d ? "メイン画面を 3D に切り替えました。" : "メイン画面を 2D に戻しました。";
            return true;
        }

        bool DebugToggleBench10Min()
        {
            if (!Debug.isDebugBuild || Main3DHook.ToggleBench10Min == null) return false;
            bool running = Main3DHook.IsBench10MinRunning != null && Main3DHook.IsBench10MinRunning();
            if (!running && !Main3DHook.UseMain3D)
            {
                _status = "3Dメイン画面に切り替えてから測定を開始してください。";
                return false;
            }
            bool started = Main3DHook.ToggleBench10Min();
            _status = started ? "10分の負荷測定を開始しました。" : "10分の負荷測定を中止しました。";
            return true;
        }

        static readonly int[] DebugFacilityLevels = { 1, 10, 25, 81 };

        bool DebugCycleFacilityLevels()
        {
            if (!Debug.isDebugBuild || Session == null || Session.PlayerClub == null) return false;
            var f = Session.PlayerClub.Facilities;
            int cur = f.Stadium.Level;
            int next = DebugFacilityLevels[0];
            for (int i = 0; i < DebugFacilityLevels.Length; i++)
            {
                if (cur < DebugFacilityLevels[i]) { next = DebugFacilityLevels[i]; break; }
            }
            f.Stadium.Level = next;
            f.TrainingGround.Level = next;
            f.TrainingFacility.Level = next;
            f.Clubhouse.Level = next;
            if (Main3DHook.UseMain3D)
                Main3DHook.SyncMainFacilities?.Invoke(Session.PlayerClub);
            int stStage = next >= 81 ? 3 : next >= 21 ? 2 : 1;
            int grStage = next >= 25 ? 3 : next >= 10 ? 2 : 1;
            _status = "3D施設Lvを " + next + " に切替（スタジアム段階" + stStage + " / 他3施設段階" + grStage + "）";
            return true;
        }

        bool DebugStartLoad3DSite(int level)
        {
            if (Main3DHook.UseMain3D && Session != null)
            {
                Main3DHook.UseMain3D = false;
                Main3DHook.CloseMain3D?.Invoke();
                _crowd = new GroundCrowd();
                _crowd.Load();
                _companionRefresh = 0f;
                TickCrowd(0f);
            }
            return Main3DHook.Run(45) && Main3DHook.RunSite(level);
        }

        bool DebugMenuUsable => _phase == DayPhase.Idle && _dayElapsed < 0f && !_dialogs.IsOpen;

        void DrawDebugMenu()
        {
            if (!ShowFullAuto) return;
            var picked = _debugMenu.Draw(DebugMenuRect, MouseInReference(), DebugMenuUsable, "日送り中・イベント中は使えません", _font);
            // メニューを開いたら施設ダイアログは閉じる（重なって押せなくなるのを防ぐ）。
            if (_debugMenu.IsOpen && _dialogs.IsOpen) _dialogs.Close();
            if (picked == null || Session == null) return;
            if (!picked.Run())
                _status = "デバッグ: 「" + picked.Label + "」は今は開けません。";
        }

        bool DebugOpenSigning()
        {
            if (!Session.DebugBeginSigning()) return false;
            if (_crowd != null) _crowd.ClearSelection();
            OpenStoryPhase();
            return true;
        }

        bool DebugOpenTransfer()
        {
            if (!Session.DebugBeginTransfer()) return false;
            if (_crowd != null) _crowd.ClearSelection();
            OpenStoryPhase();
            return true;
        }

        bool DebugOpenSeasonal(string seasonId)
        {
            if (!Session.DebugOpenSeasonal(seasonId)) return false;
            if (_crowd != null) _crowd.ClearSelection();
            OpenStoryPhase();
            return true;
        }

        bool DebugOpenTraining()
        {
            if (!Session.DebugCreateTrainingProposal()) return false;
            if (_crowd != null) _crowd.ClearSelection();
            _trainingOpen = true;
            return true;
        }

        bool DebugOpenSponsorOffer()
        {
            if (!Session.DebugCreateSponsorOffer()) return false;
            if (_crowd != null) _crowd.ClearSelection();
            OpenSponsorOffer();
            return true;
        }

        static Rect AutoButtonRect()
        {
            float sx = DayButtonRect.width / GameDayDesignWidth;
            float sy = DayButtonRect.height / GameDayDesignHeight;
            float width = AutoDesignWidth * sx;
            float height = AutoDesignHeight * sy;
            return new Rect(
                DayButtonRect.x - (AutoDesignGap + AutoDesignWidth) * sx,
                DayButtonRect.yMax - height,
                width,
                height);
        }

        void DrawAutoButton()
        {
            DrawAutoButton(AutoButtonRect());
        }

        /// <summary>版 1.65 から黄色の丸い札（左にボールとカレンダーのイラスト）。AUTO 中は暗くする。</summary>
        void DrawNextDayButton(Rect rect)
        {
            EnsureChromeStyles();
            DrawDayPill(rect, _nextDayIcon, 1f, "1日進める", "NEXT DAY", _autoPlay);
        }

        void DrawAutoButton(Rect rect)
        {
            var texture = _autoPlay ? _autoOn : _autoOff;
            if (texture != null)
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);

            var click = Event.current;
            if (InCapsule(rect, MouseInReference()) && click.type == EventType.MouseUp && click.button == 0)
            {
                _autoPlay = !_autoPlay;
                if (!_autoPlay)
                {
                    _fullAuto = false;
                    _matchDayWait = -1f;
                }
                click.Use();
            }
        }

        static bool ShowFullAuto => Debug.isDebugBuild;

        /// <summary>「フル」ボタンの位置。AUTO の横だと邪魔なので、どの画面でも左下に固定する（引数は互換のため残す）。</summary>
        static Rect FullAutoRect(Rect autoRect)
        {
            return DebugFullAutoRect;
        }

        void DrawFullAutoButton(Rect autoRect)
        {
            if (!ShowFullAuto) return;
            var rect = FullAutoRect(autoRect);
            var previous = GUI.color;
            GUI.color = _fullAuto
                ? new Color(0.25f, 0.72f, 0.38f, 1f)
                : new Color(0.35f, 0.38f, 0.36f, 1f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
            if (_dayButtonStyle != null)
                GUI.Label(rect, "フル", _dayButtonStyle);

            var click = Event.current;
            if (click != null && InCapsule(rect, MouseInReference()) && click.type == EventType.MouseUp && click.button == 0)
            {
                _fullAuto = !_fullAuto;
                if (_fullAuto)
                {
                    _autoPlay = true;
                    _matchDayWait = -1f;
                    _dialogs.Close();
                }

                click.Use();
            }
        }

        void DrawLineupChrome()
        {
            float progress = Mathf.Clamp01(_openingTime / MatchScreenView.OpeningLength);
            DrawDayGauge(LineupGaugeRect, progress);
            DrawAutoButton(LineupAutoRect);
            DrawFullAutoButton(LineupAutoRect);
            // 版 2.02：「キックオフ」はスタメンの場面だけ出す（AUTO 中も押せる）。押すと注目選手・入場・キックオフへ進む。
            // 版 2.11：自クラブのスタメンでは「相手のスタメン」（押すと相手のスタメンへ）、相手のスタメンでは「キックオフ」。
            int lineupIndex = MatchScreenView.OpeningLineupIndex(_openingTime);
            bool kickoff = lineupIndex >= 0;
            if (kickoff)
                DrawDayPill(LineupDayButtonRect, null, 1f, MatchScreenView.OpeningButtonLabel(lineupIndex), null, false);

            var click = Event.current;
            if (click.type != EventType.MouseUp || click.button != 0) return;
            if (kickoff && InCapsule(LineupDayButtonRect, MouseInReference()))
            {
                _openingReleases = Mathf.Max(_openingReleases, lineupIndex + 1);
                _openingTime = Mathf.Max(_openingTime, MatchScreenView.OpeningReleaseAt(lineupIndex));
                click.Use();
                return;
            }

            // そのほかの場所をタップしたら、スタメンの前ならスタメンへ、スタメンのあとなら試合へ飛ばす。
            float target = MatchScreenView.OpeningSkipTarget(_openingTime);
            if (target < 0f) return;
            _openingTime = Mathf.Max(_openingTime, target);
            if (_openingTime >= MatchScreenView.OpeningLength) ConfirmLineup();
            click.Use();
        }

        /// <summary>対戦カードの下の帯の文字：「リーグ 第12節　12/05　ホームゲーム」。</summary>
        string OpeningInfo(Fixture fixture, Club club)
        {
            if (fixture == null) return "";
            return ClubDialogView.CompetitionLabel(Session, fixture, club) + "　"
                   + fixture.Date.ToString("MM/dd", System.Globalization.CultureInfo.InvariantCulture) + "　"
                   + (fixture.Home == club ? "ホームゲーム" : "アウェイゲーム");
        }

        static bool HitsAutoButton(Vector2 mouse)
        {
            return InCapsule(AutoButtonRect(), mouse);
        }

        bool HitsDayGauge(Vector2 mouse)
        {
            return _dayElapsed >= 0f && InCapsule(DayBarRect, mouse);
        }

        bool HitsMainDayGauge(Vector2 mouse)
        {
            return _dayElapsed >= 0f && InCapsule(MainGaugeRect, mouse);
        }

        static bool InCircle(Rect rect, Vector2 point)
        {
            var delta = point - rect.center;
            float radius = rect.width * 0.5f;
            return delta.sqrMagnitude <= radius * radius;
        }

        static bool InCapsule(Rect rect, Vector2 point)
        {
            float radius = rect.height * 0.5f;
            float dx = Mathf.Max(Mathf.Abs(point.x - rect.center.x) - (rect.width * 0.5f - radius), 0f);
            float dy = point.y - rect.center.y;
            return dx * dx + dy * dy <= radius * radius;
        }

        static Rect Expand(Rect rect, float amount)
        {
            return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
        }

        void BeginDayAdvance()
        {
            if (Session == null || Session.GameOver || _phase != DayPhase.Idle || _dayElapsed >= 0f) return;
            // 関係イベントの再生中や劇キャラ確認中は、朝のイベントやスタメン紹介を開かない（終わってから日を進める）。
            if (_miniEvents.HoldsDay || AdvPreviewOpen) return;
            if (Session.CurrentStory != null || Session.TryOpenMorningEvent())
            {
                OpenStoryPhase();
                return;
            }

            if (_fullAuto)
            {
                var spent = Session.SpendFullAuto();
                if (!string.IsNullOrEmpty(spent))
                    Debug.Log("SoccerClub full auto: " + spent);
                // フルオートでは営業部の吹き出しを出さないので、スポンサーはその場で結ぶ。
                if (Session.HasSponsorOffer) Session.AcceptSponsorOffer();
                // 版 1.82：コーチの特訓も候補の先頭で受け、目覚めの画面は出さない。
                Session.AutoAcceptTraining();
                while (Session.PendingAwakening != null) Session.DismissAwakening();
                while (Session.PendingLearnedSkill != null) Session.DismissLearnedSkill();
            }

            var today = PlayerFixtureToday();
            if (today != null && today.Result == null)
            {
                if (_autoPlay && !_fullAuto)
                {
                    _matchDayWait = 0f;
                    return;
                }
                // 版 2.09：中継のオープニングの前に、ロッカールームで作戦を決める。
                OpenLockerRoom();
                return;
            }

            StartDayAdvance();
        }

        // ---- 版 2.09：試合前のロッカールーム（MatchScreenView.Locker.cs）。

        LockerTalk _locker;
        int[] _lockerSequence;
        int _lockerIndex;
        float _lockerTime;
        PlayingStyle? _lockerChoice;

        int LockerStep => _lockerSequence != null && _lockerIndex < _lockerSequence.Length ? _lockerSequence[_lockerIndex] : MatchScreenView.LockerTeam;

        void OpenLockerRoom()
        {
            _matchDayWait = -1f;
            var fixture = PlayerFixtureToday();
            var club = Session.PlayerClub;
            var opponent = fixture == null ? null : fixture.Home == club ? fixture.Away : fixture.Home;
            var own = new ManagerLineupAi().BuildSheet(club);
            var other = opponent != null ? new ManagerLineupAi().BuildSheet(opponent) : null;
            _locker = LockerTalk.Build(Session, fixture, club, own, other);
            // 版 2.10：作戦はプレイヤーが選ばず、監督が得意戦術で決める。
            _lockerChoice = _locker.Recommended;
            Session.SetTodayTactic(_locker.Recommended);
            // フルオートでは見せない。
            if (_fullAuto)
            {
                OpenLineup();
                return;
            }

            _phase = DayPhase.LockerRoom;
            _dayElapsed = -1f;
            _lockerSequence = MatchScreenView.LockerSequence(_autoPlay);
            _lockerIndex = 0;
            _lockerTime = 0f;
            _status = "ロッカールーム";
        }

        void UpdateLockerRoom()
        {
            if (_locker == null)
            {
                OpenLineup();
                return;
            }

            _lockerTime += Mathf.Min(UnityEngine.Time.deltaTime, 0.05f);
            int step = LockerStep;
            if (_fullAuto)
            {
                if (!_lockerChoice.HasValue) ChooseTactic(_locker.Recommended);
                FinishLockerRoom();
                return;
            }

            if (!_autoPlay) return;
            string text = _locker.Line(step, _lockerChoice);
            if (step == MatchScreenView.LockerAsk && !_lockerChoice.HasValue)
            {
                if (_lockerTime >= MatchScreenView.LockerTyped(text) + MatchScreenView.LockerAutoPick)
                    ChooseTactic(_locker.Recommended);
                return;
            }

            if (_lockerTime >= MatchScreenView.LockerLineLength(text))
                NextLockerLine();
        }

        void ChooseTactic(PlayingStyle style)
        {
            _lockerChoice = style;
            Session.SetTodayTactic(style);
            NextLockerLine();
        }

        void NextLockerLine()
        {
            _lockerIndex++;
            _lockerTime = 0f;
            // AUTO を切り替えたら、残りの台詞の順もそれに合わせる（今の台詞の次から）。
            var sequence = MatchScreenView.LockerSequence(_autoPlay);
            if (sequence != _lockerSequence && _lockerIndex > 0)
            {
                int last = _lockerSequence[Mathf.Min(_lockerIndex - 1, _lockerSequence.Length - 1)];
                int next = 0;
                while (next < sequence.Length && sequence[next] <= last) next++;
                _lockerSequence = sequence;
                _lockerIndex = next;
            }

            if (_lockerIndex >= _lockerSequence.Length) FinishLockerRoom();
        }

        void FinishLockerRoom()
        {
            if (!_lockerChoice.HasValue && _locker != null) Session.SetTodayTactic(_locker.Recommended);
            _locker = null;
            OpenLineup();
        }

        void DrawLockerRoom(Club club)
        {
            int step = LockerStep;
            var fixture = PlayerFixtureToday();
            MatchScreenView.Prepare3D(fixture);
            _matchScreenView.DrawLocker(_locker, step, _lockerTime, _lockerChoice, _autoPlay, OpeningInfo(fixture, club), MouseInReference(), _font);
            DrawAutoButton(LineupAutoRect);
            DrawFullAutoButton(LineupAutoRect);
            if (_locker == null || _phase != DayPhase.LockerRoom) return;

            var click = Event.current;
            if (click.type != EventType.MouseUp || click.button != 0) return;
            var mouse = MouseInReference();
            if (MatchScreenView.LockerOptionsReady(_locker, step, _lockerTime, _lockerChoice))
            {
                for (int i = 0; i < _locker.Options.Length; i++)
                {
                    if (!MatchScreenView.LockerOptionRect(i).Contains(mouse)) continue;
                    click.Use();
                    ChooseTactic(_locker.Options[i]);
                    return;
                }

                // 作戦を選ぶまでは、ほかの場所をタップしても進めない。
                click.Use();
                return;
            }

            // 打っている途中なら全部出し、出しきっていれば次の台詞へ。作戦の札が出る前のタップは札を出すだけ。
            click.Use();
            string text = _locker.Line(step, _lockerChoice);
            float typed = MatchScreenView.LockerTyped(text);
            if (_lockerTime < typed)
                _lockerTime = typed;
            else if (step == MatchScreenView.LockerAsk && !_lockerChoice.HasValue)
                _lockerTime = typed + 0.45f;
            else
                NextLockerLine();
        }

        void OpenLineup()
        {
            _phase = DayPhase.Lineup;
            _dayElapsed = _autoPlay ? 0f : -1f;
            _growthCursor = 0f;
            _matchScreen = false;
            ResetViewCamera();
            _lineupSheet = new ManagerLineupAi().BuildSheet(Session.PlayerClub);
            var fixture = PlayerFixtureToday();
            var opponent = fixture == null ? null : fixture.Home == Session.PlayerClub ? fixture.Away : fixture.Home;
            _opponentSheet = opponent != null ? new ManagerLineupAi().BuildSheet(opponent) : null;
            _openingTime = 0f;
            _openingReleases = 0;
            _status = "試合前の中継";
        }

        void ConfirmLineup()
        {
            if (_phase != DayPhase.Lineup) return;
            _lineupSheet = null;
            _phase = DayPhase.Idle;
            _dayElapsed = -1f;
            StartDayAdvance();
        }

        void StartDayAdvance()
        {
            if (Session == null || Session.GameOver || _phase != DayPhase.Idle || _dayElapsed >= 0f) return;
            _matchDayWait = -1f;
            Session.ClearSeasonNotice();
            // 版 2.03：ゴールのリプレイはフルオートでは見せない。試合の長さに効くので、日を進める頭でだけ決める。
            MatchScreenView.ReplayEnabled = !_fullAuto;
            // 試合を 3D で見せるか（表示の設定）。これも試合の長さに効くので、頭でだけ決める。
            MatchScreenView.Use3D = MatchScreenView.Wants3D();
            _payrollBeforeGrowth = ClubMath.RenewalAnnual(Session.PlayerClub);
            _holdPayroll = true;
            _dayElapsed = 0f;
            _growthCursor = 0f;
            _phase = DayPhase.Advancing;
            Session.RollDailyGrowth();
            Session.CopyDailyDeltas(_dayDeltas);
            _liveFixture = Session.ResolveTodayMatches();
            // 版 2.04：試合画面の下の他会場の途中経過に、同じ日のほかの試合を渡す。
            _matchScreenView.SetTickerFixtures(_liveFixture != null ? Session.Calendar.FixturesOn(Session.Time.CurrentDate) : null, _liveFixture);
            _matchScreen = _liveFixture != null && _liveFixture.Result != null;
            // 自クラブの試合を挟んだら、メイン画面のログは空から始める。
            if (_matchScreen) _growthLog.Clear();
            if (_matchScreen) ResetViewCamera();
            if (_crowd != null) _crowd.SetGrowthDeltas(_dayDeltas, AdvanceSeconds());
            QueueGrowthLog();
            _status = _matchScreen ? "試合が行われています。" : "1日を進めています。";
        }

        void BeginStats()
        {
            _phase = DayPhase.Stats;
            _matchScreen = false;
            _matchScreenView.ResetStatsScroll();
            _dialogs.ResetPostMatch();
            _dayElapsed = _autoPlay ? 0f : -1f;
            _postStep = 0;
            _postTime = 0f;
            _status = "試合後の中継";
        }

        void ContinuePostMatch()
        {
            if (_postMatchStepFrame == UnityEngine.Time.frameCount) return;
            _postMatchStepFrame = UnityEngine.Time.frameCount;
            if (_phase == DayPhase.Stats)
            {
                // 版 2.05：試合後の中継の次の場面へ。最後（順位表と日程）のあとは試合運営結果（試合リザルト）へ。
                if (_postStep < MatchScreenView.PostShowSteps - 1)
                {
                    _postStep++;
                    _postTime = 0f;
                    _dayElapsed = _autoPlay ? 0f : -1f;
                    return;
                }

                CaptureSupporters();
                _phase = DayPhase.Settlement;
                _dayElapsed = _autoPlay ? 0f : -1f;
                _status = "試合リザルト";
                return;
            }

            if (_phase == DayPhase.Ranking)
            {
                CaptureSupporters();
                _phase = DayPhase.Settlement;
                _dayElapsed = _autoPlay ? 0f : -1f;
                _status = "試合リザルト";
                return;
            }

            if (_phase == DayPhase.Settlement)
            {
                if (StartAward(Session != null ? Session.TitleWonIn(_liveFixture) : ClubTitle.None)) return; // 終わったら FinishTheater が次の日へ進める
                FinishAdvancedDay();
                return;
            }

            if (_phase == DayPhase.MonthReport)
                DismissMonthReport();
            else if (_phase == DayPhase.SponsorCut)
                DismissSponsorCut();
        }

        void CaptureSupporters()
        {
            _coreDelta = 0;
            _lightDelta = 0;
            var fixture = _liveFixture;
            var club = Session != null ? Session.PlayerClub : null;
            if (fixture == null || club == null || fixture.Result == null) return;
            bool home = fixture.Home == club;
            // PK 戦で決めた試合は PK 戦の勝ち負け（ApplyMatchConsequences と同じ Winner）。
            int outcome = fixture.Result.OutcomeFor(club);
            ClubMath.PreviewMatchSupporters(
                club,
                outcome > 0,
                outcome < 0,
                home,
                fixture.OperatingPaid,
                fixture.OperatingRequired,
                out _coreDelta,
                out _lightDelta);
        }

        /// <summary>
        /// 自クラブの所属選手のうち、今日能力が動く人をログの予定に積む。
        /// グラウンドにいる人はポップと同じ時刻、いない人は日送りの途中のどこか。
        /// </summary>
        void QueueGrowthLog()
        {
            _growthLogQueue.Clear();
            var club = Session != null ? Session.PlayerClub : null;
            if (club == null || club.Squad == null) return;
            float latest = Mathf.Max(0.15f, AdvanceSeconds() - 1.2f);
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player == null || string.IsNullOrEmpty(player.Id)) continue;
                if (!Session.TryGetDailyStat(player.Id, out int stat, out int delta)) continue;
                float at;
                if (_crowd == null || !_crowd.TryGetPopupAt(player.Id, out at))
                    at = UnityEngine.Random.Range(0f, latest);
                _growthLogQueue.Add(new GrowthLogItem
                {
                    At = at,
                    Name = player.Name,
                    Stat = StatIcons.FromStat(stat),
                    Delta = delta
                });
            }

            _growthLogQueue.Sort((a, b) => a.At.CompareTo(b.At));
        }

        /// <summary>予定の時刻 until までに来たものをログへ出す。</summary>
        void FlushGrowthLog(float until)
        {
            int count = 0;
            while (count < _growthLogQueue.Count && _growthLogQueue[count].At <= until)
            {
                var item = _growthLogQueue[count];
                _growthLog.Add(item.Name, item.Stat, item.Delta);
                count++;
            }

            if (count > 0) _growthLogQueue.RemoveRange(0, count);
        }

        // log。Figma main の 31,252 / 405×368。キャラクター詳細を開いているときは重なるので出さない。
        // 横長のスマホでは左端にインカメラが来るので、セーフエリアの分（分からなければ 90）右へずらす。
        const float PhoneCameraMargin = 90f;

        static Vector2 GrowthLogOrigin
        {
            get
            {
                var rect = ShiftLeft(PinTop(new Rect(31f, 252f, 405f, 368f)));
                return new Vector2(rect.x + LeftCameraInset, rect.y);
            }
        }

        /// <summary>画面の左端からインカメラ（切り欠き）を避ける幅。基準座標の px。画面が 16:9 より横長のときだけ。</summary>
        static float LeftCameraInset
        {
            get
            {
                if (HorizontalEdgeInset <= 0f || Screen.width <= 0 || Screen.height <= 0) return 0f;
                float uiScale = Mathf.Min(Screen.width / (float)ReferenceWidth, Screen.height / (float)ReferenceHeight);
                if (uiScale <= 0f) return 0f;
                float safeLeft = Screen.safeArea.xMin / uiScale;
                return Mathf.Max(safeLeft, PhoneCameraMargin);
            }
        }

        void FinishAdvancedDay()
        {
            _phase = DayPhase.Idle;
            _dayElapsed = -1f;
            _growthCursor = 0f;
            _matchScreen = false;
            _liveFixture = null;
            if (_crowd != null) _crowd.ClearGrowthDeltas();
            var played = Session.Time.CurrentDate;
            AdvanceOneDay();
            bool offered = Session != null && Session.TryCreateSponsorOffer(played);
            if (offered && !GameSaveStore.Write(Session))
                _status = "オートセーブに失敗しました。";
            if (Session != null && Session.HasMonthReport)
            {
                _phase = DayPhase.MonthReport;
                _dayElapsed = _autoPlay ? 0f : -1f;
                if (_status != "オートセーブに失敗しました。")
                    _status = "収支報告";
                return;
            }

            if (OpenSponsorNotice()) return;

            _phase = DayPhase.Idle;
        }

        /// <summary>スポンサーの打ち切りだけは日の終わりに画面を出す。新しいスポンサーはメイン画面の営業部から（OpenSponsorOffer）。</summary>
        bool OpenSponsorNotice()
        {
            if (Session != null && Session.HasSponsorCut)
            {
                OpenSponsorCut();
                return true;
            }

            return false;
        }

        void OpenSponsorCut()
        {
            _phase = DayPhase.SponsorCut;
            _cutStarted = UnityEngine.Time.unscaledTime;
            _dayElapsed = _autoPlay ? 0f : -1f;
            _growthCursor = 0f;
            _matchScreen = false;
            if (_status != "オートセーブに失敗しました。")
                _status = "スポンサー打ち切り";
        }

        void OpenStoryPhase()
        {
            _phase = DayPhase.Story;
            _meetingClock = false;
            _dayElapsed = _autoPlay ? 0f : -1f;
            _growthCursor = 0f;
            _matchScreen = false;
            if (Session != null && Session.CurrentStory != null)
                _status = Session.CurrentStory.Title ?? "イベント";
            if (Session != null && !GameSaveStore.Write(Session))
                _status = "オートセーブに失敗しました。";
            TryStartSeasonTheater();
        }

        bool IsSigningMeeting()
        {
            var story = Session != null ? Session.CurrentStory : null;
            return story != null
                && story.Kind == ClubStoryKind.Signing
                && story.Negotiates
                && story.Incoming != null;
        }

        bool IsTransferMeeting()
        {
            var story = Session != null ? Session.CurrentStory : null;
            return story != null
                && story.Kind == ClubStoryKind.Transfer
                && !string.IsNullOrEmpty(story.PlayerId);
        }

        /// <summary>契約満了。GM が選手を会議室に呼んで伝える。</summary>
        bool IsExpiryMeeting()
        {
            var story = Session != null ? Session.CurrentStory : null;
            return story != null && story.Kind == ClubStoryKind.ContractExpiry;
        }

        /// <summary>新年あいさつ。秘書がいれば会議室で話す。いなければ従来のお知らせ。</summary>
        bool IsNewYearMeeting()
        {
            var story = Session != null ? Session.CurrentStory : null;
            if (story == null || story.Kind != ClubStoryKind.NewYear) return false;
            var club = Session.PlayerClub;
            return club != null && club.Front != null && club.Front.Secretary != null;
        }

        /// <summary>季節のイベント。秘書と選手が会議室で話す。</summary>
        bool IsSeasonalMeeting()
        {
            var story = Session != null ? Session.CurrentStory : null;
            return story != null && story.Kind == ClubStoryKind.Seasonal;
        }

        /// <summary>情報の少ないお知らせ（ウィンターブレイク・キャンプ・チケット代）。担当者がいれば会議室で話す。</summary>
        bool IsNoticeMeeting()
        {
            var story = Session != null ? Session.CurrentStory : null;
            if (story == null || !MeetingRoomView.IsNoticeKind(story.Kind)) return false;
            string department;
            return MeetingRoomView.NoticeSpeaker(Session, story.Kind, out department) != null;
        }

        /// <summary>季節のパーティの場面（招待を決めたあと）。招待を選ぶあいだは ClubEventView。</summary>
        bool IsPartyMeeting()
        {
            var story = Session != null ? Session.CurrentStory : null;
            return story != null && story.Kind == ClubStoryKind.Party && story.FinalStep;
        }

        /// <summary>パーティの招待を選ぶ画面（会議室の場面の前）。</summary>
        bool IsPartyInvite()
        {
            var story = Session != null ? Session.CurrentStory : null;
            return story != null && story.Kind == ClubStoryKind.Party && !story.FinalStep;
        }

        bool IsMeetingRoom() => IsSigningMeeting() || IsTransferMeeting() || IsExpiryMeeting() || IsNewYearMeeting() || IsSeasonalMeeting() || IsNoticeMeeting() || IsPartyMeeting();

        bool PredictedMeetingOutcome()
        {
            if (Session == null) return false;
            if (IsExpiryMeeting() || IsNewYearMeeting() || IsSeasonalMeeting() || IsNoticeMeeting() || IsPartyMeeting()) return true;
            return IsTransferMeeting() ? Session.WillTransferLeave() : Session.WillSigningSucceed();
        }

        float MeetingResultAt()
        {
            if (IsNewYearMeeting() || IsSeasonalMeeting() || IsNoticeMeeting() || IsPartyMeeting()) return 0f;
            if (IsExpiryMeeting()) return MeetingRoomView.ExpiryResultAt;
            return IsTransferMeeting() ? MeetingRoomView.TransferResultAt : MeetingRoomView.ResultAt;
        }

        float MeetingDuration()
        {
            if (IsPartyMeeting()) return MeetingRoomView.PartyDuration(Session.CurrentStory);
            if (IsNoticeMeeting()) return MeetingRoomView.NoticeDuration;
            if (IsSeasonalMeeting()) return MeetingRoomView.SeasonalDuration(Session.CurrentStory);
            if (IsNewYearMeeting()) return MeetingRoomView.NewYearDuration;
            if (IsExpiryMeeting()) return MeetingRoomView.ExpiryDuration;
            return IsTransferMeeting()
                ? MeetingRoomView.TransferDuration(_meetingSuccess)
                : MeetingRoomView.Duration(_meetingSuccess);
        }

        void BeginMeetingClock()
        {
            if (_meetingClock) return;
            _meetingClock = true;
            _negotiationWait = 0f;
            _negotiationDetail = false;
            _meetingSuccess = PredictedMeetingOutcome();
            if (_dayElapsed < 0f) _dayElapsed = 0f;
        }

        void FinishMeeting()
        {
            if (_storyStepFrame == UnityEngine.Time.frameCount) return;
            _storyStepFrame = UnityEngine.Time.frameCount;
            _meetingClock = false;
            _meeting.Clear();
            _dayElapsed = -1f;
            if (Session == null)
            {
                _phase = DayPhase.Idle;
                return;
            }

            Session.CloseStory();
            if (Session.TryOpenMorningEvent())
            {
                OpenStoryPhase();
                return;
            }

            _phase = DayPhase.Idle;
            if (!GameSaveStore.Write(Session))
                _status = "オートセーブに失敗しました。";
        }

        void AdvanceOpenStory()
        {
            if (_storyStepFrame == UnityEngine.Time.frameCount) return;
            _storyStepFrame = UnityEngine.Time.frameCount;
            if (Session == null)
            {
                _phase = DayPhase.Idle;
                _dayElapsed = -1f;
                return;
            }

            bool still = Session.ContinueStory();
            if (still)
            {
                _dayElapsed = _autoPlay ? 0f : -1f;
                if (Session.CurrentStory != null)
                    _status = Session.CurrentStory.Title ?? "イベント";
                if (!GameSaveStore.Write(Session))
                    _status = "オートセーブに失敗しました。";
                return;
            }

            _dayElapsed = -1f;
            if (Session.TryOpenMorningEvent())
            {
                OpenStoryPhase();
                return;
            }

            _phase = DayPhase.Idle;
            if (!GameSaveStore.Write(Session))
                _status = "オートセーブに失敗しました。";
        }

        /// <summary>営業部の吹き出しをタップしたとき。sponsor（契約書）を開き、選ぶまで日送りを止める。</summary>
        void OpenSponsorOffer()
        {
            if (Session == null || !Session.HasSponsorOffer) return;
            _sponsorOpen = true;
        }

        void CloseSponsorOffer()
        {
            _sponsorOpen = false;
            _sponsorOfferView.Clear();
        }

        void AcceptSponsorOffer()
        {
            CloseSponsorOffer();
            if (Session != null) Session.AcceptSponsorOffer();
            _status = "スポンサーと契約しました。";
            TryAutoSave();
        }

        void DeclineSponsorOffer()
        {
            CloseSponsorOffer();
            if (Session != null) Session.DeclineSponsorOffer();
            _status = "スポンサーは見送りました。";
            TryAutoSave();
        }

        // main の support（184:39）は左下。画面の左端と下端に寄せる。
        // 横長のスマホでは左端のインカメラに被るので、log と同じだけ右へずらす。
        static Vector2 SupportCalloutOrigin
        {
            get
            {
                var origin = ShiftLeft(PinBottom(new Rect(0f, 0f, 1f, 1f))).position;
                origin.x += LeftCameraInset;
                return origin;
            }
        }

        // 頭上の吹き出しアイコン（施設・人事・スポンサー・関係イベント・居残り練習）。最大 4 つ。
        readonly HeadBubbleView _bubbleView = new HeadBubbleView();
        readonly List<Rect> _bubbleRects = new List<Rect>();
        readonly HashSet<string> _bubbleHolders = new HashSet<string>();
        readonly HashSet<string> _posedHolders = new HashSet<string>();
        // 版 1.61 から左下の担当者の吹き出しは出さない（休日などでフロントが画面にいなければ提案も出さない）。
        // 当たり判定のコードは残しておく。
        bool _legacyCallout;

        // 吹き出しが出たら、そのキャラをカメラで少し注視する（版 1.61）。出た順に 1 つずつ見せる。
        // 版 1.66：対象は頭上の吹き出しすべて（施設・人事・スポンサー・関係イベント・居残り練習）と、お金・能力の拾えるアイコン。
        // 寄っている間は、画面のどこをタップしてもそのキャラの吹き出し（アイコン）をタップした扱いにする（タッチミス対策）。
        const float BubbleFocusSeconds = 2.2f;
        /// <summary>選ぶまで残る提案（施設・人事・スポンサー）を映す長さ（版 1.68）。</summary>
        const float ProposalFocusSeconds = 4f;
        /// <summary>このズーム以上に寄ったら、画面タップを吹き出しのタップとみなす。</summary>
        const float FocusTapZoom = 1.5f;

        struct FocusTarget
        {
            public string Id;
            public bool Pickup;
            public HeadBubbleKind Kind;
            public float Seconds;
        }

        // 版 1.68：選ぶまで残る提案（施設・人事・スポンサー）を先に、時間で消えるもの（関係・居残り練習・アイコン）をあとに映す。
        readonly Queue<FocusTarget> _bubbleFocusQueue = new Queue<FocusTarget>();
        readonly Queue<FocusTarget> _bubbleFocusLater = new Queue<FocusTarget>();
        /// <summary>列に並んでいるもの（種類とキャラ）。同じものは 1 つだけ並べる。</summary>
        readonly HashSet<string> _bubbleFocusQueued = new HashSet<string>();
        /// <summary>提案の吹き出しを出すキャラ。一度決めたら、そのキャラが画面から消えるまで変えない（版 1.68）。</summary>
        readonly Dictionary<string, string> _holderLock = new Dictionary<string, string>();
        readonly HashSet<string> _bubbleFocusSeen = new HashSet<string>();
        /// <summary>カメラが寄る対象の吹き出しを出しているキャラ。毎回描くときに数え直す。</summary>
        readonly HashSet<string> _focusBubbleHolders = new HashSet<string>();
        long _bubbleFocusDay = -1;
        FocusTarget _bubbleFocus;
        bool _hasBubbleFocus;
        Vector2 _bubbleFocusPoint;
        float _bubbleFocusLeft;
        bool _focusTapReady;
        bool _focusTapArmed;
        bool _focusTapFire;

        // 版 1.94：寄ったら、次に注視するキャラが決まるまで寄ったままにする（寄る・引くを繰り返さない）。
        // 注視が終わったあとは、最後に注視したキャラを追い続ける。イベントがないときに画面をタップすると引く。
        bool _zoomHold;
        string _zoomHoldId;
        Vector2 _zoomHoldPoint;
        bool _zoomReleaseArmed;
        Vector2 _zoomReleaseDown;
        /// <summary>この距離（基準座標）以上指が動いたら、引くタップとみなさない。</summary>
        const float ZoomReleaseSlop = 24f;

        // 版 1.66：友達・親友・恋人・夫婦と居残り練習の吹き出しでも寄る（いったん外したが戻した）。
        static bool FocusesCamera(HeadBubbleKind kind) => true;

        static bool IsProposal(HeadBubbleKind kind) =>
            kind == HeadBubbleKind.Facility || kind == HeadBubbleKind.Personnel || kind == HeadBubbleKind.Sponsor || kind == HeadBubbleKind.Training;

        static string FocusKey(FocusTarget target) => (target.Pickup ? "p" : ((int)target.Kind).ToString()) + ":" + target.Id;

        void EnqueueFocus(FocusTarget target, bool first)
        {
            if (!_bubbleFocusQueued.Add(FocusKey(target))) return;
            (first ? _bubbleFocusQueue : _bubbleFocusLater).Enqueue(target);
        }

        /// <summary>吹き出しが新しく出たら注視の列に入れる。同じキャラの同じ吹き出しは 1 日 1 回だけ。</summary>
        void NoteBubbleForFocus(string id, HeadBubbleKind kind)
        {
            if (Main3DHook.UseMain3D) return;
            if (Session == null || string.IsNullOrEmpty(id) || !FocusesCamera(kind)) return;
            _focusBubbleHolders.Add(id);
            long today = Session.Time.CurrentDate.Date.Ticks;
            if (_bubbleFocusDay != today)
            {
                _bubbleFocusDay = today;
                _bubbleFocusSeen.Clear();
            }

            if (_bubbleFocusSeen.Add((int)kind + ":" + id))
            {
                bool proposal = IsProposal(kind);
                EnqueueFocus(new FocusTarget { Id = id, Kind = kind, Seconds = proposal ? ProposalFocusSeconds : BubbleFocusSeconds }, proposal);
            }
        }

        /// <summary>拾えるアイコンが出たら注視の列に入れる（フルオートでは寄らない）。</summary>
        void NotePickupForFocus(string id)
        {
            if (Main3DHook.UseMain3D) return;
            if (string.IsNullOrEmpty(id) || _fullAuto) return;
            EnqueueFocus(new FocusTarget { Id = id, Pickup = true, Seconds = BubbleFocusSeconds }, false);
        }

        void ClearBubbleFocus()
        {
            _bubbleFocusQueue.Clear();
            _bubbleFocusLater.Clear();
            _bubbleFocusQueued.Clear();
            _hasBubbleFocus = false;
            _bubbleFocusLeft = 0f;
            _focusTapReady = false;
            _focusTapArmed = false;
            _focusTapFire = false;
        }

        bool FocusTargetAlive(FocusTarget target) =>
            // 拾えるアイコンは「まだあるか」で見る。出た直後は描く前（Shown が false）なので、Shown で見ると即座に捨ててしまう（版 1.66 の不具合）。
            target.Pickup ? _pickups.Has(target.Id) : _focusBubbleHolders.Contains(target.Id);

        /// <summary>
        /// カメラが寄っている間の画面タップ。UI のボタンとほかの吹き出しの上は除く（そちらは普段どおり）。
        /// 押したら構え、離したら次の OnGUI で寄っているキャラの吹き出しをタップした扱いにする。
        /// </summary>
        void UpdateFocusTap(Vector2 chrome, bool down, bool up)
        {
            if (!_focusTapReady)
            {
                _focusTapArmed = false;
                return;
            }

            if (down) _focusTapArmed = FocusTapCovers(chrome);
            if (up && _focusTapArmed)
            {
                _focusTapArmed = false;
                _focusTapFire = true;
            }
        }

        /// <summary>
        /// 寄ったまま待っている間（注視中のキャラがいないとき）の画面タップでカメラを引く（版 1.94）。
        /// UI のボタン・吹き出し・キャラ詳細の上は除く。版 1.96 から、寄っている間のタップはキャラや建物に渡さない（引くだけ）。
        /// </summary>
        void UpdateZoomRelease(Vector2 chrome, bool down, bool up)
        {
            if (!_zoomHold || _hasBubbleFocus)
            {
                _zoomReleaseArmed = false;
                return;
            }

            if (down)
            {
                _zoomReleaseArmed = !HitsMainControls(chrome)
                    && !HitsBubbleRect(chrome)
                    && !(_crowd != null && _crowd.SelectedId != null && DetailRect.Contains(chrome));
                _zoomReleaseDown = chrome;
            }

            if (up && _zoomReleaseArmed)
            {
                _zoomReleaseArmed = false;
                if ((chrome - _zoomReleaseDown).sqrMagnitude <= ZoomReleaseSlop * ZoomReleaseSlop)
                    ReleaseZoomHold();
            }
        }

        bool HitsBubbleRect(Vector2 chrome)
        {
            for (int i = 0; i < _bubbleRects.Count; i++)
                if (_bubbleRects[i].Contains(chrome)) return true;
            return false;
        }

        readonly List<string> _holdCandidates = new List<string>();

        /// <summary>今カメラに映っている範囲（ワールド座標）に入っているか。</summary>
        bool InHoldView(Vector2 point)
        {
            float zoom = Mathf.Max(1f, _viewZoom);
            var view = new Rect(_viewOrigin.x, _viewOrigin.y, ReferenceWidth / zoom, ReferenceHeight / zoom);
            return view.Contains(point);
        }

        /// <summary>
        /// 寄ったまま待っている間の、次の追い先（版 1.96）。吹き出しの有無は問わない。
        /// 映っている範囲にいるキャラを優先し、その中で最後に映していた位置に近いキャラを選ぶ（カメラの移動を小さくする）。
        /// </summary>
        bool TryPickHoldTarget(out string id, out Vector2 point)
        {
            id = null;
            point = default;
            if (_crowd == null) return false;
            _crowd.CopyVisibleIds(_holdCandidates);
            bool bestInView = false;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _holdCandidates.Count; i++)
            {
                string candidate = _holdCandidates[i];
                if (candidate == _zoomHoldId || _crowd.IsLeaving(candidate)) continue;
                Vector2 at;
                if (!_crowd.TryFocusPoint(candidate, out at)) continue;
                bool inView = InHoldView(at);
                float distance = (at - _zoomHoldPoint).sqrMagnitude;
                if ((inView && !bestInView) || (inView == bestInView && distance < bestDistance))
                {
                    id = candidate;
                    point = at;
                    bestInView = inView;
                    bestDistance = distance;
                }
            }

            return id != null;
        }

        /// <summary>試合（スタメン紹介・試合画面）に入るとき、カメラを 1 倍に戻す（版 1.96）。</summary>
        void ResetViewCamera()
        {
            ReleaseZoomHold();
            _viewZoom = 1f;
            _viewOrigin = Vector2.zero;
            _focusTapReady = false;
            _focusTapArmed = false;
        }

        void ReleaseZoomHold()
        {
            _zoomHold = false;
            _zoomHoldId = null;
            _zoomReleaseArmed = false;
        }

        /// <summary>寄っている間、その位置のタップを吹き出しのタップとして受けるか。</summary>
        bool FocusTapCovers(Vector2 chrome)
        {
            if (!_focusTapReady || HitsMainControls(chrome)) return false;
            for (int i = 0; i < _bubbleRects.Count; i++)
                if (_bubbleRects[i].Contains(chrome)) return false;
            return true;
        }

        /// <summary>寄っている吹き出しへの画面タップを 1 回だけ受け取る。Layout のときに渡す（同じフレームの描画とずれないように）。</summary>
        bool ConsumeFocusTap(string id, bool pickup)
        {
            if (!_focusTapFire || !_hasBubbleFocus || Event.current == null || Event.current.type != EventType.Layout) return false;
            if (_bubbleFocus.Pickup != pickup || _bubbleFocus.Id != id) return false;
            _focusTapFire = false;
            return true;
        }

        bool HitsMainControls(Vector2 chrome) =>
            EmblemRect.Contains(chrome)
            || HitsInfoPlate(chrome)
            || MenuButtonRect.Contains(chrome)
            || HitsMainDayButton(chrome)
            || HitsMainAutoButton(chrome)
            || HitsMainFullAutoButton(chrome)
            || HitsDebugMenu(chrome)
            || HitsMainDayGauge(chrome);

        /// <summary>3D のスライド・ピンチを始めない UI 上（上の情報・MENU・日送り・AUTO・デバッグ・ダイアログ・キャラ詳細）。</summary>
        bool HitsMainChromeForCamera(Vector2 chrome)
        {
            if (_dialogs.IsOpen || MiniEventBlocksWorld) return true;
            if (HitsMainControls(chrome)) return true;
            if (_debugMenu.IsOpen) return true;
            if (_crowd != null && _crowd.SelectedId != null && DetailRect.Contains(chrome)) return true;
            return false;
        }

        /// <summary>
        /// 吹き出しの注視。ミニイベントがカメラを使っている間や吹き出しが出せない間は待つ（時間も減らさない）。
        /// 注視中のキャラの吹き出しが消えたら（タップした、期限切れなど）次へ進む。
        /// </summary>
        bool TryBubbleFocus(float deltaTime, bool miniBusy, out Vector2 focus)
        {
            focus = default;
            if (_crowd == null || _fullAuto || miniBusy || !HeadBubblesVisible) return false;
            for (int guard = 0; guard < 16; guard++)
            {
                if (!_hasBubbleFocus)
                {
                    if (_bubbleFocusQueue.Count == 0 && _bubbleFocusLater.Count == 0) return false;
                    var next = _bubbleFocusQueue.Count > 0 ? _bubbleFocusQueue.Dequeue() : _bubbleFocusLater.Dequeue();
                    _bubbleFocusQueued.Remove(FocusKey(next));
                    // 始めるときだけ、吹き出し（アイコン）が残っていてキャラが映っているかを見る。
                    if (!FocusTargetAlive(next) || !_crowd.TryFocusPoint(next.Id, out _bubbleFocusPoint)) continue;
                    _bubbleFocus = next;
                    _hasBubbleFocus = true;
                    _bubbleFocusLeft = next.Seconds > 0f ? next.Seconds : BubbleFocusSeconds;
                }

                // 版 1.67：いったん映し始めたら、決めた時間（約 2.2 秒）が過ぎるまでほかの吹き出しに移らない。
                // 吹き出しが消えたりキャラが隠れたりしても、最後に映した位置で待つ。
                // 拾えるアイコンを拾ったときは、「＋」の文字が上がり終わるまで引かない（時間が過ぎていても待つ）。
                bool gainHold = _bubbleFocus.Pickup && _pickups.GainActive(_bubbleFocus.Id);
                if (_bubbleFocusLeft > 0f || gainHold)
                {
                    // 拾ったあとは位置を止める（「＋」の文字は拾った場所の画面位置に出るので、カメラが動くとずれる）。
                    bool collected = _bubbleFocus.Pickup && !_pickups.Has(_bubbleFocus.Id);
                    Vector2 live;
                    if (!collected && _crowd.TryFocusPoint(_bubbleFocus.Id, out live)) _bubbleFocusPoint = live;
                    _bubbleFocusLeft -= deltaTime;
                    focus = _bubbleFocusPoint;
                    // 版 1.94：注視が終わってもこのキャラに寄ったまま待つ。
                    _zoomHold = true;
                    _zoomHoldId = _bubbleFocus.Id;
                    _zoomHoldPoint = _bubbleFocusPoint;
                    return true;
                }

                // 版 1.69：注視の時間が終わっても拾われなかったアイコンは消す（カメラが離れたあとに残らないように）。
                if (_bubbleFocus.Pickup) _pickups.Expire(_bubbleFocus.Id);
                _hasBubbleFocus = false;
            }

            return false;
        }

        /// <summary>
        /// 頭上の吹き出しアイコンを出すか。メイン画面で、日送り前か日送り中（試合画面を除く）。
        /// ダイアログ・キャラ詳細・イベント中とフルオートでは出さない（フルオートは施設・人事・スポンサーを自動で決め、
        /// 関係イベントはタップしたものとして MiniEventDirector が始める）。
        /// </summary>
        bool HeadBubblesVisible =>
            Session != null
            && !_supportOpen
            && !_sponsorOpen && !_trainingOpen && !_awakeOpen
            && !_fullAuto
            && !_dialogs.IsOpen
            && !_miniEvents.Spotlight
            && !_miniEvents.HoldsDay
            && (_phase == DayPhase.Idle || (_phase == DayPhase.Advancing && !_matchScreen))
            && (_crowd == null || _crowd.SelectedId == null)
            && Session.CurrentStory == null
            && !Session.GameOver;

        bool HitsSupportCallout(Vector2 mouse)
        {
            if (!HeadBubblesVisible) return false;
            // カメラが寄っている間は、ボタン以外の画面全体が吹き出しの当たり（キャラや建物のタップに渡さない）。
            if (FocusTapCovers(mouse)) return true;
            if (_legacyCallout && SupportEventView.CalloutBounds(SupportCalloutOrigin).Contains(mouse)) return true;
            for (int i = 0; i < _bubbleRects.Count; i++)
                if (_bubbleRects[i].Contains(mouse)) return true;
            return false;
        }

        /// <summary>
        /// 施設・人事は担当者（事業部、GM）、スポンサーは営業部、関係イベントは話しかけるほうの頭上にアイコンを出す。
        /// タップでそれぞれのイベントを開く。担当者が画面にいなければ、画面にいるほかのフロントが代わりに出す。
        /// フロントが誰も画面にいない（オフなど）ときは、今までどおり左下に担当者の吹き出しを出す。
        /// </summary>
        /// <summary>
        /// 拾えるアイコンを出してよいとき（版 1.65）。吹き出しと同じ条件で、フルオートでも出す（自動で拾う）。
        /// </summary>
        bool PickupsVisible =>
            Session != null
            && !_supportOpen
            && !_sponsorOpen && !_trainingOpen && !_awakeOpen
            && !_dialogs.IsOpen
            && !_miniEvents.Spotlight
            && !_miniEvents.HoldsDay
            && (_phase == DayPhase.Idle || (_phase == DayPhase.Advancing && !_matchScreen))
            && (_crowd == null || _crowd.SelectedId == null)
            && Session.CurrentStory == null
            && !Session.GameOver;

        readonly HashSet<string> _pickupReserved = new HashSet<string>();

        void TickPickups(float deltaTime, bool castShown)
        {
            if (!_pickupHooked)
            {
                _pickupHooked = true;
                _pickups.StatCollected += (name, stat, delta) => _growthLog.Add(name, stat, delta);
                _pickups.Spawned += NotePickupForFocus;
            }

            var reserved = _bubbleHolders;
            if (PlayerFixtureToday() != null && Session != null && Session.PlayerClub != null && Session.PlayerClub.Squad != null)
            {
                // 試合の日は選手に拾えるアイコンを新しく出さない（スタッフ・フロントは従来どおり）。
                _pickupReserved.Clear();
                foreach (var id in _bubbleHolders) _pickupReserved.Add(id);
                var squad = Session.PlayerClub.Squad;
                for (int i = 0; i < squad.Count; i++)
                {
                    var p = squad[i];
                    if (p != null && !string.IsNullOrEmpty(p.Id)) _pickupReserved.Add(p.Id);
                }
                reserved = _pickupReserved;
            }

            _pickups.Tick(deltaTime, castShown && PickupsVisible, _fullAuto, Session, _crowd, reserved);
        }

        void DrawPickups()
        {
            if (Session == null || _crowd == null) return;
            if (Main3DHook.UseMain3D && Main3DHook.BlocksWorldTap && Event.current != null && Event.current.isMouse)
            {
                GUIUtility.hotControl = 0;
                return;
            }
            // 吹き出しと同じく、当たりを _bubbleRects に足してキャラのタップと重ならないようにする。
            _pickups.Draw(Session, _crowd, WorldToChrome, _bubbleRects, _bubbleHolders, PickupsVisible, _font);
            if (_hasBubbleFocus && _bubbleFocus.Pickup && PickupsVisible && ConsumeFocusTap(_bubbleFocus.Id, true))
                _pickups.CollectFor(_bubbleFocus.Id, Session);
            // 版 1.83：吹き出しと拾えるアイコンを出しているキャラは、正面を向いて立ち止まる。
            _posedHolders.Clear();
            _posedHolders.UnionWith(_bubbleHolders);
            if (PickupsVisible) _pickups.AddShownHolders(_posedHolders);
            _crowd.SetSlow(_posedHolders);
            // 受け取る相手がいなかった画面タップは捨てる（あとで別の吹き出しに効かないように）。
            if (Event.current != null && Event.current.type == EventType.Layout) _focusTapFire = false;
        }

        void DrawSupportCallout()
        {
            if (Main3DHook.UseMain3D && Main3DHook.BlocksWorldTap && Event.current != null && Event.current.isMouse)
            {
                GUIUtility.hotControl = 0;
                return;
            }
            _bubbleRects.Clear();
            _bubbleHolders.Clear();
            _focusBubbleHolders.Clear();
            _legacyCallout = false;
            if (!HeadBubblesVisible)
            {
                if (_crowd != null) _crowd.SetSlow(null);
                return;
            }

            var club = Session.PlayerClub;
            bool castShown = _crowd != null && club != null && !Session.IsClosedPeriod(Session.Time.CurrentDate);
            float now = UnityEngine.Time.unscaledTime;
            int index = 0;
            bool opened = false;

            var suggestion = Session.CurrentSupport;
            if (suggestion != null)
            {
                // フロントが画面にいない（休日など）ときは出さない。提案は残り、期限は平日だけ数える。
                string holder = castShown ? LockedFrontHolder("support:" + suggestion.Kind, club, SupportEventView.FindSpeaker(club, suggestion)) : null;
                if (holder != null)
                {
                    var kind = suggestion.Kind == SupportKind.Facility ? HeadBubbleKind.Facility : HeadBubbleKind.Personnel;
                    if (DrawHeadBubble(holder, kind, now, index++))
                    {
                        _crowd.ClearSelection();
                        OpenSupport(suggestion);
                        opened = true;
                    }
                }
            }

            if (!opened && Session.HasSponsorOffer)
            {
                var offer = Session.PendingSponsorOffer;
                string holder = castShown ? LockedFrontHolder("sponsor", club, SponsorOfferView.FindSpeaker(club, offer.StaffName)) : null;
                if (holder != null && DrawHeadBubble(holder, HeadBubbleKind.Sponsor, now, index++))
                {
                    _crowd.ClearSelection();
                    OpenSponsorOffer();
                    opened = true;
                }
            }

            // 版 1.82：コーチの特訓。提案したコーチの頭上に出す（画面にいないときは出さない。期限は平日だけ数える）。
            var training = Session.CurrentTrainingProposal;
            if (!opened && castShown && training != null)
            {
                var coach = Session.TrainingCoach(training);
                if (coach != null && DrawHeadBubble(coach.Id, HeadBubbleKind.Training, now, index++))
                {
                    _crowd.ClearSelection();
                    _trainingOpen = true;
                    opened = true;
                }
            }

            bool isMatchDay = PlayerFixtureToday() != null;
            // 注目の組（続きものの劇）。見るまで消えない。試合の日・日常の劇・季節の劇と重なったら次の日へ回す。
            var readyStory = !isMatchDay && !StoryDeferredToday() ? Session.ReadyStory() : null;
            if (!opened && castShown && readyStory != null)
            {
                if (DrawHeadBubble(readyStory.PlayerIdA, RelationBubbleKind(readyStory.Target), now, index++))
                {
                    _crowd.ClearSelection();
                    if (!_miniEvents.PlayReadyStory(Session, _crowd))
                        _status = "2人がそろっていません。少し待ってから、もう一度タップしてください。";
                    opened = true;
                }
            }

            var relation = Session.PendingRelation;
            if (!opened && castShown && !isMatchDay && relation != null && !_bubbleHolders.Contains(relation.A))
            {
                // 版 1.62 から、相手（B）が画面にいなくても話しかけるほうの頭上にアイコンを出し続ける（期限まで消さない）。
                if (DrawHeadBubble(relation.A, RelationBubbleKind(relation.Next), now, index++))
                {
                    _crowd.ClearSelection();
                    if (!_miniEvents.PlayPendingRelation(Session, _crowd))
                        _status = "2人がそろっていません。少し待ってから、もう一度タップしてください。";
                }
            }

            // 居残り練習。その日のうちだけ出す。タップしなくても能力と親密度は日の締めで伸びる。
            var practice = Session.TodayExtraPractice;
            if (!opened && castShown && !isMatchDay && practice != null && _miniEvents.ExtraPracticeOffered(Session))
            {
                if (DrawHeadBubble(practice.PlayerIdA, HeadBubbleKind.ExtraPractice, now, index++))
                {
                    _crowd.ClearSelection();
                    if (!_miniEvents.PlayExtraPractice(Session, _crowd))
                        _status = "2人がそろっていません。少し待ってから、もう一度タップしてください。";
                }
            }

            // 版 1.89：日常の親密度イベント。その日のうちだけ出す。タップしなくても親密度は日の締めで上がる。
            var daily = Session.TodayDailyTalk;
            if (!opened && castShown && !isMatchDay && daily != null && _miniEvents.DailyTalkOffered(Session))
            {
                if (DrawHeadBubble(daily.PlayerIdA, HeadBubbleKind.DailyTalk, now, index++))
                {
                    _crowd.ClearSelection();
                    if (!_miniEvents.PlayDailyTalk(Session, _crowd))
                        _status = "2人がそろっていません。少し待ってから、もう一度タップしてください。";
                }
            }

            // 版 1.68：注視している間は吹き出しを消さない。元の出来事が終わった（期限切れ・日が変わったなど）あとも、
            // 注視の時間が終わるまで同じ吹き出しを出し続ける。タップしても何も起きず、注視が終わる。
            if (!opened && castShown && _hasBubbleFocus && !_bubbleFocus.Pickup && !_bubbleHolders.Contains(_bubbleFocus.Id))
                DrawHeadBubble(_bubbleFocus.Id, _bubbleFocus.Kind, now, index++);

            if (_crowd != null) _crowd.SetSlow(_bubbleHolders);
        }

        /// <summary>
        /// 提案の吹き出しを出すキャラ（版 1.68）。前に決めたキャラが画面にいるうちは変えない。
        /// いなくなったときだけ FrontHolder で選び直す（以前は毎回選び直していたので、キャラの出入りで吹き出しが飛んでいた）。
        /// </summary>
        string LockedFrontHolder(string key, Club club, StaffMember preferred)
        {
            string locked;
            Vector2 unused;
            if (_holderLock.TryGetValue(key, out locked) && !_bubbleHolders.Contains(locked) && _crowd.TryHeadPoint(locked, out unused))
                return locked;
            string pick = FrontHolder(club, preferred);
            if (pick != null) _holderLock[key] = pick;
            else _holderLock.Remove(key);
            return pick;
        }

        bool DrawHeadBubble(string id, HeadBubbleKind kind, float now, int index)
        {
            if (_crowd == null || string.IsNullOrEmpty(id)) return false;
            Vector2 head;
            if (!_crowd.TryHeadPoint(id, out head)) return false;
            var bounds = HeadBubbleView.BoundsAt(WorldToChrome(head), now, index);
            _bubbleRects.Add(bounds);
            _bubbleHolders.Add(id);
            NoteBubbleForFocus(id, kind);
            bool tapped = _bubbleView.Draw(bounds, kind, _font);
            if (!tapped && FocusesCamera(kind) && ConsumeFocusTap(id, false)) tapped = true;
            if (tapped) ClearBubbleFocus();
            return tapped;
        }

        static HeadBubbleKind RelationBubbleKind(RelationStage next)
        {
            switch (next)
            {
                case RelationStage.BestFriend: return HeadBubbleKind.BestFriend;
                case RelationStage.Lover: return HeadBubbleKind.Lover;
                case RelationStage.Married: return HeadBubbleKind.Spouse;
                default: return HeadBubbleKind.Friend;
            }
        }

        /// <summary>担当者が画面にいればその人。いなければ、画面にいてアイコンをまだ出していないフロントの誰か。</summary>
        string FrontHolder(Club club, StaffMember preferred)
        {
            Vector2 unused;
            if (preferred != null && !_bubbleHolders.Contains(preferred.Id) && _crowd.TryHeadPoint(preferred.Id, out unused))
                return preferred.Id;
            var front = club != null ? club.Front : null;
            if (front == null) return null;
            string pick = PickFront(front.Secretary) ?? PickFront(front.GeneralManager);
            if (pick != null) return pick;
            var groups = new[] { front.Business, front.Sales, front.PublicRelations, front.Strengthening, front.Academy };
            for (int g = 0; g < groups.Length; g++)
            {
                var list = groups[g];
                if (list == null) continue;
                for (int i = 0; i < list.Length; i++)
                {
                    pick = PickFront(list[i]);
                    if (pick != null) return pick;
                }
            }

            return null;
        }

        string PickFront(StaffMember staff)
        {
            if (staff == null || _bubbleHolders.Contains(staff.Id)) return null;
            Vector2 unused;
            return _crowd.TryHeadPoint(staff.Id, out unused) ? staff.Id : null;
        }

        void OpenSupport(SupportSuggestion suggestion)
        {
            if (suggestion == null) return;
            _supportOffer = suggestion;
            _supportOpen = true;
        }

        void ResolveSupport(SupportChoice choice)
        {
            var suggestion = _supportOffer;
            CloseSupport();
            if (Session == null || suggestion == null) return;
            if (choice == SupportChoice.Accept)
            {
                bool done = Session.AcceptSupport(suggestion);
                if (suggestion.Kind == SupportKind.Facility)
                    _status = done ? "施設をレベルアップしました。" : "施設のレベルアップができませんでした。";
                else
                    _status = done ? "フロントと契約しました。" : "フロントと契約できませんでした。";
            }
            else
            {
                Session.SnoozeSupport(suggestion);
                _status = "提案を見送りました。";
            }

            TryAutoSave();
        }

        void ResolveTraining(TrainingChoice choice, Player picked)
        {
            CloseTraining();
            if (Session == null) return;
            if (choice == TrainingChoice.Accept && picked != null)
            {
                bool done = Session.AcceptTraining(picked);
                _status = done
                    ? picked.Name + " の特訓を始めました（あと" + picked.TrainingDays + "日）。"
                    : "特訓を始められませんでした。";
            }
            else
            {
                Session.DeclineTraining();
                _status = "特訓を見送りました。";
            }

            TryAutoSave();
        }

        void CloseTraining()
        {
            _trainingOpen = false;
            _trainingView.Clear();
        }

        void CloseAwakening()
        {
            _awakeOpen = false;
            _trainingView.Clear();
        }

        /// <summary>潜在スキルが目覚めた選手がいて、メイン画面で何も開いていないとき（フルオートでは出さない）。</summary>
        bool CanOpenAwakening()
        {
            return Session != null
                   && !Session.GameOver
                   && !_fullAuto
                   && _phase == DayPhase.Idle
                   && _dayElapsed < 0f
                   && !_matchScreen
                   && !_supportOpen
                   && !_sponsorOpen && !_trainingOpen && !_awakeOpen
                   && !_dialogs.IsOpen
                   && !_miniEvents.HoldsDay
                   && !_miniEvents.Spotlight
                   && Session.CurrentStory == null
                   && string.IsNullOrEmpty(Session.SeasonNotice)
                   && (Session.PendingAwakening != null || Session.PendingLearnedSkill != null);
        }

        void CloseSupport()
        {
            _supportOpen = false;
            _supportOffer = null;
            _supportView.Clear();
        }

        void DismissMonthReport()
        {
            if (Session != null) Session.DismissMonthReport();
            _growthCursor = 0f;
            _matchScreen = false;
            if (OpenSponsorNotice()) return;

            _phase = DayPhase.Idle;
            _dayElapsed = -1f;
            TryAutoSave();
        }

        /// <summary>収支報告・スポンサー打ち切りをオートで閉じるまでの秒数。打ち切りは営業部の報告が終わるまで待つ。</summary>
        float ReportWaitSeconds()
        {
            float wait = NextSeconds(DayAdvanceSeconds);
            if (_phase == DayPhase.SponsorCut)
                wait = Mathf.Max(wait, MeetingRoomView.SponsorCutDuration + 1.5f);
            return wait;
        }

        void DismissSponsorCut()
        {
            if (Session != null) Session.DismissSponsorCut();
            _growthCursor = 0f;
            _matchScreen = false;

            _phase = DayPhase.Idle;
            _dayElapsed = -1f;
            if (_status != "オートセーブに失敗しました。")
                _status = "スポンサー契約を打ち切りました。";
            TryAutoSave();
        }

        void DrawPersonnelAuto()
        {
            if (_autoPlay && _dayElapsed >= 0f)
                DrawDayGauge(MainGaugeRect, Mathf.Clamp01(_dayElapsed / StorySeconds()));
            DrawAutoButton(MainAutoRect);
            DrawFullAutoButton(MainFullAutoAnchor);
        }

        // 試合後の 3 画面の auto。ゲージ 1557,1017 / 212×30.7、AUTO 1769,988（sponsor と同じ）。
        // 「次へ」（Figma の button_next）はゲージの左 1330,984 に置く。
        static Rect RankingNextRect => ShiftRight(PinBottom(new Rect(1330f, 984f, 210f, 68f)));

        void DrawRankingChrome()
        {
            float wait = NextSeconds(ReviewSeconds);
            DrawDayGauge(SponsorGaugeRect, _autoPlay && _dayElapsed >= 0f ? Mathf.Clamp01(_dayElapsed / wait) : 0f);
            DrawAutoButton(SponsorAutoRect);
            DrawFullAutoButton(SponsorFullAutoAnchor);
            // 版 1.84：AUTO 中も「次へ」を出して押せるようにする（評価・ランキング・開催結果）。
            if (_dialogs.DrawPostMatchNext(RankingNextRect, _font))
                ContinuePostMatch();
        }

        /// <summary>
        /// 版 2.05：試合後の中継のゲージ・AUTO・「次へ」。ゲージはその場面の進み。
        /// 「次へ」で次の場面へ。ほかの場所をタップしたら、インタビューは次の問いへ、ほかは場面の最後へ飛ばす。
        /// </summary>
        void DrawPostShowChrome()
        {
            float length = MatchScreenView.PostShowLength(_postStep);
            DrawDayGauge(SponsorGaugeRect, Mathf.Clamp01(_postTime / length));
            DrawAutoButton(SponsorAutoRect);
            DrawFullAutoButton(SponsorFullAutoAnchor);
            if (_dialogs.DrawPostMatchNext(RankingNextRect, _font))
            {
                ContinuePostMatch();
                return;
            }

            var click = Event.current;
            if (click.type != EventType.MouseUp || click.button != 0) return;
            _postTime = Mathf.Max(_postTime, MatchScreenView.PostShowSkip(_postStep, _postTime));
            click.Use();
        }

        /// <summary>収支報告のゲージ・AUTO・「次へ」（試合後の画面と同じ並び）。</summary>
        void DrawMonthReportChrome()
        {
            float wait = ReportWaitSeconds();
            DrawDayGauge(SponsorGaugeRect, _autoPlay && _dayElapsed >= 0f ? Mathf.Clamp01(_dayElapsed / wait) : 0f);
            DrawAutoButton(SponsorAutoRect);
            DrawFullAutoButton(SponsorFullAutoAnchor);
            // 版 1.84：AUTO 中も「次へ」を出して押せるようにする。
            if (_dialogs.DrawPostMatchNext(RankingNextRect, _font))
                ContinuePostMatch();
        }

        void DrawReviewChrome()
        {
            float wait = _phase == DayPhase.MonthReport || _phase == DayPhase.SponsorCut
                ? ReportWaitSeconds()
                : NextSeconds(ReviewSeconds);
            if (_autoPlay && _dayElapsed >= 0f)
                DrawDayGauge(Mathf.Clamp01(_dayElapsed / wait));
            DrawAutoButton();
            DrawFullAutoButton(AutoButtonRect());
            // 版 1.65 から、上に「次へ」の札を足す代わりに、黄色の札そのものを「次へ」にする。
            DrawDayPill(DayButtonRect, null, 1f, "次へ", null, _autoPlay);

            var click = Event.current;
            if (!_autoPlay && HitsDayButton(MouseInReference()) && click.type == EventType.MouseUp && click.button == 0)
            {
                ContinuePostMatch();
                click.Use();
            }
        }

        static int ClubYear(DateTime date)
        {
            var start = GameSession.SeasonStart;
            int years = date.Year - start.Year;
            if (date.Month < start.Month || (date.Month == start.Month && date.Day < start.Day))
                years--;
            return Math.Max(1, years + 1);
        }

        /// <summary>
        /// OnGUI 中の位置。GUI.matrix 済みの基準座標（1920×1080）なので、逆行列は掛けない。
        /// </summary>
        internal static Vector2 MouseInReference()
        {
            return Event.current.mousePosition;
        }

        /// <summary>
        /// Input.mousePosition（画面左下原点）を、指定した GUI 行列の基準座標へ変換する。
        /// </summary>
        static Vector2 ScreenTo(Matrix4x4 matrix, Vector3 screenBottomLeft)
        {
            var gui = new Vector2(screenBottomLeft.x, Screen.height - screenBottomLeft.y);
            var local = matrix.inverse.MultiplyPoint3x4(gui);
            return new Vector2(local.x, local.y);
        }

        void UpdateViewCamera(float deltaTime)
        {
            bool castPresent = Session != null
                && _crowd != null
                && !Session.IsClosedPeriod(Session.Time.CurrentDate);
            // 友達イベントは、メイン画面が見えているときだけ（操作中でも）割り込ませる。
            bool canShow = !CoveringScreen && !_dialogs.IsOpen;
            if (canShow && castPresent) AdvanceFallbackStoryEpisodes();
            _miniEvents.AutoPlayPending = _fullAuto;
            _miniEvents.SuppressNewEvents = PlayerFixtureToday() != null;
            _miniEvents.DeferStoryToday = StoryDeferredToday();
            _miniEvents.Reserved = _bubbleHolders;
            _miniEvents.Tick(Session, _crowd, castPresent, deltaTime, canShow);
            TickPickups(deltaTime, castPresent && canShow);

            // 版 1.66：喋るだけのミニイベントではカメラを寄せない。寄るのは頭上の吹き出しと、
            // お金・能力の拾えるアイコンが出たキャラだけ。関係イベント（立ち絵の画面）の間は待つ。
            // 3D のメイン画面では自動で寄らず、ピンチ・ホイールで寄り引きする。
            bool use3d = Main3DHook.UseMain3D;
            if (use3d)
            {
                ClearBubbleFocus();
                ReleaseZoomHold();
            }

            Vector2 focus = default;
            bool focusing = canShow && !use3d && TryBubbleFocus(deltaTime, _miniEvents.Spotlight || _miniEvents.HoldsDay, out focus);
            // 画面のタップを吹き出しのタップとみなすのは、注視中のキャラがいるときだけ。
            _focusTapReady = focusing && _viewZoom >= FocusTapZoom;

            // 版 1.94：注視が終わっても、次の注視が決まるか画面タップで引くまで寄ったままにする。
            // 選手がいない期間（オフなど）とフルオートでは寄ったままにしない。
            if (!castPresent || _fullAuto || use3d) ReleaseZoomHold();
            bool holding = !focusing && _zoomHold;
            if (holding)
            {
                // 最後に注視したキャラを追う。
                // 版 1.96：そのキャラが画面（寄っている範囲）の外に出たり、退場し始めたりしたら、
                // 吹き出しが無くても画面に近いほかのキャラへ追い先を替える。誰もいなければ最後の位置で止まる。
                if (canShow && _crowd != null)
                {
                    Vector2 live = default;
                    bool keep = !string.IsNullOrEmpty(_zoomHoldId)
                        && !_crowd.IsLeaving(_zoomHoldId)
                        && _crowd.TryFocusPoint(_zoomHoldId, out live)
                        && InHoldView(live);
                    if (keep)
                    {
                        _zoomHoldPoint = live;
                    }
                    else
                    {
                        string next;
                        if (TryPickHoldTarget(out next, out live))
                        {
                            _zoomHoldId = next;
                            _zoomHoldPoint = live;
                        }
                    }
                }

                focus = _zoomHoldPoint;
            }

            bool follow = focusing || holding;
            if (!_focusTapReady) _focusTapArmed = false;
            // 版 1.68：注視しているキャラは立ち止まり、アイコンは時間切れで消さない（画面が覆われて待っている間も同じ）。
            string held = _hasBubbleFocus ? _bubbleFocus.Id : null;
            if (_crowd != null) _crowd.SetFrozen(held);
            _pickups.HoldId = _hasBubbleFocus && _bubbleFocus.Pickup ? held : null;
            // 版 1.69：注視中・注視待ちがある間は新しいアイコンを出さない。出たアイコンはすぐ注視の番になる。
            _pickups.SpawnPaused = _hasBubbleFocus || _bubbleFocusQueue.Count > 0 || _bubbleFocusLater.Count > 0;

            float want = follow ? 2f : 1f;
            _viewZoom = use3d ? 1f : Mathf.MoveTowards(_viewZoom, want, deltaTime * 1.4f);
            float zoom = Mathf.Max(1f, _viewZoom);
            float viewW = ReferenceWidth / zoom;
            float viewH = ReferenceHeight / zoom;
            float inset = VerticalInset;
            float maxX = Mathf.Max(0f, ReferenceWidth - viewW);
            float minY = -inset / zoom;
            float maxY = ReferenceHeight - (ReferenceHeight - inset) / zoom;
            var desired = Vector2.zero;
            if (follow)
                desired = focus - new Vector2(viewW, viewH) * 0.5f;
            desired.x = Mathf.Clamp(desired.x, 0f, maxX);
            desired.y = Mathf.Clamp(desired.y, minY, maxY);
            float blend = 1f - Mathf.Exp(-6f * deltaTime);
            _viewOrigin = Vector2.Lerp(_viewOrigin, desired, blend);

            _viewOrigin.x = Mathf.Clamp(_viewOrigin.x, 0f, maxX);
            _viewOrigin.y = Mathf.Clamp(_viewOrigin.y, minY, maxY);
            if (_viewZoom <= 1.001f)
            {
                _viewZoom = 1f;
                _viewOrigin = Vector2.zero;
            }
        }

        /// <summary>友達系のイベント（立ち絵の画面）の間は、背景の施設とキャラに触れないようにする（版 1.62）。</summary>
        bool MiniEventBlocksWorld => _miniEvents.Spotlight || _miniEvents.HoldsDay;

        /// <summary>版 1.96：寄っている間（1 倍でないとき）は、キャラの詳細や施設を選べない（タップは引くか吹き出しだけ）。</summary>
        bool ZoomedIn => _viewZoom > 1.001f;

        bool PointerBlocked(Vector2 chrome, Vector2 world)
        {
            if (_dialogs.IsOpen || MiniEventBlocksWorld || ZoomedIn) return true;
            if (EmblemRect.Contains(chrome) || HitsInfoPlate(chrome) || MenuButtonRect.Contains(chrome) || HitsMainDayButton(chrome) || HitsMainAutoButton(chrome) || HitsMainFullAutoButton(chrome))
                return true;
            if (HitsMainDayGauge(chrome)) return true;
            if (HitsSupportCallout(chrome)) return true;
            if (_crowd != null && _crowd.SelectedId != null && DetailRect.Contains(chrome)) return true;
            if (_crowd != null && _crowd.IsPointerBusy(world)) return false;
            return false;
        }

        /// <summary>
        /// キャラクター詳細の開閉と、施設ダイアログの操作は建物クリックへ渡さない。
        /// 判定は HandlePointer が選択を消すより前に行う。
        /// </summary>
        bool ShouldSuppressOwnerOpen(Vector2 chrome, Vector2 world)
        {
            if (_dialogs.IsOpen || MiniEventBlocksWorld || ZoomedIn) return true;
            if (EmblemRect.Contains(chrome) || MenuButtonRect.Contains(chrome) || HitsInfoPlate(chrome) || HitsMainAutoButton(chrome) || HitsMainFullAutoButton(chrome) || HitsMainDayButton(chrome)) return true;
            if (HitsSupportCallout(chrome)) return true;
            if (_crowd == null) return false;
            if (_crowd.IsPointerBusy(world)) return true;
            return _crowd.SelectedId != null;
        }

        /// <summary>
        /// メイン画面でタップしたキャラの詳細。クラブハウスの一覧の左に出している詳細枠と同じもの（版 1.61）。
        /// 事業部には枠の下に「施設のレベルアップを相談する」を出す。
        /// </summary>
        void DrawCharacterDetail(Club club, string id)
        {
            var player = FindPlayer(club, id);
            var staff = player == null ? FindStaff(club, id) : null;
            if (player == null && staff == null) return;

            string action = staff != null && CanConsultBusiness(staff) ? "施設のレベルアップを相談する" : null;
            var rect = DetailRect;
            bool close;
            bool acted;
            _dialogs.DrawMainDetail(Session, _font, club, player, staff, new Vector2(rect.x, rect.y + DetailPanelTop), action, out close, out acted);
            if (close)
            {
                if (_crowd != null) _crowd.ClearSelection();
            }
            else if (acted)
            {
                ConsultBusiness();
            }
        }

        static Player FindPlayer(Club club, string playerId)
        {
            var squad = club.Squad;
            for (int i = 0; i < squad.Count; i++)
            {
                if (squad[i] != null && squad[i].Id == playerId)
                    return squad[i];
            }

            return null;
        }

        static StaffMember FindStaff(Club club, string id)
        {
            var team = club.Team;
            if (team != null)
            {
                var found = MatchStaff(id, team.Manager, team.HeadCoach, team.PhysicalCoach, team.Doctor);
                if (found != null) return found;
                found = MatchStaff(id, team.Coaches) ?? MatchStaff(id, team.Trainers);
                if (found != null) return found;
            }

            var front = club.Front;
            if (front == null) return null;
            var direct = MatchStaff(id, front.Secretary, front.GeneralManager);
            if (direct != null) return direct;
            return MatchStaff(id, front.Strengthening)
                   ?? MatchStaff(id, front.Sales)
                   ?? MatchStaff(id, front.PublicRelations)
                   ?? MatchStaff(id, front.Business)
                   ?? MatchStaff(id, front.Academy);
        }

        static StaffMember MatchStaff(string id, params StaffMember[] staff)
        {
            if (staff == null) return null;
            for (int i = 0; i < staff.Length; i++)
            {
                if (staff[i] != null && staff[i].Id == id)
                    return staff[i];
            }

            return null;
        }

        void DrawPlayerDetail(Player player)
        {
            GUI.color = new Color(0.08f, 0.1f, 0.09f, 0.92f);
            GUI.DrawTexture(DetailRect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            float x = DetailRect.x + 18f;
            float y = DetailRect.y + 14f;
            float w = DetailRect.width - 36f;
            GUI.Label(new Rect(x, y, w - 100f, 40f), player.Name, _titleStyle);
            if (GUI.Button(new Rect(DetailRect.xMax - 110f, y, 92f, 36f), "閉じる", _buttonStyle))
                _crowd.ClearSelection();
            y += 48f;
            GUI.Label(new Rect(x, y, w, 32f), PhaseLabel(player.Phase) + "  " + player.Age + "歳  " + player.PreferredPosition, _bodyStyle);
            y += 34f;
            GUI.Label(new Rect(x, y, w, 32f), player.Rarity + "  /  " + player.Style, _bodyStyle);
            y += 40f;
            GUI.Label(new Rect(x, y, w, 30f), "攻撃  " + player.DisplayOffense.ToString(CultureInfo.InvariantCulture), _smallStyle);
            y += 28f;
            GUI.Label(new Rect(x, y, w, 30f), "守備  " + player.DisplayDefense.ToString(CultureInfo.InvariantCulture), _smallStyle);
            y += 28f;
            GUI.Label(new Rect(x, y, w, 30f), "スタミナ  " + player.DisplayStaminaCurrent.ToString(CultureInfo.InvariantCulture) + " / " + player.DisplayStaminaMax.ToString(CultureInfo.InvariantCulture), _smallStyle);
            y += 28f;
            GUI.Label(new Rect(x, y, w, 30f), "年俸  " + MoneyText.Format(player.AnnualSalary), _smallStyle);
            y += 28f;
            GUI.Label(new Rect(x, y, w, 30f), "月給  " + MoneyText.Format(player.MonthlySalary), _smallStyle);
            y += 28f;
            string condition = "コンディション  " + player.Condition;
            if (player.InjuryDays > 0) condition += "  怪我 " + player.InjuryDays + "日";
            GUI.Label(new Rect(x, y, w, 30f), condition, _smallStyle);
            y += 36f;
            GUI.Label(new Rect(x, y, w, 28f), "適性", _smallStyle);
            y += 28f;
            GUI.Label(new Rect(x, y, w, 120f), FitSummary(player), _smallStyle);
        }

        void DrawStaffDetail(StaffMember staff)
        {
            GUI.color = new Color(0.08f, 0.1f, 0.09f, 0.92f);
            GUI.DrawTexture(DetailRect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            float x = DetailRect.x + 18f;
            float y = DetailRect.y + 14f;
            float w = DetailRect.width - 36f;
            GUI.Label(new Rect(x, y, w - 100f, 40f), staff.Name, _titleStyle);
            if (GUI.Button(new Rect(DetailRect.xMax - 110f, y, 92f, 36f), "閉じる", _buttonStyle))
                _crowd.ClearSelection();
            y += 48f;
            var role = staff.IsFrontOffice
                ? "フロント  " + RoleLabel(staff.FrontRole)
                : "現場  " + TeamRoleLabel(staff.TeamRole);
            GUI.Label(new Rect(x, y, w, 32f), role, _bodyStyle);
            y += 34f;
            GUI.Label(new Rect(x, y, w, 32f), staff.Age + "歳  Lv" + staff.Level, _bodyStyle);
            y += 34f;
            GUI.Label(new Rect(x, y, w, 32f), "年俸  " + MoneyText.Format(staff.AnnualSalary), _bodyStyle);
            y += 40f;
            GUI.Label(new Rect(x, y, w, 220f), StaffNote(staff), _smallStyle);

            // 事業部には、いつでも施設のレベルアップを相談できる。
            if (CanConsultBusiness(staff)
                && GUI.Button(new Rect(x, DetailRect.yMax - 70f, w, 52f), "施設のレベルアップを相談する", _buttonStyle))
                ConsultBusiness();
        }

        bool CanConsultBusiness(StaffMember staff)
        {
            return staff != null
                   && staff.IsFrontOffice
                   && staff.FrontRole == FrontRole.Business
                   && Session != null
                   && !Session.GameOver
                   && !_supportOpen
                   && !_sponsorOpen && !_trainingOpen && !_awakeOpen
                   && !_fullAuto
                   && (_phase == DayPhase.Idle || (_phase == DayPhase.Advancing && !_matchScreen));
        }

        void ConsultBusiness()
        {
            var suggestion = Session.RequestFacilitySupport();
            if (suggestion == null)
            {
                _status = "いまレベルアップを勧められる施設はありません（資金が総年俸を下回らない範囲で勧めます）。";
                return;
            }

            if (_crowd != null) _crowd.ClearSelection();
            OpenSupport(suggestion);
        }

        static string StaffNote(StaffMember staff)
        {
            if (staff.IsFrontOffice)
            {
                switch (staff.FrontRole)
                {
                    case FrontRole.Secretary:
                        return "オーナーを補佐する。事業部やGMがいないときは代わりに提案を持ってくる";
                    case FrontRole.GeneralManager:
                        return "方針  " + PolicyLabel(staff.Policy)
                               + "\nリストから選手とスタッフを獲得し、契約を満了させる";
                    case FrontRole.Strengthening:
                        return "狙う枠  " + GroupLabel(staff.ScoutedGroup)
                               + "\n選手とスタッフの候補をリストアップする";
                    case FrontRole.Sales:
                        return "スポンサーを獲得する。有能なほど契約金が高い";
                    case FrontRole.PublicRelations:
                        return "レベルに応じて、ホームの試合の広告費が決まる";
                    case FrontRole.Business:
                        return "開幕の1週間前にチケット価格を決める\n施設のレベルアップを提案する";
                    default:
                        return "育成費でアカデミー選手を育てる";
                }
            }

            switch (staff.TeamRole)
            {
                case TeamStaffRole.Manager:
                    return "得意システム  " + FormationLabel(staff.FavoriteFormation)
                           + "\n得意戦術  " + StyleLabel(staff.FavoriteStyle)
                           + "\n起用  " + PriorityLabel(staff.LineupPriority)
                           + "\nメンバーと采配を決める。合う選手の練習にバフ";
                case TeamStaffRole.HeadCoach:
                    return "全員の攻撃、守備、スタミナの練習にバフ";
                case TeamStaffRole.Coach:
                    double coachPercent = ClubMath.TrainingBonusPercent(staff.Level);
                    double specialtyPercent = ClubMath.CoachBonusPercent(staff.Level, true);
                    return "担当  " + GroupLabel(staff.ScoutedGroup)
                           + "\n全員の攻撃と守備  " + FormatPercent(coachPercent)
                           + "\n担当ポジション  " + FormatPercent(specialtyPercent);
                case TeamStaffRole.PhysicalCoach:
                    return "全員のスタミナの練習にバフ";
                case TeamStaffRole.Trainer:
                    return "練習後と試合後に、調子の低い選手から順に回復する\n回復量の合計はトレーナーのレベル";
                default:
                    return "怪我の発生と日数を下げる";
            }
        }

        static string PolicyLabel(ReinforcementPolicy policy)
        {
            switch (policy)
            {
                case ReinforcementPolicy.Youth: return "若手重視";
                case ReinforcementPolicy.Manager: return "監督重視";
                default: return "実力重視";
            }
        }

        static string FormatPercent(double percent)
        {
            return "+" + percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        static string GroupLabel(PositionGroup group)
        {
            switch (group)
            {
                case PositionGroup.GK: return "GK";
                case PositionGroup.DF: return "DF";
                case PositionGroup.MF: return "MF";
                default: return "FW";
            }
        }

        static string PriorityLabel(LineupPriority priority)
        {
            return priority == LineupPriority.Condition ? "コンディション優先" : "パラメータ優先";
        }

        static string StyleLabel(PlayingStyle style)
        {
            switch (style)
            {
                case PlayingStyle.Possession: return "ポゼッション";
                case PlayingStyle.Counter: return "カウンター";
                case PlayingStyle.HighPress: return "ハイプレス";
                case PlayingStyle.Direct: return "ダイレクト";
                default: return "バランス";
            }
        }

        static string FormationLabel(FormationType formation)
        {
            return FormationCatalog.Get(formation).DisplayName;
        }

        static string TeamRoleLabel(TeamStaffRole role)
        {
            switch (role)
            {
                case TeamStaffRole.Manager: return "監督";
                case TeamStaffRole.HeadCoach: return "ヘッドコーチ";
                case TeamStaffRole.Coach: return "コーチ";
                case TeamStaffRole.PhysicalCoach: return "フィジカルコーチ";
                case TeamStaffRole.Trainer: return "トレーナー";
                default: return "ドクター";
            }
        }

        static string PhaseLabel(GrowthPhase phase)
        {
            switch (phase)
            {
                case GrowthPhase.Youth: return "若手";
                case GrowthPhase.Prime: return "全盛期";
                default: return "ベテラン";
            }
        }

        static string FitSummary(Player player)
        {
            var text = "";
            foreach (Position position in System.Enum.GetValues(typeof(Position)))
            {
                var fit = player.SuitabilityAt(position);
                if (fit < Suitability.Good) continue;
                if (text.Length > 0) text += "  ";
                text += position + (fit == Suitability.Excellent ? "◎" : "○");
            }

            return text.Length == 0 ? "なし" : text;
        }

        void AdvanceOneDay()
        {
            _matchDayWait = -1f;
            Main3DHook.SquadExitToStadium = false;
            var fixtures = Session.AdvanceDay();
            var club = Session.PlayerClub;
            if (fixtures.Count == 0)
            {
                _status = "この日は試合なし。";
            }
            else
            {
                _status = fixtures.Count + "試合を消化。";
                for (int i = 0; i < fixtures.Count; i++)
                {
                    var f = fixtures[i];
                    if (f.Home != club && f.Away != club) continue;
                    _status = FormatFixture(f);
                    break;
                }
            }

            if (!GameSaveStore.Write(Session))
                _status = "オートセーブに失敗しました。";
            else if (!string.IsNullOrEmpty(Session.SeasonNotice))
                _status = Session.SeasonNotice;
        }

        static string FormatFixture(Fixture fixture)
        {
            if (fixture.Result == null) return fixture.Home.Name + " vs " + fixture.Away.Name;
            var kind = fixture.IsLeague ? "リーグ" : "カップ";
            string pk = fixture.Result.DecidedByPenalty ? "（" + fixture.Result.PenaltyText(fixture.Home) + "）" : "";
            return kind + " " + fixture.Home.Name + " " + fixture.Result.HomeGoals
                   + " - " + fixture.Result.AwayGoals + pk + " " + fixture.Away.Name;
        }

        static string RoleLabel(FrontRole role)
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

        void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            var platePad = new RectOffset(0, 0, 0, 0);
            _plateLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = platePad,
                margin = platePad,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                normal = { textColor = Color.white }
            };
            _plateLabelLeft = new GUIStyle(_plateLabelStyle) { alignment = TextAnchor.MiddleLeft };
            _plateLabelRight = new GUIStyle(_plateLabelStyle) { alignment = TextAnchor.MiddleRight };
            _plateValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = platePad,
                margin = platePad,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                richText = true,
                normal = { textColor = Color.white }
            };
            _noticeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                normal = { textColor = Color.white }
            };
            _dayButtonStyle = new GUIStyle(GUIStyle.none)
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.16f, 0.15f, 0.12f, 1f) }
            };
            var gameDayPad = new RectOffset(0, 0, 0, 0);
            _gameDayTitleStyle = new GUIStyle(GUIStyle.none)
            {
                fontSize = 40,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft,
                padding = gameDayPad,
                margin = gameDayPad,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                normal = { textColor = GameDayTextColor }
            };
            _gameDaySubtitleStyle = new GUIStyle(GUIStyle.none)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft,
                padding = gameDayPad,
                margin = gameDayPad,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                normal = { textColor = GameDayTextColor }
            };
            _volumeLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                normal = { textColor = Color.white }
            };
            _circleTex = MakeRounded(156, 156, 78f);
            if (_font != null)
            {
                _titleStyle.font = _font;
                _bodyStyle.font = _font;
                _smallStyle.font = _font;
                _buttonStyle.font = _font;
                _plateLabelStyle.font = _font;
                _plateLabelLeft.font = _font;
                _plateLabelRight.font = _font;
                _plateValueStyle.font = _font;
                _noticeStyle.font = _font;
                _dayButtonStyle.font = _font;
                _gameDayTitleStyle.font = _font;
                _gameDaySubtitleStyle.font = _font;
                _volumeLabelStyle.font = _font;
            }
        }

        static Texture2D MakeRounded(int width, int height, float radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float innerX = halfW - radius;
            float innerY = halfH - radius;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f - halfW;
                    float py = y + 0.5f - halfH;
                    float qx = Mathf.Abs(px) - innerX;
                    float qy = Mathf.Abs(py) - innerY;
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float dist = outside + inside - radius;
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.6f - dist) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

    }
}
