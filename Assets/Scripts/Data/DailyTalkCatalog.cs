using System;
using System.Collections.Generic;
using SoccerClub.Core;

namespace SoccerClub.Data
{
    /// <summary>
    /// 日常の親密度イベントの台詞（版 1.89）。Resources/Master/DailyTalk.csv を読む。
    /// 列: stage（any / stranger / friend / best_friend / partner）, condition（RelationEventCatalog.Matches と同じ）, weight, line_a, line_b, result, background。
    /// background は Resources からの背景のパス（例 Daily/bg_daily_lunch、拡張子なし）。空欄ならメイン画面の上で話す（版 1.90）。
    /// trigger はきっかけ（none / assist / rating / loss、版 1.91）。きっかけのある日はその行から選び、無ければ none の行を使う。
    /// 2 人の今の関係と条件が合う行から weight の重みで 1 つ選び、無ければ condition=fallback の行を使う。
    /// </summary>
    public static class DailyTalkCatalog
    {
        sealed class Entry
        {
            public string Stage;
            public string Condition;
            public int Weight;
            public string LineA;
            public string LineB;
            public string Result;
            public string Background;
            public DailyTrigger Trigger;
        }

        static readonly List<Entry> _entries = new List<Entry>();
        static bool _loaded;

        /// <summary>a が話しかけ、b が答える。stage は 2 人の今の関係。</summary>
        public static bool TryPick(RelationStage stage, Player a, Player b, Func<int, int> random, out string lineA, out string lineB, out string result)
        {
            string background;
            return TryPick(stage, a, b, random, out lineA, out lineB, out result, out background);
        }

        /// <summary>background は Resources からの背景のパス。空なら背景なし。</summary>
        public static bool TryPick(RelationStage stage, Player a, Player b, Func<int, int> random, out string lineA, out string lineB, out string result, out string background)
        {
            return TryPick(stage, DailyTrigger.None, a, b, random, out lineA, out lineB, out result, out background);
        }

        /// <summary>trigger のある行から選ぶ。合う行が無ければ、きっかけなしの行から選ぶ。</summary>
        public static bool TryPick(RelationStage stage, DailyTrigger trigger, Player a, Player b, Func<int, int> random, out string lineA, out string lineB, out string result, out string background)
        {
            Ensure();
            lineA = null;
            lineB = null;
            result = null;
            background = null;
            if (a == null || b == null) return false;
            Entry picked = null;
            if (trigger != DailyTrigger.None)
                picked = Pick(stage, trigger, a, b, false, random) ?? Pick(stage, trigger, a, b, true, random);
            if (picked == null)
                picked = Pick(stage, DailyTrigger.None, a, b, false, random) ?? Pick(stage, DailyTrigger.None, a, b, true, random);
            if (picked == null) return false;

            var tokens = RelationEventCatalog.Tokens(a, b);
            lineA = RelationEventCatalog.Fill(picked.LineA, tokens);
            lineB = RelationEventCatalog.Fill(picked.LineB, tokens);
            background = picked.Background;
            result = RelationEventCatalog.Fill(string.IsNullOrEmpty(picked.Result) ? "{nameA}と{nameB}の距離が、少し縮まった。" : picked.Result, tokens);
            return true;
        }

        static Entry Pick(RelationStage stage, DailyTrigger trigger, Player a, Player b, bool fallback, Func<int, int> random)
        {
            int total = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Trigger == trigger && Usable(_entries[i], stage, a, b, fallback)) total += _entries[i].Weight;
            }

            if (total <= 0) return null;
            int roll = random != null ? random(total) : 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Trigger != trigger || !Usable(e, stage, a, b, fallback)) continue;
                roll -= e.Weight;
                if (roll < 0) return e;
            }

            return null;
        }

        static bool Usable(Entry e, RelationStage stage, Player a, Player b, bool fallback)
        {
            if (!StageMatches(e.Stage, stage)) return false;
            bool isFallback = e.Condition == RelationEventCatalog.FallbackCondition;
            if (isFallback != fallback) return false;
            return fallback || RelationEventCatalog.Matches(e.Condition, a, b);
        }

        static bool StageMatches(string text, RelationStage stage)
        {
            switch (text)
            {
                case "":
                case "any": return true;
                case "stranger": return stage == RelationStage.None;
                case "friend": return stage == RelationStage.Friend;
                case "best_friend": return stage == RelationStage.BestFriend;
                case "partner": return stage == RelationStage.Lover || stage == RelationStage.Married;
                default: return false;
            }
        }

        static DailyTrigger ParseTrigger(string text)
        {
            switch ((text ?? "").Trim().ToLowerInvariant())
            {
                case "assist": return DailyTrigger.Assist;
                case "rating": return DailyTrigger.Rating;
                case "loss": return DailyTrigger.Loss;
                default: return DailyTrigger.None;
            }
        }

        public static void Reload()
        {
            _loaded = false;
            Ensure();
        }

        static void Ensure()
        {
            if (_loaded) return;
            _loaded = true;
            _entries.Clear();
            var rows = MasterCsv.Rows("DailyTalk.csv");
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null || row.Length < 5) continue;
                string stage = (row[0] ?? "").Trim();
                if (stage == "stage") continue;
                string condition = (row[1] ?? "").Trim();
                if (condition.Length == 0) condition = "any";
                int weight;
                if (!int.TryParse((row[2] ?? "").Trim(), out weight)) weight = 1;
                if (weight <= 0) continue;
                string lineA = (row[3] ?? "").Trim();
                string lineB = (row[4] ?? "").Trim();
                if (lineA.Length == 0 || lineB.Length == 0) continue;
                _entries.Add(new Entry
                {
                    Stage = stage,
                    Condition = condition,
                    Weight = weight,
                    LineA = lineA,
                    LineB = lineB,
                    Result = row.Length > 5 ? (row[5] ?? "").Trim() : "",
                    Background = row.Length > 6 ? (row[6] ?? "").Trim() : "",
                    Trigger = ParseTrigger(row.Length > 7 ? row[7] : null)
                });
            }

            // CSV が無くても止まらないよう、組み込みの1行を足す。
            bool hasFallback = false;
            for (int i = 0; i < _entries.Count; i++)
            {
                if ((_entries[i].Stage == "any" || _entries[i].Stage == "") && _entries[i].Condition == RelationEventCatalog.FallbackCondition) hasFallback = true;
            }

            if (!hasFallback)
            {
                _entries.Add(new Entry
                {
                    Stage = "any",
                    Condition = RelationEventCatalog.FallbackCondition,
                    Weight = 1,
                    LineA = "{nameB}、ちょっと話さない？",
                    LineB = "いいよ。どうしたの？",
                    Result = ""
                });
            }
        }
    }
}
