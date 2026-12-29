using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// 見た目レビュー（開発ビルドだけ）で、今出ている 3D のはっきりした壊れ方を調べる。
    /// 分かるのは、材質が無い・使えない／骨の位置が数値でない／骨と骨の間が伸びた・縮んだ、だけ。
    /// めり込みや向きのおかしさは分からないので、画像で見る。
    /// </summary>
    internal static class Scene3DCheck
    {
        const float StretchLimit = 1.6f;
        const float ShrinkLimit = 0.4f;
        const int MaxNotes = 12;

        sealed class Rest
        {
            public int[] Parent;
            public float[] Length;
            public float Size;
        }

        static readonly Dictionary<Mesh, Rest> _rests = new Dictionary<Mesh, Rest>();
        static readonly List<Material> _materials = new List<Material>();
        static readonly List<float> _ratios = new List<float>();

        public static void Clear() => _rests.Clear();

        public static void Run(List<string> notes)
        {
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length && notes.Count < MaxNotes; i++)
            {
                var renderer = renderers[i];
                if (!renderer.enabled || renderer.forceRenderingOff) continue;
                CheckMaterials(renderer, notes);
                var skin = renderer as SkinnedMeshRenderer;
                if (skin != null) CheckBones(skin, notes);
            }
        }

        static void Add(List<string> notes, string text)
        {
            if (notes.Count < MaxNotes && !notes.Contains(text)) notes.Add(text);
        }

        static string NameOf(Component c)
        {
            var parent = c.transform.parent;
            return (parent != null ? parent.name + "/" : "") + c.name;
        }

        static void CheckMaterials(Renderer renderer, List<string> notes)
        {
            renderer.GetSharedMaterials(_materials);
            for (int i = 0; i < _materials.Count; i++)
            {
                var material = _materials[i];
                if (material == null) Add(notes, "材質が無い（" + NameOf(renderer) + "）");
                else if (material.shader == null || !material.shader.isSupported || material.shader.name.Contains("InternalErrorShader"))
                    Add(notes, "材質が使えない（" + NameOf(renderer) + "、" + material.name + "）");
            }
        }

        static void CheckBones(SkinnedMeshRenderer skin, List<string> notes)
        {
            var mesh = skin.sharedMesh;
            if (mesh == null)
            {
                Add(notes, "体の形が無い（" + NameOf(skin) + "）");
                return;
            }

            var bones = skin.bones;
            if (bones.Length < 2) return;
            Rest rest;
            if (!_rests.TryGetValue(mesh, out rest)) _rests[mesh] = rest = Measure(mesh, bones);
            if (rest == null || rest.Parent.Length != bones.Length) return;

            _ratios.Clear();
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null)
                {
                    Add(notes, "骨が無い（" + NameOf(skin) + "）");
                    return;
                }

                var p = bones[i].position;
                if (float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z))
                {
                    Add(notes, "骨の位置が数値でない（" + NameOf(skin) + "、" + bones[i].name + "）");
                    return;
                }

                if (Usable(rest, i)) _ratios.Add(Ratio(rest, bones, i));
            }

            if (_ratios.Count < 5) return;
            _ratios.Sort();
            float usual = _ratios[_ratios.Count / 2]; // 体全体の大きさの分
            if (usual <= 0f) return;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!Usable(rest, i)) continue;
                float ratio = Ratio(rest, bones, i) / usual;
                if (ratio > StretchLimit || ratio < ShrinkLimit)
                    Add(notes, "骨の間が" + (ratio > 1f ? "伸びている" : "縮んでいる") + "（" + NameOf(skin) + "、" + bones[i].name + " ×"
                        + ratio.ToString("0.0", CultureInfo.InvariantCulture) + "）");
            }
        }

        static bool Usable(Rest rest, int i) => rest.Parent[i] >= 0 && rest.Length[i] > rest.Size * 0.04f;

        static float Ratio(Rest rest, Transform[] bones, int i) =>
            Vector3.Distance(bones[i].position, bones[rest.Parent[i]].position) / rest.Length[i];

        static Rest Measure(Mesh mesh, Transform[] bones)
        {
            var binds = mesh.bindposes;
            if (binds.Length != bones.Length) return null;
            var rest = new Rest { Parent = new int[bones.Length], Length = new float[bones.Length], Size = mesh.bounds.size.magnitude };
            var spots = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) spots[i] = binds[i].inverse.MultiplyPoint3x4(Vector3.zero);
            for (int i = 0; i < bones.Length; i++)
            {
                rest.Parent[i] = -1;
                if (bones[i] == null || bones[i].parent == null) continue;
                rest.Parent[i] = System.Array.IndexOf(bones, bones[i].parent);
                if (rest.Parent[i] >= 0) rest.Length[i] = Vector3.Distance(spots[i], spots[rest.Parent[i]]);
            }

            return rest;
        }
    }
}
