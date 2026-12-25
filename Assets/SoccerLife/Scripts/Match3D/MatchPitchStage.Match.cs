using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>MatchPitchStage のうち、本番の試合画面から使う部分。時刻は試合画面が決める。</summary>
    public sealed partial class MatchPitchStage
    {
        bool _mirror;            // 左へ攻める（アウェイの攻撃）
        bool _homeAttacks = true;
        float _matchTime = -1f;  // 0 以上なら、この時刻の絵を出す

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

        /// <summary>試合の前に、場面に出る選手を先に作っておく（1回に1人）。まだ残っていれば true。</summary>
        public bool PrepareNextActor()
        {
            if (!LoadMotion()) return false;
            for (int hair = 0; hair < SoccerMotionData.HairIds.Length; hair++)
            {
                int need = 0;
                foreach (var s in _motion.Scenes)
                {
                    int n = 0;
                    foreach (var a in s.Actors) if (a.Hair == hair) n++;
                    need = Mathf.Max(need, n);
                }
                int have = 0;
                foreach (var p in _pool) if (p.Hair == hair) have++;
                if (have >= need) continue;
                var made = NewActor(hair);
                made.Character.SetVisible(false);
                if (made.Shadow != null) made.Shadow.gameObject.SetActive(false);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 試合の場面を出す。homeAttacks＝ホームの攻撃（右へ攻める）。アウェイの攻撃は左右を入れ替えて左へ攻める。
        /// このあと SeekMatchScene で時刻を渡し、TickAndRender で描く。
        /// </summary>
        public bool ShowMatchScene(string id, bool homeAttacks)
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
            foreach (var a in _scene.Actors)
                _acting.Add(Acquire(a.Hair, a.HairColor, a.Kit == 0 ? attack : a.Kit == 1 ? defense : keeper));
            PlaceCast();
            ApplyMotion();
            return true;
        }

        /// <summary>場面の時刻（秒）を決める。終わりを過ぎたら最後の絵のまま。</summary>
        public void SeekMatchScene(float seconds)
        {
            if (_scene == null) return;
            _matchTime = Mathf.Max(0f, seconds);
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
