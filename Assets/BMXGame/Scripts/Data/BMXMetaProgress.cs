using System;
using UnityEngine;

namespace BMXGame.Data
{
    public enum BMXControlMode
    {
        TwoThumb = 0,
        OneHandedSwipe = 1
    }

    /// <summary>
    /// Full Meta-Game Persistence for the 8-Screen Portrait Pro UI/UX:
    /// - Trophies & Trophy Road milestones
    /// - Win Streak (x1..x5) bonus & protection
    /// - 4 Timed Chest Slots on Home Meta-Hub
    /// - 3 Passive Perks (Knobby Grip, Landing Nitro, Coin Magnet)
    /// - Piggy Bank accumulated Gems, Weekly League score, Season Pass & Daily Quests
    /// - 2 Portrait Control Modes (Two-Thumb vs One-Handed Swipe)
    /// - Modular Metallic/Smoothness Slider
    /// </summary>
    public static class BMXMetaProgress
    {
        private const string TrophiesKey = "BMX_Trophies";
        private const string WinStreakKey = "BMX_WinStreak";
        private const string PiggyGemsKey = "BMX_PiggyGems";
        private const string ControlModeKey = "BMX_ControlMode";
        private const string MetallicKey = "BMX_CustomMetallic";
        private const string PerkPrefix = "BMX_PerkSlot_";
        private const string ChestSlotPrefix = "BMX_ChestSlotType_"; // -1 empty, 0 Normal, 1 Silver, 2 Gold
        private const string PassClaimedPrefix = "BMX_PassClaimed_";
        private const string QuestClaimedPrefix = "BMX_QuestClaimed_";
        private const string RacesDoneKey = "BMX_TotalRacesDone";
        private const string StuntsDoneKey = "BMX_TotalStuntsDone";
        private const string DailyDealPrefix = "BMX_DailyDealClaimed_";

        public static event Action OnMetaChanged;

        public static readonly string[] PerkNames =
        {
            "Lốp Gai (+20% Bám)",
            "Tiếp Đất (+20% Nitro)",
            "Nam Châm Hút Xu",
            "Khung Nhẹ (+15% Xoay)",
            "Khiên Khởi Đầu"
        };

        private static bool _seeded;

        private static void EnsureSeeded()
        {
            if (_seeded) return;
            _seeded = true;
            if (!PlayerPrefs.HasKey(TrophiesKey)) PlayerPrefs.SetInt(TrophiesKey, 1240);
            if (!PlayerPrefs.HasKey(WinStreakKey)) PlayerPrefs.SetInt(WinStreakKey, 2);
            if (!PlayerPrefs.HasKey(PiggyGemsKey)) PlayerPrefs.SetInt(PiggyGemsKey, 450);
            if (!PlayerPrefs.HasKey(MetallicKey)) PlayerPrefs.SetFloat(MetallicKey, 0.75f);
            if (!PlayerPrefs.HasKey(ChestSlotPrefix + "0"))
            {
                PlayerPrefs.SetInt(ChestSlotPrefix + "0", 1); // Silver ready!
                PlayerPrefs.SetInt(ChestSlotPrefix + "1", 0); // Normal
                PlayerPrefs.SetInt(ChestSlotPrefix + "2", 0); // Normal
                PlayerPrefs.SetInt(ChestSlotPrefix + "3", 2); // Gold ★
            }
            if (!PlayerPrefs.HasKey(PerkPrefix + "0"))
            {
                PlayerPrefs.SetInt(PerkPrefix + "0", 0);
                PlayerPrefs.SetInt(PerkPrefix + "1", 1);
                PlayerPrefs.SetInt(PerkPrefix + "2", 2);
            }
        }

        public static int Trophies { get { EnsureSeeded(); return PlayerPrefs.GetInt(TrophiesKey, 1240); } }
        public static int WinStreak { get { EnsureSeeded(); return Mathf.Clamp(PlayerPrefs.GetInt(WinStreakKey, 1), 1, 5); } }
        public static int PiggyGems { get { EnsureSeeded(); return Mathf.Clamp(PlayerPrefs.GetInt(PiggyGemsKey, 450), 0, 500); } }
        public static int TotalRacesDone { get { EnsureSeeded(); return PlayerPrefs.GetInt(RacesDoneKey, 2); } }
        public static int TotalStuntsDone { get { EnsureSeeded(); return PlayerPrefs.GetInt(StuntsDoneKey, 4); } }

        public static float CustomMetallic
        {
            get { EnsureSeeded(); return PlayerPrefs.GetFloat(MetallicKey, 0.75f); }
            set { EnsureSeeded(); PlayerPrefs.SetFloat(MetallicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); OnMetaChanged?.Invoke(); }
        }

        public static BMXControlMode ControlMode
        {
            get { EnsureSeeded(); return (BMXControlMode)PlayerPrefs.GetInt(ControlModeKey, 0); }
            set { EnsureSeeded(); PlayerPrefs.SetInt(ControlModeKey, (int)value); PlayerPrefs.Save(); OnMetaChanged?.Invoke(); }
        }

        public static float GetWinStreakCoinBonusMultiplier()
        {
            // x1: 0%, x2: +10%, x3: +20%, x4: +30%, x5: +45%
            int s = WinStreak;
            if (s >= 5) return 1.45f;
            if (s == 4) return 1.30f;
            if (s == 3) return 1.20f;
            if (s == 2) return 1.10f;
            return 1.0f;
        }

        public static int GetPerkInSlot(int slot)
        {
            EnsureSeeded();
            return Mathf.Clamp(PlayerPrefs.GetInt(PerkPrefix + slot, slot), 0, PerkNames.Length - 1);
        }

        public static void CyclePerkInSlot(int slot)
        {
            int cur = GetPerkInSlot(slot);
            PlayerPrefs.SetInt(PerkPrefix + slot, (cur + 1) % PerkNames.Length);
            PlayerPrefs.Save();
            OnMetaChanged?.Invoke();
        }

        public static int GetChestInSlot(int slot)
        {
            EnsureSeeded();
            return PlayerPrefs.GetInt(ChestSlotPrefix + slot, -1);
        }

        public static ChestRewardResult OpenTimedChestSlot(int slot)
        {
            int t = GetChestInSlot(slot);
            ChestType type = t == 2 ? ChestType.Gold : (t == 1 ? ChestType.Silver : ChestType.Normal);
            ChestRewardResult res = BMXEconomySystem.OpenChest(type, freeOpening: true);
            PlayerPrefs.SetInt(ChestSlotPrefix + slot, -1);
            PlayerPrefs.Save();
            OnMetaChanged?.Invoke();
            return res;
        }

        public static void AwardRaceChestToEmptySlot(int rank)
        {
            EnsureSeeded();
            int chestVal = rank == 1 ? 1 : 0;
            for (int i = 0; i < 4; i++)
            {
                if (GetChestInSlot(i) < 0)
                {
                    PlayerPrefs.SetInt(ChestSlotPrefix + i, chestVal);
                    PlayerPrefs.Save();
                    return;
                }
            }
        }

        public static void RecordRaceMeta(int rank, int stuntsLanded)
        {
            EnsureSeeded();
            int trophyGain = rank == 1 ? 45 : (rank == 2 ? 25 : (rank == 3 ? 10 : 0));
            PlayerPrefs.SetInt(TrophiesKey, Trophies + trophyGain);
            PlayerPrefs.SetInt(PiggyGemsKey, Mathf.Min(500, PiggyGems + 25));
            PlayerPrefs.SetInt(RacesDoneKey, TotalRacesDone + 1);
            PlayerPrefs.SetInt(StuntsDoneKey, TotalStuntsDone + stuntsLanded);

            if (rank == 1)
            {
                PlayerPrefs.SetInt(WinStreakKey, Mathf.Min(5, WinStreak + 1));
            }
            else if (rank >= 3)
            {
                PlayerPrefs.SetInt(WinStreakKey, 1);
            }

            AwardRaceChestToEmptySlot(rank);
            PlayerPrefs.Save();
            OnMetaChanged?.Invoke();
        }

        public static bool BreakPiggyBank(out string msg)
        {
            int g = PiggyGems;
            if (g < 50)
            {
                msg = "Heo Đất cần ít nhất 50 Gem để đập!";
                return false;
            }
            BMXEconomySystem.AddResources(0, g, 0, 2);
            PlayerPrefs.SetInt(PiggyGemsKey, 0);
            PlayerPrefs.Save();
            msg = $"ĐẬP HEO ĐẤT THÀNH CÔNG! +{g} GEM & +2 ★ HIẾM!";
            OnMetaChanged?.Invoke();
            return true;
        }

        public static bool IsPassMilestoneClaimed(int idx)
        {
            return PlayerPrefs.GetInt(PassClaimedPrefix + idx, 0) == 1;
        }

        public static bool ClaimPassMilestone(int idx, int requiredTrophies, int coins, int gems, int parts, int rare, out string msg)
        {
            if (IsPassMilestoneClaimed(idx)) { msg = "Mốc thưởng này đã nhận!"; return false; }
            if (Trophies < requiredTrophies) { msg = $"Cần đạt {requiredTrophies} Cúp để mở khóa!"; return false; }
            PlayerPrefs.SetInt(PassClaimedPrefix + idx, 1);
            PlayerPrefs.Save();
            BMXEconomySystem.AddResources(coins, gems, parts, rare);
            msg = $"NHẬN THƯỞNG PASS: +${coins} | +{gems} Gem | +{parts} Mảnh" + (rare > 0 ? $" | +{rare}★" : "");
            OnMetaChanged?.Invoke();
            return true;
        }

        public static bool IsQuestClaimed(int idx) => PlayerPrefs.GetInt(QuestClaimedPrefix + idx, 0) == 1;

        public static bool ClaimDailyQuest(int idx, int coins, int gems, int parts, out string msg)
        {
            if (IsQuestClaimed(idx)) { msg = "Đã nhận nhiệm vụ này!"; return false; }
            PlayerPrefs.SetInt(QuestClaimedPrefix + idx, 1);
            PlayerPrefs.Save();
            BMXEconomySystem.AddResources(coins, gems, parts, 0);
            msg = $"HOÀN THÀNH NHIỆM VỤ: +${coins} | +{gems} Gem | +{parts} Mảnh!";
            OnMetaChanged?.Invoke();
            return true;
        }

        public static bool HasUnclaimedPassOrQuest()
        {
            if (!IsQuestClaimed(0) || !IsQuestClaimed(1)) return true;
            if (!IsPassMilestoneClaimed(0) && Trophies >= 500) return true;
            if (!IsPassMilestoneClaimed(1) && Trophies >= 1000) return true;
            if (!IsPassMilestoneClaimed(2) && Trophies >= 1500) return true;
            return false;
        }

        public static bool IsDailyDealClaimed(int idx) => PlayerPrefs.GetInt(DailyDealPrefix + idx, 0) == 1;
        public static void SetDailyDealClaimed(int idx)
        {
            PlayerPrefs.SetInt(DailyDealPrefix + idx, 1);
            PlayerPrefs.Save();
            OnMetaChanged?.Invoke();
        }
    }
}
