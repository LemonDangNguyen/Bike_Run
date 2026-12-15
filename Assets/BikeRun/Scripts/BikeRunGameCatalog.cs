using System;
using UnityEngine;

namespace BikeRun
{
    public enum TacticalModType
    {
        LaunchIgniter = 0,   // Wider Rocket-Start Green Zone + stronger start boost
        VortexMagnet = 1,    // Passive coin pull radius + longer Magnet duration
        TitaniumBumper = 2,  // Auto-win standard rival shoves + reduced crash speed loss
        DraftTurbine = 3,    // +35% Slipstream range + faster drafting Nitro charge
        AeroGyro = 4,        // +30%..+70% Air-Whip & ramp landing Nitro/score bonus
        MidasReactor = 5,    // +16%..+48% extra race coins from track, crates & takedowns
        ComboExtender = 6,   // +1.5s..+3.9s longer Combo timer -> reach Hyper Fever effortlessly!
        NearMissRadar = 7,   // Wider Near-Miss sensor + +35%..+95% Near-Miss Nitro!
        BossBreaker = 8,     // Extra Boss hit loot + deals 2x Armor damage at Lv.3+!
        GateOvercharger = 9, // +25%..+65% Sky Ring/Turbo Gate Nitro & extra Blitz Time!
        CrateScavenger = 10, // Higher Tech Blueprint drop rate from Crates + extra Crate Nitro!
        FinalSprintJet = 11  // Auto-injects +35%..+75% Nitro & extra top speed in final 150m!
    }

    [Serializable]
    public struct TacticalModDef
    {
        public TacticalModType ModType;
        public string Name;
        public string ShortTag;
        public int UnlockCoins;
        public int UnlockBlueprints;
        public int BonusPRPerLevel;
        public Color AccentColor;

        public string GetEffectSummary(int level)
        {
            int lv = Mathf.Clamp(level <= 0 ? 1 : level, 1, 5);
            bool vi = BikeRunLocalization.IsVietnamese;
            switch (ModType)
            {
                case TacticalModType.LaunchIgniter:
                    return vi ? $"MỞ RỘNG VÙNG XANH • VỌT ĐỀ-PA +{14 + lv * 6}%" : $"WIDER GREEN ZONE • LAUNCH BOOST +{14 + lv * 6}%";
                case TacticalModType.VortexMagnet:
                    return vi ? $"TỰ HÚT XU {4.5f + lv * 1.0f:F1}m • NAM CHÂM +{1.0f + lv * 0.5f:F1}s" : $"AUTO-PULL {4.5f + lv * 1.0f:F1}m • MAGNET +{1.0f + lv * 0.5f:F1}s";
                case TacticalModType.TitaniumBumper:
                    return vi ? $"CHỐNG ĐẨY VAI • GIẢM MẤT TỐC {42 + lv * 8}%" : $"SHOVE ARMOR • -{42 + lv * 8}% CRASH SPEED LOSS";
                case TacticalModType.DraftTurbine:
                    return vi ? $"TẦM NÚP GIÓ +35% • SẠC NITRO +{20 + lv * 10}%" : $"SLIPSTREAM +35% RANGE • +{20 + lv * 10}% NITRO";
                case TacticalModType.AeroGyro:
                    return vi ? $"QUẪY AERO WHIP & BẬT DỐC +{20 + lv * 10}% NITRO" : $"AIR-WHIP & RAMP LANDING +{20 + lv * 10}% NITRO";
                case TacticalModType.MidasReactor:
                    return vi ? $"TĂNG +{8 + lv * 8}% XU NHẶT & HẠ ĐỐI THỦ" : $"+{8 + lv * 8}% COINS FROM TRACK & TAKEDOWNS";
                case TacticalModType.ComboExtender:
                    return vi ? $"GIỮ CHUỖI COMBO +{0.9f + lv * 0.6f:F1}s (DỄ LÊN FEVER)" : $"COMBO WINDOW +{0.9f + lv * 0.6f:F1}s (EASIER FEVER)";
                case TacticalModType.NearMissRadar:
                    return vi ? $"MỞ RỘNG CẢM BIẾN • LÁCH SÁT +{20 + lv * 15}% NITRO" : $"WIDER SENSOR • NEAR-MISS +{20 + lv * 15}% NITRO";
                case TacticalModType.BossBreaker:
                    return vi
                        ? (lv >= 3 ? $"PHÁ 2 GIÁP TRÙM/CÚ • THƯỞNG +{20 + lv * 20}% XU" : $"ĐÁNH TRÙM +{20 + lv * 20}% XU (CẤP 3 PHÁ 2 GIÁP)")
                        : (lv >= 3 ? $"2X BOSS ARMOR DMG • +{20 + lv * 20}% BOSS COINS" : $"+{20 + lv * 20}% BOSS LOOT (LV.3 DEALS 2X DMG)");
                case TacticalModType.GateOvercharger:
                    return vi ? $"XUYÊN VÒNG +{15 + lv * 10}% NITRO & +{0.4f + lv * 0.32f:F1}s GIỜ" : $"SKY RINGS +{15 + lv * 10}% NITRO & +{0.4f + lv * 0.32f:F1}s TIME";
                case TacticalModType.CrateScavenger:
                    return vi ? $"{20 + lv * 6}% RỚT BẢN VẼ THÙNG & +{20 + lv * 10}% NITRO" : $"{20 + lv * 6}% CRATE BLUEPRINT DROP & +{20 + lv * 10}% NOS";
                case TacticalModType.FinalSprintJet:
                    return vi ? $"150M CUỐI: BƠM +{25 + lv * 10}% NITRO & TĂNG TỐC" : $"FINAL 150M: +{25 + lv * 10}% NITRO & SPRINT SURGE";
                default:
                    return ShortTag;
            }
        }
    }

    [Serializable]
    public struct ArsenalTechDef
    {
        public BikeRunPowerupType ItemType;
        public string Name;
        public string CategoryTag;
        public int BaseUpgradeCoins;
        public int BaseUpgradeBlueprints;
        public Color AccentColor;

        public string GetEffectSummary(int level)
        {
            int lv = Mathf.Clamp(level, 1, 5);
            bool vi = BikeRunLocalization.IsVietnamese;
            switch (ItemType)
            {
                case BikeRunPowerupType.Magnet:
                    return vi ? $"HÚT XU {7.5f + (lv - 1) * 1.0f:F1}s • BÁN KÍNH {14 + (lv - 1) * 1.5f:F0}m" : $"PULL COINS {7.5f + (lv - 1) * 1.0f:F1}s • RADIUS {14 + (lv - 1) * 1.5f:F0}m";
                case BikeRunPowerupType.Shield:
                    return vi ? $"CHẶN ĐÒN NÉM {7.5f + (lv - 1) * 1.0f:F1}s • +{15 + (lv - 1) * 5}% NITRO" : $"BLOCKS THROWS {7.5f + (lv - 1) * 1.0f:F1}s • +{15 + (lv - 1) * 5}% NOS";
                case BikeRunPowerupType.CrashHammer:
                    return vi ? $"NÉM NGÃ ĐỊCH {52 + (lv - 1) * 7}m • +{20 + (lv - 1) * 6} XU" : $"THROW WRECK {52 + (lv - 1) * 7}m • +{20 + (lv - 1) * 6} COINS";
                case BikeRunPowerupType.CryoSlowBomb:
                    return vi ? $"NỔ BĂNG {4.8f + (lv - 1) * 0.65f:F1}m • ĐÓNG CHẬM {4.0f + (lv - 1) * 0.5f:F1}s" : $"BLAST {4.8f + (lv - 1) * 0.65f:F1}m • FREEZE SLOW {4.0f + (lv - 1) * 0.5f:F1}s";
                case BikeRunPowerupType.EmpShockwave:
                    return vi ? $"SÉT {26 + (lv - 1) * 4}m PHÁ ĐẠN • +{16 + (lv - 1) * 5} XU/ĐỊCH" : $"{26 + (lv - 1) * 4}m EMP BLAST • +{16 + (lv - 1) * 5} COINS/HIT";
                case BikeRunPowerupType.GoldenOverclock:
                    return vi ? $"BẤT TỬ & X2 XU TRONG {5.0f + (lv - 1) * 0.7f:F1}s" : $"INVINCIBLE & 2X COINS FOR {5.0f + (lv - 1) * 0.7f:F1}s";
                default:
                    return CategoryTag;
            }
        }
    }

    /// <summary>
    /// Data-Driven ScriptableObject Catalog for Bikes, 12 Tactical Mod Chips, 6 Upgradeable On-Track Arsenal Items,
    /// and Stat-Boosting Enhanceable Rider Gear (Bilingual Vietnamese / English).
    /// </summary>
    [CreateAssetMenu(fileName = "BikeRunGameCatalog", menuName = "BikeRun/Game Scenario Catalog")]
    public class BikeRunGameCatalog : ScriptableObject
    {
        public const int CurrentEconomyVersion = 3;

        public int economyVersion;
        public BikeModelDef[] bikes;
        public TacticalModDef[] tacticalMods;
        public ArsenalTechDef[] arsenalItems;
        public FashionItemDef[] helmets;
        public FashionItemDef[] visors;
        public FashionItemDef[] backpacks;
        public FashionItemDef[] jerseys;

        [NonSerialized] private int _localizedLangCode = -1;
        private static BikeRunGameCatalog _active;

        public static BikeRunGameCatalog Active
        {
            get
            {
                if (_active == null)
                {
                    _active = Resources.Load<BikeRunGameCatalog>("GameData/BikeRunGameCatalog");
                    if (_active == null)
                    {
                        _active = CreateInstance<BikeRunGameCatalog>();
                        _active.hideFlags = HideFlags.HideAndDontSave;
                    }
                }
                _active.EnsureLocalized();
                return _active;
            }
        }

        public void EnsureLocalized()
        {
            int wantLang = (int)BikeRunLocalization.CurrentLanguage;
            string expectedFirstBike = wantLang == (int)BikeRunLanguage.Vietnamese ? "XE BMX PHỐ" : "CITY BMX";
            if (_localizedLangCode != wantLang
                || economyVersion != CurrentEconomyVersion
                || bikes == null || bikes.Length == 0 || bikes[0].Name != expectedFirstBike
                || tacticalMods == null || tacticalMods.Length < 12
                || arsenalItems == null || arsenalItems.Length < 6)
            {
                PopulateDefaults();
            }
        }

        public void PopulateDefaults()
        {
            _localizedLangCode = (int)BikeRunLocalization.CurrentLanguage;
            economyVersion = CurrentEconomyVersion;
            bikes = CreateDefaultBikes();
            tacticalMods = CreateDefaultTacticalMods();
            arsenalItems = CreateDefaultArsenalItems();
            helmets = CreateDefaultHelmets();
            visors = CreateDefaultVisors();
            backpacks = CreateDefaultBackpacks();
            jerseys = CreateDefaultJerseys();
        }

        private static string L(string vi, string en) => BikeRunLocalization.Tr(vi, en);

        public static BikeModelDef[] CreateDefaultBikes()
        {
            return new[]
            {
                new BikeModelDef
                {
                    Name = L("XE BMX PHỐ", "CITY BMX"), ClassTag = L("ĐƯỜNG PHỐ", "URBAN STREET"), TierTag = L("PHỔ THÔNG", "COMMON"), BodyStyle = VehicleBodyStyle.CityBMX,
                    FrameTint = new Color(0.95f, 0.97f, 1.00f), AccentColor = new Color(0.14f, 0.78f, 0.98f),
                    Price = 0, BasePR = 100, BaseSpeed = 17.6f, BaseAccel = 14.2f, BaseGrip = 1.02f, BaseNitro = 6.2f,
                    Perk = BikePerkType.Balanced, PerkTitle = L("LINH HOẠT", "AGILE"),
                    PerkDesc = L("Xe BMX khởi đầu cân bằng, đánh lái nhạy bén", "Balanced street BMX with responsive cornering")
                },
                new BikeModelDef
                {
                    Name = L("XE ĐỊA HÌNH", "TRAIL ENDURO"), ClassTag = L("ĐỔ ĐÈO MTB", "DOWNHILL MTB"), TierTag = L("HIẾM", "RARE"), BodyStyle = VehicleBodyStyle.MountainEnduro,
                    FrameTint = new Color(0.24f, 0.86f, 0.34f), AccentColor = new Color(1.00f, 0.74f, 0.14f),
                    Price = 1850, BasePR = 148, BaseSpeed = 18.9f, BaseAccel = 15.6f, BaseGrip = 1.20f, BaseNitro = 6.9f,
                    Perk = BikePerkType.OffRoadGrip, PerkTitle = L("VUA ĐỊA HÌNH", "OFF-ROAD KING"),
                    PerkDesc = L("Lốp gai bám đường +30% trên Đất sỏi, Cát & Bùn", "+30% tire grip & speed on Gravel, Sand & Mud")
                },
                new BikeModelDef
                {
                    Name = L("XE KHÍ ĐỘNG", "AERO CARBON"), ClassTag = L("ĐUA CARBON", "CARBON PRO"), TierTag = L("HIẾM+", "RARE+"), BodyStyle = VehicleBodyStyle.AeroTTRacer,
                    FrameTint = new Color(0.98f, 0.22f, 0.20f), AccentColor = new Color(1.00f, 0.94f, 0.26f),
                    Price = 4600, BasePR = 198, BaseSpeed = 20.4f, BaseAccel = 16.4f, BaseGrip = 1.12f, BaseNitro = 7.6f,
                    Perk = BikePerkType.SlipstreamPro, PerkTitle = L("NÚP GIÓ +45%", "DRAFT +45%"),
                    PerkDesc = L("Vành đĩa khí động: hút gió & sạc Nitro nhanh +45%", "Aero disc wheels: +45% Slipstream speed & Nitro charge")
                },
                new BikeModelDef
                {
                    Name = L("XE BĂNG TUYẾT", "SNOW TRACKER"), ClassTag = L("ĐIỆN BẮC CỰC", "ARCTIC E-BIKE"), TierTag = L("SỬ THI", "EPIC"), BodyStyle = VehicleBodyStyle.FatSnowEBike,
                    FrameTint = new Color(0.22f, 0.76f, 1.00f), AccentColor = new Color(0.14f, 0.96f, 1.00f),
                    Price = 9200, BasePR = 252, BaseSpeed = 21.6f, BaseAccel = 17.6f, BaseGrip = 1.32f, BaseNitro = 8.2f,
                    Perk = BikePerkType.IceCarver, PerkTitle = L("PHÁ BĂNG", "ICE CARVER"),
                    PerkDesc = L("Chống trượt tuyết tuyệt đối & giảm 65% Bom Băng!", "Zero ice slide penalty & shrugs off 65% Cryo Freeze!")
                },
                new BikeModelDef
                {
                    Name = L("MÔ-TÔ CHIẾN", "STREET FIGHTER"), ClassTag = L("PHÂN KHỐI LỚN", "HEAVY MOTO"), TierTag = L("SỬ THI+", "EPIC+"), BodyStyle = VehicleBodyStyle.StreetMotorbike,
                    FrameTint = new Color(0.98f, 0.44f, 0.10f), AccentColor = new Color(1.00f, 0.24f, 0.12f),
                    Price = 16500, BasePR = 310, BaseSpeed = 23.0f, BaseAccel = 19.0f, BaseGrip = 1.26f, BaseNitro = 9.0f,
                    Perk = BikePerkType.Bulldozer, PerkTitle = L("ỦI ĐẬP PHÁ", "BULLDOZER"),
                    PerkDesc = L("Húc gãy rào chắn trực diện +50% Xu hạ đối thủ", "Smashes barriers head-on & +50% Takedown coins")
                },
                new BikeModelDef
                {
                    Name = L("SIÊU XE CYBER", "HYPER CYBER"), ClassTag = L("PHẢN LỰC TƯƠNG LAI", "PLASMA JET"), TierTag = L("HUYỀN THOẠI", "LEGENDARY"), BodyStyle = VehicleBodyStyle.HyperCyberBike,
                    FrameTint = new Color(0.12f, 0.14f, 0.20f), AccentColor = new Color(0.08f, 0.96f, 1.00f),
                    Price = 28000, BasePR = 375, BaseSpeed = 24.6f, BaseAccel = 20.6f, BaseGrip = 1.38f, BaseNitro = 10.2f,
                    Perk = BikePerkType.OverdriveMaster, PerkTitle = L("QUÁ TẢI PLASMA", "PLASMA CORE"),
                    PerkDesc = L("Xuất phát sẵn 65% Nitro & kéo dài phản lực +25%", "Starts with 65% Nitro & +25% Overdrive duration")
                }
            };
        }

        public static TacticalModDef[] CreateDefaultTacticalMods()
        {
            return new[]
            {
                new TacticalModDef { ModType = TacticalModType.LaunchIgniter,   Name = L("ĐỀ-PA TÊN LỬA", "LAUNCH IGNITER"),   ShortTag = L("VỌT XUẤT PHÁT", "ROCKET START"),  UnlockCoins = 0,    UnlockBlueprints = 0,  BonusPRPerLevel = 4, AccentColor = new Color(0.20f, 0.98f, 0.50f) },
                new TacticalModDef { ModType = TacticalModType.VortexMagnet,    Name = L("NAM CHÂM XOÁY", "VORTEX MAGNET"),    ShortTag = L("HÚT XU TỰ ĐỘNG", "COIN PULL"),    UnlockCoins = 550,  UnlockBlueprints = 3,  BonusPRPerLevel = 4, AccentColor = new Color(0.16f, 0.90f, 1.00f) },
                new TacticalModDef { ModType = TacticalModType.ComboExtender,   Name = L("GIỮ LỬA COMBO", "COMBO EXTENDER"),   ShortTag = L("DỄ LÊN FEVER", "EASY FEVER"),     UnlockCoins = 680,  UnlockBlueprints = 3,  BonusPRPerLevel = 4, AccentColor = new Color(1.00f, 0.72f, 0.20f) },
                new TacticalModDef { ModType = TacticalModType.TitaniumBumper,  Name = L("CẢN THÉP TITAN", "TITAN BUMPER"),    ShortTag = L("GIÁP CHỐNG VA", "IMPACT ARMOR"),  UnlockCoins = 850,  UnlockBlueprints = 4,  BonusPRPerLevel = 5, AccentColor = new Color(1.00f, 0.50f, 0.18f) },
                new TacticalModDef { ModType = TacticalModType.NearMissRadar,   Name = L("RADAR LÁCH SÁT", "NEAR-MISS RADAR"), ShortTag = L("SẠC NITRO LÁCH", "DODGE NITRO"),  UnlockCoins = 1050, UnlockBlueprints = 5,  BonusPRPerLevel = 5, AccentColor = new Color(0.22f, 0.96f, 0.80f) },
                new TacticalModDef { ModType = TacticalModType.DraftTurbine,    Name = L("TUA-BIN NÚP GIÓ", "DRAFT TURBINE"),  ShortTag = L("HÚT GIÓ XA HƠN", "LONG DRAFT"),   UnlockCoins = 1280, UnlockBlueprints = 6,  BonusPRPerLevel = 5, AccentColor = new Color(0.32f, 0.78f, 1.00f) },
                new TacticalModDef { ModType = TacticalModType.CrateScavenger,  Name = L("SĂN THÙNG ĐỒ", "CRATE HUNTER"),      ShortTag = L("RỚT BẢN VẼ+", "BLUEPRINT+"),      UnlockCoins = 1550, UnlockBlueprints = 7,  BonusPRPerLevel = 5, AccentColor = new Color(0.98f, 0.62f, 0.16f) },
                new TacticalModDef { ModType = TacticalModType.AeroGyro,        Name = L("CON QUAY GIÓ", "AERO GYRO"),         ShortTag = L("BAY DỐC NITRO+", "JUMP NITRO+"),  UnlockCoins = 1880, UnlockBlueprints = 8,  BonusPRPerLevel = 6, AccentColor = new Color(0.78f, 0.42f, 1.00f) },
                new TacticalModDef { ModType = TacticalModType.GateOvercharger, Name = L("SẠC CỔNG TURBO", "GATE CHARGER"),    ShortTag = L("CỘNG GIỜ & NOS", "TIME & NOS+"),  UnlockCoins = 2250, UnlockBlueprints = 9,  BonusPRPerLevel = 6, AccentColor = new Color(0.14f, 0.94f, 1.00f) },
                new TacticalModDef { ModType = TacticalModType.MidasReactor,    Name = L("LÒ HOÀNG KIM", "MIDAS REACTOR"),     ShortTag = L("TĂNG XU NHẶT+", "COIN BONUS+"),   UnlockCoins = 2750, UnlockBlueprints = 10, BonusPRPerLevel = 6, AccentColor = new Color(1.00f, 0.84f, 0.18f) },
                new TacticalModDef { ModType = TacticalModType.BossBreaker,     Name = L("ĐẠN PHÁ TRÙM", "BOSS BREAKER"),      ShortTag = L("X2 SÁT THƯƠNG", "2X BOSS DMG"),   UnlockCoins = 3400, UnlockBlueprints = 12, BonusPRPerLevel = 7, AccentColor = new Color(1.00f, 0.30f, 0.24f) },
                new TacticalModDef { ModType = TacticalModType.FinalSprintJet,  Name = L("PHẢN LỰC VỀ ĐÍCH", "SPRINT JET"),    ShortTag = L("BỨT TỐC 150M", "150M SURGE"),     UnlockCoins = 4200, UnlockBlueprints = 14, BonusPRPerLevel = 7, AccentColor = new Color(0.96f, 0.36f, 0.92f) }
            };
        }

        public static ArsenalTechDef[] CreateDefaultArsenalItems()
        {
            return new[]
            {
                new ArsenalTechDef { ItemType = BikeRunPowerupType.Magnet,          Name = L("NAM CHÂM HÚT XU", "COIN MAGNET"),    CategoryTag = L("ITEM HỖ TRỢ", "UTILITY"),         BaseUpgradeCoins = 450, BaseUpgradeBlueprints = 2, AccentColor = new Color(0.16f, 0.90f, 1.00f) },
                new ArsenalTechDef { ItemType = BikeRunPowerupType.Shield,          Name = L("KHIÊN NĂNG LƯỢNG", "ENERGY SHIELD"), CategoryTag = L("CHẶN ĐÒN NÉM", "DEFENSE"),        BaseUpgradeCoins = 480, BaseUpgradeBlueprints = 2, AccentColor = new Color(0.20f, 0.96f, 0.52f) },
                new ArsenalTechDef { ItemType = BikeRunPowerupType.CrashHammer,     Name = L("BÚA CHIẾN NÉM", "CRASH HAMMER"),     CategoryTag = L("NÉM HẠ NGÃ", "THROW KNOCKOUT"),   BaseUpgradeCoins = 620, BaseUpgradeBlueprints = 2, AccentColor = new Color(1.00f, 0.38f, 0.18f) },
                new ArsenalTechDef { ItemType = BikeRunPowerupType.CryoSlowBomb,    Name = L("BOM BĂNG CHẬM", "CRYO SLOW BOMB"),   CategoryTag = L("NÉM ĐÓNG BĂNG", "THROW FREEZE"),  BaseUpgradeCoins = 680, BaseUpgradeBlueprints = 3, AccentColor = new Color(0.24f, 0.94f, 1.00f) },
                new ArsenalTechDef { ItemType = BikeRunPowerupType.EmpShockwave,    Name = L("VÒM SÉT EMP", "EMP SHOCKWAVE"),      CategoryTag = L("PHÁ ĐẠN & CHOÁNG", "AOE BLAST"),  BaseUpgradeCoins = 780, BaseUpgradeBlueprints = 3, AccentColor = new Color(0.84f, 0.34f, 1.00f) },
                new ArsenalTechDef { ItemType = BikeRunPowerupType.GoldenOverclock, Name = L("HÓA VÀNG 24K", "24K OVERCLOCK"),     CategoryTag = L("BẤT TỬ & X2 XU", "INVINCIBLE"),   BaseUpgradeCoins = 950, BaseUpgradeBlueprints = 4, AccentColor = new Color(1.00f, 0.84f, 0.18f) }
            };
        }

        public static FashionItemDef[] CreateDefaultHelmets()
        {
            return new[]
            {
                new FashionItemDef { Name = L("KHÔNG ĐỘI MŨ", "NO HELMET"),       Price = 0,    PrimaryColor = Color.clear,                    AccentColor = Color.white,                    BonusPR = 0,  PerkLabel = L("MẶC ĐỊNH", "DEFAULT") },
                new FashionItemDef { Name = L("MŨ ĐUA KHÍ ĐỘNG", "AERO HELMET"),  Price = 420,  PrimaryColor = new Color(0.96f, 0.24f, 0.22f), AccentColor = Color.white,                    BonusPR = 5,  PerkLabel = L("+5 LC", "+5 PR") },
                new FashionItemDef { Name = L("MŨ BMX PHỐ", "STREET BMX LID"),    Price = 1150, PrimaryColor = new Color(0.18f, 0.22f, 0.28f), AccentColor = new Color(0.16f, 0.88f, 0.98f), BonusPR = 10, PerkLabel = L("+10 LC", "+10 PR") },
                new FashionItemDef { Name = L("MŨ CARBON ĐÈO", "CARBON ENDURO"),  Price = 2600, PrimaryColor = new Color(0.14f, 0.16f, 0.20f), AccentColor = new Color(0.98f, 0.56f, 0.12f), BonusPR = 16, PerkLabel = L("+16 LC", "+16 PR") },
                new FashionItemDef { Name = L("VƯƠNG MIỆN VÀNG", "GOLDEN CROWN"), Price = 6400, PrimaryColor = new Color(1.00f, 0.82f, 0.20f), AccentColor = new Color(1.00f, 0.94f, 0.55f), BonusPR = 24, PerkLabel = L("+24 LC", "+24 PR") }
            };
        }

        public static FashionItemDef[] CreateDefaultVisors()
        {
            return new[]
            {
                new FashionItemDef { Name = L("KHÔNG ĐEO KÍNH", "NO VISOR"),      Price = 0,    PrimaryColor = Color.clear,                    AccentColor = Color.white,                  PowerupDurBonus = 0.00f, PerkLabel = L("MẶC ĐỊNH", "DEFAULT") },
                new FashionItemDef { Name = L("KÍNH THỂ THAO", "SPORT SHADES"),   Price = 360,  PrimaryColor = new Color(0.10f, 0.12f, 0.16f), AccentColor = new Color(0.25f, 0.85f, 1.0f), PowerupDurBonus = 0.07f, PerkLabel = "+7% ITEM" },
                new FashionItemDef { Name = L("KÍNH NEON CYBER", "CYBER VISOR"),  Price = 1050, PrimaryColor = new Color(0.12f, 0.95f, 0.72f), AccentColor = Color.white,                  PowerupDurBonus = 0.14f, PerkLabel = "+14% ITEM" },
                new FashionItemDef { Name = L("KÍNH HOÀNG KIM", "GOLD IRIDIUM"),  Price = 2800, PrimaryColor = new Color(1.00f, 0.78f, 0.16f), AccentColor = new Color(1f, 0.95f, 0.6f),    PowerupDurBonus = 0.22f, PerkLabel = "+22% ITEM" }
            };
        }

        public static FashionItemDef[] CreateDefaultBackpacks()
        {
            return new[]
            {
                new FashionItemDef { Name = L("KHÔNG ĐEO BALO", "NO PACK"),       Price = 0,    PrimaryColor = Color.clear,                    AccentColor = Color.white,                    NitroDurBonus = 0.00f, PerkLabel = L("MẶC ĐỊNH", "DEFAULT") },
                new FashionItemDef { Name = L("BALO KHÍ ĐỘNG", "AERO HYDRO"),     Price = 480,  PrimaryColor = new Color(0.18f, 0.56f, 0.96f), AccentColor = Color.white,                    NitroDurBonus = 0.06f, PerkLabel = "+6% NITRO" },
                new FashionItemDef { Name = L("BÌNH PHẢN LỰC", "JET THRUSTER"),   Price = 1950, PrimaryColor = new Color(0.16f, 0.20f, 0.26f), AccentColor = new Color(0.12f, 0.92f, 1.0f),  NitroDurBonus = 0.14f, PerkLabel = "+14% NITRO" },
                new FashionItemDef { Name = L("ĐÔI CÁNH VÀNG", "GOLDEN WINGS"),   Price = 5800, PrimaryColor = new Color(1.00f, 0.80f, 0.22f), AccentColor = new Color(0.98f, 0.34f, 0.16f), NitroDurBonus = 0.22f, PerkLabel = "+22% NITRO" }
            };
        }

        public static FashionItemDef[] CreateDefaultJerseys()
        {
            return new[]
            {
                new FashionItemDef { Name = L("ÁO MẶC ĐỊNH", "DEFAULT JERSEY"),    Price = 0,    PrimaryColor = Color.white,                    AccentColor = Color.white,  CoinBonusPct = 0.00f, PerkLabel = L("MẶC ĐỊNH", "DEFAULT") },
                new FashionItemDef { Name = L("ÁO ĐỎ RỰC LỬA", "CRIMSON BLAZE"),   Price = 380,  PrimaryColor = new Color(1.00f, 0.62f, 0.60f), AccentColor = Color.red,    CoinBonusPct = 0.05f, PerkLabel = L("+5% XU", "+5% COINS") },
                new FashionItemDef { Name = L("ÁO XANH BĂNG", "ARCTIC CYAN"),      Price = 880,  PrimaryColor = new Color(0.62f, 0.82f, 1.00f), AccentColor = Color.cyan,   CoinBonusPct = 0.09f, PerkLabel = L("+9% XU", "+9% COINS") },
                new FashionItemDef { Name = L("ÁO LỤC TIA CHỚP", "VOLT LIME"),     Price = 1850, PrimaryColor = new Color(0.78f, 1.00f, 0.56f), AccentColor = Color.green,  CoinBonusPct = 0.14f, PerkLabel = L("+14% XU", "+14% COINS") },
                new FashionItemDef { Name = L("ÁO ĐẶC NHIỆM", "STEALTH OPS"),      Price = 3600, PrimaryColor = new Color(0.45f, 0.48f, 0.54f), AccentColor = Color.gray,   CoinBonusPct = 0.19f, PerkLabel = L("+19% XU", "+19% COINS") },
                new FashionItemDef { Name = L("ÁO HOÀNG GIA", "ROYAL CHAMPION"),   Price = 6800, PrimaryColor = new Color(1.00f, 0.88f, 0.52f), AccentColor = Color.yellow, CoinBonusPct = 0.25f, PerkLabel = L("+25% XU", "+25% COINS") }
            };
        }
    }
}
