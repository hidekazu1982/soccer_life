using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using SoccerLife.Adv;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 試合の回に出た選手を、3D の場面の役に当てる。打った人・パスを出した人・奪った人・キーパーは本人の髪型と髪の色と装飾にし、
    /// ほかの役は、同じクラブの先発から髪型の合う人を探して入れる。作っておいた体の数（髪型ごと）を超えないようにする。
    /// </summary>
    public static class MatchSceneCast
    {
        const int KitAttack = 0, KitDefense = 1, KitKeeper = 2;

        public static MatchPitchStage.ActorLook[] Build(MatchPitchStage stage, string id, MatchResult result, DuelEvent duel, bool homeAttacks)
        {
            var actors = stage.SceneActors(id);
            if (actors == null) return null;
            var capacity = new int[SoccerMotionData.HairIds.Length];
            for (int i = 0; i < capacity.Length; i++) capacity[i] = stage.HairCapacity(i);
            return Build(actors, capacity, result, duel, homeAttacks);
        }

        public static MatchPitchStage.ActorLook[] Build(SceneActorInfo[] actors, int[] capacity, MatchResult result, DuelEvent duel, bool homeAttacks)
        {
            int n = actors.Length;
            var hair = new int[n];
            var players = new Player[n];
            for (int i = 0; i < n; i++) hair[i] = actors[i].Hair;

            // 主役：攻撃の 1 人目と 2 人目、守備の 1 人目、キーパー（場面の並びは export2.py と同じ）
            int firstAttack = Find(actors, KitAttack, 0), secondAttack = Find(actors, KitAttack, firstAttack + 1);
            int keeper = Find(actors, KitKeeper, 0), firstDefense = Find(actors, KitDefense, 0);
            var heroes = new List<int>();
            if (duel.Breakthrough)
            {
                // 1 人目＝パスを出した人、2 人目＝打った人
                Put(players, heroes, secondAttack, duel.Attacker);
                Put(players, heroes, firstAttack, duel.Assister != null ? duel.Assister : PasserOf(duel));
                Put(players, heroes, keeper, duel.Goalkeeper);
            }
            else
            {
                Put(players, heroes, firstAttack, duel.Attacker);
                Put(players, heroes, firstDefense, StopperOf(duel));
            }

            foreach (int i in heroes)
            {
                int want = System.Array.IndexOf(SoccerMotionData.HairIds, AdvLook.HairStyleFor(players[i].Name, players[i].Gender == Gender.Male));
                if (want < 0 || hair[i] == want) continue;
                // 主役でない人が、その髪型を持っていれば取りかえる。いなければ、余っている体を使う
                int other = -1;
                for (int k = 0; k < n && other < 0; k++)
                    if (hair[k] == want && !heroes.Contains(k)) other = k;
                if (other >= 0) hair[other] = hair[i];
                else if (Count(hair, want) >= capacity[want]) continue;
                hair[i] = want;
            }

            var used = new HashSet<Player>();
            foreach (int i in heroes) used.Add(players[i]);
            var attackXi = homeAttacks ? result.HomeXi : result.AwayXi;
            var defenseXi = homeAttacks ? result.AwayXi : result.HomeXi;
            var looks = new MatchPitchStage.ActorLook[n];
            for (int i = 0; i < n; i++)
            {
                if (players[i] == null && actors[i].Kit != KitKeeper)
                    players[i] = Fitting(actors[i].Kit == KitAttack ? attackXi : defenseXi, SoccerMotionData.HairIds[hair[i]], used);
                looks[i].Hair = hair[i];
                var p = players[i];
                if (p == null)
                {
                    looks[i].HairColor = actors[i].HairColor;
                    looks[i].Accessory = "";
                    continue;
                }

                used.Add(p);
                looks[i].HairColor = AdvLook.HairColorIndexFor(p.Name);
                looks[i].Accessory = AdvAccessory.PickFor(p.Name, p.Gender == Gender.Male);
            }

            return looks;
        }

        static int Find(SceneActorInfo[] actors, int kit, int from)
        {
            for (int i = from < 0 ? 0 : from; i < actors.Length; i++)
                if (actors[i].Kit == kit) return i;
            return -1;
        }

        static void Put(Player[] players, List<int> heroes, int slot, Player player)
        {
            if (slot < 0 || player == null || System.Array.IndexOf(players, player) >= 0) return;
            players[slot] = player;
            heroes.Add(slot);
        }

        static int Count(int[] values, int value)
        {
            int n = 0;
            foreach (int v in values) if (v == value) n++;
            return n;
        }

        /// <summary>最後にボールを持った人の、1 つ前に持っていた人。</summary>
        static Player PasserOf(DuelEvent duel)
        {
            if (duel.StepHolder == null || duel.Attackers == null) return null;
            for (int s = duel.StepHolder.Length - 1; s >= 0; s--)
            {
                int h = duel.StepHolder[s];
                if (h >= 0 && h < duel.Attackers.Length && duel.Attackers[h] != duel.Attacker) return duel.Attackers[h];
            }
            foreach (var a in duel.Attackers) if (a != null && a != duel.Attacker) return a;
            return null;
        }

        /// <summary>ボールを奪った人：まだ抜かれていない最初の守備の人（試合画面の勝負テロップと同じ）。</summary>
        static Player StopperOf(DuelEvent duel)
        {
            if (duel.DefenseLine == null) return null;
            int last = duel.StepAttackerLost != null ? duel.StepAttackerLost.Length - 1 : 0;
            for (int i = 0; i < duel.DefenseLine.Length; i++)
            {
                bool beaten = false;
                for (int s = 0; s < last; s++)
                    if (!duel.StepAttackerLost[s] && s < duel.StepIndex.Length && duel.StepIndex[s] == i) beaten = true;
                if (!beaten) return duel.DefenseLine[i];
            }
            return null;
        }

        /// <summary>先発から、髪型が合う人を探す。いなければ null（場面の見本の見た目になる）。</summary>
        static Player Fitting(LineupSlot[] xi, string hairStyle, HashSet<Player> used)
        {
            if (xi == null) return null;
            foreach (var slot in xi)
            {
                if (slot == null || slot.Player == null || slot.Slot == Position.GK || used.Contains(slot.Player)) continue;
                if (AdvLook.HairStyleFor(slot.Player.Name, slot.Player.Gender == Gender.Male) == hairStyle) return slot.Player;
            }
            return null;
        }
    }
}
