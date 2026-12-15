using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BikeRun
{
    /// <summary>
    /// Arcade Game Button Juice (Supercell / Brawl Stars / Race Master 3D tactile feel):
    /// Physically compresses chunky 3D beveled buttons downward on press, springs back with
    /// elastic overshoot on release, and supports idle CTA breathing pulse!
    /// </summary>
    public class BikeRunButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool idlePulse = false;
        public float pulseSpeed = 3.8f;
        public float pulseAmount = 0.032f;
        public float baseScale = 1f;

        private RectTransform _rt;
        private Button _btn;
        private Vector2 _baseAnchoredPos;
        private bool _posCached;
        private bool _pressed;
        private float _scaleCur = 1f;
        private float _scaleVel = 0f;
        private float _yOffsetCur = 0f;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _btn = GetComponent<Button>();
        }

        private void CacheBasePos()
        {
            if (_posCached || _rt == null) return;
            _baseAnchoredPos = _rt.anchoredPosition;
            _posCached = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_btn != null && !_btn.interactable) return;
            CacheBasePos();
            _pressed = true;
            if (BikeRunAudio.Instance != null)
                BikeRunAudio.Instance.PlayCoin();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            // Elastic spring pop on release!
            _scaleVel = 3.4f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pressed = false;
        }

        private void Update()
        {
            if (_rt == null) return;
            CacheBasePos();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            float targetScale = baseScale * (_pressed
                ? 0.91f
                : (idlePulse ? 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount : 1f));

            // Spring-damper physics for juicy overshoot bounce!
            float springForce = (targetScale - _scaleCur) * 185f - _scaleVel * 16f;
            _scaleVel += springForce * dt;
            _scaleCur = Mathf.Clamp(_scaleCur + _scaleVel * dt, 0.80f, 1.24f);
            _rt.localScale = new Vector3(_scaleCur, _scaleCur, 1f);

            float targetY = _pressed ? -6f : 0f;
            _yOffsetCur = Mathf.Lerp(_yOffsetCur, targetY, dt * 24f);
            _rt.anchoredPosition = new Vector2(_baseAnchoredPos.x, _baseAnchoredPos.y + _yOffsetCur);
        }
    }
}
