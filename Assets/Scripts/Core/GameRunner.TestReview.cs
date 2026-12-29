using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SoccerClub.Data;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// 見た目レビュー（テスト自動プレイの 1 つ。開発ビルドだけ）。画面・3D の景色・イベント・劇を順番に全部開いて画像を残し、
    /// 古い枠の画面・入りきらない文字・3D のはっきりした壊れ・種類の少ない物を自動で書き出す。
    /// 質や好みは自動では分からないので、「テスト結果」の画像に人が印を付ける（GameRunner.TestAutoPlayResults.cs）。
    /// </summary>
    public sealed partial class GameRunner
    {
        const float ReviewStillSeconds = 2.2f;
        const float ReviewShotEvery = 7f;
        const float ReviewDaysLimitSeconds = 420f; // 画面を回ったあと、試合を見るために日を進める時間の上限
        const int ReviewShotsPerScreen = 6;
        const float ReviewFarDistance = 180f;      // 施設と季節は、いちばん引いたカメラで見る
        const float StackedHeadPixels = 12f;       // 頭の位置がこれより近い人は、同じ場所に重なっている
        const int IslandSeasonSteps = 5;           // Main3DLoadTest の SeasonOverrideLabels の数
        const int TimeOfDaySteps = 3;              // 同じく TimeOfDayOverrideLabels の数

        sealed class ReviewStep
        {
            public string Name;
            public Func<bool> Start;
            public Action End;
            public bool Plays; // 自分で進んで終わる物（劇・交渉など）。そうでなければ、1 枚撮ったら閉じる
        }

        int _islandSeasonTurns;
        int _timeOfDayTurns;
        float _reviewDistance = -1f; // 引く前のカメラの距離。引いていなければ負
        readonly List<string> _reviewIds = new List<string>();
        readonly List<string> _reviewNotes = new List<string>();

        public enum ReviewTheaters { None, OnePerSet, All }

        public bool StartTestReview(ReviewTheaters theaters)
        {
            if (!StartTestAutoPlay(0f)) return false;
            var run = _test;
            run.Report.ShotsPerScreen = ReviewShotsPerScreen;
            run.NextTourDay = int.MaxValue;
            run.IsReview = true;
            run.Full = false;
            run.Report.Log("見た目レビュー（" + (theaters == ReviewTheaters.All ? "劇は全部" : theaters == ReviewTheaters.OnePerSet ? "劇は舞台ごとに 1 本" : "劇なし") + "）");
            if (!AvatarPhotos.WantsMain3D()) run.Report.Log("メイン画面が 2D なので、3D の景色と劇は見られない");
            WriteVariety(run);
            run.Review = BuildReviewSteps(run, theaters);
            run.ReviewIndex = -1;
            return true;
        }

        List<ReviewStep> BuildReviewSteps(TestRun run, ReviewTheaters theaters)
        {
            var steps = new List<ReviewStep>();
            Action close = () =>
            {
                _dialogs.Close();
                if (_crowd != null) _crowd.ClearSelection();
            };
            foreach (var show in TestTourSteps())
            {
                var open = show;
                steps.Add(new ReviewStep { Start = () => { run.ReviewName = open(); return true; }, End = close });
            }

            if (AvatarPhotos.WantsMain3D())
            {
                var home = Session.PlayerClub.Facilities;
                int stadium = home.Stadium.Level, ground = home.TrainingGround.Level, facility = home.TrainingFacility.Level, clubhouse = home.Clubhouse.Level;
                for (int i = 0; i < DebugFacilityLevels.Length; i++)
                    steps.Add(new ReviewStep
                    {
                        Start = () =>
                        {
                            PullReviewCamera();
                            if (!DebugCycleFacilityLevels()) return false;
                            run.ReviewName = "main_施設Lv" + Session.PlayerClub.Facilities.Stadium.Level;
                            return true;
                        }
                    });
                steps[steps.Count - 1].End = () =>
                {
                    var f = Session.PlayerClub.Facilities;
                    f.Stadium.Level = stadium;
                    f.TrainingGround.Level = ground;
                    f.TrainingFacility.Level = facility;
                    f.Clubhouse.Level = clubhouse;
                    if (Main3DHook.SyncMainFacilities != null) Main3DHook.SyncMainFacilities(Session.PlayerClub);
                };
                for (int i = 0; i < IslandSeasonSteps; i++)
                    steps.Add(new ReviewStep { Start = () => { string label = TurnIslandSeason(); run.ReviewName = "main_季節_" + label; return label != null; } });
                for (int i = 0; i < TimeOfDaySteps; i++)
                    steps.Add(new ReviewStep { Start = () => { string label = TurnTimeOfDay(); run.ReviewName = "main_時間_" + label; return label != null; } });
                steps[steps.Count - 1].End = RestoreReviewCamera;
            }

            AddReviewEvent(steps, "補強の交渉", DebugOpenSigning);
            AddReviewEvent(steps, "移籍の交渉", DebugOpenTransfer);
            AddReviewEvent(steps, "特訓の提案", DebugOpenTraining);
            AddReviewEvent(steps, "スキルの目覚め", () => Session.DebugAwakenOne());
            AddReviewEvent(steps, "スポンサー契約", DebugOpenSponsorOffer);
            AddReviewEvent(steps, "スポンサー打ち切り", () => DebugPlaySponsorCut(2));
            AddReviewEvent(steps, "ロッカールーム", DebugPlayLockerRoom);
            AddReviewEvent(steps, "優勝_リーグ", () => DebugPlayAward(ClubTitle.League));
            AddReviewEvent(steps, "優勝_カップ", () => DebugPlayAward(ClubTitle.Cup));
            AddReviewEvent(steps, "月の収支", ReviewMonthReport);
            if (theaters == ReviewTheaters.None) return steps;

            var seasons = SeasonalCatalog.All;
            for (int i = 0; i < seasons.Count; i++)
            {
                string id = seasons[i].Id;
                AddReviewEvent(steps, "季節_" + seasons[i].Title, () => DebugOpenSeasonal(id));
            }

            if (_testScripts == null) _testScripts = LoadTestScripts();
            var sets = new HashSet<string>();
            for (int i = 0; i < _testScripts.Count; i++)
            {
                var script = _testScripts[i];
                if (!sets.Add(script.Set) && theaters != ReviewTheaters.All) continue;
                AddReviewEvent(steps, "劇_" + script.Set + "_" + script.Id, () => PlayTestScript(script));
            }

            return steps;
        }

        static void AddReviewEvent(List<ReviewStep> steps, string name, Func<bool> start)
        {
            steps.Add(new ReviewStep { Name = name, Start = start, Plays = true });
        }

        string TurnIslandSeason()
        {
            if (Main3DHook.CycleIslandSeason == null) return null;
            _islandSeasonTurns = (_islandSeasonTurns + 1) % IslandSeasonSteps;
            return Main3DHook.CycleIslandSeason();
        }

        string TurnTimeOfDay()
        {
            if (Main3DHook.CycleTimeOfDay == null) return null;
            _timeOfDayTurns = (_timeOfDayTurns + 1) % TimeOfDaySteps;
            return Main3DHook.CycleTimeOfDay();
        }

        void PullReviewCamera()
        {
            if (_reviewDistance >= 0f || Main3DHook.GetMainDistance == null || Main3DHook.SetMainDistance == null) return;
            _reviewDistance = Main3DHook.GetMainDistance();
            Main3DHook.SetMainDistance(ReviewFarDistance);
        }

        void RestoreReviewCamera()
        {
            if (_reviewDistance < 0f) return;
            if (Main3DHook.SetMainDistance != null) Main3DHook.SetMainDistance(_reviewDistance);
            _reviewDistance = -1f;
        }

        /// <summary>途中で止めても、カメラの距離、島の季節と時間帯を元の設定に戻す。</summary>
        void RestoreReviewWorld()
        {
            RestoreReviewCamera();
            while (_islandSeasonTurns != 0 && TurnIslandSeason() != null) { }
            while (_timeOfDayTurns != 0 && TurnTimeOfDay() != null) { }
        }

        /// <summary>レビュー中の AUTO。見ている物だけを進め、次の日には進めない。</summary>
        bool ReviewAutoPlay(TestRun run, bool dayRunning)
        {
            if (TheaterPlaying || _championsOpen) return true;
            if (run.ReviewActive) return run.Review[run.ReviewIndex].Plays && _phase != DayPhase.Idle && !dayRunning;
            return (_phase != DayPhase.Idle && !dayRunning) || (Session != null && Session.CurrentStory != null);
        }

        void TickTestReview(float delta)
        {
            var run = _test;
            if (!run.ReviewActive)
            {
                if (!TestMainIdle || _testShooting || _testShots.Count > 0) return;
                run.ReviewIndex++;
                if (run.ReviewIndex >= run.Review.Count)
                {
                    run.Review = null;
                    run.ReviewDaysFrom = run.Elapsed;
                    run.Full = true;
                    run.Report.Log("画面を全部回った。試合を見るために日を進める");
                    return;
                }

                var next = run.Review[run.ReviewIndex];
                run.Recoveries = 0;
                run.ReviewName = next.Name;
                run.ReviewTime = 0f;
                run.ReviewNextShot = ReviewStillSeconds;
                run.ReviewTaken = 0;
                _autoPlay = next.Plays;
                run.ReviewActive = next.Start();
                if (!run.ReviewActive)
                {
                    _autoPlay = false;
                    run.Report.Log("開けなかった：" + next.Name);
                }

                return;
            }

            var step = run.Review[run.ReviewIndex];
            run.ReviewTime += delta;
            bool going = step.Plays && (run.ReviewTime < 1.5f || !TestMainIdle);
            if (_phase == DayPhase.Advancing) return; // 続けて次の日が始まった分は、終わるのを待つだけ
            if (run.ReviewTime >= run.ReviewNextShot && (going || (!step.Plays && run.ReviewTaken == 0)))
            {
                run.ReviewNextShot = run.ReviewTime + ReviewShotEvery;
                run.ReviewTaken++;
                _testShots.Enqueue(run.Report.ScreenShotPath(run.ReviewName));
                return;
            }

            if (going || (!step.Plays && run.ReviewTaken == 0) || _testShooting || _testShots.Count > 0) return;
            if (step.Plays && run.ReviewTaken == 0) run.Report.Log("画像を撮る前に終わった：" + run.ReviewName);
            if (step.End != null) step.End();
            run.ReviewActive = false;
        }

        /// <summary>1 つの所で進まなくなったとき、そこをあきらめて次へ。</summary>
        void SkipReviewStep()
        {
            var run = _test;
            if (run.Review == null || !run.ReviewActive) return;
            var step = run.Review[run.ReviewIndex];
            if (step.End != null) step.End();
            run.ReviewActive = false;
        }

        /// <summary>画面を回ったあと。次の試合を最初から最後まで見せて、終わる。</summary>
        void TickReviewDays()
        {
            var run = _test;
            if (_phase == DayPhase.Settlement && !run.Full) run.ReviewSawMatch = true;
            if (!TestMainIdle) return;
            if (run.ReviewSawMatch) StopTestAutoPlay("見た目レビューを最後まで回った");
            else if (run.Elapsed - run.ReviewDaysFrom > ReviewDaysLimitSeconds) StopTestAutoPlay("見た目レビューを回った（試合は時間内に見られなかった）");
        }

        bool ReviewDayIsFull() => PlayerFixtureToday() == null || _test.ReviewSawMatch;

        bool ReviewMonthReport()
        {
            if (!Session.DebugCreateMonthReport()) return false;
            _phase = DayPhase.MonthReport;
            _dayElapsed = 0f;
            return true;
        }

        // ---- 画像 1 枚ごとの自動の指摘 ----

        string CollectReviewNotes(TestRun run, string file)
        {
            _reviewNotes.Clear();
            var old = UiReview.OldScreens;
            for (int i = 0; i < old.Count; i++) NoteReview(run, "古いUI", "old:" + old[i], old[i], file);
            var text = UiReview.TextProblems;
            for (int i = 0; i < text.Count; i++) NoteReview(run, "文字", "text:" + text[i], text[i], file);
            var broken = new List<string>();
            Scene3DCheck.Run(broken);
            if (_phase == DayPhase.Idle && !TheaterPlaying && !_championsOpen && !_dialogs.IsOpen && _reviewDistance < 0f) FindStackedPeople(broken);
            for (int i = 0; i < broken.Count; i++) NoteReview(run, "3D", "3d:" + broken[i], broken[i], file);
            return string.Join("／", _reviewNotes.ToArray());
        }

        /// <summary>メイン画面で、同じ場所に重なって立っている人たち。</summary>
        void FindStackedPeople(List<string> notes)
        {
            if (_crowd == null) return;
            _crowd.CopyVisibleIds(_reviewIds);
            var heads = new List<Vector2>();
            var names = new List<string>();
            for (int i = 0; i < _reviewIds.Count; i++)
            {
                Vector2 head;
                if (!_crowd.TryHeadPoint(_reviewIds[i], out head)) continue;
                Player player;
                StaffMember staff;
                Session.TryClubPerson(_reviewIds[i], out player, out staff);
                heads.Add(head);
                names.Add(player != null ? player.Name : staff != null ? staff.Name : _reviewIds[i]);
            }

            var used = new bool[heads.Count];
            for (int i = 0; i < heads.Count; i++)
            {
                if (used[i]) continue;
                string group = names[i];
                int count = 1;
                for (int k = i + 1; k < heads.Count; k++)
                {
                    if (used[k] || Vector2.Distance(heads[i], heads[k]) > StackedHeadPixels) continue;
                    used[k] = true;
                    group += "・" + names[k];
                    count++;
                }

                if (count > 1) notes.Add("同じ場所に " + count + " 人が重なっている（" + group + "）");
            }
        }

        void NoteReview(TestRun run, string kind, string key, string title, string file)
        {
            if (_reviewNotes.Count < 8) _reviewNotes.Add(kind + "：" + title);
            TestAutoPlayReport.Issue issue;
            run.Report.AddIssue(kind, key, title, "画像 " + file, TestWhere(), out issue);
        }

        // ---- 種類の少ない物 ----

        /// <summary>劇の台本を数えて variety.txt に書く。1 本しかない場面は「種類」の指摘にする。</summary>
        void WriteVariety(TestRun run)
        {
            var asset = Resources.Load<TextAsset>("Theater/TheaterScripts");
            if (asset == null) return;
            var lines = asset.text.Split('\n');
            var header = SplitCsvRow(lines[0].TrimStart('\uFEFF').TrimEnd('\r'));
            var triggers = new Dictionary<string, HashSet<string>>();
            var sets = new Dictionary<string, HashSet<string>>();
            var moves = new Dictionary<string, HashSet<string>>();
            var faces = new Dictionary<string, HashSet<string>>();
            var says = new Dictionary<string, HashSet<string>>();
            string id = "", trigger = "", stage = "", set = "";
            for (int i = 1; i < lines.Length; i++)
            {
                var row = SplitCsvRow(lines[i].TrimEnd('\r'));
                Func<string, string> cell = name =>
                {
                    int at = Array.IndexOf(header, name);
                    return at >= 0 && at < row.Length ? row[at].Trim() : "";
                };
                if (cell("script_id").Length == 0) continue;
                if (cell("script_id") != id)
                {
                    id = cell("script_id");
                    trigger = cell("trigger");
                    stage = cell("stage");
                    set = cell("set");
                }

                bool story = cell("story").Length > 0;
                CountVariety(triggers, (trigger == "なし" ? "ふだんの会話" : trigger) + "・" + stage + (story ? "（続きもの）" : ""), id);
                CountVariety(sets, set, id);
                if (cell("cmd") == "動き") CountVariety(moves, cell("value"), id);
                if (cell("face").Length > 0) CountVariety(faces, cell("face"), id);
                if (cell("cmd") == "セリフ" && cell("line").Length >= 6) CountVariety(says, cell("line"), id);
            }

            var text = new StringBuilder("劇の種類（TheaterScripts.csv から数えた。★ は 1 本だけ＝毎回同じになる）\n");
            AppendVariety(text, "きっかけと仲ごとの本数", triggers, 1, false);
            AppendVariety(text, "舞台ごとの本数", sets, 1, false);
            AppendVariety(text, "動きを使っている劇の本数", moves, 1, false);
            AppendVariety(text, "表情を使っている劇の本数", faces, 1, false);
            AppendVariety(text, "2 本以上で同じセリフ", says, 0, true);
            run.Report.WriteText("variety.txt", text.ToString());

            foreach (var pair in triggers)
                if (pair.Value.Count == 1 && !pair.Key.EndsWith("（続きもの）", StringComparison.Ordinal))
                    AddVarietyIssue(run, "劇が 1 本だけ：" + pair.Key);
        }

        static void AddVarietyIssue(TestRun run, string title)
        {
            TestAutoPlayReport.Issue issue;
            run.Report.AddIssue("種類", "variety:" + title, title, "", "台本の表", out issue);
        }

        static void CountVariety(Dictionary<string, HashSet<string>> table, string key, string id)
        {
            HashSet<string> ids;
            if (!table.TryGetValue(key, out ids)) table[key] = ids = new HashSet<string>();
            ids.Add(id);
        }

        static void AppendVariety(StringBuilder text, string title, Dictionary<string, HashSet<string>> table, int few, bool onlyRepeated)
        {
            var rows = new List<KeyValuePair<string, HashSet<string>>>(table);
            rows.Sort((a, b) => a.Value.Count != b.Value.Count ? (onlyRepeated ? b.Value.Count.CompareTo(a.Value.Count) : a.Value.Count.CompareTo(b.Value.Count)) : string.CompareOrdinal(a.Key, b.Key));
            text.Append("\n■ ").Append(title).Append('\n');
            int shown = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (onlyRepeated && rows[i].Value.Count < 2) continue;
                shown++;
                text.Append(rows[i].Value.Count <= few ? "★ " : "　 ").Append(rows[i].Key).Append("：").Append(rows[i].Value.Count.ToString(CultureInfo.InvariantCulture)).Append(" 本\n");
            }

            if (shown == 0) text.Append("　 なし\n");
        }

        // ---- 動いている間の「気になる」 ----

        static Rect TestMarkRect => PinBottom(new Rect(1352f, 1020f, 150f, 54f));

        void TickTestMark()
        {
            if (_test.Stopping || !Input.GetMouseButtonDown(0)) return;
            if (!TestMarkRect.Contains(ScreenTo(UiFitMatrix(), Input.mousePosition))) return;
            _testShots.Enqueue(_test.Report.MarkShotPath());
            _testMarkFlash = 1.5f;
        }

        float _testMarkFlash;

        void DrawTestMarkButton()
        {
            if (_testMarkFlash > 0f) _testMarkFlash -= UnityEngine.Time.unscaledDeltaTime;
            GUI.color = _testMarkFlash > 0f ? new Color(0.16f, 0.50f, 0.30f, 0.95f) : new Color(0.10f, 0.24f, 0.45f, 0.90f);
            GUI.DrawTexture(TestMarkRect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(TestMarkRect, _testMarkFlash > 0f ? "撮りました" : "気になる", _testBadgeStyle);
        }
    }
}
