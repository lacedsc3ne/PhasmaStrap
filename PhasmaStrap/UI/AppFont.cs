using FontFamily = System.Windows.Media.FontFamily;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using PhasmaStrap.UI.Elements.Base;

namespace PhasmaStrap.UI
{
    public static class AppFont
    {
        private static bool _registered;

        private static FontFamily? _current;

        private static readonly Dictionary<string, FontFamily> Bundled = new();

        public static bool HasCustomFont => _current != null;

        public static FontFamily CurrentFontFamily => _current ?? new FontFamily("Segoe UI");

        public static string CurrentFontName
        {
            get
            {
                try
                {
                    if (_current == null)
                        return "";

                    string text = string.Join(" ", _current.FamilyNames.Values);
                    return string.IsNullOrWhiteSpace(text) ? "" : text;
                }
                catch
                {
                    return "";
                }
            }
        }

        public static void Initialize()
        {
            Load();
            Register();
            ApplyToAllWindows();
        }

        public static void Register()
        {
            if (_registered)
                return;

            _registered = true;
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, (RoutedEventHandler)delegate (object sender, RoutedEventArgs _)
            {
                if (sender is Window window)
                    Apply(window);
            });

            EventManager.RegisterClassHandler(typeof(Page), FrameworkElement.LoadedEvent, (RoutedEventHandler)delegate (object sender, RoutedEventArgs _)
            {
                (sender as Page)?.SetResourceReference(Page.FontFamilyProperty, "PhasmaBody");
            });
        }

        private static void Load()
        {
            _current = null;
            try
            {
                string appFontPath = App.Settings.Prop.AppFontPath;
                if (!string.IsNullOrEmpty(appFontPath) && File.Exists(appFontPath))
                    _current = Fonts.GetFontFamilies(new Uri(appFontPath, UriKind.Absolute)).FirstOrDefault();
            }
            catch
            {
                _current = null;
            }
        }

        public static void Apply(Window window)
        {
            if (window == null || window is not WpfUiWindow)
                return;

            try
            {
                if (_current != null)
                    window.FontFamily = _current;
                else
                    window.SetResourceReference(Control.FontFamilyProperty, "PhasmaBody");
            }
            catch
            {
            }
        }

        public static void ApplyToAllWindows()
        {
            Application? current = Application.Current;
            if (current == null)
                return;

            foreach (string key in new[] { "PhasmaBody", "PhasmaDisplay", "PhasmaHeadingFont", "PhasmaLabelFont" })
            {
                if (!Bundled.ContainsKey(key) && current.TryFindResource(key) is FontFamily bundled)
                    Bundled[key] = bundled;

                if (_current is not null)
                    current.Resources[key] = _current;
                else if (Bundled.TryGetValue(key, out FontFamily? original))
                    current.Resources[key] = original;
            }

            foreach (Window window in current.Windows)
                Apply(window);
        }

        public static bool SetFromFile(string sourcePath)
        {
            App.Settings.Prop.AppFontPath = sourcePath;
            App.Settings.SaveFields(nameof(App.Settings.Prop.AppFontPath));
            Load();
            ApplyToAllWindows();
            return _current != null;
        }

        public static void Clear()
        {
            App.Settings.Prop.AppFontPath = "";
            App.Settings.SaveFields(nameof(App.Settings.Prop.AppFontPath));
            _current = null;
            ApplyToAllWindows();
        }
    }
}
