using UnityEngine;
using UnityEngine.UI;

namespace BMXGame.Core
{
    /// <summary>
    /// Enforces Portrait 9:16 orientation on Android/iOS at startup and keeps
    /// 1080x1920 Portrait UGUI canvases cleanly fitted across 16:9, 19.5:9, 20:9, and Editor Game Views.
    /// </summary>
    public static class BMXPortraitEnforcer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void EnforcePortraitAtStartup()
        {
            ApplyPortraitOrientation();
        }

        public static void ApplyPortraitOrientation()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        public static void UpdatePortraitCanvasScaler(CanvasScaler scaler)
        {
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            float screenAspect = w / h;
            const float refAspect = 1080f / 1920f; // 0.5625 (9:16)

            // If screen is taller/narrower than 9:16 (e.g., 19.5:9 / 20:9 modern Android), match width (0.0).
            // If screen is wider than 9:16 (e.g., tablet or 16:9 PC Game View), match height (1.0) so NOTHING clips!
            scaler.matchWidthOrHeight = screenAspect <= refAspect ? 0f : 1f;
        }
    }
}
