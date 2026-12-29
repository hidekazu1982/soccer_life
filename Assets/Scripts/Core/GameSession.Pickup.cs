using System;
using System.Numerics;
using SoccerClub.Data;

namespace SoccerClub.Core
{
    /// <summary>メイン画面でキャラの頭上に出る、拾えるアイコンの種類（版 1.65）。</summary>
    public enum PickupKind
    {
        Money,
        Offense,
        Defense,
        Stamina,
        // 版 1.76：攻撃は SHT・DRI・PAS に分ける（Offense は使わない）。
        Shoot,
        Dribble,
        Pass
    }

    /// <summary>
    /// メイン画面の拾えるアイコン（版 1.65）。お金はリーグの放映権料（月額）の 1 日分（最低 1 万円、万円で丸め）。
    /// OFF・DEF・STA は、その選手の練習 1 回分（基礎 10 × 練習効果）を足す。調子と乱数はかけない。
    /// 足す量は四捨五入した整数（最低 1。版 2.79）。画面に出る数と、詳細で増える数が同じになる。
    /// 1 日に出るのは PickupsPerDay 個まで（日が進まないまま待っても増えない）。
    /// </summary>
    public sealed partial class GameSession
    {
        public const int PickupsPerDay = 3;
        static readonly BigInteger PickupMoneyMinimum = new BigInteger(10000);
        static readonly BigInteger PickupMoneyUnit = new BigInteger(10000);
        const int PickupMoneyDays = 30;

        public BigInteger PickupMoneyAmount()
        {
            var amount = ClubMath.BroadcastMonthly(LeagueStrengthFactor) / PickupMoneyDays;
            amount = amount / PickupMoneyUnit * PickupMoneyUnit;
            return amount < PickupMoneyMinimum ? PickupMoneyMinimum : amount;
        }

        /// <summary>お金を拾う。収支報告では「その他」の収入に入る。</summary>
        public bool CollectPickupMoney(out BigInteger amount)
        {
            amount = BigInteger.Zero;
            if (PlayerClub == null || GameOver) return false;
            amount = PickupMoneyAmount();
            Economy.Apply(PlayerClub, amount, "pickup");
            return true;
        }

        /// <summary>選手の OFF・DEF・STA を練習 1 回分だけ上げる。自クラブの選手でなければ false。</summary>
        public bool CollectPickupStat(string playerId, PickupKind kind, out double gain, out string playerName)
        {
            gain = 0d;
            playerName = null;
            if (PlayerClub == null || GameOver || kind == PickupKind.Money || string.IsNullOrEmpty(playerId)) return false;
            var player = FindSquadPlayer(playerId);
            if (player == null) return false;

            double offenseDefense;
            double stamina;
            ClubMath.PracticeMultiplier(PlayerClub, player, out offenseDefense, out stamina);
            double multiplier = kind == PickupKind.Stamina ? stamina : offenseDefense;
            gain = ClubMath.TrainingBaseAdd * Math.Max(0d, multiplier);
            // 版 1.81：攻撃は 1 つの能力にまとめて入れるので 3 倍。
            if (Player.IsAttackStat(PickupStat(kind))) gain *= Player.AttackSplitFactor;
            // 版 2.79：3 倍したあとで整数にする（小数を出さない）。
            gain = Math.Max(1d, Math.Round(gain, MidpointRounding.AwayFromZero));
            player.ApplyStatGrowth(PickupStat(kind), gain);
            playerName = player.Name;
            return true;
        }

        /// <summary>拾えるアイコンの種類から、動かす能力（Player.StatShoot など）。</summary>
        public static int PickupStat(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Shoot: return Player.StatShoot;
                case PickupKind.Dribble: return Player.StatDribble;
                case PickupKind.Pass: return Player.StatPass;
                case PickupKind.Defense: return Player.StatDefense;
                case PickupKind.Stamina: return Player.StatStamina;
                default: return Player.StatOffense;
            }
        }

        /// <summary>攻撃のアイコンを出すとき、その選手のタイプの配分の比で SHT・DRI・PAS を選ぶ（roll は 0〜1）。版 1.76。</summary>
        public PickupKind AttackPickupKind(string playerId, double roll)
        {
            int stat = PlayerTypeCatalog.PickAttackStat(FindSquadPlayer(playerId), roll);
            return stat == Player.StatShoot ? PickupKind.Shoot : stat == Player.StatDribble ? PickupKind.Dribble : PickupKind.Pass;
        }

        /// <summary>自クラブの選手なら true（拾えるアイコンで能力を出せるかどうか）。</summary>
        public bool IsSquadPlayer(string id)
        {
            return FindSquadPlayer(id) != null;
        }

        Player FindSquadPlayer(string id)
        {
            if (PlayerClub == null || PlayerClub.Squad == null || string.IsNullOrEmpty(id)) return null;
            var squad = PlayerClub.Squad;
            for (int i = 0; i < squad.Count; i++)
            {
                if (squad[i] != null && squad[i].Id == id) return squad[i];
            }

            return null;
        }
    }
}
