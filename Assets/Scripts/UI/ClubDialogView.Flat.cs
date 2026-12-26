using System;
using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// クラブハウス・MENU などで使うフラットデザインの共通枠と部品（T-086）。
    /// 影・縫い目・看板・グラデーションを使わず、上の帯・左の斜めの面・右の地で構成する。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        // ---- 共通色
        internal static readonly Color FlatInk = Hex(0x22304A);          // 濃い文字・上の帯・選択行・窓の線
        internal static readonly Color FlatSub = Hex(0x5B6B85);          // うすい文字
        internal static readonly Color FlatNavSub = Hex(0xC9D5E6);       // 紺の上のうすい文字
        internal static readonly Color FlatYellow = Hex(0xFFD23F);       // 黄色（選択タブ・強調）
        internal static readonly Color FlatTabOff = Hex(0x3A4A68);       // 非選択タブ・選択行のゲージ地
        internal static readonly Color FlatRightBg = Hex(0xEDF4F7);      // 右の地
        internal static readonly Color FlatRightBand = Hex(0xE0ECF1);    // 右の地の帯
        internal static readonly Color FlatTrack = Hex(0xD5E1E8);        // ゲージの地・区切り線・未到達丸
        internal static readonly Color FlatNextAccent = Hex(0xE2562B);   // 次の効果の強調色

        internal const float FlatTopBarHeight = 88f;
        const float FlatSlabWidth = 880f;
        const float FlatSlabHeight = 992f;
        // flat_slab.png の下端の斜め境界（880×992 で x=702 付近）。縦長画面の下余白を左面・右地で塗り分ける境界に使う。
        const float FlatSlabBottomX = 702f;

        static readonly float[] FlatTabX = { 560f, 756f, 952f, 1148f };
        const float FlatTabY = 14f;
        const float FlatTabWidth = 184f;
        const float FlatTabHeight = 60f;
        static readonly Rect FlatCloseRect = new Rect(1812f, 10f, 68f, 68f);

        Texture2D _flatSlab;
        Texture2D _flatSlabBand;
        Texture2D _flatBgBand;
        Texture2D _flatArrow;
        Texture2D _flatTail;
        bool _flatTexturesLoaded;

        GUIStyle _flatBold;
        GUIStyle _flatRegular;
        Font _flatStyleFont;

        /// <summary>画面いっぱいのフラット枠を表示しているか（メイン画面の札・ボタンを隠す判定に使う）。</summary>
        public bool UsesFullScreenFlat => _kind == Kind.Clubhouse && _page == ClubPage.Facility;

        /// <summary>16:9 基準座標系における、実際の画面全体（横長・縦長の余白を含む）。</summary>
        internal static Rect FlatScreenRect()
        {
            float hx = GameRunner.HorizontalEdgeInset;
            float vy = GameRunner.VerticalEdgeInset;
            return new Rect(-hx, -vy, GameRunner.ReferenceWidth + hx * 2f, GameRunner.ReferenceHeight + vy * 2f);
        }

        void EnsureFlatResources()
        {
            if (!_flatTexturesLoaded)
            {
                _flatTexturesLoaded = true;
                _flatSlab = Resources.Load<Texture2D>("Flat/flat_slab");
                _flatSlabBand = Resources.Load<Texture2D>("Flat/flat_slab_band");
                _flatBgBand = Resources.Load<Texture2D>("Flat/flat_bg_band");
                _flatArrow = Resources.Load<Texture2D>("Flat/flat_arrow");
                _flatTail = Resources.Load<Texture2D>("Flat/flat_tail");
            }

            if (_flatBold != null && _flatStyleFont == _font) return;
            _flatStyleFont = _font;
            _flatRegular = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 24,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                richText = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = FlatInk }
            };
            _flatBold = new GUIStyle(_flatRegular)
            {
                fontStyle = FontStyle.Bold
            };
        }

        /// <summary>
        /// フラット画面の背景（右の地・右の地の帯・左の面・左の面の帯、横長・縦長の余白埋め）を描く。
        /// </summary>
        void DrawFlatBackdrop(Color slabColor, Color slabBandColor)
        {
            EnsureFlatResources();
            float hx = GameRunner.HorizontalEdgeInset;
            float vy = GameRunner.VerticalEdgeInset;
            var prev = GUI.color;

            // 右の地（画面全体の下半分を覆う）
            GUI.color = FlatRightBg;
            GUI.DrawTexture(new Rect(-hx, FlatTopBarHeight, GameRunner.ReferenceWidth + hx * 2f, FlatSlabHeight + vy + 2f), Texture2D.whiteTexture);

            // 右の地の帯
            if (_flatBgBand != null)
            {
                GUI.color = FlatRightBand;
                GUI.DrawTexture(new Rect(0f, FlatTopBarHeight, GameRunner.ReferenceWidth, FlatSlabHeight), _flatBgBand, ScaleMode.StretchToFill, true);
            }

            // 縦長の画面：下の余白は左を面の色、右を地の色で埋める（右の地は上で塗り済み）
            if (vy > 0.5f)
            {
                GUI.color = slabColor;
                GUI.DrawTexture(new Rect(-hx, GameRunner.ReferenceHeight, FlatSlabBottomX + hx, vy + 2f), Texture2D.whiteTexture);
            }

            // 横長の画面：左の余白は左の面の帯の色で埋める（flat_slab_band の左端とつなぐ）
            if (hx > 0.5f)
            {
                GUI.color = slabBandColor;
                GUI.DrawTexture(new Rect(-hx, FlatTopBarHeight, hx + 2f, FlatSlabHeight), Texture2D.whiteTexture);
            }

            // 左の面（880×992）とその上の帯
            var slabRect = new Rect(0f, FlatTopBarHeight, FlatSlabWidth, FlatSlabHeight);
            if (_flatSlab != null)
            {
                GUI.color = slabColor;
                GUI.DrawTexture(slabRect, _flatSlab, ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = slabColor;
                GUI.DrawTexture(new Rect(0f, FlatTopBarHeight, FlatSlabBottomX, FlatSlabHeight), Texture2D.whiteTexture);
            }

            if (_flatSlabBand != null)
            {
                GUI.color = slabBandColor;
                GUI.DrawTexture(slabRect, _flatSlabBand, ScaleMode.StretchToFill, true);
            }

            GUI.color = prev;
        }

        /// <summary>
        /// フラット画面の上の帯（題字・タブ・資金・✕）を描く。横長・縦長とも帯を端まで伸ばす。
        /// showTabs が true のときはクラブハウスの 4 タブを表示して切替できる。
        /// </summary>
        void DrawFlatTopBar(string title, Club club, bool showTabs)
        {
            EnsureFlatResources();
            float hx = GameRunner.HorizontalEdgeInset;
            float vy = GameRunner.VerticalEdgeInset;
            var prev = GUI.color;

            // 上の帯（縦長の上余白・横長の左右余白も帯の色で埋める）
            GUI.color = FlatInk;
            GUI.DrawTexture(new Rect(-hx, -vy, GameRunner.ReferenceWidth + hx * 2f, FlatTopBarHeight + vy), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 題字
            DrawFlatText(new Rect(48f, 0f, 480f, FlatTopBarHeight), title ?? "", 38, true, Color.white, TextAnchor.MiddleLeft);

            // タブ 4 つ（560 から 196 おき、184×60、角丸 30）
            if (showTabs)
            {
                for (int i = 0; i < NcTabLabels.Length && i < FlatTabX.Length; i++)
                {
                    var tabRect = new Rect(FlatTabX[i], FlatTabY, FlatTabWidth, FlatTabHeight);
                    bool on = _page == NcTabPages[i];
                    NcRound(tabRect, on ? FlatYellow : FlatTabOff, 30f);
                    DrawFlatText(tabRect, NcTabLabels[i], 26, true, on ? FlatInk : FlatNavSub, TextAnchor.MiddleCenter);
                    if (!on && GUI.Button(tabRect, GUIContent.none, _hit))
                        SetPage(NcTabPages[i]);
                }
            }

            // 資金と金額（右端 1752）
            if (club != null)
            {
                string money = MoneyText.Format(club.Coins);
                // 金額の幅を測り、左に「資金」を置く（広い数字でも重ならない）
                var amountRect = new Rect(1440f, 0f, 312f, FlatTopBarHeight);
                int amountSize = MeasureFitSize(money, amountRect.width, 32, 16, true);
                float amountW = MeasureFlatWidth(money, amountSize, true);
                DrawFlatTextRaw(amountRect, money, amountSize, true, Color.white, TextAnchor.MiddleRight);

                float labelRight = Mathf.Min(1752f - amountW - 18f, 1520f);
                DrawFlatTextRaw(new Rect(labelRight - 96f, 0f, 96f, FlatTopBarHeight), "資金", 22, true, FlatNavSub, TextAnchor.MiddleRight);
            }

            // ✕ ボタン（1812, 10, 68 の白い丸）
            NcRound(FlatCloseRect, Color.white, FlatCloseRect.width * 0.5f);
            DrawFlatCloseMark(FlatCloseRect, FlatInk);
            if (GUI.Button(FlatCloseRect, GUIContent.none, _hit))
                Close();

            GUI.color = prev;
        }

        /// <summary>丸の中に太い ✕ を 2 本の棒で描く（横長・縦長で GUI.matrix がずれても中央が狂わない）。</summary>
        static void DrawFlatCloseMark(Rect box, Color color)
        {
            var prevMatrix = GUI.matrix;
            var center = box.center;
            float len = box.width * 0.44f;
            float thick = 6f;
            var bar = new Rect(center.x - len * 0.5f, center.y - thick * 0.5f, len, thick);
            var toOrigin = Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0f));
            var fromOrigin = Matrix4x4.Translate(new Vector3(center.x, center.y, 0f));
            GUI.matrix = prevMatrix * fromOrigin * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 45f)) * toOrigin;
            NcRound(bar, color, thick * 0.5f);
            GUI.matrix = prevMatrix * fromOrigin * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -45f)) * toOrigin;
            NcRound(bar, color, thick * 0.5f);
            GUI.matrix = prevMatrix;
        }

        /// <summary>面の色を少し暗くした色を作る（施設の「次に見た目が変わる」箱など）。</summary>
        internal static Color DarkenFlat(Color c, float factor = 0.78f)
        {
            return new Color(c.r * factor, c.g * factor, c.b * factor, c.a);
        }

        float MeasureFlatWidth(string text, int size, bool bold)
        {
            EnsureFlatResources();
            var style = bold ? _flatBold : _flatRegular;
            int prev = style.fontSize;
            style.fontSize = size;
            float w = style.CalcSize(new GUIContent(text ?? "")).x;
            style.fontSize = prev;
            return w;
        }

        int MeasureFitSize(string text, float maxWidth, int maxSize, int minSize, bool bold)
        {
            EnsureFlatResources();
            var style = bold ? _flatBold : _flatRegular;
            int prev = style.fontSize;
            var content = new GUIContent(text ?? "");
            int size = maxSize;
            while (size > minSize)
            {
                style.fontSize = size;
                if (style.CalcSize(content).x <= maxWidth) break;
                size -= 2;
            }
            style.fontSize = prev;
            return Math.Max(minSize, size);
        }

        void DrawFlatText(Rect rect, string text, int maxSize, bool bold, Color color, TextAnchor anchor, int minSize = 12)
        {
            int size = MeasureFitSize(text, Math.Max(8f, rect.width), maxSize, minSize, bold);
            DrawFlatTextRaw(rect, text, size, bold, color, anchor);
        }

        void DrawFlatTextRaw(Rect rect, string text, int size, bool bold, Color color, TextAnchor anchor)
        {
            EnsureFlatResources();
            var style = bold ? _flatBold : _flatRegular;
            int prevSize = style.fontSize;
            var prevAlign = style.alignment;
            var prevColor = style.normal.textColor;
            style.fontSize = size;
            style.alignment = anchor;
            style.normal.textColor = color;
            GUI.Label(rect, text ?? "", style);
            style.fontSize = prevSize;
            style.alignment = prevAlign;
            style.normal.textColor = prevColor;
        }
    }
}
