using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoccerLife.EditorTools
{
    /// <summary>
    /// Assets/SoccerLife/Characters/Meshy/ に置いた Meshy の FBX を、読み込み時に自動で設定する。
    /// ・Rig を Humanoid（このモデルから Avatar を作成）
    /// ・身長を TargetHeight（m）にそろえる Scale Factor
    /// ・名前に Run / Walk / Idle を含むアニメーションはループ再生
    /// ・カメラやライトは読み込まない
    /// </summary>
    public class MeshyCharacterImporter : AssetPostprocessor
    {
        const string TargetFolder = "Assets/SoccerLife/Characters/Meshy/";
        // Meshy の書き出しは身長約1.9。ゲーム内の2.5頭身キャラの身長（m）に合わせる。
        const float SourceHeight = 1.9f;
        const float TargetHeight = 1.0f;

        static readonly string[] LoopKeywords = { "run", "walk", "idle", "jog" };

        bool IsTarget => assetPath.Replace('\\', '/').StartsWith(TargetFolder)
                         && assetPath.ToLowerInvariant().EndsWith(".fbx");

        // 設定を変えたら番号を上げる（取り込み済みのモデルも自動で再インポートされる）
        public override uint GetVersion() => 2;

        void OnPreprocessModel()
        {
            if (!IsTarget) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = TargetHeight / SourceHeight;
            importer.useFileScale = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            // 顔パーツの自動配置（FaceParts25）が頂点を読むので、読み取り可能にする
            importer.isReadable = true;
        }

        void OnPreprocessAnimation()
        {
            if (!IsTarget) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            if (clips == null) return;
            foreach (var clip in clips)
            {
                var name = clip.name.ToLowerInvariant();
                if (LoopKeywords.Any(name.Contains))
                {
                    clip.loopTime = true;
                    clip.loopPose = true;
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = true;
                    clip.keepOriginalOrientation = true;
                    clip.keepOriginalPositionY = true;
                }
            }
            importer.clipAnimations = clips;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!IsTarget) return;
            int tris = 0;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
            }
            int bones = root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                            .SelectMany(s => s.bones).Distinct().Count();
            Debug.Log($"[MeshyCharacterImporter] {assetPath}: triangles={tris}, skinned bones={bones}"
                      + (tris > 3000 ? "  ※ 予算 3,000 三角形を超えています" : ""));
        }
    }
}
