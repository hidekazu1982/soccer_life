using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Competition;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Personnel;
using SoccerClub.Time;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// クラブハウスの振り分けと、メイン画面の詳細・スタジアム・試合後などが共通で使う Nc… 部品。
    /// クラブハウス本体の描画はフラットデザイン（ClubDialogView.Flat.cs / FlatFacility.cs / NewFront.cs）。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        // ---- 枠（dialog 205:2）。スタジアム・練習場・試合後はこの 1 枚の枠を使う。
        static readonly Rect NcDialog = new Rect(160f, 158f, 1600f, 800f);
        static readonly Rect NcStitch = new Rect(176f, 174f, 1568f, 768f);
        static readonly Rect NcTitlePlank = new Rect(750f, 136f, 420f, 76f);
        static readonly Rect NcClose = new Rect(1628f, 190f, 100f, 100f);
        const float NcTabY = 265f;
        const float NcTabHeight = 56f;
        const float NcHeadHeight = 56f;

        static readonly string[] NcTabLabels = { "選手", "スタッフ", "フロント", "施設" };
        static readonly ClubPage[] NcTabPages = { ClubPage.Players, ClubPage.Staff, ClubPage.Front, ClubPage.Facility };

        // ---- 色（スタジアム・練習場・試合後・クラブハウス・メイン詳細が共通で使用）。
        static readonly Color NcCream = Hex(0xFFF8E7);        // ダイアログの地、見出しの文字
        static readonly Color NcDarkBrown = Hex(0x4A2E14);    // ダイアログ・看板・閉じる・選択タブの線
        static readonly Color NcStitchColor = Hex(0xD9C08E);  // ステッチ（破線）
        static readonly Color NcPanel = Hex(0xF3E6C8);        // 詳細枠
        static readonly Color NcPanelLine = Hex(0xC9A66B);    // 詳細枠・タブ・顔の線
        static readonly Color NcRowFill = Hex(0xFBF3DF);      // 詳細の行
        static readonly Color NcRowLine = Hex(0xE2CFA5);      // 行の線、スクロールの溝
        static readonly Color NcBrown = Hex(0x8B5A2B);        // 札、スクロールのつまみ
        static readonly Color NcHeadBrown = Hex(0x6B4423);    // 一覧の見出し
        static readonly Color NcText = Hex(0x3B2A1A);         // 本文
        static readonly Color NcYellow = Hex(0xF5C542);       // 選択中、主ボタン
        static readonly Color NcListRow = Hex(0xFFFDF6);      // 一覧の行
        static readonly Color NcTabOff = Hex(0xF6EBD0);
        static readonly Color NcMaleFill = Hex(0xD6E8FA);
        static readonly Color NcMaleText = Hex(0x2F5E9E);
        static readonly Color NcFemaleFill = Hex(0xFADDE6);
        static readonly Color NcFemaleText = Hex(0xB03A68);
        static readonly Color NcDangerFill = Hex(0xF1D9C9);   // 解雇ボタン
        static readonly Color NcDangerLine = Hex(0xB5654A);
        static readonly Color NcDangerText = Hex(0x9A3F2A);
        static readonly Color NcShadowColor = new Color(0x2E / 255f, 0x1C / 255f, 0x0A / 255f, 1f);
        static readonly Color NcStaffRoleFill = Hex(0x3E8E8A);  // 詳細の役職の帯（チームスタッフ）
        static readonly Color NcFrontRoleFill = Hex(0x3D4A6B);  // 詳細の役職の帯（フロント）

        // ---- 詳細の見出しの帯
        const float NcPersonalBandWidth = 165f;

        static Texture2D _ncPlankTexture;
        static Texture2D _ncPortraitTexture;

        enum NcStaffSort
        {
            None,
            Role,
            Name,
            Age,
            Level,
            Salary
        }

        sealed class NcStaffEntry
        {
            public StaffMember Staff;
            public TeamStaffRole Role;
            public int Order;
        }

        GUIStyle _ncTitle;
        GUIStyle _ncClose;
        GUIStyle _ncCell;
        GUIStyle _ncCellLeft;
        GUIStyle _ncCellRight;
        GUIStyle _ncSmall;
        GUIStyle _ncSmallCenter;
        GUIStyle _ncSmallRight;
        GUIStyle _ncOverall;
        GUIStyle _ncHeadText;
        GUIStyle _ncPosText;
        GUIStyle _ncBold;
        Font _ncFont;

        string _ncInfoKey;
        readonly List<KeyValuePair<string, string>> _ncRelations = new List<KeyValuePair<string, string>>();

        readonly List<NcStaffEntry> _ncStaff = new List<NcStaffEntry>();
        float _ncStaffScroll;
        string _ncStaffSelectedId;
        NcStaffSort _ncStaffSort = NcStaffSort.Role;
        bool _ncStaffAsc = true;

        void DrawNewClubhouse(GameSession session, Club club, System.Action<string> setStatus)
        {
            EnsureNcStyles();
            switch (_page)
            {
                case ClubPage.Facility:
                    DrawFlatFacility(session, club);
                    break;
                case ClubPage.Staff:
                    DrawFlatStaff(session, club);
                    break;
                case ClubPage.Front:
                    DrawFlatFront(session, club, setStatus);
                    break;
                default:
                    DrawFlatPlayers(session, club);
                    break;
            }
        }

        /// <summary>
        /// 一覧のスクロールと行のタップ。ドラッグ、ホイール、つまみで動かす。
        /// ドラッグしないで離したら、その行の番号を返す（なければ -1）。
        /// </summary>
        int UpdateNcScroll(float content, int count, Rect rowsRect, Rect trackRect, float rowHeight, float rowStride, ref float scroll)
        {
            float maxScroll = Mathf.Max(0f, content - rowsRect.height);
            scroll = Mathf.Clamp(scroll, 0f, maxScroll);
            var e = Event.current;
            if (e == null) return -1;

            bool overRows = rowsRect.Contains(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 0 && overRows)
            {
                _playerPress = true;
                _playerDragging = false;
                _playerPressPos = e.mousePosition;
                _playerDragLastY = e.mousePosition.y;
            }
            else if (_playerPress && e.type == EventType.MouseDrag)
            {
                if (!_playerDragging && Mathf.Abs(e.mousePosition.y - _playerPressPos.y) > 8f)
                    _playerDragging = true;
                if (_playerDragging && maxScroll > 0.5f)
                {
                    scroll = Mathf.Clamp(scroll - (e.mousePosition.y - _playerDragLastY), 0f, maxScroll);
                    _playerDragLastY = e.mousePosition.y;
                    e.Use();
                }
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _playerPress)
            {
                bool dragged = _playerDragging;
                _playerPress = false;
                _playerDragging = false;
                int clicked = -1;
                if (!dragged && overRows)
                {
                    float local = e.mousePosition.y - rowsRect.y + scroll;
                    int index = (int)(local / rowStride);
                    if (index >= 0 && index < count && local - index * rowStride <= rowHeight)
                        clicked = index;
                }

                e.Use();
                return clicked;
            }

            if (e.type == EventType.MouseUp)
            {
                if (_playerThumbDrag) e.Use();
                _playerThumbDrag = false;
            }

            if (maxScroll <= 0.5f) return -1;

            float thumbH = NcThumbHeight(content, rowsRect, trackRect);
            float span = Mathf.Max(1f, trackRect.height - thumbH);
            float thumbY = trackRect.y + span * (scroll / maxScroll);
            // 細いバーなので、つかむ範囲は左右に広げる。
            var grab = new Rect(trackRect.x - 12f, thumbY, trackRect.width + 24f, thumbH);
            if (e.type == EventType.ScrollWheel && (overRows || grab.Contains(e.mousePosition)))
            {
                scroll = Mathf.Clamp(scroll + e.delta.y * 40f, 0f, maxScroll);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && grab.Contains(e.mousePosition))
            {
                _playerThumbDrag = true;
                _playerThumbGrab = e.mousePosition.y - thumbY;
                e.Use();
            }
            else if (_playerThumbDrag && e.type == EventType.MouseDrag)
            {
                float y = e.mousePosition.y - _playerThumbGrab;
                scroll = Mathf.Clamp01((y - trackRect.y) / span) * maxScroll;
                e.Use();
            }

            return -1;
        }

        static float NcThumbHeight(float content, Rect rowsRect, Rect trackRect)
        {
            if (content <= rowsRect.height) return trackRect.height;
            return Mathf.Clamp(trackRect.height * rowsRect.height / content, 48f, trackRect.height);
        }

        // ---- スタッフの並び替えと選択

        /// <summary>チームスタッフを役職の順（監督、ヘッドコーチ、コーチ、フィジカルコーチ、トレーナー、ドクター）に集める。空き枠も行にする。</summary>
        void CollectNcStaff(Club club)
        {
            _ncStaff.Clear();
            var team = club != null ? club.Team : null;
            if (team == null) return;
            AddNcStaff(team.Manager, TeamStaffRole.Manager);
            AddNcStaff(team.HeadCoach, TeamStaffRole.HeadCoach);
            AddNcStaffSlots(team.Coaches, TeamStaffRole.Coach);
            AddNcStaff(team.PhysicalCoach, TeamStaffRole.PhysicalCoach);
            AddNcStaffSlots(team.Trainers, TeamStaffRole.Trainer);
            AddNcStaff(team.Doctor, TeamStaffRole.Doctor);
            _ncStaff.Sort(CompareNcStaff);
        }

        void AddNcStaffSlots(StaffMember[] slots, TeamStaffRole role)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
                AddNcStaff(slots[i], role);
        }

        void AddNcStaff(StaffMember staff, TeamStaffRole role)
        {
            _ncStaff.Add(new NcStaffEntry { Staff = staff, Role = role, Order = _ncStaff.Count });
        }

        /// <summary>空き枠はいつも最後。同じ値なら役職の順。</summary>
        int CompareNcStaff(NcStaffEntry a, NcStaffEntry b)
        {
            if ((a.Staff == null) != (b.Staff == null)) return a.Staff == null ? 1 : -1;
            int compared = 0;
            if (a.Staff != null && b.Staff != null)
            {
                switch (_ncStaffSort)
                {
                    case NcStaffSort.Name:
                        compared = string.CompareOrdinal(a.Staff.Name ?? "", b.Staff.Name ?? "");
                        break;
                    case NcStaffSort.Age:
                        compared = a.Staff.Age.CompareTo(b.Staff.Age);
                        break;
                    case NcStaffSort.Level:
                        compared = a.Staff.Level.CompareTo(b.Staff.Level);
                        break;
                    case NcStaffSort.Salary:
                        compared = a.Staff.AnnualSalary.CompareTo(b.Staff.AnnualSalary);
                        break;
                }
            }

            if (compared == 0) compared = a.Order.CompareTo(b.Order);
            return _ncStaffAsc || _ncStaffSort == NcStaffSort.None ? compared : -compared;
        }

        void ToggleNcStaffSort(NcStaffSort sort)
        {
            if (_ncStaffSort == sort) _ncStaffAsc = !_ncStaffAsc;
            else
            {
                _ncStaffSort = sort;
                // 名前と役職は昇順、数値は高い順から。
                _ncStaffAsc = sort == NcStaffSort.Role || sort == NcStaffSort.Name;
            }

            _ncStaffScroll = 0f;
        }

        StaffMember SelectedNcStaff()
        {
            StaffMember first = null;
            for (int i = 0; i < _ncStaff.Count; i++)
            {
                var staff = _ncStaff[i].Staff;
                if (staff == null) continue;
                if (first == null) first = staff;
                if (staff.Id == _ncStaffSelectedId) return staff;
            }

            _ncStaffSelectedId = first != null ? first.Id : null;
            return first;
        }

        /// <summary>POS の欄の略号。</summary>
        static string NcRoleCode(TeamStaffRole role)
        {
            switch (role)
            {
                case TeamStaffRole.Manager: return "MGR";
                case TeamStaffRole.HeadCoach: return "HC";
                case TeamStaffRole.Coach: return "CO";
                case TeamStaffRole.PhysicalCoach: return "PHY";
                case TeamStaffRole.Trainer: return "TR";
                default: return "DR";
            }
        }

        static string NcStaffRoleName(TeamStaffRole role)
        {
            switch (role)
            {
                case TeamStaffRole.Manager: return "監督";
                case TeamStaffRole.HeadCoach: return "ヘッドコーチ";
                case TeamStaffRole.Coach: return "コーチ";
                case TeamStaffRole.PhysicalCoach: return "フィジカルコーチ";
                case TeamStaffRole.Trainer: return "トレーナー";
                case TeamStaffRole.Doctor: return "ドクター";
                default: return "スタッフ";
            }
        }

        static void NcStaffTraits(StaffMember staff, out string l1, out string v1, out string l2, out string v2, out string l3, out string v3)
        {
            l1 = v1 = l2 = v2 = l3 = v3 = null;
            switch (staff.TeamRole)
            {
                case TeamStaffRole.Manager:
                    l1 = "システム";
                    v1 = FormationCatalog.Get(staff.FavoriteFormation).DisplayName;
                    l2 = "タイプ";
                    v2 = NcStyleLabel(staff.FavoriteStyle);
                    l3 = "起用方針";
                    v3 = staff.LineupPriority == LineupPriority.Condition ? "調子重視" : "能力重視";
                    break;
                case TeamStaffRole.HeadCoach:
                    l1 = "担当";
                    v1 = "全員";
                    l2 = "練習";
                    v2 = "攻守・スタミナ";
                    // 版 1.82：特訓（潜在スキル）の得意グループ。コーチは担当グループがそのまま得意。
                    l3 = "特訓の得意";
                    v3 = NcGroupLabel(SkillCatalog.TrainingGroup(staff));
                    break;
                case TeamStaffRole.Coach:
                    l1 = "担当";
                    v1 = NcGroupLabel(staff.ScoutedGroup);
                    l2 = "全員";
                    v2 = NcPercent(ClubMath.CoachBonusPercent(staff.Level, false));
                    l3 = "担当の選手";
                    v3 = NcPercent(ClubMath.CoachBonusPercent(staff.Level, true));
                    break;
                case TeamStaffRole.PhysicalCoach:
                    l1 = "担当";
                    v1 = "全員";
                    l2 = "練習";
                    v2 = "スタミナ";
                    break;
                case TeamStaffRole.Trainer:
                    l1 = "回復量";
                    v1 = staff.Level.ToString(CultureInfo.InvariantCulture);
                    l2 = "回復";
                    v2 = "練習・試合後";
                    break;
                default:
                    l1 = "担当";
                    v1 = "全員";
                    l2 = "効果";
                    v2 = "怪我を減らす";
                    break;
            }
        }

        static string NcStyleLabel(PlayingStyle style)
        {
            switch (style)
            {
                case PlayingStyle.Possession: return "ポゼッション";
                case PlayingStyle.Counter: return "カウンター";
                case PlayingStyle.HighPress: return "ハイプレス";
                case PlayingStyle.Direct: return "ダイレクト";
                default: return "バランス";
            }
        }

        static string NcGroupLabel(PositionGroup group)
        {
            switch (group)
            {
                case PositionGroup.GK: return "GK";
                case PositionGroup.DF: return "DF";
                case PositionGroup.MF: return "MF";
                default: return "FW";
            }
        }

        static string NcPercent(double percent)
        {
            return "+" + percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>スタッフの立ち絵（選手と同じ切り抜き）。服は役職どおり（チームスタッフはユニフォーム）。</summary>
        Texture2D NcStaffStand(StaffMember staff, Club club)
        {
            if (staff == null || club == null) return null;
            const int StandGroup = -3;
            if (_portrait != null && _portraitId == staff.Id && _portraitEmblem == club.EmblemIndex && _portraitGroup == StandGroup)
                return _portrait;
            ReleasePortrait();
            if (!_avatars.Ready) _avatars.Load();
            if (!_avatars.Ready) return null;
            var stand = _avatars.CreateStand(staff.Id, AvatarLibrary.Kit(club.EmblemIndex), AvatarLibrary.NaturalHair(staff.Id), PortraitPixels, AvatarLibrary.OutfitOf(staff), gender: staff.Gender);
            if (stand == null) return null;
            _portrait = stand;
            _portraitId = staff.Id;
            _portraitEmblem = club.EmblemIndex;
            _portraitGroup = StandGroup;
            return _portrait;
        }

        // ---- 関係とパーソナルデータ

        /// <summary>スクロールする情報欄の 1 行。</summary>
        struct NcInfoRow
        {
            public string Label;
            public string Value;
            public float Band;
            /// <summary>吹き出しの説明を選ぶ見出し（DetailTalk.csv の info の key）と差し込む値。空なら Label と Value。</summary>
            public string TalkKey;
            public string TalkValue;
            /// <summary>行を見分ける印（同じ見出しと値の行が並ぶスキル欄のため）。</summary>
            public string Tag;
            public bool Gold;
            public bool Dim;
        }

        readonly List<NcInfoRow> _ncInfoRows = new List<NcInfoRow>();

        void AddNcInfoRow(string label, string value, float band)
        {
            _ncInfoRows.Add(new NcInfoRow { Label = label, Value = value ?? "", Band = band });
        }

        /// <summary>
        /// 版 1.82：潜在スキル・スキル・スキルの 3 行。潜在スキルは目覚めるまで「？？？」（特訓中なら残りの日数）。
        /// 空いている枠は薄い「なし」。タップすると、選手が効果を説明する。
        /// </summary>
        void AddNcSkillRows(GameSession session, Player player)
        {
            var latent = SkillCatalog.Latent(player);
            var row = new NcInfoRow { Label = "潜在スキル", Band = NcPersonalBandWidth, Gold = true, Tag = "#0" };
            if (latent == null)
            {
                row.Value = "なし";
                row.Dim = true;
                row.TalkKey = "スキルなし";
            }
            else if (player.LatentRevealed)
            {
                row.Value = latent.Name;
                row.TalkKey = "潜在スキル";
                row.TalkValue = SkillTalkValue(latent, SkillCatalog.LatentMultiplier);
            }
            else if (player.TrainingDays > 0)
            {
                row.Value = "？？？（特訓中 あと" + player.TrainingDays.ToString(CultureInfo.InvariantCulture) + "日）";
                row.TalkKey = "潜在スキル特訓中";
                row.TalkValue = player.TrainingDays.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                row.Value = "？？？";
                row.TalkKey = "潜在スキル未判明";
            }

            _ncInfoRows.Add(row);
            int epCount = 0;
            int epGoal = GameSession.ExtraPracticeSeriesGoal;
            bool inExtraPractice = session != null && session.TryGetExtraPracticeProgress(player.Id, out epCount, out epGoal);
            bool shownExtraPractice = false;
            for (int slot = 1; slot < SkillCatalog.SlotCount; slot++)
            {
                var skill = player.Skills != null && slot < player.Skills.Length ? SkillCatalog.Find(player.Skills[slot]) : null;
                bool showPractice = skill == null && inExtraPractice && !shownExtraPractice;
                if (showPractice) shownExtraPractice = true;
                var line = new NcInfoRow
                {
                    Label = "スキル",
                    Band = NcPersonalBandWidth,
                    Gold = true,
                    Tag = "#" + slot.ToString(CultureInfo.InvariantCulture),
                    Value = skill != null
                        ? skill.Name
                        : (showPractice
                            ? "居残り練習中 " + epCount.ToString(CultureInfo.InvariantCulture) + "/" + epGoal.ToString(CultureInfo.InvariantCulture)
                            : "なし"),
                    Dim = skill == null && !showPractice,
                    TalkKey = skill != null ? "スキル" : "スキルなし",
                    TalkValue = skill != null ? SkillTalkValue(skill, 1d) : null
                };
                _ncInfoRows.Add(line);
            }
        }

        /// <summary>吹き出しに差し込む「決定力は、シュートのとき SHT +7.5%」。</summary>
        static string SkillTalkValue(SkillDef skill, double scale)
        {
            return skill.Name + "は、" + SkillCatalog.EffectText(skill, scale);
        }

        /// <summary>関係の一覧を作る。夫婦・恋人・親友・友達の順。名前は所属クラブを問わず探す。</summary>
        void BuildNcRelations(GameSession session, string id)
        {
            _ncRelations.Clear();
            var relations = session != null && session.Relations != null ? session.Relations.For(id) : null;
            if (relations == null || relations.Count == 0) return;
            var people = ProfilePeople(session);
            var sorted = new List<Relationship>(relations);
            sorted.Sort((a, b) => NcStageOrder(a.Stage).CompareTo(NcStageOrder(b.Stage)));
            for (int i = 0; i < sorted.Count; i++)
            {
                var rel = sorted[i];
                if (NcStageOrder(rel.Stage) >= 4) continue;
                string otherId = rel.Other(id);
                ProfilePerson person;
                string name = otherId != null && people.TryGetValue(otherId, out person) ? person.Name : (otherId ?? "");
                _ncRelations.Add(new KeyValuePair<string, string>(StageLabel(rel.Stage), name));
            }
        }

        static int NcStageOrder(RelationStage stage)
        {
            switch (stage)
            {
                case RelationStage.Married: return 0;
                case RelationStage.Lover: return 1;
                case RelationStage.BestFriend: return 2;
                case RelationStage.Friend: return 3;
                default: return 4;
            }
        }

        // ---- 部品

        /// <summary>枠：影、ダイアログ、ステッチ、看板の見出し。</summary>
        void DrawNcFrame(string title = "クラブハウス")
        {
            UiReview.Old("木の枠の画面「" + title + "」");
            NcRound(new Rect(NcDialog.x, NcDialog.y + 10f, NcDialog.width, NcDialog.height), NcShade(0.3f), 36f);
            NcBox(NcDialog, NcCream, NcDarkBrown, 6f, 36f);
            NcDashedRect(NcStitch, NcStitchColor, 3f, 24f, 14f, 10f);

            NcRound(new Rect(NcTitlePlank.x, NcTitlePlank.y + 5f, NcTitlePlank.width, NcTitlePlank.height), NcShade(0.4f), 38f);
            GUI.DrawTexture(NcTitlePlank, NcPlankTexture(), ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 38f);
            NcOutline(NcTitlePlank, NcDarkBrown, 5f, 38f);
            GUI.Label(NcTitlePlank, title, _ncTitle);
        }

        internal static Color NcShade(float alpha)
        {
            return new Color(NcShadowColor.r, NcShadowColor.g, NcShadowColor.b, alpha);
        }

        internal static void NcRound(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        /// <summary>角ごとの丸み（左上、右上、右下、左下）。</summary>
        internal static void NcRound(Rect rect, Color color, Vector4 radii)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero, radii);
        }

        /// <summary>内側に線だけを描く。</summary>
        internal static void NcOutline(Rect rect, Color color, float width, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, width, radius);
        }

        internal static void NcBox(Rect rect, Color fill, Color line, float width, float radius)
        {
            NcRound(rect, fill, radius);
            if (width > 0f) NcOutline(rect, line, width, radius);
        }

        /// <summary>角丸の破線（ステッチ）。辺は破線、角は円弧のまま。</summary>
        internal static void NcDashedRect(Rect rect, Color color, float width, float radius, float dash, float gap)
        {
            NcDashLine(rect.x + radius, rect.xMax - radius, rect.y, true, color, width, dash, gap);
            NcDashLine(rect.x + radius, rect.xMax - radius, rect.yMax - width, true, color, width, dash, gap);
            NcDashLine(rect.y + radius, rect.yMax - radius, rect.x, false, color, width, dash, gap);
            NcDashLine(rect.y + radius, rect.yMax - radius, rect.xMax - width, false, color, width, dash, gap);
            var size = radius * 2f;
            NcCorner(new Rect(rect.x, rect.y, radius, radius), new Vector2(0f, 0f), size, color, width, radius);
            NcCorner(new Rect(rect.xMax - radius, rect.y, radius, radius), new Vector2(-radius, 0f), size, color, width, radius);
            NcCorner(new Rect(rect.x, rect.yMax - radius, radius, radius), new Vector2(0f, -radius), size, color, width, radius);
            NcCorner(new Rect(rect.xMax - radius, rect.yMax - radius, radius, radius), new Vector2(-radius, -radius), size, color, width, radius);
        }

        static void NcDashLine(float from, float to, float at, bool horizontal, Color color, float width, float dash, float gap)
        {
            for (float p = from; p < to; p += dash + gap)
            {
                float len = Mathf.Min(dash, to - p);
                var r = horizontal ? new Rect(p, at, len, width) : new Rect(at, p, width, len);
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
            }
        }

        static void NcCorner(Rect clip, Vector2 offset, float size, Color color, float width, float radius)
        {
            GUI.BeginGroup(clip);
            NcOutline(new Rect(offset.x, offset.y, size, size), color, width, radius);
            GUI.EndGroup();
        }

        /// <summary>看板の縦グラデーション（上 #A8703A → 下 #7A4A22）。</summary>
        internal static Texture2D NcPlankTexture()
        {
            if (_ncPlankTexture == null)
                _ncPlankTexture = NcGradient(new[] { Hex(0xA8703A), Hex(0x7A4A22) }, new[] { 0f, 1f });
            return _ncPlankTexture;
        }

        /// <summary>顔の背景の縦グラデーション（空色 → 薄緑 → 緑）。</summary>
        internal static Texture2D NcPortraitBackground()
        {
            if (_ncPortraitTexture == null)
                _ncPortraitTexture = NcGradient(new[] { Hex(0xBFE3F2), Hex(0xE8F5E0), Hex(0xA9D18E) }, new[] { 0f, 0.7f, 1f });
            return _ncPortraitTexture;
        }

        /// <summary>上から下へのグラデーション。Unity のテクスチャは下が 0 なので逆に詰める。</summary>
        static Texture2D NcGradient(Color[] colors, float[] stops)
        {
            const int Height = 64;
            var texture = new Texture2D(1, Height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int i = 0; i < Height; i++)
            {
                float t = i / (Height - 1f);
                Color c = colors[colors.Length - 1];
                for (int s = 0; s < stops.Length - 1; s++)
                {
                    if (t > stops[s + 1]) continue;
                    c = Color.Lerp(colors[s], colors[s + 1], Mathf.InverseLerp(stops[s], stops[s + 1], t));
                    break;
                }

                texture.SetPixel(0, Height - 1 - i, c);
            }

            texture.Apply();
            return texture;
        }

        /// <summary>文字色を変えて 1 回だけ描く。</summary>
        static void NcLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            var previous = style.normal.textColor;
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
            style.normal.textColor = previous;
        }

        /// <summary>幅に収まらないときだけ文字を小さくする。</summary>
        internal static void FitNcLabel(Rect rect, string text, GUIStyle style, int size)
        {
            int previous = style.fontSize;
            style.fontSize = size;
            var content = new GUIContent(text);
            while (style.fontSize > 12 && style.CalcSize(content).x > rect.width)
                style.fontSize -= 2;
            if (UiReview.Enabled) UiReview.Fitted(text, size, style.fontSize, style.CalcSize(content).x, rect.width);
            GUI.Label(rect, content, style);
            style.fontSize = previous;
        }

        internal static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        void EnsureNcStyles()
        {
            if (_ncCell != null && _ncFont == _font) return;
            _ncFont = _font;
            var label = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                richText = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = NcText }
            };
            // Figma は Zen Maru Gothic（Medium / Bold / Black）。手元のフォントで、Bold・Black は太字にする。
            var bold = new GUIStyle(label) { fontSize = 24, fontStyle = FontStyle.Bold };
            _ncTitle = new GUIStyle(bold) { fontSize = 40, normal = { textColor = NcCream } };
            _ncClose = new GUIStyle(bold) { fontSize = 64, normal = { textColor = NcDarkBrown } };
            _ncCell = new GUIStyle(bold);
            _ncCellLeft = new GUIStyle(bold) { alignment = TextAnchor.MiddleLeft };
            _ncCellRight = new GUIStyle(bold) { alignment = TextAnchor.MiddleRight };
            _ncBold = new GUIStyle(bold);
            _ncHeadText = new GUIStyle(bold) { normal = { textColor = NcCream } };
            _ncPosText = new GUIStyle(bold) { normal = { textColor = Color.white } };
            _ncSmall = new GUIStyle(label) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            _ncSmallCenter = new GUIStyle(label) { fontSize = 24 };
            _ncSmallRight = new GUIStyle(label) { fontSize = 24, alignment = TextAnchor.MiddleRight };
            // 総合力・LV の値（28px の太字、右寄せ。色は NcTopBox で #8B5A2B にする）。
            _ncOverall = new GUIStyle(bold) { fontSize = 28, alignment = TextAnchor.MiddleRight };
        }
    }
}
