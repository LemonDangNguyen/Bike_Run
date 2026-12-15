using UnityEngine;

namespace BikeRun
{
    public enum DynamicHazardKind
    {
        RollingBoulder = 0,   // Desert giant boulder / Snow giant avalanche snowball rolling left-right!
        SweepingLaser = 1,    // City / Rooftop neon laser barrier pulsing smoothly across lanes!
        PatrolDrone = 2       // Hovering glowing patrol drone weaving across the road!
    }

    /// <summary>
    /// Live Moving Set-Piece Track Hazard (Asphalt 9 / Mario Kart style!):
    /// Slides or rolls rhythmically across the track.
    /// - Dodge cleanly within 2.6m -> NEAR MISS! +NITRO +COMBO!
    /// - Hit with Nitro/Shield/Bulldozer -> SMASH IT OUT OF THE WAY!
    /// - Hit raw -> barrier impact slowdown!
    /// </summary>
    public class BikeRunDynamicHazard : MonoBehaviour
    {
        public DynamicHazardKind kind;
        public Vector3 trackCenter;
        public Vector3 trackRight;
        public Vector3 trackUp;
        public float distanceAlongTrack;
        public float sweepAmplitude = 4.6f;
        public float sweepSpeed = 1.65f;
        public float phaseOffset;

        private float _currentLat;
        private bool _resolved;
        private Transform _spinVisual;

        public void Initialize(DynamicHazardKind hazardKind, Vector3 center, Vector3 right, Vector3 up, float dist, float amp, float spd, float phase, Transform spinPart)
        {
            kind = hazardKind;
            trackCenter = center;
            trackRight = right.normalized;
            trackUp = up.normalized;
            distanceAlongTrack = dist;
            sweepAmplitude = amp;
            sweepSpeed = spd;
            phaseOffset = phase;
            _spinVisual = spinPart;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float wave = Mathf.Sin(Time.time * sweepSpeed + phaseOffset);
            float prevLat = _currentLat;
            _currentLat = wave * sweepAmplitude;

            float baseLift = kind == DynamicHazardKind.PatrolDrone
                ? 1.55f + Mathf.Sin(Time.time * 4.5f + phaseOffset) * 0.25f
                : (kind == DynamicHazardKind.RollingBoulder ? 1.15f : 0.95f);

            transform.position = trackCenter + trackRight * _currentLat + trackUp * baseLift;

            if (_spinVisual != null)
            {
                if (kind == DynamicHazardKind.RollingBoulder)
                {
                    float deltaLat = _currentLat - prevLat;
                    _spinVisual.Rotate(Vector3.forward, -deltaLat * 58f, Space.Self);
                }
                else if (kind == DynamicHazardKind.PatrolDrone)
                {
                    _spinVisual.Rotate(Vector3.up, 220f * dt, Space.Self);
                }
            }

            if (_resolved) return;

            var gm = BikeRunGameManager.Instance;
            if (gm == null || gm.State != BikeRunState.Racing || gm.PlayerBike == null) return;
            var bike = gm.PlayerBike;

            float dz = bike.DistanceAlongTrack - distanceAlongTrack;
            if (Mathf.Abs(dz) < 1.85f)
            {
                float signedLat = bike.LateralOffset - _currentLat;
                float hitWidth = kind == DynamicHazardKind.SweepingLaser ? 2.25f : 1.75f;
                if (Mathf.Abs(signedLat) < hitWidth && bike.HeightAboveRoad < 2.2f)
                {
                    _resolved = true;
                    float pushSign = Mathf.Abs(signedLat) > 0.08f ? Mathf.Sign(signedLat) : (_currentLat >= 0f ? -1f : 1f);
                    bike.ApplyPillarCollision(pushSign, transform.position + Vector3.up * 0.4f, isBreakaway: true);
                    if (bike.IsBoosting || bike.HasShield || BikeRunProgression.CurrentBike.Perk == BikePerkType.Bulldozer)
                        gameObject.SetActive(false);
                }
            }
            else if (dz >= 1.85f && dz < 4.5f)
            {
                _resolved = true;
                float dLat = Mathf.Abs(bike.LateralOffset - _currentLat);
                if (dLat < 4.2f)
                    bike.TriggerNearMiss();
            }
        }
    }
}
