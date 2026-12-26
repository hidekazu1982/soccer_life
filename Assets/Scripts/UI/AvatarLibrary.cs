using System;
using System.Collections.Generic;
using SoccerClub.Data;
using SoccerClub.World;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>クラブのユニフォーム配色。1st シャツ、2nd パンツ、3rd ソックス。</summary>
    public readonly struct UniformKit
    {
        public readonly Color32 First;
        public readonly Color32 Second;
        public readonly Color32 Third;

        public UniformKit(Color32 first, Color32 second, Color32 third)
        {
            First = first;
            Second = second;
            Third = third;
        }
    }

    /// <summary>服装。選手とスタッフ（監督、コーチなど）はユニフォーム、フロントはスーツ。</summary>
    public enum AvatarOutfit
    {
        Uniform,
        Suit
    }

    /// <summary>
    /// Figma の character3 の部品を重ねて、1人分の待機・歩きテクスチャを作る。
    /// 部品は Resources/Character3。配置は layout.csv（Figma の 2048 キャンバスを 0.5 倍して切り抜いた座標）。
    /// 重ね順は Figma と同じ: 頭（肌、髪色、線）→ 体（肌、4th、3rd、2nd、1st、線）→ 口 → 目。
    /// 頭は front_head_01〜 の髪型ごとに head_NN_skin / head_NN_hair / head_NN_line を持ち、ID から 1 つ選ぶ。
    /// スーツは Figma の character_suit（suit_front_NN_*）。1st スーツ、2nd シャツ、3rd ネクタイ、4th 靴。
    /// 横歩きは Figma の suit_side_walk（suit_side_NN_*）。待機はまだ無いので suit_stand（無ければ前歩きの 1 コマ目）で代用する。
    /// </summary>
    public sealed class AvatarLibrary
    {
        /// <summary>髪型が左右にはみ出すので、体の幅 BodyWidth の左右に 70 ずつ足してある。</summary>
        public const int SheetWidth = 811;
        public const int SheetHeight = 999;

        /// <summary>体（顔と胴）が収まる幅。シート中央に置く。枠に合わせて描く画面はこの幅で見た目を揃える。</summary>
        public const int BodyWidth = 671;

        /// <summary>シート幅に対する体の幅の割合。</summary>
        public const float BodyFraction = BodyWidth / (float)SheetWidth;
        public const int DisplayHeight = 168;
        public const int WalkFrames = 6;
        const int MaxHeads = 99;

        /// <summary>
        /// 版 1.86：顔のパーツを持たない人（古いセーブの選手、スタッフ、フロント）は、今までどおり最初の 11 種の髪型から id で選ぶ。
        /// 髪型の部品を増やしても、この人たちの髪型が変わらないようにするため。
        /// </summary>
        const int LegacyHeadCount = 11;

        /// <summary>版 1.86：id から選手を引く（顔のパーツ Player.FaceHead などを読む）。GameRunner がセッションを付けたときに入れる。</summary>
        public static Func<string, Player> FaceLookup;

        const string Folder = "Character3/";

        /// <summary>肌の色。skin_color の部品（頭と体）を塗る。ID から 1 色に決まる。</summary>
        static readonly Color32[] SkinColors =
        {
            new Color32(0xFD, 0xE7, 0xDA, 255),
            new Color32(0xF8, 0xD5, 0xC2, 255),
            new Color32(0xED, 0xB8, 0x94, 255),
            new Color32(0xD6, 0x9A, 0x6E, 255),
            new Color32(0xA8, 0x6B, 0x47, 255),
            new Color32(0x6E, 0x44, 0x30, 255)
        };

        /// <summary>color_4th（スパイク）は選手ごとに自由。ID から決まるのでいつ作り直しても同じ色。</summary>
        static readonly Color32[] SpikeColors =
        {
            new Color32(0x1A, 0x1A, 0x1A, 255),
            new Color32(0xFF, 0xFF, 0xFF, 255),
            new Color32(0xFF, 0xE0, 0x00, 255),
            new Color32(0xFF, 0x5C, 0xA8, 255),
            new Color32(0xFF, 0x8C, 0x00, 255),
            new Color32(0x7C, 0xFC, 0x00, 255),
            new Color32(0x00, 0xBF, 0xFF, 255),
            new Color32(0xE5, 0x20, 0x20, 255),
            new Color32(0xC0, 0xC0, 0xC0, 255),
            new Color32(0x20, 0x40, 0xE0, 255)
        };

        /// <summary>ポジションを持たない人物（スタッフ、フロント）の髪。黒と茶色。ID から決まる。</summary>
        static readonly Color32[] NaturalHairColors =
        {
            new Color32(0x1E, 0x1A, 0x1A, 255),
            new Color32(0x2B, 0x24, 0x22, 255),
            new Color32(0x3B, 0x2A, 0x20, 255),
            new Color32(0x4A, 0x3B, 0x36, 255),
            new Color32(0x5C, 0x3A, 0x21, 255),
            new Color32(0x7A, 0x4E, 0x2D, 255)
        };

        /// <summary>スーツと靴の色。黒、グレー、茶、紺。スーツと靴はそれぞれ ID から別に選ぶ。</summary>
        static readonly Color32[] SuitColors =
        {
            new Color32(0x1A, 0x1A, 0x1E, 255),
            new Color32(0x6B, 0x6E, 0x75, 255),
            new Color32(0x5A, 0x3E, 0x2B, 255),
            new Color32(0x1F, 0x2A, 0x44, 255)
        };

        /// <summary>シャツは白。</summary>
        static readonly Color32 ShirtColor = new Color32(0xFF, 0xFF, 0xFF, 255);

        static readonly string[] BodyFills = { "_skin", "_c4", "_c3", "_c2", "_c1" };

        Head[] _heads = new Head[0];
        Part _mouth;
        Part _eyes;
        // 目は男女で分ける。口パクの開いた口も男女別、閉じた口（mouth）は男女兼用。
        Part _eyesMale;
        Part _eyesFemale;
        Part _mouthTalkMale;
        Part _mouthTalkFemale;
        Pose _stand;
        Pose[] _front = new Pose[0];
        Pose[] _side = new Pose[0];
        Pose _suitStand;
        Pose[] _suitFront = new Pose[0];
        Pose[] _suitSide = new Pose[0];
        // 版 2.12：シュートのコマ（shoot_01〜06）。頭の位置はコマごとに shoot_NN_head でずらし、頭は体の上に描く。
        Pose[] _shoot = new Pose[0];
        // 版 1.86：FaceParts.csv の目・眉・口（部品名 → 部品）。
        readonly Dictionary<string, Part> _faceParts = new Dictionary<string, Part>();

        readonly Dictionary<int, Scaled> _scaled = new Dictionary<int, Scaled>();
        int _displayWidth;

        public bool Ready { get; private set; }

        /// <summary>版 2.12：シュートのコマがあるか。</summary>
        public bool HasShoot => _shoot.Length > 0;
        public int DisplayWidth => _displayWidth;

        public void Load()
        {
            var layout = LoadLayout();
            if (layout == null) return;
            _heads = LoadHeads(layout);
            _mouth = LoadPart(layout, "mouth", false);
            _eyes = LoadPart(layout, "eyes", false);
            _eyesMale = layout.ContainsKey("eyes_men") ? LoadPart(layout, "eyes_men", false) : null;
            _eyesFemale = layout.ContainsKey("eyes_woman") ? LoadPart(layout, "eyes_woman", false) : null;
            _mouthTalkMale = layout.ContainsKey("mouth_talk_men") ? LoadPart(layout, "mouth_talk_men", false) : null;
            _mouthTalkFemale = layout.ContainsKey("mouth_talk_woman") ? LoadPart(layout, "mouth_talk_woman", false) : null;
            LoadFaceParts(layout);
            _stand = LoadPose(layout, "stand");
            _front = LoadSeries(layout, "front_");
            _side = LoadSeries(layout, "side_");
            _suitFront = LoadSeries(layout, "suit_front_");
            _suitSide = LoadSeries(layout, "suit_side_");
            _shoot = LoadSeries(layout, "shoot_");
            _suitStand = LoadPose(layout, "suit_stand")
                         ?? (_suitFront.Length > 0 ? _suitFront[0] : null);
            if (_suitFront.Length == 0) Debug.LogWarning("character_suit の部品が無いので、フロントもユニフォームで表示する: Resources/" + Folder);
            _scaled.Clear();
            _displayWidth = WidthFor(DisplayHeight);
            Ready = _heads.Length > 0 && _stand != null && _front.Length > 0 && _side.Length > 0;
            if (!Ready) Debug.LogError("character3 の部品が足りない: Resources/" + Folder);
        }

        /// <summary>名鑑の順。emblemIndex は 1 から。シャツの色（UI の差し色にも使う）。</summary>
        public static Color32 UniformColor(int emblemIndex)
        {
            return Kit(emblemIndex).First;
        }

        /// <summary>クラブのユニフォーム 3 色。CSV で空欄の色は 2nd←1st、3rd←2nd で埋まる。</summary>
        public static UniformKit Kit(int emblemIndex)
        {
            var club = Identity(emblemIndex);
            if (club == null)
            {
                var red = new Color32(0xFF, 0x17, 0x00, 255);
                return new UniformKit(red, red, red);
            }

            var c = club.Value;
            return new UniformKit(ToColor(c.Color1st), ToColor(c.Color2nd), ToColor(c.Color3rd));
        }

        /// <summary>背番号の文字色。白か黒。</summary>
        public static Color32 NumberColor(int emblemIndex)
        {
            var club = Identity(emblemIndex);
            bool white = club == null || club.Value.NumberTextIsWhite;
            return white ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
        }

        public static Color32 SpikeColor(string id)
        {
            if (string.IsNullOrEmpty(id)) return SpikeColors[0];
            return SpikeColors[Hash(id) % SpikeColors.Length];
        }

        /// <summary>肌の色。選手もスタッフも同じ決め方。髪型や髪色とは別の種で選ぶ。</summary>
        public static Color32 SkinColor(string id)
        {
            if (string.IsNullOrEmpty(id)) return SkinColors[0];
            return SkinColors[Hash(id + "#skin") % SkinColors.Length];
        }

        /// <summary>スタッフとフロントの髪色。黒か茶色を ID から選ぶ。</summary>
        public static Color32 NaturalHair(string id)
        {
            if (string.IsNullOrEmpty(id)) return NaturalHairColors[NaturalHairColors.Length / 2];
            return NaturalHairColors[Hash(id + "#hair") % NaturalHairColors.Length];
        }

        /// <summary>
        /// 今までの髪型の番号（0 から）。スパイクの色とは別の種で選ぶので、両者は連動しない。
        /// 版 1.86：最初の LegacyHeadCount 種だけから選ぶ（髪型を増やしても変わらない）。
        /// </summary>
        int HeadIndex(string id)
        {
            int count = Math.Min(_heads.Length, LegacyHeadCount);
            if (count <= 1 || string.IsNullOrEmpty(id)) return 0;
            return Hash(id + "#head") % count;
        }

        /// <summary>版 1.86：1 人分の顔。部品が null なら今までの部品を使う。</summary>
        sealed class FaceSet
        {
            public ScaledHead Head;
            public ScaledPart Eyes;
            public ScaledPart Brows;
            public ScaledPart Mouth;
            /// <summary>開いた口なら、口パクでは今の閉じた口と交互に出す。</summary>
            public bool MouthOpen;
        }

        /// <summary>版 1.86：顔のパーツを持つ選手は FaceParts.csv の部品、持たない人は今までの顔。</summary>
        FaceSet ResolveFace(Scaled set, string id)
        {
            var face = new FaceSet { Head = set.Heads[HeadIndex(id)] };
            Player player = null;
            if (FaceLookup != null && !string.IsNullOrEmpty(id))
            {
                try
                {
                    player = FaceLookup(id);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }

            if (player == null || player.FaceHead <= 0 || player.FaceHead > set.Heads.Length) return face;
            face.Head = set.Heads[player.FaceHead - 1];
            face.Eyes = FacePart(set, FaceCatalog.KindEyes, player.FaceEyes);
            face.Brows = FacePart(set, FaceCatalog.KindBrows, player.FaceBrows);
            var mouth = FaceCatalog.Find(FaceCatalog.KindMouth, player.FaceMouth);
            face.Mouth = FacePart(set, FaceCatalog.KindMouth, player.FaceMouth);
            face.MouthOpen = mouth != null && mouth.OpenMouth && face.Mouth != null;
            return face;
        }

        static ScaledPart FacePart(Scaled set, string kind, int no)
        {
            if (no <= 0 || set.FaceParts == null) return null;
            var row = FaceCatalog.Find(kind, no);
            if (row == null || string.IsNullOrEmpty(row.File)) return null;
            ScaledPart part;
            return set.FaceParts.TryGetValue(row.File, out part) ? part : null;
        }

        void LoadFaceParts(Dictionary<string, Vector2Int> layout)
        {
            _faceParts.Clear();
            var rows = FaceCatalog.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Kind == FaceCatalog.KindHead || row.No <= 0 || string.IsNullOrEmpty(row.File)) continue;
                if (_faceParts.ContainsKey(row.File)) continue;
                var part = LoadPart(layout, row.File, false);
                if (part == null)
                {
                    Debug.LogWarning("顔のパーツが見つからない: Resources/" + Folder + row.File);
                    continue;
                }

                _faceParts[row.File] = part;
            }
        }

        static WorldFactory.ClubIdentity? Identity(int emblemIndex)
        {
            int index = emblemIndex - 1;
            if (index < 0 || index >= WorldFactory.Clubs.Length)
                return null;
            return WorldFactory.Clubs[index];
        }

        static Color32 ToColor(int rgb)
        {
            return new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
        }

        /// <summary>立ち、前歩き、横歩きのコマ。pixelHeight を省くとグラウンド用の高さ（DisplayHeight）。</summary>
        /// <summary>outfit が Suit なら、kit はネクタイの色（クラブの 1st）にだけ使う。</summary>
        public AvatarFrames Create(string id, UniformKit kit, Color32 hairColor, int pixelHeight = 0, AvatarOutfit outfit = AvatarOutfit.Uniform, SoccerClub.Core.Gender? gender = null)
        {
            if (!Ready || string.IsNullOrEmpty(id)) return null;
            var set = ScaledFor(pixelHeight > 0 ? pixelHeight : DisplayHeight);
            bool suit = UsesSuit(outfit);
            var colors = suit ? SuitColorsFor(id, kit, hairColor) : Colors(id, kit, hairColor);
            var head = ResolveFace(set, id);
            var sex = gender ?? PlayerTraits.GenderForId(id);
            var front = suit ? set.SuitFront : set.Front;
            var standPose = suit ? set.SuitStand : set.Stand;
            var frames = new AvatarFrames
            {
                Stand = Compose(set, head, standPose, colors, false, sex, false),
                // 吹き出しを出して立ち止まっているあいだ、Stand と交互に出す口パクのコマ。
                StandTalk = Compose(set, head, standPose, colors, false, sex, true),
                WalkFront = new Texture2D[front.Length]
            };
            for (int i = 0; i < front.Length; i++)
                frames.WalkFront[i] = Compose(set, head, front[i], colors, false, sex, false);
            var side = suit ? set.SuitSide : set.Side;
            if (side.Length == 0)
            {
                // 横歩きの部品が無いときは、前歩きのコマを横移動にも使う（同じテクスチャを共有する）。
                frames.WalkSide = frames.WalkFront;
                return frames;
            }

            frames.WalkSide = new Texture2D[side.Length];
            for (int i = 0; i < side.Length; i++)
                frames.WalkSide[i] = Compose(set, head, side[i], colors, false, sex, false);
            return frames;
        }

        /// <summary>
        /// 版 2.12：シュートのコマ（ユニフォームだけ）。横歩きと同じく左向き。部品が無ければ null。
        /// 歩きより重いので、Create とは別に、シュートを打つ人の分だけ作る。
        /// </summary>
        public Texture2D[] CreateShoot(string id, UniformKit kit, Color32 hairColor, int pixelHeight = 0, SoccerClub.Core.Gender? gender = null)
        {
            if (!Ready || string.IsNullOrEmpty(id) || _shoot.Length == 0) return null;
            var set = ScaledFor(pixelHeight > 0 ? pixelHeight : DisplayHeight);
            var colors = Colors(id, kit, hairColor);
            var head = ResolveFace(set, id);
            var sex = gender ?? PlayerTraits.GenderForId(id);
            var frames = new Texture2D[set.Shoot.Length];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Compose(set, head, set.Shoot[i], colors, false, sex, false);
            return frames;
        }

        /// <summary>待機ポーズ 1 枚。読み取り可能なテクスチャで返す。pixelHeight が 0 なら DisplayHeight。</summary>
        /// <summary>
        /// talkFace が true なら、口を開いたコマも作って覚えておく。描くときに Face(texture, talking) で交互に出す。
        /// 口を開いたコマは、元のテクスチャを Destroy したあと自動で捨てる。
        /// </summary>
        /// gender を省くと id から決める（選手・スタッフの性別と同じ決め方）。
        public Texture2D CreateStand(string id, UniformKit kit, Color32 hairColor, int pixelHeight = 0, AvatarOutfit outfit = AvatarOutfit.Uniform, bool talkFace = false, SoccerClub.Core.Gender? gender = null)
        {
            if (!Ready || string.IsNullOrEmpty(id)) return null;
            var set = ScaledFor(pixelHeight > 0 ? pixelHeight : DisplayHeight);
            bool suit = UsesSuit(outfit);
            var head = ResolveFace(set, id);
            var pose = suit ? set.SuitStand : set.Stand;
            var colors = suit ? SuitColorsFor(id, kit, hairColor) : Colors(id, kit, hairColor);
            var sex = gender ?? PlayerTraits.GenderForId(id);
            var stand = Compose(set, head, pose, colors, true, sex, false);
            if (talkFace && stand != null)
                RegisterTalkFace(stand, Compose(set, head, pose, colors, false, sex, true));
            return stand;
        }

        // ---- 口パク。閉じた口（いつもの絵）と開いた口を 0.15 秒ごとに入れ替える。

        const float MouthFlapSeconds = 0.15f;
        const float BlinkSlotSeconds = 3.0f;
        const float BlinkDurationSeconds = 0.13f;

        struct BlinkEntry
        {
            public Texture2D Texture;
            public uint Seed;
        }

        static readonly Dictionary<Texture2D, Texture2D> TalkFaces = new Dictionary<Texture2D, Texture2D>();
        static readonly Dictionary<Texture2D, BlinkEntry> BlinkFaces = new Dictionary<Texture2D, BlinkEntry>();
        static readonly List<Texture2D> DeadFaces = new List<Texture2D>();
        static int _faceCalls;
        static uint _blinkSeq;

        /// <summary>いま口を開いているか。話している人はみんな同じ間合いで口パクする。</summary>
        public static bool MouthOpen => ((int)(UnityEngine.Time.unscaledTime / MouthFlapSeconds) & 1) == 1;

        static bool IsBlinkingAt(uint seed, float unscaledTime)
        {
            float shifted = unscaledTime + (seed % 1000u) * 0.0031f;
            int cycle = Mathf.FloorToInt(shifted / BlinkSlotSeconds);
            float local = shifted - cycle * BlinkSlotSeconds;
            uint h = seed ^ (uint)(cycle * 747796405);
            unchecked
            {
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
            }
            // 各 3 秒スロット内の [0.5, 1.5] で開始 → 連続するまばたきの間隔は必ず 2.0〜4.0 秒
            float trigger = 0.5f + (h % 1000u) * 0.001f;
            return local >= trigger && local < trigger + BlinkDurationSeconds;
        }

        /// <summary>話しているあいだは口を開いたコマと交互に返し、まばたきの間は目を閉じたコマを返す。登録が無ければそのまま返す。</summary>
        public static Texture2D Face(Texture2D stand, bool talking)
        {
            if (++_faceCalls >= 600)
            {
                _faceCalls = 0;
                PruneTalkFaces();
            }

            if (stand == null) return null;
            BlinkEntry blink;
            if (BlinkFaces.TryGetValue(stand, out blink) && blink.Texture != null && IsBlinkingAt(blink.Seed, UnityEngine.Time.unscaledTime))
                return blink.Texture;

            if (!talking || !MouthOpen) return stand;
            Texture2D open;
            return TalkFaces.TryGetValue(stand, out open) && open != null ? open : stand;
        }

        /// <summary>立ち絵に、口を開いたコマを組にして覚える（3D の写真も AvatarPhotos から使う）。</summary>
        internal static void RegisterTalkFace(Texture2D stand, Texture2D open)
        {
            PruneTalkFaces();
            if (open == null) return;
            TalkFaces[stand] = open;
        }

        /// <summary>立ち絵に、目を閉じたコマを組にして覚える（3D の写真用）。元の絵が消えたら一緒に捨てる。</summary>
        internal static void RegisterBlinkFace(Texture2D stand, Texture2D blink)
        {
            PruneTalkFaces();
            if (stand == null || blink == null) return;
            uint seed = unchecked(++_blinkSeq * 2654435761u);
            BlinkFaces[stand] = new BlinkEntry { Texture = blink, Seed = seed };
        }

        /// <summary>元の立ち絵が Destroy されたものを探して、口を開いたコマ・目を閉じたコマも捨てる。</summary>
        static void PruneTalkFaces()
        {
            DeadFaces.Clear();
            foreach (var pair in TalkFaces)
            {
                if (pair.Key == null) DeadFaces.Add(pair.Key);
            }

            for (int i = 0; i < DeadFaces.Count; i++)
            {
                Texture2D open;
                if (TalkFaces.TryGetValue(DeadFaces[i], out open) && open != null)
                    UnityEngine.Object.Destroy(open);
                TalkFaces.Remove(DeadFaces[i]);
            }

            DeadFaces.Clear();
            foreach (var pair in BlinkFaces)
            {
                if (pair.Key == null) DeadFaces.Add(pair.Key);
            }

            for (int i = 0; i < DeadFaces.Count; i++)
            {
                BlinkEntry blink;
                if (BlinkFaces.TryGetValue(DeadFaces[i], out blink) && blink.Texture != null)
                    UnityEngine.Object.Destroy(blink.Texture);
                BlinkFaces.Remove(DeadFaces[i]);
            }
        }

        /// <summary>スタッフの服装。フロント（秘書、GM、各部）はスーツ、監督やコーチはユニフォーム。</summary>
        public static AvatarOutfit OutfitOf(StaffMember staff)
        {
            return staff != null && staff.IsFrontOffice ? AvatarOutfit.Suit : AvatarOutfit.Uniform;
        }

        bool UsesSuit(AvatarOutfit outfit)
        {
            return outfit == AvatarOutfit.Suit && _suitStand != null && _suitFront.Length > 0;
        }

        public static void Destroy(AvatarFrames frames)
        {
            if (frames == null) return;
            DestroyTexture(frames.Stand);
            DestroyTexture(frames.StandTalk);
            DestroyAll(frames.WalkFront);
            // スーツは横歩きに前歩きのコマを共有しているので、二重に消さない。
            if (frames.WalkSide != frames.WalkFront) DestroyAll(frames.WalkSide);
        }

        /// <summary>スーツの塗り。BodyFills と同じ並び: 肌、4th 靴、3rd ネクタイ（クラブの 1st）、2nd シャツ、1st スーツ。最後は髪。</summary>
        /// <summary>スーツの色。ID から決まる（3D の写真でも同じ色を使う）。</summary>
        public static Color32 SuitColor(string id)
        {
            return SuitColors[Hash((id ?? "") + "#suit") % SuitColors.Length];
        }

        /// <summary>スーツのときの靴の色。ID から決まる。</summary>
        public static Color32 SuitShoeColor(string id)
        {
            return SuitColors[Hash((id ?? "") + "#shoes") % SuitColors.Length];
        }

        static Color32[] SuitColorsFor(string id, UniformKit kit, Color32 hair)
        {
            return new[]
            {
                SkinColor(id),
                SuitShoeColor(id),
                kit.First,
                ShirtColor,
                SuitColor(id),
                hair
            };
        }

        static Color32[] Colors(string id, UniformKit kit, Color32 hair)
        {
            // 体の塗り順 BodyFills と同じ並び: 肌、4th、3rd、2nd、1st。最後は髪。
            return new[] { SkinColor(id), SpikeColor(id), kit.Third, kit.Second, kit.First, hair };
        }

        Texture2D Compose(Scaled set, FaceSet face, ScaledPose pose, Color32[] colors, bool readable, SoccerClub.Core.Gender gender, bool talking)
        {
            if (pose == null) return null;
            int dw = set.Width;
            int dh = set.Height;
            var buf = new Color32[dw * dh];
            var head = face != null ? face.Head : null;
            // 版 2.12：シュートのコマは頭をずらし、体の上に描く（元の絵の横顔を消した首元を頭で隠す）。
            int ox = pose.HeadX;
            int oy = pose.HeadY;
            if (!pose.HeadOnTop) DrawHead(head, face, colors, buf, dw, dh, ox, oy);
            for (int i = 0; i < pose.Fills.Length; i++)
                BlitMask(pose.Fills[i], colors[i], buf, dw, dh);
            BlitLine(pose.Line, buf, dw, dh);
            if (pose.HeadOnTop) DrawHead(head, face, colors, buf, dw, dh, ox, oy);
            bool female = gender == SoccerClub.Core.Gender.Female;
            var talkMouth = female ? set.MouthTalkFemale : set.MouthTalkMale;
            var mouth = face != null && face.Mouth != null ? face.Mouth : set.Mouth;
            if (talking)
            {
                // 版 1.86：開いた口（歯を見せて笑うなど）は今の閉じた口と、閉じた口は口パク用の口と交互に出す。
                if (face != null && face.MouthOpen) mouth = set.Mouth ?? mouth;
                else if (talkMouth != null) mouth = talkMouth;
            }

            BlitLine(mouth, buf, dw, dh, ox, oy);
            var eyes = face != null && face.Eyes != null ? face.Eyes : (female ? set.EyesFemale : set.EyesMale);
            BlitLine(eyes ?? set.Eyes, buf, dw, dh, ox, oy);

            var raw = new Color32[buf.Length];
            for (int y = 0; y < dh; y++)
                Array.Copy(buf, y * dw, raw, (dh - 1 - y) * dw, dw);

            var tex = new Texture2D(dw, dh, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixels32(raw);
            tex.Apply(false, !readable);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        static void DrawHead(ScaledHead head, FaceSet face, Color32[] colors, Color32[] buf, int dw, int dh, int ox, int oy)
        {
            if (head == null) return;
            BlitMask(head.Skin, colors[0], buf, dw, dh, ox, oy);
            // 版 1.86：眉は髪の下に描く（前髪が眉を隠す）。
            if (face.Brows != null) BlitLine(face.Brows, buf, dw, dh, ox, oy);
            BlitMask(head.Hair, colors[5], buf, dw, dh, ox, oy);
            BlitLine(head.Line, buf, dw, dh, ox, oy);
        }

        static void BlitMask(ScaledPart part, Color32 tint, Color32[] buf, int dw, int dh, int ox = 0, int oy = 0)
        {
            if (part == null) return;
            for (int y = 0; y < part.H; y++)
            {
                int ty = part.Y + oy + y;
                if ((uint)ty >= (uint)dh) continue;
                int dst = ty * dw + part.X + ox;
                int src = y * part.W;
                for (int x = 0; x < part.W; x++)
                {
                    if ((uint)(part.X + ox + x) >= (uint)dw) continue;
                    byte a = part.Alpha[src + x];
                    if (a == 0) continue;
                    Blend(ref buf[dst + x], new Color32(tint.r, tint.g, tint.b, a));
                }
            }
        }

        static void BlitLine(ScaledPart part, Color32[] buf, int dw, int dh, int ox = 0, int oy = 0)
        {
            if (part == null) return;
            for (int y = 0; y < part.H; y++)
            {
                int ty = part.Y + oy + y;
                if ((uint)ty >= (uint)dh) continue;
                int dst = ty * dw + part.X + ox;
                int src = y * part.W;
                for (int x = 0; x < part.W; x++)
                {
                    if ((uint)(part.X + ox + x) >= (uint)dw) continue;
                    var c = part.Rgba[src + x];
                    if (c.a == 0) continue;
                    Blend(ref buf[dst + x], c);
                }
            }
        }

        static void Blend(ref Color32 dst, Color32 src)
        {
            if (src.a == 255 || dst.a == 0)
            {
                dst = src;
                return;
            }

            int sa = src.a;
            int da = dst.a * (255 - sa) / 255;
            int oa = sa + da;
            if (oa <= 0) return;
            dst.r = (byte)((src.r * sa + dst.r * da) / oa);
            dst.g = (byte)((src.g * sa + dst.g * da) / oa);
            dst.b = (byte)((src.b * sa + dst.b * da) / oa);
            dst.a = (byte)oa;
        }

        // ---- 表示サイズごとの縮小済み部品 ----

        static int WidthFor(int height)
        {
            return Mathf.Max(1, Mathf.RoundToInt(SheetWidth * (height / (float)SheetHeight)));
        }

        Scaled ScaledFor(int height)
        {
            // Resampler は縮小専用（元の画素を束ねる）。拡大すると隙間が空くので、元の高さで止める。
            // 大きく見せたいときは、この高さで作って描画時に引き伸ばす。
            height = Mathf.Clamp(height, 1, SheetHeight);
            Scaled set;
            if (_scaled.TryGetValue(height, out set)) return set;
            int width = WidthFor(height);
            var map = new Resampler(width, height);
            set = new Scaled
            {
                Width = width,
                Height = height,
                Heads = map.Scale(_heads),
                Mouth = map.Scale(_mouth),
                Eyes = map.Scale(_eyes),
                EyesMale = map.Scale(_eyesMale),
                EyesFemale = map.Scale(_eyesFemale),
                MouthTalkMale = map.Scale(_mouthTalkMale),
                MouthTalkFemale = map.Scale(_mouthTalkFemale),
                FaceParts = map.Scale(_faceParts),
                Stand = map.Scale(_stand),
                Front = map.Scale(_front),
                Side = map.Scale(_side),
                SuitStand = map.Scale(_suitStand),
                SuitFront = map.Scale(_suitFront),
                SuitSide = map.Scale(_suitSide),
                Shoot = map.Scale(_shoot)
            };
            _scaled[height] = set;
            return set;
        }

        /// <summary>
        /// シート座標の面積平均で縮小する。どの部品もシート全体の同じ格子に落とすので、塗りと線がずれない。
        /// </summary>
        sealed class Resampler
        {
            readonly int[] _colOf;
            readonly int[] _rowOf;
            readonly int[] _colCount;
            readonly int[] _rowCount;
            readonly int _width;
            readonly int _height;

            public Resampler(int width, int height)
            {
                _width = width;
                _height = height;
                _colOf = Bins(SheetWidth, width, out _colCount);
                _rowOf = Bins(SheetHeight, height, out _rowCount);
            }

            static int[] Bins(int source, int target, out int[] count)
            {
                var of = new int[source];
                count = new int[target];
                for (int i = 0; i < source; i++)
                {
                    int b = Mathf.Min(target - 1, (int)((long)i * target / source));
                    of[i] = b;
                    count[b]++;
                }

                return of;
            }

            public ScaledPose[] Scale(Pose[] poses)
            {
                var list = new ScaledPose[poses.Length];
                for (int i = 0; i < poses.Length; i++)
                    list[i] = Scale(poses[i]);
                return list;
            }

            public Dictionary<string, ScaledPart> Scale(Dictionary<string, Part> parts)
            {
                var result = new Dictionary<string, ScaledPart>();
                foreach (var pair in parts)
                {
                    var scaled = Scale(pair.Value);
                    if (scaled != null) result[pair.Key] = scaled;
                }

                return result;
            }

            public ScaledHead[] Scale(Head[] heads)
            {
                var list = new ScaledHead[heads.Length];
                for (int i = 0; i < heads.Length; i++)
                {
                    var head = heads[i];
                    list[i] = new ScaledHead { Skin = Scale(head.Skin), Hair = Scale(head.Hair), Line = Scale(head.Line) };
                }

                return list;
            }

            public ScaledPose Scale(Pose pose)
            {
                if (pose == null) return null;
                var fills = new ScaledPart[pose.Fills.Length];
                for (int i = 0; i < fills.Length; i++)
                    fills[i] = Scale(pose.Fills[i]);
                return new ScaledPose
                {
                    Fills = fills,
                    Line = Scale(pose.Line),
                    HeadX = Mathf.RoundToInt(pose.HeadOffset.x * _width / (float)SheetWidth),
                    HeadY = Mathf.RoundToInt(pose.HeadOffset.y * _height / (float)SheetHeight),
                    HeadOnTop = pose.HeadOnTop
                };
            }

            public ScaledPart Scale(Part part)
            {
                if (part == null) return null;
                int bx0 = _colOf[Mathf.Clamp(part.X, 0, SheetWidth - 1)];
                int by0 = _rowOf[Mathf.Clamp(part.Y, 0, SheetHeight - 1)];
                int bx1 = _colOf[Mathf.Clamp(part.X + part.W - 1, 0, SheetWidth - 1)];
                int by1 = _rowOf[Mathf.Clamp(part.Y + part.H - 1, 0, SheetHeight - 1)];
                int w = bx1 - bx0 + 1;
                int h = by1 - by0 + 1;
                bool mask = part.Rgba == null;
                var sa = new int[w * h];
                var sr = mask ? null : new int[w * h];
                var sg = mask ? null : new int[w * h];
                var sb = mask ? null : new int[w * h];
                for (int y = 0; y < part.H; y++)
                {
                    int sy = part.Y + y;
                    if ((uint)sy >= SheetHeight) continue;
                    int row = (_rowOf[sy] - by0) * w;
                    for (int x = 0; x < part.W; x++)
                    {
                        int sx = part.X + x;
                        if ((uint)sx >= SheetWidth) continue;
                        int bin = row + _colOf[sx] - bx0;
                        int i = y * part.W + x;
                        if (mask)
                        {
                            sa[bin] += part.Alpha[i];
                        }
                        else
                        {
                            var c = part.Rgba[i];
                            sa[bin] += c.a;
                            sr[bin] += c.r * c.a;
                            sg[bin] += c.g * c.a;
                            sb[bin] += c.b * c.a;
                        }
                    }
                }

                var result = new ScaledPart { X = bx0, Y = by0, W = w, H = h };
                if (mask) result.Alpha = new byte[w * h];
                else result.Rgba = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    int ry = _rowCount[by0 + y];
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        int area = ry * _colCount[bx0 + x];
                        if (area <= 0 || sa[i] == 0) continue;
                        byte a = (byte)Mathf.Min(255, sa[i] / area);
                        if (mask)
                        {
                            result.Alpha[i] = a;
                        }
                        else
                        {
                            result.Rgba[i] = new Color32(
                                (byte)(sr[i] / sa[i]),
                                (byte)(sg[i] / sa[i]),
                                (byte)(sb[i] / sa[i]),
                                a);
                        }
                    }
                }

                return result;
            }
        }

        // ---- 読み込み ----

        static Dictionary<string, Vector2Int> LoadLayout()
        {
            var asset = Resources.Load<TextAsset>(Folder + "layout");
            if (asset == null)
            {
                Debug.LogError("character3 の layout.csv が見つからない: Resources/" + Folder);
                return null;
            }

            var map = new Dictionary<string, Vector2Int>();
            var rows = MasterCsv.Parse(asset.text);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Length < 3) continue;
                int x, y;
                if (!int.TryParse(row[1].Trim(), out x) || !int.TryParse(row[2].Trim(), out y)) continue;
                map[row[0].Trim()] = new Vector2Int(x, y);
            }

            Vector2Int sheet;
            if (map.TryGetValue("sheet", out sheet) && (sheet.x != SheetWidth || sheet.y != SheetHeight))
                Debug.LogWarning("character3 のシートサイズが AvatarLibrary の定数と違う: " + sheet);
            return map;
        }

        /// <summary>head_01_* から番号が途切れるまで読む。線画が無い番号で止める。</summary>
        static Head[] LoadHeads(Dictionary<string, Vector2Int> layout)
        {
            var list = new List<Head>();
            for (int i = 1; i <= MaxHeads; i++)
            {
                string name = "head_" + i.ToString("00");
                var line = LoadPart(layout, name + "_line", false);
                if (line == null) break;
                list.Add(new Head
                {
                    Skin = LoadPart(layout, name + "_skin", true),
                    Hair = LoadPart(layout, name + "_hair", true),
                    Line = line
                });
            }

            return list.ToArray();
        }

        static Pose[] LoadSeries(Dictionary<string, Vector2Int> layout, string prefix)
        {
            var list = new List<Pose>(WalkFrames);
            for (int i = 1; i <= WalkFrames; i++)
            {
                var pose = LoadPose(layout, prefix + i.ToString("00"));
                if (pose != null) list.Add(pose);
            }

            return list.ToArray();
        }

        static Pose LoadPose(Dictionary<string, Vector2Int> layout, string name)
        {
            var line = LoadPart(layout, name + "_line", false);
            if (line == null) return null;
            var fills = new Part[BodyFills.Length];
            for (int i = 0; i < fills.Length; i++)
                fills[i] = LoadPart(layout, name + BodyFills[i], true);
            // 版 2.12：name_head があるコマ（シュート）は、頭をその分ずらして体の上に描く。
            Vector2Int head;
            bool moved = layout.TryGetValue(name + "_head", out head);
            return new Pose { Fills = fills, Line = line, HeadOffset = moved ? head : Vector2Int.zero, HeadOnTop = moved };
        }

        static Part LoadPart(Dictionary<string, Vector2Int> layout, string name, bool mask)
        {
            Vector2Int pos;
            if (!layout.TryGetValue(name, out pos)) return null;
            var asset = Resources.Load<TextAsset>(Folder + name);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(asset.bytes))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }

            var raw = tex.GetPixels32();
            int w = tex.width;
            int h = tex.height;
            UnityEngine.Object.Destroy(tex);
            var part = new Part { X = pos.x, Y = pos.y, W = w, H = h };
            // Texture2D は下から上の並びなので、上から下に直す。
            if (mask)
            {
                part.Alpha = new byte[w * h];
                for (int y = 0; y < h; y++)
                {
                    int src = (h - 1 - y) * w;
                    int dst = y * w;
                    for (int x = 0; x < w; x++)
                        part.Alpha[dst + x] = raw[src + x].a;
                }
            }
            else
            {
                part.Rgba = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    Array.Copy(raw, (h - 1 - y) * w, part.Rgba, y * w, w);
            }

            return part;
        }

        static int Hash(string id)
        {
            unchecked
            {
                int h = 216613626;
                for (int i = 0; i < id.Length; i++)
                    h = (h ^ id[i]) * 16777619;
                return h & int.MaxValue;
            }
        }

        static void DestroyAll(Texture2D[] frames)
        {
            if (frames == null) return;
            for (int i = 0; i < frames.Length; i++)
                DestroyTexture(frames[i]);
        }

        static void DestroyTexture(Texture2D texture)
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }

        /// <summary>シート座標の部品。塗りは Alpha だけ、線と顔は Rgba。</summary>
        sealed class Part
        {
            public int X;
            public int Y;
            public int W;
            public int H;
            public byte[] Alpha;
            public Color32[] Rgba;
        }

        sealed class Head
        {
            public Part Skin;
            public Part Hair;
            public Part Line;
        }

        sealed class Pose
        {
            public Part[] Fills;
            public Part Line;
            public Vector2Int HeadOffset;
            public bool HeadOnTop;
        }

        sealed class ScaledPart
        {
            public int X;
            public int Y;
            public int W;
            public int H;
            public byte[] Alpha;
            public Color32[] Rgba;
        }

        sealed class ScaledHead
        {
            public ScaledPart Skin;
            public ScaledPart Hair;
            public ScaledPart Line;
        }

        sealed class ScaledPose
        {
            public ScaledPart[] Fills;
            public ScaledPart Line;
            public int HeadX;
            public int HeadY;
            public bool HeadOnTop;
        }

        sealed class Scaled
        {
            public int Width;
            public int Height;
            public ScaledHead[] Heads;
            public ScaledPart Mouth;
            public ScaledPart Eyes;
            public ScaledPart EyesMale;
            public ScaledPart EyesFemale;
            public ScaledPart MouthTalkMale;
            public ScaledPart MouthTalkFemale;
            public Dictionary<string, ScaledPart> FaceParts;
            public ScaledPose Stand;
            public ScaledPose[] Front;
            public ScaledPose[] Side;
            public ScaledPose SuitStand;
            public ScaledPose[] SuitFront;
            public ScaledPose[] SuitSide;
            public ScaledPose[] Shoot;
        }
    }

    public sealed class AvatarFrames
    {
        public Texture2D Stand;
        /// <summary>Stand の口を開いたコマ。立ち止まって話しているあいだ交互に出す。</summary>
        public Texture2D StandTalk;
        public Texture2D[] WalkFront;
        public Texture2D[] WalkSide;
    }
}
