using System;
using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    public enum BikeRunState
    {
        Home = 0,
        Countdown = 1,
        Racing = 2,
        Finished = 3
    }

    public struct RaceResultData
    {
        public int LevelNumber;
        public int ChapterNumber;
        public int StageInChapter;
        public bool IsBossStage;
        public string BossName;
        public string ModeLabel;
        public string FailReason;
        public int Rank;
        public int TotalRacers;
        public int StarsEarned;
        public bool ClearedStage;
        public bool RecommendUpgrade;
        public int PlayerPR;
        public int RecommendedPR;
        public float ElapsedTime;
        public int Takedowns;
        public int NearMisses;
        public int MaxCombo;
        public int SkyRingsPassed;
        public int BonusScore;
        public int PickedCoins;
        public int TotalCoinsEarned;
        public int BlueprintsEarned;
        public int TrophiesEarned;
        public int BountyCoinsEarned;
        public bool DoubledWithAd;
    }

    /// <summary>
    /// Orchestrates the complete Competitive 8-Rider Peloton Racing Loop:
    /// - 7 Active AI Rivals with Slipstream Drafting, Wheel-to-Wheel Takedowns & Overtake Rank Flashes
    /// - 3 Mid-Race Checkpoints + Dramatic 150m Final Sprint
    /// - Procedural Audio SFX & Dynamic Wind/Rolling Loop
    /// </summary>
    public class BikeRunGameManager : MonoBehaviour
    {
        public static BikeRunGameManager Instance { get; private set; }

        [Header("Scene References (Wired by BikeRunSceneBuilder)")]
        public GameObject bicyclePrefab;
        public GameObject[] riderPrefabs;
        public BikeRunTrackGenerator trackGenerator;
        public BikeRunCamera bikeCamera;
        public Light mainSunLight;
        public Material modernSkyMaterial;
        public Material hdriSkySunnyBlue;
        public Material hdriSkyGoldenSunset;
        public Material hdriSkyClearCrisp;
        public Cubemap hdriCubeSunnyBlue;
        public Cubemap hdriCubeGoldenSunset;
        public Cubemap hdriCubeClearCrisp;
        public GameObject prefabMotorcycleShell;
        public GameObject prefabCyberSpeederShell;
        public BikeRunUI ui;

        [Header("Real 3D PBR Rider Gear Prefabs & URP Lit Materials")]
        public GameObject[] riderHelmetPrefabs;     // [0..3] -> Helmets 1..4
        public Material[] riderHelmetMaterials;     // [0..3] -> URP/Lit PBR Materials for Helmets 1..4
        public GameObject[] riderVisorPrefabs;      // [0..2] -> Visors 1..3
        public Material[] riderVisorMaterials;      // [0..2] -> URP/Lit PBR Materials for Visors 1..3
        public GameObject[] riderBackpackPrefabs;   // [0..2] -> Backpacks 1..3
        public Material[] riderBackpackMaterials;   // [0..2] -> URP/Lit PBR Materials for Backpacks 1..3
        public Texture2D[] michelleJerseyAlbedos;   // [0..5] -> Default + 5 Woven/Carbon Pro Team Jerseys
        public Texture2D michelleBodyNormalMap;     // Ch03_1001_Normal
        public Texture2D carbonSuitWeaveAlbedo;     // Carbon twill albedo for Xbot & Rivals
        public Texture2D carbonSuitWeaveNormal;     // Carbon twill normal map for Xbot & Rivals

        [Header("Exact Baked Bike Sockets (Measured from Bicycle.fbx)")]
        public bool hasBakedBikeSockets = false;
        public Vector3 bakedSaddleLocal = new Vector3(0f, 0.56f, -0.44f);
        public Vector3 bakedLeftGripPivot = new Vector3(-0.52f, 0.16f, 0.12f);
        public Vector3 bakedRightGripPivot = new Vector3(0.52f, 0.16f, 0.12f);

        public BikeRunState State { get; private set; } = BikeRunState.Home;
        public bool IsPaused { get; private set; }
        public BikeRunLevelData CurrentLevelData { get; private set; }
        public BikeRunBikeController PlayerBike => _playerBike;
        public float RaceTimer => _raceTimer;
        public float CountdownRemaining => _countdownTimer;
        public int RacePickedCoins => _racePickedCoins;
        public int RacePickedBlueprints => _racePickedBlueprints;
        public int TotalRacers => ComputeActiveRacersCount();
        public int PlayerRank => ComputePlayerRank();
        public float PlayerProgress => GetProgress01(_playerBike != null ? _playerBike.DistanceAlongTrack : 0f);
        public bool IsFinalSprint => _finalSprintTriggered;
        public float EliminationTimer => _elimTimer;
        public float BlitzTimeLeft => _blitzTimeLeft;
        public bool IsOverdriveStorm => _overdriveStormTimer > 0f;
        public float OverdriveStormTimer => _overdriveStormTimer;
        public BikeRunRivalAI ActiveBossRival => _activeBossRival;
        public BikeRunRivalAI WantedNemesisRival => _wantedNemesisRival;
        public RaceResultData LastResult => _lastResult;

        private BikeRunBikeController _playerBike;
        private BikeRunRivalAI _activeBossRival;
        private BikeRunRivalAI _wantedNemesisRival;
        private BikeRunAudio _audio;
        private readonly List<BikeRunRivalAI> _rivals = new List<BikeRunRivalAI>();
        private float _countdownTimer;
        private int _lastCountdownSec = -1;
        private float _raceTimer;
        private float _elimTimer = 9.0f;
        private float _blitzTimeLeft = 19.0f;
        private float _overdriveStormTimer = 0f;
        private float _hitStopTimer = 0f;
        private int _racePickedCoins;
        private int _racePickedBlueprints;
        private int _raceBountyCoins;
        private bool _crateBpDroppedThisRace;
        private int _lastPlayerRank = 8;
        private bool _finalSprintTriggered;
        private bool _midRaceClimaxTriggered;
        private float _whooshCooldown;
        private float _rivalThrowCooldown = 5.5f;
        private RaceResultData _lastResult;

        // 7 Relentless Pack Rivals staggered down the grid so you battle through the pack & defend 1st to the line!
        private static readonly float[] RivalLanes = { -4.6f, 4.6f, -2.4f, 2.4f, -5.4f, 5.4f, 0.4f };
        private static readonly float[] RivalStartOffsets = { 6.0f, 12.0f, 19.0f, 26.0f, 34.0f, 43.0f, 54.0f };
        private static readonly float[] RivalPackBiases = { -4f, 2f, 8f, 14f, 20f, 26f, 34f };
        private static readonly string[] RivalNames = { "ALEX", "KAI", "MAYA", "LEO", "ZOE", "MAX", "NOVA" };
        private static readonly Color[] RivalColors =
        {
            new Color(0.22f, 0.56f, 0.98f),
            new Color(0.95f, 0.28f, 0.25f),
            new Color(0.98f, 0.78f, 0.16f),
            new Color(0.16f, 0.82f, 0.48f),
            new Color(0.74f, 0.34f, 0.96f),
            new Color(0.98f, 0.50f, 0.14f),
            new Color(0.18f, 0.84f, 0.92f)
        };

        private void Awake()
        {
            Instance = this;
            BikeRunSettings.ApplyGraphicsSettings(mainSunLight);
            EnsureAudio();
            BikeRunVfxManager.EnsureInstance();
            if (prefabMotorcycleShell != null) BikeRunVehicleVisuals.SharedMotorcyclePrefab = prefabMotorcycleShell;
            if (prefabCyberSpeederShell != null) BikeRunVehicleVisuals.SharedCyberSpeederPrefab = prefabCyberSpeederShell;
        }

        private void EnsureAudio()
        {
            if (_audio != null) return;
            _audio = GetComponent<BikeRunAudio>();
            if (_audio == null) _audio = gameObject.AddComponent<BikeRunAudio>();
        }

        private void Start()
        {
            if (ui == null)
            {
                var uiGo = new GameObject("BikeRunUI");
                ui = uiGo.AddComponent<BikeRunUI>();
            }
            ui.Initialize(this);

            LoadLevel(BikeRunProgression.CurrentLevel, autoStart: false);
        }

        public void LoadLevel(int levelNumber, bool autoStart)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            _hitStopTimer = 0f;
            BikeRunSettings.ApplyGraphicsSettings(mainSunLight);
            BikeRunProgression.CurrentLevel = levelNumber;
            CurrentLevelData = BikeRunLevelConfig.GetLevel(levelNumber);

            ApplyLightingMood(CurrentLevelData);

            if (trackGenerator != null)
                trackGenerator.BuildTrack(CurrentLevelData);

            EnsurePlayerBike();
            EnsureRivals();

            _playerBike.SetTrack(trackGenerator);
            _playerBike.controlsEnabled = false;
            _playerBike.countdownRevEnabled = false;
            _playerBike.ResetToStart(0f, 0f);
            ApplyCurrentPlayerSkin();

            // Clean up any leftover Shock Mines & Throwable Projectiles from previous race
            foreach (var m in FindObjectsByType<BikeRunBossMine>())
                Destroy(m.gameObject);
            BikeRunCombatProjectile.ClearAllProjectiles();
            _rivalThrowCooldown = 5.5f;

            _activeBossRival = null;
            _wantedNemesisRival = null;
            RivalArchetype[] packRoles =
            {
                RivalArchetype.Bruiser,
                RivalArchetype.Sprinter,
                RivalArchetype.Trickster,
                RivalArchetype.Bruiser,
                RivalArchetype.Sprinter,
                RivalArchetype.Trickster,
                RivalArchetype.ApexAce
            };

            for (int i = 0; i < _rivals.Count; i++)
            {
                bool isAce = i >= _rivals.Count - 3; // Top 3 rivals & Boss NEVER slow down to hand free wins!
                bool isBoss = CurrentLevelData.IsBossStage && (i == _rivals.Count - 1);
                float paceOffset = isBoss ? 0.95f : (i - 4) * 0.42f;
                string rName = isBoss ? CurrentLevelData.BossName : RivalNames[i];
                Color rCol = isBoss ? new Color(1.00f, 0.78f, 0.14f) : RivalColors[i];

                // Rivals & Bosses ride genuinely varied vehicle classes appropriate to the Chapter!
                int maxStyle = Mathf.Clamp(CurrentLevelData.ChapterNumber, 1, 6);
                VehicleBodyStyle rStyle = isBoss
                    ? CurrentLevelData.BossVehicleStyle
                    : (VehicleBodyStyle)((i + CurrentLevelData.ChapterNumber) % maxStyle);

                RivalArchetype role = isBoss ? RivalArchetype.Boss : packRoles[i % packRoles.Length];
                _rivals[i].ConfigureRole(rName, rCol, CurrentLevelData.BaseRivalSpeed + paceOffset, isBoss, isAce, rStyle, role);
                _rivals[i].ResetToStart(RivalStartOffsets[i]);
                if (isBoss) _activeBossRival = _rivals[i];

                // Equip Golden Champion Crown + Wings on Chapter Boss!
                var rIk = _rivals[i].GetComponent<BikeRunRiderIK>();
                if (rIk != null && rIk.IsReady)
                {
                    if (isBoss) rIk.ApplyFashion(4, 3, 3, 5);
                    else rIk.ApplyFashion((i % 3) + 1, i % 2, i % 2, 0);
                }
            }

            // Assign Personal Wanted Nemesis Rival on non-Boss stages (prefers Grudge Rival from last race!)
            if (!CurrentLevelData.IsBossStage && _rivals.Count > 0)
            {
                string grudge = BikeRunScenarioDirector.GrudgeRivalName;
                BikeRunRivalAI chosen = null;
                if (!string.IsNullOrEmpty(grudge))
                {
                    for (int i = 0; i < _rivals.Count; i++)
                    {
                        if (_rivals[i].rivalName == grudge) { chosen = _rivals[i]; break; }
                    }
                }
                if (chosen == null)
                    chosen = _rivals[Mathf.Clamp(_rivals.Count - 2, 0, _rivals.Count - 1)];

                chosen.SetWantedNemesis(true);
                _wantedNemesisRival = chosen;
            }

            _raceTimer = 0f;
            _elimTimer = 8.2f;
            _blitzTimeLeft = 19.0f;
            _overdriveStormTimer = 0f;
            _racePickedCoins = 0;
            _racePickedBlueprints = 0;
            _raceBountyCoins = 0;
            _crateBpDroppedThisRace = false;
            _finalSprintTriggered = false;
            _midRaceClimaxTriggered = false;
            _lastPlayerRank = TotalRacers;

            if (autoStart)
            {
                BeginCountdown();
            }
            else
            {
                State = BikeRunState.Home;
                if (bikeCamera != null)
                {
                    bikeCamera.targetBike = _playerBike;
                    bikeCamera.mode = BikeRunCameraMode.HomeShowcase;
                }
                if (ui != null) ui.ShowHome();
            }
        }

        public void BeginCountdown()
        {
            if (_playerBike == null) return;
            IsPaused = false;
            Time.timeScale = 1f;
            _hitStopTimer = 0f;
            State = BikeRunState.Countdown;
            _countdownTimer = 2.4f;
            _lastCountdownSec = 4;
            _raceTimer = 0f;
            _elimTimer = 8.2f;
            _blitzTimeLeft = 19.0f;
            _overdriveStormTimer = 0f;
            _racePickedCoins = 0;
            _racePickedBlueprints = 0;
            _raceBountyCoins = 0;
            _crateBpDroppedThisRace = false;
            _finalSprintTriggered = false;
            _midRaceClimaxTriggered = false;
            _lastPlayerRank = TotalRacers;

            _playerBike.controlsEnabled = false;
            _playerBike.ResetToStart(0f, 0f);
            _playerBike.countdownRevEnabled = true;

            // Enforce live PR Power-Gate pacing at race launch (reflects any upgrades just purchased in Garage!)
            int curPR = BikeRunProgression.GetCurrentBikePR();
            int prDeficit = Mathf.Max(0, CurrentLevelData.RecommendedPR - curPR - 10);
            float powerGateAceBoost = Mathf.Clamp(prDeficit * 0.036f, 0f, 2.5f);

            for (int i = 0; i < _rivals.Count; i++)
            {
                bool isAce = i >= _rivals.Count - 3;
                bool isBoss = CurrentLevelData.IsBossStage && (i == _rivals.Count - 1);
                float paceOffset = isBoss ? 0.95f : (i - 4) * 0.42f;
                float gateBonus = isAce ? powerGateAceBoost : (powerGateAceBoost * 0.45f);
                _rivals[i].targetSpeed = CurrentLevelData.BaseRivalSpeed + paceOffset + gateBonus;
                _rivals[i].ResetToStart(RivalStartOffsets[i]);
            }

            foreach (var m in FindObjectsByType<BikeRunBossMine>())
                Destroy(m.gameObject);
            BikeRunCombatProjectile.ClearAllProjectiles();
            _rivalThrowCooldown = 5.5f;

            if (bikeCamera != null)
            {
                bikeCamera.targetBike = _playerBike;
                bikeCamera.mode = BikeRunCameraMode.Racing;
                bikeCamera.SnapBehindBike();
            }

            if (ui != null) ui.ShowRacingHud();
            BikeRunTutorialDirector.NotifyCountdownStarted();
        }

        public void RefreshCurrentLanguageData()
        {
            CurrentLevelData = BikeRunLevelConfig.GetLevel(BikeRunProgression.CurrentLevel);
            if (_activeBossRival != null)
                _activeBossRival.rivalName = CurrentLevelData.BossName;
        }

        public void ReturnToHome() => LoadLevel(BikeRunProgression.CurrentLevel, autoStart: false);

        public void PlayNextLevel()
        {
            int next = Mathf.Min(BikeRunProgression.CurrentLevel + 1, BikeRunProgression.MaxLevel);
            LoadLevel(next, autoStart: true);
        }

        public void RetryLevel() => LoadLevel(BikeRunProgression.CurrentLevel, autoStart: true);

        public void SelectPreviousLevel()
        {
            int target = Mathf.Max(1, BikeRunProgression.CurrentLevel - 1);
            LoadLevel(target, autoStart: false);
        }

        public void SelectNextUnlockedLevel()
        {
            int maxAllowed = BikeRunProgression.IsAllChaptersUnlockedForTest ? BikeRunProgression.MaxLevel : BikeRunProgression.HighestUnlockedLevel;
            int target = Mathf.Min(maxAllowed, BikeRunProgression.CurrentLevel + 1);
            LoadLevel(target, autoStart: false);
        }

        public void SelectChapter(int chapterNumber)
        {
            int tot = BikeRunProgression.TotalChapters;
            int ch = ((chapterNumber - 1) % tot + tot) % tot + 1; // Wrap smoothly 1 <-> 12!
            int firstLv = (ch - 1) * BikeRunProgression.StagesPerChapter + 1;
            if (!BikeRunProgression.IsLevelUnlocked(firstLv)) return;
            // Pick highest unlocked stage inside this chapter
            int bestLv = firstLv;
            for (int s = 0; s < BikeRunProgression.StagesPerChapter; s++)
            {
                if (BikeRunProgression.IsLevelUnlocked(firstLv + s)) bestLv = firstLv + s;
            }
            LoadLevel(bestLv, autoStart: false);
        }

        public void SelectStageInCurrentChapter(int stage1To4)
        {
            int st = Mathf.Clamp(stage1To4, 1, BikeRunProgression.StagesPerChapter);
            int targetLv = (CurrentLevelData.ChapterNumber - 1) * BikeRunProgression.StagesPerChapter + st;
            if (!BikeRunProgression.IsLevelUnlocked(targetLv)) return;
            LoadLevel(targetLv, autoStart: false);
        }

        public void ToggleUnlockAllChaptersForTest()
        {
            BikeRunProgression.IsAllChaptersUnlockedForTest = !BikeRunProgression.IsAllChaptersUnlockedForTest;
            if (ui != null) ui.RefreshHome();
        }

        public void SetShowcaseCameraMode(bool riderCloseUp)
        {
            if (bikeCamera == null || State != BikeRunState.Home) return;
            bikeCamera.mode = riderCloseUp ? BikeRunCameraMode.RiderShowcase : BikeRunCameraMode.HomeShowcase;
            if (riderCloseUp)
                bikeCamera.FocusRiderSlot(0);
        }

        public void FocusRiderFashionSlot(int slot0To3)
        {
            if (bikeCamera != null && State == BikeRunState.Home)
                bikeCamera.FocusRiderSlot(slot0To3);
        }

        public void CycleMapBiome()
        {
            int nextBiome = ((int)CurrentLevelData.Biome + 1) % BikeRunLevelConfig.BiomeCount;
            int lv = BikeRunLevelConfig.GetFirstLevelOfBiome((BikeRunBiome)nextBiome);
            if (BikeRunProgression.IsLevelUnlocked(lv))
                LoadLevel(lv, autoStart: false);
        }

        public void ApplyCurrentPlayerSkin()
        {
            if (_playerBike == null) return;
            _playerBike.ApplyVehicleModel(BikeRunProgression.CurrentBike);
            ApplyCurrentRiderFashion();
        }

        public void ApplyCurrentRiderFashion()
        {
            if (_playerBike == null) return;
            var riderIk = _playerBike.GetComponent<BikeRunRiderIK>();
            if (riderIk != null && riderIk.IsReady)
            {
                riderIk.ApplyFashion(
                    BikeRunProgression.SelectedHelmetIndex,
                    BikeRunProgression.SelectedVisorIndex,
                    BikeRunProgression.SelectedBackpackIndex,
                    BikeRunProgression.SelectedJerseyIndex
                );
            }
        }

        public void PreviewBikeColor(Color tint)
        {
            if (_playerBike != null) _playerBike.ApplySkinColor(tint);
        }

        public void PreviewBikeModel(int bikeIndex)
        {
            if (_playerBike == null) return;
            int idx = Mathf.Clamp(bikeIndex, 0, BikeRunProgression.Bikes.Length - 1);
            _playerBike.ApplyVehicleModel(BikeRunProgression.Bikes[idx]);
        }

        public void PreviewRiderFashion(int helmetIdx, int visorIdx, int backpackIdx, int jerseyIdx)
        {
            if (_playerBike == null) return;
            var riderIk = _playerBike.GetComponent<BikeRunRiderIK>();
            if (riderIk != null && riderIk.IsReady)
                riderIk.ApplyFashion(helmetIdx, visorIdx, backpackIdx, jerseyIdx);
        }

        public void TogglePlayerRider()
        {
            if (riderPrefabs == null || riderPrefabs.Length == 0) return;
            BikeRunProgression.SelectedRiderIndex = (BikeRunProgression.SelectedRiderIndex + 1) % riderPrefabs.Length;
            MountPlayerRider();
            if (ui != null) ui.RefreshHome();
        }

        public void MountPlayerRider()
        {
            if (_playerBike == null || riderPrefabs == null || riderPrefabs.Length == 0) return;
            int idx = Mathf.Clamp(BikeRunProgression.SelectedRiderIndex, 0, riderPrefabs.Length - 1);
            GameObject prefab = riderPrefabs[idx];
            if (prefab == null) prefab = riderPrefabs[0];
            if (prefab == null) return;

            var riderIk = _playerBike.GetComponent<BikeRunRiderIK>();
            if (riderIk == null) riderIk = _playerBike.gameObject.AddComponent<BikeRunRiderIK>();
            if (hasBakedBikeSockets)
                riderIk.SetBakedSockets(bakedSaddleLocal, bakedLeftGripPivot, bakedRightGripPivot);
            riderIk.MountRider(prefab, _playerBike.transform);
            ApplyCurrentRiderFashion();
        }

        public void NotifyCoinCollected(int amount)
        {
            int feverMult = (_playerBike != null && _playerBike.IsFeverActive) ? 2 : 1;
            int gain = Mathf.Max(1, Mathf.RoundToInt(amount * feverMult * BikeRunProgression.GetMidasCoinMultiplier()));
            _racePickedCoins += gain;
            if (_audio != null) _audio.PlayCoin();
            if (ui != null) ui.PulseCoinCounter();
        }

        public void NotifyCheckpointPassed(int checkpointIndex)
        {
            if (State != BikeRunState.Racing || _playerBike == null) return;
            _playerBike.AddNitro(18f);
            if (_audio != null) _audio.PlayCheckpoint();

            string extra = "";
            if (CurrentLevelData.Mode == RaceStageMode.TurboBlitz)
            {
                _blitzTimeLeft += 4.5f;
                extra = " +4.5s!";
            }

            int rank = ComputePlayerRank();
            float gap = GetGapToLeaderMeters();
            string rankStr = FormatOrdinal(rank);
            bool vi = BikeRunLocalization.IsVietnamese;
            string gapStr = rank == 1
                ? (vi ? $"DẪN +{Mathf.RoundToInt(gap)}m" : $"LEAD +{Mathf.RoundToInt(gap)}m")
                : (vi ? $"KÉM {Mathf.RoundToInt(Mathf.Abs(gap))}m" : $"-{Mathf.RoundToInt(Mathf.Abs(gap))}m");
            if (ui != null)
                ui.ShowCallout(vi ? $"MỐC {checkpointIndex} • {rankStr} ({gapStr}){extra}" : $"CHECKPOINT {checkpointIndex} • {rankStr} ({gapStr}){extra}",
                    new Color(0.14f, 0.84f, 1.0f));
        }

        public void NotifySkyRingPassed(BikeRunSkyRing ring)
        {
            if (State != BikeRunState.Racing || _playerBike == null || ring == null) return;
            _playerBike.NotifySkyRingOrGate(ring);
            CheckBountyProgress(BountyContractKind.PassSkyRings);
            int coinGain = _playerBike.IsFeverActive ? ring.coinReward * 2 : ring.coinReward;
            _racePickedCoins += coinGain;
            if (_audio != null) _audio.PlayCheckpoint();
            if (bikeCamera != null) bikeCamera.AddShake(0.16f, 0.18f);
            if (BikeRunVfxManager.Instance != null)
            {
                Color c = ring.isGroundTurboGate ? new Color(0.10f, 0.90f, 1.0f) : new Color(1.0f, 0.84f, 0.14f);
                BikeRunVfxManager.Instance.SpawnRingOrGateBurst(ring.transform.position, ring.transform.rotation, c);
            }
            if (ui != null) ui.PulseCoinCounter();

            string timeStr = "";
            if (CurrentLevelData.Mode == RaceStageMode.TurboBlitz)
            {
                int gateModLv = BikeRunProgression.GetActiveModLevel(TacticalModType.GateOvercharger);
                float extraBlitz = gateModLv > 0 ? (0.4f + gateModLv * 0.32f) : 0f;
                float addSec = ring.timeBonusSeconds + extraBlitz;
                _blitzTimeLeft += addSec;
                timeStr = $" +{addSec:F1}s!";
            }

            bool vi = BikeRunLocalization.IsVietnamese;
            string label = ring.isGroundTurboGate
                ? (vi ? $"CỔNG TĂNG TỐC! +{coinGain} XU{timeStr}" : $"TURBO GATE! +{coinGain} COINS{timeStr}")
                : (vi ? $"VÒNG TRÊN KHÔNG! +{coinGain} XU +NITRO{timeStr}" : $"SKY RING! +{coinGain} COINS +NITRO{timeStr}");
            if (ui != null)
                ui.ShowCallout(label, ring.isGroundTurboGate ? new Color(0.10f, 0.90f, 1.0f) : new Color(1.0f, 0.82f, 0.14f));
        }

        public void NotifyCrateSmashed(BikeRunSmashCrate crate)
        {
            if (State != BikeRunState.Racing || _playerBike == null || crate == null) return;
            _playerBike.NotifyCrateSmashed(crate);
            float midas = BikeRunProgression.GetMidasCoinMultiplier();
            int coinGain = Mathf.RoundToInt((_playerBike.IsFeverActive ? crate.coinReward * 2 : crate.coinReward) * midas);
            _racePickedCoins += coinGain;

            int scavLv = BikeRunProgression.GetActiveModLevel(TacticalModType.CrateScavenger);
            float dropChance = scavLv > 0 ? (0.08f + scavLv * 0.05f) : 0.08f;
            bool droppedBp = !_crateBpDroppedThisRace && (UnityEngine.Random.value < dropChance);
            if (droppedBp)
            {
                _crateBpDroppedThisRace = true;
                _racePickedBlueprints += 1;
            }

            if (_audio != null) _audio.PlayTakedown();
            if (bikeCamera != null) bikeCamera.AddShake(0.14f, 0.14f);
            if (BikeRunVfxManager.Instance != null)
                BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(crate.transform.position, new Color(1.0f, 0.62f, 0.10f));
            if (ui != null)
            {
                bool vi = BikeRunLocalization.IsVietnamese;
                ui.PulseCoinCounter();
                ui.ShowCallout(droppedBp
                    ? (vi ? $"RỚT BẢN VẼ! +1 BV & +{coinGain} XU!" : $"BLUEPRINT DROP! +1 BP & +{coinGain} COINS!")
                    : (vi ? $"PHÁ THÙNG ĐỒ! COMBO x{_playerBike.comboCount} (+{coinGain} XU)" : $"CRATE SMASH! COMBO x{_playerBike.comboCount} (+{coinGain})"),
                    droppedBp ? new Color(0.16f, 0.94f, 1.00f) : new Color(1.0f, 0.62f, 0.12f));
            }
        }

        public void NotifyBossTaunt(string bossName, string taunt)
        {
            if (State != BikeRunState.Racing) return;
            if (_audio != null) _audio.PlayCheckpoint();
            if (ui != null)
                ui.ShowCallout($"{bossName}: \"{taunt}\"", new Color(1.0f, 0.80f, 0.14f));
        }

        public void NotifyPowerupCollected(BikeRunPowerupType pType)
        {
            if (State != BikeRunState.Racing || _playerBike == null) return;

            if (BikeRunPowerup.IsTacticalWeapon(pType))
            {
                // Smart Anti-Waste Rule: if already holding a Tactical Weapon, auto-fire it right now before loading the new one!
                if (_playerBike.HasHeldTacticalItem)
                    TryFireHeldTacticalItem();

                _playerBike.heldTacticalItem = (int)pType;
                _playerBike.RegisterComboAction();
                if (_audio != null) _audio.PlayCheckpoint();
                if (bikeCamera != null) bikeCamera.AddShake(0.14f, 0.18f);

                Color wCol = pType == BikeRunPowerupType.EmpShockwave ? new Color(0.88f, 0.28f, 1.00f)
                    : (pType == BikeRunPowerupType.CrashHammer ? new Color(1.00f, 0.36f, 0.16f)
                    : (pType == BikeRunPowerupType.CryoSlowBomb ? new Color(0.16f, 0.94f, 1.00f)
                        : new Color(1.00f, 0.84f, 0.18f)));
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(_playerBike.transform.position + Vector3.up * 0.6f, wCol);

                if (ui != null)
                {
                    bool vi = BikeRunLocalization.IsVietnamese;
                    string wMsg = pType == BikeRunPowerupType.EmpShockwave ? (vi ? "ĐÃ NẠP VÒM SÉT EMP! BẤM NÚT VŨ KHÍ!" : "EMP SHOCKWAVE ARMED! TAP WEAPON!")
                        : (pType == BikeRunPowerupType.CrashHammer ? (vi ? "NHẶT BÚA CHIẾN! BẤM ĐỂ NÉM NGÃ ĐỊCH!" : "CRASH HAMMER READY! TAP TO THROW!")
                        : (pType == BikeRunPowerupType.CryoSlowBomb ? (vi ? "NHẶT BOM BĂNG! BẤM NÉM LÀM CHẬM!" : "CRYO SLOW BOMB READY! TAP TO THROW!")
                            : (vi ? "LÕI HÓA VÀNG 24K SẴN SÀNG! BẤM KÍCH HOẠT!" : "24K OVERCLOCK READY! TAP TO IGNITE!")));
                    ui.ShowCallout(wMsg, wCol);
                }
                return;
            }

            _playerBike.ActivatePowerup(pType);
            if (_audio != null) _audio.PlayNitro();
            if (bikeCamera != null) bikeCamera.AddShake(0.16f, 0.20f);
            if (BikeRunVfxManager.Instance != null)
            {
                Color pCol = pType == BikeRunPowerupType.Magnet ? new Color(0.12f, 0.88f, 1.0f)
                    : (pType == BikeRunPowerupType.Shield ? new Color(0.16f, 0.96f, 0.52f) : new Color(1.0f, 0.30f, 0.16f));
                BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(_playerBike.transform.position + Vector3.up * 0.6f, pCol);
            }
            if (ui != null)
            {
                if (pType == BikeRunPowerupType.Magnet)
                    ui.ShowCallout(BikeRunLocalization.Tr("NAM CHÂM HÚT XU!", "COIN MAGNET!"), new Color(0.12f, 0.88f, 1.0f));
                else if (pType == BikeRunPowerupType.Shield)
                    ui.ShowCallout(BikeRunLocalization.Tr("KHIÊN NĂNG LƯỢNG! CHẶN MỌI ĐÒN NÉM!", "ENERGY SHIELD! BLOCKS ALL THROWS!"), new Color(0.16f, 0.96f, 0.52f));
                else
                    ui.ShowCallout(BikeRunLocalization.Tr("LÕI PHẢN LỰC! +55% NITRO!", "TURBO CELL! +55% NITRO!"), new Color(1.0f, 0.30f, 0.16f));
            }
        }

        public void TriggerAsphalt360Knockdown(float spinDir)
        {
            if (State != BikeRunState.Racing || _playerBike == null || _playerBike.IsWipeoutCrashed)
                return;

            _playerBike.NotifyHudActionTapped();
            if (_audio != null) _audio.PlayWhoosh(1.32f);
            if (BikeRunVfxManager.Instance != null)
                BikeRunVfxManager.Instance.SpawnNitroSonicBoom(_playerBike.transform.position + Vector3.up * 0.45f, _playerBike.BikeFlatForward, new Color(1.00f, 0.56f, 0.14f));

            // 1. If holding a Tactical Weapon (Hammer / Cryo / EMP / 24K), unleash it automatically during the 360 Spin!
            if (_playerBike.HasHeldTacticalItem)
                TryFireHeldTacticalItem();

            // 2. Deflect/vaporize any nearby incoming hostile throws!
            int parried = 0;
            for (int pi = BikeRunCombatProjectile.ActiveProjectiles.Count - 1; pi >= 0; pi--)
            {
                var proj = BikeRunCombatProjectile.ActiveProjectiles[pi];
                if (proj != null && !proj.fromPlayer && (proj.transform.position - _playerBike.transform.position).sqrMagnitude <= 42f)
                {
                    Destroy(proj.gameObject);
                    parried++;
                }
            }
            if (parried > 0)
                _playerBike.AddNitro(25f);

            // 3. Asphalt 9 360° Spin Knockdown: wreck ALL rivals within spin radius!
            float pDist = _playerBike.DistanceAlongTrack;
            float pLat = _playerBike.LateralOffset;
            int bossBrkLv = BikeRunProgression.GetActiveModLevel(TacticalModType.BossBreaker);
            int bossArmorDmg = bossBrkLv >= 3 ? 2 : 1;
            float midas = BikeRunProgression.GetMidasCoinMultiplier();

            int wreckedCount = 0;
            string lastVictim = "";
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r == null || r.IsEliminated || r.IsKnockedOut) continue;
                float dLong = r.DistanceAlongTrack - pDist;
                float dLat = Mathf.Abs(r.LateralOffset - pLat);
                if (dLong >= -4.0f && dLong <= 7.6f && dLat <= 5.2f)
                {
                    float pushSign = (r.LateralOffset >= pLat) ? 1f : -1f;
                    bool wrecked = r.ApplyTakedown(pushSign, bossArmorDmg);
                    if (BikeRunVfxManager.Instance != null)
                        BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(r.transform.position + Vector3.up * 0.6f, new Color(1.00f, 0.44f, 0.14f));

                    if (wrecked)
                    {
                        wreckedCount++;
                        lastVictim = r.rivalName;
                        if (r.isWantedNemesis && !r.nemesisBountyClaimed)
                        {
                            r.nemesisBountyClaimed = true;
                            _racePickedCoins += Mathf.RoundToInt((45 + CurrentLevelData.ChapterNumber * 10) * midas);
                            bool isReplayStage = BikeRunProgression.GetStageStars(CurrentLevelData.LevelNumber) > 0;
                            if (!isReplayStage || UnityEngine.Random.value < 0.35f)
                                _racePickedBlueprints += 1;
                            BikeRunScenarioDirector.GrudgeRivalName = "";
                            CheckBountyProgress(BountyContractKind.HuntWantedNemesis);
                        }
                    }
                    else
                    {
                        _playerBike.AddNitro(16f);
                        if (ui != null)
                            ui.ShowCallout(BikeRunLocalization.IsVietnamese
                                ? $"XOAY 360° PHÁ GIÁP TRÙM ({r.BossHp}/{r.BossMaxHp})!"
                                : $"360° BOSS HIT ({r.BossHp}/{r.BossMaxHp})!", new Color(1.00f, 0.62f, 0.18f));
                    }
                }
            }

            if (wreckedCount > 0)
            {
                int loot = Mathf.RoundToInt(wreckedCount * (20 + CurrentLevelData.ChapterNumber * 2) * midas);
                _racePickedCoins += loot;
                _playerBike.AddNitro(28f * wreckedCount);
                for (int k = 0; k < wreckedCount; k++)
                    _playerBike.NotifyTakedown();
                CheckBountyProgress(BountyContractKind.TakedownRivals, wreckedCount);
                if (_audio != null) _audio.PlayTakedown();
                if (bikeCamera != null) bikeCamera.AddShake(0.32f, 0.28f);
                TriggerHitStop(0.06f);

                if (ui != null)
                {
                    string msg = wreckedCount == 1
                        ? (BikeRunLocalization.IsVietnamese ? $"XOAY 360° HẠ {lastVictim}! +{loot} XU!" : $"360° KNOCKDOWN {lastVictim}! +{loot}!")
                        : (BikeRunLocalization.IsVietnamese ? $"XOAY 360° HẠ {wreckedCount} ĐỐI THỦ! +{loot} XU!" : $"360° MULTI-WRECK x{wreckedCount}! +{loot}!");
                    ui.ShowCallout(msg, new Color(1.00f, 0.52f, 0.14f));
                }
            }
            else if (parried > 0 && ui != null)
            {
                ui.ShowCallout(BikeRunLocalization.Tr("XOAY 360° GẠT ĐẠN ĐỊCH! +25% NITRO!", "360° PARRIED ENEMY THROW! +25% NITRO!"), new Color(0.20f, 0.96f, 1.00f));
            }
            else if (bikeCamera != null)
            {
                bikeCamera.AddShake(0.10f, 0.12f);
            }
        }

        public bool HasMeleeTargetInRange(out BikeRunRivalAI nearestRival)
        {
            nearestRival = null;
            if (State != BikeRunState.Racing || _playerBike == null || _playerBike.IsWipeoutCrashed)
                return false;

            float pDist = _playerBike.DistanceAlongTrack;
            float pLat = _playerBike.LateralOffset;
            float bestScore = float.MaxValue;

            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r == null || r.IsEliminated || r.IsKnockedOut) continue;
                float dLong = r.DistanceAlongTrack - pDist;
                float dLat = Mathf.Abs(r.LateralOffset - pLat);
                if (dLong >= -3.2f && dLong <= 7.2f && dLat <= 4.8f)
                {
                    float score = Mathf.Abs(dLong) * 0.7f + dLat - (r.isBossRival ? 2.5f : (r.isWantedNemesis ? 1.8f : 0f));
                    if (score < bestScore)
                    {
                        bestScore = score;
                        nearestRival = r;
                    }
                }
            }
            return nearestRival != null;
        }

        public bool TryTriggerAttackAction()
        {
            if (State != BikeRunState.Racing || _playerBike == null || _playerBike.IsWipeoutCrashed)
                return false;

            _playerBike.NotifyHudActionTapped();

            // 1. If holding an active tactical weapon (Hammer / Cryo Bomb / EMP / 24K Overclock), fire it immediately!
            if (_playerBike.HasHeldTacticalItem)
                return TryFireHeldTacticalItem();

            // 2. In Asphalt 9 TouchDrive Mode, 1-tap [ATK] unleashes the full 360° Spin Knockdown (& projectile parry)!
            if (BikeRunSettings.AutoDriveEnabled)
                return _playerBike.TryTriggerAsphalt360Spin();

            // 3. Classic Manual Mode Melee Side-Kick / Shoulder Slam Attack:
            if (_playerBike.MeleeCooldownRemaining > 0.01f)
                return false;

            bool hasTarget = HasMeleeTargetInRange(out BikeRunRivalAI target);
            float pLat = _playerBike.LateralOffset;
            float lungeSign = hasTarget
                ? ((target.LateralOffset >= pLat) ? 1f : -1f)
                : (_playerBike.TouchDriveLaneIndex != 0 ? -_playerBike.TouchDriveLaneIndex : 1f);

            _playerBike.TriggerMeleeLungeVisual(lungeSign);
            if (_audio != null) _audio.PlayWhoosh(1.28f);

            // Deflect any incoming hostile projectile right next to the bike during a timed melee parry!
            for (int pi = BikeRunCombatProjectile.ActiveProjectiles.Count - 1; pi >= 0; pi--)
            {
                var proj = BikeRunCombatProjectile.ActiveProjectiles[pi];
                if (proj != null && !proj.fromPlayer && (proj.transform.position - _playerBike.transform.position).sqrMagnitude <= 30f)
                {
                    Destroy(proj.gameObject);
                    _playerBike.AddNitro(25f);
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.Tr("GẠT ĐÒN NÉM ĐỊCH! +25% NITRO!", "PARRIED ENEMY THROW! +25% NITRO!"), new Color(0.20f, 0.96f, 1.00f));
                }
            }

            if (hasTarget && target != null)
            {
                int bossBrkLv = BikeRunProgression.GetActiveModLevel(TacticalModType.BossBreaker);
                int bossArmorDmg = bossBrkLv >= 3 ? 2 : 1;
                bool wrecked = target.ApplyTakedown(lungeSign, bossArmorDmg);
                float midas = BikeRunProgression.GetMidasCoinMultiplier();

                if (_audio != null) _audio.PlayTakedown();
                if (bikeCamera != null) bikeCamera.AddShake(0.30f, 0.26f);
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(target.transform.position + Vector3.up * 0.6f, new Color(1.00f, 0.42f, 0.14f));

                if (wrecked)
                {
                    int loot = Mathf.RoundToInt((18 + CurrentLevelData.ChapterNumber * 2) * midas);
                    _racePickedCoins += loot;
                    _playerBike.AddNitro(28f);
                    _playerBike.NotifyTakedown();
                    CheckBountyProgress(BountyContractKind.TakedownRivals);
                    if (target.isWantedNemesis && !target.nemesisBountyClaimed)
                    {
                        target.nemesisBountyClaimed = true;
                        _racePickedCoins += Mathf.RoundToInt((45 + CurrentLevelData.ChapterNumber * 10) * midas);
                        bool isReplayStage = BikeRunProgression.GetStageStars(CurrentLevelData.LevelNumber) > 0;
                        if (!isReplayStage || UnityEngine.Random.value < 0.35f)
                            _racePickedBlueprints += 1;
                        BikeRunScenarioDirector.GrudgeRivalName = "";
                        CheckBountyProgress(BountyContractKind.HuntWantedNemesis);
                    }
                    TriggerHitStop(0.055f);
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.IsVietnamese
                            ? $"ĐẠP GỤC {target.rivalName}! +{loot} XU +NITRO!"
                            : $"SLAMMED {target.rivalName}! +{loot} +NITRO!", new Color(1.00f, 0.44f, 0.14f));
                }
                else
                {
                    _playerBike.AddNitro(16f);
                    TriggerHitStop(0.045f);
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.IsVietnamese
                            ? $"ĐẠP VỠ GIÁP TRÙM ({target.BossHp}/{target.BossMaxHp})!"
                            : $"BOSS ARMOR HIT ({target.BossHp}/{target.BossMaxHp})!", new Color(1.00f, 0.62f, 0.18f));
                }
            }
            else
            {
                if (bikeCamera != null) bikeCamera.AddShake(0.10f, 0.12f);
            }

            return true;
        }

        public bool TryFireHeldTacticalItem()
        {
            if (State != BikeRunState.Racing || _playerBike == null || !_playerBike.HasHeldTacticalItem)
                return false;

            _playerBike.NotifyHudActionTapped();
            BikeRunPowerupType weapon = (BikeRunPowerupType)_playerBike.heldTacticalItem;
            _playerBike.heldTacticalItem = -1;
            CheckBountyProgress(BountyContractKind.FireTacticalWeapons);

            float pDist = _playerBike.DistanceAlongTrack;
            float pLat = _playerBike.LateralOffset;
            float midas = BikeRunProgression.GetMidasCoinMultiplier();

            if (weapon == BikeRunPowerupType.EmpShockwave)
            {
                int empLv = BikeRunProgression.GetArsenalLevel(BikeRunPowerupType.EmpShockwave);
                float empRange = 26f + (empLv - 1) * 4f;
                int bossBrkLv = BikeRunProgression.GetActiveModLevel(TacticalModType.BossBreaker);
                int bossArmorDmg = bossBrkLv >= 3 ? 2 : 1;

                if (_audio != null) _audio.PlayTakedown();
                if (bikeCamera != null) bikeCamera.AddShake(0.36f, 0.32f);
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnEmpDomeBlast(_playerBike.transform.position);

                // Vaporize any nearby Boss Shock Mines & hostile in-flight Rival Projectiles!
                float mineSqr = empRange * empRange;
                foreach (var m in FindObjectsByType<BikeRunBossMine>())
                {
                    if ((m.transform.position - _playerBike.transform.position).sqrMagnitude <= mineSqr)
                        Destroy(m.gameObject);
                }
                int vaporizedThrows = 0;
                for (int pi = BikeRunCombatProjectile.ActiveProjectiles.Count - 1; pi >= 0; pi--)
                {
                    var proj = BikeRunCombatProjectile.ActiveProjectiles[pi];
                    if (proj != null && !proj.fromPlayer)
                    {
                        if ((proj.transform.position - _playerBike.transform.position).sqrMagnitude <= (empRange + 14f) * (empRange + 14f))
                        {
                            Destroy(proj.gameObject);
                            vaporizedThrows++;
                        }
                    }
                }

                int hitCount = 0;
                for (int i = 0; i < _rivals.Count; i++)
                {
                    var r = _rivals[i];
                    if (r.IsEliminated || r.IsKnockedOut) continue;
                    float gap = r.DistanceAlongTrack - pDist;
                    if (gap >= -8f && gap <= empRange)
                    {
                        float pushSign = (r.LateralOffset >= pLat) ? 1f : -1f;
                        r.ApplyTakedown(pushSign, bossArmorDmg);
                        hitCount++;
                        if (r.isWantedNemesis && !r.nemesisBountyClaimed)
                        {
                            r.nemesisBountyClaimed = true;
                            _racePickedCoins += Mathf.RoundToInt((45 + CurrentLevelData.ChapterNumber * 10) * midas);
                            bool isReplayStage = BikeRunProgression.GetStageStars(CurrentLevelData.LevelNumber) > 0;
                            if (!isReplayStage || UnityEngine.Random.value < 0.35f)
                                _racePickedBlueprints += 1;
                            BikeRunScenarioDirector.GrudgeRivalName = "";
                            CheckBountyProgress(BountyContractKind.HuntWantedNemesis);
                        }
                    }
                }

                if (hitCount > 0)
                {
                    int perKo = 16 + (empLv - 1) * 5;
                    int loot = Mathf.RoundToInt(hitCount * perKo * midas);
                    _racePickedCoins += loot;
                    _playerBike.NotifyTakedown();
                    CheckBountyProgress(BountyContractKind.TakedownRivals, hitCount);
                    TriggerHitStop(0.065f);
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"VÒM SÉT EMP! HẠ {hitCount} ĐỐI THỦ (+{loot} XU)!" : $"EMP BLAST! WRECKED {hitCount} RIVALS (+{loot})!",
                            new Color(0.88f, 0.30f, 1.00f));
                }
                else
                {
                    _playerBike.AddNitro(40f + (empLv - 1) * 5f);
                    _playerBike.TriggerBoostPad(1.6f, 5.8f);
                    string empMsg = vaporizedThrows > 0
                        ? BikeRunLocalization.Tr("SÉT EMP BẮN NỔ ĐÒN NÉM ĐỊCH! +NITRO!", "EMP VAPORIZED ENEMY THROW! +NITRO!")
                        : BikeRunLocalization.Tr("XUNG ĐIỆN EMP! +NITRO!", "EMP SURGE! +NITRO!");
                    if (ui != null) ui.ShowCallout(empMsg, new Color(0.88f, 0.30f, 1.00f));
                }
                return true;
            }

            if (weapon == BikeRunPowerupType.CrashHammer)
            {
                int hammerLv = BikeRunProgression.GetArsenalLevel(BikeRunPowerupType.CrashHammer);
                float lockRange = 54f + (hammerLv - 1) * 7f;
                int bossBrkLv = BikeRunProgression.GetActiveModLevel(TacticalModType.BossBreaker);
                int bossArmorDmg = bossBrkLv >= 3 ? 2 : 1;

                BikeRunRivalAI bestTarget = FindBestThrowTargetRival(pDist, lockRange, allowBehindFallback: true);
                if (_audio != null) _audio.PlayWhoosh(1.22f);
                if (bikeCamera != null) bikeCamera.AddShake(0.22f, 0.20f);

                if (trackGenerator != null)
                {
                    BikeRunCombatProjectile.SpawnPlayerThrow(
                        CombatProjectileKind.CrashHammer,
                        trackGenerator,
                        _playerBike.transform.position,
                        bestTarget,
                        pDist + 34f,
                        pLat,
                        hammerLv,
                        bossArmorDmg);
                }

                if (bestTarget == null)
                {
                    _playerBike.AddNitro(22f + (hammerLv - 1) * 4f);
                    if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("QUĂNG BÚA MỞ ĐƯỜNG! +NITRO!", "HAMMER CLEAR! +NITRO!"), new Color(1.00f, 0.42f, 0.16f));
                }
                return true;
            }

            if (weapon == BikeRunPowerupType.CryoSlowBomb)
            {
                int cryoLv = BikeRunProgression.GetArsenalLevel(BikeRunPowerupType.CryoSlowBomb);
                float lockRange = 50f + (cryoLv - 1) * 6f;
                int bossBrkLv = BikeRunProgression.GetActiveModLevel(TacticalModType.BossBreaker);
                int bossArmorDmg = bossBrkLv >= 3 ? 2 : 1;

                BikeRunRivalAI bestTarget = FindBestThrowTargetRival(pDist, lockRange, allowBehindFallback: true);
                if (_audio != null) _audio.PlayWhoosh(1.06f);
                if (bikeCamera != null) bikeCamera.AddShake(0.20f, 0.18f);

                if (trackGenerator != null)
                {
                    BikeRunCombatProjectile.SpawnPlayerThrow(
                        CombatProjectileKind.CryoSlowBomb,
                        trackGenerator,
                        _playerBike.transform.position,
                        bestTarget,
                        pDist + 28f,
                        pLat,
                        cryoLv,
                        bossArmorDmg);
                }

                if (bestTarget == null)
                    _playerBike.AddNitro(18f + (cryoLv - 1) * 4f);
                return true;
            }

            if (weapon == BikeRunPowerupType.GoldenOverclock)
            {
                _playerBike.TriggerGoldenOverclock();
                if (_audio != null) _audio.PlayNitro();
                if (bikeCamera != null) bikeCamera.AddShake(0.30f, 0.28f);
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnNitroSonicBoom(_playerBike.transform.position + Vector3.up * 0.5f, _playerBike.BikeFlatForward, new Color(1.00f, 0.84f, 0.16f));
                if (ui != null)
                    ui.ShowCallout(BikeRunLocalization.Tr("HÓA VÀNG 24K! BẤT TỬ & NHÂN ĐÔI XU!", "24K OVERCLOCK! INVINCIBLE & 2X COINS!"), new Color(1.00f, 0.86f, 0.18f));
                return true;
            }

            return false;
        }

        private BikeRunRivalAI FindBestThrowTargetRival(float pDist, float lockRangeAhead, bool allowBehindFallback)
        {
            BikeRunRivalAI bestAhead = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.IsEliminated || r.IsKnockedOut) continue;
                float gap = r.DistanceAlongTrack - pDist;
                if (gap >= -2.5f && gap <= lockRangeAhead)
                {
                    float priority = gap - (r.isBossRival ? 18f : (r.isWantedNemesis ? 14f : 0f));
                    if (priority < bestScore)
                    {
                        bestScore = priority;
                        bestAhead = r;
                    }
                }
            }
            if (bestAhead != null || !allowBehindFallback) return bestAhead;

            // Player is in 1st place! Allow rear-throw defense against closest pursuing rival within 22m behind!
            BikeRunRivalAI closestChaser = null;
            float bestBehind = 22f;
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.IsEliminated || r.IsKnockedOut) continue;
                float behind = pDist - r.DistanceAlongTrack;
                if (behind > 0f && behind < bestBehind)
                {
                    bestBehind = behind;
                    closestChaser = r;
                }
            }
            return closestChaser;
        }

        public void ResolvePlayerProjectileImpact(
            BikeRunCombatProjectile proj,
            Vector3 impactWorld,
            BikeRunRivalAI lockedRival,
            float impactDist,
            float impactLane,
            float blastRadius)
        {
            if (State != BikeRunState.Racing || _playerBike == null || proj == null) return;
            float midas = BikeRunProgression.GetMidasCoinMultiplier();
            float pLat = _playerBike.LateralOffset;

            if (proj.kind == CombatProjectileKind.CrashHammer)
            {
                BikeRunRivalAI hitRival = (lockedRival != null && !lockedRival.IsEliminated) ? lockedRival : null;
                if (hitRival == null)
                {
                    for (int i = 0; i < _rivals.Count; i++)
                    {
                        var r = _rivals[i];
                        if (r.IsEliminated || r.IsKnockedOut) continue;
                        if (Mathf.Abs(r.DistanceAlongTrack - impactDist) <= 4.2f && Mathf.Abs(r.LateralOffset - impactLane) <= 3.2f)
                        {
                            hitRival = r;
                            break;
                        }
                    }
                }

                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(impactWorld, new Color(1.00f, 0.38f, 0.14f));

                if (hitRival != null && !hitRival.IsKnockedOut)
                {
                    float pushSign = (hitRival.LateralOffset >= pLat) ? 1f : -1f;
                    bool bossWrecked = hitRival.ApplyTakedown(pushSign, proj.bossArmorDamage);
                    _playerBike.NotifyTakedown();
                    _playerBike.AddNitro(16f + (proj.arsenalLevel - 1) * 5f);
                    CheckBountyProgress(BountyContractKind.TakedownRivals);
                    if (_audio != null) _audio.PlayTakedown();
                    if (bikeCamera != null) bikeCamera.AddShake(0.30f, 0.24f);

                    int baseHitCoin = 20 + (proj.arsenalLevel - 1) * 6;
                    int gain = Mathf.RoundToInt((hitRival.isBossRival ? (bossWrecked ? 65 : 35) : baseHitCoin) * midas);
                    if (hitRival.isWantedNemesis && !hitRival.nemesisBountyClaimed)
                    {
                        hitRival.nemesisBountyClaimed = true;
                        gain += Mathf.RoundToInt((45 + CurrentLevelData.ChapterNumber * 10) * midas);
                        bool isReplayStage = BikeRunProgression.GetStageStars(CurrentLevelData.LevelNumber) > 0;
                        if (!isReplayStage || UnityEngine.Random.value < 0.35f)
                            _racePickedBlueprints += 1;
                        BikeRunScenarioDirector.GrudgeRivalName = "";
                        CheckBountyProgress(BountyContractKind.HuntWantedNemesis);
                    }
                    _racePickedCoins += gain;
                    TriggerHitStop(0.06f);
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"BÚA ĐẬP NGÃ {hitRival.rivalName}! +{gain} XU!" : $"HAMMER WRECKED {hitRival.rivalName}! +{gain} COINS!",
                            new Color(1.00f, 0.42f, 0.16f));
                }
                return;
            }

            // Cryo Slow Bomb AoE Detonation!
            if (BikeRunVfxManager.Instance != null)
                BikeRunVfxManager.Instance.SpawnRingOrGateBurst(impactWorld, Quaternion.Euler(90f, 0f, 0f), new Color(0.14f, 0.94f, 1.00f));
            if (_audio != null) _audio.PlayCheckpoint();
            if (bikeCamera != null) bikeCamera.AddShake(0.24f, 0.22f);

            float slowDur = 4.0f + (proj.arsenalLevel - 1) * 0.55f;
            int frozenCount = 0;
            string firstFrozenName = "";
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.IsEliminated) continue;
                bool isDirect = (lockedRival == r);
                bool inBlast = Mathf.Abs(r.DistanceAlongTrack - impactDist) <= blastRadius + 2.5f
                    && Mathf.Abs(r.LateralOffset - impactLane) <= blastRadius;
                if (isDirect || inBlast)
                {
                    r.ApplyCryoSlow(slowDur);
                    frozenCount++;
                    if (string.IsNullOrEmpty(firstFrozenName)) firstFrozenName = r.rivalName;
                }
            }

            if (frozenCount > 0)
            {
                int gain = Mathf.RoundToInt(frozenCount * (12 + (proj.arsenalLevel - 1) * 4) * midas);
                _racePickedCoins += gain;
                _playerBike.AddNitro(15f * frozenCount);
                _playerBike.RegisterComboAction();
                bool vi = BikeRunLocalization.IsVietnamese;
                string msg = frozenCount == 1
                    ? (vi ? $"ĐÓNG BĂNG {firstFrozenName}! +{gain} XU!" : $"FROZE {firstFrozenName}! +{gain} COINS!")
                    : (vi ? $"BOM BĂNG NỔ! LÀM CHẬM {frozenCount} ĐỐI THỦ (+{gain} XU)!" : $"CRYO BLAST! SLOWED {frozenCount} RIVALS (+{gain})!");
                if (ui != null) ui.ShowCallout(msg, new Color(0.16f, 0.94f, 1.00f));
            }
        }

        public void ApplyLingeringPlayerFrostToRivals(float dist, float lane, float radius, int lv)
        {
            if (State != BikeRunState.Racing) return;
            float dur = 3.0f + (lv - 1) * 0.35f;
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.IsEliminated || r.IsCryoSlowed) continue;
                if (Mathf.Abs(r.DistanceAlongTrack - dist) <= 3.0f && Mathf.Abs(r.LateralOffset - lane) <= radius)
                {
                    r.ApplyCryoSlow(dur);
                }
            }
        }

        public void TryRivalSnatchAndThrow(BikeRunRivalAI rival, BikeRunPowerup pickup)
        {
            if (State != BikeRunState.Racing || _playerBike == null || rival == null || pickup == null || pickup.collected)
                return;
            if (rival.IsEliminated || rival.IsKnockedOut || rival.IsCryoSlowed)
                return;
            if (_raceTimer < 3.6f || _rivalThrowCooldown > 1.8f)
                return;

            // Only snatch & attack when rival is in active contention near the player (-24m .. +22m)
            float delta = rival.DistanceAlongTrack - _playerBike.DistanceAlongTrack;
            if (delta < -24f || delta > 22f) return;

            if (!pickup.TryCollect()) return;
            CombatProjectileKind k = pickup.powerupType == BikeRunPowerupType.CryoSlowBomb
                ? CombatProjectileKind.CryoSlowBomb
                : CombatProjectileKind.CrashHammer;
            LaunchRivalProjectileAtPlayer(rival, k);
        }

        private void UpdateRivalProjectileAttacks(float dt)
        {
            if (_playerBike == null || trackGenerator == null) return;
            if (_rivalThrowCooldown > 0f)
            {
                _rivalThrowCooldown -= dt;
                return;
            }
            // Don't interrupt active pointing-finger tutorial slow-mo or first 4.2s of race!
            if (_raceTimer < 4.2f || BikeRunTutorialDirector.IsTutorialSlowMoActive) return;

            float pDist = _playerBike.DistanceAlongTrack;
            if (CurrentLevelData.Mode != RaceStageMode.Elimination && trackGenerator.FinishDistance - pDist < 38f)
                return;

            BikeRunRivalAI attacker = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.IsEliminated || r.IsKnockedOut || r.IsCryoSlowed) continue;
                float gap = r.DistanceAlongTrack - pDist; // negative = chasing player, positive = ahead of player
                if (gap >= -22f && gap <= 18f)
                {
                    float score = Mathf.Abs(gap) - (r.isBossRival ? 10f : (r.isWantedNemesis ? 7f : 0f));
                    if (score < bestScore)
                    {
                        bestScore = score;
                        attacker = r;
                    }
                }
            }

            if (attacker != null)
            {
                CombatProjectileKind k = (attacker.archetype == RivalArchetype.Trickster || attacker.archetype == RivalArchetype.Sprinter)
                    ? CombatProjectileKind.CryoSlowBomb
                    : CombatProjectileKind.CrashHammer;
                LaunchRivalProjectileAtPlayer(attacker, k);
            }
            else
            {
                _rivalThrowCooldown = 1.6f;
            }
        }

        private void LaunchRivalProjectileAtPlayer(BikeRunRivalAI attacker, CombatProjectileKind kind)
        {
            if (_playerBike == null || trackGenerator == null || attacker == null) return;

            // Scale cooldown smoothly by chapter so Chapter 1 feels fair (8.2s) while high chapters stay intense (5.8s)!
            float chT = Mathf.Clamp01((CurrentLevelData.ChapterNumber - 1) / 11f);
            _rivalThrowCooldown = Mathf.Lerp(8.2f, 5.8f, chT);

            float leadDist = _playerBike.DistanceAlongTrack + Mathf.Max(13f, _playerBike.currentSpeed * 0.85f);
            float maxLane = Mathf.Max(2.5f, trackGenerator.HalfTrackWidth - 1.8f);
            float targetLane = Mathf.Clamp(_playerBike.LateralOffset + _playerBike.SteerInput * 1.1f, -maxLane, maxLane);

            string sender = attacker.isBossRival
                ? (BikeRunLocalization.IsVietnamese ? $"TRÙM {attacker.rivalName}" : $"BOSS {attacker.rivalName}")
                : attacker.rivalName;
            BikeRunCombatProjectile.SpawnRivalThrowAtPlayer(
                kind,
                trackGenerator,
                attacker.transform.position,
                sender,
                leadDist,
                targetLane);

            if (_audio != null) _audio.PlayWhoosh(0.95f);
        }

        public void ResolveRivalHammerImpactOnPlayer(string attackerName, Vector3 impactWorld, float targetDist, float targetLane)
        {
            if (State != BikeRunState.Racing || _playerBike == null) return;

            if (BikeRunVfxManager.Instance != null)
                BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(impactWorld, new Color(1.00f, 0.24f, 0.16f));

            float dz = Mathf.Abs(_playerBike.DistanceAlongTrack - targetDist);
            float dl = Mathf.Abs(_playerBike.LateralOffset - targetLane);

            if (dz <= 2.8f && dl <= 1.72f && _playerBike.HeightAboveRoad < 1.35f)
            {
                if (_playerBike.IsBoosting || _playerBike.HasShield)
                {
                    _playerBike.AddNitro(16f);
                    _playerBike.RegisterComboAction();
                    if (_audio != null) _audio.PlayCheckpoint();
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"ĐỠ ĐƯỢC BÚA CỦA {attackerName}! +NITRO!" : $"BLOCKED {attackerName}'S HAMMER! +NITRO!", new Color(0.16f, 0.96f, 0.55f));
                    return;
                }

                float pushSign = (_playerBike.LateralOffset >= targetLane) ? 1f : -1f;
                _playerBike.ApplyProjectileKnockdown(pushSign);
                BikeRunScenarioDirector.GrudgeRivalName = attackerName.Replace("TRÙM ", "").Replace("BOSS ", "");
                if (_audio != null) _audio.PlayHazardHit();
                if (bikeCamera != null) bikeCamera.AddShake(0.32f, 0.26f);
                if (ui != null)
                    ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"TRÚNG BÚA NÉM CỦA {attackerName}!" : $"HIT BY {attackerName}'S HAMMER!", new Color(1.00f, 0.28f, 0.20f));
            }
            else if (dz <= 4.8f && dl <= 4.5f)
            {
                _playerBike.TriggerNearMiss();
                if (_audio != null) _audio.PlayWhoosh(1.18f);
                if (ui != null)
                    ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"LÁCH NÉ BÚA CỦA {attackerName}! +NITRO!" : $"DODGED {attackerName}'S HAMMER! +NITRO!", new Color(0.16f, 0.96f, 0.62f));
            }
        }

        public void ResolveRivalCryoHitOnPlayer(string attackerName, Vector3 impactWorld)
        {
            if (State != BikeRunState.Racing || _playerBike == null) return;

            if (_playerBike.IsBoosting || _playerBike.HasShield)
            {
                _playerBike.AddNitro(14f);
                if (_audio != null) _audio.PlayCheckpoint();
                if (ui != null)
                    ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"KHIÊN CHẶN BOM BĂNG CỦA {attackerName}!" : $"BLOCKED {attackerName}'S CRYO BOMB!", new Color(0.16f, 0.96f, 0.55f));
                return;
            }

            _playerBike.ApplyCryoSlowHit(2.45f);
            BikeRunScenarioDirector.GrudgeRivalName = attackerName.Replace("TRÙM ", "").Replace("BOSS ", "");
            if (_audio != null) _audio.PlayHazardHit();
            if (bikeCamera != null) bikeCamera.AddShake(0.22f, 0.20f);
            if (ui != null)
                ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"DÍNH BOM BĂNG CỦA {attackerName}! BẬT NITRO PHÁ BĂNG!" : $"FROZEN BY {attackerName}! FIRE NITRO TO BREAK FREE!", new Color(0.18f, 0.90f, 1.00f));
        }

        public bool TryGetIncomingProjectileWarning(out string warningText, out bool isCryo)
        {
            warningText = "";
            isCryo = false;
            if (State != BikeRunState.Racing || _playerBike == null) return false;

            bool vi = BikeRunLocalization.IsVietnamese;
            for (int i = 0; i < BikeRunCombatProjectile.ActiveProjectiles.Count; i++)
            {
                var p = BikeRunCombatProjectile.ActiveProjectiles[i];
                if (p == null || p.fromPlayer) continue;
                float distGap = p.TargetDistance - _playerBike.DistanceAlongTrack;
                if (distGap >= -3f && distGap <= 42f)
                {
                    isCryo = p.kind == CombatProjectileKind.CryoSlowBomb;
                    string side = p.TargetLane < _playerBike.LateralOffset - 0.8f ? (vi ? "<< TRÁI" : "<< LEFT")
                        : (p.TargetLane > _playerBike.LateralOffset + 0.8f ? (vi ? "PHẢI >>" : "RIGHT >>") : (vi ? "TRƯỚC MẶT — LÁCH NÉ!" : "AHEAD — SWERVE!"));
                    warningText = isCryo
                        ? (vi ? $"! {p.senderName} NÉM BOM BĂNG ({side}) !" : $"! {p.senderName} THREW CRYO BOMB ({side}) !")
                        : (vi ? $"! {p.senderName} NÉM BÚA CHIẾN ({side}) !" : $"! {p.senderName} THREW HAMMER ({side}) !");
                    return true;
                }
            }
            return false;
        }

        public bool ClaimDoubleRewardAd()
        {
            if (State != BikeRunState.Finished || _lastResult.DoubledWithAd) return false;
            _lastResult.DoubledWithAd = true;
            int extra = _lastResult.TotalCoinsEarned;
            _lastResult.TotalCoinsEarned += extra;
            BikeRunProgression.Coins += extra;
            if (ui != null) ui.RefreshResultPanel(_lastResult);
            return true;
        }

        public float[] GetRivalProgressArray()
        {
            float[] arr = new float[_rivals.Count];
            for (int i = 0; i < _rivals.Count; i++)
                arr[i] = GetProgress01(_rivals[i].DistanceAlongTrack);
            return arr;
        }

        /// <summary>
        /// Computes HUD top-bar progress & racer dot positions:
        /// - Standard modes: 0..100% progress toward the Finish Gate.
        /// - Finishless Elimination: Bar fills 0/7 -> 7/7 rivals eliminated, and dots show live peloton survival spread (left = danger tail, right = leader)!
        /// </summary>
        public void GetHudRadarData(out bool isElimination, out float barFill01, out float playerDot01, float[] rivalDots01, bool[] rivalAlive)
        {
            isElimination = CurrentLevelData.Mode == RaceStageMode.Elimination;
            if (!isElimination)
            {
                float pProg = PlayerProgress;
                barFill01 = pProg;
                playerDot01 = pProg;
                for (int i = 0; i < _rivals.Count && i < rivalDots01.Length; i++)
                {
                    rivalAlive[i] = !_rivals[i].IsEliminated;
                    rivalDots01[i] = GetProgress01(_rivals[i].DistanceAlongTrack);
                }
                return;
            }

            float pDist = _playerBike != null ? _playerBike.DistanceAlongTrack : 0f;
            float minDist = pDist;
            float maxDist = pDist;
            int aliveRivals = 0;
            for (int i = 0; i < _rivals.Count; i++)
            {
                bool alive = !_rivals[i].IsEliminated;
                if (i < rivalAlive.Length) rivalAlive[i] = alive;
                if (!alive) continue;
                aliveRivals++;
                float rd = _rivals[i].DistanceAlongTrack;
                if (rd < minDist) minDist = rd;
                if (rd > maxDist) maxDist = rd;
            }

            int totalRivals = Mathf.Max(1, _rivals.Count);
            barFill01 = Mathf.Clamp01((totalRivals - aliveRivals) / (float)totalRivals);

            // Pad pack window by 8m on each end so dots move smoothly without snapping to 0 or 1 on tight clusters
            float windowMin = minDist - 8f;
            float windowSpan = Mathf.Max(24f, (maxDist - minDist) + 16f);
            playerDot01 = Mathf.Clamp(0.04f + ((pDist - windowMin) / windowSpan) * 0.92f, 0.04f, 0.96f);
            for (int i = 0; i < _rivals.Count && i < rivalDots01.Length; i++)
            {
                if (_rivals[i].IsEliminated)
                {
                    rivalDots01[i] = 0f;
                    continue;
                }
                float rd = _rivals[i].DistanceAlongTrack;
                rivalDots01[i] = Mathf.Clamp(0.04f + ((rd - windowMin) / windowSpan) * 0.92f, 0.04f, 0.96f);
            }
        }

        /// <summary>
        /// Signed meters relative to the leader: negative = behind 1st place; positive = lead over 2nd place!
        /// </summary>
        public float GetGapToLeaderMeters()
        {
            if (_playerBike == null || _rivals.Count == 0) return 0f;
            float pDist = _playerBike.DistanceAlongTrack;
            float bestRivalDist = float.MinValue;
            for (int i = 0; i < _rivals.Count; i++)
            {
                if (_rivals[i].IsEliminated) continue;
                if (_rivals[i].DistanceAlongTrack > bestRivalDist)
                    bestRivalDist = _rivals[i].DistanceAlongTrack;
            }
            return pDist - bestRivalDist;
        }

        /// <summary>
        /// Returns true if a pursuing rival is within 12m behind the player and charging up to overtake!
        /// </summary>
        public bool TryGetRearAttackingRival(out string attackerName, out float metersBehind, out float sideSign)
        {
            attackerName = "";
            metersBehind = 99f;
            sideSign = 0f;
            if (_playerBike == null || State != BikeRunState.Racing) return false;

            float pDist = _playerBike.DistanceAlongTrack;
            float pLat = _playerBike.LateralOffset;
            BikeRunRivalAI closest = null;
            float bestGap = 12.5f;

            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.IsEliminated || r.IsKnockedOut) continue;
                float behind = pDist - r.DistanceAlongTrack; // >0 means behind player
                if (behind >= 0.8f && behind < bestGap && r.CurrentSpeed >= _playerBike.currentSpeed - 0.8f)
                {
                    bestGap = behind;
                    closest = r;
                }
            }

            if (closest != null)
            {
                attackerName = closest.isBossRival
                    ? (BikeRunLocalization.IsVietnamese ? $"TRÙM {closest.rivalName}" : $"BOSS {closest.rivalName}")
                    : closest.rivalName;
                metersBehind = bestGap;
                sideSign = Mathf.Sign(closest.LateralOffset - pLat);
                return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        public void SetPaused(bool paused)
        {
            if (paused && (State == BikeRunState.Countdown || State == BikeRunState.Racing))
            {
                IsPaused = true;
                _hitStopTimer = 0f;
                Time.timeScale = 0f;
            }
            else
            {
                IsPaused = false;
                Time.timeScale = (State == BikeRunState.Racing && BikeRunTutorialDirector.IsTutorialSlowMoActive) ? 0.46f : 1f;
            }
        }

        private void TriggerHitStop(float realDuration = 0.07f)
        {
            if (!BikeRunSettings.CameraShakeEnabled || IsPaused) return;
            _hitStopTimer = Mathf.Max(_hitStopTimer, realDuration);
            Time.timeScale = 0.28f;
        }

        private void CheckBountyProgress(BountyContractKind kind, int amount = 1)
        {
            int payout = BikeRunScenarioDirector.RecordBountyEvent(kind, amount);
            if (payout > 0)
            {
                _raceBountyCoins += payout;
                if (_audio != null) _audio.PlayVictory();
                if (ui != null)
                    ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"HOÀN THÀNH NHIỆM VỤ! +{payout} XU & +1 BV!" : $"BOUNTY COMPLETE! +{payout} COINS & +1 BP!", new Color(1.00f, 0.84f, 0.16f));
            }
        }

        private void Update()
        {
            if (IsPaused)
            {
                if (Time.timeScale != 0f) Time.timeScale = 0f;
                if (_audio != null) _audio.UpdateWindAndRolling(0f, false, false, false);
                return;
            }

            if (State == BikeRunState.Racing)
                BikeRunTutorialDirector.TickDuringRace(this, _playerBike, Time.unscaledDeltaTime);
            else if (State == BikeRunState.Home)
                BikeRunTutorialDirector.TickLobbyTimer(Time.unscaledDeltaTime);

            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= Time.unscaledDeltaTime;
                if (_hitStopTimer <= 0f)
                    Time.timeScale = BikeRunTutorialDirector.IsTutorialSlowMoActive ? 0.25f : 1f;
            }
            else if (State == BikeRunState.Racing)
            {
                float targetScale = BikeRunTutorialDirector.IsTutorialSlowMoActive ? 0.25f : 1f;
                if (Mathf.Abs(Time.timeScale - targetScale) > 0.01f)
                    Time.timeScale = targetScale;
            }
            else if (Time.timeScale != 1f)
            {
                Time.timeScale = 1f;
            }

            float dt = Time.deltaTime;
            if (_whooshCooldown > 0f) _whooshCooldown -= dt;

            if (_audio != null && _playerBike != null)
            {
                _audio.UpdateWindAndRolling(_playerBike.currentSpeed, State == BikeRunState.Racing, _playerBike.IsBoosting, _playerBike.isDrafting);
            }

            if (State == BikeRunState.Countdown)
            {
                _countdownTimer -= dt;
                int sec = Mathf.CeilToInt(_countdownTimer);
                if (sec != _lastCountdownSec && sec > 0)
                {
                    _lastCountdownSec = sec;
                    if (_audio != null) _audio.PlayCountdown(isGo: false);
                    if (ui != null) ui.ShowCountdownText(sec.ToString());
                }
                if (ui != null) ui.UpdateRacingHud();

                if (_countdownTimer <= 0f)
                {
                    StartRaceNow();
                }
            }
            else if (State == BikeRunState.Racing)
            {
                _raceTimer += dt;
                UpdatePelotonInteractions(dt);
                UpdateRivalProjectileAttacks(dt);
                UpdateModeMechanics(dt);
                if (State != BikeRunState.Racing) return;

                if (ui != null) ui.UpdateRacingHud();

                if (_playerBike != null && trackGenerator != null)
                {
                    if (_overdriveStormTimer > 0f)
                    {
                        _overdriveStormTimer = Mathf.Max(0f, _overdriveStormTimer - dt);
                        if (_playerBike.currentSpeed > 11.5f)
                            _playerBike.AddNitro(12.5f * dt);
                    }

                    bool isElimMode = CurrentLevelData.Mode == RaceStageMode.Elimination;

                    // MID-RACE CLIMAX EVENT (at 44% track progress on standard modes, or when <= 5 racers remain in Finishless Elimination!)
                    bool triggerClimax = isElimMode
                        ? (!_midRaceClimaxTriggered && ComputeActiveRacersCount() <= 5 && _raceTimer >= 14f)
                        : (!_midRaceClimaxTriggered && PlayerProgress >= 0.44f && PlayerProgress < 0.72f);

                    if (triggerClimax)
                    {
                        _midRaceClimaxTriggered = true;
                        if (CurrentLevelData.LevelNumber % 2 == 0)
                        {
                            trackGenerator.SpawnMidRaceGoldAirDrop(_playerBike.DistanceAlongTrack + 56f, _playerBike.LateralOffset);
                            if (_audio != null) _audio.PlayCheckpoint();
                            if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("TIẾP TẾ VÀNG PHÍA TRƯỚC! X3 XU!", "GOLD AIR-DROP AHEAD! 3X COINS!"), new Color(1.00f, 0.82f, 0.14f));
                        }
                        else
                        {
                            _overdriveStormTimer = 9.0f;
                            if (_audio != null) _audio.PlayNitro();
                            if (bikeCamera != null) bikeCamera.AddShake(0.20f, 0.28f);
                            if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("BÃO ĐIỆN TỪ! SẠC NITRO LIÊN TỤC!", "OVERDRIVE STORM! AUTO NITRO CHARGE!"), new Color(0.16f, 0.94f, 1.00f));
                        }
                    }

                    float rem = trackGenerator.FinishDistance - _playerBike.DistanceAlongTrack;
                    if (!isElimMode)
                    {
                        if (!_finalSprintTriggered && rem <= 155f)
                        {
                            _finalSprintTriggered = true;
                            for (int i = 0; i < _rivals.Count; i++) _rivals[i].SetFinalSprint(true);
                            int sprintModLv = BikeRunProgression.GetActiveModLevel(TacticalModType.FinalSprintJet);
                            if (sprintModLv > 0)
                            {
                                float sprintNos = 25f + sprintModLv * 10f;
                                _playerBike.AddNitro(sprintNos);
                            }
                            if (_audio != null) _audio.PlayCheckpoint();
                            if (ui != null)
                                ui.ShowCallout(sprintModLv > 0
                                    ? BikeRunLocalization.Tr("NƯỚC RÚT 150M! PHẢN LỰC +NITRO!", "FINAL 150M! SPRINT JET +NITRO!")
                                    : BikeRunLocalization.Tr("NƯỚC RÚT 150M CUỐI!", "FINAL 150M SPRINT!"), new Color(1.0f, 0.36f, 0.16f));
                        }

                        if (rem <= 0f)
                        {
                            CompleteRace(forcedFailReason: null);
                        }
                    }
                    else if (rem <= 28f && ComputeActiveRacersCount() > 1)
                    {
                        // Defensive highway-end guard: settle any remaining elimination waves before reaching end of 2,550m road!
                        while (State == BikeRunState.Racing && ComputeActiveRacersCount() > 1)
                            EliminateLastPlaceRacer();
                    }
                }
            }
        }

        private void UpdateModeMechanics(float dt)
        {
            // MODE 2: FINISHLESS ELIMINATION SURVIVAL — knock out last place wave by wave until ONLY 1 SURVIVOR REMAINS!
            if (CurrentLevelData.Mode == RaceStageMode.Elimination)
            {
                int activeCount = ComputeActiveRacersCount();
                if (activeCount > 1)
                {
                    _elimTimer -= dt;
                    if (_elimTimer <= 0f)
                    {
                        EliminateLastPlaceRacer();
                    }
                }
            }
            // MODE 3: TURBO BLITZ — beat the countdown clock using Speed Gates & Sky Rings!
            else if (CurrentLevelData.Mode == RaceStageMode.TurboBlitz)
            {
                _blitzTimeLeft -= dt;
                if (_blitzTimeLeft <= 0f)
                {
                    _blitzTimeLeft = 0f;
                    CompleteRace(forcedFailReason: BikeRunLocalization.Tr(
                        "HẾT GIỜ! Hãy bay qua Cổng Turbo & Vòng Vàng để cộng giây!",
                        "TIME'S UP! Fly through Turbo Gates & Sky Rings for bonus seconds!"));
                }
            }
        }

        private void EliminateLastPlaceRacer()
        {
            if (_playerBike == null) return;
            float worstDist = _playerBike.DistanceAlongTrack;
            BikeRunRivalAI worstRival = null;

            for (int i = 0; i < _rivals.Count; i++)
            {
                if (_rivals[i].IsEliminated) continue;
                if (_rivals[i].DistanceAlongTrack < worstDist)
                {
                    worstDist = _rivals[i].DistanceAlongTrack;
                    worstRival = _rivals[i];
                }
            }

            if (worstRival != null)
            {
                worstRival.EliminateFromRace();
                if (_audio != null) _audio.PlayTakedown();

                int remaining = ComputeActiveRacersCount();
                if (remaining <= 1)
                {
                    // ALL 7 RIVALS ELIMINATED — PLAYER IS THE SOLE SURVIVOR & WINS IMMEDIATELY!
                    _elimTimer = 0f;
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.Tr("SỐNG SÓT CUỐI CÙNG! CHIẾN THẮNG!", "LAST RIDER STANDING! VICTORY!"),
                            new Color(1.00f, 0.84f, 0.16f));
                    CompleteRace(forcedFailReason: null);
                    return;
                }

                if (remaining == 2)
                {
                    // FINAL 1v1 SHOWDOWN against the last surviving rival!
                    _elimTimer = 7.8f;
                    _finalSprintTriggered = true;
                    for (int i = 0; i < _rivals.Count; i++)
                        if (!_rivals[i].IsEliminated) _rivals[i].SetFinalSprint(true);

                    int sprintModLv = BikeRunProgression.GetActiveModLevel(TacticalModType.FinalSprintJet);
                    if (sprintModLv > 0)
                        _playerBike.AddNitro(25f + sprintModLv * 10f);

                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.IsVietnamese
                            ? $"LOẠI {worstRival.rivalName} • CHUNG KẾT 1 ĐẤU 1!"
                            : $"{worstRival.rivalName} OUT • FINAL 1v1 DUEL!",
                            new Color(1.00f, 0.80f, 0.14f));
                }
                else
                {
                    _elimTimer = 7.2f;
                    if (ui != null)
                        ui.ShowCallout(BikeRunLocalization.IsVietnamese
                            ? $"LOẠI {worstRival.rivalName}! CÒN {remaining} TAY ĐUA!"
                            : $"{worstRival.rivalName} ELIMINATED! {remaining} LEFT!",
                            new Color(1.0f, 0.36f, 0.18f));
                }
            }
            else
            {
                // Player was in last place when the elimination buzzer rang!
                if (_audio != null) _audio.PlayHazardHit();
                CompleteRace(forcedFailReason: BikeRunLocalization.Tr(
                    "BỊ LOẠI VÌ ĐỨNG CUỐI BẢNG! Hãy trụ lại cuối cùng để chiến thắng!",
                    "ELIMINATED IN LAST PLACE! Outlast all rivals to win!"));
            }
        }

        /// <summary>
        /// Drives all live pack excitement: Slipstream Drafting, Wheel-to-Wheel Takedowns & Overtake Rank Flashes!
        /// </summary>
        private void UpdatePelotonInteractions(float dt)
        {
            if (_playerBike == null) return;

            float pDist = _playerBike.DistanceAlongTrack;
            float pLat = _playerBike.LateralOffset;
            bool foundDraftTarget = false;

            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.IsEliminated) continue;
                float distAhead = r.DistanceAlongTrack - pDist;
                float latDiff = r.LateralOffset - pLat;

                // 1. SLIPSTREAM DRAFTING (extended range when Draft Turbine Mod Chip is equipped!)
                float maxDraftDist = BikeRunProgression.GetActiveModLevel(TacticalModType.DraftTurbine) > 0 ? 22.5f : 16.5f;
                if (!r.IsKnockedOut && distAhead >= 2.5f && distAhead <= maxDraftDist && Mathf.Abs(latDiff) <= 2.35f)
                {
                    foundDraftTarget = true;
                }

                // 2. EARNED WHEEL-TO-WHEEL COMBAT: Active Shoulder-Slam / Nitro / Titanium Bumper vs Rival Counter-Shove!
                bool isBulldozer = BikeRunProgression.CurrentBike.Perk == BikePerkType.Bulldozer;
                bool hasTitaniumBumper = BikeRunProgression.GetActiveModLevel(TacticalModType.TitaniumBumper) > 0;
                float tdLatRange = isBulldozer ? 2.25f : 1.68f;
                if (r.CanBeTakedownBumped() && Mathf.Abs(distAhead) < 2.25f && Mathf.Abs(latDiff) < tdLatRange && _playerBike.isGrounded)
                {
                    bool activelySteeringIntoRival = Mathf.Abs(_playerBike.SteerInput) > 0.38f && (_playerBike.SteerInput * latDiff > 0f);
                    bool playerDominates = _playerBike.IsBoosting
                        || _playerBike.HasShield
                        || isBulldozer
                        || (hasTitaniumBumper && !r.isBossRival)
                        || activelySteeringIntoRival
                        || _playerBike.currentSpeed >= r.CurrentSpeed + 2.4f;

                    float pushSign = latDiff >= 0f ? 1f : -1f;
                    float midas = BikeRunProgression.GetMidasCoinMultiplier();
                    if (playerDominates)
                    {
                        int bossBrkLv = BikeRunProgression.GetActiveModLevel(TacticalModType.BossBreaker);
                        int bossArmorDmg = (bossBrkLv >= 3 && _playerBike.IsBoosting) ? 2 : 1;
                        bool bossWrecked = r.ApplyTakedown(pushSign, bossArmorDmg);
                        _playerBike.NotifyTakedown();
                        CheckBountyProgress(BountyContractKind.TakedownRivals);

                        if (r.isBossRival)
                        {
                            float bossLootMult = bossBrkLv > 0 ? (1.20f + bossBrkLv * 0.20f) : 1.0f;
                            int reward = Mathf.RoundToInt((bossWrecked ? 60 : 28) * midas * bossLootMult);
                            _racePickedCoins += reward;
                            if (bossWrecked) TriggerHitStop(0.085f);
                            if (bikeCamera != null) bikeCamera.AddShake(bossWrecked ? 0.42f : 0.30f, 0.32f);
                            if (ui != null)
                                ui.ShowCallout(bossWrecked
                                    ? (BikeRunLocalization.IsVietnamese ? $"PHÁ VỠ GIÁP TRÙM!! +{reward} XU!" : $"BOSS ARMOR SHATTERED!! +{reward} COINS!")
                                    : (BikeRunLocalization.IsVietnamese ? $"ĐÁNH TRÙM! GIÁP CÒN {r.BossHp}/{r.BossMaxHp}!" : $"BOSS HIT! ARMOR {r.BossHp}/{r.BossMaxHp}!"),
                                    new Color(1.0f, 0.82f, 0.14f));
                        }
                        else if (r.isWantedNemesis && !r.nemesisBountyClaimed)
                        {
                            r.nemesisBountyClaimed = true;
                            int bounty = Mathf.RoundToInt((45 + CurrentLevelData.ChapterNumber * 10) * midas);
                            _racePickedCoins += bounty;
                            bool isReplayStage = BikeRunProgression.GetStageStars(CurrentLevelData.LevelNumber) > 0;
                            bool gotBp = !isReplayStage || UnityEngine.Random.value < 0.35f;
                            if (gotBp) _racePickedBlueprints += 1;
                            BikeRunScenarioDirector.GrudgeRivalName = "";
                            TriggerHitStop(0.075f);
                            CheckBountyProgress(BountyContractKind.HuntWantedNemesis);
                            if (bikeCamera != null) bikeCamera.AddShake(0.38f, 0.30f);
                            if (ui != null)
                                ui.ShowCallout(gotBp
                                    ? (BikeRunLocalization.IsVietnamese ? $"HẠ KẺ TRUY NÃ! +{bounty} XU & +1 BV!" : $"WANTED RIVAL WRECKED! +{bounty} COINS & +1 BP!")
                                    : (BikeRunLocalization.IsVietnamese ? $"HẠ KẺ TRUY NÃ! +{bounty} XU!" : $"WANTED RIVAL WRECKED! +{bounty} COINS!"),
                                    new Color(1.00f, 0.84f, 0.16f));
                        }
                        else if (r.IsChargingSlam)
                        {
                            int reward = Mathf.RoundToInt((isBulldozer ? 22 : 16) * midas);
                            _racePickedCoins += reward;
                            if (ui != null)
                                ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"PHẢN ĐÒN HÚC! +{reward} XU" : $"COUNTER-SLAM! +{reward} COINS", new Color(0.16f, 0.96f, 0.55f));
                        }
                        else
                        {
                            _racePickedCoins += Mathf.RoundToInt((isBulldozer ? 15 : 10) * midas);
                        }
                    }
                    else
                    {
                        // Rival fights back! Remember them as next race's Grudge Nemesis!
                        BikeRunScenarioDirector.GrudgeRivalName = r.rivalName;
                        r.ApplyTakedown(pushSign);
                        _playerBike.ApplyRivalShove(-pushSign);
                        if (_audio != null) _audio.PlayHazardHit();
                        if (bikeCamera != null) bikeCamera.AddShake(0.24f, 0.22f);
                        if (BikeRunVfxManager.Instance != null)
                            BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(_playerBike.transform.position + Vector3.up * 0.5f, new Color(1.0f, 0.32f, 0.14f));
                        if (ui != null)
                            ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"BỊ {r.rivalName} ÉP XE! ĐÁNH LÁI HOẶC BẬT NITRO!" : $"SHOVED BY {r.rivalName}! SWERVE OR FIRE NITRO!", new Color(1.0f, 0.32f, 0.20f));
                    }
                }
            }

            _playerBike.SetDraftingState(foundDraftTarget, dt);

            // 3. OVERTAKE & PASSED-BY-RIVAL RANK FLASHES!
            int curRank = ComputePlayerRank();
            if (curRank < _lastPlayerRank)
            {
                _playerBike.NotifyOvertake();
                if (_whooshCooldown <= 0f)
                {
                    _whooshCooldown = 0.55f;
                    if (_audio != null) _audio.PlayWhoosh(1.12f);
                }
                if (ui != null)
                {
                    string msg = curRank == 1
                        ? BikeRunLocalization.Tr("DẪN ĐẦU HẠNG 1! GIỮ VỮNG NGÔI ĐẦU!", "1ST PLACE LEAD! HOLD THE FRONT!")
                        : (BikeRunLocalization.IsVietnamese ? $"VƯỢT MẶT! LÊN {FormatOrdinal(curRank)}!" : $"OVERTAKE! UP TO {FormatOrdinal(curRank)}!");
                    ui.ShowCallout(msg, curRank == 1 ? new Color(1.0f, 0.80f, 0.14f) : new Color(0.14f, 0.90f, 0.52f));
                }
            }
            else if (curRank > _lastPlayerRank && _raceTimer > 2.5f)
            {
                if (_whooshCooldown <= 0f)
                {
                    _whooshCooldown = 0.65f;
                    if (_audio != null) _audio.PlayWhoosh(0.92f);
                }
                if (ui != null)
                    ui.ShowCallout(BikeRunLocalization.IsVietnamese ? $"BỊ VƯỢT QUA! RƠI XUỐNG {FormatOrdinal(curRank)}!" : $"PASSED! DROPPED TO {FormatOrdinal(curRank)}!", new Color(1.0f, 0.34f, 0.22f));
            }
            _lastPlayerRank = curRank;
        }

        private void StartRaceNow()
        {
            State = BikeRunState.Racing;
            int launchGrade = 0;
            if (_playerBike != null)
            {
                _playerBike.controlsEnabled = true;
                launchGrade = _playerBike.EvaluateCountdownLaunch();
            }

            for (int i = 0; i < _rivals.Count; i++)
                _rivals[i].StartRacing();

            if (_audio != null) _audio.PlayCountdown(isGo: true);

            if (launchGrade == 2)
            {
                if (_audio != null) _audio.PlayNitro();
                if (bikeCamera != null) bikeCamera.AddShake(0.28f, 0.30f);
                if (BikeRunVfxManager.Instance != null && _playerBike != null)
                    BikeRunVfxManager.Instance.SpawnNitroSonicBoom(_playerBike.transform.position + Vector3.up * 0.5f, _playerBike.BikeFlatForward, new Color(0.18f, 0.98f, 0.52f));
                CheckBountyProgress(BountyContractKind.RocketStarts);
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("ĐỀ-PA TÊN LỬA!! +45% NITRO!", "ROCKET START!! +45% NITRO!"), new Color(0.20f, 0.98f, 0.52f));
            }
            else if (launchGrade == 1)
            {
                if (_audio != null) _audio.PlayHazardHit();
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("QUÁ TUA MÁY! TRƯỢT BÁNH!", "OVER-REV! WHEELSPIN!"), new Color(1.00f, 0.56f, 0.18f));
            }
            else
            {
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("XUẤT PHÁT!", "GO!"), new Color(0.10f, 0.88f, 0.45f));
            }
        }

        private void CompleteRace(string forcedFailReason)
        {
            Time.timeScale = 1f;
            _hitStopTimer = 0f;
            BikeRunTutorialDirector.NotifyRaceCompleted();
            State = BikeRunState.Finished;
            if (_playerBike != null)
            {
                _playerBike.controlsEnabled = false;
                _playerBike.countdownRevEnabled = false;
            }
            for (int i = 0; i < _rivals.Count; i++) _rivals[i].StopRacing();

            bool isElimMode = CurrentLevelData.Mode == RaceStageMode.Elimination;
            bool forcedFailed = !string.IsNullOrEmpty(forcedFailReason);
            if (!forcedFailed && trackGenerator != null)
            {
                if (isElimMode && _playerBike != null)
                    trackGenerator.TriggerFinishCelebrationAt(_playerBike.transform.position, _playerBike.BikeFlatForward);
                else
                    trackGenerator.TriggerFinishCelebration();
            }
            if (_audio != null)
            {
                if (forcedFailed) _audio.PlayHazardHit();
                else _audio.PlayVictory();
            }
            if (bikeCamera != null) bikeCamera.mode = BikeRunCameraMode.FinishOrbit;

            int rank = ComputePlayerRank();
            bool cleared = !forcedFailed && (isElimMode
                ? (rank == 1 && ComputeActiveRacersCount() <= 1)
                : (CurrentLevelData.IsBossStage ? (rank == 1) : (rank <= 3)));

            // 3-Star Stage Mastery Check tuned per Mode!
            int stars = 0;
            if (cleared)
            {
                if (isElimMode)
                {
                    // Finishless Elimination: 1★ = Sole Survivor, 2★ = 2+ Takedowns, 3★ = 4+ Takedowns!
                    stars = 1;
                    if (_playerBike.takedownCount >= 2) stars = 2;
                    if (_playerBike.takedownCount >= 4) stars = 3;
                }
                else
                {
                    stars = 1;
                    if (rank == 1)
                    {
                        stars = 2;
                        bool challengeMet = false;
                        switch (CurrentLevelData.Mode)
                        {
                            case RaceStageMode.PackRush:   challengeMet = _playerBike.maxComboReached >= BikeRunProgression.GetFeverComboThreshold(); break;
                            case RaceStageMode.TurboBlitz: challengeMet = _playerBike.skyRingsPassed >= 3; break;
                            case RaceStageMode.BossDuel:   challengeMet = _playerBike.takedownCount >= 1; break;
                        }
                        if (challengeMet) stars = 3;
                    }
                }
            }

            int prevStars = BikeRunProgression.GetStageStars(CurrentLevelData.LevelNumber);
            bool isFirstClear = prevStars == 0;
            bool isFirstThreeStar = (stars == 3 && prevStars < 3);

            int finishBlueprints = 0;
            if (cleared)
            {
                if (CurrentLevelData.IsBossStage)
                    finishBlueprints += isFirstClear ? 3 : 1;
                else if (rank == 1 && isFirstClear)
                    finishBlueprints += 1;

                if (isFirstThreeStar)
                    finishBlueprints += 1;
            }
            int totalBlueprintsEarned = _racePickedBlueprints + finishBlueprints;
            if (totalBlueprintsEarned > 0)
                BikeRunProgression.Blueprints += totalBlueprintsEarned;

            float rankMult = forcedFailed ? 0.28f : (rank == 1 ? 1.25f : (rank == 2 ? 1.00f : (rank == 3 ? 0.80f : 0.35f)));
            float replayMult = (!isFirstClear && cleared) ? 0.65f : 1.00f;
            float incomeMult = BikeRunProgression.GetIncomeMultiplier();
            int starMasteryBonus = isFirstThreeStar ? (40 + CurrentLevelData.ChapterNumber * 15) : 0;
            int styleCoinsCap = 35 + CurrentLevelData.ChapterNumber * 8;
            int bonusCoins = Mathf.Min(styleCoinsCap, Mathf.RoundToInt(_playerBike.raceBonusPoints * 0.03f)) + starMasteryBonus;
            int rawCoins = Mathf.RoundToInt((CurrentLevelData.BaseFinishReward * rankMult * replayMult + _racePickedCoins + bonusCoins) * incomeMult);

            BikeRunProgression.Coins += rawCoins;
            if (cleared)
                BikeRunProgression.MarkLevelCompleted(CurrentLevelData.LevelNumber, stars);
            else if (_rivals.Count > 0)
            {
                BikeRunRivalAI leader = _rivals[0];
                for (int i = 1; i < _rivals.Count; i++)
                    if (!_rivals[i].IsEliminated && _rivals[i].DistanceAlongTrack > leader.DistanceAlongTrack)
                        leader = _rivals[i];
                if (!leader.isBossRival)
                    BikeRunScenarioDirector.GrudgeRivalName = leader.rivalName;
            }

            int trophiesEarned = BikeRunScenarioDirector.AwardRaceTrophies(rank, cleared, CurrentLevelData.IsBossStage, _playerBike.takedownCount);
            BikeRunScenarioDirector.AdvanceVictoryChest(cleared, CurrentLevelData.IsBossStage);

            int curPR = BikeRunProgression.GetCurrentBikePR();

            _lastResult = new RaceResultData
            {
                LevelNumber = CurrentLevelData.LevelNumber,
                ChapterNumber = CurrentLevelData.ChapterNumber,
                StageInChapter = CurrentLevelData.StageInChapter,
                IsBossStage = CurrentLevelData.IsBossStage,
                BossName = CurrentLevelData.BossName,
                ModeLabel = CurrentLevelData.ModeLabel,
                FailReason = forcedFailReason ?? "",
                Rank = rank,
                TotalRacers = _rivals.Count + 1,
                StarsEarned = stars,
                ClearedStage = cleared,
                RecommendUpgrade = !cleared || curPR < CurrentLevelData.RecommendedPR,
                PlayerPR = curPR,
                RecommendedPR = CurrentLevelData.RecommendedPR,
                ElapsedTime = _raceTimer,
                Takedowns = _playerBike.takedownCount,
                NearMisses = _playerBike.nearMissCount,
                MaxCombo = _playerBike.maxComboReached,
                SkyRingsPassed = _playerBike.skyRingsPassed,
                BonusScore = _playerBike.raceBonusPoints,
                PickedCoins = _racePickedCoins,
                TotalCoinsEarned = rawCoins,
                BlueprintsEarned = totalBlueprintsEarned,
                TrophiesEarned = trophiesEarned,
                BountyCoinsEarned = _raceBountyCoins,
                DoubledWithAd = false
            };

            if (ui != null) ui.ShowResultPanel(_lastResult);
        }

        private void EnsurePlayerBike()
        {
            if (_playerBike != null) return;
            if (bicyclePrefab == null)
            {
                Debug.LogError("[BikeRunGameManager] bicyclePrefab is not assigned!");
                return;
            }

            GameObject go = Instantiate(bicyclePrefab, new Vector3(0f, 0.78f, 0f), Quaternion.identity);
            go.name = "Player_Bicycle";
            _playerBike = go.AddComponent<BikeRunBikeController>();
            _playerBike.SetTrack(trackGenerator);
            MountPlayerRider();

            _playerBike.OnCleanLanding += () =>
            {
                if (_audio != null) _audio.PlayLanding();
                if (bikeCamera != null) bikeCamera.AddShake(0.14f, 0.16f);
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("TIẾP ĐẤT MƯỢT! +NITRO", "CLEAN LANDING! +NITRO"), new Color(0.16f, 0.88f, 0.98f));
            };

            _playerBike.OnBoostActivated += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayWhoosh(1.25f);
                if (bikeCamera != null) bikeCamera.AddShake(0.12f, 0.18f);
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("ĐỆM TĂNG TỐC!", "TURBO PAD!"), new Color(0.12f, 0.84f, 1.0f));
            };

            _playerBike.OnNitroActivated += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayNitro();
                bool isShockwave = _playerBike.IsShockwaveNitro;
                if (bikeCamera != null) bikeCamera.AddShake(isShockwave ? 0.34f : 0.24f, isShockwave ? 0.40f : 0.34f);
                Color boomCol = isShockwave ? new Color(0.88f, 0.28f, 1.00f) : new Color(0.10f, 0.92f, 1.0f);
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnNitroSonicBoom(_playerBike.transform.position + Vector3.up * 0.5f, _playerBike.BikeFlatForward, boomCol);

                if (isShockwave)
                {
                    // Asphalt Shockwave blast knocks aside any nearby rivals within 7.5m!
                    float pDist = _playerBike.DistanceAlongTrack;
                    float pLat = _playerBike.LateralOffset;
                    int bossBrkLv = BikeRunProgression.GetActiveModLevel(TacticalModType.BossBreaker);
                    for (int i = 0; i < _rivals.Count; i++)
                    {
                        var r = _rivals[i];
                        if (r == null || r.IsEliminated || r.IsKnockedOut) continue;
                        float gap = r.DistanceAlongTrack - pDist;
                        if (gap >= -2.5f && gap <= 7.5f && Mathf.Abs(r.LateralOffset - pLat) <= 4.6f)
                        {
                            float pushSign = (r.LateralOffset >= pLat) ? 1f : -1f;
                            if (r.ApplyTakedown(pushSign, bossBrkLv >= 3 ? 2 : 1))
                            {
                                _playerBike.NotifyTakedown();
                                CheckBountyProgress(BountyContractKind.TakedownRivals);
                            }
                        }
                    }
                    if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("SÓNG XUNG KÍCH SHOCKWAVE!!", "SHOCKWAVE NITRO!!"), new Color(0.92f, 0.36f, 1.00f));
                }
                else
                {
                    if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("BÙNG NỔ NITRO!", "NITRO OVERDRIVE!"), new Color(0.10f, 0.92f, 1.0f));
                }
            };

            _playerBike.OnFeverActivated += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayVictory();
                if (bikeCamera != null) bikeCamera.AddShake(0.32f, 0.42f);
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnNitroSonicBoom(_playerBike.transform.position + Vector3.up * 0.5f, _playerBike.BikeFlatForward, new Color(1.0f, 0.82f, 0.12f));
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("CUỒNG NHIỆT FEVER!! X2 XU!", "HYPER FEVER!! 2X COINS!"), new Color(1.0f, 0.80f, 0.10f));
            };

            _playerBike.OnNearMiss += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayWhoosh(1.38f);
                CheckBountyProgress(BountyContractKind.NearMissPillars);
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("LÁCH SÁT! +NITRO", "NEAR MISS! +NITRO"), new Color(1.0f, 0.82f, 0.18f));
            };

            _playerBike.OnAeroWhip += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayWhoosh(1.30f);
                CheckBountyProgress(BountyContractKind.AeroWhipJumps);
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("QUẪY ĐUÔI TRÊN KHÔNG! +120 +NITRO", "AERO WHIP! +120 +NITRO"), new Color(0.24f, 0.96f, 1.00f));
            };

            _playerBike.OnTakedown += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayTakedown();
                if (bikeCamera != null) bikeCamera.AddShake(0.32f, 0.28f);
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(_playerBike.transform.position + Vector3.up * 0.5f, new Color(1.0f, 0.42f, 0.12f));
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("HẠ GỤC ĐỐI THỦ! +150", "TAKEDOWN! +150"), new Color(1.0f, 0.42f, 0.14f));
            };

            _playerBike.OnObstacleSmash += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayTakedown();
                if (bikeCamera != null) bikeCamera.AddShake(0.22f, 0.22f);
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(_playerBike.transform.position + _playerBike.BikeFlatForward * 1.4f + Vector3.up * 0.5f, new Color(0.16f, 0.92f, 1.0f));
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("PHÁ VỠ CHƯỚNG NGẠI!", "BARRIER SMASH!"), new Color(0.16f, 0.92f, 1.0f));
            };

            _playerBike.OnObstacleHit += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayHazardHit();
                if (bikeCamera != null) bikeCamera.AddShake(0.30f, 0.26f);
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("VA TRÚNG RÀO CHẮN!", "BARRIER HIT!"), new Color(0.98f, 0.34f, 0.26f));
            };

            _playerBike.OnPillarHit += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayHazardHit();
                if (bikeCamera != null) bikeCamera.AddShake(0.40f, 0.34f);
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("ĐÂM TRÚNG CỘT TRỤ!", "PILLAR IMPACT!"), new Color(1.00f, 0.28f, 0.18f));
            };

            _playerBike.OnHazardHit += () =>
            {
                if (State != BikeRunState.Racing) return;
                if (_audio != null) _audio.PlayHazardHit();
                if (ui != null) ui.ShowCallout(BikeRunLocalization.Tr("GIẢM TỐC ĐỘ!", "SPEED DROP!"), new Color(0.88f, 0.54f, 0.22f));
            };
        }

        private void EnsureRivals()
        {
            if (_rivals.Count > 0 || bicyclePrefab == null) return;

            for (int i = 0; i < RivalLanes.Length; i++)
            {
                GameObject go = Instantiate(bicyclePrefab, new Vector3(RivalLanes[i], 0.78f, RivalStartOffsets[i]), Quaternion.identity);
                go.name = $"Rival_Bike_{i + 1}_{RivalNames[i]}";
                var ai = go.AddComponent<BikeRunRivalAI>();
                ai.Initialize(trackGenerator, _playerBike, RivalColors[i], RivalLanes[i], 11.4f, RivalNames[i], RivalPackBiases[i]);

                if (riderPrefabs != null && riderPrefabs.Length > 0)
                {
                    GameObject rivalRiderPrefab = riderPrefabs.Length > 1 && riderPrefabs[1] != null ? riderPrefabs[1] : riderPrefabs[0];
                    if (rivalRiderPrefab != null)
                    {
                        var rivalIk = go.AddComponent<BikeRunRiderIK>();
                        if (hasBakedBikeSockets)
                            rivalIk.SetBakedSockets(bakedSaddleLocal, bakedLeftGripPivot, bakedRightGripPivot);
                        rivalIk.MountRider(rivalRiderPrefab, go.transform, RivalColors[i]);
                    }
                }
                _rivals.Add(ai);
            }
        }

        private void ApplyLightingMood(BikeRunLevelData data)
        {
            Vector3 sunDir = new Vector3(0.35f, 0.42f, 0.84f);
            if (mainSunLight != null)
            {
                mainSunLight.color = data.SunColor;
                mainSunLight.intensity = data.SunIntensity;
                mainSunLight.transform.rotation = Quaternion.Euler(data.SunEuler);
                sunDir = -mainSunLight.transform.forward;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = data.AmbientSkyColor;
            RenderSettings.ambientEquatorColor = data.AmbientEquatorColor;
            RenderSettings.ambientGroundColor = data.AmbientEquatorColor * 0.65f;
            RenderSettings.fogColor = data.FogColor;
            RenderSettings.fogStartDistance = 160f;
            RenderSettings.fogEndDistance = 460f;

            // Select Atmospheric Skybox (Twilight/Cosmic Custom Sky for Haunted & Lunar, or Real 2K Photographic HDRI Skybox!)
            bool useCustomAtmosphericSky = (data.Biome == BikeRunBiome.HauntedGraveyardHollow || data.Biome == BikeRunBiome.LunarSpaceStation);
            Material activeHdriSky = null;
            Cubemap activeCube = null;
            if (data.Biome == BikeRunBiome.DesertCanyonRally || data.Biome == BikeRunBiome.GoldenRooftopSkypark
                || data.Biome == BikeRunBiome.IndustrialFoundryDock || data.Biome == BikeRunBiome.CarnivalCoasterPark)
            {
                activeHdriSky = hdriSkyGoldenSunset != null ? hdriSkyGoldenSunset : hdriSkySunnyBlue;
                activeCube = hdriCubeGoldenSunset != null ? hdriCubeGoldenSunset : hdriCubeSunnyBlue;
            }
            else if (data.Biome == BikeRunBiome.SnowyAlpinePeak || data.Biome == BikeRunBiome.MountainPineForest
                || data.Biome == BikeRunBiome.MedievalCastleKingdom || useCustomAtmosphericSky)
            {
                activeHdriSky = hdriSkyClearCrisp != null ? hdriSkyClearCrisp : hdriSkySunnyBlue;
                activeCube = hdriCubeClearCrisp != null ? hdriCubeClearCrisp : hdriCubeSunnyBlue;
            }
            else
            {
                activeHdriSky = hdriSkySunnyBlue;
                activeCube = hdriCubeSunnyBlue;
            }

            if (activeCube != null)
            {
                RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = activeCube;
                RenderSettings.reflectionIntensity = 1.18f;
            }

            if (!useCustomAtmosphericSky && activeHdriSky != null)
            {
                RenderSettings.skybox = activeHdriSky;
            }
            else
            {
                if (modernSkyMaterial == null)
                {
                    Shader skySh = Shader.Find("BikeRun/ModernSky");
                    if (skySh != null) modernSkyMaterial = new Material(skySh);
                }
                if (modernSkyMaterial != null)
                {
                    modernSkyMaterial.SetColor("_ZenithColor", data.SkyZenithColor);
                    modernSkyMaterial.SetColor("_MidColor", data.SkyMidColor);
                    modernSkyMaterial.SetColor("_HorizonColor", data.SkyHorizonColor);
                    modernSkyMaterial.SetColor("_GroundColor", data.AmbientEquatorColor * 0.75f);
                    modernSkyMaterial.SetColor("_SunColor", data.SunColor);
                    modernSkyMaterial.SetVector("_SunDir", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
                    RenderSettings.skybox = modernSkyMaterial;
                }
            }
            DynamicGI.UpdateEnvironment();
        }

        private int ComputeActiveRacersCount()
        {
            int count = 1; // Player
            for (int i = 0; i < _rivals.Count; i++)
            {
                if (!_rivals[i].IsEliminated) count++;
            }
            return count;
        }

        private int ComputePlayerRank()
        {
            if (_playerBike == null) return 1;
            float pd = _playerBike.DistanceAlongTrack;
            int rank = 1;
            for (int i = 0; i < _rivals.Count; i++)
            {
                if (_rivals[i].IsEliminated) continue;
                if (_rivals[i].DistanceAlongTrack > pd) rank++;
            }
            return rank;
        }

        private float GetProgress01(float d)
        {
            if (trackGenerator == null || trackGenerator.FinishDistance <= 1f) return 0f;
            return Mathf.Clamp01(d / trackGenerator.FinishDistance);
        }

        public static string FormatOrdinal(int rank)
        {
            if (BikeRunLocalization.IsVietnamese)
                return $"HẠNG {rank}";

            switch (rank)
            {
                case 1: return "1ST";
                case 2: return "2ND";
                case 3: return "3RD";
                default: return $"{rank}TH";
            }
        }
    }
}
