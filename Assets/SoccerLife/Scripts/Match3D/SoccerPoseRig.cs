using System.Collections.Generic;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 劇のキャラ（AdvCharacter、骨11本）に足首と手首の骨を足し、SoccerPoseMath の姿勢で動かす。
    /// FBX は変えず、体のメッシュの写しの重みだけを直す（写しは同じモデルどうしで使い回す）。劇のキャラには影響しない。
    /// </summary>
    public sealed class SoccerPoseRig
    {
        sealed class PatchedMesh
        {
            public Mesh Mesh;
            public int[] ExtraIndex; // 足した骨4本の、メッシュの骨の番号
        }

        static readonly Dictionary<Mesh, PatchedMesh> Cache = new Dictionary<Mesh, PatchedMesh>();

        readonly AdvCharacter _character;
        readonly Transform _model;
        readonly Transform[] _bones = new Transform[SoccerPoseMath.BoneCount];
        readonly Quaternion[] _rest = new Quaternion[SoccerPoseMath.BoneCount];
        readonly float[][] _global = new float[SoccerPoseMath.BoneCount][];
        readonly float[] _q = new float[4];
        readonly Vector3 _hipsRest;
        readonly Vector3 _hipsRestLocalPos;
        readonly Quaternion[] _extraRestLocalRot = new Quaternion[4];
        readonly float _scale = 1f;
        bool _active;

        public bool Ready { get; }
        /// <summary>腰の場所（影を体の真下に置くため）</summary>
        public Vector3 HipsWorldPosition => _bones[0] != null ? _bones[0].position : _model.position;

        public SoccerPoseRig(AdvCharacter character)
        {
            _character = character;
            _model = character.BeginExternalPose();
            if (_model == null) return;
            for (int i = 0; i < 11; i++)
            {
                _bones[i] = character.FindBone(SoccerPoseMath.BoneNames[i]);
                if (_bones[i] == null)
                {
                    Debug.LogError("[Match3D] 骨 " + SoccerPoseMath.BoneNames[i] + " がありません");
                    return;
                }
            }
            _hipsRest = _model.InverseTransformPoint(_bones[0].position);
            _hipsRestLocalPos = _bones[0].localPosition;
            _scale = _hipsRest.y / SoccerPoseMath.Head[0, 2];
            // 左足は Unity の向きで -X にある。逆なら FBX の向きが想定と違う
            if (_model.InverseTransformPoint(_bones[7].position).x > 0f)
                Debug.LogError("[Match3D] thigh.L が右側にあります（モデルの向きが想定と違う）");

            for (int i = 11; i < SoccerPoseMath.BoneCount; i++)
            {
                var parent = _bones[SoccerPoseMath.Parent[i]];
                var t = new GameObject(SoccerPoseMath.BoneNames[i]) { layer = parent.gameObject.layer }.transform;
                t.SetParent(parent, false);
                t.position = _model.TransformPoint(new Vector3(-SoccerPoseMath.Head[i, 0], SoccerPoseMath.Head[i, 2], -SoccerPoseMath.Head[i, 1]) * _scale);
                t.rotation = _model.rotation;
                _bones[i] = t;
            }
            for (int i = 0; i < 4; i++) _extraRestLocalRot[i] = _bones[11 + i].localRotation;
            var inv = Quaternion.Inverse(_model.rotation);
            for (int i = 0; i < _bones.Length; i++) _rest[i] = inv * _bones[i].rotation;

            foreach (var smr in _model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.name.StartsWith("adv_body")) PatchBody(smr);
            Ready = true;
            _active = true;
        }

        void PatchBody(SkinnedMeshRenderer smr)
        {
            var src = smr.sharedMesh;
            if (src == null) return;
            if (!src.isReadable)
            {
                Debug.LogWarning("[Match3D] 体のメッシュが読み取り不可のため、足首と脇の直しなしで動かします（Read/Write を有効にしてください）");
                return;
            }
            var old = smr.bones;
            if (!Cache.TryGetValue(src, out var patched) || patched.Mesh == null)
            {
                patched = BuildPatched(src, old);
                if (patched == null) return;
                Cache[src] = patched;
            }
            var bones = new Transform[old.Length + 4];
            old.CopyTo(bones, 0);
            for (int i = 0; i < 4; i++) bones[patched.ExtraIndex[i]] = _bones[11 + i];
            smr.bones = bones;
            smr.sharedMesh = patched.Mesh;
        }

        PatchedMesh BuildPatched(Mesh src, Transform[] old)
        {
            // メッシュの骨の番号 ⇔ SoccerPoseMath の骨の番号
            var toPose = new int[old.Length + 4];
            var toMesh = new int[SoccerPoseMath.BoneCount];
            for (int i = 0; i < toMesh.Length; i++) toMesh[i] = -1;
            for (int i = 0; i < old.Length; i++)
            {
                toPose[i] = -1;
                for (int b = 0; b < 11; b++)
                    if (old[i] == _bones[b]) { toPose[i] = b; toMesh[b] = i; }
            }
            for (int i = 0; i < 4; i++) { toPose[old.Length + i] = 11 + i; toMesh[11 + i] = old.Length + i; }
            int anchor = toMesh[0] >= 0 ? toMesh[0] : toMesh[1];
            if (anchor < 0 || toMesh[1] < 0)
            {
                Debug.LogError("[Match3D] 体のメッシュに hips・spine の骨がありません");
                return null;
            }

            var mesh = Object.Instantiate(src);
            mesh.name = "adv_body_soccer";
            var binds = src.bindposes;
            // いまは骨が元の姿勢なので、どの骨から計算しても同じになる
            Matrix4x4 meshToWorld = old[anchor].localToWorldMatrix * binds[anchor];
            var newBinds = new Matrix4x4[old.Length + 4];
            binds.CopyTo(newBinds, 0);
            var extra = new int[4];
            for (int i = 0; i < 4; i++)
            {
                extra[i] = old.Length + i;
                newBinds[extra[i]] = _bones[11 + i].worldToLocalMatrix * meshToWorld;
            }

            Matrix4x4 meshToModel = _model.worldToLocalMatrix * meshToWorld;
            var verts = src.vertices;
            var weights = src.boneWeights;
            bool fixArmpit = !src.name.StartsWith("adv_uniform");
            var w = new float[SoccerPoseMath.BoneCount];
            for (int v = 0; v < weights.Length; v++)
            {
                var bw = weights[v];
                System.Array.Clear(w, 0, w.Length);
                bool known = Add(w, toPose, bw.boneIndex0, bw.weight0) & Add(w, toPose, bw.boneIndex1, bw.weight1)
                    & Add(w, toPose, bw.boneIndex2, bw.weight2) & Add(w, toPose, bw.boneIndex3, bw.weight3);
                if (!known) continue; // 知らない骨が付いた点はそのまま
                var p = meshToModel.MultiplyPoint3x4(verts[v]) / _scale;
                SoccerPoseMath.FixWeights(w, -p.x, p.y, fixArmpit);
                weights[v] = Pack(w, toMesh);
            }
            mesh.bindposes = newBinds;
            mesh.boneWeights = weights;
            return new PatchedMesh { Mesh = mesh, ExtraIndex = extra };
        }

        static bool Add(float[] w, int[] toPose, int meshBone, float weight)
        {
            if (weight <= 0f) return true;
            int b = toPose[meshBone];
            if (b < 0) return false;
            w[b] += weight;
            return true;
        }

        /// <summary>重い順に4本を選び、合計を1にする。</summary>
        static BoneWeight Pack(float[] w, int[] toMesh)
        {
            var idx = new int[4];
            var val = new float[4];
            for (int k = 0; k < 4; k++)
            {
                int best = -1;
                for (int i = 0; i < w.Length; i++)
                    if (w[i] > 0.0001f && toMesh[i] >= 0 && (best < 0 || w[i] > w[best])) best = i;
                if (best < 0) break;
                idx[k] = toMesh[best];
                val[k] = w[best];
                w[best] = 0f;
            }
            float sum = val[0] + val[1] + val[2] + val[3];
            if (sum <= 0f) { val[0] = 1f; idx[0] = toMesh[1]; sum = 1f; }
            return new BoneWeight
            {
                boneIndex0 = idx[0], weight0 = val[0] / sum, boneIndex1 = idx[1], weight1 = val[1] / sum,
                boneIndex2 = idx[2], weight2 = val[2] / sum, boneIndex3 = idx[3], weight3 = val[3] / sum,
            };
        }

        /// <summary>腰の位置と足した 4 本の骨を元の姿勢に戻し、AdvCharacter の歩き・立ちへ戻せるようにする。</summary>
        public void Reset()
        {
            if (!Ready || _model == null) return;
            if (_bones[0] != null) _bones[0].localPosition = _hipsRestLocalPos;
            for (int i = 0; i < 4; i++)
                if (_bones[11 + i] != null) _bones[11 + i].localRotation = _extraRestLocalRot[i];
            _character.EndExternalPose();
            _active = false;
        }

        /// <summary>姿勢を付ける。pose は MotionClip.Sample や場面のコマの数字。</summary>
        public void Apply(float[] pose)
        {
            if (!Ready || _model == null) return;
            if (!_active)
            {
                _character.BeginExternalPose();
                _active = true;
            }
            SoccerPoseMath.Solve(pose, _global);
            var root = _model.rotation;
            _bones[0].position = _model.TransformPoint(_hipsRest
                + new Vector3(-pose[SoccerPoseMath.Px], pose[SoccerPoseMath.Lift], pose[SoccerPoseMath.Pz]) * _scale);
            for (int i = 0; i < _bones.Length; i++) // 親が先に来る並び
            {
                SoccerPoseMath.ToUnityQuaternion(_global[i], _q);
                _bones[i].rotation = root * new Quaternion(_q[0], _q[1], _q[2], _q[3]) * _rest[i];
            }
        }
    }
}
