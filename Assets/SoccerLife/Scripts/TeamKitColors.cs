using UnityEngine;

namespace SoccerLife.Characters
{
    /// <summary>
    /// SoccerLife/ToonKeyColor シェーダーのチーム色と髪色を、マテリアルを複製せずに
    /// MaterialPropertyBlock で設定する。キャラごとに色を変えても同じマテリアルを共有できる。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class TeamKitColors : MonoBehaviour
    {
        [Header("Team Kit")]
        public Color shirt = new Color(0.95f, 0.95f, 0.97f);
        public Color shortsAndSocks = new Color(0.16f, 0.24f, 0.47f);
        public Color trim = new Color(0.82f, 0.19f, 0.19f);
        public Color gold = new Color(0.85f, 0.69f, 0.25f);
        public Color cleats = new Color(0.13f, 0.13f, 0.16f);

        [Header("Character")]
        public Color hair = new Color(0.75f, 0.29f, 0.23f);

        static readonly int ShirtId = Shader.PropertyToID("_ShirtColor");
        static readonly int ShortsId = Shader.PropertyToID("_ShortsColor");
        static readonly int TrimId = Shader.PropertyToID("_TrimColor");
        static readonly int GoldId = Shader.PropertyToID("_GoldColor");
        static readonly int CleatId = Shader.PropertyToID("_CleatColor");
        static readonly int HairId = Shader.PropertyToID("_HairColor");

        MaterialPropertyBlock _block;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        /// <summary>色を変えたあとに呼ぶ。子階層のすべての Renderer に反映する。</summary>
        public void Apply()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(_block);
                _block.SetColor(ShirtId, shirt);
                _block.SetColor(ShortsId, shortsAndSocks);
                _block.SetColor(TrimId, trim);
                _block.SetColor(GoldId, gold);
                _block.SetColor(CleatId, cleats);
                _block.SetColor(HairId, hair);
                r.SetPropertyBlock(_block);
            }
        }

        /// <summary>ホーム／アウェイなどのキットをまとめて切り替える。</summary>
        public void SetKit(Color shirtColor, Color shortsColor, Color trimColor, Color goldColor, Color cleatColor)
        {
            shirt = shirtColor;
            shortsAndSocks = shortsColor;
            trim = trimColor;
            gold = goldColor;
            cleats = cleatColor;
            Apply();
        }
    }
}
