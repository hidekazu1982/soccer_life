using System;
using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 3D 劇の会話ウィンドウ・名前札・次へしるし・結果枠・頭横のしるしを 1920×1080 座標で描画するビュー。
    /// 白の角丸と紺の文字のフラットな見た目（影・グラデーション・ふちどりは使わない）。
    /// </summary>
    public sealed class TheaterWindowView : IDisposable
    {
        internal static readonly Color Navy = new Color32(0x22, 0x30, 0x4A, 0xFF);
        internal static readonly Color Yellow = new Color32(0xFF, 0xD2, 0x3F, 0xFF);
        static readonly Color MaleColor = new Color32(0x2E, 0x7B, 0xE6, 0xFF);
        static readonly Color FemaleColor = new Color32(0xE0, 0x55, 0x7F, 0xFF);
        const float WindowRadius = 36f;

        // 会話ウィンドウ
        const float WindowW = 1208f;
        const float WindowH = 184f;
        const float WindowY = 868f;
        const float WindowXLeft = 106f;
        const float WindowXCenter = 356f;
        const float WindowXRight = 606f;

        // セリフ（最大 2 行・行の高さ 50）
        const float SpeechOffsetX = 60f;
        const float SpeechOffsetY = 62f;
        const float SpeechW = 1040f;
        const float SpeechLineH = 50f;
        const int SpeechMaxFont = 36;
        const int SpeechMinFont = 30;

        // 名前の札。窓の左上に重ねる。幅は文字に合わせる
        const float TagOffsetX = 36f;
        const float TagY = 828f;
        const float TagH = 76f;
        const float TagMaxW = 560f;
        const float TagPad = 14f;       // 札の端から、役職の白い札まで
        const float TagTitlePad = 24f;  // 役職の文字の左右
        const float TagTitleMaxW = 200f;
        const float TagNameGap = 22f;   // 役職の札と名前の間
        const float TagNamePad = 42f;   // 名前の右（役職が無いときは左も）
        const int TagTitleMaxFont = 22;
        const int TagTitleMinFont = 13;
        const int TagNameMaxFont = 34;
        const int TagNameMinFont = 18;

        // 次へのしるし（紺の三角。上下 ±4）
        const float NextMarkW = 34f;
        const float NextMarkH = 24f;
        const float NextMarkRight = 44f;  // 窓の右端から
        const float NextMarkBottom = 32f; // 窓の下端から
        const float NextMarkBobAmp = 4f;
        const float NextMarkBobFreq = 4.2f;
        const float MarkSize = 150f; // 感情の吹き出し（しっぽ込み）

        // 結果の 1 文（246, 900, 1428×142）
        const float ResultX = 246f;
        const float ResultY = 900f;
        const float ResultW = 1428f;
        const float ResultH = 142f;
        const float ResultTextPadX = 108f;

        Texture2D _nextMarkTex;

        Font _font;
        GUIStyle _speechStyle;
        GUIStyle _tagTitleStyle;
        GUIStyle _tagNameStyle;
        GUIStyle _resultStyle;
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
            if (_nextMarkTex == null) _nextMarkTex = BuildTriangleTexture(68, 48);

            if (_speechStyle != null) return;
            _font = JapaneseFont.Resolve();
            _speechStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = SpeechMaxFont,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Navy }
            };
            _tagTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = TagTitleMaxFont,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = FemaleColor }
            };
            _tagNameStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = TagNameMaxFont,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Color.white }
            };
            _resultStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = SpeechMaxFont,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Navy }
            };
        }

        public void DrawStageAndOverlay(TheaterDirector director, List<TheaterDirector.ActiveMarkInfo> marksBuf, float animTime, Action drawCards = null)
        {
            if (_disposed || director == null || director.IsPreparing) return; // 役者を作っている間は、下の黒い幕のまま
            EnsureResources();

            // 画面いっぱいに 3D 舞台を描く（横長の画面では左右にはみ出す）
            var rt = director.Set != null ? director.Set.Texture : null;
            if (rt != null)
                GUI.DrawTexture(director.Set.ViewRect1920, rt, ScaleMode.StretchToFill, false);
            else
                Fill(new Rect(0f, 0f, 1920f, 1080f), Color.black);

            // 頭の横のしるし（1.5 秒）
            if (marksBuf != null)
            {
                director.GetActiveMarks(marksBuf);
                for (int i = 0; i < marksBuf.Count; i++)
                    DrawMark(marksBuf[i]);
            }

            if (drawCards != null) drawCards();

            if (director.Mode == TheaterDirector.PlayMode.Recap)
                DrawResultWindow(director.RecapText, animTime);
            else if (director.Mode == TheaterDirector.PlayMode.Speech)
                DrawSpeechWindow(director, animTime);
            else if (director.Mode == TheaterDirector.PlayMode.Result)
                DrawResultWindow(director.ResultText, animTime);
        }

        void DrawSpeechWindow(TheaterDirector director, float animTime)
        {
            float wX = director.SpeakerWindowSide == SpeechWindowSide.Left
                ? WindowXLeft
                : (director.SpeakerWindowSide == SpeechWindowSide.Right ? WindowXRight : WindowXCenter);
            var window = new Rect(wX, WindowY, WindowW, WindowH);
            FillRound(window, Color.white, WindowRadius);
            DrawNameTag(wX + TagOffsetX, director.SpeakerTitle, director.SpeakerName, director.SpeakerGender == Gender.Male ? MaleColor : FemaleColor);

            // セリフ（最大 2 行、はみ出すときは 30 まで縮小）
            DrawSpeechText(wX + SpeechOffsetX, WindowY + SpeechOffsetY, director.FullSpeech, director.VisibleSpeech);

            // 次へのしるし（全文が出たあとだけ。選ぶのを待っている間はタップで進まないので出さない）
            if (!director.IsSpeechRevealing && !director.AwaitingChoice) DrawNextMark(window, animTime);
        }

        /// <summary>名前の札。色は話す人の性別。中の白い札に役職・ポジション、その右に名前。長い名前は小さくして収める。</summary>
        void DrawNameTag(float x, string title, string speakerName, Color color)
        {
            bool hasTitle = !string.IsNullOrEmpty(title);
            float titleW = 0f;
            float nameX = TagNamePad;
            if (hasTitle)
            {
                _tagTitleStyle.fontSize = FitSingleLineFontSize(title, _tagTitleStyle, TagTitleMaxW, TagTitleMaxFont, TagTitleMinFont);
                titleW = Mathf.Min(MeasureWidth(title, _tagTitleStyle), TagTitleMaxW) + TagTitlePad * 2f;
                nameX = TagPad + titleW + TagNameGap;
            }

            speakerName = speakerName ?? "";
            float nameMaxW = TagMaxW - nameX - TagNamePad;
            _tagNameStyle.fontSize = FitSingleLineFontSize(speakerName, _tagNameStyle, nameMaxW, TagNameMaxFont, TagNameMinFont);
            float nameW = Mathf.Min(MeasureWidth(speakerName, _tagNameStyle), nameMaxW);
            FillRound(new Rect(x, TagY, nameX + nameW + TagNamePad, TagH), color, TagH * 0.5f);
            if (hasTitle)
            {
                var badge = new Rect(x + TagPad, TagY + TagPad, titleW, TagH - TagPad * 2f);
                FillRound(badge, Color.white, badge.height * 0.5f);
                _tagTitleStyle.normal.textColor = color;
                GUI.Label(badge, title, _tagTitleStyle);
            }

            GUI.Label(new Rect(x + nameX, TagY, nameW, TagH), speakerName, _tagNameStyle);
        }

        void DrawNextMark(Rect window, float animTime)
        {
            float bob = Mathf.Sin(animTime * NextMarkBobFreq) * NextMarkBobAmp;
            var prev = GUI.color;
            GUI.color = Navy;
            GUI.DrawTexture(new Rect(window.xMax - NextMarkRight - NextMarkW, window.yMax - NextMarkBottom - NextMarkH + bob, NextMarkW, NextMarkH),
                _nextMarkTex, ScaleMode.StretchToFill, true);
            GUI.color = prev;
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
            var window = new Rect(ResultX, ResultY, ResultW, ResultH);
            FillRound(window, Color.white, WindowRadius);

            if (!string.IsNullOrEmpty(resultText))
            {
                float textW = ResultW - ResultTextPadX * 2f;
                int size = FitSingleLineFontSize(resultText, _resultStyle, textW, SpeechMaxFont, SpeechMinFont);
                _resultStyle.fontSize = size;
                GUI.Label(new Rect(ResultX + ResultTextPadX, ResultY + 14f, textW, ResultH - 28f), resultText, _resultStyle);
            }

            DrawNextMark(window, animTime);
        }

        /// <summary>頭の横のしるし（感情の吹き出し）。しっぽの先を支点に、ぽんと出して少し浮かせ、最後に消す。</summary>
        void DrawMark(TheaterDirector.ActiveMarkInfo m)
        {
            var tex = TheaterEmotes.Load(m.Type, m.TailLeft);
            if (tex == null) return;

            float t = Mathf.Clamp01(m.NormalizedTime / 0.18f);
            // 0 → 1.12 → 1 と少し行きすぎて戻る
            float pop = t < 0.7f
                ? Mathf.Lerp(0.3f, 1.12f, Mathf.Sin(t / 0.7f * Mathf.PI * 0.5f))
                : Mathf.Lerp(1.12f, 1f, (t - 0.7f) / 0.3f);
            float floatY = -10f * m.NormalizedTime;
            float alpha = m.NormalizedTime > 0.85f ? Mathf.Clamp01((1f - m.NormalizedTime) / 0.15f) : 1f;

            float baseSize = MarkSize * m.Scale;
            float size = baseSize * pop;
            // しっぽの先（絵の左下 0.14, 0.90。右向きは左右逆）が動かないように置く
            float tailU = m.TailLeft ? 0.14f : 0.86f;
            const float tailV = 0.90f;
            float tipX = m.GuiPos1920.x + (tailU - 0.5f) * baseSize;
            float tipY = m.GuiPos1920.y + (tailV - 0.5f) * baseSize + floatY;
            var r = new Rect(tipX - tailU * size, tipY - tailV * size, size, size);

            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true);
            GUI.color = prev;
        }

        /// <summary>角丸の面。影やふちは付けない。</summary>
        internal static void FillRound(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        /// <summary>下向きの三角（白。描くときに色を付ける）。</summary>
        static Texture2D BuildTriangleTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "TheaterNextMark",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[w * h];
            float slope = Mathf.Sqrt(1f + 0.25f * w * w / (h * h)); // 斜めの辺までの距離を、横の長さから出す
            for (int y = 0; y < h; y++)
            {
                float half = w * 0.5f * (y + 0.5f) / h; // 絵の下が y=0。上ほど広い
                for (int x = 0; x < w; x++)
                {
                    float inside = (half - Mathf.Abs(x + 0.5f - w * 0.5f)) / slope;
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(inside + 0.5f) * 255f));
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
            if (_nextMarkTex != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_nextMarkTex);
                else UnityEngine.Object.DestroyImmediate(_nextMarkTex);
                _nextMarkTex = null;
            }
        }
    }
}
