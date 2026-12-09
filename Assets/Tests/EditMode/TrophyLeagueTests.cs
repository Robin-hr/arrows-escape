using System.Linq;
using ArrowEscape.Core;
using ArrowEscape.UI;
using NUnit.Framework;
namespace ArrowEscape.Tests
{
    /// <summary>Trophy rules stay in the save; Step 19 removed every ranking screen.</summary>
    public sealed class TrophyLeagueTests
    {
        [Test] public void TrophiesFollowTheStarRules()
        {
            for (int attempt = 1; attempt < 400; attempt++)
            {
                Assert.That(TrophyRules.Award(3, new SeededRandom(TrophyRules.Seed("level_010", attempt))), Is.EqualTo(30));
                Assert.That(TrophyRules.Award(2, new SeededRandom(TrophyRules.Seed("level_010", attempt))), Is.InRange(25, 30));
                Assert.That(TrophyRules.Award(1, new SeededRandom(TrophyRules.Seed("level_010", attempt))), Is.InRange(15, 25));
                Assert.That(TrophyRules.Award(0, new SeededRandom(TrophyRules.Seed("level_010", attempt))), Is.Zero);
            }
            var twoStar = Enumerable.Range(1, 400).Select(a => TrophyRules.Award(2, new SeededRandom(TrophyRules.Seed("x", a)))).Distinct().Count();
            Assert.That(twoStar, Is.GreaterThan(3), "two stars give a random amount");
            Assert.That(TrophyRules.Award(2, new SeededRandom(TrophyRules.Seed("x", 7))), Is.EqualTo(TrophyRules.Award(2, new SeededRandom(TrophyRules.Seed("x", 7)))));
        }

        [Test] public void LeaguesClimbFromBronzeToCrown()
        {
            Assert.That(System.Enum.GetNames(typeof(League)), Is.EqualTo(new[] { "Bronze", "Silver", "Gold", "Platinum", "Diamond", "Crown" }));
            League previous = League.Bronze;
            for (int t = 0; t <= 6000; t += 10) { var league = TrophyRules.LeagueFor(t); Assert.That(league, Is.GreaterThanOrEqualTo(previous)); previous = league; }
            Assert.That(TrophyRules.LeagueFor(0), Is.EqualTo(League.Bronze)); Assert.That(TrophyRules.LeagueFor(299), Is.EqualTo(League.Bronze));
            Assert.That(TrophyRules.LeagueFor(300), Is.EqualTo(League.Silver)); Assert.That(TrophyRules.LeagueFor(5000), Is.EqualTo(League.Crown));
            Assert.That(TrophyRules.NextThreshold(5000), Is.EqualTo(-1)); Assert.That(TrophyRules.Progress(150), Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test] public void RankingScoreSortsByTrophiesThenStars()
        {
            Assert.That(TrophyRules.RankingScore(101, 0), Is.GreaterThan(TrophyRules.RankingScore(100, 9999)));
            Assert.That(TrophyRules.RankingScore(100, 12), Is.GreaterThan(TrophyRules.RankingScore(100, 11)));
        }

        [Test] public void EachReceiptPaysTrophiesOnceAndReplaysPayAgain()
        {
            var shop = new ShopService(new Inventory());
            int attempt = shop.BeginAttempt();
            shop.AwardLevelClear("level_001", 3, attempt); Assert.That(shop.LastTrophyReward, Is.EqualTo(30));
            shop.AwardLevelClear("level_001", 3, attempt); Assert.That(shop.LastTrophyReward, Is.Zero, "duplicate receipt");
            shop.AwardLevelClear("level_001", 1, shop.BeginAttempt()); Assert.That(shop.LastTrophyReward, Is.InRange(15, 25), "every match awards trophies");
            Assert.That(shop.Inventory.Trophies, Is.InRange(45, 55));
            var broken = new Inventory { Trophies = -40 }; broken.Sanitize(); Assert.That(broken.Trophies, Is.Zero);
        }

        /// <summary>Step 19: the game is offline, so the world ranking, league card and trophy banner are gone.</summary>
        [Test] public void NoRankingAnywhere()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var flow = scene.Flow;
                Assert.That(typeof(AppFlowController).GetProperty("Ranking"), Is.Null);
                Assert.That(typeof(MainMenuView).GetProperty("RankingButton"), Is.Null);
                Assert.That(flow.MainMenu.Root.GetComponentsInChildren<UnityEngine.Transform>(true).Any(t => t.name == "Ranking"), Is.False);
                flow.MainMenu.ProfileButton.onClick.Invoke();
                Assert.That(flow.Profile.Root.GetComponentsInChildren<UnityEngine.Transform>(true).Any(t => t.name == "LeagueCard"), Is.False);
                flow.HandleBack();
                scene.Bootstrap.Inventory.State.Trophies = 290;
                scene.Bootstrap.ShowLevel(0); scene.Clear();
                var panel = scene.Hud.CompletePanel; panel.Tick(.8f); panel.Tick(.7f);
                Assert.That(panel.TrophiesText.gameObject.activeInHierarchy, Is.False);
                Assert.That(panel.PromotionText.gameObject.activeInHierarchy, Is.False);
                Assert.That(panel.CoinsText.gameObject.activeInHierarchy, Is.True);
            }
        }

        /// <summary>Step 19: the three remaining home tiles share the row evenly.</summary>
        [Test] public void HomeTilesAreEvenWithoutRanking()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var menu = scene.Flow.MainMenu;
                float a = ((UnityEngine.RectTransform)menu.LevelsButton.transform).anchoredPosition.x;
                float b = ((UnityEngine.RectTransform)menu.ShopButton.transform).anchoredPosition.x;
                float c = ((UnityEngine.RectTransform)menu.SettingsButton.transform).anchoredPosition.x;
                Assert.That(b, Is.EqualTo(0).Within(.01f)); Assert.That(a, Is.EqualTo(-c).Within(.01f));
            }
        }

        [Test] public void LeagueArtExists()
        {
            foreach (League league in System.Enum.GetValues(typeof(League))) Assert.That(BrandArt.Texture(LeagueArt.Emblem(league)), Is.Not.Null, league.ToString());
            Assert.That(BrandArt.Texture("icon_trophy"), Is.Not.Null); Assert.That(BrandArt.Texture("icon_ranking"), Is.Not.Null);
        }
    }
}
