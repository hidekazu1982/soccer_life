using System;
using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>
    /// 劇（ADV）用の専用ステージ（レイヤー 29・専用カメラ・専用光・1024×1024 透明背景 RenderTexture）。
    /// メイン画面の 3D（レイヤー 30）のカメラ・光・影設定には一切影響せず、使っていないときは何も作らない。
    /// </summary>
    public sealed class AdvStage : IDisposable
    {
        public const int AdvLayer = 29;
        public const int RenderSize = 1024;
        // 85mm レンズ相当（垂直センサー 36mm → 2*atan(36/(2*85)) = 23.91°）
        const float CameraFov = 23.91f;

        // 胸から上の寄り／全身のカメラ設定（Blender 試作 adv.py の少し右から見下ろす向き）
        static readonly Vector3 CameraDirOffset = new Vector3(-0.12f, 0.05f, 1.0f).normalized;
        const float BustTargetY = 0.68f;
        const float BustDistance = 2.15f;
        const float FullTargetY = 0.54f;
        const float FullDistance = 3.05f;

        // Blender 試作の太陽（X 50°・Z -55°）を Unity 座標へ変換した光線進行方向
        static readonly Vector3 SunTravelDir = new Vector3(-0.627f, -0.643f, -0.439f).normalized;

        GameObject _stageRoot;
        Camera _cam;
        Light _light;
        RenderTexture _rt;
        AdvCharacter _character;
        bool _fullBody;
        bool _disposed;

        public bool IsOpen => !_disposed && _stageRoot != null;
        public bool FullBody => _fullBody;
        public RenderTexture Texture => _rt;
        public AdvCharacter Character => _character;

        public AdvStage(int clubEmblemIndex)
        {
            _stageRoot = new GameObject("AdvStageRoot");
            if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(_stageRoot);
            // メイン画面の 3D（原点付近）と重ならない十分離れた座標に置く
            _stageRoot.transform.position = new Vector3(1000f, 0f, 0f);

            var cgo = new GameObject("AdvCamera");
            cgo.transform.SetParent(_stageRoot.transform, false);
            _cam = cgo.AddComponent<Camera>();
            _cam.enabled = false;
            _cam.orthographic = false;
            _cam.fieldOfView = CameraFov;
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 20f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.cullingMask = 1 << AdvLayer;
            _cam.allowHDR = false;
            _cam.allowMSAA = true;

            // ほかのカメラには劇専用レイヤーを映させない
            foreach (var c in Camera.allCameras)
                if (c != _cam) c.cullingMask &= ~(1 << AdvLayer);

            var lgo = new GameObject("AdvLight");
            lgo.transform.SetParent(_stageRoot.transform, false);
            _light = lgo.AddComponent<Light>();
            _light.type = LightType.Directional;
            _light.shadows = LightShadows.None;
            _light.cullingMask = 1 << AdvLayer;
            _light.intensity = 1.0f;
            _light.color = Color.white;
            lgo.transform.rotation = Quaternion.LookRotation(SunTravelDir, Vector3.up);

            // ほかのライト（シーン既定の Directional Light 等）が劇専用レイヤーに当たらないようにする
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l != _light) l.cullingMask &= ~(1 << AdvLayer);

            _rt = new RenderTexture(RenderSize, RenderSize, 24, RenderTextureFormat.ARGB32)
            {
                name = "AdvStage_RT",
                antiAliasing = 2,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.aspect = 1f;

            _character = new AdvCharacter(AdvLayer, _stageRoot.transform);
            _character.ApplyClubColor(clubEmblemIndex);
            UpdateCameraPose();
        }

        public void SetFullBody(bool fullBody)
        {
            _fullBody = fullBody;
            UpdateCameraPose();
        }

        void UpdateCameraPose()
        {
            if (_cam == null || _stageRoot == null) return;
            float tgtY = _fullBody ? FullTargetY : BustTargetY;
            float dist = _fullBody ? FullDistance : BustDistance;
            Vector3 target = _stageRoot.transform.position + Vector3.up * tgtY;
            _cam.transform.position = target + CameraDirOffset * dist;
            _cam.transform.LookAt(target, Vector3.up);
        }

        public void TickAndRender(float dt)
        {
            if (_disposed || _character == null || _cam == null || _rt == null) return;
            _character.Tick(dt);
            _cam.Render();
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
            if (_character != null) { _character.Dispose(); _character = null; }
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null)
            {
                if (RenderTexture.active == _rt) RenderTexture.active = null;
                _rt.Release();
                DestroySafe(_rt);
                _rt = null;
            }
            if (_stageRoot != null)
            {
                DestroySafe(_stageRoot);
                _stageRoot = null;
            }
            _cam = null;
            _light = null;
        }
    }
}
