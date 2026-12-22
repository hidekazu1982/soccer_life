using System;
using System.Collections.Generic;
using SoccerClub.Core;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// デバッグビルドだけに出す「デバッグ」ボタンと、その上に開くメニュー。
    /// 項目は <see cref="Add"/> で増やす。見出し（Section）を押して開閉し、画面からはみ出すときはスクロールできる。
    /// </summary>
    public sealed class DebugMenuView
    {
        public sealed class Entry
        {
            public string Section;
            public string Label;
            public Color Color;
            /// <summary>実行できたら true。</summary>
            public Func<bool> Run;
        }

        const float PanelWidth = 440f;
        const float PanelGap = 12f;
        const float ScreenMarginY = 24f;
        const float Pad = 16f;
        const float TitleHeight = 40f;
        const float NoteHeight = 30f;
        const float HeaderGap = 8f;
        const float SectionHeight = 48f;
        const float SectionGap = 8f;
        const float ItemHeight = 56f;
        const float ItemGap = 8f;
        const float ScrollBarWidth = 5f;
        const float ScrollBarGap = 6f;
        const float DragThreshold = 16f;
        const float WheelStep = 40f;

        static readonly Color PanelColor = new Color(0.08f, 0.10f, 0.12f, 0.94f);
        static readonly Color ToggleColor = new Color(0.30f, 0.30f, 0.34f, 1f);
        static readonly Color ToggleOpenColor = new Color(0.55f, 0.22f, 0.50f, 1f);
        static readonly Color SectionBgColor = new Color(0.16f, 0.20f, 0.25f, 1f);
        static readonly Color SectionOpenBgColor = new Color(0.24f, 0.31f, 0.40f, 1f);
        static readonly Color DisabledColor = new Color(0.32f, 0.32f, 0.32f, 1f);
        static readonly Color ScrollTrackColor = new Color(1f, 1f, 1f, 0.14f);
        static readonly Color ScrollThumbColor = new Color(1f, 1f, 1f, 0.65f);

        readonly List<Entry> _entries = new List<Entry>();
        readonly List<string> _sections = new List<string>();
        readonly GUIContent _fitContent = new GUIContent();
        bool _open;
        string _openSection;
        float _scrollY;
        bool _pressingPanel;
        bool _dragging;
        Vector2 _pressPos;
        float _lastDragY;
        Font _font;
        GUIStyle _toggle;
        GUIStyle _title;
        GUIStyle _sectionLeft;
        GUIStyle _sectionRight;
        GUIStyle _item;
        GUIStyle _note;

        public bool IsOpen => _open;

        public void Close()
        {
            _open = false;
            ResetPointer();
        }

        void ResetPointer()
        {
            _pressingPanel = false;
            _dragging = false;
        }

        public void Add(string section, string label, Color color, Func<bool> run)
        {
            if (!_sections.Contains(section)) _sections.Add(section);
            _entries.Add(new Entry { Section = section, Label = label, Color = color, Run = run });
        }

        /// <summary>開いている間は画面全体を受け持つ（外側のクリックで建物が反応しないように）。</summary>
        public bool Hits(Rect button, Vector2 mouse)
        {
            return _open || button.Contains(mouse);
        }

        int CountEntries(string section)
        {
            int count = 0;
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Section == section) count++;
            return count;
        }

        float ComputeContentHeight()
        {
            float height = 0f;
            for (int s = 0; s < _sections.Count; s++)
            {
                if (s > 0) height += SectionGap;
                height += SectionHeight;
                if (_sections[s] == _openSection)
                {
                    int count = CountEntries(_sections[s]);
                    if (count > 0)
                        height += ItemGap + count * (ItemHeight + ItemGap) - ItemGap;
                }
            }
            return height;
        }

        float ComputeSectionTop(string section)
        {
            float y = 0f;
            for (int s = 0; s < _sections.Count; s++)
            {
                if (s > 0) y += SectionGap;
                if (_sections[s] == section) return y;
                y += SectionHeight;
                if (_sections[s] == _openSection)
                {
                    int count = CountEntries(_sections[s]);
                    if (count > 0)
                        y += ItemGap + count * (ItemHeight + ItemGap) - ItemGap;
                }
            }
            return 0f;
        }

        /// <summary>
        /// ボタンとメニューを描く。押された項目を返す（なければ null）。
        /// enabled が false の間は項目を灰色にして押せなくする。
        /// </summary>
        public Entry Draw(Rect button, Vector2 mouse, bool enabled, string disabledNote, Font font)
        {
            EnsureStyles(font);
            var ev = Event.current;
            bool down = ev != null && ev.type == EventType.MouseDown && ev.button == 0;
            bool drag = ev != null && ev.type == EventType.MouseDrag && ev.button == 0;
            bool released = ev != null && ev.type == EventType.MouseUp && ev.button == 0;
            bool wheel = ev != null && ev.type == EventType.ScrollWheel;

            Fill(button, _open ? ToggleOpenColor : ToggleColor);
            GUI.Label(button, _open ? "デバッグ ▼" : "デバッグ ▲", _toggle);
            if (released && !_dragging && button.Contains(mouse))
            {
                _open = !_open;
                ResetPointer();
                ev.Use();
                return null;
            }

            if (!_open) return null;

            bool showNote = !enabled && !string.IsNullOrEmpty(disabledNote);
            float headerHeight = TitleHeight + (showNote ? NoteHeight : 0f) + HeaderGap;
            float contentHeight = ComputeContentHeight();
            var panel = PanelRect(button, headerHeight, contentHeight);
            var viewRect = new Rect(
                panel.x + Pad,
                panel.y + Pad + headerHeight,
                panel.width - Pad * 2f,
                Mathf.Max(0f, panel.height - Pad * 2f - headerHeight));

            float maxScroll = Mathf.Max(0f, contentHeight - viewRect.height);
            _scrollY = Mathf.Clamp(_scrollY, 0f, maxScroll);

            // スクロール（マウスホイール・指の上下ドラッグ）
            if (wheel && maxScroll > 0f && panel.Contains(mouse))
            {
                _scrollY = Mathf.Clamp(_scrollY + ev.delta.y * WheelStep, 0f, maxScroll);
                ev.Use();
            }

            if (down && panel.Contains(mouse))
            {
                _pressingPanel = true;
                _dragging = false;
                _pressPos = mouse;
                _lastDragY = mouse.y;
                ev.Use();
            }
            else if (drag && _pressingPanel)
            {
                if (!_dragging && Vector2.Distance(mouse, _pressPos) > DragThreshold)
                    _dragging = true;
                if (_dragging && maxScroll > 0f)
                {
                    float dy = mouse.y - _lastDragY;
                    _scrollY = Mathf.Clamp(_scrollY - dy, 0f, maxScroll);
                }
                _lastDragY = mouse.y;
                ev.Use();
            }

            bool tapClick = false;
            bool wasPressing = _pressingPanel;
            bool wasDragging = _dragging;
            if (released)
            {
                if (wasPressing && Vector2.Distance(mouse, _pressPos) > DragThreshold)
                    wasDragging = true;
                ResetPointer();
                tapClick = !wasDragging;
            }

            Fill(panel, PanelColor);
            float headerX = panel.x + Pad;
            float headerW = panel.width - Pad * 2f;
            float headerY = panel.y + Pad;
            GUI.Label(new Rect(headerX, headerY, headerW, TitleHeight), "デバッグメニュー", _title);
            if (showNote)
                GUI.Label(new Rect(headerX, headerY + TitleHeight, headerW, NoteHeight), disabledNote, _note);

            bool scrollable = maxScroll > 0.5f;
            float rowWidth = scrollable ? viewRect.width - ScrollBarWidth - ScrollBarGap : viewRect.width;
            bool inView = viewRect.Contains(mouse);
            Vector2 localMouse = mouse - viewRect.position;

            Entry picked = null;
            string toggledSection = null;

            GUI.BeginGroup(viewRect);
            float y = 0f;
            for (int s = 0; s < _sections.Count; s++)
            {
                if (s > 0) y += SectionGap;
                string secName = _sections[s];
                bool isOpenSec = secName == _openSection;
                int count = CountEntries(secName);
                float drawY = y - _scrollY;
                var secRect = new Rect(0f, drawY, rowWidth, SectionHeight);
                if (drawY + SectionHeight >= 0f && drawY <= viewRect.height)
                {
                    Fill(secRect, isOpenSec ? SectionOpenBgColor : SectionBgColor);
                    GUI.Label(new Rect(secRect.x + 12f, secRect.y, secRect.width - 76f, secRect.height), "■ " + secName, _sectionLeft);
                    GUI.Label(new Rect(secRect.xMax - 68f, secRect.y, 56f, secRect.height), (isOpenSec ? "▼ " : "▶ ") + count, _sectionRight);
                    if (tapClick && inView && toggledSection == null && picked == null && secRect.Contains(localMouse))
                        toggledSection = secName;
                }
                y += SectionHeight;

                if (!isOpenSec) continue;

                for (int i = 0; i < _entries.Count; i++)
                {
                    var entry = _entries[i];
                    if (entry.Section != secName) continue;
                    y += ItemGap;
                    float itemDrawY = y - _scrollY;
                    var itemRect = new Rect(0f, itemDrawY, rowWidth, ItemHeight);
                    if (itemDrawY + ItemHeight >= 0f && itemDrawY <= viewRect.height)
                    {
                        Fill(itemRect, enabled ? entry.Color : DisabledColor);
                        DrawFittedLabel(new Rect(itemRect.x + 8f, itemRect.y, itemRect.width - 16f, itemRect.height), entry.Label, _item, 22, 15);
                        if (tapClick && enabled && inView && picked == null && toggledSection == null && itemRect.Contains(localMouse))
                            picked = entry;
                    }
                    y += ItemHeight;
                }
            }
            GUI.EndGroup();

            // 右の端に細いスクロールの印を出す
            if (scrollable)
            {
                var track = new Rect(viewRect.xMax - ScrollBarWidth, viewRect.y, ScrollBarWidth, viewRect.height);
                Fill(track, ScrollTrackColor);
                float thumbH = Mathf.Max(32f, viewRect.height * (viewRect.height / contentHeight));
                float thumbY = viewRect.y + (_scrollY / maxScroll) * (viewRect.height - thumbH);
                Fill(new Rect(track.x, thumbY, ScrollBarWidth, thumbH), ScrollThumbColor);
            }

            if (released)
            {
                if (wasDragging)
                {
                    ev.Use();
                }
                else if (toggledSection != null)
                {
                    _openSection = _openSection == toggledSection ? null : toggledSection;
                    float nextContent = ComputeContentHeight();
                    var nextPanel = PanelRect(button, headerHeight, nextContent);
                    float nextViewHeight = Mathf.Max(0f, nextPanel.height - Pad * 2f - headerHeight);
                    float nextMaxScroll = Mathf.Max(0f, nextContent - nextViewHeight);
                    if (_openSection != null && nextMaxScroll > 0f)
                        _scrollY = Mathf.Clamp(ComputeSectionTop(_openSection), 0f, nextMaxScroll);
                    else
                        _scrollY = Mathf.Clamp(_scrollY, 0f, nextMaxScroll);
                    ev.Use();
                }
                else if (picked != null)
                {
                    _open = false;
                    ev.Use();
                }
                else if (panel.Contains(mouse))
                {
                    ev.Use();
                }
                else if (!wasPressing)
                {
                    // 外側のクリックは閉じるだけ。日送りボタンなどにはそのまま届ける。
                    _open = false;
                }
            }

            return picked;
        }

        Rect PanelRect(Rect button, float headerHeight, float contentHeight)
        {
            float screenTop = -GameRunner.VerticalEdgeInset;
            float screenBottom = GameRunner.ReferenceHeight + GameRunner.VerticalEdgeInset;
            float minTop = screenTop + ScreenMarginY;
            float maxBottom = screenBottom - ScreenMarginY;
            float panelBottom = Mathf.Min(button.y - PanelGap, maxBottom);
            float maxHeight = Mathf.Max(160f, panelBottom - minTop);
            float desiredHeight = Pad * 2f + headerHeight + contentHeight;
            float height = Mathf.Min(desiredHeight, maxHeight);

            // 右端をボタンに揃える。画面の左にはみ出すときは、左端をボタン（または画面左余白）に揃える。
            float minX = -GameRunner.HorizontalEdgeInset + 12f;
            float x = button.xMax - PanelWidth;
            if (x < minX) x = Mathf.Max(minX, button.x);
            return new Rect(x, panelBottom - height, PanelWidth, height);
        }

        void DrawFittedLabel(Rect rect, string text, GUIStyle style, int maxSize, int minSize)
        {
            _fitContent.text = text;
            int size = maxSize;
            style.fontSize = size;
            float w = style.CalcSize(_fitContent).x;
            if (w > rect.width && size > minSize)
            {
                size = Mathf.Clamp(Mathf.FloorToInt(size * (rect.width / w)), minSize, maxSize);
                style.fontSize = size;
                while (size > minSize && style.CalcSize(_fitContent).x > rect.width)
                {
                    size--;
                    style.fontSize = size;
                }
            }
            GUI.Label(rect, _fitContent, style);
            style.fontSize = maxSize;
        }

        static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void EnsureStyles(Font font)
        {
            if (_toggle != null && _font == font) return;
            _font = font;
            _toggle = Style(22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            _title = Style(26, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            _sectionLeft = Style(21, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.90f, 0.94f, 0.98f, 1f));
            _sectionRight = Style(19, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.75f, 0.84f, 0.92f, 1f));
            _item = Style(22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            _note = Style(18, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(1f, 0.75f, 0.45f, 1f));
        }

        GUIStyle Style(int size, FontStyle fontStyle, TextAnchor anchor, Color color)
        {
            var style = new GUIStyle(GUIStyle.none)
            {
                fontSize = size,
                fontStyle = fontStyle,
                alignment = anchor,
                wordWrap = false,
                clipping = TextClipping.Clip,
                normal = { textColor = color }
            };
            if (_font != null) style.font = _font;
            return style;
        }
    }
}
