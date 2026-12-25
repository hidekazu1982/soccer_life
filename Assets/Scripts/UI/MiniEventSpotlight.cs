using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// メイン画面で強制的に起きるイベント（友達・親友・恋人・夫婦）の見せ方。Figma の main の mini_event_sp。
    /// 歩いているキャラにはズームせず、2人の立ち絵を左右に大きく出して話させる。
    /// 1つ目は左の人の話しかけ、2つ目は右の人の返事（左のセリフは残す）、3つ目は結果を中央の枠に出す。
    /// 版 1.90：背景のある日常イベントは、全画面の背景（メイン画面を隠す）の上に立ち絵を出す。
    /// </summary>
    public sealed class MiniEventSpotlight
    {
        // character（200:35 / 200:19）。1218 角の character3 を -178,42 と 879,42 に置く。
        // シートは 2048 角の中の 212,46 / 1622×1998 なので、1218/2048 倍した位置。
        const float Scale = 1218f / 2048f;
        static readonly Rect LeftCharacter = Sheet(-178f, 42f);
        static readonly Rect RightCharacter = Sheet(879f, 42f);

        // 版 2.67：3D の写真（2 頭身）は、上の位置だと体がちょうどメッセージ枠の高さに来て隠れる。小さくして上げ、枠の上に胸元まで見せる。
        const float PhotoHeight = 764f;
        const float PhotoBottom = 936f;
        static readonly Rect LeftPhoto = Photo(LeftCharacter);
        static readonly Rect RightPhoto = Photo(RightCharacter);

        // message_facility（200:2 / 200:10）。枠 800×200、名前 400×60、所属 200×60、本文 720×120。
        const float LeftBoxX = 31f;
        const float RightBoxX = 1088f;
        const float BoxY = 848f;
        const float BoxWidth = 800f;
        const float BoxHeight = 200f;
        const float PlateY = 818f;
        const float PlateHeight = 60f;
        const float NamePlateOffset = 279f;
        const float NamePlateWidth = 400f;
        const float NameTextOffset = 329f;
        const float NameTextWidth = 300f;
        const float DepartmentOffset = 121f;
        const float DepartmentWidth = 200f;
        const float DepartmentTextOffset = 150f;
        const float DepartmentTextWidth = 160f;
        const float TextOffsetX = 40f;
        const float TextOffsetY = 48f;
        const float TextWidth = 720f;
        const float TextHeight = 120f;
        // 3つ目（結果）は Figma に無いので、同じ大きさの枠を下の中央に出す。
        const float ResultBoxX = (GameRunner.ReferenceWidth - BoxWidth) * 0.5f;

        const float Radius = 10f;
        const float BoxAlpha = 0.9f;
        static readonly Color NamePlateColor = new Color(0xD1 / 255f, 0xD1 / 255f, 0xD6 / 255f, 1f);

        readonly AvatarLibrary _avatars = new AvatarLibrary();
        bool _loaded;
        Texture2D _left;
        Texture2D _right;
        string _leftKey;
        string _rightKey;

        // 版 1.90：日常イベントの背景（Resources から読む。読めなければメイン画面の上に重ねる）。
        Texture2D _background;
        string _backgroundPath;

        Font _font;
        GUIStyle _message;
        GUIStyle _name;
        GUIStyle _department;

        /// <summary>
        /// beat は 0 から 2。left は話しかけた人、right は返事をした人。
        /// 座標はメイン画面の基準座標（1920×1080）。
        /// </summary>
        public void Draw(GameSession session, MiniEventDirector.SpotlightCue cue, Font font)
        {
            if (session == null || cue == null) return;
            EnsureStyles(font);
            var club = session.PlayerClub;
            Player left;
            Player right;
            StaffMember unused;
            session.TryClubPerson(cue.LeftId, out left, out unused);
            session.TryClubPerson(cue.RightId, out right, out unused);
            // 3D の写真は、2 人とも選手のときだけ（スタッフの 3D がまだ無いので、絵の種類が混ざらないようにする）。
            bool photo = AvatarPhotos.Enabled && left != null && right != null;
            EnsurePortrait(ref _left, ref _leftKey, cue.LeftId, left, club, photo);
            EnsurePortrait(ref _right, ref _rightKey, cue.RightId, right, club, photo);

            var previous = GUI.color;
            GUI.color = Color.white;
            var background = BackgroundFor(cue.Background);
            if (background != null)
                // 版 2.11：16:9 の枠ではなく実際の画面全体に広げる（横長の端末で左右が切れていた）。比率を保って覆い、はみ出しは上下を切る。
                GUI.DrawTexture(MatchBackdrop.FullScreen(), background, ScaleMode.ScaleAndCrop, false);
            bool result = cue.Beat >= 2;
            var leftArea = AvatarPhotos.StandArea(photo ? LeftPhoto : LeftCharacter, _left);
            var rightArea = AvatarPhotos.StandArea(photo ? RightPhoto : RightCharacter, _right);
            if (_left != null)
                GUI.DrawTexture(TalkMotion.Apply(leftArea, cue.Beat == 0 || result), AvatarLibrary.Face(_left, cue.Beat == 0 || result), ScaleMode.StretchToFill, true);
            if (_right != null)
                GUI.DrawTexture(TalkMotion.Apply(rightArea, cue.Beat == 1 || result), AvatarLibrary.Face(_right, cue.Beat == 1 || result), ScaleMode.StretchToFill, true);

            if (result)
            {
                Fill(new Rect(ResultBoxX, BoxY, BoxWidth, BoxHeight), new Color(1f, 1f, 1f, BoxAlpha), Radius);
                GUI.Label(new Rect(ResultBoxX + TextOffsetX, BoxY + TextOffsetY, TextWidth, TextHeight), cue.Result ?? "", _message);
            }
            else
            {
                DrawBox(LeftBoxX, cue.LeftName, DepartmentOf(left), cue.LeftLine);
                if (cue.Beat >= 1)
                    DrawBox(RightBoxX, cue.RightName, DepartmentOf(right), cue.RightLine);
            }

            GUI.color = previous;
        }

        /// <summary>イベントが終わったら立ち絵を捨てる。</summary>
        public void Clear()
        {
            Release(ref _left, ref _leftKey);
            Release(ref _right, ref _rightKey);
            _background = null;
            _backgroundPath = null;
        }

        /// <summary>Resources の背景。同じパスなら読み直さない。Resources の画像なので Destroy はしない。</summary>
        Texture2D BackgroundFor(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                _background = null;
                _backgroundPath = null;
                return null;
            }

            if (_backgroundPath != path)
            {
                _backgroundPath = path;
                _background = Resources.Load<Texture2D>(path);
            }

            return _background;
        }

        void DrawBox(float x, string name, string department, string line)
        {
            Fill(new Rect(x, BoxY, BoxWidth, BoxHeight), new Color(1f, 1f, 1f, BoxAlpha), Radius);
            GUI.Label(new Rect(x + TextOffsetX, BoxY + TextOffsetY, TextWidth, TextHeight), line ?? "", _message);
            Fill(new Rect(x + NamePlateOffset, PlateY, NamePlateWidth, PlateHeight), NamePlateColor, PlateHeight * 0.5f);
            GUI.Label(new Rect(x + NameTextOffset, PlateY, NameTextWidth, PlateHeight), name ?? "", _name);
            Fill(new Rect(x + DepartmentOffset, PlateY, DepartmentWidth, PlateHeight), Color.black, PlateHeight * 0.5f);
            GUI.Label(new Rect(x + DepartmentTextOffset, PlateY, DepartmentTextWidth, PlateHeight), department, _department);
        }

        /// <summary>所属の枠には、選手なら得意なポジション（CF、CB など）を出す。</summary>
        static string DepartmentOf(Player player)
        {
            return player != null ? player.BestPosition().ToString() : "選手";
        }

        void EnsurePortrait(ref Texture2D texture, ref string key, string id, Player player, Club club, bool photo)
        {
            string want = (id ?? "") + ":" + (club != null ? club.EmblemIndex : -1) + (photo ? ":3d" : "");
            if (key == want) return;
            Release(ref texture, ref key);
            key = want;
            if (string.IsNullOrEmpty(id) || club == null) return;
            if (photo)
            {
                texture = AvatarPhotos.Stand(player.Name, player.Gender, club.EmblemIndex, AvatarLibrary.SheetHeight, true);
                if (texture != null) return;
            }

            if (!_loaded)
            {
                _loaded = true;
                _avatars.Load();
            }

            if (!_avatars.Ready) return;
            // 選手の髪はメイン画面と同じく、ポジションのグループの色。
            var hair = player != null
                ? PositionUtility.GroupColor(PositionUtility.GroupOf(player.BestPosition()))
                : AvatarLibrary.NaturalHair(id);
            texture = _avatars.CreateStand(id, AvatarLibrary.Kit(club.EmblemIndex), hair, AvatarLibrary.SheetHeight, talkFace: true, gender: player != null ? player.Gender : (Gender?)null);
        }

        static void Release(ref Texture2D texture, ref string key)
        {
            key = null;
            if (texture == null) return;
            Object.Destroy(texture);
            texture = null;
        }

        static Rect Sheet(float frameX, float frameY)
        {
            return new Rect(frameX + 212f * Scale, frameY + 46f * Scale, 1622f * Scale, 1998f * Scale);
        }

        /// <summary>3D の写真の枠。中心の横の位置は 2D の枠と同じ。</summary>
        static Rect Photo(Rect sheet)
        {
            float width = PhotoHeight * AvatarLibrary.SheetWidth / AvatarLibrary.SheetHeight;
            return new Rect(sheet.center.x - width * 0.5f, PhotoBottom - PhotoHeight, width, PhotoHeight);
        }

        static void Fill(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        void EnsureStyles(Font font)
        {
            if (_message != null && _font == font) return;
            _font = font;
            var label = new GUIStyle(GUI.skin.label)
            {
                font = font,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Color.black }
            };
            _message = new GUIStyle(label) { fontSize = 32, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            _name = new GUIStyle(label) { fontSize = 32 };
            _department = new GUIStyle(label) { fontSize = 32, normal = { textColor = Color.white } };
        }
    }
}
