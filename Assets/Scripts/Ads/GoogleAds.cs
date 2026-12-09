using System;
using ArrowEscape.Core;
using ArrowEscape.UI;
using GoogleMobileAds.Api;
using UnityEngine;

namespace ArrowEscape.Ads
{
    /// <summary>
    /// Google Mobile Ads for Arrows Escape (Step 19): banners, a full-screen ad between games and rewarded videos.
    /// It only loads anything while the device is online and uses Google's public TEST ad units, so no real ads are
    /// served until the IDs below are swapped for the AdMob account's own units. Android device builds only.
    /// </summary>
    public sealed class GoogleAds : MonoBehaviour, IAdDisplay, IRewardedAds
    {
        // Google's documented test units (https://developers.google.com/admob/android/test-ads).
        public const string BannerUnit = "ca-app-pub-3940256099942544/6300978111";
        public const string InterstitialUnit = "ca-app-pub-3940256099942544/1033173712";
        public const string RewardedUnit = "ca-app-pub-3940256099942544/5224354917";
        private const float RetrySeconds = 30f;

        private BannerView top, bottom;
        private bool wantTop, wantBottom, topLoaded, bottomLoaded, ready;
        private InterstitialAd interstitial;
        private RewardedAd rewarded;
        private float retry;

        private static bool Online => Application.internetReachability != NetworkReachability.NotReachable;

#if UNITY_ANDROID && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("GoogleAds"); DontDestroyOnLoad(go);
            var ads = go.AddComponent<GoogleAds>();
            AdDisplay.Service = ads; RewardedAds.Service = ads;
        }
#endif

        private void Start()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ => { ready = true; LoadFullScreen(); ApplyBanners(); });
        }

        private void Update()
        {
            if (!ready) return;
            retry -= Time.unscaledDeltaTime;
            if (retry > 0) return;
            retry = RetrySeconds;
            LoadFullScreen(); ApplyBanners();
        }

        // ---- Banners ----
        public void SetTopBanner(bool visible) { wantTop = visible; ApplyBanners(); }
        public void SetBottomBanner(bool visible) { wantBottom = visible; ApplyBanners(); }

        private void ApplyBanners()
        {
            if (!ready) return;
            bool online = Online;
            Banner(ref top, ref topLoaded, wantTop && online, AdPosition.Top);
            Banner(ref bottom, ref bottomLoaded, wantBottom && online, AdPosition.Bottom);
            UpdateInsets();
        }

        private void Banner(ref BannerView view, ref bool loaded, bool show, AdPosition position)
        {
            if (!show) { if (view != null) view.Hide(); return; }
            if (view == null)
            {
                var size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
                var created = new BannerView(BannerUnit, size, position);
                bool isTop = position == AdPosition.Top;
                created.OnBannerAdLoaded += () => { if (isTop) topLoaded = true; else bottomLoaded = true; ApplyBanners(); };
                created.OnBannerAdLoadFailed += _ => { if (isTop) { topLoaded = false; top = null; } else { bottomLoaded = false; bottom = null; } created.Destroy(); UpdateInsets(); };
                view = created; loaded = false;
                view.LoadAd(new AdRequest());
                return;
            }
            view.Show();
        }

        private void UpdateInsets()
        {
            float t = wantTop && topLoaded && top != null && Online ? top.GetHeightInPixels() : 0;
            float b = wantBottom && bottomLoaded && bottom != null && Online ? bottom.GetHeightInPixels() : 0;
            ScreenInsets.Set(t, b);
        }

        // ---- Full-screen ads ----
        private void LoadFullScreen()
        {
            if (!Online) return;
            if (interstitial == null)
                InterstitialAd.Load(InterstitialUnit, new AdRequest(), (ad, error) => { if (error == null && ad != null) interstitial = ad; });
            if (rewarded == null)
                RewardedAd.Load(RewardedUnit, new AdRequest(), (ad, error) => { if (error == null && ad != null) rewarded = ad; });
        }

        public bool TryShowInterstitial(Action closed)
        {
            var ad = interstitial;
            if (ad == null || !ad.CanShowAd() || !Online) return false;
            interstitial = null;
            AdDisplay.FullScreenOpen = true;
            ad.OnAdFullScreenContentClosed += () => { AdDisplay.FullScreenOpen = false; ad.Destroy(); LoadFullScreen(); closed?.Invoke(); };
            ad.OnAdFullScreenContentFailed += _ => { AdDisplay.FullScreenOpen = false; ad.Destroy(); LoadFullScreen(); closed?.Invoke(); };
            ad.Show();
            return true;
        }

        // ---- Rewarded (hint, undo, daily continue, journey life) ----
        public bool IsReady => true;

        public void Show(string placement, Action<bool> completed)
        {
            var ad = rewarded;
            if (ad == null || !ad.CanShowAd() || !Online)
            {
                // No video yet (or offline): the in-game stand-in keeps every "watch an ad" button working.
                if (RewardedAds.Fallback != null) RewardedAds.Fallback.Show(placement, completed); else completed?.Invoke(true);
                return;
            }
            rewarded = null;
            bool earned = false, done = false;
            void Finish() { if (done) return; done = true; AdDisplay.FullScreenOpen = false; ad.Destroy(); LoadFullScreen(); completed?.Invoke(earned); }
            AdDisplay.FullScreenOpen = true;
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += _ => Finish();
            ad.Show(_ => earned = true);
        }

        private void OnDestroy()
        {
            top?.Destroy(); bottom?.Destroy(); interstitial?.Destroy(); rewarded?.Destroy();
            ScreenInsets.Set(0, 0);
            if (ReferenceEquals(AdDisplay.Service, this)) AdDisplay.Service = null;
            if (ReferenceEquals(RewardedAds.Service, this)) RewardedAds.Service = null;
        }
    }
}
