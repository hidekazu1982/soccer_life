using System;
using System.Collections.Generic;
using System.Numerics;
using SoccerClub.Core;

namespace SoccerClub.Data
{
    [Serializable]
    public sealed class Player
    {
        public string Id;
        public string Name;

        /// <summary>性別。id から 5:5 で決まる（PlayerTraits.GenderForId）。</summary>
        public Gender Gender;

        /// <summary>背番号。1〜99、0 は未設定。所属クラブの中で重ならないように Club.EnsureShirtNumbers で決める。</summary>
        public int ShirtNumber;

        public int Age;
        public GrowthPhase Phase;
        public Rarity Rarity;
        public PlayingStyle Style;
        public Position PreferredPosition;

        /// <summary>タイプ（ポジションの中の役割。版 1.71）。PlayerTypeCatalog で決める。</summary>
        public PlayerType Type;

        /// <summary>攻撃の3能力（版 1.71）。シュート・ドリブル・パス。最大値は実質無制限。</summary>
        public double Shoot;
        public double Dribble;
        public double Pass;

        /// <summary>
        /// 攻撃（版 1.71 から SHT・DRI・PAS の平均）。試合の流れを作り直すまでの互換用で、今までどおり読み書きできる。
        /// 書くと、3つの比率を保ったまま平均がその値になるように伸び縮みする（3つが 0 のときはタイプの配分で分ける）。
        /// </summary>
        public double Offense
        {
            get => (Shoot + Dribble + Pass) / 3d;
            set => SetAttack(value);
        }

        /// <summary>基礎能力。最大値は実質無制限。</summary>
        public double Defense;
        public double StaminaMax;
        public double StaminaCurrent;

        /// <summary>0〜100。練習と試合で減り、日曜とトレーナーが戻す。</summary>
        public int Condition = 80;

        /// <summary>この値以下は練習を休み、画面外で1日休養する。</summary>
        public const int ForcedRestCondition = 19;

        /// <summary>リーグLV1の強制休養。リーグが上がると ForcedRestPerLeague ずつ増える。</summary>
        public const int ForcedRestRecovery = 30;

        public const int ForcedRestPerLeague = 2;

        /// <summary>リーグLV1の練習疲労。リーグが上がると 1 ずつ増える。</summary>
        public const int TrainingConditionCost = 2;

        public const int TrainingFatiguePerLeague = 1;

        /// <summary>リーグLV1の日曜の回復。リーグが上がると 1 ずつ増える。</summary>
        public const int SundayConditionRecovery = 8;

        public const int SundayRecoveryPerLeague = 1;

        /// <summary>リーグLV1の、試合のない休日の回復。</summary>
        public const int DayOffConditionRecovery = 4;

        public const int DayOffRecoveryPerLeague = 1;

        /// <summary>リーグLV1の出場疲労。リーグが上がると 2 ずつ増える。</summary>
        public const int MatchPlayedConditionCost = 6;

        public const int MatchFatiguePerLeague = 2;

        /// <summary>リーグLV1のベンチ疲労。リーグが上がると 1 ずつ増える。</summary>
        public const int MatchBenchConditionCost = 2;

        public const int BenchFatiguePerLeague = 1;

        /// <summary>調子アイコンと同じ 20 点刻み。80 以上が 100%、以後 10% ずつ下がり 60% まで。</summary>
        public int ConditionGainPercent()
        {
            if (Condition >= 80) return 100;
            if (Condition >= 60) return 90;
            if (Condition >= 40) return 80;
            if (Condition >= 20) return 70;
            return 60;
        }

        /// <summary>残りの怪我日数。0 なら出場できる。</summary>
        public int InjuryDays;

        /// <summary>直前の移籍処理以降に出場した試合数。</summary>
        public int Appearances;

        /// <summary>スタメンまたは途中出場した日。未出場は default。</summary>
        public DateTime LastPlayedDate;

        /// <summary>直前の試合で得点した日。演出用で、能力には使わない。</summary>
        public DateTime LastGoalDate;

        /// <summary>今シーズン、試合でこの選手に付いた得点。</summary>
        public int SeasonGoals;

        /// <summary>今シーズンのアシスト（ゴールの直前のパスの出し手）。版 1.75。</summary>
        public int SeasonAssists;

        /// <summary>今シーズンのセーブ（GK がシュートを止めた数）。版 1.75。</summary>
        public int SeasonSaves;

        /// <summary>今シーズンに出場した試合の評価点の合計。</summary>
        public double SeasonRatingSum;

        /// <summary>今シーズンに評価を付けた試合数。</summary>
        public int SeasonRatedMatches;

        /// <summary>夫婦の関係があるとき true。RelationshipService が毎月揃える。試合やお金には影響しない。</summary>
        public bool Married;

        public int Children;

        public Suitability[] Suitabilities = new Suitability[13];

        /// <summary>
        /// 版 1.82：スキル 3 枠（SkillCatalog の id）。1 枠目は潜在スキルで、id から決まる（SkillCatalog.EnsureLatent）。
        /// 潜在スキルは LatentRevealed になるまで「？？？」で、試合でも効かない。
        /// </summary>
        public string[] Skills = new string[SkillCatalog.SlotCount];

        /// <summary>潜在スキルがコーチの特訓で目覚めたら true。</summary>
        public bool LatentRevealed;

        /// <summary>特訓の残り営業日。0 なら特訓していない。</summary>
        public int TrainingDays;

        /// <summary>特訓をしているコーチの id。</summary>
        public string TrainingCoachId;

        /// <summary>版 1.98：出場機会の約束。0 なし、1 約束中、2 守れなかった（不満の知らせ待ち）。</summary>
        public int PromiseState;

        /// <summary>約束してからの自クラブの試合数・出場数・休んだ数（けが・コンディション不良）。</summary>
        public int PromiseMatches;
        public int PromisePlayed;
        public int PromiseExcused;

        /// <summary>出場機会を約束していて、コンディション不良（40 未満）でない。ベンチ以上に入れ、交代でも優先する。</summary>
        public bool PlayPromised => PromiseState == 1 && InjuryDays <= 0 && Condition >= 40;

        /// <summary>
        /// 版 1.86：顔のパーツ（FaceCatalog の番号）。FaceHead が 0 なら古いセーブの選手で、今までの顔のまま（髪型は id から決まる）。
        /// FaceEyes 0 は今の目（男女別）、FaceBrows 0 は眉なし、FaceMouth 0 は今の口。
        /// </summary>
        public int FaceHead;
        public int FaceEyes;
        public int FaceBrows;
        public int FaceMouth;

        public double Overall => Offense + Defense + StaminaMax;

        /// <summary>画面表示用。内部値を四捨五入して整数にする。</summary>
        public int DisplayOffense => ToDisplay(Offense);

        public int DisplayShoot => ToDisplay(Shoot);

        public int DisplayDribble => ToDisplay(Dribble);

        public int DisplayPass => ToDisplay(Pass);

        public int DisplayDefense => ToDisplay(Defense);

        public int DisplayStaminaMax => ToDisplay(StaminaMax);

        public int DisplayStaminaCurrent => ToDisplay(StaminaCurrent);

        public int DisplayOverall => ToDisplay(Overall);

        void SetAttack(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return;
            value = Math.Max(0d, value);
            double mean = (Shoot + Dribble + Pass) / 3d;
            if (mean > 0d)
            {
                double k = value / mean;
                Shoot *= k;
                Dribble *= k;
                Pass *= k;
                return;
            }

            double s;
            double d;
            double p;
            PlayerTypeCatalog.AttackRatio(PreferredPosition, Type, out s, out d, out p);
            Shoot = value * s;
            Dribble = value * d;
            Pass = value * p;
        }

        public static int ToDisplay(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return 0;
            if (value >= int.MaxValue) return int.MaxValue;
            if (value <= int.MinValue) return int.MinValue;
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        /// <summary>契約年俸。8月1日の更新時だけ見直す。0 は未契約（無所属など）で、実力の年俸を使う。</summary>
        public BigInteger ContractSalary;

        /// <summary>実際に払う年俸。契約があれば契約年俸。</summary>
        public BigInteger AnnualSalary => ClubMath.ContractAnnual(this);

        public BigInteger MonthlySalary => AnnualSalary / 12;

        public Suitability SuitabilityAt(Position position) => Suitabilities[(int)position];

        public void SetSuitability(Position position, Suitability suitability)
        {
            Suitabilities[(int)position] = suitability;
        }

        /// <summary>配置ポジションの適性 × スタミナ残量を乗算した実効攻撃力。</summary>
        public double EffectiveOffense(Position slot)
        {
            return Offense * PositionUtility.Multiplier(SuitabilityAt(slot)) * StaminaRatio();
        }

        /// <summary>版 1.75：試合の勝負で使う、シュート・ドリブル・パスの実効値（適性 × スタミナ残量）。</summary>
        public double EffectiveShoot(Position slot)
        {
            return Shoot * PositionUtility.Multiplier(SuitabilityAt(slot)) * StaminaRatio();
        }

        public double EffectiveDribble(Position slot)
        {
            return Dribble * PositionUtility.Multiplier(SuitabilityAt(slot)) * StaminaRatio();
        }

        public double EffectivePass(Position slot)
        {
            return Pass * PositionUtility.Multiplier(SuitabilityAt(slot)) * StaminaRatio();
        }

        public double EffectiveDefense(Position slot)
        {
            return Defense * PositionUtility.Multiplier(SuitabilityAt(slot)) * StaminaRatio();
        }

        public double StaminaRatio()
        {
            if (StaminaMax <= 0d) return 0d;
            return Math.Max(0d, StaminaCurrent / StaminaMax);
        }

        public void ResetMatchStamina() => StaminaCurrent = StaminaMax;

        // 版 1.76：成長で動く能力の番号（1 日に動くのは 1 つ）。0 は攻撃（3 つを比率のまま）で、今は使わない。
        public const int StatOffense = 0;
        public const int StatDefense = 1;
        public const int StatStamina = 2;
        public const int StatShoot = 3;
        public const int StatDribble = 4;
        public const int StatPass = 5;

        /// <summary>
        /// 版 1.81：攻撃の伸びを SHT・DRI・PAS の 1 つだけに入れるときの倍率。攻撃（3 つの平均）の伸びが、
        /// 分ける前（攻撃 OFF をそのまま伸ばしていたころ）と同じになるよう 3 倍にする。
        /// </summary>
        public const double AttackSplitFactor = 3d;

        public static bool IsAttackStat(int stat)
        {
            return stat == StatShoot || stat == StatDribble || stat == StatPass;
        }

        /// <summary>能力 1 つを delta だけ動かす（下限 1）。</summary>
        public void ApplyStatGrowth(int stat, double delta)
        {
            if (delta == 0d) return;
            switch (stat)
            {
                case StatShoot: Shoot = Math.Max(1d, Shoot + delta); break;
                case StatDribble: Dribble = Math.Max(1d, Dribble + delta); break;
                case StatPass: Pass = Math.Max(1d, Pass + delta); break;
                case StatDefense: ApplyDailyGrowth(0d, delta, 0d); break;
                case StatStamina: ApplyDailyGrowth(0d, 0d, delta); break;
                default: ApplyDailyGrowth(delta, 0d, 0d); break;
            }
        }

        /// <summary>能力 1 つの表示上の値。</summary>
        public int DisplayStat(int stat)
        {
            switch (stat)
            {
                case StatShoot: return DisplayShoot;
                case StatDribble: return DisplayDribble;
                case StatPass: return DisplayPass;
                case StatDefense: return ToDisplay(Defense);
                case StatStamina: return ToDisplay(StaminaMax);
                default: return DisplayOffense;
            }
        }

        public void ApplyDailyGrowth(double offenseDelta, double defenseDelta, double staminaDelta)
        {
            Offense = Math.Max(1d, Offense + offenseDelta);
            Defense = Math.Max(1d, Defense + defenseDelta);
            StaminaMax = Math.Max(1d, StaminaMax + staminaDelta);
            StaminaCurrent = Math.Min(StaminaMax, Math.Max(0d, StaminaCurrent + staminaDelta));
        }

        public void AddCondition(int delta)
        {
            int next = Condition + delta;
            if (next < 0) next = 0;
            if (next > 100) next = 100;
            Condition = next;
        }

        /// <summary>適性が最も高いポジション。同点のときは得意ポジションを残す。</summary>
        public Position BestPosition()
        {
            var best = PreferredPosition;
            if (Suitabilities == null) return best;
            int bestScore = (int)SuitabilityAt(best);
            int count = Math.Min(13, Suitabilities.Length);
            for (int i = 0; i < count; i++)
            {
                int score = (int)Suitabilities[i];
                if (score <= bestScore) continue;
                bestScore = score;
                best = (Position)i;
            }

            return best;
        }
    }

    public sealed class PlayerComparer : IComparer<Player>
    {
        public int Compare(Player x, Player y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return 1;
            if (y == null) return -1;
            return y.Overall.CompareTo(x.Overall);
        }
    }
}
