using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BikeRun
{
    public enum HomeHubTab
    {
        Race = 0,
        Garage = 1,
        Bikes = 2,
        Rider = 3
    }

    /// <summary>
    /// Full Motorsport Arcade Mobile Racing Game UI (Asphalt 9 / NFS No Limits / Brawl Stars grade):
    /// - Chamfered 45-degree Woven Carbon-Fiber & Anodized Metal Frames (zero flat CSS/App cards!).
    /// - Angled 3D Metallic-Neon Motorsport Buttons with diagonal speed chevrons, extruded lower chassis & animated specular sheen sweep!
    /// - Skewed Checkered-Flag Championship Ribbons & Slanted 16-degree Parallelogram RPM Power Pips!
    /// - 22 Full-Color Multi-Layered Shaded Motorsport Icons (3D Gold Star Coin, Faceted 3D Gold Star, Pro BMX/Aero Bike,
    ///   Full-Face Iridium Helmet, Chrome Wrench, Aero Frame, 5-Spoke Tire & Brembo Caliper, Gold Chainring, NOS Bottle, Trophy, Crown!).
    /// - Real 240-degree Radial Sweeping Tachometer Speedometer + 360-degree Radial Ring NOS Turbine Slam Trigger!
    /// </summary>
    public class BikeRunUI : MonoBehaviour
    {
        private BikeRunGameManager _gm;
        private Font _fontDisplay;
        private Font _fontBody;

        // 9-Sliced Chamfered Carbon-Fiber, Smoked-Glass Dock & Stage Medallion Frames
        private Sprite _panelCarbonCyan, _panelCarbonGold, _panelCarbonRed, _panelCarbonSteel;
        private Sprite _pillCurrencyDark;
        private Sprite _dockCyan, _dockAmber, _dockRose, _dockEmerald;
        private Sprite _stageCardActive, _stageCardUnlocked, _stageCardLocked, _stageCardBoss, _stageCardBossActive;

        // 9-Sliced Skewed Checkered Championship Ribbons
        private Sprite _ribbonGreen, _ribbonBlue, _ribbonRed, _ribbonGold;

        // 9-Sliced Chamfered Motorsport 3D Buttons (Rect, Square, Round Turbine)
        private Sprite _rectGreen, _rectBlue, _rectYellow, _rectRed, _rectGrey;
        private Sprite _sqGreen, _sqBlue, _sqYellow, _sqRed, _sqGrey;
        private Sprite _rndGreen, _rndBlue, _rndYellow, _rndRed, _rndGrey;

        // Radial Tachometer Gauges, Slanted RPM Pip, Specular Sheen & Grounding Vignette
        private Sprite _speedoDialBg, _speedoArcFill;
        private Sprite _nitroRingTrack, _nitroRingFill;
        private Sprite _pipSlantSprite, _sheenSweepSprite, _vignetteBottomSprite;

        // 29 Full-Color Shaded Motorsport, Upgrade & Tutorial Icons
        private Sprite _icStarFull, _icStarEmpty, _icCoin, _icCrown, _icWrench, _icGear;
        private Sprite _icFrame, _icDrivetrain, _icNitroCan, _icMagnet;
        private Sprite _icBike, _icRider, _icShield, _icBolt, _icTrophy, _icFlag;
        private Sprite _icAudioOn, _icAudioOff, _icLock, _icLeft, _icRight, _icHome, _icClose;
        private Sprite _icBlueprint, _icChip, _icEmp, _icSonic, _icHammerThrow, _icCryoBomb, _icSuspension, _icBrakes, _icTires, _icHelp;
        private Sprite _icSettings, _icPause, _icLanguage;
        private Sprite _icPower, _icChest, _icChestReady, _icMoto3D, _icStopwatch, _icReplay;
        private Sprite _spLaunchTachArch, _spLaunchArcMask, _spLaunchNeedle;
        private Sprite _spF1LightOff, _spF1LightRed, _spF1LightGreen;
        private Sprite _icHandPointer, _spTouchRipple, _spTutorialFocusFrame, _spBadgeNotify;

        private Sprite _fallbackSprite;
        private Sprite _circleSprite;

        private CanvasScaler _canvasScaler;
        private RectTransform _safeViewportRoot;

        private HomeHubTab _activeTab = HomeHubTab.Race;

        // Root screens
        private GameObject _homePanel;
        private GameObject _hudPanel;
        private GameObject _resultPanel;

        // Persistent Top Game Currency Bar
        private Text _homePrText;
        private Text _homeStarsText;
        private Text _homeBlueprintsText;
        private Text _homeCoinsText;
        private Image _homeMuteBtnImg;
        private Image _homeMuteIcon;

        // Main Open 3D Lobby Overlay
        private GameObject _lobbyMainOverlay;
        private Text _chapterTitleText;
        private Image[] _stageNodeImgs = new Image[4];
        private BikeRunButtonJuice[] _stageNodeJuices = new BikeRunButtonJuice[4];
        private Text[] _stageNodeNumTexts = new Text[4];
        private Text[] _stageNodeModeTexts = new Text[4];
        private Image[,] _stageNodeStarImgs = new Image[4, 3];
        private GameObject[] _stageNodeLocks = new GameObject[4];
        private RectTransform _upgradeReadyDotRect;
        private GameObject _upgradeReadyDot;

        // Right Floating League, Bounty Contract, Victory Chest & Equipped Machine Stack
        private Text _cupTierSubText;
        private Text _leagueTitleTxt;
        private Text _bountyDescTxt;
        private Text _bountyRewardTxt;
        private Image _victoryChestBtnImg;
        private Image _victoryChestIconImg;
        private Image[] _victoryChestPips = new Image[5];
        private BikeRunButtonJuice _victoryChestJuice;
        private Text _victoryChestTitleTxt;
        private Text _victoryChestSubTxt;
        private Image _equippedRideIconImg;
        private Text _equippedRideNameTxt;
        private Text _equippedRideClassTxt;

        // Bottom Readiness Plaque & Giant Launch CTA
        private Image _prRibbonBg;
        private Text _prStatusText;
        private Text _modeSubText;
        private Image _raceBtnImg;
        private Image _raceBtnIcon;
        private Text _raceBtnText;
        private RectTransform _raceSheenRect;

        // Contextual Motorsport Drawers (Tuning / Bikes / Rider)
        private GameObject _drawerTopBackRow;
        private Image _drawerHeaderRibbon;
        private Text _drawerHeaderTitle;
        private GameObject _tabGaragePanel;
        private GameObject _tabBikesPanel;
        private GameObject _tabRiderPanel;

        // TUNING Drawer (Star Evolution 1-5★ + 3 Sub-Tabs: 6 PARTS / 12 CHIPS / 6 ARSENAL!)
        private int _garageSubTab; // 0 = 6 Parts, 1 = 12 Chips (3 Slots), 2 = 6 Arsenal Weapons/Items
        private Image[] _garageSubTabBtnImgs = new Image[3];
        private GameObject _garageSubPartsRoot;
        private GameObject _garageSubChipsRoot;
        private GameObject _garageSubArsenalRoot;

        private Image[] _evoStarImgs = new Image[5];
        private Text _evoBikeTitleTxt;
        private Text _evoPerkPreviewTxt;
        private Image _evoActionBtnImg;
        private Text _evoActionBtnTxt;

        private Image[] _framePips = new Image[10];
        private Image[] _tiresPips = new Image[10];
        private Image[] _drivePips = new Image[10];
        private Image[] _nitroPips = new Image[10];
        private Image[] _suspPips  = new Image[10];
        private Image[] _brakePips = new Image[10];
        private Text _frameLvTxt, _tiresLvTxt, _driveLvTxt, _nitroLvTxt, _suspLvTxt, _brakeLvTxt;
        private Text _frameCostTxt, _tiresCostTxt, _driveCostTxt, _nitroCostTxt, _suspCostTxt, _brakeCostTxt;
        private Image _frameBtnImg, _tiresBtnImg, _driveBtnImg, _nitroBtnImg, _suspBtnImg, _brakeBtnImg;

        private int _previewModIdx;
        private int _selectedModSlot;
        private Image[] _modSlotBtnImgs = new Image[3];
        private Text[] _modSlotTxts = new Text[3];
        private Image[] _chipGridCardImgs = new Image[12];
        private Text[] _chipGridNameTxts = new Text[12];
        private Text[] _chipGridStateTxts = new Text[12];
        private Text _modInspectNameTxt;
        private Text _modInspectDescTxt;
        private Image _modUpgradeBtnImg;
        private Text _modUpgradeBtnTxt;
        private Image _modEquipBtnImg;
        private Text _modEquipBtnTxt;

        private Image[,] _arsenalPips = new Image[6, 5];
        private Text[] _arsenalTitleTxts = new Text[6];
        private Text[] _arsenalLvTxts = new Text[6];
        private Text[] _arsenalDescTxts = new Text[6];
        private Text[] _arsenalCostTxts = new Text[6];
        private Image[] _arsenalBtnImgs = new Image[6];

        // Interactive New-Player Tutorial Coach + 4-Page Vietnamese Handbook Modal
        private RectTransform _dockTuningRect;
        private RectTransform _giantRaceBtnRect;
        private GameObject _tutorialCoachGo;
        private RectTransform _tutorialCoachRect;
        private CanvasGroup _tutorialCoachGroup;
        private Text _tutorialCoachTitleTxt;
        private Text _tutorialCoachBodyTxt;
        private GameObject _tutorialSkipBtnGo;
        private GameObject _tutorialPulseRingGo;
        private Image _tutorialPulseRingImg;
        private RectTransform _tutorialPulseRingRect;
        private GameObject _tutorialHalfZoneSpotlightGo;
        private Image _tutorialHalfZoneSpotlightImg;
        private Image _tutorialHalfZoneBorderImg;
        private RectTransform _tutorialHalfZoneSpotlightRect;

        // Animated Pointing-Hand Tutorial Rig (Tap / Hold / Slide / Flick + Touch Ripple + Floating Action Tag!)
        private GameObject _tutorialGestureRootGo;
        private RectTransform _tutorialGestureRootRect;
        private GameObject _tutorialSwipeTrackGo;
        private Image _tutorialTouchRippleImg;
        private RectTransform _tutorialTouchRippleRect;
        private Image _tutorialHandImg;
        private RectTransform _tutorialHandRect;
        private RectTransform _tutorialFingerTagRect;
        private Text _tutorialFingerTagTxt;

        private GameObject _handbookModalGo;
        private int _handbookPageIdx;
        private Text _hbHeaderTitleTxt;
        private Text _hbSubHeaderTxt;
        private Text[] _hbBulletTitles = new Text[4];
        private Text[] _hbBulletBodies = new Text[4];
        private Text _hbPageIndicatorTxt;

        // Dedicated Settings & Mid-Race Pause Screen
        private GameObject _settingsModalGo;
        private Image _settingsHeaderRibbonImg;
        private Image _settingsHeaderIconImg;
        private Text _settingsHeaderTitleTxt;
        private Text _setLangSubTxt;
        private Text _setLangValTxt;
        private Text _setSfxSubTxt;
        private Image[] _setSfxPips = new Image[5];
        private Text _setAmbSubTxt;
        private Image[] _setAmbPips = new Image[5];
        private Text _setSteerSubTxt;
        private Text _setSteerValTxt;
        private Text _setGfxSubTxt;
        private Text _setGfxValTxt;
        private Text _setShakeSubTxt;
        private Image _setShakeBtnImg;
        private Text _setShakeBtnTxt;
        private Text _setGuideSubTxt;
        private Image _setGuideBtnImg;
        private Text _setGuideBtnTxt;
        private GameObject _settingsLobbyFooterGo;
        private GameObject _settingsRaceFooterGo;
        private Text _setRaceStatusTxt;
        private Image _setResetBtnImg;
        private Text _setResetBtnTxt;
        private float _resetConfirmTimer;

        // BIKES 3D Turntable Showroom
        private int _previewBikeIdx;
        private Text _bikeNameText;
        private Text _bikeClassTierText;
        private Text _bikePerkText;
        private Image[] _spdPips = new Image[8];
        private Image[] _accPips = new Image[8];
        private Image[] _grpPips = new Image[8];
        private Image[] _ntrPips = new Image[8];
        private Image _bikeActionImg;
        private Text _bikeActionText;

        // RIDER Gear Wardrobe
        private int _prevHelmet, _prevVisor, _prevPack, _prevJersey;
        private Text _riderCharText;
        private Text _helmetValText, _helmetBtnText; private Image _helmetBtnImg;
        private Text _visorValText, _visorBtnText;   private Image _visorBtnImg;
        private Text _packValText, _packBtnText;     private Image _packBtnImg;
        private Text _jerseyValText, _jerseyBtnText; private Image _jerseyBtnImg;

        // MOTORSPORT / ASPHALT 9 FLAT MINIMALIST RACING HUD
        private Sprite _a9FlatGlassSprite;
        private Image _hudRankPlaqueImg;
        private Image _hudRankAccentBar;
        private Text _hudRankBigText;
        private Text _hudRankTotalText;
        private Text _hudGapText;
        private Text _hudCoinsText;
        private RectTransform _hudCoinPill;
        private Image _hudMuteBtnImg;
        private Image _hudMuteIcon;
        private Text _hudLevelLabel;
        private Image _hudProgressEndIcon;
        private RectTransform _progressFill;
        private RectTransform _playerDot;
        private RectTransform[] _rivalDots;
        private readonly float[] _hudRivalDots01 = new float[7];
        private readonly bool[] _hudRivalAlive = new bool[7];

        // Asphalt 9 Top-Center Horizontal Segmented Nitro Bar + Frameless Digital KM/H
        private Text _hudSpeedNumText;
        private Text _hudSpeedUnitText;
        private Image _a9TopNitroFillImg;
        private Image _a9TopNitroGlowBar;

        // Asphalt 9 Split-Screen Minimalist Translucent Touch Zone Strips & Edge Pulses (Auto-Drive ON)
        private GameObject _a9SplitZonesRootGo;
        private Image _a9LeftZoneBgImg;
        private Image _a9LeftZoneBarImg;
        private Image _a9LeftZoneIconImg;
        private Text _a9LeftZoneTitleTxt;
        private Text _a9LeftZoneSubTxt;
        private Image _a9LeftEdgePulseImg;

        private Image _a9RightZoneBgImg;
        private Image _a9RightZoneBarImg;
        private Image _a9RightZoneIconImg;
        private Text _a9RightZoneTitleTxt;
        private Text _a9RightZoneSubTxt;
        private Image _a9RightEdgePulseImg;

        // Manual-Mode Fallback Nitro Button (only visible if user toggles Manual 1-Thumb in Settings)
        private GameObject _manualNitroBtnClusterGo;
        private Image _nitroRadialFillImg;
        private Button _nitroFireBtn;
        private Image _nitroFireImg;
        private Image _nitroCenterIcon;
        private Text _nitroFireText;
        private BikeRunButtonJuice _nitroBtnJuice;

        // Always-Visible Flat Smoked-Glass Asphalt-9 [ATK] Trigger (Fires Weapon OR Unleashes 360° Spin Knockdown!)
        private GameObject _tacticalWeaponGo;
        private Button _tacticalWeaponBtn;
        private BikeRunButtonJuice _tacticalWeaponJuice;
        private Image _tacticalWeaponBg;
        private Image _tacticalWeaponAccentBar;
        private Image _tacticalWeaponIcon;
        private Text _tacticalWeaponTxt;
        private Text _tacticalWeaponSubTxt;

        // Skewed Checkered Event Ribbons & Callouts
        private GameObject _draftBadgeGo;
        private GameObject _finalSprintBannerGo;
        private GameObject _modeTimerGo;
        private Image _modeTimerBg;
        private Text _modeTimerText;
        private GameObject _feverBadgeGo;
        private Image _feverBadgeBg;
        private Text _feverBadgeText;
        private GameObject _powerupBadgeGo;
        private Image _powerupBadgeBg;
        private Image _powerupBadgeIcon;
        private Text _powerupBadgeText;
        private GameObject _bossBarGo;
        private Text _bossBarTitle;
        private RectTransform _bossHpFillRect;
        private GameObject _rearRadarGo;
        private Image _rearRadarBg;
        private Text _rearRadarText;

        private Text _calloutText;
        private CanvasGroup _calloutGroup;
        private RectTransform _calloutRect;
        private Text _hintText;
        private CanvasGroup _hintGroup;
        private float _calloutTimer;
        private float _hintTimer;
        private float _coinPulse;
        private float _resultAnimTime;
        private int _resultEarnedStars;

        private GameObject _thumbSteerRoot;
        private RectTransform _thumbKnobRect;

        // Interactive Curved 180-Deg Motorsport Countdown Launch Tachometer & F1 Start Lights!
        private GameObject _rocketStartGo;
        private Image[] _rocketF1LightImgs = new Image[3];
        private Image _rocketSweetArcImg;
        private Image _rocketRedArcImg;
        private Image _rocketLiveArcImg;
        private RectTransform _rocketNeedleRect;
        private Image _rocketNeedleImg;
        private Text _rocketRpmNumTxt;
        private Image _rocketPromptPillImg;
        private Text _rocketPromptTxt;

        // 3D FINISH-LINE TELEMETRY & CHAMPIONSHIP PODIUM SCREEN
        private Image _resCardImg;
        private Image _resHeaderRibbon;
        private Image _resHeaderIcon;
        private Text _resRankBadgeTxt;
        private Text _resRankTitle;
        private Sprite _starburstHaloSprite;
        private Sprite _starArchCrestSprite;
        private GameObject _resStarCrestBackdropGo;
        private Image[] _resStarHaloImgs = new Image[3];
        private RectTransform[] _resStarHaloRects = new RectTransform[3];
        private Image[] _resStarImgs = new Image[3];
        private RectTransform[] _resStarRects = new RectTransform[3];
        private Text _resSubtitle;
        private Image[] _resObjStarImgs = new Image[3];
        private Image[] _resObjCardImgs = new Image[3];
        private Text[] _resObjTexts = new Text[3];
        private Text _resTimeText;
        private Text _resTakedownsText;
        private Text _resComboText;
        private Text _resPrStatText;
        private Image _resPrBikeIcon;
        private Text _resCoinsText;
        private Text _resBlueprintsText;
        private Text _resBpSubText;
        private Text _resTrophiesText;
        private Text _resLeagueProgTxt;
        private Image _resChestProgIcon;
        private Text _resChestProgTxt;
        private Image[] _resChestPips = new Image[5];
        private Button _resUpgradeJumpBtn;
        private Image _resUpgradeJumpIcon;
        private Text _resUpgradeJumpText;
        private Button _resDoubleBtn;
        private Image _resDoubleImg;
        private Text _resDoubleText;
        private Button _resPrimaryBtn;
        private Image _resPrimaryImg;
        private Text _resPrimaryText;
        private RectTransform _podiumNextSheenRect;

        // High-Contrast Motorsport Palette
        private static readonly Color ColCyanNeon    = new Color(0.16f, 0.92f, 1.00f, 1f);
        private static readonly Color ColGold        = new Color(1.00f, 0.82f, 0.18f, 1f);
        private static readonly Color ColEmerald     = new Color(0.20f, 0.96f, 0.48f, 1f);
        private static readonly Color ColFlame       = new Color(1.00f, 0.32f, 0.18f, 1f);
        private static readonly Color ColPurple      = new Color(0.74f, 0.36f, 1.00f, 1f);
        private static readonly Color ColSteelText   = new Color(0.76f, 0.86f, 0.98f, 1f);
        private static readonly Color ColPipOff      = new Color(0.14f, 0.20f, 0.32f, 0.88f);
        private static readonly Color ColOutlineDark = new Color(0.02f, 0.04f, 0.09f, 0.98f);

        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        public void Initialize(BikeRunGameManager gm)
        {
            _gm = gm;
            BikeRunLocalization.OnLanguageChanged -= OnLanguageChangedHandler;
            BikeRunLocalization.OnLanguageChanged += OnLanguageChangedHandler;
            SyncPreviewsFromSaved();
            EnsureEventSystem();
            LoadGameFontAndSprites();
            BuildCanvasHierarchy();
        }

        private void OnDestroy()
        {
            BikeRunLocalization.OnLanguageChanged -= OnLanguageChangedHandler;
        }

        private void OnLanguageChangedHandler()
        {
            if (_gm != null)
                _gm.RefreshCurrentLanguageData();

            if (_activeTab == HomeHubTab.Garage && _drawerHeaderTitle != null)
                _drawerHeaderTitle.text = BikeRunLocalization.Tr("XƯỞNG ĐỘ XE", "TUNING GARAGE");
            else if (_activeTab == HomeHubTab.Bikes && _drawerHeaderTitle != null)
                _drawerHeaderTitle.text = BikeRunLocalization.Tr("KHO CHIẾN XA", "BIKE SHOWROOM");
            else if (_activeTab == HomeHubTab.Rider && _drawerHeaderTitle != null)
                _drawerHeaderTitle.text = BikeRunLocalization.Tr("TRANG PHỤC ĐUA", "RIDER STYLE");

            if (_homePanel != null && _homePanel.activeSelf)
                RefreshHome();

            if (_hudPanel != null && _hudPanel.activeSelf && _gm != null)
            {
                if (_hudLevelLabel != null) _hudLevelLabel.text = _gm.CurrentLevelData.Title;
                UpdateRacingHud();
            }

            if (_resultPanel != null && _resultPanel.activeSelf && _gm != null)
                RefreshResultPanel(_gm.LastResult);

            if (_handbookModalGo != null && _handbookModalGo.activeSelf)
                RefreshHandbookModal();

            if (_settingsModalGo != null && _settingsModalGo.activeSelf)
                RefreshSettingsModal();
        }

        private void SyncPreviewsFromSaved()
        {
            _previewBikeIdx = BikeRunProgression.SelectedBikeIndex;
            _prevHelmet = BikeRunProgression.SelectedHelmetIndex;
            _prevVisor = BikeRunProgression.SelectedVisorIndex;
            _prevPack = BikeRunProgression.SelectedBackpackIndex;
            _prevJersey = BikeRunProgression.SelectedJerseyIndex;
        }

        private void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var old = es.GetComponent<StandaloneInputModule>();
                if (old != null) Destroy(old);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void LoadGameFontAndSprites()
        {
            _fontDisplay = Resources.Load<Font>("Fonts/Kanit-ExtraBold");
            _fontBody    = Resources.Load<Font>("Fonts/BeVietnamPro-Bold");
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fallback == null) fallback = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Roboto", "Arial" }, 34);
            if (_fontDisplay == null) _fontDisplay = _fontBody != null ? _fontBody : fallback;
            if (_fontBody == null) _fontBody = _fontDisplay != null ? _fontDisplay : fallback;

            _fallbackSprite = CreateRoundedSprite(64, 16);
            _circleSprite = CreateRoundedSprite(64, 32);

            Vector4 panelBorder  = new Vector4(42, 42, 42, 42);
            Vector4 steelBorder  = new Vector4(36, 36, 36, 36);
            Vector4 pillBorder   = new Vector4(32, 24, 32, 24);
            Vector4 card28Border = new Vector4(28, 28, 28, 28);
            Vector4 ribbonBorder = new Vector4(64, 32, 64, 32);
            Vector4 rectBorder   = new Vector4(44, 38, 44, 34);
            Vector4 sqBorder     = new Vector4(36, 36, 36, 32);

            // Smoked-Glass & Anodized Metal Frames
            _panelCarbonCyan  = LoadResSprite("GameUI/panel_carbon_cyan", panelBorder);
            _panelCarbonGold  = LoadResSprite("GameUI/panel_carbon_gold", panelBorder);
            _panelCarbonRed   = LoadResSprite("GameUI/panel_carbon_red", panelBorder);
            _panelCarbonSteel = LoadResSprite("GameUI/panel_carbon_steel", steelBorder);
            _pillCurrencyDark = LoadResSprite("GameUI/pill_currency_dark", pillBorder);

            _dockCyan    = LoadResSprite("GameUI/dock_card_cyan", card28Border);
            _dockAmber   = LoadResSprite("GameUI/dock_card_amber", card28Border);
            _dockRose    = LoadResSprite("GameUI/dock_card_rose", card28Border);
            _dockEmerald = LoadResSprite("GameUI/dock_card_emerald", card28Border);

            _stageCardActive     = LoadResSprite("GameUI/stage_card_active", card28Border);
            _stageCardUnlocked   = LoadResSprite("GameUI/stage_card_unlocked", card28Border);
            _stageCardLocked     = LoadResSprite("GameUI/stage_card_locked", card28Border);
            _stageCardBoss       = LoadResSprite("GameUI/stage_card_boss", card28Border);
            _stageCardBossActive = LoadResSprite("GameUI/stage_card_boss_active", card28Border);

            // Skewed Checkered Championship Ribbons
            _ribbonGreen = LoadResSprite("GameUI/ribbon_champ_green", ribbonBorder);
            _ribbonBlue  = LoadResSprite("GameUI/ribbon_champ_blue", ribbonBorder);
            _ribbonRed   = LoadResSprite("GameUI/ribbon_champ_red", ribbonBorder);
            _ribbonGold  = LoadResSprite("GameUI/ribbon_champ_gold", ribbonBorder);

            // Chamfered Motorsport Buttons
            _rectGreen  = LoadResSprite("GameUI/btn_rectangle_green", rectBorder);
            _rectBlue   = LoadResSprite("GameUI/btn_rectangle_blue", rectBorder);
            _rectYellow = LoadResSprite("GameUI/btn_rectangle_yellow", rectBorder);
            _rectRed    = LoadResSprite("GameUI/btn_rectangle_red", rectBorder);
            _rectGrey   = LoadResSprite("GameUI/btn_rectangle_grey", rectBorder);

            _sqGreen  = LoadResSprite("GameUI/btn_square_green", sqBorder);
            _sqBlue   = LoadResSprite("GameUI/btn_square_blue", sqBorder);
            _sqYellow = LoadResSprite("GameUI/btn_square_yellow", sqBorder);
            _sqRed    = LoadResSprite("GameUI/btn_square_red", sqBorder);
            _sqGrey   = LoadResSprite("GameUI/btn_square_grey", sqBorder);

            _rndGreen  = LoadResSprite("GameUI/btn_round_green", Vector4.zero);
            _rndBlue   = LoadResSprite("GameUI/btn_round_blue", Vector4.zero);
            _rndYellow = LoadResSprite("GameUI/btn_round_yellow", Vector4.zero);
            _rndRed    = LoadResSprite("GameUI/btn_round_red", Vector4.zero);
            _rndGrey   = LoadResSprite("GameUI/btn_round_grey", Vector4.zero);

            // Radial Gauges, Slanted Pip, Specular Sheen & Vignette
            _speedoDialBg         = LoadResSprite("GameUI/speedo_dial_bg", Vector4.zero);
            _speedoArcFill        = LoadResSprite("GameUI/speedo_arc_fill", Vector4.zero);
            _nitroRingTrack       = LoadResSprite("GameUI/nitro_ring_track", Vector4.zero);
            _nitroRingFill        = LoadResSprite("GameUI/nitro_ring_fill", Vector4.zero);
            _pipSlantSprite       = LoadResSprite("GameUI/pip_slant", Vector4.zero);
            _sheenSweepSprite     = LoadResSprite("GameUI/sheen_sweep", Vector4.zero);
            _vignetteBottomSprite = LoadResSprite("GameUI/vignette_bottom", Vector4.zero);

            // 22 Full-Color Shaded Motorsport Icons
            _icStarFull   = LoadResSprite("GameUI/icon_star_full", Vector4.zero);
            _icStarEmpty  = LoadResSprite("GameUI/icon_star_empty", Vector4.zero);
            _icCoin       = LoadResSprite("GameUI/icon_coin", Vector4.zero);
            _icCrown      = LoadResSprite("GameUI/icon_crown", Vector4.zero);
            _icWrench     = LoadResSprite("GameUI/icon_wrench", Vector4.zero);
            _icGear       = LoadResSprite("GameUI/icon_gear", Vector4.zero);
            _icFrame      = LoadResSprite("GameUI/icon_frame", Vector4.zero);
            _icDrivetrain = LoadResSprite("GameUI/icon_drivetrain", Vector4.zero);
            _icNitroCan   = LoadResSprite("GameUI/icon_nitro_can", Vector4.zero);
            _icMagnet     = LoadResSprite("GameUI/icon_magnet", Vector4.zero);
            _icBike       = LoadResSprite("GameUI/icon_bike", Vector4.zero);
            _icRider      = LoadResSprite("GameUI/icon_rider", Vector4.zero);
            _icShield     = LoadResSprite("GameUI/icon_shield", Vector4.zero);
            _icBolt       = LoadResSprite("GameUI/icon_bolt", Vector4.zero);
            _icTrophy     = LoadResSprite("GameUI/icon_trophy", Vector4.zero);
            _icFlag       = LoadResSprite("GameUI/icon_flag", Vector4.zero);
            _icAudioOn    = LoadResSprite("GameUI/icon_audio_on", Vector4.zero);
            _icAudioOff   = LoadResSprite("GameUI/icon_audio_off", Vector4.zero);
            _icLock       = LoadResSprite("GameUI/icon_lock", Vector4.zero);
            _icLeft       = LoadResSprite("GameUI/icon_left", Vector4.zero);
            _icRight      = LoadResSprite("GameUI/icon_right", Vector4.zero);
            _icHome       = LoadResSprite("GameUI/icon_home", Vector4.zero);
            _icClose      = LoadResSprite("GameUI/icon_close", Vector4.zero);
            _icBlueprint  = LoadResSprite("GameUI/icon_blueprint", Vector4.zero);
            _icChip       = LoadResSprite("GameUI/icon_chip", Vector4.zero);
            _icEmp         = LoadResSprite("GameUI/icon_emp", Vector4.zero);
            _icSonic       = LoadResSprite("GameUI/icon_sonic", Vector4.zero);
            _icHammerThrow = LoadResSprite("GameUI/icon_hammer_throw", Vector4.zero);
            _icCryoBomb    = LoadResSprite("GameUI/icon_cryo_bomb", Vector4.zero);
            _icSuspension  = LoadResSprite("GameUI/icon_suspension", Vector4.zero);
            _icBrakes     = LoadResSprite("GameUI/icon_brakes", Vector4.zero);
            _icTires      = LoadResSprite("GameUI/icon_tires", Vector4.zero);
            _icHelp       = LoadResSprite("GameUI/icon_help", Vector4.zero);
            _icSettings   = LoadResSprite("GameUI/icon_settings", Vector4.zero);
            _icPause      = LoadResSprite("GameUI/icon_pause", Vector4.zero);
            _icLanguage   = LoadResSprite("GameUI/icon_language", Vector4.zero);
            _icPower      = LoadResSprite("GameUI/icon_power", Vector4.zero);
            _icChest      = LoadResSprite("GameUI/icon_chest", Vector4.zero);
            _icChestReady = LoadResSprite("GameUI/icon_chest_ready", Vector4.zero);
            _icMoto3D     = LoadResSprite("GameUI/icon_moto_3d", Vector4.zero);
            _icStopwatch  = LoadResSprite("GameUI/icon_stopwatch", Vector4.zero);
            _icReplay     = LoadResSprite("GameUI/icon_replay", Vector4.zero);
            _spLaunchTachArch = LoadResSprite("GameUI/launch_tach_arch", Vector4.zero);
            _spLaunchArcMask  = LoadResSprite("GameUI/launch_tach_arc_mask", Vector4.zero);
            _spLaunchNeedle   = LoadResSprite("GameUI/launch_tach_needle", Vector4.zero);
            _spF1LightOff     = LoadResSprite("GameUI/f1_light_off", Vector4.zero);
            _spF1LightRed     = LoadResSprite("GameUI/f1_light_red", Vector4.zero);
            _spF1LightGreen   = LoadResSprite("GameUI/f1_light_green", Vector4.zero);
            _icHandPointer = LoadResSprite("GameUI/icon_hand_pointer", Vector4.zero);
            _spTouchRipple = LoadResSprite("GameUI/touch_ripple", Vector4.zero);
            _spTutorialFocusFrame = LoadResSprite("GameUI/tutorial_focus_frame", new Vector4(36f, 36f, 36f, 36f));
            _spBadgeNotify = LoadResSprite("GameUI/badge_notify", Vector4.zero);
        }

        private Sprite LoadResSprite(string resPath, Vector4 border)
        {
            if (_spriteCache.TryGetValue(resPath, out Sprite cached) && cached != null)
                return cached;

            Sprite sp = Resources.Load<Sprite>(resPath);
            if (sp != null && (sp.border - border).sqrMagnitude < 0.5f)
            {
                _spriteCache[resPath] = sp;
                return sp;
            }

            Texture2D tex = Resources.Load<Texture2D>(resPath);
            if (tex != null)
            {
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                _spriteCache[resPath] = sp;
                return sp;
            }
            return _fallbackSprite;
        }

        private void BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject("BikeRun_GameCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            _canvasScaler = canvasGo.AddComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.referenceResolution = new Vector2(1080f, 1920f);
            _canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Safe Portrait Viewport Root: guarantees virtual space >= 1080 x 1920 across 9:16, 20:9, 4:3, 16:9 & Editor Free Aspect!
            var safeGo = CreateRect("SafePortraitViewport", canvasGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 0f));
            _safeViewportRoot = safeGo.GetComponent<RectTransform>();
            SyncResponsiveCanvasLayout();

            BuildHomeLobbyAndDrawers(_safeViewportRoot);
            BuildArcadeRacingHud(_safeViewportRoot);
            BuildChampionshipResultScreen(_safeViewportRoot);
            BuildTutorialOverlayAndHandbook(_safeViewportRoot);
            BuildSettingsModal(_safeViewportRoot);
        }

        private void SyncResponsiveCanvasLayout()
        {
            if (_canvasScaler == null) return;
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            float aspect = sw / sh;
            // Portrait / tall screens match width (1080 wide, >=1920 tall); wider screens match height (1920 tall, >=1080 wide) -> ZERO vertical collapse!
            float desiredMatch = aspect > (1080f / 1920f) ? 1f : 0f;
            if (Mathf.Abs(_canvasScaler.matchWidthOrHeight - desiredMatch) > 0.001f)
                _canvasScaler.matchWidthOrHeight = desiredMatch;

            // Hardware Safe-Area + Comfortable Bezel Padding (pushes Top Bar cleanly below Android punch-hole / curved corners!)
            if (_safeViewportRoot != null)
            {
                Rect safe = Screen.safeArea;
                float rawTop = Mathf.Clamp((sh - safe.yMax) / sh, 0f, 0.08f);
                float rawBot = Mathf.Clamp(safe.yMin / sh, 0f, 0.05f);
                // Guarantee comfortable breathing room even on notchless screens, without compressing wide Editor windows
                float minTop = aspect < 0.65f ? 0.024f : 0.010f;
                float minBot = aspect < 0.65f ? 0.010f : 0.004f;
                Vector2 wantMin = new Vector2(0.5f, Mathf.Max(rawBot, minBot));
                Vector2 wantMax = new Vector2(0.5f, 1f - Mathf.Max(rawTop, minTop));
                if ((_safeViewportRoot.anchorMin - wantMin).sqrMagnitude > 0.00001f || (_safeViewportRoot.anchorMax - wantMax).sqrMagnitude > 0.00001f)
                {
                    _safeViewportRoot.anchorMin = wantMin;
                    _safeViewportRoot.anchorMax = wantMax;
                }
            }
        }

        // =========================================================================
        // 1. SYMMETRIC 100% VIETNAMESE 3D HERO LOBBY + CARBON-METAL DRAWERS
        //    Shared 32px Outer Guide Lines: x = [32 .. 1048] (1016px Exact Span!)
        // =========================================================================
        private void BuildHomeLobbyAndDrawers(Transform parent)
        {
            _homePanel = CreateFullRect("HomeLobbyPanel", parent);

            // Subtle dark bottom floor vignette (bleeds wide across any aspect ratio)
            var botVig = CreateSimpleImage("BottomFloorVignette", _homePanel.transform, _vignetteBottomSprite,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(2400, 380));
            botVig.raycastTarget = false;

            // --- A. ARCADE MOTORSPORT TOP STATUS BAR (Oversized Popping 3D Icons + Single-Line Bold Arcade Numbers across [32..1048]) ---
            // 1. Lực Chiến Xe (Chamfered Gold-Cyan Power Shield -> opens Xưởng Độ Xe): [32 .. 252] (w = 220, h = 72)
            var prPill = CreateSpriteButton("PrCapsule", _homePanel.transform, _panelCarbonCyan, "", 20, Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -22), new Vector2(220, 72),
                () => SelectHomeTab(HomeHubTab.Garage));
            CreateIcon("PrEngine3D", prPill.transform, _icPower != null ? _icPower : _icGear, new Vector2(0, 0.5f), new Vector2(26, 2), new Vector2(58, 58));
            var prCap = CreateGameText("PrCap", prPill.transform, "LỰC CHIẾN", 13, ColGold, TextAnchor.LowerLeft);
            StretchRect(prCap.rectTransform, 64, 12, 40, 8);
            _homePrText = CreateGameText("PrTxt", prPill.transform, "104", 27, ColCyanNeon, TextAnchor.UpperLeft);
            StretchRect(_homePrText.rectTransform, 64, 12, 6, 32);

            // 2. Tổng Sao Chiến Dịch: [268 .. 476] (w = 208, h = 68, oversized 58x58 3D Star popping on left!)
            var starPill = CreateSlicedFrame("StarCapsule", _homePanel.transform, _pillCurrencyDark,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(268, -24), new Vector2(208, 68));
            CreateIcon("BigStar3D", starPill.transform, _icStarFull, new Vector2(0, 0.5f), new Vector2(22, 2), new Vector2(58, 58));
            _homeStarsText = CreateGameText("StarsTxt", starPill.transform, "0/144", 26, ColGold, TextAnchor.MiddleRight);
            StretchRect(_homeStarsText.rectTransform, 58, 16, 6, 4);

            // 3. Bản Vẽ Công Nghệ (Interactive -> opens Xưởng Độ Xe): [492 .. 692] (w = 200, h = 68, oversized 58x58 3D Blueprint Scroll!)
            var bpPill = CreateSpriteButton("BlueprintCapsule", _homePanel.transform, _pillCurrencyDark, "", 20, Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(492, -24), new Vector2(200, 68),
                () => SelectHomeTab(HomeHubTab.Garage));
            CreateIcon("BpIc3D", bpPill.transform, _icBlueprint, new Vector2(0, 0.5f), new Vector2(22, 2), new Vector2(58, 58));
            _homeBlueprintsText = CreateGameText("BpTxt", bpPill.transform, "0 BV", 26, ColCyanNeon, TextAnchor.MiddleRight);
            StretchRect(_homeBlueprintsText.rectTransform, 56, 16, 6, 4);

            // 4. Tiền Xu Vàng: [708 .. 954] (w = 246, h = 68, oversized 60x60 3D Gold Coin popping on left!)
            var coinPill = CreateSlicedFrame("CoinCapsule", _homePanel.transform, _pillCurrencyDark,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-126, -24), new Vector2(246, 68));
            CreateIcon("BigCoin3D", coinPill.transform, _icCoin, new Vector2(0, 0.5f), new Vector2(22, 2), new Vector2(60, 60));
            _homeCoinsText = CreateGameText("CoinsTxt", coinPill.transform, "80", 28, ColGold, TextAnchor.MiddleRight);
            StretchRect(_homeCoinsText.rectTransform, 60, 18, 6, 4);

            // 5. Nút Cài Đặt Hệ Thống (Vibrant 3D Electric-Blue Turbine Button): [970 .. 1048] (w = 78, anchor right at -32)
            var muteBtn = CreateSpriteButton("HomeSettingsBtn", _homePanel.transform, _rndBlue, "", 22, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-32, -19), new Vector2(78, 78),
                OpenSettingsModal);
            _homeMuteBtnImg = muteBtn.GetComponent<Image>();
            _homeMuteIcon = CreateIcon("SettingsIc", muteBtn.transform, _icSettings, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(46, 46));

            // --- B. MAIN OPEN 3D HERO LOBBY OVERLAY ---
            _lobbyMainOverlay = CreateFullRect("LobbyMainOverlay", _homePanel.transform);

            // 1. Upper Championship Cup Header (x = [32..1048], w = 1016, Chunky 3D Gold Chamfered Arrows, ZERO debug "MỞ" button!)
            var cupBanner = CreateSlicedFrame("CupTourPlaque", _lobbyMainOverlay.transform, _panelCarbonGold,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(1016, 96));

            var prevChap = CreateSpriteButton("PrevChap", cupBanner.transform, _sqYellow, "", 26, Color.white,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 1), new Vector2(76, 72),
                () => _gm.SelectChapter(_gm.CurrentLevelData.ChapterNumber - 1));
            CreateIcon("L", prevChap.transform, _icLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(40, 40));

            var nextChap = CreateSpriteButton("NextChap", cupBanner.transform, _sqYellow, "", 26, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 1), new Vector2(76, 72),
                () => _gm.SelectChapter(_gm.CurrentLevelData.ChapterNumber + 1));
            CreateIcon("R", nextChap.transform, _icRight, new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(40, 40));

            var cupTrophyIc = CreateIcon("CupIc3D", cupBanner.transform, _icTrophy, new Vector2(0, 0.5f), new Vector2(132, 2), new Vector2(62, 62));
            cupTrophyIc.raycastTarget = false;

            _cupTierSubText = CreateGameText("CupTierSub", cupBanner.transform, "CÚP I • GIẢI ĐẤU ĐƯỜNG PHỐ", 16, ColGold, TextAnchor.MiddleCenter);
            StretchRect(_cupTierSubText.rectTransform, 174, 174, 54, 10);

            _chapterTitleText = CreateGameText("ChapTitle", cupBanner.transform, "CHƯƠNG 1/12: ĐÔ THỊ SKATE", 28, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_chapterTitleText.rectTransform, 174, 174, 10, 42);

            // 2. 4 Symmetric Smoked-Glass Stage Medallions across [32..1048] (4 x 236 + 3 x 24 = 1016px exact!)
            var railOuter = CreateSlicedFrame("StageRailOuter", _lobbyMainOverlay.transform, _pillCurrencyDark,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -295), new Vector2(820, 16));
            railOuter.raycastTarget = false;
            var railNeon = CreateSimpleImage("StageRailNeon", railOuter.transform, _fallbackSprite,
                new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, 4));
            railNeon.color = new Color(0.22f, 0.86f, 1f, 0.48f);
            railNeon.raycastTarget = false;

            float[] nodeXs = { -390f, -130f, 130f, 390f };
            for (int i = 0; i < 4; i++)
            {
                int stageNum = i + 1;
                bool isBoss = i == 3;
                var nodeBtn = CreateSpriteButton($"StageMedallion_{stageNum}", _lobbyMainOverlay.transform,
                    isBoss ? _stageCardBoss : _stageCardUnlocked, "", 24, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(nodeXs[i], -232), new Vector2(236, 126),
                    () => _gm.SelectStageInCurrentChapter(stageNum));
                _stageNodeImgs[i] = nodeBtn.GetComponent<Image>();
                _stageNodeImgs[i].type = Image.Type.Sliced;
                _stageNodeJuices[i] = nodeBtn.GetComponent<BikeRunButtonJuice>();

                // Symmetric top-center 3D Royal Crown crest on Boss Stage 4 with clean air gap below Row 2!
                if (isBoss)
                    CreateIcon("BossCrown3D", nodeBtn.transform, _icCrown, new Vector2(0.5f, 1f), new Vector2(0f, 2f), new Vector2(28, 28));

                _stageNodeNumTexts[i] = CreateGameText("StNum", nodeBtn.transform, $"MÀN 1-{stageNum}", 22, Color.white, TextAnchor.MiddleCenter);
                StretchRect(_stageNodeNumTexts[i].rectTransform, 14, 14, 82, 12);

                _stageNodeModeTexts[i] = CreateGameText("StMode", nodeBtn.transform, isBoss ? "ĐẤU TRÙM" : "ĐUA TỐC ĐỘ", 15, ColCyanNeon, TextAnchor.MiddleCenter);
                StretchRect(_stageNodeModeTexts[i].rectTransform, 10, 10, 54, 44);

                // 3 Perfectly Level (0 deg), Identically Sized (32x32), Dead-Centered 3D Stars!
                for (int s = 0; s < 3; s++)
                {
                    var st = CreateIcon($"Star_{s}", nodeBtn.transform, _icStarEmpty,
                        new Vector2(0.5f, 0f), new Vector2((s - 1) * 40f, 27f), new Vector2(32, 32));
                    st.rectTransform.localRotation = Quaternion.identity;
                    _stageNodeStarImgs[i, s] = st;
                }

                // Dead-Centered 3D Gold-and-Steel Padlock at exact same optical baseline (0, 27)!
                var lockIc = CreateIcon("LockIc3D", nodeBtn.transform, _icLock,
                    new Vector2(0.5f, 0f), new Vector2(0f, 27f), new Vector2(34, 34));
                _stageNodeLocks[i] = lockIc.gameObject;
            }

            // 3. LEFT SMOKED-GLASS DOCK & RIGHT UNIFIED 3D-ICON FEATURE STACK (x = 32 / -32)
            BuildSideDockButton("DockBikes", _lobbyMainOverlay.transform, _dockCyan, _icBike, "KHO XE", new Vector2(32, 167),
                () => SelectHomeTab(HomeHubTab.Bikes));

            var tuneDock = BuildSideDockButton("DockTuning", _lobbyMainOverlay.transform, _dockAmber, _icWrench, "ĐỘ XE", new Vector2(32, 37),
                () => SelectHomeTab(HomeHubTab.Garage));
            _dockTuningRect = tuneDock.GetComponent<RectTransform>();
            var upDot = CreateSpriteImage("UpDot", tuneDock.transform, _spBadgeNotify != null ? _spBadgeNotify : _rndRed,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(4, 4), new Vector2(32, 32));
            upDot.raycastTarget = false;
            var bangTxt = CreateGameText("Bang", upDot.transform, "!", 19, Color.white, TextAnchor.MiddleCenter);
            StretchRect(bangTxt.rectTransform, 0, 0, 0, 0);
            _upgradeReadyDotRect = upDot.rectTransform;
            _upgradeReadyDot = upDot.gameObject;

            BuildSideDockButton("DockRider", _lobbyMainOverlay.transform, _dockRose, _icRider, "TAY ĐUA", new Vector2(32, -93),
                () => SelectHomeTab(HomeHubTab.Rider));

            BuildSideDockButton("DockGuide", _lobbyMainOverlay.transform, _dockEmerald, _icHelp, "CẨM NANG", new Vector2(32, -223),
                () => OpenHandbookModal(0));

            // Right Stack: 3 Unified Smoked-Glass Cards (328 x 150, shared Left 3D Icon + Clean Left-Aligned Content Grid!)
            // Card 1: League & Bounty Contract
            var bountyCard = CreateSlicedFrame("LeagueBountyPlaque", _lobbyMainOverlay.transform, _panelCarbonGold,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-32, 147), new Vector2(328, 150));
            bountyCard.raycastTarget = false;

            CreateIcon("LgTrophyIc3D", bountyCard.transform, _icTrophy, new Vector2(0, 0.5f), new Vector2(44, 2), new Vector2(54, 54));
            _leagueTitleTxt = CreateGameText("LgTitle", bountyCard.transform, "HẠNG ĐỒNG • 0 CÚP", 15, ColGold, TextAnchor.MiddleLeft);
            StretchRect(_leagueTitleTxt.rectTransform, 82, 14, 102, 12);

            _bountyDescTxt = CreateGameText("BtyDesc", bountyCard.transform, "HẠ GỤC 6 ĐỐI THỦ (0/6)", 18, Color.white, TextAnchor.MiddleLeft);
            StretchRect(_bountyDescTxt.rectTransform, 82, 14, 52, 48);

            _bountyRewardTxt = CreateGameText("BtyRew", bountyCard.transform, "THƯỞNG: +150 XU & +1 BV", 15, ColEmerald, TextAnchor.MiddleLeft);
            StretchRect(_bountyRewardTxt.rectTransform, 82, 14, 12, 102);

            // Card 2: 5-Point Gear Chest with Real 3D Mechanic Chest Icon + 5 Slanted Arcade Power Pips!
            var chestBtn = CreateSpriteButton("VictoryChestBtn", _lobbyMainOverlay.transform, _panelCarbonSteel, "", 20, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-32, -28), new Vector2(328, 150),
                OnClaimVictoryChestClicked);
            _victoryChestBtnImg = chestBtn.GetComponent<Image>();
            _victoryChestBtnImg.type = Image.Type.Sliced;
            _victoryChestJuice = chestBtn.GetComponent<BikeRunButtonJuice>();

            _victoryChestIconImg = CreateIcon("ChestIc3D", chestBtn.transform, _icChest != null ? _icChest : _icCrown,
                new Vector2(0, 0.5f), new Vector2(44, 4), new Vector2(60, 60));
            _victoryChestTitleTxt = CreateGameText("ChTitle", chestBtn.transform, "RƯƠNG PHỤ TÙNG  0/5", 18, ColGold, TextAnchor.MiddleLeft);
            StretchRect(_victoryChestTitleTxt.rectTransform, 82, 14, 98, 12);

            for (int p = 0; p < 5; p++)
            {
                var pip = CreateSimpleImage($"ChPip_{p}", chestBtn.transform, _pipSlantSprite,
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(82f + p * 44f, 0f), new Vector2(40f, 20f));
                pip.color = ColPipOff;
                pip.raycastTarget = false;
                _victoryChestPips[p] = pip;
            }

            _victoryChestSubTxt = CreateGameText("ChSub", chestBtn.transform, "ĐỦ 5 ĐIỂM THẮNG MỞ QUÀ!", 14, ColSteelText, TextAnchor.MiddleLeft);
            StretchRect(_victoryChestSubTxt.rectTransform, 82, 14, 14, 100);

            // Card 3: Current Ride Card with 3D Vehicle Icon + Left-Aligned Specs!
            var machineTagBtn = CreateSpriteButton("EquippedMachineTag", _lobbyMainOverlay.transform, _panelCarbonCyan, "", 20, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-32, -203), new Vector2(328, 150),
                () => SelectHomeTab(HomeHubTab.Bikes));
            machineTagBtn.GetComponent<Image>().type = Image.Type.Sliced;

            _equippedRideIconImg = CreateIcon("EqBikeIc3D", machineTagBtn.transform, _icBike,
                new Vector2(0, 0.5f), new Vector2(44, 2), new Vector2(56, 56));
            var eqHeader = CreateGameText("EqHdr", machineTagBtn.transform, "CHIẾN XA ĐANG LÁI", 14, ColCyanNeon, TextAnchor.MiddleLeft);
            StretchRect(eqHeader.rectTransform, 82, 14, 104, 12);
            _equippedRideNameTxt = CreateGameText("EqName", machineTagBtn.transform, "XE BMX PHỐ ★", 20, Color.white, TextAnchor.MiddleLeft);
            StretchRect(_equippedRideNameTxt.rectTransform, 82, 14, 52, 48);
            _equippedRideClassTxt = CreateGameText("EqCls", machineTagBtn.transform, "PHỔ THÔNG • 1 CHIP >>", 15, ColGold, TextAnchor.MiddleLeft);
            StretchRect(_equippedRideClassTxt.rectTransform, 82, 14, 12, 102);

            // 5. SYMMETRIC BOTTOM READINESS PLAQUE + GIANT CENTERED "ĐUA NGAY!" CTA!
            _prRibbonBg = CreateSlicedFrame("PrReadinessPlaque", _lobbyMainOverlay.transform, _panelCarbonGold,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 212), new Vector2(936, 98));
            _prRibbonBg.raycastTarget = false;

            _prStatusText = CreateGameText("PrStat", _prRibbonBg.transform, "ĐỦ SỨC ÁP ĐẢO!   LỰC CHIẾN 108  VS  MỤC TIÊU 100", 23, ColEmerald, TextAnchor.MiddleCenter);
            StretchRect(_prStatusText.rectTransform, 24, 24, 50, 10);

            _modeSubText = CreateGameText("ModeSub", _prRibbonBg.transform, "ĐUA TỐC ĐỘ  •  Đua 8 tay đua • Về Top 3 để qua màn!", 18, ColSteelText, TextAnchor.MiddleCenter);
            StretchRect(_modeSubText.rectTransform, 24, 24, 12, 52);

            var raceBtn = CreateSpriteButton("GiantRaceCTA", _lobbyMainOverlay.transform, _rectGreen, "", 50, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(736, 160),
                () => _gm.BeginCountdown(), idlePulse: true);
            _giantRaceBtnRect = raceBtn.GetComponent<RectTransform>();
            _raceBtnImg = raceBtn.GetComponent<Image>();
            _raceBtnIcon = CreateIcon("RaceIc", raceBtn.transform, _icFlag, new Vector2(0, 0.5f), new Vector2(76, 4), new Vector2(74, 74));
            _raceBtnText = CreateGameText("RaceTxt", raceBtn.transform, "ĐUA NGAY!", 50, Color.white, TextAnchor.MiddleCenter);
            // Symmetric [122..122] margins so "ĐUA NGAY!" is dead-centered on screen center x = 540!
            StretchRect(_raceBtnText.rectTransform, 122, 122, 8, 4);
            _raceSheenRect = AttachAnimatedSheen(raceBtn.transform, 736f, 160f);

            // --- C. CONTEXTUAL CARBON-METAL GAME DRAWERS (x = [32..1048]) ---
            _drawerTopBackRow = CreateRect("DrawerHeaderBar", _homePanel.transform,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(-64, 88));

            var closeDrawerBtn = CreateSpriteButton("BackToLobbyBtn", _drawerTopBackRow.transform, _sqRed, "", 30, Color.white,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(88, 84),
                () => SelectHomeTab(HomeHubTab.Race));
            CreateIcon("HomeIc", closeDrawerBtn.transform, _icHome, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(48, 48));

            _drawerHeaderRibbon = CreateSlicedFrame("DrawerTitleRibbon", _drawerTopBackRow.transform, _ribbonGold,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(102, 0), new Vector2(548, 82));
            _drawerHeaderTitle = CreateGameText("DrwTitle", _drawerHeaderRibbon.transform, "XƯỞNG ĐỘ XE", 30, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_drawerHeaderTitle.rectTransform, 24, 24, 4, 2);

            CreateSpriteButton("DrawerQuickRace", _drawerTopBackRow.transform, _rectGreen, "ĐUA NGAY >>", 26, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(272, 84),
                () => _gm.BeginCountdown());

            BuildTuningGarageDrawer(_homePanel.transform);
            BuildBikesTurntableDrawer(_homePanel.transform);
            BuildRiderStyleDrawer(_homePanel.transform);
        }

        private GameObject BuildSideDockButton(string name, Transform parent, Sprite bgSp, Sprite iconSp, string label, Vector2 anchoredPos, Action onClick)
        {
            var btn = CreateSpriteButton(name, parent, bgSp, "", 20, Color.white,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), anchoredPos, new Vector2(156, 122), onClick);
            var btnImg = btn.GetComponent<Image>();
            if (btnImg != null) btnImg.type = Image.Type.Sliced;

            CreateIcon("Ic3D", btn.transform, iconSp, new Vector2(0.5f, 1f), new Vector2(0, -42), new Vector2(62, 62));

            var txt = CreateGameText("Lbl", btn.transform, label, 17, Color.white, TextAnchor.MiddleCenter);
            var outl = txt.gameObject.AddComponent<Outline>();
            outl.effectColor = ColOutlineDark;
            outl.effectDistance = new Vector2(1.2f, -1.2f);
            StretchRect(txt.rectTransform, 8, 8, 10, 80);
            return btn.gameObject;
        }

        // --- DRAWER 1: XƯỞNG ĐỘ XE (1★-5★ Tiến Hóa + 3 Thẻ: 6 PHỤ TÙNG / 12 CHIP / 6 VŨ KHÍ!) ---
        private void BuildTuningGarageDrawer(Transform parent)
        {
            _tabGaragePanel = CreateFullRect("TuningDrawer", parent);
            var tray = CreateSlicedFrame("TuningTray", _tabGaragePanel.transform, _panelCarbonGold,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1016, 892));

            var evoDeck = CreateSlicedFrame("StarEvoDeck", tray.transform, _panelCarbonCyan,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(972, 114));

            _evoBikeTitleTxt = CreateGameText("EvoTitle", evoDeck.transform, "XE BMX PHỐ • TRẦN CẤP 4", 21, Color.white, TextAnchor.MiddleLeft);
            StretchRect(_evoBikeTitleTxt.rectTransform, 28, 336, 78, 10);

            for (int s = 0; s < 5; s++)
            {
                var st = CreateIcon($"EvoStar_{s}", evoDeck.transform, _icStarFull,
                    new Vector2(0, 1), new Vector2(44 + s * 40f, -56), new Vector2(32, 32));
                _evoStarImgs[s] = st;
            }

            _evoPerkPreviewTxt = CreateGameText("EvoNext", evoDeck.transform, "LÊN 2★: MỞ KHE CHIP 2 + TRẦN CẤP 6", 15, ColGold, TextAnchor.MiddleLeft);
            StretchRect(_evoPerkPreviewTxt.rectTransform, 28, 336, 12, 76);

            var evoBtn = CreateSpriteButton("EvolveBikeBtn", evoDeck.transform, _rectYellow, "TIẾN HÓA 2★\n350 XU + 4 BV", 19, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(312, 86),
                OnEvolveBikeClicked);
            CreateIcon("EvoBpIc", evoBtn.transform, _icBlueprint, new Vector2(0, 0.5f), new Vector2(34, 2), new Vector2(44, 44));
            _evoActionBtnImg = evoBtn.GetComponent<Image>();
            _evoActionBtnTxt = evoBtn.GetComponentInChildren<Text>();
            StretchRect(_evoActionBtnTxt.rectTransform, 64, 12, 6, 4);

            string[] subLabels = { "6 PHỤ TÙNG", "12 CHIP", "6 VŨ KHÍ" };
            Sprite[] subIcons  = { _icWrench, _icChip, _icHammerThrow };
            float[] subXs      = { -326f, 0f, 326f };
            for (int t = 0; t < 3; t++)
            {
                int tabIdx = t;
                var stBtn = CreateSpriteButton($"GarageSubTab_{t}", tray.transform, t == 0 ? _rectYellow : _rectBlue, "", 21, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(subXs[t], -136), new Vector2(314, 66),
                    () => SelectGarageSubTab(tabIdx));
                _garageSubTabBtnImgs[t] = stBtn.GetComponent<Image>();
                _garageSubTabBtnImgs[t].type = Image.Type.Sliced;
                CreateIcon("Ic", stBtn.transform, subIcons[t], new Vector2(0, 0.5f), new Vector2(36, 3), new Vector2(42, 42));
                var lbl = CreateGameText("Lbl", stBtn.transform, subLabels[t], 21, Color.white, TextAnchor.MiddleCenter);
                StretchRect(lbl.rectTransform, 62, 12, 5, 0);
            }

            // --- SUB-VIEW A: 6 PHỤ TÙNG CƠ KHÍ RIÊNG TỪNG XE ---
            _garageSubPartsRoot = CreateFullRect("SubPartsView", tray.transform);
            BuildPartTile(_garageSubPartsRoot.transform, "KHUNG XE", "TỐC ĐỘ TỐI ĐA", _icFrame, ColEmerald, new Vector2(-244, -210),
                out _frameLvTxt, _framePips, out _frameCostTxt, out _frameBtnImg,
                () => OnPartUpgradeOrEvoClicked(BikeRunProgression.FrameLevel, BikeRunProgression.TryUpgradeFrame));

            BuildPartTile(_garageSubPartsRoot.transform, "LỐP ĐUA", "ĐỘ BÁM ĐƯỜNG", _icTires != null ? _icTires : _icGear, ColCyanNeon, new Vector2(244, -210),
                out _tiresLvTxt, _tiresPips, out _tiresCostTxt, out _tiresBtnImg,
                () => OnPartUpgradeOrEvoClicked(BikeRunProgression.TiresLevel, BikeRunProgression.TryUpgradeTires));

            BuildPartTile(_garageSubPartsRoot.transform, "HỘP SỐ", "GIA TỐC ĐỀ-PA", _icDrivetrain, ColGold, new Vector2(-244, -428),
                out _driveLvTxt, _drivePips, out _driveCostTxt, out _driveBtnImg,
                () => OnPartUpgradeOrEvoClicked(BikeRunProgression.DrivetrainLevel, BikeRunProgression.TryUpgradeDrivetrain));

            BuildPartTile(_garageSubPartsRoot.transform, "BÌNH NITRO", "TỐC ĐỘ PHẢN LỰC", _icNitroCan, ColFlame, new Vector2(244, -428),
                out _nitroLvTxt, _nitroPips, out _nitroCostTxt, out _nitroBtnImg,
                () => OnPartUpgradeOrEvoClicked(BikeRunProgression.NitroLevel, BikeRunProgression.TryUpgradeNitro));

            BuildPartTile(_garageSubPartsRoot.transform, "PHUỘC NHÚN", "LỰC BẬT DỐC PHÓNG", _icSuspension, ColCyanNeon, new Vector2(-244, -646),
                out _suspLvTxt, _suspPips, out _suspCostTxt, out _suspBtnImg,
                () => OnPartUpgradeOrEvoClicked(BikeRunProgression.SuspensionLevel, BikeRunProgression.TryUpgradeSuspension));

            BuildPartTile(_garageSubPartsRoot.transform, "PHANH ĐĨA", "LINH HOẠT ÔM CUA", _icBrakes, ColPurple, new Vector2(244, -646),
                out _brakeLvTxt, _brakePips, out _brakeCostTxt, out _brakeBtnImg,
                () => OnPartUpgradeOrEvoClicked(BikeRunProgression.BrakesLevel, BikeRunProgression.TryUpgradeBrakes));

            // --- SUB-VIEW B: 12 TACTICAL MOD CHIPS + 3 ACTIVE LOADOUT SLOTS (4x3 Matrix + Inspector!) ---
            _garageSubChipsRoot = CreateFullRect("SubChipsView", tray.transform);
            for (int s = 0; s < 3; s++)
            {
                int slotIdx = s;
                var slBtn = CreateSpriteButton($"ModSlotBtn_{s}", _garageSubChipsRoot.transform, _panelCarbonCyan, "", 18, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(subXs[s], -210), new Vector2(316, 74),
                    () => OnSelectModSlot(slotIdx));
                _modSlotBtnImgs[s] = slBtn.GetComponent<Image>();
                _modSlotBtnImgs[s].type = Image.Type.Sliced;
                CreateIcon("ChIc", slBtn.transform, _icChip, new Vector2(0, 0.5f), new Vector2(30, 2), new Vector2(42, 42));
                _modSlotTxts[s] = CreateGameText("SlTxt", slBtn.transform, $"KHE {s + 1}", 16, Color.white, TextAnchor.MiddleLeft);
                StretchRect(_modSlotTxts[s].rectTransform, 58, 10, 4, 4);
            }

            float[] chipColXs = { -366f, -122f, 122f, 366f };
            float[] chipRowYs = { -296f, -434f, -572f };
            for (int m = 0; m < 12; m++)
            {
                int modIdx = m;
                int col = m % 4;
                int row = m / 4;
                var cBtn = CreateSpriteButton($"ChipTile_{m}", _garageSubChipsRoot.transform, _panelCarbonSteel, "", 16, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(chipColXs[col], chipRowYs[row]), new Vector2(234, 130),
                    () => { _previewModIdx = modIdx; RefreshModWorkbench(); });
                _chipGridCardImgs[m] = cBtn.GetComponent<Image>();
                _chipGridCardImgs[m].type = Image.Type.Sliced;

                CreateIcon("Ic", cBtn.transform, _icChip, new Vector2(0, 1), new Vector2(26, -26), new Vector2(34, 34));
                _chipGridStateTxts[m] = CreateGameText("St", cBtn.transform, "CẤP 1", 16, ColGold, TextAnchor.MiddleRight);
                StretchRect(_chipGridStateTxts[m].rectTransform, 50, 12, 90, 10);

                _chipGridNameTxts[m] = CreateGameText("Nm", cBtn.transform, "CHIP", 17, Color.white, TextAnchor.MiddleCenter);
                StretchRect(_chipGridNameTxts[m].rectTransform, 10, 10, 10, 48);
            }

            var modFooter = CreateSlicedFrame("ModDetailFooter", _garageSubChipsRoot.transform, _panelCarbonSteel,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(976, 136));

            _modInspectNameTxt = CreateGameText("ModNm", modFooter.transform, "ĐỀ-PA TÊN LỬA • CẤP 1/5", 22, ColCyanNeon, TextAnchor.MiddleLeft);
            StretchRect(_modInspectNameTxt.rectTransform, 22, 412, 82, 12);

            _modInspectDescTxt = CreateGameText("ModDs", modFooter.transform, "MỞ RỘNG VÙNG XANH • VỌT ĐỀ-PA +20%", 17, Color.white, TextAnchor.MiddleLeft);
            StretchRect(_modInspectDescTxt.rectTransform, 22, 412, 14, 60);

            var modUpBtn = CreateSpriteButton("ModUpgradeBtn", modFooter.transform, _rectGreen, "NÂNG CẤP\n210 XU+1 BV", 18, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-206, 0), new Vector2(188, 104),
                OnUnlockOrUpgradeModClicked);
            _modUpgradeBtnImg = modUpBtn.GetComponent<Image>();
            _modUpgradeBtnTxt = modUpBtn.GetComponentInChildren<Text>();

            var modEqBtn = CreateSpriteButton("ModEquipBtn", modFooter.transform, _rectBlue, "GẮN VÀO\nKHE 1", 19, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(182, 104),
                OnEquipSelectedModClicked);
            _modEquipBtnImg = modEqBtn.GetComponent<Image>();
            _modEquipBtnTxt = modEqBtn.GetComponentInChildren<Text>();
            _garageSubChipsRoot.SetActive(false);

            // --- SUB-VIEW C: 6 ON-TRACK ARSENAL WEAPONS & ITEMS LAB (Magnet, Shield, Crash Hammer, Cryo Bomb, EMP, 24K Overclock!) ---
            _garageSubArsenalRoot = CreateFullRect("SubArsenalView", tray.transform);
            Sprite[] arsIcons = { _icMagnet, _icShield, _icHammerThrow, _icCryoBomb, _icEmp, _icStarFull };
            float[] arsRowYs  = { -210f, -430f, -650f };
            var arsDefs = BikeRunProgression.ArsenalItems;
            for (int a = 0; a < 6; a++)
            {
                int arsIdx = a;
                float ax = (a % 2 == 0) ? -246f : 246f;
                float ay = arsRowYs[a / 2];
                ArsenalTechDef def = arsDefs[a];

                var tile = CreateSlicedFrame($"ArsenalTile_{a}", _garageSubArsenalRoot.transform, _panelCarbonSteel,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(ax, ay), new Vector2(480, 210));

                CreateIcon("ArsIc", tile.transform, arsIcons[a], new Vector2(0, 1), new Vector2(42, -38), new Vector2(56, 56));

                var t = CreateGameText("T", tile.transform, def.Name, 22, Color.white, TextAnchor.MiddleLeft);
                StretchRect(t.rectTransform, 80, 134, 168, 10);
                _arsenalTitleTxts[a] = t;

                _arsenalDescTxts[a] = CreateGameText("S", tile.transform, def.GetEffectSummary(1), 15, def.AccentColor, TextAnchor.MiddleLeft);
                StretchRect(_arsenalDescTxts[a].rectTransform, 80, 16, 140, 44);

                _arsenalLvTxts[a] = CreateGameText("Lv", tile.transform, "CẤP 1/5", 20, ColGold, TextAnchor.MiddleRight);
                StretchRect(_arsenalLvTxts[a].rectTransform, 352, 16, 168, 10);

                for (int p = 0; p < 5; p++)
                {
                    var pip = CreateSimpleImage($"Pip_{p}", tile.transform, _pipSlantSprite,
                        new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(18 + p * 88f, -94f), new Vector2(84, 22));
                    pip.color = ColPipOff;
                    pip.raycastTarget = false;
                    _arsenalPips[a, p] = pip;
                }

                var btn = CreateSpriteButton("ArsUpBtn", tile.transform, _rectGreen, "180 XU + 1 BV  NÂNG CẤP!", 21, Color.white,
                    new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(444, 72),
                    () => OnUpgradeArsenalClicked(arsIdx));
                _arsenalBtnImgs[a] = btn.GetComponent<Image>();
                _arsenalCostTxts[a] = btn.GetComponentInChildren<Text>();
            }
            _garageSubArsenalRoot.SetActive(false);

            _tabGaragePanel.SetActive(false);
        }

        private void BuildPartTile(Transform parent, string title, string sub, Sprite icon, Color accent, Vector2 pos,
            out Text lvTxt, Image[] pips, out Text costTxt, out Image btnImg, Action onUpgrade)
        {
            var tile = CreateSlicedFrame($"Tile_{title}", parent, _panelCarbonSteel,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, new Vector2(480, 210));

            CreateIcon("PartIc", tile.transform, icon, new Vector2(0, 1), new Vector2(42, -38), new Vector2(56, 56));

            var t = CreateGameText("T", tile.transform, title, 23, Color.white, TextAnchor.MiddleLeft);
            StretchRect(t.rectTransform, 80, 134, 168, 10);

            var s = CreateGameText("S", tile.transform, sub, 15, accent, TextAnchor.MiddleLeft);
            StretchRect(s.rectTransform, 80, 16, 140, 44);

            lvTxt = CreateGameText("Lv", tile.transform, "CẤP 1/4", 20, ColGold, TextAnchor.MiddleRight);
            StretchRect(lvTxt.rectTransform, 352, 16, 168, 10);

            // 10 Slanted 16-degree Parallelogram RPM Power Pips!
            for (int i = 0; i < 10; i++)
            {
                var pip = CreateSimpleImage($"Pip_{i}", tile.transform, _pipSlantSprite,
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(18 + i * 44f, -94f), new Vector2(42, 22));
                pip.color = ColPipOff;
                pip.raycastTarget = false;
                pips[i] = pip;
            }

            var btn = CreateSpriteButton("UpBtn", tile.transform, _rectGreen, "85 XU  NÂNG CẤP!", 22, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(444, 72), onUpgrade);
            btnImg = btn.GetComponent<Image>();
            costTxt = btn.GetComponentInChildren<Text>();
        }

        // --- DRAWER 2: BIKES 3D TURNTABLE SHOWROOM ---
        private void BuildBikesTurntableDrawer(Transform parent)
        {
            _tabBikesPanel = CreateFullRect("BikesShowroomDrawer", parent);

            var prevB = CreateSpriteButton("PrevBikeBig", _tabBikesPanel.transform, _sqYellow, "", 36, Color.white,
                new Vector2(0, 0.56f), new Vector2(0, 0.56f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(116, 120),
                () => CycleBikePreview(-1));
            CreateIcon("L", prevB.transform, _icLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(64, 64));

            var nextB = CreateSpriteButton("NextBikeBig", _tabBikesPanel.transform, _sqYellow, "", 36, Color.white,
                new Vector2(1, 0.56f), new Vector2(1, 0.56f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(116, 120),
                () => CycleBikePreview(1));
            CreateIcon("R", nextB.transform, _icRight, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(64, 64));

            // Floating Chamfered Carbon-Cyan Vehicle Class Nameplate (straight symmetric alignment)
            var namePlaque = CreateSlicedFrame("BikeNamePlaque", _tabBikesPanel.transform, _panelCarbonCyan,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -238), new Vector2(760, 118));

            _bikeNameText = CreateGameText("BName", namePlaque.transform, "XE BMX PHỐ", 40, Color.white, TextAnchor.UpperCenter);
            _bikeNameText.rectTransform.anchorMin = new Vector2(0, 1); _bikeNameText.rectTransform.anchorMax = new Vector2(1, 1);
            _bikeNameText.rectTransform.pivot = new Vector2(0.5f, 1); _bikeNameText.rectTransform.anchoredPosition = new Vector2(0, -14);
            _bikeNameText.rectTransform.sizeDelta = new Vector2(-28, 52);

            _bikeClassTierText = CreateGameText("BTier", namePlaque.transform, "PHỔ THÔNG • ★☆☆☆☆ • LỰC CHIẾN 100", 21, ColGold, TextAnchor.LowerCenter);
            _bikeClassTierText.rectTransform.anchorMin = new Vector2(0, 0); _bikeClassTierText.rectTransform.anchorMax = new Vector2(1, 0);
            _bikeClassTierText.rectTransform.pivot = new Vector2(0.5f, 0); _bikeClassTierText.rectTransform.anchoredPosition = new Vector2(0, 14);
            _bikeClassTierText.rectTransform.sizeDelta = new Vector2(-28, 34);

            // Bottom Chamfered Carbon-Cyan Telemetry Deck with Slanted Parallelogram Stat Bars!
            var deck = CreateSlicedFrame("BikeTelemetryDeck", _tabBikesPanel.transform, _panelCarbonCyan,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(1016, 404));

            var perkStrip = CreateSlicedFrame("PerkStrip", deck.transform, _panelCarbonSteel,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(968, 68));
            _bikePerkText = CreateGameText("PerkTxt", perkStrip.transform, "[LINH HOẠT] Xe BMX khởi đầu cân bằng, đánh lái nhạy bén", 20, ColGold, TextAnchor.MiddleCenter);
            StretchRect(_bikePerkText.rectTransform, 18, 18, 0, 0);

            BuildSegmentedStatRow(deck.transform, "TỐC ĐỘ", -244, -110, _spdPips);
            BuildSegmentedStatRow(deck.transform, "GIA TỐC", 244, -110, _accPips);
            BuildSegmentedStatRow(deck.transform, "BÁM CUA", -244, -176, _grpPips);
            BuildSegmentedStatRow(deck.transform, "NITRO", 244, -176, _ntrPips);

            var actBtn = CreateSpriteButton("BikeActBtn", deck.transform, _rectGreen, "ĐANG LÁI", 36, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(912, 122),
                OnBikeShopActionClicked);
            _bikeActionImg = actBtn.GetComponent<Image>();
            _bikeActionText = actBtn.GetComponentInChildren<Text>();

            _tabBikesPanel.SetActive(false);
        }

        private void BuildSegmentedStatRow(Transform parent, string label, float x, float y, Image[] pips)
        {
            var row = CreateRect($"Stat_{label}", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(460, 48));
            var l = CreateGameText("L", row.transform, label, 20, ColSteelText, TextAnchor.MiddleLeft);
            l.rectTransform.anchorMin = new Vector2(0, 0); l.rectTransform.anchorMax = new Vector2(0, 1);
            l.rectTransform.pivot = new Vector2(0, 0.5f); l.rectTransform.anchoredPosition = Vector2.zero;
            l.rectTransform.sizeDelta = new Vector2(114, 0);

            for (int i = 0; i < pips.Length; i++)
            {
                var p = CreateSimpleImage($"P_{i}", row.transform, _pipSlantSprite,
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(114 + i * 42f, 0), new Vector2(42, 28));
                p.color = ColPipOff;
                p.raycastTarget = false;
                pips[i] = p;
            }
        }

        // --- DRAWER 3: TRANG PHỤC TAY ĐUA ---
        private void BuildRiderStyleDrawer(Transform parent)
        {
            _tabRiderPanel = CreateFullRect("RiderStyleDrawer", parent);
            var tray = CreateSlicedFrame("WardrobeTray", _tabRiderPanel.transform, _panelCarbonCyan,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(1016, 532));

            var charRow = CreateSlicedFrame("CharRow", tray.transform, _panelCarbonSteel,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(968, 86));
            CreateIcon("HelIc", charRow.transform, _icRider, new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(54, 54));
            var cLbl = CreateGameText("CLbl", charRow.transform, "NHÂN VẬT", 21, ColCyanNeon, TextAnchor.MiddleLeft);
            StretchRect(cLbl.rectTransform, 84, 728, 4, 4);
            _riderCharText = CreateGameText("CVal", charRow.transform, "MICHELLE", 26, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_riderCharText.rectTransform, 244, 238, 4, 4);
            CreateSpriteButton("SwapCharBtn", charRow.transform, _rectBlue, "ĐỔI NGƯỜI", 21, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(210, 70),
                () => _gm.TogglePlayerRider());

            BuildWardrobeSlotRow(tray.transform, "MŨ ĐUA", -118, out _helmetValText, out _helmetBtnText, out _helmetBtnImg,
                () => CycleFashion(0, -1), () => CycleFashion(0, 1), () => BuyOrEquipFashion(0));
            BuildWardrobeSlotRow(tray.transform, "KÍNH ĐUA", -216, out _visorValText, out _visorBtnText, out _visorBtnImg,
                () => CycleFashion(1, -1), () => CycleFashion(1, 1), () => BuyOrEquipFashion(1));
            BuildWardrobeSlotRow(tray.transform, "BALO", -314, out _packValText, out _packBtnText, out _packBtnImg,
                () => CycleFashion(2, -1), () => CycleFashion(2, 1), () => BuyOrEquipFashion(2));
            BuildWardrobeSlotRow(tray.transform, "ÁO ĐẤU", -412, out _jerseyValText, out _jerseyBtnText, out _jerseyBtnImg,
                () => CycleFashion(3, -1), () => CycleFashion(3, 1), () => BuyOrEquipFashion(3));

            _tabRiderPanel.SetActive(false);
        }

        private void BuildWardrobeSlotRow(Transform parent, string slotName, float yOff, out Text valText, out Text btnText, out Image btnImg,
            Action onPrev, Action onNext, Action onAction)
        {
            var row = CreateSlicedFrame($"Slot_{slotName}", parent, _panelCarbonSteel,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, yOff), new Vector2(968, 86));

            // 5 Disjoint Horizontal Columns: Label [22..212], Prev [222..290], Value [300..660], Next [670..738], Action [750..954]!
            var lbl = CreateGameText("L", row.transform, slotName, 21, ColGold, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = new Vector2(0, 0); lbl.rectTransform.anchorMax = new Vector2(0, 1);
            lbl.rectTransform.pivot = new Vector2(0, 0.5f); lbl.rectTransform.anchoredPosition = new Vector2(22, 0);
            lbl.rectTransform.sizeDelta = new Vector2(190, -10);

            var pBtn = CreateSpriteButton("Prev", row.transform, _sqYellow, "", 24, Color.white,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(222, 0), new Vector2(68, 68), onPrev);
            CreateIcon("L", pBtn.transform, _icLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(36, 36));

            valText = CreateGameText("V", row.transform, "MẶC ĐỊNH", 21, Color.white, TextAnchor.MiddleCenter);
            valText.rectTransform.anchorMin = new Vector2(0, 0.5f); valText.rectTransform.anchorMax = new Vector2(0, 0.5f);
            valText.rectTransform.pivot = new Vector2(0, 0.5f); valText.rectTransform.anchoredPosition = new Vector2(300, 0);
            valText.rectTransform.sizeDelta = new Vector2(360, 56);

            var nBtn = CreateSpriteButton("Next", row.transform, _sqYellow, "", 24, Color.white,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(670, 0), new Vector2(68, 68), onNext);
            CreateIcon("R", nBtn.transform, _icRight, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(36, 36));

            var actBtn = CreateSpriteButton("Act", row.transform, _rectGreen, "ĐANG MẶC", 21, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(204, 70), onAction);
            btnImg = actBtn.GetComponent<Image>();
            btnText = actBtn.GetComponentInChildren<Text>();
        }

        // =========================================================================
        // 2. MOTORSPORT RACING HUD (STRICT NON-OVERLAPPING BANDS & 3 BOTTOM COLUMNS!)
        // =========================================================================
        private void BuildArcadeRacingHud(Transform parent)
        {
            _hudPanel = CreateFullRect("ArcadeHudPanel", parent);
            _hudPanel.SetActive(false);

            _a9FlatGlassSprite = CreateRoundedSprite(32, 6);

            var hudVig = CreateSimpleImage("HudBottomVignette", _hudPanel.transform, _vignetteBottomSprite,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(2400, 220));
            hudVig.color = new Color(1f, 1f, 1f, 0.38f);
            hudVig.raycastTarget = false;

            // =========================================================================
            // ASPHALT 9 FLAT MINIMALIST TOP TELEMETRY
            // - Top-Left: Flat Smoked-Glass POS Block [28..234] with 4px vertical Neon Accent
            // - Top-Center: Iconic Asphalt-9 Horizontal Segmented Nitro Bar + Frameless Digital KM/H
            // - Top-Right: Flat Translucent Coin Pill + Minimalist Pause Square
            // =========================================================================
            _hudRankPlaqueImg = CreateSlicedFrame("A9RankGlass", _hudPanel.transform, _a9FlatGlassSprite,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -34), new Vector2(206, 84));
            _hudRankPlaqueImg.color = new Color(0.03f, 0.05f, 0.10f, 0.54f);
            _hudRankPlaqueImg.raycastTarget = false;

            _hudRankAccentBar = CreateSimpleImage("RankAccent", _hudRankPlaqueImg.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(5, 0));
            _hudRankAccentBar.color = ColGold;
            _hudRankAccentBar.raycastTarget = false;

            _hudRankBigText = CreateGameText("RankBig", _hudRankPlaqueImg.transform, "1", 46, ColGold, TextAnchor.MiddleLeft);
            StretchRect(_hudRankBigText.rectTransform, 18, 92, 26, 4);

            _hudRankTotalText = CreateGameText("RankTot", _hudRankPlaqueImg.transform, "/ 8", 22, ColSteelText, TextAnchor.MiddleLeft);
            StretchRect(_hudRankTotalText.rectTransform, 78, 12, 28, 12);

            _hudGapText = CreateGameText("GapTxt", _hudRankPlaqueImg.transform, "DẪN +0m", 16, ColCyanNeon, TextAnchor.MiddleLeft);
            StretchRect(_hudGapText.rectTransform, 18, 10, 6, 54);

            // Top-Center: Asphalt-9 Horizontal Segmented Nitro Bar (396 x 14px) + Frameless Digital KM/H!
            var a9NitroTrack = CreateSlicedFrame("A9TopNitroTrack", _hudPanel.transform, _a9FlatGlassSprite,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(396, 14));
            a9NitroTrack.color = new Color(0.03f, 0.06f, 0.12f, 0.68f);
            a9NitroTrack.raycastTarget = false;

            _a9TopNitroFillImg = CreateSimpleImage("A9TopNitroFill", a9NitroTrack.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4, -4));
            _a9TopNitroFillImg.type = Image.Type.Filled;
            _a9TopNitroFillImg.fillMethod = Image.FillMethod.Horizontal;
            _a9TopNitroFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            _a9TopNitroFillImg.fillAmount = 0.25f;
            _a9TopNitroFillImg.color = ColCyanNeon;
            _a9TopNitroFillImg.raycastTarget = false;

            _a9TopNitroGlowBar = CreateSimpleImage("A9TopNitroUnderGlow", a9NitroTrack.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(0, 2));
            _a9TopNitroGlowBar.color = new Color(0.10f, 0.92f, 1.00f, 0.45f);
            _a9TopNitroGlowBar.raycastTarget = false;

            // Threshold Tick Marks at 25% (Stage-1 Ready) & 95% (Purple Shockwave Ready!)
            var tick25 = CreateSimpleImage("Tick25", a9NitroTrack.transform, _fallbackSprite,
                new Vector2(0.25f, 0), new Vector2(0.25f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2, 0));
            tick25.color = new Color(1f, 1f, 1f, 0.55f);
            tick25.raycastTarget = false;

            var tick95 = CreateSimpleImage("Tick95", a9NitroTrack.transform, _fallbackSprite,
                new Vector2(0.95f, 0), new Vector2(0.95f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2, 0));
            tick95.color = new Color(0.95f, 0.45f, 1f, 0.80f);
            tick95.raycastTarget = false;

            // Frameless Crisp Digital Speed Readout right below Top Nitro Bar
            var speedRow = CreateRect("A9FramelessSpeedo", _hudPanel.transform,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(240, 62));
            _hudSpeedNumText = CreateGameText("SpdNum", speedRow.transform, "0", 48, Color.white, TextAnchor.MiddleRight);
            _hudSpeedNumText.rectTransform.anchorMin = new Vector2(0, 0);
            _hudSpeedNumText.rectTransform.anchorMax = new Vector2(0.62f, 1);
            _hudSpeedNumText.rectTransform.offsetMin = Vector2.zero;
            _hudSpeedNumText.rectTransform.offsetMax = new Vector2(-4, 0);

            _hudSpeedUnitText = CreateGameText("Kmh", speedRow.transform, "KM/H", 16, ColCyanNeon, TextAnchor.LowerLeft);
            _hudSpeedUnitText.rectTransform.anchorMin = new Vector2(0.62f, 0);
            _hudSpeedUnitText.rectTransform.anchorMax = new Vector2(1, 1);
            _hudSpeedUnitText.rectTransform.offsetMin = new Vector2(4, 12);
            _hudSpeedUnitText.rectTransform.offsetMax = Vector2.zero;

            // Top-Right: Flat Smoked-Glass Coin Tag + Flat Translucent Pause Square
            var coinBg = CreateSlicedFrame("HudCoinCapsule", _hudPanel.transform, _a9FlatGlassSprite,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-96, -34), new Vector2(154, 56));
            coinBg.color = new Color(0.03f, 0.05f, 0.10f, 0.50f);
            coinBg.raycastTarget = false;
            _hudCoinPill = coinBg.rectTransform;
            CreateIcon("CoinIc3D", coinBg.transform, _icCoin, new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(36, 36));
            _hudCoinsText = CreateGameText("HudCoins", coinBg.transform, "0", 26, ColGold, TextAnchor.MiddleRight);
            StretchRect(_hudCoinsText.rectTransform, 48, 14, 2, 2);

            var hudMute = CreateSpriteButton("HudSettingsBtn", _hudPanel.transform, _a9FlatGlassSprite, "", 20, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -34), new Vector2(56, 56),
                OpenSettingsModal);
            _hudMuteBtnImg = hudMute.GetComponent<Image>();
            _hudMuteBtnImg.color = new Color(0.03f, 0.05f, 0.10f, 0.56f);
            _hudMuteIcon = CreateIcon("Ic", hudMute.transform, _icPause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28, 28));

            // --- TOP BAND 2: Hairline 6px Asphalt-9 Race Progress Track (y = -132) & Whisper-Clean Stage Caption ---
            var progFrame = CreateSlicedFrame("TrackProgressFrame", _hudPanel.transform, _a9FlatGlassSprite,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-10, -132), new Vector2(920, 8));
            progFrame.color = new Color(0.03f, 0.05f, 0.10f, 0.55f);
            progFrame.raycastTarget = false;

            var progTrack = CreateRect("TrackInner", progFrame.transform,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(904, 4));
            var fill = CreateSimpleImage("Fill", progTrack.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            fill.type = Image.Type.Sliced;
            fill.color = ColCyanNeon;
            fill.raycastTarget = false;
            _progressFill = fill.rectTransform;

            _hudProgressEndIcon = CreateIcon("FinFlag3D", progFrame.transform, _icFlag, new Vector2(1, 0.5f), new Vector2(18, 2), new Vector2(28, 28));

            _rivalDots = new RectTransform[7];
            Color[] dotCols =
            {
                new Color(0.28f, 0.68f, 1f), new Color(1.0f, 0.34f, 0.30f), new Color(1f, 0.80f, 0.2f),
                new Color(0.20f, 0.88f, 0.52f), new Color(0.78f, 0.38f, 1.0f), new Color(1f, 0.54f, 0.16f),
                ColGold
            };
            for (int i = 0; i < _rivalDots.Length; i++)
            {
                var rd = CreateCircle($"RivalDot_{i}", progTrack.transform, dotCols[i], new Vector2(0, 0.5f), Vector2.zero, i == 6 ? 15 : 11);
                rd.raycastTarget = false;
                _rivalDots[i] = rd.rectTransform;
            }
            var pd = CreateCircle("PlayerDot", progTrack.transform, Color.white, new Vector2(0, 0.5f), Vector2.zero, 20);
            pd.raycastTarget = false;
            var pdCore = CreateCircle("PlayerCore", pd.transform, ColCyanNeon, new Vector2(0.5f, 0.5f), Vector2.zero, 11);
            pdCore.raycastTarget = false;
            _playerDot = pd.rectTransform;

            _hudLevelLabel = CreateGameText("HudLvLabel", _hudPanel.transform, "MÀN 1-1 • ĐUA TỐC ĐỘ", 16, new Color(0.76f, 0.84f, 0.94f, 0.78f), TextAnchor.MiddleCenter);
            _hudLevelLabel.rectTransform.anchorMin = new Vector2(0.5f, 1); _hudLevelLabel.rectTransform.anchorMax = new Vector2(0.5f, 1);
            _hudLevelLabel.rectTransform.pivot = new Vector2(0.5f, 1); _hudLevelLabel.rectTransform.anchoredPosition = new Vector2(0, -148);
            _hudLevelLabel.rectTransform.sizeDelta = new Vector2(720, 24);

            // --- TOP BAND 3: Mutually-Exclusive Center Event Slot (y = [-274 .. -364]: BossBar OR ModeTimer OR FinalSprint!) ---
            var fsBg = CreateSlicedFrame("FinalSprintRibbon", _hudPanel.transform, _ribbonRed,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -278), new Vector2(464, 70));
            fsBg.raycastTarget = false;
            var fsTxt = CreateGameText("FSTxt", fsBg.transform, "NƯỚC RÚT 150M CUỐI!", 25, Color.white, TextAnchor.MiddleCenter);
            StretchRect(fsTxt.rectTransform, 18, 18, 2, 0);
            _finalSprintBannerGo = fsBg.gameObject;
            _finalSprintBannerGo.SetActive(false);

            _modeTimerBg = CreateSlicedFrame("ModeTimerRibbon", _hudPanel.transform, _ribbonRed,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -278), new Vector2(480, 70));
            _modeTimerBg.raycastTarget = false;
            _modeTimerText = CreateGameText("ModeTimerTxt", _modeTimerBg.transform, "LOẠI SAU 9.0s", 24, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_modeTimerText.rectTransform, 18, 18, 2, 0);
            _modeTimerGo = _modeTimerBg.gameObject;
            _modeTimerGo.SetActive(false);

            var bossPanel = CreateSlicedFrame("BossHpPlaque", _hudPanel.transform, _panelCarbonRed,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -274), new Vector2(610, 90));
            bossPanel.raycastTarget = false;
            CreateIcon("BossCr3D", bossPanel.transform, _icCrown, new Vector2(0, 1), new Vector2(34, -26), new Vector2(40, 40));
            _bossBarTitle = CreateGameText("BossTitle", bossPanel.transform, "TRÙM VUA ALEX • GIÁP 3/3", 20, ColGold, TextAnchor.MiddleCenter);
            StretchRect(_bossBarTitle.rectTransform, 60, 20, 44, 10);
            var hpBg = CreateSlicedFrame("BossHpBg", bossPanel.transform, _pillCurrencyDark,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(540, 24));
            hpBg.raycastTarget = false;
            var hpFill = CreateSimpleImage("BossHpFill", hpBg.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(532, -8));
            hpFill.type = Image.Type.Sliced;
            hpFill.color = ColFlame;
            hpFill.raycastTarget = false;
            _bossHpFillRect = hpFill.rectTransform;
            _bossBarGo = bossPanel.gameObject;
            _bossBarGo.SetActive(false);

            // --- TOP BAND 4: Disjoint Left & Right Status Ribbons (y = [-374 .. -438]: Fever Left [28..332], Powerup/Cryo Right [748..1052]) ---
            _feverBadgeBg = CreateSlicedFrame("FeverRibbon", _hudPanel.transform, _ribbonGold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -374), new Vector2(304, 64));
            _feverBadgeBg.raycastTarget = false;
            _feverBadgeText = CreateGameText("FeverTxt", _feverBadgeBg.transform, "COMBO x2", 23, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_feverBadgeText.rectTransform, 16, 16, 2, 0);
            _feverBadgeGo = _feverBadgeBg.gameObject;
            _feverBadgeGo.SetActive(false);

            _powerupBadgeBg = CreateSlicedFrame("PowerupRibbon", _hudPanel.transform, _ribbonGreen,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -374), new Vector2(304, 64));
            _powerupBadgeBg.raycastTarget = false;
            _powerupBadgeIcon = CreateIcon("PuIc", _powerupBadgeBg.transform, _icShield, new Vector2(0, 0.5f), new Vector2(34, 2), new Vector2(46, 46));
            _powerupBadgeText = CreateGameText("PowerupTxt", _powerupBadgeBg.transform, "KHIÊN 7s", 21, Color.white, TextAnchor.MiddleLeft);
            StretchRect(_powerupBadgeText.rectTransform, 66, 14, 2, 0);
            _powerupBadgeGo = _powerupBadgeBg.gameObject;
            _powerupBadgeGo.SetActive(false);

            // --- MID ZONE: Dynamic Action Callout (0.68f clear above road coins!) & Curved 180-Deg Launch Tachometer Cockpit ---
            var calloutGo = CreateRect("Callout", _hudPanel.transform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 136));
            _calloutRect = calloutGo.GetComponent<RectTransform>();
            _calloutRect.localRotation = Quaternion.Euler(0, 0, -1.5f);
            _calloutGroup = calloutGo.AddComponent<CanvasGroup>();
            _calloutGroup.alpha = 0f;
            _calloutGroup.blocksRaycasts = false;
            _calloutText = CreateGameText("CalloutTxt", calloutGo.transform, "", 54, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_calloutText.rectTransform, 0, 0, 0, 0);

            // Curved 180-Deg Smoked-Glass Motorsport Launch Tachometer + 3D F1 Start-Light Gantry (Transparent open center, positioned in lower cockpit!)
            _rocketStartGo = CreateRect("RocketLaunchTachRig", _hudPanel.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 336f), new Vector2(460f, 334f));

            // 3-Pod F1 Start-Light Gantry Bar right above the Tachometer Crest
            var gantryPod = CreateSlicedFrame("F1StartGantryPod", _rocketStartGo.transform, _pillCurrencyDark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(204f, 58f));
            gantryPod.raycastTarget = false;
            for (int l = 0; l < 3; l++)
            {
                var li = CreateSimpleImage($"F1Light_{l}", gantryPod.transform, _spF1LightOff != null ? _spF1LightOff : _circleSprite,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((l - 1) * 56f, 0f), new Vector2(44f, 44f));
                li.raycastTarget = false;
                _rocketF1LightImgs[l] = li;
            }

            // 420x420 Centered 180-Deg Tachometer Hub placed at y = 70 from bottom of _rocketStartGo (clean gap above status pill & below gantry!)
            var dialHub = CreateRect("LaunchTachDialHub", _rocketStartGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(420f, 420f));

            var archBg = CreateSimpleImage("LaunchArchDial", dialHub.transform, _spLaunchTachArch,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 420f));
            archBg.raycastTarget = false;

            _rocketSweetArcImg = CreateSimpleImage("SweetSpotArc", dialHub.transform, _spLaunchArcMask,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 420f));
            _rocketSweetArcImg.type = Image.Type.Filled;
            _rocketSweetArcImg.fillMethod = Image.FillMethod.Radial360;
            _rocketSweetArcImg.fillOrigin = (int)Image.Origin360.Left;
            _rocketSweetArcImg.fillClockwise = true;
            _rocketSweetArcImg.fillAmount = 0.15f;
            _rocketSweetArcImg.color = new Color(0.16f, 0.96f, 0.48f, 0.88f);
            _rocketSweetArcImg.raycastTarget = false;

            _rocketRedArcImg = CreateSimpleImage("RedlineArc", dialHub.transform, _spLaunchArcMask,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 420f));
            _rocketRedArcImg.type = Image.Type.Filled;
            _rocketRedArcImg.fillMethod = Image.FillMethod.Radial360;
            _rocketRedArcImg.fillOrigin = (int)Image.Origin360.Left;
            _rocketRedArcImg.fillClockwise = true;
            _rocketRedArcImg.fillAmount = 0.06f;
            _rocketRedArcImg.color = new Color(1.00f, 0.24f, 0.20f, 0.88f);
            _rocketRedArcImg.raycastTarget = false;

            _rocketLiveArcImg = CreateSimpleImage("LiveSweepArc", dialHub.transform, _spLaunchArcMask,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 420f));
            _rocketLiveArcImg.type = Image.Type.Filled;
            _rocketLiveArcImg.fillMethod = Image.FillMethod.Radial360;
            _rocketLiveArcImg.fillOrigin = (int)Image.Origin360.Left;
            _rocketLiveArcImg.fillClockwise = true;
            _rocketLiveArcImg.fillAmount = 0f;
            _rocketLiveArcImg.color = new Color(0.22f, 0.90f, 1.00f, 0.42f);
            _rocketLiveArcImg.raycastTarget = false;

            _rocketRpmNumTxt = CreateGameText("RpmDigital", dialHub.transform, "0 RPM", 21, Color.white, TextAnchor.MiddleCenter);
            _rocketRpmNumTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _rocketRpmNumTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _rocketRpmNumTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _rocketRpmNumTxt.rectTransform.anchoredPosition = new Vector2(0f, 64f);
            _rocketRpmNumTxt.rectTransform.sizeDelta = new Vector2(210f, 34f);

            _rocketNeedleImg = CreateSimpleImage("LaunchNeedle3D", dialHub.transform, _spLaunchNeedle,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 420f));
            _rocketNeedleImg.raycastTarget = false;
            _rocketNeedleRect = _rocketNeedleImg.rectTransform;
            _rocketNeedleRect.localRotation = Quaternion.Euler(0f, 0f, 90f);

            _rocketPromptPillImg = CreateSlicedFrame("LaunchStatusPill", _rocketStartGo.transform, _pillCurrencyDark,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(436f, 44f));
            _rocketPromptPillImg.raycastTarget = false;
            _rocketPromptTxt = CreateGameText("RkPrompt", _rocketPromptPillImg.transform, "GIỮ GA ĐƯA KIM VÀO VÙNG XANH!", 17, ColGold, TextAnchor.MiddleCenter);
            StretchRect(_rocketPromptTxt.rectTransform, 16, 16, 2, 2);

            _rocketStartGo.SetActive(false);

            // =========================================================================
            // ASPHALT 9 FLAT MINIMALIST SPLIT-SCREEN TOUCH INDICATORS (Zero round buttons!)
            // - Entire Left Half of screen = Brake / Drift (Double-Tap = 360° Spin Knockdown!)
            // - Entire Right Half of screen = Nitro (Double-Tap / Full = Purple Shockwave!)
            // =========================================================================
            _a9SplitZonesRootGo = CreateFullRect("A9SplitTouchZonesHud", _hudPanel.transform);

            _a9LeftEdgePulseImg = CreateSimpleImage("LeftEdgePulse", _a9SplitZonesRootGo.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(6, 460));
            _a9LeftEdgePulseImg.color = new Color(1f, 0.42f, 0.12f, 0f);
            _a9LeftEdgePulseImg.raycastTarget = false;

            _a9RightEdgePulseImg = CreateSimpleImage("RightEdgePulse", _a9SplitZonesRootGo.transform, _fallbackSprite,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(6, 460));
            _a9RightEdgePulseImg.color = new Color(0.18f, 0.90f, 1f, 0f);
            _a9RightEdgePulseImg.raycastTarget = false;

            // Bottom-Left Minimalist Translucent Strip (Hold Left Half = Drift + Nitro Charge; 2x Left = 360° Spin!)
            _a9LeftZoneBgImg = CreateSlicedFrame("A9LeftPedalStrip", _a9SplitZonesRootGo.transform, _a9FlatGlassSprite,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(252, 62));
            _a9LeftZoneBgImg.color = new Color(0.03f, 0.05f, 0.10f, 0.36f);
            _a9LeftZoneBgImg.raycastTarget = false;

            _a9LeftZoneBarImg = CreateSimpleImage("A9LeftAccent", _a9LeftZoneBgImg.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 3));
            _a9LeftZoneBarImg.color = new Color(1f, 0.58f, 0.18f, 0.72f);
            _a9LeftZoneBarImg.raycastTarget = false;

            _a9LeftZoneIconImg = CreateIcon("A9LeftIc", _a9LeftZoneBgImg.transform, _icBrakes, new Vector2(0, 0.5f), new Vector2(26, 1), new Vector2(30, 30));
            _a9LeftZoneTitleTxt = CreateGameText("A9LeftTitle", _a9LeftZoneBgImg.transform, "GIỮ TRÁI • DRIFT", 16, Color.white, TextAnchor.LowerLeft);
            StretchRect(_a9LeftZoneTitleTxt.rectTransform, 48, 8, 27, 4);
            _a9LeftZoneSubTxt = CreateGameText("A9LeftSub", _a9LeftZoneBgImg.transform, "SẠC NITRO • 2X XOAY 360°", 12, new Color(0.78f, 0.88f, 1f, 0.80f), TextAnchor.UpperLeft);
            StretchRect(_a9LeftZoneSubTxt.rectTransform, 48, 8, 5, 33);

            // Bottom-Right Flat Smoked-Glass [NITRO] Button (1-Tap = Fire Nitro / Shockwave + Hold = Keep Driving seamlessly!)
            _a9RightZoneBgImg = CreateSlicedFrame("A9RightPedalStrip", _a9SplitZonesRootGo.transform, _a9FlatGlassSprite,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(252, 62));
            _a9RightZoneBgImg.color = new Color(0.03f, 0.06f, 0.12f, 0.46f);
            _a9RightZoneBgImg.raycastTarget = true;

            var rightNitroTrig = _a9RightZoneBgImg.gameObject.AddComponent<EventTrigger>();
            AddHoldEventTrigger(rightNitroTrig, EventTriggerType.PointerDown, () =>
            {
                if (_gm != null && _gm.PlayerBike != null)
                {
                    _gm.PlayerBike.SetRightNitroHudHeld(true);
                    _gm.PlayerBike.TryActivateManualNitro();
                }
            });
            Action releaseRightNitro = () =>
            {
                if (_gm != null && _gm.PlayerBike != null)
                    _gm.PlayerBike.SetRightNitroHudHeld(false);
            };
            AddHoldEventTrigger(rightNitroTrig, EventTriggerType.PointerUp, releaseRightNitro);
            AddHoldEventTrigger(rightNitroTrig, EventTriggerType.PointerExit, releaseRightNitro);
            AddHoldEventTrigger(rightNitroTrig, EventTriggerType.Cancel, releaseRightNitro);

            _a9RightZoneBarImg = CreateSimpleImage("A9RightAccent", _a9RightZoneBgImg.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 3));
            _a9RightZoneBarImg.color = new Color(0.14f, 0.88f, 1.00f, 0.75f);
            _a9RightZoneBarImg.raycastTarget = false;

            _a9RightZoneIconImg = CreateIcon("A9RightIc", _a9RightZoneBgImg.transform, _icBolt, new Vector2(1, 0.5f), new Vector2(-26, 1), new Vector2(30, 30));
            _a9RightZoneTitleTxt = CreateGameText("A9RightTitle", _a9RightZoneBgImg.transform, "[NITRO] BẤM / 2X PHẢI", 16, Color.white, TextAnchor.LowerRight);
            StretchRect(_a9RightZoneTitleTxt.rectTransform, 8, 48, 27, 4);
            _a9RightZoneSubTxt = CreateGameText("A9RightSub", _a9RightZoneBgImg.transform, "GIỮ NỬA PHẢI: GA & TỰ LÁI", 12, new Color(0.78f, 0.88f, 1f, 0.80f), TextAnchor.UpperRight);
            StretchRect(_a9RightZoneSubTxt.rectTransform, 8, 48, 5, 33);

            // Flat Slipstream Badge
            var draftBg = CreateSlicedFrame("DraftRibbon", _hudPanel.transform, _a9FlatGlassSprite,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(196, 38));
            draftBg.color = new Color(0.04f, 0.24f, 0.44f, 0.65f);
            draftBg.raycastTarget = false;
            var draftTxt = CreateGameText("DraftTxt", draftBg.transform, "NÚP GIÓ +NITRO", 16, ColCyanNeon, TextAnchor.MiddleCenter);
            StretchRect(draftTxt.rectTransform, 10, 10, 2, 2);
            _draftBadgeGo = draftBg.gameObject;
            _draftBadgeGo.SetActive(false);

            // Always-Visible Flat Smoked-Glass Asphalt-9 [ATK] Button (Docked cleanly above Right Nitro Strip: 1-Tap Weapon Fire / 360° Knockdown!)
            var weaponBtn = CreateSpriteButton("TacticalWeaponSlamBtn", _hudPanel.transform, _a9FlatGlassSprite, "", 17, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 96), new Vector2(252, 66),
                () => { if (_gm != null) _gm.TryTriggerAttackAction(); }, idlePulse: false);
            var atkHoldTrig = weaponBtn.gameObject.AddComponent<EventTrigger>();
            AddHoldEventTrigger(atkHoldTrig, EventTriggerType.PointerDown, () => { if (_gm?.PlayerBike != null) _gm.PlayerBike.SetAtkHudHeld(true); });
            Action releaseAtkHold = () => { if (_gm?.PlayerBike != null) _gm.PlayerBike.SetAtkHudHeld(false); };
            AddHoldEventTrigger(atkHoldTrig, EventTriggerType.PointerUp, releaseAtkHold);
            AddHoldEventTrigger(atkHoldTrig, EventTriggerType.PointerExit, releaseAtkHold);
            AddHoldEventTrigger(atkHoldTrig, EventTriggerType.Cancel, releaseAtkHold);
            _tacticalWeaponGo = weaponBtn.gameObject;
            _tacticalWeaponBtn = weaponBtn;
            _tacticalWeaponJuice = weaponBtn.GetComponent<BikeRunButtonJuice>();
            _tacticalWeaponBg = weaponBtn.GetComponent<Image>();
            _tacticalWeaponBg.color = new Color(0.04f, 0.07f, 0.14f, 0.50f);
            _tacticalWeaponAccentBar = CreateSimpleImage("WpnAccent", weaponBtn.transform, _fallbackSprite,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 3));
            _tacticalWeaponAccentBar.color = ColFlame;
            _tacticalWeaponAccentBar.raycastTarget = false;
            _tacticalWeaponIcon = CreateIcon("WpnIc", weaponBtn.transform, _icHammerThrow, new Vector2(1, 0.5f), new Vector2(-28, 1), new Vector2(36, 36));
            _tacticalWeaponTxt = CreateGameText("WpnTxt", weaponBtn.transform, "ATK • XOAY 360°", 17, Color.white, TextAnchor.LowerRight);
            StretchRect(_tacticalWeaponTxt.rectTransform, 10, 54, 28, 4);
            _tacticalWeaponSubTxt = CreateGameText("WpnSubTxt", weaponBtn.transform, "HÚC ĐỊCH & GẠT ĐẠN", 13, new Color(0.80f, 0.88f, 1f, 0.80f), TextAnchor.UpperRight);
            StretchRect(_tacticalWeaponSubTxt.rectTransform, 10, 54, 5, 36);
            _tacticalWeaponGo.SetActive(false);

            // Manual-Mode Fallback Nitro Button (Hidden by default in Asphalt-9 TouchDrive mode!)
            var nitroCluster = CreateRect("NitroTurbineCluster", _hudPanel.transform,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-124, 124), new Vector2(188, 188));
            _manualNitroBtnClusterGo = nitroCluster;

            var nitroRingBg = CreateSimpleImage("NitroRadialTrack", nitroCluster.transform, _nitroRingTrack,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(188, 188));
            nitroRingBg.raycastTarget = false;

            _nitroRadialFillImg = CreateSimpleImage("NitroRadialFill", nitroCluster.transform, _nitroRingFill,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(188, 188));
            _nitroRadialFillImg.type = Image.Type.Filled;
            _nitroRadialFillImg.fillMethod = Image.FillMethod.Radial360;
            _nitroRadialFillImg.fillOrigin = (int)Image.Origin360.Top;
            _nitroRadialFillImg.fillClockwise = true;
            _nitroRadialFillImg.fillAmount = 0.25f;
            _nitroRadialFillImg.color = ColCyanNeon;
            _nitroRadialFillImg.raycastTarget = false;

            _nitroFireBtn = CreateSpriteButton("NitroSlamBtn", nitroCluster.transform, _rndGrey, "", 24, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(148, 148),
                () => { if (_gm.PlayerBike != null) _gm.PlayerBike.TryActivateManualNitro(); });
            _nitroFireImg = _nitroFireBtn.GetComponent<Image>();
            _nitroBtnJuice = _nitroFireBtn.GetComponent<BikeRunButtonJuice>();
            _nitroCenterIcon = CreateIcon("NitroCan3D", _nitroFireBtn.transform, _icNitroCan, new Vector2(0.5f, 1f), new Vector2(0, -48), new Vector2(54, 54));
            _nitroFireText = CreateGameText("NitroTxt", _nitroFireBtn.transform, "25%", 21, Color.white, TextAnchor.MiddleCenter);
            _nitroFireText.rectTransform.anchorMin = new Vector2(0, 0); _nitroFireText.rectTransform.anchorMax = new Vector2(1, 0);
            _nitroFireText.rectTransform.pivot = new Vector2(0.5f, 0); _nitroFireText.rectTransform.anchoredPosition = new Vector2(0, 18);
            _nitroFireText.rectTransform.sizeDelta = new Vector2(-14, 30);
            _manualNitroBtnClusterGo.SetActive(false);

            // --- OPEN CENTER ROAD: Minimalist Flat Threat Bar & Whisper-Light Auto-Fading Hint ---
            _rearRadarBg = CreateSlicedFrame("RearThreatRibbon", _hudPanel.transform, _a9FlatGlassSprite,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 102), new Vector2(440, 44));
            _rearRadarBg.color = new Color(0.55f, 0.08f, 0.08f, 0.66f);
            _rearRadarBg.raycastTarget = false;
            _rearRadarText = CreateGameText("RearThreatTxt", _rearRadarBg.transform, "!! ĐỐI THỦ ÁP SÁT !!", 17, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_rearRadarText.rectTransform, 14, 14, 2, 2);
            _rearRadarGo = _rearRadarBg.gameObject;
            _rearRadarGo.SetActive(false);

            var hintPill = CreateSlicedFrame("HintPlaque", _hudPanel.transform, _a9FlatGlassSprite,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 158), new Vector2(510, 46));
            hintPill.color = new Color(0.03f, 0.06f, 0.12f, 0.48f);
            hintPill.raycastTarget = false;
            _hintGroup = hintPill.gameObject.AddComponent<CanvasGroup>();
            _hintGroup.blocksRaycasts = false;
            _hintText = CreateGameText("HintTxt", hintPill.transform, "TRÁI: DRIFT (2X XOAY 360°)  •  PHẢI: NITRO (2X SHOCKWAVE)", 15, ColCyanNeon, TextAnchor.MiddleCenter);
            StretchRect(_hintText.rectTransform, 14, 14, 2, 2);

            var steerTrack = CreateSlicedFrame("ThumbSteerBar", _hudPanel.transform, _pillCurrencyDark,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 366), new Vector2(348, 26));
            steerTrack.raycastTarget = false;
            _thumbSteerRoot = steerTrack.gameObject;
            var knob = CreateSimpleImage("ThumbSteerKnob", steerTrack.transform, _rndYellow,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
            knob.raycastTarget = false;
            _thumbKnobRect = knob.rectTransform;
            _thumbSteerRoot.SetActive(false);
        }

        // =========================================================================
        // 3. 3D FINISH-LINE HERO SHOWCASE & MOTORSPORT TELEMETRY PODIUM SCREEN
        //    - Upper 42% viewport kept open so FinishOrbit camera showcases 3D Rider, Bike & Fireworks!
        //    - Unified Smoked-Glass & Raytraced 3D Icons matching the Main Lobby 100%!
        // =========================================================================
        private void BuildChampionshipResultScreen(Transform parent)
        {
            _resultPanel = CreateFullRect("ResultPodiumPanel", parent);

            // Subtle atmospheric tint + bottom grounding vignette so 3D Rider & Finish-Line Fireworks stay clearly visible!
            var dimmerGo = CreateRect("FullBleedDimmer", _resultPanel.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3000f, 3000f));
            var dimmer = dimmerGo.AddComponent<Image>();
            dimmer.color = new Color(0.02f, 0.05f, 0.11f, 0.28f);

            var floorVig = CreateSimpleImage("PodiumFloorVignette", _resultPanel.transform, _vignetteBottomSprite,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(2600f, 1280f));
            floorVig.color = new Color(1f, 1f, 1f, 0.95f);
            floorVig.raycastTarget = false;
            _resultPanel.SetActive(false);

            // 1. TOP WINGED 18-DEG SKEWED CHAMPIONSHIP VICTORY RIBBON + GIANT ARCHED 3D HERO STARS!
            _resHeaderRibbon = CreateSlicedFrame("VictoryCrestBanner", _resultPanel.transform, _ribbonGold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(984f, 124f));

            _resHeaderIcon = CreateIcon("TrophyIc3D", _resHeaderRibbon.transform, _icTrophy,
                new Vector2(0f, 0.5f), new Vector2(68f, 10f), new Vector2(92f, 92f));

            var rankPill = CreateSlicedFrame("RankPill", _resHeaderRibbon.transform, _pillCurrencyDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(68f, 6f), new Vector2(104f, 30f));
            rankPill.raycastTarget = false;
            _resRankBadgeTxt = CreateGameText("RkNum", rankPill.transform, "#1 / 8", 16, ColGold, TextAnchor.MiddleCenter);
            StretchRect(_resRankBadgeTxt.rectTransform, 6, 6, 0, 0);

            _resRankTitle = CreateGameText("RankTitle", _resHeaderRibbon.transform, "CHIẾN THẮNG • HẠNG 1!", 40, Color.white, TextAnchor.LowerCenter);
            StretchRect(_resRankTitle.rectTransform, 128, 72, 48, 8);

            _resSubtitle = CreateGameText("Sub", _resHeaderRibbon.transform, "HOÀN THÀNH MÀN 1-1 • ĐÔ THỊ SKATE", 18, Color.white, TextAnchor.UpperCenter);
            StretchRect(_resSubtitle.rectTransform, 128, 72, 12, 74);

            // 3 GIANT RADIANT CHAMPIONSHIP 3D GOLD STARS (148px / 184px / 148px + Dark Velvet Contrast Arch + Rotating 12-Ray Golden Sunburst!)
            _starburstHaloSprite = CreateGoldenStarburstSprite(256);
            _starArchCrestSprite = CreateSoftOvalVignetteSprite(256, 128);

            var starCrestBg = CreateSimpleImage("StarContrastCrest", _resultPanel.transform, _starArchCrestSprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -244f), new Vector2(680f, 256f));
            starCrestBg.color = new Color(0.02f, 0.04f, 0.11f, 0.76f);
            starCrestBg.raycastTarget = false;
            _resStarCrestBackdropGo = starCrestBg.gameObject;

            float[] starXs   = { -180f, 0f, 180f };
            float[] starYs   = { -254f, -228f, -254f };
            float[] starSzs  = { 148f, 184f, 148f };
            float[] haloSzs  = { 276f, 344f, 276f };
            float[] starAngs = { 8f, 0f, -8f };
            for (int i = 0; i < 3; i++)
            {
                var haloImg = CreateSimpleImage($"ResStarHalo_{i}", _resultPanel.transform, _starburstHaloSprite,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(starXs[i], starYs[i]), new Vector2(haloSzs[i], haloSzs[i]));
                haloImg.color = new Color(1.0f, 0.86f, 0.24f, 0.94f);
                haloImg.raycastTarget = false;
                _resStarHaloImgs[i] = haloImg;
                _resStarHaloRects[i] = haloImg.rectTransform;

                _resStarImgs[i] = CreateIcon($"ResStar_{i}", _resultPanel.transform, _icStarFull,
                    new Vector2(0.5f, 1f), new Vector2(starXs[i], starYs[i]), new Vector2(starSzs[i], starSzs[i]));
                var starShadow = _resStarImgs[i].gameObject.AddComponent<Shadow>();
                starShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
                starShadow.effectDistance = new Vector2(0f, -8f);
                _resStarRects[i] = _resStarImgs[i].rectTransform;
                _resStarRects[i].localRotation = Quaternion.Euler(0f, 0f, starAngs[i]);
            }

            // 2. LOWER 45-DEG CHAMFERED MOTORSPORT PODIUM DECK (x = [32..1048], w = 1016, h = 684 -> huge open 3D hero viewport!)
            _resCardImg = CreateSlicedFrame("PodiumTelemetryDeck", _resultPanel.transform, _panelCarbonGold,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1016f, 684f));

            // Row A: 3 Chamfered Star-Challenge Shields (3 x 312 + 2 x 16 = 968px)
            float[] objXs = { -328f, 0f, 328f };
            for (int m = 0; m < 3; m++)
            {
                var objCard = CreateSlicedFrame($"StarMission_{m}", _resCardImg.transform, _panelCarbonGold,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(objXs[m], -16f), new Vector2(312f, 84f));
                objCard.raycastTarget = false;
                _resObjCardImgs[m] = objCard;

                _resObjStarImgs[m] = CreateIcon("St", objCard.transform, _icStarEmpty,
                    new Vector2(0f, 0.5f), new Vector2(34f, 2f), new Vector2(46f, 46f));
                _resObjTexts[m] = CreateGameText("ObjTxt", objCard.transform, "", 16, Color.white, TextAnchor.MiddleLeft);
                StretchRect(_resObjTexts[m].rectTransform, 64, 14, 10, 8);
            }

            // Row B: 3 Upright Collectible 3D Rarity Loot Shields (Gold Coins | Cyan Blueprints | Emerald Trophy & 5-Pip Gear Chest!)
            // Loot Shield 1: Gold Coins + League Trophy Rank
            var coinLootCard = CreateSlicedFrame("LootShieldCoins", _resCardImg.transform, _dockAmber,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-328f, -112f), new Vector2(312f, 194f));
            coinLootCard.raycastTarget = false;
            CreateIcon("CoinHero3D", coinLootCard.transform, _icCoin, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(68f, 68f));
            _resCoinsText = CreateGameText("LcCoinTxt", coinLootCard.transform, "+327 XU", 28, ColGold, TextAnchor.MiddleCenter);
            StretchRect(_resCoinsText.rectTransform, 16, 16, 54, 94);
            _resLeagueProgTxt = CreateGameText("MtLgTxt", coinLootCard.transform, "HẠNG ĐỒNG • 30/80 CÚP", 15, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_resLeagueProgTxt.rectTransform, 14, 14, 10, 146);

            // Loot Shield 2: Epic Cyan Tech Blueprints
            var bpLootCard = CreateSlicedFrame("LootShieldBlueprints", _resCardImg.transform, _dockCyan,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(312f, 194f));
            bpLootCard.raycastTarget = false;
            CreateIcon("BpHero3D", bpLootCard.transform, _icBlueprint, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(68f, 68f));
            _resBlueprintsText = CreateGameText("LcBpTxt", bpLootCard.transform, "+2 BẢN VẼ", 26, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_resBlueprintsText.rectTransform, 16, 16, 54, 94);
            _resBpSubText = CreateGameText("BpSubTxt", bpLootCard.transform, "TIẾN HÓA & ĐỘ CHIP XE", 15, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_resBpSubText.rectTransform, 14, 14, 10, 146);

            // Loot Shield 3: Emerald Gear Chest + 5 Slanted Power Pips + Cups Earned
            var chestLootCard = CreateSlicedFrame("LootShieldChest", _resCardImg.transform, _dockEmerald,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(328f, -112f), new Vector2(312f, 194f));
            chestLootCard.raycastTarget = false;
            _resChestProgIcon = CreateIcon("ChestHero3D", chestLootCard.transform, _icChest != null ? _icChest : _icCrown,
                new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(60f, 60f));
            _resTrophiesText = CreateGameText("LcCupTxt", chestLootCard.transform, "+30 CÚP ĐẤU", 22, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_resTrophiesText.rectTransform, 16, 16, 80, 76);
            for (int p = 0; p < 5; p++)
            {
                var pip = CreateSimpleImage($"ResChPip_{p}", chestLootCard.transform, _pipSlantSprite,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2((p - 2) * 48f, 62f), new Vector2(42f, 16f));
                pip.color = ColPipOff;
                pip.raycastTarget = false;
                _resChestPips[p] = pip;
            }
            _resChestProgTxt = CreateGameText("MtChTxt", chestLootCard.transform, "RƯƠNG PHỤ TÙNG • 1/5", 15, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_resChestProgTxt.rectTransform, 14, 14, 10, 146);

            // Row C: Sleek Angled Motorsport Telemetry Bar (4 Icon+Value Race Pods in 1 Compact Strip!)
            var teleBar = CreateSlicedFrame("RaceTelemetryStrip", _resCardImg.transform, _pillCurrencyDark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -318f), new Vector2(968f, 64f));
            teleBar.raycastTarget = false;
            _resTimeText      = BuildTelemetryStripPod(teleBar.transform, -360f, _icStopwatch != null ? _icStopwatch : _icGear, "41.2s", ColCyanNeon, out _);
            _resTakedownsText = BuildTelemetryStripPod(teleBar.transform, -120f, _icHammerThrow, "3 HẠ GỤC", ColFlame, out _);
            _resComboText     = BuildTelemetryStripPod(teleBar.transform,  120f, _icPower != null ? _icPower : _icBolt, "COMBO x5", ColGold, out _);
            _resPrStatText    = BuildTelemetryStripPod(teleBar.transform,  360f, _icBike, "LC 104", ColEmerald, out _resPrBikeIcon);

            // Row D: 2 Side-by-Side Chunky 3D Extruded Arcade Buttons (Tuning Garage / Claim 5/5 Chest | 2X Coins, 474 x 94 each)
            _resUpgradeJumpBtn = CreateSpriteButton("UpgradeJumpBtn", _resCardImg.transform, _rectBlue, "XƯỞNG ĐỘ XE (LC 104)", 21, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-247f, 162f), new Vector2(474f, 94f),
                OnPodiumSecondaryHookClicked);
            _resUpgradeJumpIcon = CreateIcon("WrIc3D", _resUpgradeJumpBtn.transform, _icWrench, new Vector2(0f, 0.5f), new Vector2(44f, 3f), new Vector2(52f, 52f));
            _resUpgradeJumpText = _resUpgradeJumpBtn.GetComponentInChildren<Text>();
            StretchRect(_resUpgradeJumpText.rectTransform, 80, 16, 8, 4);

            _resDoubleBtn = CreateSpriteButton("DoubleBtn", _resCardImg.transform, _rectYellow, "NHÂN ĐÔI THƯỞNG (X2 XU)", 21, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(247f, 162f), new Vector2(474f, 94f),
                () => _gm.ClaimDoubleRewardAd());
            CreateIcon("CoinBonusIc3D", _resDoubleBtn.transform, _icCoin, new Vector2(0f, 0.5f), new Vector2(44f, 3f), new Vector2(52f, 52f));
            _resDoubleImg = _resDoubleBtn.GetComponent<Image>();
            _resDoubleText = _resDoubleBtn.GetComponentInChildren<Text>();
            StretchRect(_resDoubleText.rectTransform, 80, 16, 8, 4);

            // Row E: Cockpit Navigation Footer (Home 132 | Replay 132 | Primary Next Stage CTA 672 -> Total 968px!)
            var homeBtn = CreateSpriteButton("HomePodiumBtn", _resCardImg.transform, _sqBlue, "", 28, Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 20f), new Vector2(132f, 126f),
                () => _gm.ReturnToHome());
            CreateIcon("HomeIc3D", homeBtn.transform, _icHome, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(62f, 62f));

            var replayBtn = CreateSpriteButton("ReplayPodiumBtn", _resCardImg.transform, _sqYellow, "", 28, Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(172f, 20f), new Vector2(132f, 126f),
                () => _gm.RetryLevel());
            CreateIcon("ReplayIc3D", replayBtn.transform, _icReplay != null ? _icReplay : _icFlag, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(58f, 58f));

            _resPrimaryBtn = CreateSpriteButton("NextRaceBtn", _resCardImg.transform, _rectGreen, "MÀN TIẾP THEO >>", 38, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(672f, 126f),
                () =>
                {
                    if (_gm.LastResult.ClearedStage && _gm.LastResult.LevelNumber < BikeRunProgression.MaxLevel)
                        _gm.PlayNextLevel();
                    else
                        _gm.RetryLevel();
                }, idlePulse: true);
            CreateIcon("NextFlag3D", _resPrimaryBtn.transform, _icFlag, new Vector2(0f, 0.5f), new Vector2(62f, 3f), new Vector2(62f, 62f));
            _resPrimaryImg = _resPrimaryBtn.GetComponent<Image>();
            _resPrimaryText = _resPrimaryBtn.GetComponentInChildren<Text>();
            StretchRect(_resPrimaryText.rectTransform, 102, 24, 10, 4);
            _podiumNextSheenRect = AttachAnimatedSheen(_resPrimaryBtn.transform, 672f, 126f);
        }

        // =========================================================================
        // 4. INTERACTIVE NEW-PLAYER TUTORIAL COACH + 4-PAGE VIETNAMESE HANDBOOK
        // =========================================================================
        private void BuildTutorialOverlayAndHandbook(Transform canvasTransform)
        {
            // A. Precision 9-Sliced Chamfered Button Focus Frame (hugs rectangular buttons cleanly; switches to 1:1 glass ring on round HUD buttons!)
            var ringImg = CreateSlicedFrame("TutorialTargetRing", canvasTransform, _spTutorialFocusFrame != null ? _spTutorialFocusFrame : _panelCarbonGold,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180, 130));
            ringImg.color = Color.white;
            ringImg.raycastTarget = false;
            _tutorialPulseRingImg = ringImg;
            _tutorialPulseRingGo = ringImg.gameObject;
            _tutorialPulseRingRect = ringImg.rectTransform;
            _tutorialPulseRingGo.SetActive(false);

            // A1b. Split-Screen Half-Zone Neon Spotlight (Visually teaches Left-Half Drift & Right-Half Nitro!)
            var halfSpotImg = CreateSlicedFrame("TutorialHalfZoneSpotlight", canvasTransform, _a9FlatGlassSprite != null ? _a9FlatGlassSprite : _fallbackSprite,
                new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(-24f, 640f));
            halfSpotImg.color = new Color(1f, 0.52f, 0.14f, 0.18f);
            halfSpotImg.raycastTarget = false;
            _tutorialHalfZoneSpotlightGo = halfSpotImg.gameObject;
            _tutorialHalfZoneSpotlightImg = halfSpotImg;
            _tutorialHalfZoneSpotlightRect = halfSpotImg.rectTransform;

            _tutorialHalfZoneBorderImg = CreateSlicedFrame("HalfZoneFocusBorder", halfSpotImg.transform,
                _spTutorialFocusFrame != null ? _spTutorialFocusFrame : _panelCarbonGold,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _tutorialHalfZoneBorderImg.color = new Color(1f, 0.78f, 0.25f, 0.85f);
            _tutorialHalfZoneBorderImg.raycastTarget = false;
            _tutorialHalfZoneSpotlightGo.SetActive(false);

            // A2. Realistic 3D Pointing-Hand Rig (Swipe Track + Subtle Glass Contact Wave + Realistic 3D Hand + Action Pill!)
            _tutorialGestureRootGo = CreateRect("TutorialFingerRig", canvasTransform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 420), new Vector2(40, 40));
            _tutorialGestureRootRect = _tutorialGestureRootGo.GetComponent<RectTransform>();

            var swipeTrack = CreateSlicedFrame("FingerSwipeTrack", _tutorialGestureRootGo.transform, _pillCurrencyDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(444, 30));
            swipeTrack.raycastTarget = false;
            var swipeGlow = CreateSimpleImage("SwipeLineGlow", swipeTrack.transform, _fallbackSprite,
                new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36, 5));
            swipeGlow.color = new Color(0.85f, 0.94f, 1.00f, 0.58f);
            swipeGlow.raycastTarget = false;
            _tutorialSwipeTrackGo = swipeTrack.gameObject;

            _tutorialTouchRippleImg = CreateSimpleImage("FingerTouchRipple", _tutorialGestureRootGo.transform, _spTouchRipple,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 88));
            _tutorialTouchRippleImg.raycastTarget = false;
            _tutorialTouchRippleRect = _tutorialTouchRippleImg.rectTransform;

            // Index fingertip in realistic 3D icon_hand_pointer.png is measured at exact UV pivot (0.3092, 0.7743)!
            _tutorialHandImg = CreateSimpleImage("PointingHandSprite", _tutorialGestureRootGo.transform, _icHandPointer,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.3092f, 0.7743f), Vector2.zero, new Vector2(134, 134));
            _tutorialHandImg.raycastTarget = false;
            _tutorialHandRect = _tutorialHandImg.rectTransform;

            var fingerTag = CreateSlicedFrame("FingerActionTag", _tutorialGestureRootGo.transform, _ribbonGold,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 82), new Vector2(316, 56));
            fingerTag.raycastTarget = false;
            _tutorialFingerTagRect = fingerTag.rectTransform;
            _tutorialFingerTagTxt = CreateGameText("FTagTxt", fingerTag.transform, "BẤM ĐỂ ĐUA!", 21, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_tutorialFingerTagTxt.rectTransform, 14, 14, 2, 0);

            _tutorialGestureRootGo.SetActive(false);

            // B. Symmetric Full-Width Coach Strip (1016px wide = exact alignment with Cup Banner & 4 Stage Cards [32..1048]!)
            var coachCard = CreateSlicedFrame("TutorialCoachBanner", canvasTransform, _panelCarbonGold,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -358), new Vector2(1016, 114));
            coachCard.raycastTarget = false;
            _tutorialCoachGo = coachCard.gameObject;
            _tutorialCoachRect = coachCard.rectTransform;
            _tutorialCoachGroup = _tutorialCoachGo.AddComponent<CanvasGroup>();

            var coachIc = CreateIcon("CoachHelpIc", coachCard.transform, _icHelp, new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(56, 56));
            coachIc.raycastTarget = false;

            _tutorialCoachTitleTxt = CreateGameText("CoachTitle", coachCard.transform, "HƯỚNG DẪN TÂN THỦ", 20, ColGold, TextAnchor.MiddleLeft);
            StretchRect(_tutorialCoachTitleTxt.rectTransform, 84, 174, 70, 8);

            _tutorialCoachBodyTxt = CreateGameText("CoachBody", coachCard.transform, "", 17, Color.white, TextAnchor.MiddleLeft);
            StretchRect(_tutorialCoachBodyTxt.rectTransform, 84, 22, 10, 44);

            var skipBtn = CreateSpriteButton("SkipTutBtn", coachCard.transform, _rectGrey, "BỎ QUA HD", 16, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -8), new Vector2(150, 36),
                () =>
                {
                    BikeRunTutorialDirector.SkipAllTutorials();
                    UpdateTutorialOverlay(0f);
                });
            _tutorialSkipBtnGo = skipBtn.gameObject;
            _tutorialCoachGo.SetActive(false);

            // C. Full 4-Slide Vietnamese Game Guide & Tutorial Replay Modal ('GUIDE ?' Dock Button!)
            _handbookModalGo = CreateFullRect("GameHandbookModal", canvasTransform);
            var scrimGo = CreateRect("FullBleedScrim", _handbookModalGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3000f, 3000f));
            var scrim = scrimGo.AddComponent<Image>();
            scrim.color = new Color(0.02f, 0.04f, 0.10f, 0.88f);

            var modalCard = CreateSlicedFrame("HandbookCard", _handbookModalGo.transform, _panelCarbonCyan,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(992, 1380));

            // Disjoint Top Row inside HandbookCard: HbRibbon x=[24..852], CloseHbBtn x=[880..972] (28px clear gap!)
            var hdrRibbon = CreateSlicedFrame("HbRibbon", modalCard.transform, _ribbonGold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -14), new Vector2(828, 96));
            CreateIcon("HbIc", hdrRibbon.transform, _icHelp, new Vector2(0, 0.5f), new Vector2(52, 2), new Vector2(60, 60));
            _hbHeaderTitleTxt = CreateGameText("HbTitle", hdrRibbon.transform, "1/4 • ĐIỀU KHIỂN & KỸ NĂNG", 28, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_hbHeaderTitleTxt.rectTransform, 94, 24, 4, 2);

            var closeBtn = CreateSpriteButton("CloseHbBtn", modalCard.transform, _sqRed, "", 28, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -16), new Vector2(92, 92),
                () => _handbookModalGo.SetActive(false));
            CreateIcon("X", closeBtn.transform, _icClose, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(46, 46));

            _hbSubHeaderTxt = CreateGameText("HbSub", modalCard.transform, "", 20, ColGold, TextAnchor.MiddleCenter);
            _hbSubHeaderTxt.rectTransform.anchorMin = new Vector2(0, 1); _hbSubHeaderTxt.rectTransform.anchorMax = new Vector2(1, 1);
            _hbSubHeaderTxt.rectTransform.pivot = new Vector2(0.5f, 1); _hbSubHeaderTxt.rectTransform.anchoredPosition = new Vector2(0, -120);
            _hbSubHeaderTxt.rectTransform.sizeDelta = new Vector2(-64, 48);

            Color[] bulletColors = { ColEmerald, ColCyanNeon, ColGold, ColFlame };
            for (int b = 0; b < 4; b++)
            {
                var bCard = CreateSlicedFrame($"LessonRow_{b}", modalCard.transform, _panelCarbonSteel,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180 - b * 232f), new Vector2(924, 216));
                bCard.raycastTarget = false;

                _hbBulletTitles[b] = CreateGameText("BT", bCard.transform, "", 23, bulletColors[b], TextAnchor.MiddleLeft);
                StretchRect(_hbBulletTitles[b].rectTransform, 24, 24, 166, 12);

                _hbBulletBodies[b] = CreateGameText("BB", bCard.transform, "", 19, Color.white, TextAnchor.UpperLeft);
                StretchRect(_hbBulletBodies[b].rectTransform, 24, 24, 14, 56);
            }

            // Bottom Navigation + Replay Interactive Tutorial CTA!
            var prevPg = CreateSpriteButton("PrevHbBtn", modalCard.transform, _sqYellow, "", 24, Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(34, 134), new Vector2(114, 94),
                () => CycleHandbookPage(-1));
            CreateIcon("L", prevPg.transform, _icLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(52, 52));

            _hbPageIndicatorTxt = CreateGameText("PgInd", modalCard.transform, "TRANG 1 / 4", 26, ColCyanNeon, TextAnchor.MiddleCenter);
            _hbPageIndicatorTxt.rectTransform.anchorMin = new Vector2(0, 0); _hbPageIndicatorTxt.rectTransform.anchorMax = new Vector2(0, 0);
            _hbPageIndicatorTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f); _hbPageIndicatorTxt.rectTransform.anchoredPosition = new Vector2(246, 181);
            _hbPageIndicatorTxt.rectTransform.sizeDelta = new Vector2(196, 60);

            var nextPg = CreateSpriteButton("NextHbBtn", modalCard.transform, _sqYellow, "", 24, Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(344, 134), new Vector2(114, 94),
                () => CycleHandbookPage(1));
            CreateIcon("R", nextPg.transform, _icRight, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(52, 52));

            CreateSpriteButton("ReplayTutBtn", modalCard.transform, _rectBlue, "BẬT LẠI HD TƯƠNG TÁC", 22, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-34, 134), new Vector2(476, 94),
                () =>
                {
                    BikeRunTutorialDirector.ResetInteractiveTutorials();
                    _handbookModalGo.SetActive(false);
                    BikeRunTutorialDirector.NotifyLobbyShown(_activeTab, _garageSubTab);
                    RefreshHome();
                });

            CreateSpriteButton("GotItHbBtn", modalCard.transform, _rectGreen, "ĐÃ HIỂU! VÀO ĐUA NGAY >>", 30, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(924, 96),
                () => _handbookModalGo.SetActive(false));

            _handbookModalGo.SetActive(false);
        }

        // =========================================================================
        // 5. DEDICATED MOTORSPORT SETTINGS & MID-RACE PAUSE SCREEN (VIETNAMESE / ENGLISH)
        // =========================================================================
        private void BuildSettingsModal(Transform canvasTransform)
        {
            _settingsModalGo = CreateFullRect("GameSettingsModal", canvasTransform);
            var scrimGo = CreateRect("SettingsScrim", _settingsModalGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3000f, 3000f));
            var scrim = scrimGo.AddComponent<Image>();
            scrim.color = new Color(0.02f, 0.04f, 0.10f, 0.88f);

            var card = CreateSlicedFrame("SettingsCard", _settingsModalGo.transform, _panelCarbonCyan,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(992, 1328));

            // Disjoint Top Header Row: SettingsRibbon x=[24..852], CloseSettingsBtn x=[880..972] (28px clear gap!)
            _settingsHeaderRibbonImg = CreateSlicedFrame("SettingsRibbon", card.transform, _ribbonGold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -16), new Vector2(828, 94));
            _settingsHeaderIconImg = CreateIcon("SetHdrIc", _settingsHeaderRibbonImg.transform, _icSettings, new Vector2(0, 0.5f), new Vector2(52, 2), new Vector2(58, 58));
            _settingsHeaderTitleTxt = CreateGameText("SetHdrTitle", _settingsHeaderRibbonImg.transform, "CÀI ĐẶT HỆ THỐNG", 30, Color.white, TextAnchor.MiddleCenter);
            StretchRect(_settingsHeaderTitleTxt.rectTransform, 94, 24, 4, 2);

            var closeBtn = CreateSpriteButton("CloseSettingsBtn", card.transform, _sqRed, "", 28, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -17), new Vector2(92, 92),
                CloseSettingsModal);
            CreateIcon("X", closeBtn.transform, _icClose, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(46, 46));

            // Row 1 (y = -126): NGÔN NGỮ HIỂN THỊ / LANGUAGE (Tiếng Việt <-> English!)
            BuildSettingsCycleRow(card.transform, -126f, _icLanguage, "NGÔN NGỮ HIỂN THỊ",
                out _setLangSubTxt, out _setLangValTxt,
                () => BikeRunSettings.ToggleLanguage(), () => BikeRunSettings.ToggleLanguage(), highlightGoldFrame: true);

            // Row 2 (y = -250): ÂM LƯỢNG HIỆU ỨNG
            BuildSettingsVolumeRow(card.transform, -250f, _icAudioOn, "ÂM LƯỢNG HIỆU ỨNG",
                out _setSfxSubTxt, _setSfxPips,
                () => AdjustSfxVolume(-1), () => AdjustSfxVolume(1));

            // Row 3 (y = -374): ĐỘNG CƠ & TIẾNG GIÓ
            BuildSettingsVolumeRow(card.transform, -374f, _icNitroCan, "ĐỘNG CƠ & TIẾNG GIÓ",
                out _setAmbSubTxt, _setAmbPips,
                () => AdjustAmbientVolume(-1), () => AdjustAmbientVolume(1));

            // Row 4 (y = -498): ĐỘ NHẠY TAY LÁI
            BuildSettingsCycleRow(card.transform, -498f, _icBike, "ĐỘ NHẠY TAY LÁI",
                out _setSteerSubTxt, out _setSteerValTxt,
                () => CycleSteerSensitivity(-1), () => CycleSteerSensitivity(1));

            // Row 5 (y = -622): ĐỒ HỌA & KHUNG HÌNH
            BuildSettingsCycleRow(card.transform, -622f, _icBolt, "ĐỒ HỌA & KHUNG HÌNH",
                out _setGfxSubTxt, out _setGfxValTxt,
                () => CycleGraphicsQuality(-1), () => CycleGraphicsQuality(1));

            // Row 6 (y = -746): RUNG CHẤN VA CHẠM
            BuildSettingsToggleRow(card.transform, -746f, _icHammerThrow, "RUNG CHẤN VA CHẠM",
                out _setShakeSubTxt, out _setShakeBtnImg, out _setShakeBtnTxt,
                ToggleCameraShakeSetting);

            // Row 7 (y = -870): CHẾ ĐỘ LÁI XE (TỰ LÁI ASPHALT <-> LÁI THỦ CÔNG!)
            BuildSettingsToggleRow(card.transform, -870f, _icBrakes, "CHẾ ĐỘ LÁI XE",
                out _setGuideSubTxt, out _setGuideBtnImg, out _setGuideBtnTxt,
                ToggleAutoDriveSetting);

            // --- CONTEXTUAL FOOTER A: LOBBY MODE (Replay Tutorial + Safe 2-Tap Reset + Save & Close) ---
            _settingsLobbyFooterGo = CreateFullRect("SettingsLobbyFooter", card.transform);
            var verStrip = CreateSlicedFrame("SettingsVerStrip", _settingsLobbyFooterGo.transform, _pillCurrencyDark,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 244), new Vector2(936, 54));
            verStrip.raycastTarget = false;
            var verTxt = CreateGameText("VerTxt", verStrip.transform, "BIKER RUN 3D PRO • BẢN SONG NGỮ ANH-VIỆT • TỰ ĐỘNG LƯU", 16, ColSteelText, TextAnchor.MiddleCenter);
            StretchRect(verTxt.rectTransform, 18, 18, 4, 4);

            CreateSpriteButton("ReplayTutSettingsBtn", _settingsLobbyFooterGo.transform, _rectBlue, "BẬT LẠI HƯỚNG DẪN", 22, Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 136), new Vector2(454, 90),
                () =>
                {
                    BikeRunTutorialDirector.ResetInteractiveTutorials();
                    CloseSettingsModal();
                    BikeRunTutorialDirector.NotifyLobbyShown(_activeTab, _garageSubTab);
                    RefreshHome();
                });

            var rstBtn = CreateSpriteButton("ResetSaveSettingsBtn", _settingsLobbyFooterGo.transform, _rectRed, "ĐẶT LẠI TIẾN TRÌNH", 22, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 136), new Vector2(454, 90),
                OnResetProgressClicked);
            _setResetBtnImg = rstBtn.GetComponent<Image>();
            _setResetBtnTxt = rstBtn.GetComponentInChildren<Text>();

            CreateSpriteButton("CloseSaveSettingsBtn", _settingsLobbyFooterGo.transform, _rectGreen, "LƯU & ĐÓNG CÀI ĐẶT", 30, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(936, 98),
                CloseSettingsModal);

            // --- CONTEXTUAL FOOTER B: MID-RACE PAUSE MODE (Quit to Lobby + Restart Stage + Resume Race) ---
            _settingsRaceFooterGo = CreateFullRect("SettingsRaceFooter", card.transform);
            var raceStrip = CreateSlicedFrame("SettingsRaceStrip", _settingsRaceFooterGo.transform, _pillCurrencyDark,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 244), new Vector2(936, 54));
            raceStrip.raycastTarget = false;
            _setRaceStatusTxt = CreateGameText("RaceStTxt", raceStrip.transform, "TRẬN ĐUA ĐANG TẠM DỪNG • THAY ĐỔI ÁP DỤNG NGAY", 17, ColGold, TextAnchor.MiddleCenter);
            StretchRect(_setRaceStatusTxt.rectTransform, 18, 18, 4, 4);

            CreateSpriteButton("PauseHomeBtn", _settingsRaceFooterGo.transform, _rectRed, "VỀ SẢNH CHÍNH", 23, Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 136), new Vector2(454, 90),
                () =>
                {
                    _settingsModalGo.SetActive(false);
                    if (_gm != null)
                    {
                        _gm.SetPaused(false);
                        _gm.ReturnToHome();
                    }
                });

            CreateSpriteButton("PauseRetryBtn", _settingsRaceFooterGo.transform, _rectYellow, "ĐUA LẠI MÀN NÀY", 23, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 136), new Vector2(454, 90),
                () =>
                {
                    _settingsModalGo.SetActive(false);
                    if (_gm != null)
                    {
                        _gm.SetPaused(false);
                        _gm.RetryLevel();
                    }
                });

            CreateSpriteButton("PauseResumeBtn", _settingsRaceFooterGo.transform, _rectGreen, "TIẾP TỤC CUỘC ĐUA >>", 30, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(936, 98),
                CloseSettingsModal, idlePulse: true);

            _settingsRaceFooterGo.SetActive(false);
            _settingsModalGo.SetActive(false);
        }

        private RectTransform BuildSettingsRowShell(Transform parent, float yTop, Sprite iconSp, string title, out Text subTxt, bool highlightGoldFrame = false)
        {
            var row = CreateSlicedFrame($"SetRow_{title}", parent, highlightGoldFrame ? _panelCarbonGold : _panelCarbonSteel,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, yTop), new Vector2(936, 112));

            CreateIcon("Ic", row.transform, iconSp, new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(50, 50));

            var ttl = CreateGameText("Ttl", row.transform, title, 21, Color.white, TextAnchor.MiddleLeft);
            ttl.rectTransform.anchorMin = new Vector2(0, 1); ttl.rectTransform.anchorMax = new Vector2(0, 1);
            ttl.rectTransform.pivot = new Vector2(0, 1); ttl.rectTransform.anchoredPosition = new Vector2(84, -12);
            ttl.rectTransform.sizeDelta = new Vector2(376, 42);

            subTxt = CreateGameText("Sub", row.transform, "", 15, ColSteelText, TextAnchor.MiddleLeft);
            subTxt.rectTransform.anchorMin = new Vector2(0, 0); subTxt.rectTransform.anchorMax = new Vector2(0, 0);
            subTxt.rectTransform.pivot = new Vector2(0, 0); subTxt.rectTransform.anchoredPosition = new Vector2(84, 12);
            subTxt.rectTransform.sizeDelta = new Vector2(376, 34);
            return row.rectTransform;
        }

        private void BuildSettingsVolumeRow(Transform parent, float yTop, Sprite iconSp, string title,
            out Text subTxt, Image[] pips, Action onMinus, Action onPlus)
        {
            var row = BuildSettingsRowShell(parent, yTop, iconSp, title, out subTxt);

            var minusBtn = CreateSpriteButton("VolMinus", row, _sqYellow, "", 24, Color.white,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(478, 0), new Vector2(68, 68), onMinus);
            CreateIcon("L", minusBtn.transform, _icLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(34, 34));

            for (int i = 0; i < pips.Length; i++)
            {
                var p = CreateSimpleImage($"VolPip_{i}", row, _pipSlantSprite,
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(564f + i * 56f, 0), new Vector2(48, 32));
                p.color = ColPipOff;
                p.raycastTarget = false;
                pips[i] = p;
            }

            var plusBtn = CreateSpriteButton("VolPlus", row, _sqYellow, "", 24, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(68, 68), onPlus);
            CreateIcon("R", plusBtn.transform, _icRight, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(34, 34));
        }

        private void BuildSettingsCycleRow(Transform parent, float yTop, Sprite iconSp, string title,
            out Text subTxt, out Text valTxt, Action onPrev, Action onNext, bool highlightGoldFrame = false)
        {
            var row = BuildSettingsRowShell(parent, yTop, iconSp, title, out subTxt, highlightGoldFrame);

            var prevBtn = CreateSpriteButton("CycPrev", row, _sqYellow, "", 24, Color.white,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(478, 0), new Vector2(68, 68), onPrev);
            CreateIcon("L", prevBtn.transform, _icLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(34, 34));

            var valBtn = CreateSpriteButton("CycValPill", row, _pillCurrencyDark, "", 20, ColCyanNeon,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(560, 0), new Vector2(276, 68), onNext);
            valBtn.GetComponent<Image>().type = Image.Type.Sliced;
            valTxt = CreateGameText("Val", valBtn.transform, "", 20, highlightGoldFrame ? ColGold : ColCyanNeon, TextAnchor.MiddleCenter);
            StretchRect(valTxt.rectTransform, 10, 10, 4, 4);

            var nextBtn = CreateSpriteButton("CycNext", row, _sqYellow, "", 24, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(68, 68), onNext);
            CreateIcon("R", nextBtn.transform, _icRight, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(34, 34));
        }

        private void BuildSettingsToggleRow(Transform parent, float yTop, Sprite iconSp, string title,
            out Text subTxt, out Image btnImg, out Text btnTxt, Action onToggle)
        {
            var row = BuildSettingsRowShell(parent, yTop, iconSp, title, out subTxt);

            var tBtn = CreateSpriteButton("ToggleBtn", row, _rectGreen, "ĐANG BẬT", 22, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(264, 74), onToggle);
            btnImg = tBtn.GetComponent<Image>();
            btnTxt = tBtn.GetComponentInChildren<Text>();
        }

        public void OpenSettingsModal()
        {
            if (_settingsModalGo == null) return;
            if (_handbookModalGo != null && _handbookModalGo.activeSelf)
                _handbookModalGo.SetActive(false);

            _resetConfirmTimer = 0f;
            bool inRace = _gm != null && (_gm.State == BikeRunState.Countdown || _gm.State == BikeRunState.Racing);
            if (inRace)
                _gm.SetPaused(true);

            _settingsModalGo.SetActive(true);
            RefreshSettingsModal();
        }

        public void CloseSettingsModal()
        {
            if (_settingsModalGo != null)
                _settingsModalGo.SetActive(false);
            _resetConfirmTimer = 0f;
            if (_gm != null && _gm.IsPaused)
                _gm.SetPaused(false);
            RefreshMuteIcons();
        }

        private void AdjustSfxVolume(int delta)
        {
            BikeRunSettings.SfxVolumeStep = Mathf.Clamp(BikeRunSettings.SfxVolumeStep + delta, 0, BikeRunSettings.MaxVolumeSteps);
            if (BikeRunAudio.Instance != null && BikeRunSettings.SfxVolumeStep > 0)
                BikeRunAudio.Instance.PlayCoin();
            RefreshSettingsModal();
        }

        private void AdjustAmbientVolume(int delta)
        {
            BikeRunSettings.AmbientVolumeStep = Mathf.Clamp(BikeRunSettings.AmbientVolumeStep + delta, 0, BikeRunSettings.MaxVolumeSteps);
            RefreshSettingsModal();
        }

        private void CycleSteerSensitivity(int delta)
        {
            BikeRunSettings.SteerSensitivityIndex += delta;
            RefreshSettingsModal();
        }

        private void CycleGraphicsQuality(int delta)
        {
            BikeRunSettings.GraphicsQualityIndex += delta;
            RefreshSettingsModal();
        }

        private void ToggleCameraShakeSetting()
        {
            BikeRunSettings.CameraShakeEnabled = !BikeRunSettings.CameraShakeEnabled;
            RefreshSettingsModal();
        }

        private void ToggleAutoDriveSetting()
        {
            BikeRunSettings.AutoDriveEnabled = !BikeRunSettings.AutoDriveEnabled;
            if (_gm != null && _gm.PlayerBike != null)
                _gm.PlayerBike.SetBrakeDriftHeld(false);
            RefreshSettingsModal();
            if (_hudPanel != null && _hudPanel.activeSelf)
                UpdateRacingHud();
        }

        private void OnResetProgressClicked()
        {
            if (_resetConfirmTimer <= 0f)
            {
                _resetConfirmTimer = 3.8f;
                RefreshResetConfirmButton();
                return;
            }

            _resetConfirmTimer = 0f;
            BikeRunSettings.ResetGameProgressKeepSettings();
            _settingsModalGo.SetActive(false);
            _activeTab = HomeHubTab.Race;
            if (_gm != null)
            {
                _gm.SetPaused(false);
                _gm.LoadLevel(1, autoStart: false);
            }
            if (BikeRunAudio.Instance != null)
                BikeRunAudio.Instance.PlayCheckpoint();
        }

        private void RefreshResetConfirmButton()
        {
            if (_setResetBtnImg == null || _setResetBtnTxt == null) return;
            if (_resetConfirmTimer > 0f)
            {
                _setResetBtnImg.sprite = _rectYellow;
                _setResetBtnTxt.text = BikeRunLocalization.Tr("BẤM LẦN NỮA ĐỂ XÓA!", "TAP AGAIN TO CONFIRM!");
            }
            else
            {
                _setResetBtnImg.sprite = _rectRed;
                _setResetBtnTxt.text = BikeRunLocalization.Tr("ĐẶT LẠI TIẾN TRÌNH", "RESET PROGRESS");
            }
        }

        private void RefreshSettingsModal()
        {
            if (_settingsModalGo == null) return;

            bool vi = BikeRunLocalization.IsVietnamese;
            bool inRace = _gm != null && (_gm.State == BikeRunState.Countdown || _gm.State == BikeRunState.Racing);
            _settingsHeaderRibbonImg.sprite = inRace ? _ribbonBlue : _ribbonGold;
            _settingsHeaderIconImg.sprite = inRace ? _icPause : _icSettings;
            _settingsHeaderTitleTxt.text = inRace
                ? (vi ? "TẠM DỪNG & CÀI ĐẶT" : "PAUSED & SETTINGS")
                : (vi ? "CÀI ĐẶT HỆ THỐNG" : "SYSTEM SETTINGS");

            _settingsLobbyFooterGo.SetActive(!inRace);
            _settingsRaceFooterGo.SetActive(inRace);
            if (inRace && _setRaceStatusTxt != null && _gm != null)
            {
                _setRaceStatusTxt.text = vi
                    ? $"{_gm.CurrentLevelData.Title} • ĐANG XẾP HẠNG #{_gm.PlayerRank}/{_gm.TotalRacers}"
                    : $"{_gm.CurrentLevelData.Title} • CURRENT RANK #{_gm.PlayerRank}/{_gm.TotalRacers}";
            }

            // 1. Language Switcher (Tiếng Việt <-> English)
            if (_setLangValTxt != null && _setLangSubTxt != null)
            {
                _setLangValTxt.text = BikeRunSettings.LanguageDisplayLabel;
                _setLangValTxt.color = vi ? ColGold : ColCyanNeon;
                _setLangSubTxt.text = vi ? "CHẠM ĐỂ ĐỔI: TIẾNG VIỆT / ENGLISH" : "TAP TO SWITCH: ENGLISH / TIẾNG VIỆT";
                _setLangSubTxt.color = ColEmerald;
            }

            // 2. SFX Volume
            int sfx = BikeRunSettings.SfxVolumeStep;
            _setSfxSubTxt.text = sfx == 0
                ? (vi ? "ĐANG TẮT TIẾNG HIỆU ỨNG (0%)" : "SFX MUTED (0%)")
                : (vi ? $"MỨC HIỆN TẠI: {sfx * 20}% (TIẾNG XU, NITRO, VA CHẠM)" : $"LEVEL: {sfx * 20}% (COINS, NITRO, IMPACTS)");
            _setSfxSubTxt.color = sfx == 0 ? ColFlame : ColEmerald;
            for (int i = 0; i < _setSfxPips.Length; i++)
                _setSfxPips[i].color = i < sfx ? ColEmerald : ColPipOff;

            // 3. Engine & Wind Loop Volume
            int amb = BikeRunSettings.AmbientVolumeStep;
            _setAmbSubTxt.text = amb == 0
                ? (vi ? "ĐANG TẮT TIẾNG GIÓ & LỐP XE (0%)" : "ENGINE & WIND MUTED (0%)")
                : (vi ? $"MỨC HIỆN TẠI: {amb * 20}% (GIÓ XÉ & TIẾNG LĂN BÁNH)" : $"LEVEL: {amb * 20}% (WIND RUSH & TIRE ROLL)");
            _setAmbSubTxt.color = amb == 0 ? ColFlame : ColCyanNeon;
            for (int i = 0; i < _setAmbPips.Length; i++)
                _setAmbPips[i].color = i < amb ? ColCyanNeon : ColPipOff;

            // 4. Steering Sensitivity
            int sens = BikeRunSettings.SteerSensitivityIndex;
            _setSteerValTxt.text = BikeRunSettings.SteerSensitivityLabel;
            _setSteerValTxt.color = sens == 2 ? ColGold : (sens == 0 ? ColEmerald : ColCyanNeon);
            _setSteerSubTxt.text = vi
                ? (sens == 0 ? "ÔM CUA ĐẦM TAY, CHỐNG LỆCH LÀN" : (sens == 2 ? "PHẢN HỒI CỰC NHANH KHI LÁCH NÉ" : "ĐỘ NHẠY TIÊU CHUẨN DỄ KIỂM SOÁT"))
                : (sens == 0 ? "SMOOTH & STEADY CORNERING" : (sens == 2 ? "FAST TWITCH REFLEX STEERING" : "BALANCED STANDARD HANDLING"));

            // 5. Graphics & FPS
            int gfx = BikeRunSettings.GraphicsQualityIndex;
            _setGfxValTxt.text = BikeRunSettings.GraphicsQualityLabel;
            _setGfxValTxt.color = gfx == 2 ? ColGold : (gfx == 1 ? ColEmerald : ColCyanNeon);
            _setGfxSubTxt.text = vi
                ? (gfx == 0 ? "TẮT BÓNG ĐỔ • MÁT MÁY & TIẾT KIỆM PIN" : (gfx == 1 ? "60 KHUNG HÌNH/GIÂY + BÓNG ĐỔ MỀM" : "60 FPS + ĐỔ BÓNG TẦM XA TỐI ĐA"))
                : (gfx == 0 ? "NO SHADOWS • COOL & BATTERY SAVER" : (gfx == 1 ? "SMOOTH 60 FPS + SOFT SHADOWS" : "60 FPS + EXTENDED ULTRA SHADOWS"));

            // 6. Camera Shake
            bool shk = BikeRunSettings.CameraShakeEnabled;
            _setShakeBtnImg.sprite = shk ? _rectGreen : _rectGrey;
            _setShakeBtnTxt.text = shk ? (vi ? "ĐANG BẬT" : "ON") : (vi ? "ĐANG TẮT" : "OFF");
            _setShakeSubTxt.text = vi
                ? (shk ? "RUNG CAMERA KHI TÔNG XE & DÙNG VŨ KHÍ" : "GIỮ CAMERA ÊM ÁI, CHỐNG CHÓNG MẶT")
                : (shk ? "IMPACT CAMERA SHAKE & HIT-STOP" : "SMOOTH STEADY CAMERA (NO SHAKE)");
            _setShakeSubTxt.color = shk ? ColSteelText : ColGold;

            // 7. Driving Control Mode (Asphalt 9 Split-Screen TouchDrive <-> Manual 1-Thumb Hold & Drag)
            bool autoDrv = BikeRunSettings.AutoDriveEnabled;
            _setGuideBtnImg.sprite = autoDrv ? _rectGreen : _rectBlue;
            _setGuideBtnTxt.text = autoDrv ? (vi ? "TOUCHDRIVE A9" : "TOUCHDRIVE") : (vi ? "LÁI THỦ CÔNG" : "MANUAL");
            _setGuideSubTxt.text = vi
                ? (autoDrv ? "GIỮ PHẢI = GA & TỰ LÁI (2X/Ô NITRO) • GIỮ TRÁI = DRIFT • THẢ TAY DỪNG" : "GIỮ MÀN HÌNH TĂNG TỐC • KÉO NGÓN TAY ĐỂ CUA")
                : (autoDrv ? "HOLD RIGHT = GAS & AUTO-STEER • HOLD LEFT = DRIFT • RELEASE = STOP" : "HOLD SCREEN FOR GAS • DRAG THUMB TO STEER");
            _setGuideSubTxt.color = autoDrv ? ColEmerald : ColCyanNeon;

            RefreshResetConfirmButton();
            RefreshMuteIcons();
        }

        private void OpenHandbookModal(int pageIdx)
        {
            _handbookPageIdx = Mathf.Clamp(pageIdx, 0, BikeRunTutorialDirector.TotalHandbookPages - 1);
            _handbookModalGo.SetActive(true);
            RefreshHandbookModal();
        }

        private void CycleHandbookPage(int delta)
        {
            int n = BikeRunTutorialDirector.TotalHandbookPages;
            _handbookPageIdx = (_handbookPageIdx + delta + n) % n;
            RefreshHandbookModal();
        }

        private void RefreshHandbookModal()
        {
            HandbookSlideData slide = BikeRunTutorialDirector.GetHandbookSlide(_handbookPageIdx);
            _hbHeaderTitleTxt.text = slide.HeaderTitle;
            _hbSubHeaderTxt.text = slide.SubHeader;
            _hbBulletTitles[0].text = slide.Bullet1Title; _hbBulletBodies[0].text = slide.Bullet1Body;
            _hbBulletTitles[1].text = slide.Bullet2Title; _hbBulletBodies[1].text = slide.Bullet2Body;
            _hbBulletTitles[2].text = slide.Bullet3Title; _hbBulletBodies[2].text = slide.Bullet3Body;
            _hbBulletTitles[3].text = slide.Bullet4Title; _hbBulletBodies[3].text = slide.Bullet4Body;
            _hbPageIndicatorTxt.text = BikeRunLocalization.IsVietnamese
                ? $"TRANG {_handbookPageIdx + 1} / {BikeRunTutorialDirector.TotalHandbookPages}"
                : $"PAGE {_handbookPageIdx + 1} / {BikeRunTutorialDirector.TotalHandbookPages}";
        }

        private void UpdateTutorialOverlay(float dt)
        {
            if (_tutorialCoachGo == null || _tutorialPulseRingGo == null || _tutorialGestureRootGo == null) return;

            bool handbookOpen = _handbookModalGo != null && _handbookModalGo.activeSelf;
            bool settingsOpen = _settingsModalGo != null && _settingsModalGo.activeSelf;
            bool isHome = _gm != null && _gm.State == BikeRunState.Home;
            TutorialHighlightTarget activeTarget = BikeRunTutorialDirector.ActiveTarget;
            bool isLobbyOnlyTarget = activeTarget == TutorialHighlightTarget.LobbyRaceButton
                                  || activeTarget == TutorialHighlightTarget.LobbyTuningDock
                                  || activeTarget == TutorialHighlightTarget.GarageFirstPartUpgrade
                                  || activeTarget == TutorialHighlightTarget.GarageChipsSubTab
                                  || activeTarget == TutorialHighlightTarget.GarageArsenalSubTab;
            bool showCoach = !handbookOpen && !settingsOpen && BikeRunTutorialDirector.HasActivePrompt
                             && (_gm == null || _gm.State != BikeRunState.Finished)
                             && (isHome || !isLobbyOnlyTarget);

            if (_tutorialCoachGo.activeSelf != showCoach)
                _tutorialCoachGo.SetActive(showCoach);

            if (!showCoach)
            {
                if (_tutorialPulseRingGo.activeSelf) _tutorialPulseRingGo.SetActive(false);
                if (_tutorialGestureRootGo.activeSelf) _tutorialGestureRootGo.SetActive(false);
                if (_tutorialHalfZoneSpotlightGo != null && _tutorialHalfZoneSpotlightGo.activeSelf)
                    _tutorialHalfZoneSpotlightGo.SetActive(false);
                return;
            }

            _tutorialCoachTitleTxt.text = BikeRunTutorialDirector.ActiveTitle;
            _tutorialCoachBodyTxt.text = BikeRunTutorialDirector.ActiveBody;

            bool showSkip = isHome && BikeRunTutorialDirector.ActiveBlocksLobbySkip;
            if (_tutorialSkipBtnGo != null && _tutorialSkipBtnGo.activeSelf != showSkip)
                _tutorialSkipBtnGo.SetActive(showSkip);

            // Never block touch/drag steering while racing or revving countdown!
            if (_tutorialCoachGroup != null)
                _tutorialCoachGroup.blocksRaycasts = showSkip;

            float targetY = isHome ? (_activeTab == HomeHubTab.Garage ? -214f : -358f) : -208f;
            _tutorialCoachRect.anchoredPosition = new Vector2(0f, targetY);

            // Split-Screen Left-Half / Right-Half Visual Zone Spotlight during First-Time Asphalt-9 Lessons!
            bool showLeftHalfSpot  = !isHome && activeTarget == TutorialHighlightTarget.SplitScreenLeftHalf;
            bool showRightHalfSpot = !isHome && activeTarget == TutorialHighlightTarget.SplitScreenRightHalf;
            bool showAnyHalfSpot = showLeftHalfSpot || showRightHalfSpot;
            if (_tutorialHalfZoneSpotlightGo != null)
            {
                if (_tutorialHalfZoneSpotlightGo.activeSelf != showAnyHalfSpot)
                    _tutorialHalfZoneSpotlightGo.SetActive(showAnyHalfSpot);
                if (showAnyHalfSpot)
                {
                    _tutorialHalfZoneSpotlightRect.anchorMin = new Vector2(showLeftHalfSpot ? 0f : 0.5f, 0f);
                    _tutorialHalfZoneSpotlightRect.anchorMax = new Vector2(showLeftHalfSpot ? 0.5f : 1f, 0f);
                    _tutorialHalfZoneSpotlightRect.pivot = new Vector2(0.5f, 0f);
                    _tutorialHalfZoneSpotlightRect.anchoredPosition = new Vector2(0f, 18f);
                    _tutorialHalfZoneSpotlightRect.sizeDelta = new Vector2(-28f, 640f);
                    float zp = 0.55f + Mathf.Sin(Time.unscaledTime * 6.2f) * 0.30f;
                    Color zCol = showLeftHalfSpot ? new Color(1.0f, 0.52f, 0.14f, 1f) : new Color(0.14f, 0.90f, 1.0f, 1f);
                    _tutorialHalfZoneSpotlightImg.color = new Color(zCol.r, zCol.g, zCol.b, 0.14f * zp);
                    if (_tutorialHalfZoneBorderImg != null)
                        _tutorialHalfZoneBorderImg.color = new Color(zCol.r, zCol.g, zCol.b, 0.88f * zp);
                }
            }

            // Resolve Target RectTransform for Button-Pointing steps vs Free Thumb-Zone Gesture steps
            RectTransform targetRect = null;
            bool isRoundTarget = false;
            float baseHandAngle = 0f;

            switch (BikeRunTutorialDirector.ActiveTarget)
            {
                case TutorialHighlightTarget.LobbyRaceButton:
                    if (isHome && _activeTab == HomeHubTab.Race)
                        targetRect = _giantRaceBtnRect;
                    break;
                case TutorialHighlightTarget.LobbyTuningDock:
                    if (isHome && _activeTab == HomeHubTab.Race)
                        targetRect = _dockTuningRect;
                    break;
                case TutorialHighlightTarget.GarageFirstPartUpgrade:
                    if (isHome && _activeTab == HomeHubTab.Garage && _garageSubTab == 0 && _frameBtnImg != null)
                        targetRect = _frameBtnImg.rectTransform;
                    break;
                case TutorialHighlightTarget.GarageChipsSubTab:
                    if (isHome && _activeTab == HomeHubTab.Garage && _garageSubTabBtnImgs[1] != null)
                        targetRect = _garageSubTabBtnImgs[1].rectTransform;
                    break;
                case TutorialHighlightTarget.GarageArsenalSubTab:
                    if (isHome && _activeTab == HomeHubTab.Garage && _garageSubTabBtnImgs[2] != null)
                        targetRect = _garageSubTabBtnImgs[2].rectTransform;
                    break;
                case TutorialHighlightTarget.HudNitroButton:
                    if (_gm != null && _gm.State == BikeRunState.Racing)
                    {
                        if (!BikeRunSettings.AutoDriveEnabled && _nitroFireBtn != null && _nitroFireBtn.gameObject.activeInHierarchy)
                        {
                            targetRect = _nitroFireBtn.GetComponent<RectTransform>();
                            isRoundTarget = true;
                            baseHandAngle = 22f;
                        }
                        else if (_a9RightZoneBgImg != null)
                        {
                            targetRect = _a9RightZoneBgImg.rectTransform;
                            isRoundTarget = false;
                            baseHandAngle = 14f;
                        }
                    }
                    break;
                case TutorialHighlightTarget.HudWeaponButton:
                    if (_gm != null && _gm.State == BikeRunState.Racing && _tacticalWeaponGo != null && _tacticalWeaponGo.activeSelf)
                    {
                        targetRect = _tacticalWeaponGo.GetComponent<RectTransform>();
                        isRoundTarget = false;
                        baseHandAngle = 16f;
                    }
                    break;
            }

            TutorialFingerGesture gesture = BikeRunTutorialDirector.ActiveGesture;
            bool isButtonGesture = gesture == TutorialFingerGesture.TapButton;
            bool showRing = isButtonGesture && targetRect != null && targetRect.gameObject.activeInHierarchy;
            if (_tutorialPulseRingGo.activeSelf != showRing)
                _tutorialPulseRingGo.SetActive(showRing);

            // CRITICAL PIVOT FIX: Use geometric rect.center in world space (not targetRect.position, which sits on bottom/left edges when pivot != 0.5)!
            Vector3 targetCenterWorld = targetRect != null ? targetRect.TransformPoint(targetRect.rect.center) : Vector3.zero;

            if (showRing)
            {
                _tutorialPulseRingRect.position = targetCenterWorld;
                Vector2 btnSz = targetRect.rect.size;
                if (btnSz.x < 24f || btnSz.y < 24f)
                    btnSz = targetRect.sizeDelta;

                if (_tutorialPulseRingImg != null)
                {
                    if (isRoundTarget)
                    {
                        _tutorialPulseRingImg.sprite = _spTouchRipple;
                        _tutorialPulseRingImg.type = Image.Type.Simple;
                        float d = Mathf.Max(btnSz.x, btnSz.y) + 22f;
                        _tutorialPulseRingRect.sizeDelta = new Vector2(d, d);
                    }
                    else
                    {
                        // 9-sliced chamfered frame hugs exact button dimensions cleanly (zero circle/oval distortion!)
                        _tutorialPulseRingImg.sprite = _spTutorialFocusFrame != null ? _spTutorialFocusFrame : _panelCarbonGold;
                        _tutorialPulseRingImg.type = Image.Type.Sliced;
                        _tutorialPulseRingRect.sizeDelta = btnSz + new Vector2(18f, 18f);
                    }
                    float alphaPulse = 0.72f + Mathf.Sin(Time.unscaledTime * 6.0f) * 0.24f;
                    _tutorialPulseRingImg.color = new Color(1f, 0.95f, 0.78f, alphaPulse);
                }

                float pulse = 1.0f + Mathf.Sin(Time.unscaledTime * 6.0f) * 0.025f;
                _tutorialPulseRingRect.localScale = Vector3.one * pulse;
            }

            // Animate the Realistic 3D Pointing Hand + Subtle Glass Contact Wave + Swipe Track!
            bool showFinger = (isButtonGesture && showRing) || (!isButtonGesture && gesture != TutorialFingerGesture.None);
            if (_tutorialGestureRootGo.activeSelf != showFinger)
                _tutorialGestureRootGo.SetActive(showFinger);

            if (!showFinger) return;

            float ut = Time.unscaledTime;
            _tutorialFingerTagTxt.text = BikeRunTutorialDirector.ActiveFingerLabel;
            // Only show floating action ribbon on free-screen swipe/hold gestures — NEVER cover a labeled button!
            bool showTag = !isButtonGesture && !string.IsNullOrEmpty(BikeRunTutorialDirector.ActiveFingerLabel);
            if (_tutorialFingerTagRect.gameObject.activeSelf != showTag)
                _tutorialFingerTagRect.gameObject.SetActive(showTag);

            bool needTrack = (gesture == TutorialFingerGesture.HoldAndSlideSteer || gesture == TutorialFingerGesture.FlickSwipeAirWhip);
            if (_tutorialSwipeTrackGo.activeSelf != needTrack)
                _tutorialSwipeTrackGo.SetActive(needTrack);

            if (gesture == TutorialFingerGesture.TapButton && targetRect != null)
            {
                _tutorialGestureRootRect.position = targetCenterWorld;

                // Natural ergonomic tap-press motion right onto the button center!
                float cyc = (ut * 1.45f) % 1.0f;
                float poke = cyc < 0.46f ? Mathf.Sin((cyc / 0.46f) * Mathf.PI) : 0f;
                Vector2 hoverOffset = baseHandAngle > 10f ? new Vector2(-14f, -20f) : new Vector2(16f, -20f);
                _tutorialHandRect.anchoredPosition = Vector2.Lerp(hoverOffset, Vector2.zero, poke);
                _tutorialHandRect.localScale = Vector3.one * Mathf.Lerp(1.02f, 0.90f, poke);
                _tutorialHandRect.localRotation = Quaternion.Euler(0f, 0f, baseHandAngle + poke * 6f);
                _tutorialHandImg.color = Color.white;

                // Subtle translucent glass contact ripple ONLY right after finger press-down (fades completely to 0 during hover!)
                float ripT = Mathf.Clamp01((cyc - 0.18f) / 0.58f);
                bool ripVisible = cyc >= 0.18f && cyc <= 0.76f;
                _tutorialTouchRippleRect.anchoredPosition = Vector2.zero;
                _tutorialTouchRippleRect.localScale = Vector3.one * Mathf.Lerp(0.42f, 1.24f, ripT);
                _tutorialTouchRippleImg.color = ripVisible
                    ? new Color(1f, 1f, 1f, Mathf.Sin(ripT * Mathf.PI) * 0.56f)
                    : new Color(1f, 1f, 1f, 0f);
            }
            else if (gesture == TutorialFingerGesture.PressAndHold)
            {
                // Positioned in thumb zone right below Countdown Rocket-Start RPM Gauge!
                _tutorialGestureRootRect.anchoredPosition = new Vector2(0f, 520f);
                _tutorialFingerTagRect.anchoredPosition = new Vector2(0f, 88f);
                _tutorialFingerTagRect.sizeDelta = new Vector2(336f, 54f);

                float tremor = Mathf.Sin(ut * 18f) * 1.4f;
                _tutorialHandRect.anchoredPosition = new Vector2(tremor, 0f);
                _tutorialHandRect.localScale = Vector3.one * (0.92f + Mathf.Sin(ut * 8f) * 0.015f);
                _tutorialHandRect.localRotation = Quaternion.Euler(0f, 0f, 4f);
                _tutorialHandImg.color = Color.white;

                float wave = (ut * 1.8f) % 1.0f;
                _tutorialTouchRippleRect.anchoredPosition = Vector2.zero;
                _tutorialTouchRippleRect.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.35f, wave);
                _tutorialTouchRippleImg.color = new Color(0.85f, 1f, 0.92f, (1f - wave) * 0.52f);
            }
            else if (gesture == TutorialFingerGesture.HoldRightHalfZone)
            {
                // Pointing hand presses & holds clearly inside the illuminated RIGHT HALF of the screen (Gas & Auto-Steer)!
                _tutorialGestureRootRect.anchoredPosition = new Vector2(258f, 340f);
                _tutorialFingerTagRect.anchoredPosition = new Vector2(-20f, 88f);
                _tutorialFingerTagRect.sizeDelta = new Vector2(346f, 54f);

                float press = 0.85f + Mathf.Sin(ut * 7f) * 0.04f;
                _tutorialHandRect.anchoredPosition = new Vector2(Mathf.Sin(ut * 16f) * 1.5f, 0f);
                _tutorialHandRect.localScale = Vector3.one * press;
                _tutorialHandRect.localRotation = Quaternion.Euler(0f, 0f, 10f);
                _tutorialHandImg.color = Color.white;

                float wave = (ut * 1.9f) % 1.0f;
                _tutorialTouchRippleRect.anchoredPosition = Vector2.zero;
                _tutorialTouchRippleRect.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.45f, wave);
                _tutorialTouchRippleImg.color = new Color(0.20f, 0.96f, 0.65f, (1f - wave) * 0.68f);
            }
            else if (gesture == TutorialFingerGesture.HoldLeftHalfZone)
            {
                // Pointing hand presses & holds clearly inside the illuminated LEFT HALF of the screen!
                _tutorialGestureRootRect.anchoredPosition = new Vector2(-258f, 340f);
                _tutorialFingerTagRect.anchoredPosition = new Vector2(20f, 88f);
                _tutorialFingerTagRect.sizeDelta = new Vector2(330f, 54f);

                float press = 0.85f + Mathf.Sin(ut * 7f) * 0.04f;
                _tutorialHandRect.anchoredPosition = new Vector2(Mathf.Sin(ut * 16f) * 1.5f, 0f);
                _tutorialHandRect.localScale = Vector3.one * press;
                _tutorialHandRect.localRotation = Quaternion.Euler(0f, 0f, -10f);
                _tutorialHandImg.color = Color.white;

                float wave = (ut * 1.9f) % 1.0f;
                _tutorialTouchRippleRect.anchoredPosition = Vector2.zero;
                _tutorialTouchRippleRect.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.45f, wave);
                _tutorialTouchRippleImg.color = new Color(1.0f, 0.65f, 0.20f, (1f - wave) * 0.68f);
            }
            else if (gesture == TutorialFingerGesture.TapRightHalfZone)
            {
                // Pointing hand taps/double-taps clearly inside the illuminated RIGHT HALF of the screen!
                _tutorialGestureRootRect.anchoredPosition = new Vector2(258f, 340f);
                _tutorialFingerTagRect.anchoredPosition = new Vector2(-20f, 88f);
                _tutorialFingerTagRect.sizeDelta = new Vector2(330f, 54f);

                float cyc = (ut * 1.75f) % 1.0f;
                float poke = cyc < 0.45f ? Mathf.Sin((cyc / 0.45f) * Mathf.PI) : 0f;
                _tutorialHandRect.anchoredPosition = Vector2.Lerp(new Vector2(14f, -18f), Vector2.zero, poke);
                _tutorialHandRect.localScale = Vector3.one * Mathf.Lerp(1.02f, 0.88f, poke);
                _tutorialHandRect.localRotation = Quaternion.Euler(0f, 0f, 14f + poke * 6f);
                _tutorialHandImg.color = Color.white;

                float ripT = Mathf.Clamp01((cyc - 0.14f) / 0.56f);
                bool ripVis = cyc >= 0.14f && cyc <= 0.72f;
                _tutorialTouchRippleRect.anchoredPosition = Vector2.zero;
                _tutorialTouchRippleRect.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.38f, ripT);
                _tutorialTouchRippleImg.color = ripVis
                    ? new Color(0.20f, 0.94f, 1.0f, Mathf.Sin(ripT * Mathf.PI) * 0.68f)
                    : new Color(1f, 1f, 1f, 0f);
            }
            else if (gesture == TutorialFingerGesture.HoldAndSlideSteer)
            {
                // Smooth Left <-> Right 1-Thumb Steer Slide along track!
                _tutorialGestureRootRect.anchoredPosition = new Vector2(0f, 446f);
                _tutorialFingerTagRect.anchoredPosition = new Vector2(0f, 68f);
                _tutorialFingerTagRect.sizeDelta = new Vector2(396f, 54f);

                float slide = Mathf.Sin(ut * 2.65f);
                float xPos = slide * 172f;
                _tutorialHandRect.anchoredPosition = new Vector2(xPos, 0f);
                _tutorialHandRect.localScale = Vector3.one * 0.94f;
                _tutorialHandRect.localRotation = Quaternion.Euler(0f, 0f, -slide * 10f);
                _tutorialHandImg.color = Color.white;

                _tutorialTouchRippleRect.anchoredPosition = new Vector2(xPos, 0f);
                float pulse = 0.74f + Mathf.Abs(Mathf.Sin(ut * 5f)) * 0.16f;
                _tutorialTouchRippleRect.localScale = Vector3.one * pulse;
                _tutorialTouchRippleImg.color = new Color(0.90f, 0.97f, 1f, 0.48f);
            }
            else if (gesture == TutorialFingerGesture.FlickSwipeAirWhip)
            {
                // Fast dynamic Left -> Right Air-Whip Flick during ramp jump!
                _tutorialGestureRootRect.anchoredPosition = new Vector2(0f, 540f);
                _tutorialFingerTagRect.anchoredPosition = new Vector2(0f, 76f);
                _tutorialFingerTagRect.sizeDelta = new Vector2(386f, 54f);

                float cyc = (ut * 1.75f) % 1.0f;
                float t = Mathf.Clamp01(cyc / 0.72f);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                float xPos = Mathf.Lerp(-188f, 188f, easeOut);
                float yArc = Mathf.Sin(easeOut * Mathf.PI) * 20f;
                float fade = cyc > 0.76f ? Mathf.Clamp01(1f - (cyc - 0.76f) / 0.24f) : 1f;

                _tutorialHandRect.anchoredPosition = new Vector2(xPos, yArc);
                _tutorialHandRect.localScale = Vector3.one * Mathf.Lerp(0.96f, 0.90f, easeOut);
                _tutorialHandRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(10f, -14f, easeOut));
                _tutorialHandImg.color = new Color(1f, 1f, 1f, fade);

                _tutorialTouchRippleRect.anchoredPosition = new Vector2(xPos, yArc);
                _tutorialTouchRippleRect.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.08f, easeOut);
                _tutorialTouchRippleImg.color = new Color(1f, 0.96f, 0.84f, fade * 0.48f);
            }
        }

        private Text BuildTelemetryStripPod(Transform parent, float x, Sprite iconSp, string val, Color accent, out Image outIcon)
        {
            var pod = CreateRect($"TelePod_{val}", parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(228f, 52f));
            outIcon = CreateIcon("Ic3D", pod.transform, iconSp, new Vector2(0f, 0.5f), new Vector2(28f, 1f), new Vector2(38f, 38f));

            var v = CreateGameText("V", pod.transform, val, 21, accent, TextAnchor.MiddleLeft);
            StretchRect(v.rectTransform, 54, 6, 4, 4);
            return v;
        }

        private RectTransform AttachAnimatedSheen(Transform buttonTransform, float btnW, float btnH)
        {
            var maskGo = CreateRect("SheenMask", buttonTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(-28, -22));
            maskGo.AddComponent<RectMask2D>();
            var sheenImg = CreateSimpleImage("SheenBeam", maskGo.transform, _sheenSweepSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-btnW, 0), new Vector2(210f, btnH * 1.35f));
            sheenImg.color = new Color(1f, 1f, 1f, 0.48f);
            sheenImg.raycastTarget = false;
            return sheenImg.rectTransform;
        }

        // =========================================================================
        // LOBBY & DRAWER NAVIGATION + LIVE 3D SHOWROOM UPDATES
        // =========================================================================
        public void SelectHomeTab(HomeHubTab tab)
        {
            _activeTab = tab;
            bool isMainLobby = tab == HomeHubTab.Race;

            _lobbyMainOverlay.SetActive(isMainLobby);
            _drawerTopBackRow.SetActive(!isMainLobby);
            _tabGaragePanel.SetActive(tab == HomeHubTab.Garage);
            _tabBikesPanel.SetActive(tab == HomeHubTab.Bikes);
            _tabRiderPanel.SetActive(tab == HomeHubTab.Rider);

            if (tab == HomeHubTab.Garage)
            {
                _drawerHeaderTitle.text = BikeRunLocalization.Tr("XƯỞNG ĐỘ XE", "TUNING GARAGE");
                _drawerHeaderRibbon.sprite = _ribbonGold;
            }
            else if (tab == HomeHubTab.Bikes)
            {
                _drawerHeaderTitle.text = BikeRunLocalization.Tr("KHO CHIẾN XA", "BIKE SHOWROOM");
                _drawerHeaderRibbon.sprite = _ribbonBlue;
            }
            else if (tab == HomeHubTab.Rider)
            {
                _drawerHeaderTitle.text = BikeRunLocalization.Tr("TRANG PHỤC ĐUA", "RIDER STYLE");
                _drawerHeaderRibbon.sprite = _ribbonRed;
            }

            SyncPreviewsFromSaved();
            _gm.ApplyCurrentPlayerSkin();
            _gm.SetShowcaseCameraMode(riderCloseUp: tab == HomeHubTab.Rider);
            BikeRunTutorialDirector.NotifyLobbyShown(tab, _garageSubTab);
            RefreshHome();
        }

        private void SelectGarageSubTab(int subIdx)
        {
            _garageSubTab = Mathf.Clamp(subIdx, 0, 2);
            BikeRunTutorialDirector.NotifyLobbyShown(_activeTab, _garageSubTab);
            RefreshGarageTab();
        }

        private void OnUpgradeArsenalClicked(int arsIdx)
        {
            if (BikeRunProgression.TryUpgradeArsenalItem(arsIdx))
            {
                if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayCheckpoint();
                RefreshHome();
            }
        }

        private void OnPartUpgradeOrEvoClicked(int currentPartLv, Func<bool> tryUpgrade)
        {
            if (currentPartLv >= BikeRunProgression.CurrentBikePartCap && BikeRunProgression.CurrentBikeStars < BikeRunProgression.MaxStarRank)
            {
                OnEvolveBikeClicked();
                return;
            }
            if (tryUpgrade())
            {
                if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayCheckpoint();
                BikeRunTutorialDirector.NotifyGaragePartUpgraded();
                RefreshHome();
            }
        }

        private void OnEvolveBikeClicked()
        {
            if (BikeRunProgression.TryEvolveBike(BikeRunProgression.SelectedBikeIndex))
            {
                if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayVictory();
                RefreshHome();
            }
        }

        private void OnSelectModSlot(int slot0Or1)
        {
            if (!BikeRunProgression.IsModSlotUnlocked(slot0Or1))
            {
                OnEvolveBikeClicked();
                return;
            }
            _selectedModSlot = slot0Or1;
            int eq = BikeRunProgression.GetEquippedModIndex(slot0Or1);
            if (eq >= 0) _previewModIdx = eq;
            RefreshGarageTab();
        }

        private void CycleModPreview(int delta)
        {
            int n = BikeRunProgression.TacticalMods.Length;
            _previewModIdx = (_previewModIdx + delta + n) % n;
            RefreshGarageTab();
        }

        private void OnUnlockOrUpgradeModClicked()
        {
            if (BikeRunProgression.TryUnlockOrUpgradeMod(_previewModIdx))
            {
                if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayCheckpoint();
                // Auto-equip into active slot if empty!
                if (BikeRunProgression.IsModSlotUnlocked(_selectedModSlot) && BikeRunProgression.GetEquippedModIndex(_selectedModSlot) < 0)
                    BikeRunProgression.EquipModInSlot(_selectedModSlot, _previewModIdx);
                RefreshHome();
            }
        }

        private void OnEquipSelectedModClicked()
        {
            if (!BikeRunProgression.IsModUnlocked(_previewModIdx))
            {
                OnUnlockOrUpgradeModClicked();
                return;
            }
            int targetSlot = BikeRunProgression.IsModSlotUnlocked(_selectedModSlot) ? _selectedModSlot : 0;
            BikeRunProgression.EquipModInSlot(targetSlot, _previewModIdx);
            if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayCoin();
            RefreshHome();
        }

        private void CycleBikePreview(int delta)
        {
            int n = BikeRunProgression.Bikes.Length;
            _previewBikeIdx = (_previewBikeIdx + delta + n) % n;
            _gm.PreviewBikeModel(_previewBikeIdx);
            RefreshBikesTab();
        }

        private void OnBikeShopActionClicked()
        {
            if (BikeRunProgression.TryBuyOrSelectBike(_previewBikeIdx))
            {
                _gm.ApplyCurrentPlayerSkin();
                RefreshHome();
            }
        }

        private void CycleFashion(int slot, int delta)
        {
            if (slot == 0) _prevHelmet = (_prevHelmet + delta + BikeRunProgression.Helmets.Length) % BikeRunProgression.Helmets.Length;
            else if (slot == 1) _prevVisor = (_prevVisor + delta + BikeRunProgression.Visors.Length) % BikeRunProgression.Visors.Length;
            else if (slot == 2) _prevPack = (_prevPack + delta + BikeRunProgression.Backpacks.Length) % BikeRunProgression.Backpacks.Length;
            else _prevJersey = (_prevJersey + delta + BikeRunProgression.Jerseys.Length) % BikeRunProgression.Jerseys.Length;

            _gm.PreviewRiderFashion(_prevHelmet, _prevVisor, _prevPack, _prevJersey);
            _gm.FocusRiderFashionSlot(slot);
            RefreshRiderTab();
        }

        private void BuyOrEquipFashion(int slot)
        {
            _gm.FocusRiderFashionSlot(slot);
            int curIdx = slot == 0 ? _prevHelmet : (slot == 1 ? _prevVisor : (slot == 2 ? _prevPack : _prevJersey));
            bool owned = slot == 0 ? BikeRunProgression.IsHelmetUnlocked(curIdx)
                : (slot == 1 ? BikeRunProgression.IsVisorUnlocked(curIdx)
                    : (slot == 2 ? BikeRunProgression.IsBackpackUnlocked(curIdx) : BikeRunProgression.IsJerseyUnlocked(curIdx)));
            int eqIdx = slot == 0 ? BikeRunProgression.SelectedHelmetIndex
                : (slot == 1 ? BikeRunProgression.SelectedVisorIndex
                    : (slot == 2 ? BikeRunProgression.SelectedBackpackIndex : BikeRunProgression.SelectedJerseyIndex));

            // If already equipped & non-stock, tapping upgrades Gear Enhancement ★1 -> ★3!
            if (owned && eqIdx == curIdx && curIdx > 0 && BikeRunProgression.GetFashionTier(slot, curIdx) < BikeRunProgression.MaxFashionTier)
            {
                if (BikeRunProgression.TryEnhanceFashionItem(slot, curIdx))
                {
                    if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayCheckpoint();
                    RefreshHome();
                }
                return;
            }

            bool ok = false;
            if (slot == 0) ok = BikeRunProgression.TryBuyOrSelectHelmet(_prevHelmet);
            else if (slot == 1) ok = BikeRunProgression.TryBuyOrSelectVisor(_prevVisor);
            else if (slot == 2) ok = BikeRunProgression.TryBuyOrSelectBackpack(_prevPack);
            else ok = BikeRunProgression.TryBuyOrSelectJersey(_prevJersey);

            if (ok)
            {
                _gm.ApplyCurrentRiderFashion();
                RefreshHome();
            }
        }

        private void ToggleAudioMute()
        {
            if (BikeRunAudio.Instance != null)
            {
                BikeRunAudio.Instance.ToggleMute();
                RefreshMuteIcons();
            }
        }

        private void RefreshMuteIcons()
        {
            bool muted = BikeRunSettings.IsAllAudioMuted;
            if (_homeMuteIcon != null) _homeMuteIcon.sprite = _icSettings;
            if (_hudMuteIcon != null) _hudMuteIcon.sprite = _icPause;
            if (_homeMuteBtnImg != null) _homeMuteBtnImg.sprite = muted ? _rndGrey : _rndBlue;
            if (_hudMuteBtnImg != null && _a9FlatGlassSprite != null)
            {
                _hudMuteBtnImg.sprite = _a9FlatGlassSprite;
                _hudMuteBtnImg.color = new Color(0.03f, 0.05f, 0.10f, 0.56f);
            }
        }

        private void OnClaimVictoryChestClicked()
        {
            if (BikeRunScenarioDirector.TryClaimVictoryChest(out int bonusCoins, out string partLabel))
            {
                if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayVictory();
                RefreshHome();
            }
            else
            {
                SelectHomeTab(HomeHubTab.Garage);
            }
        }

        private void OnPodiumSecondaryHookClicked()
        {
            if (BikeRunScenarioDirector.IsVictoryChestReady)
            {
                if (BikeRunScenarioDirector.TryClaimVictoryChest(out int bonusCoins, out string partLabel))
                {
                    if (BikeRunAudio.Instance != null) BikeRunAudio.Instance.PlayVictory();
                    _resUpgradeJumpBtn.GetComponent<Image>().sprite = _rectGrey;
                    _resUpgradeJumpBtn.interactable = false;
                    _resUpgradeJumpText.text = BikeRunLocalization.IsVietnamese
                        ? $"ĐÃ MỞ RƯƠNG! +{bonusCoins} XU & {partLabel}"
                        : $"CHEST CLAIMED! +{bonusCoins} COINS & {partLabel}";
                    return;
                }
            }
            _activeTab = HomeHubTab.Garage;
            _gm.ReturnToHome();
        }

        public void ShowHome()
        {
            if (_settingsModalGo != null) _settingsModalGo.SetActive(false);
            _homePanel.SetActive(true);
            _hudPanel.SetActive(false);
            _resultPanel.SetActive(false);
            SelectHomeTab(_activeTab);
        }

        public void RefreshHome()
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            int curPR = BikeRunProgression.GetCurrentBikePR();
            _homePrText.text = curPR.ToString("N0");
            _homeStarsText.text = $"{BikeRunProgression.GetTotalStars()}/{BikeRunProgression.MaxLevel * 3}";
            if (_homeBlueprintsText != null)
                _homeBlueprintsText.text = vi ? $"{BikeRunProgression.Blueprints:N0} BV" : $"{BikeRunProgression.Blueprints:N0} BP";
            _homeCoinsText.text = BikeRunProgression.Coins.ToString("N0");
            RefreshMuteIcons();

            // Equipped vehicle + Dynamic 3D Bike/Moto Icon + Star Rank + League + Active Bounty + 5/5 Gear Chest
            var curBike = BikeRunProgression.CurrentBike;
            int curStars = BikeRunProgression.CurrentBikeStars;
            string starStr = new string('★', curStars);
            if (_equippedRideIconImg != null)
            {
                bool isHeavyMoto = curBike.BodyStyle == VehicleBodyStyle.StreetMotorbike || curBike.BodyStyle == VehicleBodyStyle.HyperCyberBike;
                _equippedRideIconImg.sprite = (isHeavyMoto && _icMoto3D != null) ? _icMoto3D : _icBike;
            }
            if (_equippedRideNameTxt != null) _equippedRideNameTxt.text = $"{curBike.Name} {starStr}";
            int activeMods = 0;
            for (int s = 0; s < BikeRunProgression.TotalModSlots; s++)
                if (BikeRunProgression.IsModSlotUnlocked(s) && BikeRunProgression.GetEquippedModIndex(s) >= 0) activeMods++;
            if (_equippedRideClassTxt != null)
                _equippedRideClassTxt.text = vi ? $"{curBike.TierTag} • {activeMods} CHIP >>" : $"{curBike.TierTag} • {activeMods} CHIPS >>";

            LeagueTierInfo lg = BikeRunScenarioDirector.GetCurrentLeague();
            int bonusPct = Mathf.RoundToInt((lg.CoinBonusMultiplier - 1f) * 100f);
            if (_leagueTitleTxt != null)
            {
                string cupWord = vi ? "CÚP" : "CUPS";
                _leagueTitleTxt.text = bonusPct > 0
                    ? $"{lg.LeagueName} • {BikeRunScenarioDirector.Trophies} {cupWord} (+{bonusPct}%)"
                    : $"{lg.LeagueName} • {BikeRunScenarioDirector.Trophies} {cupWord}";
                _leagueTitleTxt.color = lg.BadgeColor;
            }
            BountyContractKind bk = BikeRunScenarioDirector.ActiveBountyKind;
            if (_bountyDescTxt != null) _bountyDescTxt.text = BikeRunScenarioDirector.GetBountyDescription(bk);
            if (_bountyRewardTxt != null)
            {
                int rew = BikeRunScenarioDirector.GetBountyCoinReward(bk);
                _bountyRewardTxt.text = vi ? $"THƯỞNG: +{rew} XU & +1 BV" : $"REWARD: +{rew} COINS & +1 BP";
            }

            bool chestReady = BikeRunScenarioDirector.IsVictoryChestReady;
            int chProg = BikeRunScenarioDirector.ChestProgress;
            int chMax = BikeRunScenarioDirector.ChestTargetWins;
            if (_victoryChestBtnImg != null)
                _victoryChestBtnImg.sprite = chestReady ? _rectYellow : _panelCarbonSteel;
            if (_victoryChestIconImg != null)
                _victoryChestIconImg.sprite = chestReady
                    ? (_icChestReady != null ? _icChestReady : _icChest)
                    : (_icChest != null ? _icChest : _icCrown);
            for (int p = 0; p < _victoryChestPips.Length; p++)
            {
                if (_victoryChestPips[p] != null)
                    _victoryChestPips[p].color = p < chProg ? (chestReady ? ColEmerald : ColGold) : ColPipOff;
            }
            if (_victoryChestJuice != null)
                _victoryChestJuice.idlePulse = chestReady;
            if (_victoryChestTitleTxt != null)
            {
                _victoryChestTitleTxt.text = chestReady
                    ? (vi ? $"MỞ RƯƠNG NGAY! ({chMax}/{chMax})" : $"CLAIM CHEST! ({chMax}/{chMax})")
                    : (vi ? $"RƯƠNG PHỤ TÙNG  {chProg}/{chMax}"
                          : $"GEAR CHEST  {chProg}/{chMax}");
                _victoryChestTitleTxt.color = chestReady ? Color.white : ColGold;
            }
            if (_victoryChestSubTxt != null)
            {
                _victoryChestSubTxt.text = chestReady
                    ? (vi ? "NHẬN PHỤ TÙNG + BV + XU!" : "CLAIM PART + BP + COINS!")
                    : (vi ? "ĐỦ 5 ĐIỂM THẮNG MỞ QUÀ!" : "5 WIN PTS -> FREE GEAR!");
                _victoryChestSubTxt.color = chestReady ? Color.white : ColSteelText;
            }

            if (_upgradeReadyDot != null)
                _upgradeReadyDot.SetActive(BikeRunProgression.HasAnyAffordableGarageAction());

            RefreshRaceLobby(curPR);
            RefreshGarageTab();
            RefreshBikesTab();
            RefreshRiderTab();
        }

        private void RefreshRaceLobby(int curPR)
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            var lv = _gm.CurrentLevelData;
            if (_cupTierSubText != null)
                _cupTierSubText.text = BikeRunScenarioDirector.GetCupTitleForChapter(lv.ChapterNumber);
            _chapterTitleText.text = lv.ChapterName;

            int chapStartLv = (lv.ChapterNumber - 1) * BikeRunProgression.StagesPerChapter + 1;
            for (int i = 0; i < 4; i++)
            {
                int stageLv = chapStartLv + i;
                bool unlocked = BikeRunProgression.IsLevelUnlocked(stageLv);
                bool selected = stageLv == lv.LevelNumber;
                bool isBoss = i == 3;
                int stars = BikeRunProgression.GetStageStars(stageLv);

                if (!unlocked)
                    _stageNodeImgs[i].sprite = _stageCardLocked != null ? _stageCardLocked : _sqGrey;
                else if (selected)
                    _stageNodeImgs[i].sprite = isBoss
                        ? (_stageCardBossActive != null ? _stageCardBossActive : _sqRed)
                        : (_stageCardActive != null ? _stageCardActive : _sqYellow);
                else
                    _stageNodeImgs[i].sprite = isBoss
                        ? (_stageCardBoss != null ? _stageCardBoss : _panelCarbonRed)
                        : (_stageCardUnlocked != null ? _stageCardUnlocked : _panelCarbonCyan);

                _stageNodeImgs[i].color = Color.white;
                if (_stageNodeJuices[i] != null)
                {
                    _stageNodeJuices[i].baseScale = selected ? 1.04f : 1.00f;
                    _stageNodeJuices[i].idlePulse = selected;
                    _stageNodeJuices[i].pulseAmount = 0.016f;
                }

                string modeTag = vi
                    ? (i == 0 ? "ĐUA TỐC ĐỘ" : (i == 1 ? "LOẠI TRỪ" : (i == 2 ? "TÍNH GIỜ" : "ĐẤU TRÙM")))
                    : (i == 0 ? "PACK RUSH" : (i == 1 ? "KNOCKOUT" : (i == 2 ? "BLITZ" : "BOSS DUEL")));
                _stageNodeNumTexts[i].text = vi ? $"MÀN {lv.ChapterNumber}-{i + 1}" : $"STAGE {lv.ChapterNumber}-{i + 1}";
                _stageNodeNumTexts[i].color = selected ? Color.white : (unlocked ? new Color(0.92f, 0.95f, 1.00f) : ColSteelText);
                _stageNodeModeTexts[i].text = modeTag;
                _stageNodeModeTexts[i].color = selected
                    ? (isBoss ? ColGold : new Color(1.00f, 0.92f, 0.66f))
                    : (isBoss ? ColFlame : (unlocked ? ColCyanNeon : new Color(0.55f, 0.64f, 0.78f)));

                _stageNodeLocks[i].SetActive(!unlocked);
                for (int s = 0; s < 3; s++)
                {
                    _stageNodeStarImgs[i, s].gameObject.SetActive(unlocked);
                    if (unlocked)
                        _stageNodeStarImgs[i, s].sprite = stars >= (s + 1) ? _icStarFull : _icStarEmpty;
                }
            }

            int diff = curPR - lv.RecommendedPR;
            if (diff >= 0)
            {
                _prRibbonBg.sprite = _panelCarbonCyan;
                _prStatusText.text = vi
                    ? $"ĐỦ SỨC ÁP ĐẢO!   LỰC CHIẾN {curPR}  VS  MỤC TIÊU {lv.RecommendedPR}"
                    : $"READY TO DOMINATE!   PR {curPR}  VS  TARGET {lv.RecommendedPR}";
                _prStatusText.color = ColEmerald;
            }
            else if (diff >= -20)
            {
                _prRibbonBg.sprite = _panelCarbonGold;
                _prStatusText.text = vi
                    ? $"CÂN SỨC GAY CẤN!   LỰC CHIẾN {curPR}  VS  MỤC TIÊU {lv.RecommendedPR}"
                    : $"CLOSE MATCHUP!   PR {curPR}  VS  TARGET {lv.RecommendedPR}";
                _prStatusText.color = ColGold;
            }
            else
            {
                _prRibbonBg.sprite = _panelCarbonRed;
                _prStatusText.text = vi
                    ? $"ĐỐI THỦ RẤT MẠNH!   LC {curPR}  VS  MỤC TIÊU {lv.RecommendedPR} (NÊN ĐỘ XE!)"
                    : $"TOUGH RIVALS!   PR {curPR}  VS  TARGET {lv.RecommendedPR} (UPGRADE!)";
                _prStatusText.color = ColFlame;
            }

            string nemesisHint = (!lv.IsBossStage && _gm.WantedNemesisRival != null)
                ? (vi ? $"  •  TRUY NÃ: {_gm.WantedNemesisRival.rivalName}" : $"  •  WANTED: {_gm.WantedNemesisRival.rivalName}")
                : "";
            _modeSubText.text = $"{lv.ModeBrief}{nemesisHint}";
            _raceBtnImg.sprite = lv.IsBossStage ? _rectRed : _rectGreen;
            _raceBtnIcon.sprite = lv.IsBossStage ? _icCrown : _icFlag;
            _raceBtnText.text = lv.IsBossStage
                ? (vi ? $"ĐẤU {lv.BossName}!" : $"DUEL {lv.BossName}!")
                : (vi ? "ĐUA NGAY!" : "RACE!");
        }

        private void RefreshGarageTab()
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            int bIdx = BikeRunProgression.SelectedBikeIndex;
            int stars = BikeRunProgression.CurrentBikeStars;
            int cap = BikeRunProgression.CurrentBikePartCap;
            var bike = BikeRunProgression.CurrentBike;

            if (_evoBikeTitleTxt != null)
                _evoBikeTitleTxt.text = vi
                    ? $"{bike.Name}  •  BẬC {stars}★  •  TRẦN PHỤ TÙNG CẤP {cap}"
                    : $"{bike.Name}  •  RANK {stars}★  •  PART CAP LV.{cap}";
            for (int s = 0; s < _evoStarImgs.Length; s++)
            {
                if (_evoStarImgs[s] != null)
                    _evoStarImgs[s].sprite = s < stars ? _icStarFull : _icStarEmpty;
            }
            if (_evoPerkPreviewTxt != null)
                _evoPerkPreviewTxt.text = BikeRunProgression.GetNextStarPerkPreview(stars);

            if (_evoActionBtnImg != null && _evoActionBtnTxt != null)
            {
                if (stars >= BikeRunProgression.MaxStarRank)
                {
                    _evoActionBtnImg.sprite = _rectGrey;
                    _evoActionBtnTxt.text = vi ? "ĐẠT 5★ TỐI ĐA!" : "MAX 5★ RANK!";
                }
                else
                {
                    BikeRunProgression.GetBikeEvolutionCost(bIdx, out int cCost, out int bpCost);
                    bool canEvo = BikeRunProgression.CanEvolveBike(bIdx);
                    _evoActionBtnImg.sprite = canEvo ? _rectYellow : _rectGrey;
                    _evoActionBtnTxt.text = vi
                        ? $"TIẾN HÓA {stars + 1}★\n{cCost} XU + {bpCost} BV"
                        : $"EVOLVE {stars + 1}★\n{cCost} COINS + {bpCost} BP";
                }
            }

            for (int t = 0; t < 3; t++)
            {
                if (_garageSubTabBtnImgs[t] != null)
                    _garageSubTabBtnImgs[t].sprite = (_garageSubTab == t) ? _rectYellow : _rectBlue;
            }
            if (_garageSubPartsRoot != null)   _garageSubPartsRoot.SetActive(_garageSubTab == 0);
            if (_garageSubChipsRoot != null)   _garageSubChipsRoot.SetActive(_garageSubTab == 1);
            if (_garageSubArsenalRoot != null) _garageSubArsenalRoot.SetActive(_garageSubTab == 2);

            UpdatePartModule(BikeRunProgression.FrameLevel, cap, stars, _frameLvTxt, _framePips, _frameCostTxt, _frameBtnImg, ColEmerald);
            UpdatePartModule(BikeRunProgression.TiresLevel, cap, stars, _tiresLvTxt, _tiresPips, _tiresCostTxt, _tiresBtnImg, ColCyanNeon);
            UpdatePartModule(BikeRunProgression.DrivetrainLevel, cap, stars, _driveLvTxt, _drivePips, _driveCostTxt, _driveBtnImg, ColGold);
            UpdatePartModule(BikeRunProgression.NitroLevel, cap, stars, _nitroLvTxt, _nitroPips, _nitroCostTxt, _nitroBtnImg, ColFlame);
            UpdatePartModule(BikeRunProgression.SuspensionLevel, cap, stars, _suspLvTxt, _suspPips, _suspCostTxt, _suspBtnImg, ColCyanNeon);
            UpdatePartModule(BikeRunProgression.BrakesLevel, cap, stars, _brakeLvTxt, _brakePips, _brakeCostTxt, _brakeBtnImg, ColPurple);

            RefreshModWorkbench();
            RefreshArsenalLab();
        }

        private void RefreshModWorkbench()
        {
            var mods = BikeRunProgression.TacticalMods;
            if (mods == null || mods.Length == 0) return;

            bool vi = BikeRunLocalization.IsVietnamese;
            if (!BikeRunProgression.IsModSlotUnlocked(_selectedModSlot))
                _selectedModSlot = 0;

            int[] eq = new int[3];
            for (int s = 0; s < 3; s++)
            {
                eq[s] = BikeRunProgression.GetEquippedModIndex(s);
                bool open = BikeRunProgression.IsModSlotUnlocked(s);
                if (_modSlotBtnImgs[s] == null || _modSlotTxts[s] == null) continue;

                if (!open)
                {
                    int reqStar = s == 1 ? 2 : 4;
                    _modSlotBtnImgs[s].sprite = _rectGrey;
                    _modSlotTxts[s].text = vi ? $"KHE CHIP {s + 1}\nCẦN XE {reqStar}★" : $"SLOT {s + 1}\nNEED {reqStar}★ BIKE";
                    _modSlotTxts[s].color = ColGold;
                }
                else
                {
                    _modSlotBtnImgs[s].sprite = (_selectedModSlot == s) ? _rectBlue : _panelCarbonCyan;
                    _modSlotTxts[s].text = eq[s] >= 0
                        ? (vi ? $"KHE {s + 1}: CẤP {BikeRunProgression.GetModLevel(eq[s])}\n{mods[eq[s]].Name}"
                              : $"SLOT {s + 1}: LV.{BikeRunProgression.GetModLevel(eq[s])}\n{mods[eq[s]].Name}")
                        : (vi ? $"KHE {s + 1}: TRỐNG\nCHẠM ĐỂ LẮP" : $"SLOT {s + 1}: EMPTY\nTAP TO EQUIP");
                    _modSlotTxts[s].color = Color.white;
                }
            }

            _previewModIdx = Mathf.Clamp(_previewModIdx, 0, mods.Length - 1);
            for (int m = 0; m < _chipGridCardImgs.Length && m < mods.Length; m++)
            {
                int lv = BikeRunProgression.GetModLevel(m);
                bool isSel = (m == _previewModIdx);
                int equippedSlot = -1;
                for (int s = 0; s < 3; s++)
                    if (BikeRunProgression.IsModSlotUnlocked(s) && eq[s] == m) equippedSlot = s;

                _chipGridCardImgs[m].sprite = isSel ? _panelCarbonGold : (equippedSlot >= 0 ? _panelCarbonCyan : _panelCarbonSteel);
                _chipGridNameTxts[m].text = mods[m].Name;
                _chipGridNameTxts[m].color = lv > 0 ? Color.white : ColSteelText;
                if (equippedSlot >= 0)
                {
                    _chipGridStateTxts[m].text = vi ? $"KHE {equippedSlot + 1}•C{lv}" : $"S{equippedSlot + 1}•LV.{lv}";
                    _chipGridStateTxts[m].color = ColEmerald;
                }
                else if (lv > 0)
                {
                    _chipGridStateTxts[m].text = vi ? $"CẤP {lv}/5" : $"LV.{lv}/5";
                    _chipGridStateTxts[m].color = ColGold;
                }
                else
                {
                    _chipGridStateTxts[m].text = vi ? "KHÓA" : "LOCKED";
                    _chipGridStateTxts[m].color = ColSteelText;
                }
            }

            TacticalModDef selMod = mods[_previewModIdx];
            int mLv = BikeRunProgression.GetModLevel(_previewModIdx);
            bool unlocked = mLv > 0;

            if (_modInspectNameTxt != null)
            {
                _modInspectNameTxt.text = unlocked
                    ? (vi ? $"{selMod.Name} • CẤP {mLv}/{BikeRunProgression.MaxModLevel}" : $"{selMod.Name} • LV.{mLv}/{BikeRunProgression.MaxModLevel}")
                    : (vi ? $"{selMod.Name} • CHƯA MỞ" : $"{selMod.Name} • LOCKED");
                _modInspectNameTxt.color = selMod.AccentColor;
            }
            if (_modInspectDescTxt != null)
                _modInspectDescTxt.text = selMod.GetEffectSummary(mLv);

            if (_modUpgradeBtnImg != null && _modUpgradeBtnTxt != null)
            {
                if (mLv >= BikeRunProgression.MaxModLevel)
                {
                    _modUpgradeBtnImg.sprite = _rectGrey;
                    _modUpgradeBtnTxt.text = vi ? "TỐI ĐA\nCẤP 5" : "MAXED\nLV.5";
                }
                else
                {
                    BikeRunProgression.GetModActionCost(_previewModIdx, out int cCost, out int bpCost);
                    bool canUp = BikeRunProgression.CanUnlockOrUpgradeMod(_previewModIdx);
                    _modUpgradeBtnImg.sprite = canUp ? (unlocked ? _rectGreen : _rectYellow) : _rectGrey;
                    _modUpgradeBtnTxt.text = unlocked
                        ? (vi ? $"LÊN CẤP {mLv + 1}\n{cCost} XU+{bpCost} BV" : $"LV.{mLv + 1} UPGRADE\n{cCost} C+{bpCost} BP")
                        : (vi ? $"MỞ KHÓA\n{cCost} XU+{bpCost} BV" : $"UNLOCK\n{cCost} C+{bpCost} BP");
                }
            }

            if (_modEquipBtnImg != null && _modEquipBtnTxt != null)
            {
                int slotEq = BikeRunProgression.GetEquippedModIndex(_selectedModSlot);
                if (!unlocked)
                {
                    _modEquipBtnImg.sprite = _rectGrey;
                    _modEquipBtnTxt.text = vi ? "CHƯA MỞ\nCHIP" : "CHIP\nLOCKED";
                }
                else if (slotEq == _previewModIdx)
                {
                    _modEquipBtnImg.sprite = _rectGrey;
                    _modEquipBtnTxt.text = vi ? $"ĐANG GẮN\nKHE {_selectedModSlot + 1}" : $"EQUIPPED\nSLOT {_selectedModSlot + 1}";
                }
                else
                {
                    _modEquipBtnImg.sprite = _rectBlue;
                    _modEquipBtnTxt.text = vi ? $"GẮN VÀO\nKHE {_selectedModSlot + 1}" : $"EQUIP TO\nSLOT {_selectedModSlot + 1}";
                }
            }
        }

        private void RefreshArsenalLab()
        {
            var ars = BikeRunProgression.ArsenalItems;
            if (ars == null) return;
            bool vi = BikeRunLocalization.IsVietnamese;
            for (int a = 0; a < 6 && a < ars.Length; a++)
            {
                int lv = BikeRunProgression.GetArsenalLevelByIndex(a);
                ArsenalTechDef def = ars[a];
                if (_arsenalTitleTxts[a] != null) _arsenalTitleTxts[a].text = def.Name;
                if (_arsenalDescTxts[a] != null) _arsenalDescTxts[a].text = def.GetEffectSummary(lv);
                for (int p = 0; p < 5; p++)
                {
                    if (_arsenalPips[a, p] != null)
                        _arsenalPips[a, p].color = p < lv ? def.AccentColor : ColPipOff;
                }

                if (lv >= BikeRunProgression.MaxArsenalLevel)
                {
                    _arsenalLvTxts[a].text = vi ? "TỐI ĐA" : "MAX";
                    _arsenalCostTxts[a].text = vi ? "ĐÃ NÂNG TỐI ĐA!" : "MAX LEVEL REACHED!";
                    _arsenalBtnImgs[a].sprite = _rectGrey;
                }
                else
                {
                    BikeRunProgression.GetArsenalUpgradeCost(a, out int cCost, out int bpCost);
                    bool canUp = BikeRunProgression.CanUpgradeArsenalItem(a);
                    _arsenalLvTxts[a].text = vi ? $"CẤP {lv}/5" : $"LV.{lv}/5";
                    _arsenalCostTxts[a].text = vi ? $"{cCost} XU + {bpCost} BV   NÂNG CẤP!" : $"{cCost} COINS + {bpCost} BP   UPGRADE!";
                    _arsenalBtnImgs[a].sprite = canUp ? _rectGreen : _rectGrey;
                }
            }
        }

        private void UpdatePartModule(int lv, int cap, int stars, Text lvTxt, Image[] pips, Text costTxt, Image btnImg, Color pipColor)
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            for (int i = 0; i < pips.Length; i++)
            {
                if (i < lv)
                {
                    float heat = i / (float)Mathf.Max(1, pips.Length - 1);
                    pips[i].color = Color.Lerp(pipColor, Color.white, heat * 0.25f);
                }
                else if (i < cap)
                {
                    pips[i].color = ColPipOff;
                }
                else
                {
                    pips[i].color = new Color(0.28f, 0.22f, 0.12f, 0.50f);
                }
            }

            if (lv >= BikeRunProgression.MaxPartLevel)
            {
                lvTxt.text = vi ? "TỐI ĐA" : "MAX";
                costTxt.text = vi ? "ĐÃ ĐẠT CẤP TỐI ĐA!" : "MAX LEVEL REACHED!";
                btnImg.sprite = _rectGrey;
            }
            else if (lv >= cap)
            {
                lvTxt.text = vi ? $"CẤP {lv}/{cap}" : $"LV.{lv}/{cap}";
                bool canEvo = BikeRunProgression.CanEvolveBike(BikeRunProgression.SelectedBikeIndex);
                costTxt.text = vi
                    ? $"TIẾN HÓA {stars + 1}★ MỞ CẤP {Mathf.Min(10, cap + 2)}!"
                    : $"EVOLVE {stars + 1}★ FOR CAP LV.{Mathf.Min(10, cap + 2)}!";
                btnImg.sprite = canEvo ? _rectYellow : _rectGrey;
            }
            else
            {
                int cost = BikeRunProgression.GetPartUpgradeCost(lv);
                lvTxt.text = vi ? $"CẤP {lv}/{cap}" : $"LV.{lv}/{cap}";
                costTxt.text = vi ? $"{cost} XU   NÂNG CẤP!" : $"{cost} COINS   UPGRADE!";
                btnImg.sprite = BikeRunProgression.Coins >= cost ? _rectGreen : _rectGrey;
            }
        }

        private void RefreshBikesTab()
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            var b = BikeRunProgression.Bikes[_previewBikeIdx];
            int bStars = BikeRunProgression.GetBikeStars(_previewBikeIdx);
            int bPR = BikeRunProgression.GetBikePR(_previewBikeIdx);
            string starBar = new string('★', bStars) + new string('☆', BikeRunProgression.MaxStarRank - bStars);
            _bikeNameText.text = b.Name;
            _bikeClassTierText.text = vi
                ? $"{b.TierTag} • {starBar} • LỰC CHIẾN {bPR}"
                : $"{b.TierTag} • {starBar} • PR {bPR}";
            bool isLeg = b.BodyStyle == VehicleBodyStyle.HyperCyberBike;
            bool isEpic = b.BodyStyle == VehicleBodyStyle.FatSnowEBike || b.BodyStyle == VehicleBodyStyle.StreetMotorbike;
            _bikeClassTierText.color = isLeg ? ColGold : (isEpic ? ColPurple : ColCyanNeon);
            _bikePerkText.text = $"[{b.PerkTitle}]  {b.PerkDesc}";

            FillStatPips(_spdPips, Mathf.Clamp01((b.BaseSpeed - 15.0f) / 10.5f), ColEmerald);
            FillStatPips(_accPips, Mathf.Clamp01((b.BaseAccel - 11.5f) / 10.0f), ColCyanNeon);
            FillStatPips(_grpPips, Mathf.Clamp01((b.BaseGrip - 0.88f) / 0.56f), ColGold);
            FillStatPips(_ntrPips, Mathf.Clamp01((b.BaseNitro - 5.0f) / 5.8f), ColFlame);

            bool owned = BikeRunProgression.IsBikeUnlocked(_previewBikeIdx);
            bool equipped = BikeRunProgression.SelectedBikeIndex == _previewBikeIdx;

            if (equipped)
            {
                _bikeActionText.text = vi ? "ĐANG SỬ DỤNG" : "EQUIPPED";
                _bikeActionImg.sprite = _rectGrey;
            }
            else if (owned)
            {
                _bikeActionText.text = vi ? "CHỌN LÁI XE NÀY!" : "SELECT RIDE!";
                _bikeActionImg.sprite = _rectBlue;
            }
            else
            {
                _bikeActionText.text = vi ? $"MỞ KHÓA   {b.Price:N0} XU" : $"UNLOCK   {b.Price:N0} COINS";
                _bikeActionImg.sprite = BikeRunProgression.Coins >= b.Price ? _rectGreen : _rectGrey;
            }
        }

        private static void FillStatPips(Image[] pips, float norm, Color activeCol)
        {
            int lit = Mathf.Clamp(Mathf.RoundToInt(norm * pips.Length), 1, pips.Length);
            for (int i = 0; i < pips.Length; i++)
            {
                if (i < lit)
                {
                    float heat = i / (float)Mathf.Max(1, pips.Length - 1);
                    pips[i].color = Color.Lerp(activeCol, Color.white, heat * 0.24f);
                }
                else
                {
                    pips[i].color = ColPipOff;
                }
            }
        }

        private void RefreshRiderTab()
        {
            int rIdx = BikeRunProgression.SelectedRiderIndex;
            _riderCharText.text = BikeRunProgression.GetRiderDisplayName(rIdx);

            UpdateWardrobeRow(0, _prevHelmet, BikeRunProgression.Helmets[_prevHelmet], BikeRunProgression.IsHelmetUnlocked(_prevHelmet), BikeRunProgression.SelectedHelmetIndex == _prevHelmet, _helmetValText, _helmetBtnText, _helmetBtnImg);
            UpdateWardrobeRow(1, _prevVisor, BikeRunProgression.Visors[_prevVisor], BikeRunProgression.IsVisorUnlocked(_prevVisor), BikeRunProgression.SelectedVisorIndex == _prevVisor, _visorValText, _visorBtnText, _visorBtnImg);
            UpdateWardrobeRow(2, _prevPack, BikeRunProgression.Backpacks[_prevPack], BikeRunProgression.IsBackpackUnlocked(_prevPack), BikeRunProgression.SelectedBackpackIndex == _prevPack, _packValText, _packBtnText, _packBtnImg);
            UpdateWardrobeRow(3, _prevJersey, BikeRunProgression.Jerseys[_prevJersey], BikeRunProgression.IsJerseyUnlocked(_prevJersey), BikeRunProgression.SelectedJerseyIndex == _prevJersey, _jerseyValText, _jerseyBtnText, _jerseyBtnImg);
        }

        private void UpdateWardrobeRow(int slotIdx, int itemIdx, FashionItemDef item, bool owned, bool equipped, Text valTxt, Text btnTxt, Image btnImg)
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            int tier = BikeRunProgression.GetFashionTier(slotIdx, itemIdx);
            float scale = BikeRunProgression.GetFashionTierScale(slotIdx, itemIdx);
            string perkStr = "";
            if (itemIdx > 0)
            {
                if (slotIdx == 0) perkStr = vi ? $" [+{Mathf.RoundToInt(item.BonusPR * scale)} LC]" : $" [+{Mathf.RoundToInt(item.BonusPR * scale)} PR]";
                else if (slotIdx == 1) perkStr = $" [+{Mathf.RoundToInt(item.PowerupDurBonus * scale * 100f)}% ITEM]";
                else if (slotIdx == 2) perkStr = $" [+{Mathf.RoundToInt(item.NitroDurBonus * scale * 100f)}% NITRO]";
                else perkStr = vi ? $" [+{Mathf.RoundToInt(item.CoinBonusPct * scale * 100f)}% XU]" : $" [+{Mathf.RoundToInt(item.CoinBonusPct * scale * 100f)}% COINS]";
            }

            string starBadge = (itemIdx > 0 && owned) ? $" ★{tier}" : "";
            valTxt.text = item.Name + starBadge + perkStr;

            if (equipped)
            {
                if (itemIdx > 0 && tier < BikeRunProgression.MaxFashionTier)
                {
                    int upCost = BikeRunProgression.GetFashionEnhanceCoinCost(slotIdx, itemIdx);
                    btnTxt.text = vi ? $"LÊN ★{tier + 1} ({upCost} XU)" : $"UP ★{tier + 1} ({upCost} C)";
                    btnImg.sprite = BikeRunProgression.Coins >= upCost ? _rectGreen : _rectGrey;
                }
                else
                {
                    btnTxt.text = itemIdx > 0 ? (vi ? "★3 TỐI ĐA" : "★3 MAX") : (vi ? "ĐANG MẶC" : "EQUIPPED");
                    btnImg.sprite = _rectGrey;
                }
            }
            else if (owned) { btnTxt.text = vi ? "MẶC NGAY" : "EQUIP"; btnImg.sprite = _rectBlue; }
            else { btnTxt.text = vi ? $"{item.Price} XU" : $"{item.Price} COINS"; btnImg.sprite = BikeRunProgression.Coins >= item.Price ? _rectYellow : _rectGrey; }
        }

        // =========================================================================
        // RACING HUD & PODIUM RESULT RUNTIME UPDATES
        // =========================================================================
        public void ShowRacingHud()
        {
            if (_settingsModalGo != null) _settingsModalGo.SetActive(false);
            _homePanel.SetActive(false);
            _hudPanel.SetActive(true);
            _resultPanel.SetActive(false);
            _hudLevelLabel.text = _gm.CurrentLevelData.Title;
            bool showGuide = BikeRunSettings.ShowSteerGuideEnabled;
            _hintTimer = showGuide ? 4.0f : 0f;
            _hintGroup.alpha = showGuide ? 1f : 0f;
            if (_hintText != null)
            {
                _hintText.text = BikeRunSettings.AutoDriveEnabled
                    ? BikeRunLocalization.Tr("GIỮ NỬA PHẢI = GA & TỰ LÁI  •  GIỮ TRÁI = DRIFT  •  BẤM [NITRO] & [ATK]", "HOLD RIGHT = GAS & AUTO-STEER  •  HOLD LEFT = DRIFT  •  TAP [NITRO] & [ATK]")
                    : BikeRunLocalization.Tr("GIỮ ĐỂ TĂNG TỐC • TRƯỢT NGANG ĐỂ LÁI & NÉ ĐÒN!", "HOLD TO ACCELERATE • SLIDE LEFT/RIGHT TO STEER!");
            }
            _calloutGroup.alpha = 0f;
            _finalSprintBannerGo.SetActive(false);
            _draftBadgeGo.SetActive(false);
            if (_modeTimerGo != null) _modeTimerGo.SetActive(false);
            if (_feverBadgeGo != null) _feverBadgeGo.SetActive(false);
            if (_powerupBadgeGo != null) _powerupBadgeGo.SetActive(false);
            if (_bossBarGo != null) _bossBarGo.SetActive(false);
            if (_rearRadarGo != null) _rearRadarGo.SetActive(false);
            if (_tacticalWeaponGo != null) _tacticalWeaponGo.SetActive(false);

            // Sync Curved 180-Deg Launch Tachometer Green Sweet-Spot & Redline Arcs with equipped Launch Igniter Mod Chip!
            BikeRunBikeController.GetRocketStartZone(out float min01, out float max01);
            if (_rocketSweetArcImg != null)
            {
                _rocketSweetArcImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -min01 * 180f);
                _rocketSweetArcImg.fillAmount = Mathf.Clamp01(max01 - min01) * 0.5f;
            }
            if (_rocketRedArcImg != null)
            {
                _rocketRedArcImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -max01 * 180f);
                _rocketRedArcImg.fillAmount = Mathf.Clamp01(1f - max01) * 0.5f;
            }

            RefreshMuteIcons();
            UpdateRacingHud();
        }

        public void ShowCountdownText(string text)
        {
            bool isGo = text == "GO!" || text == "XUẤT PHÁT!";
            _calloutText.text = text;
            _calloutText.fontSize = isGo ? 88 : 80;
            _calloutText.color = isGo ? ColEmerald : ColGold;
            _calloutRect.localScale = Vector3.one * 1.32f;
            _calloutGroup.alpha = 1f;
            _calloutTimer = 0.85f;
        }

        public void ShowCallout(string text, Color color)
        {
            _calloutText.text = text;
            _calloutText.fontSize = 48;
            _calloutText.color = color;
            _calloutRect.localScale = Vector3.one * 1.20f;
            _calloutGroup.alpha = 1f;
            _calloutTimer = 1.45f;
        }

        public void PulseCoinCounter() => _coinPulse = 1f;

        public void UpdateRacingHud()
        {
            if (_gm == null || _gm.PlayerBike == null) return;
            var bike = _gm.PlayerBike;

            int rank = _gm.PlayerRank;
            Color rankAccent = rank == 1 ? ColGold : (rank <= 3 ? ColCyanNeon : Color.white);
            _hudRankBigText.text = rank.ToString();
            _hudRankBigText.color = rankAccent;
            if (_hudRankAccentBar != null) _hudRankAccentBar.color = rankAccent;
            _hudRankTotalText.text = $"/ {_gm.TotalRacers}";

            bool vi = BikeRunLocalization.IsVietnamese;
            float gap = _gm.GetGapToLeaderMeters();
            _hudGapText.text = rank == 1
                ? (vi ? $"DẪN +{Mathf.RoundToInt(Mathf.Max(0f, gap))}m" : $"LEAD +{Mathf.RoundToInt(Mathf.Max(0f, gap))}m")
                : (vi ? $"KÉM {Mathf.RoundToInt(Mathf.Abs(gap))}m" : $"-{Mathf.RoundToInt(Mathf.Abs(gap))}m");
            _hudGapText.color = rank == 1 ? ColEmerald : ColCyanNeon;

            _hudCoinsText.text = _gm.RacePickedCoins.ToString();

            // Frameless Asphalt-9 Digital Speedometer!
            float speedKmh = bike.currentSpeed * 3.6f;
            int kmh = Mathf.RoundToInt(speedKmh);
            _hudSpeedNumText.text = kmh.ToString();
            Color spdCol = kmh >= 98 ? ColFlame : (kmh >= 74 ? ColGold : ColCyanNeon);
            _hudSpeedNumText.color = kmh >= 98 ? ColGold : Color.white;
            _hudSpeedUnitText.color = spdCol;

            float barW = 904f;
            _gm.GetHudRadarData(out bool isElimHud, out float barFill01, out float playerDot01, _hudRivalDots01, _hudRivalAlive);
            if (_hudProgressEndIcon != null)
                _hudProgressEndIcon.sprite = isElimHud ? _icCrown : _icFlag;
            _progressFill.sizeDelta = new Vector2(barW * barFill01, 0f);
            _playerDot.anchoredPosition = new Vector2(barW * playerDot01, 0f);

            for (int i = 0; i < _rivalDots.Length; i++)
            {
                bool alive = _hudRivalAlive[i];
                if (_rivalDots[i].gameObject.activeSelf != alive)
                    _rivalDots[i].gameObject.SetActive(alive);
                if (alive)
                    _rivalDots[i].anchoredPosition = new Vector2(barW * _hudRivalDots01[i], 0f);
            }

            // Asphalt-9 Top-Center Horizontal Nitro Bar + Split-Screen Minimalist Touch Strips!
            Color shockwaveViolet = new Color(0.92f, 0.30f, 1.00f);
            float nitroNorm = bike.IsNitroOverdrive
                ? Mathf.Clamp01(bike.boostTimer / Mathf.Max(0.5f, BikeRunProgression.GetNitroDuration()))
                : bike.NitroNormalized;
            bool shockReady = !bike.IsNitroOverdrive && bike.nitroCharge >= 95f;
            bool canFire = bike.CanManualNitro;

            Color barCol = bike.IsShockwaveNitro
                ? shockwaveViolet
                : (bike.IsNitroOverdrive ? ColFlame : (shockReady ? shockwaveViolet : (canFire ? ColGold : ColCyanNeon)));

            if (_a9TopNitroFillImg != null)
            {
                _a9TopNitroFillImg.fillAmount = nitroNorm;
                _a9TopNitroFillImg.color = barCol;
            }
            if (_a9TopNitroGlowBar != null)
                _a9TopNitroGlowBar.color = new Color(barCol.r, barCol.g, barCol.b, (shockReady || bike.IsNitroOverdrive) ? 0.85f : 0.38f);

            bool autoMode = BikeRunSettings.AutoDriveEnabled;
            if (_a9SplitZonesRootGo != null && _a9SplitZonesRootGo.activeSelf != autoMode)
                _a9SplitZonesRootGo.SetActive(autoMode);
            if (_manualNitroBtnClusterGo != null && _manualNitroBtnClusterGo.activeSelf != !autoMode)
                _manualNitroBtnClusterGo.SetActive(!autoMode);

            if (autoMode && _a9LeftZoneBgImg != null && _a9RightZoneBgImg != null)
            {
                // Left Half Minimalist Strip + Edge Glow
                bool leftActive = bike.IsLeftTouchActive || (_gm.State == BikeRunState.Countdown && bike.CountdownRev01 > 0.05f);
                if (_a9LeftEdgePulseImg != null)
                    _a9LeftEdgePulseImg.color = new Color(1.0f, 0.44f, 0.14f, leftActive ? 0.65f : 0f);

                if (_gm.State == BikeRunState.Countdown)
                {
                    bool sweet = bike.IsRevInSweetSpot;
                    _a9LeftZoneBgImg.color = sweet ? new Color(0.06f, 0.34f, 0.18f, 0.56f) : new Color(0.03f, 0.05f, 0.10f, 0.38f);
                    _a9LeftZoneBarImg.color = sweet ? ColEmerald : ColGold;
                    _a9LeftZoneIconImg.sprite = _icBolt;
                    _a9LeftZoneTitleTxt.text = vi ? "GIỮ ĐỂ ĐỀ-PA" : "HOLD TO REV";
                    _a9LeftZoneSubTxt.text = sweet ? (vi ? "VÙNG XANH +45% NITRO!" : "GREEN ZONE +45%!") : (vi ? "CHẠM GIỮ MÀN HÌNH" : "PRESS & HOLD");
                }
                else if (bike.IsSpinning360)
                {
                    _a9LeftZoneBgImg.color = new Color(0.44f, 0.22f, 0.04f, 0.58f);
                    _a9LeftZoneBarImg.color = ColGold;
                    _a9LeftZoneIconImg.sprite = _icSonic;
                    _a9LeftZoneTitleTxt.text = vi ? "XOAY 360°!" : "360° SPIN!";
                    _a9LeftZoneSubTxt.text = vi ? "HÚC VĂNG ĐỐI THỦ" : "KNOCKDOWN WAVE";
                }
                else if (bike.IsDrifting)
                {
                    _a9LeftZoneBgImg.color = new Color(0.42f, 0.10f, 0.06f, 0.54f);
                    _a9LeftZoneBarImg.color = ColFlame;
                    _a9LeftZoneIconImg.sprite = _icTires;
                    _a9LeftZoneTitleTxt.text = "DRIFTING +NITRO";
                    _a9LeftZoneSubTxt.text = vi ? "2X TRÁI • XOAY 360°" : "2X LEFT • 360° SPIN";
                }
                else
                {
                    bool rivalAdjacent = _gm.State == BikeRunState.Racing && _gm.HasMeleeTargetInRange(out _);
                    _a9LeftZoneBgImg.color = rivalAdjacent ? new Color(0.28f, 0.08f, 0.08f, 0.46f) : new Color(0.03f, 0.05f, 0.10f, 0.32f);
                    _a9LeftZoneBarImg.color = rivalAdjacent ? ColFlame : new Color(1f, 0.58f, 0.18f, 0.65f);
                    _a9LeftZoneIconImg.sprite = _icBrakes;
                    _a9LeftZoneTitleTxt.text = vi ? "GIỮ TRÁI • DRIFT" : "HOLD LEFT • DRIFT";
                    _a9LeftZoneSubTxt.text = rivalAdjacent
                        ? (vi ? "2X TRÁI • XOAY 360° HẠ ĐỊCH!" : "2X LEFT • 360° KNOCKDOWN!")
                        : (vi ? "SẠC NITRO • 2X XOAY 360°" : "CHARGE NITRO • 2X 360°");
                }

                // Right Half Tappable & Holdable [NITRO] Strip + Edge Glow
                bool rightActive = bike.IsRightTouchActive;
                Color rightEdgeCol = (bike.IsShockwaveNitro || shockReady) ? shockwaveViolet : ColCyanNeon;
                if (_a9RightEdgePulseImg != null)
                    _a9RightEdgePulseImg.color = new Color(rightEdgeCol.r, rightEdgeCol.g, rightEdgeCol.b, rightActive ? 0.65f : 0f);

                if (bike.IsShockwaveNitro)
                {
                    _a9RightZoneBgImg.color = new Color(0.32f, 0.06f, 0.44f, 0.62f);
                    _a9RightZoneBarImg.color = shockwaveViolet;
                    _a9RightZoneIconImg.sprite = _icBolt;
                    _a9RightZoneTitleTxt.text = "SHOCKWAVE!";
                    _a9RightZoneSubTxt.text = vi ? "GIỮ PHẢI ĐỂ DUY TRÌ GA" : "HOLD RIGHT TO KEEP DRIVING";
                }
                else if (bike.IsNitroOverdrive)
                {
                    _a9RightZoneBgImg.color = new Color(0.06f, 0.24f, 0.38f, 0.56f);
                    _a9RightZoneBarImg.color = canFire ? shockwaveViolet : ColFlame;
                    _a9RightZoneIconImg.sprite = _icBolt;
                    _a9RightZoneTitleTxt.text = canFire ? (vi ? "[BẤM NỮA -> SHOCKWAVE!]" : "[TAP -> SHOCKWAVE!]") : (vi ? "ĐANG ĐỐT NITRO!" : "NITRO ACTIVE!");
                    _a9RightZoneSubTxt.text = vi ? "GIỮ PHẢI ĐỂ GA • TRÁI NGẮT" : "HOLD RIGHT FOR GAS • LEFT CUT";
                }
                else if (shockReady && canFire)
                {
                    _a9RightZoneBgImg.color = new Color(0.30f, 0.06f, 0.40f, 0.60f);
                    _a9RightZoneBarImg.color = shockwaveViolet;
                    _a9RightZoneIconImg.sprite = _icBolt;
                    _a9RightZoneTitleTxt.text = vi ? "[SHOCKWAVE!] BẤM NGAY" : "[SHOCKWAVE!] TAP NOW";
                    _a9RightZoneSubTxt.text = vi ? "BẤM Ô NÀY HOẶC 2X PHẢI!" : "TAP HERE OR 2X RIGHT!";
                }
                else if (canFire)
                {
                    _a9RightZoneBgImg.color = new Color(0.05f, 0.16f, 0.28f, 0.52f);
                    _a9RightZoneBarImg.color = ColGold;
                    _a9RightZoneIconImg.sprite = _icNitroCan;
                    _a9RightZoneTitleTxt.text = vi ? $"[NITRO {Mathf.RoundToInt(bike.nitroCharge)}%] BẤM / 2X" : $"[NITRO {Mathf.RoundToInt(bike.nitroCharge)}%] TAP / 2X";
                    _a9RightZoneSubTxt.text = vi ? "GIỮ NỬA PHẢI: GA & TỰ LÁI" : "HOLD RIGHT: GAS & AUTO-STEER";
                }
                else
                {
                    _a9RightZoneBgImg.color = new Color(0.03f, 0.05f, 0.10f, 0.36f);
                    _a9RightZoneBarImg.color = rightActive ? ColEmerald : new Color(0.20f, 0.72f, 0.95f, 0.42f);
                    _a9RightZoneIconImg.sprite = _icNitroCan;
                    _a9RightZoneTitleTxt.text = vi ? "GIỮ PHẢI • GA & TỰ LÁI" : "HOLD RIGHT • AUTO-DRIVE";
                    _a9RightZoneSubTxt.text = vi ? $"NITRO {Mathf.RoundToInt(bike.nitroCharge)}% (GIỮ TRÁI ĐỂ SẠC)" : $"NITRO {Mathf.RoundToInt(bike.nitroCharge)}% (DRIFT TO CHARGE)";
                }
            }
            else if (!autoMode && _nitroFireBtn != null)
            {
                _nitroRadialFillImg.fillAmount = nitroNorm;
                _nitroRadialFillImg.color = barCol;
                _nitroFireBtn.interactable = canFire;
                if (_nitroBtnJuice != null) _nitroBtnJuice.idlePulse = canFire || bike.IsNitroOverdrive;
                _nitroFireImg.sprite = bike.IsNitroOverdrive ? _rndRed : (canFire ? _rndBlue : _rndGrey);
                _nitroCenterIcon.sprite = bike.IsNitroOverdrive ? _icBolt : _icNitroCan;
                _nitroFireText.text = bike.IsNitroOverdrive ? "ACTIVE!" : (canFire ? "NITRO!" : $"{Mathf.RoundToInt(bike.nitroCharge)}%");
            }

            if (_draftBadgeGo.activeSelf != bike.isDrafting)
                _draftBadgeGo.SetActive(bike.isDrafting);

            // Always-Visible Flat Smoked-Glass [ATK] Button during Racing (1-Tap Weapon Fire OR 360° Spin Knockdown)!
            if (_tacticalWeaponGo != null)
            {
                bool showAtk = _gm.State == BikeRunState.Racing;
                if (_tacticalWeaponGo.activeSelf != showAtk)
                    _tacticalWeaponGo.SetActive(showAtk);

                if (showAtk)
                {
                    var atkRt = _tacticalWeaponGo.GetComponent<RectTransform>();
                    if (atkRt != null)
                        atkRt.anchoredPosition = autoMode ? new Vector2(-24f, 96f) : new Vector2(-24f, 232f);

                    if (bike.HasHeldTacticalItem)
                    {
                        if (_tacticalWeaponBtn != null) _tacticalWeaponBtn.interactable = true;
                        if (_tacticalWeaponJuice != null) _tacticalWeaponJuice.idlePulse = true;
                        BikeRunPowerupType wt = (BikeRunPowerupType)bike.heldTacticalItem;
                        if (wt == BikeRunPowerupType.EmpShockwave)
                        {
                            _tacticalWeaponBg.color = new Color(0.26f, 0.06f, 0.40f, 0.70f);
                            if (_tacticalWeaponAccentBar != null) _tacticalWeaponAccentBar.color = shockwaveViolet;
                            _tacticalWeaponIcon.sprite = _icEmp;
                            _tacticalWeaponTxt.text = vi ? "ATK • SÉT EMP!" : "ATK • FIRE EMP!";
                            if (_tacticalWeaponSubTxt != null) _tacticalWeaponSubTxt.text = vi ? "BẤM ĐÁNH VĂNG CẢ CỤM" : "TAP FOR EMP BLAST";
                        }
                        else if (wt == BikeRunPowerupType.CrashHammer)
                        {
                            _tacticalWeaponBg.color = new Color(0.40f, 0.08f, 0.05f, 0.70f);
                            if (_tacticalWeaponAccentBar != null) _tacticalWeaponAccentBar.color = ColFlame;
                            _tacticalWeaponIcon.sprite = _icHammerThrow;
                            _tacticalWeaponTxt.text = vi ? "ATK • NÉM BÚA!" : "ATK • HAMMER!";
                            if (_tacticalWeaponSubTxt != null) _tacticalWeaponSubTxt.text = vi ? "BẤM NÉM HẠ ĐỐI THỦ" : "TAP TO WRECK RIVAL";
                        }
                        else if (wt == BikeRunPowerupType.CryoSlowBomb)
                        {
                            _tacticalWeaponBg.color = new Color(0.04f, 0.22f, 0.38f, 0.70f);
                            if (_tacticalWeaponAccentBar != null) _tacticalWeaponAccentBar.color = ColCyanNeon;
                            _tacticalWeaponIcon.sprite = _icCryoBomb;
                            _tacticalWeaponTxt.text = vi ? "ATK • BOM BĂNG!" : "ATK • CRYO BOMB!";
                            if (_tacticalWeaponSubTxt != null) _tacticalWeaponSubTxt.text = vi ? "BẤM ĐÓNG BĂNG ĐỊCH" : "TAP TO FREEZE PACK";
                        }
                        else
                        {
                            _tacticalWeaponBg.color = new Color(0.36f, 0.25f, 0.04f, 0.70f);
                            if (_tacticalWeaponAccentBar != null) _tacticalWeaponAccentBar.color = ColGold;
                            _tacticalWeaponIcon.sprite = _icStarFull;
                            _tacticalWeaponTxt.text = vi ? "ATK • HÓA 24K!" : "ATK • 24K CORE!";
                            if (_tacticalWeaponSubTxt != null) _tacticalWeaponSubTxt.text = vi ? "BẤT TỬ & NHÂN ĐÔI XU" : "INVINCIBLE & 2X COINS";
                        }
                    }
                    else
                    {
                        float cd = bike.MeleeCooldownRemaining;
                        bool cooling = cd > 0.05f;
                        bool targetNear = !cooling && _gm.HasMeleeTargetInRange(out _);
                        if (_tacticalWeaponBtn != null) _tacticalWeaponBtn.interactable = !cooling;
                        if (_tacticalWeaponJuice != null) _tacticalWeaponJuice.idlePulse = targetNear;

                        if (cooling)
                        {
                            _tacticalWeaponBg.color = new Color(0.03f, 0.05f, 0.10f, 0.28f);
                            if (_tacticalWeaponAccentBar != null) _tacticalWeaponAccentBar.color = new Color(0.5f, 0.58f, 0.70f, 0.35f);
                            _tacticalWeaponIcon.sprite = _icSonic;
                            _tacticalWeaponTxt.text = $"ATK  {cd:F1}s";
                            if (_tacticalWeaponSubTxt != null) _tacticalWeaponSubTxt.text = vi ? "ĐANG HỒI ĐÒN..." : "RECHARGING...";
                        }
                        else if (targetNear)
                        {
                            _tacticalWeaponBg.color = new Color(0.46f, 0.07f, 0.07f, 0.72f);
                            if (_tacticalWeaponAccentBar != null) _tacticalWeaponAccentBar.color = ColFlame;
                            _tacticalWeaponIcon.sprite = _icHammerThrow;
                            _tacticalWeaponTxt.text = vi ? "ATK • HÚC 360°!" : "ATK • 360° SLAM!";
                            if (_tacticalWeaponSubTxt != null) _tacticalWeaponSubTxt.text = vi ? "ĐỊCH TRONG TẦM ĐÁNH!" : "RIVAL IN STRIKE RANGE!";
                        }
                        else
                        {
                            _tacticalWeaponBg.color = new Color(0.04f, 0.07f, 0.14f, 0.46f);
                            if (_tacticalWeaponAccentBar != null) _tacticalWeaponAccentBar.color = new Color(1f, 0.58f, 0.18f, 0.75f);
                            _tacticalWeaponIcon.sprite = _icSonic;
                            _tacticalWeaponTxt.text = vi ? "ATK • XOAY 360°" : "ATK • 360° SPIN";
                            if (_tacticalWeaponSubTxt != null) _tacticalWeaponSubTxt.text = vi ? "BẤM HÚC ĐỊCH & GẠT ĐẠN" : "TAP TO SLAM & PARRY";
                        }
                    }
                }
            }

            // Strictly Mutually-Exclusive Center Event Banner (Priority: 1. BossBar > 2. ModeTimer > 3. FinalSprint — ZERO overlap!)
            var mode = _gm.CurrentLevelData.Mode;
            bool showBossBar = _gm.State == BikeRunState.Racing && _gm.CurrentLevelData.IsBossStage && _gm.ActiveBossRival != null;
            bool showStorm = _gm.State == BikeRunState.Racing && _gm.IsOverdriveStorm;
            bool showModeTimer = !showBossBar && _gm.State == BikeRunState.Racing && (mode == RaceStageMode.Elimination || mode == RaceStageMode.TurboBlitz || showStorm);
            bool showFinalSprint = !showBossBar && !showModeTimer && _gm.IsFinalSprint;

            if (_bossBarGo != null)
            {
                if (_bossBarGo.activeSelf != showBossBar) _bossBarGo.SetActive(showBossBar);
                if (showBossBar)
                {
                    var boss = _gm.ActiveBossRival;
                    float frac = Mathf.Clamp01((float)boss.BossHp / Mathf.Max(1, boss.BossMaxHp));
                    _bossHpFillRect.sizeDelta = new Vector2(532f * frac, -8f);
                    _bossBarTitle.text = boss.BossHp > 0
                        ? (vi ? $"TRÙM {boss.rivalName} • GIÁP {boss.BossHp}/{boss.BossMaxHp}" : $"BOSS {boss.rivalName} • ARMOR {boss.BossHp}/{boss.BossMaxHp}")
                        : (vi ? $"TRÙM {boss.rivalName} • ĐÃ VỠ GIÁP!" : $"BOSS {boss.rivalName} • ARMOR SHATTERED!");
                }
            }

            if (_modeTimerGo != null)
            {
                if (_modeTimerGo.activeSelf != showModeTimer) _modeTimerGo.SetActive(showModeTimer);
                if (showModeTimer)
                {
                    if (mode == RaceStageMode.Elimination)
                    {
                        int alive = _gm.TotalRacers;
                        bool inDanger = rank >= alive && alive > 1;
                        if (alive == 2)
                        {
                            _modeTimerText.text = inDanger
                                ? (vi ? $"CHUNG KẾT 1v1! BỊ LOẠI SAU {_gm.EliminationTimer:F1}s!" : $"FINAL 1v1! OUT IN {_gm.EliminationTimer:F1}s!")
                                : (vi ? $"CHUNG KẾT 1v1 • THẮNG SAU {_gm.EliminationTimer:F1}s!" : $"FINAL 1v1 • WIN IN {_gm.EliminationTimer:F1}s!");
                            _modeTimerBg.sprite = inDanger ? _ribbonRed : _ribbonGreen;
                        }
                        else
                        {
                            _modeTimerText.text = inDanger
                                ? (vi ? $"NGUY HIỂM CHÓT BẢNG! LOẠI SAU {_gm.EliminationTimer:F1}s" : $"LAST PLACE DANGER! OUT IN {_gm.EliminationTimer:F1}s")
                                : (vi ? $"LOẠI CUỐI BẢNG: {_gm.EliminationTimer:F1}s • CÒN {alive} XE" : $"KNOCKOUT: {_gm.EliminationTimer:F1}s • {alive} LEFT");
                            _modeTimerBg.sprite = inDanger ? _ribbonRed : _ribbonGold;
                        }
                    }
                    else if (mode == RaceStageMode.TurboBlitz)
                    {
                        bool lowTime = _gm.BlitzTimeLeft <= 6.0f;
                        _modeTimerText.text = vi ? $"THỜI GIAN CÒN: {_gm.BlitzTimeLeft:F1}s" : $"BLITZ TIME: {_gm.BlitzTimeLeft:F1}s";
                        _modeTimerBg.sprite = lowTime ? _ribbonRed : _ribbonBlue;
                    }
                    else
                    {
                        _modeTimerText.text = vi ? $"BÃO SẠC NITRO: {_gm.OverdriveStormTimer:F1}s" : $"OVERDRIVE STORM: {_gm.OverdriveStormTimer:F1}s";
                        _modeTimerBg.sprite = _ribbonBlue;
                    }
                }
            }

            if (_finalSprintBannerGo.activeSelf != showFinalSprint)
                _finalSprintBannerGo.SetActive(showFinalSprint);

            // Fever Combo Ribbon (Left Status Slot)
            if (_feverBadgeGo != null)
            {
                bool showCombo = bike.IsFeverActive || bike.comboCount >= 2;
                if (_feverBadgeGo.activeSelf != showCombo) _feverBadgeGo.SetActive(showCombo);
                if (showCombo)
                {
                    int feverNeed = BikeRunProgression.GetFeverComboThreshold();
                    if (bike.IsOverclockActive)
                    {
                        _feverBadgeText.text = vi ? $"HÓA VÀNG 24K! {bike.overclockTimer:F1}s" : $"24K OVERCLOCK! {bike.overclockTimer:F1}s";
                        _feverBadgeBg.sprite = _ribbonGold;
                    }
                    else if (bike.IsFeverActive)
                    {
                        _feverBadgeText.text = vi ? $"CUỒNG NHIỆT! {bike.feverTimer:F1}s" : $"HYPER FEVER! {bike.feverTimer:F1}s";
                        _feverBadgeBg.sprite = _ribbonRed;
                    }
                    else
                    {
                        _feverBadgeText.text = $"COMBO x{bike.comboCount}/{feverNeed}";
                        _feverBadgeBg.sprite = _ribbonGold;
                    }
                }
            }

            // Active Powerup / Cryo Slow Status Ribbon (Right Status Slot)
            if (_powerupBadgeGo != null)
            {
                bool showPu = bike.IsCryoSlowed || bike.shieldTimer > 0f || bike.magnetTimer > 0f;
                if (_powerupBadgeGo.activeSelf != showPu) _powerupBadgeGo.SetActive(showPu);
                if (showPu)
                {
                    if (bike.IsCryoSlowed)
                    {
                        _powerupBadgeIcon.sprite = _icCryoBomb;
                        _powerupBadgeText.text = vi ? $"BỊ BĂNG! {bike.cryoSlowTimer:F1}s" : $"FROZEN! {bike.cryoSlowTimer:F1}s";
                        _powerupBadgeBg.sprite = _ribbonRed;
                    }
                    else if (bike.shieldTimer > 0f)
                    {
                        _powerupBadgeIcon.sprite = _icShield;
                        _powerupBadgeText.text = vi ? $"KHIÊN {bike.shieldTimer:F1}s" : $"SHIELD {bike.shieldTimer:F1}s";
                        _powerupBadgeBg.sprite = _ribbonGreen;
                    }
                    else
                    {
                        _powerupBadgeIcon.sprite = _icMagnet;
                        _powerupBadgeText.text = vi ? $"NAM CHÂM {bike.magnetTimer:F1}s" : $"MAGNET {bike.magnetTimer:F1}s";
                        _powerupBadgeBg.sprite = _ribbonBlue;
                    }
                }
            }

            // Two-Way Incoming Projectile Warning & Rear-View Rival Attack Radar Ribbon!
            if (_rearRadarGo != null)
            {
                string attName = "";
                float mBehind = 0f;
                float sideSign = 0f;
                bool incomingThrow = _gm.TryGetIncomingProjectileWarning(out string throwWarn, out bool isCryo);
                bool underAttack = !incomingThrow && _gm.TryGetRearAttackingRival(out attName, out mBehind, out sideSign);
                bool showRadar = incomingThrow || underAttack;
                if (_rearRadarGo.activeSelf != showRadar) _rearRadarGo.SetActive(showRadar);
                if (incomingThrow)
                {
                    _rearRadarBg.sprite = isCryo ? _ribbonBlue : _ribbonRed;
                    _rearRadarText.text = throwWarn;
                }
                else if (underAttack)
                {
                    _rearRadarBg.sprite = _ribbonRed;
                    string sideArrow = sideSign < -0.1f ? "<< " : (sideSign > 0.1f ? "" : "! ");
                    string tailArrow = sideSign > 0.1f ? " >>" : " !";
                    _rearRadarText.text = vi
                        ? $"{sideArrow}{attName} ÁP SÁT PHÍA SAU ({Mathf.RoundToInt(mBehind)}m){tailArrow}"
                        : $"{sideArrow}{attName} CHARGING BEHIND ({Mathf.RoundToInt(mBehind)}m){tailArrow}";
                }
            }

            if (_thumbSteerRoot != null && _thumbKnobRect != null)
            {
                bool showThumb = BikeRunSettings.ShowSteerGuideEnabled && _gm.State == BikeRunState.Racing && bike.IsThumbDragging;
                if (_thumbSteerRoot.activeSelf != showThumb)
                    _thumbSteerRoot.SetActive(showThumb);
                if (showThumb)
                    _thumbKnobRect.anchoredPosition = new Vector2(bike.SteerInput * 156f, 0f);
            }
        }

        public void ShowResultPanel(RaceResultData data)
        {
            if (_settingsModalGo != null) _settingsModalGo.SetActive(false);
            _homePanel.SetActive(false);
            _hudPanel.SetActive(false);
            _resultPanel.SetActive(true);
            _resultAnimTime = 0f;
            RefreshResultPanel(data);
        }

        public void RefreshResultPanel(RaceResultData data)
        {
            bool vi = BikeRunLocalization.IsVietnamese;
            _resultEarnedStars = data.StarsEarned;
            string ordinal = BikeRunGameManager.FormatOrdinal(data.Rank);
            var lvInfo = BikeRunLevelConfig.GetLevel(data.LevelNumber);

            if (_resRankBadgeTxt != null)
                _resRankBadgeTxt.text = $"#{data.Rank} / {data.TotalRacers}";

            bool isElimStage = lvInfo.Mode == RaceStageMode.Elimination;

            if (data.ClearedStage)
            {
                _resCardImg.sprite = _panelCarbonGold;
                _resHeaderRibbon.sprite = data.Rank == 1 ? _ribbonGold : _ribbonBlue;
                _resHeaderIcon.sprite = (data.IsBossStage || isElimStage) ? _icCrown : _icTrophy;
                _resRankTitle.text = data.IsBossStage
                    ? (vi ? $"HẠ GỤC TRÙM {data.BossName}!" : $"BOSS {data.BossName} DEFEATED!")
                    : (isElimStage
                        ? (vi ? "SỐNG SÓT CUỐI CÙNG!" : "LAST RIDER STANDING!")
                        : (vi ? $"CHIẾN THẮNG • {ordinal}!" : $"VICTORY • {ordinal} PLACE!"));
                _resSubtitle.text = data.IsBossStage
                    ? (vi ? $"PHÁ ĐẢO CHƯƠNG {data.ChapterNumber}: {lvInfo.MapShortName} • MỞ BẢN ĐỒ MỚI!" : $"CH.{data.ChapterNumber}: {lvInfo.MapShortName} CONQUERED • NEW WORLD!")
                    : (vi ? $"MÀN {data.ChapterNumber}-{data.StageInChapter}: {lvInfo.MapShortName} • {data.ModeLabel}" : $"STAGE {data.ChapterNumber}-{data.StageInChapter}: {lvInfo.MapShortName} • {data.ModeLabel}");
                _resSubtitle.color = Color.white;
            }
            else
            {
                bool hasCustomFail = !string.IsNullOrEmpty(data.FailReason);
                _resCardImg.sprite = _panelCarbonRed;
                _resHeaderRibbon.sprite = _ribbonRed;
                _resHeaderIcon.sprite = _icFlag;
                _resRankTitle.text = hasCustomFail
                    ? (vi ? "BỊ LOẠI KHỎI CHẶNG ĐUA!" : "KNOCKED OUT!")
                    : (data.IsBossStage ? (vi ? $"{data.BossName} DẪN ĐẦU!" : $"{data.BossName} WINS!") : (vi ? $"CHƯA QUA MÀN ({ordinal})" : $"STAGE FAILED ({ordinal})"));
                _resSubtitle.text = hasCustomFail
                    ? data.FailReason
                    : (data.IsBossStage
                        ? (vi ? "CẦN CÁN ĐÍCH HẠNG 1 ĐỂ HẠ TRÙM CHƯƠNG!" : "FINISH 1ST TO DEFEAT THE CHAPTER BOSS!")
                        : (vi ? "VỀ TRONG TOP 3 ĐỂ MỞ KHÓA MÀN TIẾP THEO!" : "FINISH IN TOP 3 TO UNLOCK NEXT STAGE!"));
                _resSubtitle.color = ColGold;
            }

            if (_resStarCrestBackdropGo != null)
                _resStarCrestBackdropGo.SetActive(true);

            for (int i = 0; i < 3; i++)
            {
                bool earned = data.StarsEarned >= (i + 1);
                _resStarImgs[i].sprite = earned ? _icStarFull : _icStarEmpty;
                _resStarImgs[i].color = earned ? Color.white : new Color(0.70f, 0.76f, 0.86f, 0.62f);
                if (_resStarHaloImgs[i] != null)
                    _resStarHaloImgs[i].gameObject.SetActive(earned);
            }

            // Populate 3-Star Stage Mission Checklist directly from actual gameplay rules!
            string obj1, obj2, obj3;
            int comboTarget = BikeRunProgression.GetFeverComboThreshold();
            if (isElimStage)
            {
                obj1 = vi ? "1★: Trụ lại cuối cùng (1/8)" : "1★: Last Rider Standing";
                obj2 = vi ? $"2★: Hạ 2 đối thủ ({Mathf.Min(2, data.Takedowns)}/2)" : $"2★: 2 Wrecks ({Mathf.Min(2, data.Takedowns)}/2)";
                obj3 = vi ? $"3★: Hạ 4 đối thủ ({Mathf.Min(4, data.Takedowns)}/4)" : $"3★: 4 Wrecks ({Mathf.Min(4, data.Takedowns)}/4)";
            }
            else
            {
                obj1 = data.IsBossStage
                    ? (vi ? "1★: Về Nhất màn Trùm" : "1★: Beat Boss in 1st")
                    : (vi ? "1★: Qua màn (Top 3)" : "1★: Clear Stage (Top 3)");
                obj2 = vi ? "2★: Cán đích Hạng 1" : "2★: Finish 1st Place";
                switch (lvInfo.Mode)
                {
                    case RaceStageMode.TurboBlitz:
                        obj3 = vi ? $"3★: Qua 3 Vòng ({Mathf.Min(3, data.SkyRingsPassed)}/3)" : $"3★: 3 Rings ({Mathf.Min(3, data.SkyRingsPassed)}/3)";
                        break;
                    case RaceStageMode.BossDuel:
                        obj3 = vi ? $"3★: Phá giáp Trùm ({Mathf.Min(1, data.Takedowns)}/1)" : $"3★: Wreck Boss ({Mathf.Min(1, data.Takedowns)}/1)";
                        break;
                    default:
                        obj3 = vi ? $"3★: Combo x{comboTarget} ({Mathf.Min(comboTarget, data.MaxCombo)}/{comboTarget})" : $"3★: {comboTarget}x Combo ({Mathf.Min(comboTarget, data.MaxCombo)}/{comboTarget})";
                        break;
                }
            }
            string[] objLabels = { obj1, obj2, obj3 };
            for (int m = 0; m < 3; m++)
            {
                bool met = data.StarsEarned >= (m + 1);
                if (_resObjStarImgs[m] != null) _resObjStarImgs[m].sprite = met ? _icStarFull : _icStarEmpty;
                if (_resObjCardImgs[m] != null) _resObjCardImgs[m].sprite = met ? _panelCarbonGold : _panelCarbonSteel;
                if (_resObjTexts[m] != null)
                {
                    _resObjTexts[m].text = objLabels[m];
                    _resObjTexts[m].color = met ? Color.white : ColSteelText;
                }
            }

            // Sleek Angled Race Telemetry Strip (4 Icon+Value Pods!)
            _resTimeText.text = $"{data.ElapsedTime:F1}s";
            _resTakedownsText.text = vi ? $"{data.Takedowns} HẠ GỤC" : $"{data.Takedowns} WRECKS";
            if (_resComboText != null) _resComboText.text = $"COMBO x{data.MaxCombo}";
            if (_resPrStatText != null)
            {
                _resPrStatText.text = vi ? $"LC {data.PlayerPR}" : $"PR {data.PlayerPR}";
                _resPrStatText.color = data.PlayerPR >= data.RecommendedPR ? ColEmerald : ColFlame;
            }
            if (_resPrBikeIcon != null)
            {
                var bStyle = BikeRunProgression.CurrentBike.BodyStyle;
                bool isHeavy = bStyle == VehicleBodyStyle.StreetMotorbike || bStyle == VehicleBodyStyle.HyperCyberBike;
                _resPrBikeIcon.sprite = (isHeavy && _icMoto3D != null) ? _icMoto3D : _icBike;
            }

            // 3 Upright Collectible 3D Rarity Loot Shields!
            string x2Tag = data.DoubledWithAd ? " (X2!)" : "";
            _resCoinsText.text = vi ? $"+{data.TotalCoinsEarned:N0} XU{x2Tag}" : $"+{data.TotalCoinsEarned:N0} COINS{x2Tag}";
            if (_resBlueprintsText != null)
            {
                _resBlueprintsText.text = data.BlueprintsEarned > 0
                    ? (vi ? $"+{data.BlueprintsEarned} BẢN VẼ" : $"+{data.BlueprintsEarned} BLUEPRINTS")
                    : (vi ? $"KHO: {BikeRunProgression.Blueprints} BV" : $"OWNED: {BikeRunProgression.Blueprints} BP");
                _resBlueprintsText.color = data.BlueprintsEarned > 0 ? Color.white : ColCyanNeon;
            }
            if (_resBpSubText != null)
                _resBpSubText.text = vi ? "TIẾN HÓA & ĐỘ CHIP XE" : "EVOLVE & TECH CHIPS";

            if (_resTrophiesText != null)
                _resTrophiesText.text = vi ? $"+{data.TrophiesEarned} CÚP ĐẤU" : $"+{data.TrophiesEarned} CUPS";

            LeagueTierInfo lg = BikeRunScenarioDirector.GetCurrentLeague();
            int curTr = BikeRunScenarioDirector.Trophies;
            if (_resLeagueProgTxt != null)
                _resLeagueProgTxt.text = vi ? $"{lg.LeagueName} • {curTr}/{lg.NextTrophies} CÚP" : $"{lg.LeagueName} • {curTr}/{lg.NextTrophies} CUPS";

            bool chestReady = BikeRunScenarioDirector.IsVictoryChestReady;
            int chProg = BikeRunScenarioDirector.ChestProgress;
            int chMax = BikeRunScenarioDirector.ChestTargetWins;
            if (_resChestProgIcon != null)
                _resChestProgIcon.sprite = chestReady ? (_icChestReady != null ? _icChestReady : _icChest) : (_icChest != null ? _icChest : _icCrown);
            if (_resChestProgTxt != null)
            {
                _resChestProgTxt.text = chestReady
                    ? (vi ? $"RƯƠNG ĐỒ • ĐỦ {chMax}/{chMax}!" : $"CHEST • READY {chMax}/{chMax}!")
                    : (vi ? $"RƯƠNG PHỤ TÙNG • {chProg}/{chMax}" : $"GEAR CHEST • {chProg}/{chMax}");
                _resChestProgTxt.color = chestReady ? ColGold : Color.white;
            }
            for (int p = 0; p < _resChestPips.Length; p++)
            {
                if (_resChestPips[p] != null)
                    _resChestPips[p].color = p < chProg ? (chestReady ? ColGold : ColEmerald) : new Color(0.06f, 0.14f, 0.12f, 0.85f);
            }

            // Tactical Utility Left Button: Always active (either Claim Ready 5/5 Chest OR Jump to Tuning Garage!)
            _resUpgradeJumpBtn.gameObject.SetActive(true);
            _resUpgradeJumpBtn.interactable = true;
            if (chestReady)
            {
                _resUpgradeJumpBtn.GetComponent<Image>().sprite = _rectYellow;
                if (_resUpgradeJumpIcon != null) _resUpgradeJumpIcon.sprite = _icChestReady != null ? _icChestReady : _icChest;
                _resUpgradeJumpText.text = vi ? $"MỞ RƯƠNG {chMax}/{chMax} NGAY!" : $"CLAIM {chMax}/{chMax} CHEST!";
            }
            else
            {
                bool needTune = data.RecommendUpgrade;
                _resUpgradeJumpBtn.GetComponent<Image>().sprite = needTune ? _rectRed : _rectBlue;
                if (_resUpgradeJumpIcon != null) _resUpgradeJumpIcon.sprite = _icWrench;
                _resUpgradeJumpText.text = vi
                    ? $"XƯỞNG ĐỘ XE (LC {data.PlayerPR}/{data.RecommendedPR})"
                    : $"TUNING GARAGE (PR {data.PlayerPR}/{data.RecommendedPR})";
            }

            _resDoubleBtn.interactable = !data.DoubledWithAd;
            _resDoubleImg.sprite = data.DoubledWithAd ? _rectGrey : _rectYellow;
            _resDoubleText.text = data.DoubledWithAd
                ? (vi ? "ĐÃ NHẬN X2 XU!" : "2X COINS CLAIMED!")
                : (vi ? "NHÂN ĐÔI THƯỞNG (X2 XU)" : "DOUBLE REWARD (2X COINS)");

            if (data.ClearedStage && data.LevelNumber < BikeRunProgression.MaxLevel)
            {
                _resPrimaryImg.sprite = _rectGreen;
                _resPrimaryText.text = data.IsBossStage
                    ? (vi ? "CHƯƠNG TIẾP THEO >>" : "NEXT CHAPTER >>")
                    : (vi ? "MÀN TIẾP THEO >>" : "NEXT STAGE >>");
            }
            else
            {
                _resPrimaryImg.sprite = _rectBlue;
                _resPrimaryText.text = vi ? "ĐUA LẠI MÀN NÀY >>" : "RETRY STAGE >>";
            }
        }

        private void Update()
        {
            SyncResponsiveCanvasLayout();
            float dt = Time.unscaledDeltaTime;

            if (_resetConfirmTimer > 0f)
            {
                _resetConfirmTimer -= dt;
                if (_resetConfirmTimer <= 0f)
                {
                    _resetConfirmTimer = 0f;
                    RefreshResetConfirmButton();
                }
            }

            // Hardware Back (Android) / Escape (PC) shortcut for Settings & Mid-Race Pause!
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_settingsModalGo != null && _settingsModalGo.activeSelf)
                {
                    CloseSettingsModal();
                }
                else if (_handbookModalGo != null && _handbookModalGo.activeSelf)
                {
                    _handbookModalGo.SetActive(false);
                }
                else if (_gm != null && _gm.State == BikeRunState.Home && _activeTab != HomeHubTab.Race)
                {
                    SelectHomeTab(HomeHubTab.Race);
                }
                else if (_gm != null && (_gm.State == BikeRunState.Home || _gm.State == BikeRunState.Countdown || _gm.State == BikeRunState.Racing))
                {
                    OpenSettingsModal();
                }
            }

            // 1. Animated Diagonal Specular Sheen Sweep across primary CTA buttons!
            float sheenCycle = (Time.unscaledTime % 2.5f) / 1.15f; // sweeps in 1.15s, pauses 1.35s
            float sheenX = Mathf.Lerp(-540f, 540f, Mathf.Clamp01(sheenCycle));
            if (_raceSheenRect != null && _homePanel.activeSelf)
                _raceSheenRect.anchoredPosition = new Vector2(sheenX, 0f);
            if (_podiumNextSheenRect != null && _resultPanel.activeSelf)
                _podiumNextSheenRect.anchoredPosition = new Vector2(sheenX, 0f);

            // 2. Subtle crisp notification pulse on TUNING dock upgrade badge!
            if (_upgradeReadyDotRect != null && _upgradeReadyDot != null && _upgradeReadyDot.activeSelf)
            {
                float s = 1.0f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.055f;
                _upgradeReadyDotRect.anchoredPosition = new Vector2(4f, 4f);
                _upgradeReadyDotRect.localScale = Vector3.one * s;
            }

            UpdateTutorialOverlay(dt);

            // 3. Sequential Elastic Hero Star Slam-In + Rotating 12-Ray Golden Sunburst Halo Animation!
            if (_resultPanel != null && _resultPanel.activeSelf)
            {
                _resultAnimTime += dt;
                for (int i = 0; i < 3; i++)
                {
                    if (_resStarRects[i] == null) continue;
                    float delay = 0.08f + i * 0.16f;
                    float t = Mathf.Clamp01((_resultAnimTime - delay) / 0.30f);
                    bool earned = i < _resultEarnedStars;
                    float starScale;
                    if (earned)
                    {
                        if (t <= 0.001f)
                            starScale = 0.01f;
                        else if (t < 1f)
                            starScale = Mathf.Sin(t * Mathf.PI * 0.78f) / Mathf.Sin(Mathf.PI * 0.78f) * 1.12f - 0.12f * t;
                        else
                            starScale = 1.0f + Mathf.Sin((_resultAnimTime * 3.8f) + i * 1.1f) * 0.045f;
                    }
                    else
                    {
                        starScale = Mathf.SmoothStep(0.55f, 0.84f, t);
                    }
                    _resStarRects[i].localScale = Vector3.one * Mathf.Max(0.01f, starScale);

                    if (_resStarHaloRects[i] != null && _resStarHaloImgs[i] != null && earned)
                    {
                        float spinSpeed = (i == 1) ? 24f : -19f;
                        _resStarHaloRects[i].localRotation = Quaternion.Euler(0f, 0f, _resultAnimTime * spinSpeed + i * 30f);
                        float haloPulse = t < 1f ? t * 1.18f : (0.96f + Mathf.Sin(_resultAnimTime * 4.2f + i) * 0.08f);
                        _resStarHaloRects[i].localScale = Vector3.one * Mathf.Max(0.01f, haloPulse);
                        float alpha = Mathf.Clamp01(t * 1.4f) * (0.84f + Mathf.Sin(_resultAnimTime * 4.2f + i) * 0.14f);
                        _resStarHaloImgs[i].color = (i == 1)
                            ? new Color(1.00f, 0.90f, 0.32f, alpha)
                            : new Color(1.00f, 0.82f, 0.22f, alpha * 0.92f);
                    }
                }
            }

            if (_calloutTimer > 0f)
            {
                _calloutTimer -= Time.unscaledDeltaTime;
                if (_calloutRect != null)
                    _calloutRect.localScale = Vector3.Lerp(_calloutRect.localScale, Vector3.one, Time.unscaledDeltaTime * 14f);
                if (_calloutTimer < 0.35f)
                    _calloutGroup.alpha = Mathf.Clamp01(_calloutTimer / 0.35f);
            }

            // Live Interactive Curved 180-Deg Countdown Launch Tachometer & F1 Start Lights!
            if (_rocketStartGo != null && _gm != null)
            {
                bool showRocket = _gm.State == BikeRunState.Countdown && _gm.PlayerBike != null;
                if (_rocketStartGo.activeSelf != showRocket)
                    _rocketStartGo.SetActive(showRocket);

                if (showRocket)
                {
                    BikeRunBikeController.GetRocketStartZone(out float min01, out float max01);
                    float rev = Mathf.Clamp01(_gm.PlayerBike.CountdownRev01);
                    bool inSweet = rev >= min01 && rev <= max01;
                    bool overRev = rev > max01;

                    if (_rocketNeedleRect != null)
                        _rocketNeedleRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(90f, -90f, rev));

                    if (_rocketLiveArcImg != null)
                    {
                        _rocketLiveArcImg.fillAmount = rev * 0.5f;
                        _rocketLiveArcImg.color = inSweet
                            ? new Color(0.24f, 1.00f, 0.58f, 0.45f)
                            : (overRev ? new Color(1.00f, 0.28f, 0.22f, 0.52f) : new Color(0.22f, 0.90f, 1.00f, 0.38f));
                    }

                    if (_rocketRpmNumTxt != null)
                    {
                        int rpmVal = Mathf.RoundToInt(Mathf.Lerp(900f, 8000f, rev) / 50f) * 50;
                        _rocketRpmNumTxt.text = $"{rpmVal:N0} RPM";
                        _rocketRpmNumTxt.color = inSweet ? ColEmerald : (overRev ? ColFlame : Color.white);
                    }

                    // Progressive 3-Pod F1 Start Lights (3 -> 1 red, 2 -> 2 reds, 1 -> 3 reds, turns green when locked in Sweet-Spot near launch!)
                    float cdRem = _gm.CountdownRemaining;
                    int litCount = cdRem > 1.6f ? 1 : (cdRem > 0.8f ? 2 : 3);
                    bool greenReady = inSweet && cdRem <= 0.85f;
                    for (int l = 0; l < 3; l++)
                    {
                        if (_rocketF1LightImgs[l] == null) continue;
                        if (greenReady)
                            _rocketF1LightImgs[l].sprite = _spF1LightGreen != null ? _spF1LightGreen : _circleSprite;
                        else if (l < litCount)
                            _rocketF1LightImgs[l].sprite = _spF1LightRed != null ? _spF1LightRed : _circleSprite;
                        else
                            _rocketF1LightImgs[l].sprite = _spF1LightOff != null ? _spF1LightOff : _circleSprite;
                    }

                    if (inSweet)
                    {
                        if (_rocketNeedleImg != null) _rocketNeedleImg.color = ColEmerald;
                        if (_rocketPromptPillImg != null) _rocketPromptPillImg.sprite = _dockEmerald != null ? _dockEmerald : _pillCurrencyDark;
                        _rocketPromptTxt.text = BikeRunLocalization.Tr("CHUẨN VÙNG XANH! GIỮ GA ĐỂ VỌT +45% NITRO!", "PERFECT GREEN ZONE! HOLD FOR +45% NITRO!");
                        _rocketPromptTxt.color = ColEmerald;
                    }
                    else if (overRev)
                    {
                        if (_rocketNeedleImg != null) _rocketNeedleImg.color = ColFlame;
                        if (_rocketPromptPillImg != null) _rocketPromptPillImg.sprite = _stageCardBoss != null ? _stageCardBoss : _pillCurrencyDark;
                        _rocketPromptTxt.text = BikeRunLocalization.Tr("QUÁ TUA MÁY! NHẢ NHẸ NGÓN TAY!", "OVER-REV! RELEASE SLIGHTLY!");
                        _rocketPromptTxt.color = ColFlame;
                    }
                    else
                    {
                        if (_rocketNeedleImg != null) _rocketNeedleImg.color = Color.white;
                        if (_rocketPromptPillImg != null) _rocketPromptPillImg.sprite = _pillCurrencyDark;
                        _rocketPromptTxt.text = BikeRunSettings.AutoDriveEnabled
                            ? BikeRunLocalization.Tr("GIỮ NÚT ĐỀ-PA HOẶC MÀN HÌNH VÀO VÙNG XANH!", "HOLD REV PEDAL OR SCREEN FOR GREEN ZONE!")
                            : BikeRunLocalization.Tr("GIỮ MÀN HÌNH ĐƯA KIM VÀO VÙNG XANH!", "HOLD SCREEN TO REV INTO GREEN ZONE!");
                        _rocketPromptTxt.color = ColGold;
                    }
                }
            }

            if (_hintTimer > 0f && _gm != null && _gm.State == BikeRunState.Racing)
            {
                _hintTimer -= Time.deltaTime;
                if (_hintTimer < 1.0f)
                    _hintGroup.alpha = Mathf.Clamp01(_hintTimer);
            }

            if (_coinPulse > 0f && _hudCoinPill != null)
            {
                _coinPulse = Mathf.MoveTowards(_coinPulse, 0f, Time.deltaTime * 5.5f);
                float s = 1f + Mathf.Sin(_coinPulse * Mathf.PI) * 0.22f;
                _hudCoinPill.localScale = new Vector3(s, s, 1f);
            }
        }

        // =========================================================================
        // MOTORSPORT UI FACTORY HELPERS
        // =========================================================================
        private GameObject CreateFullRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            StretchRect(go.GetComponent<RectTransform>(), 0, 0, 0, 0);
            return go;
        }

        private GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static void StretchRect(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private Image CreateSlicedFrame(string name, Transform parent, Sprite frameSprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = CreateRect(name, parent, anchorMin, anchorMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = frameSprite != null ? frameSprite : _fallbackSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return img;
        }

        private Image CreateSimpleImage(string name, Transform parent, Sprite sp, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = CreateRect(name, parent, anchorMin, anchorMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = sp != null ? sp : _fallbackSprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            return img;
        }

        private Image CreateSpriteImage(string name, Transform parent, Sprite sp, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = CreateRect(name, parent, anchorMin, anchorMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = sp != null ? sp : _fallbackSprite;
            img.type = (sp != null && sp.border.sqrMagnitude > 0.1f) ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            return img;
        }

        private Image CreateIcon(string name, Transform parent, Sprite sp, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = CreateRect(name, parent, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = sp != null ? sp : _circleSprite;
            img.preserveAspect = true;
            img.color = Color.white; // Pure untinted full-color shaded motorsport icon!
            img.raycastTarget = false;
            return img;
        }

        private Image CreateCircle(string name, Transform parent, Color color, Vector2 anchor, Vector2 pos, float diameter)
        {
            var go = CreateRect(name, parent, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(diameter, diameter));
            var img = go.AddComponent<Image>();
            img.sprite = _circleSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        private Button CreateSpriteButton(string name, Transform parent, Sprite sp, string label, int fontSize, Color textCol,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Action onClick, bool idlePulse = false)
        {
            var img = CreateSpriteImage(name, parent, sp, anchorMin, anchorMax, pivot, pos, size);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var juice = img.gameObject.AddComponent<BikeRunButtonJuice>();
            juice.idlePulse = idlePulse;

            if (!string.IsNullOrEmpty(label))
            {
                var txt = CreateGameText("Label", img.transform, label, fontSize, textCol, TextAnchor.MiddleCenter);
                StretchRect(txt.rectTransform, 16, 16, 7, 0);
            }
            return btn;
        }

        private static void AddHoldEventTrigger(EventTrigger trigger, EventTriggerType eventType, Action callback)
        {
            if (trigger == null || callback == null) return;
            var entry = new EventTrigger.Entry { eventID = eventType };
            entry.callback.AddListener(_ => callback());
            trigger.triggers.Add(entry);
        }

        private Text CreateGameText(string name, Transform parent, string content, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            // Kanit-ExtraBold for punchy headings/numbers (>=25px), BeVietnamPro-Bold for razor-sharp Vietnamese labels/body (<25px)!
            t.font = size >= 25 ? _fontDisplay : _fontBody;
            t.text = BikeRunLocalization.BindStaticIfKnown(t, content);
            t.fontSize = size;
            // Both fonts are natively Bold/ExtraBold — FontStyle.Normal prevents Unity's blurry synthetic double-offset bold!
            t.fontStyle = FontStyle.Normal;
            t.lineSpacing = 1.12f;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(14, Mathf.RoundToInt(size * 0.72f));
            t.resizeTextMaxSize = size;
            t.raycastTarget = false;

            if (size >= 26)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = ColOutlineDark;
                float stroke = size >= 46 ? 2.2f : 1.4f;
                outline.effectDistance = new Vector2(stroke, -stroke);
            }

            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.84f);
            sh.effectDistance = size >= 44 ? new Vector2(0f, -4.0f) : new Vector2(1.2f, -1.8f);
            return t;
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[size * size];
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0f; float dy = 0f;
                    if (x < r) dx = r - x - 0.5f;
                    else if (x >= size - r) dx = x - (size - r) + 0.5f;
                    if (y < r) dy = r - y - 0.5f;
                    else if (y >= size - r) dy = y - (size - r) + 0.5f;

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            Vector4 border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite CreateGoldenStarburstSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    if (dist >= 1f)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float angle = Mathf.Atan2(ny, nx);
                    // 12 crisp primary + secondary sunburst beams + rich warm radial bloom halo
                    float rayMain = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle * 6f)), 6f);
                    float raySub  = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(angle * 6f)), 10f) * 0.55f;
                    float radialCore = Mathf.Pow(1f - dist, 2.15f);
                    float rayFalloff = Mathf.Pow(1f - dist, 1.35f) * Mathf.SmoothStep(0.10f, 0.34f, dist);
                    float ringRim = Mathf.Exp(-Mathf.Pow((dist - 0.52f) / 0.045f, 2f)) * 0.28f;

                    float intensity = Mathf.Clamp01(radialCore * 0.88f + (rayMain * 0.62f + raySub * 0.36f) * rayFalloff + ringRim);
                    byte r = 255;
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(175f, 252f, Mathf.Clamp01(radialCore * 1.4f)));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(40f, 195f, Mathf.Clamp01(radialCore * 1.6f)));
                    byte a = (byte)Mathf.RoundToInt(intensity * 255f);
                    pixels[y * size + x] = new Color32(r, g, b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateSoftOvalVignetteSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[w * h];
            float hw = w * 0.5f;
            float hh = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f - hh) / hh;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - hw) / hw;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = d >= 1f ? 0f : Mathf.Pow(1f - d * d, 1.65f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
