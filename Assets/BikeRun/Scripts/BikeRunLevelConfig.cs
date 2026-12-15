using UnityEngine;

namespace BikeRun
{
    public enum BikeRunBiome
    {
        SunnySkateCity = 0,         // Ch.1: Stadium Grandstands, Skyscrapers, Neon Cyan Tunnel
        MountainPineForest = 1,     // Ch.2: Towering Pines, Mountain Cliffs, Covered Timber Bridge
        PirateIslandLagoon = 2,     // Ch.3: Pirate Galleons, Palm Trees, Coastal Fortresses & Cannons
        DesertCanyonRally = 3,      // Ch.4: Red-Rock Cliffs, Saguaro Cacti, Pyramids & Sandstone Arches
        MedievalCastleKingdom = 4,  // Ch.5: Royal Castle Towers, Siege Catapults, Trebuchets & Pennants
        IndustrialFoundryDock = 5,  // Ch.6: Heavy Factories, Smokestack Chimneys & Molten Steel Arches
        SnowyAlpinePeak = 6,        // Ch.7: Snow-Capped Cliffs, Blizzard Snowfall & Glacial Aurora Cavern
        CarnivalCoasterPark = 7,    // Ch.8: Giant Steel Rollercoaster Loops, Hills & Festival Lights
        TropicalCoastalCliff = 8,   // Ch.9: Ocean Viaduct, Speedboats, Sailboats & Suspension Bridges
        HauntedGraveyardHollow = 9, // Ch.10: Gothic Crypts, Jack-O'-Lanterns, Obelisks & Twilight Mist
        GoldenRooftopSkypark = 10,  // Ch.11: Elevated Skybridge 24m above Glass Skyscraper Canyons
        LunarSpaceStation = 11      // Ch.12: Sci-Fi Glass Hangar Domes, Rovers, Radar Dishes & Craters
    }

    public enum RaceStageMode
    {
        PackRush = 0,     // Stage 1: 8-Rider high-speed sprint + Sky Rings & Fever Combos
        Elimination = 1,  // Stage 2: Knockout Survival — last place eliminated every 9s!
        TurboBlitz = 2,   // Stage 3: Countdown Clock + Turbo Speed Gates (+3.5s) & Sky Rings (+4s)!
        BossDuel = 3      // Stage 4: Chapter Boss Showdown riding an elite Vehicle Class!
    }

    public struct BikeRunLevelData
    {
        public int LevelNumber;       // 1 .. 48
        public int ChapterNumber;     // 1 .. 12
        public int StageInChapter;    // 1 .. 4 (Stage 4 = BOSS DUEL!)
        public RaceStageMode Mode;
        public string ModeLabel;
        public string ModeBrief;
        public bool IsBossStage;
        public string BossName;
        public VehicleBodyStyle BossVehicleStyle;
        public string Title;
        public string ChapterName;
        public string MapShortName;
        public string StarChallengeDesc;
        public int RecommendedPR;
        public BikeRunBiome Biome;
        public float TrackLength;
        public int RampCount;
        public float BaseRivalSpeed;
        public int BaseFinishReward;
        public Color SunColor;
        public float SunIntensity;
        public Vector3 SunEuler;
        public Color AmbientSkyColor;
        public Color AmbientEquatorColor;
        public Color FogColor;
        public Color SkyZenithColor;
        public Color SkyMidColor;
        public Color SkyHorizonColor;
        public bool HasSnowfall;
        public bool HasOceanWater;
    }

    /// <summary>
    /// 12 Distinct Real-3D Worlds x 4 Stages = 48 Hand-Tuned Campaign Levels!
    /// </summary>
    public static class BikeRunLevelConfig
    {
        public const int BiomeCount = 12;

        private static readonly string[] ChapterTitlesVi =
        {
            "ĐÔ THỊ SKATE",
            "RỪNG THÔNG ĐẠI NGÀN",
            "ĐẢO HẢI TẶC",
            "HẺM NÚI SA MẠC",
            "THÀNH CỔ HOÀNG GIA",
            "XƯỞNG ĐÚC THÉP",
            "ĐỈNH TUYẾT BẮC CỰC",
            "CÔNG VIÊN TÀU LƯỢN",
            "ĐÈO BIỂN NHIỆT ĐỚI",
            "THUNG LŨNG BÓNG ĐÊM",
            "CẦU KÍNH TRÊN MÂY",
            "TRẠM VŨ TRỤ MẶT TRĂNG"
        };

        private static readonly string[] ChapterTitlesEn =
        {
            "SKATE CITY",
            "ALPINE FOREST",
            "PIRATE LAGOON",
            "DESERT CANYON",
            "ROYAL CITADEL",
            "STEEL FOUNDRY",
            "ARCTIC PEAK",
            "COASTER PARK",
            "TROPICAL CLIFF",
            "SHADOW HOLLOW",
            "SKYPARK BRIDGE",
            "LUNAR STATION"
        };

        private static readonly string[] BossNamesVi =
        {
            "VUA ALEX",
            "THỢ SĂN KAI",
            "THUYỀN TRƯỞNG HẮC HẢI",
            "NỮ QUÁI MAYA",
            "LÃNH CHÚA VALEN",
            "VULCAN THÉP",
            "BĂNG VƯƠNG LEO",
            "QUÁI KIỆT BLITZ",
            "SÓNG THẦN ZOE",
            "BÓNG MA VEX",
            "QUÁN QUÂN NOVA",
            "PHI HÀNH ZERO"
        };

        private static readonly string[] BossNamesEn =
        {
            "KING ALEX",
            "RANGER KAI",
            "CAPTAIN BLACKTIDE",
            "CANYON MAYA",
            "LORD VALEN",
            "IRON VULCAN",
            "FROST KING LEO",
            "SHOWMAN BLITZ",
            "TIDAL ZOE",
            "PHANTOM VEX",
            "SKY ACE NOVA",
            "COMMANDER ZERO"
        };

        public static string GetBiomeDisplayName(BikeRunBiome biome)
        {
            int idx = Mathf.Clamp((int)biome, 0, ChapterTitlesVi.Length - 1);
            return BikeRunLocalization.IsVietnamese ? ChapterTitlesVi[idx] : ChapterTitlesEn[idx];
        }

        public static int GetFirstLevelOfBiome(BikeRunBiome biome)
        {
            return (int)biome * BikeRunProgression.StagesPerChapter + 1;
        }

        public static BikeRunLevelData GetLevel(int levelNumber)
        {
            int lv = Mathf.Clamp(levelNumber, 1, BikeRunProgression.MaxLevel);
            int chapterIdx = Mathf.Clamp((lv - 1) / BikeRunProgression.StagesPerChapter, 0, BiomeCount - 1);
            int stageInChap = ((lv - 1) % BikeRunProgression.StagesPerChapter) + 1;
            bool isBoss = stageInChap == BikeRunProgression.StagesPerChapter;

            BikeRunBiome biome = (BikeRunBiome)chapterIdx;
            bool vi = BikeRunLocalization.IsVietnamese;
            string mapName = vi ? ChapterTitlesVi[chapterIdx] : ChapterTitlesEn[chapterIdx];
            string bossName = vi ? BossNamesVi[chapterIdx] : BossNamesEn[chapterIdx];

            Color sunColor, ambientSky, ambientEq, fogColor;
            Color skyZenith, skyMid, skyHorizon;
            float sunIntensity;
            Vector3 sunEuler;
            bool hasSnow = false;
            bool hasOcean = false;

            switch (biome)
            {
                case BikeRunBiome.MountainPineForest:
                    sunColor = new Color(1.00f, 0.96f, 0.88f); sunIntensity = 1.85f; sunEuler = new Vector3(44f, -38f, 0f);
                    ambientSky = new Color(0.58f, 0.68f, 0.82f); ambientEq = new Color(0.54f, 0.62f, 0.56f);
                    fogColor = new Color(0.68f, 0.80f, 0.86f);
                    skyZenith = new Color(0.14f, 0.42f, 0.78f); skyMid = new Color(0.36f, 0.64f, 0.86f); skyHorizon = new Color(0.72f, 0.82f, 0.86f);
                    break;
                case BikeRunBiome.PirateIslandLagoon:
                    sunColor = new Color(1.00f, 0.96f, 0.84f); sunIntensity = 1.92f; sunEuler = new Vector3(50f, -28f, 0f);
                    ambientSky = new Color(0.58f, 0.76f, 0.90f); ambientEq = new Color(0.62f, 0.72f, 0.72f);
                    fogColor = new Color(0.64f, 0.86f, 0.92f);
                    skyZenith = new Color(0.08f, 0.44f, 0.82f); skyMid = new Color(0.24f, 0.72f, 0.88f); skyHorizon = new Color(0.72f, 0.90f, 0.90f);
                    hasOcean = true;
                    break;
                case BikeRunBiome.DesertCanyonRally:
                    sunColor = new Color(1.00f, 0.90f, 0.74f); sunIntensity = 1.92f; sunEuler = new Vector3(38f, -48f, 0f);
                    ambientSky = new Color(0.66f, 0.60f, 0.72f); ambientEq = new Color(0.68f, 0.56f, 0.48f);
                    fogColor = new Color(0.86f, 0.74f, 0.60f);
                    skyZenith = new Color(0.18f, 0.38f, 0.72f); skyMid = new Color(0.62f, 0.56f, 0.60f); skyHorizon = new Color(0.88f, 0.68f, 0.46f);
                    break;
                case BikeRunBiome.MedievalCastleKingdom:
                    sunColor = new Color(1.00f, 0.94f, 0.82f); sunIntensity = 1.84f; sunEuler = new Vector3(42f, 34f, 0f);
                    ambientSky = new Color(0.60f, 0.66f, 0.82f); ambientEq = new Color(0.58f, 0.60f, 0.54f);
                    fogColor = new Color(0.72f, 0.78f, 0.86f);
                    skyZenith = new Color(0.16f, 0.38f, 0.74f); skyMid = new Color(0.42f, 0.62f, 0.84f); skyHorizon = new Color(0.78f, 0.82f, 0.86f);
                    break;
                case BikeRunBiome.IndustrialFoundryDock:
                    sunColor = new Color(1.00f, 0.82f, 0.64f); sunIntensity = 1.82f; sunEuler = new Vector3(32f, -56f, 0f);
                    ambientSky = new Color(0.62f, 0.56f, 0.64f); ambientEq = new Color(0.66f, 0.52f, 0.44f);
                    fogColor = new Color(0.78f, 0.64f, 0.56f);
                    skyZenith = new Color(0.22f, 0.28f, 0.46f); skyMid = new Color(0.58f, 0.46f, 0.48f); skyHorizon = new Color(0.88f, 0.60f, 0.42f);
                    break;
                case BikeRunBiome.SnowyAlpinePeak:
                    sunColor = new Color(0.96f, 0.98f, 1.00f); sunIntensity = 1.68f; sunEuler = new Vector3(44f, 28f, 0f);
                    ambientSky = new Color(0.60f, 0.70f, 0.84f); ambientEq = new Color(0.60f, 0.66f, 0.76f);
                    fogColor = new Color(0.76f, 0.85f, 0.94f);
                    skyZenith = new Color(0.12f, 0.38f, 0.76f); skyMid = new Color(0.34f, 0.64f, 0.86f); skyHorizon = new Color(0.74f, 0.84f, 0.92f);
                    hasSnow = true;
                    break;
                case BikeRunBiome.CarnivalCoasterPark:
                    sunColor = new Color(1.00f, 0.88f, 0.74f); sunIntensity = 1.90f; sunEuler = new Vector3(36f, 44f, 0f);
                    ambientSky = new Color(0.66f, 0.60f, 0.82f); ambientEq = new Color(0.66f, 0.58f, 0.68f);
                    fogColor = new Color(0.84f, 0.70f, 0.78f);
                    skyZenith = new Color(0.20f, 0.30f, 0.72f); skyMid = new Color(0.64f, 0.46f, 0.70f); skyHorizon = new Color(0.92f, 0.64f, 0.52f);
                    break;
                case BikeRunBiome.TropicalCoastalCliff:
                    sunColor = new Color(1.00f, 0.97f, 0.90f); sunIntensity = 1.90f; sunEuler = new Vector3(48f, -24f, 0f);
                    ambientSky = new Color(0.60f, 0.72f, 0.88f); ambientEq = new Color(0.58f, 0.70f, 0.78f);
                    fogColor = new Color(0.68f, 0.84f, 0.94f);
                    skyZenith = new Color(0.10f, 0.40f, 0.80f); skyMid = new Color(0.26f, 0.66f, 0.88f); skyHorizon = new Color(0.72f, 0.86f, 0.92f);
                    hasOcean = true;
                    break;
                case BikeRunBiome.HauntedGraveyardHollow:
                    sunColor = new Color(0.76f, 0.86f, 1.00f); sunIntensity = 1.54f; sunEuler = new Vector3(34f, -40f, 0f);
                    ambientSky = new Color(0.42f, 0.38f, 0.64f); ambientEq = new Color(0.38f, 0.46f, 0.54f);
                    fogColor = new Color(0.34f, 0.32f, 0.52f);
                    skyZenith = new Color(0.08f, 0.07f, 0.22f); skyMid = new Color(0.22f, 0.18f, 0.42f); skyHorizon = new Color(0.40f, 0.36f, 0.58f);
                    break;
                case BikeRunBiome.GoldenRooftopSkypark:
                    sunColor = new Color(1.00f, 0.84f, 0.66f); sunIntensity = 1.86f; sunEuler = new Vector3(30f, -52f, 0f);
                    ambientSky = new Color(0.60f, 0.56f, 0.76f); ambientEq = new Color(0.64f, 0.54f, 0.64f);
                    fogColor = new Color(0.80f, 0.66f, 0.72f);
                    skyZenith = new Color(0.18f, 0.24f, 0.58f); skyMid = new Color(0.56f, 0.40f, 0.62f); skyHorizon = new Color(0.88f, 0.58f, 0.46f);
                    break;
                case BikeRunBiome.LunarSpaceStation:
                    sunColor = new Color(0.88f, 0.96f, 1.00f); sunIntensity = 1.76f; sunEuler = new Vector3(40f, 52f, 0f);
                    ambientSky = new Color(0.38f, 0.54f, 0.78f); ambientEq = new Color(0.40f, 0.48f, 0.64f);
                    fogColor = new Color(0.18f, 0.28f, 0.46f);
                    skyZenith = new Color(0.03f, 0.06f, 0.16f); skyMid = new Color(0.08f, 0.20f, 0.42f); skyHorizon = new Color(0.22f, 0.46f, 0.72f);
                    break;
                default:
                    sunColor = new Color(1.00f, 0.97f, 0.91f); sunIntensity = 1.88f; sunEuler = new Vector3(46f, -34f, 0f);
                    ambientSky = new Color(0.62f, 0.72f, 0.86f); ambientEq = new Color(0.58f, 0.62f, 0.68f);
                    fogColor = new Color(0.74f, 0.84f, 0.94f);
                    skyZenith = new Color(0.12f, 0.40f, 0.78f); skyMid = new Color(0.34f, 0.64f, 0.88f); skyHorizon = new Color(0.74f, 0.84f, 0.92f);
                    break;
            }

            // Smoothly balanced Power-Gate PR & Rival Speed curve across all 48 stages (12 Chapters / 4 Cups)!
            int recPR = 102 + (lv - 1) * 11 + (isBoss ? 14 : 0);

            RaceStageMode mode = (RaceStageMode)(stageInChap - 1);
            string modeLabel, modeBrief, starChallenge;
            switch (mode)
            {
                case RaceStageMode.Elimination:
                    modeLabel = vi ? "ĐUA LOẠI TRỪ" : "KNOCKOUT";
                    modeBrief = vi ? "Không có vạch đích! Trụ lại cuối cùng (1/8) để thắng!" : "No finish line! Outlast all 7 rivals as Last Rider Standing!";
                    starChallenge = vi ? "Trụ lại cuối cùng + Hạ gục 4 đối thủ" : "Last Rider Standing + 4 Takedowns";
                    break;
                case RaceStageMode.TurboBlitz:
                    modeLabel = vi ? "ĐUA TÍNH GIỜ" : "TURBO BLITZ";
                    modeBrief = vi ? "Bay qua Cổng Turbo & Vòng Vàng cộng giây!" : "Fly through Turbo Gates & Sky Rings for bonus time!";
                    starChallenge = vi ? "Về Hạng 1 + Qua 3 Cổng/Vòng" : "Finish 1st + Pass 3 Gates/Rings";
                    break;
                case RaceStageMode.BossDuel:
                    modeLabel = vi ? "QUYẾT ĐẤU TRÙM" : "BOSS DUEL";
                    modeBrief = vi ? $"Đánh bại {bossName} giành Hạng 1 mở Chương mới!" : $"Beat {bossName} in 1st place to unlock next World!";
                    starChallenge = vi ? $"Hạ {bossName} & cán đích Hạng 1" : $"Wreck {bossName} & finish 1st";
                    break;
                default:
                    modeLabel = vi ? "ĐUA TỐC ĐỘ" : "PACK RUSH";
                    modeBrief = vi ? "Đua 8 tay đua • Về Top 3 để qua màn!" : "8-rider sprint • Finish Top 3 to advance!";
                    starChallenge = vi ? "Về Hạng 1 + Đạt chuỗi 5 Combo" : "Finish 1st + Reach 5x Combo";
                    break;
            }

            float aceSpeed = 17.4f + (lv - 1) * 0.24f + (isBoss ? 0.95f : 0f);
            bool isElim = mode == RaceStageMode.Elimination;
            float baseTrackLen = 780f + Mathf.Min(chapterIdx, 7) * 58f + (stageInChap - 1) * 32f + (isBoss ? 80f : 0f);
            // Finishless Last-Rider-Standing Elimination stretches 2,550m+ of continuous road, ramps & weapons so no finish line ever interrupts the survival battle!
            float trackLength = isElim ? Mathf.Max(2550f, baseTrackLen * 2.85f) : baseTrackLen;
            int rampCount = isElim
                ? (20 + (chapterIdx / 2))
                : (7 + (chapterIdx / 2) + (mode == RaceStageMode.TurboBlitz ? 2 : 0));
            int reward = (75 + (lv - 1) * 22) + (isBoss ? 110 : 0);

            VehicleBodyStyle bossStyle = (VehicleBodyStyle)Mathf.Clamp(chapterIdx / 2, 0, 5);

            string title = isBoss
                ? (vi ? $"CHƯƠNG {chapterIdx + 1} • TRÙM {bossName}" : $"CH.{chapterIdx + 1} • BOSS {bossName}")
                : (vi ? $"MÀN {chapterIdx + 1}-{stageInChap} • {modeLabel}" : $"STAGE {chapterIdx + 1}-{stageInChap} • {modeLabel}");

            return new BikeRunLevelData
            {
                LevelNumber = lv,
                ChapterNumber = chapterIdx + 1,
                StageInChapter = stageInChap,
                Mode = mode,
                ModeLabel = modeLabel,
                ModeBrief = modeBrief,
                IsBossStage = isBoss,
                BossName = bossName,
                BossVehicleStyle = bossStyle,
                Title = title,
                ChapterName = vi ? $"CHƯƠNG {chapterIdx + 1}/{BiomeCount}: {mapName}" : $"CH.{chapterIdx + 1}/{BiomeCount}: {mapName}",
                MapShortName = mapName,
                StarChallengeDesc = starChallenge,
                RecommendedPR = recPR,
                Biome = biome,
                TrackLength = trackLength,
                RampCount = rampCount,
                BaseRivalSpeed = aceSpeed,
                BaseFinishReward = reward,
                SunColor = sunColor,
                SunIntensity = sunIntensity,
                SunEuler = sunEuler,
                AmbientSkyColor = ambientSky,
                AmbientEquatorColor = ambientEq,
                FogColor = fogColor,
                SkyZenithColor = skyZenith,
                SkyMidColor = skyMid,
                SkyHorizonColor = skyHorizon,
                HasSnowfall = hasSnow,
                HasOceanWater = hasOcean
            };
        }
    }
}
