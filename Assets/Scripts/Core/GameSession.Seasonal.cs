using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Data;
using SoccerClub.Personnel;

namespace SoccerClub.Core
{
    /// <summary>
    /// 季節のイベント（版 1.88 から親密度イベント）。Seasons.csv の日付の朝に、自クラブの選手から主役の1組を選び、
    /// 季節の背景で2人が話す。開いたときに2人の親密度を affinity だけ足す（段階は変えない。条件を満たせば関係イベントの候補になる）。
    /// 主役の選び方は季節の theme で変わる：
    ///   love   … 異性・2人とも18歳以上で、友達（2人とも恋人・配偶者なし）→恋人60、恋人→夫婦90 の手前の組
    ///   friend … まだ友達でない組（→30）、同性の友達（→親友60）の手前の組
    ///   team   … まだ友達でない組（→30）の手前の組
    /// 手前の組のうち、親密度がいちばん高い組（同じならランダム）。いなければ今ある関係（恋人・夫婦や友達・親友）から、
    /// それも無ければ所属選手の中からランダムな2人。
    /// 乱数は年と季節から作る（ゲームの乱数の並びを変えない）。WindowKey は「季節の id|会話の番号|B の id」、PlayerId は A。
    /// 結果の文は Pages[1] に入れる（MeetingRoomView が会話のあとに出す）。
    /// </summary>
    public sealed partial class GameSession
    {
        bool TryOpenSeasonal(DateTime today)
        {
            var season = SeasonalCatalog.On(today);
            if (season == null || PlayerClub == null || PlayerClub.Squad == null) return false;
            string key = today.Year.ToString(CultureInfo.InvariantCulture) + ":" + season.Id;
            if (_seasonalKey == key) return false;
            _seasonalKey = key;
            return OpenSeasonal(season, today);
        }

        /// <summary>
        /// デバッグ用。日付と「その年にもう開いたか」を無視して、指定した季節のイベントを今すぐ開く（親密度も通常どおり上がる）。
        /// </summary>
        public bool DebugOpenSeasonal(string seasonId)
        {
            if (_story != null || GameOver || PlayerClub == null || PlayerClub.Squad == null) return false;
            var season = SeasonalCatalog.Find(seasonId);
            return season != null && OpenSeasonal(season, Time.CurrentDate.Date);
        }

        bool OpenSeasonal(SeasonalCatalog.Season season, DateTime today)
        {
            var squad = new List<Player>();
            for (int i = 0; i < PlayerClub.Squad.Count; i++)
            {
                var p = PlayerClub.Squad[i];
                if (p != null && !string.IsNullOrEmpty(p.Id)) squad.Add(p);
            }

            if (squad.Count < 2) return false;
            squad.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));

            int seed = today.Year * 397;
            for (int i = 0; i < season.Id.Length; i++)
                seed = unchecked(seed * 31 + season.Id[i]);
            var random = new Random(seed & int.MaxValue);

            int target;
            var cast = ChooseSeasonCast(season.Theme, squad, random, out target);
            if (cast.A == null || cast.B == null) return false;
            var script = SeasonalCatalog.ChooseScript(season, cast, random);
            if (script == null) return false;

            // 左右はランダムに入れ替える（会話の A が毎回同じ側の人にならないように）。
            if (random.Next(2) == 0)
            {
                var swap = cast.A;
                cast.A = cast.B;
                cast.B = swap;
            }

            _relations.AddAffinity(cast.A.Id, cast.B.Id, season.Affinity, today);
            var rel = _relations.Find(cast.A.Id, cast.B.Id);
            bool ready = target > 0 && rel != null && rel.Affinity >= target;

            var story = new ClubStory
            {
                Kind = ClubStoryKind.Seasonal,
                PlayerId = cast.A.Id,
                WindowKey = season.Id + "|" + script.Index.ToString(CultureInfo.InvariantCulture) + "|" + cast.B.Id
            };
            story.Titles[0] = string.IsNullOrEmpty(season.Title) ? "季節のイベント" : season.Title;
            story.Pages[0] = story.Titles[0];
            story.Pages[1] = SeasonalResult(season, cast, ready);
            ShowStoryStep(story);
            _story = story;
            return true;
        }

        static string SeasonalResult(SeasonalCatalog.Season season, SeasonalCatalog.Cast cast, bool ready)
        {
            string a = cast.A.Name ?? "";
            string b = cast.B.Name ?? "";
            string text;
            if (season.Theme == SeasonalCatalog.ThemeLove)
                text = a + "と" + b + "の距離が、少し縮まった気がする。";
            else if (cast.Stage == RelationStage.None)
                text = a + "と" + b + "が、打ち解けてきたようだ。";
            else
                text = a + "と" + b + "の仲が深まった。";
            text += "（親密度 +" + season.Affinity.ToString(CultureInfo.InvariantCulture) + "）";
            if (ready) text += "\n二人の関係が、動き出しそう……！";
            return text;
        }

        /// <summary>
        /// 主役の1組を選ぶ。target は次の段階に必要な親密度（「手前の組」から選べなかったときは 0）。
        /// Cast.Stage には今の段階を入れる（会話の選び方に使う）。
        /// </summary>
        SeasonalCatalog.Cast ChooseSeasonCast(string theme, List<Player> squad, Random random, out int target)
        {
            target = 0;
            var partnered = new HashSet<string>();
            var rels = _relations.All;
            for (int i = 0; i < rels.Count; i++)
            {
                if (!RelationshipService.IsPartner(rels[i].Stage)) continue;
                partnered.Add(rels[i].PlayerIdA);
                partnered.Add(rels[i].PlayerIdB);
            }

            var best = new List<SeasonalCatalog.Cast>();
            var bestTargets = new List<int>();
            int bestAffinity = -1;
            var existing = new List<SeasonalCatalog.Cast>();
            for (int i = 0; i < squad.Count; i++)
            {
                for (int j = i + 1; j < squad.Count; j++)
                {
                    var a = squad[i];
                    var b = squad[j];
                    var rel = _relations.Find(a.Id, b.Id);
                    var stage = rel != null ? rel.Stage : RelationStage.None;
                    int affinity = rel != null ? rel.Affinity : 0;
                    var cast = new SeasonalCatalog.Cast { A = a, B = b, Stage = stage };
                    if (stage != RelationStage.None && FitsThemeLoosely(theme, a, b, stage)) existing.Add(cast);

                    int next = SeasonTarget(theme, a, b, stage, partnered);
                    if (next <= 0 || affinity >= next) continue;
                    if (affinity > bestAffinity)
                    {
                        bestAffinity = affinity;
                        best.Clear();
                        bestTargets.Clear();
                    }

                    if (affinity == bestAffinity)
                    {
                        best.Add(cast);
                        bestTargets.Add(next);
                    }
                }
            }

            if (best.Count > 0)
            {
                int pick = random.Next(best.Count);
                target = bestTargets[pick];
                return best[pick];
            }

            if (existing.Count > 0)
                return existing[random.Next(existing.Count)];

            int x = random.Next(squad.Count);
            int y = random.Next(squad.Count - 1);
            if (y >= x) y++;
            var ra = _relations.Find(squad[x].Id, squad[y].Id);
            return new SeasonalCatalog.Cast { A = squad[x], B = squad[y], Stage = ra != null ? ra.Stage : RelationStage.None };
        }

        /// <summary>そのテーマで「次の段階の手前」として選べる組なら、次の段階に必要な親密度。選べなければ 0。</summary>
        static int SeasonTarget(string theme, Player a, Player b, RelationStage stage, HashSet<string> partnered)
        {
            if (theme == SeasonalCatalog.ThemeLove)
            {
                if (a.Gender == b.Gender || a.Age < RelationshipService.AdultAge || b.Age < RelationshipService.AdultAge) return 0;
                if (stage == RelationStage.Friend)
                    return partnered.Contains(a.Id) || partnered.Contains(b.Id) ? 0 : RelationshipService.LoverThreshold;
                return stage == RelationStage.Lover ? RelationshipService.MarriageThreshold : 0;
            }

            if (stage == RelationStage.None) return RelationshipService.FriendThreshold;
            if (theme == SeasonalCatalog.ThemeFriend && stage == RelationStage.Friend && a.Gender == b.Gender)
                return RelationshipService.BestFriendThreshold;
            return 0;
        }

        /// <summary>手前の組がいないときに選ぶ、今ある関係。love は恋人・夫婦、それ以外は友達・親友。</summary>
        static bool FitsThemeLoosely(string theme, Player a, Player b, RelationStage stage)
        {
            if (theme == SeasonalCatalog.ThemeLove) return RelationshipService.IsPartner(stage);
            return stage == RelationStage.Friend || stage == RelationStage.BestFriend;
        }
    }
}
