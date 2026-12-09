using System.Collections.Generic;
using UnityEngine;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Neon brand artwork (Resources/Brand) and the Orbitron display font (Fonts/Resources).
    /// Textures load once; sprites are created at runtime so import settings can never break the 9-slice borders.
    /// </summary>
    public static class BrandArt
    {
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static Font display;

        /// <summary>Candy Pop sky colour behind every screen (Step 19; the neon space blue before).</summary>
        public static Color Space => new Color32(127, 205, 255, 255);
        /// <summary>Deep candy purple used for outlines and ink on light surfaces.</summary>
        public static Color Ink => new Color32(43, 29, 82, 255);
        /// <summary>Soft lavender used for neon captions.</summary>
        public static Color Lavender => new Color32(220, 211, 255, 255);
        /// <summary>Bright cyan rim color.</summary>
        public static Color Cyan => new Color32(56, 225, 255, 255);

        /// <summary>Baloo 2 ExtraBold (OFL), the rounded Candy Pop display face; Orbitron, then the UI font, as fallbacks.</summary>
        public static Font Display
        {
            get
            {
                if (display == null) display = Resources.Load<Font>("Baloo2-ExtraBold");
                if (display == null) display = Resources.Load<Font>("Orbitron-Black");
                return display != null ? display : UiStyle.Font;
            }
        }

        private static Font hudFont;
        /// <summary>HUD face: Baloo 2 ExtraBold since Step 19 (Oswald SemiBold as fallback).</summary>
        public static Font HudFont
        {
            get
            {
                if (hudFont == null) hudFont = Resources.Load<Font>("Baloo2-ExtraBold");
                if (hudFont == null) hudFont = Resources.Load<Font>("Oswald-SemiBold");
                return hudFont != null ? hudFont : Display;
            }
        }

        private static Font nameFont;
        /// <summary>Profile-name font: Titan One (OFL), a bold rounded game display face.</summary>
        public static Font NameFont
        {
            get
            {
                if (nameFont == null) nameFont = Resources.Load<Font>("TitanOne-Regular");
                return nameFont != null ? nameFont : Display;
            }
        }

        /// <summary>Orange used for the player's name.</summary>
        public static Color NameOrange => new Color32(255, 150, 28, 255);

        /// <summary>
        /// The player's name: bold orange Titan One letters with a dark brown outline and a soft drop shadow,
        /// centred in its box so it sits exactly under the avatar on the dark neon backgrounds.
        /// </summary>
        public static UnityEngine.UI.Text NameText(string name, Transform parent, int size, Vector2 box, Vector2 position)
        {
            var text = UiFactory.Text(name, parent, "", size, box, position);
            text.font = NameFont; text.color = NameOrange; text.fontStyle = FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<UnityEngine.UI.Outline>(); outline.effectColor = new Color32(52, 18, 0, 255); outline.effectDistance = new Vector2(3, -3);
            var shadow = text.gameObject.AddComponent<UnityEngine.UI.Shadow>(); shadow.effectColor = new Color(0, 0, 0, 0.6f); shadow.effectDistance = new Vector2(0, -5);
            return text;
        }

        /// <summary>Loads a texture from Resources/Brand, or null when it is missing.</summary>
        public static Texture2D Texture(string name)
        {
            if (textures.TryGetValue(name, out Texture2D cached) && cached != null) return cached;
            Texture2D texture = Resources.Load<Texture2D>("Brand/" + name);
            if (texture != null) { texture.wrapMode = TextureWrapMode.Clamp; textures[name] = texture; }
            return texture;
        }

        /// <summary>A full-texture sprite with optional 9-slice border (left, bottom, right, top in pixels).</summary>
        public static Sprite SpriteOf(string name, Vector4 border = default)
        {
            string key = name + border;
            if (sprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Texture2D texture = Texture(name);
            if (texture == null) return null;
            Sprite sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprites[key] = sprite;
            return sprite;
        }

        /// <summary>Adds a non-interactive image; sliced when a border is given.</summary>
        public static UnityEngine.UI.Image Image(string name, Transform parent, string art, Vector2 size, Vector2 position, Vector4 border = default)
        {
            var image = UiFactory.Rect(name, parent, size, position).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = SpriteOf(art, border);
            image.type = border == Vector4.zero ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
            image.preserveAspect = border == Vector4.zero;
            image.raycastTarget = false;
            if (image.sprite == null) image.color = new Color(1, 1, 1, 0);
            return image;
        }

        /// <summary>Neon text in the display font with a dark outline for readability on bright art.</summary>
        public static UnityEngine.UI.Text Text(string name, Transform parent, string value, int size, Vector2 box, Vector2 position, Color color)
        {
            var text = UiFactory.Text(name, parent, value, size, box, position);
            text.font = Display; text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = text.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.17f, 0.11f, 0.32f, 0.95f); outline.effectDistance = new Vector2(2.5f, -2.5f);
            return text;
        }

        /// <summary>Makes a RawImage fill its rectangle without stretching (crops like CSS "cover").</summary>
        public static void Cover(UnityEngine.UI.RawImage image)
        {
            if (image == null || image.texture == null) return;
            Rect r = image.rectTransform.rect;
            if (r.width <= 0 || r.height <= 0) return;
            float rectAspect = r.width / r.height, texAspect = (float)image.texture.width / image.texture.height;
            Rect uv = new Rect(0, 0, 1, 1);
            if (rectAspect > texAspect) { uv.height = texAspect / rectAspect; uv.y = (1 - uv.height) * 0.5f; }
            else { uv.width = rectAspect / texAspect; uv.x = (1 - uv.width) * 0.5f; }
            if (image.uvRect != uv) image.uvRect = uv;
        }

        /// <summary>Creates a stretched, cover-fitted background image as the first child.</summary>
        public static UnityEngine.UI.RawImage Backdrop(string name, RectTransform parent, string art)
        {
            var rect = UiFactory.Rect(name, parent, Vector2.zero, Vector2.zero); UiFactory.Stretch(rect); rect.SetAsFirstSibling();
            var image = rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = Texture(art); image.raycastTarget = false;
            image.color = image.texture != null ? Color.white : Space;
            Cover(image);
            return image;
        }
    }
}
