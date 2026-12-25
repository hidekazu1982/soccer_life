using UnityEngine;

namespace SoccerLife.Adv
{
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
    }
}
