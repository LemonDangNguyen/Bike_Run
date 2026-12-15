using UnityEngine;

namespace BikeRun
{
    public class BikeRunHazardPatch : MonoBehaviour
    {
        private float _cooldown;

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_cooldown > 0f) return;
            var bike = other.GetComponentInParent<BikeRunBikeController>();
            if (bike == null) return;

            _cooldown = 0.9f;
            bike.ApplyTerrainSlowdown(1.15f);
        }
    }
}
