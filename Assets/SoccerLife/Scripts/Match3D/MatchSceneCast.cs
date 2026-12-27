using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using SoccerLife.Adv;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 試合の回に出た選手を、3D の場面の役に当てる。打った人・パスを出した人・奪った人・キーパーは、その回の本人。
    /// ほかの役には、同じクラブの先発を順に入れる。だから全員が、本人の髪型・髪の色・装飾で出る。
    /// </summary>
    public static class MatchSceneCast
    {
        const int KitAttack = 0, KitDefense = 1, KitKeeper = 2;

        public static MatchPitchStage.ActorLook[] Build(MatchPitchStage stage, string id, MatchResult result, DuelEvent duel, bool homeAttacks)
        {
            var actors = stage.SceneActors(id);
            return actors == null ? null : Build(actors, result, duel, homeAttacks);
        }

        public static MatchPitchStage.ActorLook[] Build(SceneActorInfo[] actors, MatchResult result, DuelEvent duel, bool homeAttacks)
        {
            int n = actors.Length;
            var players = new Player[n];

            // 主役：攻撃の 1 人目と 2 人目、守備の 1 人目、キーパー（場面の並びは export2.py と同じ）
            int firstAttack = Find(actors, KitAttack, 0), secondAttack = Find(actors, KitAttack, firstAttack + 1);
            int keeper = Find(actors, KitKeeper, 0), firstDefense = Find(actors, KitDefense, 0);
            if (duel.Breakthrough)
            {
                // 1 人目＝パスを出した人、2 人目＝打った人
                Put(players, secondAttack, duel.Attacker);
                Put(players, firstAttack, duel.Assister != null ? duel.Assister : PasserOf(duel));
            }
            else
            {
                Put(players, firstAttack, duel.Attacker);
                Put(players, firstDefense, StopperOf(duel));
            }
            Put(players, keeper, duel.Goalkeeper);

            var used = new HashSet<Player>();
            foreach (var p in players) if (p != null) used.Add(p);
            var attackXi = homeAttacks ? result.HomeXi : result.AwayXi;
            var defenseXi = homeAttacks ? result.AwayXi : result.HomeXi;
            var looks = new MatchPitchStage.ActorLook[n];
            for (int i = 0; i < n; i++)
            {
                // 攻撃の役は前の選手から、守備の役は後ろの選手から入れる
                if (players[i] == null)
                    players[i] = Next(actors[i].Kit == KitAttack ? attackXi : defenseXi, actors[i].Kit == KitKeeper, actors[i].Kit == KitAttack, used);
                var p = players[i];
                if (p == null)
                {
                    looks[i].HairStyle = SoccerMotionData.HairIds[actors[i].Hair];
                    looks[i].HairColor = actors[i].HairColor;
                    looks[i].Accessory = "";
                    continue;
                }

                used.Add(p);
                looks[i] = LookOf(p);
            }

            return looks;
        }

        /// <summary>1 人の選手から 3D の見た目（髪型・髪の色・装飾・顔）を作る。</summary>
        public static MatchPitchStage.ActorLook LookOf(Player player)
        {
            bool male = player.Gender == Gender.Male;
            return new MatchPitchStage.ActorLook
            {
                HairStyle = AdvLook.HairStyleFor(player.Name, male),
                HairColor = AdvLook.HairColorIndexFor(player.Name),
                Accessory = AdvAccessory.PickFor(player.Name, male),
                Face = AdvLook.FaceFor(player.Name, male),
            };
        }

        static int Find(SceneActorInfo[] actors, int kit, int from)
        {
            for (int i = from < 0 ? 0 : from; i < actors.Length; i++)
                if (actors[i].Kit == kit) return i;
            return -1;
        }

        static void Put(Player[] players, int slot, Player player)
        {
            if (slot < 0 || player == null || System.Array.IndexOf(players, player) >= 0) return;
            players[slot] = player;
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

        /// <summary>先発から、まだ出ていない人を 1 人。いなければ null（場面の見本の見た目になる）。</summary>
        static Player Next(LineupSlot[] xi, bool keeper, bool fromFront, HashSet<Player> used)
        {
            if (xi == null) return null;
            for (int k = 0; k < xi.Length; k++)
            {
                var slot = xi[fromFront ? xi.Length - 1 - k : k];
                if (slot == null || slot.Player == null || (slot.Slot == Position.GK) != keeper || used.Contains(slot.Player)) continue;
                return slot.Player;
            }
            return null;
        }
    }
}
