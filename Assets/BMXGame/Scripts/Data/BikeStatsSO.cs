using UnityEngine;

namespace BMXGame.Data
{
    [CreateAssetMenu(fileName = "NewBikeStats", menuName = "BMX Game/Bike Stats")]
    public class BikeStatsSO : ScriptableObject
    {
        [Header("Identity & Shop")]
        public string bikeName = "Street Pro BMX";
        public int unlockCost = 0;
        public Color frameColor = new Color(0.95f, 0.25f, 0.15f);
        public Color riderColor = new Color(0.15f, 0.45f, 0.95f);

        [Header("Speed & Handling")]
        [Tooltip("Maximum forward speed in m/s (e.g. 22 m/s ~ 80 km/h)")]
        public float maxSpeed = 24f;
        public float acceleration = 20f;
        public float brakeDeceleration = 30f;
        public float reverseSpeed = 6f;
        public float steerSpeed = 95f;
        public float maxLeanAngle = 28f;

        [Header("Jump & Stunts")]
        public float bunnyHopForce = 8.5f;
        [Tooltip("Degrees per second rotation for Frontflip / Backflip")]
        public float airPitchSpeed = 280f;
        [Tooltip("Degrees per second rotation for 360 Spins")]
        public float airYawSpeed = 240f;
    }
}
