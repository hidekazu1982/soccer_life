using System;
using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Core;

namespace SoccerClub.Data
{
    /// <summary>
    /// 選手のタイプ（版 1.71）。Resources/Master/PlayerTypes.csv を読む。
    /// タイプは得意ポジションの行から、選手の id で決める（乱数を使わないので、ワールド生成とシミュレーターの結果は変わらない）。
    /// </summary>
    public static class PlayerTypeCatalog
    {
        /// <summary>同じタイプの中での個人差。シュート・ドリブル・パスをそれぞれ ±この割合だけずらす。</summary>
        const double Spread = 0.08d;

        public sealed class Row
        {
            public Position Position;
            public PlayerType Type;
            public string Label;
            public int Weight;
            public double Shoot;
            public double Dribble;
            public double Pass;
            public double Defense;
            /// <summary>総合力の重み（%）。SHT・DRI・PAS・DEF・STA の順。</summary>
            public double[] OverallWeights = new double[5];
        }

        static List<Row> _rows;
        static Dictionary<PlayerType, string> _labels;

        public static IReadOnlyList<Row> Rows
        {
            get
            {
                Ensure();
                return _rows;
            }
        }

        /// <summary>画面に出すタイプ名。未設定なら空。</summary>
        public static string Label(PlayerType type)
        {
            Ensure();
            string label;
            return _labels.TryGetValue(type, out label) ? label : "";
        }

        public static Row Find(Position position, PlayerType type)
        {
            Ensure();
            Row first = null;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Position != position) continue;
                if (_rows[i].Type == type) return _rows[i];
                if (first == null) first = _rows[i];
            }

            return type == PlayerType.None ? first : null;
        }

        /// <summary>攻撃をシュート・ドリブル・パスに分ける配分（平均 1）。見つからなければ 1・1・1。</summary>
        /// <summary>
        /// 版 1.76：練習などで攻撃が伸びるとき、SHT・DRI・PAS のどれを伸ばすか。タイプの配分の比で選ぶ（roll は 0〜1）。
        /// </summary>
        public static int PickAttackStat(Player player, double roll)
        {
            double s, d, p;
            if (player == null) { s = d = p = 1d; }
            else AttackRatio(player.PreferredPosition, player.Type, out s, out d, out p);
            double total = s + d + p;
            if (total <= 0d) { s = d = p = 1d; total = 3d; }
            double at = roll * total;
            if (at < s) return Player.StatShoot;
            if (at < s + d) return Player.StatDribble;
            return Player.StatPass;
        }

        public static void AttackRatio(Position position, PlayerType type, out double shoot, out double dribble, out double pass)
        {
            var row = Find(position, type) ?? Find(position, PlayerType.None);
            if (row == null)
            {
                shoot = dribble = pass = 1d;
                return;
            }

            shoot = row.Shoot;
            dribble = row.Dribble;
            pass = row.Pass;
        }

        /// <summary>
        /// タイプを決める。keepAttack が false なら、今の攻撃（3つの平均）をタイプの配分と個人差で
        /// シュート・ドリブル・パスに分け直す（平均は変えない）。
        /// </summary>
        public static void Assign(Player player, bool keepAttack = false)
        {
            if (player == null) return;
            Ensure();
            player.Type = Pick(player.PreferredPosition, player.Id);
            if (keepAttack) return;

            double mean = player.Offense;
            double s;
            double d;
            double p;
            AttackRatio(player.PreferredPosition, player.Type, out s, out d, out p);
            s *= 1d + Noise(player.Id, 1);
            d *= 1d + Noise(player.Id, 2);
            p *= 1d + Noise(player.Id, 3);
            double scale = 3d / Math.Max(0.0001d, s + d + p);
            // 丸めない（平均＝今までの攻撃 OFF をそのまま保つため）。
            player.Shoot = mean * s * scale;
            player.Dribble = mean * d * scale;
            player.Pass = mean * p * scale;
        }

        static PlayerType Pick(Position position, string id)
        {
            int total = 0;
            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i].Position == position) total += _rows[i].Weight;
            if (total <= 0) return PlayerType.None;

            int roll = Hash((id ?? "") + "|type") % total;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Position != position) continue;
                roll -= _rows[i].Weight;
                if (roll < 0) return _rows[i].Type;
            }

            return PlayerType.None;
        }

        /// <summary>id から決まる -Spread〜+Spread の個人差。</summary>
        static double Noise(string id, int salt)
        {
            int hash = Hash((id ?? "") + "|attack" + salt.ToString(CultureInfo.InvariantCulture));
            double unit = (hash % 10001) / 10000d;
            return (unit * 2d - 1d) * Spread;
        }

        static void Ensure()
        {
            if (_rows != null) return;
            _rows = new List<Row>();
            _labels = new Dictionary<PlayerType, string>();
            var rows = MasterCsv.Rows("PlayerTypes.csv");
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                if (r == null || r.Length < 13) continue;
                Position position;
                PlayerType type;
                if (!Enum.TryParse((r[0] ?? "").Trim(), out position)) continue;
                if (!Enum.TryParse((r[1] ?? "").Trim(), out type) || type == PlayerType.None) continue;
                var row = new Row
                {
                    Position = position,
                    Type = type,
                    Label = (r[2] ?? "").Trim(),
                    Weight = Math.Max(0, ReadInt(r[3])),
                    Shoot = ReadDouble(r[4], 1d),
                    Dribble = ReadDouble(r[5], 1d),
                    Pass = ReadDouble(r[6], 1d),
                    Defense = ReadDouble(r[7], 1d)
                };
                for (int w = 0; w < 5; w++)
                    row.OverallWeights[w] = ReadDouble(r[8 + w], 0d);
                _rows.Add(row);
                if (!_labels.ContainsKey(type) && row.Label.Length > 0) _labels[type] = row.Label;
            }
        }

        static int ReadInt(string text)
        {
            int value;
            return int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        static double ReadDouble(string text, double fallback)
        {
            double value;
            return double.TryParse((text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : fallback;
        }

        static int Hash(string text)
        {
            int hash = 29;
            for (int i = 0; i < text.Length; i++)
                hash = unchecked(hash * 31 + text[i]);
            return hash & int.MaxValue;
        }
    }
}
