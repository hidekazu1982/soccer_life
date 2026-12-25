using System;
using SoccerClub.Competition;

namespace SoccerClub.Core
{
    /// <summary>自クラブが取ったタイトル。</summary>
    public enum ClubTitle
    {
        None,
        League,
        Cup
    }

    public sealed partial class GameSession
    {
        /// <summary>
        /// この試合で自クラブがタイトルを決めたか。優勝の場面を出すためだけに見る（賞金・リーグLV は今までどおり新シーズンの前に反映する）。
        /// リーグは、全日程が終わって 1 位のとき。カップは、決勝の第 2 戦が終わって勝者のとき。
        /// </summary>
        public ClubTitle TitleWonIn(Fixture fixture)
        {
            if (fixture == null || fixture.Result == null || PlayerClub == null) return ClubTitle.None;
            if (fixture.IsCup)
                return fixture.CupRound == CupService.FinalRound && fixture.Leg == 2 && Cup.Champion == PlayerClub
                    ? ClubTitle.Cup
                    : ClubTitle.None;

            DateTime lastMatch;
            if (!fixture.IsLeague || !LeagueIsComplete(out lastMatch)) return ClubTitle.None;
            var table = League.Table();
            return table.Count > 0 && table[0] == PlayerClub ? ClubTitle.League : ClubTitle.None;
        }
    }
}
