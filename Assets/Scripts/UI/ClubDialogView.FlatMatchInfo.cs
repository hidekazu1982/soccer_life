using System;
using System.Globalization;
using System.Numerics;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 試合後の「試合開催情報」（T-111、版 2.79。Figma 529:914）。枠はクラブハウスと同じフラットデザイン。
    /// 左：今日の試合、入場者数・チケット代・収容、サポーターの増減。右：収支の内訳と合計。
    /// 右下の「次へ」・ゲージ・AUTO は GameRunner.DrawRankingChrome が描く。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        const float FmRowHeight = 96f;
        const float FmRowStride = 110f;
        static readonly Color FmPlus = Hex(0x2E7BE6);
        static readonly Color FmMinus = Hex(0xE5484D);
        static readonly Color FmMinusOnInk = Hex(0xFF8A8E); // 紺の上で読める赤
        static readonly Color FmZero = Hex(0xB8C4D4);

        /// <summary>試合開催情報。coreDelta・lightDelta はこの試合のあとのサポーターの増減。</summary>
        public void DrawPostMatchInfo(GameSession session, Fixture fixture, Club club, int coreDelta, int lightDelta, Font font)
        {
            EnsurePmStyles(font);
            DrawFlatBackdrop(FlatPosDf, FlatPosDfBand);
            bool ready = fixture != null && club != null;
            bool home = ready && fixture.Home == club;

            float hx = GameRunner.HorizontalEdgeInset;
            float vy = GameRunner.VerticalEdgeInset;
            NcRound(new Rect(-hx, -vy, GameRunner.ReferenceWidth + hx * 2f, FlatTopBarHeight + vy), FlatInk, 0f);
            DrawFlatText(new Rect(48f, 0f, 480f, FlatTopBarHeight), "試合開催情報", 38, true, Color.white, TextAnchor.MiddleLeft);
            if (!ready) return;
            string info = CompetitionLabel(session, fixture, club) + "　" + fixture.Date.ToString("MM/dd", CultureInfo.InvariantCulture)
                          + "　" + (home ? "ホームゲーム" : "アウェイゲーム");
            DrawFlatText(new Rect(900f, 0f, 970f, FlatTopBarHeight), info, 28, true, Color.white, TextAnchor.MiddleRight);

            DrawFmMatch(fixture, club, home);
            DrawFmAttendance(fixture, club, home);
            DrawFlatText(new Rect(60f, 532f, 400f, 44f), "サポーター", 28, true, Color.white, TextAnchor.MiddleLeft);
            DrawFmSupporter(new Rect(48f, 582f, 660f, 124f), "コア", club.CoreSupporters + coreDelta, coreDelta);
            DrawFmSupporter(new Rect(48f, 726f, 660f, 124f), "ライト", club.LightSupporters + lightDelta, lightDelta);
            DrawFmBalance(fixture, home);
        }

        /// <summary>今日の試合：HOME/AWAY、自クラブ、得点（PK 戦なら下に PK の得点）、相手、勝敗。</summary>
        void DrawFmMatch(Fixture fixture, Club club, bool home)
        {
            var result = fixture.Result;
            if (result == null) return;
            NcRound(new Rect(48f, 112f, 766f, 128f), Color.white, 64f);
            var tag = new Rect(74f, 154f, 104f, 44f);
            NcRound(tag, FlatInk, 22f);
            DrawFlatText(tag, home ? "HOME" : "AWAY", 22, true, Color.white, TextAnchor.MiddleCenter);

            var opponent = home ? fixture.Away : fixture.Home;
            DrawFmEmblem(new Rect(192f, 128f, 96f, 96f), club);
            DrawFmEmblem(new Rect(444f, 128f, 96f, 96f), opponent);

            int mine = home ? result.HomeGoals : result.AwayGoals;
            int theirs = home ? result.AwayGoals : result.HomeGoals;
            string score = mine.ToString(CultureInfo.InvariantCulture) + " - " + theirs.ToString(CultureInfo.InvariantCulture);
            string pk = result.PenaltyText(club);
            bool hasPk = !string.IsNullOrEmpty(pk);
            DrawFlatText(new Rect(296f, hasPk ? 124f : 134f, 140f, 84f), score, 54, true, FlatInk, TextAnchor.MiddleCenter);
            if (hasPk) DrawFlatText(new Rect(296f, 196f, 140f, 30f), pk, 24, true, FlatSub, TextAnchor.MiddleCenter);

            DrawFlatClubName(new Rect(548f, 136f, 186f, 80f), opponent != null ? opponent.Name : "", 26, 20, FlatInk);

            int outcome = result.OutcomeFor(club);
            var badge = new Rect(742f, 147f, 58f, 58f);
            NcRound(badge, outcome > 0 ? FlatPosGk : outcome < 0 ? FlatPosDf : FsDraw, 29f);
            DrawFlatText(badge, outcome > 0 ? "勝" : outcome < 0 ? "負" : "分", 28, true, Color.white, TextAnchor.MiddleCenter);
        }

        /// <summary>クラブの名前。1 行だと minOneLine より小さくなる長い名前は、「・」のあとで 2 行に分ける。</summary>
        void DrawFlatClubName(Rect rect, string name, int size, int minOneLine, Color color)
        {
            name = name ?? "";
            int dot = name.IndexOf('・');
            if (dot <= 0 || dot >= name.Length - 1 || MeasureFitSize(name, rect.width, size, 12, true) >= minOneLine)
            {
                DrawFlatText(rect, name, size, true, color, TextAnchor.MiddleLeft);
                return;
            }

            string first = name.Substring(0, dot + 1);
            string second = name.Substring(dot + 1);
            int two = Mathf.Min(MeasureFitSize(first, rect.width, size - 2, 12, true), MeasureFitSize(second, rect.width, size - 2, 12, true));
            float line = two * 1.3f;
            DrawFlatTextRaw(new Rect(rect.x, rect.center.y - line, rect.width, line), first, two, true, color, TextAnchor.MiddleLeft);
            DrawFlatTextRaw(new Rect(rect.x, rect.center.y, rect.width, line), second, two, true, color, TextAnchor.MiddleLeft);
        }

        void DrawFmEmblem(Rect box, Club club)
        {
            if (club != null) DrawFitEmblem(box, box.width - 4f, EmblemOf(club), club.EmblemIndex - 1);
        }

        void DrawFmAttendance(Fixture fixture, Club club, bool home)
        {
            NcRound(new Rect(48f, 264f, 734f, 250f), Color.white, 40f);
            if (!home || fixture.StadiumCapacity <= 0)
            {
                DrawFlatWrappedText(new Rect(84f, 284f, 662f, 210f), "アウェイの試合なので、入場者と入場料はありません。", 28, 20, true, FlatSub);
                return;
            }

            DrawFlatText(new Rect(84f, 284f, 300f, 40f), "入場者数", 26, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(446f, 284f, 300f, 40f), "チケット代", 26, true, FlatSub, TextAnchor.MiddleRight);
            string attendance = fixture.Attendance.ToString("N0", CultureInfo.InvariantCulture);
            int size = MeasureFitSize(attendance, 370f, 80, 40, true);
            float width = MeasureFlatWidth(attendance, size, true);
            DrawFlatTextRaw(new Rect(84f, 326f, width + 4f, 100f), attendance, size, true, FlatInk, TextAnchor.MiddleLeft);
            DrawFlatTextRaw(new Rect(84f + width + 6f, 362f, 50f, 60f), "人", 36, true, FlatInk, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(510f, 338f, 236f, 76f), club.TicketPrice.ToString("N0", CultureInfo.InvariantCulture) + "円", 44, true, FlatInk, TextAnchor.MiddleRight);

            float rate = Mathf.Clamp01(fixture.Attendance / (float)fixture.StadiumCapacity);
            var bar = new Rect(84f, 432f, 662f, 24f);
            NcRound(bar, FlatTrack, 12f);
            if (rate > 0f) NcRound(new Rect(bar.x, bar.y, Mathf.Max(24f, bar.width * rate), bar.height), FlatYellow, 12f);
            DrawFlatText(new Rect(84f, 462f, 380f, 42f), "収容 " + fixture.StadiumCapacity.ToString("N0", CultureInfo.InvariantCulture) + "人", 24, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(476f, 462f, 270f, 42f), "収容率 " + (rate * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", 26, true, FlatInk, TextAnchor.MiddleRight);
        }

        void DrawFmSupporter(Rect row, string label, int count, int delta)
        {
            NcRound(row, Color.white, row.height * 0.5f);
            var pill = new Rect(row.x + 14f, row.y + 14f, 176f, row.height - 28f);
            NcRound(pill, FlatInk, pill.height * 0.5f);
            DrawFlatText(pill, label, 30, true, FlatYellow, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(row.x + 200f, row.y, 214f, row.height), Math.Max(0, count).ToString("N0", CultureInfo.InvariantCulture), 48, true, FlatInk, TextAnchor.MiddleRight);
            DrawFlatTextRaw(new Rect(row.x + 418f, row.y + 8f, 34f, row.height), "人", 28, true, FlatInk, TextAnchor.MiddleLeft);
            string text = delta > 0 ? "▲ " + delta.ToString("N0", CultureInfo.InvariantCulture)
                : delta < 0 ? "▼ " + (-delta).ToString("N0", CultureInfo.InvariantCulture)
                : "± 0";
            DrawFlatText(new Rect(row.x + 456f, row.y, row.width - 492f, row.height), text, 34, true,
                delta > 0 ? FmPlus : delta < 0 ? FmMinus : FlatSub, TextAnchor.MiddleRight);
        }

        /// <summary>右の「収支」。アウェイは出場給と勝利給だけ。いちばん下に合計。</summary>
        void DrawFmBalance(Fixture fixture, bool home)
        {
            var appearance = home ? fixture.HomeAppearancePaid : fixture.AwayAppearancePaid;
            var win = home ? fixture.HomeWinPaid : fixture.AwayWinPaid;
            DrawFlatText(new Rect(916f, 98f, 400f, 46f), "収支", 28, true, FlatInk, TextAnchor.MiddleLeft);
            float y = 148f;
            BigInteger net;
            if (home)
            {
                y = DrawFmMoney(y, "入場料", fixture.GateIncome);
                y = DrawFmMoney(y, "広告費", -fixture.AdvertisingSpent);
                float operating = y;
                y = DrawFmMoney(y, "運営費", -fixture.OperatingPaid);
                bool shortage = fixture.OperatingPaid < fixture.OperatingRequired;
                string need = "必要 " + MoneyText.Format(BigInteger.Abs(fixture.OperatingRequired));
                var note = new Rect(1116f, operating, 320f, FmRowHeight);
                if (shortage)
                {
                    DrawFlatText(new Rect(note.x, note.y + 12f, note.width, 36f), need, 24, true, FlatDangerText, TextAnchor.MiddleLeft);
                    DrawFlatText(new Rect(note.x, note.y + 48f, note.width, 36f), "不足：サポーターが減ります", 24, true, FlatDangerText, TextAnchor.MiddleLeft);
                }
                else DrawFlatText(note, need, 24, true, FlatSub, TextAnchor.MiddleLeft);

                y = DrawFmMoney(y, "出場給", -appearance);
                DrawFmMoney(y, "勝利給", -win);
                net = fixture.GateIncome - fixture.AdvertisingSpent - fixture.OperatingPaid - appearance - win;
            }
            else
            {
                y = DrawFmMoney(y, "出場給", -appearance);
                DrawFmMoney(y, "勝利給", -win);
                net = -appearance - win;
            }

            NcRound(new Rect(860f, 712f, 1004f, 150f), FlatInk, 75f);
            DrawFlatText(new Rect(916f, 712f, 160f, 150f), "収支", 42, true, FlatYellow, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(1090f, 712f, 720f, 150f), SignedMoney(net, true), 72, true, net < 0 ? FmMinusOnInk : Color.white, TextAnchor.MiddleRight);
        }

        /// <summary>収支の 1 行（増える額は青の＋、減る額は赤の−、0 は灰色の点）。次の行の y を返す。</summary>
        float DrawFmMoney(float y, string label, BigInteger value)
        {
            NcRound(new Rect(900f, y, 964f, FmRowHeight), Color.white, FmRowHeight * 0.5f);
            var disc = new Rect(916f, y + 18f, 60f, 60f);
            NcRound(disc, value > 0 ? FmPlus : value < 0 ? FmMinus : FmZero, 30f);
            if (value == 0) NcRound(new Rect(disc.center.x - 5f, disc.center.y - 5f, 10f, 10f), Color.white, 5f);
            else
            {
                NcRound(new Rect(disc.center.x - 14f, disc.center.y - 4f, 28f, 8f), Color.white, 4f);
                if (value > 0) NcRound(new Rect(disc.center.x - 4f, disc.center.y - 14f, 8f, 28f), Color.white, 4f);
            }

            DrawFlatText(new Rect(998f, y, 112f, FmRowHeight), label, 32, true, FlatInk, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(1442f, y, 380f, FmRowHeight), SignedMoney(value, true), 44, true,
                value > 0 ? FmPlus : value < 0 ? FmMinus : FlatSub, TextAnchor.MiddleRight);
            return y + FmRowStride;
        }
    }
}
