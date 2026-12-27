using System.Collections.Generic;
using System.IO;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.UI;
using SoccerClub.World;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Characters
{
    /// <summary>
    /// 端末での負荷テスト：ゲーム本編のメイン画面に 3D キャラを指定の数だけ歩かせ、FPS を画面に出す。
    /// デバッグメニュー「3D負荷テスト」から呼ぶ（Main3DHook.Request）。
    /// 3D は専用カメラで RenderTexture に描き、メイン画面の背景と 2D キャラの上に重ねる（GUI.DrawTexture）。
    /// キャラは Resources/Load3D/char3d_load（char20v6 の体 2k＋髪 1k、走りのアニメ）。
    /// 敷地は Resources/Load3D/site_lv1・site_lv3（Blender で作った4施設。ピッチは実物の1/5、キャラの背の高さ＝1）。
    /// </summary>
    public sealed class Main3DLoadTest : MonoBehaviour
    {
        const string PrefabPath = "Load3D/char3d_load";
        const int Layer = 30;
        const float WindowSeconds = 5f;

        // 歩く範囲（地面の座標）とカメラ
        static readonly Vector2 AreaX = new Vector2(-10f, 10f);
        static readonly Vector2 AreaZ = new Vector2(-5f, 9f);   // +z が奥
        // 透視カメラ：低めの角度で顔が見えるようにし、奥のキャラほど小さく映して奥行きを出す
        const float Fov = 25f;
        const float Tilt = 20f;
        const float Distance = 22f;   // 手前中央のキャラの高さが約 120px
        const float Speed = 1.4f;

        sealed class Walker
        {
            public GameObject Go;
            public Vector3 Target;
            public float Wait;
            public WalkRig Rig;     // 新しい 2 頭身キャラの骨（旧モデルのときは null）
            public float Phase;     // 歩きの周期（ラジアン）
            public float Amp;       // 歩きの大きさ（0＝止まっている、1＝歩いている）
            public float Stuck;     // ほとんど進めなかった連続時間（秒）
            public Vector3 LastPos; // 前フレームの位置
        }

        /// <summary>新しい 2 頭身キャラの骨。歩きはコードで骨を回して作る（アニメのファイルは使わない）。</summary>
        sealed class WalkRig
        {
            public static readonly string[] Names =
            {
                "hips", "spine", "head",
                "thigh.L", "shin.L", "thigh.R", "shin.R",
                "upperarm.L", "forearm.L", "upperarm.R", "forearm.R",
            };
            public Transform Root;
            public Transform[] Bones;
            public Quaternion[] Rest;
            public Vector3 RootPos;
        }

        const float NewModelSpeed = 0.6f;   // 新しいキャラは歩く速さを 0.6 倍に（足の動きと合わせるため）
        const float Stride = 0.5f;          // 1 周期（2 歩）で進む距離（背の高さに対する割合）
        // キャラ同士のぶつかり防止・よけの定数
        const float CharWidthRatio = 0.54f;         // 背の高さ 1 あたりの体の幅（2頭身の体＋頭の実測）
        const float CharGapRatio = 0.15f;           // 体の幅に対するすき間
        const float AvoidRangeFactor = 2.5f;        // よけ始める距離（半径の和の 2.5 倍以内）
        const float AvoidTurnSpeed = 360f;          // 向きを変える速さの上限（度/秒）
        const float HeadOnDotLimit = -0.5f;         // 正面から来る判定（歩く向きの内積が -0.5 より小さい）
        const float HeadOnCosHalfAngle = 0.5f;      // 正面 60 度以内（cos 60° = 0.5）
        const float StuckSeconds = 1.5f;            // ほとんど進めない状態が続いたら行き先を選び直す秒数
        const float WaitPushFactor = 0.25f;         // 立ち止まっている（Wait 中の）キャラが押されたときに動く割合
        float CharRadius => _unit * CharScale * CharWidthRatio * (0.5f + CharGapRatio);

        readonly List<Walker> _walkers = new List<Walker>();
        readonly Queue<float> _frames = new Queue<float>();
        float _frameSum;
        GameObject _prefab;
        Camera _cam;
        Light _light;
        RenderTexture _rt;
        int _count = -1;          // -1 = テストしていない
        int _lastDrawFrame = -10;
        int _layerFrames;
        long _tris;
        GUIStyle _style;
        readonly GUIContent _statsContent = new GUIContent();
        string _line = "";
        float _logTimer;

        // 敷地（Main3DHook.Site）
        GameObject _site;
        int _siteLv;
        long _siteTris;
        float _unit = 1f;                       // 敷地の 1（Blender の単位＝キャラの背の高さ）が Unity で何になるか
        Vector3 _back = Vector3.forward;        // 敷地の奥の向き
        bool _flip;
        bool _ambientSaved;
        UnityEngine.Rendering.AmbientMode _ambientMode;
        Color _ambientColor;
        float _savedShadowDistance;
        int _savedShadowCascades;
        ShadowResolution _savedShadowResolution;
        bool _mainRenderSuspended;
        bool _appPaused;
        const float SiteWidth = 165.6f;          // Blender での敷地の幅（地面の端から端）
        // 敷地のカメラ（案A：寄った画面を指で動かす）。キャラの背の高さ＝1 の単位
        const float SiteFov = 30f;
        // カメラの距離・見下ろしの角度・キャラの倍率は端末で選べるようにする（デバッグメニューで順に切り替え）
        static readonly float[] SiteDistances = { 80f, 100f, 130f, 160f };
        static readonly float[] SiteTilts = { 25f, 35f, 45f };
        int _tiltIdx = 1;
        float SiteTilt => _mainMode ? _mainAngle : SiteTilts[_tiltIdx];
        static readonly float[] CharScales = { 3f, 4f, 5f, 6f };
        int _distIdx = 1;                         // 100：80 でも引き足りなかった（ユーザー、v0.31.4）
        int _scaleIdx = 3;                        // ×6：2026-12-16 ユーザー決定（距離100・角度35・×6）
        float SiteDistance => _mainMode ? _mainDistance : SiteDistances[_distIdx];
        float CharScale => _site != null ? CharScales[_scaleIdx] : 1f;
        Vector2 _look;                            // 注視点（横, 奥行き）。Blender の (x, y) と同じ向き
        Vector2 _lookFar;                         // 反対側から見るときの注視点
        bool _dragging;
        Vector3 _dragLast;
        GameObject _ground;
        Mesh _groundMesh;
        // 新しい2頭身（base2 の体＋カツラ＋顔パーツ）
        const float BodyHeightRatio = 0.855f;   // m02（char2_m）の体の高さ ÷ 髪込みの高さ（1.0 ÷ 1.17）。今までの m02 のキャラと同じ体の大きさにするため
        bool _newModel;
        readonly List<GameObject> _newChars = new List<GameObject>();
        // 性別ごとの髪型候補（0＝男性 14 種、1＝女性 12 種）。増やすときはここに足すだけ
        static readonly string[][] HairIdsByGender =
        {
            new[] { "m02", "m01", "m03", "m04", "m05", "m06", "m07", "m08", "m09", "m10", "u01", "u02", "u03", "u04" },
            new[] { "w05", "w01", "w02", "w04", "w06", "w07", "w08", "w09", "u01", "u02", "u03", "u04" },
        };
        readonly Dictionary<string, GameObject> _charPrefabs = new Dictionary<string, GameObject>();
        enum MainBodyOutfit { Uniform, Suit, Track }
        struct SuitPalette
        {
            public Color Suit;
            public Color Shoe;
        }

        // テクスチャは FBX に埋め込むと読み込まれなかった（顔と体が真っ白）ので、別の PNG を貼る
        Material _matBody;
        Material _matTrackBody;
        readonly Dictionary<MainBodyOutfit, GameObject> _bodyPrefabs = new Dictionary<MainBodyOutfit, GameObject>();
        readonly Dictionary<ulong, Material> _matSuitBodies = new Dictionary<ulong, Material>();
        readonly Dictionary<Material, SuitPalette> _suitMatPalettes = new Dictionary<Material, SuitPalette>();
        // 2頭身キャラのユニフォームに使うクラブ色（0〜19。手動切替していなければ遊んでいるクラブ）
        int _clubColorIdx;
        bool _clubColorManual;
        static readonly Color CleatColor = new Color(0.13f, 0.13f, 0.16f, 1f);
        // トゥーン（SoccerLife/Toon、Resources/Load3D/SoccerLifeToon.shader）。デバッグメニューで元の塗りと切り替える
        // 見た目：0＝ハイブリッド（背景はジオラマ調、キャラはトゥーン。2026-12-16 決定）、1＝全部トゥーン、2＝元の塗り
        int _renderStyle = 0;
        static readonly string[] StyleNames = { "ハイブリッド", "トゥーン", "標準" };
        bool _toon => _renderStyle != 2;
        Shader _dioShader;
        readonly Dictionary<Material, Material> _dioMats = new Dictionary<Material, Material>();
        Shader _toonShader;
        readonly Dictionary<Renderer, Material[]> _origMats = new Dictionary<Renderer, Material[]>();
        readonly Dictionary<Material, Material> _toonMats = new Dictionary<Material, Material>();
        const float OutlineWidth = 0.07f;       // 敷地の 1 あたり。距離100で約 1.5px
        readonly Material[] _matFace = new Material[2];
        const int OwnFaceSize = 256;
        static readonly Color FaceSkin = new Color(249f / 255f, 222f / 255f, 204f / 255f, 1f); // char2_face_m・char2_face_w の肌の色
        AdvFaceComposer _faceBaker;             // 歩く人の顔を作る間だけ持つ
        readonly Dictionary<string, Material> _matHair = new Dictionary<string, Material>();
        static readonly Color[] HairColors = { new Color(0.30f, 0.22f, 0.17f), new Color(0.16f, 0.15f, 0.18f), new Color(0.62f, 0.45f, 0.28f), new Color(0.85f, 0.72f, 0.40f), new Color(0.70f, 0.25f, 0.20f), new Color(0.56f, 0.58f, 0.64f) };
        // AdvLook の髪の色（茶・黒・金・赤茶・灰）→ HairColors の番号
        static readonly int[] LookHairColor = { 2, 1, 3, 4, 5 };
        const int HashedHairColors = 5; // スタッフの髪の色は、今までの 5 色から選ぶ
        static readonly Color Sky = new Color(0.62f, 0.80f, 0.95f, 1f);

        // 敷地の拡大倍率（×1 / ×1.5 / ×2）と飾りのダミー（0 / 10 / 20 / 40 個）
        static readonly float[] SiteExpands = { 1f, 1.5f, 2f };
        const int DefaultExpandIdx = 1;                                 // 最初は ×1.5（切替は ×1.5 → ×2 → ×1 → ×1.5 …）
        static readonly Vector2 ExpandCenter = new Vector2(20f, -14f);   // 広場の中心（Blender 座標）
        int _expandIdx = DefaultExpandIdx;
        float _appliedExpand = 1f;
        float SiteExpand => _site != null ? SiteExpands[_expandIdx] : 1f;
        enum SitePartKind { WalkBoard, Tree, Stadium, Clubhouse, Training, Practice }
        sealed class SitePart
        {
            public Transform Tr;
            public Renderer[] Renderers;
            public Vector3 OrigPos;
            public Vector3 OrigScale;
            public Vector2 OrigBlender;
            public SitePartKind Kind;
            public int Stage;
        }
        readonly List<SitePart> _siteParts = new List<SitePart>();
        readonly Dictionary<int, Vector2> _siteStageGroupCenters = new Dictionary<int, Vector2>();
        readonly GameObject[] _mainSiteRoots = new GameObject[3];
        readonly Vector2[] _clubhouseDoorByStage =
        {
            new Vector2(-6f, 26f),
            new Vector2(-6f, 26f),
            new Vector2(-6f, 26f),
        };
        readonly int[] _facilityStages = { 1, 1, 1, 1 }; // 0:Stadium, 1:Clubhouse, 2:Training, 3:Practice
        Vector3 _groundOrigScale;
        const float BuildingHighlightFactor = 1.15f;
        SitePartKind? _pressedBuilding;
        SitePartKind? _highlightedBuilding;
        MaterialPropertyBlock _highlightBlock;

        static readonly int[] DecoCounts = { 0, 10, 20, 40 };
        int _decoIdx;
        int DecoCount => _site != null ? DecoCounts[_decoIdx] : 0;
        GameObject _decoRoot;
        Mesh _decoMesh;
        Material _decoMat;
        long _decoSingleTris;
        long _decoTris;

        // メイン画面モード（Crowd3D 用：本物のクラブの選手・スタッフ・フロントを 3D の敷地に出す）
        const float Map2DX0 = 31f;
        const float Map2DX1 = 1888f;
        const float Map2DYTop = 500f;
        const float Map2DYBottom = 1048f;
        const float MainWarpThresholdUnits = 60f;
        const float MainWarpAnimSeconds = 0.3f;
        const float MainMoveSpeedScale = 1.8f;
        const float MainExitSpeedScale = 2.5f;   // 帰る人・来る人だけ、ふつうに歩く速さの 2.5 倍
        const float MainExitMarginSeconds = 3f;
        const float MainExitMaxLimitSeconds = 40f;
        const float DoorAnimSeconds = 0.4f;
        const float DoorMinScale = 0.2f;
        const float DoorStepUnits = 3.2f;
        const float RecentDespawnSeconds = 2f;
        const float MainPredictSeconds = 1.5f;
        const float MainHeadOnDot = -0.5f;       // 角度差 120 度超（cos 120° = -0.5）
        const float MainSideOffsetFactor = 1.2f; // すれ違いの横ずれ最大＝半径の和の 1.2 倍
        const float MainSideReturnSeconds = 1.0f;
        const float MainYieldSeconds = 0.6f;     // 横から来る相手を先に行かせる停止秒数
        const float MainMaxDetourFactor = 2.0f;  // 2D の位置から離れてよい最大距離＝半径の和の 2 倍
        const float MainHeadHeightRatio = 1.15f;
        const float MainFocusHeightRatio = 0.55f;
        const float Main3DMinDistance = 50f;
        const float Main3DMaxDistance = 180f;
        const float Main3DDefaultDistance = 100f;
        const string Main3DDistancePrefKey = "main3d_distance";
        const float Main3DMinAngle = 25f;
        const float Main3DMaxAngle = 45f;
        const float Main3DDefaultAngle = 25f;
        const string Main3DAnglePrefKey = "main3d_angle";
        const float MainStuckMinTargetDist = 0.4f;
        const float MainStuckMinSpeed = 0.3f;
        const float MainStuckTriggerSeconds = 2.0f;
        const float MainGhostDurationSeconds = 1.5f;
        const float MainSlideThreshold = 16f;
        const int CrowdLogMaxFileLines = 2000;
        const int CrowdLogOverlayCount = 6;
        const float Bench10MinDuration = 600f;

        enum ActorState { EnteringDoor, Entering, Active, WarpOut, WarpIn, Exiting, ExitingDoor }

        struct DespawnRecord
        {
            public Vector3 Pos;
            public float Time;
        }

        sealed class MainActor
        {
            public string Id;
            public string Name;
            public GameObject Go;
            public WalkRig Rig;
            public int GenderIndex;
            // その人の顔。FacePending の間と、名前が分からない人は、男女 1 枚ずつの顔（FaceMat）のまま
            public bool FacePending;
            public AdvFace Face;
            public Color FaceHair;
            public Renderer FaceRenderer;
            public Material FaceMaterial;
            public Texture2D FaceTexture;
            public float Phase;
            public float Amp;
            public Vector3 LastPos;
            public Vector3 Velocity;
            public Vector3 TargetPos;
            public Vector3 LastTargetPos;
            public bool HasLastTarget;
            public bool TargetMoving;
            public bool Pinned;
            public bool Stationary;
            public float SideOffset;
            public Vector3 SideRightAxis;
            public float YieldTimer;
            public float StuckTimer;
            public float GhostTimer;
            public float AnimScale = 1f;
            public Vector3 AnimStartPos;
            public Vector3 AnimEndPos;
            public float Age;
            public float Alpha;
            public bool Squad;
            public bool Visible;
            public ActorState State;
            public float StateTimer;
            public float MaxStateSeconds;
            public float ExitElapsed;
            public string ExitReason;
            public bool ExitToStadium;
            public bool ExitReachedEdge;
            public float ExitSpreadX;
        }

        bool _mainMode;
        bool _mainInitialized;
        bool _mainCastVisible = true;
        string _mainHeldId;
        string _mainFrozenId;
        readonly HashSet<string> _mainSlowIds = new HashSet<string>();
        readonly HashSet<string> _mainStandIds = new HashSet<string>();
        float _mainDistance = Main3DDefaultDistance;
        float _mainAngle = Main3DDefaultAngle;
        bool _mainDistanceDirty;
        bool _mainPinching;
        bool _mainPinchCooldown;
        float _mainPinchLastDist;
        bool _mainPointerActive;
        bool _mainSliding;
        Vector2 _mainDownWorld;
        Vector3 _mainLastScreen;
        bool _detailPanActive;
        float _detailPanTime;
        Vector2 _detailPanFrom;
        Vector2 _detailPanTo;
        const float DetailPanDuration = 0.30f;
        Vector2 _clubhouseDoorOrigBlender = new Vector2(-6f, 26f);
        readonly Dictionary<string, MainActor> _mainActors = new Dictionary<string, MainActor>();
        readonly List<MainActor> _mainActorList = new List<MainActor>();
        readonly HashSet<string> _mainSeenIds = new HashSet<string>();
        readonly List<string> _mainRemoveIds = new List<string>();
        readonly Dictionary<string, DespawnRecord> _recentDespawns = new Dictionary<string, DespawnRecord>();
        bool _showCrowdLog;
        string _crowdLogDay = "";
        bool _crowdLogLoaded;
        readonly Queue<string> _crowdLogLines = new Queue<string>();
        readonly List<string> _crowdOverlayLines = new List<string>();
        GUIStyle _crowdLogStyle;

        // 開発ビルド専用：10 分間の負荷・電池測定
        bool _benchRunning;
        float _benchElapsed;
        float _benchExcluded;
        float _benchFrameSum;
        readonly List<float> _benchFrameTimes = new List<float>();
        float _benchStartBattery;
        BatteryStatus _benchStartBatteryStatus;
        bool _benchSawCharging;
        System.DateTime _benchPauseUtc;
        bool _benchHasPauseUtc;
        bool _benchSkipNextFrame;
        string _benchResultText;
        GUIStyle _benchStatusStyle;
        GUIStyle _benchResultTitleStyle;
        GUIStyle _benchResultBodyStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("Main3DLoadTest");
            DontDestroyOnLoad(go);
            go.AddComponent<Main3DLoadTest>();
        }

        void Awake()
        {
            LoadMainDistance();
            LoadMainAngle();
            Main3DHook.Request = SetCount;
            Main3DHook.Site = SetSite;
            Main3DHook.DrawWorld = DrawWorld;
            Main3DHook.CreateCrowd = () => new Crowd3D(this);
            Main3DHook.CloseMain3D = ExitMainMode;
            Main3DHook.SetMainCastVisible = SetMainCastVisible;
            Main3DHook.SyncMainFacilities = SyncMainFacilityStages;
            Main3DHook.UpdateMainCamera = UpdateMainCameraInput;
            Main3DHook.FocusMainDetail = FocusMainDetailCamera;
            Main3DHook.GetMainDistance = GetMainDistanceValue;
            Main3DHook.SetMainDistance = SetMainDistanceValue;
            Main3DHook.GetMainAngle = GetMainAngleValue;
            Main3DHook.SetMainAngle = SetMainAngleValue;
            Main3DHook.ToggleBench10Min = ToggleBench10Min;
            Main3DHook.IsBench10MinRunning = () => _benchRunning;
            Main3DHook.CycleIslandSeason = CycleIslandSeason;
            Main3DHook.CycleTimeOfDay = CycleTimeOfDay;
            Main3DHook.DrawDebugOverlay = DrawDebugOverlay;
            Main3DHook.BlocksWorldTap = false;
        }

        void OnDestroy()
        {
            if (Main3DHook.DrawWorld == (System.Action)DrawWorld) Main3DHook.DrawWorld = null;
            Main3DHook.Request = null;
            Main3DHook.Site = null;
            Main3DHook.CreateCrowd = null;
            Main3DHook.CloseMain3D = null;
            Main3DHook.SetMainCastVisible = null;
            Main3DHook.SyncMainFacilities = null;
            Main3DHook.UpdateMainCamera = null;
            Main3DHook.FocusMainDetail = null;
            Main3DHook.GetMainDistance = null;
            Main3DHook.SetMainDistance = null;
            Main3DHook.GetMainAngle = null;
            Main3DHook.SetMainAngle = null;
            Main3DHook.ToggleBench10Min = null;
            Main3DHook.IsBench10MinRunning = null;
            Main3DHook.CycleIslandSeason = null;
            Main3DHook.CycleTimeOfDay = null;
            Main3DHook.DrawDebugOverlay = null;
            Main3DHook.BlocksWorldTap = false;
            Main3DHook.UseMain3D = false;
            ClearMainActors();
            DestroySite();
            DestroyDecos();
            if (_decoMesh != null) { Destroy(_decoMesh); _decoMesh = null; }
            if (_decoMat != null) { Destroy(_decoMat); _decoMat = null; }
            ReleaseTexture();
        }

        void OnApplicationPause(bool paused)
        {
            _appPaused = paused;
            if (paused)
            {
                if (_mainMode) SuspendMain3DRender();
                if (_benchRunning)
                {
                    _benchPauseUtc = System.DateTime.UtcNow;
                    _benchHasPauseUtc = true;
                }
            }
            else
            {
                if (_benchRunning)
                {
                    if (_benchHasPauseUtc)
                    {
                        double away = (System.DateTime.UtcNow - _benchPauseUtc).TotalSeconds;
                        if (away > 0d) _benchExcluded += (float)away;
                        _benchHasPauseUtc = false;
                    }
                    _benchSkipNextFrame = true;
                }
            }
        }

        bool SetCount(int count)
        {
            if (!Debug.isDebugBuild) return false;
            if (count < 0)
            {
                if (_mainMode)
                {
                    Clear();
                    _count = -1;
                    return true;
                }
                DestroySite();
                _clubColorManual = false;
                Clear();
                _count = -1;
                if (_cam != null) _cam.gameObject.SetActive(false);
                if (_light != null) _light.gameObject.SetActive(false);
                ReleaseTexture();
                return true;
            }

            if (_mainMode)
            {
                ClearMainActors();
                _mainMode = false;
                _mainHeldId = null;
                Main3DHook.UseMain3D = false;
            }

            if (count > 0 && _prefab == null)
            {
                _prefab = Resources.Load<GameObject>(PrefabPath);
                if (_prefab == null) { Debug.LogError("[Load3D] Resources/" + PrefabPath + " がありません"); return false; }
            }

            EnsureCamera();
            Clear();
            _count = count;
            for (int i = 0; i < count; i++) Spawn(i);
            _layerFrames = 3;
            ResetStats();
            WriteLog("start count=" + count);
            return true;
        }

        void Spawn(int i)
        {
            var pos = RandomPoint();
            var go = Instantiate(_prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            go.name = "load3d_" + i;
            var anim = go.GetComponent<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.Update(Random.Range(0f, 1f));   // 走りのタイミングをずらす
            }
            SetLayer(go);
            _walkers.Add(new Walker { Go = go, Target = RandomPoint(pos), Wait = Random.Range(0f, 1.5f), LastPos = pos });
        }

        void Clear()
        {
            foreach (var w in _walkers) if (w.Go != null) Destroy(w.Go);
            _walkers.Clear();
            _tris = 0;
        }

        // 敷地で歩ける所（Blender の座標）。道とスタジアム前の帯（横 -76〜64、奥行き -10〜2）と、
        // その帯から手前へ伸ばした広場（横 14〜64、奥行き -40〜-10）。広場では縦にも歩くので顔が見える
        // T-033：歩ける所を「横の位置 x ごとの、手前のふちと奥のふち」の折れ線で表す（敷地 ×1.5 のときの Blender 座標）。
        // クラブハウス前は奥行き 51 の広場、道は奥行き 27、スタジアム前は手前へ 73。site_island.fbx の舗装と同じ値。
        const float IslandExpand = 1.5f;
        static readonly float[] WalkTopX = { -124f, -58f, -48f, 10f, 18f, 86f };
        static readonly float[] WalkTopY = { 18f, 18f, 42f, 42f, 20f, 20f };
        static readonly float[] WalkBottomX = { -124f, -6f, 14f, 86f };
        static readonly float[] WalkBottomY = { -9f, -9f, -53f, -53f };
        const float WalkMinY = -53f, WalkMaxY = 42f;
        const float DoorSpread = 8f;             // クラブハウスの扉の前で、横に広がって出入りする幅（片側）
        const float StadiumDoorIslandX = 50f;    // スタジアム正面入口の島座標 X
        const float StadiumDoorIslandY = 24f;    // スタジアム正面入口の島座標 Y
        const float StadiumDoorSpreadMinX = 47f; // スタジアム入口前の奥ふちで横に散らす範囲（島座標）
        const float StadiumDoorSpreadMaxX = 53f;
        const float IslandWidth = 310.232f;      // site_island.fbx の横幅（build_island.py が出す値）
        const float TrainingTerraceHeight = 7f;  // トレーニング室は一段上
        const float PracticeTerraceHeight = -9f; // 練習場は一段下
        static readonly Color Sea = new Color(0.21f, 0.58f, 0.66f, 1f);
        // 昼と夕方の光・影・海・街灯の定義（昼は従来の値のまま）
        static readonly Color DaySunColor = new Color(1f, 0.96f, 0.88f, 1f);
        const float DaySunIntensity = 1.05f;
        const float DaySunDown = 1.4f;
        static readonly Color DayAmbient = new Color(0.50f, 0.56f, 0.66f, 1f);
        static readonly Color DayShadeColor = new Color(0.66f, 0.72f, 0.90f, 1f);
        static readonly Color DaySea = Sea;

        static readonly Color EveningSunColor = new Color(1.00f, 0.78f, 0.58f, 1f);
        const float EveningSunIntensity = 1.05f;
        const float EveningSunDown = DaySunDown * 0.6f; // 約 6 割の高さにして影を長くする
        static readonly Color EveningAmbient = new Color(0.52f, 0.46f, 0.60f, 1f);
        static readonly Color EveningShadeColor = new Color(0.66f, 0.56f, 0.78f, 1f);
        static readonly Color EveningSea = new Color(0.35f, 0.45f, 0.60f, 1f);
        static readonly Color EveningLampColor = new Color(1.00f, 0.95f, 0.70f, 1f);

        const float EveningBlendDuration = 0.5f;
        static readonly string[] TimeOfDayOverrideLabels = { "日付どおり", "昼", "夕方" };
        int _timeOfDayOverride; // 0=日付どおり, 1=昼, 2=夕方
        float _eveningBlend;    // 0=昼, 1=夕方
        float _eveningTarget;   // 0=昼, 1=夕方
        float _appliedEveningBlend = -1f;

        GameObject _island;
        Vector3 _islandBaseScale = Vector3.one;

        // 島の季節（0=春 3〜5月, 1=夏 6〜8月, 2=秋 9〜11月, 3=冬 12〜2月）。デバッグ上書きは 0=日付どおり, 1=春, 2=夏, 3=秋, 4=冬。
        const int SeasonSpring = 0, SeasonSummer = 1, SeasonAutumn = 2, SeasonWinter = 3;
        static readonly string[] SeasonOverrideLabels = { "日付どおり", "春", "夏", "秋", "冬" };
        static readonly Dictionary<string, Color?[]> IslandSeasonColors = new Dictionary<string, Color?[]>
        {
            // [春, 夏(null=T-034の元色), 秋, 冬]（0〜1 の値をそのまま材質の色に入れる。.gamma はかけない）
            { "isl_leaf",   new Color?[] { null,                               null, new Color(0.86f, 0.45f, 0.18f, 1f), new Color(0.80f, 0.88f, 0.92f, 1f) } },
            { "isl_leaf2",  new Color?[] { new Color(0.97f, 0.72f, 0.80f, 1f), null, new Color(0.93f, 0.68f, 0.22f, 1f), new Color(0.93f, 0.96f, 0.98f, 1f) } },
            { "isl_leaf3",  new Color?[] { null,                               null, new Color(0.16f, 0.40f, 0.26f, 1f), new Color(0.42f, 0.60f, 0.56f, 1f) } },
            { "isl_grass",  new Color?[] { null,                               null, new Color(0.62f, 0.66f, 0.30f, 1f), new Color(0.90f, 0.94f, 0.97f, 1f) } },
            { "isl_grass2", new Color?[] { null,                               null, new Color(0.70f, 0.70f, 0.36f, 1f), new Color(0.97f, 0.98f, 1.00f, 1f) } },
            { "isl_lip",    new Color?[] { null,                               null, new Color(0.48f, 0.50f, 0.24f, 1f), new Color(0.76f, 0.84f, 0.91f, 1f) } },
        };
        int _islandSeasonOverride;
        int _appliedIslandSeason = -1;
        GameRunner _cachedRunner;

        float ExpandX(float x) => ExpandCenter.x + (x - ExpandCenter.x) * SiteExpand;
        float ExpandY(float y) => ExpandCenter.y + (y - ExpandCenter.y) * SiteExpand;
        float WalkScale => SiteExpand / IslandExpand;
        float WalkX(float x) => ExpandCenter.x + (x - ExpandCenter.x) * WalkScale;
        float WalkY(float y) => ExpandCenter.y + (y - ExpandCenter.y) * WalkScale;
        float CurWalkX0 => WalkX(WalkTopX[0]);
        float CurWalkX1 => WalkX(WalkTopX[WalkTopX.Length - 1]);

        static float Polyline(float[] xs, float[] ys, float x)
        {
            if (x <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++)
                if (x <= xs[i]) return Mathf.Lerp(ys[i - 1], ys[i], (x - xs[i - 1]) / (xs[i] - xs[i - 1]));
            return ys[ys.Length - 1];
        }

        /// <summary>横の位置 x（いまの敷地の座標）での、歩ける所の奥のふち。</summary>
        float WalkTop(float x) => WalkY(Polyline(WalkTopX, WalkTopY, ExpandCenter.x + (x - ExpandCenter.x) / WalkScale));

        /// <summary>横の位置 x（いまの敷地の座標）での、歩ける所の手前のふち。</summary>
        float WalkBottom(float x) => WalkY(Polyline(WalkBottomX, WalkBottomY, ExpandCenter.x + (x - ExpandCenter.x) / WalkScale));

        bool InWalkArea(Vector2 p, float margin)
        {
            return p.x >= CurWalkX0 - margin && p.x <= CurWalkX1 + margin
                && p.y >= WalkBottom(p.x) - margin && p.y <= WalkTop(p.x) + margin;
        }

        /// <summary>まっすぐ進むと歩ける所からはみ出すとき、いちばん大きくはみ出す所を内側へ寄せた点を返す（はみ出さなければ目標のまま）。</summary>
        Vector3 RouteInsideWalkArea(Vector3 from, Vector3 to)
        {
            if (_site == null) return to;
            var a = PosToBlender(from);
            var b = PosToBlender(to);
            float worst = 0.3f;
            Vector2 pick = b;
            bool found = false;
            for (int i = 1; i < 12; i++)
            {
                var p = Vector2.Lerp(a, b, i / 12f);
                float lo = WalkBottom(p.x), hi = WalkTop(p.x);
                float over = Mathf.Max(lo - p.y, p.y - hi);
                if (over <= worst) continue;
                worst = over;
                pick = new Vector2(p.x, Mathf.Clamp(p.y, lo + 1.5f, hi - 1.5f));
                found = true;
            }
            return found ? SitePoint(pick.x, pick.y) : to;
        }

        Vector3 SitePoint(float x, float y) => Vector3.Cross(Vector3.up, _back) * (x * _unit) + _back * (y * _unit);

        /// <summary>
        /// 次の行き先。歩ける所の中から、広さに比例して選ぶ（はみ出す分は ClampToWalkArea が内側へ収める）。
        /// </summary>
        Vector3 RandomPoint(Vector3 from)
        {
            return RandomPoint();
        }

        Vector3 RandomPoint()
        {
            if (_site != null)
            {
                for (int i = 0; i < 24; i++)
                {
                    var p = new Vector2(Random.Range(CurWalkX0, CurWalkX1), Random.Range(WalkY(WalkMinY), WalkY(WalkMaxY)));
                    if (InWalkArea(p, 0f)) return SitePoint(p.x, p.y);
                }
                float x = Random.Range(CurWalkX0, CurWalkX1);
                return SitePoint(x, Random.Range(WalkBottom(x), WalkTop(x)));
            }
            return new Vector3(Random.Range(AreaX.x, AreaX.y), 0f, Random.Range(AreaZ.x, AreaZ.y));
        }

        void EnsureCamera()
        {
            if (_cam == null)
            {
                var cgo = new GameObject("Load3DCamera");
                cgo.transform.SetParent(transform, false);
                _cam = cgo.AddComponent<Camera>();
                _cam.enabled = false;   // LateUpdate で必要なときだけ Render する
                _cam.orthographic = false;
                _cam.fieldOfView = Fov;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                _cam.cullingMask = 1 << Layer;
                _cam.nearClipPlane = 0.1f;
                _cam.farClipPlane = 100f;
                _cam.allowHDR = false;
                _cam.allowMSAA = false;
                ResetCameraPose();

                var lgo = new GameObject("Load3DLight");
                lgo.transform.SetParent(transform, false);
                _light = lgo.AddComponent<Light>();
                _light.type = LightType.Directional;
                _light.shadows = LightShadows.None;
                _light.cullingMask = 1 << Layer;
                _light.intensity = 1.1f;
                lgo.transform.rotation = Quaternion.Euler(40f, 160f, 0f);

                // ほかのカメラにはテスト用のレイヤーを映させない
                foreach (var c in Camera.allCameras) if (c != _cam) c.cullingMask &= ~(1 << Layer);
            }
            _cam.gameObject.SetActive(true);
            _light.gameObject.SetActive(true);
            EnsureTexture();
        }

        void EnsureTexture()
        {
            int h = Mathf.Clamp(Screen.height, 360, 1080);
            int w = Mathf.RoundToInt(h * 16f / 9f);
            if (_rt != null && _rt.width == w && _rt.height == h) return;
            ReleaseTexture();
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "Load3D_RT", antiAliasing = 1 };
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.aspect = 16f / 9f;
        }

        void ReleaseTexture()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
        }

        void ResetCameraPose()
        {
            _cam.fieldOfView = Fov;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 100f;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            var dir = Quaternion.Euler(Tilt, 0f, 0f);
            _cam.transform.rotation = dir;
            _cam.transform.position = new Vector3(0f, 0.5f, 1f) - dir * Vector3.forward * Distance;
        }

        bool SetSite(int code)
        {
            if (!Debug.isDebugBuild) return false;
            if (code == 9)
            {
                if (_site == null) return false;
                _flip = !_flip;
                PlaceSiteCamera();
                return true;
            }
            if (code == 10)
            {
                if (_site == null) return false;
                _distIdx = (_distIdx + 1) % SiteDistances.Length;
                if (_mainMode)
                {
                    _mainDistance = Mathf.Clamp(SiteDistances[_distIdx], Main3DMinDistance, Main3DMaxDistance);
                    SaveMainDistance();
                }
                PlaceSiteCamera();
                ApplyLighting();
                return true;
            }
            if (code == 11)
            {
                if (_site == null) return false;
                _scaleIdx = (_scaleIdx + 1) % CharScales.Length;
                ApplyCharScale();
                return true;
            }
            if (code == 12)
            {
                if (_site == null || _mainMode) return false;
                SetNewModel(!_newModel);
                return true;
            }
            if (code == 13)
            {
                if (_site == null) return false;
                _tiltIdx = (_tiltIdx + 1) % SiteTilts.Length;
                PlaceSiteCamera();
                return true;
            }
            if (code == 14)
            {
                if (_site == null) return false;
                var keepHighlight = _highlightedBuilding;
                SetBuildingHighlight(null);
                _renderStyle = (_renderStyle + 1) % StyleNames.Length;
                ApplyToon(_site, _toon, _renderStyle == 0);
                foreach (var c in _newChars) if (c != null) ApplyToon(c, _toon);
                foreach (var a in _mainActorList) if (a.Go != null) ApplyToon(a.Go, _toon);
                ApplyClubColor();
                ApplyIslandSeason();
                ApplyLighting();
                if (keepHighlight.HasValue) SetBuildingHighlight(keepHighlight);
                return true;
            }
            if (code == 15)
            {
                if (_site == null) return false;
                var clubs = WorldFactory.Clubs;
                if (clubs == null || clubs.Length == 0) return false;
                _clubColorManual = true;
                _clubColorIdx = (_clubColorIdx + 1) % clubs.Length;
                ApplyClubColor();
                return true;
            }
            if (code == 16)
            {
                if (_site == null) return false;
                _expandIdx = (_expandIdx + 1) % SiteExpands.Length;
                ApplySiteExpand();
                RebuildDecos();
                PlaceSiteCamera();
                ApplyLighting();
                ResetStats();
                return true;
            }
            if (code == 17)
            {
                if (_site == null) return false;
                _decoIdx = (_decoIdx + 1) % DecoCounts.Length;
                RebuildDecos();
                ResetStats();
                return true;
            }
            if (code == 18)
            {
                if (!Debug.isDebugBuild) return false;
                _showCrowdLog = !_showCrowdLog;
                return true;
            }
            if (code <= 0) { if (_mainMode) return false; DestroySite(); _clubColorManual = false; return true; }

            return LoadSiteCore(code, false);
        }

        bool LoadSiteCore(int code, bool forMainScreen)
        {
            var prefab = Resources.Load<GameObject>("Load3D/site_lv" + code);
            if (prefab == null) { Debug.LogError("[Load3D] Resources/Load3D/site_lv" + code + " がありません"); return false; }
            if (!forMainScreen && _count < 0) _count = 0;
            EnsureCamera();
            DestroySite();

            _site = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            _site.name = "site3d_lv" + code;
            // FBX 内に Camera・Light が含まれている場合（site_lv2 等）は描画や明るさに影響しないよう無効化する
            foreach (var c in _site.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (var l in _site.GetComponentsInChildren<Light>(true)) l.enabled = false;
            _siteLv = code;
            SetLayer(_site);

            // 大きさ：敷地の 1 をキャラの背の高さ（倍率をかける前）に合わせる
            if (!forMainScreen)
                foreach (var w in _walkers) if (w.Go != null) w.Go.transform.localScale = Vector3.one;
            float charH = forMainScreen ? 1f : CharHeight();
            var b = BoundsOf(_site);
            float raw = Mathf.Max(b.size.x, b.size.z);
            if (raw > 0.01f) _site.transform.localScale *= charH * SiteWidth / raw;
            _unit = charH;
            b = BoundsOf(_site);

            // 向き：敷地は手前（-13）より奥（+91）に長いので、中心がずれている方を奥とする
            if (Mathf.Abs(b.center.z) >= Mathf.Abs(b.center.x)) _back = new Vector3(0f, 0f, Mathf.Sign(b.center.z));
            else _back = new Vector3(Mathf.Sign(b.center.x), 0f, 0f);

            FixTextures(_site);
            FixMaterials(_site);
            CacheSiteParts();
            AddGround();
            ApplyToon(_site, _toon, _renderStyle == 0);
            _siteTris = Triangles(_site);
            _look = new Vector2(0f, 8f);   // 最初はクラブハウス前の広場を見る
            _lookFar = new Vector2(8f, 40f);
            _appliedExpand = 1f;
            ApplySiteExpand();
            RebuildDecos();

            if (!forMainScreen)
            {
                // 歩いているキャラを広場へ移し、倍率をかける
                foreach (var w in _walkers)
                {
                    if (w.Go == null) continue;
                    var p = RandomPoint();
                    w.Go.transform.position = p;
                    w.Target = RandomPoint(p);
                    w.LastPos = p;
                    w.Stuck = 0f;
                }
                ApplyCharScale();
                ResolveOverlaps(4);
                foreach (var w in _walkers) if (w.Go != null) w.LastPos = w.Go.transform.position;
                SetNewModel(true);
            }
            else
            {
                // 既存のメイン画面 3D キャラがいる場合はトゥーン・クラブ色・倍率を当て直す
                foreach (var a in _mainActorList)
                {
                    if (a.Go == null) continue;
                    ApplyActorScale(a);
                    ApplyToon(a.Go, _toon);
                }
                ApplyClubColor();
                RecordCrowdEvent("rebuild_site", "-", "敷地Lv" + code, false, "敷地作り直し", Vector3.zero, 0f, 0f);
            }

            // 光と環境光は控えめにする（芝が白く飛んで見えたため）
            ApplyIslandSeason();
            _light.intensity = 0.85f;
            SaveOriginalRenderSettings();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            SyncTimeOfDay(true);

            PlaceSiteCamera();
            if (!forMainScreen)
            {
                ResetStats();
                WriteLog("site lv" + code + " tris=" + _siteTris + " renderers=" + _site.GetComponentsInChildren<Renderer>().Length
                    + " unit=" + _unit.ToString("F2"));
            }
            return true;
        }

        /// <summary>
        /// メイン画面モード専用：site_lv1〜3 をすべて同じ位置・同じ大きさ（site_lv1 基準）で読み込み、
        /// 道・広場・木は site_lv1 のみ、4 施設はそれぞれの段階の部品だけを表示する。
        /// </summary>
        bool LoadMainSites(Club club)
        {
            var prefabs = new GameObject[3];
            for (int s = 0; s < 3; s++)
            {
                prefabs[s] = Resources.Load<GameObject>("Load3D/site_lv" + (s + 1));
                if (prefabs[s] == null)
                {
                    Debug.LogError("[Load3D] Resources/Load3D/site_lv" + (s + 1) + " がありません");
                    if (s == 0) return false;
                }
            }

            EnsureCamera();
            DestroySite();

            _site = new GameObject("site3d_main");
            _site.transform.position = Vector3.zero;
            _site.transform.rotation = Quaternion.identity;
            _site.transform.localScale = Vector3.one;

            for (int s = 0; s < 3; s++)
            {
                var src = prefabs[s] != null ? prefabs[s] : prefabs[0];
                var inst = Instantiate(src, Vector3.zero, Quaternion.identity, _site.transform);
                inst.name = "site3d_lv" + (s + 1);
                foreach (var c in inst.GetComponentsInChildren<Camera>(true)) c.enabled = false;
                foreach (var l in inst.GetComponentsInChildren<Light>(true)) l.enabled = false;
                _mainSiteRoots[s] = inst;
            }
            _siteLv = 1;
            SetLayer(_site);

            // 大きさは site_lv1 で決めて、site_lv2・site_lv3 も同じ位置・同じ大きさにそろえる
            _unit = 1f;
            var b1 = BoundsOf(_mainSiteRoots[0]);
            float raw1 = Mathf.Max(b1.size.x, b1.size.z);
            float scale = raw1 > 0.01f ? _unit * SiteWidth / raw1 : 1f;
            for (int s = 0; s < 3; s++)
                _mainSiteRoots[s].transform.localScale *= scale;
            b1 = BoundsOf(_mainSiteRoots[0]);

            if (Mathf.Abs(b1.center.z) >= Mathf.Abs(b1.center.x)) _back = new Vector3(0f, 0f, Mathf.Sign(b1.center.z));
            else _back = new Vector3(Mathf.Sign(b1.center.x), 0f, 0f);

            FixTextures(_site);
            FixMaterials(_site);
            CacheSiteParts();
            AddGround();
            ApplyToon(_site, _toon, _renderStyle == 0);
            _look = new Vector2(0f, 8f);
            _lookFar = new Vector2(8f, 40f);
            _appliedExpand = 1f;
            ApplySiteExpand();
            RebuildDecos();
            ApplyFacilityStages(club, true);

            foreach (var a in _mainActorList)
            {
                if (a.Go == null) continue;
                ApplyActorScale(a);
                ApplyToon(a.Go, _toon);
            }
            ApplyClubColor();
            ApplyIslandSeason();
            RecordCrowdEvent("rebuild_site", "-", "メイン敷地(lv1-3)", false, "敷地作り直し", Vector3.zero, 0f, 0f);

            _light.intensity = 0.85f;
            SaveOriginalRenderSettings();
            _mainRenderSuspended = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            SyncTimeOfDay(true);

            PlaceSiteCamera();
            return true;
        }

        void SaveOriginalRenderSettings()
        {
            if (_ambientSaved) return;
            _ambientSaved = true;
            _ambientMode = RenderSettings.ambientMode;
            _ambientColor = RenderSettings.ambientLight;
            _savedShadowDistance = QualitySettings.shadowDistance;
            _savedShadowCascades = QualitySettings.shadowCascades;
            _savedShadowResolution = QualitySettings.shadowResolution;
        }

        void RestoreOriginalRenderSettings()
        {
            if (!_ambientSaved) return;
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientLight = _ambientColor;
            QualitySettings.shadowDistance = _savedShadowDistance;
            QualitySettings.shadowCascades = _savedShadowCascades;
            QualitySettings.shadowResolution = _savedShadowResolution;
        }

        /// <summary>試合・会議室・バックグラウンドなどで 3D メイン画面を描かない間、カメラを止め影設定を元に戻す。</summary>
        void SuspendMain3DRender()
        {
            if (_mainRenderSuspended) return;
            _mainRenderSuspended = true;
            if (_cam != null) _cam.gameObject.SetActive(false);
            if (_light != null) _light.gameObject.SetActive(false);
            RestoreOriginalRenderSettings();
        }

        /// <summary>3D メイン画面に戻ったらカメラ・ライト・影設定を 3D 用へ戻す。</summary>
        void ResumeMain3DRender()
        {
            if (!_mainRenderSuspended) return;
            _mainRenderSuspended = false;
            if (_cam != null) _cam.gameObject.SetActive(true);
            if (_light != null) _light.gameObject.SetActive(true);
            if (_site != null)
            {
                SaveOriginalRenderSettings();
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                SyncTimeOfDay(true);
            }
        }

        static int FacilitySlot(SitePartKind kind)
        {
            switch (kind)
            {
                case SitePartKind.Stadium: return 0;
                case SitePartKind.Clubhouse: return 1;
                case SitePartKind.Training: return 2;
                case SitePartKind.Practice: return 3;
                default: return -1;
            }
        }

        static int StageGroupKey(SitePartKind kind, int stage) => (int)kind * 4 + stage;

        static int StageForStadiumLevel(int lv) => Facility.AppearanceStage(FacilityKind.Stadium, lv);

        static int StageForGrowthLevel(int lv) => Facility.AppearanceStage(FacilityKind.Clubhouse, lv);

        static int StageForFacility(Club club, SitePartKind kind)
        {
            if (club == null || club.Facilities == null) return 1;
            switch (kind)
            {
                case SitePartKind.Stadium: return StageForStadiumLevel(club.Facilities.Get(FacilityKind.Stadium).Level);
                case SitePartKind.Clubhouse: return StageForGrowthLevel(club.Facilities.Get(FacilityKind.Clubhouse).Level);
                case SitePartKind.Training: return StageForGrowthLevel(club.Facilities.Get(FacilityKind.TrainingFacility).Level);
                case SitePartKind.Practice: return StageForGrowthLevel(club.Facilities.Get(FacilityKind.TrainingGround).Level);
                default: return 1;
            }
        }

        static FacilityKind SitePartToFacilityKind(SitePartKind kind)
        {
            switch (kind)
            {
                case SitePartKind.Stadium: return FacilityKind.Stadium;
                case SitePartKind.Practice: return FacilityKind.TrainingGround;
                case SitePartKind.Training: return FacilityKind.TrainingFacility;
                default: return FacilityKind.Clubhouse;
            }
        }

        void SyncMainFacilityStages(Club club)
        {
            if (!_mainMode) return;
            if (_site == null || _mainSiteRoots[0] == null)
            {
                LoadMainSites(club);
                return;
            }
            ApplyFacilityStages(club, false);
            SyncIslandSeason();
            SyncTimeOfDay(false);
        }

        /// <summary>メイン画面モード：4 施設の Lv に合わせて各施設の表示段階だけを切り替える。</summary>
        void ApplyFacilityStages(Club club, bool force)
        {
            if (_site == null || _mainSiteRoots[0] == null) return;
            int sStadium = StageForFacility(club, SitePartKind.Stadium);
            int sClubhouse = StageForFacility(club, SitePartKind.Clubhouse);
            int sTraining = StageForFacility(club, SitePartKind.Training);
            int sPractice = StageForFacility(club, SitePartKind.Practice);

            if (!force
                && _facilityStages[0] == sStadium
                && _facilityStages[1] == sClubhouse
                && _facilityStages[2] == sTraining
                && _facilityStages[3] == sPractice)
                return;

            var keepHighlight = _highlightedBuilding;
            if (keepHighlight.HasValue) SetBuildingHighlight(null);

            _facilityStages[0] = sStadium;
            _facilityStages[1] = sClubhouse;
            _facilityStages[2] = sTraining;
            _facilityStages[3] = sPractice;

            for (int i = 0; i < _siteParts.Count; i++)
            {
                var p = _siteParts[i];
                if (p.Tr == null) continue;
                int slot = FacilitySlot(p.Kind);
                bool active = slot < 0 ? p.Stage == 1 && _island == null : p.Stage == _facilityStages[slot];
                if (p.Tr.gameObject.activeSelf != active)
                    p.Tr.gameObject.SetActive(active);
            }
            ApplyIslandFill();
            _siteTris = ActiveSiteTriangles();

            if (keepHighlight.HasValue) SetBuildingHighlight(keepHighlight);
        }

        long ActiveSiteTriangles()
        {
            if (_site == null) return 0;
            long n = 0;
            foreach (var r in _site.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue;
                Mesh m = null;
                if (r is SkinnedMeshRenderer s) m = s.sharedMesh;
                else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                if (m == null) continue;
                for (int i = 0; i < m.subMeshCount; i++) n += (long)m.GetIndexCount(i) / 3;
            }
            return n;
        }

        void PlaceSiteCamera()
        {
            if (_cam == null || _site == null) return;
            // 寄った斜め見下ろし。注視点の地面を指で動かして敷地を見て回る
            var dir = _flip ? -_back : _back;
            var side = Vector3.Cross(Vector3.up, _back);
            var look = _flip ? _lookFar : _look;
            var target = (side * look.x + _back * look.y) * _unit;
            _cam.fieldOfView = SiteFov;
            // カメラ距離に応じて nearClipPlane を上げ、farClipPlane を敷地に足りる範囲に絞ることで、
            // Android（非 Reversed-Z 深度バッファ）でカメラを引いたときのスタジアムの Z ファイティングを防ぐ
            _cam.nearClipPlane = Mathf.Max(0.3f * _unit, SiteDistance * _unit * 0.2f);
            _cam.farClipPlane = (SiteDistance + 200f * SiteExpand) * _unit;
            _cam.backgroundColor = _island != null ? Color.Lerp(DaySea, EveningSea, _eveningBlend) : Sky;
            var rot = Quaternion.LookRotation(dir) * Quaternion.Euler(SiteTilt, 0f, 0f);
            _cam.transform.rotation = rot;
            _cam.transform.position = target + Vector3.up * (0.5f * _unit) - rot * Vector3.forward * (SiteDistance * _unit);
        }

        static string HairAssetSuffix(string hairId) => hairId == "m02" ? "m" : hairId == "w05" ? "w" : hairId;

        GameObject LoadCharPrefab(string hairId)
        {
            if (_charPrefabs.TryGetValue(hairId, out var prefab)) return prefab;
            string path = "Load3D/char2_" + HairAssetSuffix(hairId);
            prefab = Resources.Load<GameObject>(path);
            if (prefab == null) Debug.LogError("[Load3D] Resources/" + path + " がありません");
            _charPrefabs[hairId] = prefab;
            return prefab;
        }

        GameObject LoadBodyPrefab(MainBodyOutfit outfit)
        {
            if (outfit == MainBodyOutfit.Uniform) return null;
            if (_bodyPrefabs.TryGetValue(outfit, out var prefab)) return prefab;
            string path = outfit == MainBodyOutfit.Suit ? "Load3D/char2_body_suit" : "Load3D/char2_body_track";
            prefab = Resources.Load<GameObject>(path);
            if (prefab == null) Debug.LogError("[Load3D] Resources/" + path + " がありません");
            _bodyPrefabs[outfit] = prefab;
            return prefab;
        }

        void ReplaceBodyMesh(GameObject root, Renderer bodyRenderer, MainBodyOutfit outfit)
        {
            if (outfit == MainBodyOutfit.Uniform) return;
            var bodySmr = bodyRenderer as SkinnedMeshRenderer;
            if (bodySmr == null) return;
            var outfitPrefab = LoadBodyPrefab(outfit);
            if (outfitPrefab == null) return;

            SkinnedMeshRenderer srcSmr = null;
            foreach (var smr in outfitPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.name.StartsWith("base2_body")) { srcSmr = smr; break; }
                if (srcSmr == null) srcSmr = smr;
            }
            if (srcSmr == null || srcSmr.sharedMesh == null) return;

            var boneMap = new Dictionary<string, Transform>();
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (!boneMap.ContainsKey(tr.name)) boneMap[tr.name] = tr;
            }

            var srcBones = srcSmr.bones;
            var mapped = new Transform[srcBones.Length];
            for (int i = 0; i < srcBones.Length; i++)
            {
                var sb = srcBones[i];
                if (sb != null && boneMap.TryGetValue(sb.name, out var found))
                {
                    mapped[i] = found;
                }
                else
                {
                    Debug.LogWarning("[Load3D] 服メッシュの骨が見つかりません: " + (sb != null ? sb.name : "(null)"));
                    return;
                }
            }

            bodySmr.sharedMesh = srcSmr.sharedMesh;
            bodySmr.bones = mapped;
            if (srcSmr.rootBone != null && boneMap.TryGetValue(srcSmr.rootBone.name, out var rootBone))
                bodySmr.rootBone = rootBone;
            bodySmr.localBounds = srcSmr.localBounds;
        }

        /// <summary>2 頭身キャラ（体＋カツラ＋顔）を 1 体作り、足もとを親の原点にそろえて返す。</summary>
        GameObject CreateChibiModel(string name, int genderIdx, string hairId, int hairColorIdx, Transform parent, MainBodyOutfit outfit = MainBodyOutfit.Uniform, string personId = null)
        {
            var prefab = LoadCharPrefab(hairId);
            if (prefab == null) return null;
            var c = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            c.name = name;
            // 顔の向き：顔の板が体の中心より前にある向きを、歩く向き（+z）に合わせる
            Renderer face = null, body = null;
            foreach (var r in c.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("face_mask")) { face = r; r.sharedMaterial = FaceMat(genderIdx, r.sharedMaterial); }
                else if (r.name.StartsWith("base2_body"))
                {
                    body = r;
                    ReplaceBodyMesh(c, r, outfit);
                    r.sharedMaterial = BodyMatFor(r.sharedMaterial, outfit, personId);
                }
                else r.sharedMaterial = HairMat(hairId, hairColorIdx, r.sharedMaterial);   // カツラ
            }
            if (face != null && body != null)
            {
                var d = face.bounds.center - body.bounds.center; d.y = 0f;
                if (d.sqrMagnitude > 1e-8f) c.transform.rotation = Quaternion.FromToRotation(d.normalized, Vector3.forward) * c.transform.rotation;
            }
            // 体（髪を含めない）の高さでそろえる。髪は頭の骨に付いているので体と同じ倍率になる
            if (body != null)
            {
                var bb = body.bounds;
                if (bb.size.y > 1e-4f) c.transform.localScale *= _unit * BodyHeightRatio / bb.size.y;
                bb = body.bounds;
                c.transform.position -= new Vector3(bb.center.x, bb.min.y, bb.center.z);
            }
            else
            {
                var b = BoundsOf(c);
                if (b.size.y > 1e-4f) c.transform.localScale *= _unit / b.size.y;
                b = BoundsOf(c);
                c.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            }
            c.transform.SetParent(parent, false);
            SetLayer(c);
            return c;
        }

        void SetNewModel(bool on)
        {
            foreach (var c in _newChars) if (c != null) Destroy(c);
            _newChars.Clear();
            foreach (var w in _walkers) w.Rig = null;
            _newModel = false;
            ShowOldModel(true);
            if (!on) { CountTriangles(); return; }
            var validByGender = new List<string>[HairIdsByGender.Length];
            bool anyValid = false;
            for (int g = 0; g < HairIdsByGender.Length; g++)
            {
                var ids = HairIdsByGender[g];
                var valid = new List<string>(ids.Length);
                for (int k = 0; k < ids.Length; k++)
                    if (LoadCharPrefab(ids[k]) != null) valid.Add(ids[k]);
                validByGender[g] = valid;
                if (valid.Count > 0) anyValid = true;
            }
            if (!anyValid) return;
            _newModel = true;
            for (int i = 0; i < _walkers.Count; i++)
            {
                var w = _walkers[i];
                if (w.Go == null) continue;
                int g = i % 2;   // 0＝男性（14種ランダム）、1＝女性（12種ランダム）
                var valid = validByGender[g];
                if (valid.Count == 0) continue;
                string hairId = valid[Random.Range(0, valid.Count)];
                var c = CreateChibiModel("char2_" + i, g, hairId, (i / 2) % HairColors.Length, w.Go.transform);
                if (c == null) continue;
                w.Rig = MakeRig(c);
                w.Phase = Random.Range(0f, Mathf.PI * 2f);
                w.Amp = 0f;
                _newChars.Add(c);
            }
            ShowOldModel(false);
            if (!_clubColorManual) _clubColorIdx = PlayerClubIndex();
            foreach (var c in _newChars) if (c != null) ApplyToon(c, _toon);
            ApplyClubColor();
            CountTriangles();
        }

        /// <summary>
        /// マテリアルをトゥーンに置き換える（on=false で元に戻す）。半透明（Sprites）はそのまま。
        /// 地面・顔・平らな面は線を描かない（幅 0）。
        /// </summary>
        /// <summary>
        /// 光と影。ハイブリッドは太陽の影を出す（やわらかい影、影を描く距離はカメラから敷地の奥まで）。
        /// </summary>
        void ApplyLighting()
        {
            if (_light == null) return;
            bool dio = _renderStyle == 0;
            float t = _eveningBlend;
            _light.intensity = _renderStyle == 2 ? 0.85f : dio ? Mathf.Lerp(DaySunIntensity, EveningSunIntensity, t) : 1f;
            _light.color = dio ? Color.Lerp(DaySunColor, EveningSunColor, t) : Color.Lerp(Color.white, EveningSunColor, t);
            _light.shadows = dio ? LightShadows.Soft : LightShadows.None;
            _light.shadowStrength = 1f;
            _light.shadowBias = 0.08f;
            _light.shadowNormalBias = 0.5f;
            if (_site != null)
            {
                float sunDown = dio ? Mathf.Lerp(DaySunDown, EveningSunDown, t) : DaySunDown;
                _light.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, 35f, 0f) * (_back + Vector3.down * sunDown).normalized);
            }
            // 画面に写る範囲の奥の建物に足りる上限に抑え、遠距離でのシャドウ解像度低下とアクネを防ぐ
            QualitySettings.shadowDistance = Mathf.Min((SiteDistance + 75f * SiteExpand) * _unit, 265f * _unit);
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            RenderSettings.ambientLight = dio ? Color.Lerp(DayAmbient, EveningAmbient, t) : new Color(0.42f, 0.44f, 0.50f, 1f);
            if (_cam != null && _site != null)
                _cam.backgroundColor = _island != null ? Color.Lerp(DaySea, EveningSea, t) : Sky;
            if (dio) ApplyTimeOfDayToMaterials();
        }

        bool ResolveEveningTarget()
        {
            if (Debug.isDebugBuild && _timeOfDayOverride == 1) return false;
            if (Debug.isDebugBuild && _timeOfDayOverride == 2) return true;
            if (!_mainMode) return false;
            if (_cachedRunner == null) _cachedRunner = FindAnyObjectByType<GameRunner>();
            if (_cachedRunner != null && _cachedRunner.Session != null)
                return _cachedRunner.Session.PlayerFixtureOnCurrentDate() != null;
            return false;
        }

        void ApplyTimeOfDayToMaterials(bool force = false)
        {
            float t = _eveningBlend;
            if (!force && Mathf.Abs(t - _appliedEveningBlend) < 0.0001f) return;
            _appliedEveningBlend = t;
            Color shade = Color.Lerp(DayShadeColor, EveningShadeColor, t);
            foreach (var kv in _dioMats)
            {
                if (kv.Key == null || kv.Value == null) continue;
                ApplyTimeOfDayToDioMaterial(kv.Key, kv.Value, t, shade);
            }
        }

        static void ApplyTimeOfDayToDioMaterial(Material orig, Material dioMat, float t, Color shade)
        {
            if (BaseMaterialName(orig.name) == "isl_lamp")
            {
                dioMat.color = Color.Lerp(SourceColor(orig), EveningLampColor, t);
                dioMat.SetColor("_ShadeColor", Color.Lerp(shade, EveningLampColor, t));
            }
            else
            {
                dioMat.SetColor("_ShadeColor", shade);
            }
        }

        void SyncTimeOfDay(bool instant)
        {
            float target = ResolveEveningTarget() ? 1f : 0f;
            _eveningTarget = target;
            if (instant)
            {
                _eveningBlend = target;
                _appliedEveningBlend = -1f;
                ApplyLighting();
            }
        }

        void UpdateTimeOfDayTransition()
        {
            if (!_mainMode || _site == null || _mainRenderSuspended) return;
            if (Mathf.Abs(_eveningBlend - _eveningTarget) <= 0.0001f)
            {
                if (_eveningBlend != _eveningTarget)
                {
                    _eveningBlend = _eveningTarget;
                    ApplyLighting();
                }
                return;
            }
            float step = EveningBlendDuration <= 0f ? 1f : UnityEngine.Time.unscaledDeltaTime / EveningBlendDuration;
            _eveningBlend = Mathf.MoveTowards(_eveningBlend, _eveningTarget, step);
            ApplyLighting();
        }

        string CycleTimeOfDay()
        {
            if (!Debug.isDebugBuild) return "";
            _timeOfDayOverride = (_timeOfDayOverride + 1) % TimeOfDayOverrideLabels.Length;
            SyncTimeOfDay(true);
            return TimeOfDayOverrideLabels[_timeOfDayOverride];
        }

        static Color SourceColor(Material m)
        {
            if (m == null || !m.HasProperty("_Color")) return Color.white;
            Color c = m.color;
            if (!string.IsNullOrEmpty(m.name) && m.name.StartsWith("isl_"))
            {
                Color g = c.gamma;
                g.a = c.a;
                return g;
            }
            return c;
        }

        void ApplyToon(GameObject root, bool on, bool diorama = false)
        {
            if (root == null) return;
            if (_toonShader == null) _toonShader = Shader.Find("SoccerLife/Toon");
            if (_toonShader == null) { Debug.LogError("[Load3D] SoccerLife/Toon シェーダーがありません"); return; }
            if (diorama && _dioShader == null) _dioShader = Shader.Find("SoccerLife/Diorama");
            if (diorama && _dioShader == null) { Debug.LogError("[Load3D] SoccerLife/Diorama シェーダーがありません"); diorama = false; }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!_origMats.TryGetValue(r, out var orig)) { orig = r.sharedMaterials; _origMats[r] = orig; }
                if (!on) { r.sharedMaterials = orig; continue; }
                if (diorama)
                {
                    var dm = new Material[orig.Length];
                    for (int i = 0; i < orig.Length; i++)
                    {
                        var m = orig[i];
                        if (m == null || m.shader == null || m.shader.name.StartsWith("Sprites")) { dm[i] = m; continue; }
                        if (!_dioMats.TryGetValue(m, out var d))
                        {
                            d = new Material(_dioShader) { name = m.name + "_dio" };
                            if (m.HasProperty("_MainTex") && m.mainTexture != null)
                            {
                                d.mainTexture = m.mainTexture;
                                d.mainTextureScale = m.mainTextureScale;
                                d.mainTextureOffset = m.mainTextureOffset;
                            }
                            d.color = SourceColor(m);
                            ApplyTimeOfDayToDioMaterial(m, d, _eveningBlend, Color.Lerp(DayShadeColor, EveningShadeColor, _eveningBlend));
                            _dioMats[m] = d;
                        }
                        dm[i] = d;
                    }
                    r.sharedMaterials = dm;
                    r.receiveShadows = true;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    continue;
                }
                bool noLine = r.name.StartsWith("face_mask") || r.name.StartsWith("site3d_ground");
                var mats = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++)
                {
                    var m = orig[i];
                    if (m == null || m.shader == null || m.shader.name.StartsWith("Sprites")) { mats[i] = m; continue; }
                    if (!_toonMats.TryGetValue(m, out var t))
                    {
                        t = new Material(_toonShader) { name = m.name + "_toon" };
                        if (m.HasProperty("_MainTex") && m.mainTexture != null)
                        {
                            t.mainTexture = m.mainTexture;
                            t.mainTextureScale = m.mainTextureScale;
                            t.mainTextureOffset = m.mainTextureOffset;
                        }
                        t.color = SourceColor(m);
                        bool face = m.name.StartsWith("char2_face") || r.name.StartsWith("face_mask");
                        t.SetFloat("_Threshold", face ? -0.6f : 0.05f);   // 顔はほとんど影にしない
                        bool flat = m.name.StartsWith("grass") || m.name.StartsWith("turf") || m.name.StartsWith("line")
                            || m.name.StartsWith("concrete") || m.name.StartsWith("road") || m.name.StartsWith("track") || m.name.StartsWith("dirt")
                            || m.name.StartsWith("ground") || m.name.StartsWith("isl_grass") || m.name.StartsWith("isl_pave")
                            || m.name.StartsWith("isl_water") || m.name.StartsWith("isl_foam") || m.name.StartsWith("isl_shallow") || m.name.StartsWith("isl_lip");
                        t.SetFloat("_OutlineWidth", (noLine || flat || face) ? 0f : OutlineWidth * _unit);
                        ApplyBodyColorToToonMaterial(m, t);
                        _toonMats[m] = t;
                    }
                    mats[i] = t;
                }
                r.sharedMaterials = mats;
            }
        }

        static Material TexMat(Material src, string tex, Color color)
        {
            var m = src != null ? new Material(src) : new Material(Shader.Find("Standard"));
            var t = Resources.Load<Texture2D>("Load3D/" + tex);
            if (t == null) Debug.LogError("[Load3D] Resources/Load3D/" + tex + " がありません");
            m.mainTexture = t;
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        Material BodyMat(Material src) => _matBody != null ? _matBody : (_matBody = TexMat(src, "char2_body", Color.white));

        Material TrackBodyMat(Material src)
        {
            if (_matTrackBody == null)
            {
                _matTrackBody = TexMat(src, "char2_body", Color.white);
                _matTrackBody.name = "char2_body_track";
            }
            return _matTrackBody;
        }

        Material SuitBodyMat(Material src, string personId)
        {
            Color32 suit = AvatarLibrary.SuitColor(personId);
            Color32 shoe = AvatarLibrary.SuitShoeColor(personId);
            ulong key = ((ulong)suit.r << 40) | ((ulong)suit.g << 32) | ((ulong)suit.b << 24)
                      | ((ulong)shoe.r << 16) | ((ulong)shoe.g << 8) | shoe.b;
            if (_matSuitBodies.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = TexMat(src, "char2_body", Color.white);
            mat.name = "char2_body_suit_" + key.ToString("X12");
            _matSuitBodies[key] = mat;
            _suitMatPalettes[mat] = new SuitPalette { Suit = suit, Shoe = shoe };
            return mat;
        }

        Material BodyMatFor(Material src, MainBodyOutfit outfit, string personId)
        {
            if (outfit == MainBodyOutfit.Suit) return SuitBodyMat(src, personId);
            if (outfit == MainBodyOutfit.Track) return TrackBodyMat(src);
            return BodyMat(src);
        }

        static int PlayerClubIndex()
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return 0;
            var runner = FindAnyObjectByType<GameRunner>();
            var playerClub = runner != null && runner.Session != null ? runner.Session.PlayerClub : null;
            if (playerClub != null && playerClub.EmblemIndex >= 1 && playerClub.EmblemIndex <= clubs.Length)
                return playerClub.EmblemIndex - 1;
            return 0;
        }

        static Color RgbToColor(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        string CurrentClubName()
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return "";
            return clubs[Mathf.Clamp(_clubColorIdx, 0, clubs.Length - 1)].Name;
        }

        void ApplyClubColorToMaterial(Material m)
        {
            if (m == null || !m.HasProperty("_KeyColorOn")) return;
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return;
            var club = clubs[Mathf.Clamp(_clubColorIdx, 0, clubs.Length - 1)];
            m.SetFloat("_KeyColorOn", 1f);
            m.SetColor("_ShirtColor", RgbToColor(club.Color1st));
            m.SetColor("_ShortsColor", RgbToColor(club.Color2nd));
            m.SetColor("_TrimColor", club.NumberTextIsWhite ? Color.white : Color.black);
            m.SetColor("_CleatColor", CleatColor);
        }

        void ApplyTrackColorToMaterial(Material m)
        {
            if (m == null || !m.HasProperty("_KeyColorOn")) return;
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return;
            int emblemIndex = Mathf.Clamp(_clubColorIdx, 0, clubs.Length - 1) + 1;
            var colors = SoccerLife.Adv.AdvLook.TrackColorsFor(emblemIndex);
            m.SetFloat("_KeyColorOn", 1f);
            m.SetColor("_ShirtColor", colors.Top);
            m.SetColor("_ShortsColor", colors.Bottom);
            m.SetColor("_TrimColor", colors.Accent);
            m.SetColor("_CleatColor", colors.Shoes);
        }

        void ApplySuitColorToMaterial(Material m, SuitPalette palette)
        {
            if (m == null || !m.HasProperty("_KeyColorOn")) return;
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return;
            var club = clubs[Mathf.Clamp(_clubColorIdx, 0, clubs.Length - 1)];
            m.SetFloat("_KeyColorOn", 1f);
            m.SetColor("_ShirtColor", palette.Suit);
            m.SetColor("_ShortsColor", palette.Suit);
            m.SetColor("_TrimColor", RgbToColor(club.Color1st));
            m.SetColor("_CleatColor", palette.Shoe);
        }

        void ApplyBodyColorToToonMaterial(Material orig, Material toon)
        {
            if (orig == _matBody) ApplyClubColorToMaterial(toon);
            else if (orig == _matTrackBody) ApplyTrackColorToMaterial(toon);
            else if (_suitMatPalettes.TryGetValue(orig, out var palette)) ApplySuitColorToMaterial(toon, palette);
        }

        void ApplyClubColor()
        {
            if (_matBody != null && _toonMats.TryGetValue(_matBody, out var t))
                ApplyClubColorToMaterial(t);
            if (_matTrackBody != null && _toonMats.TryGetValue(_matTrackBody, out var tt))
                ApplyTrackColorToMaterial(tt);
            foreach (var kv in _suitMatPalettes)
            {
                if (kv.Key != null && _toonMats.TryGetValue(kv.Key, out var st))
                    ApplySuitColorToMaterial(st, kv.Value);
            }
            ApplyClubColorToIsland(_dioMats);
            ApplyClubColorToIsland(_toonMats);
        }

        /// <summary>島の旗・垂れ幕・三角旗・売店の屋根・橋のゲートを、自分のクラブの 1 色目と 2 色目で塗る。</summary>
        void ApplyClubColorToIsland(Dictionary<Material, Material> mats)
        {
            var clubs = WorldFactory.Clubs;
            if (_island == null || clubs == null || clubs.Length == 0) return;
            var club = clubs[Mathf.Clamp(_clubColorIdx, 0, clubs.Length - 1)];
            foreach (var kv in mats)
            {
                if (kv.Key == null || kv.Value == null) continue;
                if (kv.Key.name.StartsWith("isl_club1")) kv.Value.color = RgbToColor(club.Color1st);
                else if (kv.Key.name.StartsWith("isl_club2")) kv.Value.color = RgbToColor(club.Color2nd);
            }
        }

        static int SeasonForMonth(int month)
        {
            if (month >= 3 && month <= 5) return SeasonSpring;
            if (month >= 6 && month <= 8) return SeasonSummer;
            if (month >= 9 && month <= 11) return SeasonAutumn;
            return SeasonWinter;
        }

        static string BaseMaterialName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            const string inst = " (Instance)";
            return name.EndsWith(inst) ? name.Substring(0, name.Length - inst.Length) : name;
        }

        int ResolveIslandSeason()
        {
            if (Debug.isDebugBuild && _islandSeasonOverride >= 1 && _islandSeasonOverride <= 4)
                return _islandSeasonOverride - 1;
            if (!_mainMode) return SeasonSummer;
            if (_cachedRunner == null) _cachedRunner = FindAnyObjectByType<GameRunner>();
            if (_cachedRunner != null && _cachedRunner.Session != null && _cachedRunner.Session.Time != null)
                return SeasonForMonth(_cachedRunner.Session.Time.CurrentDate.Month);
            return SeasonSummer;
        }

        /// <summary>島の木と草の色を現在の季節に合わせて塗る（夏や表に無い材質は元色）。</summary>
        void ApplyIslandSeason()
        {
            int season = ResolveIslandSeason();
            _appliedIslandSeason = season;
            if (_island == null) return;
            ApplyIslandSeasonTo(_dioMats, season);
            ApplyIslandSeasonTo(_toonMats, season);
        }

        static void ApplyIslandSeasonTo(Dictionary<Material, Material> mats, int season)
        {
            foreach (var kv in mats)
            {
                if (kv.Key == null || kv.Value == null) continue;
                string key = BaseMaterialName(kv.Key.name);
                if (!IslandSeasonColors.TryGetValue(key, out var table)) continue;
                Color? c = table[season];
                kv.Value.color = c.HasValue ? c.Value : SourceColor(kv.Key);
            }
        }

        void SyncIslandSeason()
        {
            if (_island == null) return;
            int next = ResolveIslandSeason();
            if (next != _appliedIslandSeason)
                ApplyIslandSeason();
        }

        string CycleIslandSeason()
        {
            if (!Debug.isDebugBuild) return "";
            _islandSeasonOverride = (_islandSeasonOverride + 1) % SeasonOverrideLabels.Length;
            ApplyIslandSeason();
            return SeasonOverrideLabels[_islandSeasonOverride];
        }

        Material FaceMat(int g, Material src) => _matFace[g] != null ? _matFace[g] : (_matFace[g] = TexMat(src, g == 0 ? "char2_face_m" : "char2_face_w", Color.white));

        /// <summary>歩く人の顔を決める。詳細や劇と同じ、名前からの決め方（AdvLook.FaceFor）。名前が分からない人は今の顔のまま。</summary>
        static void DecideOwnFace(MainActor actor, Player player, StaffMember staff, Color hair)
        {
            if (player != null) actor.Face = AdvLook.FaceFor(player.Name, player.Gender == Gender.Male);
            else if (staff != null) actor.Face = AdvLook.FaceFor(staff.Name, staff.Gender == Gender.Male);
            else return;
            foreach (var r in actor.Go.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("face_mask")) actor.FaceRenderer = r;
            actor.FaceHair = hair;
            actor.FacePending = actor.FaceRenderer != null;
        }

        /// <summary>まだの人の顔を 1 人分だけ作る（1 コマに 1 回呼ぶ）。</summary>
        void BakeNextOwnFace()
        {
            MainActor next = null;
            for (int i = 0; i < _mainActorList.Count && next == null; i++)
                if (_mainActorList[i].FacePending && _mainActorList[i].Go != null) next = _mainActorList[i];
            if (next == null)
            {
                ReleaseFaceBaker();
                return;
            }

            next.FacePending = false;
            if (_faceBaker == null) _faceBaker = new AdvFaceComposer(false);
            next.FaceTexture = _faceBaker.BakeFace(next.Face, FaceSkin, next.FaceHair, OwnFaceSize);
            if (next.FaceTexture == null) return;
            next.FaceMaterial = new Material(FaceMat(next.GenderIndex, null)) { name = "char2_face_own", mainTexture = next.FaceTexture };
            RestoreOwnFace(next);
            ApplyToon(next.Go, _toon);
        }

        /// <summary>顔をトゥーンにする前の材質に戻す。このあと ApplyToon を呼ぶと、その人の絵でトゥーンの材質が作られる。</summary>
        void RestoreOwnFace(MainActor actor)
        {
            if (actor.FaceMaterial == null || actor.FaceRenderer == null) return;
            DropOwnToon(actor);
            _origMats.Remove(actor.FaceRenderer);
            actor.FaceRenderer.sharedMaterial = actor.FaceMaterial;
        }

        void DropOwnToon(MainActor actor)
        {
            if (!_toonMats.TryGetValue(actor.FaceMaterial, out var toon)) return;
            _toonMats.Remove(actor.FaceMaterial);
            Destroy(toon);
        }

        /// <summary>その人が消えるときに、顔の絵と材質も消す。</summary>
        void ReleaseOwnFace(MainActor actor)
        {
            actor.FacePending = false;
            if (actor.FaceMaterial != null)
            {
                DropOwnToon(actor);
                Destroy(actor.FaceMaterial);
                actor.FaceMaterial = null;
            }
            if (actor.FaceTexture != null) { Destroy(actor.FaceTexture); actor.FaceTexture = null; }
            if (!ReferenceEquals(actor.FaceRenderer, null)) _origMats.Remove(actor.FaceRenderer);
            actor.FaceRenderer = null;
        }

        void ReleaseFaceBaker()
        {
            if (_faceBaker == null) return;
            _faceBaker.Dispose();
            _faceBaker = null;
        }

        Material HairMat(string hairId, int color, Material src)
        {
            string key = hairId + "_" + color;
            if (_matHair.TryGetValue(key, out var m)) return m;
            // テクスチャの灰色（約 0.62）を選んだ色にする
            var c = HairColors[color] * 1.6f; c.a = 1f;
            m = TexMat(src, "char2_hair_" + HairAssetSuffix(hairId), c);
            _matHair[key] = m;
            return m;
        }

        void ShowOldModel(bool show)
        {
            foreach (var w in _walkers)
            {
                if (w.Go == null) continue;
                foreach (var r in w.Go.GetComponentsInChildren<Renderer>(true))
                {
                    bool isNew = false;
                    for (var t = r.transform; t != null && t != w.Go.transform; t = t.parent)
                        if (t.name.StartsWith("char2_")) { isNew = true; break; }
                    if (!isNew) r.enabled = show;
                }
            }
        }

        void ApplyCharScale()
        {
            foreach (var w in _walkers)
                if (w.Go != null) w.Go.transform.localScale = Vector3.one * CharScale;
            foreach (var a in _mainActorList)
                if (a.Go != null) ApplyActorScale(a);
        }

        void ApplyActorScale(MainActor a)
        {
            if (a == null || a.Go == null) return;
            a.Go.transform.localScale = Vector3.one * (CharScale * Mathf.Max(0.05f, a.AnimScale));
        }

        /// <summary>指（マウス）のドラッグで注視点を動かす。動かす量は画面の上の地面の動きに合わせる。</summary>
        void DragSite()
        {
            if (_site == null) { _dragging = false; return; }
            bool down = Input.touchCount > 0 || Input.GetMouseButton(0);
            Vector3 pos = Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;
            if (!down || Input.touchCount > 1) { _dragging = false; return; }
            if (!_dragging) { _dragging = true; _dragLast = pos; return; }
            var d = pos - _dragLast;
            _dragLast = pos;
            if (d.sqrMagnitude < 0.01f) return;
            // 注視点の距離で 1 ピクセルが地面の何にあたるか（縦は見下ろしの角度で伸びる）
            float perPx = 2f * SiteDistance * Mathf.Tan(SiteFov * 0.5f * Mathf.Deg2Rad) / Screen.height;
            float sx = _flip ? -1f : 1f;
            var dl = new Vector2(-d.x * perPx * sx, -d.y * perPx / Mathf.Sin(SiteTilt * Mathf.Deg2Rad) * sx);
            if (_flip) _lookFar += dl; else _look += dl;
            _look = Clamp(_look);
            _lookFar = Clamp(_lookFar);
            PlaceSiteCamera();
        }

        Vector2 Clamp(Vector2 v)
        {
            // 奥は島の山にカメラが近づきすぎない所まで、手前は広場の手前のふちまで
            return new Vector2(Mathf.Clamp(v.x, WalkX(-115f), WalkX(86f)), Mathf.Clamp(v.y, WalkY(-50f), WalkY(62f)));
        }

        /// <summary>敷地の FBX の子オブジェクトを、道・広場／木／4施設ごとに分類し、元の位置と大きさを記録する。</summary>
        void CacheSiteParts()
        {
            _siteParts.Clear();
            _siteStageGroupCenters.Clear();
            if (_site == null) return;
            var right = Vector3.Cross(Vector3.up, _back);
            var groupBounds = new Dictionary<int, Bounds>();
            bool multiStage = _mainSiteRoots[0] != null;

            if (multiStage)
            {
                for (int s = 0; s < 3; s++)
                {
                    if (_mainSiteRoots[s] != null)
                        CacheSitePartsRoot(_mainSiteRoots[s].transform, s + 1, right, groupBounds);
                }
            }
            else
            {
                CacheSitePartsRoot(_site.transform, Mathf.Clamp(_siteLv, 1, 3), right, groupBounds);
            }

            foreach (var kv in groupBounds)
            {
                var c = kv.Value.center;
                _siteStageGroupCenters[kv.Key] = new Vector2(Vector3.Dot(c, right) / _unit, Vector3.Dot(c, _back) / _unit);
            }

            for (int stage = 1; stage <= 3; stage++)
            {
                if (groupBounds.TryGetValue(StageGroupKey(SitePartKind.Clubhouse, stage), out var chb))
                {
                    float cbx = Vector3.Dot(chb.center, right) / _unit;
                    float cby = Vector3.Dot(chb.center, _back) / _unit;
                    float halfBy = (Mathf.Abs(chb.extents.x * _back.x)
                        + Mathf.Abs(chb.extents.y * _back.y)
                        + Mathf.Abs(chb.extents.z * _back.z)) / _unit;
                    _clubhouseDoorByStage[stage - 1] = new Vector2(cbx, cby - halfBy);
                }
                else
                {
                    _clubhouseDoorByStage[stage - 1] = new Vector2(-6f, 26f);
                }
            }
            _clubhouseDoorOrigBlender = _clubhouseDoorByStage[Mathf.Clamp(_siteLv, 1, 3) - 1];
        }

        void CacheSitePartsRoot(Transform root, int stage, Vector3 right, Dictionary<int, Bounds> groupBounds)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var t = root.GetChild(i);
                var rs = t.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var wp = t.position;
                float bx = Vector3.Dot(wp, right) / _unit;
                float by = Vector3.Dot(wp, _back) / _unit;
                string n = t.name;
                SitePartKind kind;
                if (n.StartsWith("tree")) kind = SitePartKind.Tree;
                else if (n == "plaza_front" || n == "plaza_road" || n == "plaza2" || n == "plaza_path"
                    || ((n == "plaza" || n == "plaza.002") && by > -10f && by < 5f))
                    kind = SitePartKind.WalkBoard;
                else if (bx > 12f && by > 0f) kind = SitePartKind.Stadium;
                else if (bx >= -20f && bx <= 12f && by > 15f) kind = SitePartKind.Clubhouse;
                else if (bx < -20f && by > 15f) kind = SitePartKind.Training;
                else if (by < -10f && bx < 12f) kind = SitePartKind.Practice;
                else kind = SitePartKind.Tree;

                // 水平面の重なり（コンコース 0.015〜0.02 / エプロン 0.03 / ピッチ 0.06）による Z ファイティングを防ぐ微小オフセット
                if (n == "apron" || n.StartsWith("apron.") || n == "st2_apron")
                    wp.y += 0.02f * _unit;
                else if (n.StartsWith("pitch_surface") || n == "st2_pitch" || n.StartsWith("pr2_pitch"))
                    wp.y += 0.05f * _unit;
                t.position = wp;

                _siteParts.Add(new SitePart
                {
                    Tr = t,
                    Renderers = rs,
                    OrigPos = wp,
                    OrigScale = t.localScale,
                    OrigBlender = new Vector2(bx, by),
                    Kind = kind,
                    Stage = stage,
                });

                if (FacilitySlot(kind) >= 0)
                {
                    int key = StageGroupKey(kind, stage);
                    for (int k = 0; k < rs.Length; k++)
                    {
                        var rb = rs[k].bounds;
                        if (groupBounds.TryGetValue(key, out var gb)) { gb.Encapsulate(rb); groupBounds[key] = gb; }
                        else groupBounds[key] = rb;
                    }
                }
            }
        }

        /// <summary>
        /// 敷地の広さを SiteExpand 倍にする。建物と木は広場の中心 (20,-14) から位置だけ外へ動かし、大きさは変えない。
        /// 道と広場の板は中心から広げて横と奥行きだけ伸ばす。
        /// </summary>
        void ApplySiteExpand()
        {
            if (_site == null) return;
            float s = SiteExpand;
            var right = Vector3.Cross(Vector3.up, _back);
            for (int i = 0; i < _siteParts.Count; i++)
            {
                var p = _siteParts[i];
                if (p.Tr == null) continue;
                if (p.Kind == SitePartKind.WalkBoard)
                {
                    var d = (p.OrigBlender - ExpandCenter) * (s - 1f);
                    p.Tr.position = p.OrigPos + right * (d.x * _unit) + _back * (d.y * _unit);
                    float sx = Mathf.Abs(Vector3.Dot(p.Tr.right, Vector3.up)) > 0.5f ? 1f : s;
                    float sy = Mathf.Abs(Vector3.Dot(p.Tr.up, Vector3.up)) > 0.5f ? 1f : s;
                    float sz = Mathf.Abs(Vector3.Dot(p.Tr.forward, Vector3.up)) > 0.5f ? 1f : s;
                    p.Tr.localScale = new Vector3(p.OrigScale.x * sx, p.OrigScale.y * sy, p.OrigScale.z * sz);
                }
                else if (p.Kind == SitePartKind.Tree)
                {
                    var d = (p.OrigBlender - ExpandCenter) * (s - 1f);
                    p.Tr.position = p.OrigPos + right * (d.x * _unit) + _back * (d.y * _unit);
                    p.Tr.localScale = p.OrigScale;
                }
                else
                {
                    int key = StageGroupKey(p.Kind, p.Stage);
                    var anchor = _siteStageGroupCenters.TryGetValue(key, out var gc) ? gc : p.OrigBlender;
                    var d = (anchor - ExpandCenter) * (s - 1f);
                    float h = _island == null ? 0f : p.Kind == SitePartKind.Training ? TrainingTerraceHeight
                        : p.Kind == SitePartKind.Practice ? PracticeTerraceHeight : 0f;
                    p.Tr.position = p.OrigPos + right * (d.x * _unit) + _back * (d.y * _unit) + Vector3.up * (h * _unit);
                    p.Tr.localScale = p.OrigScale;
                }
            }
            if (_island != null)
            {
                // 島は ×1.5 の座標で作ってあるので、×1・×2 のときは広場の中心から横と奥行きだけ伸び縮みさせる（高さは同じ）
                float k = WalkScale;
                _island.transform.localScale = new Vector3(_islandBaseScale.x * k, _islandBaseScale.y, _islandBaseScale.z * k);
                _island.transform.position = right * (ExpandCenter.x * (1f - k) * _unit) + _back * (ExpandCenter.y * (1f - k) * _unit);
            }
            if (_ground != null)
                _ground.transform.localScale = new Vector3(_groundOrigScale.x * s, _groundOrigScale.y * s, _groundOrigScale.z);

            if (Mathf.Abs(s - _appliedExpand) > 1e-4f)
            {
                float ratio = s / Mathf.Max(0.01f, _appliedExpand);
                foreach (var w in _walkers)
                {
                    if (w.Go == null) continue;
                    var pos = w.Go.transform.position;
                    float bx = Vector3.Dot(pos, right) / _unit;
                    float by = Vector3.Dot(pos, _back) / _unit;
                    float nbx = ExpandCenter.x + (bx - ExpandCenter.x) * ratio;
                    float nby = ExpandCenter.y + (by - ExpandCenter.y) * ratio;
                    var np = ClampToWalkArea(SitePoint(nbx, nby));
                    w.Go.transform.position = np;
                    w.Target = RandomPoint(np);
                    w.LastPos = np;
                    w.Stuck = 0f;
                }
                ResolveOverlaps(4);
                foreach (var w in _walkers) if (w.Go != null) w.LastPos = w.Go.transform.position;
                foreach (var a in _mainActorList)
                {
                    if (a.Go == null) continue;
                    var pos = a.Go.transform.position;
                    float bx = Vector3.Dot(pos, right) / _unit;
                    float by = Vector3.Dot(pos, _back) / _unit;
                    float nbx = ExpandCenter.x + (bx - ExpandCenter.x) * ratio;
                    float nby = ExpandCenter.y + (by - ExpandCenter.y) * ratio;
                    var np = ClampToWalkArea(SitePoint(nbx, nby));
                    a.Go.transform.position = np;
                    a.LastPos = np;
                }
                _look = Clamp(_look);
                _lookFar = Clamp(_lookFar);
                _appliedExpand = s;
            }
        }

        /// <summary>飾りのダミー（約 3,000 三角形の木：円柱の幹＋球 4 つ）の共通メッシュとトゥーンマテリアルを作る。</summary>
        void EnsureDecoAssets()
        {
            if (_decoMesh == null)
            {
                var cylGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                var sphGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cylGo.SetActive(false);
                sphGo.SetActive(false);
                var cylMesh = cylGo.GetComponent<MeshFilter>().sharedMesh;
                var sphMesh = sphGo.GetComponent<MeshFilter>().sharedMesh;
                var combines = new[]
                {
                    new CombineInstance { mesh = cylMesh, transform = Matrix4x4.TRS(new Vector3(0f, 0.70f, 0f), Quaternion.identity, new Vector3(0.36f, 0.70f, 0.36f)) },
                    new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0f, 1.85f, 0f), Quaternion.identity, new Vector3(1.35f, 1.15f, 1.35f)) },
                    new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(-0.45f, 1.55f, 0.25f), Quaternion.identity, new Vector3(0.95f, 0.85f, 0.95f)) },
                    new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0.45f, 1.60f, -0.20f), Quaternion.identity, new Vector3(0.95f, 0.85f, 0.95f)) },
                    new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0.05f, 2.35f, 0.05f), Quaternion.identity, new Vector3(0.85f, 0.75f, 0.85f)) },
                };
                _decoMesh = new Mesh { name = "DecoDummyTree" };
                _decoMesh.CombineMeshes(combines, true, true);
                _decoMesh.RecalculateBounds();
                _decoSingleTris = 0;
                for (int i = 0; i < _decoMesh.subMeshCount; i++) _decoSingleTris += (long)_decoMesh.GetIndexCount(i) / 3;
                Destroy(cylGo);
                Destroy(sphGo);
            }
            if (_decoMat == null)
            {
                if (_toonShader == null) _toonShader = Shader.Find("SoccerLife/Toon");
                if (_toonShader != null)
                {
                    _decoMat = new Material(_toonShader) { name = "deco_dummy_toon" };
                    _decoMat.mainTexture = Texture2D.whiteTexture;
                    _decoMat.color = new Color(0.36f, 0.62f, 0.34f, 1f);
                    _decoMat.SetFloat("_Threshold", 0.05f);
                }
            }
            if (_decoMat != null)
                _decoMat.SetFloat("_OutlineWidth", OutlineWidth * _unit);
        }

        void DestroyDecos()
        {
            if (_decoRoot != null) { Destroy(_decoRoot); _decoRoot = null; }
            _decoTris = 0;
        }

        /// <summary>歩く所（道と広場）のふちに沿って、キャラの通り道をふさがない位置にダミーを等間隔で置き、静的バッチでまとめる。</summary>
        void RebuildDecos()
        {
            DestroyDecos();
            int count = DecoCount;
            if (_site == null || count <= 0) return;
            EnsureDecoAssets();
            if (_decoMesh == null || _decoMat == null) return;

            // 歩く範囲の外側をぐるっと囲む
            var loop = new Vector2[WalkTopX.Length + WalkBottomX.Length];
            for (int i = 0; i < WalkTopX.Length; i++)
                loop[i] = new Vector2(WalkX(WalkTopX[i]), WalkY(WalkTopY[i]) + 1.5f);
            for (int i = 0; i < WalkBottomX.Length; i++)
            {
                int k = WalkBottomX.Length - 1 - i;
                loop[WalkTopX.Length + i] = new Vector2(WalkX(WalkBottomX[k]), WalkY(WalkBottomY[k]) - 2f);
            }
            float total = 0f;
            var segLen = new float[loop.Length];
            for (int i = 0; i < loop.Length; i++)
            {
                segLen[i] = Vector2.Distance(loop[i], loop[(i + 1) % loop.Length]);
                total += segLen[i];
            }

            _decoRoot = new GameObject("site3d_decos");
            _decoRoot.transform.SetParent(transform, false);
            for (int i = 0; i < count; i++)
            {
                float dist = (i + 0.5f) / count * total;
                var pt = SampleDecoBorder(loop, segLen, dist);
                var go = new GameObject("deco_" + i);
                go.transform.SetParent(_decoRoot.transform, false);
                go.transform.position = SitePoint(pt.x, pt.y);
                go.transform.rotation = Quaternion.Euler(0f, (i * 53f) % 360f, 0f);
                go.transform.localScale = Vector3.one * _unit;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _decoMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _decoMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
            SetLayer(_decoRoot);
            _decoTris = _decoSingleTris * count;
            StaticBatchingUtility.Combine(_decoRoot);
        }

        static Vector2 SampleDecoBorder(Vector2[] loop, float[] segLen, float dist)
        {
            for (int i = 0; i < loop.Length; i++)
            {
                if (dist <= segLen[i] || i == loop.Length - 1)
                {
                    float t = segLen[i] > 1e-4f ? Mathf.Clamp01(dist / segLen[i]) : 0f;
                    return Vector2.Lerp(loop[i], loop[(i + 1) % loop.Length], t);
                }
                dist -= segLen[i];
            }
            return loop[0];
        }

        /// <summary>
        /// 段々の島（Resources/Load3D/site_island.fbx）を敷く。元の道・広場の板と木は隠す（島の側に舗装と木が入っている）。
        /// 読み込めなければ false を返し、今までの芝の板を使う。
        /// </summary>
        bool AddIsland()
        {
            _island = null;
            var prefab = Resources.Load<GameObject>("Load3D/site_island");
            if (prefab == null) { Debug.LogError("[Load3D] Resources/Load3D/site_island がありません"); return false; }
            var inst = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            inst.name = "site3d_island";
            foreach (var c in inst.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (var l in inst.GetComponentsInChildren<Light>(true)) l.enabled = false;
            var b = BoundsOf(inst);
            float raw = Mathf.Abs(_back.z) > 0.5f ? b.size.x : b.size.z;
            if (raw > 0.01f) inst.transform.localScale *= IslandWidth * _unit / raw;
            inst.transform.SetParent(_site.transform, true);
            _islandBaseScale = inst.transform.localScale;
            SetLayer(inst);
            _island = inst;
            for (int i = 0; i < _siteParts.Count; i++)
            {
                var p = _siteParts[i];
                if (p.Tr != null && (p.Kind == SitePartKind.WalkBoard || p.Kind == SitePartKind.Tree)) p.Tr.gameObject.SetActive(false);
            }
            ApplyIslandFill();
            return true;
        }

        /// <summary>
        /// 施設の敷地は、どの段階でも段階 3 の広さで舗装してある。空いた所を埋める飾り
        /// （isl_fill_〈施設 0:スタジアム 1:クラブハウス 2:トレーニング室 3:練習場〉_〈段階〉）のうち、今の段階のものだけを出す（段階 3 はスタジアムだけ）。
        /// </summary>
        void ApplyIslandFill()
        {
            if (_island == null) return;
            const string prefix = "isl_fill_";
            bool multiStage = _mainSiteRoots[0] != null;
            foreach (var t in _island.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(prefix) || t.name.Length < prefix.Length + 3) continue;
                int slot = t.name[prefix.Length] - '0';
                int stage = t.name[prefix.Length + 2] - '0';
                if (slot < 0 || slot >= _facilityStages.Length) continue;
                int current = multiStage ? _facilityStages[slot] : Mathf.Clamp(_siteLv, 1, 3);
                bool show = stage == current;
                if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
            }
        }

        /// <summary>敷地の FBX には地面の芝が入っていないので、広い芝の板を敷く。</summary>
        void AddGround()
        {
            if (AddIsland()) return;
            Material src = null;
            foreach (var r in _site.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith("grass2")) { src = m; break; }
                if (src != null) break;
            }
            if (_groundMesh != null)
            {
                if (Application.isPlaying) Destroy(_groundMesh);
                else DestroyImmediate(_groundMesh);
                _groundMesh = null;
            }
            _groundMesh = new Mesh { name = "site3d_ground_quad" };
            _groundMesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
            };
            _groundMesh.normals = new[]
            {
                Vector3.back,
                Vector3.back,
                Vector3.back,
                Vector3.back,
            };
            _groundMesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            };
            _groundMesh.triangles = new[] { 0, 3, 1, 3, 0, 2 };
            _groundMesh.RecalculateBounds();

            _ground = new GameObject("site3d_ground");
            var mf = _ground.AddComponent<MeshFilter>();
            mf.sharedMesh = _groundMesh;
            var mr = _ground.AddComponent<MeshRenderer>();
            _ground.transform.SetParent(_site.transform, true);
            _ground.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _ground.transform.position = new Vector3(0f, -0.15f * _unit, 0f) + _back * (30f * _unit);
            _ground.transform.localScale = Vector3.one;
            _ground.transform.localScale = new Vector3(600f, 600f, 1f) * _unit / Mathf.Max(0.0001f, _site.transform.lossyScale.x);
            _groundOrigScale = _ground.transform.localScale;
            if (src != null)
            {
                var g = new Material(src) { name = "ground_plain", mainTexture = null };
                g.color = new Color(0.42f, 0.66f, 0.30f, 1f);
                mr.sharedMaterial = g;
            }
            else
            {
                var sh = Shader.Find("Standard");
                if (sh != null)
                {
                    var g = new Material(sh) { name = "ground_plain" };
                    g.color = new Color(0.42f, 0.66f, 0.30f, 1f);
                    mr.sharedMaterial = g;
                }
            }
            _ground.layer = Layer;
        }

        void DestroySite()
        {
            ClearBuildingPress();
            DestroyDecos();
            _siteParts.Clear();
            _siteStageGroupCenters.Clear();
            for (int s = 0; s < _mainSiteRoots.Length; s++) _mainSiteRoots[s] = null;
            for (int i = 0; i < _facilityStages.Length; i++) _facilityStages[i] = 1;
            _expandIdx = DefaultExpandIdx;
            _appliedExpand = 1f;
            _decoIdx = 0;
            if (_site != null) Destroy(_site);
            if (_groundMesh != null)
            {
                if (Application.isPlaying) Destroy(_groundMesh);
                else DestroyImmediate(_groundMesh);
                _groundMesh = null;
            }
            if (_newModel) SetNewModel(false);
            foreach (var a in _mainActorList) RestoreOwnFace(a); // 材質の控えを消す前に、人ごとの顔を元の材質に戻す
            _origMats.Clear();
            _toonMats.Clear();
            _dioMats.Clear();
            if (_light != null) _light.shadows = LightShadows.None;
            _site = null;
            _island = null;
            _appliedIslandSeason = -1;
            _ground = null;
            _dragging = false;
            _siteLv = 0;
            _siteTris = 0;
            _flip = false;
            _mainRenderSuspended = false;
            if (_ambientSaved)
            {
                RestoreOriginalRenderSettings();
                _ambientSaved = false;
            }
            if (_cam != null) ResetCameraPose();
            if (_light != null) { _light.transform.rotation = Quaternion.Euler(40f, 160f, 0f); _light.intensity = 1.1f; }
            foreach (var w in _walkers) if (w.Go != null) w.Go.transform.localScale = Vector3.one;
        }

        float CharHeight()
        {
            foreach (var w in _walkers)
            {
                if (w.Go == null) continue;
                foreach (var r in w.Go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.StartsWith("base2_body"))
                    {
                        float bh = r.bounds.size.y / BodyHeightRatio;
                        if (bh > 0.05f) return bh;
                    }
                }
                float h = BoundsOf(w.Go).size.y;
                if (h > 0.05f) return h;
            }
            return 1f;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static long Triangles(GameObject go)
        {
            long n = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                Mesh m = null;
                if (r is SkinnedMeshRenderer s) m = s.sharedMesh;
                else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                if (m == null) continue;
                for (int i = 0; i < m.subMeshCount; i++) n += (long)m.GetIndexCount(i) / 3;
            }
            return n;
        }

        // 絵柄を繰り返し貼るマテリアル。FBX に埋め込んだ絵柄は端末で読み込まれず白くなったので、Resources/Load3D の PNG を貼る
        static readonly string[,] TiledMats = {
            { "glass_mullion", "site_glass_tile" }, { "panel", "site_panel_tile" }, { "solar", "site_solar_tile" },
            { "wood_deck", "site_wood_tile" }, { "siding", "site_siding_tile" }, { "roof_metal", "site_roof_tile" } };

        static void FixTextures(GameObject go)
        {
            var made = new Dictionary<Material, Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string tex = null;
                    for (int k = 0; k < TiledMats.GetLength(0); k++)
                        if (m.name == TiledMats[k, 0] || m.name.StartsWith(TiledMats[k, 0] + " ")) { tex = TiledMats[k, 1]; break; }
                    if (tex == null) continue;
                    if (!made.TryGetValue(m, out var t))
                    {
                        t = new Material(m) { name = m.name + "_tex" };
                        var img = Resources.Load<Texture2D>("Load3D/" + tex);
                        if (img == null) Debug.LogError("[Load3D] Resources/Load3D/" + tex + " がありません");
                        else { img.wrapMode = TextureWrapMode.Repeat; t.mainTexture = img; t.color = Color.white; }
                        made[m] = t;
                    }
                    mats[i] = t;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>ガラスと透ける屋根だけ半透明にする（FBX の読み込みでは不透明になるため）。</summary>
        static void FixMaterials(GameObject go)
        {
            var sprite = Shader.Find("Sprites/Default");
            if (sprite == null) return;
            var made = new Dictionary<Material, Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    float a = m.name.StartsWith("roof_clear") ? 0.45f : (m.name == "glass" || m.name.StartsWith("glass ")) ? 0.55f : -1f;
                    if (a < 0f) continue;
                    if (!made.TryGetValue(m, out var t))
                    {
                        t = new Material(sprite) { name = m.name + "_alpha" };
                        var c = m.HasProperty("_Color") ? m.color : Color.white;
                        c.a = a;
                        t.color = c;
                        made[m] = t;
                    }
                    mats[i] = t;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        static void SetLayerRecursive(Transform t)
        {
            t.gameObject.layer = Layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i));
        }

        static void SetLayer(GameObject go) => SetLayerRecursive(go.transform);

        void Update()
        {
            if (Debug.isDebugBuild && _benchRunning) TickBench10Min();
            TickDetailCameraPan();
            if (_count < 0) return;
            DragSite();
            float dt = Time.unscaledDeltaTime;

            // 直近 5 秒のフレーム時間
            _frames.Enqueue(dt);
            _frameSum += dt;
            while (_frameSum > WindowSeconds && _frames.Count > 1) _frameSum -= _frames.Dequeue();

            float step = Time.deltaTime;
            float radius = CharRadius;
            float minDist = radius * 2f;
            float avoidRange = minDist * AvoidRangeFactor;
            float avoidRangeSq = avoidRange * avoidRange;
            float arriveSq = Mathf.Max(0.04f, radius * radius * 0.25f);
            int count = _walkers.Count;

            // 1. 各キャラの向き決定（よけ・正面右よけ）と移動
            for (int i = 0; i < count; i++)
            {
                var w = _walkers[i];
                if (w.Go == null) continue;
                var tr = w.Go.transform;
                if (w.Wait > 0f)
                {
                    // 立ち止まっている間はカメラのほうを向く（顔を見せる）
                    w.Wait -= step;
                    w.Stuck = 0f;
                    var face = Quaternion.LookRotation(new Vector3(0f, 0f, -1f), Vector3.up);
                    tr.rotation = Quaternion.RotateTowards(tr.rotation, face, 240f * step);
                    continue;
                }
                var to = w.Target - tr.position; to.y = 0f;
                if (to.sqrMagnitude < arriveSq)
                {
                    w.Target = RandomPoint(tr.position);
                    w.Wait = Random.Range(0f, 1.2f);
                    w.Stuck = 0f;
                    continue;
                }

                Vector3 desired = to.normalized;
                Vector3 myDir = tr.forward; myDir.y = 0f;
                myDir = myDir.sqrMagnitude > 1e-6f ? myDir.normalized : desired;
                Vector3 myRight = Vector3.Cross(Vector3.up, myDir);
                if (myRight.sqrMagnitude > 1e-6f) myRight.Normalize();

                Vector3 avoid = Vector3.zero;
                for (int j = 0; j < count; j++)
                {
                    if (j == i) continue;
                    var o = _walkers[j];
                    if (o.Go == null) continue;
                    Vector3 diff = tr.position - o.Go.transform.position; diff.y = 0f;
                    float dSq = diff.sqrMagnitude;
                    if (dSq >= avoidRangeSq) continue;
                    float d = Mathf.Sqrt(dSq);
                    Vector3 away = d > 1e-4f
                        ? diff / d
                        : new Vector3(Mathf.Cos(i * 1.7f + j), 0f, Mathf.Sin(i * 1.7f + j));
                    float t = 1f - d / avoidRange;
                    avoid += away * (t * t * 2.2f + t * 0.8f);

                    // 正面から来る相手（歩く向きの内積が -0.5 未満、かつ自分の前 60 度以内）にはお互いに右へよける
                    if (o.Wait <= 0f)
                    {
                        Vector3 otherDir = o.Go.transform.forward; otherDir.y = 0f;
                        if (otherDir.sqrMagnitude > 1e-6f)
                        {
                            otherDir.Normalize();
                            if (Vector3.Dot(myDir, -away) > HeadOnCosHalfAngle
                                && Vector3.Dot(myDir, otherDir) < HeadOnDotLimit)
                            {
                                avoid += myRight * (t * 2.0f + 0.5f);
                            }
                        }
                    }
                }

                Vector3 steer = desired + avoid; steer.y = 0f;
                if (steer.sqrMagnitude < 1e-6f) steer = myRight.sqrMagnitude > 1e-6f ? myRight : desired;
                var look = Quaternion.LookRotation(steer.normalized, Vector3.up);
                tr.rotation = Quaternion.RotateTowards(tr.rotation, look, AvoidTurnSpeed * step);
                float move = Speed * CharScale * (w.Rig != null ? NewModelSpeed : 1f) * step;
                tr.position = ClampToWalkArea(tr.position + tr.forward * move);
            }

            // 2. 重なったキャラ同士を押し離す（Wait 中のキャラも押されたら少し動く。歩ける所の外には出さない）
            ResolveOverlaps(2);

            // 3. 実際の移動量から歩きの足振りとスタック（1.5 秒以上ほとんど進めない）を更新
            for (int i = 0; i < count; i++)
            {
                var w = _walkers[i];
                if (w.Go == null) continue;
                var pos = w.Go.transform.position;
                Vector3 delta = pos - w.LastPos; delta.y = 0f;
                float moved = delta.magnitude;
                if (w.Wait <= 0f)
                {
                    float expected = Speed * CharScale * (w.Rig != null ? NewModelSpeed : 1f) * step;
                    if (w.Rig != null) w.Phase += Mathf.PI * 2f * Mathf.Min(moved, expected) / (Stride * _unit * CharScale);
                    if (expected > 1e-5f && moved < expected * 0.25f)
                    {
                        w.Stuck += step;
                        if (w.Stuck >= StuckSeconds)
                        {
                            w.Target = RandomPoint(pos);
                            w.Stuck = 0f;
                        }
                    }
                    else
                    {
                        w.Stuck = Mathf.Max(0f, w.Stuck - step * 2f);
                    }
                }
                w.LastPos = pos;
            }
            foreach (var w in _walkers) PoseWalker(w, step);

            _logTimer += dt;
            if (_logTimer >= 10f) { _logTimer = 0f; WriteLog(StatsLine()); }
        }

        /// <summary>地面上の位置を歩ける範囲（敷地ありなら WalkBottom〜WalkTop の間）の内側に収める。</summary>
        Vector3 ClampToWalkArea(Vector3 pos)
        {
            pos.y = 0f;
            if (_site == null)
            {
                pos.x = Mathf.Clamp(pos.x, AreaX.x, AreaX.y);
                pos.z = Mathf.Clamp(pos.z, AreaZ.x, AreaZ.y);
                return pos;
            }
            var right = Vector3.Cross(Vector3.up, _back);
            float bx = Vector3.Dot(pos, right) / _unit;
            float by = Vector3.Dot(pos, _back) / _unit;
            float cx = Mathf.Clamp(bx, CurWalkX0, CurWalkX1);
            return SitePoint(cx, Mathf.Clamp(by, WalkBottom(cx), WalkTop(cx)));
        }

        /// <summary>半径の和より近い組を、重なった分だけ地面上で押し離す。</summary>
        void ResolveOverlaps(int iterations)
        {
            int count = _walkers.Count;
            if (count < 2) return;
            float minDist = CharRadius * 2f;
            float minDistSq = minDist * minDist;
            for (int iter = 0; iter < iterations; iter++)
            {
                bool any = false;
                for (int i = 0; i < count; i++)
                {
                    var wi = _walkers[i];
                    if (wi.Go == null) continue;
                    var ti = wi.Go.transform;
                    for (int j = i + 1; j < count; j++)
                    {
                        var wj = _walkers[j];
                        if (wj.Go == null) continue;
                        var tj = wj.Go.transform;
                        Vector3 diff = ti.position - tj.position; diff.y = 0f;
                        float dSq = diff.sqrMagnitude;
                        if (dSq >= minDistSq) continue;
                        any = true;
                        float d = Mathf.Sqrt(dSq);
                        Vector3 dir = d > 1e-4f
                            ? diff / d
                            : new Vector3(Mathf.Cos(i * 1.7f + j), 0f, Mathf.Sin(i * 1.7f + j));
                        float overlap = minDist - d;
                        bool iWait = wi.Wait > 0f;
                        bool jWait = wj.Wait > 0f;
                        float pushI = iWait == jWait ? 0.5f : iWait ? WaitPushFactor : (1f - WaitPushFactor);
                        float pushJ = 1f - pushI;
                        ti.position = ClampToWalkArea(ti.position + dir * (overlap * pushI));
                        tj.position = ClampToWalkArea(tj.position - dir * (overlap * pushJ));
                    }
                }
                if (!any) break;
            }
        }

        static WalkRig MakeRig(GameObject c)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in c.GetComponentsInChildren<Transform>(true)) if (!map.ContainsKey(t.name)) map[t.name] = t;
            var r = new WalkRig { Root = c.transform, RootPos = c.transform.localPosition,
                Bones = new Transform[WalkRig.Names.Length], Rest = new Quaternion[WalkRig.Names.Length] };
            for (int i = 0; i < WalkRig.Names.Length; i++)
            {
                if (!map.TryGetValue(WalkRig.Names[i], out var b))
                {
                    Debug.LogWarning("[Load3D] 骨 " + WalkRig.Names[i] + " がありません（歩きの動きなし）");
                    return null;
                }
                r.Bones[i] = b;
                r.Rest[i] = b.localRotation;
            }
            return r;
        }

        /// <summary>骨 b を、世界の向きの軸 axis のまわりに deg 度回す（親の今の向きを基準に）。</summary>
        static void Turn(Transform b, Vector3 axis, float deg)
        {
            var p = b.parent;
            var local = p != null ? Quaternion.Inverse(p.rotation) * axis : axis;
            b.localRotation = Quaternion.AngleAxis(deg, local) * b.localRotation;
        }

        /// <summary>
        /// 歩きの姿勢。足を前後に振り、ひざを曲げ、腕は足と逆に振る。腰と胸を少しひねり、体を上下にはずませる。
        /// 止まっているときは大きさ Amp を 0 に戻して、元の立ち姿に戻す。
        /// </summary>
        void PoseWalker(Walker w, float step)
        {
            if (w.Go == null) return;
            PoseRig(w.Rig, w.Go.transform, ref w.Amp, w.Phase, w.Wait <= 0f, step);
        }

        void PoseRig(WalkRig r, Transform tr, ref float amp, float phase, bool moving, float step)
        {
            if (r == null || r.Root == null) return;
            amp = Mathf.MoveTowards(amp, moving ? 1f : 0f, 5f * step);
            for (int i = 0; i < r.Bones.Length; i++) r.Bones[i].localRotation = r.Rest[i];
            float a = amp;
            if (a <= 0.001f) { r.Root.localPosition = r.RootPos; return; }
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            Vector3 right = tr.right, up = tr.up;
            var B = r.Bones;
            // 回す順は親から子へ（子の軸は親の今の向きで計算するため）
            Turn(B[0], up, 6f * s * a);                          // 腰のひねり
            Turn(B[1], up, -9f * s * a);                         // 胸は逆にひねる
            Turn(B[3], right, -30f * s * a);                     // 左の太もも（マイナス＝前）
            Turn(B[5], right, 30f * s * a);                      // 右の太もも
            Turn(B[4], right, 40f * Mathf.Max(0f, -c) * a);      // 左のひざ（足を前に出すときに曲げる）
            Turn(B[6], right, 40f * Mathf.Max(0f, c) * a);       // 右のひざ
            Turn(B[7], right, 28f * s * a);                      // 左腕は左足と逆
            Turn(B[9], right, -28f * s * a);                     // 右腕
            Turn(B[8], right, -15f * a);                         // ひじを少し曲げる
            Turn(B[10], right, -15f * a);
            // 両足がそろう瞬間に体がいちばん高くなる
            r.Root.localPosition = r.RootPos + Vector3.up * (0.02f * _unit * Mathf.Abs(c) * a);
        }

        // ---- メイン画面モード（Crowd3D から呼ぶ） ----

        void LoadMainDistance()
        {
            _mainDistance = Mathf.Clamp(PlayerPrefs.GetFloat(Main3DDistancePrefKey, Main3DDefaultDistance), Main3DMinDistance, Main3DMaxDistance);
        }

        void SaveMainDistance()
        {
            _mainDistanceDirty = false;
            PlayerPrefs.SetFloat(Main3DDistancePrefKey, _mainDistance);
            PlayerPrefs.Save();
        }

        float GetMainDistanceValue()
        {
            return _mainDistance;
        }

        void SetMainDistanceValue(float dist)
        {
            _mainDistance = Mathf.Clamp(dist, Main3DMinDistance, Main3DMaxDistance);
            SaveMainDistance();
            if (_mainMode && _site != null)
            {
                PlaceSiteCamera();
                if (!_mainRenderSuspended) ApplyLighting();
            }
        }

        void LoadMainAngle()
        {
            _mainAngle = Mathf.Clamp(PlayerPrefs.GetFloat(Main3DAnglePrefKey, Main3DDefaultAngle), Main3DMinAngle, Main3DMaxAngle);
        }

        float GetMainAngleValue()
        {
            return _mainAngle;
        }

        void SetMainAngleValue(float angle)
        {
            _mainAngle = Mathf.Clamp(angle, Main3DMinAngle, Main3DMaxAngle);
            PlayerPrefs.SetFloat(Main3DAnglePrefKey, _mainAngle);
            PlayerPrefs.Save();
            if (_mainMode && _site != null)
            {
                PlaceSiteCamera();
                if (!_mainRenderSuspended) ApplyLighting();
            }
        }

        void ClearBuildingPress()
        {
            _pressedBuilding = null;
            SetBuildingHighlight(null);
        }

        void SetBuildingHighlight(SitePartKind? kind)
        {
            if (_highlightedBuilding == kind) return;

            if (_highlightedBuilding.HasValue)
            {
                var prev = _highlightedBuilding.Value;
                for (int i = 0; i < _siteParts.Count; i++)
                {
                    var p = _siteParts[i];
                    if (p.Kind != prev || p.Renderers == null) continue;
                    for (int k = 0; k < p.Renderers.Length; k++)
                    {
                        var r = p.Renderers[k];
                        if (r == null) continue;
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++) r.SetPropertyBlock(null, m);
                        r.SetPropertyBlock(null);
                    }
                }
            }

            _highlightedBuilding = kind;

            if (kind.HasValue)
            {
                if (_highlightBlock == null) _highlightBlock = new MaterialPropertyBlock();
                var next = kind.Value;
                int slot = FacilitySlot(next);
                int activeStage = _mainSiteRoots[0] != null && slot >= 0 ? _facilityStages[slot] : Mathf.Clamp(_siteLv, 1, 3);
                for (int i = 0; i < _siteParts.Count; i++)
                {
                    var p = _siteParts[i];
                    if (p.Kind != next || p.Stage != activeStage || p.Tr == null || !p.Tr.gameObject.activeInHierarchy || p.Renderers == null) continue;
                    for (int k = 0; k < p.Renderers.Length; k++)
                    {
                        var r = p.Renderers[k];
                        if (r == null) continue;
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            var mat = mats[m];
                            if (mat == null || !mat.HasProperty("_Color")) continue;
                            Color c = mat.color;
                            var bright = new Color(c.r * BuildingHighlightFactor, c.g * BuildingHighlightFactor, c.b * BuildingHighlightFactor, c.a);
                            _highlightBlock.Clear();
                            _highlightBlock.SetColor("_Color", bright);
                            r.SetPropertyBlock(_highlightBlock, m);
                        }
                    }
                }
            }
        }

        /// <summary>指定施設の現在表示中部品のまとまりの Bounds を 3D カメラでメイン画面座標（1920×1080）の四角に写す。</summary>
        bool TryGetBuildingScreenRect(SitePartKind kind, out Rect rect, out float depth)
        {
            rect = default;
            depth = float.PositiveInfinity;
            if (_cam == null || _site == null) return false;
            int slot = FacilitySlot(kind);
            if (slot < 0) return false;
            int activeStage = _mainSiteRoots[0] != null ? _facilityStages[slot] : Mathf.Clamp(_siteLv, 1, 3);

            bool hasBounds = false;
            Bounds bounds = default;
            for (int i = 0; i < _siteParts.Count; i++)
            {
                var p = _siteParts[i];
                if (p.Kind != kind || p.Stage != activeStage || p.Tr == null || !p.Tr.gameObject.activeInHierarchy || p.Renderers == null) continue;
                for (int k = 0; k < p.Renderers.Length; k++)
                {
                    var r = p.Renderers[k];
                    if (r == null || !r.enabled) continue;
                    if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                    else bounds.Encapsulate(r.bounds);
                }
            }
            if (!hasBounds) return false;

            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            float minZ = float.PositiveInfinity;
            int visibleCorners = 0;
            for (int ix = 0; ix < 2; ix++)
            {
                float x = ix == 0 ? min.x : max.x;
                for (int iy = 0; iy < 2; iy++)
                {
                    float y = iy == 0 ? min.y : max.y;
                    for (int iz = 0; iz < 2; iz++)
                    {
                        float z = iz == 0 ? min.z : max.z;
                        Vector3 vp = _cam.WorldToViewportPoint(new Vector3(x, y, z));
                        if (vp.z <= 0f) continue;
                        visibleCorners++;
                        float sx = vp.x * 1920f;
                        float sy = (1f - vp.y) * 1080f;
                        if (sx < minX) minX = sx;
                        if (sx > maxX) maxX = sx;
                        if (sy < minY) minY = sy;
                        if (sy > maxY) maxY = sy;
                        if (vp.z < minZ) minZ = vp.z;
                    }
                }
            }
            if (visibleCorners == 0 || maxX <= minX || maxY <= minY) return false;
            rect = new Rect(minX, minY, maxX - minX, maxY - minY);
            Vector3 vpCenter = _cam.WorldToViewportPoint(bounds.center);
            depth = vpCenter.z > 0f ? vpCenter.z : minZ;
            return true;
        }

        static readonly SitePartKind[] BuildingKinds =
        {
            SitePartKind.Stadium,
            SitePartKind.Clubhouse,
            SitePartKind.Training,
            SitePartKind.Practice,
        };

        bool HitMainBuilding(Vector2 world1920, out SitePartKind hitKind)
        {
            hitKind = SitePartKind.Stadium;
            if (_cam == null || !_mainMode || _site == null) return false;
            bool found = false;
            float bestDepth = float.PositiveInfinity;
            for (int i = 0; i < BuildingKinds.Length; i++)
            {
                var k = BuildingKinds[i];
                if (!TryGetBuildingScreenRect(k, out var rect, out var depth)) continue;
                if (!rect.Contains(world1920)) continue;
                if (depth < bestDepth)
                {
                    bestDepth = depth;
                    hitKind = k;
                    found = true;
                }
            }
            return found;
        }

        void ResetMainCameraGesture()
        {
            _mainPinching = false;
            _mainPinchCooldown = false;
            _mainPointerActive = false;
            _mainSliding = false;
            ClearBuildingPress();
            Main3DHook.BlocksWorldTap = false;
            if (_mainDistanceDirty) SaveMainDistance();
        }

        /// <summary>
        /// T-090：メイン画面で詳細を開いたとき、選んだキャラが面の裏（画面の左 45%）にいたら、
        /// 見えている右側（0.45〜1.0）の真ん中（0.725）あたりまで 0.3 秒でなめらかに動かす。
        /// 右側に見えていれば動かさない。島の端は Clamp で止める。
        /// </summary>
        void FocusMainDetailCamera(string actorId)
        {
            _detailPanActive = false;
            if (!_mainMode || _site == null || _cam == null || string.IsNullOrEmpty(actorId)) return;
            if (!_mainActors.TryGetValue(actorId, out var actor) || actor == null || actor.Go == null) return;

            Vector3 worldPos = actor.Go.transform.position + Vector3.up * (_unit * 0.5f);
            Vector3 vp = _cam.WorldToViewportPoint(worldPos);
            if (vp.z > 0f && vp.x >= 0.45f && vp.x <= 1f)
                return;

            const float targetVx = 0.725f;
            float dvx = targetVx - vp.x;
            float depthUnits = vp.z > 0.1f ? vp.z / Mathf.Max(0.001f, _unit) : SiteDistance;
            float viewH = 2f * depthUnits * Mathf.Tan(SiteFov * 0.5f * Mathf.Deg2Rad);
            float viewW = viewH * _cam.aspect;
            float sx = _flip ? -1f : 1f;
            Vector2 current = _flip ? _lookFar : _look;
            Vector2 goal = Clamp(new Vector2(current.x - dvx * viewW * sx, current.y));
            if ((goal - current).sqrMagnitude < 0.001f) return;

            _detailPanFrom = current;
            _detailPanTo = goal;
            _detailPanTime = 0f;
            _detailPanActive = true;
        }

        void TickDetailCameraPan()
        {
            if (!_detailPanActive) return;
            if (!_mainMode || _site == null || _cam == null)
            {
                _detailPanActive = false;
                return;
            }

            _detailPanTime += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_detailPanTime / DetailPanDuration);
            float eased = t * t * (3f - 2f * t);
            Vector2 next = Clamp(Vector2.Lerp(_detailPanFrom, _detailPanTo, eased));
            if (_flip) _lookFar = next; else _look = next;
            PlaceSiteCamera();
            if (t >= 1f) _detailPanActive = false;
        }

        void UpdateMainCameraInput(bool canControl, bool uiBlocked, bool canTapBuilding, Vector2 world1920)
        {
            bool suppressTap = false;
            if (!_mainMode || _site == null || !canControl)
            {
                ResetMainCameraGesture();
                return;
            }

            // 1. 2本指ピンチ（端末）：距離が広がったら寄る、狭まったら引く（50〜180）
            if (Input.touchCount >= 2)
            {
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                float dist = Vector2.Distance(t0.position, t1.position);
                if (_mainPinching && _mainPinchLastDist > 1f && dist > 1f)
                {
                    float next = Mathf.Clamp(_mainDistance * (_mainPinchLastDist / dist), Main3DMinDistance, Main3DMaxDistance);
                    if (Mathf.Abs(next - _mainDistance) > 0.01f)
                    {
                        _mainDistance = next;
                        _mainDistanceDirty = true;
                        PlaceSiteCamera();
                        ApplyLighting();
                    }
                }
                _mainPinchLastDist = dist;
                _mainPinching = true;
                _detailPanActive = false;
                _mainPinchCooldown = true;
                _mainPointerActive = false;
                _mainSliding = false;
                ClearBuildingPress();
                Main3DHook.BlocksWorldTap = true;
                return;
            }

            if (_mainPinching)
            {
                _mainPinching = false;
                if (_mainDistanceDirty) SaveMainDistance();
            }

            // ピンチ直後は全ての指が離れるまでスライド・タップとして扱わない
            if (_mainPinchCooldown)
            {
                ClearBuildingPress();
                if (Input.touchCount > 0 || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
                {
                    Main3DHook.BlocksWorldTap = true;
                    return;
                }
                _mainPinchCooldown = false;
            }

            // 2. マウスホイール（エディタ用）：上回しで寄る、下回しで引く（50〜180）
            float wheel = Input.mouseScrollDelta.y;
            if (!uiBlocked && Mathf.Abs(wheel) > 0.001f)
            {
                float next = Mathf.Clamp(_mainDistance * Mathf.Pow(0.9f, wheel), Main3DMinDistance, Main3DMaxDistance);
                if (Mathf.Abs(next - _mainDistance) > 0.01f)
                {
                    _mainDistance = next;
                    PlaceSiteCamera();
                    ApplyLighting();
                    SaveMainDistance();
                }
            }

            // 3. 1本指スライド＆建物タップ：UI 外で押し始め、16 より大きく動いたらスライド、16 以下で離したらタップ
            bool hasTouch = Input.touchCount == 1;
            bool down = hasTouch ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            bool up = hasTouch
                ? (Input.GetTouch(0).phase == TouchPhase.Ended || Input.GetTouch(0).phase == TouchPhase.Canceled)
                : Input.GetMouseButtonUp(0);
            bool held = hasTouch ? !up : Input.GetMouseButton(0);
            Vector3 screenPos = hasTouch ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;

            if (down)
            {
                _mainSliding = false;
                _mainPointerActive = !uiBlocked;
                _mainDownWorld = world1920;
                _mainLastScreen = screenPos;
                if (!uiBlocked && canTapBuilding && HitMainBuilding(world1920, out var hitKind))
                {
                    _pressedBuilding = hitKind;
                    SetBuildingHighlight(hitKind);
                }
                else
                {
                    ClearBuildingPress();
                }
            }
            else if (_mainPointerActive && held)
            {
                if (!_mainSliding && Vector2.Distance(world1920, _mainDownWorld) > MainSlideThreshold)
                {
                    _mainSliding = true;
                    _mainLastScreen = screenPos;
                    ClearBuildingPress();
                }
                if (_mainSliding)
                {
                    _detailPanActive = false;
                    var d = screenPos - _mainLastScreen;
                    _mainLastScreen = screenPos;
                    if (d.sqrMagnitude >= 0.01f && Screen.height > 0)
                    {
                        float perPx = 2f * SiteDistance * Mathf.Tan(SiteFov * 0.5f * Mathf.Deg2Rad) / Screen.height;
                        float sx = _flip ? -1f : 1f;
                        var dl = new Vector2(-d.x * perPx * sx, -d.y * perPx / Mathf.Sin(SiteTilt * Mathf.Deg2Rad) * sx);
                        if (_flip) _lookFar += dl; else _look += dl;
                        _look = Clamp(_look);
                        _lookFar = Clamp(_lookFar);
                        PlaceSiteCamera();
                    }
                    suppressTap = true;
                }
                else if (_pressedBuilding.HasValue)
                {
                    if (!canTapBuilding)
                    {
                        ClearBuildingPress();
                    }
                    else
                    {
                        bool stillOver = TryGetBuildingScreenRect(_pressedBuilding.Value, out var rect, out _) && rect.Contains(world1920);
                        SetBuildingHighlight(stillOver ? _pressedBuilding : null);
                    }
                }
            }

            if (up)
            {
                bool canceled = hasTouch && Input.GetTouch(0).phase == TouchPhase.Canceled;
                SitePartKind? tappedBuilding = null;
                if (!canceled && !_mainSliding && _pressedBuilding.HasValue && canTapBuilding)
                {
                    if (HitMainBuilding(world1920, out var upKind))
                        tappedBuilding = upKind;
                    else if (TryGetBuildingScreenRect(_pressedBuilding.Value, out var rect, out _) && rect.Contains(world1920))
                        tappedBuilding = _pressedBuilding.Value;
                }
                ClearBuildingPress();
                if (_mainSliding) suppressTap = true;
                _mainPointerActive = false;
                _mainSliding = false;
                if (tappedBuilding.HasValue)
                    Main3DHook.OnBuildingTapped?.Invoke(SitePartToFacilityKind(tappedBuilding.Value));
            }

            Main3DHook.BlocksWorldTap = suppressTap;
        }

        internal void EnterMainMode()
        {
            Clear();
            _count = -1;
            _clubColorManual = false;
            LoadMainDistance();
            LoadMainAngle();
            ResetMainCameraGesture();
            _mainMode = true;
            _mainInitialized = false;
            _mainCastVisible = true;
            _mainRenderSuspended = false;
            _mainHeldId = null;
            EnsureCamera();
        }

        internal void ExitMainMode()
        {
            ClearMainActors();
            ResetMainCameraGesture();
            _mainHeldId = null;
            _mainInitialized = false;
            if (!_mainMode) return;
            _mainMode = false;
            DestroySite();
            _clubColorManual = false;
            if (_count < 0)
            {
                ReleaseTexture();
                if (_cam != null) { Destroy(_cam.gameObject); _cam = null; }
                if (_light != null) { Destroy(_light.gameObject); _light = null; }
            }
        }

        internal void SetMainCastVisible(bool visible)
        {
            if (_mainCastVisible == visible) return;
            _mainCastVisible = visible;
            if (_mainActorList.Count > 0)
            {
                RecordCrowdEvent(visible ? "show_cast" : "hide_cast", "-", "全員(" + _mainActorList.Count + "人)", false,
                    visible ? "閉鎖期間終了で再表示" : "閉鎖期間で全員非表示", Vector3.zero, 0f, 0f);
            }
            for (int i = 0; i < _mainActorList.Count; i++)
            {
                var a = _mainActorList[i];
                if (a.Go != null) a.Go.SetActive(visible && a.Visible);
            }
        }

        internal void SetMainPinnedActors(string frozenId, HashSet<string> slowIds, HashSet<string> standIds)
        {
            _mainFrozenId = frozenId;
            _mainSlowIds.Clear();
            if (slowIds != null)
                foreach (var id in slowIds) _mainSlowIds.Add(id);
            _mainStandIds.Clear();
            if (standIds != null)
                foreach (var id in standIds) _mainStandIds.Add(id);
        }

        void ClearMainActors()
        {
            if (_mainActorList.Count > 0)
            {
                RecordCrowdEvent("clear_actors", "-", "全員(" + _mainActorList.Count + "人)", false,
                    "3Dキャラ作り直し/終了", Vector3.zero, 0f, 0f);
            }
            for (int i = 0; i < _mainActorList.Count; i++)
            {
                ReleaseOwnFace(_mainActorList[i]);
                if (_mainActorList[i].Go != null) Destroy(_mainActorList[i].Go);
            }
            ReleaseFaceBaker();
            _mainActors.Clear();
            _mainActorList.Clear();
            _recentDespawns.Clear();
        }

        static uint StableHash(string text)
        {
            uint h = 2166136261u;
            if (string.IsNullOrEmpty(text)) return h;
            for (int i = 0; i < text.Length; i++)
            {
                h ^= text[i];
                h *= 16777619u;
            }
            return h;
        }

        Vector2 PosToBlender(Vector3 pos)
        {
            var right = Vector3.Cross(Vector3.up, _back);
            return new Vector2(Vector3.Dot(pos, right) / _unit, Vector3.Dot(pos, _back) / _unit);
        }

        Vector2 RoadLeftEntranceBlender()
        {
            float x = CurWalkX0;
            return new Vector2(x, (WalkBottom(x) + WalkTop(x)) * 0.5f);   // 橋のたもと
        }

        Vector2 ClubhouseEntranceBlender()
        {
            int stage = _mainMode && _mainSiteRoots[0] != null ? _facilityStages[1] : Mathf.Clamp(_siteLv, 1, 3);
            Vector2 doorOrig = _mainMode && _mainSiteRoots[0] != null ? _clubhouseDoorByStage[stage - 1] : _clubhouseDoorOrigBlender;
            Vector2 anchor = _siteStageGroupCenters.TryGetValue(StageGroupKey(SitePartKind.Clubhouse, stage), out var gc) ? gc : doorOrig;
            Vector2 shift = (anchor - ExpandCenter) * (SiteExpand - 1f);
            return doorOrig + shift;
        }

        /// <summary>選手は道の左端、スタッフ・フロントはクラブハウス正面の入口を返す。</summary>
        Vector2 EntranceBlenderFor(bool isSquad)
        {
            return isSquad ? RoadLeftEntranceBlender() : ClubhouseEntranceBlender();
        }

        Vector2 StadiumEntranceBlender()
        {
            return new Vector2(WalkX(StadiumDoorIslandX), WalkY(StadiumDoorIslandY));
        }

        /// <summary>帰り始めたときに決めた行き先（ホーム試合前の選手はスタジアム正面、その他は通常の入口）を返す。</summary>
        Vector2 ExitGateBlenderFor(MainActor actor)
        {
            if (actor != null && actor.Squad && actor.ExitToStadium) return StadiumEntranceBlender();
            return EntranceBlenderFor(actor != null && actor.Squad);
        }

        /// <summary>入口から敷地内の目標へ（建物を避けて道経由で）進むための次の経由点。</summary>
        Vector3 NextEnterWaypoint(MainActor actor, Vector3 pos, Vector3 finalTarget)
        {
            var cur = PosToBlender(pos);
            if (!actor.Squad && !InWalkArea(cur, 0.6f))
            {
                // 扉から広場へ。1 点に集まらないよう、行き先のある側へ広がって出る
                var door = ClubhouseEntranceBlender();
                float x = Mathf.Clamp(PosToBlender(finalTarget).x, door.x - DoorSpread, door.x + DoorSpread);
                return SitePoint(x, WalkTop(x) - 0.5f);
            }
            return finalTarget;
        }

        /// <summary>敷地内から入口へ（建物を避けて道経由で）帰るための次の経由点。</summary>
        Vector3 NextExitWaypoint(MainActor actor, Vector3 pos)
        {
            var gate = ExitGateBlenderFor(actor);
            if (actor.Squad && actor.ExitToStadium)
            {
                // まず歩ける所の奥のふち（WalkTop）の x 47〜53（人ごとに散らした位置）へ行き、そこからスタジアム入口へ入る
                if (!actor.ExitReachedEdge)
                {
                    var cur = PosToBlender(pos);
                    float edgeX = WalkX(actor.ExitSpreadX);
                    float edgeY = WalkTop(edgeX);
                    if (Mathf.Abs(cur.x - edgeX) > 1.2f || cur.y < edgeY - 1.0f)
                        return SitePoint(edgeX, edgeY);
                    actor.ExitReachedEdge = true;
                }
                return SitePoint(gate.x, gate.y);
            }
            if (!actor.Squad)
            {
                // 扉の前の広いふち（幅 16）のどこかまで行ってから、扉へ向かう
                var cur = PosToBlender(pos);
                float x = Mathf.Clamp(cur.x, gate.x - DoorSpread, gate.x + DoorSpread);
                if (Mathf.Abs(cur.x - x) > 0.5f || cur.y < WalkTop(x) - 1f)
                    return SitePoint(x, WalkTop(x));
            }
            return SitePoint(gate.x, gate.y);
        }

        /// <summary>帰り始めた位置から入口までの、経由点込みの道のりの長さ（ワールド単位）。</summary>
        float ExitPathDistance(bool isSquad, Vector3 startPos)
        {
            return WalkDistanceLimit(PosToBlender(startPos), EntranceBlenderFor(isSquad));
        }

        float ExitPathDistance(MainActor actor, Vector3 startPos)
        {
            return WalkDistanceLimit(PosToBlender(startPos), ExitGateBlenderFor(actor));
        }

        /// <summary>歩く道のりの見積もり（時間切れの判定用）。曲がり道でも足りるよう、横と奥行きの和にする。</summary>
        float WalkDistanceLimit(Vector2 a, Vector2 b)
        {
            return (Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y)) * _unit;
        }

        /// <summary>入口から目標位置までの、経由点込みの道のりの長さ（ワールド単位）。</summary>
        float EnterPathDistance(bool isSquad, Vector3 startPos, Vector3 finalTarget)
        {
            return WalkDistanceLimit(PosToBlender(startPos), PosToBlender(finalTarget));
        }

        static float CalcTransitMaxSeconds(float pathDist, float speed)
        {
            if (speed <= 1e-4f) return MainExitMaxLimitSeconds;
            return Mathf.Clamp(pathDist / speed + MainExitMarginSeconds, MainExitMarginSeconds, MainExitMaxLimitSeconds);
        }

        static StaffMember FindStaffMember(Club club, string id)
        {
            if (club == null || string.IsNullOrEmpty(id)) return null;
            var team = club.Team;
            if (team != null)
            {
                var found = MatchStaff(id, team.Manager, team.HeadCoach, team.PhysicalCoach, team.Doctor)
                    ?? MatchStaff(id, team.Coaches)
                    ?? MatchStaff(id, team.Trainers);
                if (found != null) return found;
            }
            var front = club.Front;
            if (front != null)
            {
                var found = MatchStaff(id, front.Secretary, front.GeneralManager)
                    ?? MatchStaff(id, front.Strengthening)
                    ?? MatchStaff(id, front.Sales)
                    ?? MatchStaff(id, front.PublicRelations)
                    ?? MatchStaff(id, front.Business)
                    ?? MatchStaff(id, front.Academy);
                if (found != null) return found;
            }
            return null;
        }

        static StaffMember MatchStaff(string id, params StaffMember[] list)
        {
            if (list == null) return null;
            for (int i = 0; i < list.Length; i++)
                if (list[i] != null && list[i].Id == id) return list[i];
            return null;
        }

        static MainBodyOutfit ResolveMainOutfit(Club club, string id)
        {
            var staff = FindStaffMember(club, id);
            if (staff == null) return MainBodyOutfit.Uniform;
            return staff.IsFrontOffice ? MainBodyOutfit.Suit : MainBodyOutfit.Track;
        }

        static string FindPersonName(Club club, string id)
        {
            if (club == null || string.IsNullOrEmpty(id)) return id ?? "";
            var squad = club.Squad;
            if (squad != null)
            {
                for (int i = 0; i < squad.Count; i++)
                    if (squad[i] != null && squad[i].Id == id) return squad[i].Name;
            }
            var staff = FindStaffMember(club, id);
            if (staff != null) return staff.Name;
            return id;
        }

        /// <summary>扉の奥へ向かう単位ベクトル（クラブハウス・スタジアム＝建物の奥、道の左端＝敷地の外）。</summary>
        Vector3 DoorInwardDir(bool isSquad)
        {
            return isSquad ? -Vector3.Cross(Vector3.up, _back).normalized : _back.normalized;
        }

        Vector3 ExitDoorInwardDir(MainActor actor)
        {
            if (actor != null && actor.Squad && actor.ExitToStadium) return _back.normalized;
            return DoorInwardDir(actor != null && actor.Squad);
        }

        bool IsWorldOnScreen(Vector3 worldPos)
        {
            if (_cam == null) return false;
            Vector3 vp = _cam.WorldToViewportPoint(worldPos);
            return vp.z > 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
        }

        void RecordCrowdEvent(string action, string id, string name, bool isSquad, string reason, Vector3 worldPos, float distUnits, float elapsedSeconds, float maxSeconds = -1f)
        {
            if (!Debug.isDebugBuild) return;
            string role = isSquad ? "選手" : "スタッフ";
            bool onScreen = IsWorldOnScreen(worldPos);
            string screenTag = onScreen ? "画面内" : "画面外";
            string extra = maxSeconds > 0f ? " max=" + maxSeconds.ToString("F1") + "s" : "";
            string logLine = "[Crowd3D] " + action + " id=" + id + " name=" + name + " role=" + role
                + " reason=" + reason + " pos=" + screenTag + " dist=" + distUnits.ToString("F1") + extra
                + " elapsed=" + elapsedSeconds.ToString("F1") + "s";
            Debug.Log(logLine);

            var now = System.DateTime.Now;
            string dayKey = now.ToString("yyyy-MM-dd");
            string timeStr = now.ToString("HH:mm:ss");

            // 画面左上の直近 6 件表示に追加
            string shortLine = timeStr + " " + name + " " + reason + " (" + screenTag + ")";
            _crowdOverlayLines.Add(shortLine);
            while (_crowdOverlayLines.Count > CrowdLogOverlayCount) _crowdOverlayLines.RemoveAt(0);

            // persistentDataPath/crowd3d_log.txt へ 1 日ぶん・最大 2,000 行で保存
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "crowd3d_log.txt");
                if (!_crowdLogLoaded)
                {
                    _crowdLogLoaded = true;
                    _crowdLogDay = dayKey;
                    if (File.Exists(path))
                    {
                        var existing = File.ReadAllLines(path);
                        for (int i = 0; i < existing.Length; i++)
                        {
                            if (existing[i].StartsWith(dayKey)) _crowdLogLines.Enqueue(existing[i]);
                            while (_crowdLogLines.Count > CrowdLogMaxFileLines) _crowdLogLines.Dequeue();
                        }
                    }
                }
                if (_crowdLogDay != dayKey)
                {
                    _crowdLogDay = dayKey;
                    _crowdLogLines.Clear();
                }

                string fileEntry = dayKey + " " + timeStr + " " + logLine;
                _crowdLogLines.Enqueue(fileEntry);
                bool trimmed = false;
                while (_crowdLogLines.Count > CrowdLogMaxFileLines)
                {
                    _crowdLogLines.Dequeue();
                    trimmed = true;
                }
                if (trimmed || _crowdLogLines.Count == 1)
                    File.WriteAllLines(path, _crowdLogLines.ToArray());
                else
                    File.AppendAllText(path, fileEntry + "\n");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Crowd3D] log file: " + e.Message);
            }
        }

        Vector3 Map2DToSite(Vector2 feet2D)
        {
            // 2D の奥行きを、その横位置で歩ける奥行きいっぱいに割り当てる。
            // （前は敷地全体の奥行きに当ててから道へ押し戻していたので、約半分の人が道の手前のふちの 1 本の線に並んでいた）
            float tx = Mathf.InverseLerp(Map2DX0, Map2DX1, feet2D.x);
            float ty = Mathf.InverseLerp(Map2DYBottom, Map2DYTop, feet2D.y);
            float bx = Mathf.Lerp(CurWalkX0, CurWalkX1, tx);
            return ClampToWalkArea(SitePoint(bx, Mathf.Lerp(WalkBottom(bx), WalkTop(bx), ty)));
        }

        string ResolveHairId(int genderIdx, uint hash)
        {
            var ids = HairIdsByGender[genderIdx];
            string picked = ids[(int)(hash % (uint)ids.Length)];
            if (LoadCharPrefab(picked) != null) return picked;
            for (int k = 0; k < ids.Length; k++)
                if (LoadCharPrefab(ids[k]) != null) return ids[k];
            return null;
        }

        MainActor SpawnMainActor(Club club, GroundCrowd.PersonSnapshot snap, string personName, Vector3 startPos, ActorState state, float maxStateSeconds, float initialScale = 1f)
        {
            int g = snap.Gender == Gender.Female ? 1 : 0;
            uint h = StableHash(snap.Id);
            string hairId = ResolveHairId(g, h);
            if (hairId == null) return null;
            int hairColor = (int)((h / (uint)HairIdsByGender[g].Length) % (uint)HashedHairColors);
            // 選手は、試合・劇・顔の写真と同じ髪型と髪の色にする（名前から決まる）
            var player = AvatarLibrary.FaceLookup != null ? AvatarLibrary.FaceLookup(snap.Id) : null;
            if (player != null)
            {
                string look = SoccerLife.Adv.AdvLook.HairStyleFor(player.Name, g == 0);
                if (LoadCharPrefab(look) != null)
                {
                    hairId = look;
                    hairColor = LookHairColor[SoccerLife.Adv.AdvLook.HairColorIndexFor(player.Name)];
                }
            }

            var root = new GameObject("main3d_" + snap.Id);
            root.transform.position = startPos;
            root.transform.localScale = Vector3.one * (CharScale * initialScale);
            Vector3 toCam = _cam != null ? -_cam.transform.forward : -_back;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 1e-6f) root.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);

            var outfit = ResolveMainOutfit(club, snap.Id);
            var model = CreateChibiModel("char2_" + snap.Id, g, hairId, hairColor, root.transform, outfit, snap.Id);
            if (model == null) { Destroy(root); return null; }
            ApplyToon(model, _toon);
            ApplyClubColor();
            SetLayer(root);

            var actor = new MainActor
            {
                Id = snap.Id,
                Name = personName,
                Go = root,
                Rig = MakeRig(model),
                GenderIndex = g,
                Phase = (h % 360u) * Mathf.Deg2Rad,
                Amp = 0f,
                LastPos = startPos,
                AnimScale = initialScale,
                Age = 0f,
                Alpha = snap.Alpha,
                Squad = snap.Squad,
                Visible = true,
                State = state,
                StateTimer = 0f,
                MaxStateSeconds = maxStateSeconds,
            };
            DecideOwnFace(actor, player, FindStaffMember(club, snap.Id), HairColors[hairColor]);
            root.SetActive(_mainCastVisible);
            _mainActors.Add(snap.Id, actor);
            _mainActorList.Add(actor);
            return actor;
        }

        void BeginMainActorExit(MainActor actor, string reason, float transitSpeed)
        {
            if (actor == null || actor.Go == null || actor.State == ActorState.Exiting || actor.State == ActorState.ExitingDoor) return;
            actor.AnimScale = 1f;
            ApplyActorScale(actor);
            actor.SideOffset = 0f;
            actor.YieldTimer = 0f;
            actor.StuckTimer = 0f;
            actor.GhostTimer = 0f;
            // 帰り始めた瞬間にその人の行き先（橋かスタジアム）を決めて覚え、途中で変えない
            actor.ExitToStadium = actor.Squad && Main3DHook.SquadExitToStadium;
            actor.ExitReachedEdge = false;
            float spreadFrac = (StableHash(actor.Id) % 1000u) / 999f;
            actor.ExitSpreadX = Mathf.Lerp(StadiumDoorSpreadMinX, StadiumDoorSpreadMaxX, spreadFrac);
            float pathDist = ExitPathDistance(actor, actor.Go.transform.position);
            actor.State = ActorState.Exiting;
            actor.StateTimer = 0f;
            actor.MaxStateSeconds = CalcTransitMaxSeconds(pathDist, transitSpeed);
            actor.ExitReason = actor.ExitToStadium ? (reason + "(スタジアム)") : reason;
            RecordCrowdEvent("exit", actor.Id, actor.Name, actor.Squad, actor.ExitReason, actor.Go.transform.position,
                pathDist / Mathf.Max(0.001f, _unit), 0f, actor.MaxStateSeconds);
        }

        void BeginMainActorExitDoor(MainActor actor)
        {
            var gate = ExitGateBlenderFor(actor);
            var gateWorld = SitePoint(gate.x, gate.y);
            Vector3 inward = ExitDoorInwardDir(actor);
            actor.ExitElapsed = actor.StateTimer;
            actor.State = ActorState.ExitingDoor;
            actor.StateTimer = 0f;
            actor.AnimStartPos = actor.Go.transform.position;
            actor.AnimEndPos = gateWorld + inward * (DoorStepUnits * _unit);
            actor.AnimScale = 1f;
        }

        static bool HasLowerYieldPriority(string idA, string idB)
        {
            uint ha = StableHash(idA);
            uint hb = StableHash(idB);
            if (ha != hb) return ha > hb;
            return string.CompareOrdinal(idA, idB) > 0;
        }

        void MoveMainActorToward(MainActor actor, Vector3 waypoint, float maxStep, float dt, bool clampWalkArea)
        {
            var tr = actor.Go.transform;
            if (clampWalkArea) waypoint = RouteInsideWalkArea(tr.position, waypoint);
            Vector3 diff = waypoint - tr.position; diff.y = 0f;
            float dist = diff.magnitude;
            if (dist <= 0.05f * _unit || maxStep <= 0f) return;
            Vector3 dir = diff / dist;
            float move = Mathf.Min(dist, maxStep);
            Vector3 next = tr.position + dir * move;
            tr.position = clampWalkArea ? ClampToWalkArea(next) : next;
            var look = Quaternion.LookRotation(dir, Vector3.up);
            tr.rotation = Quaternion.RotateTowards(tr.rotation, look, AvoidTurnSpeed * dt);
        }

        /// <summary>メイン画面モード：向かい合い・交差・停止キャラの先読み回避と譲り（Active のみ）。</summary>
        void StepActiveActorsWithYield(float dt, float baseSpeed, float transitSpeed)
        {
            float sumR = CharRadius * 2f;
            float maxSide = sumR * MainSideOffsetFactor;
            float maxDetour = sumR * MainMaxDetourFactor;
            float sideReturnRate = maxSide / MainSideReturnSeconds;
            float baseStep = baseSpeed * dt;
            float fastStep = transitSpeed * dt;
            float warpDist = MainWarpThresholdUnits * _unit;
            float invUnit = 1f / Mathf.Max(0.001f, _unit);
            int count = _mainActorList.Count;

            // 1. 各 Active アクターの固定・停止状態と進行方向を準備
            for (int i = 0; i < count; i++)
            {
                var a = _mainActorList[i];
                if (a.State != ActorState.Active || a.Go == null) continue;
                a.Pinned = (a.Id == _mainHeldId) || (a.Id == _mainFrozenId)
                    || _mainSlowIds.Contains(a.Id) || _mainStandIds.Contains(a.Id);
                Vector3 toTarget = a.TargetPos - a.Go.transform.position; toTarget.y = 0f;
                bool nearTarget = toTarget.magnitude <= 0.4f * _unit;
                a.Stationary = a.Pinned || (!a.TargetMoving && nearTarget);
            }

            // 2. 先読み（1.5 秒以内）で横ずれ・譲り停止を決定して移動
            for (int i = 0; i < count; i++)
            {
                var ai = _mainActorList[i];
                if (ai.State != ActorState.Active || ai.Go == null) continue;
                var ti = ai.Go.transform;
                Vector3 pos = ti.position;
                Vector3 toTarget = ai.TargetPos - pos; toTarget.y = 0f;
                float distToTarget = toTarget.magnitude;

                // 60 より遠くへ写された場合だけ、画面外移設または 0.3 秒縮小→拡大演出
                if (!ai.Pinned && distToTarget > warpDist)
                {
                    bool fromVis = IsWorldOnScreen(pos);
                    bool toVis = IsWorldOnScreen(ai.TargetPos);
                    if (!fromVis && !toVis)
                    {
                        ti.position = ai.TargetPos;
                        ai.LastPos = ai.TargetPos;
                        ai.SideOffset = 0f;
                        ai.YieldTimer = 0f;
                        RecordCrowdEvent("warp", ai.Id, ai.Name, ai.Squad, "大移動(画面外)", ai.TargetPos, distToTarget * invUnit, 0f);
                    }
                    else
                    {
                        ai.State = ActorState.WarpOut;
                        ai.StateTimer = 0f;
                        ai.AnimEndPos = ai.TargetPos;
                        ai.SideOffset = 0f;
                        ai.YieldTimer = 0f;
                        RecordCrowdEvent("warp", ai.Id, ai.Name, ai.Squad, "大移動(縮小演出)", pos, distToTarget * invUnit, 0f);
                    }
                    continue;
                }

                // 吹き出し・向き合い中・タップ押下中・停止中の人は押さず動かさない
                if (ai.Stationary)
                {
                    ai.YieldTimer = 0f;
                    ai.StuckTimer = 0f;
                    ai.GhostTimer = 0f;
                    ai.SideOffset = Mathf.MoveTowards(ai.SideOffset, 0f, sideReturnRate * dt);
                    if (!ai.Pinned && distToTarget > 0.08f * _unit)
                        MoveMainActorToward(ai, ai.TargetPos, baseStep, dt, true);
                    continue;
                }

                // 詰まりからのすり抜け脱出中（1.5 秒間）：よける・譲るをやめて他キャラをすり抜けて目標へ進む
                if (ai.GhostTimer > 0f)
                {
                    ai.GhostTimer = Mathf.Max(0f, ai.GhostTimer - dt);
                    ai.YieldTimer = 0f;
                    ai.SideOffset = 0f;
                    float ghostStep = distToTarget > maxDetour ? fastStep : baseStep;
                    MoveMainActorToward(ai, ai.TargetPos, ghostStep, dt, true);
                    continue;
                }

                // 横から来る相手に譲って一時停止中
                if (ai.YieldTimer > 0f)
                {
                    ai.YieldTimer = Mathf.Max(0f, ai.YieldTimer - dt);
                    continue;
                }

                Vector3 myDir = distToTarget > 1e-4f ? toTarget / distToTarget : ti.forward;
                myDir.y = 0f;
                if (myDir.sqrMagnitude > 1e-6f) myDir.Normalize();
                Vector3 myRight = Vector3.Cross(Vector3.up, myDir);
                if (myRight.sqrMagnitude > 1e-6f) myRight.Normalize();
                Vector3 myVel = myDir * baseSpeed;

                float wantSide = 0f;
                bool triggerYield = false;
                float hitDist = sumR * 1.15f;
                float hitDistSq = hitDist * hitDist;

                for (int j = 0; j < count; j++)
                {
                    if (j == i) continue;
                    var aj = _mainActorList[j];
                    if (aj.Go == null || !aj.Visible) continue;
                    if (aj.State != ActorState.Active && aj.State != ActorState.Entering && aj.State != ActorState.Exiting) continue;
                    if (aj.GhostTimer > 0f) continue;

                    Vector3 relP = aj.Go.transform.position - pos; relP.y = 0f;
                    float curDistSq = relP.sqrMagnitude;
                    float searchR = sumR + baseSpeed * MainPredictSeconds * 2f;
                    if (curDistSq > searchR * searchR) continue;
                    // すでに完全に後ろへ過ぎた相手は無視
                    if (Vector3.Dot(myDir, relP) < -sumR * 0.4f) continue;

                    bool jStationary = aj.State == ActorState.Active && aj.Stationary;
                    Vector3 otherVel = jStationary ? Vector3.zero : aj.Velocity;
                    Vector3 relV = otherVel - myVel;
                    float relVSq = relV.sqrMagnitude;
                    float tClosest = relVSq > 1e-5f
                        ? Mathf.Clamp(-Vector3.Dot(relP, relV) / relVSq, 0f, MainPredictSeconds)
                        : 0f;
                    Vector3 futureRel = relP + relV * tClosest;
                    if (futureRel.sqrMagnitude >= hitDistSq) continue;

                    if (jStationary)
                    {
                        // 止まっている人・吹き出し・向き合い中の人の前では、歩いている側が回り込む
                        float sideSign = Vector3.Dot(myRight, relP) > 0f ? -1f : 1f;
                        // 歩ける範囲内に収まる側を優先
                        Vector3 probe = pos + myRight * (sideSign * maxSide);
                        Vector3 clamped = ClampToWalkArea(probe);
                        if ((clamped - probe).sqrMagnitude > 1f) sideSign = -sideSign;
                        wantSide = sideSign * maxSide;
                    }
                    else
                    {
                        Vector3 otherDir = otherVel.sqrMagnitude > 0.04f ? otherVel.normalized : aj.Go.transform.forward;
                        otherDir.y = 0f;
                        if (otherDir.sqrMagnitude > 1e-6f) otherDir.Normalize();
                        float dot = Vector3.Dot(myDir, otherDir);
                        if (dot < MainHeadOnDot)
                        {
                            // 正面に近い（角度差 > 120 度）：基本は右へずれる。道の外に出て戻される側は反対側を選ぶ
                            float sideSign = 1f;
                            Vector3 probeR = pos + myRight * maxSide;
                            Vector3 clampedR = ClampToWalkArea(probeR);
                            if ((clampedR - probeR).sqrMagnitude > (0.5f * _unit) * (0.5f * _unit))
                            {
                                Vector3 probeL = pos - myRight * maxSide;
                                Vector3 clampedL = ClampToWalkArea(probeL);
                                if ((clampedL - probeL).sqrMagnitude < (clampedR - probeR).sqrMagnitude)
                                    sideSign = -1f;
                            }
                            wantSide = sideSign * maxSide;
                        }
                        else if (dot < 0.7f && HasLowerYieldPriority(ai.Id, aj.Id))
                        {
                            // 横から交差：id 順で後の人が 0.6 秒止まって先の人を通す（同方向追従では止めない）
                            triggerYield = true;
                        }
                    }
                }

                if (triggerYield)
                {
                    ai.YieldTimer = MainYieldSeconds;
                    continue;
                }

                if (Mathf.Abs(wantSide) > 0.01f)
                {
                    ai.SideRightAxis = myRight;
                    ai.SideOffset = Mathf.MoveTowards(ai.SideOffset, wantSide, maxSide * 3f * dt);
                }
                else
                {
                    ai.SideOffset = Mathf.MoveTowards(ai.SideOffset, 0f, sideReturnRate * dt);
                }

                Vector3 rightAxis = ai.SideRightAxis.sqrMagnitude > 1e-4f ? ai.SideRightAxis : myRight;
                Vector3 detour = rightAxis * ai.SideOffset;
                if (detour.magnitude > maxDetour) detour = detour.normalized * maxDetour;
                Vector3 steerTarget = ClampToWalkArea(ai.TargetPos + detour);
                // 横ずれ先が道の外で戻されて現在位置に重なり前進できないときは、目標へ寄せて止まらないようにする
                Vector3 toSteer = steerTarget - pos; toSteer.y = 0f;
                if (distToTarget > MainStuckMinTargetDist * _unit && toSteer.magnitude < 0.2f * _unit)
                {
                    ai.SideOffset = 0f;
                    steerTarget = ai.TargetPos;
                }

                // 2D 目標から離れているときは最大 2.5 倍速まで使って追いかける（瞬間移動なし）
                float step = distToTarget > maxDetour ? fastStep : baseStep;
                MoveMainActorToward(ai, steerTarget, step, dt, true);
            }
        }

        internal void SyncMainScreen(float deltaTime, Club club, List<GroundCrowd.PersonSnapshot> people, bool stageSquadDeparture = false, bool hideNonSquad = false)
        {
            if (!_mainMode) EnterMainMode();
            if (_site == null || _mainSiteRoots[0] == null)
            {
                if (!LoadMainSites(club)) return;
            }
            else
            {
                ApplyFacilityStages(club, false);
            }

            if (!_clubColorManual && club != null)
            {
                var clubs = WorldFactory.Clubs;
                if (clubs != null && clubs.Length > 0 && club.EmblemIndex >= 1 && club.EmblemIndex <= clubs.Length)
                {
                    int idx = club.EmblemIndex - 1;
                    if (_clubColorIdx != idx)
                    {
                        _clubColorIdx = idx;
                        ApplyClubColor();
                    }
                }
            }

            _mainSeenIds.Clear();
            float dt = Mathf.Max(0f, deltaTime);
            float baseSpeed = Speed * CharScale * NewModelSpeed * MainMoveSpeedScale;
            float transitSpeed = baseSpeed * MainExitSpeedScale;
            float exitStep = transitSpeed * dt;
            float invUnit = 1f / Mathf.Max(0.001f, _unit);
            bool firstSync = !_mainInitialized;
            float nowUnscaled = Time.unscaledTime;

            if (people != null)
            {
                for (int i = 0; i < people.Count; i++)
                {
                    var snap = people[i];
                    bool presentIn2D = snap.Visible && !snap.Leaving;
                    MainActor actor;
                    bool exists = _mainActors.TryGetValue(snap.Id, out actor);

                    if (presentIn2D)
                    {
                        _mainSeenIds.Add(snap.Id);
                        var target = Map2DToSite(snap.Feet);

                        if (!exists)
                        {
                            string personName = FindPersonName(club, snap.Id);
                            DespawnRecord recent;
                            bool reappearedFast = _recentDespawns.TryGetValue(snap.Id, out recent)
                                && (nowUnscaled - recent.Time) < RecentDespawnSeconds;

                            if (firstSync && !snap.Arriving)
                            {
                                var created = SpawnMainActor(club, snap, personName, target, ActorState.Active, 0f, 1f);
                                if (created != null)
                                {
                                    created.TargetPos = target;
                                    created.LastTargetPos = target;
                                    created.HasLastTarget = true;
                                    float gateDist = ExitPathDistance(snap.Squad, target) * invUnit;
                                    RecordCrowdEvent("spawn", created.Id, created.Name, created.Squad, "最初からいた", target, gateDist, 0f);
                                }
                            }
                            else if (reappearedFast)
                            {
                                // 消してから 2 秒以内にまた来た人は、消した所から歩かせる
                                _recentDespawns.Remove(snap.Id);
                                float enterDist = EnterPathDistance(snap.Squad, recent.Pos, target);
                                float maxSec = CalcTransitMaxSeconds(enterDist, transitSpeed);
                                var created = SpawnMainActor(club, snap, personName, recent.Pos, ActorState.Entering, maxSec, 1f);
                                if (created != null)
                                {
                                    created.TargetPos = target;
                                    created.LastTargetPos = target;
                                    created.HasLastTarget = true;
                                    RecordCrowdEvent("spawn", created.Id, created.Name, created.Squad, "再出現(2秒以内)", recent.Pos, enterDist * invUnit, 0f, maxSec);
                                }
                            }
                            else
                            {
                                // 入口の奥から 0.4 秒で大きくしながら 1 歩出てくる
                                var gate = EntranceBlenderFor(snap.Squad);
                                var gateWorld = SitePoint(gate.x, gate.y);
                                Vector3 inward = DoorInwardDir(snap.Squad);
                                Vector3 doorStart = gateWorld + inward * (DoorStepUnits * _unit);
                                float enterDist = EnterPathDistance(snap.Squad, gateWorld, target);
                                float maxSec = CalcTransitMaxSeconds(enterDist, transitSpeed);
                                var created = SpawnMainActor(club, snap, personName, doorStart, ActorState.EnteringDoor, maxSec, DoorMinScale);
                                if (created != null)
                                {
                                    created.AnimStartPos = doorStart;
                                    created.AnimEndPos = gateWorld;
                                    created.TargetPos = target;
                                    created.LastTargetPos = target;
                                    created.HasLastTarget = true;
                                    if (inward.sqrMagnitude > 1e-6f)
                                        created.Go.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);
                                    RecordCrowdEvent("spawn", created.Id, created.Name, created.Squad, "来る", gateWorld, enterDist * invUnit, 0f, maxSec);
                                    RecordCrowdEvent("enter", created.Id, created.Name, created.Squad, "来る", gateWorld, enterDist * invUnit, 0f, maxSec);
                                }
                            }
                            continue;
                        }

                        actor.Alpha = snap.Alpha;
                        actor.Squad = snap.Squad;
                        actor.Visible = true;
                        actor.Age += dt;
                        actor.TargetMoving = actor.HasLastTarget && (target - actor.LastTargetPos).sqrMagnitude > (0.02f * _unit) * (0.02f * _unit);
                        actor.LastTargetPos = target;
                        actor.HasLastTarget = true;
                        actor.TargetPos = target;
                        if (actor.Go == null) continue;
                        if (actor.Go.activeSelf != _mainCastVisible) actor.Go.SetActive(_mainCastVisible);

                        // 帰り途中（扉縮小中含む）だった人が再び在席に戻ったら、その場から引き返す
                        if (actor.State == ActorState.Exiting || actor.State == ActorState.ExitingDoor)
                        {
                            actor.AnimScale = 1f;
                            ApplyActorScale(actor);
                            float enterDist = EnterPathDistance(actor.Squad, actor.Go.transform.position, target);
                            actor.State = ActorState.Entering;
                            actor.StateTimer = 0f;
                            actor.MaxStateSeconds = CalcTransitMaxSeconds(enterDist, transitSpeed);
                            RecordCrowdEvent("enter", actor.Id, actor.Name, actor.Squad, "来る(Uターン)", actor.Go.transform.position, enterDist * invUnit, 0f, actor.MaxStateSeconds);
                        }

                        if (actor.State == ActorState.EnteringDoor)
                        {
                            actor.StateTimer += dt;
                            float t = Mathf.Clamp01(actor.StateTimer / DoorAnimSeconds);
                            actor.Go.transform.position = Vector3.Lerp(actor.AnimStartPos, actor.AnimEndPos, t);
                            actor.AnimScale = Mathf.Lerp(DoorMinScale, 1f, t);
                            ApplyActorScale(actor);
                            if (t >= 1f)
                            {
                                actor.AnimScale = 1f;
                                ApplyActorScale(actor);
                                actor.State = ActorState.Entering;
                                actor.StateTimer = 0f;
                            }
                        }
                        else if (actor.State == ActorState.Entering)
                        {
                            if (actor.Id == _mainHeldId) continue;
                            actor.StateTimer += dt;
                            var wp = NextEnterWaypoint(actor, actor.Go.transform.position, target);
                            bool onRoad = InWalkArea(PosToBlender(actor.Go.transform.position), 0.6f);
                            MoveMainActorToward(actor, wp, exitStep, dt, onRoad);
                            Vector3 rem = target - actor.Go.transform.position; rem.y = 0f;
                            float maxEnter = actor.MaxStateSeconds > 0f ? actor.MaxStateSeconds : MainExitMaxLimitSeconds;
                            if ((onRoad && rem.magnitude <= 2.5f * _unit) || actor.StateTimer >= maxEnter)
                            {
                                actor.State = ActorState.Active;
                                actor.StateTimer = 0f;
                            }
                        }
                        else if (actor.State == ActorState.WarpOut)
                        {
                            actor.StateTimer += dt;
                            float t = Mathf.Clamp01(actor.StateTimer / MainWarpAnimSeconds);
                            actor.AnimScale = Mathf.Lerp(1f, DoorMinScale, t);
                            ApplyActorScale(actor);
                            if (t >= 1f)
                            {
                                actor.Go.transform.position = target;
                                actor.LastPos = target;
                                actor.State = ActorState.WarpIn;
                                actor.StateTimer = 0f;
                            }
                        }
                        else if (actor.State == ActorState.WarpIn)
                        {
                            actor.StateTimer += dt;
                            float t = Mathf.Clamp01(actor.StateTimer / MainWarpAnimSeconds);
                            actor.AnimScale = Mathf.Lerp(DoorMinScale, 1f, t);
                            ApplyActorScale(actor);
                            if (t >= 1f)
                            {
                                actor.AnimScale = 1f;
                                ApplyActorScale(actor);
                                actor.State = ActorState.Active;
                                actor.StateTimer = 0f;
                            }
                        }
                    }
                    else
                    {
                        // 帰る（Leaving）または隠れた（HideNonSquad・Hidden）場合：
                        // すでに 3D にいる人だけ入口へ向かって歩かせる（作って 2 秒以内の人もその場から入口へ歩かせる）。
                        if (exists && actor.Go != null)
                        {
                            _mainSeenIds.Add(snap.Id);
                            actor.Squad = snap.Squad;
                            actor.Age += dt;
                            if (actor.State != ActorState.Exiting && actor.State != ActorState.ExitingDoor)
                            {
                                string reason = (hideNonSquad && !snap.Squad) || (stageSquadDeparture && snap.Squad)
                                    ? "試合日の退場"
                                    : snap.Leaving ? "帰る" : "不在";
                                BeginMainActorExit(actor, reason, transitSpeed);
                            }
                        }
                    }
                }
            }

            // リストから消えた人（退団など）もその場で消さず入口へ帰らせる
            for (int i = 0; i < _mainActorList.Count; i++)
            {
                var a = _mainActorList[i];
                if (!_mainSeenIds.Contains(a.Id) && a.State != ActorState.Exiting && a.State != ActorState.ExitingDoor)
                    BeginMainActorExit(a, "退団", transitSpeed);
            }

            // Active のキャラを先読み回避・譲り付きで進める
            StepActiveActorsWithYield(dt, baseSpeed, transitSpeed);

            // 帰っている途中のキャラを入口へ歩かせ、到着したら 0.4 秒で扉の奥へ小さくしながら消す
            _mainRemoveIds.Clear();
            for (int i = 0; i < _mainActorList.Count; i++)
            {
                var a = _mainActorList[i];
                if (a.State != ActorState.Exiting && a.State != ActorState.ExitingDoor) continue;
                if (a.Go == null) { _mainRemoveIds.Add(a.Id); continue; }
                a.StateTimer += dt;
                a.Visible = true;
                if (a.Go.activeSelf != _mainCastVisible) a.Go.SetActive(_mainCastVisible);

                if (a.State == ActorState.ExitingDoor)
                {
                    float t = Mathf.Clamp01(a.StateTimer / DoorAnimSeconds);
                    a.Go.transform.position = Vector3.Lerp(a.AnimStartPos, a.AnimEndPos, t);
                    a.AnimScale = Mathf.Lerp(1f, DoorMinScale, t);
                    ApplyActorScale(a);
                    Vector3 inward = ExitDoorInwardDir(a);
                    if (inward.sqrMagnitude > 1e-6f)
                        a.Go.transform.rotation = Quaternion.RotateTowards(a.Go.transform.rotation, Quaternion.LookRotation(inward, Vector3.up), AvoidTurnSpeed * dt);
                    if (t >= 1f)
                    {
                        string baseReason = string.IsNullOrEmpty(a.ExitReason) ? "帰る" : a.ExitReason;
                        RecordCrowdEvent("despawn", a.Id, a.Name, a.Squad, baseReason + "(扉退出)", a.Go.transform.position, 0f, a.ExitElapsed + a.StateTimer, a.MaxStateSeconds);
                        _mainRemoveIds.Add(a.Id);
                    }
                    continue;
                }

                var gate = ExitGateBlenderFor(a);
                var gateWorld = SitePoint(gate.x, gate.y);
                var wp = NextExitWaypoint(a, a.Go.transform.position);
                // 扉（クラブハウスまたはスタジアム正面）へ入る最後の数歩だけ、歩ける所の外へ出る
                bool toDoor = (!a.Squad || a.ExitToStadium) && (wp - gateWorld).sqrMagnitude < 0.01f * _unit * _unit;
                MoveMainActorToward(a, wp, exitStep, dt, !toDoor && InWalkArea(PosToBlender(a.Go.transform.position), 0.6f));
                Vector3 toGate = gateWorld - a.Go.transform.position; toGate.y = 0f;
                float maxExit = a.MaxStateSeconds > 0f ? a.MaxStateSeconds : MainExitMaxLimitSeconds;
                if (toGate.magnitude <= 1.5f * _unit)
                {
                    BeginMainActorExitDoor(a);
                }
                else if (a.StateTimer >= maxExit)
                {
                    string baseReason = string.IsNullOrEmpty(a.ExitReason) ? "帰る" : a.ExitReason;
                    RecordCrowdEvent("despawn", a.Id, a.Name, a.Squad, baseReason + "(時間切れ)", a.Go.transform.position,
                        toGate.magnitude * invUnit, a.StateTimer, maxExit);
                    _mainRemoveIds.Add(a.Id);
                }
            }

            for (int i = 0; i < _mainRemoveIds.Count; i++)
            {
                string id = _mainRemoveIds[i];
                MainActor a;
                if (!_mainActors.TryGetValue(id, out a)) continue;
                ReleaseOwnFace(a);
                if (a.Go != null)
                {
                    _recentDespawns[id] = new DespawnRecord { Pos = a.Go.transform.position, Time = nowUnscaled };
                    Destroy(a.Go);
                }
                _mainActors.Remove(id);
                _mainActorList.Remove(a);
                if (_mainHeldId == id) _mainHeldId = null;
            }

            if (people != null && people.Count > 0) _mainInitialized = true;
            BakeNextOwnFace();

            // 見た目の重なり解消（止まっている人・吹き出し・向き合い中の人は絶対に押さない）
            ResolveMainOverlaps(2);

            // 実際の移動距離から速度・歩きの足振り・向き（止まっているときはカメラのほう）を更新
            Vector3 toCam = _cam != null ? -_cam.transform.forward : -_back;
            toCam.y = 0f;
            bool hasCamDir = toCam.sqrMagnitude > 1e-6f;
            Quaternion faceCam = hasCamDir ? Quaternion.LookRotation(toCam.normalized, Vector3.up) : Quaternion.identity;

            for (int i = 0; i < _mainActorList.Count; i++)
            {
                var a = _mainActorList[i];
                if (a.Go == null) continue;
                var tr = a.Go.transform;
                Vector3 delta = tr.position - a.LastPos; delta.y = 0f;
                float moved = delta.magnitude;
                a.Velocity = dt > 1e-5f ? delta / dt : Vector3.zero;
                bool doorAnim = a.State == ActorState.EnteringDoor || a.State == ActorState.ExitingDoor;
                bool moving = dt > 1e-5f && a.Id != _mainHeldId && (moved > 0.002f * _unit || doorAnim);
                if (moving && a.Rig != null)
                    a.Phase += Mathf.PI * 2f * Mathf.Max(moved, doorAnim ? baseSpeed * dt : 0f) / (Stride * _unit * CharScale);
                else if (!moving && hasCamDir && dt > 0f && a.State == ActorState.Active)
                    tr.rotation = Quaternion.RotateTowards(tr.rotation, faceCam, 240f * dt);
                PoseRig(a.Rig, tr, ref a.Amp, a.Phase, moving, dt);

                // 進みたいのに進めていない時間を監視（目標から 0.4 超・非 Stationary・速度 0.3/s 未満が 2 秒続いたら 1.5 秒すり抜け）
                if (a.State == ActorState.Active && !a.Stationary && dt > 1e-5f)
                {
                    Vector3 rem = a.TargetPos - tr.position; rem.y = 0f;
                    float remDist = rem.magnitude;
                    if (remDist > MainStuckMinTargetDist * _unit && a.GhostTimer <= 0f)
                    {
                        float speedNow = moved / dt;
                        if (speedNow < MainStuckMinSpeed * _unit)
                        {
                            a.StuckTimer += dt;
                            if (a.StuckTimer >= MainStuckTriggerSeconds)
                            {
                                float stuckSec = a.StuckTimer;
                                a.StuckTimer = 0f;
                                a.GhostTimer = MainGhostDurationSeconds;
                                a.YieldTimer = 0f;
                                a.SideOffset = 0f;
                                RecordCrowdEvent("stuck", a.Id, a.Name, a.Squad, "詰まり脱出", tr.position, remDist * invUnit, stuckSec);
                            }
                        }
                        else
                        {
                            a.StuckTimer = Mathf.Max(0f, a.StuckTimer - dt * 2f);
                        }
                    }
                    else
                    {
                        a.StuckTimer = 0f;
                    }
                }
                else
                {
                    a.StuckTimer = 0f;
                }

                a.LastPos = tr.position;
            }
        }

        void ResolveMainOverlaps(int iterations)
        {
            int count = _mainActorList.Count;
            if (count < 2) return;
            float minDist = CharRadius * 2f;
            float minDistSq = minDist * minDist;
            for (int iter = 0; iter < iterations; iter++)
            {
                bool any = false;
                for (int i = 0; i < count; i++)
                {
                    var ai = _mainActorList[i];
                    if (ai.Go == null || !ai.Visible || ai.State != ActorState.Active || ai.GhostTimer > 0f) continue;
                    var ti = ai.Go.transform;
                    for (int j = i + 1; j < count; j++)
                    {
                        var aj = _mainActorList[j];
                        if (aj.Go == null || !aj.Visible || aj.State != ActorState.Active || aj.GhostTimer > 0f) continue;
                        // 止まっている人・固定の人同士は動かさない
                        if (ai.Stationary && aj.Stationary) continue;
                        var tj = aj.Go.transform;
                        Vector3 diff = ti.position - tj.position; diff.y = 0f;
                        float dSq = diff.sqrMagnitude;
                        if (dSq >= minDistSq) continue;
                        any = true;
                        float d = Mathf.Sqrt(dSq);
                        Vector3 dir = d > 1e-4f
                            ? diff / d
                            : new Vector3(Mathf.Cos(i * 1.7f + j), 0f, Mathf.Sin(i * 1.7f + j));
                        float overlap = minDist - d;
                        // 止まっている人（吹き出し・向き合い中含む）は絶対に押さず、歩いている側だけがよける
                        float pushI = ai.Stationary ? 0f : aj.Stationary ? 1f : 0.5f;
                        float pushJ = 1f - pushI;
                        if (pushI > 0f) ti.position = ClampToWalkArea(ti.position + dir * (overlap * pushI));
                        if (pushJ > 0f) tj.position = ClampToWalkArea(tj.position - dir * (overlap * pushJ));
                    }
                }
                if (!any) break;
            }
        }

        bool IsActorInteractive(MainActor a)
        {
            return a != null && a.Visible && a.Go != null
                && a.State != ActorState.Exiting
                && a.State != ActorState.ExitingDoor
                && a.State != ActorState.WarpOut;
        }

        bool TryProjectWorldToMain(Vector3 worldPos, out Vector2 pt, out float depth)
        {
            pt = default;
            depth = 0f;
            if (_cam == null || !_mainMode) return false;
            Vector3 vp = _cam.WorldToViewportPoint(worldPos);
            depth = vp.z;
            if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return false;
            pt = new Vector2(vp.x * 1920f, (1f - vp.y) * 1080f);
            return true;
        }

        internal bool TryProjectMainHead(string id, out Vector2 pt)
        {
            pt = default;
            MainActor a;
            if (string.IsNullOrEmpty(id) || !_mainCastVisible || !_mainActors.TryGetValue(id, out a)) return false;
            if (!IsActorInteractive(a) || a.Alpha < 0.35f) return false;
            Vector3 world = a.Go.transform.position + Vector3.up * (_unit * CharScale * MainHeadHeightRatio);
            return TryProjectWorldToMain(world, out pt, out _);
        }

        internal bool TryProjectMainFocus(string id, out Vector2 pt)
        {
            pt = default;
            MainActor a;
            if (string.IsNullOrEmpty(id) || !_mainCastVisible || !_mainActors.TryGetValue(id, out a)) return false;
            if (!IsActorInteractive(a) || a.Alpha < 0.35f) return false;
            Vector3 world = a.Go.transform.position + Vector3.up * (_unit * CharScale * MainFocusHeightRatio);
            return TryProjectWorldToMain(world, out pt, out _);
        }

        internal string HitMainActor(Vector2 mouse1920, out bool isSquad)
        {
            isSquad = false;
            if (_cam == null || !_mainMode || !_mainCastVisible) return null;
            string bestId = null;
            bool bestSquad = false;
            float bestDepth = float.PositiveInfinity;
            float headH = _unit * CharScale * MainHeadHeightRatio;
            for (int i = 0; i < _mainActorList.Count; i++)
            {
                var a = _mainActorList[i];
                if (!IsActorInteractive(a) || a.Alpha <= 0.01f) continue;
                Vector3 feetW = a.Go.transform.position;
                Vector3 headW = feetW + Vector3.up * headH;
                Vector3 vpFeet = _cam.WorldToViewportPoint(feetW);
                Vector3 vpHead = _cam.WorldToViewportPoint(headW);
                if (vpFeet.z <= 0f || vpHead.z <= 0f) continue;
                Vector2 feetPt = new Vector2(vpFeet.x * 1920f, (1f - vpFeet.y) * 1080f);
                Vector2 headPt = new Vector2(vpHead.x * 1920f, (1f - vpHead.y) * 1080f);
                float pixH = Mathf.Max(24f, feetPt.y - headPt.y);
                float pixW = Mathf.Max(28f, pixH * 0.65f);
                var rect = new Rect(feetPt.x - pixW * 0.5f, headPt.y, pixW, pixH);
                if (!rect.Contains(mouse1920)) continue;
                if (vpFeet.z < bestDepth)
                {
                    bestDepth = vpFeet.z;
                    bestId = a.Id;
                    bestSquad = a.Squad;
                }
            }
            isSquad = bestSquad;
            return bestId;
        }

        internal void SetMainActorHeld(string id)
        {
            _mainHeldId = id;
        }

        void LateUpdate()
        {
            if ((_count < 0 && !_mainMode) || _cam == null) return;
            // 髪と顔は OnEnable で後から子が付くので、最初の数フレームはレイヤーを付け直す
            if (_count >= 0 && _layerFrames > 0)
            {
                _layerFrames--;
                foreach (var w in _walkers) if (w.Go != null) SetLayer(w.Go);
                if (_newModel) ShowOldModel(false);
                if (_layerFrames == 0) CountTriangles();
            }
            // メイン画面が描かれている間だけ 3D を描く（試合・会議室・バックグラウンドではカメラを止め影設定も戻す）
            bool shouldRender = !_appPaused && (_count > 0 || _site != null) && Time.frameCount - _lastDrawFrame <= 2;
            if (shouldRender)
            {
                if (_mainMode && _mainRenderSuspended) ResumeMain3DRender();
                UpdateTimeOfDayTransition();
                EnsureTexture();
                _cam.Render();
            }
            else if (_mainMode)
            {
                SuspendMain3DRender();
            }
        }

        void CountTriangles()
        {
            _tris = 0;
            foreach (var w in _walkers)
            {
                if (w.Go == null) continue;
                foreach (var r in w.Go.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled) continue;
                    Mesh m = null;
                    if (r is SkinnedMeshRenderer s) m = s.sharedMesh;
                    else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                    if (m == null) continue;
                    for (int i = 0; i < m.subMeshCount; i++) _tris += (long)m.GetIndexCount(i) / 3;
                }
            }
        }


        void ResetStats()
        {
            _frames.Clear();
            _frameSum = 0f;
            _logTimer = 0f;
        }

        void StatsLines(out string metrics, out string settings)
        {
            metrics = "";
            settings = "";
            int n = _frames.Count;
            if (n == 0) return;
            var list = new List<float>(_frames);
            list.Sort();
            float avg = _frameSum / n;
            float p99 = list[Mathf.Min(n - 1, (int)(n * 0.99f))];
            float worst = list[n - 1];
            metrics = string.Format("3D x{0}  {1:F1} fps  (1% low {2:F1} / worst {3:F0} ms)  tris {4:F0}k  {5}x{6}",
                _count, 1f / avg, 1f / p99, worst * 1000f, (_tris + _siteTris + _decoTris) / 1000f,
                _rt != null ? _rt.width : 0, _rt != null ? _rt.height : 0);
            if (_site != null)
            {
                string clubName = CurrentClubName();
                settings = "敷地Lv" + _siteLv + " 距離" + SiteDistance.ToString("F0") + " 角度" + SiteTilt.ToString("F0")
                    + " キャラ×" + CharScale.ToString("0.#") + (_newModel ? " 新" : " 旧") + " " + StyleNames[_renderStyle]
                    + (string.IsNullOrEmpty(clubName) ? "" : " " + clubName)
                    + " site x" + SiteExpand.ToString("0.#") + " deco " + DecoCount;
            }
        }

        string StatsLine()
        {
            StatsLines(out string metrics, out string settings);
            if (string.IsNullOrEmpty(metrics)) return "";
            return string.IsNullOrEmpty(settings) ? metrics : metrics + "\n" + settings;
        }

        void DrawStatsRow(Rect rect, string text, float k)
        {
            if (string.IsNullOrEmpty(text)) return;
            int maxSize = Mathf.Max(1, Mathf.RoundToInt(30f * k));
            int minSize = Mathf.Max(1, Mathf.RoundToInt(20f * k));
            _statsContent.text = text;
            int size = maxSize;
            _style.fontSize = size;
            float w = _style.CalcSize(_statsContent).x;
            if (w > rect.width && size > minSize)
            {
                size = Mathf.Clamp(Mathf.FloorToInt(size * (rect.width / w)), minSize, maxSize);
                _style.fontSize = size;
                while (size > minSize && _style.CalcSize(_statsContent).x > rect.width)
                {
                    size--;
                    _style.fontSize = size;
                }
            }
            GUI.Label(rect, _statsContent, _style);
        }

        void WriteLog(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                var path = Path.Combine(Application.persistentDataPath, "load3d_log.txt");
                File.AppendAllText(path, System.DateTime.Now.ToString("MM/dd HH:mm:ss") + " " + text
                    + "  [" + SystemInfo.deviceModel + " / " + SystemInfo.graphicsDeviceName + "]\n");
            }
            catch (System.Exception e) { Debug.LogWarning("[Load3D] log: " + e.Message); }
        }

        /// <summary>メイン画面の背景と歩くキャラの後（GUI.matrix はメイン画面の 1920×1080）。</summary>
        void DrawWorld()
        {
            if (_count < 0 && !_mainMode) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            _lastDrawFrame = Time.frameCount;

            if (_mainMode && _mainRenderSuspended && !_appPaused && _site != null && _cam != null)
            {
                ResumeMain3DRender();
                EnsureTexture();
                _cam.Render();
            }

            if ((_count > 0 || _site != null) && _rt != null)
                GUI.DrawTexture(new Rect(0f, 0f, 1920f, 1080f), _rt, ScaleMode.StretchToFill, true);

            // メイン画面モードのときは負荷テスト用の FPS 表示バーを出さない（出入りの記録表示がオンなら左上に出す）
            if (_mainMode)
            {
                if (_showCrowdLog && Debug.isDebugBuild) DrawCrowdLogOverlay();
                return;
            }
            if (!Debug.isDebugBuild) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 30,
                    fontStyle = FontStyle.Bold,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    alignment = TextAnchor.MiddleLeft,
                };
                _style.normal.textColor = Color.white;
            }
            StatsLines(out string line1, out string line2);
            _line = string.IsNullOrEmpty(line2) ? line1 : line1 + "\n" + line2;
            // 画面の座標で、下の中央（左下・右下のボタンの間）に出す。メイン画面の座標は端末によって上下が切れるため
            // 2 行のときも下端（Screen.height - 94 * k）を保って上へ伸ばす
            var keep = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            float k = Screen.height / 1080f;
            bool twoLines = !string.IsNullOrEmpty(line2);
            float boxH = (twoLines ? 100f : 56f) * k;
            float bottom = Screen.height - 94f * k;
            var box = new Rect(Screen.width * 0.17f, bottom - boxH, Screen.width * 0.62f, boxH);
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = prev;
            float padX = 14f * k;
            float padY = 6f * k;
            float innerW = box.width - padX * 2f;
            if (twoLines)
            {
                float rowH = (boxH - padY * 2f) * 0.5f;
                DrawStatsRow(new Rect(box.x + padX, box.y + padY, innerW, rowH), line1, k);
                DrawStatsRow(new Rect(box.x + padX, box.y + padY + rowH, innerW, rowH), line2, k);
            }
            else
            {
                DrawStatsRow(new Rect(box.x + padX, box.y + padY, innerW, boxH - padY * 2f), line1, k);
            }
            GUI.matrix = keep;
        }

        /// <summary>開発ビルド専用：3D キャラの直近 6 件の出入りを左上（情報カードの下）に小さく表示する。</summary>
        void DrawCrowdLogOverlay()
        {
            if (_crowdLogStyle == null)
            {
                _crowdLogStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Normal,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    alignment = TextAnchor.MiddleLeft,
                };
                _crowdLogStyle.normal.textColor = Color.white;
            }

            var keep = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            float k = Screen.height / 1080f;
            float x = 24f * k;
            float y = 184f * k;
            float w = Mathf.Min(680f * k, Screen.width * 0.48f);
            float rowH = 24f * k;
            float pad = 8f * k;
            int rows = Mathf.Max(1, _crowdOverlayLines.Count);
            float h = pad * 2f + rowH * (rows + 1);
            var box = new Rect(x, y, w, h);

            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = prev;

            _crowdLogStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(17f * k));
            GUI.Label(new Rect(x + pad, y + pad, w - pad * 2f, rowH), "3D出入り記録（直近6件 / crowd3d_log.txt）", _crowdLogStyle);
            if (_crowdOverlayLines.Count == 0)
            {
                GUI.Label(new Rect(x + pad, y + pad + rowH, w - pad * 2f, rowH), "（記録なし）", _crowdLogStyle);
            }
            else
            {
                for (int i = 0; i < _crowdOverlayLines.Count; i++)
                    GUI.Label(new Rect(x + pad, y + pad + rowH * (i + 1), w - pad * 2f, rowH), _crowdOverlayLines[i], _crowdLogStyle);
            }
            GUI.matrix = keep;
        }

        // ---- 開発ビルド専用：10 分間の負荷・電池測定 ----

        bool ToggleBench10Min()
        {
            if (!Debug.isDebugBuild) return false;
            if (_benchRunning)
            {
                _benchRunning = false;
                _benchFrameTimes.Clear();
                return false;
            }
            _benchRunning = true;
            _benchElapsed = 0f;
            _benchExcluded = 0f;
            _benchFrameSum = 0f;
            _benchFrameTimes.Clear();
            _benchStartBattery = SystemInfo.batteryLevel;
            _benchStartBatteryStatus = SystemInfo.batteryStatus;
            _benchSawCharging = _benchStartBatteryStatus == BatteryStatus.Charging || _benchStartBatteryStatus == BatteryStatus.Full;
            _benchHasPauseUtc = false;
            _benchSkipNextFrame = true;
            _benchResultText = null;
            return true;
        }

        void TickBench10Min()
        {
            if (!_benchRunning) return;
            float dt = Time.unscaledDeltaTime;
            var status = SystemInfo.batteryStatus;
            if (status == BatteryStatus.Charging || status == BatteryStatus.Full) _benchSawCharging = true;

            if (_benchSkipNextFrame)
            {
                _benchSkipNextFrame = false;
                return;
            }

            bool onMain3D = _mainMode && !_appPaused && !_mainRenderSuspended && (Time.frameCount - _lastDrawFrame <= 2);
            if (!onMain3D || dt > 1f || dt <= 0f)
            {
                if (dt > 0f && dt < 60f) _benchExcluded += dt;
                return;
            }

            _benchFrameTimes.Add(dt);
            _benchFrameSum += dt;
            _benchElapsed += dt;
            if (_benchElapsed >= Bench10MinDuration)
                FinishBench10Min();
        }

        static string FormatMinutesSeconds(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }

        static string FormatBatteryPercent(float level)
        {
            return level < 0f ? "不明" : Mathf.RoundToInt(level * 100f) + "%";
        }

        static string FormatBatteryStatus(BatteryStatus status, bool sawCharging)
        {
            switch (status)
            {
                case BatteryStatus.Charging: return "充電中";
                case BatteryStatus.Full: return "満充電（充電接続）";
                case BatteryStatus.Discharging: return sawCharging ? "放電中（途中で充電あり）" : "放電中";
                case BatteryStatus.NotCharging: return sawCharging ? "非充電（途中で充電あり）" : "非充電";
                default: return sawCharging ? "不明（途中で充電あり）" : "不明";
            }
        }

        void FinishBench10Min()
        {
            _benchRunning = false;
            int n = _benchFrameTimes.Count;
            float avgFps = 0f, p99Fps = 0f, worstMs = 0f;
            if (n > 0 && _benchFrameSum > 0f)
            {
                _benchFrameTimes.Sort();
                float avg = _benchFrameSum / n;
                float p99 = _benchFrameTimes[Mathf.Min(n - 1, (int)(n * 0.99f))];
                float worst = _benchFrameTimes[n - 1];
                avgFps = avg > 0f ? 1f / avg : 0f;
                p99Fps = p99 > 0f ? 1f / p99 : 0f;
                worstMs = worst * 1000f;
            }
            float endBattery = SystemInfo.batteryLevel;
            var endStatus = SystemInfo.batteryStatus;
            string batStart = FormatBatteryPercent(_benchStartBattery);
            string batEnd = FormatBatteryPercent(endBattery);
            string batDiff = (_benchStartBattery >= 0f && endBattery >= 0f)
                ? " (" + (Mathf.RoundToInt((endBattery - _benchStartBattery) * 100f)).ToString("+0;-0;0") + "%)"
                : "";
            string batState = FormatBatteryStatus(endStatus, _benchSawCharging);
            string excludedStr = FormatMinutesSeconds(_benchExcluded);
            string device = SystemInfo.deviceModel;

            _benchResultText =
                "平均 FPS：" + avgFps.ToString("F1") + " fps\n"
                + "1% low：" + p99Fps.ToString("F1") + " fps\n"
                + "最遅フレーム：" + worstMs.ToString("F0") + " ms（" + n + " フレーム）\n"
                + "電池の残り：" + batStart + " → " + batEnd + batDiff + "\n"
                + "電池の状態：" + batState + "\n"
                + "除いた時間：" + excludedStr + "\n"
                + "端末：" + device;

            string logLine = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                + " duration=" + FormatMinutesSeconds(_benchElapsed)
                + " excluded=" + excludedStr
                + " avg=" + avgFps.ToString("F1") + "fps"
                + " 1%low=" + p99Fps.ToString("F1") + "fps"
                + " worst=" + worstMs.ToString("F0") + "ms"
                + " frames=" + n
                + " battery=" + batStart + "->" + batEnd + batDiff
                + " status=" + batState
                + " dist=" + _mainDistance.ToString("F0")
                + " angle=" + _mainAngle.ToString("F0")
                + " device=" + device + " / " + SystemInfo.graphicsDeviceName;
            Debug.Log("[Bench10Min] " + logLine);
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "load10min_log.txt");
                File.AppendAllText(path, logLine + "\n");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Bench10Min] log file: " + e.Message);
            }
            _benchFrameTimes.Clear();
        }

        void DrawDebugOverlay()
        {
            if (!Debug.isDebugBuild) return;
            if (!_benchRunning && string.IsNullOrEmpty(_benchResultText)) return;

            var keepMatrix = GUI.matrix;
            var keepColor = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            float k = Screen.height / 1080f;

            if (_benchRunning)
            {
                if (_benchStatusStyle == null)
                {
                    var jpFont = JapaneseFont.Resolve();
                    _benchStatusStyle = new GUIStyle(GUI.skin.label)
                    {
                        font = jpFont,
                        fontSize = 18,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleLeft,
                        wordWrap = false,
                        normal = { textColor = new Color(1f, 0.94f, 0.45f, 1f) }
                    };
                }
                float remain = Mathf.Max(0f, Bench10MinDuration - _benchElapsed);
                bool paused = !(_mainMode && !_appPaused && !_mainRenderSuspended && Time.frameCount - _lastDrawFrame <= 2);
                string label = (paused ? "測定中(一時停止) 残り " : "測定中 残り ") + FormatMinutesSeconds(remain);
                _benchStatusStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(18f * k));
                float w = (paused ? 290f : 220f) * k;
                float h = 30f * k;
                var box = new Rect(250f * k, 142f * k, w, h);
                GUI.color = new Color(0f, 0f, 0f, 0.68f);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(box.x + 10f * k, box.y, box.width - 20f * k, box.height), label, _benchStatusStyle);
            }

            if (!string.IsNullOrEmpty(_benchResultText))
            {
                if (_benchResultTitleStyle == null)
                {
                    var jpFont = JapaneseFont.Resolve();
                    _benchResultTitleStyle = new GUIStyle(GUI.skin.label)
                    {
                        font = jpFont,
                        fontSize = 28,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = Color.white }
                    };
                }
                if (_benchResultBodyStyle == null)
                {
                    var jpFont = JapaneseFont.Resolve();
                    _benchResultBodyStyle = new GUIStyle(GUI.skin.label)
                    {
                        font = jpFont,
                        fontSize = 22,
                        fontStyle = FontStyle.Normal,
                        alignment = TextAnchor.UpperLeft,
                        wordWrap = true,
                        normal = { textColor = Color.white }
                    };
                }
                _benchResultTitleStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(28f * k));
                _benchResultBodyStyle.fontSize = Mathf.Max(13, Mathf.RoundToInt(22f * k));

                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

                float pw = Mathf.Min(780f * k, Screen.width * 0.86f);
                float ph = 420f * k;
                var panel = new Rect((Screen.width - pw) * 0.5f, (Screen.height - ph) * 0.5f, pw, ph);
                GUI.color = new Color(0.08f, 0.12f, 0.15f, 0.96f);
                GUI.DrawTexture(panel, Texture2D.whiteTexture);
                GUI.color = Color.white;

                float pad = 24f * k;
                GUI.Label(new Rect(panel.x + pad, panel.y + 18f * k, panel.width - pad * 2f, 42f * k), "10分 負荷測定の結果", _benchResultTitleStyle);
                GUI.Label(new Rect(panel.x + pad, panel.y + 72f * k, panel.width - pad * 2f, panel.height - 130f * k), _benchResultText, _benchResultBodyStyle);
                GUI.Label(new Rect(panel.x + pad, panel.yMax - 48f * k, panel.width - pad * 2f, 34f * k), "タップして閉じる（load10min_log.txt に保存済み）", _benchResultTitleStyle);

                var ev = Event.current;
                if (ev != null)
                {
                    if (ev.type == EventType.MouseDown && ev.button == 0)
                        ev.Use();
                    else if (ev.type == EventType.MouseUp && ev.button == 0)
                    {
                        _benchResultText = null;
                        ev.Use();
                    }
                }
            }

            GUI.color = keepColor;
            GUI.matrix = keepMatrix;
        }
    }
}
