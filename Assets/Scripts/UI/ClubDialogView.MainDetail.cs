using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Personnel;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// メイン画面でキャラ（選手・現場スタッフ・フロント）をタップしたときの詳細（T-090 フラットデザイン）。
    /// クラブハウスの左の面（DrawFlatPlayerLeft・DrawFlatStaffLeft・DrawFlatFrontLeftBody）を同じコードで描く。
    /// ・面は (0, 96) から下（上の帯の下にもぐる）。横長画面では左端に寄せ、左余白を面の色で埋める。
    /// ・名前は x 204・幅 560（エンブレムを避ける）。✕ は白い丸 (788, 108, 64)。
    /// ・フロントの「交代する」「解雇する」は出さない。事業部の人だけ下に「施設のレベルアップを相談する」(56, 1000, 480×64)。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        const float MainDetailTopY = 96f;
        const float MainDetailNameX = 204f;
        const float MainDetailNameWidth = 560f;
        static readonly Rect MainDetailCloseRect = new Rect(788f, 108f, 64f, 64f);
        static readonly Rect MainDetailActionRect = new Rect(56f, 1000f, 480f, 64f);
        static readonly Rect MainDetailActionBox = new Rect(56f, 772f, 630f, 216f);

        string _mainDetailId;

        /// <summary>詳細を開くたびに小タブ・スクロール・吹き出し説明を最初の状態へ戻す。</summary>
        public void ResetMainDetail()
        {
            _flatPlayerSubTab = FlatPlayerSubTab.Stats;
            _flatStaffSubTab = 0;
            _flatFrontSubTab = 0;
            _flatProfileScroll = 0f;
            _flatProfilePress = false;
            _flatProfileMoved = false;
            ClearNcTalk();
            AvatarPhotos.RestartLive();
        }

        /// <summary>横長画面では左端＋インカメラ分へ寄せ、16:9／縦長では 0 に置く基準 X。</summary>
        static float MainDetailOriginX()
        {
            float hx = GameRunner.HorizontalEdgeInset;
            if (hx <= 0.5f) return 0f;
            return Mathf.Min(0f, -hx + GameRunner.LeftCameraInset);
        }

        /// <summary>chrome 座標の点がメイン詳細の斜めの面（＋左余白）の上にあるか。</summary>
        public static bool HitsMainDetail(Vector2 chrome)
        {
            float hx = GameRunner.HorizontalEdgeInset;
            float vy = GameRunner.VerticalEdgeInset;
            float top = MainDetailTopY - vy;
            if (chrome.y < top || chrome.y > GameRunner.ReferenceHeight + vy) return false;
            if (chrome.x < -hx) return false;

            float originX = MainDetailOriginX();
            float t = Mathf.Clamp01((chrome.y - FlatTopBarHeight) / FlatSlabHeight);
            float rightEdge = originX + Mathf.Lerp(FlatSlabWidth, FlatSlabBottomX, t);
            return chrome.x <= rightEdge;
        }

        /// <summary>
        /// メイン画面（および交渉中の選手詳細）のフラット詳細を描く。
        /// action に文言を渡すと、下の段に黄色の丸いボタン (56, 1000, 480×64) を出し、中身の箱を縮める。
        /// close は右上の ✕、acted は action のボタンが押されたとき true。
        /// </summary>
        public void DrawMainDetail(GameSession session, Font font, Club club, Player player, StaffMember staff,
            string action, out bool close, out bool acted)
        {
            close = false;
            acted = false;
            if (session == null || (player == null && staff == null)) return;
            EnsureStyles(font);
            EnsureNcStyles();
            EnsureFlatResources();

            string currentId = player != null ? player.Id : staff.Id;
            if (_mainDetailId != currentId)
            {
                _mainDetailId = currentId;
                ResetMainDetail();
            }

            Color slabColor;
            Color bandColor;
            if (player != null)
            {
                if (club != null) club.EnsureShirtNumbers();
                Color unused;
                FlatPositionColors(PositionUtility.GroupOf(player.BestPosition()), out slabColor, out bandColor, out unused);
            }
            else if (staff.IsFrontOffice)
            {
                slabColor = FlatFrontSlab;
                bandColor = FlatFrontBand;
            }
            else
            {
                slabColor = FlatStaffSlab;
                bandColor = FlatStaffBand;
            }

            float hx = GameRunner.HorizontalEdgeInset;
            float vy = GameRunner.VerticalEdgeInset;
            float originX = MainDetailOriginX();

            var prevColor = GUI.color;

            // y = 96 - vy から下を面の領域とする（16:9／横長は y >= 96 で上の帯の下にもぐる）。
            // ネストした GUI.BeginGroup で座標変換することで、GUI.matrix を触らずに Event.current.mousePosition も一致させる。
            float clipTop = MainDetailTopY - vy;
            float clipLeft = -hx;
            float clipWidth = originX + FlatSlabWidth - clipLeft + 4f;
            float clipHeight = GameRunner.ReferenceHeight + vy - clipTop + 2f;

            GUI.BeginGroup(new Rect(clipLeft, clipTop, clipWidth, clipHeight));

            // 縦長画面で上の帯（96 - vy）から 88 までの間、および下の余白を面の色で埋める。
            if (vy > 0.5f)
            {
                GUI.color = slabColor;
                float topFillH = Mathf.Max(0f, FlatTopBarHeight - clipTop + 2f);
                if (topFillH > 0f)
                    GUI.DrawTexture(new Rect(0f, 0f, clipWidth, topFillH), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, GameRunner.ReferenceHeight - clipTop, originX - clipLeft + FlatSlabBottomX, vy + 2f), Texture2D.whiteTexture);
            }

            // 横長画面：左端 (-hx) から originX までの余りを面の帯の色で埋める。
            if (originX > clipLeft + 0.5f)
            {
                GUI.color = bandColor;
                GUI.DrawTexture(new Rect(0f, FlatTopBarHeight - clipTop, originX - clipLeft + 2f, FlatSlabHeight), Texture2D.whiteTexture);
            }

            // 内側グループ：原点を chrome の (originX, 0) に合わせ、クラブハウスの左の面と同じ座標系で描く。
            GUI.BeginGroup(new Rect(originX - clipLeft, -clipTop, FlatSlabWidth + 4f, GameRunner.ReferenceHeight + vy + 4f));

            // 左の面 (flat_slab + flat_slab_band)
            var slabRect = new Rect(0f, FlatTopBarHeight, FlatSlabWidth, FlatSlabHeight);
            if (_flatSlab != null)
            {
                GUI.color = slabColor;
                GUI.DrawTexture(slabRect, _flatSlab, ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = slabColor;
                GUI.DrawTexture(new Rect(0f, FlatTopBarHeight, FlatSlabBottomX, FlatSlabHeight), Texture2D.whiteTexture);
            }

            if (_flatSlabBand != null)
            {
                GUI.color = bandColor;
                GUI.DrawTexture(slabRect, _flatSlabBand, ScaleMode.StretchToFill, true);
            }

            GUI.color = Color.white;

            // 中身（クラブハウスの左の面と共通コード。名前は x 204・幅 560 でエンブレムを避ける）
            bool hasAction = !string.IsNullOrEmpty(action);
            if (player != null)
            {
                DrawFlatPlayerLeft(session, club, player, MainDetailNameX, MainDetailNameWidth);
            }
            else if (staff.IsFrontOffice)
            {
                var box = hasAction ? MainDetailActionBox : FlatContentBox;
                DrawFlatFrontLeftBody(session, club, staff, false, box, true, MainDetailNameX, MainDetailNameWidth);
            }
            else
            {
                DrawFlatStaffLeft(session, club, staff, MainDetailNameX, MainDetailNameWidth);
            }

            // 事業部の人だけ下に黄色の丸いボタン (56, 1000, 480×64)
            if (hasAction)
            {
                if (DrawFlatPillButton(MainDetailActionRect, action, FlatYellow, FlatInk, true, 24))
                    acted = true;
            }

            GUI.EndGroup();
            GUI.EndGroup();

            // ✕ ボタン（白い丸 788, 108, 64）。BeginGroup の外（chrome 座標）で描くことで、
            // 横長画面でも DrawFlatCloseMark の回転中心がズレずに丸の中央に収まる。
            var closeRect = new Rect(
                originX + MainDetailCloseRect.x,
                MainDetailCloseRect.y,
                MainDetailCloseRect.width,
                MainDetailCloseRect.height);
            NcRound(closeRect, Color.white, closeRect.width * 0.5f);
            DrawFlatCloseMark(closeRect, FlatInk);
            if (GUI.Button(closeRect, GUIContent.none, _hit))
                close = true;

            GUI.color = prevColor;
        }
    }
}
