using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace VC5PvE.DualTrack.Editor
{
    public static class DualTrackReleaseConfig
    {
        private const string IconAssetPath = "Assets/VC5PvE/DualTrack/Art/AppIcon_VC5.png";

        [MenuItem("VC5PvE/Dual Track/Apply Release Branding (Icon & Settings)")]
        public static void ApplyReleaseBranding()
        {
            // Ensure icon texture is cleanly imported for PlayerSettings
            var importer = AssetImporter.GetAtPath(IconAssetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAssetPath);
            if (iconTex == null)
            {
                Debug.LogError("DualTrackReleaseConfig: Could not load icon at " + IconAssetPath);
                return;
            }

            PlayerSettings.companyName = "VC5PvE";
            PlayerSettings.productName = "ValkyriaChronicles5";
            PlayerSettings.bundleVersion = "1.0.0";

            // Default icon (used by Windows Standalone & fallback)
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { iconTex });

            // Windows Standalone settings
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            // Android settings: ValkyriaChronicles5, Landscape, IL2CPP ARM64, min24/target33
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.vc5pve.dualtrack");
            PlayerSettings.Android.bundleVersionCode = 10;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)33;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Assign legacy & round/adaptive Android icons
            int[] legacySizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android);
            if (legacySizes != null && legacySizes.Length > 0)
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, Enumerable.Repeat(iconTex, legacySizes.Length).ToArray());

            try
            {
                var adaptive = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Adaptive);
                if (adaptive != null)
                {
                    foreach (var slot in adaptive)
                    {
                        slot.SetTextures(iconTex, iconTex);
                    }
                    PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Adaptive, adaptive);
                }
                var round = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Round);
                if (round != null)
                {
                    foreach (var slot in round)
                        slot.SetTexture(iconTex);
                    PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Round, round);
                }
                var legacy = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Legacy);
                if (legacy != null)
                {
                    foreach (var slot in legacy)
                        slot.SetTexture(iconTex);
                    PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Legacy, legacy);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Adaptive icon slot warning (legacy icons already set): " + ex.Message);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("DualTrackReleaseConfig: Applied productName=ValkyriaChronicles5, icon=" + iconTex.name + " (" + iconTex.width + "x" + iconTex.height + "), Android ARM64 IL2CPP.");
        }
    }
}
