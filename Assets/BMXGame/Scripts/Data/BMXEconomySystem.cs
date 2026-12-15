using System;
using UnityEngine;

namespace BMXGame.Data
{
    public enum BikeRarityTier
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3
    }

    public enum ChestType
    {
        Normal = 0,
        Silver = 1,
        Gold = 2
    }

    public struct ChestRewardResult
    {
        public string label;
        public int coins;
        public int gems;
        public int commonParts;
        public int rareBlueprints;
        public bool triggeredPity;
    }

    [Serializable]
    public class EconomyConfigData
    {
        public string economyVersion = "1.0.0";
        public int maxLevel = 20;
        public ScalingData scaling = new ScalingData();
        public StatsData stats = new StatsData();
        public BreakthroughData[] breakthroughs = new[]
        {
            new BreakthroughData { atLevel = 5, nextTier = "Rare", rarePartsRequired = 2 },
            new BreakthroughData { atLevel = 10, nextTier = "Epic", rarePartsRequired = 5 },
            new BreakthroughData { atLevel = 15, nextTier = "Legendary", rarePartsRequired = 10 }
        };
        public int pityThreshold = 10;
    }

    [Serializable]
    public class ScalingData
    {
        public int baseCostXu = 100;
        public float costGrowthRate = 1.25f;
        public int roundUnit = 10;
        public int baseRewardXu = 80;
        public int rewardStepXu = 40;
        public int baseCommonParts = 2;
        public int commonPartsStep = 1;
    }

    [Serializable]
    public class StatCurveData
    {
        public float @base;
        public float step;
        public string unit;
    }

    [Serializable]
    public class StatsData
    {
        public StatCurveData speed = new StatCurveData { @base = 35.0f, step = 2.5f, unit = "km/h" };
        public StatCurveData trick = new StatCurveData { @base = 180f, step = 12f, unit = "deg/s" };
        public StatCurveData grip = new StatCurveData { @base = 50f, step = 5f, unit = "pts" };
    }

    [Serializable]
    public class BreakthroughData
    {
        public int atLevel;
        public string nextTier;
        public int rarePartsRequired;
    }

    /// <summary>
    /// Implements the full 20-Level GDD Economy:
    /// - 4 currencies: Coins, Gems, Common Parts, Rare Blueprints
    /// - Linear stat scaling vs Exponential cost scaling (1.25x, rounded to 10, max 27,360 Coins)
    /// - Breakthrough tiers at Lv.5 (Rare), Lv.10 (Epic), Lv.15 (Legendary)
    /// - Weighted Loot Table with Pity Counter (10th chest guarantees Rare Blueprint)
    /// - Modular Bike customization persistence (Frame / Wheel / Paint)
    /// </summary>
    public static class BMXEconomySystem
    {
        private const string CoinsKey = "BMX_TotalCoins";
        private const string GemsKey = "BMX_TotalGems";
        private const string CommonPartsKey = "BMX_CommonParts";
        private const string RarePartsKey = "BMX_RareBlueprints";
        private const string BikeLevelKey = "BMX_BikeUpgradeLevel";
        private const string PityKey = "BMX_RarePityCount";
        private const string FrameStyleKey = "BMX_ModFrameStyle";
        private const string WheelStyleKey = "BMX_ModWheelStyle";
        private const string PaintStyleKey = "BMX_ModPaintStyle";

        private static EconomyConfigData _config;
        private static bool _initialized;

        public static event Action OnEconomyChanged;

        public static EconomyConfigData Config
        {
            get
            {
                EnsureInitialized();
                return _config;
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            TextAsset jsonAsset = Resources.Load<TextAsset>("economy_config");
            if (jsonAsset != null && !string.IsNullOrEmpty(jsonAsset.text))
            {
                try
                {
                    _config = JsonUtility.FromJson<EconomyConfigData>(jsonAsset.text);
                }
                catch
                {
                    _config = new EconomyConfigData();
                }
            }
            if (_config == null) _config = new EconomyConfigData();

            // Seed generous starter resources on first launch so player can try upgrading right away
            if (!PlayerPrefs.HasKey(CoinsKey)) PlayerPrefs.SetInt(CoinsKey, 250);
            if (!PlayerPrefs.HasKey(GemsKey)) PlayerPrefs.SetInt(GemsKey, 25);
            if (!PlayerPrefs.HasKey(CommonPartsKey)) PlayerPrefs.SetInt(CommonPartsKey, 6);
            if (!PlayerPrefs.HasKey(RarePartsKey)) PlayerPrefs.SetInt(RarePartsKey, 1);
            if (!PlayerPrefs.HasKey(BikeLevelKey)) PlayerPrefs.SetInt(BikeLevelKey, 1);
        }

        public static int Coins
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(CoinsKey, 250); }
        }

        public static int Gems
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(GemsKey, 25); }
        }

        public static int CommonParts
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(CommonPartsKey, 6); }
        }

        public static int RareBlueprints
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(RarePartsKey, 1); }
        }

        public static int BikeLevel
        {
            get { EnsureInitialized(); return Mathf.Clamp(PlayerPrefs.GetInt(BikeLevelKey, 1), 1, Config.maxLevel); }
        }

        public static int RarePityCount
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(PityKey, 0); }
        }

        public static int SelectedFrameIndex
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(FrameStyleKey, 0); }
            set { EnsureInitialized(); PlayerPrefs.SetInt(FrameStyleKey, value); PlayerPrefs.Save(); OnEconomyChanged?.Invoke(); }
        }

        public static int SelectedWheelIndex
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(WheelStyleKey, 0); }
            set { EnsureInitialized(); PlayerPrefs.SetInt(WheelStyleKey, value); PlayerPrefs.Save(); OnEconomyChanged?.Invoke(); }
        }

        public static int SelectedPaintIndex
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(PaintStyleKey, 0); }
            set { EnsureInitialized(); PlayerPrefs.SetInt(PaintStyleKey, value); PlayerPrefs.Save(); OnEconomyChanged?.Invoke(); }
        }

        public static BikeRarityTier GetTierForLevel(int level)
        {
            if (level >= 16) return BikeRarityTier.Legendary;
            if (level >= 11) return BikeRarityTier.Epic;
            if (level >= 6) return BikeRarityTier.Rare;
            return BikeRarityTier.Common;
        }

        public static BikeRarityTier CurrentTier => GetTierForLevel(BikeLevel);

        public static Color GetTierColor(BikeRarityTier tier)
        {
            switch (tier)
            {
                case BikeRarityTier.Rare: return new Color(0.22f, 0.72f, 1.0f);
                case BikeRarityTier.Epic: return new Color(0.76f, 0.34f, 1.0f);
                case BikeRarityTier.Legendary: return new Color(1.0f, 0.78f, 0.14f);
                default: return new Color(0.78f, 0.84f, 0.90f);
            }
        }

        public static string GetTierPassiveDescription(BikeRarityTier tier)
        {
            switch (tier)
            {
                case BikeRarityTier.Rare: return "PASSIVE: Clean Landing grants +20% Nitro Boost";
                case BikeRarityTier.Epic: return "PASSIVE: +25% Stunt Score & Neon Trail";
                case BikeRarityTier.Legendary: return "PASSIVE: Golden Aura +30% Nitro & +40% Stunt Score";
                default: return "Reach Lv.5 Breakthrough -> Unlock Rare Nitro Passive";
            }
        }

        // --- Scaling Formulas (Exact match to Master Balance Table) ---
        public static float GetSpeedKmh(int level)
        {
            int l = Mathf.Clamp(level, 1, Config.maxLevel);
            return Config.stats.speed.@base + Config.stats.speed.step * (l - 1);
        }

        public static float GetTrickSpeedDeg(int level)
        {
            int l = Mathf.Clamp(level, 1, Config.maxLevel);
            return Config.stats.trick.@base + Config.stats.trick.step * (l - 1);
        }

        public static float GetGripScore(int level)
        {
            int l = Mathf.Clamp(level, 1, Config.maxLevel);
            return Config.stats.grip.@base + Config.stats.grip.step * (l - 1);
        }

        public static int GetUpgradeCoinCost(int level)
        {
            if (level >= Config.maxLevel) return 0;
            double raw = Config.scaling.baseCostXu * Math.Pow(Config.scaling.costGrowthRate, level - 1);
            int unit = Mathf.Max(1, Config.scaling.roundUnit);
            return (int)(Math.Round(raw / unit) * unit);
        }

        public static int GetUpgradeCommonPartsCost(int level)
        {
            if (level >= Config.maxLevel) return 0;
            return Config.scaling.baseCommonParts + Config.scaling.commonPartsStep * (level - 1);
        }

        public static int GetBreakthroughRarePartsCost(int level)
        {
            if (Config.breakthroughs == null) return 0;
            foreach (BreakthroughData b in Config.breakthroughs)
            {
                if (b.atLevel == level) return b.rarePartsRequired;
            }
            return 0;
        }

        public static int GetAvgRaceReward(int level)
        {
            int l = Mathf.Clamp(level, 1, Config.maxLevel);
            return Config.scaling.baseRewardXu + Config.scaling.rewardStepXu * (l - 1);
        }

        public static bool CanUpgradeCurrentBike(out string blockReason)
        {
            int lv = BikeLevel;
            if (lv >= Config.maxLevel)
            {
                blockReason = "MAX LEVEL (LV.20)";
                return false;
            }

            int coinCost = GetUpgradeCoinCost(lv);
            int partsCost = GetUpgradeCommonPartsCost(lv);
            int rareCost = GetBreakthroughRarePartsCost(lv);

            if (Coins < coinCost)
            {
                blockReason = $"Need ${coinCost - Coins} more Coins";
                return false;
            }
            if (CommonParts < partsCost)
            {
                blockReason = $"Need {partsCost - CommonParts} more Parts";
                return false;
            }
            if (rareCost > 0 && RareBlueprints < rareCost)
            {
                blockReason = $"Breakthrough needs {rareCost - RareBlueprints} more ★ Blueprints";
                return false;
            }

            blockReason = string.Empty;
            return true;
        }

        public static bool TryUpgradeBike(out string message)
        {
            if (!CanUpgradeCurrentBike(out message)) return false;

            int lv = BikeLevel;
            int coinCost = GetUpgradeCoinCost(lv);
            int partsCost = GetUpgradeCommonPartsCost(lv);
            int rareCost = GetBreakthroughRarePartsCost(lv);

            AddResources(-coinCost, 0, -partsCost, -rareCost);
            int nextLv = lv + 1;
            PlayerPrefs.SetInt(BikeLevelKey, nextLv);
            PlayerPrefs.Save();

            BikeRarityTier oldTier = GetTierForLevel(lv);
            BikeRarityTier newTier = GetTierForLevel(nextLv);
            message = newTier != oldTier
                ? $"BREAKTHROUGH! EVOLVED TO {newTier.ToString().ToUpperInvariant()} (LV.{nextLv})!"
                : $"UPGRADED TO LV.{nextLv}! ({GetSpeedKmh(nextLv):0.0} KM/H)";

            OnEconomyChanged?.Invoke();
            return true;
        }

        public static void AddResources(int deltaCoins, int deltaGems = 0, int deltaCommonParts = 0, int deltaRareBlueprints = 0)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, Coins + deltaCoins));
            PlayerPrefs.SetInt(GemsKey, Mathf.Max(0, Gems + deltaGems));
            PlayerPrefs.SetInt(CommonPartsKey, Mathf.Max(0, CommonParts + deltaCommonParts));
            PlayerPrefs.SetInt(RarePartsKey, Mathf.Max(0, RareBlueprints + deltaRareBlueprints));
            PlayerPrefs.Save();
            OnEconomyChanged?.Invoke();
        }

        public static int GetChestGemCost(ChestType type)
        {
            switch (type)
            {
                case ChestType.Normal: return 0; // Free or race reward / watch ad
                case ChestType.Silver: return 15;
                case ChestType.Gold: return 35;
                default: return 0;
            }
        }

        /// <summary>
        /// Weighted Loot Table + Pity Counter (Section 5 of GDD).
        /// </summary>
        public static ChestRewardResult OpenChest(ChestType type, bool freeOpening = false)
        {
            EnsureInitialized();

            if (!freeOpening)
            {
                int gemCost = GetChestGemCost(type);
                if (gemCost > 0 && Gems >= gemCost)
                {
                    AddResources(0, -gemCost);
                }
            }

            int pity = RarePityCount;
            int threshold = Mathf.Max(1, Config.pityThreshold);
            bool forceRare = pity >= (threshold - 1);

            int wCoins, wParts, wRare;
            switch (type)
            {
                case ChestType.Gold:
                    wCoins = 25; wParts = 35; wRare = 25;
                    break;
                case ChestType.Silver:
                    wCoins = 40; wParts = 40; wRare = 12;
                    break;
                default:
                    wCoins = 55; wParts = 35; wRare = 5;
                    break;
            }

            ChestRewardResult res = new ChestRewardResult();
            int roll = UnityEngine.Random.Range(0, 100);

            if (forceRare || roll >= (wCoins + wParts) && roll < (wCoins + wParts + wRare))
            {
                int rareQty = type == ChestType.Gold ? UnityEngine.Random.Range(1, 3) : 1;
                res.rareBlueprints = rareQty;
                res.triggeredPity = forceRare;
                res.label = forceRare
                    ? $"PITY GUARANTEED! +{rareQty} ★ RARE BLUEPRINT!"
                    : $"JACKPOT! +{rareQty} ★ RARE BLUEPRINT!";
                PlayerPrefs.SetInt(PityKey, 0);
            }
            else if (roll < wCoins)
            {
                float mult = UnityEngine.Random.Range(1.5f, 3.0f);
                int coinQty = Mathf.RoundToInt(GetAvgRaceReward(BikeLevel) * mult / 10f) * 10;
                res.coins = Mathf.Max(120, coinQty);
                res.label = $"COIN PACK: +${res.coins} COINS!";
                PlayerPrefs.SetInt(PityKey, pity + 1);
            }
            else if (roll < wCoins + wParts)
            {
                int partQty = UnityEngine.Random.Range(2, 7);
                res.commonParts = partQty;
                res.label = $"UPGRADE KIT: +{partQty} COMMON PARTS!";
                PlayerPrefs.SetInt(PityKey, pity + 1);
            }
            else
            {
                int gemQty = type == ChestType.Gold
                    ? UnityEngine.Random.Range(15, 26)
                    : UnityEngine.Random.Range(5, 14);
                res.gems = gemQty;
                res.label = $"GEM STASH: +{gemQty} GEMS!";
                PlayerPrefs.SetInt(PityKey, pity + 1);
            }

            AddResources(res.coins, res.gems, res.commonParts, res.rareBlueprints);
            return res;
        }
    }
}
