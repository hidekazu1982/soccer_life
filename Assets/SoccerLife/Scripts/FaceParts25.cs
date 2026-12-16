using UnityEngine;

namespace SoccerLife.Characters
{
    /// <summary>
    /// 2.5頭身キャラの顔（目・眉・口）を、頭のボーンに付けた小さなメッシュで描く。
    /// 顔パーツの差し替えは UV を変えるだけなので軽い。キャラの親（Animator のある階層）に付ける。
    /// アトラスは 4x4：行0=目、行1=眉、行2=口、行3=表情目。目の番号 4〜7 は行3を使う。
    /// 位置はキャラの親から見た座標（バインドポーズ）。頭の前面を球とみなして貼り付ける。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class FaceParts25 : MonoBehaviour
    {
        public const int EyeCount = 8;
        public const int BrowCount = 4;
        public const int MouthCount = 4;

        [Header("Parts")]
        [Range(0, EyeCount - 1)] public int eyes;
        [Range(0, BrowCount - 1)] public int brows;
        [Range(0, MouthCount - 1)] public int mouth;
        public Color eyeColor = new Color(0.25f, 0.45f, 0.85f);

        [Header("Material")]
        public Material faceMaterial;

        [Header("Auto Fit")]
        [Tooltip("体のメッシュから顔の球と配置を自動で決める。オフにすると下の数値をそのまま使う")]
        public bool autoFit = true;
        [Tooltip("自動配置の比率（頭の半径に対する割合）。y は球の中心からの高さ、x は中心線からの距離")]
        public float eyeY = -0.07f, eyeX = 0.43f, eyeScale = 0.92f;
        public float browY = 0.42f, browScale = 0.77f;
        public float mouthY = -0.68f, mouthScale = 0.57f;

        [Header("Head Sphere (character root space)")]
        public Vector3 headCenter = new Vector3(0f, 0.7937f, 0.0279f);
        public float headRadius = 0.1305f;
        [Tooltip("肌から浮かせる距離。ちらつく時は少し増やす")]
        public float surfaceOffset = 0.004f;
        [Tooltip("顔の実際の凹凸に沿わせる（オフだと球面に貼る）")]
        public bool conformToMesh = true;

        // 顔の前面の高さマップ（キャラの親の空間。x,y → 一番手前の z）
        const int HM = 48;
        float[] _hm; Vector2 _hmMin, _hmMax;

        [Header("Layout (character root space, x はキャラの右目の中心)")]
        public Vector2 eyeCenter = new Vector2(0.056f, 0.785f);
        public float eyeSize = 0.12f;
        public Vector2 browCenter = new Vector2(0.056f, 0.848f);
        public float browSize = 0.1f;
        public Vector2 mouthCenter = new Vector2(0f, 0.705f);
        public float mouthSize = 0.075f;

        const int Grid = 10;         // 1パーツの分割数（球面に沿わせる）
        const int Cells = 4;         // アトラスの縦横セル数
        const string DecalName = "FaceDecal25";

        static readonly int EyeColorId = Shader.PropertyToID("_EyeColor");

        MeshFilter _filter;
        MeshRenderer _renderer;
        Mesh _mesh;
        Matrix4x4 _rootToHead;
        bool _hasBind;
        MaterialPropertyBlock _block;

        void OnEnable()
        {
            _hasBind = false;
            Rebuild();
        }

        void OnValidate()
        {
            eyes = Mathf.Clamp(eyes, 0, EyeCount - 1);
            brows = Mathf.Clamp(brows, 0, BrowCount - 1);
            mouth = Mathf.Clamp(mouth, 0, MouthCount - 1);
            if (!isActiveAndEnabled) return;
#if UNITY_EDITOR
            // OnValidate の中では子オブジェクトを作れないので、次のフレームで組み直す
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Rebuild(); };
#else
            Rebuild();
#endif
        }

        void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
            }
        }

        public void SetEyes(int index) { eyes = (int)Mathf.Repeat(index, EyeCount); Rebuild(); }
        public void SetBrows(int index) { brows = (int)Mathf.Repeat(index, BrowCount); Rebuild(); }
        public void SetMouth(int index) { mouth = (int)Mathf.Repeat(index, MouthCount); Rebuild(); }

        [ContextMenu("Next Eyes")] void NextEyes() => SetEyes(eyes + 1);
        [ContextMenu("Next Brows")] void NextBrows() => SetBrows(brows + 1);
        [ContextMenu("Next Mouth")] void NextMouth() => SetMouth(mouth + 1);

        /// <summary>顔のメッシュを作り直す。プレイ中は最初に記録したバインドポーズを使う。</summary>
        public void Rebuild()
        {
            var head = FindHead();
            if (head == null || faceMaterial == null) return;
            EnsureDecal(head);
            if (autoFit) FitFromMesh(head);

            // プレイ中は Animator が動く前に記録した姿勢を使う（走っている最中に組み直しても崩れない）
            if (!_hasBind || !Application.isPlaying)
            {
                _rootToHead = RootToHeadBind(head);
                _hasBind = true;
            }

            if (_mesh == null)
            {
                _mesh = new Mesh { name = "FaceDecal25" };
                _mesh.hideFlags = HideFlags.DontSave;
            }
            _mesh.Clear();

            int quads = 5;
            int vPer = (Grid + 1) * (Grid + 1);
            var vertices = new Vector3[quads * vPer];
            var normals = new Vector3[quads * vPer];
            var uvs = new Vector2[quads * vPer];
            var tris = new int[quads * Grid * Grid * 6];
            int q = 0;

            int eyeRow = eyes < 4 ? 0 : 3;
            int eyeCol = eyes % 4;
            AddPatch(ref q, vertices, normals, uvs, tris, new Vector2(eyeCenter.x, eyeCenter.y), eyeSize, eyeCol, eyeRow, false);
            AddPatch(ref q, vertices, normals, uvs, tris, new Vector2(-eyeCenter.x, eyeCenter.y), eyeSize, eyeCol, eyeRow, true);
            AddPatch(ref q, vertices, normals, uvs, tris, new Vector2(browCenter.x, browCenter.y), browSize, brows, 1, false);
            AddPatch(ref q, vertices, normals, uvs, tris, new Vector2(-browCenter.x, browCenter.y), browSize, brows, 1, true);
            AddPatch(ref q, vertices, normals, uvs, tris, mouthCenter, mouthSize, mouth, 2, false);

            _mesh.vertices = vertices;
            _mesh.normals = normals;
            _mesh.uv = uvs;
            _mesh.triangles = tris;
            _mesh.RecalculateBounds();
            _filter.sharedMesh = _mesh;

            if (_block == null) _block = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(EyeColorId, eyeColor);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>
        /// 正方形のパーツ1枚を、頭の球面に沿って貼る。center/size はキャラの親から見た正面図での位置。
        /// mirror は左右反転（左目・左眉）。
        /// </summary>
        void AddPatch(ref int q, Vector3[] v, Vector3[] n, Vector2[] uv, int[] t,
                      Vector2 center, float size, int col, int row, bool mirror)
        {
            int baseV = q * (Grid + 1) * (Grid + 1);
            int baseT = q * Grid * Grid * 6;
            float r = headRadius + surfaceOffset;
            float cell = 1f / Cells;
            float u0 = col * cell;
            float v0 = 1f - (row + 1) * cell;   // Unity の UV は下が0

            for (int y = 0; y <= Grid; y++)
            {
                for (int x = 0; x <= Grid; x++)
                {
                    float fx = (float)x / Grid;
                    float fy = (float)y / Grid;
                    // 正面図上の点（キャラの親の空間）。+x はキャラの右（正面から見ると画面の左）
                    float px = center.x + (fx - 0.5f) * size;
                    float py = center.y + (fy - 0.5f) * size;
                    float dx = px - headCenter.x;
                    float dy = py - headCenter.y;
                    float dz = Mathf.Sqrt(Mathf.Max(r * r - dx * dx - dy * dy, 0f));
                    float pz = headCenter.z + dz;
                    if (conformToMesh && _hm != null && SampleHeight(px, py, out float hz))
                        pz = hz + surfaceOffset;
                    var p = new Vector3(px, py, pz);
                    var normal = (p - headCenter).normalized;

                    int i = baseV + y * (Grid + 1) + x;
                    v[i] = _rootToHead.MultiplyPoint3x4(p);
                    n[i] = _rootToHead.MultiplyVector(normal).normalized;
                    float ux = mirror ? 1f - fx : fx;
                    uv[i] = new Vector2(u0 + ux * cell, v0 + fy * cell);
                }
            }

            int k = baseT;
            for (int y = 0; y < Grid; y++)
            {
                for (int x = 0; x < Grid; x++)
                {
                    int a = baseV + y * (Grid + 1) + x;
                    int b = a + 1;
                    int c = a + (Grid + 1);
                    int d = c + 1;
                    // 正面（+z）から見て表になる向き
                    t[k++] = a; t[k++] = b; t[k++] = c;
                    t[k++] = b; t[k++] = d; t[k++] = c;
                }
            }
            q++;
        }

        /// <summary>
        /// 体のメッシュ（バインドポーズ）から、顔の前面を球で近似し、目・眉・口の位置を比率で決める。
        /// 頭ボーンより上の頂点のうち、前側・中央寄り・顔の高さにあるものに球を当てはめる。
        /// </summary>
        [ContextMenu("Fit From Mesh")]
        public void FitFromMesh() { var h = FindHead(); if (h != null) FitFromMesh(h); }

        void FitFromMesh(Transform head)
        {
            SkinnedMeshRenderer body = null;
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null) { body = smr; break; }
            if (body == null) return;

            var headToRoot = RootToHeadBind(head).inverse;
            var headPos = headToRoot.MultiplyPoint3x4(Vector3.zero);
            var meshToRoot = transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            var verts = body.sharedMesh.vertices;

            // 頭（頭ボーンより上）の外形
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            var pts = new System.Collections.Generic.List<Vector3>();
            foreach (var v in verts)
            {
                var p = meshToRoot.MultiplyPoint3x4(v);
                if (p.y < headPos.y) continue;
                pts.Add(p);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            if (pts.Count < 20) return;
            var c = (min + max) * 0.5f;
            BuildHeightMap(pts, min, max, c.z);
            float halfW = (max.x - min.x) * 0.5f, h = max.y - min.y;

            // 顔の前面だけを選ぶ
            var face = new System.Collections.Generic.List<Vector3>();
            foreach (var p in pts)
            {
                if (p.z < c.z + 0.4f * (max.z - c.z)) continue;
                if (Mathf.Abs(p.x - c.x) > 0.5f * halfW) continue;
                float t = (p.y - min.y) / h;
                if (t < 0.12f || t > 0.75f) continue;
                face.Add(p);
            }
            if (face.Count < 10) return;

            // 球の最小二乗：|p|^2 = 2 c・p + (r^2 - |c|^2)
            double[,] A = new double[4, 4]; double[] bv = new double[4];
            foreach (var p in face)
            {
                double[] row = { 2 * p.x, 2 * p.y, 2 * p.z, 1 };
                double rhs = p.x * p.x + p.y * p.y + p.z * p.z;
                for (int i = 0; i < 4; i++) { bv[i] += row[i] * rhs; for (int j = 0; j < 4; j++) A[i, j] += row[i] * row[j]; }
            }
            var x = Solve4(A, bv);
            if (x == null) return;
            var center = new Vector3((float)x[0], (float)x[1], (float)x[2]);
            double r2 = x[3] + center.sqrMagnitude;
            if (r2 <= 0) return;
            float r = (float)System.Math.Sqrt(r2);
            if (r > h * 2f || r < h * 0.1f) return;   // 当てはめが外れたら何もしない

            headCenter = new Vector3(c.x, center.y, center.z);
            headRadius = r;
            eyeCenter = new Vector2(c.x + eyeX * r, center.y + eyeY * r);
            eyeSize = eyeScale * r;
            browCenter = new Vector2(c.x + eyeX * r, center.y + browY * r);
            browSize = browScale * r;
            mouthCenter = new Vector2(c.x, center.y + mouthY * r);
            mouthSize = mouthScale * r;
        }

        /// <summary>頭の頂点から、正面図の各マスで一番手前の z を記録する（隙間は周りで埋めてならす）。</summary>
        void BuildHeightMap(System.Collections.Generic.List<Vector3> pts, Vector3 min, Vector3 max, float zMid)
        {
            _hmMin = new Vector2(min.x, min.y); _hmMax = new Vector2(max.x, max.y);
            var hm = new float[HM * HM];
            for (int i = 0; i < hm.Length; i++) hm[i] = float.NegativeInfinity;
            foreach (var p in pts)
            {
                if (p.z < zMid) continue;
                int ix = Mathf.Clamp((int)((p.x - min.x) / (max.x - min.x) * HM), 0, HM - 1);
                int iy = Mathf.Clamp((int)((p.y - min.y) / (max.y - min.y) * HM), 0, HM - 1);
                int k = iy * HM + ix;
                if (p.z > hm[k]) hm[k] = p.z;
            }
            // 空きマスを近くの値で埋める
            for (int pass = 0; pass < 6; pass++)
            {
                var nx = (float[])hm.Clone();
                for (int y = 0; y < HM; y++) for (int x = 0; x < HM; x++)
                {
                    if (!float.IsNegativeInfinity(hm[y * HM + x])) continue;
                    float best = float.NegativeInfinity;
                    for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                    {
                        int xx = x + ox, yy = y + oy;
                        if (xx < 0 || yy < 0 || xx >= HM || yy >= HM) continue;
                        best = Mathf.Max(best, hm[yy * HM + xx]);
                    }
                    nx[y * HM + x] = best;
                }
                hm = nx;
            }
            // 最大値で少し広げてから平均でならす（ポリゴンの角にめり込まないように）
            var dil = (float[])hm.Clone();
            for (int y = 0; y < HM; y++) for (int x = 0; x < HM; x++)
            {
                float best = hm[y * HM + x];
                for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                {
                    int xx = x + ox, yy = y + oy;
                    if (xx < 0 || yy < 0 || xx >= HM || yy >= HM) continue;
                    best = Mathf.Max(best, hm[yy * HM + xx]);
                }
                dil[y * HM + x] = best;
            }
            var sm = new float[HM * HM];
            for (int y = 0; y < HM; y++) for (int x = 0; x < HM; x++)
            {
                float sum = 0; int n = 0;
                for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                {
                    int xx = x + ox, yy = y + oy;
                    if (xx < 0 || yy < 0 || xx >= HM || yy >= HM) continue;
                    float v = dil[yy * HM + xx];
                    if (float.IsNegativeInfinity(v)) continue;
                    sum += v; n++;
                }
                sm[y * HM + x] = n > 0 ? Mathf.Max(sum / n, hm[y * HM + x]) : float.NegativeInfinity;
            }
            _hm = sm;
        }

        bool SampleHeight(float px, float py, out float z)
        {
            z = 0;
            float fx = (px - _hmMin.x) / (_hmMax.x - _hmMin.x) * HM - 0.5f;
            float fy = (py - _hmMin.y) / (_hmMax.y - _hmMin.y) * HM - 0.5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, HM - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, HM - 1);
            int x1 = Mathf.Min(x0 + 1, HM - 1), y1 = Mathf.Min(y0 + 1, HM - 1);
            float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
            float a = _hm[y0 * HM + x0], b = _hm[y0 * HM + x1], c = _hm[y1 * HM + x0], d = _hm[y1 * HM + x1];
            if (float.IsNegativeInfinity(a) || float.IsNegativeInfinity(b) || float.IsNegativeInfinity(c) || float.IsNegativeInfinity(d)) return false;
            z = Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
            return true;
        }

        static double[] Solve4(double[,] a, double[] b)
        {
            int n = 4; var m = new double[n, n + 1];
            for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) m[i, j] = a[i, j]; m[i, n] = b[i]; }
            for (int col = 0; col < n; col++)
            {
                int piv = col;
                for (int r = col + 1; r < n; r++) if (System.Math.Abs(m[r, col]) > System.Math.Abs(m[piv, col])) piv = r;
                if (System.Math.Abs(m[piv, col]) < 1e-12) return null;
                for (int j = 0; j <= n; j++) { var t = m[col, j]; m[col, j] = m[piv, j]; m[piv, j] = t; }
                for (int r = 0; r < n; r++)
                {
                    if (r == col) continue;
                    double f = m[r, col] / m[col, col];
                    for (int j = col; j <= n; j++) m[r, j] -= f * m[col, j];
                }
            }
            var x = new double[n];
            for (int i = 0; i < n; i++) x[i] = m[i, n] / m[i, i];
            return x;
        }

        /// <summary>
        /// キャラの親の空間 → 頭ボーンの空間。メッシュのバインドポーズを使うので、
        /// シーン上の姿勢（走りの1コマ目など）に左右されない。見つからなければ今の姿勢で計算する。
        /// </summary>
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
                    // メッシュの空間はキャラの親の空間と同じとみなす（Meshy の書き出しは原点・回転なし）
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

        void EnsureDecal(Transform head)
        {
            if (_filter != null && _filter.transform.parent == head)
            {
                // 素材を差し替えたときにも反映する
                if (_renderer != null && _renderer.sharedMaterial != faceMaterial) _renderer.sharedMaterial = faceMaterial;
                return;
            }
            var existing = head.Find(DecalName);
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else
            {
                go = new GameObject(DecalName);
                go.hideFlags = HideFlags.DontSave;
                go.transform.SetParent(head, false);
            }
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            _filter = go.GetComponent<MeshFilter>();
            if (_filter == null) _filter = go.AddComponent<MeshFilter>();
            _renderer = go.GetComponent<MeshRenderer>();
            if (_renderer == null) _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = faceMaterial;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
        }
    }
}
