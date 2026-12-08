using ArrowEscape.Core;
using ArrowEscape.View;
using UnityEngine;

namespace ArrowEscape.UI
{
    /// <summary>Builds runtime uGUI and connects session events, buttons, and board pointer gating.</summary>
    public sealed class HudController : MonoBehaviour
    {
        private GameController game;
        private BoardView skinBoard;
        private GameBootstrap bootstrap;
        private PointerInputAdapter input;
        private Canvas canvas;
        private System.Func<Vector2, bool> blockHandler;
        private bool bound;
        private bool visible = true;
        /// <summary>Whether the HUD canvas is enabled by screen flow.</summary>
        public bool IsVisible => visible;
        /// <summary>Raised by the safe-area pause button.</summary>
        public event System.Action PauseRequested;
        /// <summary>Hides both HUD and completion; restoring pulls the latest logical state.</summary>
        public void SetVisible(bool value)
        {
            visible = value;
            if (canvas == null) return;
            canvas.gameObject.SetActive(value);
            if (game != null) OnPauseChanged(game.IsPaused);
            if (!value) CompletePanel.Hide();
            else { Refresh(); if (game != null && game.IsCleared) OnCleared(); else CompletePanel.Hide(); }
        }
        /// <summary>The current HUD display.</summary>
        public HudView Hud { get; private set; }
        /// <summary>The final completion overlay.</summary>
        public LevelCompletePanel CompletePanel { get; private set; }

        private void Start()
        {
            if (bound) return;
            var controller = Object.FindFirstObjectByType<GameController>();
            var levels = Object.FindFirstObjectByType<GameBootstrap>();
            if (controller == null || levels == null)
            {
                Debug.LogWarning("ArrowEscape UI: GameController and GameBootstrap are required.", this);
                enabled = false;
                return;
            }
            EventSystemEnsurer.Ensure();
            Bind(controller, levels);
        }

        /// <summary>Binds explicit controllers; tests can drive buttons without an EventSystem.</summary>
        public void Bind(GameController controller, GameBootstrap levels)
        {
            Unbind();
            Build();
            game = controller;
            bootstrap = levels;
            if (game == null) return;
            bound = true;
            skinBoard=game.GetComponent<BoardView>();if(skinBoard!=null)skinBoard.SkinChanged+=Refresh;
            canvas.gameObject.SetActive(visible);
            game.MoveCountChanged += Refresh;
            game.UndoStateChanged += Refresh;
            game.MistakeCountChanged += OnMistakes;
            game.TapCountChanged += OnMistakes;
            game.PauseChanged += OnPauseChanged;
            OnPauseChanged(game.IsPaused);
            game.LevelStarted += OnLevelStarted;
            game.BoardCleared += OnCleared;
            game.StuckChanged+=OnStuckChanged;
            if (bootstrap != null) bootstrap.LevelCompleted += OnLevelCompleted;
            input = game.GetComponent<PointerInputAdapter>();
            blockHandler = IsBlocked;
            if (input != null) input.IsScreenPointBlocked = blockHandler;
            Refresh();
            if (visible && game.IsCleared) OnCleared(); else CompletePanel.Hide();
        }

        /// <summary>Blocks whole modal interactions and the padded bottom button rectangles.</summary>
        public bool IsBlocked(Vector2 screenPosition)
        {
            if (CompletePanel == null) return false;
            if (CompletePanel.IsVisible || (Offer != null && Offer.IsOpen)) return true;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            // Step 17: an open tools tray is modal; a tap outside it closes the tray and never reaches the board.
            if (Hud.ToolsOpen) { if (!Contains(Hud.ToolsTray, screenPosition, camera) && !Contains(Hud.ToolsButton.transform as RectTransform, screenPosition, camera)) Hud.SetToolsOpen(false); return true; }
            // Step 18: the top and bottom cards themselves block taps too (a zoomed board can slide under them).
            if ((Hud.TopCard != null && RectTransformUtility.RectangleContainsScreenPoint(Hud.TopCard, screenPosition, camera)) ||
                (Hud.BottomCard != null && RectTransformUtility.RectangleContainsScreenPoint(Hud.BottomCard, screenPosition, camera))) return true;
            return Contains(Hud.PauseButton.transform as RectTransform, screenPosition, camera) || Contains(Hud.NightButton.transform as RectTransform, screenPosition, camera) ||
                Contains(Hud.UndoButton.transform as RectTransform, screenPosition, camera) ||
                Contains(Hud.HintButton.transform as RectTransform, screenPosition, camera) ||
                Contains(Hud.ToolsButton.transform as RectTransform, screenPosition, camera) ||
                (Hud.ZoomInButton.gameObject.activeInHierarchy && (Contains(Hud.ZoomInButton.transform as RectTransform, screenPosition, camera) || Contains(Hud.ZoomOutButton.transform as RectTransform, screenPosition, camera)));
        }

        private static bool Contains(RectTransform rect, Vector2 point, Camera camera)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(rect, point, camera)) return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, point, camera, out Vector2 local)) return false;
            Rect padded = rect.rect;
            padded.xMin -= ViewTheme.UiBlockPadding; padded.xMax += ViewTheme.UiBlockPadding;
            padded.yMin -= ViewTheme.UiBlockPadding; padded.yMax += ViewTheme.UiBlockPadding;
            return padded.Contains(local);
        }

        private void Build()
        {
            if (canvas != null) return;
            var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform safe = UiFactory.Rect("SafeArea", root.transform, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaPanel>().Apply();
            Hud = gameObject.AddComponent<HudView>();
            Hud.Build(safe);
            CompletePanel = gameObject.AddComponent<LevelCompletePanel>();
            CompletePanel.Build(root.GetComponent<RectTransform>(), safe);
            CompletePanel.StarPresented += OnStarPresented;
            CompletePanel.CoinPresented += OnCoinPresented;
            Hud.UndoButton.onClick.AddListener(Undo);
            Hud.RestartButton.onClick.AddListener(() => { Hud.SetToolsOpen(false); Restart(); });
            Hud.ToolsButton.onClick.AddListener(() => Hud.SetToolsOpen(!Hud.ToolsOpen));
            Hud.RevealButton.onClick.AddListener(() => { Hud.SetToolsOpen(false); Reveal(); });
            Hud.NightButton.onClick.AddListener(ToggleNight);
            Hud.HintButton.onClick.AddListener(Hint);
            Hud.PauseButton.onClick.AddListener(() => PauseRequested?.Invoke());
            Hud.ZoomInButton.onClick.AddListener(() => Zoom(0.8f));
            Hud.ZoomOutButton.onClick.AddListener(() => Zoom(1.25f));
            Offer = gameObject.AddComponent<BoostOfferView>(); Offer.Build(root.transform);
            CompletePanel.ReplayButton.onClick.AddListener(Replay);
            CompletePanel.NextButton.onClick.AddListener(Next);
        }

        /// <summary>"Out of hints/undos" offer.</summary>
        public BoostOfferView Offer { get; private set; }
        private ShopService Wallet => bootstrap != null && bootstrap.Inventory != null ? bootstrap.Inventory.Shop : null;
        // Undo and Hint use the limited helpers when an inventory is bound; with none left they open the offer.
        private void Undo()
        {
            if (game == null) return;
            var wallet = Wallet; if (wallet == null) { game.Undo(); return; }
            if (!game.CanUndo) return;
            if (wallet.BoostCount(BoostKind.Undo) <= 0) { OpenOffer(BoostKind.Undo); return; }
            int before = game.UndoCount; game.Undo();
            if (game.UndoCount != before) { wallet.TryUseBoost(BoostKind.Undo); bootstrap.Inventory.Save(); }
            RefreshBoosts();
        }
        // Journey restarts cost one of the five Journey lives (Step 14M), like Replay and Next.
        private void Restart() { if (BeforeNewAttempt != null && !BeforeNewAttempt()) return; game.RestartLevel(); }
        private void Hint()
        {
            if (game == null) return;
            var wallet = Wallet; if (wallet == null) { game.ShowHint(); return; }
            if (!game.CanHint) return;
            if (wallet.BoostCount(BoostKind.Hint) <= 0) { OpenOffer(BoostKind.Hint); return; }
            if (game.ShowHint()) { wallet.TryUseBoost(BoostKind.Hint); bootstrap.Inventory.Save(); }
            RefreshBoosts();
        }
        /// <summary>Step 17 TOOLS > FREE: marks every arrow that can leave now; costs one hint like a normal hint.</summary>
        public int Reveal()
        {
            if (game == null || !game.CanHint) return 0;
            var reveal = game.GetComponent<FreeArrowReveal>(); if (reveal == null) reveal = game.gameObject.AddComponent<FreeArrowReveal>();
            var wallet = Wallet;
            if (wallet != null && wallet.BoostCount(BoostKind.Hint) <= 0) { OpenOffer(BoostKind.Hint); return 0; }
            int marked = reveal.Reveal();
            if (marked > 0 && wallet != null) { wallet.TryUseBoost(BoostKind.Hint); bootstrap.Inventory.Save(); }
            Hud.ShowNote(marked == 1 ? "1 arrow can leave right now" : marked + " arrows can leave right now");
            RefreshBoosts(); return marked;
        }
        /// <summary>Step 17: moon/sun button. Light-board styles switch to their night board; glowing styles stay dark.</summary>
        public void ToggleNight()
        {
            if (skinBoard == null) return;
            if (!SkinBackdrop.NightChangesBoard(skinBoard.ArrowSkinId)) { Hud.ShowNote("Glowing arrows always shine on a dark board"); return; }
            bool night = !skinBoard.NightMode;
            if (bootstrap != null && bootstrap.Settings != null) bootstrap.Settings.SetNight(night);
            skinBoard.NightMode = night; Refresh();
        }
        /// <summary>Shows the offer for a helper that ran out.</summary>
        public void OpenOffer(BoostKind kind)
        {
            var wallet = Wallet; if (wallet == null || Offer == null) return;
            Offer.Show(kind, wallet.Inventory.Coins, () => WatchAdFor(kind), () => { if (wallet.TryBuyBoost(kind)) { game.RequestUiFeedback(UiFeedbackCue.Purchase); bootstrap.Inventory.Save(); RefreshBoosts(); } });
        }
        private void WatchAdFor(BoostKind kind)
        {
            void Grant(bool earned) { if (!earned || Wallet == null) return; Wallet.AddBoost(kind, 1); bootstrap.Inventory.Save(); RefreshBoosts(); }
            if (RewardedAds.Service == null) Grant(true); else RewardedAds.Service.Show(kind == BoostKind.Hint ? "hint" : "undo", Grant);
        }
        private void RefreshBoosts() { var wallet = Wallet; if (wallet != null && Hud != null) { Hud.SetBoosts(wallet.BoostCount(BoostKind.Hint), wallet.BoostCount(BoostKind.Undo)); Hud.SetCoins(wallet.Inventory.Coins); } }
        private void Zoom(float factor)
        {
            var zoom = game != null ? game.GetComponent<BoardZoom>() : null;
            if (zoom != null) zoom.ZoomAt(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), factor);
        }
        private void Replay()
        {
            if (game == null || !game.IsCleared || !CompletePanel.IsVisible) return;
            if (BeforeNewAttempt != null && !BeforeNewAttempt()) return;
            if (!ConsumeCompletion()) return;
            if (bootstrap != null) bootstrap.RestartLevel();
            else game.RestartLevel();
        }

        private void Next()
        {
            if (bootstrap == null || !bootstrap.CanGoNext) return;
            if (BeforeNewAttempt != null && !BeforeNewAttempt()) return;
            if (ConsumeCompletion()) bootstrap.NextLevel();
        }
        /// <summary>Asked before Next/Replay start a new attempt (Journey spends a life); false cancels.</summary>
        public System.Func<bool> BeforeNewAttempt { get; set; }

        private bool ConsumeCompletion()
        {
            if (game == null || !game.IsCleared || !CompletePanel.IsVisible) return false;
            // Consume this completion before loading: duplicate callbacks cannot skip a level.
            CompletePanel.Hide();
            return true;
        }
        private void OnMistakes(int count) => Refresh();
        private void OnStuckChanged(bool value){Hud.SetStuckVisible(value);Hud.SetHintState(game.CanHint);}
        private void OnLevelStarted()
        {
            CompletePanel.Hide(); Hud.SetToolsOpen(false); Refresh(); Hud.SetStarState(game.TapCount, game.Par, true);
            lockTipTime = 0; bool locks = false;
            if (game.Session != null) foreach (Arrow a in game.Session.Board.Arrows) if (a.LockedBy != 0) { locks = true; break; }
            Hud.SetLockTipVisible(locks && !LockTipDone); if (locks && !LockTipDone) lockTipTime = 9f;
        }
        private float lockTipTime;
        /// <summary>Step 15: true once the player has opened a padlock (the coach banner stops appearing).</summary>
        public static bool LockTipDone
        {
            get { if (lockTipOverride.HasValue) return lockTipOverride.Value; try { return PlayerPrefs.GetInt("ae_lock_tip_done", 0) == 1; } catch { return false; } }
            set { lockTipOverride = null; try { PlayerPrefs.SetInt("ae_lock_tip_done", value ? 1 : 0); PlayerPrefs.Save(); } catch { } }
        }
        private static bool? lockTipOverride;
        /// <summary>Tests pin the coach state without touching PlayerPrefs (null clears the pin).</summary>
        public static void OverrideLockTip(bool? done) => lockTipOverride = done;
        /// <summary>Step 15: difficulty label of the level being played.</summary>
        public LevelBadgeKind CurrentBadge()
        {
            if (bootstrap == null || bootstrap.IsDailyLevel || bootstrap.IsSandboxLevel || bootstrap.CurrentLevelIndex < 0) return LevelBadgeKind.Normal;
            return bootstrap.IsJourneyLevel ? LevelBadge.ForJourney(bootstrap.CurrentLevelIndex + 1) : LevelBadge.ForCatalog(bootstrap.CurrentLevelIndex + 1);
        }
        private void Update()
        {
            if (lockTipTime <= 0 || Hud == null) return;
            var badges = game != null ? game.GetComponent<LockBadges>() : null;
            if (badges != null && badges.UnlockCount > 0) { lockTipTime = 0; Hud.SetLockTipVisible(false); if (!lockTipOverride.HasValue) LockTipDone = true; return; }
            lockTipTime -= Time.unscaledDeltaTime; if (lockTipTime <= 0) Hud.SetLockTipVisible(false);
        }
        private void OnCoinPresented(){if(game!=null)game.RequestUiFeedback(UiFeedbackCue.Coin);}
        private void OnStarPresented(int index) { if (game != null) game.PresentStar(index); }
        private void OnPauseChanged(bool paused)
        { CompletePanel.IsPaused = paused; Hud.StarsPaused = paused || !visible; }
        private void OnCleared()
        {
            if (!visible) return;
            if (bootstrap != null && bootstrap.IsDailyLevel) { Refresh(); return; }
            Refresh();
            if (bootstrap != null && bootstrap.LastCompletion != null) OnLevelCompleted(bootstrap.LastCompletion);
            else
            {
                CompletePanel.Show(game.MistakeCount, game.UndoCount);
                var summary = new CompletionResult(false, false, game.MistakeCount, game.UndoCount, 0);
                CompletePanel.ShowRating(new CompletionResult(summary, StarRating.Stars(game.TapCount, game.Par), game.TapCount, game.Par, 0, false), false);
            }
        }
        private void OnLevelCompleted(CompletionResult result)
        {
            if (!visible || bootstrap.IsDailyLevel) return;
            if (CompletePanel.IsVisible && ReferenceEquals(CompletePanel.Rating, result)) return;
            CompletePanel.Show(game.MistakeCount, game.UndoCount, result, bootstrap.IsLastLevel,
                bootstrap.AllLevelsCompleted, bootstrap.CanGoNext);
            CompletePanel.ShowRating(result, bootstrap.IsSandboxLevel);
            CompletePanel.ShowRewards(bootstrap.LastCoinReward,bootstrap.LastTrophyReward,bootstrap.LastLeaguePromoted,TrophyRules.LeagueFor(bootstrap.Inventory.State.Trophies),bootstrap.IsSandboxLevel);
            if(bootstrap.IsSandboxLevel)CompletePanel.BestText.text="Sandbox — result not saved";
            CompletePanel.Celebrate();
        }
        private void Refresh()
        {
            // Step 17: the banners follow the board: pastel paper on light boards, dusk paper on dark boards.
            Hud.SetNight(skinBoard!=null&&!skinBoard.IsLightBoard);
            Hud.SetArrowsLeft(game.Session!=null?game.Session.Board.Arrows.Count:0);
            Hud.SetState(game.LevelName, game.TapCount, game.Par, game.MistakeCount, game.CanUndo);
            Hud.SetStarState(game.TapCount, game.Par);
            Hud.SetHintState(game.CanHint);
            Hud.SetStuckVisible(game.IsStuck);
            bool daily = bootstrap != null && bootstrap.IsDailyLevel;
            if (Hud.IsDaily != daily) Hud.SetDaily(daily);
            var zoom = game.GetComponent<BoardZoom>();
            Hud.SetZoomVisible(daily || (bootstrap != null && bootstrap.IsJourneyLevel) || (zoom != null && zoom.CanZoom));
            Hud.SetProgress(game.StartingArrowCount > 0 ? game.MoveCount / (float)game.StartingArrowCount : 0);
            Hud.SetDifficulty(CurrentBadge());
            if (daily) Hud.SetDailyInfo(DailyCalendar.Pretty(bootstrap.DailyKey), game.TapCount);
            else if (bootstrap != null) Hud.SetLevelPosition(bootstrap.IsSandboxLevel?-1:bootstrap.CurrentLevelIndex, bootstrap.IsSandboxLevel?0:bootstrap.ActiveLevelCount, bootstrap.IsJourneyLevel?"Journey":"Level");
            RefreshBoosts();
        }

        private void Unbind()
        {
            if(skinBoard!=null)skinBoard.SkinChanged-=Refresh;skinBoard=null;
            if (game != null)
            {
                game.MoveCountChanged -= Refresh;
                game.UndoStateChanged -= Refresh;
                game.MistakeCountChanged -= OnMistakes;
                game.TapCountChanged -= OnMistakes;
                game.PauseChanged -= OnPauseChanged;
                game.LevelStarted -= OnLevelStarted;
                game.BoardCleared -= OnCleared;
                game.StuckChanged-=OnStuckChanged;
            }
            if (input != null && input.IsScreenPointBlocked == blockHandler) input.IsScreenPointBlocked = null;
            if (bootstrap != null) bootstrap.LevelCompleted -= OnLevelCompleted;
            bound = false;
        }
        private void OnDestroy() => Unbind();
    }
}
