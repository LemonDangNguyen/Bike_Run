using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BikeRun
{
    /// <summary>
    /// Competitive Arcade Road/Downhill Bicycle Physics (PlayFlix + Mario Kart Tour + Riding Extreme 3D):
    /// - Zero backflips / zero awkward upside-down crashes -> Realistic Aero Jumps & Clean Pump Landings!
    /// - Calm, controllable non-linear one-thumb steering + Smart-Steering Soft Boundary (zero stuck, zero fly-off!).
    /// - Full Nitro Overdrive Gauge filled by Slipstream Drafting, Overtakes, Takedowns, Near Misses & Clean Landings!
    /// </summary>
    public class BikeRunBikeController : MonoBehaviour
    {
        [Header("Snappy, Controllable High-Speed Steering")]
        public float maxTurnRateLowSpeed = 56f;
        public float maxTurnRateHighSpeed = 40f;
        public float maxLeanAngleDeg = 31f;
        public float roadFlowAssist = 0.34f;
        public float thumbSteerScreenFraction = 0.27f;
        public float gravityStrength = 21.5f;
        public float rideHeight = 0.72f;

        [Header("Runtime State (ReadOnly)")]
        public bool controlsEnabled = false;
        public bool countdownRevEnabled = false;
        public bool isGrounded = true;
        public float currentSpeed = 0f;
        public float boostTimer = 0f;
        public float slowHazardTimer = 0f;
        public float nitroCharge = 0f;          // 0 .. 100
        public bool isDrafting = false;
        public int takedownCount = 0;
        public int nearMissCount = 0;
        public int overtakeCount = 0;
        public int cleanLandingCount = 0;
        public int skyRingsPassed = 0;
        public int cratesSmashed = 0;
        public int aeroWhipCount = 0;
        public int comboCount = 0;
        public int maxComboReached = 0;
        public float comboTimer = 0f;
        public float feverTimer = 0f;
        public float magnetTimer = 0f;
        public float shieldTimer = 0f;
        public float overclockTimer = 0f;
        public float cryoSlowTimer = 0f;
        public int heldTacticalItem = -1;
        public int raceBonusPoints = 0;

        public event Action OnCleanLanding;
        public event Action OnBoostActivated;
        public event Action OnNitroActivated;
        public event Action OnFeverActivated;
        public event Action OnHazardHit;
        public event Action OnObstacleHit;
        public event Action OnPillarHit;
        public event Action OnObstacleSmash;
        public event Action OnNearMiss;
        public event Action OnTakedown;
        public event Action OnAeroWhip;

        private BikeRunTrackGenerator _track;
        private BikeRunVehicleVisuals _vehicleVisuals;
        private Rigidbody _rb;
        private Transform _frontWheelMesh;
        private Transform _rearWheelMesh;
        private Transform _handlePivot;
        private Transform _pedalier;
        private TrailRenderer[] _trails;
        private MeshRenderer _frameRenderer;
        private MaterialPropertyBlock _mpb;

        private Vector3 _worldPos;
        private Vector3 _worldVel;
        private float _headingYawDeg;
        private float _slopePitchDeg;
        private float _airPitchOffsetDeg;
        private float _currentLeanDeg;
        private float _currentSteerVisualDeg;
        private float _heightAboveRoad;
        private float _verticalVel;
        private float _suspensionBounce;
        private float _suspensionBounceVel;

        private float _distanceAlongTrack;
        private float _lateralOffset;
        private TrackSample _nearestSample;
        private BikeRunTerrainType _activeTerrain = BikeRunTerrainType.Asphalt;

        private bool _isHoldingInput;
        private float _steerInput;
        private bool _isThumbDragging;
        private Vector2 _thumbAnchorScreen;
        private Vector2 _thumbCurrentScreen;
        private int _activeTouchId = -1;
        private bool _mouseDragging;

        private float _airTime;
        private float _airWhipDeg;
        private bool _whipScoredThisJump;
        private float _rampLaunchCooldown;
        private float _boostExtraSpeed = 4.6f;
        private bool _isNitroOverdrive;
        private bool _isShockwaveNitro;
        private bool _canUpgradeNitroToShockwave;
        private float _nitroLastTapTime = -10f;
        private float _hudButtonTapGraceTimer;
        private float _crashWipeoutTimer;
        private float _crashSideSign = 1f;
        private float _crashDuration = 1.38f;
        private BikeRunRiderIK _cachedRiderIk;

        // Asphalt 9 TouchDrive Split-Screen State (Left Half = Drift + 2x 360 Spin, Right Half = Nitro + 2x Shockwave!)
        private int _touchDriveLaneIndex = 0;
        private float _autoDriveTargetLat = 0f;
        private float _autoDriveDesiredLat = 0f;
        private float _autoDriveDecisionTimer = 0f;
        private float _autoDriveManualOffset = 0f;
        private float _autoDriveManualOverrideTimer = 0f;
        private bool _isBrakeDriftButtonHeld;
        private bool _isCountdownRevButtonHeld;
        private bool _isRightNitroHudHeld;
        private bool _isAtkHudHeld;
        private bool _isLeftScreenTouchHeld;
        private bool _isRightScreenTouchHeld;
        private float _rightScreenPulseTimer;
        private float _leftLastTapTime = -10f;
        private float _rightLastTapTime = -10f;
        private float _spin360Timer;
        private float _spin360Duration = 0.48f;
        private float _spin360Dir = 1f;
        private float _activeNitroTotalDuration = 2.5f;
        private float _activeNitroStartCharge = 100f;
        private bool _prevMouseLeftDown;
        private readonly System.Collections.Generic.HashSet<int> _prevActiveTouchIds = new System.Collections.Generic.HashSet<int>();
        private bool _isDrifting;
        private float _driftSideSign = 1f;
        private float _driftSlipVisualDeg;
        private float _driftDurationAccum;
        private float _meleeAttackCooldown;
        private float _meleeLungeVisualTimer;
        private float _meleeLungeSideSign = 1f;
        private bool _touchSwipeArmed;
        private Vector2 _touchSwipeStartPos;
        private int _touchSwipeFingerId = -1;

        public bool IsWipeoutCrashed => _crashWipeoutTimer > 0f;
        public bool IsDrifting => _isDrifting;
        public bool IsSpinning360 => _spin360Timer > 0f;
        public bool IsLeftTouchActive => _isLeftScreenTouchHeld || _isBrakeDriftButtonHeld || _isDrifting || _spin360Timer > 0f;
        public bool IsRightTouchActive => _isRightScreenTouchHeld || _isRightNitroHudHeld || _rightScreenPulseTimer > 0f || IsNitroOverdrive;
        public bool IsShockwaveNitro => _isShockwaveNitro && boostTimer > 0f;
        public int TouchDriveLaneIndex => _touchDriveLaneIndex;
        public float MeleeCooldownRemaining => Mathf.Max(0f, _meleeAttackCooldown);

        private ParticleSystem _dustVfx;
        private ParticleSystem _boostVfx;
        private ParticleSystem _draftVfx;
        private ParticleSystem _driftSparkVfx;

        public bool IsHoldingInput => _isHoldingInput;
        public bool IsActivelyDriving => controlsEnabled && (_isHoldingInput || _hudButtonTapGraceTimer > 0f);
        public bool IsBoosting => boostTimer > 0f || feverTimer > 0f || overclockTimer > 0f;
        public bool IsNitroOverdrive => (_isNitroOverdrive && boostTimer > 0f) || feverTimer > 0f || overclockTimer > 0f;
        public bool IsFeverActive => feverTimer > 0f || overclockTimer > 0f;
        public bool IsOverclockActive => overclockTimer > 0f;
        public bool HasMagnet => magnetTimer > 0f || feverTimer > 0f || overclockTimer > 0f;
        public bool HasShield => shieldTimer > 0f || feverTimer > 0f || overclockTimer > 0f;
        public bool IsCryoSlowed => cryoSlowTimer > 0f && !IsBoosting && !HasShield;
        public bool HasHeldTacticalItem => heldTacticalItem >= 0 && BikeRunPowerup.IsTacticalWeapon((BikeRunPowerupType)heldTacticalItem);
        public float NitroNormalized => Mathf.Clamp01(nitroCharge / 100f);
        public float CountdownRev01 { get; private set; }
        public bool IsRevInSweetSpot
        {
            get
            {
                GetRocketStartZone(out float min01, out float max01);
                return CountdownRev01 >= min01 && CountdownRev01 <= max01;
            }
        }
        public bool CanManualNitro => controlsEnabled && (
            (nitroCharge >= (BikeRunSettings.AutoDriveEnabled ? 25f : 50f) && !IsNitroOverdrive) ||
            (IsNitroOverdrive && !_isShockwaveNitro && (nitroCharge >= 35f || (_canUpgradeNitroToShockwave && (Time.unscaledTime - _nitroLastTapTime) <= 0.85f))));

        public static void GetRocketStartZone(out float min01, out float max01)
        {
            int igniterLv = BikeRunProgression.GetActiveModLevel(TacticalModType.LaunchIgniter);
            if (igniterLv > 0)
            {
                min01 = Mathf.Max(0.42f, 0.56f - igniterLv * 0.02f);
                max01 = Mathf.Min(0.95f, 0.89f + igniterLv * 0.01f);
            }
            else
            {
                min01 = 0.58f;
                max01 = 0.88f;
            }
        }
        public float AirTime => _airTime;
        public float HeightAboveRoad => _heightAboveRoad;
        public float SteerInput => _steerInput;
        public bool IsThumbDragging => _isThumbDragging;
        public Vector2 ThumbAnchorScreenPos => _thumbAnchorScreen;
        public Vector2 ThumbCurrentScreenPos => _thumbCurrentScreen;
        public float DistanceAlongTrack => _distanceAlongTrack;
        public float LateralOffset => _lateralOffset;
        public float CurrentLeanDeg => _currentLeanDeg;
        public BikeRunTerrainType CurrentTerrain => _activeTerrain;
        public Vector3 BikeFlatForward => Quaternion.Euler(0f, _headingYawDeg, 0f) * Vector3.forward;
        public Vector3 TrackForward => _nearestSample.Forward.sqrMagnitude > 0.01f ? _nearestSample.Forward : BikeFlatForward;
        public Vector3 TrackRight => _nearestSample.Right.sqrMagnitude > 0.01f ? _nearestSample.Right : transform.right;
        public Vector3 TrackUp => _nearestSample.Up.sqrMagnitude > 0.01f ? _nearestSample.Up : Vector3.up;
        public Vector3 Velocity => _worldVel;

        private void Awake()
        {
            CacheBicycleComponents();
            ConfigureTriggerBody();
            CreateSubtleVfx();
        }

        public void SetTrack(BikeRunTrackGenerator track)
        {
            _track = track;
        }

        private void CacheBicycleComponents()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();

            var legacy = GetComponent<BicycleVehicle>();
            if (legacy != null) legacy.enabled = false;

            _frontWheelMesh = FindDeepChild(transform, "FrontTyreShape");
            _rearWheelMesh = FindDeepChild(transform, "RearTyreShape");
            _handlePivot = FindDeepChild(transform, "Handlepivot");
            _pedalier = FindDeepChild(transform, "Pedalier");
            _trails = GetComponentsInChildren<TrailRenderer>(true);

            var bikeModel = FindDeepChild(transform, "BikeModel");
            if (bikeModel != null)
                _frameRenderer = bikeModel.GetComponent<MeshRenderer>();

            _vehicleVisuals = GetComponent<BikeRunVehicleVisuals>();
            if (_vehicleVisuals == null)
                _vehicleVisuals = gameObject.AddComponent<BikeRunVehicleVisuals>();

            _mpb = new MaterialPropertyBlock();
        }

        private void ConfigureTriggerBody()
        {
            foreach (var wc in GetComponentsInChildren<WheelCollider>(true))
                wc.enabled = false;
            foreach (var col in GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.isTrigger = false;
            cap.center = new Vector3(0f, 0.25f, 0.1f);
            cap.radius = 0.65f;
            cap.height = 2.0f;
            cap.direction = 2;
        }

        public void ApplySkinColor(Color tint)
        {
            if (_frameRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _frameRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", tint);
            _frameRenderer.SetPropertyBlock(_mpb);
        }

        public void ApplyVehicleModel(BikeModelDef def)
        {
            if (_vehicleVisuals == null) _vehicleVisuals = GetComponent<BikeRunVehicleVisuals>();
            if (_vehicleVisuals == null) _vehicleVisuals = gameObject.AddComponent<BikeRunVehicleVisuals>();
            _vehicleVisuals.ApplyVehicleStyle(def.BodyStyle, def.FrameTint, def.AccentColor);
        }

        public void ResetToStart(float startDistance = 0f, float startLane = 0f)
        {
            _distanceAlongTrack = startDistance;
            _lateralOffset = startLane;
            _heightAboveRoad = 0f;
            _verticalVel = 0f;
            _airPitchOffsetDeg = 0f;
            _currentLeanDeg = 0f;
            _currentSteerVisualDeg = 0f;
            _slopePitchDeg = 0f;
            _suspensionBounce = 0f;
            _suspensionBounceVel = 0f;

            isGrounded = true;
            isDrafting = false;
            _isNitroOverdrive = false;
            _airTime = 0f;
            _rampLaunchCooldown = 0f;
            boostTimer = 0f;
            slowHazardTimer = 0f;
            nitroCharge = BikeRunProgression.GetStartingNitroCharge();
            currentSpeed = 0f;
            _worldVel = Vector3.zero;
            takedownCount = 0;
            nearMissCount = 0;
            overtakeCount = 0;
            cleanLandingCount = 0;
            skyRingsPassed = 0;
            cratesSmashed = 0;
            aeroWhipCount = 0;
            CountdownRev01 = 0f;
            _airWhipDeg = 0f;
            _whipScoredThisJump = false;
            comboCount = 0;
            maxComboReached = 0;
            comboTimer = 0f;
            feverTimer = 0f;
            magnetTimer = 0f;
            shieldTimer = 0f;
            overclockTimer = 0f;
            cryoSlowTimer = 0f;
            heldTacticalItem = -1;
            raceBonusPoints = 0;
            if (_vehicleVisuals != null)
            {
                _vehicleVisuals.SetShieldVisual(false);
                _vehicleVisuals.SetFeverVisual(false);
            }
            _steerInput = 0f;
            _isHoldingInput = false;
            _hudButtonTapGraceTimer = 0f;
            _crashWipeoutTimer = 0f;
            _isNitroOverdrive = false;
            _isShockwaveNitro = false;
            _touchDriveLaneIndex = 0;
            _autoDriveTargetLat = startLane;
            _autoDriveDesiredLat = startLane;
            _autoDriveDecisionTimer = 0f;
            _autoDriveManualOffset = 0f;
            _autoDriveManualOverrideTimer = 0f;
            _isLeftScreenTouchHeld = false;
            _isRightScreenTouchHeld = false;
            _isRightNitroHudHeld = false;
            _isAtkHudHeld = false;
            _rightScreenPulseTimer = 0f;
            _spin360Timer = 0f;
            _prevMouseLeftDown = false;
            _prevActiveTouchIds.Clear();
            _isBrakeDriftButtonHeld = false;
            _isCountdownRevButtonHeld = false;
            _isDrifting = false;
            _driftSlipVisualDeg = 0f;
            _driftDurationAccum = 0f;
            _meleeAttackCooldown = 0f;
            _meleeLungeVisualTimer = 0f;
            _touchSwipeArmed = false;
            _touchSwipeFingerId = -1;
            if (_cachedRiderIk == null) _cachedRiderIk = GetComponent<BikeRunRiderIK>();
            if (_cachedRiderIk != null) _cachedRiderIk.ForceRemountImmediate();
            _isThumbDragging = false;
            _mouseDragging = false;
            _activeTouchId = -1;

            if (_track != null)
            {
                _nearestSample = _track.SampleTrack(startDistance);
                _activeTerrain = _nearestSample.Terrain;
                _worldPos = _nearestSample.Position + _nearestSample.Right * startLane + _nearestSample.Up * rideHeight;
                Vector3 flatFwd = new Vector3(_nearestSample.Forward.x, 0f, _nearestSample.Forward.z).normalized;
                _headingYawDeg = flatFwd.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flatFwd, Vector3.up).eulerAngles.y : 0f;
            }
            else
            {
                _headingYawDeg = 0f;
                _worldPos = new Vector3(startLane, rideHeight, startDistance);
            }

            transform.position = _worldPos;
            transform.rotation = Quaternion.Euler(0f, _headingYawDeg, 0f);
            SetTrails(false);
        }

        /// <summary>
        /// Evaluates RPM Rocket-Start timing right when Countdown hits GO!
        /// Returns 2 = ROCKET START (Sweet-Spot 58%..88%), 1 = OVER-REV WHEELSPIN (>88%), 0 = Normal Start.
        /// </summary>
        public int EvaluateCountdownLaunch()
        {
            float rev = CountdownRev01;
            CountdownRev01 = 0f;
            countdownRevEnabled = false;
            _isBrakeDriftButtonHeld = false;
            _isCountdownRevButtonHeld = false;

            GetRocketStartZone(out float min01, out float max01);
            int igniterLv = BikeRunProgression.GetActiveModLevel(TacticalModType.LaunchIgniter);
            float igniterMult = igniterLv > 0 ? (1.14f + igniterLv * 0.06f) : 1.0f;

            if (rev >= min01 && rev <= max01)
            {
                raceBonusPoints += Mathf.RoundToInt(150f * igniterMult);
                AddNitro(45f * igniterMult);
                boostTimer = Mathf.Max(boostTimer, 1.75f * Mathf.Lerp(1f, 1.25f, igniterLv / 5f));
                _boostExtraSpeed = Mathf.Max(_boostExtraSpeed, 6.4f * Mathf.Lerp(1f, 1.18f, igniterLv / 5f));
                _worldVel = BikeFlatForward * (18.8f * Mathf.Lerp(1f, 1.22f, igniterLv / 5f));
                RegisterComboAction();
                return 2;
            }
            if (rev > max01)
            {
                _worldVel = BikeFlatForward * 5.4f;
                _suspensionBounceVel = -1.8f;
                return 1;
            }
            if (rev > 0.15f)
            {
                _worldVel = BikeFlatForward * 9.2f;
            }
            return 0;
        }

        public void AddNitro(float amount)
        {
            if (!controlsEnabled) return;
            nitroCharge = Mathf.Clamp(nitroCharge + amount, 0f, 100f);
            // In Manual 1-Thumb Mode, auto-fire full tank when actively holding; in Asphalt TouchDrive Mode, keep 100% stored so player can unleash Purple/Gold SHOCKWAVE NITRO on command!
            if (!BikeRunSettings.AutoDriveEnabled && nitroCharge >= 100f && !IsNitroOverdrive && IsActivelyDriving)
            {
                ActivateNitroOverdrive(1.0f, shockwave: false);
            }
        }

        public bool TryActivateManualNitro()
        {
            if (!controlsEnabled) return false;

            bool doubleTapped = (Time.unscaledTime - _nitroLastTapTime) <= 0.65f;
            _nitroLastTapTime = Time.unscaledTime;

            // Asphalt 9 Shockwave Nitro: Full 95%+ tank, re-charged >=35% while in Nitro, OR double-tapping Nitro after >=55% charge unleashes Violet/Gold SHOCKWAVE!
            if (!_isShockwaveNitro && (nitroCharge >= 95f || (IsNitroOverdrive && (nitroCharge >= 35f || (doubleTapped && _canUpgradeNitroToShockwave))) || (doubleTapped && nitroCharge >= 55f)))
            {
                _hudButtonTapGraceTimer = 0.45f;
                _canUpgradeNitroToShockwave = false;
                ActivateNitroOverdrive(1.0f, shockwave: true);
                return true;
            }

            float minReq = BikeRunSettings.AutoDriveEnabled ? 25f : 50f;
            if (nitroCharge < minReq || IsNitroOverdrive) return false;

            _hudButtonTapGraceTimer = 0.45f;
            _rightScreenPulseTimer = 0.28f;
            float frac = Mathf.Clamp01(nitroCharge / 100f);
            _canUpgradeNitroToShockwave = nitroCharge >= 50f;
            ActivateNitroOverdrive(frac, shockwave: false);
            return true;
        }

        public void CancelStage1NitroAndRefundUnused()
        {
            if (_isNitroOverdrive && !_isShockwaveNitro && boostTimer > 0.08f && _activeNitroTotalDuration > 0.2f)
            {
                float remainFrac = Mathf.Clamp01(boostTimer / _activeNitroTotalDuration);
                nitroCharge = Mathf.Clamp(nitroCharge + _activeNitroStartCharge * remainFrac * 0.88f, 0f, 100f);
                boostTimer = 0f;
                _isNitroOverdrive = false;
                _canUpgradeNitroToShockwave = false;
            }
        }

        public bool TryTriggerAsphalt360Spin()
        {
            if (!controlsEnabled || IsWipeoutCrashed || _spin360Timer > 0.1f || _meleeAttackCooldown > 0.02f)
                return false;

            _spin360Duration = 0.48f;
            _spin360Timer = _spin360Duration;
            _spin360Dir = Mathf.Abs(_driftSideSign) >= 0.1f ? Mathf.Sign(_driftSideSign) : 1f;
            _meleeAttackCooldown = 1.25f;
            _hudButtonTapGraceTimer = 0.45f;

            // Mid-air or Ramp-Lip 360 Flat Spin grants extra Asphalt-9 Stunt Nitro!
            if (!isGrounded || _nearestSample.IsRampLip)
            {
                AddNitro(26f);
                raceBonusPoints += 140;
                RegisterComboAction();
            }
            else
            {
                AddNitro(12f);
            }

            if (BikeRunGameManager.Instance != null)
                BikeRunGameManager.Instance.TriggerAsphalt360Knockdown(_spin360Dir);
            return true;
        }

        public void SetBrakeDriftHeld(bool held)
        {
            _isBrakeDriftButtonHeld = held;
            if (!controlsEnabled && countdownRevEnabled)
                _isCountdownRevButtonHeld = held;
        }

        public void SetRightNitroHudHeld(bool held)
        {
            _isRightNitroHudHeld = held;
            if (!controlsEnabled && countdownRevEnabled)
                _isCountdownRevButtonHeld = held;
        }

        public void SetAtkHudHeld(bool held)
        {
            _isAtkHudHeld = held;
        }

        public void SetCountdownRevHeld(bool held)
        {
            _isCountdownRevButtonHeld = held;
        }

        public void SwitchTouchDriveLane(int delta)
        {
            if (!controlsEnabled) return;
            float maxLat = _track != null ? Mathf.Max(2.5f, _track.HalfTrackWidth - 2.2f) : 4.2f;
            _autoDriveManualOffset = Mathf.Clamp(_lateralOffset + (delta > 0 ? 3.2f : -3.2f), -maxLat, maxLat);
            _autoDriveManualOverrideTimer = 1.6f;
            if (!isGrounded && _airTime > 0.05f)
                _steerInput = delta > 0 ? 1f : -1f;
        }

        private float ComputeSmartAutoPilotLateralTarget()
        {
            float maxLat = _track != null ? Mathf.Min(4.3f, Mathf.Max(2.4f, _track.HalfTrackWidth - 2.25f)) : 4.0f;
            // Candidate racing lines across the road width
            float bestLat = 0f;
            float bestScore = -99999f;

            for (int c = -2; c <= 2; c++)
            {
                float cand = (c * 0.5f) * maxLat;
                // Mild preference for staying smooth near current line & slight apex center stability
                float score = -Mathf.Abs(cand - _lateralOffset) * 1.35f - Mathf.Abs(cand) * 0.35f;

                // 1. Dodge Road Barriers & Pillars ahead (3m .. 28m) — and shave just outside 1.6m for Near-Miss Nitro!
                var obstacles = BikeRunObstacle.ActiveObstacles;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    var ob = obstacles[i];
                    if (ob == null || !ob.IsActiveThreat) continue;
                    float dz = ob.distanceAlongTrack - _distanceAlongTrack;
                    if (dz < 2.0f || dz > 28f) continue;
                    float dl = Mathf.Abs(cand - ob.lateralOffset);
                    if (dl < 2.15f)
                    {
                        float urgency = Mathf.Lerp(2.2f, 1.0f, dz / 28f);
                        score -= (2.25f - dl) * 42f * urgency;
                    }
                    else if (dl <= 3.3f)
                    {
                        score += 2.2f; // Bonus for thrilling Near-Miss shave!
                    }
                }

                // 2. Dodge incoming hostile Rival Hammer / Cryo Bomb ground warning zones!
                var projs = BikeRunCombatProjectile.ActiveProjectiles;
                for (int i = 0; i < projs.Count; i++)
                {
                    var pr = projs[i];
                    if (pr == null || !pr.IsHostileToPlayer) continue;
                    float dz = pr.TargetDistance - _distanceAlongTrack;
                    if (dz < -1.5f || dz > 34f) continue;
                    float dl = Mathf.Abs(cand - pr.TargetLane);
                    if (dl < 3.1f)
                        score -= (3.2f - dl) * 36f;
                }

                // 3. Weave smoothly toward nearby glowing Item / Weapon Pickups ahead (3m .. 26m)!
                if (_track != null)
                {
                    var pups = BikeRunPowerup.ActivePowerups;
                    for (int i = 0; i < pups.Count; i++)
                    {
                        var pu = pups[i];
                        if (pu == null || pu.collected || !pu.gameObject.activeInHierarchy) continue;
                        Vector3 deltaPos = pu.transform.position - _worldPos;
                        float fwdDot = Vector3.Dot(deltaPos, BikeFlatForward);
                        if (fwdDot < 2.5f || fwdDot > 26f) continue;
                        float puLat = _lateralOffset + Vector3.Dot(deltaPos, TrackRight);
                        float dl = Mathf.Abs(cand - puLat);
                        if (dl < 2.2f)
                            score += (2.2f - dl) * 5.5f;
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestLat = cand;
                }
            }

            return bestLat;
        }

        public void TriggerMeleeLungeVisual(float sideSign)
        {
            _meleeAttackCooldown = 1.45f;
            _meleeLungeVisualTimer = 0.34f;
            _meleeLungeSideSign = Mathf.Abs(sideSign) >= 0.05f ? Mathf.Sign(sideSign) : 1f;
            Vector3 right = Vector3.Cross(Vector3.up, BikeFlatForward).normalized;
            _worldVel += right * (_meleeLungeSideSign * 4.6f);
        }

        public void NotifyHudActionTapped()
        {
            _hudButtonTapGraceTimer = Mathf.Max(_hudButtonTapGraceTimer, 0.38f);
        }

        private void ActivateNitroOverdrive(float chargeFraction, bool shockwave)
        {
            _activeNitroStartCharge = Mathf.Max(25f, chargeFraction * 100f);
            nitroCharge = 0f;
            _isNitroOverdrive = true;
            _isShockwaveNitro = shockwave;
            _isDrifting = false;
            _rightScreenPulseTimer = 0.32f;
            float dur = BikeRunProgression.GetNitroDuration() * Mathf.Lerp(0.65f, 1.0f, chargeFraction) * (shockwave ? 1.18f : 1.0f);
            _activeNitroTotalDuration = Mathf.Max(0.4f, dur);
            float extra = BikeRunProgression.GetNitroBonusSpeed() + (shockwave ? 3.2f : 0f);
            boostTimer = Mathf.Max(boostTimer, dur);
            _boostExtraSpeed = extra;
            slowHazardTimer = 0f;
            cryoSlowTimer = 0f;

            Vector3 fwd = BikeFlatForward;
            float target = Mathf.Min(currentSpeed + (shockwave ? 6.5f : 3.8f), BikeRunProgression.GetMaxSpeed() + extra);
            _worldVel = fwd * target;
            if (shockwave)
            {
                shieldTimer = Mathf.Max(shieldTimer, 2.2f);
                RegisterComboAction();
            }
            OnNitroActivated?.Invoke();
        }

        public void RegisterComboAction()
        {
            if (!controlsEnabled) return;
            comboCount++;
            if (comboCount > maxComboReached) maxComboReached = comboCount;
            comboTimer = BikeRunProgression.GetComboWindowDuration();

            // Chained actions unleash HYPER FEVER MODE only while actively driving!
            int feverThresh = BikeRunProgression.GetFeverComboThreshold();
            if (comboCount >= feverThresh && feverTimer <= 0f)
            {
                feverTimer = 5.2f;
                slowHazardTimer = 0f;
                if (IsActivelyDriving)
                {
                    Vector3 fwd = BikeFlatForward;
                    float feverSpd = BikeRunProgression.GetMaxSpeed() + BikeRunProgression.GetNitroBonusSpeed() + 2.5f;
                    _worldVel = fwd * Mathf.Max(currentSpeed + 4.0f, feverSpd);
                }
                raceBonusPoints += 300;
                OnFeverActivated?.Invoke();
            }
        }

        public void ActivatePowerup(BikeRunPowerupType pType)
        {
            RegisterComboAction();
            float durMult = BikeRunProgression.GetPowerupDurationMultiplier();
            int vortexLv = BikeRunProgression.GetActiveModLevel(TacticalModType.VortexMagnet);
            int arsenalLv = BikeRunProgression.GetArsenalLevel(pType);
            switch (pType)
            {
                case BikeRunPowerupType.Magnet:
                    float baseMag = 7.5f + (arsenalLv - 1) * 1.0f;
                    float extraMag = vortexLv > 0 ? (1.0f + vortexLv * 0.5f) : 0f;
                    magnetTimer = Mathf.Max(magnetTimer, (baseMag + extraMag) * durMult);
                    break;
                case BikeRunPowerupType.Shield:
                    float baseShield = 7.5f + (arsenalLv - 1) * 1.0f;
                    shieldTimer = Mathf.Max(shieldTimer, baseShield * durMult);
                    break;
                case BikeRunPowerupType.TurboOrb:
                    AddNitro(55f + (arsenalLv - 1) * 10f);
                    TriggerBoostPad((2.0f + (arsenalLv - 1) * 0.35f) * durMult, 6.5f + (arsenalLv - 1) * 0.25f);
                    break;
            }
        }

        public void TriggerGoldenOverclock()
        {
            int ocLv = BikeRunProgression.GetArsenalLevel(BikeRunPowerupType.GoldenOverclock);
            float dur = (5.0f + (ocLv - 1) * 0.7f) * BikeRunProgression.GetPowerupDurationMultiplier();
            overclockTimer = Mathf.Max(overclockTimer, dur);
            feverTimer = Mathf.Max(feverTimer, dur);
            shieldTimer = Mathf.Max(shieldTimer, dur);
            magnetTimer = Mathf.Max(magnetTimer, dur);
            slowHazardTimer = 0f;
            cryoSlowTimer = 0f;
            RegisterComboAction();

            if (IsActivelyDriving)
            {
                Vector3 fwd = BikeFlatForward;
                float maxOver = BikeRunProgression.GetMaxSpeed() + BikeRunProgression.GetNitroBonusSpeed() + 3.6f + (ocLv - 1) * 0.5f;
                _worldVel = fwd * Mathf.Max(currentSpeed + 5.0f, maxOver);
            }
            OnFeverActivated?.Invoke();
        }

        public void NotifySkyRingOrGate(BikeRunSkyRing ring)
        {
            skyRingsPassed++;
            int gateModLv = BikeRunProgression.GetActiveModLevel(TacticalModType.GateOvercharger);
            float gateNosMult = gateModLv > 0 ? (1.15f + gateModLv * 0.10f) : 1.0f;
            raceBonusPoints += ring.isGroundTurboGate ? 120 : 200;
            AddNitro(ring.nitroReward * gateNosMult);
            TriggerBoostPad(ring.isGroundTurboGate ? 1.5f : 1.9f, ring.isGroundTurboGate ? 5.8f : 6.4f);
            RegisterComboAction();
        }

        public void NotifyCrateSmashed(BikeRunSmashCrate crate)
        {
            cratesSmashed++;
            int scavLv = BikeRunProgression.GetActiveModLevel(TacticalModType.CrateScavenger);
            float scavMult = scavLv > 0 ? (1.20f + scavLv * 0.10f) : 1.0f;
            raceBonusPoints += 90;
            AddNitro(crate.nitroReward * scavMult);
            RegisterComboAction();
        }

        public void TriggerBoostPad(float duration = 1.6f, float extraSpeed = 5.5f)
        {
            if (!IsActivelyDriving) return;
            boostTimer = Mathf.Max(boostTimer, duration);
            _boostExtraSpeed = Mathf.Max(_boostExtraSpeed, Mathf.Clamp(extraSpeed, 3.8f, 7.2f));
            slowHazardTimer = 0f;
            cryoSlowTimer = 0f;
            if (controlsEnabled)
            {
                Vector3 fwd = BikeFlatForward;
                float boosted = Mathf.Min(currentSpeed + 3.8f, BikeRunProgression.GetMaxSpeed() + _boostExtraSpeed);
                _worldVel = fwd * boosted;
            }
            RegisterComboAction();
            OnBoostActivated?.Invoke();
        }

        public void SetDraftingState(bool drafting, float dt)
        {
            isDrafting = drafting && controlsEnabled && isGrounded && currentSpeed > 8f;
            if (isDrafting)
            {
                float rate = BikeRunProgression.CurrentBike.Perk == BikePerkType.SlipstreamPro ? 52f : 36f;
                int draftModLv = BikeRunProgression.GetActiveModLevel(TacticalModType.DraftTurbine);
                if (draftModLv > 0)
                    rate *= (1.20f + draftModLv * 0.10f);
                AddNitro(rate * dt);
            }
        }

        public void TriggerNearMiss()
        {
            nearMissCount++;
            int nmLv = BikeRunProgression.GetActiveModLevel(TacticalModType.NearMissRadar);
            float nmMult = nmLv > 0 ? (1.20f + nmLv * 0.15f) : 1.0f;
            raceBonusPoints += Mathf.RoundToInt(90f * nmMult);
            AddNitro(22f * nmMult);
            RegisterComboAction();
            OnNearMiss?.Invoke();
        }

        public void NotifyTakedown()
        {
            takedownCount++;
            raceBonusPoints += 160;
            AddNitro(35f);
            if (IsActivelyDriving)
            {
                Vector3 fwd = BikeFlatForward;
                _worldVel = fwd * Mathf.Max(currentSpeed + 2.5f, BikeRunProgression.GetMaxSpeed() + 3.2f);
            }
            RegisterComboAction();
            OnTakedown?.Invoke();
        }

        public void NotifyOvertake()
        {
            overtakeCount++;
            raceBonusPoints += 65;
            AddNitro(18f);
        }

        public void ApplyTerrainSlowdown(float duration = 1.15f)
        {
            if (IsBoosting || HasShield) return;
            slowHazardTimer = Mathf.Max(slowHazardTimer, duration);
            _worldVel *= 0.80f;
            OnHazardHit?.Invoke();
        }

        public void ApplyObstacleImpact(float pushSign = 0f)
        {
            Vector3 impactPos = transform.position + BikeFlatForward * 1.1f + Vector3.up * 0.65f;
            if (IsBoosting || HasShield || BikeRunProgression.CurrentBike.Perk == BikePerkType.Bulldozer)
            {
                // Nitro, Shield, Fever, or STREET MOTO Bulldozer blasts straight through road barriers!
                int shLv = BikeRunProgression.GetArsenalLevel(BikeRunPowerupType.Shield);
                raceBonusPoints += 75;
                AddNitro(15f + (HasShield ? (shLv - 1) * 5f : 0f));
                RegisterComboAction();
                OnObstacleSmash?.Invoke();
                return;
            }

            if (Mathf.Abs(pushSign) < 0.1f)
                pushSign = _lateralOffset >= 0f ? -1f : 1f;

            int bumperLv = BikeRunProgression.GetActiveModLevel(TacticalModType.TitaniumBumper);
            float armorKeep = bumperLv > 0 ? Mathf.Lerp(0.76f, 0.90f, (bumperLv - 1) / 4f) : 0.60f;
            float sideKick = bumperLv > 0 ? 4.4f : 7.2f;
            if (bumperLv < 3) { comboCount = 0; comboTimer = 0f; }

            Vector3 fwd = BikeFlatForward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float preHitSpeed = Mathf.Max(8.5f, currentSpeed);
            _worldVel = _worldVel * armorKeep * 0.65f + right * (pushSign * sideKick * 0.75f);
            _headingYawDeg += pushSign * 16f;
            _currentLeanDeg = Mathf.Clamp(_currentLeanDeg - pushSign * 28f, -36f, 36f);
            _currentSteerVisualDeg = pushSign * 26f;
            _suspensionBounceVel = -2.8f;
            if (isGrounded)
            {
                isGrounded = false;
                _heightAboveRoad = 0.08f;
                _verticalVel = 2.4f;
            }

            // Launch rider flying forward over the handlebars when hitting a road barrier at speed!
            TriggerWipeoutCrashEjection(fwd, right, pushSign, preHitSpeed, bumperLv > 0 ? 1.05f : 1.32f);

            if (BikeRunVfxManager.Instance != null)
                BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(impactPos, new Color(1.0f, 0.50f, 0.14f));

            OnObstacleHit?.Invoke();
        }

        public void ApplyPillarCollision(float pushSign, Vector3 impactWorldPos, bool isBreakaway)
        {
            if (Mathf.Abs(pushSign) < 0.1f)
                pushSign = _lateralOffset >= 0f ? -1f : 1f;

            Vector3 right = Vector3.Cross(Vector3.up, BikeFlatForward).normalized;

            if (IsBoosting || HasShield || BikeRunProgression.CurrentBike.Perk == BikePerkType.Bulldozer)
            {
                if (!isBreakaway)
                {
                    // Solid steel/stone arch pillar: armored lateral spark deflect without losing speed!
                    _worldPos += right * (pushSign * 0.65f);
                    _worldVel += right * (pushSign * 6.8f);
                    _headingYawDeg += pushSign * 10f;
                    _currentLeanDeg = Mathf.Clamp(_currentLeanDeg - pushSign * 16f, -30f, 30f);
                }
                raceBonusPoints += 85;
                AddNitro(15f);
                RegisterComboAction();
                if (BikeRunVfxManager.Instance != null)
                    BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(impactWorldPos, new Color(0.16f, 0.94f, 1.0f));
                OnObstacleSmash?.Invoke();
                return;
            }

            // Full physical crash rebound off pillar (cushioned significantly if Titanium Bumper Mod Chip is equipped!)
            int bumperLv = BikeRunProgression.GetActiveModLevel(TacticalModType.TitaniumBumper);
            float speedKeep = bumperLv > 0 ? Mathf.Lerp(0.68f, 0.86f, (bumperLv - 1) / 4f) : 0.46f;
            float kickScale = bumperLv > 0 ? 0.62f : 1.0f;
            if (bumperLv < 3) { comboCount = 0; comboTimer = 0f; }

            Vector3 fwd = BikeFlatForward;
            float preHitSpeed = Mathf.Max(9.5f, currentSpeed);
            _worldPos += right * (pushSign * 0.72f * kickScale);
            _worldVel = _worldVel * speedKeep * 0.60f + right * (pushSign * (isBreakaway ? 7.2f : 9.4f) * kickScale);
            _headingYawDeg += pushSign * 22f;
            _currentLeanDeg = Mathf.Clamp(_currentLeanDeg - pushSign * 30f, -36f, 36f);
            _currentSteerVisualDeg = pushSign * 28f;
            _suspensionBounceVel = -3.0f;

            isGrounded = false;
            _heightAboveRoad = Mathf.Max(_heightAboveRoad, 0.11f);
            _verticalVel = 3.3f;

            // High-impact pillar crash -> rider catapults off the bike!
            TriggerWipeoutCrashEjection(fwd, right, pushSign, preHitSpeed, bumperLv > 0 ? 1.12f : 1.42f);

            if (BikeRunVfxManager.Instance != null)
                BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(impactWorldPos, new Color(1.0f, 0.44f, 0.12f));

            OnPillarHit?.Invoke();
        }

        public void ApplyRivalShove(float lateralPushSign)
        {
            if (IsBoosting || HasShield) return;
            Vector3 right = Vector3.Cross(Vector3.up, BikeFlatForward).normalized;
            _worldVel = _worldVel * 0.88f + right * (lateralPushSign * 6.2f);
            _suspensionBounceVel = -1.2f;
        }

        public void ApplyProjectileKnockdown(float pushSign)
        {
            if (IsBoosting || HasShield) return;
            if (Mathf.Abs(pushSign) < 0.1f)
                pushSign = _lateralOffset >= 0f ? -1f : 1f;

            int bumperLv = BikeRunProgression.GetActiveModLevel(TacticalModType.TitaniumBumper);
            float keep = bumperLv > 0 ? Mathf.Lerp(0.70f, 0.85f, (bumperLv - 1) / 4f) : 0.56f;
            if (bumperLv < 3) { comboCount = 0; comboTimer = 0f; }

            Vector3 fwd = BikeFlatForward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float preHitSpeed = Mathf.Max(9.0f, currentSpeed);
            _worldVel = _worldVel * keep * 0.62f + right * (pushSign * 7.6f);
            _headingYawDeg += pushSign * 18f;
            _currentLeanDeg = Mathf.Clamp(_currentLeanDeg - pushSign * 30f, -36f, 36f);
            _currentSteerVisualDeg = pushSign * 26f;
            _suspensionBounceVel = -2.8f;
            if (isGrounded)
            {
                isGrounded = false;
                _heightAboveRoad = 0.09f;
                _verticalVel = 2.8f;
            }

            // Hit by Rival Crash Hammer or Shock Mine -> rider blasts off the bike!
            TriggerWipeoutCrashEjection(fwd, right, pushSign, preHitSpeed, bumperLv > 0 ? 1.08f : 1.35f);

            OnObstacleHit?.Invoke();
        }

        private void TriggerWipeoutCrashEjection(Vector3 fwd, Vector3 right, float pushSign, float preImpactSpeed, float duration)
        {
            if (_crashWipeoutTimer > duration * 0.55f)
                return;

            _crashSideSign = Mathf.Abs(pushSign) >= 0.05f ? Mathf.Sign(pushSign) : 1f;
            _crashDuration = duration;
            _crashWipeoutTimer = duration;

            if (_cachedRiderIk == null) _cachedRiderIk = GetComponent<BikeRunRiderIK>();
            if (_cachedRiderIk != null)
            {
                // Physics conservation of momentum: bike stops abruptly on the obstacle while the rider keeps flying forward & upward over the handlebars!
                float launchFwd = Mathf.Clamp(preImpactSpeed * 0.72f + 4.2f, 8.5f, 18.5f);
                Vector3 riderLaunchVel = fwd * launchFwd + right * (_crashSideSign * 3.8f) + Vector3.up * 6.4f;
                _cachedRiderIk.TriggerCrashEjection(riderLaunchVel, _crashSideSign, duration);
            }
        }

        public void ApplyCryoSlowHit(float duration = 2.4f)
        {
            if (IsBoosting || HasShield) return;
            // SNOW TRACKER IceCarver Perk shrugs off 65% of Cryo Freeze!
            float dur = BikeRunProgression.CurrentBike.Perk == BikePerkType.IceCarver ? duration * 0.35f : duration;
            cryoSlowTimer = Mathf.Max(cryoSlowTimer, dur);
            _worldVel *= 0.72f;
            OnHazardHit?.Invoke();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            ReadPlayFlixOneThumbInput(dt);
            SimulateSmoothFree3DBike(dt);
            UpdateVisuals(dt);
        }

        private void ReadPlayFlixOneThumbInput(float dt)
        {
            if (!controlsEnabled)
            {
                _isHoldingInput = false;
                _steerInput = Mathf.Lerp(_steerInput, 0f, dt * 10f);
                _isThumbDragging = false;
                _mouseDragging = false;
                _activeTouchId = -1;

                if (countdownRevEnabled)
                {
                    bool revHold = ReadRawHoldForCountdown();
                    float targetRev = revHold ? 1f : 0f;
                    float rate = revHold ? 1.48f : 1.15f;
                    CountdownRev01 = Mathf.Clamp01(Mathf.MoveTowards(CountdownRev01, targetRev, rate * dt));
                    _suspensionBounce = -CountdownRev01 * 0.055f + Mathf.Sin(Time.time * 42f) * (CountdownRev01 * 0.012f);
                    if (_rearWheelMesh != null) _rearWheelMesh.Rotate(Vector3.right, CountdownRev01 * 720f * dt, Space.Self);
                    if (_pedalier != null) _pedalier.Rotate(Vector3.left, CountdownRev01 * 380f * dt, Space.Self);
                }
                else
                {
                    CountdownRev01 = 0f;
                }
                return;
            }

            if (_hudButtonTapGraceTimer > 0f)
                _hudButtonTapGraceTimer = Mathf.Max(0f, _hudButtonTapGraceTimer - dt);
            if (_meleeAttackCooldown > 0f)
                _meleeAttackCooldown = Mathf.Max(0f, _meleeAttackCooldown - dt);
            if (_meleeLungeVisualTimer > 0f)
                _meleeLungeVisualTimer = Mathf.Max(0f, _meleeLungeVisualTimer - dt);
            if (_rightScreenPulseTimer > 0f)
                _rightScreenPulseTimer = Mathf.Max(0f, _rightScreenPulseTimer - dt);
            if (_spin360Timer > 0f)
                _spin360Timer = Mathf.Max(0f, _spin360Timer - dt);

            // Prevent latched mouse/keyboard state if the app/Editor window loses focus!
            if (!Application.isFocused)
            {
                _isHoldingInput = false;
                _isBrakeDriftButtonHeld = false;
                _isRightNitroHudHeld = false;
                _isAtkHudHeld = false;
                _isLeftScreenTouchHeld = false;
                _isRightScreenTouchHeld = false;
                _prevMouseLeftDown = false;
                _prevActiveTouchIds.Clear();
                _isThumbDragging = false;
                _mouseDragging = false;
                _activeTouchId = -1;
                _touchSwipeArmed = false;
                _steerInput = Mathf.Lerp(_steerInput, 0f, dt * 12f);
                return;
            }

            // =========================================================================
            // MODE A: AUTHENTIC ASPHALT 9 TOUCHDRIVE SPLIT-SCREEN CONTROLS (Default!)
            // - 100% Auto-Throttle + Smart Auto-Steer (carves turns, dodges obstacles/throws, grabs pickups)
            // - LEFT HALF OF SCREEN: Hold = Brake / Drift (+Nitro, cuts Stage-1 Nitro saving remaining charge!)
            //                        Double-Tap Left = 360° SPIN KNOCKDOWN (& fires held weapon!)
            // - RIGHT HALF OF SCREEN: Tap = Nitro | Double-Tap (or Full Tank) = PURPLE SHOCKWAVE!
            // =========================================================================
            if (BikeRunSettings.AutoDriveEnabled)
            {
                float halfW = Screen.width * 0.5f;
                float swipeNudgePx = Mathf.Max(68f, Screen.width * 0.095f);

                bool leftHeld = false;
                bool rightHeld = false;
                bool userNudging = false;

                var tdTouch = Touchscreen.current;
                if (tdTouch != null)
                {
                    bool anyTracked = false;
                    var seenIds = new System.Collections.Generic.HashSet<int>();
                    foreach (var t in tdTouch.touches)
                    {
                        if (!t.press.isPressed) continue;
                        int tid = t.touchId.ReadValue();
                        Vector2 pos = t.position.ReadValue();
                        // Ignore taps on active HUD buttons ([ATK], Pause, or open modals) so tapping [ATK] never triggers Nitro!
                        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(tid))
                            continue;

                        seenIds.Add(tid);
                        bool isNewPress = !_prevActiveTouchIds.Contains(tid);

                        if (pos.x < halfW)
                        {
                            leftHeld = true;
                            if (isNewPress)
                                HandleAsphaltLeftPressDown();
                        }
                        else
                        {
                            rightHeld = true;
                            if (isNewPress)
                                HandleAsphaltRightPressDown();
                        }

                        if (!anyTracked)
                        {
                            anyTracked = true;
                            if (_touchSwipeFingerId != tid)
                            {
                                _touchSwipeFingerId = tid;
                                _touchSwipeStartPos = pos;
                                _touchSwipeArmed = true;
                            }
                            else if (_touchSwipeArmed)
                            {
                                float dx = pos.x - _touchSwipeStartPos.x;
                                if (Mathf.Abs(dx) >= swipeNudgePx)
                                {
                                    userNudging = true;
                                    float maxLat = _track != null ? Mathf.Max(2.5f, _track.HalfTrackWidth - 2.1f) : 4.2f;
                                    _autoDriveManualOffset = Mathf.Clamp(_lateralOffset + Mathf.Sign(dx) * 3.1f, -maxLat, maxLat);
                                    _autoDriveManualOverrideTimer = 1.5f;
                                    _touchSwipeStartPos = pos;
                                    if (!isGrounded && _airTime > 0.05f)
                                        _steerInput = dx > 0f ? 1f : -1f;
                                }
                            }
                        }
                    }

                    _prevActiveTouchIds.Clear();
                    foreach (int id in seenIds)
                        _prevActiveTouchIds.Add(id);

                    if (!anyTracked)
                    {
                        _touchSwipeFingerId = -1;
                        _touchSwipeArmed = false;
                    }
                }

                var tdMouse = Mouse.current;
                if (tdMouse != null && _prevActiveTouchIds.Count == 0)
                {
                    bool mousePressed = tdMouse.leftButton.isPressed;
                    Vector2 pos = tdMouse.position.ReadValue();
                    bool overUiBtn = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

                    if (mousePressed && !overUiBtn)
                    {
                        bool justDown = !_prevMouseLeftDown;
                        if (pos.x < halfW)
                        {
                            leftHeld = true;
                            if (justDown)
                                HandleAsphaltLeftPressDown();
                        }
                        else
                        {
                            rightHeld = true;
                            if (justDown)
                                HandleAsphaltRightPressDown();
                        }

                        if (justDown)
                        {
                            _touchSwipeStartPos = pos;
                            _touchSwipeArmed = true;
                        }
                        else if (_touchSwipeArmed)
                        {
                            float dx = pos.x - _touchSwipeStartPos.x;
                            if (Mathf.Abs(dx) >= swipeNudgePx)
                            {
                                userNudging = true;
                                float maxLat = _track != null ? Mathf.Max(2.5f, _track.HalfTrackWidth - 2.1f) : 4.2f;
                                _autoDriveManualOffset = Mathf.Clamp(_lateralOffset + Mathf.Sign(dx) * 3.1f, -maxLat, maxLat);
                                _autoDriveManualOverrideTimer = 1.5f;
                                _touchSwipeStartPos = pos;
                                if (!isGrounded && _airTime > 0.05f)
                                    _steerInput = dx > 0f ? 1f : -1f;
                            }
                        }
                    }
                    else
                    {
                        _touchSwipeArmed = false;
                    }
                    _prevMouseLeftDown = mousePressed;
                }

                var tdKb = Keyboard.current;
                if (tdKb != null)
                {
                    // PC Keyboard mirror:
                    // Hold W / UpArrow = Gas & Auto-Drive (Double-Tap W or press Space / LeftShift = Nitro / Shockwave!)
                    // Hold S / DownArrow = Drift + Auto-Drive (Double-Tap S or press E / F = 360° Spin / Weapon!)
                    // Release all keys = Bike brakes smoothly to 0 km/h!
                    if (tdKb.sKey.wasPressedThisFrame || tdKb.downArrowKey.wasPressedThisFrame)
                        HandleAsphaltLeftPressDown();
                    if (tdKb.sKey.isPressed || tdKb.downArrowKey.isPressed)
                        leftHeld = true;

                    if (tdKb.eKey.wasPressedThisFrame || tdKb.fKey.wasPressedThisFrame)
                        TryTriggerAsphalt360Spin();

                    if (tdKb.wKey.wasPressedThisFrame || tdKb.upArrowKey.wasPressedThisFrame)
                        HandleAsphaltRightPressDown();
                    if (tdKb.wKey.isPressed || tdKb.upArrowKey.isPressed)
                        rightHeld = true;

                    if (tdKb.spaceKey.wasPressedThisFrame || tdKb.leftShiftKey.wasPressedThisFrame || tdKb.nKey.wasPressedThisFrame)
                    {
                        rightHeld = true;
                        TryActivateManualNitro();
                    }
                    if (tdKb.spaceKey.isPressed || tdKb.leftShiftKey.isPressed)
                        rightHeld = true;

                    float kbNudge = 0f;
                    if (tdKb.aKey.isPressed || tdKb.leftArrowKey.isPressed) kbNudge -= 1f;
                    if (tdKb.dKey.isPressed || tdKb.rightArrowKey.isPressed) kbNudge += 1f;
                    if (Mathf.Abs(kbNudge) > 0.1f)
                    {
                        rightHeld = true;
                        userNudging = true;
                        float maxLat = _track != null ? Mathf.Max(2.5f, _track.HalfTrackWidth - 2.1f) : 4.2f;
                        _autoDriveManualOffset = Mathf.Clamp(_lateralOffset + kbNudge * 3.4f, -maxLat, maxLat);
                        _autoDriveManualOverrideTimer = 0.9f;
                        if (!isGrounded && _airTime > 0.05f)
                            _steerInput = kbNudge;
                    }
                }

                _isLeftScreenTouchHeld = leftHeld;
                _isRightScreenTouchHeld = rightHeld;
                // CRITICAL: Bike ONLY drives & auto-steers while the user is actively touching/holding the screen!
                // When user lifts all fingers, _isHoldingInput becomes false -> bike brakes smoothly to 0 km/h!
                _isHoldingInput = leftHeld || rightHeld || _isRightNitroHudHeld || _isAtkHudHeld || _isBrakeDriftButtonHeld;
                _isThumbDragging = false;

                if (!userNudging && _autoDriveManualOverrideTimer > 0f)
                    _autoDriveManualOverrideTimer = Mathf.Max(0f, _autoDriveManualOverrideTimer - dt);

                _autoDriveDecisionTimer -= dt;
                if (_autoDriveDecisionTimer <= 0f)
                {
                    _autoDriveDecisionTimer = 0.10f;
                    _autoDriveTargetLat = ComputeSmartAutoPilotLateralTarget();
                }

                _autoDriveDesiredLat = _autoDriveManualOverrideTimer > 0f
                    ? Mathf.Lerp(_autoDriveTargetLat, _autoDriveManualOffset, Mathf.Clamp01(_autoDriveManualOverrideTimer / 0.65f))
                    : _autoDriveTargetLat;

                _touchDriveLaneIndex = _autoDriveDesiredLat < -1.4f ? -1 : (_autoDriveDesiredLat > 1.4f ? 1 : 0);
                if (Mathf.Abs(_autoDriveDesiredLat - _lateralOffset) > 0.45f)
                    _driftSideSign = _autoDriveDesiredLat >= _lateralOffset ? 1f : -1f;

                float latErr = _autoDriveDesiredLat - _lateralOffset;
                float autoSteer = isGrounded
                    ? Mathf.Clamp(latErr * 0.36f, -1f, 1f)
                    : Mathf.MoveTowards(_steerInput, 0f, dt * 1.8f);
                _steerInput = Mathf.Lerp(_steerInput, autoSteer, Mathf.Clamp01(dt * 10.5f));
                return;
            }

            bool holding = false;
            float rawSteer = 0f;
            bool thumbVis = false;
            float steerRangePx = Mathf.Max(115f, Screen.width * BikeRunSettings.GetThumbSteerScreenFraction());

            var touch = Touchscreen.current;
            if (touch != null)
            {
                bool found = false;
                foreach (var t in touch.touches)
                {
                    if (!t.press.isPressed) continue;
                    int tid = t.touchId.ReadValue();
                    if (_activeTouchId != tid && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(tid))
                        continue;

                    Vector2 pos = t.position.ReadValue();
                    holding = true;
                    thumbVis = true;

                    if (_activeTouchId != tid)
                    {
                        _activeTouchId = tid;
                        _thumbAnchorScreen = pos;
                    }

                    _thumbCurrentScreen = pos;
                    rawSteer = ComputeCurvedAnchorSteer(pos.x, steerRangePx);
                    found = true;
                    break;
                }
                if (!found) _activeTouchId = -1;
            }

            var mouse = Mouse.current;
            if (!holding && mouse != null)
            {
                if (mouse.leftButton.isPressed)
                {
                    bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                    if (!overUi || _mouseDragging)
                    {
                        Vector2 pos = mouse.position.ReadValue();
                        holding = true;
                        thumbVis = true;

                        if (!_mouseDragging)
                        {
                            _mouseDragging = true;
                            _thumbAnchorScreen = pos;
                        }

                        _thumbCurrentScreen = pos;
                        rawSteer = ComputeCurvedAnchorSteer(pos.x, steerRangePx);
                    }
                }
                else
                {
                    _mouseDragging = false;
                }
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed || kb.spaceKey.isPressed)
                    holding = true;
                if (kb.leftShiftKey.wasPressedThisFrame || kb.nKey.wasPressedThisFrame)
                    TryActivateManualNitro();
                if ((kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) && BikeRunGameManager.Instance != null)
                    BikeRunGameManager.Instance.TryFireHeldTacticalItem();

                float keySteer = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keySteer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keySteer += 1f;
                if (Mathf.Abs(keySteer) > 0.01f)
                    rawSteer = keySteer;
            }

            _isHoldingInput = holding;
            _isThumbDragging = thumbVis;
            _steerInput = Mathf.Lerp(_steerInput, rawSteer, Mathf.Clamp01(dt * 9.5f));
        }

        private void HandleAsphaltRightPressDown()
        {
            bool doubleTapRight = (Time.unscaledTime - _rightLastTapTime) <= 0.42f;
            _rightLastTapTime = Time.unscaledTime;
            if (doubleTapRight)
            {
                TryActivateManualNitro();
            }
        }

        private void HandleAsphaltLeftPressDown()
        {
            // Authentic Asphalt 9 Brake Tap: cuts Stage-1 Nitro saving remaining Nitro bar!
            CancelStage1NitroAndRefundUnused();

            bool doubleTapLeft = (Time.unscaledTime - _leftLastTapTime) <= 0.40f;
            _leftLastTapTime = Time.unscaledTime;
            if (doubleTapLeft)
            {
                _leftLastTapTime = -10f;
                TryTriggerAsphalt360Spin();
            }
        }

        private bool ReadRawHoldForCountdown()
        {
            if (_isCountdownRevButtonHeld || _isBrakeDriftButtonHeld) return true;
            var touch = Touchscreen.current;
            if (touch != null)
            {
                foreach (var t in touch.touches)
                {
                    if (t.press.isPressed) return true;
                }
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi) return true;
            }
            var kb = Keyboard.current;
            if (kb != null && (kb.wKey.isPressed || kb.upArrowKey.isPressed || kb.spaceKey.isPressed))
                return true;
            return false;
        }

        private float ComputeCurvedAnchorSteer(float currentX, float steerRangePx)
        {
            float dx = currentX - _thumbAnchorScreen.x;
            float maxDrift = steerRangePx * 1.15f;

            if (dx > maxDrift)
            {
                _thumbAnchorScreen.x = currentX - maxDrift;
                dx = maxDrift;
            }
            else if (dx < -maxDrift)
            {
                _thumbAnchorScreen.x = currentX + maxDrift;
                dx = -maxDrift;
            }

            float norm = Mathf.Clamp(dx / steerRangePx, -1f, 1f);
            if (Mathf.Abs(norm) < 0.08f) return 0f;

            float remapped = Mathf.InverseLerp(0.08f, 1f, Mathf.Abs(norm));
            float curved = Mathf.Pow(remapped, 1.65f);
            return Mathf.Sign(norm) * curved;
        }

        private void SimulateSmoothFree3DBike(float dt)
        {
            if (_track == null) return;

            if (_rampLaunchCooldown > 0f) _rampLaunchCooldown -= dt;
            if (boostTimer > 0f)
            {
                boostTimer -= dt;
                if (boostTimer <= 0f)
                {
                    _isNitroOverdrive = false;
                    _isShockwaveNitro = false;
                }
            }
            if (slowHazardTimer > 0f) slowHazardTimer -= dt;
            if (cryoSlowTimer > 0f) cryoSlowTimer = Mathf.Max(0f, cryoSlowTimer - dt);
            if (_crashWipeoutTimer > 0f)
            {
                _crashWipeoutTimer = Mathf.Max(0f, _crashWipeoutTimer - dt);
                // Riderless bike skids sideways on the asphalt until the rider remounts!
                float skidSpd = new Vector2(_worldVel.x, _worldVel.z).magnitude;
                if (skidSpd > 0.05f)
                {
                    float nextSpd = Mathf.MoveTowards(skidSpd, 0f, 15.5f * dt);
                    _worldVel = _worldVel.normalized * nextSpd;
                    _worldPos.x += _worldVel.x * dt;
                    _worldPos.z += _worldVel.z * dt;
                }
                ProjectOntoSmoothRoadAndApplyBoundary(dt, allowEdgeAssist: true);
                currentSpeed = new Vector2(_worldVel.x, _worldVel.z).magnitude;

                // Lay the bike down onto its side (~76 deg) while crashed, then spring upright during final 0.28s recovery!
                float remountT = Mathf.Clamp01((0.28f - _crashWipeoutTimer) / 0.28f);
                float targetDownLean = Mathf.Lerp(-_crashSideSign * 76f, 0f, remountT * remountT);
                _currentLeanDeg = Mathf.Lerp(_currentLeanDeg, targetDownLean, dt * 13f);
                _headingYawDeg += _crashSideSign * (currentSpeed * 3.8f) * dt;
                ApplyVisualPose();
                return;
            }

            if (!controlsEnabled)
            {
                float spd = new Vector2(_worldVel.x, _worldVel.z).magnitude;
                if (spd > 0.1f)
                {
                    float nextSpd = Mathf.MoveTowards(spd, 0f, 12f * dt);
                    _worldVel = _worldVel.normalized * nextSpd;
                    _worldPos += _worldVel * dt;
                    ProjectOntoSmoothRoadAndApplyBoundary(dt, allowEdgeAssist: true);
                }
                currentSpeed = new Vector2(_worldVel.x, _worldVel.z).magnitude;
                ApplyVisualPose();
                return;
            }

            _nearestSample = _track.Spline.FindClosestSample(_worldPos, _distanceAlongTrack, out _lateralOffset);
            _distanceAlongTrack = _nearestSample.Distance;
            _activeTerrain = slowHazardTimer > 0f ? BikeRunTerrainType.MudHazard : _nearestSample.Terrain;
            TerrainPhysicsProfile terrain = BikeRunSplineTrack.GetTerrainProfile(_activeTerrain);

            Vector3 roadFlatFwd = new Vector3(_nearestSample.Forward.x, 0f, _nearestSample.Forward.z);
            if (roadFlatFwd.sqrMagnitude > 0.01f) roadFlatFwd.Normalize();
            else roadFlatFwd = Vector3.forward;
            float roadYaw = Quaternion.LookRotation(roadFlatFwd, Vector3.up).eulerAngles.y;

            float horizSpeed = new Vector2(_worldVel.x, _worldVel.z).magnitude;
            float speed01 = Mathf.Clamp01(horizSpeed / Mathf.Max(1f, BikeRunProgression.GetMaxSpeed()));

            // Asphalt Brake-to-Drift State Evaluation:
            bool kbDown = Keyboard.current != null && (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed);
            bool wantDrift = (_isBrakeDriftButtonHeld || _isLeftScreenTouchHeld || (BikeRunSettings.AutoDriveEnabled && kbDown))
                             && isGrounded && horizSpeed > 7.5f && !_isShockwaveNitro && _spin360Timer <= 0f;
            if (wantDrift)
            {
                if (!_isDrifting)
                {
                    _isDrifting = true;
                    _driftDurationAccum = 0f;
                    // Pick natural drift slip side from road curve apex, lane offset, or steering!
                    if (Mathf.Abs(_nearestSample.Curvature) > 0.0025f)
                        _driftSideSign = Mathf.Sign(_nearestSample.Curvature);
                    else if (Mathf.Abs(_steerInput) > 0.12f)
                        _driftSideSign = Mathf.Sign(_steerInput);
                    else if (_touchDriveLaneIndex != 0)
                        _driftSideSign = _touchDriveLaneIndex;
                }
                _driftDurationAccum += dt;
                // Aero Brakes part upgrade directly boosts Drift Nitro Charge Rate (+32..+48 Nitro/sec)!
                float brakeBonus = 1f + BikeRunProgression.BrakesLevel * 0.045f;
                AddNitro(34f * brakeBonus * dt);
            }
            else if (_isDrifting)
            {
                // Release Drift -> Asphalt Micro-Drift Exit Surge if held >= 0.45s!
                _isDrifting = false;
                if (_driftDurationAccum >= 0.45f && isGrounded)
                {
                    RegisterComboAction();
                    raceBonusPoints += 60;
                    AddNitro(8f);
                    TriggerBoostPad(0.75f, 3.6f);
                }
                _driftDurationAccum = 0f;
            }

            float targetSlipVis = _isDrifting ? (_driftSideSign * 26f) : (_meleeLungeVisualTimer > 0f ? (_meleeLungeSideSign * 16f) : 0f);
            _driftSlipVisualDeg = Mathf.Lerp(_driftSlipVisualDeg, targetSlipVis, dt * 11.5f);

            if (BikeRunSettings.AutoDriveEnabled)
            {
                // Precision Auto-Steer ONLY while user is actively holding touch & moving! When idle, bike stays stopped!
                if (IsActivelyDriving && horizSpeed > 0.8f)
                {
                    float latDelta = _autoDriveDesiredLat - _lateralOffset;
                    float laneConvergeYaw = Mathf.Clamp(latDelta * 6.8f * BikeRunSettings.GetTurnRateMultiplier(), -28f, 28f);
                    float targetAutoYaw = roadYaw + (isGrounded ? laneConvergeYaw : 0f);
                    _headingYawDeg = Mathf.LerpAngle(_headingYawDeg, targetAutoYaw, dt * (isGrounded ? 12.5f : 5.5f));
                }
            }
            else
            {
                // Calm, controllable Manual 1-Thumb Yaw steering + Aero Brakes Carving Upgrade + Smart Steering Edge Cushion
                float brakeTurnBonus = BikeRunProgression.GetBrakeCarvingTurnBonus();
                float turnRate = Mathf.Lerp(maxTurnRateLowSpeed + brakeTurnBonus * 0.6f, maxTurnRateHighSpeed + brakeTurnBonus, speed01)
                                 * BikeRunSettings.GetTurnRateMultiplier();
                float moveScale = Mathf.Clamp01(horizSpeed / 2.5f);
                float airScale = isGrounded ? 1.0f : 0.45f;
                _headingYawDeg += _steerInput * turnRate * moveScale * airScale * dt;

                float yawErrToRoad = Mathf.DeltaAngle(_headingYawDeg, roadYaw);
                if (isGrounded && horizSpeed > 3f)
                {
                    float assistWeight = Mathf.Lerp(roadFlowAssist, 0.06f, Mathf.Abs(_steerInput));
                    _headingYawDeg += yawErrToRoad * assistWeight * 2.8f * dt;
                }

                float safeHalfW = _track.HalfTrackWidth - 1.45f;
                float absLat = Mathf.Abs(_lateralOffset);
                float softZoneStart = safeHalfW * 0.68f;
                if (absLat > softZoneStart)
                {
                    float edgeT = Mathf.Clamp01((absLat - softZoneStart) / Mathf.Max(0.5f, safeHalfW - softZoneStart));
                    float latSign = Mathf.Sign(_lateralOffset);
                    float targetSafeYaw = roadYaw - latSign * (edgeT * 10f);
                    _headingYawDeg += Mathf.DeltaAngle(_headingYawDeg, targetSafeYaw) * (edgeT * 6.5f) * dt;
                }

                float clampedDiff = Mathf.Clamp(Mathf.DeltaAngle(roadYaw, _headingYawDeg), -46f, 46f);
                _headingYawDeg = roadYaw + clampedDiff;
            }

            Vector3 fwd = BikeFlatForward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            float fwdSpeed = Vector3.Dot(_worldVel, fwd);
            float sideSpeed = Vector3.Dot(_worldVel, right);

            // Apply Bike Special Perks & 4-Part Tire Grip upgrades!
            BikePerkType activePerk = BikeRunProgression.CurrentBike.Perk;
            float effectiveTerrainSpeed = terrain.SpeedMultiplier;
            float effectiveTerrainGrip = terrain.GripMultiplier * BikeRunProgression.GetTireGripBonus();

            if (activePerk == BikePerkType.OffRoadGrip &&
                (_activeTerrain == BikeRunTerrainType.GravelDirt || _activeTerrain == BikeRunTerrainType.DesertSand || _activeTerrain == BikeRunTerrainType.MudHazard))
            {
                effectiveTerrainSpeed = Mathf.Max(effectiveTerrainSpeed, 0.99f);
                effectiveTerrainGrip *= 1.30f;
            }
            else if (activePerk == BikePerkType.IceCarver && _activeTerrain == BikeRunTerrainType.SnowIce)
            {
                effectiveTerrainSpeed = 1.02f;
                effectiveTerrainGrip = Mathf.Max(effectiveTerrainGrip, 1.15f);
            }
            effectiveTerrainGrip = Mathf.Clamp(effectiveTerrainGrip, 0.35f, 1.45f);

            float draftBonus = isDrafting ? (activePerk == BikePerkType.SlipstreamPro ? 4.4f : 3.0f) : 0f;
            float feverBonus = IsFeverActive ? 4.8f : 0f;
            int sprintModLv = (BikeRunGameManager.Instance != null && BikeRunGameManager.Instance.IsFinalSprint)
                ? BikeRunProgression.GetActiveModLevel(TacticalModType.FinalSprintJet)
                : 0;
            float sprintSpdBonus = sprintModLv > 0 ? (0.8f + sprintModLv * 0.4f) : 0f;
            float baseMax = BikeRunProgression.GetMaxSpeed() * effectiveTerrainSpeed * (IsCryoSlowed ? 0.66f : 1.0f);
            if (_isDrifting)
                baseMax *= 0.84f; // Controlled cornering drift trim while rapidly charging Nitro!
            float maxSpeed = baseMax + draftBonus + feverBonus + sprintSpdBonus + (boostTimer > 0f ? _boostExtraSpeed : 0f);
            float accel = BikeRunProgression.GetAcceleration() * (IsBoosting ? 1.55f : (isDrafting ? 1.28f : 1f));
            float slopeGravity = -Mathf.Sin(_nearestSample.SlopePitchDeg * Mathf.Deg2Rad) * 5.2f;

            if (isGrounded)
            {
                if (IsActivelyDriving)
                {
                    if (!BikeRunSettings.AutoDriveEnabled && nitroCharge >= 100f && !IsNitroOverdrive)
                        ActivateNitroOverdrive(1.0f, shockwave: false);

                    float rate = (_isDrifting && fwdSpeed > maxSpeed) ? 14.5f : (accel + Mathf.Max(0f, slopeGravity));
                    fwdSpeed = Mathf.MoveTowards(fwdSpeed, maxSpeed, rate * dt);
                }
                else
                {
                    // Finger released -> ZERO auto-throttle (even if Boost/Nitro/Fever timers were active)!
                    // Rapidly bleed active boost timers & apply responsive brake-caliper deceleration to a full 0 km/h stop!
                    if (boostTimer > 0f) boostTimer = Mathf.Max(0f, boostTimer - dt * 2.2f);
                    if (feverTimer > 0f) feverTimer = Mathf.Max(0f, feverTimer - dt * 1.8f);
                    float decel = (21.5f * terrain.DragMultiplier) + Mathf.Max(0f, fwdSpeed) * 0.55f;
                    fwdSpeed = Mathf.MoveTowards(fwdSpeed, 0f, decel * dt);
                    if (fwdSpeed < 0.12f) fwdSpeed = 0f;
                }

                float gripDamp = Mathf.Lerp(4.0f, 15.5f, Mathf.Clamp01(effectiveTerrainGrip));
                sideSpeed = Mathf.Lerp(sideSpeed, 0f, Mathf.Clamp01(dt * gripDamp));
                if (fwdSpeed <= 0.01f) sideSpeed = 0f;
            }
            else
            {
                if (IsActivelyDriving)
                    fwdSpeed = Mathf.Max(fwdSpeed, 8.5f);
                else
                    fwdSpeed = Mathf.MoveTowards(fwdSpeed, 0f, 9.5f * dt);
                sideSpeed = Mathf.Lerp(sideSpeed, 0f, dt * 2.5f);
            }

            if (isGrounded && _isHoldingInput && fwdSpeed < 4.5f)
                fwdSpeed = Mathf.MoveTowards(fwdSpeed, 5.5f, 12f * dt);

            _worldVel = fwd * fwdSpeed + right * sideSpeed;
            _worldPos.x += _worldVel.x * dt;
            _worldPos.z += _worldVel.z * dt;

            ProjectOntoSmoothRoadAndApplyBoundary(dt, allowEdgeAssist: true);

            currentSpeed = new Vector2(_worldVel.x, _worldVel.z).magnitude;

            float targetLean = _isDrifting
                ? (-_driftSideSign * (maxLeanAngleDeg * 0.94f))
                : (isGrounded
                    ? Mathf.Clamp((-_steerInput * maxLeanAngleDeg - _nearestSample.Curvature * 260f) * (0.35f + 0.65f * speed01), -maxLeanAngleDeg, maxLeanAngleDeg)
                    : Mathf.Clamp(-_steerInput * 18f, -18f, 18f));
            _currentLeanDeg = Mathf.Lerp(_currentLeanDeg, targetLean, dt * 9.5f);

            float springForce = -_suspensionBounce * 110f - _suspensionBounceVel * 14f;
            _suspensionBounceVel += springForce * dt;
            _suspensionBounce = Mathf.Clamp(_suspensionBounce + _suspensionBounceVel * dt, -0.22f, 0.12f);

            ApplyVisualPose();
        }

        private void ProjectOntoSmoothRoadAndApplyBoundary(float dt, bool allowEdgeAssist)
        {
            float prevRoadY = _nearestSample.Position.y;
            _nearestSample = _track.Spline.FindClosestSample(_worldPos, _distanceAlongTrack, out _lateralOffset);
            _distanceAlongTrack = _nearestSample.Distance;

            float safeHalfW = _track.HalfTrackWidth - 1.45f;
            if (allowEdgeAssist && Mathf.Abs(_lateralOffset) > safeHalfW)
            {
                float clampedLat = Mathf.Sign(_lateralOffset) * safeHalfW;
                Vector3 roadPos = _nearestSample.Position + _nearestSample.Right * clampedLat;
                _worldPos.x = roadPos.x;
                _worldPos.z = roadPos.z;
                _lateralOffset = clampedLat;

                Vector3 roadFlatFwd = new Vector3(_nearestSample.Forward.x, 0f, _nearestSample.Forward.z).normalized;
                float minEdgeKeep = IsActivelyDriving ? 4.5f : 0f;
                float keepSpeed = Mathf.Max(minEdgeKeep, Vector3.Dot(_worldVel, roadFlatFwd) * 0.92f);
                _worldVel = roadFlatFwd * keepSpeed;
            }

            Vector3 surfacePoint = _nearestSample.Position + _nearestSample.Right * _lateralOffset;
            float surfaceY = surfacePoint.y;
            float roadSlopeVelY = (surfaceY - prevRoadY) / Mathf.Max(0.001f, dt);

            if (isGrounded)
            {
                _heightAboveRoad = 0f;
                _airTime = 0f;
                _airWhipDeg = Mathf.Lerp(_airWhipDeg, 0f, dt * 16f);
                _whipScoredThisJump = false;
                _worldPos.y = surfaceY + rideHeight + _suspensionBounce;
                _slopePitchDeg = Mathf.LerpAngle(_slopePitchDeg, _nearestSample.SlopePitchDeg, dt * 11f);
                _airPitchOffsetDeg = Mathf.LerpAngle(_airPitchOffsetDeg, 0f, dt * 14f);

                // Smooth Realistic Aero Ramp Launch (NO backflips!)
                if (controlsEnabled && _rampLaunchCooldown <= 0f && _nearestSample.IsRampLip && currentSpeed > 9.5f)
                {
                    _rampLaunchCooldown = 0.85f;
                    isGrounded = false;
                    _airTime = 0f;
                    _whipScoredThisJump = false;

                    float jumpMult = BikeRunProgression.GetJumpBoostFactor();
                    _verticalVel = Mathf.Clamp(Mathf.Max(roadSlopeVelY, 4.2f) * (1.20f * jumpMult) + 2.6f, 6.8f, 12.6f);
                }
            }
            else
            {
                _airTime += dt;
                _verticalVel -= gravityStrength * dt;
                _heightAboveRoad += (_verticalVel - roadSlopeVelY) * dt;
                _worldPos.y = surfaceY + rideHeight + Mathf.Max(0f, _heightAboveRoad);

                // Pro BMX / Moto Mid-Air Aero Tail-Whip when steering sideways in flight!
                if (controlsEnabled && _airTime > 0.08f && _verticalVel > -4.2f)
                {
                    float desiredWhip = Mathf.Clamp(_steerInput * 31f, -31f, 31f);
                    _airWhipDeg = Mathf.Lerp(_airWhipDeg, desiredWhip, dt * 9.0f);
                    if (!_whipScoredThisJump && Mathf.Abs(_airWhipDeg) >= 16.5f)
                    {
                        _whipScoredThisJump = true;
                        aeroWhipCount++;
                        int gyroLv = BikeRunProgression.GetActiveModLevel(TacticalModType.AeroGyro);
                        float gyroMult = gyroLv > 0 ? (1.20f + gyroLv * 0.10f) : 1.0f;
                        raceBonusPoints += Mathf.RoundToInt(120f * gyroMult);
                        AddNitro(20f * gyroMult);
                        RegisterComboAction();
                        if (BikeRunVfxManager.Instance != null)
                            BikeRunVfxManager.Instance.SpawnCoinBurst(_worldPos + Vector3.up * 0.45f);
                        OnAeroWhip?.Invoke();
                    }
                }
                else
                {
                    _airWhipDeg = Mathf.Lerp(_airWhipDeg, 0f, dt * 13f);
                }

                // Realistic Pro-Downhill Jump Attitude: nose up gently on rise, level out smoothly on descent!
                float targetAirPitch = _verticalVel > 0f ? -9f : 5f;
                _airPitchOffsetDeg = Mathf.LerpAngle(_airPitchOffsetDeg, targetAirPitch, dt * 6f);

                if (_heightAboveRoad <= 0f)
                {
                    _heightAboveRoad = 0f;
                    _worldPos.y = surfaceY + rideHeight;
                    isGrounded = true;
                    HandleCleanTouchdown();
                }
            }
        }

        private void HandleCleanTouchdown()
        {
            _suspensionBounceVel = -Mathf.Clamp(Mathf.Abs(_verticalVel) * 0.24f, 0.8f, 2.8f);
            _verticalVel = 0f;

            if (_airTime > 0.30f && controlsEnabled)
            {
                cleanLandingCount++;
                int gyroLv = BikeRunProgression.GetActiveModLevel(TacticalModType.AeroGyro);
                float gyroMult = gyroLv > 0 ? (1.20f + gyroLv * 0.10f) : 1.0f;
                raceBonusPoints += Mathf.RoundToInt(75f * gyroMult);
                AddNitro(22f * gyroMult);

                // Smooth downhill pump speed burst on landing ONLY when player is actively holding throttle!
                if (IsActivelyDriving)
                {
                    Vector3 fwd = BikeFlatForward;
                    float pumpBurst = BikeRunProgression.GetLandingPumpSpeedBonus() * gyroMult;
                    _worldVel = fwd * Mathf.Min(currentSpeed + pumpBurst, BikeRunProgression.GetMaxSpeed() + 4.2f);
                }
                OnCleanLanding?.Invoke();
            }
        }

        private void ApplyVisualPose()
        {
            float crashDrop = _crashWipeoutTimer > 0f ? (Mathf.Clamp01(Mathf.Abs(_currentLeanDeg) / 76f) * 0.42f) : 0f;
            transform.position = _worldPos - Vector3.up * crashDrop;
            float bankVisual = isGrounded ? _nearestSample.BankAngleDeg * 0.65f : 0f;
            float spin360Yaw = 0f;
            if (_spin360Timer > 0f && _spin360Duration > 0.05f)
            {
                float t = 1f - Mathf.Clamp01(_spin360Timer / _spin360Duration);
                spin360Yaw = _spin360Dir * Mathf.SmoothStep(0f, 360f, t);
            }
            Quaternion yawRot = Quaternion.Euler(0f, _headingYawDeg + _airWhipDeg + _driftSlipVisualDeg + spin360Yaw, 0f);
            Quaternion localRot = Quaternion.Euler(_slopePitchDeg + _airPitchOffsetDeg, 0f, _currentLeanDeg + bankVisual - _airWhipDeg * 0.35f);
            transform.rotation = yawRot * localRot;
        }

        private void UpdateVisuals(float dt)
        {
            float wheelDeg = (currentSpeed / 0.695f) * Mathf.Rad2Deg * dt;
            if (_frontWheelMesh != null) _frontWheelMesh.Rotate(Vector3.right, wheelDeg, Space.Self);
            if (_rearWheelMesh != null) _rearWheelMesh.Rotate(Vector3.right, wheelDeg, Space.Self);

            if (_pedalier != null && controlsEnabled && currentSpeed > 0.1f)
            {
                float crankSpeed = (IsActivelyDriving && isGrounded && !_isDrifting) ? (210f + currentSpeed * 18f) : (currentSpeed * 6f);
                _pedalier.Rotate(Vector3.left, crankSpeed * dt, Space.Self);
            }

            // Counter-steer handlebars realistically into the drift!
            float desiredSteerVis = _isDrifting
                ? (-_driftSideSign * 22f)
                : Mathf.Clamp(_steerInput * 24f, -24f, 24f);
            _currentSteerVisualDeg = Mathf.Lerp(_currentSteerVisualDeg, desiredSteerVis, dt * 11f);
            if (_handlePivot != null)
            {
                Vector3 e = _handlePivot.localEulerAngles;
                _handlePivot.localEulerAngles = new Vector3(e.x, _currentSteerVisualDeg, e.z);
            }

            bool emitTrail = controlsEnabled && (IsBoosting || _isDrifting || isDrafting || Mathf.Abs(_currentLeanDeg) > 17f);
            SetTrails(emitTrail);

            if (_dustVfx != null)
            {
                var em = _dustVfx.emission;
                em.enabled = controlsEnabled && isGrounded && currentSpeed > 6.5f;
                var main = _dustVfx.main;
                main.startColor = _activeTerrain == BikeRunTerrainType.SnowIce
                    ? new Color(0.95f, 0.98f, 1f, 0.65f)
                    : (_activeTerrain == BikeRunTerrainType.DesertSand
                        ? new Color(0.94f, 0.78f, 0.50f, 0.55f)
                        : (_activeTerrain == BikeRunTerrainType.MudHazard
                            ? new Color(0.45f, 0.30f, 0.16f, 0.75f)
                            : new Color(0.90f, 0.88f, 0.84f, 0.40f)));
            }

            if (_boostVfx != null)
            {
                var em = _boostVfx.emission;
                em.enabled = controlsEnabled && IsBoosting;
                if (IsBoosting)
                {
                    var bm = _boostVfx.main;
                    bm.startColor = IsShockwaveNitro
                        ? new Color(0.86f, 0.24f, 1.0f, 1f) * 2.5f
                        : (IsFeverActive
                            ? new Color(1.0f, 0.82f, 0.16f, 1f) * 2.2f
                            : new Color(0.14f, 0.92f, 1.0f, 1f) * 2.2f);
                }
            }

            if (_driftSparkVfx != null)
            {
                var em = _driftSparkVfx.emission;
                em.enabled = controlsEnabled && isGrounded && (_isDrifting || (currentSpeed > 13f && Mathf.Abs(_currentLeanDeg) > 16.5f));
            }

            if (_draftVfx != null)
            {
                var em = _draftVfx.emission;
                em.enabled = controlsEnabled && isDrafting;
            }

            // Update Combo, Fever & Powerup Timers + Magnet Coin Attraction!
            if (controlsEnabled)
            {
                if (comboTimer > 0f)
                {
                    comboTimer -= dt;
                    if (comboTimer <= 0f) comboCount = 0;
                }
                if (feverTimer > 0f)
                {
                    feverTimer -= dt;
                    if (feverTimer <= 0f) { feverTimer = 0f; comboCount = 0; }
                }
                if (magnetTimer > 0f) magnetTimer = Mathf.Max(0f, magnetTimer - dt);
                if (shieldTimer > 0f) shieldTimer = Mathf.Max(0f, shieldTimer - dt);
                if (overclockTimer > 0f) overclockTimer = Mathf.Max(0f, overclockTimer - dt);

                if (_vehicleVisuals != null)
                {
                    _vehicleVisuals.SetShieldVisual(HasShield, overclockTimer > 0f);
                    _vehicleVisuals.SetFeverVisual(IsFeverActive);
                }

                // Smooth Magnet pull (14m..20m active Magnet from Arsenal Lab OR 5.5m..9.5m passive Vortex Magnet Chip!)
                int vortexLv = BikeRunProgression.GetActiveModLevel(TacticalModType.VortexMagnet);
                int magArsenalLv = BikeRunProgression.GetArsenalLevel(BikeRunPowerupType.Magnet);
                float activeMagRad = 14.0f + (magArsenalLv - 1) * 1.5f;
                float pullRadius = HasMagnet ? activeMagRad : (vortexLv > 0 ? (4.5f + vortexLv * 1.0f) : 0f);
                if (pullRadius > 0.5f && _track != null)
                {
                    float pullSqr = pullRadius * pullRadius;
                    var coins = _track.Coins;
                    Vector3 targetPos = transform.position + Vector3.up * 0.7f;
                    for (int i = 0; i < coins.Count; i++)
                    {
                        var c = coins[i];
                        if (c == null || c.collected || !c.gameObject.activeInHierarchy) continue;
                        Vector3 diff = targetPos - c.transform.position;
                        if (diff.sqrMagnitude < pullSqr)
                        {
                            c.PullToward(targetPos, (HasMagnet ? 42f : 30f) * dt);
                        }
                    }
                }
            }
        }

        private void SetTrails(bool on)
        {
            if (_trails == null) return;
            for (int i = 0; i < _trails.Length; i++)
            {
                if (_trails[i] != null) _trails[i].emitting = on;
            }
        }

        private void CreateSubtleVfx()
        {
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Sprites/Default");

            Texture2D softDotTex = CreateSoftDotTexture(64);
            Texture2D streakTex = CreateWindStreakTexture(96, 24);
            Texture2D starTex = BikeRunVfxManager.CreateFourPointStarTexture(96);

            _dustVfx = CreateParticleChild("RearTireDustVFX", new Vector3(0f, -0.55f, -1.15f), 0.38f, 1.6f, 0.15f, 0.34f,
                new Color(0.95f, 0.93f, 0.88f, 0.40f), 24f, particleShader, softDotTex, stretched: false, additive: false);
            _boostVfx = CreateParticleChild("NitroAfterburnerVFX", new Vector3(0f, -0.10f, -1.25f), 0.24f, 11.5f, 0.14f, 0.28f,
                new Color(0.16f, 0.92f, 1.0f, 1f) * 2.2f, 78f, particleShader, streakTex, stretched: true, additive: true);
            _draftVfx = CreateParticleChild("SlipstreamVFX", new Vector3(0f, 0.85f, 1.8f), 0.26f, 9.0f, 0.05f, 0.10f,
                new Color(0.8f, 0.95f, 1f, 0.8f) * 1.4f, 30f, particleShader, streakTex, stretched: true, additive: true);
            _driftSparkVfx = CreateParticleChild("CornerDriftSparksVFX", new Vector3(0f, -0.58f, -0.95f), 0.26f, 7.5f, 0.11f, 0.22f,
                new Color(1.0f, 0.72f, 0.16f, 1f) * 2.2f, 48f, particleShader, starTex, stretched: true, additive: true);
        }

        private ParticleSystem CreateParticleChild(string name, Vector3 localPos, float life, float spd, float minSz, float maxSz,
            Color col, float rate, Shader sh, Texture2D tex, bool stretched, bool additive = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            if (stretched) go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Emit backward like real wind!

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = life;
            main.startSpeed = spd;
            main.startSize = new ParticleSystem.MinMaxCurve(minSz, maxSz);
            main.startColor = col;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var em = ps.emission;
            em.rateOverTime = rate;
            em.enabled = false;

            var shape = ps.shape;
            shape.shapeType = stretched ? ParticleSystemShapeType.Box : ParticleSystemShapeType.Sphere;
            if (stretched) shape.scale = new Vector3(0.45f, 0.35f, 0.15f);
            else shape.radius = 0.20f;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (stretched)
            {
                pr.renderMode = ParticleSystemRenderMode.Stretch;
                pr.lengthScale = 4.2f;
                pr.velocityScale = 0.08f;
            }
            if (sh != null)
            {
                if (additive)
                {
                    pr.sharedMaterial = BikeRunVfxManager.CreateAdditiveParticleMaterial(sh, tex);
                }
                else
                {
                    var mat = new Material(sh);
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = 3000;
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetTexture("_BaseMap", tex);
                    mat.mainTexture = tex;
                    pr.sharedMaterial = mat;
                }
            }
            return ps;
        }

        public static Texture2D CreateSoftDotTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D CreateWindStreakTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = Mathf.Abs((y + 0.5f) / height * 2f - 1f);
                float vFade = Mathf.Clamp01(1f - ny * ny);
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f) / width;
                    // Razor-tapered teardrop wind line: soft fade-in at tip, thin tail fade-out
                    float hFade = Mathf.Sin(nx * Mathf.PI);
                    float a = Mathf.Clamp01(vFade * vFade * hFade);
                    px[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == targetName) return child;
                Transform found = FindDeepChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
