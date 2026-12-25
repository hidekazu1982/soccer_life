using System.Collections.Generic;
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
        string _theaterFriendA;
        string _theaterFriendB;

        static bool TheaterPlaying
        {
            get { return Main3DHook.Theater != null && Main3DHook.Theater.IsPlaying; }
        }

        /// <summary>Update の先頭で呼ぶ。劇の間は true（その回の Update をやめる）。終わったら結果を反映する。</summary>
        bool UpdateTheater()
        {
            _miniEvents.TheaterDaily = StartDailyTheater;
            _miniEvents.TheaterFriend = StartFriendTheater;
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
            bool season = _theaterSeason;
            _theaterFriendA = null;
            _theaterFriendB = null;
            _theaterSeason = false;
            bool award = _theaterAward;
            _theaterAward = false;
            if (Session == null) return;
            if (award)
            {
                if (OpenChampions(true)) return; // 閉じたら UpdateChampions が次の日へ進める
                if (_phase == DayPhase.Settlement) FinishAdvancedDay();
                return;
            }

            if (OpenChampions(false)) return; // デバッグメニューから見たとき

            if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b))
                Session.CompleteRelationEvent(a, b, RelationStage.Friend);
            if (season && _phase == DayPhase.Story && IsSeasonalMeeting())
            {
                Session.ApplyOpenStory();
                FinishMeeting();
            }
        }

        bool StartTheater(TheaterKind kind, string trigger, string idA, string idB, string note)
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
                Note = note
            });
            if (started)
            {
                _theaterShown = true;
                Main3DHook.Theater.Auto = _autoPlay || _fullAuto;
            }

            return started;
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
                "親密度 +" + info.Affinity + "　コンディション +" + GameSession.DailyTalkCondition);
        }

        /// <summary>「友達になる」だけ。段階は、劇が最後まで終わったときに進める。</summary>
        bool StartFriendTheater(string idA, string idB)
        {
            if (!StartTheater(TheaterKind.Relation, "友達になる", idA, idB, null)) return false;
            _theaterFriendA = idA;
            _theaterFriendB = idB;
            return true;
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
            _theaterSeason = StartTheater(TheaterKind.Season, season.Title, story.PlayerId, parts[2], "親密度 +" + season.Affinity);
        }
    }
}
