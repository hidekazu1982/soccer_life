using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>服の種類。ユニフォームのほかは、体の形と絵を差し替える（AdvCharacter.SetOutfit）。</summary>
    public enum AdvOutfit
    {
        Uniform,
        Suit,
        /// <summary>ジャージ。監督・コーチなどの現場スタッフ。</summary>
        Track,
        /// <summary>男性の私服（パーカーとジーンズ）。</summary>
        CasualMale,
        /// <summary>女性の私服（ニットとキュロット）。</summary>
        CasualFemale
    }

    /// <summary>服の 4 つの色。Accent は、スーツ＝ネクタイ、ジャージ＝肩、パーカー＝中の T シャツ、ニット＝リボン。</summary>
    public struct AdvOutfitColors
    {
        public Color Top;
        public Color Bottom;
        public Color Accent;
        public Color Shoes;
    }

    /// <summary>名前から決める選手の見た目（髪型・髪の色）。装飾は AdvAccessory.PickFor。同じ名前はいつも同じで、セーブには持たない。</summary>
    public static class AdvLook
    {
        // 100 人のうち何人か。HairPresetColors と同じ並び（茶・黒・金・赤茶・灰）
        static readonly int[] HairColorWeights = { 32, 34, 14, 14, 6 };

        static uint Hash(string key)
        {
            uint hash = 2166136261u;
            unchecked
            {
                for (int i = 0; i < key.Length; i++) hash = (hash ^ key[i]) * 16777619u;
            }
            return hash;
        }

        /// <summary>劇（TheaterDirector.PickHairStyle）と同じ決め方。</summary>
        public static string HairStyleFor(string displayName, bool male)
        {
            var pool = male ? AdvCharacter.MaleHairStyles : AdvCharacter.FemaleHairStyles;
            return pool[(int)(Hash(displayName ?? "") % (uint)pool.Length)];
        }

        /// <summary>髪の色の番号（AdvCharacter.HairPresetColors）。</summary>
        public static int HairColorIndexFor(string displayName)
        {
            uint hash = Hash("髪" + (displayName ?? ""));
            unchecked
            {
                hash ^= hash >> 16;
                hash *= 0x85ebca6bu;
                hash ^= hash >> 13;
            }
            int roll = (int)(hash % 100u);
            for (int i = 0; i < HairColorWeights.Length; i++)
            {
                roll -= HairColorWeights[i];
                if (roll < 0) return i;
            }
            return 0;
        }

        public static Color HairColorFor(string displayName)
        {
            return AdvCharacter.HairPresetColors[HairColorIndexFor(displayName)];
        }

        static Color Rgb(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        static AdvOutfitColors Wear(Color top, Color bottom, Color accent, Color shoes)
        {
            return new AdvOutfitColors { Top = top, Bottom = bottom, Accent = accent, Shoes = shoes };
        }

        static readonly Color White = Rgb(248, 247, 244);

        // 私服の色の組み合わせ（上・下・差し色・靴）
        static readonly AdvOutfitColors[] CasualMale =
        {
            Wear(Rgb(92, 128, 104), Rgb(70, 96, 150), White, Rgb(236, 236, 238)),
            Wear(Rgb(226, 186, 92), Rgb(58, 66, 92), White, Rgb(176, 60, 52)),
            Wear(Rgb(120, 126, 138), Rgb(60, 62, 72), White, Rgb(236, 236, 238)),
            Wear(Rgb(70, 92, 138), Rgb(196, 176, 142), White, Rgb(112, 78, 54)),
            Wear(Rgb(168, 72, 66), Rgb(70, 96, 150), White, Rgb(60, 60, 70)),
            Wear(Rgb(232, 226, 212), Rgb(74, 82, 74), Rgb(70, 74, 86), Rgb(112, 78, 54)),
        };

        static readonly AdvOutfitColors[] CasualFemale =
        {
            Wear(Rgb(226, 150, 140), Rgb(92, 80, 120), Rgb(110, 60, 74), Rgb(110, 70, 50)),
            Wear(Rgb(240, 226, 200), Rgb(150, 96, 72), Rgb(60, 84, 130), Rgb(70, 52, 48)),
            Wear(Rgb(150, 186, 206), Rgb(72, 86, 126), Rgb(196, 84, 88), Rgb(94, 64, 50)),
            Wear(Rgb(196, 176, 216), Rgb(98, 96, 112), Rgb(112, 82, 150), Rgb(70, 60, 70)),
            Wear(Rgb(168, 194, 150), Rgb(124, 92, 70), Rgb(206, 140, 60), Rgb(94, 64, 50)),
            Wear(Rgb(196, 96, 92), Rgb(66, 66, 82), Rgb(60, 60, 74), Rgb(66, 48, 44)),
        };

        public static AdvOutfit CasualFor(bool male) { return male ? AdvOutfit.CasualMale : AdvOutfit.CasualFemale; }

        /// <summary>私服の色。名前から決めるので、同じ人はいつも同じ。</summary>
        public static AdvOutfitColors CasualColorsFor(string displayName, bool male)
        {
            var pool = male ? CasualMale : CasualFemale;
            uint hash = Hash("服" + (displayName ?? ""));
            unchecked
            {
                hash ^= hash >> 16;
                hash *= 0x85ebca6bu;
                hash ^= hash >> 13;
            }
            return pool[(int)(hash % (uint)pool.Length)];
        }

        /// <summary>ジャージの色。上はクラブの 1 色目、肩は 2 色目。ズボンと靴はどのクラブも同じ。</summary>
        public static AdvOutfitColors TrackColorsFor(int emblemIndex)
        {
            return Wear(AdvCharacter.ClubFirstColor(emblemIndex), Rgb(30, 36, 54), AdvCharacter.ClubSecondColor(emblemIndex), Rgb(240, 240, 242));
        }
    }
}
