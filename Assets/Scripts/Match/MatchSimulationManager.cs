using System;
using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;

namespace SoccerClub.Match
{
    /// <summary>
    /// 全10回抽選の試合。攻守決定 → ドリブル・パスで守備者と勝負 → 抜けたらシュートで GK と勝負（版 1.75）。
    /// スタミナは前半から常時、(現在Sta/最大Sta) を Off/Def に乗算する。
    /// </summary>
    public sealed class MatchSimulationManager : IMatchSimulation
    {
        public const int DrawCount = 10;
        // 止められたシュートの内訳の重み（セーブ 6：枠外 3：ポスト 1）。
        const int MissSaveWeight = 6;
        const int MissWideWeight = 3;
        const int MissPostWeight = 1;
        // 最大スタミナ 100 の選手の 1 回ごとの減り方（版 1.56 で 3・7 から調整）。
        // 平均的なチームで交代枠 5 人をほぼ使い切り、スタミナがリーグ平均の 1.3 倍のチームでも 3 人ほど交代する。
        public const double AllPlayersStaminaDrain = 6d;
        public const double ParticipantExtraDrain = 10d;
        /// <summary>ベンチは走らないので、スタメンより少なく減らす（交代の候補はスタミナ比 0.6 以上）。</summary>
        public const double BenchStaminaDrain = 3d;

        /// <summary>
        /// スタミナの減り方の基準（版 1.55）。上の 3 と 7 は「最大スタミナ 100 の選手」の減り方で、
        /// 実際はリーグ全体の平均の最大スタミナ ÷ 100 を掛ける。平均的な選手は 1 回で約 6%（関わると +10%）減り、
        /// 平均よりスタミナの高い選手は疲れにくく、低い選手は早く交代する。
        /// </summary>
        public const double StaminaDrainReference = 100d;

        /// <summary>リーグ全体の平均の最大スタミナ。GameSession が設定する。null か 0 以下なら、この試合の先発 22 人の平均を使う。</summary>
        public Func<double> StaminaBaseline { get; set; }

        // この試合で 3・7 に掛ける倍率（基準 ÷ 100、最低 1）。
        double _drainUnit = 1d;

        /// <summary>同じ試合に一緒に出ている相手との関係で、実効攻撃・実効守備に掛ける上乗せ（いちばん強い関係の1つだけ）。</summary>
        public const double FriendChemistry = 0.01d;
        public const double LoverChemistry = 0.02d;
        public const double BestFriendChemistry = 0.02d;
        public const double MarriedChemistry = 0.03d;

        readonly ILineupSelector _lineupSelector;
        readonly GameRandom _random;
        readonly Dictionary<Player, double> _chemistry = new Dictionary<Player, double>();

        /// <summary>2人の関係の段階を返す。null なら連携の上乗せは無し。GameSession が設定する。</summary>
        public Func<Player, Player, RelationStage> RelationLookup { get; set; }

        /// <summary>クラブごとの試合での強さの倍率（攻撃・守備にかける）。null なら 1。GameSession が設定する。</summary>
        public Func<Club, double> ClubStrengthModifier { get; set; }

        /// <summary>版 2.09：クラブのその試合の作戦（ロッカールームで選ぶ）。null を返せば作戦なし。GameSession が設定する。</summary>
        public Func<Club, TacticPlan?> TacticLookup { get; set; }

        double Tactic(Club club, TacticStat stat)
        {
            var lookup = TacticLookup;
            if (lookup == null || club == null) return 1d;
            var plan = lookup(club);
            return plan.HasValue ? MatchTactics.Factor(plan.Value, stat, _round >= DrawCount / 2) : 1d;
        }

        readonly Dictionary<Player, double> _teamFactor = new Dictionary<Player, double>();

        // 版 1.82：味方に効くスキル（ピッチにいる選手の分）。開始時と交代のたびに作り直す。
        readonly Dictionary<TeamSheet, List<KeyValuePair<SkillDef, double>>> _auras = new Dictionary<TeamSheet, List<KeyValuePair<SkillDef, double>>>();
        int _round;

        public MatchSimulationManager(ILineupSelector lineupSelector, GameRandom random = null)
        {
            _lineupSelector = lineupSelector;
            _random = random ?? GameRandom.Create();
        }

        public MatchResult Simulate(Club home, Club away, bool allowPenaltyIfDraw)
        {
            var resultEvents = new List<DuelEvent>();
            var homeState = new MatchTeamState { Club = home, Sheet = _lineupSelector.BuildSheet(home) };
            var awayState = new MatchTeamState { Club = away, Sheet = _lineupSelector.BuildSheet(away) };
            var homeMatchday = Snapshot(homeState.Sheet);
            var awayMatchday = Snapshot(awayState.Sheet);
            var homeXi = CloneXi(homeState.Sheet);
            var awayXi = CloneXi(awayState.Sheet);
            var homeAppeared = new HashSet<Player>();
            var awayAppeared = new HashSet<Player>();
            var substitutions = new List<Substitution>();
            ResetSheetStamina(homeState.Sheet);
            ResetSheetStamina(awayState.Sheet);
            _drainUnit = DrainUnit(homeState.Sheet, awayState.Sheet);
            _chemistry.Clear();
            SetTeamFactors(home, away);
            RefreshChemistry(homeState.Sheet);
            RefreshChemistry(awayState.Sheet);
            NoteAppeared(homeState.Sheet, homeAppeared);
            NoteAppeared(awayState.Sheet, awayAppeared);
            _auras.Clear();
            RebuildAura(homeState.Sheet);
            RebuildAura(awayState.Sheet);

            for (int round = 0; round < DrawCount; round++)
            {
                _round = round;
                bool homeAttacks = RollAttacker(homeState, awayState);
                var attack = homeAttacks ? homeState : awayState;
                var defense = homeAttacks ? awayState : homeState;
                ResolveAttackRound(round, attack, defense, resultEvents);
                DrainForRound(homeState, awayState, resultEvents[resultEvents.Count - 1], _drainUnit);
                if (TrySubstitute(homeState, true, round, substitutions))
                {
                    RefreshChemistry(homeState.Sheet);
                    RebuildAura(homeState.Sheet);
                }

                if (TrySubstitute(awayState, false, round, substitutions))
                {
                    RefreshChemistry(awayState.Sheet);
                    RebuildAura(awayState.Sheet);
                }
                NoteAppeared(homeState.Sheet, homeAppeared);
                NoteAppeared(awayState.Sheet, awayAppeared);
            }

            var result = new MatchResult
            {
                Home = home,
                Away = away,
                HomeGoals = homeState.Goals,
                AwayGoals = awayState.Goals,
                Events = resultEvents,
                HomeAppeared = new List<Player>(homeAppeared),
                AwayAppeared = new List<Player>(awayAppeared),
                HomeBench = Unappeared(homeMatchday, homeAppeared),
                AwayBench = Unappeared(awayMatchday, awayAppeared),
                HomeXi = homeXi,
                AwayXi = awayXi,
                Substitutions = substitutions
            };

            if (result.HomeGoals == result.AwayGoals && allowPenaltyIfDraw)
            {
                ResolvePenalty(result, homeState, awayState);
            }

            return result;
        }

        public MatchResult PenaltyShootout(Club home, Club away, int homeGoals, int awayGoals)
        {
            var result = new MatchResult
            {
                Home = home,
                Away = away,
                HomeGoals = homeGoals,
                AwayGoals = awayGoals
            };
            var homeState = new MatchTeamState { Club = home, Sheet = _lineupSelector.BuildSheet(home) };
            var awayState = new MatchTeamState { Club = away, Sheet = _lineupSelector.BuildSheet(away) };
            _chemistry.Clear();
            SetTeamFactors(home, away);
            RefreshChemistry(homeState.Sheet);
            RefreshChemistry(awayState.Sheet);
            ResolvePenalty(result, homeState, awayState);
            return result;
        }

        bool RollAttacker(MatchTeamState home, MatchTeamState away)
        {
            double h = TeamPower(home) * Tactic(home.Club, TacticStat.Attack);
            double a = TeamPower(away) * Tactic(away.Club, TacticStat.Attack);
            double total = h + a;
            if (total <= 0d) return _random.NextDouble() < 0.5d;
            return _random.NextDouble() < h / total;
        }

        double TeamPower(MatchTeamState team)
        {
            double sum = 0d;
            var xi = team.Sheet.StartingXi;
            for (int i = 0; i < xi.Length; i++)
            {
                var slot = xi[i];
                if (slot == null || slot.Player == null) continue;
                sum += Offense(slot.Player, slot.Slot);
            }
            return Math.Max(0.0001d, sum);
        }

        /// <summary>
        /// 版 1.75：1 回の攻撃。攻撃側のボールの持ち主（FW・MF 中心）が、守備者 1〜2 人と順に勝負する。
        /// 勝負はドリブル（DRI vs DEF）かパス（PAS vs DEF）で、どちらにするかは DRI と PAS の比の確率で決める。
        /// ドリブルで勝てば同じ人がそのまま次へ、パスで勝てば 1 人抜いて味方の FW か MF に渡る。負けたら奪われて終わり。
        /// 守備者を全員抜いたら、シュート（SHT）と GK のセービング（DEF）の勝負。勝てばゴールで、直前のパスの出し手にアシスト。
        /// </summary>
        void ResolveAttackRound(int round, MatchTeamState attack, MatchTeamState defense, List<DuelEvent> events)
        {
            var attackers = new List<Player>();
            var first = PickHolder(attack.Sheet);
            if (first != null) attackers.Add(first);

            int defenderCount = _random.NextDouble() < 0.45d ? 2 : 1;
            var field = Compact(WeightedPick(defense.Sheet, false, defenderCount));
            var gk = defense.Sheet.Goalkeeper;
            var defenseLine = new List<Player>(field);
            if (gk != null && !defenseLine.Contains(gk)) defenseLine.Add(gk);
            var defensePlayers = defenseLine.ToArray();
            var defenseSlots = SlotsOf(defense.Sheet, defensePlayers);

            var attackerLost = new List<bool>();
            var lostIndex = new List<int>();
            var stepHolder = new List<int>();
            var stepPass = new List<bool>();
            int holder = 0;
            Player lastPasser = null;
            bool justReceived = false;
            int d = 0;
            while (attackers.Count > 0 && d < defensePlayers.Length)
            {
                var ball = attackers[holder];
                var ballSlot = FindSlot(attack.Sheet, ball);
                bool shot = d >= field.Length;
                bool pass = false;
                Player receiver = null;
                double off;
                if (shot)
                {
                    off = Shoot(ball, ballSlot) * Skill(ball, ballSlot, SkillStat.Shoot, SkillAction.Shoot, attack, defense, justReceived) * Tactic(attack.Club, TacticStat.Shoot);
                }
                else
                {
                    double dribble = Dribble(ball, ballSlot) * Skill(ball, ballSlot, SkillStat.Dribble, SkillAction.Dribble, attack, defense, justReceived) * Tactic(attack.Club, TacticStat.Dribble);
                    double passing = Passing(ball, ballSlot) * Skill(ball, ballSlot, SkillStat.Pass, SkillAction.Pass, attack, defense, justReceived) * Tactic(attack.Club, TacticStat.Pass);
                    double total = dribble + passing;
                    if (total > 0d && _random.NextDouble() < passing / total)
                        receiver = PickReceiver(attack.Sheet, attackers);
                    pass = receiver != null;
                    off = pass ? passing : dribble;
                }

                var stop = shot ? SkillAction.StopShot : (pass ? SkillAction.StopPass : SkillAction.StopDribble);
                double def = Defense(defensePlayers[d], defenseSlots[d]) * Skill(defensePlayers[d], defenseSlots[d], SkillStat.Defense, stop, defense, attack, false) * Tactic(defense.Club, TacticStat.Defense);
                stepHolder.Add(holder);
                stepPass.Add(pass);
                if (Roll(off, def))
                {
                    attackerLost.Add(false);
                    lostIndex.Add(d);
                    d++;
                    justReceived = pass;
                    if (pass)
                    {
                        lastPasser = ball;
                        attackers.Add(receiver);
                        holder = attackers.Count - 1;
                    }
                }
                else
                {
                    attackerLost.Add(true);
                    lostIndex.Add(holder);
                    break;
                }
            }

            bool breakthrough = attackers.Count > 0 && d >= field.Length;
            bool goal = defensePlayers.Length > 0 && d >= defensePlayers.Length && attackers.Count > 0;
            if (goal) attack.Goals++;
            var miss = ShotMiss.Save;
            if (breakthrough && !goal)
            {
                double roll = _random.NextDouble() * (MissSaveWeight + MissWideWeight + MissPostWeight);
                if (roll < MissSaveWeight) miss = ShotMiss.Save;
                else if (roll < MissSaveWeight + MissWideWeight) miss = ShotMiss.Wide;
                else miss = ShotMiss.Post;
            }
            var finalHolder = attackers.Count > 0 ? attackers[holder] : null;
            var attackerArray = attackers.ToArray();

            events.Add(new DuelEvent
            {
                Round = round,
                AttackClub = attack.Club,
                DefenseClub = defense.Club,
                Attacker = finalHolder,
                Attackers = attackerArray,
                AttackerSlots = SlotsOf(attack.Sheet, attackerArray),
                Defenders = field,
                DefenderSlots = SlotsOf(defense.Sheet, field),
                DefenseLine = defensePlayers,
                DefenseSlots = defenseSlots,
                StepAttackerLost = attackerLost.ToArray(),
                StepIndex = lostIndex.ToArray(),
                StepHolder = stepHolder.ToArray(),
                StepPass = stepPass.ToArray(),
                Goalkeeper = gk,
                Breakthrough = breakthrough,
                Goal = goal,
                Miss = miss,
                Assister = goal ? lastPasser : null
            });
        }

        // 版 1.75：最初のボールの持ち主の選ばれやすさ（実効の攻撃 × ライン）。FW・MF を中心にする。
        const double HolderWeightFw = 1.0d;
        const double HolderWeightMf = 0.7d;
        const double HolderWeightDf = 0.25d;

        static double LineWeight(Position slot)
        {
            switch (PositionUtility.GroupOf(slot))
            {
                case PositionGroup.FW: return HolderWeightFw;
                case PositionGroup.MF: return HolderWeightMf;
                case PositionGroup.DF: return HolderWeightDf;
                default: return 0d;
            }
        }

        /// <summary>最初のボールの持ち主。GK は選ばない。</summary>
        Player PickHolder(TeamSheet sheet)
        {
            double sum = 0d;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot?.Player == null || IsGoalkeeper(slot)) continue;
                sum += Offense(slot.Player, slot.Slot) * LineWeight(slot.Slot);
            }

            if (sum <= 0d) return FirstUnused(sheet, new HashSet<string>(), true);
            double cursor = _random.NextDouble() * sum;
            Player last = null;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot?.Player == null || IsGoalkeeper(slot)) continue;
                double w = Offense(slot.Player, slot.Slot) * LineWeight(slot.Slot);
                if (w <= 0d) continue;
                last = slot.Player;
                cursor -= w;
                if (cursor <= 0d) return slot.Player;
            }

            return last;
        }

        /// <summary>パスの受け手。まだボールに触れていない FW・MF から、実効の攻撃の重みで選ぶ。いなければ null（ドリブルにする）。</summary>
        Player PickReceiver(TeamSheet sheet, List<Player> touched)
        {
            double sum = 0d;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (!CanReceive(slot, touched)) continue;
                sum += Offense(slot.Player, slot.Slot);
            }

            if (sum <= 0d) return null;
            double cursor = _random.NextDouble() * sum;
            Player last = null;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (!CanReceive(slot, touched)) continue;
                last = slot.Player;
                cursor -= Offense(slot.Player, slot.Slot);
                if (cursor <= 0d) return slot.Player;
            }

            return last;
        }

        static bool CanReceive(LineupSlot slot, List<Player> touched)
        {
            if (slot?.Player == null || IsGoalkeeper(slot) || touched.Contains(slot.Player)) return false;
            var group = PositionUtility.GroupOf(slot.Slot);
            return group == PositionGroup.FW || group == PositionGroup.MF;
        }

        static Player[] Compact(Player[] picked)
        {
            var list = new List<Player>();
            if (picked == null) return list.ToArray();
            for (int i = 0; i < picked.Length; i++)
            {
                if (picked[i] != null) list.Add(picked[i]);
            }

            return list.ToArray();
        }

        static Position[] SlotsOf(TeamSheet sheet, IList<Player> players)
        {
            var slots = new Position[players.Count];
            for (int i = 0; i < players.Count; i++)
                slots[i] = FindSlot(sheet, players[i]);
            return slots;
        }

        static LineupSlot[] CloneXi(TeamSheet sheet)
        {
            var copy = new LineupSlot[11];
            if (sheet == null || sheet.StartingXi == null) return copy;
            int count = Math.Min(11, sheet.StartingXi.Length);
            for (int i = 0; i < count; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot == null || slot.Player == null) continue;
                copy[i] = new LineupSlot { Slot = slot.Slot, Player = slot.Player };
            }

            return copy;
        }

        bool Roll(double left, double right)
        {
            double total = Math.Max(0.0001d, left + right);
            return _random.NextDouble() < left / total;
        }

        Player[] WeightedPick(TeamSheet sheet, bool byOffense, int count)
        {
            var result = new Player[count];
            var used = new HashSet<string>();
            for (int n = 0; n < count; n++)
            {
                double sum = 0d;
                for (int i = 0; i < sheet.StartingXi.Length; i++)
                {
                    var slot = sheet.StartingXi[i];
                    if (slot?.Player == null || used.Contains(slot.Player.Id)) continue;
                    if (IsGoalkeeper(slot)) continue;
                    sum += Weight(slot, byOffense);
                }

                if (sum <= 0d)
                {
                    result[n] = FirstUnused(sheet, used, true);
                    if (result[n] != null) used.Add(result[n].Id);
                    continue;
                }

                double cursor = _random.NextDouble() * sum;
                for (int i = 0; i < sheet.StartingXi.Length; i++)
                {
                    var slot = sheet.StartingXi[i];
                    if (slot?.Player == null || used.Contains(slot.Player.Id)) continue;
                    if (IsGoalkeeper(slot)) continue;
                    cursor -= Weight(slot, byOffense);
                    if (cursor <= 0d)
                    {
                        result[n] = slot.Player;
                        used.Add(slot.Player.Id);
                        break;
                    }
                }
            }

            return result;
        }

        double Weight(LineupSlot slot, bool byOffense)
        {
            return byOffense ? Offense(slot.Player, slot.Slot) : Defense(slot.Player, slot.Slot);
        }

        double Offense(Player player, Position slot)
        {
            return player.EffectiveOffense(slot) * Chemistry(player);
        }

        double Defense(Player player, Position slot)
        {
            return player.EffectiveDefense(slot) * Chemistry(player);
        }

        double Shoot(Player player, Position slot)
        {
            return player.EffectiveShoot(slot) * Chemistry(player);
        }

        double Dribble(Player player, Position slot)
        {
            return player.EffectiveDribble(slot) * Chemistry(player);
        }

        double Passing(Player player, Position slot)
        {
            return player.EffectivePass(slot) * Chemistry(player);
        }

        /// <summary>
        /// 版 1.82：スキルの倍率（1 なら効果なし）。自分のスキル（条件つき）と、ピッチにいる味方のスキルを足す。
        /// 後半は 10 回のうち後ろの 5 回。own が null（PK 戦など）なら味方のスキルと「負けている」は見ない。
        /// </summary>
        double Skill(Player player, Position slot, SkillStat stat, SkillAction action, MatchTeamState own, MatchTeamState opponent, bool afterReceive)
        {
            if (player == null) return 1d;
            bool secondHalf = _round >= DrawCount / 2;
            bool losing = own != null && opponent != null && own.Goals < opponent.Goals;
            double factor = SkillCatalog.SelfFactor(player, stat, action, slot, secondHalf, losing, afterReceive);
            List<KeyValuePair<SkillDef, double>> aura;
            if (own == null || own.Sheet == null || !_auras.TryGetValue(own.Sheet, out aura)) return factor;
            for (int i = 0; i < aura.Count; i++)
            {
                if (SkillCatalog.AuraReaches(aura[i].Key, stat, slot, secondHalf, losing))
                    factor += aura[i].Key.Percent * aura[i].Value / 100d;
            }

            return factor;
        }

        /// <summary>ピッチにいる選手の「味方に効くスキル」を集める。</summary>
        void RebuildAura(TeamSheet sheet)
        {
            if (sheet == null || sheet.StartingXi == null) return;
            List<KeyValuePair<SkillDef, double>> list;
            if (!_auras.TryGetValue(sheet, out list))
            {
                list = new List<KeyValuePair<SkillDef, double>>();
                _auras[sheet] = list;
            }

            list.Clear();
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var player = sheet.StartingXi[i]?.Player;
                if (player == null || player.Skills == null) continue;
                for (int s = 0; s < player.Skills.Length; s++)
                {
                    double scale = SkillCatalog.SlotScale(player, s);
                    if (scale <= 0d) continue;
                    var skill = SkillCatalog.Find(player.Skills[s]);
                    if (skill != null && skill.IsAura) list.Add(new KeyValuePair<SkillDef, double>(skill, scale));
                }
            }
        }

        double Chemistry(Player player)
        {
            if (player == null) return 1d;
            double value = _chemistry.TryGetValue(player, out var chem) ? chem : 1d;
            if (_teamFactor.TryGetValue(player, out var team)) value *= team;
            return value;
        }

        /// <summary>試合の開始時に、両クラブの所属選手へクラブの倍率を割り当てる。倍率 1 のクラブは登録しない。</summary>
        void SetTeamFactors(Club home, Club away)
        {
            _teamFactor.Clear();
            var modifier = ClubStrengthModifier;
            if (modifier == null) return;
            AddTeamFactor(home, modifier(home));
            AddTeamFactor(away, modifier(away));
        }

        void AddTeamFactor(Club club, double factor)
        {
            if (club == null || club.Squad == null || Math.Abs(factor - 1d) < 1e-9) return;
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player != null) _teamFactor[player] = factor;
            }
        }

        /// <summary>スタメンの各選手について、一緒に出ている相手との一番強い関係の上乗せを決める。</summary>
        void RefreshChemistry(TeamSheet sheet)
        {
            if (sheet == null || sheet.StartingXi == null) return;
            var xi = sheet.StartingXi;
            for (int i = 0; i < xi.Length; i++)
            {
                var player = xi[i]?.Player;
                if (player != null) _chemistry.Remove(player);
            }

            if (sheet.Bench != null)
            {
                for (int i = 0; i < sheet.Bench.Length; i++)
                {
                    if (sheet.Bench[i] != null) _chemistry.Remove(sheet.Bench[i]);
                }
            }

            var lookup = RelationLookup;
            if (lookup == null) return;
            for (int i = 0; i < xi.Length; i++)
            {
                var a = xi[i]?.Player;
                if (a == null) continue;
                for (int j = i + 1; j < xi.Length; j++)
                {
                    var b = xi[j]?.Player;
                    if (b == null || ReferenceEquals(a, b)) continue;
                    double bonus = ChemistryFor(lookup(a, b));
                    if (bonus <= 0d) continue;
                    Raise(a, bonus);
                    Raise(b, bonus);
                }
            }
        }

        void Raise(Player player, double bonus)
        {
            double next = 1d + bonus;
            if (!_chemistry.TryGetValue(player, out var current) || next > current) _chemistry[player] = next;
        }

        public static double ChemistryFor(RelationStage stage)
        {
            switch (stage)
            {
                case RelationStage.Married: return MarriedChemistry;
                case RelationStage.Lover: return LoverChemistry;
                case RelationStage.BestFriend: return BestFriendChemistry;
                case RelationStage.Friend: return FriendChemistry;
                default: return 0d;
            }
        }

        static bool IsGoalkeeper(LineupSlot slot)
        {
            if (slot == null || slot.Player == null) return false;
            return slot.Slot == Position.GK || slot.Player.PreferredPosition == Position.GK;
        }

        static Player FirstUnused(TeamSheet sheet, HashSet<string> used, bool skipGoalkeeper)
        {
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                var player = slot?.Player;
                if (player == null || used.Contains(player.Id)) continue;
                if (skipGoalkeeper && IsGoalkeeper(slot)) continue;
                return player;
            }

            return null;
        }

        static Position FindSlot(TeamSheet sheet, Player player)
        {
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                if (sheet.StartingXi[i]?.Player == player) return sheet.StartingXi[i].Slot;
            }
            return player.PreferredPosition;
        }

        static List<Player> Snapshot(TeamSheet sheet)
        {
            var list = new List<Player>();
            if (sheet == null) return list;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var player = sheet.StartingXi[i]?.Player;
                if (player != null) list.Add(player);
            }

            if (sheet.Bench == null) return list;
            for (int i = 0; i < sheet.Bench.Length; i++)
            {
                if (sheet.Bench[i] != null) list.Add(sheet.Bench[i]);
            }

            return list;
        }

        static void NoteAppeared(TeamSheet sheet, HashSet<Player> appeared)
        {
            if (sheet == null) return;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var player = sheet.StartingXi[i]?.Player;
                if (player != null) appeared.Add(player);
            }
        }

        static List<Player> Unappeared(List<Player> matchday, HashSet<Player> appeared)
        {
            var bench = new List<Player>();
            for (int i = 0; i < matchday.Count; i++)
            {
                if (!appeared.Contains(matchday[i])) bench.Add(matchday[i]);
            }

            return bench;
        }

        static void ResetSheetStamina(TeamSheet sheet)
        {
            if (sheet == null) return;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
                sheet.StartingXi[i]?.Player?.ResetMatchStamina();
            if (sheet.Bench == null) return;
            for (int i = 0; i < sheet.Bench.Length; i++)
                sheet.Bench[i]?.ResetMatchStamina();
        }

        /// <summary>
        /// スタメンのスタミナ合計が相手より少ないほど、そのチームの減り方を大きくする。
        /// 減ったスタミナ比だけ、実効攻撃と実効守備が下がる。
        /// </summary>
        /// <summary>この試合のスタミナの減り方の倍率。リーグ平均の最大スタミナ ÷ 100（最低 1）。</summary>
        double DrainUnit(TeamSheet home, TeamSheet away)
        {
            double baseline = 0d;
            var source = StaminaBaseline;
            if (source != null) baseline = source();
            if (!(baseline > 0d))
            {
                double sum = 0d;
                int count = 0;
                foreach (var sheet in new[] { home, away })
                {
                    if (sheet == null || sheet.StartingXi == null) continue;
                    for (int i = 0; i < sheet.StartingXi.Length; i++)
                    {
                        var player = sheet.StartingXi[i]?.Player;
                        if (player == null) continue;
                        sum += player.StaminaMax;
                        count++;
                    }
                }

                baseline = count > 0 ? sum / count : StaminaDrainReference;
            }

            return Math.Max(1d, baseline / StaminaDrainReference);
        }

        void DrainForRound(MatchTeamState home, MatchTeamState away, DuelEvent duel, double unit)
        {
            double homeSum = StaminaSum(home != null ? home.Sheet : null);
            double awaySum = StaminaSum(away != null ? away.Sheet : null);
            var involved = new HashSet<Player>();
            if (duel != null)
            {
                AddInvolved(involved, duel.Attackers);
                AddInvolved(involved, duel.Defenders);
                if (duel.Breakthrough && duel.Goalkeeper != null) involved.Add(duel.Goalkeeper);
            }

            DrainTeam(home, away, homeSum, awaySum, involved, unit);
            DrainTeam(away, home, awaySum, homeSum, involved, unit);
        }

        static void AddInvolved(HashSet<Player> involved, Player[] people)
        {
            if (people == null) return;
            for (int i = 0; i < people.Length; i++)
            {
                if (people[i] != null) involved.Add(people[i]);
            }
        }

        static double StaminaSum(TeamSheet sheet)
        {
            if (sheet == null || sheet.StartingXi == null) return 0d;
            double sum = 0d;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var player = sheet.StartingXi[i]?.Player;
                if (player != null) sum += Math.Max(0d, player.StaminaCurrent);
            }

            return sum;
        }

        static double DrainScale(double mine, double theirs)
        {
            if (mine >= theirs || theirs <= 0d) return 1d;
            return 1d + (theirs - mine) / theirs;
        }

        void DrainTeam(MatchTeamState team, MatchTeamState opponent, double mine, double theirs, HashSet<Player> involved, double unit)
        {
            var sheet = team != null ? team.Sheet : null;
            if (sheet == null) return;
            double scale = DrainScale(mine, theirs) * unit;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var player = sheet.StartingXi[i]?.Player;
                if (player == null) continue;
                double loss = AllPlayersStaminaDrain * scale;
                if (involved != null && involved.Contains(player))
                    loss += ParticipantExtraDrain * scale;
                // 版 1.82：STA のスキルは、その % だけ減り方を小さくする。
                loss /= Skill(player, sheet.StartingXi[i].Slot, SkillStat.Stamina, SkillAction.None, team, opponent, false);
                player.StaminaCurrent = Math.Max(0d, player.StaminaCurrent - loss);
            }

            if (sheet.Bench == null) return;
            for (int i = 0; i < sheet.Bench.Length; i++)
            {
                var player = sheet.Bench[i];
                if (player == null) continue;
                player.StaminaCurrent = Math.Max(0d, player.StaminaCurrent - BenchStaminaDrain * unit);
            }
        }

        /// <summary>
        /// いちばん疲れた 1 人を交代する。交代したら true。キーパーはキーパーとだけ代わる。
        /// 代わりのキーパーがいないときは、キーパーを飛ばして次に疲れた人を見る。
        /// </summary>
        bool TrySubstitute(MatchTeamState team, bool home, int round, List<Substitution> substitutions)
        {
            var sheet = team.Sheet;
            if (sheet.SubstitutionsUsed >= TeamSheet.MaxSubstitutions) return false;
            if (sheet.Bench == null || sheet.Bench.Length == 0) return false;

            int worstIndex = MostTiredIndex(sheet, true);
            if (worstIndex < 0) return false;

            int benchIndex = FindReplacement(sheet, sheet.StartingXi[worstIndex].Slot);
            if (benchIndex < 0 && sheet.StartingXi[worstIndex].Slot == Position.GK)
            {
                worstIndex = MostTiredIndex(sheet, false);
                if (worstIndex < 0) return false;
                benchIndex = FindReplacement(sheet, sheet.StartingXi[worstIndex].Slot);
            }

            if (benchIndex < 0) return false;

            var outgoing = sheet.StartingXi[worstIndex].Player;
            var incoming = sheet.Bench[benchIndex];
            sheet.StartingXi[worstIndex].Player = incoming;
            sheet.Bench[benchIndex] = outgoing;
            sheet.SubstitutionsUsed++;
            if (substitutions != null)
            {
                substitutions.Add(new Substitution
                {
                    Round = round,
                    Home = home,
                    SlotIndex = worstIndex,
                    Out = outgoing,
                    In = incoming
                });
            }

            return true;
        }

        /// <summary>スタミナが 45% より下で、いちばん疲れた人の枠の番号。いなければ -1。</summary>
        static int MostTiredIndex(TeamSheet sheet, bool includeKeeper)
        {
            int worstIndex = -1;
            double worstRatio = 1d;
            for (int i = 0; i < sheet.StartingXi.Length; i++)
            {
                var slot = sheet.StartingXi[i];
                if (slot?.Player == null) continue;
                if (!includeKeeper && slot.Slot == Position.GK) continue;
                double ratio = slot.Player.StaminaRatio();
                if (ratio < 0.45d && ratio < worstRatio)
                {
                    worstRatio = ratio;
                    worstIndex = i;
                }
            }

            return worstIndex;
        }

        /// <summary>この枠に出せる控えのうち、能力がいちばん高い人のベンチの番号。いなければ -1。</summary>
        static int FindReplacement(TeamSheet sheet, Position targetSlot)
        {
            int benchIndex = -1;
            double best = double.NegativeInfinity;
            for (int i = 0; i < sheet.Bench.Length; i++)
            {
                var candidate = sheet.Bench[i];
                if (candidate == null) continue;
                if ((candidate.PreferredPosition == Position.GK) != (targetSlot == Position.GK)) continue;
                if (!PositionUtility.IsPlayable(candidate.SuitabilityAt(targetSlot))) continue;
                if (candidate.StaminaRatio() < 0.6d) continue;
                double score = candidate.EffectiveOffense(targetSlot) + candidate.EffectiveDefense(targetSlot);
                // 版 1.98：出場機会を約束した選手を優先して出す。
                if (candidate.PlayPromised) score += 1e9;
                if (score > best)
                {
                    best = score;
                    benchIndex = i;
                }
            }

            return benchIndex;
        }

        /// <summary>
        /// PK 戦。キッカーと相手 GK の 1 対 1 を、ホーム、アウェイの順に 5 本ずつ蹴る。
        /// 5 本で成功が多いほうの勝ち。同じならサドンデス（1 本ずつ蹴り、片方だけ決めたら終わり）。
        /// 1 本の成功は、キッカーの攻撃と GK の守備 × PenaltyKeeperWeight の割合抽選。
        /// キッカーは先発の攻撃の高い順で、GK は最後。11 人が蹴ったら最初に戻る。得点には足さない。
        /// </summary>
        void ResolvePenalty(MatchResult result, MatchTeamState home, MatchTeamState away)
        {
            var homeKickers = KickOrder(home.Sheet);
            var awayKickers = KickOrder(away.Sheet);
            var homeKeeper = home.Sheet != null ? home.Sheet.Goalkeeper : null;
            var awayKeeper = away.Sheet != null ? away.Sheet.Goalkeeper : null;
            _round = DrawCount;
            result.PenaltyKicks.Clear();
            int homePk = 0;
            int awayPk = 0;
            int homeNext = 0;
            int awayNext = 0;
            for (int i = 0; i < PenaltyKicksEach; i++)
            {
                if (Kick(result, true, homeKickers, ref homeNext, awayKeeper)) homePk++;
                if (Kick(result, false, awayKickers, ref awayNext, homeKeeper)) awayPk++;
            }

            for (int guard = 0; homePk == awayPk && guard < 200; guard++)
            {
                if (Kick(result, true, homeKickers, ref homeNext, awayKeeper)) homePk++;
                if (Kick(result, false, awayKickers, ref awayNext, homeKeeper)) awayPk++;
            }

            // 決まらないことはまず無いが、念のため。
            if (homePk == awayPk)
            {
                if (_random.NextDouble() < 0.5d) homePk++;
                else awayPk++;
            }

            result.DecidedByPenalty = true;
            result.HomePk = homePk;
            result.AwayPk = awayPk;
            result.PenaltyWinner = homePk > awayPk ? result.Home : result.Away;
        }

        const int PenaltyKicksEach = 5;
        /// <summary>同じくらいの能力なら成功率は約 74%（1 / 1.35）。</summary>
        const double PenaltyKeeperWeight = 0.35d;

        bool Kick(MatchResult result, bool home, List<LineupSlot> kickers, ref int next, Player keeper)
        {
            LineupSlot kicker = kickers.Count > 0 ? kickers[next % kickers.Count] : null;
            next++;
            // 版 1.75：PK はシュート（SHT）で蹴る。
            double off = kicker != null && kicker.Player != null
                ? Shoot(kicker.Player, kicker.Slot) * Skill(kicker.Player, kicker.Slot, SkillStat.Shoot, SkillAction.Shoot, null, null, false)
                : 1d;
            double def = keeper != null ? Defense(keeper, Position.GK) * Skill(keeper, Position.GK, SkillStat.Defense, SkillAction.StopShot, null, null, false) : 0d;
            bool scored = Roll(off, def * PenaltyKeeperWeight);
            result.PenaltyKicks.Add(new PenaltyKick
            {
                Home = home,
                Kicker = kicker != null ? kicker.Player : null,
                Keeper = keeper,
                Scored = scored
            });
            return scored;
        }

        List<LineupSlot> KickOrder(TeamSheet sheet)
        {
            var field = new List<LineupSlot>();
            LineupSlot gk = null;
            var xi = sheet != null ? sheet.StartingXi : null;
            if (xi != null)
            {
                for (int i = 0; i < xi.Length; i++)
                {
                    var slot = xi[i];
                    if (slot == null || slot.Player == null) continue;
                    if (slot.Slot == Position.GK && gk == null) gk = slot;
                    else field.Add(slot);
                }
            }

            field.Sort((x, y) => Shoot(y.Player, y.Slot).CompareTo(Shoot(x.Player, x.Slot)));
            if (gk != null) field.Add(gk);
            return field;
        }
    }
}
