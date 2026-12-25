using System.Collections.Generic;
using SoccerClub.Match;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 試合の 10 回の抽選を、3D のどの場面で見せるかを決める。試合の計算は変えない。
    /// シュートまで行った回（ゴール・セーブ・ポスト・枠外）は必ず見せる。
    /// 途中で奪われた回は 5 回なら 3 回を出さず、残りを短い場面で見せる（2026-12-25 ユーザー決定）。
    /// </summary>
    public static class MatchScenePlan
    {
        /// <summary>奪われた回のうち、出さない割合（5 回なら 3 回）。</summary>
        public const float CutShare = 0.6f;

        /// <summary>回ごとの場面の id。出さない回は空文字。</summary>
        public static string[] Build(IList<DuelEvent> events)
        {
            int count = events != null ? events.Count : 0;
            var plan = new string[count];
            var lost = new List<int>();
            for (int i = 0; i < count; i++)
            {
                plan[i] = SceneFor(events[i]);
                if (events[i] == null || !events[i].Breakthrough) lost.Add(i);
            }
            var shown = PickShown(events, lost);
            foreach (int i in lost)
                if (!shown.Contains(i)) plan[i] = "";
            return plan;
        }

        /// <summary>奪われた回が n 回のとき、見せる数。1 回だけなら見せる。</summary>
        public static int ShownCount(int n)
        {
            if (n <= 0) return 0;
            int cut = (int)(n * CutShare + 0.5f);
            return n - cut < 1 ? 1 : n - cut;
        }

        /// <summary>
        /// 見せる回を選ぶ。奪われた回を順に同じ数ずつに分け、その中でいちばん攻めが続いた回を見せる
        /// （前半や後半だけにかたよらないように）。乱数は使わないので、同じ試合はいつも同じになる。
        /// </summary>
        static HashSet<int> PickShown(IList<DuelEvent> events, List<int> lost)
        {
            var shown = new HashSet<int>();
            int n = ShownCount(lost.Count);
            for (int g = 0; g < n; g++)
            {
                int from = g * lost.Count / n, to = (g + 1) * lost.Count / n;
                int best = lost[from];
                for (int k = from + 1; k < to; k++)
                    if (Steps(events[lost[k]]) > Steps(events[best])) best = lost[k];
                shown.Add(best);
            }
            return shown;
        }

        static int Steps(DuelEvent e)
        {
            return e == null || e.StepAttackerLost == null ? 0 : e.StepAttackerLost.Length;
        }

        static string SceneFor(DuelEvent e)
        {
            if (e == null) return "";
            if (e.Goal) return e.Assister != null && e.Round % 3 == 2 ? "header" : "goal";
            if (e.Saved) return "save";
            if (e.HitPost) return "post";
            if (e.Breakthrough) return "miss";
            int last = Steps(e) - 1;
            bool pass = last >= 0 && e.StepPass != null && last < e.StepPass.Length && e.StepPass[last];
            return pass ? "cut_s" : "tackle_s";
        }
    }
}
