using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 他会場の途中経過（版 2.04。Figma の bc_ticker）。画面のいちばん下（y 1032、1500×48）に、
    /// 同じ日・同じ大会（リーグかカップ）のほかの試合のスコアを、自クラブの試合の進みに合わせて出す。
    /// その日の試合は日を進める頭（ResolveTodayMatches）でぜんぶ決まっているので、試合の計算は変えない。
    /// 文字が枠に収まらないときは右から左へ流す。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        static readonly Rect BcTicker = new Rect(0f, 1032f, 1500f, 48f);
        const float BcTickerTag = 170f;
        const float BcTickerSpeed = 110f; // 流すときの速さ（1 秒あたり）

        readonly List<Fixture> _tickerFixtures = new List<Fixture>();
        Texture2D _bcTickerTag;
        GUIStyle _bcTickerText;
        GUIStyle _bcTickerLabel;
        Font _bcTickerFont;
        readonly StringBuilder _tickerBuilder = new StringBuilder();

        /// <summary>
        /// 日を進める頭で、その日のほかの試合を渡す（自クラブの試合 own と同じ大会のものだけ残す）。
        /// 自クラブの試合が無い日は空にする。
        /// </summary>
        public void SetTickerFixtures(IReadOnlyList<Fixture> today, Fixture own)
        {
            _tickerFixtures.Clear();
            if (today == null || own == null) return;
            for (int i = 0; i < today.Count; i++)
            {
                var fixture = today[i];
                if (fixture == null || fixture == own || fixture.Result == null) continue;
                if (fixture.IsLeague != own.IsLeague) continue;
                _tickerFixtures.Add(fixture);
            }
        }

        void EnsureTicker()
        {
            if (_bcTickerTag == null) _bcTickerTag = Resources.Load<Texture2D>("Broadcast/bc_ticker_tag_mask");
            if (_bcTickerText != null && _bcTickerFont == _font) return;
            _bcTickerFont = _font;
            var baseStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _bcTickerText = new GUIStyle(baseStyle) { fontSize = 22 };
            _bcTickerLabel = new GUIStyle(baseStyle) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        }

        /// <summary>
        /// round の回（units はその回の進み）までに入ったほかの試合の点で、ティッカーを描く。
        /// 自クラブの試合の最後の回の動きが終わったら、ほかの試合も最後の点にする。
        /// </summary>
        void DrawBroadcastTicker(List<DuelEvent> ownEvents, int round, float units)
        {
            if (_tickerFixtures.Count == 0 || ownEvents == null || ownEvents.Count == 0) return;
            EnsureBroadcast();
            EnsureTicker();
            bool finished = round >= ownEvents.Count - 1 && units >= (Use3D ? PlayWeight3D(ownEvents, round) : PlayWeight(ownEvents[ownEvents.Count - 1]));
            float share = finished ? 1f : (round + (units >= ShotEnd ? 1f : 0f)) / ownEvents.Count;

            _tickerBuilder.Length = 0;
            for (int i = 0; i < _tickerFixtures.Count; i++)
            {
                var fixture = _tickerFixtures[i];
                int home;
                int away;
                TickerScore(fixture.Result, share, out home, out away);
                if (_tickerBuilder.Length > 0) _tickerBuilder.Append("　｜　");
                _tickerBuilder.Append(fixture.Home != null ? fixture.Home.Name : "")
                    .Append(' ').Append(home.ToString(CultureInfo.InvariantCulture))
                    .Append('-').Append(away.ToString(CultureInfo.InvariantCulture))
                    .Append(' ').Append(fixture.Away != null ? fixture.Away.Name : "");
                if (finished && fixture.Result.DecidedByPenalty)
                    _tickerBuilder.Append("（").Append(fixture.Result.PenaltyText(fixture.Home)).Append("）");
            }

            if (finished) _tickerBuilder.Append("　｜　試合終了");
            string text = _tickerBuilder.ToString();

            float inset = GameRunner.HorizontalEdgeInset;
            var bar = new Rect(BcTicker.x - inset, BcTicker.y, BcTicker.width + inset, BcTicker.height);
            GUI.color = new Color(BcNavy.r, BcNavy.g, BcNavy.b, 0.92f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = BcGold;
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width, 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 文字の欄（タグの右から枠の右端まで）。収まらなければ流す。
            var lane = new Rect(BcTicker.x + BcTickerTag + 20f, BcTicker.y, BcTicker.width - BcTickerTag - 40f, BcTicker.height);
            float width = _bcTickerText.CalcSize(new GUIContent(text)).x;
            GUI.BeginGroup(lane);
            if (width <= lane.width)
            {
                Label(new Rect(0f, 0f, width + 4f, lane.height), text, _bcTickerText, Color.white);
            }
            else
            {
                float gap = 160f;
                float loop = width + gap;
                float offset = (UnityEngine.Time.unscaledTime * BcTickerSpeed) % loop;
                Label(new Rect(-offset, 0f, width + 4f, lane.height), text, _bcTickerText, Color.white);
                Label(new Rect(-offset + loop, 0f, width + 4f, lane.height), text, _bcTickerText, Color.white);
            }

            GUI.EndGroup();

            // 左の「他会場」のタグは文字の上に重ねる（流れてきた文字がタグの下へ消える）。
            var tag = new Rect(BcTicker.x - inset, BcTicker.y, BcTickerTag + inset, BcTicker.height);
            if (_bcTickerTag != null)
            {
                BcTex(new Rect(BcTicker.x, BcTicker.y, BcTickerTag, BcTicker.height), _bcTickerTag, BcGold);
                if (inset > 0f)
                {
                    GUI.color = BcGold;
                    GUI.DrawTexture(new Rect(tag.x, tag.y, inset + 1f, tag.height), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
            }
            else
            {
                GUI.color = BcGold;
                GUI.DrawTexture(tag, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            Label(new Rect(BcTicker.x, BcTicker.y, 150f, BcTicker.height), "他会場", _bcTickerLabel, BcNavy);
        }

        /// <summary>ほかの試合の、進み share（0〜1）までの点。回の数が違っても割合で合わせる。</summary>
        static void TickerScore(MatchResult result, float share, out int home, out int away)
        {
            home = 0;
            away = 0;
            if (result == null || result.Events == null) return;
            if (share >= 1f)
            {
                home = result.HomeGoals;
                away = result.AwayGoals;
                return;
            }

            int count = result.Events.Count;
            int upto = Mathf.Clamp(Mathf.FloorToInt(share * count + 0.0001f), 0, count);
            for (int i = 0; i < upto; i++)
            {
                var duel = result.Events[i];
                if (duel == null || !duel.Goal) continue;
                if (duel.AttackClub == result.Home) home++;
                else away++;
            }
        }
    }
}
