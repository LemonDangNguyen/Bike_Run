#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BikeRun.EditorTools
{
    [InitializeOnLoad]
    public static class BikeRunSceneBuilder
    {
        private const string SceneFolder = "Assets/BikeRun/Scenes";
        private const string GameScenePath = "Assets/BikeRun/Scenes/BikeRun_Game.unity";
        private const string VolumeProfilePath = "Assets/BikeRun/Settings/BikeRun_URPVolume.asset";
        private const string MatFolder = "Assets/BikeRun/Settings/BiomeMaterials";
        private const string OriginalSandboxPath = "Assets/BicycleSystem/Scenes/BicycleScene.unity";
        private const string BicycleFbxPath = "Assets/BicycleSystem/BicycleModel/Bicycle.fbx";
        private const string RiderMichellePath = "Assets/BikeRun/Models/Rider/Rider_Michelle.glb";
        private const string RiderXbotPath = "Assets/BikeRun/Models/Rider/Rider_Xbot.glb";
        private const string CatalogAssetPath = "Assets/BikeRun/Resources/GameData/BikeRunGameCatalog.asset";
        private const string RiderGearFolder = "Assets/BikeRun/Models/RiderGear";
        private const string RiderGearMatFolder = "Assets/BikeRun/Settings/RiderGearMaterials";
        private const string SessionKey = "BikeRun_GameScene_Asphalt9TouchDriveSplit_v39";

        static BikeRunSceneBuilder()
        {
            // Prevent "Unity Remote requirements check failed (adb forward tcp:7201: no devices/emulators found)"
            // whenever pressing Play in Editor without an ADB phone connected (does NOT affect normal Android Build & Run!)
            if (EditorSettings.unityRemoteDevice != "None")
                EditorSettings.unityRemoteDevice = "None";

            EditorApplication.delayCall += TryAutoBuildOnce;
        }

        private static void TryAutoBuildOnce()
        {
            if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (SessionState.GetBool(SessionKey, false))
                return;

            if (!File.Exists("Assets/BicycleSystem/Prefabs/Bicycle.prefab"))
                return;

            // Wait until glTFast has finished importing our Rider & ProKit_V2 Textured 3D Map GLBs
            if (File.Exists(RiderMichellePath) && AssetDatabase.LoadAssetAtPath<GameObject>(RiderMichellePath) == null)
            {
                EditorApplication.delayCall += TryAutoBuildOnce;
                return;
            }
            if (File.Exists("Assets/BikeRun/Maps/Kenney_Racing/track-finish.glb") &&
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BikeRun/Maps/Kenney_Racing/track-finish.glb") == null)
            {
                EditorApplication.delayCall += TryAutoBuildOnce;
                return;
            }
            if (File.Exists("Assets/BikeRun/Maps/ProKit_V2/toy-car/gate.glb") &&
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BikeRun/Maps/ProKit_V2/toy-car/gate.glb") == null)
            {
                EditorApplication.delayCall += TryAutoBuildOnce;
                return;
            }
            if (File.Exists("Assets/BikeRun/Maps/ProKit_V2/holiday/tree-snow-a.glb") &&
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BikeRun/Maps/ProKit_V2/holiday/tree-snow-a.glb") == null)
            {
                EditorApplication.delayCall += TryAutoBuildOnce;
                return;
            }
            if (File.Exists("Assets/BikeRun/Models/PbrProps/sledgehammer_01/sledgehammer_01_1k.gltf") &&
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BikeRun/Models/PbrProps/sledgehammer_01/sledgehammer_01_1k.gltf") == null)
            {
                EditorApplication.delayCall += TryAutoBuildOnce;
                return;
            }
            if (File.Exists("Assets/BikeRun/Models/PbrProps/concrete_road_barrier_02/concrete_road_barrier_02_1k.gltf") &&
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BikeRun/Models/PbrProps/concrete_road_barrier_02/concrete_road_barrier_02_1k.gltf") == null)
            {
                EditorApplication.delayCall += TryAutoBuildOnce;
                return;
            }
            if (File.Exists($"{RiderGearFolder}/Backpack1_SurvivalPbr.obj") &&
                AssetDatabase.LoadAssetAtPath<GameObject>($"{RiderGearFolder}/Backpack1_SurvivalPbr.obj") == null)
            {
                EditorApplication.delayCall += TryAutoBuildOnce;
                return;
            }

            SessionState.SetBool(SessionKey, true);
            BuildAndOpenSceneInternal(enterPlayMode: false);
        }

        [MenuItem("BikeRun Game/1. Build & Open BikeRun_Game Scene (12 Maps)", false, 1)]
        public static void BuildAndOpenSceneMenu()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            BuildAndOpenSceneInternal(enterPlayMode: false);
        }

        [MenuItem("BikeRun Game/2. Play BikeRun_Game in Editor", false, 2)]
        public static void PlayGameMenu()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            BuildAndOpenSceneInternal(enterPlayMode: true);
        }

        [MenuItem("BikeRun Game/3. Build & Run BikeRun_Game on Android", false, 3)]
        public static void BuildAndRunAndroidMenu()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            ConfigureGameUiSprites();
            EnsureGameScenarioCatalogAsset();
            if (!File.Exists(GameScenePath) || !SessionState.GetBool(SessionKey, false))
            {
                SessionState.SetBool(SessionKey, true);
                BuildAndOpenSceneInternal(enterPlayMode: false);
            }

            RegisterGameSceneFirst();

            string apkPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "BikerRun_Pro.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(apkPath));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.AutoRunPlayer
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BikeRunSceneBuilder] Android Build: {report.summary.result} ({report.summary.totalSize / (1024f * 1024f):F1} MB) -> {apkPath}");
        }

        private static void EnsureGameScenarioCatalogAsset()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BikeRunGameCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BikeRunGameCatalog>();
                catalog.PopulateDefaults();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            else if (catalog.economyVersion != BikeRunGameCatalog.CurrentEconomyVersion
                     || catalog.tacticalMods == null || catalog.tacticalMods.Length < 12
                     || catalog.arsenalItems == null || catalog.arsenalItems.Length < 6
                     || catalog.arsenalItems[2].ItemType != BikeRunPowerupType.CrashHammer
                     || catalog.arsenalItems[3].ItemType != BikeRunPowerupType.CryoSlowBomb
                     || catalog.bikes == null || catalog.bikes.Length == 0
                     || catalog.bikes[0].Name != "XE BMX PHỐ")
            {
                catalog.PopulateDefaults();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("BikeRun Game/4. Open Original BicycleScene Sandbox", false, 4)]
        public static void OpenSandboxMenu()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (File.Exists(OriginalSandboxPath))
                EditorSceneManager.OpenScene(OriginalSandboxPath, OpenSceneMode.Single);
        }

        public static void BuildAndOpenSceneInternal(bool enterPlayMode)
        {
            EnsureFolder("Assets/BikeRun");
            EnsureFolder(SceneFolder);
            EnsureFolder("Assets/BikeRun/Settings");
            EnsureFolder(MatFolder);
            EnsureFolder("Assets/BikeRun/Resources");
            EnsureFolder("Assets/BikeRun/Resources/GameData");

            EnsureGameScenarioCatalogAsset();
            EnsureBicycleMeshReadable();
            ForceReimportRestoredGlbTextures();
            ConfigureGameUiSprites();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Bright Sun-Drenched URP Lighting + REAL 2K Photographic Poly Haven HDRI Skyboxes & Reflections!
            Cubemap cubeSunny = EnsureHdriCubemap("Assets/BikeRun/Environment/HDRISkies/Sky_SunnyBlue_2k.hdr");
            Cubemap cubeSunset = EnsureHdriCubemap("Assets/BikeRun/Environment/HDRISkies/Sky_GoldenSunset_2k.hdr");
            Cubemap cubeCrisp = EnsureHdriCubemap("Assets/BikeRun/Environment/HDRISkies/Sky_ClearCrisp_2k.hdr");

            Material matSkySunny = CreateOrUpdateHdriSkyMat("Mat_Hdri_SunnyBlue", cubeSunny, 0.98f, new Color(0.52f, 0.53f, 0.55f));
            Material matSkySunset = CreateOrUpdateHdriSkyMat("Mat_Hdri_GoldenSunset", cubeSunset, 1.02f, new Color(0.54f, 0.51f, 0.48f));
            Material matSkyCrisp = CreateOrUpdateHdriSkyMat("Mat_Hdri_ClearCrisp", cubeCrisp, 0.96f, new Color(0.52f, 0.54f, 0.56f));
            Material modernSkyMat = CreateOrLoadShaderMat("Mat_ModernSky", "BikeRun/ModernSky");

            RenderSettings.skybox = matSkySunny != null ? matSkySunny : modernSkyMat;
            if (cubeSunny != null)
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = cubeSunny;
                RenderSettings.reflectionIntensity = 1.18f;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.62f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.45f, 0.50f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.94f);
            RenderSettings.fogStartDistance = 165f;
            RenderSettings.fogEndDistance = 470f;

            var sunGo = new GameObject("Directional Light");
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
            var sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1.00f, 0.97f, 0.91f);
            sunLight.intensity = 1.88f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.76f;
            sunGo.AddComponent<UniversalAdditionalLightData>();

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = CreateOrUpdateModernVolumeProfile();

            var probeGo = new GameObject("Reflection Probe");
            probeGo.transform.position = new Vector3(0f, 8f, 40f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(120f, 60f, 900f);

            // 2. Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(3.2f, 2.2f, 3.4f);
            camGo.transform.LookAt(new Vector3(0f, 0.95f, 0f));
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 450f;
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var bikeCam = camGo.AddComponent<BikeRunCamera>();

            // 3. Track Generator wired with Real 1K Poly Haven PBR Asphalt + 30+ ProKit Real 3D Models!
            var trackGo = new GameObject("BikeRun_Track");
            var trackGen = trackGo.AddComponent<BikeRunTrackGenerator>();
            trackGen.matModernRoadTemplate = CreateOrUpdateAsphaltRoadMat();
            trackGen.matPbrMetallicTemplate = CreateOrLoadShaderMat("Mat_PbrMetallic3D_Template", "BikeRun/PbrMetallic3D");

            // BicycleSystem materials
            trackGen.matTileGround    = LoadMat("Assets/BicycleSystem/Materials/TileGround.mat");
            trackGen.matTileGroundAlt = LoadMat("Assets/BicycleSystem/Materials/TileGround 1.mat");
            trackGen.matConcrete      = LoadMat("Assets/BicycleSystem/Materials/TilesConcrete.mat");
            trackGen.matConcreteAlt   = LoadMat("Assets/BicycleSystem/Materials/TilesConcrete 1.mat");
            trackGen.matBorder        = LoadMat("Assets/BicycleSystem/Materials/TilesBorder.mat");
            trackGen.matWood          = LoadMat("Assets/BicycleSystem/Materials/BrownWood.mat");
            trackGen.matBuilding1     = LoadMat("Assets/BicycleSystem/Materials/TilesGlassyBuilding.mat");
            trackGen.matBuilding2     = LoadMat("Assets/BicycleSystem/Materials/TilesGlassyBuilding 1.mat");
            trackGen.matBuilding3     = LoadMat("Assets/BicycleSystem/Materials/TilesGlassyBuilding 2.mat");
            trackGen.matRoofTiles     = LoadMat("Assets/BicycleSystem/Materials/RoofTiles.mat");
            trackGen.matTubes         = LoadMat("Assets/BicycleSystem/Materials/Tubes.mat");
            trackGen.matMetallic      = LoadMat("Assets/BicycleSystem/Materials/Metallic.mat");

            // Poly Haven CC0 1K PBR Biome Materials (URP Lit + Normal Map + GPU Instancing!)
            trackGen.matForestGravel    = CreateOrLoadPbrBiomeMat("Mat_ForestGravel",    "bicolour_gravel",       Color.white, 0.22f, new Vector2(1.2f, 1.2f));
            trackGen.matDesertSand      = CreateOrLoadPbrBiomeMat("Mat_DesertSand",      "aerial_sand",           new Color(1.00f, 0.94f, 0.84f), 0.18f, new Vector2(1.0f, 1.0f));
            trackGen.matDesertSandstone = CreateOrLoadPbrBiomeMat("Mat_DesertSandstone", "large_sandstone_blocks",new Color(0.95f, 0.72f, 0.52f), 0.20f, new Vector2(0.8f, 0.8f));
            trackGen.matSnowRoad        = CreateOrLoadPbrBiomeMat("Mat_SnowRoad",        "asphalt_snow",          Color.white, 0.35f, new Vector2(1.0f, 1.0f));
            trackGen.matSnowGround      = CreateOrLoadPbrBiomeMat("Mat_SnowGround",      "snow_02",               new Color(0.95f, 0.98f, 1.00f), 0.42f, new Vector2(1.5f, 1.5f));
            trackGen.matBeachSand       = CreateOrLoadPbrBiomeMat("Mat_BeachSand",       "damp_beach_sand",       new Color(1.00f, 0.96f, 0.88f), 0.32f, new Vector2(1.0f, 1.0f));
            trackGen.matOceanWater      = CreateOrLoadOceanMat();

            // Kenney CC0 3D Map Models (Racing, City Builder, 3D Platformer)
            trackGen.prefabFinishArch   = LoadPrefab("Assets/BikeRun/Maps/Kenney_Racing/track-finish.glb");
            trackGen.prefabRaceTents    = LoadPrefab("Assets/BikeRun/Maps/Kenney_Racing/track-tents.glb");
            trackGen.prefabCampTents    = LoadPrefab("Assets/BikeRun/Maps/Kenney_Racing/decoration-tents.glb");
            trackGen.prefabKenneyForest = LoadPrefab("Assets/BikeRun/Maps/Kenney_Racing/decoration-forest.glb");

            trackGen.prefabCityBuildings = LoadPrefabList(
                "Assets/BikeRun/Maps/Kenney_City/building-small-a.glb",
                "Assets/BikeRun/Maps/Kenney_City/building-small-b.glb",
                "Assets/BikeRun/Maps/Kenney_City/building-small-c.glb",
                "Assets/BikeRun/Maps/Kenney_City/building-small-d.glb",
                "Assets/BikeRun/Maps/Kenney_City/building-garage.glb"
            );
            trackGen.prefabLightPosts   = LoadPrefab("Assets/BikeRun/Maps/Kenney_City/road-straight-lightposts.glb");
            trackGen.prefabFountain     = LoadPrefab("Assets/BikeRun/Maps/Kenney_City/pavement-fountain.glb");
            trackGen.prefabParkTrees    = LoadPrefabList(
                "Assets/BikeRun/Maps/Kenney_City/grass-trees-tall.glb",
                "Assets/BikeRun/Maps/Kenney_City/grass-trees.glb"
            );

            trackGen.prefabCoin         = LoadPrefab("Assets/BikeRun/Maps/Kenney_Platformer/coin.glb");
            trackGen.prefabFlag         = LoadPrefab("Assets/BikeRun/Maps/Kenney_Platformer/flag.glb");
            trackGen.prefabCloud        = LoadPrefab("Assets/BikeRun/Maps/Kenney_Platformer/cloud.glb");
            trackGen.prefabGrass        = LoadPrefab("Assets/BikeRun/Maps/Kenney_Platformer/grass.glb");

            // Poly Haven CC0 Lightweight 3D Biome Props (exclude oversized 17MB pine_sapling to keep APK ultra-lean!)
            trackGen.prefabDesertBoulder = LoadPrefab("Assets/BikeRun/Maps/PolyHaven_Props/namaqualand_boulder_02/namaqualand_boulder_02_1k.gltf");
            trackGen.prefabQuiverTree    = LoadPrefab("Assets/BikeRun/Maps/PolyHaven_Props/dead_quiver_trunk/dead_quiver_trunk_1k.gltf");
            trackGen.prefabCoastRock     = LoadPrefab("Assets/BMXGame/ExternalAssets/Models/moon_rock_01/moon_rock_01_1k.fbx");
            trackGen.prefabForestBoulder = LoadPrefab("Assets/BMXGame/ExternalAssets/Models/boulder_01/boulder_01_1k.fbx");
            trackGen.prefabPineSapling   = null;
            trackGen.prefabFern          = LoadPrefab("Assets/BMXGame/ExternalAssets/Models/fern_02/fern_02_1k.fbx");

            // ProKit & ProKit_V2 100%-Textured CC0 Real 3D Skyscrapers, Racing Gates, Skateparks, Forests, Cliffs & Boats!
            trackGen.prefabSkyscrapers = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-skyscraper-a.glb",
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-skyscraper-b.glb",
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-skyscraper-c.glb",
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-skyscraper-d.glb",
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-skyscraper-e.glb",
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-a.glb",
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-d.glb",
                "Assets/BikeRun/Maps/ProKit/CityCommercial/building-g.glb"
            );
            trackGen.prefabGrandstands = LoadPrefabList(
                "Assets/BikeRun/Maps/Kenney_Racing/track-tents.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/stall-red.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/stall-green.glb"
            );
            trackGen.prefabOverheadGantry = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/toy-car/gate.glb");
            trackGen.prefabOverheadRound  = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/toy-car/gate-finish.glb");
            trackGen.prefabBannerTowers   = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/city-roads/sign-highway-detailed.glb",
                "Assets/BikeRun/Maps/ProKit_V2/city-roads/sign-highway-wide.glb"
            );
            trackGen.prefabBillboard         = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/city-roads/sign-highway-detailed.glb");
            trackGen.prefabRacingBarriers    = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/retro-urban/detail-barrier-strong-type-a.glb",
                "Assets/BikeRun/Maps/ProKit_V2/retro-urban/detail-barrier-type-a.glb",
                "Assets/BikeRun/Maps/ProKit_V2/city-roads/construction-barrier.glb",
                "Assets/BikeRun/Maps/ProKit_V2/toy-car/item-cone.glb"
            );
            trackGen.prefabModernStreetlight = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/retro-urban/detail-light-single.glb");
            trackGen.prefabCliffRocks        = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/mini-forest/rocks-high.glb",
                "Assets/BikeRun/Maps/ProKit_V2/mini-forest/rocks-low.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/rock-a.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/rock-b.glb"
            );
            trackGen.prefabPineTrees = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/mini-forest/tree-high.glb",
                "Assets/BikeRun/Maps/ProKit_V2/mini-forest/tree.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/tree-tall.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/tree-autumn-tall.glb",
                "Assets/BikeRun/Maps/ProKit_V2/toy-car/tree-pine.glb"
            );
            trackGen.prefabCacti = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/survival/signpost.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/tent-canvas.glb"
            );
            trackGen.prefabBoats = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Watercraft/boat-sail-a.glb",
                "Assets/BikeRun/Maps/ProKit/Watercraft/boat-sail-b.glb",
                "Assets/BikeRun/Maps/ProKit/Watercraft/boat-speed-a.glb",
                "Assets/BikeRun/Maps/ProKit/Watercraft/boat-speed-b.glb"
            );
            trackGen.prefabSmashBarrel = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/toy-car/item-box.glb");

            // 6 Brand-New Full-3D Map Worlds (Pirate Lagoon, Royal Castle, Foundry Dock, Coaster Park, Haunted Hollow, Lunar Spaceport)
            trackGen.prefabPirateShips = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Pirate/ship-pirate-large.glb",
                "Assets/BikeRun/Maps/ProKit/Pirate/ship-pirate-medium.glb",
                "Assets/BikeRun/Maps/ProKit/Pirate/ship-ghost.glb"
            );
            trackGen.prefabPalmTrees = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Pirate/palm-detailed-bend.glb",
                "Assets/BikeRun/Maps/ProKit/Pirate/palm-detailed-straight.glb"
            );
            trackGen.prefabPirateFortTowers = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Pirate/tower-complete-large.glb",
                "Assets/BikeRun/Maps/ProKit/Pirate/tower-complete-small.glb"
            );
            trackGen.prefabPirateCannon = LoadPrefab("Assets/BikeRun/Maps/ProKit/Pirate/cannon-mobile.glb");
            trackGen.prefabPirateFlag   = LoadPrefab("Assets/BikeRun/Maps/ProKit/Pirate/flag-pirate-high.glb");

            trackGen.prefabCastleTowers = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Castle/tower-square.glb",
                "Assets/BikeRun/Maps/ProKit/Castle/wall-corner-half-tower.glb",
                "Assets/BikeRun/Maps/ProKit/Castle/gate.glb"
            );
            trackGen.prefabCastleSiege = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Castle/siege-catapult.glb",
                "Assets/BikeRun/Maps/ProKit/Castle/siege-trebuchet.glb",
                "Assets/BikeRun/Maps/ProKit/Castle/siege-tower.glb"
            );
            trackGen.prefabCastleBanner = LoadPrefab("Assets/BikeRun/Maps/ProKit/Castle/flag-banner-long.glb");
            trackGen.prefabCastleGate   = LoadPrefab("Assets/BikeRun/Maps/ProKit/Castle/gate.glb");

            trackGen.prefabIndustrialBuildings = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Industrial/building-a.glb",
                "Assets/BikeRun/Maps/ProKit/Industrial/building-c.glb",
                "Assets/BikeRun/Maps/ProKit/Industrial/building-f.glb",
                "Assets/BikeRun/Maps/ProKit/Industrial/building-j.glb",
                "Assets/BikeRun/Maps/ProKit/Industrial/building-n.glb"
            );
            trackGen.prefabIndustrialChimneys = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Industrial/chimney-large.glb",
                "Assets/BikeRun/Maps/ProKit/Industrial/chimney-medium.glb"
            );

            trackGen.prefabCoasterLoops = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Coaster/coaster-steel-looping.glb",
                "Assets/BikeRun/Maps/ProKit/Coaster/coaster-steel-straight-hill-complete.glb",
                "Assets/BikeRun/Maps/ProKit/Coaster/coaster-flume-looping.glb"
            );

            trackGen.prefabGraveyardCrypts = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Graveyard/crypt-large.glb",
                "Assets/BikeRun/Maps/ProKit/Graveyard/crypt-a.glb",
                "Assets/BikeRun/Maps/ProKit/Graveyard/crypt-b.glb"
            );
            trackGen.prefabGraveyardTree = LoadPrefab("Assets/BikeRun/Maps/ProKit/Graveyard/pine-crooked.glb");
            trackGen.prefabGraveyardPumpkins = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Graveyard/pumpkin-carved.glb",
                "Assets/BikeRun/Maps/ProKit/Graveyard/pumpkin-tall-carved.glb"
            );
            trackGen.prefabStoneColumns = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit/Graveyard/pillar-obelisk.glb",
                "Assets/BikeRun/Maps/ProKit/Graveyard/column-large.glb"
            );
            trackGen.prefabGraveyardFence = LoadPrefab("Assets/BikeRun/Maps/ProKit/Graveyard/iron-fence-border-gate.glb");

            trackGen.prefabSpaceHangars = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/modular-space/room-large.glb",
                "Assets/BikeRun/Maps/ProKit_V2/modular-space/room-wide.glb",
                "Assets/BikeRun/Maps/ProKit_V2/space-station/display-wall-wide.glb"
            );
            trackGen.prefabSpaceProps = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/space-station/container-tall.glb",
                "Assets/BikeRun/Maps/ProKit_V2/space-station/container-wide.glb",
                "Assets/BikeRun/Maps/ProKit_V2/space-station/table-display-planet.glb"
            );
            trackGen.prefabSpaceCrystal = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/space-station/pipe-ring-colored.glb");
            trackGen.prefabSpaceCrater  = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/space-station/rocks.glb");

            // ProKit_V2 Brand-New Rich Multi-Biome 3D Packs (Skateparks, Urban Multi-Tex Trees, Forest Cabins, Canyon Mesas, Arctic Snow Pines & Trains, Medieval Windmills, Factory Cranes)
            trackGen.prefabSkateParks = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/mini-skate/half-pipe.glb",
                "Assets/BikeRun/Maps/ProKit_V2/mini-skate/bowl-side.glb",
                "Assets/BikeRun/Maps/ProKit_V2/mini-skate/structure-platform.glb"
            );
            trackGen.prefabUrbanTrees = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/retro-urban/tree-park-large.glb",
                "Assets/BikeRun/Maps/ProKit_V2/retro-urban/tree-pine-large.glb",
                "Assets/BikeRun/Maps/ProKit_V2/toy-car/tree.glb"
            );
            trackGen.prefabUrbanTrucks = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/retro-urban/truck-green-cargo.glb"
            );
            trackGen.prefabForestCabins = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/mini-forest/building-structure.glb",
                "Assets/BikeRun/Maps/ProKit_V2/mini-forest/tent.glb",
                "Assets/BikeRun/Maps/ProKit_V2/mini-forest/bridge.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/campfire-stand.glb"
            );
            trackGen.prefabCanyonRocks = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/survival/rock-sand-a.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/rock-sand-b.glb",
                "Assets/BikeRun/Maps/ProKit_V2/survival/rock-sand-c.glb"
            );
            trackGen.prefabNaturalRockArch = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/modular-cave/gate-rock.glb");
            trackGen.prefabSnowTrees = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/holiday/tree-snow-a.glb",
                "Assets/BikeRun/Maps/ProKit_V2/holiday/tree-snow-b.glb",
                "Assets/BikeRun/Maps/ProKit_V2/holiday/tree-snow-c.glb"
            );
            trackGen.prefabSnowRocks = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/holiday/rocks-large.glb",
                "Assets/BikeRun/Maps/ProKit_V2/holiday/rocks-medium.glb"
            );
            trackGen.prefabWinterProps = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/holiday/train-locomotive.glb",
                "Assets/BikeRun/Maps/ProKit_V2/holiday/sled-long.glb",
                "Assets/BikeRun/Maps/ProKit_V2/holiday/snowman-hat.glb",
                "Assets/BikeRun/Maps/ProKit_V2/holiday/lantern.glb"
            );
            trackGen.prefabMedievalTown = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/windmill.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/watermill.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/stall-red.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/stall-green.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/tree-high.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/fountain-round-detail.glb",
                "Assets/BikeRun/Maps/ProKit_V2/fantasy-town/cart-high.glb"
            );
            trackGen.prefabFactoryMachines = LoadPrefabList(
                "Assets/BikeRun/Maps/ProKit_V2/factory/crane.glb",
                "Assets/BikeRun/Maps/ProKit_V2/factory/hopper-high-round.glb",
                "Assets/BikeRun/Maps/ProKit_V2/factory/machine-fortified.glb",
                "Assets/BikeRun/Maps/ProKit_V2/factory/robot-arm-a.glb",
                "Assets/BikeRun/Maps/ProKit_V2/factory/box-large.glb"
            );
            trackGen.prefabSpaceArch = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/modular-space/gate.glb");

            // Photoscanned 1K PBR 3D Gameplay Items, Weapons & Motorsport Obstacles (Poly Haven CC0 GLTF + 1K Albedo/Normal/ARM!)
            trackGen.prefabPbrSledgehammer = LoadPrefab("Assets/BikeRun/Models/PbrProps/sledgehammer_01/sledgehammer_01_1k.gltf");
            trackGen.prefabPbrShield       = LoadPrefab("Assets/BikeRun/Models/PbrProps/kite_shield/kite_shield_1k.gltf");
            trackGen.prefabPbrJerrycan     = LoadPrefab("Assets/BikeRun/Models/PbrProps/metal_jerrycan/metal_jerrycan_1k.gltf");
            trackGen.prefabPbrAmmoBox      = LoadPrefab("Assets/BikeRun/Models/PbrProps/ammo_box/ammo_box_1k.gltf");
            trackGen.prefabPbrRoadBarrier  = LoadPrefab("Assets/BikeRun/Models/PbrProps/concrete_road_barrier_02/concrete_road_barrier_02_1k.gltf");
            trackGen.prefabPbrBarrels      = LoadPrefabList(
                "Assets/BikeRun/Models/PbrProps/Barrel_01/Barrel_01_1k.gltf",
                "Assets/BikeRun/Models/PbrProps/Barrel_02/Barrel_02_1k.gltf"
            );
            trackGen.prefabPbrWoodenCrate  = LoadPrefab("Assets/BikeRun/Models/PbrProps/wooden_crate_01/wooden_crate_01_1k.gltf");
            trackGen.prefabPbrOldTyre      = LoadPrefab("Assets/BikeRun/Models/PbrProps/old_tyre/old_tyre_1k.gltf");

            // IMPORTANT: Do NOT serialize temporary in-memory procedural Mesh/Material track children into BikeRun_Game.unity!
            // BikeRunGameManager.Start() builds the track cleanly in ~15ms at runtime, preventing Android level0 corruption!
            trackGen.ClearTrack();

            // 4. Game Manager wired with Bicycle.prefab + Rigged 3D Rider GLB Prefabs + Exact Baked Sockets

            var gmGo = new GameObject("BikeRun_GameManager");
            var gm = gmGo.AddComponent<BikeRunGameManager>();
            gm.bicyclePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BicycleSystem/Prefabs/Bicycle.prefab");
            var riderList = new List<GameObject>();
            var michelle = AssetDatabase.LoadAssetAtPath<GameObject>(RiderMichellePath);
            var xbot = AssetDatabase.LoadAssetAtPath<GameObject>(RiderXbotPath);
            if (michelle != null) riderList.Add(michelle);
            if (xbot != null) riderList.Add(xbot);
            gm.riderPrefabs = riderList.ToArray();
            gm.trackGenerator = trackGen;
            gm.bikeCamera = bikeCam;
            gm.mainSunLight = sunLight;
            gm.modernSkyMaterial = modernSkyMat;
            gm.hdriSkySunnyBlue = matSkySunny;
            gm.hdriSkyGoldenSunset = matSkySunset;
            gm.hdriSkyClearCrisp = matSkyCrisp;
            gm.hdriCubeSunnyBlue = cubeSunny;
            gm.hdriCubeGoldenSunset = cubeSunset;
            gm.hdriCubeClearCrisp = cubeCrisp;
            gm.prefabMotorcycleShell = LoadPrefab("Assets/BikeRun/Models/Vehicles/Street_Motorcycle.glb");
            gm.prefabCyberSpeederShell = LoadPrefab("Assets/BikeRun/Maps/ProKit_V2/toy-car/vehicle-speedster.glb");

            WireReal3DPbrRiderGear(gm);

            if (gm.bicyclePrefab != null)
            {
                GameObject tempBike = (GameObject)PrefabUtility.InstantiatePrefab(gm.bicyclePrefab);
                tempBike.transform.position = Vector3.zero;
                tempBike.transform.rotation = Quaternion.identity;
                if (BikeRunRiderIK.TryMeasureExactSocketsFromMeshes(tempBike.transform, out Vector3 saddlePos, out Vector3 lGrip, out Vector3 rGrip))
                {
                    gm.hasBakedBikeSockets = true;
                    gm.bakedSaddleLocal = saddlePos;
                    gm.bakedLeftGripPivot = lGrip;
                    gm.bakedRightGripPivot = rGrip;
                    Debug.Log($"[BikeRunSceneBuilder] Measured EXACT Bicycle.fbx sockets -> Saddle={saddlePos}, LeftGrip={lGrip}, RightGrip={rGrip}");
                }
                Object.DestroyImmediate(tempBike);
            }

            // 5. Save & Register Scene #0
            EditorSceneManager.SaveScene(scene, GameScenePath);
            RegisterGameSceneFirst();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[BikeRunSceneBuilder] Built BikeRun_Game.unity with 6 Real 3D Maps (Skate City, Pine Forest, Desert Canyon, Snowy Peak, Coastal Cliff, Golden Rooftop)!");

            if (enterPlayMode)
            {
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlaying && !EditorApplication.isCompiling)
                        EditorApplication.isPlaying = true;
                };
            }
        }

        private static Material CreateOrLoadPbrBiomeMat(string matName, string texPrefix, Color tint, float smoothness, Vector2 tiling)
        {
            string path = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }

            string diffPath = $"Assets/BikeRun/Maps/PolyHaven_Textures/{texPrefix}_diff.jpg";
            string norPath  = $"Assets/BikeRun/Maps/PolyHaven_Textures/{texPrefix}_nor.jpg";

            // Configure normal map texture importer cleanly
            var norImp = AssetImporter.GetAtPath(norPath) as TextureImporter;
            if (norImp != null && norImp.textureType != TextureImporterType.NormalMap)
            {
                norImp.textureType = TextureImporterType.NormalMap;
                norImp.SaveAndReimport();
            }

            Texture2D diffTex = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            Texture2D norTex  = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);

            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;

            if (diffTex != null)
            {
                mat.SetTexture("_BaseMap", diffTex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (norTex != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", norTex);
                mat.SetFloat("_BumpScale", 0.85f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Cubemap EnsureHdriCubemap(string hdrPath)
        {
            var importer = AssetImporter.GetAtPath(hdrPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureShape != TextureImporterShape.TextureCube)
                {
                    importer.textureShape = TextureImporterShape.TextureCube;
                    dirty = true;
                }
                if (importer.maxTextureSize > 1024)
                {
                    importer.maxTextureSize = 1024;
                    dirty = true;
                }
                if (dirty) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Cubemap>(hdrPath);
        }

        private static Material CreateOrUpdateHdriSkyMat(string matName, Cubemap cube, float exposure, Color tint)
        {
            if (cube == null) return null;
            string path = $"{MatFolder}/{matName}.mat";
            Shader sh = Shader.Find("Skybox/Cubemap");
            if (sh == null) return null;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            mat.SetTexture("_Tex", cube);
            mat.SetFloat("_Exposure", exposure);
            mat.SetColor("_Tint", tint);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateAsphaltRoadMat()
        {
            Material mat = CreateOrLoadShaderMat("Mat_ModernRoad", "BikeRun/ModernRoad");
            string diffPath = "Assets/BikeRun/Environment/RoadPBR/asphalt_02_diff_1k.jpg";
            string norPath  = "Assets/BikeRun/Environment/RoadPBR/asphalt_02_nor_1k.jpg";

            var norImp = AssetImporter.GetAtPath(norPath) as TextureImporter;
            if (norImp != null && norImp.textureType != TextureImporterType.NormalMap)
            {
                norImp.textureType = TextureImporterType.NormalMap;
                norImp.SaveAndReimport();
            }

            Texture2D diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            Texture2D nor  = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
            if (diff != null) mat.SetTexture("_AsphaltMap", diff);
            if (nor != null)  mat.SetTexture("_AsphaltNormal", nor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadShaderMat(string matName, string shaderName)
        {
            string path = $"{MatFolder}/{matName}.mat";
            Shader sh = Shader.Find(shaderName);
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (sh != null && mat.shader != sh)
            {
                mat.shader = sh;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadOceanMat()
        {
            return CreateOrLoadShaderMat("Mat_TropicalOcean", "BikeRun/ModernWater");
        }

        private static VolumeProfile CreateOrUpdateModernVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
                AssetDatabase.DeleteAsset(VolumeProfilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            // Vivid Object Glow & Rich Non-Plastic Reflections while Road & Sky stay < 0.92 (ZERO Screen Glare!)
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.Neutral;
            AssetDatabase.AddObjectToAsset(tone, profile);

            // Threshold 0.94 + Intensity 0.85 lets Coins, Pickups, Weapons, Boosts & Gates (HDR emission 1.6..3.2x) radiate rich Arcade Neon Bloom while Road & Sky (<0.90) stay crisp & glare-free!
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.94f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.85f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.72f;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.16f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 12f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 18f;
            AssetDatabase.AddObjectToAsset(colorAdj, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void ForceReimportRestoredGlbTextures()
        {
            // Force glTFast to bind all PNG textures before importing every 3D Map & Vehicle GLB!
            string[] folders =
            {
                "Assets/BikeRun/Maps/Kenney_City",
                "Assets/BikeRun/Maps/Kenney_Platformer",
                "Assets/BikeRun/Maps/Kenney_Racing",
                "Assets/BikeRun/Maps/ProKit",
                "Assets/BikeRun/Maps/ProKit_V2",
                "Assets/BikeRun/Models/Vehicles",
                "Assets/BikeRun/Models/PbrProps"
            };
            AssetDatabase.Refresh();
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;

                string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
                foreach (string tg in texGuids)
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(tg), ImportAssetOptions.ForceUpdate);

                string[] allGuids = AssetDatabase.FindAssets("", new[] { folder });
                foreach (string g in allGuids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (p.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase) ||
                        p.EndsWith(".gltf", System.StringComparison.OrdinalIgnoreCase))
                    {
                        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                    }
                }
            }
        }

        private static void ConfigureGameUiSprites()
        {
            const string uiFolder = "Assets/BikeRun/Resources/GameUI";
            if (!AssetDatabase.IsValidFolder(uiFolder)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { uiFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(path);
                Vector4 targetBorder = Vector4.zero;
                if (fileName == "panel_carbon_steel" || fileName == "tutorial_focus_frame")
                    targetBorder = new Vector4(36f, 36f, 36f, 36f);
                else if (fileName.StartsWith("dock_card_") || fileName.StartsWith("stage_card_"))
                    targetBorder = new Vector4(28f, 28f, 28f, 28f);
                else if (fileName.StartsWith("panel_carbon_"))
                    targetBorder = new Vector4(42f, 42f, 42f, 42f);
                else if (fileName == "pill_currency_dark")
                    targetBorder = new Vector4(32f, 24f, 32f, 24f);
                else if (fileName.StartsWith("ribbon_champ_"))
                    targetBorder = new Vector4(64f, 32f, 64f, 32f);
                else if (fileName.StartsWith("btn_rectangle_"))
                    targetBorder = new Vector4(44f, 38f, 44f, 34f);
                else if (fileName.StartsWith("btn_square_"))
                    targetBorder = new Vector4(36f, 36f, 36f, 32f);

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }
                if ((importer.spriteBorder - targetBorder).sqrMagnitude > 0.1f)
                {
                    importer.spriteBorder = targetBorder;
                    dirty = true;
                }

                TextureImporterSettings tis = new TextureImporterSettings();
                importer.ReadTextureSettings(tis);
                if (tis.spriteMeshType != SpriteMeshType.FullRect)
                {
                    tis.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(tis);
                    dirty = true;
                }

                if (dirty)
                    importer.SaveAndReimport();
            }
        }

        private static void EnsureBicycleMeshReadable()
        {
            var importer = AssetImporter.GetAtPath(BicycleFbxPath) as ModelImporter;
            if (importer != null && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        private static void WireReal3DPbrRiderGear(BikeRunGameManager gm)
        {
            EnsureFolder(RiderGearMatFolder);

            // Configure Normal Maps in Resources/RiderGear as proper Unity NormalMap textures!
            EnsureNormalMapImporter("Assets/BikeRun/Resources/RiderGear/Michelle_Body_Normal.png");
            EnsureNormalMapImporter("Assets/BikeRun/Resources/RiderGear/CarbonSuit_Weave_Normal.png");

            gm.michelleJerseyAlbedos = new Texture2D[6];
            for (int i = 0; i < 6; i++)
                gm.michelleJerseyAlbedos[i] = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/BikeRun/Resources/RiderGear/Michelle_Jersey_{i}.png");
            gm.michelleBodyNormalMap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BikeRun/Resources/RiderGear/Michelle_Body_Normal.png");
            gm.carbonSuitWeaveAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BikeRun/Resources/RiderGear/CarbonSuit_Weave_Albedo.png");
            gm.carbonSuitWeaveNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BikeRun/Resources/RiderGear/CarbonSuit_Weave_Normal.png");

            // 1. 4 Real 3D PBR Helmets (AeroCyber, Khronos DamagedHelmet, Khronos SciFiHelmet, Royal 24K Crown)
            gm.riderHelmetPrefabs = LoadPrefabList(
                $"{RiderGearFolder}/Helmet1_AeroCyber.obj",
                $"{RiderGearFolder}/Helmet2_BattleVisor.obj",
                $"{RiderGearFolder}/Helmet3_CarbonEnduro.obj",
                $"{RiderGearFolder}/Helmet4_RoyalCrown.obj"
            );
            gm.riderHelmetMaterials = new[]
            {
                CreateOrUpdateRiderGearUrpMat("Mat_Helmet1_AeroCyber",
                    $"{RiderGearFolder}/Helmet1_Albedo.png", null, null, null,
                    Color.white, 0.55f, 0.78f, false),
                CreateOrUpdateRiderGearUrpMat("Mat_Helmet2_BattleVisor",
                    $"{RiderGearFolder}/Helmet2_Albedo.png", $"{RiderGearFolder}/Helmet2_Normal.png",
                    $"{RiderGearFolder}/Helmet2_MetSmooth.png", $"{RiderGearFolder}/Helmet2_Emissive.png",
                    Color.white, 0.85f, 0.82f, false),
                CreateOrUpdateRiderGearUrpMat("Mat_Helmet3_CarbonEnduro",
                    $"{RiderGearFolder}/Helmet3_Albedo.png", $"{RiderGearFolder}/Helmet3_Normal.png",
                    $"{RiderGearFolder}/Helmet3_MetSmooth.png", null,
                    Color.white, 0.78f, 0.80f, false),
                CreateOrUpdateRiderGearUrpMat("Mat_Helmet4_RoyalCrown",
                    $"{RiderGearFolder}/Helmet4_Albedo.png", null, null, null,
                    new Color(1.00f, 0.90f, 0.55f), 0.92f, 0.88f, false)
            };

            // 2. 3 Real 3D Sport Sunglasses & Cyber Goggles
            gm.riderVisorPrefabs = LoadPrefabList(
                $"{RiderGearFolder}/Visor1_SportShield.obj",
                $"{RiderGearFolder}/Visor2_CyberGoggles.obj",
                $"{RiderGearFolder}/Visor3_GoldShades.obj"
            );
            gm.riderVisorMaterials = new[]
            {
                CreateOrUpdateRiderGearUrpMat("Mat_Visor1_SportShield",
                    $"{RiderGearFolder}/Visor1_Albedo.png", null, null, null,
                    Color.white, 0.65f, 0.88f, false),
                CreateOrUpdateRiderGearUrpMat("Mat_Visor2_CyberGoggles",
                    $"{RiderGearFolder}/Visor2_Albedo.png", null, null, $"{RiderGearFolder}/Visor2_Emissive.png",
                    Color.white, 0.72f, 0.90f, false),
                CreateOrUpdateRiderGearUrpMat("Mat_Visor3_GoldShades",
                    $"{RiderGearFolder}/Visor3_Albedo.png", null, null, null,
                    new Color(1.00f, 0.92f, 0.62f), 0.90f, 0.90f, false)
            };

            // 3. 3 Real 3D PBR Backpacks (Berk Gedik Leather/Canvas PBR Backpack, Twin Photoscanned NOS Cylinders, Cybertrax Metallic Wings)
            gm.riderBackpackPrefabs = LoadPrefabList(
                $"{RiderGearFolder}/Backpack1_SurvivalPbr.obj",
                $"{RiderGearFolder}/Backpack2_TwinNosTanks.obj",
                $"{RiderGearFolder}/Backpack3_CyberWings.obj"
            );
            gm.riderBackpackMaterials = new[]
            {
                CreateOrUpdateRiderGearUrpMat("Mat_Backpack1_SurvivalPbr",
                    $"{RiderGearFolder}/Backpack1_Albedo.png", $"{RiderGearFolder}/Backpack1_Normal.png",
                    $"{RiderGearFolder}/Backpack1_MetSmooth.png", null,
                    Color.white, 0.20f, 0.52f, false),
                CreateOrUpdateRiderGearUrpMat("Mat_Backpack2_TwinNosTanks",
                    $"{RiderGearFolder}/Backpack2_Albedo.png", $"{RiderGearFolder}/Backpack2_Normal.png",
                    $"{RiderGearFolder}/Backpack2_MetSmooth.png", null,
                    Color.white, 0.75f, 0.78f, false),
                CreateOrUpdateRiderGearUrpMat("Mat_Backpack3_CyberWings",
                    $"{RiderGearFolder}/Backpack3_Albedo.png", null, null, null,
                    new Color(1.00f, 0.88f, 0.56f), 0.88f, 0.86f, true)
            };
        }

        private static void EnsureNormalMapImporter(string texPath)
        {
            if (string.IsNullOrEmpty(texPath) || !File.Exists(texPath)) return;
            var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.SaveAndReimport();
            }
        }

        private static Material CreateOrUpdateRiderGearUrpMat(
            string matName,
            string albedoPath,
            string normalPath,
            string metSmoothPath,
            string emissivePath,
            Color baseTint,
            float fallbackMetallic,
            float fallbackSmoothness,
            bool alphaClipCutout)
        {
            string path = $"{RiderGearMatFolder}/{matName}.mat";
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }

            EnsureNormalMapImporter(normalPath);

            Texture2D alb = !string.IsNullOrEmpty(albedoPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath) : null;
            Texture2D nrm = !string.IsNullOrEmpty(normalPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;
            Texture2D ms  = !string.IsNullOrEmpty(metSmoothPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(metSmoothPath) : null;
            Texture2D emi = !string.IsNullOrEmpty(emissivePath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(emissivePath) : null;

            mat.SetColor("_BaseColor", baseTint);
            mat.SetFloat("_Cull", alphaClipCutout ? 0f : 2f); // Render both sides on Cybertrax metallic wing blades!
            if (alphaClipCutout)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.28f);
                mat.EnableKeyword("_ALPHATEST_ON");
            }
            else
            {
                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
            }

            if (alb != null)
                mat.SetTexture("_BaseMap", alb);

            if (ms != null)
            {
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_Smoothness", 1.0f);
                mat.SetFloat("_Metallic", 1.0f);
            }
            else
            {
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetTexture("_MetallicGlossMap", null);
                mat.SetFloat("_Metallic", fallbackMetallic);
                mat.SetFloat("_Smoothness", fallbackSmoothness);
            }

            if (nrm != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", nrm);
                mat.SetFloat("_BumpScale", 1.0f);
            }
            else
            {
                mat.DisableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", null);
            }

            if (emi != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", emi);
                mat.SetColor("_EmissionColor", Color.white * 1.35f);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", null);
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);
        private static GameObject LoadPrefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private static GameObject[] LoadPrefabList(params string[] paths)
        {
            var list = new List<GameObject>();
            foreach (string p in paths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null) list.Add(go);
            }
            return list.ToArray();
        }

        private static void RegisterGameSceneFirst()
        {
            // Keep ONLY BikeRun_Game.unity enabled in Build Settings so unused old BMX_* scenes don't bloat APK to 1.1 GB!
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(GameScenePath, true)
            };
        }

        public static void EnsureLatestSceneBeforePlayerBuild()
        {
            if (SessionState.GetBool(SessionKey, false) && File.Exists(GameScenePath))
                return;
            SessionState.SetBool(SessionKey, true);
            BuildAndOpenSceneInternal(enterPlayMode: false);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }

    public sealed class BikeRunPrebuildSceneSync : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            BikeRunSceneBuilder.EnsureLatestSceneBeforePlayerBuild();
        }
    }
}
#endif
