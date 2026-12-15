using UnityEngine;

namespace BikeRun
{
    public class BikeRunCoin : MonoBehaviour
    {
        public int coinValue = 2;
        public bool collected => _collected;

        private bool _collected;
        private Vector3 _basePos;
        private float _spinDeg;

        public void PullToward(Vector3 targetPos, float maxDelta)
        {
            if (_collected) return;
            _basePos = Vector3.MoveTowards(_basePos, targetPos, maxDelta);
            transform.position = _basePos;
        }

        private void Start()
        {
            _basePos = transform.position;
            // Stagger phase along track so coin ribbons ripple like a golden wave!
            _spinDeg = (_basePos.z + _basePos.x) * 14f;
        }

        private void Update()
        {
            if (_collected) return;
            _spinDeg = (_spinDeg + 210f * Time.deltaTime) % 360f;
            // Subtle 11-deg tilt catches overhead sunlight & faces the elevated chase camera!
            transform.rotation = Quaternion.Euler(0f, _spinDeg, 0f) * Quaternion.Euler(-11f, 0f, 0f);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 4.4f + _basePos.z * 0.28f) * 0.16f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            var bike = other.GetComponentInParent<BikeRunBikeController>();
            if (bike == null) return;

            _collected = true;
            if (BikeRunVfxManager.Instance != null)
                BikeRunVfxManager.Instance.SpawnCoinBurst(transform.position);
            if (BikeRunGameManager.Instance != null)
                BikeRunGameManager.Instance.NotifyCoinCollected(coinValue);
            gameObject.SetActive(false);
        }
    }
}
