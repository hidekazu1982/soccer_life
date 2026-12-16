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
    }
}
