using System;
using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.UI;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 優勝の場面。11 人が台に並び、キャプテンがカップを両手で胸の前に抱える。スポットライトがキャプテンから全員へ広がり、みんなが跳ね、金と銀のテープが降る。
    /// 舞台は TheaterSets.csv の「優勝」。役者は 1 コマに 1 人ずつ作る（始まりで長く止まらないように）。
    /// </summary>
    public sealed class AwardScene : IDisposable
    {
        const float HoldSeconds = 2.4f;      // 並んでから、喜ぶまで
        const float TapAfterCheer = 1.0f;    // 喜び始めてから、タップで終われるまで
        const float AutoAfterCheer = 6.5f;   // AUTO のとき、喜び始めてから終わるまで
        const float FadeSeconds = 0.5f;
        const int TapeCount = 84;
        const float TapeTop = 3.3f;
        const float TapeBottom = 0.45f;

        static readonly string[] SpotNames =
        {
            "前/3", "前/1", "前/2", "前/4", "前/5", "後ろ/3", "後ろ/4", "後ろ/2", "後ろ/5", "後ろ/1", "後ろ/6"
        };

        sealed class Member
        {
            public AdvCharacter Character;
            public Vector3 Pos;
            public float NextJump;
        }

        sealed class Tape
        {
            public Transform Body;
            public Vector3 Pos;
            public float Fall;
            public float Sway;
            public float Phase;
            public Vector3 Spin;
        }

        readonly AwardRequest _request;
        readonly TheaterSet _set;
        readonly List<Member> _members = new List<Member>();
        readonly List<Tape> _tapes = new List<Tape>();
        StageBeams _beams;
        float _time;
        float _cheerTime = -1f;
        bool _built;
        bool _finished;
        bool _disposed;
        GUIStyle _titleStyle;
        GUIStyle _subStyle;
        GUIStyle _nextStyle;

        public AwardScene(AwardRequest request)
        {
            _request = request;
            _set = new TheaterSet("優勝");
            _set.SetTimeOfDay(TheaterTimeOfDay.Night);
        }

        public bool IsFinished { get { return _finished; } }
        public bool Cheering { get { return _cheerTime >= 0f; } }

        void BuildNext()
        {
            int index = _members.Count;
            if (index < SpotNames.Length && index < _request.Players.Count)
            {
                AddMember(_request.Players[index], SpotNames[index], index);
                return;
            }

            BuildTapes();
            _set.SetTimeOfDay(TheaterTimeOfDay.Night);
            _set.UseStageLights(); // 背景と芝は夜のまま、台と選手だけを照らす。あとから足した物（カップなど）にも効くように、最後に呼ぶ
            _beams = new StageBeams(_set.Root, TheaterSet.TheaterLayer);
            for (int i = 0; i < _members.Count; i++)
                _members[i].Character.SetLightingTint(new Color(1f, 0.985f, 0.95f, 1f), new Color(1f, 1f, 0.985f, 1f));
            // キャプテンの近くから始めて、全員が入る所まで引く
            _set.SnapCamera(new Vector3(0f, 1.25f, 5.6f), new Vector3(0f, 1.05f, 0f));
            _set.ResetCamera(HoldSeconds * 0.85f);
            _built = true;
        }

        void AddMember(Player player, string spotName, int index)
        {
            TheaterSet.SpotDef spot;
            if (!_set.TryGetSpot(spotName, out spot))
            {
                Debug.LogWarning("[Theater] 優勝の舞台に立ち位置 " + spotName + " がありません");
                spot = new TheaterSet.SpotDef { Position = Vector3.zero };
            }

            bool male = player.Gender == Gender.Male;
            string name = player.Name ?? "";
            var ch = new AdvCharacter(TheaterSet.TheaterLayer, _set.Root, AdvLook.HairStyleFor(name, male));
            ch.SetHairColor(AdvLook.HairColorFor(name));
            ch.SetFace(AdvLook.FaceFor(name, male));
            ch.ApplyClubColor(_request.EmblemIndex);
            ch.SetAccessory(AdvAccessory.PickFor(name, male));
            ch.TrySetExpressionByName("笑顔");
            ch.SetLocalPosition(spot.Position);
            ch.SetYaw(spot.Yaw);

            bool plate = spotName == "前/2";
            bool certificate = spotName == "前/4";
            ch.SetArms(index == 0 || plate || certificate ? AdvCharacter.ArmPose.Hold : AdvCharacter.ArmPose.Cheer, true);
            ch.Tick(0.001f); // 体のひねりを止めた形にしてから、物を骨に付ける

            // 跳ねたときに一緒に動くように、体の骨に付ける
            Attach(ch, "prop_medal", Vector3.zero, 1f, ch.FindBone("spine"));
            if (index == 0) Attach(ch, "prop_trophy", new Vector3(0f, 0.05f, 0.235f), 0.50f, ch.FindBone("hips"));
            else if (plate) Attach(ch, "prop_winplate", new Vector3(0f, 0.035f, 0.235f), 0.92f, ch.FindBone("hips"));
            else if (certificate) Attach(ch, "prop_certificate", new Vector3(0f, 0.13f, 0.235f), 1.05f, ch.FindBone("hips"));
            _members.Add(new Member { Character = ch, Pos = spot.Position, NextJump = 0.25f * (index % 4) });
        }

        /// <summary>キャラの足もとを原点に物を付ける。bone があれば、その骨に付いて動く。</summary>
        Transform Attach(AdvCharacter ch, string asset, Vector3 localPos, float scale, Transform bone)
        {
            var holder = _set.SpawnProp(asset, ch.Root.transform);
            if (holder == null) return null;
            holder.localPosition = localPos;
            holder.localRotation = Quaternion.identity;
            holder.localScale = Vector3.one * scale;
            if (bone != null) holder.SetParent(bone, true);
            return holder;
        }

        void BuildTapes()
        {
            var gold = _set.SpawnProp("prop_goldtape_one_glow", _set.Root);
            var silver = _set.SpawnProp("prop_silvertape_one_glow", _set.Root);
            if (gold == null || silver == null) return;
            for (int i = 0; i < TapeCount; i++)
            {
                var source = i % 4 == 0 ? silver : gold;
                bool behind = i % 2 == 0;
                float x = behind ? UnityEngine.Random.Range(-3f, 3f) : UnityEngine.Random.Range(1.95f, 3f) * (i % 4 == 1 ? 1f : -1f);
                var body = i == 0 ? silver : i == 1 ? gold : UnityEngine.Object.Instantiate(source.gameObject, _set.Root, false).transform;
                body.localScale = Vector3.one * UnityEngine.Random.Range(0.8f, 1.5f);
                body.gameObject.SetActive(false);
                _tapes.Add(new Tape
                {
                    Body = body,
                    // 半分は選手の後ろ、半分は手前。手前は顔にかからないよう、左右の端だけ
                    Pos = new Vector3(x, TapeTop + UnityEngine.Random.Range(0f, TapeTop - TapeBottom), behind ? UnityEngine.Random.Range(-1.75f, -1.4f) : UnityEngine.Random.Range(0.3f, 0.9f)),
                    Fall = UnityEngine.Random.Range(0.55f, 1.0f),
                    Sway = UnityEngine.Random.Range(0.04f, 0.14f),
                    Phase = UnityEngine.Random.Range(0f, 6.28f),
                    Spin = new Vector3(UnityEngine.Random.Range(-160f, 160f), UnityEngine.Random.Range(-240f, 240f), UnityEngine.Random.Range(-160f, 160f))
                });
            }
        }

        void StartCheer()
        {
            if (_cheerTime >= 0f) return;
            _cheerTime = 0f;
            _set.ResetCamera(0.6f);
            for (int i = 0; i < _members.Count; i++)
                _members[i].Character.TrySetExpressionByName(i % 3 == 1 ? "笑顔" : "キラキラ");

            for (int i = 0; i < _tapes.Count; i++)
                if (_tapes[i].Body != null) _tapes[i].Body.gameObject.SetActive(true);
        }

        public void Tick(float dt, bool auto)
        {
            if (_disposed || _finished) return;
            if (!_built)
            {
                BuildNext();
                return;
            }

            _time += dt;
            if (_cheerTime < 0f && _time >= HoldSeconds) StartCheer();
            else if (_cheerTime >= 0f)
            {
                _cheerTime += dt;
                if (auto && _cheerTime >= AutoAfterCheer) _finished = true;
            }

            if (_beams != null) _beams.Tick(dt, _cheerTime >= 0f);

            for (int i = 0; i < _members.Count; i++)
            {
                var m = _members[i];
                if (_cheerTime >= 0f)
                {
                    m.NextJump -= dt;
                    if (m.NextJump <= 0f)
                    {
                        m.Character.PlayGesture("跳ねる");
                        m.NextJump = 1.1f + 0.17f * (i % 5);
                    }
                }

                m.Character.Tick(dt);
            }

            if (_cheerTime >= 0f)
            {
                for (int i = 0; i < _tapes.Count; i++)
                {
                    var t = _tapes[i];
                    if (t.Body == null) continue;
                    t.Pos.y -= t.Fall * dt;
                    if (t.Pos.y < TapeBottom) t.Pos.y += TapeTop - TapeBottom;
                    t.Phase += dt * 2.4f;
                    t.Body.localPosition = t.Pos + Vector3.right * (Mathf.Sin(t.Phase) * t.Sway);
                    t.Body.Rotate(t.Spin * dt, Space.Self);
                }
            }

            _set.UpdateCamera(dt);
            _set.Render();
        }

        /// <summary>1 回目のタップで喜び始める。そのあとのタップで終わる。</summary>
        public void OnTap()
        {
            if (!_built || _finished) return;
            if (_cheerTime < 0f) StartCheer();
            else if (_cheerTime >= TapAfterCheer) _finished = true;
        }

        /// <summary>1920×1080 の座標で描く。舞台・帯・幕は、横長の画面では左右にはみ出して画面いっぱいになる。</summary>
        public void Draw()
        {
            if (_disposed) return;
            EnsureStyles();
            var full = _set.ViewRect1920;
            if (!_built)
            {
                Fill(full, Color.black);
                return;
            }

            GUI.color = Color.white;
            if (_set.Texture != null) GUI.DrawTexture(full, _set.Texture, ScaleMode.StretchToFill, false);
            if (_cheerTime >= 0f)
            {
                float k = Mathf.Clamp01((_cheerTime - 0.3f) / 0.35f);
                k = 1f - (1f - k) * (1f - k);
                float x = Mathf.Lerp(-full.width, 0f, k);
                Fill(new Rect(full.x + x, 850f, full.width, 176f), new Color(0.10f, 0.15f, 0.33f, 0.90f));
                Fill(new Rect(full.x + x, 850f, full.width, 6f), new Color(0.95f, 0.78f, 0.30f, 1f));
                Fill(new Rect(full.x + x, 1020f, full.width, 6f), new Color(0.95f, 0.78f, 0.30f, 1f));
                GUI.color = Color.white;
                GUI.Label(new Rect(x, 858f, 1920f, 100f), _request.Title ?? "", _titleStyle);
                GUI.Label(new Rect(x, 954f, 1920f, 56f), _request.Sub ?? "", _subStyle);
                if (_cheerTime >= TapAfterCheer && Mathf.Repeat(_cheerTime, 1f) < 0.65f)
                    GUI.Label(new Rect(1760f, 950f, 120f, 60f), "▼", _nextStyle);
            }

            float fade = 1f - Mathf.Clamp01(_time / FadeSeconds);
            if (fade > 0f) Fill(full, new Color(0f, 0f, 0f, fade));
            GUI.color = Color.white;
        }

        void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = Style(76, new Color(1f, 0.88f, 0.42f, 1f));
            _subStyle = Style(36, Color.white);
            _nextStyle = Style(36, new Color(1f, 0.88f, 0.42f, 1f));
        }

        static GUIStyle Style(int size, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = JapaneseFont.Resolve(), fontSize = size, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false
            };
            style.normal.textColor = color;
            return style;
        }

        static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            for (int i = 0; i < _members.Count; i++) _members[i].Character.Dispose();
            _members.Clear();
            _tapes.Clear();
            if (_beams != null) _beams.Dispose();
            _beams = null;
            _set.Dispose();
        }
    }
}
