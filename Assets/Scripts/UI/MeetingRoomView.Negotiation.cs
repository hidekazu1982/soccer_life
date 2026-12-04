using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Core;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 版 1.98：移籍・補強の交渉。GM のあいさつのあとで止め、%ゲージと選択肢（2 回まで）を出す。
    /// 「交渉中...」のあいだはゲージの上を針が走り、乱数の位置で止まる（左の色に止まれば移籍／獲得）。
    /// </summary>
    public sealed partial class MeetingRoomView
    {
        /// <summary>「このまま結果へ」を押したときに DrawNegotiation が返す id。</summary>
        public const string NegotiationEndId = "__end";

        /// <summary>「選手詳細」を押したときに DrawNegotiation が返す id（版 1.98）。</summary>
        public const string NegotiationDetailId = "__detail";

        // 版 1.98：交渉の枠は右（GM 側）に出し、左の選手にかぶらないようにする。
        static readonly Rect NegPanel = new Rect(1000f, 190f, 880f, 600f);
        static readonly Rect NegGaugePanel = new Rect(1000f, 200f, 880f, 190f);
        const float NegBarX = 1040f;
        const float NegBarWidth = 800f;
        const float NegBarHeight = 48f;
        const float NegOptionHeight = 64f;
        const float NegOptionStride = 74f;

        static readonly Color NegLeave = ClubDialogView.Hex(0xD9534F);
        static readonly Color NegStay = ClubDialogView.Hex(0x2F5E9E);
        static readonly Color NegSign = ClubDialogView.Hex(0x5BAA45);
        static readonly Color NegFail = ClubDialogView.Hex(0x8E8E93);
        static readonly Color NegCream = ClubDialogView.Hex(0xFFF8E7);
        static readonly Color NegDark = ClubDialogView.Hex(0x4A2E14);
        static readonly Color NegHead = ClubDialogView.Hex(0x6B4423);
        static readonly Color NegLine = ClubDialogView.Hex(0xE2CFA5);
        static readonly Color NegRow = ClubDialogView.Hex(0xFFFDF6);
        static readonly Color NegYellow = ClubDialogView.Hex(0xF5C542);
        static readonly Color NegDisabled = ClubDialogView.Hex(0xEFE3C8);
        static readonly Color NegText = ClubDialogView.Hex(0x3B2A1A);

        GUIStyle _negText;
        GUIStyle _negHit;

        /// <summary>選択肢を出す時刻（移籍は GM のあいさつのあと、補強は選手のあいさつのあと）。</summary>
        public static float ChoiceAt(bool transfer)
        {
            return transfer ? TransferTimeline(false).GmGreetEnd : Timeline(false).GreetEnd;
        }

        /// <summary>交渉の画面。選んだ選択肢の id、「このまま結果へ」なら NegotiationEndId、何も押さなければ null。autoLeft が 0 以上なら AUTO の残り秒。</summary>
        public string DrawNegotiation(ClubStory story, GameSession session, Font font, float autoLeft, bool detailOpen)
        {
            if (story == null || session == null) return null;
            EnsureStyles(font);
            EnsureNegStyles();
            bool transfer = story.Kind == ClubStoryKind.Transfer;
            string picked = null;

            ClubDialogView.NcRound(new Rect(NegPanel.x, NegPanel.y + 8f, NegPanel.width, NegPanel.height), new Color(0f, 0f, 0f, 0.25f), 28f);
            ClubDialogView.NcBox(NegPanel, NegCream, NegDark, 6f, 28f);
            float x = NegPanel.x;
            float y = NegPanel.y;
            int round = Mathf.Min(story.Round + 1, GameSession.NegotiationRounds);
            NegLabel(new Rect(x + 40f, y + 18f, 300f, 48f),
                "交渉　" + round.ToString(CultureInfo.InvariantCulture) + " / " + GameSession.NegotiationRounds.ToString(CultureInfo.InvariantCulture) + " 回目",
                34, NegDark, TextAnchor.MiddleLeft, true);
            if (autoLeft >= 0f)
                NegLabel(new Rect(x + 330f, y + 18f, 300f, 48f),
                    "AUTO：あと " + Mathf.CeilToInt(autoLeft).ToString(CultureInfo.InvariantCulture) + " 秒", 22, NegHead, TextAnchor.MiddleRight, false);

            // 選手詳細（左に出す）。開いているときは押した色のまま。
            var detail = new Rect(NegPanel.xMax - 40f - 180f, y + 18f, 180f, 48f);
            bool detailOver = detail.Contains(Event.current.mousePosition);
            ClubDialogView.NcBox(detail, detailOpen || detailOver ? NegYellow : Color.white, NegDark, 3f, 24f);
            NegLabel(detail, detailOpen ? "詳細を閉じる" : "選手詳細", 24, NegDark, TextAnchor.MiddleCenter, true);
            if (GUI.Button(detail, GUIContent.none, _negHit))
                picked = NegotiationDetailId;

            DrawNegGauge(story, y + 76f, -1f);

            // 選択肢。
            var options = session.NegotiationChoices();
            float oy = y + 214f;
            for (int i = 0; i < options.Count && i < 4; i++)
            {
                var option = options[i];
                string reason;
                bool usable = session.NegotiationUsable(option, out reason);
                var row = new Rect(NegBarX, oy, NegBarWidth, NegOptionHeight);
                bool over = usable && row.Contains(Event.current.mousePosition);
                ClubDialogView.NcBox(row, usable ? (over ? Color.white : NegRow) : NegDisabled, usable ? (over ? NegYellow : NegLine) : NegLine, usable && over ? 4f : 2f, 16f);
                NegLabel(new Rect(row.x + 24f, row.y, 360f, row.height), option.Label, 28, usable ? NegText : NegFail, TextAnchor.MiddleLeft, true);
                string effect = EffectText(option, session.NegotiationEffect(option), transfer);
                string note = usable ? option.Note : reason;
                NegLabel(new Rect(row.x + 380f, row.y + 6f, row.width - 404f, 30f), effect, 24, usable ? NegHead : NegFail, TextAnchor.MiddleRight, true);
                NegLabel(new Rect(row.x + 380f, row.y + 34f, row.width - 404f, 26f), note, 18, usable ? NegHead : NegFail, TextAnchor.MiddleRight, false);
                if (usable && GUI.Button(row, GUIContent.none, _negHit))
                    picked = option.Id;
                oy += NegOptionStride;
            }

            // このまま結果へ。
            var end = new Rect(NegPanel.center.x - 200f, NegPanel.yMax - 84f, 400f, 64f);
            bool endOver = end.Contains(Event.current.mousePosition);
            ClubDialogView.NcBox(end, endOver ? NegYellow : NegCream, NegDark, 4f, 32f);
            NegLabel(end, story.Round > 0 ? "これで結果を待つ" : "交渉せずに結果を待つ", 28, NegDark, TextAnchor.MiddleCenter, true);
            if (GUI.Button(end, GUIContent.none, _negHit))
                picked = NegotiationEndId;
            return picked;
        }

        /// <summary>「交渉中...」から結果までの、針が走るゲージ。</summary>
        void DrawNegotiationResult(ClubStory story, float time, float start, float stop)
        {
            if (story == null || !story.NegotiationDone) return;
            EnsureNegStyles();
            ClubDialogView.NcRound(new Rect(NegGaugePanel.x, NegGaugePanel.y + 8f, NegGaugePanel.width, NegGaugePanel.height), new Color(0f, 0f, 0f, 0.25f), 28f);
            ClubDialogView.NcBox(NegGaugePanel, NegCream, NegDark, 6f, 28f);
            float t = Mathf.Clamp01((time - start) / Mathf.Max(0.01f, stop - start));
            float swing = (1f - t) * (1f - t) * 0.5f * Mathf.Sin(t * 22f);
            float needle = Mathf.Clamp01((float)story.Roll + swing);
            DrawNegGauge(story, NegGaugePanel.y + 20f, needle);
        }

        /// <summary>ゲージ。左が移籍／獲得、右が残留／失敗。needle が 0 以上なら針を出す。</summary>
        void DrawNegGauge(ClubStory story, float y, float needle)
        {
            bool transfer = story.Kind == ClubStoryKind.Transfer;
            float chance = Mathf.Clamp01((float)story.Chance);
            int left = Mathf.RoundToInt(chance * 100f);
            int right = 100 - left;
            var leftColor = transfer ? NegLeave : NegSign;
            var rightColor = transfer ? NegStay : NegFail;
            string leftName = transfer ? "移籍" : "獲得";
            string rightName = transfer ? "残留" : "失敗";
            NegLabel(new Rect(NegBarX, y, 250f, 44f), leftName + " " + left.ToString(CultureInfo.InvariantCulture) + "%", 30, leftColor, TextAnchor.MiddleLeft, true);
            NegLabel(new Rect(NegBarX + NegBarWidth - 250f, y, 250f, 44f), rightName + " " + right.ToString(CultureInfo.InvariantCulture) + "%", 30, rightColor, TextAnchor.MiddleRight, true);
            int baseLeft = Mathf.RoundToInt(Mathf.Clamp01((float)story.BaseChance) * 100f);
            if (baseLeft != left)
                NegLabel(new Rect(NegBarX + 250f, y, NegBarWidth - 500f, 44f), "（最初は " + leftName + " " + baseLeft.ToString(CultureInfo.InvariantCulture) + "%）", 22, NegHead, TextAnchor.MiddleCenter, false);

            var bar = new Rect(NegBarX, y + 52f, NegBarWidth, NegBarHeight);
            ClubDialogView.NcRound(bar, rightColor, NegBarHeight * 0.5f);
            if (chance > 0f)
            {
                float w = bar.width * chance;
                var leftRect = new Rect(bar.x, bar.y, Mathf.Max(NegBarHeight, w), bar.height);
                if (chance >= 1f) ClubDialogView.NcRound(bar, leftColor, NegBarHeight * 0.5f);
                else ClubDialogView.NcRound(leftRect, leftColor, new Vector4(NegBarHeight * 0.5f, 0f, 0f, NegBarHeight * 0.5f));
            }

            // 最初の見込みの位置に細い線。
            if (baseLeft != left)
            {
                float bx = bar.x + bar.width * Mathf.Clamp01((float)story.BaseChance);
                ClubDialogView.NcRound(new Rect(bx - 2f, bar.y - 6f, 4f, bar.height + 12f), new Color(1f, 1f, 1f, 0.9f), 0f);
            }

            ClubDialogView.NcOutline(bar, NegDark, 3f, NegBarHeight * 0.5f);

            if (needle >= 0f)
            {
                float nx = bar.x + bar.width * needle;
                ClubDialogView.NcRound(new Rect(nx - 4f, bar.y - 18f, 8f, bar.height + 36f), NegDark, 4f);
                ClubDialogView.NcRound(new Rect(nx - 14f, bar.y - 30f, 28f, 20f), NegYellow, 6f);
            }
        }

        /// <summary>不満の知らせの選手名。</summary>
        static string PromisePlayerName(GameSession session)
        {
            var story = session != null ? session.CurrentStory : null;
            var player = story != null ? FindSquadPlayer(session, story.PlayerId) : null;
            return player != null && !string.IsNullOrEmpty(player.Name) ? player.Name : "選手";
        }

        static string EffectText(NegotiationOption option, int effect, bool transfer)
        {
            if (option.Cost == "send") return "移籍が決まる";
            if (option.Cost == "quit") return "獲得しない";
            if (effect == 0) return "";
            return (transfer ? "残留 +" : "獲得 +") + effect.ToString(CultureInfo.InvariantCulture) + "%";
        }

        void NegLabel(Rect rect, string text, int size, Color color, TextAnchor anchor, bool bold)
        {
            _negText.fontSize = size;
            _negText.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            _negText.alignment = anchor;
            _negText.normal.textColor = color;
            var content = new GUIContent(text ?? "");
            while (_negText.fontSize > 12 && _negText.CalcSize(content).x > rect.width)
                _negText.fontSize -= 2;
            GUI.Label(rect, content, _negText);
        }

        void EnsureNegStyles()
        {
            if (_negText != null && _negText.font == _font) return;
            _negText = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            var empty = new RectOffset(0, 0, 0, 0);
            _negHit = new GUIStyle { margin = empty, padding = empty, border = empty };
        }
    }
}
