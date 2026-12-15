using System;
using System.Collections.Generic;
using BMXGame.AI;
using BMXGame.Bike;
using BMXGame.CameraSystem;
using BMXGame.Data;
using BMXGame.Track;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BMXGame.Managers
{
    public enum RaceState
    {
        Countdown,
        Racing,
        Finished
    }

    public class BMXRaceManager : MonoBehaviour
    {
        [Header("Track Info & Navigation")]
        public string trackTitle = "TRACK 1: SKYLINE CANYON";
        public string mainMenuSceneName = "BMX_MainMenu";
        public string nextTrackSceneName = "BMX_Sunset_Track2";
        public float rewardMultiplier = 1f;

        [Header("References")]
        public BMXBikeController playerBike;
        public BMXStuntSystem playerStunts;
        public BMXCameraFollow chaseCamera;
        public BMXAIRacer[] aiRacers;
        public Transform[] trackWaypoints;
        public BikeStatsSO[] availableBikes;

        public RaceState State { get; private set; } = RaceState.Countdown;
        public float CountdownTimer { get; private set; } = 3.2f;
        public float RaceElapsedTime { get; private set; }
        public int PlayerRank { get; private set; } = 1;
        public int TotalRacers => 1 + (aiRacers != null ? aiRacers.Length : 0);
        public float PlayerProgress { get; private set; }

        public int TotalCoins => BMXEconomySystem.Coins;
        public int CurrentBikeIndex { get; private set; }
        public int LastEarnedCoins { get; private set; }
        public int LastBaseCoins { get; private set; }
        public int LastBonusCoins { get; private set; }
        public int LastEarnedParts { get; private set; }
        public int LastEarnedRare { get; private set; }
        public int RacePickupCoins { get; private set; }
        public bool DoubleAdClaimed { get; private set; }
        public bool FinishChestClaimed { get; private set; }

        public event Action<int, int, float> OnRaceFinished; // rank, coinsEarned, elapsedTime
        public event Action<int> OnCoinsChanged;
        public event Action<string> OnPickupMessage;

        private Vector3 _playerStartPos;
        private Quaternion _playerStartRot;
        private readonly List<GameObject> _finishOrder = new List<GameObject>();
        private float[] _waypointCumDist;
        private float _totalTrackLength = 1f;
        private BMXPickupItem[] _allPickups;

        private void Awake()
        {
            if (playerBike != null)
            {
                _playerStartPos = playerBike.transform.position;
                _playerStartRot = playerBike.transform.rotation;
                if (trackWaypoints != null && trackWaypoints.Length > 0)
                    playerBike.trackWaypoints = trackWaypoints;
            }

            _allPickups = FindObjectsByType<BMXPickupItem>(FindObjectsInactive.Include);
            PrecomputeTrackLengths();
        }

        private void OnEnable()
        {
            BMXFinishLine.OnRacerCrossedFinish += HandleRacerCrossedFinish;
            BMXPickupItem.OnPickupCollected += HandlePickupCollected;
            BMXEconomySystem.OnEconomyChanged += HandleEconomyChanged;
        }

        private void OnDisable()
        {
            BMXFinishLine.OnRacerCrossedFinish -= HandleRacerCrossedFinish;
            BMXPickupItem.OnPickupCollected -= HandlePickupCollected;
            BMXEconomySystem.OnEconomyChanged -= HandleEconomyChanged;
        }

        private void Start()
        {
            ApplyActiveCareerLevelSettings();

            if (playerBike != null)
            {
                playerBike.ApplyEconomyUpgrades();
                BMXBikeVFX vfx = playerBike.GetComponent<BMXBikeVFX>();
                if (vfx != null) vfx.RefreshTierTrailColor();
            }

            OnCoinsChanged?.Invoke(BMXEconomySystem.Coins);
            StartNewRace();
        }

        private void ApplyActiveCareerLevelSettings()
        {
            BMXLevelDefinition lv = BMXLevelProgression.GetSelectedLevel();
            if (lv == null) return;
            if (SceneManager.GetActiveScene().name != lv.sceneName) return;

            trackTitle = $"LV.{lv.levelNumber:00} — {lv.levelName} ({lv.difficultyLabel})";
            rewardMultiplier = lv.rewardMultiplier;

            if (aiRacers != null)
            {
                float[] baseSpeeds = { 19.6f, 18.4f, 17.3f };
                for (int i = 0; i < aiRacers.Length; i++)
                {
                    if (aiRacers[i] != null)
                    {
                        float b = i < baseSpeeds.Length ? baseSpeeds[i] : 18f;
                        aiRacers[i].baseSpeed = Mathf.Max(14f, b + lv.aiSpeedBonus);
                    }
                }
            }
        }

        private void HandleEconomyChanged()
        {
            OnCoinsChanged?.Invoke(BMXEconomySystem.Coins);
        }

        private void HandlePickupCollected(BMXPickupItem item)
        {
            if (item == null) return;
            switch (item.pickupType)
            {
                case PickupType.Coin:
                    RacePickupCoins += item.coinAmount;
                    BMXEconomySystem.AddResources(item.coinAmount);
                    OnPickupMessage?.Invoke($"+${item.coinAmount} COIN!");
                    break;
                case PickupType.NitroBottle:
                    OnPickupMessage?.Invoke("NITRO BOOST!");
                    break;
                case PickupType.Magnet:
                    OnPickupMessage?.Invoke("COIN MAGNET (8s)!");
                    break;
                case PickupType.Shield:
                    OnPickupMessage?.Invoke("CRASH SHIELD ON!");
                    break;
            }
        }

        private void PrecomputeTrackLengths()
        {
            if (trackWaypoints == null || trackWaypoints.Length < 2) return;
            _waypointCumDist = new float[trackWaypoints.Length];
            _waypointCumDist[0] = 0f;
            float sum = 0f;
            for (int i = 1; i < trackWaypoints.Length; i++)
            {
                if (trackWaypoints[i] != null && trackWaypoints[i - 1] != null)
                {
                    sum += Vector3.Distance(trackWaypoints[i - 1].position, trackWaypoints[i].position);
                }
                _waypointCumDist[i] = sum;
            }
            _totalTrackLength = Mathf.Max(1f, sum);
        }

        public void StartNewRace()
        {
            _finishOrder.Clear();
            State = RaceState.Countdown;
            CountdownTimer = 3.2f;
            RaceElapsedTime = 0f;
            LastEarnedCoins = 0;
            LastEarnedParts = 0;
            LastEarnedRare = 0;
            RacePickupCoins = 0;
            DoubleAdClaimed = false;
            FinishChestClaimed = false;

            if (_allPickups != null)
            {
                foreach (BMXPickupItem p in _allPickups)
                {
                    if (p != null) p.ResetPickup();
                }
            }

            if (playerBike != null)
            {
                playerBike.ApplyEconomyUpgrades();
                playerBike.CanControl = false;
                playerBike.SetCheckpoint(_playerStartPos, _playerStartRot);
                playerBike.RespawnAtCheckpoint();
            }

            if (playerStunts != null) playerStunts.ResetScore();

            if (aiRacers != null)
            {
                foreach (BMXAIRacer ai in aiRacers)
                {
                    if (ai == null) continue;
                    ai.IsRacing = false;
                    ai.ResetToStart();
                }
            }

            if (chaseCamera != null) chaseCamera.SnapToTarget();
        }

        private void Update()
        {
            if (State == RaceState.Countdown)
            {
                CountdownTimer -= Time.deltaTime;
                if (CountdownTimer <= 0f)
                {
                    BeginRacing();
                }
            }
            else if (State == RaceState.Racing)
            {
                RaceElapsedTime += Time.deltaTime;
                UpdateProgressAndRank();
            }
        }

        private void BeginRacing()
        {
            State = RaceState.Racing;
            if (playerBike != null) playerBike.CanControl = true;
            if (aiRacers != null)
            {
                foreach (BMXAIRacer ai in aiRacers)
                {
                    if (ai != null) ai.IsRacing = true;
                }
            }
        }

        private void UpdateProgressAndRank()
        {
            if (playerBike == null) return;

            PlayerProgress = EstimateProgressOnTrack(playerBike.transform.position);

            int rank = 1;
            if (aiRacers != null)
            {
                foreach (BMXAIRacer ai in aiRacers)
                {
                    if (ai == null) continue;
                    if (ai.HasFinished || ai.ProgressAlongTrack > PlayerProgress)
                    {
                        rank++;
                    }
                }
            }
            PlayerRank = rank;
        }

        private float EstimateProgressOnTrack(Vector3 worldPos)
        {
            if (trackWaypoints == null || trackWaypoints.Length < 2 || _waypointCumDist == null)
                return 0f;

            float bestDistSq = float.MaxValue;
            float bestTrackDist = 0f;

            for (int i = 0; i < trackWaypoints.Length - 1; i++)
            {
                if (trackWaypoints[i] == null || trackWaypoints[i + 1] == null) continue;
                Vector3 a = trackWaypoints[i].position;
                Vector3 b = trackWaypoints[i + 1].position;
                Vector3 ab = b - a;
                float abLenSq = ab.sqrMagnitude;
                float t = abLenSq > 0.0001f ? Mathf.Clamp01(Vector3.Dot(worldPos - a, ab) / abLenSq) : 0f;
                Vector3 closest = a + ab * t;
                float dSq = (worldPos - closest).sqrMagnitude;

                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestTrackDist = _waypointCumDist[i] + Mathf.Sqrt(abLenSq) * t;
                }
            }

            return Mathf.Clamp01(bestTrackDist / _totalTrackLength);
        }

        private void HandleRacerCrossedFinish(GameObject racerObj)
        {
            if (State != RaceState.Racing || racerObj == null) return;
            if (!_finishOrder.Contains(racerObj))
            {
                _finishOrder.Add(racerObj);
            }

            if (playerBike != null && racerObj == playerBike.gameObject)
            {
                CompletePlayerRace();
            }
        }

        private void CompletePlayerRace()
        {
            State = RaceState.Finished;
            playerBike.CanControl = false;

            BMXBikeVFX vfx = playerBike.GetComponent<BMXBikeVFX>();
            if (vfx != null) vfx.PlayFinishFireworks();

            int finalRank = _finishOrder.IndexOf(playerBike.gameObject) + 1;
            if (finalRank <= 0) finalRank = PlayerRank;
            PlayerRank = finalRank;

            // GDD Formula: AvgReward(L) = 80 + 40 * (L - 1) scaled by placement, track difficulty & Win Streak!
            int avgBase = BMXEconomySystem.GetAvgRaceReward(BMXEconomySystem.BikeLevel);
            float rankMult = finalRank == 1 ? 1.25f : (finalRank == 2 ? 0.95f : (finalRank == 3 ? 0.75f : 0.55f));
            int stuntReward = playerStunts != null ? (playerStunts.TotalStuntScore / 5) : 0;
            float streakMult = BMXMetaProgress.GetWinStreakCoinBonusMultiplier();

            LastBaseCoins = Mathf.RoundToInt(avgBase * rankMult * Mathf.Max(0.5f, rewardMultiplier) / 10f) * 10;
            LastBonusCoins = Mathf.RoundToInt((stuntReward + LastBaseCoins * (streakMult - 1f)) / 10f) * 10;
            LastEarnedCoins = LastBaseCoins + LastBonusCoins;
            LastEarnedParts = finalRank == 1 ? 4 : (finalRank <= 3 ? 3 : 2);
            LastEarnedRare = (finalRank == 1 && rewardMultiplier >= 1.3f) ? 1 : 0;

            BMXEconomySystem.AddResources(LastEarnedCoins, finalRank == 1 ? 5 : 2, LastEarnedParts, LastEarnedRare);
            BMXLevelProgression.RecordLevelCompletion(BMXLevelProgression.SelectedLevelNumber, finalRank);
            BMXMetaProgress.RecordRaceMeta(finalRank, playerStunts != null ? playerStunts.TotalTricksLanded : 0);
            OnRaceFinished?.Invoke(finalRank, LastEarnedCoins, RaceElapsedTime);
        }

        public bool ClaimDoubleRewardAd()
        {
            if (DoubleAdClaimed || LastEarnedCoins <= 0) return false;
            DoubleAdClaimed = true;
            BMXEconomySystem.AddResources(LastEarnedCoins);
            return true;
        }

        public ChestRewardResult ClaimFinishFreeChest()
        {
            FinishChestClaimed = true;
            return BMXEconomySystem.OpenChest(ChestType.Normal, freeOpening: true);
        }

        public bool HasNextTrack()
        {
            int nextLvNum = BMXLevelProgression.SelectedLevelNumber + 1;
            if (nextLvNum <= BMXLevelProgression.Levels.Length)
            {
                string nextScene = BMXLevelProgression.GetLevel(nextLvNum).sceneName;
                return Application.CanStreamedLevelBeLoaded(nextScene);
            }
            return !string.IsNullOrEmpty(nextTrackSceneName) && Application.CanStreamedLevelBeLoaded(nextTrackSceneName);
        }

        public void LoadNextTrack()
        {
            int nextLvNum = BMXLevelProgression.SelectedLevelNumber + 1;
            if (nextLvNum <= BMXLevelProgression.Levels.Length)
            {
                BMXLevelProgression.SelectedLevelNumber = nextLvNum;
                SceneManager.LoadScene(BMXLevelProgression.GetLevel(nextLvNum).sceneName);
                return;
            }
            if (!string.IsNullOrEmpty(nextTrackSceneName) && Application.CanStreamedLevelBeLoaded(nextTrackSceneName))
            {
                SceneManager.LoadScene(nextTrackSceneName);
            }
        }

        public void ReturnToMainMenu()
        {
            if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
        }
    }
}
