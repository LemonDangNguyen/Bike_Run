#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using BMXGame.AI;
using BMXGame.Bike;
using BMXGame.CameraSystem;
using BMXGame.Core;
using BMXGame.Data;
using BMXGame.Managers;
using BMXGame.Track;
using BMXGame.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BMXGame.EditorTools
{
    [InitializeOnLoad]
    public static class BMXSceneBuilderEditor
    {
        private const string DataFolder = "Assets/BMXGame/Data";
        private const string VolumeFolder = "Assets/BMXGame/Settings";

        private const string MainMenuScenePath = "Assets/Scenes/BMX_MainMenu.unity";
        private const string Track1ScenePath = "Assets/Scenes/BMX_Extreme_Track1.unity";
        private const string Track2ScenePath = "Assets/Scenes/BMX_Sunset_Track2.unity";
        private const string Track3ScenePath = "Assets/Scenes/BMX_Night_Track3.unity";

        private const string RealAssetsMarker = "Assets/BMXGame/Prefabs/Prefab_HeroBMX_Complete.prefab";
        private const string AutoBuildSessionKey = "BMX_Real3DHeroBike_1Touch_v8";
        private static GameObject _cachedHeroBikePrefab;

        static BMXSceneBuilderEditor()
        {
            // Manual menu execution only so custom scenes (e.g. cloned OpenSource BicycleScene) are never overwritten.
        }

        private static void TryAutoBuildRealAssetsScenesOnce()
        {
            if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (SessionState.GetBool(AutoBuildSessionKey, false))
                return;

            // Wait until glTFast has finished importing the downloaded .glb hero models!
            GameObject glbCheck = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BMXGame/ExternalAssets/HeroBike/RealBicycle_HD.glb");
            if (glbCheck == null)
            {
                Debug.Log("[BMXSceneBuilder v8] Waiting for glTFast package to finish importing RealBicycle_HD.glb...");
                return;
            }

            SessionState.SetBool(AutoBuildSessionKey, true);
            Debug.Log("[BMXSceneBuilder v8] Building Real 3D Hero Bike + Rider Prefab & 1-Touch Auto-Follow Portrait Scenes...");
            BuildAllScenesInternal(showDialog: false);
            Debug.Log("[BMXSceneBuilder v8] Complete! Real 3D Hero Bike + Rider & 1-Touch Gameplay ready.");
        }

        [MenuItem("BMX Game/1. Build ALL Portrait Pro Scenes (Home + 3 Tracks)", false, 1)]
        public static void BuildAllScenesMenu()
        {
            BuildAllScenesInternal(showDialog: true);
        }

        [MenuItem("BMX Game/2. Configure Android Settings (IL2CPP + ARM64 + Portrait 9:16)", false, 2)]
        public static void ConfigureAndroidBuildSettingsMenu()
        {
            ConfigureAndroidSettingsInternal(showDialog: true);
        }

        public static void BuildAllScenesInternal(bool showDialog)
        {
            EnsureFolder("Assets/BMXGame");
            EnsureFolder(DataFolder);
            EnsureFolder(VolumeFolder);
            EnsureFolder("Assets/Scenes");

            BikeStatsSO[] bikePresets = CreateBikePresets();
            CreateModularItemDataAssets();

            // 1. Load Real Downloaded Poly Haven CC0 HDRIs, PBR Textures & 3D FBX Prefabs
            var real = BMXExternalAssetsLoader.LoadAndPrepareAll();
            _cachedHeroBikePrefab = BMXHeroModelBuilder.BuildOrLoadHeroBikePrefab();

            // 2. Load Supporting Procedural Meshes (Spline Roads, Torus Tire, Distant LOD Pine Trees, Boost/Ramp overlays)
            var fallbackMats = BMXRealisticAssetGenerator.GenerateAllPBRMaterials();
            var meshes = BMXRealisticAssetGenerator.GenerateAllRealisticMeshes();

            // 3. Post-Processing Profiles (ACES Tonemapping + Bloom + Cinematic Color Grading)
            VolumeProfile volDay = CreatePostProcessProfile("Vol_BMX_Day", bloomInt: 0.28f, contrast: 10f, sat: 8f, postExp: 0.05f, vignette: 0.14f);
            VolumeProfile volSunset = CreatePostProcessProfile("Vol_BMX_Sunset", bloomInt: 0.45f, contrast: 14f, sat: 12f, postExp: 0.08f, vignette: 0.18f);
            VolumeProfile volNight = CreatePostProcessProfile("Vol_BMX_Night", bloomInt: 0.72f, contrast: 16f, sat: 14f, postExp: 0.12f, vignette: 0.22f);
            VolumeProfile volGarage = CreatePostProcessProfile("Vol_BMX_Garage", bloomInt: 0.35f, contrast: 12f, sat: 6f, postExp: 0.06f, vignette: 0.18f);

            // 4. Build All 3 Biome Race Scenes
            BuildTrack1Scene(bikePresets, real, fallbackMats, meshes, volDay);
            BuildTrack2Scene(bikePresets, real, fallbackMats, meshes, volSunset);
            BuildTrack3Scene(bikePresets, real, fallbackMats, meshes, volNight);

            // 5. Build Home + Level Select + 3D Showroom Scene (keep open)
            BuildMainMenuScene(bikePresets, real, fallbackMats, meshes, volGarage);

            RegisterAllScenesInBuildSettings();
            ConfigureAndroidSettingsInternal(showDialog: false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Photorealistic CC0 Poly Haven Upgrade Ready!",
                    "Rebuilt Home + 9-Level Selector + 3 Real Biome Tracks using:\n" +
                    "• Real 360° HDRI Skyboxes (Alps, Belfast Sunset, Night, Photo Studio)\n" +
                    "• Real Photogrammetry 1K PBR Maps (Asphalt, Planks, Metal, Rubber, Fabric, Alpine/Mesa Rock)\n" +
                    "• Real 3D FBX Models (Concrete Barriers, Steel Barrels, Boulders, Pine Trees, Ferns & Grass)",
                    "Awesome!");
            }
        }

        // =========================================================================
        // SCENE 0: HOME + LEVEL SELECTOR + 3D PHOTO-STUDIO GARAGE
        // =========================================================================
        private static void BuildMainMenuScene(
            BikeStatsSO[] bikePresets,
            BMXExternalAssetsLoader.RealAssetLibrary real,
            BMXRealisticAssetGenerator.PBRMaterialPack fallbackMats,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes,
            VolumeProfile volProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject keyLightObj = new GameObject("Key Directional Light");
            Light keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, 0.96f, 0.92f);
            keyLight.intensity = 1.65f;
            keyLight.shadows = LightShadows.Soft;
            keyLightObj.transform.rotation = Quaternion.Euler(34f, -42f, 0f);

            GameObject rimLightObj = new GameObject("Studio Rim Light");
            Light rimLight = rimLightObj.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.45f, 0.80f, 1.0f);
            rimLight.intensity = 0.75f;
            rimLightObj.transform.rotation = Quaternion.Euler(22f, 145f, 0f);

            RenderSettings.sun = keyLight;
            RenderSettings.skybox = real.skyStudio ?? fallbackMats.skyboxNight;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.11f, 0.15f, 0.22f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 85f;

            CreateGlobalVolume("Garage_PostProcess", volProfile);
            CreateReflectionProbe("Garage_ReflectionProbe", new Vector3(0f, 1.5f, 0f), new Vector3(18f, 10f, 18f));

            Transform stageRoot = new GameObject("Showroom_Environment").transform;

            // Real Asphalt Studio Floor + Centered Podium (Portrait 9:16 Centered!)
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Showroom_AsphaltFloor";
            floor.transform.SetParent(stageRoot, false);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(24f, 0.20f, 24f);
            floor.GetComponent<Renderer>().sharedMaterial = real.garageFloor ?? fallbackMats.asphaltNight;

            GameObject podium = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            podium.name = "Podium_Concrete";
            podium.transform.SetParent(stageRoot, false);
            podium.transform.position = new Vector3(0f, -0.09f, 0f);
            podium.transform.localScale = new Vector3(3.15f, 0.12f, 3.15f);
            podium.GetComponent<Renderer>().sharedMaterial = real.concretePillar ?? fallbackMats.garageStage;

            GameObject glowRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            glowRing.name = "Podium_NeonRing";
            glowRing.transform.SetParent(stageRoot, false);
            glowRing.transform.position = new Vector3(0f, -0.02f, 0f);
            glowRing.transform.localScale = new Vector3(3.35f, 0.03f, 3.35f);
            glowRing.GetComponent<Renderer>().sharedMaterial = fallbackMats.garageRing;

            // Place Real Poly Haven 3D Props symmetrically behind Showroom
            SpawnPrefab(real.barrierPrefab, "Showroom_Barrier_L", stageRoot, new Vector3(-3.8f, -0.15f, 4.8f), Quaternion.Euler(0f, 26f, 0f), Vector3.one * 1.15f);
            SpawnPrefab(real.barrierPrefab, "Showroom_Barrier_R", stageRoot, new Vector3(3.8f, -0.15f, 4.8f), Quaternion.Euler(0f, -26f, 0f), Vector3.one * 1.15f);
            SpawnPrefab(real.barrelPrefab, "Showroom_Barrel_1", stageRoot, new Vector3(-2.7f, -0.15f, 2.8f), Quaternion.Euler(0f, 35f, 0f), Vector3.one * 1.0f);
            SpawnPrefab(real.barrelPrefab, "Showroom_Barrel_2", stageRoot, new Vector3(2.8f, -0.15f, 3.0f), Quaternion.Euler(0f, 115f, 0f), Vector3.one * 1.0f);
            SpawnPrefab(real.boulderPrefab, "Showroom_Rock_1", stageRoot, new Vector3(-4.5f, -0.15f, 7.6f), Quaternion.Euler(0f, 40f, 0f), Vector3.one * 1.4f);
            SpawnPrefab(real.pineTreePrefab, "Showroom_Pine_1", stageRoot, new Vector3(-4.2f, -0.15f, 9.2f), Quaternion.Euler(0f, 15f, 0f), Vector3.one * 2.5f);
            SpawnPrefab(real.pineTreePrefab, "Showroom_Pine_2", stageRoot, new Vector3(4.2f, -0.15f, 9.2f), Quaternion.Euler(0f, 140f, 0f), Vector3.one * 2.7f);
            SpawnPrefab(real.fernPrefab, "Showroom_Fern_1", stageRoot, new Vector3(-2.1f, -0.15f, 4.2f), Quaternion.Euler(0f, 60f, 0f), Vector3.one * 1.5f);

            // Spinning 3D BMX Preview centered at (0, 0.03, 0) for Portrait 9:16
            GameObject turntable = new GameObject("Bike_Turntable");
            turntable.transform.position = new Vector3(0f, 0.03f, 0f);
            turntable.transform.rotation = Quaternion.Euler(0f, 132f, 0f);

            GameObject bikePreviewObj = new GameObject("Preview_BMX_Model");
            bikePreviewObj.transform.SetParent(turntable.transform, false);
            BMXProceduralModel previewModel = bikePreviewObj.AddComponent<BMXProceduralModel>();
            ApplyRealBikeMaps(previewModel, real, meshes);
            previewModel.BuildIfNeeded(bikePresets[0].frameColor, bikePresets[0].riderColor);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 240f;
            camObj.transform.position = new Vector3(0f, 1.35f, -4.65f);
            camObj.transform.LookAt(new Vector3(0f, 0.35f, 0f));
            camObj.AddComponent<AudioListener>();
            EnableURPCameraPostProcess(cam);

            GameObject menuObj = new GameObject("BMX_MainMenu_Canvas");
            BMXMainMenuUI menuUI = menuObj.AddComponent<BMXMainMenuUI>();
            menuUI.turntablePivot = turntable.transform;
            menuUI.previewBikeModel = previewModel;
            menuUI.showroomCamera = cam;
            menuUI.availableBikes = bikePresets;

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            Selection.activeGameObject = bikePreviewObj;
        }

        // =========================================================================
        // SCENE 1: TRACK 1 — SKYLINE CANYON (REAL ALPS HDRI + PHOTOGRAMMETRY)
        // =========================================================================
        private static void BuildTrack1Scene(
            BikeStatsSO[] bikePresets,
            BMXExternalAssetsLoader.RealAssetLibrary real,
            BMXRealisticAssetGenerator.PBRMaterialPack fallbackMats,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes,
            VolumeProfile volProfile)
        {
            Scene scene = CreateRealisticAtmosphereScene(
                skybox: real.skyAlpsDay ?? fallbackMats.skyboxDay,
                sunColor: new Color(1f, 0.96f, 0.90f),
                sunIntensity: 1.55f,
                sunRot: Quaternion.Euler(40f, -35f, 0f),
                fogColor: new Color(0.68f, 0.80f, 0.94f),
                volProfile: volProfile,
                out Camera mainCam);

            Transform envRoot = new GameObject("BMX_SkyTrack1_Environment").transform;
            Transform wpRoot = new GameObject("Track_Waypoints").transform;
            List<Transform> waypoints = new List<Transform>();

            BuildNaturalValleyEnvironment(envRoot, "Terrain_Track1", 560f, 760f, 11.4f,
                real.terrainAlpine ?? fallbackMats.terrainDay,
                real, fallbackMats.pineTrunk, fallbackMats.pineFoliageDay, fallbackMats.cloudMat,
                meshes, spawnClouds: true, trackLengthZ: 520f);

            Material road = real.asphaltDay ?? fallbackMats.asphaltDay;
            Material wood = real.woodBridge ?? fallbackMats.woodBridge;
            Material ramp = fallbackMats.rampDay;
            Material conc = real.concretePillar ?? fallbackMats.pillarConcrete;

            Vector3[] startPts = { new Vector3(0, 0, -10), new Vector3(0, 0, 28), new Vector3(0, 0, 74) };
            CreateSplineRoadSegment("T1_StartDeck", envRoot, startPts, 12f, 0.85f, 8, road, fallbackMats.railSteel, true, conc, true);
            PlaceTracksideProps(envRoot, real, new Vector3(0, 0, 12), Quaternion.identity, 5.4f);
            PlaceTracksideProps(envRoot, real, new Vector3(0, 0, 46), Quaternion.identity, 5.4f);

            Vector3[] ramp1Pts = { new Vector3(0, 0, 74), new Vector3(0, 0.9f, 86), new Vector3(0, 2.7f, 96), new Vector3(0, 5.2f, 105) };
            CreateSplineRoadSegment("T1_Ramp1", envRoot, ramp1Pts, 11.2f, 0.85f, 6, ramp, fallbackMats.railSteel, false, conc, true);
            CreateBoostPad("Boost_1", envRoot, new Vector3(0, 1.0f, 86), Quaternion.LookRotation((ramp1Pts[2] - ramp1Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 11.5f, 1.6f);

            AddWaypoint(wpRoot, waypoints, "WP_Start", new Vector3(0, 0.2f, 4));
            AddWaypoint(wpRoot, waypoints, "WP_Sprint1", new Vector3(0, 0.2f, 74));
            AddWaypoint(wpRoot, waypoints, "WP_Ramp1Lip", ramp1Pts[3]);
            AddWaypoint(wpRoot, waypoints, "WP_Air1_Apex", new Vector3(0, 9.2f, 118));

            Vector3[] land1Pts = { new Vector3(0, 3.6f, 123), new Vector3(0, 2.8f, 146), new Vector3(0, 2.0f, 168) };
            CreateSplineRoadSegment("T1_Land1", envRoot, land1Pts, 13.5f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);
            CreateCheckpointGate("Checkpoint_1", envRoot, new Vector3(0, 2.25f, 160), Quaternion.identity, 1, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_Land1", new Vector3(0, 3.1f, 136));
            AddWaypoint(wpRoot, waypoints, "WP_CP1", new Vector3(0, 2.1f, 162));

            Vector3[] curveIn = { new Vector3(0, 2.0f, 168), new Vector3(-7f, 2.0f, 192), new Vector3(-18f, 2.2f, 216) };
            CreateSplineRoadSegment("T1_CurveIn", envRoot, curveIn, 11.8f, 0.85f, 8, road, fallbackMats.railSteel, true, conc, true);

            Vector3[] woodBridge = { new Vector3(-18f, 2.2f, 216), new Vector3(-22f, 2.5f, 242), new Vector3(-13f, 2.5f, 268) };
            CreateSplineRoadSegment("T1_WoodBridge", envRoot, woodBridge, 10.2f, 0.85f, 8, wood, fallbackMats.railSteel, true, conc, true);

            Vector3[] curveOut = { new Vector3(-13f, 2.5f, 268), new Vector3(-5f, 2.3f, 281), new Vector3(0, 2.2f, 294) };
            CreateSplineRoadSegment("T1_CurveOut", envRoot, curveOut, 11.8f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);

            CreateCheckpointGate("Checkpoint_2", envRoot, woodBridge[1],
                Quaternion.LookRotation((woodBridge[2] - woodBridge[0]).normalized, Vector3.up), 2, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_Curve1", curveIn[1]);
            AddWaypoint(wpRoot, waypoints, "WP_Curve2", woodBridge[0]);
            AddWaypoint(wpRoot, waypoints, "WP_Curve3", woodBridge[1]);
            AddWaypoint(wpRoot, waypoints, "WP_Curve4", woodBridge[2]);
            AddWaypoint(wpRoot, waypoints, "WP_Curve5", curveOut[2]);

            Vector3[] ramp2Pts = { new Vector3(0, 2.2f, 294), new Vector3(0, 3.3f, 307), new Vector3(0, 5.4f, 319), new Vector3(0, 8.2f, 330) };
            CreateSplineRoadSegment("T1_Ramp2", envRoot, ramp2Pts, 11.2f, 0.85f, 6, ramp, fallbackMats.railSteel, false, conc, true);
            CreateBoostPad("Boost_2", envRoot, new Vector3(0, 3.35f, 307), Quaternion.LookRotation((ramp2Pts[2] - ramp2Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 12.8f, 1.9f);
            AddWaypoint(wpRoot, waypoints, "WP_Ramp2Lip", ramp2Pts[3]);
            AddWaypoint(wpRoot, waypoints, "WP_Air2_Apex", new Vector3(0, 13.0f, 344));

            Vector3[] land2Pts = { new Vector3(0, 6.0f, 350), new Vector3(0, 4.7f, 376), new Vector3(0, 3.5f, 402) };
            CreateSplineRoadSegment("T1_Land2", envRoot, land2Pts, 13.5f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);
            CreateCheckpointGate("Checkpoint_3", envRoot, new Vector3(0, 3.9f, 392), Quaternion.identity, 3, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_Land2", new Vector3(0, 5.3f, 364));
            AddWaypoint(wpRoot, waypoints, "WP_CP3", new Vector3(0, 3.7f, 395));

            Vector3[] hillPts = { new Vector3(0, 3.5f, 402), new Vector3(0, 5.8f, 422), new Vector3(0, 3.5f, 444) };
            CreateSplineRoadSegment("T1_FinalHill", envRoot, hillPts, 12.2f, 0.85f, 8, ramp, fallbackMats.railSteel, false, conc, true);
            CreateBoostPad("Boost_Final", envRoot, new Vector3(0, 4.6f, 411), Quaternion.LookRotation((hillPts[1] - hillPts[0]).normalized, Vector3.up), fallbackMats.boostPad, 9.5f, 1.0f);

            Vector3[] finPts = { new Vector3(0, 3.5f, 444), new Vector3(0, 3.5f, 480), new Vector3(0, 3.5f, 514) };
            CreateSplineRoadSegment("T1_FinishDeck", envRoot, finPts, 13.2f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);
            PlaceTracksideProps(envRoot, real, new Vector3(0, 3.5f, 466), Quaternion.identity, 5.8f);
            CreateFinishArch("FinishLine_Arch", envRoot, new Vector3(0, 3.5f, 475), fallbackMats.finishWhite, fallbackMats.finishBlack, fallbackMats.railSteel);

            AddWaypoint(wpRoot, waypoints, "WP_FinalCrest", hillPts[1]);
            AddWaypoint(wpRoot, waypoints, "WP_Finish", new Vector3(0, 3.6f, 478));
            AddWaypoint(wpRoot, waypoints, "WP_Stop", new Vector3(0, 3.6f, 502));

            SpawnTrackPickups(envRoot, new[]
            {
                (new Vector3(0, 1.0f, 34), PickupType.Coin),
                (new Vector3(0, 1.0f, 42), PickupType.Coin),
                (new Vector3(0, 1.0f, 50), PickupType.Coin),
                (new Vector3(0, 8.8f, 114), PickupType.NitroBottle),
                (new Vector3(-7f, 3.0f, 192), PickupType.Magnet),
                (new Vector3(-22f, 3.5f, 240), PickupType.Coin),
                (new Vector3(-18f, 3.5f, 254), PickupType.Coin),
                (new Vector3(-13f, 3.5f, 268), PickupType.Coin),
                (new Vector3(0, 12.6f, 341), PickupType.Shield),
                (new Vector3(0, 4.5f, 456), PickupType.Coin),
                (new Vector3(0, 4.5f, 464), PickupType.Coin)
            });

            PopulateRaceEntities(mainCam, bikePresets, real, meshes, waypoints,
                "TRACK 1: SKYLINE CANYON", "BMX_Sunset_Track2", 1.0f, 0f);

            EditorSceneManager.SaveScene(scene, Track1ScenePath);
        }

        // =========================================================================
        // SCENE 2: TRACK 2 — SUNSET RIDGE (REAL BELFAST SUNSET HDRI)
        // =========================================================================
        private static void BuildTrack2Scene(
            BikeStatsSO[] bikePresets,
            BMXExternalAssetsLoader.RealAssetLibrary real,
            BMXRealisticAssetGenerator.PBRMaterialPack fallbackMats,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes,
            VolumeProfile volProfile)
        {
            Scene scene = CreateRealisticAtmosphereScene(
                skybox: real.skySunset ?? fallbackMats.skyboxSunset,
                sunColor: new Color(1.0f, 0.65f, 0.36f),
                sunIntensity: 1.65f,
                sunRot: Quaternion.Euler(20f, -52f, 0f),
                fogColor: new Color(0.86f, 0.56f, 0.42f),
                volProfile: volProfile,
                out Camera mainCam);

            Transform envRoot = new GameObject("BMX_SunsetTrack2_Environment").transform;
            Transform wpRoot = new GameObject("Track_Waypoints").transform;
            List<Transform> waypoints = new List<Transform>();

            BuildNaturalValleyEnvironment(envRoot, "Terrain_Track2", 560f, 800f, 42.7f,
                real.terrainSunset ?? fallbackMats.terrainSunset,
                real, fallbackMats.pineTrunk, fallbackMats.pineFoliageSunset, fallbackMats.cloudMat,
                meshes, spawnClouds: true, trackLengthZ: 560f);

            Material road = real.asphaltSunset ?? fallbackMats.asphaltSunset;
            Material wood = real.woodBridge ?? fallbackMats.woodBridge;
            Material ramp = fallbackMats.rampSunset;
            Material conc = real.concretePillar ?? fallbackMats.pillarConcrete;

            Vector3[] startPts = { new Vector3(0, 0, -10), new Vector3(0, 0, 24), new Vector3(0, 0, 52) };
            CreateSplineRoadSegment("T2_Start", envRoot, startPts, 12f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);
            PlaceTracksideProps(envRoot, real, new Vector3(0, 0, 14), Quaternion.identity, 5.4f);

            Vector3[] r1Pts = { new Vector3(0, 0, 52), new Vector3(0, 1.8f, 68), new Vector3(0, 4.6f, 80) };
            CreateSplineRoadSegment("T2_Ramp1", envRoot, r1Pts, 11.2f, 0.85f, 6, ramp, fallbackMats.railSteel, false, conc, true);
            CreateBoostPad("T2_Boost1", envRoot, new Vector3(0, 1.3f, 64), Quaternion.LookRotation((r1Pts[2] - r1Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 12f, 1.6f);

            AddWaypoint(wpRoot, waypoints, "WP_Start", new Vector3(0, 0.2f, 4));
            AddWaypoint(wpRoot, waypoints, "WP_Ramp1Lip", r1Pts[2]);
            AddWaypoint(wpRoot, waypoints, "WP_Air1_Apex", new Vector3(0, 8.6f, 92));

            Vector3[] l1Pts = { new Vector3(0, 3.0f, 98), new Vector3(0, 2.6f, 118), new Vector3(0, 2.2f, 136) };
            CreateSplineRoadSegment("T2_Land1", envRoot, l1Pts, 13.5f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);
            CreateCheckpointGate("T2_CP1", envRoot, new Vector3(0, 2.4f, 128), Quaternion.identity, 1, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_Land1", new Vector3(0, 2.8f, 112));

            Vector3[] rCurveA = { new Vector3(0, 2.2f, 136), new Vector3(10f, 2.4f, 162), new Vector3(24f, 3.0f, 188) };
            CreateSplineRoadSegment("T2_CurveA", envRoot, rCurveA, 11.8f, 0.85f, 8, road, fallbackMats.railSteel, true, conc, true);

            Vector3[] rWood = { new Vector3(24f, 3.0f, 188), new Vector3(28f, 3.4f, 218), new Vector3(16f, 3.2f, 246) };
            CreateSplineRoadSegment("T2_WoodBridge", envRoot, rWood, 10.2f, 0.85f, 8, wood, fallbackMats.railSteel, true, conc, true);

            Vector3[] rCurveB = { new Vector3(16f, 3.2f, 246), new Vector3(8f, 3.1f, 260), new Vector3(0, 3.0f, 272) };
            CreateSplineRoadSegment("T2_CurveB", envRoot, rCurveB, 11.8f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);

            CreateCheckpointGate("T2_CP2", envRoot, rWood[1], Quaternion.LookRotation((rWood[2] - rWood[0]).normalized, Vector3.up), 2, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_RC1", rCurveA[1]);
            AddWaypoint(wpRoot, waypoints, "WP_RC2", rWood[0]);
            AddWaypoint(wpRoot, waypoints, "WP_RC3", rWood[1]);
            AddWaypoint(wpRoot, waypoints, "WP_RC4", rWood[2]);
            AddWaypoint(wpRoot, waypoints, "WP_RC5", rCurveB[2]);

            Vector3[] r2Pts = { new Vector3(0, 3.0f, 272), new Vector3(0, 5.0f, 286), new Vector3(0, 7.6f, 298) };
            CreateSplineRoadSegment("T2_Ramp2", envRoot, r2Pts, 11.2f, 0.85f, 6, ramp, fallbackMats.railSteel, false, conc, true);
            CreateBoostPad("T2_Boost2", envRoot, new Vector3(0, 4.9f, 283), Quaternion.LookRotation((r2Pts[2] - r2Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 12.8f, 1.8f);
            AddWaypoint(wpRoot, waypoints, "WP_Ramp2Lip", r2Pts[2]);
            AddWaypoint(wpRoot, waypoints, "WP_Air2_Apex", new Vector3(0, 12.2f, 312));

            Vector3[] islPts = { new Vector3(0, 5.6f, 318), new Vector3(0, 5.5f, 344), new Vector3(0, 5.4f, 368) };
            CreateSplineRoadSegment("T2_SkyIsland", envRoot, islPts, 13.5f, 0.85f, 6, road, fallbackMats.railSteel, true, conc, true);
            CreateCheckpointGate("T2_CP3", envRoot, new Vector3(0, 5.5f, 355), Quaternion.identity, 3, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_Island", new Vector3(0, 5.5f, 336));

            Vector3[] r3Pts = { new Vector3(0, 5.4f, 368), new Vector3(0, 7.6f, 383), new Vector3(0, 10.2f, 396) };
            CreateSplineRoadSegment("T2_Ramp3", envRoot, r3Pts, 11.2f, 0.85f, 6, ramp, fallbackMats.railSteel, false, conc, true);
            CreateBoostPad("T2_Boost3", envRoot, new Vector3(0, 7.4f, 380), Quaternion.LookRotation((r3Pts[2] - r3Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 13.2f, 2.0f);
            AddWaypoint(wpRoot, waypoints, "WP_Ramp3Lip", r3Pts[2]);
            AddWaypoint(wpRoot, waypoints, "WP_Air3_Apex", new Vector3(0, 15.2f, 412));

            Vector3[] finPts = { new Vector3(0, 7.2f, 420), new Vector3(0, 5.2f, 468), new Vector3(0, 5.2f, 515), new Vector3(0, 5.2f, 550) };
            CreateSplineRoadSegment("T2_FinishDeck", envRoot, finPts, 13.8f, 0.85f, 8, road, fallbackMats.railSteel, true, conc, true);
            PlaceTracksideProps(envRoot, real, new Vector3(0, 5.2f, 496), Quaternion.identity, 5.9f);
            CreateFinishArch("FinishLine_Arch", envRoot, new Vector3(0, 5.2f, 508), fallbackMats.finishWhite, fallbackMats.finishBlack, fallbackMats.railSteel);

            AddWaypoint(wpRoot, waypoints, "WP_FinalLand", new Vector3(0, 6.2f, 440));
            AddWaypoint(wpRoot, waypoints, "WP_Finish", new Vector3(0, 5.3f, 512));
            AddWaypoint(wpRoot, waypoints, "WP_Stop", new Vector3(0, 5.3f, 536));

            SpawnTrackPickups(envRoot, new[]
            {
                (new Vector3(0, 1.0f, 30), PickupType.Coin),
                (new Vector3(0, 1.0f, 38), PickupType.Coin),
                (new Vector3(10f, 3.4f, 162), PickupType.Magnet),
                (new Vector3(28f, 4.4f, 210), PickupType.Coin),
                (new Vector3(28f, 4.4f, 224), PickupType.Coin),
                (new Vector3(0, 11.8f, 310), PickupType.NitroBottle),
                (new Vector3(0, 6.5f, 344), PickupType.Shield),
                (new Vector3(0, 6.4f, 480), PickupType.Coin),
                (new Vector3(0, 6.4f, 492), PickupType.Coin)
            });

            PopulateRaceEntities(mainCam, bikePresets, real, meshes, waypoints,
                "TRACK 2: SUNSET RIDGE", "BMX_Night_Track3", 1.35f, 1.8f);

            EditorSceneManager.SaveScene(scene, Track2ScenePath);
        }

        // =========================================================================
        // SCENE 3: TRACK 3 — NEON PEAK (REAL NIGHT HDRI + NEON RAILS)
        // =========================================================================
        private static void BuildTrack3Scene(
            BikeStatsSO[] bikePresets,
            BMXExternalAssetsLoader.RealAssetLibrary real,
            BMXRealisticAssetGenerator.PBRMaterialPack fallbackMats,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes,
            VolumeProfile volProfile)
        {
            Scene scene = CreateRealisticAtmosphereScene(
                skybox: real.skyNight ?? fallbackMats.skyboxNight,
                sunColor: new Color(0.58f, 0.74f, 1.0f),
                sunIntensity: 1.35f,
                sunRot: Quaternion.Euler(44f, 35f, 0f),
                fogColor: new Color(0.06f, 0.09f, 0.18f),
                volProfile: volProfile,
                out Camera mainCam);

            Transform envRoot = new GameObject("BMX_NeonTrack3_Environment").transform;
            Transform wpRoot = new GameObject("Track_Waypoints").transform;
            List<Transform> waypoints = new List<Transform>();

            BuildNaturalValleyEnvironment(envRoot, "Terrain_Track3", 580f, 860f, 88.2f,
                real.terrainNight ?? fallbackMats.terrainNight,
                real, fallbackMats.pineTrunk, fallbackMats.pineFoliageNight, fallbackMats.cloudMat,
                meshes, spawnClouds: false, trackLengthZ: 620f);

            Material road = real.asphaltNight ?? fallbackMats.asphaltNight;
            Material ramp = fallbackMats.rampNeon;
            Material conc = real.concretePillar ?? fallbackMats.pillarConcrete;

            Vector3[] startPts = { new Vector3(0, 0, -10), new Vector3(0, 0, 26), new Vector3(0, 0, 58) };
            CreateSplineRoadSegment("T3_Start", envRoot, startPts, 12f, 0.85f, 6, road, fallbackMats.railNeon, true, conc, true);
            PlaceTracksideProps(envRoot, real, new Vector3(0, 0, 14), Quaternion.identity, 5.4f);

            Vector3[] r1Pts = { new Vector3(0, 0, 58), new Vector3(0, 2.8f, 74), new Vector3(0, 6.2f, 88) };
            CreateSplineRoadSegment("T3_Ramp1", envRoot, r1Pts, 11.4f, 0.85f, 6, ramp, fallbackMats.railNeon, false, conc, true);
            CreateBoostPad("T3_Boost1", envRoot, new Vector3(0, 2.2f, 69), Quaternion.LookRotation((r1Pts[2] - r1Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 13.8f, 2.1f);

            AddWaypoint(wpRoot, waypoints, "WP_Start", new Vector3(0, 0.2f, 4));
            AddWaypoint(wpRoot, waypoints, "WP_Ramp1Lip", r1Pts[2]);
            AddWaypoint(wpRoot, waypoints, "WP_Air1_Apex", new Vector3(0, 11.4f, 104));

            Vector3[] l1Pts = { new Vector3(0, 4.0f, 112), new Vector3(0, 3.5f, 134), new Vector3(0, 3.0f, 154) };
            CreateSplineRoadSegment("T3_Land1", envRoot, l1Pts, 14f, 0.85f, 6, road, fallbackMats.railNeon, true, conc, true);
            CreateCheckpointGate("T3_CP1", envRoot, new Vector3(0, 3.2f, 146), Quaternion.identity, 1, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_Land1", new Vector3(0, 3.6f, 128));

            Vector3[] chicanePts =
            {
                new Vector3(0, 3.0f, 154), new Vector3(-14f, 3.2f, 180), new Vector3(-22f, 3.5f, 208),
                new Vector3(-6f, 3.5f, 236), new Vector3(16f, 3.8f, 262), new Vector3(20f, 4.0f, 290),
                new Vector3(0, 4.0f, 318)
            };
            CreateSplineRoadSegment("T3_Chicane", envRoot, chicanePts, 11.6f, 0.85f, 8, road, fallbackMats.railNeon, true, conc, true);
            CreateCheckpointGate("T3_CP2", envRoot, chicanePts[3], Quaternion.LookRotation((chicanePts[4] - chicanePts[2]).normalized, Vector3.up), 2, fallbackMats.checkpointIdle, conc);
            for (int i = 1; i < chicanePts.Length; i++) AddWaypoint(wpRoot, waypoints, $"WP_Chicane_{i}", chicanePts[i]);

            Vector3[] r2Pts = { new Vector3(0, 4.0f, 318), new Vector3(0, 7.2f, 335), new Vector3(0, 11.0f, 350) };
            CreateSplineRoadSegment("T3_Ramp2", envRoot, r2Pts, 11.5f, 0.85f, 6, ramp, fallbackMats.railNeon, false, conc, true);
            CreateBoostPad("T3_Boost2", envRoot, new Vector3(0, 7.0f, 332), Quaternion.LookRotation((r2Pts[2] - r2Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 14.5f, 2.2f);
            AddWaypoint(wpRoot, waypoints, "WP_Ramp2Lip", r2Pts[2]);
            AddWaypoint(wpRoot, waypoints, "WP_Air2_Apex", new Vector3(0, 16.8f, 368));

            Vector3[] highPts = { new Vector3(0, 8.2f, 376), new Vector3(0, 7.7f, 404), new Vector3(0, 7.2f, 428) };
            CreateSplineRoadSegment("T3_HighDeck", envRoot, highPts, 14f, 0.85f, 6, road, fallbackMats.railNeon, true, conc, true);
            CreateCheckpointGate("T3_CP3", envRoot, new Vector3(0, 7.4f, 418), Quaternion.identity, 3, fallbackMats.checkpointIdle, conc);
            AddWaypoint(wpRoot, waypoints, "WP_HighLand", new Vector3(0, 7.8f, 396));

            Vector3[] r3Pts = { new Vector3(0, 7.2f, 428), new Vector3(0, 9.8f, 444), new Vector3(0, 12.6f, 458) };
            CreateSplineRoadSegment("T3_Ramp3", envRoot, r3Pts, 11.5f, 0.85f, 6, ramp, fallbackMats.railNeon, false, conc, true);
            CreateBoostPad("T3_Boost3", envRoot, new Vector3(0, 9.6f, 442), Quaternion.LookRotation((r3Pts[2] - r3Pts[0]).normalized, Vector3.up), fallbackMats.boostPad, 14.2f, 2.0f);
            AddWaypoint(wpRoot, waypoints, "WP_Ramp3Lip", r3Pts[2]);
            AddWaypoint(wpRoot, waypoints, "WP_Air3_Apex", new Vector3(0, 18.0f, 476));

            Vector3[] finPts = { new Vector3(0, 8.0f, 484), new Vector3(0, 6.0f, 534), new Vector3(0, 6.0f, 578), new Vector3(0, 6.0f, 614) };
            CreateSplineRoadSegment("T3_FinishDeck", envRoot, finPts, 14.2f, 0.85f, 8, road, fallbackMats.railNeon, true, conc, true);
            PlaceTracksideProps(envRoot, real, new Vector3(0, 6.0f, 560), Quaternion.identity, 6.0f);
            CreateFinishArch("FinishLine_Arch", envRoot, new Vector3(0, 6.0f, 572), fallbackMats.finishWhite, fallbackMats.finishBlack, fallbackMats.railNeon);

            AddWaypoint(wpRoot, waypoints, "WP_FinalLand", new Vector3(0, 7.0f, 506));
            AddWaypoint(wpRoot, waypoints, "WP_Finish", new Vector3(0, 6.1f, 576));
            AddWaypoint(wpRoot, waypoints, "WP_Stop", new Vector3(0, 6.1f, 600));

            SpawnTrackPickups(envRoot, new[]
            {
                (new Vector3(0, 1.0f, 32), PickupType.Coin),
                (new Vector3(0, 1.0f, 40), PickupType.Coin),
                (new Vector3(-14f, 4.2f, 180), PickupType.Magnet),
                (new Vector3(-22f, 4.5f, 208), PickupType.Coin),
                (new Vector3(16f, 4.8f, 262), PickupType.Shield),
                (new Vector3(0, 16.4f, 366), PickupType.NitroBottle),
                (new Vector3(0, 7.2f, 540), PickupType.Coin),
                (new Vector3(0, 7.2f, 552), PickupType.Coin)
            });

            PopulateRaceEntities(mainCam, bikePresets, real, meshes, waypoints,
                "TRACK 3: NEON PEAK", "", 1.75f, 3.2f);

            EditorSceneManager.SaveScene(scene, Track3ScenePath);
        }

        // =========================================================================
        // REAL PHOTOGRAMMETRY PROPS & SCENE HELPERS
        // =========================================================================
        private static void PlaceTracksideProps(Transform parent, BMXExternalAssetsLoader.RealAssetLibrary real,
            Vector3 center, Quaternion rot, float sideOffset)
        {
            SpawnPrefab(real.barrierPrefab, "RoadBarrier_L", parent, center + rot * new Vector3(-sideOffset, 0f, 0f), rot * Quaternion.Euler(0, 90, 0), Vector3.one * 1.15f);
            SpawnPrefab(real.barrierPrefab, "RoadBarrier_R", parent, center + rot * new Vector3(sideOffset, 0f, 0f), rot * Quaternion.Euler(0, -90, 0), Vector3.one * 1.15f);
            SpawnPrefab(real.barrelPrefab, "TrackBarrel_L", parent, center + rot * new Vector3(-sideOffset + 0.55f, 0f, 3.2f), rot, Vector3.one * 1.0f);
            SpawnPrefab(real.barrelPrefab, "TrackBarrel_R", parent, center + rot * new Vector3(sideOffset - 0.55f, 0f, -3.2f), rot, Vector3.one * 1.0f);
        }

        private static void SpawnPrefab(GameObject prefab, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (go == null) go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            // CRITICAL: Keep isStatic = false on repeated high-poly FBX prefabs!
            // Setting isStatic = true triggers Static Batching, duplicating 17MB pine meshes 84x into a 1.1GB Combined Mesh
            // that overflows Android data.unity3d (level1 corrupted [Position out of bounds]). Use GPU Instancing instead!
            SetStaticRecursive(go.transform, false);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        private static void SetStaticRecursive(Transform t, bool isStatic)
        {
            t.gameObject.isStatic = isStatic;
            for (int i = 0; i < t.childCount; i++) SetStaticRecursive(t.GetChild(i), isStatic);
        }

        private static void ApplyRealBikeMaps(BMXProceduralModel model, BMXExternalAssetsLoader.RealAssetLibrary real,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes)
        {
            model.heroBikePrefab = _cachedHeroBikePrefab;
            model.torusTireMesh = meshes.torusTire;
            model.metalAlbedoMap = real.bikeMetalAlb;
            model.metalNormalMap = real.bikeMetalNrm;
            model.tireAlbedoMap = real.bikeTireAlb;
            model.tireNormalMap = real.bikeTireNrm;
            model.fabricAlbedoMap = real.riderFabricAlb;
            model.fabricNormalMap = real.riderFabricNrm;
        }

        private static Scene CreateRealisticAtmosphereScene(
            Material skybox, Color sunColor, float sunIntensity, Quaternion sunRot,
            Color fogColor, VolumeProfile volProfile, out Camera cam)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject sunObj = new GameObject("Directional Light (Sun)");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = sunRot;

            RenderSettings.sun = sun;
            RenderSettings.skybox = skybox;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = 150f;
            RenderSettings.fogEndDistance = 500f;

            CreateGlobalVolume("Global_PostProcess_Volume", volProfile);
            CreateReflectionProbe("Track_ReflectionProbe", new Vector3(0f, 18f, 240f), new Vector3(240f, 120f, 650f));

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 760f;
            camObj.AddComponent<AudioListener>();
            EnableURPCameraPostProcess(cam);

            return scene;
        }

        private static void EnableURPCameraPostProcess(Camera cam)
        {
            UniversalAdditionalCameraData urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null) urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        private static void CreateGlobalVolume(string name, VolumeProfile profile)
        {
            GameObject go = new GameObject(name);
            Volume vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        private static void CreateReflectionProbe(string name, Vector3 pos, Vector3 boxSize)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            ReflectionProbe probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.size = boxSize;
            probe.intensity = 1.0f;
        }

        private static VolumeProfile CreatePostProcessProfile(string assetName, float bloomInt, float contrast, float sat, float postExp, float vignette)
        {
            string path = $"{VolumeFolder}/{assetName}.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) AssetDatabase.DeleteAsset(path);

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            Tonemapping tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(bloomInt);
            bloom.scatter.Override(0.65f);

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(postExp);
            ca.contrast.Override(contrast);
            ca.saturation.Override(sat);

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.Override(vignette);
            vig.smoothness.Override(0.35f);

            AssetDatabase.AddObjectToAsset(tm, profile);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            AssetDatabase.AddObjectToAsset(ca, profile);
            AssetDatabase.AddObjectToAsset(vig, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void CreateSplineRoadSegment(
            string name, Transform parent, Vector3[] controlPts, float width, float thickness, int subdivs,
            Material surfaceMat, Material railMat, bool addGuardRails, Material pillarMat, bool addPillars)
        {
            Mesh roadMesh = BMXRealisticAssetGenerator.BuildSplineRoadMesh(name + "_Mesh", controlPts, width, thickness, subdivs);
            GameObject roadObj = new GameObject(name);
            roadObj.transform.SetParent(parent, false);
            roadObj.isStatic = true;

            roadObj.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            roadObj.AddComponent<MeshRenderer>().sharedMaterial = surfaceMat;
            roadObj.AddComponent<MeshCollider>().sharedMesh = roadMesh;

            List<Vector3> spine = BMXRealisticAssetGenerator.SampleCatmullRom(controlPts, subdivs);
            if (addGuardRails && spine.Count >= 2)
            {
                Transform railsRoot = new GameObject(name + "_Rails").transform;
                railsRoot.SetParent(roadObj.transform, false);
                float halfW = width * 0.5f + 0.16f;

                for (int i = 0; i < spine.Count - 1; i++)
                {
                    Vector3 a = spine[i]; Vector3 b = spine[i + 1];
                    Vector3 delta = b - a; float len = delta.magnitude;
                    if (len < 0.05f) continue;

                    Vector3 dir = delta / len;
                    Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                    Vector3 up = Vector3.Cross(dir, right).normalized;
                    Quaternion rot = Quaternion.LookRotation(dir, up);

                    for (int side = -1; side <= 1; side += 2)
                    {
                        GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        rail.name = side < 0 ? "GuardL" : "GuardR";
                        rail.transform.SetParent(railsRoot, false);
                        rail.transform.SetPositionAndRotation((a + b) * 0.5f + right * (side * halfW) + up * 0.42f, rot);
                        rail.transform.localScale = new Vector3(0.24f, 0.36f, len + 0.12f);
                        rail.GetComponent<Renderer>().sharedMaterial = railMat;
                        rail.isStatic = true;
                    }
                }
            }

            if (addPillars && spine.Count >= 2)
            {
                int step = Mathf.Max(2, spine.Count / 3);
                for (int i = 1; i < spine.Count; i += step)
                {
                    GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pillar.name = $"{name}_Pillar_{i}";
                    pillar.transform.SetParent(roadObj.transform, false);
                    pillar.transform.position = spine[i] - Vector3.up * 26f;
                    pillar.transform.localScale = new Vector3(2.2f, 25.5f, 2.2f);
                    pillar.GetComponent<Renderer>().sharedMaterial = pillarMat;
                    pillar.isStatic = true;
                }
            }
        }

        private static void BuildNaturalValleyEnvironment(
            Transform envRoot, string terrainName, float widthX, float lengthZ, float seed,
            Material terrainMat, BMXExternalAssetsLoader.RealAssetLibrary real,
            Material trunkMat, Material foliageMat, Material cloudMat,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes, bool spawnClouds, float trackLengthZ)
        {
            Transform natureRoot = new GameObject("RealPhotogrammetry_Nature").transform;
            natureRoot.SetParent(envRoot, false);

            Mesh terrainMesh = BMXRealisticAssetGenerator.BuildValleyTerrainMesh(terrainName, widthX, lengthZ, 72, 96, seed);
            GameObject terrainObj = new GameObject(terrainName);
            terrainObj.transform.SetParent(natureRoot, false);
            terrainObj.isStatic = true;
            terrainObj.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
            terrainObj.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;

            System.Random rng = new System.Random((int)(seed * 100f));

            // 1. Real Photogrammetry Hero Pine Trees near track (GPU Instanced, isStatic=false so APK stays light & never crashes!)
            for (int i = 0; i < 10; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (26f + (float)rng.NextDouble() * 34f);
                float z = -10f + i * (trackLengthZ / 10f);
                float y = EstimateValleyY(x, z, seed) - 0.6f;
                float s = 4.2f + (float)rng.NextDouble() * 3.0f;
                SpawnPrefab(real.pineTreePrefab, $"RealPine_{i}", natureRoot, new Vector3(x, y, z),
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * s);
            }

            // 2. Distant Lightweight LOD Wind Pine Trees on high mountain ridges (GPU Instanced)
            for (int i = 0; i < 44; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (58f + (float)rng.NextDouble() * 105f);
                float z = -20f + (float)rng.NextDouble() * (trackLengthZ + 70f);
                float y = EstimateValleyY(x, z, seed) - 0.6f;
                float s = 2.0f + (float)rng.NextDouble() * 2.2f;
                SpawnLODPineTree($"DistantLODPine_{i}", natureRoot, new Vector3(x, y, z), s, meshes, trunkMat, foliageMat);
            }

            // 3. Real Photogrammetry Boulders & Moon Rocks (GPU Instanced, isStatic=false)
            for (int i = 0; i < 20; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (24f + (float)rng.NextDouble() * 88f);
                float z = -10f + (float)rng.NextDouble() * (trackLengthZ + 40f);
                float y = EstimateValleyY(x, z, seed) - 0.3f;
                bool useHeroBoulder = i < 6;
                GameObject rockPrefab = useHeroBoulder ? real.boulderPrefab : real.moonRockPrefab;
                float s = useHeroBoulder ? (3.5f + (float)rng.NextDouble() * 4.5f) : (7.5f + (float)rng.NextDouble() * 8.5f);
                SpawnPrefab(rockPrefab, $"RealBoulder_{i}", natureRoot, new Vector3(x, y, z),
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * s);
            }

            // 4. Real Ferns & Grass clumps on closer valley slopes
            for (int i = 0; i < 22; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (22f + (float)rng.NextDouble() * 32f);
                float z = (float)rng.NextDouble() * trackLengthZ;
                float y = EstimateValleyY(x, z, seed);
                GameObject plant = (i % 2 == 0) ? real.fernPrefab : real.grassPrefab;
                SpawnPrefab(plant, $"RealFoliage_{i}", natureRoot, new Vector3(x, y, z),
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (4.0f + (float)rng.NextDouble() * 3.0f));
            }
        }

        private static float EstimateValleyY(float worldX, float worldZ, float seed)
        {
            float distFromCenter = Mathf.Abs(worldX);
            float ridgeMask = Mathf.SmoothStep(28f, 185f, distFromCenter);
            float n1 = Mathf.PerlinNoise((worldX + seed) * 0.008f, (worldZ + seed) * 0.008f);
            float n2 = Mathf.PerlinNoise((worldX - seed) * 0.022f, (worldZ + seed) * 0.022f) * 0.45f;
            float n3 = Mathf.PerlinNoise((worldX + seed) * 0.055f, (worldZ - seed) * 0.055f) * 0.16f;
            float ridgeNoise = Mathf.Pow(Mathf.Clamp01(n1 + n2 * 0.6f), 1.45f);
            return -36f + n1 * 9f + n3 * 5f + ridgeMask * (110f * ridgeNoise + 18f * n2);
        }

        private static void SpawnLODPineTree(string name, Transform parent, Vector3 pos, float scale,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes, Material trunkMat, Material foliageMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * scale;
            // Keep isStatic = false so GPU Instancing + Wind Vertex Shader work cleanly without Static Batching bloat!
            root.isStatic = false;

            GameObject trunk = new GameObject("Trunk");
            trunk.transform.SetParent(root.transform, false);
            trunk.AddComponent<MeshFilter>().sharedMesh = meshes.pineTrunkLOD0;
            MeshRenderer trunkMr = trunk.AddComponent<MeshRenderer>();
            trunkMr.sharedMaterial = trunkMat;

            MeshRenderer r0 = CreateMeshChild("Foliage_LOD0", root.transform, meshes.pineFoliageLOD0, foliageMat);
            MeshRenderer r1 = CreateMeshChild("Foliage_LOD1", root.transform, meshes.pineFoliageLOD1, foliageMat);
            MeshRenderer r2 = CreateMeshChild("Foliage_LOD2", root.transform, meshes.pineFoliageLOD2, foliageMat);

            LODGroup lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.28f, new Renderer[] { trunkMr, r0 }),
                new LOD(0.10f, new Renderer[] { trunkMr, r1 }),
                new LOD(0.02f, new Renderer[] { r2 })
            });
            lodGroup.RecalculateBounds();
        }

        private static MeshRenderer CreateMeshChild(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return mr;
        }

        private static void SpawnTrackPickups(Transform parent, (Vector3 pos, PickupType type)[] items)
        {
            Transform root = new GameObject("Track_Pickups").transform;
            root.SetParent(parent, false);

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material coinMat = MakePickupMat("Mat_Pickup_Coin", sh, new Color(1.0f, 0.82f, 0.12f), new Color(1.0f, 0.72f, 0.08f) * 1.4f);
            Material nitroMat = MakePickupMat("Mat_Pickup_Nitro", sh, new Color(0.10f, 0.92f, 1.0f), new Color(0.10f, 0.92f, 1.0f) * 2.0f);
            Material magnetMat = MakePickupMat("Mat_Pickup_Magnet", sh, new Color(0.95f, 0.20f, 0.30f), new Color(0.95f, 0.20f, 0.30f) * 1.8f);
            Material shieldMat = MakePickupMat("Mat_Pickup_Shield", sh, new Color(0.20f, 0.95f, 0.45f), new Color(0.20f, 0.95f, 0.45f) * 1.8f);

            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                PrimitiveType prim = it.type == PickupType.Coin ? PrimitiveType.Cylinder
                    : (it.type == PickupType.NitroBottle ? PrimitiveType.Capsule : PrimitiveType.Sphere);

                GameObject go = GameObject.CreatePrimitive(prim);
                go.name = $"Pickup_{it.type}_{i}";
                go.transform.SetParent(root, false);
                go.transform.position = it.pos;

                if (it.type == PickupType.Coin)
                {
                    go.transform.localScale = new Vector3(0.95f, 0.14f, 0.95f);
                    go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    go.GetComponent<Renderer>().sharedMaterial = coinMat;
                }
                else if (it.type == PickupType.NitroBottle)
                {
                    go.transform.localScale = new Vector3(0.65f, 0.85f, 0.65f);
                    go.GetComponent<Renderer>().sharedMaterial = nitroMat;
                }
                else if (it.type == PickupType.Magnet)
                {
                    go.transform.localScale = Vector3.one * 0.95f;
                    go.GetComponent<Renderer>().sharedMaterial = magnetMat;
                }
                else
                {
                    go.transform.localScale = Vector3.one * 1.0f;
                    go.GetComponent<Renderer>().sharedMaterial = shieldMat;
                }

                go.GetComponent<Collider>().isTrigger = true;
                SphereCollider trigger = go.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 1.45f;

                BMXPickupItem comp = go.AddComponent<BMXPickupItem>();
                comp.pickupType = it.type;
                comp.coinAmount = 20;
            }
        }

        private static Material MakePickupMat(string name, Shader sh, Color col, Color emi)
        {
            string path = $"{BMXRealisticAssetGenerator.MatFolder}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.enableInstancing = true;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.78f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.88f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emi);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void PopulateRaceEntities(
            Camera mainCam, BikeStatsSO[] bikePresets,
            BMXExternalAssetsLoader.RealAssetLibrary real,
            BMXRealisticAssetGenerator.RealisticMeshPack meshes,
            List<Transform> waypoints, string trackTitle, string nextTrackScene, float rewardMultiplier, float aiSpeedBonus)
        {
            GameObject playerObj = new GameObject("Player_BMX");
            playerObj.transform.SetPositionAndRotation(new Vector3(-1.8f, 0.15f, 4f), Quaternion.identity);

            BMXInputReader inputReader = playerObj.AddComponent<BMXInputReader>();
            BMXProceduralModel playerModel = playerObj.AddComponent<BMXProceduralModel>();
            ApplyRealBikeMaps(playerModel, real, meshes);
            BMXBikeController playerBike = playerObj.AddComponent<BMXBikeController>();
            BMXStuntSystem playerStunts = playerObj.AddComponent<BMXStuntSystem>();
            playerObj.AddComponent<BMXBikeVFX>();

            playerBike.stats = bikePresets[0];
            playerBike.inputReader = inputReader;
            playerBike.trackWaypoints = waypoints.ToArray();
            // Do not serialize in-memory runtime Materials into track scenes (prevents Android level1 serialization corruption);
            // BMXBikeController.Awake() builds the high-detail PBR bike cleanly at runtime!

            Transform[] wpArray = waypoints.ToArray();
            BMXAIRacer[] aiRacers = new BMXAIRacer[3];

            (string name, Vector3 pos, float speed, Color frame, Color rider)[] aiConfigs =
            {
                ("AI_Blaze", new Vector3(1.8f, 0.05f, 4f), 19.6f + aiSpeedBonus, new Color(0.18f, 0.85f, 0.35f), new Color(0.95f, 0.80f, 0.15f)),
                ("AI_Vortex", new Vector3(-1.8f, 0.05f, 0.5f), 18.4f + aiSpeedBonus, new Color(0.65f, 0.22f, 0.95f), new Color(0.15f, 0.90f, 0.85f)),
                ("AI_Titan", new Vector3(1.8f, 0.05f, 0.5f), 17.3f + aiSpeedBonus, new Color(0.15f, 0.62f, 0.98f), new Color(0.95f, 0.35f, 0.20f))
            };

            for (int i = 0; i < aiConfigs.Length; i++)
            {
                GameObject aiObj = new GameObject(aiConfigs[i].name);
                aiObj.transform.SetPositionAndRotation(aiConfigs[i].pos, Quaternion.identity);
                BMXProceduralModel aiModel = aiObj.AddComponent<BMXProceduralModel>();
                ApplyRealBikeMaps(aiModel, real, meshes);
                BMXAIRacer racer = aiObj.AddComponent<BMXAIRacer>();
                racer.racerName = aiConfigs[i].name;
                racer.baseSpeed = aiConfigs[i].speed;
                racer.waypoints = wpArray;
                racer.frameColor = aiConfigs[i].frame;
                racer.riderColor = aiConfigs[i].rider;
                aiRacers[i] = racer;
            }

            BMXCameraFollow camFollow = mainCam.gameObject.AddComponent<BMXCameraFollow>();
            camFollow.targetBike = playerBike;
            camFollow.SnapToTarget();

            GameObject managerObj = new GameObject("BMX_RaceManager");
            BMXRaceManager raceManager = managerObj.AddComponent<BMXRaceManager>();
            raceManager.trackTitle = trackTitle;
            raceManager.mainMenuSceneName = "BMX_MainMenu";
            raceManager.nextTrackSceneName = nextTrackScene;
            raceManager.rewardMultiplier = rewardMultiplier;
            raceManager.playerBike = playerBike;
            raceManager.playerStunts = playerStunts;
            raceManager.chaseCamera = camFollow;
            raceManager.aiRacers = aiRacers;
            raceManager.trackWaypoints = wpArray;
            raceManager.availableBikes = bikePresets;

            GameObject hudObj = new GameObject("BMX_HUD_Canvas");
            BMXHudUI hud = hudObj.AddComponent<BMXHudUI>();
            hud.raceManager = raceManager;
            hud.playerBike = playerBike;
            hud.stuntSystem = playerStunts;
            hud.inputReader = inputReader;
        }

        private static void CreateBoostPad(string name, Transform parent, Vector3 pos, Quaternion rot,
            Material boostMat, float bonusSpeed, float upwardKick)
        {
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = name;
            pad.transform.SetParent(parent, false);
            pad.transform.SetPositionAndRotation(pos + rot * Vector3.up * 0.06f, rot);
            pad.transform.localScale = new Vector3(5.6f, 0.14f, 4.8f);
            pad.GetComponent<Renderer>().sharedMaterial = boostMat;

            BoxCollider col = pad.GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.15f, 8f, 1.15f);

            BMXBoostPad boost = pad.AddComponent<BMXBoostPad>();
            boost.bonusSpeed = bonusSpeed;
            boost.upwardKick = upwardKick;
        }

        private static void CreateCheckpointGate(string name, Transform parent, Vector3 pos, Quaternion rot,
            int index, Material bannerMat, Material postMat)
        {
            GameObject gate = new GameObject(name);
            gate.transform.SetParent(parent, false);
            gate.transform.SetPositionAndRotation(pos, rot);

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetParent(gate.transform, false);
                post.transform.localPosition = new Vector3(side * 5.8f, 2.7f, 0f);
                post.transform.localScale = new Vector3(0.45f, 2.7f, 0.45f);
                post.GetComponent<Renderer>().sharedMaterial = postMat;
            }

            GameObject banner = GameObject.CreatePrimitive(PrimitiveType.Cube);
            banner.transform.SetParent(gate.transform, false);
            banner.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            banner.transform.localScale = new Vector3(12.0f, 0.78f, 0.48f);
            Renderer bannerRend = banner.GetComponent<Renderer>();
            bannerRend.sharedMaterial = bannerMat;

            BoxCollider trigger = gate.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 2.5f, 0f);
            trigger.size = new Vector3(12.5f, 5.5f, 2.4f);

            BMXCheckpoint cp = gate.AddComponent<BMXCheckpoint>();
            cp.checkpointIndex = index;
            cp.indicatorRenderers = new[] { bannerRend };
        }

        private static void CreateFinishArch(string name, Transform parent, Vector3 pos,
            Material whiteMat, Material blackMat, Material goldMat)
        {
            GameObject arch = new GameObject(name);
            arch.transform.SetParent(parent, false);
            arch.transform.position = pos;

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.transform.SetParent(arch.transform, false);
                pillar.transform.localPosition = new Vector3(side * 6.0f, 3.3f, 0f);
                pillar.transform.localScale = new Vector3(0.75f, 6.6f, 0.75f);
                pillar.GetComponent<Renderer>().sharedMaterial = goldMat;
            }

            for (int i = 0; i < 10; i++)
            {
                for (int row = 0; row < 2; row++)
                {
                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(tile.GetComponent<Collider>());
                    tile.transform.SetParent(arch.transform, false);
                    tile.transform.localPosition = new Vector3(-5.0f + i * 1.11f, 5.7f + row * 0.65f, 0f);
                    tile.transform.localScale = new Vector3(1.11f, 0.65f, 0.55f);
                    tile.GetComponent<Renderer>().sharedMaterial = ((i + row) % 2 == 0) ? whiteMat : blackMat;
                }
            }

            BoxCollider finishTrigger = arch.AddComponent<BoxCollider>();
            finishTrigger.isTrigger = true;
            finishTrigger.center = new Vector3(0f, 3.0f, 0f);
            finishTrigger.size = new Vector3(13.5f, 7f, 2.5f);

            arch.AddComponent<BMXFinishLine>();
        }

        private static void AddWaypoint(Transform root, List<Transform> list, string name, Vector3 pos)
        {
            GameObject wp = new GameObject(name);
            wp.transform.SetParent(root, false);
            wp.transform.position = pos;
            list.Add(wp.transform);
        }

        private static BikeStatsSO[] CreateBikePresets()
        {
            BikeStatsSO b1 = CreateOrUpdateBikeAsset("Bike_01_StreetBMX.asset", "Street Starter BMX", 0,
                23f, 20f, 8.5f, 280f, new Color(0.95f, 0.25f, 0.15f), new Color(0.15f, 0.50f, 0.95f));
            BikeStatsSO b2 = CreateOrUpdateBikeAsset("Bike_02_TrailNitro.asset", "Trail Nitro Pro", 350,
                26.5f, 24f, 9.2f, 320f, new Color(0.10f, 0.85f, 0.92f), new Color(0.18f, 0.20f, 0.26f));
            BikeStatsSO b3 = CreateOrUpdateBikeAsset("Bike_03_ExtremeGold.asset", "Extreme Gold Carbon", 800,
                30f, 28f, 10.0f, 365f, new Color(1.0f, 0.78f, 0.12f), new Color(0.88f, 0.12f, 0.25f));
            return new[] { b1, b2, b3 };
        }

        private static void CreateModularItemDataAssets()
        {
            CreateModularItemAsset("Item_Frame_Alloy.asset", "frame_alloy", "Alloy Street Frame", ModularSlotType.Frame, BikeRarityTier.Common, 0f, 0f, 0f);
            CreateModularItemAsset("Item_Frame_Carbon.asset", "frame_carbon", "Aero Carbon Frame", ModularSlotType.Frame, BikeRarityTier.Rare, 2.5f, 18f, 5f);
            CreateModularItemAsset("Item_Frame_Titanium.asset", "frame_titanium", "Pro Titanium Frame", ModularSlotType.Frame, BikeRarityTier.Epic, 5.0f, 30f, 12f);
            CreateModularItemAsset("Item_Wheel_Slick.asset", "wheel_slick", "Street Slick Tires", ModularSlotType.Wheel, BikeRarityTier.Common, 1.5f, 0f, 0f);
            CreateModularItemAsset("Item_Wheel_Knobby.asset", "wheel_knobby", "Trail Knobby Tires", ModularSlotType.Wheel, BikeRarityTier.Rare, 0f, 10f, 15f);
            CreateModularItemAsset("Item_Wheel_Fat.asset", "wheel_fat", "Fat Snow/Desert Tires", ModularSlotType.Wheel, BikeRarityTier.Legendary, 2.0f, 20f, 25f);
        }

        private static void CreateModularItemAsset(string fileName, string id, string title, ModularSlotType slot,
            BikeRarityTier rarity, float spd, float trk, float grp)
        {
            string path = $"{DataFolder}/{fileName}";
            BMXItemDataSO item = AssetDatabase.LoadAssetAtPath<BMXItemDataSO>(path);
            if (item == null) { item = ScriptableObject.CreateInstance<BMXItemDataSO>(); AssetDatabase.CreateAsset(item, path); }
            item.itemId = id; item.displayName = title; item.slotType = slot; item.rarity = rarity;
            item.bonusSpeedKmh = spd; item.bonusTrickDeg = trk; item.bonusGripPts = grp;
            EditorUtility.SetDirty(item);
        }

        private static BikeStatsSO CreateOrUpdateBikeAsset(string fileName, string title, int cost,
            float maxSpd, float accel, float hop, float flipSpd, Color frameCol, Color riderCol)
        {
            string path = $"{DataFolder}/{fileName}";
            BikeStatsSO asset = AssetDatabase.LoadAssetAtPath<BikeStatsSO>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<BikeStatsSO>(); AssetDatabase.CreateAsset(asset, path); }
            asset.bikeName = title; asset.unlockCost = cost; asset.maxSpeed = maxSpd;
            asset.acceleration = accel; asset.bunnyHopForce = hop; asset.airPitchSpeed = flipSpd;
            asset.frameColor = frameCol; asset.riderColor = riderCol;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void RegisterAllScenesInBuildSettings()
        {
            string[] orderedPaths = { MainMenuScenePath, Track1ScenePath, Track2ScenePath, Track3ScenePath };
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            foreach (string p in orderedPaths)
            {
                if (File.Exists(p)) scenes.Add(new EditorBuildSettingsScene(p, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ConfigureAndroidSettingsInternal(bool showDialog)
        {
            // Portrait 9:16 (1080x1920) per Full UI/UX Pro Spec v2.0
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nguyengame.bikerrun");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);

            RegisterAllScenesInBuildSettings();
            AssetDatabase.SaveAssets();

            if (!showDialog) return;

            bool hasAndroidModule = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            string moduleNote = hasAndroidModule
                ? "Android Build Support is READY! Open File -> Build Profiles -> Android -> Switch Platform -> Build And Run."
                : "NOTE: Unity 6000.6.12f1 needs 'Android Build Support' installed via Unity Hub -> Installs -> Add modules.";

            EditorUtility.DisplayDialog("Android Settings Configured!",
                "Configured Player Settings:\n• Orientation: Portrait 9:16 (1080x1920)\n• Backend: IL2CPP + ARM64\n\n" + moduleNote, "OK");
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
