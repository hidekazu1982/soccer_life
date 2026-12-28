using System.Collections.Generic;
using SoccerClub.World;
using SoccerLife.Adv;
using UnityEngine;

namespace SoccerLife.Match3D
{
    /// <summary>MatchPitchStage のうち、サッカーの動き（場面と、動き1つずつ）を再生する部分。</summary>
    public sealed partial class MatchPitchStage
    {
        const string MotionPath = Root + "soccer_motion";
        const float SceneHoldSeconds = 0.8f;   // 場面の最後で止める時間。そのあと最初から
        const float ClipHoldSeconds = 0.5f;
        const float CutDistance = 0.8f;        // カメラが1コマでこれより動いたら、画面の切り替え

        sealed class MotionActor
        {
            public AdvCharacter Character;
            public SoccerPoseRig Rig;
            public Transform Shadow;
            public Vector3 ShadowScale;
            public int Face = -1;
            public bool Used;
        }

        SoccerMotionData _motion;
        MotionScene _scene;
        MotionClip _clip;
        float _motionTime;
        readonly List<MotionActor> _pool = new List<MotionActor>();   // 作った選手は使い回す
        readonly List<MotionActor> _acting = new List<MotionActor>();
        readonly List<Transform> _puffs = new List<Transform>();
        readonly float[] _poseBuf = new float[SoccerPoseMath.Count];
        Material _puffWhite, _puffGrass;
        Vector3 _lastBall;

        public bool MotionPlaying => _scene != null || _clip != null || _entranceActive;
        public float MotionSpeed { get; set; } = 1f;
        public string MotionLabel => _scene != null ? _scene.Label : (_clip != null ? _clip.Label : "");

        public IReadOnlyList<MotionScene> MotionScenes => LoadMotion() ? _motion.Scenes : (IReadOnlyList<MotionScene>)new MotionScene[0];
        public IReadOnlyList<MotionClip> MotionClips => LoadMotion() ? _motion.Clips : (IReadOnlyList<MotionClip>)new MotionClip[0];

        bool LoadMotion()
        {
            if (_motion != null) return true;
            var asset = Resources.Load<TextAsset>(MotionPath);
            if (asset == null)
            {
                Debug.LogError("[Match3D] Resources/" + MotionPath + ".bytes がありません");
                return false;
            }
            _motion = SoccerMotionData.Parse(asset.bytes);
            return true;
        }

        /// <summary>場面（パスからゴール・ドリブルを奪う など）を最初から再生する。終わったらくり返す。</summary>
        public void PlayScene(int index)
        {
            if (!LoadMotion() || index < 0 || index >= _motion.Scenes.Count) return;
            StartMotion();
            _scene = _motion.Scenes[index];
            int gk = FindKeeperClub();
            foreach (var a in _scene.Actors)
                _acting.Add(Acquire(SoccerMotionData.HairIds[a.Hair], a.HairColor, a.Kit == 0 ? _homeEmblem : a.Kit == 1 ? _awayEmblem : gk));
            PlaceCast();
            ApplyMotion();
        }

        /// <summary>動きを1つだけ、寄ったカメラで再生する。</summary>
        public void PlayClip(int index)
        {
            if (!LoadMotion() || index < 0 || index >= _motion.Clips.Count) return;
            StartMotion();
            _clip = _motion.Clips[index];
            bool keeper = _clip.Id.StartsWith("gk_");
            _acting.Add(Acquire(SoccerMotionData.HairIds[0], 0, keeper ? FindKeeperClub() : _homeEmblem));
            PlaceCast();
            _ball.gameObject.SetActive(false);
            _cam.transform.localPosition = new Vector3(0.05f, 1.1f, -4.9f);
            _cam.transform.LookAt(_root.transform.TransformPoint(new Vector3(0.05f, 0.6f, 0f)), Vector3.up);
            _cam.fieldOfView = 29f;
            ApplyMotion();
        }

        void StartMotion()
        {
            SetView(View.AttackRight); // 前の再生もここで止まる
            BuildBallPatches();
            _motionTime = 0f;
            _lastBall = Vector3.zero;
            _ball.localRotation = Quaternion.identity;
        }

        /// <summary>再生をやめて、見本の選手が立つ画面に戻す準備をする（SetView から呼ぶ）。</summary>
        void StopMotion()
        {
            _mirror = false;
            _matchTime = -1f;
            _frontContact = -1f;
            _homeAttacks = true;
            _entranceActive = false;
            _entranceTime = -1f;
            _entrance.Clear();
            _scene = null;
            _clip = null;
            foreach (var a in _acting)
            {
                a.Used = false;
                a.Character.SetPosture(AdvCharacter.PostureMode.Stand, true);
                a.Character.SetVisible(false);
                if (a.Shadow != null) a.Shadow.gameObject.SetActive(false);
            }
            _acting.Clear();
            foreach (var p in _puffs) p.gameObject.SetActive(false);
            if (_ball != null) _ball.gameObject.SetActive(true);
        }

        MotionActor NewActor(string hairStyle)
        {
            var a = new MotionActor { Character = new AdvCharacter(Layer, _root.transform, hairStyle) };
            a.Rig = new SoccerPoseRig(a.Character);
            a.Shadow = NewBlobShadow();
            if (a.Shadow != null) a.ShadowScale = a.Shadow.localScale;
            _pool.Add(a);
            return a;
        }

        /// <summary>空いている体を 1 つ使う。同じ髪型の体があればそれを、無ければ髪だけ付け替える。</summary>
        MotionActor Acquire(string hairStyle, int hairColor, int emblem, string accessory = null, AdvFace face = default(AdvFace))
        {
            MotionActor a = null;
            foreach (var p in _pool)
            {
                if (p.Used) continue;
                if (a == null) a = p;
                if (p.Character.HairStyle != hairStyle) continue;
                a = p;
                break;
            }
            if (a == null) a = NewActor(hairStyle);
            else a.Character.SetHairStyle(hairStyle);
            a.Used = true;
            a.Face = -1;
            a.Character.SetHairColor(AdvCharacter.HairPresetColors[SceneHairColor[hairColor]]);
            a.Character.ApplyClubColor(emblem, emblem == _awayEmblem && _awaySwap);
            // 選手が決まっていないときは、出る順番を名前の代わりにして装飾と顔を決める。体は使い回すので、顔は必ず付け直す
            string sample = "見本" + _acting.Count;
            bool male = System.Array.IndexOf(AdvCharacter.MaleHairStyles, hairStyle) >= 0;
            a.Character.SetAccessory(accessory ?? AdvAccessory.PickFor(sample, male));
            a.Character.SetFace(string.IsNullOrEmpty(face.Eye) ? AdvLook.FaceFor(sample, male) : face);
            a.Character.SetVisible(true);
            if (a.Shadow != null) a.Shadow.gameObject.SetActive(true);
            return a;
        }

        // 場面のデータの髪色（茶・黒・金・赤茶・灰）は HairPresetColors と同じ並び
        static readonly int[] SceneHairColor = { 0, 1, 2, 3, 4 };

        Transform NewBlobShadow()
        {
            if (_castShadows.Count == 0) return null;
            var src = _castShadows[0];
            var s = NewMeshObject("motion_shadow", src.GetComponent<MeshFilter>().sharedMesh, src.GetComponent<MeshRenderer>().sharedMaterial, false);
            s.localScale = src.localScale;
            return s;
        }

        /// <summary>キーパーの服の色に借りるクラブ：自分と相手のどちらの色からも離れたクラブ。</summary>
        int FindKeeperClub()
        {
            var clubs = WorldFactory.Clubs;
            if (clubs == null || clubs.Length == 0) return 1;
            Color h = ClubColor(_homeEmblem), w = ClubColor(_awayEmblem);
            int best = 1;
            float far = -1f;
            for (int i = 1; i <= clubs.Length; i++)
            {
                Color c = ClubColor(i);
                float d = Mathf.Min(ColorGap(c, h), ColorGap(c, w));
                if (d <= far) continue;
                far = d;
                best = i;
            }
            return best;
        }

        static float ColorGap(Color a, Color b)
        {
            return (a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b);
        }

        void TickMotion(float dt)
        {
            if (!MotionPlaying) return;
            if (_entranceActive)
            {
                foreach (var a in _acting) a.Character.Tick(dt);
                return;
            }
            if (_matchTime >= 0f)
            {
                // 本番の試合では、試合画面が決めた時刻の絵を出す（くり返さない）
                _motionTime = _matchTime;
                foreach (var a in _acting) a.Character.Tick(dt);
                ApplyMotion();
                return;
            }
            _motionTime += dt * MotionSpeed;
            float end = _scene != null ? _scene.Duration + SceneHoldSeconds : _clip.Loop ? float.MaxValue : _clip.Duration + ClipHoldSeconds;
            if (_motionTime >= end) _motionTime = 0f;
            foreach (var a in _acting) a.Character.Tick(dt); // まばたきと表情だけ進む
            ApplyMotion();
        }

        void ApplyMotion()
        {
            if (_scene != null) ApplyScene();
            else if (_clip != null) ApplyClip();
        }

        void ApplyClip()
        {
            var a = _acting[0];
            _clip.Sample(_motionTime, _poseBuf);
            a.Character.SetLocalPosition(Vector3.zero);
            a.Character.SetYaw(_clip.Id.StartsWith("gk_") || _clip.Id == "celebrate" ? 180f : 118f);
            SetFace(a, _clip.Face);
            a.Rig.Apply(_poseBuf);
            PlaceMotionShadow(a);
        }

        void ApplyScene()
        {
            float x = Mathf.Clamp(_motionTime * MotionScene.Fps, 0f, _scene.Frames.Length - 1);
            int i = Mathf.Min((int)x, _scene.Frames.Length - 2);
            float k = x - i;
            float sx = _mirror ? -1f : 1f; // 左へ攻めるときは左右を入れ替える
            var f = _scene.Frames[i];
            var g = _scene.Frames[i + 1];

            Vector3 eye0 = new Vector3(sx * f.EyeX, f.EyeY, f.EyeZ), eye1 = new Vector3(sx * g.EyeX, g.EyeY, g.EyeZ);
            float ck = (eye1 - eye0).magnitude > CutDistance ? 0f : k;
            _cam.transform.localPosition = Vector3.Lerp(eye0, eye1, ck);
            var look = Vector3.Lerp(new Vector3(sx * f.LookX, f.LookY, f.LookZ), new Vector3(sx * g.LookX, g.LookY, g.LookZ), ck);
            _cam.transform.LookAt(_root.transform.TransformPoint(look), Vector3.up);
            _cam.fieldOfView = Mathf.Lerp(f.Fov, g.Fov, ck);

            var ball = Vector3.Lerp(new Vector3(sx * f.BallX, f.BallY, f.BallZ), new Vector3(sx * g.BallX, g.BallY, g.BallZ), k);
            if (_motionTime > 0f)
            {
                var move = ball - _lastBall;
                move.y = 0f;
                if (move.sqrMagnitude > 1e-8f && move.magnitude < CutDistance)
                    _ball.localRotation = Quaternion.AngleAxis(move.magnitude / BallRadius * Mathf.Rad2Deg * 0.7f, Vector3.Cross(Vector3.up, move.normalized)) * _ball.localRotation;
            }
            _lastBall = ball;
            _ball.localPosition = ball;

            for (int n = 0; n < _acting.Count; n++)
            {
                var a = _acting[n];
                var p = f.Actors[n];
                var q = g.Actors[n];
                a.Character.SetLocalPosition(Vector3.Lerp(new Vector3(sx * p.X, p.Y, p.Z), new Vector3(sx * q.X, q.Y, q.Z), k));
                a.Character.SetYaw(sx * Mathf.LerpAngle(p.Yaw, q.Yaw, k));
                SetFace(a, p.Face);
                for (int j = 0; j < _poseBuf.Length; j++) _poseBuf[j] = p.Pose[j] + (q.Pose[j] - p.Pose[j]) * k;
                if (_mirror) MirrorPose(_poseBuf);
                a.Rig.Apply(_poseBuf);
                PlaceMotionShadow(a);
            }

            if (_frontContact >= 0f) ApplyFrontCamera();
            ShowPuffs(f.Puffs);
            ShowGoalEffect();
        }

        void SetFace(MotionActor a, int face)
        {
            if (a.Face == face) return;
            a.Face = face;
            if (!a.Character.TrySetExpressionByName(SoccerMotionData.FaceIds[face]))
                Debug.LogWarning("[Match3D] 表情 " + SoccerMotionData.FaceIds[face] + " が AdvExpressions.csv にありません");
        }

        void PlaceMotionShadow(MotionActor a)
        {
            if (a.Shadow == null) return;
            // 跳んだり倒れたりしても、頭と腰の真ん中の真下に出す。横になっているときは大きくする
            var head = _root.transform.InverseTransformPoint(a.Character.HeadWorldPosition);
            var hips = _root.transform.InverseTransformPoint(a.Rig.Ready ? a.Rig.HipsWorldPosition : a.Character.HeadWorldPosition);
            a.Shadow.localPosition = new Vector3((head.x + hips.x) * 0.5f, 0.012f, (head.z + hips.z) * 0.5f);
            float lying = Mathf.Clamp01(new Vector3(head.x - hips.x, 0f, head.z - hips.z).magnitude / 0.22f);
            a.Shadow.localScale = a.ShadowScale * (1f + 0.45f * lying * lying);
        }

        void ShowPuffs(ScenePuff[] puffs)
        {
            if (_puffWhite == null)
            {
                var shader = Shader.Find("SoccerLife/Diorama") ?? Shader.Find("Sprites/Default");
                _puffWhite = new Material(shader) { name = "m3d_puff_white", color = Hex(0xFAFAEA) };
                _puffGrass = new Material(shader) { name = "m3d_puff_grass", color = Hex(0x80B848) };
                _owned.Add(_puffWhite);
                _owned.Add(_puffGrass);
            }
            while (_puffs.Count < puffs.Length)
                _puffs.Add(NewMeshObject("puff", _ball.GetComponent<MeshFilter>().sharedMesh, _puffWhite, false));
            for (int i = 0; i < _puffs.Count; i++)
            {
                bool on = i < puffs.Length;
                if (_puffs[i].gameObject.activeSelf != on) _puffs[i].gameObject.SetActive(on);
                if (!on) continue;
                _puffs[i].localPosition = new Vector3(_mirror ? -puffs[i].X : puffs[i].X, puffs[i].Y, puffs[i].Z);
                _puffs[i].localScale = Vector3.one * puffs[i].Radius;
                _puffs[i].GetComponent<MeshRenderer>().sharedMaterial = puffs[i].Grass ? _puffGrass : _puffWhite;
            }
        }

        void ShowGoalEffect()
        {
            if (_scene.GoalTime < 0f) return;
            float s = _motionTime - _scene.GoalTime;
            float push = s <= 0f ? 0f : Mathf.Clamp01(s / 0.07f) * Mathf.Exp(-2.4f * s) * (0.68f + 0.32f * Mathf.Cos(13f * s));
            var net = _mirror ? _netLeft : _netRight;
            if (net != null && net.sharedMesh != null)
            {
                string shape = _scene.GoalSide > 0 ? "bulge_far" : "bulge_near";
                for (int i = 0; i < net.sharedMesh.blendShapeCount; i++)
                    net.SetBlendShapeWeight(i, net.sharedMesh.GetBlendShapeName(i).EndsWith(shape) ? 100f * push : 0f);
            }
            if (_homeAttacks) SetCheer(s <= 0f ? 0f : 0.85f * Mathf.Clamp01(s / 0.25f));
        }

        /// <summary>ボールに黒い五角形12個を付ける（転がるのが見えるように）。</summary>
        void BuildBallPatches()
        {
            if (_ball.childCount > 0) return;
            float ph = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var centers = new List<Vector3>();
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    centers.Add(new Vector3(0f, a, b * ph));
                    centers.Add(new Vector3(a, b * ph, 0f));
                    centers.Add(new Vector3(b * ph, 0f, a));
                }
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            foreach (var raw in centers)
            {
                var c = raw.normalized;
                var side = Vector3.Cross(c, new Vector3(0.3f, 0.5f, 0.81f)).normalized;
                var up = Vector3.Cross(c, side);
                int first = v.Count;
                v.Add(c * 1.03f);
                n.Add(c);
                for (int k = 0; k < 5; k++)
                {
                    float r = k * 2f * Mathf.PI / 5f;
                    var p = c * Mathf.Cos(0.34f) + (side * Mathf.Cos(r) + up * Mathf.Sin(r)) * Mathf.Sin(0.34f);
                    v.Add(p * 1.03f);
                    n.Add(c);
                }
                for (int k = 0; k < 5; k++)
                {
                    int p = first + 1 + k, q = first + 1 + (k + 1) % 5;
                    // 外から見て表になる順にそろえる
                    bool outward = Vector3.Dot(Vector3.Cross(v[p] - v[first], v[q] - v[first]), c) > 0f;
                    t.Add(first);
                    t.Add(outward ? p : q);
                    t.Add(outward ? q : p);
                }
            }
            var mesh = new Mesh { name = "m3d_ball_patches" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            _owned.Add(mesh);
            var mat = new Material(Shader.Find("SoccerLife/Diorama") ?? Shader.Find("Sprites/Default")) { name = "m3d_ball_patches", color = Hex(0x20222E) };
            _owned.Add(mat);
            var child = NewMeshObject("ball_patches", mesh, mat, false);
            child.SetParent(_ball, false);
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
        }

        void DisposeMotion()
        {
            _entranceActive = false;
            _entranceTime = -1f;
            _entrance.Clear();
            _scene = null;
            _clip = null;
            _acting.Clear();
            foreach (var a in _pool) a.Character.Dispose();
            _pool.Clear();
            _puffs.Clear();
        }
    }
}
