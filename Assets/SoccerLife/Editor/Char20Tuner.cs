using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoccerLife.Characters.EditorTools
{
    /// <summary>
    /// 試作用：顔と髪のバランス合わせ。
    /// Characters/_preview/char20_params.json を置く（または書き換える）と、その数値を char20 の髪と顔に入れて、
    /// 立ちポーズ（バインドポーズ）の正面と横を、遠近感なしで撮って _preview/char20_front.png / char20_side.png に保存する。
    /// デザイン画と重ねて比べるための道具。
    /// </summary>
    public class Char20Tuner : AssetPostprocessor
    {
        const string Dir = "Assets/SoccerLife/Characters/_preview";
        const string ParamsPath = Dir + "/char20_params.json";

        [System.Serializable]
        class Params
        {
            public float hairTop = 1.016f, hairWidth = 0.66f, hairOffsetZ = 0f, hairStretchY = 1f;
            public float eyeX = 0.6f, eyeY = -0.22f, eyeScale = 0.8f;
            public float browY = 0.36f, browScale = 0.8f;
            public float mouthY = -0.74f, mouthScale = 0.36f;
            public float orthoSize = 0.62f;
            public float surfaceOffset = 0.004f;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
                if (p == ParamsPath) { EditorApplication.delayCall += Run; break; }
        }

        [MenuItem("Tools/SoccerLife/Tune char20 (front+side)")]
        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var prm = File.Exists(ParamsPath) ? JsonUtility.FromJson<Params>(File.ReadAllText(ParamsPath)) : new Params();

            GameObject target = null;
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
                if (a.gameObject.name.StartsWith("char20")) { target = a.gameObject; break; }
            if (target == null) { Debug.LogWarning("[Char20Tuner] char20 が見つかりません"); return; }

            var hair = target.GetComponent<HairAttach25>();
            var face = target.GetComponent<FaceParts25>();
            if (hair != null)
            {
                Undo.RecordObject(hair, "Tune hair");
                hair.top = prm.hairTop; hair.width = prm.hairWidth; hair.offsetZ = prm.hairOffsetZ; hair.stretchY = prm.hairStretchY;
                hair.Rebuild(); EditorUtility.SetDirty(hair);
            }
            if (face != null)
            {
                Undo.RecordObject(face, "Tune face");
                face.autoFit = true;
                face.eyeX = prm.eyeX; face.eyeY = prm.eyeY; face.eyeScale = prm.eyeScale;
                face.browY = prm.browY; face.browScale = prm.browScale;
                face.mouthY = prm.mouthY; face.mouthScale = prm.mouthScale; face.surfaceOffset = prm.surfaceOffset;
                face.Rebuild(); EditorUtility.SetDirty(face);
            }
            EditorSceneManager.MarkSceneDirty(target.scene);
            EditorSceneManager.SaveOpenScenes();

            Capture(target, prm.orthoSize);
        }

        static void Capture(GameObject target, float orthoSize)
        {
            var root = target.transform;
            var animator = target.GetComponent<Animator>();
            bool animWasEnabled = animator.enabled;
            animator.enabled = false;

            // 立ちポーズ（メッシュのバインドポーズ）に一時的に戻す
            var smr = target.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones = smr.bones;
            var saved = new (Vector3 p, Quaternion r, Vector3 s)[bones.Length];
            for (int i = 0; i < bones.Length; i++) saved[i] = (bones[i].localPosition, bones[i].localRotation, bones[i].localScale);
            var order = new System.Collections.Generic.List<int>();
            for (int i = 0; i < bones.Length; i++) order.Add(i);
            order.Sort((x, y) => Depth(bones[x]).CompareTo(Depth(bones[y])));
            var bind = smr.sharedMesh.bindposes;
            foreach (var i in order)
            {
                var m = smr.transform.localToWorldMatrix * bind[i].inverse;
                bones[i].SetPositionAndRotation(m.GetColumn(3), m.rotation);
            }

            // 体はスキニングの更新に頼らず、メッシュそのもの（＝バインドポーズの形）を同じ位置に置いて撮る
            var still = new GameObject("_TunerBody") { hideFlags = HideFlags.HideAndDontSave };
            still.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            still.transform.localScale = smr.transform.lossyScale;
            still.AddComponent<MeshFilter>().sharedMesh = smr.sharedMesh;
            var mr = still.AddComponent<MeshRenderer>();
            mr.sharedMaterials = smr.sharedMaterials;
            var mpb = new MaterialPropertyBlock();
            smr.GetPropertyBlock(mpb); mr.SetPropertyBlock(mpb);
            bool smrWas = smr.enabled; smr.enabled = false;

            var go = new GameObject("_TunerCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.nearClipPlane = 0.01f; cam.farClipPlane = 20f;
            var rt = new RenderTexture(1024, 1024, 24);
            cam.targetTexture = rt;
            Directory.CreateDirectory(Dir);

            var center = root.position + root.up * orthoSize;
            Shot(cam, rt, center + root.forward * 5f, center, Dir + "/char20_front.png");
            Shot(cam, rt, center + root.right * 5f, center, Dir + "/char20_side.png");   // 他のキャラが手前に入らない側から撮る

            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(still);
            smr.enabled = smrWas;

            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localPosition = saved[i].p; bones[i].localRotation = saved[i].r; bones[i].localScale = saved[i].s;
            }
            animator.enabled = animWasEnabled;
            AssetDatabase.Refresh();
            Debug.Log("[Char20Tuner] 正面と横を保存しました");
        }

        static int Depth(Transform t) { int d = 0; while (t.parent != null) { t = t.parent; d++; } return d; }

        static void Shot(Camera cam, RenderTexture rt, Vector3 pos, Vector3 lookAt, string path)
        {
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
