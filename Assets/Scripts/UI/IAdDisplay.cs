using System;

namespace ArrowEscape.UI
{
    /// <summary>Banner and interstitial ads (Step 19). Implemented by the Google Mobile Ads module on device.</summary>
    public interface IAdDisplay
    {
        /// <summary>Shows or hides the banner at the top of the screen.</summary>
        void SetTopBanner(bool visible);
        /// <summary>Shows or hides the banner at the bottom of the screen.</summary>
        void SetBottomBanner(bool visible);
        /// <summary>Shows a full-screen ad if one is loaded; <paramref name="closed"/> runs when it closes. False when none is ready.</summary>
        bool TryShowInterstitial(Action closed);
    }

    /// <summary>The active banner/interstitial provider; null (no ads) in the editor tests and offline builds.</summary>
    public static class AdDisplay
    {
        /// <summary>Current provider.</summary>
        public static IAdDisplay Service { get; set; }
        /// <summary>True while a full-screen ad covers the game, so leaving the app for it does not pause the level.</summary>
        public static bool FullScreenOpen { get; set; }
    }
}
