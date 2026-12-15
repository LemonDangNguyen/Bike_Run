using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    public enum BikeRunPowerupType
    {
        Magnet = 0,          // Instant: Sucks all coins within 14m..20m!
        Shield = 1,          // Instant: Energy dome blocks rival throws, mines & barriers!
        TurboOrb = 2,        // Instant: +55% Nitro + speed surge (shatters Cryo Slow)!
        EmpShockwave = 3,    // Active Weapon: 26m..42m Electric EMP Dome stuns nearby rivals & vaporizes incoming projectiles!
        CrashHammer = 4,     // Active Throwable: Spinning 3D Heavy Hammer thrown through the air to KNOCK DOWN rivals!
        GoldenOverclock = 5, // Active Ultimate: 5s..7.8s Golden Invincibility + 2x Coin Fever!
        CryoSlowBomb = 6     // Active Throwable: Lobbed 3D Spiked Cryo Bomb explodes into an icy AoE SLOW zone!
    }

    /// <summary>
    /// Floating glowing 3D Item Pickup & Throwable Combat Weapon Pod along the track.
    /// Can be collected by the Player (loads into HUD Weapon Trigger) or snatched by nearby AI Rivals to attack!
    /// </summary>
    public class BikeRunPowerup : MonoBehaviour
    {
        public static readonly List<BikeRunPowerup> ActivePowerups = new List<BikeRunPowerup>();

        public BikeRunPowerupType powerupType;
        public Transform counterSpinRing;
        public bool collected;

        private Vector3 _basePos;
        private float _phase;

        private void OnEnable()
        {
            if (!ActivePowerups.Contains(this))
                ActivePowerups.Add(this);
        }

        private void OnDisable()
        {
            ActivePowerups.Remove(this);
        }

        public static bool IsTacticalWeapon(BikeRunPowerupType t)
        {
            return t == BikeRunPowerupType.EmpShockwave
                || t == BikeRunPowerupType.CrashHammer
                || t == BikeRunPowerupType.CryoSlowBomb
                || t == BikeRunPowerupType.GoldenOverclock;
        }

        private void Start()
        {
            _basePos = transform.position;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (collected) return;
            float dt = Time.deltaTime;
            transform.Rotate(Vector3.up, 145f * dt, Space.World);
            if (counterSpinRing != null)
                counterSpinRing.Rotate(new Vector3(1f, 0.6f, 0.3f), -240f * dt, Space.Self);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 4.2f + _phase) * 0.24f);
        }

        public bool TryCollect()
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
            if (bike != null)
            {
                if (TryCollect() && BikeRunGameManager.Instance != null)
                    BikeRunGameManager.Instance.NotifyPowerupCollected(powerupType);
                return;
            }

            // Nearby AI Rivals can also snatch Throwable Weapons on the track to attack the player!
            if (powerupType == BikeRunPowerupType.CrashHammer || powerupType == BikeRunPowerupType.CryoSlowBomb)
            {
                var rival = other.GetComponentInParent<BikeRunRivalAI>();
                if (rival != null && BikeRunGameManager.Instance != null)
                {
                    BikeRunGameManager.Instance.TryRivalSnatchAndThrow(rival, this);
                }
            }
        }
    }
}
