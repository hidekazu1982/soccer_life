using System.Collections.Generic;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>
    /// キャラの詳細に出す、動く全身の姿（T-095）。呼吸・まばたき・口・手を振るなどは劇の AdvCharacter.Tick をそのまま使う。
    /// 写真（AdvPortraitStudio）とは別の体を 1 人分だけ持ち、人が替わったら髪型・服・色を付け替える。
    /// カメラの位置は写真と同じにし、写す範囲だけを左右と上下に広げるので、体の大きさ・足元・中心は写真と変わらない。
    /// 毎秒 30 回まで、画面に出ている間だけ描く。0.5 秒使われなければ描くのを止め、20 秒で片づける。
    /// </summary>
    public sealed class AdvLiveStand : MonoBehaviour, ILiveStand
    {
        const int Layer = AdvStage.AdvLayer;
        const string ShaderName = "Hidden/SoccerLife/AdvUnmix";
        const float FrameSeconds = 1f / 30f;
        const float FrameSlack = 0.002f;        // 60fps のとき、1 コマの長さの小さなゆれで 1 回とばさないための余裕
        const float IdleStopSeconds = 0.5f;
        const float IdleCloseSeconds = 20f;
        const float LightScanSeconds = 1f;

        // 写真の枠の外に足す余白（1＝背の高さ）。上げた手・跳ねたときの耳・肩を落としたときの足が切れないようにする
        const float SideMargin = 0.25f;
        const float TopMargin = 0.16f;
        const float BottomMargin = 0.04f;
        const float UsualHeight = 1.75f;        // 絵の縦の長さ。これより背の高い髪や耳の人のときだけ作り直す
        const float StandWidth = AdvPortraitStudio.StandHeight * AvatarLibrary.SheetWidth / AvatarLibrary.SheetHeight;

        const float ActionWaitMin = 8f;
        const float ActionWaitMax = 12f;
        const string Wave = "手を振る";
        const string Nod = "うなずく";
        const string Jump = "跳ねる";
        const string Droop = "肩を落とす";
        static readonly string[] TapGestures = { Wave, Nod, Jump };
        static readonly string TalkText = new string('あ', 25); // 1 文字 0.06 秒なので、口が約 1.5 秒動く

        // 写真屋（z 400）と離し、おたがいのカメラに入らない所に置く
        static readonly Vector3 Place = new Vector3(1000f, 0f, 440f);

        GameObject _root;
        Camera _cam;
        Light _light;
        AdvCharacter _character;
        RenderTexture _raw;
        RenderTexture _clean;
        Material _unmix;

        string _id;
        bool _staff;
        StaffLook _look;
        bool _ready;            // false なら、今の人は用意できなかった（写真を使ってもらう）
        bool _low;
        bool _greet;
        int _pixelHeight;
        float _tall;            // 今の人の写真の枠の高さ

        float _lastUse = -100f;
        float _pending;         // 前に動かしてからの時間
        float _wait;            // 次に描くまでの時間
        float _actionWait;
        int _tapIndex;
        float _lightScanAt;
        Light[] _lights;
        readonly List<Light> _dimmed = new List<Light>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("AdvLiveStand");
            DontDestroyOnLoad(go);
            AvatarPhotos.Live = go.AddComponent<AdvLiveStand>();
        }

        void OnDestroy()
        {
            Close();
            if (ReferenceEquals(AvatarPhotos.Live, this)) AvatarPhotos.Live = null;
        }

        public Texture Show(string id, StaffLook look, bool staff, bool low, int pixelHeight)
        {
            float now = Time.unscaledTime;
            bool opened = now - _lastUse > IdleStopSeconds;
            _lastUse = now;
            _low = low;
            if (!IsCurrent(id, look, staff, pixelHeight))
            {
                _id = id;
                _staff = staff;
                _look = look;
                _pixelHeight = pixelHeight;
                _ready = Change();
                if (!_ready) return null;
                Greet();
                Render();
            }
            else if (_ready && (opened || _greet))
            {
                Greet();
            }

            return _ready ? _clean : null;
        }

        public Rect Area(Rect area)
        {
            if (_clean == null) return area;
            float perUnit = area.height / AdvPortraitStudio.StandHeight; // 画面の長さ ÷ 背の高さ
            float width = _clean.width / PixelsPerUnit * perUnit;
            float height = _clean.height / PixelsPerUnit * perUnit;
            return new Rect(area.center.x - width * 0.5f, area.yMax + BottomMargin * perUnit - height, width, height);
        }

        public void Restart()
        {
            _greet = true;
        }

        public void Talk()
        {
            if (!_ready || _character == null) return;
            _character.Say(TalkText);
            WaitForNextAction();
        }

        public void Tap()
        {
            if (!_ready || _character == null || _character.IsGesturePlaying) return;
            Play(TapGestures[_tapIndex]);
            _tapIndex = (_tapIndex + 1) % TapGestures.Length;
        }

        float PixelsPerUnit { get { return _pixelHeight / AdvPortraitStudio.StandHeight; } }

        bool IsCurrent(string id, StaffLook look, bool staff, int pixelHeight)
        {
            if (_root == null || _id != id || _staff != staff || _pixelHeight != pixelHeight) return false;
            if (_look.Name != look.Name || _look.Male != look.Male || _look.EmblemIndex != look.EmblemIndex) return false;
            return !staff || (_look.Suit == look.Suit && _look.Hair.r == look.Hair.r && _look.Hair.g == look.Hair.g && _look.Hair.b == look.Hair.b);
        }

        /// <summary>選んだときの 1 回だけの動き。</summary>
        void Greet()
        {
            _greet = false;
            _tapIndex = 0;
            Play(_low ? Droop : Wave);
            Talk();
        }

        void Play(string gesture)
        {
            _character.PlayGesture(gesture);
            WaitForNextAction();
        }

        void WaitForNextAction()
        {
            _actionWait = Random.Range(ActionWaitMin, ActionWaitMax);
        }

        /// <summary>今の人の姿に付け替える。服と色の決め方は写真と同じコード。</summary>
        bool Change()
        {
            if (_root == null && !Open()) return false;
            if (_character == null || _character.Root == null) return false;
            AdvPortraitStudio.DressPlayer(_character, _look.Name, _look.Male, _look.EmblemIndex, false);
            if (_staff && !AdvPortraitStudio.DressAsStaff(_character, _look)) return false;
            _character.SetYaw(0f);
            _character.PoseForPhoto(false);
            _tall = AdvPortraitStudio.StandTallOf(_character, _root.transform.position.y);
            _pending = 0f;
            _wait = FrameSeconds;
            return Fit();
        }

        /// <summary>絵の大きさとカメラの写す範囲を、今の人に合わせる。</summary>
        bool Fit()
        {
            float perUnit = PixelsPerUnit;
            int width = Mathf.RoundToInt((StandWidth + SideMargin * 2f) * perUnit);
            int height = Mathf.CeilToInt(Mathf.Max(UsualHeight, _tall + TopMargin + BottomMargin) * perUnit);
            if (_raw == null || _raw.width != width || _raw.height < height)
            {
                ReleaseTextures();
                _raw = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
                {
                    name = "AdvLiveStand_Raw", antiAliasing = 4, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                };
                _clean = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    name = "AdvLiveStand_Clean", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                };
                if (!_raw.Create() || !_clean.Create())
                {
                    ReleaseTextures();
                    return false;
                }
                _cam.targetTexture = _raw;
            }

            // カメラの位置は写真（AdvPortraitStudio.Shoot）と同じ。遠近の付き方が変わらないよう、近づけたり離したりはしない
            float distance = _tall * 0.5f / Mathf.Tan(AdvPortraitStudio.Fov * 0.5f * Mathf.Deg2Rad);
            float centerY = -AdvPortraitStudio.FootMargin + _tall * 0.5f;
            _cam.transform.localPosition = new Vector3(0f, centerY, distance);
            float toNear = _cam.nearClipPlane / distance;
            float side = _raw.width / perUnit * 0.5f * toNear;
            float bottom = -AdvPortraitStudio.FootMargin - BottomMargin;
            float top = bottom + _raw.height / perUnit;
            _cam.projectionMatrix = Matrix4x4.Frustum(-side, side, (bottom - centerY) * toNear, (top - centerY) * toNear, _cam.nearClipPlane, _cam.farClipPlane);
            return true;
        }

        bool Open()
        {
            // 使えないときも置き場だけは作る（_root が無いと毎コマここへ来てしまう。片づけるまで試し直さない）
            _root = new GameObject("AdvLiveStandRoot");
            DontDestroyOnLoad(_root);
            _root.transform.position = Place;
            var shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("[Adv] Shader " + ShaderName + " が使えないので、キャラの詳細は写真を出します");
                return false;
            }

            _unmix = new Material(shader) { name = "adv_live_unmix", hideFlags = HideFlags.HideAndDontSave };
            _cam = AdvPortraitStudio.CreateCamera(_root.transform, "AdvLiveStandCamera");
            _light = AdvPortraitStudio.CreateLight(_root.transform, "AdvLiveStandLight");
            _character = new AdvCharacter(Layer, _root.transform, AdvLook.HairStyleFor(_look.Name, _look.Male));
            _character.SetVisible(false);
            _lights = null;
            return true;
        }

        // OnGUI は 1 コマに何度も呼ばれるので、動かすのと描くのはここで 1 コマに 1 回だけにする
        void LateUpdate()
        {
            if (_root == null) return;
            float idle = Time.unscaledTime - _lastUse;
            if (idle > IdleCloseSeconds)
            {
                Close();
                return;
            }

            if (!_ready || idle > IdleStopSeconds) return;
            float dt = Time.unscaledDeltaTime;
            _pending += dt;
            _wait -= dt;
            if (_wait > FrameSlack) return;
            _wait = Mathf.Max(0f, _wait + FrameSeconds);

            _actionWait -= _pending;
            if (_actionWait <= 0f && !_character.IsGesturePlaying)
            {
                // 調子の悪い人・けが中の人は、何もしないまま待つ
                if (_low) WaitForNextAction();
                else Play(Random.value < 0.5f ? Nod : Wave);
            }

            _character.Tick(_pending);
            _pending = 0f;
            Render();
        }

        void Render()
        {
            // ほかの舞台（劇・試合）が作られるとき、カメラと光からこのレイヤーを外すので、描くたびに付け直す
            _cam.cullingMask = 1 << Layer;
            _light.cullingMask = 1 << Layer;
            DimOtherLights();
            var active = RenderTexture.active;
            try
            {
                _light.enabled = true;
                _character.SetVisible(true);
                _cam.Render();
                Graphics.Blit(_raw, _clean, _unmix);
            }
            finally
            {
                _character.SetVisible(false);
                _light.enabled = false;
                for (int i = 0; i < _dimmed.Count; i++)
                    if (_dimmed[i] != null) _dimmed[i].enabled = true;
                _dimmed.Clear();
                RenderTexture.active = active;
            }
        }

        /// <summary>試合や劇の光が当たらないように、描く間だけ消す。光を探すのは重いので、開いたときと 1 秒に 1 回だけにして覚えておく。</summary>
        void DimOtherLights()
        {
            _dimmed.Clear();
            float now = Time.unscaledTime;
            if (_lights == null || now >= _lightScanAt)
            {
                _lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                _lightScanAt = now + LightScanSeconds;
            }

            for (int i = 0; i < _lights.Length; i++)
            {
                var other = _lights[i];
                if (other == null || other == _light || !other.enabled || (other.cullingMask & (1 << Layer)) == 0) continue;
                other.enabled = false;
                _dimmed.Add(other);
            }
        }

        void ReleaseTextures()
        {
            if (_cam != null) _cam.targetTexture = null;
            Release(ref _raw);
            Release(ref _clean);
        }

        static void Release(ref RenderTexture texture)
        {
            if (texture == null) return;
            if (RenderTexture.active == texture) RenderTexture.active = null;
            texture.Release();
            Destroy(texture);
            texture = null;
        }

        void Close()
        {
            _ready = false;
            _id = null;
            ReleaseTextures();
            if (_character != null) _character.Dispose();
            _character = null;
            if (_unmix != null) Destroy(_unmix);
            _unmix = null;
            if (_root != null) Destroy(_root);
            _root = null;
            _cam = null;
            _light = null;
            _lights = null;
        }
    }
}
