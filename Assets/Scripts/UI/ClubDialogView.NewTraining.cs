using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 練習場（版 2.81 からフラットデザイン。枠はクラブハウスと同じ）。
    /// 左はクラブハウスの施設のタブと同じ、練習場の姿・LV・効果。右はヘッドコーチと 2 人のコーチの札で、
    /// 特訓中の選手と残りの営業日を見せる。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        const float NtCardX = 900f;
        const float NtCardY = 116f;
        const float NtCardWidth = 964f;
        const float NtCardHeight = 296f;
        const float NtCardStride = 316f;

        readonly List<StaffMember> _ntCoaches = new List<StaffMember>();

        /// <summary>練習場の画面を描く。</summary>
        void DrawNewTraining(GameSession session, Club club)
        {
            EnsureNcStyles();
            EnsureFlatResources();
            DrawFlatBackdrop(FlatColorGround, FlatBandGround);
            int busy = 0;
            _ntCoaches.Clear();
            if (club != null)
            {
                DrawFlatFacilityLeft(club, FacilityKind.TrainingGround, FlatColorGround);
                session.CopyTrainingCoaches(_ntCoaches);
                for (int i = 0; i < _ntCoaches.Count; i++)
                    if (session.TrainingPlayerOf(_ntCoaches[i]) != null) busy++;
                for (int i = 0; i < _ntCoaches.Count && i < 3; i++)
                    DrawNtCard(session, _ntCoaches[i], new Rect(NtCardX, NtCardY + NtCardStride * i, NtCardWidth, NtCardHeight));
                if (_ntCoaches.Count == 0)
                    DrawFlatText(new Rect(NtCardX, 400f, NtCardWidth, 200f), "コーチがいないため、特訓はできません。", 32, true, FlatSub, TextAnchor.MiddleCenter);
            }

            DrawFlatTopBar("練習場", null, false);
            DrawFlatText(new Rect(1100f, 0f, 686f, FlatTopBarHeight),
                "特訓中 " + busy.ToString(CultureInfo.InvariantCulture) + " / " + _ntCoaches.Count.ToString(CultureInfo.InvariantCulture) + "人",
                26, true, Color.white, TextAnchor.MiddleRight);
        }

        void DrawNtCard(GameSession session, StaffMember coach, Rect card)
        {
            var player = session.TrainingPlayerOf(coach);
            NcRound(card, Color.white, 40f);
            float x = card.x + 28f;
            float right = card.xMax - 32f;

            // 役職・名前・得意・LV
            var role = new Rect(x, card.y + 20f, 190f, 56f);
            NcRound(role, FlatInk, 28f);
            DrawFlatText(new Rect(role.x + 14f, role.y, role.width - 28f, role.height),
                coach.TeamRole == TeamStaffRole.HeadCoach ? "ヘッドコーチ" : "コーチ", 26, true, FlatYellow, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(role.xMax + 20f, role.y, 330f, role.height), coach.Name ?? "", 36, true, FlatInk, TextAnchor.MiddleLeft);
            var group = SkillCatalog.TrainingGroup(coach);
            Color slab, band, groupText;
            FlatPositionColors(group, out slab, out band, out groupText);
            var favorite = new Rect(right - 330f, role.y + 6f, 160f, 44f);
            NcRound(favorite, slab, 22f);
            DrawFlatText(favorite, "得意 " + NcGroupLabel(group), 24, true, groupText, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(right - 150f, role.y, 150f, role.height), "LV " + coach.Level.ToString(CultureInfo.InvariantCulture), 32, true, FlatInk, TextAnchor.MiddleRight);
            NcRound(new Rect(x, card.y + 90f, card.width - 56f, 3f), FlatTrack, 1f);

            if (player == null)
            {
                DrawFlatText(new Rect(x, card.y + 116f, card.width - 56f, 64f), "いまは特訓していません", 34, true, FlatInk, TextAnchor.MiddleCenter);
                DrawFlatText(new Rect(x, card.y + 184f, card.width - 56f, 44f), "月の初めに、潜在スキルが眠っている選手の特訓を提案します", 26, true, FlatSub, TextAnchor.MiddleCenter);
                return;
            }

            // 特訓中の選手
            DrawSkPosition(new Rect(x, card.y + 108f, 122f, 78f), player);
            DrawSkGender(new Rect(x + 140f, card.y + 123f, 48f, 48f), player);
            bool match = PositionUtility.GroupOf(player.PreferredPosition) == group;
            DrawFlatText(new Rect(x + 206f, card.y + 104f, 290f, 46f), (match ? "★ " : "") + (player.Name ?? ""), 32, true, FlatInk, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(x + 206f, card.y + 150f, 290f, 36f),
                player.Age.ToString(CultureInfo.InvariantCulture) + "歳　総合力 " + player.DisplayOverall.ToString(CultureInfo.InvariantCulture), 24, true, FlatSub, TextAnchor.MiddleLeft);

            // 潜在スキル（目覚めるまでは「？？？」）
            var latent = player.LatentRevealed ? SkillCatalog.Latent(player) : null;
            var skill = new Rect(right - 400f, card.y + 116f, 400f, 62f);
            NcRound(skill, FlatRightBg, 31f);
            DrawFlatText(new Rect(skill.x + 24f, skill.y, 120f, skill.height), "潜在スキル", 22, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(skill.x + 150f, skill.y, skill.width - 176f, skill.height), latent != null ? latent.Name : "？？？", 30, true, FlatInk, TextAnchor.MiddleRight);

            // 残りの営業日と進み具合
            int left = Math.Max(0, player.TrainingDays);
            int total = Math.Max(left, Math.Max(1, session.TrainingTotalDays(coach, player)));
            DrawFlatText(new Rect(x, card.y + 196f, 420f, 44f),
                "残り " + left.ToString(CultureInfo.InvariantCulture) + "日 / " + total.ToString(CultureInfo.InvariantCulture) + "日", 28, true, FlatInk, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(right - 400f, card.y + 196f, 400f, 44f),
                "完了予定 " + session.TrainingFinishDate(player).ToString("MM/dd", CultureInfo.InvariantCulture), 24, true, FlatSub, TextAnchor.MiddleRight);
            var bar = new Rect(x, card.y + 246f, card.width - 56f, 24f);
            NcRound(bar, FlatTrack, 12f);
            float done = Mathf.Clamp01((total - left) / (float)total);
            if (done > 0f) NcRound(new Rect(bar.x, bar.y, Mathf.Max(24f, bar.width * done), bar.height), FlatColorGround, 12f);
        }
    }
}
