using ArrowEscape.Core;
using UnityEngine;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Neon home page: stars / profile / coins header, the chrome ARROWS ESCAPE logo, a big PLAY button and three tiles.
    /// Public members keep the earlier menu API so navigation code and tests stay unchanged.
    /// </summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        // 9-slice borders (left, bottom, right, top) of the neon frame art in pixels.
        private static readonly Vector4 PrimaryBorder = new Vector4(80, 95, 80, 75);
        private static readonly Vector4 PillBorder = new Vector4(40, 40, 40, 40);
        private const float EntranceStagger = 0.06f, EntranceTime = 0.3f;

        private NeonMenuBackground background;
        private CoinCounter coins;
        private RectTransform[] entranceItems;
        private CanvasGroup[] entranceGroups;
        private Vector2[] entranceRest;
        private RectTransform logo;
        private UnityEngine.UI.Image playGlow;
        private float elapsed;
        private string themeId = "paper";

        /// <summary>Menu screen root.</summary>
        public RectTransform Root { get; private set; }
        /// <summary>Starts the continue level.</summary>
        public UnityEngine.UI.Button PlayButton { get; private set; }
        /// <summary>"LEVEL N" under PLAY: the level the player continues from.</summary>
        public UnityEngine.UI.Text PlayLevelText { get; private set; }
        /// <summary>Level selection tile.</summary>
        public UnityEngine.UI.Button LevelsButton { get; private set; }
        /// <summary>Shop tile.</summary>
        public UnityEngine.UI.Button ShopButton { get; private set; }
        /// <summary>Settings tile.</summary>
        public UnityEngine.UI.Button SettingsButton { get; private set; }
        /// <summary>Opens the daily puzzle page.</summary>
        public UnityEngine.UI.Button DailyButton { get; private set; }
        /// <summary>Opens the daily rewards calendar.</summary>
        public UnityEngine.UI.Button RewardsButton { get; private set; }
        /// <summary>Streak count on the daily button.</summary>
        public UnityEngine.UI.Text StreakText { get; private set; }
        /// <summary>Red dot when today's reward is waiting.</summary>
        public UnityEngine.UI.Image RewardDot { get; private set; }
        /// <summary>Updates the daily button streak and the reward dot.</summary>
        public void SetDaily(int streak, bool solvedToday, bool rewardWaiting)
        {
            if (StreakText == null) return;
            StreakText.text = streak.ToString(); dailyFire.sprite = BrandArt.SpriteOf(streak > 0 ? "Daily/icon_fire" : "Daily/icon_fire_dim");
            dailyCheck.gameObject.SetActive(solvedToday); RewardDot.gameObject.SetActive(rewardWaiting);
        }
        private UnityEngine.UI.Image dailyFire, dailyCheck;
        /// <summary>Side of the four home tiles.</summary>
        public const float TileSize = 214;
        /// <summary>Vertical position of the four home tiles in the menu column.</summary>
        public const float TileY = -548;
        /// <summary>PLAY and JOURNEY share this size.</summary>
        public static readonly Vector2 PlaySize = new Vector2(700, 176);
        private const float PlayY = -128, JourneyY = -330;
        private static readonly Color SubText = new Color32(255, 246, 236, 255);
        /// <summary>Opens the Journey road map (under PLAY).</summary>
        public UnityEngine.UI.Button JourneyButton { get; private set; }
        /// <summary>The player's name under the profile badge (blackletter).</summary>
        public UnityEngine.UI.Text PlayerNameText { get; private set; }
        /// <summary>Journey lives on the JOURNEY button.</summary>
        public UnityEngine.UI.Text JourneyLivesText { get; private set; }
        /// <summary>Shows the profile name.</summary>
        public void SetPlayerName(string name) { if (PlayerNameText != null) PlayerNameText.text = PlayerNameRules.Display(name); }
        /// <summary>Shows the Journey lives left.</summary>
        public void SetJourneyLives(int lives) { if (JourneyLivesText != null) JourneyLivesText.text = lives + " / " + JourneyLifeRules.Max; }
        /// <summary>Animation of premium avatars and frames on the profile badge.</summary>
        public AvatarPulse AvatarMotion { get; private set; }
        /// <summary>Profile button in the header.</summary>
        public UnityEngine.UI.Button ProfileButton { get; private set; }
        /// <summary>The player's avatar in their frame, on the profile button.</summary>
        public AvatarBadge Avatar { get; private set; }
        /// <summary>Star counter; opens level select.</summary>
        public UnityEngine.UI.Button StarsButton { get; private set; }
        /// <summary>Retained platform quit API (hidden).</summary>
        public UnityEngine.UI.Button QuitButton { get; private set; }
        /// <summary>Retained completion summary (hidden, still updated).</summary>
        public UnityEngine.UI.Text CompletedText { get; private set; }
        /// <summary>Retained continue subtitle (hidden, still updated).</summary>
        public UnityEngine.UI.Text ContinueText { get; private set; }
        /// <summary>Coin counter; opens the shop.</summary>
        public UnityEngine.UI.Button CoinsButton { get; private set; }
        /// <summary>Visible coin balance.</summary>
        public UnityEngine.UI.Text CoinsText { get; private set; }
        /// <summary>Best stars out of the catalog's available stars.</summary>
        public UnityEngine.UI.Text StarsText { get; private set; }
        /// <summary>The home page always uses the neon backdrop; themes only change the play area.</summary>
        public IMenuBackground Background => background;
        /// <summary>Last theme id passed to SetTheme (kept for callers; the home page itself stays neon).</summary>
        public string ThemeId => themeId;

        /// <summary>Builds the runtime screen once.</summary>
        public void Build(Transform parent)
        {
            if (Root != null) return;
            Root = UiFactory.ScreenRoot("MainMenu", parent, BrandArt.Space, out var safe);
            var bg = UiFactory.Rect("MenuBackground", Root, Vector2.zero, Vector2.zero); UiFactory.Stretch(bg); bg.SetAsFirstSibling();
            background = bg.gameObject.AddComponent<NeonMenuBackground>(); background.Build(bg);

            RectTransform header = BuildHeader(safe);

            var area = UiFactory.Rect("MenuContent", safe, Vector2.zero, Vector2.zero); UiFactory.Stretch(area); area.offsetMax = new Vector2(0, -180);
            var column = UiFactory.Column(area, 900, 1500);
            logo = UiFactory.Rect("Title", column, new Vector2(900, 441), new Vector2(0, 450));
            var logoImage = logo.gameObject.AddComponent<UnityEngine.UI.RawImage>(); logoImage.texture = BrandArt.Texture("arrows_escape_logo"); logoImage.raycastTarget = false;
            if (logoImage.texture == null) { logoImage.color = new Color(1, 1, 1, 0); BrandArt.Text("TitleText", logo, "ARROWS ESCAPE", 72, new Vector2(900, 120), Vector2.zero, BrandArt.Cyan); }

            playGlow = BrandArt.Image("PlayGlow", column, "ui_button_primary", new Vector2(PlaySize.x + 60, PlaySize.y + 28), new Vector2(0, PlayY + 2), PrimaryBorder);
            playGlow.color = new Color(0.31f, 0.85f, 1f, 0.35f); playGlow.gameObject.SetActive(false);   // sticker buttons have no glow (Step 19)
            NeonKit.Isolate(playGlow.gameObject); NeonKit.Isolate(logo.gameObject);
            // Step 19 (user pick 1C): flat sticker buttons with thick ink outlines and a playful tilt, like the review board.
            PlayButton = GlassButton("Play", column, GlassKit.Kind.Tile, StickerPink, PlaySize, new Vector2(0, PlayY));
            BrandArt.Image("PlayIcon", PlayButton.transform, "icon_play", new Vector2(120, 120), new Vector2(-230, 12));
            Sticker(BrandArt.Text("Label", PlayButton.transform, "PLAY", 84, new Vector2(440, 100), new Vector2(40, 34), Color.white));
            PlayLevelText = Sticker(BrandArt.Text("LevelLabel", PlayButton.transform, "LEVEL 1", 32, new Vector2(440, 44), new Vector2(40, -30), Color.white));
            Tilt(PlayButton, -2f);

            DailyButton = GlassButton("Daily", column, GlassKit.Kind.Tile, StickerSky, new Vector2(430, 140), new Vector2(-222, 95)); Tilt(DailyButton, 1.5f);
            BrandArt.Image("Icon", DailyButton.transform, "Icons3D/i3_daily", new Vector2(96, 96), new Vector2(-150, 8));
            BrandArt.Text("Label", DailyButton.transform, "DAILY", 32, new Vector2(170, 44), new Vector2(-30, 22), Color.white);
            BrandArt.Text("Sub", DailyButton.transform, "PUZZLE", 20, new Vector2(170, 30), new Vector2(-30, -16), SubText);
            dailyFire = BrandArt.Image("Fire", DailyButton.transform, "Daily/icon_fire_dim", new Vector2(64, 64), new Vector2(110, 10));
            StreakText = BrandArt.Text("Streak", DailyButton.transform, "0", 30, new Vector2(80, 44), new Vector2(165, 6), Color.white);
            dailyCheck = BrandArt.Image("Solved", DailyButton.transform, "icon_check", new Vector2(56, 56), new Vector2(190, 48)); dailyCheck.gameObject.SetActive(false);
            RewardsButton = GlassButton("Rewards", column, GlassKit.Kind.Tile, StickerViolet, new Vector2(430, 140), new Vector2(222, 95)); Tilt(RewardsButton, -1.5f);
            BrandArt.Image("Icon", RewardsButton.transform, "Icons3D/i3_gift", new Vector2(96, 96), new Vector2(-150, 8));
            BrandArt.Text("Label", RewardsButton.transform, "DAILY", 32, new Vector2(200, 44), new Vector2(10, 22), Color.white);
            BrandArt.Text("Sub", RewardsButton.transform, "REWARDS", 20, new Vector2(200, 30), new Vector2(10, -16), SubText);
            RewardDot = BrandArt.Image("Dot", RewardsButton.transform, "ui_pill", new Vector2(40, 40), new Vector2(190, 48), PillBorder);
            RewardDot.color = new Color32(255, 70, 110, 255); RewardDot.gameObject.SetActive(false);
            // JOURNEY matches PLAY exactly in size (Step 14L).
            JourneyButton = GlassButton("Journey", column, GlassKit.Kind.Tile, StickerMint, PlaySize, new Vector2(0, JourneyY));
            BrandArt.Image("Icon", JourneyButton.transform, "icon_journey", new Vector2(116, 116), new Vector2(-235, 10));
            Sticker(BrandArt.Text("Label", JourneyButton.transform, "JOURNEY", 70, new Vector2(460, 90), new Vector2(30, 32), Color.white));
            Tilt(JourneyButton, 1f);
            BrandArt.Image("LivesIcon", JourneyButton.transform, "Daily/icon_heart", new Vector2(46, 46), new Vector2(-10, -28));
            JourneyLivesText = BrandArt.Text("Lives", JourneyButton.transform, "5", 30, new Vector2(240, 44), new Vector2(98, -28), Color.white);
            JourneyLivesText.alignment = TextAnchor.MiddleLeft;
            // Offline game: no world ranking, so three tiles share the row (Step 19).
            LevelsButton = Tile("Levels", "LEVELS", "icon_levels", column, -250, StickerViolet); Tilt(LevelsButton, -2f);
            ShopButton = Tile("Shop", "SHOP", "icon_shop", column, 0, StickerHoney); Tilt(ShopButton, 2f);
            SettingsButton = Tile("Settings", "SETTINGS", "icon_settings", column, 250, StickerOrange); Tilt(SettingsButton, -1f);

            CompletedText = UiFactory.Text("Completed", column, "", UiStyle.Caption, new Vector2(700, 64), new Vector2(0, -690)); CompletedText.gameObject.SetActive(false);
            ContinueText = UiFactory.Text("ContinueLevel", column, "", UiStyle.Caption, new Vector2(500, 48), Vector2.zero); ContinueText.gameObject.SetActive(false);
            QuitButton = UiFactory.MenuButton("Quit", column, -720); QuitButton.gameObject.SetActive(false);

            entranceItems = new[] { header, logo, (RectTransform)DailyButton.transform, (RectTransform)RewardsButton.transform, (RectTransform)PlayButton.transform, (RectTransform)JourneyButton.transform, (RectTransform)LevelsButton.transform, (RectTransform)ShopButton.transform, (RectTransform)SettingsButton.transform };
            entranceGroups = new CanvasGroup[entranceItems.Length]; entranceRest = new Vector2[entranceItems.Length];
            for (int i = 0; i < entranceItems.Length; i++) { entranceRest[i] = entranceItems[i].anchoredPosition; entranceGroups[i] = entranceItems[i].gameObject.AddComponent<CanvasGroup>(); }
            PlayEntrance();
        }

        private RectTransform BuildHeader(RectTransform safe)
        {
            var header = UiFactory.Rect("Header", safe, new Vector2(960, 150), Vector2.zero);
            header.anchorMin = header.anchorMax = header.pivot = new Vector2(0.5f, 1); header.anchoredPosition = new Vector2(0, -16);
            header.gameObject.AddComponent<MenuFit>().Configure(header, safe, new Vector2(1000, 170));

            StarsButton = GlassButton("Stars", header, GlassKit.Kind.Pill, GlassKit.Violet, new Vector2(330, 96), new Vector2(-315, -62));
            BrandArt.Image("StarIcon", StarsButton.transform, "Icons3D/i3_star", new Vector2(80, 80), new Vector2(-118, 2));
            StarsText = BrandArt.Text("TotalStars", StarsButton.transform, "0 / 0", 34, new Vector2(230, 60), new Vector2(35, 0), Color.white);

            var profileHit = UiFactory.Rect("Profile", header, new Vector2(140, 140), new Vector2(0, -62)).gameObject.AddComponent<UnityEngine.UI.Image>();
            profileHit.color = new Color(0, 0, 0, 0);
            ProfileButton = profileHit.gameObject.AddComponent<UnityEngine.UI.Button>(); ProfileButton.targetGraphic = profileHit;
            profileHit.gameObject.AddComponent<ButtonFeel>();
            Avatar = AvatarBadge.Create("AvatarBadge", ProfileButton.transform, 140, Vector2.zero);
            AvatarMotion = AvatarPulse.Attach(Avatar);
            PlayerNameText = BrandArt.NameText("PlayerName", header, 46, new Vector2(520, 64), new Vector2(0, -172));
            PlayerNameText.text = PlayerNameRules.DefaultName;

            CoinsButton = GlassButton("Coins", header, GlassKit.Kind.Pill, GlassKit.Gold, new Vector2(330, 96), new Vector2(315, -62));
            BrandArt.Image("CoinIcon", CoinsButton.transform, "Icons3D/i3_coin", new Vector2(78, 78), new Vector2(-118, 2));
            CoinsText = BrandArt.Text("CoinsText", CoinsButton.transform, "0", 36, new Vector2(170, 60), new Vector2(10, 0), Color.white);
            BrandArt.Image("PlusBadge", CoinsButton.transform, "Icons3D/i3_plus", new Vector2(58, 58), new Vector2(128, 2));
            coins = CoinsButton.gameObject.AddComponent<CoinCounter>(); coins.Bind(CoinsText);
            for (int i = 0; i < header.childCount; i++) { var child = (RectTransform)header.GetChild(i); child.anchorMin = child.anchorMax = new Vector2(0.5f, 1); }
            return header;
        }

        /// <summary>Sticker colours (review board option 1C).</summary>
        public static readonly Color StickerPink = new Color32(255, 79, 163, 255), StickerMint = new Color32(24, 195, 126, 255), StickerViolet = new Color32(108, 92, 231, 255),
            StickerHoney = new Color32(255, 184, 0, 255), StickerSky = new Color32(64, 180, 245, 255), StickerOrange = new Color32(255, 128, 50, 255);
        private static UnityEngine.UI.Text Sticker(UnityEngine.UI.Text text)
        {
            var outline = text.GetComponent<UnityEngine.UI.Outline>(); if (outline == null) outline = text.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = BrandArt.Ink; outline.effectDistance = new Vector2(4, -4);
            var shadow = text.gameObject.AddComponent<UnityEngine.UI.Shadow>(); shadow.effectColor = BrandArt.Ink; shadow.effectDistance = new Vector2(3, -6);
            return text;
        }
        private static void Tilt(UnityEngine.UI.Button button, float degrees) => button.transform.localEulerAngles = new Vector3(0, 0, degrees);

        private static UnityEngine.UI.Button NeonButton(string name, Transform parent, string art, Vector4 border, Vector2 size, Vector2 position)
        {
            var image = BrandArt.Image(name, parent, art, size, position, border);
            image.raycastTarget = true;
            if (image.sprite == null) { image.sprite = null; image.color = new Color(0.16f, 0.11f, 0.48f, 0.95f); }
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = Color.white; colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.85f, 0.95f); colors.disabledColor = new Color(0.5f, 0.5f, 0.6f, 0.7f);
            button.colors = colors;
            image.gameObject.AddComponent<ButtonFeel>();
            return button;
        }

        // Tinted 3D glass button with an untinted gloss layer (GlassKit).
        private static UnityEngine.UI.Button GlassButton(string name, Transform parent, GlassKit.Kind kind, Color tint, Vector2 size, Vector2 position)
        {
            var image = UiFactory.Rect(name, parent, size, position).gameObject.AddComponent<UnityEngine.UI.Image>();
            GlassKit.Apply(image, kind, tint); image.raycastTarget = true;
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.85f, 0.95f); colors.disabledColor = new Color(0.5f, 0.5f, 0.6f, 0.7f);
            button.colors = colors;
            image.gameObject.AddComponent<ButtonFeel>();
            return button;
        }

        private static UnityEngine.UI.Button Tile(string name, string label, string icon, Transform parent, float x, Color tint)
        {
            var button = GlassButton(name, parent, GlassKit.Kind.Tile, tint, new Vector2(TileSize, TileSize), new Vector2(x, TileY));
            // Centred on the tile's lit face so icon and label stay inside the frame (scaled from the 250 design).
            const float k = TileSize / 250f;
            BrandArt.Image("Icon", button.transform, icon, new Vector2(128, 128) * k, new Vector2(0, 32 * k));
            var text = Sticker(BrandArt.Text("Label", button.transform, label, 30, new Vector2(200, 46), new Vector2(0, -50 * k), Color.white));
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 18; text.resizeTextMaxSize = 30;
            return button;
        }

        /// <summary>Restarts the staggered fade/slide entrance (after the startup loader, or when returning).</summary>
        public void PlayEntrance()
        {
            elapsed = 0;
            if (entranceItems == null) return;
            for (int i = 0; i < entranceItems.Length; i++) { entranceGroups[i].alpha = 0; entranceItems[i].anchoredPosition = entranceRest[i] - Vector2.up * 12; }
        }

        /// <summary>Refreshes progress on entering, preserving ContinueIndex navigation.</summary>
        public void Refresh(bool hasProgress, int completed, int total, int continueIndex)
        {
            PlayButton.interactable = total > 0;
            PlayLevelText.text = total > 0 ? "LEVEL " + (continueIndex + 1) : "";
            ContinueText.text = hasProgress && total > 0 ? "Level " + (continueIndex + 1) : "";
            CompletedText.text = $"Completed {completed} / {total}";
            background.Restart(); PlayEntrance();
        }

        /// <summary>Shows the equipped avatar and frame on the profile button.</summary>
        public void SetAvatar(string avatarId, string frameId) { if (Avatar != null && (Avatar.AvatarId != avatarId || Avatar.FrameId != frameId)) Avatar.Set(avatarId, frameId); }

        /// <summary>Remembers the equipped theme; the home page keeps its neon look.</summary>
        public void SetTheme(string id) { themeId = string.IsNullOrEmpty(id) ? "paper" : id; }

        /// <summary>Updates the counters without restarting the entrance.</summary>
        public void SetEconomy(int balance, int totalStars, int maximumStars, bool animate = true)
        {
            if (coins.Value != balance || !animate) coins.SetValue(balance, animate);
            string text = totalStars + " / " + maximumStars;
            if (StarsText.text != text) StarsText.text = text;
        }

        /// <summary>Explicit animation driver for tests and profiling; allocation-free.</summary>
        public void Tick(float dt)
        {
            if (Root == null || !Root.gameObject.activeInHierarchy || !(dt > 0) || float.IsInfinity(dt)) return;
            elapsed += dt;
            background.Tick(dt);
            for (int i = 0; i < entranceItems.Length; i++)
            {
                float t = Mathf.Clamp01((elapsed - i * EntranceStagger) / EntranceTime), ease = 1 - Mathf.Pow(1 - t, 3);
                entranceGroups[i].alpha = ease; entranceItems[i].anchoredPosition = entranceRest[i] - Vector2.up * (12 * (1 - ease));
            }
            float breathe = 1f + 0.01f * (1f - Mathf.Cos(elapsed * Mathf.PI * 2f / 3f));
            logo.localScale = new Vector3(breathe, breathe, 1);
            Color glow = playGlow.color; glow.a = 0.22f + 0.2f * (0.5f + 0.5f * Mathf.Sin(elapsed * Mathf.PI)); playGlow.color = glow;
        }

        private void Update() { if (Application.isPlaying) Tick(Time.unscaledDeltaTime); }
    }
}
