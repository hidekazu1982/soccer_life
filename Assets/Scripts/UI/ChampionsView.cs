using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>「CHAMPIONS」画面に出す中身。</summary>
    public sealed class ChampionsCard
    {
        public Club Club;

        /// <summary>金の帯の文字（リーグ Lv.3　優勝／カップ　優勝）。</summary>
        public string Kind;

        public string Line1;
        public string Line2;
    }

    /// <summary>
    /// 優勝の集合の場面のあとに出す「CHAMPIONS」画面。左に題字・大会名・エンブレム・クラブ名・成績、右にカップと後光。
    /// 題字 → カップ → クラブ名の順に出て、紙吹雪は降り続ける。時計は GameRunner が進める。
    /// </summary>
    public sealed class ChampionsView
    {
        /// <summary>全部出そろう秒数。ここより前のタップは、出そろった所まで進める。</summary>
        public const float ReadySeconds = 1.7f;

        /// <summary>AUTO・フルオートで次へ進むまでの秒数。</summary>
        public const float AutoSeconds = 4f;

        const int ConfettiCount = 90;
        const float Left = 112f;
        const float ColumnWidth = 920f;
        const float TextLeft = 456f;
        const float CupX = 1430f;
        const float GlowY = 520f;

        static readonly Color Gold = new Color(0.941f, 0.769f, 0.329f, 1f);
        static readonly Color Navy = new Color(0.086f, 0.118f, 0.259f, 1f);

        Texture2D _bg;
        Texture2D _rays;
        Texture2D _glow;
        Texture2D _cup;
        Texture2D _title;
        Texture2D _band;
        Texture2D _emblem;
        int _emblemIndex = -1;
        Font _font;
        GUIStyle _center;
        GUIStyle _left;

        /// <summary>t は画面が出てからの秒数。matrix は 1920×1080 を画面に収める行列。</summary>
        public void Draw(ChampionsCard card, float t, Font font, Matrix4x4 matrix)
        {
            if (card == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            Ensure(card, font);
            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;
            Color kit = AvatarLibrary.Kit(card.Club != null ? card.Club.EmblemIndex : 1).First;
            kit.a = 1f;

            // 画面いっぱい：背景
            GUI.matrix = Matrix4x4.identity;
            var full = new Rect(0f, 0f, Screen.width, Screen.height);
            Fill(full, Navy);
            if (_bg != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(full, _bg, ScaleMode.ScaleAndCrop, false);
            }

            // 後光とカップ
            float cup = Ease((t - 0.45f) / 0.55f);
            float pulse = 0.88f + 0.12f * Mathf.Sin(t * 1.8f);
            GUI.matrix = matrix * Around(new Vector2(CupX, GlowY), t * 4f, 1f);
            Tex(new Rect(CupX - 980f, GlowY - 980f, 1960f, 1960f), _rays, new Color(1f, 1f, 1f, cup * pulse));
            GUI.matrix = matrix;
            Tex(new Rect(CupX - 620f, GlowY - 620f, 1240f, 1240f), _glow, new Color(1f, 1f, 1f, cup));
            Tex(new Rect(CupX - 300f, 100f + (1f - cup) * 90f, 600f, 880f), _cup, new Color(1f, 1f, 1f, cup));

            // 画面いっぱい：上下の帯（クラブの色と金）と紙吹雪。文字が読めるように、題字と名前より後ろ
            GUI.matrix = Matrix4x4.identity;
            float unit = Screen.height / (float)GameRunner.ReferenceHeight;
            Fill(new Rect(0f, 0f, Screen.width, 20f * unit), kit);
            Fill(new Rect(0f, 20f * unit, Screen.width, 6f * unit), Gold);
            Fill(new Rect(0f, Screen.height - 20f * unit, Screen.width, 20f * unit), kit);
            Fill(new Rect(0f, Screen.height - 26f * unit, Screen.width, 6f * unit), Gold);
            DrawConfetti(t, kit, unit);
            GUI.matrix = matrix;

            // 題字：少し大きい所から縮んで止まる
            float title = Ease((t - 0.1f) / 0.35f);
            if (_title != null)
            {
                float height = ColumnWidth * _title.height / _title.width;
                GUI.matrix = matrix * Around(new Vector2(Left + ColumnWidth * 0.5f, 238f), 0f, 1.25f - 0.25f * title);
                Tex(new Rect(Left, 238f - height * 0.5f, ColumnWidth, height), _title, new Color(1f, 1f, 1f, title));
                GUI.matrix = matrix;
            }

            // 大会名の帯：左から伸びる
            float band = Ease((t - 0.4f) / 0.3f);
            if (band > 0f)
            {
                Tex(new Rect(Left, 372f, ColumnWidth * band, 80f), _band, Color.white);
                Fit(new Rect(Left + 20f, 372f, ColumnWidth - 40f, 80f), card.Kind, _center, Fade(Navy, Mathf.Clamp01(band * 3f - 2f)), 50, 28);
            }

            // エンブレム・クラブ名・成績
            float emblem = Ease((t - 0.95f) / 0.35f);
            GUI.matrix = matrix * Around(new Vector2(272f, 680f), 0f, 0.8f + 0.2f * emblem);
            if (_emblem != null)
            {
                GUI.color = new Color(1f, 1f, 1f, emblem);
                GUI.DrawTexture(new Rect(272f - 220f, 680f - 165f, 440f, 330f), _emblem, ScaleMode.ScaleToFit, true);
            }

            GUI.matrix = matrix;
            float name = Ease((t - 1.1f) / 0.35f);
            float slide = (1f - name) * 40f;
            float width = Left + ColumnWidth - TextLeft;
            Fit(new Rect(TextLeft + slide, 560f, width, 84f), card.Club != null ? card.Club.Name : "", _left, Fade(Color.white, name), 66, 30);
            Fill(new Rect(TextLeft, 656f, width * name, 4f), Gold);
            float stat = Ease((t - 1.3f) / 0.35f);
            Fit(new Rect(TextLeft, 684f, width, 56f), card.Line1, _left, new Color(1f, 0.925f, 0.745f, stat), 40, 24);
            Fit(new Rect(TextLeft, 748f, width, 56f), card.Line2, _left, new Color(0.90f, 0.925f, 0.98f, stat), 40, 24);

            GUI.matrix = matrix;
            if (t >= ReadySeconds)
            {
                float blink = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin((t - ReadySeconds) * 2.4f));
                Fit(new Rect(1810f, 976f, 80f, 60f), "▼", _center, Fade(Gold, blink), 44, 44);
            }

            // 出だし：集合の場面からの切り替わりで光らせる
            float flash = 1f - Mathf.Clamp01(t / 0.3f);
            if (flash > 0f)
            {
                GUI.matrix = Matrix4x4.identity;
                Fill(full, new Color(1f, 0.97f, 0.88f, flash));
            }

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        /// <summary>位置は番号と時間だけで決まる（ため込む物は無い）。</summary>
        static void DrawConfetti(float t, Color kit, float unit)
        {
            float alpha = Mathf.Clamp01((t - 0.3f) / 0.5f);
            if (alpha <= 0f) return;
            float height = GameRunner.ReferenceHeight + 80f;
            for (int i = 0; i < ConfettiCount; i++)
            {
                float a = Hash(i, 1);
                float b = Hash(i, 2);
                float c = Hash(i, 3);
                float x = a * Screen.width / unit + Mathf.Sin(t * (0.8f + b) + i) * 26f;
                float y = Mathf.Repeat(b * height + t * (90f + 110f * c), height) - 40f;
                float flip = Mathf.Abs(Mathf.Sin(t * (2f + 3f * a) + i));
                Color color;
                switch (i % 4)
                {
                    case 0: color = new Color(0.965f, 0.808f, 0.361f, 1f); break;
                    case 1: color = new Color(1f, 0.941f, 0.745f, 1f); break;
                    case 2: color = new Color(0.878f, 0.902f, 0.941f, 1f); break;
                    default: color = Color.Lerp(kit, Color.white, 0.25f); break;
                }

                GUI.matrix = Matrix4x4.TRS(new Vector3(x * unit, y * unit, 0f), Quaternion.Euler(0f, 0f, c * 360f + t * (40f + 80f * b)), new Vector3(unit, unit, 1f));
                float w = 18f + 14f * c;
                float h = 3f + 10f * flip;
                Fill(new Rect(-w * 0.5f, -h * 0.5f, w, h), Fade(color, alpha * 0.92f));
            }

            GUI.matrix = Matrix4x4.identity;
        }

        static float Hash(int i, int salt)
        {
            return Mathf.Repeat(Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f, 1f);
        }

        static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return 1f - (1f - x) * (1f - x) * (1f - x);
        }

        static Color Fade(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        static Matrix4x4 Around(Vector2 pivot, float degrees, float scale)
        {
            return Matrix4x4.TRS(new Vector3(pivot.x, pivot.y, 0f), Quaternion.Euler(0f, 0f, degrees), new Vector3(scale, scale, 1f))
                * Matrix4x4.TRS(new Vector3(-pivot.x, -pivot.y, 0f), Quaternion.identity, Vector3.one);
        }

        static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
        }

        static void Tex(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null || color.a <= 0f) return;
            GUI.color = color;
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        }

        /// <summary>幅に収まらないときは文字を小さくする。</summary>
        static void Fit(Rect rect, string text, GUIStyle style, Color color, int size, int min)
        {
            if (string.IsNullOrEmpty(text) || color.a <= 0f) return;
            style.fontSize = size;
            var content = new GUIContent(text);
            while (style.fontSize > min && style.CalcSize(content).x > rect.width) style.fontSize--;
            GUI.color = color;
            GUI.Label(rect, content, style);
        }

        void Ensure(ChampionsCard card, Font font)
        {
            if (_bg == null)
            {
                _bg = Resources.Load<Texture2D>("Champions/champ_bg");
                _rays = Resources.Load<Texture2D>("Champions/champ_rays");
                _glow = Resources.Load<Texture2D>("Champions/champ_glow");
                _cup = Resources.Load<Texture2D>("Champions/champ_cup");
                _title = Resources.Load<Texture2D>("Champions/champ_title");
                _band = Resources.Load<Texture2D>("Champions/champ_band");
            }

            int index = card.Club != null ? card.Club.EmblemIndex : 1;
            if (_emblem == null || _emblemIndex != index)
            {
                _emblemIndex = index;
                _emblem = Resources.Load<Texture2D>("emblem/emblem_" + index.ToString("00"));
            }

            if (_center != null && _font == font) return;
            _font = font;
            _center = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Color.white }
            };
            _left = new GUIStyle(_center) { alignment = TextAnchor.MiddleLeft };
        }
    }
}
