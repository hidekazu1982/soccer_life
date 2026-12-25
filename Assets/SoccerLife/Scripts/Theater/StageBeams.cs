using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoccerLife.Theater
{
    /// <summary>
    /// 舞台のスポットライトの光のすじ（優勝の場面）。光を足すだけの透ける板で、物の明るさは変えない（明るさは TheaterSet.UseStageLights）。
    /// 初めはまん中（キャプテン）に集まり、喜び始めると外へ広がって、ゆっくりゆれる。
    /// </summary>
    public sealed class StageBeams : IDisposable
    {
        const float Top = 3.35f;         // 画面の上の外
        const float OpenSeconds = 0.8f;
        const int Rows = 12;
        const int Columns = 8;

        sealed class Beam
        {
            public Transform Body;
            public float Gather;  // まん中に集まるときの角度
            public float Spread;  // 広がったときの角度
            public float Phase;
        }

        static readonly Color Warm = new Color(1.00f, 0.93f, 0.74f, 1f);

        readonly List<Beam> _beams = new List<Beam>();
        readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        float _open;
        float _time;

        public StageBeams(Transform root, int layer)
        {
            var shader = Shader.Find("SoccerLife/TheaterBeam");
            if (shader == null)
            {
                Debug.LogWarning("[Theater] Shader SoccerLife/TheaterBeam が無いので、スポットライトのすじは出しません");
                return;
            }

            // 選手の後ろ・ボードの手前。人の後ろに回るので、顔にはかからない
            var back = NewMaterial(shader, Warm, 0.42f, false);
            var backMesh = NewBeamMesh(0.10f, 1.05f, 3.3f);
            for (int i = 0; i < 5; i++)
            {
                float x = -2.3f + 1.15f * i;
                AddBeam(root, layer, backMesh, back, new Vector3(x, Top, -1.13f), Angle(-x * 0.80f), Angle(x * 0.28f), i * 1.3f);
            }

            // まん中の後ろの丸い光
            var halo = NewObject(root, layer, NewBeamMesh(3f, 3f, 3f), NewMaterial(shader, Warm, 0.40f, true));
            halo.localPosition = new Vector3(0f, 2.55f, -1.12f);

            // 手前の左右から、うすく 2 本。顔が白くならない濃さにする
            var front = NewMaterial(shader, new Color(1.00f, 0.97f, 0.88f, 1f), 0.13f, false);
            var frontMesh = NewBeamMesh(0.12f, 1.5f, 3.6f);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -2.5f : 2.5f;
                float angle = Angle(-x * 0.75f);
                AddBeam(root, layer, frontMesh, front, new Vector3(x, Top, 0.75f), angle, angle, 2f + i * 2f);
            }

            Tick(0f, false);
        }

        /// <summary>横へ x だけ進んで、3 下がる向きの角度（度）。</summary>
        static float Angle(float x)
        {
            return Mathf.Atan2(x, 3f) * Mathf.Rad2Deg;
        }

        void AddBeam(Transform root, int layer, Mesh mesh, Material material, Vector3 position, float gather, float spread, float phase)
        {
            var body = NewObject(root, layer, mesh, material);
            body.localPosition = position;
            _beams.Add(new Beam { Body = body, Gather = gather, Spread = spread, Phase = phase });
        }

        static Transform NewObject(Transform root, int layer, Mesh mesh, Material material)
        {
            var go = new GameObject("StageBeam") { layer = layer };
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        Material NewMaterial(Shader shader, Color color, float strength, bool round)
        {
            var material = new Material(shader) { name = "theater_beam_mat", hideFlags = HideFlags.DontSave };
            material.SetColor("_Color", color);
            material.SetFloat("_Strength", strength);
            material.SetFloat("_Round", round ? 1f : 0f);
            _owned.Add(material);
            return material;
        }

        /// <summary>上の端が原点の、下へ広がる板。細かく分けて、台形でも光のむらがゆがまないようにする。</summary>
        Mesh NewBeamMesh(float topWidth, float bottomWidth, float length)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int j = 0; j <= Rows; j++)
            {
                float t = j / (float)Rows;
                float width = Mathf.Lerp(topWidth, bottomWidth, t);
                for (int i = 0; i <= Columns; i++)
                {
                    float s = i / (float)Columns;
                    verts.Add(new Vector3((s - 0.5f) * width, -length * t, 0f));
                    uvs.Add(new Vector2(s, t));
                    if (i == Columns || j == Rows) continue;
                    int a = j * (Columns + 1) + i;
                    int b = a + Columns + 1;
                    tris.Add(a);
                    tris.Add(a + 1);
                    tris.Add(b);
                    tris.Add(b);
                    tris.Add(a + 1);
                    tris.Add(b + 1);
                }
            }

            var mesh = new Mesh { name = "theater_beam", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            _owned.Add(mesh);
            return mesh;
        }

        public void Tick(float dt, bool open)
        {
            _time += dt;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, dt / OpenSeconds);
            float k = Mathf.SmoothStep(0f, 1f, _open);
            for (int i = 0; i < _beams.Count; i++)
            {
                var beam = _beams[i];
                if (beam.Body == null) continue;
                float sway = Mathf.Sin(_time * 0.9f + beam.Phase) * Mathf.Lerp(1.2f, 5f, k);
                beam.Body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(beam.Gather, beam.Spread, k) + sway);
            }
        }

        public void Dispose()
        {
            _beams.Clear();
            for (int i = 0; i < _owned.Count; i++)
            {
                if (_owned[i] == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(_owned[i]);
                else UnityEngine.Object.DestroyImmediate(_owned[i]);
            }

            _owned.Clear();
        }
    }
}
