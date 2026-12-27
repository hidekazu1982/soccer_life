using System.Collections.Generic;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 本編で組み立てる劇（BuiltTheaterRequest）の札。舞台と会話の窓の間に、1920×1080 の座標で描く。
    /// 紺・黄色・白の角丸だけのフラットな見た目で、影・グラデーション・ふちどりは使わない。
    /// </summary>
    public static class TheaterCards
    {
        public static readonly Color Navy = new Color32(0x22, 0x30, 0x4A, 0xFF);
        public static readonly Color Yellow = new Color32(0xFF, 0xD2, 0x3F, 0xFF);
        public static readonly Color Pale = new Color32(0xED, 0xF4, 0xF7, 0xFF);
        public static readonly Color PaleText = new Color32(0xC9, 0xD9, 0xE8, 0xFF); // 紺の札の上の、小さい説明の文字

        const float LineWidth = 27f; // 会話の窓の 1 行に入る全角の文字数（窓の幅 1040・文字 36 より少し内側）

        static GUIStyle _style;
        static Font _font;

        /// <summary>左上の黄色い札（場面の名前）。sub があれば、その下に白い札で出す。</summary>
        public static void Title(string text, string sub, Font font)
        {
            float width = Width(text, 34, font) + 92f;
            Fill(new Rect(40f, 28f, width, 68f), Yellow, 34f);
            Text(new Rect(40f, 28f, width, 68f), text, 34, 34, Navy, TextAnchor.MiddleCenter, font);
            if (string.IsNullOrEmpty(sub)) return;
            width = Mathf.Min(Width(sub, 24, font) + 58f, 900f);
            Fill(new Rect(40f, 104f, width, 44f), Color.white, 22f);
            Text(new Rect(60f, 104f, width - 40f, 44f), sub, 24, 14, Navy, TextAnchor.MiddleCenter, font);
        }

        /// <summary>1 行の文字。rect の幅に入るまで、min まで小さくする。</summary>
        public static void Text(Rect rect, string text, int size, int min, Color color, TextAnchor anchor, Font font)
        {
            var style = Style(font);
            style.alignment = anchor;
            style.normal.textColor = color;
            style.fontSize = size;
            var content = new GUIContent(text ?? "");
            while (style.fontSize > min && style.CalcSize(content).x > rect.width) style.fontSize--;
            GUI.color = Color.white;
            GUI.Label(rect, content, style);
        }

        public static void Fill(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        static float Width(string text, int size, Font font)
        {
            var style = Style(font);
            style.fontSize = size;
            return style.CalcSize(new GUIContent(text ?? "")).x;
        }

        static GUIStyle Style(Font font)
        {
            if (_style != null && _font == font) return _style;
            _font = font;
            _style = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            return _style;
        }

        /// <summary>
        /// 長い言葉を、会話の窓（2 行）に入る長さに分ける。文の切れ目（。！？）で分け、1 行に入る文は同じ行に続ける。
        /// 1 行に入らない文は、それだけで 1 回分にして、折り返しは窓に任せる。
        /// </summary>
        public static List<string> SplitForWindow(string text)
        {
            var pages = new List<string>();
            string first = null;  // 今の回の 1 行目（決まるまで null）
            string line = "";     // いま文を足している行
            foreach (string sentence in Sentences(text))
            {
                if (line.Length > 0 && Units(line + sentence) <= LineWidth)
                {
                    line += sentence;
                    continue;
                }

                bool wraps = Units(sentence) > LineWidth;
                if (line.Length > 0 && first == null && !wraps && Units(line) <= LineWidth)
                {
                    first = line;
                }
                else if (line.Length > 0)
                {
                    pages.Add(first == null ? line : first + "\n" + line);
                    first = null;
                }

                line = sentence;
            }

            if (line.Length > 0) pages.Add(first == null ? line : first + "\n" + line);
            return pages;
        }

        static IEnumerable<string> Sentences(string text)
        {
            text = text ?? "";
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                bool end = text[i] == '。' || text[i] == '！' || text[i] == '？';
                bool nextEnds = i + 1 < text.Length && (text[i + 1] == '。' || text[i + 1] == '！' || text[i + 1] == '？');
                if (!end || nextEnds) continue;
                yield return text.Substring(start, i + 1 - start);
                start = i + 1;
            }

            if (start < text.Length) yield return text.Substring(start);
        }

        /// <summary>全角を 1、半角を 0.6 と数えた長さ。</summary>
        static float Units(string text)
        {
            float units = 0f;
            for (int i = 0; i < text.Length; i++) units += text[i] < 0x80 ? 0.6f : 1f;
            return units;
        }
    }
}
