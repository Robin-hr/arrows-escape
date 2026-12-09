using ArrowEscape.Core;
using UnityEngine;

namespace ArrowEscape.UI
{
    /// <summary>Keeps runtime UI within the device safe area (minus any banner ad, Step 19) without rebuilding it.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaPanel : MonoBehaviour
    {
        private RectTransform rect;
        private Rect lastArea;
        private int lastWidth, lastHeight, lastInsets = -1;
        private void OnEnable() => Apply();
        private void Update()
        {
            if (lastWidth != Screen.width || lastHeight != Screen.height || lastArea != Screen.safeArea || lastInsets != ScreenInsets.Version) Apply();
        }
        /// <summary>Applies the current safe-area anchors immediately.</summary>
        public void Apply()
        {
            if (rect == null) rect = GetComponent<RectTransform>();
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            lastArea = Screen.safeArea;
            lastInsets = ScreenInsets.Version;
            if (lastWidth < 1 || lastHeight < 1) return;
            Rect area = Inset(lastArea, lastHeight);
            rect.anchorMin = new Vector2(area.xMin / lastWidth, area.yMin / lastHeight);
            rect.anchorMax = new Vector2(area.xMax / lastWidth, area.yMax / lastHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>The safe area with banner pixels removed: a top banner sits below the notch, a bottom one above the gesture bar.</summary>
        public static Rect Inset(Rect safe, float screenHeight)
        {
            float top = Mathf.Min(safe.yMax - safe.yMin, ScreenInsets.TopPixels), bottom = ScreenInsets.BottomPixels;
            float yMin = safe.yMin + bottom, yMax = safe.yMax - top;
            if (yMax - yMin < screenHeight * 0.5f) return safe;
            return Rect.MinMaxRect(safe.xMin, yMin, safe.xMax, yMax);
        }
    }
}
