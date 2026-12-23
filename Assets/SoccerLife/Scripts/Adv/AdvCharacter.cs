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

        const string ModelPath = "Adv/adv_w05";
        const string BodyTexPath = "Adv/adv_body";
        const string HairTexPath = "Adv/adv_hair_w05";
        const string ExpressionsCsvPath = "Adv/AdvExpressions";

        const float BlinkMinInterval = 2.5f;
        const float BlinkMaxInterval = 5.0f;
        const float BlinkDuration = 0.12f;
        const float CharRevealInterval = 0.06f;
        const float MouthStepInterval = 0.08f;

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
        readonly AdvFaceComposer _composer;

        GameObject _root;
        GameObject _model;
        Transform[] _bones;
        Quaternion[] _restRot;
        Vector3 _baseModelPos;

        Material _bodyMat;
        Material _hairMat;
        Material _faceMat;
        Material _browMat;

        int _expIndex;
        Color _hairColor = HairPresetColors[0];
        float _animTime;
        float _blinkWait;
        float _blinkLeft;
        bool _blinking;

        // 口パクとテキスト送り
        string _sayText = "";
        int _sayShownChars;
        float _sayCharTimer;
        float _sayMouthTimer;
        int _sayMouthStep;
        int _sayMouthPrev = -1;
        bool _saying;
        float _talkBounceAmp;
        float _talkBouncePhase;
        bool _disposed;

        public GameObject Root => _root;
        public int ExpressionCount => _expressions.Count;
        public int ExpressionIndex => _expIndex;
        public ExpressionDef CurrentExpression => _expressions.Count > 0 ? _expressions[_expIndex] : null;
        public bool IsTalking => _saying;
        public string VisibleSpeech => string.IsNullOrEmpty(_sayText) ? "" : _sayText.Substring(0, Mathf.Clamp(_sayShownChars, 0, _sayText.Length));
        public bool HasSpeech => !string.IsNullOrEmpty(_sayText);

        public AdvCharacter(int layer, Transform parent = null)
        {
            LoadExpressionsCsv();
            _composer = new AdvFaceComposer();

            _root = new GameObject("AdvCharacterRoot");
            if (parent != null) _root.transform.SetParent(parent, false);

            var prefab = Resources.Load<GameObject>(ModelPath);
            if (prefab == null)
            {
                Debug.LogError("[Adv] Resources/" + ModelPath + " がありません");
                return;
            }

            _model = UnityEngine.Object.Instantiate(prefab, _root.transform, false);
            _model.name = "adv_w05";
            _model.transform.localPosition = Vector3.zero;
            _model.transform.localRotation = Quaternion.identity;
            _baseModelPos = _model.transform.localPosition;

            SetupMaterials();
            CacheBones();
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
            var hairTex = Resources.Load<Texture2D>(HairTexPath);
            if (bodyTex == null) Debug.LogError("[Adv] Resources/" + BodyTexPath + " がありません");
            if (hairTex == null) Debug.LogError("[Adv] Resources/" + HairTexPath + " がありません");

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
            }

            if (faceShader != null)
            {
                _faceMat = new Material(faceShader) { name = "adv_face_mat", renderQueue = 2010 };
                _faceMat.mainTexture = _composer.FaceTexture;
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
                if (r.name.StartsWith("adv_body") && _bodyMat != null) r.sharedMaterial = _bodyMat;
                else if (r.name.StartsWith("adv_hair") && _hairMat != null) r.sharedMaterial = _hairMat;
                else if (r.name.StartsWith("adv_face") && _faceMat != null) r.sharedMaterial = _faceMat;
                else if (r.name.StartsWith("adv_brow") && _browMat != null) r.sharedMaterial = _browMat;
            }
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
                _browMat.SetColor("_BrowColor", new Color(srgb.r * 0.65f, srgb.g * 0.65f, srgb.b * 0.65f, 1f));
            }
        }

        /// <summary>ユニフォームのキー色を遊んでいるクラブのカラー（emblemIndex: 1〜20）に塗り替える。</summary>
        public void ApplyClubColor(int emblemIndex)
        {
            if (_bodyMat == null) return;
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return;
            int idx = Mathf.Clamp(emblemIndex - 1, 0, clubs.Length - 1);
            var club = clubs[idx];
            _bodyMat.SetFloat("_KeyColorOn", 1f);
            _bodyMat.SetColor("_ShirtColor", RgbToColor(club.Color1st));
            _bodyMat.SetColor("_ShortsColor", RgbToColor(club.Color2nd));
            _bodyMat.SetColor("_SocksColor", RgbToColor(club.Color2nd));
            _bodyMat.SetColor("_CleatColor", CleatColor);
        }

        public void SetExpression(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (_expressionById.TryGetValue(id, out int idx))
                SetExpressionIndex(idx);
        }

        public void SetExpressionIndex(int index)
        {
            if (_expressions.Count == 0) return;
            _expIndex = ((index % _expressions.Count) + _expressions.Count) % _expressions.Count;
            _blinking = false;
            _blinkLeft = 0f;
            _blinkWait = UnityEngine.Random.Range(BlinkMinInterval, BlinkMaxInterval);
            RefreshFace();
        }

        /// <summary>台詞の文字送りと口パクを始める。</summary>
        public void Say(string text)
        {
            _sayText = text ?? "";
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
            _sayMouthStep = 1;
            _sayMouthPrev = 0;
            RefreshFace();
        }

        public void StopSay()
        {
            _saying = false;
            _sayText = "";
            _sayShownChars = 0;
            RefreshFace();
        }

        static bool IsPausePunctuation(char ch)
        {
            return ch == '、' || ch == '。' || ch == '！' || ch == '？' || ch == '…' || ch == '!' || ch == '?';
        }

        int PickNextMouthStep()
        {
            // 0 と 3 が連続しすぎないようランダムに選ぶ
            int next = UnityEngine.Random.Range(0, 4);
            if ((next == 0 && _sayMouthPrev == 0) || (next == 3 && _sayMouthPrev == 3))
                next = UnityEngine.Random.Range(1, 3);
            _sayMouthPrev = next;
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
                        _blinkWait = UnityEngine.Random.Range(BlinkMinInterval, BlinkMaxInterval);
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
                        faceDirty = true;
                    }
                }
            }
            else if (_blinking)
            {
                _blinking = false;
                faceDirty = true;
            }

            // 口パクと 1 文字ずつのテキスト送り
            if (_saying)
            {
                _sayCharTimer += dt;
                while (_sayCharTimer >= CharRevealInterval && _sayShownChars < _sayText.Length)
                {
                    _sayCharTimer -= CharRevealInterval;
                    _sayShownChars++;
                }

                if (_sayShownChars >= _sayText.Length)
                {
                    _saying = false;
                    faceDirty = true;
                }
                else
                {
                    char cur = _sayText[Mathf.Max(0, _sayShownChars - 1)];
                    if (IsPausePunctuation(cur))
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

            if (faceDirty) RefreshFace();
            ApplyPose(dt);
        }

        void RefreshFace()
        {
            var exp = CurrentExpression;
            if (exp == null || _composer == null) return;

            string eyesId = _blinking ? "eyes_closed" : ("eyes_" + exp.Eyes);
            string mouthId;
            if (_saying)
            {
                string talkKind = string.IsNullOrEmpty(exp.Talk) ? "normal" : exp.Talk;
                mouthId = "mouth_talk_" + talkKind + "_" + Mathf.Clamp(_sayMouthStep, 0, 3);
            }
            else
            {
                mouthId = "mouth_" + exp.Mouth;
            }
            string markId = string.IsNullOrEmpty(exp.Mark) ? "" : ("mark_" + exp.Mark);
            string browId = string.IsNullOrEmpty(exp.Brow) ? "" : ("brow_" + exp.Brow);

            _composer.ComposeFace(eyesId, mouthId, markId, exp.Blush);
            _composer.ComposeBrow(browId, exp.BrowDy);
        }

        static void Turn(Transform b, Vector3 worldAxis, float deg)
        {
            if (b == null) return;
            var p = b.parent;
            var localAxis = p != null ? Quaternion.Inverse(p.rotation) * worldAxis : worldAxis;
            b.localRotation = Quaternion.AngleAxis(deg, localAxis) * b.localRotation;
        }

        void ApplyPose(float dt)
        {
            if (_bones == null || _model == null) return;
            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i] != null) _bones[i].localRotation = _restRot[i];

            // 骨の添字：0=hips, 1=spine, 2=head, 3=upperarm.L, 4=forearm.L, 5=upperarm.R, 6=forearm.R
            var rootRot = _root.transform.rotation;
            Vector3 fwd = rootRot * Vector3.forward;
            Vector3 right = rootRot * Vector3.right;
            Vector3 up = rootRot * Vector3.up;

            // 呼吸（spine ±1°、約 2.6 秒周期）＋ 頭の小さなゆれ
            float breath = Mathf.Sin(_animTime * (Mathf.PI * 2f / 2.6f));
            float headSway = Mathf.Sin(_animTime * (Mathf.PI * 2f / 3.9f) + 0.7f);

            // 立ちポーズ（adv.py と同じ：spine -6° ひねり、腕を下ろし ±28°、前腕 -18°、頭 4° 傾け）
            Turn(_bones[1], up, 6f);
            Turn(_bones[1], right, breath * 1.0f);
            Turn(_bones[3], fwd, 28f + breath * 0.6f);
            Turn(_bones[5], fwd, -28f - breath * 0.6f);
            Turn(_bones[4], right, -18f);
            Turn(_bones[6], right, -18f);
            Turn(_bones[2], fwd, 4f + headSway * 1.1f);
            Turn(_bones[2], right, breath * 0.5f);

            // 話している間は体を少しはずませる（立ち絵のふわふわ相当）
            _talkBounceAmp = Mathf.MoveTowards(_talkBounceAmp, _saying ? 1f : 0f, dt * 6f);
            if (_talkBounceAmp > 0.001f)
            {
                _talkBouncePhase += dt * 11f;
                float lift = Mathf.Abs(Mathf.Sin(_talkBouncePhase)) * 0.014f * _talkBounceAmp;
                _model.transform.localPosition = _baseModelPos + Vector3.up * lift;
            }
            else
            {
                _talkBouncePhase = 0f;
                _model.transform.localPosition = _baseModelPos;
            }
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
            if (_bodyMat != null) { DestroySafe(_bodyMat); _bodyMat = null; }
            if (_hairMat != null) { DestroySafe(_hairMat); _hairMat = null; }
            if (_faceMat != null) { DestroySafe(_faceMat); _faceMat = null; }
            if (_browMat != null) { DestroySafe(_browMat); _browMat = null; }
            if (_composer != null) _composer.Dispose();
        }
    }
}
