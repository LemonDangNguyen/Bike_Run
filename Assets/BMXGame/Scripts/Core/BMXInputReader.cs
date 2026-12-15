using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BMXGame.Core
{
    /// <summary>
    /// Streamlined 1-Touch / Touch-Hold Portrait Racing Input:
    /// - Steering is REMOVED (bike auto-follows track centerline smoothly).
    /// - Touch & Hold anywhere on screen (or hold W / Space / Left Mouse on PC):
    ///     * On Ground -> Full Acceleration!
    ///     * In Mid-Air -> Smooth Backflip! Release to stick a clean landing & earn Nitro!
    /// </summary>
    public class BMXInputReader : MonoBehaviour
    {
        public float ThrottleInput { get; private set; }
        public float SteerInput { get; private set; }
        public float AirPitchInput { get; private set; }
        public bool JumpPressedThisFrame { get; private set; }
        public bool RespawnPressedThisFrame { get; private set; }
        public bool IsHoldingAccelerate { get; private set; }

        private bool _uiGasHeld;
        private bool _uiBrakeHeld;
        private bool _uiBackflipHeld;
        private bool _uiFrontflipHeld;
        private bool _uiJumpQueued;
        private bool _uiRespawnQueued;
        public bool autoAccelerate;

        private void Update()
        {
            bool kbHold = false;
            bool kbFrontflip = false;
            bool kbJump = false;
            bool kbRespawn = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed || kb.spaceKey.isPressed) kbHold = true;
                if (kb.eKey.isPressed || kb.sKey.isPressed || kb.downArrowKey.isPressed) kbFrontflip = true;
                if (kb.qKey.isPressed) kbHold = true;
                kbJump = kb.leftShiftKey.wasPressedThisFrame;
                kbRespawn = kb.rKey.wasPressedThisFrame;
            }

            // Direct Screen Touch / Mouse Hold (ignoring clicks on HUD buttons like Pause/CAM/Nitro)
            bool screenTouchHold = false;
            Pointer ptr = Pointer.current;
            if (ptr != null && ptr.press.isPressed)
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUI)
                {
                    screenTouchHold = true;
                }
            }

            // Also check primary touch directly on mobile devices
            Touchscreen ts = Touchscreen.current;
            if (!screenTouchHold && ts != null && ts.primaryTouch.press.isPressed)
            {
                int touchId = ts.primaryTouch.touchId.ReadValue();
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touchId);
                if (!overUI)
                {
                    screenTouchHold = true;
                }
            }

            IsHoldingAccelerate = screenTouchHold || kbHold || _uiGasHeld || autoAccelerate;

            // Forward-only throttle (no steering!)
            ThrottleInput = IsHoldingAccelerate ? 1f : (_uiBrakeHeld ? -0.4f : 0f);
            SteerInput = 0f;

            // Mid-air flip: holding screen performs smooth Backflip (-1); E/Frontflip flips forward (+1)
            if (_uiFrontflipHeld || kbFrontflip)
                AirPitchInput = 1f;
            else if (IsHoldingAccelerate || _uiBackflipHeld)
                AirPitchInput = -1f;
            else
                AirPitchInput = 0f;

            JumpPressedThisFrame = kbJump || _uiJumpQueued;
            RespawnPressedThisFrame = kbRespawn || _uiRespawnQueued;

            _uiJumpQueued = false;
            _uiRespawnQueued = false;
        }

        // Keep API compatible with existing UI hooks
        public void SetGasHeld(bool held) => _uiGasHeld = held;
        public void SetBrakeHeld(bool held) => _uiBrakeHeld = held;
        public void SetLeftHeld(bool held) { }
        public void SetRightHeld(bool held) { }
        public void SetBackflipHeld(bool held) => _uiBackflipHeld = held;
        public void SetFrontflipHeld(bool held) => _uiFrontflipHeld = held;
        public void QueueJump() => _uiJumpQueued = true;
        public void QueueRespawn() => _uiRespawnQueued = true;
        public void AddSwipeInput(float steerDelta, float pitchDelta) { }

        public void ResetAllInputs()
        {
            _uiGasHeld = false;
            _uiBrakeHeld = false;
            _uiBackflipHeld = false;
            _uiFrontflipHeld = false;
            _uiJumpQueued = false;
            _uiRespawnQueued = false;
        }
    }
}
