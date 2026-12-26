using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Core;

namespace SoccerClub.Data
{
    /// <summary>スキルの発動条件（版 1.82）。Skills.csv の cond1 / cond2。</summary>
    public enum SkillCondition
    {
        None,
        Shoot,
        Dribble,
        Pass,
        Defend,
        StopShot,
        StopDribble,
        StopPass,
        SecondHalf,
        Losing,
        AfterReceive,
        FromMF
    }

    /// <summary>スキルが効く相手。Self 以外は、ピッチにいる味方（自分も含む）に効く。</summary>
    public enum SkillTarget
    {
        Self,
        AllyAll,
        AllyFW,
        AllyMF,
        AllyDF
    }

    /// <summary>スキルで上がる能力。All は 5 つ全部。STA はスタミナの減り方を小さくする。</summary>
    public enum SkillStat
    {
        Shoot,
        Dribble,
        Pass,
        Defense,
        Stamina,
        All
    }

    /// <summary>試合の中で、いまどの勝負をしているか。スキルの条件を見るのに使う。</summary>
    public enum SkillAction
    {
        None,
        Shoot,
        Dribble,
        Pass,
        StopShot,
        StopDribble,
        StopPass
    }

    public sealed class SkillDef
    {
        public string Id;
        public string Name;
        public PlayerType[] Types = new PlayerType[0];
        public bool Common;
        public SkillCondition Condition1;
        public SkillCondition Condition2;
        public SkillTarget Target;
        public SkillStat Stat;
        /// <summary>通常の効果（%）。潜在スキルは LatentMultiplier 倍。</summary>
        public double Percent;
        public string Text;

        public bool IsAura => Target != SkillTarget.Self;

        public bool Affects(SkillStat stat)
        {
            return Stat == SkillStat.All || Stat == stat;
        }
    }

    /// <summary>
    /// スキル（版 1.82）。Resources/Master/Skills.csv を読む。
    /// 選手は 3 枠まで持ち、1 枠目が潜在スキル（タイプのスキルから id で決まる。特訓で目覚めるまで効かない）。
    /// </summary>
    public static class SkillCatalog
    {
        public const int SlotCount = 3;
        public const int LatentSlot = 0;
        public const double LatentMultiplier = 1.5d;

        /// <summary>特訓の期間（営業日）。コーチの得意グループの選手と、それ以外。</summary>
        public const int FavoriteTrainingDays = 12;
        public const int OtherTrainingDays = 36;

        static List<SkillDef> _skills;
        static Dictionary<string, SkillDef> _byId;

        public static IReadOnlyList<SkillDef> All
        {
            get
            {
                Ensure();
                return _skills;
            }
        }

        public static SkillDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Ensure();
            SkillDef skill;
            return _byId.TryGetValue(id, out skill) ? skill : null;
        }

        /// <summary>そのタイプの（共通でない）スキル。潜在スキルの候補。</summary>
        public static List<SkillDef> ForType(PlayerType type)
        {
            Ensure();
            var list = new List<SkillDef>();
            for (int i = 0; i < _skills.Count; i++)
            {
                var skill = _skills[i];
                if (skill.Common) continue;
                if (Array.IndexOf(skill.Types, type) >= 0) list.Add(skill);
            }

            return list;
        }

        /// <summary>その得意ポジションに属するタイプ（PlayerTypes.csv）が持つ全スキル（共通を除く）。</summary>
        public static List<SkillDef> ForPosition(Position position)
        {
            Ensure();
            var types = new List<PlayerType>();
            var rows = PlayerTypeCatalog.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Position == position && !types.Contains(rows[i].Type))
                    types.Add(rows[i].Type);
            }

            var list = new List<SkillDef>();
            for (int i = 0; i < _skills.Count; i++)
            {
                var skill = _skills[i];
                if (skill.Common) continue;
                for (int t = 0; t < types.Count; t++)
                {
                    if (Array.IndexOf(skill.Types, types[t]) >= 0)
                    {
                        list.Add(skill);
                        break;
                    }
                }
            }

            return list;
        }

        /// <summary>選手がそのスキルを持っているか（まだ目覚めていない潜在スキルも含む）。</summary>
        public static bool HasSkill(Player player, string skillId)
        {
            if (player == null || string.IsNullOrEmpty(skillId)) return false;
            EnsureLatent(player);
            if (player.Skills == null) return false;
            for (int i = 0; i < player.Skills.Length; i++)
                if (player.Skills[i] == skillId) return true;
            return false;
        }

        /// <summary>2・3 枠目のうち最初に空いている枠の番号。空きが無ければ -1。</summary>
        public static int FindEmptyLearnSlot(Player player)
        {
            if (player == null) return -1;
            EnsureLatent(player);
            if (player.Skills == null) return -1;
            for (int i = 1; i < SlotCount && i < player.Skills.Length; i++)
                if (string.IsNullOrEmpty(player.Skills[i])) return i;
            return -1;
        }

        /// <summary>
        /// 居残り練習で覚えるスキルをポジションと練習の種類（0 攻撃・1 守備・2 スタミナ）から決める。
        /// 乱数は使わず、選手の id と枠から一意に選ぶ。強心臓・キャプテンシーは選ばない。
        /// </summary>
        public static SkillDef PickPracticeSkill(Player player, int practiceStat, int slot)
        {
            if (player == null) return null;
            Ensure();
            EnsureLatent(player);

            var posAll = ForPosition(player.PreferredPosition);
            var posPool = new List<SkillDef>();
            var ownPool = new List<SkillDef>();
            for (int i = 0; i < posAll.Count; i++)
            {
                var s = posAll[i];
                if (HasSkill(player, s.Id)) continue;
                posPool.Add(s);
                if (Array.IndexOf(s.Types, player.Type) >= 0) ownPool.Add(s);
            }

            string key = (player.Id ?? "") + "|practice|" + slot.ToString(CultureInfo.InvariantCulture);

            if (practiceStat == 2)
            {
                if (player.PreferredPosition == Position.LSH || player.PreferredPosition == Position.RSH)
                {
                    var picked = PickMatching(ownPool, posPool, s => s.Stat == SkillStat.Stamina, key);
                    if (picked != null) return picked;
                }
                else if (player.PreferredPosition != Position.GK)
                {
                    var commonSta = new List<SkillDef>();
                    for (int i = 0; i < _skills.Count; i++)
                    {
                        var s = _skills[i];
                        if (s.Common && s.Stat == SkillStat.Stamina && !HasSkill(player, s.Id))
                            commonSta.Add(s);
                    }
                    if (commonSta.Count > 0) return PickDeterministically(commonSta, key);
                }
            }
            else if (practiceStat == 0)
            {
                if (player.PreferredPosition == Position.GK)
                {
                    var picked = PickMatching(ownPool, posPool, s => s.Stat == SkillStat.Defense, key);
                    if (picked != null) return picked;
                }
                else
                {
                    var picked = PickMatching(ownPool, posPool,
                        s => s.Stat == SkillStat.Shoot || s.Stat == SkillStat.Dribble || s.Stat == SkillStat.Pass, key);
                    if (picked != null) return picked;
                }
            }
            else if (practiceStat == 1)
            {
                var picked = PickMatching(ownPool, posPool, s => s.Stat == SkillStat.Defense, key);
                if (picked != null) return picked;
                var group = PositionUtility.GroupOf(player.PreferredPosition);
                if (group == PositionGroup.MF || group == PositionGroup.FW)
                {
                    picked = PickMatching(ownPool, posPool, s => s.Stat == SkillStat.Dribble, key);
                    if (picked != null) return picked;
                    picked = PickMatching(ownPool, posPool, s => s.Stat == SkillStat.Pass, key);
                    if (picked != null) return picked;
                }
            }

            if (ownPool.Count > 0) return PickDeterministically(ownPool, key);
            if (posPool.Count > 0) return PickDeterministically(posPool, key);
            return null;
        }

        /// <summary>空いている枠（2 枠目が先）にポジションに合ったスキルを 1 つ覚えさせる。</summary>
        public static bool LearnPracticeSkill(Player player, int practiceStat, out SkillDef learned, out int slot)
        {
            learned = null;
            slot = FindEmptyLearnSlot(player);
            if (slot < 0) return false;
            var skill = PickPracticeSkill(player, practiceStat, slot);
            if (skill == null) return false;
            player.Skills[slot] = skill.Id;
            learned = skill;
            return true;
        }

        static SkillDef PickMatching(List<SkillDef> ownPool, List<SkillDef> posPool, Predicate<SkillDef> match, string key)
        {
            var list = FilterSkills(ownPool, match);
            if (list.Count > 0) return PickDeterministically(list, key);
            list = FilterSkills(posPool, match);
            if (list.Count > 0) return PickDeterministically(list, key);
            return null;
        }

        static List<SkillDef> FilterSkills(List<SkillDef> src, Predicate<SkillDef> match)
        {
            var list = new List<SkillDef>();
            for (int i = 0; i < src.Count; i++)
                if (match(src[i])) list.Add(src[i]);
            return list;
        }

        static SkillDef PickDeterministically(List<SkillDef> list, string key)
        {
            return list[Hash(key) % list.Count];
        }

        /// <summary>スキル枠を用意し、1 枠目が空なら潜在スキルを id から決める（乱数を使わない）。</summary>
        public static void EnsureLatent(Player player)
        {
            if (player == null) return;
            if (player.Skills == null || player.Skills.Length < SlotCount)
            {
                var next = new string[SlotCount];
                if (player.Skills != null) Array.Copy(player.Skills, next, Math.Min(player.Skills.Length, SlotCount));
                player.Skills = next;
            }

            if (!string.IsNullOrEmpty(player.Skills[LatentSlot])) return;
            var candidates = ForType(player.Type);
            if (candidates.Count == 0) return;
            int pick = Hash((player.Id ?? "") + "|latent") % candidates.Count;
            player.Skills[LatentSlot] = candidates[pick].Id;
        }

        /// <summary>潜在スキル。まだ決まっていなければ決める。</summary>
        public static SkillDef Latent(Player player)
        {
            EnsureLatent(player);
            return player != null && player.Skills != null ? Find(player.Skills[LatentSlot]) : null;
        }

        /// <summary>まだ目覚めていない潜在スキルを持っているか。</summary>
        public static bool HasHiddenLatent(Player player)
        {
            return player != null && !player.LatentRevealed && Latent(player) != null;
        }

        /// <summary>枠 slot のスキルが試合で効くときの倍率（効かなければ 0）。潜在スキルは目覚めてから 1.5 倍で効く。</summary>
        public static double SlotScale(Player player, int slot)
        {
            if (player == null || player.Skills == null || slot < 0 || slot >= player.Skills.Length) return 0d;
            if (string.IsNullOrEmpty(player.Skills[slot])) return 0d;
            if (slot == LatentSlot) return player.LatentRevealed ? LatentMultiplier : 0d;
            return 1d;
        }

        /// <summary>画面に出す効果。例「シュートのとき SHT +7.5%」。scale は潜在なら 1.5。</summary>
        public static string EffectText(SkillDef skill, double scale)
        {
            if (skill == null) return "";
            var parts = new List<string>();
            string c1 = ConditionLabel(skill.Condition1);
            string c2 = ConditionLabel(skill.Condition2);
            if (c1.Length > 0) parts.Add(c1);
            if (c2.Length > 0) parts.Add(c2);
            string head = string.Join("、", parts);
            string target = TargetLabel(skill.Target);
            string body = target + StatLabel(skill.Stat) + " +" + PercentText(skill.Percent * scale) + "%";
            return head.Length > 0 ? head + "  " + body : body;
        }

        public static string PercentText(double percent)
        {
            return percent.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static string ConditionLabel(SkillCondition condition)
        {
            switch (condition)
            {
                case SkillCondition.Shoot: return "シュートのとき";
                case SkillCondition.Dribble: return "ドリブルのとき";
                case SkillCondition.Pass: return "パスのとき";
                case SkillCondition.Defend: return "守備のとき";
                case SkillCondition.StopShot: return "シュートを止めるとき";
                case SkillCondition.StopDribble: return "ドリブルを止めるとき";
                case SkillCondition.StopPass: return "パスを止めるとき";
                case SkillCondition.SecondHalf: return "後半";
                case SkillCondition.Losing: return "負けているとき";
                case SkillCondition.AfterReceive: return "パスを受けた直後";
                case SkillCondition.FromMF: return "MFの位置から";
                default: return "";
            }
        }

        static string TargetLabel(SkillTarget target)
        {
            switch (target)
            {
                case SkillTarget.AllyAll: return "味方全員の ";
                case SkillTarget.AllyFW: return "味方FWの ";
                case SkillTarget.AllyMF: return "味方MFの ";
                case SkillTarget.AllyDF: return "味方DFの ";
                default: return "";
            }
        }

        public static string StatLabel(SkillStat stat)
        {
            switch (stat)
            {
                case SkillStat.Shoot: return "SHT";
                case SkillStat.Dribble: return "DRI";
                case SkillStat.Pass: return "PAS";
                case SkillStat.Defense: return "DEF";
                case SkillStat.Stamina: return "STA";
                default: return "全能力";
            }
        }

        /// <summary>
        /// 自分にかかるスキルの合計（倍率。1 なら効果なし）。action はいまの勝負、afterReceive はパスを受けた直後か。
        /// </summary>
        public static double SelfFactor(Player player, SkillStat stat, SkillAction action, Position slot, bool secondHalf, bool losing, bool afterReceive)
        {
            if (player == null || player.Skills == null) return 1d;
            double percent = 0d;
            for (int i = 0; i < player.Skills.Length; i++)
            {
                double scale = SlotScale(player, i);
                if (scale <= 0d) continue;
                var skill = Find(player.Skills[i]);
                if (skill == null || skill.IsAura || !skill.Affects(stat)) continue;
                if (!Meets(skill.Condition1, action, slot, secondHalf, losing, afterReceive)) continue;
                if (!Meets(skill.Condition2, action, slot, secondHalf, losing, afterReceive)) continue;
                percent += skill.Percent * scale;
            }

            return 1d + percent / 100d;
        }

        /// <summary>味方に効くスキルが、slot の選手の stat に効くか。条件は試合状況（後半・負けている）だけを見る。</summary>
        public static bool AuraReaches(SkillDef skill, SkillStat stat, Position slot, bool secondHalf, bool losing)
        {
            if (skill == null || !skill.IsAura || !skill.Affects(stat)) return false;
            if (!Meets(skill.Condition1, SkillAction.None, slot, secondHalf, losing, false, true)) return false;
            if (!Meets(skill.Condition2, SkillAction.None, slot, secondHalf, losing, false, true)) return false;
            var group = PositionUtility.GroupOf(slot);
            switch (skill.Target)
            {
                case SkillTarget.AllyFW: return group == PositionGroup.FW;
                case SkillTarget.AllyMF: return group == PositionGroup.MF;
                case SkillTarget.AllyDF: return group == PositionGroup.DF;
                default: return true;
            }
        }

        static bool Meets(SkillCondition condition, SkillAction action, Position slot, bool secondHalf, bool losing, bool afterReceive, bool aura = false)
        {
            switch (condition)
            {
                case SkillCondition.None: return true;
                case SkillCondition.SecondHalf: return secondHalf;
                case SkillCondition.Losing: return losing;
                case SkillCondition.Shoot: return !aura && action == SkillAction.Shoot;
                case SkillCondition.Dribble: return !aura && action == SkillAction.Dribble;
                case SkillCondition.Pass: return !aura && action == SkillAction.Pass;
                case SkillCondition.Defend:
                    return !aura && (action == SkillAction.StopShot || action == SkillAction.StopDribble || action == SkillAction.StopPass);
                case SkillCondition.StopShot: return !aura && action == SkillAction.StopShot;
                case SkillCondition.StopDribble: return !aura && action == SkillAction.StopDribble;
                case SkillCondition.StopPass: return !aura && action == SkillAction.StopPass;
                case SkillCondition.AfterReceive: return !aura && afterReceive;
                case SkillCondition.FromMF: return !aura && PositionUtility.GroupOf(slot) == PositionGroup.MF;
                default: return false;
            }
        }

        /// <summary>コーチの特訓の得意グループ。コーチは担当グループ、ヘッドコーチは id から決まる。</summary>
        public static PositionGroup TrainingGroup(StaffMember coach)
        {
            if (coach == null) return PositionGroup.FW;
            if (coach.TeamRole == TeamStaffRole.HeadCoach)
                return (PositionGroup)(Hash((coach.Id ?? "") + "|training") % 4);
            return coach.ScoutedGroup;
        }

        /// <summary>特訓にかかる営業日。得意グループなら 12、それ以外は 36。コーチのレベルが高いほど短く（最短で半分）。</summary>
        public static int TrainingDays(StaffMember coach, Player player)
        {
            if (player == null) return OtherTrainingDays;
            bool favorite = coach != null && TrainingGroup(coach) == PositionUtility.GroupOf(player.PreferredPosition);
            double days = favorite ? FavoriteTrainingDays : OtherTrainingDays;
            int level = coach != null ? coach.Level : 1;
            days *= 1d - 0.5d * ClubMath.LevelFactor(level);
            return Math.Max(1, (int)Math.Round(days, MidpointRounding.AwayFromZero));
        }

        static void Ensure()
        {
            if (_skills != null) return;
            _skills = new List<SkillDef>();
            _byId = new Dictionary<string, SkillDef>();
            var rows = MasterCsv.Rows("Skills.csv");
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                if (r == null || r.Length < 8) continue;
                string id = (r[0] ?? "").Trim();
                if (id.Length == 0 || id == "id" || _byId.ContainsKey(id)) continue;
                var skill = new SkillDef
                {
                    Id = id,
                    Name = (r[1] ?? "").Trim(),
                    Condition1 = ParseEnum((r[3] ?? "").Trim(), SkillCondition.None),
                    Condition2 = ParseEnum((r[4] ?? "").Trim(), SkillCondition.None),
                    Target = ParseEnum((r[5] ?? "").Trim(), SkillTarget.Self),
                    Stat = ParseStat((r[6] ?? "").Trim()),
                    Percent = ReadDouble(r[7]),
                    Text = r.Length > 8 ? (r[8] ?? "").Trim() : ""
                };
                var types = new List<PlayerType>();
                foreach (var part in (r[2] ?? "").Split('|'))
                {
                    string name = part.Trim();
                    if (name == "Common")
                    {
                        skill.Common = true;
                        continue;
                    }

                    PlayerType type;
                    if (Enum.TryParse(name, out type) && type != PlayerType.None) types.Add(type);
                }

                skill.Types = types.ToArray();
                _skills.Add(skill);
                _byId[id] = skill;
            }
        }

        static T ParseEnum<T>(string text, T fallback) where T : struct
        {
            T value;
            return text.Length > 0 && Enum.TryParse(text, out value) ? value : fallback;
        }

        static SkillStat ParseStat(string text)
        {
            switch (text.ToUpperInvariant())
            {
                case "SHT": return SkillStat.Shoot;
                case "DRI": return SkillStat.Dribble;
                case "PAS": return SkillStat.Pass;
                case "DEF": return SkillStat.Defense;
                case "STA": return SkillStat.Stamina;
                default: return SkillStat.All;
            }
        }

        static double ReadDouble(string text)
        {
            double value;
            return double.TryParse((text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : 0d;
        }

        static int Hash(string text)
        {
            int hash = 37;
            for (int i = 0; i < text.Length; i++)
                hash = unchecked(hash * 31 + text[i]);
            return hash & int.MaxValue;
        }
    }
}
