using System.Collections.Generic;
using SoccerClub.World;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>MatchPitchStage のうち、本番の試合画面から使う部分。時刻は試合画面が決める。</summary>
    public sealed partial class MatchPitchStage
    {
        const int EntrancePerTeam = 5;
        const int EntranceTotal = EntrancePerTeam * 2;
        const float EntranceWalkSeconds = 1.3f;
        const float EntranceTurnSeconds = 0.2f;
        const float EntranceLineZ = 8.5f;
        const float EntranceSpacing = 0.54f;
        const float EntranceCenterGap = 0.62f;
        const float EntranceWalkDistance = 2.25f;
        static readonly Vector3 EntranceCamPos = new Vector3(0f, 1.85f, EntranceLineZ - 6.75f);
        static readonly Vector3 EntranceCamLook = new Vector3(0f, 1.055f, EntranceLineZ);
        const float EntranceCamFov = 26f;

        struct EntranceSlot
        {
            public MotionActor Actor;
            public float StartX;
            public float EndX;
            public float PrevX;
            public float WalkYaw;
            public bool Walking;
        }

        /// <summary>場面の 1 人の見た目。髪型は AdvCharacter の髪型の id、髪の色は HairPresetColors の番号。</summary>
        public struct ActorLook
        {
            public string HairStyle;
            public int HairColor;
            public string Accessory;
            /// <summary>名前から決まる顔。Eye が空なら、場面の見本の顔になる。</summary>
            public AdvFace Face;
        }

        bool _mirror;            // 左へ攻める（アウェイの攻撃）
        bool _homeAttacks = true;
        float _matchTime = -1f;  // 0 以上なら、この時刻の絵を出す
        int _preparedStyles;     // 先に読んでおいた髪型の数
        bool _entranceActive;
        float _entranceTime = -1f;
        readonly List<EntranceSlot> _entrance = new List<EntranceSlot>();

        /// <summary>場面の id（goal・save など）の番号。無ければ -1。</summary>
        public int FindScene(string id)
        {
            if (!LoadMotion()) return -1;
            for (int i = 0; i < _motion.Scenes.Count; i++)
                if (_motion.Scenes[i].Id == id) return i;
            return -1;
        }

        /// <summary>場面の長さ（秒）。無ければ 0。</summary>
        public float SceneSeconds(string id)
        {
            int i = FindScene(id);
            return i < 0 ? 0f : _motion.Scenes[i].Duration;
        }

        /// <summary>場面に出る人（ユニフォームの別・髪型・髪の色）。無ければ null。</summary>
        public SceneActorInfo[] SceneActors(string id)
        {
            int i = FindScene(id);
            return i < 0 ? null : _motion.Scenes[i].Actors;
        }

        /// <summary>同時に出る人数（全部の場面と入場の中でいちばん多い数）。</summary>
        public int ActorCapacity()
        {
            if (!LoadMotion()) return EntranceTotal;
            int most = EntranceTotal;
            foreach (var s in _motion.Scenes) most = Mathf.Max(most, s.Actors.Length);
            return most;
        }

        /// <summary>両クラブの 1 色目が近く、アウェイの 2 色目のほうが見分けやすいか。</summary>
        public static bool NeedsAwaySwap(int home, int away)
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return false;
            Color first = ClubColor(home);
            Color second = Hex(clubs[Mathf.Clamp(away - 1, 0, clubs.Length - 1)].Color2nd);
            float gap = ColorGap(first, ClubColor(away));
            return gap < 0.10f && ColorGap(first, second) > gap * 2f;
        }

        /// <summary>試合の前に、場面に出る選手の体と、全部の髪型を先に用意しておく（1回に1つ）。まだ残っていれば true。</summary>
        public bool PrepareNextActor()
        {
            if (!LoadMotion()) return false;
            int females = AdvCharacter.FemaleHairStyles.Length, styles = females + AdvCharacter.MaleHairStyles.Length;
            if (_pool.Count < ActorCapacity())
            {
                var made = NewActor(SoccerMotionData.HairIds[_pool.Count % SoccerMotionData.HairIds.Length]);
                made.Character.SetVisible(false);
                if (made.Shadow != null) made.Shadow.gameObject.SetActive(false);
                return true;
            }
            if (_preparedStyles >= styles) return false;
            int i = _preparedStyles++;
            AdvCharacter.PrepareHairStyle(i < females ? AdvCharacter.FemaleHairStyles[i] : AdvCharacter.MaleHairStyles[i - females]);
            return true;
        }

        /// <summary>
        /// 試合の場面を出す。homeAttacks＝ホームの攻撃（右へ攻める）。アウェイの攻撃は左右を入れ替えて左へ攻める。
        /// このあと SeekMatchScene で時刻を渡し、TickAndRender で描く。
        /// </summary>
        /// <param name="looks">1 人ずつの見た目（場面の並び順）。null なら場面の見本のまま。</param>
        public bool ShowMatchScene(string id, bool homeAttacks, ActorLook[] looks = null)
        {
            int index = FindScene(id);
            if (index < 0)
            {
                Debug.LogError("[Match3D] 場面 " + id + " が soccer_motion にありません");
                return false;
            }
            StartMotion();
            _homeAttacks = homeAttacks;
            _mirror = !homeAttacks;
            _matchTime = 0f;
            _scene = _motion.Scenes[index];
            int attack = homeAttacks ? _homeEmblem : _awayEmblem;
            int defense = homeAttacks ? _awayEmblem : _homeEmblem;
            int keeper = FindKeeperClub();
            for (int i = 0; i < _scene.Actors.Length; i++)
            {
                var a = _scene.Actors[i];
                int emblem = a.Kit == 0 ? attack : a.Kit == 1 ? defense : keeper;
                if (looks != null && i < looks.Length) _acting.Add(Acquire(looks[i].HairStyle, looks[i].HairColor, emblem, looks[i].Accessory ?? "", looks[i].Face));
                else _acting.Add(Acquire(SoccerMotionData.HairIds[a.Hair], a.HairColor, emblem));
            }
            PlaceCast();
            ApplyMotion();
            return true;
        }

        /// <summary>場面の時刻（秒）を決める。終わりを過ぎたら最後の絵のまま。</summary>
        /// <param name="frontContact">0 以上なら、ボールに当たるこの時刻（秒）を基準に、打つ人を正面から映す。</param>
        public void SeekMatchScene(float seconds, float frontContact = -1f)
        {
            if (_scene == null) return;
            _matchTime = Mathf.Max(0f, seconds);
            _frontContact = frontContact;
        }

        // 正面のカメラ。打つ人の、当たる瞬間の位置と向きが基準（1＝キャラの背の高さ）。横は打つ人の右手の側＝ゴールの内側
        const float FootFrontAhead = 2.8f;
        const float FootFrontSide = 0.6f;
        const float FootFrontHeight = 0.6f;
        // ヘディングは低い所から見上げる。顔の高さから映すと、おでこの前のボールが目に重なる
        const float HeaderFrontAhead = 1.93f;
        const float HeaderFrontSide = 0.7f;
        const float HeaderFrontHeight = 0.3f;
        // 見る高さと画角。頭の上の装飾の高さ（FrontHeadroom）で選ぶ：0＝なし・低い、1＝帽子や短い耳、2＝ウサ耳。
        // 横に長い画面（2424×1080）では絵の上下の約 79% しか見えないので、装飾の先がその中に入る値にしてある
        static readonly float[] FootFrontLook = { 0.55f, 0.72f, 0.76f };
        static readonly float[] FootFrontFov = { 30f, 37f, 40f };
        static readonly float[] HeaderFrontLook = { 0.28f, 0.36f, 0.42f }; // 首の付け根から
        static readonly float[] HeaderFrontFov = { 34f, 45f, 50f };

        float _frontContact = -1f;

        /// <summary>打つ人（攻撃側の 2 人目。MatchSceneCast の secondAttack と同じ）の番号。いなければ -1。</summary>
        int ShooterIndex()
        {
            bool first = false;
            for (int i = 0; i < _scene.Actors.Length; i++)
            {
                if (_scene.Actors[i].Kit != 0) continue;
                if (first) return i;
                first = true;
            }
            return -1;
        }

        /// <summary>装飾の id から、頭の上をどれだけ空けて映すか（FootFrontLook などの番号）。</summary>
        static int FrontHeadroom(string accessory)
        {
            switch (accessory)
            {
                case "ears_bunny":
                    return 2;
                case "ears_cat":
                case "ears_bear":
                case "ribbon":
                case "oni_red":
                case "oni_blue":
                    return 1;
                default:
                    return accessory != null && accessory.StartsWith("hat_", System.StringComparison.Ordinal) ? 1 : 0;
            }
        }

        /// <summary>打つ人を正面から映す。位置は動かさず、見る所だけ打つ人を追う。選手を置いたあとに呼ぶ。</summary>
        void ApplyFrontCamera()
        {
            int shooter = ShooterIndex();
            if (shooter < 0) return;
            float x = Mathf.Clamp(_frontContact * MotionScene.Fps, 0f, _scene.Frames.Length - 1);
            int i = Mathf.Min((int)x, _scene.Frames.Length - 2);
            var p = _scene.Frames[i].Actors[shooter];
            var q = _scene.Frames[i + 1].Actors[shooter];
            var at = Vector3.Lerp(new Vector3(p.X, 0f, p.Z), new Vector3(q.X, 0f, q.Z), x - i);
            float yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, x - i) * Mathf.Deg2Rad;
            var ahead = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            var side = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));

            bool header = _scene.Id == "header";
            var eye = at + ahead * (header ? HeaderFrontAhead : FootFrontAhead) + side * (header ? HeaderFrontSide : FootFrontSide);
            eye.y = header ? HeaderFrontHeight : FootFrontHeight;
            if (_mirror) eye.x = -eye.x;

            var character = _acting[shooter].Character;
            int room = FrontHeadroom(character.AccessoryId);
            var look = header
                ? character.HeadWorldPosition + Vector3.up * HeaderFrontLook[room]
                : _root.transform.TransformPoint(character.LocalPosition + Vector3.up * FootFrontLook[room]);
            _cam.transform.localPosition = eye;
            _cam.transform.LookAt(look, Vector3.up);
            _cam.fieldOfView = header ? HeaderFrontFov[room] : FootFrontFov[room];
        }

        /// <summary>
        /// 試合前の両チーム入場を始める。ホームは左から、アウェーは右から歩いて入り、横 1 列に並んで正面を向く。
        /// このあと SeekEntrance で時刻を渡し、TickAndRender で描く。
        /// </summary>
        public void ShowEntrance(ActorLook[] homeLooks, bool[] homeKeepers, ActorLook[] awayLooks, bool[] awayKeepers)
        {
            StartMotion();
            _entranceActive = true;
            _entranceTime = -1f;
            _entrance.Clear();
            if (_ball != null) _ball.gameObject.SetActive(false);

            _cam.transform.localPosition = EntranceCamPos;
            _cam.transform.LookAt(_root.transform.TransformPoint(EntranceCamLook), Vector3.up);
            _cam.fieldOfView = EntranceCamFov;

            int keeper = FindKeeperClub();
            AddEntranceSide(homeLooks, homeKeepers, _homeEmblem, keeper, true);
            AddEntranceSide(awayLooks, awayKeepers, _awayEmblem, keeper, false);
            PlaceCast();
        }

        void AddEntranceSide(ActorLook[] looks, bool[] keepers, int clubEmblem, int keeperEmblem, bool isHome)
        {
            if (looks == null) return;
            int count = Mathf.Min(looks.Length, EntrancePerTeam);
            float dir = isHome ? -1f : 1f;
            float walkYaw = isHome ? 90f : 270f;
            for (int i = 0; i < count; i++)
            {
                bool isKeeper = keepers != null && i < keepers.Length && keepers[i];
                int emblem = isKeeper ? keeperEmblem : clubEmblem;
                var actor = Acquire(looks[i].HairStyle, looks[i].HairColor, emblem, looks[i].Accessory ?? "", looks[i].Face);
                actor.Rig.Reset();
                actor.Character.ClearGesture();
                actor.Character.SetArms(AdvCharacter.ArmPose.Normal, true);
                actor.Character.SetExpression("normal");
                float endX = dir * (EntranceCenterGap * 0.5f + i * EntranceSpacing);
                float startX = endX + dir * (EntranceWalkDistance + i * 0.16f);
                actor.Character.SetLocalPosition(new Vector3(startX, 0f, EntranceLineZ));
                actor.Character.SetYaw(walkYaw);
                actor.Character.SetPosture(AdvCharacter.PostureMode.Walk, true);
                _acting.Add(actor);
                _entrance.Add(new EntranceSlot
                {
                    Actor = actor,
                    StartX = startX,
                    EndX = endX,
                    PrevX = startX,
                    WalkYaw = walkYaw,
                    Walking = true,
                });
            }
        }

        /// <summary>入場の時刻（秒）に合わせて位置・向き・歩きの足を合わせる。</summary>
        public void SeekEntrance(float seconds)
        {
            if (!_entranceActive) return;
            seconds = Mathf.Max(0f, seconds);
            bool reset = _entranceTime < 0f || seconds < _entranceTime;
            _entranceTime = seconds;
            float walk = Mathf.Clamp01(seconds / EntranceWalkSeconds);
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((seconds - EntranceWalkSeconds) / EntranceTurnSeconds));
            bool shouldWalk = seconds < EntranceWalkSeconds - 0.15f;

            for (int i = 0; i < _entrance.Count; i++)
            {
                var slot = _entrance[i];
                float x = Mathf.Lerp(slot.StartX, slot.EndX, walk);
                float yaw = Mathf.LerpAngle(slot.WalkYaw, 180f, turn);
                if (reset)
                {
                    slot.Actor.Character.SetPosture(shouldWalk ? AdvCharacter.PostureMode.Walk : AdvCharacter.PostureMode.Stand, true);
                    slot.Actor.Character.AdvanceWalkDistance(Mathf.Abs(x - slot.StartX));
                    slot.Walking = shouldWalk;
                }
                else
                {
                    float moved = Mathf.Abs(x - slot.PrevX);
                    if (moved > 0f) slot.Actor.Character.AdvanceWalkDistance(moved);
                    if (slot.Walking != shouldWalk)
                    {
                        slot.Actor.Character.SetPosture(shouldWalk ? AdvCharacter.PostureMode.Walk : AdvCharacter.PostureMode.Stand);
                        slot.Walking = shouldWalk;
                    }
                }

                slot.PrevX = x;
                _entrance[i] = slot;
                slot.Actor.Character.SetLocalPosition(new Vector3(x, 0f, EntranceLineZ));
                slot.Actor.Character.SetYaw(yaw);
                if (slot.Actor.Shadow != null)
                {
                    slot.Actor.Shadow.localPosition = new Vector3(x, 0.012f, EntranceLineZ);
                    slot.Actor.Shadow.localScale = slot.Actor.ShadowScale;
                }
            }
        }

        /// <summary>姿勢の左右を入れ替える。</summary>
        public static void MirrorPose(float[] p)
        {
            for (int i = 0; i < 3; i++) Swap(p, SoccerPoseMath.ArmL + i, SoccerPoseMath.ArmR + i);
            for (int i = 0; i < 5; i++) Swap(p, SoccerPoseMath.LegL + i, SoccerPoseMath.LegR + i);
            p[SoccerPoseMath.Px] = -p[SoccerPoseMath.Px];
            p[SoccerPoseMath.HipRoll] = -p[SoccerPoseMath.HipRoll];
            p[SoccerPoseMath.HipYaw] = -p[SoccerPoseMath.HipYaw];
            p[SoccerPoseMath.SpineRoll] = -p[SoccerPoseMath.SpineRoll];
            p[SoccerPoseMath.SpineYaw] = -p[SoccerPoseMath.SpineYaw];
            p[SoccerPoseMath.HeadRoll] = -p[SoccerPoseMath.HeadRoll];
            p[SoccerPoseMath.HeadYaw] = -p[SoccerPoseMath.HeadYaw];
        }

        static void Swap(float[] p, int a, int b)
        {
            float t = p[a];
            p[a] = p[b];
            p[b] = t;
        }
    }
}
