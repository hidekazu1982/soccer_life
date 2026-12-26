using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 選手詳細の「ひとこと」（版 1.70）。関係・趣味などの一覧の先頭に、本人の台詞を吹き出しで出す。
    /// 台詞は PlayerVoiceCatalog（Resources/Master/PlayerVoice.csv）から、その日の状況に合うものを 1 つ選ぶ。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        string _ncVoiceKey;
        string _ncVoice;

        // 版 1.73：情報欄の行をタップしたときの説明。吹き出しをタップするか、別の人を見たら元のひとことに戻す。
        string _ncTalkId;
        string _ncTalkLabel;
        string _ncTalkValue;
        string _ncTalkText;

        void ClearNcTalk()
        {
            _ncTalkId = null;
            _ncTalkLabel = null;
            _ncTalkValue = null;
            _ncTalkText = null;
        }

        /// <summary>スタッフ・フロントのひとこと（DetailTalk.csv）。人と日付が変わったときだけ選び直す。</summary>
        string NcStaffVoiceFor(GameSession session, StaffMember staff, string role, bool front)
        {
            if (session == null || staff == null) return null;
            var today = session.Time.CurrentDate.Date;
            string key = staff.Id + "|" + today.Ticks;
            if (_ncVoiceKey == key) return _ncVoice;
            _ncVoiceKey = key;
            _ncVoice = DetailTalkCatalog.StaffVoice(staff.Id, role, front, today.Ticks);
            return _ncVoice;
        }

        /// <summary>選手のひとこと。選手と日付が変わったときだけ選び直す。</summary>
        string NcVoiceFor(GameSession session, Player player)
        {
            if (session == null || player == null) return null;
            var today = session.Time.CurrentDate.Date;
            string key = player.Id + "|" + today.Ticks;
            if (_ncVoiceKey == key) return _ncVoice;
            _ncVoiceKey = key;

            int month;
            int day;
            CharacterLife.Birthday(player.Id, out month, out day);
            bool longBench = player.SeasonRatedMatches <= 2
                             && (player.LastPlayedDate == default || (today - player.LastPlayedDate.Date).TotalDays >= 30);
            var context = new VoiceContext
            {
                Id = player.Id,
                Age = player.Age,
                Condition = player.Condition,
                InjuryDays = player.InjuryDays,
                SeasonMatches = player.SeasonRatedMatches,
                SeasonGoals = player.SeasonGoals,
                Children = player.Children,
                LongBench = longBench,
                Birthday = today.Month == month && today.Day == day,
                DayKey = today.Ticks
            };

            var relations = session.Relations != null ? session.Relations.For(player.Id) : null;
            if (relations != null && relations.Count > 0)
            {
                var people = ProfilePeople(session);
                Relationship partner = null;
                Relationship best = null;
                Relationship friend = null;
                for (int i = 0; i < relations.Count; i++)
                {
                    var rel = relations[i];
                    switch (rel.Stage)
                    {
                        case RelationStage.Married:
                        case RelationStage.Lover:
                            if (partner == null || rel.Stage == RelationStage.Married) partner = rel;
                            break;
                        case RelationStage.BestFriend:
                            if (best == null || rel.Affinity > best.Affinity) best = rel;
                            break;
                        case RelationStage.Friend:
                            if (friend == null || rel.Affinity > friend.Affinity) friend = rel;
                            break;
                    }
                }

                context.PartnerName = NameOf(people, partner, player.Id);
                context.PartnerMarried = partner != null && partner.Stage == RelationStage.Married;
                context.BestFriendName = NameOf(people, best, player.Id);
                context.FriendName = NameOf(people, friend, player.Id);
            }

            _ncVoice = PlayerVoiceCatalog.Pick(context);
            return _ncVoice;
        }

        static string NameOf(Dictionary<string, ProfilePerson> people, Relationship rel, string selfId)
        {
            if (rel == null) return null;
            string other = rel.Other(selfId);
            ProfilePerson person;
            return other != null && people.TryGetValue(other, out person) && !string.IsNullOrEmpty(person.Name) ? person.Name : null;
        }
    }
}
