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

            // 裏のメイン画面のキャラは歩かせる（日は進めない）。フェードアウト中はメインの処理をそのまま動かす。入力はまだ渡さない。
            if (_title.Leaving) return false;
            if (TitleOverMain && _crowd != null)
            {
                UpdateViewCamera(UnityEngine.Time.deltaTime);
                TickCrowd(UnityEngine.Time.deltaTime);
            }
            return true;
        }

        /// <summary>クラブ選択の最終確認で「始める」：前のセッションを外し、新しいゲームを作ってセーブを上書きする。</summary>
        void StartChosenClub(int clubIndex)
        {
            ResetRunState();
            BeginGame(clubIndex);
        }

        /// <summary>タイトルの裏にメイン画面を描く（セーブがあり、はじめからのクラブ選択中でない）。</summary>
        bool TitleOverMain => Session != null && !_choosingNewClub;

        /// <summary>メイン画面をタイトルの裏に描くとき、キャラと建物だけにして上の表示（日付・メニューなど）は出さない。</summary>
        bool TitleHidesMainChrome => _title.Active && !_title.Leaving;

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
                // テスト自動プレイの結果の一覧は、画面いっぱいに出す（開発ビルドだけ）。
                if (_testResultsOpen)
                {
                    DrawTestResults();
                    return;
                }

                DrawGameGui();
                DrawTestAutoPlayBadge();
                return;
            }

            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;
            bool overMain = TitleOverMain;
            if (overMain || _title.Leaving || _title.Entering)
            {
                // 裏の画面（メイン画面かクラブ選択）を描く。タップはまだ通さない。
                var current = Event.current;
                if (current != null && current.isMouse)
                    current.Use();
                DrawGameGui();
            }

            if (!_title.Active) return;
            GUI.matrix = UiFitMatrix();
            _title.Draw(_font != null ? _font : JapaneseFont.Resolve(), Session != null, TitleSaveInfo(), overMain);
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }
    }
}
