using System.Collections.Generic;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 3D の試合の、選手交代の場面（T-102）。交代がある回だけ、幕が開いたあと、プレーの前に出す。
    /// 後ろはその回の始まりの絵を暗くしたもの。左にホーム、右にアウェイの列を出し、1 組 1 行で IN と OUT を並べる。
    /// まとめる交代は、前に場面を見せた回からこの回まで。2D の設定では使わない（DrawBroadcastSubstitutions の札のまま）。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        /// <summary>交代の場面を見せるか。試合の長さ（Duration）にも効くので、日を進める頭でだけ変える。</summary>
        public static bool SubstitutionScenes = true;

        // ---- 長さ（秒） ----
        const float SbBaseSeconds = 2.4f;
        const float SbRowSeconds = 0.3f;
        const float SbMaxSeconds = 3.6f;
        const float SbRowDelay = 0.08f;
        const float SbEnterSeconds = 0.25f;
        const float SbLeaveSeconds = 0.2f;

        // ---- 位置（1920×1080） ----
        const float SbDim = 0.55f;
        const float SbSkew = 0.11f; // 札のかたむき（横のずれ ÷ 高さ）
        const float SbColumnWidth = 880f;
        const float SbColumnGap = 32f;
        const float SbHeadTop = 212f;
        const float SbHeadHeight = 73f;
        const float SbRowTop = 300f;
        const float SbRowHeight = 128f;
        const float SbRowGap = 12f;
        const float SbFace = 96f;
        const float SbSlide = 420f;
        const float SbHintY = 1031f;
        static readonly Rect SbTitle = new Rect(630f, 48f, 660f, 92f);
        static readonly Rect SbMinute = new Rect(870f, 146f, 180f, 46f);

        static List<DuelEvent> s_subsFor;
        static List<Substitution> s_subs;

        readonly List<Substitution> _sbHome = new List<Substitution>();
        readonly List<Substitution> _sbAway = new List<Substitution>();
        GUIStyle _sbTitleText;
        GUIStyle _sbClubText;
        GUIStyle _sbNameText;
        GUIStyle _sbMarkText;
        GUIStyle _sbInOutText;
        GUIStyle _sbMinuteText;
        GUIStyle _sbPositionText;
        Font _sbFont;

        // ---- 時間割 ----

        /// <summary>回の長さは Events だけから計算するので、その試合の交代をここに覚えておく。</summary>
        static void RememberSubstitutions(MatchResult result)
        {
            s_subsFor = result.Events;
            s_subs = result.Substitutions;
        }

        /// <summary>この回の前に見せる交代か（前に場面を見せた回から、この回の前まで）。</summary>
        static bool ShownBefore3D(List<DuelEvent> events, int round, Substitution sub)
        {
            return sub != null && sub.Round < round && sub.Round >= Mathf.Max(0, PreviousScene3D(events, round));
        }

        /// <summary>交代の場面の前の、幕が開く間（回の進みの単位）。</summary>
        static float SubstitutionLead3D(List<DuelEvent> events, int round)
        {
            return CurtainFrom3D(events, round) ? TransitionUnits : 0f;
        }

        /// <summary>交代の場面の長さ（回の進みの単位。幕が開く間も入れる）。出さない回は 0。</summary>
        static float SubstitutionWeight3D(List<DuelEvent> events, int round)
        {
            if (!SubstitutionScenes || round <= 0 || s_subs == null || s_subsFor != events || SceneId3D(events, round).Length == 0) return 0f;
            int home = 0;
            int away = 0;
            for (int i = 0; i < s_subs.Count; i++)
            {
                if (!ShownBefore3D(events, round, s_subs[i])) continue;
                if (s_subs[i].Home) home++;
                else away++;
            }

            int rows = Mathf.Max(home, away);
            if (rows == 0) return 0f;
            float seconds = Mathf.Min(SbBaseSeconds + SbRowSeconds * (rows - 1), SbMaxSeconds);
            return SubstitutionLead3D(events, round) + seconds / Unit3DSeconds;
        }

        // ---- 表示 ----

        void EnsureSubstitutionStyles()
        {
            EnsureBroadcast();
            if (_sbTitleText != null && _sbFont == _font) return;
            _sbFont = _font;
            _sbTitleText = new GUIStyle(_bcClub) { fontSize = 54 };
            _sbClubText = new GUIStyle(_bcClub) { fontSize = 36, alignment = TextAnchor.MiddleLeft };
            _sbNameText = new GUIStyle(_bcClub) { fontSize = 38, alignment = TextAnchor.MiddleLeft };
            _sbMarkText = new GUIStyle(_bcClub) { fontSize = 26, alignment = TextAnchor.MiddleLeft };
            _sbInOutText = new GUIStyle(_bcScore) { fontSize = 30, alignment = TextAnchor.MiddleLeft };
            _sbMinuteText = new GUIStyle(_bcScore) { fontSize = 34 };
            _sbPositionText = new GUIStyle(_bcScore) { fontSize = 22 };
        }

        /// <summary>units は回の頭からの進み、weight は SubstitutionWeight3D。</summary>
        void DrawSubstitutionScene(Fixture fixture, MatchResult result, int round, float units, float weight)
        {
            EnsureSubstitutionStyles();
            var events = result.Events;
            float lead = SubstitutionLead3D(events, round);
            float t = (units - lead) * Unit3DSeconds;
            float leave = 1f - Smooth(Mathf.Clamp01((t - ((weight - lead) * Unit3DSeconds - SbLeaveSeconds)) / SbLeaveSeconds));

            float inset = GameRunner.HorizontalEdgeInset;
            float vertical = GameRunner.VerticalEdgeInset;
            GUI.color = new Color(0f, 0f, 0f, SbDim * leave);
            GUI.DrawTexture(new Rect(-inset, -vertical, GameRunner.ReferenceWidth + inset * 2f, GameRunner.ReferenceHeight + vertical * 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _sbHome.Clear();
            _sbAway.Clear();
            var minutes = MinutesOf(fixture, events.Count);
            int minute = -1;
            bool sameMinute = true;
            for (int i = 0; i < result.Substitutions.Count; i++)
            {
                var sub = result.Substitutions[i];
                if (!ShownBefore3D(events, round, sub)) continue;
                (sub.Home ? _sbHome : _sbAway).Add(sub);
                int at = SubstitutionMinute(minutes, sub);
                if (minute >= 0 && at != minute) sameMinute = false;
                minute = at;
            }

            Slanted(SbTitle, BcAlpha(BcNavy, 0.96f * leave));
            Label(SbTitle, "選手交代", _sbTitleText, new Color(1f, 1f, 1f, leave));
            if (sameMinute)
            {
                Slanted(SbMinute, BcAlpha(BcGold, leave));
                Label(SbMinute, MinuteText(minute), _sbMinuteText, BcAlpha(BcNavy, leave));
            }

            float left = (GameRunner.ReferenceWidth - SbColumnWidth) * 0.5f;
            float right = left;
            if (_sbHome.Count > 0 && _sbAway.Count > 0)
            {
                left = (GameRunner.ReferenceWidth - SbColumnGap) * 0.5f - SbColumnWidth;
                right = (GameRunner.ReferenceWidth + SbColumnGap) * 0.5f;
            }

            DrawSubstitutionColumn(left, -1f, result.Home, _sbHome, sameMinute ? null : minutes, t, leave);
            DrawSubstitutionColumn(right, 1f, result.Away, _sbAway, sameMinute ? null : minutes, t, leave);
            DrawSkipHint(SbHintY, leave);
        }

        /// <summary>交代の時刻（分）。sub.Round の回と、その次の回の真ん中。</summary>
        static int SubstitutionMinute(int[] minutes, Substitution sub)
        {
            int last = minutes.Length - 1;
            return (minutes[Mathf.Clamp(sub.Round, 0, last)] + minutes[Mathf.Clamp(sub.Round + 1, 0, last)]) / 2;
        }

        /// <summary>1 クラブ分の列。side は入ってくる側（-1＝左から、1＝右から）。minutes があれば行ごとに分を出す。</summary>
        void DrawSubstitutionColumn(float x, float side, Club club, List<Substitution> subs, int[] minutes, float t, float leave)
        {
            if (subs.Count == 0) return;
            float enter = Smooth(Mathf.Clamp01(t / SbEnterSeconds));
            float alpha = enter * leave;
            var head = new Rect(x + side * SbSlide * (1f - enter), SbHeadTop, SbColumnWidth, SbHeadHeight);
            var kit = BcKit(club);
            Slanted(head, BcAlpha(kit, alpha));
            BcFit(new Rect(head.x + 36f, head.y, head.width - 72f, head.height), club != null ? club.Name ?? "" : "", _sbClubText, BcAlpha(BcTextOn(kit), alpha), 36, 20);

            for (int i = 0; i < subs.Count; i++)
            {
                enter = Smooth(Mathf.Clamp01((t - SbRowDelay * (i + 1)) / SbEnterSeconds));
                alpha = enter * leave;
                if (alpha <= 0.01f) continue;
                var row = new Rect(x + side * SbSlide * (1f - enter), SbRowTop + (SbRowHeight + SbRowGap) * i, SbColumnWidth, SbRowHeight);
                Slanted(row, BcAlpha(BcNavy, 0.92f * alpha));
                DrawSubstitutionSide(new Rect(row.x + 36f, row.y, 404f, row.height), true, subs[i].In, club, alpha);
                DrawSubstitutionSide(new Rect(row.x + 456f, row.y, 396f, row.height), false, subs[i].Out, club, alpha);
                if (minutes == null) continue;
                var tag = new Rect(row.xMax - 126f, row.y + 14f, 92f, 36f);
                Slanted(tag, BcAlpha(BcGold, alpha));
                BcFit(tag, MinuteText(SubstitutionMinute(minutes, subs[i])), _sbMinuteText, BcAlpha(BcNavy, alpha), 28, 20);
            }
        }

        void DrawSubstitutionSide(Rect area, bool isIn, Player player, Club club, float alpha)
        {
            if (player == null) return;
            var face = new Rect(area.x, area.y + (area.height - SbFace) * 0.5f, SbFace, SbFace);
            GUI.color = BcAlpha(BcFace, alpha);
            GUI.DrawTexture(face, Texture2D.whiteTexture);
            GUI.color = Color.white;
            BcDrawFace(face, player, player.PreferredPosition, club, alpha, 0.8f * SbFace / 130f);

            float x = face.xMax + 20f;
            var mark = BcAlpha(isIn ? BcGreen : BcRed, alpha);
            Label(new Rect(x, area.y + 16f, 32f, 34f), isIn ? "▲" : "▼", _sbMarkText, mark);
            Label(new Rect(x + 34f, area.y + 16f, 60f, 34f), isIn ? "IN" : "OUT", _sbInOutText, mark);
            if (isIn)
            {
                var chip = new Rect(x + 78f, area.y + 17f, 68f, 32f);
                BcTex(chip, _bcChip, new Color(1f, 1f, 1f, alpha));
                Label(chip, player.PreferredPosition.ToString(), _sbPositionText, BcAlpha(BcNavy, alpha));
            }

            BcFit(new Rect(x, area.y + 54f, area.xMax - x, 60f), player.Name ?? "", _sbNameText, new Color(1f, 1f, 1f, (isIn ? 1f : 0.65f) * alpha), 38, 20);
        }

        /// <summary>右へかたむいた平行四辺形の札。</summary>
        static void Slanted(Rect rect, Color color)
        {
            var matrix = GUI.matrix;
            var shear = Matrix4x4.identity;
            shear.m01 = -SbSkew;
            shear.m03 = SbSkew * rect.center.y;
            GUI.matrix = matrix * shear;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.matrix = matrix;
        }
    }
}
