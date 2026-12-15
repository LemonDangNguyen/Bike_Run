using BMXGame.Bike;
using UnityEngine;

namespace BMXGame.AI
{
    /// <summary>
    /// Rival AI BMX cyclist that follows track waypoints, performs smooth jump arcs across gap ramps,
    /// leans into corners, and competes with the player for 1st place.
    /// </summary>
    [RequireComponent(typeof(BMXProceduralModel))]
    public class BMXAIRacer : MonoBehaviour
    {
        public string racerName = "Rival BMX";
        public Color frameColor = new Color(0.2f, 0.85f, 0.35f);
        public Color riderColor = new Color(0.95f, 0.75f, 0.1f);

        [Header("Speed Settings")]
        public float baseSpeed = 18.5f;
        public float currentSpeed;
        public Transform[] waypoints;

        public bool IsRacing { get; set; }
        public bool HasFinished { get; set; }
        public float ProgressAlongTrack { get; private set; }

        private BMXProceduralModel _model;
        private int _targetIndex = 1;
        private float _leanAngle;
        private float _speedNoiseOffset;
        private Vector3 _startPos;
        private Quaternion _startRot;

        // Jump arc visual flip when crossing aerial gap waypoints
        private float _airFlipAngle;

        private void Awake()
        {
            _model = GetComponent<BMXProceduralModel>();
            _model.BuildIfNeeded(frameColor, riderColor);
            _speedNoiseOffset = Random.Range(0f, 100f);
            _startPos = transform.position;
            _startRot = transform.rotation;

            // Trigger collider so FinishLine detects AI crossing
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.6f, 0f);
                col.size = new Vector3(0.6f, 1.2f, 1.4f);
                col.isTrigger = true;
            }
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }

        public void ConfigureAppearance(Color bikeCol, Color outfitCol)
        {
            frameColor = bikeCol;
            riderColor = outfitCol;
            if (_model == null) _model = GetComponent<BMXProceduralModel>();
            _model.BuildIfNeeded(frameColor, riderColor);
            _model.ApplyColors(frameColor, riderColor);
        }

        public void ResetToStart()
        {
            transform.SetPositionAndRotation(_startPos, _startRot);
            _targetIndex = 1;
            currentSpeed = 0f;
            HasFinished = false;
            ProgressAlongTrack = 0f;
            _airFlipAngle = 0f;
        }

        private void Update()
        {
            if (!IsRacing || waypoints == null || waypoints.Length < 2)
            {
                _model.AnimateVisuals(0f, 0f, 0f, Time.deltaTime);
                return;
            }

            if (HasFinished)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, 12f * Time.deltaTime);
                transform.position += transform.forward * (currentSpeed * Time.deltaTime);
                _model.AnimateVisuals(currentSpeed, 0f, 0f, Time.deltaTime);
                return;
            }

            int clampedIdx = Mathf.Clamp(_targetIndex, 0, waypoints.Length - 1);
            Transform targetWp = waypoints[clampedIdx];
            Vector3 toTarget = targetWp.position - transform.position;
            float dist = toTarget.magnitude;

            float wave = Mathf.PerlinNoise(Time.time * 0.6f, _speedNoiseOffset) * 3.0f - 1.5f;
            float desiredSpeed = Mathf.Max(10f, baseSpeed + wave);
            currentSpeed = Mathf.MoveTowards(currentSpeed, desiredSpeed, 14f * Time.deltaTime);

            if (dist > 0.05f)
            {
                Vector3 moveDir = toTarget / dist;
                Quaternion desiredRot = Quaternion.LookRotation(moveDir, Vector3.up);

                // Compute corner lean
                float signedTurn = Vector3.SignedAngle(
                    Vector3.ProjectOnPlane(transform.forward, Vector3.up),
                    Vector3.ProjectOnPlane(moveDir, Vector3.up),
                    Vector3.up);
                float targetLean = Mathf.Clamp(signedTurn * 0.8f, -24f, 24f);
                _leanAngle = Mathf.Lerp(_leanAngle, targetLean, Time.deltaTime * 8f);

                // Check if waypoint is tagged as an AirApex waypoint for stylish AI backflips!
                bool isAirSegment = targetWp.name.Contains("Air");
                if (isAirSegment)
                {
                    _airFlipAngle -= 290f * Time.deltaTime;
                    transform.rotation = desiredRot * Quaternion.Euler(_airFlipAngle, 0f, 0f);
                }
                else
                {
                    _airFlipAngle = Mathf.Lerp(_airFlipAngle, 0f, Time.deltaTime * 12f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 9f);
                }

                float step = currentSpeed * Time.deltaTime;
                if (step >= dist)
                {
                    transform.position = targetWp.position;
                    AdvanceWaypoint();
                }
                else
                {
                    transform.position += moveDir * step;
                }
            }
            else
            {
                AdvanceWaypoint();
            }

            // Compute normalized progress [0..1]
            float segFraction = 0f;
            if (_targetIndex > 0 && _targetIndex < waypoints.Length)
            {
                Vector3 prev = waypoints[_targetIndex - 1].position;
                Vector3 next = waypoints[_targetIndex].position;
                float segLen = Vector3.Distance(prev, next);
                if (segLen > 0.01f)
                {
                    segFraction = Mathf.Clamp01(1f - Vector3.Distance(transform.position, next) / segLen);
                }
            }
            ProgressAlongTrack = Mathf.Clamp01(((_targetIndex - 1) + segFraction) / Mathf.Max(1f, waypoints.Length - 1));

            float steerVisual = Mathf.Clamp(_leanAngle / 24f, -1f, 1f);
            _model.AnimateVisuals(currentSpeed, steerVisual, _leanAngle, Time.deltaTime);
        }

        private void AdvanceWaypoint()
        {
            _targetIndex++;
            if (_targetIndex >= waypoints.Length)
            {
                HasFinished = true;
                ProgressAlongTrack = 1f;
            }
        }
    }
}
