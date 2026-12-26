using System.Collections.Generic;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>練習で増減した能力の種類。</summary>
    public enum GrowthStat
    {
        Offense,
        Defense,
        Stamina,
        // 版 1.76：攻撃は SHT・DRI・PAS に分けて伸びる。
        Shoot,
        Dribble,
        Pass
    }

    /// <summary>
    /// 能力のアイコン（成長ログと拾えるアイコンで共通）。版 1.76。
    /// 版 1.77：Gemini が描いた Resources/Stats/icon_sht・icon_dri・icon_pas・icon_def・icon_sta を使う。
    /// 絵がないときは今までのアイコン（SHT・DRI・PAS は攻撃のアイコンに「SHT」などの文字を重ねる）。
    /// 成長ログの行と拾えるアイコンの丸い絵は Flat/flat_pickup_*（T-089）。
    /// </summary>
    public static class StatIcons
    {
        static Texture2D _offense, _defense, _stamina, _shoot, _dribble, _pass;
        static bool _loaded;
        static GUIStyle _tag;
        static Font _tagFont;

        public static GrowthStat FromStat(int stat)
        {
            switch (stat)
            {
                case SoccerClub.Data.Player.StatShoot: return GrowthStat.Shoot;
                case SoccerClub.Data.Player.StatDribble: return GrowthStat.Dribble;
                case SoccerClub.Data.Player.StatPass: return GrowthStat.Pass;
                case SoccerClub.Data.Player.StatDefense: return GrowthStat.Defense;
                case SoccerClub.Data.Player.StatStamina: return GrowthStat.Stamina;
                default: return GrowthStat.Offense;
            }
        }

        public static string Label(GrowthStat stat)
        {
            switch (stat)
            {
                case GrowthStat.Shoot: return "SHT";
                case GrowthStat.Dribble: return "DRI";
                case GrowthStat.Pass: return "PAS";
                case GrowthStat.Defense: return "DEF";
                case GrowthStat.Stamina: return "STA";
                default: return "OFF";
            }
        }

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _offense = Resources.Load<Texture2D>("MainScreen/icon_off2");
            _defense = Resources.Load<Texture2D>("Stats/icon_def") ?? Resources.Load<Texture2D>("MainScreen/icon_def2");
            _stamina = Resources.Load<Texture2D>("Stats/icon_sta") ?? Resources.Load<Texture2D>("MainScreen/icon_sta2");
            _shoot = Resources.Load<Texture2D>("Stats/icon_sht");
            _dribble = Resources.Load<Texture2D>("Stats/icon_dri");
            _pass = Resources.Load<Texture2D>("Stats/icon_pas");
        }

        /// <summary>アイコンを rect に描く（GUI.color の透明度を使う）。専用の絵がない SHT・DRI・PAS は文字を重ねる。</summary>
        public static void Draw(Rect rect, GrowthStat stat, Font font)
        {
            Load();
            Texture2D own = null;
            switch (stat)
            {
                case GrowthStat.Shoot: own = _shoot; break;
                case GrowthStat.Dribble: own = _dribble; break;
                case GrowthStat.Pass: own = _pass; break;
                case GrowthStat.Defense: own = _defense; break;
                case GrowthStat.Stamina: own = _stamina; break;
                default: own = _offense; break;
            }

            bool attack = stat == GrowthStat.Shoot || stat == GrowthStat.Dribble || stat == GrowthStat.Pass;
            var icon = own ?? _offense;
            if (icon != null) GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
            if (!attack || own != null) return;

            if (_tag == null || _tagFont != font)
            {
                _tagFont = font;
                _tag = new GUIStyle(GUI.skin.label)
                {
                    font = font,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Overflow,
                    wordWrap = false,
                    padding = new RectOffset(0, 0, 0, 0)
                };
            }

            _tag.fontSize = Mathf.Max(10, Mathf.RoundToInt(rect.height * 0.42f));
            var band = new Rect(rect.x - rect.width * 0.1f, rect.yMax - rect.height * 0.42f, rect.width * 1.2f, rect.height * 0.46f);
            string text = Label(stat);
            var previous = GUI.color;
            float alpha = previous.a;
            _tag.normal.textColor = new Color(0.29f, 0.18f, 0.078f, alpha);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                    GUI.Label(new Rect(band.x + dx * 2f, band.y + dy * 2f, band.width, band.height), text, _tag);
            _tag.normal.textColor = new Color(1f, 1f, 1f, alpha);
            GUI.Label(band, text, _tag);
        }
    }

    /// <summary>
    /// メイン画面左のログ（Figma main の log）。選手の能力が増減したときに
    /// 「アイコン 値 選手名」を 1 行で出す。最大 8 行。あふれたら上へスクロールし、
    /// 古い行は上で消え、新しい行は下に入る。一番上に着いた行は 1 秒で消える。
    /// </summary>
    public sealed class GrowthLogView
    {
        public const int VisibleRows = 8;

        // log 176:65。31,252 から 47 ずつ。アイコン 40x39（icon_*2）、値は 71 で 32px、名前は 180 で 24px。
        const float RowPitch = 47f;
        const float IconWidth = 40f;
        const float IconHeight = 39f;
        const float ValueX = 40f;
        const float NameX = 149f;
        const float ScrollSeconds = 0.25f;
        const float FadeInSeconds = 0.2f;
        // 一番上に着いてからこの秒数で消す。
        const float TopSeconds = 1f;

        // T-089：白い丸い行（高さ 42、線・影なし）、左に flat_pickup_* を 38、伸び #2E7BE6・下がり #D2432F、名前 #22304A。
        static readonly Color PlusColor = new Color(0x2E / 255f, 0x7B / 255f, 0xE6 / 255f, 1f);
        static readonly Color MinusColor = new Color(0xD2 / 255f, 0x43 / 255f, 0x2F / 255f, 1f);
        static readonly Color RowFill = Color.white;
        static readonly Color NameColor = new Color(0x22 / 255f, 0x30 / 255f, 0x4A / 255f, 1f);
        const float RowHeight = 42f;
        const float RowIcon = 38f;

        sealed class Entry
        {
            public string Name;
            public GrowthStat Stat;
            public int Delta;
            public float Age;
        }

        // _rows の先頭 _leaving 行は、上へ流れて消えていく途中の行。
        readonly List<Entry> _rows = new List<Entry>();
        int _leaving;
        float _scroll;
        float _topAge;
        Texture2D _iconSht;
        Texture2D _iconDri;
        Texture2D _iconPas;
        Texture2D _iconDef;
        Texture2D _iconSta;
        GUIStyle _value;
        GUIStyle _name;
        Font _font;

        int Visible => _rows.Count - _leaving;

        public void Clear()
        {
            _rows.Clear();
            _leaving = 0;
            _scroll = 0f;
            _topAge = 0f;
        }

        public void Add(string playerName, GrowthStat stat, int delta)
        {
            if (delta == 0) return;
            _rows.Add(new Entry { Name = playerName ?? "", Stat = stat, Delta = delta });
            if (Visible > VisibleRows) PopTop();
        }

        /// <summary>一番上の行を上へ流して消す。残りの行は 1 行ぶん上がる。</summary>
        void PopTop()
        {
            if (Visible <= 0) return;
            _leaving++;
            _scroll += RowPitch;
            _topAge = 0f;
        }

        /// <summary>スクロールを進め、一番上に 1 秒いた行を消し、流れ切った行を捨てる。</summary>
        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _rows.Count; i++)
                _rows[i].Age += deltaTime;
            if (_scroll > 0f)
            {
                // 一度に何行も消えたときは、たまった分を同じ時間で流す。
                float speed = Mathf.Max(RowPitch, _scroll) / ScrollSeconds;
                _scroll = Mathf.Max(0f, _scroll - speed * deltaTime);
            }
            else if (Visible > 0)
            {
                // 一番上に着いてから数える。スクロール中は止める。
                _topAge += deltaTime;
                if (_topAge >= TopSeconds) PopTop();
            }

            while (_leaving > 0 && RowY(0, 0f) <= -RowPitch)
            {
                _rows.RemoveAt(0);
                _leaving--;
            }
        }

        /// <summary>origin からの行の高さ位置。</summary>
        float RowY(int index, float originY)
        {
            return originY + (index - _leaving) * RowPitch + _scroll;
        }

        /// <summary>origin は log の左上（Figma 31,252）。</summary>
        public void Draw(Vector2 origin, Font font)
        {
            if (_rows.Count == 0) return;
            EnsureAssets(font);
            var previous = GUI.color;
            float bottom = origin.y + (VisibleRows - 1) * RowPitch;
            for (int i = 0; i < _rows.Count; i++)
            {
                var entry = _rows[i];
                float y = RowY(i, origin.y);
                float alpha = 1f;
                if (y < origin.y) alpha = Mathf.Clamp01(1f - (origin.y - y) / RowPitch);
                else if (y > bottom) alpha = Mathf.Clamp01(1f - (y - bottom) / RowPitch);
                alpha *= Mathf.Clamp01(entry.Age / FadeInSeconds);
                if (alpha <= 0.01f) continue;

                string value = entry.Delta > 0 ? "+" + entry.Delta : entry.Delta.ToString();
                float valueW = _value.CalcSize(new GUIContent(value)).x;
                float nameW = Mathf.Min(260f, _name.CalcSize(new GUIContent(entry.Name)).x);
                var row = new Rect(origin.x, y, 4f + RowIcon + 10f + valueW + 10f + nameW + 18f, RowHeight);
                GUI.DrawTexture(row, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                    new Color(RowFill.r, RowFill.g, RowFill.b, alpha), 0f, RowHeight * 0.5f);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                var iconRect = new Rect(row.x + 4f, row.y + (RowHeight - RowIcon) * 0.5f, RowIcon, RowIcon);
                var flatIcon = FlatIcon(entry.Stat);
                if (flatIcon != null)
                    GUI.DrawTexture(iconRect, flatIcon, ScaleMode.ScaleToFit, true);
                else
                    StatIcons.Draw(iconRect, entry.Stat, font);
                float x = row.x + 4f + RowIcon + 10f;
                _value.normal.textColor = new Color(
                    entry.Delta > 0 ? PlusColor.r : MinusColor.r,
                    entry.Delta > 0 ? PlusColor.g : MinusColor.g,
                    entry.Delta > 0 ? PlusColor.b : MinusColor.b,
                    alpha);
                GUI.Label(new Rect(x, row.y, valueW + 2f, RowHeight), value, _value);
                x += valueW + 10f;
                _name.normal.textColor = new Color(NameColor.r, NameColor.g, NameColor.b, alpha);
                GUI.Label(new Rect(x, row.y, nameW + 2f, RowHeight), entry.Name, _name);
            }

            GUI.color = previous;
        }

        Texture2D FlatIcon(GrowthStat stat)
        {
            switch (stat)
            {
                case GrowthStat.Shoot: return _iconSht;
                case GrowthStat.Dribble: return _iconDri;
                case GrowthStat.Pass: return _iconPas;
                case GrowthStat.Defense: return _iconDef;
                case GrowthStat.Stamina: return _iconSta;
                default: return _iconSht;
            }
        }

        void EnsureAssets(Font font)
        {
            if (_iconSht == null) _iconSht = Resources.Load<Texture2D>("Flat/flat_pickup_sht");
            if (_iconDri == null) _iconDri = Resources.Load<Texture2D>("Flat/flat_pickup_dri");
            if (_iconPas == null) _iconPas = Resources.Load<Texture2D>("Flat/flat_pickup_pas");
            if (_iconDef == null) _iconDef = Resources.Load<Texture2D>("Flat/flat_pickup_def");
            if (_iconSta == null) _iconSta = Resources.Load<Texture2D>("Flat/flat_pickup_sta");
            if (_value != null && _font == font) return;
            _font = font;
            _value = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0)
            };
            _name = new GUIStyle(_value) { fontSize = 22, normal = { textColor = NameColor } };
        }
    }
}
