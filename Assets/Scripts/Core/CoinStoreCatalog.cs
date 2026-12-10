using System;
using System.Collections.Generic;
namespace ArrowEscape.Core
{
    /// <summary>One real-money product in the Coin Store (Step 21). Prices are display text until the store reports local prices.</summary>
    public sealed class CoinPack
    {
        /// <summary>Creates an immutable store product.</summary>
        public CoinPack(string id, string title, int coins, int bonusPercent, string price, string art, string badge = null,
            int hints = 0, int undos = 0, bool removesAds = false, bool oneTime = false, string wasPrice = null)
        {
            Id = id; Title = title; Coins = coins; BonusPercent = bonusPercent; Price = price; Art = art; Badge = badge;
            Hints = hints; Undos = undos; RemovesAds = removesAds; OneTime = oneTime; WasPrice = wasPrice;
        }
        /// <summary>Store product id (the same id is used in Google Play Console).</summary>
        public string Id { get; }
        /// <summary>Card title.</summary>
        public string Title { get; }
        /// <summary>Coins granted, bonus included.</summary>
        public int Coins { get; }
        /// <summary>Extra coins over the base rate, shown as "+N% MORE" (0 = none).</summary>
        public int BonusPercent { get; }
        /// <summary>Display price (INR) used until the store supplies a localized price.</summary>
        public string Price { get; }
        /// <summary>Strike-through price for offers (null = none).</summary>
        public string WasPrice { get; }
        /// <summary>Art name under Resources/Brand/Store.</summary>
        public string Art { get; }
        /// <summary>Corner ribbon text ("POPULAR", "BEST VALUE"), or null.</summary>
        public string Badge { get; }
        /// <summary>Hint boosts included.</summary>
        public int Hints { get; }
        /// <summary>Undo boosts included.</summary>
        public int Undos { get; }
        /// <summary>Turns off banner and full-screen ads for good.</summary>
        public bool RemovesAds { get; }
        /// <summary>Can be bought only once (non-consumable).</summary>
        public bool OneTime { get; }
    }

    /// <summary>The Coin Store's product list: a one-time starter pack, Remove Ads, and six coin packs.</summary>
    public static class CoinStoreCatalog
    {
        /// <summary>One-time starter bundle id.</summary>
        public const string StarterId = "starter_pack";
        /// <summary>Remove Ads id.</summary>
        public const string NoAdsId = "remove_ads";
        /// <summary>Coins for one rewarded video.</summary>
        public const int FreeVideoCoins = 50;
        /// <summary>
        /// Step 23: while the game is in Google Play internal testing (payments not connected yet), every Coin Store
        /// purchase is delivered free. Set to false when Google Play Billing is connected.
        /// </summary>
        public const bool FreeDuringTesting = true;
        /// <summary>Rewarded coin videos per day.</summary>
        public const int FreeVideosPerDay = 5;

        /// <summary>Starter pack: coins plus helpers at a launch price.</summary>
        public static readonly CoinPack Starter = new CoinPack(StarterId, "Starter Pack", 2000, 0, "₹149", "starter", "ONE-TIME OFFER", hints: 3, undos: 3, oneTime: true, wasPrice: "₹399");
        /// <summary>Remove Ads plus a coin thank-you.</summary>
        public static readonly CoinPack NoAds = new CoinPack(NoAdsId, "Remove Ads", 1000, 0, "₹249", "no_ads", removesAds: true, oneTime: true);
        /// <summary>Consumable coin packs, cheapest first.</summary>
        public static readonly IReadOnlyList<CoinPack> Packs = new[]
        {
            new CoinPack("coins_500", "Handful", 500, 0, "₹49", "coins_1"),
            new CoinPack("coins_1200", "Coin Stack", 1200, 20, "₹99", "coins_2"),
            new CoinPack("coins_2500", "Coin Tower", 2500, 25, "₹199", "coins_3", "POPULAR"),
            new CoinPack("coins_6500", "Coin Pouch", 6500, 30, "₹449", "coins_4"),
            new CoinPack("coins_14000", "Treasure Chest", 14000, 40, "₹899", "coins_5"),
            new CoinPack("coins_32000", "Royal Treasure", 32000, 60, "₹1,799", "coins_6", "BEST VALUE"),
        };

        /// <summary>Every product, offers first.</summary>
        public static IEnumerable<CoinPack> All { get { yield return Starter; yield return NoAds; foreach (var p in Packs) yield return p; } }

        /// <summary>Finds a product by id, or null.</summary>
        public static CoinPack Find(string id) { foreach (var p in All) if (p.Id == id) return p; return null; }
    }

    /// <summary>Grants for Coin Store purchases and the daily free coin videos.</summary>
    public static class CoinStoreRules
    {
        /// <summary>True when the one-time product was bought.</summary>
        public static bool Owns(Inventory inventory, string id) => inventory?.StorePurchaseIds != null && inventory.StorePurchaseIds.Contains(id);
        /// <summary>True after Remove Ads was bought.</summary>
        public static bool AdsRemoved(Inventory inventory) => Owns(inventory, CoinStoreCatalog.NoAdsId);
        /// <summary>One-time products can be bought once; coin packs always.</summary>
        public static bool CanBuy(Inventory inventory, CoinPack pack) => pack != null && inventory != null && (!pack.OneTime || !Owns(inventory, pack.Id));

        /// <summary>Delivers a paid product (coins, helpers, ad removal). False when it cannot be bought (already owned).</summary>
        public static bool Grant(ShopService shop, CoinPack pack)
        {
            if (shop == null || !CanBuy(shop.Inventory, pack)) return false;
            if (pack.Coins > 0) shop.AddCoins(pack.Coins);
            if (pack.Hints > 0) shop.AddBoost(BoostKind.Hint, pack.Hints);
            if (pack.Undos > 0) shop.AddBoost(BoostKind.Undo, pack.Undos);
            if (pack.OneTime)
            {
                shop.Inventory.StorePurchaseIds = shop.Inventory.StorePurchaseIds ?? new List<string>();
                shop.Inventory.StorePurchaseIds.Add(pack.Id);
            }
            return true;
        }

        /// <summary>Records a one-time product restored from the store without granting its coins again.</summary>
        public static bool Restore(Inventory inventory, string id)
        {
            var pack = CoinStoreCatalog.Find(id);
            if (inventory == null || pack == null || !pack.OneTime || Owns(inventory, id)) return false;
            inventory.StorePurchaseIds = inventory.StorePurchaseIds ?? new List<string>();
            inventory.StorePurchaseIds.Add(id); return true;
        }

        /// <summary>Free coin videos left today (dayKey = yyyymmdd).</summary>
        public static int FreeVideosLeft(Inventory inventory, int dayKey)
            => inventory == null ? 0 : inventory.FreeCoinVideoKey == dayKey ? Math.Max(0, CoinStoreCatalog.FreeVideosPerDay - inventory.FreeCoinVideosToday) : CoinStoreCatalog.FreeVideosPerDay;

        /// <summary>Pays one watched video; false when today's videos are used up.</summary>
        public static bool GrantFreeVideo(ShopService shop, int dayKey)
        {
            if (shop == null || FreeVideosLeft(shop.Inventory, dayKey) <= 0) return false;
            var inv = shop.Inventory;
            if (inv.FreeCoinVideoKey != dayKey) { inv.FreeCoinVideoKey = dayKey; inv.FreeCoinVideosToday = 0; }
            inv.FreeCoinVideosToday++; shop.AddCoins(CoinStoreCatalog.FreeVideoCoins); return true;
        }
    }
}
