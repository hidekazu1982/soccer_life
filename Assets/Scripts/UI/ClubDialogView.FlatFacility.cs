using System;
using System.Globalization;
using BigInteger = System.Numerics.BigInteger;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// クラブハウスの施設タブ（フラットデザイン。T-086）。
    /// スタジアム・練習場・トレーニング室・クラブハウスの 4 施設を表示する。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        static readonly FacilityKind[] FlatFacilityOrder =
        {
            FacilityKind.Stadium,
            FacilityKind.TrainingGround,
            FacilityKind.TrainingFacility,
            FacilityKind.Clubhouse
        };

        // 施設ごとの面の色と帯の色
        static readonly Color FlatColorStadium = Hex(0x2E7BE6);
        static readonly Color FlatBandStadium = Hex(0x4A91F2);
        static readonly Color FlatColorGround = Hex(0x35A853);
        static readonly Color FlatBandGround = Hex(0x52BE6E);
        static readonly Color FlatColorGym = Hex(0xF07B3F);
        static readonly Color FlatBandGym = Hex(0xF49766);
        static readonly Color FlatColorClubhouse = Hex(0x8A5CD6);
        static readonly Color FlatBandClubhouse = Hex(0xA47DE2);

        // 次の LV の計算で、実際の施設の LV を書き換えずに既存の計算関数を呼ぶための一時クラブ
        static readonly Club FlatFacilityProbe = new Club { Facilities = new ClubFacilities() };

        readonly Texture2D[,] _facilityTextures = new Texture2D[4, 3];
        bool _facilityTexturesLoaded;
        FacilityKind _flatFacilitySelected = FacilityKind.Stadium;

        void ResetFlatFacility()
        {
            _flatFacilitySelected = FacilityKind.Stadium;
        }

        void EnsureFacilityTextures()
        {
            if (_facilityTexturesLoaded) return;
            _facilityTexturesLoaded = true;
            string[] prefixes = { "fac_stadium_", "fac_ground_", "fac_gym_", "fac_clubhouse_" };
            for (int i = 0; i < prefixes.Length; i++)
            {
                for (int stage = 1; stage <= 3; stage++)
                    _facilityTextures[i, stage - 1] = Resources.Load<Texture2D>("Facility/" + prefixes[i] + stage.ToString(CultureInfo.InvariantCulture));
            }
        }

        Texture2D FacilityTextureFor(FacilityKind kind, int stage)
        {
            EnsureFacilityTextures();
            int idx = FacilityOrderIndex(kind);
            int s = Mathf.Clamp(stage, 1, 3) - 1;
            return _facilityTextures[idx, s];
        }

        static int FacilityOrderIndex(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium: return 0;
                case FacilityKind.TrainingGround: return 1;
                case FacilityKind.TrainingFacility: return 2;
                default: return 3;
            }
        }

        static string FlatFacilityTitle(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium: return "スタジアム";
                case FacilityKind.TrainingGround: return "練習場";
                case FacilityKind.TrainingFacility: return "トレーニング室";
                default: return "クラブハウス";
            }
        }

        static void FlatFacilityColors(FacilityKind kind, out Color slab, out Color band)
        {
            switch (kind)
            {
                case FacilityKind.Stadium:
                    slab = FlatColorStadium;
                    band = FlatBandStadium;
                    return;
                case FacilityKind.TrainingGround:
                    slab = FlatColorGround;
                    band = FlatBandGround;
                    return;
                case FacilityKind.TrainingFacility:
                    slab = FlatColorGym;
                    band = FlatBandGym;
                    return;
                default:
                    slab = FlatColorClubhouse;
                    band = FlatBandClubhouse;
                    return;
            }
        }

        void DrawFlatFacility(GameSession session, Club club)
        {
            EnsureFlatResources();
            EnsureFacilityTextures();

            Color slabColor;
            Color bandColor;
            FlatFacilityColors(_flatFacilitySelected, out slabColor, out bandColor);

            DrawFlatBackdrop(slabColor, bandColor);

            if (club != null && club.Facilities != null)
            {
                DrawFlatFacilityLeft(club, _flatFacilitySelected, slabColor);
                DrawFlatFacilityList(club);
                DrawFlatFacilityNextWindow(club, _flatFacilitySelected);
            }

            if (session != null && session.GameOver)
            {
                DrawFlatText(new Rect(820f, 94f, 1044f, 28f), "資金ショートのためゲームオーバーです。", 22, true, Hex(0xD2432F), TextAnchor.MiddleCenter);
            }

            // 上の帯（タブ・✕）は最後に描いて押しやすくする
            DrawFlatTopBar("クラブハウス", club, true);
        }

        void DrawFlatFacilityLeft(Club club, FacilityKind kind, Color slabColor)
        {
            var facility = club.Facilities.Get(kind);
            if (facility == null) return;
            int level = facility.Level;
            int stage = Facility.AppearanceStage(kind, level);

            // 名前 (56, 120, 60px 白)
            DrawFlatText(new Rect(56f, 120f, 740f, 74f), FlatFacilityTitle(kind), 60, true, Color.white, TextAnchor.MiddleLeft);

            // LV (56, 212, 176×64、#22304A)
            var lvRect = new Rect(56f, 212f, 176f, 64f);
            NcRound(lvRect, FlatInk, 32f);
            DrawFlatTextRaw(new Rect(lvRect.x + 24f, lvRect.y, 44f, lvRect.height), "LV", 24, true, FlatYellow, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(lvRect.x + 64f, lvRect.y, lvRect.width - 88f, lvRect.height), level.ToString(CultureInfo.InvariantCulture), 38, true, Color.white, TextAnchor.MiddleRight);

            // 見た目の段階 (248, 212, 270×64、白。丸 3 つのうち今の段階まで黄色)
            var stageRect = new Rect(248f, 212f, 270f, 64f);
            NcRound(stageRect, Color.white, 32f);
            DrawFlatTextRaw(new Rect(stageRect.x + 24f, stageRect.y, 92f, stageRect.height), "見た目", 24, true, FlatSub, TextAnchor.MiddleLeft);
            const float DotSize = 28f;
            const float DotStep = 38f;
            float dotX = stageRect.x + 128f;
            float dotY = stageRect.y + (stageRect.height - DotSize) * 0.5f;
            for (int i = 0; i < 3; i++)
                NcRound(new Rect(dotX + i * DotStep, dotY, DotSize, DotSize), i < stage ? FlatYellow : FlatTrack, DotSize * 0.5f);

            // 絵 (30, 300, 780×488、縦横の比を保つ)
            var tex = FacilityTextureFor(kind, stage);
            if (tex != null)
                GUI.DrawTexture(new Rect(30f, 300f, 780f, 488f), tex, ScaleMode.ScaleToFit, true);

            // 今の効果 (56, 812, 640×108、白)
            var effRect = new Rect(56f, 812f, 640f, 108f);
            NcRound(effRect, Color.white, 32f);
            string effLabel = FacilityEffectHeading(kind);
            string effValue = FacilityCurrentValue(club, kind);
            DrawFlatText(new Rect(effRect.x + 32f, effRect.y, 320f, effRect.height), effLabel, 26, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(effRect.x + 310f, effRect.y, effRect.width - 342f, effRect.height), effValue, 44, true, FlatInk, TextAnchor.MiddleRight);

            // 次に見た目が変わる LV と「あと N」(56, 936, 610×96、面を少し暗くした色)
            var nextStageRect = new Rect(56f, 936f, 610f, 96f);
            NcRound(nextStageRect, DarkenFlat(slabColor, 0.78f), 32f);
            int nextAppearance = Facility.NextAppearanceLevel(kind, level);
            if (nextAppearance > 0)
            {
                int remain = Math.Max(1, nextAppearance - level);
                DrawFlatText(new Rect(nextStageRect.x + 32f, nextStageRect.y, 380f, nextStageRect.height),
                    "LV" + nextAppearance.ToString(CultureInfo.InvariantCulture) + "で 見た目が変わる", 26, true, Color.white, TextAnchor.MiddleLeft);
                DrawFlatText(new Rect(nextStageRect.x + 400f, nextStageRect.y, nextStageRect.width - 432f, nextStageRect.height),
                    "あと" + remain.ToString(CultureInfo.InvariantCulture), 34, true, FlatYellow, TextAnchor.MiddleRight);
            }
            else
            {
                DrawFlatText(new Rect(nextStageRect.x + 32f, nextStageRect.y, nextStageRect.width - 64f, nextStageRect.height),
                    "いちばん大きな姿です", 26, true, Color.white, TextAnchor.MiddleCenter);
            }
        }

        void DrawFlatFacilityList(Club club)
        {
            for (int i = 0; i < FlatFacilityOrder.Length; i++)
            {
                var kind = FlatFacilityOrder[i];
                var facility = club.Facilities.Get(kind);
                if (facility == null) continue;

                bool selected = kind == _flatFacilitySelected;
                float y = 128f + i * 150f;
                var rowRect = selected
                    ? new Rect(868f, y, 996f, 134f)
                    : new Rect(900f, y, 964f, 134f);

                NcRound(rowRect, selected ? FlatInk : Color.white, 67f);

                if (selected && _flatArrow != null)
                {
                    var prev = GUI.color;
                    GUI.color = FlatYellow;
                    GUI.DrawTexture(new Rect(888f, y + 49f, 24f, 36f), _flatArrow, ScaleMode.ScaleToFit, true);
                    GUI.color = prev;
                }

                // 絵の台（176×112、角丸 56、施設の色）
                Color facColor;
                Color unusedBand;
                FlatFacilityColors(kind, out facColor, out unusedBand);
                float thumbX = selected ? 928f : 914f;
                var thumbRect = new Rect(thumbX, y + 11f, 176f, 112f);
                NcRound(thumbRect, facColor, 56f);

                int stage = Facility.AppearanceStage(kind, facility.Level);
                var tex = FacilityTextureFor(kind, stage);
                if (tex != null)
                {
                    var inner = new Rect(thumbRect.x + 12f, thumbRect.y + 4f, thumbRect.width - 24f, thumbRect.height - 8f);
                    GUI.DrawTexture(inner, tex, ScaleMode.ScaleToFit, true);
                }

                // テキスト＆LV＆ゲージ
                float tx = thumbRect.xMax + 26f;
                float rightEdge = 1824f;
                int cap = FrontLevelCap.FacilityCap(club, facility);
                int lv = facility.Level;

                // 名前 34px と 効果 22px
                DrawFlatText(new Rect(tx, y + 16f, 410f, 44f), FlatFacilityTitle(kind), 34, true, selected ? Color.white : FlatInk, TextAnchor.MiddleLeft);
                DrawFlatText(new Rect(tx, y + 60f, 430f, 30f), FacilityRowSummary(club, kind), 22, false, selected ? FlatNavSub : FlatSub, TextAnchor.MiddleLeft);

                // LV 42px と 上限 N
                var capRect = new Rect(rightEdge - 148f, y + 24f, 148f, 40f);
                DrawFlatText(capRect, "上限 " + cap.ToString(CultureInfo.InvariantCulture), 22, true, selected ? FlatNavSub : FlatSub, TextAnchor.MiddleRight);

                var lvNumRect = new Rect(rightEdge - 270f, y + 14f, 116f, 54f);
                DrawFlatText(lvNumRect, lv.ToString(CultureInfo.InvariantCulture), 42, true, selected ? Color.white : FlatInk, TextAnchor.MiddleRight);
                float lvNumW = MeasureFlatWidth(lv.ToString(CultureInfo.InvariantCulture),
                    MeasureFitSize(lv.ToString(CultureInfo.InvariantCulture), lvNumRect.width, 42, 16, true), true);
                DrawFlatTextRaw(new Rect(lvNumRect.xMax - lvNumW - 50f, y + 24f, 42f, 40f), "LV", 22, true, selected ? FlatYellow : FlatSub, TextAnchor.MiddleRight);

                // ゲージ（LV ÷ 上限）
                var barRect = new Rect(tx, y + 98f, rightEdge - tx, 16f);
                NcRound(barRect, selected ? FlatTabOff : FlatTrack, 8f);
                float ratio = cap > 0 ? Mathf.Clamp01(lv / (float)cap) : 1f;
                float fillW = Mathf.Max(ratio > 0f ? 16f : 0f, barRect.width * ratio);
                if (fillW > 0f)
                    NcRound(new Rect(barRect.x, barRect.y, Mathf.Min(barRect.width, fillW), barRect.height), selected ? FlatYellow : facColor, 8f);

                if (GUI.Button(rowRect, GUIContent.none, _hit))
                    _flatFacilitySelected = kind;
            }
        }

        void DrawFlatFacilityNextWindow(Club club, FacilityKind kind)
        {
            var facility = club.Facilities.Get(kind);
            if (facility == null) return;

            // 説明の窓 (820, 744, 1044×292、白、線 #22304A の 6、角丸 40)
            var winRect = new Rect(820f, 744f, 1044f, 292f);
            NcBox(winRect, Color.white, FlatInk, 6f, 40f);

            DrawFlatTextRaw(new Rect(860f, 766f, 400f, 36f), "次のレベルにすると", 24, true, FlatSub, TextAnchor.MiddleLeft);

            int lv = facility.Level;
            int cap = FrontLevelCap.FacilityCap(club, facility);
            if (lv < cap)
            {
                int nextLv = lv + 1;
                var lvPill = new Rect(860f, 814f, 134f, 58f);
                NcRound(lvPill, FlatInk, 29f);
                DrawFlatText(new Rect(lvPill.x + 8f, lvPill.y, lvPill.width - 16f, lvPill.height),
                    "LV" + nextLv.ToString(CultureInfo.InvariantCulture), 28, true, FlatYellow, TextAnchor.MiddleCenter);

                // 効果 今 → 次（次は #E2562B）と 費用（9999億円・収容 100,000 でも重ならないレイアウト）
                string shortHead = FacilityShortHeading(kind);
                string curVal = FacilityNowShort(club, kind);
                string nxtVal = FacilityNextValue(club, kind, nextLv);
                string costStr = MoneyText.Format(facility.NextUpgradeCost());

                // 費用エリア（右寄せ、右端 1824、最大幅 312）
                const float CostRight = 1824f;
                const float CostBoxW = 240f;
                int costSize = MeasureFitSize(costStr, CostBoxW, 38, 18, true);
                float costW = MeasureFlatWidth(costStr, costSize, true);
                DrawFlatTextRaw(new Rect(CostRight - CostBoxW, 812f, CostBoxW, 62f), costStr, costSize, true, FlatInk, TextAnchor.MiddleRight);
                float costLabelRight = CostRight - costW - 14f;
                DrawFlatTextRaw(new Rect(costLabelRight - 64f, 814f, 64f, 58f), "費用", 24, true, FlatSub, TextAnchor.MiddleRight);

                // 効果エリア（lvPill の右 1012 〜 費用ラベルの左 - 20）
                float effLeft = 1012f;
                float effRight = Mathf.Max(effLeft + 200f, costLabelRight - 72f);
                DrawFlatNextEffectLine(new Rect(effLeft, 812f, effRight - effLeft, 62f), shortHead, curVal, nxtVal);
            }
            else
            {
                string capMsg = kind == FacilityKind.Stadium && lv >= Facility.StadiumMaxLevel
                    ? "これ以上は上がりません。"
                    : "いまの上限です。リーグLVが上がると、もっと上げられます。";
                DrawFlatText(new Rect(860f, 814f, 964f, 60f), capMsg, 28, true, FlatInk, TextAnchor.MiddleLeft);
            }

            // 区切り線
            var prev = GUI.color;
            GUI.color = FlatTrack;
            GUI.DrawTexture(new Rect(860f, 898f, 964f, 2f), Texture2D.whiteTexture);
            GUI.color = prev;

            // 下段の説明 2 行
            DrawFlatText(new Rect(860f, 916f, 964f, 40f), "レベルアップは 事業部におまかせ。", 24, true, FlatInk, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(860f, 960f, 964f, 40f), "メイン画面で 事業部の人に話しかけると、相談できます。", 24, true, FlatInk, TextAnchor.MiddleLeft);
        }

        /// <summary>「見出し  今 → 次」を 1 行に収まるサイズへ自動縮小して描く。</summary>
        void DrawFlatNextEffectLine(Rect area, string heading, string curVal, string nextVal)
        {
            const float GapHead = 18f;
            const float GapArrow = 12f;
            int headSize = 24;
            int curSize = 36;
            int arrowSize = 32;
            int nextSize = 40;

            for (int step = 0; step < 12; step++)
            {
                float wHead = MeasureFlatWidth(heading, headSize, true);
                float wCur = MeasureFlatWidth(curVal, curSize, true);
                float wArrow = MeasureFlatWidth("→", arrowSize, true);
                float wNext = MeasureFlatWidth(nextVal, nextSize, true);
                if (wHead + GapHead + wCur + GapArrow + wArrow + GapArrow + wNext <= area.width)
                    break;
                headSize = Math.Max(16, headSize - 2);
                curSize = Math.Max(18, curSize - 2);
                arrowSize = Math.Max(18, arrowSize - 2);
                nextSize = Math.Max(20, nextSize - 2);
            }

            float x = area.x;
            float wh = MeasureFlatWidth(heading, headSize, true);
            DrawFlatTextRaw(new Rect(x, area.y, wh + 4f, area.height), heading, headSize, true, FlatSub, TextAnchor.MiddleLeft);
            x += wh + GapHead;

            float wc = MeasureFlatWidth(curVal, curSize, true);
            DrawFlatTextRaw(new Rect(x, area.y, wc + 4f, area.height), curVal, curSize, true, FlatInk, TextAnchor.MiddleLeft);
            x += wc + GapArrow;

            float wa = MeasureFlatWidth("→", arrowSize, true);
            DrawFlatTextRaw(new Rect(x, area.y, wa + 4f, area.height), "→", arrowSize, true, FlatSub, TextAnchor.MiddleLeft);
            x += wa + GapArrow;

            DrawFlatTextRaw(new Rect(x, area.y, Math.Max(40f, area.xMax - x), area.height), nextVal, nextSize, true, FlatNextAccent, TextAnchor.MiddleLeft);
        }

        static string FacilityEffectHeading(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium: return "収容人数";
                case FacilityKind.TrainingGround: return "シュートや守備の練習";
                case FacilityKind.TrainingFacility: return "スタミナの練習";
                default: return "採用できる人";
            }
        }

        static string FacilityShortHeading(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium: return "収容";
                case FacilityKind.TrainingGround: return "練習効果";
                case FacilityKind.TrainingFacility: return "練習効果";
                default: return "採用できる人";
            }
        }

        static string FacilityCurrentValue(Club club, FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium:
                    return club.Facilities.StadiumCapacity().ToString("N0", CultureInfo.InvariantCulture) + "人";
                case FacilityKind.TrainingGround:
                    return "+" + ClubMath.TrainingBonusPercent(club.Facilities.TrainingGround.Level).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                case FacilityKind.TrainingFacility:
                    return "+" + ClubMath.TrainingBonusPercent(club.Facilities.TrainingFacility.Level).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                default:
                    return FormatMarketRange(FrontLevelCap.MarketFloor(club), FrontLevelCap.MarketCap(club));
            }
        }

        static string FacilityNowShort(Club club, FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium:
                    return club.Facilities.StadiumCapacity().ToString("N0", CultureInfo.InvariantCulture);
                case FacilityKind.TrainingGround:
                    return "+" + ClubMath.TrainingBonusPercent(club.Facilities.TrainingGround.Level).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                case FacilityKind.TrainingFacility:
                    return "+" + ClubMath.TrainingBonusPercent(club.Facilities.TrainingFacility.Level).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                default:
                    return FormatMarketRange(FrontLevelCap.MarketFloor(club), FrontLevelCap.MarketCap(club));
            }
        }

        static string FacilityRowSummary(Club club, FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Stadium:
                    return "収容 " + FacilityCurrentValue(club, kind);
                case FacilityKind.TrainingGround:
                    return "シュートや守備の練習 " + FacilityCurrentValue(club, kind);
                case FacilityKind.TrainingFacility:
                    return "スタミナの練習 " + FacilityCurrentValue(club, kind);
                default:
                    return "採用できる人 " + FacilityCurrentValue(club, kind);
            }
        }

        /// <summary>次の LV の効果文字列を、実際の施設の LV を書き換えずに既存の計算関数から算出する。</summary>
        internal static string FacilityNextValue(Club club, FacilityKind kind, int nextLevel)
        {
            switch (kind)
            {
                case FacilityKind.Stadium:
                    FlatFacilityProbe.Facilities.Stadium.Level = nextLevel;
                    return FlatFacilityProbe.Facilities.StadiumCapacity().ToString("N0", CultureInfo.InvariantCulture) + "人";
                case FacilityKind.TrainingGround:
                case FacilityKind.TrainingFacility:
                    return "+" + ClubMath.TrainingBonusPercent(nextLevel).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                default:
                    FlatFacilityProbe.Facilities.Clubhouse.Level = nextLevel;
                    int min = FrontLevelCap.MarketFloor(FlatFacilityProbe);
                    int max = FrontLevelCap.MarketCap(FlatFacilityProbe);
                    return FormatMarketRange(min, max);
            }
        }

        static string FormatMarketRange(int min, int max)
        {
            return "LV" + min.ToString(CultureInfo.InvariantCulture) + "〜" + max.ToString(CultureInfo.InvariantCulture);
        }
    }
}
