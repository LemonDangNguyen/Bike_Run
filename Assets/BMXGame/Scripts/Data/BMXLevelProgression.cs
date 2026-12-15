using System;
using UnityEngine;

namespace BMXGame.Data
{
    [Serializable]
    public class BMXLevelDefinition
    {
        public int levelNumber;
        public string levelName;
        public string biomeName;
        public string difficultyLabel;
        public string sceneName;
        public float aiSpeedBonus;
        public float rewardMultiplier;
        public float recommendedSpeedKmh;
        public Color themeColor;
    }

    /// <summary>
    /// 9-Stage Career Level Progression (3 Real Biomes x 3 Stages):
    /// - Tracks Star Ratings (0-3 Stars per stage), Unlock state, and Daily Reward claim
    /// - Passes active stage parameters cleanly into BMXRaceManager when loading a track scene
    /// </summary>
    public static class BMXLevelProgression
    {
        private const string StarsPrefix = "BMX_LevelStars_";
        private const string HighestUnlockedKey = "BMX_HighestUnlockedLevel";
        private const string LastDailyKey = "BMX_LastDailyRewardDay";

        public static int SelectedLevelNumber { get; set; } = 1;

        public static readonly BMXLevelDefinition[] Levels =
        {
            // BIOME 1: ALPINE CANYON (DAY)
            new BMXLevelDefinition
            {
                levelNumber = 1, levelName = "ALPINE WARMUP", biomeName = "SKYLINE CANYON",
                difficultyLabel = "EASY", sceneName = "BMX_Extreme_Track1",
                aiSpeedBonus = -0.8f, rewardMultiplier = 1.0f, recommendedSpeedKmh = 35f,
                themeColor = new Color(0.18f, 0.78f, 0.96f)
            },
            new BMXLevelDefinition
            {
                levelNumber = 2, levelName = "PINE VALLEY JUMP", biomeName = "SKYLINE CANYON",
                difficultyLabel = "EASY+", sceneName = "BMX_Extreme_Track1",
                aiSpeedBonus = 0.5f, rewardMultiplier = 1.15f, recommendedSpeedKmh = 40f,
                themeColor = new Color(0.16f, 0.72f, 0.88f)
            },
            new BMXLevelDefinition
            {
                levelNumber = 3, levelName = "CANYON BOSS GATE", biomeName = "SKYLINE CANYON",
                difficultyLabel = "POWER GATE", sceneName = "BMX_Extreme_Track1",
                aiSpeedBonus = 1.6f, rewardMultiplier = 1.35f, recommendedSpeedKmh = 45f,
                themeColor = new Color(0.14f, 0.62f, 0.85f)
            },

            // BIOME 2: SUNSET RIDGE (GOLDEN HOUR)
            new BMXLevelDefinition
            {
                levelNumber = 4, levelName = "RED MESA SPRINT", biomeName = "SUNSET RIDGE",
                difficultyLabel = "MEDIUM", sceneName = "BMX_Sunset_Track2",
                aiSpeedBonus = 1.4f, rewardMultiplier = 1.40f, recommendedSpeedKmh = 47.5f,
                themeColor = new Color(0.96f, 0.54f, 0.18f)
            },
            new BMXLevelDefinition
            {
                levelNumber = 5, levelName = "TRIPLE CLIFF DROP", biomeName = "SUNSET RIDGE",
                difficultyLabel = "MEDIUM+", sceneName = "BMX_Sunset_Track2",
                aiSpeedBonus = 2.4f, rewardMultiplier = 1.55f, recommendedSpeedKmh = 52.5f,
                themeColor = new Color(0.94f, 0.44f, 0.16f)
            },
            new BMXLevelDefinition
            {
                levelNumber = 6, levelName = "SUNSET CHAMPION", biomeName = "SUNSET RIDGE",
                difficultyLabel = "POWER GATE", sceneName = "BMX_Sunset_Track2",
                aiSpeedBonus = 3.2f, rewardMultiplier = 1.75f, recommendedSpeedKmh = 57.5f,
                themeColor = new Color(0.90f, 0.32f, 0.18f)
            },

            // BIOME 3: NEON PEAK (NIGHT)
            new BMXLevelDefinition
            {
                levelNumber = 7, levelName = "MIDNIGHT CHICANE", biomeName = "NEON PEAK",
                difficultyLabel = "HARD", sceneName = "BMX_Night_Track3",
                aiSpeedBonus = 2.8f, rewardMultiplier = 1.85f, recommendedSpeedKmh = 62.5f,
                themeColor = new Color(0.76f, 0.24f, 0.96f)
            },
            new BMXLevelDefinition
            {
                levelNumber = 8, levelName = "HYPER SKY RAMP", biomeName = "NEON PEAK",
                difficultyLabel = "PRO", sceneName = "BMX_Night_Track3",
                aiSpeedBonus = 3.8f, rewardMultiplier = 2.10f, recommendedSpeedKmh = 70f,
                themeColor = new Color(0.84f, 0.18f, 0.88f)
            },
            new BMXLevelDefinition
            {
                levelNumber = 9, levelName = "LEGENDARY SUMMIT", biomeName = "NEON PEAK",
                difficultyLabel = "FINAL BOSS", sceneName = "BMX_Night_Track3",
                aiSpeedBonus = 4.6f, rewardMultiplier = 2.50f, recommendedSpeedKmh = 75f,
                themeColor = new Color(1.0f, 0.78f, 0.14f)
            }
        };

        public static BMXLevelDefinition GetLevel(int levelNumber)
        {
            int idx = Mathf.Clamp(levelNumber - 1, 0, Levels.Length - 1);
            return Levels[idx];
        }

        public static BMXLevelDefinition GetSelectedLevel() => GetLevel(SelectedLevelNumber);

        public static int GetStars(int levelNumber)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(StarsPrefix + levelNumber, 0), 0, 3);
        }

        public static int GetTotalStars()
        {
            int total = 0;
            for (int i = 1; i <= Levels.Length; i++) total += GetStars(i);
            return total;
        }

        public static bool IsLevelUnlocked(int levelNumber)
        {
            // Keep Level 1, 4, 7 unlocked by default so player can immediately test all 3 realistic biomes!
            if (levelNumber == 1 || levelNumber == 4 || levelNumber == 7) return true;
            int highest = PlayerPrefs.GetInt(HighestUnlockedKey, 1);
            return levelNumber <= highest;
        }

        public static void RecordLevelCompletion(int levelNumber, int finishRank)
        {
            int earnedStars = finishRank == 1 ? 3 : (finishRank == 2 ? 2 : 1);
            int prevStars = GetStars(levelNumber);
            if (earnedStars > prevStars)
            {
                PlayerPrefs.SetInt(StarsPrefix + levelNumber, earnedStars);
            }

            int highest = PlayerPrefs.GetInt(HighestUnlockedKey, 1);
            if (levelNumber + 1 > highest && levelNumber < Levels.Length)
            {
                PlayerPrefs.SetInt(HighestUnlockedKey, levelNumber + 1);
            }
            PlayerPrefs.Save();
        }

        public static bool CanClaimDailyReward()
        {
            string today = DateTime.UtcNow.ToString("yyyyMMdd");
            return PlayerPrefs.GetString(LastDailyKey, "") != today;
        }

        public static bool TryClaimDailyReward(out string message)
        {
            if (!CanClaimDailyReward())
            {
                message = "DAILY REWARD ALREADY CLAIMED TODAY!";
                return false;
            }
            PlayerPrefs.SetString(LastDailyKey, DateTime.UtcNow.ToString("yyyyMMdd"));
            PlayerPrefs.Save();
            BMXEconomySystem.AddResources(deltaCoins: 300, deltaGems: 15, deltaCommonParts: 4, deltaRareBlueprints: 1);
            message = "DAILY BONUS: +$300 | +15 GEMS | +4 PARTS | +1 ★ RARE!";
            return true;
        }
    }
}
