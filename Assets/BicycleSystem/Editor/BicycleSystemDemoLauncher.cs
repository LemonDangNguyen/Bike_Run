#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BicycleSystem.EditorTools
{
    [InitializeOnLoad]
    public static class BicycleSystemDemoLauncher
    {
        private const string DemoScenePath = "Assets/BicycleSystem/Scenes/BicycleScene.unity";
        private const string SessionKey = "RayznGames_BicycleSystem_DemoLaunched_v1";

        static BicycleSystemDemoLauncher()
        {
            // Keep manual menu items available without overriding BikeRun_Game.unity on reload.
        }

        private static void TryOpenAndPlayOnce()
        {
            if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (SessionState.GetBool(SessionKey, false))
                return;

            if (!File.Exists(DemoScenePath))
                return;

            SessionState.SetBool(SessionKey, true);
            RegisterDemoSceneFirst();
            EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
            Debug.Log("[BicycleSystemDemoLauncher] Opened RayznGames/BicycleSystem -> BicycleScene.unity and starting Play Mode!");

            // Enter Play Mode on next editor tick so the user immediately sees the cloned open-source project running
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlaying && !EditorApplication.isCompiling)
                {
                    EditorApplication.isPlaying = true;
                }
            };
        }

        [MenuItem("OpenSource Bike/1. Open BicycleScene Demo", false, 1)]
        public static void OpenDemoScene()
        {
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;

            RegisterDemoSceneFirst();
            EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
            Debug.Log("[BicycleSystemDemoLauncher] Opened " + DemoScenePath);
        }

        [MenuItem("OpenSource Bike/2. Play BicycleScene in Editor", false, 2)]
        public static void PlayDemoScene()
        {
            OpenDemoScene();
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("OpenSource Bike/3. Build & Run BicycleScene on Android", false, 3)]
        public static void BuildAndRunAndroid()
        {
            RegisterDemoSceneFirst();
            string apkPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "BicycleSystem_Demo.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(apkPath));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { DemoScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.AutoRunPlayer
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BicycleSystemDemoLauncher] Android Build result: {report.summary.result} ({report.summary.totalSize / (1024f * 1024f):F1} MB) -> {apkPath}");
        }

        private static void RegisterDemoSceneFirst()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(DemoScenePath, true)
            };

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != DemoScenePath)
                    scenes.Add(existing);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
