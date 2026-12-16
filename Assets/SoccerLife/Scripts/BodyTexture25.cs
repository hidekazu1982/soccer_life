using UnityEngine;

namespace SoccerLife.Characters
{
    /// <summary>
    /// 体のテクスチャだけをキャラごとに差し替える（マテリアルは共通の M_SoccerChar のまま）。
    /// キャラの親に付ける。対象は子の SkinnedMeshRenderer（髪や顔パーツは対象外）。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class BodyTexture25 : MonoBehaviour
    {
        public Texture bodyTexture;

        static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        MaterialPropertyBlock _block;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
        {
            if (bodyTexture == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.GetPropertyBlock(_block);
                _block.SetTexture(MainTexId, bodyTexture);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
