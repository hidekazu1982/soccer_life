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
        /// <summary>吹き出し（しっぽを含む）が一覧で使う高さ。</summary>
        const float NcVoiceHeight = 104f;
        const float NcVoiceTail = 14f;

        string _ncVoiceKey;
        string _ncVoice;
        GUIStyle _ncVoiceText;

        // 版 1.73：情報欄の行をタップしたときの説明。吹き出しをタップするか、別の人を見たら元のひとことに戻す。
        string _ncTalkId;
        string _ncTalkLabel;
        string _ncTalkValue;
        string _ncTalkText;

        /// <summary>
        /// 顔の右（NcVoiceSide）の吹き出し（版 1.78。以前は顔の下）。説明中ならその説明、なければひとこと。
        /// 説明中に吹き出しをタップすると、元のひとことに戻す。情報欄の上端を返す。
        /// </summary>
        float DrawNcVoiceArea(GameSession session, string id, string voice)
        {
            if (_ncTalkId != null && _ncTalkId != id) ClearNcTalk();
            bool talking = _ncTalkId == id && !string.IsNullOrEmpty(_ncTalkText);
            string text = talking ? _ncTalkText : voice;
            if (string.IsNullOrEmpty(text)) return NcGridInfoTop;

            EnsureNcVoiceStyle();
            var area = NcVoiceSide;
            var box = new Rect(area.x + NcVoiceTail - 2f, area.y, area.width - NcVoiceTail + 2f, area.height);
            NcBox(box, Color.white, NcBrown, 2f, 16f);
            // しっぽ：左向きの三角（顔のほう）。底辺は白で、箱の左辺の線に重ねて消す。
            GUI.DrawTexture(new Rect(area.x, area.y + 52f, NcVoiceTail, 28f), NcVoiceTailLeftTexture(), ScaleMode.StretchToFill, true);
            GUI.Label(box, "「" + text + "」", _ncVoiceText);
            if (talking && GUI.Button(area, GUIContent.none, _hit))
                ClearNcTalk();
            return NcGridInfoTop;
        }

        void EnsureNcVoiceStyle()
        {
            if (_ncVoiceText == null || _ncVoiceText.font != _ncSmall.font)
            {
                _ncVoiceText = new GUIStyle(_ncSmall)
                {
                    fontSize = 22,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(18, 18, 6, 6),
                    normal = { textColor = NcText }
                };
            }
        }

        static Texture2D _ncVoiceTailLeftTexture;

        /// <summary>吹き出しのしっぽ（左向きの三角、白地に #8B5A2B の斜めの線 2）。右の底辺には線を引かない。</summary>
        static Texture2D NcVoiceTailLeftTexture()
        {
            if (_ncVoiceTailLeftTexture != null) return _ncVoiceTailLeftTexture;
            const int W = 28;
            const int H = 56;
            const float Line = 4f;
            var texture = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var clear = new Color(1f, 1f, 1f, 0f);
            float half = H * 0.5f;
            float norm = Mathf.Sqrt(W * W + half * half);
            for (int py = 0; py < H; py++)
            {
                float dy = Mathf.Abs(py + 0.5f - half);
                for (int px = 0; px < W; px++)
                {
                    float fromLeft = px + 0.5f;
                    float inside = (fromLeft * half - dy * W) / norm;
                    Color c;
                    if (inside < -0.5f) c = clear;
                    else if (inside < Line) c = NcBrown;
                    else c = Color.white;
                    if (inside >= -0.5f && inside < 0.5f) c.a = inside + 0.5f;
                    texture.SetPixel(px, py, c);
                }
            }

            texture.Apply();
            _ncVoiceTailLeftTexture = texture;
            return texture;
        }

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

        static Texture2D _ncVoiceTailTexture;

        /// <summary>吹き出しのしっぽ（上向きの三角、白地に #8B5A2B の斜めの線 2）。底辺には線を引かない。</summary>
        static Texture2D NcVoiceTailTexture()
        {
            if (_ncVoiceTailTexture != null) return _ncVoiceTailTexture;
            const int W = 56;
            const int H = 28;
            const float Line = 4f;
            var texture = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var clear = new Color(1f, 1f, 1f, 0f);
            float half = W * 0.5f;
            // 斜めの辺に垂直な距離で線を引くための係数。
            float norm = Mathf.Sqrt(H * H + half * half);
            for (int py = 0; py < H; py++)
            {
                // Unity のテクスチャは下が 0。上からの距離にする。
                float fromTop = H - 1 - py + 0.5f;
                for (int px = 0; px < W; px++)
                {
                    float dx = Mathf.Abs(px + 0.5f - half);
                    // 三角の内側までの余裕（辺までの垂直な距離）。
                    float inside = (fromTop * half - dx * H) / norm;
                    Color c;
                    if (inside < -0.5f) c = clear;
                    else if (inside < Line) c = NcBrown;
                    else c = Color.white;
                    if (inside >= -0.5f && inside < 0.5f) c.a = inside + 0.5f;
                    texture.SetPixel(px, py, c);
                }
            }

            texture.Apply();
            _ncVoiceTailTexture = texture;
            return texture;
        }

        static string NameOf(Dictionary<string, ProfilePerson> people, Relationship rel, string selfId)
        {
            if (rel == null) return null;
            string other = rel.Other(selfId);
            ProfilePerson person;
            return other != null && people.TryGetValue(other, out person) && !string.IsNullOrEmpty(person.Name) ? person.Name : null;
        }

        /// <summary>白い吹き出し。上辺の左寄りに、顔のほうを向いた小さなしっぽを付ける。y は一覧の中の上端。</summary>
        void DrawNcVoice(float y, string text)
        {
            if (_ncVoiceText == null || _ncVoiceText.font != _ncSmall.font)
            {
                _ncVoiceText = new GUIStyle(_ncSmall)
                {
                    fontSize = 22,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(18, 18, 6, 6),
                    normal = { textColor = NcText }
                };
            }

            var box = new Rect(0f, y + NcVoiceTail, NcDetailWidth, NcVoiceHeight - NcVoiceTail - 8f);
            NcBox(box, Color.white, NcBrown, 2f, 16f);
            // しっぽ：上向きの三角（顔の真下あたり）。版 1.74 から、回した四角（詳細をずらすと位置が狂った）をやめ、
            // 三角の絵を描く。底辺は白で、箱の上辺の線に重ねて消す。
            GUI.DrawTexture(new Rect(60f, box.y - NcVoiceTail + 2f, 28f, NcVoiceTail), NcVoiceTailTexture(), ScaleMode.StretchToFill, true);
            GUI.Label(box, "「" + text + "」", _ncVoiceText);
        }
    }
}
