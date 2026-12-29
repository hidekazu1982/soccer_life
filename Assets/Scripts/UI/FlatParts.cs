using SoccerClub.Core;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// フラットデザインの小さな部品（会議室など、ClubDialogView の外の画面で使う）。色は ClubDialogView.Flat.cs と同じ。
    /// 会話の窓と名前の札は、3D の劇（TheaterWindowView）と同じ見た目にする。座標は 1920×1080 の基準。
    /// </summary>
    internal static class FlatParts
    {
        internal static readonly Color Male = ClubDialogView.Hex(0x2E7BE6);
        internal static readonly Color Female = ClubDialogView.Hex(0xE0557F);

        static GUIStyle _style;
        static GUIStyle _wrapped;
        static GUIStyle _hit;
        static Font _font;

        internal static GUIStyle Hit => _hit ?? (_hit = new GUIStyle());

        internal static void Prepare(Font font)
        {
            if (_style != null && _font == font) return;
            _font = font;
            _style = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                richText = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _wrapped = new GUIStyle(_style) { wordWrap = true };
        }

        internal static void Fill(Rect rect, Color color, float radius) => ClubDialogView.NcRound(rect, color, radius);

        internal static float Width(string text, int size)
        {
            _style.fontSize = size;
            return _style.CalcSize(new GUIContent(text ?? "")).x;
        }

        /// <summary>1 行の文字。幅に入らなければ min まで小さくする。</summary>
        internal static void Text(Rect rect, string text, int size, Color color, TextAnchor anchor, int min = 14)
        {
            int used = size;
            float width = Width(text, used);
            while (used > min && width > rect.width)
            {
                used -= 2;
                width = Width(text, used);
            }

            UiReview.Fitted(text, size, used, width, rect.width);
            _style.fontSize = used;
            _style.alignment = anchor;
            _style.normal.textColor = color;
            GUI.Label(rect, text ?? "", _style);
        }

        /// <summary>折り返す文。高さに入らなければ min まで小さくする。</summary>
        internal static void Wrapped(Rect rect, string text, int size, int min, Color color, TextAnchor anchor)
        {
            var content = new GUIContent(text ?? "");
            _wrapped.fontSize = size;
            while (_wrapped.fontSize > min && _wrapped.CalcHeight(content, rect.width) > rect.height) _wrapped.fontSize -= 2;
            _wrapped.alignment = anchor;
            _wrapped.normal.textColor = color;
            GUI.Label(rect, content, _wrapped);
        }

        /// <summary>会話の窓。左上に、役職の白い札と名前を入れた色の札を重ねる。</summary>
        internal static void Speech(Rect window, string title, string name, Color color, string line)
        {
            Fill(window, Color.white, 36f);
            Wrapped(new Rect(window.x + 48f, window.y + 40f, window.width - 96f, window.height - 54f), line, 34, 22, ClubDialogView.FlatInk, TextAnchor.MiddleLeft);

            const float height = 68f;
            const float pad = 12f;
            float titleWidth = string.IsNullOrEmpty(title) ? 0f : Mathf.Min(190f, Width(title, 22) + 44f);
            float nameX = titleWidth > 0f ? pad + titleWidth + 20f : 40f;
            float nameWidth = Mathf.Min(window.width - 120f - nameX, Width(name, 32));
            var tag = new Rect(window.x + 32f, window.y - 40f, nameX + nameWidth + 38f, height);
            Fill(tag, color, height * 0.5f);
            if (titleWidth > 0f)
            {
                var badge = new Rect(tag.x + pad, tag.y + pad, titleWidth, height - pad * 2f);
                Fill(badge, Color.white, badge.height * 0.5f);
                Text(new Rect(badge.x + 10f, badge.y, badge.width - 20f, badge.height), title, 22, color, TextAnchor.MiddleCenter);
            }

            Text(new Rect(tag.x + nameX, tag.y, nameWidth + 2f, height), name, 32, Color.white, TextAnchor.MiddleLeft, 16);
        }

        /// <summary>上の中央の題字。紺の札に白い文字。</summary>
        internal static void Title(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            float width = Mathf.Min(1000f, Width(text, 52) + 128f);
            var rect = new Rect(960f - width * 0.5f, 36f, width, 100f);
            Fill(rect, ClubDialogView.FlatInk, 50f);
            Text(new Rect(rect.x + 48f, rect.y, rect.width - 96f, rect.height), text, 52, Color.white, TextAnchor.MiddleCenter, 28);
        }

        /// <summary>名目と金額の 1 段。</summary>
        internal static void Amount(Rect row, string caption, string amount)
        {
            Fill(row, ClubDialogView.FlatRightBg, row.height * 0.5f);
            var label = new Rect(row.x, row.y, 200f, row.height);
            Fill(label, ClubDialogView.FlatInk, row.height * 0.5f);
            Text(new Rect(label.x + 16f, label.y, label.width - 32f, label.height), caption, 26, ClubDialogView.FlatYellow, TextAnchor.MiddleCenter);
            Text(new Rect(label.xMax + 16f, row.y, row.width - label.width - 48f, row.height), amount, 34, ClubDialogView.FlatInk, TextAnchor.MiddleRight);
        }

        internal static bool Button(Rect rect, string label, int size, Color fill, Color text)
        {
            Fill(rect, fill, rect.height * 0.5f);
            Text(new Rect(rect.x + 20f, rect.y, rect.width - 40f, rect.height), label, size, text, TextAnchor.MiddleCenter);
            return GUI.Button(rect, GUIContent.none, Hit);
        }

        internal static Color Of(Gender gender) => gender == Gender.Male ? Male : Female;
    }
}
