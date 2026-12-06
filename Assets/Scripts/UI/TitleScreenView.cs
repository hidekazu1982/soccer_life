using System;
using UnityEngine;
using UnityEngine.Video;

namespace SoccerClub.UI
{
    /// <summary>
    /// タイトル画面（版 2.10。Figma の title_redesign / title_confirm_newgame）。
    /// ・起動するとメイン画面の前面に出し、タイトルロゴの動画（Resources/Title/title_logo）を 1 回だけ再生して、最後のフレームで止める。
    /// ・再生の途中で画面をタップすると最後のフレームまで飛ばす。止まったら「はじめから」「つづきから」を出す。
    /// ・つづきから（またはボタンの外のタップ）：タイトルを 0.7 秒でフェードアウトし、裏で動いているメイン画面へそのまま移る。
    /// ・はじめから：タイトルを消してクラブ選択へ移る。セーブはクラブを決めるまで消さない（版 2.10。確認はクラブ選択の最終確認で出す）。
    /// ・クラブ選択の「タイトルへ戻る」で、最後のフレームとボタンの状態のタイトルを 0.4 秒でもう一度出す（<see cref="Reopen"/>）。
    /// ・グリーンバックはシェーダー（Resources/Title/TitleChromaKey）で抜き、裏のメイン画面（キャラが歩く背景）を見せる。
    ///   止めた絵は抜いた PNG（title_logo_first_key / title_logo_last_key）。シェーダーが使えないときは前の緑の地に戻す。
    /// 座標は 1920×1080 の基準（GameRunner.UiFitMatrix）。描画は IMGUI、入力は Update で GameRunner から渡す。
    /// </summary>
    public sealed class TitleScreenView
    {
        public enum Choice
        {
            None,
            Continue,
            NewGame
        }

        enum Stage
        {
            Playing,
            Ready,
            Entering,
            Leaving,
            Closed
        }

        // Figma title_redesign の寸法。
        public static readonly Color Green = new Color(0.322f, 0.686f, 0.357f, 1f); // #52AF5B（動画の地の色）
        static readonly Rect LogoRect = new Rect(211f, 10f, 1498f, 842f);
        static readonly Rect NewGameRect = new Rect(412f, 874f, 520f, 124f);
        static readonly Rect ContinueRect = new Rect(988f, 874f, 520f, 124f);
        static readonly Rect SaveInfoRect = new Rect(988f, 1008f, 520f, 40f);

        static readonly Color Dark = new Color(0.29f, 0.18f, 0.078f, 1f);       // #4A2E14
        static readonly Color Brown = new Color(0.42f, 0.267f, 0.137f, 1f);     // #6B4423
        static readonly Color Cream = new Color(1f, 0.992f, 0.965f, 1f);        // #FFFDF6
        static readonly Color Yellow = new Color(0.961f, 0.773f, 0.259f, 1f);   // #F5C542
        static readonly Color Shadow = new Color(0.18f, 0.11f, 0.04f, 0.35f);
        static readonly Color DisabledFill = new Color(0.851f, 0.827f, 0.776f, 1f);
        static readonly Color DisabledText = new Color(0.557f, 0.529f, 0.478f, 1f);

        const float ButtonFadeSeconds = 0.35f;
        const float LeaveSeconds = 0.7f;
        const float EnterSeconds = 0.4f;
        // 起動直後は 1 フレームが数秒かかることがあるので、待ち時間は 1 フレーム 0.1 秒までで数える（版 2.10 修正）。
        const float PrepareTimeoutSeconds = 8f;
        const float MaxWaitStep = 0.1f;
        // 起動直後の重いフレームの間に動画だけ進んで終わってしまわないよう、
        // 1 フレーム 0.1 秒未満のフレームが続いてから再生を始め、動画の時計はゲームの時間（1 フレーム最大 0.33 秒）で進める。
        const int SmoothFramesBeforePlay = 5;

        Stage _stage = Stage.Closed;
        VideoPlayer _player;
        RenderTexture _movie;
        Texture2D _firstFrame;
        Texture2D _lastFrame;
        Texture2D _firstKeyed;
        Texture2D _lastKeyed;
        Material _keyMaterial;
        float _stageTime;
        float _waitTime;
        bool _videoFailed;
        bool _prepared;
        bool _started;
        int _smoothFrames;
        int _pressed = -1;
        bool _pressInReady;
        GUIStyle _label;
        GUIStyle _sub;
        Font _styleFont;

        /// <summary>タイトルがまだ画面にある（フェードアウト中も含む）。</summary>
        public bool Active => _stage != Stage.Closed;

        /// <summary>フェードアウト中。裏のメイン画面は描くが、入力はまだ受けない。</summary>
        public bool Leaving => _stage == Stage.Leaving;

        /// <summary>クラブ選択から戻るときのフェードイン中。裏の画面も描く。</summary>
        public bool Entering => _stage == Stage.Entering;

        /// <summary>クラブ選択から戻る：動画は流さず、最後のフレームとボタンの状態でフェードインする。</summary>
        public void Reopen()
        {
            ReleaseMovie();
            LoadStills();
            _stage = Stage.Entering;
            _stageTime = 0f;
            _pressed = -1;
            _pressInReady = false;
        }

        /// <summary>グリーンバックを抜いて描ける（シェーダーと抜いた絵がそろっている）。</summary>
        bool CanKey => _keyMaterial != null && _firstKeyed != null && _lastKeyed != null;

        void LoadStills()
        {
            _firstFrame = Resources.Load<Texture2D>("Title/title_logo_first");
            _lastFrame = Resources.Load<Texture2D>("Title/title_logo_last");
            _firstKeyed = Resources.Load<Texture2D>("Title/title_logo_first_key");
            _lastKeyed = Resources.Load<Texture2D>("Title/title_logo_last_key");
            if (_keyMaterial == null)
            {
                var shader = Resources.Load<Shader>("Title/TitleChromaKey");
                if (shader != null && shader.isSupported)
                    _keyMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                else
                    Debug.LogWarning("SoccerClub: タイトルのグリーンバックを抜くシェーダーが使えません。緑の地で出します。");
            }
        }

        public void Open(GameObject host)
        {
            LoadStills();
            _stage = Stage.Playing;
            _stageTime = 0f;
            _waitTime = 0f;
            _videoFailed = false;
            _prepared = false;
            _started = false;
            _smoothFrames = 0;

            var clip = Resources.Load<VideoClip>("Title/title_logo");
            if (clip == null || host == null)
            {
                Debug.LogWarning("SoccerClub: Title/title_logo の動画を読み込めませんでした。最後の絵で止めます。");
                FinishMovie();
                return;
            }

            try
            {
                _movie = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32);
                _movie.Create();
                _player = host.AddComponent<VideoPlayer>();
                _player.playOnAwake = false;
                _player.isLooping = false;
                _player.waitForFirstFrame = true;
                _player.skipOnDrop = true;
                _player.audioOutputMode = VideoAudioOutputMode.None;
                _player.timeUpdateMode = VideoTimeUpdateMode.GameTime;
                _player.source = VideoSource.VideoClip;
                _player.clip = clip;
                _player.renderMode = VideoRenderMode.RenderTexture;
                _player.targetTexture = _movie;
                _player.prepareCompleted += OnPrepared;
                _player.loopPointReached += OnMovieEnd;
                _player.errorReceived += OnMovieError;
                _player.Prepare();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("SoccerClub: タイトル動画を再生できませんでした。 " + exception.Message);
                FinishMovie();
            }
        }

        void OnPrepared(VideoPlayer player)
        {
            _prepared = true;
        }

        void OnMovieEnd(VideoPlayer player)
        {
            if (_stage == Stage.Playing) FinishMovie("end");
        }

        void OnMovieError(VideoPlayer player, string message)
        {
            Debug.LogWarning("SoccerClub: タイトル動画のエラー " + message);
            _videoFailed = true;
            if (_stage == Stage.Playing) FinishMovie();
        }

        /// <summary>動画を止めて最後のフレームの絵に替え、ボタンを出す。</summary>
        void FinishMovie(string reason = "")
        {
            ReleaseMovie();
            _stage = Stage.Ready;
            _stageTime = 0f;
            _pressed = -1;
            _pressInReady = false;
        }

        void ReleaseMovie()
        {
            if (_player != null)
            {
                _player.prepareCompleted -= OnPrepared;
                _player.loopPointReached -= OnMovieEnd;
                _player.errorReceived -= OnMovieError;
                _player.Stop();
                UnityEngine.Object.Destroy(_player);
                _player = null;
            }

            if (_movie != null)
            {
                _movie.Release();
                UnityEngine.Object.Destroy(_movie);
                _movie = null;
            }
        }

        /// <summary>
        /// 毎フレーム呼ぶ。point は 1920×1080 基準の座標。選ばれた操作を返す（呼んだ側が実行する）。
        /// canContinue：つづきから遊べるセーブがある。
        /// </summary>
        public Choice Tick(float deltaTime, Vector2 point, bool down, bool up, bool canContinue)
        {
            if (_stage == Stage.Closed) return Choice.None;
            _stageTime += deltaTime;

            switch (_stage)
            {
                case Stage.Playing:
                    // 準備に失敗したまま進まないときは、最後の絵で止める。
                    if (_player == null || _videoFailed) { FinishMovie("fail"); break; }
                    if (_prepared && !_started)
                    {
                        _smoothFrames = deltaTime < MaxWaitStep ? _smoothFrames + 1 : 0;
                        if (_smoothFrames >= SmoothFramesBeforePlay)
                        {
                            _started = true;
                            _player.Play();
                        }
                    }

                    if (!_player.isPlaying)
                    {
                        _waitTime += Mathf.Min(deltaTime, MaxWaitStep);
                        if (_waitTime > PrepareTimeoutSeconds)
                        {
                            Debug.LogWarning("SoccerClub: タイトル動画の再生が始まらないので、最後の絵で止めます。");
                            FinishMovie();
                            break;
                        }
                    }
                    // 途中のタップで最後のフレームへ飛ばす。
                    if (up) FinishMovie("tap");
                    break;

                case Stage.Ready:
                    if (_stageTime < ButtonFadeSeconds * 0.5f) break;
                    if (down)
                    {
                        _pressInReady = true;
                        _pressed = NewGameRect.Contains(point) ? 0 : ContinueRect.Contains(point) ? 1 : -1;
                    }
                    if (up && _pressInReady)
                    {
                        int hit = NewGameRect.Contains(point) ? 0 : ContinueRect.Contains(point) ? 1 : -1;
                        int pressed = _pressed;
                        _pressed = -1;
                        _pressInReady = false;
                        if (hit == 0 && pressed == 0)
                        {
                            return BeginLeave(Choice.NewGame);
                        }
                        else if (hit == 1 && pressed == 1)
                        {
                            if (canContinue) return BeginLeave(Choice.Continue);
                        }
                        else if (hit < 0 && pressed < 0 && canContinue)
                        {
                            // ボタンの外のタップは「つづきから」と同じ。
                            return BeginLeave(Choice.Continue);
                        }
                    }
                    break;

                case Stage.Entering:
                    if (_stageTime >= EnterSeconds)
                    {
                        _stage = Stage.Ready;
                        _stageTime = ButtonFadeSeconds;
                    }
                    break;

                case Stage.Leaving:
                    if (_stageTime >= LeaveSeconds) Close();
                    break;
            }

            if (!Input.GetMouseButton(0) && !up) _pressed = -1;
            return Choice.None;
        }

        Choice BeginLeave(Choice choice)
        {
            _stage = Stage.Leaving;
            _stageTime = 0f;
            _pressed = -1;
            return choice;
        }

        void Close()
        {
            ReleaseMovie();
            _stage = Stage.Closed;
            _firstFrame = null;
            _lastFrame = null;
            _firstKeyed = null;
            _lastKeyed = null;
            if (_keyMaterial != null)
            {
                UnityEngine.Object.Destroy(_keyMaterial);
                _keyMaterial = null;
            }
            Resources.UnloadUnusedAssets();
        }

        /// <summary>OnGUI で、UiFitMatrix にしてから呼ぶ。画面全体を緑で塗る（フェード中は薄くなる）。</summary>
        /// <param name="overMain">裏にメイン画面を描いた。true ならグリーンバックを抜いて見せる（抜けないときは緑の地）。</param>
        public void Draw(Font font, bool canContinue, string saveInfo, bool overMain)
        {
            if (_stage == Stage.Closed) return;
            EnsureStyles(font);
            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;

            float alpha = 1f;
            float zoom = 1f;
            if (_stage == Stage.Leaving)
            {
                float t = Mathf.Clamp01(_stageTime / LeaveSeconds);
                float ease = t * t * (3f - 2f * t);
                alpha = 1f - ease;
                zoom = 1f + 0.08f * ease;
            }
            else if (_stage == Stage.Entering)
            {
                float t = Mathf.Clamp01(_stageTime / EnterSeconds);
                alpha = t * t * (3f - 2f * t);
            }

            bool keyed = overMain && CanKey;
            GUI.matrix = Matrix4x4.identity;
            if (keyed)
            {
                // メイン画面の上：少しだけ暗くして、ロゴとボタンを浮かせる。
                GUI.color = new Color(0f, 0f, 0f, 0.18f * alpha);
            }
            else
            {
                // 画面いっぱいの地（16:9 以外で出る余白も同じ緑にする）。
                GUI.color = new Color(Green.r, Green.g, Green.b, alpha);
            }
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.matrix = previousMatrix;

            // ロゴ（動画 → 止まったら最後のフレームの絵）。
            var logo = ScaleAround(LogoRect, zoom);
            if (keyed)
                DrawKeyedLogo(logo, alpha);
            else
            {
                Texture logoTexture = LogoTexture();
                if (logoTexture != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(logo, logoTexture, ScaleMode.ScaleToFit, false);
                }
            }

            if (_stage != Stage.Playing)
            {
                float buttons = _stage == Stage.Leaving || _stage == Stage.Entering ? alpha : Mathf.Clamp01(_stageTime / ButtonFadeSeconds);
                DrawButton(NewGameRect, "はじめから", "NEW GAME", Cream, Dark, Brown, _pressed == 0 && _stage == Stage.Ready, buttons, 42);
                if (canContinue)
                {
                    DrawButton(ContinueRect, "つづきから", "CONTINUE", Yellow, Dark, Brown, _pressed == 1 && _stage == Stage.Ready, buttons, 42);
                    if (!string.IsNullOrEmpty(saveInfo))
                    {
                        // メイン画面の上でも読めるよう、暗い帯を敷く。
                        Round(new Rect(SaveInfoRect.x + 40f, SaveInfoRect.y + 2f, SaveInfoRect.width - 80f, SaveInfoRect.height - 4f),
                            new Color(0.18f, 0.11f, 0.04f, 0.55f), 18f, buttons);
                        GUI.color = new Color(1f, 1f, 1f, buttons);
                        _sub.normal.textColor = new Color(0.98f, 1f, 0.96f, 1f);
                        _sub.fontSize = 24;
                        GUI.Label(SaveInfoRect, saveInfo, _sub);
                    }
                }
                else
                {
                    DrawButton(ContinueRect, "つづきから", "CONTINUE", DisabledFill, DisabledText, DisabledText, false, buttons, 42, true);
                }
            }

            GUI.color = previousColor;
        }

        /// <summary>動画はシェーダーで緑を抜いて描く。止めた絵は抜いた PNG。</summary>
        void DrawKeyedLogo(Rect logo, float alpha)
        {
            bool movie = _stage == Stage.Playing && _player != null && _movie != null && _player.isPlaying && _player.frame > 0;
            if (movie)
            {
                if (Event.current == null || Event.current.type != EventType.Repaint) return;
                _keyMaterial.SetFloat("_Alpha", alpha);
                Graphics.DrawTexture(logo, _movie, _keyMaterial);
                return;
            }

            var still = _stage == Stage.Playing ? _firstKeyed : _lastKeyed;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(logo, still, ScaleMode.ScaleToFit, true);
        }

        Texture LogoTexture()
        {
            if (_stage == Stage.Playing)
            {
                if (_player != null && _movie != null && _player.isPlaying && _player.frame > 0) return _movie;
                return _firstFrame != null ? _firstFrame : (Texture)_lastFrame;
            }

            return _lastFrame != null ? _lastFrame : (Texture)_firstFrame;
        }

        /// <summary>Figma の title_button（丸い札・線 5・影 6）。押している間は影のぶん下げる。</summary>
        void DrawButton(Rect rect, string title, string subtitle, Color fill, Color titleColor, Color subColor, bool pressed, float alpha, int titleSize, bool disabled = false)
        {
            if (alpha <= 0f) return;
            float radius = rect.height * 0.5f;
            float k = rect.height / 124f;
            if (!disabled && !pressed)
                Round(new Rect(rect.x, rect.y + 6f, rect.width, rect.height), Shadow, radius, alpha);
            if (pressed) rect.y += 5f;
            Round(rect, fill, radius, alpha);
            var line = disabled ? DisabledText : Dark;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(line.r, line.g, line.b, alpha), 5f, radius);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            _label.normal.textColor = titleColor;
            _label.fontSize = titleSize;
            float titleH = 54f * k;
            float subH = 24f * k;
            float top = rect.center.y - (titleH + subH) * 0.5f;
            GUI.Label(new Rect(rect.x, top, rect.width, titleH), title, _label);
            _sub.normal.textColor = subColor;
            _sub.fontSize = Mathf.RoundToInt(20f * Mathf.Max(0.9f, k));
            GUI.Label(new Rect(rect.x, top + titleH, rect.width, subH), subtitle, _sub);
            GUI.color = Color.white;
        }

        static void Round(Rect rect, Color color, float radius, float alpha)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                new Color(color.r, color.g, color.b, color.a * alpha), 0f, radius);
        }

        static Rect ScaleAround(Rect rect, float zoom)
        {
            if (Mathf.Approximately(zoom, 1f)) return rect;
            var center = rect.center;
            float w = rect.width * zoom;
            float h = rect.height * zoom;
            return new Rect(center.x - w * 0.5f, center.y - h * 0.5f - (zoom - 1f) * 300f, w, h);
        }

        void EnsureStyles(Font font)
        {
            if (_label != null && _styleFont == font) return;
            _styleFont = font;
            _label = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 42,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0)
            };
            _sub = new GUIStyle(_label) { fontSize = 20 };
        }
    }
}
