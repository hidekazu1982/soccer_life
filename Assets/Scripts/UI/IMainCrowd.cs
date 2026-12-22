using System.Collections.Generic;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    /// <summary>
    /// メイン画面で歩くキャラの群れ（2D の GroundCrowd／今後の 3D 版）を同じ入口で扱うためのインターフェース。
    /// 位置や矩形はすべてメイン画面の座標（1920×1080）でやり取りする。
    /// </summary>
    public interface IMainCrowd
    {
        /// <summary>現在選択されているキャラの id。未選択なら null。</summary>
        string SelectedId { get; }

        /// <summary>恋人・夫婦の組（id → 相手の id）。メイン画面で並んで歩くために使う。</summary>
        Dictionary<string, string> Companions { get; }

        /// <summary>表示に必要な画像やモデルなどの素材を読み込む。</summary>
        void Load();

        /// <summary>所属キャラの登場・退場・歩行・待機を deltaTime 秒ぶん進める。</summary>
        void Tick(float deltaTime, Club club, HashSet<string> absentees, bool stageSquadDeparture, bool hideNonSquad);

        /// <summary>メイン画面のキャラを描く（behindClubhouse でクラブハウス奥／手前の層を分ける）。</summary>
        void Draw(float dayElapsed, bool behindClubhouse, string talkingId = null);

        /// <summary>メイン画面の座標（1920×1080）の指定領域に、成長値が出ている選手を並べて描く。</summary>
        void DrawGrowthRow(Rect area, float dayElapsed);

        /// <summary>メイン画面の座標（1920×1080）のポインタ入力を処理し、選択・ドラッグを行う。</summary>
        void HandlePointer(Vector2 mouse, bool down, bool held, bool up, bool blocked);

        /// <summary>ドラッグ中、またはメイン画面の座標（1920×1080）の mouse が選手の上にあるか。</summary>
        bool IsPointerBusy(Vector2 mouse);

        /// <summary>指定 id のキャラを選択状態にする（null／空なら解除）。</summary>
        void Select(string id);

        /// <summary>キャラの選択状態を解除する。</summary>
        void ClearSelection();

        /// <summary>カメラ注視などで立ち止まらせるキャラの id を設定する（null で解除）。</summary>
        void SetFrozen(string id);

        /// <summary>吹き出しや拾えるアイコンを出して立ち止まらせるキャラの id 一覧を設定する。</summary>
        void SetSlow(HashSet<string> ids);

        /// <summary>指定 id のキャラの体の中央位置をメイン画面の座標（1920×1080）で返す。</summary>
        bool TryFocusPoint(string id, out Vector2 point);

        /// <summary>指定 id のキャラの頭上位置をメイン画面の座標（1920×1080）で返す。</summary>
        bool TryHeadPoint(string id, out Vector2 head);

        /// <summary>1 人はその場で、2 人は歩み寄って立ち止まらせる（ほかの待機は止めない）。</summary>
        bool BeginStand(string a, string b);

        /// <summary>BeginStand で立ち止まらせていたキャラの待機を解除する。</summary>
        void ReleaseStand(string a, string b);

        /// <summary>BeginStand で指定したキャラが目標位置で立ち止まっているか。</summary>
        bool StandSettled(string a, string b);

        /// <summary>BeginStand で指定したキャラが退場・非表示になって立ち話を続けられないか。</summary>
        bool StandLost(string a, string b);

        /// <summary>現在画面内に見えているキャラの id を dest へ詰め直す。</summary>
        void CopyVisibleIds(List<string> dest);

        /// <summary>指定 id のキャラが画面から退場している途中か。</summary>
        bool IsLeaving(string id);

        /// <summary>その日の選手の成長増減とポップ表示のタイミングを設定する。</summary>
        void SetGrowthDeltas(Dictionary<string, int> deltas, float daySeconds);

        /// <summary>保持している成長増減の表示データを消す。</summary>
        void ClearGrowthDeltas();

        /// <summary>指定 id の選手の増減ポップが出る時刻（その日の経過秒）を返す。</summary>
        bool TryGetPopupAt(string id, out float at);

        /// <summary>その人の2Dの歩きの横向きの絵（1コマ目）。試合前・試合後の画面で使う。いなければ null。</summary>
        Texture2D WalkSide(string id);
    }
}
