using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SoccerLife.Match3D
{
    /// <summary>サッカーの動き1つ（走る・シュートなど）。1コマは SoccerPoseMath.Count 個の数字。</summary>
    public sealed class MotionClip
    {
        public string Id;
        public string Label;
        public bool Loop;
        public float Duration;
        public float Contact;      // ボールに当たる時間（秒）。無ければ -1
        public int Face;           // SoccerMotionData.FaceIds の番号（見本で使う表情）
        public float[][] Frames;

        public void Sample(float t, float[] result)
        {
            int n = Frames.Length;
            float x = Duration > 0f ? t / Duration : 0f;
            if (Loop) x -= (float)System.Math.Floor(x);
            else x = x < 0f ? 0f : (x > 1f ? 1f : x);
            float f = x * (n - 1);
            int i = (int)f;
            if (i > n - 2) i = n - 2;
            float k = f - i;
            var a = Frames[i];
            var b = Frames[i + 1];
            for (int j = 0; j < result.Length; j++) result[j] = a[j] + (b[j] - a[j]) * k;
        }
    }

    /// <summary>場面の選手1人の、ある時間の姿。位置は Unity の向き（X＝ゴール方向、Z＝奥）。</summary>
    public struct SceneActorFrame
    {
        public float X, Y, Z, Yaw;
        public int Face;
        public float[] Pose;
    }

    public struct ScenePuff
    {
        public float X, Y, Z, Radius;
        public bool Grass;
    }

    public sealed class SceneFrame
    {
        public float EyeX, EyeY, EyeZ, LookX, LookY, LookZ, Fov;
        public float BallX, BallY, BallZ;
        public ScenePuff[] Puffs;
        public SceneActorFrame[] Actors;
    }

    public struct SceneActorInfo
    {
        public int Kit;       // 0＝自分のクラブ、1＝相手、2＝相手のキーパー
        public int Hair;      // SoccerMotionData.HairIds の番号
        public int HairColor; // AdvCharacter.HairPresetColors の番号
    }

    /// <summary>カメラ・ボール・選手全員の動きが入った場面。30 コマ／秒。</summary>
    public sealed class MotionScene
    {
        public const float Fps = 30f;
        public string Id;
        public string Label;
        public float GoalTime;   // ボールがネットに入る時間。無ければ -1
        public int GoalSide;     // 1＝奥のネット、-1＝手前、0＝ゴールなし
        public SceneActorInfo[] Actors;
        public SceneFrame[] Frames;
        public float Duration => (Frames.Length - 1) / Fps;
    }

    /// <summary>Resources/Match3D/soccer_motion.bytes を読む。中身は ai/assets/T-051/tools の export.py が作る。</summary>
    public sealed class SoccerMotionData
    {
        public static readonly string[] FaceIds = { "normal", "focus", "shout", "call", "smile", "sparkle", "surprise", "dive", "tear", "closed", "relief" };
        public static readonly string[] HairIds = { "m03", "m05", "w01", "w05", "w08" };

        public readonly List<MotionClip> Clips = new List<MotionClip>();
        public readonly List<MotionScene> Scenes = new List<MotionScene>();

        public MotionClip FindClip(string id)
        {
            for (int i = 0; i < Clips.Count; i++)
                if (Clips[i].Id == id) return Clips[i];
            return null;
        }

        public static SoccerMotionData Parse(byte[] bytes)
        {
            var data = new SoccerMotionData();
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "SLM1") throw new InvalidDataException("soccer_motion の形式が違います");
                int clips = r.ReadByte();
                for (int i = 0; i < clips; i++)
                {
                    var c = new MotionClip { Id = ReadText(r), Label = ReadText(r), Loop = r.ReadByte() == 1, Duration = r.ReadSingle(), Contact = r.ReadSingle() };
                    c.Frames = new float[r.ReadUInt16()][];
                    c.Face = r.ReadByte();
                    for (int f = 0; f < c.Frames.Length; f++) c.Frames[f] = ReadPose(r);
                    data.Clips.Add(c);
                }
                int scenes = r.ReadByte();
                for (int i = 0; i < scenes; i++) data.Scenes.Add(ReadScene(r));
            }
            return data;
        }

        static MotionScene ReadScene(BinaryReader r)
        {
            var s = new MotionScene { Id = ReadText(r), Label = ReadText(r) };
            s.Frames = new SceneFrame[r.ReadUInt16()];
            s.GoalTime = r.ReadSingle();
            s.GoalSide = r.ReadSByte();
            s.Actors = new SceneActorInfo[r.ReadByte()];
            for (int a = 0; a < s.Actors.Length; a++)
                s.Actors[a] = new SceneActorInfo { Kit = r.ReadByte(), Hair = r.ReadByte(), HairColor = r.ReadByte() };
            for (int f = 0; f < s.Frames.Length; f++)
            {
                var fr = new SceneFrame();
                // ファイルの中は x・奥・高さの順
                fr.EyeX = Meter(r); fr.EyeZ = Meter(r); fr.EyeY = Meter(r);
                fr.LookX = Meter(r); fr.LookZ = Meter(r); fr.LookY = Meter(r);
                fr.Fov = r.ReadInt16() / 100f;
                fr.BallX = Meter(r); fr.BallZ = Meter(r); fr.BallY = Meter(r);
                fr.Puffs = new ScenePuff[r.ReadByte()];
                for (int p = 0; p < fr.Puffs.Length; p++)
                {
                    var q = new ScenePuff { X = Meter(r), Z = Meter(r), Y = Meter(r) };
                    q.Radius = r.ReadInt16() / 10000f;
                    q.Grass = r.ReadByte() == 1;
                    fr.Puffs[p] = q;
                }
                fr.Actors = new SceneActorFrame[s.Actors.Length];
                for (int a = 0; a < fr.Actors.Length; a++)
                {
                    var q = new SceneActorFrame { X = Meter(r), Z = Meter(r), Y = Meter(r) };
                    q.Yaw = 180f - r.ReadInt16() / 100f;
                    q.Face = r.ReadByte();
                    q.Pose = ReadPose(r);
                    fr.Actors[a] = q;
                }
                s.Frames[f] = fr;
            }
            return s;
        }

        static float Meter(BinaryReader r) { return r.ReadInt16() / 1000f; }

        static float[] ReadPose(BinaryReader r)
        {
            var p = new float[SoccerPoseMath.Count];
            for (int i = 0; i < p.Length; i++) p[i] = r.ReadInt16() / (i < 3 ? 5000f : 100f);
            return p;
        }

        static string ReadText(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); }
    }
}
