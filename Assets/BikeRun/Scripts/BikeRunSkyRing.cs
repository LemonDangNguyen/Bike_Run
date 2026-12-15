using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Interactive Glowing Ring / Speed Gate:
    /// - Aerial Sky Ring (above ramps): fly through mid-air for +45% Nitro, +25 Coins, Combo +1, +4.0s Turbo Blitz time!
    /// - Ground Turbo Gate: blast through for instant speed surge + +25% Nitro + +3.5s Turbo Blitz time!
    /// </summary>
    public class BikeRunSkyRing : MonoBehaviour
    {
        public bool isGroundTurboGate;
        public int coinReward = 8;
        public float nitroReward = 45f;
        public float timeBonusSeconds = 4.0f;
        public bool collected;

        private float _spinOffset;

        private void Start()
        {
            _spinOffset = Random.Range(0f, 360f);
        }

        private void Update()
        {
            if (collected) return;
            if (!isGroundTurboGate)
                transform.Rotate(Vector3.forward, 85f * Time.deltaTime, Space.Self);
            else
            {
                float s = 1f + Mathf.Sin(Time.time * 5f + _spinOffset) * 0.035f;
                transform.localScale = new Vector3(s, s, 1f);
            }
        }

        public bool TryPass()
        {
            if (collected) return false;
            collected = true;
            gameObject.SetActive(false);
            return true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            var bike = other.GetComponentInParent<BikeRunBikeController>();
            if (bike == null) return;
            if (TryPass() && BikeRunGameManager.Instance != null)
                BikeRunGameManager.Instance.NotifySkyRingPassed(this);
        }
    }
}
