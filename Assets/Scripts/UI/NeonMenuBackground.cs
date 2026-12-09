using UnityEngine;

namespace ArrowEscape.UI
{
    /// <summary>The home page's Candy Pop sky backdrop (clouds, sparkles and soft candy arrows), cover-fitted.</summary>
    public sealed class NeonMenuBackground : MonoBehaviour, IMenuBackground
    {
        private UnityEngine.UI.RawImage image;
        private Vector2 lastSize;

        /// <summary>The backdrop image.</summary>
        public UnityEngine.UI.RawImage Image => image;

        /// <summary>Creates the backdrop as the first child of the menu root.</summary>
        public void Build(RectTransform parent)
        {
            // Static candy sky (clouds, sparkles) + decorative candy arrows. Step 19 retired the neon warp streaks.
            bool layered = BrandArt.Texture("home_base") != null;
            image = BrandArt.Backdrop("NeonBackground", parent, layered ? "home_base" : "home_background");
            if (!layered) return;
            arrows = UiFactory.Rect("Arrows", parent, Vector2.zero, Vector2.zero).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            UiFactory.Stretch(arrows.rectTransform); arrows.rectTransform.SetSiblingIndex(image.transform.GetSiblingIndex() + 1);
            arrows.texture = BrandArt.Texture("home_arrows"); arrows.raycastTarget = false; if (arrows.texture == null) arrows.enabled = false;
        }

        /// <summary>The retired neon warp layer; always null on the Candy Pop sky.</summary>
        public WarpBackground Warp => null;
        private UnityEngine.UI.RawImage arrows;

        /// <summary>The backdrop is static; nothing to restart.</summary>
        public void Restart() { lastSize = Vector2.zero; }

        /// <summary>Re-fits only when the screen size changes; no allocations.</summary>
        public void Tick(float deltaTime)
        {
            if (image == null) return;
            Vector2 size = image.rectTransform.rect.size;
            if (size == lastSize) return;
            lastSize = size; BrandArt.Cover(image);
            if (arrows != null) { arrows.uvRect = image.uvRect; }
        }

        private void LateUpdate() { if (Application.isPlaying) Tick(0f); }
    }
}
