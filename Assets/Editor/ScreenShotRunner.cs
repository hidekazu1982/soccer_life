#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.UI;
using SoccerLife.Adv;
using SoccerLife.Theater;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SoccerClubSim.EditorTools
{
    /// <summary>
    /// PC がロック中でも画面を確かめるための道具。Builds/request-shots.run を置くと、ゲームを再生し、書いた場面の画像を保存する。
    /// 中身は 1 行に 1 つ：main（メイン画面）／staff（クラブハウスのスタッフ）／players（選手）／locker（ロッカールーム）／
    /// sponsorcut（打ち切り）／sponsoroffer（契約）／match（試合前の中継・試合・試合後）／
    /// interview（試合後のインタビュー。勝ち・引き分け・1 点差の負け・3 点差の負け・PK 戦の負けの 5 通り）／pickup（能力のアイコンの量を記録に書く）／
    /// stadium（スタジアムの 4 つのタブと、首位・最下位・空・縦長など）／matchinfo（試合開催情報。ホームの勝ち・負け・PK・運営費の不足・大きい数・アウェイ・縦長）／
    /// reviewui／review／reviewall（見た目レビューを最後まで回す。画面だけ約 10 分／劇も約 30 分／劇を全部。記録は Builds/shots/review/）／
    /// testplay（テスト自動プレイを約 8 分動かして止め、本番のセーブが変わらないかを見る。記録は Builds/shots/testplay/）。
    /// 画像は Builds/shots/、結果は Builds/shots-status.txt。セーブは始める前に控え、終わったら元に戻す。
    /// ロック中に動くことは 2026-12-29 に確認ずみ（スリープ中は動かない）。窓に頼らず、Game ビューの絵を直接描かせて読む。ゲーム側の非公開の名前を使うので、変わったら FAIL で分かる。
    /// </summary>
    [InitializeOnLoad]
    static class ScreenShotRunner
    {
        const string KeyItems = "SoccerLife.Shots.Items";
        const int Width = 2424;
        const int Height = 1080;
        const float FrameSeconds = 1f / 30f;
        const double LimitSeconds = 600;
        const double TestPlayLimitSeconds = 1200;
        const double TestPlaySeconds = 480;
        const double ReviewLimitSeconds = 5400;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static double _nextPoll;
        static double _started;
        static int _lastFrame = -1;
        static int _shots;
        static Stack<IEnumerator> _work;
        static Thread _nudge;
        static volatile bool _nudging;
        static object _view;
        static MethodInfo _size;
        static MethodInfo _render;
        static FieldInfo _target;

        static string Root => Directory.GetParent(Application.dataPath).FullName;
        static string Builds => Path.Combine(Root, "Builds");
        static string RequestPath => Path.Combine(Builds, "request-shots.run");
        static string StatusPath => Path.Combine(Builds, "shots-status.txt");
        static string ShotsDir => Path.Combine(Builds, "shots");
        static string SavePath => Path.Combine(Application.persistentDataPath, GameSaveStore.FileName);
        static string BackupPath => Path.Combine(ShotsDir, "save-backup.json");
        static string NoSavePath => Path.Combine(ShotsDir, "save-none.txt");

        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        static ScreenShotRunner()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode) RestoreSave();
        }

        static void Tick()
        {
            string items = SessionState.GetString(KeyItems, "");
            if (items.Length > 0 && EditorApplication.isPlaying)
            {
                RunFrame(items);
                return;
            }

            if (EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 3;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
            RestoreSave(); // 途中で Unity が落ちたとき
            if (items.Length > 0) SessionState.SetString(KeyItems, "");
            if (!File.Exists(RequestPath)) return;

            AssetDatabase.Refresh();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            Begin();
        }

        static void Begin()
        {
            try
            {
                string text = File.ReadAllText(RequestPath).Trim();
                File.Delete(RequestPath);
                if (EditorUtility.scriptCompilationFailed)
                {
                    Status("FAIL コードにエラーがあり、再生できない");
                    return;
                }

                Directory.CreateDirectory(ShotsDir);
                // 前の回の画像は 1 回分だけ old に残す（ほかの作業がまだ見ていないことがある）
                var olds = Directory.GetFiles(ShotsDir, "*.png");
                string oldDir = Path.Combine(ShotsDir, "old");
                if (olds.Length > 0 && Directory.Exists(oldDir)) Directory.Delete(oldDir, true);
                Directory.CreateDirectory(oldDir);
                foreach (var old in olds) File.Move(old, Path.Combine(oldDir, Path.GetFileName(old)));
                if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
                else File.WriteAllText(NoSavePath, "");
                SessionState.SetString(KeyItems, text.Length > 0 ? text : "main");
                Status("START " + text.Replace("\r", "").Replace("\n", " "));
                EditorApplication.EnterPlaymode();
            }
            catch (Exception e)
            {
                SessionState.SetString(KeyItems, "");
                Status("FAIL " + e.Message);
            }
        }

        static void RestoreSave()
        {
            try
            {
                if (File.Exists(BackupPath))
                {
                    File.Copy(BackupPath, SavePath, true);
                    File.Delete(BackupPath);
                    Status("SAVE 元のセーブに戻した");
                }
                else if (File.Exists(NoSavePath))
                {
                    if (File.Exists(SavePath)) File.Delete(SavePath);
                    File.Delete(NoSavePath);
                }
            }
            catch (Exception e)
            {
                Status("SAVE FAILED 元のセーブに戻せない（控えは Builds/shots/save-backup.json）: " + e.Message);
            }
        }

        // ---- 再生中 ----

        static void RunFrame(string items)
        {
            if (_work == null)
            {
                _started = EditorApplication.timeSinceStartup;
                _shots = 0;
                _lastFrame = -1;
                Application.runInBackground = true;
                Time.captureDeltaTime = FrameSeconds; // 遅いときも、ゲームの中の時間は同じ速さで進む
                Application.logMessageReceived += OnLog;
                StartNudge();
                _work = new Stack<IEnumerator>();
                _work.Push(RunAll(items));
            }

            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.frameCount == _lastFrame) return;
            _lastFrame = Time.frameCount;
            if (EditorApplication.timeSinceStartup - _started > (items.Contains("review") ? ReviewLimitSeconds : items.Contains("testplay") ? TestPlayLimitSeconds : LimitSeconds))
            {
                Finish("FAIL 時間切れ（" + _shots + " 枚）");
                return;
            }

            try
            {
                if (_render != null) RenderGame();
                var top = _work.Peek();
                if (!top.MoveNext())
                {
                    _work.Pop();
                    if (_work.Count == 0) Finish("DONE " + _shots + " 枚");
                }
                else if (top.Current is IEnumerator inner) _work.Push(inner);
            }
            catch (Exception e)
            {
                var real = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                Debug.LogException(real);
                Finish("FAIL " + real.Message + "（" + _shots + " 枚）");
            }
        }

        static void Finish(string message)
        {
            Status(message);
            Application.logMessageReceived -= OnLog;
            _nudging = false;
            _work = null;
            _render = null;
            Time.captureDeltaTime = 0f;
            SessionState.SetString(KeyItems, "");
            EditorApplication.ExitPlaymode();
        }

        static void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Status("ERROR " + text.Split('\n')[0] + " @ " + (stack ?? "").Split('\n')[0]);
        }

        /// <summary>窓が裏にある・ロック中だと Unity の動きが間引かれるので、何もしない合図を送り続けて起こす。</summary>
        static void StartNudge()
        {
            var handle = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
            if (handle == IntPtr.Zero) return;
            _nudging = true;
            _nudge = new Thread(() =>
            {
                while (_nudging)
                {
                    PostMessage(handle, 0, IntPtr.Zero, IntPtr.Zero);
                    Thread.Sleep(20);
                }
            }) { IsBackground = true };
            _nudge.Start();
        }

        static IEnumerator RunAll(string items)
        {
            yield return Wait(45); // GameViewResolution が 1920×1080 に戻し終わるのを待つ
            PlayModeWindow.SetCustomRenderingResolution(Width, Height, "2424x1080");
            yield return Wait(5);
            FindView();

            GameRunner game = null;
            for (int i = 0; i < 300 && (game == null || game.Session == null); i++)
            {
                game = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
                yield return null;
            }

            if (game == null || game.Session == null) throw new Exception("セーブが無いので、ゲームを始められない");
            var title = Get(game, "_title");
            Call(title, "ReleaseMovie");
            SetEnum(title, "_stage", "Closed");
            yield return Wait(60);

            foreach (var raw in items.Replace(',', '\n').Split(new[] { '\n', ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string item = raw.Trim();
                SetEnum(game, "_phase", "Idle");
                Set(game, "_dayElapsed", -1f);
                switch (item)
                {
                    case "main": yield return Main(); break;
                    case "staff": yield return Clubhouse(game, true); break;
                    case "players": yield return Clubhouse(game, false); break;
                    case "locker": yield return Play(game, item, () => (bool)Call(game, "DebugPlayLockerRoom")); break;
                    case "sponsorcut": yield return Play(game, item, () => (bool)Call(game, "DebugPlaySponsorCut", 1)); break;
                    case "sponsoroffer": yield return Play(game, item, () => (bool)Call(game, "DebugOpenSponsorOffer")); break;
                    case "match": yield return Match(game); break;
                    case "interview": yield return Interview(game); break;
                    case "pickup": Pickups(game); break;
                    case "matchinfo": yield return MatchInfo(game); break;
                    case "stadium": yield return Stadium(game); break;
                    case "newui": yield return NewUi(game); break;
                    case "crowd": yield return CrowdReport(game); break;
                    case "testplay": yield return TestPlay(game, () => game.StartTestAutoPlay(0f), "testplay", TestPlaySeconds); break;
                    case "review": yield return TestPlay(game, () => game.StartTestReview(GameRunner.ReviewTheaters.OnePerSet), "review", ReviewLimitSeconds - 300); break;
                    case "reviewui": yield return TestPlay(game, () => game.StartTestReview(GameRunner.ReviewTheaters.None), "review", ReviewLimitSeconds - 300); break;
                    case "reviewall": yield return TestPlay(game, () => game.StartTestReview(GameRunner.ReviewTheaters.All), "review", ReviewLimitSeconds - 300); break;
                    default: Status("SKIP 知らない場面 " + item); break;
                }
            }
        }

        /// <summary>版 2.81 でフラットにした画面：練習場・特訓の提案・目覚め・収支報告・交渉・お知らせの会議。</summary>
        static IEnumerator NewUi(GameRunner game)
        {
            var dialogs = (ClubDialogView)Get(game, "_dialogs");
            var session = game.Session;
            foreach (bool narrow in new[] { false, true })
            {
                string tail = narrow ? "_narrow" : "";
                if (narrow)
                {
                    PlayModeWindow.SetCustomRenderingResolution(1440, 1080, "1440x1080");
                    yield return Wait(15);
                }

                if ((bool)Call(session, "DebugCreateTrainingProposal"))
                {
                    Set(game, "_trainingOpen", true);
                    yield return Wait(40);
                    Shot("proposal" + tail);
                    var list = session.TrainingCandidates(session.CurrentTrainingProposal);
                    session.AcceptTraining(list[list.Count / 2].Player);
                    Call(game, "CloseTraining");
                }

                dialogs.Open(ClubDialogView.Kind.Training);
                yield return Wait(40);
                Shot("training" + tail);
                dialogs.Close();
                yield return Wait(10);

                session.DebugAwakenOne();
                yield return Wait(60);
                Shot("awaken" + tail);
                if (session.PendingAwakening != null) session.DismissAwakening();
                Call(game, "CloseAwakening");
                yield return Wait(10);

                session.DebugCreateMonthReport();
                if (narrow)
                {
                    session.PendingMonthReport.SquadWages = new System.Numerics.BigInteger(123456789012);
                    session.PendingMonthReport.Coins = new System.Numerics.BigInteger(9876543210123);
                }

                SetEnum(game, "_phase", "MonthReport");
                yield return Wait(30);
                Shot("month" + tail);
                session.DismissMonthReport();
                SetEnum(game, "_phase", "Idle");
                yield return Wait(10);

                foreach (string kind in new[] { "DebugOpenSigning", "DebugOpenTransfer" })
                {
                    Call(game, kind);
                    float[] at = narrow ? new[] { 6f } : new[] { 2f, 4f, 6.5f };
                    foreach (float t in at) yield return MeetingShot(game, kind.Substring(9) + tail, t);
                    float choice = MeetingRoomView.ChoiceAt(kind == "DebugOpenTransfer");
                    yield return MeetingShot(game, kind.Substring(9) + tail + "_choice", choice);
                    session.EndNegotiation();
                    Set(session.CurrentStory, "Roll", kind == "DebugOpenSigning" ? 0d : 0.0001d);
                    Set(game, "_meetingSuccess", Call(game, "PredictedMeetingOutcome"));
                    for (float t = choice + 1f; t < choice + (narrow ? 4f : 14f); t += narrow ? 2f : 1.6f)
                        yield return MeetingShot(game, kind.Substring(9) + tail + "_result", t);
                    Set(session, "_story", null);
                    Call(Get(game, "_meeting"), "Clear");
                    SetEnum(game, "_phase", "Idle");
                    Set(game, "_dayElapsed", -1f);
                    yield return Wait(10);
                }
            }

            PlayModeWindow.SetCustomRenderingResolution(Width, Height, "2424x1080");
            yield return Wait(15);
            foreach (var kind in new[] { ClubStoryKind.Ticket, ClubStoryKind.NewYear, ClubStoryKind.PromiseBroken, ClubStoryKind.WinterBreak, ClubStoryKind.ContractExpiry })
            {
                var player = session.PlayerClub.Squad[3];
                var story = new ClubStory { Kind = kind };
                Set(story, "PlayerId", player.Id);
                Set(story, "Incoming", player);
                Set(session, "_story", story);
                SetEnum(game, "_phase", "Story");
                foreach (float t in kind == ClubStoryKind.ContractExpiry ? new[] { 1.5f, 5f, 11f } : new[] { 5.5f })
                    yield return MeetingShot(game, "meeting_" + kind, t);
                Set(session, "_story", null);
                Call(Get(game, "_meeting"), "Clear");
                SetEnum(game, "_phase", "Idle");
                Set(game, "_dayElapsed", -1f);
                yield return Wait(10);
            }
        }

        static IEnumerator MeetingShot(GameRunner game, string name, float at)
        {
            for (int i = 0; i < 12; i++)
            {
                if (Get(game, "_phase").ToString() != "Story") yield break;
                Set(game, "_dayElapsed", at);
                yield return null;
            }

            Shot(name + "_" + at.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_'));
        }

        /// <summary>メイン画面で同じ場所に重なっている人の、2D と 3D の状態を記録に書く（20 秒ごとに 6 回）。</summary>
        static IEnumerator CrowdReport(GameRunner game)
        {
            for (int round = 1; round <= 6; round++)
            {
                yield return Wait(600);
                var crowd = Get(game, "_crowd");
                var walkers = (IDictionary)Get(Get(crowd, "_inner"), "_walkers");
                var actors = new List<object>();
                foreach (var a in (IEnumerable)Get(Get(crowd, "_host"), "_mainActorList"))
                    if (Get(a, "Go") as GameObject != null) actors.Add(a);
                float radius = (float)Get(Get(crowd, "_host"), "CharRadius");
                int pairs = 0;
                var done = new HashSet<object>();
                for (int i = 0; i < actors.Count; i++)
                for (int k = i + 1; k < actors.Count; k++)
                {
                    float gap = Vector3.Distance(((GameObject)Get(actors[i], "Go")).transform.position, ((GameObject)Get(actors[k], "Go")).transform.position);
                    if (gap > radius) continue;
                    pairs++;
                    foreach (var a in new[] { actors[i], actors[k] })
                    {
                        if (!done.Add(a)) continue;
                        string id = (string)Get(a, "Id");
                        var w = walkers.Contains(id) ? walkers[id] : null;
                        Status("CROWD " + round + " " + Get(a, "Name") + " " + id + " 3D=" + ((GameObject)Get(a, "Go")).transform.position.ToString("0.0") + " 目標=" + ((Vector3)Get(a, "TargetPos")).ToString("0.0")
                            + " " + Get(a, "State") + " 固定=" + Get(a, "Pinned") + " 静止=" + Get(a, "Stationary") + " すり抜け=" + ((float)Get(a, "GhostTimer")).ToString("0.0")
                            + (w == null ? "" : " 2D=" + Get(w, "Feet") + " 行き先=" + Get(w, "Target") + " 歩く=" + Get(w, "Walking") + " 止め=" + Get(w, "Held") + " 区画=" + Get(w, "Zone") + " 待ち=" + ((float)Get(w, "IdleUntil")).ToString("0.0") + " 時計=" + ((float)Get(Get(crowd, "_inner"), "_time")).ToString("0.0")));
                    }
                }

                Status("CROWD " + round + " 重なっている組 " + pairs + " / " + actors.Count + " 人");
                Shot("crowd_" + round);
            }
        }

        static IEnumerator Main()
        {
            yield return Wait(60);
            Shot("main");
        }

        /// <summary>スタジアムの 4 つのタブ・選手の切り替え・首位・最下位・シーズンの初め・縦長（セーブは終わったら戻る）。</summary>
        static IEnumerator Stadium(GameRunner game)
        {
            var dialogs = (ClubDialogView)Get(game, "_dialogs");
            var club = game.Session.PlayerClub;
            dialogs.Open(ClubDialogView.Kind.Stadium);
            foreach (var page in new[] { "Table", "Goals", "Assists", "Ratings" })
            {
                SetEnum(dialogs, "_stadiumPage", page);
                yield return Wait(40);
                Shot("stadium_" + page);
            }

            // 選手を続けて切り替える（ランキングの上から 12 人）
            float worst = 0f;
            var ranks = (System.Collections.IList)Get(dialogs, "_nsRanks");
            for (int i = 0; i < 12 && i < ranks.Count; i++)
            {
                var rank = ranks[i];
                var player = (Player)rank.GetType().GetField("Player").GetValue(rank);
                Set(dialogs, "_fsSelectedId", player.Id);
                for (int f = 0; f < 12; f++)
                {
                    float before = Time.realtimeSinceStartup;
                    yield return null;
                    worst = Mathf.Max(worst, Time.realtimeSinceStartup - before);
                }

                if (i == 4) Shot("stadium_other_player");
            }

            Status("STADIUM 選手の切り替え いちばん長い 1 コマ " + (worst * 1000f).ToString("0") + " ms");

            // 長い名前・首位・最下位・ランキングが空
            string name = club.Name;
            int points = club.LeaguePoints;
            club.Name = "ナマケモノ・ワンダラーズ";
            foreach (var p in club.Squad) { p.Name = "あいうえおかきくけこ"; break; }
            foreach (var c in new[] { ("top", 200), ("bottom", -5) })
            {
                club.LeaguePoints = c.Item2;
                dialogs.Open(ClubDialogView.Kind.Stadium);
                yield return Wait(20);
                Shot("stadium_" + c.Item1);
            }

            foreach (var p in club.Squad) { p.SeasonGoals = 99; break; }
            dialogs.Open(ClubDialogView.Kind.Stadium);
            SetEnum(dialogs, "_stadiumPage", "Goals");
            yield return Wait(40);
            Shot("stadium_longname");
            foreach (var other in game.Session.Clubs)
                foreach (var p in other.Squad) p.SeasonGoals = 0;
            dialogs.Open(ClubDialogView.Kind.Stadium);
            SetEnum(dialogs, "_stadiumPage", "Goals");
            yield return Wait(20);
            Shot("stadium_empty");

            club.Name = name;
            club.LeaguePoints = points;
            PlayModeWindow.SetCustomRenderingResolution(1440, 1080, "1440x1080");
            yield return Wait(10);
            foreach (var page in new[] { "Table", "Ratings" })
            {
                dialogs.Open(ClubDialogView.Kind.Stadium);
                SetEnum(dialogs, "_stadiumPage", page);
                yield return Wait(40);
                Shot("stadium_narrow_" + page);
            }

            PlayModeWindow.SetCustomRenderingResolution(Width, Height, "2424x1080");
            yield return Wait(10);
            dialogs.Close();
            yield return Wait(20);
            Shot("stadium_closed");
        }

        static IEnumerator Clubhouse(GameRunner game, bool staffPage)
        {
            var dialogs = Get(game, "_dialogs");
            var club = game.Session.PlayerClub;
            ((ClubDialogView)dialogs).Open(ClubDialogView.Kind.Clubhouse);
            SetEnum(dialogs, "_page", staffPage ? "Staff" : "Players");
            yield return Wait(60);

            var people = new List<KeyValuePair<string, AdvFace>>();
            if (staffPage)
            {
                foreach (var entry in (IEnumerable)Get(dialogs, "_ncStaff"))
                    if (Get(entry, "Staff") is StaffMember s) people.Add(new KeyValuePair<string, AdvFace>(s.Id, AdvLook.FaceFor(s.Name, s.Gender == Gender.Male)));
            }
            else
            {
                foreach (Player p in (IEnumerable)Get(dialogs, "_roster"))
                    people.Add(new KeyValuePair<string, AdvFace>(p.Id, AdvLook.FaceFor(p.Name, p.Gender == Gender.Male)));
            }

            // 眉の種類ごとに 1 人ずつ
            var seen = new HashSet<string>();
            foreach (var person in people)
            {
                if (!seen.Add(person.Value.Brow)) continue;
                Set(dialogs, staffPage ? "_ncStaffSelectedId" : "_selectedPlayerId", person.Key);
                yield return Wait(75);
                Shot((staffPage ? "staff" : "player") + "_brow" + person.Value.Brow + "_mouth" + person.Value.Mouth);
            }

            ((ClubDialogView)dialogs).Close();
            yield return Wait(10);
        }

        /// <summary>劇を始め、台詞が出そろうたびに 1 枚とって、タップで進める。選ぶ所に来たら終わる。</summary>
        static IEnumerator Play(GameRunner game, string name, Func<bool> start)
        {
            var stage = Main3DHook.Theater as TheaterStage;
            if (stage == null) throw new Exception("劇の舞台が無い");
            if (!start()) throw new Exception(name + " を始められない");
            for (int i = 0; i < 300 && (stage.ActiveDirector == null || stage.ActiveDirector.IsPreparing); i++) yield return null;
            int quiet = 0;
            for (int frame = 0, taken = 0; frame < 3000 && taken < 16; frame++)
            {
                var director = stage.ActiveDirector;
                if (director == null) break;
                bool speech = director.Mode == TheaterDirector.PlayMode.Speech && !director.IsSpeechRevealing;
                bool result = director.Mode == TheaterDirector.PlayMode.Result;
                quiet = speech || result ? quiet + 1 : 0;
                if (quiet == 0 && frame > 0 && frame % 45 == 0 && director.Mode == TheaterDirector.PlayMode.Action)
                    Shot(name + "_" + (++taken).ToString("00") + "_move");
                if (quiet >= 20)
                {
                    quiet = 0;
                    Shot(name + "_" + (++taken).ToString("00"));
                    if (director.AwaitingChoice) break;
                    director.OnTap();
                }

                yield return null;
            }

            if (stage.IsPlaying) Call(stage, "Close", false);
            if (name == "sponsoroffer") Call(game, "DeclineSponsorOffer"); // 残すと、次の場面の前に契約の画面が開く
            Set(game, "_sponsorOpen", false);
            yield return Wait(10);
        }

        static IEnumerator TestPlay(GameRunner game, Func<bool> begin, string name, double seconds)
        {
            Time.captureDeltaTime = 0f; // 実機と同じ、本当の時間で動かす
            yield return Wait(10);
            if (!begin()) throw new Exception("テスト自動プレイを始められない");
            string real = File.ReadAllText(SavePath); // 始めるときに今の状態で 1 回書くので、そのあとの中身と比べる
            double start = EditorApplication.timeSinceStartup;
            double next = start + 20;
            while (game.TestAutoPlayRunning && EditorApplication.timeSinceStartup - start < seconds)
            {
                if (EditorApplication.timeSinceStartup >= next)
                {
                    next += name == "testplay" ? 40 : 300;
                    Shot(name);
                }

                yield return null;
            }

            var date = game.Session != null ? game.Session.Time.CurrentDate.ToString("yyyy-MM-dd") : "なし";
            game.StopTestAutoPlay("道具から止めた"); // もう終わっていれば何もしない
            double stop = EditorApplication.timeSinceStartup;
            while (game.TestAutoPlayRunning && EditorApplication.timeSinceStartup - stop < 150) yield return null;
            bool same = File.ReadAllText(SavePath) == real;
            Status(name.ToUpperInvariant() + " 止まった=" + !game.TestAutoPlayRunning + " テスト中の日付=" + date
                + " 戻した日付=" + (game.Session != null ? game.Session.Time.CurrentDate.ToString("yyyy-MM-dd") : "なし") + " 本番のセーブが同じ=" + same);
            yield return Wait(30);
            Shot(name + "_after");

            string root = Path.Combine(Application.persistentDataPath, "test-autoplay");
            var runs = Directory.Exists(root) ? Directory.GetDirectories(root, "run_*") : new string[0];
            Array.Sort(runs, string.CompareOrdinal);
            if (runs.Length > 0)
            {
                string to = Path.Combine(ShotsDir, name);
                if (Directory.Exists(to)) Directory.Delete(to, true);
                Directory.CreateDirectory(to);
                foreach (var file in Directory.GetFiles(runs[runs.Length - 1])) File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
            }

            if (!game.TestAutoPlayRunning && (bool)Call(game, "OpenTestResults"))
            {
                yield return Wait(20);
                Shot(name + "_results");
                Set(game, "_testTab", 2);
                Call(game, "LoadTestResult");
                yield return Wait(20);
                Shot(name + "_results_image");
                Set(game, "_testTab", 3);
                Call(game, "LoadTestResult");
                yield return Wait(20);
                Shot(name + "_results_variety");
                Call(game, "CloseTestResults");
            }

            Time.captureDeltaTime = FrameSeconds;
        }

        static IEnumerator Match(GameRunner game)
        {
            var session = game.Session;
            for (int day = 0; day < 370 && session.PlayerFixtureOnCurrentDate() == null; day++)
                Set(session.Time, "<CurrentDate>k__BackingField", session.Time.CurrentDate.AddDays(1));
            var fixture = session.PlayerFixtureOnCurrentDate();
            if (fixture == null || fixture.Result != null) throw new Exception("これからの試合が見つからない");

            Set(game, "_playerFixtureCached", false);
            Call(game, "OpenLineup");
            foreach (float at in new[] { 3f, 7.5f, 11.5f, 13.8f, 16.2f, 17.2f })
            {
                // 絵の用意（選手の写真と 3D のピッチ）に何コマかかかるので、同じ時刻で待つ
                for (int i = 0; i < 50; i++)
                {
                    Set(game, "_openingTime", at);
                    yield return null;
                }

                Shot("match_opening_" + at.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_'));
            }

            Call(game, "ConfirmLineup");
            yield return Wait(40);
            Shot("match_play");
            float length = (float)Call(game, "AdvanceSeconds");
            Set(game, "_dayElapsed", length * 0.5f);
            yield return Wait(30);
            Shot("match_half");
            Set(game, "_dayElapsed", length);
            for (int step = 0; step < 4; step++)
            {
                yield return Wait(step == 0 ? 110 : 130);
                Shot("match_after_" + step);
                Call(game, "ContinuePostMatch");
            }
        }

        /// <summary>試合を終わらせ、得点だけを書きかえて、選手と監督のインタビューを撮る（セーブは終わったら戻る）。</summary>
        static IEnumerator Interview(GameRunner game)
        {
            yield return PlayMatch(game);
            Call(game, "ContinuePostMatch"); // ヒーローインタビューへ

            var session = game.Session;
            var fixture = (SoccerClub.Competition.Fixture)Get(game, "_liveFixture");
            var club = session.PlayerClub;
            var result = fixture.Result;
            bool home = result.Home == club;
            var cases = new[] { ("win", 2, 0, false), ("draw", 1, 1, false), ("lose1", 0, 1, false), ("lose3", 0, 3, false), ("losepk", 1, 1, true) };
            for (int step = 0; step < 2; step++)
            {
                foreach (var c in cases)
                {
                    result.HomeGoals = home ? c.Item2 : c.Item3;
                    result.AwayGoals = home ? c.Item3 : c.Item2;
                    result.DecidedByPenalty = c.Item4;
                    result.PenaltyWinner = c.Item4 ? (home ? result.Away : result.Home) : null;
                    float worst = 0f;
                    for (int i = 0; i < 70; i++)
                    {
                        Set(game, "_postTime", 0.5f + i * FrameSeconds);
                        float before = Time.realtimeSinceStartup;
                        yield return null;
                        worst = Mathf.Max(worst, Time.realtimeSinceStartup - before);
                        // 口を開いたコマも 1 枚（答えが出ている間）
                        if (i == 45 || i == 50) Shot((step == 0 ? "hero_" : "manager_") + c.Item1 + (i == 45 ? "_a" : "_b"));
                    }

                    Status("INTERVIEW " + (step == 0 ? "hero " : "manager ") + c.Item1 + " いちばん長い 1 コマ " + (worst * 1000f).ToString("0") + " ms");
                }

                Call(game, "ContinuePostMatch");
                yield return Wait(5);
            }
        }

        /// <summary>次の自クラブの試合を最後まで進め、試合後のボードを出す。</summary>
        static IEnumerator PlayMatch(GameRunner game)
        {
            var session = game.Session;
            for (int day = 0; day < 370 && session.PlayerFixtureOnCurrentDate() == null; day++)
                Set(session.Time, "<CurrentDate>k__BackingField", session.Time.CurrentDate.AddDays(1));
            var fixture = session.PlayerFixtureOnCurrentDate();
            if (fixture == null || fixture.Result != null) throw new Exception("これからの試合が見つからない");
            Set(game, "_playerFixtureCached", false);
            Call(game, "OpenLineup");
            yield return Wait(30);
            Call(game, "ConfirmLineup");
            yield return Wait(30);
            Set(game, "_dayElapsed", (float)Call(game, "AdvanceSeconds"));
            yield return Wait(110);
        }

        /// <summary>試合を終わらせ、得点と金額を書きかえて「試合開催情報」を撮る（セーブは終わったら戻る）。</summary>
        static IEnumerator MatchInfo(GameRunner game)
        {
            yield return PlayMatch(game);
            var club = game.Session.PlayerClub;
            var fixture = (SoccerClub.Competition.Fixture)Get(game, "_liveFixture");
            var result = fixture.Result;
            if (fixture.Home != club) SwapSides(fixture);
            fixture.StadiumCapacity = 7375;
            fixture.Attendance = 4705;
            fixture.GateIncome = 79980000;
            fixture.AdvertisingSpent = 2640000;
            fixture.OperatingPaid = 21220000;
            fixture.OperatingRequired = 21220000;
            fixture.HomeAppearancePaid = 800000;
            fixture.HomeWinPaid = 0;
            fixture.AwayAppearancePaid = 800000;
            fixture.AwayWinPaid = 300000;
            foreach (var name in new[] { "win", "lose", "pk", "short", "huge", "away", "narrow" })
            {
                result.DecidedByPenalty = name == "pk";
                result.PenaltyWinner = name == "pk" ? club : null;
                result.HomePk = 5;
                result.AwayPk = 4;
                result.HomeGoals = name == "lose" ? 0 : name == "win" ? 2 : 1;
                result.AwayGoals = name == "lose" ? 3 : 1;
                if (name == "short") { fixture.OperatingPaid = 9000000; fixture.GateIncome = 5000000; }
                if (name == "huge")
                {
                    fixture.StadiumCapacity = 100000;
                    fixture.Attendance = 100000;
                    fixture.GateIncome = 1234567890000;
                    fixture.AdvertisingSpent = 123456780000;
                    fixture.OperatingPaid = 123456780000;
                    fixture.OperatingRequired = 1234567890000;
                    fixture.HomeAppearancePaid = 12345670000;
                    fixture.HomeWinPaid = 12345670000;
                }

                if (name == "away") SwapSides(fixture);
                if (name == "narrow")
                {
                    SwapSides(fixture);
                    PlayModeWindow.SetCustomRenderingResolution(1440, 1080, "1440x1080");
                    yield return Wait(10);
                }

                Call(game, "CaptureSupporters");
                SetEnum(game, "_phase", "Settlement");
                for (int i = 0; i < 12; i++)
                {
                    Set(game, "_dayElapsed", 0f);
                    yield return null;
                }

                Shot("matchinfo_" + name);
            }

            PlayModeWindow.SetCustomRenderingResolution(Width, Height, "2424x1080");
            yield return Wait(10);
        }

        static void SwapSides(SoccerClub.Competition.Fixture fixture)
        {
            var home = fixture.Home;
            fixture.Home = fixture.Away;
            fixture.Away = home;
            home = fixture.Result.Home;
            fixture.Result.Home = fixture.Result.Away;
            fixture.Result.Away = home;
        }

        /// <summary>自クラブの選手で 5 種類の能力アイコンを拾い、出た量・詳細の増え方・元の量との平均の差を記録に書く。</summary>
        static void Pickups(GameRunner game)
        {
            var session = game.Session;
            var kinds = new[] { PickupKind.Shoot, PickupKind.Dribble, PickupKind.Pass, PickupKind.Defense, PickupKind.Stamina };
            int bad = 0, count = 0;
            double sum = 0d, raw = 0d;
            string sample = "";
            foreach (var player in session.PlayerClub.Squad)
            {
                foreach (var kind in kinds)
                {
                    int stat = GameSession.PickupStat(kind);
                    double offenseDefense, stamina;
                    ClubMath.PracticeMultiplier(session.PlayerClub, player, out offenseDefense, out stamina);
                    double plain = ClubMath.TrainingBaseAdd * (kind == PickupKind.Stamina ? stamina : offenseDefense) * (Player.IsAttackStat(stat) ? Player.AttackSplitFactor : 1d);
                    int before = player.DisplayStat(stat);
                    double gain;
                    string name;
                    if (!session.CollectPickupStat(player.Id, kind, out gain, out name)) { bad++; continue; }
                    count++;
                    sum += gain;
                    raw += plain;
                    if (gain != Math.Floor(gain) || gain < 1d || player.DisplayStat(stat) - before != (int)gain) bad++;
                    if (count <= 10) sample += " " + plain.ToString("0.00") + "→" + gain.ToString("0.###");
                }
            }

            Status("PICKUP " + count + " 回、おかしいもの " + bad + "、平均 " + (raw / count).ToString("0.000") + " → " + (sum / count).ToString("0.000") + "、例" + sample);
        }

        // ---- 絵をとる ----

        static void FindView()
        {
            var type = typeof(Editor).Assembly.GetType("UnityEditor.PlayModeView");
            var find = type != null ? type.GetMethod("GetMainPlayModeView", Any) : null;
            _view = find != null ? find.Invoke(null, null) : null;
            _size = type != null ? type.GetMethod("RenderView", Any) : null;
            _target = type != null ? type.GetField("m_TargetTexture", Any) : null;
            _render = typeof(EditorGUIUtility).GetMethod("RenderPlayModeViewCamerasInternal", Any);
            if (_view == null || _size == null || _render == null || _target == null)
            {
                _render = null;
                throw new Exception("Game ビューの描き方が変わった（view=" + (_view != null) + " size=" + (_size != null) + " target=" + (_target != null) + "）");
            }
        }

        /// <summary>
        /// Game ビューの絵（カメラと OnGUI）を、窓を描かずに作る。PlayModeView.RenderView は窓を描く時でないと大きさを合わせるだけなので、
        /// そのあとの描く所を直接呼ぶ。
        /// </summary>
        static void RenderGame()
        {
            _size.Invoke(_view, new object[] { Vector2.zero, false });
            var target = _target.GetValue(_view) as RenderTexture;
            if (target == null) return;
            var before = RenderTexture.active;
            var parameters = _render.GetParameters();
            var args = new object[parameters.Length];
            for (int i = 0; i < args.Length; i++)
            {
                var type = parameters[i].ParameterType;
                if (type == typeof(RenderTexture)) args[i] = target;
                else if (type == typeof(int)) args[i] = 0;                             // 画面 1
                else if (type == typeof(Vector2)) args[i] = new Vector2(-5000f, -5000f); // マウスは画面の外
                else if (type == typeof(bool)) args[i] = parameters[i].Name.IndexOf("gui", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            _render.Invoke(null, args);
            RenderTexture.active = before;
        }

        static void Shot(string name)
        {
            var source = _target.GetValue(_view) as RenderTexture;
            if (source == null) throw new Exception("Game ビューの絵が無い");
            var before = RenderTexture.active;
            var flat = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            // Direct3D では上下が逆に入っている
            Graphics.Blit(source, flat, new Vector2(1f, SystemInfo.graphicsUVStartsAtTop ? -1f : 1f), new Vector2(0f, SystemInfo.graphicsUVStartsAtTop ? 1f : 0f));
            RenderTexture.active = flat;
            var picture = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
            picture.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(flat);
            File.WriteAllBytes(Path.Combine(ShotsDir, (++_shots).ToString("00") + "_" + name + ".png"), picture.EncodeToPNG());
            UnityEngine.Object.Destroy(picture);
        }

        static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        // ---- ゲーム側の非公開の中身 ----

        static FieldInfo Field(object target, string name)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, Any);
                if (field != null) return field;
            }

            throw new Exception(target.GetType().Name + " に " + name + " が無い（名前が変わった）");
        }

        static object Get(object target, string name)
        {
            var property = target.GetType().GetProperty(name, Any);
            return property != null ? property.GetValue(target) : Field(target, name).GetValue(target);
        }

        static void Set(object target, string name, object value) => Field(target, name).SetValue(target, value);

        static void SetEnum(object target, string name, string value)
        {
            var field = Field(target, name);
            field.SetValue(target, Enum.Parse(field.FieldType, value));
        }

        static object Call(object target, string name, params object[] args)
        {
            foreach (var method in target.GetType().GetMethods(Any))
                if (method.Name == name && method.GetParameters().Length == args.Length) return method.Invoke(target, args);
            throw new Exception(target.GetType().Name + " に " + name + " が無い（名前が変わった）");
        }

        static void Status(string message)
        {
            try
            {
                Directory.CreateDirectory(Builds);
                File.AppendAllText(StatusPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Shots] 記録を書けない: " + e.Message);
            }
        }
    }
}
#endif
