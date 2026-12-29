using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// テスト自動プレイ 1 回分の記録（開発ビルドだけ）。persistentDataPath/test-autoplay/run_日時/ に、
    /// まとめ（summary.txt）・見つけたこと（issues.txt）・経過（log.txt）・重さとメモリの表（perf.csv）・画像を残す。
    /// 全部の回を合わせて 300MB まで。超えたら古い回から消し、今の回だけで超えるときは画面めぐりの画像を古い順に消す。
    /// </summary>
    internal sealed class TestAutoPlayReport
    {
        const long MaxTotalBytes = 300L * 1024 * 1024;
        const long MaxTextBytes = 20L * 1024 * 1024;
        const int MaxIssueKinds = 300;
        const int ShotsPerIssue = 3;
        const int SavesPerRun = 10;

        internal sealed class Issue
        {
            public int Number;
            public string Kind;
            public string Title;
            public int Count;
            public int Shots;
        }

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly Encoding Utf8 = new UTF8Encoding(false);

        readonly Dictionary<string, Issue> _byKey = new Dictionary<string, Issue>();
        readonly List<Issue> _issues = new List<Issue>();
        readonly Dictionary<string, Queue<string>> _screenShots = new Dictionary<string, Queue<string>>();
        readonly Queue<string> _tourOrder = new Queue<string>();
        readonly StringBuilder _pendingLog = new StringBuilder();
        long _otherRunsBytes;
        long _runBytes;
        long _textBytes;
        bool _textFull;
        int _shotSerial;
        int _saves;
        int _issueTotal;

        /// <summary>同じ名前の画面の画像を何枚残すか（新しい順）。</summary>
        public int ShotsPerScreen = 3;

        public string Folder { get; private set; }
        public int IssueKinds => _issues.Count;
        public int IssueTotal => _issueTotal;

        static string Root => Path.Combine(Application.persistentDataPath, "test-autoplay");
        static string RunningPath => Path.Combine(Root, "running.txt");

        public static TestAutoPlayReport Begin(DateTime now)
        {
            var report = new TestAutoPlayReport();
            report.Folder = Path.Combine(Root, "run_" + now.ToString("yyyyMMdd_HHmmss", Inv));
            Directory.CreateDirectory(report.Folder);
            report.Prune();
            return report;
        }

        // ---- 文字の記録 ----

        public void Log(string line)
        {
            _pendingLog.Append(DateTime.Now.ToString("HH:mm:ss", Inv)).Append("  ").Append(line).Append('\n');
            if (_pendingLog.Length > 16000) Flush();
        }

        public void Flush()
        {
            if (_pendingLog.Length == 0) return;
            string text = _pendingLog.ToString();
            _pendingLog.Length = 0;
            Append("log.txt", text);
        }

        public void Perf(string line) => Append("perf.csv", line + "\n");

        void Append(string name, string text)
        {
            if (_textFull) return;
            if (_textBytes > MaxTextBytes)
            {
                _textFull = true;
                text = "（文字の記録が 20MB を超えたので、ここで止めた）\n";
            }

            try
            {
                File.AppendAllText(Path.Combine(Folder, name), text, Utf8);
                long bytes = Utf8.GetByteCount(text);
                _textBytes += bytes;
                _runBytes += bytes;
            }
            catch (Exception)
            {
                // 空きが無いなど。記録のためにゲームは止めない。
            }
        }

        /// <summary>見つけたことを書く。同じ key は 1 件にまとめて回数だけ数える。画像を残すべきなら true。</summary>
        public bool AddIssue(string kind, string key, string title, string detail, string where, out Issue issue)
        {
            _issueTotal++;
            if (_byKey.TryGetValue(key, out issue))
            {
                issue.Count++;
                return issue.Shots < ShotsPerIssue;
            }

            if (_issues.Count >= MaxIssueKinds) return false;
            issue = new Issue { Number = _issues.Count + 1, Kind = kind, Title = title, Count = 1 };
            _byKey[key] = issue;
            _issues.Add(issue);
            Append("issues.txt",
                "#" + issue.Number + " [" + kind + "] " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv) + "\n"
                + title + "\n場面：" + where + "\n" + (string.IsNullOrEmpty(detail) ? "" : detail.TrimEnd() + "\n") + "\n");
            return true;
        }

        // ---- 画像とセーブ ----

        public string IssueShotPath(Issue issue)
        {
            issue.Shots++;
            return Path.Combine(Folder, "issue" + issue.Number.ToString("000", Inv) + "_" + issue.Shots + ".jpg");
        }

        /// <summary>画面の画像。同じ画面は新しい 3 枚だけ残す。</summary>
        public string ScreenShotPath(string screen)
        {
            Queue<string> kept;
            if (!_screenShots.TryGetValue(screen, out kept)) _screenShots[screen] = kept = new Queue<string>();
            while (kept.Count >= ShotsPerScreen) DeleteFile(kept.Dequeue());
            string path = Path.Combine(Folder, "screen_" + Safe(screen) + "_" + (++_shotSerial).ToString("0000", Inv) + ".jpg");
            kept.Enqueue(path);
            _tourOrder.Enqueue(path);
            return path;
        }

        /// <summary>動いている間に「気になる」を押したときの画像。消さずに残す。</summary>
        public string MarkShotPath() => Path.Combine(Folder, "mark_" + (++_shotSerial).ToString("0000", Inv) + ".jpg");

        /// <summary>画像 1 枚ごとの場面と自動の指摘（shots.txt。1 行に、ファイル名・場面・指摘をタブで区切る）。</summary>
        public void NoteShot(string file, string where, string notes)
        {
            Append(ShotsFile, file + "\t" + OneLine(where) + "\t" + OneLine(notes) + "\n");
        }

        static string OneLine(string text) => (text ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');

        public void WriteText(string name, string text) => Append(name, text);

        public const string ShotsFile = "shots.txt";

        // ---- 人が付ける印（marks.txt。1 行に、ファイル名と印をタブで区切る） ----

        const string MarksFile = "marks.txt";

        public static Dictionary<string, string[]> ReadRows(string folder, string name)
        {
            var rows = new Dictionary<string, string[]>();
            string path = Path.Combine(folder, name);
            if (!File.Exists(path)) return rows;
            foreach (var line in File.ReadAllLines(path))
            {
                var cells = line.Split('\t');
                if (cells[0].Length > 0) rows[cells[0]] = cells;
            }

            return rows;
        }

        public static Dictionary<string, string> ReadMarks(string folder)
        {
            var marks = new Dictionary<string, string>();
            foreach (var row in ReadRows(folder, MarksFile))
                if (row.Value.Length > 1 && row.Value[1].Length > 0) marks[row.Key] = row.Value[1];
            return marks;
        }

        public static void WriteMarks(string folder, Dictionary<string, string> marks)
        {
            var text = new StringBuilder();
            foreach (var pair in marks)
                if (!string.IsNullOrEmpty(pair.Value)) text.Append(pair.Key).Append('\t').Append(pair.Value).Append('\n');
            File.WriteAllText(Path.Combine(folder, MarksFile), text.ToString(), Utf8);
        }

        public void SaveImage(string path, byte[] bytes)
        {
            if (bytes == null) return;
            File.WriteAllBytes(path, bytes);
            _runBytes += bytes.Length;
            while (_otherRunsBytes + _runBytes > MaxTotalBytes && DropOldestRun()) { }
            while (_otherRunsBytes + _runBytes > MaxTotalBytes && _tourOrder.Count > 0) DeleteFile(_tourOrder.Dequeue());
        }

        /// <summary>そのときのセーブを残す（同じ場面からやり直すため）。1 回に 10 個まで。</summary>
        public void CopySave(string sourcePath, string name)
        {
            if (_saves >= SavesPerRun) return;
            try
            {
                if (!File.Exists(sourcePath)) return;
                string path = Path.Combine(Folder, name);
                File.Copy(sourcePath, path, true);
                _runBytes += new FileInfo(path).Length;
                _saves++;
            }
            catch (Exception)
            {
            }
        }

        static string Safe(string name)
        {
            var chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '_' && chars[i] != '-') chars[i] = '_';
            return new string(chars);
        }

        void DeleteFile(string path)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists) return;
                long bytes = info.Length;
                info.Delete();
                _runBytes -= bytes;
            }
            catch (Exception)
            {
            }
        }

        // ---- まとめと、途中で落ちたときの印 ----

        public void WriteSummary(string head)
        {
            Flush();
            var text = new StringBuilder(head);
            text.Append("\n見つけたこと：").Append(_issues.Count).Append(" 種類（のべ ").Append(_issueTotal).Append(" 回）\n");
            for (int i = 0; i < _issues.Count; i++)
            {
                var issue = _issues[i];
                text.Append('#').Append(issue.Number).Append(" [").Append(issue.Kind).Append("] ×").Append(issue.Count).Append("  ").Append(issue.Title).Append('\n');
            }

            try
            {
                File.WriteAllText(Path.Combine(Folder, "summary.txt"), text.ToString(), Utf8);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>今どこで何をしているか。次の起動で残っていたら、途中で落ちたとわかる。</summary>
        public void Heartbeat(string state)
        {
            try
            {
                File.WriteAllText(RunningPath, Path.GetFileName(Folder) + "\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv) + "\n" + state, Utf8);
            }
            catch (Exception)
            {
            }
        }

        public static void ClearHeartbeat()
        {
            try
            {
                if (File.Exists(RunningPath)) File.Delete(RunningPath);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>前回が途中で終わっていたら、その回のまとめに書き足して、画面に出す文を返す。無ければ null。</summary>
        public static string TakeInterrupted()
        {
            try
            {
                if (!File.Exists(RunningPath)) return null;
                var lines = File.ReadAllText(RunningPath).Split(new[] { '\n' }, 3);
                File.Delete(RunningPath);
                if (lines.Length < 3) return null;
                string note = "【途中で終わった】最後の記録 " + lines[1] + "\n" + lines[2] + "\n"
                    + (lines[2].Contains(PausedMark) ? "アプリが裏に回っている間に終わった（端末がアプリを閉じた見込み）。\n" : "アプリが落ちたか、強制的に閉じられた。\n");
                string summary = Path.Combine(Root, lines[0], "summary.txt");
                if (Directory.Exists(Path.GetDirectoryName(summary)))
                    File.WriteAllText(summary, note + "\n" + (File.Exists(summary) ? File.ReadAllText(summary) : ""), Utf8);
                return "前回のテスト自動プレイは途中で終わっていました（" + lines[1] + "）。デバッグメニューの「テスト結果」で見られます。";
            }
            catch (Exception)
            {
                return null;
            }
        }

        public const string PausedMark = "（裏に回っている）";

        // ---- 一覧と古い回の削除 ----

        /// <summary>残っている回のフォルダ（新しい順）。</summary>
        public static List<string> Runs()
        {
            var list = new List<string>();
            try
            {
                if (Directory.Exists(Root)) list.AddRange(Directory.GetDirectories(Root, "run_*"));
            }
            catch (Exception)
            {
            }

            list.Sort((a, b) => string.CompareOrdinal(b, a));
            return list;
        }

        void Prune()
        {
            _otherRunsBytes = 0;
            var runs = Runs();
            for (int i = 0; i < runs.Count; i++)
                if (runs[i] != Folder) _otherRunsBytes += FolderBytes(runs[i]);
            while (_otherRunsBytes > MaxTotalBytes / 2 && DropOldestRun()) { } // 今の回のために半分は空けておく
        }

        bool DropOldestRun()
        {
            var runs = Runs();
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                if (runs[i] == Folder) continue;
                long bytes = FolderBytes(runs[i]);
                try
                {
                    Directory.Delete(runs[i], true);
                }
                catch (Exception)
                {
                    return false;
                }

                _otherRunsBytes = Math.Max(0L, _otherRunsBytes - bytes);
                return true;
            }

            return false;
        }

        static long FolderBytes(string folder)
        {
            long total = 0;
            try
            {
                var files = Directory.GetFiles(folder);
                for (int i = 0; i < files.Length; i++) total += new FileInfo(files[i]).Length;
            }
            catch (Exception)
            {
            }

            return total;
        }
    }
}
