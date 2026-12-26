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
    /// 新しいクラブハウス（Figma の main_clubhouse_design_player / main_clubhouse_design_front）。
    /// 選手・スタッフ・フロントの 3 タブを、茶色とクリーム色のデザイン（角丸、ステッチ、看板の見出し）で描く。
    /// 左が選んだ人の詳細（詳細枠 192〜760）、右が一覧（776〜1700）。文字は 24（見出し 40、✕ 64）。
    /// フロントは ClubDialogView.NewFront.cs。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        // ---- 枠（dialog 205:2）。スタジアムと試合後はこの 1 枚の枠を使う。
        static readonly Rect NcDialog = new Rect(160f, 158f, 1600f, 800f);
        static readonly Rect NcStitch = new Rect(176f, 174f, 1568f, 768f);
        static readonly Rect NcTitlePlank = new Rect(750f, 136f, 420f, 76f);
        static readonly Rect NcClose = new Rect(1628f, 190f, 100f, 100f);
        const float NcTabY = 265f;
        const float NcTabWidth = 240f;
        const float NcTabHeight = 56f;
        const float NcTabStep = 248f;

        // ---- 版 1.73：クラブハウスは、左の詳細ダイアログと右のリストダイアログに分ける（Figma の main_clubhouse_design_*_split）。
        // どちらもヘッダー（下端 132）の下、172〜1050。看板と ✕ はリスト側に付ける。
        static readonly Rect NcDetailDialog = new Rect(40f, 172f, 640f, 878f);
        static readonly Rect NcDetailStitch = new Rect(56f, 188f, 608f, 846f);
        static readonly Rect NcListDialog = new Rect(700f, 172f, 1180f, 878f);
        static readonly Rect NcListStitch = new Rect(716f, 188f, 1148f, 846f);
        static readonly Rect NcListPlank = new Rect(1080f, 150f, 420f, 76f);
        static readonly Rect NcListClose = new Rect(1748f, 204f, 100f, 100f);
        /// <summary>2 つのダイアログを合わせた範囲（裏の画面に触れないようにする範囲）。</summary>
        static readonly Rect NcSplitBounds = new Rect(40f, 150f, 1840f, 900f);
        /// <summary>
        /// 詳細の中身は今までの座標（詳細枠 192,329）で描き、この分だけずらして詳細ダイアログ（詳細枠 76,204）に置く。
        /// </summary>
        static readonly Vector2 NcDetailOffset = new Vector2(-116f, -125f);
        // タブは 828 から 4 つ（224 幅、間 8）。施設タブは中身をあとで決める。
        const float NcTabX = 828f;
        const float NcSplitTabY = 240f;
        const float NcSplitTabWidth = 224f;
        const float NcSplitTabStep = 232f;
        static readonly string[] NcTabLabels = { "選手", "スタッフ", "フロント", "施設" };
        static readonly ClubPage[] NcTabPages = { ClubPage.Players, ClubPage.Staff, ClubPage.Front, ClubPage.Facility };

        // ---- 一覧。見出し 828,304 / 高さ 56、行 100（間 8）、見える範囲 368〜1008（6 行）。
        const float NcListX = 828f;
        const float NcListWidth = 924f;
        const float NcHeadY = 304f;
        const float NcHeadHeight = 56f;
        static readonly Rect NcRows = new Rect(828f, 368f, 924f, 640f);
        const float NcRowHeight = 100f;
        const float NcRowStride = 108f;
        static readonly Rect NcScrollTrack = new Rect(1760f, 368f, 10f, 640f);

        // 見出しの列（選手とスタッフで同じ位置）。
        static readonly float[] NcHeadX = { 828f, 928f, 1000f, 1256f, 1340f, 1464f, 1688f };
        static readonly float[] NcHeadW = { 100f, 72f, 256f, 84f, 124f, 224f, 64f };
        // 行の中の位置（一覧の左端を 0 にした座標）。
        const float NcRowName = 177f;
        const float NcRowNameWidth = 240f;
        const float NcRowAge = 428f;
        const float NcRowParam = 512f;
        const float NcRowSalaryRight = 850f;
        const float NcRowCondition = 868f;
        static readonly string[] NcPlayerHeadLabels = { "POS", "M/F", "名前", "AGE", "総合力", "年俸", "" };
        static readonly PlayerSort[] NcPlayerHeadSort =
        {
            PlayerSort.Position, PlayerSort.None, PlayerSort.Name, PlayerSort.Age, PlayerSort.Overall, PlayerSort.Salary, PlayerSort.Condition
        };
        static readonly string[] NcStaffHeadLabels = { "POS", "M/F", "名前", "AGE", "LV", "年俸", "" };
        static readonly NcStaffSort[] NcStaffHeadSort =
        {
            NcStaffSort.Role, NcStaffSort.None, NcStaffSort.Name, NcStaffSort.Age, NcStaffSort.Level, NcStaffSort.Salary, NcStaffSort.None
        };

        // ---- 詳細（詳細枠 192,329 / 568×814、中身は 236〜717）。版 1.73 で縦に 596 → 814 へ広げた。
        static readonly Rect NcDetailPanel = new Rect(192f, 329f, 568f, 814f);
        /// <summary>スクロールする情報欄の下端（詳細枠の下から 26 上）。</summary>
        static float NcInfoBottom => NcDetailPanel.yMax - 26f;
        const float NcDetailX = 236f;
        const float NcDetailWidth = 481f;
        const float NcPillX = 241f;
        // 右寄せの値の右端。
        const float NcRightX = 709f;
        static readonly Rect NcPortraitBox = new Rect(236f, 451f, 160f, 160f);
        // 版 1.78（Figma の main_clubhouse_design_player_stats）：
        // 1 行目の名前の枠を 2 行（355〜435）にし、2 行目にタイプ名（スタッフは役職名、フロントは部署名）。
        // 版 1.80：性別・誕生日・年齢も名前の枠に入れ、性別の行をなくした。
        // 年俸 443、顔 491〜651（右に吹き出し）、顔の下に能力の箱を 2 行（659・707）、情報欄は 755 から。
        const float NcNameRowHeight = 80f;
        const float NcNameBand = 100f;
        const float NcSalaryY = 443f;
        const float NcPlayerShift = 40f;
        /// <summary>顔の右の吹き出し（しっぽを含む）。</summary>
        static readonly Rect NcVoiceSide = new Rect(404f, 491f, 313f, 160f);
        const float NcGridTop = 659f;
        const float NcGridStride = 48f;
        const float NcGridGap = 8f;
        /// <summary>能力の箱の下（情報欄の上端）。</summary>
        const float NcGridInfoTop = 755f;
        const float NcVoiceTop = NcGridInfoTop;
        float _ncShift;
        Rect NcShifted(Rect rect) => new Rect(rect.x, rect.y + _ncShift, rect.width, rect.height);
        // character3（244 角を 195,451 に置く）。シートは 2048 角の 212,46 / 1622×1998 を 244/2048 倍。
        const float NcPortraitScale = 244f / 2048f;
        static readonly Rect NcPortraitSheet = new Rect(
            195f + 212f * NcPortraitScale, 451f + 46f * NcPortraitScale, 1622f * NcPortraitScale, 1998f * NcPortraitScale);
        // 顔の右の箱（404〜717）。特徴の行は、左にラベル（120）、右に値（193）。
        const float NcBoxX = 404f;
        const float NcBoxWidth = 313f;
        const float NcTraitLabelWidth = 120f;
        // 関係とパーソナルデータ（667〜899）は、多いときにスクロールする。
        static readonly Rect NcInfoArea = new Rect(236f, 667f, 481f, 232f);
        static readonly Rect NcInfoTrack = new Rect(725f, 667f, 10f, 232f);
        const float NcInfoStride = 48f;
        const float NcPersonalPillWidth = 160f;

        // ---- 色（Figma の main_clubhouse_design_*）。
        static readonly Color NcCream = Hex(0xFFF8E7);        // ダイアログの地、見出しの文字
        static readonly Color NcDarkBrown = Hex(0x4A2E14);    // ダイアログ・看板・閉じる・選択タブの線
        static readonly Color NcStitchColor = Hex(0xD9C08E);  // ステッチ（破線）
        static readonly Color NcPanel = Hex(0xF3E6C8);        // 詳細枠
        static readonly Color NcPanelLine = Hex(0xC9A66B);    // 詳細枠・タブ・顔の線
        static readonly Color NcRowFill = Hex(0xFBF3DF);      // 詳細の行
        static readonly Color NcRowLine = Hex(0xE2CFA5);      // 行の線、スクロールの溝
        static readonly Color NcBrown = Hex(0x8B5A2B);        // 札、スタッフ・フロントの POS、スクロールのつまみ
        static readonly Color NcHeadBrown = Hex(0x6B4423);    // 一覧の見出し
        static readonly Color NcText = Hex(0x3B2A1A);         // 本文
        static readonly Color NcYellow = Hex(0xF5C542);       // 選択中、LV の箱、主ボタン
        static readonly Color NcListRow = Hex(0xFFFDF6);      // 一覧の行
        static readonly Color NcTabOff = Hex(0xF6EBD0);
        static readonly Color NcPlayerPos = Hex(0x4F86C6);    // 選手の POS
        static readonly Color NcMaleFill = Hex(0xD6E8FA);
        static readonly Color NcMaleText = Hex(0x2F5E9E);
        // Figma は M だけ。F は同じ形で桃色にする。
        static readonly Color NcFemaleFill = Hex(0xFADDE6);
        static readonly Color NcFemaleText = Hex(0xB03A68);
        static readonly Color NcDangerFill = Hex(0xF1D9C9);   // 解雇ボタン
        static readonly Color NcDangerLine = Hex(0xB5654A);
        static readonly Color NcDangerText = Hex(0x9A3F2A);
        static readonly Color NcShadowColor = new Color(0x2E / 255f, 0x1C / 255f, 0x0A / 255f, 1f);
        static readonly Color NcStaffRoleFill = Hex(0x3E8E8A);  // 詳細の役職の帯（チームスタッフ）
        static readonly Color NcFrontRoleFill = Hex(0x3D4A6B);  // 詳細の役職の帯（フロント）

        // ---- 詳細の見出しの帯（版 1.43〜1.45。一覧の POS と同じ形：行の左端、行と同じ高さ、左だけ角丸 12、白の太字）。
        const float NcBandWidth = 80f;         // 左の列の短い見出し
        const float NcPosBandWidth = 128f;     // 選手のポジション（「DF RSB」）。版 1.74
        const float NcBoxBandWidth = 120f;     // 顔の右の箱の見出し
        const float NcPersonalBandWidth = 165f; // パーソナルデータ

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
        GUIStyle _ncPillText;
        GUIStyle _ncBold;
        Font _ncFont;

        float _ncInfoScroll;
        bool _ncInfoPress;
        float _ncInfoLastY;
        string _ncInfoKey;
        readonly List<KeyValuePair<string, string>> _ncRelations = new List<KeyValuePair<string, string>>();

        readonly List<NcStaffEntry> _ncStaff = new List<NcStaffEntry>();
        float _ncStaffScroll;
        string _ncStaffSelectedId;
        NcStaffSort _ncStaffSort = NcStaffSort.Role;
        bool _ncStaffAsc = true;

        /// <summary>新しいクラブハウスで描くか。選手・スタッフ・フロントのタブ。</summary>
        bool UsesNewClubhouse => _kind == Kind.Clubhouse
                                 && (_page == ClubPage.Players || _page == ClubPage.Staff || _page == ClubPage.Front || _page == ClubPage.Facility);

        void DrawNewClubhouse(GameSession session, Club club, System.Action<string> focusCharacter, System.Action<string> setStatus)
        {
            if (_page == ClubPage.Facility)
            {
                EnsureNcStyles();
                DrawFlatFacility(session, club);
                return;
            }

            if (_page == ClubPage.Players)
            {
                EnsureNcStyles();
                DrawFlatPlayers(session, club);
                return;
            }

            EnsureNcStyles();
            var previous = GUI.color;
            GUI.color = new Color(0.04f, 0.06f, 0.05f, 0.45f);
            GUI.DrawTexture(new Rect(-GameRunner.HorizontalEdgeInset, -GameRunner.VerticalEdgeInset,
                GameRunner.ReferenceWidth + GameRunner.HorizontalEdgeInset * 2f,
                GameRunner.ReferenceHeight + GameRunner.VerticalEdgeInset * 2f), Texture2D.whiteTexture);
            // 暗幕の色のままだと、顔やコンディションのアイコンが暗く半透明になる。
            GUI.color = Color.white;
            DrawNcSplitFrame();

            if (session.GameOver)
                GUI.Label(new Rect(NcListDialog.x, 226f, NcListDialog.width, 28f), "資金ショートのためゲームオーバーです。", _ncSmallCenter);

            if (_page == ClubPage.Front)
            {
                DrawNcFront(session, club, setStatus);
            }
            else if (_page == ClubPage.Staff)
            {
                CollectNcStaff(club);
                DrawNcStaffList();
                var matrix = BeginNcDetailArea();
                DrawNcStaffDetail(session, club, SelectedNcStaff());
                GUI.matrix = matrix;
            }
            else if (_page == ClubPage.Facility)
            {
                // 版 1.73：施設タブは枠だけ。中身はあとで決める。
                GUI.Label(NcRows, "施設の情報は準備中です。", _ncCell);
                var matrix = BeginNcDetailArea();
                DrawNcDetailPanel();
                GUI.matrix = matrix;
            }
            else
            {
                if (club != null) club.EnsureShirtNumbers();
                CollectRoster(club);
                DrawNcPlayerList();
                var matrix = BeginNcDetailArea();
                DrawNcDetail(session, club, SelectedPlayer());
                GUI.matrix = matrix;
            }

            // 契約の確認中は、確認のパネルだけ押せる。
            if (_page == ClubPage.Front && _frontConfirm)
            {
                DrawFrontConfirm(session, setStatus);
                GUI.color = previous;
                return;
            }

            // タブと閉じるボタンは最後に置いて、一覧のドラッグより先に押せるようにする。
            for (int i = 0; i < NcTabLabels.Length; i++)
            {
                var tab = new Rect(NcTabX + NcSplitTabStep * i, NcSplitTabY, NcSplitTabWidth, NcTabHeight);
                bool on = _page == NcTabPages[i];
                if (on) NcBox(tab, NcYellow, NcDarkBrown, 4f, 28f);
                else NcBox(tab, NcTabOff, NcPanelLine, 3f, 28f);
                NcLabel(tab, NcTabLabels[i], _ncBold, on ? NcDarkBrown : NcHeadBrown);
                if (!on && GUI.Button(tab, GUIContent.none, _hit))
                    SetPage(NcTabPages[i]);
            }

            NcRound(new Rect(NcListClose.x, NcListClose.y + 4f, NcListClose.width, NcListClose.height), NcShade(0.35f), 50f);
            NcBox(NcListClose, NcYellow, NcDarkBrown, 5f, 50f);
            GUI.Label(NcListClose, "✕", _ncClose);
            if (GUI.Button(NcListClose, GUIContent.none, _hit))
                Close();

            GUI.color = previous;
        }

        /// <summary>詳細の中身を詳細ダイアログの位置へずらす。戻すときは返した行列を GUI.matrix に入れる。</summary>
        static Matrix4x4 BeginNcDetailArea()
        {
            var previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.Translate(new Vector3(NcDetailOffset.x, NcDetailOffset.y, 0f));
            return previous;
        }

        /// <summary>左の詳細ダイアログと、右のリストダイアログ（看板付き）。</summary>
        void DrawNcSplitFrame()
        {
            NcDialogBox(NcDetailDialog, NcDetailStitch);
            NcDialogBox(NcListDialog, NcListStitch);
            NcRound(new Rect(NcListPlank.x, NcListPlank.y + 5f, NcListPlank.width, NcListPlank.height), NcShade(0.4f), 38f);
            GUI.DrawTexture(NcListPlank, NcPlankTexture(), ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 38f);
            NcOutline(NcListPlank, NcDarkBrown, 5f, 38f);
            GUI.Label(NcListPlank, "クラブハウス", _ncTitle);
        }

        static void NcDialogBox(Rect dialog, Rect stitch)
        {
            NcRound(new Rect(dialog.x, dialog.y + 10f, dialog.width, dialog.height), NcShade(0.3f), 36f);
            NcBox(dialog, NcCream, NcDarkBrown, 6f, 36f);
            NcDashedRect(stitch, NcStitchColor, 3f, 24f, 14f, 10f);
        }

        // ---- 選手の一覧

        void DrawNcPlayerList()
        {
            for (int i = 0; i < NcHeadX.Length; i++)
            {
                var sort = NcPlayerHeadSort[i];
                string label = NcPlayerHeadLabels[i];
                if (sort != PlayerSort.None && _playerSort == sort)
                    label += _playerSortAsc ? "▲" : "▼";
                if (DrawNcHead(i, label, sort != PlayerSort.None))
                    TogglePlayerSort(sort);
            }

            float content = NcContent(_roster.Count);
            int clicked = UpdateNcScroll(content, _roster.Count, ref _playerScroll);
            if (clicked >= 0 && _roster[clicked] != null)
                _selectedPlayerId = _roster[clicked].Id;

            if (_roster.Count == 0)
            {
                GUI.Label(NcRows, "選手はいません。", _ncCell);
            }
            else
            {
                GUI.BeginGroup(NcRows);
                for (int i = 0; i < _roster.Count; i++)
                {
                    float y = i * NcRowStride - _playerScroll;
                    if (y + NcRowHeight < 0f || y > NcRows.height) continue;
                    DrawNcPlayerRow(_roster[i], y);
                }

                GUI.EndGroup();
            }

            DrawNcScrollbar(content, _playerScroll);
        }

        /// <summary>BeginGroup の中。x は NcListX を 0 にした座標。</summary>
        void DrawNcPlayerRow(Player player, float y)
        {
            // 版 1.63：ポジション別に色分けする（POS の札はポジションカラー、行の地にもうっすら同じ色）。
            var group = PositionUtility.GroupOf(player.BestPosition());
            var groupColor = PositionUtility.GroupColor(group);
            _ncRowTint = groupColor;
            _ncPosTextColor = group == PositionGroup.MF ? NcText : Color.white;
            // 版 1.73：POS は 1 行目にライン（FW・MF・DF）を大きく、2 行目に細かいポジション（CF など）。GK は 1 行。
            _ncPosSub = group == PositionGroup.GK ? null : player.BestPosition().ToString();
            DrawNcRowBase(y, player.Id == _selectedPlayerId, NcGroupLabel(group), groupColor, player.Gender, player.Name, player.Age);
            _ncRowTint = null;
            _ncPosTextColor = null;
            _ncPosSub = null;
            FitNcLabel(new Rect(NcRowParam, y, NcHeadW[4], NcRowHeight), player.DisplayOverall.ToString(CultureInfo.InvariantCulture), _ncCell, 24);
            FitNcLabel(NcSalaryCell(y), MoneyText.Format(player.AnnualSalary), _ncCellRight, 24);
            DrawTex(new Rect(NcRowCondition, y + 26f, 48f, 49f), ConditionIcon(player));
        }

        /// <summary>年俸の欄（右端 850 にそろえる）。</summary>
        static Rect NcSalaryCell(float y)
        {
            return new Rect(NcRowSalaryRight - 210f, y, 210f, NcRowHeight);
        }

        /// <summary>行の地（選択中は白地に黄色の線）。左に POS の札。</summary>
        // 選手の行だけ使う（DrawNcPlayerRow が描く間だけ入れる）。
        Color? _ncRowTint;
        Color? _ncPosTextColor;
        string _ncPosSub;
        const float NcRowTintAlpha = 0.14f;
        const int NcPosMainSize = 30;
        const int NcPosSubSize = 22;

        void DrawNcRowFrame(float y, bool selected, Color posColor, string pos)
        {
            var row = new Rect(0f, y, NcListWidth, NcRowHeight);
            if (selected) NcRound(row, Color.white, 16f);
            else if (_ncRowTint.HasValue) NcRound(row, Color.Lerp(NcListRow, _ncRowTint.Value, NcRowTintAlpha), 16f);
            else NcRound(row, NcListRow, 16f);
            NcRound(new Rect(0f, y, 100f, NcRowHeight), posColor, new Vector4(16f, 0f, 0f, 16f));
            if (selected) NcOutline(row, NcYellow, 4f, 16f);
            else NcOutline(row, NcRowLine, 2f, 16f);
            var previous = _ncPosText.normal.textColor;
            if (_ncPosTextColor.HasValue) _ncPosText.normal.textColor = _ncPosTextColor.Value;
            if (_ncPosSub != null)
            {
                FitNcLabel(new Rect(0f, y + 14f, 100f, 40f), pos, _ncPosText, NcPosMainSize);
                FitNcLabel(new Rect(0f, y + 54f, 100f, 30f), _ncPosSub, _ncPosText, NcPosSubSize);
            }
            else
            {
                FitNcLabel(new Rect(0f, y, 100f, NcRowHeight), pos, _ncPosText, _ncRowTint.HasValue ? NcPosMainSize : 24);
            }

            _ncPosText.normal.textColor = previous;
        }

        /// <summary>行の地、POS、M/F、名前、年齢（選手・スタッフ・フロントで共通）。</summary>
        void DrawNcRowBase(float y, bool selected, string pos, Color posColor, Gender gender, string name, int age)
        {
            DrawNcRowFrame(y, selected, posColor, pos);
            bool female = gender == Gender.Female;
            var mf = new Rect(112f, y + 10f, 48f, 80f);
            NcRound(mf, female ? NcFemaleFill : NcMaleFill, 12f);
            NcLabel(mf, female ? "F" : "M", _ncPosText, female ? NcFemaleText : NcMaleText);
            FitNcLabel(new Rect(NcRowName, y, NcRowNameWidth, NcRowHeight), name ?? "", _ncCellLeft, 24);
            GUI.Label(new Rect(NcRowAge, y, NcHeadW[3], NcRowHeight), age.ToString(CultureInfo.InvariantCulture), _ncCell);
        }

        /// <summary>空き枠の行。</summary>
        void DrawNcEmptyRow(float y, Color posColor, string pos, string text)
        {
            DrawNcRowFrame(y, false, posColor, pos);
            NcLabel(new Rect(NcRowName, y, 600f, NcRowHeight), text, _ncCellLeft, new Color(NcText.r, NcText.g, NcText.b, 0.55f));
        }

        /// <summary>見出し 1 列。並べ替えできる列なら、押されたら true。地は列ごとでなく DrawNcHeadBar でまとめて描く。</summary>
        bool DrawNcHead(int column, string label, bool sortable)
        {
            if (column == 0) DrawNcHeadBar();
            var cell = new Rect(NcHeadX[column], NcHeadY, NcHeadW[column], NcHeadHeight);
            FitNcLabel(cell, label, _ncHeadText, 24);
            return sortable && GUI.Button(cell, GUIContent.none, _hit);
        }

        static void DrawNcHeadBar()
        {
            NcRound(new Rect(NcListX, NcHeadY, NcListWidth, NcHeadHeight), NcHeadBrown, 16f);
        }

        static float NcContent(int count)
        {
            return count == 0 ? 0f : count * NcRowStride - (NcRowStride - NcRowHeight);
        }

        /// <summary>
        /// 一覧のスクロールと行のタップ。ドラッグ、ホイール、つまみで動かす。
        /// ドラッグしないで離したら、その行の番号を返す（なければ -1）。
        /// </summary>
        int UpdateNcScroll(float content, int count, ref float scroll)
        {
            return UpdateNcScroll(content, count, NcRows, NcScrollTrack, NcRowHeight, NcRowStride, ref scroll);
        }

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

        float NcThumbHeight(float content)
        {
            return NcThumbHeight(content, NcRows, NcScrollTrack);
        }

        static float NcThumbHeight(float content, Rect rowsRect, Rect trackRect)
        {
            if (content <= rowsRect.height) return trackRect.height;
            return Mathf.Clamp(trackRect.height * rowsRect.height / content, 48f, trackRect.height);
        }

        void DrawNcScrollbar(float content, float scroll)
        {
            var track = NcScrollTrack;
            NcRound(track, NcRowLine, 5f);
            float maxScroll = Mathf.Max(0f, content - NcRows.height);
            float thumbH = NcThumbHeight(content);
            float span = Mathf.Max(1f, track.height - thumbH);
            float t = maxScroll <= 0.5f ? 0f : scroll / maxScroll;
            NcRound(new Rect(track.x, track.y + span * t, track.width, thumbH), NcBrown, 5f);
        }

        // ---- スタッフの一覧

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

        void DrawNcStaffList()
        {
            for (int i = 0; i < NcHeadX.Length; i++)
            {
                var sort = NcStaffHeadSort[i];
                string label = NcStaffHeadLabels[i];
                if (sort != NcStaffSort.None && _ncStaffSort == sort)
                    label += _ncStaffAsc ? "▲" : "▼";
                if (DrawNcHead(i, label, sort != NcStaffSort.None))
                    ToggleNcStaffSort(sort);
            }

            float content = NcContent(_ncStaff.Count);
            int clicked = UpdateNcScroll(content, _ncStaff.Count, ref _ncStaffScroll);
            if (clicked >= 0 && _ncStaff[clicked].Staff != null)
                _ncStaffSelectedId = _ncStaff[clicked].Staff.Id;

            if (_ncStaff.Count == 0)
            {
                GUI.Label(NcRows, "スタッフはいません。", _ncCell);
            }
            else
            {
                GUI.BeginGroup(NcRows);
                for (int i = 0; i < _ncStaff.Count; i++)
                {
                    float y = i * NcRowStride - _ncStaffScroll;
                    if (y + NcRowHeight < 0f || y > NcRows.height) continue;
                    DrawNcStaffRow(_ncStaff[i], y);
                }

                GUI.EndGroup();
            }

            DrawNcScrollbar(content, _ncStaffScroll);
        }

        void DrawNcStaffRow(NcStaffEntry entry, float y)
        {
            var staff = entry.Staff;
            if (staff == null)
            {
                DrawNcEmptyRow(y, NcBrown, NcRoleCode(entry.Role), "（空き）");
                return;
            }

            DrawNcRowBase(y, staff.Id == _ncStaffSelectedId, NcRoleCode(entry.Role), NcBrown, staff.Gender, staff.Name, staff.Age);
            FitNcLabel(new Rect(NcRowParam, y, NcHeadW[4], NcRowHeight), staff.Level.ToString(CultureInfo.InvariantCulture), _ncCell, 24);
            FitNcLabel(NcSalaryCell(y), MoneyText.Format(staff.AnnualSalary), _ncCellRight, 24);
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

        // ---- 詳細（選手とスタッフで共通の部分）

        /// <summary>名前の枠（略号・名前・背番号と、2 行目の subtitle）、性別・誕生日・年齢、年俸、顔。</summary>
        /// appearances は選手の今シーズンの出場数。スタッフとフロントは -1（出さない）。posSub は略号の 2 行目（選手の CF など）。
        void DrawNcDetailCommon(string id, string pos, Color posFill, Color posText, string name, string number, Gender gender, int age, Texture2D portrait, string salary, int appearances = -1, string posSub = null, string subtitle = null, Player photo = null, Club photoClub = null, StaffMember staffPhoto = null)
        {
            // 版 1.78：顔は 539〜699。
            _ncShift = NcPlayerShift;
            var portraitBox = NcShifted(NcPortraitBox);
            var portraitSheet = NcShifted(NcPortraitSheet);
            // 顔（160 角、角丸 20）。先に描いて、はみ出した角を詳細枠の色で消す。
            NcRound(portraitBox, Color.white, 20f);
            GUI.DrawTexture(portraitBox, NcPortraitBackground(), ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 20f);
            if (portrait != null)
            {
                GUI.BeginGroup(portraitBox);
                var sheet = new Rect(portraitSheet.x - portraitBox.x, portraitSheet.y - portraitBox.y, portraitSheet.width, portraitSheet.height);
                GUI.DrawTexture(sheet, portrait, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
            }
            else if (photo != null)
            {
                AvatarPhotos.DrawBust(portraitBox, photo, photoClub);
            }
            else if (staffPhoto != null)
            {
                AvatarPhotos.DrawBust(portraitBox, staffPhoto, photoClub);
            }

            NcOutline(new Rect(portraitBox.x - 20f, portraitBox.y - 20f, portraitBox.width + 40f, portraitBox.height + 40f), NcPanel, 20f, 40f);
            NcOutline(portraitBox, NcPanelLine, 3f, 20f);

            // 名前の枠（2 行）。左の帯は、選手ならライン（FW など）を大きく、2 行目に細かいポジション。
            var posRow = new Rect(NcDetailX, 355f, NcDetailWidth, NcNameRowHeight);
            NcRowBox(posRow);
            if (posSub == null)
            {
                NcBand(posRow, NcNameBand, pos, posFill, posText);
            }
            else
            {
                NcBand(posRow, NcNameBand, "", posFill, posText);
                var previousPos = _ncPosText.normal.textColor;
                _ncPosText.normal.textColor = posText;
                FitNcLabel(new Rect(NcDetailX + 4f, 361f, NcNameBand - 8f, 38f), pos ?? "", _ncPosText, NcPosMainSize);
                FitNcLabel(new Rect(NcDetailX + 4f, 397f, NcNameBand - 8f, 30f), posSub, _ncPosText, NcPosSubSize);
                _ncPosText.normal.textColor = previousPos;
            }

            // 版 1.80：背番号は出さず、性別・誕生日・年齢も名前の枠に入れる（性別の行はなくした）。
            // 1 行目：名前、右に性別の札（Male / Female）。2 行目：タイプ名など（茶色）、右に誕生日と年齢。
            const float genderWidth = 96f;
            float nameX = NcDetailX + NcNameBand + 8f;
            FitNcLabel(new Rect(nameX, 355f, NcRightX - genderWidth - 8f - nameX, 40f), name ?? "", _ncSmall, 24);
            bool female = gender == Gender.Female;
            var genderPill = new Rect(NcRightX - genderWidth, 361f, genderWidth, 30f);
            NcRound(genderPill, female ? NcFemaleFill : NcMaleFill, 15f);
            var previousPill = _ncPosText.normal.textColor;
            _ncPosText.normal.textColor = female ? NcFemaleText : NcMaleText;
            FitNcLabel(new Rect(genderPill.x + 4f, genderPill.y, genderPill.width - 8f, genderPill.height), female ? "Female" : "Male", _ncPosText, 20);
            _ncPosText.normal.textColor = previousPill;

            int month;
            int day;
            CharacterLife.Birthday(id, out month, out day);
            string birth = month.ToString(CultureInfo.InvariantCulture) + "/" + day.ToString(CultureInfo.InvariantCulture)
                           + "生まれ　" + age.ToString(CultureInfo.InvariantCulture) + "歳";
            const float birthWidth = 190f;
            FitNcLabel(new Rect(NcRightX - birthWidth, 395f, birthWidth, 40f), birth, _ncSmallRight, 22);
            if (!string.IsNullOrEmpty(subtitle))
            {
                var previousSmall = _ncSmall.normal.textColor;
                _ncSmall.normal.textColor = NcBrown;
                FitNcLabel(new Rect(nameX, 395f, NcRightX - birthWidth - 8f - nameX, 40f), subtitle, _ncSmall, 22);
                _ncSmall.normal.textColor = previousSmall;
            }

            const float salaryY = NcSalaryY;
            if (appearances < 0)
            {
                var salaryRow = new Rect(NcDetailX, salaryY, NcDetailWidth, 40f);
                NcRowBox(salaryRow);
                NcBand(salaryRow, NcBandWidth, "年俸", NcBrown, Color.white);
                FitNcLabel(new Rect(330f, salaryY, NcRightX - 330f, 40f), salary, _ncSmallRight, 24);
                return;
            }

            // 版 1.64：選手は年俸の行を左 280 に縮め、右に見出し「試合数」付きの別の枠で今シーズンの出場数を出す。
            // 版 1.72：性別・誕生日の行のすぐ下（451）に置く。
            const float salaryWidth = 280f;
            const float appsGap = 8f;
            const float appsBand = 96f;
            var salaryBox = new Rect(NcDetailX, salaryY, salaryWidth, 40f);
            NcRowBox(salaryBox);
            NcBand(salaryBox, NcBandWidth, "年俸", NcBrown, Color.white);
            FitNcLabel(new Rect(NcDetailX + NcBandWidth + 6f, salaryY, salaryWidth - NcBandWidth - 18f, 40f), salary, _ncSmallRight, 24);
            var appsBox = new Rect(NcDetailX + salaryWidth + appsGap, salaryY, NcDetailWidth - salaryWidth - appsGap, 40f);
            NcRowBox(appsBox);
            NcBand(appsBox, appsBand, "試合数", NcBrown, Color.white);
            FitNcLabel(new Rect(appsBox.x + appsBand + 6f, salaryY, appsBox.width - appsBand - 18f, 40f),
                appearances.ToString(CultureInfo.InvariantCulture) + "試合", _ncSmallRight, 24);
        }

        /// <summary>詳細枠（角丸 24、線 3）。</summary>
        static void DrawNcDetailPanel()
        {
            NcBox(NcDetailPanel, NcPanel, NcPanelLine, 3f, 24f);
        }

        /// <summary>
        /// 顔の右の一番上の行（選手は総合力、スタッフとフロントは LV）。版 1.44 から、ボタンに見えないよう
        /// ほかの行と同じ地と線にし、見出しの帯（120）と、28px の太字 #8B5A2B の値（709 に右寄せ）で目立たせる。
        /// </summary>
        void NcTopBox(string label, string value)
        {
            float y = 451f + _ncShift;
            var box = new Rect(NcBoxX, y, NcBoxWidth, 40f);
            NcRowBox(box);
            NcBand(box, NcBoxBandWidth, label, NcBrown, Color.white);
            NcLabel(new Rect(NcBoxX + NcBoxBandWidth, y, NcRightX - NcBoxX - NcBoxBandWidth, 40f), value, _ncOverall, NcBrown);
        }

        // ---- 選手の詳細

        void DrawNcDetail(GameSession session, Club club, Player player)
        {
            DrawNcDetailPanel();
            if (player == null) return;

            var group = PositionUtility.GroupOf(player.BestPosition());
            // 版 1.78：ポジションの帯は 2 行（ライン FW・MF・DF と、細かいポジション）。GK は 1 行。名前の 2 行目にタイプ名。
            bool keeper = group == PositionGroup.GK;
            DrawNcDetailCommon(
                player.Id,
                keeper ? "GK" : NcGroupLabel(group),
                PositionUtility.GroupColor(group),
                group == PositionGroup.MF ? NcText : Color.white,
                player.Name,
                player.ShirtNumber > 0 ? player.ShirtNumber.ToString(CultureInfo.InvariantCulture) : null,
                player.Gender,
                player.Age,
                AvatarPhotos.Enabled ? null : PortraitOf(player, club),
                MoneyText.Format(player.AnnualSalary),
                player.SeasonRatedMatches,
                keeper ? null : player.BestPosition().ToString(),
                PlayerTypeCatalog.Label(player.Type),
                AvatarPhotos.Enabled ? player : null,
                club);
            _ncShift = 0f;

            // 版 1.78：本人のひとことは顔の右。
            DrawNcVoiceArea(session, player.Id, NcVoiceFor(session, player));

            // 版 1.78：顔の下に能力を 3 つずつ 2 行（総合力・SHT・DRI ／ PAS・DEF・STA）。GK の DEF は「セーブ」。
            NcStatCell(NcGridCell(0, 0, 3), null, "総合力", player.DisplayOverall, true);
            NcStatCell(NcGridCell(0, 1, 3), GrowthStat.Shoot, "SHT", player.DisplayShoot, false);
            NcStatCell(NcGridCell(0, 2, 3), GrowthStat.Dribble, "DRI", player.DisplayDribble, false);
            NcStatCell(NcGridCell(1, 0, 3), GrowthStat.Pass, "PAS", player.DisplayPass, false);
            NcStatCell(NcGridCell(1, 1, 3), GrowthStat.Defense, keeper ? "セーブ" : "DEF", player.DisplayDefense, false);
            NcStatCell(NcGridCell(1, 2, 3), GrowthStat.Stamina, "STA", player.DisplayStaminaMax, false);

            DrawNcInfo(session, player.Id, player.Children, NcGridInfoTop, NcInfoBottom, skillsOf: player);
        }

        /// <summary>顔の下の能力の箱（row 行目、cols 列のうち col 列目）。</summary>
        static Rect NcGridCell(int row, int col, int cols)
        {
            float width = (NcDetailWidth - NcGridGap * (cols - 1)) / cols;
            return new Rect(NcDetailX + (width + NcGridGap) * col, NcGridTop + NcGridStride * row, width, 40f);
        }

        const float NcStatBand = 82f;

        /// <summary>能力の箱：左に見出しの帯（82、能力はアイコン付き）、右に値。</summary>
        void NcStatCell(Rect cell, GrowthStat? icon, string label, int value, bool overall)
        {
            NcRowBox(cell);
            NcBand(cell, NcStatBand, "", NcBrown, Color.white);
            var previous = _ncPosText.normal.textColor;
            _ncPosText.normal.textColor = Color.white;
            if (icon.HasValue)
            {
                StatIcons.Draw(new Rect(cell.x + 6f, cell.y + 7f, 26f, 26f), icon.Value, _ncSmall.font);
                FitNcLabel(new Rect(cell.x + 33f, cell.y, NcStatBand - 36f, 40f), label, _ncPosText, 20);
            }
            else
            {
                FitNcLabel(new Rect(cell.x + 4f, cell.y, NcStatBand - 8f, 40f), label, _ncPosText, 22);
            }

            _ncPosText.normal.textColor = previous;
            var valueRect = new Rect(cell.x + NcStatBand + 4f, cell.y, cell.width - NcStatBand - 12f, 40f);
            if (overall)
            {
                var previousRight = _ncSmallRight.normal.textColor;
                _ncSmallRight.normal.textColor = NcBrown;
                FitNcLabel(valueRect, value.ToString(CultureInfo.InvariantCulture), _ncSmallRight, 24);
                _ncSmallRight.normal.textColor = previousRight;
            }
            else
            {
                FitNcLabel(valueRect, value.ToString(CultureInfo.InvariantCulture), _ncSmallRight, 24);
            }
        }

        /// <summary>スタッフ・フロントの顔の下の箱（2 列）：左に見出しの帯（96）、右に値。値がなければ空の箱。</summary>
        void NcTraitCell(Rect cell, string label, string value)
        {
            NcRowBox(cell);
            if (string.IsNullOrEmpty(label)) return;
            const float band = 96f;
            NcBand(cell, band, label, NcBrown, Color.white);
            if (!string.IsNullOrEmpty(value))
                FitNcLabel(new Rect(cell.x + band + 6f, cell.y, cell.width - band - 12f, 40f), value, _ncSmall, 24);
        }

        /// <summary>スタッフ・フロントの LV の箱（値は太字の茶色）。</summary>
        void NcLevelCell(Rect cell, int level)
        {
            NcRowBox(cell);
            const float band = 96f;
            NcBand(cell, band, "LV", NcBrown, Color.white);
            NcLabel(new Rect(cell.x + band, cell.y, cell.width - band - 8f, 40f), level.ToString(CultureInfo.InvariantCulture), _ncOverall, NcBrown);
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

        // ---- スタッフの詳細

        void DrawNcStaffDetail(GameSession session, Club club, StaffMember staff)
        {
            DrawNcDetailPanel();
            if (staff == null) return;

            DrawNcDetailCommon(
                staff.Id,
                NcRoleCode(staff.TeamRole),
                NcStaffRoleFill,
                Color.white,
                staff.Name,
                null,
                staff.Gender,
                staff.Age,
                AvatarPhotos.Enabled ? null : NcStaffStand(staff, club),
                MoneyText.Format(staff.AnnualSalary),
                subtitle: NcStaffRoleName(staff.TeamRole),
                photoClub: club,
                staffPhoto: AvatarPhotos.Enabled ? staff : null);
            _ncShift = 0f;

            // 版 1.78：ひとことは顔の右。顔の下に LV と役職ごとの 3 つ（監督はシステム・タイプ・起用方針）を 2 つずつ 2 行。
            DrawNcVoiceArea(session, staff.Id, NcStaffVoiceFor(session, staff, NcRoleCode(staff.TeamRole), false));
            string l1, v1, l2, v2, l3, v3;
            NcStaffTraits(staff, out l1, out v1, out l2, out v2, out l3, out v3);
            NcLevelCell(NcGridCell(0, 0, 2), staff.Level);
            NcTraitCell(NcGridCell(0, 1, 2), l1, v1);
            NcTraitCell(NcGridCell(1, 0, 2), l2, v2);
            NcTraitCell(NcGridCell(1, 1, 2), l3, v3);
            DrawNcInfo(session, staff.Id, staff.Children, NcGridInfoTop, NcInfoBottom);
        }

        /// <summary>左に見出しの帯（120 幅）、右に値（193 幅）。帯と値の枠は 1 本の行につながる。</summary>
        void NcTrait(float y, string label, string value)
        {
            float valueX = NcBoxX + NcTraitLabelWidth;
            var row = new Rect(NcBoxX, y, NcBoxWidth, 40f);
            NcRowBox(row);
            NcBand(row, NcTraitLabelWidth, label ?? "", NcBrown, Color.white);
            if (!string.IsNullOrEmpty(value))
                FitNcLabel(new Rect(valueX + 7f, y, NcBoxWidth - NcTraitLabelWidth - 14f, 40f), value, _ncSmall, 24);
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

        static readonly Color NcSkillGold = Hex(0xC98B1E);

        readonly List<NcInfoRow> _ncInfoRows = new List<NcInfoRow>();
        Vector2 _ncInfoPressPos;
        bool _ncInfoMoved;

        /// <summary>
        /// 関係（夫婦・恋人・親友・友達）と、パーソナルデータ（趣味・好きな食べ物・苦手な食べ物・子ども）。多いときはスクロールする。
        /// 版 1.73：行をタップすると、吹き出しの台詞がその行の説明になる（吹き出しをタップすると元のひとことに戻る）。
        /// </summary>
        void DrawNcInfo(GameSession session, string id, int childCount, float top = 667f, float bottom = 899f,
            string typeLabel = null, string attackText = null, Player skillsOf = null)
        {
            var area = new Rect(NcInfoArea.x, top, NcInfoArea.width, bottom - top);
            var track = new Rect(NcInfoTrack.x, top, NcInfoTrack.width, bottom - top);
            string key = id + "|" + (session != null ? session.Time.CurrentDate.Ticks : 0L);
            if (_ncInfoKey != key)
            {
                _ncInfoKey = key;
                _ncInfoScroll = 0f;
                BuildNcRelations(session, id);
            }

            _ncInfoRows.Clear();
            // 版 1.82：選手はスキル 3 枠を一番上に出す（見出しは金色）。
            if (skillsOf != null) AddNcSkillRows(session, skillsOf);
            if (!string.IsNullOrEmpty(typeLabel)) AddNcInfoRow("タイプ", typeLabel, NcPersonalBandWidth);
            if (!string.IsNullOrEmpty(attackText)) AddNcInfoRow("攻撃の内訳", attackText, NcPersonalBandWidth);
            // 版 1.74：関係の見出しの幅もパーソナルデータ（165）にそろえる。
            for (int i = 0; i < _ncRelations.Count; i++)
                AddNcInfoRow(_ncRelations[i].Key, _ncRelations[i].Value, NcPersonalBandWidth);
            string hobby = CharacterLife.Hobby(id);
            if (CharacterLife.IsMovie(hobby)) hobby = "映画（" + CharacterLife.Movie(id) + "）";
            AddNcInfoRow("趣味", hobby, NcPersonalBandWidth);
            AddNcInfoRow("好きな食べ物", CharacterLife.FavoriteFood(id), NcPersonalBandWidth);
            AddNcInfoRow("苦手な食べ物", CharacterLife.DislikedFood(id), NcPersonalBandWidth);
            if (childCount > 0)
                AddNcInfoRow("子ども", childCount.ToString(CultureInfo.InvariantCulture) + "人", NcPersonalBandWidth);

            int rows = _ncInfoRows.Count;
            float content = rows * NcInfoStride - (NcInfoStride - 40f);
            float maxScroll = Mathf.Max(0f, content - area.height);
            int tapped = UpdateNcInfoScroll(maxScroll, area, track, rows);
            if (tapped >= 0)
            {
                var row = _ncInfoRows[tapped];
                long day = session != null ? session.Time.CurrentDate.Date.Ticks : 0L;
                _ncTalkId = id;
                _ncTalkLabel = row.Label + (row.Tag ?? "");
                _ncTalkValue = row.Value;
                _ncTalkText = DetailTalkCatalog.Explain(id, row.TalkKey ?? row.Label, row.TalkValue ?? row.Value, day);
            }

            GUI.BeginGroup(area);
            float y = -_ncInfoScroll;
            for (int i = 0; i < rows; i++, y += NcInfoStride)
            {
                var info = _ncInfoRows[i];
                var row = new Rect(0f, y, NcDetailWidth, 40f);
                bool talking = _ncTalkId == id && info.Label + (info.Tag ?? "") == _ncTalkLabel && info.Value == _ncTalkValue;
                NcBox(row, talking ? Hex(0xFFF5CC) : NcRowFill, NcRowLine, 2f, 12f);
                NcBand(row, info.Band, info.Label, info.Gold ? NcSkillGold : NcBrown, Color.white);
                var previousColor = GUI.color;
                if (info.Dim) GUI.color = new Color(1f, 1f, 1f, 0.5f);
                FitNcLabel(new Rect(info.Band + 8f, y, NcDetailWidth - info.Band - 20f, 40f), info.Value ?? "", _ncSmall, 24);
                GUI.color = previousColor;
                if (talking) NcOutline(row, NcYellow, 3f, 12f);
            }

            GUI.EndGroup();

            if (maxScroll > 0.5f)
            {
                NcRound(track, NcRowLine, 5f);
                float thumbH = Mathf.Clamp(track.height * area.height / content, 32f, track.height);
                float span = Mathf.Max(1f, track.height - thumbH);
                NcRound(new Rect(track.x, track.y + span * (_ncInfoScroll / maxScroll), track.width, thumbH), NcBrown, 5f);
            }
        }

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

        /// <summary>情報欄のスクロール。ドラッグしないで離したら、その行の番号を返す（なければ -1）。</summary>
        int UpdateNcInfoScroll(float maxScroll, Rect infoArea, Rect infoTrack, int count)
        {
            _ncInfoScroll = Mathf.Clamp(_ncInfoScroll, 0f, maxScroll);
            var e = Event.current;
            if (e == null) return -1;
            var area = new Rect(infoArea.x, infoArea.y, infoTrack.xMax - infoArea.x, infoArea.height);
            bool over = area.Contains(e.mousePosition);
            if (e.type == EventType.ScrollWheel && over && maxScroll > 0.5f)
            {
                _ncInfoScroll = Mathf.Clamp(_ncInfoScroll + e.delta.y * 24f, 0f, maxScroll);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && over)
            {
                _ncInfoPress = true;
                _ncInfoMoved = false;
                _ncInfoPressPos = e.mousePosition;
                _ncInfoLastY = e.mousePosition.y;
                e.Use();
            }
            else if (_ncInfoPress && e.type == EventType.MouseDrag)
            {
                if (!_ncInfoMoved && Mathf.Abs(e.mousePosition.y - _ncInfoPressPos.y) > 8f) _ncInfoMoved = true;
                if (_ncInfoMoved)
                {
                    _ncInfoScroll = Mathf.Clamp(_ncInfoScroll - (e.mousePosition.y - _ncInfoLastY), 0f, maxScroll);
                    _ncInfoLastY = e.mousePosition.y;
                }

                e.Use();
            }
            else if (_ncInfoPress && e.type == EventType.MouseUp)
            {
                _ncInfoPress = false;
                e.Use();
                if (_ncInfoMoved || !infoArea.Contains(e.mousePosition)) return -1;
                float local = e.mousePosition.y - infoArea.y + _ncInfoScroll;
                int index = Mathf.FloorToInt(local / NcInfoStride);
                if (index >= 0 && index < count && local - index * NcInfoStride <= 40f) return index;
            }

            return -1;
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

        /// <summary>茶色の札（角丸 16）に白い太字。</summary>
        void NcPill(Rect rect, string text)
        {
            NcRound(rect, NcBrown, 16f);
            FitNcLabel(rect, text, _ncPillText, 24);
        }

        /// <summary>
        /// 詳細の見出しの帯（一覧の POS と同じ形）。行の左端に、行と同じ高さで、左の角だけ行と同じ角丸 12。
        /// 文字は太字で中央。行の箱（NcRowBox）を描いたあとに重ねる。
        /// </summary>
        void NcBand(Rect row, float width, string text, Color fill, Color textColor)
        {
            var band = new Rect(row.x, row.y, width, row.height);
            NcRound(band, fill, new Vector4(12f, 0f, 0f, 12f));
            var previous = _ncPosText.normal.textColor;
            _ncPosText.normal.textColor = textColor;
            FitNcLabel(new Rect(band.x + 4f, band.y, band.width - 8f, band.height), text ?? "", _ncPosText, 24);
            _ncPosText.normal.textColor = previous;
        }

        /// <summary>詳細の行の箱（クリーム地、線 2、角丸 12）。</summary>
        static void NcRowBox(Rect rect)
        {
            NcBox(rect, NcRowFill, NcRowLine, 2f, 12f);
        }

        /// <summary>枠：影、ダイアログ、ステッチ、看板の見出し。</summary>
        void DrawNcFrame(string title = "クラブハウス")
        {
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
            _ncPillText = new GUIStyle(bold) { normal = { textColor = NcCream } };
            _ncSmall = new GUIStyle(label) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            _ncSmallCenter = new GUIStyle(label) { fontSize = 24 };
            _ncSmallRight = new GUIStyle(label) { fontSize = 24, alignment = TextAnchor.MiddleRight };
            // 総合力・LV の値（28px の太字、右寄せ。色は NcTopBox で #8B5A2B にする）。
            _ncOverall = new GUIStyle(bold) { fontSize = 28, alignment = TextAnchor.MiddleRight };
        }
    }
}
