using System;
using System.Collections.Generic;
using SoccerClub.Data;

namespace SoccerClub.Core
{
    /// <summary>コーチが持ってくる「潜在スキルを引き出す特訓」の提案（版 1.82）。</summary>
    public sealed class TrainingProposal
    {
        public string CoachId;

        /// <summary>main に最初に出した日（DateTime.Date.Ticks）。放置して平日 3 日たつと消える（ProposalExpiry）。</summary>
        public long ShownTicks;
    }

    /// <summary>特訓の候補 1 人。</summary>
    public sealed class TrainingCandidate
    {
        public Player Player;
        public int Days;
        /// <summary>コーチの得意グループの選手。</summary>
        public bool Favorite;
    }

    /// <summary>
    /// コーチの特訓（版 1.82）。
    /// ・月の初めに 1 回、潜在スキルが隠れている選手がいて、空いているコーチ（ヘッドコーチと 2 人のコーチ）がいれば、
    ///   レベルの重みで 1 人を選んで提案を出す。選手はプレイヤーが選ぶ（見送ってもよい）。
    /// ・期間は営業日（IsHoliday でない日）で数える。得意グループの選手は 12、それ以外は 36。コーチのレベルが高いほど短い。
    /// ・1 人のコーチが特訓するのは同時に 1 人まで。終わったら潜在スキルが目覚め、main で立ち絵の画面を出す。
    /// ・他クラブは月の初めに、特訓中の選手がいなければ 1 人を自動で特訓する（期間も同じ決まり）。
    /// </summary>
    public sealed partial class GameSession
    {
        TrainingProposal _trainingProposal;
        readonly List<string> _awakened = new List<string>();
        // 毎フレーム呼ばれるので、取り下げの判定は 1 日 1 回にする。
        long _trainingCheckedTicks;

        /// <summary>いまの特訓の提案。放置して平日 3 日たったら消える。</summary>
        public TrainingProposal CurrentTrainingProposal
        {
            get
            {
                if (_trainingProposal == null || GameOver) return null;
                long today = Time.CurrentDate.Date.Ticks;
                if (_trainingProposal.ShownTicks <= 0) _trainingProposal.ShownTicks = today;
                if (_trainingCheckedTicks == today) return _trainingProposal;
                _trainingCheckedTicks = today;
                var coach = TrainingCoach(_trainingProposal);
                if (ProposalExpiry.Expired(_trainingProposal.ShownTicks, today) || coach == null || CoachBusy(PlayerClub, coach)
                    || TrainingCandidates(_trainingProposal).Count == 0)
                {
                    _trainingProposal = null;
                    return null;
                }

                return _trainingProposal;
            }
        }

        public StaffMember TrainingCoach(TrainingProposal proposal)
        {
            if (proposal == null || string.IsNullOrEmpty(proposal.CoachId)) return null;
            foreach (var coach in Coaches(PlayerClub))
                if (coach.Id == proposal.CoachId) return coach;
            return null;
        }

        /// <summary>特訓できる選手。得意グループの選手を先に、その中は総合力の高い順。</summary>
        public List<TrainingCandidate> TrainingCandidates(TrainingProposal proposal)
        {
            var list = new List<TrainingCandidate>();
            var coach = TrainingCoach(proposal);
            var club = PlayerClub;
            if (coach == null || club == null || club.Squad == null) return list;
            var group = SkillCatalog.TrainingGroup(coach);
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player == null || player.TrainingDays > 0 || !SkillCatalog.HasHiddenLatent(player)) continue;
                list.Add(new TrainingCandidate
                {
                    Player = player,
                    Days = SkillCatalog.TrainingDays(coach, player),
                    Favorite = PositionUtility.GroupOf(player.PreferredPosition) == group
                });
            }

            list.Sort((a, b) =>
            {
                if (a.Favorite != b.Favorite) return a.Favorite ? -1 : 1;
                return b.Player.Overall.CompareTo(a.Player.Overall);
            });
            return list;
        }

        /// <summary>選んだ選手の特訓を始める。</summary>
        public bool AcceptTraining(Player player)
        {
            var proposal = CurrentTrainingProposal;
            var coach = TrainingCoach(proposal);
            if (coach == null || player == null || player.TrainingDays > 0 || !SkillCatalog.HasHiddenLatent(player)) return false;
            player.TrainingDays = SkillCatalog.TrainingDays(coach, player);
            player.TrainingCoachId = coach.Id;
            _trainingProposal = null;
            NotifyChanged();
            return true;
        }

        public void DeclineTraining()
        {
            _trainingProposal = null;
            NotifyChanged();
        }

        /// <summary>シミュレーターとフルオート用。候補の先頭（得意グループで総合力の高い選手）で特訓を始める。</summary>
        public bool AutoAcceptTraining()
        {
            var proposal = CurrentTrainingProposal;
            if (proposal == null) return false;
            var candidates = TrainingCandidates(proposal);
            if (candidates.Count == 0) return false;
            return AcceptTraining(candidates[0].Player);
        }

        /// <summary>潜在スキルが目覚めて、まだ画面で見せていない選手。</summary>
        public Player PendingAwakening
        {
            get
            {
                while (_awakened.Count > 0)
                {
                    var player = FindClubPlayer(PlayerClub, _awakened[0]);
                    if (player != null) return player;
                    _awakened.RemoveAt(0);
                }

                return null;
            }
        }

        public void DismissAwakening()
        {
            if (_awakened.Count > 0) _awakened.RemoveAt(0);
        }

        static Player FindClubPlayer(Club club, string id)
        {
            if (club == null || club.Squad == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < club.Squad.Count; i++)
                if (club.Squad[i] != null && club.Squad[i].Id == id) return club.Squad[i];
            return null;
        }

        /// <summary>デバッグ用。いますぐ提案を出す。</summary>
        public bool DebugCreateTrainingProposal()
        {
            _trainingProposal = null;
            var coach = PickTrainingCoach(PlayerClub, true);
            if (coach == null) return false;
            _trainingProposal = new TrainingProposal { CoachId = coach.Id, ShownTicks = Time.CurrentDate.Date.Ticks };
            _trainingCheckedTicks = 0;
            return CurrentTrainingProposal != null;
        }

        /// <summary>デバッグ用。潜在スキルが隠れている選手を 1 人、すぐ目覚めさせる。</summary>
        public bool DebugAwakenOne()
        {
            var club = PlayerClub;
            if (club == null || club.Squad == null) return false;
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (!SkillCatalog.HasHiddenLatent(player)) continue;
                player.TrainingDays = 1;
                TickTraining(player, true);
                return true;
            }

            return false;
        }

        /// <summary>AdvanceDay の月初めに呼ぶ。自クラブには提案を出し、他クラブは自動で特訓を始める。</summary>
        void MonthlySkillTraining()
        {
            var today = Time.CurrentDate.Date;
            for (int c = 0; c < Clubs.Count; c++)
            {
                var club = Clubs[c];
                if (club == null) continue;
                if (club.IsPlayerOwned)
                {
                    if (_trainingProposal != null) continue;
                    var coach = PickTrainingCoach(club, false);
                    if (coach != null)
                    {
                        _trainingProposal = new TrainingProposal { CoachId = coach.Id };
                        _trainingCheckedTicks = 0;
                    }
                    continue;
                }

                StartRivalTraining(club, today);
            }
        }

        /// <summary>空いているコーチから、レベルの重みで 1 人。候補の選手がいなければ null。</summary>
        StaffMember PickTrainingCoach(Club club, bool debug)
        {
            if (club == null || club.Squad == null) return null;
            bool anyHidden = false;
            for (int i = 0; i < club.Squad.Count && !anyHidden; i++)
            {
                var player = club.Squad[i];
                anyHidden = player != null && player.TrainingDays <= 0 && SkillCatalog.HasHiddenLatent(player);
            }

            if (!anyHidden) return null;
            var free = new List<StaffMember>();
            double total = 0d;
            foreach (var coach in Coaches(club))
            {
                if (CoachBusy(club, coach)) continue;
                free.Add(coach);
                total += Math.Max(1, coach.Level);
            }

            if (free.Count == 0) return null;
            // 乱数の並びを変えないよう、日付とクラブで決める（シミュレーターの結果を崩さない）。
            double roll = (Hash(club.Name + "|" + Time.CurrentDate.Date.Ticks + (debug ? "|debug" : "")) % 10000) / 10000d * total;
            for (int i = 0; i < free.Count; i++)
            {
                roll -= Math.Max(1, free[i].Level);
                if (roll < 0d) return free[i];
            }

            return free[free.Count - 1];
        }

        /// <summary>他クラブ。特訓中の選手がいなければ、潜在スキルが隠れている選手を 1 人選んで始める。</summary>
        void StartRivalTraining(Club club, DateTime today)
        {
            if (club.Squad == null) return;
            var hidden = new List<Player>();
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player == null) continue;
                if (player.TrainingDays > 0) return;
                if (SkillCatalog.HasHiddenLatent(player)) hidden.Add(player);
            }

            if (hidden.Count == 0) return;
            int hash = Hash(club.Name + "|rival|" + today.Ticks);
            var pick = hidden[hash % hidden.Count];
            // 得意グループに当たる割合はコーチ 3 人で 4 グループなのでおよそ半分とみなす。
            bool favorite = (hash / 7) % 2 == 0;
            pick.TrainingDays = favorite ? SkillCatalog.FavoriteTrainingDays : SkillCatalog.OtherTrainingDays;
            pick.TrainingCoachId = null;
        }

        /// <summary>AdvanceDay で 1 日の終わりに呼ぶ。営業日なら特訓を 1 日進め、終わったら潜在スキルを目覚めさせる。</summary>
        void TickSkillTraining(DateTime closing)
        {
            if (IsHoliday(closing)) return;
            for (int c = 0; c < Clubs.Count; c++)
            {
                var club = Clubs[c];
                if (club == null || club.Squad == null) continue;
                for (int i = 0; i < club.Squad.Count; i++)
                    TickTraining(club.Squad[i], club.IsPlayerOwned);
            }

            for (int i = 0; i < _freeAgents.Count; i++)
                TickTraining(_freeAgents[i], false);
        }

        void TickTraining(Player player, bool owned)
        {
            if (player == null || player.TrainingDays <= 0) return;
            player.TrainingDays--;
            if (player.TrainingDays > 0) return;
            player.TrainingCoachId = null;
            if (SkillCatalog.Latent(player) == null || player.LatentRevealed) return;
            player.LatentRevealed = true;
            if (owned && !_awakened.Contains(player.Id)) _awakened.Add(player.Id);
        }

        static bool CoachBusy(Club club, StaffMember coach)
        {
            if (club == null || club.Squad == null || coach == null) return false;
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player != null && player.TrainingDays > 0 && player.TrainingCoachId == coach.Id) return true;
            }

            return false;
        }

        /// <summary>特訓をするスタッフ。ヘッドコーチと 2 人のコーチ。</summary>
        static IEnumerable<StaffMember> Coaches(Club club)
        {
            var team = club != null ? club.Team : null;
            if (team == null) yield break;
            if (team.HeadCoach != null) yield return team.HeadCoach;
            if (team.Coaches == null) yield break;
            for (int i = 0; i < team.Coaches.Length; i++)
                if (team.Coaches[i] != null) yield return team.Coaches[i];
        }

        /// <summary>自クラブで特訓をするコーチ（ヘッドコーチと 2 人のコーチ）。練習場のダイアログ用（版 1.97）。</summary>
        public void CopyTrainingCoaches(List<StaffMember> dest)
        {
            if (dest == null) return;
            dest.Clear();
            foreach (var coach in Coaches(PlayerClub))
                dest.Add(coach);
        }

        /// <summary>コーチが自クラブで特訓している選手。いなければ null。</summary>
        public Player TrainingPlayerOf(StaffMember coach)
        {
            var club = PlayerClub;
            if (coach == null || club == null || club.Squad == null) return null;
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player != null && player.TrainingDays > 0 && player.TrainingCoachId == coach.Id) return player;
            }

            return null;
        }

        /// <summary>
        /// 特訓の全体の日数（進み具合のバー用）。始めた日の日数は保存していないので、今のコーチのレベルで数え直す。
        /// コーチのレベルが上がって残りより短くなったときは、残りの日数にそろえる。
        /// </summary>
        public int TrainingTotalDays(StaffMember coach, Player player)
        {
            if (player == null) return 1;
            return Math.Max(player.TrainingDays, SkillCatalog.TrainingDays(coach, player));
        }

        /// <summary>特訓が終わる予定の日。営業日の終わりに 1 日ずつ減るので、今日から営業日を残りの数だけ数える。</summary>
        public DateTime TrainingFinishDate(Player player)
        {
            var date = Time.CurrentDate.Date;
            if (player == null || player.TrainingDays <= 0) return date;
            int left = player.TrainingDays;
            for (int guard = 0; guard < 3660; guard++)
            {
                if (!IsHoliday(date))
                {
                    left--;
                    if (left <= 0) return date;
                }

                date = date.AddDays(1);
            }

            return date;
        }

        /// <summary>選手を特訓しているコーチ（自クラブのスタッフから探す）。</summary>
        public StaffMember TrainingCoachOf(Player player)
        {
            if (player == null || string.IsNullOrEmpty(player.TrainingCoachId)) return null;
            foreach (var coach in Coaches(PlayerClub))
                if (coach.Id == player.TrainingCoachId) return coach;
            return null;
        }

        void WriteTraining(GameSaveFile file)
        {
            if (file == null) return;
            file.TrainingCoachId = _trainingProposal != null ? _trainingProposal.CoachId : null;
            file.TrainingShownTicks = _trainingProposal != null ? _trainingProposal.ShownTicks : 0;
            file.AwakenedPlayerIds = _awakened.ToArray();
        }

        void ReadTraining(GameSaveFile file)
        {
            _trainingProposal = null;
            _awakened.Clear();
            if (file == null) return;
            if (!string.IsNullOrEmpty(file.TrainingCoachId))
                _trainingProposal = new TrainingProposal { CoachId = file.TrainingCoachId, ShownTicks = file.TrainingShownTicks };
            if (file.AwakenedPlayerIds != null)
                _awakened.AddRange(file.AwakenedPlayerIds);
        }

        static int Hash(string text)
        {
            int hash = 41;
            text = text ?? "";
            for (int i = 0; i < text.Length; i++)
                hash = unchecked(hash * 31 + text[i]);
            return hash & int.MaxValue;
        }
    }
}
