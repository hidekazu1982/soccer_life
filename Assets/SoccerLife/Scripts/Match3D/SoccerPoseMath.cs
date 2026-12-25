using System;

namespace SoccerLife.Match3D
{
    /// <summary>
    /// 姿勢の数字（28個）から骨15本の向きを計算する。Unity の部品は使わない（計算だけ）。
    /// 計算は「前＝-Y、左＝+X、上＝+Z」の向きで行い、最後に Unity のモデルの向き（前＝+Z、左＝-X、上＝+Y）に直す。
    /// </summary>
    public static class SoccerPoseMath
    {
        // 数字の並び。px＝左右、lift＝腰の高さの差、pz＝前後（1＝キャラの背）、ほかは度
        public const int Px = 0, Lift = 1, Pz = 2, HipPitch = 3, HipRoll = 4, HipYaw = 5;
        public const int SpinePitch = 6, SpineRoll = 7, SpineYaw = 8, HeadPitch = 9, HeadRoll = 10, HeadYaw = 11;
        public const int ArmL = 12, ArmR = 15;  // 前後の振り・外への開き・ひじ
        public const int LegL = 18, LegR = 23;  // 前後の振り・外への開き・ひざ・つま先・外ひねり
        public const int Count = 28;

        public const int BoneCount = 15;
        public static readonly string[] BoneNames =
        {
            "hips", "spine", "head", "upperarm.L", "forearm.L", "upperarm.R", "forearm.R",
            "thigh.L", "shin.L", "thigh.R", "shin.R", "foot.L", "foot.R", "hand.L", "hand.R",
        };
        public static readonly int[] Parent = { -1, 0, 1, 1, 3, 1, 5, 0, 7, 0, 9, 8, 10, 4, 6 };

        // 骨の付け根（x＝左、y＝後ろ、z＝上）
        public static readonly float[,] Head =
        {
            { 0f, 0f, .19f }, { 0f, 0f, .29f }, { 0f, 0f, .42f }, { .125f, 0f, .37f }, { .19f, 0f, .3f }, { -.125f, 0f, .37f }, { -.19f, 0f, .3f },
            { .062f, 0f, .19f }, { .062f, 0f, .1f }, { -.062f, 0f, .19f }, { -.062f, 0f, .1f }, { .062f, .012f, .045f }, { -.062f, .012f, .045f },
            { .232f, 0f, .255f }, { -.232f, 0f, .255f },
        };

        const float ArmDirX = .0651f, ArmDirZ = -.07f;
        const float RestArmOpen = 43f;

        public static float[] AxisAngle(float x, float y, float z, float deg)
        {
            double l = Math.Sqrt(x * x + y * y + z * z);
            double ux = x / l, uy = y / l, uz = z / l, a = deg * Math.PI / 180.0, c = Math.Cos(a), s = Math.Sin(a), t = 1 - c;
            return new[]
            {
                (float)(t * ux * ux + c), (float)(t * ux * uy - s * uz), (float)(t * ux * uz + s * uy),
                (float)(t * ux * uy + s * uz), (float)(t * uy * uy + c), (float)(t * uy * uz - s * ux),
                (float)(t * ux * uz - s * uy), (float)(t * uy * uz + s * ux), (float)(t * uz * uz + c),
            };
        }

        static float[] RX(float d) { return AxisAngle(1f, 0f, 0f, d); }
        static float[] RY(float d) { return AxisAngle(0f, 1f, 0f, d); }
        static float[] RZ(float d) { return AxisAngle(0f, 0f, 1f, d); }

        public static float[] Mul(float[] a, float[] b)
        {
            var r = new float[9];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    r[i * 3 + j] = a[i * 3] * b[j] + a[i * 3 + 1] * b[3 + j] + a[i * 3 + 2] * b[6 + j];
            return r;
        }

        /// <summary>骨ごとの全体の回転（3×3、計算の向きのまま）。</summary>
        public static void Solve(float[] p, float[][] global)
        {
            var local = new float[BoneCount][];
            local[0] = Mul(Mul(RZ(p[HipYaw]), RY(p[HipRoll])), RX(p[HipPitch]));
            local[1] = Mul(Mul(RZ(p[SpineYaw]), RY(p[SpineRoll])), RX(p[SpinePitch]));
            local[2] = Mul(Mul(RZ(p[HeadYaw]), RY(p[HeadRoll])), RX(p[HeadPitch]));
            SolveArm(p, ArmL, 1f, local, 3, 4, 13);
            SolveArm(p, ArmR, -1f, local, 5, 6, 14);
            SolveLeg(p, LegL, 1f, local, 7, 8, 11);
            SolveLeg(p, LegR, -1f, local, 9, 10, 12);
            for (int i = 0; i < BoneCount; i++)
                global[i] = Parent[i] < 0 ? local[i] : Mul(global[Parent[i]], local[i]);
        }

        static void SolveArm(float[] p, int o, float side, float[][] local, int upper, int fore, int hand)
        {
            local[upper] = Mul(RX(-p[o]), RY(-side * (p[o + 1] - RestArmOpen)));
            // 腕の向き × 前 を軸に、ひじを前へ曲げる
            local[fore] = AxisAngle(ArmDirZ, 0f, -side * ArmDirX, p[o + 2]);
            local[hand] = RX(0f);
        }

        static void SolveLeg(float[] p, int o, float side, float[][] local, int thigh, int shin, int foot)
        {
            local[thigh] = Mul(Mul(RX(-p[o]), RY(-side * p[o + 1])), RZ(side * p[o + 4]));
            local[shin] = RX(p[o + 2]);
            local[foot] = RX(p[o + 3]);
        }

        /// <summary>計算の向きの回転を、Unity のモデルの向きの四元数（x, y, z, w）に直す。</summary>
        public static void ToUnityQuaternion(float[] g, float[] q)
        {
            // S = (x→-x, z→y, y→-z)。R' = S R S^T
            int[] from = { 0, 2, 1 };
            float[] sign = { -1f, 1f, -1f };
            var m = new float[9];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    m[i * 3 + j] = sign[i] * sign[j] * g[from[i] * 3 + from[j]];
            float tr = m[0] + m[4] + m[8];
            if (tr > 0f)
            {
                float s = (float)Math.Sqrt(tr + 1f) * 2f;
                q[3] = .25f * s; q[0] = (m[7] - m[5]) / s; q[1] = (m[2] - m[6]) / s; q[2] = (m[3] - m[1]) / s;
            }
            else if (m[0] > m[4] && m[0] > m[8])
            {
                float s = (float)Math.Sqrt(1f + m[0] - m[4] - m[8]) * 2f;
                q[3] = (m[7] - m[5]) / s; q[0] = .25f * s; q[1] = (m[1] + m[3]) / s; q[2] = (m[2] + m[6]) / s;
            }
            else if (m[4] > m[8])
            {
                float s = (float)Math.Sqrt(1f + m[4] - m[0] - m[8]) * 2f;
                q[3] = (m[2] - m[6]) / s; q[0] = (m[1] + m[3]) / s; q[1] = .25f * s; q[2] = (m[5] + m[7]) / s;
            }
            else
            {
                float s = (float)Math.Sqrt(1f + m[8] - m[0] - m[4]) * 2f;
                q[3] = (m[3] - m[1]) / s; q[0] = (m[2] + m[6]) / s; q[1] = (m[5] + m[7]) / s; q[2] = .25f * s;
            }
        }

        static float Smooth(float a, float b, float x)
        {
            float t = (x - a) / (b - a);
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// 1つの頂点の重み（15本ぶん）を直す。すねの下を足首へ、前腕の先を手首へ分け、
        /// 腕に付いていたシャツの脇の点を背中へ移す（腕を上げたときに脇が三角にとがるのを防ぐ）。
        /// 位置は x＝左、z＝上（キャラの背＝1）。
        /// fixArmpit＝false なら脇は直さない（胴と袖がつながった adv_uniform は、脇の重みを作るときに付けてある）。
        /// </summary>
        public static void FixWeights(float[] w, float x, float z, bool fixArmpit = true)
        {
            float foot = 1f - Smooth(.034f, .062f, z);
            Move(w, 8, 11, foot);
            Move(w, 10, 12, foot);
            FixArm(w, x, z, 1f, 3, 4, 13, fixArmpit);
            FixArm(w, x, z, -1f, 5, 6, 14, fixArmpit);
        }

        static void FixArm(float[] w, float x, float z, float side, int upper, int fore, int hand, bool fixArmpit)
        {
            float l = (float)Math.Sqrt(ArmDirX * ArmDirX + ArmDirZ * ArmDirZ), dx = side * ArmDirX / l, dz = ArmDirZ / l;
            float along = (x - side * .232f) * dx + (z - .255f) * dz;
            Move(w, fore, hand, Smooth(-.012f, .012f, along));
            if (!fixArmpit || x * side <= 0f) return;
            float outward = (x - side * .125f) * (-dz * side) + (z - .37f) * (dx * side);
            float bad = 1f - Smooth(-.070f, -.055f, outward);
            Move(w, upper, 1, bad);
            Move(w, fore, 1, bad);
            Move(w, hand, 1, bad);
        }

        static void Move(float[] w, int from, int to, float k)
        {
            float m = w[from] * k;
            w[from] -= m;
            w[to] += m;
        }
    }
}
