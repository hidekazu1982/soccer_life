using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 開発ビルド専用：デバッグメニュー「劇（3D）→ 劇を再生」から台本一覧を選び、
    /// 3D の劇を画面いっぱいに再生・操作（早送り・最初から・時間帯・閉じる）するコントローラー。
    /// </summary>
    public sealed class TheaterTestController : MonoBehaviour
    {
        bool _pickerOpen;
        List<TheaterScriptDef> _scripts;
        TheaterDirector _director;
        TheaterScriptDef _activeScript;
        string _activeNameA;
        string _activeNameB;
        int _activeEmblem = 1;
        bool _fastForward;
        bool _pressedInTopBar;
        TheaterTimeOfDay _timeOfDay = TheaterTimeOfDay.Day;

        readonly List<TheaterDirector.ActiveMarkInfo> _marksBuf = new List<TheaterDirector.ActiveMarkInfo>();

        Font _font;
        GUIStyle _titleStyle;
        GUIStyle _buttonStyle;
        GUIStyle _smallBtnStyle;
        GUIStyle _speakerStyle;
        GUIStyle _speechStyle;
        GUIStyle _hintStyle;
        GUIStyle _resultStyle;
        GUIStyle _markStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Debug.isDebugBuild || Application.isBatchMode) return;
            var go = new GameObject("TheaterTestController");
            DontDestroyOnLoad(go);
            go.AddComponent<TheaterTestController>();
        }

        void Awake()
        {
            Main3DHook.OpenTheaterList = TogglePicker;
            Main3DHook.IsTheaterOpen = IsOpen;
            Main3DHook.DrawTheater = DrawTheaterGui;
            Main3DHook.CloseTheater = CloseAll;
        }

        void OnDestroy()
        {
            CloseAll();
            Main3DHook.OpenTheaterList = null;
            Main3DHook.IsTheaterOpen = null;
            Main3DHook.DrawTheater = null;
            Main3DHook.CloseTheater = null;
        }

        bool IsOpen()
        {
            return _pickerOpen || _director != null;
        }

        bool TogglePicker()
        {
            if (!Debug.isDebugBuild) return false;
            if (IsOpen())
            {
                CloseAll();
                return false;
            }
            Main3DHook.CloseAdvPreview?.Invoke();
            _scripts = TheaterDirector.LoadScripts();
            _pickerOpen = true;
            return true;
        }

        void CloseAll()
        {
            _pickerOpen = false;
            DisposeDirector();
        }

        void DisposeDirector()
        {
            if (_director != null)
            {
                _director.Dispose();
                _director = null;
            }
            _fastForward = false;
        }

        void StartScript(TheaterScriptDef script, bool keepCastAndTime = false)
        {
            Main3DHook.CloseAdvPreview?.Invoke();
            _pickerOpen = false;
            DisposeDirector();

            _activeScript = script;
            if (!keepCastAndTime)
            {
                _timeOfDay = TheaterTimeOfDay.Day;
                PickRandomPlayers(out _activeNameA, out _activeNameB, out _activeEmblem);
            }

            _director = new TheaterDirector(script, _activeNameA, _activeNameB, _activeEmblem, _timeOfDay);
        }

        static void PickRandomPlayers(out string nameA, out string nameB, out int emblem)
        {
            nameA = "選手A";
            nameB = "選手B";
            emblem = 1;
            var runner = FindAnyObjectByType<GameRunner>();
            var club = runner != null && runner.Session != null ? runner.Session.PlayerClub : null;
            if (club == null) return;
            emblem = club.EmblemIndex;
            var squad = club.Squad;
            if (squad == null || squad.Count == 0) return;
            if (squad.Count == 1)
            {
                nameA = squad[0].Name;
                return;
            }
            int i1 = Random.Range(0, squad.Count);
            int i2 = Random.Range(0, squad.Count - 1);
            if (i2 >= i1) i2++;
            nameA = squad[i1].Name;
            nameB = squad[i2].Name;
        }

        void LateUpdate()
        {
            if (_director == null) return;
            float speed = _fastForward ? 3f : 1f;
            _director.Tick(Time.unscaledDeltaTime * speed);
            if (_director != null && _director.IsFinished)
                CloseAll();
        }

        void EnsureStyles()
        {
            if (_buttonStyle != null) return;
            _font = JapaneseFont.Resolve();
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                font = _font,
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _smallBtnStyle = new GUIStyle(GUI.skin.button)
            {
                font = _font,
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _speakerStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            _speechStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 34,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.12f, 0.14f, 0.20f, 1f) }
            };
            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.LowerRight,
                normal = { textColor = new Color(0.36f, 0.42f, 0.54f, 1f) }
            };
            _resultStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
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

        static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        static Matrix4x4 UiFitMatrix()
        {
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            float ox = (Screen.width - 1920f * scale) * 0.5f;
            float oy = (Screen.height - 1080f * scale) * 0.5f;
            return Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
        }

        void DrawTheaterGui()
        {
            if (!Debug.isDebugBuild || !IsOpen()) return;
            EnsureStyles();

            var prevMatrix = GUI.matrix;
            var prevColor = GUI.color;
            GUI.matrix = UiFitMatrix();

            if (_pickerOpen)
                DrawScriptPicker();
            else if (_director != null)
                DrawPlayback();

            GUI.color = prevColor;
            GUI.matrix = prevMatrix;
        }

        void DrawScriptPicker()
        {
            Fill(new Rect(0f, 0f, 1920f, 1080f), new Color(0.05f, 0.08f, 0.12f, 0.94f));
            var panel = new Rect(460f, 220f, 1000f, 640f);
            Fill(new Rect(panel.x - 4f, panel.y - 4f, panel.width + 8f, panel.height + 8f), new Color(0.32f, 0.44f, 0.62f, 0.95f));
            Fill(panel, new Color(0.09f, 0.12f, 0.17f, 0.96f));

            GUI.Label(new Rect(panel.x + 28f, panel.y + 20f, panel.width - 180f, 48f), "劇（3D）台本をえらぶ", _titleStyle);
            if (GUI.Button(new Rect(panel.xMax - 148f, panel.y + 20f, 120f, 44f), "閉じる", _smallBtnStyle))
            {
                CloseAll();
                return;
            }

            float y = panel.y + 92f;
            if (_scripts == null || _scripts.Count == 0)
            {
                GUI.Label(new Rect(panel.x + 28f, y, panel.width - 56f, 48f), "TheaterScripts.csv に台本がありません。", _resultStyle);
            }
            else
            {
                for (int i = 0; i < _scripts.Count; i++)
                {
                    var s = _scripts[i];
                    string label = "【" + s.Trigger + "】 " + s.ScriptId + "  （舞台：" + s.SetName + " / " + s.Steps.Count + "行）";
                    if (GUI.Button(new Rect(panel.x + 28f, y, panel.width - 56f, 64f), label, _buttonStyle))
                    {
                        StartScript(s, keepCastAndTime: false);
                        return;
                    }
                    y += 76f;
                }
            }

            var ev = Event.current;
            if (ev != null && ev.isMouse) ev.Use();
        }

        void DrawPlayback()
        {
            // 画面いっぱい（16:9）に 3D 舞台を描く
            var rt = _director.Set != null ? _director.Set.Texture : null;
            if (rt != null)
                GUI.DrawTexture(new Rect(0f, 0f, 1920f, 1080f), rt, ScaleMode.StretchToFill, false);
            else
                Fill(new Rect(0f, 0f, 1920f, 1080f), Color.black);

            // 頭の横のしるし（1.5 秒）
            _director.GetActiveMarks(_marksBuf);
            for (int i = 0; i < _marksBuf.Count; i++)
                DrawMark(_marksBuf[i]);

            // セリフの吹き出し（画面下部）
            if (_director.Mode == TheaterDirector.PlayMode.Speech)
            {
                var box = new Rect(160f, 770f, 1600f, 250f);
                Fill(new Rect(box.x - 5f, box.y - 5f, box.width + 10f, box.height + 10f), new Color(0.18f, 0.26f, 0.38f, 0.94f));
                Fill(box, new Color(0.98f, 0.99f, 1.0f, 0.94f));

                var nameRect = new Rect(box.x + 24f, box.y - 52f, 340f, 52f);
                Fill(nameRect, new Color(0.16f, 0.30f, 0.56f, 0.96f));
                GUI.Label(nameRect, _director.SpeakerName, _speakerStyle);

                GUI.Label(new Rect(box.x + 36f, box.y + 28f, box.width - 72f, box.height - 70f), _director.VisibleSpeech, _speechStyle);
                string hint = _director.IsSpeechRevealing ? "タップで全文" : "▼ タップで次へ";
                GUI.Label(new Rect(box.x + 36f, box.yMax - 46f, box.width - 68f, 34f), hint, _hintStyle);
            }
            else if (_director.Mode == TheaterDirector.PlayMode.Result)
            {
                var box = new Rect(260f, 790f, 1400f, 180f);
                Fill(new Rect(box.x - 4f, box.y - 4f, box.width + 8f, box.height + 8f), new Color(0.88f, 0.78f, 0.44f, 0.95f));
                Fill(box, new Color(0.10f, 0.14f, 0.22f, 0.92f));
                GUI.Label(new Rect(box.x + 32f, box.y + 20f, box.width - 64f, 100f), _director.ResultText, _resultStyle);
                var origColor = _hintStyle.normal.textColor;
                _hintStyle.normal.textColor = new Color(0.84f, 0.88f, 0.96f, 1f);
                GUI.Label(new Rect(box.x + 32f, box.yMax - 46f, box.width - 64f, 32f), "▼ タップで終わる", _hintStyle);
                _hintStyle.normal.textColor = origColor;
            }

            // 右上の操作バー（押したタップでセリフが進まないよう専用領域で先に処理）
            var topBar = new Rect(1224f, 20f, 676f, 62f);
            Fill(topBar, new Color(0.06f, 0.09f, 0.14f, 0.76f));

            float bx = topBar.x + 10f;
            float by = topBar.y + 8f;
            float bh = 46f;
            string ffLabel = _fastForward ? "早送り ×3" : "早送り ×1";
            if (GUI.Button(new Rect(bx, by, 152f, bh), ffLabel, _smallBtnStyle))
                _fastForward = !_fastForward;
            bx += 160f;

            if (GUI.Button(new Rect(bx, by, 146f, bh), "最初から", _smallBtnStyle))
            {
                if (_activeScript != null) StartScript(_activeScript, keepCastAndTime: true);
                return;
            }
            bx += 154f;

            string todLabel = "時間帯：" + TheaterSet.TimeOfDayLabel(_timeOfDay);
            if (GUI.Button(new Rect(bx, by, 202f, bh), todLabel, _smallBtnStyle))
            {
                _timeOfDay = (TheaterTimeOfDay)(((int)_timeOfDay + 1) % 3);
                _director.SetTimeOfDay(_timeOfDay);
            }
            bx += 210f;

            if (GUI.Button(new Rect(bx, by, 132f, bh), "閉じる", _smallBtnStyle))
            {
                CloseAll();
                return;
            }

            // タップ処理：右上バーの外で押して外で離したときだけセリフ／結果を進める
            var ev = Event.current;
            if (ev != null && ev.isMouse)
            {
                bool inTopBar = topBar.Contains(ev.mousePosition);
                if (ev.type == EventType.MouseDown && ev.button == 0)
                {
                    _pressedInTopBar = inTopBar;
                }
                else if (ev.type == EventType.MouseUp && ev.button == 0)
                {
                    bool allowTap = !inTopBar && !_pressedInTopBar;
                    _pressedInTopBar = false;
                    if (allowTap)
                    {
                        _director.OnTap();
                        if (_director != null && _director.IsFinished)
                            CloseAll();
                    }
                }
                ev.Use();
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
    }
}
