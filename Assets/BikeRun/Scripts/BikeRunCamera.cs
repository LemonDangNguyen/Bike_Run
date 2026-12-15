using UnityEngine;

namespace BikeRun
{
    public enum BikeRunCameraMode
    {
        HomeShowcase = 0,
        Racing = 1,
        FinishOrbit = 2,
        RiderShowcase = 3
    }

    /// <summary>
    /// Calm, Cinematic Portrait 9:16 Chase Camera with Micro Camera Shake,
    /// Aero Jump Pullback, Drafting Pull, and Nitro Overdrive FOV Punch!
    /// </summary>
    public class BikeRunCamera : MonoBehaviour
    {
        public BikeRunBikeController targetBike;
        public BikeRunCameraMode mode = BikeRunCameraMode.HomeShowcase;

        [Header("Chase Framing (Portrait 9:16)")]
        public Vector3 baseChaseOffset = new Vector3(0.0f, 3.85f, -8.0f);
        public Vector3 jumpChaseOffset = new Vector3(0.0f, 4.35f, -9.2f);
        public float normalFov = 60f;
        public float boostFov = 71f;

        private Camera _cam;
        private float _orbitAngle = 28f;
        private float _focusAngle = 36f;
        private float _focusHoldTimer;
        private float _airBlend;
        private Vector3 _smoothedForward = Vector3.forward;

        private float _shakeTime;
        private float _shakeDuration;
        private float _shakeIntensity;
        private ParticleSystem _camWindVfx;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = GetComponentInChildren<Camera>();
            CreateCameraWindStreaks();
        }

        private void CreateCameraWindStreaks()
        {
            var go = new GameObject("CameraWindStreaks3D");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 11.5f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Fly from ahead toward camera edges!

            _camWindVfx = go.AddComponent<ParticleSystem>();
            var main = _camWindVfx.main;
            main.startLifetime = 0.36f;
            main.startSpeed = 34f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.startColor = new Color(0.92f, 0.98f, 1f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 60;

            var colLife = _camWindVfx.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;

            var em = _camWindVfx.emission;
            em.rateOverTime = 0f;
            em.enabled = false;

            // Hollow ring around screen perimeter so center of screen stays 100% crystal clear!
            var shape = _camWindVfx.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 4.2f;
            shape.radiusThickness = 0.25f;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.lengthScale = 8.5f;
            pr.velocityScale = 0.06f;

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                Texture2D streakTex = BikeRunBikeController.CreateWindStreakTexture(64, 16);
                var mat = new Material(sh);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BaseMap", streakTex);
                mat.mainTexture = streakTex;
                pr.sharedMaterial = mat;
            }
        }

        public void AddShake(float intensity, float duration)
        {
            if (!BikeRunSettings.CameraShakeEnabled) return;
            if (intensity >= _shakeIntensity || _shakeTime <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeDuration = Mathf.Max(0.05f, duration);
                _shakeTime = _shakeDuration;
            }
        }

        public void FocusRiderSlot(int slot0To3)
        {
            // 0 = Helmet (Front-3/4), 1 = Visor (Front-Face 3/4), 2 = Backpack/Wings (Rear-Back 3/4), 3 = Pro Jersey (Side-Front 3/4)
            _focusAngle = slot0To3 == 0 ? 32f
                : (slot0To3 == 1 ? 18f
                : (slot0To3 == 2 ? 156f : 48f));
            _focusHoldTimer = 4.8f;
        }

        private void LateUpdate()
        {
            if (targetBike == null) return;
            float dt = Time.deltaTime;
            Vector3 bikePos = targetBike.transform.position;

            if (mode == BikeRunCameraMode.HomeShowcase || mode == BikeRunCameraMode.RiderShowcase)
            {
                if (_camWindVfx != null)
                {
                    var em = _camWindVfx.emission;
                    em.enabled = false;
                }
                bool closeRider = mode == BikeRunCameraMode.RiderShowcase;
                if (closeRider && _focusHoldTimer > 0f)
                {
                    _focusHoldTimer -= dt;
                    _orbitAngle = Mathf.LerpAngle(_orbitAngle, _focusAngle, dt * 6.5f);
                }
                else
                {
                    _orbitAngle += (closeRider ? 16f : 14f) * dt;
                }
                float rad = _orbitAngle * Mathf.Deg2Rad;
                // Frame rider cleanly in the upper open showcase window above WardrobeTray (bottom 560px)!
                float dist = closeRider ? 3.55f : 4.9f;
                float camY = closeRider ? 2.08f : 2.15f;
                float lookY = closeRider ? 1.24f : 0.95f;
                Vector3 desiredPos = bikePos + new Vector3(Mathf.Sin(rad) * dist, camY, Mathf.Cos(rad) * dist);
                transform.position = Vector3.Lerp(transform.position, desiredPos, dt * 6.5f);
                Vector3 lookTarget = bikePos + new Vector3(0f, lookY, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookTarget - transform.position), dt * 7.5f);
                UpdateFov(closeRider ? 50f : 55f, dt);
            }
            else if (mode == BikeRunCameraMode.Racing)
            {
                Vector3 bikeFwd = targetBike.BikeFlatForward;
                Vector3 roadFwd = targetBike.TrackForward;
                Vector3 roadFlat = new Vector3(roadFwd.x, 0f, roadFwd.z);
                if (roadFlat.sqrMagnitude > 0.01f) roadFlat.Normalize();
                else roadFlat = bikeFwd;

                Vector3 desiredFwd = Vector3.Slerp(bikeFwd, roadFlat, 0.45f).normalized;
                _smoothedForward = Vector3.Slerp(_smoothedForward, desiredFwd, dt * 5.8f).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, _smoothedForward).normalized;

                bool inAir = !targetBike.isGrounded && targetBike.AirTime > 0.16f;
                _airBlend = Mathf.MoveTowards(_airBlend, inAir ? 1f : 0f, dt * 3.0f);

                Vector3 localOff = Vector3.Lerp(baseChaseOffset, jumpChaseOffset, Mathf.SmoothStep(0f, 1f, _airBlend));
                float speedPullback = Mathf.Clamp(targetBike.currentSpeed * 0.035f, 0f, 1.0f)
                    + (targetBike.IsBoosting ? 0.65f : 0f)
                    + (targetBike.isDrafting ? 0.30f : 0f);

                Vector3 desiredPos = bikePos
                    + right * (localOff.x + targetBike.SteerInput * 0.35f)
                    + Vector3.up * localOff.y
                    + _smoothedForward * (localOff.z - speedPullback);

                if (Vector3.Distance(transform.position, desiredPos) > 22f)
                    transform.position = desiredPos;
                else
                    transform.position = Vector3.Lerp(transform.position, desiredPos, dt * 10f);

                // Micro Camera Shake + Subtle High-Speed Road Rumble!
                if (_shakeTime > 0f)
                {
                    _shakeTime -= dt;
                    float falloff = Mathf.Clamp01(_shakeTime / _shakeDuration);
                    float mag = _shakeIntensity * falloff;
                    float sx = (Mathf.PerlinNoise(Time.time * 42f, 0.3f) - 0.5f) * 2f * mag;
                    float sy = (Mathf.PerlinNoise(0.7f, Time.time * 42f) - 0.5f) * 2f * mag;
                    transform.position += right * sx + Vector3.up * sy;
                }
                else if (targetBike.controlsEnabled && targetBike.isGrounded && targetBike.currentSpeed > 18f)
                {
                    float speedRumble = Mathf.Clamp01((targetBike.currentSpeed - 18f) / 14f) * (targetBike.IsFeverActive ? 0.055f : 0.028f);
                    float rx = (Mathf.PerlinNoise(Time.time * 36f, 1.1f) - 0.5f) * speedRumble;
                    float ry = (Mathf.PerlinNoise(2.3f, Time.time * 36f) - 0.5f) * speedRumble;
                    transform.position += right * rx + Vector3.up * ry;
                }

                Vector3 lookAhead = bikePos
                    + _smoothedForward * 12.5f
                    + right * (targetBike.SteerInput * 0.85f)
                    + Vector3.up * 0.85f;

                if (targetBike.IsWipeoutCrashed)
                {
                    var rik = targetBike.GetComponent<BikeRunRiderIK>();
                    if (rik != null && rik.IsEjected)
                    {
                        // Frame both the skidding crashed bike and the airborne tumbling rider clearly in the center of the screen!
                        lookAhead = Vector3.Lerp(lookAhead, rik.EjectedHipsWorldPos + Vector3.up * 0.35f, 0.58f);
                    }
                }

                Quaternion lookRot = Quaternion.LookRotation(lookAhead - transform.position, Vector3.up);
                float camRoll = targetBike.IsWipeoutCrashed ? 0f : Mathf.Clamp(targetBike.CurrentLeanDeg * 0.16f, -5.2f, 5.2f);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot * Quaternion.Euler(0f, 0f, camRoll), dt * 8.5f);

                // Dramatic Dynamic FOV Kick for blistering arcade speed sensation!
                float targetFov = targetBike.IsFeverActive
                    ? boostFov + 9.5f
                    : (targetBike.IsNitroOverdrive
                        ? boostFov + 5.5f
                        : (targetBike.IsBoosting
                            ? boostFov + 2.5f
                            : normalFov + Mathf.Clamp(targetBike.currentSpeed * 0.34f, 0f, 9.5f) + (targetBike.isDrafting ? 3.2f : 0f)));
                UpdateFov(targetFov, dt);

                // Drive real 3D stretched wind streaks smoothly with speed, Drafting, Nitro & Fever!
                if (_camWindVfx != null)
                {
                    var em = _camWindVfx.emission;
                    bool showWind = targetBike.controlsEnabled && (targetBike.IsBoosting || targetBike.isDrafting || targetBike.currentSpeed > 16.5f);
                    em.enabled = showWind;
                    if (showWind)
                    {
                        float rate = targetBike.IsFeverActive ? 78f
                            : (targetBike.IsNitroOverdrive ? 60f : (targetBike.IsBoosting ? 42f : (targetBike.isDrafting ? 30f : 22f)));
                        em.rateOverTime = rate;
                    }
                }
            }
            else
            {
                if (_camWindVfx != null)
                {
                    var em = _camWindVfx.emission;
                    em.enabled = false;
                }
                _orbitAngle += 28f * dt;
                float rad = _orbitAngle * Mathf.Deg2Rad;
                Vector3 desiredPos = bikePos + new Vector3(Mathf.Sin(rad) * 5.2f, 2.3f, Mathf.Cos(rad) * 5.2f);
                transform.position = Vector3.Lerp(transform.position, desiredPos, dt * 4f);
                transform.LookAt(bikePos + Vector3.up * 0.85f);
                UpdateFov(58f, dt);
            }
        }

        public void SnapBehindBike()
        {
            if (targetBike == null) return;
            _airBlend = 0f;
            _shakeTime = 0f;
            _smoothedForward = targetBike.BikeFlatForward;
            Vector3 right = Vector3.Cross(Vector3.up, _smoothedForward).normalized;
            Vector3 bikePos = targetBike.transform.position;
            transform.position = bikePos + right * baseChaseOffset.x + Vector3.up * baseChaseOffset.y + _smoothedForward * baseChaseOffset.z;
            transform.LookAt(bikePos + _smoothedForward * 12.5f + Vector3.up * 0.85f);
        }

        private void UpdateFov(float target, float dt)
        {
            if (_cam != null)
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, target, dt * 6f);
        }
    }
}
