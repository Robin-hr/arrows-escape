using ArrowEscape.Core;
using NUnit.Framework;
namespace ArrowEscape.Tests
{
    /// <summary>Step 23: the studio's own policy pages, and free Coin Store purchases during internal testing.</summary>
    public sealed class Step23Tests
    {
        [Test] public void PolicyLinksPointAtTheStudioWebsite()
        {
            Assert.That(AppInfo.PrivacyPolicyUrl, Is.EqualTo("https://sssss.co.in/arrows-escape/privacy.html"));
            Assert.That(AppInfo.TermsUrl, Is.EqualTo("https://sssss.co.in/arrows-escape/terms.html"));
        }

        [Test] public void InternalTestingPurchasesAreFree()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var store = scene.Flow.CoinStore; scene.Flow.OpenCoinStore();
                Assert.That(CoinStoreCatalog.FreeDuringTesting, Is.True, "turn off when Google Play Billing is connected");
                store.Buy("coins_32000");
                Assert.That(scene.Bootstrap.Inventory.State.Coins, Is.EqualTo(32000));
                Assert.That(store.LastNotice, Does.StartWith("FREE TEST PURCHASE"));
            }
        }
    }
}
