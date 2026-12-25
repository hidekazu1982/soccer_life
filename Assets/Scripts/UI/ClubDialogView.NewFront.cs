using System;
using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using SoccerClub.Personnel;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 新しいクラブハウスのフロントタブ（Figma の main_clubhouse_design_front のフロントリスト / フロント詳細）。
    /// 一覧は 12 枠（秘書、GM、強化 2、営業 2、広報 2、事業 2、育成 2）。空き枠をタップすると採用候補を出す。
    /// 詳細の下に「交代」「解雇」、候補の一覧では「戻る」「契約」を出す。契約は今までの確認パネルを使う。
    /// 一覧と候補の作り方、契約と解雇の処理は今までのフロント画面（ClubDialogView.cs）と同じ。
    /// </summary>
    public sealed partial class ClubDialogView
    {
        static readonly string[] NcFrontHeadLabels = { "POS", "M/F", "名前", "AGE", "LV", "年俸", "" };

        // 詳細の下のボタン（1077〜1117、236 幅を 2 つ、間 9）。版 1.73 で詳細枠を縦に広げ、枠の下端に合わせた。
        // 効果・次LV は吹き出しの下（771・819）、パーソナルデータは 867〜1069。
        static readonly Rect NcFrontLeftButton = new Rect(236f, 1077f, 236f, 40f);
        static readonly Rect NcFrontRightButton = new Rect(481f, 1077f, 236f, 40f);
        // 版 1.80：効果・次LV は顔の下の箱の下（755・803）、パーソナルデータは 851〜1069。
        const float NcFrontEffectTop = 755f;
        const float NcFrontInfoTop = 851f;
        const float NcFrontInfoBottom = 1069f;
        const float NcEffectPillWidth = 72f;

        void DrawNcFront(GameSession session, Club club, Action<string> setStatus)
        {
            BuildFrontList(session, club);

            for (int i = 0; i < NcHeadX.Length; i++)
            {
                string label = NcFrontHeadLabels[i];
                if (i == 2 && _frontMarket)
                    label = NcFrontCode(FrontOffice.RoleAt(_frontTargetSlot)) + "の候補";
                DrawNcHead(i, label, false);
            }

            float content = NcContent(_frontListed.Count);
            if (!_frontConfirm)
            {
                int clicked = UpdateNcScroll(content, _frontListed.Count, ref _frontScroll);
                if (clicked >= 0 && clicked < _frontListed.Count)
                {
                    var picked = _frontListed[clicked];
                    if (picked != null)
                        _frontSelectedId = picked.Id;
                    else if (!_frontMarket)
                        OpenFrontMarket(clicked);
                    BuildFrontList(session, club);
                    content = NcContent(_frontListed.Count);
                }
            }

            if (_frontListed.Count == 0)
            {
                GUI.Label(NcRows, _frontMarket ? "採用できる候補はいません。" : "フロントはいません。", _ncCell);
            }
            else
            {
                GUI.BeginGroup(NcRows);
                for (int i = 0; i < _frontListed.Count; i++)
                {
                    float y = i * NcRowStride - _frontScroll;
                    if (y + NcRowHeight < 0f || y > NcRows.height) continue;
                    DrawNcFrontRow(i, _frontListed[i], y);
                }

                GUI.EndGroup();
            }

            DrawNcScrollbar(content, _frontScroll);
            var matrix = BeginNcDetailArea();
            DrawNcFrontDetail(session, club, ResolveFrontSelection(), setStatus);
            GUI.matrix = matrix;
        }

        /// <summary>BeginGroup の中。index は一覧の番号（自クラブの一覧では枠の番号と同じ）。</summary>
        void DrawNcFrontRow(int index, StaffMember staff, float y)
        {
            if (staff == null)
            {
                DrawNcEmptyRow(y, NcBrown, NcFrontCode(FrontOffice.RoleAt(index)), "（空き）タップで採用");
                return;
            }

            DrawNcRowBase(y, staff.Id == _frontSelectedId, NcFrontCode(staff.FrontRole), NcBrown, staff.Gender, staff.Name, staff.Age);
            FitNcLabel(new Rect(NcRowParam, y, NcHeadW[4], NcRowHeight), staff.Level.ToString(CultureInfo.InvariantCulture), _ncCell, 24);
            FitNcLabel(NcSalaryCell(y), MoneyText.Format(staff.AnnualSalary), _ncCellRight, 24);
        }

        void DrawNcFrontDetail(GameSession session, Club club, StaffMember staff, Action<string> setStatus)
        {
            DrawNcDetailPanel();
            if (staff == null)
            {
                if (_frontMarket && NcButton(NcFrontLeftButton, "戻る", !_frontConfirm, NcButtonKind.Neutral))
                    LeaveFrontMarket(club);
                return;
            }

            DrawNcDetailCommon(
                staff.Id,
                NcFrontCode(staff.FrontRole),
                NcFrontRoleFill,
                Color.white,
                staff.Name,
                null,
                staff.Gender,
                staff.Age,
                AvatarPhotos.Enabled ? null : NcStaffStand(staff, club),
                MoneyText.Format(staff.AnnualSalary),
                subtitle: FrontRoleLabel(staff.FrontRole),
                photoClub: club,
                staffPhoto: AvatarPhotos.Enabled ? staff : null);
            _ncShift = 0f;

            // 版 1.78：ひとことは顔の右。顔の下に LV・部署人数・在籍・上限を 2 つずつ 2 行。
            DrawNcVoiceArea(session, staff.Id, NcStaffVoiceFor(session, staff, NcFrontCode(staff.FrontRole), true));
            NcLevelCell(NcGridCell(0, 0, 2), staff.Level);
            NcTraitCell(NcGridCell(0, 1, 2), "部署人数", NcFrontCount(club, staff.FrontRole).ToString(CultureInfo.InvariantCulture) + "人");
            NcTraitCell(NcGridCell(1, 0, 2), "在籍", _frontMarket ? "候補" : NcTenure(session, staff));
            NcTraitCell(NcGridCell(1, 1, 2), "上限", "Lv" + FrontLevelCap.Max().ToString(CultureInfo.InvariantCulture));

            // 部署の効果。候補のときは次LVの代わりに契約金。
            NcEffectRow(NcFrontEffectTop, "効果", NcFrontEffect(staff.FrontRole, staff.Level));
            if (_frontMarket)
                NcEffectRow(NcFrontEffectTop + 48f, "契約金", MoneyText.Format(FrontOfficeHiring.SigningFee(staff)));
            else
                NcEffectRow(NcFrontEffectTop + 48f, "次LV", NcFrontNext(staff));

            DrawNcInfo(session, staff.Id, staff.Children, NcFrontInfoTop, NcFrontInfoBottom);

            bool active = !_frontConfirm;
            if (_frontMarket)
            {
                if (NcButton(NcFrontLeftButton, "戻る", active, NcButtonKind.Neutral))
                {
                    LeaveFrontMarket(club);
                    return;
                }

                if (NcButton(NcFrontRightButton, "契約", active, NcButtonKind.Primary))
                {
                    _frontConfirm = true;
                    _frontConfirmId = staff.Id;
                }

                return;
            }

            int slot = FrontSlotOf(staff);
            if (NcButton(NcFrontLeftButton, "交代", active && slot >= 0, NcButtonKind.Primary))
            {
                OpenFrontMarket(slot);
                return;
            }

            bool canDismiss = slot >= 0 && session.CanDismissFront(slot);
            if (NcButton(NcFrontRightButton, "解雇", active && slot >= 0, NcButtonKind.Danger))
            {
                if (!canDismiss)
                    setStatus("部署の最後の1人なので解雇できません。交代は市場から契約してください。");
                else if (session.OwnerDismissesFront(slot))
                {
                    setStatus(staff.Name + "を無償で解雇しました。");
                    if (_frontSelectedId == staff.Id) _frontSelectedId = null;
                }
            }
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
                    return "補強の狙い 施設Lv" + lv + "相当";
                case FrontRole.Sales:
                    return "スポンサーの質 Lv" + lv;
                case FrontRole.PublicRelations:
                    return "広告の集客 +" + ClubMath.AdvertisingFansAtLevel(level).ToString("N0", CultureInfo.InvariantCulture) + "人/試合";
                case FrontRole.Business:
                    return "施設の上限 Lv" + lv;
                default:
                    return "育成 Lv" + lv;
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
