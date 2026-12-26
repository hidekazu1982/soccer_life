using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Data;

namespace SoccerClub.Core
{
    /// <summary>
    /// 居残り練習（T-083 で続きもの＋スキル習得を追加）。自クラブだけ。
    /// 週に 1 回 50% で抽選し、起きる日の 3 回に 2 回は「続きもの」（同じ 2 人で 5 回続けてポジションに合ったスキルを 1 つずつ覚える）、
    /// 1 回は「単体」（1 回きり。能力と親密度だけ）。
    /// 抽選は RollDailyGrowth、反映は AdvanceDay の成長のあと。高速シミュレーターでも同じ処理を通る。
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>その週に居残り練習が起きる確率。</summary>
        public const double ExtraPracticeWeeklyChance = 0.5d;

        /// <summary>居残り練習で上がる親密度（友達は 30 から）。</summary>
        public const int ExtraPracticeAffinity = 5;

        /// <summary>続きものの居残り練習でスキルを覚えるまでの回数。</summary>
        public const int ExtraPracticeSeriesGoal = 5;

        /// <summary>相手クラブが毎月 1 日にスキルを覚える割合（12 分の 4）。</summary>
        public const int RivalMonthlyLearnNumerator = 4;
        public const int RivalMonthlyLearnDenominator = 12;

        /// <summary>その日の居残り練習。UI と劇の演出用。</summary>
        public sealed class ExtraPracticeInfo
        {
            public DateTime Date;
            public string PlayerIdA;
            public string PlayerIdB;

            /// <summary>0 攻撃、1 守備、2 スタミナ。</summary>
            public int Stat;

            /// <summary>続きものの居残り練習か（false は単体）。</summary>
            public bool IsSeries;

            /// <summary>続きもののとき何回目か（1〜5）。単体は 0。</summary>
            public int SeriesStep;

            public double GainA;
            public double GainB;
            public bool Applied;
        }

        /// <summary>続きものの居残り練習を続けている 2 人（1 組だけ持つ）。</summary>
        public sealed class ExtraPracticeSeries
        {
            public string PlayerIdA;
            public string PlayerIdB;

            /// <summary>0 攻撃、1 守備、2 スタミナ。</summary>
            public int Stat;

            /// <summary>終わった回数（0〜4。5 回目の締めで習得して組を終える）。</summary>
            public int Count;

            public bool Involves(string playerId)
            {
                return !string.IsNullOrEmpty(playerId) && (PlayerIdA == playerId || PlayerIdB == playerId);
            }
        }

        /// <summary>居残り練習で新しく覚えたスキル（まだ画面で見せていない通知）。</summary>
        public sealed class LearnedSkillNotice
        {
            public string PlayerId;
            public string SkillId;
        }

        /// <summary>抽選済みの週（月曜の日付）。</summary>
        DateTime _extraPracticeWeek;

        /// <summary>その週に居残り練習をする日。default はその週は無し。</summary>
        DateTime _extraPracticeDay;

        /// <summary>続きもの・単体の順番カウンタ（続きもの・続きもの・単体の 3 回周期）。</summary>
        int _extraPracticeTurn;

        ExtraPracticeSeries _practiceSeries;
        readonly List<LearnedSkillNotice> _learnedSkills = new List<LearnedSkillNotice>();

        ExtraPracticeInfo _extraPractice;

        /// <summary>今日の居残り練習。無ければ null。</summary>
        public ExtraPracticeInfo TodayExtraPractice
        {
            get
            {
                if (_extraPractice == null || _extraPractice.Date != Time.CurrentDate.Date) return null;
                return _extraPractice;
            }
        }

        /// <summary>現在続きものの居残り練習を進めている組。無ければ null。</summary>
        public ExtraPracticeSeries ActiveExtraPracticeSeries => _practiceSeries;

        /// <summary>居残り練習でスキルを覚えて、まだ画面で見せていない通知の先頭。</summary>
        public LearnedSkillNotice PendingLearnedSkill
        {
            get
            {
                while (_learnedSkills.Count > 0)
                {
                    var item = _learnedSkills[0];
                    if (item != null
                        && FindClubPlayer(PlayerClub, item.PlayerId) != null
                        && SkillCatalog.Find(item.SkillId) != null)
                        return item;
                    _learnedSkills.RemoveAt(0);
                }

                return null;
            }
        }

        public void DismissLearnedSkill()
        {
            if (_learnedSkills.Count > 0) _learnedSkills.RemoveAt(0);
        }

        /// <summary>選手が続きものの居残り練習中なら、進捗（例 3/5）を返す。選手詳細の空き枠表示用。</summary>
        public bool TryGetExtraPracticeProgress(string playerId, out int count, out int goal)
        {
            count = 0;
            goal = ExtraPracticeSeriesGoal;
            ValidateExtraPracticeSeries();
            if (_practiceSeries == null || !_practiceSeries.Involves(playerId)) return false;
            count = _practiceSeries.Count;
            return true;
        }

        /// <summary>練習中の組が続けられるか確かめ、離脱・ベテラン化・空き枠なしなら組を終える。</summary>
        void ValidateExtraPracticeSeries()
        {
            if (_practiceSeries == null) return;
            var a = FindClubPlayer(PlayerClub, _practiceSeries.PlayerIdA);
            var b = FindClubPlayer(PlayerClub, _practiceSeries.PlayerIdB);
            if (!CanContinueSeriesPlayer(a) || !CanContinueSeriesPlayer(b) || a == b)
                _practiceSeries = null;
        }

        static bool CanContinueSeriesPlayer(Player p)
        {
            return p != null && p.Phase != GrowthPhase.Veteran && SkillCatalog.FindEmptyLearnSlot(p) >= 0;
        }

        /// <summary>RollDailyGrowth の最後に呼ぶ（練習日だけ）。</summary>
        void RollExtraPractice()
        {
            var today = Time.CurrentDate.Date;
            if (_extraPractice != null && _extraPractice.Date != today) _extraPractice = null;
            if (PlayerClub == null || PlayerClub.Squad == null) return;

            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            if (_extraPracticeWeek != monday)
            {
                _extraPracticeWeek = monday;
                _extraPracticeDay = default;
                // 今日から金曜までの平日から1日を選ぶ（週の初日が休みでも取りこぼさない）。
                int remaining = 5 - (int)(today - monday).TotalDays;
                if (remaining > 0 && _random.NextDouble() < ExtraPracticeWeeklyChance)
                    _extraPracticeDay = today.AddDays(_random.Next(remaining));
            }

            if (_extraPracticeDay == default || _extraPracticeDay != today) return;

            ValidateExtraPracticeSeries();

            // 3 回に 2 回は続きもの、1 回は単体（続きもの・続きもの・単体の順）。
            bool wantSeries = (_extraPracticeTurn % 3) != 2;
            _extraPracticeTurn++;

            if (wantSeries && TryStartSeriesPracticeToday(today))
                return;

            TryStartStandalonePracticeToday(today);
        }

        bool TryStartSeriesPracticeToday(DateTime today)
        {
            if (_practiceSeries != null)
            {
                var a = FindClubPlayer(PlayerClub, _practiceSeries.PlayerIdA);
                var b = FindClubPlayer(PlayerClub, _practiceSeries.PlayerIdB);
                // どちらかが怪我・不在などで今日練習できない日は、組を残したまま単体に替える。
                if (a == null || b == null || !_pending.ContainsKey(a.Id) || !_pending.ContainsKey(b.Id))
                    return false;

                _extraPractice = new ExtraPracticeInfo
                {
                    Date = today,
                    PlayerIdA = a.Id,
                    PlayerIdB = b.Id,
                    Stat = _practiceSeries.Stat,
                    IsSeries = true,
                    SeriesStep = _practiceSeries.Count + 1,
                    GainA = ExtraPracticeGain(a, _practiceSeries.Stat),
                    GainB = ExtraPracticeGain(b, _practiceSeries.Stat)
                };
                return true;
            }

            var pool = ExtraPracticePool();
            var eligible = new List<Player>();
            for (int i = 0; i < pool.Count; i++)
            {
                if (SkillCatalog.FindEmptyLearnSlot(pool[i]) >= 0)
                    eligible.Add(pool[i]);
            }

            if (eligible.Count < 2) return false;

            int first = _random.Next(eligible.Count);
            int second = _random.Next(eligible.Count - 1);
            if (second >= first) second++;
            var p1 = eligible[first];
            var p2 = eligible[second];

            int stat = DecideSeriesPracticeStat(p1, p2);
            OrderSeriesActors(p1, p2, stat, out var actorA, out var actorB);

            _practiceSeries = new ExtraPracticeSeries
            {
                PlayerIdA = actorA.Id,
                PlayerIdB = actorB.Id,
                Stat = stat,
                Count = 0
            };

            _extraPractice = new ExtraPracticeInfo
            {
                Date = today,
                PlayerIdA = actorA.Id,
                PlayerIdB = actorB.Id,
                Stat = stat,
                IsSeries = true,
                SeriesStep = 1,
                GainA = ExtraPracticeGain(actorA, stat),
                GainB = ExtraPracticeGain(actorB, stat)
            };
            return true;
        }

        void TryStartStandalonePracticeToday(DateTime today)
        {
            var pool = ExtraPracticePool();
            // 単体の日は、続きものの 2 人は選ばない。
            if (_practiceSeries != null)
            {
                for (int i = pool.Count - 1; i >= 0; i--)
                {
                    if (_practiceSeries.Involves(pool[i].Id))
                        pool.RemoveAt(i);
                }
            }

            if (pool.Count < 2) return;
            int first = _random.Next(pool.Count);
            int second = _random.Next(pool.Count - 1);
            if (second >= first) second++;
            var a = pool[first];
            var b = pool[second];

            // 2人の練習の傾向（ポジション）から、伸ばす能力を1つ決める。
            int stat = _random.Next(2) == 0 ? PickPracticeStat(a.PreferredPosition) : PickPracticeStat(b.PreferredPosition);
            _extraPractice = new ExtraPracticeInfo
            {
                Date = today,
                PlayerIdA = a.Id,
                PlayerIdB = b.Id,
                Stat = stat,
                IsSeries = false,
                SeriesStep = 0,
                GainA = ExtraPracticeGain(a, stat),
                GainB = ExtraPracticeGain(b, stat)
            };
        }

        /// <summary>
        /// 2 人の組み合わせから続きものの練習の種類を決める（1 回目に決め、5 回とも同じ）。
        /// GK＋GK→守備、GK＋他→攻撃。GK なしは 4 回に 1 回スタミナ、それ以外は DF＋DF→守備、DF＋MF/FW→守備か攻撃、MF/FW＋MF/FW→攻撃。
        /// </summary>
        int DecideSeriesPracticeStat(Player p1, Player p2)
        {
            var g1 = PositionUtility.GroupOf(p1.PreferredPosition);
            var g2 = PositionUtility.GroupOf(p2.PreferredPosition);
            bool gk1 = g1 == PositionGroup.GK;
            bool gk2 = g2 == PositionGroup.GK;
            if (gk1 && gk2) return 1;
            if (gk1 || gk2) return 0;

            if (_random.Next(4) == 0) return 2;
            if (g1 == PositionGroup.DF && g2 == PositionGroup.DF) return 1;
            if (g1 == PositionGroup.DF || g2 == PositionGroup.DF) return _random.Next(2) == 0 ? 1 : 0;
            return 0;
        }

        /// <summary>劇の A・B の役を決める（5 回とも同じ）。攻撃は前が A（GK は B）、守備は後ろが A（GK は A）、スタミナは id 順。</summary>
        static void OrderSeriesActors(Player p1, Player p2, int stat, out Player actorA, out Player actorB)
        {
            if (stat == 2)
            {
                if (string.CompareOrdinal(p1.Id, p2.Id) <= 0) { actorA = p1; actorB = p2; }
                else { actorA = p2; actorB = p1; }
                return;
            }

            int r1 = ForwardRank(p1.PreferredPosition);
            int r2 = ForwardRank(p2.PreferredPosition);
            int cmp = stat == 0 ? r2.CompareTo(r1) : r1.CompareTo(r2); // 攻撃: 前(大)がA / 守備: 後ろ(小)がA
            if (cmp == 0) cmp = string.CompareOrdinal(p1.Id, p2.Id);
            if (cmp <= 0) { actorA = p1; actorB = p2; }
            else { actorA = p2; actorB = p1; }
        }

        static int ForwardRank(Position pos)
        {
            switch (PositionUtility.GroupOf(pos))
            {
                case PositionGroup.FW: return 3;
                case PositionGroup.MF: return 2;
                case PositionGroup.DF: return 1;
                default: return 0;
            }
        }

        /// <summary>今日練習している自クラブの選手（ベテランを除く）のうち、出場の少ないほう半分。境目と同じ出場数の選手は含める。</summary>
        List<Player> ExtraPracticePool()
        {
            var list = new List<Player>();
            var squad = PlayerClub.Squad;
            for (int i = 0; i < squad.Count; i++)
            {
                var p = squad[i];
                if (p == null || string.IsNullOrEmpty(p.Id) || p.Phase == GrowthPhase.Veteran) continue;
                if (!_pending.ContainsKey(p.Id)) continue;
                list.Add(p);
            }

            if (list.Count < 2) return list;
            list.Sort((x, y) =>
            {
                int c = x.Appearances.CompareTo(y.Appearances);
                return c != 0 ? c : string.CompareOrdinal(x.Id, y.Id);
            });

            int size = Math.Max(2, (list.Count + 1) / 2);
            int limit = list[size - 1].Appearances;
            int count = size;
            while (count < list.Count && list[count].Appearances <= limit) count++;
            if (count < list.Count) list.RemoveRange(count, list.Count - count);
            return list;
        }

        /// <summary>練習1日分の上昇量（上がる抽選に当たったときと同じ式）。</summary>
        double ExtraPracticeGain(Player player, int stat)
        {
            double offenseMult;
            double staminaMult;
            ClubMath.PracticeMultiplier(PlayerClub, player, out offenseMult, out staminaMult);
            double mult = stat == 2 ? staminaMult : offenseMult;
            return ScaledGain(ClubMath.TrainingBaseAdd * mult, player.ConditionGainPercent());
        }

        /// <summary>AdvanceDay で成長を締めたあとに呼ぶ。</summary>
        void ApplyExtraPractice()
        {
            var info = _extraPractice;
            if (info == null || info.Applied || info.Date != Time.CurrentDate.Date) return;
            info.Applied = true;
            Player a;
            Player b;
            StaffMember unused;
            if (!TryClubPerson(info.PlayerIdA, out a, out unused) || a == null) return;
            if (!TryClubPerson(info.PlayerIdB, out b, out unused) || b == null) return;
            ApplyStat(a, info.Stat, info.GainA);
            ApplyStat(b, info.Stat, info.GainB);
            _relations.AddAffinity(a.Id, b.Id, ExtraPracticeAffinity, info.Date);

            if (info.IsSeries && _practiceSeries != null
                && _practiceSeries.PlayerIdA == a.Id && _practiceSeries.PlayerIdB == b.Id)
            {
                _practiceSeries.Count++;
                if (_practiceSeries.Count >= ExtraPracticeSeriesGoal)
                {
                    int stat = _practiceSeries.Stat;
                    if (SkillCatalog.LearnPracticeSkill(a, stat, out var skillA, out _))
                        _learnedSkills.Add(new LearnedSkillNotice { PlayerId = a.Id, SkillId = skillA.Id });
                    if (SkillCatalog.LearnPracticeSkill(b, stat, out var skillB, out _))
                        _learnedSkills.Add(new LearnedSkillNotice { PlayerId = b.Id, SkillId = skillB.Id });
                    _practiceSeries = null;
                }
            }
        }

        /// <summary>
        /// 毎月 1 日に相手クラブの選手（ベテラン除く・空き枠あり）を 12 分の 4 の割合で 1 人選び、
        /// 同じ決め方でスキルを 1 つ覚えさせる（日付とクラブ名から決め、乱数の並びを変えない）。
        /// </summary>
        void MonthlyRivalPracticeSkills()
        {
            var today = Time.CurrentDate.Date;
            string dateKey = today.Year.ToString(CultureInfo.InvariantCulture) + "-" + today.Month.ToString(CultureInfo.InvariantCulture);

            for (int c = 0; c < Clubs.Count; c++)
            {
                var club = Clubs[c];
                if (club == null || club.IsPlayerOwned || club.Squad == null) continue;
                string clubKey = dateKey + "|" + (club.Name ?? club.Id ?? "");
                int triggerHash = PracticeHash(clubKey + "|trigger");
                if (triggerHash % RivalMonthlyLearnDenominator >= RivalMonthlyLearnNumerator) continue;

                var candidates = new List<Player>();
                for (int i = 0; i < club.Squad.Count; i++)
                {
                    var p = club.Squad[i];
                    if (p == null || p.Phase == GrowthPhase.Veteran) continue;
                    if (SkillCatalog.FindEmptyLearnSlot(p) >= 0) candidates.Add(p);
                }

                if (candidates.Count == 0) continue;
                int pick = PracticeHash(clubKey + "|player") % candidates.Count;
                var player = candidates[pick];

                int stat = RivalPracticeStat(player, PracticeHash(clubKey + "|stat"));
                SkillCatalog.LearnPracticeSkill(player, stat, out _, out _);
            }
        }

        static int RivalPracticeStat(Player player, int hash)
        {
            var group = PositionUtility.GroupOf(player.PreferredPosition);
            if (group == PositionGroup.GK) return (hash % 2 == 0) ? 0 : 1;
            if (hash % 4 == 0) return 2;
            if (group == PositionGroup.DF) return (hash % 3 == 0) ? 0 : 1;
            return (hash % 3 == 0) ? 1 : 0;
        }

        static int PracticeHash(string text)
        {
            int hash = 53;
            text = text ?? "";
            for (int i = 0; i < text.Length; i++)
                hash = unchecked(hash * 31 + text[i]);
            return hash & int.MaxValue;
        }

        /// <summary>
        /// 特別練習・パーティーの伸び。stat は 0 攻撃・1 守備・2 スタミナ。
        /// 版 1.76：攻撃は、その選手のタイプの配分の比で SHT・DRI・PAS のどれか 1 つを伸ばす（台詞の「攻撃」はそのまま）。
        /// </summary>
        void ApplyStat(Player player, int stat, double gain)
        {
            if (gain <= 0d) return;
            int moved = stat == 0 ? PlayerTypeCatalog.PickAttackStat(player, _random.NextDouble())
                : stat == 1 ? Player.StatDefense : Player.StatStamina;
            // 版 1.81：攻撃は 1 つの能力にまとめて入れるので 3 倍。
            if (Player.IsAttackStat(moved)) gain *= Player.AttackSplitFactor;
            player.ApplyStatGrowth(moved, gain);
        }

        void WriteExtraPractice(GameSaveFile file)
        {
            file.ExtraPracticeWeekTicks = _extraPracticeWeek == default ? 0 : _extraPracticeWeek.Ticks;
            file.ExtraPracticeDayTicks = _extraPracticeDay == default ? 0 : _extraPracticeDay.Ticks;
            file.ExtraPracticeTurn = _extraPracticeTurn;
            if (_practiceSeries != null)
            {
                file.ExtraPracticeSeriesA = _practiceSeries.PlayerIdA;
                file.ExtraPracticeSeriesB = _practiceSeries.PlayerIdB;
                file.ExtraPracticeSeriesStat = _practiceSeries.Stat;
                file.ExtraPracticeSeriesCount = _practiceSeries.Count;
            }
            else
            {
                file.ExtraPracticeSeriesA = null;
                file.ExtraPracticeSeriesB = null;
                file.ExtraPracticeSeriesStat = 0;
                file.ExtraPracticeSeriesCount = 0;
            }

            if (_learnedSkills.Count > 0)
            {
                var pids = new string[_learnedSkills.Count];
                var sids = new string[_learnedSkills.Count];
                for (int i = 0; i < _learnedSkills.Count; i++)
                {
                    pids[i] = _learnedSkills[i].PlayerId;
                    sids[i] = _learnedSkills[i].SkillId;
                }
                file.LearnedSkillPlayerIds = pids;
                file.LearnedSkillIds = sids;
            }
            else
            {
                file.LearnedSkillPlayerIds = null;
                file.LearnedSkillIds = null;
            }
        }

        void ReadExtraPractice(GameSaveFile file)
        {
            _extraPracticeWeek = file.ExtraPracticeWeekTicks > 0 ? new DateTime(file.ExtraPracticeWeekTicks) : default;
            _extraPracticeDay = file.ExtraPracticeDayTicks > 0 ? new DateTime(file.ExtraPracticeDayTicks) : default;
            _extraPracticeTurn = file.ExtraPracticeTurn > 0 ? file.ExtraPracticeTurn : 0;

            if (!string.IsNullOrEmpty(file.ExtraPracticeSeriesA) && !string.IsNullOrEmpty(file.ExtraPracticeSeriesB))
            {
                _practiceSeries = new ExtraPracticeSeries
                {
                    PlayerIdA = file.ExtraPracticeSeriesA,
                    PlayerIdB = file.ExtraPracticeSeriesB,
                    Stat = Math.Max(0, Math.Min(2, file.ExtraPracticeSeriesStat)),
                    Count = Math.Max(0, Math.Min(ExtraPracticeSeriesGoal - 1, file.ExtraPracticeSeriesCount))
                };
            }
            else
            {
                _practiceSeries = null;
            }

            _learnedSkills.Clear();
            if (file.LearnedSkillPlayerIds != null && file.LearnedSkillIds != null)
            {
                int n = Math.Min(file.LearnedSkillPlayerIds.Length, file.LearnedSkillIds.Length);
                for (int i = 0; i < n; i++)
                {
                    if (!string.IsNullOrEmpty(file.LearnedSkillPlayerIds[i]) && !string.IsNullOrEmpty(file.LearnedSkillIds[i]))
                        _learnedSkills.Add(new LearnedSkillNotice
                        {
                            PlayerId = file.LearnedSkillPlayerIds[i],
                            SkillId = file.LearnedSkillIds[i]
                        });
                }
            }

            ValidateExtraPracticeSeries();
        }
    }
}
