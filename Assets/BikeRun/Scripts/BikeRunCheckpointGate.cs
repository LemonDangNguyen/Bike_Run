using UnityEngine;

namespace BikeRun
{
    public class BikeRunCheckpointGate : MonoBehaviour
    {
        public int checkpointIndex;
        public float distanceAlongTrack;
        private bool _triggered;

        private void Update()
        {
            if (_triggered) return;
            var gm = BikeRunGameManager.Instance;
            if (gm == null || gm.State != BikeRunState.Racing || gm.PlayerBike == null) return;

            if (gm.PlayerBike.DistanceAlongTrack >= distanceAlongTrack)
            {
                _triggered = true;
                gm.NotifyCheckpointPassed(checkpointIndex);
            }
        }
    }
}
