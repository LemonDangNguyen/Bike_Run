using System;
using BMXGame.Bike;
using UnityEngine;

namespace BMXGame.Track
{
    public enum PickupType
    {
        Coin = 0,
        NitroBottle = 1,
        Magnet = 2,
        Shield = 3
    }

    /// <summary>
    /// Collectible track pickup: Coins (magnet-attracted), Nitro Bottle, Coin Magnet, Crash Shield.
    /// Automatically spins & bobs for clear visibility at high speed.
    /// </summary>
    public class BMXPickupItem : MonoBehaviour
    {
        public PickupType pickupType = PickupType.Coin;
        public int coinAmount = 15;
        public float effectDuration = 8f;
        public float spinSpeed = 120f;

        public static event Action<BMXPickupItem> OnPickupCollected;

        private Vector3 _basePos;
        private bool _collected;
        private float _bobOffset;
        private BMXBikeController _cachedPlayer;

        private void Awake()
        {
            _basePos = transform.position;
            _bobOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (_collected) return;

            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);

            // Magnet attraction for Coins
            if (pickupType == PickupType.Coin)
            {
                if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<BMXBikeController>();
                if (_cachedPlayer != null && _cachedPlayer.HasMagnet)
                {
                    Vector3 toPlayer = (_cachedPlayer.transform.position + Vector3.up * 0.7f) - transform.position;
                    if (toPlayer.sqrMagnitude < 169f) // 13m radius
                    {
                        transform.position = Vector3.MoveTowards(transform.position,
                            _cachedPlayer.transform.position + Vector3.up * 0.7f, 32f * Time.deltaTime);
                        return;
                    }
                }
            }

            Vector3 p = _basePos;
            p.y += Mathf.Sin(Time.time * 3.2f + _bobOffset) * 0.16f;
            transform.position = p;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            BMXBikeController bike = other.GetComponentInParent<BMXBikeController>();
            if (bike == null) return;

            _collected = true;

            switch (pickupType)
            {
                case PickupType.Coin:
                    break;
                case PickupType.NitroBottle:
                    bike.ActivateSpeedBoost(10.5f, 2.2f, 0.4f);
                    break;
                case PickupType.Magnet:
                    bike.ActivateMagnet(effectDuration);
                    break;
                case PickupType.Shield:
                    bike.ActivateShield();
                    break;
            }

            OnPickupCollected?.Invoke(this);
            gameObject.SetActive(false);
        }

        public void ResetPickup()
        {
            _collected = false;
            transform.position = _basePos;
            gameObject.SetActive(true);
        }
    }
}
