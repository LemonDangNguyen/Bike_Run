using UnityEngine;

namespace BikeRun
{
    public enum WorldAnimKind
    {
        SpinZ = 0,          // Wind turbine blades!
        FloatBob = 1,       // Hot-air balloons, blimps, sky rings!
        NeonPulse = 2       // City billboards & neon arches!
    }

    /// <summary>
    /// Ultra-lightweight environmental life animator (Wind turbines, hot-air balloons, hovering blimps).
    /// Adds huge world scale & living atmosphere at negligible mobile CPU cost!
    /// </summary>
    public class BikeRunWorldAnimator : MonoBehaviour
    {
        public WorldAnimKind animKind;
        public float speed = 45f;
        public float amplitude = 1.8f;

        private Vector3 _startPos;
        private float _phase;

        private void Start()
        {
            _startPos = transform.localPosition;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (animKind == WorldAnimKind.SpinZ)
            {
                transform.Rotate(Vector3.forward, speed * Time.deltaTime, Space.Self);
            }
            else if (animKind == WorldAnimKind.FloatBob)
            {
                float yOff = Mathf.Sin(Time.time * speed + _phase) * amplitude;
                float xOff = Mathf.Cos(Time.time * speed * 0.45f + _phase) * (amplitude * 0.6f);
                transform.localPosition = _startPos + new Vector3(xOff, yOff, 0f);
            }
            else if (animKind == WorldAnimKind.NeonPulse)
            {
                float s = 1f + Mathf.Sin(Time.time * speed + _phase) * amplitude;
                transform.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
