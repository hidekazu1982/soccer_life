using SoccerClub.Data;

namespace SoccerClub.UI
{
    /// <summary>
    /// メイン画面に 3D キャラを重ねるための差し込み口（SoccerClub 側からは 3D のコードを直接呼べないため）。
    /// 3D 側（Assembly-CSharp の SoccerLife.Characters.Main3DLoadTest）が起動時に登録する。
    /// いまは負荷テスト（デバッグメニュー）専用。
    /// </summary>
    public static class Main3DHook
    {
        /// <summary>メイン画面の背景・歩くキャラの後に呼ぶ。GUI.matrix はメイン画面の座標（1920×1080）。</summary>
        public static System.Action DrawWorld;

        /// <summary>負荷テストの体数を切り替える。0 は計測だけ、-1 で終了。登録されていなければ何もしない。</summary>
        public static System.Func<int, bool> Request;

        public static bool Run(int count)
        {
            return Request != null && Request(count);
        }

        /// <summary>3D の敷地を出す。1・3＝施設のレベル、9＝カメラを反対側へ、0＝敷地を消す。</summary>
        public static System.Func<int, bool> Site;

        public static bool RunSite(int code)
        {
            return Site != null && Site(code);
        }

        /// <summary>メイン画面を 3D の群れ（Crowd3D）で表示しているか。</summary>
        public static bool UseMain3D;

        /// <summary>3D 版の群れ（Crowd3D）を作る工場。未登録（非開発ビルド等）なら null。</summary>
        public static System.Func<IMainCrowd> CreateCrowd;

        /// <summary>メイン画面の 3D 表示を閉じて、敷地と 3D キャラを片づける。</summary>
        public static System.Action CloseMain3D;

        /// <summary>メイン画面の 3D キャラ全体の表示・非表示を切り替える（閉鎖期間用）。</summary>
        public static System.Action<bool> SetMainCastVisible;

        /// <summary>メイン画面を描くたびに施設の Lv を確認し、段階が変わった施設だけ 3D の部品を入れ替える。</summary>
        public static System.Action<Club> SyncMainFacilities;

        /// <summary>メイン画面の 3D カメラ操作（スライド・ピンチ・ホイール）と建物のタップを処理する。(canControl, uiBlocked, canTapBuilding, world1920)</summary>
        public static System.Action<bool, bool, bool, UnityEngine.Vector2> UpdateMainCamera;

        /// <summary>3D メイン画面でキャラ詳細を開いたとき、左 45% に隠れていれば右側の真ん中へなめらかにカメラを動かす（T-090）。</summary>
        public static System.Action<string> FocusMainDetail;

        /// <summary>3D のメイン画面で建物がタップされたときに、SoccerClub 側へ施設の種類を伝える。</summary>
        public static System.Action<FacilityKind> OnBuildingTapped;

        /// <summary>3D メイン画面のカメラ距離（50〜180）を取得する。</summary>
        public static System.Func<float> GetMainDistance;

        /// <summary>3D メイン画面のカメラ距離を設定し、PlayerPrefs へ保存する。</summary>
        public static System.Action<float> SetMainDistance;

        /// <summary>3D メイン画面のカメラ見下ろし角度（25・35・45 度）を取得する。</summary>
        public static System.Func<float> GetMainAngle;

        /// <summary>3D メイン画面のカメラ見下ろし角度を設定し、PlayerPrefs へ保存する。</summary>
        public static System.Action<float> SetMainAngle;

        /// <summary>開発ビルド専用：10 分間の負荷測定を開始／中止する。測定中になったら true。</summary>
        public static System.Func<bool> ToggleBench10Min;

        /// <summary>開発ビルド専用：10 分間の負荷測定が実行中か。</summary>
        public static System.Func<bool> IsBench10MinRunning;

        /// <summary>開発ビルド専用：島の季節を切り替える（日付どおり→春→夏→秋→冬）。切替後の表示名を返す。</summary>
        public static System.Func<string> CycleIslandSeason;

        /// <summary>開発ビルド専用：3Dメイン画面の昼／夕方を切り替える（日付どおり→昼→夕方）。切替後の表示名を返す。</summary>
        public static System.Func<string> CycleTimeOfDay;

        /// <summary>開発ビルド専用：10 分測定の経過表示や結果パネルを画面の最前面に描く。</summary>
        public static System.Action DrawDebugOverlay;

        /// <summary>開発ビルド専用：劇（3D）のキャラ確認画面を開始／終了する。表示中になったら true。</summary>
        public static System.Func<bool> ToggleAdvPreview;

        /// <summary>開発ビルド専用：劇（3D）のキャラ確認画面を開いているか。</summary>
        public static System.Func<bool> IsAdvPreviewOpen;

        /// <summary>開発ビルド専用：劇（3D）のキャラ確認画面を最前面に描く。</summary>
        public static System.Action DrawAdvPreview;

        /// <summary>開発ビルド専用：劇（3D）のキャラ確認画面を閉じる（劇の再生との相互排他用）。</summary>
        public static System.Action CloseAdvPreview;

        /// <summary>開発ビルド専用：劇（3D）の台本一覧を開く／閉じる。表示中になったら true。</summary>
        public static System.Func<bool> OpenTheaterList;

        /// <summary>開発ビルド専用：劇（3D）の台本一覧または再生を開いているか。</summary>
        public static System.Func<bool> IsTheaterOpen;

        /// <summary>開発ビルド専用：劇（3D）の台本一覧または再生画面を描く。</summary>
        public static System.Action DrawTheater;

        /// <summary>開発ビルド専用：劇（3D）を閉じる（キャラ確認との相互排他用）。</summary>
        public static System.Action CloseTheater;

        /// <summary>開発ビルド専用：試合（3D）のピッチの確認画面を開始／終了する。表示中になったら true。</summary>
        public static System.Func<bool> ToggleMatchPitch;

        /// <summary>開発ビルド専用：試合（3D）のピッチの確認画面を開いているか。</summary>
        public static System.Func<bool> IsMatchPitchOpen;

        /// <summary>開発ビルド専用：試合（3D）のピッチの確認画面を画面いっぱいに描く。</summary>
        public static System.Action DrawMatchPitch;

        /// <summary>本番の試合画面の 3D の場面（通常のビルドでも登録する）。未登録なら null で、試合は 2D のまま。</summary>
        public static IMatchScene3D MatchScene;

        /// <summary>本編で見せる 3D の劇（通常のビルドでも登録する）。未登録なら null で、今までの会話のまま。</summary>
        public static ITheaterStage Theater;

        /// <summary>3D のスライド中・ピンチ中・スライド離し直後で、キャラや吹き出しのタップを抑止すべきか。</summary>
        public static bool BlocksWorldTap;

        /// <summary>ホームの試合前に選手が帰り始めるとき true（3D 側でスタジアム正面入口へ向かわせる）。</summary>
        public static bool SquadExitToStadium;
    }
}
