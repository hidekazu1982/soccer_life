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

    /// <summary>本編で組み立てる劇の役 1 人。髪型・髪の色・服は、クラブハウスなどの写真（AvatarPhotos）と同じになる。</summary>
    public sealed class TheaterRole
    {
        /// <summary>命令から呼ぶ名前（A・B・監督 など）。</summary>
        public string Role;

        /// <summary>名前の札に出す役職。空なら出さない。</summary>
        public string Title;

        /// <summary>名前の札に出す名前。</summary>
        public string DisplayName;

        /// <summary>IsStaff が false なら、名前・性別だけを使い、クラブのユニフォームを着る。</summary>
        public StaffLook Look;
        public bool IsStaff;

        public static TheaterRole Of(string role, Player player, string title, int emblemIndex)
        {
            return new TheaterRole
            {
                Role = role,
                Title = title,
                DisplayName = string.IsNullOrEmpty(player.Name) ? title : player.Name,
                Look = new StaffLook { Name = player.Name ?? "", Male = player.Gender == Gender.Male, EmblemIndex = emblemIndex }
            };
        }

        /// <summary>outfit がスーツでなければ、クラブの色のジャージを着る。</summary>
        public static TheaterRole Of(string role, StaffMember staff, string title, int emblemIndex, AvatarOutfit outfit)
        {
            return new TheaterRole
            {
                Role = role,
                Title = title,
                DisplayName = string.IsNullOrEmpty(staff.Name) ? title : staff.Name,
                Look = AvatarPhotos.LookOf(staff, emblemIndex, outfit),
                IsStaff = true
            };
        }
    }

    /// <summary>本編で組み立てる劇の命令 1 つ。Cmd・Value・Face は TheaterScripts.csv と同じ言葉（ai/theater-commands.md）。次の 2 つだけは、組み立てた劇用。
    /// 「腕」：上げる・下げる。「選ぶ」：Line を話したあと、本編が ITheaterStage.Choose を呼ぶまで待つ。</summary>
    public sealed class TheaterCommand
    {
        public string Role;
        public string Cmd;
        public string Value;
        public string Line;
        public string Face;

        /// <summary>場面の印。この命令から次の印まで、DrawCards にこの名前を渡す。</summary>
        public string Scene;

        /// <summary>終わるのを待たずに、次の命令も始める（みんなで同時に動く、うなずく間に話し始める など）。</summary>
        public bool WithNext;

        public TheaterCommand(string role, string cmd, string value = "", string line = "", string face = "", string scene = "", bool withNext = false)
        {
            Role = role;
            Cmd = cmd;
            Value = value;
            Line = line;
            Face = face;
            Scene = scene;
            WithNext = withNext;
        }
    }

    /// <summary>CSV の台本を使わず、本編で組み立てる劇（試合前のロッカールームなど）。役は 3 人以上でもよい。</summary>
    public sealed class BuiltTheaterRequest
    {
        /// <summary>記録に出す名前。</summary>
        public string Id;

        /// <summary>舞台の名前（TheaterSets.csv の set）。時間帯は昼。</summary>
        public string SetName;
        public int EmblemIndex;
        public readonly List<TheaterRole> Roles = new List<TheaterRole>();
        public readonly List<TheaterCommand> Commands = new List<TheaterCommand>();

        /// <summary>AUTO のとき、文字が出きってから次のセリフまでの秒数。0 ならほかの劇と同じ。</summary>
        public float AutoWait;

        /// <summary>舞台と会話の窓の間に、本編の札を描く。座標は 1920×1080。渡すのは、今の場面の印と、その場面になってからの秒数。</summary>
        public System.Action<string, float> DrawCards;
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

        /// <summary>本編で組み立てた劇を始める。始められなければ false。始めたあとに作れなくなったときは、Completed が false のまま終わる。</summary>
        bool TryStartBuilt(BuiltTheaterRequest request);

        bool IsPlaying { get; }

        /// <summary>「選ぶ」の言葉が出きって、選ばれるのを待っているか。この間だけ、本編の札にボタンを出す。</summary>
        bool AwaitingChoice { get; }

        /// <summary>選ばれたあとの命令を渡して、続きを始める。待っていないときは何もしない。</summary>
        void Choose(IList<TheaterCommand> next);

        /// <summary>最後に始めた劇が、最後まで終わったか（途中で作れなくなったときは false）。</summary>
        bool Completed { get; }

        /// <summary>AUTO・フルオートのとき true。タップを待たずにセリフを進める。</summary>
        bool Auto { set; }

        /// <summary>OnGUI から呼ぶ。画面いっぱいに描き、タップと「倍速」のボタンを受ける。</summary>
        void Draw();
    }
}
