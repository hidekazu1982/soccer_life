using SoccerClub.Core;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// ゴールのリプレイ（版 2.03。Figma「4. 試合」の game_broadcast_replay、部品は bc_replay_frame と bc_live_badge の REPLAY）。
    /// ゴールの回は、得点者テロップが終わったあと（GoalRoundWeight から）に BcReplayWeight だけ延ばし、
    /// シュートの直前からゴールまで（回の進み 0.15〜0.62）をゆっくり（約 3 倍の長さ）もう一度見せる。
    /// そのあいだは上下に黒帯（シネマの形）を入れ、カメラをシュートを打つ選手と GK のあいだへ寄せてゴールの場面を大きく映す。
    /// 四隅（黒帯の内側）にゴールドのかぎ、黒帯の右上に REPLAY の札を出し、入りに白く光らせる。
    /// フルオートでは見せない（ReplayEnabled を GameRunner が試合の頭で決める。試合の途中では変えない）。
    /// </summary>
    public sealed partial class MatchScreenView
    {
        /// <summary>リプレイを見せるか。試合の長さ（Duration）にも効くので、日を進める頭でだけ変える。</summary>
        public static bool ReplayEnabled = true;

        /// <summary>リプレイの長さ（回の進みの単位。約 2.8 秒）。</summary>
        const float BcReplayWeight = 1.4f;
        const float BcReplayFrom = 0.15f;
        const float BcReplayTo = 0.62f;
        const float BcReplayFlash = 0.12f;
        static readonly Rect BcReplayBadge = new Rect(1920f - 64f - 128f - 14f, 118f, 128f, 30f);
        /// <summary>シネマの黒帯の高さ（上下それぞれ）。スコアバグと時間タブも隠れる。</summary>
        const float BcReplayBar = 130f;
        /// <summary>寄ったときの倍率と、寄りきるまでの長さ（リプレイの進みの割合）。そのあとも少しずつ寄り続ける。</summary>
        const float BcReplayZoom = 1.6f;
        const float BcReplayZoomDrift = 0.15f;
        const float BcReplayZoomIn = 0.18f;
        const float BcReplayBarIn = 0.08f;

        Texture2D _bcBadgeReplay;
        bool _bcReplay;

        /// <summary>ゴールの回の長さに足すリプレイの分。</summary>
        static float ReplayWeightOf(DuelEvent duel)
        {
            return ReplayEnabled && duel != null && duel.Goal ? BcReplayWeight : 0f;
        }

        /// <summary>今リプレイ中なら true と、選手とボールを描く回の進み（playUnits）を返す。</summary>
        static bool ReplayUnits(DuelEvent duel, float units, out float playUnits, out float local)
        {
            playUnits = units;
            local = 0f;
            float weight = ReplayWeightOf(duel);
            if (weight <= 0f || units < GoalRoundWeight || units > GoalRoundWeight + weight) return false;
            local = (units - GoalRoundWeight) / weight;
            playUnits = Mathf.Lerp(BcReplayFrom, BcReplayTo, Mathf.Clamp01(local / 0.9f));
            return true;
        }

        /// <summary>
        /// カメラを寄せる。シュートを打つ選手（3）と GK（6）のあいだ（GK 寄り 6 割）を、画面の真ん中へ動かしながら拡大する。
        /// 点 p は c + (p − pivot)·z に写る（c は pivot から画面の真ん中へ寄っていく）。
        /// </summary>
        void ApplyReplayCamera(bool attackLeft, float local)
        {
            float e = Smooth(Mathf.Clamp01(local / BcReplayZoomIn));
            float z = 1f + (BcReplayZoom - 1f) * e + BcReplayZoomDrift * local;
            var shooter = SlotOrigin(ShooterSlot, attackLeft) + BodyCenter;
            var keeper = SlotOrigin(GoalkeeperSlot, attackLeft) + BodyCenter;
            var pivot = Vector2.Lerp(shooter, keeper, 0.6f);
            var center = new Vector2(GameRunner.ReferenceWidth * 0.5f, GameRunner.ReferenceHeight * 0.5f + 20f);
            var c = Vector2.Lerp(pivot, center, e);
            var camera = Matrix4x4.Translate(new Vector3(c.x, c.y, 0f))
                         * Matrix4x4.Scale(new Vector3(z, z, 1f))
                         * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
            GUI.matrix = GUI.matrix * camera;
        }

        /// <summary>リプレイの飾り：上下の黒帯、黒帯の内側の四隅のゴールドのかぎ、黒帯の上の REPLAY、入りの白い光。</summary>
        void DrawReplayFrame(float local)
        {
            EnsureBroadcast();
            if (_bcBadgeReplay == null) _bcBadgeReplay = Resources.Load<Texture2D>("Broadcast/bc_badge_replay");
            float inset = GameRunner.HorizontalEdgeInset;
            float vertical = GameRunner.VerticalEdgeInset;
            float bars = Smooth(Mathf.Clamp01(local / BcReplayBarIn)) * (1f - Smooth(Mathf.Clamp01((local - (1f - BcReplayBarIn)) / BcReplayBarIn)));
            float bar = BcReplayBar * bars;
            float width = GameRunner.ReferenceWidth + inset * 2f;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(-inset, -vertical, width, vertical + bar), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(-inset, GameRunner.ReferenceHeight - bar, width, vertical + bar), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float fade = Mathf.Clamp01(local / 0.05f) * (1f - Mathf.Clamp01((local - 0.95f) / 0.05f));
            var gold = BcAlpha(BcGold, fade);
            const float m = 36f;
            const float l = 140f;
            const float t = 10f;
            float r = GameRunner.ReferenceWidth - m;
            float top = bar + 20f;
            float b = GameRunner.ReferenceHeight - bar - 20f;
            GUI.color = gold;
            GUI.DrawTexture(new Rect(m, top, l, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(m, top, t, l), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r - l, top, l, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r - t, top, t, l), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(m, b - t, l, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(m, b - l, t, l), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r - l, b - t, l, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r - t, b - l, t, l), Texture2D.whiteTexture);

            // 入りに画面を白く光らせて、リプレイに切り替わったことを見せる。
            float flash = 1f - Mathf.Clamp01(local / BcReplayFlash);
            if (flash > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.85f * flash);
                GUI.DrawTexture(new Rect(-inset, -vertical, GameRunner.ReferenceWidth + inset * 2f, GameRunner.ReferenceHeight + vertical * 2f), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
            DrawSkipHint(GameRunner.ReferenceHeight + BcReplayBar * 0.5f - bar, bars); // 下の黒帯の中（黒帯と一緒に動く）

            // REPLAY の札は上の黒帯の中（右上）。黒帯が下りるのに合わせて上から出す。
            DrawReplayBadge(new Rect(BcReplayBadge.x, bar - BcReplayBar + (BcReplayBar - BcReplayBadge.height) * 0.5f, BcReplayBadge.width, BcReplayBadge.height));
        }

        /// <summary>右上の LIVE の代わりの REPLAY の札（128×30）。</summary>
        void DrawReplayBadge()
        {
            DrawReplayBadge(BcReplayBadge);
        }

        void DrawReplayBadge(Rect rect)
        {
            if (_bcBadgeReplay == null) _bcBadgeReplay = Resources.Load<Texture2D>("Broadcast/bc_badge_replay");
            BcTex(rect, _bcBadgeReplay, Color.white);
            Label(new Rect(rect.x + 32f, rect.y, 90f, rect.height), "REPLAY", _bcLiveText, Color.white);
        }
    }
}
