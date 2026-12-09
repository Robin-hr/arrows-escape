using System;
using System.Collections.Generic;
using ArrowEscape.Core;
using ArrowEscape.View;
using UnityEngine;
namespace ArrowEscape.UI
{
    /// <summary>Numbered candy tiles grouped into world cards; large catalogs remain navigable by wheel or touch drag.</summary>
    public sealed class LevelSelectView : MonoBehaviour
    {
        private readonly List<UnityEngine.UI.Button> buttons = new List<UnityEngine.UI.Button>();
        private readonly List<UnityEngine.UI.Image> faces=new List<UnityEngine.UI.Image>();
        private readonly List<GameObject> rings=new List<GameObject>();
        private readonly List<GameObject> locks=new List<GameObject>();
        private readonly List<StarDisplay> stars = new List<StarDisplay>();
        private readonly List<RectTransform> worldCards = new List<RectTransform>();
        private readonly List<UnityEngine.UI.Text> worldTitles = new List<UnityEngine.UI.Text>(), worldStars = new List<UnityEngine.UI.Text>();
        private readonly List<float> tileY = new List<float>();
        /// <summary>Levels per world card (Step 19, user pick 2C: numbered worlds).</summary>
        public const int WorldSize = 24;
        /// <summary>Tiles per row inside a world card.</summary>
        public const int Columns = 4;
        /// <summary>World colours: grape, bubblegum, mint, sky, honey, orange.</summary>
        public static readonly Color[] WorldColors = { new Color32(108, 92, 231, 255), new Color32(255, 79, 163, 255), new Color32(24, 185, 120, 255), new Color32(64, 180, 245, 255), new Color32(255, 170, 0, 255), new Color32(255, 128, 50, 255) };
        private static readonly Color LockedColor = new Color32(196, 188, 236, 255);
        /// <summary>Current tile edge length in canvas units.</summary>
        public float TileSize { get; private set; } = 180;

        private IReadOnlyList<LevelTile> tiles;
        private Action<int> start;
        private Vector2 lastSize = new Vector2(-1, -1);
        /// <summary>Screen root.</summary>
        public RectTransform Root { get; private set; }
        /// <summary>Back action.</summary>
        public UnityEngine.UI.Button BackButton { get; private set; }
        /// <summary>Vertical grid scrolling.</summary>
        public UnityEngine.UI.ScrollRect Scroll { get; private set; }
        /// <summary>Current tile buttons, in level order.</summary>
        public IReadOnlyList<UnityEngine.UI.Button> TileButtons => buttons;
        /// <summary>Developer option: three quick taps on a locked tile open it for testing (null = off).</summary>
        public Action<int> DeveloperOpen { get; set; }
        /// <summary>Clock for the developer triple tap; tests may replace it.</summary>
        public Func<float> Clock { get; set; } = () => Time.realtimeSinceStartup;
        private readonly TapStreak lockedTaps = new TapStreak(3, 0.6f);
        private int lockedTile = -1;
        /// <summary>Counts a tap on a locked tile; the third quick tap on the same tile opens it.</summary>
        public void TapLocked(int index)
        {
            if (DeveloperOpen == null || tiles == null || index < 0 || index >= tiles.Count || tiles[index].State != LevelTileState.Locked) return;
            if (index != lockedTile) { lockedTaps.Reset(); lockedTile = index; }
            if (lockedTaps.Tap(Clock())) { lockedTile = -1; DeveloperOpen(tiles[index].Index); }
        }
        /// <summary>Builds the header, viewport, mask, and grid.</summary>
        public void Build(Transform parent, Action<int> onStart, Action onBack)
        {
            start = onStart;
            Root = UiFactory.ScreenRoot("LevelSelect", parent, BrandArt.Space, out var safe);
            NeonKit.Backdrop(Root, 0.5f);
            var header = UiFactory.Rect("Header", safe, new Vector2(900, 140), Vector2.zero);
            header.anchorMin = header.anchorMax = header.pivot = new Vector2(0.5f, 1);
            header.anchoredPosition = new Vector2(0, -20);
            header.gameObject.AddComponent<MenuFit>().Configure(header, safe, new Vector2(1000, 170));
            NeonKit.Title("LEVELS", header, Vector2.zero, 64);
            BackButton = NeonKit.IconButton("Back", header, "icon_back", new Vector2(-390, 0));
            BackButton.onClick.AddListener(() => onBack());
            Scroll = UiFactory.ScrollGrid(safe);
            // Manual layout: world cards with numbered candies instead of the plain grid.
            DestroyImmediate(Scroll.content.GetComponent<UnityEngine.UI.ContentSizeFitter>()); DestroyImmediate(Scroll.content.GetComponent<UnityEngine.UI.GridLayoutGroup>());
        }
        /// <summary>Reuses all tile objects when count is unchanged; callbacks validate the current tile state.</summary>
        public void Refresh(IReadOnlyList<LevelTile> value)
        {
            tiles = value ?? Array.Empty<LevelTile>();
            while (buttons.Count > tiles.Count)
            { int i = buttons.Count - 1; DestroyImmediate(buttons[i].transform.parent.gameObject); buttons.RemoveAt(i); faces.RemoveAt(i); rings.RemoveAt(i); stars.RemoveAt(i); locks.RemoveAt(i); }
            while (buttons.Count < tiles.Count)
            {
                int index = buttons.Count;
                var holder = UiFactory.Rect("Tile " + (index + 1), Scroll.content, new Vector2(180, 180), Vector2.zero);
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 1);
                var ring = UiFactory.Rect("Ring", holder, Vector2.zero, Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();
                UiFactory.Stretch(ring.rectTransform); ring.rectTransform.offsetMin = new Vector2(-14, -10); ring.rectTransform.offsetMax = new Vector2(10, 14);
                ring.sprite = BrandArt.SpriteOf("candy_chip", new Vector4(40, 40, 40, 40)); ring.type = UnityEngine.UI.Image.Type.Sliced; ring.color = new Color32(255, 224, 102, 255); ring.raycastTarget = false;
                var button = UiFactory.Button("Level " + (index + 1), holder, Vector2.zero);
                var rect = (RectTransform)button.transform; UiFactory.Stretch(rect);
                var face = (UnityEngine.UI.Image)button.targetGraphic; GlassKit.Apply(face, GlassKit.Kind.Tile, WorldColors[0]);
                NeonKit.SetRim(button.transform, "neon_btn_rim", NeonKit.ButtonBorder, Color.clear);
                button.onClick.AddListener(() => { if (index < tiles.Count && tiles[index].State != LevelTileState.Locked) start(tiles[index].Index); });
                button.gameObject.AddComponent<LockedTileTap>().Tapped += () => { if (!button.interactable) TapLocked(index); };
                var label=button.GetComponentInChildren<UnityEngine.UI.Text>();
                label.resizeTextForBestFit=false;label.supportRichText=true;label.horizontalOverflow=HorizontalWrapMode.Overflow;label.verticalOverflow=VerticalWrapMode.Overflow;
                label.rectTransform.anchorMin=new Vector2(0,.36f);label.rectTransform.anchorMax=new Vector2(1,.96f);
                label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;label.fontSize=64;label.color=Color.white;
                var lockIcon=NeonKit.Icon("Lock",button.transform,"icon_lock",70,Vector2.zero);lockIcon.rectTransform.anchorMin=lockIcon.rectTransform.anchorMax=new Vector2(.5f,.6f);lockIcon.rectTransform.anchoredPosition=Vector2.zero;
                var starRoot = UiFactory.Rect("SavedStars", button.transform, new Vector2(120,32), Vector2.zero);
                var display = starRoot.gameObject.AddComponent<StarDisplay>(); display.Build(button.transform, 34, 40);
                starRoot.anchorMin = starRoot.anchorMax = new Vector2(.5f,.24f); starRoot.anchoredPosition = Vector2.zero;
                stars.Add(display); faces.Add(face); rings.Add(ring.gameObject); buttons.Add(button); locks.Add(lockIcon.gameObject);
            }
            for (int i = 0; i < tiles.Count; i++)
            {
                LevelTile tile = tiles[i]; var button = buttons[i];
                bool locked = tile.State == LevelTileState.Locked, done = tile.State == LevelTileState.Completed;
                button.interactable = !locked;
                stars[i].SetCount(tile.BestStars); stars[i].gameObject.SetActive(done);
                var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
                label.text = locked ? "" : "<size=" + (tile.Number >= 100 ? 54 : 64) + ">" + tile.Number + "</size>";
                label.gameObject.SetActive(!locked);
                faces[i].color = locked ? LockedColor : WorldColors[(tile.Index / WorldSize) % WorldColors.Length];
                var colors = button.colors; colors.disabledColor = Color.white; button.colors = colors;
                locks[i].SetActive(locked);
                rings[i].SetActive(tile.IsResume && !locked);
            }
            BuildWorldCards();
            lastSize = new Vector2(-1, -1); UpdateLayout(); RevealResume();
        }

        private void BuildWorldCards()
        {
            int worlds = (tiles.Count + WorldSize - 1) / WorldSize;
            while (worldCards.Count > worlds) { int i = worldCards.Count - 1; DestroyImmediate(worldCards[i].gameObject); worldCards.RemoveAt(i); worldTitles.RemoveAt(i); worldStars.RemoveAt(i); }
            while (worldCards.Count < worlds)
            {
                var card = UiFactory.Rect("World " + (worldCards.Count + 1), Scroll.content, Vector2.zero, Vector2.zero);
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 1); card.pivot = new Vector2(0.5f, 1); card.SetAsFirstSibling();
                var image = card.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = BrandArt.SpriteOf("candy_card_white", new Vector4(70, 70, 70, 70));
                image.type = UnityEngine.UI.Image.Type.Sliced; image.color = new Color(1, 1, 1, 0.62f); image.raycastTarget = false;
                var title = BrandArt.Text("Title", card, "", 44, new Vector2(500, 70), Vector2.zero, BrandArt.Ink); title.alignment = TextAnchor.MiddleLeft;
                var outline = title.GetComponent<UnityEngine.UI.Outline>(); if (outline != null) outline.enabled = false;
                var total = BrandArt.Text("Stars", card, "", 38, new Vector2(320, 70), Vector2.zero, new Color32(255, 170, 0, 255)); total.alignment = TextAnchor.MiddleRight;
                var o2 = total.GetComponent<UnityEngine.UI.Outline>(); if (o2 != null) o2.effectColor = new Color(0.55f, 0.32f, 0f, 0.6f);
                foreach (var t in new[] { title.rectTransform, total.rectTransform }) { t.anchorMin = t.anchorMax = t.pivot = new Vector2(t == title.rectTransform ? 0 : 1, 1); }
                worldCards.Add(card); worldTitles.Add(title); worldStars.Add(total);
            }
            for (int w = 0; w < worlds; w++)
            {
                int first = w * WorldSize, last = Mathf.Min(tiles.Count, first + WorldSize), earned = 0;
                for (int i = first; i < last; i++) earned += Mathf.Clamp(tiles[i].BestStars, 0, 3);
                worldTitles[w].text = "WORLD " + (w + 1);
                worldStars[w].text = "★ " + earned + "/" + (last - first) * 3;
            }
        }

        /// <summary>Scrolls the continue tile into the viewport after layout is calculated.</summary>
        public void RevealResume()
        {
            if (tiles == null || Root == null || !Root.gameObject.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < tiles.Count && i < tileY.Count; i++) if (tiles[i].IsResume)
            {
                float height = Scroll.content.rect.height - Scroll.viewport.rect.height;
                float y = Mathf.Max(0, tileY[i] - TileSize);
                Scroll.verticalNormalizedPosition = height > 0 ? 1 - Mathf.Clamp01(y / height) : 1;
                break;
            }
        }
        private void LateUpdate() => UpdateLayout();
        private void UpdateLayout()
        {
            if (Scroll == null || tiles == null) return;
            Vector2 size = Scroll.viewport.rect.size; if (size == lastSize || size.x <= 0) return; lastSize = size;
            const float margin = 12, pad = 30, gap = 26, header = 96, cardGap = 34;
            float cardWidth = Mathf.Min(size.x - margin * 2, 1000);
            TileSize = Mathf.Floor((cardWidth - pad * 2 - gap * (Columns - 1)) / Columns);
            float y = margin; tileY.Clear();
            for (int w = 0; w < worldCards.Count; w++)
            {
                int first = w * WorldSize, last = Mathf.Min(tiles.Count, first + WorldSize), rows = (last - first + Columns - 1) / Columns;
                float cardHeight = header + rows * (TileSize + gap) - gap + pad;
                var card = worldCards[w]; card.sizeDelta = new Vector2(cardWidth, cardHeight); card.anchoredPosition = new Vector2(0, -y);
                worldTitles[w].rectTransform.anchoredPosition = new Vector2(pad, -14); worldStars[w].rectTransform.anchoredPosition = new Vector2(-pad, -14);
                for (int i = first; i < last; i++)
                {
                    int k = i - first, row = k / Columns, col = k % Columns;
                    float x = -cardWidth / 2 + pad + col * (TileSize + gap) + TileSize / 2, ty = y + header + row * (TileSize + gap) + TileSize / 2;
                    var holder = (RectTransform)buttons[i].transform.parent; holder.sizeDelta = new Vector2(TileSize, TileSize); holder.anchoredPosition = new Vector2(x, -ty);
                    tileY.Add(ty);
                }
                y += cardHeight + cardGap;
            }
            Scroll.content.sizeDelta = new Vector2(0, y + margin);
        }
    }
}
