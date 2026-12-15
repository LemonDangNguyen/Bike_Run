using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    public struct RampFeature
    {
        public float StartZ;
        public float PeakZ;
        public float EndZ;
        public float Height;
        public bool IsMegaJump;
    }

    /// <summary>
    /// Curved 3D Spline Track & Multi-Terrain Map Builder (based on SebLague/Path-Creator RoadMeshCreator
    /// & Catmull-Rom spline geometry) supporting all 6 Real 3D Biomes + tactical obstacles & terrain zones!
    /// </summary>
    public class BikeRunTrackGenerator : MonoBehaviour
    {
        [Header("BicycleSystem Base Materials")]
        public Material matTileGround;
        public Material matTileGroundAlt;
        public Material matConcrete;
        public Material matConcreteAlt;
        public Material matBorder;
        public Material matWood;
        public Material matBuilding1;
        public Material matBuilding2;
        public Material matBuilding3;
        public Material matRoofTiles;
        public Material matTubes;
        public Material matMetallic;

        [Header("Modern Custom URP Shaders (Wired by BikeRunSceneBuilder)")]
        public Material matModernRoadTemplate;
        public Material matPbrMetallicTemplate;

        [Header("Poly Haven CC0 Biome PBR Materials")]
        public Material matForestGravel;
        public Material matDesertSand;
        public Material matDesertSandstone;
        public Material matSnowRoad;
        public Material matSnowGround;
        public Material matBeachSand;
        public Material matOceanWater;

        [Header("Kenney CC0 3D Map Models")]
        public GameObject prefabFinishArch;
        public GameObject prefabRaceTents;
        public GameObject prefabCampTents;
        public GameObject prefabKenneyForest;
        public GameObject[] prefabCityBuildings;
        public GameObject prefabLightPosts;
        public GameObject prefabFountain;
        public GameObject[] prefabParkTrees;
        public GameObject prefabCoin;
        public GameObject prefabFlag;
        public GameObject prefabCloud;
        public GameObject prefabGrass;

        [Header("Poly Haven CC0 3D Biome Props")]
        public GameObject prefabDesertBoulder;
        public GameObject prefabQuiverTree;
        public GameObject prefabCoastRock;
        public GameObject prefabForestBoulder;
        public GameObject prefabPineSapling;
        public GameObject prefabFern;

        [Header("ProKit CC0 Real 3D Architecture, Stadiums, Cliffs & Boats")]
        public GameObject[] prefabSkyscrapers;
        public GameObject[] prefabGrandstands;
        public GameObject prefabOverheadGantry;
        public GameObject prefabOverheadRound;
        public GameObject[] prefabBannerTowers;
        public GameObject prefabBillboard;
        public GameObject[] prefabRacingBarriers;
        public GameObject prefabModernStreetlight;
        public GameObject[] prefabCliffRocks;
        public GameObject[] prefabPineTrees;
        public GameObject[] prefabCacti;
        public GameObject[] prefabBoats;
        public GameObject prefabSmashBarrel;

        [Header("6 Brand-New 3D Worlds (Pirate, Castle, Industrial, Coaster, Haunted, Lunar Spaceport)")]
        public GameObject[] prefabPirateShips;
        public GameObject[] prefabPalmTrees;
        public GameObject[] prefabPirateFortTowers;
        public GameObject prefabPirateCannon;
        public GameObject prefabPirateFlag;
        public GameObject[] prefabCastleTowers;
        public GameObject[] prefabCastleSiege;
        public GameObject prefabCastleBanner;
        public GameObject prefabCastleGate;
        public GameObject[] prefabIndustrialBuildings;
        public GameObject[] prefabIndustrialChimneys;
        public GameObject[] prefabCoasterLoops;
        public GameObject[] prefabGraveyardCrypts;
        public GameObject prefabGraveyardTree;
        public GameObject[] prefabGraveyardPumpkins;
        public GameObject[] prefabStoneColumns;
        public GameObject prefabGraveyardFence;
        public GameObject[] prefabSpaceHangars;
        public GameObject[] prefabSpaceProps;
        public GameObject prefabSpaceCrystal;
        public GameObject prefabSpaceCrater;

        [Header("ProKit V2 Textured 3D World Packs (Skate, Forest, Canyon, Arctic, Medieval, Factory, Space)")]
        public GameObject[] prefabSkateParks;
        public GameObject[] prefabUrbanTrees;
        public GameObject[] prefabUrbanTrucks;
        public GameObject[] prefabForestCabins;
        public GameObject[] prefabCanyonRocks;
        public GameObject prefabNaturalRockArch;
        public GameObject[] prefabSnowTrees;
        public GameObject[] prefabSnowRocks;
        public GameObject[] prefabWinterProps;
        public GameObject[] prefabMedievalTown;
        public GameObject[] prefabFactoryMachines;
        public GameObject prefabSpaceArch;

        [Header("Photoscanned 1K PBR 3D Gameplay Items, Weapons & Motorsport Obstacles")]
        public GameObject prefabPbrSledgehammer;
        public GameObject prefabPbrShield;
        public GameObject prefabPbrJerrycan;
        public GameObject prefabPbrAmmoBox;
        public GameObject prefabPbrRoadBarrier;
        public GameObject[] prefabPbrBarrels;
        public GameObject prefabPbrWoodenCrate;
        public GameObject prefabPbrOldTyre;

        [Header("Track Dimensions")]
        public float trackWidth = 15.6f;
        public float trackLength = 820f;
        public float finishZ = 788f;

        private struct PrefabBoundsInfo
        {
            public Vector3 Size;
            public Vector3 BottomCenterOffset;
            public Vector3 CenterOffset;
        }

        private readonly BikeRunSplineTrack _spline = new BikeRunSplineTrack();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<BikeRunCoin> _coins = new List<BikeRunCoin>();
        private readonly List<BikeRunBoostPad> _boostPads = new List<BikeRunBoostPad>();
        private readonly Dictionary<GameObject, PrefabBoundsInfo> _prefabBounds = new Dictionary<GameObject, PrefabBoundsInfo>();

        private Material _coinMat;
        private Material _coinInnerMat;
        private Material _chromeSteelMat;
        private Material _gunmetalMat;
        private BikeRunBiome _activeBiome;
        private Material _lunarGroundMat;
        private Material _hauntedGroundMat;
        private Material _boostMat;
        private Material _hazardMat;
        private Material _obstacleMat;
        private Material _checkpointMat;
        private Material _finishArchMat;
        private Material _startLineMat;
        private Material _forestGroundMat;
        private Material _skyRingMat;
        private Material _crateMat;
        private Material _magnetMat;
        private Material _shieldMat;
        private Material _turboOrbMat;
        private Material _neonCyanMat;
        private Material _neonMagentaMat;
        private Material _neonGoldGlowMat;
        private Material _neonEmeraldGlowMat;
        private Material _neonAmberGlowMat;
        private Material _neonVioletGlowMat;
        private Material _holoBeamCyanMat;
        private Material _holoBeamGoldMat;
        private Material _holoBeamAmberMat;
        private Material _holoBeamEmeraldMat;
        private Material _holoBeamVioletMat;
        private static Mesh _sharedBeamConeMesh;
        private Material _bridgeRedMat;
        private Material _iceCrystalMat;
        private Material _chevronMat;
        private ParticleSystem _finishFireworks;
        private ParticleSystem _snowParticles;

        public BikeRunSplineTrack Spline => _spline;
        public IReadOnlyList<RampFeature> Ramps => _spline.Ramps;
        public IReadOnlyList<BikeRunCoin> Coins => _coins;
        public float FinishDistance => _spline.FinishDistance;
        public float FinishZ => _spline.FinishDistance;
        public float HalfTrackWidth => trackWidth * 0.5f;

        public void BuildTrack(BikeRunLevelData level)
        {
            ClearTrack();
            _activeBiome = level.Biome;
            EnsureAccentMaterials();

            trackLength = level.TrackLength;
            _spline.Generate(level, spacing: 1.8f);
            finishZ = _spline.FinishDistance;

            BuildCurvedRoadAndCurbs(level);
            BuildStartAndFinishStructures(level);
            BuildCheckpoints(level);
            BuildBiomeEnvironment(level);
            BuildSignatureSetPiecesAndLandmarks(level);
            BuildSkyClouds(level);
            BuildCoinsBoostsAndHazards(level);

            if (level.HasSnowfall)
                BuildSnowfallVfx();
        }

        public void ClearTrack()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            _spawned.Clear();
            _coins.Clear();
            _boostPads.Clear();
            _finishFireworks = null;
            _snowParticles = null;
        }

        public void TriggerFinishCelebration()
        {
            if (_finishFireworks != null)
                _finishFireworks.Play();
        }

        public void TriggerFinishCelebrationAt(Vector3 worldPos, Vector3 forwardDir)
        {
            if (_finishFireworks == null) return;
            _finishFireworks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Vector3 fwd = forwardDir.sqrMagnitude > 0.01f ? forwardDir.normalized : Vector3.forward;
            _finishFireworks.transform.position = worldPos + Vector3.up * 6.5f + fwd * 3.0f;
            _finishFireworks.Play();
        }

        /// <summary>
        /// Mid-Race Climax Event: Drops a glittering Mega-Gold Jackpot Ribbon (3x value giant coins) + Instant Turbo Core ahead!
        /// </summary>
        public void SpawnMidRaceGoldAirDrop(float startDistance, float currentPlayerLat)
        {
            EnsureAccentMaterials();
            float maxLane = trackWidth * 0.5f - 2.3f;
            float dropLane = Mathf.Clamp(-currentPlayerLat * 0.55f, -maxLane * 0.65f, maxLane * 0.65f);
            if (Mathf.Abs(dropLane - currentPlayerLat) < 1.5f)
                dropLane = currentPlayerLat >= 0f ? -maxLane * 0.5f : maxLane * 0.5f;

            for (int i = 0; i < 8; i++)
            {
                float d = Mathf.Min(finishZ - 14f, startDistance + i * 4.0f);
                Vector3 pos = _spline.GetWorldPoint(d, dropLane, 1.18f);
                SpawnCoin(pos);
                var megaCoin = _coins[_coins.Count - 1];
                megaCoin.coinValue = 8; // 4X Mega Gold Supply Drop!
                megaCoin.transform.localScale = Vector3.one * 1.62f;
            }

            float orbDist = Mathf.Min(finishZ - 12f, startDistance + 33f);
            SpawnPowerupOrb(orbDist, dropLane, BikeRunPowerupType.TurboOrb);
        }

        private void LateUpdate()
        {
            if (_snowParticles != null && Camera.main != null)
            {
                Transform ct = Camera.main.transform;
                _snowParticles.transform.position = ct.position + ct.forward * 18f + Vector3.up * 13f;
            }
        }

        public TrackSample SampleTrack(float distance) => _spline.SampleAtDistance(distance);
        public float SampleHeight(float distance) => _spline.SampleAtDistance(distance).Position.y;
        public float SampleSlopePitchDeg(float distance) => _spline.SampleAtDistance(distance).SlopePitchDeg;

        private Material _runtimeRoadMat;

        private Material GetRoadMaterial(BikeRunBiome biome)
        {
            if (_runtimeRoadMat == null)
            {
                if (matModernRoadTemplate != null)
                    _runtimeRoadMat = new Material(matModernRoadTemplate);
                else
                {
                    Shader roadSh = Shader.Find("BikeRun/ModernRoad");
                    if (roadSh != null) _runtimeRoadMat = new Material(roadSh);
                }
            }

            if (_runtimeRoadMat != null)
            {
                switch (biome)
                {
                    case BikeRunBiome.MountainPineForest:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.42f, 0.36f, 0.30f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.36f, 0.44f, 0.50f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.82f, 0.50f, 0.14f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.86f, 0.86f, 0.84f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.88f, 0.80f, 0.46f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.48f, 0.64f, 0.74f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.20f);
                        break;
                    case BikeRunBiome.DesertCanyonRally:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.45f, 0.37f, 0.31f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.46f, 0.40f, 0.38f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.84f, 0.34f, 0.14f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.88f, 0.84f, 0.70f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.88f, 0.78f, 0.34f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.72f, 0.58f, 0.42f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.24f);
                        break;
                    case BikeRunBiome.SnowyAlpinePeak:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.38f, 0.44f, 0.52f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.40f, 0.48f, 0.60f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.14f, 0.64f, 0.86f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.84f, 0.87f, 0.90f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.82f, 0.86f, 0.90f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.56f, 0.70f, 0.84f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.36f);
                        break;
                    case BikeRunBiome.TropicalCoastalCliff:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.38f, 0.40f, 0.44f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.38f, 0.48f, 0.58f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.84f, 0.22f, 0.20f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.88f, 0.88f, 0.90f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.88f, 0.86f, 0.78f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.46f, 0.68f, 0.82f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.28f);
                        break;
                    case BikeRunBiome.PirateIslandLagoon:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.46f, 0.40f, 0.32f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.38f, 0.50f, 0.58f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.76f, 0.44f, 0.16f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.90f, 0.86f, 0.72f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.92f, 0.82f, 0.42f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.42f, 0.72f, 0.84f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.30f);
                        break;
                    case BikeRunBiome.MedievalCastleKingdom:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.38f, 0.37f, 0.39f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.40f, 0.42f, 0.48f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.78f, 0.18f, 0.20f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.86f, 0.78f, 0.46f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.88f, 0.80f, 0.44f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.52f, 0.62f, 0.76f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.22f);
                        break;
                    case BikeRunBiome.IndustrialFoundryDock:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.32f, 0.31f, 0.33f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.44f, 0.36f, 0.34f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.92f, 0.52f, 0.10f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.24f, 0.24f, 0.26f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.94f, 0.68f, 0.18f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.74f, 0.48f, 0.34f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.34f);
                        break;
                    case BikeRunBiome.CarnivalCoasterPark:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.35f, 0.34f, 0.44f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.44f, 0.38f, 0.54f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.92f, 0.22f, 0.52f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.96f, 0.84f, 0.24f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.32f, 0.88f, 0.96f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.72f, 0.52f, 0.74f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.32f);
                        break;
                    case BikeRunBiome.HauntedGraveyardHollow:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.26f, 0.25f, 0.32f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.30f, 0.28f, 0.44f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.56f, 0.26f, 0.82f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.26f, 0.76f, 0.54f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.38f, 0.86f, 0.62f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.44f, 0.38f, 0.68f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.36f);
                        break;
                    case BikeRunBiome.LunarSpaceStation:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.28f, 0.33f, 0.44f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.28f, 0.42f, 0.62f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.12f, 0.84f, 0.96f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.82f, 0.88f, 0.96f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.18f, 0.90f, 1.00f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.36f, 0.68f, 0.94f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.42f);
                        break;
                    case BikeRunBiome.GoldenRooftopSkypark:
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.32f, 0.34f, 0.42f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.40f, 0.38f, 0.52f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.86f, 0.20f, 0.60f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.12f, 0.78f, 0.88f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.24f, 0.84f, 0.90f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.70f, 0.50f, 0.64f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.38f);
                        break;
                    default:
                        // Chapter 1 Skate City: Eye-Comfortable Matte-Satin Asphalt!
                        _runtimeRoadMat.SetColor("_RoadColor", new Color(0.36f, 0.38f, 0.42f));
                        _runtimeRoadMat.SetColor("_AmbientFillColor", new Color(0.38f, 0.44f, 0.54f));
                        _runtimeRoadMat.SetColor("_CurbColorA", new Color(0.84f, 0.22f, 0.18f));
                        _runtimeRoadMat.SetColor("_CurbColorB", new Color(0.86f, 0.87f, 0.89f));
                        _runtimeRoadMat.SetColor("_LineColor", new Color(0.86f, 0.84f, 0.74f));
                        _runtimeRoadMat.SetColor("_SkyReflectColor", new Color(0.52f, 0.64f, 0.78f));
                        _runtimeRoadMat.SetFloat("_Wetness", 0.28f);
                        break;
                }
                return _runtimeRoadMat;
            }

            return matConcrete != null ? matConcrete : matTileGround;
        }

        private Material GetCurbMaterial(BikeRunBiome biome)
        {
            switch (biome)
            {
                case BikeRunBiome.MountainPineForest:
                case BikeRunBiome.PirateIslandLagoon:
                case BikeRunBiome.TropicalCoastalCliff:
                    return matWood != null ? matWood : matBorder;
                case BikeRunBiome.DesertCanyonRally:
                case BikeRunBiome.MedievalCastleKingdom:
                    return matDesertSandstone != null ? matDesertSandstone : matWood;
                case BikeRunBiome.SnowyAlpinePeak:
                    return matSnowGround != null ? matSnowGround : matConcrete;
                case BikeRunBiome.GoldenRooftopSkypark:
                case BikeRunBiome.IndustrialFoundryDock:
                case BikeRunBiome.CarnivalCoasterPark:
                case BikeRunBiome.LunarSpaceStation:
                    return matMetallic != null ? matMetallic : matBorder;
                default:
                    return matBorder != null ? matBorder : matWood;
            }
        }

        private Material GetGroundFloorMaterial(BikeRunBiome biome)
        {
            switch (biome)
            {
                case BikeRunBiome.MountainPineForest:
                case BikeRunBiome.MedievalCastleKingdom:
                case BikeRunBiome.CarnivalCoasterPark:
                    return _forestGroundMat;
                case BikeRunBiome.DesertCanyonRally:
                    return matDesertSand != null ? matDesertSand : matWood;
                case BikeRunBiome.SnowyAlpinePeak:
                    return matSnowGround != null ? matSnowGround : matTileGroundAlt;
                case BikeRunBiome.TropicalCoastalCliff:
                case BikeRunBiome.PirateIslandLagoon:
                    return matOceanWater;
                case BikeRunBiome.HauntedGraveyardHollow:
                    return _hauntedGroundMat != null ? _hauntedGroundMat : _forestGroundMat;
                case BikeRunBiome.LunarSpaceStation:
                    return _lunarGroundMat != null ? _lunarGroundMat : matConcreteAlt;
                case BikeRunBiome.GoldenRooftopSkypark:
                case BikeRunBiome.IndustrialFoundryDock:
                    return matConcreteAlt != null ? matConcreteAlt : matConcrete;
                default:
                    return matConcreteAlt != null ? matConcreteAlt : (matTileGroundAlt != null ? matTileGroundAlt : matTileGround);
            }
        }

        /// <summary>
        /// Sweeps a smooth banked 3D curved road mesh along the spline (SebLague RoadMeshCreator pattern).
        /// </summary>
        private void BuildCurvedRoadAndCurbs(BikeRunLevelData level)
        {
            var samples = _spline.Samples;
            int n = samples.Count;
            if (n < 2) return;

            float halfW = trackWidth * 0.5f;
            float thickness = level.Biome == BikeRunBiome.GoldenRooftopSkypark ? 3.5f : 2.8f;

            var verts = new List<Vector3>(n * 4);
            var uvs = new List<Vector2>(n * 4);
            var tris = new List<int>(n * 18);

            Vector3 minBounds = samples[0].Position;
            Vector3 maxBounds = samples[0].Position;

            for (int i = 0; i < n; i++)
            {
                TrackSample s = samples[i];
                minBounds = Vector3.Min(minBounds, s.Position);
                maxBounds = Vector3.Max(maxBounds, s.Position);

                Vector3 topL = s.Position - s.Right * halfW;
                Vector3 topR = s.Position + s.Right * halfW;
                Vector3 botL = topL - s.Up * thickness;
                Vector3 botR = topR - s.Up * thickness;

                verts.Add(topL);
                verts.Add(topR);
                verts.Add(botL);
                verts.Add(botR);

                // Normalized UV: x = 0..1 across track width, y = exact meters along track (for BikeRun/ModernRoad!)
                float v = s.Distance;
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));

                if (i < n - 1)
                {
                    int b = i * 4;
                    int nx = (i + 1) * 4;
                    tris.Add(b + 0); tris.Add(nx + 0); tris.Add(nx + 1);
                    tris.Add(b + 0); tris.Add(nx + 1); tris.Add(b + 1);
                    tris.Add(b + 2); tris.Add(nx + 2); tris.Add(nx + 0);
                    tris.Add(b + 2); tris.Add(nx + 0); tris.Add(b + 0);
                    tris.Add(b + 1); tris.Add(nx + 1); tris.Add(nx + 3);
                    tris.Add(b + 1); tris.Add(nx + 3); tris.Add(b + 3);
                }
            }

            Mesh roadMesh = new Mesh { name = "BikeRun_CurvedRoadMesh" };
            if (verts.Count > 65000) roadMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            roadMesh.SetVertices(verts);
            roadMesh.SetUVs(0, uvs);
            roadMesh.SetTriangles(tris, 0);
            roadMesh.RecalculateNormals();
            roadMesh.RecalculateBounds();

            var roadGo = new GameObject("Track_CurvedRoadDeck");
            roadGo.transform.SetParent(transform, false);
            roadGo.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            roadGo.AddComponent<MeshRenderer>().sharedMaterial = GetRoadMaterial(level.Biome);
            _spawned.Add(roadGo);

            // Curved Left & Right Visual Curbs (NO snag-prone MeshCollider wall — smooth mathematical Soft-Boundary handles wall gliding with zero sticking!)
            Material curbMat = GetCurbMaterial(level.Biome);
            BuildCurvedCurbRibbon(-halfW - 0.55f, 1.1f, 0.85f, curbMat, "Track_CurbLeft", addGuardCollider: false);
            BuildCurvedCurbRibbon(halfW + 0.55f, 1.1f, 0.85f, curbMat, "Track_CurbRight", addGuardCollider: false);

            // Curved Ramp Visual Strips
            BuildCurvedRampStrips(level.Biome);

            // Wide ground / valley / ocean plane spanning the entire curved track bounding box!
            float floorY = level.Biome == BikeRunBiome.GoldenRooftopSkypark ? (minBounds.y - 24f) : (level.HasOceanWater ? (minBounds.y - 5.5f) : (minBounds.y - 3.6f));
            Vector3 centerXZ = (minBounds + maxBounds) * 0.5f;
            Vector3 span = maxBounds - minBounds;
            var plaza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plaza.name = level.HasOceanWater ? "Ocean_WaterPlane" : "Biome_GroundPlane";
            plaza.transform.SetParent(transform, false);
            plaza.transform.position = new Vector3(centerXZ.x, floorY, centerXZ.z);
            plaza.transform.localScale = new Vector3(span.x + 420f, 1f, span.z + 420f);
            plaza.GetComponent<MeshRenderer>().sharedMaterial = GetGroundFloorMaterial(level.Biome);
            DestroyCollider(plaza);
            _spawned.Add(plaza);
        }

        private void BuildCurvedCurbRibbon(float lateralCenter, float width, float height, Material mat, string goName, bool addGuardCollider = false)
        {
            var samples = _spline.Samples;
            int n = samples.Count;
            float hw = width * 0.5f;
            var verts = new List<Vector3>(n * 4);
            var uvs = new List<Vector2>(n * 4);
            var tris = new List<int>(n * 18);

            for (int i = 0; i < n; i++)
            {
                TrackSample s = samples[i];
                Vector3 c = s.Position + s.Right * lateralCenter;
                verts.Add(c - s.Right * hw + s.Up * height);
                verts.Add(c + s.Right * hw + s.Up * height);
                verts.Add(c - s.Right * hw - s.Up * 1.4f);
                verts.Add(c + s.Right * hw - s.Up * 1.4f);

                float v = s.Distance * 0.25f;
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(0.5f, v));
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(0.5f, v));

                if (i < n - 1)
                {
                    int b = i * 4;
                    int nx = (i + 1) * 4;
                    tris.Add(b + 0); tris.Add(nx + 0); tris.Add(nx + 1);
                    tris.Add(b + 0); tris.Add(nx + 1); tris.Add(b + 1);
                    tris.Add(b + 2); tris.Add(nx + 2); tris.Add(nx + 0);
                    tris.Add(b + 2); tris.Add(nx + 0); tris.Add(b + 0);
                    tris.Add(b + 1); tris.Add(nx + 1); tris.Add(nx + 3);
                    tris.Add(b + 1); tris.Add(nx + 3); tris.Add(b + 3);
                }
            }

            Mesh m = new Mesh { name = goName };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();

            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;

            if (addGuardCollider)
            {
                // Smooth invisible taller guardrail mesh (2.8m tall) with zero friction so scraping a turn glides cleanly!
                var colVerts = new List<Vector3>(n * 2);
                var colTris = new List<int>(n * 6);
                float innerSide = lateralCenter < 0f ? (lateralCenter + hw) : (lateralCenter - hw);
                bool flip = lateralCenter > 0f;
                for (int i = 0; i < n; i++)
                {
                    TrackSample s = samples[i];
                    Vector3 baseP = s.Position + s.Right * innerSide;
                    colVerts.Add(baseP - s.Up * 0.5f);
                    colVerts.Add(baseP + s.Up * 3.0f);
                    if (i < n - 1)
                    {
                        int b = i * 2;
                        if (!flip)
                        {
                            colTris.Add(b + 0); colTris.Add(b + 1); colTris.Add(b + 3);
                            colTris.Add(b + 0); colTris.Add(b + 3); colTris.Add(b + 2);
                        }
                        else
                        {
                            colTris.Add(b + 0); colTris.Add(b + 3); colTris.Add(b + 1);
                            colTris.Add(b + 0); colTris.Add(b + 2); colTris.Add(b + 3);
                        }
                    }
                }
                Mesh colMesh = new Mesh { name = goName + "_GuardCol" };
                colMesh.SetVertices(colVerts);
                colMesh.SetTriangles(colTris, 0);
                colMesh.RecalculateNormals();

                var guardGo = new GameObject(goName + "_GuardWall");
                guardGo.transform.SetParent(go.transform, false);
                var mc = guardGo.AddComponent<MeshCollider>();
                mc.sharedMesh = colMesh;
                var slick = new PhysicsMaterial("GuardSlick")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    bounciness = 0.05f,
                    frictionCombine = PhysicsMaterialCombine.Minimum
                };
                mc.sharedMaterial = slick;
            }

            _spawned.Add(go);
        }

        private void BuildCurvedRampStrips(BikeRunBiome biome)
        {
            Material rampMat = biome == BikeRunBiome.DesertCanyonRally
                ? (matDesertSandstone != null ? matDesertSandstone : matWood)
                : (biome == BikeRunBiome.SnowyAlpinePeak
                    ? (matSnowGround != null ? matSnowGround : matBorder)
                    : (matWood != null ? matWood : matBorder));
            if (rampMat == null) return;

            float stripHalfW = trackWidth * 0.44f;
            var ramps = _spline.Ramps;
            for (int rIdx = 0; rIdx < ramps.Count; rIdx++)
            {
                RampFeature r = ramps[rIdx];
                int segs = 12;
                var verts = new List<Vector3>((segs + 1) * 2);
                var uvs = new List<Vector2>((segs + 1) * 2);
                var tris = new List<int>(segs * 6);

                for (int i = 0; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    float dist = Mathf.Lerp(r.StartZ, r.PeakZ, t);
                    TrackSample s = _spline.SampleAtDistance(dist);
                    Vector3 center = s.Position + s.Up * 0.045f;
                    verts.Add(center - s.Right * stripHalfW);
                    verts.Add(center + s.Right * stripHalfW);
                    uvs.Add(new Vector2(0f, t * 3f));
                    uvs.Add(new Vector2(2f, t * 3f));

                    if (i < segs)
                    {
                        int b = i * 2;
                        tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 3);
                        tris.Add(b + 0); tris.Add(b + 3); tris.Add(b + 1);
                    }
                }

                Mesh m = new Mesh { name = $"CurvedRampStrip_{rIdx}" };
                m.SetVertices(verts);
                m.SetUVs(0, uvs);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();

                var go = new GameObject($"RampSurface_{rIdx}");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = rampMat;
                _spawned.Add(go);
            }
        }

        private void BuildStartAndFinishStructures(BikeRunLevelData level)
        {
            BuildTrackGateAtDistance(3.5f, "StartGate", matTubes != null ? matTubes : matMetallic, _startLineMat, 1.4f);

            TrackSample fin = _spline.SampleAtDistance(finishZ);
            // Finishless Elimination Survival Mode has NO finish gate and NO finish flags on the road!
            if (level.Mode != RaceStageMode.Elimination)
            {
                BuildTrackGateAtDistance(finishZ, "FinishGate", matMetallic != null ? matMetallic : matConcrete, _finishArchMat, 2.2f);
                if (prefabFlag != null)
                {
                    float halfW = trackWidth * 0.5f + 1.5f;
                    SpawnScaledProp(prefabFlag, fin.Position - fin.Right * halfW, 6.5f, Quaternion.LookRotation(fin.Forward).eulerAngles.y);
                    SpawnScaledProp(prefabFlag, fin.Position + fin.Right * halfW, 6.5f, Quaternion.LookRotation(-fin.Forward).eulerAngles.y);
                }
            }

            // Finish / Survival Victory Fireworks (repositioned above player in Finishless Elimination!)
            var fwGo = new GameObject("FinishFireworks");
            fwGo.transform.SetParent(transform, false);
            fwGo.transform.position = fin.Position + fin.Up * 7.5f + fin.Forward * 1f;
            _finishFireworks = fwGo.AddComponent<ParticleSystem>();
            _finishFireworks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _finishFireworks.main;
            main.playOnAwake = false;
            main.duration = 2.5f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
            main.gravityModifier = 0.85f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.82f, 0.2f), new Color(0.2f, 0.85f, 1f));
            var em = _finishFireworks.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 95), new ParticleSystem.Burst(0.45f, 75) });
            var shape = _finishFireworks.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 2.5f;
            var pr = fwGo.GetComponent<ParticleSystemRenderer>();
            Shader ps = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (ps != null)
            {
                Texture2D dot = BikeRunBikeController.CreateSoftDotTexture(64);
                var mat = new Material(ps);
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BaseMap", dot);
                mat.mainTexture = dot;
                pr.sharedMaterial = mat;
            }
            _spawned.Add(fwGo);
        }

        private void BuildCheckpoints(BikeRunLevelData level)
        {
            if (level.Mode == RaceStageMode.Elimination)
            {
                // In Finishless Elimination, place Nitro Split Sector Gates every 460m instead of finish-percentage checkpoints!
                int cpIdx = 1;
                for (float dist = 460f; dist < finishZ - 180f; dist += 460f)
                {
                    BuildTrackGateAtDistance(dist, $"CheckpointGate_{cpIdx}",
                        matTubes != null ? matTubes : matMetallic, _checkpointMat, 1.2f);
                    TrackSample s = _spline.SampleAtDistance(dist);
                    var cpGo = new GameObject($"CheckpointTrigger_{cpIdx}");
                    cpGo.transform.SetParent(transform, false);
                    cpGo.transform.position = s.Position;
                    var cp = cpGo.AddComponent<BikeRunCheckpointGate>();
                    cp.checkpointIndex = cpIdx;
                    cp.distanceAlongTrack = dist;
                    _spawned.Add(cpGo);
                    cpIdx++;
                }
                return;
            }

            // Place 3 glowing Checkpoint Split Gates at 25%, 50%, and 75% along the long track!
            float[] fracs = { 0.25f, 0.50f, 0.75f };
            for (int i = 0; i < fracs.Length; i++)
            {
                float dist = finishZ * fracs[i];
                BuildTrackGateAtDistance(dist, $"CheckpointGate_{i + 1}",
                    matTubes != null ? matTubes : matMetallic, _checkpointMat, 1.2f);

                TrackSample s = _spline.SampleAtDistance(dist);
                var cpGo = new GameObject($"CheckpointTrigger_{i + 1}");
                cpGo.transform.SetParent(transform, false);
                cpGo.transform.position = s.Position;
                var cp = cpGo.AddComponent<BikeRunCheckpointGate>();
                cp.checkpointIndex = i + 1;
                cp.distanceAlongTrack = dist;
                _spawned.Add(cpGo);
            }
        }

        private void BuildTrackGateAtDistance(float dist, string gateName, Material pillarMat, Material bannerMat, float stripDepth)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            Vector3 flatFwd = new Vector3(s.Forward.x, 0f, s.Forward.z).normalized;
            float yaw = Quaternion.LookRotation(flatFwd, Vector3.up).eulerAngles.y;

            var root = new GameObject(gateName);
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.transform.SetParent(root.transform, false);
            strip.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            strip.transform.localScale = new Vector3(trackWidth - 0.8f, 0.04f, stripDepth);
            strip.GetComponent<MeshRenderer>().sharedMaterial = bannerMat;
            DestroyCollider(strip);

            // Use 100% textured, symmetric 3D Racing Gate / Finish Arch with legs planted far outside the curbs!
            GameObject archPrefab = gateName.Contains("Finish") && prefabFinishArch != null
                ? prefabFinishArch
                : (prefabOverheadGantry != null ? prefabOverheadGantry : prefabOverheadRound);

            if (archPrefab != null)
            {
                // Ensure full road + generous 6.8m side clearance so arch legs NEVER stand on or near driving lanes!
                SpawnSpanningArchProp(archPrefab, s.Position, trackWidth + 6.8f, 10.4f, yaw);
            }
            else
            {
                Mesh archMesh = BikeRunMeshKit.GetCurvedArchTube(trackWidth * 0.5f + 2.4f, 9.2f, 0.42f);
                BikeRunMeshKit.CreateMeshObj("Arch", root.transform, archMesh, bannerMat, castShadows: true);
            }

            _spawned.Add(root);
        }

        // =========================================================================
        // 6 CURVED BIOME ENVIRONMENTS (Placed cleanly in curved Spline Right/Forward frame!)
        // =========================================================================
        private void BuildBiomeEnvironment(BikeRunLevelData level)
        {
            var rng = new System.Random(level.LevelNumber * 3571 + (int)level.Biome * 911 + 42);
            float halfW = trackWidth * 0.5f;

            Material[] glassMats =
            {
                matBuilding1 != null ? matBuilding1 : matConcrete,
                matBuilding2 != null ? matBuilding2 : matConcreteAlt,
                matBuilding3 != null ? matBuilding3 : matTileGround
            };

            float stepDist = (level.Biome == BikeRunBiome.MountainPineForest || level.Biome == BikeRunBiome.SnowyAlpinePeak) ? 20f : 24f;

            for (float d = 4f; d < trackLength + 25f; d += stepDist)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                Vector3 flatFwd = new Vector3(s.Forward.x, 0f, s.Forward.z).normalized;
                Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;
                float roadYaw = Quaternion.LookRotation(flatFwd, Vector3.up).eulerAngles.y;

                // Under-road support pillars for Golden Rooftop & Coastal Cliff!
                if (level.Biome == BikeRunBiome.GoldenRooftopSkypark)
                {
                    var under = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    under.transform.SetParent(transform, false);
                    under.transform.position = s.Position - Vector3.up * 16f;
                    under.transform.rotation = Quaternion.Euler(0f, roadYaw, 0f);
                    under.transform.localScale = new Vector3(trackWidth + 1.5f, 28f, 9f);
                    under.GetComponent<MeshRenderer>().sharedMaterial = glassMats[rng.Next(glassMats.Length)];
                    DestroyCollider(under);
                    _spawned.Add(under);
                }
                else if (level.Biome == BikeRunBiome.TropicalCoastalCliff)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var pil = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        pil.transform.SetParent(transform, false);
                        // Keep bridge support piers strictly below the road deck (-6.8m center for 12m pier -> top at -0.8m) so corners never poke through slopes!
                        pil.transform.position = s.Position + flatRight * (side * (halfW - 1.6f)) - Vector3.up * 6.8f;
                        pil.transform.rotation = Quaternion.Euler(0f, roadYaw, 0f);
                        pil.transform.localScale = new Vector3(1.5f, 12f, 1.5f);
                        pil.GetComponent<MeshRenderer>().sharedMaterial = matConcrete != null ? matConcrete : matTileGround;
                        DestroyCollider(pil);
                        _spawned.Add(pil);
                    }
                }

                // Flanking 3D Scenery per Biome on Left (-1) and Right (+1) of the curved track!
                // Every prop uses SpawnRoadsideProp(...) which enforces exact Renderer.bounds footprint clearance from the asphalt!
                for (int side = -1; side <= 1; side += 2)
                {
                    switch (level.Biome)
                    {
                        case BikeRunBiome.SunnySkateCity:
                        {
                            // Textured 3D Skatepark Half-Pipes & Bowls + Urban Storefronts + Multi-Texture Park Trees + Skyscrapers!
                            if (prefabSkateParks != null && prefabSkateParks.Length > 0 && Mathf.RoundToInt(d) % 72 < 24)
                            {
                                SpawnRoadsideProp(prefabSkateParks[rng.Next(prefabSkateParks.Length)], d, s, flatRight, flatFwd, side,
                                    4.5f, 0f, -1.2f, Mathf.Lerp(5.5f, 8.2f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            else if (prefabCityBuildings != null && prefabCityBuildings.Length > 0 && rng.NextDouble() > 0.20)
                            {
                                GameObject bPref = prefabCityBuildings[rng.Next(prefabCityBuildings.Length)];
                                SpawnRoadsideProp(bPref, d, s, flatRight, flatFwd, side,
                                    5.2f, 0f, -2.0f, Mathf.Lerp(11f, 18f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabModernStreetlight != null && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabModernStreetlight, d, s, flatRight, flatFwd, side,
                                    1.8f, 0f, -0.15f, 6.8f, roadYaw + (side < 0 ? 90f : -90f));
                            }
                            GameObject[] cityTrees = (prefabUrbanTrees != null && prefabUrbanTrees.Length > 0) ? prefabUrbanTrees : prefabParkTrees;
                            if (cityTrees != null && cityTrees.Length > 0 && rng.NextDouble() > 0.34)
                            {
                                SpawnRoadsideProp(cityTrees[rng.Next(cityTrees.Length)], d, s, flatRight, flatFwd, side,
                                    2.8f, 6f, -1.2f, Mathf.Lerp(7.2f, 10.5f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabUrbanTrucks != null && prefabUrbanTrucks.Length > 0 && Mathf.RoundToInt(d) % 96 < 24 && rng.NextDouble() > 0.45)
                            {
                                SpawnRoadsideProp(prefabUrbanTrucks[rng.Next(prefabUrbanTrucks.Length)], d, s, flatRight, flatFwd, side,
                                    3.2f, -5f, -0.4f, 4.2f, roadYaw + (side < 0 ? 12f : 168f));
                            }
                            if (prefabSkyscrapers != null && prefabSkyscrapers.Length > 0)
                            {
                                float h = Mathf.Lerp(26f, 52f, (float)rng.NextDouble());
                                SpawnRoadsideProp(prefabSkyscrapers[rng.Next(prefabSkyscrapers.Length)], d, s, flatRight, flatFwd, side,
                                    18f, 0f, -2.6f, h, roadYaw + (side < 0 ? 90f : -90f));
                            }
                            break;
                        }
                        case BikeRunBiome.MountainPineForest:
                        {
                            if (prefabPineTrees != null && prefabPineTrees.Length > 0)
                            {
                                SpawnRoadsideProp(prefabPineTrees[rng.Next(prefabPineTrees.Length)], d, s, flatRight, flatFwd, side,
                                    2.8f, 3f, -1.6f, Mathf.Lerp(10.5f, 16.5f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabForestCabins != null && prefabForestCabins.Length > 0 && Mathf.RoundToInt(d) % 80 < 22)
                            {
                                SpawnRoadsideProp(prefabForestCabins[rng.Next(prefabForestCabins.Length)], d, s, flatRight, flatFwd, side,
                                    4.5f, -4f, -1.2f, Mathf.Lerp(5.2f, 7.8f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 75f : -75f));
                            }
                            if (prefabKenneyForest != null && rng.NextDouble() > 0.28)
                            {
                                SpawnRoadsideProp(prefabKenneyForest, d, s, flatRight, flatFwd, side,
                                    8.5f + Mathf.Lerp(0f, 8f, (float)rng.NextDouble()), 0f, -2.2f, Mathf.Lerp(12f, 18f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabCliffRocks != null && prefabCliffRocks.Length > 0 && rng.NextDouble() > 0.32)
                            {
                                SpawnRoadsideProp(prefabCliffRocks[rng.Next(prefabCliffRocks.Length)], d, s, flatRight, flatFwd, side,
                                    17f, 0f, -2.6f, Mathf.Lerp(14f, 24f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabForestBoulder != null && rng.NextDouble() > 0.42)
                            {
                                SpawnRoadsideProp(prefabForestBoulder, d, s, flatRight, flatFwd, side,
                                    2.4f, -3f, -1.0f, Mathf.Lerp(2.4f, 4.6f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            break;
                        }
                        case BikeRunBiome.DesertCanyonRally:
                        {
                            Color canyonTint = new Color(1.00f, 0.84f, 0.66f);
                            if (prefabQuiverTree != null && rng.NextDouble() > 0.32)
                            {
                                SpawnRoadsideProp(prefabQuiverTree, d, s, flatRight, flatFwd, side,
                                    2.8f, 4f, -1.2f, Mathf.Lerp(4.8f, 7.8f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            else if (prefabCacti != null && prefabCacti.Length > 0 && rng.NextDouble() > 0.35)
                            {
                                SpawnRoadsideProp(prefabCacti[rng.Next(prefabCacti.Length)], d, s, flatRight, flatFwd, side,
                                    3.0f, 4f, -1.0f, Mathf.Lerp(3.8f, 6.2f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabDesertBoulder != null && rng.NextDouble() > 0.24)
                            {
                                SpawnRoadsideProp(prefabDesertBoulder, d, s, flatRight, flatFwd, side,
                                    4.5f + Mathf.Lerp(0f, 7f, (float)rng.NextDouble()), 0f, -1.6f, Mathf.Lerp(4.0f, 8.0f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            GameObject[] sandRocks = (prefabCanyonRocks != null && prefabCanyonRocks.Length > 0) ? prefabCanyonRocks : prefabCliffRocks;
                            if (sandRocks != null && sandRocks.Length > 0)
                            {
                                float mh = Mathf.Lerp(14f, 26f, (float)rng.NextDouble());
                                SpawnRoadsideProp(sandRocks[rng.Next(sandRocks.Length)], d, s, flatRight, flatFwd, side,
                                    14f, 0f, -2.6f, mh, (float)rng.NextDouble() * 360f, canyonTint);
                            }
                            break;
                        }
                        case BikeRunBiome.SnowyAlpinePeak:
                        {
                            GameObject[] snowPines = (prefabSnowTrees != null && prefabSnowTrees.Length > 0) ? prefabSnowTrees : prefabPineTrees;
                            if (snowPines != null && snowPines.Length > 0 && rng.NextDouble() > 0.20)
                            {
                                SpawnRoadsideProp(snowPines[rng.Next(snowPines.Length)], d, s, flatRight, flatFwd, side,
                                    2.8f, 2f, -1.4f, Mathf.Lerp(10f, 16f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabWinterProps != null && prefabWinterProps.Length > 0 && Mathf.RoundToInt(d) % 60 < 22)
                            {
                                SpawnRoadsideProp(prefabWinterProps[rng.Next(prefabWinterProps.Length)], d, s, flatRight, flatFwd, side,
                                    2.6f, -4f, -0.3f, Mathf.Lerp(3.8f, 6.4f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 75f : -75f));
                            }
                            GameObject[] alpineRocks = (prefabSnowRocks != null && prefabSnowRocks.Length > 0) ? prefabSnowRocks : prefabCliffRocks;
                            if (alpineRocks != null && alpineRocks.Length > 0 && Mathf.RoundToInt(d) % 28 < 22)
                            {
                                float mh = Mathf.Lerp(15f, 28f, (float)rng.NextDouble());
                                SpawnRoadsideProp(alpineRocks[rng.Next(alpineRocks.Length)], d, s, flatRight, flatFwd, side,
                                    16f, 0f, -2.6f, mh, (float)rng.NextDouble() * 360f);
                            }
                            break;
                        }
                        case BikeRunBiome.TropicalCoastalCliff:
                        {
                            if (prefabPalmTrees != null && prefabPalmTrees.Length > 0 && side < 0 && rng.NextDouble() > 0.30)
                            {
                                SpawnRoadsideProp(prefabPalmTrees[rng.Next(prefabPalmTrees.Length)], d, s, flatRight, flatFwd, side,
                                    2.4f, 0f, -1.4f, Mathf.Lerp(8.5f, 13.0f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabModernStreetlight != null && side > 0 && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabModernStreetlight, d, s, flatRight, flatFwd, side,
                                    1.8f, 0f, -0.15f, 6.8f, roadYaw - 90f);
                            }
                            if (prefabCoastRock != null && rng.NextDouble() > 0.25)
                            {
                                SpawnRoadsideProp(prefabCoastRock, d, s, flatRight, flatFwd, side,
                                    10f + Mathf.Lerp(0f, 14f, (float)rng.NextDouble()), 0f, -5.5f, Mathf.Lerp(6f, 13f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabBoats != null && prefabBoats.Length > 0 && rng.NextDouble() > 0.40)
                            {
                                GameObject boatGo = SpawnRoadsideProp(prefabBoats[rng.Next(prefabBoats.Length)], d, s, flatRight, flatFwd, side,
                                    Mathf.Lerp(16f, 42f, (float)rng.NextDouble()), 0f, -5.0f, Mathf.Lerp(6.5f, 10.5f, (float)rng.NextDouble()), roadYaw + (rng.Next(2) == 0 ? 0f : 180f));
                                if (boatGo != null)
                                {
                                    var bob = boatGo.AddComponent<BikeRunWorldAnimator>();
                                    bob.animKind = WorldAnimKind.FloatBob;
                                    bob.speed = 1.6f;
                                    bob.amplitude = 0.35f;
                                }
                            }
                            break;
                        }
                        case BikeRunBiome.PirateIslandLagoon:
                        {
                            if (prefabPalmTrees != null && prefabPalmTrees.Length > 0 && rng.NextDouble() > 0.22)
                            {
                                SpawnRoadsideProp(prefabPalmTrees[rng.Next(prefabPalmTrees.Length)], d, s, flatRight, flatFwd, side,
                                    2.6f, 0f, -1.6f, Mathf.Lerp(8.5f, 13.5f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabPirateFortTowers != null && prefabPirateFortTowers.Length > 0 && Mathf.RoundToInt(d) % 72 < 24)
                            {
                                SpawnRoadsideProp(prefabPirateFortTowers[rng.Next(prefabPirateFortTowers.Length)], d, s, flatRight, flatFwd, side,
                                    6.5f, 0f, -3.6f, Mathf.Lerp(13f, 19f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabPirateCannon != null && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabPirateCannon, d, s, flatRight, flatFwd, side,
                                    2.2f, 0f, -0.1f, 2.4f, roadYaw + (side < 0 ? 75f : -75f));
                            }
                            if (prefabPirateShips != null && prefabPirateShips.Length > 0 && rng.NextDouble() > 0.40)
                            {
                                GameObject shipGo = SpawnRoadsideProp(prefabPirateShips[rng.Next(prefabPirateShips.Length)], d, s, flatRight, flatFwd, side,
                                    Mathf.Lerp(20f, 48f, (float)rng.NextDouble()), 0f, -5.2f, Mathf.Lerp(14f, 22f, (float)rng.NextDouble()), roadYaw + (rng.Next(2) == 0 ? 15f : 165f));
                                if (shipGo != null)
                                {
                                    var bob = shipGo.AddComponent<BikeRunWorldAnimator>();
                                    bob.animKind = WorldAnimKind.FloatBob;
                                    bob.speed = 1.35f;
                                    bob.amplitude = 0.42f;
                                }
                            }
                            break;
                        }
                        case BikeRunBiome.MedievalCastleKingdom:
                        {
                            if (prefabMedievalTown != null && prefabMedievalTown.Length > 0 && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabMedievalTown[rng.Next(prefabMedievalTown.Length)], d, s, flatRight, flatFwd, side,
                                    3.6f, -3f, -0.8f, Mathf.Lerp(6.5f, 13.5f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 85f : -85f));
                            }
                            if (prefabCastleTowers != null && prefabCastleTowers.Length > 0 && rng.NextDouble() > 0.25)
                            {
                                SpawnRoadsideProp(prefabCastleTowers[rng.Next(prefabCastleTowers.Length)], d, s, flatRight, flatFwd, side,
                                    6.5f, 0f, -2.4f, Mathf.Lerp(15f, 24f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabCastleSiege != null && prefabCastleSiege.Length > 0 && rng.NextDouble() > 0.55)
                            {
                                SpawnRoadsideProp(prefabCastleSiege[rng.Next(prefabCastleSiege.Length)], d, s, flatRight, flatFwd, side,
                                    4.0f, 4f, -0.8f, Mathf.Lerp(5.5f, 8.5f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 65f : -65f));
                            }
                            if (prefabCastleBanner != null && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabCastleBanner, d, s, flatRight, flatFwd, side,
                                    2.0f, 0f, -0.2f, 6.8f, roadYaw);
                            }
                            if (prefabPineTrees != null && prefabPineTrees.Length > 0 && rng.NextDouble() > 0.45)
                            {
                                SpawnRoadsideProp(prefabPineTrees[rng.Next(prefabPineTrees.Length)], d, s, flatRight, flatFwd, side,
                                    14f, 0f, -2.4f, 13.5f, (float)rng.NextDouble() * 360f);
                            }
                            break;
                        }
                        case BikeRunBiome.IndustrialFoundryDock:
                        {
                            if (prefabFactoryMachines != null && prefabFactoryMachines.Length > 0 && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabFactoryMachines[rng.Next(prefabFactoryMachines.Length)], d, s, flatRight, flatFwd, side,
                                    3.2f, -3f, -0.6f, Mathf.Lerp(6.2f, 12.5f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabIndustrialBuildings != null && prefabIndustrialBuildings.Length > 0 && rng.NextDouble() > 0.20)
                            {
                                SpawnRoadsideProp(prefabIndustrialBuildings[rng.Next(prefabIndustrialBuildings.Length)], d, s, flatRight, flatFwd, side,
                                    7.5f, 0f, -2.4f, Mathf.Lerp(14f, 24f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabIndustrialChimneys != null && prefabIndustrialChimneys.Length > 0 && rng.NextDouble() > 0.45)
                            {
                                SpawnRoadsideProp(prefabIndustrialChimneys[rng.Next(prefabIndustrialChimneys.Length)], d, s, flatRight, flatFwd, side,
                                    16f, 6f, -2.6f, Mathf.Lerp(24f, 36f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabModernStreetlight != null && Mathf.RoundToInt(d) % 48 >= 24)
                            {
                                SpawnRoadsideProp(prefabModernStreetlight, d, s, flatRight, flatFwd, side,
                                    1.9f, 0f, -0.15f, 7.0f, roadYaw + (side < 0 ? 90f : -90f));
                            }
                            break;
                        }
                        case BikeRunBiome.CarnivalCoasterPark:
                        {
                            if (prefabCoasterLoops != null && prefabCoasterLoops.Length > 0 && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabCoasterLoops[rng.Next(prefabCoasterLoops.Length)], d, s, flatRight, flatFwd, side,
                                    8.5f, 0f, -2.4f, Mathf.Lerp(18f, 28f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 15f : -15f));
                            }
                            if (prefabGrandstands != null && prefabGrandstands.Length > 0 && rng.NextDouble() > 0.45)
                            {
                                SpawnRoadsideProp(prefabGrandstands[rng.Next(prefabGrandstands.Length)], d, s, flatRight, flatFwd, side,
                                    4.0f, 0f, -1.2f, 7.5f, roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabBannerTowers != null && prefabBannerTowers.Length > 0 && Mathf.RoundToInt(d) % 48 >= 24)
                            {
                                SpawnRoadsideProp(prefabBannerTowers[rng.Next(prefabBannerTowers.Length)], d, s, flatRight, flatFwd, side,
                                    2.4f, 0f, -0.2f, 6.8f, roadYaw);
                            }
                            break;
                        }
                        case BikeRunBiome.HauntedGraveyardHollow:
                        {
                            if (prefabGraveyardCrypts != null && prefabGraveyardCrypts.Length > 0 && rng.NextDouble() > 0.28)
                            {
                                SpawnRoadsideProp(prefabGraveyardCrypts[rng.Next(prefabGraveyardCrypts.Length)], d, s, flatRight, flatFwd, side,
                                    6.0f, 0f, -2.2f, Mathf.Lerp(9.5f, 15.0f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabGraveyardTree != null && rng.NextDouble() > 0.24)
                            {
                                SpawnRoadsideProp(prefabGraveyardTree, d, s, flatRight, flatFwd, side,
                                    3.2f, 5f, -2.0f, Mathf.Lerp(9.5f, 15f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabGraveyardPumpkins != null && prefabGraveyardPumpkins.Length > 0 && rng.NextDouble() > 0.38)
                            {
                                SpawnRoadsideProp(prefabGraveyardPumpkins[rng.Next(prefabGraveyardPumpkins.Length)], d, s, flatRight, flatFwd, side,
                                    2.0f, 0f, -0.1f, Mathf.Lerp(1.8f, 2.8f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 60f : -60f));
                            }
                            if (prefabGraveyardFence != null && Mathf.RoundToInt(d) % 48 < 24)
                            {
                                SpawnRoadsideProp(prefabGraveyardFence, d, s, flatRight, flatFwd, side,
                                    2.6f, 0f, -0.2f, 4.0f, roadYaw + 90f);
                            }
                            break;
                        }
                        case BikeRunBiome.LunarSpaceStation:
                        {
                            if (prefabSpaceHangars != null && prefabSpaceHangars.Length > 0 && rng.NextDouble() > 0.28)
                            {
                                SpawnRoadsideProp(prefabSpaceHangars[rng.Next(prefabSpaceHangars.Length)], d, s, flatRight, flatFwd, side,
                                    7.5f, 0f, -1.8f, Mathf.Lerp(10f, 18f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabSpaceProps != null && prefabSpaceProps.Length > 0 && rng.NextDouble() > 0.34)
                            {
                                SpawnRoadsideProp(prefabSpaceProps[rng.Next(prefabSpaceProps.Length)], d, s, flatRight, flatFwd, side,
                                    3.2f, 4f, -0.3f, Mathf.Lerp(3.8f, 6.8f, (float)rng.NextDouble()), roadYaw + (side < 0 ? 45f : -45f));
                            }
                            if (prefabSpaceCrystal != null && rng.NextDouble() > 0.42)
                            {
                                SpawnRoadsideProp(prefabSpaceCrystal, d, s, flatRight, flatFwd, side,
                                    2.8f, -3f, -0.3f, Mathf.Lerp(3.0f, 5.2f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            if (prefabSpaceCrater != null && rng.NextDouble() > 0.50)
                            {
                                SpawnRoadsideProp(prefabSpaceCrater, d, s, flatRight, flatFwd, side,
                                    14f, 0f, -2.0f, Mathf.Lerp(4.5f, 8.5f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            break;
                        }
                        case BikeRunBiome.GoldenRooftopSkypark:
                        {
                            if (prefabSkyscrapers != null && prefabSkyscrapers.Length > 0)
                            {
                                float h = Mathf.Lerp(34f, 68f, (float)rng.NextDouble());
                                SpawnRoadsideProp(prefabSkyscrapers[rng.Next(prefabSkyscrapers.Length)], d, s, flatRight, flatFwd, side,
                                    11f, 0f, -24f, h, roadYaw + (side < 0 ? 90f : -90f));
                            }
                            if (prefabSkateParks != null && prefabSkateParks.Length > 0 && Mathf.RoundToInt(d) % 96 < 24)
                            {
                                SpawnRoadsideProp(prefabSkateParks[rng.Next(prefabSkateParks.Length)], d, s, flatRight, flatFwd, side,
                                    3.6f, 0f, -0.4f, 5.2f, roadYaw + (side < 0 ? 90f : -90f));
                            }
                            else if (prefabBillboard != null && Mathf.RoundToInt(d) % 72 < 24)
                            {
                                SpawnRoadsideProp(prefabBillboard, d, s, flatRight, flatFwd, side,
                                    2.4f, 0f, -0.3f, 6.8f, roadYaw + (side < 0 ? 45f : -45f));
                            }
                            if (prefabCloud != null && rng.NextDouble() > 0.45)
                            {
                                SpawnRoadsideProp(prefabCloud, d, s, flatRight, flatFwd, side,
                                    12f + Mathf.Lerp(0f, 16f, (float)rng.NextDouble()), 0f, -Mathf.Lerp(5f, 12f, (float)rng.NextDouble()), Mathf.Lerp(6f, 10f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                            }
                            break;
                        }
                    }
                }
            }
        }

        private void BuildSignatureSetPiecesAndLandmarks(BikeRunLevelData level)
        {
            float halfW = trackWidth * 0.5f;

            // 1. TWO SIGNATURE BIOME SET-PIECE CORRIDORS (24% and 64% of track!)
            // Creates dramatic Asphalt 9 / Mario Kart rhythm: open vista -> tight thrilling set-piece -> open jump!
            float[] setPieceStarts = { finishZ * 0.22f, finishZ * 0.62f };
            for (int sp = 0; sp < setPieceStarts.Length; sp++)
            {
                float startD = setPieceStarts[sp];
                float lengthD = 88f;
                switch (level.Biome)
                {
                    case BikeRunBiome.SunnySkateCity:
                        BuildNeonRibTunnel(startD, lengthD, halfW, matMetallic != null ? matMetallic : matConcrete, _neonCyanMat, _skyRingMat);
                        break;
                    case BikeRunBiome.MountainPineForest:
                        BuildCoveredTimberBridge(startD, lengthD, halfW, matWood != null ? matWood : matBorder, _skyRingMat);
                        break;
                    case BikeRunBiome.DesertCanyonRally:
                        BuildDesertStoneArches(startD, lengthD, halfW, matDesertSandstone != null ? matDesertSandstone : matWood, _skyRingMat);
                        break;
                    case BikeRunBiome.SnowyAlpinePeak:
                        BuildIceCavernTunnel(startD, lengthD, halfW, _iceCrystalMat, _neonCyanMat);
                        break;
                    case BikeRunBiome.TropicalCoastalCliff:
                        BuildSuspensionBridge(startD, lengthD, halfW, _bridgeRedMat, _startLineMat);
                        break;
                    case BikeRunBiome.PirateIslandLagoon:
                        BuildCoveredTimberBridge(startD, lengthD, halfW, matWood != null ? matWood : matBorder, _skyRingMat);
                        break;
                    case BikeRunBiome.MedievalCastleKingdom:
                        BuildDesertStoneArches(startD, lengthD, halfW, matConcrete != null ? matConcrete : matDesertSandstone, _skyRingMat);
                        break;
                    case BikeRunBiome.IndustrialFoundryDock:
                        BuildNeonRibTunnel(startD, lengthD, halfW, matMetallic != null ? matMetallic : matConcrete, _crateMat, _turboOrbMat);
                        break;
                    case BikeRunBiome.CarnivalCoasterPark:
                        BuildNeonRibTunnel(startD, lengthD, halfW, _bridgeRedMat, _neonMagentaMat, _skyRingMat);
                        break;
                    case BikeRunBiome.HauntedGraveyardHollow:
                        BuildIceCavernTunnel(startD, lengthD, halfW, matConcreteAlt != null ? matConcreteAlt : matConcrete, _shieldMat);
                        break;
                    case BikeRunBiome.LunarSpaceStation:
                        BuildNeonRibTunnel(startD, lengthD, halfW, matMetallic != null ? matMetallic : matConcrete, _neonCyanMat, _magnetMat);
                        break;
                    case BikeRunBiome.GoldenRooftopSkypark:
                        BuildNeonRibTunnel(startD, lengthD, halfW, matMetallic != null ? matMetallic : matConcrete, _neonMagentaMat, _neonCyanMat);
                        break;
                }
            }

            // 2. ROADSIDE GLOWING CURVE APEX CHEVRONS (Asphalt 9 / Mario Kart readability + blistering speed feel!)
            for (float d = 32f; d < finishZ - 32f; d += 12f)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                if (Mathf.Abs(s.Curvature) < 0.0045f) continue;
                float outerSide = -Mathf.Sign(s.Curvature);
                Vector3 pos = s.Position + s.Right * (outerSide * (halfW + 1.85f)) + s.Up * 1.45f;
                Quaternion rot = Quaternion.LookRotation(s.Forward, s.Up);

                // Sleek Glowing 3D Chevron Arrow pointing around the corner!
                var chev = BikeRunMeshKit.CreateMeshObj("CurveChevron", transform, BikeRunMeshKit.GetChevronArrow(), _chevronMat, castShadows: false);
                chev.transform.position = pos;
                chev.transform.rotation = rot * Quaternion.Euler(0f, outerSide > 0 ? -90f : 90f, 90f);
                chev.transform.localScale = new Vector3(1.15f, 1.3f, 1.15f);
                _spawned.Add(chev);
            }

            // 3. MONUMENTAL ANIMATED LANDMARKS (Wind Turbines, Hot-Air Balloons, Blimps, Pyramids, Neon Billboards!)
            var rng = new System.Random(level.LevelNumber * 317 + 29);
            for (float d = 70f; d < finishZ - 40f; d += 135f)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                Vector3 flatRight = Vector3.Cross(Vector3.up, new Vector3(s.Forward.x, 0f, s.Forward.z).normalized);
                float side = (rng.Next(2) == 0 ? -1f : 1f);

                if (level.Biome == BikeRunBiome.MountainPineForest || level.Biome == BikeRunBiome.TropicalCoastalCliff)
                {
                    // Giant Spinning Wind Turbine towering on the hills/cliffs!
                    Vector3 tPos = s.Position + flatRight * (side * (halfW + 26f)) + Vector3.down * 4f;
                    SpawnWindTurbine(tPos, Quaternion.LookRotation(-flatRight * side, Vector3.up));
                }

                if (level.Biome == BikeRunBiome.DesertCanyonRally)
                {
                    // Monumental Desert Pyramid on the distant horizon!
                    Vector3 pPos = s.Position + flatRight * (-side * (halfW + 65f)) + Vector3.down * 10f;
                    SpawnDesertPyramid(pPos, matDesertSandstone != null ? matDesertSandstone : matWood);
                }

                if (level.Biome == BikeRunBiome.SunnySkateCity || level.Biome == BikeRunBiome.GoldenRooftopSkypark)
                {
                    // Glowing Overhead Neon City Billboard & Drifting Sky Blimp!
                    Vector3 bPos = s.Position + flatRight * (side * (halfW + 10.5f)) + Vector3.up * 11.5f;
                    SpawnNeonBillboard(bPos, Quaternion.LookRotation(s.Forward, Vector3.up), side > 0 ? _neonCyanMat : _neonMagentaMat);
                }

                // Drifting Colorful Hot-Air Balloons in the sky!
                Vector3 skyPos = s.Position + flatRight * (-side * (halfW + 28f)) + Vector3.up * Mathf.Lerp(22f, 34f, (float)rng.NextDouble());
                Color balloonCol = (Mathf.RoundToInt(d) % 270 < 135)
                    ? new Color(1.0f, 0.34f, 0.16f)
                    : new Color(0.16f, 0.80f, 1.0f);
                SpawnHotAirBalloon(skyPos, balloonCol);
            }

            // 4. LIVE MOVING DYNAMIC SET-PIECE HAZARDS (Rolling Boulders, Sweeping Lasers, Patrol Drones!)
            DynamicHazardKind hKind = (level.Biome == BikeRunBiome.DesertCanyonRally || level.Biome == BikeRunBiome.SnowyAlpinePeak)
                ? DynamicHazardKind.RollingBoulder
                : ((level.Biome == BikeRunBiome.SunnySkateCity || level.Biome == BikeRunBiome.GoldenRooftopSkypark)
                    ? DynamicHazardKind.SweepingLaser
                    : DynamicHazardKind.PatrolDrone);

            int dynCount = 3 + Mathf.Clamp(level.ChapterNumber / 2, 0, 2);
            float dynStep = (finishZ - 210f) / Mathf.Max(1, dynCount);
            for (int i = 0; i < dynCount; i++)
            {
                float hd = 125f + i * dynStep;
                // Avoid placing directly inside a ramp launch
                bool nearRamp = false;
                for (int r = 0; r < _spline.Ramps.Count; r++)
                {
                    if (hd >= _spline.Ramps[r].StartZ - 12f && hd <= _spline.Ramps[r].EndZ + 12f)
                    {
                        nearRamp = true;
                        break;
                    }
                }
                if (nearRamp) hd += 22f;
                if (hd < finishZ - 55f)
                    SpawnMovingDynamicHazard(hd, hKind, level.Biome, i * 1.35f);
            }
        }

        private void BuildNeonRibTunnel(float startDist, float length, float halfW, Material pillarMat, Material neonMat, Material accentMat)
        {
            float span = halfW + 2.8f;
            float archH = 10.2f;
            Mesh outerArch = BikeRunMeshKit.GetCurvedArchTube(span, archH, 0.48f);
            Mesh innerGlow = BikeRunMeshKit.GetCurvedArchTube(span - 0.54f, archH - 0.54f, 0.18f);

            for (float d = startDist; d <= startDist + length; d += 12f)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                Quaternion rot = Quaternion.LookRotation(s.Forward, s.Up);
                var rib = new GameObject("ModernNeonArch");
                rib.transform.SetParent(transform, false);
                rib.transform.position = s.Position;
                rib.transform.rotation = rot;

                BikeRunMeshKit.CreateMeshObj("ArchShell", rib.transform, outerArch, pillarMat, castShadows: true);
                BikeRunMeshKit.CreateMeshObj("ArchNeonTube", rib.transform, innerGlow, neonMat, castShadows: false);
                _spawned.Add(rib);
            }
        }

        private void BuildCoveredTimberBridge(float startDist, float length, float halfW, Material woodMat, Material lanternMat)
        {
            float span = halfW + 2.8f;
            float archH = 10.2f;
            for (float d = startDist; d <= startDist + length; d += 13f)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                var truss = new GameObject("TimberBridgeTruss");
                truss.transform.SetParent(transform, false);
                truss.transform.position = s.Position;
                truss.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

                SpawnTunnelBox(truss.transform, new Vector3(-span, archH * 0.5f, 0f), Vector3.zero, new Vector3(1.25f, archH, 1.25f), woodMat);
                SpawnTunnelBox(truss.transform, new Vector3(span, archH * 0.5f, 0f), Vector3.zero, new Vector3(1.25f, archH, 1.25f), woodMat);
                // Pitched A-frame timber roof!
                SpawnTunnelBox(truss.transform, new Vector3(-span * 0.52f, archH + 1.5f, 0f), new Vector3(0f, 0f, 22f), new Vector3(span * 1.2f, 0.85f, 4.5f), woodMat);
                SpawnTunnelBox(truss.transform, new Vector3(span * 0.52f, archH + 1.5f, 0f), new Vector3(0f, 0f, -22f), new Vector3(span * 1.2f, 0.85f, 4.5f), woodMat);
                // Hanging warm lantern strip
                SpawnTunnelBox(truss.transform, new Vector3(0f, archH + 0.85f, 0f), Vector3.zero, new Vector3(2.8f, 0.45f, 0.45f), lanternMat);
                _spawned.Add(truss);
            }
        }

        private void BuildDesertStoneArches(float startDist, float length, float halfW, Material rockMat, Material lanternMat)
        {
            float span = halfW + 4.4f;
            for (float d = startDist; d <= startDist + length; d += 24f)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                Vector3 flatFwd = new Vector3(s.Forward.x, 0f, s.Forward.z).normalized;
                float yaw = Quaternion.LookRotation(flatFwd, Vector3.up).eulerAngles.y;

                if (prefabNaturalRockArch != null)
                {
                    // Real 100%-Textured 3D Sculpted Natural Rock Arch spanning cleanly outside the road!
                    SpawnSpanningArchProp(prefabNaturalRockArch, s.Position, trackWidth + 8.5f, 13.5f, yaw);
                    continue;
                }

                var arch = new GameObject("RedRockNaturalArch");
                arch.transform.SetParent(transform, false);
                arch.transform.position = s.Position;
                arch.transform.rotation = Quaternion.LookRotation(s.Forward, Vector3.up);

                // Massive natural sandstone monoliths curving well outside the road!
                SpawnTunnelBox(arch.transform, new Vector3(-span, 6.5f, 0f), new Vector3(0f, 0f, -10f), new Vector3(3.8f, 15f, 5.0f), rockMat);
                SpawnTunnelBox(arch.transform, new Vector3(span, 6.5f, 0f), new Vector3(0f, 0f, 10f), new Vector3(3.8f, 15f, 5.0f), rockMat);
                SpawnTunnelBox(arch.transform, new Vector3(0f, 13.8f, 0f), new Vector3(4f, 0f, 2f), new Vector3(span * 2.15f, 4.4f, 5.4f), rockMat);
                SpawnTunnelBox(arch.transform, new Vector3(0f, 11.4f, 0f), Vector3.zero, new Vector3(5.5f, 0.35f, 0.6f), lanternMat);
                _spawned.Add(arch);
            }
        }

        private void BuildIceCavernTunnel(float startDist, float length, float halfW, Material iceMat, Material glowMat)
        {
            float span = halfW + 3.0f;
            float archH = 10.8f;
            Mesh iceArch = BikeRunMeshKit.GetCurvedArchTube(span, archH, 1.05f);
            Mesh auroraVein = BikeRunMeshKit.GetCurvedArchTube(span - 1.05f, archH - 1.0f, 0.22f);

            for (float d = startDist; d <= startDist + length; d += 13f)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                var cav = new GameObject("IceCavernArch");
                cav.transform.SetParent(transform, false);
                cav.transform.position = s.Position;
                cav.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

                BikeRunMeshKit.CreateMeshObj("GlacialArch", cav.transform, iceArch, iceMat, castShadows: true);
                BikeRunMeshKit.CreateMeshObj("AuroraVein", cav.transform, auroraVein, glowMat, castShadows: false);
                _spawned.Add(cav);
            }
        }

        private void BuildSuspensionBridge(float startDist, float length, float halfW, Material pylonMat, Material cableMat)
        {
            float span = halfW + 3.0f;
            // Two Soaring Golden-Gate Style Bridge Towers + Diagonal Cables!
            float[] towerDists = { startDist + 12f, startDist + length - 12f };
            for (int t = 0; t < towerDists.Length; t++)
            {
                TrackSample s = _spline.SampleAtDistance(towerDists[t]);
                var tower = new GameObject("SuspensionBridgeTower");
                tower.transform.SetParent(transform, false);
                tower.transform.position = s.Position;
                tower.transform.rotation = Quaternion.LookRotation(s.Forward, Vector3.up);

                float towerH = 30f;
                SpawnTunnelBox(tower.transform, new Vector3(-span, towerH * 0.5f - 4f, 0f), Vector3.zero, new Vector3(1.8f, towerH, 2.2f), pylonMat);
                SpawnTunnelBox(tower.transform, new Vector3(span, towerH * 0.5f - 4f, 0f), Vector3.zero, new Vector3(1.8f, towerH, 2.2f), pylonMat);
                SpawnTunnelBox(tower.transform, new Vector3(0f, 12.5f, 0f), Vector3.zero, new Vector3(span * 2.05f, 1.6f, 1.8f), pylonMat);
                SpawnTunnelBox(tower.transform, new Vector3(0f, 23.5f, 0f), Vector3.zero, new Vector3(span * 2.05f, 1.8f, 1.8f), pylonMat);

                // Dramatic Diagonal Suspension Cables fanning forward & backward!
                for (int c = 1; c <= 3; c++)
                {
                    float zOff = c * 7.5f;
                    float tilt = 22f + c * 10f;
                    SpawnTunnelBox(tower.transform, new Vector3(-span, 12f, zOff), new Vector3(tilt, 0f, 0f), new Vector3(0.24f, 22f, 0.24f), cableMat);
                    SpawnTunnelBox(tower.transform, new Vector3(span, 12f, zOff), new Vector3(tilt, 0f, 0f), new Vector3(0.24f, 22f, 0.24f), cableMat);
                    SpawnTunnelBox(tower.transform, new Vector3(-span, 12f, -zOff), new Vector3(-tilt, 0f, 0f), new Vector3(0.24f, 22f, 0.24f), cableMat);
                    SpawnTunnelBox(tower.transform, new Vector3(span, 12f, -zOff), new Vector3(-tilt, 0f, 0f), new Vector3(0.24f, 22f, 0.24f), cableMat);
                }
                _spawned.Add(tower);
            }
        }

        private void SpawnWindTurbine(Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("GiantWindTurbine");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            Material whiteMat = _startLineMat;
            // Tall slender mast (34m!)
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0f, 17f, 0f);
            pole.transform.localScale = new Vector3(1.4f, 17f, 1.4f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = whiteMat;
            DestroyCollider(pole);

            var hub = new GameObject("TurbineBlades");
            hub.transform.SetParent(root.transform, false);
            hub.transform.localPosition = new Vector3(0f, 33.5f, 1.1f);
            var anim = hub.AddComponent<BikeRunWorldAnimator>();
            anim.animKind = WorldAnimKind.SpinZ;
            anim.speed = 65f;

            for (int b = 0; b < 3; b++)
            {
                var bladePivot = new GameObject($"Blade_{b}");
                bladePivot.transform.SetParent(hub.transform, false);
                bladePivot.transform.localRotation = Quaternion.Euler(0f, 0f, b * 120f);
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.transform.SetParent(bladePivot.transform, false);
                blade.transform.localPosition = new Vector3(0f, 6.2f, 0f);
                blade.transform.localScale = new Vector3(1.1f, 12.2f, 0.25f);
                blade.GetComponent<MeshRenderer>().sharedMaterial = whiteMat;
                DestroyCollider(blade);
            }
            _spawned.Add(root);
        }

        private void SpawnDesertPyramid(Vector3 pos, Material sandMat)
        {
            var pyr = new GameObject("MonumentalPyramid");
            pyr.transform.SetParent(transform, false);
            pyr.transform.position = pos;
            // Stepped monumental desert pyramid silhouette!
            for (int step = 0; step < 5; step++)
            {
                float w = 44f - step * 8.2f;
                var tier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tier.transform.SetParent(pyr.transform, false);
                tier.transform.localPosition = new Vector3(0f, step * 5.8f + 2.9f, 0f);
                tier.transform.localScale = new Vector3(w, 6.0f, w);
                tier.GetComponent<MeshRenderer>().sharedMaterial = sandMat;
                DestroyCollider(tier);
            }
            _spawned.Add(pyr);
        }

        private void SpawnNeonBillboard(Vector3 pos, Quaternion rot, Material glowMat)
        {
            var root = new GameObject("NeonSkyBillboard");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.transform.SetParent(root.transform, false);
            board.transform.localScale = new Vector3(0.45f, 4.8f, 9.6f);
            board.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
            DestroyCollider(board);

            var anim = board.AddComponent<BikeRunWorldAnimator>();
            anim.animKind = WorldAnimKind.NeonPulse;
            anim.speed = 3.2f;
            anim.amplitude = 0.04f;
            _spawned.Add(root);
        }

        private void SpawnHotAirBalloon(Vector3 pos, Color color)
        {
            var root = new GameObject("HotAirBalloon");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;

            var anim = root.AddComponent<BikeRunWorldAnimator>();
            anim.animKind = WorldAnimKind.FloatBob;
            anim.speed = 0.9f;
            anim.amplitude = 2.4f;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var bMat = new Material(sh);
            bMat.SetColor("_BaseColor", color);
            bMat.SetFloat("_Smoothness", 0.55f);

            var env = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            env.transform.SetParent(root.transform, false);
            env.transform.localScale = new Vector3(7.5f, 9.2f, 7.5f);
            env.GetComponent<MeshRenderer>().sharedMaterial = bMat;
            DestroyCollider(env);

            var basket = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basket.transform.SetParent(root.transform, false);
            basket.transform.localPosition = new Vector3(0f, -6.2f, 0f);
            basket.transform.localScale = new Vector3(2.2f, 1.6f, 2.2f);
            basket.GetComponent<MeshRenderer>().sharedMaterial = matWood != null ? matWood : _startLineMat;
            DestroyCollider(basket);
            _spawned.Add(root);
        }

        private void SpawnMovingDynamicHazard(float dist, DynamicHazardKind kind, BikeRunBiome biome, float phase)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject($"DynamicHazard_{kind}");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Up * 1.15f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            Transform spinPart = null;
            if (kind == DynamicHazardKind.RollingBoulder)
            {
                var spinPivot = new GameObject("BoulderSpinPivot");
                spinPivot.transform.SetParent(root.transform, false);
                spinPart = spinPivot.transform;

                GameObject rockPrefab = biome == BikeRunBiome.SnowyAlpinePeak
                    ? (prefabCoastRock != null ? prefabCoastRock : prefabForestBoulder)
                    : (biome == BikeRunBiome.DesertCanyonRally && prefabDesertBoulder != null
                        ? prefabDesertBoulder
                        : (prefabForestBoulder != null ? prefabForestBoulder : prefabDesertBoulder));

                if (rockPrefab != null)
                {
                    // Real 1K Photoscanned PBR Craggy 3D Rock Boulder tumbling across the road!
                    Color? rockTint = biome == BikeRunBiome.SnowyAlpinePeak ? new Color(0.88f, 0.95f, 1.00f) : (Color?)null;
                    GameObject rockInst = SpawnCenteredChildModel(rockPrefab, spinPivot.transform, 2.55f, centerPivot: true);
                    if (rockInst != null && rockTint.HasValue)
                        StripCollidersAndApplyTint(rockInst, rockTint);
                }
                else
                {
                    var crystal = BikeRunMeshKit.CreateMeshObj("BoulderFaceted", spinPivot.transform, BikeRunMeshKit.GetHexCrate(),
                        matDesertSandstone != null ? matDesertSandstone : _gunmetalMat, castShadows: true);
                    crystal.transform.localScale = Vector3.one * 2.15f;
                }
            }
            else if (kind == DynamicHazardKind.SweepingLaser)
            {
                // Dual Plasma Core + Brushed Gunmetal Industrial Emitter Pylons!
                var outerBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                outerBeam.name = "LaserPlasmaBeam";
                outerBeam.transform.SetParent(root.transform, false);
                outerBeam.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                outerBeam.transform.localScale = new Vector3(0.18f, 1.68f, 0.18f);
                outerBeam.GetComponent<MeshRenderer>().sharedMaterial = _neonMagentaMat;
                DestroyCollider(outerBeam);

                for (int side = -1; side <= 1; side += 2)
                {
                    var turret = new GameObject(side < 0 ? "LaserEmitterL" : "LaserEmitterR");
                    turret.transform.SetParent(root.transform, false);
                    turret.transform.localPosition = new Vector3(side * 1.72f, -1.05f, 0f);

                    if (prefabPbrBarrels != null && prefabPbrBarrels.Length > 0 && prefabPbrBarrels[0] != null)
                    {
                        SpawnCenteredChildModel(prefabPbrBarrels[0], turret.transform, 1.35f, centerPivot: false);
                    }
                    else
                    {
                        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        post.transform.SetParent(turret.transform, false);
                        post.transform.localPosition = new Vector3(0f, 0.68f, 0f);
                        post.transform.localScale = new Vector3(0.46f, 0.68f, 0.46f);
                        post.GetComponent<MeshRenderer>().sharedMaterial = _gunmetalMat;
                        DestroyCollider(post);
                    }

                    var emitterRing = BikeRunMeshKit.CreateMeshObj("EmitterCollar", turret.transform, BikeRunMeshKit.GetTorusRing(), _chromeSteelMat, castShadows: true);
                    emitterRing.transform.localPosition = new Vector3(-side * 0.12f, 1.05f, 0f);
                    emitterRing.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    emitterRing.transform.localScale = Vector3.one * 0.28f;
                }
            }
            else
            {
                // Multi-Part 3D Carbon-Titanium Quad-Rotor Tactical Patrol Drone!
                var droneBody = BikeRunMeshKit.CreateMeshObj("DroneAeroHull", root.transform, BikeRunMeshKit.GetAeroFairing(), _gunmetalMat, castShadows: true);
                droneBody.transform.localScale = new Vector3(1.45f, 0.78f, 1.85f);

                var sensorEye = BikeRunMeshKit.CreateMeshObj("DroneOpticEye", root.transform, BikeRunMeshKit.GetTorusRing(), _turboOrbMat, castShadows: false);
                sensorEye.transform.localPosition = new Vector3(0f, 0.02f, 0.78f);
                sensorEye.transform.localScale = Vector3.one * 0.24f;

                var rotorRig = new GameObject("QuadRotorRig");
                rotorRig.transform.SetParent(root.transform, false);
                spinPart = rotorRig.transform;

                for (int q = 0; q < 4; q++)
                {
                    float ang = (45f + q * 90f) * Mathf.Deg2Rad;
                    Vector3 ductPos = new Vector3(Mathf.Cos(ang) * 0.96f, 0.08f, Mathf.Sin(ang) * 0.96f);

                    var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    arm.name = $"RotorArm_{q}";
                    arm.transform.SetParent(root.transform, false);
                    arm.transform.localPosition = ductPos * 0.52f;
                    arm.transform.localRotation = Quaternion.Euler(0f, -(45f + q * 90f), 0f);
                    arm.transform.localScale = new Vector3(0.95f, 0.08f, 0.12f);
                    arm.GetComponent<MeshRenderer>().sharedMaterial = _chromeSteelMat;
                    DestroyCollider(arm);

                    var shroud = BikeRunMeshKit.CreateMeshObj($"RotorDuct_{q}", root.transform, BikeRunMeshKit.GetTorusRing(), _chromeSteelMat, castShadows: true);
                    shroud.transform.localPosition = ductPos;
                    shroud.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    shroud.transform.localScale = Vector3.one * 0.36f;

                    var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    blade.name = $"RotorBlade_{q}";
                    blade.transform.SetParent(rotorRig.transform, false);
                    blade.transform.localPosition = ductPos;
                    blade.transform.localRotation = Quaternion.Euler(0f, q * 40f, 0f);
                    blade.transform.localScale = new Vector3(0.58f, 0.025f, 0.09f);
                    blade.GetComponent<MeshRenderer>().sharedMaterial = _gunmetalMat;
                    DestroyCollider(blade);
                }
            }

            var haz = root.AddComponent<BikeRunDynamicHazard>();
            haz.Initialize(kind, s.Position, s.Right, s.Up, dist, Mathf.Max(2.8f, trackWidth * 0.5f - 2.6f), 1.55f, phase, spinPart);
            _spawned.Add(root);
        }

        private void SpawnTunnelBox(Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            DestroyCollider(go);
        }

        private void BuildSkyClouds(BikeRunLevelData level)
        {
            if (prefabCloud == null) return;
            var rng = new System.Random(level.LevelNumber * 199 + 7);
            for (float d = 15f; d < trackLength + 40f; d += 48f)
            {
                TrackSample s = _spline.SampleAtDistance(d);
                Vector3 right = Vector3.Cross(Vector3.up, new Vector3(s.Forward.x, 0f, s.Forward.z).normalized);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 pos = s.Position + right * Mathf.Lerp(-55f, 55f, (float)rng.NextDouble()) + Vector3.up * Mathf.Lerp(26f, 44f, (float)rng.NextDouble());
                    SpawnScaledProp(prefabCloud, pos, Mathf.Lerp(5.5f, 10f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
                }
            }
        }

        private void BuildCoinsBoostsAndHazards(BikeRunLevelData level)
        {
            var rng = new System.Random(level.LevelNumber * 613 + 91);
            float maxLane = trackWidth * 0.5f - 2.2f;

            // (Center racing lines & FIA curbs are now rendered razor-sharp inside BikeRun/ModernRoad shader!)
            // 1. Curved Racing-Line Coin Ribbons (rewards smoothly carving around the apex!)
            for (float d = 20f; d < finishZ - 28f; d += 44f)
            {
                TrackSample mid = _spline.SampleAtDistance(d + 10f);
                float laneBias = Mathf.Clamp(mid.Curvature * 130f, -maxLane * 0.65f, maxLane * 0.65f);
                if (Mathf.Abs(laneBias) < 1.2f)
                    laneBias = (rng.Next(3) - 1) * (maxLane * 0.52f);

                for (int c = 0; c < 5; c++)
                {
                    float cd = d + c * 3.8f;
                    Vector3 pos = _spline.GetWorldPoint(cd, laneBias, 1.05f);
                    SpawnCoin(pos);
                }
            }

            // 3. Action-Dense Boost Pads, Barriers, Smashable Nitro Crates & Hazard Patches!
            for (float d = 48f; d < finishZ - 42f; d += 48f)
            {
                TrackSample curveSample = _spline.SampleAtDistance(d);
                float apexSide = Mathf.Abs(curveSample.Curvature) > 0.004f ? Mathf.Sign(curveSample.Curvature) : (rng.Next(2) == 0 ? -1f : 1f);
                float boostLane = apexSide * (maxLane * 0.56f);
                float obsLane = -apexSide * (maxLane * 0.34f);

                SpawnRoadObstacle(d, obsLane);
                SpawnBoostPad(d + 12f, boostLane);

                // Smashable Nitro Crate cluster on the thrilling line!
                float crateLane = (rng.Next(3) - 1) * (maxLane * 0.48f);
                SpawnSmashCrate(d + 24f, crateLane - 0.9f);
                SpawnSmashCrate(d + 24f, crateLane + 0.9f);

                if (Mathf.RoundToInt(d) % 96 < 48)
                    SpawnHazardPatch(d + 35f, -crateLane * 0.75f);
                else
                    SpawnRoadObstacle(d + 36f, crateLane * 0.58f);
            }

            // 4. Ground Cyan Turbo Speed Gates (Super dense in TurboBlitz Mode!)
            float gateSpacing = level.Mode == RaceStageMode.TurboBlitz ? 72f : 155f;
            for (float d = 75f; d < finishZ - 55f; d += gateSpacing)
            {
                float gateLane = (rng.Next(3) - 1) * (maxLane * 0.42f);
                SpawnTurboGate(d, gateLane);
            }

            // 5. Floating 3D Throwable Combat Weapons & Utility Pickups every ~92m!
            BikeRunPowerupType[] itemCycle =
            {
                BikeRunPowerupType.CrashHammer,
                BikeRunPowerupType.CryoSlowBomb,
                BikeRunPowerupType.Magnet,
                BikeRunPowerupType.EmpShockwave,
                BikeRunPowerupType.Shield,
                BikeRunPowerupType.CrashHammer,
                BikeRunPowerupType.GoldenOverclock,
                BikeRunPowerupType.TurboOrb
            };
            int pIdx = level.LevelNumber % itemCycle.Length;
            for (float d = 76f; d < finishZ - 68f; d += 92f)
            {
                float pLane = (rng.Next(3) - 1) * (maxLane * 0.45f);
                BikeRunPowerupType pType = itemCycle[pIdx % itemCycle.Length];
                SpawnPowerupOrb(d, pLane, pType);
                pIdx++;
            }

            // 6. Parabolic Coin Arcs + Glowing AERIAL SKY RINGS over every Ramp!
            var ramps = _spline.Ramps;
            for (int i = 0; i < ramps.Count; i++)
            {
                RampFeature r = ramps[i];
                if (r.StartZ > 16f)
                    SpawnBoostPad(r.StartZ - 4.5f, 0f);

                // Aerial Gold Sky Ring suspended right in the jump flight arc!
                float ringDist = r.PeakZ + (r.IsMegaJump ? 6.8f : 5.0f);
                float ringLift = r.IsMegaJump ? 4.3f : 3.1f;
                SpawnAerialSkyRing(ringDist, 0f, ringLift);

                int arcCoins = r.IsMegaJump ? 5 : 4;
                for (int c = 0; c < arcCoins; c++)
                {
                    float t = (c + 0.5f) / arcCoins;
                    float cd = Mathf.Lerp(r.PeakZ - 1.0f, r.PeakZ + (r.IsMegaJump ? 15f : 11f), t);
                    float arcLift = Mathf.Sin(t * Mathf.PI) * (r.IsMegaJump ? 4.2f : 3.0f);
                    Vector3 pos = _spline.GetWorldPoint(cd, 0f, 1.25f + arcLift);
                    SpawnCoin(pos);
                }
            }
        }

        private void SpawnCoin(Vector3 pos)
        {
            var go = new GameObject("CoinPickup");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 1.24f;

            // True Physically-Based 48-Tooth Milled 3D 24K Gold Medallion:
            // - Split-vertex flat normals + baked cavity AO + HDRI cubemap reflection (ZERO blurry neon halo soup!)
            BikeRunMeshKit.CreateMeshObj("CoinRimAndStar24K", go.transform, BikeRunMeshKit.GetSculptedCoinRimAndStar(), _coinMat, castShadows: true);
            BikeRunMeshKit.CreateMeshObj("CoinRecessedDish", go.transform, BikeRunMeshKit.GetSculptedCoinInnerDish(), _coinInnerMat, castShadows: true);

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.75f;

            var coin = go.AddComponent<BikeRunCoin>();
            _coins.Add(coin);
            _spawned.Add(go);
        }

        private void SpawnBoostPad(float dist, float laneX)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject("SpeedBoostPad");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + s.Up * 0.045f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            // Armored Dark Gunmetal 3D Road Deck + Brushed Chrome Side Rails so 3D Beveled Chevrons have real physical depth!
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "BoostArmorDeck";
            deck.transform.SetParent(root.transform, false);
            deck.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            deck.transform.localScale = new Vector3(3.45f, 0.05f, 5.45f);
            deck.GetComponent<MeshRenderer>().sharedMaterial = _gunmetalMat;
            DestroyCollider(deck);

            for (int side = -1; side <= 1; side += 2)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = side < 0 ? "BoostRailL" : "BoostRailR";
                rail.transform.SetParent(root.transform, false);
                rail.transform.localPosition = new Vector3(side * 1.68f, 0.085f, 0f);
                rail.transform.localScale = new Vector3(0.16f, 0.12f, 5.48f);
                rail.GetComponent<MeshRenderer>().sharedMaterial = _chromeSteelMat;
                DestroyCollider(rail);
            }

            // Triple Beveled Split-Normal 3D Chevron Speed Arrows (>>>)!
            Mesh chevMesh = BikeRunMeshKit.GetChevronArrow();
            for (int c = -1; c <= 1; c++)
            {
                var arrow = BikeRunMeshKit.CreateMeshObj($"BoostChevron_{c + 1}", root.transform, chevMesh, _boostMat, castShadows: false);
                arrow.transform.localPosition = new Vector3(0f, 0.052f, c * 1.62f);
                arrow.transform.localScale = new Vector3(1.68f, 1.15f, 1.28f);
            }

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(4.2f, 1.6f, 6.4f);
            col.center = new Vector3(0f, 0.8f, 0f);

            var pad = root.AddComponent<BikeRunBoostPad>();
            _boostPads.Add(pad);
            _spawned.Add(root);
        }

        private void SpawnHazardPatch(float dist, float laneX)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject("TerrainHazardPatch");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + s.Up * 0.02f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            // Real 1K Poly Haven Normal-Mapped 3D Rutted Terrain Mound (Snow/Ice, Desert Sand, or Muddy Gravel — NO flat brown cube!)
            Material patchMat = _activeBiome == BikeRunBiome.SnowyAlpinePeak
                ? (matSnowGround != null ? matSnowGround : _hazardMat)
                : ((_activeBiome == BikeRunBiome.DesertCanyonRally || _activeBiome == BikeRunBiome.PirateIslandLagoon)
                    ? (matDesertSand != null ? matDesertSand : _hazardMat)
                    : (matForestGravel != null ? matForestGravel : _hazardMat));

            BikeRunMeshKit.CreateMeshObj("RuttedTerrainMound3D", root.transform, BikeRunMeshKit.GetOrganicHazardMoundMesh(), patchMat, castShadows: false);

            // Real 3D Photoscanned Rocks / Tyres embedded along the edges of the rough patch for unmistakable 3D silhouette!
            GameObject edgeProp = (_activeBiome == BikeRunBiome.SunnySkateCity || _activeBiome == BikeRunBiome.GoldenRooftopSkypark || _activeBiome == BikeRunBiome.IndustrialFoundryDock)
                ? (prefabPbrOldTyre != null ? prefabPbrOldTyre : prefabForestBoulder)
                : (prefabForestBoulder != null ? prefabForestBoulder : prefabDesertBoulder);

            if (edgeProp != null)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var holder = new GameObject($"HazardEdgeProp_{side}");
                    holder.transform.SetParent(root.transform, false);
                    holder.transform.localPosition = new Vector3(side * 1.45f, 0.03f, side * 1.65f);
                    holder.transform.localRotation = Quaternion.Euler(edgeProp == prefabPbrOldTyre ? 90f : 0f, side * 38f, 0f);
                    SpawnCenteredChildModel(edgeProp, holder.transform, 0.68f, centerPivot: edgeProp == prefabPbrOldTyre);
                }
            }

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(3.8f, 1.5f, 7.2f);
            col.center = new Vector3(0f, 0.75f, 0f);

            root.AddComponent<BikeRunHazardPatch>();
            _spawned.Add(root);
        }

        private void SpawnRoadObstacle(float dist, float laneX)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject("RoadBarrierObstacle");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + s.Up * 0.03f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            int variant = Mathf.Abs(Mathf.RoundToInt(dist / 12f)) % 3;
            bool builtPbr = false;

            // Variant 0: Real 1K Photoscanned Weathered Concrete Jersey Road Barrier + Flanking Steel Drum!
            if (variant == 0 && prefabPbrRoadBarrier != null)
            {
                SpawnCenteredChildModel(prefabPbrRoadBarrier, root.transform, 2.25f, centerPivot: false);
                if (prefabPbrBarrels != null && prefabPbrBarrels.Length > 0 && prefabPbrBarrels[0] != null)
                {
                    var sideDrum = new GameObject("FlankSteelDrum");
                    sideDrum.transform.SetParent(root.transform, false);
                    sideDrum.transform.localPosition = new Vector3(1.22f, 0f, -0.15f);
                    SpawnCenteredChildModel(prefabPbrBarrels[0], sideDrum.transform, 0.98f, centerPivot: false);
                }
                builtPbr = true;
            }
            // Variant 1: Authentic 3D Motorsport Stacked Rubber Tyre-Wall Chicane!
            else if (variant == 1 && prefabPbrOldTyre != null)
            {
                Vector3[] tyreSlots =
                {
                    new Vector3(-0.62f, 0.14f, 0f),
                    new Vector3(-0.62f, 0.44f, 0.03f),
                    new Vector3( 0.62f, 0.14f, 0f),
                    new Vector3( 0.62f, 0.44f, -0.03f),
                    new Vector3( 0.00f, 0.56f, 0.06f)
                };
                for (int t = 0; t < tyreSlots.Length; t++)
                {
                    var th = new GameObject($"ChicaneTyre_{t}");
                    th.transform.SetParent(root.transform, false);
                    th.transform.localPosition = tyreSlots[t];
                    th.transform.localRotation = Quaternion.Euler(t == 4 ? 18f : 90f, t * 27f, 0f);
                    SpawnCenteredChildModel(prefabPbrOldTyre, th.transform, 0.96f, centerPivot: true);
                }
                builtPbr = true;
            }
            // Variant 2: Industrial Ribbed Steel Drum Cluster + Concrete / Urban Barrier!
            else if (prefabPbrBarrels != null && prefabPbrBarrels.Length > 0 && prefabPbrBarrels[0] != null)
            {
                float[] xs = { -0.68f, 0.0f, 0.68f };
                for (int b = 0; b < xs.Length; b++)
                {
                    GameObject bp = prefabPbrBarrels[(b + Mathf.Abs(Mathf.RoundToInt(dist))) % prefabPbrBarrels.Length];
                    if (bp == null) bp = prefabPbrBarrels[0];
                    var dh = new GameObject($"SteelDrum_{b}");
                    dh.transform.SetParent(root.transform, false);
                    dh.transform.localPosition = new Vector3(xs[b], 0f, (b == 1 ? -0.18f : 0.12f));
                    dh.transform.localRotation = Quaternion.Euler(0f, b * 48f, 0f);
                    SpawnCenteredChildModel(bp, dh.transform, 1.12f, centerPivot: false);
                }
                builtPbr = true;
            }

            if (!builtPbr && prefabRacingBarriers != null && prefabRacingBarriers.Length > 0)
            {
                GameObject bp = prefabRacingBarriers[Mathf.Abs(Mathf.RoundToInt(dist)) % prefabRacingBarriers.Length];
                if (bp != null)
                {
                    SpawnCenteredChildModel(bp, root.transform, 1.85f, centerPivot: false);
                    builtPbr = true;
                }
            }

            if (!builtPbr)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                bar.transform.localScale = new Vector3(2.3f, 0.7f, 0.45f);
                bar.GetComponent<MeshRenderer>().sharedMaterial = _gunmetalMat;
                DestroyCollider(bar);
            }

            var obs = root.AddComponent<BikeRunObstacle>();
            obs.distanceAlongTrack = dist;
            obs.lateralOffset = laneX;
            _spawned.Add(root);
        }

        private void SpawnAerialSkyRing(float dist, float laneX, float liftHeight)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject("AerialSkyRing");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + Vector3.up * liftHeight;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, Vector3.up);

            // Real 3D Minted 24K Gold Outer Hoop (with real metallic shadows & reflections!) + Crisp Inner Cyan Plasma Core!
            var outerRing = BikeRunMeshKit.CreateMeshObj("GoldMetallicHoop3D", root.transform, BikeRunMeshKit.GetTorusRing(), _coinMat, castShadows: true);
            outerRing.transform.localScale = Vector3.one * 2.55f;

            var innerRing = BikeRunMeshKit.CreateMeshObj("CyanPlasmaCore", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonCyanMat, castShadows: false);
            innerRing.transform.localScale = Vector3.one * 2.24f;

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 3.15f;

            var ring = root.AddComponent<BikeRunSkyRing>();
            ring.isGroundTurboGate = false;
            ring.coinReward = 8;
            ring.nitroReward = 45f;
            ring.timeBonusSeconds = 4.0f;
            _spawned.Add(root);
        }

        private void SpawnTurboGate(float dist, float laneX)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject("TurboSpeedGate");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + s.Up * 0.06f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            // Heavy Brushed-Gunmetal 3D Outer Truss Arch + Inner Cyan Plasma Tube + Brushed Chrome Pillar Bases!
            Mesh archOuter = BikeRunMeshKit.GetCurvedArchTube(2.65f, 3.85f, 0.25f);
            Mesh archInner = BikeRunMeshKit.GetCurvedArchTube(2.36f, 3.54f, 0.11f);
            BikeRunMeshKit.CreateMeshObj("GateTitaniumFrame", root.transform, archOuter, _gunmetalMat, castShadows: true);
            BikeRunMeshKit.CreateMeshObj("GatePlasmaCore", root.transform, archInner, _neonCyanMat, castShadows: false);

            // Physical Collision Pillars + Machined 3D Chrome Base Pedestals on Left (-2.65m) and Right (+2.65m)!
            for (int leg = -1; leg <= 1; leg += 2)
            {
                var legGo = new GameObject(leg < 0 ? "GateLeftPillarHit" : "GateRightPillarHit");
                legGo.transform.SetParent(root.transform, false);
                legGo.transform.localPosition = new Vector3(leg * 2.65f, 0f, 0f);

                var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plinth.name = "GateChromePlinth";
                plinth.transform.SetParent(legGo.transform, false);
                plinth.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                plinth.transform.localScale = new Vector3(0.76f, 0.24f, 0.76f);
                plinth.GetComponent<MeshRenderer>().sharedMaterial = _chromeSteelMat;
                DestroyCollider(plinth);

                var ph = legGo.AddComponent<BikeRunPillarHazard>();
                ph.distanceAlongTrack = dist;
                ph.lateralOffset = laneX + leg * 2.65f;
                ph.pillarRadius = 0.48f;
                ph.pillarHeight = 3.6f;
                ph.isBreakaway = false;
                ph.visualTarget = root.transform;
            }

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.8f, 0f);
            col.size = new Vector3(4.1f, 3.8f, 2.2f);

            var gate = root.AddComponent<BikeRunSkyRing>();
            gate.isGroundTurboGate = true;
            gate.coinReward = 6;
            gate.nitroReward = 28f;
            gate.timeBonusSeconds = 3.5f;
            _spawned.Add(root);
        }

        private void SpawnRoadSlalomPillar(float dist, float laneX, BikeRunBiome biome)
        {
            // Keep slalom pillars clear of jump ramps!
            for (int r = 0; r < _spline.Ramps.Count; r++)
            {
                if (dist >= _spline.Ramps[r].StartZ - 10f && dist <= _spline.Ramps[r].EndZ + 10f)
                    return;
            }

            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject("RoadSlalomPillar");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + s.Up * 0.05f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            bool useStoneColumn = (biome == BikeRunBiome.MedievalCastleKingdom
                || biome == BikeRunBiome.HauntedGraveyardHollow
                || biome == BikeRunBiome.DesertCanyonRally
                || biome == BikeRunBiome.PirateIslandLagoon);

            bool breakaway = !useStoneColumn;
            if (useStoneColumn && prefabStoneColumns != null && prefabStoneColumns.Length > 0)
            {
                GameObject colPref = prefabStoneColumns[Mathf.Abs(Mathf.RoundToInt(dist)) % prefabStoneColumns.Length];
                if (colPref != null)
                {
                    GameObject inst = Instantiate(colPref, root.transform);
                    inst.transform.localPosition = Vector3.zero;
                    float rawH = GetPrefabHeight(colPref, inst);
                    inst.transform.localScale = Vector3.one * Mathf.Clamp(3.6f / Mathf.Max(0.25f, rawH), 0.4f, 8f);
                    foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    {
                        if (Application.isPlaying) Destroy(c);
                        else DestroyImmediate(c);
                    }
                }
            }
            else
            {
                // Armored Motorsport Hazard Bollard Pylon with Glowing Neon Caution Stripes!
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                post.transform.localScale = new Vector3(0.76f, 1.35f, 0.76f);
                post.GetComponent<MeshRenderer>().sharedMaterial = matMetallic != null ? matMetallic : _startLineMat;
                DestroyCollider(post);

                for (int b = 0; b < 2; b++)
                {
                    var stripe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stripe.transform.SetParent(root.transform, false);
                    stripe.transform.localPosition = new Vector3(0f, 0.85f + b * 1.05f, 0f);
                    stripe.transform.localScale = new Vector3(0.84f, 0.18f, 0.84f);
                    stripe.GetComponent<MeshRenderer>().sharedMaterial = _turboOrbMat;
                    DestroyCollider(stripe);
                }
            }

            // Glowing Ground Warning Ring around the base of every road pillar!
            var baseRing = BikeRunMeshKit.CreateMeshObj("PillarWarningBase", root.transform, BikeRunMeshKit.GetThinTorusRim(), _turboOrbMat, castShadows: false);
            baseRing.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            baseRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            baseRing.transform.localScale = Vector3.one * 0.95f;

            var ph = root.AddComponent<BikeRunPillarHazard>();
            ph.distanceAlongTrack = dist;
            ph.lateralOffset = laneX;
            ph.pillarRadius = useStoneColumn ? 0.72f : 0.58f;
            ph.pillarHeight = useStoneColumn ? 3.6f : 2.8f;
            ph.isBreakaway = breakaway;
            ph.visualTarget = root.transform;

            _spawned.Add(root);
        }

        private void SpawnSmashCrate(float dist, float laneX)
        {
            TrackSample s = _spline.SampleAtDistance(dist);
            var root = new GameObject("SmashNitroCrate");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + s.Up * 0.04f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            GameObject cratePrefab = prefabPbrWoodenCrate != null ? prefabPbrWoodenCrate : prefabSmashBarrel;
            if (cratePrefab != null)
            {
                // Real 1K Photoscanned PBR Slatted Timber & Iron Supply Crate Stack!
                var bottom = new GameObject("TimberCrateBase");
                bottom.transform.SetParent(root.transform, false);
                SpawnCenteredChildModel(cratePrefab, bottom.transform, 1.42f, centerPivot: false);

                if (prefabPbrWoodenCrate != null)
                {
                    var top = new GameObject("TimberCrateTop");
                    top.transform.SetParent(root.transform, false);
                    top.transform.localPosition = new Vector3(0f, 0.58f, 0f);
                    top.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
                    SpawnCenteredChildModel(cratePrefab, top.transform, 1.18f, centerPivot: false);
                }
            }
            else
            {
                var crystal = BikeRunMeshKit.CreateMeshObj("CrateCore", root.transform, BikeRunMeshKit.GetHexCrate(), _crateMat, castShadows: true);
                crystal.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                crystal.transform.localScale = Vector3.one * 1.45f;
            }

            // Luminous HDR Golden Floor Ring + Subtle Warm Core Glow inside the slatted crate stack!
            var baseRing = BikeRunMeshKit.CreateMeshObj("CrateFloorRing", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonGoldGlowMat != null ? _neonGoldGlowMat : _coinMat, castShadows: false);
            baseRing.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            baseRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            baseRing.transform.localScale = Vector3.one * 0.98f;

            var innerGlow = BikeRunMeshKit.CreateMeshObj("CrateInnerBeacon", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonAmberGlowMat != null ? _neonAmberGlowMat : _crateMat, castShadows: false);
            innerGlow.transform.localPosition = new Vector3(0f, 0.54f, 0f);
            innerGlow.transform.localScale = Vector3.one * 0.62f;

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(1.65f, 1.75f, 1.65f);

            root.AddComponent<BikeRunSmashCrate>();
            _spawned.Add(root);
        }

        private void SpawnPowerupOrb(float dist, float laneX, BikeRunPowerupType pType)
        {
            TrackSample s = _spline.SampleAtDistance(dist);

            // Grounded 3D Brushed-Gunmetal Holographic Projector Pad bolted onto the asphalt underneath the floating 3D item!
            var padGo = new GameObject($"PowerupPad_{pType}");
            padGo.transform.SetParent(transform, false);
            padGo.transform.position = s.Position + s.Right * laneX + s.Up * 0.04f;
            padGo.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            var padBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            padBase.name = "ProjectorBase3D";
            padBase.transform.SetParent(padGo.transform, false);
            padBase.transform.localScale = new Vector3(1.42f, 0.045f, 1.42f);
            padBase.GetComponent<MeshRenderer>().sharedMaterial = _gunmetalMat;
            DestroyCollider(padBase);

            Material accentRimMat = GetPowerupNeonRingMat(pType);
            Material beamMat = GetPowerupBeamMat(pType);
            var padRing = BikeRunMeshKit.CreateMeshObj("ProjectorRim", padGo.transform, BikeRunMeshKit.GetThinTorusRim(), accentRimMat, castShadows: false);
            padRing.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            padRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            padRing.transform.localScale = Vector3.one * 0.92f;

            var padInnerRing = BikeRunMeshKit.CreateMeshObj("ProjectorInnerRim", padGo.transform, BikeRunMeshKit.GetThinTorusRim(), accentRimMat, castShadows: false);
            padInnerRing.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            padInnerRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            padInnerRing.transform.localScale = Vector3.one * 0.52f;

            // Translucent Vertical Holographic Light Pillar rising from the asphalt projector into the floating 3D pickup!
            if (beamMat != null)
            {
                var beamGo = BikeRunMeshKit.CreateMeshObj("HologramGlowBeam", padGo.transform, GetOrBuildHologramBeamMesh(), beamMat, castShadows: false);
                beamGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                beamGo.transform.localScale = new Vector3(1.15f, 2.35f, 1.15f);
            }
            _spawned.Add(padGo);

            var root = new GameObject($"Powerup_{pType}");
            root.transform.SetParent(transform, false);
            root.transform.position = s.Position + s.Right * laneX + s.Up * 1.48f;
            root.transform.rotation = Quaternion.LookRotation(s.Forward, Vector3.up);

            // Second Intersecting HDR Neon Energy Ring around every pickup so items pop unmistakably down the track!
            var outerEnergyHalo = BikeRunMeshKit.CreateMeshObj("PowerupNeonAuraRing", root.transform, BikeRunMeshKit.GetThinTorusRim(), accentRimMat, castShadows: false);
            outerEnergyHalo.transform.localRotation = Quaternion.Euler(26f, 0f, -24f);
            outerEnergyHalo.transform.localScale = Vector3.one * 1.24f;

            Transform spinGyro = null;
            if (pType == BikeRunPowerupType.CrashHammer)
            {
                // Real 1K Photoscanned PBR Forged-Steel & Hickory Sledgehammer!
                var tilt = new GameObject("Sledgehammer3D");
                tilt.transform.SetParent(root.transform, false);
                tilt.transform.localRotation = Quaternion.Euler(0f, 0f, -26f);

                if (prefabPbrSledgehammer != null)
                {
                    SpawnCenteredChildModel(prefabPbrSledgehammer, tilt.transform, 1.62f, centerPivot: true);
                }
                else
                {
                    var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    handle.transform.SetParent(tilt.transform, false);
                    handle.transform.localScale = new Vector3(0.14f, 0.62f, 0.14f);
                    handle.GetComponent<MeshRenderer>().sharedMaterial = _coinInnerMat;
                    DestroyCollider(handle);

                    var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    head.transform.SetParent(tilt.transform, false);
                    head.transform.localPosition = new Vector3(0f, 0.52f, 0f);
                    head.transform.localScale = new Vector3(0.88f, 0.36f, 0.40f);
                    head.GetComponent<MeshRenderer>().sharedMaterial = _gunmetalMat;
                    DestroyCollider(head);
                }

                var halo = BikeRunMeshKit.CreateMeshObj("HammerChromeGyro", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonAmberGlowMat != null ? _neonAmberGlowMat : _coinMat, castShadows: false);
                halo.transform.localRotation = Quaternion.Euler(62f, 0f, 32f);
                halo.transform.localScale = Vector3.one * 1.14f;
                spinGyro = halo.transform;
            }
            else if (pType == BikeRunPowerupType.CryoSlowBomb)
            {
                // 20-Facet Gunmetal Steel Naval Mine Casing + 12 Split-Normal Refractive 3D Ice Crystal Spikes!
                BikeRunMeshKit.GetSpikedCryoMineMeshes(out Mesh shellMesh, out Mesh spikesMesh);
                var shell = BikeRunMeshKit.CreateMeshObj("CryoMineShell3D", root.transform, shellMesh, _gunmetalMat, castShadows: true);
                shell.transform.localScale = Vector3.one * 1.18f;
                var spikes = BikeRunMeshKit.CreateMeshObj("CryoCrystalSpikes3D", root.transform, spikesMesh, _iceCrystalMat, castShadows: true);
                spikes.transform.localScale = Vector3.one * 1.18f;

                var frostRing = BikeRunMeshKit.CreateMeshObj("CryoChromeGyro", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonCyanMat, castShadows: false);
                frostRing.transform.localRotation = Quaternion.Euler(52f, 25f, 0f);
                frostRing.transform.localScale = Vector3.one * 1.16f;
                spinGyro = frostRing.transform;
            }
            else if (pType == BikeRunPowerupType.Magnet)
            {
                // Sculpted 3D Crimson-Enamel & Brushed-Chrome Horseshoe Magnet!
                BikeRunMeshKit.GetHorseshoeMagnetMeshes(out Mesh redBody, out Mesh chromeTips);
                var magPivot = new GameObject("HorseshoeMagnet3D");
                magPivot.transform.SetParent(root.transform, false);
                magPivot.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                magPivot.transform.localScale = Vector3.one * 1.38f;

                BikeRunMeshKit.CreateMeshObj("MagnetCrimsonArch", magPivot.transform, redBody, _magnetMat, castShadows: true);
                BikeRunMeshKit.CreateMeshObj("MagnetChromePoles", magPivot.transform, chromeTips, _chromeSteelMat, castShadows: true);

                var halo = BikeRunMeshKit.CreateMeshObj("MagnetFieldGyro", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonCyanMat, castShadows: false);
                halo.transform.localRotation = Quaternion.Euler(58f, 22f, 0f);
                halo.transform.localScale = Vector3.one * 1.10f;
                spinGyro = halo.transform;
            }
            else if (pType == BikeRunPowerupType.Shield)
            {
                // Real 1K Photoscanned PBR Riveted Steel & Wood Kite Shield!
                if (prefabPbrShield != null)
                {
                    var shHolder = new GameObject("KiteShield3D");
                    shHolder.transform.SetParent(root.transform, false);
                    shHolder.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                    SpawnCenteredChildModel(prefabPbrShield, shHolder.transform, 1.48f, centerPivot: true);
                }
                else
                {
                    var core = BikeRunMeshKit.CreateMeshObj("ShieldFacetedCore", root.transform, BikeRunMeshKit.GetHexCrate(), _shieldMat, castShadows: true);
                    core.transform.localScale = Vector3.one * 1.25f;
                }

                var halo = BikeRunMeshKit.CreateMeshObj("ShieldEmeraldGyro", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonEmeraldGlowMat != null ? _neonEmeraldGlowMat : _shieldMat, castShadows: false);
                halo.transform.localRotation = Quaternion.Euler(55f, 25f, 0f);
                halo.transform.localScale = Vector3.one * 1.14f;
                spinGyro = halo.transform;
            }
            else if (pType == BikeRunPowerupType.TurboOrb)
            {
                // Real 1K Photoscanned PBR Pressed-Steel Racing Fuel / Nitro Jerrycan!
                if (prefabPbrJerrycan != null)
                {
                    var canHolder = new GameObject("NitroJerrycan3D");
                    canHolder.transform.SetParent(root.transform, false);
                    canHolder.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                    SpawnCenteredChildModel(prefabPbrJerrycan, canHolder.transform, 1.34f, centerPivot: true);
                }
                else
                {
                    var core = BikeRunMeshKit.CreateMeshObj("TurboFacetedCore", root.transform, BikeRunMeshKit.GetHexCrate(), _turboOrbMat, castShadows: true);
                    core.transform.localScale = Vector3.one * 1.25f;
                }

                var halo = BikeRunMeshKit.CreateMeshObj("TurboChromeGyro", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonMagentaMat, castShadows: false);
                halo.transform.localRotation = Quaternion.Euler(54f, 30f, 0f);
                halo.transform.localScale = Vector3.one * 1.12f;
                spinGyro = halo.transform;
            }
            else if (pType == BikeRunPowerupType.EmpShockwave)
            {
                // Real 1K Photoscanned PBR Steel Tactical Munitions Case + Dual Intersecting Neon Violet/Cyan Tesla Coils!
                if (prefabPbrAmmoBox != null)
                {
                    var boxHolder = new GameObject("EmpMunitionBox3D");
                    boxHolder.transform.SetParent(root.transform, false);
                    boxHolder.transform.localRotation = Quaternion.Euler(14f, 24f, -12f);
                    SpawnCenteredChildModel(prefabPbrAmmoBox, boxHolder.transform, 1.18f, centerPivot: true);
                }
                else
                {
                    var core = BikeRunMeshKit.CreateMeshObj("EmpCore", root.transform, BikeRunMeshKit.GetHexCrate(), _gunmetalMat, castShadows: true);
                    core.transform.localScale = Vector3.one * 1.18f;
                }

                var r1 = BikeRunMeshKit.CreateMeshObj("EmpTeslaGyroA", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonVioletGlowMat != null ? _neonVioletGlowMat : _chromeSteelMat, castShadows: false);
                r1.transform.localRotation = Quaternion.Euler(48f, 20f, 0f);
                r1.transform.localScale = Vector3.one * 1.18f;
                var r2 = BikeRunMeshKit.CreateMeshObj("EmpTeslaGyroB", r1.transform, BikeRunMeshKit.GetThinTorusRim(), _neonCyanMat, castShadows: false);
                r2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                r2.transform.localScale = Vector3.one * 0.94f;
                spinGyro = r1.transform;
            }
            else // GoldenOverclock
            {
                // Royal Minted 3D 24K Gold Medallion + Radiant HDR Gold Crown Gyro!
                var medal = new GameObject("OverclockMedallion24K");
                medal.transform.SetParent(root.transform, false);
                medal.transform.localScale = Vector3.one * 1.38f;
                BikeRunMeshKit.CreateMeshObj("OverclockRimStar", medal.transform, BikeRunMeshKit.GetSculptedCoinRimAndStar(), _coinMat, castShadows: true);
                BikeRunMeshKit.CreateMeshObj("OverclockDish", medal.transform, BikeRunMeshKit.GetSculptedCoinInnerDish(), _coinInnerMat, castShadows: true);

                var crownRing = BikeRunMeshKit.CreateMeshObj("OverclockPlatinumGyro", root.transform, BikeRunMeshKit.GetThinTorusRim(), _neonGoldGlowMat != null ? _neonGoldGlowMat : _chromeSteelMat, castShadows: false);
                crownRing.transform.localRotation = Quaternion.Euler(50f, 35f, 0f);
                crownRing.transform.localScale = Vector3.one * 1.18f;
                spinGyro = crownRing.transform;
            }

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 2.05f;

            var pu = root.AddComponent<BikeRunPowerup>();
            pu.powerupType = pType;
            pu.counterSpinRing = spinGyro;
            _spawned.Add(root);
        }

        private void BuildSnowfallVfx()
        {
            var go = new GameObject("Snowfall_VFX");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 18f, 20f);
            _snowParticles = go.AddComponent<ParticleSystem>();
            var main = _snowParticles.main;
            main.startLifetime = 4.0f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            main.startColor = new Color(1f, 1f, 1f, 0.85f);
            main.maxParticles = 320;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = _snowParticles.emission;
            em.rateOverTime = 85f;
            var shape = _snowParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 2f, 48f);
            var vel = _snowParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.y = -5.5f;
            vel.x = -1.2f;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            Shader ps = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (ps != null)
            {
                Texture2D dot = BikeRunBikeController.CreateSoftDotTexture(64);
                var mat = new Material(ps);
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BaseMap", dot);
                mat.mainTexture = dot;
                pr.sharedMaterial = mat;
            }
            _spawned.Add(go);
        }

        private void SpawnArchTower(Vector3 pos, Vector3 scale, float yawDeg, Material mat, Material capMat)
        {
            var bldg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bldg.name = "SceneryTower";
            bldg.transform.SetParent(transform, false);
            bldg.transform.position = pos;
            bldg.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            bldg.transform.localScale = scale;
            bldg.GetComponent<MeshRenderer>().sharedMaterial = mat;
            DestroyCollider(bldg);
            _spawned.Add(bldg);

            if (capMat != null)
            {
                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.transform.SetParent(bldg.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.515f, 0f);
                cap.transform.localScale = new Vector3(1.04f, 0.03f, 1.04f);
                cap.GetComponent<MeshRenderer>().sharedMaterial = capMat;
                DestroyCollider(cap);
            }
        }

        private void SpawnMountainPeak(Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "MountainRidge";
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(28f, 45f, 22f);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            DestroyCollider(go);
            _spawned.Add(go);
        }

        private GameObject SpawnRoadsideProp(GameObject prefab, float splineDist, TrackSample s, Vector3 flatRight, Vector3 flatFwd,
            int side, float minEdgeClearance, float forwardOffset, float yDrop, float targetHeight, float yawDeg, Color? tint = null)
        {
            if (prefab == null) return null;

            GameObject inst = Instantiate(prefab, transform);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            PrefabBoundsInfo info = GetPrefabBoundsInfo(prefab, inst);
            float sc = Mathf.Clamp(targetHeight / Mathf.Max(0.22f, info.Size.y), 0.15f, 48f);

            // Compute exact horizontal bounding radius after scaling so NO building, tree, lamppost, or cliff can ever overhang the road!
            float halfFootprintRadius = 0.5f * Mathf.Sqrt(info.Size.x * info.Size.x + info.Size.z * info.Size.z) * sc;
            float halfW = trackWidth * 0.5f;
            float curveExtra = (side * s.Curvature > 0f) ? 4.2f : 0f;
            float requiredCenterOffset = halfW + Mathf.Max(1.8f, minEdgeClearance) + curveExtra + halfFootprintRadius;

            Vector3 worldPos = s.Position + flatRight * (side * requiredCenterOffset) + flatFwd * forwardOffset;
            worldPos.y = s.Position.y + yDrop;

            // Extra S-curve neighbour check (+/-18m along spline) so tight bends never intersect nearby props!
            float minSafeSq = (halfW + 1.8f + halfFootprintRadius);
            minSafeSq *= minSafeSq;
            for (int k = -1; k <= 1; k += 2)
            {
                float checkD = Mathf.Clamp(splineDist + k * 18f, 0f, trackLength);
                Vector3 nearRoad = _spline.SampleAtDistance(checkD).Position;
                Vector2 deltaXZ = new Vector2(worldPos.x - nearRoad.x, worldPos.z - nearRoad.z);
                float sq = deltaXZ.sqrMagnitude;
                if (sq < minSafeSq)
                {
                    float push = Mathf.Sqrt(minSafeSq) - Mathf.Sqrt(Mathf.Max(0.01f, sq)) + 1.2f;
                    worldPos += flatRight * (side * push);
                }
            }

            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 scaleVec = Vector3.one * sc;
            inst.transform.rotation = rot;
            inst.transform.localScale = scaleVec;
            inst.transform.position = worldPos - (rot * Vector3.Scale(info.BottomCenterOffset, scaleVec));

            StripCollidersAndApplyTint(inst, tint);
            _spawned.Add(inst);
            return inst;
        }

        private void SpawnScaledProp(GameObject prefab, Vector3 worldPos, float targetHeight, float yawDeg, Color? tint = null)
        {
            SpawnScaledPropReturn(prefab, worldPos, targetHeight, yawDeg, tint);
        }

        private GameObject SpawnScaledPropReturn(GameObject prefab, Vector3 worldPos, float targetHeight, float yawDeg, Color? tint = null)
        {
            if (prefab == null) return null;
            GameObject inst = Instantiate(prefab, transform);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            PrefabBoundsInfo info = GetPrefabBoundsInfo(prefab, inst);
            float s = Mathf.Clamp(targetHeight / Mathf.Max(0.22f, info.Size.y), 0.15f, 48f);

            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 scaleVec = Vector3.one * s;
            inst.transform.rotation = rot;
            inst.transform.localScale = scaleVec;
            inst.transform.position = worldPos - (rot * Vector3.Scale(info.BottomCenterOffset, scaleVec));

            StripCollidersAndApplyTint(inst, tint);
            _spawned.Add(inst);
            return inst;
        }

        private void StripCollidersAndApplyTint(GameObject inst, Color? tint)
        {
            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            if (tint.HasValue)
            {
                var mpb = new MaterialPropertyBlock();
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", tint.Value);
                    mpb.SetColor("baseColorFactor", tint.Value);
                    r.SetPropertyBlock(mpb);
                }
            }
        }

        private void SpawnSpanningArchProp(GameObject prefab, Vector3 worldPos, float minClearWidth, float targetHeight, float yawDeg)
        {
            if (prefab == null) return;
            GameObject inst = Instantiate(prefab, transform);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            PrefabBoundsInfo info = GetPrefabBoundsInfo(prefab, inst);
            bool spanAlongZ = info.Size.z > info.Size.x * 1.35f;
            float rawSpan = Mathf.Max(spanAlongZ ? info.Size.z : info.Size.x, 0.5f);
            float rawH = Mathf.Max(info.Size.y, 0.5f);

            float scaleY = Mathf.Clamp(targetHeight / rawH, 0.3f, 32f);
            // 1.48x outer-to-inner margin guarantees both side legs stand well OUTSIDE the road curbs!
            float scaleSpan = Mathf.Max(scaleY, Mathf.Clamp((minClearWidth * 1.48f) / rawSpan, 0.3f, 48f));
            Vector3 scaleVec = spanAlongZ
                ? new Vector3(scaleY, scaleY, scaleSpan)
                : new Vector3(scaleSpan, scaleY, scaleY);

            Quaternion rot = Quaternion.Euler(0f, spanAlongZ ? (yawDeg + 90f) : yawDeg, 0f);
            inst.transform.rotation = rot;
            inst.transform.localScale = scaleVec;
            inst.transform.position = worldPos - (rot * Vector3.Scale(info.BottomCenterOffset, scaleVec));

            StripCollidersAndApplyTint(inst, null);
            _spawned.Add(inst);
        }

        public GameObject SpawnCenteredChildModel(GameObject prefab, Transform parent, float targetMaxExtent, bool centerPivot)
        {
            if (prefab == null) return null;
            GameObject inst = Instantiate(prefab);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            PrefabBoundsInfo info = GetPrefabBoundsInfo(prefab, inst);
            float maxDim = Mathf.Max(0.12f, Mathf.Max(info.Size.x, Mathf.Max(info.Size.y, info.Size.z)));
            float sc = Mathf.Clamp(targetMaxExtent / maxDim, 0.15f, 28f);

            inst.transform.SetParent(parent, false);
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * sc;
            Vector3 pivotOffset = centerPivot ? info.CenterOffset : info.BottomCenterOffset;
            inst.transform.localPosition = -(pivotOffset * sc);

            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return inst;
        }

        private PrefabBoundsInfo GetPrefabBoundsInfo(GameObject prefab, GameObject instanceAtIdentity)
        {
            if (_prefabBounds.TryGetValue(prefab, out PrefabBoundsInfo cached))
                return cached;

            var rends = instanceAtIdentity.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0)
            {
                var fallback = new PrefabBoundsInfo
                {
                    Size = new Vector3(2f, 2f, 2f),
                    BottomCenterOffset = Vector3.zero,
                    CenterOffset = new Vector3(0f, 1f, 0f)
                };
                _prefabBounds[prefab] = fallback;
                return fallback;
            }

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
                b.Encapsulate(rends[i].bounds);

            var info = new PrefabBoundsInfo
            {
                Size = new Vector3(Mathf.Max(0.08f, b.size.x), Mathf.Max(0.08f, b.size.y), Mathf.Max(0.08f, b.size.z)),
                BottomCenterOffset = new Vector3(b.center.x, b.min.y, b.center.z),
                CenterOffset = b.center
            };
            _prefabBounds[prefab] = info;
            return info;
        }

        private float GetPrefabHeight(GameObject prefab, GameObject instance)
        {
            return GetPrefabBoundsInfo(prefab, instance).Size.y;
        }

        private static Material CreateMetal3DMat(
            Shader metalShader,
            Color baseCol,
            Color shadowCol,
            Color specCol,
            Color rimCol,
            float metallic,
            float smoothness,
            float envReflect = 1.45f,
            float brushStrength = 0.14f,
            float brushFreq = 48f,
            float rimStrength = 0.24f,
            float emissionBoost = 0f)
        {
            var m = new Material(metalShader);
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_ShadowTint", shadowCol);
            m.SetColor("_SpecTint", specCol);
            m.SetColor("_RimColor", rimCol);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_EnvReflect", envReflect);
            m.SetFloat("_BrushStrength", brushStrength);
            m.SetFloat("_BrushFreq", brushFreq);
            m.SetFloat("_RimStrength", rimStrength);
            m.SetFloat("_EmissionBoost", emissionBoost);
            m.enableInstancing = true;
            return m;
        }

        private void EnsureAccentMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");
            Shader metal3D = (matPbrMetallicTemplate != null && matPbrMetallicTemplate.shader != null)
                ? matPbrMetallicTemplate.shader
                : Shader.Find("BikeRun/PbrMetallic3D");
            if (metal3D == null) metal3D = urpLit;

            if (_coinMat == null)
            {
                // Radiant 24K Polished Minted Gold with Luminous HDR Golden Rim & Selective Bloom Sparkle!
                _coinMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(1.00f, 0.84f, 0.20f),
                    shadowCol: new Color(0.42f, 0.20f, 0.03f),
                    specCol: new Color(1.00f, 0.98f, 0.84f),
                    rimCol: new Color(1.00f, 0.92f, 0.45f),
                    metallic: 0.96f,
                    smoothness: 0.94f,
                    envReflect: 1.75f,
                    brushStrength: 0.08f,
                    brushFreq: 56f,
                    rimStrength: 0.72f,
                    emissionBoost: 0.58f);
            }

            if (_coinInnerMat == null)
            {
                // Satin Lathe-Brushed 22K Burnished Gold Recessed Dish with warm inner glow!
                _coinInnerMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.86f, 0.52f, 0.08f),
                    shadowCol: new Color(0.28f, 0.11f, 0.01f),
                    specCol: new Color(1.00f, 0.88f, 0.48f),
                    rimCol: new Color(1.00f, 0.68f, 0.16f),
                    metallic: 0.92f,
                    smoothness: 0.64f,
                    envReflect: 1.30f,
                    brushStrength: 0.20f,
                    brushFreq: 68f,
                    rimStrength: 0.34f,
                    emissionBoost: 0.26f);
            }

            if (_chromeSteelMat == null)
            {
                _chromeSteelMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.84f, 0.88f, 0.94f),
                    shadowCol: new Color(0.20f, 0.24f, 0.30f),
                    specCol: Color.white,
                    rimCol: new Color(0.76f, 0.90f, 1.00f),
                    metallic: 0.98f,
                    smoothness: 0.90f,
                    envReflect: 1.50f,
                    brushStrength: 0.10f,
                    brushFreq: 42f,
                    rimStrength: 0.18f);
            }

            if (_gunmetalMat == null)
            {
                _gunmetalMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.22f, 0.25f, 0.30f),
                    shadowCol: new Color(0.07f, 0.08f, 0.11f),
                    specCol: new Color(0.82f, 0.88f, 0.96f),
                    rimCol: new Color(0.38f, 0.52f, 0.70f),
                    metallic: 0.92f,
                    smoothness: 0.76f,
                    envReflect: 1.25f,
                    brushStrength: 0.15f,
                    brushFreq: 38f,
                    rimStrength: 0.14f);
            }

            if (_hauntedGroundMat == null)
            {
                _hauntedGroundMat = new Material(urpLit);
                _hauntedGroundMat.SetColor("_BaseColor", new Color(0.16f, 0.18f, 0.26f));
                _hauntedGroundMat.SetFloat("_Smoothness", 0.20f);
            }

            if (_lunarGroundMat == null)
            {
                _lunarGroundMat = new Material(urpLit);
                _lunarGroundMat.SetColor("_BaseColor", new Color(0.32f, 0.36f, 0.46f));
                _lunarGroundMat.SetFloat("_Smoothness", 0.24f);
            }

            if (_boostMat == null)
            {
                // Beveled Anodized Electric-Cyan Metal Chevrons with punchy HDR Neon Bloom!
                _boostMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.12f, 0.92f, 1.00f),
                    shadowCol: new Color(0.02f, 0.26f, 0.44f),
                    specCol: Color.white,
                    rimCol: new Color(0.55f, 1.00f, 1.00f),
                    metallic: 0.72f,
                    smoothness: 0.92f,
                    envReflect: 1.45f,
                    brushStrength: 0.05f,
                    rimStrength: 0.88f,
                    emissionBoost: 1.35f);
            }

            if (_hazardMat == null)
            {
                _hazardMat = new Material(urpLit);
                _hazardMat.SetColor("_BaseColor", new Color(0.38f, 0.26f, 0.15f));
                _hazardMat.SetFloat("_Smoothness", 0.34f);
            }

            if (_obstacleMat == null)
            {
                _obstacleMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.92f, 0.34f, 0.08f),
                    shadowCol: new Color(0.28f, 0.08f, 0.02f),
                    specCol: new Color(1.00f, 0.85f, 0.70f),
                    rimCol: new Color(1.00f, 0.55f, 0.20f),
                    metallic: 0.72f,
                    smoothness: 0.74f,
                    rimStrength: 0.16f);
            }

            if (_checkpointMat == null)
            {
                _checkpointMat = new Material(urpLit);
                _checkpointMat.SetColor("_BaseColor", new Color(0.12f, 0.72f, 1.0f));
                _checkpointMat.SetFloat("_Smoothness", 0.80f);
                _checkpointMat.EnableKeyword("_EMISSION");
                _checkpointMat.SetColor("_EmissionColor", new Color(0.08f, 0.45f, 0.75f));
            }

            if (_finishArchMat == null)
            {
                _finishArchMat = new Material(urpLit);
                _finishArchMat.SetColor("_BaseColor", new Color(0.14f, 0.82f, 0.42f));
                _finishArchMat.SetFloat("_Smoothness", 0.75f);
                _finishArchMat.EnableKeyword("_EMISSION");
                _finishArchMat.SetColor("_EmissionColor", new Color(0.05f, 0.35f, 0.16f));
            }

            if (_startLineMat == null)
            {
                _startLineMat = new Material(urpLit);
                _startLineMat.SetColor("_BaseColor", new Color(0.96f, 0.97f, 0.99f));
                _startLineMat.SetFloat("_Smoothness", 0.65f);
            }

            if (_forestGroundMat == null)
            {
                _forestGroundMat = new Material(urpLit);
                _forestGroundMat.SetColor("_BaseColor", new Color(0.28f, 0.46f, 0.24f));
                _forestGroundMat.SetFloat("_Smoothness", 0.18f);
            }

            if (matOceanWater == null)
            {
                matOceanWater = new Material(urpLit);
                matOceanWater.SetColor("_BaseColor", new Color(0.06f, 0.56f, 0.78f));
                matOceanWater.SetFloat("_Metallic", 0.15f);
                matOceanWater.SetFloat("_Smoothness", 0.92f);
            }

            if (_skyRingMat == null)
            {
                _skyRingMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(1.00f, 0.84f, 0.18f),
                    shadowCol: new Color(0.38f, 0.18f, 0.02f),
                    specCol: new Color(1.00f, 0.96f, 0.82f),
                    rimCol: new Color(1.00f, 0.92f, 0.42f),
                    metallic: 0.94f,
                    smoothness: 0.92f,
                    envReflect: 1.60f,
                    rimStrength: 0.82f,
                    emissionBoost: 0.88f);
            }

            if (_crateMat == null)
            {
                _crateMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(1.00f, 0.60f, 0.12f),
                    shadowCol: new Color(0.34f, 0.13f, 0.02f),
                    specCol: new Color(1.00f, 0.90f, 0.65f),
                    rimCol: new Color(1.00f, 0.78f, 0.28f),
                    metallic: 0.84f,
                    smoothness: 0.86f,
                    rimStrength: 0.74f,
                    emissionBoost: 0.72f);
            }

            if (_magnetMat == null)
            {
                // Crimson Enameled Horseshoe Magnet Steel with hot ruby HDR rim glow!
                _magnetMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.98f, 0.16f, 0.22f),
                    shadowCol: new Color(0.28f, 0.02f, 0.05f),
                    specCol: new Color(1.00f, 0.88f, 0.90f),
                    rimCol: new Color(1.00f, 0.42f, 0.50f),
                    metallic: 0.74f,
                    smoothness: 0.90f,
                    envReflect: 1.45f,
                    brushStrength: 0.07f,
                    rimStrength: 0.86f,
                    emissionBoost: 0.84f);
            }

            if (_shieldMat == null)
            {
                _shieldMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.16f, 0.95f, 0.54f),
                    shadowCol: new Color(0.03f, 0.26f, 0.13f),
                    specCol: new Color(0.88f, 1.00f, 0.94f),
                    rimCol: new Color(0.45f, 1.00f, 0.72f),
                    metallic: 0.88f,
                    smoothness: 0.92f,
                    rimStrength: 0.88f,
                    emissionBoost: 0.92f);
            }

            if (_turboOrbMat == null)
            {
                _turboOrbMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(1.00f, 0.26f, 0.16f),
                    shadowCol: new Color(0.30f, 0.04f, 0.02f),
                    specCol: new Color(1.00f, 0.86f, 0.78f),
                    rimCol: new Color(1.00f, 0.56f, 0.24f),
                    metallic: 0.86f,
                    smoothness: 0.90f,
                    rimStrength: 0.84f,
                    emissionBoost: 0.90f);
            }

            if (_neonCyanMat == null)
            {
                _neonCyanMat = new Material(urpLit);
                _neonCyanMat.SetColor("_BaseColor", new Color(0.14f, 0.96f, 1.00f));
                _neonCyanMat.SetFloat("_Smoothness", 0.92f);
                _neonCyanMat.EnableKeyword("_EMISSION");
                _neonCyanMat.SetColor("_EmissionColor", new Color(0.12f, 0.94f, 1.00f) * 2.95f);
            }

            if (_neonMagentaMat == null)
            {
                _neonMagentaMat = new Material(urpLit);
                _neonMagentaMat.SetColor("_BaseColor", new Color(1.00f, 0.24f, 0.56f));
                _neonMagentaMat.SetFloat("_Smoothness", 0.92f);
                _neonMagentaMat.EnableKeyword("_EMISSION");
                _neonMagentaMat.SetColor("_EmissionColor", new Color(1.00f, 0.22f, 0.52f) * 2.95f);
            }

            if (_neonGoldGlowMat == null)
            {
                _neonGoldGlowMat = new Material(urpLit);
                _neonGoldGlowMat.SetColor("_BaseColor", new Color(1.00f, 0.86f, 0.22f));
                _neonGoldGlowMat.SetFloat("_Smoothness", 0.92f);
                _neonGoldGlowMat.EnableKeyword("_EMISSION");
                _neonGoldGlowMat.SetColor("_EmissionColor", new Color(1.00f, 0.80f, 0.16f) * 2.85f);
            }

            if (_neonEmeraldGlowMat == null)
            {
                _neonEmeraldGlowMat = new Material(urpLit);
                _neonEmeraldGlowMat.SetColor("_BaseColor", new Color(0.16f, 1.00f, 0.56f));
                _neonEmeraldGlowMat.SetFloat("_Smoothness", 0.92f);
                _neonEmeraldGlowMat.EnableKeyword("_EMISSION");
                _neonEmeraldGlowMat.SetColor("_EmissionColor", new Color(0.14f, 0.96f, 0.48f) * 2.85f);
            }

            if (_neonAmberGlowMat == null)
            {
                _neonAmberGlowMat = new Material(urpLit);
                _neonAmberGlowMat.SetColor("_BaseColor", new Color(1.00f, 0.54f, 0.14f));
                _neonAmberGlowMat.SetFloat("_Smoothness", 0.92f);
                _neonAmberGlowMat.EnableKeyword("_EMISSION");
                _neonAmberGlowMat.SetColor("_EmissionColor", new Color(1.00f, 0.46f, 0.10f) * 2.95f);
            }

            if (_neonVioletGlowMat == null)
            {
                _neonVioletGlowMat = new Material(urpLit);
                _neonVioletGlowMat.SetColor("_BaseColor", new Color(0.76f, 0.28f, 1.00f));
                _neonVioletGlowMat.SetFloat("_Smoothness", 0.92f);
                _neonVioletGlowMat.EnableKeyword("_EMISSION");
                _neonVioletGlowMat.SetColor("_EmissionColor", new Color(0.72f, 0.24f, 1.00f) * 3.05f);
            }

            Shader partUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (partUnlit == null) partUnlit = Shader.Find("Sprites/Default");
            if (partUnlit != null && _holoBeamCyanMat == null)
            {
                _holoBeamCyanMat    = CreateAdditiveBeamMat(partUnlit, new Color(0.12f, 0.94f, 1.00f, 0.34f));
                _holoBeamGoldMat    = CreateAdditiveBeamMat(partUnlit, new Color(1.00f, 0.84f, 0.20f, 0.36f));
                _holoBeamAmberMat   = CreateAdditiveBeamMat(partUnlit, new Color(1.00f, 0.42f, 0.14f, 0.36f));
                _holoBeamEmeraldMat = CreateAdditiveBeamMat(partUnlit, new Color(0.16f, 0.98f, 0.52f, 0.34f));
                _holoBeamVioletMat  = CreateAdditiveBeamMat(partUnlit, new Color(0.76f, 0.28f, 1.00f, 0.36f));
            }

            if (_bridgeRedMat == null)
            {
                _bridgeRedMat = new Material(urpLit);
                _bridgeRedMat.SetColor("_BaseColor", new Color(0.86f, 0.20f, 0.14f));
                _bridgeRedMat.SetFloat("_Metallic", 0.35f);
                _bridgeRedMat.SetFloat("_Smoothness", 0.60f);
            }

            if (_iceCrystalMat == null)
            {
                // Refractive Faceted Arctic Crystal with intense electric-cyan frost bloom!
                _iceCrystalMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(0.48f, 0.94f, 1.00f),
                    shadowCol: new Color(0.06f, 0.28f, 0.54f),
                    specCol: Color.white,
                    rimCol: new Color(0.80f, 1.00f, 1.00f),
                    metallic: 0.34f,
                    smoothness: 0.96f,
                    envReflect: 1.75f,
                    brushStrength: 0.04f,
                    rimStrength: 0.95f,
                    emissionBoost: 1.05f);
            }

            if (_chevronMat == null)
            {
                _chevronMat = CreateMetal3DMat(
                    metal3D,
                    baseCol: new Color(1.00f, 0.76f, 0.14f),
                    shadowCol: new Color(0.36f, 0.16f, 0.02f),
                    specCol: new Color(1.00f, 0.95f, 0.78f),
                    rimCol: new Color(1.00f, 0.86f, 0.36f),
                    metallic: 0.85f,
                    smoothness: 0.88f,
                    rimStrength: 0.68f,
                    emissionBoost: 0.92f);
            }
        }

        private Material GetPowerupNeonRingMat(BikeRunPowerupType pType)
        {
            switch (pType)
            {
                case BikeRunPowerupType.CrashHammer:     return _neonAmberGlowMat != null ? _neonAmberGlowMat : _neonMagentaMat;
                case BikeRunPowerupType.TurboOrb:        return _neonMagentaMat;
                case BikeRunPowerupType.Shield:          return _neonEmeraldGlowMat != null ? _neonEmeraldGlowMat : _neonCyanMat;
                case BikeRunPowerupType.EmpShockwave:    return _neonVioletGlowMat != null ? _neonVioletGlowMat : _neonCyanMat;
                case BikeRunPowerupType.GoldenOverclock: return _neonGoldGlowMat != null ? _neonGoldGlowMat : _coinMat;
                default:                                 return _neonCyanMat;
            }
        }

        private Material GetPowerupBeamMat(BikeRunPowerupType pType)
        {
            switch (pType)
            {
                case BikeRunPowerupType.CrashHammer:
                case BikeRunPowerupType.TurboOrb:        return _holoBeamAmberMat;
                case BikeRunPowerupType.Shield:          return _holoBeamEmeraldMat;
                case BikeRunPowerupType.EmpShockwave:    return _holoBeamVioletMat;
                case BikeRunPowerupType.GoldenOverclock: return _holoBeamGoldMat;
                default:                                 return _holoBeamCyanMat;
            }
        }

        private static Material CreateAdditiveBeamMat(Shader partUnlit, Color tint)
        {
            var m = new Material(partUnlit);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // Additive
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.SetInt("_Cull", 0); // Both sides visible
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3005;
            m.SetColor("_BaseColor", Color.white);

            // Vertical soft-fade gradient texture so bottom at projector is bright and top fades smoothly to 0 alpha!
            var gradTex = new Texture2D(4, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
            {
                float t = y / 31f;
                float alpha = Mathf.Pow(1f - t, 1.85f) * tint.a;
                Color c = new Color(tint.r * 1.4f, tint.g * 1.4f, tint.b * 1.4f, alpha);
                for (int x = 0; x < 4; x++) gradTex.SetPixel(x, y, c);
            }
            gradTex.Apply(false, true);
            m.SetTexture("_BaseMap", gradTex);
            m.mainTexture = gradTex;
            return m;
        }

        private static Mesh GetOrBuildHologramBeamMesh()
        {
            if (_sharedBeamConeMesh != null) return _sharedBeamConeMesh;
            int segs = 18;
            float rBot = 0.62f, rTop = 0.88f, h = 1.0f;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float ang = u * Mathf.PI * 2f;
                float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                verts[i * 2]     = new Vector3(cs * rBot, 0f, sn * rBot);
                verts[i * 2 + 1] = new Vector3(cs * rTop, h,  sn * rTop);
                uvs[i * 2]       = new Vector2(u, 0f);
                uvs[i * 2 + 1]   = new Vector2(u, 1f);
            }
            for (int i = 0; i < segs; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                int ti = i * 6;
                tris[ti] = b0; tris[ti + 1] = t0; tris[ti + 2] = b1;
                tris[ti + 3] = b1; tris[ti + 4] = t0; tris[ti + 5] = t1;
            }
            _sharedBeamConeMesh = new Mesh { name = "HologramLightPillarMesh" };
            _sharedBeamConeMesh.vertices = verts;
            _sharedBeamConeMesh.uv = uvs;
            _sharedBeamConeMesh.triangles = tris;
            _sharedBeamConeMesh.RecalculateNormals();
            _sharedBeamConeMesh.RecalculateBounds();
            return _sharedBeamConeMesh;
        }

        private static void DestroyCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }
    }
}
