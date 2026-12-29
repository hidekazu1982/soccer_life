using SoccerClub.Core;
using SoccerClub.Data;

namespace SoccerClub.UI
{
    /// <summary>テスト自動プレイ（GameRunner.TestAutoPlay.cs）の画面めぐり用。開いているダイアログのタブと選ぶ人を、外から切り替える。</summary>
    public sealed partial class ClubDialogView
    {
        internal const int TestClubhousePages = 4;
        internal const int TestStadiumPages = 4;

        internal string TestShowClubhouse(int page)
        {
            Open(Kind.Clubhouse);
            page = UnityEngine.Mathf.Clamp(page, 0, NcTabPages.Length - 1);
            SetPage(NcTabPages[page]);
            return "clubhouse_" + NcTabPages[page];
        }

        internal string TestShowStadium(int page)
        {
            Open(Kind.Stadium);
            page = UnityEngine.Mathf.Clamp(page, 0, NsTabPages.Length - 1);
            _stadiumPage = NsTabPages[page];
            _scroll = UnityEngine.Vector2.zero;
            return "stadium_" + NsTabPages[page];
        }

        /// <summary>クラブハウスの選手のタブで、この選手を選ぶ。小さいタブ（能力・スキル・プロフィール）も指定する。</summary>
        internal void TestSelectPlayer(Player player, int subTab)
        {
            if (player == null) return;
            _selectedPlayerId = player.Id;
            _flatPlayerSubTab = (FlatPlayerSubTab)(UnityEngine.Mathf.Abs(subTab) % 3);
        }
    }
}
