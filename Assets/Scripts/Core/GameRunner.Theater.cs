using System.Collections.Generic;
using SoccerClub.Competition;
using SoccerClub.Data;
using SoccerClub.Match;
using SoccerClub.UI;

namespace SoccerClub.Core
{
    /// <summary>
    /// 本編の 3D の劇（版 2.59）。日常イベント・季節のイベント・「友達になる」を、合う台本があれば劇で見せる。
    /// 劇の間は日送りもメイン画面も止める。台本が無いとき、メイン画面の設定が 2D のときは今までの会話を出す。
    /// 親友・恋人・夫婦の関係イベントは、注目劇（続きものの劇）ができるまで今までの会話のまま。
    /// </summary>
    public sealed partial class GameRunner
    {
        bool _theaterShown;
        bool _theaterSeason;
        bool _theaterAward;
        BuiltTheater _theaterBuilt;
        bool _cutTheaterPending; // スポンサー打ち切りの劇を、まだ始めようとしていない
        string _theaterFriendA;
        string _theaterFriendB;
        string _theaterStoryA;
        string _theaterStoryB;
        System.DateTime _theaterPlayedDate;

        /// <summary>本編で組み立てた劇のうち、終わったあとに続きの処理があるもの。</summary>
        enum BuiltTheater
        {
            None,
            LockerRoom,
            SponsorCut,
            SponsorOffer
        }

        static bool TheaterPlaying
        {
            get { return Main3DHook.Theater != null && Main3DHook.Theater.IsPlaying; }
        }

        /// <summary>Update の先頭で呼ぶ。劇の間は true（その回の Update をやめる）。終わったら結果を反映する。</summary>
        bool UpdateTheater()
        {
            _miniEvents.TheaterDaily = StartDailyTheater;
            _miniEvents.TheaterExtraPractice = StartExtraPracticeTheater;
            _miniEvents.HasExtraPracticeTheater = HasExtraPracticeTheater;
            _miniEvents.TheaterFriend = StartFriendTheater;
            _miniEvents.TheaterStory = StartStoryTheater;
            if (TheaterPlaying)
            {
                _theaterShown = true;
                Main3DHook.Theater.Auto = _autoPlay || _fullAuto;
                return true;
            }

            if (!_theaterShown) return false;
            _theaterShown = false;
            FinishTheater();
            return false;
        }

        void FinishTheater()
        {
            string a = _theaterFriendA;
            string b = _theaterFriendB;
            string storyA = _theaterStoryA;
            string storyB = _theaterStoryB;
            bool season = _theaterSeason;
            _theaterFriendA = null;
            _theaterFriendB = null;
            _theaterStoryA = null;
            _theaterStoryB = null;
            _theaterSeason = false;
            bool award = _theaterAward;
            _theaterAward = false;
            var built = _theaterBuilt;
            _theaterBuilt = BuiltTheater.None;
            if (Session == null) return;
            if (built != BuiltTheater.None)
            {
                // 途中で作れなくなったときは続きの処理をしない。同じ場面の今までの画面が、最初から出る
                if (Main3DHook.Theater != null && Main3DHook.Theater.Completed) FinishBuiltTheater(built);
                else if (built == BuiltTheater.SponsorCut) _cutStarted = UnityEngine.Time.unscaledTime;
                else if (built == BuiltTheater.SponsorOffer) _sponsorOpen = Session.HasSponsorOffer; // もう選んだあとなら開かない
                return;
            }

            if (award)
            {
                if (OpenChampions(true)) return; // 閉じたら UpdateChampions が次の日へ進める
                if (_phase == DayPhase.Settlement) FinishAdvancedDay();
                return;
            }

            if (OpenChampions(false)) return; // デバッグメニューから見たとき

            if (!string.IsNullOrEmpty(storyA) && !string.IsNullOrEmpty(storyB))
                Session.ViewStoryEpisode(storyA, storyB);
            if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b))
                Session.CompleteRelationEvent(a, b, RelationStage.Friend);
            if (season && _phase == DayPhase.Story && IsSeasonalMeeting())
            {
                Session.ApplyOpenStory();
                FinishMeeting();
            }
        }

        bool StartTheater(TheaterKind kind, string trigger, string idA, string idB, string note, string scriptId = null)
        {
            if (Main3DHook.Theater == null || TheaterPlaying || !AvatarPhotos.WantsMain3D() || AdvPreviewOpen) return false;
            if (Session == null || Session.PlayerClub == null) return false;
            Player a;
            Player b;
            StaffMember unused;
            if (!Session.TryClubPerson(idA, out a, out unused) || a == null) return false;
            if (!Session.TryClubPerson(idB, out b, out unused) || b == null || a == b) return false;
            bool started = Main3DHook.Theater.TryStart(new TheaterRequest
            {
                Kind = kind,
                Trigger = trigger,
                Stage = Session.Relations.StageBetween(a.Id, b.Id),
                A = a,
                B = b,
                EmblemIndex = Session.PlayerClub.EmblemIndex,
                Note = note,
                ScriptId = scriptId
            });
            if (started)
            {
                _theaterShown = true;
                _theaterPlayedDate = Session.Time.CurrentDate.Date;
                Main3DHook.Theater.Auto = _autoPlay || _fullAuto;
            }

            return started;
        }

        void FinishBuiltTheater(BuiltTheater kind)
        {
            switch (kind)
            {
                case BuiltTheater.LockerRoom:
                    if (_phase == DayPhase.LockerRoom) FinishLockerRoom();
                    break;
                case BuiltTheater.SponsorCut:
                    if (_phase == DayPhase.SponsorCut) DismissSponsorCut();
                    break;
            }
        }

        /// <summary>本編で組み立てた劇を始める。kind が None なら、見るだけで、終わっても何もしない（デバッグメニュー）。</summary>
        bool PlayBuilt(BuiltTheaterRequest request, BuiltTheater kind)
        {
            if (Main3DHook.Theater == null || TheaterPlaying || !AvatarPhotos.WantsMain3D() || AdvPreviewOpen) return false;
            if (!Main3DHook.Theater.TryStartBuilt(request)) return false;
            _theaterBuilt = kind;
            _theaterShown = true;
            Main3DHook.Theater.Auto = _autoPlay || _fullAuto;
            return true;
        }

        /// <summary>
        /// 劇が閉じてから、次の Update で続きの処理をするまでの 1 コマ。今までの画面が一瞬見えないように、黒い幕を描く。
        /// waiting は、次の Update で劇を始めるのを待っているとき。
        /// </summary>
        bool DrawTheaterCurtain(bool waiting = false)
        {
            if (_theaterBuilt == BuiltTheater.None && !waiting) return false;
            var matrix = UnityEngine.GUI.matrix;
            UnityEngine.GUI.matrix = UnityEngine.Matrix4x4.identity;
            UnityEngine.GUI.color = UnityEngine.Color.black;
            UnityEngine.GUI.DrawTexture(new UnityEngine.Rect(0f, 0f, UnityEngine.Screen.width, UnityEngine.Screen.height), UnityEngine.Texture2D.whiteTexture);
            UnityEngine.GUI.color = UnityEngine.Color.white;
            UnityEngine.GUI.matrix = matrix;
            return true;
        }

        /// <summary>
        /// 試合前のロッカールームの劇。監督・キャプテン・選手 2 人（先発でキャプテンの次に総合力の高い順）が出る。
        /// 試合画面かメイン画面の設定が 2D のとき、4 人がそろわないときは false（今までの画面を出す）。
        /// 試合の 3D（MatchScreenView.Prepare3D）は劇と同じレイヤーの光を使うので、劇が閉じてから用意する。
        /// </summary>
        bool StartLockerTheater(LockerTalk talk, Fixture fixture, Club club, TeamSheet own, BuiltTheater kind)
        {
            if (!MatchScreenView.Wants3D() || talk.Manager == null || talk.Captain == null) return false;
            var mates = new List<Player>();
            for (int i = 0; i < own.StartingXi.Length; i++)
            {
                var player = own.StartingXi[i] != null ? own.StartingXi[i].Player : null;
                if (player != null && player != talk.Captain && !mates.Contains(player)) mates.Add(player);
            }

            if (mates.Count < 2) return false;
            mates.Sort((a, b) => a.Overall != b.Overall ? b.Overall.CompareTo(a.Overall) : string.CompareOrdinal(a.Id, b.Id));

            const string manager = "監督";
            const string captain = "キャプテン";
            const string seated = "選手1";
            const string standing = "選手2";
            var team = new[] { captain, seated, standing };
            int emblem = club.EmblemIndex;
            var request = new BuiltTheaterRequest { Id = "locker_room", SetName = "ロッカールーム", EmblemIndex = emblem, AutoWait = LockerAutoWait };
            request.Roles.Add(TheaterRole.Of(manager, talk.Manager, manager, emblem, AvatarOutfit.Suit));
            request.Roles.Add(TheaterRole.Of(captain, talk.Captain, captain, emblem));
            request.Roles.Add(TheaterRole.Of(seated, mates[0], PositionUtility.GroupOf(mates[0].BestPosition()).ToString(), emblem));
            request.Roles.Add(TheaterRole.Of(standing, mates[1], PositionUtility.GroupOf(mates[1].BestPosition()).ToString(), emblem));

            // 幕が開くまでに済ませる。長いすは、入ってくる側に近い席に座る（右から＝長いす/2、左から＝長いす/1）
            var steps = request.Commands;
            steps.Add(new TheaterCommand(manager, "登場", "作戦ボード", face: "ふつう"));
            steps.Add(new TheaterCommand(standing, "登場", "ボードの右（右から）", face: "ふつう"));
            steps.Add(new TheaterCommand(captain, "登場", "長いす（右から）", face: "ふつう"));
            steps.Add(new TheaterCommand(captain, "動き", "座る"));
            steps.Add(new TheaterCommand(seated, "登場", "長いす（左から）", face: "ふつう"));
            steps.Add(new TheaterCommand(seated, "動き", "座る"));
            for (int i = 0; i < team.Length; i++) steps.Add(new TheaterCommand(team[i], "向く", manager));

            // AUTO のときは、作戦・げき・「おう！！」だけの短い形
            bool auto = _autoPlay;
            if (!auto)
            {
                var pages = TheaterCards.SplitForWindow(talk.Line(MatchScreenView.LockerSituation, null));
                for (int i = 0; i < pages.Count; i++)
                {
                    if (i == pages.Count - 1) steps.Add(new TheaterCommand(captain, "動き", "うなずく", withNext: true));
                    steps.Add(new TheaterCommand(manager, "セリフ", "", pages[i], "真剣", MatchScreenView.LockerSceneOpponent));
                }
            }

            var tactic = TheaterCards.SplitForWindow(talk.Line(MatchScreenView.LockerExplain, talk.Recommended));
            for (int i = 0; i < tactic.Count; i++)
            {
                if (i == tactic.Count - 1)
                    for (int k = 0; k < team.Length; k++) steps.Add(new TheaterCommand(team[k], "動き", "うなずく", withNext: true));
                steps.Add(new TheaterCommand(manager, "セリフ", "", tactic[i], "真剣", MatchScreenView.LockerSceneTactic));
            }

            steps.Add(new TheaterCommand(manager, "カメラ", "寄る", scene: MatchScreenView.LockerSceneTalk));
            var cheer = TheaterCards.SplitForWindow(talk.Line(MatchScreenView.LockerCheer, null));
            for (int i = 0; i < cheer.Count; i++) steps.Add(new TheaterCommand(manager, "セリフ", "", cheer[i], "ドヤ顔"));

            steps.Add(new TheaterCommand("", "カメラ", "引く", withNext: true));
            if (!auto)
            {
                // キャプテンは立って正面を向き、ほかの 3 人はキャプテンのほうを向く
                steps.Add(new TheaterCommand(captain, "向く", "正面", withNext: true));
                steps.Add(new TheaterCommand(captain, "動き", "立つ", withNext: true));
                steps.Add(new TheaterCommand(manager, "向く", captain, withNext: true));
                steps.Add(new TheaterCommand(seated, "向く", captain, withNext: true));
                steps.Add(new TheaterCommand(standing, "向く", captain)); // みんなの動きが終わるのを待つ
                steps.Add(new TheaterCommand(captain, "動き", "手を振る", withNext: true));
                steps.Add(new TheaterCommand(captain, "セリフ", "", talk.Line(MatchScreenView.LockerCaptain, null), "笑顔"));
            }

            var everyone = new[] { manager, captain, seated, standing };
            for (int i = 0; i < everyone.Length; i++) steps.Add(new TheaterCommand(everyone[i], "向く", "正面", withNext: true));
            if (auto) steps.Add(new TheaterCommand(captain, "動き", "立つ")); // 次の「立つ」と同時に始まる
            steps.Add(new TheaterCommand(seated, "動き", "立つ"));
            for (int i = 0; i < everyone.Length; i++)
            {
                steps.Add(new TheaterCommand(everyone[i], "表情", "笑顔", withNext: true));
                steps.Add(new TheaterCommand(everyone[i], "腕", "上げる", withNext: true));
                steps.Add(new TheaterCommand(everyone[i], "動き", "跳ねる", scene: i == 0 ? MatchScreenView.LockerSceneTeam : "", withNext: true));
            }

            steps.Add(new TheaterCommand("", "待つ", "1.6"));

            string info = OpeningInfo(fixture, club);
            request.DrawCards = (scene, seconds) => _matchScreenView.DrawLockerCards(talk, scene, seconds, info, _font);
            return PlayBuilt(request, kind);
        }

        const float LockerAutoWait = 1f; // AUTO でも、全体が 15 秒に収まるように短くする

        /// <summary>デバッグメニューから見るだけ。作戦も日付も変えない。今日が試合でなければ、次の試合の相手で見せる。</summary>
        bool DebugPlayLockerRoom()
        {
            if (!UnityEngine.Debug.isDebugBuild || Session == null || Session.PlayerClub == null) return false;
            var club = Session.PlayerClub;
            Fixture fixture = null;
            for (int day = 0; day < 370 && fixture == null; day++)
            {
                var today = Session.Calendar.FixturesOn(Session.Time.CurrentDate.Date.AddDays(day));
                for (int i = 0; i < today.Count; i++)
                    if (today[i].Home == club || today[i].Away == club) fixture = today[i];
            }

            if (fixture == null || fixture.Home == null || fixture.Away == null) return false;
            var own = new ManagerLineupAi().BuildSheet(club);
            var other = new ManagerLineupAi().BuildSheet(fixture.Home == club ? fixture.Away : fixture.Home);
            return StartLockerTheater(LockerTalk.Build(Session, fixture, club, own, other), fixture, club, own, BuiltTheater.None);
        }

        /// <summary>打ち切りの報告を劇で始める。フルオートと 2D の設定、始められないときは false（今までの画面を出す）。</summary>
        bool TryStartSponsorCutTheater()
        {
            if (!_cutTheaterPending || _title.Active) return false;
            _cutTheaterPending = false;
            if (_fullAuto || Session == null || Session.PendingSponsorCut == null) return false;
            return StartSponsorCutTheater(Session.PendingSponsorCut, BuiltTheater.SponsorCut);
        }

        /// <summary>
        /// スポンサー打ち切りの報告の劇。営業部の人が立って報告し、秘書は座って聞く。
        /// 営業部がいなくて秘書が報告するとき、秘書がいないときは 1 人で進める。
        /// </summary>
        bool StartSponsorCutTheater(SponsorCutNotice notice, BuiltTheater kind)
        {
            var club = Session.PlayerClub;
            string department;
            var speaker = MeetingRoomView.SponsorCutSpeaker(club, out department);
            if (speaker == null) return false;

            SponsorContract first = null;
            int count = 0;
            for (int i = 0; i < notice.Contracts.Count; i++)
            {
                if (notice.Contracts[i] == null) continue;
                if (first == null) first = notice.Contracts[i];
                count++;
            }

            if (first == null) return false;
            const string a = "A";
            const string b = "B";
            const string list = "一覧";
            var request = MeetingTheater("sponsor_cut", club, speaker, department);
            bool pair = request.Roles.Count > 1;
            var steps = request.Commands;
            var lines = MeetingRoomView.BuildCutLines(notice, speaker.Name);
            steps.Add(new TheaterCommand(a, "動き", "肩を落とす", withNext: true));
            AddSpeech(steps, a, lines[0], "冷や汗");
            if (pair)
            {
                // 秘書は、続きの報告を聞きながら驚く
                steps.Add(new TheaterCommand(b, "動き", "驚く", face: "驚き", withNext: true));
                steps.Add(new TheaterCommand(b, "しるし", "！？", withNext: true));
            }

            AddSpeech(steps, a, lines[1], "冷や汗", list);
            if (pair)
            {
                string reason = ClubMath.SponsorCutLabel(first.CutRank, first.CutLosses);
                AddSpeech(steps, b, reason.Contains("解消") ? "「" + reason + "」という約束でしたね…。" : reason + "で解消する、という約束でしたね…。", "涙");
            }

            steps.Add(new TheaterCommand(a, "しるし", "やる気", withNext: true));
            steps.Add(new TheaterCommand(a, "動き", "うなずく", withNext: true));
            AddSpeech(steps, a, "すぐに、次のスポンサーを探します！", "ふつう");
            steps.Add(new TheaterCommand("", "結果", "", first.Name + (count > 1 ? "（ほか " + (count - 1) + " 社）" : "") + "との契約が終わった。"));

            request.DrawCards = (scene, seconds) =>
            {
                TheaterCards.Title("スポンサー打ち切り", null, _font);
                if (scene == list) TheaterCards.SponsorList(notice.Contracts, _font);
            };
            return PlayBuilt(request, kind);
        }

        /// <summary>
        /// 新しいスポンサーとの契約の劇。契約・見送りの処理とセーブは、ボタンを押したときに 1 回だけ行う（そのあとの反応の途中で閉じても変わらない）。
        /// 選ぶ前に閉じたら、候補は残ったまま。営業部の人がいないときと 2D の設定のときは false（今までの画面を出す）。
        /// </summary>
        bool StartSponsorOfferTheater()
        {
            var offer = Session.PendingSponsorOffer;
            var club = Session.PlayerClub;
            var speaker = SponsorOfferView.FindSpeaker(club, offer.StaffName);
            if (speaker == null) return false;

            const string a = "A";
            const string b = "B";
            const string card = "契約の札";
            const string answer = "返事";
            var request = MeetingTheater("sponsor_offer", club, speaker, "営業部");
            bool pair = request.Roles.Count > 1;
            var steps = request.Commands;
            steps.Add(new TheaterCommand(a, "しるし", "キラキラ", withNext: true));
            steps.Add(new TheaterCommand(a, "動き", "手を振る", withNext: true));
            AddSpeech(steps, a, "新しいスポンサーを見つけてきました！", "笑顔");
            if (pair) AddSpeech(steps, b, offer.SponsorName + "ですね。条件を確かめてください。", "ふつう", card);
            steps.Add(new TheaterCommand(a, "選ぶ", "", "契約しますか？", "笑顔", card));

            request.DrawCards = (scene, seconds) =>
            {
                TheaterCards.Title("新しいスポンサー", null, _font);
                if (scene != card) return;
                var choice = TheaterCards.SponsorOffer(offer, Main3DHook.Theater.AwaitingChoice, _font);
                if (choice == SponsorChoice.None) return;
                bool accept = choice == SponsorChoice.Accept;
                if (accept) AcceptSponsorOffer();
                else DeclineSponsorOffer();

                var next = new List<TheaterCommand>();
                if (pair && accept) next.Add(new TheaterCommand(b, "動き", "うなずく", face: "笑顔", withNext: true));
                next.Add(new TheaterCommand(a, "動き", accept ? "跳ねる" : "うなずく", scene: answer, withNext: true));
                if (accept) AddSpeech(next, a, "ありがとうございます！　さっそく手続きを進めます！", "笑顔");
                else AddSpeech(next, a, "わかりました。また次の話を探してきます。", "ふつう");
                next.Add(new TheaterCommand("", "結果", "", offer.SponsorName + (accept ? "と契約した。" : "との契約は見送った。")));
                Main3DHook.Theater.Choose(next);
            };
            return PlayBuilt(request, BuiltTheater.SponsorOffer);
        }

        /// <summary>クラブ会議室の劇の形。秘書がいれば B として長机の左の席に座り、A（報告する人）は机の前に立って、2 人で向き合う。いなければ A が「左」に正面を向いて立つ。2 人ともスーツ。</summary>
        static BuiltTheaterRequest MeetingTheater(string id, Club club, StaffMember speaker, string title)
        {
            int emblem = club.EmblemIndex;
            var request = new BuiltTheaterRequest { Id = id, SetName = "クラブ会議室", EmblemIndex = emblem };
            request.Roles.Add(TheaterRole.Of("A", speaker, title, emblem, AvatarOutfit.Suit));
            var secretary = club.Front != null ? club.Front.Secretary : null;
            bool pair = secretary != null && secretary != speaker;
            if (pair)
            {
                request.Roles.Add(TheaterRole.Of("B", secretary, "秘書", emblem, AvatarOutfit.Suit));
                request.Commands.Add(new TheaterCommand("B", "登場", "長机（左から）", face: "ふつう"));
                request.Commands.Add(new TheaterCommand("B", "動き", "座る"));
            }

            request.Commands.Add(new TheaterCommand("A", "登場", pair ? "机の前（右から）" : "左（左から）", face: "ふつう"));
            request.Commands.Add(new TheaterCommand("A", "向く", pair ? "B" : "正面"));
            if (pair) request.Commands.Add(new TheaterCommand("B", "向く", "A"));
            return request;
        }

        /// <summary>セリフを足す。窓に入らない長さなら、何回かに分ける。</summary>
        static void AddSpeech(List<TheaterCommand> steps, string role, string line, string face, string scene = "")
        {
            var pages = TheaterCards.SplitForWindow(line);
            for (int i = 0; i < pages.Count; i++) steps.Add(new TheaterCommand(role, "セリフ", "", pages[i], face, i == 0 ? scene : ""));
        }

        /// <summary>デバッグメニューから見るだけ。仮の契約で見せ、ゲームのデータは変えない。</summary>
        bool DebugPlaySponsorCut(int count)
        {
            if (!UnityEngine.Debug.isDebugBuild || Session == null || Session.PlayerClub == null) return false;
            var notice = new SponsorCutNotice();
            for (int i = 0; i < count; i++)
            {
                var sample = SponsorCatalog.All[(i * 3 + 1) % SponsorCatalog.All.Length];
                notice.Contracts.Add(new SponsorContract { Name = sample.Name, CutRank = sample.CutRank, CutLosses = sample.CutLosses, Monthly = 12700000 + i * 3100000 });
            }

            return StartSponsorCutTheater(notice, BuiltTheater.None);
        }

        /// <summary>
        /// 優勝の場面（リーグとカップ）。試合リザルトを閉じたときに見せ、「CHAMPIONS」画面のあと次の日へ進む。
        /// メイン画面の設定が 2D のとき、3D が使えないときは「CHAMPIONS」画面だけを出す。
        /// </summary>
        bool StartAward(ClubTitle title)
        {
            if (PlayAward(title, _liveFixture))
            {
                _theaterAward = true;
                return true;
            }

            PrepareChampions(title, _liveFixture);
            return OpenChampions(true);
        }

        bool PlayAward(ClubTitle title, Competition.Fixture fixture)
        {
            if (title == ClubTitle.None || Main3DHook.Theater == null || TheaterPlaying || !AvatarPhotos.WantsMain3D() || AdvPreviewOpen) return false;
            var club = Session != null ? Session.PlayerClub : null;
            if (club == null) return false;
            var players = AwardPlayers(club, fixture);
            if (players.Count == 0) return false;
            if (!Main3DHook.Theater.TryStartAward(new AwardRequest
                {
                    Title = title == ClubTitle.League ? "リーグ優勝！" : "カップ優勝！",
                    Sub = club.Name,
                    Players = players,
                    EmblemIndex = club.EmblemIndex
                })) return false;
            PrepareChampions(title, fixture);
            _theaterShown = true;
            Main3DHook.Theater.Auto = _autoPlay || _fullAuto;
            return true;
        }

        /// <summary>並ぶ 11 人。決めた試合の先発から。まん中はキャプテン（先発でいちばん総合力の高い人。ロッカールームと同じ決め方）、次が GK。</summary>
        static List<Player> AwardPlayers(Club club, Competition.Fixture fixture)
        {
            LineupSlot[] xi = null;
            if (fixture != null && fixture.Result != null)
                xi = fixture.Home == club ? fixture.Result.HomeXi : fixture.Result.AwayXi;
            if (xi == null || xi.Length == 0 || xi[0] == null) xi = new ManagerLineupAi().BuildSheet(club).StartingXi;

            var rest = new List<Player>();
            Player keeper = null;
            for (int i = 0; i < xi.Length; i++)
            {
                if (xi[i] == null || xi[i].Player == null || rest.Contains(xi[i].Player)) continue;
                rest.Add(xi[i].Player);
                if (xi[i].Slot == Position.GK) keeper = xi[i].Player;
            }

            Player captain = null;
            for (int i = 0; i < rest.Count; i++)
                if (captain == null || rest[i].Overall > captain.Overall) captain = rest[i];

            var line = new List<Player>();
            if (captain != null) line.Add(captain);
            if (keeper != null && keeper != captain) line.Add(keeper);
            for (int i = 0; i < rest.Count; i++)
                if (!line.Contains(rest[i])) line.Add(rest[i]);
            return line;
        }

        /// <summary>デバッグメニューから見るだけ。日は進めない。</summary>
        bool DebugPlayAward(ClubTitle title)
        {
            return UnityEngine.Debug.isDebugBuild && PlayAward(title, null);
        }

        /// <summary>日常イベント。親密度とコンディションは、今までどおり日の締め（ApplyDailyTalk）で反映する。</summary>
        bool StartDailyTheater(GameSession.DailyTalkInfo info)
        {
            if (info == null) return false;
            string trigger;
            switch (info.Trigger)
            {
                case DailyTrigger.Assist: trigger = "アシスト"; break;
                case DailyTrigger.Rating: trigger = "高評価"; break;
                case DailyTrigger.Loss: trigger = "負けた翌日"; break;
                default: trigger = "なし"; break;
            }

            return StartTheater(TheaterKind.Daily, trigger, info.PlayerIdA, info.PlayerIdB,
                "親密度が上がった！　コンディションが上がった！");
        }

        static HashSet<string> _practiceTriggers;
        static readonly HashSet<string> _warnedMissingPracticeScripts = new HashSet<string>();

        static string ExtraPracticeTrigger(int stat)
        {
            switch (stat)
            {
                case 0: return "居残り攻撃";
                case 1: return "居残り守備";
                default: return "居残りスタミナ";
            }
        }

        static string ExtraPracticeStatName(int stat)
        {
            switch (stat)
            {
                case 0: return "攻撃";
                case 1: return "守備";
                default: return "スタミナ";
            }
        }

        /// <summary>続きものの居残り練習の台本 id（例：story_practice_offense_01）。</summary>
        public static string ExtraPracticeSeriesScriptId(int stat, int step)
        {
            if (step < 1) return null;
            string kind = stat == 0 ? "offense" : (stat == 1 ? "defense" : "stamina");
            return "story_practice_" + kind + "_" + step.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>居残り練習の単体台本が CSV に 1 本以上あるか調べる（台本を足すだけで劇に切り替わる）。</summary>
        public static bool HasExtraPracticeTheater(int stat)
        {
            if (_practiceTriggers == null) LoadPracticeTriggers();
            return _practiceTriggers.Contains(ExtraPracticeTrigger(stat));
        }

        public static void ReloadPracticeTriggers()
        {
            _practiceTriggers = null;
        }

        static void LoadPracticeTriggers()
        {
            _practiceTriggers = new HashSet<string>();
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("Theater/TheaterScripts");
            if (asset == null || string.IsNullOrEmpty(asset.text)) return;
            var lines = asset.text.Split('\n');
            if (lines.Length <= 1) return;
            var header = SplitCsvRow(lines[0]);
            int kindCol = System.Array.IndexOf(header, "kind");
            int triggerCol = System.Array.IndexOf(header, "trigger");
            int storyCol = System.Array.IndexOf(header, "story");
            if (kindCol < 0 || triggerCol < 0) return;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.Length == 0) continue;
                var cols = SplitCsvRow(line);
                if (cols.Length <= kindCol || cols.Length <= triggerCol) continue;
                if (cols[kindCol].Trim() != "daily") continue;
                if (storyCol >= 0 && cols.Length > storyCol && cols[storyCol].Trim().Length > 0) continue;
                string trig = cols[triggerCol].Trim();
                if (trig == "居残り攻撃" || trig == "居残り守備" || trig == "居残りスタミナ")
                    _practiceTriggers.Add(trig);
            }
        }

        static string[] SplitCsvRow(string line)
        {
            var list = new List<string>();
            var sb = new System.Text.StringBuilder();
            bool inQuote = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuote)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuote = false;
                    }
                    else sb.Append(c);
                }
                else
                {
                    if (c == '"') inQuote = true;
                    else if (c == ',') { list.Add(sb.ToString()); sb.Length = 0; }
                    else sb.Append(c);
                }
            }
            list.Add(sb.ToString());
            return list.ToArray();
        }

        /// <summary>
        /// 居残り練習を 3D の劇で始める。能力と親密度・回数は今までどおり日の締め（ApplyExtraPractice）で反映する。
        /// 続きものの日は種類と回数から決まった台本 id を再生し、見つからないときだけ 1 回警告を出して単体へ戻す。
        /// </summary>
        bool StartExtraPracticeTheater(GameSession.ExtraPracticeInfo info)
        {
            if (info == null) return false;
            if (Main3DHook.Theater == null || TheaterPlaying || !AvatarPhotos.WantsMain3D() || AdvPreviewOpen) return false;
            string trigger = ExtraPracticeTrigger(info.Stat);
            string note = ExtraPracticeStatName(info.Stat) + "が上がった！　親密度が上がった！";
            if (info.IsSeries)
            {
                string scriptId = ExtraPracticeSeriesScriptId(info.Stat, info.SeriesStep);
                if (!string.IsNullOrEmpty(scriptId) && Main3DHook.Theater.HasScript(scriptId))
                {
                    if (StartTheater(TheaterKind.Daily, trigger, info.PlayerIdA, info.PlayerIdB, note, scriptId))
                        return true;
                }
                else if (!string.IsNullOrEmpty(scriptId))
                {
                    if (_warnedMissingPracticeScripts.Add(scriptId))
                        UnityEngine.Debug.LogWarning("[Theater] 居残り練習の続きもの台本が見つからないため単体で再生します: " + scriptId);
                }
            }

            return StartTheater(TheaterKind.Daily, trigger, info.PlayerIdA, info.PlayerIdB, note);
        }

        /// <summary>「友達になる」だけ。段階は、劇が最後まで終わったときに進める。</summary>
        bool StartFriendTheater(string idA, string idB)
        {
            if (!StartTheater(TheaterKind.Relation, "友達になる", idA, idB, null)) return false;
            _theaterFriendA = idA;
            _theaterFriendB = idB;
            return true;
        }

        /// <summary>注目の組の続きものの劇。決まった台本 id を再生し、最後まで終わったら ViewStoryEpisode を呼ぶ。</summary>
        bool StartStoryTheater(GameSession.FeaturedStory slot)
        {
            if (Session == null || slot == null) return false;
            string scriptId;
            bool isFinal;
            if (!Session.TryGetNextStoryScript(slot, out scriptId, out isFinal)) return false;
            string note = isFinal ? null : "親密度が上がった！";
            if (!StartTheater(TheaterKind.Relation, null, slot.PlayerIdA, slot.PlayerIdB, note, scriptId))
                return false;
            _theaterStoryA = slot.PlayerIdA;
            _theaterStoryB = slot.PlayerIdB;
            return true;
        }

        /// <summary>今日は続きものの劇を次の日へ回すべきか（試合の日・日常の劇・季節の劇・今日すでに劇を見た日）。</summary>
        bool StoryDeferredToday()
        {
            if (Session == null) return true;
            var today = Session.Time.CurrentDate.Date;
            if (PlayerFixtureToday() != null) return true;
            if (Session.TodayDailyTalk != null) return true;
            if (_theaterPlayedDate == today) return true;
            return false;
        }

        /// <summary>3D の劇を始められない設定（2D など）のとき、途中の話は自動で見たことにして進める。</summary>
        void AdvanceFallbackStoryEpisodes()
        {
            if (Session == null || (AvatarPhotos.WantsMain3D() && Main3DHook.Theater != null)) return;
            if (StoryDeferredToday()) return;
            for (int guard = 0; guard < GameSession.MaxLoveStories + GameSession.MaxFriendshipStories + 2; guard++)
            {
                var ready = Session.ReadyStory();
                if (ready == null) break;
                string unused;
                bool isFinal;
                if (!Session.TryGetNextStoryScript(ready, out unused, out isFinal) || isFinal) break;
                if (!Session.ViewStoryEpisode(ready)) break;
            }
        }

        /// <summary>季節のイベントの朝。台本のある季節だけ劇で見せる（親密度は OpenSeasonal で反映ずみ）。</summary>
        void TryStartSeasonTheater()
        {
            if (!IsSeasonalMeeting()) return;
            var story = Session.CurrentStory;
            var parts = (story.WindowKey ?? "").Split('|');
            if (parts.Length < 3) return;
            var season = SeasonalCatalog.Find(parts[0]);
            if (season == null) return;
            _theaterSeason = StartTheater(TheaterKind.Season, season.Title, story.PlayerId, parts[2], "親密度が上がった！");
        }
    }
}
