using System;
using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// スタジアムの画面（T-112、版 2.79。Figma 526:914・526:1166・526:1349・526:1531）。枠はクラブハウスと同じフラットデザイン。
    /// 順位：左に自クラブのまとめと日程、右に順位表。得点・アシスト・評価：左に選んだ選手、右にランキング。
    /// データの集め方と並び順は ClubDialogView.NewStadium.cs（試合後の順位表と共用）。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        static readonly string[] NsTabLabels = { "順位", "得点", "アシスト", "評価" };
        static readonly StadiumPage[] NsTabPages = { StadiumPage.Table, StadiumPage.Goals, StadiumPage.Assists, StadiumPage.Ratings };

        static readonly Rect FsRows = new Rect(868f, 136f, 996f, 904f);
        static readonly Rect FsTrack = new Rect(1886f, 136f, 12f, 904f);
        const float FsTableRow = 81f;
        const float FsTableStride = 91f;
        const float FsRankRow = 102f;
        const float FsRankStride = 114f;
        static readonly Rect FsGames = new Rect(56f, 394f, 630f, 642f);
        static readonly Rect FsGamesTrack = new Rect(692f, 394f, 6f, 642f);
        const float FsGameRow = 82f;
        const float FsGameStride = 92f;

        // 順位表の列の中心（一覧の左端 868 から）：試合・勝点・勝・分・負・得失
        static readonly float[] FsTableX = { 497f, 577f, 661f, 731f, 801f, 900f };
        static readonly string[] FsTableHead = { "試合", "勝点", "勝", "分", "負", "得失" };

        static readonly Color FsBanner = Hex(0x1F5FC0);
        static readonly Color FsRank1 = Hex(0xFFD23F);
        static readonly Color FsRank2 = Hex(0xC1CCDA);
        static readonly Color FsRank3 = Hex(0xEB9A5F);
        static readonly Color FsRankOther = Hex(0xE0EAF1);
        static readonly Color FsDraw = Hex(0x8A97AD);

        string _fsSelectedId;
        bool _fsPlaced;
        StadiumPage _fsPage = StadiumPage.Table;

        void ResetFlatStadium()
        {
            _fsSelectedId = null;
            _fsPlaced = false;
            _fsPage = StadiumPage.Table;
        }

        /// <summary>スタジアムの画面を描く。</summary>
        void DrawNewStadium(GameSession session, Club club)
        {
            EnsureNcStyles();
            EnsureFlatResources();
            if (_stadiumPage != StadiumPage.Goals && _stadiumPage != StadiumPage.Assists && _stadiumPage != StadiumPage.Ratings)
                _stadiumPage = StadiumPage.Table;
            if (_fsPage != _stadiumPage)
            {
                // タブを替えたら、1 位を選んで一覧の上から見せる。
                _fsPage = _stadiumPage;
                _fsSelectedId = null;
                _nsRankScroll = 0f;
            }

            DrawFlatBackdrop(FlatPosDf, FlatPosDfBand);
            if (club != null)
            {
                CollectNsData(session, club);
                if (_stadiumPage == StadiumPage.Table)
                {
                    PlaceFsScroll(club);
                    DrawFsClub(club);
                    DrawFsGames();
                    DrawFsTable(club);
                }
                else
                {
                    var selected = SelectFsRank();
                    DrawFsPlayer(selected);
                    DrawFsOwnTop(club);
                    DrawFsRanking();
                }
            }

            if (session.GameOver)
                DrawFlatText(new Rect(868f, 1044f, 996f, 30f), "資金ショートのためゲームオーバーです。", 22, true, FlatDangerText, TextAnchor.MiddleCenter);

            // 上の帯は最後に描き、一覧のドラッグとは別に押せるようにする。
            DrawFlatTopBar("スタジアム", null, false);
            for (int i = 0; i < NsTabLabels.Length && i < FlatTabX.Length; i++)
            {
                var tab = new Rect(FlatTabX[i], FlatTabY, FlatTabWidth, FlatTabHeight);
                bool on = _stadiumPage == NsTabPages[i];
                NcRound(tab, on ? FlatYellow : FlatTabOff, 30f);
                DrawFlatText(tab, NsTabLabels[i], 26, true, on ? FlatInk : FlatNavSub, TextAnchor.MiddleCenter);
                if (!on && GUI.Button(tab, GUIContent.none, _hit))
                    _stadiumPage = NsTabPages[i];
            }

            if (club != null)
            {
                int played = club.Wins + club.Draws + club.Losses;
                string info = "リーグLV" + session.LeagueLevel.ToString(CultureInfo.InvariantCulture)
                              + "　" + GameRunner.ClubYear(session.Time.CurrentDate).ToString(CultureInfo.InvariantCulture) + "年目　"
                              + (played > 0 ? "第" + played.ToString(CultureInfo.InvariantCulture) + "節終了" : "開幕前");
                DrawFlatText(new Rect(1350f, 0f, 436f, FlatTopBarHeight), info, 26, true, Color.white, TextAnchor.MiddleRight);
            }
        }

        /// <summary>開いたとき、自クラブの行と次の試合が見える位置から始める。</summary>
        void PlaceFsScroll(Club club)
        {
            if (_fsPlaced) return;
            _fsPlaced = true;
            int own = _nsTable.IndexOf(club);
            _nsTableScroll = own < 0 ? 0f : Mathf.Max(0f, (own - 4) * FsTableStride);
            int next = _nsGames.FindIndex(g => g.State == NsGameState.Next);
            _nsScheduleScroll = next < 0 ? _nsGames.Count * FsGameStride : Mathf.Max(0f, (next - 5) * FsGameStride);
        }

        // ---- 順位のタブ

        void DrawFsClub(Club club)
        {
            int rank = _nsTable.IndexOf(club) + 1;
            DrawFsEmblem(new Rect(56f, 116f, 152f, 152f), club, true);
            DrawFlatText(new Rect(232f, 112f, 600f, 70f), club.Name ?? "", 48, true, Color.white, TextAnchor.MiddleLeft);

            var rankRect = new Rect(232f, 188f, 150f, 68f);
            NcRound(rankRect, FlatInk, 34f);
            DrawFlatText(rankRect, rank > 0 ? rank.ToString(CultureInfo.InvariantCulture) + "位" : "-", 40, true, FlatYellow, TextAnchor.MiddleCenter);

            var points = new Rect(396f, 188f, 190f, 68f);
            NcRound(points, Color.white, 34f);
            DrawFlatText(new Rect(points.x + 28f, points.y, 60f, points.height), "勝点", 24, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(points.x + 88f, points.y, points.width - 114f, points.height),
                club.LeaguePoints.ToString(CultureInfo.InvariantCulture), 38, true, FlatInk, TextAnchor.MiddleRight);
            DrawFlatText(new Rect(604f, 188f, 236f, 68f),
                club.Wins.ToString(CultureInfo.InvariantCulture) + "勝 " + club.Draws.ToString(CultureInfo.InvariantCulture) + "分 "
                + club.Losses.ToString(CultureInfo.InvariantCulture) + "敗", 28, true, Color.white, TextAnchor.MiddleLeft);

            var banner = new Rect(56f, 284f, 712f, 60f);
            NcRound(banner, FsBanner, 30f);
            string left = "首位まで";
            string right = "";
            if (rank == 1)
            {
                left = "首位です！";
            }
            else if (rank > 1)
            {
                int gap = _nsTable[0].LeaguePoints - club.LeaguePoints;
                if (gap > 0) right = "勝点 あと" + gap.ToString(CultureInfo.InvariantCulture);
                else
                {
                    left = "首位と";
                    right = "勝点で並んでいます";
                }
            }

            DrawFlatText(new Rect(banner.x + 32f, banner.y, 300f, banner.height), left, 28, true, rank == 1 ? FlatYellow : Color.white, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(banner.x + 340f, banner.y, banner.width - 372f, banner.height), right, 30, true, FlatYellow, TextAnchor.MiddleRight);
            DrawFlatText(new Rect(62f, 352f, 200f, 38f), "日程", 24, true, Color.white, TextAnchor.MiddleLeft);
        }

        void DrawFsGames()
        {
            float content = FsContent(_nsGames.Count, FsGameRow, FsGameStride);
            UpdateNsScroll(1, FsGames, FsGamesTrack, content, ref _nsScheduleScroll);
            if (_nsGames.Count == 0)
            {
                DrawFlatText(new Rect(FsGames.x, FsGames.y, FsGames.width, 80f), "予定の試合はありません。", 26, true, Color.white, TextAnchor.MiddleCenter);
                return;
            }

            GUI.BeginGroup(FsGames);
            for (int i = 0; i < _nsGames.Count; i++)
            {
                float y = i * FsGameStride - _nsScheduleScroll;
                if (y + FsGameRow < 0f || y > FsGames.height) continue;
                DrawFsGame(_nsGames[i], new Rect(0f, y, FsGames.width, FsGameRow));
            }

            GUI.EndGroup();
        }

        void DrawFsGame(NsGame g, Rect row)
        {
            bool next = g.State == NsGameState.Next;
            float y = row.y;
            NcRound(row, next ? FlatYellow : Color.white, FsGameRow * 0.5f);
            DrawFlatText(new Rect(22f, y + 10f, 100f, 36f), g.Section, 24, true, FlatInk, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(22f, y + 44f, 100f, 28f),
                g.Date.Month.ToString(CultureInfo.InvariantCulture) + "/" + g.Date.Day.ToString(CultureInfo.InvariantCulture),
                20, true, next ? FlatInk : FlatSub, TextAnchor.MiddleCenter);

            var side = new Rect(126f, y + 22f, 86f, 38f);
            NcRound(side, g.Home ? FlatInk : FlatTrack, 19f);
            DrawFlatText(side, g.Home ? "HOME" : "AWAY", 18, true, g.Home ? Color.white : FlatInk, TextAnchor.MiddleCenter);

            DrawFsEmblem(new Rect(224f, y + 12f, 58f, 58f), g.Opponent, next);
            DrawFlatClubName(new Rect(294f, y, 184f, row.height), g.OpponentName, 25, 19, FlatInk);

            if (g.HasResult)
            {
                DrawFlatText(new Rect(480f, y, 58f, row.height),
                    g.Mine.ToString(CultureInfo.InvariantCulture) + "-" + g.Theirs.ToString(CultureInfo.InvariantCulture), 27, true, FlatInk, TextAnchor.MiddleRight);
                var mark = new Rect(562f, y + 16f, 50f, 50f);
                NcRound(mark, g.Outcome > 0 ? FlatPosGk : g.Outcome < 0 ? FlatPosDf : FsDraw, 25f);
                DrawFlatText(mark, g.Outcome > 0 ? "勝" : g.Outcome < 0 ? "負" : "分", 25, true, Color.white, TextAnchor.MiddleCenter);
            }
            else if (next)
            {
                var pill = new Rect(482f, y + 19f, 130f, 44f);
                NcRound(pill, FlatInk, 22f);
                DrawFlatText(pill, "次の試合", 22, true, FlatYellow, TextAnchor.MiddleCenter);
            }
            else
            {
                DrawFlatText(new Rect(482f, y, 126f, row.height), "－", 26, true, FlatSub, TextAnchor.MiddleCenter);
            }
        }

        void DrawFsTable(Club own)
        {
            DrawFlatText(new Rect(901f, 100f, 80f, 28f), "順位", 20, true, FlatInk, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1058f, 100f, 200f, 28f), "クラブ", 20, true, FlatSub, TextAnchor.MiddleLeft);
            for (int i = 0; i < FsTableHead.Length; i++)
                DrawFlatText(new Rect(FsRows.x + FsTableX[i] - 40f, 100f, 80f, 28f), FsTableHead[i], 20, true, i == 1 ? FlatInk : FlatSub, TextAnchor.MiddleCenter);

            float content = FsContent(_nsTable.Count, FsTableRow, FsTableStride);
            UpdateNcScroll(content, _nsTable.Count, FsRows, FsTrack, FsTableRow, FsTableStride, ref _nsTableScroll);
            GUI.BeginGroup(FsRows);
            for (int i = 0; i < _nsTable.Count; i++)
            {
                float y = i * FsTableStride - _nsTableScroll;
                if (y + FsTableRow < 0f || y > FsRows.height) continue;
                DrawFsClubRow(_nsTable[i], i + 1, y, _nsTable[i] == own);
            }

            GUI.EndGroup();
            DrawFlatScrollbar(content, _nsTableScroll, FsRows, FsTrack);
        }

        void DrawFsClubRow(Club club, int rank, float y, bool mine)
        {
            var row = mine ? new Rect(0f, y, 996f, FsTableRow) : new Rect(32f, y, 964f, FsTableRow);
            NcRound(row, mine ? FlatInk : Color.white, FsTableRow * 0.5f);
            if (mine) DrawFsArrow(y + (FsTableRow - 36f) * 0.5f);
            DrawFsRankDisc(new Rect(43f, y + 10f, 61f, 61f), rank, 30);
            DrawFsEmblem(new Rect(118f, y + 10f, 61f, 61f), club, mine);
            DrawFlatText(new Rect(192f, y, 264f, FsTableRow), club.Name ?? "", 27, true, mine ? Color.white : FlatInk, TextAnchor.MiddleLeft);

            int gd = club.GoalDifference;
            Color sub = mine ? FlatNavSub : FlatSub;
            DrawFsCell(FsTableX[0], y, club.Wins + club.Draws + club.Losses, 26, sub);
            DrawFsCell(FsTableX[1], y, club.LeaguePoints, 38, mine ? FlatYellow : FlatInk);
            DrawFsCell(FsTableX[2], y, club.Wins, 26, sub);
            DrawFsCell(FsTableX[3], y, club.Draws, 26, sub);
            DrawFsCell(FsTableX[4], y, club.Losses, 26, sub);
            DrawFlatText(new Rect(FsTableX[5] - 45f, y, 90f, FsTableRow), (gd > 0 ? "+" : "") + gd.ToString(CultureInfo.InvariantCulture),
                26, true, mine ? Color.white : FlatInk, TextAnchor.MiddleCenter);
        }

        void DrawFsCell(float center, float y, int value, int size, Color color)
        {
            DrawFlatText(new Rect(center - 34f, y, 68f, FsTableRow), value.ToString(CultureInfo.InvariantCulture), size, true, color, TextAnchor.MiddleCenter);
        }

        // ---- 得点・アシスト・評価のタブ

        /// <summary>選んでいる選手（いなければ 1 位）の、一覧の中の番号。空なら -1。</summary>
        int SelectFsRank()
        {
            if (_nsRanks.Count == 0) return -1;
            for (int i = 0; i < _nsRanks.Count; i++)
                if (_nsRanks[i].Player.Id == _fsSelectedId) return i;
            _fsSelectedId = _nsRanks[0].Player.Id;
            return 0;
        }

        string FsValueLabel => _stadiumPage == StadiumPage.Assists ? "アシスト" : _stadiumPage == StadiumPage.Goals ? "得点" : "平均評価";

        string FsValue(NsRank r, bool unit)
        {
            if (_stadiumPage == StadiumPage.Ratings) return r.Average.ToString("0.00", CultureInfo.InvariantCulture);
            return r.Goals.ToString(CultureInfo.InvariantCulture) + (!unit ? "" : _stadiumPage == StadiumPage.Assists ? "本" : "点");
        }

        void DrawFsPlayer(int index)
        {
            if (index < 0) return;
            var r = _nsRanks[index];
            var player = r.Player;
            var group = PositionUtility.GroupOf(player.BestPosition());
            DrawFlatPerson(player, r.Club);

            DrawFlatText(new Rect(62f, 106f, 700f, 74f), player.Name ?? "", 56, true, Color.white, TextAnchor.MiddleLeft);
            var pos = new Rect(56f, 192f, 120f, 56f);
            NcRound(pos, FlatInk, 28f);
            DrawFlatText(pos, group.ToString(), 26, true, FlatYellow, TextAnchor.MiddleCenter);
            DrawFsGender(new Rect(190f, 196f, 48f, 48f), player);
            DrawFsEmblem(new Rect(254f, 192f, 56f, 56f), r.Club, true);
            DrawFlatText(new Rect(326f, 196f, 500f, 48f),
                (r.Club.Name ?? "") + "　" + player.Age.ToString(CultureInfo.InvariantCulture) + "歳", 28, true, Color.white, TextAnchor.MiddleLeft);

            var rank = new Rect(404f, 300f, 390f, 96f);
            NcRound(rank, Color.white, 36f);
            DrawFlatText(new Rect(rank.x + 30f, rank.y, 140f, rank.height), "リーグで", 28, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(rank.x + 170f, rank.y, rank.width - 202f, rank.height),
                (index + 1).ToString(CultureInfo.InvariantCulture) + "位", 52, true, FlatInk, TextAnchor.MiddleRight);

            var value = new Rect(404f, 416f, 372f, 130f);
            NcRound(value, FlatInk, 36f);
            DrawFlatText(new Rect(value.x + 30f, value.y, 130f, value.height), FsValueLabel, 28, true, FlatYellow, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(value.x + 164f, value.y, value.width - 196f, value.height), FsValue(r, true), 60, true, Color.white, TextAnchor.MiddleRight);

            var matches = new Rect(404f, 566f, 350f, 64f);
            NcRound(matches, Color.white, 32f);
            DrawFlatText(new Rect(matches.x + 30f, matches.y, 110f, matches.height), "試合数", 26, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(matches.x + 140f, matches.y, matches.width - 170f, matches.height),
                r.Matches.ToString(CultureInfo.InvariantCulture) + "試合", 30, true, FlatInk, TextAnchor.MiddleRight);
        }

        /// <summary>左下：同じランキングの、自クラブの選手の上から 3 人。</summary>
        void DrawFsOwnTop(Club club)
        {
            var box = new Rect(56f, 716f, 640f, 322f);
            NcRound(box, Color.white, 40f);
            DrawFsEmblem(new Rect(82f, 732f, 56f, 56f), club, false);
            DrawFlatText(new Rect(150f, 732f, 500f, 56f), "自クラブの上位3人", 26, true, FlatSub, TextAnchor.MiddleLeft);
            int shown = 0;
            for (int i = 0; i < _nsRanks.Count && shown < 3; i++)
            {
                var r = _nsRanks[i];
                if (!r.Own) continue;
                float y = 800f + shown * 74f;
                NcRound(new Rect(84f, y, 584f, 3f), FlatTrack, 1.5f);
                DrawFlatText(new Rect(84f, y + 3f, 92f, 71f), (i + 1).ToString(CultureInfo.InvariantCulture) + "位", 28, true, FlatSub, TextAnchor.MiddleLeft);
                DrawFlatText(new Rect(184f, y + 3f, 320f, 71f), r.Player.Name ?? "", 30, true, FlatInk, TextAnchor.MiddleLeft);
                DrawFlatText(new Rect(508f, y + 3f, 160f, 71f), FsValue(r, true), 34, true, FlatInk, TextAnchor.MiddleRight);
                shown++;
            }

            if (shown == 0)
                DrawFlatText(new Rect(84f, 800f, 584f, 220f), "まだいません", 28, true, FlatSub, TextAnchor.MiddleCenter);
        }

        void DrawFsRanking()
        {
            if (_nsRanks.Count == 0)
            {
                DrawFlatText(new Rect(900f, 136f, 964f, 300f),
                    _stadiumPage == StadiumPage.Assists ? "まだアシストはありません。" : _stadiumPage == StadiumPage.Goals ? "まだ得点はありません。" : "まだ評価はありません。",
                    30, true, FlatSub, TextAnchor.MiddleCenter);
                return;
            }

            DrawFlatText(new Rect(904f, 100f, 80f, 28f), "順位", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(984f, 100f, 110f, 28f), "ポジション", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1156f, 100f, 200f, 28f), "選手", 20, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(1396f, 100f, 80f, 28f), "年齢", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1535f, 100f, 100f, 28f), "クラブ", 20, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(1690f, 100f, 80f, 28f), "試合", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1756f, 100f, 100f, 28f), FsValueLabel, 20, true, FlatInk, TextAnchor.MiddleCenter);

            float content = FsContent(_nsRanks.Count, FsRankRow, FsRankStride);
            int clicked = UpdateNcScroll(content, _nsRanks.Count, FsRows, FsTrack, FsRankRow, FsRankStride, ref _nsRankScroll);
            if (clicked >= 0) _fsSelectedId = _nsRanks[clicked].Player.Id;
            GUI.BeginGroup(FsRows);
            for (int i = 0; i < _nsRanks.Count; i++)
            {
                float y = i * FsRankStride - _nsRankScroll;
                if (y + FsRankRow < 0f || y > FsRows.height) continue;
                DrawFsRankRow(_nsRanks[i], i + 1, y);
            }

            GUI.EndGroup();
            DrawFlatScrollbar(content, _nsRankScroll, FsRows, FsTrack);
        }

        void DrawFsRankRow(NsRank r, int rank, float y)
        {
            var player = r.Player;
            bool selected = player.Id == _fsSelectedId;
            var row = selected ? new Rect(0f, y, 996f, FsRankRow) : new Rect(32f, y, 964f, FsRankRow);
            NcRound(row, selected ? FlatInk : Color.white, FsRankRow * 0.5f);
            if (r.Own) NcOutline(row, FlatYellow, 5f, FsRankRow * 0.5f);
            if (selected) DrawFsArrow(y + (FsRankRow - 36f) * 0.5f);
            Color ink = selected ? Color.white : FlatInk;
            Color sub = selected ? FlatNavSub : FlatSub;

            DrawFsRankDisc(new Rect(44f, y + 17f, 68f, 68f), rank, 34);
            var group = PositionUtility.GroupOf(player.BestPosition());
            Color fill, band, text;
            FlatPositionColors(group, out fill, out band, out text);
            var pos = new Rect(126f, y + 22f, 90f, 58f);
            NcRound(pos, fill, 29f);
            DrawFlatText(pos, group.ToString(), 26, true, text, TextAnchor.MiddleCenter);
            DrawFsGender(new Rect(228f, y + 27f, 48f, 48f), player);
            DrawFlatText(new Rect(290f, y, 246f, FsRankRow), player.Name ?? "", 30, true, ink, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(537f, y, 60f, FsRankRow), player.Age.ToString(CultureInfo.InvariantCulture), 24, true, sub, TextAnchor.MiddleCenter);
            DrawFsEmblem(new Rect(606f, y + 23f, 56f, 56f), r.Club, selected);
            DrawFlatClubName(new Rect(671f, y, 160f, FsRankRow), r.Club.Name, 22, 18, ink);
            DrawFlatText(new Rect(832f, y, 60f, FsRankRow), r.Matches.ToString(CultureInfo.InvariantCulture), 24, true, sub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(888f, y, 92f, FsRankRow), FsValue(r, false), 38, true, selected ? FlatYellow : FlatInk, TextAnchor.MiddleCenter);
        }

        // ---- 部品

        static float FsContent(int count, float row, float stride)
        {
            return count == 0 ? 0f : count * stride - (stride - row);
        }

        void DrawFsArrow(float y)
        {
            if (_flatArrow == null) return;
            var previous = GUI.color;
            GUI.color = FlatYellow;
            GUI.DrawTexture(new Rect(14f, y, 24f, 36f), _flatArrow, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        void DrawFsRankDisc(Rect disc, int rank, int size)
        {
            NcRound(disc, rank == 1 ? FsRank1 : rank == 2 ? FsRank2 : rank == 3 ? FsRank3 : FsRankOther, disc.width * 0.5f);
            DrawFlatText(new Rect(disc.x + 6f, disc.y, disc.width - 12f, disc.height), rank.ToString(CultureInfo.InvariantCulture), size, true, FlatInk, TextAnchor.MiddleCenter);
        }

        void DrawFsGender(Rect disc, Player player)
        {
            bool female = player.Gender == Gender.Female;
            NcRound(disc, female ? NcFemaleFill : NcMaleFill, disc.width * 0.5f);
            DrawFlatTextRaw(disc, female ? "F" : "M", 22, true, female ? NcFemaleText : NcMaleText, TextAnchor.MiddleCenter);
        }

        /// <summary>エンブレム。plate が true なら白い丸の上に置く（濃い色・黄色の上で見えるように）。</summary>
        void DrawFsEmblem(Rect disc, Club club, bool plate)
        {
            if (club == null) return;
            if (plate) NcRound(disc, Color.white, disc.width * 0.5f);
            DrawFitEmblem(disc, plate ? disc.width - 8f : disc.width, EmblemOf(club), club.EmblemIndex - 1);
        }
    }
}
