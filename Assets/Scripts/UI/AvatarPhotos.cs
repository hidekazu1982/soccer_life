using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 3D のキャラを撮る写真屋。3D 側（SoccerLife.Adv.AdvPortraitStudio）が起動時に AvatarPhotos.Studio へ登録する。
    /// 髪型・髪の色・装飾は名前から決まるので、試合や劇の 3D と同じ見た目になる。
    /// </summary>
    public interface IPortraitStudio
    {
        /// <summary>立ち絵。枠は 2D の立ち絵（AvatarLibrary.SheetWidth×SheetHeight）と同じ比率で、足元は下、頭は上に入る。使い終わったら Destroy する。</summary>
        Texture2D Stand(string name, bool male, int emblemIndex, int pixelHeight, bool mouthOpen);

        /// <summary>頭から肩までの正方形の絵。swapColors＝シャツとパンツの色を入れ替える。使い終わったら Destroy する。</summary>
        Texture2D Bust(string name, bool male, int emblemIndex, bool swapColors, int size);
    }

    /// <summary>選手の顔と立ち絵を、3D のキャラの写真で出す。設定が 2D のときや、用意が無いときは使わない（今までの 2D の絵のまま）。</summary>
    public static class AvatarPhotos
    {
        /// <summary>メイン画面を 3D で見せるか（表示の設定）。初めは 3D。</summary>
        public const string MainView3DPrefKey = "main_view_3d";

        const int BustSize = 256;
        const int BustCacheMax = 80;    // 256×256 の絵 80 枚で約 20MB
        const int BustsPerFrame = 2;    // 1 コマに撮る数。一覧を開いた瞬間に止まらないようにする

        public static IPortraitStudio Studio;

        static readonly Dictionary<string, Texture2D> Busts = new Dictionary<string, Texture2D>();
        static readonly List<string> BustOrder = new List<string>(); // 前ほど、使っていない時間が長い
        static int _bustFrame = -1;
        static int _bustCount;

        public static bool WantsMain3D()
        {
            return PlayerPrefs.GetInt(MainView3DPrefKey, 1) != 0;
        }

        /// <summary>クラブハウス・会話などで写真を使うか。</summary>
        public static bool Enabled { get { return Studio != null && WantsMain3D(); } }

        /// <summary>試合の中継・テロップ・試合後の画面で写真を使うか（試合画面の設定に合わせる）。</summary>
        public static bool EnabledInMatch { get { return Studio != null && MatchScreenView.Wants3D(); } }

        /// <summary>立ち絵。talkFace なら口を開いた絵も撮り、AvatarLibrary.Face で交互に出せるようにする。撮れなければ null。</summary>
        public static Texture2D Stand(string name, Gender gender, int emblemIndex, int pixelHeight, bool talkFace)
        {
            if (Studio == null || string.IsNullOrEmpty(name)) return null;
            bool male = gender == Gender.Male;
            var stand = Studio.Stand(name, male, emblemIndex, pixelHeight, false);
            if (stand != null && talkFace) AvatarLibrary.RegisterTalkFace(stand, Studio.Stand(name, male, emblemIndex, pixelHeight, true));
            return stand;
        }

        /// <summary>
        /// 顔の絵（正方形）。同じ人は撮り直さず使い回すので、呼んだ側で Destroy しない。
        /// 1 コマに撮る数を決めてあるので、まだ撮れていない間は null（枠だけを描いて、次のコマを待つ）。
        /// </summary>
        public static Texture2D Bust(Player player, Club club, bool swapColors = false)
        {
            if (Studio == null || player == null || club == null) return null;
            string key = (player.Name ?? "") + ":" + (int)player.Gender + ":" + club.EmblemIndex + (swapColors ? ":s" : "");
            Texture2D texture;
            if (Busts.TryGetValue(key, out texture) && texture != null)
            {
                if (BustOrder[BustOrder.Count - 1] != key)
                {
                    BustOrder.Remove(key);
                    BustOrder.Add(key);
                }

                return texture;
            }

            if (_bustFrame != UnityEngine.Time.frameCount)
            {
                _bustFrame = UnityEngine.Time.frameCount;
                _bustCount = 0;
            }

            if (_bustCount >= BustsPerFrame) return null;
            _bustCount++;
            texture = Studio.Bust(player.Name ?? "", player.Gender == Gender.Male, club.EmblemIndex, swapColors, BustSize);
            if (texture == null) return null;
            BustOrder.Remove(key);
            BustOrder.Add(key);
            Busts[key] = texture;
            while (BustOrder.Count > BustCacheMax)
            {
                Texture2D old;
                if (Busts.TryGetValue(BustOrder[0], out old) && old != null) Object.Destroy(old);
                Busts.Remove(BustOrder[0]);
                BustOrder.RemoveAt(0);
            }

            return texture;
        }

        /// <summary>顔の絵を枠いっぱいに描く。まだ撮れていなければ何も描かない。</summary>
        public static void DrawBust(Rect area, Player player, Club club, float alpha = 1f, bool swapColors = false)
        {
            var texture = Bust(player, club, swapColors);
            if (texture == null) return;
            // 横長・縦長の枠では、幅と高さの小さいほうに合わせて下にそろえる
            float size = Mathf.Min(area.width, area.height);
            var color = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(area.center.x - size * 0.5f, area.yMax - size, size, size), texture, ScaleMode.StretchToFill, true);
            GUI.color = color;
        }
    }
}
