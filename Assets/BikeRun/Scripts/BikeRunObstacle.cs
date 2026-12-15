using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Dodgeable Road Barrier Obstacle:
    /// - Shaving closely (1.30m .. 3.75m) triggers NEAR MISS! (+22 Nitro + Whoosh SFX).
    /// - Hitting core (< 1.30m) sends the barrier flying & slows slightly (or smashes right through on Nitro!).
    /// </summary>
    public class BikeRunObstacle : MonoBehaviour
    {
        public static readonly List<BikeRunObstacle> ActiveObstacles = new List<BikeRunObstacle>();

        public float distanceAlongTrack;
        public float lateralOffset;

        private bool _resolved;
        private bool _knocked;
        private Vector3 _knockVel;
        private Vector3 _knockSpin;
        private float _knockLife;

        public bool IsActiveThreat => !_resolved && !_knocked;

        private void OnEnable()
        {
            if (!ActiveObstacles.Contains(this))
                ActiveObstacles.Add(this);
        }

        private void OnDisable()
        {
            ActiveObstacles.Remove(this);
        }

        private void Update()
        {
            if (_knocked)
            {
                _knockLife -= Time.deltaTime;
                _knockVel.y -= 24f * Time.deltaTime;
                transform.position += _knockVel * Time.deltaTime;
                transform.Rotate(_knockSpin * Time.deltaTime, Space.Self);
                if (_knockLife <= 0f)
                    gameObject.SetActive(false);
                return;
            }

            if (_resolved) return;
            var gm = BikeRunGameManager.Instance;
            if (gm == null || gm.State != BikeRunState.Racing || gm.PlayerBike == null) return;

            var bike = gm.PlayerBike;
            float distDelta = bike.DistanceAlongTrack - distanceAlongTrack;

            if (Mathf.Abs(distDelta) < 1.35f && bike.HeightAboveRoad < 1.35f)
            {
                float signedLat = bike.LateralOffset - lateralOffset;
                if (Mathf.Abs(signedLat) < 1.32f)
                {
                    _resolved = true;
                    _knocked = true;
                    _knockLife = 1.4f;
                    float pushSign = Mathf.Abs(signedLat) > 0.08f ? Mathf.Sign(signedLat) : (lateralOffset >= 0f ? -1f : 1f);
                    _knockVel = bike.BikeFlatForward * (bike.currentSpeed * 1.15f + 6f) + Vector3.up * 7.5f + bike.TrackRight * (-pushSign * 3.8f);
                    _knockSpin = new Vector3(360f, 520f, 280f);
                    bike.ApplyObstacleImpact(pushSign);
                    return;
                }
            }

            if (distDelta > 1.35f && distDelta < 5.0f)
            {
                _resolved = true;
                float latDelta = Mathf.Abs(bike.LateralOffset - lateralOffset);
                float maxNearRange = BikeRunProgression.GetActiveModLevel(TacticalModType.NearMissRadar) > 0 ? 4.85f : 3.75f;
                if (latDelta >= 1.30f && latDelta <= maxNearRange && bike.currentSpeed > 7.5f)
                {
                    bike.TriggerNearMiss();
                }
            }
        }
    }
}
