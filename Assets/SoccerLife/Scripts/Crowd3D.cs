using System.Collections.Generic;
using SoccerClub.Data;
using SoccerClub.UI;
using UnityEngine;

namespace SoccerLife.Characters
{
    /// <summary>
    /// メイン画面の 3D 版の群れ。
    /// 誰を出すか・立ち止まる・退場・恋人の並び・選択・成長ポップの時刻などの決まりは内部の GroundCrowd に任せ、
    /// 3D の見た目・座標投影（1920×1080）・タップ判定・成長の＋描画を Main3DLoadTest と連携して担当する。
    /// </summary>
    public sealed class Crowd3D : IMainCrowd
    {
        const float ClickSlop = 16f;

        readonly GroundCrowd _inner = new GroundCrowd();
        readonly Main3DLoadTest _host;
        readonly List<GroundCrowd.PersonSnapshot> _snapshots = new List<GroundCrowd.PersonSnapshot>();
        readonly HashSet<string> _slowIds = new HashSet<string>();
        readonly HashSet<string> _standIds = new HashSet<string>();
        string _frozenId;

        string _pressedId;
        Vector2 _pressMouse;
        float _pressTravel;

        public Crowd3D(Main3DLoadTest host)
        {
            _host = host;
        }

        public string SelectedId => _inner.SelectedId;

        public Dictionary<string, string> Companions => _inner.Companions;

        public void Load()
        {
            _inner.Load();
            if (_host != null) _host.EnterMainMode();
        }

        public void Tick(float deltaTime, Club club, HashSet<string> absentees, bool stageSquadDeparture, bool hideNonSquad)
        {
            _inner.Tick(deltaTime, club, absentees, stageSquadDeparture, hideNonSquad);
            _inner.CopyPersonSnapshots(_snapshots);
            if (_host != null)
            {
                _host.SetMainPinnedActors(_frozenId, _slowIds, _standIds);
                _host.SyncMainScreen(deltaTime, club, _snapshots, stageSquadDeparture, hideNonSquad);
            }
        }

        public void Draw(float dayElapsed, bool behindClubhouse, string talkingId = null)
        {
            if (behindClubhouse || dayElapsed < 0f || _host == null) return;
            for (int i = 0; i < _snapshots.Count; i++)
            {
                var snap = _snapshots[i];
                if (!snap.Visible) continue;
                Vector2 head;
                if (_host.TryProjectMainHead(snap.Id, out head))
                    _inner.DrawGrowthPopupAt(snap.Id, head, dayElapsed);
            }
        }

        public void DrawGrowthRow(Rect area, float dayElapsed)
        {
            _inner.DrawGrowthRow(area, dayElapsed);
        }

        public bool IsPointerBusy(Vector2 mouse)
        {
            if (_host == null) return false;
            bool unused;
            return _host.HitMainActor(mouse, out unused) != null;
        }

        public void HandlePointer(Vector2 mouse, bool down, bool held, bool up, bool blocked)
        {
            if (blocked)
            {
                if (up) CancelPress();
                return;
            }

            if (down)
            {
                bool unused;
                string hit = _host != null ? _host.HitMainActor(mouse, out unused) : null;
                if (string.IsNullOrEmpty(hit))
                {
                    _inner.ClearSelection();
                    CancelPress();
                }
                else
                {
                    _pressedId = hit;
                    _pressMouse = mouse;
                    _pressTravel = 0f;
                    if (_host != null) _host.SetMainActorHeld(hit);
                }
            }

            if (_pressedId != null && held && !down)
                _pressTravel = Mathf.Max(_pressTravel, Vector2.Distance(mouse, _pressMouse));

            if (up && _pressedId != null)
            {
                if (_pressTravel < ClickSlop)
                    _inner.Select(_pressedId);
                CancelPress();
            }
        }

        void CancelPress()
        {
            if (_host != null) _host.SetMainActorHeld(null);
            _pressedId = null;
        }

        public void Select(string id)
        {
            _inner.Select(id);
        }

        public void ClearSelection()
        {
            _inner.ClearSelection();
        }

        public void SetFrozen(string id)
        {
            _frozenId = string.IsNullOrEmpty(id) ? null : id;
            _inner.SetFrozen(id);
        }

        public void SetSlow(HashSet<string> ids)
        {
            _slowIds.Clear();
            if (ids != null)
            {
                foreach (var id in ids)
                    if (!string.IsNullOrEmpty(id)) _slowIds.Add(id);
            }
            _inner.SetSlow(ids);
        }

        public bool TryFocusPoint(string id, out Vector2 point)
        {
            if (_host != null) return _host.TryProjectMainFocus(id, out point);
            point = default;
            return false;
        }

        public bool TryHeadPoint(string id, out Vector2 head)
        {
            if (_host != null) return _host.TryProjectMainHead(id, out head);
            head = default;
            return false;
        }

        public bool BeginStand(string a, string b)
        {
            bool ok = _inner.BeginStand(a, b);
            if (ok)
            {
                if (!string.IsNullOrEmpty(a)) _standIds.Add(a);
                if (!string.IsNullOrEmpty(b)) _standIds.Add(b);
            }
            return ok;
        }

        public void ReleaseStand(string a, string b)
        {
            if (!string.IsNullOrEmpty(a)) _standIds.Remove(a);
            if (!string.IsNullOrEmpty(b)) _standIds.Remove(b);
            _inner.ReleaseStand(a, b);
        }

        public bool StandSettled(string a, string b)
        {
            return _inner.StandSettled(a, b);
        }

        public bool StandLost(string a, string b)
        {
            return _inner.StandLost(a, b);
        }

        public void CopyVisibleIds(List<string> dest)
        {
            _inner.CopyVisibleIds(dest);
        }

        public bool IsLeaving(string id)
        {
            return _inner.IsLeaving(id);
        }

        public void SetGrowthDeltas(Dictionary<string, int> deltas, float daySeconds)
        {
            _inner.SetGrowthDeltas(deltas, daySeconds);
        }

        public void ClearGrowthDeltas()
        {
            _inner.ClearGrowthDeltas();
        }

        public bool TryGetPopupAt(string id, out float at)
        {
            return _inner.TryGetPopupAt(id, out at);
        }

        public Texture2D WalkSide(string id)
        {
            return _inner.WalkSide(id);
        }
    }
}
