using System;
using System.Linq;
using ArrowEscape.Core;
using ArrowEscape.UI;
using ArrowEscape.View;
using NUnit.Framework;
using UnityEngine;
namespace ArrowEscape.Tests
{
    /// <summary>Step 19: Candy Pop theme, the candy puzzle loader, and online-only test ads.</summary>
    public sealed class Step19Tests
    {
        private sealed class FakeAds : IAdDisplay
        {
            public bool Top, Bottom; public int Interstitials;
            public void SetTopBanner(bool visible) => Top = visible;
            public void SetBottomBanner(bool visible) => Bottom = visible;
            public bool TryShowInterstitial(Action closed) { Interstitials++; closed?.Invoke(); return true; }
        }

        [TearDown] public void Reset() { AdDisplay.Service = null; AdDisplay.FullScreenOpen = false; ScreenInsets.Set(0, 0); }

        [Test] public void CandyPopKitIsApplied()
        {
            Assert.That(BrandArt.Display.name, Does.Contain("Baloo"));
            Assert.That(BrandArt.HudFont.name, Does.Contain("Baloo"));
            Assert.That(NeonKit.Cyan, Is.EqualTo(Color.white), "candy cards wear a white rim");
            Assert.That(NeonKit.CandyShade(.55f).a, Is.LessThan(.2f), "page veils stay light so the sky shows");
            Assert.That(ViewTheme.ArrowColor, Is.EqualTo(new Color(59f / 255, 42f / 255, 143f / 255)));
            foreach (Color c in SkinBackdrop.ClassicPaper.Select(x => (Color)x))
            { Assert.That(c.grayscale, Is.GreaterThan(.75f)); Assert.That(ArrowTint.Contrast(ViewTheme.ArrowColor, c), Is.GreaterThan(7.5f)); }
            foreach (string art in new[] { "home_base", "home_arrows", "loading_background", "arrows_escape_logo", "neon_panel_fill", "neon_btn_fill_cta", "ui_pill" })
                Assert.That(BrandArt.Texture(art), Is.Not.Null, art);
        }

        [Test] public void HomeSkyHasNoWarpAndLoaderIsACandyPuzzle()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var background = scene.Flow.MainMenu.Root.GetComponentInChildren<NeonMenuBackground>(true);
                Assert.That(background, Is.Not.Null); Assert.That(background.Warp, Is.Null);
                Assert.That(scene.Flow.MainMenu.Root.GetComponentsInChildren<WarpBackground>(true), Is.Empty);
                var loading = scene.Flow.Loading;
                loading.Show(LoadingKind.Startup);
                Assert.That(loading.Loader.DrawTile, Is.True, "arrows solve the puzzle on a white candy tile");
                Assert.That(loading.Caption.color, Is.EqualTo(Color.white));
                loading.HideImmediate();
            }
        }

        [Test] public void SchedulerShowsAdsOnlyOnlineAndAtTheRightTimes()
        {
            var s = new AdScheduler();
            s.Tick(1, ScreenState.Playing, false, false); Assert.That(s.TopBanner, Is.False, "offline: no banner");
            s.Tick(1, ScreenState.Playing, true, false); Assert.That(s.TopBanner, Is.True); Assert.That(s.BottomBanner, Is.False);
            s.Tick(1, ScreenState.Playing, true, true); Assert.That(s.TopBanner, Is.False, "never over a loading screen");
            s.Tick(1, ScreenState.MainMenu, true, false); Assert.That(s.TopBanner, Is.False); Assert.That(s.BottomBanner, Is.False, "menus wait before the first banner");
            s.Tick(AdScheduler.MenuFirstDelay, ScreenState.MainMenu, true, false); Assert.That(s.BottomBanner, Is.True, "bottom banner now and then");
            s.Tick(AdScheduler.MenuShowSeconds, ScreenState.MainMenu, true, false); Assert.That(s.BottomBanner, Is.False, "then it rests");
            s.Tick(AdScheduler.MenuRestSeconds, ScreenState.MainMenu, true, false); Assert.That(s.BottomBanner, Is.True, "and comes back");
            s.Tick(1, ScreenState.MainMenu, false, false); Assert.That(s.BottomBanner, Is.False, "offline hides it");

            var f = new AdScheduler();
            Assert.That(f.TakeInterstitial(true), Is.False, "no ad before the first game");
            f.LevelCleared(); Assert.That(f.TakeInterstitial(false), Is.False, "offline: none");
            Assert.That(f.TakeInterstitial(true), Is.True, "one ad after every game");
            Assert.That(f.TakeInterstitial(true), Is.False, "only one per game");
            f.LevelCleared(); Assert.That(f.TakeInterstitial(true), Is.True, "and again after the next game");
        }

        [Test] public void FlowDrivesBannersAndTheBetweenGamesAd()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var ads = new FakeAds(); AdDisplay.Service = ads; var flow = scene.Flow; flow.IsOnline = () => true;
                flow.TickAds(1); Assert.That(ads.Top, Is.False);
                scene.Bootstrap.ShowLevel(0); flow.Loading.HideImmediate(); flow.TickAds(.1f);
                Assert.That(ads.Top, Is.True, "top banner while playing");
                Assert.That(ads.Interstitials, Is.Zero, "no ad before the first game");
                scene.Clear(); scene.Bootstrap.ShowLevel(1); flow.Loading.HideImmediate();
                Assert.That(ads.Interstitials, Is.EqualTo(1), "one ad after every game");
                scene.Clear(); scene.Bootstrap.ShowLevel(2); flow.Loading.HideImmediate();
                Assert.That(ads.Interstitials, Is.EqualTo(2));
                flow.IsOnline = () => false; flow.TickAds(.1f); Assert.That(ads.Top, Is.False, "offline: banner goes away");
            }
        }

        [Test] public void BannerInsetsKeepUiAndBoardClear()
        {
            var safe = new Rect(0, 60, 1080, 2280);
            ScreenInsets.Set(150, 0);
            Rect r = SafeAreaPanel.Inset(safe, 2400);
            Assert.That(r.yMax, Is.EqualTo(safe.yMax - 150)); Assert.That(r.yMin, Is.EqualTo(safe.yMin));
            ScreenInsets.Set(0, 140);
            r = SafeAreaPanel.Inset(safe, 2400); Assert.That(r.yMin, Is.EqualTo(safe.yMin + 140)); Assert.That(r.yMax, Is.EqualTo(safe.yMax));
            int v = ScreenInsets.Version; ScreenInsets.Set(0, 140); Assert.That(ScreenInsets.Version, Is.EqualTo(v), "no change, no refit");
            ScreenInsets.Set(-5, float.NaN); Assert.That(ScreenInsets.TopPixels, Is.Zero); Assert.That(ScreenInsets.BottomPixels, Is.Zero);
        }
    }
}
