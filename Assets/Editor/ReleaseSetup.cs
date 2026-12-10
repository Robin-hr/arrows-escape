using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ArrowEscape.EditorTools
{
    /// <summary>
    /// Applies the app identity once per editor session: name, IDs, portrait orientation, dark splash,
    /// app icons (including Android adaptive layers) and texture import settings for the neon brand art.
    /// Safe to run repeatedly; also available as Tools > Arrow Escape > Apply Release Setup.
    /// </summary>
    [InitializeOnLoad]
    public static class ReleaseSetup
    {
        private const string SessionKey = "ArrowEscape.ReleaseSetup.v2";
        private const string IconFolder = "Assets/Art/AppIcon/";
        private const string BrandFolder = "Assets/Resources/Brand";
        /// <summary>Store name shown under the icon.</summary>
        public const string ProductName = "Arrows Escape";   // Step 19 rename (package id unchanged)
        /// <summary>Publisher name.</summary>
        public const string CompanyName = "Sensetronix";
        /// <summary>Package / bundle identifier.</summary>
        public const string ApplicationId = "in.co.sssss.arrowsescape";   // Step 24: studio domain package (new Play app)

        static ReleaseSetup() { EditorApplication.delayCall += AutoApply; }

        private static void AutoApply()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);
            Apply();
        }

        /// <summary>Applies every setting now.</summary>
        [MenuItem("Tools/Arrow Escape/Apply Release Setup")]
        public static void Apply()
        {
            Step("identity", ApplyIdentity);
            Step("orientation", ApplyOrientation);
            Step("splash", ApplySplash);
            Step("brand textures", ApplyBrandImports);
            Step("icons", ApplyIcons);
            Step("platforms", ApplyPlatforms);
            Step("notifications", ApplyNotifications);
            Step("ads", ApplyAds);
            AssetDatabase.SaveAssets();
        }

        private static void Step(string name, Action action)
        {
            try { action(); }
            catch (Exception e) { Debug.LogWarning("Arrow Escape release setup (" + name + "): " + e.Message); }
        }

        private static void ApplyIdentity()
        {
            if (PlayerSettings.productName != ProductName) PlayerSettings.productName = ProductName;
            if (PlayerSettings.companyName != CompanyName) PlayerSettings.companyName = CompanyName;
            if (PlayerSettings.bundleVersion == "1.0" || string.IsNullOrEmpty(PlayerSettings.bundleVersion)) PlayerSettings.bundleVersion = "0.1.0";
            foreach (NamedBuildTarget target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone })
                if (PlayerSettings.GetApplicationIdentifier(target) != ApplicationId) PlayerSettings.SetApplicationIdentifier(target, ApplicationId);
        }

        private static void ApplyOrientation()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
        }

        /// <summary>Release version shown in stores and in the APK.</summary>
        public const string Version = "0.6.5";
        /// <summary>Android version code (increase for every upload).</summary>
        public const int AndroidVersionCode = 11;

        // Step 14N cross-platform settings: Android IL2CPP ARM64 with internet (ads, Step 19) and edge-to-edge drawing,
        // iOS full screen, desktop portrait windows that can be resized.
        private static void ApplyPlatforms()
        {
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
            PlayerSettings.iOS.buildNumber = AndroidVersionCode.ToString();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.startInFullscreen = true;
            if ((int)PlayerSettings.Android.minSdkVersion < 26) PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540; PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.runInBackground = false;
        }

        /// <summary>Google's public AdMob test app ID (Step 19). Swap for the real AdMob app ID before serving live ads.</summary>
        public const string AdMobAndroidAppId = "ca-app-pub-3940256099942544~3347511713";

        // The Google Mobile Ads settings class is internal, so it is set through reflection; the plugin writes the
        // app ID into the Android manifest at build time (a missing ID crashes the app on launch).
        private static void ApplyAds()
        {
            Type type = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            if (type == null) { Debug.LogWarning("Arrow Escape release setup: Google Mobile Ads plugin not found."); return; }
            var load = type.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            var settings = load?.Invoke(null, null) as ScriptableObject;
            // External Dependency Manager: resolve Android libraries automatically without the blocking "Run auto-resolution now?" prompt.
            EditorPrefs.SetBool("GooglePlayServices.PromptBeforeAutoResolution", false);
            EditorPrefs.SetBool("GooglePlayServices.AutoResolveOnBuild", true);
            if (settings == null) return;
            var appId = type.GetProperty("GoogleMobileAdsAndroidAppId");
            if (appId != null && (string)appId.GetValue(settings) != AdMobAndroidAppId) { appId.SetValue(settings, AdMobAndroidAppId); EditorUtility.SetDirty(settings); }
            var ios = type.GetProperty("GoogleMobileAdsIOSAppId");
            if (ios != null && string.IsNullOrEmpty((string)ios.GetValue(settings))) { ios.SetValue(settings, "ca-app-pub-3940256099942544~1458002511"); EditorUtility.SetDirty(settings); }
        }

        private static void ApplySplash()
        {
            // Step 23: a designed Arrows Escape splash (candy sky, logo, candy arrows) instead of a plain blue screen.
            // The same art is the Android static splash (shown while the engine loads) and the in-engine splash
            // background, so the phone goes splash -> candy loader -> home with no blank colour in between.
            PlayerSettings.SplashScreen.backgroundColor = new Color32(118, 194, 238, 255);   // top colour of the splash art
            var art = SplashArt();
            try { PlayerSettings.SplashScreen.showUnityLogo = false; } catch (Exception) { /* license may require the logo */ }
            PlayerSettings.SplashScreen.logos = new PlayerSettings.SplashScreenLogo[0];
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.blurBackgroundImage = false;
            PlayerSettings.SplashScreen.background = art; PlayerSettings.SplashScreen.backgroundPortrait = art;
            try { PlayerSettings.SplashScreen.show = art != null; } catch (Exception) { /* license may require the splash */ }
            PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFill;
            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            var image = settings.FindProperty("androidSplashScreen");
            if (image != null) { image.objectReferenceValue = art != null ? art.texture : null; settings.ApplyModifiedPropertiesWithoutUndo(); }
        }

        /// <summary>Step 23 splash art path (portrait, 1080x2340).</summary>
        public const string SplashArtPath = "Assets/Art/Splash/splash_portrait.png";

        /// <summary>Imports the splash art as a full-size, uncompressed sprite and returns it.</summary>
        public static Sprite SplashArt()
        {
            var importer = AssetImporter.GetAtPath(SplashArtPath) as TextureImporter;
            if (importer == null) return null;
            bool dirty = importer.textureType != TextureImporterType.Sprite || importer.maxTextureSize < 4096 || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled;
            if (dirty)
            {
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false; importer.alphaIsTransparency = false; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(SplashArtPath);
        }

        private static void ApplyBrandImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { BrandFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool changed = false;
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.CompressedHQ) { importer.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }
                if (importer.maxTextureSize < 2048) { importer.maxTextureSize = 2048; changed = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (changed) importer.SaveAndReimport();
            }
        }

        /// <summary>Step 17: notification icons and reboot-safe scheduling for Unity Mobile Notifications (via reflection, so the
        /// project still compiles if the package is missing). Exact-alarm scheduling stays off (no special Play permission).</summary>
        private static void ApplyNotifications()
        {
            Type settings = null, iconType = null;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                settings = settings ?? assembly.GetType("Unity.Notifications.NotificationSettings+AndroidSettings");
                iconType = iconType ?? assembly.GetType("Unity.Notifications.NotificationIconType");
            }
            if (settings == null || iconType == null) { Debug.LogWarning("Arrow Escape release setup: Mobile Notifications package not found"); return; }
            var reschedule = settings.GetProperty("RescheduleOnDeviceRestart");
            if (reschedule != null && !(bool)reschedule.GetValue(null)) reschedule.SetValue(null, true);
            Texture2D small = NotificationIcon("ak_small.png"), large = NotificationIcon("ak_large.png");
            if (small == null || large == null) return;
            settings.GetMethod("ClearDrawableResources")?.Invoke(null, null);
            var add = settings.GetMethod("AddDrawableResource");
            add.Invoke(null, new object[] { "ak_small", small, Enum.Parse(iconType, "Small") });
            add.Invoke(null, new object[] { "ak_large", large, Enum.Parse(iconType, "Large") });
        }

        private static Texture2D NotificationIcon(string file)
        {
            string path = "Assets/Art/Notifications/" + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            bool changed = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (!importer.isReadable) { importer.isReadable = true; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (changed) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D Icon(string file, bool transparent, int maxSize)
        {
            string path = IconFolder + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            bool changed = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (importer.alphaIsTransparency != transparent) { importer.alphaIsTransparency = transparent; changed = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; changed = true; }
            if (changed) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void ApplyIcons()
        {
            Texture2D main = Icon("icon_1024.png", false, 1024);
            Texture2D background = Icon("android_adaptive_background.png", false, 512);
            Texture2D foreground = Icon("android_adaptive_foreground.png", true, 512);
            if (main == null) { Debug.LogWarning("Arrow Escape release setup: icon_1024.png is missing."); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { main }, IconKind.Any);
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                bool adaptive = kind.ToString().IndexOf("Adaptive", StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (PlatformIcon icon in icons)
                {
                    if (adaptive && icon.maxLayerCount >= 2 && background != null && foreground != null) icon.SetTextures(background, foreground);
                    else icon.SetTexture(main);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                foreach (PlatformIcon icon in icons) icon.SetTexture(main);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, icons);
            }
        }
    }
}
