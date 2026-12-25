using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// テレビ中継風の表示の 2 段目（版 2.01。Figma「4. 試合」の game_broadcast_duel / _halftime / _fulltime、
    /// 部品は bc_duel_panel と bc_board_full）。
    /// ・勝負テロップ：その回を決めた勝負（最後の 1 手）の攻め手と守り手を、右上（ロゴの下）に「名前・動き VS 名前・守り」で出す。
    ///   決着がついたら負けた側を暗くする。
    /// ・ハーフタイム／試合終了のボード：前半の最後の回と、試合の最後の回の終わりに、画面を暗くして
    ///   スコア・得点者・シュート・勝負に勝った回数・交代を出す。そのぶん、その回を BcBoardWeight だけ長くする。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        // ---- ボード（回の進みの単位） ----
        /// <summary>ハーフタイムと試合終了のボードを見せる長さ。回の長さに足す（約 3 秒）。</summary>
        const float BcBoardWeight = 1.5f;
        const float BcBoardIn = 0.18f;
        const float BcBoardLogoDelay = 0.08f;
        const float BcBoardLogoIn = 0.16f;
        // 版 2.07：クラブ名が長いと小さくなりすぎたので、ボードを 1200 → 1440 に広げた（Figma の bc_board_full も同じ）。
        static readonly Vector2 BcBoardOrigin = new Vector2(240f, 220f); // Figma の bc_board_full の左上（ロゴの上端）
        const float BcBoardWidth = 1440f;
        static readonly Color BcBoardGold = new Color(212f / 255f, 168f / 255f, 74f / 255f, 1f);
        static readonly Color BcBoardStatsBack = new Color(27f / 255f, 43f / 255f, 68f / 255f, 1f);

        // ---- 勝負テロップ ----
        const float BcDuelIn = 0.08f;
        const float BcDuelOut = 0.10f;
        const float BcDuelEndMiss = 0.82f;
        // 版 2.01：選手にかぶらないよう、右上のロゴと LIVE の下（右端から 64）に出す。交代・得点者のテロップは左上なので重ならない。
        static readonly Rect BcDuel = new Rect(1920f - 64f - 800f, 176f, 800f, 140f);

        Texture2D _bcBoard;
        Texture2D _bcBoardBox;
        Texture2D _bcBoardColor;
        Texture2D _bcLogoHalf;
        Texture2D _bcLogoFull;
        Texture2D _bcDuelBase;
        Texture2D _bcDuelTag;
        Texture2D _bcDuelVs;
        bool _bcBoardLoaded;
        Font _bcBoardStyleFont;
        GUIStyle _bcBoardName;
        GUIStyle _bcBoardScore;
        GUIStyle _bcBoardScorer;
        GUIStyle _bcBoardStat;
        GUIStyle _bcBoardLabel;
        GUIStyle _bcBoardPk;
        GUIStyle _bcDuelName;
        GUIStyle _bcDuelTagText;

        void EnsureBoard()
        {
            EnsureBroadcast();
            if (!_bcBoardLoaded)
            {
                _bcBoardLoaded = true;
                _bcBoard = Resources.Load<Texture2D>("Broadcast/bc_board_wide");
                _bcBoardBox = Resources.Load<Texture2D>("Broadcast/bc_board_scorebox");
                _bcBoardColor = Resources.Load<Texture2D>("Broadcast/bc_board_color");
                _bcLogoHalf = Resources.Load<Texture2D>("Broadcast/bc_logo_halftime");
                _bcLogoFull = Resources.Load<Texture2D>("Broadcast/bc_logo_fulltime");
                _bcDuelBase = Resources.Load<Texture2D>("Broadcast/bc_duel_base");
                _bcDuelTag = Resources.Load<Texture2D>("Broadcast/bc_duel_tag");
                _bcDuelVs = Resources.Load<Texture2D>("Broadcast/bc_duel_vs");
            }

            if (_bcBoardName != null && _bcBoardStyleFont == _font) return;
            _bcBoardStyleFont = _font;
            var num = _bcNumFont != null ? _bcNumFont : _font;
            var baseStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _bcBoardName = new GUIStyle(baseStyle) { fontSize = 34 };
            _bcBoardScore = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 72 };
            _bcBoardScorer = new GUIStyle(baseStyle) { fontSize = 26 };
            _bcBoardStat = new GUIStyle(baseStyle) { font = num, fontStyle = FontStyle.Normal, fontSize = 34 };
            _bcBoardLabel = new GUIStyle(baseStyle) { fontSize = 22 };
            _bcBoardPk = new GUIStyle(baseStyle) { fontSize = 30 };
            _bcDuelName = new GUIStyle(baseStyle) { fontSize = 30 };
            _bcDuelTagText = new GUIStyle(baseStyle) { fontSize = 18 };
        }

        // =========================================================== 回の長さ

        /// <summary>前半の最後の回の番号（FirstHalf と同じ分け方）。</summary>
        static int HalfEndRound(int count) => (count + 1) / 2 - 1;

        /// <summary>この回の終わりにハーフタイムか試合終了のボードを出すか。</summary>
        static bool HasBoard(int count, int round)
        {
            if (count < 2) return false;
            return round == HalfEndRound(count) || round == count - 1;
        }

        /// <summary>ボールが動いている部分の長さ（ゴールの回は速報と得点者テロップの分を含む）。</summary>
        static float PlayWeight(DuelEvent duel)
        {
            // 版 2.03：ゴールの回はリプレイの分も含める（ボードはリプレイのあとに出す）。
            return duel != null && duel.Goal ? GoalRoundWeight + ReplayWeightOf(duel) : 1f;
        }

        /// <summary>回の長さ（回の進みの単位）。動き＋ボード＋トランジションのタメ。</summary>
        static float RoundWeight(List<DuelEvent> events, int round)
        {
            if (events == null || round < 0 || round >= events.Count) return 1f + TransitionHold;
            if (Use3D) return RoundWeight3D(events, round);
            float weight = PlayWeight(events[round]) + TransitionHold;
            if (HasBoard(events.Count, round)) weight += BcBoardWeight;
            return weight;
        }

        // =========================================================== ハーフタイム・試合終了のボード

        void DrawBroadcastBoard(Fixture fixture, MatchResult result, List<DuelEvent> events, int round, float units)
        {
            if (result == null || events == null || !HasBoard(events.Count, round)) return;
            float t = units - (Use3D ? PlayWeight3D(events, round) : PlayWeight(events[round]));
            if (t < 0f) return;
            EnsureBoard();
            bool full = round == events.Count - 1;
            float enter = Smooth(Mathf.Clamp01(t / BcBoardIn));
            float alpha = enter;

            // 画面を暗くする（スコアバグなども含めて）。
            float inset = GameRunner.HorizontalEdgeInset;
            float vertical = GameRunner.VerticalEdgeInset;
            GUI.color = new Color(0f, 0f, 0f, 0.5f * alpha);
            GUI.DrawTexture(new Rect(-inset, -vertical, GameRunner.ReferenceWidth + inset * 2f, GameRunner.ReferenceHeight + vertical * 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var o = new Vector2(BcBoardOrigin.x, BcBoardOrigin.y + 60f * (1f - enter));
            BcTex(new Rect(o.x, o.y + 40f, BcBoardWidth, 640f), _bcBoard, new Color(1f, 1f, 1f, alpha));

            // 1440 のボード：真ん中 720 にスコア、その左右にクラブ名（幅 450）、両端にクラブの色の帯。
            var home = result.Home;
            var away = result.Away;
            BcTex(new Rect(o.x + 70f, o.y + 150f, 26f, 96f), _bcBoardColor, BcAlpha(BcKit(home), alpha));
            BcTex(new Rect(o.x + BcBoardWidth - 96f, o.y + 150f, 26f, 96f), _bcBoardColor, BcAlpha(BcKit(away), alpha));
            _bcBoardName.alignment = TextAnchor.MiddleRight;
            BcFit(new Rect(o.x + 110f, o.y + 150f, 450f, 96f), home != null ? home.Name ?? "" : "", _bcBoardName, new Color(1f, 1f, 1f, alpha), 34, 22);
            _bcBoardName.alignment = TextAnchor.MiddleLeft;
            BcFit(new Rect(o.x + 880f, o.y + 150f, 450f, 96f), away != null ? away.Name ?? "" : "", _bcBoardName, new Color(1f, 1f, 1f, alpha), 34, 22);
            _bcBoardName.alignment = TextAnchor.MiddleCenter;

            int homeGoals = GoalsBefore(result, round + 1);
            int awayGoals = GoalsBefore(result, round + 1, false);
            BcTex(new Rect(o.x + 590f, o.y + 150f, 110f, 96f), _bcBoardBox, new Color(1f, 1f, 1f, alpha));
            BcTex(new Rect(o.x + 740f, o.y + 150f, 110f, 96f), _bcBoardBox, new Color(1f, 1f, 1f, alpha));
            Label(new Rect(o.x + 596f, o.y + 150f, 100f, 96f), homeGoals.ToString(CultureInfo.InvariantCulture), _bcBoardScore, BcAlpha(BcNavy, alpha));
            Label(new Rect(o.x + 746f, o.y + 150f, 100f, 96f), awayGoals.ToString(CultureInfo.InvariantCulture), _bcBoardScore, BcAlpha(BcNavy, alpha));

            GUI.color = BcAlpha(BcBoardGold, alpha);
            GUI.DrawTexture(new Rect(o.x + 100f, o.y + 270f, BcBoardWidth - 200f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var minutes = MinutesOf(fixture, events.Count);
            DrawBoardScorers(new Rect(o.x + 110f, o.y + 290f, 570f, 44f), ScorerEntries(result, events, round, minutes, true), true, alpha);
            DrawBoardScorers(new Rect(o.x + 760f, o.y + 290f, 570f, 44f), ScorerEntries(result, events, round, minutes, false), false, alpha);

            GUI.color = BcAlpha(BcBoardStatsBack, alpha);
            GUI.DrawTexture(new Rect(o.x + 100f, o.y + 410f, BcBoardWidth - 200f, 170f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            DrawBoardStat(o, 420f, "シュート", Shots(events, round, home), Shots(events, round, away), alpha);
            DrawBoardStat(o, 472f, "勝負に勝った回数", DuelsWon(events, round, home), DuelsWon(events, round, away), alpha);
            DrawBoardStat(o, 524f, "交代", SubstitutionsUpTo(result, round, true), SubstitutionsUpTo(result, round, false), alpha);

            if (full && result.DecidedByPenalty)
                Label(new Rect(o.x + 100f, o.y + 596f, BcBoardWidth - 200f, 56f), "このあと PK戦", _bcBoardPk, BcAlpha(BcGold, alpha));

            // HALF TIME / FULL TIME のロゴは少し遅れて弾ませる。
            var logo = full ? _bcLogoFull : _bcLogoHalf;
            float logoIn = Mathf.Clamp01((t - BcBoardLogoDelay) / BcBoardLogoIn);
            if (logo != null && logoIn > 0f)
            {
                float scale = 1f + 0.4f * (1f - Smooth(logoIn));
                float w = logo.width * 0.5f * scale;
                float h = logo.height * 0.5f * scale;
                BcTex(new Rect(960f - w * 0.5f, o.y + 64f - h * 0.5f, w, h), logo, new Color(1f, 1f, 1f, Smooth(logoIn) * alpha));
            }
        }

        void DrawBoardStat(Vector2 o, float y, string label, int home, int away, float alpha)
        {
            Label(new Rect(o.x + 180f, o.y + y, 200f, 48f), home.ToString(CultureInfo.InvariantCulture), _bcBoardStat, new Color(1f, 1f, 1f, alpha));
            Label(new Rect(o.x + 460f, o.y + y, 520f, 48f), label, _bcBoardLabel, BcAlpha(BcGold, alpha));
            Label(new Rect(o.x + 1060f, o.y + y, 200f, 48f), away.ToString(CultureInfo.InvariantCulture), _bcBoardStat, new Color(1f, 1f, 1f, alpha));
        }

        /// <summary>「12'  あおい」の並び（round の回まで、home 側か away 側）。</summary>
        static List<string> ScorerEntries(MatchResult result, List<DuelEvent> events, int round, int[] minutes, bool home)
        {
            var list = new List<string>();
            for (int i = 0; i <= round && i < events.Count; i++)
            {
                var duel = events[i];
                if (duel == null || !duel.Goal) continue;
                if ((duel.AttackClub == result.Home) != home) continue;
                var shooter = ShooterOf(duel);
                list.Add(MinuteText(minutes[Mathf.Clamp(i, 0, minutes.Length - 1)]) + "  " + (shooter != null ? shooter.Name ?? "" : ""));
            }

            return list;
        }

        /// <summary>得点者を 2 行までに収める（3 点以上は 1 行に並べる）。ホームは右寄せ、アウェーは左寄せで、行の頭にボール。</summary>
        void DrawBoardScorers(Rect first, List<string> entries, bool home, float alpha)
        {
            if (entries.Count == 0) return;
            int perLine = Mathf.Max(1, (entries.Count + 1) / 2);
            int lines = (entries.Count + perLine - 1) / perLine;
            for (int line = 0; line < lines; line++)
            {
                var parts = new List<string>();
                for (int i = line * perLine; i < entries.Count && i < (line + 1) * perLine; i++)
                    parts.Add(entries[i]);
                string text = string.Join("　", parts.ToArray());
                var rect = new Rect(first.x + 34f, first.y + line * 48f, first.width - 34f, first.height);
                _bcBoardScorer.fontSize = 26;
                while (_bcBoardScorer.fontSize > 16 && _bcBoardScorer.CalcSize(new GUIContent(text)).x > rect.width)
                    _bcBoardScorer.fontSize--;
                float width = _bcBoardScorer.CalcSize(new GUIContent(text)).x;
                float x = home ? rect.xMax - width : rect.x;
                Label(new Rect(x, rect.y, width, rect.height), text, _bcBoardScorer, new Color(1f, 1f, 1f, alpha));
                var ball = _ball != null ? _ball : _ballFallback;
                if (ball != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(new Rect(x - 32f, rect.y + rect.height * 0.5f - 13f, 26f, 26f), ball, ScaleMode.ScaleToFit, true);
                    GUI.color = Color.white;
                }

                _bcBoardScorer.fontSize = 26;
            }
        }

        /// <summary>シュート：フィールドの守備者を全員抜いて GK との勝負まで行った回数。</summary>
        static int Shots(List<DuelEvent> events, int round, Club club)
        {
            int count = 0;
            for (int i = 0; i <= round && i < events.Count; i++)
                if (events[i] != null && events[i].Breakthrough && events[i].AttackClub == club) count++;
            return count;
        }

        /// <summary>勝負に勝った回数：攻撃側も守備側も、相手を脱落させた勝負を数える。</summary>
        static int DuelsWon(List<DuelEvent> events, int round, Club club)
        {
            int count = 0;
            for (int i = 0; i <= round && i < events.Count; i++)
            {
                var duel = events[i];
                int steps = StepCount(duel);
                for (int s = 0; s < steps; s++)
                {
                    var winner = duel.StepAttackerLost[s] ? duel.DefenseClub : duel.AttackClub;
                    if (winner == club) count++;
                }
            }

            return count;
        }

        /// <summary>交代：round の回のあとまで（ハーフタイムの交代を含む）。</summary>
        static int SubstitutionsUpTo(MatchResult result, int round, bool home)
        {
            if (result.Substitutions == null) return 0;
            int count = 0;
            for (int i = 0; i < result.Substitutions.Count; i++)
            {
                var sub = result.Substitutions[i];
                if (sub != null && sub.Home == home && sub.Round <= round) count++;
            }

            return count;
        }

        // =========================================================== 勝負テロップ

        /// <summary>
        /// その回を決めた勝負（最後の 1 手）を、右上（ロゴの下）に出す。攻め手の最後の動き（シュート・パス・ドリブル）と、
        /// 相手の守り手（GK ならキーパー）。決着がついたら負けた側を暗くする。ゴールの回は速報の帯が来る前に引っ込める。
        /// </summary>
        void DrawBroadcastDuel(MatchResult result, DuelEvent duel, int round, float units)
        {
            int steps = StepCount(duel);
            if (steps <= 0 || duel.StepHolder == null || duel.StepHolder.Length < steps) return;
            float start = BuildUpEnd - DribbleLead;
            float end = duel.Goal ? ShotEnd : BcDuelEndMiss;
            if (units < start || units > end + BcDuelOut) return;
            int last = steps - 1;
            var attackers = duel.Attackers ?? new Player[0];
            // 画面のフィギュアは 3 人までだが、テロップは本当の持ち主を出す。
            int holder = duel.StepHolder[last];
            var attacker = holder >= 0 && holder < attackers.Length ? attackers[holder] : duel.Attacker;
            var attackerPosition = duel.AttackerSlots != null && holder < duel.AttackerSlots.Length
                ? duel.AttackerSlots[holder]
                : attacker != null ? attacker.PreferredPosition : Position.CF;
            int defenderIndex = DefenderAt(duel, last);
            var line = duel.DefenseLine ?? new Player[0];
            var defender = defenderIndex >= 0 && defenderIndex < line.Length ? line[defenderIndex] : duel.Goalkeeper;
            var defenderPosition = duel.DefenseSlots != null && defenderIndex >= 0 && defenderIndex < duel.DefenseSlots.Length
                ? duel.DefenseSlots[defenderIndex]
                : defender != null ? defender.PreferredPosition : Position.GK;
            bool keeper = defender != null && (defender == duel.Goalkeeper || defenderIndex == line.Length - 1);
            if (attacker == null || defender == null) return;

            EnsureBoard();
            float enter = Smooth(Mathf.Clamp01((units - start) / BcDuelIn));
            float leave = Smooth(Mathf.Clamp01((units - end) / BcDuelOut));
            float alpha = enter * (1f - leave);
            if (alpha <= 0.01f) return;
            var panel = new Rect(BcDuel.x, BcDuel.y - 40f * (1f - enter) - 40f * leave, BcDuel.width, BcDuel.height);
            BcTex(panel, _bcDuelBase, new Color(1f, 1f, 1f, alpha));

            // 決着（最後の 1 手の終わり）がついたら、負けた側を暗くする。
            bool decided = units >= ShotEnd;
            bool attackWon = !duel.StepAttackerLost[last];
            float attackAlpha = alpha * (decided && !attackWon ? 0.4f : 1f);
            float defenseAlpha = alpha * (decided && attackWon ? 0.4f : 1f);

            bool shot = duel.Breakthrough;
            bool pass = !shot && duel.StepPass != null && last < duel.StepPass.Length && duel.StepPass[last];
            DrawDuelSide(panel, true, duel.AttackClub, attacker, attackerPosition, shot ? "シュート" : pass ? "パス" : "ドリブル", attackAlpha);
            DrawDuelSide(panel, false, duel.DefenseClub, defender, defenderPosition, keeper ? "キーパー" : "ディフェンス", defenseAlpha);
            BcTex(new Rect(panel.x + 368f, panel.y + 38f, 64f, 64f), _bcDuelVs, new Color(1f, 1f, 1f, alpha));
        }

        void DrawDuelSide(Rect panel, bool attack, Club club, Player player, Position position, string action, float alpha)
        {
            var face = new Rect(panel.x + (attack ? 40f : 660f), panel.y + 20f, 100f, 100f);
            GUI.color = BcAlpha(BcGold, alpha);
            GUI.DrawTexture(face, Texture2D.whiteTexture);
            GUI.color = BcAlpha(BcFace, alpha);
            GUI.DrawTexture(new Rect(face.x + 4f, face.y + 4f, face.width - 8f, face.height - 8f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            BcDrawFace(new Rect(face.x + 4f, face.y + 4f, face.width - 8f, face.height - 8f), player, position, club, alpha, 0.8f * 92f / 130f);

            _bcDuelName.alignment = attack ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            BcFit(new Rect(panel.x + (attack ? 150f : 460f), panel.y + 24f, 200f, 46f), player.Name ?? "", _bcDuelName, new Color(1f, 1f, 1f, alpha), 30, 18);
            _bcDuelName.alignment = TextAnchor.MiddleCenter;

            var tag = new Rect(panel.x + (attack ? 150f : 520f), panel.y + 78f, 140f, 36f);
            var kit = BcKit(club);
            BcTex(tag, _bcDuelTag, BcAlpha(kit, alpha));
            BcFit(new Rect(tag.x, tag.y, 136f, tag.height), action, _bcDuelTagText, BcAlpha(BcTextOn(kit), alpha), 18, 12);
        }

        /// <summary>明るい色の上は紺、暗い色の上は白の文字にする。</summary>
        static Color BcTextOn(Color back)
        {
            float luminance = back.r * 0.299f + back.g * 0.587f + back.b * 0.114f;
            return luminance > 0.62f ? BcNavy : Color.white;
        }

        /// <summary>step の勝負の守り手（DefenseLine の番号）。守り手が抜かれた勝負ならその人、攻め手が負けた勝負ならまだ抜かれていない最初の守り手。</summary>
        static int DefenderAt(DuelEvent duel, int step)
        {
            if (duel.StepIndex == null || step < 0 || step >= duel.StepIndex.Length) return -1;
            if (!duel.StepAttackerLost[step]) return duel.StepIndex[step];
            var line = duel.DefenseLine ?? new Player[0];
            for (int candidate = 0; candidate < line.Length; candidate++)
            {
                bool lost = false;
                for (int s = 0; s < step; s++)
                {
                    if (!duel.StepAttackerLost[s] && duel.StepIndex[s] == candidate)
                    {
                        lost = true;
                        break;
                    }
                }

                if (!lost) return candidate;
            }

            return line.Length - 1;
        }

    }
}
