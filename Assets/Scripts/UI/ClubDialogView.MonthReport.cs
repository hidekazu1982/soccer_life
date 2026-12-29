using System.Globalization;
using System.Numerics;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Economy;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 月初の収支報告（版 2.81 からフラットデザイン。枠は試合開催情報と同じ）。
    /// 左：何月の収支か、収支の合計、収入と支出の大きさ比べ、資金。右：収入 6 項目と支出 7 項目、いちばん下にそれぞれの合計。
    /// 右下の「次へ」・ゲージ・AUTO は GameRunner.DrawMonthReportChrome が描く。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        const float MrRowHeight = 78f;
        const float MrRowStride = 88f;
        const float MrColumnWidth = 480f;

        public void DrawMonthReport(GameSession session, MonthLedger report, Font font)
        {
            EnsurePmStyles(font);
            DrawFlatBackdrop(FlatFrontSlab, FlatFrontBand);
            DrawFlatPlainBar("収支報告", session != null ? "リーグLV" + session.LeagueLevel.ToString(CultureInfo.InvariantCulture) : "");
            if (report == null) return;

            DrawFlatText(new Rect(56f, 112f, 700f, 76f),
                report.Year.ToString(CultureInfo.InvariantCulture) + "年 " + report.Month.ToString(CultureInfo.InvariantCulture) + "月", 54, true, Color.white, TextAnchor.MiddleLeft);

            var balance = new Rect(48f, 208f, 756f, 196f);
            NcRound(balance, Color.white, 48f);
            DrawFlatText(new Rect(balance.x + 40f, balance.y + 20f, 400f, 44f), "この月の収支", 28, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(balance.x + 40f, balance.y + 66f, balance.width - 80f, 110f), SignedMoney(report.Balance, true), 80, true,
                report.Balance < 0 ? FmMinus : report.Balance > 0 ? FmPlus : FlatInk, TextAnchor.MiddleRight);

            var compare = new Rect(48f, 428f, 716f, 256f);
            NcRound(compare, Color.white, 48f);
            var most = BigInteger.Max(BigInteger.One, BigInteger.Max(report.Income, report.Expense));
            DrawMrBar(new Rect(compare.x + 40f, compare.y + 24f, compare.width - 80f, 96f), "収入", report.Income, most, FmPlus);
            DrawMrBar(new Rect(compare.x + 40f, compare.y + 134f, compare.width - 80f, 96f), "支出", report.Expense, most, FmMinus);

            var coins = new Rect(48f, 708f, 670f, 124f);
            NcRound(coins, FlatInk, 62f);
            DrawFlatText(new Rect(coins.x + 48f, coins.y, 140f, coins.height), "資金", 34, true, FlatYellow, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(coins.x + 190f, coins.y, coins.width - 238f, coins.height), MoneyText.Format(report.Coins), 52, true, Color.white, TextAnchor.MiddleRight);
            DrawFlatText(new Rect(60f, 852f, 640f, 44f), "毎月1日に、前の月をお知らせします", 24, true, Color.white, TextAnchor.MiddleLeft);

            DrawMrColumn(892f, "収入", FmPlus, report.Income, new[]
            {
                new MrLine("スポンサー料", report.Sponsor),
                new MrLine("グッズ売上", report.Goods),
                new MrLine("入場料", report.Gate),
                new MrLine("放映権料", report.Broadcast),
                new MrLine("賞金", report.Prize),
                new MrLine("その他", report.Other)
            }, 1);
            DrawMrColumn(1392f, "支出", FmMinus, report.Expense, new[]
            {
                new MrLine("運営費", report.Operating),
                new MrLine("広告費", report.Advertising),
                new MrLine("育成費", report.Development),
                new MrLine("施設強化", report.Facilities),
                new MrLine("年俸", report.SquadWages),
                new MrLine("フロント年俸", report.FrontWages),
                new MrLine("強化費", report.Reinforcement)
            }, -1);
        }

        struct MrLine
        {
            public readonly string Label;
            public readonly BigInteger Amount;

            public MrLine(string label, BigInteger amount)
            {
                Label = label;
                Amount = amount;
            }
        }

        void DrawMrBar(Rect area, string label, BigInteger value, BigInteger most, Color color)
        {
            DrawFlatText(new Rect(area.x, area.y, 160f, 50f), label, 28, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(area.x + 160f, area.y, area.width - 160f, 50f), MoneyText.Format(value), 36, true, FlatInk, TextAnchor.MiddleRight);
            var bar = new Rect(area.x, area.y + 58f, area.width, 24f);
            NcRound(bar, FlatTrack, 12f);
            float rate = Mathf.Clamp01((float)((double)value / (double)most));
            if (rate > 0f) NcRound(new Rect(bar.x, bar.y, Mathf.Max(24f, bar.width * rate), bar.height), color, 12f);
        }

        void DrawMrColumn(float x, string title, Color color, BigInteger total, MrLine[] lines, int sign)
        {
            var head = new Rect(x, 108f, 150f, 52f);
            NcRound(head, color, 26f);
            DrawFlatText(head, title, 28, true, Color.white, TextAnchor.MiddleCenter);
            float y = 176f;
            for (int i = 0; i < lines.Length; i++, y += MrRowStride)
            {
                var row = new Rect(x, y, MrColumnWidth, MrRowHeight);
                NcRound(row, Color.white, MrRowHeight * 0.5f);
                DrawFlatText(new Rect(row.x + 32f, row.y, 176f, row.height), lines[i].Label, 26, true, FlatInk, TextAnchor.MiddleLeft);
                DrawFlatText(new Rect(row.x + 212f, row.y, row.width - 244f, row.height), SignedMoney(lines[i].Amount * sign, true), 30, true,
                    lines[i].Amount == 0 ? FlatSub : color, TextAnchor.MiddleRight);
            }

            var sum = new Rect(x, 806f, MrColumnWidth, 104f);
            NcRound(sum, FlatInk, 52f);
            DrawFlatText(new Rect(sum.x + 36f, sum.y, 120f, sum.height), "合計", 30, true, FlatYellow, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(sum.x + 156f, sum.y, sum.width - 192f, sum.height), SignedMoney(total * sign, true), 42, true, Color.white, TextAnchor.MiddleRight);
        }
    }
}
