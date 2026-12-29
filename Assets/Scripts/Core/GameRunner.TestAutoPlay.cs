using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SoccerClub.Competition;
using SoccerClub.Data;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// テスト自動プレイ（開発ビルドだけ）。スマホの実機で長時間、勝手に日送りと画面めぐりを続けて、
    /// エラー・止まった所・おかしな数字・重さ・メモリの増え方を記録する（記録は TestAutoPlayReport）。
    /// 遊ぶ間の読み書きは別のセーブ（GameSaveStore.RedirectFileName）で行い、終わったら本番のセーブを読み直す。
    /// ゲーム本編の乱数は使わない。選ぶときの乱数の種は log.txt に残す。
    /// </summary>
    public sealed partial class GameRunner
    {
        const string TestSaveFile = "soccerclub-save-test.json";
        const string TheaterRecentPrefKey = "theater_recent"; // TheaterStage の「最近見た台本」。終わったら元に戻す
        const int TestTourEveryDays = 7;       // ゲームの中の日数
        const int TestShowEveryMatches = 5;    // この試合数に 1 回、演出を飛ばさずに見せる
        const int TestTheatersPerTour = 2;
        const float TestTourStepSeconds = 2.2f;
        const float TestStallSeconds = 60f;
        const float TestTheaterStallSeconds = 240f;
        const float TestStopLimitSeconds = 120f;
        const float TestHoldToStopSeconds = 1.5f;
        const float TestMaxFrameSeconds = 1f;  // 裏から戻った直後の長いコマを数えない
        const float TestHitchSeconds = 0.5f;
        const float TestLowBattery = 0.15f;

        sealed class TestRun
        {
            public TestAutoPlayReport Report;
            public System.Random Rng;
            public int Seed;
            public float Limit;                // 秒。0 なら止めるまで
            public float Elapsed;
            public DateTime StartedAt;
            public DateTime Date;
            public int Days;
            public int Matches;
            public int Shows;
            public int Tours;
            public int Bankrupts;
            public bool Full = true;           // その日はフルオートで進める
            public bool Stopping;
            public bool Stuck;                 // 元のセーブに戻せず、起動し直しを待っている
            public string StopReason;
            public float StopWait;
            public uint RealSaveHash;
            public string RecentScripts;

            // 画面めぐり
            public List<Func<string>> Tour;
            public int TourIndex;
            public float TourTime;
            public string TourName;
            public bool TourShot;
            public int TheatersLeft;
            public int NextTourDay = 1;
            public int ScriptCursor;

            // 見た目レビュー（GameRunner.TestReview.cs）
            public bool IsReview;
            public List<ReviewStep> Review;    // 全部回ったら null
            public int ReviewIndex;
            public bool ReviewActive;
            public string ReviewName;
            public float ReviewTime;
            public float ReviewNextShot;
            public int ReviewTaken;
            public float ReviewDaysFrom;
            public bool ReviewSawMatch;

            // 見せる日の画像とイベント
            public string Screen;
            public float ScreenTime;
            public float NextShotAt;
            public float EventWait;
            public float PopupWait;
            public string Popup;

            // 止まった所の見張り
            public int Signature;
            public float SignatureTime;
            public int Recoveries;
            public float Heartbeat;
            public float Second;

            // 重さとメモリ
            public readonly List<float> Frames = new List<float>(4096);
            public float PerfTime;
            public int SkipFrames;
            public int Hitches;
            public float WorstFrame;
            public readonly List<long> Memory = new List<long>();
        }

        struct TestLog
        {
            public string Text;
            public string Stack;
            public LogType Type;
        }

        sealed class TestScript
        {
            public string Id;
            public string Condition;
            public string Set;
        }

        TestRun _test;
        readonly List<TestLog> _testLogs = new List<TestLog>();
        readonly object _testLogLock = new object();
        readonly Queue<string> _testShots = new Queue<string>();
        bool _testShooting;
        float _testShootTime;
        float _testHold;
        string _testNotice;
        float _testNoticeLeft;
        List<TestScript> _testScripts;
        GUIStyle _testBadgeStyle;

        /// <summary>テスト自動プレイが動いているか。</summary>
        public bool TestAutoPlayRunning => _test != null;

        // ---- 始める・終わる ----

        void SetupTestAutoPlayMenu()
        {
            if (!Debug.isDebugBuild) return;
            var color = new Color(0.62f, 0.24f, 0.24f, 1f);
            _debugMenu.Add("テスト自動プレイ", "見た目レビュー（画面だけ・約10分）", color, () => StartTestReview(ReviewTheaters.None));
            _debugMenu.Add("テスト自動プレイ", "見た目レビュー（劇も・約30分）", color, () => StartTestReview(ReviewTheaters.OnePerSet));
            _debugMenu.Add("テスト自動プレイ", "見た目レビュー（劇を全部）", color, () => StartTestReview(ReviewTheaters.All));
            _debugMenu.Add("テスト自動プレイ", "始める（1時間）", color, () => StartTestAutoPlay(3600f));
            _debugMenu.Add("テスト自動プレイ", "始める（8時間）", color, () => StartTestAutoPlay(8f * 3600f));
            _debugMenu.Add("テスト自動プレイ", "始める（止めるまで）", color, () => StartTestAutoPlay(0f));
            _debugMenu.Add("テスト自動プレイ", "テスト結果", color, OpenTestResults);
            string note = TestAutoPlayReport.TakeInterrupted();
            if (note != null) ShowTestNotice(note);
            GameSaveStore.RedirectFileName = TestSaveFile;
            GameSaveStore.Delete(); // 途中で落ちたときに残ったテスト用のセーブ
            GameSaveStore.RedirectFileName = null;
        }

        static string TestSavePath(string name) => Path.Combine(Application.persistentDataPath, name);

        /// <summary>limitSeconds が 0 なら、止めるまで続ける。</summary>
        public bool StartTestAutoPlay(float limitSeconds)
        {
            if (!Debug.isDebugBuild || _test != null || Session == null || Session.GameOver || !DebugMenuUsable) return false;
            if (TheaterPlaying || AdvPreviewOpen || _miniEvents.HoldsDay) return false;
            if (!GameSaveStore.Write(Session)) return false; // 本番のセーブを最新にしてから始める

            var run = new TestRun();
            try
            {
                run.Report = TestAutoPlayReport.Begin(DateTime.Now);
                run.RealSaveHash = TestFileHash(TestSavePath(GameSaveStore.FileName));
            }
            catch (Exception e)
            {
                Debug.LogWarning("テスト自動プレイを始められません: " + e.Message);
                return false;
            }

            GameSaveStore.RedirectFileName = TestSaveFile;
            if (!GameSaveStore.Write(Session))
            {
                GameSaveStore.RedirectFileName = null;
                return false;
            }

            run.Seed = Environment.TickCount;
            run.Rng = new System.Random(run.Seed);
            run.Limit = limitSeconds;
            run.StartedAt = DateTime.Now;
            run.Date = Session.Time.CurrentDate;
            run.RecentScripts = PlayerPrefs.GetString(TheaterRecentPrefKey, "");
            run.Report.CopySave(TestSavePath(TestSaveFile), "save_start.json");
            run.Report.Log("始めた。版 " + Application.version + "、乱数の種 " + run.Seed + "、長さ " + (limitSeconds > 0f ? limitSeconds / 3600f + " 時間" : "止めるまで"));
            run.Report.Log("端末 " + SystemInfo.deviceModel + " / " + SystemInfo.operatingSystem + " / メモリ " + SystemInfo.systemMemorySize + "MB / 画面 " + Screen.width + "×" + Screen.height);
            run.Report.Perf("\uFEFF経過秒,日付,場面,平均fps,1%low,最遅ms,引っかかり,使用メモリMB,確保メモリMB,C#メモリMB,電池%");
            _test = run;
            UiReview.Enabled = true;
            _testHold = 0f;
            _testNoticeLeft = 0f;
            _testShots.Clear();
            lock (_testLogLock) _testLogs.Clear();
            Application.logMessageReceivedThreaded += OnTestLog;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _dialogs.Close();
            if (_crowd != null) _crowd.ClearSelection();
            run.Report.Heartbeat(TestWhere());
            return true;
        }

        public void StopTestAutoPlay(string reason)
        {
            if (_test == null || _test.Stopping) return;
            _test.Stopping = true;
            _test.StopReason = reason;
            _test.StopWait = 0f;
            _test.Report.Log("止める：" + reason);
        }

        /// <summary>劇などの途中では戻さない（終わったときの続きの処理が、本番のデータに入ってしまうため）。</summary>
        void TickTestStop(float delta)
        {
            var run = _test;
            run.StopWait += delta;
            bool busy = TheaterPlaying || _championsOpen || _miniEvents.HoldsDay || _testShooting;
            if (busy && run.StopWait < TestStopLimitSeconds) return;

            if (busy)
            {
                run.Stuck = true;
                run.StopReason += "（画面が終わらず、元のセーブに戻せなかった。アプリを起動し直すと元に戻る）";
                EndTestRecord();
                return;
            }

            EndTestRecord();
            _test = null;
            ClearTestLeftovers();
            GameSaveStore.Delete(); // テスト用のセーブ（まだ RedirectFileName を向いている）
            GameSaveStore.RedirectFileName = null;
            GameSession restored;
            if (!GameSaveStore.TryRead(out restored))
            {
                // 読めないときに本番のセーブへ書かないよう、向き先をテスト用に戻しておく
                GameSaveStore.RedirectFileName = TestSaveFile;
                _test = run;
                run.Stuck = true;
                Debug.LogError("テスト自動プレイ: 元のセーブを読めませんでした。アプリを起動し直してください。");
                return;
            }

            AttachSession(restored);
            _status = "テスト自動プレイを終えて、元のデータに戻しました。";
            ShowTestNotice("テスト自動プレイを終えました（" + run.StopReason + "）。見つけたこと " + run.Report.IssueKinds + " 種類。元のデータに戻しました。");
        }

        /// <summary>今の画面の途中の状態を全部捨てる。</summary>
        void ClearTestLeftovers()
        {
            _theaterShown = false;
            _theaterSeason = false;
            _theaterAward = false;
            _theaterBuilt = BuiltTheater.None;
            _cutTheaterPending = false;
            _theaterFriendA = null;
            _theaterFriendB = null;
            _theaterStoryA = null;
            _theaterStoryB = null;
            _locker = null;
            _meetingClock = false;
            CloseChampions();
            _meeting.Clear();
            _opponentSheet = null;
            CloseTraining();
            CloseAwakening();
            ClearBubbleFocus();
            ResetRunState();
        }

        void EndTestRecord()
        {
            Application.logMessageReceivedThreaded -= OnTestLog;
            UiReview.Enabled = false;
            Scene3DCheck.Clear();
            RestoreReviewWorld();
            DrainTestLogs();
            _testShots.Clear();
            var run = _test;
            bool untouched = TestFileHash(TestSavePath(GameSaveStore.FileName)) == run.RealSaveHash;
            if (!untouched) AddTestIssue("セーブ", "real-save", "テスト中に本番のセーブが変わった", "", false);
            run.Report.Log("本番のセーブ：" + (untouched ? "変わっていない" : "変わっている"));
            run.Report.WriteSummary(TestSummary(run.StopReason));
            TestAutoPlayReport.ClearHeartbeat();
            PlayerPrefs.SetString(TheaterRecentPrefKey, run.RecentScripts);
            PlayerPrefs.Save();
        }

        void QuitTestAutoPlay()
        {
            if (_test == null || _test.Stuck) return;
            _test.StopReason = _test.StopReason ?? "アプリを閉じた";
            EndTestRecord();
            _test = null;
        }

        void NoteTestAutoPlayPause(bool paused)
        {
            if (_test == null || _test.Stuck) return;
            _test.Report.Log(paused ? "アプリが裏に回った" : "アプリが前に戻った");
            _test.Report.Flush();
            _test.Report.Heartbeat(TestWhere() + (paused ? TestAutoPlayReport.PausedMark : ""));
            _test.SkipFrames = 5;
        }

        static uint TestFileHash(string path)
        {
            uint hash = 2166136261;
            if (!File.Exists(path)) return 0;
            var bytes = File.ReadAllBytes(path);
            unchecked
            {
                for (int i = 0; i < bytes.Length; i++) hash = (hash ^ bytes[i]) * 16777619;
            }

            return hash;
        }

        // ---- 毎フレーム ----

        void LateUpdate()
        {
            if (_testNoticeLeft > 0f && !_title.Active) _testNoticeLeft -= UnityEngine.Time.unscaledDeltaTime;
            if (_test == null || _test.Stuck) return;
            try
            {
                TickTestAutoPlay();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (_test != null) StopTestAutoPlay("テスト自動プレイ自身のエラー：" + e.Message);
            }
        }

        void TickTestAutoPlay()
        {
            var run = _test;
            float frame = UnityEngine.Time.unscaledDeltaTime;
            float delta = Mathf.Min(frame, TestMaxFrameSeconds);
            run.Elapsed += delta;
            UiReview.BeginFrame();
            DrainTestLogs();
            TickTestPerf(run, frame, delta);
            TickTestShots(delta);
            TickTestHold(delta);
            TickTestMark();

            if (!run.Stopping && Session != null && !Session.GameOver && Session.Time.CurrentDate != run.Date) OnTestNewDay();

            // AUTO を続ける。画面めぐりの間は日を進めない（劇は AUTO でないとセリフが進まない）。
            // 試合の無い日の終わりは、AUTO のままだと同じフレームで次の日が始まるので、いったん切って、見せる日かどうかを決めてから進める。
            bool touring = run.Tour != null;
            bool dayRunning = _phase == DayPhase.Advancing && !_matchScreen;
            bool tourDue = !run.Stopping && run.Days >= run.NextTourDay && _phase == DayPhase.Idle && Session != null && Session.CurrentStory == null;
            bool reviewing = run.Review != null && !run.Stopping;
            _autoPlay = reviewing ? ReviewAutoPlay(run, dayRunning) : TheaterPlaying || !(touring || dayRunning || tourDue);
            _fullAuto = run.Full && !touring && !reviewing;

            if (!run.Stopping)
            {
                if (run.Limit > 0f && run.Elapsed >= run.Limit) StopTestAutoPlay("決めた時間が過ぎた");
                else if (SystemInfo.batteryStatus == BatteryStatus.Discharging && SystemInfo.batteryLevel >= 0f && SystemInfo.batteryLevel < TestLowBattery)
                    StopTestAutoPlay("充電していなくて、電池が 15% を切った");
                else if (_bootError != null) StopTestAutoPlay("ゲームを始められなくなった");
            }

            if (run.Stopping)
            {
                if (run.Tour != null) EndTestTour();
                ResolveTestPopups(delta);
                TickTestStop(delta);
                return;
            }

            if (Session == null) return;
            run.Heartbeat += delta;
            if (run.Heartbeat >= 10f)
            {
                run.Heartbeat = 0f;
                run.Report.Heartbeat(TestWhere());
                run.Report.Flush();
            }

            if (Session.GameOver && !TheaterPlaying && !_championsOpen)
            {
                RestartTestClub();
                return;
            }

            ResolveTestPopups(delta);
            if (run.Review != null) TickTestReview(delta);
            else if (run.Tour != null) TickTestTour(delta);
            else
            {
                if (!run.Full)
                {
                    TickTestShowShots(delta);
                    TickTestEvents(delta);
                }

                if (run.IsReview) TickReviewDays();
                else if (run.Days >= run.NextTourDay && TestMainIdle) BeginTestTour();
            }

            run.Second += delta;
            if (run.Second >= 0.5f)
            {
                CheckTestStall(run.Second);
                run.Second = 0f;
            }
        }

        bool TestMainIdle =>
            Session != null && !Session.GameOver && _phase == DayPhase.Idle && _dayElapsed < 0f && !CoveringScreen && !TheaterPlaying
            && !_championsOpen && !_dialogs.IsOpen && !_miniEvents.HoldsDay && !_miniEvents.Spotlight && Session.CurrentStory == null;

        void OnTestNewDay()
        {
            var run = _test;
            run.Date = Session.Time.CurrentDate;
            run.Days++;
            run.Recoveries = 0;
            CheckTestNumbers();
            if (PlayerFixtureToday() != null)
            {
                run.Matches++;
                run.Full = run.Matches % TestShowEveryMatches != 1; // 1 試合目から見せる
            }
            else
            {
                // 試合の無い日も 4 日に 1 日は、吹き出しのイベントを開いて見る
                run.Full = run.Rng.Next(4) != 0;
            }

            if (run.IsReview) run.Full = ReviewDayIsFull();
            if (!run.Full) run.Shows++;
            run.EventWait = 0f;
        }

        void RestartTestClub()
        {
            var run = _test;
            run.Bankrupts++;
            int index = run.Rng.Next(LeagueService.TeamCount);
            run.Report.Log("資金が尽きてゲームオーバー（" + TestWhere() + "）。クラブ " + index + " で、はじめからやり直す");
            ClearTestLeftovers();
            BeginGame(index);
            if (Session != null) run.Date = Session.Time.CurrentDate;
        }

        // ---- 選ぶ画面とイベント ----

        /// <summary>開いている選ぶ画面を、少し見せてからランダムに決める。</summary>
        void ResolveTestPopups(float delta)
        {
            var run = _test;
            if (Session == null) return;
            string popup = TheaterPlaying ? (Main3DHook.Theater.AwaitingChoice ? "劇の選択" : null)
                : _supportOpen ? "提案"
                : _sponsorOpen ? "スポンサー"
                : _trainingOpen ? "特訓"
                : _awakeOpen ? "目覚め"
                : _phase == DayPhase.Story && !_fullAuto && NegotiationShowing(_dayElapsed) ? "交渉" + (Session.CurrentStory != null ? Session.CurrentStory.Round : 0)
                : null;
            if (popup != run.Popup)
            {
                run.Popup = popup;
                run.PopupWait = 0f;
            }

            if (popup == null) return;
            run.PopupWait += delta;
            float wait = popup == "目覚め" ? 5f : 2.5f;
            if (run.PopupWait < wait) return;
            run.PopupWait = 0f;
            bool yes = run.Rng.Next(5) != 0; // 8 割は受ける
            if (popup == "劇の選択")
            {
                // 今のところ、選ぶ劇はスポンサーの契約だけ（StartSponsorOfferTheater）
                if (Session.HasSponsorOffer)
                {
                    if (yes) AcceptSponsorOffer();
                    else DeclineSponsorOffer();
                }

                Main3DHook.Theater.Choose(new List<TheaterCommand>
                {
                    new TheaterCommand("A", "動き", yes ? "跳ねる" : "うなずく"),
                    new TheaterCommand("", "結果", "", yes ? "（テスト）契約した。" : "（テスト）見送った。")
                });
            }
            else if (popup == "提案") ResolveSupport(yes ? SupportChoice.Accept : SupportChoice.Cancel);
            else if (popup == "スポンサー")
            {
                if (yes) AcceptSponsorOffer();
                else DeclineSponsorOffer();
            }
            else if (popup == "特訓")
            {
                var proposal = Session.CurrentTrainingProposal;
                var candidates = proposal != null ? Session.TrainingCandidates(proposal) : null;
                Player picked = yes && candidates != null && candidates.Count > 0 ? candidates[run.Rng.Next(candidates.Count)].Player : null;
                ResolveTraining(picked != null ? TrainingChoice.Accept : TrainingChoice.Decline, picked);
            }
            else if (popup == "目覚め")
            {
                if (Session.PendingAwakening != null) Session.DismissAwakening();
                else if (Session.PendingLearnedSkill != null) Session.DismissLearnedSkill();
                CloseAwakening(); // まだ残っていれば、CanOpenAwakening がもう一度開く
                TryAutoSave();
            }
            else ChooseTestNegotiation(run);

            run.Report.Log(popup + "：" + (yes ? "受ける" : "見送る"));
        }

        void ChooseTestNegotiation(TestRun run)
        {
            var usable = new List<NegotiationOption>();
            var choices = Session.NegotiationChoices();
            string reason;
            for (int i = 0; i < choices.Count; i++)
                if (Session.NegotiationUsable(choices[i], out reason)) usable.Add(choices[i]);
            if (usable.Count == 0) Session.EndNegotiation();
            else Session.ChooseNegotiation(usable[run.Rng.Next(usable.Count)].Id);
            _negotiationWait = 0f;
            _negotiationDetail = false;
            _meetingSuccess = PredictedMeetingOutcome();
        }

        /// <summary>見せる日は、頭の上の吹き出しをタップしたことにしてイベントを開く（DrawSupportCallout と同じ順と条件）。</summary>
        void TickTestEvents(float delta)
        {
            var run = _test;
            if (!HeadBubblesVisible || TheaterPlaying || AdvPreviewOpen || _crowd == null || Session.IsClosedPeriod(Session.Time.CurrentDate))
            {
                run.EventWait = 0f;
                return;
            }

            run.EventWait += delta;
            if (run.EventWait < 3f) return;
            run.EventWait = 0f;
            _crowd.ClearSelection();
            var suggestion = Session.CurrentSupport;
            if (suggestion != null)
            {
                OpenSupport(suggestion);
                return;
            }

            if (Session.HasSponsorOffer)
            {
                OpenSponsorOffer();
                return;
            }

            var training = Session.CurrentTrainingProposal;
            if (training != null && Session.TrainingCoach(training) != null)
            {
                _trainingOpen = true;
                return;
            }

            if (PlayerFixtureToday() != null) return;
            if (!StoryDeferredToday() && Session.ReadyStory() != null && _miniEvents.PlayReadyStory(Session, _crowd)) return;
            if (Session.PendingRelation != null && _miniEvents.PlayPendingRelation(Session, _crowd)) return;
            if (Session.TodayExtraPractice != null && _miniEvents.ExtraPracticeOffered(Session) && _miniEvents.PlayExtraPractice(Session, _crowd)) return;
            if (Session.TodayDailyTalk != null && _miniEvents.DailyTalkOffered(Session)) _miniEvents.PlayDailyTalk(Session, _crowd);
        }

        // ---- 画面めぐり ----

        void BeginTestTour()
        {
            var run = _test;
            run.NextTourDay = run.Days + TestTourEveryDays;
            run.Tours++;
            run.TourIndex = -1;
            run.TourTime = 0f;
            run.TourName = null;
            run.TheatersLeft = TestTheatersPerTour;
            run.Report.Log("画面めぐり " + run.Tours + " 回目（" + TestDate() + "）");
            run.Tour = TestTourSteps();
            _autoPlay = false;
            _fullAuto = false;
        }

        /// <summary>めぐる画面。それぞれ、開いて名前を返す。</summary>
        List<Func<string>> TestTourSteps()
        {
            var steps = new List<Func<string>>();
            steps.Add(() => { _dialogs.Open(ClubDialogView.Kind.Menu); return "menu"; });
            for (int i = 0; i < ClubDialogView.TestStadiumPages; i++)
            {
                int page = i;
                steps.Add(() => _dialogs.TestShowStadium(page));
            }

            steps.Add(() => { _dialogs.Open(ClubDialogView.Kind.Training); return "training"; });
            for (int i = 0; i < ClubDialogView.TestClubhousePages; i++)
            {
                int page = i;
                steps.Add(() => _dialogs.TestShowClubhouse(page));
            }

            for (int i = 0; i < 3; i++)
            {
                int sub = i;
                steps.Add(() =>
                {
                    _dialogs.TestShowClubhouse(0);
                    _dialogs.TestSelectPlayer(RandomTestPlayer(null), sub);
                    return "player_detail_" + sub;
                });
            }

            steps.Add(() =>
            {
                _dialogs.Close();
                if (_crowd == null || Session.IsClosedPeriod(Session.Time.CurrentDate)) return "main_closed";
                var ids = new List<string>();
                _crowd.CopyVisibleIds(ids);
                if (ids.Count == 0) return "main";
                _crowd.Select(ids[_test.Rng.Next(ids.Count)]);
                return "main_detail";
            });
            steps.Add(() =>
            {
                if (_crowd != null) _crowd.ClearSelection();
                return "main";
            });
            return steps;
        }

        void TickTestTour(float delta)
        {
            var run = _test;
            if (TheaterPlaying)
            {
                run.TourTime += delta;
                if (run.TourTime >= 6f)
                {
                    run.TourTime = 0f;
                    _testShots.Enqueue(run.Report.ScreenShotPath(run.TourName));
                }

                return;
            }

            // めぐっている間に、ほかの画面（試合など）が始まったらやめる
            if (CoveringScreen || _championsOpen)
            {
                EndTestTour();
                return;
            }

            run.TourTime += delta;
            if (run.TourName != null && !run.TourShot && run.TourTime >= TestTourStepSeconds)
            {
                run.TourShot = true;
                _testShots.Enqueue(run.Report.ScreenShotPath(run.TourName));
                return;
            }

            if (run.TourName != null && (_testShooting || _testShots.Count > 0 || !run.TourShot)) return;
            run.TourIndex++;
            run.TourTime = 0f;
            run.TourShot = false;
            if (run.TourIndex < run.Tour.Count)
            {
                run.TourName = run.Tour[run.TourIndex]();
                return;
            }

            if (run.TheatersLeft > 0)
            {
                run.TheatersLeft--;
                string script;
                if (StartTestTheater(out script))
                {
                    run.TourName = "theater_" + script;
                    run.TourShot = true;
                    return;
                }
            }

            run.TourShot = true; // 始められなかった分は飛ばす
            if (run.TheatersLeft > 0) return;
            EndTestTour();
        }

        void EndTestTour()
        {
            _test.Tour = null;
            _test.TourName = null;
            _dialogs.Close();
            if (_crowd != null) _crowd.ClearSelection();
        }

        /// <summary>台本を順番に 1 本。見るだけで、親密度などは変えない。役は 18 歳以上から、台本の条件（異性・同性）に合う 2 人。</summary>
        bool StartTestTheater(out string id)
        {
            id = null;
            var run = _test;
            if (_testScripts == null) _testScripts = LoadTestScripts();
            if (_testScripts.Count == 0 || Main3DHook.Theater == null) return false;
            var script = _testScripts[run.ScriptCursor++ % _testScripts.Count];
            id = script.Id;
            return PlayTestScript(script);
        }

        bool PlayTestScript(TestScript script)
        {
            if (Main3DHook.Theater == null) return false;
            var run = _test;
            string id = script.Id;
            var a = RandomTestPlayer(p => p.Age >= 18);
            if (a == null) return false;
            var b = RandomTestPlayer(p => p.Age >= 18 && p != a
                && (script.Condition != "異性" || p.Gender != a.Gender)
                && (script.Condition != "同性" || p.Gender == a.Gender));
            if (b == null) return false;
            run.Report.Log("劇 " + id + "（" + a.Name + "・" + b.Name + "）");
            if (StartTheater(TheaterKind.Daily, null, a.Id, b.Id, null, id)) return true;
            if (AvatarPhotos.WantsMain3D())
                AddTestIssue("劇", "theater-start:" + id, "劇を始められない：" + id, a.Name + "・" + b.Name, false);
            return false;
        }

        static List<TestScript> LoadTestScripts()
        {
            var list = new List<TestScript>();
            var asset = Resources.Load<TextAsset>("Theater/TheaterScripts");
            if (asset == null) return list;
            var lines = asset.text.Split('\n');
            var header = SplitCsvRow(lines[0].TrimStart('\uFEFF').TrimEnd('\r'));
            int idCol = Array.IndexOf(header, "script_id");
            int conditionCol = Array.IndexOf(header, "condition");
            int setCol = Array.IndexOf(header, "set");
            if (idCol < 0) return list;
            var seen = new HashSet<string>();
            for (int i = 1; i < lines.Length; i++)
            {
                var cols = SplitCsvRow(lines[i].TrimEnd('\r'));
                if (cols.Length <= idCol) continue;
                string id = cols[idCol].Trim();
                if (id.Length == 0 || !seen.Add(id) || !Main3DHook.Theater.HasScript(id)) continue;
                list.Add(new TestScript { Id = id, Condition = conditionCol >= 0 && cols.Length > conditionCol ? cols[conditionCol].Trim() : "", Set = setCol >= 0 && cols.Length > setCol ? cols[setCol].Trim() : "" });
            }

            return list;
        }

        Player RandomTestPlayer(Predicate<Player> fits)
        {
            var squad = Session.PlayerClub.Squad;
            var list = new List<Player>();
            for (int i = 0; i < squad.Count; i++)
                if (squad[i] != null && (fits == null || fits(squad[i]))) list.Add(squad[i]);
            return list.Count == 0 ? null : list[_test.Rng.Next(list.Count)];
        }

        // ---- 画像 ----

        /// <summary>今見えている画面の名前。見せる日の画像と、記録に使う。</summary>
        string TestScreenName()
        {
            if (TheaterPlaying) return _theaterBuilt != BuiltTheater.None ? "theater_" + _theaterBuilt : _theaterAward ? "award" : "theater";
            if (_championsOpen) return "champions";
            if (_supportOpen) return "support";
            if (_sponsorOpen) return "sponsor_offer";
            if (_trainingOpen) return "training_proposal";
            if (_awakeOpen) return "awakening";
            if (_miniEvents.Spotlight) return "mini_event";
            if (_dialogs.IsOpen) return "dialog_" + _dialogs.Current;
            switch (_phase)
            {
                case DayPhase.Lineup: return "opening_" + Mathf.FloorToInt(_openingTime / 3.5f);
                case DayPhase.Stats: return "post_" + _postStep;
                case DayPhase.Advancing: return _matchScreen ? "match" : "main";
                case DayPhase.Idle: return "main";
                case DayPhase.Story: return "story_" + (Session != null && Session.CurrentStory != null ? Session.CurrentStory.Kind.ToString() : "");
                default: return _phase.ToString();
            }
        }

        void TickTestShowShots(float delta)
        {
            var run = _test;
            string screen = TestScreenName();
            if (screen != run.Screen)
            {
                run.Screen = screen;
                run.ScreenTime = 0f;
                run.NextShotAt = 1.5f;
            }

            run.ScreenTime += delta;
            if (run.ScreenTime < run.NextShotAt || screen == "main") return; // メイン画面は画面めぐりで撮る
            run.NextShotAt = run.ScreenTime + 12f;
            _testShots.Enqueue(run.Report.ScreenShotPath(screen));
        }

        void TickTestShots(float delta)
        {
            if (_testShooting)
            {
                _testShootTime += delta;
                if (_testShootTime > 5f) _testShooting = false; // 描かれないまま（裏に回ったなど）なら、あきらめる
                return;
            }

            if (_testShots.Count == 0) return;
            _testShooting = true;
            _testShootTime = 0f;
            StartCoroutine(TakeTestShot(_test, _testShots.Dequeue()));
        }

        IEnumerator TakeTestShot(TestRun run, string path)
        {
            yield return new WaitForEndOfFrame();
            Texture2D picture = null;
            try
            {
                picture = ScreenCapture.CaptureScreenshotAsTexture();
                if (picture != null)
                {
                    string file = Path.GetFileName(path);
                    run.Report.SaveImage(path, picture.EncodeToJPG(70));
                    run.Report.NoteShot(file, TestWhere(), CollectReviewNotes(run, file));
                }
            }
            catch (Exception e)
            {
                run.Report.Log("画像を残せなかった：" + e.Message);
            }

            if (picture != null) Destroy(picture);
            run.SkipFrames = 3; // 撮ったときの引っかかりは、重さに数えない
            _testShooting = false;
        }

        // ---- 見つける ----

        void OnTestLog(string text, string stack, LogType type)
        {
            bool saveFailed = type == LogType.Warning && text != null && text.StartsWith("SoccerClub save", StringComparison.Ordinal);
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert && !saveFailed) return;
            lock (_testLogLock)
            {
                if (_testLogs.Count < 200) _testLogs.Add(new TestLog { Text = text ?? "", Stack = stack ?? "", Type = type });
            }
        }

        void DrainTestLogs()
        {
            TestLog[] logs;
            lock (_testLogLock)
            {
                if (_testLogs.Count == 0) return;
                logs = _testLogs.ToArray();
                _testLogs.Clear();
            }

            for (int i = 0; i < logs.Length; i++)
            {
                string title = FirstLine(logs[i].Text);
                AddTestIssue(logs[i].Type == LogType.Exception ? "例外" : logs[i].Type == LogType.Warning ? "セーブ" : "エラー",
                    "log:" + title + "|" + FirstLine(logs[i].Stack), title, logs[i].Text + "\n" + logs[i].Stack, true);
            }
        }

        static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int end = text.IndexOf('\n');
            string line = (end >= 0 ? text.Substring(0, end) : text).TrimEnd('\r');
            return line.Length > 200 ? line.Substring(0, 200) : line;
        }

        void AddTestIssue(string kind, string key, string title, string detail, bool shot)
        {
            var report = _test.Report;
            TestAutoPlayReport.Issue issue;
            bool wantsShot = report.AddIssue(kind, key, title, detail, TestWhere(), out issue);
            if (issue == null) return;
            if (issue.Count == 1)
            {
                report.Log("見つけた #" + issue.Number + " [" + kind + "] " + title);
                report.CopySave(TestSavePath(TestSaveFile), "save_issue" + issue.Number.ToString("000", CultureInfo.InvariantCulture) + ".json");
            }

            if (shot && wantsShot && _testShots.Count < 6) _testShots.Enqueue(report.IssueShotPath(issue));
        }

        /// <summary>1 日ごと。数値でない値、範囲の外、人数の不足。</summary>
        void CheckTestNumbers()
        {
            var clubs = Session.Clubs;
            for (int c = 0; c < clubs.Count; c++)
            {
                var club = clubs[c];
                if (club == null) continue;
                for (int i = 0; i < club.Squad.Count; i++)
                {
                    var p = club.Squad[i];
                    if (p == null)
                    {
                        AddTestIssue("数字", "null-player", "選手の一覧に空きがある", club.Name, false);
                        continue;
                    }

                    if (BadStat(p.Shoot) || BadStat(p.Dribble) || BadStat(p.Pass) || BadStat(p.Defense) || BadStat(p.StaminaMax) || BadStat(p.StaminaCurrent))
                        AddTestIssue("数字", "stat", "能力が数値でないか、マイナス", TestPlayerLine(club, p), true);
                    if (p.Condition < 0 || p.Condition > 100)
                        AddTestIssue("数字", "condition", "コンディションが 0〜100 の外", TestPlayerLine(club, p), true);
                    if (p.InjuryDays < 0)
                        AddTestIssue("数字", "injury", "怪我の日数がマイナス", TestPlayerLine(club, p), true);
                }
            }

            var own = Session.PlayerClub;
            var counts = new int[4];
            for (int i = 0; i < own.Squad.Count; i++)
                if (own.Squad[i] != null) counts[(int)PositionUtility.GroupOf(own.Squad[i].BestPosition())]++;
            if (counts[(int)PositionGroup.GK] < 2 || counts[(int)PositionGroup.DF] < 5 || counts[(int)PositionGroup.MF] < 5 || counts[(int)PositionGroup.FW] < 3)
                AddTestIssue("数字", "squad", "人数が足りない（GK2・DF5・MF5・FW3 を下回った）",
                    "GK" + counts[(int)PositionGroup.GK] + " DF" + counts[(int)PositionGroup.DF] + " MF" + counts[(int)PositionGroup.MF] + " FW" + counts[(int)PositionGroup.FW], true);
            if (own.TicketPrice < 0) AddTestIssue("数字", "ticket", "チケット代がマイナス", own.TicketPrice.ToString(CultureInfo.InvariantCulture), true);

            var relations = Session.Relations.All;
            for (int i = 0; i < relations.Count; i++)
                if (relations[i] != null && (relations[i].Affinity < 0 || relations[i].Affinity > RelationshipServiceMax))
                    AddTestIssue("数字", "affinity", "親密度が 0〜100 の外", relations[i].Affinity.ToString(CultureInfo.InvariantCulture), false);
        }

        const int RelationshipServiceMax = Personnel.RelationshipService.MaxAffinity;

        static bool BadStat(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0d;

        static string TestPlayerLine(Club club, Player p)
        {
            return club.Name + " " + p.Name + "（" + p.Id + "） シュート" + p.Shoot + " ドリブル" + p.Dribble + " パス" + p.Pass + " 守備" + p.Defense
                + " スタミナ" + p.StaminaCurrent + "/" + p.StaminaMax + " コンディション" + p.Condition + " 怪我" + p.InjuryDays;
        }

        // ---- 止まった所 ----

        void CheckTestStall(float delta)
        {
            var run = _test;
            int signature = 17;
            unchecked
            {
                signature = signature * 31 + Session.Time.CurrentDate.GetHashCode();
                signature = signature * 31 + (int)_phase;
                signature = signature * 31 + _postStep;
                signature = signature * 31 + _lockerIndex;
                signature = signature * 31 + (TheaterPlaying ? 1 : 0);
                signature = signature * 31 + (_matchScreen ? 1 : 0);
                signature = signature * 31 + (int)_dialogs.Current;
                signature = signature * 31 + (run.Tour != null ? run.TourIndex * 10 + run.TheatersLeft + 1 : 0);
                signature = signature * 31 + (run.Review != null ? run.ReviewIndex * 2 + (run.ReviewActive ? 1 : 0) + 1 : 0);
                signature = signature * 31 + (_supportOpen ? 1 : 0) + (_sponsorOpen ? 2 : 0) + (_trainingOpen ? 4 : 0) + (_awakeOpen ? 8 : 0) + (_championsOpen ? 16 : 0);
                signature = signature * 31 + (_miniEvents.Active ? 1 : 0);
                signature = signature * 31 + (Session.CurrentStory != null ? Session.CurrentStory.GetHashCode() : 0);
            }

            if (signature != run.Signature)
            {
                run.Signature = signature;
                run.SignatureTime = 0f;
                return;
            }

            run.SignatureTime += delta;
            float limit = TheaterPlaying ? TestTheaterStallSeconds
                : _matchScreen && _phase == DayPhase.Advancing ? AdvanceSeconds() + TestStallSeconds
                : TestStallSeconds;
            if (run.SignatureTime < limit) return;
            run.SignatureTime = 0f;
            run.Recoveries++;
            string screen = TestScreenName();
            AddTestIssue("止まった", "stall:" + screen, "進まなくなった：" + screen + "（" + Mathf.RoundToInt(limit) + " 秒）", "続ける試し " + run.Recoveries + " 回目", true);
            if (run.Review != null && !TheaterPlaying && run.Recoveries == 1) SkipReviewStep();
            if (run.Recoveries >= 3 || (TheaterPlaying && run.Recoveries >= 2))
            {
                StopTestAutoPlay("進まなくなり、続けられなかった");
                return;
            }

            if (run.Recoveries == 1)
            {
                // 開いている物を閉じて、フルオートで進める
                if (run.Tour != null) EndTestTour();
                _dialogs.Close();
                if (_crowd != null) _crowd.ClearSelection();
                CloseSupport();
                CloseTraining();
                CloseAwakening();
                CloseSponsorOffer();
                if (run.Review == null) run.Full = true;
                return;
            }

            // テスト用のセーブを読み直す
            GameSession restored;
            ClearTestLeftovers();
            if (GameSaveStore.TryRead(out restored))
            {
                AttachSession(restored);
                run.Date = Session.Time.CurrentDate;
                run.Full = true;
            }
            else StopTestAutoPlay("進まなくなり、テスト用のセーブも読めなかった");
        }

        // ---- 重さとメモリ ----

        void TickTestPerf(TestRun run, float frame, float delta)
        {
            if (run.SkipFrames > 0) run.SkipFrames--;
            else
            {
                run.Frames.Add(frame);
                if (frame > run.WorstFrame) run.WorstFrame = frame;
                if (frame >= TestHitchSeconds) run.Hitches++;
            }

            run.PerfTime += delta;
            if (run.PerfTime < 60f || run.Frames.Count == 0) return;
            run.PerfTime = 0f;
            float total = 0f;
            for (int i = 0; i < run.Frames.Count; i++) total += run.Frames[i];
            run.Frames.Sort();
            int slow = Mathf.Max(1, run.Frames.Count / 100);
            float slowTotal = 0f;
            for (int i = 0; i < slow; i++) slowTotal += run.Frames[run.Frames.Count - 1 - i];
            const float mb = 1f / (1024f * 1024f);
            long used = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            long reserved = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
            long managed = GC.GetTotalMemory(false);
            string screen = TestScreenName();
            if (screen == "main") run.Memory.Add(used + managed);
            var inv = CultureInfo.InvariantCulture;
            run.Report.Perf(string.Join(",", new[]
            {
                run.Elapsed.ToString("0", inv), Session != null ? Session.Time.CurrentDate.ToString("yyyy-MM-dd", inv) : "", screen,
                (run.Frames.Count / Mathf.Max(0.001f, total)).ToString("0.0", inv), (slow / Mathf.Max(0.001f, slowTotal)).ToString("0.0", inv),
                (run.WorstFrame * 1000f).ToString("0", inv), run.Hitches.ToString(inv),
                (used * mb).ToString("0", inv), (reserved * mb).ToString("0", inv), (managed * mb).ToString("0", inv),
                (SystemInfo.batteryLevel * 100f).ToString("0", inv)
            }));
            run.Frames.Clear();
            run.WorstFrame = 0f;
            run.Hitches = 0;
        }

        /// <summary>メイン画面にいるときの値だけを、はじめと終わりで比べる（場面が違うと使う量も違うため）。</summary>
        static string TestMemoryLine(TestRun run)
        {
            int count = run.Memory.Count;
            if (count < 12) return "メモリの増え方：比べるには短すぎた";
            int part = count / 4;
            double first = 0d;
            double last = 0d;
            for (int i = 0; i < part; i++)
            {
                first += run.Memory[i];
                last += run.Memory[count - 1 - i];
            }

            const double mb = 1024d * 1024d;
            first /= part * mb;
            last /= part * mb;
            return "メモリ（メイン画面）：はじめ " + first.ToString("0", CultureInfo.InvariantCulture) + "MB → 終わり " + last.ToString("0", CultureInfo.InvariantCulture)
                + "MB（" + (last - first).ToString("+0;-0;0", CultureInfo.InvariantCulture) + "MB）";
        }

        // ---- 文 ----

        string TestDate()
        {
            if (Session == null) return "";
            var date = Session.Time.CurrentDate;
            return ClubYear(date) + "年目 " + GameSession.FormatCalendarDate(date);
        }

        string TestWhere()
        {
            return TestDate() + "、" + TestScreenName() + (_test != null && _test.Tour != null ? "、画面めぐり中（" + _test.TourName + "）" : "")
                + (_test != null && _test.Review != null ? "、レビュー中（" + _test.ReviewName + "）" : "")
                + (_fullAuto ? "、フルオート" : "") + "、経過 " + TestClock(_test != null ? _test.Elapsed : 0f);
        }

        static string TestClock(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return (total / 3600) + ":" + (total / 60 % 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (total % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        string TestSummary(string reason)
        {
            var run = _test;
            return (run.IsReview ? "見た目レビュー " : "テスト自動プレイ ") + run.StartedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "（版 " + Application.version + "）\n"
                + "終わった理由：" + reason + "\n"
                + "動いた時間：" + TestClock(run.Elapsed) + "\n"
                + "進んだ日数：" + run.Days + " 日（試合 " + run.Matches + "、演出を見せた日 " + run.Shows + "、画面めぐり " + run.Tours + " 回、ゲームオーバー " + run.Bankrupts + " 回）\n"
                + "乱数の種：" + run.Seed + "\n"
                + TestMemoryLine(run) + "\n";
        }

        // ---- 小さな表示と、長押しで止める ----

        static Rect TestBadgeRect => PinBottom(new Rect(600f, 1036f, 720f, 38f));

        void TickTestHold(float delta)
        {
            var point = ScreenTo(UiFitMatrix(), Input.mousePosition);
            if (_test.Stopping || !Input.GetMouseButton(0) || !Expand(TestBadgeRect, 16f).Contains(point))
            {
                _testHold = 0f;
                return;
            }

            _testHold += delta;
            if (_testHold < TestHoldToStopSeconds) return;
            _testHold = 0f;
            StopTestAutoPlay("長押しで止めた");
        }

        void ShowTestNotice(string text)
        {
            _testNotice = text;
            _testNoticeLeft = 12f;
        }

        /// <summary>どの画面でもいちばん前に描く。ふつうのタップは下の画面へそのまま通す。</summary>
        void DrawTestAutoPlayBadge()
        {
            if (_test == null && _testNoticeLeft <= 0f) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (_testBadgeStyle == null)
                _testBadgeStyle = new GUIStyle { font = _font, fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white } };
            var matrix = GUI.matrix;
            var color = GUI.color;
            GUI.matrix = UiFitMatrix();
            if (_test != null)
            {
                var rect = TestBadgeRect;
                string text = _test.Stuck ? "アプリを起動し直してください（元のデータは無事です）"
                    : _test.Stopping ? "テストを止めています…"
                    : (_test.Review != null ? "レビュー中 " + Mathf.Clamp(_test.ReviewIndex + 1, 1, _test.Review.Count) + "/" + _test.Review.Count + "｜" + TestClock(_test.Elapsed)
                        : "テスト中 " + TestClock(_test.Elapsed) + "｜" + TestDate()) + "｜" + _test.Report.IssueKinds + "件｜長押しで止める";
                GUI.color = new Color(0.45f, 0.08f, 0.08f, 0.85f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                if (_testHold > 0f)
                {
                    GUI.color = new Color(0.95f, 0.55f, 0.20f, 0.9f);
                    GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(_testHold / TestHoldToStopSeconds), rect.height), Texture2D.whiteTexture);
                }

                GUI.color = Color.white;
                GUI.Label(rect, text, _testBadgeStyle);
                if (!_test.Stuck && !_test.Stopping) DrawTestMarkButton();
            }
            else
            {
                var rect = PinTop(new Rect(460f, 210f, 1000f, 84f));
                GUI.color = new Color(0.10f, 0.14f, 0.22f, 0.92f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(rect.x + 20f, rect.y, rect.width - 40f, rect.height), _testNotice, _testBadgeStyle);
            }

            GUI.matrix = matrix;
            GUI.color = color;
        }
    }
}
