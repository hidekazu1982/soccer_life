using SoccerClub.UI;
using UnityEngine;

namespace SoccerClub.Core
{
    /// <summary>
    /// 版 2.10：起動時のタイトル画面（TitleScreenView）。
    /// メイン画面の前面に出し、閉じるまでは日送りとメイン画面の操作を止める。
    /// つづきから：そのまま閉じる（裏ではセーブから戻したメイン画面が待っている）。
    /// はじめから：セーブは消さずにクラブ選択へ移る（_choosingNewClub）。クラブ選択の「◀ タイトルへ」でタイトルに戻れる。
    /// クラブ選択の最終確認で「始める」を押したときに、新しいゲームを作ってセーブを上書きする。
    /// </summary>
    public sealed partial class GameRunner
    {
        readonly TitleScreenView _title = new TitleScreenView();

        // はじめからでクラブを選んでいる間。Session は前のセーブのまま残し、メイン画面は止めておく。
        bool _choosingNewClub;

        void OpenTitle()
        {
            _title.Open(gameObject);
        }

        /// <summary>Update の最初に呼ぶ。true のときはメインの処理をしない（タイトルがすべて覆っている）。</summary>
        bool UpdateTitle()
        {
            if (!_title.Active) return false;
            var point = ScreenTo(UiFitMatrix(), Input.mousePosition);
            var choice = _title.Tick(UnityEngine.Time.unscaledDeltaTime, point,
                Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Session != null);
            switch (choice)
            {
                case TitleScreenView.Choice.Continue:
                    _choosingNewClub = false;
                    _status = "前回の続きから始めます。";
                    break;
                case TitleScreenView.Choice.NewGame:
                    // セーブはまだ消さない。セーブが無ければ、Session == null でクラブ選択が出る。
                    _choosingNewClub = Session != null;
                    _dialogs.ResetClubSelect();
                    break;
            }

            // フェードアウト中は裏の画面を動かす（キャラが歩く）。入力はまだ渡さない。
            return !_title.Leaving;
        }

        /// <summary>クラブ選択の最終確認で「始める」：前のセッションを外し、新しいゲームを作ってセーブを上書きする。</summary>
        void StartChosenClub(int clubIndex)
        {
            ResetRunState();
            BeginGame(clubIndex);
        }

        string TitleSaveInfo()
        {
            if (Session == null || Session.PlayerClub == null) return null;
            var date = Session.Time.CurrentDate;
            return Session.PlayerClub.Name + "　" + ClubYear(date) + "年目 " + GameSession.FormatCalendarDate(date);
        }

        void OnGUI()
        {
            if (_bootError != null || !_title.Active)
            {
                DrawGameGui();
                return;
            }

            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;
            if (_title.Leaving || _title.Entering)
            {
                // 裏の画面（メイン画面かクラブ選択）を描く。タップはまだ通さない。
                var current = Event.current;
                if (current != null && current.isMouse)
                    current.Use();
                DrawGameGui();
            }

            if (!_title.Active) return;
            GUI.matrix = UiFitMatrix();
            _title.Draw(_font != null ? _font : JapaneseFont.Resolve(), Session != null, TitleSaveInfo());
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }
    }
}
