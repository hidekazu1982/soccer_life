using SoccerClub.World;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>MatchPitchStage のうち、本番の試合画面から使う部分。時刻は試合画面が決める。</summary>
    public sealed partial class MatchPitchStage
    {
        /// <summary>場面の 1 人の見た目。髪型は AdvCharacter の髪型の id、髪の色は HairPresetColors の番号。</summary>
        public struct ActorLook
        {
            public string HairStyle;
            public int HairColor;
            public string Accessory;
        }

        bool _mirror;            // 左へ攻める（アウェイの攻撃）
        bool _homeAttacks = true;
        float _matchTime = -1f;  // 0 以上なら、この時刻の絵を出す
        int _preparedStyles;     // 先に読んでおいた髪型の数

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

        /// <summary>同時に出る人数（全部の場面の中でいちばん多い数）。</summary>
        public int ActorCapacity()
        {
            if (!LoadMotion()) return 0;
            int most = 0;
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
                if (looks != null && i < looks.Length) _acting.Add(Acquire(looks[i].HairStyle, looks[i].HairColor, emblem, looks[i].Accessory ?? ""));
                else _acting.Add(Acquire(SoccerMotionData.HairIds[a.Hair], a.HairColor, emblem));
            }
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
