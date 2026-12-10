using System;
using System.Collections.Generic;
using System.Globalization;
using ArrowEscape.Core;
using ArrowEscape.Data;
using ArrowEscape.View;
using UnityEngine;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Step 21 Coin Store, opened from the coin pill's "+": a one-time Starter Pack, Remove Ads, six coin packs,
    /// daily free coin videos and Restore Purchases. Payments go through <see cref="StorePurchases.Service"/>
    /// (Google Play Billing, connected later); until then a buy explains that payments open soon.
    /// </summary>
    public sealed class CoinStoreView : MonoBehaviour
    {
        private InventoryService inventory;
        private GameController game;
        private CoinCounter counter;
        private UnityEngine.UI.ScrollRect scroll;
        private UnityEngine.UI.Text freeText, noAdsLabel;
        private RectTransform starterRow;
        private readonly Dictionary<string, UnityEngine.UI.Button> buy = new Dictionary<string, UnityEngine.UI.Button>();
        private readonly Dictionary<string, UnityEngine.UI.Text> prices = new Dictionary<string, UnityEngine.UI.Text>();
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly Color Muted = new Color32(110, 98, 150, 255);
        /// <summary>Width the store content is laid out at before scaling to the screen.</summary>
        public const float DesignWidth = 1010f;

        /// <summary>Screen root.</summary>
        public RectTransform Root { get; private set; }
        /// <summary>True while open.</summary>
        public bool IsVisible => Root != null && Root.gameObject.activeSelf;
        /// <summary>Closes the store.</summary>
        public UnityEngine.UI.Button BackButton { get; private set; }
        /// <summary>Restores one-time purchases from the store.</summary>
        public UnityEngine.UI.Button RestoreButton { get; private set; }
        /// <summary>Watches a rewarded video for free coins.</summary>
        public UnityEngine.UI.Button FreeVideoButton { get; private set; }
        /// <summary>Buy button per product id.</summary>
        public IReadOnlyDictionary<string, UnityEngine.UI.Button> BuyButtons => buy;
        /// <summary>The Starter Pack row (hidden once bought).</summary>
        public RectTransform StarterRow => starterRow;
        /// <summary>Last message shown to the player (tests read it).</summary>
        public string LastNotice { get; private set; }
        /// <summary>Today's yyyymmdd key for the free-video limit.</summary>
        public Func<int> DayKey { get; set; }
        /// <summary>Shows a short message (the app's toast): text, icon art.</summary>
        public Action<string, string> Notify { get; set; }
        /// <summary>Raised when the store closes.</summary>
        public event Action Closed;

        /// <summary>Builds the hidden store page.</summary>
        public void Build(Transform parent, GameController controller)
        {
            game = controller;
            Root = UiFactory.ScreenRoot("CoinStore", parent, BrandArt.Space, out var safe);
            NeonKit.Backdrop(Root, .6f);
            // Header: same geometry as the home page and shop, so the coin pill stays under the player's finger.
            var header = UiFactory.Rect("Header", safe, new Vector2(960, 150), Vector2.zero);
            header.anchorMin = header.anchorMax = header.pivot = new Vector2(.5f, 1); header.anchoredPosition = new Vector2(0, -16);
            header.gameObject.AddComponent<MenuFit>().Configure(header, safe, new Vector2(1000, 170));
            BackButton = NeonKit.IconButton("Back", header, "icon_back", new Vector2(-420, -62)); BackButton.onClick.AddListener(Close);
            NeonKit.Title("COIN STORE", header, new Vector2(-50, -62), 58, 440);
            var pill = BrandArt.Image("Coins", header, "ui_pill", new Vector2(300, 92), new Vector2(330, -62), NeonKit.PillBorder);
            if (pill.sprite == null) pill.color = new Color(.16f, .11f, .48f, .95f);
            NeonKit.Icon("CoinIcon", pill.transform, "icon_coin", 66, new Vector2(-105, 0));
            var coinsText = BrandArt.Text("CoinsText", pill.transform, "0", 36, new Vector2(190, 60), new Vector2(25, 0), Color.white);
            counter = coinsText.gameObject.AddComponent<CoinCounter>(); counter.Bind(coinsText);
            for (int i = 0; i < header.childCount; i++) { var child = (RectTransform)header.GetChild(i); child.anchorMin = child.anchorMax = new Vector2(.5f, 1); }

            scroll = BuildScroll(safe);
            var content = scroll.content;
            starterRow = Row(content, 420); BuildStarter(starterRow);
            BuildNoAds(Row(content, 240));
            var section = Row(content, 90);
            Sticker(BrandArt.Text("Section", section, "COIN PACKS", 50, new Vector2(900, 80), Vector2.zero, Color.white));
            var packs = CoinStoreCatalog.Packs;
            for (int i = 0; i < packs.Count; i += 2)
            {
                var row = Row(content, 540);
                BuildPack(row, packs[i], -255);
                if (i + 1 < packs.Count) BuildPack(row, packs[i + 1], 255);
            }
            BuildFreeVideo(Row(content, 230));
            BuildFooter(Row(content, 170));
            Root.gameObject.SetActive(false);
        }

        /// <summary>Connects the saved wallet.</summary>
        public void Bind(InventoryService service)
        {
            if (inventory != null) inventory.Shop.CoinsChanged -= OnCoins;
            inventory = service; if (inventory == null) return;
            inventory.Shop.CoinsChanged += OnCoins; counter.SetValue(inventory.State.Coins, false);
            if (IsVisible) Refresh();
        }

        /// <summary>Opens the store at the top.</summary>
        public void Show()
        {
            if (inventory == null) return;
            Root.gameObject.SetActive(true); Root.SetAsLastSibling();
            counter.SetValue(inventory.State.Coins, false); Refresh();
            Canvas.ForceUpdateCanvases(); scroll.content.GetComponent<WidthFit>().Apply();
            scroll.verticalNormalizedPosition = 1;
        }

        /// <summary>Closes the store.</summary>
        public void Close() { if (!IsVisible) return; Root.gameObject.SetActive(false); Closed?.Invoke(); }

        /// <summary>Scrolls the list (1 = top, 0 = bottom).</summary>
        public void ScrollTo(float normalized) { if (scroll != null) scroll.verticalNormalizedPosition = Mathf.Clamp01(normalized); }

        /// <summary>Platform Back: closes the store.</summary>
        public bool HandleBack() { if (!IsVisible) return false; Close(); return true; }

        /// <summary>Starts a purchase of <paramref name="id"/>.</summary>
        public void Buy(string id)
        {
            var pack = CoinStoreCatalog.Find(id);
            if (pack == null || inventory == null) return;
            if (!CoinStoreRules.CanBuy(inventory.State, pack)) { Notice("ALREADY OWNED", "icon_check"); return; }
            var service = StorePurchases.Service;
            if (service != null && service.IsAvailable) { service.Buy(id, result => OnResult(pack, result)); return; }
            // Editor and development builds simulate a successful payment so the flow can be tested end to end.
            if (EconomyConfig.DeveloperGrantEnabled || CoinStoreCatalog.FreeDuringTesting) { Deliver(pack, "FREE TEST PURCHASE\n"); return; }
            Notice("PAYMENTS OPEN SOON\nCoin packs arrive next update", "icon_coin");
        }

        private void OnResult(CoinPack pack, StorePurchaseResult result)
        {
            switch (result)
            {
                case StorePurchaseResult.Success: Deliver(pack, ""); break;
                case StorePurchaseResult.Pending: Notice("PAYMENT PENDING\nCoins arrive once it clears", "icon_coin"); break;
                case StorePurchaseResult.Cancelled: break;
                default: Notice("PURCHASE FAILED\nNo money was taken", "icon_coin"); break;
            }
        }

        private void Deliver(CoinPack pack, string prefix)
        {
            if (!CoinStoreRules.Grant(inventory.Shop, pack)) return;
            inventory.Save(); game?.RequestUiFeedback(UiFeedbackCue.Purchase);
            string extra = pack.RemovesAds ? "\nADS REMOVED" : pack.Hints > 0 ? "\n+" + pack.Hints + " HINTS  +" + pack.Undos + " UNDOS" : "";
            Notice(prefix + "+" + pack.Coins.ToString("N0", Invariant) + " COINS" + extra, "icon_coin");
            Refresh();
        }

        /// <summary>Watches a rewarded video for <see cref="CoinStoreCatalog.FreeVideoCoins"/> coins (five a day).</summary>
        public void WatchFreeVideo()
        {
            if (inventory == null) return;
            int day = DayKey != null ? DayKey() : 0;
            if (CoinStoreRules.FreeVideosLeft(inventory.State, day) <= 0) { Notice("NO FREE COINS LEFT\nCome back tomorrow", "Daily/icon_ad"); return; }
            void Done(bool earned)
            {
                if (earned && CoinStoreRules.GrantFreeVideo(inventory.Shop, day))
                { inventory.Save(); game?.RequestUiFeedback(UiFeedbackCue.Coin); Notice("+" + CoinStoreCatalog.FreeVideoCoins + " FREE COINS", "icon_coin"); }
                Refresh();
            }
            if (RewardedAds.Service == null) Done(true); else RewardedAds.Service.Show("coin_store", Done);
        }

        /// <summary>Restores one-time purchases (Starter Pack, Remove Ads) from the store account.</summary>
        public void Restore()
        {
            var service = StorePurchases.Service;
            if (service == null || !service.IsAvailable || inventory == null) { Notice("NOTHING TO RESTORE\nYou have no store purchases", "icon_check"); return; }
            int restored = 0;
            service.Restore(id => { if (CoinStoreRules.Restore(inventory.State, id)) restored++; },
                () => { if (restored > 0) inventory.Save(); Notice(restored > 0 ? "PURCHASES RESTORED" : "NO PURCHASES TO RESTORE", "icon_check"); Refresh(); });
        }

        /// <summary>Updates ownership, prices and the free-video counter.</summary>
        public void Refresh()
        {
            if (inventory == null) return;
            var state = inventory.State;
            starterRow.gameObject.SetActive(CoinStoreRules.CanBuy(state, CoinStoreCatalog.Starter));
            bool noAds = CoinStoreRules.AdsRemoved(state);
            buy[CoinStoreCatalog.NoAdsId].interactable = !noAds;
            noAdsLabel.text = noAds ? "Ads are off. Thank you!" : "No banners or full-screen ads\n+1,000 bonus coins";
            var service = StorePurchases.Service;
            foreach (var pack in CoinStoreCatalog.All)
            {
                if (!prices.TryGetValue(pack.Id, out var label)) continue;
                string local = service != null && service.IsAvailable ? service.LocalizedPrice(pack.Id) : null;
                label.text = pack.OneTime && CoinStoreRules.Owns(state, pack.Id) ? "OWNED" : string.IsNullOrEmpty(local) ? pack.Price : local;
            }
            int day = DayKey != null ? DayKey() : 0, left = CoinStoreRules.FreeVideosLeft(state, day);
            freeText.text = "Watch a short video: +" + CoinStoreCatalog.FreeVideoCoins + " coins\n" + left + " / " + CoinStoreCatalog.FreeVideosPerDay + " left today";
            FreeVideoButton.interactable = left > 0;
        }

        private void OnCoins(int value) => counter.SetValue(value);
        private void Notice(string text, string icon) { LastNotice = text; Notify?.Invoke(text, icon); }
        private void OnDestroy() { if (inventory != null) inventory.Shop.CoinsChanged -= OnCoins; }

        // ---------------- building blocks ----------------

        private void BuildStarter(RectTransform row)
        {
            var p = CoinStoreCatalog.Starter;
            var card = Card("StarterCard", row, new Vector2(1000, 390), Vector2.zero, new Color32(255, 236, 247, 255));
            BrandArt.Image("Glow", card, "Glass/avatar_glow", new Vector2(420, 420), new Vector2(-300, -5)).color = new Color(1f, .82f, .35f, .45f);
            BrandArt.Image("Art", card, "Store/starter", new Vector2(330, 330), new Vector2(-300, -10));
            Ribbon(card, p.Badge, MainMenuView.StickerPink, new Vector2(-300, 178), 360);
            Ink(card, "STARTER PACK", 54, new Vector2(520, 70), new Vector2(170, 120), TextAnchor.MiddleLeft);
            Chip(card, "icon_coin", p.Coins.ToString("N0", Invariant), new Vector2(20, 35), 200);
            Chip(card, "icon_hint", "x" + p.Hints, new Vector2(225, 35), 150);
            Chip(card, "icon_undo", "x" + p.Undos, new Vector2(385, 35), 150);
            var was = Ink(card, p.WasPrice, 40, new Vector2(170, 60), new Vector2(40, -100), TextAnchor.MiddleCenter); was.color = Muted;
            var strike = UiFactory.Rect("Strike", was.transform, new Vector2(120, 6), Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();
            strike.color = new Color32(240, 60, 110, 255); strike.raycastTarget = false; strike.rectTransform.localEulerAngles = new Vector3(0, 0, -10);
            PriceButton(card, p, MainMenuView.StickerPink, new Vector2(300, -100), new Vector2(320, 116));
        }

        private void BuildNoAds(RectTransform row)
        {
            var p = CoinStoreCatalog.NoAds;
            var card = Card("NoAdsCard", row, new Vector2(1000, 220), Vector2.zero, Color.white);
            BrandArt.Image("Art", card, "Store/no_ads", new Vector2(190, 190), new Vector2(-385, 0));
            Ink(card, "REMOVE ADS", 46, new Vector2(440, 60), new Vector2(-40, 42), TextAnchor.MiddleLeft);
            noAdsLabel = Ink(card, "", 28, new Vector2(440, 84), new Vector2(-40, -30), TextAnchor.MiddleLeft); noAdsLabel.color = Muted;
            PriceButton(card, p, MainMenuView.StickerMint, new Vector2(345, 0), new Vector2(260, 108));
        }

        private void BuildPack(RectTransform row, CoinPack p, float x)
        {
            var card = Card("Pack_" + p.Id, row, new Vector2(490, 520), new Vector2(x, 0), Color.white);
            BrandArt.Image("Glow", card, "Glass/avatar_glow", new Vector2(300, 300), new Vector2(0, 95)).color = new Color(1f, .85f, .4f, .35f);
            BrandArt.Image("Art", card, "Store/" + p.Art, new Vector2(270, 270), new Vector2(0, 100));
            if (!string.IsNullOrEmpty(p.Badge)) Ribbon(card, p.Badge, p.Badge == "POPULAR" ? MainMenuView.StickerPink : MainMenuView.StickerViolet, new Vector2(0, 250), 270);
            if (p.BonusPercent > 0)
            {
                var chip = GlassKit.Apply(UiFactory.Rect("Bonus", card, new Vector2(170, 64), new Vector2(150, 205)).gameObject.AddComponent<UnityEngine.UI.Image>(), GlassKit.Kind.Pill, MainMenuView.StickerMint);
                chip.raycastTarget = false; chip.rectTransform.localEulerAngles = new Vector3(0, 0, 8);
                Sticker(BrandArt.Text("Label", chip.transform, "+" + p.BonusPercent + "%", 30, new Vector2(150, 50), new Vector2(0, 3), Color.white));
            }
            var title = Ink(card, p.Title, 30, new Vector2(440, 44), new Vector2(0, -42), TextAnchor.MiddleCenter); title.color = Muted;
            var amount = BrandArt.Text("Coins", card, p.Coins.ToString("N0", Invariant), 56, new Vector2(300, 70), new Vector2(28, -96), new Color32(255, 196, 40, 255));
            amount.GetComponent<UnityEngine.UI.Outline>().effectDistance = new Vector2(3, -3);
            float half = Mathf.Min(150, amount.preferredWidth * .5f);
            NeonKit.Icon("CoinIcon", card, "icon_coin", 58, new Vector2(28 - half - 40, -96));
            PriceButton(card, p, MainMenuView.StickerViolet, new Vector2(0, -190), new Vector2(380, 106));
        }

        private void BuildFreeVideo(RectTransform row)
        {
            var card = Card("FreeCard", row, new Vector2(1000, 210), Vector2.zero, new Color32(236, 250, 255, 255));
            BrandArt.Image("Art", card, "Store/free_video", new Vector2(180, 180), new Vector2(-390, 0));
            Ink(card, "FREE COINS", 46, new Vector2(440, 60), new Vector2(-40, 40), TextAnchor.MiddleLeft);
            freeText = Ink(card, "", 28, new Vector2(440, 84), new Vector2(-40, -32), TextAnchor.MiddleLeft); freeText.color = Muted;
            FreeVideoButton = PillButton(card, "WATCH", MainMenuView.StickerSky, new Vector2(345, 0), new Vector2(260, 108), out _);
            NeonKit.Icon("Ad", FreeVideoButton.transform, "Daily/icon_ad", 54, new Vector2(-85, 2));
            FreeVideoButton.GetComponentInChildren<UnityEngine.UI.Text>().rectTransform.anchoredPosition = new Vector2(25, 3);
            FreeVideoButton.onClick.AddListener(WatchFreeVideo);
        }

        private void BuildFooter(RectTransform row)
        {
            RestoreButton = PillButton(row, "Restore Purchases", MainMenuView.StickerViolet, new Vector2(0, 30), new Vector2(460, 96), out var label);
            label.fontSize = label.resizeTextMaxSize = 34;
            RestoreButton.onClick.AddListener(Restore);
            var note = BrandArt.Text("Note", row, CoinStoreCatalog.FreeDuringTesting ? "Testing build: every purchase is free. No payment is taken." : "Prices in INR. Payments are processed securely by Google Play.", 24, new Vector2(960, 40), new Vector2(0, -50), Color.white);
            note.horizontalOverflow = HorizontalWrapMode.Wrap; note.fontSize = 26;
            note.GetComponent<UnityEngine.UI.Outline>().enabled = false;
            var soft = note.gameObject.AddComponent<UnityEngine.UI.Shadow>(); soft.effectColor = new Color(.17f, .11f, .32f, .55f); soft.effectDistance = new Vector2(0, -2);
        }

        private static UnityEngine.UI.ScrollRect BuildScroll(RectTransform safe)
        {
            var root = UiFactory.Rect("StoreScroll", safe, Vector2.zero, Vector2.zero); UiFactory.Stretch(root);
            root.offsetMin = new Vector2(24, 0); root.offsetMax = new Vector2(-24, -186);
            var view = root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            var viewport = UiFactory.Panel("Viewport", root, new Color(0, 0, 0, 0), true); viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var content = UiFactory.Rect("Content", viewport, Vector2.zero, Vector2.zero);
            // Designed at 1000 units wide and scaled down uniformly on narrower screens, so cards never overflow.
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1); content.sizeDelta = new Vector2(DesignWidth, 0);
            content.gameObject.AddComponent<WidthFit>().Configure(content, viewport, DesignWidth);
            var layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 22; layout.padding = new RectOffset(0, 0, 30, 60);
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false; layout.childForceExpandWidth = true; layout.childAlignment = TextAnchor.UpperCenter;
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            view.viewport = viewport; view.content = content; view.horizontal = false; view.scrollSensitivity = 50;
            view.movementType = UnityEngine.UI.ScrollRect.MovementType.Elastic;
            return view;
        }

        private static RectTransform Row(Transform content, float height)
        {
            var row = UiFactory.Rect("Row", content, new Vector2(0, height), Vector2.zero);
            var element = row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); element.preferredHeight = element.minHeight = height;
            return row;
        }

        private static RectTransform Card(string name, Transform parent, Vector2 size, Vector2 position, Color tint)
        {
            var image = UiFactory.Rect(name, parent, size, position).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = BrandArt.SpriteOf("candy_card_white", new Vector4(70, 70, 70, 70)); image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = image.sprite != null ? tint : new Color(tint.r, tint.g, tint.b, .95f); image.raycastTarget = false;
            return image.rectTransform;
        }

        private static UnityEngine.UI.Text Ink(Transform parent, string value, int size, Vector2 box, Vector2 position, TextAnchor align)
        {
            var text = UiFactory.Text("Text", parent, value, size, box, position);
            text.font = BrandArt.Display; text.color = BrandArt.Ink; text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = false; text.fontSize = size; text.raycastTarget = false;
            var outline = text.GetComponent<UnityEngine.UI.Outline>(); if (outline != null) outline.enabled = false;
            return text;
        }

        private static UnityEngine.UI.Text Sticker(UnityEngine.UI.Text text)
        {
            var outline = text.GetComponent<UnityEngine.UI.Outline>(); if (outline == null) outline = text.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = BrandArt.Ink; outline.effectDistance = new Vector2(3, -3);
            var shadow = text.gameObject.AddComponent<UnityEngine.UI.Shadow>(); shadow.effectColor = BrandArt.Ink; shadow.effectDistance = new Vector2(2, -5);
            text.raycastTarget = false;
            return text;
        }

        private static void Ribbon(Transform card, string text, Color tint, Vector2 position, float width)
        {
            var image = GlassKit.Apply(UiFactory.Rect("Badge", card, new Vector2(width, 70), position).gameObject.AddComponent<UnityEngine.UI.Image>(), GlassKit.Kind.Pill, tint);
            image.raycastTarget = false;
            Sticker(BrandArt.Text("Label", image.transform, text, 30, new Vector2(width - 30, 50), new Vector2(0, 3), Color.white));
        }

        private static void Chip(Transform card, string icon, string value, Vector2 position, float width)
        {
            var chip = UiFactory.Rect("Chip", card, new Vector2(width, 80), position).gameObject.AddComponent<UnityEngine.UI.Image>();
            chip.sprite = BrandArt.SpriteOf("candy_chip", new Vector4(30, 30, 30, 30)); chip.type = UnityEngine.UI.Image.Type.Sliced;
            chip.color = new Color32(255, 255, 255, 255); chip.raycastTarget = false;
            var art = BrandArt.Image("Icon", chip.transform, icon, new Vector2(54, 54), new Vector2(-width * .5f + 38, 0));
            if (icon != "icon_coin") art.color = MainMenuView.StickerViolet;
            Ink(chip.transform, value, 34, new Vector2(width - 70, 60), new Vector2(26, 2), TextAnchor.MiddleCenter);
        }

        private UnityEngine.UI.Button PriceButton(Transform card, CoinPack pack, Color tint, Vector2 position, Vector2 size)
        {
            var button = PillButton(card, pack.Price, tint, position, size, out var label);
            buy[pack.Id] = button; prices[pack.Id] = label;
            string id = pack.Id; button.onClick.AddListener(() => Buy(id));
            return button;
        }

        private static UnityEngine.UI.Button PillButton(Transform parent, string text, Color tint, Vector2 position, Vector2 size, out UnityEngine.UI.Text label)
        {
            var image = UiFactory.Rect("Button", parent, size, position).gameObject.AddComponent<UnityEngine.UI.Image>();
            GlassKit.Apply(image, GlassKit.Kind.Pill, tint); image.raycastTarget = true;
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.82f, .85f, .95f); colors.disabledColor = new Color(.62f, .62f, .7f, .85f);
            button.colors = colors;
            image.gameObject.AddComponent<ButtonFeel>();
            label = Sticker(BrandArt.Text("Label", image.transform, text, 42, size - new Vector2(40, 30), new Vector2(0, 4), Color.white));
            return button;
        }
    }

    /// <summary>Scales a fixed-width rectangle down (never up) so it fits its viewport's width.</summary>
    public sealed class WidthFit : MonoBehaviour
    {
        private RectTransform target, viewport; private float width;
        /// <summary>Current scale (1 = full size).</summary>
        public float Scale => target != null ? target.localScale.x : 1f;
        /// <summary>Sets what to scale and against which viewport.</summary>
        public void Configure(RectTransform rect, RectTransform view, float designWidth) { target = rect; viewport = view; width = designWidth; Apply(); }
        /// <summary>Recomputes the scale now.</summary>
        public void Apply()
        {
            if (target == null || viewport == null || width <= 0) return;
            float w = viewport.rect.width; if (w <= 0) return;
            float s = Mathf.Min(1f, w / width);
            if (!Mathf.Approximately(target.localScale.x, s)) target.localScale = new Vector3(s, s, 1);
        }
        private void LateUpdate() => Apply();
    }
}
