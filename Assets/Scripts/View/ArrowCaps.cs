using System.Collections.Generic;
using UnityEngine;

namespace ArrowEscape.View
{
    /// <summary>
    /// Step 19 arrow ends (user rule): every arrow starts at a triangle head and finishes in a square box at its tail,
    /// so players always read the direction. Each shop arrow has its own triangle-based head (notches, cut-outs, eyes…)
    /// from the review board's finished designs; the box tail is shared. White art, tinted at runtime.
    /// </summary>
    public static class ArrowCaps
    {
        /// <summary>World height of a head sprite (same as the classic painted head).</summary>
        public const float HeadSize = PathArrowView.HeadArtWidth * 1.2f;
        /// <summary>World width of the box tail across the arrow.</summary>
        public const float TailAcross = .34f;
        /// <summary>How far the box reaches past the tail point toward the head.</summary>
        public const float TailForward = .07f;
        private static readonly Dictionary<string, Sprite> heads = new Dictionary<string, Sprite>();
        private static readonly Dictionary<Texture, Material> materials = new Dictionary<Texture, Material>();

        /// <summary>
        /// Step 22: one sprite material per texture. Head and tail sprites that shared a material were batched with the
        /// wrong texture (the classic triangle head drew as the square tail box on every arrow).
        /// </summary>
        public static Material SpriteMaterial(Texture texture)
        {
            if (texture == null) return null;
            if (materials.TryGetValue(texture, out var found) && found != null) return found;
            var material = new Material(Shader.Find("Sprites/Default")) { name = "Arrow cap " + texture.name, hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };
            materials[texture] = material; return material;
        }
        private static Sprite tail;

        /// <summary>The skin's own triangle head, or null when it has none (classic keeps its painted head).</summary>
        public static Sprite Head(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return null;
            if (heads.TryGetValue(skinId, out var found) && found != null) return found;
            var texture = Resources.Load<Texture2D>("Arrows/Heads/head_" + skinId);
            Sprite sprite = null;
            if (texture != null)
            {
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(1, .5f), texture.height / HeadSize, 0, SpriteMeshType.FullRect);
                sprite.name = "Head " + skinId; sprite.hideFlags = HideFlags.HideAndDontSave;
            }
            heads[skinId] = sprite;
            return sprite;
        }

        /// <summary>The shared square box that finishes every arrow's tail.</summary>
        public static Sprite TailBox()
        {
            if (tail != null) return tail;
            var texture = Resources.Load<Texture2D>("Arrows/tail_box");
            if (texture == null) return null;
            tail = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(1, .5f), texture.height / TailAcross, 0, SpriteMeshType.FullRect);
            tail.name = "Box tail"; tail.hideFlags = HideFlags.HideAndDontSave;
            return tail;
        }

        /// <summary>Places a box tail sprite at a tail point facing along the arrow.</summary>
        public static void PlaceTail(SpriteRenderer renderer, Vector2 tailPoint, Vector2 direction)
        {
            if (renderer == null) return;
            if (direction.sqrMagnitude < 1e-6f) direction = Vector2.up;
            direction.Normalize();
            Vector2 pivot = tailPoint + direction * TailForward;
            renderer.transform.localPosition = new Vector3(pivot.x, pivot.y, -.0008f);
            renderer.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        /// <summary>A gentle per-arrow shade on big boards so neighbouring arrows never merge (big-level review).</summary>
        public static Color NeighbourShade(Color color, int arrowId)
        {
            switch (((arrowId * 7) % 3 + 3) % 3)
            {
                case 1: return Color.Lerp(color, Color.white, .12f);
                case 2: return Color.Lerp(color, Color.black, .12f);
                default: return color;
            }
        }
    }
}
