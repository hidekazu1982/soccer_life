using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using SoccerLife.Characters;

namespace SoccerLife.Characters.EditorTools
{
    /// <summary>
    /// 試作用：Muse の素体 v6（三角形2,000）の顔を MeshyFaceCleaner でならしてからシーンに置き、
    /// 今の char20 と同じ髪・顔パーツ・色の設定を写す。髪は三角形の上限（髪込み3,000）に合わせて 1,000 版にする。
    /// ほかの char20 は名前を old_ にして非表示にする（消さない）。
    /// メニュー Tools > SoccerLife > Setup char20 v6 から実行できる。コンパイル後に一度だけ自動でも実行する。
    /// </summary>
    public static class Char20v6Setup
    {
        const string Dir = "Assets/SoccerLife/Characters/Meshy/char20v6/";
        const string FbxPath = Dir + "char20_body_bald6_2k_run.fbx";
        const string TexPath = Dir + "char20_body_bald6_2k.png";
        const string HairFbx = "Assets/SoccerLife/Characters/Hair/char20_hair_1k.fbx";
        const string HairTex = "Assets/SoccerLife/Characters/Hair/char20_hair_1k.png";
        const string NewName = "char20v6_body";
        const string DoneKey = "SoccerLife.Char20v6Setup.v1";

        [InitializeOnLoadMethod]
        static void AutoOnce()
        {
            if (EditorPrefs.GetBool(DoneKey, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (Run())
                {
                    EditorPrefs.SetBool(DoneKey, true);
                    EditorSceneManager.SaveOpenScenes();
                }
            };
        }

        [MenuItem("Tools/SoccerLife/Setup char20 v6")]
        static void Menu()
        {
            if (Run()) EditorSceneManager.SaveOpenScenes();
        }

        static bool Run()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (prefab == null) { Debug.LogWarning("[Char20v6] FBX がまだ読み込まれていません"); return false; }

            // 1) 顔をならしたメッシュとテクスチャを作る（毎回作り直す）
            var clean = MeshyFaceCleaner.Clean(FbxPath, TexPath);
            if (clean == null || clean.mesh == null || clean.texture == null) { Debug.LogError("[Char20v6] 顔のならしに失敗しました"); return false; }

            // 2) 設定を写す元：今いる char20（髪の付いたもの）
            HairAttach25 srcHair = null;
            foreach (var h in Object.FindObjectsByType<HairAttach25>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var n = h.gameObject.name;
                if (n == NewName) continue;
                if (n.StartsWith("char20_body_bald_3k") || n.StartsWith("old_char20_body_bald_3k")) { srcHair = h; break; }
                if (srcHair == null && n.Contains("char20")) srcHair = h;
            }
            if (srcHair == null) { Debug.LogWarning("[Char20v6] 設定を写す元の char20 が見つかりません"); return false; }
            var src = srcHair.gameObject;

            // 3) 置く（すでにあれば作り直す）
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.gameObject.name == NewName) Undo.DestroyObjectImmediate(a.gameObject);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, src.transform.parent);
            Undo.RegisterCreatedObjectUndo(go, "Setup char20 v6");
            go.name = NewName;
            go.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
            go.transform.localScale = src.transform.localScale;

            var oa = src.GetComponent<Animator>();
            var na = go.GetComponent<Animator>();
            if (na == null) na = go.AddComponent<Animator>();
            if (oa != null) na.runtimeAnimatorController = oa.runtimeAnimatorController;
            na.applyRootMotion = false;

            var srcSmr = src.GetComponentInChildren<SkinnedMeshRenderer>(true);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.sharedMesh = clean.mesh;   // ボーンとバインドポーズは同じなので差し替えるだけ
                var mats = new Material[smr.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = srcSmr.sharedMaterial;
                smr.sharedMaterials = mats;
            }

            CopyComp<TeamKitColors>(src, go);
            CopyComp<BodyTexture25>(src, go);
            CopyComp<HairAttach25>(src, go);
            CopyComp<FaceParts25>(src, go);

            var body = go.GetComponent<BodyTexture25>();
            if (body != null) { body.bodyTexture = clean.texture; body.Apply(); }
            var hair = go.GetComponent<HairAttach25>();
            if (hair != null)
            {
                var hm = AssetDatabase.LoadAssetAtPath<GameObject>(HairFbx);
                var ht = AssetDatabase.LoadAssetAtPath<Texture2D>(HairTex);
                if (hm != null) hair.hairModel = hm;
                if (ht != null) hair.hairTexture = ht;
                hair.Rebuild();
            }
            var face = go.GetComponent<FaceParts25>();
            if (face != null) face.Rebuild();
            var kit = go.GetComponent<TeamKitColors>();
            if (kit != null) kit.Apply();

            // 4) ほかの char20 を隠す（撮影ツールが新しい方を拾うように）
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                var g = a.gameObject;
                if (g == go || !g.name.StartsWith("char20")) continue;
                Undo.RecordObject(g, "Hide old char20");
                g.name = "old_" + g.name;
                g.SetActive(false);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Char20v6] 配置しました（頂点 {clean.movedVertices} 個をならし、三角形 {clean.paintedTriangles} 個を肌色に）");
            return true;
        }

        static void CopyComp<T>(GameObject from, GameObject to) where T : Component
        {
            var s = from.GetComponent<T>();
            if (s == null) return;
            var d = to.GetComponent<T>();
            ComponentUtility.CopyComponent(s);
            if (d != null) ComponentUtility.PasteComponentValues(d);
            else ComponentUtility.PasteComponentAsNew(to);
        }
    }
}
