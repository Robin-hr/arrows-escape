using ArrowEscape.Core;

namespace ArrowEscape.UI
{
    /// <summary>
    /// When ads may appear (Step 19). Ads run only while the device is online:
    /// a top banner during levels, a full-screen ad between games (after every cleared level: one ad per game, user rule)
    /// and a bottom banner on the menus now and then (shown for 40 s, then resting for 80 s).
    /// Pure timing logic so it is unit tested without any ad network.
    /// </summary>
    public sealed class AdScheduler
    {
        /// <summary>Seconds on the menus before the first bottom banner.</summary>
        public const float MenuFirstDelay = 15f;
        /// <summary>Seconds a bottom banner stays up.</summary>
        public const float MenuShowSeconds = 40f;
        /// <summary>Seconds between bottom banners.</summary>
        public const float MenuRestSeconds = 80f;
        /// <summary>Cleared levels between full-screen ads.</summary>
        public const int ClearsPerInterstitial = 1;
        /// <summary>Minimum seconds between full-screen ads.</summary>
        public const float InterstitialCooldown = 0f;

        private float menuClock = -MenuFirstDelay;
        private float sinceInterstitial = InterstitialCooldown;
        private int clears;

        /// <summary>True when the top banner should show.</summary>
        public bool TopBanner { get; private set; }
        /// <summary>True when the bottom banner should show.</summary>
        public bool BottomBanner { get; private set; }

        /// <summary>Advances the clocks for the current screen.</summary>
        public void Tick(float dt, ScreenState state, bool online, bool blocked)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) dt = 0;
            sinceInterstitial += dt;
            bool level = state == ScreenState.Playing || state == ScreenState.Paused || state == ScreenState.LevelComplete;
            TopBanner = online && level && !blocked;
            if (online && !level && !blocked)
            {
                menuClock += dt;
                if (menuClock >= MenuShowSeconds + MenuRestSeconds) menuClock -= MenuShowSeconds + MenuRestSeconds;
                BottomBanner = menuClock >= 0 && menuClock < MenuShowSeconds;
            }
            else BottomBanner = false;
        }

        /// <summary>Counts a cleared level.</summary>
        public void LevelCleared() => clears++;

        /// <summary>True (and resets the counters) when a full-screen ad is due before the next game.</summary>
        public bool TakeInterstitial(bool online)
        {
            if (!online || clears < ClearsPerInterstitial || sinceInterstitial < InterstitialCooldown) return false;
            clears = 0; sinceInterstitial = 0; return true;
        }
    }
}
