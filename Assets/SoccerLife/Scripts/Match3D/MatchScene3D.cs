using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using SoccerClub.UI;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 本番の試合画面（MatchScreenView.Scene3D.cs）に 3D の絵を渡す。通常のビルドでも動く。
    /// 試合の前の画面で少しずつ用意し、3 秒使われなかったら片づける。
    /// </summary>
    public sealed class MatchScene3D : MonoBehaviour, IMatchScene3D
    {
        const float IdleCloseSeconds = 3f;
        const float PitchRefreshSeconds = 1f; // 選手のいないピッチは動かないので、毎コマは描かない

        MatchPitchStage _stage;
        int _homeEmblem;
        int _awayEmblem;
        MatchResult _result;
        int _round = -1;
        bool _inEntrance;
        bool _inPitch;
        float _pitchDrawn;
        int _entranceKey;
        float _lastUse;
        int _renderedFrame = -1;

        // シュートの場面は、当たる少し前から打つ人を正面から映し、当たった瞬間に一瞬止める（秒）
        const float FrontLeadSeconds = 0.7f;
        const float HoldSeconds = 0.2f;
        const float FlashSeconds = 0.12f;
        const float FlashAlpha = 0.35f;

        // ボールに当たる時刻（秒）。止めるのはこの場面だけ
        static readonly Dictionary<string, float> Contacts = new Dictionary<string, float>
        {
            { "goal", 2.74f },
            { "header", 1.95f },
            { "save", 2.74f },
            { "post", 2.74f },
            { "miss", 2.74f },
        };

        // 長さは soccer_motion.bytes と同じ（止める時間は入れない）。舞台を作る前（試合の長さの計算）に要るので、ここにも持つ。
        static readonly Dictionary<string, Vector2> Times = new Dictionary<string, Vector2>
        {
            // 場面の長さ、決着の時刻（秒）
            { "goal", new Vector2(7.17f, 3.21f) },
            { "header", new Vector2(5.57f, 2.33f) },
            { "save", new Vector2(4.80f, 3.25f) },
            { "post", new Vector2(4.80f, 3.25f) },
            { "miss", new Vector2(4.80f, 3.25f) },
            { "tackle_s", new Vector2(2.17f, 0.77f) },
            { "cut_s", new Vector2(2.07f, 0.92f) },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("MatchScene3D");
            DontDestroyOnLoad(go);
            Main3DHook.MatchScene = go.AddComponent<MatchScene3D>();
        }

        void OnDestroy()
        {
            Close();
            if (ReferenceEquals(Main3DHook.MatchScene, this)) Main3DHook.MatchScene = null;
        }

        void Update()
        {
            if (_stage != null && Time.unscaledTime - _lastUse > IdleCloseSeconds) Close();
        }

        void Close()
        {
            if (_stage != null) _stage.Dispose();
            _stage = null;
            _result = null;
            _round = -1;
            _inEntrance = false;
            _inPitch = false;
            _entranceKey = 0;
        }

        public string[] Plan(IList<DuelEvent> events) { return MatchScenePlan.Build(events); }

        public float SceneSeconds(string id)
        {
            Vector2 t;
            return Times.TryGetValue(id, out t) ? t.x + HoldOf(id) : 0f;
        }

        public float EventSeconds(string id)
        {
            Vector2 t;
            return Times.TryGetValue(id, out t) ? t.y + HoldOf(id) : 0f; // 決着は、どの場面でも当たったあと
        }

        static float HoldOf(string id) { return Contacts.ContainsKey(id) ? HoldSeconds : 0f; }

        /// <summary>止める時間を入れた時刻から、動きのデータの時刻へ。リプレイは止めないので、いつも引く。</summary>
        static float MotionSeconds(string id, float seconds, bool replay)
        {
            float contact;
            if (!Contacts.TryGetValue(id, out contact)) return seconds;
            if (replay) return seconds - HoldSeconds;
            return seconds <= contact ? seconds : Mathf.Max(contact, seconds - HoldSeconds);
        }

        public bool FrontShot(string id, float seconds, out float flash)
        {
            flash = 0f;
            float contact;
            if (!Contacts.TryGetValue(id, out contact)) return false;
            float held = seconds - contact;
            if (held < -FrontLeadSeconds || held >= HoldSeconds) return false;
            if (held >= 0f) flash = FlashAlpha * Mathf.Clamp01(1f - held / FlashSeconds);
            return true;
        }

        bool Open(Club home, Club away)
        {
            _lastUse = Time.unscaledTime;
            if (_stage != null && _stage.IsOpen && _homeEmblem == home.EmblemIndex && _awayEmblem == away.EmblemIndex) return false;
            Close();
            _homeEmblem = home.EmblemIndex;
            _awayEmblem = away.EmblemIndex;
            _stage = new MatchPitchStage(_homeEmblem, _awayEmblem, false);
            return true;
        }

        public bool Prepare(Club home, Club away)
        {
            // デバッグのピッチの確認画面と同時には開かない
            if (Main3DHook.IsMatchPitchOpen != null && Main3DHook.IsMatchPitchOpen()) return false;
            if (Open(home, away)) return true;
            return _stage.PrepareNextActor();
        }

        public bool AwaySwapped(Club home, Club away)
        {
            return home != null && away != null && MatchPitchStage.NeedsAwaySwap(home.EmblemIndex, away.EmblemIndex);
        }

        public Texture Render(MatchResult result, int round, string id, float seconds, bool replay)
        {
            if (result == null || result.Home == null || result.Away == null) return null;
            Open(result.Home, result.Away);
            if (_inEntrance || !ReferenceEquals(_result, result) || _round != round)
            {
                var duel = result.Events[round];
                bool homeAttacks = duel.AttackClub == result.Home;
                if (!_stage.ShowMatchScene(id, homeAttacks, MatchSceneCast.Build(_stage, id, result, duel, homeAttacks))) return null;
                _inEntrance = false;
                _inPitch = false;
                _entranceKey = 0;
                _result = result;
                _round = round;
                _renderedFrame = -1;
            }

            float flash;
            bool front = !replay && FrontShot(id, seconds, out flash);
            bool held = front && seconds >= Contacts[id];
            _stage.SeekMatchScene(MotionSeconds(id, seconds, replay), front ? Contacts[id] : -1f);
            // OnGUI は 1 コマに何度も呼ばれるので、描くのは 1 回だけ
            if (_renderedFrame != Time.frameCount && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                _renderedFrame = Time.frameCount;
                _stage.TickAndRender(held ? 0f : Time.deltaTime); // 止めている間は、まばたきも止める
            }

            return _stage.Texture;
        }

        public Texture RenderEntrance(Club home, Club away, LineupSlot[] homeFive, LineupSlot[] awayFive, float seconds)
        {
            if (home == null || away == null) return null;
            if (Main3DHook.IsMatchPitchOpen != null && Main3DHook.IsMatchPitchOpen()) return null;
            Open(home, away);
            int key = EntranceKey(home, away, homeFive, awayFive);
            if (!_inEntrance || _entranceKey != key)
            {
                var homeLooks = BuildEntranceLooks(homeFive, out var homeKeepers);
                var awayLooks = BuildEntranceLooks(awayFive, out var awayKeepers);
                _stage.ShowEntrance(homeLooks, homeKeepers, awayLooks, awayKeepers);
                _inEntrance = true;
                _inPitch = false;
                _entranceKey = key;
                _result = null;
                _round = -1;
                _renderedFrame = -1;
            }

            _stage.SeekEntrance(seconds);
            if (_renderedFrame != Time.frameCount && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                _renderedFrame = Time.frameCount;
                _stage.TickAndRender(Time.deltaTime);
            }

            return _stage.Texture;
        }

        public Texture RenderPitch(Club home, Club away)
        {
            if (home == null || away == null) return null;
            if (Main3DHook.IsMatchPitchOpen != null && Main3DHook.IsMatchPitchOpen()) return null;
            Open(home, away);
            if (_stage.Texture == null) return null;
            if (!_inPitch)
            {
                _stage.SetView(MatchPitchStage.View.AttackRight); // 前の場面と入場を片づける
                _inPitch = true;
                _inEntrance = false;
                _entranceKey = 0;
                _result = null;
                _round = -1;
                _renderedFrame = -1;
                _pitchDrawn = -PitchRefreshSeconds;
            }

            bool stale = !_stage.Texture.IsCreated() || Time.unscaledTime - _pitchDrawn >= PitchRefreshSeconds;
            if (stale && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                _pitchDrawn = Time.unscaledTime;
                _stage.TickAndRender(0f);
            }

            return _stage.Texture;
        }

        static MatchPitchStage.ActorLook[] BuildEntranceLooks(LineupSlot[] slots, out bool[] keepers)
        {
            if (slots == null || slots.Length == 0)
            {
                keepers = new bool[0];
                return new MatchPitchStage.ActorLook[0];
            }

            var looks = new List<MatchPitchStage.ActorLook>(slots.Length);
            var isKeeper = new List<bool>(slots.Length);
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.Player == null) continue;
                looks.Add(MatchSceneCast.LookOf(slot.Player));
                isKeeper.Add(slot.Slot == Position.GK);
            }

            keepers = isKeeper.ToArray();
            return looks.ToArray();
        }

        static int EntranceKey(Club home, Club away, LineupSlot[] homeFive, LineupSlot[] awayFive)
        {
            unchecked
            {
                int hash = home.EmblemIndex * 397 ^ away.EmblemIndex;
                hash = HashSlots(hash, homeFive);
                hash = HashSlots(hash, awayFive);
                return hash;
            }
        }

        static int HashSlots(int hash, LineupSlot[] slots)
        {
            unchecked
            {
                if (slots == null) return hash * 31;
                hash = hash * 31 + slots.Length;
                for (int i = 0; i < slots.Length; i++)
                {
                    var slot = slots[i];
                    hash = hash * 31 + (slot != null && slot.Player != null && slot.Player.Id != null ? slot.Player.Id.GetHashCode() : -1);
                    hash = hash * 31 + (slot != null ? (int)slot.Slot : -1);
                }
                return hash;
            }
        }
    }
}
