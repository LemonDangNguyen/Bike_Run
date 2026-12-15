using System;
using BMXGame.Data;
using UnityEngine;

namespace BMXGame.Bike
{
    /// <summary>
    /// Tracks mid-air Backflips, Frontflips, 360 Spins, and Big Air combos.
    /// Landing tricks cleanly banks points and grants a nitro landing boost!
    /// </summary>
    [RequireComponent(typeof(BMXBikeController))]
    public class BMXStuntSystem : MonoBehaviour
    {
        public int TotalStuntScore { get; private set; }
        public int CurrentAirScore { get; private set; }
        public int TotalTricksLanded { get; private set; }

        public event Action<string, int> OnTrickPopup;
        public event Action<int> OnTotalScoreChanged;

        private BMXBikeController _bike;
        private bool _trackingAir;
        private bool _comboCancelledByCrash;
        private float _airTime;
        private float _accumPitch;
        private float _accumYaw;
        private int _airTrickMultiplier;
        private Vector3 _prevForward;
        private Vector3 _prevUp;

        private void Awake()
        {
            _bike = GetComponent<BMXBikeController>();
            _bike.OnWipeout += HandleWipeout;
        }

        private void OnDestroy()
        {
            if (_bike != null) _bike.OnWipeout -= HandleWipeout;
        }

        private void HandleWipeout(string reason)
        {
            if (_trackingAir && CurrentAirScore > 0)
            {
                OnTrickPopup?.Invoke("WIPEOUT! COMBO LOST", 0);
            }
            _comboCancelledByCrash = true;
            ResetAirTracking();
        }

        private void Update()
        {
            if (!_bike.IsGrounded)
            {
                if (!_trackingAir)
                {
                    BeginAirTracking();
                }
                else
                {
                    UpdateAirTracking();
                }
            }
            else if (_trackingAir)
            {
                CompleteAirLanding();
            }
        }

        private void BeginAirTracking()
        {
            _trackingAir = true;
            _comboCancelledByCrash = false;
            _airTime = 0f;
            _accumPitch = 0f;
            _accumYaw = 0f;
            _airTrickMultiplier = 0;
            CurrentAirScore = 0;
            _prevForward = transform.forward;
            _prevUp = transform.up;
        }

        private void UpdateAirTracking()
        {
            _airTime += Time.deltaTime;

            Vector3 currForward = transform.forward;
            Vector3 currUp = transform.up;

            // Signed pitch delta around bike's local right axis
            float pitchDelta = Vector3.SignedAngle(_prevUp, currUp, transform.right);
            _accumPitch += pitchDelta;

            // Signed yaw delta on horizontal plane
            Vector3 prevFlat = Vector3.ProjectOnPlane(_prevForward, Vector3.up);
            Vector3 currFlat = Vector3.ProjectOnPlane(currForward, Vector3.up);
            if (prevFlat.sqrMagnitude > 0.04f && currFlat.sqrMagnitude > 0.04f)
            {
                float yawDelta = Vector3.SignedAngle(prevFlat.normalized, currFlat.normalized, Vector3.up);
                _accumYaw += yawDelta;
            }

            _prevForward = currForward;
            _prevUp = currUp;

            // Check completed Frontflip / Backflip (~295 deg threshold feels snappy in arcade play)
            if (Mathf.Abs(_accumPitch) >= 295f)
            {
                bool isFrontFlip = _accumPitch > 0f;
                _accumPitch -= Mathf.Sign(_accumPitch) * 295f;
                _airTrickMultiplier++;

                int pts = 250 * _airTrickMultiplier;
                CurrentAirScore += pts;
                string trickName = isFrontFlip ? "FRONTFLIP!" : "BACKFLIP!";
                if (_airTrickMultiplier > 1) trickName = $"{_airTrickMultiplier}x {trickName}";

                OnTrickPopup?.Invoke(trickName, pts);
            }

            // Check completed 360 Spin
            if (Mathf.Abs(_accumYaw) >= 300f)
            {
                _accumYaw -= Mathf.Sign(_accumYaw) * 300f;
                _airTrickMultiplier++;

                int pts = 180 * _airTrickMultiplier;
                CurrentAirScore += pts;
                string trickName = _airTrickMultiplier > 1 ? $"{_airTrickMultiplier}x 360 SPIN!" : "360 SPIN!";

                OnTrickPopup?.Invoke(trickName, pts);
            }
        }

        private void CompleteAirLanding()
        {
            if (!_comboCancelledByCrash)
            {
                if (_airTime >= 1.0f && CurrentAirScore == 0)
                {
                    int airBonus = Mathf.RoundToInt(_airTime * 80f);
                    CurrentAirScore += airBonus;
                    OnTrickPopup?.Invoke("BIG AIR!", airBonus);
                }

                if (CurrentAirScore > 0)
                {
                    BikeRarityTier tier = BMXEconomySystem.CurrentTier;
                    float scoreMult = tier == BikeRarityTier.Legendary ? 1.40f : (tier == BikeRarityTier.Epic ? 1.25f : 1.0f);
                    int finalScore = Mathf.RoundToInt(CurrentAirScore * scoreMult);

                    TotalStuntScore += finalScore;
                    TotalTricksLanded += Mathf.Max(1, _airTrickMultiplier);
                    OnTotalScoreChanged?.Invoke(TotalStuntScore);

                    if (_airTrickMultiplier >= 1)
                    {
                        float boostMult = tier == BikeRarityTier.Legendary ? 1.30f : (tier >= BikeRarityTier.Rare ? 1.20f : 1.0f);
                        _bike.ActivateSpeedBoost(5.5f * boostMult, 1.35f, 0f);

                        BMXBikeVFX vfx = _bike.GetComponent<BMXBikeVFX>();
                        if (vfx != null) vfx.PlayLandingSparks();

                        string tierTag = tier >= BikeRarityTier.Rare ? " +NITRO!" : "";
                        OnTrickPopup?.Invoke($"CLEAN LANDING! +{finalScore}{tierTag}", finalScore);
                    }
                }
            }

            ResetAirTracking();
        }

        public void ResetScore()
        {
            TotalStuntScore = 0;
            TotalTricksLanded = 0;
            ResetAirTracking();
            OnTotalScoreChanged?.Invoke(0);
        }

        private void ResetAirTracking()
        {
            _trackingAir = false;
            _airTime = 0f;
            _accumPitch = 0f;
            _accumYaw = 0f;
            _airTrickMultiplier = 0;
            CurrentAirScore = 0;
        }
    }
}
