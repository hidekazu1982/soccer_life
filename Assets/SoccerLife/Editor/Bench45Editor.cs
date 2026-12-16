using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SoccerLife.Characters;

namespace SoccerLife.Characters.EditorTools
{
    /// <summary>
    /// 負荷の確認：今のシーンの char20v6_body をプレハブにし、Bench45 シーンで 45 体並べて Play する。
    /// 測り終わると Play を止め、元のシーンに戻る。結果は Characters/_preview/bench45.txt。
    /// </summary>
    public static class Bench45Editor
    {
        const string SourceName = "char20v6_body";
        const string PrefabPath = "Assets/SoccerLife/Characters/Meshy/char20v6/char20v6_bench.prefab";
        const string ScenePath = "Assets/SoccerLife/Scenes/Bench45.unity";
        const string PendingKey = "SoccerLife.Bench45.Pending";
        const string ReturnKey = "SoccerLife.Bench45.ReturnScene";

        [MenuItem("Tools/SoccerLife/Bench 45 (Play)")]
        static void RunNormal() => Run(false, 45);

        [MenuItem("Tools/SoccerLife/Bench 45 blob shadow (Play)")]
        static void RunBlob() => Run(true, 45);

        // キャラ0体：ゲーム本編など、キャラ以外の負荷を測る（差し引き用）
        [MenuItem("Tools/SoccerLife/Bench 0 baseline (Play)")]
        static void RunBaseline() => Run(true, 0);

        static void Run(bool blob, int count)
        {
            if (EditorApplication.isPlaying) return;

            GameObject src = null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.parent == null && t.name == SourceName) { src = t.gameObject; break; }
            if (src == null) { Debug.LogError("[Bench45] シーンに " + SourceName + " がありません（Setup char20 v6 を先に）"); return; }

            EditorSceneManager.SaveOpenScenes();
            EditorPrefs.SetString(ReturnKey, SceneManager.GetActiveScene().path);

            // 髪と顔の子は DontSave なので入らない（各キャラの OnEnable で作り直される）
            bool wasActive = src.activeSelf;
            src.SetActive(true);
            var prefab = PrefabUtility.SaveAsPrefabAsset(src, PrefabPath);
            src.SetActive(wasActive);
            if (prefab == null) { Debug.LogError("[Bench45] プレハブを作れませんでした"); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) l.transform.rotation = Quaternion.Euler(40, 160, 0);
            var go = new GameObject("Bench45");
            var runner = go.AddComponent<Bench45Runner>();
            runner.prefab = prefab;
            runner.count = count;
            runner.blobShadow = blob;
            if (count == 0) runner.resultPath = "SoccerLife/Characters/_preview/bench0_baseline.txt";
            else if (blob) runner.resultPath = "SoccerLife/Characters/_preview/bench45_blob.txt";
            System.IO.Directory.CreateDirectory("Assets/SoccerLife/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorPrefs.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredEditMode || !EditorPrefs.GetBool(PendingKey, false)) return;
                EditorPrefs.SetBool(PendingKey, false);
                AssetDatabase.Refresh();
                var back = EditorPrefs.GetString(ReturnKey, "");
                if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back);
            };
        }
    }
}
