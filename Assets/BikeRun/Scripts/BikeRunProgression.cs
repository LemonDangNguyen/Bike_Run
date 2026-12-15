using System;
using UnityEngine;

namespace BikeRun
{
    public enum VehicleBodyStyle
    {
        CityBMX = 0,          // Agile urban BMX: pegs, headlight, sleek frame
        MountainEnduro = 1,   // Fat knobby MTB tires, gold inverted suspension forks, fenders, rear rack
        AeroTTRacer = 2,      // Carbon solid aero disc wheels, pointed nose fairing, tri-bars, race plate
        FatSnowEBike = 3,     // Oversized arctic snow tires, dual e-bike battery pack, snow shield, fog lights
        StreetMotorbike = 4,  // Wide moto tires, sculpted fuel tank, V-twin engine block, streetfighter cowl, dual exhausts
        HyperCyberBike = 5    // Futuristic Tron jet-cycle: glowing neon energy rims, armored fuselage, twin plasma thrusters, tail fins
    }

    public enum BikePerkType
    {
        Balanced = 0,
        OffRoadGrip = 1,     // +30% grip & speed retention on Gravel, Sand & Mud
        SlipstreamPro = 2,   // +45% Drafting speed & Nitro charge rate
        IceCarver = 3,       // Zero icy slide penalty on Snow & Ice + sharper turn stability
        Bulldozer = 4,       // Wider Takedown radius + 50% bonus Takedown coins + barrier smash
        OverdriveMaster = 5  // Starts race with 65% Nitro + +25% Nitro duration
    }

    [Serializable]
    public struct BikeModelDef
    {
        public string Name;
        public string ClassTag;
        public string TierTag;
        public VehicleBodyStyle BodyStyle;
        public Color FrameTint;
        public Color AccentColor;
        public int Price;
        public int BasePR;
        public float BaseSpeed;
        public float BaseAccel;
        public float BaseGrip;
        public float BaseNitro;
        public BikePerkType Perk;
        public string PerkTitle;
        public string PerkDesc;
    }

    [Serializable]
    public struct FashionItemDef
    {
        public string Name;
        public int Price;
        public Color PrimaryColor;
        public Color AccentColor;
        public int BonusPR;
        public float PowerupDurBonus;
        public float NitroDurBonus;
        public float CoinBonusPct;
        public string PerkLabel;
    }

    /// <summary>
    /// Expanded Deep Item & Upgrade Progression Architecture:
    /// - 6 Per-Bike Mechanical Upgrade Parts (Frame, Tires, Gearbox, Nitro NOS, Suspension, Aero Brakes, Lv.1..10)
    /// - 1★ -> 5★ Per-Bike Star Evolution (unlocks Part Caps, 3 Tactical Mod Slots at 1★/2★/4★, and 5★ Hyper Fever)
    /// - 12 Upgradeable Tactical Mod Chips (Lv.1..5) across 3 Active Bike Slots
    /// - 6 Upgradeable On-Track Arsenal Items & Weapons (Lv.1..5 in Item Lab)
    /// - 19 Rider Fashion Gear Pieces with ★1 -> ★3 Gear Enhancement upgrades!
    /// </summary>
    public static class BikeRunProgression
    {
        public const int TotalChapters = 12;
        public const int StagesPerChapter = 4;
        public const int MaxLevel = TotalChapters * StagesPerChapter; // 48 Stages across 12 3D Worlds!
        public const int MaxPartLevel = 10;
        public const int MaxStarRank = 5;
        public const int MaxModLevel = 5;
        public const int MaxArsenalLevel = 5;
        public const int MaxFashionTier = 3;
        public const int TotalModSlots = 3;

        private const string KeyCoins = "BR2_Coins";
        private const string KeyBlueprints = "BR2_Blueprints";
        private const string KeyCurrentLevel = "BR2_CurrentLevel";
        private const string KeyHighestLevel = "BR2_HighestLevel";
        private const string KeyFreeUnlock = "BR2_FreeUnlock";
        private const string KeyMigratedPerBike = "BR2_PerBikeMigrated_v1";
        private const string KeyEconomyV3Ready = "BR3_EconV3_Ready";

        private const string LegacyFrameLv = "BR2_FrameLv";
        private const string LegacyTiresLv = "BR2_TiresLv";
        private const string LegacyDriveLv = "BR2_DriveLv";
        private const string LegacyNitroLv = "BR2_NitroLv";

        private const string KeyBikeIdx = "BR2_BikeIdx";
        private const string KeyBikeMask = "BR2_BikeMask";
        private const string KeyRiderIdx = "BR2_RiderIdx";
        private const string KeyHelmetIdx = "BR2_HelmetIdx";
        private const string KeyHelmetMask = "BR2_HelmetMask";
        private const string KeyVisorIdx = "BR2_VisorIdx";
        private const string KeyVisorMask = "BR2_VisorMask";
        private const string KeyPackIdx = "BR2_PackIdx";
        private const string KeyPackMask = "BR2_PackMask";
        private const string KeyJerseyIdx = "BR2_JerseyIdx";
        private const string KeyJerseyMask = "BR2_JerseyMask";

        private static bool _migrationChecked;
        private static bool _economyV3Checked;

        /// <summary>
        /// Ensures old inflated saves from the legacy economy are cleanly reset once to Economy v3 while keeping all user Settings!
        /// </summary>
        public static void EnsureEconomyV3Initialized()
        {
            if (_economyV3Checked) return;
            _economyV3Checked = true;
            if (PlayerPrefs.GetInt(KeyEconomyV3Ready, 0) == 1) return;
            BikeRunSettings.ResetGameProgressKeepSettings();
        }

        public static readonly string[] RiderNames = { "NỮ QUÁI MICHELLE", "TAY ĐUA CYBER" };
        public static readonly string[] RiderNamesEn = { "STREET MICHELLE", "CYBER RACER" };

        public static string GetRiderDisplayName(int idx)
        {
            int i = Mathf.Clamp(idx, 0, RiderNames.Length - 1);
            return BikeRunLocalization.IsVietnamese ? RiderNames[i] : RiderNamesEn[i];
        }

        public static BikeModelDef[] Bikes => BikeRunGameCatalog.Active.bikes;
        public static TacticalModDef[] TacticalMods => BikeRunGameCatalog.Active.tacticalMods;
        public static ArsenalTechDef[] ArsenalItems => BikeRunGameCatalog.Active.arsenalItems;
        public static FashionItemDef[] Helmets => BikeRunGameCatalog.Active.helmets;
        public static FashionItemDef[] Visors => BikeRunGameCatalog.Active.visors;
        public static FashionItemDef[] Backpacks => BikeRunGameCatalog.Active.backpacks;
        public static FashionItemDef[] Jerseys => BikeRunGameCatalog.Active.jerseys;

        private static void EnsurePerBikeMigration()
        {
            if (_migrationChecked) return;
            _migrationChecked = true;
            if (PlayerPrefs.GetInt(KeyMigratedPerBike, 0) == 1) return;

            int f = Mathf.Clamp(PlayerPrefs.GetInt(LegacyFrameLv, 1), 1, MaxPartLevel);
            int t = Mathf.Clamp(PlayerPrefs.GetInt(LegacyTiresLv, 1), 1, MaxPartLevel);
            int d = Mathf.Clamp(PlayerPrefs.GetInt(LegacyDriveLv, 1), 1, MaxPartLevel);
            int n = Mathf.Clamp(PlayerPrefs.GetInt(LegacyNitroLv, 1), 1, MaxPartLevel);

            PlayerPrefs.SetInt("BR2_B0_Frame", f);
            PlayerPrefs.SetInt("BR2_B0_Tires", t);
            PlayerPrefs.SetInt("BR2_B0_Drive", d);
            PlayerPrefs.SetInt("BR2_B0_Nitro", n);

            int maxPart = Mathf.Max(Mathf.Max(f, t), Mathf.Max(d, n));
            int minStarsNeeded = maxPart > 8 ? 4 : (maxPart > 6 ? 3 : (maxPart > 4 ? 2 : 1));
            if (PlayerPrefs.GetInt("BR2_B0_Stars", 1) < minStarsNeeded)
                PlayerPrefs.SetInt("BR2_B0_Stars", minStarsNeeded);

            PlayerPrefs.SetInt(KeyMigratedPerBike, 1);
            PlayerPrefs.Save();
        }

        // =========================================================================
        // CURRENCIES & CAMPAIGN PROGRESS
        // =========================================================================
        public static int Coins
        {
            get { EnsureEconomyV3Initialized(); return PlayerPrefs.GetInt(KeyCoins, 80); }
            set { EnsureEconomyV3Initialized(); PlayerPrefs.SetInt(KeyCoins, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int Blueprints
        {
            get { EnsureEconomyV3Initialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyBlueprints, 0)); }
            set { EnsureEconomyV3Initialized(); PlayerPrefs.SetInt(KeyBlueprints, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int CurrentLevel
        {
            get { EnsureEconomyV3Initialized(); return Mathf.Clamp(PlayerPrefs.GetInt(KeyCurrentLevel, 1), 1, MaxLevel); }
            set { EnsureEconomyV3Initialized(); PlayerPrefs.SetInt(KeyCurrentLevel, Mathf.Clamp(value, 1, MaxLevel)); PlayerPrefs.Save(); }
        }

        public static int HighestUnlockedLevel
        {
            get { EnsureEconomyV3Initialized(); return Mathf.Clamp(PlayerPrefs.GetInt(KeyHighestLevel, 1), 1, MaxLevel); }
            set { EnsureEconomyV3Initialized(); PlayerPrefs.SetInt(KeyHighestLevel, Mathf.Clamp(value, 1, MaxLevel)); PlayerPrefs.Save(); }
        }

        public static bool IsAllChaptersUnlockedForTest
        {
            get => PlayerPrefs.GetInt(KeyFreeUnlock, 0) == 1;
            set { PlayerPrefs.SetInt(KeyFreeUnlock, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // =========================================================================
        // SELECTED VEHICLE & RIDER GEAR
        // =========================================================================
        public static int SelectedBikeIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyBikeIdx, 0), 0, Bikes.Length - 1);
            set { PlayerPrefs.SetInt(KeyBikeIdx, Mathf.Clamp(value, 0, Bikes.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedRiderIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyRiderIdx, 0), 0, RiderNames.Length - 1);
            set { PlayerPrefs.SetInt(KeyRiderIdx, Mathf.Clamp(value, 0, RiderNames.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedHelmetIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyHelmetIdx, 0), 0, Helmets.Length - 1);
            set { PlayerPrefs.SetInt(KeyHelmetIdx, Mathf.Clamp(value, 0, Helmets.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedVisorIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyVisorIdx, 0), 0, Visors.Length - 1);
            set { PlayerPrefs.SetInt(KeyVisorIdx, Mathf.Clamp(value, 0, Visors.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedBackpackIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyPackIdx, 0), 0, Backpacks.Length - 1);
            set { PlayerPrefs.SetInt(KeyPackIdx, Mathf.Clamp(value, 0, Backpacks.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedJerseyIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyJerseyIdx, 0), 0, Jerseys.Length - 1);
            set { PlayerPrefs.SetInt(KeyJerseyIdx, Mathf.Clamp(value, 0, Jerseys.Length - 1)); PlayerPrefs.Save(); }
        }

        public static BikeModelDef CurrentBike => Bikes[SelectedBikeIndex];
        public static FashionItemDef CurrentHelmet => Helmets[SelectedHelmetIndex];
        public static FashionItemDef CurrentVisor => Visors[SelectedVisorIndex];
        public static FashionItemDef CurrentBackpack => Backpacks[SelectedBackpackIndex];
        public static FashionItemDef CurrentJersey => Jerseys[SelectedJerseyIndex];

        // =========================================================================
        // 1. PER-BIKE STAR EVOLUTION (1★ -> 5★) & 6 MECHANICAL PARTS (LV.1..10)
        // =========================================================================
        public static int GetBikeStars(int bikeIdx)
        {
            EnsurePerBikeMigration();
            int idx = Mathf.Clamp(bikeIdx, 0, Bikes.Length - 1);
            return Mathf.Clamp(PlayerPrefs.GetInt($"BR2_B{idx}_Stars", 1), 1, MaxStarRank);
        }

        public static void SetBikeStars(int bikeIdx, int stars)
        {
            EnsurePerBikeMigration();
            int idx = Mathf.Clamp(bikeIdx, 0, Bikes.Length - 1);
            PlayerPrefs.SetInt($"BR2_B{idx}_Stars", Mathf.Clamp(stars, 1, MaxStarRank));
            PlayerPrefs.Save();
        }

        public static int CurrentBikeStars => GetBikeStars(SelectedBikeIndex);

        public static int GetMaxPartLevelForStars(int stars)
        {
            switch (Mathf.Clamp(stars, 1, MaxStarRank))
            {
                case 1: return 3;
                case 2: return 5;
                case 3: return 7;
                case 4: return 9;
                default: return MaxPartLevel;
            }
        }

        public static int GetBikePartCap(int bikeIdx) => GetMaxPartLevelForStars(GetBikeStars(bikeIdx));
        public static int CurrentBikePartCap => GetBikePartCap(SelectedBikeIndex);

        public static int GetStarEvoBonusPR(int stars)
        {
            switch (Mathf.Clamp(stars, 1, MaxStarRank))
            {
                case 2: return 18;
                case 3: return 38;
                case 4: return 62;
                case 5: return 90;
                default: return 0;
            }
        }

        public static string GetNextStarPerkPreview(int currentStars)
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            switch (currentStars)
            {
                case 1: return vi ? "LÊN 2★: MỞ KHE CHIP 2 + TRẦN CẤP 5 (+18 LC)" : "EVO 2★: UNLOCK CHIP SLOT 2 + CAP LV.5 (+18 PR)";
                case 2: return vi ? "LÊN 3★: CƯỜNG HÓA KỸ NĂNG XE + TRẦN CẤP 7 (+20 LC)" : "EVO 3★: BOOST BIKE PERK + CAP LV.7 (+20 PR)";
                case 3: return vi ? "LÊN 4★: MỞ KHE CHIP 3 + TRẦN CẤP 9 (+24 LC)" : "EVO 4★: UNLOCK CHIP SLOT 3 + CAP LV.9 (+24 PR)";
                case 4: return vi ? "LÊN 5★: TRẦN CẤP 10 + FEVER 4 COMBO! (+28 LC)" : "EVO 5★: CAP LV.10 + 4-COMBO FEVER! (+28 PR)";
                default: return vi ? "ĐÃ ĐẠT ĐỈNH TIẾN HÓA 5★ TỐI ĐA!" : "MAXIMUM 5★ EVOLUTION REACHED!";
            }
        }

        public static void GetBikeEvolutionCost(int bikeIdx, out int coinCost, out int blueprintCost)
        {
            int stars = GetBikeStars(bikeIdx);
            if (stars >= MaxStarRank)
            {
                coinCost = 0;
                blueprintCost = 0;
                return;
            }

            float tierScale = 1.0f + Mathf.Clamp(bikeIdx, 0, 5) * 0.35f;
            int baseCoins = stars == 1 ? 750 : (stars == 2 ? 1800 : (stars == 3 ? 3800 : 7500));
            int baseBps = stars == 1 ? 5 : (stars == 2 ? 11 : (stars == 3 ? 20 : 34));

            coinCost = Mathf.RoundToInt((baseCoins * tierScale) / 10f) * 10;
            blueprintCost = Mathf.Max(3, Mathf.RoundToInt(baseBps * Mathf.Lerp(1f, 1.55f, bikeIdx / 5f)));
        }

        public static bool CanEvolveBike(int bikeIdx)
        {
            if (!IsBikeUnlocked(bikeIdx)) return false;
            int stars = GetBikeStars(bikeIdx);
            if (stars >= MaxStarRank) return false;
            GetBikeEvolutionCost(bikeIdx, out int cCost, out int bpCost);
            return Coins >= cCost && Blueprints >= bpCost;
        }

        public static bool TryEvolveBike(int bikeIdx)
        {
            if (!CanEvolveBike(bikeIdx)) return false;
            GetBikeEvolutionCost(bikeIdx, out int cCost, out int bpCost);
            Coins -= cCost;
            Blueprints -= bpCost;
            int nextStars = GetBikeStars(bikeIdx) + 1;
            SetBikeStars(bikeIdx, nextStars);

            // Auto-slot an owned unused Mod Chip into newly unlocked Slot 2 (2★) or Slot 3 (4★)!
            if (nextStars == 2) TryAutoFillNewlyUnlockedSlot(bikeIdx, 1);
            if (nextStars == 4) TryAutoFillNewlyUnlockedSlot(bikeIdx, 2);
            return true;
        }

        private static void TryAutoFillNewlyUnlockedSlot(int bikeIdx, int slot)
        {
            if (GetEquippedModForBike(bikeIdx, slot) >= 0) return;
            int s0 = GetEquippedModForBike(bikeIdx, 0);
            int s1 = GetEquippedModForBike(bikeIdx, 1);
            int s2 = GetEquippedModForBike(bikeIdx, 2);
            for (int m = 0; m < TacticalMods.Length; m++)
            {
                if (m != s0 && m != s1 && m != s2 && IsModUnlocked(m))
                {
                    SetEquippedModForBike(bikeIdx, slot, m);
                    return;
                }
            }
        }

        public static int GetBikePartLevel(int bikeIdx, string partKey)
        {
            EnsurePerBikeMigration();
            int idx = Mathf.Clamp(bikeIdx, 0, Bikes.Length - 1);
            return Mathf.Clamp(PlayerPrefs.GetInt($"BR2_B{idx}_{partKey}", 1), 1, MaxPartLevel);
        }

        public static void SetBikePartLevel(int bikeIdx, string partKey, int lv)
        {
            EnsurePerBikeMigration();
            int idx = Mathf.Clamp(bikeIdx, 0, Bikes.Length - 1);
            PlayerPrefs.SetInt($"BR2_B{idx}_{partKey}", Mathf.Clamp(lv, 1, MaxPartLevel));
            PlayerPrefs.Save();
        }

        public static int FrameLevel
        {
            get => GetBikePartLevel(SelectedBikeIndex, "Frame");
            set => SetBikePartLevel(SelectedBikeIndex, "Frame", value);
        }

        public static int TiresLevel
        {
            get => GetBikePartLevel(SelectedBikeIndex, "Tires");
            set => SetBikePartLevel(SelectedBikeIndex, "Tires", value);
        }

        public static int DrivetrainLevel
        {
            get => GetBikePartLevel(SelectedBikeIndex, "Drive");
            set => SetBikePartLevel(SelectedBikeIndex, "Drive", value);
        }

        public static int NitroLevel
        {
            get => GetBikePartLevel(SelectedBikeIndex, "Nitro");
            set => SetBikePartLevel(SelectedBikeIndex, "Nitro", value);
        }

        public static int SuspensionLevel
        {
            get => GetBikePartLevel(SelectedBikeIndex, "Susp");
            set => SetBikePartLevel(SelectedBikeIndex, "Susp", value);
        }

        public static int BrakesLevel
        {
            get => GetBikePartLevel(SelectedBikeIndex, "Brakes");
            set => SetBikePartLevel(SelectedBikeIndex, "Brakes", value);
        }

        public static int GetPartUpgradeCost(int currentLv)
        {
            if (currentLv >= MaxPartLevel) return 0;
            float tierMult = 1.0f + SelectedBikeIndex * 0.38f;
            return Mathf.RoundToInt((140f * tierMult * Mathf.Pow(1.45f, currentLv - 1)) / 10f) * 10;
        }

        public static bool TryUpgradeFrame()      => TryUpgradePart(FrameLevel, v => FrameLevel = v);
        public static bool TryUpgradeTires()      => TryUpgradePart(TiresLevel, v => TiresLevel = v);
        public static bool TryUpgradeDrivetrain() => TryUpgradePart(DrivetrainLevel, v => DrivetrainLevel = v);
        public static bool TryUpgradeNitro()      => TryUpgradePart(NitroLevel, v => NitroLevel = v);
        public static bool TryUpgradeSuspension() => TryUpgradePart(SuspensionLevel, v => SuspensionLevel = v);
        public static bool TryUpgradeBrakes()     => TryUpgradePart(BrakesLevel, v => BrakesLevel = v);

        private static bool TryUpgradePart(int curLv, Action<int> setter)
        {
            int cap = CurrentBikePartCap;
            if (curLv >= cap || curLv >= MaxPartLevel) return false;
            int cost = GetPartUpgradeCost(curLv);
            if (Coins < cost) return false;
            Coins -= cost;
            setter(curLv + 1);
            return true;
        }

        // =========================================================================
        // 2. 12 EQUIPABLE TACTICAL MOD CHIPS (LV.1..5) & 3 PER-BIKE LOADOUT SLOTS
        // =========================================================================
        public static int GetModLevel(int modIdx)
        {
            if (modIdx < 0 || modIdx >= TacticalMods.Length) return 0;
            int defLv = modIdx == 0 ? 1 : 0; // Launch Igniter starts unlocked at Lv.1!
            return Mathf.Clamp(PlayerPrefs.GetInt($"BR2_ModLv_{modIdx}", defLv), 0, MaxModLevel);
        }

        public static bool IsModUnlocked(int modIdx) => GetModLevel(modIdx) > 0;

        public static void GetModActionCost(int modIdx, out int coinCost, out int blueprintCost)
        {
            coinCost = 0;
            blueprintCost = 0;
            if (modIdx < 0 || modIdx >= TacticalMods.Length) return;

            int lv = GetModLevel(modIdx);
            if (lv >= MaxModLevel) return;

            TacticalModDef def = TacticalMods[modIdx];
            if (lv <= 0)
            {
                coinCost = def.UnlockCoins;
                blueprintCost = def.UnlockBlueprints;
            }
            else
            {
                coinCost = Mathf.RoundToInt(((420f + modIdx * 75f) * Mathf.Pow(1.48f, lv - 1)) / 10f) * 10;
                blueprintCost = 2 + lv + (modIdx / 4);
            }
        }

        public static bool CanUnlockOrUpgradeMod(int modIdx)
        {
            if (modIdx < 0 || modIdx >= TacticalMods.Length) return false;
            int lv = GetModLevel(modIdx);
            if (lv >= MaxModLevel) return false;
            GetModActionCost(modIdx, out int cCost, out int bpCost);
            return Coins >= cCost && Blueprints >= bpCost;
        }

        public static bool TryUnlockOrUpgradeMod(int modIdx)
        {
            if (!CanUnlockOrUpgradeMod(modIdx)) return false;
            GetModActionCost(modIdx, out int cCost, out int bpCost);
            Coins -= cCost;
            Blueprints -= bpCost;
            int nextLv = GetModLevel(modIdx) + 1;
            PlayerPrefs.SetInt($"BR2_ModLv_{modIdx}", Mathf.Clamp(nextLv, 1, MaxModLevel));
            PlayerPrefs.Save();
            return true;
        }

        public static bool IsModSlotUnlockedForStars(int slot0To2, int stars)
        {
            if (slot0To2 <= 0) return true;
            if (slot0To2 == 1) return stars >= 2;
            return stars >= 4;
        }

        public static bool IsModSlotUnlocked(int slot0To2) => IsModSlotUnlockedForStars(slot0To2, CurrentBikeStars);

        public static int GetEquippedModForBike(int bikeIdx, int slot0To2)
        {
            int b = Mathf.Clamp(bikeIdx, 0, Bikes.Length - 1);
            int s = Mathf.Clamp(slot0To2, 0, TotalModSlots - 1);
            int defMod = s == 0 ? 0 : -1;
            int val = PlayerPrefs.GetInt($"BR2_B{b}_Mod{s}", defMod);
            if (val >= TacticalMods.Length) val = -1;
            return val;
        }

        public static void SetEquippedModForBike(int bikeIdx, int slot0To2, int modIdx)
        {
            int b = Mathf.Clamp(bikeIdx, 0, Bikes.Length - 1);
            int s = Mathf.Clamp(slot0To2, 0, TotalModSlots - 1);
            PlayerPrefs.SetInt($"BR2_B{b}_Mod{s}", Mathf.Clamp(modIdx, -1, TacticalMods.Length - 1));
            PlayerPrefs.Save();
        }

        public static int GetEquippedModIndex(int slot0To2) => GetEquippedModForBike(SelectedBikeIndex, slot0To2);

        public static void EquipModInSlot(int slot0To2, int modIdx)
        {
            if (!IsModSlotUnlocked(slot0To2)) return;
            if (modIdx >= 0 && !IsModUnlocked(modIdx)) return;

            for (int s = 0; s < TotalModSlots; s++)
            {
                if (s != slot0To2 && modIdx >= 0 && GetEquippedModIndex(s) == modIdx)
                    SetEquippedModForBike(SelectedBikeIndex, s, GetEquippedModIndex(slot0To2));
            }

            SetEquippedModForBike(SelectedBikeIndex, slot0To2, modIdx);
        }

        public static int GetActiveModLevel(TacticalModType type)
        {
            int targetIdx = (int)type;
            int stars = CurrentBikeStars;
            for (int s = 0; s < TotalModSlots; s++)
            {
                if (IsModSlotUnlockedForStars(s, stars) && GetEquippedModIndex(s) == targetIdx)
                    return GetModLevel(targetIdx);
            }
            return 0;
        }

        // =========================================================================
        // 3. ARSENAL TECH LAB: UPGRADE ALL 6 ON-TRACK ITEMS & THROWABLE WEAPONS (LV.1..5)
        // =========================================================================
        public static int GetArsenalLevel(BikeRunPowerupType itemType)
        {
            var items = ArsenalItems;
            if (items != null)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    if (items[i].ItemType == itemType)
                        return GetArsenalLevelByIndex(i);
                }
            }
            return 1;
        }

        public static int GetArsenalLevelByIndex(int idx)
        {
            int clamped = Mathf.Clamp(idx, 0, 5);
            return Mathf.Clamp(PlayerPrefs.GetInt($"BR2_ArsenalLv_{clamped}", 1), 1, MaxArsenalLevel);
        }

        public static void GetArsenalUpgradeCost(int idx, out int coinCost, out int blueprintCost)
        {
            coinCost = 0;
            blueprintCost = 0;
            if (idx < 0 || idx >= ArsenalItems.Length) return;
            int lv = GetArsenalLevelByIndex(idx);
            if (lv >= MaxArsenalLevel) return;

            ArsenalTechDef def = ArsenalItems[idx];
            coinCost = Mathf.RoundToInt((def.BaseUpgradeCoins * Mathf.Pow(1.52f, lv - 1)) / 10f) * 10;
            blueprintCost = def.BaseUpgradeBlueprints + (lv - 1);
        }

        public static bool CanUpgradeArsenalItem(int idx)
        {
            if (idx < 0 || idx >= ArsenalItems.Length) return false;
            if (GetArsenalLevelByIndex(idx) >= MaxArsenalLevel) return false;
            GetArsenalUpgradeCost(idx, out int cCost, out int bpCost);
            return Coins >= cCost && Blueprints >= bpCost;
        }

        public static bool TryUpgradeArsenalItem(int idx)
        {
            if (!CanUpgradeArsenalItem(idx)) return false;
            GetArsenalUpgradeCost(idx, out int cCost, out int bpCost);
            Coins -= cCost;
            Blueprints -= bpCost;
            int nextLv = GetArsenalLevelByIndex(idx) + 1;
            PlayerPrefs.SetInt($"BR2_ArsenalLv_{idx}", Mathf.Clamp(nextLv, 1, MaxArsenalLevel));
            PlayerPrefs.Save();
            return true;
        }

        public static int GetTotalArsenalBonusPR()
        {
            int bonus = 0;
            for (int i = 0; i < 6; i++)
                bonus += (GetArsenalLevelByIndex(i) - 1) * 3;
            return bonus;
        }

        // =========================================================================
        // 4. ENHANCEABLE RIDER FASHION GEAR (★1 -> ★3 STAT UPGRADES ON OWNED GEAR!)
        // =========================================================================
        public static int GetFashionTier(int slot0To3, int itemIdx)
        {
            if (itemIdx <= 0) return 1;
            return Mathf.Clamp(PlayerPrefs.GetInt($"BR2_GearTier_{slot0To3}_{itemIdx}", 1), 1, MaxFashionTier);
        }

        public static int GetFashionEnhanceCoinCost(int slot0To3, int itemIdx)
        {
            if (itemIdx <= 0) return 0;
            int tier = GetFashionTier(slot0To3, itemIdx);
            if (tier >= MaxFashionTier) return 0;

            FashionItemDef[] arr = slot0To3 == 0 ? Helmets : (slot0To3 == 1 ? Visors : (slot0To3 == 2 ? Backpacks : Jerseys));
            if (itemIdx >= arr.Length) return 0;
            int basePrice = Mathf.Max(360, arr[itemIdx].Price);
            return Mathf.RoundToInt((basePrice * (tier == 1 ? 0.75f : 1.35f)) / 10f) * 10;
        }

        public static bool TryEnhanceFashionItem(int slot0To3, int itemIdx)
        {
            if (itemIdx <= 0) return false;
            bool owned = slot0To3 == 0 ? IsHelmetUnlocked(itemIdx)
                : (slot0To3 == 1 ? IsVisorUnlocked(itemIdx)
                    : (slot0To3 == 2 ? IsBackpackUnlocked(itemIdx) : IsJerseyUnlocked(itemIdx)));
            if (!owned) return false;

            int tier = GetFashionTier(slot0To3, itemIdx);
            if (tier >= MaxFashionTier) return false;
            int cost = GetFashionEnhanceCoinCost(slot0To3, itemIdx);
            if (Coins < cost) return false;

            Coins -= cost;
            PlayerPrefs.SetInt($"BR2_GearTier_{slot0To3}_{itemIdx}", tier + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static float GetFashionTierScale(int slot0To3, int itemIdx)
        {
            int t = GetFashionTier(slot0To3, itemIdx);
            return t == 3 ? 1.90f : (t == 2 ? 1.45f : 1.00f);
        }

        // =========================================================================
        // STAGE STARS & OWNERSHIP HELPERS
        // =========================================================================
        public static int GetStageStars(int levelNumber) => PlayerPrefs.GetInt($"BR2_Stars_{levelNumber}", 0);

        public static void SetStageStars(int levelNumber, int stars)
        {
            int cur = GetStageStars(levelNumber);
            if (stars > cur)
            {
                PlayerPrefs.SetInt($"BR2_Stars_{levelNumber}", Mathf.Clamp(stars, 0, 3));
                PlayerPrefs.Save();
            }
        }

        public static int GetTotalStars()
        {
            int total = 0;
            for (int i = 1; i <= MaxLevel; i++) total += GetStageStars(i);
            return total;
        }

        public static bool IsLevelUnlocked(int levelNumber)
        {
            return IsAllChaptersUnlockedForTest || levelNumber <= HighestUnlockedLevel;
        }

        public static void MarkLevelCompleted(int levelNumber, int starsEarned)
        {
            SetStageStars(levelNumber, starsEarned);
            if (levelNumber >= HighestUnlockedLevel && levelNumber < MaxLevel)
                HighestUnlockedLevel = levelNumber + 1;
        }

        public static bool IsBikeUnlocked(int idx) => idx <= 0 || ((PlayerPrefs.GetInt(KeyBikeMask, 1) & (1 << idx)) != 0);

        public static bool TryBuyOrSelectBike(int idx)
        {
            if (idx < 0 || idx >= Bikes.Length) return false;
            if (IsBikeUnlocked(idx)) { SelectedBikeIndex = idx; return true; }
            if (Coins < Bikes[idx].Price) return false;
            Coins -= Bikes[idx].Price;
            PlayerPrefs.SetInt(KeyBikeMask, PlayerPrefs.GetInt(KeyBikeMask, 1) | (1 << idx));
            SelectedBikeIndex = idx;
            PlayerPrefs.Save();
            return true;
        }

        public static bool IsFashionUnlocked(string maskKey, int idx)
        {
            if (idx <= 0) return true;
            return (PlayerPrefs.GetInt(maskKey, 1) & (1 << idx)) != 0;
        }

        public static bool TryBuyOrSelectHelmet(int idx) => TryBuyFashion(KeyHelmetMask, Helmets, idx, v => SelectedHelmetIndex = v);
        public static bool TryBuyOrSelectVisor(int idx) => TryBuyFashion(KeyVisorMask, Visors, idx, v => SelectedVisorIndex = v);
        public static bool TryBuyOrSelectBackpack(int idx) => TryBuyFashion(KeyPackMask, Backpacks, idx, v => SelectedBackpackIndex = v);
        public static bool TryBuyOrSelectJersey(int idx) => TryBuyFashion(KeyJerseyMask, Jerseys, idx, v => SelectedJerseyIndex = v);

        public static bool IsHelmetUnlocked(int idx) => IsFashionUnlocked(KeyHelmetMask, idx);
        public static bool IsVisorUnlocked(int idx) => IsFashionUnlocked(KeyVisorMask, idx);
        public static bool IsBackpackUnlocked(int idx) => IsFashionUnlocked(KeyPackMask, idx);
        public static bool IsJerseyUnlocked(int idx) => IsFashionUnlocked(KeyJerseyMask, idx);

        private static bool TryBuyFashion(string maskKey, FashionItemDef[] items, int idx, Action<int> setter)
        {
            if (idx < 0 || idx >= items.Length) return false;
            if (IsFashionUnlocked(maskKey, idx)) { setter(idx); return true; }
            if (Coins < items[idx].Price) return false;
            Coins -= items[idx].Price;
            PlayerPrefs.SetInt(maskKey, PlayerPrefs.GetInt(maskKey, 1) | (1 << idx));
            setter(idx);
            PlayerPrefs.Save();
            return true;
        }

        public static bool HasAnyAffordableGarageAction()
        {
            if (CanEvolveBike(SelectedBikeIndex)) return true;

            int cap = CurrentBikePartCap;
            int minPartCost = int.MaxValue;
            if (FrameLevel < cap) minPartCost = Mathf.Min(minPartCost, GetPartUpgradeCost(FrameLevel));
            if (TiresLevel < cap) minPartCost = Mathf.Min(minPartCost, GetPartUpgradeCost(TiresLevel));
            if (DrivetrainLevel < cap) minPartCost = Mathf.Min(minPartCost, GetPartUpgradeCost(DrivetrainLevel));
            if (NitroLevel < cap) minPartCost = Mathf.Min(minPartCost, GetPartUpgradeCost(NitroLevel));
            if (SuspensionLevel < cap) minPartCost = Mathf.Min(minPartCost, GetPartUpgradeCost(SuspensionLevel));
            if (BrakesLevel < cap) minPartCost = Mathf.Min(minPartCost, GetPartUpgradeCost(BrakesLevel));
            if (Coins >= minPartCost) return true;

            for (int m = 0; m < TacticalMods.Length; m++)
                if (CanUnlockOrUpgradeMod(m)) return true;

            for (int a = 0; a < ArsenalItems.Length; a++)
                if (CanUpgradeArsenalItem(a)) return true;

            return false;
        }

        // =========================================================================
        // EFFECTIVE POWER RATING (PR) & COMBINED PHYSICS / SCENARIO STATS
        // =========================================================================
        public static int GetEffectiveHelmetPR()
        {
            return Mathf.RoundToInt(CurrentHelmet.BonusPR * GetFashionTierScale(0, SelectedHelmetIndex));
        }

        public static int GetBikePR(int bikeIdx)
        {
            int idx = Mathf.Clamp(bikeIdx, 0, Bikes.Length - 1);
            BikeModelDef b = Bikes[idx];
            int f = GetBikePartLevel(idx, "Frame");
            int t = GetBikePartLevel(idx, "Tires");
            int d = GetBikePartLevel(idx, "Drive");
            int n = GetBikePartLevel(idx, "Nitro");
            int s = GetBikePartLevel(idx, "Susp");
            int k = GetBikePartLevel(idx, "Brakes");
            int stars = GetBikeStars(idx);

            int partPR = (f - 1) * 8 + (t - 1) * 7 + (d - 1) * 7 + (n - 1) * 7 + (s - 1) * 6 + (k - 1) * 6;
            int evoPR = GetStarEvoBonusPR(stars);

            int modPR = 0;
            for (int slot = 0; slot < TotalModSlots; slot++)
            {
                if (!IsModSlotUnlockedForStars(slot, stars)) continue;
                int mIdx = GetEquippedModForBike(idx, slot);
                if (mIdx >= 0 && mIdx < TacticalMods.Length)
                    modPR += GetModLevel(mIdx) * TacticalMods[mIdx].BonusPRPerLevel;
            }

            return b.BasePR + partPR + evoPR + modPR + GetEffectiveHelmetPR() + GetTotalArsenalBonusPR();
        }

        public static int GetCurrentBikePR() => GetBikePR(SelectedBikeIndex);

        public static float GetMaxSpeed()
        {
            float starMult = CurrentBikeStars >= 2 ? 1.03f : 1.00f;
            return (CurrentBike.BaseSpeed + (FrameLevel - 1) * 0.56f) * starMult;
        }

        public static float GetAcceleration()
        {
            float starMult = CurrentBikeStars >= 3 ? 1.06f : 1.00f;
            return (CurrentBike.BaseAccel + (DrivetrainLevel - 1) * 0.80f) * starMult;
        }

        public static float GetTireGripBonus()
        {
            return CurrentBike.BaseGrip + (TiresLevel - 1) * 0.044f + (SuspensionLevel - 1) * 0.015f;
        }

        public static float GetBrakeCarvingTurnBonus()
        {
            return (BrakesLevel - 1) * 1.85f;
        }

        public static float GetNitroBonusSpeed()
        {
            return CurrentBike.BaseNitro + (NitroLevel - 1) * 0.36f;
        }

        public static float GetNitroDuration()
        {
            float baseDur = 2.6f + (NitroLevel - 1) * 0.24f;
            if (CurrentBike.Perk == BikePerkType.OverdriveMaster)
                baseDur *= (CurrentBikeStars >= 3 ? 1.32f : 1.25f);
            float packBonus = CurrentBackpack.NitroDurBonus * GetFashionTierScale(2, SelectedBackpackIndex);
            baseDur *= (1.0f + packBonus);
            return baseDur;
        }

        public static float GetPowerupDurationMultiplier()
        {
            float visorBonus = CurrentVisor.PowerupDurBonus * GetFashionTierScale(1, SelectedVisorIndex);
            return 1.0f + visorBonus;
        }

        public static float GetStartingNitroCharge()
        {
            float startNos = CurrentBike.Perk == BikePerkType.OverdriveMaster ? 65f : 25f;
            if (CurrentBikeStars >= 4) startNos += 15f;
            return Mathf.Clamp(startNos, 0f, 95f);
        }

        public static int GetFeverComboThreshold()
        {
            return CurrentBikeStars >= 5 ? 4 : 5;
        }

        public static float GetComboWindowDuration()
        {
            int extLv = GetActiveModLevel(TacticalModType.ComboExtender);
            return 4.5f + (extLv > 0 ? (0.9f + extLv * 0.6f) : 0f);
        }

        public static float GetMidasCoinMultiplier()
        {
            int midasLv = GetActiveModLevel(TacticalModType.MidasReactor);
            return midasLv > 0 ? (1.08f + midasLv * 0.08f) : 1.0f;
        }

        public static float GetJumpBoostFactor()
        {
            return 1.0f + (FrameLevel - 1) * 0.016f + (SuspensionLevel - 1) * 0.032f;
        }

        public static float GetLandingPumpSpeedBonus()
        {
            return 2.2f + (SuspensionLevel - 1) * 0.28f;
        }

        public static float GetIncomeMultiplier()
        {
            float starBonus = 1.0f + GetTotalStars() * 0.004f; // Up to +57.6% at 144/144 Full Campaign Mastery
            float leagueBonus = BikeRunScenarioDirector.GetCurrentLeague().CoinBonusMultiplier;
            float jerseyBonus = 1.0f + CurrentJersey.CoinBonusPct * GetFashionTierScale(3, SelectedJerseyIndex);
            return starBonus * leagueBonus * jerseyBonus;
        }
    }
}
