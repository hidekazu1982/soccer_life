using System;
using SoccerClub.Data;
using SoccerClub.Match;

namespace SoccerClub.Core
{
    /// <summary>
    /// 版 2.09：試合前のロッカールームで選んだ作戦。その日の自クラブの試合にだけ効く（日付で見るので、次の日には残らない）。
    /// セーブはしない（作戦を選んでから試合までの間にアプリを閉じたら、作戦なしで試合をする）。
    /// </summary>
    public sealed partial class GameSession
    {
        PlayingStyle? _todayTactic;
        DateTime _todayTacticDate;

        /// <summary>今日の自クラブの作戦を決める。</summary>
        public void SetTodayTactic(PlayingStyle style)
        {
            _todayTactic = style;
            _todayTacticDate = Time.CurrentDate.Date;
        }

        /// <summary>今日の自クラブの作戦（決めていなければ null）。</summary>
        public PlayingStyle? TodayTactic => _todayTactic.HasValue && Time != null && _todayTacticDate == Time.CurrentDate.Date ? _todayTactic : null;

        TacticPlan? ClubTactic(Club club)
        {
            if (club == null || club != PlayerClub) return null;
            var style = TodayTactic;
            if (!style.HasValue) return null;
            var manager = club.Team != null ? club.Team.Manager : null;
            return new TacticPlan(style.Value, manager != null && manager.FavoriteStyle == style.Value);
        }
    }
}
