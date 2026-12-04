using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Personnel;
using SoccerClub.Time;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 練習場（Figma の main_training_ground_dialog。仕様書 版 1.97）。
    /// 枠・看板・✕ はスタジアムと同じ。上に練習場の LV・効果と特訓中の人数、
    /// その下にヘッドコーチと 2 人のコーチのカード（496 幅を 520 間隔）を並べ、特訓中の選手と残りの営業日を見せる。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        static readonly Rect NtInfo = new Rect(208f, 265f, 1380f, 56f);
        const float NtCardX = 192f;
        const float NtCardY = 329f;
        const float NtCardWidth = 496f;
        const float NtCardHeight = 558f;
        const float NtCardStep = 520f;
        const float NtPad = 20f;
        static readonly Rect NtNote = new Rect(192f, 899f, 1536f, 26f);

        static readonly Color NtFavorite = Hex(0x5BAA45);
        static readonly Color NtOrange = Hex(0xF2B233);
        static readonly Color NtTrack = Hex(0xEFE3C8);
        static readonly Color NtSkillFill = Hex(0xEDE6FA);
        static readonly Color NtSkillText = Hex(0x734DB3);
        static readonly Color NtNoteText = Hex(0x8B5A2B);

        readonly List<StaffMember> _ntCoaches = new List<StaffMember>();

        /// <summary>練習場のダイアログを描く（版 1.97）。</summary>
        void DrawNewTraining(GameSession session, Club club)
        {
            EnsureNcStyles();
            var previous = GUI.color;
            GUI.color = new Color(0.04f, 0.06f, 0.05f, 0.45f);
            GUI.DrawTexture(new Rect(-GameRunner.HorizontalEdgeInset, -GameRunner.VerticalEdgeInset,
                GameRunner.ReferenceWidth + GameRunner.HorizontalEdgeInset * 2f,
                GameRunner.ReferenceHeight + GameRunner.VerticalEdgeInset * 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            DrawNcFrame("練習場");

            if (club != null)
            {
                session.CopyTrainingCoaches(_ntCoaches);
                int busy = 0;
                for (int i = 0; i < _ntCoaches.Count; i++)
                    if (session.TrainingPlayerOf(_ntCoaches[i]) != null) busy++;

                var ground = club.Facilities.Get(FacilityKind.TrainingGround);
                string info = "練習場 LV " + ground.Level.ToString(CultureInfo.InvariantCulture)
                              + "　" + TrainingGroundEffect(club)
                              + "　　特訓中 " + busy.ToString(CultureInfo.InvariantCulture)
                              + " / " + _ntCoaches.Count.ToString(CultureInfo.InvariantCulture) + "人";
                var style = _ncCellLeft;
                var color = style.normal.textColor;
                style.normal.textColor = NcHeadBrown;
                FitNcLabel(NtInfo, info, style, 24);
                style.normal.textColor = color;

                if (_ntCoaches.Count == 0)
                {
                    NcLabel(new Rect(NtCardX, NtCardY, 1536f, NtCardHeight), "コーチがいないため、特訓はできません。", _ncBold, NcHeadBrown);
                }

                for (int i = 0; i < _ntCoaches.Count && i < 3; i++)
                    DrawNtCard(session, _ntCoaches[i], new Rect(NtCardX + NtCardStep * i, NtCardY, NtCardWidth, NtCardHeight));

                NtText(NtNote, "★＝コーチの得意ポジション（早く終わる）　残りは営業日で数える（休日は進まない）　特訓は 1 コーチにつき 1 人まで",
                    18, NtNoteText, TextAnchor.MiddleLeft, false);
            }

            NcRound(new Rect(NcClose.x, NcClose.y + 4f, NcClose.width, NcClose.height), NcShade(0.35f), 50f);
            NcBox(NcClose, NcYellow, NcDarkBrown, 5f, 50f);
            GUI.Label(NcClose, "✕", _ncClose);
            if (GUI.Button(NcClose, GUIContent.none, _hit))
                Close();

            GUI.color = previous;
        }

        void DrawNtCard(GameSession session, StaffMember coach, Rect card)
        {
            var player = session.TrainingPlayerOf(coach);
            bool active = player != null;
            NcBox(card, active ? Color.white : NcListRow, active ? NcYellow : NcRowLine, active ? 4f : 2f, 20f);

            float x = card.x + NtPad;
            float w = card.width - NtPad * 2f;
            float y = card.y + 18f;

            // 役職（黒い札）・名前・LV。
            bool head = coach.TeamRole == TeamStaffRole.HeadCoach;
            float roleW = head ? 156f : 100f;
            var role = new Rect(x, y, roleW, 38f);
            NcRound(role, Color.black, 19f);
            NtText(role, head ? "ヘッドコーチ" : "コーチ", 22, Color.white, TextAnchor.MiddleCenter, true);
            NtText(new Rect(role.xMax + 10f, y, w - roleW - 90f, 38f), coach.Name ?? "", 26, NcText, TextAnchor.MiddleLeft, true);
            NtText(new Rect(x + w - 80f, y, 80f, 38f), "LV " + coach.Level.ToString(CultureInfo.InvariantCulture), 22, NcHeadBrown, TextAnchor.MiddleRight, true);
            y += 52f;

            // 得意ポジション。
            var group = SkillCatalog.TrainingGroup(coach);
            var fav = new Rect(x, y, 118f, 32f);
            NcBox(fav, NtFavorite, Color.white, 2f, 16f);
            NtText(fav, "得意：" + NcGroupLabel(group), 20, Color.white, TextAnchor.MiddleCenter, true);
            y += 46f;
            NcRound(new Rect(x, y, w, 2f), NcRowLine, 0f);
            y += 16f;

            if (!active)
            {
                var empty = new Rect(x, y, w, card.yMax - NtPad - y);
                NcBox(empty, NtTrack, NcRowLine, 2f, 16f);
                NtText(new Rect(empty.x, empty.center.y - 56f, empty.width, 44f), "いまは特訓していません", 28, NcHeadBrown, TextAnchor.MiddleCenter, true);
                NtText(new Rect(empty.x, empty.center.y, empty.width, 64f), "月の初めに、潜在スキルが眠っている\n選手の特訓を提案します", 20, NcHeadBrown, TextAnchor.MiddleCenter, false);
                return;
            }

            NtText(new Rect(x, y, w, 28f), "特訓中の選手", 20, NcHeadBrown, TextAnchor.MiddleLeft, true);
            y += 42f;

            // 選手の行（POS・性別・名前・年齢と総合力、得意なら★）。
            var row = new Rect(x, y, w, 100f);
            NcBox(row, NcListRow, NcRowLine, 2f, 16f);
            var pgroup = PositionUtility.GroupOf(player.BestPosition());
            var pos = new Rect(x, y, 100f, 100f);
            NcRound(pos, PositionUtility.GroupColor(pgroup), new Vector4(16f, 0f, 0f, 16f));
            string posText = pgroup == PositionGroup.GK ? "GK" : NcGroupLabel(pgroup) + "\n" + player.BestPosition();
            NtText(pos, posText, 28, pgroup == PositionGroup.MF ? NcText : Color.white, TextAnchor.MiddleCenter, true);
            bool female = player.Gender == Gender.Female;
            var mf = new Rect(pos.xMax + 12f, y + 14f, 48f, 72f);
            NcRound(mf, female ? NcFemaleFill : NcMaleFill, 12f);
            NcLabel(mf, female ? "F" : "M", _ncPosText, female ? NcFemaleText : NcMaleText);
            bool favorite = PositionUtility.GroupOf(player.PreferredPosition) == group;
            float infoX = mf.xMax + 12f;
            float infoW = row.xMax - infoX - (favorite ? 48f : 16f);
            NtText(new Rect(infoX, y + 18f, infoW, 34f), player.Name ?? "", 24, NcText, TextAnchor.MiddleLeft, true);
            NtText(new Rect(infoX, y + 54f, infoW, 28f),
                "AGE " + player.Age.ToString(CultureInfo.InvariantCulture) + "　総合力 " + player.DisplayOverall.ToString(CultureInfo.InvariantCulture),
                20, NcHeadBrown, TextAnchor.MiddleLeft, false);
            if (favorite)
                NtText(new Rect(row.xMax - 48f, y, 36f, 100f), "★", 28, NtOrange, TextAnchor.MiddleCenter, true);
            y += 114f;

            // 潜在スキル（目覚めるまでは「？？？」）。
            NtText(new Rect(x, y, 110f, 44f), "潜在スキル", 20, NcHeadBrown, TextAnchor.MiddleLeft, true);
            var skill = new Rect(x + 122f, y, w - 122f, 44f);
            NcBox(skill, NtSkillFill, NtSkillText, 2f, 22f);
            var latent = player.LatentRevealed ? SkillCatalog.Latent(player) : null;
            NtText(skill, latent != null ? latent.Name : "？？？", 24, NtSkillText, TextAnchor.MiddleCenter, true);

            // 残りの営業日と、進み具合のバー（下にそろえる）。
            int left = Math.Max(0, player.TrainingDays);
            int total = Math.Max(left, Math.Max(1, session.TrainingTotalDays(coach, player)));
            float barY = card.yMax - NtPad - 24f;
            float labelY = barY - 52f;
            NtText(new Rect(x, labelY, 50f, 44f), "残り", 20, NcHeadBrown, TextAnchor.LowerLeft, true);
            NtText(new Rect(x + 50f, labelY - 4f, 64f, 48f), left.ToString(CultureInfo.InvariantCulture), 36, NcText, TextAnchor.LowerCenter, true);
            NtText(new Rect(x + 114f, labelY, 140f, 44f), "日 / " + total.ToString(CultureInfo.InvariantCulture) + "日", 20, NcHeadBrown, TextAnchor.LowerLeft, true);
            var finish = session.TrainingFinishDate(player);
            NtText(new Rect(x + w - 200f, labelY, 200f, 44f), "完了予定 " + finish.ToString("MM/dd", CultureInfo.InvariantCulture), 20, NcHeadBrown, TextAnchor.LowerRight, false);

            var track = new Rect(x, barY, w, 24f);
            NcRound(track, NtTrack, 12f);
            float done = Mathf.Clamp01((total - left) / (float)total);
            if (done > 0f)
                NcRound(new Rect(track.x, track.y, Mathf.Max(24f, track.width * done), track.height), NtOrange, 12f);
            NcOutline(track, NcHeadBrown, 2f, 12f);
        }

        /// <summary>大きさと寄せを指定して 1 回だけ描く（幅に収まらなければ小さくする）。</summary>
        void NtText(Rect rect, string text, int size, Color color, TextAnchor anchor, bool bold)
        {
            var style = bold ? _ncBold : _ncSmall;
            var previousColor = style.normal.textColor;
            var previousAnchor = style.alignment;
            var previousWrap = style.wordWrap;
            style.normal.textColor = color;
            style.alignment = anchor;
            style.wordWrap = false;
            if (text != null && text.IndexOf('\n') >= 0)
            {
                int previousSize = style.fontSize;
                style.fontSize = size;
                GUI.Label(rect, text, style);
                style.fontSize = previousSize;
            }
            else
            {
                FitNcLabel(rect, text ?? "", style, size);
            }

            style.normal.textColor = previousColor;
            style.alignment = previousAnchor;
            style.wordWrap = previousWrap;
        }
    }
}
