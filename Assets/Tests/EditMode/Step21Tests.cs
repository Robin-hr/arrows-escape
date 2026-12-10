using System;
using System.Linq;
using ArrowEscape.Core;
using ArrowEscape.UI;
using NUnit.Framework;
using UnityEngine;
namespace ArrowEscape.Tests
{
    /// <summary>Step 21: Coin Store, Remove Ads, free coin videos, and the Journey gift box that hid behind its own backdrop.</summary>
    public sealed class Step21Tests
    {
        private sealed class FakeStore : IStorePurchases
        {
            public StorePurchaseResult Next = StorePurchaseResult.Success; public string LastId; public string[] Owned = new string[0];
            public bool IsAvailable => true;
            public string LocalizedPrice(string productId) => "$" + productId.Length;
            public void Buy(string productId, Action<StorePurchaseResult> done) { LastId = productId; done(Next); }
            public void Restore(Action<string> restored, Action done) { foreach (var id in Owned) restored(id); done(); }
        }
        private sealed class FakeAds : IAdDisplay
        {
            public bool Top, Bottom; public int Interstitials;
            public void SetTopBanner(bool visible) => Top = visible;
            public void SetBottomBanner(bool visible) => Bottom = visible;
            public bool TryShowInterstitial(Action closed) { Interstitials++; closed?.Invoke(); return true; }
        }

        [TearDown] public void Reset() { RewardedAds.Service = null; StorePurchases.Service = null; AdDisplay.Service = null; AdDisplay.FullScreenOpen = false; }

        [Test] public void CatalogIsOrderedAndUnique()
        {
            var packs = CoinStoreCatalog.Packs;
            Assert.That(packs.Count, Is.EqualTo(6));
            for (int i = 1; i < packs.Count; i++)
            {
                Assert.That(packs[i].Coins, Is.GreaterThan(packs[i - 1].Coins));
                Assert.That(packs[i].BonusPercent, Is.GreaterThanOrEqualTo(packs[i - 1].BonusPercent), "bigger packs never give a worse rate");
            }
            var ids = CoinStoreCatalog.All.Select(p => p.Id).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
            Assert.That(CoinStoreCatalog.All.All(p => p.Price.StartsWith("₹")), Is.True);
            Assert.That(CoinStoreCatalog.Starter.OneTime && CoinStoreCatalog.NoAds.OneTime && CoinStoreCatalog.NoAds.RemovesAds, Is.True);
            Assert.That(packs.Count(p => p.OneTime), Is.Zero, "coin packs can be bought again");
            foreach (var p in CoinStoreCatalog.All) Assert.That(Resources.Load<Texture2D>("Brand/Store/" + p.Art), Is.Not.Null, p.Art);
            Assert.That(Resources.Load<Texture2D>("Brand/Store/free_video"), Is.Not.Null);
        }

        [Test] public void GrantsCoinsHelpersAndOneTimeProducts()
        {
            var shop = new ShopService(new Inventory());
            int hints = shop.Inventory.Hints;
            Assert.That(CoinStoreRules.Grant(shop, CoinStoreCatalog.Packs[2]), Is.True); Assert.That(shop.Inventory.Coins, Is.EqualTo(2500));
            Assert.That(CoinStoreRules.Grant(shop, CoinStoreCatalog.Packs[2]), Is.True, "consumable"); Assert.That(shop.Inventory.Coins, Is.EqualTo(5000));
            Assert.That(CoinStoreRules.Grant(shop, CoinStoreCatalog.Starter), Is.True);
            Assert.That(shop.Inventory.Hints, Is.EqualTo(hints + 3)); Assert.That(shop.Inventory.Coins, Is.EqualTo(7000));
            Assert.That(CoinStoreRules.Grant(shop, CoinStoreCatalog.Starter), Is.False, "starter only once");
            Assert.That(CoinStoreRules.AdsRemoved(shop.Inventory), Is.False);
            Assert.That(CoinStoreRules.Grant(shop, CoinStoreCatalog.NoAds), Is.True); Assert.That(CoinStoreRules.AdsRemoved(shop.Inventory), Is.True);
            var restored = new Inventory();
            Assert.That(CoinStoreRules.Restore(restored, CoinStoreCatalog.NoAdsId), Is.True); Assert.That(restored.Coins, Is.Zero, "restore never pays coins twice");
            Assert.That(CoinStoreRules.Restore(restored, "coins_500"), Is.False, "consumables are not restored");
            var copy = JsonUtility.FromJson<Inventory>(JsonUtility.ToJson(shop.Inventory));
            Assert.That(CoinStoreRules.AdsRemoved(copy) && CoinStoreRules.Owns(copy, CoinStoreCatalog.StarterId), Is.True, "saved with the wallet");
        }

        [Test] public void FiveFreeVideosPerDay()
        {
            var shop = new ShopService(new Inventory());
            for (int i = 0; i < 5; i++) Assert.That(CoinStoreRules.GrantFreeVideo(shop, 20261210), Is.True);
            Assert.That(CoinStoreRules.GrantFreeVideo(shop, 20261210), Is.False);
            Assert.That(shop.Inventory.Coins, Is.EqualTo(5 * CoinStoreCatalog.FreeVideoCoins));
            Assert.That(CoinStoreRules.FreeVideosLeft(shop.Inventory, 20261211), Is.EqualTo(5), "a new day refills");
            Assert.That(CoinStoreRules.GrantFreeVideo(shop, 20261211), Is.True);
        }

        [Test] public void CoinPillOpensStoreAndEditorPurchaseDelivers()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var flow = scene.Flow; var store = flow.CoinStore;
                flow.MainMenu.CoinsButton.onClick.Invoke();
                Assert.That(store.IsVisible, Is.True); Assert.That(flow.MainMenu.Root.gameObject.activeSelf, Is.False);
                Assert.That(store.BuyButtons.Count, Is.EqualTo(8));
                Assert.That(store.StarterRow.gameObject.activeSelf, Is.True);
                int saves = scene.Inventory.Saves;
                store.BuyButtons["coins_2500"].onClick.Invoke();   // editor: simulated payment
                Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.EqualTo(2500));
                Assert.That(scene.Inventory.Saves, Is.GreaterThan(saves)); Assert.That(scene.Inventory.Saved.Coins, Is.EqualTo(2500));
                Assert.That(flow.Toast.IsVisible, Is.True); Assert.That(flow.Toast.Message.text, Does.Contain("2,500"));
                store.BuyButtons[CoinStoreCatalog.StarterId].onClick.Invoke();
                Assert.That(store.StarterRow.gameObject.activeSelf, Is.False, "the starter offer disappears once bought");
                store.BuyButtons[CoinStoreCatalog.NoAdsId].onClick.Invoke();
                Assert.That(store.BuyButtons[CoinStoreCatalog.NoAdsId].interactable, Is.False);
                Assert.That(store.BuyButtons[CoinStoreCatalog.NoAdsId].GetComponentInChildren<UnityEngine.UI.Text>().text, Is.EqualTo("OWNED"));
                flow.HandleBack(); Assert.That(store.IsVisible, Is.False); Assert.That(flow.MainMenu.Root.gameObject.activeSelf, Is.True);
            }
        }

        [Test] public void StoreServiceDrivesPricesAndResults()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var fake = new FakeStore(); StorePurchases.Service = fake;
                var store = scene.Flow.CoinStore; scene.Flow.OpenCoinStore();
                Assert.That(store.BuyButtons["coins_500"].GetComponentInChildren<UnityEngine.UI.Text>().text, Is.EqualTo("$9"), "store's local price");
                fake.Next = StorePurchaseResult.Cancelled; store.BuyButtons["coins_500"].onClick.Invoke();
                Assert.That(fake.LastId, Is.EqualTo("coins_500")); Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.Zero);
                fake.Next = StorePurchaseResult.Failed; store.Buy("coins_500");
                Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.Zero); Assert.That(store.LastNotice, Does.Contain("FAILED"));
                fake.Next = StorePurchaseResult.Success; store.Buy("coins_1200");
                Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.EqualTo(1200));
                fake.Owned = new[] { CoinStoreCatalog.NoAdsId }; store.RestoreButton.onClick.Invoke();
                Assert.That(CoinStoreRules.AdsRemoved(scene.Bootstrap.Inventory.State), Is.True); Assert.That(store.LastNotice, Does.Contain("RESTORED"));
                Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.EqualTo(1200));
            }
        }

        [Test] public void FreeVideoButtonPaysAndCounts()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                RewardedAds.Service = null;   // no ad network in tests: the video counts as watched
                var store = scene.Flow.CoinStore; store.DayKey = () => 20261210; scene.Flow.OpenCoinStore();
                for (int i = 0; i < 5; i++) store.FreeVideoButton.onClick.Invoke();
                Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.EqualTo(250));
                Assert.That(store.FreeVideoButton.interactable, Is.False);
                store.WatchFreeVideo(); Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.EqualTo(250));
            }
        }

        [Test] public void RemoveAdsStopsBannersAndBetweenGameAds()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var ads = new FakeAds(); AdDisplay.Service = ads; var flow = scene.Flow; flow.IsOnline = () => true;
                CoinStoreRules.Grant(scene.Bootstrap.Inventory.Shop, CoinStoreCatalog.NoAds);
                scene.Bootstrap.ShowLevel(0); flow.Loading.HideImmediate(); flow.TickAds(.1f);
                Assert.That(ads.Top, Is.False, "no banner after Remove Ads");
                scene.Clear(); scene.Bootstrap.ShowLevel(1); flow.Loading.HideImmediate();
                Assert.That(ads.Interstitials, Is.Zero, "no full-screen ad after Remove Ads");
            }
        }

        [Test] public void JourneyGiftShowsItsBoxAboveTheBackdrop()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var gift = scene.Flow.Gift; gift.Show(new DailyReward(DailyRewardKind.Coins, 100), null);
                var backdrop = gift.Root.Find("Backdrop").GetComponent<UnityEngine.UI.Image>();
                Assert.That(backdrop.transform.GetSiblingIndex(), Is.Zero, "the opaque cover sits behind the gift scene");
                Assert.That(backdrop.raycastTarget, Is.False, "and never swallows taps");
                gift.Open(); Assert.That(gift.CollectButton.gameObject.activeInHierarchy, Is.True);
                gift.CollectButton.onClick.Invoke(); Assert.That(gift.IsOpen, Is.False);
            }
        }
    }
}
