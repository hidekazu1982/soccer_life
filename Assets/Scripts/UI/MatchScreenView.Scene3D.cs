using System.Collections.Generic;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 試合を 3D の場面で見せる部分。試合の計算・スコア・テロップ・ボードは 2D のときと同じ物を使い、
    /// ピッチと選手とボールの絵だけを 3D に替える。
    /// ・シュートまで行った回は必ず見せる。途中で奪われた回は 6 割を出さない（5 回なら 3 回。回の長さが 0 になる）。
    /// ・時間の単位は 2D と同じ「回の進み」。3D では 1 ＝ Unit3DSeconds 秒で、曜日によらない。
    /// ・テロップの時間割は 2D の「決着 ＝ ShotEnd」に合わせてあるので、場面の中の決着の時刻が ShotEnd に来るようにずらして渡す。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        public const string View3DPrefKey = "match_view_3d";

        /// <summary>この試合を 3D で見せるか。試合の長さに効くので、日を進める頭でだけ決める。</summary>
        public static bool Use3D;

        const float Unit3DSeconds = 3f;
        const float Shortest3D = 0.8f;         // 場面のいちばん短い長さ（約 2.4 秒）
        const float Goal3DTail = 1.6f;         // ゴールが決まってから、回の動きが終わるまで
        const float Goal3DTelopDelay = 0.17f;  // ネットが揺れるのを見せてから GOAL!! を出す（約 0.5 秒）
        const float Replay3DBefore = 1.1f;     // リプレイで見せる範囲（秒。決着の前とあと）
        const float Replay3DAfter = 0.45f;

        static List<DuelEvent> s_planFor;
        static string[] s_plan;

        /// <summary>設定（初めは 3D）と、3D の用意があるか。</summary>
        public static bool Wants3D()
        {
            return Main3DHook.MatchScene != null && PlayerPrefs.GetInt(View3DPrefKey, 1) != 0;
        }

        /// <summary>試合前の画面から毎コマ呼び、ピッチと選手を少しずつ用意する。</summary>
        public static void Prepare3D(Fixture fixture)
        {
            if (fixture == null || fixture.Home == null || fixture.Away == null || !Wants3D()) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Main3DHook.MatchScene.Prepare(fixture.Home, fixture.Away);
        }

        // ---- 時間割 ----

        static string SceneId3D(List<DuelEvent> events, int round)
        {
            if (s_plan == null || s_planFor != events || s_plan.Length != events.Count)
            {
                s_plan = Main3DHook.MatchScene != null ? Main3DHook.MatchScene.Plan(events) : new string[events.Count];
                s_planFor = events;
            }

            return s_plan[round] ?? "";
        }

        static float EventUnits3D(string id)
        {
            return Main3DHook.MatchScene.EventSeconds(id) / Unit3DSeconds;
        }

        /// <summary>場面が動いている長さ（リプレイを除く）。</summary>
        static float SceneWeight3D(List<DuelEvent> events, int round)
        {
            string id = SceneId3D(events, round);
            if (id.Length == 0) return 0f;
            if (events[round].Goal) return EventUnits3D(id) + Goal3DTail;
            float weight = Main3DHook.MatchScene.SceneSeconds(id) / Unit3DSeconds;
            // 奪われる場面はとても短いので、テロップを読めるだけの長さは取る。
            return Mathf.Max(weight, Shortest3D);
        }

        static float PlayWeight3D(List<DuelEvent> events, int round)
        {
            float weight = SceneWeight3D(events, round);
            return weight > 0f ? weight + ReplayWeightOf(events[round]) : 0f;
        }

        /// <summary>回の長さ。交代の場面 → プレー（とリプレイ）→ ボード → 幕のタメ。</summary>
        static float RoundWeight3D(List<DuelEvent> events, int round)
        {
            float weight = SubstitutionWeight3D(events, round) + PlayWeight3D(events, round);
            bool board = HasBoard(events.Count, round);
            if (weight <= 0f && !board) return 0f;
            if (board) weight += BcBoardWeight;
            // 次が「ボードだけの回」のときは、幕を挟まずにそのままボードを出す。
            if (CurtainTo3D(events, round) >= 0 || round == events.Count - 1) weight += TransitionHold;
            return weight;
        }

        /// <summary>この回の終わりの幕に出す回（次に場面を見せる回）。幕を出さないなら -1。</summary>
        static int CurtainTo3D(List<DuelEvent> events, int round)
        {
            for (int i = round + 1; i < events.Count; i++)
            {
                if (SceneId3D(events, i).Length > 0) return i;
                if (HasBoard(events.Count, i)) return -1;
            }

            return -1;
        }

        /// <summary>この回が幕から始まるか（前に何かを見せていて、この回に場面がある）。</summary>
        static bool CurtainFrom3D(List<DuelEvent> events, int round)
        {
            if (SceneId3D(events, round).Length == 0) return false;
            for (int i = round - 1; i >= 0; i--)
                if (SceneId3D(events, i).Length > 0 || HasBoard(events.Count, i)) return true;
            return false;
        }

        /// <summary>前に場面を見せた回。無ければ -1。</summary>
        static int PreviousScene3D(List<DuelEvent> events, int round)
        {
            for (int i = round - 1; i >= 0; i--)
                if (SceneId3D(events, i).Length > 0) return i;
            return -1;
        }

        static int NextScene3D(List<DuelEvent> events, int round)
        {
            for (int i = round + 1; i < events.Count; i++)
                if (SceneId3D(events, i).Length > 0) return i;
            return -1;
        }

        static float Scene3DDuration(MatchResult result)
        {
            RememberSubstitutions(result);
            float weight = PenaltyWeight(result);
            for (int i = 0; i < result.Events.Count; i++) weight += RoundWeight3D(result.Events, i);
            return Unit3DSeconds * weight;
        }

        // ---- 表示 ----

        /// <summary>roundUnits は回の頭からの進み。交代の場面の分を引いた units を、プレー・リプレイ・ボードの計算に使う。</summary>
        void DrawScene3D(Fixture fixture, MatchResult result, List<DuelEvent> events, int round, float roundUnits, float progress)
        {
            var scene = Main3DHook.MatchScene;
            string id = SceneId3D(events, round);
            bool boardOnly = id.Length == 0;
            var duel = events[round];
            bool attackLeft = duel.AttackClub == fixture.Home;

            float substitution = SubstitutionWeight3D(events, round);
            if (roundUnits < substitution)
            {
                // プレーが始まる前の絵のまま止めて、交代を見せる
                _bcReplay = false;
                DrawPicture3D(scene.Render(result, round, id, 0f, false), attackLeft);
                DrawSubstitutionScene(fixture, result, round, roundUnits, substitution);
                DrawBroadcastTransition(events, round, roundUnits, progress);
                return;
            }

            float units = roundUnits - substitution;

            // どの回の場面の、何秒目を映すか
            int shown = round;
            float seconds;
            float eventUnits = 0f;
            float replayLocal = 0f;
            _bcReplay = false;
            if (boardOnly)
            {
                shown = PreviousScene3D(events, round);
                seconds = 999f;
                if (shown < 0)
                {
                    shown = NextScene3D(events, round);
                    seconds = 0f;
                }
            }
            else
            {
                eventUnits = EventUnits3D(id);
                float play = SceneWeight3D(events, round);
                float length = scene.SceneSeconds(id);
                float at = scene.EventSeconds(id);
                float t = units * Unit3DSeconds;
                float replay = ReplayWeightOf(duel);
                if (duel.Goal)
                    // 決まったあとは、テロップが終わるまでもつように喜びの場面を少しゆっくり見せる。
                    seconds = t <= at ? t : at + (t - at) * (length - at) / Mathf.Max(0.01f, play * Unit3DSeconds - at);
                else
                    seconds = t * length / Mathf.Max(0.01f, play * Unit3DSeconds);
                if (replay > 0f && units >= play && units <= play + replay)
                {
                    _bcReplay = true;
                    replayLocal = (units - play) / replay;
                    seconds = Mathf.Lerp(at - Replay3DBefore, at + Replay3DAfter, Mathf.Clamp01(replayLocal / 0.9f));
                }

                // 短い場面をのばしたときは、決着の時刻も同じだけのびる
                if (!duel.Goal) eventUnits *= play * Unit3DSeconds / Mathf.Max(0.01f, length);
            }

            DrawPicture3D(shown >= 0 ? scene.Render(result, shown, SceneId3D(events, shown), seconds, _bcReplay) : null, attackLeft);
            float flash = 0f;
            bool front = !boardOnly && !_bcReplay && scene.FrontShot(id, seconds, out flash);
            if (flash > 0f) DrawWhite3D(flash);

            // 2D の時間割に直した進み（決着 ＝ ShotEnd）。場面の無い回では使わない。
            float telop = units - eventUnits + ShotEnd;
            int homeGoals = GoalsBefore(result, round);
            int awayGoals = GoalsBefore(result, round, false);
            bool scored = !boardOnly && duel.Goal && progress > 0f && telop >= ShotEnd;
            if (scored)
            {
                if (attackLeft) homeGoals++;
                else awayGoals++;
            }

            if (progress >= 1f && result.DecidedByPenalty)
            {
                homeGoals = result.HomeGoals;
                awayGoals = result.AwayGoals;
            }

            float pop = scored ? Mathf.Clamp01((telop - ShotEnd) / ScorePopLength) : 1f;
            bool popping = scored && pop < 1f;
            if (!_bcReplay)
            {
                DrawHeader(fixture, homeGoals, awayGoals, popping && attackLeft, popping && !attackLeft, pop);
                DrawBroadcastClock(fixture, events, round);
                DrawBroadcastTicker(events, round, units);
                if (!boardOnly)
                {
                    // 正面から映している間は、打つ人の顔に重なる勝負の札を出さない
                    if (!front) DrawBroadcastDuel(result, duel, round, telop);
                    DrawBroadcastGoal(fixture, result, round, duel, telop - Goal3DTelopDelay);
                    DrawBroadcastStop(duel, telop);
                }
            }
            else
            {
                DrawReplayFrame(replayLocal);
            }

            DrawBroadcastBoard(fixture, result, events, round, units);
            DrawBroadcastTransition(events, round, roundUnits, progress);
        }

        void DrawPicture3D(Texture picture, bool attackLeft)
        {
            GUI.color = Color.white;
            if (picture != null) GUI.DrawTexture(Canvas3D(), picture, ScaleMode.ScaleAndCrop, false);
            else DrawField(attackLeft);
        }

        /// <summary>選手のいないピッチ。3D の設定なら 3D のピッチと観客席、2D の設定か用意できないときは今までの絵。</summary>
        void DrawEmptyPitch(Fixture fixture)
        {
            DrawPicture3D(Wants3D() ? Main3DHook.MatchScene.RenderPitch(fixture.Home, fixture.Away) : null, true);
        }

        static void DrawWhite3D(float alpha)
        {
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(Canvas3D(), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static Rect Canvas3D()
        {
            float x = GameRunner.HorizontalEdgeInset;
            float y = GameRunner.VerticalEdgeInset;
            return new Rect(-x, -y, GameRunner.ReferenceWidth + x * 2f, GameRunner.ReferenceHeight + y * 2f);
        }
    }
}
