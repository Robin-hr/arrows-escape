using System;
namespace ArrowEscape.UI
{
    /// <summary>Outcome of one store purchase request.</summary>
    public enum StorePurchaseResult { Success, Cancelled, Failed, Pending, Unavailable }

    /// <summary>
    /// Real-money purchases (Step 21). The Google Play Billing module implements this when payments are connected;
    /// until then <see cref="StorePurchases.Service"/> is null and the Coin Store explains that payments open soon.
    /// </summary>
    public interface IStorePurchases
    {
        /// <summary>True once the store is connected and products can be bought.</summary>
        bool IsAvailable { get; }
        /// <summary>The store's localized price for a product, or null to show the catalog price.</summary>
        string LocalizedPrice(string productId);
        /// <summary>Starts the store's purchase flow; <paramref name="done"/> runs on the main thread with the result.</summary>
        void Buy(string productId, Action<StorePurchaseResult> done);
        /// <summary>Asks the store for owned one-time products; <paramref name="restored"/> receives each owned id, then <paramref name="done"/> runs.</summary>
        void Restore(Action<string> restored, Action done);
    }

    /// <summary>The active purchase provider; null until payments are integrated.</summary>
    public static class StorePurchases
    {
        /// <summary>Current provider.</summary>
        public static IStorePurchases Service { get; set; }
    }
}
