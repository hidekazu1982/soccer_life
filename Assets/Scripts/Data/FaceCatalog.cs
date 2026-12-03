using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Core;

namespace SoccerClub.Data
{
    /// <summary>
    /// 版 1.86：顔のパーツ（髪型・目・眉・口）。Resources/Master/FaceParts.csv を読む。
    /// 新しく作る選手に、性別に合うパーツを id から決めて Player.FaceHead などに入れる（乱数を使わないので、ワールド生成とシミュレーターの結果は変わらない）。
    /// FaceHead が 0 の選手（古いセーブの選手）は今までの顔のまま（AvatarLibrary が id から髪型を決める）。
    /// </summary>
    public static class FaceCatalog
    {
        public const string KindHead = "head";
        public const string KindEyes = "eyes";
        public const string KindBrows = "brows";
        public const string KindMouth = "mouth";

        public sealed class Row
        {
            public string Kind;
            /// <summary>番号。head は head_NN の NN。eyes・brows・mouth の 0 は「今の目（男女別）」「眉なし」「今の口」。</summary>
            public int No;
            /// <summary>Resources/Character3 の部品名。head と番号 0 は空。</summary>
            public string File;
            /// <summary>'M' 男、'F' 女、'A' 共通。</summary>
            public char Gender;
            public int Weight;
            /// <summary>目のみ。眉と組めるか（目の上に線がある目は組めない）。</summary>
            public bool BrowsOk;
            /// <summary>口のみ。開いた口なら true（口パクでは今の閉じた口 mouth と交互に出す）。</summary>
            public bool OpenMouth;
            public string Label;
        }

        static List<Row> _rows;

        public static IReadOnlyList<Row> Rows
        {
            get
            {
                Ensure();
                return _rows;
            }
        }

        public static Row Find(string kind, int no)
        {
            Ensure();
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Kind == kind && _rows[i].No == no) return _rows[i];
            }

            return null;
        }

        /// <summary>新しい顔を決める。性別に合うパーツから、id と種類ごとの塩で選ぶ。</summary>
        public static void Assign(Player player)
        {
            if (player == null) return;
            Ensure();
            string id = player.Id ?? "";
            var gender = player.Gender;
            int head = Pick(KindHead, gender, id + "|face-head", null);
            if (head <= 0) return; // CSV が読めなければ今までの顔のまま
            int eyes = Pick(KindEyes, gender, id + "|face-eyes", null);
            var eyesRow = Find(KindEyes, eyes);
            int brows = eyesRow != null && !eyesRow.BrowsOk ? 0 : Pick(KindBrows, gender, id + "|face-brows", null);
            int mouth = Pick(KindMouth, gender, id + "|face-mouth", null);
            player.FaceHead = head;
            player.FaceEyes = Math.Max(0, eyes);
            player.FaceBrows = Math.Max(0, brows);
            player.FaceMouth = Math.Max(0, mouth);
        }

        static int Pick(string kind, Gender gender, string seed, Func<Row, bool> filter)
        {
            int total = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                if (r.Kind != kind || !Fits(r, gender) || (filter != null && !filter(r))) continue;
                total += r.Weight;
            }

            if (total <= 0) return -1;
            int roll = Hash(seed) % total;
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                if (r.Kind != kind || !Fits(r, gender) || (filter != null && !filter(r))) continue;
                roll -= r.Weight;
                if (roll < 0) return r.No;
            }

            return -1;
        }

        static bool Fits(Row row, Gender gender)
        {
            if (row.Gender == 'A') return true;
            return gender == Gender.Female ? row.Gender == 'F' : row.Gender == 'M';
        }

        static void Ensure()
        {
            if (_rows != null) return;
            _rows = new List<Row>();
            var rows = MasterCsv.Rows("FaceParts.csv");
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                if (r == null || r.Length < 7) continue;
                string kind = (r[0] ?? "").Trim();
                if (kind != KindHead && kind != KindEyes && kind != KindBrows && kind != KindMouth) continue;
                int no;
                if (!int.TryParse((r[1] ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out no)) continue;
                string g = (r[3] ?? "").Trim().ToUpperInvariant();
                _rows.Add(new Row
                {
                    Kind = kind,
                    No = no,
                    File = (r[2] ?? "").Trim(),
                    Gender = g.Length > 0 ? g[0] : 'A',
                    Weight = Math.Max(0, ReadInt(r[4])),
                    BrowsOk = (r[5] ?? "").Trim() != "0",
                    OpenMouth = (r[6] ?? "").Trim() == "open",
                    Label = r.Length > 7 ? (r[7] ?? "").Trim() : ""
                });
            }
        }

        static int ReadInt(string text)
        {
            int value;
            return int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        static int Hash(string text)
        {
            int hash = 41;
            for (int i = 0; i < text.Length; i++)
                hash = unchecked(hash * 31 + text[i]);
            return hash & int.MaxValue;
        }
    }
}
