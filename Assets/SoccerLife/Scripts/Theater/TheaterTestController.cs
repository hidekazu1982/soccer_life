using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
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
        TheaterWindowView _windowView;
        TheaterScriptDef _activeScript;
        TheaterActorInfo[] _activeActors;
        int _activeEmblem = 1;
        bool _fastForward;
        bool _pressedInTopBar;
        TheaterTimeOfDay _timeOfDay = TheaterTimeOfDay.Day;

        readonly List<TheaterDirector.ActiveMarkInfo> _marksBuf = new List<TheaterDirector.ActiveMarkInfo>();

        Font _font;
        GUIStyle _titleStyle;
        GUIStyle _buttonStyle;
        GUIStyle _smallBtnStyle;
        GUIStyle _emptyStyle;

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

        void ReturnToPicker()
        {
            DisposeDirector();
            _scripts = TheaterDirector.LoadScripts();
            _pickerOpen = true;
        }

        void DisposeDirector()
        {
            if (_director != null)
            {
                _director.Dispose();
                _director = null;
            }
            if (_windowView != null)
            {
                _windowView.Dispose();
                _windowView = null;
            }
            _fastForward = false;
        }

        void StartScript(TheaterScriptDef script, bool keepCastAndTime = false)
        {
            Main3DHook.CloseAdvPreview?.Invoke();
            _pickerOpen = false;
            DisposeDirector();

            _activeScript = script;
            if (!keepCastAndTime || _activeActors == null || _activeActors.Length == 0)
            {
                _timeOfDay = TheaterTimeOfDay.Day;
                PickDebugActors(out _activeActors, out _activeEmblem);
            }

            _windowView = new TheaterWindowView();
            _director = new TheaterDirector(script, _activeActors, _activeEmblem, _timeOfDay);
        }

        /// <summary>
        /// デバッグ再生用の 2 人を選ぶ。今の役者モデルは女性だけなので自クラブの女性選手を優先し、
        /// 足りなければ男性選手も使う（名前札は選んだ選手の性別色になる）。
        /// </summary>
        static void PickDebugActors(out TheaterActorInfo[] actors, out int emblem)
        {
            emblem = 1;
            var fallback = new[]
            {
                new TheaterActorInfo { Role = "A", DisplayName = "ミオ", Gender = Gender.Female, Title = "FW" },
                new TheaterActorInfo { Role = "B", DisplayName = "ユイ", Gender = Gender.Female, Title = "MF" },
            };

            var runner = FindAnyObjectByType<GameRunner>();
            var club = runner != null && runner.Session != null ? runner.Session.PlayerClub : null;
            if (club == null)
            {
                actors = fallback;
                return;
            }
            emblem = club.EmblemIndex;
            var squad = club.Squad;
            if (squad == null || squad.Count == 0)
            {
                actors = fallback;
                return;
            }

            var females = new List<Player>();
            var males = new List<Player>();
            for (int i = 0; i < squad.Count; i++)
            {
                var p = squad[i];
                if (p == null) continue;
                if (p.Gender == Gender.Female) females.Add(p);
                else males.Add(p);
            }

            var chosen = new List<Player>(2);
            PickRandomFromPool(females, chosen, 2);
            if (chosen.Count < 2)
                PickRandomFromPool(males, chosen, 2 - chosen.Count);

            if (chosen.Count == 0)
            {
                actors = fallback;
                return;
            }
            if (chosen.Count == 1)
            {
                actors = new[]
                {
                    BuildPlayerActorInfo("A", chosen[0]),
                    fallback[1],
                };
                return;
            }

            actors = new[]
            {
                BuildPlayerActorInfo("A", chosen[0]),
                BuildPlayerActorInfo("B", chosen[1]),
            };
        }

        static void PickRandomFromPool(List<Player> pool, List<Player> dest, int count)
        {
            int take = Mathf.Min(count, pool.Count);
            for (int i = 0; i < take; i++)
            {
                int idx = Random.Range(0, pool.Count);
                dest.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
        }

        static TheaterActorInfo BuildPlayerActorInfo(string role, Player p)
        {
            return new TheaterActorInfo
            {
                Role = role,
                DisplayName = string.IsNullOrEmpty(p.Name) ? ("選手" + role) : p.Name,
                Gender = p.Gender,
                Title = PlayerPositionShortLabel(p),
            };
        }

        static string PlayerPositionShortLabel(Player p)
        {
            if (p == null) return "";
            return PositionUtility.GroupOf(p.BestPosition()).ToString();
        }

        void LateUpdate()
        {
            if (_director == null) return;
            float speed = _fastForward ? 3f : 1f;
            _director.Tick(Time.unscaledDeltaTime * speed);
            if (_director != null && _director.IsFinished)
                ReturnToPicker();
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
            _emptyStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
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
                GUI.Label(new Rect(panel.x + 28f, y, panel.width - 56f, 48f), "TheaterScripts.csv に台本がありません。", _emptyStyle);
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
            if (_windowView == null) _windowView = new TheaterWindowView();
            _windowView.DrawStageAndOverlay(_director, _marksBuf, Time.unscaledTime);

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
                            ReturnToPicker();
                    }
                }
                ev.Use();
            }
        }
    }
}
