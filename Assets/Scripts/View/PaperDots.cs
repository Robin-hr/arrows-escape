using UnityEngine;
namespace ArrowEscape.View
{
    /// <summary>
    /// Step 17/18: the board card. A soft rounded card frames the level's shape (its bounding cells plus a margin) on
    /// top of the solid background, and the faint dotted-paper pattern (one dot per cell, aligned with the board) is
    /// drawn only inside the card, so the play area reads as a clear board instead of dots across the whole screen.
    /// Static: three draws that never animate, all under every arrow.
    /// </summary>
    // ExecuteAlways so OnDestroy also runs in Edit Mode (tests, editor tools) and the scene-root card objects never leak.
    [ExecuteAlways]
    public sealed class PaperDots : MonoBehaviour
    {
        /// <summary>Sorting order under the cell dots and arrows.</summary>
        public const int SortingOrder = -20;
        /// <summary>World-unit margin from the shape's bounding cells to the card edge.</summary>
        public const float CardMargin = .7f;
        // Dots cover the bounding cells only (centres lie half a cell inside the content bounds).
        private const float DotMargin = .45f;
        private BoardView board;
        private MeshRenderer meshRenderer;
        private GameObject quad, cardObject, shadowObject;
        private SpriteRenderer card, shadow;
        private Mesh mesh;
        private Material material;
        private static Texture2D dotTexture, cardTexture, shadowTexture;
        private static Sprite cardSprite, shadowSprite;
        private readonly Vector3[] vertices = new Vector3[4];
        private readonly Vector2[] uv = new Vector2[4];
        private readonly Color[] colors = new Color[4];
        private Color tint = new Color(0, 0, 0, .12f);
        private Rect lastRect;
        private Vector3 lastOrigin;
        private bool lastShow;
        /// <summary>The rendered dot quad, for tests.</summary>
        public MeshRenderer Renderer => meshRenderer;
        /// <summary>The board card behind the shape, for tests.</summary>
        public SpriteRenderer Card => card;
        /// <summary>Current dot colour.</summary>
        public Color Tint => tint;

        /// <summary>Creates the card and the dot quad (scene roots: the board owner keeps exactly one child, "Board").</summary>
        public void Bind(BoardView owner)
        {
            board = owner; if (meshRenderer != null) return;
            shadowObject = new GameObject("Board Card Shadow"); shadow = shadowObject.AddComponent<SpriteRenderer>();
            shadow.sprite = ShadowSprite(); shadow.drawMode = SpriteDrawMode.Sliced; shadow.sortingOrder = SortingOrder - 2;
            cardObject = new GameObject("Board Card"); card = cardObject.AddComponent<SpriteRenderer>();
            card.sprite = CardSprite(); card.drawMode = SpriteDrawMode.Sliced; card.sortingOrder = SortingOrder - 1;
            quad = new GameObject("Paper Dots"); var go = quad;
            mesh = new Mesh { name = "Paper dots" }; mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = go.AddComponent<MeshRenderer>(); meshRenderer.sortingOrder = SortingOrder;
            material = new Material(Shader.Find("Sprites/Default")) { name = "Paper dots", hideFlags = HideFlags.HideAndDontSave, mainTexture = Texture() };
            meshRenderer.sharedMaterial = material;
            mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            Refresh(true);
        }

        /// <summary>Sets the dot colour (ink on light boards, faint white on dark boards) and recolours the card.</summary>
        public void SetTint(Color value) { tint = value; Refresh(true); }

        /// <summary>The card colour for a board background: lifted toward white on paper, a slightly lighter navy on dark boards.</summary>
        public static Color CardColor(Color background, bool lightBoard) =>
            lightBoard ? Color.Lerp(background, Color.white, .62f) : new Color(Mathf.Min(1, background.r + .028f), Mathf.Min(1, background.g + .034f), Mathf.Min(1, background.b + .058f), 1);

        private void LateUpdate() { if (Application.isPlaying) Refresh(false); }

        /// <summary>Fits the card and dots to the shape; only rebuilds when the board moves or the colours change.</summary>
        public void Refresh(bool force)
        {
            if (meshRenderer == null || board == null) return;
            bool show = board.IsVisible && board.TryGetBoard(out _);
            if (show != lastShow || force) { meshRenderer.enabled = show; card.enabled = show; shadow.enabled = show; lastShow = show; }
            if (!show) return;
            // Colours can change while the board is hidden (a new arrow style equipped from the menus): check them every time.
            bool light = board.IsLightBoard;
            Color cardColor = CardColor(board.Backdrop, light), shadowColor = new Color(0, 0, 0, light ? .10f : .45f);
            if (card.color != cardColor) card.color = cardColor;
            if (shadow.color != shadowColor) shadow.color = shadowColor;
            if (meshRenderer.sharedMaterial != null && colors[0] != tint) force = true;
            Bounds content = board.ContentBounds;
            var rect = new Rect(content.min.x - DotMargin, content.min.y - DotMargin, content.size.x + DotMargin * 2, content.size.y + DotMargin * 2);
            Vector3 origin = board.CellToWorld(0, 0);
            if (!force && rect == lastRect && origin == lastOrigin) return;
            lastRect = rect; lastOrigin = origin;
            vertices[0] = new Vector3(rect.xMin, rect.yMin, 0); vertices[1] = new Vector3(rect.xMin, rect.yMax, 0);
            vertices[2] = new Vector3(rect.xMax, rect.yMax, 0); vertices[3] = new Vector3(rect.xMax, rect.yMin, 0);
            for (int i = 0; i < 4; i++) { uv[i] = new Vector2(vertices[i].x - origin.x + .5f, vertices[i].y - origin.y + .5f); colors[i] = tint; }
            mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors; mesh.RecalculateBounds();
            // Card and its soft shadow follow the shape's bounds.
            Vector2 size = new Vector2(content.size.x + CardMargin * 2, content.size.y + CardMargin * 2);
            cardObject.transform.position = new Vector3(content.center.x, content.center.y, 0); card.size = size;
            shadowObject.transform.position = new Vector3(content.center.x, content.center.y - .12f, 0); shadow.size = size + new Vector2(.9f, .9f);
        }

        // One soft dot in the middle of a repeating cell tile, with mipmaps so far zooms stay calm.
        private static Texture2D Texture()
        {
            if (dotTexture != null) return dotTexture;
            const int n = 64; dotTexture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Paper dot", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x + .5f - n * .5f) * (x + .5f - n * .5f) + (y + .5f - n * .5f) * (y + .5f - n * .5f));
                byte a = (byte)(255 * Mathf.Clamp01(3.6f - d));
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
            dotTexture.SetPixels32(px); dotTexture.Apply(true); return dotTexture;
        }

        // A white rounded square (radius 40 px at 64 px per unit = 0.62 cell corners), sliced so any card size keeps its corners.
        private static Sprite CardSprite()
        {
            if (cardSprite != null && cardTexture != null) return cardSprite;
            cardTexture = Rounded(128, 40, 0, "Board card");
            cardSprite = Sprite.Create(cardTexture, new Rect(0, 0, 128, 128), new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect, new Vector4(48, 48, 48, 48));
            cardSprite.name = "Board card"; cardSprite.hideFlags = HideFlags.HideAndDontSave; return cardSprite;
        }
        // The same shape blurred, for the soft shadow under the card.
        private static Sprite ShadowSprite()
        {
            if (shadowSprite != null && shadowTexture != null) return shadowSprite;
            shadowTexture = Rounded(128, 52, 18, "Board card shadow");
            shadowSprite = Sprite.Create(shadowTexture, new Rect(0, 0, 128, 128), new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect, new Vector4(60, 60, 60, 60));
            shadowSprite.name = "Board card shadow"; shadowSprite.hideFlags = HideFlags.HideAndDontSave; return shadowSprite;
        }
        private static Texture2D Rounded(int n, float radius, float feather, string name)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n]; float inset = feather, half = n * .5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                // Signed distance to a rounded square inset by the feather width.
                float qx = Mathf.Abs(x + .5f - half) - (half - inset - radius), qy = Mathf.Abs(y + .5f - half) - (half - inset - radius);
                float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                float a = feather > 0 ? Mathf.Clamp01(.5f - outside / (feather * 2)) : Mathf.Clamp01(.5f - outside);
                if (feather > 0) a = a * a * (3 - 2 * a);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * a));
            }
            tex.SetPixels32(px); tex.Apply(false); return tex;
        }

        private void OnDestroy()
        {
            if (quad != null) DestroyImmediate(quad); if (cardObject != null) DestroyImmediate(cardObject); if (shadowObject != null) DestroyImmediate(shadowObject);
            if (material != null) DestroyImmediate(material); if (mesh != null) DestroyImmediate(mesh);
        }
    }
}
