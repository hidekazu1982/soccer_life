using System;
using System.Collections.Generic;
using SoccerClub.World;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 試合（3D）の舞台：ピッチ・ゴール・観客席・観客・看板を並べ、専用カメラで RenderTexture に描く。
    /// 1 ＝ 2 頭身キャラの背の高さ（実物の 1m ＝ 0.4）。原点＝センターマーク、X＝ゴール方向、Z＝奥、Y＝上。
    /// 今は開発ビルドの確認用。試合の本番でも、この舞台をそのまま使えるように画面の操作とは分けてある。
    /// </summary>
    public sealed partial class MatchPitchStage : IDisposable
    {
        // 寸法（build_pitch.py と同じ値。選手とボールの位置を決めるときに使う）
        public const float HalfLength = 21f;
        public const float HalfWidth = 13.6f;
        public const float PenaltyAreaDepth = 6.6f;
        public const float PenaltySpotX = 16.6f;
        public const float GoalWidth = 4.4f;
        public const float GoalHeight = 1.7f;
        public const float BallRadius = 0.11f;

        const int Layer = AdvStage.AdvLayer;     // 29。劇・劇のキャラ確認とは同時に開かない
        const int RenderWidth = 1920;
        const int RenderHeight = 1080;
        const string Root = "Match3D/";
        const float ShadowRange = 75f;
        const float GoalShowSeconds = 4.5f;
        const float BallFlySeconds = 0.42f;

        public enum View { AttackRight, AttackLeft, GoalClose, Wide }
        public static readonly string[] ViewNames = { "試合（右へ攻める）", "試合（左へ攻める）", "ゴールの寄り", "全体" };

        // 位置・注視点・縦の画角。左へ攻めるときは X を反転する
        static readonly Vector3[] ViewPos = { new Vector3(15.2f, 4.3f, -15.2f), new Vector3(-15.2f, 4.3f, -15.2f), new Vector3(16f, 2.6f, -6.6f), new Vector3(0f, 33f, -46f) };
        static readonly Vector3[] ViewLook = { new Vector3(17f, 1.25f, 0.2f), new Vector3(-17f, 1.25f, 0.2f), new Vector3(21.4f, 0.85f, 0f), new Vector3(0f, 0f, 1.5f) };
        static readonly float[] ViewFov = { 30f, 30f, 30f, 36f };

        // 見本の選手（右へ攻めるとき。x, z, 向きの x, 向きの z, 0＝攻め 1＝守り）
        static readonly float[,] CastSpots =
        {
            { 14.2f, -0.6f, 1f, 0.35f, 0f }, { 11.6f, 1.6f, 1f, 0f, 0f }, { 10.2f, -2.6f, 1f, 0.2f, 0f },
            { 16.3f, 0.5f, -1f, -0.35f, 1f }, { 17.3f, -2.4f, -1f, 0.3f, 1f }, { 20.4f, 0f, -1f, -0.15f, 1f },
        };
        static readonly string[] CastHair = { "w05", "m03", "w01", "m05", "w08", "m03" };

        static readonly Dictionary<string, Color> FixedColors = new Dictionary<string, Color>
        {
            // sRGB の値をそのまま入れる（プロジェクトは Gamma。FBX の色はリニアで濃く見えるので使わない）
            { "pitch_grass_a", Hex(0xA3CF6B) }, { "pitch_grass_b", Hex(0x92C25F) }, { "pitch_apron", Hex(0x84B556) },
            { "pitch_line", Hex(0xFBFBF4) }, { "goal_post", Color.white }, { "goal_net", Color.white },
            { "flag_pole", Hex(0xF4F4EE) }, { "flag_cloth", Hex(0xF2C230) },
            { "stand_concrete", Hex(0xC9CDD2) }, { "stand_dark", Hex(0x6E7680) }, { "stand_roof", Hex(0xEEF1F4) },
            { "ad_board", Color.white }, { "ad_back", Hex(0x59616B) },
        };

        readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        readonly List<AdvCharacter> _cast = new List<AdvCharacter>();
        readonly List<Transform> _castShadows = new List<Transform>();
        readonly int _homeEmblem;
        readonly int _awayEmblem;
        readonly bool _awaySwap;      // 両クラブの色が近いので、アウェイはシャツとパンツの色を入れ替える
        readonly bool _samplePlayers;

        GameObject _root;
        Camera _cam;
        Light _light;
        RenderTexture _rt;
        Transform _ball;
        SkinnedMeshRenderer _netRight;
        SkinnedMeshRenderer _netLeft;
        Texture2D _grass;
        View _view = View.AttackRight;
        bool _castVisible = true;
        float _goalTime = -1f;
        bool _disposed;

        public bool IsOpen => !_disposed && _root != null;
        public RenderTexture Texture => _rt;
        public View CurrentView => _view;
        public bool CastVisible => _castVisible;
        public float Fill { get; private set; } = 0.95f;
        bool AttackLeft => _view == View.AttackLeft;

        /// <summary>awayEmblem が 0 のときは、確認用に色が離れたクラブを選ぶ。</summary>
        /// <param name="samplePlayers">確認画面で立たせる見本の選手 6 人を作るか。本番の試合では作らない。</param>
        public MatchPitchStage(int homeEmblem, int awayEmblem = 0, bool samplePlayers = true)
        {
            _homeEmblem = homeEmblem;
            _awayEmblem = awayEmblem > 0 ? awayEmblem : FindContrastingClub(homeEmblem);

            _awaySwap = NeedsAwaySwap(_homeEmblem, _awayEmblem);
            _samplePlayers = samplePlayers;

            _root = new GameObject("MatchPitchStageRoot");
            UnityEngine.Object.DontDestroyOnLoad(_root);
            // メイン画面の 3D（原点付近）と劇（x=1000）から離して置く
            _root.transform.position = new Vector3(2000f, 0f, 0f);

            _grass = LoadTexture("pitch_grass");
            Place("match_pitch");
            Place("match_stand");
            _netRight = FindNet("goal_right_net");
            _netLeft = FindNet("goal_left_net");
            BuildBall();
            BuildCast();
            SetupCameraAndLight();
            SetFill(Fill);
            SetView(View.AttackRight);
        }

        // ---- 読み込みと材質 ----

        Texture2D LoadTexture(string name)
        {
            var t = Resources.Load<Texture2D>(Root + name);
            if (t == null) Debug.LogError("[Match3D] Resources/" + Root + name + " がありません");
            return t;
        }

        void Place(string name)
        {
            var prefab = Resources.Load<GameObject>(Root + name);
            if (prefab == null)
            {
                Debug.LogError("[Match3D] Resources/" + Root + name + " がありません");
                return;
            }
            var go = UnityEngine.Object.Instantiate(prefab, _root.transform, false);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            // FBX インポート時に子ノードへ Y=180° が付くため、ルート側で打ち消して設計どおり（右ゴール +X・奥スタンド +Z）に合わせる
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            SetLayer(go.transform);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = MaterialFor(mats[i] != null ? mats[i].name : "");
                r.sharedMaterials = mats;
                // 影を落とすのはゴールの枠と旗だけ。屋根の影が観客席とピッチにかかるのも防ぐ
                bool casts = r.name.EndsWith("_frame") || r.name == "corner_flags" || r.name == "match_ads";
                r.shadowCastingMode = casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = r.name == "pitch_ground";
            }
        }

        Material MaterialFor(string sourceName)
        {
            string key = sourceName.Replace(" (Instance)", "").Trim();
            if (_mats.TryGetValue(key, out var made)) return made;

            string shaderName = "SoccerLife/Diorama";
            if (key == "goal_net") shaderName = "Sprites/Default";
            else if (key.StartsWith("crowd_")) shaderName = "SoccerLife/MatchCrowd";
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[Match3D] Shader " + shaderName + " がありません");
                shader = Shader.Find("Sprites/Default");
            }
            var m = new Material(shader) { name = "m3d_" + key };
            _owned.Add(m);
            _mats[key] = m;

            if (key == "crowd_home" || key == "crowd_away")
            {
                m.mainTexture = LoadTexture("match_crowd");
                m.SetTexture("_MaskTex", LoadTexture("match_crowd_mask"));
                m.SetColor("_ClubColor", ClubColor(key == "crowd_home" ? _homeEmblem : _awayEmblem));
                return m;
            }
            if (key == "stand_seat" || key == "stand_club1") m.color = ClubColor(_homeEmblem);
            else if (FixedColors.TryGetValue(key, out var c)) m.color = c;
            else Debug.LogError("[Match3D] 知らない材質の名前です：「" + key + "」（FBX の材質の読み込み設定を確かめてください）");

            if (key == "pitch_grass_a" || key == "pitch_grass_b" || key == "pitch_apron") m.mainTexture = _grass;
            else if (key == "goal_net") m.mainTexture = LoadTexture("goal_net");
            else if (key == "ad_board") m.mainTexture = LoadTexture("ad_board");
            return m;
        }

        SkinnedMeshRenderer FindNet(string name)
        {
            foreach (var r in _root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == name) return r;
            Debug.LogError("[Match3D] ネット " + name + " のブレンドシェイプがありません（Import BlendShapes を確かめてください）");
            return null;
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        static Color ClubColor(int emblem)
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return new Color(0.18f, 0.38f, 0.79f, 1f);
            return Hex(clubs[Mathf.Clamp(emblem - 1, 0, clubs.Length - 1)].Color1st);
        }

        /// <summary>確認用の相手：自分のクラブといちばん色が離れたクラブ（1〜20）。</summary>
        static int FindContrastingClub(int home)
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return 1;
            Color h = ClubColor(home);
            int best = 1;
            float far = -1f;
            for (int i = 1; i <= clubs.Length; i++)
            {
                Color c = ClubColor(i);
                float d = (c.r - h.r) * (c.r - h.r) + (c.g - h.g) * (c.g - h.g) + (c.b - h.b) * (c.b - h.b);
                if (d <= far) continue;
                far = d;
                best = i;
            }
            return best;
        }

        // ---- ボールと見本の選手 ----

        // CreatePrimitive は端末のビルドで Collider のエラーが出るので使わず、形を自分で作る
        void BuildBall()
        {
            const int lon = 20, lat = 12;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int y = 0; y <= lat; y++)
                for (int x = 0; x <= lon; x++)
                {
                    float a = Mathf.PI * y / lat, b = 2f * Mathf.PI * x / lon;
                    v.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)));
                }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int i = y * (lon + 1) + x;
                    t.Add(i); t.Add(i + 1); t.Add(i + lon + 1);
                    t.Add(i + 1); t.Add(i + lon + 2); t.Add(i + lon + 1);
                }
            var mesh = new Mesh { name = "m3d_ball" };
            mesh.SetVertices(v);
            mesh.SetNormals(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            _owned.Add(mesh);

            var shader = Shader.Find("SoccerLife/Diorama");
            var mat = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { name = "m3d_ball", color = new Color(0.97f, 0.97f, 0.97f, 1f) };
            _owned.Add(mat);
            _ball = NewMeshObject("ball", mesh, mat, true);
            _ball.localScale = Vector3.one * BallRadius;
        }

        void BuildCast()
        {
            var quad = new Mesh { name = "m3d_shadow_quad" };
            quad.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            _owned.Add(quad);
            var shader = Shader.Find("SoccerLife/TheaterBlobShadow");
            Material shadow = null;
            if (shader != null)
            {
                shadow = new Material(shader) { name = "m3d_blob_shadow" };
                _owned.Add(shadow);
            }

            if (!_samplePlayers)
            {
                // 影の形と材質の見本（NewBlobShadow が写す）だけ作っておく
                if (shadow == null) return;
                var template = NewMeshObject("cast_shadow", quad, shadow, false);
                template.localScale = new Vector3(0.72f, 1f, 0.52f);
                template.gameObject.SetActive(false);
                _castShadows.Add(template);
                return;
            }

            for (int i = 0; i < CastSpots.GetLength(0); i++)
            {
                var ch = new AdvCharacter(Layer, _root.transform, CastHair[i]);
                ch.SetHairColor(AdvCharacter.HairPresetColors[i % AdvCharacter.HairPresetColors.Length]);
                ch.SetFace(AdvLook.FaceFor("見本" + i, System.Array.IndexOf(AdvCharacter.MaleHairStyles, CastHair[i]) >= 0));
                bool home = CastSpots[i, 4] < 0.5f;
                ch.ApplyClubColor(home ? _homeEmblem : _awayEmblem, !home && _awaySwap);
                _cast.Add(ch);
                if (shadow == null) continue;
                var s = NewMeshObject("cast_shadow", quad, shadow, false);
                s.localScale = new Vector3(0.72f, 1f, 0.52f);
                _castShadows.Add(s);
            }
        }

        Transform NewMeshObject(string name, Mesh mesh, Material mat, bool castShadow)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(_root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        void PlaceCast()
        {
            float side = AttackLeft ? -1f : 1f;
            for (int i = 0; i < _cast.Count; i++)
            {
                var p = new Vector3(CastSpots[i, 0] * side, 0f, CastSpots[i, 1]);
                _cast[i].SetLocalPosition(p);
                _cast[i].SetYaw(Mathf.Atan2(CastSpots[i, 2] * side, CastSpots[i, 3]) * Mathf.Rad2Deg);
                _cast[i].SetVisible(_castVisible && !MotionPlaying);
                if (i >= _castShadows.Count) continue;
                _castShadows[i].localPosition = p + Vector3.up * 0.012f;
                _castShadows[i].gameObject.SetActive(_castVisible && !MotionPlaying);
            }
        }

        // ---- カメラと光 ----

        void SetupCameraAndLight()
        {
            var cgo = new GameObject("MatchPitchCamera");
            cgo.transform.SetParent(_root.transform, false);
            _cam = cgo.AddComponent<Camera>();
            _cam.enabled = false;
            _cam.nearClipPlane = 0.5f;
            _cam.farClipPlane = 120f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.64f, 0.81f, 0.94f, 1f);
            _cam.cullingMask = 1 << Layer;
            _cam.allowHDR = false;
            _cam.allowMSAA = true;
            foreach (var c in Camera.allCameras)
                if (c != _cam) c.cullingMask &= ~(1 << Layer);

            var lgo = new GameObject("MatchPitchLight");
            lgo.transform.SetParent(_root.transform, false);
            _light = lgo.AddComponent<Light>();
            _light.type = LightType.Directional;
            _light.cullingMask = 1 << Layer;
            _light.intensity = 0.92f;
            _light.color = new Color(1f, 0.98f, 0.93f, 1f);
            _light.shadows = LightShadows.Soft;
            _light.shadowStrength = 1f;
            _light.shadowBias = 0.05f;
            _light.shadowNormalBias = 0.3f;
            lgo.transform.rotation = Quaternion.LookRotation(new Vector3(0.45f, -1.4f, 0.45f).normalized, Vector3.up);
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l != _light) l.cullingMask &= ~(1 << Layer);

            _rt = new RenderTexture(RenderWidth, RenderHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "MatchPitch_RT",
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.aspect = RenderWidth / (float)RenderHeight;
        }

        // ---- 操作 ----

        public void SetView(View view)
        {
            StopMotion();
            _view = view;
            int i = (int)view;
            _cam.transform.localPosition = ViewPos[i];
            _cam.transform.LookAt(_root.transform.TransformPoint(ViewLook[i]), Vector3.up);
            _cam.fieldOfView = ViewFov[i];
            PlaceCast();
            StopGoal();
        }

        public void SetCastVisible(bool visible)
        {
            _castVisible = visible;
            PlaceCast();
        }

        /// <summary>席の埋まり具合（0〜1）。試合では収容率をそのまま入れる。</summary>
        public void SetFill(float fill)
        {
            Fill = Mathf.Clamp01(fill);
            foreach (var kv in _mats)
                if (kv.Key.StartsWith("crowd_")) kv.Value.SetFloat("_Fill", Fill);
        }

        /// <summary>ゴールの演出：ボールがネットに入り、ネットがふくらんで揺れ、自分のクラブの観客が盛り上がる。</summary>
        public void PlayGoal()
        {
            if (MotionPlaying) SetView(_view);
            StopGoal();
            _goalTime = 0f;
        }

        void StopGoal()
        {
            _goalTime = -1f;
            SetNet(_netRight, 0f);
            SetNet(_netLeft, 0f);
            SetCheer(0f);
            float side = AttackLeft ? -1f : 1f;
            _ball.localPosition = new Vector3(14.75f * side, BallRadius, -0.85f);
        }

        void SetCheer(float amount)
        {
            if (_mats.TryGetValue("crowd_home", out var m)) m.SetFloat("_Cheer", amount);
        }

        static void SetNet(SkinnedMeshRenderer net, float weight)
        {
            if (net == null || net.sharedMesh == null) return;
            for (int i = 0; i < net.sharedMesh.blendShapeCount; i++)
                net.SetBlendShapeWeight(i, net.sharedMesh.GetBlendShapeName(i).EndsWith("bulge_near") ? weight : 0f);
        }

        void TickGoal(float dt)
        {
            if (_goalTime < 0f) return;
            _goalTime += dt;
            if (_goalTime >= GoalShowSeconds)
            {
                StopGoal();
                return;
            }
            float side = AttackLeft ? -1f : 1f;
            var from = new Vector3(14.75f, BallRadius, -0.85f);
            var hit = new Vector3(22.05f, 0.95f, -1.35f);
            Vector3 p;
            if (_goalTime < BallFlySeconds)
            {
                float k = _goalTime / BallFlySeconds;
                p = Vector3.Lerp(from, hit, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
            }
            else
            {
                float s = _goalTime - BallFlySeconds;
                float push = Mathf.Clamp01(s / 0.07f) * Mathf.Exp(-2.4f * s) * (0.68f + 0.32f * Mathf.Cos(13f * s));
                SetNet(AttackLeft ? _netLeft : _netRight, 100f * push);
                SetCheer(0.85f * Mathf.Clamp01(s / 0.25f) * Mathf.Clamp01((GoalShowSeconds - _goalTime) / 0.8f));
                // ふくらんだネットに押され、そのあと真下へ落ちる
                float fall = Mathf.Max(0f, s - 0.10f);
                p = hit + new Vector3(0.30f * push, -4.0f * fall * fall, 0f);
                p.y = Mathf.Max(BallRadius, p.y);
            }
            p.x *= side;
            _ball.localPosition = p;
        }

        public void TickAndRender(float dt)
        {
            if (!IsOpen) return;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            if (_castVisible && !MotionPlaying)
                foreach (var c in _cast) c.Tick(dt);
            TickGoal(dt);
            TickMotion(dt);

            // 影と環境光の設定は描く間だけ変え、ほかの画面に影響させない
            var mode = RenderSettings.ambientMode;
            var ambient = RenderSettings.ambientLight;
            float distance = QualitySettings.shadowDistance;
            int cascades = QualitySettings.shadowCascades;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.38f, 0.42f, 1f);
            QualitySettings.shadowDistance = _view == View.Wide ? ShadowRange : 40f;
            QualitySettings.shadowCascades = 1;
            _cam.Render();
            QualitySettings.shadowDistance = distance;
            QualitySettings.shadowCascades = cascades;
            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientMode = mode;
        }

        void SetLayer(Transform t)
        {
            t.gameObject.layer = Layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DisposeMotion();
            foreach (var c in _cast) c.Dispose();
            _cast.Clear();
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null)
            {
                _rt.Release();
                UnityEngine.Object.Destroy(_rt);
                _rt = null;
            }
            if (_root != null)
            {
                _root.SetActive(false);
                UnityEngine.Object.Destroy(_root);
            }
            _root = null;
            foreach (var o in _owned) if (o != null) UnityEngine.Object.Destroy(o);
            _owned.Clear();
            _mats.Clear();
        }
    }
}
