using System.Globalization;
using SoccerClub.Data;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// メイン画面などの UI 部品（フラットデザイン。T-089）。
    /// ・上の帯：#22304A（高さ 96、横長は左右端まで）、左に日付の面（#3A4A68＋flat_dateslab）、2 段文字、細い斜め区切り。
    /// ・エンブレム：白い丸 (26, 12, 160) の中に 132 で比を保つ。
    /// ・MENU：黄色の丸 (1712, 30, 170、白ふち 8) に三本線と「MENU」。
    /// ・日送り・試合開始・AUTO・ゲージ・休日の印・シーズンのお知らせ。
    /// </summary>
    public sealed partial class GameRunner
    {
        // フラットデザイン共通色（クラブハウスと統一）
        static readonly Color FlatBarInk = new Color(0x22 / 255f, 0x30 / 255f, 0x4A / 255f, 1f);       // #22304A
        static readonly Color FlatDateSlabColor = new Color(0x3A / 255f, 0x4A / 255f, 0x68 / 255f, 1f); // #3A4A68
        static readonly Color FlatBarSub = new Color(0xC9 / 255f, 0xD5 / 255f, 0xE6 / 255f, 1f);       // #C9D5E6
        static readonly Color FlatBarYellow = new Color(1f, 0xD2 / 255f, 0x3F / 255f, 1f);             // #FFD23F
        static readonly Color FlatBarYellowHover = new Color(1f, 0xDF / 255f, 0x6B / 255f, 1f);
        static readonly Color FlatBarRed = new Color(0xE5 / 255f, 0x48 / 255f, 0x4D / 255f, 1f);       // #E5484D
        static readonly Color FlatBarGreen = new Color(0x35 / 255f, 0xA8 / 255f, 0x53 / 255f, 1f);     // #35A853
        static readonly Color FlatBarTrack = new Color(0xD5 / 255f, 0xE1 / 255f, 0xE8 / 255f, 1f);     // #D5E1E8
        static readonly Color FlatBarDivider = new Color(0xC9 / 255f, 0xD5 / 255f, 0xE6 / 255f, 0.30f);

        const float TopBarHeight = 96f;
        const float DateSlabX = 86f;
        const float DateSlabWidth = 410f;
        const float DateTextX = 204f;
        const float DateTextWidth = 270f;
        const float RatingTextX = 532f;
        const float RatingTextWidth = 296f;
        const float FundsTextX = 866f;
        const float SalaryTextX = 1230f;
        const float MoneyTextWidth = 330f;
        const float HolidayTagWidth = 112f;
        const float HolidayTagHeight = 40f;
        const float HolidayTagGap = 8f;

        GUIStyle _cardLabelStyle;
        GUIStyle _cardValueStyle;
        GUIStyle _holidayTagStyle;
        GUIStyle _pillTitleStyle;
        GUIStyle _pillSubStyle;
        GUIStyle _menuTextStyle;
        GUIStyle _autoTextStyle;
        GUIStyle _noticeFlatStyle;
        GUIStyle _noticeBangStyle;
        Font _chromeFont;
        Texture2D _flatDateSlab;
        Texture2D _flatNextIcon;

        static Rect TopBarRect
        {
            get
            {
                float top = PinTop(new Rect(0f, 0f, ReferenceWidth, TopBarHeight)).y;
                float hx = HorizontalEdgeInset;
                return new Rect(-hx, top, ReferenceWidth + hx * 2f, TopBarHeight);
            }
        }

        static Rect CardRect(int index)
        {
            switch (index)
            {
                case 0: return PinTop(new Rect(DateTextX, 0f, DateTextWidth, TopBarHeight));
                case 1: return PinTop(new Rect(RatingTextX, 0f, RatingTextWidth, TopBarHeight));
                case 2: return PinTop(new Rect(FundsTextX, 0f, MoneyTextWidth, TopBarHeight));
                default: return PinTop(new Rect(SalaryTextX, 0f, MoneyTextWidth, TopBarHeight));
            }
        }

        void EnsureChromeStyles()
        {
            if (_flatDateSlab == null) _flatDateSlab = Resources.Load<Texture2D>("Flat/flat_dateslab");
            if (_flatNextIcon == null) _flatNextIcon = Resources.Load<Texture2D>("Flat/flat_next");
            if (_cardLabelStyle != null && _chromeFont == _font) return;
            _chromeFont = _font;
            _cardLabelStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 21,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                normal = { textColor = FlatBarSub }
            };
            _cardValueStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 38,
                normal = { textColor = Color.white }
            };
            _holidayTagStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            _pillTitleStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 40,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = FlatBarInk }
            };
            _pillSubStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = FlatBarInk }
            };
            _menuTextStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 28,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = FlatBarInk }
            };
            _autoTextStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = FlatBarInk }
            };
            _noticeFlatStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 28,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            _noticeBangStyle = new GUIStyle(_cardLabelStyle)
            {
                fontSize = 30,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = FlatBarInk }
            };
        }

        /// <summary>上の帯の背景（#22304A、横長は左右端まで）と日付の面（#3A4A68＋flat_dateslab）と斜め区切り。</summary>
        void DrawFlatTopBarBackdrop()
        {
            EnsureChromeStyles();
            var bar = TopBarRect;
            var prev = GUI.color;

            // 上の帯本体
            GUI.color = FlatBarInk;
            GUI.DrawTexture(bar, Texture2D.whiteTexture);

            // 日付の面（左端から DateSlabX まで単色＋DateSlabX から flat_dateslab）
            if (DateSlabX > bar.x)
            {
                GUI.color = FlatDateSlabColor;
                GUI.DrawTexture(new Rect(bar.x, bar.y, DateSlabX - bar.x + 2f, TopBarHeight), Texture2D.whiteTexture);
            }

            var slabRect = new Rect(DateSlabX, bar.y, DateSlabWidth, TopBarHeight);
            GUI.color = FlatDateSlabColor;
            if (_flatDateSlab != null)
                GUI.DrawTexture(slabRect, _flatDateSlab, ScaleMode.StretchToFill, true);
            else
                GUI.DrawTexture(slabRect, Texture2D.whiteTexture);

            // 資金の左と総年俸の左の細い斜め区切り
            DrawSlantedDivider(FundsTextX - 22f, bar.y + TopBarHeight * 0.5f);
            DrawSlantedDivider(SalaryTextX - 22f, bar.y + TopBarHeight * 0.5f);

            GUI.color = prev;
        }

        static void DrawSlantedDivider(float cx, float cy)
        {
            var prevMatrix = GUI.matrix;
            var prevColor = GUI.color;
            var toOrigin = Matrix4x4.Translate(new Vector3(-cx, -cy, 0f));
            var fromOrigin = Matrix4x4.Translate(new Vector3(cx, cy, 0f));
            GUI.matrix = prevMatrix * fromOrigin * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 14f)) * toOrigin;
            GUI.color = FlatBarDivider;
            GUI.DrawTexture(new Rect(cx - 1.25f, cy - 28f, 2.5f, 56f), Texture2D.whiteTexture);
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }

        /// <summary>上の帯の 1 項目（上 21px #C9D5E6・下 38px 白の 2 段）。幅に収まらないときは自動で縮小する。</summary>
        void DrawInfoCard(Rect rect, string label, string value)
        {
            EnsureChromeStyles();
            FitChromeLabel(new Rect(rect.x, rect.y + 11f, rect.width, 28f), label, _cardLabelStyle, 21);
            FitChromeLabel(new Rect(rect.x, rect.y + 39f, rect.width, 48f), value, _cardValueStyle, 38);
        }

        static Rect HolidayTagRect(Rect dateRect)
        {
            return new Rect(dateRect.center.x - HolidayTagWidth * 0.5f, dateRect.yMax + HolidayTagGap, HolidayTagWidth, HolidayTagHeight);
        }

        /// <summary>休日の日に日付の真ん中の下へ出す赤い「休日」印（ふちなし・角丸 20）。</summary>
        void DrawHolidayTag(Rect rect)
        {
            EnsureChromeStyles();
            ChromeRound(rect, FlatBarRed, HolidayTagHeight * 0.5f);
            GUI.Label(rect, "休日", _holidayTagStyle);
        }

        /// <summary>エンブレムの白い丸 (160) と中に 132 のエンブレム（縦横比維持）。</summary>
        void DrawFlatEmblem(Rect rect, Texture2D emblem)
        {
            ChromeRound(rect, Color.white, rect.width * 0.5f);
            if (emblem == null) return;
            const float innerSize = 132f;
            float size = innerSize * (rect.width / 160f);
            var inner = new Rect(rect.center.x - size * 0.5f, rect.center.y - size * 0.5f, size, size);
            GUI.DrawTexture(inner, emblem, ScaleMode.ScaleToFit, true);
        }

        /// <summary>MENU の黄色の丸 (170、白ふち 8)、三本線と「MENU」28px。</summary>
        void DrawFlatMenuButton(Rect rect, bool over)
        {
            EnsureChromeStyles();
            const float border = 8f;
            ChromeRound(rect, Color.white, rect.width * 0.5f);
            var inner = new Rect(rect.x + border, rect.y + border, rect.width - border * 2f, rect.height - border * 2f);
            ChromeRound(inner, over ? FlatBarYellowHover : FlatBarYellow, inner.width * 0.5f);

            // 三本線（#22304A）
            const float lineW = 54f;
            const float lineH = 8f;
            const float lineGap = 16f;
            float lineX = rect.center.x - lineW * 0.5f;
            float firstY = rect.y + 42f;
            for (int i = 0; i < 3; i++)
                ChromeRound(new Rect(lineX, firstY + i * lineGap, lineW, lineH), FlatBarInk, lineH * 0.5f);

            // 「MENU」28px
            GUI.Label(new Rect(rect.x, rect.y + 98f, rect.width, 40f), "MENU", _menuTextStyle);
        }

        /// <summary>シーズンのお知らせ (360, 136, 1200×64、#22304A、左に黄色の丸と「！」)。</summary>
        void DrawFlatSeasonNotice(Rect rect, string message)
        {
            EnsureChromeStyles();
            ChromeRound(rect, FlatBarInk, rect.height * 0.5f);
            float badgeSize = 44f;
            var badge = new Rect(rect.x + 12f, rect.center.y - badgeSize * 0.5f, badgeSize, badgeSize);
            ChromeRound(badge, FlatBarYellow, badgeSize * 0.5f);
            GUI.Label(badge, "!", _noticeBangStyle);
            FitChromeLabel(new Rect(badge.xMax + 14f, rect.y, rect.width - (badge.xMax - rect.x) - 36f, rect.height), message, _noticeFlatStyle, 28);
        }

        /// <summary>
        /// フラットデザインの丸い日送り／試合開始／キックオフ／次へボタン（T-089）。
        /// 高さ 124 を基準に自動スケールするため、試合前（300×84）やレビューでも同じ見た目で収まる。
        /// </summary>
        void DrawDayPill(Rect rect, Texture2D icon, float iconAspect, string title, string subtitle, bool dim, bool gameDay = false, bool nextArrow = false)
        {
            EnsureChromeStyles();
            float k = rect.height / 124f;
            float radius = rect.height * 0.5f;
            float border = Mathf.Max(4f, 8f * k);
            var previous = GUI.color;

            var baseFill = gameDay ? FlatBarRed : FlatBarYellow;
            var fill = dim ? Color.Lerp(baseFill, new Color(0.55f, 0.55f, 0.55f, 1f), 0.45f) : baseFill;
            var textColor = gameDay ? Color.white : FlatBarInk;
            if (dim) textColor = new Color(textColor.r, textColor.g, textColor.b, 0.72f);

            // 白いふち 8 と内側の塗り
            ChromeRound(rect, dim ? new Color(1f, 1f, 1f, 0.85f) : Color.white, radius);
            var inner = new Rect(rect.x + border, rect.y + border, rect.width - border * 2f, rect.height - border * 2f);
            ChromeRound(inner, fill, inner.height * 0.5f);

            float textLeft = inner.x + 14f * k;
            float textRight = inner.xMax - 18f * k;

            if (gameDay)
            {
                float discSize = 88f * k;
                var disc = new Rect(inner.x + 10f * k, inner.center.y - discSize * 0.5f, discSize, discSize);
                ChromeRound(disc, Color.white, discSize * 0.5f);
                if (icon != null)
                {
                    float eSize = 72f * k;
                    GUI.color = dim ? new Color(1f, 1f, 1f, 0.75f) : Color.white;
                    GUI.DrawTexture(new Rect(disc.center.x - eSize * 0.5f, disc.center.y - eSize * 0.5f, eSize, eSize), icon, ScaleMode.ScaleToFit, true);
                    GUI.color = previous;
                }
                textLeft = disc.xMax + 8f * k;
            }
            else if (nextArrow)
            {
                float discSize = 84f * k;
                var disc = new Rect(inner.x + 12f * k, inner.center.y - discSize * 0.5f, discSize, discSize);
                ChromeRound(disc, dim ? new Color(FlatBarInk.r, FlatBarInk.g, FlatBarInk.b, 0.72f) : FlatBarInk, discSize * 0.5f);
                if (_flatNextIcon != null)
                {
                    float nSize = 46f * k;
                    GUI.color = dim ? new Color(FlatBarYellow.r, FlatBarYellow.g, FlatBarYellow.b, 0.72f) : FlatBarYellow;
                    GUI.DrawTexture(new Rect(disc.center.x - nSize * 0.5f + 2f * k, disc.center.y - nSize * 0.5f, nSize, nSize), _flatNextIcon, ScaleMode.ScaleToFit, true);
                    GUI.color = previous;
                }
                textLeft = disc.xMax + 8f * k;
            }
            else if (icon != null)
            {
                float h = 76f * k;
                float w = Mathf.Min(h * Mathf.Max(0.1f, iconAspect), 96f * k);
                GUI.color = dim ? new Color(1f, 1f, 1f, 0.75f) : Color.white;
                GUI.DrawTexture(new Rect(inner.x + 14f * k, inner.center.y - h * 0.5f, w, h), icon, ScaleMode.ScaleToFit, true);
                GUI.color = previous;
                textLeft = inner.x + 14f * k + w + 8f * k;
            }

            var area = new Rect(textLeft, inner.y, Mathf.Max(20f, textRight - textLeft), inner.height);
            bool hasSub = !string.IsNullOrEmpty(subtitle);
            float titleH = (hasSub ? 50f : 56f) * k;
            float subH = hasSub ? 24f * k : 0f;
            float top = inner.center.y - (titleH + subH) * 0.5f;

            var prevTitleColor = _pillTitleStyle.normal.textColor;
            var prevSubColor = _pillSubStyle.normal.textColor;
            _pillTitleStyle.normal.textColor = textColor;
            _pillSubStyle.normal.textColor = textColor;
            FitChromeLabel(new Rect(area.x, top, area.width, titleH), title ?? "", _pillTitleStyle, Mathf.Max(14, Mathf.RoundToInt(40f * k)));
            if (hasSub)
                FitChromeLabel(new Rect(area.x, top + titleH - 2f * k, area.width, subH), subtitle, _pillSubStyle, Mathf.Max(11, Mathf.RoundToInt(20f * k)));
            _pillTitleStyle.normal.textColor = prevTitleColor;
            _pillSubStyle.normal.textColor = prevSubColor;
            GUI.color = previous;
        }

        /// <summary>フラットデザインの AUTO ボタン。メイン画面 (156×64) と他画面 (119×60) のどちらの枠にも収める。</summary>
        void DrawFlatAutoButton(Rect rect, bool on)
        {
            EnsureChromeStyles();
            bool compact = rect.width < 140f;
            float radius = rect.height * 0.5f;
            ChromeRound(rect, on ? FlatBarInk : Color.white, radius);

            float toggleW = compact ? 32f : 42f;
            float toggleH = compact ? 18f : 24f;
            float padR = compact ? 10f : 16f;
            float padL = compact ? 12f : 18f;
            var toggle = new Rect(rect.xMax - padR - toggleW, rect.center.y - toggleH * 0.5f, toggleW, toggleH);
            ChromeRound(toggle, on ? FlatBarYellow : FlatBarTrack, toggleH * 0.5f);

            float knob = toggleH - 6f;
            float knobX = on ? toggle.xMax - knob - 3f : toggle.x + 3f;
            ChromeRound(new Rect(knobX, toggle.center.y - knob * 0.5f, knob, knob), on ? FlatBarInk : Color.white, knob * 0.5f);

            var prevColor = _autoTextStyle.normal.textColor;
            _autoTextStyle.normal.textColor = on ? FlatBarYellow : FlatBarInk;
            var labelRect = new Rect(rect.x + padL, rect.y, Mathf.Max(20f, toggle.x - (rect.x + padL) - 4f), rect.height);
            FitChromeLabel(labelRect, "AUTO", _autoTextStyle, compact ? 19 : 22);
            _autoTextStyle.normal.textColor = prevColor;
        }

        /// <summary>フラットデザインの進みゲージ：白い丸い箱に溝 #D5E1E8、進み #35A853。</summary>
        static void DrawFlatGauge(Rect rect, float progress)
        {
            float outerR = rect.height * 0.5f;
            ChromeRound(rect, Color.white, outerR);
            float pad = Mathf.Clamp(rect.height * 0.18f, 3f, 5f);
            var track = new Rect(rect.x + pad, rect.y + pad, Mathf.Max(4f, rect.width - pad * 2f), Mathf.Max(4f, rect.height - pad * 2f));
            float innerR = track.height * 0.5f;
            ChromeRound(track, FlatBarTrack, innerR);

            float p = Mathf.Clamp01(progress);
            if (p > 0.001f)
            {
                float fillW = Mathf.Min(track.width, Mathf.Max(track.height, track.width * p));
                ChromeRound(new Rect(track.x, track.y, fillW, track.height), FlatBarGreen, innerR);
            }
        }

        static void ChromeRound(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        static void FitChromeLabel(Rect rect, string text, GUIStyle style, int size)
        {
            if (style == null) return;
            var content = new GUIContent(text ?? "");
            int previous = style.fontSize;
            style.fontSize = size;
            while (style.fontSize > 10 && style.CalcSize(content).x > rect.width)
                style.fontSize--;
            GUI.Label(rect, content, style);
            style.fontSize = previous;
        }
    }
}
