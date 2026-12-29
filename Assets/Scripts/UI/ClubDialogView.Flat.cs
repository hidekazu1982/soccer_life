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

        // ポジションごとの面の色と帯の色（T-087）
        internal static readonly Color FlatPosGk = Hex(0xE5484D);
        internal static readonly Color FlatPosGkBand = Hex(0xEE6F73);
        internal static readonly Color FlatPosDf = Hex(0x2E7BE6);
        internal static readonly Color FlatPosDfBand = Hex(0x4A91F2);
        internal static readonly Color FlatPosMf = Hex(0xF2B21B);
        internal static readonly Color FlatPosMfBand = Hex(0xF7C54D);
        internal static readonly Color FlatPosFw = Hex(0x35A853);
        internal static readonly Color FlatPosFwBand = Hex(0x52BE6E);
        internal static readonly Color FlatStatSta = Hex(0xF07B3F);
        internal static readonly Color FlatTalkHighlight = Hex(0xFFF6D6);
        internal static readonly Color FlatStaffSlab = Hex(0x189A94);
        internal static readonly Color FlatStaffBand = Hex(0x37B3AC);
        internal static readonly Color FlatFrontSlab = Hex(0x5661D8);
        internal static readonly Color FlatFrontBand = Hex(0x727CE6);
        internal static readonly Color FlatDangerText = Hex(0xD2432F);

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

        // 左の面・一覧の共通座標（1920×1080）
        static readonly Rect FlatStandRect = new Rect(56f, 268f, 310f, 420f);
        static readonly Rect FlatSpeechRect = new Rect(404f, 276f, 372f, 136f);
        static readonly Rect FlatTailRect = new Rect(382f, 324f, 28f, 36f);
        static readonly float[] FlatSubTabX = { 56f, 262f, 468f };
        const float FlatSubTabY = 706f;
        const float FlatSubTabWidth = 196f;
        const float FlatSubTabHeight = 52f;
        static readonly Rect FlatContentBox = new Rect(56f, 772f, 630f, 282f);
        static readonly Rect FlatFrontContentBox = new Rect(56f, 772f, 630f, 232f);
        static readonly Rect FlatFrontLeftBtn = new Rect(56f, 1016f, 300f, 54f);
        static readonly Rect FlatFrontRightBtn = new Rect(372f, 1016f, 300f, 54f);

        static readonly Rect FlatListRows = new Rect(868f, 136f, 996f, 908f);
        static readonly Rect FlatListTrack = new Rect(1886f, 136f, 12f, 908f);
        const float FlatListRowHeight = 116f;
        const float FlatListRowStride = 132f;

        static readonly string[] FlatPlayerSubLabels = { "能力", "スキル", "プロフィール" };
        static readonly string[] FlatWorkSubLabels = { "しごと", "プロフィール" };

        enum FlatPlayerSubTab
        {
            Stats,
            Skills,
            Profile
        }

        Texture2D _flatSlab;
        Texture2D _flatSlabBand;
        Texture2D _flatBgBand;
        Texture2D _flatArrow;
        Texture2D _flatTail;
        bool _flatTexturesLoaded;

        GUIStyle _flatBold;
        GUIStyle _flatRegular;
        GUIStyle _flatWrapped;
        GUIStyle _flatWrappedBold;
        Font _flatStyleFont;

        FlatPlayerSubTab _flatPlayerSubTab = FlatPlayerSubTab.Stats;
        int _flatStaffSubTab;
        int _flatFrontSubTab;
        float _flatProfileScroll;
        bool _flatProfilePress;
        bool _flatProfileMoved;
        Vector2 _flatProfilePressPos;
        float _flatProfileLastY;
        readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>> _flatWorkRows =
            new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>(4);

        /// <summary>画面いっぱいのフラット枠を表示しているか（メイン画面の札・ボタンを隠す判定に使う）。</summary>
        public bool UsesFullScreenFlat => _kind == Kind.Clubhouse || _kind == Kind.Menu || _kind == Kind.Stadium || _kind == Kind.Training;

        void ResetFlatTabs()
        {
            _flatPlayerSubTab = FlatPlayerSubTab.Stats;
            _flatStaffSubTab = 0;
            _flatFrontSubTab = 0;
            _flatProfileScroll = 0f;
            _flatProfilePress = false;
            _flatProfileMoved = false;
            _ncStaffScroll = 0f;
            _ncStaffSelectedId = null;
            _ncStaffSort = NcStaffSort.Role;
            _ncStaffAsc = true;
            ClearNcTalk();
        }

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
            _flatWrapped = new GUIStyle(_flatRegular)
            {
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            _flatWrappedBold = new GUIStyle(_flatWrapped)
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
        void DrawFlatTopBar(string title, Club club, bool showTabs, bool interactive = true)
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
                    if (interactive && !on && GUI.Button(tabRect, GUIContent.none, _hit))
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
            if (interactive && GUI.Button(FlatCloseRect, GUIContent.none, _hit))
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

        // エンブレムの絵（1601×1202）の、透明な余白を除いた部分：x, y, 幅, 高さ, 中心からいちばん遠い点までの距離。
        // 絵は読み取りできない設定なので、調べた値を表で持つ（細い線のごみは除いてある）。絵を差し替えたら直す。
        const float EmblemArtWidth = 1601f;
        const float EmblemArtHeight = 1202f;
        static readonly float[,] EmblemArtBounds =
        {
            { 259f, 101f, 1085f, 1033f, 581f }, // emblem_01
            { 260f, 110f, 1090f, 1022f, 625f }, // emblem_02
            { 260f, 129f, 1079f, 992f, 600f }, // emblem_03
            { 278f, 89f, 1041f, 1014f, 585f }, // emblem_04
            { 238f, 90f, 1141f, 1022f, 718f }, // emblem_05
            { 241f, 95f, 1114f, 1040f, 635f }, // emblem_06
            { 285f, 94f, 1033f, 1032f, 524f }, // emblem_07
            { 198f, 111f, 1196f, 1035f, 683f }, // emblem_08
            { 327f, 112f, 943f, 1031f, 598f }, // emblem_09
            { 373f, 96f, 847f, 1043f, 590f }, // emblem_10
            { 336f, 110f, 920f, 1034f, 604f }, // emblem_11
            { 335f, 106f, 932f, 1009f, 505f }, // emblem_12
            { 313f, 122f, 984f, 1018f, 556f }, // emblem_13
            { 333f, 112f, 940f, 1037f, 615f }, // emblem_14
            { 309f, 106f, 986f, 1039f, 603f }, // emblem_15
            { 22f, 146f, 1467f, 952f, 733f }, // emblem_16
            { 363f, 114f, 877f, 1013f, 507f }, // emblem_17
            { 274f, 103f, 1060f, 1036f, 546f }, // emblem_18
            { 159f, 76f, 1286f, 1052f, 827f }, // emblem_19
            { 101f, 124f, 1409f, 1003f, 790f }, // emblem_20
        };

        /// <summary>
        /// エンブレムを丸の真ん中に描く。余白を除いた部分が fit×fit に比を変えずに収まる大きさにし、
        /// 角が丸からはみ出す絵はその分だけ小さくする。index は 0 から（emblem_01 が 0）。
        /// </summary>
        internal static void DrawFitEmblem(Rect disc, float fit, Texture2D emblem, int index)
        {
            if (emblem == null) return;
            if (index < 0 || index >= EmblemArtBounds.GetLength(0))
            {
                GUI.DrawTexture(new Rect(disc.center.x - fit * 0.5f, disc.center.y - fit * 0.5f, fit, fit), emblem, ScaleMode.ScaleToFit, true);
                return;
            }

            float x = EmblemArtBounds[index, 0];
            float y = EmblemArtBounds[index, 1];
            float w = EmblemArtBounds[index, 2];
            float h = EmblemArtBounds[index, 3];
            float reach = EmblemArtBounds[index, 4];
            float scale = Mathf.Min(fit / Mathf.Max(w, h), disc.width * 0.5f * 0.965f / reach);
            var area = new Rect(disc.center.x - w * scale * 0.5f, disc.center.y - h * scale * 0.5f, w * scale, h * scale);
            var uv = new Rect(x / EmblemArtWidth, 1f - (y + h) / EmblemArtHeight, w / EmblemArtWidth, h / EmblemArtHeight);
            GUI.DrawTextureWithTexCoords(area, emblem, uv, true);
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
            if (UiReview.Enabled) UiReview.Fitted(text, maxSize, size, MeasureFlatWidth(text, size, bold), rect.width);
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

        void DrawFlatWrappedText(Rect rect, string text, int maxSize, int minSize, bool bold, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            EnsureFlatResources();
            var style = bold ? _flatWrappedBold : _flatWrapped;
            int prevSize = style.fontSize;
            var prevAlign = style.alignment;
            var prevColor = style.normal.textColor;
            var content = new GUIContent(text ?? "");
            int size = maxSize;
            float width = Mathf.Max(16f, rect.width);
            while (size > minSize)
            {
                style.fontSize = size;
                if (style.CalcHeight(content, width) <= rect.height) break;
                size -= 2;
            }
            style.fontSize = Math.Max(minSize, size);
            style.alignment = anchor;
            style.normal.textColor = color;
            GUI.Label(rect, content, style);
            style.fontSize = prevSize;
            style.alignment = prevAlign;
            style.normal.textColor = prevColor;
        }

        static void FlatPositionColors(PositionGroup group, out Color slab, out Color band, out Color badgeText)
        {
            switch (group)
            {
                case PositionGroup.GK:
                    slab = FlatPosGk;
                    band = FlatPosGkBand;
                    badgeText = Color.white;
                    return;
                case PositionGroup.DF:
                    slab = FlatPosDf;
                    band = FlatPosDfBand;
                    badgeText = Color.white;
                    return;
                case PositionGroup.MF:
                    slab = FlatPosMf;
                    band = FlatPosMfBand;
                    badgeText = FlatInk;
                    return;
                default:
                    slab = FlatPosFw;
                    band = FlatPosFwBand;
                    badgeText = Color.white;
                    return;
            }
        }

        /// <summary>
        /// 立ち絵を描く。uniformSize が true（3D の keepSize 写真）のときは、装飾の無い人が box に収まる倍率を全員に使い、
        /// 足元（box の下端と中心）をそろえて背の高い絵は上へはみ出させる（T-093）。2D 立ち絵は従来どおり box に収める。
        /// </summary>
        static void DrawFlatStand(Rect box, Texture2D stand, bool uniformSize)
        {
            if (stand == null || stand.width <= 0 || stand.height <= 0) return;
            if (uniformSize)
            {
                var drawRect = AvatarPhotos.StandArea(FlatStandBase(box), stand);
                GUI.DrawTexture(drawRect, stand, ScaleMode.StretchToFill, true);
                return;
            }

            float scale = Mathf.Min(box.width / stand.width, box.height / stand.height);
            float w = stand.width * scale;
            float h = stand.height * scale;
            GUI.DrawTexture(new Rect(box.center.x - w * 0.5f, box.yMax - h, w, h), stand, ScaleMode.StretchToFill, true);
        }

        /// <summary>装飾の無い人の立ち絵が box に収まる枠。下端と中心は box とそろう。</summary>
        static Rect FlatStandBase(Rect box)
        {
            float scale = Mathf.Min(box.width / AvatarLibrary.SheetWidth, box.height / AvatarLibrary.SheetHeight);
            float w = AvatarLibrary.SheetWidth * scale;
            float h = AvatarLibrary.SheetHeight * scale;
            return new Rect(box.center.x - w * 0.5f, box.yMax - h, w, h);
        }

        /// <summary>選手の全身の姿。3D の設定なら動く姿、用意できなければ写真（2D の設定なら 2D の絵）。</summary>
        void DrawFlatPerson(Player player, Club club)
        {
            if (Event.current.type == EventType.Repaint)
            {
                var live = club != null ? AvatarPhotos.LiveStand(player, club.EmblemIndex, PortraitPixels) : null;
                if (live != null) DrawFlatLive(live);
                else DrawFlatStand(FlatStandRect, PortraitOf(player, club, true), AvatarPhotos.Enabled);
            }

            TapFlatLive(true);
        }

        /// <summary>スタッフ・フロントの全身の姿。出し方は選手と同じ。</summary>
        void DrawFlatPerson(StaffMember staff, Club club, bool interactive)
        {
            if (Event.current.type == EventType.Repaint)
            {
                var live = club != null ? AvatarPhotos.LiveStand(staff, club.EmblemIndex, PortraitPixels) : null;
                if (live != null) DrawFlatLive(live);
                else DrawFlatStand(FlatStandRect, FlatStaffStand(staff, club), AvatarPhotos.Enabled);
            }

            TapFlatLive(interactive);
        }

        static void DrawFlatLive(Texture live)
        {
            GUI.DrawTexture(AvatarPhotos.Live.Area(FlatStandBase(FlatStandRect)), live, ScaleMode.StretchToFill, true);
        }

        void TapFlatLive(bool interactive)
        {
            if (interactive && AvatarPhotos.LiveEnabled && GUI.Button(FlatStandRect, GUIContent.none, _hit))
                AvatarPhotos.Live.Tap();
        }

        /// <summary>左の面のひとこと（吹き出し）。説明表示中はタップで元のひとことに戻る。</summary>
        void DrawFlatSpeechBubble(string personId, string voice, bool interactive = true)
        {
            if (_ncTalkId != null && _ncTalkId != personId) ClearNcTalk();
            bool talking = _ncTalkId == personId && !string.IsNullOrEmpty(_ncTalkText);
            string text = talking ? _ncTalkText : voice;

            NcRound(FlatSpeechRect, Color.white, 28f);
            if (_flatTail != null)
            {
                var prev = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(FlatTailRect, _flatTail, ScaleMode.StretchToFill, true);
                GUI.color = prev;
            }

            if (!string.IsNullOrEmpty(text))
            {
                var inner = new Rect(FlatSpeechRect.x + 24f, FlatSpeechRect.y + 12f, FlatSpeechRect.width - 48f, FlatSpeechRect.height - 24f);
                DrawFlatWrappedText(inner, text, 24, 14, false, FlatInk, TextAnchor.MiddleLeft);
            }

            if (interactive && talking && GUI.Button(FlatSpeechRect, GUIContent.none, _hit))
                ClearNcTalk();
        }

        /// <summary>一覧右端のフラットスクロールバー。</summary>
        void DrawFlatScrollbar(float content, float scroll, Rect rowsRect, Rect trackRect)
        {
            float radius = trackRect.width * 0.5f;
            NcRound(trackRect, FlatTrack, radius);
            float maxScroll = Mathf.Max(0f, content - rowsRect.height);
            float thumbH = NcThumbHeight(content, rowsRect, trackRect);
            float span = Mathf.Max(1f, trackRect.height - thumbH);
            float t = maxScroll <= 0.5f ? 0f : scroll / maxScroll;
            NcRound(new Rect(trackRect.x, trackRect.y + span * t, trackRect.width, thumbH), FlatInk, radius);
        }

        // ---- クラブハウス：選手タブ（フラットデザイン。T-087）

        void DrawFlatPlayers(GameSession session, Club club)
        {
            EnsureFlatResources();
            if (club != null) club.EnsureShirtNumbers();
            CollectRoster(club);
            var selected = SelectedPlayer();

            Color slabColor = FlatPosFw;
            Color bandColor = FlatPosFwBand;
            if (selected != null)
            {
                Color unused;
                FlatPositionColors(PositionUtility.GroupOf(selected.BestPosition()), out slabColor, out bandColor, out unused);
            }

            DrawFlatBackdrop(slabColor, bandColor);

            if (selected != null)
                DrawFlatPlayerLeft(session, club, selected);

            DrawFlatPlayerList();

            if (session != null && session.GameOver)
                DrawFlatText(new Rect(868f, 90f, 996f, 24f), "資金ショートのためゲームオーバーです。", 20, true, Hex(0xD2432F), TextAnchor.MiddleCenter);

            DrawFlatTopBar("クラブハウス", club, true);
        }

        void DrawFlatPlayerLeft(GameSession session, Club club, Player player, float nameX = 56f, float nameWidth = 520f)
        {
            var bestPos = player.BestPosition();
            var group = PositionUtility.GroupOf(bestPos);
            bool keeper = group == PositionGroup.GK;

            // 姿 (56, 268, 310×420) は名前・札・文字・ひとことより先に描き、耳や帽子は札の後ろへ回す（T-093）
            DrawFlatPerson(player, club);

            // 名前 (クラブハウス: x=56, w=520 / メイン詳細: x=204, w=560)
            DrawFlatText(new Rect(nameX, 106f, nameWidth, 70f), player.Name ?? "", 56, true, Color.white, TextAnchor.MiddleLeft);

            // ポジションの札 (56, 192, 132×56、#22304A に黄色の 26px)
            var posRect = new Rect(56f, 192f, 132f, 56f);
            NcRound(posRect, FlatInk, 28f);
            string posLabel = keeper ? "GK" : NcGroupLabel(group) + " " + bestPos.ToString();
            DrawFlatText(new Rect(posRect.x + 8f, posRect.y, posRect.width - 16f, posRect.height), posLabel, 26, true, FlatYellow, TextAnchor.MiddleCenter);

            // 性別の丸 (200, 192, 56×56)
            var genderRect = new Rect(200f, 192f, 56f, 56f);
            bool female = player.Gender == Gender.Female;
            NcRound(genderRect, female ? NcFemaleFill : NcMaleFill, 28f);
            DrawFlatTextRaw(genderRect, female ? "F" : "M", 26, true, female ? NcFemaleText : NcMaleText, TextAnchor.MiddleCenter);

            // タイプ・誕生日・年齢 (272, 204, 26px 白)
            int month;
            int day;
            CharacterLife.Birthday(player.Id, out month, out day);
            string meta = PlayerTypeCatalog.Label(player.Type) + "　"
                          + month.ToString(CultureInfo.InvariantCulture) + "/" + day.ToString(CultureInfo.InvariantCulture)
                          + "生まれ " + player.Age.ToString(CultureInfo.InvariantCulture) + "歳";
            DrawFlatText(new Rect(272f, 200f, 524f, 40f), meta, 26, true, Color.white, TextAnchor.MiddleLeft);

            // ひとこと (404, 276, 372×136)
            DrawFlatSpeechBubble(player.Id, NcVoiceFor(session, player));

            // 総合力 (404, 432, 366×92、#22304A)
            var ovrRect = new Rect(404f, 432f, 366f, 92f);
            NcRound(ovrRect, FlatInk, 28f);
            DrawFlatTextRaw(new Rect(ovrRect.x + 28f, ovrRect.y, 116f, ovrRect.height), "総合力", 26, true, FlatYellow, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(ovrRect.x + 144f, ovrRect.y, ovrRect.width - 172f, ovrRect.height),
                player.DisplayOverall.ToString(CultureInfo.InvariantCulture), 52, true, Color.white, TextAnchor.MiddleRight);

            // 年俸 (404, 540, 350×58)
            var salRect = new Rect(404f, 540f, 350f, 58f);
            NcRound(salRect, Color.white, 29f);
            DrawFlatTextRaw(new Rect(salRect.x + 24f, salRect.y, 80f, salRect.height), "年俸", 22, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(salRect.x + 104f, salRect.y, salRect.width - 128f, salRect.height),
                MoneyText.Format(player.AnnualSalary), 28, true, FlatInk, TextAnchor.MiddleRight);

            // 試合数 (404, 610, 350×58)
            var appRect = new Rect(404f, 610f, 350f, 58f);
            NcRound(appRect, Color.white, 29f);
            DrawFlatTextRaw(new Rect(appRect.x + 24f, appRect.y, 92f, appRect.height), "試合数", 22, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(appRect.x + 116f, appRect.y, appRect.width - 140f, appRect.height),
                player.SeasonRatedMatches.ToString(CultureInfo.InvariantCulture) + "試合", 28, true, FlatInk, TextAnchor.MiddleRight);

            // 小タブ：「能力」「スキル」「プロフィール」(56・262・468, 706, 196×52)
            for (int i = 0; i < FlatPlayerSubLabels.Length; i++)
            {
                var tabRect = new Rect(FlatSubTabX[i], FlatSubTabY, FlatSubTabWidth, FlatSubTabHeight);
                bool on = (int)_flatPlayerSubTab == i;
                NcRound(tabRect, on ? FlatYellow : Color.white, FlatSubTabHeight * 0.5f);
                DrawFlatTextRaw(tabRect, FlatPlayerSubLabels[i], 24, true, on ? FlatInk : FlatSub, TextAnchor.MiddleCenter);
                if (!on && GUI.Button(tabRect, GUIContent.none, _hit))
                {
                    _flatPlayerSubTab = (FlatPlayerSubTab)i;
                    _flatProfileScroll = 0f;
                }
            }

            // 中身の箱 (56, 772, 630×282、白、角丸 32)
            NcRound(FlatContentBox, Color.white, 32f);
            switch (_flatPlayerSubTab)
            {
                case FlatPlayerSubTab.Stats:
                    DrawFlatPlayerStats(club, player, keeper);
                    break;
                case FlatPlayerSubTab.Skills:
                    DrawFlatPlayerSkills(session, player);
                    break;
                default:
                    DrawFlatProfileRows(session, player.Id, player.Children, FlatContentBox);
                    break;
            }
        }

        void DrawFlatPlayerStats(Club club, Player player, bool keeper)
        {
            int maxShoot = 0;
            int maxDribble = 0;
            int maxPass = 0;
            int maxDefense = 0;
            int maxStamina = 0;
            var squad = club != null ? club.Squad : null;
            if (squad != null)
            {
                for (int i = 0; i < squad.Count; i++)
                {
                    var p = squad[i];
                    if (p == null) continue;
                    if (p.DisplayShoot > maxShoot) maxShoot = p.DisplayShoot;
                    if (p.DisplayDribble > maxDribble) maxDribble = p.DisplayDribble;
                    if (p.DisplayPass > maxPass) maxPass = p.DisplayPass;
                    if (p.DisplayStaminaMax > maxStamina) maxStamina = p.DisplayStaminaMax;
                    bool pKeeper = PositionUtility.GroupOf(p.BestPosition()) == PositionGroup.GK;
                    if (pKeeper == keeper && p.DisplayDefense > maxDefense) maxDefense = p.DisplayDefense;
                }
            }

            DrawFlatStatRow(0, "シュート", player.DisplayShoot, maxShoot, FlatPosGk);
            DrawFlatStatRow(1, "ドリブル", player.DisplayDribble, maxDribble, FlatPosFw);
            DrawFlatStatRow(2, "パス", player.DisplayPass, maxPass, FlatPosMf);
            DrawFlatStatRow(3, keeper ? "セービング" : "ディフェンス", player.DisplayDefense, maxDefense, FlatPosDf);
            DrawFlatStatRow(4, "スタミナ", player.DisplayStaminaMax, maxStamina, FlatStatSta);
        }

        void DrawFlatStatRow(int index, string label, int value, int maxValue, Color barColor)
        {
            float y = FlatContentBox.y + 16f + index * 50f;
            DrawFlatText(new Rect(FlatContentBox.x + 28f, y, 150f, 50f), label, 22, true, FlatSub, TextAnchor.MiddleLeft);

            var track = new Rect(FlatContentBox.x + 186f, y + 16f, 270f, 18f);
            NcRound(track, FlatTrack, 9f);
            float ratio = maxValue > 0 ? Mathf.Clamp01(value / (float)maxValue) : 0f;
            if (ratio > 0f)
            {
                float fillW = Mathf.Min(track.width, Mathf.Max(18f, track.width * ratio));
                NcRound(new Rect(track.x, track.y, fillW, track.height), barColor, 9f);
            }

            DrawFlatText(new Rect(FlatContentBox.x + 468f, y, 134f, 50f),
                value.ToString(CultureInfo.InvariantCulture), 32, true, FlatInk, TextAnchor.MiddleRight);
        }

        void DrawFlatPlayerSkills(GameSession session, Player player)
        {
            _ncInfoRows.Clear();
            AddNcSkillRows(session, player);
            int count = _ncInfoRows.Count;
            if (count == 0) return;

            const float padY = 18f;
            float rowH = (FlatContentBox.height - padY * 2f) / count;
            long day = session != null ? session.Time.CurrentDate.Date.Ticks : 0L;
            var prev = GUI.color;

            for (int i = 0; i < count; i++)
            {
                var info = _ncInfoRows[i];
                float y = FlatContentBox.y + padY + i * rowH;
                if (i > 0)
                {
                    GUI.color = FlatTrack;
                    GUI.DrawTexture(new Rect(FlatContentBox.x + 28f, y - 1f, FlatContentBox.width - 56f, 2f), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }

                var hitRect = new Rect(FlatContentBox.x + 16f, y + 5f, FlatContentBox.width - 32f, rowH - 10f);
                bool talking = _ncTalkId == player.Id && info.Label + (info.Tag ?? "") == _ncTalkLabel && info.Value == _ncTalkValue;
                if (talking)
                    NcBox(hitRect, FlatTalkHighlight, FlatYellow, 3f, 16f);

                var pillRect = new Rect(hitRect.x + 12f, hitRect.center.y - 22f, 156f, 44f);
                NcRound(pillRect, info.Dim ? FlatTrack : FlatPosMf, 22f);
                DrawFlatText(new Rect(pillRect.x + 8f, pillRect.y, pillRect.width - 16f, pillRect.height),
                    info.Label, 20, true, info.Dim ? FlatSub : FlatInk, TextAnchor.MiddleCenter);

                var valRect = new Rect(pillRect.xMax + 18f, hitRect.y, hitRect.xMax - pillRect.xMax - 30f, hitRect.height);
                DrawFlatText(valRect, info.Value ?? "", 24, true, info.Dim ? FlatSub : FlatInk, TextAnchor.MiddleLeft);

                if (GUI.Button(hitRect, GUIContent.none, _hit))
                {
                    _ncTalkId = player.Id;
                    _ncTalkLabel = info.Label + (info.Tag ?? "");
                    _ncTalkValue = info.Value;
                    _ncTalkText = DetailTalkCatalog.Explain(player.Id, info.TalkKey ?? info.Label, info.TalkValue ?? info.Value, day);
                    AvatarPhotos.TalkLive();
                }
            }

            GUI.color = prev;
        }

        /// <summary>プロフィール小タブの中身（関係・趣味・食べ物・子ども）。箱の中だけ縦にスクロールし、タップで吹き出し説明を出す。</summary>
        void DrawFlatProfileRows(GameSession session, string id, int childCount, Rect box, bool interactive = true)
        {
            string key = id + "|" + (session != null ? session.Time.CurrentDate.Ticks : 0L);
            if (_ncInfoKey != key)
            {
                _ncInfoKey = key;
                _flatProfileScroll = 0f;
                BuildNcRelations(session, id);
            }

            _ncInfoRows.Clear();
            for (int i = 0; i < _ncRelations.Count; i++)
                AddNcInfoRow(_ncRelations[i].Key, _ncRelations[i].Value, NcPersonalBandWidth);
            string hobby = CharacterLife.Hobby(id);
            if (CharacterLife.IsMovie(hobby)) hobby = "映画（" + CharacterLife.Movie(id) + "）";
            AddNcInfoRow("趣味", hobby, NcPersonalBandWidth);
            AddNcInfoRow("好きな食べ物", CharacterLife.FavoriteFood(id), NcPersonalBandWidth);
            AddNcInfoRow("苦手な食べ物", CharacterLife.DislikedFood(id), NcPersonalBandWidth);
            if (childCount > 0)
                AddNcInfoRow("子ども", childCount.ToString(CultureInfo.InvariantCulture) + "人", NcPersonalBandWidth);

            const float rowH = 46f;
            const float stride = 50f;
            int rows = _ncInfoRows.Count;
            var viewRect = new Rect(box.x + 16f, box.y + 14f, box.width - 42f, box.height - 28f);
            var trackRect = new Rect(box.xMax - 18f, box.y + 18f, 8f, box.height - 36f);
            float content = rows == 0 ? 0f : rows * stride - (stride - rowH);
            float maxScroll = Mathf.Max(0f, content - viewRect.height);

            int tapped = interactive ? UpdateFlatProfileScroll(maxScroll, viewRect, trackRect, rows, rowH, stride) : -1;
            if (tapped >= 0 && tapped < rows)
            {
                var row = _ncInfoRows[tapped];
                long day = session != null ? session.Time.CurrentDate.Date.Ticks : 0L;
                _ncTalkId = id;
                _ncTalkLabel = row.Label + (row.Tag ?? "");
                _ncTalkValue = row.Value;
                _ncTalkText = DetailTalkCatalog.Explain(id, row.TalkKey ?? row.Label, row.TalkValue ?? row.Value, day);
                AvatarPhotos.TalkLive();
            }

            var prev = GUI.color;
            GUI.BeginGroup(viewRect);
            float y = -_flatProfileScroll;
            for (int i = 0; i < rows; i++, y += stride)
            {
                if (y + rowH < 0f || y > viewRect.height) continue;
                var info = _ncInfoRows[i];
                var rowRect = new Rect(0f, y, viewRect.width, rowH);
                bool talking = _ncTalkId == id && info.Label + (info.Tag ?? "") == _ncTalkLabel && info.Value == _ncTalkValue;
                if (i > 0 && !talking)
                {
                    GUI.color = FlatTrack;
                    GUI.DrawTexture(new Rect(12f, y - 2f, viewRect.width - 24f, 2f), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }

                if (talking)
                    NcBox(rowRect, FlatTalkHighlight, FlatYellow, 3f, 12f);

                DrawFlatText(new Rect(14f, y, 160f, rowH), info.Label, 20, true, FlatSub, TextAnchor.MiddleLeft);
                DrawFlatText(new Rect(182f, y, viewRect.width - 196f, rowH), info.Value ?? "", 22, true, FlatInk, TextAnchor.MiddleLeft);
            }
            GUI.EndGroup();
            GUI.color = prev;

            if (maxScroll > 0.5f)
            {
                NcRound(trackRect, FlatTrack, 4f);
                float thumbH = Mathf.Clamp(trackRect.height * viewRect.height / content, 28f, trackRect.height);
                float span = Mathf.Max(1f, trackRect.height - thumbH);
                NcRound(new Rect(trackRect.x, trackRect.y + span * (_flatProfileScroll / maxScroll), trackRect.width, thumbH), FlatInk, 4f);
            }
        }

        int UpdateFlatProfileScroll(float maxScroll, Rect viewRect, Rect trackRect, int count, float rowH, float stride)
        {
            _flatProfileScroll = Mathf.Clamp(_flatProfileScroll, 0f, maxScroll);
            var e = Event.current;
            if (e == null) return -1;
            var hitArea = new Rect(viewRect.x, viewRect.y, trackRect.xMax - viewRect.x, viewRect.height);
            bool over = hitArea.Contains(e.mousePosition);
            if (e.type == EventType.ScrollWheel && over && maxScroll > 0.5f)
            {
                _flatProfileScroll = Mathf.Clamp(_flatProfileScroll + e.delta.y * 24f, 0f, maxScroll);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && over)
            {
                _flatProfilePress = true;
                _flatProfileMoved = false;
                _flatProfilePressPos = e.mousePosition;
                _flatProfileLastY = e.mousePosition.y;
                e.Use();
            }
            else if (_flatProfilePress && e.type == EventType.MouseDrag)
            {
                if (!_flatProfileMoved && Mathf.Abs(e.mousePosition.y - _flatProfilePressPos.y) > 8f)
                    _flatProfileMoved = true;
                if (_flatProfileMoved && maxScroll > 0.5f)
                {
                    _flatProfileScroll = Mathf.Clamp(_flatProfileScroll - (e.mousePosition.y - _flatProfileLastY), 0f, maxScroll);
                    _flatProfileLastY = e.mousePosition.y;
                }
                e.Use();
            }
            else if (_flatProfilePress && e.type == EventType.MouseUp)
            {
                _flatProfilePress = false;
                e.Use();
                if (_flatProfileMoved || !viewRect.Contains(e.mousePosition)) return -1;
                float local = e.mousePosition.y - viewRect.y + _flatProfileScroll;
                int index = Mathf.FloorToInt(local / stride);
                if (index >= 0 && index < count && local - index * stride <= rowH) return index;
            }

            return -1;
        }

        void DrawFlatPlayerList()
        {
            DrawFlatPlayerHeader(new Rect(900f, 100f, 152f, 28f), "ポジション", PlayerSort.Position, TextAnchor.MiddleCenter);
            DrawFlatPlayerHeader(new Rect(1126f, 100f, 240f, 28f), "名前", PlayerSort.Name, TextAnchor.MiddleLeft);
            DrawFlatPlayerHeader(new Rect(1368f, 100f, 72f, 28f), "年齢", PlayerSort.Age, TextAnchor.MiddleCenter);
            DrawFlatPlayerHeader(new Rect(1446f, 100f, 156f, 28f), "総合力", PlayerSort.Overall, TextAnchor.MiddleCenter);
            DrawFlatPlayerHeader(new Rect(1606f, 100f, 176f, 28f), "年俸", PlayerSort.Salary, TextAnchor.MiddleRight);
            DrawFlatPlayerHeader(new Rect(1784f, 100f, 68f, 28f), "調子", PlayerSort.Condition, TextAnchor.MiddleCenter);

            float content = _roster.Count == 0 ? 0f : _roster.Count * FlatListRowStride - (FlatListRowStride - FlatListRowHeight);
            int clicked = UpdateNcScroll(content, _roster.Count, FlatListRows, FlatListTrack, FlatListRowHeight, FlatListRowStride, ref _playerScroll);
            if (clicked >= 0 && _roster[clicked] != null)
                _selectedPlayerId = _roster[clicked].Id;

            if (_roster.Count == 0)
            {
                DrawFlatText(FlatListRows, "選手はいません。", 28, true, FlatSub, TextAnchor.MiddleCenter);
            }
            else
            {
                GUI.BeginGroup(FlatListRows);
                for (int i = 0; i < _roster.Count; i++)
                {
                    float y = i * FlatListRowStride - _playerScroll;
                    if (y + FlatListRowHeight < 0f || y > FlatListRows.height) continue;
                    DrawFlatPlayerRow(_roster[i], y);
                }
                GUI.EndGroup();
            }

            DrawFlatScrollbar(content, _playerScroll, FlatListRows, FlatListTrack);
        }

        void DrawFlatPlayerHeader(Rect rect, string label, PlayerSort sort, TextAnchor anchor)
        {
            bool active = _playerSort == sort;
            string text = active ? label + (_playerSortAsc ? " ▲" : " ▼") : label;
            DrawFlatText(rect, text, 20, true, active ? FlatInk : FlatSub, anchor);
            if (GUI.Button(rect, GUIContent.none, _hit))
                TogglePlayerSort(sort);
        }

        void DrawFlatPlayerRow(Player player, float y)
        {
            if (player == null) return;
            bool selected = player.Id == _selectedPlayerId;
            var bestPos = player.BestPosition();
            var group = PositionUtility.GroupOf(bestPos);
            bool keeper = group == PositionGroup.GK;

            // 行の箱（選択中: x=868, w=996 / 非選択: x=900, w=964。グループ原点 x=868）
            var rowRect = selected
                ? new Rect(0f, y, 996f, FlatListRowHeight)
                : new Rect(32f, y, 964f, FlatListRowHeight);
            NcRound(rowRect, selected ? FlatInk : Color.white, 58f);

            if (selected && _flatArrow != null)
            {
                var prev = GUI.color;
                GUI.color = FlatYellow;
                GUI.DrawTexture(new Rect(20f, y + 40f, 24f, 36f), _flatArrow, ScaleMode.ScaleToFit, true);
                GUI.color = prev;
            }

            // ポジションの札（行の左 12、128×96、角丸 48、2 段。選択行は矢印の右へ寄せる）
            Color posColor;
            Color unusedBand;
            Color posTextColor;
            FlatPositionColors(group, out posColor, out unusedBand, out posTextColor);
            float badgeX = selected ? 52f : 44f;
            var badgeRect = new Rect(badgeX, y + 10f, 128f, 96f);
            NcRound(badgeRect, posColor, 48f);
            if (keeper)
            {
                DrawFlatText(badgeRect, "GK", 28, true, posTextColor, TextAnchor.MiddleCenter);
            }
            else
            {
                DrawFlatText(new Rect(badgeRect.x + 8f, badgeRect.y + 12f, badgeRect.width - 16f, 40f),
                    NcGroupLabel(group), 26, true, posTextColor, TextAnchor.MiddleCenter);
                DrawFlatText(new Rect(badgeRect.x + 8f, badgeRect.y + 52f, badgeRect.width - 16f, 32f),
                    bestPos.ToString(), 20, true, posTextColor, TextAnchor.MiddleCenter);
            }

            // 性別の丸 48（画面 x=1062 → グループ x=194）
            bool female = player.Gender == Gender.Female;
            var genderRect = new Rect(194f, y + 34f, 48f, 48f);
            NcRound(genderRect, female ? NcFemaleFill : NcMaleFill, 24f);
            DrawFlatTextRaw(genderRect, female ? "F" : "M", 22, true, female ? NcFemaleText : NcMaleText, TextAnchor.MiddleCenter);

            // 名前 32px（画面 x=1126 → グループ x=258、幅 240）
            DrawFlatText(new Rect(258f, y, 240f, FlatListRowHeight), player.Name ?? "", 32, true,
                selected ? Color.white : FlatInk, TextAnchor.MiddleLeft);

            // 年齢（画面 x=1368 → グループ x=500、幅 72）
            DrawFlatText(new Rect(500f, y, 72f, FlatListRowHeight), player.Age.ToString(CultureInfo.InvariantCulture), 24, true,
                selected ? FlatNavSub : FlatSub, TextAnchor.MiddleCenter);

            // 総合力 38px（画面 x=1446 → グループ x=578、幅 156）
            DrawFlatText(new Rect(578f, y, 156f, FlatListRowHeight), player.DisplayOverall.ToString(CultureInfo.InvariantCulture), 38, true,
                selected ? Color.white : FlatInk, TextAnchor.MiddleCenter);

            // 年俸（画面 x=1606 → グループ x=738、幅 176）
            DrawFlatText(new Rect(738f, y, 176f, FlatListRowHeight), MoneyText.Format(player.AnnualSalary), 26, true,
                selected ? FlatNavSub : FlatSub, TextAnchor.MiddleRight);

            // 調子 48 角（画面 x=1794 → グループ x=926）
            DrawTex(new Rect(926f, y + 34f, 48f, 48f), ConditionIcon(player));
        }

        // ---- クラブハウス：スタッフ・フロント共通の部品とスタッフタブ（T-088）

        /// <summary>スタッフ・フロントの全身立ち絵（3D 設定時は写真、2D 設定時は 2D 立ち絵）。</summary>
        Texture2D FlatStaffStand(StaffMember staff, Club club)
        {
            if (staff == null || club == null) return null;
            int cacheGroup = AvatarPhotos.Enabled ? -103 : -3;
            if (_portrait != null && _portraitId == staff.Id && _portraitEmblem == club.EmblemIndex && _portraitGroup == cacheGroup)
                return _portrait;
            ReleasePortrait();
            var outfit = AvatarLibrary.OutfitOf(staff);
            var stand = AvatarPhotos.Enabled ? AvatarPhotos.Stand(staff, club.EmblemIndex, PortraitPixels, outfit, false, true) : null;
            if (stand == null)
            {
                if (!_avatars.Ready) _avatars.Load();
                if (!_avatars.Ready) return null;
                stand = _avatars.CreateStand(staff.Id, AvatarLibrary.Kit(club.EmblemIndex), AvatarLibrary.NaturalHair(staff.Id), PortraitPixels, outfit, gender: staff.Gender);
            }

            if (stand == null) return null;
            _portrait = stand;
            _portraitId = staff.Id;
            _portraitEmblem = club.EmblemIndex;
            _portraitGroup = cacheGroup;
            return _portrait;
        }

        /// <summary>スタッフ・フロント左の面の上部（名前・札・性別・メタ・姿・ひとこと・LV・年俸・在籍）。</summary>
        void DrawFlatStaffHeaderBlock(
            GameSession session,
            Club club,
            StaffMember staff,
            string badgeText,
            string roleTitle,
            string voice,
            string tenureText,
            bool interactive = true,
            float nameX = 56f,
            float nameWidth = 520f)
        {
            // 姿 (56, 268, 310×420) は名前・札・文字・ひとことより先に描き、選手と体の大きさをそろえる（T-093）
            DrawFlatPerson(staff, club, interactive);

            // 名前 (クラブハウス: x=56, w=520 / メイン詳細: x=204, w=560)
            DrawFlatText(new Rect(nameX, 106f, nameWidth, 70f), staff.Name ?? "", 56, true, Color.white, TextAnchor.MiddleLeft);

            // 役職・部署の札 (56, 192, 132×56、#22304A に黄色の 26px)
            var badgeRect = new Rect(56f, 192f, 132f, 56f);
            NcRound(badgeRect, FlatInk, 28f);
            DrawFlatText(new Rect(badgeRect.x + 8f, badgeRect.y, badgeRect.width - 16f, badgeRect.height),
                badgeText ?? "", 26, true, FlatYellow, TextAnchor.MiddleCenter);

            // 性別の丸 (200, 192, 56×56)
            var genderRect = new Rect(200f, 192f, 56f, 56f);
            bool female = staff.Gender == Gender.Female;
            NcRound(genderRect, female ? NcFemaleFill : NcMaleFill, 28f);
            DrawFlatTextRaw(genderRect, female ? "F" : "M", 26, true, female ? NcFemaleText : NcMaleText, TextAnchor.MiddleCenter);

            // 役職名／部署名・誕生日・年齢 (272, 200, 524×40、26px 白)
            int month;
            int day;
            CharacterLife.Birthday(staff.Id, out month, out day);
            string meta = (roleTitle ?? "") + "　"
                          + month.ToString(CultureInfo.InvariantCulture) + "/" + day.ToString(CultureInfo.InvariantCulture)
                          + "生まれ " + staff.Age.ToString(CultureInfo.InvariantCulture) + "歳";
            DrawFlatText(new Rect(272f, 200f, 524f, 40f), meta, 26, true, Color.white, TextAnchor.MiddleLeft);

            // ひとこと (404, 276, 372×136)
            DrawFlatSpeechBubble(staff.Id, voice, interactive);

            // LV (404, 432, 366×92、#22304A)
            var lvRect = new Rect(404f, 432f, 366f, 92f);
            NcRound(lvRect, FlatInk, 28f);
            DrawFlatTextRaw(new Rect(lvRect.x + 28f, lvRect.y, 116f, lvRect.height), "LV", 26, true, FlatYellow, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(lvRect.x + 144f, lvRect.y, lvRect.width - 172f, lvRect.height),
                staff.Level.ToString(CultureInfo.InvariantCulture), 52, true, Color.white, TextAnchor.MiddleRight);

            // 年俸 (404, 540, 350×58)
            var salRect = new Rect(404f, 540f, 350f, 58f);
            NcRound(salRect, Color.white, 29f);
            DrawFlatTextRaw(new Rect(salRect.x + 24f, salRect.y, 80f, salRect.height), "年俸", 22, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(salRect.x + 104f, salRect.y, salRect.width - 128f, salRect.height),
                MoneyText.Format(staff.AnnualSalary), 28, true, FlatInk, TextAnchor.MiddleRight);

            // 在籍 (404, 610, 350×58)
            var tenRect = new Rect(404f, 610f, 350f, 58f);
            NcRound(tenRect, Color.white, 29f);
            DrawFlatTextRaw(new Rect(tenRect.x + 24f, tenRect.y, 80f, tenRect.height), "在籍", 22, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(tenRect.x + 104f, tenRect.y, tenRect.width - 128f, tenRect.height),
                tenureText ?? "", 28, true, FlatInk, TextAnchor.MiddleRight);
        }

        /// <summary>「しごと」「プロフィール」の 2 つの小タブ。</summary>
        void DrawFlatWorkSubTabs(ref int selectedTab, bool interactive = true)
        {
            for (int i = 0; i < FlatWorkSubLabels.Length; i++)
            {
                var tabRect = new Rect(FlatSubTabX[i], FlatSubTabY, FlatSubTabWidth, FlatSubTabHeight);
                bool on = selectedTab == i;
                NcRound(tabRect, on ? FlatYellow : Color.white, FlatSubTabHeight * 0.5f);
                DrawFlatTextRaw(tabRect, FlatWorkSubLabels[i], 24, true, on ? FlatInk : FlatSub, TextAnchor.MiddleCenter);
                if (interactive && !on && GUI.Button(tabRect, GUIContent.none, _hit))
                {
                    selectedTab = i;
                    _flatProfileScroll = 0f;
                }
            }
        }

        /// <summary>「しごと」小タブの中身。箱の中を等分し、間に #D5E1E8 の 2px の線を引く。</summary>
        void DrawFlatWorkRows(Rect box, System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>> rows)
        {
            int count = rows.Count;
            if (count == 0) return;

            const float padY = 12f;
            float rowH = (box.height - padY * 2f) / count;
            var prev = GUI.color;
            for (int i = 0; i < count; i++)
            {
                float y = box.y + padY + i * rowH;
                if (i > 0)
                {
                    GUI.color = FlatTrack;
                    GUI.DrawTexture(new Rect(box.x + 28f, y - 1f, box.width - 56f, 2f), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }

                DrawFlatText(new Rect(box.x + 28f, y, 148f, rowH), rows[i].Key ?? "", 22, true, FlatSub, TextAnchor.MiddleLeft, 14);
                DrawFlatText(new Rect(box.x + 184f, y, box.width - 212f, rowH), rows[i].Value ?? "", 24, true, FlatInk, TextAnchor.MiddleRight, 14);
            }

            GUI.color = prev;
        }

        /// <summary>丸いフラットボタン（角丸は高さの半分）。押せないときは薄くして反応しない。</summary>
        bool DrawFlatPillButton(Rect rect, string label, Color fill, Color textColor, bool enabled, int fontSize = 24)
        {
            if (!enabled)
            {
                fill.a *= 0.45f;
                textColor.a *= 0.45f;
            }

            NcRound(rect, fill, rect.height * 0.5f);
            DrawFlatText(new Rect(rect.x + 12f, rect.y, rect.width - 24f, rect.height), label ?? "", fontSize, true, textColor, TextAnchor.MiddleCenter);
            return enabled && GUI.Button(rect, GUIContent.none, _hit);
        }

        /// <summary>スタッフ・フロント共通の一覧 1 行（グループ原点 x=868）。staff == null は空き枠。</summary>
        void DrawFlatStaffListRow(float y, bool selected, Color badgeColor, string badgeText, StaffMember staff, string emptyText)
        {
            bool activeRow = selected && staff != null;
            var rowRect = activeRow
                ? new Rect(0f, y, 996f, FlatListRowHeight)
                : new Rect(32f, y, 964f, FlatListRowHeight);
            NcRound(rowRect, activeRow ? FlatInk : Color.white, 58f);

            if (activeRow && _flatArrow != null)
            {
                var prev = GUI.color;
                GUI.color = FlatYellow;
                GUI.DrawTexture(new Rect(20f, y + 40f, 24f, 36f), _flatArrow, ScaleMode.ScaleToFit, true);
                GUI.color = prev;
            }

            float badgeX = activeRow ? 52f : 44f;
            var badgeRect = new Rect(badgeX, y + 10f, 128f, 96f);
            NcRound(badgeRect, badgeColor, 48f);
            DrawFlatText(new Rect(badgeRect.x + 10f, badgeRect.y, badgeRect.width - 20f, badgeRect.height),
                badgeText ?? "", 28, true, Color.white, TextAnchor.MiddleCenter);

            if (staff == null)
            {
                DrawFlatText(new Rect(204f, y, 740f, FlatListRowHeight), emptyText ?? "（空き）", 28, true, FlatSub, TextAnchor.MiddleLeft);
                return;
            }

            // 性別の丸 48（画面 x=1062 → グループ x=194）
            bool female = staff.Gender == Gender.Female;
            var genderRect = new Rect(194f, y + 34f, 48f, 48f);
            NcRound(genderRect, female ? NcFemaleFill : NcMaleFill, 24f);
            DrawFlatTextRaw(genderRect, female ? "F" : "M", 22, true, female ? NcFemaleText : NcMaleText, TextAnchor.MiddleCenter);

            // 名前 32px（画面 x=1126 → グループ x=258、幅 240）
            DrawFlatText(new Rect(258f, y, 240f, FlatListRowHeight), staff.Name ?? "", 32, true,
                activeRow ? Color.white : FlatInk, TextAnchor.MiddleLeft);

            // 年齢（画面 x=1368 → グループ x=500、幅 96）
            DrawFlatText(new Rect(500f, y, 96f, FlatListRowHeight), staff.Age.ToString(CultureInfo.InvariantCulture), 24, true,
                activeRow ? FlatNavSub : FlatSub, TextAnchor.MiddleCenter);

            // LV 38px（画面 x=1484 → グループ x=616、幅 160）
            DrawFlatText(new Rect(616f, y, 160f, FlatListRowHeight), staff.Level.ToString(CultureInfo.InvariantCulture), 38, true,
                activeRow ? Color.white : FlatInk, TextAnchor.MiddleCenter);

            // 年俸（画面 x=1648 → グループ x=780、幅 180）
            DrawFlatText(new Rect(780f, y, 180f, FlatListRowHeight), MoneyText.Format(staff.AnnualSalary), 26, true,
                activeRow ? FlatNavSub : FlatSub, TextAnchor.MiddleRight);
        }

        // ---- クラブハウス：スタッフタブ（フラットデザイン。T-088）

        void DrawFlatStaff(GameSession session, Club club)
        {
            EnsureFlatResources();
            CollectNcStaff(club);
            var selected = SelectedNcStaff();

            DrawFlatBackdrop(FlatStaffSlab, FlatStaffBand);

            if (selected != null)
                DrawFlatStaffLeft(session, club, selected);

            DrawFlatStaffList();

            if (session != null && session.GameOver)
                DrawFlatText(new Rect(868f, 90f, 996f, 24f), "資金ショートのためゲームオーバーです。", 20, true, FlatDangerText, TextAnchor.MiddleCenter);

            DrawFlatTopBar("クラブハウス", club, true);
        }

        void DrawFlatStaffLeft(GameSession session, Club club, StaffMember staff, float nameX = 56f, float nameWidth = 520f)
        {
            string code = NcRoleCode(staff.TeamRole);
            DrawFlatStaffHeaderBlock(
                session,
                club,
                staff,
                code,
                NcStaffRoleName(staff.TeamRole),
                NcStaffVoiceFor(session, staff, code, false),
                NcTenure(session, staff),
                interactive: true,
                nameX: nameX,
                nameWidth: nameWidth);

            DrawFlatWorkSubTabs(ref _flatStaffSubTab);

            NcRound(FlatContentBox, Color.white, 32f);
            if (_flatStaffSubTab == 0)
            {
                _flatWorkRows.Clear();
                _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>("役職", NcStaffRoleName(staff.TeamRole)));
                string l1, v1, l2, v2, l3, v3;
                NcStaffTraits(staff, out l1, out v1, out l2, out v2, out l3, out v3);
                if (!string.IsNullOrEmpty(l1)) _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(l1, v1));
                if (!string.IsNullOrEmpty(l2)) _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(l2, v2));
                if (!string.IsNullOrEmpty(l3)) _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(l3, v3));
                DrawFlatWorkRows(FlatContentBox, _flatWorkRows);
            }
            else
            {
                DrawFlatProfileRows(session, staff.Id, staff.Children, FlatContentBox);
            }
        }

        void DrawFlatStaffList()
        {
            DrawFlatStaffHeader(new Rect(900f, 100f, 152f, 28f), "役職", NcStaffSort.Role, TextAnchor.MiddleCenter);
            DrawFlatStaffHeader(new Rect(1126f, 100f, 240f, 28f), "名前", NcStaffSort.Name, TextAnchor.MiddleLeft);
            DrawFlatStaffHeader(new Rect(1368f, 100f, 96f, 28f), "年齢", NcStaffSort.Age, TextAnchor.MiddleCenter);
            DrawFlatStaffHeader(new Rect(1484f, 100f, 160f, 28f), "LV", NcStaffSort.Level, TextAnchor.MiddleCenter);
            DrawFlatStaffHeader(new Rect(1648f, 100f, 180f, 28f), "年俸", NcStaffSort.Salary, TextAnchor.MiddleRight);

            float content = _ncStaff.Count == 0 ? 0f : _ncStaff.Count * FlatListRowStride - (FlatListRowStride - FlatListRowHeight);
            int clicked = UpdateNcScroll(content, _ncStaff.Count, FlatListRows, FlatListTrack, FlatListRowHeight, FlatListRowStride, ref _ncStaffScroll);
            if (clicked >= 0 && clicked < _ncStaff.Count && _ncStaff[clicked].Staff != null)
                _ncStaffSelectedId = _ncStaff[clicked].Staff.Id;

            if (_ncStaff.Count == 0)
            {
                DrawFlatText(FlatListRows, "スタッフはいません。", 28, true, FlatSub, TextAnchor.MiddleCenter);
            }
            else
            {
                GUI.BeginGroup(FlatListRows);
                for (int i = 0; i < _ncStaff.Count; i++)
                {
                    float y = i * FlatListRowStride - _ncStaffScroll;
                    if (y + FlatListRowHeight < 0f || y > FlatListRows.height) continue;
                    var entry = _ncStaff[i];
                    var staff = entry.Staff;
                    DrawFlatStaffListRow(y, staff != null && staff.Id == _ncStaffSelectedId, FlatStaffSlab, NcRoleCode(entry.Role), staff, "（空き）");
                }

                GUI.EndGroup();
            }

            DrawFlatScrollbar(content, _ncStaffScroll, FlatListRows, FlatListTrack);
        }

        void DrawFlatStaffHeader(Rect rect, string label, NcStaffSort sort, TextAnchor anchor)
        {
            bool active = _ncStaffSort == sort;
            string text = active ? label + (_ncStaffAsc ? " ▲" : " ▼") : label;
            DrawFlatText(rect, text, 20, true, active ? FlatInk : FlatSub, anchor);
            if (GUI.Button(rect, GUIContent.none, _hit))
                ToggleNcStaffSort(sort);
        }
    }
}
