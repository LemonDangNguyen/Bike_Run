using System;
using BMXGame.Bike;
using BMXGame.Core;
using BMXGame.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BMXGame.UI
{
    /// <summary>
    /// Portrait 9:16 (1080x1920) Modern Glassmorphism Meta-Hub implementing all screens from the UI/UX Pro Spec v2.0:
    /// - Screen 1: Home Meta-Hub (Trophy Mini-Bar, 4 LiveOps, 3D Touch-Spin Bike, 4 Timed Chests, Quick Play)
    /// - Screen 2: Stage Biome Map & Pre-Race Loadout (3-Star Objectives, Power Gate Bar, 3 Passive Perks, 2-Thumb/1-Hand)
    /// - Screen 5: 2-Layer Garage Upgrade (Linear Stat Preview Bars, 3 Perks, Breakthrough Card)
    /// - Screen 6: Modular Customizer (Smooth Camera Zoom-to-Part, 6 Quick Paints, Metallic Slider)
    /// - Screen 7: Weekly League (Promotion/Safe/Demotion Zones) & Trophy Road
    /// - Screen 8: Hybrid Shop (Piggy Bank, Daily Deals, Gacha Pity Chests, Starter Pack)
    /// - Tab 5: Season Pass & Daily Quests + Red-Dot System + Loot Reveal Popup
    /// </summary>
    public class BMXMainMenuUI : MonoBehaviour
    {
        private enum HubScreen
        {
            Home = 0,
            StageMap = 1,
            GarageUpgrade = 2,
            GarageModular = 3,
            League = 4,
            Shop = 5,
            PassQuests = 6
        }

        [Header("3D Showroom References")]
        public Transform turntablePivot;
        public BMXProceduralModel previewBikeModel;
        public Camera showroomCamera;
        public float autoSpinSpeed = 16f;

        [Header("Catalog")]
        public BikeStatsSO[] availableBikes;

        private HubScreen _currentScreen = HubScreen.Home;
        private int _modularCategoryIdx = 0; // 0 Frame, 1 Wheel, 2 Handlebar, 3 Helmet
        private bool _leagueShowingTrophyTab;

        // Smooth Showroom Camera targets (Zoom-to-Part!)
        private Vector3 _camTargetPos = new Vector3(0f, 1.38f, -4.65f);
        private Vector3 _camTargetLook = new Vector3(0f, 0.35f, 0f);
        private float _manualSpinDragVel;
        private CanvasScaler _canvasScaler;
        private int _lastScreenW;
        private int _lastScreenH;

        // Top Bar
        private Text _topProfileText;
        private Text _topCoinsText;
        private Text _topGemsText;
        private Text _topRareText;

        // Bottom Nav + Red Dots
        private GameObject _bottomNavRoot;
        private Image[] _navBtnBgs;
        private GameObject _navGarageRedDot;
        private GameObject _navPassRedDot;

        // Screen Roots
        private GameObject _screenHome;
        private GameObject _screenMap;
        private GameObject _screenGarageUpg;
        private GameObject _screenGarageMod;
        private GameObject _screenLeague;
        private GameObject _screenShop;
        private GameObject _screenPass;

        // Home dynamic refs
        private Text _homeTrophyText;
        private RectTransform _homeTrophyFill;
        private Text _homeRarityPillText;
        private Text _homeStreakPillText;
        private Text _homePityText;
        private Text[] _homeChestTexts;
        private Image[] _homeChestBorders;
        private Text _homeStageTitle;
        private Text _homeStageSub;
        private Text _homePiggyBadge;
        private GameObject _homeQuestDot;

        // Stage Map dynamic refs
        private Image[] _mapNodeImgs;
        private Text[] _mapNodeStars;
        private Text _mapHeaderText;
        private Text _mapObjTitle;
        private Text _mapPowerGateText;
        private RectTransform _mapPowerFill;
        private Text[] _mapPerkTexts;
        private Text _mapControlModeText;

        // Garage Upgrade refs
        private Text _gUpgBadgeText;
        private Text _gUpgPowerSummary;
        private Text _gUpgSpdVal, _gUpgTrkVal, _gUpgGrpVal;
        private RectTransform _gUpgSpdFill, _gUpgSpdPrev;
        private RectTransform _gUpgTrkFill, _gUpgTrkPrev;
        private RectTransform _gUpgGrpFill, _gUpgGrpPrev;
        private Text[] _gUpgPerkTexts;
        private Text _gUpgCardTitle, _gUpgCardSub;
        private Text _gUpgReqCoins, _gUpgReqParts, _gUpgReqRare;
        private Text _gUpgActionText;
        private Image _gUpgActionImg;

        // Garage Modular refs
        private Text _gModZoomLabel;
        private Image[] _gModCatImgs;
        private Text[] _gModPartCardTexts;
        private Image[] _gModPartCardBorders;
        private Image[] _gModPaintRings;
        private Slider _gModMetalSlider;
        private Text _gModMetalLabel;

        // Shop refs
        private Text _shopPiggyText;
        private RectTransform _shopPiggyFill;
        private Text _shopPityText;
        private Text[] _shopDealBtnTexts;

        // League refs
        private GameObject _leagueRankListObj;
        private GameObject _leagueTrophyListObj;
        private Image _leagueTab1Img, _leagueTab2Img;
        private Text _leagueMyScoreText;

        // Pass/Quests refs
        private Text _passTrophySummary;
        private Text[] _passBtnTexts;
        private Text[] _questBtnTexts;

        // Loot Popup & Toast
        private GameObject _popupOverlay;
        private Text _popupTitle;
        private Text _popupBody;
        private Text _toastText;
        private GameObject _toastBox;
        private float _toastTimer;

        private void Awake()
        {
            BMXPortraitEnforcer.ApplyPortraitOrientation();
            EnsureEventSystem();
            if (showroomCamera == null) showroomCamera = Camera.main;
            AutoCenterPortraitShowroom();
            BuildPortraitCanvasUI();
        }

        private void AutoCenterPortraitShowroom()
        {
            // If an older landscape showroom scene was opened, recenter bike & podium to x=0 automatically!
            if (turntablePivot != null && Mathf.Abs(turntablePivot.position.x) > 0.05f)
            {
                float offsetX = turntablePivot.position.x;
                turntablePivot.position = new Vector3(0f, turntablePivot.position.y, turntablePivot.position.z);
                GameObject env = GameObject.Find("Showroom_Environment");
                if (env != null)
                {
                    env.transform.position = new Vector3(-offsetX, env.transform.position.y, env.transform.position.z);
                }
            }
        }

        private void OnEnable()
        {
            BMXEconomySystem.OnEconomyChanged += RefreshAllUI;
            BMXMetaProgress.OnMetaChanged += RefreshAllUI;
        }

        private void OnDisable()
        {
            BMXEconomySystem.OnEconomyChanged -= RefreshAllUI;
            BMXMetaProgress.OnMetaChanged -= RefreshAllUI;
        }

        private void Start()
        {
            SwitchScreen(HubScreen.Home);
            RefreshAllUI();
        }

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                _lastScreenW = Screen.width;
                _lastScreenH = Screen.height;
                BMXPortraitEnforcer.UpdatePortraitCanvasScaler(_canvasScaler);
            }

            Handle3DBikeTouchSpin();
            UpdateShowroomCamera();

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastBox != null) _toastBox.SetActive(false);
            }
        }

        private void Handle3DBikeTouchSpin()
        {
            if (turntablePivot == null) return;
            bool allowSpin = _currentScreen == HubScreen.Home || _currentScreen == HubScreen.GarageUpgrade || _currentScreen == HubScreen.GarageModular;
            if (!allowSpin) return;

            bool dragging = false;
            Pointer ptr = Pointer.current;
            if (ptr != null && ptr.press.isPressed && EventSystem.current != null && !EventSystem.current.IsPointerOverGameObject())
            {
                float dx = ptr.delta.x.ReadValue();
                if (Mathf.Abs(dx) > 0.1f)
                {
                    _manualSpinDragVel = -dx * 0.45f;
                    turntablePivot.Rotate(Vector3.up, _manualSpinDragVel, Space.World);
                    dragging = true;
                }
            }

            if (!dragging)
            {
                if (Mathf.Abs(_manualSpinDragVel) > 0.05f)
                {
                    turntablePivot.Rotate(Vector3.up, _manualSpinDragVel, Space.World);
                    _manualSpinDragVel = Mathf.Lerp(_manualSpinDragVel, 0f, Time.deltaTime * 5f);
                }
                else
                {
                    turntablePivot.Rotate(Vector3.up, autoSpinSpeed * Time.deltaTime, Space.World);
                }
            }
        }

        private void UpdateShowroomCamera()
        {
            if (showroomCamera == null) return;
            showroomCamera.transform.position = Vector3.Lerp(showroomCamera.transform.position, _camTargetPos, Time.deltaTime * 6.5f);
            Quaternion targetRot = Quaternion.LookRotation(_camTargetLook - showroomCamera.transform.position, Vector3.up);
            showroomCamera.transform.rotation = Quaternion.Slerp(showroomCamera.transform.rotation, targetRot, Time.deltaTime * 7.5f);
        }

        private void UpdateCameraFocusForScreen()
        {
            // Bike is centered at world (0, 0, 0) in Portrait Showroom!
            if (_currentScreen == HubScreen.Home)
            {
                _camTargetPos = new Vector3(0f, 1.35f, -4.65f);
                _camTargetLook = new Vector3(0f, 0.35f, 0f);
            }
            else if (_currentScreen == HubScreen.GarageUpgrade)
            {
                _camTargetPos = new Vector3(0f, 1.45f, -4.5f);
                _camTargetLook = new Vector3(0f, -0.35f, 0f); // Shifts 3D bike into the upper preview window!
            }
            else if (_currentScreen == HubScreen.GarageModular)
            {
                // Zoom-to-Part (GDD Screen 6)
                switch (_modularCategoryIdx)
                {
                    case 1: // Wheel zoom
                        _camTargetPos = new Vector3(1.15f, 0.55f, -2.55f);
                        _camTargetLook = new Vector3(0f, 0.12f, 0.32f);
                        break;
                    case 2: // Handlebar zoom
                        _camTargetPos = new Vector3(0.85f, 1.25f, -2.20f);
                        _camTargetLook = new Vector3(0f, 0.85f, 0.35f);
                        break;
                    case 3: // Helmet zoom
                        _camTargetPos = new Vector3(0.70f, 1.68f, -2.10f);
                        _camTargetLook = new Vector3(0f, 1.42f, 0.05f);
                        break;
                    default: // Frame zoom
                        _camTargetPos = new Vector3(0.45f, 1.15f, -3.15f);
                        _camTargetLook = new Vector3(0f, 0.38f, 0f);
                        break;
                }
            }
            else
            {
                _camTargetPos = new Vector3(0f, 1.6f, -5.5f);
                _camTargetLook = new Vector3(0f, 0.5f, 0f);
            }
        }

        private void SwitchScreen(HubScreen screen)
        {
            _currentScreen = screen;
            if (_screenHome != null) _screenHome.SetActive(screen == HubScreen.Home);
            if (_screenMap != null) _screenMap.SetActive(screen == HubScreen.StageMap);
            if (_screenGarageUpg != null) _screenGarageUpg.SetActive(screen == HubScreen.GarageUpgrade);
            if (_screenGarageMod != null) _screenGarageMod.SetActive(screen == HubScreen.GarageModular);
            if (_screenLeague != null) _screenLeague.SetActive(screen == HubScreen.League);
            if (_screenShop != null) _screenShop.SetActive(screen == HubScreen.Shop);
            if (_screenPass != null) _screenPass.SetActive(screen == HubScreen.PassQuests);

            // Hide bottom nav on full-screen subpages like Stage Map / Modular (just like Mockup!)
            bool showBottomNav = screen == HubScreen.Home || screen == HubScreen.League || screen == HubScreen.Shop || screen == HubScreen.PassQuests;
            if (_bottomNavRoot != null) _bottomNavRoot.SetActive(showBottomNav);

            UpdateCameraFocusForScreen();
            RefreshAllUI();
        }

        private void RefreshAllUI()
        {
            int lv = BMXEconomySystem.BikeLevel;
            BikeRarityTier tier = BMXEconomySystem.CurrentTier;
            Color tierCol = BMXEconomySystem.GetTierColor(tier);
            float mySpeed = BMXEconomySystem.GetSpeedKmh(lv);
            float myTrick = BMXEconomySystem.GetTrickSpeedDeg(lv);
            float myGrip = BMXEconomySystem.GetGripScore(lv);

            // Live 3D Bike appearance sync
            if (previewBikeModel != null)
            {
                previewBikeModel.ApplyModularStyle(
                    BMXEconomySystem.SelectedFrameIndex,
                    BMXEconomySystem.SelectedWheelIndex,
                    BMXEconomySystem.SelectedPaintIndex,
                    tier);
            }

            // --- TOP BAR ---
            if (_topProfileText != null) _topProfileText.text = $"Lv.{lv} • {BMXMetaProgress.Trophies:N0} ★";
            if (_topCoinsText != null) _topCoinsText.text = $"Xu: {BMXEconomySystem.Coins:N0}";
            if (_topGemsText != null) _topGemsText.text = $"Gem: {BMXEconomySystem.Gems}";
            if (_topRareText != null) _topRareText.text = $"★ {BMXEconomySystem.RareBlueprints}";

            // --- BOTTOM NAV & RED-DOT RULES (Spec 3.2) ---
            bool canUpgrade = BMXEconomySystem.CanUpgradeCurrentBike(out _);
            bool hasPassReward = BMXMetaProgress.HasUnclaimedPassOrQuest();
            if (_navGarageRedDot != null) _navGarageRedDot.SetActive(canUpgrade);
            if (_navPassRedDot != null) _navPassRedDot.SetActive(hasPassReward);
            if (_homeQuestDot != null) _homeQuestDot.SetActive(hasPassReward);

            if (_navBtnBgs != null && _navBtnBgs.Length == 5)
            {
                int activeTab = _currentScreen == HubScreen.Shop ? 0
                    : ((_currentScreen == HubScreen.GarageUpgrade || _currentScreen == HubScreen.GarageModular) ? 1
                    : (_currentScreen == HubScreen.League ? 3
                    : (_currentScreen == HubScreen.PassQuests ? 4 : 2)));

                for (int i = 0; i < 5; i++)
                {
                    _navBtnBgs[i].color = i == activeTab ? BMXModernUITheme.AccentBlue : new Color(0.10f, 0.14f, 0.24f, 0.92f);
                }
            }

            // --- SCREEN 1: HOME ---
            if (_homeTrophyText != null) _homeTrophyText.text = $"CON ĐƯỜNG CÚP • Hạng Bạc II  ({BMXMetaProgress.Trophies:N0} / 1,500)";
            if (_homeTrophyFill != null) _homeTrophyFill.anchorMax = new Vector2(Mathf.Clamp01(BMXMetaProgress.Trophies / 1500f), 1f);
            if (_homeRarityPillText != null)
            {
                _homeRarityPillText.text = $"{tier.ToString().ToUpperInvariant()} • BMX PRO Lv.{lv}";
                _homeRarityPillText.color = tierCol;
            }
            if (_homeStreakPillText != null)
            {
                int bonusPct = Mathf.RoundToInt((BMXMetaProgress.GetWinStreakCoinBonusMultiplier() - 1f) * 100f);
                _homeStreakPillText.text = $"▲ CHUỖI THẮNG x{BMXMetaProgress.WinStreak} (+{bonusPct}% Xu)";
            }
            if (_homePiggyBadge != null) _homePiggyBadge.text = $"Heo Đất\n{BMXMetaProgress.PiggyGems} Gem";
            if (_homePityText != null) _homePityText.text = $"Pity Mảnh Hiếm: {BMXEconomySystem.RarePityCount}/{BMXEconomySystem.Config.pityThreshold}";

            if (_homeChestTexts != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    int val = BMXMetaProgress.GetChestInSlot(i);
                    if (val < 0)
                    {
                        _homeChestTexts[i].text = "Trống\nĐua để nhận";
                        _homeChestBorders[i].color = BMXModernUITheme.BorderSubtle;
                    }
                    else if (val == 2)
                    {
                        _homeChestTexts[i].text = "MỞ NGAY!\nRương Vàng ★";
                        _homeChestBorders[i].color = BMXModernUITheme.AccentAmber;
                    }
                    else if (val == 1)
                    {
                        _homeChestTexts[i].text = "MỞ NGAY!\nRương Bạc";
                        _homeChestBorders[i].color = BMXModernUITheme.AccentEmerald;
                    }
                    else
                    {
                        _homeChestTexts[i].text = "MỞ NGAY!\nRương Thường";
                        _homeChestBorders[i].color = BMXModernUITheme.AccentCyan;
                    }
                }
            }

            BMXLevelDefinition curLv = BMXLevelProgression.GetSelectedLevel();
            int curStars = BMXLevelProgression.GetStars(curLv.levelNumber);
            if (_homeStageTitle != null)
                _homeStageTitle.text = $"CHẶNG {curLv.levelNumber:00}: {curLv.levelName} ({new string('★', curStars)}{new string('☆', 3 - curStars)})";
            if (_homeStageSub != null)
                _homeStageSub.text = $"Power Gate: ≥ {curLv.recommendedSpeedKmh:0} km/h  |  Thưởng {curLv.rewardMultiplier:0.00}x Xu";

            // --- SCREEN 2: STAGE MAP ---
            if (_mapHeaderText != null) _mapHeaderText.text = $"BẢN ĐỒ CHẶNG  •  {curLv.biomeName}";
            if (_mapNodeImgs != null)
            {
                for (int i = 0; i < BMXLevelProgression.Levels.Length; i++)
                {
                    BMXLevelDefinition d = BMXLevelProgression.Levels[i];
                    bool unlocked = BMXLevelProgression.IsLevelUnlocked(d.levelNumber);
                    bool selected = d.levelNumber == curLv.levelNumber;
                    int st = BMXLevelProgression.GetStars(d.levelNumber);

                    if (!unlocked) _mapNodeImgs[i].color = new Color(0.24f, 0.28f, 0.36f, 0.9f);
                    else if (d.levelNumber % 3 == 0) _mapNodeImgs[i].color = selected ? BMXModernUITheme.AccentPink : new Color(0.76f, 0.20f, 0.50f, 0.95f);
                    else _mapNodeImgs[i].color = selected ? BMXModernUITheme.AccentCyan : BMXModernUITheme.AccentEmerald;

                    _mapNodeStars[i].text = unlocked ? $"{new string('★', st)}{new string('☆', 3 - st)}" : "Khóa";
                }
            }
            if (_mapObjTitle != null) _mapObjTitle.text = $"MỤC TIÊU 3 SAO (CHẶNG {curLv.levelNumber:00} - {curLv.difficultyLabel})";
            if (_mapPowerGateText != null)
            {
                bool pass = mySpeed >= curLv.recommendedSpeedKmh;
                _mapPowerGateText.text = pass
                    ? $"Xe hiện tại: {mySpeed:0.0} / {curLv.recommendedSpeedKmh:0.0} km/h  (ĐỦ LỰC VƯỢT DỐC ✓)"
                    : $"Xe hiện tại: {mySpeed:0.0} / {curLv.recommendedSpeedKmh:0.0} km/h  (Hơi thấp — Khuyên nâng cấp!)";
                _mapPowerGateText.color = pass ? BMXModernUITheme.AccentEmerald : BMXModernUITheme.AccentAmber;
            }
            if (_mapPowerFill != null) _mapPowerFill.anchorMax = new Vector2(Mathf.Clamp01(mySpeed / Mathf.Max(1f, curLv.recommendedSpeedKmh)), 1f);
            if (_mapPerkTexts != null)
            {
                for (int i = 0; i < 3; i++) _mapPerkTexts[i].text = BMXMetaProgress.PerkNames[BMXMetaProgress.GetPerkInSlot(i)];
            }
            if (_mapControlModeText != null)
            {
                string modeName = BMXMetaProgress.ControlMode == BMXControlMode.TwoThumb ? "2 Ngón cái (Trái/Phải)" : "1 Tay (Auto-Ga + Vuốt)";
                _mapControlModeText.text = $"Chế độ lái: [{modeName}]  •  Chạm để đổi";
            }

            // --- SCREEN 5: GARAGE UPGRADE ---
            if (_gUpgBadgeText != null)
            {
                _gUpgBadgeText.text = $"{tier.ToString().ToUpperInvariant()} • Lv.{lv}";
                _gUpgBadgeText.color = tierCol;
            }
            float totalPower = mySpeed + myTrick + myGrip;
            float nextDelta = lv < 20 ? (2.5f + 12f + 5f) : 0f;
            if (_gUpgPowerSummary != null) _gUpgPowerSummary.text = $"Chỉ số tổng hợp: {totalPower:0}  →  {totalPower + nextDelta:0} (+{nextDelta:0.0})";
            if (_gUpgSpdVal != null) _gUpgSpdVal.text = lv < 20 ? $"{mySpeed:0.0} → {BMXEconomySystem.GetSpeedKmh(lv + 1):0.0} km/h" : $"{mySpeed:0.0} km/h (MAX)";
            if (_gUpgTrkVal != null) _gUpgTrkVal.text = lv < 20 ? $"{myTrick:0} → {BMXEconomySystem.GetTrickSpeedDeg(lv + 1):0} °/s" : $"{myTrick:0} °/s (MAX)";
            if (_gUpgGrpVal != null) _gUpgGrpVal.text = lv < 20 ? $"{myGrip:0} → {BMXEconomySystem.GetGripScore(lv + 1):0} điểm" : $"{myGrip:0} điểm (MAX)";

            SetStatBar(_gUpgSpdFill, _gUpgSpdPrev, mySpeed / 85f, (lv < 20 ? BMXEconomySystem.GetSpeedKmh(lv + 1) : mySpeed) / 85f);
            SetStatBar(_gUpgTrkFill, _gUpgTrkPrev, myTrick / 420f, (lv < 20 ? BMXEconomySystem.GetTrickSpeedDeg(lv + 1) : myTrick) / 420f);
            SetStatBar(_gUpgGrpFill, _gUpgGrpPrev, myGrip / 150f, (lv < 20 ? BMXEconomySystem.GetGripScore(lv + 1) : myGrip) / 150f);

            if (_gUpgPerkTexts != null)
            {
                for (int i = 0; i < 3; i++) _gUpgPerkTexts[i].text = BMXMetaProgress.PerkNames[BMXMetaProgress.GetPerkInSlot(i)];
            }

            if (_gUpgActionText != null)
            {
                if (lv >= 20)
                {
                    _gUpgCardTitle.text = "ĐÃ ĐẠT CẤP TỐI ĐA (LEGENDARY LV.20)";
                    _gUpgCardSub.text = BMXEconomySystem.GetTierPassiveDescription(tier);
                    _gUpgReqCoins.text = "MAX"; _gUpgReqParts.text = "MAX"; _gUpgReqRare.text = "MAX";
                    _gUpgActionText.text = "★ MAX LEVEL ★";
                    _gUpgActionImg.color = BMXModernUITheme.AccentAmber;
                }
                else
                {
                    int cCost = BMXEconomySystem.GetUpgradeCoinCost(lv);
                    int pCost = BMXEconomySystem.GetUpgradeCommonPartsCost(lv);
                    int rCost = BMXEconomySystem.GetBreakthroughRarePartsCost(lv);
                    bool isBreak = rCost > 0;
                    _gUpgCardTitle.text = isBreak
                        ? $"ĐỘT PHÁ BẬC: {tier.ToString().ToUpperInvariant()} → {BMXEconomySystem.GetTierForLevel(lv + 1).ToString().ToUpperInvariant()} (Lv.{lv + 1})"
                        : $"NÂNG CẤP CHỈ SỐ: Lv.{lv} → Lv.{lv + 1}";
                    _gUpgCardSub.text = isBreak ? "Mở khóa hiệu ứng ánh kim & kỹ năng bị động mới!" : "Tăng +2.5 km/h Tốc độ, +12°/s Nhào lộn, +5 Độ bám";
                    _gUpgReqCoins.text = $"{cCost} Xu " + (BMXEconomySystem.Coins >= cCost ? "✓" : "✗");
                    _gUpgReqParts.text = $"{pCost} Mảnh " + (BMXEconomySystem.CommonParts >= pCost ? "✓" : "✗");
                    _gUpgReqRare.text = isBreak ? ($"{rCost} ★ Hiếm " + (BMXEconomySystem.RareBlueprints >= rCost ? "✓" : "✗")) : "Không cần ★";
                    _gUpgActionText.text = isBreak ? $"★ ĐỘT PHÁ LÊN {BMXEconomySystem.GetTierForLevel(lv + 1).ToString().ToUpperInvariant()} ★" : $"NÂNG CẤP LÊN LV.{lv + 1}";
                    _gUpgActionImg.color = canUpgrade ? (isBreak ? BMXModernUITheme.AccentPink : BMXModernUITheme.AccentEmerald) : new Color(0.26f, 0.30f, 0.40f, 1f);
                }
            }

            // --- SCREEN 6: GARAGE MODULAR ---
            if (_gModZoomLabel != null)
            {
                string[] zNames = { "Camera Zoom: KHUNG XE", "Camera Zoom: BÁNH & LỐP", "Camera Zoom: GHI-ĐÔNG", "Camera Zoom: MŨ BẢO HIỂM" };
                _gModZoomLabel.text = zNames[Mathf.Clamp(_modularCategoryIdx, 0, zNames.Length - 1)];
            }
            if (_gModCatImgs != null)
            {
                for (int i = 0; i < _gModCatImgs.Length; i++)
                    _gModCatImgs[i].color = i == _modularCategoryIdx ? BMXModernUITheme.AccentBlue : BMXModernUITheme.CardSurface;
            }
            if (_gModPartCardTexts != null)
            {
                string[] src = _modularCategoryIdx == 1 ? BMXProceduralModel.ModularWheelNames : BMXProceduralModel.ModularFrameNames;
                int selIdx = _modularCategoryIdx == 1 ? BMXEconomySystem.SelectedWheelIndex : BMXEconomySystem.SelectedFrameIndex;
                for (int i = 0; i < 3; i++)
                {
                    _gModPartCardTexts[i].text = $"{src[i]}\n" + (i == selIdx ? "Đang trang bị ✓" : "Chạm để lắp");
                    _gModPartCardBorders[i].color = i == selIdx ? BMXModernUITheme.AccentEmerald : BMXModernUITheme.BorderSubtle;
                }
            }
            if (_gModPaintRings != null)
            {
                for (int i = 0; i < _gModPaintRings.Length; i++)
                    _gModPaintRings[i].enabled = (i == BMXEconomySystem.SelectedPaintIndex);
            }
            if (_gModMetalLabel != null)
                _gModMetalLabel.text = $"Độ bóng Kim loại (Metallic / Smoothness): {Mathf.RoundToInt(BMXMetaProgress.CustomMetallic * 100f)}%";

            // --- SCREEN 7: LEAGUE ---
            if (_leagueRankListObj != null) _leagueRankListObj.SetActive(!_leagueShowingTrophyTab);
            if (_leagueTrophyListObj != null) _leagueTrophyListObj.SetActive(_leagueShowingTrophyTab);
            if (_leagueTab1Img != null) _leagueTab1Img.color = !_leagueShowingTrophyTab ? BMXModernUITheme.AccentBlue : BMXModernUITheme.CardSurface;
            if (_leagueTab2Img != null) _leagueTab2Img.color = _leagueShowingTrophyTab ? BMXModernUITheme.AccentBlue : BMXModernUITheme.CardSurface;
            if (_leagueMyScoreText != null) _leagueMyScoreText.text = $"{BMXMetaProgress.Trophies:N0} điểm";

            // --- SCREEN 8: SHOP ---
            if (_shopPiggyText != null) _shopPiggyText.text = $"Đã tích lũy: {BMXMetaProgress.PiggyGems} / 500 Gem + 2 ★ Hiếm";
            if (_shopPiggyFill != null) _shopPiggyFill.anchorMax = new Vector2(Mathf.Clamp01(BMXMetaProgress.PiggyGems / 500f), 1f);
            if (_shopPityText != null) _shopPityText.text = $"Bảo hiểm Pity: {BMXEconomySystem.RarePityCount}/{BMXEconomySystem.Config.pityThreshold} (Lần 10 chắc chắn ra ★ Hiếm!)";
            if (_shopDealBtnTexts != null && _shopDealBtnTexts.Length == 3)
            {
                _shopDealBtnTexts[0].text = BMXMetaProgress.IsDailyDealClaimed(0) ? "Đã nhận ✓" : "Nhận (Ads)";
                _shopDealBtnTexts[1].text = BMXMetaProgress.IsDailyDealClaimed(1) ? "Đã mua ✓" : "300 Xu";
                _shopDealBtnTexts[2].text = BMXMetaProgress.IsDailyDealClaimed(2) ? "Đã mua ✓" : "60 Gem";
            }

            // --- TAB 5: PASS & QUESTS ---
            if (_passTrophySummary != null) _passTrophySummary.text = $"Tiến độ Mùa giải: {BMXMetaProgress.Trophies:N0} Cúp  |  Đã đua: {BMXMetaProgress.TotalRacesDone} chặng";
            if (_passBtnTexts != null)
            {
                int[] reqs = { 500, 1000, 1500 };
                for (int i = 0; i < 3; i++)
                {
                    if (BMXMetaProgress.IsPassMilestoneClaimed(i)) _passBtnTexts[i].text = "ĐÃ NHẬN ✓";
                    else if (BMXMetaProgress.Trophies >= reqs[i]) _passBtnTexts[i].text = "NHẬN NGAY";
                    else _passBtnTexts[i].text = $"Cần {reqs[i]}★";
                }
            }
            if (_questBtnTexts != null)
            {
                for (int i = 0; i < 2; i++)
                    _questBtnTexts[i].text = BMXMetaProgress.IsQuestClaimed(i) ? "XONG ✓" : "NHẬN QUÀ";
            }
        }

        private static void SetStatBar(RectTransform fill, RectTransform preview, float curVal, float nextVal)
        {
            if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(curVal), 1f);
            if (preview != null) preview.anchorMax = new Vector2(Mathf.Clamp01(nextVal), 1f);
        }

        private void LaunchSelectedStage()
        {
            BMXLevelDefinition sel = BMXLevelProgression.GetSelectedLevel();
            if (!BMXLevelProgression.IsLevelUnlocked(sel.levelNumber))
            {
                ShowToast($"Hãy hoàn thành Chặng {sel.levelNumber - 1:00} trước!", BMXModernUITheme.AccentAmber);
                return;
            }
            if (Application.CanStreamedLevelBeLoaded(sel.sceneName))
            {
                SceneManager.LoadScene(sel.sceneName);
            }
            else
            {
                ShowToast($"Chưa có scene '{sel.sceneName}' trong Build Settings!", BMXModernUITheme.AccentRed);
            }
        }

        private void ShowLootPopup(string title, string body)
        {
            if (_popupOverlay == null) return;
            _popupTitle.text = title;
            _popupBody.text = body;
            _popupOverlay.SetActive(true);
        }

        private void ShowToast(string msg, Color col)
        {
            if (_toastBox == null || _toastText == null) return;
            _toastBox.SetActive(true);
            _toastText.text = msg;
            _toastText.color = col;
            _toastTimer = 2.6f;
        }

        // =========================================================================
        // BUILD PORTRAIT 9:16 (1080x1920) MODERN UI HIERARCHY
        // =========================================================================
        private void BuildPortraitCanvasUI()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            _canvasScaler = GetComponent<CanvasScaler>();
            if (_canvasScaler == null) _canvasScaler = gameObject.AddComponent<CanvasScaler>();
            BMXPortraitEnforcer.UpdatePortraitCanvasScaler(_canvasScaler);
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            RectTransform root = transform as RectTransform;

            BuildTopBar(root);
            BuildScreen1_Home(root);
            BuildScreen2_StageMap(root);
            BuildScreen5_GarageUpgrade(root);
            BuildScreen6_GarageModular(root);
            BuildScreen7_League(root);
            BuildScreen8_Shop(root);
            BuildTab5_PassAndQuests(root);
            BuildBottomNavBar(root);
            BuildLootPopup(root);

            // Toast notification pill
            RectTransform tRt = BMXModernUITheme.CreateCard("ToastBanner", root, new Vector2(0f, 700f), new Vector2(920f, 76f),
                new Color(0.06f, 0.09f, 0.17f, 0.96f), BMXModernUITheme.AccentCyan, pill: true);
            _toastBox = tRt.gameObject;
            _toastText = BMXModernUITheme.CreateText("ToastTxt", tRt, "", 28, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, Vector2.zero, new Vector2(880f, 64f));
            _toastBox.SetActive(false);
        }

        private void BuildTopBar(RectTransform root)
        {
            // Safe Area top padding = 100px (Spec 3.2)
            RectTransform bar = new GameObject("TopBar").AddComponent<RectTransform>();
            bar.SetParent(root, false);
            bar.anchorMin = new Vector2(0.5f, 1f); bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -64f);
            bar.sizeDelta = new Vector2(1010f, 74f);

            RectTransform p1 = BMXModernUITheme.CreateCard("ProfilePill", bar, new Vector2(-340f, 0f), new Vector2(315f, 66f), BMXModernUITheme.CardSurface, BMXModernUITheme.AccentBlue, pill: true);
            _topProfileText = BMXModernUITheme.CreateText("T", p1, "Lv.1 • 1,240 ★", 25, TextAnchor.MiddleCenter, BMXModernUITheme.TextPrimary, Vector2.zero, new Vector2(295f, 54f));

            RectTransform p2 = BMXModernUITheme.CreateCard("CoinsPill", bar, new Vector2(-42f, 0f), new Vector2(248f, 66f), BMXModernUITheme.CardSurface, BMXModernUITheme.AccentAmber, pill: true);
            _topCoinsText = BMXModernUITheme.CreateText("T", p2, "Xu: 250", 25, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, Vector2.zero, new Vector2(230f, 54f));

            RectTransform p3 = BMXModernUITheme.CreateCard("GemsPill", bar, new Vector2(204f, 0f), new Vector2(210f, 66f), BMXModernUITheme.CardSurface, BMXModernUITheme.AccentCyan, pill: true);
            _topGemsText = BMXModernUITheme.CreateText("T", p3, "Gem: 25", 25, TextAnchor.MiddleCenter, BMXModernUITheme.AccentCyan, Vector2.zero, new Vector2(190f, 54f));

            RectTransform p4 = BMXModernUITheme.CreateCard("RarePill", bar, new Vector2(405f, 0f), new Vector2(158f, 66f), BMXModernUITheme.CardSurface, BMXModernUITheme.AccentPink, pill: true);
            _topRareText = BMXModernUITheme.CreateText("T", p4, "★ 1", 25, TextAnchor.MiddleCenter, BMXModernUITheme.AccentPink, Vector2.zero, new Vector2(140f, 54f));
        }

        private void BuildScreen1_Home(RectTransform root)
        {
            _screenHome = CreateFullScreenLayer("Screen1_Home", root);
            RectTransform rt = _screenHome.GetComponent<RectTransform>();

            // Trophy Road Mini-Bar (Click opens Trophy Road!)
            Button trophyBtn = BMXModernUITheme.CreateModernButton("TrophyMiniBar", rt, new Vector2(0f, 755f), new Vector2(990f, 94f),
                BMXModernUITheme.CardGlass, BMXModernUITheme.BorderSubtle, "", 20, () => { _leagueShowingTrophyTab = true; SwitchScreen(HubScreen.League); });
            RectTransform tRt = trophyBtn.GetComponent<RectTransform>();
            _homeTrophyText = BMXModernUITheme.CreateText("TrophyLbl", tRt, "CON ĐƯỜNG CÚP • Hạng Bạc II", 23, TextAnchor.MiddleLeft, BMXModernUITheme.TextPrimary, new Vector2(-180f, 20f), new Vector2(580f, 34f));
            BMXModernUITheme.CreateText("TrophyGoal", tRt, "Mốc 1,500: Xe Epic", 21, TextAnchor.MiddleRight, BMXModernUITheme.AccentCyan, new Vector2(300f, 20f), new Vector2(340f, 34f));
            Image tfImg = BMXModernUITheme.CreateProgressBar("TrophyBar", tRt, new Vector2(0f, -18f), new Vector2(930f, 22f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentCyan, 0.8f, out _);
            _homeTrophyFill = tfImg.rectTransform;

            // Center-Top Rarity & Win Streak Pills floating cleanly above 3D bike
            RectTransform rPill = BMXModernUITheme.CreateCard("RarityPill", rt, new Vector2(0f, 622f), new Vector2(420f, 58f),
                new Color(0.11f, 0.24f, 0.44f, 0.90f), BMXModernUITheme.AccentCyan, pill: true);
            _homeRarityPillText = BMXModernUITheme.CreateText("T", rPill, "COMMON • BMX PRO Lv.1", 25, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(390f, 48f));

            RectTransform sPill = BMXModernUITheme.CreateCard("StreakPill", rt, new Vector2(0f, 554f), new Vector2(390f, 48f),
                new Color(0.32f, 0.15f, 0.08f, 0.90f), BMXModernUITheme.AccentOrange, pill: true);
            _homeStreakPillText = BMXModernUITheme.CreateText("T", sPill, "▲ CHUỖI THẮNG x2", 22, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, Vector2.zero, new Vector2(360f, 40f));

            // 4 LiveOps Floating Buttons (Left & Right flanking the 3D Bike!)
            BMXModernUITheme.CreateModernButton("LiveOp_Event", rt, new Vector2(-395f, 560f), new Vector2(188f, 128f),
                new Color(0.36f, 0.10f, 0.56f, 0.92f), BMXModernUITheme.AccentPink, "SỰ KIỆN\nNúi Tuyết\n2d 14h", 22, () => SwitchScreen(HubScreen.StageMap));

            BMXModernUITheme.CreateModernButton("LiveOp_Wheel", rt, new Vector2(-395f, 412f), new Vector2(188f, 118f),
                new Color(0.08f, 0.36f, 0.26f, 0.92f), BMXModernUITheme.AccentEmerald, "Vòng quay\nMay mắn", 22, () =>
                {
                    if (BMXLevelProgression.TryClaimDailyReward(out string msg)) ShowLootPopup("VÒNG QUAY MAY MẮN", msg);
                    else ShowToast(msg, BMXModernUITheme.AccentAmber);
                });

            Button qBtn = BMXModernUITheme.CreateModernButton("LiveOp_Quest", rt, new Vector2(395f, 560f), new Vector2(188f, 128f),
                new Color(0.42f, 0.28f, 0.06f, 0.92f), BMXModernUITheme.AccentAmber, "NHIỆM VỤ\nHàng Ngày", 22, () => SwitchScreen(HubScreen.PassQuests));
            _homeQuestDot = BMXModernUITheme.CreateRedDot(qBtn.GetComponent<RectTransform>(), new Vector2(-10f, -10f), "!");

            Button piggyBtn = BMXModernUITheme.CreateModernButton("LiveOp_Piggy", rt, new Vector2(395f, 412f), new Vector2(188f, 118f),
                new Color(0.46f, 0.18f, 0.08f, 0.92f), BMXModernUITheme.AccentOrange, "Heo Đất\n450 Gem", 22, () => SwitchScreen(HubScreen.Shop));
            _homePiggyBadge = piggyBtn.GetComponentInChildren<Text>();

            // Hint text under 3D Bike
            BMXModernUITheme.CreateText("SpinHint", rt, "« Vuốt ngang để xoay xe 360° »", 22, TextAnchor.MiddleCenter,
                BMXModernUITheme.TextSecondary, new Vector2(0f, -68f), new Vector2(560f, 36f), false);

            // 4 Timed Chest Slots (Mockup Section)
            BMXModernUITheme.CreateText("ChestHdr", rt, "Ô RƯƠNG THƯỞNG (4/4)", 22, TextAnchor.MiddleLeft, BMXModernUITheme.TextPrimary, new Vector2(-240f, -155f), new Vector2(480f, 34f));
            _homePityText = BMXModernUITheme.CreateText("PityHdr", rt, "Pity Mảnh Hiếm: 0/10", 22, TextAnchor.MiddleRight, BMXModernUITheme.AccentPink, new Vector2(250f, -155f), new Vector2(460f, 34f));

            _homeChestTexts = new Text[4];
            _homeChestBorders = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                float x = -367f + i * 245f;
                Button cBtn = BMXModernUITheme.CreateModernButton($"ChestSlot_{i}", rt, new Vector2(x, -262f), new Vector2(226f, 152f),
                    BMXModernUITheme.CardSurface, BMXModernUITheme.AccentEmerald, "MỞ NGAY!\nRương Bạc", 22, () =>
                    {
                        if (BMXMetaProgress.GetChestInSlot(slot) < 0)
                        {
                            ShowToast("Ô rương trống — Hãy đua để nhận rương mới!", BMXModernUITheme.TextSecondary);
                            return;
                        }
                        ChestRewardResult res = BMXMetaProgress.OpenTimedChestSlot(slot);
                        ShowLootPopup("MỞ RƯƠNG THÀNH CÔNG!", res.label);
                    });
                _homeChestTexts[i] = cBtn.GetComponentInChildren<Text>();
                _homeChestBorders[i] = cBtn.transform.Find("Border").GetComponent<Image>();
            }

            // Current Stage Summary Card + [Đổi Map] Button
            RectTransform stageCard = BMXModernUITheme.CreateCard("HomeStageCard", rt, new Vector2(0f, -430f), new Vector2(990f, 126f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle);
            _homeStageTitle = BMXModernUITheme.CreateText("ST", stageCard, "CHẶNG 01: ALPINE WARMUP", 28, TextAnchor.MiddleLeft, Color.white, new Vector2(-115f, 24f), new Vector2(700f, 44f));
            _homeStageSub = BMXModernUITheme.CreateText("SS", stageCard, "Power Gate: ≥ 35 km/h | Thưởng 1.0x Xu", 22, TextAnchor.MiddleLeft, BMXModernUITheme.AccentEmerald, new Vector2(-115f, -24f), new Vector2(700f, 38f));
            BMXModernUITheme.CreateModernButton("ChangeMapBtn", stageCard, new Vector2(368f, 0f), new Vector2(204f, 76f),
                new Color(0.14f, 0.22f, 0.36f, 1f), BMXModernUITheme.AccentCyan, "Đổi Map", 25, () => SwitchScreen(HubScreen.StageMap));

            // Big Emerald PLAY CTA Button (Mockup Signature!)
            BMXModernUITheme.CreateModernButton("PlayNowCTA", rt, new Vector2(0f, -605f), new Vector2(990f, 142f),
                BMXModernUITheme.AccentEmerald, new Color(0.45f, 1f, 0.78f, 0.85f), "▶   ĐUA NGAY (PLAY)", 44, LaunchSelectedStage);
        }

        private void BuildScreen2_StageMap(RectTransform root)
        {
            _screenMap = CreateFullScreenLayer("Screen2_StageMap", root);
            RectTransform rt = _screenMap.GetComponent<RectTransform>();
            BMXModernUITheme.CreateCard("DimBg", rt, Vector2.zero, new Vector2(1080f, 1920f), new Color(0.04f, 0.06f, 0.11f, 0.96f), Color.clear);

            BMXModernUITheme.CreateModernButton("MapBack", rt, new Vector2(-430f, 745f), new Vector2(130f, 70f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "←", 36, () => SwitchScreen(HubScreen.Home), pill: true);
            _mapHeaderText = BMXModernUITheme.CreateText("MapHdr", rt, "BẢN ĐỒ CHẶNG", 30, TextAnchor.MiddleCenter, Color.white, new Vector2(40f, 745f), new Vector2(760f, 54f));

            // Winding Biome Map Card with 9 Stage Nodes (3 Biomes x 3 Stages)
            RectTransform mapBox = BMXModernUITheme.CreateCard("BiomeMapCard", rt, new Vector2(0f, 395f), new Vector2(990f, 560f),
                new Color(0.07f, 0.12f, 0.22f, 0.96f), BMXModernUITheme.AccentBlue);

            BMXModernUITheme.CreateCard("TerrainTag", mapBox, new Vector2(-240f, 236f), new Vector2(430f, 50f), BMXModernUITheme.CardDark, BMXModernUITheme.BorderSubtle, pill: true);
            BMXModernUITheme.CreateText("TT", mapBox, "Địa hình: Đồi núi / Hẻm núi / Đêm", 20, TextAnchor.MiddleCenter, BMXModernUITheme.TextSecondary, new Vector2(-240f, 236f), new Vector2(410f, 40f), false);
            BMXModernUITheme.CreateCard("WeatherTag", mapBox, new Vector2(240f, 236f), new Vector2(430f, 50f), BMXModernUITheme.CardDark, BMXModernUITheme.BorderSubtle, pill: true);
            BMXModernUITheme.CreateText("WT", mapBox, "9 Chặng Career • 3 Bối cảnh 3D", 20, TextAnchor.MiddleCenter, BMXModernUITheme.AccentCyan, new Vector2(240f, 236f), new Vector2(410f, 40f), false);

            _mapNodeImgs = new Image[9];
            _mapNodeStars = new Text[9];
            Vector2[] nodeCoords =
            {
                new Vector2(-330f, 110f), new Vector2(0f, 145f), new Vector2(330f, 105f),
                new Vector2(310f, -25f), new Vector2(-20f, 5f), new Vector2(-325f, -35f),
                new Vector2(-315f, -175f), new Vector2(15f, -145f), new Vector2(335f, -175f)
            };

            for (int i = 0; i < 9; i++)
            {
                int lvNum = i + 1;
                bool isBoss = lvNum % 3 == 0;
                float dia = isBoss ? 112f : 92f;
                GameObject nObj = new GameObject($"StageNode_{lvNum}");
                nObj.transform.SetParent(mapBox, false);
                RectTransform nRt = nObj.AddComponent<RectTransform>();
                nRt.anchoredPosition = nodeCoords[i];
                nRt.sizeDelta = new Vector2(dia, dia);

                Image nImg = nObj.AddComponent<Image>();
                nImg.sprite = BMXModernUITheme.CircleFilled;
                _mapNodeImgs[i] = nImg;

                Button nBtn = nObj.AddComponent<Button>();
                nBtn.targetGraphic = nImg;
                nBtn.onClick.AddListener(() => { BMXLevelProgression.SelectedLevelNumber = lvNum; RefreshAllUI(); });

                BMXModernUITheme.CreateText("Num", nRt, isBoss ? $"BOSS\n{lvNum}" : lvNum.ToString(), isBoss ? 22 : 30, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(dia, dia));
                _mapNodeStars[i] = BMXModernUITheme.CreateText("St", mapBox, "☆☆☆", 22, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber,
                    nodeCoords[i] + new Vector2(0f, -(dia * 0.5f + 22f)), new Vector2(140f, 32f));
            }

            // 3-Star Objectives Card
            RectTransform objCard = BMXModernUITheme.CreateCard("ObjectivesCard", rt, new Vector2(0f, -45f), new Vector2(990f, 250f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle);
            _mapObjTitle = BMXModernUITheme.CreateText("OT", objCard, "MỤC TIÊU 3 SAO", 24, TextAnchor.MiddleLeft, BMXModernUITheme.AccentCyan, new Vector2(0f, 84f), new Vector2(920f, 36f));
            BMXModernUITheme.CreateText("O1", objCard, "✓  Về đích Hạng 1 (Nhận tối đa 3 Sao & Cúp)", 24, TextAnchor.MiddleLeft, BMXModernUITheme.TextPrimary, new Vector2(0f, 26f), new Vector2(920f, 38f), false);
            BMXModernUITheme.CreateText("O2", objCard, "✓  Thực hiện 2 cú Backflip / Frontflip tiếp đất chuẩn", 24, TextAnchor.MiddleLeft, BMXModernUITheme.TextPrimary, new Vector2(0f, -26f), new Vector2(920f, 38f), false);
            BMXModernUITheme.CreateText("O3", objCard, "○  Nhặt vật phẩm Nitro / Nam châm / Khiên trên đường đua", 24, TextAnchor.MiddleLeft, BMXModernUITheme.TextSecondary, new Vector2(0f, -78f), new Vector2(920f, 38f), false);

            // Power Gate Comparison Card
            RectTransform pgCard = BMXModernUITheme.CreateCard("PowerGateCard", rt, new Vector2(0f, -268f), new Vector2(990f, 150f),
                new Color(0.18f, 0.08f, 0.14f, 0.94f), BMXModernUITheme.AccentPink);
            BMXModernUITheme.CreateText("PGT", pgCard, "SO SÁNH LỰC XE (POWER GATE)", 23, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 44f), new Vector2(920f, 34f));
            Image pgFill = BMXModernUITheme.CreateProgressBar("PGBar", pgCard, new Vector2(0f, 2f), new Vector2(920f, 24f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentAmber, 0.7f, out _);
            _mapPowerFill = pgFill.rectTransform;
            _mapPowerGateText = BMXModernUITheme.CreateText("PGNote", pgCard, "", 22, TextAnchor.MiddleLeft, BMXModernUITheme.AccentAmber, new Vector2(0f, -42f), new Vector2(920f, 36f));

            // 3 Passive Perks Row
            BMXModernUITheme.CreateText("PerkHdr", rt, "TRANG BỊ PERK BỊ ĐỘNG (3 Ô — CHẠM ĐỂ ĐỔI)", 22, TextAnchor.MiddleLeft, BMXModernUITheme.TextSecondary, new Vector2(0f, -384f), new Vector2(980f, 34f));
            _mapPerkTexts = new Text[3];
            Color[] perkBorders = { BMXModernUITheme.AccentBlue, BMXModernUITheme.AccentPurple, BMXModernUITheme.AccentAmber };
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                Button pBtn = BMXModernUITheme.CreateModernButton($"MapPerk_{i}", rt, new Vector2(-330f + i * 330f, -468f), new Vector2(308f, 118f),
                    BMXModernUITheme.CardSurface, perkBorders[i], BMXMetaProgress.PerkNames[i], 22, () => BMXMetaProgress.CyclePerkInSlot(slot));
                _mapPerkTexts[i] = pBtn.GetComponentInChildren<Text>();
            }

            // Bottom Action Buttons: Vào Garage + XUẤT PHÁT NGAY
            BMXModernUITheme.CreateModernButton("MapToGarage", rt, new Vector2(-285f, -635f), new Vector2(400f, 128f),
                new Color(0.14f, 0.22f, 0.36f, 1f), BMXModernUITheme.AccentBlue, "Vào Garage\nNâng cấp", 28, () => SwitchScreen(HubScreen.GarageUpgrade));

            BMXModernUITheme.CreateModernButton("MapStartRace", rt, new Vector2(215f, -635f), new Vector2(540f, 128f),
                BMXModernUITheme.AccentEmerald, new Color(0.45f, 1f, 0.78f, 0.85f), "▶  XUẤT PHÁT NGAY", 36, LaunchSelectedStage);

            // Control Mode Switcher Bar (2-Thumb vs 1-Handed Swipe)
            Button ctrlBtn = BMXModernUITheme.CreateModernButton("ControlModeBtn", rt, new Vector2(0f, -765f), new Vector2(990f, 76f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "", 23, () =>
                {
                    BMXMetaProgress.ControlMode = BMXMetaProgress.ControlMode == BMXControlMode.TwoThumb
                        ? BMXControlMode.OneHandedSwipe : BMXControlMode.TwoThumb;
                }, pill: true);
            _mapControlModeText = ctrlBtn.GetComponentInChildren<Text>();
        }

        private void BuildScreen5_GarageUpgrade(RectTransform root)
        {
            _screenGarageUpg = CreateFullScreenLayer("Screen5_GarageUpgrade", root);
            RectTransform rt = _screenGarageUpg.GetComponent<RectTransform>();

            // Garage Sub-Tabs: [←] [NÂNG CẤP] [MODULAR]
            BMXModernUITheme.CreateModernButton("GU_Back", rt, new Vector2(-430f, 745f), new Vector2(126f, 68f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "←", 34, () => SwitchScreen(HubScreen.Home), pill: true);
            BMXModernUITheme.CreateModernButton("GU_Tab1", rt, new Vector2(-120f, 745f), new Vector2(360f, 68f),
                BMXModernUITheme.AccentBlue, BMXModernUITheme.AccentCyan, "NÂNG CẤP (20 LV)", 24, () => { }, pill: true);
            BMXModernUITheme.CreateModernButton("GU_Tab2", rt, new Vector2(280f, 745f), new Vector2(380f, 68f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "MODULAR & SƠN 3D", 24, () => SwitchScreen(HubScreen.GarageModular), pill: true);

            // 3D Preview Window Frame (Transparent center so real 3D BMX shines!)
            RectTransform frame = BMXModernUITheme.CreateCard("PreviewWindowBorder", rt, new Vector2(0f, 455f), new Vector2(990f, 440f),
                new Color(0.04f, 0.07f, 0.14f, 0.16f), BMXModernUITheme.BorderSubtle);
            RectTransform bdg = BMXModernUITheme.CreateCard("LvBadge", frame, new Vector2(-335f, 178f), new Vector2(270f, 52f), BMXModernUITheme.CardSurface, BMXModernUITheme.AccentCyan, pill: true);
            _gUpgBadgeText = BMXModernUITheme.CreateText("T", bdg, "COMMON • Lv.1", 23, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(250f, 44f));
            BMXModernUITheme.CreateModernButton("TestDriveBtn", frame, new Vector2(345f, 178f), new Vector2(240f, 52f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.AccentEmerald, "Lái thử (Test)", 22, LaunchSelectedStage, pill: true);
            _gUpgPowerSummary = BMXModernUITheme.CreateText("PwrSum", frame, "Chỉ số tổng hợp: 265", 22, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, new Vector2(0f, -188f), new Vector2(780f, 36f));

            // Bottom Sheet Card holding 3 Linear Stat Bars + 3 Perks + Breakthrough Card
            RectTransform sheet = BMXModernUITheme.CreateCard("GarageSheet", rt, new Vector2(0f, -310f), new Vector2(1010f, 1020f),
                BMXModernUITheme.BgDeep, BMXModernUITheme.BorderSubtle);

            // 3 Linear Stat Bars with Yellow Next-Level Forecast
            BuildStatRow(sheet, 430f, "Tốc độ tối đa", BMXModernUITheme.AccentCyan, out _gUpgSpdVal, out _gUpgSpdFill, out _gUpgSpdPrev);
            BuildStatRow(sheet, 305f, "Xoay nhào lộn", BMXModernUITheme.AccentPurple, out _gUpgTrkVal, out _gUpgTrkFill, out _gUpgTrkPrev);
            BuildStatRow(sheet, 180f, "Độ bám & Giảm xóc", BMXModernUITheme.AccentEmerald, out _gUpgGrpVal, out _gUpgGrpFill, out _gUpgGrpPrev);

            // 3 Perks Strip
            BMXModernUITheme.CreateText("GP_Hdr", sheet, "PERK ĐANG LẮP (CHẠM ĐỂ ĐỔI)", 21, TextAnchor.MiddleLeft, BMXModernUITheme.TextSecondary, new Vector2(0f, 75f), new Vector2(930f, 32f));
            _gUpgPerkTexts = new Text[3];
            Color[] pc = { BMXModernUITheme.AccentBlue, BMXModernUITheme.AccentPurple, BMXModernUITheme.AccentAmber };
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                Button pb = BMXModernUITheme.CreateModernButton($"GP_{i}", sheet, new Vector2(-315f + i * 315f, -6f), new Vector2(294f, 96f),
                    BMXModernUITheme.CardSurface, pc[i], BMXMetaProgress.PerkNames[i], 21, () => BMXMetaProgress.CyclePerkInSlot(slot));
                _gUpgPerkTexts[i] = pb.GetComponentInChildren<Text>();
            }

            // Breakthrough / Upgrade Card (Purple-Pink signature style)
            RectTransform brkCard = BMXModernUITheme.CreateCard("BreakthroughCard", sheet, new Vector2(0f, -278f), new Vector2(944f, 370f),
                new Color(0.16f, 0.08f, 0.18f, 0.96f), BMXModernUITheme.AccentPink);
            _gUpgCardTitle = BMXModernUITheme.CreateText("BT", brkCard, "NÂNG CẤP CHỈ SỐ", 27, TextAnchor.MiddleCenter, BMXModernUITheme.AccentPink, new Vector2(0f, 132f), new Vector2(880f, 44f));
            _gUpgCardSub = BMXModernUITheme.CreateText("BS", brkCard, "", 21, TextAnchor.MiddleCenter, BMXModernUITheme.TextSecondary, new Vector2(0f, 84f), new Vector2(880f, 38f), false);

            RectTransform r1 = BMXModernUITheme.CreateCard("Req1", brkCard, new Vector2(-290f, 16f), new Vector2(268f, 64f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentAmber, pill: true);
            _gUpgReqCoins = BMXModernUITheme.CreateText("T", r1, "100 Xu ✓", 23, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, Vector2.zero, new Vector2(248f, 54f));
            RectTransform r2 = BMXModernUITheme.CreateCard("Req2", brkCard, new Vector2(0f, 16f), new Vector2(268f, 64f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentCyan, pill: true);
            _gUpgReqParts = BMXModernUITheme.CreateText("T", r2, "2 Mảnh ✓", 23, TextAnchor.MiddleCenter, BMXModernUITheme.AccentCyan, Vector2.zero, new Vector2(248f, 54f));
            RectTransform r3 = BMXModernUITheme.CreateCard("Req3", brkCard, new Vector2(290f, 16f), new Vector2(268f, 64f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentPink, pill: true);
            _gUpgReqRare = BMXModernUITheme.CreateText("T", r3, "2 ★ Hiếm", 23, TextAnchor.MiddleCenter, BMXModernUITheme.AccentPink, Vector2.zero, new Vector2(248f, 54f));

            Button upgBtn = BMXModernUITheme.CreateModernButton("DoUpgradeBtn", brkCard, new Vector2(0f, -104f), new Vector2(860f, 114f),
                BMXModernUITheme.AccentPink, Color.white, "★ NÂNG CẤP ★", 34, () =>
                {
                    if (BMXEconomySystem.TryUpgradeBike(out string msg)) ShowToast(msg, BMXModernUITheme.AccentEmerald);
                    else ShowToast(msg, BMXModernUITheme.AccentRed);
                });
            _gUpgActionImg = upgBtn.GetComponent<Image>();
            _gUpgActionText = upgBtn.GetComponentInChildren<Text>();
        }

        private void BuildStatRow(RectTransform parent, float y, string label, Color barCol,
            out Text valTxt, out RectTransform fillRt, out RectTransform prevRt)
        {
            BMXModernUITheme.CreateText("L_" + label, parent, label, 24, TextAnchor.MiddleLeft, BMXModernUITheme.TextPrimary, new Vector2(-230f, y + 26f), new Vector2(460f, 36f));
            valTxt = BMXModernUITheme.CreateText("V_" + label, parent, "", 24, TextAnchor.MiddleRight, barCol, new Vector2(230f, y + 26f), new Vector2(460f, 36f));
            Image f = BMXModernUITheme.CreateProgressBar("Bar_" + label, parent, new Vector2(0f, y - 20f), new Vector2(930f, 30f),
                BMXModernUITheme.CardSurface, barCol, 0.4f, out prevRt, BMXModernUITheme.AccentAmber);
            fillRt = f.rectTransform;
        }

        private void BuildScreen6_GarageModular(RectTransform root)
        {
            _screenGarageMod = CreateFullScreenLayer("Screen6_GarageModular", root);
            RectTransform rt = _screenGarageMod.GetComponent<RectTransform>();

            BMXModernUITheme.CreateModernButton("GM_Back", rt, new Vector2(-430f, 745f), new Vector2(126f, 68f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "←", 34, () => SwitchScreen(HubScreen.Home), pill: true);
            BMXModernUITheme.CreateModernButton("GM_Tab1", rt, new Vector2(-120f, 745f), new Vector2(360f, 68f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "NÂNG CẤP (20 LV)", 24, () => SwitchScreen(HubScreen.GarageUpgrade), pill: true);
            BMXModernUITheme.CreateModernButton("GM_Tab2", rt, new Vector2(280f, 745f), new Vector2(380f, 68f),
                BMXModernUITheme.AccentBlue, BMXModernUITheme.AccentCyan, "MODULAR & SƠN 3D", 24, () => { }, pill: true);

            // Zoom Indicator Pill over 3D Bike
            RectTransform zoomFrame = BMXModernUITheme.CreateCard("ZoomWindow", rt, new Vector2(0f, 455f), new Vector2(990f, 440f),
                new Color(0.04f, 0.07f, 0.14f, 0.12f), BMXModernUITheme.AccentCyan);
            RectTransform zPill = BMXModernUITheme.CreateCard("ZoomTag", zoomFrame, new Vector2(-280f, 180f), new Vector2(380f, 50f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.AccentCyan, pill: true);
            _gModZoomLabel = BMXModernUITheme.CreateText("ZT", zPill, "Camera Zoom: KHUNG XE", 22, TextAnchor.MiddleCenter, BMXModernUITheme.AccentCyan, Vector2.zero, new Vector2(360f, 42f));

            // Bottom Sheet
            RectTransform sheet = BMXModernUITheme.CreateCard("ModularSheet", rt, new Vector2(0f, -310f), new Vector2(1010f, 1020f),
                BMXModernUITheme.BgDeep, BMXModernUITheme.BorderSubtle);

            // 4 Zoom-to-Part Category Tabs
            string[] cats = { "Khung", "Bánh", "Ghi-đông", "Mũ" };
            _gModCatImgs = new Image[cats.Length];
            for (int i = 0; i < cats.Length; i++)
            {
                int c = i;
                Button cb = BMXModernUITheme.CreateModernButton($"ModCat_{i}", sheet, new Vector2(-345f + i * 230f, 435f), new Vector2(210f, 68f),
                    BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, cats[i], 24, () =>
                    {
                        _modularCategoryIdx = c;
                        UpdateCameraFocusForScreen();
                        RefreshAllUI();
                    }, pill: true);
                _gModCatImgs[i] = cb.GetComponent<Image>();
            }

            // 3 Part Selection Cards
            _gModPartCardTexts = new Text[3];
            _gModPartCardBorders = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Button pb = BMXModernUITheme.CreateModernButton($"ModPart_{i}", sheet, new Vector2(-315f + i * 315f, 255f), new Vector2(292f, 220f),
                    BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "Part", 24, () =>
                    {
                        if (_modularCategoryIdx == 1) BMXEconomySystem.SelectedWheelIndex = idx;
                        else BMXEconomySystem.SelectedFrameIndex = idx;
                        ShowToast("Đã cập nhật phụ kiện lên xe 3D!", BMXModernUITheme.AccentEmerald);
                    });
                _gModPartCardTexts[i] = pb.GetComponentInChildren<Text>();
                _gModPartCardBorders[i] = pb.transform.Find("Border").GetComponent<Image>();
            }

            // 6 Quick Paint Swatches (RGB Mask style)
            BMXModernUITheme.CreateText("PaintHdr", sheet, "MÀU SƠN CHÍNH (ÁP DỤNG REALTIME 3D)", 23, TextAnchor.MiddleLeft, BMXModernUITheme.TextSecondary, new Vector2(0f, 74f), new Vector2(930f, 36f));
            _gModPaintRings = new Image[6];
            for (int i = 0; i < 6; i++)
            {
                int pIdx = i;
                float x = -375f + i * 150f;

                GameObject ring = new GameObject($"PaintRing_{i}");
                ring.transform.SetParent(sheet, false);
                RectTransform rrt = ring.AddComponent<RectTransform>();
                rrt.anchoredPosition = new Vector2(x, -20f);
                rrt.sizeDelta = new Vector2(114f, 114f);
                Image rImg = ring.AddComponent<Image>();
                rImg.sprite = BMXModernUITheme.CircleFilled;
                rImg.color = Color.white;
                rImg.raycastTarget = false;
                _gModPaintRings[i] = rImg;

                GameObject swatch = new GameObject($"PaintDot_{i}");
                swatch.transform.SetParent(sheet, false);
                RectTransform srt = swatch.AddComponent<RectTransform>();
                srt.anchoredPosition = new Vector2(x, -20f);
                srt.sizeDelta = new Vector2(96f, 96f);
                Image sImg = swatch.AddComponent<Image>();
                sImg.sprite = BMXModernUITheme.CircleFilled;
                sImg.color = BMXProceduralModel.ModularPaints[i].frame;
                Button sBtn = swatch.AddComponent<Button>();
                sBtn.targetGraphic = sImg;
                sBtn.onClick.AddListener(() => { BMXEconomySystem.SelectedPaintIndex = pIdx; });
            }

            // Metallic / Smoothness Slider
            _gModMetalLabel = BMXModernUITheme.CreateText("MetalLbl", sheet, "Độ bóng Kim loại: 75%", 24, TextAnchor.MiddleLeft, BMXModernUITheme.TextPrimary, new Vector2(0f, -155f), new Vector2(930f, 36f));
            BuildMetallicSlider(sheet, new Vector2(0f, -225f), new Vector2(920f, 44f));

            BMXModernUITheme.CreateModernButton("ModDoneBtn", sheet, new Vector2(0f, -385f), new Vector2(920f, 118f),
                BMXModernUITheme.AccentEmerald, new Color(0.45f, 1f, 0.78f, 0.85f), "TRANG BỊ & QUAY LẠI SẢNH", 32, () => SwitchScreen(HubScreen.Home));
        }

        private void BuildMetallicSlider(RectTransform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject("MetallicSlider");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = size;

            RectTransform bg = BMXModernUITheme.CreateCard("Bg", rt, Vector2.zero, new Vector2(size.x, 22f), BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, pill: true);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(rt, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f); faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(faRt, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            Image fImg = fill.AddComponent<Image>();
            fImg.sprite = BMXModernUITheme.PillFilled; fImg.type = Image.Type.Sliced; fImg.color = BMXModernUITheme.AccentCyan;

            GameObject handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(rt, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(22f, 0f); haRt.offsetMax = new Vector2(-22f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(haRt, false);
            RectTransform hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(52f, 52f);
            Image hImg = handle.AddComponent<Image>();
            hImg.sprite = BMXModernUITheme.CircleFilled; hImg.color = Color.white;

            _gModMetalSlider = go.AddComponent<Slider>();
            _gModMetalSlider.fillRect = fRt;
            _gModMetalSlider.handleRect = hRt;
            _gModMetalSlider.targetGraphic = hImg;
            _gModMetalSlider.minValue = 0f; _gModMetalSlider.maxValue = 1f;
            _gModMetalSlider.value = BMXMetaProgress.CustomMetallic;
            _gModMetalSlider.onValueChanged.AddListener(v => { BMXMetaProgress.CustomMetallic = v; });
        }

        private void BuildScreen7_League(RectTransform root)
        {
            _screenLeague = CreateFullScreenLayer("Screen7_League", root);
            RectTransform rt = _screenLeague.GetComponent<RectTransform>();
            BMXModernUITheme.CreateCard("DimBg", rt, Vector2.zero, new Vector2(1080f, 1920f), new Color(0.04f, 0.06f, 0.11f, 0.96f), Color.clear);

            Button t1 = BMXModernUITheme.CreateModernButton("LTab1", rt, new Vector2(-250f, 745f), new Vector2(475f, 74f),
                BMXModernUITheme.AccentBlue, BMXModernUITheme.AccentCyan, "GIẢI ĐẤU TUẦN", 26, () => { _leagueShowingTrophyTab = false; RefreshAllUI(); }, pill: true);
            Button t2 = BMXModernUITheme.CreateModernButton("LTab2", rt, new Vector2(250f, 745f), new Vector2(475f, 74f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "CON ĐƯỜNG CÚP", 26, () => { _leagueShowingTrophyTab = true; RefreshAllUI(); }, pill: true);
            _leagueTab1Img = t1.GetComponent<Image>();
            _leagueTab2Img = t2.GetComponent<Image>();

            // Tab 1: Weekly League Leaderboard
            _leagueRankListObj = CreateFullScreenLayer("LeagueRankList", rt);
            RectTransform lr = _leagueRankListObj.GetComponent<RectTransform>();

            RectTransform banner = BMXModernUITheme.CreateCard("LeagueBanner", lr, new Vector2(0f, 545f), new Vector2(990f, 225f),
                new Color(0.08f, 0.14f, 0.28f, 0.96f), BMXModernUITheme.AccentBlue);
            BMXModernUITheme.CreateText("LB1", banner, "GIẢI BẠC II  •  TOP 10 THĂNG HẠNG", 32, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 56f), new Vector2(920f, 44f));
            BMXModernUITheme.CreateText("LB2", banner, "Kết thúc sau: 2 ngày 08 giờ 15 phút", 22, TextAnchor.MiddleCenter, BMXModernUITheme.TextSecondary, new Vector2(0f, 4f), new Vector2(920f, 34f), false);
            BMXModernUITheme.CreateText("LB3", banner, "Thưởng Top 1: Rương Vàng + 150 Gem + 3 ★ Hiếm", 24, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, new Vector2(0f, -54f), new Vector2(920f, 38f));

            RectTransform promoHdr = BMXModernUITheme.CreateCard("PromoBar", lr, new Vector2(0f, 388f), new Vector2(990f, 52f),
                new Color(0.06f, 0.28f, 0.20f, 0.96f), BMXModernUITheme.AccentEmerald, pill: true);
            BMXModernUITheme.CreateText("PT", promoHdr, "▲  VÙNG THĂNG HẠNG LÊN GIẢI VÀNG (TOP 1 – 10)", 22, TextAnchor.MiddleCenter, BMXModernUITheme.AccentEmerald, Vector2.zero, new Vector2(920f, 40f));

            (string rank, string name, string pts, string reward, bool isMe)[] rows =
            {
                ("#1", "MinhBMX_VN", "2,480 điểm", "Rương Vàng", false),
                ("#2", "RiderPro99", "2,310 điểm", "Rương Bạc", false),
                ("#3", "BẠN (BMX Pro)", "1,240 điểm", "Rương Bạc", true),
                ("#4", "SkyFlip_07", "1,120 điểm", "500 Xu", false),
                ("#5", "NitroKing_VN", "980 điểm", "350 Xu", false)
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 285f - i * 116f;
                Color bg = rows[i].isMe ? new Color(0.11f, 0.26f, 0.50f, 0.98f) : BMXModernUITheme.CardSurface;
                Color bd = rows[i].isMe ? BMXModernUITheme.AccentCyan : BMXModernUITheme.BorderSubtle;
                RectTransform row = BMXModernUITheme.CreateCard($"Row_{i}", lr, new Vector2(0f, y), new Vector2(990f, 98f), bg, bd);
                BMXModernUITheme.CreateText("Rk", row, rows[i].rank, 28, TextAnchor.MiddleLeft, rows[i].isMe ? BMXModernUITheme.AccentCyan : BMXModernUITheme.AccentAmber, new Vector2(-415f, 0f), new Vector2(100f, 50f));
                BMXModernUITheme.CreateText("Nm", row, rows[i].name, 27, TextAnchor.MiddleLeft, Color.white, new Vector2(-150f, 0f), new Vector2(390f, 50f));
                Text scTxt = BMXModernUITheme.CreateText("Sc", row, rows[i].pts, 25, TextAnchor.MiddleRight, BMXModernUITheme.AccentAmber, new Vector2(150f, 0f), new Vector2(220f, 50f));
                if (rows[i].isMe) _leagueMyScoreText = scTxt;
                BMXModernUITheme.CreateText("Rw", row, rows[i].reward, 22, TextAnchor.MiddleRight, BMXModernUITheme.TextSecondary, new Vector2(375f, 0f), new Vector2(190f, 50f), false);
            }

            RectTransform demo = BMXModernUITheme.CreateCard("DemoteRow", lr, new Vector2(0f, -335f), new Vector2(990f, 78f),
                new Color(0.24f, 0.08f, 0.10f, 0.94f), BMXModernUITheme.AccentRed);
            BMXModernUITheme.CreateText("DT", demo, "▼  VÙNG XUỐNG HẠNG (HẠNG 26 – 30)  •  Dưới 400 điểm", 22, TextAnchor.MiddleCenter, BMXModernUITheme.AccentRed, Vector2.zero, new Vector2(940f, 44f));

            BMXModernUITheme.CreateModernButton("LeagueRaceBtn", lr, new Vector2(0f, -545f), new Vector2(990f, 128f),
                BMXModernUITheme.AccentEmerald, new Color(0.45f, 1f, 0.78f, 0.85f), "▶  ĐUA TÍCH ĐIỂM LEO TOP", 36, LaunchSelectedStage);

            // Tab 2: Trophy Road Milestones
            _leagueTrophyListObj = CreateFullScreenLayer("TrophyRoadList", rt);
            RectTransform tr = _leagueTrophyListObj.GetComponent<RectTransform>();
            BMXModernUITheme.CreateText("TR_Hdr", tr, "CON ĐƯỜNG CÚP — MỞ KHÓA BIOME & XE HIẾM", 28, TextAnchor.MiddleCenter, BMXModernUITheme.AccentCyan, new Vector2(0f, 615f), new Vector2(960f, 48f));
            (int cup, string title, string sub)[] road =
            {
                (500, "MỐC 500 CÚP • Hạng Đồng", "Thưởng: +400 Xu + 10 Gem + 4 Mảnh"),
                (1000, "MỐC 1,000 CÚP • Hạng Bạc", "Thưởng: +800 Xu + 20 Gem + 1 ★ Hiếm"),
                (1500, "MỐC 1,500 CÚP • XE EPIC & NÚI TUYẾT", "Thưởng: +1,500 Xu + 40 Gem + 3 ★ Hiếm")
            };
            for (int i = 0; i < road.Length; i++)
            {
                int idx = i;
                RectTransform card = BMXModernUITheme.CreateCard($"TR_{i}", tr, new Vector2(0f, 415f - i * 240f), new Vector2(990f, 200f),
                    BMXModernUITheme.CardSurface, i == 2 ? BMXModernUITheme.AccentPurple : BMXModernUITheme.AccentCyan);
                BMXModernUITheme.CreateText("T", card, road[i].title, 28, TextAnchor.MiddleLeft, Color.white, new Vector2(-120f, 42f), new Vector2(680f, 44f));
                BMXModernUITheme.CreateText("S", card, road[i].sub, 23, TextAnchor.MiddleLeft, BMXModernUITheme.AccentAmber, new Vector2(-120f, -24f), new Vector2(680f, 44f));
                BMXModernUITheme.CreateModernButton($"ClaimTR_{i}", card, new Vector2(345f, 0f), new Vector2(230f, 84f),
                    BMXModernUITheme.AccentEmerald, Color.white, "NHẬN", 26, () =>
                    {
                        if (BMXMetaProgress.ClaimPassMilestone(idx, road[idx].cup, 400 * (idx + 1), 10 * (idx + 1), 4, idx, out string msg))
                            ShowLootPopup("CON ĐƯỜNG CÚP", msg);
                        else ShowToast(msg, BMXModernUITheme.AccentAmber);
                    });
            }
        }

        private void BuildScreen8_Shop(RectTransform root)
        {
            _screenShop = CreateFullScreenLayer("Screen8_Shop", root);
            RectTransform rt = _screenShop.GetComponent<RectTransform>();
            BMXModernUITheme.CreateCard("DimBg", rt, Vector2.zero, new Vector2(1080f, 1920f), new Color(0.04f, 0.06f, 0.11f, 0.96f), Color.clear);

            // 1. Piggy Bank Card (Mockup Signature!)
            RectTransform piggy = BMXModernUITheme.CreateCard("PiggyBankCard", rt, new Vector2(0f, 600f), new Vector2(990f, 280f),
                new Color(0.22f, 0.14f, 0.06f, 0.96f), BMXModernUITheme.AccentOrange);
            BMXModernUITheme.CreateText("PT", piggy, "HEO ĐẤT TÍCH LŨY (PIGGY BANK)", 28, TextAnchor.MiddleLeft, BMXModernUITheme.AccentAmber, new Vector2(-130f, 92f), new Vector2(680f, 44f));
            RectTransform disc = BMXModernUITheme.CreateCard("DiscTag", piggy, new Vector2(375f, 92f), new Vector2(178f, 52f), BMXModernUITheme.AccentRed, Color.clear, pill: true);
            BMXModernUITheme.CreateText("DT", disc, "GIẢM 70%", 23, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(165f, 42f));
            _shopPiggyText = BMXModernUITheme.CreateText("PSub", piggy, "Đã tích lũy: 450 / 500 Gem + 2 ★ Hiếm", 24, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 34f), new Vector2(920f, 36f));
            Image pf = BMXModernUITheme.CreateProgressBar("PiggyBar", piggy, new Vector2(0f, -14f), new Vector2(920f, 28f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentAmber, 0.9f, out _);
            _shopPiggyFill = pf.rectTransform;
            BMXModernUITheme.CreateModernButton("BreakPiggyBtn", piggy, new Vector2(280f, -84f), new Vector2(350f, 76f),
                BMXModernUITheme.AccentEmerald, Color.white, "Đập Heo (Nhận Gem)", 25, () =>
                {
                    if (BMXMetaProgress.BreakPiggyBank(out string msg)) ShowLootPopup("ĐẬP HEO ĐẤT!", msg);
                    else ShowToast(msg, BMXModernUITheme.AccentAmber);
                }, pill: true);

            // 2. Daily Deals (3 Cards)
            BMXModernUITheme.CreateText("DD_Hdr", rt, "ƯU ĐÃI HÀNG NGÀY (DAILY DEALS)", 23, TextAnchor.MiddleLeft, BMXModernUITheme.TextSecondary, new Vector2(0f, 412f), new Vector2(980f, 36f));
            _shopDealBtnTexts = new Text[3];
            (string title, string btn, Color bd, Action act)[] deals =
            {
                ("MIỄN PHÍ\n+150 Xu", "Nhận (Ads)", BMXModernUITheme.AccentEmerald, () => {
                    if (BMXMetaProgress.IsDailyDealClaimed(0)) { ShowToast("Đã nhận ưu đãi này!", BMXModernUITheme.TextSecondary); return; }
                    BMXEconomySystem.AddResources(150); BMXMetaProgress.SetDailyDealClaimed(0); ShowLootPopup("QUÀ MIỄN PHÍ", "+150 Xu đã cộng vào ví!");
                }),
                ("5 Mảnh\nLinh kiện", "300 Xu", BMXModernUITheme.AccentCyan, () => {
                    if (BMXMetaProgress.IsDailyDealClaimed(1)) { ShowToast("Đã mua ưu đãi này!", BMXModernUITheme.TextSecondary); return; }
                    if (BMXEconomySystem.Coins < 300) { ShowToast("Không đủ 300 Xu!", BMXModernUITheme.AccentRed); return; }
                    BMXEconomySystem.AddResources(-300, 0, 5, 0); BMXMetaProgress.SetDailyDealClaimed(1); ShowLootPopup("MUA THÀNH CÔNG", "+5 Mảnh Linh kiện!");
                }),
                ("1 ★ Mảnh\nĐột phá", "60 Gem", BMXModernUITheme.AccentPink, () => {
                    if (BMXMetaProgress.IsDailyDealClaimed(2)) { ShowToast("Đã mua ưu đãi này!", BMXModernUITheme.TextSecondary); return; }
                    if (BMXEconomySystem.Gems < 60) { ShowToast("Không đủ 60 Gem!", BMXModernUITheme.AccentRed); return; }
                    BMXEconomySystem.AddResources(0, -60, 0, 1); BMXMetaProgress.SetDailyDealClaimed(2); ShowLootPopup("MUA THÀNH CÔNG", "+1 ★ Mảnh Đột Phá Hiếm!");
                })
            };

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                RectTransform dCard = BMXModernUITheme.CreateCard($"Deal_{i}", rt, new Vector2(-330f + i * 330f, 255f), new Vector2(308f, 252f), BMXModernUITheme.CardSurface, deals[i].bd);
                BMXModernUITheme.CreateText("DT", dCard, deals[i].title, 26, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 44f), new Vector2(280f, 96f));
                Button db = BMXModernUITheme.CreateModernButton($"DealBtn_{i}", dCard, new Vector2(0f, -68f), new Vector2(246f, 66f), deals[i].bd, Color.clear, deals[i].btn, 23, () => deals[idx].act(), pill: true);
                _shopDealBtnTexts[i] = db.GetComponentInChildren<Text>();
            }

            // 3. Gacha Chests + Pity
            BMXModernUITheme.CreateText("GC_Hdr", rt, "RƯƠNG KHO BÁU (GACHA + BẢO HIỂM PITY)", 23, TextAnchor.MiddleLeft, BMXModernUITheme.TextSecondary, new Vector2(0f, 82f), new Vector2(980f, 36f));
            _shopPityText = BMXModernUITheme.CreateText("SPity", rt, "Bảo hiểm Pity: 0/10", 22, TextAnchor.MiddleLeft, BMXModernUITheme.AccentPink, new Vector2(0f, 42f), new Vector2(980f, 32f));

            RectTransform silverBox = BMXModernUITheme.CreateCard("SilverGacha", rt, new Vector2(-250f, -140f), new Vector2(475f, 310f),
                new Color(0.11f, 0.12f, 0.26f, 0.96f), BMXModernUITheme.AccentPurple);
            BMXModernUITheme.CreateText("ST", silverBox, "RƯƠNG BẠC", 30, TextAnchor.MiddleCenter, BMXModernUITheme.AccentPurple, new Vector2(0f, 95f), new Vector2(420f, 44f));
            BMXModernUITheme.CreateText("SO", silverBox, "12% Mảnh Hiếm ★\n2–6 Mảnh thường\n40% Gói Xu lớn", 22, TextAnchor.MiddleCenter, BMXModernUITheme.TextSecondary, new Vector2(0f, 10f), new Vector2(420f, 100f), false);
            BMXModernUITheme.CreateModernButton("OpenSilver", silverBox, new Vector2(0f, -96f), new Vector2(390f, 76f), BMXModernUITheme.AccentPurple, Color.white, "MỞ: 15 GEM", 26, () => OpenShopChest(ChestType.Silver), pill: true);

            RectTransform goldBox = BMXModernUITheme.CreateCard("GoldGacha", rt, new Vector2(250f, -140f), new Vector2(475f, 310f),
                new Color(0.22f, 0.08f, 0.20f, 0.96f), BMXModernUITheme.AccentPink);
            BMXModernUITheme.CreateText("GT", goldBox, "RƯƠNG VÀNG ★", 30, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, new Vector2(0f, 95f), new Vector2(420f, 44f));
            BMXModernUITheme.CreateText("GO", goldBox, "25% Mảnh Hiếm ★ (1-2)\nPity 10/10 chắc chắn!\n15–25 Gem", 22, TextAnchor.MiddleCenter, BMXModernUITheme.TextSecondary, new Vector2(0f, 10f), new Vector2(420f, 100f), false);
            BMXModernUITheme.CreateModernButton("OpenGold", goldBox, new Vector2(0f, -96f), new Vector2(390f, 76f), BMXModernUITheme.AccentPink, Color.white, "MỞ: 35 GEM", 26, () => OpenShopChest(ChestType.Gold), pill: true);

            // 4. Starter Pack + Free Gems Ad
            RectTransform starter = BMXModernUITheme.CreateCard("StarterPack", rt, new Vector2(0f, -455f), new Vector2(990f, 225f),
                new Color(0.08f, 0.16f, 0.24f, 0.96f), BMXModernUITheme.AccentCyan);
            BMXModernUITheme.CreateText("SPT", starter, "GÓI GỠ QUẢNG CÁO + XE RARE (STARTER)", 27, TextAnchor.MiddleLeft, BMXModernUITheme.AccentCyan, new Vector2(0f, 58f), new Vector2(920f, 42f));
            BMXModernUITheme.CreateText("SPS", starter, "Tắt quảng cáo xen kẽ + 1,500 Xu + 30 Gem + 2 ★ Hiếm", 22, TextAnchor.MiddleLeft, BMXModernUITheme.TextSecondary, new Vector2(0f, 8f), new Vector2(920f, 36f), false);
            BMXModernUITheme.CreateModernButton("AdGemBtn", starter, new Vector2(-230f, -62f), new Vector2(430f, 68f),
                BMXModernUITheme.AccentPurple, Color.clear, "XEM ADS: +20 GEM", 24, () =>
                {
                    BMXEconomySystem.AddResources(0, 20);
                    ShowLootPopup("QUÀ XEM QUẢNG CÁO", "+20 GEM ĐÃ CỘNG VÀO TÀI KHOẢN!");
                }, pill: true);
            BMXModernUITheme.CreateModernButton("StarterBtn", starter, new Vector2(235f, -62f), new Vector2(430f, 68f),
                BMXModernUITheme.AccentEmerald, Color.clear, "NHẬN GÓI TEST (+1,500 Xu)", 23, () =>
                {
                    BMXEconomySystem.AddResources(1500, 30, 5, 2);
                    ShowLootPopup("STARTER PACK", "+1,500 Xu | +30 Gem | +5 Mảnh | +2 ★ Hiếm!");
                }, pill: true);
        }

        private void OpenShopChest(ChestType type)
        {
            int cost = BMXEconomySystem.GetChestGemCost(type);
            if (BMXEconomySystem.Gems < cost) { ShowToast($"Cần {cost} Gem để mở Rương {type}!", BMXModernUITheme.AccentRed); return; }
            ChestRewardResult res = BMXEconomySystem.OpenChest(type, freeOpening: false);
            ShowLootPopup(res.triggeredPity ? "★ PITY GUARANTEED! ★" : $"MỞ RƯƠNG {type.ToString().ToUpperInvariant()}!", res.label);
        }

        private void BuildTab5_PassAndQuests(RectTransform root)
        {
            _screenPass = CreateFullScreenLayer("Tab5_PassQuests", root);
            RectTransform rt = _screenPass.GetComponent<RectTransform>();
            BMXModernUITheme.CreateCard("DimBg", rt, Vector2.zero, new Vector2(1080f, 1920f), new Color(0.04f, 0.06f, 0.11f, 0.96f), Color.clear);

            RectTransform hdr = BMXModernUITheme.CreateCard("PassHeader", rt, new Vector2(0f, 680f), new Vector2(990f, 150f),
                new Color(0.16f, 0.10f, 0.28f, 0.96f), BMXModernUITheme.AccentPurple);
            BMXModernUITheme.CreateText("PT", hdr, "BMX SEASON PASS & NHIỆM VỤ NGÀY", 32, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, new Vector2(0f, 30f), new Vector2(920f, 46f));
            _passTrophySummary = BMXModernUITheme.CreateText("PS", hdr, "", 23, TextAnchor.MiddleCenter, BMXModernUITheme.TextPrimary, new Vector2(0f, -28f), new Vector2(920f, 38f), false);

            // Daily Quests
            BMXModernUITheme.CreateText("Q_Hdr", rt, "NHIỆM VỤ HÔM NAY (NHẬN NGAY)", 24, TextAnchor.MiddleLeft, BMXModernUITheme.AccentEmerald, new Vector2(0f, 550f), new Vector2(980f, 36f));
            _questBtnTexts = new Text[2];
            (string qTitle, int c, int g, int p)[] quests =
            {
                ("Hoàn thành 1 chặng đua bất kỳ (+250 Xu, +10 Gem, +3 Mảnh)", 250, 10, 3),
                ("Thực hiện nhào lộn Backflip / 360 (+300 Xu, +15 Gem, +4 Mảnh)", 300, 15, 4)
            };
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                RectTransform qc = BMXModernUITheme.CreateCard($"Quest_{i}", rt, new Vector2(0f, 445f - i * 145f), new Vector2(990f, 124f), BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle);
                BMXModernUITheme.CreateText("QT", qc, quests[i].qTitle, 23, TextAnchor.MiddleLeft, Color.white, new Vector2(-125f, 0f), new Vector2(680f, 76f));
                Button qb = BMXModernUITheme.CreateModernButton($"QBtn_{i}", qc, new Vector2(350f, 0f), new Vector2(225f, 72f), BMXModernUITheme.AccentEmerald, Color.clear, "NHẬN QUÀ", 23, () =>
                {
                    if (BMXMetaProgress.ClaimDailyQuest(idx, quests[idx].c, quests[idx].g, quests[idx].p, out string msg))
                        ShowLootPopup("NHIỆM VỤ HOÀN THÀNH!", msg);
                    else ShowToast(msg, BMXModernUITheme.TextSecondary);
                }, pill: true);
                _questBtnTexts[i] = qb.GetComponentInChildren<Text>();
            }

            // Season Pass Tiers
            BMXModernUITheme.CreateText("P_Hdr", rt, "MỐC THƯỞNG SEASON PASS (FREE & VIP)", 24, TextAnchor.MiddleLeft, BMXModernUITheme.AccentCyan, new Vector2(0f, 180f), new Vector2(980f, 36f));
            _passBtnTexts = new Text[3];
            (int req, string title, int c, int g, int p, int r)[] passTiers =
            {
                (500, "Bậc 1 (500 Cúp) • +400 Xu + 10 Gem + 4 Mảnh", 400, 10, 4, 0),
                (1000, "Bậc 2 (1,000 Cúp) • +800 Xu + 20 Gem + 1 ★ Hiếm", 800, 20, 6, 1),
                (1500, "Bậc 3 (1,500 Cúp) • +1,500 Xu + 40 Gem + 3 ★ Hiếm", 1500, 40, 10, 3)
            };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                RectTransform pc = BMXModernUITheme.CreateCard($"Pass_{i}", rt, new Vector2(0f, 65f - i * 165f), new Vector2(990f, 140f), BMXModernUITheme.CardSurface, i == 2 ? BMXModernUITheme.AccentPink : BMXModernUITheme.AccentBlue);
                BMXModernUITheme.CreateText("PT", pc, passTiers[i].title, 24, TextAnchor.MiddleLeft, Color.white, new Vector2(-125f, 0f), new Vector2(680f, 76f));
                Button pb = BMXModernUITheme.CreateModernButton($"PBtn_{i}", pc, new Vector2(350f, 0f), new Vector2(225f, 76f), BMXModernUITheme.AccentBlue, Color.clear, "NHẬN", 23, () =>
                {
                    if (BMXMetaProgress.ClaimPassMilestone(idx, passTiers[idx].req, passTiers[idx].c, passTiers[idx].g, passTiers[idx].p, passTiers[idx].r, out string msg))
                        ShowLootPopup("SEASON PASS", msg);
                    else ShowToast(msg, BMXModernUITheme.AccentAmber);
                }, pill: true);
                _passBtnTexts[i] = pb.GetComponentInChildren<Text>();
            }
        }

        private void BuildBottomNavBar(RectTransform root)
        {
            RectTransform nav = BMXModernUITheme.CreateCard("BottomNavBar", root, new Vector2(0f, 88f), new Vector2(1010f, 134f),
                BMXModernUITheme.NavBarBg, BMXModernUITheme.BorderSubtle, anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0.5f));
            _bottomNavRoot = nav.gameObject;

            string[] labels = { "Shop", "Garage", "Đua", "Giải đấu", "Pass" };
            HubScreen[] targets = { HubScreen.Shop, HubScreen.GarageUpgrade, HubScreen.Home, HubScreen.League, HubScreen.PassQuests };
            _navBtnBgs = new Image[5];

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                float x = -392f + i * 196f;
                Button b = BMXModernUITheme.CreateModernButton($"Nav_{labels[i]}", nav, new Vector2(x, 0f), new Vector2(180f, 96f),
                    new Color(0.10f, 0.14f, 0.24f, 0.92f), Color.clear, labels[i], 26, () => SwitchScreen(targets[idx]));
                _navBtnBgs[i] = b.GetComponent<Image>();

                if (i == 1) _navGarageRedDot = BMXModernUITheme.CreateRedDot(b.GetComponent<RectTransform>(), new Vector2(-10f, -10f), "1");
                if (i == 4) _navPassRedDot = BMXModernUITheme.CreateRedDot(b.GetComponent<RectTransform>(), new Vector2(-10f, -10f), "!");
            }
        }

        private void BuildLootPopup(RectTransform root)
        {
            _popupOverlay = CreateFullScreenLayer("PopupOverlay", root);
            RectTransform rt = _popupOverlay.GetComponent<RectTransform>();
            Image dim = _popupOverlay.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.78f);

            RectTransform box = BMXModernUITheme.CreateCard("LootModal", rt, Vector2.zero, new Vector2(860f, 520f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.AccentAmber);
            _popupTitle = BMXModernUITheme.CreateText("PT", box, "MỞ RƯƠNG!", 40, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, new Vector2(0f, 155f), new Vector2(780f, 64f));
            _popupBody = BMXModernUITheme.CreateText("PB", box, "", 30, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 18f), new Vector2(780f, 160f));
            BMXModernUITheme.CreateModernButton("CloseLoot", box, new Vector2(0f, -155f), new Vector2(440f, 96f),
                BMXModernUITheme.AccentEmerald, Color.white, "TUYỆT VỜI!", 32, () => _popupOverlay.SetActive(false), pill: true);

            _popupOverlay.SetActive(false);
        }

        private static GameObject CreateFullScreenLayer(string name, RectTransform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindAnyObjectByType<EventSystem>();
            InputSystemUIInputModule uiMod;
            if (existing == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                uiMod = es.AddComponent<InputSystemUIInputModule>();
            }
            else
            {
                uiMod = existing.GetComponent<InputSystemUIInputModule>();
                if (uiMod == null)
                {
                    StandaloneInputModule legacy = existing.GetComponent<StandaloneInputModule>();
                    if (legacy != null) Destroy(legacy);
                    uiMod = existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }
            }
            if (uiMod != null && uiMod.actionsAsset == null) uiMod.AssignDefaultActions();
        }
    }
}
