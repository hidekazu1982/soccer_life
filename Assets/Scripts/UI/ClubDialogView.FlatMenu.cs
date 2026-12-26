using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// MENU の画面（フラットデザイン。T-091）。
    /// T-086 の共通枠（上の帯・左の斜めの面・右の地）を使い回し、クラブ情報・行き先・音量・表示設定・データリセットを出す。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        static readonly float[] DistancePresets = { 70f, 100f, 140f };
        static readonly string[] DistanceLabels = { "近い", "ふつう", "遠い" };
        static readonly float[] AnglePresets = { 25f, 35f, 45f };
        static readonly string[] AngleLabels = { "低め", "ふつう", "高め" };

        const float MenuRowX = 900f;
        const float MenuRowWidth = 964f;
        const float MenuRowHeight = 116f;
        const float MenuRowStartY = 120f;
        const float MenuRowStride = 136f;
        const float MenuRowRadius = 36f;
        const float MenuControlOffsetX = 380f;
        const float MenuControlRightMargin = 36f;

        void DrawFlatMenu(GameSession session, Club club)
        {
            EnsureFlatResources();
            DrawFlatBackdrop(FlatPosDf, FlatPosDfBand);

            bool interactive = !_confirmReset;
            if (club != null)
                DrawFlatMenuLeft(session, club, interactive);

            DrawFlatMenuRight(interactive);

            if (session != null && session.GameOver)
                DrawFlatText(new Rect(868f, 90f, 996f, 24f), "資金ショートのためゲームオーバーです。", 20, true, FlatDangerText, TextAnchor.MiddleCenter);

            DrawFlatTopBar("メニュー", club, false, interactive);

            if (_confirmReset)
                DrawFlatResetConfirm();
        }

        void DrawFlatMenuLeft(GameSession session, Club club, bool interactive)
        {
            // エンブレムの白い丸 (56, 124, 200)
            var emblemDisc = new Rect(56f, 124f, 200f, 200f);
            NcRound(emblemDisc, Color.white, emblemDisc.width * 0.5f);
            DrawFitEmblem(emblemDisc, 164f, EmblemOf(club), club.EmblemIndex - 1);

            // クラブ名 (288, 134, 520 幅、52px 白)
            DrawFlatText(new Rect(288f, 134f, 520f, 68f), club.Name ?? "", 52, true, Color.white, TextAnchor.MiddleLeft, 18);

            // リーグLV の札 (288, 214, 216×60、#22304A に黄色)
            var leagueRect = new Rect(288f, 214f, 216f, 60f);
            NcRound(leagueRect, FlatInk, leagueRect.height * 0.5f);
            DrawFlatText(new Rect(leagueRect.x + 12f, leagueRect.y, leagueRect.width - 24f, leagueRect.height),
                "リーグLV " + session.LeagueLevel.ToString(CultureInfo.InvariantCulture), 26, true, FlatYellow, TextAnchor.MiddleCenter);

            // 戦績：「8勝 3分 4敗　勝ち点27」(288, 304 が中心、26px 白)
            string record = club.Wins.ToString(CultureInfo.InvariantCulture) + "勝 "
                            + club.Draws.ToString(CultureInfo.InvariantCulture) + "分 "
                            + club.Losses.ToString(CultureInfo.InvariantCulture) + "敗　勝ち点"
                            + club.LeaguePoints.ToString(CultureInfo.InvariantCulture);
            DrawFlatText(new Rect(288f, 284f, 480f, 40f), record, 26, true, Color.white, TextAnchor.MiddleLeft, 16);

            // 総合力 (56, 356, 700×70)
            DrawFlatMenuStatPill(new Rect(56f, 356f, 700f, 70f), "総合力", FormatRating(club));

            // 選手 (56, 440, 685×70)
            string squadCount = (club.Squad != null ? club.Squad.Count : 0).ToString(CultureInfo.InvariantCulture)
                                + " / " + ClubMath.SquadLimit.ToString(CultureInfo.InvariantCulture) + "人";
            DrawFlatMenuStatPill(new Rect(56f, 440f, 685f, 70f), "選手", squadCount);

            // 秘書の提案 (56, 540, 662×112、#22304A)
            var secRect = new Rect(56f, 540f, 662f, 112f);
            NcRound(secRect, FlatInk, 28f);
            DrawFlatTextRaw(new Rect(secRect.x + 28f, secRect.y + 14f, secRect.width - 56f, 30f), "秘書の提案", 22, true, FlatYellow, TextAnchor.MiddleLeft);
            string secBody = MenuSecretaryBody(session, club);
            DrawFlatWrappedText(new Rect(secRect.x + 28f, secRect.y + 46f, secRect.width - 56f, 56f), secBody, 26, 15, true, Color.white, TextAnchor.MiddleLeft);

            // 行き先のボタン 3 つ
            if (DrawFlatMenuPlaceButton(new Rect(56f, 700f, 636f, 100f), "スタジアム", FlatPosDf, interactive))
                Open(Kind.Stadium);
            if (DrawFlatMenuPlaceButton(new Rect(56f, 820f, 614f, 100f), "練習場", FlatPosFw, interactive))
                Open(Kind.Training);
            if (DrawFlatMenuPlaceButton(new Rect(56f, 940f, 592f, 100f), "クラブハウス", FlatColorClubhouse, interactive))
                Open(Kind.Clubhouse);
        }

        void DrawFlatMenuStatPill(Rect rect, string label, string value)
        {
            NcRound(rect, Color.white, rect.height * 0.5f);
            DrawFlatTextRaw(new Rect(rect.x + 32f, rect.y, 140f, rect.height), label, 24, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(rect.x + 172f, rect.y, rect.width - 204f, rect.height), value, 34, true, FlatInk, TextAnchor.MiddleRight, 18);
        }

        static string MenuSecretaryBody(GameSession session, Club club)
        {
            string line = SecretaryLine(session, club) ?? "";
            const string prefix = "秘書の提案: ";
            if (line.StartsWith(prefix))
                return line.Substring(prefix.Length);
            return line;
        }

        bool DrawFlatMenuPlaceButton(Rect rect, string label, Color discColor, bool interactive)
        {
            NcRound(rect, Color.white, rect.height * 0.5f);
            float discSize = rect.height - 24f;
            var disc = new Rect(rect.x + 12f, rect.y + 12f, discSize, discSize);
            NcRound(disc, discColor, discSize * 0.5f);
            DrawFlatChevronRight(disc, Color.white);
            DrawFlatText(new Rect(disc.xMax + 26f, rect.y, rect.xMax - disc.xMax - 52f, rect.height), label, 34, true, FlatInk, TextAnchor.MiddleLeft);
            return interactive && GUI.Button(rect, GUIContent.none, _hit);
        }

        /// <summary>丸の中に太い白の右向き矢印「>」を 2 本の棒で描く。</summary>
        static void DrawFlatChevronRight(Rect box, Color color)
        {
            var prevMatrix = GUI.matrix;
            float cx = box.center.x + 2f;
            float cy = box.center.y;
            float len = box.width * 0.28f;
            float thick = 6f;
            float offset = len * 0.34f;

            // 上半分の棒（左上 → 右中）
            var upperCenter = new Vector2(cx, cy - offset);
            var upperBar = new Rect(upperCenter.x - len * 0.5f, upperCenter.y - thick * 0.5f, len, thick);
            GUI.matrix = prevMatrix
                         * Matrix4x4.Translate(new Vector3(upperCenter.x, upperCenter.y, 0f))
                         * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 45f))
                         * Matrix4x4.Translate(new Vector3(-upperCenter.x, -upperCenter.y, 0f));
            NcRound(upperBar, color, thick * 0.5f);

            // 下半分の棒（左下 → 右中）
            var lowerCenter = new Vector2(cx, cy + offset);
            var lowerBar = new Rect(lowerCenter.x - len * 0.5f, lowerCenter.y - thick * 0.5f, len, thick);
            GUI.matrix = prevMatrix
                         * Matrix4x4.Translate(new Vector3(lowerCenter.x, lowerCenter.y, 0f))
                         * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -45f))
                         * Matrix4x4.Translate(new Vector3(-lowerCenter.x, -lowerCenter.y, 0f));
            NcRound(lowerBar, color, thick * 0.5f);

            GUI.matrix = prevMatrix;
        }

        void DrawFlatMenuRight(bool interactive)
        {
            // Row 0: 音量
            DrawFlatMenuVolumeRow(MenuRowRect(0), interactive);

            // Row 1: メイン画面（2D / 3D）
            bool has3d = Main3DHook.CreateCrowd != null;
            bool is3d = Main3DHook.UseMain3D;
            var mainRow = MenuRowRect(1);
            DrawFlatMenuRowShell(mainRow, "メイン画面", null);
            var mainArea = MenuControlArea(mainRow);
            const float gap2 = 16f;
            float w2 = (mainArea.width - gap2) * 0.5f;
            if (DrawFlatMenuChoice(new Rect(mainArea.x, mainArea.y, w2, mainArea.height), "2D", !is3d, interactive))
            {
                ReleasePortrait();
                OnSetMainView3D?.Invoke(false);
            }
            if (DrawFlatMenuChoice(new Rect(mainArea.x + w2 + gap2, mainArea.y, w2, mainArea.height), "3D", is3d, interactive && has3d))
            {
                ReleasePortrait();
                OnSetMainView3D?.Invoke(true);
            }

            // Row 2: カメラの距離（近い / ふつう / 遠い）
            bool camEnabled = is3d && has3d;
            float curDist = Main3DHook.GetMainDistance != null
                ? Main3DHook.GetMainDistance()
                : PlayerPrefs.GetFloat("main3d_distance", 100f);
            var distRow = MenuRowRect(2);
            DrawFlatMenuRowShell(distRow, "カメラの距離", null);
            var distArea = MenuControlArea(distRow);
            const float gap3 = 14f;
            float w3 = (distArea.width - gap3 * 2f) / 3f;
            for (int i = 0; i < DistancePresets.Length; i++)
            {
                bool active = camEnabled && Mathf.Abs(curDist - DistancePresets[i]) < 0.5f;
                var r = new Rect(distArea.x + i * (w3 + gap3), distArea.y, w3, distArea.height);
                if (DrawFlatMenuChoice(r, DistanceLabels[i], active, interactive && camEnabled))
                    Main3DHook.SetMainDistance?.Invoke(DistancePresets[i]);
            }

            // Row 3: カメラの角度（低め / ふつう / 高め）
            float curAngle = Main3DHook.GetMainAngle != null
                ? Main3DHook.GetMainAngle()
                : PlayerPrefs.GetFloat("main3d_angle", 35f);
            var angleRow = MenuRowRect(3);
            DrawFlatMenuRowShell(angleRow, "カメラの角度", null);
            var angleArea = MenuControlArea(angleRow);
            for (int i = 0; i < AnglePresets.Length; i++)
            {
                bool active = camEnabled && Mathf.Abs(curAngle - AnglePresets[i]) < 0.5f;
                var r = new Rect(angleArea.x + i * (w3 + gap3), angleArea.y, w3, angleArea.height);
                if (DrawFlatMenuChoice(r, AngleLabels[i], active, interactive && camEnabled))
                    Main3DHook.SetMainAngle?.Invoke(AnglePresets[i]);
            }

            // Row 4: 試合画面（2D / 3D、小さく「次の試合から」）
            bool hasMatch3d = Main3DHook.MatchScene != null;
            bool match3d = MatchScreenView.Wants3D();
            var matchRow = MenuRowRect(4);
            DrawFlatMenuRowShell(matchRow, "試合画面", "次の試合から");
            var matchArea = MenuControlArea(matchRow);
            if (DrawFlatMenuChoice(new Rect(matchArea.x, matchArea.y, w2, matchArea.height), "2D", !match3d, interactive))
                SetMatchView3D(false);
            if (DrawFlatMenuChoice(new Rect(matchArea.x + w2 + gap2, matchArea.y, w2, matchArea.height), "3D", match3d, interactive && hasMatch3d))
                SetMatchView3D(true);

            // 右下：「進行は自動で保存されます。」と「データをリセット」(1504, 964, 360×72)
            DrawFlatText(new Rect(MenuRowX, 964f, 580f, 72f), "進行は自動で保存されます。", 24, true, FlatSub, TextAnchor.MiddleLeft);
            if (DrawFlatPillButton(new Rect(1504f, 964f, 360f, 72f), "データをリセット", Color.white, FlatDangerText, interactive, 26))
                _confirmReset = true;
        }

        static Rect MenuRowRect(int index)
        {
            return new Rect(MenuRowX, MenuRowStartY + index * MenuRowStride, MenuRowWidth, MenuRowHeight);
        }

        static Rect MenuControlArea(Rect row)
        {
            float left = row.x + MenuControlOffsetX;
            float width = row.xMax - MenuControlRightMargin - left;
            const float h = 64f;
            return new Rect(left, row.center.y - h * 0.5f, width, h);
        }

        void DrawFlatMenuRowShell(Rect row, string title, string subtitle)
        {
            NcRound(row, Color.white, MenuRowRadius);
            float labelW = MenuControlOffsetX - 52f;
            if (string.IsNullOrEmpty(subtitle))
            {
                DrawFlatText(new Rect(row.x + 36f, row.y, labelW, row.height), title, 30, true, FlatInk, TextAnchor.MiddleLeft);
            }
            else
            {
                DrawFlatText(new Rect(row.x + 36f, row.y + 20f, labelW, 44f), title, 30, true, FlatInk, TextAnchor.MiddleLeft);
                DrawFlatText(new Rect(row.x + 36f, row.y + 64f, labelW, 30f), subtitle, 20, true, FlatSub, TextAnchor.MiddleLeft);
            }
        }

        bool DrawFlatMenuChoice(Rect rect, string label, bool selected, bool enabled)
        {
            var fill = selected ? FlatYellow : FlatTrack;
            var text = selected ? FlatInk : FlatSub;
            return DrawFlatPillButton(rect, label, fill, text, enabled, 26);
        }

        void DrawFlatMenuVolumeRow(Rect row, bool interactive)
        {
            DrawFlatMenuRowShell(row, "音量", null);

            float vol = Bgm != null ? Mathf.Clamp01(Bgm.UserVolume) : 0f;
            int percent = Mathf.RoundToInt(vol * 100f);

            // 溝（x+380 から幅 420、高さ 20）
            const float trackW = 420f;
            const float trackH = 20f;
            var track = new Rect(row.x + MenuControlOffsetX, row.center.y - trackH * 0.5f, trackW, trackH);
            NcRound(track, FlatTrack, trackH * 0.5f);
            if (vol > 0.001f)
            {
                float fillW = Mathf.Min(track.width, Mathf.Max(trackH, track.width * vol));
                NcRound(new Rect(track.x, track.y, fillW, track.height), FlatPosFw, trackH * 0.5f);
            }

            // つまみ（白いふち 40px の中に #22304A の丸 30px）
            float knobX = track.x + track.width * vol;
            const float knobOuter = 40f;
            const float knobInner = 30f;
            NcRound(new Rect(knobX - knobOuter * 0.5f, track.center.y - knobOuter * 0.5f, knobOuter, knobOuter), Color.white, knobOuter * 0.5f);
            NcRound(new Rect(knobX - knobInner * 0.5f, track.center.y - knobInner * 0.5f, knobInner, knobInner), FlatInk, knobInner * 0.5f);

            // 値「70%」
            float valueX = track.xMax + 16f;
            float valueW = row.xMax - MenuControlRightMargin - valueX;
            DrawFlatText(new Rect(valueX, row.y, valueW, row.height), percent.ToString(CultureInfo.InvariantCulture) + "%", 32, true, FlatInk, TextAnchor.MiddleRight);

            if (!interactive || Bgm == null)
            {
                _volumeDragging = false;
                return;
            }

            var hit = new Rect(track.x - 20f, row.center.y - 34f, track.width + 40f, 68f);
            var pointer = Event.current;
            if (pointer == null) return;
            var mouse = pointer.mousePosition;
            if (pointer.type == EventType.MouseDown && pointer.button == 0 && hit.Contains(mouse))
            {
                _volumeDragging = true;
                Bgm.SetUserVolume((mouse.x - track.x) / track.width);
                pointer.Use();
            }
            else if (_volumeDragging && pointer.button == 0 && (pointer.type == EventType.MouseDrag || pointer.type == EventType.MouseUp))
            {
                Bgm.SetUserVolume((mouse.x - track.x) / track.width);
                if (pointer.type == EventType.MouseUp) _volumeDragging = false;
                pointer.Use();
            }
            else if (_volumeDragging && !Input.GetMouseButton(0))
            {
                _volumeDragging = false;
            }
        }

        void DrawFlatResetConfirm()
        {
            var prev = GUI.color;
            var screen = FlatScreenRect();
            GUI.color = new Color(FlatInk.r, FlatInk.g, FlatInk.b, 0.55f);
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var panel = new Rect(480f, 340f, 960f, 380f);
            NcBox(panel, Color.white, FlatInk, 6f, 40f);
            DrawFlatText(new Rect(panel.x + 40f, panel.y + 32f, panel.width - 80f, 44f), "データをリセット", 32, true, FlatInk, TextAnchor.MiddleCenter);
            DrawFlatWrappedText(
                new Rect(panel.x + 48f, panel.y + 92f, panel.width - 96f, 152f),
                "セーブデータを消して、クラブ選択からやり直します。\nこの操作は取り消せません。",
                26, 16, false, FlatInk, TextAnchor.MiddleCenter);

            var cancelRect = new Rect(panel.x + 148f, panel.yMax - 96f, 280f, 64f);
            var okRect = new Rect(panel.xMax - 148f - 280f, panel.yMax - 96f, 280f, 64f);

            var pointer = Event.current;
            if (pointer != null && pointer.type == EventType.MouseUp && pointer.button == 0 && !panel.Contains(pointer.mousePosition))
            {
                _confirmReset = false;
                pointer.Use();
                GUI.color = prev;
                return;
            }

            if (DrawFlatPillButton(cancelRect, "キャンセル", FlatTrack, FlatInk, true, 26))
                _confirmReset = false;
            if (DrawFlatPillButton(okRect, "消去する", FlatPosGk, Color.white, true, 26))
            {
                _confirmReset = false;
                _resetRequested = true;
                Close();
            }

            GUI.color = prev;
        }

        static void SetMatchView3D(bool on)
        {
            PlayerPrefs.SetInt(MatchScreenView.View3DPrefKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
