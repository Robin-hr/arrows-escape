using System;
using ArrowEscape.Core;
using ArrowEscape.View;
using UnityEngine;
namespace ArrowEscape.UI
{
    /// <summary>Candy white-sheet preference controls; changing a preference never plays sound or haptics.</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        private SettingsModel model;
        private RectTransform backdrop;
        private UnityEngine.UI.Image soundIcon;
        /// <summary>Screen root.</summary>
        public RectTransform Root { get; private set; }
        /// <summary>Sound preference toggle.</summary>
        public UnityEngine.UI.Button SoundButton { get; private set; }
        /// <summary>Haptics preference toggle.</summary>
        public UnityEngine.UI.Button HapticsButton { get; private set; }
        /// <summary>Confirmation request action.</summary>
        public UnityEngine.UI.Button ResetButton { get; private set; }
        /// <summary>Return action.</summary>
        public UnityEngine.UI.Button BackButton { get; private set; }
        /// <summary>Step 15: opens the privacy policy page.</summary>
        public UnityEngine.UI.Button PrivacyButton { get; private set; }
        /// <summary>Step 17: daily puzzle, streak and offer reminders toggle.</summary>
        public UnityEngine.UI.Button RemindersButton { get; private set; }
        /// <summary>Step 17: called with the wanted reminder state when the toggle is pressed.</summary>
        public Action<bool> RemindersChanged { get; set; }
        /// <summary>Step 17: reminders are on (enabled and answered).</summary>
        public bool RemindersOn => model != null && model.NotificationsEnabled && model.NotificationsAsked;
        /// <summary>Step 16: opens the terms and conditions page.</summary>
        public UnityEngine.UI.Button TermsButton { get; private set; }
        /// <summary>Step 15: the last URL the privacy button asked to open (tests read it instead of opening a browser).</summary>
        public string LastOpenedUrl { get; private set; }
        /// <summary>Whether the full neon backdrop is shown (hidden when opened over a paused board).</summary>
        public bool BackdropVisible => backdrop != null && backdrop.gameObject.activeSelf;
        private readonly System.Collections.Generic.Dictionary<UnityEngine.UI.Button, RectTransform> knobs = new System.Collections.Generic.Dictionary<UnityEngine.UI.Button, RectTransform>();
        private static readonly Color ToggleOn = new Color32(255, 79, 163, 255), ToggleOff = new Color32(217, 210, 255, 255);
        /// <summary>Creates the preference controls and wires stable callbacks (Step 19, user pick 4B: white sheet).</summary>
        public void Build(Transform parent, SettingsModel value, Action<bool> sound, Action<bool> haptics, Action reset, Action back)
        {
            Root = UiFactory.ScreenRoot("Settings", parent, ViewTheme.PanelDim, out var safe);
            NeonKit.Backdrop(Root, 0.35f); backdrop = (RectTransform)Root.Find("NeonBackdrop");
            var column = UiFactory.Column(safe, 860, 1300);
            BrandArt.Text("Title", column, "SETTINGS", 72, new Vector2(760, 100), new Vector2(0, 590), Color.white);
            var sheet = Card("Sheet", column, new Vector2(860, 560), new Vector2(0, 250));
            SoundButton = Row(sheet, "Sound: On", "icon_sound_on", new Color32(79, 195, 255, 255), 175, out soundIcon);
            HapticsButton = Row(sheet, "Haptics: On", "icon_haptics", new Color32(255, 184, 0, 255), 0, out _);
            RemindersButton = Row(sheet, "Reminders: Off", "Icons3D/i3_daily", new Color32(24, 195, 126, 255), -175, out _);
            Divider(sheet, 88); Divider(sheet, -88);
            RemindersButton.onClick.AddListener(() => RemindersChanged?.Invoke(!RemindersOn));
            var links = Card("Links", column, new Vector2(860, 250), new Vector2(0, -175));
            PrivacyButton = LinkRow(links, "Privacy Policy", 58); Divider(links, 0);
            PrivacyButton.onClick.AddListener(() => Open(AppInfo.PrivacyPolicyUrl));
            TermsButton = LinkRow(links, "Terms & Conditions", -58);
            TermsButton.onClick.AddListener(() => Open(AppInfo.TermsUrl));
            ResetButton = UiFactory.Button("Reset Progress", column, new Vector2(-205, -405), NeonButtonStyle.Danger);
            ((RectTransform)ResetButton.transform).sizeDelta = new Vector2(380, 120); NeonKit.WithIcon(ResetButton, "icon_reset", 60);
            BackButton = UiFactory.Button("Back", column, new Vector2(205, -405));
            ((RectTransform)BackButton.transform).sizeDelta = new Vector2(380, 120); NeonKit.WithIcon(BackButton, "icon_back", 56);
            var version = UiFactory.Text("Version", column, "Arrows Escape · Version " + AppInfo.Version, 28, new Vector2(760, 44), new Vector2(0, -520));
            version.color = BrandArt.Ink; version.font = BrandArt.Display;
            model = value; model.Changed += Refresh;
            SoundButton.onClick.AddListener(() => sound(!model.SoundEnabled));
            HapticsButton.onClick.AddListener(() => haptics(!model.HapticsEnabled));
            ResetButton.onClick.AddListener(() => reset()); BackButton.onClick.AddListener(() => back());
            Refresh();
        }

        private static RectTransform Card(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var image = UiFactory.Rect(name, parent, size, position).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = BrandArt.SpriteOf("candy_card_white", new Vector4(70, 70, 70, 70)); image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = image.sprite != null ? Color.white : new Color(1, 1, 1, 0.95f); image.raycastTarget = false;
            return image.rectTransform;
        }

        private static void Divider(Transform parent, float y)
        {
            var line = UiFactory.Rect("Divider", parent, new Vector2(740, 4), new Vector2(0, y)).gameObject.AddComponent<UnityEngine.UI.Image>();
            line.color = new Color32(240, 235, 255, 255); line.raycastTarget = false;
        }

        // A white-sheet row: coloured icon chip, dark label, pink toggle. The button keeps its (invisible) neon rim.
        private UnityEngine.UI.Button Row(Transform sheet, string label, string icon, Color chipColor, float y, out UnityEngine.UI.Image iconImage)
        {
            var button = Plain(UiFactory.Button(label, sheet, new Vector2(0, y)), new Vector2(780, 150));
            var text = button.GetComponentInChildren<UnityEngine.UI.Text>();
            var r = text.rectTransform; r.offsetMin = new Vector2(150, 10); r.offsetMax = new Vector2(-190, -10);
            text.alignment = TextAnchor.MiddleLeft;
            var chip = BrandArt.Image("Chip", button.transform, "candy_chip", new Vector2(100, 100), new Vector2(-320, 0)); chip.color = chipColor;
            iconImage = NeonKit.Icon("Icon", chip.transform, icon, 70, Vector2.zero);
            var track = BrandArt.Image("Toggle", button.transform, "candy_toggle_track", new Vector2(150, 82), new Vector2(295, 0));
            var knob = BrandArt.Image("Knob", track.transform, "candy_toggle_knob", new Vector2(82, 82), new Vector2(34, 0));
            knobs[button] = knob.rectTransform;
            return button;
        }

        private static UnityEngine.UI.Button LinkRow(Transform sheet, string label, float y)
        {
            var button = Plain(UiFactory.Button(label, sheet, new Vector2(0, y)), new Vector2(780, 110));
            var text = button.GetComponentInChildren<UnityEngine.UI.Text>();
            var r = text.rectTransform; r.offsetMin = new Vector2(30, 10); r.offsetMax = new Vector2(-90, -10); text.alignment = TextAnchor.MiddleLeft;
            text.color = new Color32(91, 79, 134, 255);
            var chevron = UiFactory.Text("Chevron", button.transform, "›", 64, new Vector2(80, 100), new Vector2(340, 4)); chevron.color = new Color32(91, 79, 134, 255); chevron.font = BrandArt.Display;
            return button;
        }

        // Turns a neon button into a flat transparent row with dark ink text (its rim child stays, fully clear).
        private static UnityEngine.UI.Button Plain(UnityEngine.UI.Button button, Vector2 size)
        {
            ((RectTransform)button.transform).sizeDelta = size;
            var image = (UnityEngine.UI.Image)button.targetGraphic; image.sprite = null; image.color = new Color(1, 1, 1, 0.004f);
            NeonKit.SetRim(button.transform, "neon_btn_rim", NeonKit.ButtonBorder, Color.clear);
            var text = button.GetComponentInChildren<UnityEngine.UI.Text>();
            text.color = BrandArt.Ink; text.resizeTextMaxSize = 42; text.fontSize = 42;
            var outline = text.GetComponent<UnityEngine.UI.Outline>(); if (outline != null) outline.enabled = false;
            var colors = button.colors; colors.pressedColor = new Color(0.9f, 0.88f, 1f, 1f); button.colors = colors;
            return button;
        }

        private void SetSwitch(UnityEngine.UI.Button button, bool on)
        {
            if (!knobs.TryGetValue(button, out var knob) || knob == null) return;
            knob.anchoredPosition = new Vector2(on ? 34 : -34, 0);
            var track = knob.parent.GetComponent<UnityEngine.UI.Image>(); if (track != null) track.color = on ? ToggleOn : ToggleOff;
        }
        private void Open(string url) { LastOpenedUrl = url; if (Application.isPlaying) Application.OpenURL(url); }
        /// <summary>Shows the neon page backdrop from the home page, or only a dim veil over a paused board.</summary>
        public void SetBackdrop(bool visible) { if (backdrop != null && backdrop.gameObject.activeSelf != visible) backdrop.gameObject.SetActive(visible); }
        /// <summary>Pulls current labels and toggle colors.</summary>
        public void Refresh()
        {
            UiFactory.SetToggle(SoundButton, model.SoundEnabled ? "Sound: On" : "Sound: Off", model.SoundEnabled);
            UiFactory.SetToggle(HapticsButton, model.HapticsEnabled ? "Haptics: On" : "Haptics: Off", model.HapticsEnabled);
            UiFactory.SetToggle(RemindersButton, RemindersOn ? "Reminders: On" : "Reminders: Off", RemindersOn);
            SetSwitch(SoundButton, model.SoundEnabled); SetSwitch(HapticsButton, model.HapticsEnabled); SetSwitch(RemindersButton, RemindersOn);
            if (soundIcon != null) soundIcon.sprite = BrandArt.SpriteOf(model.SoundEnabled ? "icon_sound_on" : "icon_sound_off");
        }
        private void OnDestroy() { if (model != null) model.Changed -= Refresh; }
    }
}
