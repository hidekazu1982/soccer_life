using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>
    /// 劇（ADV）用キャラの顔パーツを AdvFaceParts.csv に従って 1024×1024 の RenderTexture に合成する。
    /// 顔の板（face_base → 目 → 口 → しるし）と、眉の板（brow_*＋brow_dy）の 2 枚を保持し、
    /// 表情・まばたき・口パクが変わったときだけ描き直す。
    /// </summary>
    public sealed class AdvFaceComposer : IDisposable
    {
        public const int CanvasSize = 1024;
        const int BrowTopLimit = 385; // 眉の板の上のふち。これより上へ上げると、太い眉の上が切れる
        const string PartsCsvPath = "Adv/AdvFaceParts";
        const string FaceTexPrefix = "Adv/Face/";
        const string FaceShaderName = "SoccerLife/AdvFace";

        /// <summary>目の重ね方：目の絵 → 黒目（色を掛ける）→ 上に足す絵。使わないものは空。</summary>
        public struct EyeParts
        {
            public string Eyes;
            public string Iris;
            public Color IrisTint;
            public string Over;
            /// <summary>目と黒目を、画面の右半分だけ描く（ウインク）。Over は全部描く。</summary>
            public bool RightHalf;

            public bool Same(EyeParts other)
            {
                return Eyes == other.Eyes && Iris == other.Iris && Over == other.Over && RightHalf == other.RightHalf && IrisTint == other.IrisTint;
            }
        }

        /// <summary>その人のふつうの目。</summary>
        public static EyeParts OwnEyes(AdvFace face)
        {
            return new EyeParts { Eyes = "eyes_" + face.Eye, Iris = "iris_" + face.Eye, IrisTint = AdvLook.IrisTintFor(face.EyeColor) };
        }

        struct PartRect
        {
            public string Kind;
            public string Id;
            public int X;
            public int Y;
            public int W;
            public int H;
        }

        readonly Dictionary<string, PartRect> _parts = new Dictionary<string, PartRect>();
        readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        RenderTexture _faceRt;
        RenderTexture _browRt;
        Material _compositeMat;

        EyeParts _lastEyes;
        string _lastMouth;
        string _lastMark;
        float _lastBlush = -1f;
        string _lastBrow;
        int _lastBrowDy = int.MinValue;
        bool _disposed;

        public RenderTexture FaceTexture => _faceRt;
        public RenderTexture BrowTexture => _browRt;

        /// <param name="withBoards">動く顔の板（FaceTexture・BrowTexture）を持つか。BakeFace だけに使うなら false。</param>
        public AdvFaceComposer(bool withBoards = true)
        {
            LoadPartsCsv();
            if (withBoards)
            {
                _faceRt = CreateCanvas("AdvFace_RT");
                _browRt = CreateCanvas("AdvBrow_RT");
            }
            var shader = Shader.Find(FaceShaderName);
            if (shader != null)
                _compositeMat = new Material(shader) { name = "AdvFaceCompositeMat" };
            else
                Debug.LogError("[Adv] Shader not found: " + FaceShaderName);
        }

        static RenderTexture CreateCanvas(string name)
        {
            var rt = new RenderTexture(CanvasSize, CanvasSize, 0, RenderTextureFormat.ARGB32)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                autoGenerateMips = false,
            };
            rt.Create();
            return rt;
        }

        void LoadPartsCsv()
        {
            var asset = Resources.Load<TextAsset>(PartsCsvPath);
            if (asset == null)
            {
                Debug.LogError("[Adv] Resources/" + PartsCsvPath + ".csv がありません");
                return;
            }
            var lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var cols = line.Split(',');
                if (cols.Length < 6) continue;
                var part = new PartRect
                {
                    Kind = cols[0].Trim(),
                    Id = cols[1].Trim(),
                    X = ParseInt(cols[2]),
                    Y = ParseInt(cols[3]),
                    W = ParseInt(cols[4]),
                    H = ParseInt(cols[5]),
                };
                _parts[part.Id] = part;
            }
        }

        static int ParseInt(string s)
        {
            int v;
            return int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        Texture2D LoadPartTexture(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_textures.TryGetValue(id, out var tex)) return tex;
            tex = Resources.Load<Texture2D>(FaceTexPrefix + id);
            if (tex == null) Debug.LogWarning("[Adv] Resources/" + FaceTexPrefix + id + " がありません");
            _textures[id] = tex;
            return tex;
        }

        /// <summary>顔の板（face_base → 目 → 黒目 → 口 → しるし）を合成する。前回と同じなら何もしない。</summary>
        public void ComposeFace(EyeParts eyes, string mouthId, string markId, float blush)
        {
            if (_disposed || _faceRt == null) return;
            mouthId = mouthId ?? "";
            markId = markId ?? "";
            if (_lastMouth != null && _lastEyes.Same(eyes) && _lastMouth == mouthId && _lastMark == markId && Mathf.Abs(_lastBlush - blush) < 0.01f)
                return;

            _lastEyes = eyes;
            _lastMouth = mouthId;
            _lastMark = markId;
            _lastBlush = blush;

            var prev = RenderTexture.active;
            RenderTexture.active = _faceRt;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, CanvasSize, CanvasSize, 0f);
            GL.Clear(false, true, new Color(0f, 0f, 0f, 0f));

            DrawPart("face_base", 0);
            DrawEyes(eyes);
            if (mouthId.Length > 0) DrawPart(mouthId, 0);
            if (markId.Length > 0) DrawPart(markId, 0);
            // blush が 1 より大きい表情で mark に blush が含まれていない場合は mark_blush を重ねる
            if (blush > 1.05f && markId != "mark_blush")
                DrawPart("mark_blush", 0);

            GL.PopMatrix();
            RenderTexture.active = prev;
        }

        /// <summary>眉の板（brow_* を brow_dy だけ上下にずらして配置）を合成する。前回と同じなら何もしない。</summary>
        public void ComposeBrow(string browId, int browDy)
        {
            if (_disposed || _browRt == null) return;
            browId = browId ?? "";
            if (_lastBrow == browId && _lastBrowDy == browDy) return;

            _lastBrow = browId;
            _lastBrowDy = browDy;

            var prev = RenderTexture.active;
            RenderTexture.active = _browRt;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, CanvasSize, CanvasSize, 0f);
            GL.Clear(false, true, new Color(0f, 0f, 0f, 0f));

            if (browDy < 0 && _parts.TryGetValue(browId, out var part))
                browDy = Mathf.Max(browDy, Mathf.Min(0, BrowTopLimit - part.Y));
            if (browId.Length > 0) DrawPart(browId, browDy);

            GL.PopMatrix();
            RenderTexture.active = prev;
        }

        /// <summary>
        /// ふつうの表情の顔を、肌の色の上に重ねた 1 枚の絵にする（メイン画面を歩く小さいキャラ用）。size は 1024 を 2 で割っていった大きさ。
        /// 呼んだ側で Destroy する。部品の絵が無いときは null。
        /// </summary>
        public Texture2D BakeFace(AdvFace face, Color skin, Color hair, int size)
        {
            if (_disposed || _compositeMat == null) return null;
            var eyes = OwnEyes(face);
            string brow = "brow_" + face.Brow, mouth = "mouth_" + face.Mouth;
            if (LoadPartTexture(eyes.Eyes) == null || LoadPartTexture(eyes.Iris) == null || LoadPartTexture(brow) == null || LoadPartTexture(mouth) == null) return null;

            var prev = RenderTexture.active;
            var canvas = RenderTexture.GetTemporary(CanvasSize, CanvasSize, 0, RenderTextureFormat.ARGB32);
            RenderTexture.active = canvas;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, CanvasSize, CanvasSize, 0f);
            GL.Clear(false, true, new Color(skin.r, skin.g, skin.b, 1f));
            DrawEyes(eyes);
            // 眉の絵は灰色（127.5）が基準。髪の色 × 0.65 になるように掛ける（SoccerLife/AdvBrow と同じ）
            DrawTintedPart(brow, 0, new Color(hair.r * 0.65f * 2f, hair.g * 0.65f * 2f, hair.b * 0.65f * 2f, 1f));
            DrawPart(mouth, 0);
            GL.PopMatrix();

            // 半分ずつ縮める。一度に縮めると、まつ毛や口の細い線がとぎれる
            canvas.filterMode = FilterMode.Bilinear;
            while (canvas.width > size)
            {
                var half = RenderTexture.GetTemporary(canvas.width / 2, canvas.height / 2, 0, RenderTextureFormat.ARGB32);
                half.filterMode = FilterMode.Bilinear;
                Graphics.Blit(canvas, half);
                RenderTexture.ReleaseTemporary(canvas);
                canvas = half;
            }

            // RenderTexture はアプリを裏に回すと消えることがあるので、Texture2D に写す
            RenderTexture.active = canvas;
            var baked = new Texture2D(canvas.width, canvas.height, TextureFormat.RGBA32, true)
            {
                name = "adv_face_baked", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
            };
            baked.ReadPixels(new Rect(0f, 0f, canvas.width, canvas.height), 0, 0, false);
            baked.Apply(true, true); // CPU 側のコピーは捨てる
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(canvas);
            return baked;
        }

        void DrawEyes(EyeParts eyes)
        {
            float fromX = eyes.RightHalf ? CanvasSize * 0.5f : 0f;
            DrawPart(eyes.Eyes, 0, fromX);
            DrawTintedPart(eyes.Iris, 0, eyes.IrisTint, fromX);
            DrawPart(eyes.Over, 0);
        }

        /// <summary>色を掛けて描く。材質は使い回すので、描いたら必ず白に戻す。</summary>
        void DrawTintedPart(string id, int dy, Color tint, float fromX = 0f)
        {
            if (_compositeMat != null) _compositeMat.SetColor("_Color", tint);
            DrawPart(id, dy, fromX);
            if (_compositeMat != null) _compositeMat.SetColor("_Color", Color.white);
        }

        /// <summary>部品を決まった場所に描く。fromX より左の部分は描かない。</summary>
        void DrawPart(string id, int dy, float fromX = 0f)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!_parts.TryGetValue(id, out var part)) return;
            var tex = LoadPartTexture(id);
            if (tex == null) return;
            float cut = Mathf.Clamp(fromX - part.X, 0f, part.W);
            if (cut >= part.W) return;
            var rect = new Rect(part.X + cut, part.Y + dy, part.W - cut, part.H);
            var source = new Rect(cut / part.W, 0f, 1f - cut / part.W, 1f);
            if (_compositeMat != null)
                Graphics.DrawTexture(rect, tex, source, 0, 0, 0, 0, _compositeMat);
            else
                Graphics.DrawTexture(rect, tex, source, 0, 0, 0, 0);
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
            if (_faceRt != null)
            {
                if (RenderTexture.active == _faceRt) RenderTexture.active = null;
                _faceRt.Release();
                DestroySafe(_faceRt);
                _faceRt = null;
            }
            if (_browRt != null)
            {
                if (RenderTexture.active == _browRt) RenderTexture.active = null;
                _browRt.Release();
                DestroySafe(_browRt);
                _browRt = null;
            }
            if (_compositeMat != null)
            {
                DestroySafe(_compositeMat);
                _compositeMat = null;
            }
            _textures.Clear();
            _parts.Clear();
        }
    }
}
