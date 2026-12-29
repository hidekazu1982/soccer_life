using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SoccerClub.Core;
using SoccerClub.UI;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Theater
{
    public sealed class TheaterStepDef
    {
        public int Step;
        public string Role;
        public string Cmd;
        public string Value;
        public string Line;
        public string Face;
        public string Scene = ""; // 場面の印（本編で組み立てた劇だけ）
        public bool WithNext;     // 終わるのを待たずに次の命令も始める（同上）
    }

    public sealed class TheaterScriptDef
    {
        public string ScriptId;
        public string Kind;
        public string Trigger;
        public string Stage;
        public string Condition;
        public string SetName;
        public string Story = "";
        public int Episode;
        public string MemoryAdd = "";
        public string Recap = "";
        public readonly List<TheaterStepDef> Steps = new List<TheaterStepDef>();
    }

    public struct TheaterActorInfo
    {
        public string Role;
        public string DisplayName;
        public Gender Gender;
        public string Title;
        public Color HairColor;
        public string HairStyle; // AdvCharacter.FemaleHairStyles／MaleHairStyles の番号。空なら性別から選ぶ
        public string Accessory; // 装飾の id。null なら名前から決める、"" なら付けない
        public bool LikePhoto;   // true なら Look のとおりに、クラブハウスなどの写真と同じ髪と服にする（本編で組み立てた劇）
        public bool IsStaff;
        public StaffLook Look;
    }

    public enum SpeechWindowSide
    {
        Left,
        Center,
        Right,
    }

    /// <summary>
    /// 3D 劇の台本（TheaterScripts.csv）を読み、step の順に 1 行ずつ演じる進行役。
    /// 役者（{A}・{B}…）の登場・移動・座る・立つ・表情・口パクセリフ・しるし・カメラ・結果までを制御する。
    /// 親密度などのゲーム数値は変更しない。
    /// </summary>
    public sealed class TheaterDirector : IDisposable
    {
        public enum PlayMode
        {
            Recap,
            Action,
            Speech,
            Result,
            Finished,
            Preparing, // 役者を 1 コマに 1 人ずつ作っている（まだ何も見せない）
        }

        public struct ActiveMarkInfo
        {
            public string Type;
            public Vector2 GuiPos1920;
            public float NormalizedTime;
            public bool TailLeft; // しっぽが左下（役の右上に出す）なら true
            public float Scale;   // カメラが寄っているときの大きさの倍率
        }

        sealed class ActorSlot
        {
            public string Role;
            public string DisplayName;
            public Gender Gender;
            public string Title;
            public AdvCharacter Character;
            public string BaseAccessory; // ふだんの装飾。面を外したら戻す
            public int ShadowIndex = -1;
            public bool Visible;
            public Vector3 Pos;
            public float Yaw;
            public float TargetY;
            public bool Moving;
            public Vector3 MoveTarget;
            public float ArrivalYaw;
            public bool DespawnOnArrive;
            public bool Turning;
            public float TurnTargetYaw;
            public bool Seated;
            public string ReservedSeatGroup = "";
            public int ReservedSeatIndex = -1;
            public float ReservedSeatY = -0.11f;
            // ベンチやイス（手前の場所がある席）に腰かける・立つときの小さなジャンプ
            public bool HighSeat;
            public Vector3 SeatPos;
            public float SeatYaw;
            public Vector3 SeatFront;
            public bool Hopping;
            public float HopTime;
            public Vector3 HopFrom;
            public Vector3 HopTo;
            public string MarkType = "";
            public float MarkTimeLeft;
            public float MarkDuration = 1.5f;
        }

        const string ScriptsCsvPath = "Theater/TheaterScripts";
        const float WalkSpeed = 1.0f;
        const float TurnSpeedDeg = 420f;
        const float SeatHeightLerpSpeed = 0.44f; // 0.11m / 0.25s
        const float HopDuration = 0.35f;
        const float HopHeight = 0.10f;
        const float MarkDisplayDuration = 1.5f;
        const float MarkOffsetUp = 0.60f;
        const float MarkOffsetSide = 0.40f;
        const float MarkBasePxPerMeter = 440f; // お花見の基本カメラでの 1m の高さ（1920×1080）
        const float RecapDisplayDuration = 2.5f;
        const float FacePartnerMaxYaw = 45f; // 「向く：相手」の最大の角度（0＝正面）
        const float FaceRoleMaxYaw = 45f;    // 「向く：役の名前」の最大の角度（60 だと、横髪の長い人の顔が隠れる）
        const float FaceViewMaxYaw = 34f;    // 同じ。カメラから見た角度の最大（立ちポーズの体のひねり 6 度を除く）。画面の真ん中に立つ人が横を向きすぎない
        const float CameraDistance = 7.6f;
        const float SeatedBodyMaxYaw = 35f;  // 座っている人の体の最大の角度（足が席に刺さらないように、残りは首で向く）
        const float OpeningPause = 0.5f;

        readonly TheaterScriptDef _script;
        readonly TheaterSet _set;
        readonly Dictionary<string, ActorSlot> _actors = new Dictionary<string, ActorSlot>();
        readonly List<ActorSlot> _actorList = new List<ActorSlot>();

        int _stepCursor;
        PlayMode _mode = PlayMode.Action;
        float _waitTimer;
        float _markWaitTimer;
        float _recapTimer;
        ActorSlot _speakingActor;
        SpeechWindowSide _speechWindowSide = SpeechWindowSide.Center;
        string _speechFullText = "";
        string _recapText = "";
        string _resultText = "";
        bool _choosing; // 「選ぶ」の途中（Choose が呼ばれるまで進まない）
        string _scene = "";
        float _sceneTime;
        Queue<TheaterActorInfo> _waitingActors; // 1 コマに 1 人ずつ作るときの、まだ作っていない役者
        readonly int _clubEmblemIndex;
        bool _disposed;

        public TheaterScriptDef Script => _script;
        public TheaterSet Set => _set;
        public PlayMode Mode => _mode;
        public bool IsFinished => _mode == PlayMode.Finished;
        public bool IsPreparing => _mode == PlayMode.Preparing;

        /// <summary>今の場面の印と、その場面になってからの秒数。</summary>
        public string Scene => _scene;
        public float SceneTime => _sceneTime;
        public int CurrentStepIndex => _stepCursor;
        public int TotalSteps => _script != null ? _script.Steps.Count : 0;

        public string SpeakerName => _speakingActor != null ? _speakingActor.DisplayName : "";
        public Gender SpeakerGender => _speakingActor != null ? _speakingActor.Gender : Gender.Female;
        public string SpeakerTitle => _speakingActor != null ? _speakingActor.Title : "";
        public SpeechWindowSide SpeakerWindowSide => _speechWindowSide;
        public string FullSpeech => _speechFullText;
        public string VisibleSpeech => _speakingActor != null && _speakingActor.Character != null
            ? _speakingActor.Character.VisibleSpeech
            : _speechFullText;
        public bool IsSpeechRevealing => _mode == PlayMode.Speech && _speakingActor != null
            && _speakingActor.Character != null && _speakingActor.Character.IsTalking;
        public bool AwaitingChoice => _choosing && !IsSpeechRevealing;
        public string RecapText => _recapText;
        public string ResultText => _resultText;

        /// <summary>結果の文の下に足す 1 行（本編の親密度・コンディション）。空なら足さない。</summary>
        public string ResultNote { get; set; } = "";

        public string GetActorHairStyle(string role)
        {
            if (!string.IsNullOrEmpty(role) && _actors.TryGetValue(role, out var slot) && slot.Character != null)
                return slot.Character.HairStyle;
            return "";
        }

        public TheaterDirector(TheaterScriptDef script, IReadOnlyList<TheaterActorInfo> actors, int clubEmblemIndex,
            TheaterTimeOfDay initialTimeOfDay = TheaterTimeOfDay.Day, bool oneActorPerFrame = false)
        {
            _script = script;
            _clubEmblemIndex = clubEmblemIndex;
            string setName = !string.IsNullOrEmpty(script.SetName) ? script.SetName : "お花見";
            _set = new TheaterSet(setName);
            _set.SetTimeOfDay(initialTimeOfDay);

            if (oneActorPerFrame && actors != null && actors.Count > 0)
            {
                _waitingActors = new Queue<TheaterActorInfo>(actors);
                _mode = PlayMode.Preparing;
                return;
            }

            if (actors != null && actors.Count > 0)
            {
                for (int i = 0; i < actors.Count; i++)
                {
                    CreateActor(actors[i]);
                }
            }
            else
            {
                CreateActor("A", "選手A", Gender.Female, "FW", AdvCharacter.HairPresetColors[0], clubEmblemIndex);
                CreateActor("B", "選手B", Gender.Female, "MF", AdvCharacter.HairPresetColors[1], clubEmblemIndex);
            }

            Begin();
        }

        void CreateActor(TheaterActorInfo info)
        {
            string role = !string.IsNullOrEmpty(info.Role) ? info.Role : ((char)('A' + _actorList.Count)).ToString();
            string name = !string.IsNullOrEmpty(info.DisplayName) ? info.DisplayName : ("選手" + role);
            if (info.LikePhoto)
            {
                CreateActorLikePhoto(role, name, info);
                return;
            }

            Color hair = info.HairColor.a > 0.001f
                ? info.HairColor
                : AdvLook.HairColorFor(name); // 試合の 3D と同じ人は同じ髪の色
            CreateActor(role, name, info.Gender, info.Title ?? "", hair, _clubEmblemIndex, info.HairStyle, info.Accessory);
        }

        /// <summary>役者がそろったら、幕が開く前の動きを済ませて始める。</summary>
        void Begin()
        {
            ApplyLightingTintToActors();

            if (_script != null && !string.IsNullOrWhiteSpace(_script.Recap))
            {
                _recapText = "前回：" + ExpandNames(_script.Recap.Trim());
                _recapTimer = RecapDisplayDuration;
                _mode = PlayMode.Recap;
            }
            else
            {
                _mode = PlayMode.Action;
                BeginNextStep();
            }
            Tick(0f);
        }

        /// <summary>
        /// 名前から髪型を決める（同じ選手はいつも同じ髪型）。相手役ともう同じ髪型なら次の髪型にする。
        /// string.GetHashCode は起動ごとに変わることがあるので使わない。
        /// </summary>
        string PickHairStyle(string displayName, Gender gender)
        {
            var pool = gender == Gender.Male ? AdvCharacter.MaleHairStyles : AdvCharacter.FemaleHairStyles;
            uint hash = 2166136261u;
            string key = displayName ?? "";
            unchecked
            {
                for (int i = 0; i < key.Length; i++) hash = (hash ^ key[i]) * 16777619u;
            }
            int start = (int)(hash % (uint)pool.Length);
            for (int k = 0; k < pool.Length; k++)
            {
                string style = pool[(start + k) % pool.Length];
                bool used = false;
                for (int i = 0; i < _actorList.Count; i++)
                    if (_actorList[i].Character != null && _actorList[i].Character.HairStyle == style) used = true;
                if (!used) return style;
            }
            return pool[start];
        }

        /// <summary>私服で演じる劇か。デートの舞台、恋人の 2 人の帰り道、クリスマスと大みそか（ユーザー決定）。</summary>
        public static bool WearsCasual(TheaterScriptDef script)
        {
            if (script == null) return false;
            switch (script.SetName)
            {
                case "公園":
                case "遊園地":
                case "水族館":
                case "ショッピング":
                case "クリスマスベンチ":
                case "クリスマス食堂":
                case "大みそか": return true;
                case "帰り道": return script.Stage == "恋人";
                default: return false;
            }
        }

        void CreateActor(string role, string displayName, Gender gender, string title, Color hairColor, int clubEmblemIndex, string hairStyle = null, string accessory = null)
        {
            if (string.IsNullOrEmpty(hairStyle)) hairStyle = PickHairStyle(displayName, gender);
            var ch = new AdvCharacter(TheaterSet.TheaterLayer, _set.Root, hairStyle);
            ch.SetHairColor(hairColor);
            ch.ApplyClubColor(clubEmblemIndex);
            bool male = gender == Gender.Male;
            ch.SetFace(AdvLook.FaceFor(displayName, male));
            string season = null; // 季節の服に合わせる装飾
            if (WearsCasual(_script) && ch.SetOutfit(AdvLook.CasualFor(male)))
                ch.SetOutfitColors(AdvLook.CasualColorsFor(displayName, male));
            else if (_script != null && (_script.SetName == "夏祭り" || _script.SetName == "ハロウィン"))
            {
                var outfit = _script.SetName == "夏祭り" ? AdvLook.YukataFor(male) : AdvLook.CostumeFor(displayName);
                if (ch.SetOutfit(outfit))
                {
                    ch.SetOutfitColors(AdvLook.SeasonColorsFor(displayName, outfit));
                    if (outfit == AdvOutfit.YukataFemale) season = "flower";
                    else if (outfit == AdvOutfit.Witch) season = "hat_witch";
                }
            }

            ch.SetAccessory(accessory ?? season ?? AdvAccessory.PickFor(displayName, male));
            AddActor(role, displayName, gender, title, ch);
        }

        /// <summary>髪型・髪の色・装飾・服を、写真（AdvPortraitStudio）と同じ決め方にした役者。</summary>
        void CreateActorLikePhoto(string role, string displayName, TheaterActorInfo info)
        {
            var look = info.Look;
            var ch = new AdvCharacter(TheaterSet.TheaterLayer, _set.Root, AdvLook.HairStyleFor(look.Name, look.Male));
            AddActor(role, displayName, look.Male ? Gender.Male : Gender.Female, info.Title ?? "", ch);
            AdvPortraitStudio.DressPlayer(ch, look.Name, look.Male, look.EmblemIndex, false);
            if (info.IsStaff && !AdvPortraitStudio.DressAsStaff(ch, look))
                throw new InvalidOperationException("スーツの体が使えません: " + displayName); // 呼んだ側は今までの画面を出す
            _actors[role].BaseAccessory = ch.AccessoryId;
        }

        void AddActor(string role, string displayName, Gender gender, string title, AdvCharacter ch)
        {
            ch.SetVisible(false);
            var slot = new ActorSlot
            {
                Role = role,
                DisplayName = displayName,
                Gender = gender,
                Title = title,
                Character = ch,
                BaseAccessory = ch.AccessoryId,
                ShadowIndex = _set.RegisterActorShadow("Actor_" + role),
                Visible = false,
            };
            _set.UpdateActorShadow(slot.ShadowIndex, Vector3.zero, false, false);
            _actors[role] = slot;
            _actorList.Add(slot);
        }

        public void SetTimeOfDay(TheaterTimeOfDay tod)
        {
            if (_disposed || _set == null) return;
            _set.SetTimeOfDay(tod);
            ApplyLightingTintToActors();
        }

        void ApplyLightingTintToActors()
        {
            if (_set == null) return;
            _set.GetActorLightingTint(out var bodyHairTint, out var faceTint);
            for (int i = 0; i < _actorList.Count; i++)
                _actorList[i].Character?.SetLightingTint(bodyHairTint, faceTint);
        }

        public void GetActiveMarks(List<ActiveMarkInfo> results)
        {
            results.Clear();
            if (_disposed || _set == null) return;
            for (int i = 0; i < _actorList.Count; i++)
            {
                var a = _actorList[i];
                if (!a.Visible || a.MarkTimeLeft <= 0f || string.IsNullOrEmpty(a.MarkType)) continue;
                // 顔に重ならないよう、頭の斜め上（画面の中央側）に出す。HeadWorldPosition は首の付け根
                bool tailLeft = a.Pos.x >= 0f;
                Vector3 neck = a.Character.HeadWorldPosition;
                Vector3 markWorld = neck + Vector3.up * MarkOffsetUp + Vector3.right * (tailLeft ? -MarkOffsetSide : MarkOffsetSide);
                float pxPerMeter = Mathf.Abs(_set.WorldToGui1920(neck + Vector3.up).y - _set.WorldToGui1920(neck).y);
                results.Add(new ActiveMarkInfo
                {
                    Type = a.MarkType,
                    GuiPos1920 = _set.WorldToGui1920(markWorld),
                    TailLeft = tailLeft,
                    Scale = Mathf.Clamp(pxPerMeter / MarkBasePxPerMeter, 0.8f, 1.5f),
                    NormalizedTime = 1f - Mathf.Clamp01(a.MarkTimeLeft / Mathf.Max(a.MarkDuration, 0.01f)),
                });
            }
        }

        /// <summary>画面タップで前回の1行を進める／セリフの全文表示／次ステップへ進む／結果画面を閉じる。</summary>
        public void OnTap()
        {
            if (_disposed) return;
            if (_mode == PlayMode.Recap)
            {
                _recapTimer = 0f;
                _mode = PlayMode.Action;
                BeginNextStep();
            }
            else if (_mode == PlayMode.Speech)
            {
                if (_speakingActor != null && _speakingActor.Character != null && _speakingActor.Character.IsTalking)
                {
                    _speakingActor.Character.CompleteSpeech();
                }
                else if (!_choosing)
                {
                    EndSpeech();
                }
            }
            else if (_mode == PlayMode.Result)
            {
                _mode = PlayMode.Finished;
            }
        }

        void EndSpeech()
        {
            if (_speakingActor != null && _speakingActor.Character != null)
                _speakingActor.Character.StopSay();
            _speakingActor = null;
            _speechFullText = "";
            _mode = PlayMode.Action;
            BeginNextStep();
        }

        /// <summary>「選ぶ」で待っているとき、続きの命令を受けとって進める。</summary>
        public void Choose(IReadOnlyList<TheaterStepDef> next)
        {
            if (_disposed || !AwaitingChoice) return;
            _choosing = false;
            _script.Steps.InsertRange(_stepCursor, next);
            EndSpeech();
        }

        public void Tick(float dt)
        {
            if (_disposed || _set == null) return;
            if (_mode == PlayMode.Preparing)
            {
                CreateActor(_waitingActors.Dequeue());
                if (_waitingActors.Count == 0) Begin();
                return;
            }

            dt = Mathf.Max(0f, dt);

            // 大きな dt（早送り等）でも歩きや補間が安定するよう細分化する
            float remaining = dt;
            int guard = 0;
            do
            {
                float stepDt = Mathf.Min(remaining, 0.05f);
                remaining -= stepDt;
                StepSimulation(stepDt);
                guard++;
            } while (remaining > 0.0001f && guard < 20 && !_disposed && _mode != PlayMode.Finished);

            _set.Render();
        }

        void StepSimulation(float dt)
        {
            if (_waitTimer > 0f) _waitTimer = Mathf.Max(0f, _waitTimer - dt);
            if (_markWaitTimer > 0f) _markWaitTimer = Mathf.Max(0f, _markWaitTimer - dt);

            if (!_placing) _sceneTime += dt;

            _set.UpdateCamera(dt);

            for (int i = 0; i < _actorList.Count; i++)
            {
                var a = _actorList[i];
                if (a.MarkTimeLeft > 0f)
                {
                    a.MarkTimeLeft -= dt;
                    if (a.MarkTimeLeft <= 0f)
                    {
                        a.MarkTimeLeft = 0f;
                        a.MarkType = "";
                    }
                }

                if (a.Moving)
                {
                    Vector3 delta = a.MoveTarget - a.Pos;
                    delta.y = 0f;
                    float dist = delta.magnitude;
                    float move = WalkSpeed * dt;
                    if (dist <= move + 0.005f)
                    {
                        a.Pos.x = a.MoveTarget.x;
                        a.Pos.z = a.MoveTarget.z;
                        a.Character.AdvanceWalkDistance(dist);
                        a.Moving = false;
                        a.Character.SetPosture(AdvCharacter.PostureMode.Stand);
                        if (a.DespawnOnArrive)
                        {
                            a.DespawnOnArrive = false;
                            a.Visible = false;
                            a.Character.SetVisible(false);
                        }
                        else
                        {
                            a.Turning = true;
                            a.TurnTargetYaw = a.ArrivalYaw;
                        }
                    }
                    else
                    {
                        Vector3 dir = delta / dist;
                        a.Pos.x += dir.x * move;
                        a.Pos.z += dir.z * move;
                        a.Character.AdvanceWalkDistance(move);
                        float walkYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                        a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, walkYaw, TurnSpeedDeg * dt);
                    }
                }
                else if (a.Turning)
                {
                    a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, a.TurnTargetYaw, TurnSpeedDeg * dt);
                    if (Mathf.Abs(Mathf.DeltaAngle(a.Yaw, a.TurnTargetYaw)) <= 0.5f)
                    {
                        a.Yaw = a.TurnTargetYaw;
                        a.Turning = false;
                    }
                }

                // 座り・立ちの Y 高さ補間（ベンチやイスは手前の場所と席の間を小さく跳んで移る）
                if (a.Hopping)
                {
                    a.HopTime += dt;
                    float u = Mathf.Clamp01(a.HopTime / HopDuration);
                    float e = u * u * (3f - 2f * u);
                    a.Pos = Vector3.Lerp(a.HopFrom, a.HopTo, e) + Vector3.up * (HopHeight * 4f * u * (1f - u));
                    if (u >= 1f)
                    {
                        a.Pos = a.HopTo;
                        a.Hopping = false;
                    }
                }
                else if (Mathf.Abs(a.Pos.y - a.TargetY) > 0.0005f)
                {
                    a.Pos.y = Mathf.MoveTowards(a.Pos.y, a.TargetY, SeatHeightLerpSpeed * dt);
                }

                if (a.Visible)
                {
                    a.Character.SetLocalPosition(a.Pos);
                    a.Character.SetYaw(a.Yaw);
                    a.Character.Tick(dt);
                }
                bool onSheet = a.Seated || a.ReservedSeatIndex >= 0;
                _set.UpdateActorShadow(a.ShadowIndex, a.Pos, a.Visible, a.Seated, a.Yaw, onSheet);
            }

            if (_mode == PlayMode.Recap)
            {
                _recapTimer -= dt;
                if (_recapTimer <= 0f)
                {
                    _recapTimer = 0f;
                    _mode = PlayMode.Action;
                    BeginNextStep();
                }
            }
            else if (_mode == PlayMode.Action && !IsAnyActionRunning())
            {
                BeginNextStep();
            }
        }

        bool IsAnyActionRunning()
        {
            if (_waitTimer > 0f || _markWaitTimer > 0f || _set.IsCameraMoving) return true;
            for (int i = 0; i < _actorList.Count; i++)
            {
                var a = _actorList[i];
                if (!a.Visible) continue;
                if (a.Moving || a.Turning || a.Hopping) return true;
                if (Mathf.Abs(a.Pos.y - a.TargetY) > 0.002f) return true;
                if (a.Character.IsGesturePlaying || a.Character.IsPostureTransitioning || a.Character.IsHeadTurning) return true;
            }
            return false;
        }

        static bool IsParallelizable(TheaterStepDef s)
        {
            if (s == null || string.IsNullOrEmpty(s.Role)) return false;
            if (s.Cmd == "登場" || s.Cmd == "移動") return true;
            if (s.Cmd == "動き" && (s.Value == "座る" || s.Value == "立つ")) return true;
            return false;
        }

        bool _openingDone;
        bool _placing;

        /// <summary>最初のセリフ（やしるし・カメラなど）より前の「登場・移動・座る・立つ・向く・表情・面」か。</summary>
        static bool IsOpeningStep(TheaterStepDef s)
        {
            if (s == null || string.IsNullOrEmpty(s.Role)) return false;
            return s.Cmd == "登場" || s.Cmd == "移動" || s.Cmd == "向く" || s.Cmd == "表情" || s.Cmd == "面"
                || (s.Cmd == "動き" && (s.Value == "座る" || s.Value == "立つ"));
        }

        /// <summary>
        /// 幕が開いたとき、キャラがもう場面にいるようにする。最初のセリフより前の動きを、画面に出さずに一気に終わらせる。
        /// 話の途中で入ってくる人は、今までどおり歩いて入る。
        /// </summary>
        void PlaceOpeningActors()
        {
            _placing = true;
            while (_script != null && _stepCursor < _script.Steps.Count && IsOpeningStep(_script.Steps[_stepCursor]))
            {
                ExecuteStep(_script.Steps[_stepCursor++]);
                if (_waitingActors != null) SkipWalks();
                for (int i = 0; i < 400 && IsAnyActionRunning(); i++) StepSimulation(0.05f);
            }
            _placing = false;
            _waitTimer = Mathf.Max(_waitTimer, OpeningPause); // 場面を見せる短い間
        }

        /// <summary>歩く途中を計算せず、行き先に着いたことにする（人数の多い劇で、始まりの 1 コマを短くする）。</summary>
        void SkipWalks()
        {
            for (int i = 0; i < _actorList.Count; i++)
            {
                var a = _actorList[i];
                if (!a.Moving) continue;
                a.Pos = new Vector3(a.MoveTarget.x, a.Pos.y, a.MoveTarget.z);
                a.Yaw = a.ArrivalYaw;
            }
        }

        void BeginNextStep()
        {
            if (_placing) return;
            if (!_openingDone)
            {
                _openingDone = true;
                PlaceOpeningActors();
                if (IsAnyActionRunning()) return;
            }
            int guard = 0;
            while (_mode == PlayMode.Action && guard < 32)
            {
                guard++;
                if (_script == null || _stepCursor >= _script.Steps.Count)
                {
                    _mode = PlayMode.Finished;
                    return;
                }

                var s1 = _script.Steps[_stepCursor++];
                ExecuteStep(s1);

                // 2つ続く「登場」「移動」「座る」「立つ」が別々の役なら同時に開始する
                if (_mode == PlayMode.Action && IsParallelizable(s1) && _stepCursor < _script.Steps.Count)
                {
                    var s2 = _script.Steps[_stepCursor];
                    if (IsParallelizable(s2) && s2.Role != s1.Role)
                    {
                        _stepCursor++;
                        ExecuteStep(s2);
                    }
                }

                if (_mode != PlayMode.Action) return;
                if (!s1.WithNext && IsAnyActionRunning()) return;
            }
        }

        void ExecuteStep(TheaterStepDef s)
        {
            if (!string.IsNullOrEmpty(s.Scene))
            {
                _scene = s.Scene;
                _sceneTime = 0f;
            }

            ActorSlot actor = null;
            if (!string.IsNullOrEmpty(s.Role) && !_actors.TryGetValue(s.Role, out actor))
            {
                Warn(s, "未知の役 '" + s.Role + "'");
                return;
            }

            switch (s.Cmd)
            {
                case "登場":
                    if (actor == null) { Warn(s, "登場に role がありません"); return; }
                    ExecuteEnter(actor, s);
                    break;
                case "退場":
                    if (actor == null) { Warn(s, "退場に role がありません"); return; }
                    ExecuteExit(actor, s);
                    break;
                case "移動":
                    if (actor == null) { Warn(s, "移動に role がありません"); return; }
                    ExecuteMove(actor, s);
                    break;
                case "向く":
                    if (actor == null) { Warn(s, "向くに role がありません"); return; }
                    ExecuteTurn(actor, s);
                    break;
                case "動き":
                    if (actor == null) { Warn(s, "動きに role がありません"); return; }
                    ExecuteGesture(actor, s);
                    break;
                case "腕":
                    if (actor == null) { Warn(s, "腕に role がありません"); return; }
                    if (s.Value == "上げる") actor.Character.SetArms(AdvCharacter.ArmPose.Cheer);
                    else if (s.Value == "下げる") actor.Character.SetArms(AdvCharacter.ArmPose.Normal);
                    else Warn(s, "未知の腕の形 '" + s.Value + "'");
                    break;
                case "表情":
                    if (actor == null) { Warn(s, "表情に role がありません"); return; }
                    ApplyFace(actor, string.IsNullOrEmpty(s.Value) ? s.Face : s.Value, s);
                    break;
                case "面":
                    if (actor == null) { Warn(s, "面に role がありません"); return; }
                    ExecuteMask(actor, s);
                    break;
                case "セリフ":
                    if (actor == null) { Warn(s, "セリフに role がありません"); return; }
                    ExecuteSpeech(actor, s);
                    break;
                case "選ぶ":
                    if (actor == null) { Warn(s, "選ぶに role がありません"); return; }
                    ExecuteSpeech(actor, s);
                    _choosing = true;
                    break;
                case "しるし":
                    if (actor == null) { Warn(s, "しるしに role がありません"); return; }
                    ExecuteMark(actor, s);
                    break;
                case "カメラ":
                    ExecuteCamera(s);
                    break;
                case "待つ":
                    if (float.TryParse(s.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float sec) && sec > 0f)
                        _waitTimer = Mathf.Max(_waitTimer, sec);
                    else
                        Warn(s, "待つ の秒数が不正です: '" + s.Value + "'");
                    break;
                case "結果":
                    _resultText = ExpandNames(s.Line);
                    if (!string.IsNullOrEmpty(ResultNote)) _resultText += "\n" + ResultNote;
                    _mode = PlayMode.Result;
                    break;
                default:
                    Warn(s, "未知の命令 '" + s.Cmd + "'");
                    break;
            }
        }

        /// <summary>節分の鬼の面。値は「赤鬼をかぶる」「赤鬼をのせる」「青鬼をかぶる」「青鬼をのせる」「外す」。</summary>
        void ExecuteMask(ActorSlot actor, TheaterStepDef s)
        {
            string id;
            switch ((s.Value ?? "").Trim())
            {
                case "赤鬼をかぶる": id = "oni_red_face"; break;
                case "赤鬼をのせる": id = "oni_red"; break;
                case "青鬼をかぶる": id = "oni_blue_face"; break;
                case "青鬼をのせる": id = "oni_blue"; break;
                case "外す": id = actor.BaseAccessory; break;
                default:
                    Warn(s, "未知の面 '" + s.Value + "'");
                    return;
            }

            actor.Character.SetAccessory(id);
            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
        }

        void StartHop(ActorSlot actor, Vector3 to)
        {
            actor.HopFrom = actor.Pos;
            actor.HopTo = to;
            actor.HopTime = 0f;
            actor.Hopping = true;
            actor.TargetY = to.y;
        }

        /// <summary>ベンチやイスに座ったまま歩き出す台本でも、席の中を通らないように手前へ戻す。</summary>
        static void LeaveHighSeat(ActorSlot actor)
        {
            if (actor.HighSeat && actor.Seated) actor.Pos = actor.SeatFront;
            actor.Hopping = false;
        }

        void ExecuteEnter(ActorSlot actor, TheaterStepDef s)
        {
            ParsePlaceAndDirection(s.Value, out string place, out string dirHint);
            // 席を選ぶとき、これから入ってくる側に近い席になるよう、先に出入り口の位置にしておく（向きが無ければ左）
            if (!actor.Visible && _set.TryGetWing(dirHint.Contains("右") ? "右" : "左", out Vector3 enterFrom))
                actor.Pos = new Vector3(enterFrom.x, 0f, enterFrom.z);
            if (!TryResolveDestination(actor, place, out Vector3 destPos, out float destYaw, out bool isSeat, out float seatY))
            {
                Warn(s, "未知の登場場所 '" + s.Value + "'");
                return;
            }

            string wingSide;
            if (dirHint.Contains("左")) wingSide = "左";
            else if (dirHint.Contains("右")) wingSide = "右";
            else wingSide = destPos.x >= 0f ? "左" : "右";

            if (!_set.TryGetWing(wingSide, out Vector3 startPos))
                startPos = new Vector3(wingSide == "左" ? 3.2f : -3.2f, 0f, destPos.z);

            actor.Visible = true;
            actor.Character.SetVisible(true);
            actor.Seated = false;
            actor.TargetY = 0f;
            actor.Character.SetHeadLook(0f);
            actor.Pos = new Vector3(startPos.x, 0f, startPos.z);
            if (!isSeat) ClearSeatReservation(actor);
            else actor.ReservedSeatY = seatY;

            Vector3 d = destPos - actor.Pos;
            actor.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            actor.Character.SetLocalPosition(actor.Pos);
            actor.Character.SetYaw(actor.Yaw);
            actor.Character.SetPosture(AdvCharacter.PostureMode.Walk);
            actor.Moving = true;
            actor.MoveTarget = new Vector3(destPos.x, 0f, destPos.z);
            actor.ArrivalYaw = destYaw;
            actor.DespawnOnArrive = false;
            actor.Turning = false;

            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
        }

        void ExecuteExit(ActorSlot actor, TheaterStepDef s)
        {
            string side = s.Value.Contains("右") ? "右" : (s.Value.Contains("左") ? "左" : (actor.Pos.x >= 0f ? "左" : "右"));
            if (!_set.TryGetWing(side, out Vector3 wingPos))
                wingPos = new Vector3(side == "左" ? 3.2f : -3.2f, 0f, actor.Pos.z);

            LeaveHighSeat(actor);
            ClearSeatReservation(actor);
            actor.Seated = false;
            actor.TargetY = 0f;
            actor.Character.SetPosture(AdvCharacter.PostureMode.Walk);
            actor.Moving = true;
            actor.Character.SetHeadLook(0f);
            actor.MoveTarget = new Vector3(wingPos.x, 0f, wingPos.z);
            actor.DespawnOnArrive = true;
            actor.Turning = false;
            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
        }

        void ExecuteMove(ActorSlot actor, TheaterStepDef s)
        {
            LeaveHighSeat(actor);
            if (!TryResolveDestination(actor, s.Value.Trim(), out Vector3 destPos, out float destYaw, out bool isSeat, out float seatY))
            {
                Warn(s, "未知の移動先 '" + s.Value + "'");
                return;
            }
            if (!isSeat) ClearSeatReservation(actor);
            else actor.ReservedSeatY = seatY;

            actor.Character.SetHeadLook(0f);
            actor.Seated = false;
            actor.TargetY = 0f;
            actor.Character.SetPosture(AdvCharacter.PostureMode.Walk);
            actor.Moving = true;
            actor.MoveTarget = new Vector3(destPos.x, 0f, destPos.z);
            actor.ArrivalYaw = destYaw;
            actor.DespawnOnArrive = false;
            actor.Turning = false;
            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
        }

        void ExecuteTurn(ActorSlot actor, TheaterStepDef s)
        {
            string v = s.Value.Trim();
            float targetYaw;
            float headYaw = 0f;
            if (v == "相手")
            {
                var other = GetOtherActor(actor);
                if (other != null)
                {
                    Vector3 d = other.Pos - actor.Pos;
                    targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    // 真横を向くと髪で顔が隠れるので、少しカメラ側を向いて止める
                    targetYaw = Mathf.Clamp(targetYaw, -FacePartnerMaxYaw, FacePartnerMaxYaw);
                }
                else targetYaw = 0f;
            }
            else if (v == "正面") targetYaw = 0f;
            else if (v == "左") targetYaw = 75f;
            else if (v == "右") targetYaw = -75f;
            else if (_actors.TryGetValue(v, out var target) && target != actor)
            {
                Vector3 d = DestinationOf(target) - DestinationOf(actor);
                float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -FaceRoleMaxYaw, FaceRoleMaxYaw);
                float toCamera = Mathf.Atan2(-DestinationOf(actor).x, CameraDistance - DestinationOf(actor).z) * Mathf.Rad2Deg;
                yaw = Mathf.Min(yaw, toCamera + FaceViewMaxYaw);
                // もともと斜めに置いた席（会議室のいす）では、席の角度までは体ごと向いてよい
                float bodyMax = Mathf.Max(SeatedBodyMaxYaw, Mathf.Abs(actor.SeatYaw));
                targetYaw = actor.Seated ? Mathf.Clamp(yaw, -bodyMax, bodyMax) : yaw;
                headYaw = yaw - targetYaw;
            }
            else
            {
                Warn(s, "未知の向き '" + v + "'");
                return;
            }
            actor.Turning = true;
            actor.TurnTargetYaw = targetYaw;
            actor.Character.SetHeadLook(headYaw);
            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
        }

        /// <summary>今いる所。歩いている途中や、席と手前の間を跳んでいる途中なら、その行き先。</summary>
        static Vector3 DestinationOf(ActorSlot actor)
        {
            if (actor.Hopping) return actor.HopTo;
            return actor.Moving ? actor.MoveTarget : actor.Pos;
        }

        void ExecuteGesture(ActorSlot actor, TheaterStepDef s)
        {
            string g = s.Value.Trim();
            if (!actor.Character.PlayGesture(g))
            {
                Warn(s, "未知の動き '" + g + "'");
                return;
            }
            if (g == "座る" || g == "立つ") actor.Character.SetHeadLook(0f);
            if (g == "座る")
            {
                actor.Seated = true;
                if (actor.ReservedSeatIndex >= 0 && actor.HighSeat)
                {
                    StartHop(actor, actor.SeatPos);
                    actor.Turning = true;
                    actor.TurnTargetYaw = actor.SeatYaw;
                }
                else actor.TargetY = actor.ReservedSeatIndex >= 0 ? actor.ReservedSeatY : -0.11f;
            }
            else if (g == "立つ")
            {
                if (actor.Seated && actor.HighSeat) StartHop(actor, actor.SeatFront);
                actor.Seated = false;
                actor.TargetY = 0f;
            }
            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
        }

        void ExecuteSpeech(ActorSlot actor, TheaterStepDef s)
        {
            // 話していない役の口パクを止める
            for (int i = 0; i < _actorList.Count; i++)
                if (_actorList[i] != actor) _actorList[i].Character?.StopSay();

            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
            _speakingActor = actor;
            _speechWindowSide = DecideWindowSide(actor);
            _speechFullText = ExpandNames(s.Line);
            actor.Character.Say(_speechFullText, pauseAtPunctuation: true);
            _mode = PlayMode.Speech;
        }

        SpeechWindowSide DecideWindowSide(ActorSlot actor)
        {
            if (_set == null || actor == null) return SpeechWindowSide.Center;
            Vector3 worldPos = _set.Root != null
                ? _set.Root.TransformPoint(actor.Pos)
                : (actor.Character != null ? actor.Character.HeadWorldPosition : actor.Pos);
            float screenX = _set.WorldToGui1920(worldPos).x;
            if (screenX < 860f) return SpeechWindowSide.Left;
            if (screenX > 1060f) return SpeechWindowSide.Right;
            return SpeechWindowSide.Center;
        }

        void ExecuteMark(ActorSlot actor, TheaterStepDef s)
        {
            string m = s.Value.Trim();
            if (!TheaterEmotes.IsKnown(m))
            {
                Warn(s, "未知のしるし '" + m + "'");
                return;
            }
            actor.MarkType = m;
            actor.MarkDuration = MarkDisplayDuration;
            actor.MarkTimeLeft = MarkDisplayDuration;
            _markWaitTimer = Mathf.Max(_markWaitTimer, MarkDisplayDuration);
            if (!string.IsNullOrEmpty(s.Face)) ApplyFace(actor, s.Face, s);
        }

        void ExecuteCamera(TheaterStepDef s)
        {
            string v = s.Value.Trim();
            if (v.StartsWith("寄る"))
            {
                string targetRole = s.Role;
                for (int i = 0; i < _actorList.Count; i++)
                {
                    string r = _actorList[i].Role;
                    if (string.IsNullOrEmpty(r)) continue;
                    string fullWidth = r.Length == 1 && r[0] >= 'A' && r[0] <= 'Z'
                        ? ((char)('Ａ' + (r[0] - 'A'))).ToString()
                        : r;
                    if (v.Contains(r) || v.Contains(fullWidth))
                    {
                        targetRole = r;
                        break;
                    }
                }
                if (!string.IsNullOrEmpty(targetRole) && _actors.TryGetValue(targetRole, out var actor))
                    _set.FocusActor(actor.Pos, 0.5f);
                else
                    Warn(s, "カメラ 寄る の対象役が見つかりません: '" + v + "'");
            }
            else if (v == "引く")
            {
                _set.ResetCamera(0.5f);
            }
            else
            {
                Warn(s, "未知のカメラ指定 '" + v + "'");
            }
        }

        bool TryResolveDestination(ActorSlot actor, string place, out Vector3 pos, out float yaw, out bool isSeat, out float seatY)
        {
            pos = Vector3.zero;
            yaw = 0f;
            isSeat = false;
            seatY = 0f;

            if (_set.TryGetSeats(place, out var seats) && seats.Count > 0)
            {
                // すでに同じグループの席を予約済みならそれを使う。なければ今の位置にいちばん近い空き席を選ぶ
                int chosen = -1;
                if (actor.ReservedSeatGroup == place && actor.ReservedSeatIndex >= 0 && actor.ReservedSeatIndex < seats.Count)
                {
                    chosen = actor.ReservedSeatIndex;
                }
                else
                {
                    float bestDist = float.MaxValue;
                    for (int i = 0; i < seats.Count; i++)
                    {
                        if (IsSeatTakenByOther(actor, place, i)) continue;
                        float d = Vector2.Distance(
                            new Vector2(actor.Pos.x, actor.Pos.z),
                            new Vector2(seats[i].Position.x, seats[i].Position.z));
                        if (d < bestDist)
                        {
                            bestDist = d;
                            chosen = i;
                        }
                    }
                    if (chosen < 0) chosen = 0;
                    actor.ReservedSeatGroup = place;
                    actor.ReservedSeatIndex = chosen;
                }
                var seat = seats[chosen];
                actor.HighSeat = seat.HasFront;
                actor.SeatPos = seat.Position;
                actor.SeatYaw = seat.Yaw;
                actor.SeatFront = seat.Front;
                pos = seat.HasFront ? seat.Front : seat.Position;
                yaw = seat.HasFront ? seat.FrontYaw : seat.Yaw;
                isSeat = true;
                seatY = seat.Position.y;
                return true;
            }

            if (_set.TryGetSpot(place, out var spot))
            {
                pos = spot.Position;
                yaw = spot.Yaw;
                return true;
            }
            return false;
        }

        bool IsSeatTakenByOther(ActorSlot self, string group, int index)
        {
            for (int i = 0; i < _actorList.Count; i++)
            {
                var other = _actorList[i];
                if (other == self) continue;
                if (other.ReservedSeatGroup == group && other.ReservedSeatIndex == index)
                    return true;
            }
            return false;
        }

        static void ClearSeatReservation(ActorSlot actor)
        {
            actor.ReservedSeatGroup = "";
            actor.ReservedSeatIndex = -1;
            actor.HighSeat = false;
        }

        ActorSlot GetOtherActor(ActorSlot self)
        {
            for (int i = 0; i < _actorList.Count; i++)
                if (_actorList[i] != self) return _actorList[i];
            return null;
        }

        void ApplyFace(ActorSlot actor, string faceName, TheaterStepDef s)
        {
            if (string.IsNullOrWhiteSpace(faceName)) return;
            if (!actor.Character.TrySetExpressionByName(faceName))
                Warn(s, "未知の表情 '" + faceName + "'");
        }

        string ExpandNames(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string res = text;
            for (int i = 0; i < _actorList.Count; i++)
            {
                var a = _actorList[i];
                if (!string.IsNullOrEmpty(a.Role))
                    res = res.Replace("{" + a.Role + "}", a.DisplayName);
            }
            return res;
        }

        static void ParsePlaceAndDirection(string raw, out string place, out string dirHint)
        {
            place = (raw ?? "").Trim();
            dirHint = "";
            int open = place.IndexOf('（');
            int close = place.IndexOf('）');
            if (open < 0)
            {
                open = place.IndexOf('(');
                close = place.IndexOf(')');
            }
            if (open >= 0 && close > open)
            {
                dirHint = place.Substring(open + 1, close - open - 1).Trim();
                place = place.Substring(0, open).Trim();
            }
        }

        void Warn(TheaterStepDef s, string message)
        {
            string id = _script != null ? _script.ScriptId : "?";
            Debug.LogWarning("[Theater] " + message + " (script=" + id + ", step=" + s.Step + ")");
        }

        /// <summary>Resources/Theater/TheaterScripts.csv を読み込み、台本一覧を返す。</summary>
        public static List<TheaterScriptDef> LoadScripts()
        {
            var result = new List<TheaterScriptDef>();
            var byId = new Dictionary<string, TheaterScriptDef>();
            var asset = Resources.Load<TextAsset>(ScriptsCsvPath);
            if (asset == null)
            {
                Debug.LogError("[Theater] Resources/" + ScriptsCsvPath + ".csv がありません");
                return result;
            }
            var lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var cols = SplitCsvLine(line);
                if (cols.Count < 12) continue;

                string id = cols[0].Trim();
                if (string.IsNullOrEmpty(id)) continue;

                if (!byId.TryGetValue(id, out var def))
                {
                    def = new TheaterScriptDef
                    {
                        ScriptId = id,
                        Kind = cols[1].Trim(),
                        Trigger = cols[2].Trim(),
                        Stage = cols[3].Trim(),
                        Condition = cols[4].Trim(),
                        SetName = cols[5].Trim(),
                    };
                    byId[id] = def;
                    result.Add(def);
                }

                if (cols.Count > 12 && string.IsNullOrEmpty(def.Story))
                {
                    string story = cols[12].Trim();
                    if (!string.IsNullOrEmpty(story)) def.Story = story;
                }
                if (cols.Count > 13 && def.Episode == 0)
                {
                    if (int.TryParse(cols[13].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int ep) && ep > 0)
                        def.Episode = ep;
                }
                if (cols.Count > 14 && string.IsNullOrEmpty(def.MemoryAdd))
                {
                    string mem = cols[14].Trim();
                    if (!string.IsNullOrEmpty(mem)) def.MemoryAdd = mem;
                }
                if (cols.Count > 15 && string.IsNullOrEmpty(def.Recap))
                {
                    string recap = cols[15].Trim();
                    if (!string.IsNullOrEmpty(recap)) def.Recap = recap;
                }

                int.TryParse(cols[6].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int stepNum);
                def.Steps.Add(new TheaterStepDef
                {
                    Step = stepNum,
                    Role = cols[7].Trim(),
                    Cmd = cols[8].Trim(),
                    Value = cols[9].Trim(),
                    Line = cols[10].Trim(),
                    Face = cols[11].Trim(),
                });
            }

            for (int i = 0; i < result.Count; i++)
                result[i].Steps.Sort((a, b) => a.Step.CompareTo(b.Step));
            return result;
        }

        static List<string> SplitCsvLine(string line)
        {
            var cols = new List<string>(16);
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    cols.Add(sb.ToString());
                    sb.Length = 0;
                }
                else
                {
                    sb.Append(c);
                }
            }
            cols.Add(sb.ToString());
            return cols;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            for (int i = 0; i < _actorList.Count; i++)
                _actorList[i].Character?.Dispose();
            _actorList.Clear();
            _actors.Clear();
            _speakingActor = null;
            _set?.Dispose();
        }
    }
}
