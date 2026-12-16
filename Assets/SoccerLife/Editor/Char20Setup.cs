using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SoccerLife.Characters;

namespace SoccerLife.Characters.EditorTools
{
    /// <summary>
    /// 試作用：シーン上の2頭身キャラ（char20）に、Muse のデザインに合わせた顔の設定をまとめて入れる。
    /// メニュー Tools > SoccerLife > Apply char20 Face から実行する。
    /// </summary>
    public static class Char20Setup
    {
        const string FaceMatPath = "Assets/SoccerLife/Characters/Face/M_Face20.mat";
        const string DoneKey = "SoccerLife.Char20Face.v2";

        // 試作の一回きり：コンパイル後に自動で1度だけ実行して、シーンを保存する
        [InitializeOnLoadMethod]
        static void AutoApplyOnce()
        {
            if (EditorPrefs.GetBool(DoneKey, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (ApplyFaceInternal() > 0)
                {
                    EditorPrefs.SetBool(DoneKey, true);
                    EditorSceneManager.SaveOpenScenes();
                }
            };
        }

        [MenuItem("Tools/SoccerLife/Apply char20 Face")]
        static void ApplyFace() => ApplyFaceInternal();

        static int ApplyFaceInternal()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FaceMatPath);
            if (mat == null) { Debug.LogError("[Char20Setup] M_Face20 が見つかりません: " + FaceMatPath); return 0; }

            int count = 0;
            foreach (var face in Object.FindObjectsByType<FaceParts25>(FindObjectsSortMode.None))
            {
                if (!face.gameObject.name.StartsWith("char20")) continue;
                Undo.RecordObject(face, "Apply char20 Face");
                face.faceMaterial = mat;
                face.eyes = 0; face.brows = 0; face.mouth = 0;
                face.eyeColor = new Color(0.42f, 0.46f, 0.54f);   // デザインの灰色の黒目
                face.autoFit = true;
                face.eyeX = 0.60f;  face.eyeY = -0.22f; face.eyeScale = 0.80f;
                face.browY = 0.36f; face.browScale = 0.80f;
                face.mouthY = -0.74f; face.mouthScale = 0.36f;
                face.Rebuild();
                EditorUtility.SetDirty(face);
                count++;
            }
            // 試作シーンのライトをキャラの正面側から当てる（キャラは +Z を向いている）
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                Undo.RecordObject(light.transform, "Light from front");
                light.transform.rotation = Quaternion.Euler(40f, 160f, 0f);
            }
            if (count > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Char20Setup] 顔の設定を {count} 体に入れました");
            return count;
        }
    }
}
