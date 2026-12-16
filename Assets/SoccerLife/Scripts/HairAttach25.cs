using UnityEngine;

namespace SoccerLife.Characters
{
    /// <summary>
    /// 髪パーツ（Meshy で作った髪だけのモデル）を頭のボーンに付ける。キャラの親（Animator のある階層）に付ける。
    /// 髪の大きさと位置は「キャラの親から見た座標（バインドポーズ）」で指定し、
    /// 髪モデルの外形（幅と頭頂）をそこに合わせて自動で拡大縮小する。
    /// マテリアルは体と同じトゥーン（ToonKeyColor）を使い、テクスチャだけ MaterialPropertyBlock で差し替える。
    /// 髪色は TeamKitColors の Hair（灰色のキー色を置き換え）で決まる。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class HairAttach25 : MonoBehaviour
    {
        [Header("Hair")]
        [Tooltip("髪モデル（Characters/Hair の FBX）")]
        public GameObject hairModel;
        [Tooltip("体と同じトゥーンのマテリアル（M_SoccerChar など）")]
        public Material hairMaterial;
        [Tooltip("髪のテクスチャ。空ならマテリアルのまま")]
        public Texture hairTexture;

        [Header("Fit (character root space)")]
        [Tooltip("髪の横幅（外側）")]
        public float width = 0.62f;
        [Tooltip("髪のてっぺんの高さ")]
        public float top = 1.016f;
        [Tooltip("前後のずれ（+ が前）")]
        public float offsetZ = 0f;
        [Tooltip("縦だけ伸び縮みさせる倍率")]
        public float stretchY = 1f;
        [Tooltip("前後が逆なら 180")]
        public float yaw = 0f;
        [Tooltip("髪モデルの向きの補正（Meshy の髪は Z が上で出てくるため X を -90 など）")]
        public Vector3 preRotation = new Vector3(-90f, 0f, 0f);

        const string HairName = "Hair25";
        static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        static readonly int HairAllId = Shader.PropertyToID("_HairAll");

        GameObject _instance;
        MaterialPropertyBlock _block;

        void OnEnable() => Rebuild();

        void OnValidate()
        {
            if (!isActiveAndEnabled) return;
#if UNITY_EDITOR
            // OnValidate の中では子オブジェクトを作れないので、次のフレームで組み直す
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Rebuild(); };
#else
            Rebuild();
#endif
        }

        [ContextMenu("Rebuild Hair")]
        public void Rebuild()
        {
            var head = FindHead();
            if (head == null || hairModel == null) return;

            // 前の髪を消す
            var old = head.Find(HairName);
            if (old != null) DestroySafe(old.gameObject);

            // 原点・回転なしで出して、髪モデル自身の座標での外形を測る
            _instance = Instantiate(hairModel);
            _instance.name = HairName;
            _instance.hideFlags = HideFlags.DontSave;
            var pre = Quaternion.Euler(preRotation);
            _instance.transform.SetPositionAndRotation(Vector3.zero, pre);
            _instance.transform.localScale = Vector3.one;
            var renderers = _instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) { DestroySafe(_instance); return; }
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            if (b.size.x < 1e-6f) { DestroySafe(_instance); return; }

            // キャラの親の空間での置き方：てっぺん中央を (0, top, offsetZ) に合わせ、幅を width にする
            float k = width / b.size.x;
            var anchor = new Vector3(b.center.x, b.max.y, b.center.z);
            var inRoot = Matrix4x4.TRS(new Vector3(0f, top, offsetZ), Quaternion.Euler(0f, yaw, 0f), new Vector3(k, k * stretchY, k))
                       * Matrix4x4.Translate(-anchor)
                       * Matrix4x4.Rotate(pre);

            // 頭ボーンの空間（バインドポーズ）に直して、頭の子にする
            var local = RootToHeadBind(head) * inRoot;
            _instance.transform.SetParent(head, false);
            _instance.transform.localPosition = local.GetColumn(3);
            _instance.transform.localRotation = local.rotation;
            _instance.transform.localScale = local.lossyScale;

            if (_block == null) _block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                if (hairMaterial != null)
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = hairMaterial;
                    r.sharedMaterials = mats;
                }
                r.GetPropertyBlock(_block);
                if (hairTexture != null) _block.SetTexture(MainTexId, hairTexture);
                _block.SetFloat(HairAllId, 1f);   // 髪パーツ全体を髪色で塗る
                r.SetPropertyBlock(_block);
            }

            // 髪色をすぐ反映する（TeamKitColors は子の Renderer に色を配る）
            var kit = GetComponent<TeamKitColors>();
            if (kit != null) kit.Apply();
        }

        Matrix4x4 RootToHeadBind(Transform head)
        {
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bones = smr.bones;
                var bindposes = smr.sharedMesh.bindposes;
                for (int i = 0; i < bones.Length && i < bindposes.Length; i++)
                {
                    if (bones[i] != head) continue;
                    var rootToMesh = smr.transform.worldToLocalMatrix * transform.localToWorldMatrix;
                    return bindposes[i] * rootToMesh;
                }
            }
            return head.worldToLocalMatrix * transform.localToWorldMatrix;
        }

        Transform FindHead()
        {
            var animator = GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                var bone = animator.GetBoneTransform(HumanBodyBones.Head);
                if (bone != null) return bone;
            }
            foreach (var tr in GetComponentsInChildren<Transform>(true))
                if (tr.name.EndsWith("Head")) return tr;
            return null;
        }

        static void DestroySafe(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}
