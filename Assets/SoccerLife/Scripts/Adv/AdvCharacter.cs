using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.World;
using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>
    /// 劇（ADV）用の細かい2頭身キャラ 1 体。
    /// 表情 13（AdvExpressions.csv）・まばたき・口パク・呼吸／会話のはずみ・立ちポーズ・髪色／クラブ色を管理する。
    /// </summary>
    public sealed class AdvCharacter : IDisposable
    {
        public enum PostureMode
        {
            Stand,
            Walk,
            Sit,
        }

        public sealed class ExpressionDef
        {
            public string Id;
            public string Name;
            public string Eyes;
            public string Brow;
            public int BrowDy;
            public string Mouth;
            public string Mark;
            public float Blush;
            public bool CanBlink;
            public string Talk;
        }

        const string DefaultHairStyle = "w05";
        const string ModelPathPrefix = "Adv/adv_";
        const string BodyTexPath = "Adv/adv_body";
        const string OutfitTexPathPrefix = "Adv/adv_body_"; // 体は adv_〈服の番号〉.fbx
        const string HairTexPathPrefix = "Adv/adv_hair_";

        /// <summary>劇のキャラの髪型。adv_〈番号〉.fbx と adv_hair_〈番号〉.png の組。</summary>
        public static readonly string[] FemaleHairStyles = { "w05", "w01", "w08", "w04", "w07", "w09" };
        public static readonly string[] MaleHairStyles = { "m03", "m05", "m04", "m06", "u04" };
        const string ExpressionsCsvPath = "Adv/AdvExpressions";

        const float BlinkMinInterval = 2.0f;
        const float BlinkMaxInterval = 4.0f;
        const float BlinkDuration = 0.13f;
        const float DoubleBlinkGap = 0.12f;
        const float DoubleBlinkChance = 0.20f;
        const float AfterClosedBlinkMin = 0.6f;
        const float AfterClosedBlinkMax = 1.5f;
        const float CharRevealInterval = 0.06f;
        const float MouthStepInterval = 0.08f;
        const float PostureBlendDuration = 0.25f;
        const float SitThighPitch = -80f; // 座り：お尻とかかとが同じ高さで床に付く角度
        const float SitLegOpen = 30f;      // 座り：足を左右に開く（片足の角度）
        const float CommaPauseSeconds = 0.15f;
        const float SentencePauseSeconds = 0.30f;

        static readonly string[] BoneNames =
        {
            "hips", "spine", "head",
            "upperarm.L", "forearm.L", "upperarm.R", "forearm.R",
            "thigh.L", "shin.L", "thigh.R", "shin.R",
        };

        static readonly Color BodyShadeLinear = new Color(0.88f, 0.70f, 0.74f, 1f);
        static readonly Color HairShadeLinear = new Color(0.62f, 0.62f, 0.84f, 1f);
        static readonly Color BodyOutlineSrgb = new Color(0.55f, 0.40f, 0.34f, 1f);
        static readonly Color CleatColor = new Color(0.13f, 0.13f, 0.16f, 1f);

        public static readonly Color[] HairPresetColors =
        {
            new Color(0.62f, 0.42f, 0.30f, 1f), // 茶（試作の既定色）
            new Color(0.18f, 0.17f, 0.21f, 1f), // 黒
            new Color(0.86f, 0.74f, 0.42f, 1f), // 金
            new Color(0.70f, 0.28f, 0.24f, 1f), // 赤茶
            new Color(0.56f, 0.58f, 0.64f, 1f), // 灰
        };

        public static readonly string[] HairPresetNames = { "茶", "黒", "金", "赤茶", "灰" };

        readonly List<ExpressionDef> _expressions = new List<ExpressionDef>();
        readonly Dictionary<string, int> _expressionById = new Dictionary<string, int>();
        readonly Dictionary<string, int> _expressionByName = new Dictionary<string, int>();
        readonly AdvFaceComposer _composer;

        GameObject _root;
        GameObject _model;
        Transform[] _bones;
        Quaternion[] _restRot;
        Vector3 _armLRestPos;
        Vector3 _armRRestPos;
        Vector3 _baseModelPos;
        Matrix4x4 _headFromModel = Matrix4x4.identity; // 元の姿勢での、モデルの座標 → 頭の骨の座標

        // 装飾（メガネ・動物の耳・髪飾り）
        GameObject _accessory;
        Material _accessoryMat;
        Texture2D _accessoryTex;
        string _accessoryId = "";

        // 服（体の形・骨の並び・絵を差し替える）
        SkinnedMeshRenderer _bodyRenderer;
        Mesh _uniformMesh;
        Transform[] _uniformBones;
        Texture _uniformTex;
        AdvOutfit _outfit = AdvOutfit.Uniform;
        bool _smoothUniform;
        const string UniformId = "uniform";
        const float ShoulderLift = 0.012f;     // 腕を上げきったときに肩を持ち上げる量（背の高さを 1 としたとき）
        const float MaxUpperArmRaise = 50f;    // 上腕を元の形から上げる角度の上限。これをこえた分は、ひじから先を上げる
        const float ElbowShare = 0.8f;
        const float ArmTwist = 45f;            // 腕を上げきったときに、上腕と前腕をそれぞれ回す角度（合わせて 90 度で、手のひらが前を向く）

        sealed class OutfitShape
        {
            public Mesh Mesh;
            public string[] BoneNames;
        }

        // 服の形は種類ごとに 1 つだけ作り、全キャラで使い回す
        static readonly Dictionary<string, OutfitShape> OutfitShapes = new Dictionary<string, OutfitShape>();

        Material _bodyMat;
        Material _hairMat;
        Material _faceMat;
        Material _browMat;
        Renderer _hairRenderer;

        // 髪型ごとに 1 つ。全キャラで使い回すので、キャラを片づけても残す
        static readonly Dictionary<string, Mesh> SmoothHairMeshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Texture2D> HairTextures = new Dictionary<string, Texture2D>();

        // ふだんの口（01〜08）ごとの口パクの絵。段階 0〜3 の順。OwnMouth は本人のふだんの口
        const string OwnMouth = "";
        static readonly string[][] OwnTalkMouths =
        {
            new[] { OwnMouth, "smile_1", "smile_2", "smile_3" },
            new[] { "normal_0", "smile_1", "smile_2", OwnMouth },
            new[] { OwnMouth, "normal_1", "normal_2", "normal_3" },
            new[] { "normal_0", "normal_1", "normal_2", OwnMouth },
            new[] { "smile_0", "smile_1", "smile_2", OwnMouth },
            new[] { OwnMouth, "normal_1", "normal_2", "normal_3" },
            new[] { OwnMouth, "normal_1", "normal_2", "normal_3" },
            new[] { "normal_0", "normal_1", OwnMouth, OwnMouth },
        };

        AdvFace _face = AdvLook.DefaultFace;
        int _expIndex = -1;
        Color _hairColor = HairPresetColors[0];
        Color _bodyHairTint = Color.white;
        Color _faceTint = Color.white;
        float _animTime;
        float _blinkWait;
        float _blinkLeft;
        bool _blinking;
        bool _doubleBlinkPending;
        bool _inSecondBlink;

        // 劇（Theater）用の姿勢・歩行・ジェスチャー
        PostureMode _posture = PostureMode.Stand;
        float _walkBlend;
        float _sitBlend;
        float _walkPhase;
        string _gestureName = "";
        float _gestureTime;
        float _gestureDuration;

        // 口パクとテキスト送り
        string _sayText = "";
        int _sayShownChars;
        float _sayCharTimer;
        float _sayPauseLeft;
        bool _pauseAtPunctuation;
        float _sayMouthTimer;
        int _sayMouthStep;
        string _photoMouth; // 写真を撮る間だけ使う口（PoseForPhoto）
        int _sayMouthPrev = -1;
        int _sayMouthSinceClosed; // 段階 0 が続けて出ていない回数
        bool _saying;
        float _talkBounceAmp;
        float _talkBouncePhase;
        bool _disposed;
        bool _externalPose;

        public GameObject Root => _root;
        public int ExpressionCount => _expressions.Count;
        public int ExpressionIndex => _expIndex;
        public ExpressionDef CurrentExpression => _expIndex >= 0 && _expIndex < _expressions.Count ? _expressions[_expIndex] : null;
        public bool IsBlinking => _blinking;
        public bool IsTalking => _saying;
        public string VisibleSpeech => string.IsNullOrEmpty(_sayText) ? "" : _sayText.Substring(0, Mathf.Clamp(_sayShownChars, 0, _sayText.Length));
        public bool HasSpeech => !string.IsNullOrEmpty(_sayText);
        public PostureMode Posture => _posture;
        public bool IsGesturePlaying => !string.IsNullOrEmpty(_gestureName) && _gestureTime < _gestureDuration;
        public bool IsPostureTransitioning =>
            (_posture == PostureMode.Sit && _sitBlend < 0.99f)
            || (_posture == PostureMode.Walk && (_walkBlend < 0.99f || _sitBlend > 0.01f))
            || (_posture == PostureMode.Stand && (_sitBlend > 0.01f || _walkBlend > 0.01f));
        public Vector3 LocalPosition => _root != null ? _root.transform.localPosition : Vector3.zero;
        public float CurrentYaw => _root != null ? _root.transform.localEulerAngles.y : 0f;
        public Vector3 HeadWorldPosition =>
            _bones != null && _bones.Length > 2 && _bones[2] != null
                ? _bones[2].position
                : (_root != null ? _root.transform.position + Vector3.up * 0.72f : Vector3.zero);

        string _hairStyle = DefaultHairStyle;
        public string HairStyle => _hairStyle;
        public string AccessoryId => _accessoryId;

        public AdvCharacter(int layer, Transform parent = null, string hairStyle = null)
        {
            if (!string.IsNullOrEmpty(hairStyle)) _hairStyle = hairStyle;
            LoadExpressionsCsv();
            _composer = new AdvFaceComposer();

            _root = new GameObject("AdvCharacterRoot");
            if (parent != null) _root.transform.SetParent(parent, false);

            var prefab = Resources.Load<GameObject>(ModelPathPrefix + _hairStyle);
            if (prefab == null && _hairStyle != DefaultHairStyle)
            {
                Debug.LogWarning("[Adv] 髪型 " + _hairStyle + " のモデルが無いので " + DefaultHairStyle + " を使います");
                _hairStyle = DefaultHairStyle;
                prefab = Resources.Load<GameObject>(ModelPathPrefix + _hairStyle);
            }
            if (prefab == null)
            {
                Debug.LogError("[Adv] Resources/" + ModelPathPrefix + _hairStyle + " がありません");
                return;
            }

            _model = UnityEngine.Object.Instantiate(prefab, _root.transform, false);
            _model.name = "adv_" + _hairStyle;
            _model.transform.localPosition = Vector3.zero;
            _model.transform.localRotation = Quaternion.identity;
            _baseModelPos = _model.transform.localPosition;

            SetupMaterials();
            CacheBones();
            UseSmoothUniform();
            SetLayerRecursive(_root.transform, layer);
            SetHairColor(HairPresetColors[0]);
            ApplyClubColor(1);

            _blinkWait = UnityEngine.Random.Range(BlinkMinInterval, BlinkMaxInterval);
            SetExpressionIndex(0);
            ApplyPose(0f);
        }

        void LoadExpressionsCsv()
        {
            var asset = Resources.Load<TextAsset>(ExpressionsCsvPath);
            if (asset == null)
            {
                Debug.LogError("[Adv] Resources/" + ExpressionsCsvPath + ".csv がありません");
                return;
            }
            var lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var cols = line.Split(',');
                if (cols.Length < 10) continue;
                var def = new ExpressionDef
                {
                    Id = cols[0].Trim(),
                    Name = cols[1].Trim(),
                    Eyes = cols[2].Trim(),
                    Brow = cols[3].Trim(),
                    BrowDy = ParseInt(cols[4]),
                    Mouth = cols[5].Trim(),
                    Mark = cols[6].Trim(),
                    Blush = ParseFloat(cols[7], 1f),
                    CanBlink = cols[8].Trim() == "1",
                    Talk = cols[9].Trim(),
                };
                _expressionById[def.Id] = _expressions.Count;
                if (!string.IsNullOrEmpty(def.Name) && !_expressionByName.ContainsKey(def.Name))
                    _expressionByName[def.Name] = _expressions.Count;
                _expressions.Add(def);
            }
        }

        static int ParseInt(string s)
        {
            int v;
            return int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        static float ParseFloat(string s, float fallback)
        {
            float v;
            return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        void SetupMaterials()
        {
            var toonShader = Shader.Find("SoccerLife/AdvToon");
            var faceShader = Shader.Find("SoccerLife/AdvFace");
            var browShader = Shader.Find("SoccerLife/AdvBrow");
            if (toonShader == null) Debug.LogError("[Adv] Shader SoccerLife/AdvToon がありません");
            if (faceShader == null) Debug.LogError("[Adv] Shader SoccerLife/AdvFace がありません");
            if (browShader == null) Debug.LogError("[Adv] Shader SoccerLife/AdvBrow がありません");

            var bodyTex = Resources.Load<Texture2D>(BodyTexPath);
            var hairTex = Resources.Load<Texture2D>(HairTexPathPrefix + _hairStyle);
            if (bodyTex == null) Debug.LogError("[Adv] Resources/" + BodyTexPath + " がありません");
            if (hairTex == null) Debug.LogError("[Adv] Resources/" + HairTexPathPrefix + _hairStyle + " がありません");

            if (toonShader != null)
            {
                _bodyMat = new Material(toonShader) { name = "adv_body_toon", renderQueue = 2000 };
                _bodyMat.mainTexture = bodyTex;
                _bodyMat.SetColor("_Color", Color.white);
                _bodyMat.SetColor("_ShadeColor", BodyShadeLinear);
                _bodyMat.SetFloat("_Threshold", 0.45f);
                _bodyMat.SetFloat("_RimStrength", 0.10f);
                _bodyMat.SetFloat("_HairTintOn", 0f);
                _bodyMat.SetFloat("_KeyColorOn", 1f);
                _bodyMat.SetColor("_OutlineColor", BodyOutlineSrgb);
                _bodyMat.SetFloat("_OutlineWidth", 0.004f);
                _bodyMat.SetFloat("_OutlineZOffset", 0f);

                _hairMat = new Material(toonShader) { name = "adv_hair_toon", renderQueue = 2020 };
                _hairMat.mainTexture = hairTex;
                _hairMat.SetColor("_Color", Color.white);
                _hairMat.SetColor("_ShadeColor", HairShadeLinear);
                _hairMat.SetFloat("_Threshold", 0.55f);
                _hairMat.SetFloat("_RimStrength", 0.12f);
                _hairMat.SetFloat("_HairTintOn", 1f);
                _hairMat.SetFloat("_KeyColorOn", 0f);
                _hairMat.SetFloat("_OutlineWidth", 0.006f);
                _hairMat.SetFloat("_OutlineZOffset", 0.0015f);
                _hairMat.SetFloat("_OutlineOuterPush", 0.015f);
                _hairMat.SetFloat("_StencilRef", 1f);
            }

            if (faceShader != null)
            {
                _faceMat = new Material(faceShader) { name = "adv_face_mat", renderQueue = 2010 };
                _faceMat.mainTexture = _composer.FaceTexture;
                _faceMat.SetFloat("_BottomStart", 0.045f); // 板のすそはあごより下で肩とえりにかぶるので、あごの手前から消す
                _faceMat.SetFloat("_BottomFade", 0.075f);
                _faceMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One); // 合成した絵は色にアルファが掛かっている。もう一度掛けるとふちが灰色ににごる
                _faceMat.SetFloat("_DepthPush", 0.015f); // 体の口のくぼみの輪郭線が、口の中に線として見えるのを防ぐ
            }

            if (browShader != null)
            {
                _browMat = new Material(browShader) { name = "adv_brow_mat", renderQueue = 2030 };
                _browMat.mainTexture = _composer.BrowTexture;
                _browMat.SetFloat("_HiddenAlpha", 0.7f);
            }

            foreach (var r in _model.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                    smr.forceMatrixRecalculationPerRender = true;
                }
                if (r.name.StartsWith("adv_body") && _bodyMat != null)
                {
                    r.sharedMaterial = _bodyMat;
                    _bodyRenderer = r as SkinnedMeshRenderer;
                }
                else if (r.name.StartsWith("adv_hair") && _hairMat != null)
                {
                    r.sharedMaterial = _hairMat;
                    _hairRenderer = r;
                    ApplyHair(MeshOf(r), hairTex);
                }
                else if (r.name.StartsWith("adv_face") && _faceMat != null) r.sharedMaterial = _faceMat;
                else if (r.name.StartsWith("adv_brow") && _browMat != null)
                {
                    r.sharedMaterial = _browMat;
                    var filled = FillBrowBoard(MeshOf(r));
                    var filter = r.GetComponent<MeshFilter>();
                    if (filter != null) filter.sharedMesh = filled;
                    else if (r is SkinnedMeshRenderer board) board.sharedMesh = filled;
                }
            }
        }

        static readonly Dictionary<Mesh, Mesh> FilledBrowBoards = new Dictionary<Mesh, Mesh>();

        /// <summary>
        /// 眉の板には左右とも、眉にかかる穴と切れ込みがあり、眉が欠けて見えていた。ふちの頂点どうしをつないでふさぐ。
        /// 頂点は増やさないので、骨の重みはそのまま使える。直した形はモデルごとに 1 つだけ作る。
        /// </summary>
        static Mesh FillBrowBoard(Mesh src)
        {
            const float longestUv = 0.05f; // これより長い辺は作らない（おでこの丸みの中へ沈まないように）
            if (src == null) return null;
            if (FilledBrowBoards.TryGetValue(src, out var done) && done != null) return done;
            if (!src.isReadable)
            {
                Debug.LogWarning("[Adv] 眉の板のメッシュが読み取り不可のため、穴をふさげません（FBX の Read/Write を有効にしてください）");
                return src;
            }

            var uv = src.uv;
            var tris = new List<int>(src.triangles);
            if (uv.Length != src.vertexCount || tris.Count == 0) return src;

            // 法線や UV の都合で分かれた頂点を、絵の上の同じ点としてまとめる
            var first = new Dictionary<Vector2Int, int>();
            var point = new int[uv.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                var key = new Vector2Int(Mathf.RoundToInt(uv[i].x * 100000f), Mathf.RoundToInt(uv[i].y * 100000f));
                if (!first.TryGetValue(key, out point[i])) first[key] = point[i] = i;
            }

            float Cross(int a, int b, int c)
            {
                return (uv[b].x - uv[a].x) * (uv[c].y - uv[a].y) - (uv[b].y - uv[a].y) * (uv[c].x - uv[a].x);
            }

            float area = 0f;
            var edges = new HashSet<Vector2Int>();
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = point[tris[t]], b = point[tris[t + 1]], c = point[tris[t + 2]];
                area += Cross(a, b, c);
                edges.Add(new Vector2Int(a, b));
                edges.Add(new Vector2Int(b, c));
                edges.Add(new Vector2Int(c, a));
            }
            float side = Mathf.Sign(area);

            var border = new List<Vector2Int>();
            for (int step = 0; step < 64; step++)
            {
                border.Clear();
                foreach (var e in edges)
                    if (!edges.Contains(new Vector2Int(e.y, e.x))) border.Add(e);

                // へこんだ角のうち、いちばん狭い所からふさぐ
                float best = longestUv;
                int p = -1, q = -1, r = -1;
                foreach (var e in border)
                    foreach (var f in border)
                    {
                        if (f.x != e.y || f.y == e.x || Cross(e.x, e.y, f.y) * side >= -1e-7f) continue;
                        float width = Vector2.Distance(uv[e.x], uv[f.y]);
                        if (width >= best) continue;
                        bool blocked = false;
                        foreach (var g in border)
                        {
                            int o = g.x;
                            if (o == e.x || o == e.y || o == f.y) continue;
                            if (Cross(e.x, f.y, o) * side > 1e-9f && Cross(f.y, e.y, o) * side > 1e-9f && Cross(e.y, e.x, o) * side > 1e-9f) blocked = true;
                        }
                        if (blocked) continue;
                        best = width;
                        p = e.x;
                        q = f.y;
                        r = e.y;
                    }
                if (p < 0) break;
                tris.Add(p);
                tris.Add(q);
                tris.Add(r);
                edges.Add(new Vector2Int(p, q));
                edges.Add(new Vector2Int(q, r));
                edges.Add(new Vector2Int(r, p));
            }

            var mesh = UnityEngine.Object.Instantiate(src);
            mesh.name = src.name + "_filled";
            mesh.hideFlags = HideFlags.DontSave;
            mesh.SetTriangles(tris, 0);
            FilledBrowBoards[src] = mesh;
            return mesh;
        }

        /// <summary>
        /// 髪の輪郭線用に、同じ位置の頂点の法線を（面の角度の重みで）平均して UV3 に入れる。
        /// 髪は硬い角で法線が割れているため、そのまま膨らませると輪郭線がちぎれてギザギザになる。塗りの法線は変えない。
        /// 直した形は髪型ごとに 1 つだけ作り、全キャラで使い回す。
        /// </summary>
        static Mesh SmoothHairMesh(string style, Mesh src)
        {
            Mesh mesh;
            if (SmoothHairMeshes.TryGetValue(style, out mesh) && mesh != null) return mesh;
            if (src == null) return null;
            if (!src.isReadable)
            {
                Debug.LogWarning("[Adv] 髪のメッシュが読み取り不可のため、輪郭線はふつうの法線で描きます（adv_" + style + ".fbx の Read/Write を有効にしてください）");
                return null;
            }

            mesh = UnityEngine.Object.Instantiate(src);
            mesh.name = "adv_hair_smooth_" + style;
            mesh.hideFlags = HideFlags.DontSave;
            var verts = mesh.vertices;
            var normals = mesh.normals;
            var tris = mesh.triangles;

            // 位置が同じ頂点を 1 つのまとまりにする
            float cell = Mathf.Max(mesh.bounds.size.magnitude * 1e-5f, 1e-9f);
            var groupOf = new int[verts.Length];
            var groups = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < verts.Length; i++)
            {
                var key = new Vector3Int(
                    Mathf.RoundToInt(verts[i].x / cell),
                    Mathf.RoundToInt(verts[i].y / cell),
                    Mathf.RoundToInt(verts[i].z / cell));
                if (!groups.TryGetValue(key, out int g)) { g = groups.Count; groups[key] = g; }
                groupOf[i] = g;
            }

            var sum = new Vector3[groups.Count];
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                Vector3 a = verts[tris[t]], b = verts[tris[t + 1]], c = verts[tris[t + 2]];
                // 面積が小さくても 0 に丸められないよう、辺を正規化してから外積を取る
                Vector3 face = Vector3.Cross(SafeNormalize(b - a), SafeNormalize(c - a));
                face = SafeNormalize(face);
                if (face == Vector3.zero) continue;
                sum[groupOf[tris[t]]] += face * Vector3.Angle(b - a, c - a);
                sum[groupOf[tris[t + 1]]] += face * Vector3.Angle(c - b, a - b);
                sum[groupOf[tris[t + 2]]] += face * Vector3.Angle(a - c, b - c);
            }

            var smooth = new List<Vector3>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 n = SafeNormalize(sum[groupOf[i]]);
                smooth.Add(n == Vector3.zero && i < normals.Length ? normals[i] : n);
            }
            mesh.SetUVs(3, smooth);
            SmoothHairMeshes[style] = mesh;
            return mesh;
        }

        /// <summary>髪の部品に、その髪型の形と絵を入れる。</summary>
        void ApplyHair(Mesh src, Texture2D texture)
        {
            var smooth = SmoothHairMesh(_hairStyle, src);
            var mesh = smooth != null ? smooth : src;
            var filter = _hairRenderer.GetComponent<MeshFilter>();
            var skinned = _hairRenderer as SkinnedMeshRenderer;
            if (filter != null) filter.sharedMesh = mesh;
            else if (skinned != null) skinned.sharedMesh = mesh;
            _hairMat.mainTexture = texture;
            _hairMat.SetFloat("_UseSmoothNormal", smooth != null ? 1f : 0f);
        }

        static Renderer FindHair(GameObject model)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("adv_hair")) return r;
            return null;
        }

        static Mesh MeshOf(Renderer r)
        {
            var filter = r.GetComponent<MeshFilter>();
            if (filter != null) return filter.sharedMesh;
            var skinned = r as SkinnedMeshRenderer;
            return skinned != null ? skinned.sharedMesh : null;
        }

        /// <summary>髪型の形と絵を先に読んでおく（1 つ作るのに時間がかかるため）。</summary>
        public static void PrepareHairStyle(string style)
        {
            var prefab = Resources.Load<GameObject>(ModelPathPrefix + style);
            var hair = prefab != null ? FindHair(prefab) : null;
            if (hair != null) SmoothHairMesh(style, MeshOf(hair));
            var texture = Resources.Load<Texture2D>(HairTexPathPrefix + style);
            if (texture != null) HairTextures[style] = texture;
        }

        /// <summary>
        /// 髪型だけを替える（体・顔・骨はそのまま）。髪は頭の骨に付いた動かない部品なので、形と絵を差し替えれば済む。
        /// 付けている装飾も、新しい髪型の位置に合わせ直す。
        /// </summary>
        public bool SetHairStyle(string style)
        {
            if (string.IsNullOrEmpty(style) || style == _hairStyle) return true;
            if (_hairRenderer == null || _hairMat == null) return false;
            var prefab = Resources.Load<GameObject>(ModelPathPrefix + style);
            var src = prefab != null ? FindHair(prefab) : null;
            Texture2D texture;
            if (!HairTextures.TryGetValue(style, out texture) || texture == null) texture = Resources.Load<Texture2D>(HairTexPathPrefix + style);
            if (src == null || texture == null)
            {
                Debug.LogWarning("[Adv] 髪型 " + style + " のモデルか絵が無いので、" + _hairStyle + " のままにします");
                return false;
            }

            string accessory = _accessoryId;
            SetAccessory("");
            _hairStyle = style;
            _model.name = "adv_" + style;
            var from = src.transform;
            var to = _hairRenderer.transform;
            to.localPosition = from.localPosition;
            to.localRotation = from.localRotation;
            to.localScale = from.localScale;
            ApplyHair(MeshOf(src), texture);
            SetAccessory(accessory);
            return true;
        }

        /// <summary>写真用の決まった姿：立って正面を向き、ふつうの顔。mouthOpen なら「話しているほうの顔」（ふだん口を閉じている人は開いた口、ふだん開いている人は閉じた口。ふだんの顔と交互に出すと口が動いて見える）、eyesClosed なら目を閉じた顔にする。</summary>
        /// <returns>撮ってよければ true。目を閉じた絵を頼まれても、まばたきしない表情（笑顔など）なら false。</returns>
        public bool PoseForPhoto(bool mouthOpen, bool eyesClosed = false, string expression = null)
        {
            _posture = PostureMode.Stand;
            _walkBlend = 0f;
            _sitBlend = 0f;
            _animTime = 0f;
            ClearGesture();
            _talkBounceAmp = 0f;
            _sayText = "";
            SetExpression("normal");
            if (!string.IsNullOrEmpty(expression)) SetExpression(expression); // 知らない id なら、ふだんの顔のまま
            var shown = CurrentExpression;
            bool canShoot = !eyesClosed || shown == null || shown.CanBlink;
            _blinking = eyesClosed;
            _saying = mouthOpen;
            _photoMouth = null;
            if (mouthOpen)
            {
                // 本人の口：閉じた口なら大きく開いた口、もともと開いた口なら閉じた口。笑顔（開いた口）は閉じたほほえみ
                _sayMouthStep = UsesOwnMouth && !OwnMouthIsOpen ? 3 : 0;
                // 真剣・くやしい・涙：ふだんの口パクの絵は口の端が上がって笑って見えるので、笑わない口と入れ替える
                if (!UsesOwnMouth && shown != null && shown.Talk != "smile")
                    _photoMouth = shown.Mouth == "hen" ? "mouth_o_small" : "mouth_hen";
            }
            RefreshFace();
            _photoMouth = null;
            _saying = false;
            _blinking = false;
            ApplyPose(0f);
            return canShoot;
        }

        static Vector3 SafeNormalize(Vector3 v)
        {
            float m = v.magnitude;
            return m > 1e-12f ? v / m : Vector3.zero;
        }

        void CacheBones()
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in _model.GetComponentsInChildren<Transform>(true))
                if (!map.ContainsKey(t.name)) map[t.name] = t;

            _bones = new Transform[BoneNames.Length];
            _restRot = new Quaternion[BoneNames.Length];
            for (int i = 0; i < BoneNames.Length; i++)
            {
                if (map.TryGetValue(BoneNames[i], out var b))
                {
                    _bones[i] = b;
                    _restRot[i] = b.localRotation;
                }
            }
            if (_bones[3] != null) _armLRestPos = _bones[3].localPosition;
            if (_bones[5] != null) _armRRestPos = _bones[5].localPosition;
            if (_bones[2] != null) _headFromModel = _bones[2].worldToLocalMatrix * _model.transform.localToWorldMatrix;
        }

        /// <summary>
        /// ユニフォームの体を、胴と袖が 1 枚の布でつながった版（adv_uniform.fbx と adv_body_uniform.png）に替える。
        /// 無ければ今までの体のまま。
        /// </summary>
        void UseSmoothUniform()
        {
            if (_bodyRenderer == null || Resources.Load<GameObject>(ModelPathPrefix + UniformId) == null) return;
            var shape = LoadOutfit(UniformId);
            var texture = Resources.Load<Texture2D>(OutfitTexPathPrefix + UniformId);
            if (shape == null || texture == null || _bodyMat == null) return;
            var bones = new Transform[shape.BoneNames.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = FindUnder(_model.transform, shape.BoneNames[i]);
                if (bones[i] == null) return;
            }

            _bodyRenderer.sharedMesh = shape.Mesh;
            _bodyRenderer.bones = bones;
            _bodyMat.mainTexture = texture;
            _smoothUniform = true;
        }

        /// <summary>
        /// 片腕を動かす。上腕は上限で止め、残りはひじから先を上げる。上げるほど腕を回して、手のひらを前（親指を顔側）に向ける。
        /// 回さずに横へ上げると、手の甲が前に出て、ひじが逆に反って見える。
        /// raise＝元の形から上げる角度（下げるときは負）、side＝右腕 1・左腕 -1。
        /// </summary>
        void PoseArm(Transform upper, Transform fore, float raise, float side, float pitch, float forePitch, Vector3 fwd, Vector3 right, Vector3 up)
        {
            if (upper == null) return;
            float elbow = Mathf.Max(0f, raise - MaxUpperArmRaise) * ElbowShare;
            raise = Mathf.Min(raise, MaxUpperArmRaise);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(raise / MaxUpperArmRaise));

            if (k > 0f)
            {
                if (_smoothUniform && _outfit == AdvOutfit.Uniform)
                    upper.position += up * (ShoulderLift * k * _root.transform.lossyScale.y);
                if (fore != null) Turn(upper, (fore.position - upper.position).normalized, -side * ArmTwist * k);
            }

            Turn(upper, fwd, side * raise);
            if (Mathf.Abs(pitch) > 0.001f) Turn(upper, right, pitch);
            if (fore == null) return;
            if (k > 0f) Turn(fore, (fore.position - upper.position).normalized, -side * ArmTwist * k);
            if (elbow > 0f) Turn(fore, fwd, side * elbow);
            Turn(fore, right, forePitch);
        }

        static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
        }

        static float SrgbToLinear(float c)
        {
            return c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        }

        static Color RgbToColor(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        /// <summary>髪色（sRGB）を設定する。髪の線形ティント・髪の輪郭線色・眉の色を連動更新する。</summary>
        public void SetHairColor(Color srgb)
        {
            _hairColor = srgb;
            PaintAccessory();
            if (_hairMat != null)
            {
                float midLin = SrgbToLinear(150f / 255f);
                var tint = new Vector4(
                    SrgbToLinear(srgb.r) / midLin,
                    SrgbToLinear(srgb.g) / midLin,
                    SrgbToLinear(srgb.b) / midLin,
                    1f);
                _hairMat.SetVector("_HairTint", tint);
                _hairMat.SetColor("_OutlineColor", new Color(srgb.r * 0.66f, srgb.g * 0.66f, srgb.b * 0.66f, 1f));
            }
            if (_browMat != null)
            {
                _browMat.SetColor("_BrowColor", new Color(
                    srgb.r * 0.65f * _faceTint.r,
                    srgb.g * 0.65f * _faceTint.g,
                    srgb.b * 0.65f * _faceTint.b,
                    1f));
            }
        }

        /// <summary>装飾を付け替える（AdvAccessories.csv の id。空なら外す）。頭の骨に付くので、どの動きにも付いてくる。</summary>
        public void SetAccessory(string id)
        {
            id = id ?? "";
            if (id == _accessoryId) return;
            _accessoryId = "";
            if (_accessory != null) _accessory.SetActive(false);
            if (id.Length == 0 || _bones == null || _bones[2] == null) return;
            var mesh = AdvAccessory.MeshFor(id, _hairStyle);
            if (mesh == null) return;

            if (_accessory == null)
            {
                var shader = Shader.Find("SoccerLife/AdvToon");
                if (shader == null) return;
                _accessoryTex = new Texture2D(AdvAccessory.SwatchCount, 1, TextureFormat.RGBA32, false)
                {
                    name = "adv_accessory_colors", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                };
                _accessoryMat = new Material(shader) { name = "adv_accessory_toon", renderQueue = 2040 };
                _accessoryMat.mainTexture = _accessoryTex;
                _accessoryMat.SetColor("_Color", _bodyHairTint);
                _accessoryMat.SetColor("_ShadeColor", new Color(0.62f, 0.60f, 0.76f, 1f));
                _accessoryMat.SetFloat("_Threshold", 0.40f);
                _accessoryMat.SetFloat("_RimStrength", 0.05f);
                _accessoryMat.SetFloat("_HairTintOn", 0f);
                _accessoryMat.SetFloat("_KeyColorOn", 0f);
                _accessoryMat.SetColor("_OutlineColor", new Color(0.27f, 0.20f, 0.23f, 1f));
                _accessoryMat.SetFloat("_OutlineWidth", 0.0045f);

                _accessory = new GameObject("adv_accessory", typeof(MeshFilter), typeof(MeshRenderer));
                _accessory.layer = _root.layer;
                var r = _accessory.GetComponent<MeshRenderer>();
                r.sharedMaterial = _accessoryMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var t = _accessory.transform;
                t.SetParent(_bones[2], false);
                t.localPosition = _headFromModel.GetColumn(3);
                t.localRotation = _headFromModel.rotation;
                t.localScale = _headFromModel.lossyScale;
            }
            _accessory.GetComponent<MeshFilter>().sharedMesh = mesh;
            _accessory.SetActive(true);
            _accessoryId = id;
            PaintAccessory();
        }

        /// <summary>装飾の色見本を塗る。0 番は髪の色（猫耳・熊耳）。</summary>
        void PaintAccessory()
        {
            if (_accessoryTex == null) return;
            AdvAccessory.FillSwatches(_accessoryTex, new Color(
                Mathf.Clamp01(_hairColor.r * 1.1f), Mathf.Clamp01(_hairColor.g * 1.1f), Mathf.Clamp01(_hairColor.b * 1.1f), 1f));
        }

        /// <summary>時間帯などに合わせて体・髪・顔・眉の色味を軽く調整する（既定は白で無変化）。</summary>
        public void SetLightingTint(Color bodyHairTint, Color faceTint)
        {
            _bodyHairTint = bodyHairTint;
            _faceTint = faceTint;
            if (_bodyMat != null)
            {
                _bodyMat.SetColor("_Color", bodyHairTint);
                _bodyMat.SetColor("_FaceTint", faceTint);
            }
            if (_hairMat != null) _hairMat.SetColor("_Color", bodyHairTint);
            if (_accessoryMat != null) _accessoryMat.SetColor("_Color", bodyHairTint);
            if (_faceMat != null) _faceMat.SetColor("_Color", faceTint);
            if (_browMat != null)
            {
                _browMat.SetColor("_BrowColor", new Color(
                    _hairColor.r * 0.65f * faceTint.r,
                    _hairColor.g * 0.65f * faceTint.g,
                    _hairColor.b * 0.65f * faceTint.b,
                    1f));
            }
        }

        /// <summary>立ち・歩き・座るの姿勢を切り替える（約 0.25 秒でなめらかに補間）。</summary>
        public void SetPosture(PostureMode mode, bool immediate = false)
        {
            _posture = mode;
            if (immediate)
            {
                _walkBlend = mode == PostureMode.Walk ? 1f : 0f;
                _sitBlend = mode == PostureMode.Sit ? 1f : 0f;
            }
        }

        /// <summary>腕の形。優勝の場面で使う（Normal は今までの立ち姿）。</summary>
        public enum ArmPose
        {
            Normal,
            /// <summary>胸の前で物を持つ。</summary>
            Hold,
            /// <summary>両手を横に上げて喜ぶ。</summary>
            Cheer
        }

        ArmPose _armPose = ArmPose.Normal;
        float _armBlend;
        float _armSpread = 40f;
        float _armPitch;

        public void SetArms(ArmPose pose, bool immediate = false)
        {
            _armPose = pose;
            if (!immediate) return;
            _armBlend = pose == ArmPose.Normal ? 0f : 1f;
            _armSpread = ArmSpreadOf(pose);
            _armPitch = pose == ArmPose.Hold ? -66f : 0f;
        }

        // 正の数＝腕を下げる、負の数＝上げる
        static float ArmSpreadOf(ArmPose pose)
        {
            return pose == ArmPose.Hold ? 40f : pose == ArmPose.Cheer ? -82f : 28f;
        }

        /// <summary>歩いた距離に応じて歩きの足の位相を進める。</summary>
        public void AdvanceWalkDistance(float meters)
        {
            if (meters <= 0f) return;
            _walkPhase += meters * 10.5f;
        }

        /// <summary>体の動き（うなずく・首を振る・手を振る・跳ねる・肩を落とす・座る・立つ・驚く）を再生する。</summary>
        public bool PlayGesture(string gestureName)
        {
            if (string.IsNullOrEmpty(gestureName)) return false;
            switch (gestureName.Trim())
            {
                case "座る":
                    SetPosture(PostureMode.Sit);
                    ClearGesture();
                    return true;
                case "立つ":
                    SetPosture(PostureMode.Stand);
                    ClearGesture();
                    return true;
                case "うなずく":
                    _gestureName = "うなずく";
                    _gestureTime = 0f;
                    _gestureDuration = 0.70f;
                    return true;
                case "首を振る":
                    _gestureName = "首を振る";
                    _gestureTime = 0f;
                    _gestureDuration = 0.72f;
                    return true;
                case "手を振る":
                    _gestureName = "手を振る";
                    _gestureTime = 0f;
                    _gestureDuration = 1.00f;
                    return true;
                case "跳ねる":
                    _gestureName = "跳ねる";
                    _gestureTime = 0f;
                    _gestureDuration = 0.65f;
                    return true;
                case "肩を落とす":
                    _gestureName = "肩を落とす";
                    _gestureTime = 0f;
                    _gestureDuration = 0.90f;
                    return true;
                case "驚く":
                    _gestureName = "驚く";
                    _gestureTime = 0f;
                    _gestureDuration = 0.55f;
                    return true;
                default:
                    return false;
            }
        }

        public void ClearGesture()
        {
            _gestureName = "";
            _gestureTime = 0f;
            _gestureDuration = 0f;
        }

        public void SetLocalPosition(Vector3 localPos)
        {
            if (_root != null) _root.transform.localPosition = localPos;
        }

        public void SetYaw(float yawDeg)
        {
            if (_root != null) _root.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        }

        const float HeadLookSpeedDeg = 180f;
        float _headLook;       // 体の向きから、首だけを横へ回している角度
        float _headLookTarget;

        /// <summary>首だけを横へ向ける（体の向きからの角度。＋は SetYaw と同じ向き）。0 で元に戻る。うなずく・息の動きに足される。</summary>
        public void SetHeadLook(float yawDeg)
        {
            _headLookTarget = yawDeg;
        }

        public bool IsHeadTurning => Mathf.Abs(_headLook - _headLookTarget) > 0.01f;

        public void SetVisible(bool visible)
        {
            if (_root != null) _root.SetActive(visible);
        }

        /// <summary>日本語名（AdvExpressions.csv の name 列）または id で表情を切り替える。</summary>
        public bool TrySetExpressionByName(string nameOrId)
        {
            if (string.IsNullOrEmpty(nameOrId)) return false;
            string key = nameOrId.Trim();
            if (_expressionByName.TryGetValue(key, out int idx) || _expressionById.TryGetValue(key, out idx))
            {
                SetExpressionIndex(idx);
                return true;
            }
            return false;
        }

        /// <summary>ユニフォームのキー色を遊んでいるクラブのカラー（emblemIndex: 1〜20）に塗り替える。</summary>
        /// <param name="swap">シャツとパンツの色を入れ替える（試合で相手と色が近いときの 2 着目）。</param>
        public void ApplyClubColor(int emblemIndex, bool swap = false)
        {
            if (_bodyMat == null) return;
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return;
            int idx = Mathf.Clamp(emblemIndex - 1, 0, clubs.Length - 1);
            var club = clubs[idx];
            _bodyMat.SetFloat("_KeyColorOn", 1f);
            Color shirt = RgbToColor(swap ? club.Color2nd : club.Color1st);
            Color shorts = RgbToColor(swap ? club.Color1st : club.Color2nd);
            _bodyMat.SetColor("_ShirtColor", shirt);
            _bodyMat.SetColor("_ShortsColor", shorts);
            _bodyMat.SetColor("_SocksColor", shorts);
            _bodyMat.SetColor("_CleatColor", CleatColor);
        }

        /// <summary>クラブの 1 色目（ネクタイの色）。</summary>
        public static Color ClubFirstColor(int emblemIndex)
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return Color.red;
            return RgbToColor(clubs[Mathf.Clamp(emblemIndex - 1, 0, clubs.Length - 1)].Color1st);
        }

        /// <summary>クラブの 2 色目（ジャージの肩の色）。</summary>
        public static Color ClubSecondColor(int emblemIndex)
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return Color.white;
            return RgbToColor(clubs[Mathf.Clamp(emblemIndex - 1, 0, clubs.Length - 1)].Color2nd);
        }

        public AdvOutfit Outfit => _outfit;
        public bool IsSuit => _outfit == AdvOutfit.Suit;

        /// <summary>体をスーツに替える（false でユニフォームに戻す）。</summary>
        public bool SetSuit(bool on)
        {
            return SetOutfit(on ? AdvOutfit.Suit : AdvOutfit.Uniform);
        }

        /// <summary>
        /// 服を替える。頭・顔・髪・装飾・骨はそのまま、体の形と絵だけを差し替える。素材が使えなければ false で、今の服のまま。
        /// 色は、ユニフォームなら ApplyClubColor、ほかは SetOutfitColors で付け直す。
        /// </summary>
        public bool SetOutfit(AdvOutfit outfit)
        {
            if (outfit == _outfit) return true;
            if (_bodyRenderer == null || _bodyMat == null) return false;
            if (outfit == AdvOutfit.Uniform)
            {
                _bodyRenderer.sharedMesh = _uniformMesh;
                _bodyRenderer.bones = _uniformBones;
                _bodyMat.mainTexture = _uniformTex;
                _outfit = outfit;
                return true;
            }

            string id = OutfitId(outfit);
            var texture = Resources.Load<Texture2D>(OutfitTexPathPrefix + id);
            var shape = LoadOutfit(id);
            if (texture == null || shape == null)
            {
                Debug.LogWarning("[Adv] 服 " + id + " の体が使えないので、今の服のままにします");
                return false;
            }

            var bones = new Transform[shape.BoneNames.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = FindUnder(_model.transform, shape.BoneNames[i]);
                if (bones[i] != null) continue;
                Debug.LogWarning("[Adv] 服 " + id + " の骨 " + shape.BoneNames[i] + " が体にありません");
                return false;
            }

            // 元に戻すための控えは、ユニフォームのときだけ取る（服から服へ続けて替えても失わない）
            if (_outfit == AdvOutfit.Uniform)
            {
                _uniformMesh = _bodyRenderer.sharedMesh;
                _uniformBones = _bodyRenderer.bones;
                _uniformTex = _bodyMat.mainTexture;
            }

            _bodyRenderer.sharedMesh = shape.Mesh;
            _bodyRenderer.bones = bones;
            _bodyMat.mainTexture = texture;
            _outfit = outfit;
            return true;
        }

        /// <summary>スーツ（上着とズボン）・ネクタイ・靴の色。</summary>
        public void SetSuitColors(Color suit, Color tie, Color shoes)
        {
            SetOutfitColors(new AdvOutfitColors { Top = suit, Bottom = suit, Accent = tie, Shoes = shoes });
        }

        /// <summary>服の 4 つの色。ユニフォームのときは何もしない（ApplyClubColor を使う）。</summary>
        public void SetOutfitColors(AdvOutfitColors colors)
        {
            if (_bodyMat == null || _outfit == AdvOutfit.Uniform) return;
            _bodyMat.SetFloat("_KeyColorOn", 1f);
            _bodyMat.SetColor("_ShirtColor", colors.Top);
            _bodyMat.SetColor("_ShortsColor", colors.Bottom);
            _bodyMat.SetColor("_SocksColor", colors.Accent);
            _bodyMat.SetColor("_CleatColor", colors.Shoes);
        }

        static string OutfitId(AdvOutfit outfit)
        {
            switch (outfit)
            {
                case AdvOutfit.Track: return "track";
                case AdvOutfit.CasualMale: return "hoodie";
                case AdvOutfit.CasualFemale: return "knit";
                case AdvOutfit.YukataFemale: return "yukataf";
                case AdvOutfit.YukataMale: return "yukatam";
                case AdvOutfit.Witch: return "witch";
                case AdvOutfit.Vampire: return "vampire";
                default: return "suit";
            }
        }

        /// <summary>服の形を読み、骨の元の姿勢を今の体に合わせ直す（書き出しごとの骨の向きや大きさの違いを消す）。</summary>
        OutfitShape LoadOutfit(string id)
        {
            OutfitShape shape;
            if (OutfitShapes.TryGetValue(id, out shape) && shape.Mesh != null) return shape;
            var model = Resources.Load<GameObject>(ModelPathPrefix + id);
            var body = Resources.Load<GameObject>(ModelPathPrefix + _hairStyle);
            if (model == null || body == null) return null;
            SkinnedMeshRenderer source = null;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name.StartsWith("adv_body")) source = r;
            if (source == null || source.sharedMesh == null) return null;

            var mesh = UnityEngine.Object.Instantiate(source.sharedMesh);
            mesh.name = "adv_" + id + "_shared";
            mesh.hideFlags = HideFlags.DontSave;
            var from = source.bones;
            var names = new string[from.Length];
            var binds = mesh.bindposes;
            for (int i = 0; i < from.Length; i++)
            {
                names[i] = from[i].name;
                var to = FindUnder(body.transform, names[i]);
                if (to == null)
                {
                    Debug.LogWarning("[Adv] 服 " + id + " の骨 " + names[i] + " が体にありません");
                    DestroySafe(mesh);
                    return null;
                }

                binds[i] = RestMatrix(body.transform, to).inverse * RestMatrix(model.transform, from[i]) * binds[i];
            }

            mesh.bindposes = binds;
            MarkFace(mesh, body.transform, names);
            shape = new OutfitShape { Mesh = mesh, BoneNames = names };
            OutfitShapes[id] = shape;
            return shape;
        }

        /// <summary>
        /// 顔の正面の点に、UV2 の x で印（0〜1）を付ける。顔の絵が塗られていないおでこを、顔の絵と同じ色で描くため（SoccerLife/AdvToon の face）。
        /// 印は、頭の骨に付き、前を向き、あごより上にある点。横へ回りこむほど 0 に近づく。
        /// </summary>
        static void MarkFace(Mesh mesh, Transform body, string[] boneNames)
        {
            int head = Array.IndexOf(boneNames, "head");
            var bone = head >= 0 ? FindUnder(body, "head") : null;
            if (bone == null) return;
            var rest = RestMatrix(body, bone);
            float headHeight = rest.MultiplyPoint3x4(Vector3.zero).y; // 頭の骨の付け根。背を 1 としたとき 0.42
            if (headHeight <= 0f) return;
            var toModel = rest * mesh.bindposes[head];
            var verts = mesh.vertices;
            var normals = mesh.normals;
            var weights = mesh.boneWeights;
            if (normals.Length != verts.Length || weights.Length != verts.Length) return;
            var marks = new List<Vector2>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                var w = weights[i];
                float onHead = (w.boneIndex0 == head ? w.weight0 : 0f) + (w.boneIndex1 == head ? w.weight1 : 0f)
                    + (w.boneIndex2 == head ? w.weight2 : 0f) + (w.boneIndex3 == head ? w.weight3 : 0f);
                float mark = 0f;
                if (onHead > 0.5f)
                {
                    float height = toModel.MultiplyPoint3x4(verts[i]).y / headHeight * 0.42f;
                    float front = toModel.MultiplyVector(normals[i]).normalized.z; // モデルの前は +Z
                    mark = SmoothRange(-0.05f, 0.35f, front) * SmoothRange(0.46f, 0.50f, height);
                }

                marks.Add(new Vector2(mark, 0f));
            }

            mesh.SetUVs(1, marks);
        }

        static float SmoothRange(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        /// <summary>元の姿勢での、骨の座標 → モデルを置いた場所の座標（モデルの大きさを含む）。</summary>
        static Matrix4x4 RestMatrix(Transform model, Transform bone)
        {
            return Matrix4x4.Scale(model.localScale) * model.worldToLocalMatrix * bone.localToWorldMatrix;
        }

        static Transform FindUnder(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>目・眉・口をその人のものにする（AdvLook.FaceFor）。呼ばれないうちは AdvLook.DefaultFace。</summary>
        public void SetFace(AdvFace face)
        {
            if (_face.Same(face)) return;
            _face = face;
            RefreshFace();
        }

        /// <summary>本人の口を使う表情か（ふつうの口の表情だけ）。</summary>
        bool UsesOwnMouth
        {
            get
            {
                var exp = CurrentExpression;
                return exp != null && exp.Mouth == "normal";
            }
        }

        string[] TalkMouths
        {
            get
            {
                int number;
                string id = _face.Mouth ?? "";
                if (id.Length < 2 || !int.TryParse(id.Substring(1), out number)) number = 1;
                return OwnTalkMouths[Mathf.Clamp(number, 1, OwnTalkMouths.Length) - 1];
            }
        }

        /// <summary>ふだんの口が開いているか。</summary>
        bool OwnMouthIsOpen => TalkMouths[0] != OwnMouth;

        public void SetExpression(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (_expressionById.TryGetValue(id, out int idx))
                SetExpressionIndex(idx);
        }

        public void SetExpressionIndex(int index)
        {
            if (_expressions.Count == 0) return;
            int nextIndex = ((index % _expressions.Count) + _expressions.Count) % _expressions.Count;
            if (nextIndex == _expIndex) return;

            var prev = CurrentExpression;
            bool wasClosed = prev != null && !prev.CanBlink;
            _expIndex = nextIndex;
            _blinking = false;
            _blinkLeft = 0f;
            _doubleBlinkPending = false;
            _inSecondBlink = false;

            var next = CurrentExpression;
            if (wasClosed && next != null && next.CanBlink && (_blinkWait > AfterClosedBlinkMax || _blinkWait <= 0f))
                _blinkWait = UnityEngine.Random.Range(AfterClosedBlinkMin, AfterClosedBlinkMax);
            else if (_blinkWait <= 0f)
                _blinkWait = UnityEngine.Random.Range(BlinkMinInterval, BlinkMaxInterval);

            RefreshFace();
        }

        /// <summary>台詞の文字送りと口パクを始める。pauseAtPunctuation=true で句読点の間を取る（劇のセリフ用）。</summary>
        public void Say(string text, bool pauseAtPunctuation = false)
        {
            _sayText = text ?? "";
            _pauseAtPunctuation = pauseAtPunctuation;
            _sayPauseLeft = 0f;
            if (_sayText.Length == 0)
            {
                _saying = false;
                _sayShownChars = 0;
                RefreshFace();
                return;
            }
            _saying = true;
            _sayShownChars = 0;
            _sayCharTimer = 0f;
            _sayMouthTimer = 0f;
            if (UsesOwnMouth)
            {
                // ふだん口が開いている人は、閉じるところから話し始める
                _sayMouthStep = OwnMouthIsOpen ? 0 : 1;
                _sayMouthPrev = _sayMouthStep;
            }
            else
            {
                _sayMouthStep = 1;
                _sayMouthPrev = 0;
            }
            _sayMouthSinceClosed = _sayMouthStep == 0 ? 0 : 1;
            RefreshFace();
        }

        /// <summary>文字送り途中のセリフを即座に全文表示し、口パクを終了する。</summary>
        public void CompleteSpeech()
        {
            if (!_saying) return;
            _sayShownChars = _sayText.Length;
            _sayPauseLeft = 0f;
            _saying = false;
            RefreshFace();
        }

        public void StopSay()
        {
            _saying = false;
            _sayText = "";
            _sayShownChars = 0;
            _sayPauseLeft = 0f;
            RefreshFace();
        }

        static bool IsCommaPunctuation(char ch)
        {
            return ch == '、';
        }

        static bool IsSentencePunctuation(char ch)
        {
            return ch == '。' || ch == '！' || ch == '？' || ch == '…' || ch == '!' || ch == '?';
        }

        static bool IsPausePunctuation(char ch)
        {
            return IsCommaPunctuation(ch) || IsSentencePunctuation(ch);
        }

        int PickNextMouthStep()
        {
            int next;
            if (UsesOwnMouth)
            {
                // 同じ段階は続けない。閉じる（段階 0）が 3 回続けて出なかったら、次は必ず閉じる
                if (_sayMouthSinceClosed >= 3 && _sayMouthPrev != 0) next = 0;
                else if (_sayMouthPrev < 0) next = UnityEngine.Random.Range(0, 4);
                else next = (_sayMouthPrev + UnityEngine.Random.Range(1, 4)) % 4;
            }
            else
            {
                // 0 と 3 が連続しすぎないようランダムに選ぶ
                next = UnityEngine.Random.Range(0, 4);
                if ((next == 0 && _sayMouthPrev == 0) || (next == 3 && _sayMouthPrev == 3))
                    next = UnityEngine.Random.Range(1, 3);
            }
            _sayMouthPrev = next;
            _sayMouthSinceClosed = next == 0 ? 0 : _sayMouthSinceClosed + 1;
            return next;
        }

        public void Tick(float dt)
        {
            if (_disposed || _model == null) return;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            _animTime += dt;

            bool faceDirty = false;
            var exp = CurrentExpression;

            // まばたき（can_blink == 1 の表情だけ）
            if (exp != null && exp.CanBlink)
            {
                if (_blinking)
                {
                    _blinkLeft -= dt;
                    if (_blinkLeft <= 0f)
                    {
                        _blinking = false;
                        if (_doubleBlinkPending)
                        {
                            _doubleBlinkPending = false;
                            _inSecondBlink = true;
                            _blinkWait = DoubleBlinkGap;
                        }
                        else
                        {
                            _inSecondBlink = false;
                            _blinkWait = UnityEngine.Random.Range(BlinkMinInterval, BlinkMaxInterval);
                        }
                        faceDirty = true;
                    }
                }
                else
                {
                    _blinkWait -= dt;
                    if (_blinkWait <= 0f)
                    {
                        _blinking = true;
                        _blinkLeft = BlinkDuration;
                        _doubleBlinkPending = !_inSecondBlink && UnityEngine.Random.value < DoubleBlinkChance;
                        _inSecondBlink = false;
                        faceDirty = true;
                    }
                }
            }
            else if (_blinking)
            {
                _blinking = false;
                _doubleBlinkPending = false;
                _inSecondBlink = false;
                faceDirty = true;
            }

            // 口パクと 1 文字ずつのテキスト送り
            if (_saying)
            {
                if (_sayPauseLeft > 0f)
                {
                    _sayPauseLeft -= dt;
                    if (_sayMouthStep != 0)
                    {
                        _sayMouthStep = 0;
                        _sayMouthPrev = 0;
                        faceDirty = true;
                    }
                    _sayMouthTimer = 0f;
                }
                else
                {
                    _sayCharTimer += dt;
                    while (_sayCharTimer >= CharRevealInterval && _sayShownChars < _sayText.Length)
                    {
                        _sayCharTimer -= CharRevealInterval;
                        _sayShownChars++;
                        if (_pauseAtPunctuation && _sayShownChars < _sayText.Length)
                        {
                            char revealed = _sayText[_sayShownChars - 1];
                            if (IsCommaPunctuation(revealed))
                            {
                                _sayPauseLeft = CommaPauseSeconds;
                                _sayCharTimer = 0f;
                                break;
                            }
                            if (IsSentencePunctuation(revealed))
                            {
                                _sayPauseLeft = SentencePauseSeconds;
                                _sayCharTimer = 0f;
                                break;
                            }
                        }
                    }

                    if (_sayShownChars >= _sayText.Length)
                    {
                        _saying = false;
                        _sayPauseLeft = 0f;
                        faceDirty = true;
                    }
                    else
                    {
                        char cur = _sayText[Mathf.Max(0, _sayShownChars - 1)];
                        if (_sayPauseLeft > 0f || IsPausePunctuation(cur))
                        {
                            if (_sayMouthStep != 0)
                            {
                                _sayMouthStep = 0;
                                _sayMouthPrev = 0;
                                faceDirty = true;
                            }
                            _sayMouthTimer = 0f;
                        }
                        else
                        {
                            _sayMouthTimer += dt;
                            if (_sayMouthTimer >= MouthStepInterval)
                            {
                                _sayMouthTimer -= MouthStepInterval;
                                int next = PickNextMouthStep();
                                if (next != _sayMouthStep)
                                {
                                    _sayMouthStep = next;
                                    faceDirty = true;
                                }
                            }
                        }
                    }
                }
            }

            if (faceDirty) RefreshFace();
            ApplyPose(dt);
        }

        void RefreshFace()
        {
            var exp = CurrentExpression;
            if (exp == null || _composer == null) return;

            string mouthId;
            if (UsesOwnMouth)
            {
                string talk = _saying ? TalkMouths[Mathf.Clamp(_sayMouthStep, 0, 3)] : OwnMouth;
                mouthId = talk == OwnMouth ? "mouth_" + _face.Mouth : "mouth_talk_" + talk;
            }
            else if (_saying)
            {
                string talkKind = string.IsNullOrEmpty(exp.Talk) ? "normal" : exp.Talk;
                mouthId = "mouth_talk_" + talkKind + "_" + Mathf.Clamp(_sayMouthStep, 0, 3);
            }
            else
            {
                mouthId = "mouth_" + exp.Mouth;
            }
            if (_photoMouth != null) mouthId = _photoMouth;
            string markId = string.IsNullOrEmpty(exp.Mark) ? "" : ("mark_" + exp.Mark);
            // 怒り（05）と困り（06）の眉は表情のもの。ふだんの眉（01）のときだけ本人の眉にする
            string browId = string.IsNullOrEmpty(exp.Brow) ? "" : ("brow_" + (exp.Brow == "01" ? _face.Brow : exp.Brow));

            _composer.ComposeFace(EyesFor(exp), mouthId, markId, exp.Blush);
            _composer.ComposeBrow(browId, exp.BrowDy);
        }

        /// <summary>表情の目を、本人の目に読み替える。笑顔や驚きなど、目の形そのものが変わる表情は表のまま。</summary>
        AdvFaceComposer.EyeParts EyesFor(ExpressionDef exp)
        {
            if (_blinking) return new AdvFaceComposer.EyeParts { Eyes = "eyes_closed" };
            var parts = AdvFaceComposer.OwnEyes(_face);
            switch (exp.Eyes)
            {
                case "normal": break;
                case "heart": parts.Over = "over_heart"; break;
                case "sparkle": parts.Over = "over_sparkle"; break;
                case "wink":
                    parts.Over = "eyes_winkline";
                    parts.RightHalf = true;
                    break;
                default: return new AdvFaceComposer.EyeParts { Eyes = "eyes_" + exp.Eyes };
            }
            return parts;
        }

        /// <summary>
        /// 体の動きを外（試合の SoccerPoseRig）に任せる。骨を元の姿勢に戻してモデルを返し、これ以降は立ち・歩き・ジェスチャーを付けない。
        /// 表情・まばたき・口パクは今までどおり動く。EndExternalPose で元に戻せる。
        /// </summary>
        public Transform BeginExternalPose()
        {
            if (_model == null || _bones == null) return null;
            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i] != null) _bones[i].localRotation = _restRot[i];
            ResetShoulders();
            _model.transform.localPosition = _baseModelPos;
            _externalPose = true;
            return _model.transform;
        }

        /// <summary>外からの姿勢を解除し、立ち・歩き・ジェスチャーに戻る。</summary>
        public void EndExternalPose()
        {
            if (!_externalPose) return;
            _externalPose = false;
            if (_model == null || _bones == null) return;
            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i] != null) _bones[i].localRotation = _restRot[i];
            ResetShoulders();
            _model.transform.localPosition = _baseModelPos;
        }

        public Transform FindBone(string boneName)
        {
            int i = Array.IndexOf(BoneNames, boneName);
            return i >= 0 && _bones != null ? _bones[i] : null;
        }

        static void Turn(Transform b, Vector3 worldAxis, float deg)
        {
            if (b == null) return;
            var p = b.parent;
            var localAxis = p != null ? Quaternion.Inverse(p.rotation) * worldAxis : worldAxis;
            b.localRotation = Quaternion.AngleAxis(deg, localAxis) * b.localRotation;
        }

        void ResetShoulders()
        {
            if (_bones[3] != null) _bones[3].localPosition = _armLRestPos;
            if (_bones[5] != null) _bones[5].localPosition = _armRRestPos;
        }

        void ApplyPose(float dt)
        {
            if (_bones == null || _model == null) return;
            if (_externalPose) return; // 試合の動き（SoccerPoseRig）が骨を動かしている
            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i] != null) _bones[i].localRotation = _restRot[i];
            ResetShoulders();

            // 姿勢の補間（約 0.25 秒でなめらかにつなぐ）
            float blendStep = dt / PostureBlendDuration;
            _walkBlend = Mathf.MoveTowards(_walkBlend, _posture == PostureMode.Walk ? 1f : 0f, blendStep);
            _sitBlend = Mathf.MoveTowards(_sitBlend, _posture == PostureMode.Sit ? 1f : 0f, blendStep);

            // ジェスチャー進行
            float gNorm = 0f;
            bool hasGesture = !string.IsNullOrEmpty(_gestureName);
            if (hasGesture)
            {
                _gestureTime += dt;
                if (_gestureTime >= _gestureDuration)
                {
                    _gestureName = "";
                    hasGesture = false;
                }
                else
                {
                    gNorm = Mathf.Clamp01(_gestureTime / Mathf.Max(_gestureDuration, 0.01f));
                }
            }

            // 骨の添字：0=hips, 1=spine, 2=head, 3=upperarm.L, 4=forearm.L, 5=upperarm.R, 6=forearm.R,
            //           7=thigh.L, 8=shin.L, 9=thigh.R, 10=shin.R
            var rootRot = _root.transform.rotation;
            Vector3 fwd = rootRot * Vector3.forward;
            Vector3 right = rootRot * Vector3.right;
            Vector3 up = rootRot * Vector3.up;

            // 呼吸（spine ±1°、約 2.6 秒周期）＋ 頭の小さなゆれ
            float breath = Mathf.Sin(_animTime * (Mathf.PI * 2f / 2.6f));
            float headSway = Mathf.Sin(_animTime * (Mathf.PI * 2f / 3.9f) + 0.7f);

            float w = _walkBlend;
            float sit = _sitBlend;
            float s = Mathf.Sin(_walkPhase);
            float c = Mathf.Cos(_walkPhase);

            // 親から子への順で回転を適用
            if (w > 0.001f) Turn(_bones[0], up, 6f * s * w);

            float spineYaw = 6f * (1f - w) - 9f * s * w;
            float spinePitch = breath * 1.0f;
            float headPitch = breath * 0.5f;
            _headLook = Mathf.MoveTowards(_headLook, _headLookTarget, HeadLookSpeedDeg * dt);
            float headYaw = _headLook;
            float headRoll = headSway * 1.1f; // 立っているときの頭はまっすぐ（前は 4 度かたむけていた。ユーザー指摘でやめた）
            float armLSpread = 28f + breath * 0.6f;
            float armRSpread = -28f - breath * 0.6f;
            float armLPitch = 28f * s * w;
            float armRPitch = -28f * s * w;
            float forearmLPitch = -18f - 8f * w;
            float forearmRPitch = -18f - 8f * w;
            float extraLift = 0f;
            float bodyLean = 0f;

            if (hasGesture)
            {
                float env = Mathf.Sin(gNorm * Mathf.PI);
                switch (_gestureName)
                {
                    case "うなずく":
                        headPitch += 16f * Mathf.Max(0f, Mathf.Sin(gNorm * Mathf.PI * 4f));
                        break;
                    case "首を振る":
                        headYaw += 18f * Mathf.Sin(gNorm * Mathf.PI * 4f) * env;
                        break;
                    case "手を振る":
                        // 上腕は上限で止まるので、ひじから先が 6〜42 度で左右に振れる。体は反対側へ少しかたむける
                        armRSpread = Mathf.Lerp(armRSpread, 80f + 22f * Mathf.Sin(gNorm * Mathf.PI * 6f), env);
                        forearmRPitch = Mathf.Lerp(forearmRPitch, 0f, env);
                        bodyLean = 5f * env;
                        headRoll -= 3.5f * env;
                        break;
                    case "跳ねる":
                        extraLift += 0.09f * Mathf.Abs(Mathf.Sin(gNorm * Mathf.PI * 2f));
                        break;
                    case "肩を落とす":
                        spinePitch += 10f * env;
                        headPitch += 12f * env;
                        extraLift -= 0.018f * env;
                        break;
                    case "驚く":
                        spinePitch -= 8f * env;
                        headPitch -= 6f * env;
                        extraLift += 0.055f * Mathf.Sin(Mathf.Min(1f, gNorm * 2.2f) * Mathf.PI);
                        break;
                }
            }

            // 腕の形（優勝の場面）。体のひねりは、持った物がずれないように止める
            float armStep = dt / 0.35f;
            _armBlend = Mathf.MoveTowards(_armBlend, _armPose == ArmPose.Normal ? 0f : 1f, armStep);
            if (_armBlend > 0.001f)
            {
                _armSpread = Mathf.MoveTowards(_armSpread, ArmSpreadOf(_armPose), armStep * 145f);
                _armPitch = Mathf.MoveTowards(_armPitch, _armPose == ArmPose.Hold ? -66f : 0f, armStep * 66f);
                float wave = _armPose == ArmPose.Cheer ? 16f * Mathf.Sin(_animTime * 5.2f) : 0f;
                spineYaw *= 1f - _armBlend;
                armLSpread = Mathf.Lerp(armLSpread, _armSpread + wave, _armBlend);
                armRSpread = Mathf.Lerp(armRSpread, -(_armSpread - wave), _armBlend);
                armLPitch = Mathf.Lerp(armLPitch, _armPitch, _armBlend);
                armRPitch = Mathf.Lerp(armRPitch, _armPitch, _armBlend);
                forearmLPitch = Mathf.Lerp(forearmLPitch, 0f, _armBlend);
                forearmRPitch = Mathf.Lerp(forearmRPitch, 0f, _armBlend);
            }

            Turn(_bones[1], up, spineYaw);
            Turn(_bones[1], right, spinePitch);

            if (bodyLean > 0.001f) Turn(_bones[1], fwd, bodyLean);

            PoseArm(_bones[3], _bones[4], -armLSpread, -1f, armLPitch, forearmLPitch, fwd, right, up);
            PoseArm(_bones[5], _bones[6], armRSpread, 1f, armRPitch, forearmRPitch, fwd, right, up);

            Turn(_bones[2], fwd, headRoll);
            Turn(_bones[2], right, headPitch);
            if (Mathf.Abs(headYaw) > 0.001f) Turn(_bones[2], up, headYaw);

            // 脚：座り（thigh を前へ 80°上げて左右へ 30°ずつ開く、shin は 0°）と歩き（太もも・ひざの前後振り）
            float thighLPitch = -30f * s * w + SitThighPitch * sit;
            float thighRPitch = 30f * s * w + SitThighPitch * sit;
            float shinLPitch = 40f * Mathf.Max(0f, -c) * w;
            float shinRPitch = 40f * Mathf.Max(0f, c) * w;
            if (Mathf.Abs(thighLPitch) > 0.001f) Turn(_bones[7], right, thighLPitch);
            if (sit > 0.001f) Turn(_bones[7], up, -SitLegOpen * sit);
            if (Mathf.Abs(shinLPitch) > 0.001f) Turn(_bones[8], right, shinLPitch);
            if (Mathf.Abs(thighRPitch) > 0.001f) Turn(_bones[9], right, thighRPitch);
            if (sit > 0.001f) Turn(_bones[9], up, SitLegOpen * sit);
            if (Mathf.Abs(shinRPitch) > 0.001f) Turn(_bones[10], right, shinRPitch);

            // 話している間は体を少しはずませる（立ち絵のふわふわ相当）＋ 歩きの小さな上下
            _talkBounceAmp = Mathf.MoveTowards(_talkBounceAmp, _saying ? 1f : 0f, dt * 6f);
            float talkLift = 0f;
            if (_talkBounceAmp > 0.001f)
            {
                _talkBouncePhase += dt * 11f;
                talkLift = Mathf.Abs(Mathf.Sin(_talkBouncePhase)) * 0.014f * _talkBounceAmp;
            }
            else
            {
                _talkBouncePhase = 0f;
            }
            float walkLift = 0.02f * Mathf.Abs(c) * w;
            _model.transform.localPosition = _baseModelPos + Vector3.up * (talkLift + walkLift + extraLift);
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
            if (_root != null) { DestroySafe(_root); _root = null; }
            _model = null;
            _accessory = null;
            if (_accessoryMat != null) { DestroySafe(_accessoryMat); _accessoryMat = null; }
            if (_accessoryTex != null) { DestroySafe(_accessoryTex); _accessoryTex = null; }
            _hairRenderer = null;
            _bodyRenderer = null;
            _uniformMesh = null;
            _uniformBones = null;
            _uniformTex = null;
            if (_bodyMat != null) { DestroySafe(_bodyMat); _bodyMat = null; }
            if (_hairMat != null) { DestroySafe(_hairMat); _hairMat = null; }
            if (_faceMat != null) { DestroySafe(_faceMat); _faceMat = null; }
            if (_browMat != null) { DestroySafe(_browMat); _browMat = null; }
            if (_composer != null) _composer.Dispose();
        }
    }
}
