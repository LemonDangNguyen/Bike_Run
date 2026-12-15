using UnityEngine;

namespace BikeRun
{
    public enum TutorialHighlightTarget
    {
        None = 0,
        LobbyRaceButton = 1,
        LobbyTuningDock = 2,
        GarageFirstPartUpgrade = 3,
        GarageChipsSubTab = 4,
        GarageArsenalSubTab = 5,
        HudNitroButton = 6,
        HudWeaponButton = 7,
        ThumbZoneCenter = 8,
        SplitScreenLeftHalf = 9,
        SplitScreenRightHalf = 10
    }

    public enum TutorialFingerGesture
    {
        None = 0,
        TapButton = 1,
        PressAndHold = 2,
        HoldAndSlideSteer = 3,
        FlickSwipeAirWhip = 4,
        HoldLeftHalfZone = 5,
        TapRightHalfZone = 6,
        HoldRightHalfZone = 7
    }

    public struct HandbookSlideData
    {
        public string HeaderTitle;
        public string SubHeader;
        public string Bullet1Title;
        public string Bullet1Body;
        public string Bullet2Title;
        public string Bullet2Body;
        public string Bullet3Title;
        public string Bullet3Body;
        public string Bullet4Title;
        public string Bullet4Body;
    }

    /// <summary>
    /// Bilingual (Tiếng Việt / English) Animated Pointing-Finger Onboarding Director & 4-Page Game Handbook.
    /// Live-evaluates ActiveTitle / ActiveBody / ActiveFingerLabel in the current language!
    /// </summary>
    public static class BikeRunTutorialDirector
    {
        private const string KeySkippedAll       = "BR4_Tut_Skipped_v4";
        private const string KeyLobbyWelcome     = "BR4_Tut_Lobby_v4";
        private const string KeyRocketStart      = "BR4_Tut_Rocket_v4";
        private const string KeyOneThumbSteer    = "BR4_Tut_Steer_v4";
        private const string KeyRightGasStep     = "BR4_Tut_RightGas_v4";
        private const string KeyLeftDriftStep    = "BR4_Tut_LeftDrift_v4";
        private const string KeyAeroWhip         = "BR4_Tut_Whip_v4";
        private const string KeyManualNitro      = "BR4_Tut_Nitro_v4";
        private const string KeyAtkSpinStep      = "BR4_Tut_AtkSpin_v4";
        private const string KeyTacticalWeapon   = "BR4_Tut_Weapon_v4";
        private const string KeyFirstRaceDone    = "BR4_Tut_Race1Done_v4";
        private const string KeyGarageOpenDock   = "BR4_Tut_GarageDock_v4";
        private const string KeyGaragePartTap    = "BR4_Tut_GaragePart_v4";
        private const string KeyGarageChipsTap   = "BR4_Tut_GarageChips_v4";
        private const string KeyGarageArsenalTap = "BR4_Tut_GarageArs_v4";
        private const string KeyStarterGiftGiven = "BR4_Tut_StarterGift_v4";

        public const int TotalHandbookPages = 4;

        public static bool HasActivePrompt { get; private set; }
        public static string ActiveTitle => BikeRunLocalization.Tr(_titleVi, _titleEn);
        public static string ActiveBody => BikeRunLocalization.Tr(_bodyVi, _bodyEn);
        public static string ActiveFingerLabel => BikeRunLocalization.Tr(_fingerVi, _fingerEn);
        public static TutorialHighlightTarget ActiveTarget { get; private set; } = TutorialHighlightTarget.None;
        public static TutorialFingerGesture ActiveGesture { get; private set; } = TutorialFingerGesture.None;
        public static bool ActiveBlocksLobbySkip { get; private set; }

        private static string _titleVi = "", _titleEn = "";
        private static string _bodyVi = "", _bodyEn = "";
        private static string _fingerVi = "", _fingerEn = "";
        private static string _activeKey = "";
        private static float _promptTimer;
        private static float _slowMoTimer;
        private static float _steerLearnAccum;
        private static float _stepGapCooldown;
        private static bool _atkStepStartedWithWeapon;

        public static bool IsTutorialSkipped => PlayerPrefs.GetInt(KeySkippedAll, 0) == 1;
        public static bool IsTutorialSlowMoActive => _slowMoTimer > 0f;

        private static bool IsDone(string key) => IsTutorialSkipped || PlayerPrefs.GetInt(key, 0) == 1;

        private static void MarkDone(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            if (_activeKey == key)
                ClearActivePrompt();
        }

        public static void SkipAllTutorials()
        {
            PlayerPrefs.SetInt(KeySkippedAll, 1);
            PlayerPrefs.Save();
            ClearActivePrompt();
        }

        public static void ResetInteractiveTutorials()
        {
            PlayerPrefs.SetInt(KeySkippedAll, 0);
            PlayerPrefs.SetInt(KeyLobbyWelcome, 0);
            PlayerPrefs.SetInt(KeyRocketStart, 0);
            PlayerPrefs.SetInt(KeyOneThumbSteer, 0);
            PlayerPrefs.SetInt(KeyRightGasStep, 0);
            PlayerPrefs.SetInt(KeyLeftDriftStep, 0);
            PlayerPrefs.SetInt(KeyAeroWhip, 0);
            PlayerPrefs.SetInt(KeyManualNitro, 0);
            PlayerPrefs.SetInt(KeyAtkSpinStep, 0);
            PlayerPrefs.SetInt(KeyTacticalWeapon, 0);
            PlayerPrefs.SetInt(KeyFirstRaceDone, 0);
            PlayerPrefs.SetInt(KeyGarageOpenDock, 0);
            PlayerPrefs.SetInt(KeyGaragePartTap, 0);
            PlayerPrefs.SetInt(KeyGarageChipsTap, 0);
            PlayerPrefs.SetInt(KeyGarageArsenalTap, 0);
            PlayerPrefs.Save();
            _steerLearnAccum = 0f;
            _stepGapCooldown = 0f;
            ClearActivePrompt();
        }

        public static void ClearActivePrompt()
        {
            HasActivePrompt = false;
            _titleVi = _titleEn = "";
            _bodyVi = _bodyEn = "";
            _fingerVi = _fingerEn = "";
            ActiveTarget = TutorialHighlightTarget.None;
            ActiveGesture = TutorialFingerGesture.None;
            ActiveBlocksLobbySkip = false;
            _activeKey = "";
            _promptTimer = 0f;
            _slowMoTimer = 0f;
        }

        private static void TriggerFingerTutorial(
            string key,
            string titleVi, string titleEn,
            string bodyVi, string bodyEn,
            string fingerVi, string fingerEn,
            TutorialHighlightTarget target,
            TutorialFingerGesture gesture,
            float durationSec,
            float slowMoSec = 0f,
            bool showSkipBtn = false)
        {
            _activeKey = key;
            HasActivePrompt = true;
            _titleVi = titleVi; _titleEn = titleEn;
            _bodyVi = bodyVi;   _bodyEn = bodyEn;
            _fingerVi = fingerVi; _fingerEn = fingerEn;
            ActiveTarget = target;
            ActiveGesture = gesture;
            ActiveBlocksLobbySkip = showSkipBtn;
            _promptTimer = durationSec;
            _slowMoTimer = slowMoSec;
        }

        public static void NotifyLobbyShown(HomeHubTab currentTab, int garageSubTab = 0)
        {
            if (IsTutorialSkipped)
            {
                ClearActivePrompt();
                return;
            }

            if (currentTab == HomeHubTab.Garage)
            {
                if (!IsDone(KeyGarageOpenDock))
                    MarkDone(KeyGarageOpenDock);

                if (!IsDone(KeyGaragePartTap) && garageSubTab == 0)
                {
                    TriggerFingerTutorial(
                        KeyGaragePartTap,
                        "XƯỞNG ĐỘ XE • BƯỚC 1/3: NÂNG PHỤ TÙNG",
                        "TUNING GARAGE • STEP 1/3: UPGRADE PARTS",
                        "Chạm theo ngón tay để nâng cấp [KHUNG XE] giúp tăng Tốc Độ & Lực Chiến (LC) cho xe!",
                        "Tap the highlighted button to upgrade [AERO FRAME] for higher Top Speed & Power Rating (PR)!",
                        "NÂNG CẤP!", "UPGRADE!",
                        TutorialHighlightTarget.GarageFirstPartUpgrade,
                        TutorialFingerGesture.TapButton,
                        18.0f,
                        showSkipBtn: true);
                    return;
                }

                if (!IsDone(KeyGarageChipsTap))
                {
                    if (garageSubTab == 1)
                    {
                        MarkDone(KeyGarageChipsTap);
                    }
                    else
                    {
                        TriggerFingerTutorial(
                            KeyGarageChipsTap,
                            "XƯỞNG ĐỘ XE • BƯỚC 2/3: 12 CHIP CHIẾN THUẬT",
                            "TUNING GARAGE • STEP 2/3: 12 TACTICAL CHIPS",
                            "Chạm vào thẻ [12 CHIP] để mở khóa & gắn tối đa 3 Chip siêu năng lực cho xe!",
                            "Tap the [12 CHIPS] tab to unlock & equip up to 3 active tactical mod chips!",
                            "MỞ 12 CHIP!", "12 CHIPS!",
                            TutorialHighlightTarget.GarageChipsSubTab,
                            TutorialFingerGesture.TapButton,
                            16.0f,
                            showSkipBtn: true);
                        return;
                    }
                }

                if (!IsDone(KeyGarageArsenalTap))
                {
                    if (garageSubTab == 2)
                    {
                        MarkDone(KeyGarageArsenalTap);
                    }
                    else
                    {
                        TriggerFingerTutorial(
                            KeyGarageArsenalTap,
                            "XƯỞNG ĐỘ XE • BƯỚC 3/3: PHÒNG LAB VŨ KHÍ",
                            "TUNING GARAGE • STEP 3/3: WEAPON ARSENAL",
                            "Chạm tiếp vào thẻ [6 VŨ KHÍ] để cường hóa Búa Chiến, Bom Băng, Vòm Sét EMP & Khiên!",
                            "Tap the [6 WEAPONS] tab to upgrade your Crash Hammer, Cryo Bomb, EMP Dome & Shield!",
                            "XEM 6 VŨ KHÍ!", "6 WEAPONS!",
                            TutorialHighlightTarget.GarageArsenalSubTab,
                            TutorialFingerGesture.TapButton,
                            16.0f,
                            showSkipBtn: true);
                        return;
                    }
                }

                ClearActivePrompt();
                return;
            }

            if (currentTab != HomeHubTab.Race)
            {
                ClearActivePrompt();
                return;
            }

            if (PlayerPrefs.GetInt(KeyFirstRaceDone, 0) == 1 && !IsDone(KeyGarageOpenDock))
            {
                string giftVi = "";
                string giftEn = "";
                if (PlayerPrefs.GetInt(KeyStarterGiftGiven, 0) == 0)
                {
                    PlayerPrefs.SetInt(KeyStarterGiftGiven, 1);
                    BikeRunProgression.Coins += 50;
                    BikeRunProgression.Blueprints += 1;
                    PlayerPrefs.Save();
                    giftVi = " (+50 XU & +1 BV TÂN THỦ!)";
                    giftEn = " (+50 COINS & +1 BP GIFT!)";
                }

                TriggerFingerTutorial(
                    KeyGarageOpenDock,
                    "VÀO XƯỞNG ĐỘ NÂNG CẤP XE!" + giftVi,
                    "UPGRADE YOUR RIDE IN TUNING!" + giftEn,
                    "Chạm theo ngón tay vào nút [ĐỘ XE] bên trái để nâng 6 Phụ Tùng, lắp 12 Chip & nâng 6 Vũ Khí!",
                    "Tap the [TUNING] button on the left to upgrade 6 Parts, equip 12 Chips & power up 6 Weapons!",
                    "MỞ ĐỘ XE!", "OPEN TUNING!",
                    TutorialHighlightTarget.LobbyTuningDock,
                    TutorialFingerGesture.TapButton,
                    20.0f,
                    showSkipBtn: true);
                return;
            }

            if (!IsDone(KeyLobbyWelcome))
            {
                TriggerFingerTutorial(
                    KeyLobbyWelcome,
                    "CHÀO MỪNG TAY ĐUA MỚI!",
                    "WELCOME NEW RACER!",
                    "Chạm theo ngón tay vào nút [ĐUA NGAY!] phía dưới để bắt đầu chặng đua hướng dẫn đầu tiên!",
                    "Tap the [RACE!] button below to start your first interactive tutorial sprint!",
                    "BẤM ĐỂ ĐUA!", "TAP TO RACE!",
                    TutorialHighlightTarget.LobbyRaceButton,
                    TutorialFingerGesture.TapButton,
                    999.0f,
                    showSkipBtn: true);
            }
        }

        public static void NotifyGaragePartUpgraded()
        {
            if (!IsDone(KeyGaragePartTap))
            {
                MarkDone(KeyGaragePartTap);
                NotifyLobbyShown(HomeHubTab.Garage, 0);
            }
        }

        public static void NotifyCountdownStarted()
        {
            // CRITICAL: Always clear any lingering Lobby/Garage prompt (e.g. "VÀO XƯỞNG ĐỘ") as soon as a race countdown starts!
            ClearActivePrompt();
            _stepGapCooldown = 0f;
            _steerLearnAccum = 0f;
            if (IsTutorialSkipped) return;
            if (!IsDone(KeyLobbyWelcome))
                MarkDone(KeyLobbyWelcome);

            if (!IsDone(KeyRocketStart))
            {
                MarkDone(KeyRocketStart);
                TriggerFingerTutorial(
                    KeyRocketStart,
                    "ĐỀ-PA ROCKET START!",
                    "ROCKET-START LAUNCH!",
                    "ẤN & GIỮ MÀN HÌNH đưa kim đồng hồ tua máy vào VÙNG XANH LÁ đúng lúc xuất phát để vọt +45% Nitro!",
                    "PRESS & HOLD screen to keep the RPM needle in the GREEN ZONE at GO! for +45% instant Nitro!",
                    "ẤN & GIỮ VÙNG XANH!", "HOLD FOR GREEN ZONE!",
                    TutorialHighlightTarget.ThumbZoneCenter,
                    TutorialFingerGesture.PressAndHold,
                    2.45f);
            }
        }

        public static void NotifyRaceCompleted()
        {
            ClearActivePrompt();
            if (PlayerPrefs.GetInt(KeyFirstRaceDone, 0) == 0)
            {
                PlayerPrefs.SetInt(KeyFirstRaceDone, 1);
                PlayerPrefs.Save();
            }
        }

        public static void TickDuringRace(BikeRunGameManager gm, BikeRunBikeController bike, float unscaledDt)
        {
            if (HasActivePrompt)
            {
                _promptTimer -= unscaledDt;
                if (_promptTimer <= 0f)
                    ClearActivePrompt();
            }

            if (_slowMoTimer > 0f)
                _slowMoTimer = Mathf.Max(0f, _slowMoTimer - unscaledDt);
            if (_stepGapCooldown > 0f)
                _stepGapCooldown = Mathf.Max(0f, _stepGapCooldown - unscaledDt);

            if (IsTutorialSkipped || gm == null || bike == null || gm.State != BikeRunState.Racing)
                return;

            bool autoMode = BikeRunSettings.AutoDriveEnabled;

            // =========================================================================
            // ASPHALT 9 TOUCHDRIVE FIRST-TIME ONBOARDING (3 Interactive Slow-Mo Lessons!)
            // Lesson 1/3: Hold LEFT HALF of screen to Brake / Drift & charge Nitro!
            // Lesson 2/3: Tap RIGHT HALF of screen to fire Nitro / 2x Shockwave!
            // Lesson 3/3: Tap flat [ATK] button to 360° Spin Knockdown & fire Weapons!
            // =========================================================================
            if (autoMode)
            {
                // LESSON 1/4: HOLD RIGHT HALF TO ACCELERATE & AUTO-STEER (Release = Stop!)
                if (!IsDone(KeyRightGasStep) && gm.RaceTimer >= 0.20f)
                {
                    if (_activeKey != KeyRightGasStep && !HasActivePrompt)
                    {
                        _steerLearnAccum = 0f;
                        TriggerFingerTutorial(
                            KeyRightGasStep,
                            "BƯỚC 1/4 • GIỮ BÊN PHẢI ĐỂ GA & TỰ LÁI!",
                            "STEP 1/4 • HOLD RIGHT HALF FOR GAS & AUTO-STEER!",
                            "ẤN & GIỮ NỬA MÀN PHẢI để xe tăng tốc, tự ôm cua & né cột! (Thả ngón tay ra xe sẽ phanh dừng lại)",
                            "PRESS & HOLD the RIGHT HALF to accelerate, auto-carve & dodge! (Releasing stops the bike)",
                            "ẤN GIỮ BÊN PHẢI = GA!", "HOLD RIGHT HALF = GAS!",
                            TutorialHighlightTarget.SplitScreenRightHalf,
                            TutorialFingerGesture.HoldRightHalfZone,
                            10.0f);
                    }

                    if (_activeKey == KeyRightGasStep)
                    {
                        if (bike.IsActivelyDriving && !bike.IsDrifting && bike.currentSpeed > 6.5f)
                        {
                            _steerLearnAccum += unscaledDt;
                            if (_steerLearnAccum >= 0.65f)
                            {
                                MarkDone(KeyRightGasStep);
                                _steerLearnAccum = 0f;
                                _stepGapCooldown = 0.85f;
                            }
                        }
                    }
                    return;
                }

                // LESSON 2/4: HOLD LEFT HALF TO DRIFT (+Nitro!)
                if (!IsDone(KeyLeftDriftStep) && bike.currentSpeed > 8.0f)
                {
                    if (_activeKey != KeyLeftDriftStep && !HasActivePrompt && _stepGapCooldown <= 0f)
                    {
                        _steerLearnAccum = 0f;
                        TriggerFingerTutorial(
                            KeyLeftDriftStep,
                            "BƯỚC 2/4 • GIỮ BÊN TRÁI ĐỂ DRIFT SẠC NITRO",
                            "STEP 2/4 • HOLD LEFT HALF TO DRIFT (+NITRO)",
                            "ẤN GIỮ NỬA MÀN TRÁI để văng đuôi Drift ôm cua & sạc đầy thanh Nitro!",
                            "PRESS & HOLD the LEFT HALF of the screen to Drift and rapidly charge Nitro!",
                            "ẤN GIỮ NỬA TRÁI = DRIFT!", "HOLD LEFT HALF = DRIFT!",
                            TutorialHighlightTarget.SplitScreenLeftHalf,
                            TutorialFingerGesture.HoldLeftHalfZone,
                            7.5f,
                            slowMoSec: 5.5f);
                    }

                    if (_activeKey == KeyLeftDriftStep)
                    {
                        if (bike.IsLeftTouchActive || bike.IsDrifting)
                        {
                            _steerLearnAccum += unscaledDt;
                            if (_steerLearnAccum >= 0.16f)
                            {
                                _slowMoTimer = 0f;
                                MarkDone(KeyLeftDriftStep);
                                MarkDone(KeyOneThumbSteer);
                                bike.AddNitro(65f);
                                if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayCheckpoint();
                                if (gm.ui != null)
                                    gm.ui.ShowCallout(BikeRunLocalization.Tr("CHUẨN! ĐÃ SẠC NITRO!", "NICE DRIFT! NITRO CHARGED!"), new Color(0.18f, 0.96f, 0.58f));
                                _stepGapCooldown = 0.85f;
                            }
                        }
                        else if (_promptTimer <= 0.15f)
                        {
                            _slowMoTimer = 0f;
                            MarkDone(KeyLeftDriftStep);
                            MarkDone(KeyOneThumbSteer);
                            bike.AddNitro(60f);
                            _stepGapCooldown = 0.75f;
                        }
                    }
                    return;
                }

                // LESSON 3/4: TAP [NITRO] BOX OR DOUBLE-TAP RIGHT HALF FOR NITRO / SHOCKWAVE!
                if (!IsDone(KeyManualNitro) && _stepGapCooldown <= 0f && bike.currentSpeed > 6.0f)
                {
                    if (!bike.CanManualNitro && !bike.IsNitroOverdrive)
                        bike.AddNitro(45f);

                    if (_activeKey != KeyManualNitro && !HasActivePrompt && bike.isGrounded)
                    {
                        TriggerFingerTutorial(
                            KeyManualNitro,
                            "BƯỚC 3/4 • BẤM Ô [NITRO] HOẶC NHẤP ĐÚP PHẢI!",
                            "STEP 3/4 • TAP [NITRO] OR DOUBLE-TAP RIGHT!",
                            "Chạm ô [NITRO] góc dưới phải (hoặc NHẤP ĐÚP BÊN PHẢI) để bứt tốc phản lực & Shockwave tím!",
                            "Tap the [NITRO] panel at bottom-right (or DOUBLE-TAP RIGHT) for Nitro & Purple Shockwave!",
                            "BẤM [NITRO]!", "TAP [NITRO]!",
                            TutorialHighlightTarget.HudNitroButton,
                            TutorialFingerGesture.TapButton,
                            7.5f,
                            slowMoSec: 5.5f);
                    }

                    if (_activeKey == KeyManualNitro && bike.IsNitroOverdrive)
                    {
                        _slowMoTimer = 0f;
                        MarkDone(KeyManualNitro);
                        _stepGapCooldown = 1.35f;
                    }
                    else if (_activeKey == KeyManualNitro && _promptTimer <= 0.15f)
                    {
                        _slowMoTimer = 0f;
                        MarkDone(KeyManualNitro);
                        _stepGapCooldown = 1.0f;
                    }
                    return;
                }

                // LESSON 4/4: TAP FLAT [ATK] BUTTON FOR 360° SPIN KNOCKDOWN & WEAPON THROW!
                if (!IsDone(KeyAtkSpinStep) && _stepGapCooldown <= 0f && bike.currentSpeed > 6.0f)
                {
                    if (_activeKey != KeyAtkSpinStep && !HasActivePrompt)
                    {
                        _atkStepStartedWithWeapon = bike.HasHeldTacticalItem;
                        TriggerFingerTutorial(
                            KeyAtkSpinStep,
                            "BƯỚC 4/4 • BẤM [ATK] HÚC 360° & NÉM VŨ KHÍ!",
                            "STEP 4/4 • TAP [ATK] FOR 360° & WEAPONS!",
                            "Chạm nút [ATK] góc phải (hoặc nhấp đúp bên Trái) để XOAY 360° húc văng đối thủ & khai hỏa Vũ khí!",
                            "Tap the [ATK] button (or double-tap Left) to execute a 360° SPIN Knockdown & fire Tactical Weapons!",
                            "BẤM [ATK]!", "TAP [ATK]!",
                            TutorialHighlightTarget.HudWeaponButton,
                            TutorialFingerGesture.TapButton,
                            7.5f,
                            slowMoSec: 5.5f);
                    }

                    if (_activeKey == KeyAtkSpinStep)
                    {
                        bool firedWpn = _atkStepStartedWithWeapon && !bike.HasHeldTacticalItem;
                        if (bike.IsSpinning360 || bike.MeleeCooldownRemaining > 0.35f || firedWpn)
                        {
                            _slowMoTimer = 0f;
                            MarkDone(KeyAtkSpinStep);
                            if (firedWpn) MarkDone(KeyTacticalWeapon);
                            _stepGapCooldown = 1.2f;
                        }
                        else if (_promptTimer <= 0.15f)
                        {
                            _slowMoTimer = 0f;
                            MarkDone(KeyAtkSpinStep);
                        }
                    }
                    return;
                }
            }
            else if (!IsDone(KeyOneThumbSteer) && gm.RaceTimer >= 0.25f)
            {
                if (_activeKey != KeyOneThumbSteer && !HasActivePrompt)
                {
                    TriggerFingerTutorial(
                        KeyOneThumbSteer,
                        "ĐIỀU KHIỂN 1 NGÓN TAY",
                        "ONE-THUMB ARCADE STEERING",
                        "GIỮ NGÓN TAY để đạp ga tăng tốc • TRƯỢT QUA LẠI TRÁI / PHẢI để ôm cua, núp gió & ép vai húc đối thủ!",
                        "HOLD DOWN to accelerate • SLIDE LEFT / RIGHT to carve turns, slipstream draft & shoulder-slam rivals!",
                        "<<  GIỮ GA & TRƯỢT LÁI  >>", "<<  HOLD & SLIDE TO STEER  >>",
                        TutorialHighlightTarget.ThumbZoneCenter,
                        TutorialFingerGesture.HoldAndSlideSteer,
                        7.0f);
                }

                if (bike.IsHoldingInput && Mathf.Abs(bike.SteerInput) > 0.16f)
                {
                    _steerLearnAccum += unscaledDt;
                    if (_steerLearnAccum >= 0.45f)
                        MarkDone(KeyOneThumbSteer);
                }
                else if (gm.RaceTimer > 7.2f)
                {
                    MarkDone(KeyOneThumbSteer);
                }
                return;
            }

            // CONTEXTUAL BONUS LESSON A: First Mid-Air Ramp Jump -> Swipe Aero Whip!
            if (!IsDone(KeyAeroWhip) && _stepGapCooldown <= 0f)
            {
                if (!bike.isGrounded && bike.HeightAboveRoad > 0.42f && _activeKey != KeyAeroWhip)
                {
                    TriggerFingerTutorial(
                        KeyAeroWhip,
                        "BAY QUA DỐC • VUỐT NGANG AERO WHIP!",
                        "MID-AIR AERO WHIP!",
                        "QUẸT NGANG NGÓN TAY ngay lúc đang bay trên không để quẫy đuôi xe AERO WHIP sạc đầy bình Nitro!",
                        "SWIPE LEFT / RIGHT while airborne off a ramp to perform an AERO WHIP for bonus Nitro!",
                        "VUỐT NGANG TRÊN KHÔNG! >>", "SWIPE IN MID-AIR! >>",
                        TutorialHighlightTarget.ThumbZoneCenter,
                        TutorialFingerGesture.FlickSwipeAirWhip,
                        3.2f,
                        slowMoSec: 1.80f);
                }

                if (_activeKey == KeyAeroWhip && (Mathf.Abs(bike.SteerInput) > 0.24f || bike.aeroWhipCount > 0 || bike.isGrounded))
                {
                    _slowMoTimer = 0f;
                    if (bike.aeroWhipCount > 0 || bike.isGrounded)
                        MarkDone(KeyAeroWhip);
                }
            }

            // CONTEXTUAL BONUS LESSON B: First Tactical Weapon Picked Up -> Tap [ATK] to Fire!
            if (!IsDone(KeyTacticalWeapon) && bike.HasHeldTacticalItem && _stepGapCooldown <= 0f)
            {
                if (_activeKey != KeyTacticalWeapon)
                {
                    TriggerFingerTutorial(
                        KeyTacticalWeapon,
                        "ĐÃ NHẶT VŨ KHÍ • BẤM [ATK] KHAI HỎA!",
                        "WEAPON ARMED • TAP [ATK] TO FIRE!",
                        "Chạm theo ngón tay vào nút [ATK] để NÉM BÚA CHIẾN hạ ngã, NÉM BOM BĂNG đóng chậm hoặc nổ sét EMP!",
                        "Tap the [ATK] button to THROW CRASH HAMMERS, launch CRYO SLOW BOMBS, or blast EMP shockwaves!",
                        "BẤM [ATK]!", "FIRE [ATK]!",
                        TutorialHighlightTarget.HudWeaponButton,
                        TutorialFingerGesture.TapButton,
                        5.5f,
                        slowMoSec: 2.40f);
                }
            }
            else if (_activeKey == KeyTacticalWeapon && !bike.HasHeldTacticalItem)
            {
                _slowMoTimer = 0f;
                MarkDone(KeyTacticalWeapon);
            }

            // Manual-mode Nitro prompt fallback
            if (!autoMode && !IsDone(KeyManualNitro) && bike.CanManualNitro && bike.isGrounded && !HasActivePrompt)
            {
                TriggerFingerTutorial(
                    KeyManualNitro,
                    "BÙNG NỔ NITRO!",
                    "NITRO OVERDRIVE!",
                    "Bấm [NITRO!] để tăng tốc phản lực!",
                    "Tap [NITRO!] for jet overdrive!",
                    "BẤM NITRO!", "FIRE NITRO!",
                    TutorialHighlightTarget.HudNitroButton,
                    TutorialFingerGesture.TapButton,
                    5.2f);
            }
            else if (!autoMode && _activeKey == KeyManualNitro && bike.IsNitroOverdrive)
            {
                MarkDone(KeyManualNitro);
            }
        }

        public static void TickLobbyTimer(float unscaledDt)
        {
            if (!HasActivePrompt) return;
            _promptTimer -= unscaledDt;
            if (_promptTimer <= 0f)
                ClearActivePrompt();
        }

        public static HandbookSlideData GetHandbookSlide(int page0To3)
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            switch (Mathf.Clamp(page0To3, 0, TotalHandbookPages - 1))
            {
                case 0:
                    return vi
                        ? new HandbookSlideData
                        {
                            HeaderTitle = "1/4 • TOUCHDRIVE A9 (CHẠM GIỮ ĐỂ TỰ LÁI)",
                            SubHeader   = "Xe chỉ chạy & tự lái khi bạn chạm giữ màn hình — thả tay ra xe tự dừng:",
                            Bullet1Title = "1. ẤN GIỮ NỬA MÀN PHẢI: ĐẠP GA & TỰ LÁI",
                            Bullet1Body  = "Giữ ngón tay bên NỬA PHẢI để xe tăng tốc 100%, tự bám cua, tự né cột & ăn Item (thả tay xe dừng về 0 km/h).",
                            Bullet2Title = "2. ẤN GIỮ NỬA MÀN TRÁI: PHANH DRIFT SẠC NITRO",
                            Bullet2Body  = "Giữ bên NỬA TRÁI để văng đuôi Drift sạc nhanh thanh Nitro (chạm nhẹ Trái giúp ngắt & giữ lại Nitro dư!).",
                            Bullet3Title = "3. NÚT [ATK] HOẶC NHẤP ĐÚP TRÁI: XOAY 360° & VŨ KHÍ",
                            Bullet3Body  = "Bấm nút [ATK] góc phải (hoặc nhấp đúp Trái) để Xoay 360° húc văng địch xung quanh, gạt đạn & ném Vũ khí!",
                            Bullet4Title = "4. Ô [NITRO] HOẶC NHẤP ĐÚP PHẢI: NITRO & SHOCKWAVE",
                            Bullet4Body  = "Bấm ô [NITRO] góc dưới phải (hoặc nhấp đúp Phải) để bắn Nitro; đầy bình nổ SHOCKWAVE TÍM bật Khiên!"
                        }
                        : new HandbookSlideData
                        {
                            HeaderTitle = "1/4 • ASPHALT 9 TOUCHDRIVE (LEFT & RIGHT ONLY)",
                            SubHeader   = "Effortless 2-thumb Asphalt 9 TouchDrive by default (Manual 1-Thumb toggle available in Settings):",
                            Bullet1Title = "1. AUTO-CRUISE, CORNERING & OBSTACLE DODGE",
                            Bullet1Body  = "Your bike auto-accelerates, carves curves, dodges barriers & grabs pickups (swipe sideways anytime to nudge line).",
                            Bullet2Title = "2. LEFT HALF OF SCREEN: HOLD DRIFT & NITRO CUT",
                            Bullet2Body  = "Hold anywhere on the LEFT HALF to drift with sparks & rapidly charge Nitro (a quick Left tap cancels & saves unused Nitro!).",
                            Bullet3Title = "3. DOUBLE-TAP LEFT (2X): 360° SPIN KNOCKDOWN!",
                            Bullet3Body  = "Double-tap the LEFT HALF to execute a 360° Spin that wrecks nearby rivals, parries throws & fires held weapons!",
                            Bullet4Title = "4. RIGHT HALF OF SCREEN: NITRO & 2X SHOCKWAVE",
                            Bullet4Body  = "Tap the RIGHT HALF for Nitro; fill the top bar or DOUBLE-TAP RIGHT (2X) to unleash VIOLET SHOCKWAVE with shield!"
                        };
                case 1:
                    return vi
                        ? new HandbookSlideData
                        {
                            HeaderTitle = "2/4 • NHẶT VŨ KHÍ NÉM ĐỐI THỦ & PHẢN ĐÒN",
                            SubHeader   = "Tấn công 2 chiều nảy lửa: Bạn ném đối thủ & đối thủ cũng ném trả bạn!",
                            Bullet1Title = "4 VŨ KHÍ CHỦ ĐỘNG (BÚA • BOM BĂNG • SÉT EMP • 24K)",
                            Bullet1Body  = "• BÚA CHIẾN: Ném xoay 3D hạ ngã đối thủ!\n• BOM BĂNG: Ném nổ vùng băng đóng chậm cả cụm địch!\n• SÉT EMP & HÓA 24K: Vòm sét đánh văng & hóa vàng bất tử!",
                            Bullet2Title = "ĐỐI THỦ TẤN CÔNG LẠI & CÁCH LÁCH NÉ / PHÁ ĐÒN",
                            Bullet2Body  = "Khi địch ném Búa/Bom Băng sẽ hiện VÒNG ĐỎ/XANH cảnh báo dưới mặt đường: Đánh lái lách né để ăn +NITRO, hoặc bật KHIÊN / NITRO / EMP cản đòn!",
                            Bullet3Title = "4 CHẾ ĐỘ ĐUA TRONG MỖI THẾ GIỚI 3D",
                            Bullet3Body  = "• MÀN 1 ĐUA TỐC ĐỘ: Về Top 3 để qua màn.\n• MÀN 2 ĐUA LOẠI TRỪ: Không có vạch đích — đua đến khi loại sạch 7 đối thủ, còn mình bạn sống sót là thắng!",
                            Bullet4Title = "ĐUA TÍNH GIỜ & QUYẾT ĐẤU TRÙM",
                            Bullet4Body  = "• MÀN 3 TÍNH GIỜ: Bay xuyên Cổng Turbo & Vòng Vàng để cộng thêm giây.\n• MÀN 4 ĐẤU TRÙM: Phá giáp Trùm & cán đích Hạng 1 để mở Chương mới!"
                        }
                        : new HandbookSlideData
                        {
                            HeaderTitle = "2/4 • TWO-WAY THROWABLE COMBAT & MODES",
                            SubHeader   = "Fierce two-way combat: throw weapons at rivals and dodge incoming enemy throws!",
                            Bullet1Title = "4 TACTICAL WEAPONS (HAMMER • CRYO • EMP • 24K)",
                            Bullet1Body  = "• CRASH HAMMER: 3D homing throw that wrecks rivals!\n• CRYO SLOW BOMB: AoE frost blast that freezes the pack!\n• EMP & 24K OVERCLOCK: Shockwave dome & golden invincibility!",
                            Bullet2Title = "COUNTERING ENEMY THROWS & GROUND TELEGRAPHS",
                            Bullet2Body  = "Watch for RED/CYAN warning rings ahead when rivals throw at you: swerve out for Near-Miss +NITRO, or block with SHIELD / NITRO / EMP!",
                            Bullet3Title = "4 RACE MODES IN EVERY 3D WORLD",
                            Bullet3Body  = "• STAGE 1 PACK RUSH: Finish Top 3 to advance.\n• STAGE 2 KNOCKOUT: No finish line — outlast all 7 rivals until you are the last rider standing!",
                            Bullet4Title = "TURBO BLITZ & CHAPTER BOSS DUEL",
                            Bullet4Body  = "• STAGE 3 BLITZ: Fly through Turbo Gates & Sky Rings to add seconds.\n• STAGE 4 BOSS DUEL: Shatter Boss armor & finish 1st to unlock the next World!"
                        };
                case 2:
                    return vi
                        ? new HandbookSlideData
                        {
                            HeaderTitle = "3/4 • ĐỘ 6 PHỤ TÙNG, 12 CHIP & TIẾN HÓA 5★",
                            SubHeader   = "Mỗi chiến xa có hồ sơ nâng cấp riêng biệt cùng hơn 70 hạng mục cường hóa:",
                            Bullet1Title = "6 PHỤ TÙNG CƠ KHÍ RIÊNG TỪNG XE (6 PHỤ TÙNG)",
                            Bullet1Body  = "Nâng Khung (Tốc độ), Lốp (Bám đường), Hộp số (Gia tốc), Bình Nitro, Phuộc Nhún (Bật dốc) & Phanh Đĩa (Ôm cua).",
                            Bullet2Title = "BẢN VẼ CÔNG NGHỆ (BV) & TIẾN HÓA 1★ -> 5★",
                            Bullet2Body  = "Kiếm Bản Vẽ (BV) từ Thùng Đồ, Trùm, Kẻ Truy Nã & Rương 5/5 để Tiến Hóa Sao: mở trần Phụ tùng Cấp 10 & Fever 4 Combo!",
                            Bullet3Title = "12 CHIP CHIẾN THUẬT & 3 KHE LẮP (12 CHIP)",
                            Bullet3Body  = "Xe 1★ mở Khe Chip 1 • Tiến hóa 2★ mở Khe Chip 2 • Tiến hóa 4★ mở Khe Chip 3 để phối hợp 3 siêu năng lực cùng lúc!",
                            Bullet4Title = "6 VŨ KHÍ ĐƯỜNG ĐUA & TRANG PHỤC ★1->★3",
                            Bullet4Body  = "Nâng cấp cả 6 Vũ khí đường đua lên Cấp 5 trong thẻ 6 VŨ KHÍ, và cường hóa Mũ/Kính/Balo/Áo đấu lên ★3 trong mục TAY ĐUA!"
                        }
                        : new HandbookSlideData
                        {
                            HeaderTitle = "3/4 • 6 PARTS, 12 CHIPS & 5★ EVOLUTION",
                            SubHeader   = "Every machine features independent tuning across 70+ deep upgrade tiers:",
                            Bullet1Title = "6 PER-BIKE MECHANICAL PARTS (6 PARTS TAB)",
                            Bullet1Body  = "Upgrade Aero Frame (Speed), Pro Tires (Grip), Drivetrain (Accel), Nitro Tank, Suspension (Jump Boost) & Disc Brakes (Carving).",
                            Bullet2Title = "TECH BLUEPRINTS (BP) & 1★ -> 5★ EVOLUTION",
                            Bullet2Body  = "Earn Blueprints (BP) from Crates, Bosses, Wanted Rivals & 5-Point Chests to Evolve Stars: unlock Lv.10 Part Caps & 4-Combo Fever!",
                            Bullet3Title = "12 TACTICAL CHIPS & 3 LOADOUT SLOTS (12 CHIPS)",
                            Bullet3Body  = "1★ unlocks Slot 1 • 2★ unlocks Slot 2 • 4★ unlocks Slot 3 so you can stack 3 passive tactical perks simultaneously!",
                            Bullet4Title = "6 ARSENAL WEAPONS & ★1->★3 RIDER GEAR",
                            Bullet4Body  = "Upgrade all 6 on-track weapons to Lv.5 in the 6 WEAPONS tab, and enhance Helmets, Visors, Packs & Jerseys to ★3 in RIDER!"
                        };
                default:
                    return vi
                        ? new HandbookSlideData
                        {
                            HeaderTitle = "4/4 • GIẢI ĐẤU HẠNG, SĂN THƯỞNG & RƯƠNG 5/5",
                            SubHeader   = "Mẹo cày Xu & Bản Vẽ siêu tốc để mở khóa Siêu Xe CYBER:",
                            Bullet1Title = "SĂN KẺ THÙ TRUY NÃ (HỒNG TÂM ĐỎ 3D)",
                            Bullet1Body  = "Đối thủ mang Hồng Tâm Đỏ 3D trên đầu là Kẻ Truy Nã. Húc hoặc ném hạ hắn nhận thưởng Xu + rớt Bản Vẽ!",
                            Bullet2Title = "BIẾN CỐ GIỮA CHẶNG (44% ĐƯỜNG ĐUA)",
                            Bullet2Body  = "Đón đầu đợt thả Tiếp Tế Vàng (X4 Xu) hoặc Bão Điện Từ sạc Nitro liên tục để lật kèo ngoạn mục.",
                            Bullet3Title = "NHIỆM VỤ SĂN THƯỞNG & RƯƠNG CHƯƠNG 5/5",
                            Bullet3Body  = "Hoàn thành nhiệm vụ góc phải sảnh để nổ Xu + BV. Đủ 5 điểm thắng (Trùm +2) mở RƯƠNG ĐỒ nhận quà phụ tùng!",
                            Bullet4Title = "LEO 6 HẠNG GIẢI ĐẤU DANH VỌNG",
                            Bullet4Body  = "Tích Cúp sau mỗi chặng đua để thăng hạng từ HẠNG ĐỒNG lên HUYỀN THOẠI, tăng vĩnh viễn tới +40% lượng Xu toàn game!"
                        }
                        : new HandbookSlideData
                        {
                            HeaderTitle = "4/4 • LEAGUES, BOUNTIES & 5/5 CHEST",
                            SubHeader   = "Pro economy tips to farm Coins & Blueprints fast and unlock the HYPER CYBER jet-bike:",
                            Bullet1Title = "HUNT WANTED NEMESIS RIVALS (3D RED BEACON)",
                            Bullet1Body  = "Rivals marked with a spinning 3D Red Diamond carry a Wanted Bounty. Wreck them for bonus Coins + Blueprint drops!",
                            Bullet2Title = "MID-RACE CLIMAX EVENTS (44% TRACK MARK)",
                            Bullet2Body  = "Capitalize on Golden Air-Drops (4x Coin Clusters) or Overdrive Storms that continuously recharge your Nitro tank.",
                            Bullet3Title = "BOUNTY CONTRACTS & 5/5 CHAPTER CHEST",
                            Bullet3Body  = "Complete rotating Bounties on the lobby right stack for Coins + BP. Fill 5 win points (Boss = +2) for a Gear Chest!",
                            Bullet4Title = "CLIMB 6 WORLD TROPHY LEAGUES",
                            Bullet4Body  = "Earn Trophies every race to promote from BRONZE LEAGUE up to HYPER LEGEND for a permanent +40% Coin multiplier!"
                        };
            }
        }
    }
}
