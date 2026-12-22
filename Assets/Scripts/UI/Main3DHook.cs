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

        /// <summary>3D のメイン画面で建物がタップされたときに、SoccerClub 側へ施設の種類を伝える。</summary>
        public static System.Action<FacilityKind> OnBuildingTapped;

        /// <summary>3D のスライド中・ピンチ中・スライド離し直後で、キャラや吹き出しのタップを抑止すべきか。</summary>
        public static bool BlocksWorldTap;
    }
}
