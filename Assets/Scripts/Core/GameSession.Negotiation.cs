using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using SoccerClub.Data;
using SoccerClub.Personnel;

namespace SoccerClub.Core
{
    /// <summary>
    /// 交渉の選択肢（版 1.98、Resources/Master/Negotiations.csv）。
    /// 列：id, kind（transfer / signing）, label, effect（確率の増減。点）, cost（none / salary / fee / promise / send / quit）, cost_value（倍率 %）, condition, note。
    /// 移籍（transfer）の effect は「残留」の見込みを上げる点数、補強（signing）は「獲得」の見込みを上げる点数。
    /// </summary>
    public sealed class NegotiationOption
    {
        public string Id;
        public bool Transfer;
        public string Label;
        public int Effect;
        public string Cost;
        public int CostValue;
        public string Condition;
        public string Note;

        /// <summary>選ぶと交渉がそこで終わる（送り出す・打ち切る）。</summary>
        public bool Ends => Cost == "send" || Cost == "quit";
    }

    /// <summary>
    /// 移籍・補強の交渉（版 1.98）と、出場機会の約束。
    /// ・抽選の乱数（Roll）はイベントを作るときに 1 回だけ引いておき、結果は「Roll ＜ 見込み」で交渉の最後に決める
    ///   （選択肢を使わなければ、今までと同じ乱数・同じ結果になる。シミュレーターのバランスを崩さない）。
    /// ・選択肢は 2 回まで。2 回目に 1 回目と同じものは選べない。見込みは 5〜95% に収める（送り出す・打ち切るは除く）。
    /// ・出場機会の約束：約束した選手は、コンディション不良（40 未満）とけが以外ではベンチ以上に入れ、交代でも優先する。
    ///   約束から自クラブの公式戦 10 試合で、出場が（休んだ試合を除いた数の）半分に届かなければ不満のイベントを出し、コンディションを下げる。
    /// </summary>
    public sealed partial class GameSession
    {
        public const int NegotiationRounds = 2;
        public const double NegotiationFloor = 0.05d;
        public const double NegotiationCeiling = 0.95d;
        public const int PromiseMatches = 10;
        public const int PromiseBadCondition = 40;
        public const int PromiseConditionPenalty = 20;

        // Player.PromiseState
        public const int PromiseNone = 0;
        public const int PromiseActive = 1;
        public const int PromiseBroken = 2;

        static List<NegotiationOption> _negotiationOptions;

        static readonly string[][] BuiltInNegotiations =
        {
            new[] { "t_raise", "transfer", "年俸アップを約束", "15", "salary", "10", "", "残留したら年俸 +10%" },
            new[] { "t_promise", "transfer", "出場機会を約束", "10", "promise", "0", "", "守れないと不満が出る" },
            new[] { "t_partner", "transfer", "親友・恋人に説得してもらう", "15", "none", "0", "partner", "親友・恋人・配偶者がいる選手だけ" },
            new[] { "t_send", "transfer", "送り出す", "0", "send", "10", "", "移籍が決まる・移籍金 +10%" },
            new[] { "s_salary", "signing", "年俸を上積み", "15", "salary", "10", "", "年俸 +10%" },
            new[] { "s_fee", "signing", "移籍金を上積み", "15", "fee", "20", "", "移籍金 +20%" },
            new[] { "s_promise", "signing", "出場機会を約束", "5", "promise", "0", "vacancy", "空きのあるポジションなら +10%・守れないと不満が出る" },
            new[] { "s_quit", "signing", "交渉を打ち切る", "0", "quit", "0", "", "獲得しない" }
        };

        static List<NegotiationOption> AllNegotiationOptions()
        {
            if (_negotiationOptions != null) return _negotiationOptions;
            _negotiationOptions = new List<NegotiationOption>();
            var rows = MasterCsv.Rows("Negotiations.csv");
            for (int i = 0; i < rows.Count; i++)
                AddNegotiationRow(rows[i]);
            if (_negotiationOptions.Count == 0)
            {
                for (int i = 0; i < BuiltInNegotiations.Length; i++)
                    AddNegotiationRow(BuiltInNegotiations[i]);
            }

            return _negotiationOptions;
        }

        static void AddNegotiationRow(string[] row)
        {
            if (row == null || row.Length < 5) return;
            string id = (row[0] ?? "").Trim();
            if (id.Length == 0 || id == "id") return;
            string kind = (row[1] ?? "").Trim();
            if (kind != "transfer" && kind != "signing") return;
            int effect;
            int.TryParse((row[3] ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out effect);
            int costValue = 0;
            if (row.Length > 5) int.TryParse((row[5] ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out costValue);
            _negotiationOptions.Add(new NegotiationOption
            {
                Id = id,
                Transfer = kind == "transfer",
                Label = (row[2] ?? "").Trim(),
                Effect = effect,
                Cost = (row[4] ?? "").Trim(),
                CostValue = costValue,
                Condition = row.Length > 6 ? (row[6] ?? "").Trim() : "",
                Note = row.Length > 7 ? (row[7] ?? "").Trim() : ""
            });
        }

        /// <summary>会議室で選択肢を出している最中か（移籍・補強で、まだ交渉を終えていない）。</summary>
        public bool NegotiationOpen
        {
            get
            {
                var story = _story;
                if (story == null || story.Applied || story.NegotiationDone) return false;
                if (story.Kind == ClubStoryKind.Transfer) return !string.IsNullOrEmpty(story.PlayerId) && FindSquad(story.PlayerId) != null;
                return story.Kind == ClubStoryKind.Signing && story.Negotiates && story.Incoming != null;
            }
        }

        /// <summary>今のイベントで出せる選択肢（条件を満たさないものは出さない）。</summary>
        public List<NegotiationOption> NegotiationChoices()
        {
            var list = new List<NegotiationOption>();
            var story = _story;
            if (story == null) return list;
            bool transfer = story.Kind == ClubStoryKind.Transfer;
            var all = AllNegotiationOptions();
            for (int i = 0; i < all.Count; i++)
            {
                var option = all[i];
                if (option.Transfer != transfer) continue;
                if (option.Condition == "partner" && !HasPersuader(story)) continue;
                list.Add(option);
            }

            return list;
        }

        /// <summary>選べるか。選べないときは理由（使った、強化費が足りない）。</summary>
        public bool NegotiationUsable(NegotiationOption option, out string reason)
        {
            reason = "";
            var story = _story;
            if (option == null || story == null || story.NegotiationDone) return false;
            if (story.Chosen.Contains(option.Id))
            {
                reason = "選択済み";
                return false;
            }

            if (story.Kind == ClubStoryKind.Signing && PlayerClub != null && (option.Cost == "salary" || option.Cost == "fee"))
            {
                var fee = story.Fee;
                var salary = story.Salary;
                if (option.Cost == "fee") fee = Scale(fee, option.CostValue);
                else salary = Scale(salary, option.CostValue);
                if (PlayerClub.Reinforcement < fee + salary)
                {
                    reason = "強化費が足りない";
                    return false;
                }
            }

            return true;
        }

        /// <summary>選択肢の効果（点）。出場機会の約束は、補強でポジションに空きがあれば上乗せする。</summary>
        public int NegotiationEffect(NegotiationOption option)
        {
            if (option == null) return 0;
            int effect = option.Effect;
            if (option.Condition == "vacancy" && _story != null && _story.Incoming != null && PlayerClub != null)
            {
                var group = PositionUtility.GroupOf(_story.Incoming.PreferredPosition);
                if (ClubMath.SquadGroupCount(PlayerClub, group) <= ClubMath.TransferGroupFloor(group) + 1)
                    effect += 5;
            }

            return effect;
        }

        /// <summary>選択肢を選ぶ。2 回選んだら、または送り出す・打ち切るなら交渉を終える。</summary>
        public bool ChooseNegotiation(string id)
        {
            var story = _story;
            if (!NegotiationOpen || string.IsNullOrEmpty(id)) return false;
            NegotiationOption option = null;
            var choices = NegotiationChoices();
            for (int i = 0; i < choices.Count; i++)
                if (choices[i].Id == id) option = choices[i];
            string reason;
            if (option == null || !NegotiationUsable(option, out reason)) return false;

            story.Chosen.Add(option.Id);
            story.Round++;
            bool transfer = story.Kind == ClubStoryKind.Transfer;
            double delta = NegotiationEffect(option) / 100d;
            switch (option.Cost)
            {
                case "salary":
                    if (transfer) story.RaisePercent += option.CostValue;
                    else story.Salary = Scale(story.Salary, option.CostValue);
                    break;
                case "fee":
                    story.Fee = Scale(story.Fee, option.CostValue);
                    break;
                case "promise":
                    story.PlayPromise = true;
                    break;
                case "send":
                    story.Fee = Scale(story.Fee, option.CostValue);
                    story.Chance = 1d;
                    story.Forced = true;
                    break;
                case "quit":
                    story.Chance = 0d;
                    story.Forced = true;
                    break;
            }

            if (!story.Forced)
            {
                // 移籍は「移籍の見込み」を持つので、残留を上げる＝見込みを下げる。
                double next = transfer ? story.Chance - delta : story.Chance + delta;
                story.Chance = Math.Max(NegotiationFloor, Math.Min(NegotiationCeiling, next));
            }

            if (option.Ends || story.Round >= NegotiationRounds)
                EndNegotiation();
            else
                Decide(story);
            NotifyChanged();
            return true;
        }

        /// <summary>選択肢を使わずに（または途中で）結果へ進む。</summary>
        public void EndNegotiation()
        {
            var story = _story;
            if (story == null || story.NegotiationDone) return;
            story.NegotiationDone = true;
            Decide(story);
        }

        /// <summary>見込みと乱数から結果を決める。</summary>
        static void Decide(ClubStory story)
        {
            bool hit = story.Roll < story.Chance;
            if (story.Kind == ClubStoryKind.Transfer) story.Leaves = hit;
            else if (story.Kind == ClubStoryKind.Signing) story.Signs = hit;
        }

        static BigInteger Scale(BigInteger value, int percent)
        {
            if (percent == 0) return value;
            return ClubMath.RoundCoins(ClubMath.ToDouble(value) * (100d + percent) / 100d);
        }

        /// <summary>引き留める選手に、同じクラブの親友・恋人・配偶者がいるか。</summary>
        bool HasPersuader(ClubStory story)
        {
            if (story == null || string.IsNullOrEmpty(story.PlayerId) || PlayerClub == null || PlayerClub.Squad == null) return false;
            var rels = _relations.For(story.PlayerId);
            for (int i = 0; i < rels.Count; i++)
            {
                var rel = rels[i];
                if (rel.Stage != RelationStage.BestFriend && rel.Stage != RelationStage.Lover && rel.Stage != RelationStage.Married) continue;
                if (FindSquad(rel.Other(story.PlayerId)) != null) return true;
            }

            return false;
        }

        // ---- 出場機会の約束

        /// <summary>約束を始める（残留した選手・加入した選手）。</summary>
        static void StartPromise(Player player)
        {
            if (player == null) return;
            player.PromiseState = PromiseActive;
            player.PromiseMatches = 0;
            player.PromisePlayed = 0;
            player.PromiseExcused = 0;
        }

        /// <summary>自クラブの試合のあと。約束中の選手の出場を数え、10 試合たったら守れたかを決める。</summary>
        void TrackPromises(Club club, List<Player> appeared)
        {
            if (club == null || club != PlayerClub || club.Squad == null) return;
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player == null || player.PromiseState != PromiseActive) continue;
                player.PromiseMatches++;
                if (appeared != null && appeared.Contains(player)) player.PromisePlayed++;
                else if (player.InjuryDays > 0 || player.Condition < PromiseBadCondition) player.PromiseExcused++;
                if (player.PromiseMatches < PromiseMatches) continue;
                int counted = Math.Max(0, player.PromiseMatches - player.PromiseExcused);
                int needed = (counted + 1) / 2;
                player.PromiseState = player.PromisePlayed >= needed ? PromiseNone : PromiseBroken;
            }
        }

        /// <summary>約束を守れなかった選手がいれば、GM が会議室で知らせる（朝のイベント）。コンディションを下げる。</summary>
        bool TryOpenPromiseComplaint()
        {
            var club = PlayerClub;
            if (club == null || club.Squad == null) return false;
            for (int i = 0; i < club.Squad.Count; i++)
            {
                var player = club.Squad[i];
                if (player == null || player.PromiseState != PromiseBroken) continue;
                player.PromiseState = PromiseNone;
                player.AddCondition(-PromiseConditionPenalty);
                var story = new ClubStory
                {
                    Kind = ClubStoryKind.PromiseBroken,
                    PlayerId = player.Id
                };
                story.Titles[0] = "不満";
                story.Pages[0] = (player.Name ?? "選手") + "が、出場機会の約束が守られていないと不満を漏らしています。\nコンディションが "
                    + PromiseConditionPenalty.ToString(CultureInfo.InvariantCulture) + " 下がりました。";
                ShowStoryStep(story);
                _story = story;
                return true;
            }

            return false;
        }
    }
}
