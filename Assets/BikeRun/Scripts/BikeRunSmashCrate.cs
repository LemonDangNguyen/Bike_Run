using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Smashable 3D PBR Timber Supply Crate — sits solidly planted on the asphalt until struck,
    /// then blasts apart into tumbling 3D wooden crate pieces with +15% Nitro & +12 Coins!
    /// </summary>
    public class BikeRunSmashCrate : MonoBehaviour
    {
        public int coinReward = 5;
        public float nitroReward = 15f;
        public bool smashed;

        private Transform _topPiece;
        private Transform _floorRing;
        private Vector3 _velBase;
        private Vector3 _angVelBase;
        private Vector3 _velTop;
        private Vector3 _angVelTop;
        private float _flyTimer;

        private void Awake()
        {
            _topPiece = transform.Find("TimberCrateTop");
            _floorRing = transform.Find("CrateFloorRing");
        }

        public bool TrySmash(Vector3 bikeForward)
        {
            if (smashed) return false;
            smashed = true;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            if (_floorRing != null) _floorRing.gameObject.SetActive(false);

            Vector3 fwd = bikeForward.sqrMagnitude > 0.01f ? bikeForward.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float side = Random.value > 0.5f ? 1f : -1f;

            _velBase = fwd * 15.5f + Vector3.up * Random.Range(5.5f, 8.5f) + right * (side * Random.Range(3.5f, 6.2f));
            _angVelBase = new Vector3(Random.Range(-520f, 520f), Random.Range(-520f, 520f), Random.Range(-520f, 520f));

            _velTop = fwd * 18.5f + Vector3.up * Random.Range(8.0f, 11.5f) - right * (side * Random.Range(3.8f, 6.8f));
            _angVelTop = new Vector3(Random.Range(-640f, 640f), Random.Range(-640f, 640f), Random.Range(-640f, 640f));

            if (_topPiece != null && transform.parent != null)
                _topPiece.SetParent(transform.parent, true);

            _flyTimer = 0.88f;
            return true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (smashed) return;
            var bike = other.GetComponentInParent<BikeRunBikeController>();
            if (bike == null) return;
            if (TrySmash(bike.BikeFlatForward) && BikeRunGameManager.Instance != null)
                BikeRunGameManager.Instance.NotifyCrateSmashed(this);
        }

        private void Update()
        {
            if (!smashed)
                return;

            if (_flyTimer > 0f)
            {
                float dt = Time.deltaTime;
                _flyTimer -= dt;

                _velBase.y -= 26f * dt;
                transform.position += _velBase * dt;
                transform.Rotate(_angVelBase * dt, Space.Self);
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.zero, dt * 3.2f);

                if (_topPiece != null)
                {
                    _velTop.y -= 26f * dt;
                    _topPiece.position += _velTop * dt;
                    _topPiece.Rotate(_angVelTop * dt, Space.Self);
                    _topPiece.localScale = Vector3.Lerp(_topPiece.localScale, Vector3.zero, dt * 3.2f);
                }

                if (_flyTimer <= 0f)
                {
                    if (_topPiece != null) _topPiece.gameObject.SetActive(false);
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
