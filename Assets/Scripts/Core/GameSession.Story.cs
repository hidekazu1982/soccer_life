using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Data;
using SoccerClub.Personnel;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// 続きものの劇の「注目の組」（T-079）。
    /// 同じ 2 人の関係が少しずつ進むように、恋の組（友達→恋人→夫婦）と友情の組（同性の友達→親友）を覚えておく。
    /// 乱数は使わず、選手の id・親密度・相性から決める。
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>恋の組（友達→恋人→夫婦）の最大数。あとで増やせるように定数にする。</summary>
        public const int MaxLoveStories = 1;

        /// <summary>友情の組（同性の友達→親友）の最大数。あとで増やせるように定数にする。</summary>
        public const int MaxFriendshipStories = 1;

        /// <summary>1 話目が見られるようになるまでの日数（選ばれた日から）。</summary>
        public const int StoryFirstEpisodeDays = 3;

        /// <summary>恋人・親友への章で、前の話から次の話までの日数。</summary>
        public const int StoryIntervalDays = 21;

        /// <summary>夫婦への章で、前の話から次の話までの日数。</summary>
        public const int StoryMarriedIntervalDays = 60;

        /// <summary>途中の話を見たときに上がる親密度。</summary>
        public const int StoryEpisodeAffinityGain = 6;

        const string TheaterScriptsResourcePath = "Theater/TheaterScripts";
        const double StoryGainWeight = 5.0d;

        /// <summary>注目の組 1 つ。</summary>
        public sealed class FeaturedStory
        {
            public string PlayerIdA;
            public string PlayerIdB;
            public RelationStage Target;
            public string StoryId;
            public int NextEpisode;

            /// <summary>最後に見た日。1 話目を見る前は、この組が選ばれた日。</summary>
            public DateTime LastViewedDate;

            /// <summary>見た話の思い出（TheaterScripts.csv の memory_add）。</summary>
            public readonly List<string> Memories = new List<string>();

            public bool Involves(string playerId)
            {
                return !string.IsNullOrEmpty(playerId) && (PlayerIdA == playerId || PlayerIdB == playerId);
            }

            public bool IsPair(string a, string b)
            {
                return (PlayerIdA == a && PlayerIdB == b) || (PlayerIdA == b && PlayerIdB == a);
            }

            public bool IsLoveTrack => Target == RelationStage.Lover || Target == RelationStage.Married;
        }

        sealed class StoryEpisodeDef
        {
            public int Episode;
            public string ScriptId;
            public string MemoryAdd;
        }

        sealed class StoryCatalogEntry
        {
            public string StoryId;
            public RelationStage Target;
            public readonly List<StoryEpisodeDef> Episodes = new List<StoryEpisodeDef>();
        }

        sealed class StoryCatalog
        {
            public readonly Dictionary<string, StoryCatalogEntry> ById = new Dictionary<string, StoryCatalogEntry>();
            public readonly Dictionary<RelationStage, List<StoryCatalogEntry>> ByTarget = new Dictionary<RelationStage, List<StoryCatalogEntry>>();
        }

        static StoryCatalog _storyCatalog;
        readonly List<FeaturedStory> _stories = new List<FeaturedStory>();

        /// <summary>現在の注目の組。</summary>
        public IReadOnlyList<FeaturedStory> FeaturedStories => _stories;

        /// <summary>指定した目標（親友・恋人・夫婦）の続きものの物語が 1 本以上あるか。</summary>
        public static bool HasStory(RelationStage target)
        {
            if (target != RelationStage.BestFriend && target != RelationStage.Lover && target != RelationStage.Married)
                return false;
            var catalog = GetStoryCatalog();
            return catalog.ByTarget.TryGetValue(target, out var list) && list.Count > 0;
        }

        /// <summary>CSV を読み直す（テストや CSV 更新時用）。</summary>
        public static void ReloadStoryCatalog()
        {
            _storyCatalog = null;
        }

        static StoryCatalog GetStoryCatalog()
        {
            if (_storyCatalog != null) return _storyCatalog;
            _storyCatalog = LoadStoryCatalog();
            return _storyCatalog;
        }

        static StoryCatalog LoadStoryCatalog()
        {
            var catalog = new StoryCatalog();
            var asset = Resources.Load<TextAsset>(TheaterScriptsResourcePath);
            if (asset == null || string.IsNullOrEmpty(asset.text)) return catalog;

            string text = asset.text;
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            var rows = MasterCsv.Parse(text);
            var episodeMap = new Dictionary<(string, int), StoryEpisodeDef>();

            for (int i = 1; i < rows.Count; i++)
            {
                var cols = rows[i];
                if (cols == null || cols.Length < 14) continue;
                string kind = cols[1].Trim();
                if (kind != "relation") continue;

                string storyId = cols[12].Trim();
                if (string.IsNullOrEmpty(storyId)) continue;

                if (!int.TryParse(cols[13].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int ep) || ep <= 0)
                    continue;

                var target = TargetFromTrigger(cols[2].Trim());
                if (target == RelationStage.None) continue;

                string scriptId = cols[0].Trim();
                if (string.IsNullOrEmpty(scriptId)) continue;

                string memoryAdd = cols.Length > 14 ? cols[14].Trim() : "";

                if (!catalog.ById.TryGetValue(storyId, out var entry))
                {
                    entry = new StoryCatalogEntry { StoryId = storyId, Target = target };
                    catalog.ById[storyId] = entry;
                    if (!catalog.ByTarget.TryGetValue(target, out var list))
                    {
                        list = new List<StoryCatalogEntry>();
                        catalog.ByTarget[target] = list;
                    }
                    list.Add(entry);
                }

                var key = (storyId, ep);
                if (!episodeMap.TryGetValue(key, out var epDef))
                {
                    epDef = new StoryEpisodeDef { Episode = ep, ScriptId = scriptId, MemoryAdd = memoryAdd };
                    episodeMap[key] = epDef;
                    entry.Episodes.Add(epDef);
                }
                else if (string.IsNullOrEmpty(epDef.MemoryAdd) && !string.IsNullOrEmpty(memoryAdd))
                {
                    epDef.MemoryAdd = memoryAdd;
                }
            }

            foreach (var entry in catalog.ById.Values)
                entry.Episodes.Sort((x, y) => x.Episode.CompareTo(y.Episode));

            foreach (var list in catalog.ByTarget.Values)
                list.Sort((x, y) => string.CompareOrdinal(x.StoryId, y.StoryId));

            return catalog;
        }

        static RelationStage TargetFromTrigger(string trigger)
        {
            switch (trigger)
            {
                case "親友になる": return RelationStage.BestFriend;
                case "恋人になる": return RelationStage.Lover;
                case "夫婦になる": return RelationStage.Married;
                default: return RelationStage.None;
            }
        }

        /// <summary>次の話の台本 id と、その話が最終話かを返す。</summary>
        public bool TryGetNextStoryScript(FeaturedStory slot, out string scriptId, out bool isFinal)
        {
            scriptId = null;
            isFinal = false;
            if (slot == null || string.IsNullOrEmpty(slot.StoryId)) return false;
            var catalog = GetStoryCatalog();
            if (!catalog.ById.TryGetValue(slot.StoryId, out var entry) || entry.Episodes.Count == 0) return false;
            for (int i = 0; i < entry.Episodes.Count; i++)
            {
                if (entry.Episodes[i].Episode == slot.NextEpisode)
                {
                    scriptId = entry.Episodes[i].ScriptId;
                    isFinal = i == entry.Episodes.Count - 1;
                    return true;
                }
            }

            return false;
        }

        /// <summary>注目の組の総話数。見つからなければ 0。</summary>
        public static int StoryEpisodeCount(string storyId)
        {
            if (string.IsNullOrEmpty(storyId)) return 0;
            var catalog = GetStoryCatalog();
            return catalog.ById.TryGetValue(storyId, out var entry) ? entry.Episodes.Count : 0;
        }

        /// <summary>この組の次の話を今日見られるか。</summary>
        public bool CanViewStoryEpisode(FeaturedStory slot)
        {
            if (slot == null || !_stories.Contains(slot)) return false;
            if (!TryGetStoryEntry(slot, out var entry, out int epIndex)) return false;

            var today = Time.CurrentDate.Date;
            int waitDays = slot.NextEpisode <= 1
                ? StoryFirstEpisodeDays
                : (slot.Target == RelationStage.Married ? StoryMarriedIntervalDays : StoryIntervalDays);
            if ((today - slot.LastViewedDate.Date).TotalDays < waitDays) return false;

            if (!IsStorySlotValidFast(slot, out var rel)) return false;

            bool isFinal = epIndex == entry.Episodes.Count - 1;
            if (!isFinal) return true;

            int minAffinity = slot.Target == RelationStage.Married
                ? RelationshipService.MarriageThreshold
                : (slot.Target == RelationStage.Lover ? RelationshipService.LoverThreshold : RelationshipService.BestFriendThreshold);
            if (rel.Affinity < minAffinity) return false;

            var candidates = RelationEventCandidates();
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c.Next == slot.Target && c.Rel.Involves(slot.PlayerIdA) && c.Rel.Involves(slot.PlayerIdB))
                    return true;
            }

            return false;
        }

        /// <summary>今日見られる注目の組があれば優先順で 1 つ返す。無ければ null。</summary>
        public FeaturedStory ReadyStory()
        {
            ValidateStories(false);
            FeaturedStory best = null;
            for (int i = 0; i < _stories.Count; i++)
            {
                var slot = _stories[i];
                if (!CanViewStoryEpisode(slot)) continue;
                if (best == null || CompareStoryPriority(slot, best) > 0)
                    best = slot;
            }

            return best;
        }

        static int CompareStoryPriority(FeaturedStory x, FeaturedStory y)
        {
            int px = RelationEventPriority(x.Target);
            int py = RelationEventPriority(y.Target);
            if (px != py) return px.CompareTo(py);
            int dt = y.LastViewedDate.Date.CompareTo(x.LastViewedDate.Date); // 古いほうを先に
            if (dt != 0) return dt;
            return string.CompareOrdinal(y.PlayerIdA + y.PlayerIdB, x.PlayerIdA + x.PlayerIdB);
        }

        /// <summary>
        /// 注目の組の次の話を見終わったときに呼ぶ。
        /// 途中の話なら親密度 +6 で次へ進み、最後の話なら段階を進める。
        /// 恋人になったら同じ 2 人のまま夫婦の章へ続く。親友・夫婦になったら物語を終えて組を空ける。
        /// </summary>
        public bool ViewStoryEpisode(FeaturedStory slot)
        {
            ValidateStories(false);
            if (!CanViewStoryEpisode(slot)) return false;
            if (!TryGetStoryEntry(slot, out var entry, out int epIndex)) return false;

            var today = Time.CurrentDate.Date;
            var epDef = entry.Episodes[epIndex];
            bool isFinal = epIndex == entry.Episodes.Count - 1;

            if (!isFinal)
            {
                if (!string.IsNullOrEmpty(epDef.MemoryAdd)) slot.Memories.Add(epDef.MemoryAdd);
                _relations.AddAffinity(slot.PlayerIdA, slot.PlayerIdB, StoryEpisodeAffinityGain, today);
                slot.NextEpisode = entry.Episodes[epIndex + 1].Episode;
                slot.LastViewedDate = today;
                return true;
            }

            if (!_relations.PromoteByEvent(PlayerClub, slot.PlayerIdA, slot.PlayerIdB, slot.Target, today))
                return false;

            if (!string.IsNullOrEmpty(epDef.MemoryAdd)) slot.Memories.Add(epDef.MemoryAdd);
            if (_relationBubble != null && _relationBubble.Is(slot.PlayerIdA, slot.PlayerIdB)) _relationBubble = null;
            _lastRelationEvent = today;
            if (slot.Target == RelationStage.Married && PlayerClub != null)
                _relations.SyncMarried(PlayerClub.Squad);

            if (slot.Target == RelationStage.Lover && HasStory(RelationStage.Married))
            {
                string nextStoryId = PickStoryId(RelationStage.Married, slot.PlayerIdA, slot.PlayerIdB);
                if (!string.IsNullOrEmpty(nextStoryId))
                {
                    slot.Target = RelationStage.Married;
                    slot.StoryId = nextStoryId;
                    slot.NextEpisode = FirstEpisodeNumber(nextStoryId);
                    slot.LastViewedDate = today;
                    return true;
                }
            }

            _stories.Remove(slot);
            SelectMissingStories();
            return true;
        }

        /// <summary>2 人の id から該当する注目の組を探して ViewStoryEpisode を呼ぶ。</summary>
        public bool ViewStoryEpisode(string playerIdA, string playerIdB)
        {
            for (int i = 0; i < _stories.Count; i++)
            {
                if (_stories[i].IsPair(playerIdA, playerIdB))
                    return ViewStoryEpisode(_stories[i]);
            }

            return false;
        }

        /// <summary>毎月 1 日・友達成立時に呼ぶ。無効な組を片づけ、空きがあれば新しい組を選ぶ。</summary>
        void RefreshStories()
        {
            ValidateStories(false);
            SelectMissingStories();
        }

        /// <summary>途中で終わった組（移籍・関係後退・別相手など）を静かに外す。refill が true なら空きを補充する。</summary>
        void ValidateStories(bool refill)
        {
            if (_stories.Count == 0) return;
            bool removed = false;

            for (int i = 0; i < _stories.Count; )
            {
                var slot = _stories[i];
                bool duplicate = slot == null || IsDuplicateInPrefix(i, slot.PlayerIdA, slot.PlayerIdB);
                if (duplicate || !IsStorySlotValidFast(slot, out _) || !TryGetStoryEntry(slot, out _, out _))
                {
                    _stories.RemoveAt(i);
                    removed = true;
                    continue;
                }

                i++;
            }

            if (refill && removed) SelectMissingStories();
        }

        bool IsDuplicateInPrefix(int index, string idA, string idB)
        {
            for (int j = 0; j < index; j++)
            {
                if (_stories[j].Involves(idA) || _stories[j].Involves(idB)) return true;
            }

            return false;
        }

        bool IsStorySlotValidFast(FeaturedStory slot, out Relationship rel)
        {
            rel = null;
            if (slot == null || string.IsNullOrEmpty(slot.PlayerIdA) || string.IsNullOrEmpty(slot.PlayerIdB)) return false;
            if (slot.PlayerIdA == slot.PlayerIdB) return false;
            var squad = PlayerClub != null ? PlayerClub.Squad : null;
            var a = FindInRoster(squad, slot.PlayerIdA);
            if (a == null) return false;
            var b = FindInRoster(squad, slot.PlayerIdB);
            if (b == null) return false;

            rel = _relations.Find(a.Id, b.Id);
            if (rel == null) return false;

            switch (slot.Target)
            {
                case RelationStage.BestFriend:
                    return rel.Stage == RelationStage.Friend && a.Gender == b.Gender;
                case RelationStage.Lover:
                    if (rel.Stage != RelationStage.Friend) return false;
                    if (a.Gender == b.Gender) return false;
                    if (a.Age < RelationshipService.AdultAge || b.Age < RelationshipService.AdultAge) return false;
                    if (_relations.PartnerOf(a.Id, out _) != null || _relations.PartnerOf(b.Id, out _) != null) return false;
                    return true;
                case RelationStage.Married:
                    return rel.Stage == RelationStage.Lover && a.Gender != b.Gender;
                default:
                    return false;
            }
        }

        /// <summary>同じ id が別人になったときに注目の組から消す。</summary>
        void ForgetStory(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return;
            for (int i = _stories.Count - 1; i >= 0; i--)
            {
                if (_stories[i].Involves(playerId))
                    _stories.RemoveAt(i);
            }
        }

        /// <summary>画面を通さないシミュレーター用。今日見られる注目の組の話を見たことにする。</summary>
        bool SimulateStoryEpisodes()
        {
            bool any = false;
            int limit = MaxLoveStories + MaxFriendshipStories + 2;
            for (int i = 0; i < limit; i++)
            {
                var ready = ReadyStory();
                if (ready == null) break;
                if (!ViewStoryEpisode(ready)) break;
                any = true;
            }

            return any;
        }

        void SelectMissingStories()
        {
            if (PlayerClub == null || PlayerClub.Squad == null || PlayerClub.Squad.Count < 2) return;

            int loveCount = 0;
            int friendCount = 0;
            var used = new HashSet<string>();
            for (int i = 0; i < _stories.Count; i++)
            {
                var s = _stories[i];
                if (s.IsLoveTrack) loveCount++;
                else friendCount++;
                used.Add(s.PlayerIdA);
                used.Add(s.PlayerIdB);
            }

            bool needLove = loveCount < MaxLoveStories && (HasStory(RelationStage.Lover) || HasStory(RelationStage.Married));
            bool needFriend = friendCount < MaxFriendshipStories && HasStory(RelationStage.BestFriend);
            if (!needLove && !needFriend) return;

            var members = BuildSquadMap();
            var partnered = BuildPartneredSet();
            var today = Time.CurrentDate.Date;

            while (loveCount < MaxLoveStories && (HasStory(RelationStage.Lover) || HasStory(RelationStage.Married)))
            {
                if (!TryPickStoryCandidate(true, members, partnered, used, out var rel, out var target))
                    break;
                if (!AddStorySlot(rel.PlayerIdA, rel.PlayerIdB, target, today)) break;
                used.Add(rel.PlayerIdA);
                used.Add(rel.PlayerIdB);
                loveCount++;
            }

            while (friendCount < MaxFriendshipStories && HasStory(RelationStage.BestFriend))
            {
                if (!TryPickStoryCandidate(false, members, partnered, used, out var rel, out var target))
                    break;
                if (!AddStorySlot(rel.PlayerIdA, rel.PlayerIdB, target, today)) break;
                used.Add(rel.PlayerIdA);
                used.Add(rel.PlayerIdB);
                friendCount++;
            }
        }

        bool AddStorySlot(string id1, string id2, RelationStage target, DateTime today)
        {
            OrderStoryRoles(id1, id2, out var roleA, out var roleB);
            string storyId = PickStoryId(target, roleA, roleB);
            if (string.IsNullOrEmpty(storyId)) return false;
            _stories.Add(new FeaturedStory
            {
                PlayerIdA = roleA,
                PlayerIdB = roleB,
                Target = target,
                StoryId = storyId,
                NextEpisode = FirstEpisodeNumber(storyId),
                LastViewedDate = today
            });
            return true;
        }

        bool TryPickStoryCandidate(
            bool loveTrack,
            Dictionary<string, Player> members,
            HashSet<string> partnered,
            HashSet<string> used,
            out Relationship bestRel,
            out RelationStage bestTarget)
        {
            bestRel = null;
            bestTarget = RelationStage.None;
            double bestScore = double.NegativeInfinity;
            var all = _relations.All;

            for (int i = 0; i < all.Count; i++)
            {
                var rel = all[i];
                if (rel == null) continue;
                if (used.Contains(rel.PlayerIdA) || used.Contains(rel.PlayerIdB)) continue;
                if (!members.TryGetValue(rel.PlayerIdA, out var a) || !members.TryGetValue(rel.PlayerIdB, out var b)) continue;

                RelationStage target = RelationStage.None;
                if (loveTrack)
                {
                    if (a.Gender == b.Gender) continue;
                    if (a.Age < RelationshipService.AdultAge || b.Age < RelationshipService.AdultAge) continue;
                    if (rel.Stage == RelationStage.Lover && HasStory(RelationStage.Married))
                    {
                        target = RelationStage.Married;
                    }
                    else if (rel.Stage == RelationStage.Friend && HasStory(RelationStage.Lover)
                        && !partnered.Contains(a.Id) && !partnered.Contains(b.Id))
                    {
                        target = RelationStage.Lover;
                    }
                    else
                    {
                        continue;
                    }
                }
                else
                {
                    if (rel.Stage != RelationStage.Friend || a.Gender != b.Gender) continue;
                    if (!HasStory(RelationStage.BestFriend)) continue;
                    target = RelationStage.BestFriend;
                }

                double score = rel.Affinity + RelationshipService.ExpectedMonthlyGain(a, b) * StoryGainWeight;
                if (bestRel == null || IsBetterStoryCandidate(score, target, rel, bestScore, bestTarget, bestRel))
                {
                    bestScore = score;
                    bestTarget = target;
                    bestRel = rel;
                }
            }

            return bestRel != null;
        }

        static bool IsBetterStoryCandidate(
            double score, RelationStage target, Relationship rel,
            double bestScore, RelationStage bestTarget, Relationship bestRel)
        {
            if (Math.Abs(score - bestScore) > 1e-9) return score > bestScore;
            int px = RelationEventPriority(target);
            int py = RelationEventPriority(bestTarget);
            if (px != py) return px > py;
            return string.CompareOrdinal(rel.PlayerIdA + "|" + rel.PlayerIdB, bestRel.PlayerIdA + "|" + bestRel.PlayerIdB) < 0;
        }

        static bool TryGetStoryEntry(FeaturedStory slot, out StoryCatalogEntry entry, out int epIndex)
        {
            entry = null;
            epIndex = -1;
            if (slot == null || string.IsNullOrEmpty(slot.StoryId)) return false;
            var catalog = GetStoryCatalog();
            if (!catalog.ById.TryGetValue(slot.StoryId, out entry) || entry.Target != slot.Target) return false;
            for (int i = 0; i < entry.Episodes.Count; i++)
            {
                if (entry.Episodes[i].Episode == slot.NextEpisode)
                {
                    epIndex = i;
                    return true;
                }
            }

            return false;
        }

        static string PickStoryId(RelationStage target, string roleA, string roleB)
        {
            var catalog = GetStoryCatalog();
            if (!catalog.ByTarget.TryGetValue(target, out var list) || list.Count == 0) return null;
            if (list.Count == 1) return list[0].StoryId;
            uint h = StoryHash(roleA, roleB, 0x5701u);
            return list[(int)(h % (uint)list.Count)].StoryId;
        }

        static int FirstEpisodeNumber(string storyId)
        {
            var catalog = GetStoryCatalog();
            if (catalog.ById.TryGetValue(storyId, out var entry) && entry.Episodes.Count > 0)
                return entry.Episodes[0].Episode;
            return 1;
        }

        /// <summary>2 人の役 A・B を選手の id だけから一意に決める（乱数は使わず、ずっと同じ）。</summary>
        static void OrderStoryRoles(string id1, string id2, out string roleA, out string roleB)
        {
            Relationship.Order(id1, id2, out var first, out var second);
            uint h = StoryHash(first, second, 0xA8B9u);
            if ((h & 1u) == 0u)
            {
                roleA = first;
                roleB = second;
            }
            else
            {
                roleA = second;
                roleB = first;
            }
        }

        static uint StoryHash(string a, string b, uint salt)
        {
            unchecked
            {
                uint h = 2166136261u ^ salt;
                if (!string.IsNullOrEmpty(a))
                {
                    for (int i = 0; i < a.Length; i++)
                        h = (h ^ a[i]) * 16777619u;
                }
                h = (h ^ '|') * 16777619u;
                if (!string.IsNullOrEmpty(b))
                {
                    for (int i = 0; i < b.Length; i++)
                        h = (h ^ b[i]) * 16777619u;
                }
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }

        Dictionary<string, Player> BuildSquadMap()
        {
            var map = new Dictionary<string, Player>();
            if (PlayerClub == null || PlayerClub.Squad == null) return map;
            var squad = PlayerClub.Squad;
            for (int i = 0; i < squad.Count; i++)
            {
                var p = squad[i];
                if (p != null && !string.IsNullOrEmpty(p.Id)) map[p.Id] = p;
            }

            return map;
        }

        HashSet<string> BuildPartneredSet()
        {
            var set = new HashSet<string>();
            var all = _relations.All;
            for (int i = 0; i < all.Count; i++)
            {
                var rel = all[i];
                if (!RelationshipService.IsPartner(rel.Stage)) continue;
                set.Add(rel.PlayerIdA);
                set.Add(rel.PlayerIdB);
            }

            return set;
        }

        // ---- セーブ ----

        StorySlotSave[] WriteStories()
        {
            if (_stories.Count == 0) return Array.Empty<StorySlotSave>();
            var saves = new StorySlotSave[_stories.Count];
            for (int i = 0; i < _stories.Count; i++)
            {
                var s = _stories[i];
                saves[i] = new StorySlotSave
                {
                    PlayerIdA = s.PlayerIdA ?? "",
                    PlayerIdB = s.PlayerIdB ?? "",
                    Target = (int)s.Target,
                    StoryId = s.StoryId ?? "",
                    NextEpisode = s.NextEpisode,
                    LastViewedTicks = s.LastViewedDate == default ? 0 : s.LastViewedDate.Ticks,
                    Memories = s.Memories.Count > 0 ? s.Memories.ToArray() : Array.Empty<string>()
                };
            }

            return saves;
        }

        void ReadStories(StorySlotSave[] saves)
        {
            _stories.Clear();
            if (saves == null || saves.Length == 0) return;

            for (int i = 0; i < saves.Length; i++)
            {
                var save = saves[i];
                if (save == null || string.IsNullOrEmpty(save.PlayerIdA) || string.IsNullOrEmpty(save.PlayerIdB)) continue;
                if (save.PlayerIdA == save.PlayerIdB || string.IsNullOrEmpty(save.StoryId)) continue;

                var target = (RelationStage)save.Target;
                if (target != RelationStage.BestFriend && target != RelationStage.Lover && target != RelationStage.Married)
                    continue;

                var slot = new FeaturedStory
                {
                    PlayerIdA = save.PlayerIdA,
                    PlayerIdB = save.PlayerIdB,
                    Target = target,
                    StoryId = save.StoryId,
                    NextEpisode = save.NextEpisode > 0 ? save.NextEpisode : 1,
                    LastViewedDate = save.LastViewedTicks > 0 ? new DateTime(save.LastViewedTicks) : Time.CurrentDate.Date
                };
                if (save.Memories != null)
                {
                    for (int m = 0; m < save.Memories.Length; m++)
                    {
                        if (!string.IsNullOrEmpty(save.Memories[m]))
                            slot.Memories.Add(save.Memories[m]);
                    }
                }

                _stories.Add(slot);
            }

            ValidateStories(false);
        }
    }
}
