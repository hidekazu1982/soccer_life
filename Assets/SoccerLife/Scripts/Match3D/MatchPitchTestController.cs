using SoccerClub.Core;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 開発ビルド専用：デバッグメニュー「試合（3D）→ ピッチを表示」から MatchPitchStage を画面いっぱいに出し、
    /// カメラ・ゴールの演出・観客の入り・選手の有無を切り替えて、見た目と重さ（fps）を確かめる。
    /// 上の列では、サッカーの動き（場面と、動き1つずつ）を再生する。
    /// </summary>
    public sealed class MatchPitchTestController : MonoBehaviour
    {
        static readonly float[] Fills = { 0.95f, 0.6f, 0.3f, 0f };
        const int SampleCount = 120;
        const float SceneHoldSeconds = 0.8f;

        MatchPitchStage _stage;
        int _fillIndex;
        int _clipIndex = -1;
        bool _attackLeftScene;
        string _activeSceneId;
        float _matchSceneTime;
        readonly float[] _frames = new float[SampleCount];
        int _frameCount;
        Font _font;
        GUIStyle _label;
        GUIStyle _button;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Debug.isDebugBuild || Application.isBatchMode) return;
            var go = new GameObject("MatchPitchTestController");
            DontDestroyOnLoad(go);
            go.AddComponent<MatchPitchTestController>();
        }

        void Awake()
        {
            Main3DHook.ToggleMatchPitch = Toggle;
            Main3DHook.IsMatchPitchOpen = () => _stage != null && _stage.IsOpen;
            Main3DHook.DrawMatchPitch = DrawGui;
        }

        void OnDestroy()
        {
            Close();
            Main3DHook.ToggleMatchPitch = null;
            Main3DHook.IsMatchPitchOpen = null;
            Main3DHook.DrawMatchPitch = null;
        }

        bool Toggle()
        {
            if (!Debug.isDebugBuild) return false;
            if (_stage != null)
            {
                Close();
                return false;
            }
            Main3DHook.CloseTheater?.Invoke();
            Main3DHook.CloseAdvPreview?.Invoke();
            int emblem = 1;
            var runner = FindAnyObjectByType<GameRunner>();
            if (runner != null && runner.Session != null && runner.Session.PlayerClub != null)
                emblem = runner.Session.PlayerClub.EmblemIndex;
            _fillIndex = 0;
            _clipIndex = -1;
            _attackLeftScene = false;
            _activeSceneId = null;
            _matchSceneTime = 0f;
            _frameCount = 0;
            _stage = new MatchPitchStage(emblem);
            _stage.TickAndRender(0f);
            return true;
        }

        void Close()
        {
            _activeSceneId = null;
            _matchSceneTime = 0f;
            if (_stage == null) return;
            _stage.Dispose();
            _stage = null;
        }

        void StartSelectedScene(int index)
        {
            if (_stage == null || !_stage.IsOpen) return;
            var scenes = _stage.MotionScenes;
            if (index < 0 || index >= scenes.Count) return;
            _frameCount = 0;
            _activeSceneId = scenes[index].Id;
            _matchSceneTime = 0f;
            if (_attackLeftScene)
            {
                _stage.ShowMatchScene(_activeSceneId, false);
                _stage.SeekMatchScene(0f);
            }
            else
            {
                _stage.PlayScene(index);
            }
        }

        void LateUpdate()
        {
            if (_stage == null || !_stage.IsOpen) return;
            float dt = Time.unscaledDeltaTime;
            _frames[_frameCount % SampleCount] = dt;
            _frameCount++;
            if (_attackLeftScene && !string.IsNullOrEmpty(_activeSceneId) && _stage.MotionPlaying)
            {
                _matchSceneTime += Mathf.Clamp(dt, 0f, 0.1f) * _stage.MotionSpeed;
                float end = _stage.SceneSeconds(_activeSceneId) + SceneHoldSeconds;
                if (_matchSceneTime >= end) _matchSceneTime = 0f;
                _stage.SeekMatchScene(_matchSceneTime);
            }
            _stage.TickAndRender(dt);
        }

        /// <summary>動きの列：場面のボタン（折り返し表示）、左へ攻める切替、動き1つずつ、ゆっくり、やめる。</summary>
        void DrawMotionBar()
        {
            if (_stage == null || !_stage.IsOpen) return;
            var scenes = _stage.MotionScenes;
            const float barX = 40f, barW = 1840f, padX = 14f, padY = 10f;
            const float rowH = 48f, rowGap = 8f, colGap = 8f;
            const int cols = 5;
            int sceneRows = scenes.Count > 0 ? (scenes.Count + cols - 1) / cols : 0;
            int totalRows = sceneRows + 1;
            float barH = padY * 2f + totalRows * rowH + Mathf.Max(0, totalRows - 1) * rowGap;
            var bar = new Rect(barX, 976f - 8f - barH, barW, barH);
            GUI.color = new Color(0.08f, 0.11f, 0.15f, 0.85f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.white;

            float innerW = barW - padX * 2f;
            float btnW = (innerW - colGap * (cols - 1)) / cols;
            float y = bar.y + padY;
            for (int r = 0; r < sceneRows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx >= scenes.Count) break;
                    float bx = bar.x + padX + c * (btnW + colGap);
                    if (GUI.Button(new Rect(bx, y, btnW, rowH), scenes[idx].Label, _button))
                        StartSelectedScene(idx);
                }
                y += rowH + rowGap;
            }

            float x = bar.x + padX;
            if (GUI.Button(new Rect(x, y, 280f, rowH), _attackLeftScene ? "左へ攻める：オン" : "左へ攻める：オフ", _button))
            {
                _attackLeftScene = !_attackLeftScene;
                if (!string.IsNullOrEmpty(_activeSceneId) && _stage.MotionPlaying)
                {
                    int idx = _stage.FindScene(_activeSceneId);
                    if (idx >= 0) StartSelectedScene(idx);
                }
            }
            x += 288f;
            var clips = _stage.MotionClips;
            string clip = _clipIndex >= 0 && _clipIndex < clips.Count ? clips[_clipIndex].Label : "1つずつ";
            if (clips.Count > 0 && GUI.Button(new Rect(x, y, 360f, rowH), "動き：" + clip, _button))
            {
                _activeSceneId = null;
                _matchSceneTime = 0f;
                _clipIndex = (_clipIndex + 1) % clips.Count;
                _frameCount = 0;
                _stage.PlayClip(_clipIndex);
            }
            x += 368f;
            bool slow = _stage.MotionSpeed < 0.99f;
            if (GUI.Button(new Rect(x, y, 210f, rowH), slow ? "速さ：ゆっくり" : "速さ：ふつう", _button))
                _stage.MotionSpeed = slow ? 1f : 0.4f;
            x += 218f;
            if (GUI.Button(new Rect(x, y, 180f, rowH), "動きを止める", _button))
            {
                _activeSceneId = null;
                _matchSceneTime = 0f;
                _stage.SetView(_stage.CurrentView);
            }
        }

        string FpsText()
        {
            int n = Mathf.Min(_frameCount, SampleCount);
            if (n < 10) return "計測中";
            float sum = 0f, worst = 0f;
            for (int i = 0; i < n; i++)
            {
                sum += _frames[i];
                worst = Mathf.Max(worst, _frames[i]);
            }
            return "平均 " + (n / sum).ToString("0.0") + "fps　最遅 " + (worst * 1000f).ToString("0") + "ms";
        }

        void EnsureStyles()
        {
            if (_button != null) return;
            _font = JapaneseFont.Resolve();
            _label = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };
            _button = new GUIStyle(GUI.skin.button)
            {
                font = _font,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
        }

        void DrawGui()
        {
            if (!Debug.isDebugBuild || _stage == null || !_stage.IsOpen) return;
            EnsureStyles();
            var prevMatrix = GUI.matrix;
            var prevColor = GUI.color;

            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _stage.Texture, ScaleMode.ScaleAndCrop, false);

            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - 1920f * scale) * 0.5f, (Screen.height - 1080f * scale) * 0.5f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));

            // 操作は下の1列だけ（ピッチが隠れないように）
            var bar = new Rect(40f, 976f, 1840f, 80f);
            GUI.color = new Color(0.08f, 0.11f, 0.15f, 0.85f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.white;
            float x = bar.x + 14f;
            const float y = 988f, h = 56f;

            if (GUI.Button(new Rect(x, y, 380f, h), "カメラ：" + MatchPitchStage.ViewNames[(int)_stage.CurrentView], _button))
            {
                _activeSceneId = null;
                _matchSceneTime = 0f;
                _stage.SetView((MatchPitchStage.View)(((int)_stage.CurrentView + 1) % MatchPitchStage.ViewNames.Length));
            }
            x += 392f;
            if (GUI.Button(new Rect(x, y, 220f, h), "ゴールの演出", _button))
            {
                _activeSceneId = null;
                _matchSceneTime = 0f;
                _stage.PlayGoal();
            }
            x += 232f;
            if (GUI.Button(new Rect(x, y, 240f, h), "観客の入り：" + Mathf.RoundToInt(Fills[_fillIndex] * 100f) + "%", _button))
            {
                _fillIndex = (_fillIndex + 1) % Fills.Length;
                _stage.SetFill(Fills[_fillIndex]);
            }
            x += 252f;
            if (GUI.Button(new Rect(x, y, 200f, h), _stage.CastVisible ? "選手：あり" : "選手：なし", _button))
                _stage.SetCastVisible(!_stage.CastVisible);
            x += 224f;
            GUI.Label(new Rect(x, y, 480f, h), FpsText(), _label);
            if (GUI.Button(new Rect(bar.xMax - 174f, y, 160f, h), "閉じる", _button)) Close();

            DrawMotionBar();
            GUI.color = prevColor;
            GUI.matrix = prevMatrix;
        }
    }
}
