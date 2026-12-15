using System;
using BMXGame.Core;
using BMXGame.Data;
using UnityEngine;

namespace BMXGame.Bike
{
    /// <summary>
    /// Arcade Rigidbody BMX Controller tailored for extreme sky-tracks, ramps, and mid-air flips.
    /// Uses clean Unity 6 physics APIs (linearVelocity, linearDamping, angularDamping).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(BMXProceduralModel))]
    public class BMXBikeController : MonoBehaviour
    {
        [Header("Configuration")]
        public BikeStatsSO stats;
        public BMXInputReader inputReader;
        public Transform[] trackWaypoints;
        public float laneOffsetX = -1.6f;
        public LayerMask groundMask = ~0;

        [Header("Ground & Fall Settings")]
        public float groundCheckRadius = 0.25f;
        public float groundCheckDistance = 0.48f;
        public float fallOutLimitY = -18f;

        public Rigidbody Body { get; private set; }
        public BMXProceduralModel Model { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool WasGroundedLastStep { get; private set; }
        public bool CanControl { get; set; } = true;
        public bool IsBoosting => _boostTimer > 0f;
        public bool HasShield { get; private set; }
        public bool HasMagnet => _magnetTimer > 0f;
        public float MagnetRemaining => _magnetTimer;
        public float ForwardSpeed { get; private set; }
        public float SpeedKmh => Mathf.Abs(ForwardSpeed) * 3.6f;
        public Vector3 GroundNormal { get; private set; } = Vector3.up;

        public event Action<string> OnWipeout;
        public event Action<string> OnStatusNotification;

        private Vector3 _checkpointPos;
        private Quaternion _checkpointRot;
        private float _currentLean;
        private float _boostTimer;
        private float _boostBonusSpeed;
        private float _magnetTimer;
        private float _airGraceTimer;
        private float _wipeoutCooldown;
        private float _landingToleranceAngle = 78f;
        private PhysicsMaterial _zeroFrictionMat;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Model = GetComponent<BMXProceduralModel>();

            ConfigurePhysicsBody();
            EnsureDefaultStats();
            ApplyEconomyUpgrades();

            _checkpointPos = transform.position;
            _checkpointRot = transform.rotation;
        }

        public void ApplyEconomyUpgrades()
        {
            if (stats == null) EnsureDefaultStats();
            int lv = BMXEconomySystem.BikeLevel;
            float gddSpeedKmh = BMXEconomySystem.GetSpeedKmh(lv);
            float gddTrickDeg = BMXEconomySystem.GetTrickSpeedDeg(lv);
            float gddGripPts = BMXEconomySystem.GetGripScore(lv);

            // Map 20-level GDD stats smoothly onto responsive sky-track arcade physics
            float lvFrac = (lv - 1) / 19f;
            float basePhysMax = Mathf.Lerp(21.5f, 33.5f, lvFrac);
            float frameBonus = BMXEconomySystem.SelectedFrameIndex * 0.9f;
            stats.maxSpeed = Mathf.Max(basePhysMax + frameBonus, gddSpeedKmh / 3.6f);
            stats.acceleration = Mathf.Lerp(21f, 32f, lvFrac);
            stats.airPitchSpeed = Mathf.Max(260f, gddTrickDeg);
            stats.airYawSpeed = Mathf.Lerp(220f, 340f, lvFrac);
            stats.bunnyHopForce = Mathf.Lerp(8.6f, 10.6f, lvFrac);
            _landingToleranceAngle = Mathf.Lerp(78f, 96f, (gddGripPts - 50f) / 95f);

            if (Model == null) Model = GetComponent<BMXProceduralModel>();
            if (Model != null)
            {
                Model.ApplyModularStyle(
                    BMXEconomySystem.SelectedFrameIndex,
                    BMXEconomySystem.SelectedWheelIndex,
                    BMXEconomySystem.SelectedPaintIndex,
                    BMXEconomySystem.CurrentTier);
            }
        }

        public void ActivateMagnet(float duration)
        {
            _magnetTimer = Mathf.Max(_magnetTimer, duration);
            OnStatusNotification?.Invoke("MAGNET ACTIVE!");
        }

        public void ActivateShield()
        {
            HasShield = true;
            OnStatusNotification?.Invoke("SHIELD EQUIPPED!");
        }

        private void ConfigurePhysicsBody()
        {
            Body.mass = 85f;
            Body.linearDamping = 0.12f;
            Body.angularDamping = 3.5f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // We control rotation manually/semi-kinematically for crisp arcade flips & zero unexpected tip-overs
            Body.constraints = RigidbodyConstraints.FreezeRotation;

            _zeroFrictionMat = new PhysicsMaterial("BMXZeroFriction")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };

            CapsuleCollider capsule = GetComponent<CapsuleCollider>();
            if (capsule == null)
            {
                capsule = gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 2; // Z-axis (front to back)
                capsule.center = new Vector3(0f, 0.42f, 0f);
                capsule.radius = 0.36f;
                capsule.height = 1.45f;
            }
            capsule.material = _zeroFrictionMat;
        }

        private void EnsureDefaultStats()
        {
            if (stats != null) return;
            stats = ScriptableObject.CreateInstance<BikeStatsSO>();
        }

        public void ApplyBikeStats(BikeStatsSO newStats)
        {
            if (newStats == null) return;
            stats = newStats;
            if (Model == null) Model = GetComponent<BMXProceduralModel>();
            Model.BuildIfNeeded(stats.frameColor, stats.riderColor);
            Model.ApplyColors(stats.frameColor, stats.riderColor);
        }

        private void Update()
        {
            if (_wipeoutCooldown > 0f) _wipeoutCooldown -= Time.deltaTime;
            if (_magnetTimer > 0f) _magnetTimer -= Time.deltaTime;
            if (_boostTimer > 0f)
            {
                _boostTimer -= Time.deltaTime;
                if (_boostTimer <= 0f) _boostBonusSpeed = 0f;
            }

            if (CanControl && inputReader != null)
            {
                if (inputReader.RespawnPressedThisFrame)
                {
                    RespawnAtCheckpoint();
                }

                if (inputReader.JumpPressedThisFrame && (IsGrounded || _airGraceTimer > 0f))
                {
                    PerformBunnyHop();
                }
            }

            // Fall out of sky-track detection
            if (transform.position.y < fallOutLimitY)
            {
                TriggerWipeout("FELL OFF TRACK!");
            }

            float steer = (CanControl && inputReader != null) ? inputReader.SteerInput : 0f;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / Mathf.Max(1f, stats.maxSpeed));
            float targetLean = IsGrounded ? (steer * stats.maxLeanAngle * speedRatio) : 0f;
            _currentLean = Mathf.Lerp(_currentLean, targetLean, Time.deltaTime * 10f);

            Model.AnimateVisuals(ForwardSpeed, steer, _currentLean, Time.deltaTime);
        }

        private void FixedUpdate()
        {
            WasGroundedLastStep = IsGrounded;
            CheckGrounded();

            if (IsGrounded)
            {
                _airGraceTimer = 0.14f;

                // Check if player landed upside-down after an incomplete backflip/frontflip!
                if (!WasGroundedLastStep && _wipeoutCooldown <= 0f)
                {
                    float landingAngle = Vector3.Angle(transform.up, GroundNormal);
                    if (landingAngle > _landingToleranceAngle)
                    {
                        if (HasShield)
                        {
                            HasShield = false;
                            _wipeoutCooldown = 1.0f;
                            Quaternion upright = Quaternion.LookRotation(
                                Vector3.ProjectOnPlane(transform.forward, GroundNormal).normalized, GroundNormal);
                            Body.MoveRotation(upright);
                            OnStatusNotification?.Invoke("SHIELD SAVED CRASH!");
                        }
                        else
                        {
                            TriggerWipeout("CRASHED LANDING!");
                            return;
                        }
                    }
                }

                HandleGroundedMovement();
            }
            else
            {
                if (_airGraceTimer > 0f) _airGraceTimer -= Time.fixedDeltaTime;
                HandleAirborneMovement();
            }
        }

        private void CheckGrounded()
        {
            Vector3 frontOrigin = transform.TransformPoint(new Vector3(0f, 0.45f, 0.45f));
            Vector3 rearOrigin = transform.TransformPoint(new Vector3(0f, 0.45f, -0.45f));
            Vector3 centerOrigin = transform.TransformPoint(new Vector3(0f, 0.45f, 0f));

            bool hitFront = Physics.SphereCast(frontOrigin, groundCheckRadius, Vector3.down, out RaycastHit fHit,
                groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore) && fHit.collider.gameObject != gameObject;
            bool hitRear = Physics.SphereCast(rearOrigin, groundCheckRadius, Vector3.down, out RaycastHit rHit,
                groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore) && rHit.collider.gameObject != gameObject;
            bool hitCenter = Physics.SphereCast(centerOrigin, groundCheckRadius, Vector3.down, out RaycastHit cHit,
                groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore) && cHit.collider.gameObject != gameObject;

            IsGrounded = hitFront || hitRear || hitCenter;

            if (IsGrounded)
            {
                Vector3 normalSum = Vector3.zero;
                if (hitFront) normalSum += fHit.normal;
                if (hitRear) normalSum += rHit.normal;
                if (hitCenter) normalSum += cHit.normal;
                GroundNormal = normalSum.sqrMagnitude > 0.001f ? normalSum.normalized : Vector3.up;
            }
            else
            {
                GroundNormal = Vector3.up;
            }
        }

        private void HandleGroundedMovement()
        {
            float throttle = (CanControl && inputReader != null) ? inputReader.ThrottleInput : 0f;

            // Project forward direction onto slope plane
            Vector3 slopeForward = Vector3.ProjectOnPlane(transform.forward, GroundNormal).normalized;
            if (slopeForward.sqrMagnitude < 0.01f) slopeForward = transform.forward;
            Vector3 slopeRight = Vector3.Cross(GroundNormal, slopeForward).normalized;

            Vector3 vel = Body.linearVelocity;
            ForwardSpeed = Vector3.Dot(vel, slopeForward);
            float lateralSpeed = Vector3.Dot(vel, slopeRight);
            float normalSpeed = Vector3.Dot(vel, GroundNormal);

            float effectiveMaxSpeed = stats.maxSpeed + _boostBonusSpeed;

            if (throttle > 0.01f)
            {
                if (ForwardSpeed < effectiveMaxSpeed)
                {
                    ForwardSpeed = Mathf.MoveTowards(ForwardSpeed, effectiveMaxSpeed * throttle,
                        (stats.acceleration + (_boostTimer > 0f ? 28f : 0f)) * Time.fixedDeltaTime);
                }
            }
            else
            {
                // Keep gentle rolling cruise speed so the bike glides smoothly down slopes even when player releases touch!
                float coastTarget = CanControl ? Mathf.Min(ForwardSpeed, 9.5f) : 0f;
                ForwardSpeed = Mathf.MoveTowards(ForwardSpeed, coastTarget, (CanControl ? 4.2f : 18f) * Time.fixedDeltaTime);
            }

            // Kill lateral sliding (crisp bike tire grip!)
            lateralSpeed = Mathf.Lerp(lateralSpeed, 0f, Time.fixedDeltaTime * 16f);

            Body.linearVelocity = slopeForward * ForwardSpeed + slopeRight * lateralSpeed + GroundNormal * normalSpeed;

            // AUTO-FOLLOW TRACK CENTERLINE (No manual steering — bike smoothly curves along road segments!)
            Vector3 desiredForward = ComputeAutoFollowHeading(slopeForward);
            desiredForward = Vector3.ProjectOnPlane(desiredForward, GroundNormal).normalized;
            if (desiredForward.sqrMagnitude < 0.01f) desiredForward = slopeForward;

            Quaternion targetSlopeRot = Quaternion.LookRotation(desiredForward, GroundNormal);
            Body.MoveRotation(Quaternion.Slerp(Body.rotation, targetSlopeRot, Time.fixedDeltaTime * 9.5f));
        }

        private Vector3 ComputeAutoFollowHeading(Vector3 fallbackForward)
        {
            if (trackWaypoints == null || trackWaypoints.Length < 2) return Vector3.forward;

            // Find closest waypoint segment ahead of player
            int bestSeg = 0;
            float bestDistSq = float.MaxValue;
            Vector3 myPos = transform.position;
            Vector3 bestClosest = myPos;

            for (int i = 0; i < trackWaypoints.Length - 1; i++)
            {
                if (trackWaypoints[i] == null || trackWaypoints[i + 1] == null) continue;
                Vector3 a = trackWaypoints[i].position;
                Vector3 b = trackWaypoints[i + 1].position;
                Vector3 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 0.001f ? Mathf.Clamp01(Vector3.Dot(myPos - a, ab) / lenSq) : 0f;
                Vector3 c = a + ab * t;
                float dSq = (myPos - c).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestSeg = i;
                    bestClosest = c;
                }
            }

            // Aim ~14m ahead along the centerline (plus player's clean lane offset) so curves feel buttery smooth!
            Vector3 segA = trackWaypoints[bestSeg].position;
            Vector3 segB = trackWaypoints[bestSeg + 1].position;
            Vector3 segDir = Vector3.ProjectOnPlane(segB - segA, Vector3.up).normalized;
            if (segDir.sqrMagnitude < 0.01f) segDir = fallbackForward;

            Vector3 segRight = Vector3.Cross(Vector3.up, segDir).normalized;
            Vector3 lookAheadPoint = bestClosest + segDir * 14f + segRight * laneOffsetX;

            if (bestSeg + 2 < trackWaypoints.Length && Vector3.Distance(myPos, segB) < 12f && trackWaypoints[bestSeg + 2] != null)
            {
                Vector3 nextDir = Vector3.ProjectOnPlane(trackWaypoints[bestSeg + 2].position - segB, Vector3.up).normalized;
                if (nextDir.sqrMagnitude > 0.01f)
                {
                    Vector3 nextRight = Vector3.Cross(Vector3.up, nextDir).normalized;
                    lookAheadPoint = segB + nextDir * 10f + nextRight * laneOffsetX;
                }
            }

            Vector3 toAim = Vector3.ProjectOnPlane(lookAheadPoint - myPos, Vector3.up);
            return toAim.sqrMagnitude > 0.04f ? toAim.normalized : segDir;
        }

        private void HandleAirborneMovement()
        {
            // Extra snappy arcade gravity so ramps feel punchy instead of floaty
            Body.AddForce(Vector3.down * 7.5f, ForceMode.Acceleration);

            ForwardSpeed = new Vector3(Body.linearVelocity.x, 0f, Body.linearVelocity.z).magnitude;

            float pitchInput = (CanControl && inputReader != null) ? inputReader.AirPitchInput : 0f;

            // Rotate smoothly around bike's local X (Backflip when holding screen!)
            Quaternion deltaPitch = Quaternion.AngleAxis(pitchInput * stats.airPitchSpeed * Time.fixedDeltaTime, Vector3.right);
            Body.MoveRotation(Body.rotation * deltaPitch);
        }

        private void PerformBunnyHop()
        {
            _airGraceTimer = 0f;
            IsGrounded = false;
            Vector3 v = Body.linearVelocity;
            v.y = Mathf.Max(v.y, 0f) + stats.bunnyHopForce;
            Body.linearVelocity = v;
        }

        public void ActivateSpeedBoost(float bonusSpeed, float duration, float upwardKick = 0f)
        {
            _boostBonusSpeed = Mathf.Max(_boostBonusSpeed, bonusSpeed);
            _boostTimer = Mathf.Max(_boostTimer, duration);

            Vector3 forwardDir = transform.forward;
            Vector3 v = Body.linearVelocity;
            float targetSpeed = Mathf.Max(ForwardSpeed + bonusSpeed * 0.75f, stats.maxSpeed + bonusSpeed * 0.6f);
            Vector3 boosted = forwardDir * targetSpeed;
            boosted.y = Mathf.Max(v.y, boosted.y) + upwardKick;
            Body.linearVelocity = boosted;
        }

        public void SetCheckpoint(Vector3 position, Quaternion rotation)
        {
            _checkpointPos = position;
            _checkpointRot = rotation;
        }

        public void TriggerWipeout(string reason)
        {
            if (_wipeoutCooldown > 0f) return;
            _wipeoutCooldown = 1.0f;
            OnWipeout?.Invoke(reason);
            RespawnAtCheckpoint();
        }

        public void RespawnAtCheckpoint()
        {
            _boostTimer = 0f;
            _boostBonusSpeed = 0f;
            _magnetTimer = 0f;
            ForwardSpeed = 0f;

            Vector3 safePos = _checkpointPos + Vector3.up * 0.85f;
            Vector3 flatForward = Vector3.ProjectOnPlane(_checkpointRot * Vector3.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.01f) flatForward = Vector3.forward;
            Quaternion safeRot = Quaternion.LookRotation(flatForward, Vector3.up);

            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(safePos, safeRot);
            Body.position = safePos;
            Body.rotation = safeRot;
        }
    }
}
