using System.Windows;
using System.Windows.Media;

namespace PhasmaStrap.UI
{
    public static class ThemeTokens
    {
        public static readonly Color DefaultAccent = Color.FromRgb(0xDD, 0xE2, 0xE6);

        public static readonly Color DefaultLightAccent = Color.FromRgb(0x2E, 0x35, 0x3B);

        public static readonly string[] AccentPresets =
        {
            "#DDE2E6", "#D31E2C", "#8FC3DB", "#9DBB8A", "#D9B26A", "#B79AD6", "#38BDF8", "#7C8CFF"
        };

        public static readonly string[] PanelPresets =
        {
            "#000000", "#17191B", "#2F3338", "#1A1F2E", "#221A2B", "#16241F", "#2A1A1A"
        };

        public const double MinWindowTint = 0.4;

        public const double MinPanelOpacity = 0.3;

        public static Color? UserAccent => Opaque(App.Settings.Prop.ThemeAccent);

        public static Color? UserPanelColor => Opaque(App.Settings.Prop.ThemePanelColor);

        public static Color? SectionAccent { get; set; }

        public static Color? CustomAccent { get; set; }

        public static Color ResolveAccent() => CustomAccent ?? (App.Settings.Prop.ThemeSectionColors ? SectionAccent : null) ?? UserAccent ?? ThemeAccent;

        private static Color ThemeAccent => IsDark ? DefaultAccent : DefaultLightAccent;

        public static Color EffectiveAccent => LookupColor("SystemAccentColor", ResolveAccent());

        public static Color EffectivePanelColor => UserPanelColor ?? ThemeSurface(IsDark);

        private static bool IsDark => App.Settings.Prop.Theme.GetFinal() == PhasmaStrap.Enums.Theme.Dark;

        public static Color WindowTintColor
        {
            get
            {
                Color background = UserPanelColor is Color picked
                    ? Mix(picked, Colors.Black, 0.28)
                    : LookupColor("ApplicationBackgroundColor", IsDark ? Colors.Black : Color.FromRgb(0xE1, 0xE4, 0xE7));
                double opacity = Math.Clamp(App.Settings.Prop.ThemeWindowTintOpacity, MinWindowTint, 1.0);
                return Color.FromArgb((byte)Math.Round(opacity * 255), background.R, background.G, background.B);
            }
        }

        public static void Apply()
        {
            Application? app = Application.Current;

            if (app is null)
                return;

            if (!app.Dispatcher.CheckAccess())
            {
                app.Dispatcher.Invoke(Apply);
                return;
            }

            try
            {
                ApplyCore(app.Resources);
            }
            catch (Exception ex)
            {
                App.Logger?.WriteLine("ThemeTokens", $"Could not apply the theme tokens: {ex.Message}");
            }
        }

        private static void ApplyCore(ResourceDictionary res)
        {
            var settings = App.Settings.Prop;
            bool dark = IsDark;

            double panelOpacity = Math.Clamp(settings.ThemePanelOpacity, MinPanelOpacity, 1.0);
            int radius = Math.Clamp(settings.ThemeCornerRadius, 0, 24);

            Color ink = dark ? Color.FromRgb(0xF1, 0xF3, 0xF4) : Color.FromRgb(0x1C, 0x20, 0x24);
            Color? picked = UserPanelColor;
            Color surface = picked ?? ThemeSurface(dark);
            Color field = picked is Color own ? Mix(own, ink, 0.06) : LookupColor("SolidBackgroundFillColorSecondary", dark ? Color.FromRgb(0x0F, 0x0F, 0x0F) : Color.FromRgb(0xF6, 0xF7, 0xF8));
            Color raised = Mix(surface, ink, 0.09);
            Color selected = Mix(surface, ink, 0.17);

            Paint(res, "PhasmaPanelBrush", WithAlpha(surface, panelOpacity));
            Paint(res, "PhasmaPanelRaisedBrush", WithAlpha(raised, Math.Clamp(panelOpacity + 0.2, 0.35, 1.0)));
            Paint(res, "PhasmaPopupBrush", field);
            Paint(res, "PhasmaFieldBrush", field);
            Paint(res, "PhasmaS3Brush", raised);
            Paint(res, "PhasmaS4Brush", selected);
            Paint(res, "PhasmaChromeBrush", WindowTintColor);
            Paint(res, "PhasmaSubnavBrush", WindowTintColor);

            if (picked is not null)
            {
                Paint(res, "ControlFillColorDefaultBrush", field);
                Paint(res, "ControlFillColorSecondaryBrush", raised);
                Paint(res, "ControlFillColorTertiaryBrush", selected);
            }
            else
            {
                res.Remove("ControlFillColorDefaultBrush");
                res.Remove("ControlFillColorSecondaryBrush");
                res.Remove("ControlFillColorTertiaryBrush");
            }

            Color good = dark ? Color.FromRgb(0x9C, 0xCB, 0xA4) : Color.FromRgb(0x2F, 0x6B, 0x3D);
            Color warn = dark ? Color.FromRgb(0xE3, 0xBD, 0x78) : Color.FromRgb(0x80, 0x56, 0x0B);
            Color bad = dark ? Color.FromRgb(0xF0, 0x9A, 0x90) : Color.FromRgb(0xA8, 0x32, 0x2B);
            Paint(res, "PhasmaGoodBrush", good);
            Paint(res, "PhasmaWarnBrush", warn);
            Paint(res, "PhasmaBadBrush", bad);
            Paint(res, "PhasmaGoodSoftBrush", WithAlpha(good, 0.16));
            Paint(res, "PhasmaWarnSoftBrush", WithAlpha(warn, 0.16));
            Paint(res, "PhasmaBadSoftBrush", WithAlpha(bad, 0.16));
            Paint(res, "PhasmaInfoBrush", dark ? Color.FromRgb(0x8F, 0xC3, 0xDB) : Color.FromRgb(0x2B, 0x5F, 0x78));
            Paint(res, "PhasmaToggleOffBrush", WithAlpha(ink, 0.17));
            Paint(res, "PhasmaToggleOffHoverBrush", WithAlpha(ink, 0.24));
            Paint(res, "PhasmaStrokeBrush", WithAlpha(ink, 0.11));
            Paint(res, "PhasmaStrokeStrongBrush", WithAlpha(ink, 0.20));
            Paint(res, "PhasmaHoverBrush", WithAlpha(ink, 0.05));
            Paint(res, "PhasmaSelectedBrush", WithAlpha(ink, 0.17));
            Paint(res, "PhasmaScrimBrush", Color.FromArgb(0x99, 0x00, 0x00, 0x00));

            double large = Math.Round(radius * 0.7);
            double card = Math.Round(radius * 0.45);
            double control = Math.Round(radius * 0.35);
            Put(res, "PhasmaCornerRadius", new CornerRadius(card));
            Put(res, "PhasmaCornerRadiusSmall", new CornerRadius(control));
            Put(res, "PhasmaCornerRadiusLarge", new CornerRadius(large));
            Put(res, "PhasmaCornerRadiusTopLarge", new CornerRadius(large, large, 0, 0));

            Put(res, "ControlCornerRadius", new CornerRadius(control));
            Put(res, "OverlayCornerRadius", new CornerRadius(control));
            Put(res, "PopupCornerRadius", new CornerRadius(card));
            Put(res, "PhasmaCutSize", CutSize(radius));
            Put(res, "PhasmaCutSizeSmall", control);

            bool compact = settings.ThemeCompact;
            Put(res, "PhasmaRowHeight", compact ? 44.0 : 54.0);
            Put(res, "PhasmaRowPadding", compact ? new Thickness(10, 4, 10, 4) : new Thickness(10, 8, 10, 8));
            Put(res, "PhasmaOptionMargin", compact ? new Thickness(0, 4, 0, 0) : new Thickness(0, 8, 0, 0));
            Put(res, "PhasmaOptionPadding", compact ? new Thickness(10, 5, 10, 5) : new Thickness(10, 9, 10, 9));
            Put(res, "PhasmaPagePadding", compact ? new Thickness(24, 18, 12, 0) : new Thickness(32, 24, 16, 0));
            Put(res, "PhasmaGap", compact ? 10.0 : 16.0);

            Put(res, "PhasmaMistOpacity", settings.ThemeMistEnabled ? 1.0 : 0.0);

            Color accent = EffectiveAccent;
            Put(res, "PhasmaAccentColor", accent);
            Paint(res, "PhasmaAccentBrush", accent);
            Paint(res, "PhasmaAccentSoftBrush", WithAlpha(accent, dark ? 0.12 : 0.14));
            Paint(res, "PhasmaAccentStrokeBrush", WithAlpha(accent, 0.6));
            Color accentText = Luminance(accent) > 0.36 ? Color.FromRgb(0x17, 0x19, 0x1B) : Colors.White;
            Paint(res, "PhasmaRedTextBrush", accent);
            Color brand = CustomAccent ?? UserAccent ?? ThemeAccent;
            Paint(res, "PhasmaBrandBrush", brand);
            Put(res, "PhasmaBrandTextColor", Luminance(brand) > 0.36 ? Color.FromRgb(0x17, 0x19, 0x1B) : Colors.White);

            Paint(res, "PhasmaAccentTextBrush", accentText);
        }

        private static void Paint(ResourceDictionary res, string key, Color color)
        {
            if (res.Contains(key) && res[key] is SolidColorBrush current && current.Color == color)
                return;

            var brush = new SolidColorBrush(color);
            brush.Freeze();
            res[key] = brush;
        }

        private static void Put(ResourceDictionary res, string key, object value)
        {
            if (res.Contains(key) && Equals(res[key], value))
                return;

            res[key] = value;
        }

        private static Color ThemeSurface(bool dark) =>
            LookupColor("SolidBackgroundFillColorBase", dark ? Colors.Black : Color.FromRgb(0xEC, 0xEE, 0xF0));

        private static Color? Opaque(string? text)
        {
            if (string.IsNullOrWhiteSpace(text) || !PhasmaStrap.Utility.AppColorTheme.TryParseColor(text, out Color color))
                return null;

            return Color.FromRgb(color.R, color.G, color.B);
        }

        public static double CutSize(int radius) => Math.Round(Math.Clamp(radius, 0, 24) * 0.45);

        public static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

        private static Color LookupColor(string key, Color fallback)
        {
            try
            {
                object? value = Application.Current?.TryFindResource(key);
                if (value is Color color)
                    return color;
                if (value is SolidColorBrush brush)
                    return brush.Color;
            }
            catch (Exception)
            {
            }

            return fallback;
        }

        private static Color Mix(Color from, Color to, double amount) => Color.FromRgb(
            (byte)Math.Round(from.R + (to.R - from.R) * amount),
            (byte)Math.Round(from.G + (to.G - from.G) * amount),
            (byte)Math.Round(from.B + (to.B - from.B) * amount));

        private static Color WithAlpha(Color color, double alpha) =>
            Color.FromArgb((byte)Math.Round(Math.Clamp(alpha, 0.0, 1.0) * 255), color.R, color.G, color.B);

        private static double Luminance(Color c)
        {
            static double Channel(byte v)
            {
                double s = v / 255.0;
                return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }
    }
}
