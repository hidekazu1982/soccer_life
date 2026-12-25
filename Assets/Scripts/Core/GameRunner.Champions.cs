using SoccerClub.Competition;
using SoccerClub.Data;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// 優勝の「CHAMPIONS」画面。集合の場面（3D の劇）が終わったら続けて出し、閉じたら次の日へ進む。
    /// メイン画面の設定が 2D で集合の場面が出ないときは、この画面だけを出す。
    /// </summary>
    public sealed partial class GameRunner
    {
        /// <summary>出てすぐのタップは、集合の場面を閉じたタップの続きなので受けない秒数。</summary>
        const float ChampionsTapGuardSeconds = 0.35f;

        readonly ChampionsView _championsView = new ChampionsView();
        ChampionsCard _championsCard;
        bool _championsOpen;
        bool _championsAdvancesDay;
        bool _championsTapped;
        float _championsTime;

        /// <summary>集合の場面が終わった直後の 1 コマも含めて、この画面で覆うか。</summary>
        bool ChampionsCovers
        {
            get { return _championsCard != null && !TheaterPlaying; }
        }

        /// <summary>集合の場面の前に中身を作っておく。成績は新しいシーズンの前に読む。</summary>
        void PrepareChampions(ClubTitle title, Fixture fixture)
        {
            CloseChampions();
            var club = Session != null ? Session.PlayerClub : null;
            if (club == null || title == ClubTitle.None) return;
            string year = ClubYear(Session.Time.CurrentDate) + "年目　";
            var card = new ChampionsCard { Club = club };
            if (title == ClubTitle.League)
            {
                card.Kind = "リーグ Lv." + Session.LeagueLevel + "　優勝";
                card.Line1 = year + (club.Wins + club.Draws + club.Losses) + "試合";
                card.Line2 = club.Wins + "勝 " + club.Draws + "分 " + club.Losses + "敗　勝点 " + club.LeaguePoints;
            }
            else
            {
                card.Kind = "カップ　優勝";
                card.Line1 = year + "決勝";
                FillCupFinal(card, club, fixture);
            }

            _championsCard = card;
        }

        /// <summary>決勝の 2 試合の合計。同点なら PK 戦の結果も書く。決勝の試合が無いとき（デバッグ）は足さない。</summary>
        void FillCupFinal(ChampionsCard card, Club club, Fixture second)
        {
            if (second == null || second.Result == null || !second.IsCup) return;
            var rival = second.Home == club ? second.Away : second.Home;
            int mine = 0;
            int theirs = 0;
            var fixtures = Session.Cup.Fixtures;
            for (int i = 0; i < fixtures.Count; i++)
            {
                var f = fixtures[i];
                if (f.CupRound != second.CupRound || f.Result == null) continue;
                if (!(f.Home == club && f.Away == rival) && !(f.Home == rival && f.Away == club)) continue;
                bool home = f.Home == club;
                mine += home ? f.Result.HomeGoals : f.Result.AwayGoals;
                theirs += home ? f.Result.AwayGoals : f.Result.HomeGoals;
            }

            card.Line1 += " 合計 " + mine + " - " + theirs;
            if (second.Result.DecidedByPenalty)
            {
                bool home = second.Home == club;
                card.Line1 += "（PK " + (home ? second.Result.HomePk : second.Result.AwayPk) + " - " + (home ? second.Result.AwayPk : second.Result.HomePk) + "）";
            }

            if (rival != null) card.Line2 = "対 " + rival.Name;
        }

        /// <summary>用意した中身があれば画面を始める。advancesDay のときは、閉じたら次の日へ進む。</summary>
        bool OpenChampions(bool advancesDay)
        {
            if (_championsCard == null) return false;
            _championsOpen = true;
            _championsAdvancesDay = advancesDay;
            _championsTapped = false;
            _championsTime = 0f;
            return true;
        }

        void CloseChampions()
        {
            _championsCard = null;
            _championsOpen = false;
            _championsAdvancesDay = false;
            _championsTapped = false;
            _championsTime = 0f;
        }

        /// <summary>Update で劇のすぐ後に呼ぶ。画面の間は true（その回の Update をやめる）。</summary>
        bool UpdateChampions()
        {
            if (!_championsOpen) return false;
            _championsTime += Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.05f);
            bool tapped = _championsTapped;
            _championsTapped = false;
            bool ready = _championsTime >= ChampionsView.ReadySeconds;
            if (tapped && !ready && _championsTime >= ChampionsTapGuardSeconds)
            {
                _championsTime = ChampionsView.ReadySeconds;
                return true;
            }

            bool auto = (_autoPlay || _fullAuto) && _championsTime >= ChampionsView.AutoSeconds;
            if (!(tapped && ready) && !auto) return true;
            bool advance = _championsAdvancesDay;
            CloseChampions();
            if (advance && Session != null && _phase == DayPhase.Settlement) FinishAdvancedDay();
            return true;
        }

        void DrawChampions()
        {
            var current = Event.current;
            if (current != null && current.isMouse)
            {
                if (_championsOpen && current.type == EventType.MouseDown && current.button == 0) _championsTapped = true;
                current.Use();
            }

            _championsView.Draw(_championsCard, _championsTime, _font != null ? _font : JapaneseFont.Resolve(), UiFitMatrix());
        }
    }
}
