using System;
using BMXGame.Bike;
using UnityEngine;

namespace BMXGame.Track
{
    public class BMXCheckpoint : MonoBehaviour
    {
        public int checkpointIndex;
        public Renderer[] indicatorRenderers;

        private bool _activated;

        private void OnTriggerEnter(Collider other)
        {
            if (_activated) return;
            BMXBikeController bike = other.GetComponentInParent<BMXBikeController>();
            if (bike == null) return;

            _activated = true;
            bike.SetCheckpoint(transform.position, transform.rotation);

            Color activeCol = new Color(0.15f, 0.95f, 0.38f);
            if (indicatorRenderers != null)
            {
                foreach (Renderer r in indicatorRenderers)
                {
                    if (r == null) continue;
                    Material m = r.material;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", activeCol);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", activeCol);
                }
            }
        }
    }

    public class BMXBoostPad : MonoBehaviour
    {
        public float bonusSpeed = 11f;
        public float boostDuration = 1.6f;
        public float upwardKick = 1.2f;

        private void OnTriggerEnter(Collider other)
        {
            BMXBikeController bike = other.GetComponentInParent<BMXBikeController>();
            if (bike != null)
            {
                bike.ActivateSpeedBoost(bonusSpeed, boostDuration, upwardKick);
            }
        }
    }

    public class BMXFinishLine : MonoBehaviour
    {
        public static event Action<GameObject> OnRacerCrossedFinish;

        private void OnTriggerEnter(Collider other)
        {
            BMXBikeController playerBike = other.GetComponentInParent<BMXBikeController>();
            if (playerBike != null)
            {
                OnRacerCrossedFinish?.Invoke(playerBike.gameObject);
                return;
            }

            if (other.GetComponentInParent<AI.BMXAIRacer>() != null)
            {
                OnRacerCrossedFinish?.Invoke(other.GetComponentInParent<AI.BMXAIRacer>().gameObject);
            }
        }
    }
}
