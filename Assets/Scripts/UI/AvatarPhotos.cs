using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 3D のキャラを撮る写真屋。3D 側（SoccerLife.Adv.AdvPortraitStudio）が起動時に AvatarPhotos.Studio へ登録する。
    /// 髪型・髪の色・装飾は名前から決まるので、試合や劇の 3D と同じ見た目になる。
    /// </summary>
    public interface IPortraitStudio
    {
        /// <summary>立ち絵。枠は 2D の立ち絵（AvatarLibrary.SheetWidth×SheetHeight）と同じ比率で、足元は下、頭は上に入る。使い終わったら Destroy する。
        /// expression＝表情の id（AdvExpressions.csv）。null ならふだんの顔。まばたきしない表情で eyesClosed なら null を返す。
        /// keepSize＝背の高い髪や耳があってもキャラの大きさを変えず、絵を上へ伸ばす（描くときは AvatarPhotos.StandArea を使う）。false なら全体を小さくして枠に入れる。</summary>
        Texture2D Stand(string name, bool male, int emblemIndex, int pixelHeight, bool mouthOpen, bool keepSize, bool eyesClosed = false, string expression = null);

        /// <summary>頭から肩までの正方形の絵。swapColors＝シャツとパンツの色を入れ替える。使い終わったら Destroy する。</summary>
        Texture2D Bust(string name, bool male, int emblemIndex, bool swapColors, int size);

        /// <summary>スタッフの立ち絵。枠は選手と同じ。使い終わったら Destroy する。</summary>
        Texture2D StaffStand(StaffLook look, int pixelHeight, bool mouthOpen, bool keepSize, bool eyesClosed = false, string expression = null);

        /// <summary>スタッフの頭から肩までの正方形の絵。使い終わったら Destroy する。</summary>
        Texture2D StaffBust(StaffLook look, int size);
    }

    /// <summary>キャラの詳細に出す、動く全身の姿（1 人分）。3D 側（SoccerLife.Adv.AdvLiveStand）が起動時に AvatarPhotos.Live へ登録する。</summary>
    public interface ILiveStand
    {
        /// <summary>今見せる人の絵。画面に出ている間、毎コマ呼ぶ。人が替わったら付け替える。用意できなければ null（写真を使う）。
        /// staff が false なら look の名前・性別・クラブだけを使う。low＝調子が悪いか、けが中。</summary>
        Texture Show(string id, StaffLook look, bool staff, bool low, int pixelHeight);

        /// <summary>絵を描く枠。area は写真の立ち絵の枠（SheetWidth×SheetHeight と同じ比率）。余白の分だけ広く、体の大きさと足元は写真と同じになる。</summary>
        Rect Area(Rect area);

        /// <summary>次に見せるとき、同じ人でも「選んだときの動き」から始める。</summary>
        void Restart();

        /// <summary>口を約 1.5 秒動かす。</summary>
        void Talk();

        /// <summary>タップしたときの動きを順番に 1 つ。動いている間は何もしない。</summary>
        void Tap();
    }

    /// <summary>スタッフの見た目。髪型は名前から、服と髪の色は 2D の絵と同じ決め方。</summary>
    public struct StaffLook
    {
        public string Name;
        public bool Male;
        public int EmblemIndex;     // スーツのときは、クラブの 1 色目がネクタイの色になる
        public Color32 Hair;
        public bool Suit;           // false なら現場のスタッフのジャージ（クラブの色）
        public Color32 SuitColor;
        public Color32 ShoeColor;
    }

    /// <summary>選手の顔と立ち絵を、3D のキャラの写真で出す。設定が 2D のときや、用意が無いときは使わない（今までの 2D の絵のまま）。</summary>
    public static class AvatarPhotos
    {
        /// <summary>メイン画面を 3D で見せるか（表示の設定）。初めは 3D。</summary>
        public const string MainView3DPrefKey = "main_view_3d";

        const string MeetingRoom2D = "MainScreen/bg_meeting_room";
        const string MeetingRoom3D = "MainScreen/bg_meeting_room_3d";
        const int GreyHairAge = 55;     // この年齢から髪を灰色にする
        static readonly Color32 GreyHair = new Color32(0x8E, 0x90, 0x96, 255);

        const int BustSize = 256;
        const int BustCacheMax = 80;    // 256×256 の絵 80 枚で約 20MB
        const int BustsPerFrame = 2;    // 1 コマに撮る数。一覧を開いた瞬間に止まらないようにする

        const int LowCondition = 40;    // 調子がこれより低い選手は、動く姿で肩を落とす

        public static IPortraitStudio Studio;
        public static ILiveStand Live;

        static readonly Dictionary<string, Texture2D> Busts = new Dictionary<string, Texture2D>();
        static readonly List<string> BustOrder = new List<string>(); // 前ほど、使っていない時間が長い
        static int _bustFrame = -1;
        static int _bustCount;
        static Texture2D _meetingRoom;
        static string _meetingRoomPath;

        public static bool WantsMain3D()
        {
            return PlayerPrefs.GetInt(MainView3DPrefKey, 1) != 0;
        }

        /// <summary>クラブハウス・会話などで写真を使うか。</summary>
        public static bool Enabled { get { return Studio != null && WantsMain3D(); } }

        /// <summary>試合の中継・テロップ・試合後の画面で写真を使うか（試合画面の設定に合わせる）。</summary>
        public static bool EnabledInMatch { get { return Studio != null && MatchScreenView.Wants3D(); } }

        /// <summary>
        /// 立ち絵。撮れなければ null。talkFace（会話の画面）なら口を開いた絵も撮り、AvatarLibrary.Face で交互に出せるようにする。
        /// talkFace または keepSize が true のときは、ウサ耳や帽子があっても全員を同じ大きさで撮る。絵が枠より上に長くなるので、StandArea で広げた枠に描く。
        /// </summary>
        public static Texture2D Stand(string name, Gender gender, int emblemIndex, int pixelHeight, bool talkFace, bool keepSize = false, string expression = null)
        {
            if (Studio == null || string.IsNullOrEmpty(name)) return null;
            bool male = gender == Gender.Male;
            bool uniformSize = talkFace || keepSize;
            var stand = Studio.Stand(name, male, emblemIndex, pixelHeight, false, uniformSize, false, expression);
            if (stand != null && talkFace)
            {
                AvatarLibrary.RegisterTalkFace(stand, Studio.Stand(name, male, emblemIndex, pixelHeight, true, true, false, expression));
                AvatarLibrary.RegisterBlinkFace(stand, Studio.Stand(name, male, emblemIndex, pixelHeight, false, true, true, expression));
            }
            return stand;
        }

        /// <summary>キャラの詳細で、動く姿を使うか。2D の設定のときは使わない。</summary>
        public static bool LiveEnabled { get { return Live != null && Enabled; } }

        /// <summary>動く全身の姿（選手）。使えなければ null（呼んだ側で写真を使う）。</summary>
        public static Texture LiveStand(Player player, int emblemIndex, int pixelHeight)
        {
            if (!LiveEnabled || player == null) return null;
            var look = new StaffLook { Name = player.Name ?? "", Male = player.Gender == Gender.Male, EmblemIndex = emblemIndex };
            return Live.Show(player.Id, look, false, player.Condition < LowCondition || player.InjuryDays > 0, pixelHeight);
        }

        /// <summary>動く全身の姿（スタッフ・フロント）。使えなければ null（呼んだ側で写真を使う）。</summary>
        public static Texture LiveStand(StaffMember staff, int emblemIndex, int pixelHeight)
        {
            if (!LiveEnabled || staff == null) return null;
            return Live.Show(staff.Id, LookOf(staff, emblemIndex, AvatarLibrary.OutfitOf(staff)), true, false, pixelHeight);
        }

        public static void RestartLive()
        {
            if (Live != null) Live.Restart();
        }

        public static void TalkLive()
        {
            if (LiveEnabled) Live.Talk();
        }

        /// <summary>立ち絵を描く枠。絵が上に長いとき（ウサ耳など）は、足元と幅はそのままで、上へ広げる。ふつうの絵なら area のまま。</summary>
        public static Rect StandArea(Rect area, Texture2D stand)
        {
            float tall = StandTall(stand);
            if (tall <= 1f) return area;
            float height = area.height * tall;
            return new Rect(area.x, area.yMax - height, area.width, height);
        }

        const float TalkStandHeight = 764f;
        const float TalkStandBottom = 936f;

        /// <summary>会話の画面で 3D の写真を描く枠。2D 用の枠（sheet）と横の中心をそろえ、高さ 764・下端 936 に上げて胸元を窓の上に出す。</summary>
        public static Rect TalkStandRect(Rect sheet)
        {
            float width = TalkStandHeight * AvatarLibrary.SheetWidth / AvatarLibrary.SheetHeight;
            return new Rect(sheet.center.x - width * 0.5f, TalkStandBottom - TalkStandHeight, width, TalkStandHeight);
        }

        /// <summary>立ち絵の縦の長さが、いつもの枠（SheetWidth×SheetHeight）の何倍か。1 以上。</summary>
        public static float StandTall(Texture2D stand)
        {
            if (stand == null || stand.width <= 0) return 1f;
            float tall = stand.height * (float)AvatarLibrary.SheetWidth / (stand.width * (float)AvatarLibrary.SheetHeight);
            return tall > 1.01f ? tall : 1f; // 端数の丸めは無視する
        }

        /// <summary>会議室の背景。3D の写真を使うときは 3D の部屋、使わないときは今までの絵。</summary>
        public static Texture2D MeetingRoomBackground()
        {
            string path = Enabled ? MeetingRoom3D : MeetingRoom2D;
            if (_meetingRoom != null && _meetingRoomPath == path) return _meetingRoom;
            _meetingRoomPath = path;
            _meetingRoom = Resources.Load<Texture2D>(path);
            if (_meetingRoom == null) _meetingRoom = Resources.Load<Texture2D>(MeetingRoom2D);
            return _meetingRoom;
        }

        /// <summary>スタッフの見た目。写真も劇も、この決め方を使う。</summary>
        public static StaffLook LookOf(StaffMember staff, int emblemIndex, AvatarOutfit outfit)
        {
            return new StaffLook
            {
                Name = staff.Name ?? "",
                Male = staff.Gender == Gender.Male,
                EmblemIndex = emblemIndex,
                Hair = staff.Age >= GreyHairAge ? GreyHair : AvatarLibrary.NaturalHair(staff.Id),
                Suit = outfit == AvatarOutfit.Suit,
                SuitColor = AvatarLibrary.SuitColor(staff.Id),
                ShoeColor = AvatarLibrary.SuitShoeColor(staff.Id),
            };
        }

        /// <summary>スタッフの立ち絵。撮れなければ null（呼んだ側で 2D の絵を使う）。keepSize が true なら装飾や髪が高くても体の大きさをそろえて撮る。</summary>
        public static Texture2D Stand(StaffMember staff, int emblemIndex, int pixelHeight, AvatarOutfit outfit, bool talkFace, bool keepSize = false, string expression = null)
        {
            if (Studio == null || staff == null) return null;
            var look = LookOf(staff, emblemIndex, outfit);
            bool uniformSize = talkFace || keepSize;
            var stand = Studio.StaffStand(look, pixelHeight, false, uniformSize, false, expression);
            if (stand != null && talkFace)
            {
                AvatarLibrary.RegisterTalkFace(stand, Studio.StaffStand(look, pixelHeight, true, true, false, expression));
                AvatarLibrary.RegisterBlinkFace(stand, Studio.StaffStand(look, pixelHeight, false, true, true, expression));
            }
            return stand;
        }

        /// <summary>スタッフの顔の絵（正方形）。選手の Bust と同じく使い回すので、呼んだ側で Destroy しない。</summary>
        public static Texture2D Bust(StaffMember staff, Club club)
        {
            if (Studio == null || staff == null || club == null) return null;
            var outfit = AvatarLibrary.OutfitOf(staff);
            string key = "staff:" + staff.Id + ":" + (staff.Name ?? "") + ":" + club.EmblemIndex + ":" + (int)outfit + (staff.Age >= GreyHairAge ? ":g" : "");
            var texture = FindBust(key);
            if (texture != null || !TakeBustTurn()) return texture;
            return KeepBust(key, Studio.StaffBust(LookOf(staff, club.EmblemIndex, outfit), BustSize));
        }

        /// <summary>
        /// 顔の絵（正方形）。同じ人は撮り直さず使い回すので、呼んだ側で Destroy しない。
        /// 1 コマに撮る数を決めてあるので、まだ撮れていない間は null（枠だけを描いて、次のコマを待つ）。
        /// </summary>
        public static Texture2D Bust(Player player, Club club, bool swapColors = false)
        {
            if (Studio == null || player == null || club == null) return null;
            string key = (player.Name ?? "") + ":" + (int)player.Gender + ":" + club.EmblemIndex + (swapColors ? ":s" : "");
            var texture = FindBust(key);
            if (texture != null || !TakeBustTurn()) return texture;
            return KeepBust(key, Studio.Bust(player.Name ?? "", player.Gender == Gender.Male, club.EmblemIndex, swapColors, BustSize));
        }

        static Texture2D FindBust(string key)
        {
            Texture2D texture;
            if (!Busts.TryGetValue(key, out texture) || texture == null) return null;
            if (BustOrder[BustOrder.Count - 1] != key)
            {
                BustOrder.Remove(key);
                BustOrder.Add(key);
            }

            return texture;
        }

        /// <summary>このコマで、もう 1 枚撮ってよいか。よければ 1 枚分を数える。</summary>
        static bool TakeBustTurn()
        {
            if (_bustFrame != UnityEngine.Time.frameCount)
            {
                _bustFrame = UnityEngine.Time.frameCount;
                _bustCount = 0;
            }

            if (_bustCount >= BustsPerFrame) return false;
            _bustCount++;
            return true;
        }

        static Texture2D KeepBust(string key, Texture2D texture)
        {
            if (texture == null) return null;
            BustOrder.Remove(key);
            BustOrder.Add(key);
            Busts[key] = texture;
            while (BustOrder.Count > BustCacheMax)
            {
                Texture2D old;
                if (Busts.TryGetValue(BustOrder[0], out old) && old != null) Object.Destroy(old);
                Busts.Remove(BustOrder[0]);
                BustOrder.RemoveAt(0);
            }

            return texture;
        }

        /// <summary>顔の絵を枠いっぱいに描く。まだ撮れていなければ何も描かない。</summary>
        public static void DrawBust(Rect area, Player player, Club club, float alpha = 1f, bool swapColors = false)
        {
            DrawBust(area, Bust(player, club, swapColors), alpha);
        }

        public static void DrawBust(Rect area, StaffMember staff, Club club, float alpha = 1f)
        {
            DrawBust(area, Bust(staff, club), alpha);
        }

        static void DrawBust(Rect area, Texture2D texture, float alpha)
        {
            if (texture == null) return;
            // 横長・縦長の枠では、幅と高さの小さいほうに合わせて下にそろえる
            float size = Mathf.Min(area.width, area.height);
            var color = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(area.center.x - size * 0.5f, area.yMax - size, size, size), texture, ScaleMode.StretchToFill, true);
            GUI.color = color;
        }
    }
}
