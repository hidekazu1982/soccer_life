using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SoccerLife.Characters
{
    /// <summary>
    /// 負荷の確認用：3D キャラを指定の数だけ並べて走らせ、フレーム時間と描画の数を記録する。
    /// Bench45 シーンでだけ使う（ゲーム本編には置かない）。結果は resultPath（Assets からの相対）に書く。
    /// </summary>
    public class Bench45Runner : MonoBehaviour
    {
        public GameObject prefab;
        public int count = 45;
        public float spacing = 0.9f;
        public float warmupSeconds = 3f;
        public float measureSeconds = 10f;
        public string resultPath = "SoccerLife/Characters/_preview/bench45.txt";
        public bool quitWhenDone = true;
        [Tooltip("キャラのリアルタイムの影をやめ、足元に丸い影の板を置く")]
        public bool blobShadow = false;
        public float blobSize = 0.55f;

        readonly List<GameObject> _spawned = new List<GameObject>();

        IEnumerator Start()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;

            if (prefab == null) { Debug.LogError("[Bench45] prefab がありません"); yield break; }

            int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count * 1.8f)));
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)cols));
            for (int i = 0; i < count; i++)
            {
                int c = i % cols, r = i / cols;
                var pos = new Vector3((c - (cols - 1) * 0.5f) * spacing, 0, (r - (rows - 1) * 0.5f) * spacing);
                var go = Instantiate(prefab, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                go.name = "bench_" + i;
                var anim = go.GetComponent<Animator>();
                if (anim != null)
                {
                    anim.applyRootMotion = false;
                    anim.Update(Random.Range(0f, 1f));   // 走りのタイミングをずらす
                }
                _spawned.Add(go);
            }

            if (blobShadow)
            {
                yield return null;   // 髪と顔の子が作られてから
                var mat = MakeBlobMaterial();
                foreach (var go in _spawned) ApplyBlob(go, mat);
            }

            // カメラ：全員が入る斜め上から（メイン画面の見下ろしに近い角度）
            var cam = Camera.main;
            if (cam != null)
            {
                float w = cols * spacing, d = rows * spacing;
                float dist = Mathf.Max(w, d) * 1.1f + 2f;
                cam.transform.position = new Vector3(0, dist * 0.75f, -dist);
                cam.transform.LookAt(new Vector3(0, 0.5f, 0));
                cam.fieldOfView = 40f;
            }

            yield return new WaitForSecondsRealtime(warmupSeconds);

            var frames = new List<float>();
            long triSum = 0, batchSum = 0, setPassSum = 0;
            int statSamples = 0;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < measureSeconds)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
#if UNITY_EDITOR
                triSum += UnityEditor.UnityStats.triangles;
                batchSum += UnityEditor.UnityStats.batches;
                setPassSum += UnityEditor.UnityStats.setPassCalls;
                statSamples++;
#endif
            }

            frames.Sort();
            float avg = 0; foreach (var f in frames) avg += f; avg /= Mathf.Max(1, frames.Count);
            float p95 = frames.Count > 0 ? frames[Mathf.Min(frames.Count - 1, (int)(frames.Count * 0.95f))] : 0;
            float p99 = frames.Count > 0 ? frames[Mathf.Min(frames.Count - 1, (int)(frames.Count * 0.99f))] : 0;

            // キャラが持つ三角形・描画物の数を数える
            long charTris = 0; int renderers = 0; int skinned = 0;
            foreach (var go in _spawned)
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    renderers++;
                    Mesh m = null;
                    if (r is SkinnedMeshRenderer s) { m = s.sharedMesh; skinned++; }
                    else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                    if (m != null) charTris += m.triangles.Length / 3;
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"count={count}");
            sb.AppendLine($"blob_shadow={blobShadow}");
            sb.AppendLine($"frames={frames.Count}");
            sb.AppendLine($"avg_ms={avg:F2}");
            sb.AppendLine($"fps_avg={(avg > 0 ? 1000f / avg : 0):F1}");
            sb.AppendLine($"p95_ms={p95:F2}");
            sb.AppendLine($"p99_ms={p99:F2}");
            sb.AppendLine($"char_triangles={charTris}");
            sb.AppendLine($"char_renderers={renderers}");
            sb.AppendLine($"char_skinned={skinned}");
            if (statSamples > 0)
            {
                sb.AppendLine($"scene_triangles_avg={triSum / statSamples}");
                sb.AppendLine($"batches_avg={batchSum / statSamples}");
                sb.AppendLine($"setpass_avg={setPassSum / statSamples}");
            }
            sb.AppendLine($"device={SystemInfo.deviceModel} / {SystemInfo.graphicsDeviceName} / {SystemInfo.processorType}");
            sb.AppendLine($"editor={Application.isEditor}");

            var path = Path.Combine(Application.isEditor ? Application.dataPath : Application.persistentDataPath, resultPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, sb.ToString());
            Debug.Log("[Bench45] " + sb.ToString().Replace("\n", " "));

#if UNITY_EDITOR
            if (quitWhenDone) UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        Material MakeBlobMaterial()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BlobShadow" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1 - Mathf.SmoothStep(0.55f, 1f, d)) * 0.45f;
                    px[y * N + x] = new Color32(0, 0, 0, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            // Sprites/Default は必ずビルドに入り、テクスチャの透明度をそのまま使える
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Unlit/Transparent");
            var m = new Material(sh) { mainTexture = tex, name = "M_BlobShadow" };
            m.renderQueue = 2999;
            return m;
        }

        void ApplyBlob(GameObject go, Material mat)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = q.GetComponent<Collider>(); if (col != null) Destroy(col);
            q.name = "BlobShadow";
            q.transform.SetParent(go.transform, false);
            q.transform.localPosition = new Vector3(0, 0.01f, 0);
            q.transform.localRotation = Quaternion.Euler(90, 0, 0);
            q.transform.localScale = Vector3.one * blobSize;
            var qr = q.GetComponent<MeshRenderer>();
            qr.sharedMaterial = mat;
            qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            qr.receiveShadows = false;
        }
    }
}
