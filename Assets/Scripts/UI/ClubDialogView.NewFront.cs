using System;
using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Personnel;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// クラブハウスのフロントタブ（フラットデザイン。T-088）。
    /// 一覧は 12 枠（秘書、GM、強化 2、営業 2、広報 2、事業 2、育成 2）。空き枠をタップすると採用候補を出す。
    /// 詳細の下に「交代する」「解雇する」、候補の一覧では「戻る」「契約する」を出す。
    /// メイン画面のフロント詳細（ClubDialogView.MainDetail.cs）が使う部品（NcEffectRow・NcButton など）は残す。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        // メイン画面の詳細（DrawMainFrontDetail / DrawMainDetail）が使う座標。
        static readonly Rect NcFrontLeftButton = new Rect(236f, 1077f, 236f, 40f);
        static readonly Rect NcFrontRightButton = new Rect(481f, 1077f, 236f, 40f);
        const float NcFrontEffectTop = 755f;
        const float NcFrontInfoTop = 851f;
        const float NcFrontInfoBottom = 1069f;

        void DrawFlatFront(GameSession session, Club club, Action<string> setStatus)
        {
            EnsureFlatResources();
            BuildFrontList(session, club);

            DrawFlatBackdrop(FlatFrontSlab, FlatFrontBand);

            bool interactive = !_frontConfirm;
            DrawFlatFrontList(session, club, interactive);
            DrawFlatFrontLeft(session, club, ResolveFrontSelection(), setStatus, interactive);

            if (!string.IsNullOrEmpty(_notice))
                DrawFlatText(new Rect(900f, 1046f, 964f, 28f), _notice, 20, true, FlatDangerText, TextAnchor.MiddleCenter);

            if (session != null && session.GameOver)
                DrawFlatText(new Rect(868f, 90f, 996f, 24f), "資金ショートのためゲームオーバーです。", 20, true, FlatDangerText, TextAnchor.MiddleCenter);

            DrawFlatTopBar("クラブハウス", club, true, interactive);

            if (_frontConfirm)
                DrawFlatFrontConfirm(session, setStatus);
        }

        void DrawFlatFrontList(GameSession session, Club club, bool interactive)
        {
            string nameHeader = _frontMarket
                ? NcFrontCode(FrontOffice.RoleAt(_frontTargetSlot)) + "の候補"
                : "名前";
            DrawFlatText(new Rect(900f, 100f, 152f, 28f), "部署", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1126f, 100f, 240f, 28f), nameHeader, 20, true, FlatSub, TextAnchor.MiddleLeft);
            DrawFlatText(new Rect(1368f, 100f, 96f, 28f), "年齢", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1484f, 100f, 160f, 28f), "LV", 20, true, FlatSub, TextAnchor.MiddleCenter);
            DrawFlatText(new Rect(1648f, 100f, 180f, 28f), "年俸", 20, true, FlatSub, TextAnchor.MiddleRight);

            float content = _frontListed.Count == 0 ? 0f : _frontListed.Count * FlatListRowStride - (FlatListRowStride - FlatListRowHeight);
            if (interactive)
            {
                int clicked = UpdateNcScroll(content, _frontListed.Count, FlatListRows, FlatListTrack, FlatListRowHeight, FlatListRowStride, ref _frontScroll);
                if (clicked >= 0 && clicked < _frontListed.Count)
                {
                    _notice = "";
                    var picked = _frontListed[clicked];
                    if (picked != null)
                        _frontSelectedId = picked.Id;
                    else if (!_frontMarket)
                        OpenFrontMarket(clicked);
                    BuildFrontList(session, club);
                    content = _frontListed.Count == 0 ? 0f : _frontListed.Count * FlatListRowStride - (FlatListRowStride - FlatListRowHeight);
                }
            }

            if (_frontListed.Count == 0)
            {
                DrawFlatText(FlatListRows, _frontMarket ? "採用できる候補はいません。" : "フロントはいません。", 28, true, FlatSub, TextAnchor.MiddleCenter);
            }
            else
            {
                GUI.BeginGroup(FlatListRows);
                for (int i = 0; i < _frontListed.Count; i++)
                {
                    float y = i * FlatListRowStride - _frontScroll;
                    if (y + FlatListRowHeight < 0f || y > FlatListRows.height) continue;
                    var staff = _frontListed[i];
                    var role = staff != null ? staff.FrontRole : FrontOffice.RoleAt(i);
                    DrawFlatStaffListRow(
                        y,
                        staff != null && staff.Id == _frontSelectedId,
                        FlatFrontSlab,
                        NcFrontCode(role),
                        staff,
                        "（空き）　タップで採用");
                }

                GUI.EndGroup();
            }

            DrawFlatScrollbar(content, _frontScroll, FlatListRows, FlatListTrack);
        }

        void DrawFlatFrontLeft(GameSession session, Club club, StaffMember staff, Action<string> setStatus, bool interactive)
        {
            if (staff == null)
            {
                if (_frontMarket && DrawFlatPillButton(FlatFrontLeftBtn, "戻る", Color.white, FlatInk, interactive))
                    LeaveFrontMarket(club);
                return;
            }

            string code = NcFrontCode(staff.FrontRole);
            DrawFlatStaffHeaderBlock(
                session,
                club,
                staff,
                code,
                FlatFrontRoleLabel(staff.FrontRole),
                NcStaffVoiceFor(session, staff, code, true),
                _frontMarket ? "候補" : NcTenure(session, staff),
                interactive);

            DrawFlatWorkSubTabs(ref _flatFrontSubTab, interactive);

            NcRound(FlatFrontContentBox, Color.white, 32f);
            if (_flatFrontSubTab == 0)
            {
                _flatWorkRows.Clear();
                _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(
                    "部署の人数", NcFrontCount(club, staff.FrontRole).ToString(CultureInfo.InvariantCulture) + "人"));
                _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(
                    "上限", "LV" + FrontLevelCap.Max().ToString(CultureInfo.InvariantCulture)));
                _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(
                    "効果", NcFrontEffect(staff.FrontRole, staff.Level)));
                if (_frontMarket)
                {
                    _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(
                        "契約金", MoneyText.Format(FrontOfficeHiring.SigningFee(staff))));
                }
                else
                {
                    _flatWorkRows.Add(new System.Collections.Generic.KeyValuePair<string, string>(
                        "次のLV", NcFrontNext(staff)));
                }

                DrawFlatWorkRows(FlatFrontContentBox, _flatWorkRows);
            }
            else
            {
                DrawFlatProfileRows(session, staff.Id, staff.Children, FlatFrontContentBox, interactive);
            }

            if (_frontMarket)
            {
                if (DrawFlatPillButton(FlatFrontLeftBtn, "戻る", Color.white, FlatInk, interactive))
                {
                    LeaveFrontMarket(club);
                    return;
                }

                if (DrawFlatPillButton(FlatFrontRightBtn, "契約する", FlatYellow, FlatInk, interactive))
                {
                    _notice = "";
                    _frontConfirm = true;
                    _frontConfirmId = staff.Id;
                }

                return;
            }

            int slot = FrontSlotOf(staff);
            if (DrawFlatPillButton(FlatFrontLeftBtn, "交代する", FlatYellow, FlatInk, interactive && slot >= 0))
            {
                _notice = "";
                OpenFrontMarket(slot);
                return;
            }

            bool canDismiss = slot >= 0 && session.CanDismissFront(slot);
            if (DrawFlatPillButton(FlatFrontRightBtn, "解雇する", Color.white, FlatDangerText, interactive && slot >= 0))
            {
                if (!canDismiss)
                {
                    const string msg = "部署の最後の1人なので解雇できません。交代は市場から契約してください。";
                    _notice = msg;
                    setStatus(msg);
                }
                else if (session.OwnerDismissesFront(slot))
                {
                    _notice = "";
                    setStatus(staff.Name + "を無償で解雇しました。");
                    if (_frontSelectedId == staff.Id) _frontSelectedId = null;
                }
            }
        }

        void DrawFlatFrontConfirm(GameSession session, Action<string> setStatus)
        {
            var candidate = FrontById(_frontConfirmId);
            var current = session != null && session.PlayerClub != null && session.PlayerClub.Front != null
                ? session.PlayerClub.Front.GetAt(_frontTargetSlot)
                : null;
            bool replace = current != null;
            string role = candidate != null ? FrontRoleLabel(candidate.FrontRole) : FrontRoleLabel(FrontOffice.RoleAt(_frontTargetSlot));
            string message;
            if (candidate == null)
            {
                message = "契約するフロントが見つかりません。";
            }
            else if (replace)
            {
                var fee = FrontOfficeHiring.SigningFee(candidate);
                var salary = candidate.AnnualSalary;
                message = current.Name + "を無償で解雇し、" + candidate.Name + "を" + role + "として契約します。\n"
                    + "契約金 " + MoneyText.Format(fee) + " と年俸 " + MoneyText.Format(salary)
                    + "、合計 " + MoneyText.Format(fee + salary) + " を支払います。";
            }
            else
            {
                var fee = FrontOfficeHiring.SigningFee(candidate);
                var salary = candidate.AnnualSalary;
                message = candidate.Name + "を" + role + "として契約します。\n"
                    + "契約金 " + MoneyText.Format(fee) + " と年俸 " + MoneyText.Format(salary)
                    + "、合計 " + MoneyText.Format(fee + salary) + " を支払います。";
            }

            var prev = GUI.color;
            var screen = FlatScreenRect();
            GUI.color = new Color(FlatInk.r, FlatInk.g, FlatInk.b, 0.55f);
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var panel = new Rect(480f, 340f, 960f, 380f);
            NcBox(panel, Color.white, FlatInk, 6f, 40f);
            DrawFlatText(new Rect(panel.x + 40f, panel.y + 28f, panel.width - 80f, 44f), "契約の確認", 32, true, FlatInk, TextAnchor.MiddleCenter);
            DrawFlatWrappedText(new Rect(panel.x + 48f, panel.y + 84f, panel.width - 96f, 172f), message, 26, 16, false, FlatInk, TextAnchor.MiddleCenter);

            var cancelRect = new Rect(panel.x + 148f, panel.yMax - 92f, 280f, 64f);
            var okRect = new Rect(panel.xMax - 148f - 280f, panel.yMax - 92f, 280f, 64f);

            var pointer = Event.current;
            if (pointer != null && pointer.type == EventType.MouseUp && pointer.button == 0 && !panel.Contains(pointer.mousePosition))
            {
                _frontConfirm = false;
                pointer.Use();
                GUI.color = prev;
                return;
            }

            if (DrawFlatPillButton(cancelRect, "やめる", FlatTrack, FlatInk, true, 26))
                _frontConfirm = false;
            if (candidate != null && DrawFlatPillButton(okRect, "契約する", FlatYellow, FlatInk, true, 26))
                CommitFrontContract(session, candidate, current, setStatus);

            GUI.color = prev;
        }

        /// <summary>左に見出しの帯（80 幅）、右に文言（効果・次LV・契約金）。</summary>
        void NcEffectRow(float y, string label, string value)
        {
            var row = new Rect(NcDetailX, y, NcDetailWidth, 40f);
            NcRowBox(row);
            NcBand(row, NcBandWidth, label, NcBrown, Color.white);
            float valueX = NcDetailX + NcBandWidth + 8f;
            FitNcLabel(new Rect(valueX, y, NcRightX - valueX, 40f), value ?? "", _ncSmall, 24);
        }

        enum NcButtonKind
        {
            Primary,  // 交代・契約（黄色）
            Danger,   // 解雇（赤茶）
            Neutral   // 戻る（タブと同じクリーム色）
        }

        /// <summary>角丸のボタン（角丸 20、線 3）。押せないときは薄くして、押されても false。</summary>
        bool NcButton(Rect rect, string label, bool enabled, NcButtonKind kind)
        {
            Color fill, line, text;
            switch (kind)
            {
                case NcButtonKind.Danger:
                    fill = NcDangerFill;
                    line = NcDangerLine;
                    text = NcDangerText;
                    break;
                case NcButtonKind.Neutral:
                    fill = NcTabOff;
                    line = NcPanelLine;
                    text = NcHeadBrown;
                    break;
                default:
                    fill = NcYellow;
                    line = NcDarkBrown;
                    text = NcDarkBrown;
                    break;
            }

            if (!enabled)
            {
                fill.a = 0.45f;
                line.a = 0.45f;
                text.a = 0.45f;
            }

            NcBox(rect, fill, line, 3f, 20f);
            NcLabel(rect, label, _ncBold, text);
            return enabled && GUI.Button(rect, GUIContent.none, _hit);
        }

        /// <summary>POS の欄の略号。</summary>
        static string NcFrontCode(FrontRole role)
        {
            switch (role)
            {
                case FrontRole.Secretary: return "秘書";
                case FrontRole.GeneralManager: return "GM";
                case FrontRole.Strengthening: return "強化";
                case FrontRole.Sales: return "営業";
                case FrontRole.PublicRelations: return "広報";
                case FrontRole.Business: return "事業";
                default: return "育成";
            }
        }

        /// <summary>フロント左の「役職・誕生日」の行で使う部署名（GM・秘書・アカデミー以外は「部」を付ける。T-093）。</summary>
        static string FlatFrontRoleLabel(FrontRole role)
        {
            switch (role)
            {
                case FrontRole.Secretary: return "秘書";
                case FrontRole.GeneralManager: return "GM";
                case FrontRole.Strengthening: return "強化部";
                case FrontRole.Sales: return "営業部";
                case FrontRole.PublicRelations: return "広報部";
                case FrontRole.Business: return "事業部";
                case FrontRole.Academy: return "アカデミー";
                default: return "フロント";
            }
        }

        /// <summary>そのレベルの人が部署で持つ効果（1 人分の目安）。</summary>
        static string NcFrontEffect(FrontRole role, int level)
        {
            string lv = level.ToString(CultureInfo.InvariantCulture);
            switch (role)
            {
                case FrontRole.Secretary:
                    return "提案の代わり（不在時）";
                case FrontRole.GeneralManager:
                    return "移籍への関与 " + lv + "%";
                case FrontRole.Strengthening:
                    return "補強の狙い 施設LV" + lv + "相当";
                case FrontRole.Sales:
                    return "スポンサーの質 LV" + lv;
                case FrontRole.PublicRelations:
                    return "広告の集客 +" + ClubMath.AdvertisingFansAtLevel(level).ToString("N0", CultureInfo.InvariantCulture) + "人/試合";
                case FrontRole.Business:
                    return "施設の上限 LV" + lv;
                default:
                    return "育成 LV" + lv;
            }
        }

        /// <summary>次LVの欄。上限の人は「上限（リーグLVで解放）」。</summary>
        static string NcFrontNext(StaffMember staff)
        {
            if (!FrontLevelCap.CanRaise(staff)) return "上限（リーグLVで解放）";
            if (staff.FrontRole == FrontRole.Secretary) return "—";
            return NcFrontEffect(staff.FrontRole, staff.Level + 1);
        }

        /// <summary>自クラブのその部署の人数。</summary>
        static int NcFrontCount(Club club, FrontRole role)
        {
            var front = club != null ? club.Front : null;
            if (front == null) return 0;
            int count = 0;
            for (int i = 0; i < FrontOffice.SlotCount; i++)
            {
                if (FrontOffice.RoleAt(i) == role && front.GetAt(i) != null) count++;
            }

            return count;
        }

        /// <summary>在籍年数。1 年未満は月で出す。</summary>
        static string NcTenure(GameSession session, StaffMember staff)
        {
            int days = session != null ? session.DaysEmployed(staff) : 0;
            if (days >= 365) return (days / 365).ToString(CultureInfo.InvariantCulture) + "年";
            return (days / 30).ToString(CultureInfo.InvariantCulture) + "か月";
        }
    }
}
