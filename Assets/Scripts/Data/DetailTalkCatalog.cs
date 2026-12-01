using System.Collections.Generic;
using System.Globalization;

namespace SoccerClub.Data
{
    /// <summary>
    /// 詳細の吹き出しの台詞（版 1.73）。Resources/Master/DetailTalk.csv を読む。
    /// ・staff：スタッフ・フロントの「ひとこと」。key は役職の略号（MGR・HC・GM・強化 など）か、team（チームスタッフ全員）/ front（フロント全員）/ any。
    /// ・info：詳細の情報欄の行をタップしたときの説明。key は行の見出し（親友・趣味 など）。合う行がなければ any。
    /// 同じ人・同じ日・同じ項目なら同じ台詞になる。
    /// </summary>
    public static class DetailTalkCatalog
    {
        struct Line
        {
            public string Kind;
            public string Key;
            public int Weight;
            public string Text;
        }

        static List<Line> _lines;

        /// <summary>スタッフ・フロントのひとこと。front はフロントの人。</summary>
        public static string StaffVoice(string id, string role, bool front, long dayKey)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string group = front ? "front" : "team";
            string picked = Pick("staff", id + "|" + dayKey.ToString(CultureInfo.InvariantCulture),
                key => key == role || key == group || key == "any");
            return Fill(picked, id, "");
        }

        /// <summary>情報欄の行（見出しと値）の説明。</summary>
        public static string Explain(string id, string label, string value, long dayKey)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string seed = id + "|" + label + "|" + dayKey.ToString(CultureInfo.InvariantCulture);
            string picked = Pick("info", seed, key => key == label);
            if (string.IsNullOrEmpty(picked)) picked = Pick("info", seed, key => key == "any");
            return Fill(picked, id, value);
        }

        static string Pick(string kind, string seed, System.Func<string, bool> match)
        {
            Ensure();
            int total = 0;
            for (int i = 0; i < _lines.Count; i++)
                if (_lines[i].Kind == kind && match(_lines[i].Key)) total += _lines[i].Weight;
            if (total <= 0) return "";
            int roll = Hash(seed) % total;
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Kind != kind || !match(_lines[i].Key)) continue;
                roll -= _lines[i].Weight;
                if (roll < 0) return _lines[i].Text;
            }

            return "";
        }

        static string Fill(string text, string id, string value)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text
                .Replace("{value}", value ?? "")
                .Replace("{me}", CharacterLife.Pronoun(id))
                .Replace("{hobby}", CharacterLife.Hobby(id))
                .Replace("{movie}", CharacterLife.Movie(id))
                .Replace("{food}", CharacterLife.FavoriteFood(id))
                .Replace("{dislike}", CharacterLife.DislikedFood(id));
        }

        static void Ensure()
        {
            if (_lines != null) return;
            _lines = new List<Line>();
            var rows = MasterCsv.Rows("DetailTalk.csv");
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null || row.Length < 4) continue;
                string kind = (row[0] ?? "").Trim();
                if (kind.Length == 0 || kind == "kind") continue;
                int weight;
                if (!int.TryParse((row[2] ?? "").Trim(), out weight) || weight <= 0) continue;
                string text = (row[3] ?? "").Trim();
                if (text.Length == 0) continue;
                _lines.Add(new Line { Kind = kind, Key = (row[1] ?? "").Trim(), Weight = weight, Text = text });
            }
        }

        static int Hash(string text)
        {
            int hash = 23;
            for (int i = 0; i < text.Length; i++)
                hash = unchecked(hash * 31 + text[i]);
            return hash & int.MaxValue;
        }
    }
}
