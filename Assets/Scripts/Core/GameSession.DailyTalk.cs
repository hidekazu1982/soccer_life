using System;
using System.Collections.Generic;
using SoccerClub.Competition;
using SoccerClub.Data;
using SoccerClub.Match;

namespace SoccerClub.Core
{
    /// <summary>日常の親密度イベントのきっかけ（版 1.91）。None はきっかけなし（ランダムな2人）。</summary>
    public enum DailyTrigger
    {
        None = 0,
        /// <summary>直近の試合で A のアシストから B がゴール。</summary>
        Assist = 1,
        /// <summary>直近の試合でチームの評価が一番（7.5 以上）だった B を、同じ試合に出た中で一番仲がいい A がたたえる。</summary>
        Rating = 2,
        /// <summary>負けた試合の翌日。その試合で評価が一番低かった B を、一番仲がいい A が励ます。</summary>
        Loss = 3
    }

    /// <summary>
    /// 日常の親密度イベント（版 1.89）。自クラブだけ。週（月〜日）に 1 日（版 2.59 で 2 日から変更）。
    /// メイン画面で話しかけるほう（A）の頭上に「話」のアイコンを出し、タップで立ち絵の会話（DailyTalk.csv）を見せる。
    /// 親密度は日の締め（AdvanceDay）で上がる。タップしなくても上がる（居残り練習と同じ）。高速シミュレーターでも同じ。
    /// 日と 2 人は週・日付から作った乱数で決める（ゲームの乱数の並びを変えず、セーブも要らない）。
    /// 版 1.91：その日に有効なきっかけ（試合のアシスト→ゴール、高評価、負けた翌日）があれば、ランダムの 2 人の代わりにきっかけの 2 人を選ぶ。
    /// きっかけは数日で消える情報なのでセーブしない（ロードすると消える）。
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>1 週間に起きる回数（1 日 1 回まで）。</summary>
        public const int DailyTalksPerWeek = 1;

        /// <summary>きっかけなし（ランダム）の日常イベントで上がる親密度。</summary>
        public const int DailyTalkAffinity = 4;

        /// <summary>日常イベントの 2 人のコンディションの上がり量（版 2.59）。能力は変えない（居残り練習に任せる）。</summary>
        public const int DailyTalkCondition = 5;

        /// <summary>きっかけが有効な日数（起きた日を 0 日目として 3 日目まで）。</summary>
        public const int DailyTriggerDays = 3;

        /// <summary>高評価のきっかけになる評価（チームで一番、かつこの値以上）。</summary>
        public const double DailyRatingThreshold = 7.5d;

        /// <summary>その日の日常イベント。UI の演出用。</summary>
        public sealed class DailyTalkInfo
        {
            public DateTime Date;
            public string PlayerIdA;
            public string PlayerIdB;
            public DailyTrigger Trigger;
            public int Affinity;
            public bool Applied;
        }

        sealed class DailyTriggerNote
        {
            public DailyTrigger Kind;
            public string A;
            public string B;
            /// <summary>この日から有効（負けた翌日は試合の次の日）。</summary>
            public DateTime From;
        }

        DailyTalkInfo _dailyTalk;
        readonly List<DailyTriggerNote> _dailyTriggers = new List<DailyTriggerNote>();
        string _lastDailyPair;

        /// <summary>日常イベントを決めた日（無い日も決めたことを覚えておく）。</summary>
        DateTime _dailyTalkChecked;

        /// <summary>今日の日常イベント。無ければ null。</summary>
        public DailyTalkInfo TodayDailyTalk
        {
            get
            {
                EnsureDailyTalk();
                return _dailyTalk;
            }
        }

        /// <summary>きっかけごとの親密度。アシスト→ゴール +6、高評価・負けた翌日 +5、きっかけなし +4。</summary>
        public static int DailyAffinityFor(DailyTrigger trigger)
        {
            switch (trigger)
            {
                case DailyTrigger.Assist: return 6;
                case DailyTrigger.Rating: return 5;
                case DailyTrigger.Loss: return 5;
                default: return DailyTalkAffinity;
            }
        }

        void EnsureDailyTalk()
        {
            var today = Time.CurrentDate.Date;
            if (_dailyTalkChecked == today) return;
            _dailyTalk = null;
            if (PlayerClub == null || PlayerClub.Squad == null) return;
            _dailyTalkChecked = today;
            ForgetOldTriggers(today);

            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            var week = new Random(DailySeed(monday, 0x7A1C));
            var days = new List<int> { 0, 1, 2, 3, 4, 5, 6 };
            bool hit = false;
            int offset = (int)(today - monday).TotalDays;
            for (int i = 0; i < DailyTalksPerWeek && days.Count > 0; i++)
            {
                int k = week.Next(days.Count);
                if (days[k] == offset) hit = true;
                days.RemoveAt(k);
            }

            if (!hit) return;
            var squad = new List<Player>();
            for (int i = 0; i < PlayerClub.Squad.Count; i++)
            {
                var p = PlayerClub.Squad[i];
                if (p != null && !string.IsNullOrEmpty(p.Id)) squad.Add(p);
            }

            if (squad.Count < 2) return;

            var note = TakeTrigger(today, squad);
            if (note != null)
            {
                _dailyTalk = new DailyTalkInfo
                {
                    Date = today,
                    PlayerIdA = note.A,
                    PlayerIdB = note.B,
                    Trigger = note.Kind,
                    Affinity = DailyAffinityFor(note.Kind)
                };
            }
            else
            {
                squad.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
                var pick = new Random(DailySeed(today, 0x3D57));
                int first = pick.Next(squad.Count);
                int second = pick.Next(squad.Count - 1);
                if (second >= first) second++;
                _dailyTalk = new DailyTalkInfo
                {
                    Date = today,
                    PlayerIdA = squad[first].Id,
                    PlayerIdB = squad[second].Id,
                    Trigger = DailyTrigger.None,
                    Affinity = DailyTalkAffinity
                };
            }

            _lastDailyPair = PairId(_dailyTalk.PlayerIdA, _dailyTalk.PlayerIdB);
        }

        /// <summary>
        /// 今日使えるきっかけを 1 つ取り出す。優先はアシスト→ゴール、高評価、負けた翌日の順。
        /// 2 人とも所属していて、前回の日常イベントと同じ組でないもの。使ったきっかけは消す。
        /// </summary>
        DailyTriggerNote TakeTrigger(DateTime today, List<Player> squad)
        {
            DailyTriggerNote best = null;
            for (int i = 0; i < _dailyTriggers.Count; i++)
            {
                var n = _dailyTriggers[i];
                if (n.From > today || (today - n.From).TotalDays > DailyTriggerDays) continue;
                if (!InList(squad, n.A) || !InList(squad, n.B)) continue;
                if (PairId(n.A, n.B) == _lastDailyPair) continue;
                if (best == null || TriggerRank(n.Kind) < TriggerRank(best.Kind) || (TriggerRank(n.Kind) == TriggerRank(best.Kind) && n.From > best.From))
                    best = n;
            }

            if (best != null) _dailyTriggers.Remove(best);
            return best;
        }

        static int TriggerRank(DailyTrigger kind)
        {
            switch (kind)
            {
                case DailyTrigger.Assist: return 0;
                case DailyTrigger.Rating: return 2;
                case DailyTrigger.Loss: return 3;
                default: return 9;
            }
        }

        void ForgetOldTriggers(DateTime today)
        {
            _dailyTriggers.RemoveAll(n => (today - n.From).TotalDays > DailyTriggerDays);
        }

        /// <summary>
        /// 試合の結果からきっかけを作る（ApplyConsequences から自クラブの試合ごとに呼ぶ）。
        /// アシスト→ゴールは得点ごと、高評価はチームの一番（7.5 以上）、負けたら評価が一番低かった選手。
        /// </summary>
        void NoteDailyTriggers(Fixture fixture)
        {
            var club = PlayerClub;
            if (fixture == null || fixture.Result == null || club == null) return;
            if (fixture.Home != club && fixture.Away != club) return;
            var result = fixture.Result;
            var day = fixture.Date.Date;
            var pairs = new HashSet<string>();

            if (result.Events != null)
            {
                for (int i = 0; i < result.Events.Count; i++)
                {
                    var duel = result.Events[i];
                    if (duel == null || !duel.Goal || duel.AttackClub != club) continue;
                    if (duel.Attacker == null || duel.Assister == null || duel.Attacker == duel.Assister) continue;
                    string pair = PairId(duel.Assister.Id, duel.Attacker.Id);
                    if (!pairs.Add(pair)) continue;
                    AddTrigger(DailyTrigger.Assist, duel.Assister.Id, duel.Attacker.Id, day);
                }
            }

            var appeared = club == result.Home ? result.HomeAppeared : result.AwayAppeared;
            var rows = MatchRatings.ForClub(fixture, club);
            if (rows.Count > 0 && rows[0] != null && rows[0].Player != null && rows[0].Score >= DailyRatingThreshold)
            {
                var star = rows[0].Player;
                var friend = ClosestTeammate(star, appeared);
                if (friend != null && !pairs.Contains(PairId(friend.Id, star.Id)))
                    AddTrigger(DailyTrigger.Rating, friend.Id, star.Id, day);
            }

            if (result.OutcomeFor(club) < 0 && rows.Count > 0)
            {
                var low = rows[rows.Count - 1] != null ? rows[rows.Count - 1].Player : null;
                var friend = low != null ? ClosestTeammate(low, club.Squad) : null;
                if (friend != null)
                    AddTrigger(DailyTrigger.Loss, friend.Id, low.Id, day.AddDays(1));
            }
        }

        void AddTrigger(DailyTrigger kind, string a, string b, DateTime from)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b) return;
            _dailyTriggers.Add(new DailyTriggerNote { Kind = kind, A = a, B = b, From = from.Date });
            // 試合が続いても増えすぎないように、古いものから捨てる。
            while (_dailyTriggers.Count > 12)
                _dailyTriggers.RemoveAt(0);
        }

        /// <summary>pool の中で target と一番親密度が高い人（target 以外）。同じなら id の小さいほう。</summary>
        Player ClosestTeammate(Player target, IList<Player> pool)
        {
            if (target == null || pool == null) return null;
            Player best = null;
            int bestAffinity = -1;
            for (int i = 0; i < pool.Count; i++)
            {
                var p = pool[i];
                if (p == null || p == target || string.IsNullOrEmpty(p.Id) || p.Id == target.Id) continue;
                var rel = _relations.Find(target.Id, p.Id);
                int affinity = rel != null ? rel.Affinity : 0;
                if (affinity > bestAffinity || (affinity == bestAffinity && best != null && string.CompareOrdinal(p.Id, best.Id) < 0))
                {
                    best = p;
                    bestAffinity = affinity;
                }
            }

            return best;
        }

        static bool InList(List<Player> squad, string id)
        {
            for (int i = 0; i < squad.Count; i++)
            {
                if (squad[i].Id == id) return true;
            }

            return false;
        }

        static string PairId(string a, string b)
        {
            return string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;
        }

        static int DailySeed(DateTime date, int salt)
        {
            long ticks = date.Ticks;
            return unchecked((int)(ticks ^ (ticks >> 32)) * 31 + salt) & int.MaxValue;
        }

        /// <summary>AdvanceDay で日を締めるときに呼ぶ。</summary>
        void ApplyDailyTalk()
        {
            EnsureDailyTalk();
            var info = _dailyTalk;
            if (info == null || info.Applied || info.Date != Time.CurrentDate.Date) return;
            info.Applied = true;
            Player a;
            Player b;
            StaffMember unused;
            if (!TryClubPerson(info.PlayerIdA, out a, out unused) || a == null) return;
            if (!TryClubPerson(info.PlayerIdB, out b, out unused) || b == null) return;
            _relations.AddAffinity(a.Id, b.Id, info.Affinity > 0 ? info.Affinity : DailyTalkAffinity, info.Date);
            a.AddCondition(DailyTalkCondition);
            b.AddCondition(DailyTalkCondition);
        }
    }
}
