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

        MatchPitchStage _stage;
        int _homeEmblem;
        int _awayEmblem;
        MatchResult _result;
        int _round = -1;
        float _lastUse;
        int _renderedFrame = -1;

        // 長さは soccer_motion.bytes と同じ。舞台を作る前（試合の長さの計算）に要るので、ここにも持つ。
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
        }

        public string[] Plan(IList<DuelEvent> events) { return MatchScenePlan.Build(events); }

        public float SceneSeconds(string id)
        {
            Vector2 t;
            return Times.TryGetValue(id, out t) ? t.x : 0f;
        }

        public float EventSeconds(string id)
        {
            Vector2 t;
            return Times.TryGetValue(id, out t) ? t.y : 0f;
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

        public Texture Render(MatchResult result, int round, string id, float seconds)
        {
            if (result == null || result.Home == null || result.Away == null) return null;
            Open(result.Home, result.Away);
            if (!ReferenceEquals(_result, result) || _round != round)
            {
                var duel = result.Events[round];
                bool homeAttacks = duel.AttackClub == result.Home;
                if (!_stage.ShowMatchScene(id, homeAttacks, MatchSceneCast.Build(_stage, id, result, duel, homeAttacks))) return null;
                _result = result;
                _round = round;
                _renderedFrame = -1;
            }

            _stage.SeekMatchScene(seconds);
            // OnGUI は 1 コマに何度も呼ばれるので、描くのは 1 回だけ
            if (_renderedFrame != Time.frameCount && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                _renderedFrame = Time.frameCount;
                _stage.TickAndRender(Time.deltaTime);
            }

            return _stage.Texture;
        }
    }
}
