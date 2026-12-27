using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Theater
{
    public enum TheaterTimeOfDay
    {
        Day = 0,
        Evening = 1,
        Night = 2,
    }

    /// <summary>
    /// 3D 劇の舞台（TheaterSets.csv から組み立てる背景・地面・物・丸影・専用カメラ・専用ライト・RenderTexture）。
    /// 絵の高さは 1080 で、横は画面と同じ縦横比（16:9 より横長の画面では、縦に見える広さはそのままで横だけ広く見える）。
    /// レイヤー 29 を使用し、メイン画面の 3D（レイヤー 30）のカメラ・光・影設定には影響しない。
    /// </summary>
    public sealed class TheaterSet : IDisposable
    {
        public const int TheaterLayer = AdvStage.AdvLayer; // 29（AdvStage とは同時に開かない）
        public const int RenderWidth = 1920;
        public const int RenderHeight = 1080;
        const string SetsCsvPath = "Theater/TheaterSets";
        const string ResourcePrefix = "Theater/";
        const float BaseAspect = (float)RenderWidth / RenderHeight;
        const float BackdropEdge = 0.02f; // 背景の端が画面に入らないように残す幅（m）

        const float GroundWidth = 22f;
        const float GroundDepth = 16f;

        // Blender 試作の太陽と同じ向き
        static readonly Vector3 SunTravelDir = new Vector3(-0.627f, -0.643f, -0.439f).normalized;
        static readonly Color GrassColor = new Color(163f / 255f, 200f / 255f, 120f / 255f, 1f);

        public struct SpotDef
        {
            public string Name;
            public Vector3 Position;
            public float Yaw;
        }

        public struct SeatDef
        {
            public string GroupName;
            public string FullName;
            public Vector3 Position;
            public float Yaw;
            // ベンチやイスの席：座る前と立った後に足を置く、席の手前の場所（seat_front の行があるときだけ）
            public bool HasFront;
            public Vector3 Front;
            public float FrontYaw;
        }

        struct BackgroundDef
        {
            public Vector3 Position;
            public float Width;
            public string Asset;
        }

        struct PropDef
        {
            public string Name;
            public Vector3 Position;
            public float Yaw;
            public float Scale;   // 横幅の倍率
            public float ScaleY;  // 高さの倍率（CSV の 10 列目。空なら Scale と同じ）
            public float ScaleZ;  // 奥行きの倍率（CSV の 11 列目。空なら Scale と同じ）
            public string Asset;
        }

        readonly Dictionary<string, BackgroundDef> _backgrounds = new Dictionary<string, BackgroundDef>();
        readonly List<PropDef> _props = new List<PropDef>();
        readonly Dictionary<string, SpotDef> _spots = new Dictionary<string, SpotDef>();
        readonly Dictionary<string, List<SeatDef>> _seatGroups = new Dictionary<string, List<SeatDef>>();
        string _groundAsset = "";
        float _groundTile = 4f;
        bool _indoor;
        bool _stageLights;
        string _fixedLight = ""; // light_fixed の行。時間帯を変えても光を変えない（「昼」か「水中」）
        readonly Dictionary<string, Vector3> _wings = new Dictionary<string, Vector3>();
        readonly List<Material> _ownedMaterials = new List<Material>();
        readonly List<Transform> _actorShadows = new List<Transform>();

        Vector3 _baseCamPos = new Vector3(0f, 1.35f, 7.6f);
        Vector3 _baseCamTarget = new Vector3(0f, 0.82f, 0f);
        float _baseCamFov = 19f;
        Vector2 _baseCamShift = Vector2.zero;

        Vector3 _camFromPos;
        Vector3 _camFromTarget;
        Vector3 _camToPos;
        Vector3 _camToTarget;
        float _camLerpTime = 1f;
        float _camLerpDuration = 0.5f;

        GameObject _stageRoot;
        Camera _cam;
        Light _light;
        RenderTexture _rt;
        float _maxAspect = BaseAspect; // 背景の左右の端が見えない、いちばん横長の縦横比
        Mesh _sharedQuadMesh;
        GameObject _backdropGo;
        Material _backdropMat;
        Material _groundMat;
        Material _shadowMat;
        Material _lanternMat;
        Material _lanternGlowMat;
        GameObject _lanternGlowGo;
        readonly List<Material> _propMats = new List<Material>();
        readonly Dictionary<string, Material> _spawnedMats = new Dictionary<string, Material>(); // SpawnProp で足した物。同じ物は材質を使い回す
        // 名前が _glow で終わる物（街灯の明かりなど）。光の影響を受けず、夜も明るいまま描く
        readonly List<Material> _glowMats = new List<Material>();
        TheaterTimeOfDay _timeOfDay = TheaterTimeOfDay.Day;
        bool _disposed;

        public Transform Root => _stageRoot != null ? _stageRoot.transform : null;
        public Camera Camera => _cam;
        public RenderTexture Texture => _rt;

        /// <summary>絵を描く場所（1920×1080 の座標）。横長の画面では左右にはみ出す。</summary>
        public Rect ViewRect1920
        {
            get
            {
                float width = _cam != null ? RenderHeight * _cam.aspect : RenderWidth;
                return new Rect((RenderWidth - width) * 0.5f, 0f, width, RenderHeight);
            }
        }

        public TheaterTimeOfDay TimeOfDay => _timeOfDay;
        public bool IsOpen => !_disposed && _stageRoot != null;
        public bool IsCameraMoving => _camLerpTime < _camLerpDuration;

        public TheaterSet(string setName)
        {
            LoadSetsCsv(setName);

            _stageRoot = new GameObject("TheaterStageRoot");
            if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(_stageRoot);
            _stageRoot.transform.position = new Vector3(2000f, 0f, 0f);

            SetupCameraAndLight();
            BuildBackdropAndGround();
            BuildProps();
            SetTimeOfDay(TheaterTimeOfDay.Day);
            SnapCamera(_baseCamPos, _baseCamTarget);
        }

        void LoadSetsCsv(string targetSet)
        {
            var asset = Resources.Load<TextAsset>(SetsCsvPath);
            if (asset == null)
            {
                Debug.LogError("[Theater] Resources/" + SetsCsvPath + ".csv がありません");
                return;
            }
            var lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var cols = line.Split(',');
                if (cols.Length < 9) continue;
                if (cols[0].Trim() != targetSet) continue;

                string type = cols[1].Trim();
                string name = cols[2].Trim();
                float x = ParseFloat(cols[3], 0f);
                float y = ParseFloat(cols[4], 0f);
                float z = ParseFloat(cols[5], 0f);
                float yaw = ParseFloat(cols[6], 0f);
                float scale = ParseFloat(cols[7], 1f);
                string res = cols[8].Trim();
                var pos = new Vector3(x, y, z);

                switch (type)
                {
                    case "camera":
                        if (name == "基本")
                        {
                            _baseCamPos = pos;
                            if (scale > 1f) _baseCamFov = scale;
                        }
                        break;
                    case "camera_target":
                        if (name == "基本") _baseCamTarget = pos;
                        break;
                    case "camera_shift":
                        if (name == "基本") _baseCamShift = new Vector2(x, y);
                        break;
                    case "background":
                        _backgrounds[name] = new BackgroundDef { Position = pos, Width = scale > 0.1f ? scale : 13f, Asset = res };
                        break;
                    case "prop":
                        float propScale = scale > 0.001f ? scale : 1f;
                        float propScaleY = cols.Length > 9 ? ParseFloat(cols[9], propScale) : propScale;
                        float propScaleZ = cols.Length > 10 ? ParseFloat(cols[10], propScale) : propScale;
                        _props.Add(new PropDef { Name = name, Position = pos, Yaw = yaw, Scale = propScale, ScaleY = propScaleY, ScaleZ = propScaleZ, Asset = res });
                        break;
                    case "spot":
                        _spots[name] = new SpotDef { Name = name, Position = pos, Yaw = yaw };
                        break;
                    case "seat":
                        string group = name;
                        int slash = name.IndexOf('/');
                        if (slash > 0) group = name.Substring(0, slash);
                        if (!_seatGroups.TryGetValue(group, out var list))
                        {
                            list = new List<SeatDef>();
                            _seatGroups[group] = list;
                        }
                        list.Add(new SeatDef { GroupName = group, FullName = name, Position = pos, Yaw = yaw });
                        break;
                    case "seat_front":
                        ApplySeatFront(name, pos, yaw);
                        break;
                    case "ground":
                        _groundAsset = res;
                        _groundTile = scale > 0.1f ? scale : 4f;
                        break;
                    case "indoor":
                        _indoor = true;
                        break;
                    case "light_fixed":
                        _fixedLight = name;
                        break;
                    case "wing":
                        _wings[name] = pos;
                        break;
                }
            }
        }

        // seat_front の行は、同じ名前の seat の行より下に書く
        void ApplySeatFront(string fullName, Vector3 pos, float yaw)
        {
            foreach (var list in _seatGroups.Values)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].FullName != fullName) continue;
                    var seat = list[i];
                    seat.HasFront = true;
                    seat.Front = new Vector3(pos.x, 0f, pos.z);
                    seat.FrontYaw = yaw;
                    list[i] = seat;
                    return;
                }
            }
            Debug.LogWarning("[Theater] seat_front に合う席がありません: " + fullName);
        }

        static float ParseFloat(string s, float fallback)
        {
            if (string.IsNullOrWhiteSpace(s)) return fallback;
            return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }

        void SetupCameraAndLight()
        {
            var cgo = new GameObject("TheaterCamera");
            cgo.transform.SetParent(_stageRoot.transform, false);
            _cam = cgo.AddComponent<Camera>();
            _cam.enabled = false;
            _cam.orthographic = false;
            _cam.fieldOfView = _baseCamFov;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 40f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.55f, 0.72f, 0.90f, 1f);
            _cam.cullingMask = 1 << TheaterLayer;
            _cam.allowHDR = false;
            _cam.allowMSAA = true;

            foreach (var c in Camera.allCameras)
                if (c != _cam) c.cullingMask &= ~(1 << TheaterLayer);

            var lgo = new GameObject("TheaterLight");
            lgo.transform.SetParent(_stageRoot.transform, false);
            _light = lgo.AddComponent<Light>();
            _light.type = LightType.Directional;
            _light.shadows = LightShadows.None;
            _light.cullingMask = 1 << TheaterLayer;
            _light.intensity = 1.0f;
            _light.color = Color.white;
            lgo.transform.rotation = Quaternion.LookRotation(SunTravelDir, Vector3.up);

            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l != _light) l.cullingMask &= ~(1 << TheaterLayer);

            _maxAspect = WidestAspect();
            FitScreen();
        }

        /// <summary>
        /// 基本のカメラで、背景の左右の端が見えない、いちばん横長の縦横比。
        /// 背景は床と接する y=0 がいちばん遠く、いちばん広く見えるので、そこで決める。
        /// </summary>
        float WidestAspect()
        {
            Vector3 forward = (_baseCamTarget - _baseCamPos).normalized;
            float tan = Mathf.Tan(_baseCamFov * 0.5f * Mathf.Deg2Rad);
            float widest = float.MaxValue;
            foreach (var bg in _backgrounds.Values)
            {
                float distance = Vector3.Dot(new Vector3(_baseCamPos.x, 0f, bg.Position.z) - _baseCamPos, forward);
                float half = bg.Width * 0.5f - Mathf.Abs(bg.Position.x - _baseCamPos.x) - BackdropEdge;
                if (distance > 0.01f) widest = Mathf.Min(widest, half / (distance * tan));
            }

            return widest < float.MaxValue ? Mathf.Max(BaseAspect, widest) : BaseAspect;
        }

        /// <summary>絵の横幅を、今の画面の縦横比に合わせる（16:9 より縦長の画面では 16:9 のまま）。</summary>
        void FitScreen()
        {
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : BaseAspect;
            int width = Mathf.RoundToInt(RenderHeight * Mathf.Clamp(aspect, BaseAspect, _maxAspect));
            if (_rt != null && _rt.width == width) return;
            ReleaseTexture();
            // 24bit 深度（ステンシル付き：前髪輪郭線の OUTLINE_OUTER に必要）
            _rt = new RenderTexture(width, RenderHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "TheaterStage_RT",
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.aspect = (float)width / RenderHeight;
            ApplyCameraProjectionShift();
        }

        void ReleaseTexture()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt == null) return;
            if (RenderTexture.active == _rt) RenderTexture.active = null;
            _rt.Release();
            DestroySafe(_rt);
            _rt = null;
        }

        void ApplyCameraProjectionShift()
        {
            if (_cam == null) return;
            _cam.ResetProjectionMatrix(); // 縦横比（_cam.aspect）は変わらない
            if (_baseCamShift.x != 0f || _baseCamShift.y != 0f)
            {
                Matrix4x4 m = _cam.projectionMatrix;
                m[0, 2] -= 2f * _baseCamShift.x;
                m[1, 2] -= 2f * _baseCamShift.y;
                _cam.projectionMatrix = m;
            }
        }

        static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh { name = "TheaterSharedQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
            };
            mesh.normals = new[]
            {
                Vector3.back,
                Vector3.back,
                Vector3.back,
                Vector3.back,
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            };
            mesh.triangles = new[] { 0, 3, 1, 3, 0, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        GameObject CreateQuadObject(string name)
        {
            if (_sharedQuadMesh == null) _sharedQuadMesh = BuildQuadMesh();
            var go = new GameObject(name);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _sharedQuadMesh;
            go.AddComponent<MeshRenderer>();
            return go;
        }

        void BuildBackdropAndGround()
        {
            var bgShader = Shader.Find("SoccerLife/TheaterBackdrop") ?? Shader.Find("Unlit/Texture");
            _backdropMat = new Material(bgShader) { name = "theater_backdrop_mat" };
            _ownedMaterials.Add(_backdropMat);

            _backdropGo = CreateQuadObject("TheaterBackdrop");
            _backdropGo.transform.SetParent(_stageRoot.transform, false);
            // カメラ（+Z → -Z）から見て左右が裏返らず表を向くよう Y=180° 回転
            _backdropGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var bgMr = _backdropGo.GetComponent<Renderer>();
            bgMr.sharedMaterial = _backdropMat;
            bgMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bgMr.receiveShadows = false;
            SetLayerRecursive(_backdropGo.transform, TheaterLayer);

            var dioShader = Shader.Find("SoccerLife/Diorama") ?? Shader.Find("Standard");
            _groundMat = new Material(dioShader) { name = "theater_ground_mat" };
            _groundMat.SetColor("_Color", GrassColor);
            _groundMat.SetFloat("_Wrap", 0.65f);
            _groundMat.SetFloat("_ShadowStrength", 0f);
            _ownedMaterials.Add(_groundMat);
            // 地面の絵（ground の行があるとき）。無ければ今までどおり 1 色の草
            if (!string.IsNullOrEmpty(_groundAsset))
            {
                var groundTex = Resources.Load<Texture2D>(ResourcePrefix + _groundAsset);
                if (groundTex != null)
                {
                    _groundMat.mainTexture = groundTex;
                    _groundMat.mainTextureScale = new Vector2(GroundWidth / _groundTile, GroundDepth / _groundTile);
                    _groundMat.SetColor("_Color", Color.white);
                }
                else Debug.LogWarning("[Theater] 地面の絵が見つかりません: " + ResourcePrefix + _groundAsset);
            }

            var groundGo = CreateQuadObject("TheaterGround");
            groundGo.transform.SetParent(_stageRoot.transform, false);
            groundGo.transform.localPosition = new Vector3(0f, 0f, 1.5f);
            groundGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            groundGo.transform.localScale = new Vector3(GroundWidth, GroundDepth, 1f);
            var gMr = groundGo.GetComponent<Renderer>();
            gMr.sharedMaterial = _groundMat;
            gMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gMr.receiveShadows = false;
            SetLayerRecursive(groundGo.transform, TheaterLayer);

            var shShader = Shader.Find("SoccerLife/TheaterBlobShadow");
            if (shShader != null)
            {
                _shadowMat = new Material(shShader) { name = "theater_blob_shadow_mat" };
                _shadowMat.SetColor("_Color", new Color(0.10f, 0.14f, 0.22f, 0.34f));
                _shadowMat.SetFloat("_Softness", 0.60f);
                _ownedMaterials.Add(_shadowMat);
            }
        }

        void BuildProps()
        {
            var dioShader = Shader.Find("SoccerLife/Diorama") ?? Shader.Find("Standard");
            foreach (var p in _props)
            {
                var prefab = Resources.Load<GameObject>(ResourcePrefix + p.Asset);
                if (prefab == null)
                {
                    Debug.LogWarning("[Theater] 物のモデルが見つかりません: " + ResourcePrefix + p.Asset);
                    continue;
                }
                // FBX ルートに rot=(270,0,0)・scale=(100,100,100) が付いているため、親ホルダー側で配置・回転・倍率を適用する
                var holder = new GameObject("Prop_" + p.Name);
                holder.transform.SetParent(_stageRoot.transform, false);
                holder.transform.localPosition = p.Position;
                holder.transform.localRotation = Quaternion.Euler(0f, p.Yaw, 0f);
                holder.transform.localScale = new Vector3(p.Scale, p.ScaleY, p.ScaleZ);

                var go = UnityEngine.Object.Instantiate(prefab, holder.transform, false);
                go.name = p.Asset;

                var tex = Resources.Load<Texture2D>(ResourcePrefix + p.Asset);
                bool isGlow = p.Asset.EndsWith("_glow", StringComparison.Ordinal);
                var glowShader = isGlow ? Shader.Find("SoccerLife/TheaterBackdrop") : null;
                var mat = new Material(glowShader != null ? glowShader : dioShader) { name = "theater_prop_" + p.Asset };
                mat.mainTexture = tex;
                mat.SetColor("_Color", Color.white);
                if (glowShader == null)
                {
                    mat.SetFloat("_Wrap", 0.55f);
                    mat.SetFloat("_ShadowStrength", 0f);
                }
                _ownedMaterials.Add(mat);
                if (p.Asset == "prop_lantern")
                {
                    _lanternMat = mat;
                    CreateLanternGlow(p.Position, p.Scale);
                }
                else if (glowShader != null)
                {
                    _glowMats.Add(mat);
                }
                else
                {
                    _propMats.Add(mat);
                }

                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                SetLayerRecursive(holder.transform, TheaterLayer);

                // 物の足もとの丸影（シート自体は薄い敷物なので不要）
                if (p.Asset == "prop_sakura")
                    CreateShadowQuad("Shadow_" + p.Name, new Vector3(p.Position.x, 0.006f, p.Position.z), 1.85f, 1.25f);
                else if (p.Asset == "prop_lantern")
                    CreateShadowQuad("Shadow_" + p.Name, new Vector3(p.Position.x, 0.006f, p.Position.z), 0.78f, 0.60f);
                else if (p.Asset == "prop_bento")
                    CreateShadowQuad("Shadow_" + p.Name, new Vector3(p.Position.x, p.Position.y + 0.004f, p.Position.z), 0.72f, 0.52f);
                else if (p.Asset != "prop_sheet" && !isGlow)
                {
                    // そのほかの物は、見た目の大きさから丸影の大きさを決める
                    var rends = go.GetComponentsInChildren<Renderer>(true);
                    if (rends.Length > 0)
                    {
                        Bounds b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                        CreateShadowQuad("Shadow_" + p.Name, new Vector3(p.Position.x, 0.006f, p.Position.z), b.size.x * 1.15f, b.size.z * 1.25f);
                    }
                }
            }
        }

        /// <summary>舞台を作ったあとに物を 1 つ足す（優勝のカップ・メダル・テープなど）。parent は舞台の中の物。丸影は付けない。</summary>
        public Transform SpawnProp(string assetName, Transform parent)
        {
            if (_disposed || parent == null) return null;
            var prefab = Resources.Load<GameObject>(ResourcePrefix + assetName);
            if (prefab == null)
            {
                Debug.LogWarning("[Theater] 物のモデルが見つかりません: " + ResourcePrefix + assetName);
                return null;
            }

            var holder = new GameObject("Prop_" + assetName);
            holder.transform.SetParent(parent, false);
            var go = UnityEngine.Object.Instantiate(prefab, holder.transform, false);
            go.name = assetName;
            Material mat;
            if (!_spawnedMats.TryGetValue(assetName, out mat))
            {
                bool glow = assetName.EndsWith("_glow", StringComparison.Ordinal);
                var glowShader = glow ? Shader.Find("SoccerLife/TheaterBackdrop") : null;
                mat = new Material(glowShader != null ? glowShader : Shader.Find("SoccerLife/Diorama") ?? Shader.Find("Standard")) { name = "theater_prop_" + assetName };
                mat.mainTexture = Resources.Load<Texture2D>(ResourcePrefix + assetName);
                mat.SetColor("_Color", Color.white);
                if (glowShader != null) _glowMats.Add(mat);
                else
                {
                    mat.SetFloat("_Wrap", 0.55f);
                    mat.SetFloat("_ShadowStrength", 0f);
                    _propMats.Add(mat);
                }

                _ownedMaterials.Add(mat);
                _spawnedMats[assetName] = mat;
            }

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            SetLayerRecursive(holder.transform, TheaterLayer);
            return holder.transform;
        }

        void CreateLanternGlow(Vector3 lanternPos, float lanternScale)
        {
            var shShader = Shader.Find("SoccerLife/TheaterBlobShadow");
            if (shShader == null) return;
            _lanternGlowMat = new Material(shShader) { name = "theater_lantern_glow_mat", renderQueue = 2050 };
            _lanternGlowMat.SetColor("_Color", new Color(1.00f, 0.78f, 0.38f, 0.42f));
            _lanternGlowMat.SetFloat("_Softness", 0.88f);
            _ownedMaterials.Add(_lanternGlowMat);

            _lanternGlowGo = CreateQuadObject("Glow_ちょうちん");
            _lanternGlowGo.transform.SetParent(_stageRoot.transform, false);
            // 提灯本体の中心（柱の左側にぶら下がる球体中心）に丸い暖色グローを 1 枚置く
            _lanternGlowGo.transform.localPosition = new Vector3(lanternPos.x + 0.09f * lanternScale, lanternPos.y + 0.92f * lanternScale, lanternPos.z + 0.05f);
            _lanternGlowGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            float glowSize = 2.20f * lanternScale;
            _lanternGlowGo.transform.localScale = new Vector3(glowSize, glowSize, 1f);
            var mr = _lanternGlowGo.GetComponent<Renderer>();
            mr.sharedMaterial = _lanternGlowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            SetLayerRecursive(_lanternGlowGo.transform, TheaterLayer);
            _lanternGlowGo.SetActive(false);
        }

        Transform CreateShadowQuad(string name, Vector3 localPos, float sx, float sz)
        {
            if (_shadowMat == null) return null;
            var go = CreateQuadObject(name);
            go.transform.SetParent(_stageRoot.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(sx, sz, 1f);
            var mr = go.GetComponent<Renderer>();
            mr.sharedMaterial = _shadowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            SetLayerRecursive(go.transform, TheaterLayer);
            return go.transform;
        }

        public int RegisterActorShadow(string name)
        {
            var t = CreateShadowQuad("Shadow_" + name, new Vector3(0f, 0.008f, 0f), 0.56f, 0.44f);
            _actorShadows.Add(t);
            return _actorShadows.Count - 1;
        }

        // キャラのローカル原点（root）に対する実際の足底中心・座り時重心の前方オフセット（歩いても揺れない定数）
        const float ShadowForwardOffsetStand = 0.03f;
        const float ShadowForwardOffsetSit = 0.04f;

        public void UpdateActorShadow(int shadowIndex, Vector3 actorLocalPos, bool visible, bool seated,
            float yawDeg = 0f, bool onSheet = false)
        {
            if (shadowIndex < 0 || shadowIndex >= _actorShadows.Count) return;
            var t = _actorShadows[shadowIndex];
            if (t == null) return;
            t.gameObject.SetActive(visible);
            if (!visible) return;
            float y = (seated || onSheet) ? 0.010f : 0.008f;
            float sx = seated ? 0.68f : 0.54f;
            float sz = seated ? 0.56f : 0.42f;
            float rad = yawDeg * Mathf.Deg2Rad;
            float fwdOffset = seated ? ShadowForwardOffsetSit : ShadowForwardOffsetStand;
            float ox = Mathf.Sin(rad) * fwdOffset;
            float oz = Mathf.Cos(rad) * fwdOffset;
            t.localPosition = new Vector3(actorLocalPos.x + ox, y, actorLocalPos.z + oz);
            t.localScale = new Vector3(sx, sz, 1f);
        }

        public void SetTimeOfDay(TheaterTimeOfDay tod)
        {
            _timeOfDay = tod;
            string bgKey = tod == TheaterTimeOfDay.Evening ? "夕方" : (tod == TheaterTimeOfDay.Night ? "夜" : "昼");
            if (_backgrounds.TryGetValue(bgKey, out var bg) && _backdropGo != null && _backdropMat != null)
            {
                _backdropGo.transform.localPosition = bg.Position;
                _backdropGo.transform.localScale = new Vector3(bg.Width, bg.Width * 9f / 16f, 1f);
                var tex = Resources.Load<Texture2D>(ResourcePrefix + bg.Asset);
                if (tex != null) _backdropMat.mainTexture = tex;
            }

            Color lightColor;
            Color shadeColor;
            Color camClear;
            Color shadowTint;
            if (tod == TheaterTimeOfDay.Evening)
            {
                lightColor = new Color(1.00f, 0.82f, 0.68f, 1f);
                shadeColor = new Color(0.68f, 0.54f, 0.58f, 1f);
                camClear = new Color(0.86f, 0.58f, 0.36f, 1f);
                shadowTint = new Color(0.18f, 0.10f, 0.14f, 0.50f);
            }
            else if (tod == TheaterTimeOfDay.Night)
            {
                lightColor = new Color(0.62f, 0.68f, 0.95f, 1f);
                shadeColor = new Color(0.40f, 0.46f, 0.72f, 1f);
                camClear = new Color(0.12f, 0.16f, 0.28f, 1f);
                shadowTint = new Color(0.05f, 0.07f, 0.16f, 0.55f);
            }
            else
            {
                lightColor = Color.white;
                shadeColor = new Color(0.66f, 0.72f, 0.88f, 1f);
                camClear = new Color(0.58f, 0.78f, 0.94f, 1f);
                shadowTint = new Color(0.10f, 0.14f, 0.22f, 0.48f);
            }

            // 屋内（indoor の行がある舞台）の夜は、部屋の明かりがついている色にする
            if (_indoor && tod == TheaterTimeOfDay.Night)
            {
                lightColor = new Color(1.00f, 0.95f, 0.86f, 1f);
                shadeColor = new Color(0.72f, 0.66f, 0.66f, 1f);
                shadowTint = new Color(0.14f, 0.10f, 0.10f, 0.45f);
            }
            // 窓のない場所（水族館・インタビューなど）は、いつも同じ光にする
            if (_fixedLight.Length > 0)
            {
                bool water = _fixedLight == "水中";
                lightColor = water ? new Color(0.80f, 0.90f, 1.00f, 1f) : Color.white;
                shadeColor = water ? new Color(0.46f, 0.58f, 0.86f, 1f) : new Color(0.66f, 0.72f, 0.88f, 1f);
                shadowTint = water ? new Color(0.04f, 0.08f, 0.22f, 0.50f) : new Color(0.10f, 0.14f, 0.22f, 0.48f);
            }

            if (_light != null) _light.color = lightColor;
            if (_cam != null) _cam.backgroundColor = camClear;
            if (_groundMat != null) _groundMat.SetColor("_ShadeColor", shadeColor);
            foreach (var pm in _propMats)
                if (pm != null) pm.SetColor("_ShadeColor", shadeColor);
            Color glowTint = tod == TheaterTimeOfDay.Night ? Color.white
                : (tod == TheaterTimeOfDay.Evening ? new Color(1.00f, 0.96f, 0.86f, 1f) : new Color(0.93f, 0.95f, 0.94f, 1f));
            foreach (var gm in _glowMats)
                if (gm != null) gm.SetColor("_Color", glowTint);
            if (_lanternMat != null)
            {
                if (tod == TheaterTimeOfDay.Night)
                {
                    _lanternMat.SetColor("_Color", new Color(1.48f, 1.18f, 0.80f, 1f));
                    _lanternMat.SetColor("_ShadeColor", new Color(1.18f, 0.76f, 0.42f, 1f));
                    _lanternMat.SetFloat("_Wrap", 1.0f);
                }
                else
                {
                    _lanternMat.SetColor("_Color", Color.white);
                    _lanternMat.SetColor("_ShadeColor", shadeColor);
                    _lanternMat.SetFloat("_Wrap", 0.55f);
                }
            }
            if (_lanternGlowGo != null) _lanternGlowGo.SetActive(tod == TheaterTimeOfDay.Night);
            if (_shadowMat != null) _shadowMat.SetColor("_Color", shadowTint);
        }

        /// <summary>
        /// 舞台の上だけを照明で明るくする（優勝の場面）。物は昼のような暖かい光、背景と地面は夜のまま。
        /// SetTimeOfDay を呼ぶと元に戻るので、そのあとに呼ぶ。
        /// </summary>
        public void UseStageLights()
        {
            var light = new Color(1.00f, 0.97f, 0.90f, 1f);
            var shade = new Color(0.80f, 0.76f, 0.80f, 1f);
            if (_groundMat != null && _light != null && !_stageLights)
            {
                // 地面は物と同じ光を受けるので、光が変わった分だけ地面の色で打ち消す
                Color night = _light.color;
                Color nightShade = _groundMat.GetColor("_ShadeColor");
                Color k = new Color(night.r / light.r, night.g / light.g, night.b / light.b, 1f);
                _groundMat.SetColor("_Color", _groundMat.GetColor("_Color") * k);
                _groundMat.SetColor("_ShadeColor", new Color(nightShade.r / k.r, nightShade.g / k.g, nightShade.b / k.b, 1f));
            }

            _stageLights = true;
            if (_light != null) _light.color = light;
            foreach (var pm in _propMats)
                if (pm != null) pm.SetColor("_ShadeColor", shade);
        }

        /// <summary>時間帯に合わせたキャラ用の体・髪ティントと顔ティントを返す（夜も顔が暗くなりすぎないように調整）。</summary>
        public void GetActorLightingTint(out Color bodyHairTint, out Color faceTint)
        {
            if (_fixedLight.Length > 0)
            {
                bool water = _fixedLight == "水中";
                bodyHairTint = water ? new Color(0.88f, 0.94f, 1.00f, 1f) : Color.white;
                faceTint = water ? new Color(0.95f, 0.98f, 1.00f, 1f) : Color.white;
                return;
            }
            if (_timeOfDay == TheaterTimeOfDay.Evening)
            {
                bodyHairTint = new Color(1.00f, 0.86f, 0.74f, 1f);
                faceTint = new Color(1.00f, 0.93f, 0.88f, 1f);
            }
            else if (_timeOfDay == TheaterTimeOfDay.Night && _indoor)
            {
                bodyHairTint = new Color(1.00f, 0.95f, 0.87f, 1f);
                faceTint = new Color(1.00f, 0.97f, 0.93f, 1f);
            }
            else if (_timeOfDay == TheaterTimeOfDay.Night)
            {
                bodyHairTint = new Color(0.70f, 0.75f, 0.96f, 1f);
                faceTint = new Color(0.84f, 0.88f, 0.98f, 1f);
            }
            else
            {
                bodyHairTint = Color.white;
                faceTint = Color.white;
            }
        }

        public static string TimeOfDayLabel(TheaterTimeOfDay tod)
        {
            return tod == TheaterTimeOfDay.Evening ? "夕方" : (tod == TheaterTimeOfDay.Night ? "夜" : "昼");
        }

        public bool TryGetSpot(string name, out SpotDef spot)
        {
            return _spots.TryGetValue(name, out spot);
        }

        public bool TryGetSeats(string groupName, out List<SeatDef> seats)
        {
            return _seatGroups.TryGetValue(groupName, out seats);
        }

        public bool TryGetWing(string side, out Vector3 pos)
        {
            return _wings.TryGetValue(side, out pos);
        }

        public void FocusActor(Vector3 actorLocalPos, float duration = 0.5f)
        {
            Vector3 target = new Vector3(actorLocalPos.x, actorLocalPos.y + 0.68f, actorLocalPos.z);
            Vector3 offset = new Vector3(-0.18f, 0.14f, 2.95f);
            MoveCamera(target + offset, target, duration);
        }

        public void ResetCamera(float duration = 0.5f)
        {
            MoveCamera(_baseCamPos, _baseCamTarget, duration);
        }

        public void SnapCamera(Vector3 localPos, Vector3 localTarget)
        {
            _camFromPos = _camToPos = localPos;
            _camFromTarget = _camToTarget = localTarget;
            _camLerpDuration = 0.01f;
            _camLerpTime = _camLerpDuration;
            ApplyCameraLocal(localPos, localTarget);
        }

        void MoveCamera(Vector3 toPos, Vector3 toTarget, float duration)
        {
            if (_cam == null) return;
            _camFromPos = _cam.transform.localPosition;
            float u = Mathf.Clamp01(_camLerpTime / Mathf.Max(_camLerpDuration, 0.001f));
            u = u * u * (3f - 2f * u);
            _camFromTarget = Vector3.Lerp(_camFromTarget, _camToTarget, u);
            _camToPos = toPos;
            _camToTarget = toTarget;
            _camLerpDuration = Mathf.Max(0.01f, duration);
            _camLerpTime = 0f;
        }

        public void UpdateCamera(float dt)
        {
            if (_cam == null || _stageRoot == null) return;
            if (_camLerpTime < _camLerpDuration)
            {
                _camLerpTime = Mathf.Min(_camLerpDuration, _camLerpTime + dt);
                float u = Mathf.Clamp01(_camLerpTime / _camLerpDuration);
                u = u * u * (3f - 2f * u);
                ApplyCameraLocal(Vector3.Lerp(_camFromPos, _camToPos, u), Vector3.Lerp(_camFromTarget, _camToTarget, u));
            }
        }

        void ApplyCameraLocal(Vector3 localPos, Vector3 localTarget)
        {
            if (_cam == null || _stageRoot == null) return;
            _cam.transform.localPosition = localPos;
            _cam.transform.LookAt(_stageRoot.transform.TransformPoint(localTarget), Vector3.up);
        }

        /// <summary>ワールド座標を 1920×1080 の GUI 座標（左上原点）へ投影する。横長の画面では、左右にはみ出す所は 0 より小さい・1920 より大きい値になる。</summary>
        public Vector2 WorldToGui1920(Vector3 worldPos)
        {
            if (_cam == null) return new Vector2(960f, 400f);
            Vector3 vp = _cam.WorldToViewportPoint(worldPos);
            var view = ViewRect1920;
            return new Vector2(view.x + vp.x * view.width, (1f - vp.y) * view.height);
        }

        public void Render()
        {
            if (_disposed || _cam == null || _rt == null) return;
            FitScreen(); // 開いている間に画面の大きさが変わったとき
            _cam.Render();
        }

        static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
        }

        static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseTexture();
            for (int i = 0; i < _ownedMaterials.Count; i++)
                DestroySafe(_ownedMaterials[i]);
            _ownedMaterials.Clear();
            _propMats.Clear();
            _spawnedMats.Clear();
            _actorShadows.Clear();
            if (_sharedQuadMesh != null)
            {
                DestroySafe(_sharedQuadMesh);
                _sharedQuadMesh = null;
            }
            if (_stageRoot != null)
            {
                DestroySafe(_stageRoot);
                _stageRoot = null;
            }
            _cam = null;
            _light = null;
            _backdropGo = null;
            _backdropMat = null;
            _groundMat = null;
            _shadowMat = null;
            _lanternMat = null;
            _lanternGlowMat = null;
            _lanternGlowGo = null;
        }
    }
}
