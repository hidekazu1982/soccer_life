using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>デバッグメニューの「テスト結果」。残っている回のまとめ・見つけたこと・画像・種類を、スマホの中で見る（開発ビルドだけ）。
    /// 画像には人が印を付けられる。印を付けた分は、文を写して送るか、写真に保存できる。</summary>
    public sealed partial class GameRunner
    {
        const int TestTextLimit = 12000; // 1 枚のラベルに出せる字数（多すぎると文字が消える）

        static bool _testResultsOpen;
        List<string> _testRuns;
        string[] _testImages;
        int _testRunIndex;
        int _testTab; // 0：まとめ、1：見つけたこと、2：画像、3：種類
        int _testImageIndex;
        static readonly string[] TestTags = { "UIが古い", "3Dが変", "質を上げる", "種類を増やす", "問題なし" };
        Dictionary<string, string> _testMarks = new Dictionary<string, string>();
        Dictionary<string, string[]> _testShotNotes = new Dictionary<string, string[]>();
        string _testShareNote;
        string _testText;
        Texture2D _testPicture;
        Vector2 _testScroll;
        GUIStyle _testTextStyle;
        GUIStyle _testButtonStyle;

        bool OpenTestResults()
        {
            if (!Debug.isDebugBuild || _test != null) return false;
            _testRuns = TestAutoPlayReport.Runs();
            _testRunIndex = 0;
            _testTab = 0;
            _testResultsOpen = true;
            LoadTestResult();
            return true;
        }

        void CloseTestResults()
        {
            _testResultsOpen = false;
            DropTestPicture();
            _testRuns = null;
            _testImages = null;
            _testText = null;
        }

        void DropTestPicture()
        {
            if (_testPicture != null) Destroy(_testPicture);
            _testPicture = null;
        }

        void LoadTestResult()
        {
            _testScroll = Vector2.zero;
            DropTestPicture();
            _testImages = new string[0];
            if (_testRuns.Count == 0)
            {
                _testText = "まだ記録がありません。";
                return;
            }

            string folder = _testRuns[_testRunIndex];
            try
            {
                _testImages = Directory.GetFiles(folder, "*.jpg");
                Array.Sort(_testImages, string.CompareOrdinal); // issue…、mark…、screen… の順
                _testMarks = TestAutoPlayReport.ReadMarks(folder);
                _testShotNotes = TestAutoPlayReport.ReadRows(folder, TestAutoPlayReport.ShotsFile);
                if (_testTab == 2)
                {
                    _testText = _testImages.Length == 0 ? "画像はありません。" : "";
                    if (_testImages.Length == 0) return;
                    _testImageIndex = Mathf.Clamp(_testImageIndex, 0, _testImages.Length - 1);
                    _testPicture = new Texture2D(2, 2, TextureFormat.RGB24, false);
                    _testPicture.LoadImage(File.ReadAllBytes(_testImages[_testImageIndex]), true);
                    return;
                }

                string path = Path.Combine(folder, _testTab == 0 ? "summary.txt" : _testTab == 3 ? "variety.txt" : "issues.txt");
                _testText = File.Exists(path) ? File.ReadAllText(path) : _testTab == 0 ? "まとめがありません。" : _testTab == 3 ? "種類の表は、見た目レビューの回だけにあります。" : "見つけたことはありません。";
                if (_testText.Length > TestTextLimit) _testText = _testText.Substring(0, TestTextLimit) + "\n…（続きは、スマホの中のファイルで見られます）";
                if (_testTab == 0) _testText += "\n\n記録の場所：" + folder;
            }
            catch (Exception e)
            {
                _testText = "読めませんでした：" + e.Message;
            }
        }

        void DrawTestResults()
        {
            if (_testTextStyle == null)
            {
                _testTextStyle = new GUIStyle { font = _font, fontSize = 24, wordWrap = true, normal = { textColor = Color.white } };
                _testButtonStyle = new GUIStyle(GUI.skin.button) { font = _font, fontSize = 26 };
            }

            var matrix = GUI.matrix;
            var color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(0.08f, 0.10f, 0.14f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.matrix = UiFitMatrix();

            int run = _testRunIndex;
            int tab = _testTab;
            int image = _testImageIndex;
            string name = _testRuns.Count == 0 ? "テスト結果" : Path.GetFileName(_testRuns[run]).Replace("run_", "") + "（" + (run + 1) + " / " + _testRuns.Count + "）";
            GUI.Label(new Rect(470f, 44f, 400f, 40f), name, _testTextStyle);
            if (GUI.Button(new Rect(60f, 24f, 190f, 72f), "← 新しい回", _testButtonStyle)) run--;
            if (GUI.Button(new Rect(262f, 24f, 190f, 72f), "古い回 →", _testButtonStyle)) run++;
            if (GUI.Button(new Rect(880f, 24f, 160f, 72f), tab == 0 ? "● まとめ" : "まとめ", _testButtonStyle)) tab = 0;
            if (GUI.Button(new Rect(1052f, 24f, 250f, 72f), tab == 1 ? "● 見つけたこと" : "見つけたこと", _testButtonStyle)) tab = 1;
            if (GUI.Button(new Rect(1314f, 24f, 150f, 72f), tab == 2 ? "● 画像" : "画像", _testButtonStyle)) tab = 2;
            if (GUI.Button(new Rect(1476f, 24f, 150f, 72f), tab == 3 ? "● 種類" : "種類", _testButtonStyle)) tab = 3;
            bool close = GUI.Button(new Rect(1690f, 24f, 170f, 72f), "閉じる", _testButtonStyle);

            var area = new Rect(60f, 116f, 1800f, 920f);
            if (_testPicture != null)
            {
                GUI.DrawTexture(new Rect(area.x + 100f, area.y + 44f, area.width - 200f, area.height - 194f), _testPicture, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(area.x + 110f, area.y, area.width - 220f, 40f),
                    (_testImageIndex + 1) + " / " + _testImages.Length + "　" + Path.GetFileName(_testImages[_testImageIndex]) + "　印 " + _testMarks.Count + " 枚", _testTextStyle);
                DrawTestMarks(area, ref image);
                if (GUI.Button(new Rect(area.x - 40f, area.y + 380f, 120f, 160f), "←", _testButtonStyle)) image--;
                if (GUI.Button(new Rect(area.xMax - 80f, area.y + 380f, 120f, 160f), "→", _testButtonStyle)) image++;
            }
            else
            {
                float height = _testTextStyle.CalcHeight(new GUIContent(_testText), area.width - 40f) + 20f;
                var drag = Event.current;
                if (drag.type == EventType.MouseDrag)
                {
                    _testScroll.y -= drag.delta.y; // 指でそのまま動かせるように
                    drag.Use();
                }

                _testScroll = GUI.BeginScrollView(area, _testScroll, new Rect(0f, 0f, area.width - 40f, height));
                GUI.Label(new Rect(0f, 0f, area.width - 40f, height), _testText, _testTextStyle);
                GUI.EndScrollView();
            }

            GUI.matrix = matrix;
            GUI.color = color;

            if (close)
            {
                CloseTestResults();
                return;
            }

            if (_testRuns.Count > 0) run = Mathf.Clamp(run, 0, _testRuns.Count - 1);
            else run = 0;
            if (_testImages.Length > 0) image = (image + _testImages.Length) % _testImages.Length;
            if (run == _testRunIndex && tab == _testTab && image == _testImageIndex) return;
            if (run != _testRunIndex) image = 0;
            _testShareNote = null;
            _testRunIndex = run;
            _testTab = tab;
            _testImageIndex = image;
            LoadTestResult();
        }

        // ---- 画像に付ける印 ----

        void DrawTestMarks(Rect area, ref int image)
        {
            string file = Path.GetFileName(_testImages[_testImageIndex]);
            string[] note;
            string text = _testShareNote;
            if (text == null && _testShotNotes.TryGetValue(file, out note))
                text = note.Length > 2 && note[2].Length > 0 ? "自動の指摘　" + note[2] : note.Length > 1 ? note[1] : "";
            GUI.Label(new Rect(area.x, area.yMax - 146f, area.width, 64f), text ?? "", _testTextStyle);

            string marks;
            if (!_testMarks.TryGetValue(file, out marks)) marks = "";
            float y = area.yMax - 76f;
            for (int i = 0; i < TestTags.Length; i++)
            {
                bool on = HasTestTag(marks, TestTags[i]);
                GUI.backgroundColor = on ? new Color(1f, 0.75f, 0.20f, 1f) : Color.white;
                if (!GUI.Button(new Rect(area.x + i * 236f, y, 226f, 76f), (on ? "● " : "") + TestTags[i], _testButtonStyle)) continue;
                _testMarks[file] = ToggleTestTag(marks, TestTags[i]);
                if (_testMarks[file].Length == 0) _testMarks.Remove(file);
                SaveTestMarks();
                if (!on && i == TestTags.Length - 1) image++; // 問題なしは、続けて次の画像へ
            }

            GUI.backgroundColor = Color.white;
            if (GUI.Button(new Rect(area.x + 1236f, y, 270f, 76f), "印の一覧をコピー", _testButtonStyle))
            {
                GUIUtility.systemCopyBuffer = TestMarksText();
                _testShareNote = "印と自動の指摘の一覧をコピーしました。チャットに貼り付けて送れます。";
            }

            if (GUI.Button(new Rect(area.x + 1516f, y, 284f, 76f), "印の画像を写真へ", _testButtonStyle)) _testShareNote = SaveMarkedToPhotos();
        }

        void SaveTestMarks()
        {
            _testShareNote = null;
            try
            {
                TestAutoPlayReport.WriteMarks(_testRuns[_testRunIndex], _testMarks);
            }
            catch (Exception e)
            {
                _testShareNote = "印を保存できませんでした：" + e.Message;
            }
        }

        static bool HasTestTag(string marks, string tag) => Array.IndexOf(marks.Split('、'), tag) >= 0;

        /// <summary>「問題なし」と、ほかの印は一緒に付かない。</summary>
        static string ToggleTestTag(string marks, string tag)
        {
            string fine = TestTags[TestTags.Length - 1];
            var kept = new List<string>();
            foreach (var one in marks.Split('、'))
                if (one.Length > 0 && one != tag && tag != fine && one != fine) kept.Add(one);
            if (!HasTestTag(marks, tag)) kept.Add(tag);
            return string.Join("、", kept.ToArray());
        }

        string TestMarksText()
        {
            string folder = _testRuns[_testRunIndex];
            var text = new System.Text.StringBuilder("【見た目レビュー】" + Path.GetFileName(folder) + "（版 " + Application.version + "）\n");
            string fine = TestTags[TestTags.Length - 1];
            int count = 0;
            for (int i = 0; i < _testImages.Length; i++)
            {
                string file = Path.GetFileName(_testImages[i]);
                string marks;
                bool live = file.StartsWith("mark_", StringComparison.Ordinal);
                if (!_testMarks.TryGetValue(file, out marks)) marks = live ? "気になる" : null;
                if (marks == null || marks == fine) continue;
                string[] note;
                _testShotNotes.TryGetValue(file, out note);
                text.Append("- ").Append(marks).Append("｜").Append(file);
                if (note != null && note.Length > 1) text.Append("｜").Append(note[1]);
                if (note != null && note.Length > 2 && note[2].Length > 0) text.Append("｜").Append(note[2]);
                text.Append('\n');
                count++;
            }

            if (count == 0) text.Append("（印はまだありません）\n");
            string summary = Path.Combine(folder, "summary.txt");
            if (File.Exists(summary)) text.Append("\n【自動のまとめ】\n").Append(File.ReadAllText(summary));
            return text.Length > TestTextLimit ? text.ToString(0, TestTextLimit) : text.ToString();
        }

        /// <summary>印を付けた画像（問題なし以外）を、スマホの写真（Pictures/soccer_life）に入れる。Android 10 以上。</summary>
        string SaveMarkedToPhotos()
        {
            if (Application.platform != RuntimePlatform.Android) return "写真への保存は、スマホだけで使えます。";
            string fine = TestTags[TestTags.Length - 1];
            string run = Path.GetFileName(_testRuns[_testRunIndex]);
            int saved = 0;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                using (var target = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
                {
                    for (int i = 0; i < _testImages.Length; i++)
                    {
                        string file = Path.GetFileName(_testImages[i]);
                        string marks;
                        bool marked = _testMarks.TryGetValue(file, out marks) ? marks != fine : file.StartsWith("mark_", StringComparison.Ordinal);
                        if (!marked) continue;
                        using (var values = new AndroidJavaObject("android.content.ContentValues"))
                        {
                            values.Call("put", "_display_name", run + "_" + file);
                            values.Call("put", "mime_type", "image/jpeg");
                            values.Call("put", "relative_path", "Pictures/soccer_life");
                            using (var uri = resolver.Call<AndroidJavaObject>("insert", target, values))
                            using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                            {
                                var bytes = File.ReadAllBytes(_testImages[i]);
                                var signed = new sbyte[bytes.Length];
                                Buffer.BlockCopy(bytes, 0, signed, 0, bytes.Length);
                                stream.Call("write", signed);
                                stream.Call("close");
                            }
                        }

                        saved++;
                    }
                }

                return saved == 0 ? "印を付けた画像がありません。" : saved + " 枚を写真（soccer_life）に入れました。";
            }
            catch (Exception e)
            {
                return saved + " 枚を入れたところで止まりました：" + e.Message;
            }
        }
    }
}
