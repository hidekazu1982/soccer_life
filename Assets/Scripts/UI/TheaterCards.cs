using System.Collections.Generic;
using SoccerClub.Data;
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

        const float ListX = 1310f;
        const float ListY = 120f;
        const float ListWidth = 570f;
        const float ListRow = 128f;
        const float ListMore = 52f;
        const int ListMax = 4;

        /// <summary>右上の紺の札に、打ち切りになったスポンサーを並べる（最大 4 社。こえた分は「ほか N 社」）。</summary>
        public static void SponsorList(IList<SponsorContract> contracts, Font font)
        {
            int count = 0;
            for (int i = 0; i < contracts.Count; i++)
                if (contracts[i] != null) count++;
            if (count == 0) return;
            int rows = Mathf.Min(count, ListMax);
            Fill(new Rect(ListX, ListY, ListWidth, rows * ListRow + (count > rows ? ListMore : 0f)), Navy, 28f);
            float y = ListY;
            for (int i = 0, shown = 0; i < contracts.Count && shown < rows; i++)
            {
                var c = contracts[i];
                if (c == null) continue;
                if (shown > 0) Fill(new Rect(ListX + 38f, y - 1f, ListWidth - 76f, 2f), new Color(1f, 1f, 1f, 0.16f), 0f);
                Text(new Rect(ListX + 38f, y + 20f, ListWidth - 76f, 50f), c.Name, 36, 20, Color.white, TextAnchor.MiddleLeft, font);
                Text(new Rect(ListX + 38f, y + 72f, ListWidth - 76f, 36f), ClubMath.SponsorCutLabel(c.CutRank, c.CutLosses) + "　月額 " + MoneyText.Format(c.Monthly),
                    24, 14, PaleText, TextAnchor.MiddleLeft, font);
                y += ListRow;
                shown++;
            }

            if (count > rows)
                Text(new Rect(ListX + 38f, y, ListWidth - 76f, ListMore - 12f), "ほか " + (count - rows) + " 社", 24, 24, Color.white, TextAnchor.MiddleLeft, font);
        }

        static readonly Rect OfferCard = new Rect(1270f, 120f, 610f, 640f);
        static readonly Rect OfferDecline = new Rect(1306f, 640f, 228f, 88f);
        static readonly Rect OfferAccept = new Rect(1560f, 640f, 284f, 88f);
        static readonly Color LabelText = new Color32(0x5A, 0x6B, 0x85, 0xFF);
        static readonly Color WarnText = new Color32(0xE0, 0x3E, 0x3E, 0xFF);

        /// <summary>契約の札（今の契約書の項目を全部出す）。buttons が true の間だけ「見送る」「契約する」を出し、押されたほうを返す。</summary>
        public static SponsorChoice SponsorOffer(SponsorOffer offer, bool buttons, Font font)
        {
            const float left = 1306f;
            const float width = 538f;
            Fill(OfferCard, Color.white, 36f);
            GUI.DrawTexture(new Rect(OfferCard.x, OfferCard.y, OfferCard.width, 84f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Navy,
                Vector4.zero, new Vector4(36f, 36f, 0f, 0f));
            Text(new Rect(left, OfferCard.y, width, 84f), offer.SponsorName, 36, 20, Color.white, TextAnchor.MiddleCenter, font);
            OfferRow(0, "契約金", MoneyText.Format(offer.Upfront), font);
            OfferRow(1, "月額スポンサー料", MoneyText.Format(offer.Monthly), font);
            OfferRow(2, "契約期間", SponsorOfferView.PeriodText(offer.Months), font);
            OfferRow(3, "契約中のスポンサー", SponsorOfferView.CountText(offer), font);

            Fill(new Rect(left, 482f, width, 136f), Pale, 28f);
            Text(new Rect(left + 26f, 498f, width - 52f, 32f), "解約条件", 20, 20, WarnText, TextAnchor.MiddleLeft, font);
            var terms = SponsorOfferView.TermsText(offer.CutRank, offer.CutLosses).Split('\n');
            for (int i = 0; i < terms.Length; i++)
                Text(new Rect(left + 26f, 532f + 36f * i, width - 52f, 36f), terms[i], 24, 16, Navy, TextAnchor.MiddleLeft, font);

            if (!buttons) return SponsorChoice.None;
            Fill(OfferDecline, Color.white, 44f);
            GUI.DrawTexture(OfferDecline, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Navy, 5f, 44f);
            Text(OfferDecline, "見送る", 30, 30, Navy, TextAnchor.MiddleCenter, font);
            Fill(OfferAccept, Yellow, 44f);
            Text(OfferAccept, "契約する", 32, 32, Navy, TextAnchor.MiddleCenter, font);
            if (GUI.Button(OfferDecline, GUIContent.none, GUIStyle.none)) return SponsorChoice.Decline;
            if (GUI.Button(OfferAccept, GUIContent.none, GUIStyle.none)) return SponsorChoice.Accept;
            return SponsorChoice.None;
        }

        static void OfferRow(int index, string label, string value, Font font)
        {
            float y = 214f + 62f * index;
            const float labelWidth = 230f;
            Text(new Rect(1306f, y, labelWidth, 60f), label, 24, 24, LabelText, TextAnchor.MiddleLeft, font);
            Text(new Rect(1306f + labelWidth, y, 538f - labelWidth, 60f), value, 34, 18, Navy, TextAnchor.MiddleRight, font);
            Fill(new Rect(1306f, y + 59f, 538f, 3f), Pale, 0f);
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
        /// 1 行に入らない文は、それだけで 1 回分にして、できれば「、」で折り返す（できなければ、折り返しは窓に任せる）。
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

                line = wraps ? BreakAtComma(sentence) : sentence;
            }

            if (line.Length > 0) pages.Add(first == null ? line : first + "\n" + line);
            return pages;
        }

        /// <summary>前後がどちらも 1 行に入る「、」のうち、いちばん後ろで改行する。無ければそのまま。</summary>
        static string BreakAtComma(string sentence)
        {
            for (int i = sentence.Length - 2; i > 0; i--)
            {
                if (sentence[i] != '、') continue;
                string head = sentence.Substring(0, i + 1);
                string tail = sentence.Substring(i + 1);
                if (Units(head) <= LineWidth && Units(tail) <= LineWidth) return head + "\n" + tail;
            }

            return sentence;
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
