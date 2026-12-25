using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SoccerLife.Adv
{
    /// <summary>
    /// キャラの装飾（メガネ・動物の耳・髪飾り）。形は Resources/Adv/AdvAccessories.bytes（装飾 × 髪型）、
    /// 名前と出やすさは Resources/Adv/AdvAccessories.csv。付ける所は AdvCharacter.SetAccessory。
    /// </summary>
    public static class AdvAccessory
    {
        public sealed class Def
        {
            public string Id;
            public string Name;
            public int WeightMale;   // 100 人のうち何人が付けるか
            public int WeightFemale;
        }

        sealed class Shape
        {
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public Vector2[] Uv;
            public int[] Triangles;
        }

        const string ShapePath = "Adv/AdvAccessories";
        const string TablePath = "Adv/AdvAccessoryTable";

        static List<Def> _defs;
        static Color32[] _swatches;
        static Dictionary<string, Shape> _shapes;
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>(); // 全キャラで使い回す

        public static IReadOnlyList<Def> All { get { LoadTable(); return _defs; } }
        public static int SwatchCount { get { LoadShapes(); return Mathf.Max(1, _swatches.Length); } }

        static void LoadTable()
        {
            if (_defs != null) return;
            _defs = new List<Def>();
            var asset = Resources.Load<TextAsset>(TablePath);
            if (asset == null)
            {
                Debug.LogError("[Adv] Resources/" + TablePath + ".csv がありません");
                return;
            }
            var lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++)
            {
                var c = lines[i].Split(',');
                if (c.Length < 4) continue;
                _defs.Add(new Def
                {
                    Id = c[0].Trim(),
                    Name = c[1].Trim(),
                    WeightMale = int.Parse(c[2].Trim(), CultureInfo.InvariantCulture),
                    WeightFemale = int.Parse(c[3].Trim(), CultureInfo.InvariantCulture),
                });
            }
        }

        static void LoadShapes()
        {
            if (_shapes != null) return;
            _shapes = new Dictionary<string, Shape>();
            _swatches = new Color32[0];
            var asset = Resources.Load<TextAsset>(ShapePath);
            if (asset == null)
            {
                Debug.LogError("[Adv] Resources/" + ShapePath + ".bytes がありません");
                return;
            }
            using (var r = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "SLA1") throw new InvalidDataException("AdvAccessories の形式が違います");
                _swatches = new Color32[r.ReadByte()];
                for (int i = 0; i < _swatches.Length; i++) _swatches[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
                int count = r.ReadUInt16();
                for (int s = 0; s < count; s++)
                {
                    string key = ReadText(r) + "/" + ReadText(r);
                    int vertices = r.ReadUInt16();
                    int indices = (int)r.ReadUInt32();
                    var shape = new Shape
                    {
                        Vertices = new Vector3[vertices],
                        Normals = new Vector3[vertices],
                        Uv = new Vector2[vertices],
                        Triangles = new int[indices],
                    };
                    for (int i = 0; i < vertices; i++)
                    {
                        shape.Vertices[i] = new Vector3(r.ReadInt16() / 20000f, r.ReadInt16() / 20000f, r.ReadInt16() / 20000f);
                        shape.Normals[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                        shape.Uv[i] = new Vector2((r.ReadByte() + 0.5f) / _swatches.Length, 0.5f);
                    }
                    for (int i = 0; i < indices; i++) shape.Triangles[i] = r.ReadUInt16();
                    _shapes[key] = shape;
                }
            }
        }

        static string ReadText(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); }

        /// <summary>装飾の形。髪型ごとに置き場所がちがう。無ければ null（警告を出す）。</summary>
        public static Mesh MeshFor(string id, string hairStyle)
        {
            LoadShapes();
            string key = id + "/" + hairStyle;
            Mesh mesh;
            if (Meshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
            Shape s;
            // 顔にかぶる面のように、髪型に関係ない物は「id/*」の 1 つだけを持つ
            if (!_shapes.TryGetValue(key, out s) && !_shapes.TryGetValue(id + "/*", out s))
            {
                Debug.LogWarning("[Adv] 装飾 " + key + " の形がありません");
                return null;
            }
            mesh = new Mesh { name = "adv_accessory_" + id + "_" + hairStyle, hideFlags = HideFlags.DontSave };
            mesh.vertices = s.Vertices;
            mesh.normals = s.Normals;
            mesh.uv = s.Uv;
            mesh.triangles = s.Triangles;
            mesh.RecalculateBounds();
            Meshes[key] = mesh;
            return mesh;
        }

        /// <summary>色見本の絵を塗る。0 番だけキャラの髪の色にする。</summary>
        public static void FillSwatches(Texture2D texture, Color hair)
        {
            LoadShapes();
            for (int i = 0; i < _swatches.Length; i++) texture.SetPixel(i, 0, i == 0 ? hair : (Color)_swatches[i]);
            texture.Apply(false);
        }

        /// <summary>名前から装飾を決める（付けないときは空文字）。同じ名前はいつも同じ。セーブには持たない。</summary>
        public static string PickFor(string displayName, bool male)
        {
            LoadTable();
            uint hash = 2166136261u;
            string key = "装飾" + (displayName ?? "");
            unchecked
            {
                for (int i = 0; i < key.Length; i++) hash = (hash ^ key[i]) * 16777619u;
                hash ^= hash >> 16;
                hash *= 0x85ebca6bu;
                hash ^= hash >> 13;
            }
            int roll = (int)(hash % 100u);
            foreach (var d in _defs)
            {
                roll -= male ? d.WeightMale : d.WeightFemale;
                if (roll < 0) return d.Id;
            }
            return "";
        }
    }
}
