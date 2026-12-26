using System.Collections.Generic;
using SoccerClub.Core;
using SoccerClub.Data;

namespace SoccerClub.UI
{
    /// <summary>劇の種類。TheaterScripts.csv の kind。</summary>
    public enum TheaterKind
    {
        Daily,
        Season,
        Relation
    }

    /// <summary>本編から頼む劇 1 本。台本は 3D 側が、きっかけ・2 人の関係・条件から選ぶ。</summary>
    public sealed class TheaterRequest
    {
        public TheaterKind Kind;

        /// <summary>TheaterScripts.csv の trigger（なし・アシスト・高評価・負けた翌日・お花見・友達になる など）。</summary>
        public string Trigger;

        /// <summary>2 人の今の関係。</summary>
        public RelationStage Stage;

        public Player A;
        public Player B;
        public int EmblemIndex;

        /// <summary>結果の文の下に足す 1 行（親密度やコンディションの変化）。空なら足さない。</summary>
        public string Note;

        /// <summary>決まった台本をそのまま始めるときの script_id（続きものなど）。空なら Pick で選ぶ。</summary>
        public string ScriptId;
    }

    /// <summary>優勝の場面。並ぶ人は、キャプテン（まん中でカップを持つ人）・GK・そのほかの順。</summary>
    public sealed class AwardRequest
    {
        public string Title;
        public string Sub;
        public List<Player> Players = new List<Player>();
        public int EmblemIndex;
    }

    /// <summary>
    /// 本編で見せる 3D の劇。3D 側（SoccerLife.Theater.TheaterStage）が起動時に Main3DHook.Theater へ登録する。通常のビルドでも動く。
    /// </summary>
    public interface ITheaterStage
    {
        /// <summary>合う台本があれば始めて true。無ければ何もせず false（呼んだ側は今までの会話を出す）。</summary>
        bool TryStart(TheaterRequest request);

        /// <summary>指定した script_id の台本が読み込めるか。</summary>
        bool HasScript(string scriptId);

        /// <summary>優勝の場面を始める。始められなければ false。</summary>
        bool TryStartAward(AwardRequest request);

        bool IsPlaying { get; }

        /// <summary>AUTO・フルオートのとき true。タップを待たずにセリフを進める。</summary>
        bool Auto { set; }

        /// <summary>OnGUI から呼ぶ。画面いっぱいに描き、タップと「倍速」のボタンを受ける。</summary>
        void Draw();
    }
}
