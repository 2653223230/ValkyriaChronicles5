using System;
using System.Linq;
using VC5PvE.SharedAP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VC5PvE.DualTrack.Editor
{
    public static class DualTrackSceneBuilder
    {
        public const string SourceCampaignScenePath = "Assets/VC5PvE/SharedAP/Scenes/SharedAP_MiniCampaign.unity";
        public const string FallbackSourceScenePath = "Assets/VC5PvE/Scenes/ForestRuins.unity";
        public const string DualTrackScenePath = "Assets/VC5PvE/DualTrack/Scenes/DualTrack_Campaign.unity";

        [MenuItem("VC5PvE/Dual Track/Open Stage 1-2 Campaign")]
        public static void OpenCampaign()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DualTrackScenePath) == null)
            {
                BuildDualTrackScene();
                return;
            }
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("请先退出 Play 模式再切换场景。");
            EditorSceneManager.OpenScene(DualTrackScenePath, OpenSceneMode.Single);
        }

        [MenuItem("VC5PvE/Dual Track/Rebuild DualTrack Scene")]
        public static void BuildDualTrackScene()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("请先退出 Play 模式再重建场景。");

            EnsureFolders();
            string srcPath = AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceCampaignScenePath) != null
                ? SourceCampaignScenePath
                : FallbackSourceScenePath;

            Scene src = EditorSceneManager.OpenScene(srcPath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(src, DualTrackScenePath, true))
                throw new InvalidOperationException("无法复制场景到: " + DualTrackScenePath);

            Scene scene = EditorSceneManager.OpenScene(DualTrackScenePath, OpenSceneMode.Single);
            Camera mainCam = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(c => c.CompareTag("MainCamera"));

            var sharedCtrl = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<SharedBattleController>(true))
                .FirstOrDefault();

            GameObject host;
            DualTrackController ctrl;
            if (sharedCtrl != null)
            {
                host = sharedCtrl.gameObject;
                host.name = "DualTrack Campaign Controller";
                ctrl = host.AddComponent<DualTrackController>();
                ctrl.ViewCamera = sharedCtrl.ViewCamera != null ? sharedCtrl.ViewCamera : mainCam;
                ctrl.UiFont = sharedCtrl.UiFont;
                ctrl.UnitSprites = sharedCtrl.UnitSprites;
                ctrl.ScenerySprites = sharedCtrl.ScenerySprites;
                ctrl.SoundClips = sharedCtrl.SoundClips;
                ctrl.TreePrefabs = sharedCtrl.TreePrefabs;
                ctrl.RockPrefabs = sharedCtrl.RockPrefabs;
                ctrl.ShrubPrefabs = sharedCtrl.ShrubPrefabs;
                ctrl.RuinPrefabs = sharedCtrl.RuinPrefabs;
                ctrl.GroundAtlas = sharedCtrl.GroundAtlas;
                ctrl.CampaignLandscapes = sharedCtrl.CampaignLandscapes;
                ctrl.AutoStartOnAwake = true;
                UnityEngine.Object.DestroyImmediate(sharedCtrl);
            }
            else
            {
                host = new GameObject("DualTrack Campaign Controller");
                ctrl = host.AddComponent<DualTrackController>();
                ctrl.ViewCamera = mainCam;
                ctrl.AutoStartOnAwake = true;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, DualTrackScenePath);
            EditorSceneManager.OpenScene(DualTrackScenePath, OpenSceneMode.Single);
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/VC5PvE/DualTrack"))
                AssetDatabase.CreateFolder("Assets/VC5PvE", "DualTrack");
            if (!AssetDatabase.IsValidFolder("Assets/VC5PvE/DualTrack/Scenes"))
                AssetDatabase.CreateFolder("Assets/VC5PvE/DualTrack", "Scenes");
        }
    }
}
