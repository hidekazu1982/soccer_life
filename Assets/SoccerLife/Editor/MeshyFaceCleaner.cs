using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SoccerLife.Characters.EditorTools
{
    /// <summary>
    /// Meshy で作った素体の顔を「のっぺり」にそろえる。
    /// Meshy は顔を描かない絵を入れても、鼻・口のふくらみや目のすき間を作り、テクスチャにも目と口を描くため、ここで消す。
    /// ・メッシュ：頭の後ろ半分からなめらかな楕円の球を割り出し、顔の正面の頂点をその表面へ寄せる（首の近くでは弱める）
    /// ・テクスチャ：顔の正面に当たる三角形の部分を肌の色で塗る
    /// 元の FBX とテクスチャは変えず、 &lt;FBX名&gt;_clean.asset（メッシュ）と &lt;テクスチャ名&gt;_clean.png を同じフォルダに作る。
    /// </summary>
    public static class MeshyFaceCleaner
    {
        public class Result
        {
            public Mesh mesh;
            public Texture2D texture;
            public int movedVertices;
            public int paintedTriangles;
        }

        // 首の近くで寄せ方を弱める範囲（頭の高さに対する割合）
        const float FadeRatio = 0.23f;
        // テクスチャを塗る三角形の条件：正面を向く度合い
        const float PaintFacing = 0.25f;

        [MenuItem("Assets/SoccerLife/Clean Meshy Face", true)]
        static bool MenuValidate() => Selection.activeObject != null &&
            AssetDatabase.GetAssetPath(Selection.activeObject).ToLowerInvariant().EndsWith(".fbx");

        [MenuItem("Assets/SoccerLife/Clean Meshy Face")]
        static void Menu()
        {
            var fbx = AssetDatabase.GetAssetPath(Selection.activeObject);
            var tex = Path.ChangeExtension(fbx, ".png");
            if (!File.Exists(tex))
            {
                // 「名前_run.fbx」と「名前.png」の組み合わせも探す
                var alt = fbx.Replace("_run.fbx", ".png");
                if (File.Exists(alt)) tex = alt;
            }
            var r = Clean(fbx, File.Exists(tex) ? tex : null);
            if (r != null) Debug.Log($"[FaceCleaner] 頂点 {r.movedVertices} 個を寄せ、三角形 {r.paintedTriangles} 個を塗りました");
        }

        public static string MeshPathFor(string fbxPath) => Path.ChangeExtension(fbxPath, null) + "_clean.asset";
        public static string TexturePathFor(string texPath) => Path.ChangeExtension(texPath, null) + "_clean.png";

        public static Result Clean(string fbxPath, string texPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null) { Debug.LogError("[FaceCleaner] FBX が見つかりません: " + fbxPath); return null; }
            var smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.sharedMesh == null) { Debug.LogError("[FaceCleaner] SkinnedMeshRenderer がありません"); return null; }
            var src = smr.sharedMesh;
            if (!src.isReadable) { Debug.LogError("[FaceCleaner] メッシュが読み取りできません（Read/Write を有効に）"); return null; }

            // 頭のボーン
            int headIndex = -1;
            for (int i = 0; i < smr.bones.Length; i++)
            {
                var n = smr.bones[i] != null ? smr.bones[i].name : "";
                if (n.EndsWith("Head") && !n.Contains("Top")) { headIndex = i; break; }
            }
            if (headIndex < 0) { Debug.LogError("[FaceCleaner] 頭のボーンが見つかりません"); return null; }

            // メッシュの空間 → キャラの親の空間（+Z が顔の向き、+Y が上）
            Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
            Matrix4x4 toMesh = toRoot.inverse;

            var verts = src.vertices;
            var normals = src.normals;
            var n0 = verts.Length;
            var p = new Vector3[n0];
            for (int i = 0; i < n0; i++) p[i] = toRoot.MultiplyPoint3x4(verts[i]);

            // 頭のボーンの重みが半分以上の頂点を「頭」とする
            var isHead = new bool[n0];
            var perVertex = src.GetBonesPerVertex();
            var weights = src.GetAllBoneWeights();
            int w0 = 0;
            for (int i = 0; i < n0; i++)
            {
                int c = perVertex[i];
                float hw = 0;
                for (int k = 0; k < c; k++) if (weights[w0 + k].boneIndex == headIndex) hw += weights[w0 + k].weight;
                isHead[i] = hw >= 0.5f;
                w0 += c;
            }

            // 頭の範囲：まずボーンの重みで、形が割り出せなければ高さ（体の上 52%）で選び直す
            Vector3 cen = Vector3.zero, rad = Vector3.one;
            float minY = 0, span = 1;
            bool ok = false;
            for (int attempt = 0; attempt < 2 && !ok; attempt++)
            {
                if (attempt == 1)
                {
                    float top = float.MinValue, bottom = float.MaxValue;
                    for (int i = 0; i < n0; i++) { top = Mathf.Max(top, p[i].y); bottom = Mathf.Min(bottom, p[i].y); }
                    float neckY = top - 0.52f * (top - bottom);
                    for (int i = 0; i < n0; i++) isHead[i] = p[i].y > neckY;
                }
                ok = FitHead(p, isHead, out cen, out rad, out minY, out span, attempt == 0 ? "ボーンの重み" : "高さ");
            }
            if (!ok) { Debug.LogError("[FaceCleaner] 頭の形を割り出せませんでした"); return null; }
            Debug.Log($"[FaceCleaner] 頭の楕円の中心 {cen.ToString("F3")} 半径 {rad.ToString("F3")}");

            // 顔の正面の頂点を楕円の表面へ寄せる
            var w = new float[n0];
            int moved = 0;
            float fade = FadeRatio * span;
            for (int i = 0; i < n0; i++)
            {
                if (!isHead[i] || p[i].z < cen.z - 0.1f * rad.z) continue;
                var d = p[i] - cen;
                var u = new Vector3(d.x / rad.x, d.y / rad.y, d.z / rad.z);
                float len = u.magnitude;
                if (len < 1e-5f) continue;
                var target = cen + d / len;
                float t = Mathf.Clamp01((p[i].y - minY) / fade);
                float wt = t * t * (3 - 2 * t);
                if (wt <= 0) continue;
                w[i] = wt;
                var np = Vector3.Lerp(p[i], target, wt);
                verts[i] = toMesh.MultiplyPoint3x4(np);
                // 法線も楕円の向きに寄せる（UV の切れ目で同じ位置の頂点が同じ向きになる）
                var g = new Vector3((np.x - cen.x) / (rad.x * rad.x), (np.y - cen.y) / (rad.y * rad.y), (np.z - cen.z) / (rad.z * rad.z)).normalized;
                if (normals != null && normals.Length == n0)
                {
                    var on = toRoot.MultiplyVector(normals[i]).normalized;
                    normals[i] = toMesh.MultiplyVector(Vector3.Slerp(on, g, wt)).normalized;
                }
                moved++;
            }

            var mesh = Object.Instantiate(src);
            mesh.name = src.name + "_clean";
            mesh.vertices = verts;
            if (normals != null && normals.Length == n0) mesh.normals = normals;
            mesh.RecalculateBounds();

            var meshPath = MeshPathFor(fbxPath);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, meshPath);
            EditorUtility.SetDirty(mesh);

            var result = new Result { mesh = mesh, movedVertices = moved };

            // テクスチャ：顔の正面の三角形を肌の色で塗る
            if (!string.IsNullOrEmpty(texPath) && File.Exists(texPath))
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(texPath));
                var uv = src.uv;
                var tris = src.triangles;
                var paint = new List<int>();
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    if (w[a] < 0.6f || w[b] < 0.6f || w[c] < 0.6f) continue;
                    var nrm = Vector3.Cross(p[b] - p[a], p[c] - p[a]).normalized;
                    if (Mathf.Abs(nrm.z) < PaintFacing) continue;   // 巻き方向によらず、正面を向く三角形だけ
                    paint.Add(t);
                }
                // 肌の色：塗る三角形の中心の色の中央値
                var rs = new List<float>(); var gs = new List<float>(); var bs = new List<float>();
                foreach (var t in paint)
                {
                    var cuv = (uv[tris[t]] + uv[tris[t + 1]] + uv[tris[t + 2]]) / 3f;
                    var col = tex.GetPixelBilinear(cuv.x, cuv.y);
                    rs.Add(col.r); gs.Add(col.g); bs.Add(col.b);
                }
                if (paint.Count > 0)
                {
                    var skin = new Color(Median(rs), Median(gs), Median(bs), 1f);
                    int W = tex.width, H = tex.height;
                    var px = tex.GetPixels32();
                    Color32 sk = skin;
                    foreach (var t in paint)
                    {
                        var A = Vector2.Scale(uv[tris[t]], new Vector2(W, H));
                        var B = Vector2.Scale(uv[tris[t + 1]], new Vector2(W, H));
                        var C = Vector2.Scale(uv[tris[t + 2]], new Vector2(W, H));
                        FillTriangle(px, W, H, A, B, C, sk, 1.5f);
                    }
                    tex.SetPixels32(px);
                    tex.Apply();
                    result.paintedTriangles = paint.Count;
                    Debug.Log($"[FaceCleaner] 肌の色 {skin}");
                }
                var outPath = TexturePathFor(texPath);
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(outPath);
                result.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        static bool FitHead(Vector3[] p, bool[] isHead, out Vector3 cen, out Vector3 rad, out float minY, out float span, string how)
        {
            cen = Vector3.zero; rad = Vector3.one; minY = 0; span = 1;
            float maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MaxValue * -1;
            minY = float.MaxValue;
            int count = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (!isHead[i]) continue;
                count++;
                minY = Mathf.Min(minY, p[i].y); maxY = Mathf.Max(maxY, p[i].y);
                minZ = Mathf.Min(minZ, p[i].z); maxZ = Mathf.Max(maxZ, p[i].z);
            }
            if (count < 50) { Debug.LogWarning($"[FaceCleaner] {how}：頭の頂点が少なすぎます（{count}）"); return false; }
            span = maxY - minY;
            float cz = (minZ + maxZ) * 0.5f;
            // 顔がどちら向きでも、凹凸の少ない後ろ半分で合わせる：顔は +Z とし、後ろ（z が小さい側）を使う
            // 数値を安定させるため、頭の中心を原点に寄せてから解く
            var o = new Vector3(0, (minY + maxY) * 0.5f, cz);
            var ata = new double[6, 6];
            var atb = new double[6];
            int used = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (!isHead[i] || p[i].z > cz) continue;
                var v = p[i] - o;
                double[] row = { v.x * v.x, v.y * v.y, v.z * v.z, v.x, v.y, v.z };
                for (int r = 0; r < 6; r++)
                {
                    atb[r] += row[r];
                    for (int c = 0; c < 6; c++) ata[r, c] += row[r] * row[c];
                }
                used++;
            }
            var co = Solve(ata, atb);
            if (co == null || co[0] <= 0 || co[1] <= 0 || co[2] <= 0)
            {
                Debug.LogWarning($"[FaceCleaner] {how}：形を割り出せません（頂点 {count}、使った頂点 {used}、係数 {(co == null ? "なし" : string.Join(",", co))}）");
                return false;
            }
            cen = o + new Vector3((float)(-co[3] / (2 * co[0])), (float)(-co[4] / (2 * co[1])), (float)(-co[5] / (2 * co[2])));
            double kk = 1 + co[3] * co[3] / (4 * co[0]) + co[4] * co[4] / (4 * co[1]) + co[5] * co[5] / (4 * co[2]);
            rad = new Vector3((float)System.Math.Sqrt(kk / co[0]), (float)System.Math.Sqrt(kk / co[1]), (float)System.Math.Sqrt(kk / co[2]));
            Debug.Log($"[FaceCleaner] {how}で頭を選びました（頂点 {count}）");
            return true;
        }

        static float Median(List<float> v) { v.Sort(); return v[v.Count / 2]; }

        // UV の三角形を塗る（margin ピクセルだけ外側まで塗って、継ぎ目のにじみを防ぐ）
        static void FillTriangle(Color32[] px, int W, int H, Vector2 a, Vector2 b, Vector2 c, Color32 col, float margin)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - margin));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + margin));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - margin));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + margin));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    if (DistToTriangle(q, a, b, c) <= margin) px[y * W + x] = col;
                }
        }

        static float DistToTriangle(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
        {
            float s1 = Cross(b - a, q - a), s2 = Cross(c - b, q - b), s3 = Cross(a - c, q - c);
            bool neg = s1 < 0 || s2 < 0 || s3 < 0, pos = s1 > 0 || s2 > 0 || s3 > 0;
            if (!(neg && pos)) return 0f;   // 中
            return Mathf.Min(DistToSeg(q, a, b), Mathf.Min(DistToSeg(q, b, c), DistToSeg(q, c, a)));
        }

        static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        static float DistToSeg(Vector2 q, Vector2 a, Vector2 b)
        {
            var ab = b - a; float l = ab.sqrMagnitude;
            float t = l > 0 ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / l) : 0;
            return (q - (a + ab * t)).magnitude;
        }

        static double[] Solve(double[,] m, double[] v)
        {
            int n = v.Length;
            var a = (double[,])m.Clone(); var b = (double[])v.Clone();
            for (int col = 0; col < n; col++)
            {
                int piv = col;
                for (int r = col + 1; r < n; r++) if (System.Math.Abs(a[r, col]) > System.Math.Abs(a[piv, col])) piv = r;
                if (System.Math.Abs(a[piv, col]) < 1e-12) return null;
                if (piv != col)
                {
                    for (int c = 0; c < n; c++) { var tmp = a[col, c]; a[col, c] = a[piv, c]; a[piv, c] = tmp; }
                    var tb = b[col]; b[col] = b[piv]; b[piv] = tb;
                }
                for (int r = 0; r < n; r++)
                {
                    if (r == col) continue;
                    double f = a[r, col] / a[col, col];
                    for (int c = col; c < n; c++) a[r, c] -= f * a[col, c];
                    b[r] -= f * b[col];
                }
            }
            var x = new double[n];
            for (int i = 0; i < n; i++) x[i] = b[i] / a[i, i];
            return x;
        }
    }
}
