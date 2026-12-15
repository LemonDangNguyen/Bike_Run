using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Physical Road/Gate Pillar Collision & Rebound Handler:
    /// - Attached to Turbo Gate legs, Overhead Arch columns near lanes, and Split-Lane Slalom Pillars/Bollards.
    /// - Delivers heavy elastic lateral rebound, bike roll jolt, front-fork hop, metallic spark explosion VFX,
    ///   camera impact shake, and structural pillar vibration (or breakaway smash flight on bollards!).
    /// - Shaving past closely rewards NEAR MISS! (+Nitro & Combo).
    /// </summary>
    public class BikeRunPillarHazard : MonoBehaviour
    {
        public float distanceAlongTrack;
        public float lateralOffset;
        public float pillarRadius = 0.72f;
        public float pillarHeight = 3.6f;
        public bool isBreakaway = false;
        public Transform visualTarget;

        private bool _resolved;
        private bool _knocked;
        private Vector3 _knockVel;
        private Vector3 _knockSpin;
        private float _knockLife;

        private float _wobbleTimer;
        private Quaternion _baseLocalRot;
        private bool _rotCached;

        private void Start()
        {
            Transform t = visualTarget != null ? visualTarget : transform;
            _baseLocalRot = t.localRotation;
            _rotCached = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_knocked)
            {
                _knockLife -= dt;
                _knockVel.y -= 25f * dt;
                transform.position += _knockVel * dt;
                transform.Rotate(_knockSpin * dt, Space.Self);
                if (_knockLife <= 0f)
                    gameObject.SetActive(false);
                return;
            }

            if (_wobbleTimer > 0f && _rotCached)
            {
                _wobbleTimer = Mathf.Max(0f, _wobbleTimer - dt);
                Transform t = visualTarget != null ? visualTarget : transform;
                float amp = (_wobbleTimer / 0.48f) * 11.5f;
                float osc = Mathf.Sin((0.48f - _wobbleTimer) * 46f) * amp;
                t.localRotation = _baseLocalRot * Quaternion.Euler(osc, 0f, osc * 0.65f);
                if (_wobbleTimer <= 0.001f)
                    t.localRotation = _baseLocalRot;
            }

            if (_resolved) return;

            var gm = BikeRunGameManager.Instance;
            if (gm == null || gm.State != BikeRunState.Racing || gm.PlayerBike == null) return;

            var bike = gm.PlayerBike;
            float distDelta = bike.DistanceAlongTrack - distanceAlongTrack;

            if (Mathf.Abs(distDelta) < 1.32f && bike.HeightAboveRoad < pillarHeight)
            {
                float signedLat = bike.LateralOffset - lateralOffset;
                float hitThreshold = pillarRadius + 0.64f;
                if (Mathf.Abs(signedLat) < hitThreshold)
                {
                    _resolved = true;
                    float pushSign = Mathf.Abs(signedLat) > 0.08f
                        ? Mathf.Sign(signedLat)
                        : (lateralOffset >= 0f ? -1f : 1f);

                    Vector3 impactPos = bike.transform.position + bike.BikeFlatForward * 0.9f + Vector3.up * 0.85f;
                    bool smashedThrough = isBreakaway && (bike.IsBoosting || bike.HasShield || BikeRunProgression.CurrentBike.Perk == BikePerkType.Bulldozer);

                    bike.ApplyPillarCollision(pushSign, impactPos, isBreakaway);

                    if (isBreakaway || smashedThrough)
                    {
                        _knocked = true;
                        _knockLife = 1.45f;
                        _knockVel = bike.BikeFlatForward * (bike.currentSpeed * 1.18f + 7f) + Vector3.up * 8.2f + bike.TrackRight * (-pushSign * 4.5f);
                        _knockSpin = new Vector3(420f, 320f, 480f);
                    }
                    else
                    {
                        _wobbleTimer = 0.48f;
                    }
                    return;
                }
            }

            if (distDelta > 1.32f && distDelta < 4.8f)
            {
                _resolved = true;
                float latGap = Mathf.Abs(bike.LateralOffset - lateralOffset);
                if (latGap >= (pillarRadius + 0.64f) && latGap <= (pillarRadius + 2.35f) && bike.currentSpeed > 8f)
                {
                    bike.TriggerNearMiss();
                }
            }
        }
    }
}
