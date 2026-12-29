using System.Collections.Generic;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 見た目レビュー（テスト自動プレイ。開発ビルドだけ）用の印。画面を描く側が「まだ古い枠」「文字が入りきらない」を知らせ、
    /// 画像を撮るときに、その 1 コマの分を読む。Enabled でない間は何もしない。
    /// 新しい見た目に作り直した画面は、Old の呼び出しを消す。
    /// </summary>
    public static class UiReview
    {
        const int MaxPerFrame = 40;

        public static bool Enabled;
        static readonly List<string> _old = new List<string>();
        static readonly List<string> _text = new List<string>();

        public static List<string> OldScreens => _old;
        public static List<string> TextProblems => _text;

        /// <summary>毎コマ、描く前に呼ぶ。</summary>
        public static void BeginFrame()
        {
            _old.Clear();
            _text.Clear();
        }

        /// <summary>まだ新しいデザインになっていない画面が、描くたびに呼ぶ。</summary>
        public static void Old(string screen)
        {
            if (!Enabled || _old.Count >= MaxPerFrame || _old.Contains(screen)) return;
            _old.Add(screen);
        }

        /// <summary>1 行の文字を枠に合わせて縮めたあとに呼ぶ。asked は元の大きさ、used は描く大きさ、needed はそのときの幅。</summary>
        public static void Fitted(string text, int asked, int used, float needed, float width)
        {
            if (!Enabled || string.IsNullOrEmpty(text) || _text.Count >= MaxPerFrame) return;
            string note = needed > width + 1f ? "入りきらない" : used <= 16 && used < asked * 0.65f ? "小さくなりすぎ" : null;
            if (note == null) return;
            string line = note + "「" + (text.Length > 24 ? text.Substring(0, 24) + "…" : text) + "」（" + asked + "→" + used + "）";
            if (!_text.Contains(line)) _text.Add(line);
        }
    }
}
