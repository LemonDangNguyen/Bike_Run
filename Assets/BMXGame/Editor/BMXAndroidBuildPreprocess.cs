#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BMXGame.EditorTools
{
    /// <summary>
    /// Ensures Unity's in-memory PlayerSettings (and the generated AndroidManifest.xml)
    /// are ALWAYS locked to Portrait and safe IL2CPP stripping before every Android build
    /// — fixing both the horizontal "Made with Unity" splash screen and level1 serialization crash.
    /// </summary>
    [InitializeOnLoad]
    public class BMXAndroidBuildPreprocess : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;

        static BMXAndroidBuildPreprocess()
        {
            EditorApplication.delayCall += EnforceInMemoryPlayerSettings;
        }

        public static void EnforceInMemoryPlayerSettings()
        {
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                PlayerSettings.allowedAutorotateToPortrait = true;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = false;
                PlayerSettings.allowedAutorotateToLandscapeRight = false;
                PlayerSettings.stripEngineCode = false;
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
                AssetDatabase.SaveAssets();
                Debug.Log("[BMXAndroidBuildPreprocess] Synced in-memory PlayerSettings -> Portrait + stripEngineCode=false.");
            }
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android)
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                PlayerSettings.allowedAutorotateToPortrait = true;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = false;
                PlayerSettings.allowedAutorotateToLandscapeRight = false;
                PlayerSettings.stripEngineCode = false;
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
                Debug.Log("[BMXAndroidBuildPreprocess] Pre-Build Hook enforced android:screenOrientation='portrait' & safe stripping.");
            }
        }
    }
}
#endif
