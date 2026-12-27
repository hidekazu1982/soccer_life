using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 本編で見せる 3D の劇。通常のビルドでも動く（デバッグの台本一覧は TheaterTestController）。
    /// 台本を選び、AUTO のセリフ送りと「倍速」を受け持つ。スキップは付けない（ユーザー決定）。
    /// </summary>
    public sealed class TheaterStage : MonoBehaviour, ITheaterStage
    {
        const string SpeedPrefKey = "theater_speed";
        const string RecentPrefKey = "theater_recent";
        const int RecentMax = 8;            // 最近見た 8 本は出さない（季節の劇は年 1 回なので見ない）
        const float FastSpeed = 2f;
        const float AutoSpeechWait = 1.4f;  // 全文が出てから次のセリフまで
        const float AutoResultWait = 2.6f;
        const float MaxFrameSeconds = 0.1f; // 読み込みの直後の長いコマで話が飛ばないように
        static readonly Rect SpeedRect = new Rect(1676f, 28f, 204f, 68f);
        static readonly Rect SpeedHitRect = new Rect(1676f, 28f, 216f, 72f); // 押せる広さは札より少し広い

        /// <summary>場面が限られるので、ふだんの雑談では使わない台本（お見舞い・インタビュー）。</summary>
        static readonly HashSet<string> NotForDaily = new HashSet<string> { "daily_medical_01", "daily_interview_01" };

        List<TheaterScriptDef> _scripts;
        TheaterDirector _director;
        AwardScene _award;
        BuiltTheaterRequest _built; // 本編で組み立てた劇のとき
        System.Action _drawCards;
        TheaterWindowView _window;
        readonly List<TheaterDirector.ActiveMarkInfo> _marks = new List<TheaterDirector.ActiveMarkInfo>();
        bool _auto;
        bool _fast;
        bool _pressed;
        float _autoTime;
        int _autoStep = -1;
        GUIStyle _speedStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("TheaterStage");
            DontDestroyOnLoad(go);
            Main3DHook.Theater = go.AddComponent<TheaterStage>();
        }

        void Awake()
        {
            _fast = PlayerPrefs.GetInt(SpeedPrefKey, 1) >= 2;
        }

        void OnDestroy()
        {
            Close(false);
            if (ReferenceEquals(Main3DHook.Theater, this)) Main3DHook.Theater = null;
        }

        public bool IsPlaying { get { return _director != null || _award != null; } }
        public bool Completed { get; private set; }
        public bool Auto { set { _auto = value; } }
        public bool Fast { get { return _fast; } }
        public TheaterDirector ActiveDirector { get { return _director; } }

        public bool TryStart(TheaterRequest request)
        {
            if (request == null || request.A == null || request.B == null || IsPlaying) return false;
            // デバッグの劇・キャラ確認とは同じレイヤーを使うので、同時に開かない
            if (Main3DHook.IsTheaterOpen != null && Main3DHook.IsTheaterOpen()) return false;
            if (Main3DHook.IsAdvPreviewOpen != null && Main3DHook.IsAdvPreviewOpen()) return false;
            if (_scripts == null) _scripts = TheaterDirector.LoadScripts();

            bool fixedScript = !string.IsNullOrEmpty(request.ScriptId);
            List<string> recent = null;
            TheaterScriptDef script;
            if (fixedScript)
            {
                script = FindScriptById(_scripts, request.ScriptId);
            }
            else
            {
                recent = LoadRecent();
                script = Pick(_scripts, request, recent, n => Random.Range(0, n));
            }

            if (script == null) return false;

            var actors = new[] { Actor("A", request.A), Actor("B", request.B) };
            if (!Open(script, actors, request.EmblemIndex, false)) return false;
            _director.ResultNote = request.Note ?? "";
            if (!fixedScript && request.Kind != TheaterKind.Season && recent != null)
                SaveRecent(recent, script.ScriptId);
            return true;
        }

        /// <summary>舞台と役者を作って始める。作れなければ false（本編は止めず、今までの会話に戻す）。</summary>
        bool Open(TheaterScriptDef script, IReadOnlyList<TheaterActorInfo> actors, int emblemIndex, bool oneActorPerFrame)
        {
            Completed = false;
            try
            {
                _window = new TheaterWindowView();
                _director = new TheaterDirector(script, actors, emblemIndex, TimeOfDayFor(script), oneActorPerFrame);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                Close(false);
                return false;
            }

            _pressed = false;
            _autoTime = 0f;
            _autoStep = -1;
            return true;
        }

        public bool TryStartBuilt(BuiltTheaterRequest request)
        {
            if (request == null || request.Roles.Count == 0 || request.Commands.Count == 0 || IsPlaying) return false;
            if (Main3DHook.IsTheaterOpen != null && Main3DHook.IsTheaterOpen()) return false;
            if (Main3DHook.IsAdvPreviewOpen != null && Main3DHook.IsAdvPreviewOpen()) return false;

            var actors = new List<TheaterActorInfo>();
            for (int i = 0; i < request.Roles.Count; i++)
            {
                var role = request.Roles[i];
                actors.Add(new TheaterActorInfo
                {
                    Role = role.Role,
                    DisplayName = role.DisplayName,
                    Title = role.Title,
                    LikePhoto = true,
                    IsStaff = role.IsStaff,
                    Look = role.Look
                });
            }

            var script = new TheaterScriptDef { ScriptId = request.Id, SetName = request.SetName };
            AddSteps(script.Steps, request.Commands);
            if (!Open(script, actors, request.EmblemIndex, true)) return false;
            _built = request;
            if (request.DrawCards != null) _drawCards = () => request.DrawCards(_director.Scene, _director.SceneTime);
            return true;
        }

        public bool AwaitingChoice { get { return _director != null && _director.AwaitingChoice; } }

        public void Choose(IList<TheaterCommand> next)
        {
            if (!AwaitingChoice) return;
            var steps = new List<TheaterStepDef>();
            AddSteps(steps, next);
            _autoTime = 0f;
            _director.Choose(steps);
        }

        static void AddSteps(List<TheaterStepDef> steps, IList<TheaterCommand> commands)
        {
            for (int i = 0; i < commands.Count; i++)
            {
                var c = commands[i];
                steps.Add(new TheaterStepDef
                {
                    Step = steps.Count + 1,
                    Role = c.Role ?? "",
                    Cmd = c.Cmd ?? "",
                    Value = c.Value ?? "",
                    Line = c.Line ?? "",
                    Face = c.Face ?? "",
                    Scene = c.Scene ?? "",
                    WithNext = c.WithNext
                });
            }
        }

        public bool HasScript(string scriptId)
        {
            if (string.IsNullOrEmpty(scriptId)) return false;
            if (_scripts == null) _scripts = TheaterDirector.LoadScripts();
            return FindScriptById(_scripts, scriptId) != null;
        }

        static TheaterScriptDef FindScriptById(IList<TheaterScriptDef> scripts, string scriptId)
        {
            if (scripts == null || string.IsNullOrEmpty(scriptId)) return null;
            for (int i = 0; i < scripts.Count; i++)
            {
                if (scripts[i] != null && scripts[i].ScriptId == scriptId) return scripts[i];
            }

            return null;
        }

        public bool TryStartAward(AwardRequest request)
        {
            if (request == null || request.Players == null || request.Players.Count == 0 || IsPlaying) return false;
            if (Main3DHook.IsTheaterOpen != null && Main3DHook.IsTheaterOpen()) return false;
            if (Main3DHook.IsAdvPreviewOpen != null && Main3DHook.IsAdvPreviewOpen()) return false;
            Completed = false;
            try
            {
                _award = new AwardScene(request);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                Close(false);
                return false;
            }

            _pressed = false;
            return true;
        }

        /// <summary>
        /// 種類・きっかけ・関係・条件に合う台本から 1 本選ぶ。続きものの話は選ばない。
        /// その関係だけの台本があれば「誰でも」より先に使う。
        /// どちらかにまだ見ていない台本があればそれを先に使い、合う台本が全部「最近見た」に入っていれば
        /// その中でいちばん前に見たものを返す（季節の劇は「最近見た」を見ない）。
        /// </summary>
        public static TheaterScriptDef Pick(IList<TheaterScriptDef> scripts, TheaterRequest request, ICollection<string> recent, System.Func<int, int> random)
        {
            if (scripts == null || request == null) return null;
            string kind = request.Kind == TheaterKind.Season ? "season" : request.Kind == TheaterKind.Relation ? "relation" : "daily";
            string stage = StageLabel(request.Stage);
            Dictionary<string, int> recentRank = null;
            if (request.Kind != TheaterKind.Season && recent != null && recent.Count > 0)
            {
                recentRank = new Dictionary<string, int>();
                int order = 0;
                foreach (var id in recent)
                {
                    if (!string.IsNullOrEmpty(id)) recentRank[id] = order++;
                }
            }

            var exactFresh = new List<TheaterScriptDef>();
            var anyoneFresh = new List<TheaterScriptDef>();
            var exactStale = new List<TheaterScriptDef>();
            var anyoneStale = new List<TheaterScriptDef>();
            for (int i = 0; i < scripts.Count; i++)
            {
                var s = scripts[i];
                if (s == null || s.Kind != kind || s.Trigger != request.Trigger || !string.IsNullOrEmpty(s.Story)) continue;
                if (request.Kind == TheaterKind.Daily && NotForDaily.Contains(s.ScriptId)) continue;
                if (!FitsPair(s, request.A, request.B)) continue;
                bool seen = recentRank != null && recentRank.ContainsKey(s.ScriptId);
                if (s.Stage == stage)
                {
                    if (seen) exactStale.Add(s);
                    else exactFresh.Add(s);
                }
                else if (string.IsNullOrEmpty(s.Stage) || s.Stage == "誰でも")
                {
                    if (seen) anyoneStale.Add(s);
                    else anyoneFresh.Add(s);
                }
            }

            var freshPool = exactFresh.Count > 0 ? exactFresh : anyoneFresh;
            if (freshPool.Count > 0)
                return freshPool[Mathf.Clamp(random(freshPool.Count), 0, freshPool.Count - 1)];

            var stalePool = exactStale.Count > 0 ? exactStale : anyoneStale;
            if (stalePool.Count == 0) return null;

            TheaterScriptDef oldest = stalePool[0];
            int oldestRank = recentRank[oldest.ScriptId];
            for (int i = 1; i < stalePool.Count; i++)
            {
                int rank = recentRank[stalePool[i].ScriptId];
                if (rank < oldestRank)
                {
                    oldest = stalePool[i];
                    oldestRank = rank;
                }
            }
            return oldest;
        }

        static bool FitsPair(TheaterScriptDef s, Player a, Player b)
        {
            if (TheaterTestController.RequiresAdultActors(s) && (a.Age < 18 || b.Age < 18)) return false;
            switch (s.Condition)
            {
                case null:
                case "": return true;
                case "異性": return a.Gender != b.Gender;
                case "同性": return a.Gender == b.Gender;
                default: return false; // 知らない条件の台本は使わない
            }
        }

        static string StageLabel(RelationStage stage)
        {
            switch (stage)
            {
                case RelationStage.Friend: return "友達";
                case RelationStage.BestFriend: return "親友";
                case RelationStage.Lover: return "恋人";
                case RelationStage.Married: return "夫婦";
                default: return "知り合い";
            }
        }

        /// <summary>劇を始める時間帯。舞台で決まる（デバッグの劇も同じ）。</summary>
        public static TheaterTimeOfDay TimeOfDayFor(TheaterScriptDef s)
        {
            if (s == null) return TheaterTimeOfDay.Day;
            switch (s.SetName)
            {
                case "帰り道":
                case "バレンタイン": return TheaterTimeOfDay.Evening;
                case "七夕":
                case "夏祭り":
                case "ハロウィン":
                case "大みそか":
                case "クリスマス食堂":
                case "クリスマスベンチ":
                case "優勝": return TheaterTimeOfDay.Night;
            }

            return s.Trigger == "クリスマスイブ" ? TheaterTimeOfDay.Night : TheaterTimeOfDay.Day;
        }

        static TheaterActorInfo Actor(string role, Player p)
        {
            return new TheaterActorInfo
            {
                Role = role,
                DisplayName = string.IsNullOrEmpty(p.Name) ? "選手" + role : p.Name,
                Gender = p.Gender,
                Title = PositionUtility.GroupOf(p.BestPosition()).ToString()
            };
        }

        static List<string> LoadRecent()
        {
            var list = new List<string>();
            var parts = PlayerPrefs.GetString(RecentPrefKey, "").Split('|');
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].Length > 0) list.Add(parts[i]);
            return list;
        }

        static void SaveRecent(List<string> recent, string id)
        {
            recent.Remove(id);
            recent.Add(id);
            while (recent.Count > RecentMax) recent.RemoveAt(0);
            PlayerPrefs.SetString(RecentPrefKey, string.Join("|", recent.ToArray()));
        }

        void LateUpdate()
        {
            if (_award != null)
            {
                TickAward();
                return;
            }

            if (_director == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds) * (_fast ? FastSpeed : 1f);
            try
            {
                _director.Tick(dt);
            }
            catch (System.Exception e) when (_built != null)
            {
                // 役者を 1 コマずつ作るので、始めたあとに作れないとわかることがある。本編は止めず、今までの画面に戻す
                Debug.LogException(e);
                Close(true);
                return;
            }

            if (_auto) TickAuto(dt);
            if (!_director.IsFinished) return;
            Completed = true;
            Close(true);
        }

        void TickAward()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds) * (_fast ? FastSpeed : 1f);
            try
            {
                _award.Tick(dt, _auto);
            }
            catch (System.Exception e)
            {
                // 途中で作れなくても本編は止めない
                Debug.LogException(e);
                Close(true);
                return;
            }

            if (!_award.IsFinished) return;
            Completed = true;
            Close(true);
        }

        void TickAuto(float dt)
        {
            bool speech = _director.Mode == TheaterDirector.PlayMode.Speech;
            bool result = _director.Mode == TheaterDirector.PlayMode.Result;
            if ((!speech && !result) || _director.IsSpeechRevealing || _autoStep != _director.CurrentStepIndex)
            {
                _autoStep = _director.CurrentStepIndex;
                _autoTime = 0f;
                return;
            }

            _autoTime += dt;
            float speechWait = _built != null && _built.AutoWait > 0f ? _built.AutoWait : AutoSpeechWait;
            if (_autoTime < (result ? AutoResultWait : speechWait)) return;
            _autoTime = 0f;
            _director.OnTap();
        }

        void Close(bool unload)
        {
            if (_award != null) _award.Dispose();
            _award = null;
            if (_director != null) _director.Dispose();
            _director = null;
            if (_window != null) _window.Dispose();
            _window = null;
            _built = null;
            _drawCards = null;
            _marks.Clear();
            if (unload) Resources.UnloadUnusedAssets();
        }

        public void Draw()
        {
            if (_award == null && (_director == null || _window == null)) return;
            var matrix = GUI.matrix;
            var color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - 1920f * scale) * 0.5f, (Screen.height - 1080f * scale) * 0.5f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));

            if (_award != null) _award.Draw();
            else _window.DrawStageAndOverlay(_director, _marks, Time.unscaledTime, _drawCards);
            if (_director == null || !_director.IsPreparing) DrawSpeedButton();
            TakeTap();

            GUI.color = color;
            GUI.matrix = matrix;
        }

        void DrawSpeedButton()
        {
            if (_speedStyle == null)
            {
                _speedStyle = new GUIStyle(GUI.skin.label)
                {
                    font = JapaneseFont.Resolve(),
                    fontSize = 28,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            TheaterWindowView.FillRound(SpeedRect, _fast ? TheaterWindowView.Yellow : Color.white, SpeedRect.height * 0.5f);
            _speedStyle.normal.textColor = TheaterWindowView.Navy;
            GUI.Label(SpeedRect, _fast ? "倍速 ×2" : "倍速 ×1", _speedStyle);
        }

        /// <summary>押して離したときだけ反応する。劇を始めたタップの「離す」でセリフが進まないように、押した所から見る。</summary>
        void TakeTap()
        {
            var e = Event.current;
            if (e == null || !e.isMouse) return;
            if (e.type == EventType.MouseDown && e.button == 0) _pressed = true;
            else if (e.type == EventType.MouseUp && e.button == 0 && _pressed)
            {
                _pressed = false;
                if (SpeedHitRect.Contains(e.mousePosition))
                {
                    _fast = !_fast;
                    PlayerPrefs.SetInt(SpeedPrefKey, _fast ? 2 : 1);
                }
                else
                {
                    _autoTime = 0f;
                    if (_award != null) _award.OnTap();
                    else _director.OnTap(); // 終わったら LateUpdate で閉じる
                }
            }

            e.Use();
        }
    }
}
