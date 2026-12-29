using System.Collections.Generic;
using SoccerClub.Data;
using SoccerClub.Match;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// 試合画面の 3D の場面。3D 側（SoccerLife.Match3D.MatchScene3D）が起動時に Main3DHook.MatchScene へ登録する。
    /// 時間割は試合画面（MatchScreenView.Scene3D.cs）が決め、3D 側は「どの場面の何秒目か」を絵にするだけ。
    /// </summary>
    public interface IMatchScene3D
    {
        /// <summary>回ごとの場面の id。出さない回は空文字。同じ試合ならいつも同じ。</summary>
        string[] Plan(IList<DuelEvent> events);

        /// <summary>場面の長さ（秒）。</summary>
        float SceneSeconds(string id);

        /// <summary>場面の中で結果が出る時刻（秒）。ゴールに入る・手に当たる・奪う など。</summary>
        float EventSeconds(string id);

        /// <summary>試合の前に、ピッチと選手を少しずつ用意する（1回に1つ）。まだ残っていれば true。</summary>
        bool Prepare(Club home, Club away);

        /// <summary>両クラブの色が近いので、アウェイのシャツとパンツの色を入れ替えるか。</summary>
        bool AwaySwapped(Club home, Club away);

        /// <summary>
        /// シュートの場面で、打つ人を正面から映している間（蹴る瞬間に止めている間も）なら true。
        /// flash は止まった頭で画面を白く光らせる濃さ（0 なら光らせない）。リプレイでは使わない。
        /// </summary>
        bool FrontShot(string id, float seconds, out float flash);

        /// <summary>round の回の場面 id の、seconds 秒目を描いた絵。用意できなければ null。replay＝正面のカメラと一瞬の止めを使わない。</summary>
        Texture Render(MatchResult result, int round, string id, float seconds, bool replay);

        /// <summary>試合前の両チーム入場の seconds 秒目を描いた絵。用意できなければ null。</summary>
        Texture RenderEntrance(Club home, Club away, LineupSlot[] homeFive, LineupSlot[] awayFive, float seconds);

        /// <summary>選手のいないピッチと観客席の絵（スタメン紹介や試合後のボードの後ろ）。用意できなければ null。</summary>
        Texture RenderPitch(Club home, Club away);
    }
}
