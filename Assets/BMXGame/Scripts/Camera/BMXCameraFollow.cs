using System;
using BMXGame.Bike;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BMXGame.CameraSystem
{
    public enum BMXCameraMode
    {
        ChaseFar = 0,
        ChaseClose = 1,
        FirstPersonHelmet = 2,
        HandlebarHood = 3
    }

    /// <summary>
    /// Full GDD Section 8 Camera Switcher System (Zero external package required):
    /// - 4 Presets: Chase Far, Chase Close, First-Person Helmet Cam, Handlebar Hood Cam
    /// - Smooth Ease-In-Out 0.4s Blend when cycling cameras (C key or HUD CAM button)
    /// - Automatic RiderHead hiding in First-Person to avoid mesh clipping
    /// - Smart mid-air flip comfort mode: pulls back slightly during steep 360 flips in First-Person
    /// - SphereCast Deoccluder to prevent ground/wall clipping
    /// - Dynamic FOV (60° -> 76°) scaling with speed and Nitro boost
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BMXCameraFollow : MonoBehaviour
    {
        private const string PrefKey = "SavedCameraIndex";

        public BMXBikeController targetBike;
        public LayerMask deoccluderMask = ~0;

        [Header("Blend & Comfort Settings")]
        public float blendDuration = 0.40f;
        public bool autoThirdPersonOnMidAirFlip = true;

        public BMXCameraMode CurrentMode { get; private set; } = BMXCameraMode.ChaseFar;
        public event Action<BMXCameraMode> OnCameraModeChanged;

        private Camera _cam;
        private Vector3 _currentHeading = Vector3.forward;
        private Vector3 _blendFromPos;
        private Quaternion _blendFromRot;
        private float _blendTimer = 1f;
        private float _firstPersonAirPull;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            int saved = PlayerPrefs.GetInt(PrefKey, 0);
            CurrentMode = (BMXCameraMode)Mathf.Clamp(saved, 0, 3);

            if (targetBike != null)
            {
                Vector3 initFlat = Vector3.ProjectOnPlane(targetBike.transform.forward, Vector3.up);
                if (initFlat.sqrMagnitude > 0.01f) _currentHeading = initFlat.normalized;
            }
        }

        private void Start()
        {
            ApplyHeadVisibility();
            OnCameraModeChanged?.Invoke(CurrentMode);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                CycleCamera();
            }
        }

        public void CycleCamera()
        {
            _blendFromPos = transform.position;
            _blendFromRot = transform.rotation;
            _blendTimer = 0f;

            int next = ((int)CurrentMode + 1) % 4;
            CurrentMode = (BMXCameraMode)next;
            PlayerPrefs.SetInt(PrefKey, next);
            PlayerPrefs.Save();

            ApplyHeadVisibility();
            OnCameraModeChanged?.Invoke(CurrentMode);
        }

        public string GetCurrentModeShortName()
        {
            switch (CurrentMode)
            {
                case BMXCameraMode.ChaseFar: return "CHASE FAR";
                case BMXCameraMode.ChaseClose: return "CHASE CLOSE";
                case BMXCameraMode.FirstPersonHelmet: return "HELMET FP";
                case BMXCameraMode.HandlebarHood: return "HANDLEBAR";
                default: return "CAMERA";
            }
        }

        private void ApplyHeadVisibility()
        {
            if (targetBike == null || targetBike.Model == null) return;
            bool hideHead = CurrentMode == BMXCameraMode.FirstPersonHelmet || CurrentMode == BMXCameraMode.HandlebarHood;
            targetBike.Model.SetHeadVisible(!hideHead || _firstPersonAirPull > 0.35f);
        }

        private void LateUpdate()
        {
            if (targetBike == null) return;

            UpdateHeading();

            bool isFirstPersonMode = CurrentMode == BMXCameraMode.FirstPersonHelmet || CurrentMode == BMXCameraMode.HandlebarHood;
            bool steepAirFlip = autoThirdPersonOnMidAirFlip && !targetBike.IsGrounded
                && Vector3.Angle(targetBike.transform.up, Vector3.up) > 48f;

            float targetPull = (isFirstPersonMode && steepAirFlip) ? 1f : 0f;
            _firstPersonAirPull = Mathf.MoveTowards(_firstPersonAirPull, targetPull, Time.deltaTime * 4.5f);
            if (isFirstPersonMode) ApplyHeadVisibility();

            ComputeTargetPose(CurrentMode, out Vector3 desiredPos, out Quaternion desiredRot, out float baseFov, out float maxFov);

            if (_firstPersonAirPull > 0.01f)
            {
                ComputeTargetPose(BMXCameraMode.ChaseClose, out Vector3 airPos, out Quaternion airRot, out float airBaseFov, out float airMaxFov);
                float smoothPull = Mathf.SmoothStep(0f, 1f, _firstPersonAirPull);
                desiredPos = Vector3.Lerp(desiredPos, airPos, smoothPull);
                desiredRot = Quaternion.Slerp(desiredRot, airRot, smoothPull);
                baseFov = Mathf.Lerp(baseFov, airBaseFov, smoothPull);
                maxFov = Mathf.Lerp(maxFov, airMaxFov, smoothPull);
            }

            if (_blendTimer < 1f)
            {
                _blendTimer = Mathf.Clamp01(_blendTimer + Time.deltaTime / Mathf.Max(0.05f, blendDuration));
                float eased = _blendTimer * _blendTimer * (3f - 2f * _blendTimer); // Ease-In-Out
                transform.position = Vector3.Lerp(_blendFromPos, desiredPos, eased);
                transform.rotation = Quaternion.Slerp(_blendFromRot, desiredRot, eased);
            }
            else
            {
                float posSmooth = isFirstPersonMode && _firstPersonAirPull < 0.05f ? 22f : 11f;
                float rotSmooth = isFirstPersonMode && _firstPersonAirPull < 0.05f ? 18f : 12f;
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * posSmooth);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * rotSmooth);
            }

            // Dynamic FOV (GDD 8.4: 60° -> 75° based on speed + Nitro boost)
            if (_cam != null && targetBike.stats != null)
            {
                float speedT = Mathf.Clamp01(targetBike.ForwardSpeed / Mathf.Max(1f, targetBike.stats.maxSpeed));
                float nitroExtra = targetBike.IsBoosting ? 5.5f : 0f;
                float desiredFov = Mathf.Lerp(baseFov, maxFov, speedT) + nitroExtra;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, desiredFov, Time.deltaTime * 6.5f);
            }
        }

        private void UpdateHeading()
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(targetBike.transform.forward, Vector3.up);
            Vector3 flatVel = Vector3.ProjectOnPlane(targetBike.Body != null ? targetBike.Body.linearVelocity : Vector3.zero, Vector3.up);

            Vector3 desiredHeading = _currentHeading;
            if (!targetBike.IsGrounded && flatVel.sqrMagnitude > 2.5f)
            {
                desiredHeading = flatVel.normalized;
            }
            else if (flatForward.sqrMagnitude > 0.15f)
            {
                desiredHeading = flatForward.normalized;
            }

            _currentHeading = Vector3.Slerp(_currentHeading, desiredHeading, Time.deltaTime * 8.0f).normalized;
        }

        private void ComputeTargetPose(BMXCameraMode mode, out Vector3 pos, out Quaternion rot, out float baseFov, out float maxFov)
        {
            BMXProceduralModel model = targetBike.Model;
            Vector3 bikePos = targetBike.transform.position;
            Vector3 pivotCenter = (model != null && model.targetChase != null) ? model.targetChase.position : (bikePos + Vector3.up * 0.72f);

            switch (mode)
            {
                case BMXCameraMode.ChaseClose:
                {
                    float dist = 3.55f + (targetBike.IsGrounded ? 0f : 1.15f);
                    float height = 1.65f;
                    pos = bikePos - _currentHeading * dist + Vector3.up * height;
                    pos = ApplyDeoccluder(pivotCenter, pos);
                    Vector3 lookPt = bikePos + Vector3.up * 1.05f + _currentHeading * 3.0f;
                    rot = Quaternion.LookRotation(lookPt - pos, Vector3.up);
                    baseFov = 64f;
                    maxFov = 78f;
                    break;
                }
                case BMXCameraMode.FirstPersonHelmet:
                {
                    Transform anchor = (model != null && model.targetHelmet != null) ? model.targetHelmet : targetBike.transform;
                    pos = model != null && model.targetHelmet != null
                        ? anchor.position
                        : targetBike.transform.TransformPoint(new Vector3(0f, 1.50f, 0.16f));
                    Vector3 lookForward = Vector3.Lerp(_currentHeading, targetBike.transform.forward, 0.45f).normalized;
                    rot = Quaternion.LookRotation(lookForward + Vector3.down * 0.10f, Vector3.up);
                    baseFov = 68f;
                    maxFov = 80f;
                    break;
                }
                case BMXCameraMode.HandlebarHood:
                {
                    Transform anchor = (model != null && model.targetHandlebar != null) ? model.targetHandlebar : targetBike.transform;
                    pos = model != null && model.targetHandlebar != null
                        ? anchor.position
                        : targetBike.transform.TransformPoint(new Vector3(0f, 1.12f, 0.44f));
                    Vector3 lookForward = Vector3.Lerp(_currentHeading, targetBike.transform.forward, 0.35f).normalized;
                    rot = Quaternion.LookRotation(lookForward + Vector3.down * 0.06f, Vector3.up);
                    baseFov = 66f;
                    maxFov = 77f;
                    break;
                }
                default: // ChaseFar
                {
                    float dist = 5.65f + (targetBike.IsGrounded ? 0f : 1.55f);
                    float height = 2.45f;
                    pos = bikePos - _currentHeading * dist + Vector3.up * height;
                    pos = ApplyDeoccluder(pivotCenter, pos);
                    Vector3 lookPt = bikePos + Vector3.up * 1.15f + _currentHeading * 2.4f;
                    rot = Quaternion.LookRotation(lookPt - pos, Vector3.up);
                    baseFov = 60f;
                    maxFov = 75f;
                    break;
                }
            }
        }

        private Vector3 ApplyDeoccluder(Vector3 origin, Vector3 desiredPos)
        {
            Vector3 dir = desiredPos - origin;
            float dist = dir.magnitude;
            if (dist < 0.2f) return desiredPos;

            if (Physics.SphereCast(origin, 0.25f, dir / dist, out RaycastHit hit, dist, deoccluderMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && !hit.collider.transform.IsChildOf(targetBike.transform))
                {
                    return origin + (dir / dist) * Mathf.Max(1.2f, hit.distance - 0.35f);
                }
            }
            return desiredPos;
        }

        public void SnapToTarget()
        {
            if (targetBike == null) return;
            Vector3 flatForward = Vector3.ProjectOnPlane(targetBike.transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.01f) _currentHeading = flatForward.normalized;

            ComputeTargetPose(CurrentMode, out Vector3 p, out Quaternion r, out _, out _);
            transform.SetPositionAndRotation(p, r);
            _blendTimer = 1f;
        }
    }
}
