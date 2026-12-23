using PhasmaStrap.UI.Elements.Settings.Workspace;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;
using ICSharpCode.SharpZipLib.Zip;

using Microsoft.Win32;

using PhasmaStrap.UI.Elements.Settings;
using PhasmaStrap.UI.Elements.Editor;
using PhasmaStrap.UI.Elements.Dialogs;
using PhasmaStrap.UI.Elements.ContextMenu;
using PhasmaStrap.UI.Elements.Base;

namespace PhasmaStrap.UI.ViewModels.Settings
{
    public class AppearanceViewModel : NotifyPropertyChangedViewModel
    {
        public bool ShowLiveView
        {
            get => !WorkspaceState.Current.LiveViewHidden;
            set { WorkspaceState.Current.LiveViewHidden = !value; WorkspaceState.Save(); }
        }

        public bool PageListOnRight
        {
            get => WorkspaceState.Current.PageListOnRight;
            set { WorkspaceState.Current.PageListOnRight = value; WorkspaceState.Save(); }
        }

        public bool SaveAsIGo
        {
            get => WorkspaceState.Current.SaveAsIGo;
            set { WorkspaceState.Current.SaveAsIGo = value; WorkspaceState.Save(); }
        }

        private readonly Page _page;

        public ICommand PreviewBootstrapperCommand => new RelayCommand(PreviewBootstrapper);
        public ICommand BrowseCustomIconLocationCommand => new RelayCommand(BrowseCustomIconLocation);

        public ICommand AddCustomThemeCommand => new RelayCommand(AddCustomTheme);
        public ICommand DeleteCustomThemeCommand => new RelayCommand(DeleteCustomTheme);
        public ICommand RenameCustomThemeCommand => new RelayCommand(RenameCustomTheme);
        public ICommand EditCustomThemeCommand => new RelayCommand(EditCustomTheme);
        public ICommand ExportCustomThemeCommand => new RelayCommand(ExportCustomTheme);

        public ICommand EditColorThemeCommand => new RelayCommand(EditColorTheme);

        private void PreviewBootstrapper()
        {
            IBootstrapperDialog dialog = App.Settings.Prop.BootstrapperStyle.GetNew();

            if (App.Settings.Prop.BootstrapperStyle == BootstrapperStyle.ByfronDialog)
                dialog.Message = Strings.Bootstrapper_StylePreview_ImageCancel;
            else
                dialog.Message = Strings.Bootstrapper_StylePreview_TextCancel;

            dialog.CancelEnabled = true;
            dialog.ShowBootstrapper();
        }

        private void BrowseCustomIconLocation()
        {
            var dialog = new OpenFileDialog
            {
                Filter = $"{Strings.Menu_IconFiles}|*.ico"
            };

            if (dialog.ShowDialog() != true)
                return;

            CustomIconLocation = dialog.FileName;
            OnPropertyChanged(nameof(CustomIconLocation));
        }

        public AppearanceViewModel(Page page)
        {
            _page = page;

            foreach (var entry in BootstrapperIconEx.Selections)
                Icons.Add(new BootstrapperIconEntry { IconType = entry });

            PopulateCustomThemes();
            LoadBackgrounds();
        }

        public IEnumerable<Theme> Themes { get; } = Enum.GetValues(typeof(Theme)).Cast<Theme>();

        public Theme Theme
        {
            get => App.Settings.Prop.Theme;
            set
            {
                App.Settings.Prop.Theme = value;

                var window = (MainWindow)Window.GetWindow(_page)!;
                PhasmaStrap.UI.ThemeTransition.Animate(window, window.ApplyTheme);
            }
        }

        public bool ControllerNavigationEnabled
        {
            get => App.Settings.Prop.ControllerNavigationEnabled;
            set
            {
                App.Settings.Prop.ControllerNavigationEnabled = value;

                if (value)
                    ControllerService.Initialize();
                else
                    ControllerService.Shutdown();
            }
        }

        public static List<string> Languages => Locale.GetLanguages();

        public string SelectedLanguage
        {
            get => Locale.SupportedLocales[App.Settings.Prop.Locale];
            set
            {
                string identifier = Locale.GetIdentifierFromName(value);

                App.Settings.Prop.Locale = identifier;
                Locale.Set(identifier);

                LiveLanguageRefresher.RefreshAllOpenWindows();
            }
        }

        public IEnumerable<BootstrapperStyle> Dialogs { get; } = BootstrapperStyleEx.Selections;

        public BootstrapperStyle Dialog
        {
            get => App.Settings.Prop.BootstrapperStyle;
            set
            {
                App.Settings.Prop.BootstrapperStyle = value;
                OnPropertyChanged(nameof(CustomThemesExpanded));
            }
        }

        public bool CustomThemesExpanded => App.Settings.Prop.BootstrapperStyle == BootstrapperStyle.CustomDialog;

        public ObservableCollection<BootstrapperIconEntry> Icons { get; set; } = new();

        public BootstrapperIcon Icon
        {
            get => App.Settings.Prop.BootstrapperIcon;
            set => App.Settings.Prop.BootstrapperIcon = value;
        }

        public string Title
        {
            get => App.Settings.Prop.BootstrapperTitle;
            set
            {
                App.Settings.Prop.BootstrapperTitle = value;
                OnPropertyChanged(nameof(Title));
            }
        }

        public string CustomIconLocation
        {
            get => App.Settings.Prop.BootstrapperIconCustomLocation;
            set
            {
                if (String.IsNullOrEmpty(value))
                {
                    if (App.Settings.Prop.BootstrapperIcon == BootstrapperIcon.IconCustom)
                        App.Settings.Prop.BootstrapperIcon = BootstrapperIcon.IconPhasmaStrap;
                }
                else
                {
                    App.Settings.Prop.BootstrapperIcon = BootstrapperIcon.IconCustom;
                }

                App.Settings.Prop.BootstrapperIconCustomLocation = value;

                OnPropertyChanged(nameof(Icon));
                OnPropertyChanged(nameof(Icons));
            }
        }

        private void DeleteCustomThemeStructure(string name)
        {
            string dir = Path.Combine(Paths.CustomThemes, name);
            Directory.Delete(dir, true);
        }

        private void RenameCustomThemeStructure(string oldName, string newName)
        {
            string oldDir = Path.Combine(Paths.CustomThemes, oldName);
            string newDir = Path.Combine(Paths.CustomThemes, newName);
            Directory.Move(oldDir, newDir);
        }

        private void AddCustomTheme()
        {
            var dialog = new AddCustomThemeDialog
            {
                Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current.MainWindow
            };
            dialog.ShowDialog();

            if (dialog.Created)
            {
                CustomThemes.Add(dialog.ThemeName);
                SelectedCustomThemeIndex = CustomThemes.Count - 1;

                OnPropertyChanged(nameof(SelectedCustomThemeIndex));
                OnPropertyChanged(nameof(IsCustomThemeSelected));

                if (dialog.OpenEditor)
                    EditCustomTheme();
            }
        }

        private void DeleteCustomTheme()
        {
            if (SelectedCustomTheme is null)
                return;

            try
            {
                DeleteCustomThemeStructure(SelectedCustomTheme);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AppearanceViewModel::DeleteCustomTheme", ex);
                Frontend.ShowMessageBox(string.Format(Strings.Menu_Appearance_CustomThemes_DeleteFailed, SelectedCustomTheme, ex.Message), MessageBoxImage.Error);
                return;
            }

            CustomThemes.Remove(SelectedCustomTheme);

            if (CustomThemes.Any())
            {
                SelectedCustomThemeIndex = CustomThemes.Count - 1;
                OnPropertyChanged(nameof(SelectedCustomThemeIndex));
            }

            OnPropertyChanged(nameof(IsCustomThemeSelected));
        }

        private void RenameCustomTheme()
        {
            const string LOG_IDENT = "AppearanceViewModel::RenameCustomTheme";

            if (SelectedCustomTheme is null || SelectedCustomTheme == SelectedCustomThemeName)
                return;

            if (string.IsNullOrEmpty(SelectedCustomThemeName))
            {
                Frontend.ShowMessageBox(Strings.CustomTheme_Add_Errors_NameEmpty, MessageBoxImage.Error);
                return;
            }

            var validationResult = PathValidator.IsFileNameValid(SelectedCustomThemeName);

            if (validationResult != PathValidator.ValidationResult.Ok)
            {
                switch (validationResult)
                {
                    case PathValidator.ValidationResult.IllegalCharacter:
                        Frontend.ShowMessageBox(Strings.CustomTheme_Add_Errors_NameIllegalCharacters, MessageBoxImage.Error);
                        break;
                    case PathValidator.ValidationResult.ReservedFileName:
                        Frontend.ShowMessageBox(Strings.CustomTheme_Add_Errors_NameReserved, MessageBoxImage.Error);
                        break;
                    default:
                        App.Logger.WriteLine(LOG_IDENT, $"Got unhandled PathValidator::ValidationResult {validationResult}");
                        Debug.Assert(false);

                        Frontend.ShowMessageBox(Strings.CustomTheme_Add_Errors_Unknown, MessageBoxImage.Error);
                        break;
                }

                return;
            }

            string path = Path.Combine(Paths.CustomThemes, SelectedCustomThemeName, "Theme.xml");
            if (File.Exists(path))
            {
                Frontend.ShowMessageBox(Strings.CustomTheme_Add_Errors_NameTaken, MessageBoxImage.Error);
                return;
            }

            try
            {
                RenameCustomThemeStructure(SelectedCustomTheme, SelectedCustomThemeName);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
                Frontend.ShowMessageBox(string.Format(Strings.Menu_Appearance_CustomThemes_RenameFailed, SelectedCustomTheme, ex.Message), MessageBoxImage.Error);
                return;
            }

            int idx = CustomThemes.IndexOf(SelectedCustomTheme);
            CustomThemes[idx] = SelectedCustomThemeName;

            SelectedCustomThemeIndex = idx;
            OnPropertyChanged(nameof(SelectedCustomThemeIndex));
        }

        private void EditCustomTheme()
        {
            if (SelectedCustomTheme is null)
                return;

            new BootstrapperEditorWindow(SelectedCustomTheme).ShowDialog();
        }

        private void ExportCustomTheme()
        {
            if (SelectedCustomTheme is null)
                return;

            var dialog = new SaveFileDialog
            {
                FileName = $"{SelectedCustomTheme}.zip",
                Filter = $"{Strings.FileTypes_ZipArchive}|*.zip"
            };

            if (dialog.ShowDialog() != true)
                return;

            const string LOG_IDENT = "AppearanceViewModel::ExportCustomTheme";

            string themeDir = Path.Combine(Paths.CustomThemes, SelectedCustomTheme);

            try
            {
                using var memStream = new MemoryStream();
                using var zipStream = new ZipOutputStream(memStream);

                foreach (var filePath in Directory.EnumerateFiles(themeDir, "*.*", SearchOption.AllDirectories))
                {
                    string relativePath = filePath[(themeDir.Length + 1)..];

                    var entry = new ZipEntry(relativePath);
                    entry.DateTime = DateTime.Now;

                    zipStream.PutNextEntry(entry);

                    using var fileStream = File.OpenRead(filePath);
                    fileStream.CopyTo(zipStream);
                }

                zipStream.CloseEntry();
                zipStream.Finish();
                memStream.Position = 0;

                using (var outputStream = File.Create(dialog.FileName))
                    memStream.CopyTo(outputStream);

                App.Logger.WriteLine(LOG_IDENT, $"Exported {SelectedCustomTheme} to {dialog.FileName}");
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
                Frontend.ShowMessageBox($"Could not export the theme: {ex.Message}", MessageBoxImage.Error);
                return;
            }

            try
            {
                Process.Start("explorer.exe", $"/select,\"{dialog.FileName}\"");
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not show {dialog.FileName} in Explorer: {ex.Message}");
            }
        }

        private void PopulateCustomThemes()
        {
            string? selected = App.Settings.Prop.SelectedCustomTheme;

            Directory.CreateDirectory(Paths.CustomThemes);

            foreach (string directory in Directory.GetDirectories(Paths.CustomThemes))
            {
                if (!File.Exists(Path.Combine(directory, "Theme.xml")))
                    continue;

                string name = Path.GetFileName(directory);
                CustomThemes.Add(name);
            }

            if (selected != null)
            {
                int idx = CustomThemes.IndexOf(selected);

                if (idx != -1)
                {
                    SelectedCustomThemeIndex = idx;
                    OnPropertyChanged(nameof(SelectedCustomThemeIndex));
                }
                else
                {
                    SelectedCustomTheme = null;
                }
            }
        }

        public string? SelectedCustomTheme
        {
            get => App.Settings.Prop.SelectedCustomTheme;
            set
            {
                App.Settings.Prop.SelectedCustomTheme = value;
                OnPropertyChanged(nameof(IsCustomThemeSelected));
            }
        }

        public string SelectedCustomThemeName { get; set; } = "";

        public int SelectedCustomThemeIndex { get; set; }

        public ObservableCollection<string> CustomThemes { get; set; } = new();
        public bool IsCustomThemeSelected => SelectedCustomTheme is not null;

        #region UI polish (ported from Voidstrap)

        public IEnumerable<BackdropStyle> BackdropStyles { get; } = Enum.GetValues(typeof(BackdropStyle)).Cast<BackdropStyle>();

        public BackdropStyle WindowBackdropStyle
        {
            get => App.Settings.Prop.WindowBackdropStyle;
            set => App.Settings.Prop.WindowBackdropStyle = value;
        }

        public bool ThemeTransitionEnabled
        {
            get => App.Settings.Prop.ThemeTransitionEnabled;
            set => App.Settings.Prop.ThemeTransitionEnabled = value;
        }

        public bool SmoothProgressBarsEnabled
        {
            get => App.Settings.Prop.SmoothProgressBarsEnabled;
            set => App.Settings.Prop.SmoothProgressBarsEnabled = value;
        }

        public bool GlobalBackgroundEnabled
        {
            get => App.Settings.Prop.GlobalBackgroundEnabled;
            set
            {
                App.Settings.Prop.GlobalBackgroundEnabled = value;
                App.Settings.SaveFieldsDeferred(nameof(App.Settings.Prop.GlobalBackgroundEnabled));
                OnPropertyChanged(nameof(GlobalBackgroundEnabled));
                Elements.Base.WpfUiWindow.RefreshGlobalBackgroundOnAllWindows();
            }
        }

        public string GlobalBackgroundFilePath
        {
            get => App.Settings.Prop.GlobalBackgroundFilePath;
            set
            {
                App.Settings.Prop.GlobalBackgroundFilePath = value ?? "";
                App.Settings.SaveFieldsDeferred(nameof(App.Settings.Prop.GlobalBackgroundFilePath));
                OnPropertyChanged(nameof(GlobalBackgroundFilePath));

                foreach (BackgroundItem item in Backgrounds)
                    item.IsSelected = string.Equals(item.Path, App.Settings.Prop.GlobalBackgroundFilePath, StringComparison.OrdinalIgnoreCase);

                Elements.Base.WpfUiWindow.RefreshGlobalBackgroundOnAllWindows();
            }
        }

        public double GlobalBackgroundOverlayOpacity
        {
            get => App.Settings.Prop.GlobalBackgroundOverlayOpacity;
            set
            {
                App.Settings.Prop.GlobalBackgroundOverlayOpacity = value;
                App.Settings.SaveFieldsDeferred(nameof(App.Settings.Prop.GlobalBackgroundOverlayOpacity));
                OnPropertyChanged(nameof(GlobalBackgroundOverlayOpacity));

                Elements.Base.WpfUiWindow.RefreshGlobalBackgroundOnAllWindows();
            }
        }

        public sealed class BackgroundItem : NotifyPropertyChangedViewModel
        {
            private bool _isSelected;
            private System.Windows.Media.ImageSource? _thumbnail;

            public string Path { get; init; } = "";
            public string Name { get; init; } = "";
            public bool IsAnimated { get; init; }
            public bool IsVideo { get; init; }

            public bool IsLinked { get; init; }

            public bool IsSelected
            {
                get => _isSelected;
                set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
            }

            public System.Windows.Media.ImageSource? Thumbnail
            {
                get => _thumbnail;
                set { _thumbnail = value; OnPropertyChanged(nameof(Thumbnail)); }
            }
        }

        public ObservableCollection<BackgroundItem> Backgrounds { get; } = new();

        public bool HasBackgrounds => Backgrounds.Count > 0;

        public ICommand AddBackgroundCommand => new RelayCommand(AddBackground);

        public ICommand SelectBackgroundCommand => new RelayCommand<BackgroundItem>(item =>
        {
            if (item is not null)
                GlobalBackgroundFilePath = item.Path;
        });

        public ICommand RemoveBackgroundCommand => new RelayCommand<BackgroundItem>(item =>
        {
            if (item is null)
                return;

            bool wasSelected = item.IsSelected;
            Backgrounds.Remove(item);
            OnPropertyChanged(nameof(HasBackgrounds));

            if (wasSelected)
                GlobalBackgroundFilePath = "";

            if (!item.IsLinked)
                BackgroundLibrary.Remove(item.Path);
        });

        private void LoadBackgrounds()
        {
            Backgrounds.Clear();

            string current = App.Settings.Prop.GlobalBackgroundFilePath ?? "";
            var paths = BackgroundLibrary.List();

            if (current.Length > 0 && File.Exists(current) && !BackgroundLibrary.Contains(current))
                paths.Insert(0, current);

            foreach (string path in paths)
                Backgrounds.Add(CreateBackgroundItem(path, string.Equals(path, current, StringComparison.OrdinalIgnoreCase)));

            OnPropertyChanged(nameof(HasBackgrounds));
        }

        private static BackgroundItem CreateBackgroundItem(string path, bool selected)
        {
            var item = new BackgroundItem
            {
                Path = path,
                Name = BackgroundLibrary.DisplayName(path),
                IsAnimated = string.Equals(System.IO.Path.GetExtension(path), ".gif", StringComparison.OrdinalIgnoreCase),
                IsVideo = BackgroundLibrary.IsVideo(path),
                IsLinked = !BackgroundLibrary.Contains(path),
                IsSelected = selected,
            };

            Task.Run(() => BackgroundLibrary.LoadThumbnail(path, 320)).ContinueWith(task =>
            {
                if (task.Status == TaskStatus.RanToCompletion && task.Result is not null)
                    System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() => item.Thumbnail = task.Result));
            });

            return item;
        }

        public bool VideoPauseInactive
        {
            get => App.Settings.Prop.GlobalBackgroundVideoPauseInactive;
            set { App.Settings.Prop.GlobalBackgroundVideoPauseInactive = value; App.Settings.SaveFieldsDeferred(nameof(App.Settings.Prop.GlobalBackgroundVideoPauseInactive)); OnPropertyChanged(nameof(VideoPauseInactive)); }
        }

        private bool _importing;
        public bool NotImporting => !_importing;

        private string _backgroundStatus = "";
        public string BackgroundStatus { get => _backgroundStatus; private set { _backgroundStatus = value; OnPropertyChanged(nameof(BackgroundStatus)); } }

        private async void AddBackground()
        {
            if (_importing)
                return;

            var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = $"Images, GIFs and videos|{string.Join(";", BackgroundLibrary.Extensions.Select(e => "*" + e))}"
                    + $"|{Strings.FileTypes_ImageFiles}|{string.Join(";", BackgroundLibrary.ImageExtensions.Select(e => "*" + e))}"
                    + $"|Videos|{string.Join(";", BackgroundLibrary.VideoExtensions.Select(e => "*" + e))}"
            };

            if (dialog.ShowDialog() != true)
                return;

            string? last = null;

            _importing = true;
            OnPropertyChanged(nameof(NotImporting));

            foreach (string file in dialog.FileNames)
            {
                try
                {
                    long size = new FileInfo(file).Length;
                    BackgroundStatus = BackgroundLibrary.IsVideo(file)
                        ? $"Checking and copying {System.IO.Path.GetFileName(file)} ({size / 1048576.0:0} MB)..."
                        : "";

                    string imported = await Task.Run(() => BackgroundLibrary.Import(file));

                    BackgroundStatus = BackgroundLibrary.IsVideo(file) && size > BackgroundLibrary.LargeVideoBytes
                        ? $"Added. It is a large video ({size / 1048576.0:0} MB) - a short loop of a few MB looks the same and is lighter on the PC."
                        : "";

                    if (!Backgrounds.Any(b => string.Equals(b.Path, imported, StringComparison.OrdinalIgnoreCase)))
                        Backgrounds.Insert(0, CreateBackgroundItem(imported, false));

                    last = imported;
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine("AppearanceViewModel::AddBackground", $"Could not add '{file}': {ex.Message}");
                    BackgroundStatus = "";
                    Frontend.ShowMessageBox($"That file could not be added as a background:\n\n{ex.Message}", System.Windows.MessageBoxImage.Warning);
                }
            }

            _importing = false;
            OnPropertyChanged(nameof(NotImporting));
            OnPropertyChanged(nameof(HasBackgrounds));

            if (last is null)
                return;

            if (!GlobalBackgroundEnabled)
                GlobalBackgroundEnabled = true;

            GlobalBackgroundFilePath = last;
        }

        public bool SnowEffectEnabled
        {
            get => App.Settings.Prop.SnowEffectEnabled;
            set => App.Settings.Prop.SnowEffectEnabled = value;
        }

        #endregion

        public bool CustomColorThemeEnabled
        {
            get => App.Settings.Prop.CustomColorThemeEnabled;
            set
            {
                App.Settings.Prop.CustomColorThemeEnabled = value;
                WpfUiWindow.ApplyThemeToAllOpenWindows();
            }
        }

        public bool ThemeCycleEnabled
        {
            get => App.Settings.Prop.ThemeCycleEnabled;
            set { App.Settings.Prop.ThemeCycleEnabled = value; OnPropertyChanged(nameof(ThemeCycleEnabled)); }
        }

        public string[] ThemeCycleChoices { get; } = PhasmaStrap.Utility.ThemeCycler.Choices;

        public string ThemeCycleEvery
        {
            get => App.Settings.Prop.ThemeCycleEvery;
            set { App.Settings.Prop.ThemeCycleEvery = value ?? PhasmaStrap.Utility.ThemeCycler.Choices[0]; OnPropertyChanged(nameof(ThemeCycleEvery)); }
        }

        #region Theme studio

        public sealed class AccentSwatch
        {
            public string Hex { get; init; } = "";
            public System.Windows.Media.Brush Brush { get; init; } = System.Windows.Media.Brushes.Transparent;
            public bool IsSelected { get; init; }
        }

        public sealed class LookPreset
        {
            public string Name { get; init; } = "";
            public string Accent { get; init; } = "";
            public string PanelColor { get; init; } = "";
            public double PanelOpacity { get; init; }
            public int CornerRadius { get; init; }
            public double WindowTint { get; init; }
            public bool Compact { get; init; }
            public bool Mist { get; init; }
            public bool SectionColors { get; init; }
            public System.Windows.Media.Brush Brush => new System.Windows.Media.SolidColorBrush(
                PhasmaStrap.Utility.AppColorTheme.TryParseColor(Accent, out System.Windows.Media.Color c) ? c : PhasmaStrap.UI.ThemeTokens.DefaultAccent);
        }

        public IReadOnlyList<LookPreset> LookPresets { get; } = new List<LookPreset>
        {
            new() { Name = "Default", Accent = "", PanelOpacity = 1.0, CornerRadius = 20, WindowTint = 1.0, Compact = false, Mist = false, SectionColors = false },
            new() { Name = "Graphite", Accent = "", PanelColor = "#2F3338", PanelOpacity = 1.0, CornerRadius = 20, WindowTint = 1.0, Compact = false, Mist = false },
            new() { Name = "Phantom", Accent = "", PanelOpacity = 0.6, CornerRadius = 12, WindowTint = 0.91, Compact = false, Mist = true },
            new() { Name = "Glass", Accent = "#38BDF8", PanelOpacity = 0.3, CornerRadius = 16, WindowTint = 0.72, Compact = false, Mist = true },
            new() { Name = "Solid", Accent = "#7C8CFF", PanelOpacity = 0.95, CornerRadius = 8, WindowTint = 1.0, Compact = false, Mist = false },
            new() { Name = "Compact", Accent = "#3DDC97", PanelOpacity = 0.7, CornerRadius = 6, WindowTint = 0.94, Compact = true, Mist = false },
        };

        public ICommand ApplyLookPresetCommand => new RelayCommand<LookPreset>(preset =>
        {
            if (preset is null)
                return;

            var prop = App.Settings.Prop;
            prop.ThemePanelOpacity = preset.PanelOpacity;
            prop.ThemeCornerRadius = preset.CornerRadius;
            prop.ThemeWindowTintOpacity = preset.WindowTint;
            prop.ThemeCompact = preset.Compact;
            prop.ThemeMistEnabled = preset.Mist;
            prop.ThemePanelColor = preset.PanelColor;

            if (prop.ThemeSectionColors != preset.SectionColors)
                SectionColors = preset.SectionColors;

            ApplyAccent(preset.Accent);
            NotifyLookChanged();
        });

        public IEnumerable<AccentSwatch> AccentSwatches
        {
            get
            {
                System.Windows.Media.Color current = UserAccentOrDefault;
                var swatches = new List<AccentSwatch>();

                foreach (string hex in PhasmaStrap.UI.ThemeTokens.AccentPresets)
                {
                    if (!PhasmaStrap.Utility.AppColorTheme.TryParseColor(hex, out System.Windows.Media.Color color))
                        continue;

                    bool selected = color.R == current.R && color.G == current.G && color.B == current.B;

                    swatches.Add(new AccentSwatch { Hex = hex, Brush = new System.Windows.Media.SolidColorBrush(color), IsSelected = selected });
                }

                return swatches;
            }
        }

        public ICommand SelectAccentCommand => new RelayCommand<string>(hex => ApplyAccent(hex ?? ""));

        private static System.Windows.Media.Color UserAccentOrDefault => PhasmaStrap.UI.ThemeTokens.UserAccent ?? PhasmaStrap.UI.ThemeTokens.DefaultAccent;

        public string AccentHex
        {
            get => PhasmaStrap.UI.ThemeTokens.Hex(UserAccentOrDefault);
            set
            {
                string text = (value ?? "").Trim();
                if (text.Length > 0 && !text.StartsWith('#'))
                    text = "#" + text;

                if (text.Length == 0 || PhasmaStrap.Utility.AppColorTheme.TryParseColor(text, out _))
                    ApplyAccent(text);
                else
                    RevertLater(nameof(AccentHex));
            }
        }

        private void RevertLater(string property) =>
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => OnPropertyChanged(property));

        private void ApplyAccent(string hex)
        {
            App.Settings.Prop.ThemeAccent = hex;

            WpfUiWindow.ApplyThemeToAllOpenWindows();

            OnPropertyChanged(nameof(AccentSwatches));
            OnPropertyChanged(nameof(AccentHex));
        }

        public double PanelOpacityPercent
        {
            get => App.Settings.Prop.ThemePanelOpacity * 100;
            set
            {
                App.Settings.Prop.ThemePanelOpacity = Math.Clamp(value, PhasmaStrap.UI.ThemeTokens.MinPanelOpacity * 100, 100) / 100.0;
                WpfUiWindow.RefreshLookOnAllWindows();
                OnPropertyChanged(nameof(PanelOpacityPercent));
            }
        }

        public IEnumerable<AccentSwatch> PanelSwatches
        {
            get
            {
                System.Windows.Media.Color current = PhasmaStrap.UI.ThemeTokens.EffectivePanelColor;
                var swatches = new List<AccentSwatch>();

                foreach (string hex in PhasmaStrap.UI.ThemeTokens.PanelPresets)
                {
                    if (!PhasmaStrap.Utility.AppColorTheme.TryParseColor(hex, out System.Windows.Media.Color color))
                        continue;

                    swatches.Add(new AccentSwatch
                    {
                        Hex = hex,
                        Brush = new System.Windows.Media.SolidColorBrush(color),
                        IsSelected = color.R == current.R && color.G == current.G && color.B == current.B
                    });
                }

                return swatches;
            }
        }

        public string PanelColorHex
        {
            get => PhasmaStrap.UI.ThemeTokens.Hex(PhasmaStrap.UI.ThemeTokens.EffectivePanelColor);
            set
            {
                string text = (value ?? "").Trim();
                if (text.Length > 0 && !text.StartsWith('#'))
                    text = "#" + text;

                if (text.Length == 0 || PhasmaStrap.Utility.AppColorTheme.TryParseColor(text, out _))
                    ApplyPanelColor(text);
                else
                    RevertLater(nameof(PanelColorHex));
            }
        }

        public ICommand SelectPanelColorCommand => new RelayCommand<string>(hex => ApplyPanelColor(hex ?? ""));

        public ICommand FollowThemePanelCommand => new RelayCommand(() => ApplyPanelColor(""));

        public ICommand PickPanelColorCommand => new RelayCommand(() =>
        {
            System.Windows.Media.Color current = PhasmaStrap.UI.ThemeTokens.EffectivePanelColor;

            using var dialog = new System.Windows.Forms.ColorDialog
            {
                Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B),
                FullOpen = true,
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                ApplyPanelColor($"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}");

            PhasmaStrap.UI.Elements.Settings.MainWindow.MarkUnsavedCheckDueOnOpenWindows();
        });

        private void ApplyPanelColor(string hex)
        {
            App.Settings.Prop.ThemePanelColor = hex;
            WpfUiWindow.RefreshLookOnAllWindows();

            OnPropertyChanged(nameof(PanelSwatches));
            OnPropertyChanged(nameof(PanelColorHex));
        }

        public double WindowTintPercent
        {
            get => App.Settings.Prop.ThemeWindowTintOpacity * 100;
            set
            {
                App.Settings.Prop.ThemeWindowTintOpacity = Math.Clamp(value, PhasmaStrap.UI.ThemeTokens.MinWindowTint * 100, 100) / 100.0;
                WpfUiWindow.RefreshLookOnAllWindows();
                OnPropertyChanged(nameof(WindowTintPercent));
            }
        }

        public double CornerRadiusValue
        {
            get => App.Settings.Prop.ThemeCornerRadius;
            set
            {
                App.Settings.Prop.ThemeCornerRadius = (int)Math.Round(Math.Clamp(value, 0, 24));
                WpfUiWindow.RefreshLookOnAllWindows();
                OnPropertyChanged(nameof(CornerRadiusValue));
                OnPropertyChanged(nameof(CornerCutPixels));
            }
        }

        public double CornerCutPixels => PhasmaStrap.UI.ThemeTokens.CutSize(App.Settings.Prop.ThemeCornerRadius);

        public bool CompactDensity
        {
            get => App.Settings.Prop.ThemeCompact;
            set
            {
                App.Settings.Prop.ThemeCompact = value;
                WpfUiWindow.RefreshLookOnAllWindows();
                OnPropertyChanged(nameof(CompactDensity));
            }
        }

        public bool MistEnabled
        {
            get => App.Settings.Prop.ThemeMistEnabled;
            set
            {
                App.Settings.Prop.ThemeMistEnabled = value;
                WpfUiWindow.RefreshLookOnAllWindows();
                OnPropertyChanged(nameof(MistEnabled));
            }
        }

        public bool SectionColors
        {
            get => App.Settings.Prop.ThemeSectionColors;
            set
            {
                App.Settings.Prop.ThemeSectionColors = value;
                foreach (System.Windows.Window window in System.Windows.Application.Current.Windows)
                {
                    if (window is PhasmaStrap.UI.Elements.Settings.MainWindow main)
                        main.ApplySectionAccent();
                }
                WpfUiWindow.RefreshLookOnAllWindows();
                OnPropertyChanged(nameof(SectionColors));
            }
        }

        public ICommand ResetLookCommand => new RelayCommand(() => ApplyLookPresetCommand.Execute(LookPresets.First(x => x.Name == "Default")));

        private sealed class PhthemeFile
        {
            [JsonPropertyName("format")] public string Format { get; set; } = "phtheme";
            [JsonPropertyName("version")] public int Version { get; set; } = 1;
            [JsonPropertyName("accent")] public string Accent { get; set; } = "";
            [JsonPropertyName("panel_color")] public string PanelColor { get; set; } = "";
            [JsonPropertyName("panel_opacity")] public double PanelOpacity { get; set; }
            [JsonPropertyName("window_tint")] public double WindowTint { get; set; }
            [JsonPropertyName("corner_radius")] public int CornerRadius { get; set; }
            [JsonPropertyName("compact")] public bool Compact { get; set; }
            [JsonPropertyName("mist")] public bool Mist { get; set; }
            [JsonPropertyName("section_colors")] public bool SectionColors { get; set; }
        }

        public ICommand ExportLookCommand => new RelayCommand(() =>
        {
            var dialog = new SaveFileDialog { FileName = "My theme.phtheme", Filter = "PhasmaStrap theme|*.phtheme" };
            if (dialog.ShowDialog() != true)
                return;

            var prop = App.Settings.Prop;
            var file = new PhthemeFile
            {
                Accent = prop.ThemeAccent ?? "",
                PanelColor = prop.ThemePanelColor ?? "",
                PanelOpacity = prop.ThemePanelOpacity,
                WindowTint = prop.ThemeWindowTintOpacity,
                CornerRadius = prop.ThemeCornerRadius,
                Compact = prop.ThemeCompact,
                Mist = prop.ThemeMistEnabled,
                SectionColors = prop.ThemeSectionColors,
            };

            try
            {
                File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AppearanceViewModel::ExportLook", ex);
                Frontend.ShowMessageBox($"Could not save the theme: {ex.Message}", MessageBoxImage.Error);
            }
        });

        public ICommand ImportLookCommand => new RelayCommand(() =>
        {
            var dialog = new OpenFileDialog { Filter = "PhasmaStrap theme|*.phtheme|JSON|*.json" };
            if (dialog.ShowDialog() != true)
                return;

            PhthemeFile? file = null;
            try
            {
                if (new FileInfo(dialog.FileName).Length <= 64 * 1024)
                    file = JsonSerializer.Deserialize<PhthemeFile>(File.ReadAllText(dialog.FileName));
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("AppearanceViewModel::ImportLook", $"Not a theme file: {ex.Message}");
            }

            if (file is null || !string.Equals(file.Format, "phtheme", StringComparison.OrdinalIgnoreCase))
            {
                Frontend.ShowMessageBox("That file is not a PhasmaStrap theme.", MessageBoxImage.Warning);
                return;
            }

            static string Colour(string hex) => hex.Length > 0 && PhasmaStrap.Utility.AppColorTheme.TryParseColor(hex, out _) ? hex : "";

            var prop = App.Settings.Prop;
            prop.ThemePanelOpacity = Math.Clamp(file.PanelOpacity, PhasmaStrap.UI.ThemeTokens.MinPanelOpacity, 1);
            prop.ThemeWindowTintOpacity = Math.Clamp(file.WindowTint, PhasmaStrap.UI.ThemeTokens.MinWindowTint, 1);
            prop.ThemeCornerRadius = Math.Clamp(file.CornerRadius, 0, 24);
            prop.ThemeCompact = file.Compact;
            prop.ThemeMistEnabled = file.Mist;
            prop.ThemePanelColor = Colour(file.PanelColor);

            if (prop.ThemeSectionColors != file.SectionColors)
                SectionColors = file.SectionColors;

            ApplyAccent(Colour(file.Accent));
            NotifyLookChanged();
        });

        private void NotifyLookChanged()
        {
            WpfUiWindow.RefreshLookOnAllWindows();
            OnPropertyChanged(nameof(PanelOpacityPercent));
            OnPropertyChanged(nameof(PanelSwatches));
            OnPropertyChanged(nameof(PanelColorHex));
            OnPropertyChanged(nameof(WindowTintPercent));
            OnPropertyChanged(nameof(CornerRadiusValue));
            OnPropertyChanged(nameof(CornerCutPixels));
            OnPropertyChanged(nameof(CompactDensity));
            OnPropertyChanged(nameof(MistEnabled));
        }

        #endregion

        private void EditColorTheme()
        {
            var editor = new AppColorThemeEditor();
            editor.ShowDialog();

            OnPropertyChanged(nameof(CustomColorThemeEnabled));
            PhasmaStrap.UI.Elements.Settings.MainWindow.MarkUnsavedCheckDueOnOpenWindows();
        }
    }
}
