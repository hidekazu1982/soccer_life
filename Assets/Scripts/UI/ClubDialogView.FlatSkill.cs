using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// コーチの特訓の提案と、スキルの目覚め・習得（版 2.81 からフラットデザイン。枠はクラブハウスと同じ）。
    /// 提案：左にコーチ、右に候補の一覧と「この選手で特訓する」「今回は見送る」。
    /// 目覚め：左に選手、右に題字・スキルの札・選手のひとこと。どこかをタップすると閉じる。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        static readonly Rect SkRows = new Rect(868f, 136f, 996f, 706f);
        static readonly Rect SkTrack = new Rect(1886f, 136f, 12f, 706f);
        const float SkRowHeight = 104f;
        const float SkRowStride = 118f;
        const float SkTapGuardSeconds = 0.6f;

        string _skSelectedId;
        float _skScroll;
        string _skGainKey;
        float _skGainStart;

        /// <summary>特訓の提案と目覚めの画面を閉じたとき。</summary>
        public void ClearSkillScreens()
        {
            _skSelectedId = null;
            _skScroll = 0f;
            _skGainKey = null;
            ClearNcTalk();
        }

        /// <summary>フラットの上の帯だけ（✕ なし）。左に題字、右に説明。</summary>
        void DrawFlatPlainBar(string title, string info)
        {
            float hx = GameRunner.HorizontalEdgeInset;
            float vy = GameRunner.VerticalEdgeInset;
            NcRound(new Rect(-hx, -vy, GameRunner.ReferenceWidth + hx * 2f, FlatTopBarHeight + vy), FlatInk, 0f);
            DrawFlatText(new Rect(48f, 0f, 700f, FlatTopBarHeight), title, 38, true, Color.white, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(900f, 0f, 970f, FlatTopBarHeight), info ?? "", 26, true, Color.white, TextAnchor.MiddleRight);
        }

        // ---- 特訓の提案

        /// <summary>特訓の提案。Accept のときは picked に選んだ選手が入る。</summary>
        public TrainingChoice DrawTrainingProposal(GameSession session, TrainingProposal proposal, Font font, out Player picked)
        {
            picked = null;
            if (session == null || proposal == null) return TrainingChoice.None;
            EnsurePmStyles(font);
            EnsureFlatResources();
            var club = session.PlayerClub;
            var coach = session.TrainingCoach(proposal);
            var candidates = session.TrainingCandidates(proposal);
            if (coach == null || candidates.Count == 0) return TrainingChoice.Decline;
            var selected = FindSkCandidate(candidates, _skSelectedId);
            if (selected == null)
            {
                selected = candidates[0];
                _skSelectedId = selected.Player.Id;
            }

            string group = NcGroupLabel(SkillCatalog.TrainingGroup(coach));
            DrawFlatBackdrop(FlatStaffSlab, FlatStaffBand);
            DrawFlatStaffHeaderBlock(session, club, coach, NcRoleCode(coach.TeamRole), NcStaffRoleName(coach.TeamRole),
                "潜在能力を引き出す特訓をさせてください！　得意の" + group + "なら、早く仕上がりますよ。", NcTenure(session, coach), interactive: false);

            var box = new Rect(56f, 716f, 630f, 300f);
            NcRound(box, Color.white, 32f);
            _flatWorkRows.Clear();
            _flatWorkRows.Add(new KeyValuePair<string, string>("得意", group + "（★ 早く終わる）"));
            _flatWorkRows.Add(new KeyValuePair<string, string>("期間", "営業日で数える"));
            _flatWorkRows.Add(new KeyValuePair<string, string>("進まない日", "日曜とウィンターブレイク"));
            _flatWorkRows.Add(new KeyValuePair<string, string>("人数", "1コーチにつき1人まで"));
            DrawFlatWorkRows(box, _flatWorkRows);

            DrawFlatText(new Rect(912f, 100f, 128f, 28f), "ポジション", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1126f, 100f, 240f, 28f), "選手", 20, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(1384f, 100f, 96f, 28f), "年齢", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1490f, 100f, 130f, 28f), "総合力", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1650f, 100f, 180f, 28f), "期間", 20, true, FlatInk, TextAnchor.MiddleCenter);

            float content = candidates.Count * SkRowStride - (SkRowStride - SkRowHeight);
            int clicked = UpdateNcScroll(content, candidates.Count, SkRows, SkTrack, SkRowHeight, SkRowStride, ref _skScroll);
            if (clicked >= 0)
            {
                selected = candidates[clicked];
                _skSelectedId = selected.Player.Id;
            }

            GUI.BeginGroup(SkRows);
            for (int i = 0; i < candidates.Count; i++)
            {
                float y = i * SkRowStride - _skScroll;
                if (y + SkRowHeight < 0f || y > SkRows.height) continue;
                DrawSkCandidate(candidates[i], y, candidates[i] == selected);
            }

            GUI.EndGroup();
            if (content > SkRows.height) DrawFlatScrollbar(content, _skScroll, SkRows, SkTrack);

            DrawFlatPlainBar("特訓の提案", "候補 " + candidates.Count.ToString(CultureInfo.InvariantCulture) + "人");
            if (DrawFlatPillButton(new Rect(900f, 872f, 474f, 88f), "この選手で特訓する", FlatYellow, FlatInk, true, 32))
            {
                picked = selected.Player;
                return TrainingChoice.Accept;
            }

            return DrawFlatPillButton(new Rect(1390f, 872f, 474f, 88f), "今回は見送る", Color.white, FlatInk, true, 32)
                ? TrainingChoice.Decline
                : TrainingChoice.None;
        }

        void DrawSkCandidate(TrainingCandidate candidate, float y, bool selected)
        {
            var player = candidate.Player;
            NcRound(selected ? new Rect(0f, y, 996f, SkRowHeight) : new Rect(32f, y, 964f, SkRowHeight), selected ? FlatInk : Color.white, SkRowHeight * 0.5f);
            if (selected && _flatArrow != null)
            {
                var prev = GUI.color;
                GUI.color = FlatYellow;
                GUI.DrawTexture(new Rect(18f, y + 34f, 24f, 36f), _flatArrow, ScaleMode.ScaleToFit, true);
                GUI.color = prev;
            }

            DrawSkPosition(new Rect(selected ? 52f : 44f, y + 10f, 122f, SkRowHeight - 20f), player);
            DrawSkGender(new Rect(190f, y + 28f, 48f, 48f), player);
            var main = selected ? Color.white : FlatInk;
            var sub = selected ? FlatNavSub : FlatSub;
            DrawFlatText(new Rect(258f, y, 240f, SkRowHeight), player.Name ?? "", 32, true, main, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(516f, y, 96f, SkRowHeight), player.Age.ToString(CultureInfo.InvariantCulture), 26, true, sub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(622f, y, 130f, SkRowHeight), player.DisplayOverall.ToString(CultureInfo.InvariantCulture), 38, true, main, TextAnchor.MiddleCenter);
            var days = new Rect(782f, y + 22f, 180f, SkRowHeight - 44f);
            NcRound(days, candidate.Favorite ? FlatYellow : FlatRightBg, days.height * 0.5f);
            DrawFlatText(days, (candidate.Favorite ? "★ " : "") + candidate.Days.ToString(CultureInfo.InvariantCulture) + "日", 28, true, FlatInk, TextAnchor.MiddleCenter);
        }

        /// <summary>ポジションの札。上にグループ、下に細かいポジション（GK は 1 段）。</summary>
        void DrawSkPosition(Rect rect, Player player)
        {
            var position = player.BestPosition();
            var group = PositionUtility.GroupOf(position);
            Color slab, band, text;
            FlatPositionColors(group, out slab, out band, out text);
            NcRound(rect, slab, rect.height * 0.5f);
            if (group == PositionGroup.GK)
            {
                DrawFlatText(rect, "GK", 30, true, text, TextAnchor.MiddleCenter);
                return;
            }

            float half = rect.height * 0.5f;
            DrawFlatText(new Rect(rect.x + 8f, rect.y + half * 0.16f, rect.width - 16f, half), NcGroupLabel(group), 28, true, text, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(rect.x + 8f, rect.y + half * 0.94f, rect.width - 16f, half * 0.8f), position.ToString(), 18, true, text, TextAnchor.MiddleCenter);
        }

        void DrawSkGender(Rect rect, Player player)
        {
            bool female = player.Gender == Gender.Female;
            NcRound(rect, female ? NcFemaleFill : NcMaleFill, rect.height * 0.5f);
            DrawFlatTextRaw(rect, female ? "F" : "M", 22, true, female ? NcFemaleText : NcMaleText, TextAnchor.MiddleCenter);
        }

        static TrainingCandidate FindSkCandidate(List<TrainingCandidate> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Player.Id == id) return list[i];
            return null;
        }

        // ---- 目覚め・習得

        /// <summary>潜在スキルの目覚め。どこかをタップしたら true（閉じる）。</summary>
        public bool DrawSkillAwakening(GameSession session, Player player, Font font)
        {
            var skill = session != null && player != null ? SkillCatalog.Latent(player) : null;
            if (skill == null) return true;
            return DrawSkillGain(session, player, skill, font, "潜在スキルが目覚めた！", "潜在スキル",
                SkillCatalog.EffectText(skill, SkillCatalog.LatentMultiplier), "潜在スキルは、通常の1.5倍で効きます",
                SkillTrainingLines.Awake(player), player.Id ?? "");
        }

        /// <summary>居残り練習で覚えたスキル。どこかをタップしたら true（閉じる）。</summary>
        public bool DrawSkillLearned(GameSession session, Player player, SkillDef skill, Font font)
        {
            if (session == null || player == null || skill == null) return true;
            return DrawSkillGain(session, player, skill, font, "スキルを覚えた！", "新しいスキル",
                SkillCatalog.EffectText(skill, 1d), skill.Text ?? "",
                SkillTrainingLines.Learned(player, skill), (player.Id ?? "") + "|" + (skill.Id ?? ""));
        }

        bool DrawSkillGain(GameSession session, Player player, SkillDef skill, Font font, string title, string tag, string effect, string note, string speech, string key)
        {
            EnsurePmStyles(font);
            EnsureFlatResources();
            if (_skGainKey != key)
            {
                _skGainKey = key;
                _skGainStart = UnityEngine.Time.unscaledTime;
            }

            float t = UnityEngine.Time.unscaledTime - _skGainStart;
            float slide = 1f - Mathf.SmoothStep(0f, 1f, t / 0.35f);
            var club = session.PlayerClub;
            Color slab, band, badgeText;
            FlatPositionColors(PositionUtility.GroupOf(player.BestPosition()), out slab, out band, out badgeText);
            DrawFlatBackdrop(slab, band);

            // 左：選手。後ろの白い丸で目立たせる。
            float pulse = 1f + 0.03f * Mathf.Sin(t * 2.4f);
            float size = 560f * pulse;
            NcRound(new Rect(390f - size * 0.5f, 640f - size * 0.5f, size, size), new Color(1f, 1f, 1f, 0.28f), size * 0.5f);
            DrawFlatStand(new Rect(140f, 270f, 500f, 700f), PortraitOf(player, club, true), AvatarPhotos.Enabled);
            DrawFlatText(new Rect(56f, 106f, 640f, 70f), player.Name ?? "", 56, true, badgeText, TextAnchor.MiddleLeft);
            var position = new Rect(56f, 190f, 132f, 60f);
            NcRound(position, FlatInk, 30f);
            DrawFlatText(position, player.BestPosition().ToString(), 28, true, FlatYellow, TextAnchor.MiddleCenter);
            DrawSkGender(new Rect(202f, 190f, 60f, 60f), player);

            // 右：題字とスキルの札。
            float x = 912f + slide * 200f;
            var banner = new Rect(x, 176f, 952f, 124f);
            NcRound(banner, FlatInk, 62f);
            DrawFlatText(new Rect(banner.x + 40f, banner.y, banner.width - 80f, banner.height), title, 56, true, FlatYellow, TextAnchor.MiddleCenter);

            var card = new Rect(x, 330f, 952f, 330f);
            NcRound(card, Color.white, 48f);
            var pill = new Rect(card.x + 40f, card.y + 34f, 230f, 58f);
            NcRound(pill, FlatYellow, 29f);
            DrawFlatText(new Rect(pill.x + 14f, pill.y, pill.width - 28f, pill.height), tag, 28, true, FlatInk, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(card.x + 40f, card.y + 108f, card.width - 80f, 80f), skill.Name ?? "", 62, true, FlatInk, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(card.x + 40f, card.y + 196f, card.width - 80f, 50f), effect, 34, true, FlatNextAccent, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(card.x + 40f, card.y + 254f, card.width - 80f, 44f), note, 26, true, FlatSub, TextAnchor.MiddleLeft);
            DrawSkStar(new Vector2(card.xMax - 100f, card.y + 82f), 72, t, 0f);
            DrawSkStar(new Vector2(card.xMax - 196f, card.y + 56f), 40, t, 1.3f);
            DrawSkStar(new Vector2(card.xMax - 176f, card.y + 126f), 32, t, 2.1f);

            var words = new Rect(x, 690f, 952f, 190f);
            NcRound(words, Color.white, 48f);
            DrawFlatWrappedText(new Rect(words.x + 40f, words.y + 16f, words.width - 80f, words.height - 32f), speech, 34, 24, true, FlatInk);
            if (t >= SkTapGuardSeconds && Mathf.Repeat(t, 1.2f) < 0.85f)
                DrawFlatText(new Rect(912f, 900f, 952f, 50f), "タップで次へ", 26, true, FlatSub, TextAnchor.MiddleCenter);

            DrawFlatPlainBar("スキル", "");
            // 出てすぐの誤タップを防ぐ。
            return t >= SkTapGuardSeconds && GUI.Button(FlatScreenRect(), GUIContent.none, _hit);
        }

        void DrawSkStar(Vector2 center, int size, float t, float phase)
        {
            var color = FlatYellow;
            color.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 2f + phase));
            DrawFlatTextRaw(new Rect(center.x - size, center.y - size, size * 2f, size * 2f), "★", size, true, color, TextAnchor.MiddleCenter);
        }
    }
}
