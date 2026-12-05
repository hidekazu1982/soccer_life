using SoccerClub.Core;

namespace SoccerClub.Match
{
    /// <summary>作戦が効く能力（版 2.09）。</summary>
    public enum TacticStat
    {
        /// <summary>攻める回数（どちらが攻めるかの抽選の重み）。</summary>
        Attack,
        Dribble,
        Pass,
        Shoot,
        Defense
    }

    /// <summary>その試合の作戦。Favourite は監督の得意戦術と同じとき（少し上乗せ）。</summary>
    public struct TacticPlan
    {
        public PlayingStyle Style;
        public bool Favourite;

        public TacticPlan(PlayingStyle style, bool favourite)
        {
            Style = style;
            Favourite = favourite;
        }
    }

    /// <summary>
    /// 版 2.09：試合前のロッカールームで選ぶ作戦の効き目。どれも「何かを上げて、何かを下げる」形にし、
    /// 差は数％〜15％に抑える（作戦だけで勝ち負けがひっくり返らないように）。監督の得意戦術を選ぶと全部に 1.03 を掛ける。
    /// いまは自クラブの試合だけで使い、他クラブ同士の試合には効かない（300 年の調整を崩さないため）。
    /// </summary>
    public static class MatchTactics
    {
        public const double FavouriteBonus = 1.03d;

        public static readonly PlayingStyle[] All =
        {
            PlayingStyle.Balanced,
            PlayingStyle.Possession,
            PlayingStyle.Counter,
            PlayingStyle.HighPress,
            PlayingStyle.Direct
        };

        /// <summary>作戦の倍率。secondHalf は 10 回のうち後ろの 5 回。</summary>
        public static double Factor(TacticPlan plan, TacticStat stat, bool secondHalf)
        {
            double f = Base(plan.Style, stat, secondHalf);
            return plan.Favourite ? f * FavouriteBonus : f;
        }

        static double Base(PlayingStyle style, TacticStat stat, bool secondHalf)
        {
            switch (style)
            {
                case PlayingStyle.Possession:
                    switch (stat)
                    {
                        case TacticStat.Attack: return 1.06d;
                        case TacticStat.Pass: return 1.15d;
                        case TacticStat.Dribble: return 0.95d;
                        case TacticStat.Shoot: return 0.97d;
                        default: return 1d;
                    }
                case PlayingStyle.Counter:
                    switch (stat)
                    {
                        case TacticStat.Attack: return 0.88d;
                        case TacticStat.Dribble: return 1.12d;
                        case TacticStat.Shoot: return 1.12d;
                        case TacticStat.Defense: return 1.06d;
                        default: return 1d;
                    }
                case PlayingStyle.HighPress:
                    switch (stat)
                    {
                        case TacticStat.Attack: return secondHalf ? 0.97d : 1.08d;
                        case TacticStat.Defense: return secondHalf ? 0.93d : 1.15d;
                        default: return 1d;
                    }
                case PlayingStyle.Direct:
                    switch (stat)
                    {
                        case TacticStat.Shoot: return 1.15d;
                        case TacticStat.Dribble: return 1.03d;
                        case TacticStat.Pass: return 0.95d;
                        case TacticStat.Defense: return 0.96d;
                        default: return 1d;
                    }
                default:
                    return 1.02d;
            }
        }

        public static string Label(PlayingStyle style)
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

        /// <summary>選ぶ札に出す短い説明。</summary>
        public static string Summary(PlayingStyle style)
        {
            switch (style)
            {
                case PlayingStyle.Possession: return "パスで崩す　パス↑↑　攻める回数↑　ドリブル↓";
                case PlayingStyle.Counter: return "守って速攻　シュート↑↑　ドリブル↑↑　守備↑　攻める回数↓↓";
                case PlayingStyle.HighPress: return "前から奪う　前半の守備↑↑　後半の守備↓";
                case PlayingStyle.Direct: return "シンプルに前へ　シュート↑↑　パス↓　守備↓";
                default: return "いつもどおり　全部を少し↑";
            }
        }
    }
}
