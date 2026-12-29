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

        // 選択肢の枠は右（GM 側）に出し、左の選手にかぶらないようにする。
        static readonly Rect NegPanel = new Rect(960f, 118f, 912f, 668f);
        // 結果を待つ間のゲージの札は、2 人の頭にかからないように画面の上へ寄せる。
        static readonly Rect NegResultPanel = new Rect(440f, 10f, 1040f, 168f);

        static readonly Color NegLeave = ClubDialogView.FlatPosGk;
        static readonly Color NegStay = ClubDialogView.FlatPosDf;
        static readonly Color NegSign = ClubDialogView.FlatPosFw;
        static readonly Color NegFail = ClubDialogView.Hex(0x8A97AD);
        static readonly Color NegDisabled = ClubDialogView.Hex(0xF4F7F9);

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
            bool transfer = story.Kind == ClubStoryKind.Transfer;
            string picked = null;
            var ink = ClubDialogView.FlatInk;
            var sub = ClubDialogView.FlatSub;

            FlatParts.Fill(NegPanel, Color.white, 44f);
            float x = NegPanel.x + 36f;
            float width = NegPanel.width - 72f;
            float y = NegPanel.y + 28f;
            int round = Mathf.Min(story.Round + 1, GameSession.NegotiationRounds);
            var head = new Rect(x, y, 330f, 60f);
            FlatParts.Fill(head, ink, 30f);
            FlatParts.Text(new Rect(head.x + 24f, head.y, head.width - 48f, head.height),
                "交渉 " + round.ToString(CultureInfo.InvariantCulture) + " / " + GameSession.NegotiationRounds.ToString(CultureInfo.InvariantCulture) + " 回目",
                30, ClubDialogView.FlatYellow, TextAnchor.MiddleCenter);
            if (autoLeft >= 0f)
                FlatParts.Text(new Rect(x + 346f, y, 236f, 60f), "AUTO あと" + Mathf.CeilToInt(autoLeft).ToString(CultureInfo.InvariantCulture) + "秒", 24, sub, TextAnchor.MiddleLeft);

            // 選手詳細（左に出す）。開いているときは押した色のまま。
            if (FlatParts.Button(new Rect(x + width - 240f, y, 240f, 60f), detailOpen ? "詳細を閉じる" : "選手の詳細", 26,
                    detailOpen ? ClubDialogView.FlatYellow : ClubDialogView.FlatRightBg, ink))
                picked = NegotiationDetailId;

            DrawNegGauge(story, new Rect(x, y + 78f, width, 100f), -1f, ink);

            // 選択肢
            var options = session.NegotiationChoices();
            float oy = y + 196f;
            for (int i = 0; i < options.Count && i < 4; i++)
            {
                var option = options[i];
                string reason;
                bool usable = session.NegotiationUsable(option, out reason);
                var row = new Rect(x, oy, width, 72f);
                FlatParts.Fill(row, usable ? ClubDialogView.FlatRightBg : NegDisabled, 36f);
                FlatParts.Text(new Rect(row.x + 32f, row.y, 262f, row.height), option.Label, 30, usable ? ink : NegFail, TextAnchor.MiddleLeft);
                string effect = EffectText(option, session.NegotiationEffect(option), transfer);
                string note = usable ? option.Note : reason;
                if (note == effect) note = null;
                bool two = !string.IsNullOrEmpty(effect) && !string.IsNullOrEmpty(note);
                if (!string.IsNullOrEmpty(effect))
                    FlatParts.Text(new Rect(row.x + 300f, row.y + (two ? 4f : 0f), row.width - 332f, two ? 38f : row.height), effect, 26, usable ? ink : NegFail, TextAnchor.MiddleRight);
                if (!string.IsNullOrEmpty(note))
                    FlatParts.Text(new Rect(row.x + 300f, row.y + (two ? 38f : 0f), row.width - 332f, two ? 28f : row.height), note, 20, usable ? sub : NegFail, TextAnchor.MiddleRight);
                if (usable && GUI.Button(row, GUIContent.none, FlatParts.Hit))
                    picked = option.Id;
                oy += 82f;
            }

            // このまま結果へ
            if (FlatParts.Button(new Rect(NegPanel.center.x - 230f, NegPanel.yMax - 92f, 460f, 68f),
                    story.Round > 0 ? "これで結果を待つ" : "交渉せずに結果を待つ", 30, ClubDialogView.FlatYellow, ink))
                picked = NegotiationEndId;
            return picked;
        }

        /// <summary>「交渉中...」から結果までの、針が走るゲージ。題字も同じ札の中に出す。</summary>
        void DrawNegotiationResult(ClubStory story, float time, float start, float stop)
        {
            if (story == null || !story.NegotiationDone) return;
            FlatParts.Fill(NegResultPanel, ClubDialogView.FlatInk, 48f);
            FlatParts.Text(new Rect(NegResultPanel.x + 40f, NegResultPanel.y + 6f, NegResultPanel.width - 80f, 56f),
                string.IsNullOrEmpty(_gaugeTitle) ? "交渉中..." : _gaugeTitle, 42, ClubDialogView.FlatYellow, TextAnchor.MiddleCenter);
            float t = Mathf.Clamp01((time - start) / Mathf.Max(0.01f, stop - start));
            float swing = (1f - t) * (1f - t) * 0.5f * Mathf.Sin(t * 22f);
            float needle = Mathf.Clamp01((float)story.Roll + swing);
            DrawNegGauge(story, new Rect(NegResultPanel.x + 48f, NegResultPanel.y + 60f, NegResultPanel.width - 96f, 94f), needle, Color.white);
        }

        /// <summary>
        /// ゲージ。左が移籍／獲得、右が残留／失敗。上の段に見込み、下の段に帯。最初の見込みは帯の細い線で示す。
        /// needle が 0 以上なら針を出す（文には重ならない）。
        /// </summary>
        void DrawNegGauge(ClubStory story, Rect area, float needle, Color text)
        {
            bool transfer = story.Kind == ClubStoryKind.Transfer;
            float chance = Mathf.Clamp01((float)story.Chance);
            int left = Mathf.RoundToInt(chance * 100f);
            var leftColor = transfer ? NegLeave : NegSign;
            var rightColor = transfer ? NegStay : NegFail;
            string leftName = transfer ? "移籍" : "獲得";
            string rightName = transfer ? "残留" : "失敗";
            FlatParts.Text(new Rect(area.x + 6f, area.y, 260f, 44f), leftName + " " + left.ToString(CultureInfo.InvariantCulture) + "%", 32, text, TextAnchor.MiddleLeft);
            FlatParts.Text(new Rect(area.xMax - 266f, area.y, 260f, 44f), rightName + " " + (100 - left).ToString(CultureInfo.InvariantCulture) + "%", 32, text, TextAnchor.MiddleRight);
            int baseLeft = Mathf.RoundToInt(Mathf.Clamp01((float)story.BaseChance) * 100f);
            if (baseLeft != left && needle < 0f)
                FlatParts.Text(new Rect(area.x + 270f, area.y, area.width - 540f, 44f), "最初は " + leftName + " " + baseLeft.ToString(CultureInfo.InvariantCulture) + "%", 22, text, TextAnchor.MiddleCenter);

            const float height = 36f;
            var bar = new Rect(area.x, area.y + 52f, area.width, height);
            FlatParts.Fill(bar, chance >= 1f ? leftColor : rightColor, height * 0.5f);
            if (chance > 0f && chance < 1f)
                ClubDialogView.NcRound(new Rect(bar.x, bar.y, Mathf.Max(height, bar.width * chance), bar.height), leftColor, new Vector4(height * 0.5f, 0f, 0f, height * 0.5f));
            if (baseLeft != left)
                FlatParts.Fill(new Rect(bar.x + bar.width * Mathf.Clamp01((float)story.BaseChance) - 2f, bar.y, 4f, bar.height), new Color(1f, 1f, 1f, 0.9f), 0f);

            if (needle < 0f) return;
            float nx = Mathf.Clamp(bar.x + bar.width * needle, bar.x + 6f, bar.xMax - 6f);
            FlatParts.Fill(new Rect(nx - 9f, bar.y - 9f, 18f, bar.height + 18f), Color.white, 9f);
            FlatParts.Fill(new Rect(nx - 5f, bar.y - 5f, 10f, bar.height + 10f), ClubDialogView.FlatYellow, 5f);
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
    }
}
