using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.UI;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 開発ビルド専用：デバッグメニュー「劇（3D）→ 劇を再生」から台本一覧を選び、
    /// 3D の劇を画面いっぱいに再生・操作（早送り・最初から・時間帯・閉じる）するコントローラー。
    /// </summary>
    public sealed class TheaterTestController : MonoBehaviour
    {
        static readonly string[] FilterLabels = { "すべて", "日常", "季節", "関係" };
        static readonly string[] FilterKinds = { "", "daily", "season", "relation" };

        const float RowHeight = 64f;
        const float RowGap = 10f;
        const float ScrollBarWidth = 6f;
        const float ScrollBarGap = 8f;
        const float DragThreshold = 16f;
        const float WheelStep = 44f;

        static readonly Color TabNormalColor = new Color(0.18f, 0.23f, 0.30f, 1f);
        static readonly Color TabSelectedColor = new Color(0.24f, 0.50f, 0.78f, 1f);
        static readonly Color RowBgColor = new Color(0.16f, 0.20f, 0.27f, 1f);
        static readonly Color RowHoverColor = new Color(0.22f, 0.29f, 0.39f, 1f);
        static readonly Color CastPanelColor = new Color(0.12f, 0.16f, 0.22f, 1f);
        static readonly Color CastBtnColor = new Color(0.22f, 0.29f, 0.38f, 1f);
        static readonly Color CastResetColor = new Color(0.32f, 0.26f, 0.24f, 1f);
        static readonly Color ScrollTrackColor = new Color(1f, 1f, 1f, 0.14f);
        static readonly Color ScrollThumbColor = new Color(1f, 1f, 1f, 0.65f);

        bool _pickerOpen;
        List<TheaterScriptDef> _scripts;
        readonly List<TheaterScriptDef> _filteredScripts = new List<TheaterScriptDef>();
        int _kindFilterIndex; // 0=すべて, 1=daily, 2=season, 3=relation
        float _listScrollY;
        bool _pressingList;
        bool _draggingList;
        Vector2 _pressPos;
        float _lastDragY;

        // 役者 A・B の固定選択（空文字／null ならランダム。開発ビルド終了まで保持しセーブには書かない）
        string _selectedActorAId;
        string _selectedActorBId;
        // 装飾の選択（null＝おまかせ、空文字＝なし、それ以外＝AdvAccessory の id。セーブには書かない）
        string _selectedAccessoryA;
        string _selectedAccessoryB;
        string _pickerNotice;
        readonly List<Player> _squadBuf = new List<Player>();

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
        GUIStyle _tabLabelStyle;
        GUIStyle _rowLabelStyle;
        GUIStyle _castHeaderStyle;
        GUIStyle _castValueStyle;
        GUIStyle _noticeStyle;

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

        public bool IsPickerOpen => _pickerOpen;
        public string PickerNotice => _pickerNotice;
        public TheaterDirector ActiveDirector => _director;
        public TheaterScriptDef ActiveScript => _activeScript;
        public TheaterActorInfo[] ActiveActors => _activeActors;
        public TheaterTimeOfDay CurrentTimeOfDay
        {
            get => _timeOfDay;
            set
            {
                _timeOfDay = value;
                _director?.SetTimeOfDay(value);
            }
        }
        public bool FastForward
        {
            get => _fastForward;
            set => _fastForward = value;
        }

        public void SetKindFilter(int index)
        {
            int clamped = Mathf.Clamp(index, 0, FilterLabels.Length - 1);
            if (_kindFilterIndex == clamped) return;
            _kindFilterIndex = clamped;
            _listScrollY = 0f;
            _pickerNotice = null;
            RebuildFilteredScripts();
        }

        public void SetSelectedActors(string actorAId, string actorBId)
        {
            _selectedActorAId = actorAId;
            _selectedActorBId = actorBId;
            _pickerNotice = null;
        }

        public string SelectedAccessoryA => _selectedAccessoryA;
        public string SelectedAccessoryB => _selectedAccessoryB;

        public void SetSelectedAccessories(string accessoryA, string accessoryB)
        {
            _selectedAccessoryA = accessoryA;
            _selectedAccessoryB = accessoryB;
        }

        public void StepAccessory(bool isRoleA, int delta)
        {
            StepAccessorySelection(isRoleA, delta);
        }

        public void PlayScript(TheaterScriptDef script, bool keepCastAndTime = false)
        {
            if (script == null) return;
            if (_scripts == null) _scripts = TheaterDirector.LoadScripts();
            StartScript(script, keepCastAndTime);
        }

        public void TapPlayback()
        {
            if (_director == null) return;
            _director.OnTap();
            if (_director != null && _director.IsFinished)
                HandleDirectorFinished();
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
            RebuildFilteredScripts();
            ResetListPointer();
            _pickerNotice = null;
            _pickerOpen = true;
            return true;
        }

        void CloseAll()
        {
            _pickerOpen = false;
            _pickerNotice = null;
            ResetListPointer();
            DisposeDirector();
        }

        void ReturnToPicker()
        {
            DisposeDirector();
            _scripts = TheaterDirector.LoadScripts();
            RebuildFilteredScripts();
            ResetListPointer();
            _pickerNotice = null;
            _pickerOpen = true;
        }

        void ResetListPointer()
        {
            _pressingList = false;
            _draggingList = false;
        }

        void RebuildFilteredScripts()
        {
            _filteredScripts.Clear();
            if (_scripts == null) return;
            string wantKind = FilterKinds[Mathf.Clamp(_kindFilterIndex, 0, FilterKinds.Length - 1)];
            for (int i = 0; i < _scripts.Count; i++)
            {
                var s = _scripts[i];
                if (s == null) continue;
                if (string.IsNullOrEmpty(wantKind) || string.Equals(s.Kind, wantKind, System.StringComparison.OrdinalIgnoreCase))
                    _filteredScripts.Add(s);
            }
        }

        int CountByKindIndex(int kindIdx)
        {
            if (_scripts == null) return 0;
            string wantKind = FilterKinds[Mathf.Clamp(kindIdx, 0, FilterKinds.Length - 1)];
            if (string.IsNullOrEmpty(wantKind)) return _scripts.Count;
            int count = 0;
            for (int i = 0; i < _scripts.Count; i++)
                if (_scripts[i] != null && string.Equals(_scripts[i].Kind, wantKind, System.StringComparison.OrdinalIgnoreCase))
                    count++;
            return count;
        }

        void DisposeDirector(bool keepFastForward = false)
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
            if (!keepFastForward)
                _fastForward = false;
        }

        void StartScript(TheaterScriptDef script, bool keepCastAndTime = false)
        {
            StartScriptInternal(script, keepCast: keepCastAndTime, keepTime: keepCastAndTime, keepFastForward: false, unloadUnused: false, forceDay: false);
        }

        void StartNextEpisode(TheaterScriptDef nextScript)
        {
            StartScriptInternal(nextScript, keepCast: true, keepTime: false, keepFastForward: true, unloadUnused: true, forceDay: true);
        }

        void StartScriptInternal(TheaterScriptDef script, bool keepCast, bool keepTime, bool keepFastForward, bool unloadUnused, bool forceDay)
        {
            TheaterActorInfo[] pickedActors = _activeActors;
            int pickedEmblem = _activeEmblem;
            if (!keepCast || pickedActors == null || pickedActors.Length == 0)
            {
                if (!PickDebugActors(script, out pickedActors, out pickedEmblem, out string blockReason))
                {
                    _pickerNotice = blockReason;
                    if (_director == null) _pickerOpen = true;
                    return;
                }
            }

            Main3DHook.CloseAdvPreview?.Invoke();
            _pickerOpen = false;
            _pickerNotice = null;
            _pressedInTopBar = false;
            ResetListPointer();
            DisposeDirector(keepFastForward);
            if (unloadUnused)
                Resources.UnloadUnusedAssets();

            _activeScript = script;
            _activeActors = pickedActors;
            _activeEmblem = pickedEmblem;
            if (!keepTime)
            {
                if (script != null && script.SetName == "帰り道")
                    _timeOfDay = TheaterTimeOfDay.Evening;
                else if (!forceDay && script != null && script.Trigger == "クリスマスイブ")
                    _timeOfDay = TheaterTimeOfDay.Night;
                else
                    _timeOfDay = TheaterTimeOfDay.Day;
            }

            _windowView = new TheaterWindowView();
            _director = new TheaterDirector(script, _activeActors, _activeEmblem, _timeOfDay);
        }

        TheaterScriptDef FindNextEpisode(TheaterScriptDef current)
        {
            if (current == null || string.IsNullOrEmpty(current.Story) || current.Episode <= 0)
                return null;
            if (_scripts == null)
                _scripts = TheaterDirector.LoadScripts();
            int nextEpisode = current.Episode + 1;
            for (int i = 0; i < _scripts.Count; i++)
            {
                var s = _scripts[i];
                if (s != null && string.Equals(s.Story, current.Story, System.StringComparison.Ordinal) && s.Episode == nextEpisode)
                    return s;
            }
            return null;
        }

        void HandleDirectorFinished()
        {
            if (_director == null || !_director.IsFinished) return;
            var next = FindNextEpisode(_activeScript);
            if (next != null)
                StartNextEpisode(next);
            else
                ReturnToPicker();
        }

        void RefreshClubSquad(out int emblem)
        {
            emblem = 1;
            _squadBuf.Clear();
            var runner = FindAnyObjectByType<GameRunner>();
            var club = runner != null && runner.Session != null ? runner.Session.PlayerClub : null;
            if (club == null) return;
            emblem = club.EmblemIndex;
            var squad = club.Squad;
            if (squad == null) return;
            for (int i = 0; i < squad.Count; i++)
                if (squad[i] != null && !string.IsNullOrEmpty(squad[i].Id))
                    _squadBuf.Add(squad[i]);
        }

        Player FindInSquad(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return null;
            for (int i = 0; i < _squadBuf.Count; i++)
                if (_squadBuf[i].Id == playerId) return _squadBuf[i];
            return null;
        }

        /// <summary>選んだ選手が自クラブからいなくなっていればランダムに戻し、A と B が同じにならないように保つ。</summary>
        void SanitizeSelectedActors()
        {
            if (!string.IsNullOrEmpty(_selectedActorAId) && FindInSquad(_selectedActorAId) == null)
                _selectedActorAId = null;
            if (!string.IsNullOrEmpty(_selectedActorBId) && FindInSquad(_selectedActorBId) == null)
                _selectedActorBId = null;
            if (!string.IsNullOrEmpty(_selectedActorAId) && _selectedActorAId == _selectedActorBId)
                _selectedActorBId = null;
        }

        /// <summary>役者枠（A または B）を左右に切り替え。相手枠と同じ選手は飛ばす。枠外へ出たらランダム（null）へ戻る。</summary>
        void StepActorSelection(bool isRoleA, int delta)
        {
            if (_squadBuf.Count == 0)
            {
                if (isRoleA) _selectedActorAId = null;
                else _selectedActorBId = null;
                return;
            }

            string curId = isRoleA ? _selectedActorAId : _selectedActorBId;
            string otherId = isRoleA ? _selectedActorBId : _selectedActorAId;

            // インデックス -1 = ランダム、0..Count-1 = _squadBuf[idx]
            int curIdx = -1;
            if (!string.IsNullOrEmpty(curId))
            {
                for (int i = 0; i < _squadBuf.Count; i++)
                {
                    if (_squadBuf[i].Id == curId) { curIdx = i; break; }
                }
            }

            int totalSlots = _squadBuf.Count + 1; // -1 を含む全候補数
            int step = delta >= 0 ? 1 : -1;
            int idx = curIdx;
            for (int tries = 0; tries < totalSlots; tries++)
            {
                idx += step;
                if (idx >= _squadBuf.Count) idx = -1;
                else if (idx < -1) idx = _squadBuf.Count - 1;

                if (idx == -1)
                {
                    if (isRoleA) _selectedActorAId = null;
                    else _selectedActorBId = null;
                    return;
                }

                string candId = _squadBuf[idx].Id;
                if (!string.IsNullOrEmpty(otherId) && candId == otherId) continue;

                if (isRoleA) _selectedActorAId = candId;
                else _selectedActorBId = candId;
                return;
            }
        }

        string FormatActorSlotLabel(string playerId)
        {
            var p = FindInSquad(playerId);
            if (p == null) return "ランダム";
            string name = string.IsNullOrEmpty(p.Name) ? p.Id : p.Name;
            string gender = p.Gender == Gender.Male ? "男" : "女";
            string pos = PlayerPositionShortLabel(p);
            return name + "（" + gender + "・" + pos + "・" + p.Age + "歳）";
        }

        /// <summary>装飾枠（A または B）を左右に切り替え。おまかせ(null) → なし("") → 8種(id) の順で循環。</summary>
        void StepAccessorySelection(bool isRoleA, int delta)
        {
            var defs = AdvAccessory.All;
            int totalSlots = 2 + defs.Count;
            string cur = isRoleA ? _selectedAccessoryA : _selectedAccessoryB;
            int curIdx = 0;
            if (cur != null)
            {
                if (cur.Length == 0)
                {
                    curIdx = 1;
                }
                else
                {
                    for (int i = 0; i < defs.Count; i++)
                    {
                        if (defs[i].Id == cur) { curIdx = 2 + i; break; }
                    }
                }
            }

            int step = delta >= 0 ? 1 : -1;
            int nextIdx = (curIdx + step + totalSlots) % totalSlots;
            string nextVal = nextIdx == 0 ? null : (nextIdx == 1 ? "" : defs[nextIdx - 2].Id);
            if (isRoleA) _selectedAccessoryA = nextVal;
            else _selectedAccessoryB = nextVal;
        }

        static string FormatAccessorySlotLabel(string accessory)
        {
            if (accessory == null) return "おまかせ";
            if (accessory.Length == 0) return "なし";
            var defs = AdvAccessory.All;
            for (int i = 0; i < defs.Count; i++)
                if (defs[i].Id == accessory) return defs[i].Name;
            return accessory;
        }

        /// <summary>恋愛の劇（18歳以上限定）かどうか。きっかけが「恋人になる」「夫婦になる」、または段階が「恋人」「夫婦」。</summary>
        public static bool RequiresAdultActors(TheaterScriptDef script)
        {
            if (script == null) return false;
            return script.Trigger == "恋人になる"
                || script.Trigger == "夫婦になる"
                || script.Stage == "恋人"
                || script.Stage == "夫婦";
        }

        /// <summary>
        /// デバッグ再生用の 2 人を決める。指定がある役は選んだ選手を使い、ランダム枠は自クラブの残り選手から選ぶ。
        /// 条件が「異性」なら男女1人ずつ、恋愛の劇は必ず18歳以上から選ぶ。18歳以上がそろわないときは false を返す。
        /// </summary>
        bool PickDebugActors(TheaterScriptDef script, out TheaterActorInfo[] actors, out int emblem, out string blockReason)
        {
            RefreshClubSquad(out emblem);
            SanitizeSelectedActors();
            if (!TryPickActorsFromSquad(_squadBuf, script, _selectedActorAId, _selectedActorBId, out actors, out blockReason))
                return false;
            if (actors != null && actors.Length > 0) actors[0].Accessory = _selectedAccessoryA;
            if (actors != null && actors.Length > 1) actors[1].Accessory = _selectedAccessoryB;
            return true;
        }

        public static TheaterActorInfo[] PickActorsFromSquad(
            IReadOnlyList<Player> squad,
            TheaterScriptDef script,
            string selectedActorAId,
            string selectedActorBId)
        {
            return TryPickActorsFromSquad(squad, script, selectedActorAId, selectedActorBId, out var actors, out _)
                ? actors
                : null;
        }

        public static bool TryPickActorsFromSquad(
            IReadOnlyList<Player> squad,
            TheaterScriptDef script,
            string selectedActorAId,
            string selectedActorBId,
            out TheaterActorInfo[] actors,
            out string blockReason)
        {
            blockReason = null;
            bool requireOpposite = script != null && script.Condition == "異性";
            bool requireAdult = RequiresAdultActors(script);

            var fallback = new[]
            {
                new TheaterActorInfo { Role = "A", DisplayName = "ミオ", Gender = Gender.Female, Title = "FW" },
                requireOpposite
                    ? new TheaterActorInfo { Role = "B", DisplayName = "ハルト", Gender = Gender.Male, Title = "MF" }
                    : new TheaterActorInfo { Role = "B", DisplayName = "ユイ", Gender = Gender.Female, Title = "MF" },
            };

            if (squad == null || squad.Count == 0)
            {
                actors = fallback;
                return true;
            }

            Player playerA = FindPlayerById(squad, selectedActorAId);
            Player playerB = FindPlayerById(squad, selectedActorBId);

            // 恋愛の劇では、手で18歳未満を選んでいた場合も18歳以上の選手に置き換える
            if (requireAdult)
            {
                if (playerA != null && playerA.Age < 18) playerA = null;
                if (playerB != null && playerB.Age < 18) playerB = null;
            }

            if (requireOpposite || requireAdult)
            {
                if (!TryPickConstrainedActors(squad, requireOpposite, requireAdult, ref playerA, ref playerB))
                {
                    if (requireAdult)
                    {
                        actors = null;
                        blockReason = requireOpposite
                            ? "18歳以上の男女がそろっていないため再生できません。"
                            : "18歳以上の選手が2人そろっていないため再生できません。";
                        return false;
                    }
                    string sid = script != null ? script.ScriptId : "?";
                    Debug.LogWarning("[Theater] 条件に合う役者が見つからないため通常の選び方に戻しました (script=" + sid + ")");
                    FillRandomActorsDefault(squad, ref playerA, ref playerB);
                }
            }
            else
            {
                FillRandomActorsDefault(squad, ref playerA, ref playerB);
            }

            actors = new[]
            {
                playerA != null ? BuildPlayerActorInfo("A", playerA) : fallback[0],
                playerB != null ? BuildPlayerActorInfo("B", playerB) : fallback[1],
            };
            return true;
        }

        static Player FindPlayerById(IReadOnlyList<Player> squad, string playerId)
        {
            if (squad == null || string.IsNullOrEmpty(playerId)) return null;
            for (int i = 0; i < squad.Count; i++)
                if (squad[i] != null && squad[i].Id == playerId) return squad[i];
            return null;
        }

        static bool TryPickConstrainedActors(
            IReadOnlyList<Player> squad,
            bool requireOpposite,
            bool requireAdult,
            ref Player playerA,
            ref Player playerB)
        {
            if (playerA != null && playerB != null)
                return true;

            if (playerA != null || playerB != null)
            {
                Player fixedPlayer = playerA ?? playerB;
                var candidates = new List<Player>(squad.Count);
                for (int i = 0; i < squad.Count; i++)
                {
                    var p = squad[i];
                    if (p == null || p == fixedPlayer) continue;
                    if (requireAdult && p.Age < 18) continue;
                    if (requireOpposite && p.Gender == fixedPlayer.Gender) continue;
                    candidates.Add(p);
                }
                if (candidates.Count == 0) return false;
                var picked = candidates[Random.Range(0, candidates.Count)];
                if (playerA == null) playerA = picked;
                else playerB = picked;
                return true;
            }

            if (requireOpposite)
            {
                var males = new List<Player>();
                var females = new List<Player>();
                for (int i = 0; i < squad.Count; i++)
                {
                    var p = squad[i];
                    if (p == null) continue;
                    if (requireAdult && p.Age < 18) continue;
                    if (p.Gender == Gender.Male) males.Add(p);
                    else females.Add(p);
                }
                if (males.Count == 0 || females.Count == 0) return false;
                var m = males[Random.Range(0, males.Count)];
                var f = females[Random.Range(0, females.Count)];
                if (Random.Range(0, 2) == 0)
                {
                    playerA = m;
                    playerB = f;
                }
                else
                {
                    playerA = f;
                    playerB = m;
                }
                return true;
            }

            var eligible = new List<Player>(squad.Count);
            for (int i = 0; i < squad.Count; i++)
            {
                var p = squad[i];
                if (p == null) continue;
                if (requireAdult && p.Age < 18) continue;
                eligible.Add(p);
            }
            if (eligible.Count < 2) return false;
            int idxA = Random.Range(0, eligible.Count);
            playerA = eligible[idxA];
            eligible.RemoveAt(idxA);
            playerB = eligible[Random.Range(0, eligible.Count)];
            return true;
        }

        static void FillRandomActorsDefault(IReadOnlyList<Player> squad, ref Player playerA, ref Player playerB)
        {
            var pool = new List<Player>(squad.Count);
            for (int i = 0; i < squad.Count; i++)
            {
                var p = squad[i];
                if (p == null || p == playerA || p == playerB) continue;
                pool.Add(p);
            }

            if (playerA == null && pool.Count > 0)
            {
                int idx = Random.Range(0, pool.Count);
                playerA = pool[idx];
                pool.RemoveAt(idx);
            }
            if (playerB == null && pool.Count > 0)
            {
                int idx = Random.Range(0, pool.Count);
                playerB = pool[idx];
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
                HandleDirectorFinished();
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
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.80f, 0.85f, 0.92f, 1f) }
            };
            _tabLabelStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            _rowLabelStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                normal = { textColor = Color.white }
            };
            _castHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.84f, 0.90f, 0.98f, 1f) }
            };
            _castValueStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip,
                normal = { textColor = Color.white }
            };
            _noticeStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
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
            RefreshClubSquad(out _);
            SanitizeSelectedActors();

            var ev = Event.current;
            Vector2 mouse = ev != null ? ev.mousePosition : Vector2.zero;
            bool down = ev != null && ev.type == EventType.MouseDown && ev.button == 0;
            bool drag = ev != null && ev.type == EventType.MouseDrag && ev.button == 0;
            bool released = ev != null && ev.type == EventType.MouseUp && ev.button == 0;
            bool wheel = ev != null && ev.type == EventType.ScrollWheel;

            Fill(new Rect(0f, 0f, 1920f, 1080f), new Color(0.05f, 0.08f, 0.12f, 0.94f));
            var panel = new Rect(380f, 70f, 1160f, 940f);
            Fill(new Rect(panel.x - 4f, panel.y - 4f, panel.width + 8f, panel.height + 8f), new Color(0.32f, 0.44f, 0.62f, 0.95f));
            Fill(panel, new Color(0.09f, 0.12f, 0.17f, 0.96f));

            const float pad = 28f;
            float innerW = panel.width - pad * 2f;

            // ヘッダー
            GUI.Label(new Rect(panel.x + pad, panel.y + 18f, innerW - 140f, 48f), "劇（3D）台本をえらぶ", _titleStyle);
            if (GUI.Button(new Rect(panel.xMax - pad - 120f, panel.y + 20f, 120f, 44f), "閉じる", _smallBtnStyle))
            {
                CloseAll();
                return;
            }

            // 1. 種類の絞り込みボタン（すべて／日常／季節／関係）
            float tabY = panel.y + 78f;
            float tabH = 48f;
            float tabGap = 12f;
            float tabW = (innerW - tabGap * (FilterLabels.Length - 1)) / FilterLabels.Length;
            for (int t = 0; t < FilterLabels.Length; t++)
            {
                var tabRect = new Rect(panel.x + pad + t * (tabW + tabGap), tabY, tabW, tabH);
                bool selected = t == _kindFilterIndex;
                Fill(tabRect, selected ? TabSelectedColor : TabNormalColor);
                string tabText = FilterLabels[t] + "（" + CountByKindIndex(t) + "）";
                GUI.Label(tabRect, tabText, _tabLabelStyle);
                if (released && !_draggingList && tabRect.Contains(mouse))
                {
                    SetKindFilter(t);
                    ev.Use();
                }
            }

            // 2. スクロール可能な台本一覧
            float listTop = tabY + tabH + 14f;
            float castBoxH = 228f;
            bool hasNotice = !string.IsNullOrEmpty(_pickerNotice);
            float noticeH = hasNotice ? 50f : 0f;
            float noticeBlockH = hasNotice ? noticeH + 12f : 0f;
            float listH = panel.yMax - pad - castBoxH - 16f - noticeBlockH - listTop;
            var viewRect = new Rect(panel.x + pad, listTop, innerW, Mathf.Max(120f, listH));
            Fill(viewRect, new Color(0.06f, 0.09f, 0.13f, 0.85f));

            int count = _filteredScripts.Count;
            float contentHeight = count > 0 ? count * (RowHeight + RowGap) - RowGap + 16f : 0f;
            float maxScroll = Mathf.Max(0f, contentHeight - viewRect.height);
            _listScrollY = Mathf.Clamp(_listScrollY, 0f, maxScroll);

            // スクロール操作（マウスホイール＋指の上下ドラッグ）
            if (wheel && maxScroll > 0f && viewRect.Contains(mouse))
            {
                _listScrollY = Mathf.Clamp(_listScrollY + ev.delta.y * WheelStep, 0f, maxScroll);
                ev.Use();
            }

            if (down && viewRect.Contains(mouse))
            {
                _pressingList = true;
                _draggingList = false;
                _pressPos = mouse;
                _lastDragY = mouse.y;
                ev.Use();
            }
            else if (drag && _pressingList)
            {
                if (!_draggingList && Vector2.Distance(mouse, _pressPos) > DragThreshold)
                    _draggingList = true;
                if (_draggingList && maxScroll > 0f)
                {
                    float dy = mouse.y - _lastDragY;
                    _listScrollY = Mathf.Clamp(_listScrollY - dy, 0f, maxScroll);
                }
                _lastDragY = mouse.y;
                ev.Use();
            }

            bool tapList = false;
            bool wasPressing = _pressingList;
            bool wasDragging = _draggingList;
            if (released)
            {
                if (wasPressing && Vector2.Distance(mouse, _pressPos) > DragThreshold)
                    wasDragging = true;
                ResetListPointer();
                tapList = wasPressing && !wasDragging;
            }

            bool scrollable = maxScroll > 0.5f;
            float rowMarginX = 10f;
            float rowW = viewRect.width - rowMarginX * 2f - (scrollable ? ScrollBarWidth + ScrollBarGap : 0f);
            bool inView = viewRect.Contains(mouse);
            Vector2 localMouse = mouse - viewRect.position;
            TheaterScriptDef pickedScript = null;

            GUI.BeginGroup(viewRect);
            if (count == 0)
            {
                string emptyMsg = (_scripts == null || _scripts.Count == 0)
                    ? "TheaterScripts.csv に台本がありません。"
                    : "この種類の台本はありません。";
                GUI.Label(new Rect(12f, (viewRect.height - 48f) * 0.5f, viewRect.width - 24f, 48f), emptyMsg, _emptyStyle);
            }
            else
            {
                float y = 8f;
                for (int i = 0; i < count; i++)
                {
                    var s = _filteredScripts[i];
                    float drawY = y - _listScrollY;
                    var rowRect = new Rect(rowMarginX, drawY, rowW, RowHeight);
                    if (drawY + RowHeight >= 0f && drawY <= viewRect.height)
                    {
                        bool hover = inView && rowRect.Contains(localMouse);
                        Fill(rowRect, hover ? RowHoverColor : RowBgColor);
                        string epPart = !string.IsNullOrEmpty(s.Story) && s.Episode > 0
                            ? " 第" + s.Episode + "話 "
                            : " ";
                        string label = "【" + s.Trigger + "】" + epPart + s.ScriptId + "  （舞台：" + s.SetName + " / " + s.Steps.Count + "行）";
                        GUI.Label(new Rect(rowRect.x + 18f, rowRect.y, rowRect.width - 36f, rowRect.height), label, _rowLabelStyle);
                        if (tapList && inView && pickedScript == null && rowRect.Contains(localMouse))
                            pickedScript = s;
                    }
                    y += RowHeight + RowGap;
                }
            }

            if (scrollable)
            {
                var track = new Rect(viewRect.width - ScrollBarWidth - 6f, 6f, ScrollBarWidth, viewRect.height - 12f);
                Fill(track, ScrollTrackColor);
                float ratio = Mathf.Clamp01(viewRect.height / Mathf.Max(1f, contentHeight));
                float thumbH = Mathf.Max(36f, track.height * ratio);
                float thumbY = track.y + (track.height - thumbH) * (_listScrollY / maxScroll);
                Fill(new Rect(track.x, thumbY, track.width, thumbH), ScrollThumbColor);
            }
            GUI.EndGroup();

            if (pickedScript != null)
            {
                ev.Use();
                StartScript(pickedScript, keepCastAndTime: false);
                return;
            }

            if (hasNotice)
            {
                var noticeRect = new Rect(panel.x + pad, viewRect.yMax + 10f, innerW, noticeH);
                Fill(noticeRect, new Color(0.58f, 0.16f, 0.18f, 0.96f));
                GUI.Label(new Rect(noticeRect.x + 14f, noticeRect.y, noticeRect.width - 28f, noticeRect.height), _pickerNotice, _noticeStyle);
            }

            // 3. 役者 A・役者 B 選択と「2人ともランダムに戻す」
            float castY = viewRect.yMax + 16f + noticeBlockH;
            var castRect = new Rect(panel.x + pad, castY, innerW, castBoxH);
            Fill(castRect, CastPanelColor);

            float rowX = castRect.x + 18f;
            float rowInnerW = castRect.width - 36f;
            float slotH = 52f;

            DrawActorSelectorRow(new Rect(rowX, castRect.y + 18f, rowInnerW, slotH), "役者A", _selectedActorAId, _selectedAccessoryA, true, mouse, released && !wasDragging, ev);
            DrawActorSelectorRow(new Rect(rowX, castRect.y + 84f, rowInnerW, slotH), "役者B", _selectedActorBId, _selectedAccessoryB, false, mouse, released && !wasDragging, ev);

            var resetRect = new Rect(castRect.x + (castRect.width - 320f) * 0.5f, castRect.y + 156f, 320f, 50f);
            Fill(resetRect, CastResetColor);
            GUI.Label(resetRect, "2人ともランダムに戻す", _tabLabelStyle);
            if (released && !wasDragging && resetRect.Contains(mouse))
            {
                _selectedActorAId = null;
                _selectedActorBId = null;
                _selectedAccessoryA = null;
                _selectedAccessoryB = null;
                _pickerNotice = null;
                ev.Use();
            }

            if (ev != null && (ev.isMouse || wheel)) ev.Use();
        }

        void DrawActorSelectorRow(Rect row, string title, string selectedId, string selectedAccessory, bool isRoleA, Vector2 mouse, bool canClick, Event ev)
        {
            const float labelW = 84f;
            const float accLabelW = 58f;
            const float arrowW = 50f;
            const float gap = 8f;
            const float blockGap = 20f;
            const float accValW = 296f;

            float accBlockW = accLabelW + 6f + arrowW + gap + accValW + gap + arrowW;
            float actorBlockW = row.width - accBlockW - blockGap;

            // 役者の選択
            GUI.Label(new Rect(row.x, row.y, labelW, row.height), title, _castHeaderStyle);
            var leftBtn = new Rect(row.x + labelW + 6f, row.y, arrowW, row.height);
            var rightBtn = new Rect(row.x + actorBlockW - arrowW, row.y, arrowW, row.height);
            var valRect = new Rect(leftBtn.xMax + gap, row.y, rightBtn.x - leftBtn.xMax - gap * 2f, row.height);

            Fill(leftBtn, CastBtnColor);
            GUI.Label(leftBtn, "◀", _tabLabelStyle);
            Fill(valRect, new Color(0.08f, 0.11f, 0.16f, 1f));
            GUI.Label(valRect, FormatActorSlotLabel(selectedId), _castValueStyle);
            Fill(rightBtn, CastBtnColor);
            GUI.Label(rightBtn, "▶", _tabLabelStyle);

            // 装飾の選択（おまかせ → なし → 8種）
            float ax = row.x + actorBlockW + blockGap;
            GUI.Label(new Rect(ax, row.y, accLabelW, row.height), "装飾", _castHeaderStyle);
            var accLeftBtn = new Rect(ax + accLabelW + 6f, row.y, arrowW, row.height);
            var accRightBtn = new Rect(row.xMax - arrowW, row.y, arrowW, row.height);
            var accValRect = new Rect(accLeftBtn.xMax + gap, row.y, accRightBtn.x - accLeftBtn.xMax - gap * 2f, row.height);

            Fill(accLeftBtn, CastBtnColor);
            GUI.Label(accLeftBtn, "◀", _tabLabelStyle);
            Fill(accValRect, new Color(0.08f, 0.11f, 0.16f, 1f));
            GUI.Label(accValRect, FormatAccessorySlotLabel(selectedAccessory), _castValueStyle);
            Fill(accRightBtn, CastBtnColor);
            GUI.Label(accRightBtn, "▶", _tabLabelStyle);

            if (canClick && leftBtn.Contains(mouse))
            {
                _pickerNotice = null;
                StepActorSelection(isRoleA, -1);
                ev.Use();
            }
            else if (canClick && rightBtn.Contains(mouse))
            {
                _pickerNotice = null;
                StepActorSelection(isRoleA, +1);
                ev.Use();
            }
            else if (canClick && accLeftBtn.Contains(mouse))
            {
                _pickerNotice = null;
                StepAccessorySelection(isRoleA, -1);
                ev.Use();
            }
            else if (canClick && accRightBtn.Contains(mouse))
            {
                _pickerNotice = null;
                StepAccessorySelection(isRoleA, +1);
                ev.Use();
            }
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
                        TapPlayback();
                }
                ev.Use();
            }
        }
    }
}
