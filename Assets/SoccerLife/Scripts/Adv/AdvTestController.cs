using SoccerClub.Core;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>
    /// 開発ビルド専用：デバッグメニュー「劇（3D）→ 劇のキャラを表示（開始／終了）」から
    /// AdvStage と AdvCharacter を表示し、表情 13・まばたき・口パク・髪色・寄り／全身を確かめる UI。
    /// </summary>
    public sealed class AdvTestController : MonoBehaviour
    {
        const string SampleLine = "今日の練習、すごくよかったね。次の試合も、がんばろう！";

        AdvStage _stage;
        int _hairIdx;
        Font _font;
        GUIStyle _titleStyle;
        GUIStyle _labelStyle;
        GUIStyle _buttonStyle;
        GUIStyle _speechStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Debug.isDebugBuild || Application.isBatchMode) return;
            var go = new GameObject("AdvTestController");
            DontDestroyOnLoad(go);
            go.AddComponent<AdvTestController>();
        }

        void Awake()
        {
            Main3DHook.ToggleAdvPreview = TogglePreview;
            Main3DHook.IsAdvPreviewOpen = () => _stage != null && _stage.IsOpen;
            Main3DHook.DrawAdvPreview = DrawPreviewGui;
            Main3DHook.CloseAdvPreview = ClosePreview;
        }

        void OnDestroy()
        {
            ClosePreview();
            Main3DHook.ToggleAdvPreview = null;
            Main3DHook.IsAdvPreviewOpen = null;
            Main3DHook.DrawAdvPreview = null;
            Main3DHook.CloseAdvPreview = null;
        }

        bool TogglePreview()
        {
            if (!Debug.isDebugBuild) return false;
            if (_stage != null)
            {
                ClosePreview();
                return false;
            }
            OpenPreview();
            return _stage != null;
        }

        void OpenPreview()
        {
            Main3DHook.CloseTheater?.Invoke();
            ClosePreview();
            int emblem = 1;
            var runner = FindAnyObjectByType<GameRunner>();
            if (runner != null && runner.Session != null && runner.Session.PlayerClub != null)
                emblem = runner.Session.PlayerClub.EmblemIndex;

            _hairIdx = 0;
            _stage = new AdvStage(emblem);
            _stage.TickAndRender(0f);
        }

        void ClosePreview()
        {
            if (_stage != null)
            {
                _stage.Dispose();
                _stage = null;
            }
        }

        void LateUpdate()
        {
            if (_stage == null || !_stage.IsOpen) return;
            _stage.TickAndRender(Time.unscaledDeltaTime);
        }

        void EnsureStyles()
        {
            if (_buttonStyle != null) return;
            _font = JapaneseFont.Resolve();
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                font = _font,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _speechStyle = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.12f, 0.14f, 0.18f, 1f) }
            };
        }

        static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        static Matrix4x4 UiFitMatrix()
        {
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            float ox = (Screen.width - 1920f * scale) * 0.5f;
            float oy = (Screen.height - 1080f * scale) * 0.5f;
            return Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
        }

        void DrawPreviewGui()
        {
            if (!Debug.isDebugBuild || _stage == null || !_stage.IsOpen) return;
            EnsureStyles();

            var prevMatrix = GUI.matrix;
            var prevColor = GUI.color;
            GUI.matrix = UiFitMatrix();

            // 右半分にキャラ（1024×1024 透明背景 RT）を大きく表示
            var rt = _stage.Texture;
            if (rt != null)
            {
                const float size = 940f;
                var charRect = new Rect(1920f - size - 30f, 1080f - size, size, size);
                GUI.DrawTexture(charRect, rt, ScaleMode.ScaleToFit, true);
            }

            var ch = _stage.Character;
            var exp = ch != null ? ch.CurrentExpression : null;

            // 口パクの吹き出し（シンプルな白四角）
            if (ch != null && ch.HasSpeech)
            {
                var bubble = new Rect(48f, 410f, 840f, 160f);
                Fill(new Rect(bubble.x - 4f, bubble.y - 4f, bubble.width + 8f, bubble.height + 8f), new Color(0.18f, 0.24f, 0.34f, 0.95f));
                Fill(bubble, new Color(0.98f, 0.99f, 1.0f, 0.96f));
                GUI.Label(new Rect(bubble.x + 24f, bubble.y + 20f, bubble.width - 48f, bubble.height - 40f), ch.VisibleSpeech, _speechStyle);
            }

            // 左下に操作パネル
            var panel = new Rect(48f, 594f, 660f, 366f);
            Fill(panel, new Color(0.08f, 0.11f, 0.15f, 0.92f));

            float x = panel.x + 20f;
            float w = panel.width - 40f;
            float y = panel.y + 16f;
            GUI.Label(new Rect(x, y, w, 36f), "劇（3D）キャラ確認", _titleStyle);
            y += 44f;

            // 1. 表情 ◀ ▶（13 表情を順に。今の名前を出す）
            if (GUI.Button(new Rect(x, y, 104f, 52f), "表情 ◀", _buttonStyle) && ch != null)
                ch.SetExpressionIndex(ch.ExpressionIndex - 1);
            string expText = exp != null
                ? (ch.ExpressionIndex + 1) + "/" + ch.ExpressionCount + "  " + exp.Name + " (" + exp.Id + ")"
                : "-";
            GUI.Label(new Rect(x + 112f, y, w - 224f, 52f), expText, _labelStyle);
            if (GUI.Button(new Rect(x + w - 104f, y, 104f, 52f), "▶", _buttonStyle) && ch != null)
                ch.SetExpressionIndex(ch.ExpressionIndex + 1);
            y += 64f;

            // 2. 口パクを試す
            if (GUI.Button(new Rect(x, y, w, 52f), "口パクを試す", _buttonStyle) && ch != null)
                ch.Say(SampleLine);
            y += 64f;

            // 3. 髪色を切替（5色） ＋ 寄り／全身
            float halfW = (w - 16f) * 0.5f;
            string hairLabel = "髪色：" + AdvCharacter.HairPresetNames[_hairIdx];
            if (GUI.Button(new Rect(x, y, halfW, 52f), hairLabel, _buttonStyle) && ch != null)
            {
                _hairIdx = (_hairIdx + 1) % AdvCharacter.HairPresetColors.Length;
                ch.SetHairColor(AdvCharacter.HairPresetColors[_hairIdx]);
            }
            string camLabel = _stage.FullBody ? "カメラ：全身 → 寄り" : "カメラ：寄り → 全身";
            if (GUI.Button(new Rect(x + halfW + 16f, y, halfW, 52f), camLabel, _buttonStyle))
                _stage.SetFullBody(!_stage.FullBody);
            y += 64f;

            // 4. 閉じる
            if (GUI.Button(new Rect(x, y, w, 52f), "閉じる", _buttonStyle))
                ClosePreview();

            // パネル上のクリックを背景へ通さない
            var ev = Event.current;
            if (ev != null && ev.isMouse && panel.Contains(ev.mousePosition))
                ev.Use();

            GUI.color = prevColor;
            GUI.matrix = prevMatrix;
        }
    }
}
