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
        CasualFemale,
        /// <summary>女性の浴衣。夏祭りの劇。</summary>
        YukataFemale,
        /// <summary>男性の浴衣。夏祭りの劇。</summary>
        YukataMale,
        /// <summary>魔女の仮装。ハロウィンの劇。帽子は装飾 hat_witch。</summary>
        Witch,
        /// <summary>吸血鬼の仮装。ハロウィンの劇。</summary>
        Vampire
    }

    /// <summary>服の 4 つの色。Accent は、スーツ＝ネクタイ、ジャージ＝肩、パーカー＝中の T シャツ、ニット＝リボン、浴衣＝柄（Bottom は帯）、魔女＝くつ下のしま（Bottom はリボンと帯）、吸血鬼＝マントの裏（Bottom は表）。</summary>
    public struct AdvOutfitColors
    {
        public Color Top;
        public Color Bottom;
        public Color Accent;
        public Color Shoes;
    }

    /// <summary>1 人の顔。Eye は目の形（"m03" など）、EyeColor は AdvLook の目の色の番号、Brow は眉（"04" など）、Mouth はふだんの口（"m07" など）。</summary>
    public struct AdvFace
    {
        public string Eye;
        public int EyeColor;
        public string Brow;
        public string Mouth;

        public bool Same(AdvFace other)
        {
            return Eye == other.Eye && EyeColor == other.EyeColor && Brow == other.Brow && Mouth == other.Mouth;
        }
    }

    /// <summary>名前から決める選手の見た目（髪型・髪の色・目・眉・口）。装飾は AdvAccessory.PickFor。同じ名前はいつも同じで、セーブには持たない。</summary>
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

        // ---- 顔：100 人のうち何人か（どれも足すと 100） ----
        static readonly int[] MaleEyeWeights = { 10, 12, 9, 10, 10, 8, 10, 7, 5, 6, 5, 8 };  // m01〜m12
        static readonly int[] FemaleEyeWeights = { 18, 18, 18, 14, 18, 14 };                 // w01〜w06
        static readonly int[] EyeColorWeights = { 26, 36, 10, 7, 9, 6, 3, 3 };               // EyeColors と同じ並び
        static readonly string[] BrowIds = { "01", "02", "03", "04", "07", "08" };           // 05・06 は表情用
        static readonly int[] MaleBrowWeights = { 26, 14, 12, 24, 6, 18 };
        static readonly int[] FemaleBrowWeights = { 32, 5, 32, 16, 12, 3 };
        static readonly int[] MouthWeights = { 26, 20, 16, 4, 12, 6, 12, 4 };                // 01〜08
        const int SmirkMouth = 6; // 07（ニヤリ）は使わない（ユーザー決定）。当たった人は 01 にする。重みを変えると、ほかの人の口まで変わる

        // 黒・茶・ヘーゼル・緑・青・灰・紫・金
        static readonly Color[] EyeColors =
        {
            Rgb(72, 66, 68), Rgb(107, 68, 41), Rgb(142, 122, 58), Rgb(62, 154, 90),
            Rgb(58, 120, 194), Rgb(124, 135, 148), Rgb(122, 90, 168), Rgb(210, 162, 58),
        };
        const float IrisGray = 204f / 255f; // iris_ の絵の灰色。この色で割ると、掛けたときに EyeColors の色になる

        /// <summary>名前が決まっていないときの顔（前は全員がこの顔だった）。</summary>
        public static readonly AdvFace DefaultFace = new AdvFace { Eye = "w05", EyeColor = 1, Brow = "01", Mouth = "w02" };

        /// <summary>目の形・目の色・眉・口を名前から決める。同じ名前はいつも同じ顔。</summary>
        public static AdvFace FaceFor(string displayName, bool male)
        {
            string name = displayName ?? "";
            string sex = male ? "m" : "w";
            int mouth = PickWeighted("口" + name, MouthWeights);
            if (mouth == SmirkMouth) mouth = 0;
            return new AdvFace
            {
                Eye = sex + (PickWeighted("目" + name, male ? MaleEyeWeights : FemaleEyeWeights) + 1).ToString("00"),
                EyeColor = PickWeighted("目の色" + name, EyeColorWeights),
                Brow = BrowIds[PickWeighted("眉" + name, male ? MaleBrowWeights : FemaleBrowWeights)],
                Mouth = sex + (mouth + 1).ToString("00"),
            };
        }

        static int PickWeighted(string key, int[] weights)
        {
            int roll = (int)(MixedHash(key) % 100u);
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll < 0) return i;
            }
            return 0;
        }

        /// <summary>黒目の灰色の絵（iris_）に掛ける色。</summary>
        public static Color IrisTintFor(int eyeColor)
        {
            var c = EyeColors[Mathf.Clamp(eyeColor, 0, EyeColors.Length - 1)];
            return new Color(Mathf.Min(1f, c.r / IrisGray), Mathf.Min(1f, c.g / IrisGray), Mathf.Min(1f, c.b / IrisGray), 1f);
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

        // 浴衣（布・帯・柄・鼻緒）
        static readonly AdvOutfitColors[] YukataFemale =
        {
            Wear(Rgb(44, 58, 110), Rgb(214, 70, 92), Rgb(240, 140, 176), Rgb(190, 50, 70)),
            Wear(Rgb(238, 232, 226), Rgb(92, 84, 160), Rgb(226, 96, 120), Rgb(60, 50, 90)),
            Wear(Rgb(226, 150, 176), Rgb(120, 50, 90), Rgb(252, 226, 236), Rgb(120, 50, 90)),
            Wear(Rgb(120, 180, 206), Rgb(236, 190, 90), Rgb(60, 90, 160), Rgb(60, 90, 160)),
        };

        static readonly AdvOutfitColors[] YukataMale =
        {
            Wear(Rgb(52, 66, 84), Rgb(196, 160, 96), Rgb(120, 142, 166), Rgb(40, 40, 50)),
            Wear(Rgb(112, 46, 56), Rgb(40, 40, 52), Rgb(170, 96, 104), Rgb(30, 30, 40)),
            Wear(Rgb(64, 92, 78), Rgb(214, 200, 170), Rgb(120, 156, 136), Rgb(40, 40, 50)),
            Wear(Rgb(122, 126, 138), Rgb(44, 58, 110), Rgb(178, 182, 194), Rgb(36, 36, 46)),
        };

        // 魔女（服・リボンと帯・くつ下のしま・くつ）
        static readonly AdvOutfitColors[] WitchColors =
        {
            Wear(Rgb(84, 58, 124), Rgb(240, 138, 44), Rgb(92, 70, 130), Rgb(48, 40, 54)),
            Wear(Rgb(52, 48, 60), Rgb(150, 96, 196), Rgb(90, 60, 130), Rgb(40, 36, 46)),
            Wear(Rgb(60, 88, 84), Rgb(240, 180, 60), Rgb(70, 110, 100), Rgb(48, 40, 54)),
        };

        // 吸血鬼（ベスト・マントの表・マントの裏・くつ）
        static readonly AdvOutfitColors[] VampireColors =
        {
            Wear(Rgb(150, 34, 50), Rgb(38, 34, 46), Rgb(178, 36, 52), Rgb(30, 28, 34)),
            Wear(Rgb(44, 50, 84), Rgb(30, 30, 40), Rgb(70, 90, 160), Rgb(26, 26, 32)),
            Wear(Rgb(92, 62, 118), Rgb(34, 30, 44), Rgb(128, 80, 166), Rgb(30, 28, 34)),
        };

        static uint MixedHash(string key)
        {
            uint hash = Hash(key);
            unchecked
            {
                hash ^= hash >> 16;
                hash *= 0x85ebca6bu;
                hash ^= hash >> 13;
            }
            return hash;
        }

        public static AdvOutfit YukataFor(bool male) { return male ? AdvOutfit.YukataMale : AdvOutfit.YukataFemale; }

        /// <summary>ハロウィンの仮装。名前から決めるので、同じ人は毎年同じ（ユーザー決定）。男女では分けない。</summary>
        public static AdvOutfit CostumeFor(string displayName)
        {
            return MixedHash("仮装" + (displayName ?? "")) % 2u == 0u ? AdvOutfit.Witch : AdvOutfit.Vampire;
        }

        /// <summary>季節の服（浴衣・仮装）の色。名前から決めるので、同じ人はいつも同じ。</summary>
        public static AdvOutfitColors SeasonColorsFor(string displayName, AdvOutfit outfit)
        {
            var pool = outfit == AdvOutfit.YukataMale ? YukataMale
                : outfit == AdvOutfit.Witch ? WitchColors
                : outfit == AdvOutfit.Vampire ? VampireColors
                : YukataFemale;
            return pool[(int)(MixedHash("季節の服" + (displayName ?? "")) % (uint)pool.Length)];
        }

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
