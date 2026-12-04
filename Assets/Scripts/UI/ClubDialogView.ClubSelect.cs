using System;
using SoccerClub.World;
using UnityEngine;
using Vector4 = UnityEngine.Vector4;

namespace SoccerClub.UI
{
    /// <summary>
    /// 初回のクラブ選択（版 1.92。Figma の clubselect_redesign）。
    /// ロッカールームの背景を暗くし、試合後の画面と同じクリーム色の枠に看板「クラブを選ぶ」。
    /// 左：20 クラブのエンブレムだけのカード（5 列 × 4 段。選択中は黄色の縁）。
    /// 右：「選んだクラブ」（小さいエンブレムとクラブ名、選んだクラブのユニフォームを着た正面の立ち絵、
    /// スタート時の戦力「中堅」、説明）。右下の黄色いボタン「このクラブで始める ▶」で開始。
    /// カードのダブルクリックでも開始する。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        static readonly Rect CsDialog = new Rect(160f, 42f, 1600f, 898f);
        static readonly Rect CsStitch = new Rect(176f, 58f, 1568f, 866f);
        static readonly Rect CsPlank = new Rect(690f, 20f, 540f, 76f);
        static readonly Rect CsPrompt = new Rect(200f, 112f, 600f, 32f);
        const float CsGridX = 200f;
        const float CsGridY = 158f;
        const float CsCardW = 200f;
        const float CsCardH = 172f;
        const float CsGap = 10f;
        const int CsColumns = 5;
        static readonly Rect CsInfo = new Rect(1270f, 118f, 450f, 809f);
        static readonly Rect CsHeader = new Rect(1296f, 196f, 398f, 72f);
        static readonly Rect CsStage = new Rect(1296f, 286f, 398f, 420f);
        static readonly Rect CsStrength = new Rect(1296f, 724f, 398f, 65f);
        static readonly Rect CsNote = new Rect(1296f, 807f, 398f, 90f);
        static readonly Rect CsStart = new Rect(1468f, 966f, 420f, 84f);

        static readonly Color CsSelectedFill = Hex(0xFFF4D6);
        static readonly Color CsNoteText = Hex(0x5A4632);
        static readonly Color32 CsModelHair = new Color32(0x4F, 0x9A, 0x6A, 255);
        const string CsModelId = "clubselect_model";

        int _csSelected;
        Texture2D _csStand;
        int _csStandClub = -1;
        GUIStyle _csNote;

        /// <summary>開始が確定したフレームだけ true。clubIndex は 0〜19。emblem は 0 始まりの番号で画像を返す。</summary>
        public bool DrawClubSelect(Font font, Func<int, Texture2D> emblem, out int clubIndex)
        {
            EnsurePmStyles(font);
            if (_csNote == null || _csNote.font != _font)
            {
                _csNote = new GUIStyle(_ncCellLeft)
                {
                    fontSize = 18,
                    wordWrap = true,
                    alignment = TextAnchor.UpperLeft,
                    clipping = TextClipping.Clip
                };
                _csNote.normal.textColor = CsNoteText;
            }

            int count = WorldFactory.ClubNames.Length;
            _csSelected = Mathf.Clamp(_csSelected, 0, Mathf.Max(0, count - 1));

            MatchBackdrop.Draw(new Color(0f, 0f, 0f, 0.35f));
            DrawCsFrame();

            bool start = DrawCsCards(emblem, count);
            DrawCsInfo(emblem, count);
            if (DrawCsStart()) start = true;

            GUI.color = Color.white;
            clubIndex = _csSelected;
            if (start && count > 0)
            {
                ReleaseCsStand();
                return true;
            }

            return false;
        }

        void DrawCsFrame()
        {
            NcRound(new Rect(CsDialog.x, CsDialog.y + 10f, CsDialog.width, CsDialog.height), NcShade(0.35f), 36f);
            NcBox(CsDialog, NcCream, NcDarkBrown, 6f, 36f);
            NcDashedRect(CsStitch, NcStitchColor, 3f, 24f, 14f, 10f);

            NcRound(new Rect(CsPlank.x, CsPlank.y + 5f, CsPlank.width, CsPlank.height), NcShade(0.4f), 38f);
            GUI.DrawTexture(CsPlank, NcPlankTexture(), ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 38f);
            NcOutline(CsPlank, NcDarkBrown, 5f, 38f);
            GUI.Label(CsPlank, "クラブを選ぶ", _ncTitle);
        }

        bool DrawCsCards(Func<int, Texture2D> emblem, int count)
        {
            PmSmall(CsPrompt, "クラブを1つ選んでください", NcHeadBrown, 22);
            bool start = false;
            for (int i = 0; i < count; i++)
            {
                var card = new Rect(CsGridX + (i % CsColumns) * (CsCardW + CsGap), CsGridY + (i / CsColumns) * (CsCardH + CsGap), CsCardW, CsCardH);
                bool selected = i == _csSelected;
                if (selected)
                {
                    NcRound(new Rect(card.x - 4f, card.y, card.width + 8f, card.height + 8f), new Color(NcYellow.r, NcYellow.g, NcYellow.b, 0.35f), 20f);
                    NcBox(card, CsSelectedFill, NcYellow, 5f, 16f);
                }
                else
                {
                    NcBox(card, NcListRow, NcRowLine, 2f, 16f);
                }

                var texture = emblem != null ? emblem(i) : null;
                if (texture != null)
                    GUI.DrawTexture(new Rect(card.x + 12f, card.y + 20f, 176f, 132f), texture, ScaleMode.ScaleToFit, true);

                if (GUI.Button(card, GUIContent.none, _pmHit))
                {
                    if (selected && Event.current != null && Event.current.clickCount >= 2) start = true;
                    _csSelected = i;
                }
            }

            return start;
        }

        void DrawCsInfo(Func<int, Texture2D> emblem, int count)
        {
            DrawPmPanel(CsInfo, "選んだクラブ");
            if (count == 0) return;

            // 小さいエンブレムとクラブ名を、まとめて中央に置く。
            string name = WorldFactory.ClubNames[_csSelected] ?? "";
            var bold = _ncCellLeft;
            int previous = bold.fontSize;
            bold.fontSize = 34;
            float nameWidth = Mathf.Min(CsHeader.width - 112f, bold.CalcSize(new GUIContent(name)).x + 4f);
            bold.fontSize = previous;
            float left = CsHeader.x + (CsHeader.width - (96f + 16f + nameWidth)) * 0.5f;
            var texture = emblem != null ? emblem(_csSelected) : null;
            if (texture != null)
                GUI.DrawTexture(new Rect(left, CsHeader.y, 96f, 72f), texture, ScaleMode.ScaleToFit, true);
            PmSmall(new Rect(left + 112f, CsHeader.y, nameWidth, CsHeader.height), name, NcDarkBrown, 34);

            // ユニフォーム：選んだクラブの 3 色を着た正面の立ち絵。
            NcBox(CsStage, NcListRow, NcRowLine, 2f, 14f);
            PmSmall(new Rect(CsStage.x + 20f, CsStage.y + 14f, 200f, 34f), "ユニフォーム", NcDarkBrown, 22);
            NcRound(new Rect(CsStage.x + 79f, CsStage.y + 368f, 240f, 40f), new Color(NcDarkBrown.r, NcDarkBrown.g, NcDarkBrown.b, 0.12f), 20f);
            var stand = CsStandFor(_csSelected);
            if (stand != null)
            {
                float h = 360f;
                float w = h * (stand.width / (float)stand.height);
                var rect = new Rect(CsStage.center.x - w * 0.5f, CsStage.y + 392f - h, w, h);
                GUI.BeginGroup(new Rect(CsStage.x + 2f, CsStage.y + 2f, CsStage.width - 4f, CsStage.height - 4f));
                GUI.DrawTexture(new Rect(rect.x - CsStage.x - 2f, rect.y - CsStage.y - 2f, w, h), stand, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
            }

            // スタート時の戦力（どのクラブでも中堅）。
            NcBox(CsStrength, NcListRow, NcRowLine, 2f, 14f);
            PmSmall(new Rect(CsStrength.x + 20f, CsStrength.y, 240f, CsStrength.height), "スタート時の戦力", NcHeadBrown, 20);
            var badge = new Rect(CsStrength.xMax - 92f, CsStrength.y + 14f, 72f, 37f);
            NcRound(badge, NcYellow, 18.5f);
            NsSmallLabel(badge, "中堅", 20, NcDarkBrown);

            GUI.Label(CsNote, "どのクラブを選んでも、スタート時の戦力は同じです。ちがうのは、クラブ名・エンブレム・ユニフォームの色。", _csNote);
        }

        bool DrawCsStart()
        {
            var rect = CsStart;
            NcRound(new Rect(rect.x, rect.y + 5f, rect.width, rect.height), NcShade(0.4f), rect.height * 0.5f);
            NcBox(rect, NcYellow, NcDarkBrown, 5f, rect.height * 0.5f);
            int previous = _ncBold.fontSize;
            _ncBold.fontSize = 34;
            NcLabel(rect, "このクラブで始める ▶", _ncBold, NcDarkBrown);
            _ncBold.fontSize = previous;
            return GUI.Button(rect, GUIContent.none, _pmHit);
        }

        Texture2D CsStandFor(int clubIndex)
        {
            if (_csStand != null && _csStandClub == clubIndex) return _csStand;
            ReleaseCsStand();
            if (!_avatars.Ready) _avatars.Load();
            if (!_avatars.Ready) return null;
            _csStand = _avatars.CreateStand(CsModelId, AvatarLibrary.Kit(clubIndex + 1), CsModelHair, AvatarLibrary.SheetHeight / 2);
            _csStandClub = clubIndex;
            return _csStand;
        }

        void ReleaseCsStand()
        {
            if (_csStand != null) UnityEngine.Object.Destroy(_csStand);
            _csStand = null;
            _csStandClub = -1;
        }
    }
}
