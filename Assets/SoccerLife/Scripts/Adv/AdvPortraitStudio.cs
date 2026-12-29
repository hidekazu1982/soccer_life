using System.Collections.Generic;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>
    /// 劇・試合と同じ 3D のキャラを写真に撮り、2D の画面（顔の枠・立ち絵）に渡す。通常のビルドでも動く。
    /// 体は 1 人分だけ作り、髪型・髪の色・装飾・ユニフォームを付け替えて撮る。20 秒使われなかったら片づける。
    /// 劇・試合の舞台と同じレイヤーを使うが、離れた場所に置き、光は撮る間だけつける。
    /// </summary>
    public sealed class AdvPortraitStudio : MonoBehaviour, IPortraitStudio
    {
        const int Layer = AdvStage.AdvLayer;
        const float IdleCloseSeconds = 20f;
        // 動く姿（AdvLiveStand）も、同じカメラ・光・枠を使う
        internal const float Fov = 14f;
        internal const float FootMargin = 0.0165f;       // 足元の下の余白（1＝背の高さ）
        internal const float StandHeight = 1.175f;       // 立ち絵の枠の高さ
        const float BustBottom = 0.30f;
        const float BustTopMin = 1.10f;
        const float BustTopMax = 1.34f;         // ウサ耳の先は切れてよい
        const float BustYaw = 18f;
        const float TopMargin = 0.02f;
        static readonly Vector3 Place = new Vector3(1000f, 0f, 400f);
        static readonly Vector3 SunTravelDir = new Vector3(-0.627f, -0.643f, -0.439f).normalized; // 劇のキャラ確認（AdvStage）と同じ光

        GameObject _root;
        Camera _cam;
        Light _light;
        AdvCharacter _character;
        float _lastUse;
        readonly List<Light> _dimmed = new List<Light>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("AdvPortraitStudio");
            DontDestroyOnLoad(go);
            AvatarPhotos.Studio = go.AddComponent<AdvPortraitStudio>();
        }

        void OnDestroy()
        {
            Close();
            if (ReferenceEquals(AvatarPhotos.Studio, this)) AvatarPhotos.Studio = null;
        }

        void Update()
        {
            if (_root != null && Time.unscaledTime - _lastUse > IdleCloseSeconds) Close();
        }

        public Texture2D Stand(string displayName, bool male, int emblemIndex, int pixelHeight, bool mouthOpen, bool keepSize, bool eyesClosed = false, string expression = null)
        {
            if (!Dress(displayName, male, emblemIndex, false, mouthOpen, 0f, eyesClosed, expression)) return null;
            return ShootStand(pixelHeight, keepSize);
        }

        /// <summary>とがった髪やウサ耳で枠から出る人は、keepSize なら大きさを変えずに絵を上へ伸ばし、そうでなければ全体を小さくして枠に入れる。</summary>
        Texture2D ShootStand(int pixelHeight, bool keepSize)
        {
            int height = pixelHeight > 0 ? pixelHeight : AvatarLibrary.SheetHeight;
            int width = Mathf.RoundToInt(height * AvatarLibrary.SheetWidth / (float)AvatarLibrary.SheetHeight);
            float tall = StandTallOf(_character, _root.transform.position.y);
            if (keepSize) height = Mathf.RoundToInt(height * tall / StandHeight);
            return Shoot(-FootMargin, tall, width, height);
        }

        /// <summary>立ち絵の枠の高さ。とがった髪やウサ耳で枠から出る人は、その分だけ高くなる。</summary>
        internal static float StandTallOf(AdvCharacter character, float floorY)
        {
            return Mathf.Max(StandHeight, TopOf(character, floorY) + TopMargin + FootMargin);
        }

        public Texture2D Bust(string displayName, bool male, int emblemIndex, bool swapColors, int size)
        {
            if (!Dress(displayName, male, emblemIndex, swapColors, false, BustYaw)) return null;
            float top = Mathf.Clamp(Top() + TopMargin, BustTopMin, BustTopMax);
            return Shoot(BustBottom, top - BustBottom, size, size);
        }

        public Texture2D StaffStand(StaffLook look, int pixelHeight, bool mouthOpen, bool keepSize, bool eyesClosed = false, string expression = null)
        {
            if (!DressStaff(look, mouthOpen, 0f, eyesClosed, expression)) return null;
            return ShootStand(pixelHeight, keepSize);
        }

        public Texture2D StaffBust(StaffLook look, int size)
        {
            if (!DressStaff(look, false, BustYaw)) return null;
            float top = Mathf.Clamp(Top() + TopMargin, BustTopMin, BustTopMax);
            return Shoot(BustBottom, top - BustBottom, size, size);
        }

        /// <summary>スタッフの姿にする。選手の姿にしてから、髪の色と服を替え、装飾はメガネだけ残す。</summary>
        bool DressStaff(StaffLook look, bool mouthOpen, float yaw, bool eyesClosed = false, string expression = null)
        {
            return Dress(look.Name, look.Male, look.EmblemIndex, false, mouthOpen, yaw, eyesClosed, expression) && DressAsStaff(_character, look);
        }

        /// <summary>選手の姿（DressPlayer）になっている体を、スタッフの姿に替える。</summary>
        internal static bool DressAsStaff(AdvCharacter character, StaffLook look)
        {
            character.SetHairColor(look.Hair);
            if (!character.AccessoryId.StartsWith("glasses")) character.SetAccessory("");
            if (!look.Suit)
            {
                // 現場のスタッフはジャージ。素材が使えなければユニフォームのまま
                if (character.SetOutfit(AdvOutfit.Track)) character.SetOutfitColors(AdvLook.TrackColorsFor(look.EmblemIndex));
                return true;
            }

            if (!character.SetSuit(true)) return false; // 2D の絵を使ってもらう
            character.SetSuitColors(look.SuitColor, AdvCharacter.ClubFirstColor(look.EmblemIndex), look.ShoeColor);
            return true;
        }

        bool Dress(string displayName, bool male, int emblemIndex, bool swapColors, bool mouthOpen, float yaw, bool eyesClosed = false, string expression = null)
        {
            _lastUse = Time.unscaledTime;
            if (_root == null) Open(AdvLook.HairStyleFor(displayName, male));
            if (_character == null || _character.Root == null) return false;
            DressPlayer(_character, displayName, male, emblemIndex, swapColors);
            _character.SetYaw(yaw);
            return _character.PoseForPhoto(mouthOpen, eyesClosed, expression);
        }

        /// <summary>選手の姿にする。髪型・髪の色・顔・装飾は名前から、服の色はクラブから決まる。</summary>
        internal static void DressPlayer(AdvCharacter character, string displayName, bool male, int emblemIndex, bool swapColors)
        {
            character.SetHairStyle(AdvLook.HairStyleFor(displayName, male));
            character.SetHairColor(AdvLook.HairColorFor(displayName));
            character.SetFace(AdvLook.FaceFor(displayName, male));
            character.SetAccessory(AdvAccessory.PickFor(displayName, male));
            character.SetOutfit(AdvOutfit.Uniform);
            character.ApplyClubColor(emblemIndex, swapColors);
        }

        void Open(string style)
        {
            _root = new GameObject("AdvPortraitStudioRoot");
            DontDestroyOnLoad(_root);
            _root.transform.position = Place;
            _cam = CreateCamera(_root.transform, "AdvPortraitCamera");
            _light = CreateLight(_root.transform, "AdvPortraitLight");
            _character = new AdvCharacter(Layer, _root.transform, style);
            _character.SetVisible(false);
        }

        internal static Camera CreateCamera(Transform root, string objectName)
        {
            var cgo = new GameObject(objectName);
            cgo.transform.SetParent(root, false);
            var cam = cgo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = false;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowHDR = false;
            cam.allowMSAA = true;
            // キャラは +Z を向いて立つ。カメラは正面から見る
            cgo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return cam;
        }

        internal static Light CreateLight(Transform root, string objectName)
        {
            var lgo = new GameObject(objectName);
            lgo.transform.SetParent(root, false);
            var light = lgo.AddComponent<Light>();
            light.enabled = false;
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.intensity = 1f;
            light.color = Color.white;
            lgo.transform.rotation = Quaternion.LookRotation(SunTravelDir, Vector3.up);
            return light;
        }

        /// <summary>髪と装飾のいちばん高い所（足元から。1＝背の高さ）。</summary>
        float Top()
        {
            return TopOf(_character, _root.transform.position.y);
        }

        static float TopOf(AdvCharacter character, float floorY)
        {
            float top = 1f;
            foreach (var filter in character.Root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.gameObject.activeSelf || (!filter.name.StartsWith("adv_hair") && filter.name != "adv_accessory")) continue;
                // 隠している間は Renderer.bounds が古いことがあるので、形の箱の 8 つの角から求める
                var box = filter.sharedMesh.bounds;
                var toWorld = filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var side = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    top = Mathf.Max(top, toWorld.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, side)).y - floorY);
                }
            }

            return top;
        }

        Texture2D Shoot(float bottom, float worldHeight, int width, int height)
        {
            float distance = worldHeight * 0.5f / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            _cam.transform.localPosition = new Vector3(0f, bottom + worldHeight * 0.5f, distance);
            // ほかの舞台（劇・試合）が作られるとき、カメラと光からこのレイヤーを外すので、撮るたびに付け直す
            _cam.cullingMask = 1 << Layer;
            _light.cullingMask = 1 << Layer;

            // 試合の舞台の光が写らないように、撮る間だけ消す
            _dimmed.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == _light || !l.enabled || (l.cullingMask & (1 << Layer)) == 0) continue;
                l.enabled = false;
                _dimmed.Add(l);
            }

            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var flat = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 1);
            Texture2D photo = null;
            try
            {
                _light.enabled = true;
                _character.SetVisible(true);
                _cam.targetTexture = target;
                _cam.aspect = width / (float)height;
                _cam.Render();
                Graphics.Blit(target, flat);
                RenderTexture.active = flat;
                photo = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "adv_photo", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                };
                photo.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                CleanEdges(photo);
            }
            finally
            {
                _cam.targetTexture = null;
                _character.SetVisible(false);
                _light.enabled = false;
                foreach (var l in _dimmed) if (l != null) l.enabled = true;
                _dimmed.Clear();
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(flat);
            }

            return photo;
        }

        /// <summary>ふちの点は、透明な黒と混ざって暗くなっている。画面に重ねたときに黒い縁が出ないよう、元の色に戻す。</summary>
        static void CleanEdges(Texture2D photo)
        {
            var pixels = photo.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                int a = pixels[i].a;
                if (a == 0 || a == 255) continue;
                pixels[i].r = (byte)Mathf.Min(255, pixels[i].r * 255 / a);
                pixels[i].g = (byte)Mathf.Min(255, pixels[i].g * 255 / a);
                pixels[i].b = (byte)Mathf.Min(255, pixels[i].b * 255 / a);
            }

            photo.SetPixels32(pixels);
            photo.Apply(false, false);
        }

        void Close()
        {
            if (_character != null) _character.Dispose();
            _character = null;
            if (_root != null) Destroy(_root);
            _root = null;
            _cam = null;
            _light = null;
        }
    }
}
