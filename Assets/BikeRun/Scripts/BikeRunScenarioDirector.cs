using UnityEngine;

namespace BikeRun
{
    public enum BountyContractKind
    {
        TakedownRivals = 0,
        PassSkyRings = 1,
        NearMissPillars = 2,
        AeroWhipJumps = 3,
        RocketStarts = 4,
        HuntWantedNemesis = 5,
        FireTacticalWeapons = 6
    }

    public struct LeagueTierInfo
    {
        public int TierIndex;
        public string LeagueName;
        public int MinTrophies;
        public int NextTrophies;
        public float CoinBonusMultiplier;
        public Color BadgeColor;
    }

    /// <summary>
    /// Market-Remixed Meta-Progression & Scenario Director:
    /// - 4 Prestigious Championship Cups across 12 3D Worlds (48 Stages)
    /// - 6 Competitive Trophy League Tiers with permanent +0%..+50% Coin Multiplier
    /// - 7 Live Rotating Bounty Contracts paying out Coins + Tech Blueprints (⚙️)
    /// - 3-Win Championship Gear Chest (grants Jackpot Coins + Tech Blueprints + 1 FREE Per-Bike Part Upgrade!)
    /// - Persistent Nemesis / Grudge Rival Memory across races!
    /// </summary>
    public static class BikeRunScenarioDirector
    {
        private const string KeyTrophies      = "BR2_Trophies";
        private const string KeyChestProg     = "BR2_ChestProg";
        private const string KeyChestsOpened  = "BR2_ChestsOpened";
        private const string KeyBountyKind    = "BR2_BountyKind";
        private const string KeyBountyProg    = "BR2_BountyProg";
        private const string KeyBountySeed    = "BR2_BountySeed";
        private const string KeyGrudgeRival   = "BR2_GrudgeRival";

        public const int ChestTargetWins = 5;
        private const int TotalBountyKinds = 7;

        public static int Trophies
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(KeyTrophies, 0));
            set { PlayerPrefs.SetInt(KeyTrophies, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int ChestProgress
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyChestProg, 0), 0, ChestTargetWins);
            set { PlayerPrefs.SetInt(KeyChestProg, Mathf.Clamp(value, 0, ChestTargetWins)); PlayerPrefs.Save(); }
        }

        public static bool IsVictoryChestReady => ChestProgress >= ChestTargetWins;

        public static string GrudgeRivalName
        {
            get => PlayerPrefs.GetString(KeyGrudgeRival, "");
            set { PlayerPrefs.SetString(KeyGrudgeRival, value ?? ""); PlayerPrefs.Save(); }
        }

        // =========================================================================
        // 1. 4 CHAMPIONSHIP CUPS ACROSS 12 WORLDS
        // =========================================================================
        public static string GetCupTitleForChapter(int chapter1To12)
        {
            if (chapter1To12 <= 3) return BikeRunLocalization.Tr("CÚP I • GIẢI ĐẤU ĐƯỜNG PHỐ", "CUP I • STREET UNDERGROUND");
            if (chapter1To12 <= 6) return BikeRunLocalization.Tr("CÚP II • ĐỊA HÌNH HOANG DÃ", "CUP II • WILD FRONTIER");
            if (chapter1To12 <= 9) return BikeRunLocalization.Tr("CÚP III • CHÂN TRỜI MẠO HIỂM", "CUP III • EXTREME HORIZON");
            return BikeRunLocalization.Tr("CÚP IV • ĐỈNH CAO VÔ ĐỊCH", "CUP IV • WORLD CHAMPIONSHIP");
        }

        // =========================================================================
        // 2. 6 COMPETITIVE TROPHY LEAGUES (+0% .. +50% PERMANENT COIN BONUS!)
        // =========================================================================
        public static LeagueTierInfo GetCurrentLeague()
        {
            int tr = Trophies;
            if (tr >= 950)
                return new LeagueTierInfo { TierIndex = 5, LeagueName = BikeRunLocalization.Tr("HUYỀN THOẠI", "HYPER LEGEND"),   MinTrophies = 950, NextTrophies = 1500, CoinBonusMultiplier = 1.40f, BadgeColor = new Color(1.00f, 0.36f, 0.24f) };
            if (tr >= 620)
                return new LeagueTierInfo { TierIndex = 4, LeagueName = BikeRunLocalization.Tr("HẠNG KIM CƯƠNG", "DIAMOND"),     MinTrophies = 620, NextTrophies = 950,  CoinBonusMultiplier = 1.32f, BadgeColor = new Color(0.24f, 0.94f, 1.00f) };
            if (tr >= 380)
                return new LeagueTierInfo { TierIndex = 3, LeagueName = BikeRunLocalization.Tr("HẠNG BẠCH KIM", "PLATINUM"),     MinTrophies = 380, NextTrophies = 620,  CoinBonusMultiplier = 1.24f, BadgeColor = new Color(0.76f, 0.44f, 1.00f) };
            if (tr >= 200)
                return new LeagueTierInfo { TierIndex = 2, LeagueName = BikeRunLocalization.Tr("HẠNG VÀNG", "GOLD LEAGUE"),      MinTrophies = 200, NextTrophies = 380,  CoinBonusMultiplier = 1.16f, BadgeColor = new Color(1.00f, 0.82f, 0.18f) };
            if (tr >= 80)
                return new LeagueTierInfo { TierIndex = 1, LeagueName = BikeRunLocalization.Tr("HẠNG BẠC", "SILVER LEAGUE"),     MinTrophies = 80,  NextTrophies = 200,  CoinBonusMultiplier = 1.08f, BadgeColor = new Color(0.80f, 0.88f, 0.98f) };

            return new LeagueTierInfo { TierIndex = 0, LeagueName = BikeRunLocalization.Tr("HẠNG ĐỒNG", "BRONZE LEAGUE"),        MinTrophies = 0,   NextTrophies = 80,   CoinBonusMultiplier = 1.00f, BadgeColor = new Color(0.92f, 0.62f, 0.34f) };
        }

        public static int AwardRaceTrophies(int rank, bool cleared, bool isBoss, int takedowns)
        {
            int gained = 0;
            if (rank == 1) gained = isBoss ? 36 : 24;
            else if (rank == 2) gained = 16;
            else if (rank == 3) gained = 10;
            else gained = 3;

            gained += Mathf.Min(12, takedowns * 3);
            if (!cleared && isBoss) gained = Mathf.Max(2, gained / 3);

            Trophies += gained;
            return gained;
        }

        // =========================================================================
        // 3. LIVE ROTATING BOUNTY CONTRACTS (COINS + TECH BLUEPRINT!)
        // =========================================================================
        public static BountyContractKind ActiveBountyKind => (BountyContractKind)(PlayerPrefs.GetInt(KeyBountyKind, 0) % TotalBountyKinds);

        public static int ActiveBountyProgress
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(KeyBountyProg, 0));
            private set { PlayerPrefs.SetInt(KeyBountyProg, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int GetBountyTarget(BountyContractKind kind)
        {
            switch (kind)
            {
                case BountyContractKind.TakedownRivals:      return 6;
                case BountyContractKind.PassSkyRings:        return 8;
                case BountyContractKind.NearMissPillars:     return 8;
                case BountyContractKind.AeroWhipJumps:       return 5;
                case BountyContractKind.RocketStarts:        return 3;
                case BountyContractKind.HuntWantedNemesis:   return 2;
                case BountyContractKind.FireTacticalWeapons: return 4;
                default: return 6;
            }
        }

        public static int GetBountyCoinReward(BountyContractKind kind)
        {
            int highestChap = Mathf.Clamp((BikeRunProgression.HighestUnlockedLevel - 1) / BikeRunProgression.StagesPerChapter + 1, 1, 12);
            int scale = (highestChap - 1) * 28;
            switch (kind)
            {
                case BountyContractKind.HuntWantedNemesis:   return 170 + scale;
                case BountyContractKind.TakedownRivals:      return 150 + scale;
                case BountyContractKind.FireTacticalWeapons: return 145 + scale;
                case BountyContractKind.AeroWhipJumps:       return 135 + scale;
                case BountyContractKind.PassSkyRings:        return 130 + scale;
                case BountyContractKind.RocketStarts:        return 125 + scale;
                default:                                     return 130 + scale;
            }
        }

        public static string GetBountyDescription(BountyContractKind kind)
        {
            int cur = ActiveBountyProgress;
            int tar = GetBountyTarget(kind);
            bool vi = BikeRunLocalization.IsVietnamese;
            switch (kind)
            {
                case BountyContractKind.TakedownRivals:      return vi ? $"HẠ GỤC {tar} ĐỐI THỦ ({cur}/{tar})" : $"WRECK {tar} RIVALS ({cur}/{tar})";
                case BountyContractKind.PassSkyRings:        return vi ? $"QUA {tar} VÒNG / CỔNG ({cur}/{tar})" : $"PASS {tar} RINGS / GATES ({cur}/{tar})";
                case BountyContractKind.NearMissPillars:     return vi ? $"LÁCH SÁT CỘT x{tar} ({cur}/{tar})" : $"NEAR-MISS PILLARS x{tar} ({cur}/{tar})";
                case BountyContractKind.AeroWhipJumps:       return vi ? $"QUẪY ĐUÔI TRÊN KHÔNG x{tar} ({cur}/{tar})" : $"AIR-WHIP JUMPS x{tar} ({cur}/{tar})";
                case BountyContractKind.RocketStarts:        return vi ? $"ĐỀ-PA VÙNG XANH x{tar} ({cur}/{tar})" : $"ROCKET STARTS x{tar} ({cur}/{tar})";
                case BountyContractKind.HuntWantedNemesis:   return vi ? $"HẠ ĐỐI THỦ TRUY NÃ ({cur}/{tar})" : $"HUNT WANTED RIVAL ({cur}/{tar})";
                case BountyContractKind.FireTacticalWeapons: return vi ? $"NÉM / DÙNG {tar} VŨ KHÍ ({cur}/{tar})" : $"FIRE {tar} WEAPONS ({cur}/{tar})";
                default: return vi ? $"NHIỆM VỤ ({cur}/{tar})" : $"BOUNTY ({cur}/{tar})";
            }
        }

        /// <summary>
        /// Advances the active Bounty Contract if it matches <paramref name="kind"/>.
        /// Upon completion, pays out bonus coins + 1 Tech Blueprint and rolls the next contract!
        /// </summary>
        public static int RecordBountyEvent(BountyContractKind kind, int amount = 1)
        {
            if (ActiveBountyKind != kind) return 0;

            int target = GetBountyTarget(kind);
            int nextProg = ActiveBountyProgress + Mathf.Max(1, amount);
            if (nextProg < target)
            {
                ActiveBountyProgress = nextProg;
                return 0;
            }

            int reward = GetBountyCoinReward(kind);
            BikeRunProgression.Coins += reward;
            BikeRunProgression.Blueprints += 1;

            int seed = PlayerPrefs.GetInt(KeyBountySeed, 0) + 1;
            PlayerPrefs.SetInt(KeyBountySeed, seed);
            PlayerPrefs.SetInt(KeyBountyKind, (seed * 5 + 1) % TotalBountyKinds);
            PlayerPrefs.SetInt(KeyBountyProg, 0);
            PlayerPrefs.Save();
            return reward;
        }

        // =========================================================================
        // 4. 3-WIN VICTORY GEAR CHEST (COINS + TECH BLUEPRINTS + FREE PART UPGRADE!)
        // =========================================================================
        public static void AdvanceVictoryChest(bool clearedStage, bool isBossStage)
        {
            if (!clearedStage) return;
            int add = isBossStage ? 2 : 1;
            ChestProgress = Mathf.Min(ChestTargetWins, ChestProgress + add);
        }

        public static bool TryClaimVictoryChest(out int bonusCoins, out string upgradedPartLabel)
        {
            return TryClaimVictoryChest(out bonusCoins, out _, out upgradedPartLabel);
        }

        public static bool TryClaimVictoryChest(out int bonusCoins, out int bonusBlueprints, out string upgradedPartLabel)
        {
            bonusCoins = 0;
            bonusBlueprints = 0;
            upgradedPartLabel = "";
            if (!IsVictoryChestReady) return false;

            int opened = PlayerPrefs.GetInt(KeyChestsOpened, 0) + 1;
            PlayerPrefs.SetInt(KeyChestsOpened, opened);
            ChestProgress = 0;

            int highestChap = Mathf.Clamp((BikeRunProgression.HighestUnlockedLevel - 1) / BikeRunProgression.StagesPerChapter + 1, 1, 12);
            bonusCoins = 160 + (highestChap - 1) * 40;
            bonusBlueprints = (opened % 3 == 0) ? 3 : 2;
            BikeRunProgression.Coins += bonusCoins;
            BikeRunProgression.Blueprints += bonusBlueprints;

            // Grant 1 FREE Early/Mid Mechanical Part Level-Up (up to Lv.5); for high-tier parts (Lv.5+), grant extra Evo Blueprints & Coin Jackpot!
            int cap = BikeRunProgression.CurrentBikePartCap;
            int f = BikeRunProgression.FrameLevel;
            int t = BikeRunProgression.TiresLevel;
            int d = BikeRunProgression.DrivetrainLevel;
            int n = BikeRunProgression.NitroLevel;
            int s = BikeRunProgression.SuspensionLevel;
            int k = BikeRunProgression.BrakesLevel;
            int minLv = Mathf.Min(Mathf.Min(Mathf.Min(f, t), Mathf.Min(d, n)), Mathf.Min(s, k));

            bool vi = BikeRunLocalization.IsVietnamese;
            if (minLv < cap && minLv < 5)
            {
                if (f == minLv)      { BikeRunProgression.FrameLevel = f + 1;      upgradedPartLabel = vi ? $"+{bonusBlueprints} BV & KHUNG XE CẤP {f + 1}!" : $"+{bonusBlueprints} BP & FRAME LV.{f + 1}!"; }
                else if (t == minLv) { BikeRunProgression.TiresLevel = t + 1;      upgradedPartLabel = vi ? $"+{bonusBlueprints} BV & LỐP ĐUA CẤP {t + 1}!" : $"+{bonusBlueprints} BP & TIRES LV.{t + 1}!"; }
                else if (d == minLv) { BikeRunProgression.DrivetrainLevel = d + 1; upgradedPartLabel = vi ? $"+{bonusBlueprints} BV & HỘP SỐ CẤP {d + 1}!" : $"+{bonusBlueprints} BP & GEARBOX LV.{d + 1}!"; }
                else if (n == minLv) { BikeRunProgression.NitroLevel = n + 1;      upgradedPartLabel = vi ? $"+{bonusBlueprints} BV & BÌNH NITRO CẤP {n + 1}!" : $"+{bonusBlueprints} BP & NITRO LV.{n + 1}!"; }
                else if (s == minLv) { BikeRunProgression.SuspensionLevel = s + 1; upgradedPartLabel = vi ? $"+{bonusBlueprints} BV & PHUỘC NHÚN CẤP {s + 1}!" : $"+{bonusBlueprints} BP & SUSPENSION LV.{s + 1}!"; }
                else                 { BikeRunProgression.BrakesLevel = k + 1;     upgradedPartLabel = vi ? $"+{bonusBlueprints} BV & PHANH ĐĨA CẤP {k + 1}!" : $"+{bonusBlueprints} BP & BRAKES LV.{k + 1}!"; }
            }
            else if (BikeRunProgression.CurrentBikeStars < BikeRunProgression.MaxStarRank)
            {
                bonusBlueprints += 2;
                bonusCoins += 140;
                BikeRunProgression.Blueprints += 2;
                BikeRunProgression.Coins += 140;
                upgradedPartLabel = vi ? $"+{bonusBlueprints} BẢN VẼ TIẾN HÓA!" : $"+{bonusBlueprints} EVO BLUEPRINTS!";
            }
            else
            {
                bonusCoins += 260;
                BikeRunProgression.Coins += 260;
                upgradedPartLabel = vi ? $"+{bonusBlueprints} BẢN VẼ & THƯỞNG XU!" : $"+{bonusBlueprints} BP & COIN JACKPOT!";
            }

            PlayerPrefs.Save();
            return true;
        }
    }
}
