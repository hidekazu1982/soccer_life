using System.IO;
using UnityEditor;
using UnityEngine;

namespace SoccerLife.Characters.EditorTools
{
    /// <summary>
    /// 試作用：シーン上の char20 を正面から撮って PNG に保存する（エディタの画面が見えないときの確認用）。
    /// 出力先は Temp/char20_preview.png（プロジェクトには残さない）と、確認用に Assets/SoccerLife/Characters/_preview/。
    /// </summary>
    public static class Char20Preview
    {
        const string DoneKey = "SoccerLife.Char20Preview.run2";
        const string OutDir = "Assets/SoccerLife/Characters/_preview";

        [InitializeOnLoadMethod]
        static void AutoOnce()
        {
            // 依頼があったときだけ撮る：キーを 1 にしておくと、次のコンパイル後に1回撮る
            if (EditorPrefs.GetInt(DoneKey, 1) == 0) return;
            EditorApplication.delayCall += () => EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (Capture()) EditorPrefs.SetInt(DoneKey, 0);
            };
        }

        [MenuItem("Tools/SoccerLife/Capture char20 Preview")]
        static void CaptureMenu() => Capture();

        static bool Capture()
        {
            GameObject target = null;
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
                if (a.gameObject.name.StartsWith("char20")) { target = a.gameObject; break; }
            if (target == null) return false;

            var animator = target.GetComponent<Animator>();
            var head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            var root = target.transform;
            Vector3 headPos = head != null ? head.position + root.up * 0.1f : root.position + root.up * 0.8f;

            var go = new GameObject("_PreviewCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.78f, 0.82f, 0.86f);
            cam.fieldOfView = 20f;
            cam.nearClipPlane = 0.01f;
            var rt = new RenderTexture(768, 1024, 24);
            cam.targetTexture = rt;

            Directory.CreateDirectory(OutDir);
            // 顔のアップと全身の2枚
            Shot(cam, rt, headPos + root.forward * 1.3f, headPos, OutDir + "/char20_face.png");
            var bodyCenter = root.position + root.up * 0.5f;
            Shot(cam, rt, bodyCenter + root.forward * 3.2f, bodyCenter, OutDir + "/char20_body.png");

            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            Debug.Log("[Char20Preview] 保存しました: " + OutDir);
            return true;
        }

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
