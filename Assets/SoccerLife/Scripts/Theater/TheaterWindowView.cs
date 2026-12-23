using System;
using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 3D 劇の会話ウィンドウ・名前札・次へしるし・結果枠・頭横のしるしを 1920×1080 座標で描画するビュー。
    /// 素材は Resources/Theater/Ui/ の 2 倍解像度 PNG を使用する。
    /// </summary>
    public sealed class TheaterWindowView : IDisposable
    {
        const string UiResPrefix = "Theater/Ui/";

        // 会話ウィンドウ（Figma: adv_talk_A / left / center）
        const float WindowW = 1208f;
        const float WindowH = 192f;
        const float WindowY = 872f;
        const float WindowXLeft = 106f;
        const float WindowXCenter = 356f;
        const float WindowXRight = 606f;

        // 性別の色の縦棒
        const float BarOffsetX = 44f;
        const float BarY = 948f;
        const float BarW = 8f;
        const float BarH = 64f;
        static readonly Color FemaleBarColor = new Color(0xE5 / 255f, 0x8A / 255f, 0xA6 / 255f, 1f);
        static readonly Color MaleBarColor = new Color(0x70 / 255f, 0xA8 / 255f, 0xC4 / 255f, 1f);

        // セリフ（左上そろえ・最大 2 行・行の高さ 48）
        const float SpeechOffsetX = 78f;
        const float SpeechY = 944f;
        const float SpeechW = 980f;
        const float SpeechLineH = 48f;
        const int SpeechMaxFont = 36;
        const int SpeechMinFont = 30;
        static readonly Color BodyTextColor = new Color(0x29 / 255f, 0x2E / 255f, 0x38 / 255f, 1f);

        // 名前の札（300×92, y=836）
        const float TagW = 300f;
        const float TagH = 92f;
        const float TagY = 836f;
        const float TagOffsetXLeft = 58f;
        const float TagOffsetXRight = 850f;
        const float TagTextInsetX = 28f;
        const float TagTextMaxW = 244f;
        const float TagTitleOffsetY = 10f;
        const float TagNameOffsetY = 38f;
        const int TagTitleMaxFont = 21;
        const int TagTitleMinFont = 13;
        const int TagNameMaxFont = 34;
        const int TagNameMinFont = 18;
        static readonly Color FemaleTitleColor = new Color(0xFF / 255f, 0xD9 / 255f, 0xE3 / 255f, 1f);
        static readonly Color MaleTitleColor = new Color(0xCC / 255f, 0xE8 / 255f, 0xF2 / 255f, 1f);

        // 次へのしるし（64×64、上下 ±4）
        const float NextMarkSize = 64f;
        const float NextMarkOffsetX = 1067f;
        const float NextMarkY = 955f;
        const float NextMarkBobAmp = 4f;
        const float NextMarkBobFreq = 4.2f;

        // 結果の 1 文（246, 900, 1428×142）
        const float ResultX = 246f;
        const float ResultY = 900f;
        const float ResultW = 1428f;
        const float ResultH = 142f;
        const float ResultTextPadX = 108f;
        const float ResultNextMarkX = ResultX + ResultW - 96f;
        const float ResultNextMarkY = ResultY + ResultH - 76f;

        Texture2D _windowTex;
        Texture2D _nameTagFemaleTex;
        Texture2D _nameTagMaleTex;
        Texture2D _nextMarkTex;
        Texture2D _resultFrameTex;
        Texture2D _capsuleTex;
        bool _texturesLoaded;

        Font _font;
        GUIStyle _speechStyle;
        GUIStyle _tagTitleStyle;
        GUIStyle _tagNameStyle;
        GUIStyle _resultStyle;
        GUIStyle _markStyle;
        readonly GUIContent _measureContent = new GUIContent();

        // セリフ折り返しキャッシュ（全文が変わったときだけ再計算）
        string _cachedSpeechFull;
        int _cachedSpeechFontSize = SpeechMaxFont;
        string _cachedLine1 = "";
        string _cachedLine2 = "";
        int _cachedLine2StartIndex;

        bool _disposed;

        void EnsureResources()
        {
            if (!_texturesLoaded)
            {
                _texturesLoaded = true;
                _windowTex = Resources.Load<Texture2D>(UiResPrefix + "adv_window");
                _nameTagFemaleTex = Resources.Load<Texture2D>(UiResPrefix + "adv_name_tag_female");
                _nameTagMaleTex = Resources.Load<Texture2D>(UiResPrefix + "adv_name_tag_male");
                _nextMarkTex = Resources.Load<Texture2D>(UiResPrefix + "adv_next_mark");
                _resultFrameTex = Resources.Load<Texture2D>(UiResPrefix + "adv_result_frame");
                _capsuleTex = BuildCapsuleTexture(16, 128);
            }

            if (_speechStyle != null) return;
            _font = JapaneseFont.Resolve();
            _speechStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = SpeechMaxFont,
                fontStyle = FontStyle.Normal,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = BodyTextColor }
            };
            _tagTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = TagTitleMaxFont,
                fontStyle = FontStyle.Normal,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = FemaleTitleColor }
            };
            _tagNameStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = TagNameMaxFont,
                fontStyle = FontStyle.Normal,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Color.white }
            };
            _resultStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = SpeechMaxFont,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = BodyTextColor }
            };
            _markStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 44,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
        }

        public void DrawStageAndOverlay(TheaterDirector director, List<TheaterDirector.ActiveMarkInfo> marksBuf, float animTime)
        {
            if (_disposed || director == null) return;
            EnsureResources();

            // 画面いっぱい（16:9）に 3D 舞台を描く
            var rt = director.Set != null ? director.Set.Texture : null;
            if (rt != null)
                GUI.DrawTexture(new Rect(0f, 0f, 1920f, 1080f), rt, ScaleMode.StretchToFill, false);
            else
                Fill(new Rect(0f, 0f, 1920f, 1080f), Color.black);

            // 頭の横のしるし（1.5 秒）
            if (marksBuf != null)
            {
                director.GetActiveMarks(marksBuf);
                for (int i = 0; i < marksBuf.Count; i++)
                    DrawMark(marksBuf[i]);
            }

            if (director.Mode == TheaterDirector.PlayMode.Speech)
                DrawSpeechWindow(director, animTime);
            else if (director.Mode == TheaterDirector.PlayMode.Result)
                DrawResultWindow(director.ResultText, animTime);
        }

        void DrawSpeechWindow(TheaterDirector director, float animTime)
        {
            float wX = director.SpeakerWindowSide == SpeechWindowSide.Left
                ? WindowXLeft
                : (director.SpeakerWindowSide == SpeechWindowSide.Right ? WindowXRight : WindowXCenter);
            bool isMale = director.SpeakerGender == Gender.Male;

            // 枠 adv_window
            if (_windowTex != null)
                GUI.DrawTexture(new Rect(wX, WindowY, WindowW, WindowH), _windowTex, ScaleMode.StretchToFill, true);

            // 性別の色の縦棒
            Color barColor = isMale ? MaleBarColor : FemaleBarColor;
            var prevColor = GUI.color;
            GUI.color = barColor;
            GUI.DrawTexture(new Rect(wX + BarOffsetX, BarY, BarW, BarH), _capsuleTex != null ? _capsuleTex : Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.color = prevColor;

            // 名前の札（左・中央ウィンドウは W+58、右ウィンドウは W+850。色は話す人の性別）
            float tagX = director.SpeakerWindowSide == SpeechWindowSide.Right
                ? wX + TagOffsetXRight
                : wX + TagOffsetXLeft;
            var tagTex = isMale ? _nameTagMaleTex : _nameTagFemaleTex;
            if (tagTex != null)
                GUI.DrawTexture(new Rect(tagX, TagY, TagW, TagH), tagTex, ScaleMode.StretchToFill, true);

            // 札の上の段（役職・ポジション）
            string title = director.SpeakerTitle;
            if (!string.IsNullOrEmpty(title))
            {
                _tagTitleStyle.normal.textColor = isMale ? MaleTitleColor : FemaleTitleColor;
                _tagTitleStyle.fontSize = FitSingleLineFontSize(title, _tagTitleStyle, TagTextMaxW, TagTitleMaxFont, TagTitleMinFont);
                GUI.Label(new Rect(tagX + TagTextInsetX, TagY + TagTitleOffsetY, TagTextMaxW, 30f), title, _tagTitleStyle);
            }

            // 札の下の段（名前）
            string speakerName = director.SpeakerName;
            if (!string.IsNullOrEmpty(speakerName))
            {
                _tagNameStyle.fontSize = FitSingleLineFontSize(speakerName, _tagNameStyle, TagTextMaxW, TagNameMaxFont, TagNameMinFont);
                GUI.Label(new Rect(tagX + TagTextInsetX, TagY + TagNameOffsetY, TagTextMaxW, 46f), speakerName, _tagNameStyle);
            }

            // セリフ（最大 2 行・行の高さ 48、はみ出すときは 30 まで縮小）
            DrawSpeechText(wX + SpeechOffsetX, SpeechY, director.FullSpeech, director.VisibleSpeech);

            // 次へのしるし（全文が出たあとだけ、ゆっくり上下 ±4）
            if (!director.IsSpeechRevealing && _nextMarkTex != null)
            {
                float bob = Mathf.Sin(animTime * NextMarkBobFreq) * NextMarkBobAmp;
                GUI.DrawTexture(new Rect(wX + NextMarkOffsetX, NextMarkY + bob, NextMarkSize, NextMarkSize), _nextMarkTex, ScaleMode.StretchToFill, true);
            }
        }

        void DrawSpeechText(float x, float y, string fullText, string visibleText)
        {
            if (string.IsNullOrEmpty(fullText) || string.IsNullOrEmpty(visibleText)) return;
            EnsureSpeechLayout(fullText);

            _speechStyle.fontSize = _cachedSpeechFontSize;
            int visLen = visibleText.Length;

            if (!string.IsNullOrEmpty(_cachedLine1))
            {
                int l1Count = Mathf.Min(visLen, _cachedLine1.Length);
                if (l1Count > 0)
                {
                    string s1 = l1Count == _cachedLine1.Length ? _cachedLine1 : _cachedLine1.Substring(0, l1Count);
                    GUI.Label(new Rect(x, y, SpeechW, SpeechLineH), s1, _speechStyle);
                }
            }

            if (!string.IsNullOrEmpty(_cachedLine2) && visLen > _cachedLine2StartIndex)
            {
                int l2Count = Mathf.Min(visLen - _cachedLine2StartIndex, _cachedLine2.Length);
                if (l2Count > 0)
                {
                    string s2 = l2Count == _cachedLine2.Length ? _cachedLine2 : _cachedLine2.Substring(0, l2Count);
                    GUI.Label(new Rect(x, y + SpeechLineH, SpeechW, SpeechLineH), s2, _speechStyle);
                }
            }
        }

        void EnsureSpeechLayout(string fullText)
        {
            if (string.Equals(_cachedSpeechFull, fullText, StringComparison.Ordinal)) return;
            _cachedSpeechFull = fullText;

            for (int size = SpeechMaxFont; size >= SpeechMinFont; size--)
            {
                _speechStyle.fontSize = size;
                if (TryWrapTwoLines(fullText, _speechStyle, SpeechW, out string l1, out string l2, out int l2Start))
                {
                    _cachedSpeechFontSize = size;
                    _cachedLine1 = l1;
                    _cachedLine2 = l2;
                    _cachedLine2StartIndex = l2Start;
                    return;
                }
            }

            // 30 でも 2 行を超える場合は 30 で折り返して収まるぶんを描く
            _speechStyle.fontSize = SpeechMinFont;
            WrapTwoLinesForce(fullText, _speechStyle, SpeechW, out _cachedLine1, out _cachedLine2, out _cachedLine2StartIndex);
            _cachedSpeechFontSize = SpeechMinFont;
        }

        bool TryWrapTwoLines(string text, GUIStyle style, float maxWidth, out string line1, out string line2, out int line2Start)
        {
            line1 = "";
            line2 = "";
            line2Start = text.Length;

            int nl = text.IndexOf('\n');
            if (nl >= 0)
            {
                string part1 = text.Substring(0, nl);
                string part2 = text.Substring(nl + 1).Replace("\n", "");
                if (MeasureWidth(part1, style) <= maxWidth && MeasureWidth(part2, style) <= maxWidth)
                {
                    line1 = part1;
                    line2 = part2;
                    line2Start = nl + 1;
                    return true;
                }
                return false;
            }

            if (MeasureWidth(text, style) <= maxWidth)
            {
                line1 = text;
                return true;
            }

            int split = FindBreakIndex(text, style, maxWidth);
            if (split <= 0) split = 1;
            string l1 = text.Substring(0, split);
            string l2 = text.Substring(split);
            if (MeasureWidth(l2, style) <= maxWidth)
            {
                line1 = l1;
                line2 = l2;
                line2Start = split;
                return true;
            }
            return false;
        }

        void WrapTwoLinesForce(string text, GUIStyle style, float maxWidth, out string line1, out string line2, out int line2Start)
        {
            string flat = text.Replace("\n", "");
            int split = FindBreakIndex(flat, style, maxWidth);
            if (split <= 0) split = Mathf.Min(1, flat.Length);
            line1 = flat.Substring(0, split);
            line2 = split < flat.Length ? flat.Substring(split) : "";
            line2Start = split;
        }

        int FindBreakIndex(string text, GUIStyle style, float maxWidth)
        {
            int best = 0;
            for (int i = 1; i <= text.Length; i++)
            {
                if (MeasureWidth(text.Substring(0, i), style) <= maxWidth)
                    best = i;
                else
                    break;
            }
            return best;
        }

        int FitSingleLineFontSize(string text, GUIStyle style, float maxWidth, int maxSize, int minSize)
        {
            for (int size = maxSize; size >= minSize; size--)
            {
                style.fontSize = size;
                if (MeasureWidth(text, style) <= maxWidth)
                    return size;
            }
            return minSize;
        }

        float MeasureWidth(string text, GUIStyle style)
        {
            _measureContent.text = text;
            return style.CalcSize(_measureContent).x;
        }

        void DrawResultWindow(string resultText, float animTime)
        {
            if (_resultFrameTex != null)
                GUI.DrawTexture(new Rect(ResultX, ResultY, ResultW, ResultH), _resultFrameTex, ScaleMode.StretchToFill, true);

            if (!string.IsNullOrEmpty(resultText))
            {
                float textW = ResultW - ResultTextPadX * 2f;
                int size = FitSingleLineFontSize(resultText, _resultStyle, textW, SpeechMaxFont, SpeechMinFont);
                _resultStyle.fontSize = size;
                GUI.Label(new Rect(ResultX + ResultTextPadX, ResultY + 14f, textW, ResultH - 28f), resultText, _resultStyle);
            }

            if (_nextMarkTex != null)
            {
                float bob = Mathf.Sin(animTime * NextMarkBobFreq) * NextMarkBobAmp;
                GUI.DrawTexture(new Rect(ResultNextMarkX, ResultNextMarkY + bob, NextMarkSize, NextMarkSize), _nextMarkTex, ScaleMode.StretchToFill, true);
            }
        }

        void DrawMark(TheaterDirector.ActiveMarkInfo m)
        {
            float pop = Mathf.Sin(Mathf.Min(1f, m.NormalizedTime * 4f) * Mathf.PI * 0.5f);
            float floatY = -14f * m.NormalizedTime;
            float alpha = m.NormalizedTime > 0.8f ? Mathf.Clamp01((1f - m.NormalizedTime) / 0.2f) : 1f;
            float size = 78f * (0.65f + 0.35f * pop);
            var r = new Rect(m.GuiPos1920.x - size * 0.5f, m.GuiPos1920.y - size * 0.5f + floatY, size, size);

            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(0.22f, 0.28f, 0.40f, 0.85f * alpha));
            Fill(r, new Color(1f, 1f, 1f, 0.94f * alpha));

            string glyph;
            Color glyphColor;
            switch (m.Type)
            {
                case "キラキラ":
                    glyph = "★";
                    glyphColor = new Color(0.96f, 0.72f, 0.08f, alpha);
                    break;
                case "ハート":
                    glyph = "♥";
                    glyphColor = new Color(0.95f, 0.30f, 0.50f, alpha);
                    break;
                case "！":
                    glyph = "！";
                    glyphColor = new Color(0.90f, 0.20f, 0.18f, alpha);
                    break;
                case "？":
                    glyph = "？";
                    glyphColor = new Color(0.18f, 0.45f, 0.88f, alpha);
                    break;
                case "怒り":
                    glyph = "♯";
                    glyphColor = new Color(0.88f, 0.16f, 0.16f, alpha);
                    break;
                case "汗":
                    glyph = "；";
                    glyphColor = new Color(0.22f, 0.62f, 0.95f, alpha);
                    break;
                case "涙":
                    glyph = "・";
                    glyphColor = new Color(0.25f, 0.66f, 0.96f, alpha);
                    break;
                default:
                    glyph = m.Type;
                    glyphColor = new Color(0.18f, 0.22f, 0.30f, alpha);
                    break;
            }

            var prevText = _markStyle.normal.textColor;
            _markStyle.normal.textColor = glyphColor;
            GUI.Label(r, glyph, _markStyle);
            _markStyle.normal.textColor = prevText;
            GUI.color = prev;
        }

        static Texture2D BuildCapsuleTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "TheaterGenderBarCapsule",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            float r = w * 0.5f;
            float cx = w * 0.5f;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float dist;
                    if (py < r)
                        dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, r));
                    else if (py > h - r)
                        dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, h - r));
                    else
                        dist = Mathf.Abs(px - cx);
                    float a = Mathf.Clamp01(r - dist + 0.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_capsuleTex != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_capsuleTex);
                else UnityEngine.Object.DestroyImmediate(_capsuleTex);
                _capsuleTex = null;
            }
        }
    }
}
