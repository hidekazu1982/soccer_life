using System.Collections.Generic;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 感情の吹き出し（台本の「しるし」）の一覧。日本語名 → 絵の名前。
    /// 増やすときは Resources/Theater/Emotes に emote_〈id〉_L.png と _R.png を入れ、ここに 1 行足す。
    /// _L はしっぽが左下（役の右上に出す）、_R は右下。絵の中身（文字・記号）は左右反転していない。
    /// </summary>
    public static class TheaterEmotes
    {
        const string ResPrefix = "Theater/Emotes/emote_";

        static readonly Dictionary<string, string> Ids = new Dictionary<string, string>
        {
            { "！", "surprise" },
            { "？", "question" },
            { "！？", "what" },
            { "気づき", "notice" },
            { "ひらめき", "idea" },
            { "ハート", "heart" },
            { "星", "star" },
            { "キラキラ", "sparkle" },
            { "音符", "music" },
            { "花", "flower" },
            { "やる気", "fire" },
            { "好調", "up" },
            { "不調", "down" },
            { "沈黙", "silence" },
            { "眠い", "sleepy" },
            { "汗", "sweat" },
            { "涙", "cry" },
            { "ショック", "shock" },
            { "怒り", "angry" },
            { "もやもや", "moyamoya" },
        };

        static readonly HashSet<string> Warned = new HashSet<string>();

        public static bool IsKnown(string name)
        {
            return !string.IsNullOrEmpty(name) && Ids.ContainsKey(name);
        }

        public static IEnumerable<string> Names => Ids.Keys;

        public static Texture2D Load(string name, bool tailLeft)
        {
            if (string.IsNullOrEmpty(name) || !Ids.TryGetValue(name, out string id)) return null;
            string path = ResPrefix + id + (tailLeft ? "_L" : "_R");
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null && Warned.Add(path))
                Debug.LogError("[Theater] Resources/" + path + " がありません");
            return tex;
        }
    }
}
