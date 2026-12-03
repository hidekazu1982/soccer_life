using System.Collections.Generic;
using SoccerClub.Core;

namespace SoccerClub.Data
{
    /// <summary>
    /// 姓と名を分けない名前呼び。中身は Resources/Master/Names.csv（列: name,gender）。
    /// gender は M=男性だけ、F=女性だけ、A=共通（空欄も A）。性別に合う名前と共通の名前から id で選ぶ。
    /// 乱数は使わないので、ワールド生成とシミュレーターの結果は変わらない。
    /// </summary>
    public static class NameCatalog
    {
        static string[] _names;
        static string[] _male;
        static string[] _female;
        static Dictionary<string, char> _genderOf;

        /// <summary>全部の名前（性別を問わない）。</summary>
        public static string[] Names
        {
            get
            {
                Ensure();
                return _names;
            }
        }

        public static bool Contains(string name)
        {
            Ensure();
            return !string.IsNullOrEmpty(name) && _genderOf.ContainsKey(name);
        }

        /// <summary>名前の性別の区分。M・F・A。表に無い名前は A。</summary>
        public static char GenderOf(string name)
        {
            Ensure();
            if (string.IsNullOrEmpty(name)) return 'A';
            return _genderOf.TryGetValue(name, out var g) ? g : 'A';
        }

        /// <summary>その性別の人に付けてよい名前か（性別だけの名前か共通の名前）。</summary>
        public static bool Fits(string name, Gender gender)
        {
            char g = GenderOf(name);
            if (g == 'A') return true;
            return gender == Gender.Female ? g == 'F' : g == 'M';
        }

        public static bool IsCallingName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 8) return false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool hira = c >= 'ぁ' && c <= 'ゖ';
                bool kata = c >= 'ァ' && c <= 'ヶ';
                bool longMark = c == 'ー';
                if (!hira && !kata && !longMark) return false;
            }

            return true;
        }

        /// <summary>id から性別（PlayerTraits.GenderForId）を決めて、その性別に合う名前を選ぶ。</summary>
        public static string ForId(string id)
        {
            return ForId(id, PlayerTraits.GenderForId(id));
        }

        /// <summary>性別に合う名前（性別だけの名前と共通の名前）から id で選ぶ。</summary>
        public static string ForId(string id, Gender gender)
        {
            Ensure();
            var pool = gender == Gender.Female ? _female : _male;
            if (pool.Length == 0) pool = _names;
            if (pool.Length == 0) return "ななし";
            int hash = 23;
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < id.Length; i++)
                    hash = unchecked(hash * 31 + id[i]);
            }

            int index = (hash & int.MaxValue) % pool.Length;
            return pool[index];
        }

        static void Ensure()
        {
            if (_names != null) return;
            var rows = MasterCsv.Rows("Names.csv");
            var all = new List<string>();
            var male = new List<string>();
            var female = new List<string>();
            var genderOf = new Dictionary<string, char>();
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] == null || rows[i].Length == 0) continue;
                string name = (rows[i][0] ?? "").Trim();
                if (name.Length == 0 || name == "name") continue;
                if (!IsCallingName(name) || genderOf.ContainsKey(name)) continue;
                string g = rows[i].Length > 1 ? (rows[i][1] ?? "").Trim().ToUpperInvariant() : "";
                char gender = g == "M" ? 'M' : g == "F" ? 'F' : 'A';
                genderOf[name] = gender;
                all.Add(name);
                if (gender != 'F') male.Add(name);
                if (gender != 'M') female.Add(name);
            }

            if (all.Count == 0)
            {
                all.Add("ななし");
                genderOf["ななし"] = 'A';
            }

            _genderOf = genderOf;
            _names = all.ToArray();
            _male = male.ToArray();
            _female = female.ToArray();
        }
    }
}
