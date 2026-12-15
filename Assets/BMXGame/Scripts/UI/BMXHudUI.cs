using System;
using BMXGame.AI;
using BMXGame.Bike;
using BMXGame.CameraSystem;
using BMXGame.Core;
using BMXGame.Data;
using BMXGame.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BMXGame.UI
{
    /// <summary>
    /// Portrait 9:16 (1080x1920) Pro Racing HUD (Screen 3) & Win-Streak Finish Summary (Screen 4):
    /// - Live multi-racer progress bar with player green dot & AI rival dots
    /// - 4-Preset Camera Switcher with 4 indicator dots (Chase Far / Close / Helmet FP / Handlebar)
    /// - Live Mini-Objective Tracker (tricks + shield/magnet buffs)
    /// - Fever x3 Glowing Screen Border + Trick Feed Banner + Nitro Gauge
    /// - Dual Portrait Controls: Mode A (Two-Thumb: Brake/Backflip, Nitro/Trick, Gas/Frontflip + Steer) & Mode B (One-Handed Swipe Auto-Accel)
    /// - Screen 4 Finish Modal: 3-Star Rating, Win Streak x1..x5 Bar, Reward Breakdown, Pity Chest, 2x Ad CTA, Garage Red-Dot shortcut
    /// </summary>
    public class BMXHudUI : MonoBehaviour
    {
        public BMXRaceManager raceManager;
        public BMXBikeController playerBike;
        public BMXStuntSystem stuntSystem;
        public BMXInputReader inputReader;

        // Screen 3 HUD Refs
        private Image _feverGlowImg;
        private RectTransform _playerDot;
        private RectTransform[] _aiDots;
        private Text _topStatusText;
        private Text _topCoinsPillText;
        private Text _miniObjText;
        private Text _camModeText;
        private Image[] _camPresetDots;
        private GameObject _feverBannerObj;
        private Text _feverBannerText;
        private Text _countdownText;
        private Text _speedText;
        private RectTransform _nitroFillRt;
        private Text _nitroLabelText;

        // Clean 1-Touch Controls
        private Image _touchHintBg;
        private Text _touchHintText;
        private float _nitroCharge = 0.65f;
        private float _feverBannerTimer;
        private float _feverGlowAlpha;
        private CanvasScaler _canvasScaler;
        private int _lastScreenW;
        private int _lastScreenH;

        // Screen 4 Finish Summary Refs
        private GameObject _finishOverlay;
        private Text _finishHeaderText;
        private Text _finishStarsText;
        private Text _finishSubText;
        private Text _streakHeaderText;
        private Image[] _streakBoxes;
        private Text _rewardBaseText;
        private Text _rewardBonusText;
        private Text _rewardPartsText;
        private Text _rewardTotalSummaryText;
        private RectTransform _finishPityFill;
        private Text _finishPityText;
        private Button _finishOpenChestBtn;
        private Button _finishDoubleAdBtn;
        private Button _finishNextTrackBtn;
        private GameObject _finishGarageRedDot;

        private void Awake()
        {
            BMXPortraitEnforcer.ApplyPortraitOrientation();
            EnsureEventSystem();
            BuildPortraitHUD();
            BuildFinishScreen4();
        }

        private void Start()
        {
            if (stuntSystem != null)
            {
                stuntSystem.OnTrickPopup += HandleTrickOrPopup;
                stuntSystem.OnTotalScoreChanged += _ => RefreshMiniObjectives();
            }
            if (playerBike != null)
            {
                playerBike.OnWipeout += reason => ShowFeverBanner(reason, true);
                playerBike.OnStatusNotification += msg => ShowFeverBanner(msg, false);
            }
            if (raceManager != null)
            {
                raceManager.OnRaceFinished += HandleRaceFinished;
                raceManager.OnPickupMessage += msg => ShowFeverBanner(msg, false);
                if (raceManager.chaseCamera != null)
                {
                    raceManager.chaseCamera.OnCameraModeChanged += _ => RefreshCameraButton();
                    RefreshCameraButton();
                }
            }

            ApplyControlModeUI();
            RefreshMiniObjectives();
        }

        private void ApplyControlModeUI()
        {
            // Pure 1-Touch Hold-to-Accelerate & Auto-Centerline mode (no steering!)
            if (inputReader != null) inputReader.autoAccelerate = false;
        }

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                _lastScreenW = Screen.width;
                _lastScreenH = Screen.height;
                BMXPortraitEnforcer.UpdatePortraitCanvasScaler(_canvasScaler);
            }

            UpdateTouchHintVisual();
            UpdateProgressAndRacerDots();
            UpdateSpeedAndNitro();
            UpdateFeverVisuals();
        }

        private void UpdateTouchHintVisual()
        {
            if (_touchHintBg == null || _touchHintText == null || inputReader == null) return;
            bool holding = inputReader.IsHoldingAccelerate;
            bool inAir = playerBike != null && !playerBike.IsGrounded;
            if (holding)
            {
                _touchHintBg.color = inAir ? new Color(0.55f, 0.16f, 0.72f, 0.92f) : new Color(0.06f, 0.45f, 0.30f, 0.92f);
                _touchHintText.text = inAir ? "↻  ĐANG LỘN BACKFLIP! (THẢ ĐỂ TIẾP ĐẤT)" : "⚡  ĐANG TĂNG TỐC TỐI ĐA!";
            }
            else
            {
                _touchHintBg.color = BMXModernUITheme.CardGlass;
                _touchHintText.text = "CHẠM GIỮ MÀN HÌNH: TĂNG TỐC  •  TRÊN KHÔNG: BACKFLIP";
            }
        }

        private void UpdateProgressAndRacerDots()
        {
            if (raceManager == null) return;

            float pct = Mathf.Clamp01(raceManager.PlayerProgress);
            if (_playerDot != null)
            {
                _playerDot.anchorMin = new Vector2(pct, 0.5f);
                _playerDot.anchorMax = new Vector2(pct, 0.5f);
                _playerDot.anchoredPosition = Vector2.zero;
            }

            if (_aiDots != null && raceManager.aiRacers != null)
            {
                for (int i = 0; i < _aiDots.Length && i < raceManager.aiRacers.Length; i++)
                {
                    BMXAIRacer ai = raceManager.aiRacers[i];
                    if (ai == null || _aiDots[i] == null) continue;
                    float ap = Mathf.Clamp01(ai.ProgressAlongTrack);
                    _aiDots[i].anchorMin = new Vector2(ap, 0.5f);
                    _aiDots[i].anchorMax = new Vector2(ap, 0.5f);
                    _aiDots[i].anchoredPosition = Vector2.zero;
                }
            }

            int mins = Mathf.FloorToInt(raceManager.RaceElapsedTime / 60f);
            float secs = raceManager.RaceElapsedTime % 60f;
            if (_topStatusText != null)
                _topStatusText.text = $"HẠNG {raceManager.PlayerRank}/{raceManager.TotalRacers}  •  {Mathf.RoundToInt(pct * 100f)}%  •  {mins:00}:{secs:00.0}";
            if (_topCoinsPillText != null)
                _topCoinsPillText.text = $"+{raceManager.RacePickupCoins} Xu";

            if (raceManager.State == RaceState.Countdown)
            {
                _countdownText.gameObject.SetActive(true);
                int sec = Mathf.CeilToInt(raceManager.CountdownTimer);
                _countdownText.text = sec > 0 ? sec.ToString() : "GO!";
            }
            else if (raceManager.State == RaceState.Racing)
            {
                if (_countdownText.gameObject.activeSelf && raceManager.RaceElapsedTime > 0.65f)
                    _countdownText.gameObject.SetActive(false);
                else if (_countdownText.gameObject.activeSelf)
                    _countdownText.text = "GO!";
            }

            RefreshMiniObjectives();
        }

        private void UpdateSpeedAndNitro()
        {
            if (playerBike == null) return;

            if (_speedText != null)
            {
                _speedText.text = $"{playerBike.SpeedKmh:0.0} km/h";
                _speedText.color = playerBike.IsBoosting ? BMXModernUITheme.AccentAmber : BMXModernUITheme.AccentCyan;
            }

            if (playerBike.IsBoosting)
            {
                _nitroCharge = Mathf.MoveTowards(_nitroCharge, 0.15f, Time.deltaTime * 0.25f);
            }
            else if (playerBike.ForwardSpeed > 6f)
            {
                _nitroCharge = Mathf.MoveTowards(_nitroCharge, 1f, Time.deltaTime * 0.08f);
            }

            if (_nitroFillRt != null) _nitroFillRt.anchorMax = new Vector2(Mathf.Clamp01(_nitroCharge), 1f);
            if (_nitroLabelText != null)
            {
                int nPct = Mathf.RoundToInt(_nitroCharge * 100f);
                _nitroLabelText.text = playerBike.IsBoosting ? $"NITRO {nPct}%  •  FEVER ACTIVE ⚡" : $"NITRO {nPct}%";
            }
        }

        private void UpdateFeverVisuals()
        {
            bool feverOn = (playerBike != null && playerBike.IsBoosting) || _feverBannerTimer > 0.3f;
            _feverGlowAlpha = Mathf.MoveTowards(_feverGlowAlpha, feverOn ? 1f : 0f, Time.deltaTime * 3.5f);
            if (_feverGlowImg != null) _feverGlowImg.color = new Color(1f, 0.55f, 0.12f, _feverGlowAlpha * 0.85f);

            if (_feverBannerTimer > 0f)
            {
                _feverBannerTimer -= Time.deltaTime;
                if (_feverBannerTimer <= 0f && _feverBannerObj != null) _feverBannerObj.SetActive(false);
            }
        }

        private void HandleTrickOrPopup(string msg, int pts)
        {
            if (pts > 0) _nitroCharge = Mathf.Clamp01(_nitroCharge + 0.25f);
            string display = pts > 0 && !msg.Contains("+") ? $"FEVER!  {msg}  +{pts} Đ" : msg;
            bool isCrash = msg.Contains("WIPEOUT") || msg.Contains("CRASH") || msg.Contains("FELL");
            ShowFeverBanner(display, isCrash);
        }

        private void ShowFeverBanner(string message, bool isError)
        {
            if (_feverBannerObj == null || _feverBannerText == null) return;
            _feverBannerObj.SetActive(true);
            _feverBannerText.text = message;
            _feverBannerText.color = isError ? BMXModernUITheme.AccentRed : BMXModernUITheme.AccentAmber;
            _feverBannerTimer = 1.85f;
        }

        private void RefreshMiniObjectives()
        {
            if (_miniObjText == null) return;
            int tricks = stuntSystem != null ? stuntSystem.TotalTricksLanded : 0;
            string tLine = tricks >= 2 ? $"✓  Backflip/Trick {tricks}/2" : $"○  Backflip/Trick {tricks}/2";
            string buff = "";
            if (playerBike != null && playerBike.HasShield) buff += "\n✓  [KHIÊN BẢO VỆ]";
            if (playerBike != null && playerBike.HasMagnet) buff += $"\n✓  [NAM CHÂM {playerBike.MagnetRemaining:0}s]";
            _miniObjText.text = $"{tLine}\n★  Stunt: {(stuntSystem != null ? stuntSystem.TotalStuntScore : 0)}{buff}";
        }

        private void RefreshCameraButton()
        {
            if (raceManager == null || raceManager.chaseCamera == null) return;
            int modeIdx = (int)raceManager.chaseCamera.CurrentMode;
            if (_camModeText != null) _camModeText.text = $"[CAM] ĐỔI GÓC\n{raceManager.chaseCamera.GetCurrentModeShortName()}";
            if (_camPresetDots != null)
            {
                for (int i = 0; i < _camPresetDots.Length; i++)
                    _camPresetDots[i].color = i == modeIdx ? BMXModernUITheme.AccentCyan : new Color(0.35f, 0.42f, 0.56f, 0.8f);
            }
        }

        private void OnNitroOrTrickPressed()
        {
            if (playerBike == null) return;
            if (!playerBike.IsGrounded)
            {
                inputReader?.SetBackflipHeld(true);
            }
            else if (_nitroCharge >= 0.35f)
            {
                _nitroCharge = Mathf.Max(0f, _nitroCharge - 0.35f);
                playerBike.ActivateSpeedBoost(9.5f, 1.8f, 0.2f);
                ShowFeverBanner("NITRO OVERDRIVE! ⚡", false);
            }
            else
            {
                inputReader?.QueueJump();
            }
        }

        private void HandleRaceFinished(int finalRank, int totalCoinsEarned, float timeSec)
        {
            if (_finishOverlay == null) return;
            _finishOverlay.SetActive(true);

            int stars = finalRank == 1 ? 3 : (finalRank == 2 ? 2 : 1);
            int lvNum = BMXLevelProgression.SelectedLevelNumber;
            int trophyGain = finalRank == 1 ? 45 : (finalRank == 2 ? 25 : 10);

            _finishHeaderText.text = finalRank == 1 ? $"CHIẾN THẮNG CHẶNG {lvNum:00}!" : $"HOÀN THÀNH CHẶNG {lvNum:00}";
            _finishStarsText.text = $"{new string('★', stars)}{new string('☆', 3 - stars)}";
            _finishSubText.text = $"Hạng #{finalRank}  •  {timeSec:0.0}s  •  +{trophyGain} Điểm Cúp";

            int streak = BMXMetaProgress.WinStreak;
            int bonusPct = Mathf.RoundToInt((BMXMetaProgress.GetWinStreakCoinBonusMultiplier() - 1f) * 100f);
            _streakHeaderText.text = $"CHUỖI THẮNG (WIN STREAK): x{streak} (+{bonusPct}% XU)";
            for (int i = 0; i < _streakBoxes.Length; i++)
            {
                _streakBoxes[i].color = (i < streak) ? BMXModernUITheme.AccentOrange : BMXModernUITheme.CardDark;
            }

            _rewardBaseText.text = $"+{raceManager.LastBaseCoins} Xu\nQua màn";
            _rewardBonusText.text = $"+{raceManager.LastBonusCoins} Xu\nTrick & Streak";
            _rewardPartsText.text = $"+{raceManager.LastEarnedParts} Mảnh\nLinh kiện" + (raceManager.LastEarnedRare > 0 ? $" (+{raceManager.LastEarnedRare}★)" : "");
            _rewardTotalSummaryText.text = $"Tổng màn: +{totalCoinsEarned} Xu  →  Xem Ads x2 nhận +{totalCoinsEarned * 2} Xu!";

            int pity = BMXEconomySystem.RarePityCount;
            int maxPity = BMXEconomySystem.Config.pityThreshold;
            _finishPityFill.anchorMax = new Vector2(Mathf.Clamp01((float)pity / maxPity), 1f);
            _finishPityText.text = pity >= maxPity - 1
                ? $"Bảo hiểm Pity: {pity}/{maxPity} — ★ Lần mở kế tiếp CHẮC CHẮN ra Mảnh Hiếm!"
                : $"Bảo hiểm Mảnh Đột Phá Hiếm (Pity Counter): {pity}/{maxPity}";

            _finishOpenChestBtn.interactable = true;
            _finishOpenChestBtn.GetComponentInChildren<Text>().text = "MỞ NGAY";
            _finishDoubleAdBtn.interactable = true;
            _finishDoubleAdBtn.GetComponentInChildren<Text>().text = $"[ADS]  NHÂN x2 XU  (+{totalCoinsEarned} Xu)";
            _finishNextTrackBtn.gameObject.SetActive(raceManager.HasNextTrack());
            if (_finishGarageRedDot != null) _finishGarageRedDot.SetActive(BMXEconomySystem.CanUpgradeCurrentBike(out _));
        }

        // =========================================================================
        // BUILD PORTRAIT PRO RACING HUD (SCREEN 3)
        // =========================================================================
        private void BuildPortraitHUD()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            _canvasScaler = GetComponent<CanvasScaler>();
            if (_canvasScaler == null) _canvasScaler = gameObject.AddComponent<CanvasScaler>();
            BMXPortraitEnforcer.UpdatePortraitCanvasScaler(_canvasScaler);
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            RectTransform root = transform as RectTransform;

            // 0. Fever Orange Screen Edge Glow
            GameObject glowObj = new GameObject("FeverScreenGlow");
            glowObj.transform.SetParent(root, false);
            RectTransform grt = glowObj.AddComponent<RectTransform>();
            grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
            _feverGlowImg = glowObj.AddComponent<Image>();
            _feverGlowImg.sprite = BMXModernUITheme.FeverGlowFrame;
            _feverGlowImg.color = new Color(1f, 0.55f, 0.12f, 0f);
            _feverGlowImg.raycastTarget = false;

            // 1. Top Race Bar (Safe Area top = 70px): Pause || + Multi-Racer Progress Track + Coins Pill
            BMXModernUITheme.CreateModernButton("PauseMenuBtn", root, new Vector2(-435f, -104f), new Vector2(106f, 76f),
                BMXModernUITheme.CardGlass, BMXModernUITheme.BorderSubtle, "||", 30, () => raceManager?.ReturnToMainMenu(), anchor: new Vector2(0.5f, 1f));

            RectTransform trackBar = BMXModernUITheme.CreateCard("RacerProgressTrack", root, new Vector2(-40f, -92f), new Vector2(610f, 34f),
                BMXModernUITheme.CardDark, BMXModernUITheme.BorderSubtle, anchor: new Vector2(0.5f, 1f), pill: true);

            _aiDots = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject d = new GameObject($"AIDot_{i}");
                d.transform.SetParent(trackBar, false);
                RectTransform drt = d.AddComponent<RectTransform>();
                drt.sizeDelta = new Vector2(26f, 26f);
                Image di = d.AddComponent<Image>();
                di.sprite = BMXModernUITheme.CircleFilled;
                di.color = i == 0 ? BMXModernUITheme.AccentRed : new Color(0.65f, 0.72f, 0.82f);
                di.raycastTarget = false;
                _aiDots[i] = drt;
            }
            GameObject pd = new GameObject("PlayerDot");
            pd.transform.SetParent(trackBar, false);
            _playerDot = pd.AddComponent<RectTransform>();
            _playerDot.sizeDelta = new Vector2(36f, 36f);
            Image pi = pd.AddComponent<Image>();
            pi.sprite = BMXModernUITheme.CircleFilled;
            pi.color = BMXModernUITheme.AccentEmerald;
            pi.raycastTarget = false;

            _topStatusText = BMXModernUITheme.CreateText("TopStatus", root, "HẠNG 1/4  •  0%  •  00:00.0", 22, TextAnchor.MiddleCenter,
                BMXModernUITheme.TextPrimary, new Vector2(-40f, -138f), new Vector2(600f, 34f), anchor: new Vector2(0.5f, 1f));

            RectTransform cPill = BMXModernUITheme.CreateCard("RaceCoinsPill", root, new Vector2(385f, -104f), new Vector2(215f, 76f),
                BMXModernUITheme.CardGlass, BMXModernUITheme.AccentAmber, anchor: new Vector2(0.5f, 1f), pill: true);
            _topCoinsPillText = BMXModernUITheme.CreateText("T", cPill, "+0 Xu", 26, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, Vector2.zero, new Vector2(195f, 54f));

            // 2. Left Top: Mini-Objective Tracker Card
            RectTransform objCard = BMXModernUITheme.CreateCard("MiniObjectiveCard", root, new Vector2(-280f, -262f), new Vector2(430f, 152f),
                BMXModernUITheme.CardGlass, BMXModernUITheme.BorderSubtle, anchor: new Vector2(0.5f, 1f));
            _miniObjText = BMXModernUITheme.CreateText("OT", objCard, "○  Backflip 0/2\n★  Stunt: 0", 23, TextAnchor.MiddleLeft, BMXModernUITheme.TextPrimary, new Vector2(0f, 0f), new Vector2(380f, 126f));

            // 3. Right Top: 4-Preset Camera Switcher Card + Reset Button
            Button camBtn = BMXModernUITheme.CreateModernButton("CamSwitchBtn", root, new Vector2(305f, -242f), new Vector2(360f, 114f),
                new Color(0.10f, 0.24f, 0.48f, 0.90f), BMXModernUITheme.AccentCyan, "[CAM] ĐỔI GÓC\nCHASE FAR", 22, () =>
                {
                    raceManager?.chaseCamera?.CycleCamera();
                    RefreshCameraButton();
                }, anchor: new Vector2(0.5f, 1f));
            _camModeText = camBtn.GetComponentInChildren<Text>();
            _camModeText.rectTransform.anchoredPosition = new Vector2(0f, 14f);

            _camPresetDots = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject dot = new GameObject($"CamDot_{i}");
                dot.transform.SetParent(camBtn.transform, false);
                RectTransform drt = dot.AddComponent<RectTransform>();
                drt.anchoredPosition = new Vector2(-45f + i * 30f, -38f);
                drt.sizeDelta = new Vector2(16f, 16f);
                Image di = dot.AddComponent<Image>();
                di.sprite = BMXModernUITheme.CircleFilled;
                di.raycastTarget = false;
                _camPresetDots[i] = di;
            }

            BMXModernUITheme.CreateModernButton("ResetBtn", root, new Vector2(395f, -338f), new Vector2(180f, 54f),
                new Color(0.32f, 0.12f, 0.14f, 0.88f), BMXModernUITheme.AccentRed, "↺ RESET", 20, () => inputReader?.QueueRespawn(), pill: true, anchor: new Vector2(0.5f, 1f));

            // 4. Center Fever / Trick Banner & Countdown
            RectTransform fCard = BMXModernUITheme.CreateCard("FeverBanner", root, new Vector2(0f, -440f), new Vector2(880f, 94f),
                new Color(0.45f, 0.18f, 0.05f, 0.94f), BMXModernUITheme.AccentOrange, anchor: new Vector2(0.5f, 1f));
            _feverBannerObj = fCard.gameObject;
            _feverBannerText = BMXModernUITheme.CreateText("FT", fCard, "FEVER x3! BACKFLIP +250", 34, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, Vector2.zero, new Vector2(830f, 76f));
            _feverBannerObj.SetActive(false);

            _countdownText = BMXModernUITheme.CreateText("Countdown", root, "3", 150, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 120f), new Vector2(460f, 200f));

            // 5. Lower Center Speedometer Pill + Orange Nitro Gauge (Clean & unobstructed 3D view!)
            RectTransform spdPill = BMXModernUITheme.CreateCard("SpeedPill", root, new Vector2(0f, 395f), new Vector2(360f, 78f),
                BMXModernUITheme.CardGlass, BMXModernUITheme.AccentCyan, anchor: new Vector2(0.5f, 0f), pill: true);
            _speedText = BMXModernUITheme.CreateText("ST", spdPill, "0.0 km/h", 38, TextAnchor.MiddleCenter, BMXModernUITheme.AccentCyan, Vector2.zero, new Vector2(330f, 64f));

            Image nFill = BMXModernUITheme.CreateProgressBar("NitroGauge", root, new Vector2(0f, 318f), new Vector2(880f, 40f),
                BMXModernUITheme.CardDark, BMXModernUITheme.AccentOrange, 0.65f, out _);
            nFill.transform.parent.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0f);
            nFill.transform.parent.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0f);
            nFill.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 318f);
            _nitroFillRt = nFill.rectTransform;
            _nitroLabelText = BMXModernUITheme.CreateText("NL", nFill.transform.parent.GetComponent<RectTransform>(), "NITRO 65%", 21, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(820f, 34f));

            // 6. Clean 1-Touch Portrait Bar (NO steering buttons! Hold anywhere on screen to Accelerate / Backflip!)
            RectTransform hintCard = BMXModernUITheme.CreateCard("TouchHoldHint", root, new Vector2(-145f, 165f), new Vector2(670f, 118f),
                BMXModernUITheme.CardGlass, BMXModernUITheme.AccentEmerald, anchor: new Vector2(0.5f, 0f), pill: true);
            _touchHintBg = hintCard.GetComponent<Image>();
            _touchHintText = BMXModernUITheme.CreateText("HT", hintCard, "CHẠM GIỮ MÀN HÌNH: TĂNG TỐC  •  TRÊN KHÔNG: BACKFLIP", 22, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, new Vector2(620f, 94f));

            CreateHoldPad("NitroBoostBtn", root, new Vector2(355f, 165f), new Vector2(276f, 118f),
                BMXModernUITheme.AccentOrange, BMXModernUITheme.AccentAmber, "⚡ NITRO", 30,
                OnNitroOrTrickPressed, () => inputReader?.SetBackflipHeld(false), pill: true);
        }

        // =========================================================================
        // BUILD SCREEN 4: FINISH SUMMARY + WIN STREAK + PITY CHEST
        // =========================================================================
        private void BuildFinishScreen4()
        {
            RectTransform root = transform as RectTransform;
            _finishOverlay = new GameObject("Screen4_FinishSummary");
            _finishOverlay.transform.SetParent(root, false);
            RectTransform rt = _finishOverlay.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            Image dim = _finishOverlay.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.05f, 0.10f, 0.94f);

            // 1. Victory Header Card with 3 Big Golden Stars
            RectTransform vCard = BMXModernUITheme.CreateCard("VictoryBanner", rt, new Vector2(0f, 670f), new Vector2(980f, 285f),
                new Color(0.11f, 0.24f, 0.56f, 0.96f), BMXModernUITheme.AccentCyan);
            _finishHeaderText = BMXModernUITheme.CreateText("VH", vCard, "CHIẾN THẮNG CHẶNG 01!", 42, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 88f), new Vector2(920f, 58f));
            _finishStarsText = BMXModernUITheme.CreateText("VS", vCard, "★★★", 74, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, new Vector2(0f, 2f), new Vector2(500f, 92f));
            _finishSubText = BMXModernUITheme.CreateText("VSub", vCard, "Hạng #1 • 41.2s • +45 Cúp", 26, TextAnchor.MiddleCenter, BMXModernUITheme.TextPrimary, new Vector2(0f, -86f), new Vector2(880f, 44f));

            // 2. Win Streak x1 -> x5 Card
            RectTransform stCard = BMXModernUITheme.CreateCard("WinStreakCard", rt, new Vector2(0f, 415f), new Vector2(980f, 178f),
                new Color(0.24f, 0.12f, 0.06f, 0.96f), BMXModernUITheme.AccentOrange);
            _streakHeaderText = BMXModernUITheme.CreateText("SH", stCard, "CHUỖI THẮNG (WIN STREAK): x3 (+20% XU)", 25, TextAnchor.MiddleLeft, BMXModernUITheme.AccentAmber, new Vector2(0f, 48f), new Vector2(910f, 38f));
            _streakBoxes = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                RectTransform bx = BMXModernUITheme.CreateCard($"Streak_{i + 1}", stCard, new Vector2(-364f + i * 182f, -24f), new Vector2(162f, 68f),
                    BMXModernUITheme.CardDark, BMXModernUITheme.AccentOrange, pill: true);
                _streakBoxes[i] = bx.GetComponent<Image>();
                BMXModernUITheme.CreateText("T", bx, $"x{i + 1}", 26, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(140f, 54f));
            }

            // 3. Reward Breakdown Card (3 sub-boxes)
            RectTransform rwCard = BMXModernUITheme.CreateCard("RewardBreakdown", rt, new Vector2(0f, 155f), new Vector2(980f, 285f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle);
            BMXModernUITheme.CreateText("RH", rwCard, "PHẦN THƯỞNG CHI TIẾT", 24, TextAnchor.MiddleCenter, BMXModernUITheme.TextSecondary, new Vector2(0f, 104f), new Vector2(900f, 36f));

            RectTransform b1 = BMXModernUITheme.CreateCard("RB1", rwCard, new Vector2(-305f, 8f), new Vector2(288f, 132f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentAmber);
            _rewardBaseText = BMXModernUITheme.CreateText("T", b1, "+120 Xu\nQua màn", 25, TextAnchor.MiddleCenter, BMXModernUITheme.AccentAmber, Vector2.zero, new Vector2(260f, 110f));

            RectTransform b2 = BMXModernUITheme.CreateCard("RB2", rwCard, new Vector2(0f, 8f), new Vector2(288f, 132f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentCyan);
            _rewardBonusText = BMXModernUITheme.CreateText("T", b2, "+80 Xu\nTrick & Streak", 25, TextAnchor.MiddleCenter, BMXModernUITheme.AccentCyan, Vector2.zero, new Vector2(260f, 110f));

            RectTransform b3 = BMXModernUITheme.CreateCard("RB3", rwCard, new Vector2(305f, 8f), new Vector2(288f, 132f), BMXModernUITheme.CardDark, BMXModernUITheme.AccentEmerald);
            _rewardPartsText = BMXModernUITheme.CreateText("T", b3, "+4 Mảnh\nLinh kiện", 25, TextAnchor.MiddleCenter, BMXModernUITheme.AccentEmerald, Vector2.zero, new Vector2(260f, 110f));

            _rewardTotalSummaryText = BMXModernUITheme.CreateText("RTS", rwCard, "", 23, TextAnchor.MiddleCenter, BMXModernUITheme.TextPrimary, new Vector2(0f, -98f), new Vector2(910f, 40f));

            // 4. Reward Chest & Pity Bar Card
            RectTransform chCard = BMXModernUITheme.CreateCard("FinishChestCard", rt, new Vector2(0f, -155f), new Vector2(980f, 270f),
                new Color(0.14f, 0.08f, 0.24f, 0.96f), BMXModernUITheme.AccentPurple);
            BMXModernUITheme.CreateText("CH", chCard, "NHẬN RƯƠNG THƯỞNG (3 SAO)", 27, TextAnchor.MiddleLeft, Color.white, new Vector2(-150f, 82f), new Vector2(620f, 44f));
            _finishOpenChestBtn = BMXModernUITheme.CreateModernButton("OpenFinishChest", chCard, new Vector2(340f, 82f), new Vector2(236f, 68f),
                BMXModernUITheme.AccentPurple, Color.white, "MỞ NGAY", 24, () =>
                {
                    if (raceManager == null || raceManager.FinishChestClaimed) return;
                    ChestRewardResult res = raceManager.ClaimFinishFreeChest();
                    _finishOpenChestBtn.interactable = false;
                    _finishOpenChestBtn.GetComponentInChildren<Text>().text = "ĐÃ MỞ ✓";
                    _finishPityText.text = res.label;
                    int p = BMXEconomySystem.RarePityCount;
                    _finishPityFill.anchorMax = new Vector2(Mathf.Clamp01((float)p / BMXEconomySystem.Config.pityThreshold), 1f);
                }, pill: true);

            Image pf = BMXModernUITheme.CreateProgressBar("FinishPityBar", chCard, new Vector2(0f, -6f), new Vector2(900f, 32f),
                BMXModernUITheme.CardDark, BMXModernUITheme.AccentPink, 0.5f, out _);
            _finishPityFill = pf.rectTransform;
            _finishPityText = BMXModernUITheme.CreateText("FPT", chCard, "", 22, TextAnchor.MiddleCenter, BMXModernUITheme.AccentPink, new Vector2(0f, -72f), new Vector2(900f, 44f));

            // 5. High-Visibility CTA Buttons (Ads x2 + Replay + Next Track + Garage Red-Dot)
            _finishDoubleAdBtn = BMXModernUITheme.CreateModernButton("Finish2xAdBtn", rt, new Vector2(0f, -385f), new Vector2(980f, 122f),
                BMXModernUITheme.AccentAmber, Color.white, "[ADS]  NHÂN x2 XU", 34, () =>
                {
                    if (raceManager == null || !raceManager.ClaimDoubleRewardAd()) return;
                    _finishDoubleAdBtn.interactable = false;
                    _finishDoubleAdBtn.GetComponentInChildren<Text>().text = "ĐÃ NHẬN x2 XU ✓";
                }, textCol: new Color(0.08f, 0.06f, 0.04f, 1f));

            BMXModernUITheme.CreateModernButton("FinishReplayBtn", rt, new Vector2(-252f, -540f), new Vector2(474f, 114f),
                BMXModernUITheme.CardSurface, BMXModernUITheme.BorderSubtle, "CHƠI LẠI", 30, () =>
                {
                    _finishOverlay.SetActive(false);
                    inputReader?.ResetAllInputs();
                    raceManager?.StartNewRace();
                });

            _finishNextTrackBtn = BMXModernUITheme.CreateModernButton("FinishNextBtn", rt, new Vector2(252f, -540f), new Vector2(474f, 114f),
                BMXModernUITheme.AccentEmerald, Color.white, "MÀN TIẾP  →", 32, () =>
                {
                    inputReader?.ResetAllInputs();
                    raceManager?.LoadNextTrack();
                });

            Button garBtn = BMXModernUITheme.CreateModernButton("FinishGarageBtn", rt, new Vector2(0f, -685f), new Vector2(980f, 94f),
                new Color(0.11f, 0.24f, 0.52f, 0.96f), BMXModernUITheme.AccentCyan, "Vào Sảnh / Garage Nâng Cấp Xe", 26, () =>
                {
                    inputReader?.ResetAllInputs();
                    raceManager?.ReturnToMainMenu();
                }, pill: true);
            _finishGarageRedDot = BMXModernUITheme.CreateRedDot(garBtn.GetComponent<RectTransform>(), new Vector2(-18f, -8f), "!");

            _finishOverlay.SetActive(false);
        }

        private void CreateHoldPad(string name, RectTransform parent, Vector2 anchoredPos, Vector2 size,
            Color bgCol, Color borderCol, string label, int fontSize, Action onDown, Action onUp, bool pill = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = pill ? BMXModernUITheme.PillFilled : BMXModernUITheme.GradientButton;
            img.type = Image.Type.Sliced;
            img.color = bgCol;

            if (borderCol.a > 0.01f)
            {
                GameObject bd = new GameObject("Border");
                bd.transform.SetParent(rt, false);
                RectTransform brt = bd.AddComponent<RectTransform>();
                brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
                Image bImg = bd.AddComponent<Image>();
                bImg.sprite = pill ? BMXModernUITheme.PillOutline : BMXModernUITheme.RoundedOutline;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderCol;
                bImg.raycastTarget = false;
            }

            BMXModernUITheme.CreateText("Lbl", rt, label, fontSize, TextAnchor.MiddleCenter, Color.white, Vector2.zero, size - new Vector2(18f, 12f));

            EventTrigger trigger = go.AddComponent<EventTrigger>();
            EventTrigger.Entry downE = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downE.callback.AddListener(_ => onDown?.Invoke());
            trigger.triggers.Add(downE);

            EventTrigger.Entry upE = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upE.callback.AddListener(_ => onUp?.Invoke());
            trigger.triggers.Add(upE);

            EventTrigger.Entry exitE = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exitE.callback.AddListener(_ => onUp?.Invoke());
            trigger.triggers.Add(exitE);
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
