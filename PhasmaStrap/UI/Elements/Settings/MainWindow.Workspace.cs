using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

using PhasmaStrap.UI.Elements.Controls;
using PhasmaStrap.UI.Elements.Settings.Workspace;
using PhasmaStrap.UI.ViewModels.Settings;

namespace PhasmaStrap.UI.Elements.Settings
{
    public partial class MainWindow
    {
        private const int MaxUndo = 100;

        private readonly DispatcherTimer _changeSoon = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) };
        private readonly List<string> _undo = new();
        private readonly Dictionary<Type, TextBlock> _navCounts = new();

        private string _lastSeenSettings = "";
        private List<SettingChange> _fromDefault = new();
        private PlayTimeEntry? _lastGame;
        private DateTime _saveAsIGoAfter = DateTime.MaxValue;
        private bool _savingAsIGo;

        private void InitializeWorkspace()
        {
            _lastSeenSettings = SerializeSettings();

            _changeSoon.Tick += (_, _) =>
            {
                _changeSoon.Stop();
                MarkUnsavedCheckDue();
                RefreshUnsavedBar();
            };

            Inspector.SettingChanged += (_, _) => CheckChangesSoon();
            WorkspaceState.Changed += Workspace_Changed;
            App.Logger.ProblemsChanged += Logger_ProblemsChanged;

            Closed += (_, _) =>
            {
                _changeSoon.Stop();
                WorkspaceState.Changed -= Workspace_Changed;
                App.Logger.ProblemsChanged -= Logger_ProblemsChanged;
            };

            PreviewKeyDown += Workspace_PreviewKeyDown;
            ApplyWorkspaceLayout();
            RefreshLogCount();
            RefreshDockFacts();
            Loaded += (_, _) => RefreshInspector();
            Activated += (_, _) => RefreshDockFacts();
        }

        private void CheckChangesSoon()
        {
            _changeSoon.Stop();
            _changeSoon.Start();
        }

        private void Workspace_Changed(object? sender, EventArgs e)
        {
            ApplyWorkspaceLayout();
            RefreshInspector();
        }

        private const double PageListWidth = 208;
        private const double LivePanelWidth = 320;
        private const double MinLivePanelWidth = 212;
        private const double ComfortablePageWidth = 860;
        private const double NarrowestPageWidth = 800;
        private const double SmallestWindowWidth = 1100;

        private void ApplyWorkspaceLayout()
        {
            if (Inspector is null)
                return;

            WorkspaceState layout = WorkspaceState.Current;
            bool live = !layout.LiveViewHidden && SystemParameters.WorkArea.Width >= PageListWidth + MinLivePanelWidth + NarrowestPageWidth;
            bool flipped = layout.PageListOnRight;

            MinWidth = live ? PageListWidth + MinLivePanelWidth + NarrowestPageWidth : SmallestWindowWidth;

            Grid.SetColumn(SideRail, flipped ? 2 : 0);
            Grid.SetColumn(InspectorRail, flipped ? 0 : 2);
            SideRail.BorderThickness = flipped ? new Thickness(1, 0, 0, 0) : new Thickness(0, 0, 1, 0);
            InspectorRail.BorderThickness = flipped ? new Thickness(0, 0, 1, 0) : new Thickness(1, 0, 0, 0);
            InspectorRail.Visibility = live ? Visibility.Visible : Visibility.Collapsed;
            LiveViewIcon.Filled = live;

            Grid.SetColumn(RootNavigation, 0);
            Grid.SetColumnSpan(RootNavigation, 3);
            RootNavigation.Margin = new Thickness(207, 0, 0, 0);

            _livePanelShown = live;
            _railsFlipped = flipped;
            _layoutWidth = -1;
            ApplyWorkspaceWidths(ActualWidth > 0 ? ActualWidth : Width);
        }

        private bool _livePanelShown, _railsFlipped;
        private double _layoutWidth = -1;

        private void ApplyWorkspaceWidths(double width)
        {
            if (Inspector is null || Math.Abs(width - _layoutWidth) < 0.1)
                return;

            _layoutWidth = width;
            double panel = _livePanelShown ? Math.Round(Math.Clamp(width - PageListWidth - ComfortablePageWidth, MinLivePanelWidth, LivePanelWidth)) : 0;

            LeftColumn.Width = new GridLength(_railsFlipped ? panel : PageListWidth);
            RightColumn.Width = new GridLength(_railsFlipped ? PageListWidth : panel);
            SearchHolder.Width = Math.Round(Math.Clamp(width - 1008, 132, 232));
        }

        private void LiveViewButton_Click(object sender, RoutedEventArgs e)
        {
            WorkspaceState.Current.LiveViewHidden = !WorkspaceState.Current.LiveViewHidden;
            WorkspaceState.Save();
        }

        #region Changes, undo and review

        private void RefreshWorkspace(bool dirty, string now)
        {
            if (now.Length == 0)
                return;

            if (now != _lastSeenSettings)
            {
                if (_lastSeenSettings.Length > 0 && SettingsChanges.Diff(_lastSeenSettings, now).Count > 0)
                {
                    _undo.Add(_lastSeenSettings);
                    if (_undo.Count > MaxUndo)
                        _undo.RemoveAt(0);
                }

                _lastSeenSettings = now;
                _saveAsIGoAfter = DateTime.UtcNow.AddSeconds(1.5);
                RefreshInspector();
                RefreshRowMarks();
            }

            UndoButton.IsEnabled = _undo.Count > 0;
            RefreshDockFacts();

            if (dirty)
            {
                int count = ChangesSinceSave(now).Count;
                UnsavedText.Text = count switch { 0 => "Unsaved changes", 1 => "Review 1 change", _ => $"Review {count} changes" };

                if (WorkspaceState.Current.SaveAsIGo && !_savingAsIGo && DateTime.UtcNow >= _saveAsIGoAfter)
                    SaveQuietly();
                else if (WorkspaceState.Current.SaveAsIGo)
                    MarkUnsavedCheckDue();
            }
        }

        private void SaveQuietly()
        {
            _savingAsIGo = true;
            try
            {
                ((MainWindowViewModel)DataContext).SaveSettings(false);
                TakeSettingsSnapshot();
            }
            finally
            {
                _savingAsIGo = false;
            }
        }

        private List<SettingChange> PendingChanges() => ChangesSinceSave(SerializeSettings());

        private List<SettingChange> ChangesSinceSave(string now)
        {
            string saved;
            lock (_snapshotLock)
                saved = _savedSettingsSnapshot;

            return SettingsChanges.Diff(saved, now);
        }

        private void UndoButton_Click(object sender, RoutedEventArgs e) => UndoLast();

        private void UndoLast()
        {
            string now = SerializeSettings();

            while (_undo.Count > 0)
            {
                string previous = _undo[^1];
                _undo.RemoveAt(_undo.Count - 1);

                List<SettingChange> changes = SettingsChanges.Diff(previous, now);
                if (changes.Count == 0)
                    continue;

                SettingsChanges.Restore(changes, RootFrame.Content as DependencyObject);
                break;
            }

            _lastSeenSettings = SerializeSettings();
            RefreshInspector();
            RefreshRowMarks();
            CheckChangesSoon();
        }

        private void Workspace_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.Control)
                return;

            if (e.Key == Key.S)
            {
                e.Handled = true;
                (Keyboard.FocusedElement as TextBox)?.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
                ((MainWindowViewModel)DataContext).SaveSettingsCommand.Execute(null);
            }
            else if (e.Key == Key.Z && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase && _undo.Count > 0)
            {
                e.Handled = true;
                UndoLast();
            }
        }

        private void ReviewButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ReviewChangesDialog(PendingChanges()) { Owner = this };
            dialog.PutBack += (_, change) =>
            {
                SettingsChanges.Restore(new[] { change }, RootFrame.Content as DependencyObject);
                CheckChangesSoon();
            };

            if (dialog.ShowDialog() == true)
                ((MainWindowViewModel)DataContext).SaveSettingsCommand.Execute(null);

            CheckChangesSoon();
        }

        #endregion

        #region Side panel and page list

        private void RefreshInspector()
        {
            string now = _lastSeenSettings.Length > 0 ? _lastSeenSettings : SerializeSettings();
            _fromDefault = SettingsChanges.FromDefault(now);

            if (InspectorRail.Visibility == Visibility.Visible)
                Inspector.Update(now, _fromDefault);

            RefreshNavCounts();
        }

        private object NavLabel(string label)
        {
            var count = new TextBlock { FontSize = 12, FontWeight = FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
            count.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorTertiaryBrush");
            DockPanel.SetDock(count, Dock.Right);

            var row = new DockPanel { Tag = count };
            row.Children.Add(count);
            row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            return row;
        }

        private void RefreshNavCounts()
        {
            Dictionary<Type, int> counts = _fromDefault
                .Select(change => SettingNames.PageOf(change.Name))
                .Where(page => page is not null)
                .GroupBy(page => page!)
                .ToDictionary(group => group.Key, group => group.Count());

            foreach (UIElement child in SubNavItems.Children)
            {
                if (child is RadioButton { Tag: Type page, Content: DockPanel { Tag: TextBlock text } })
                    text.Text = counts.TryGetValue(page, out int count) ? count.ToString(CultureInfo.CurrentCulture) : "";
            }
        }

        private void RefreshRowMarks()
        {
            if (RootFrame.Content is DependencyObject page)
                Dispatcher.BeginInvoke(new Action(() => SettingRowMenu.MarkChanged(page)), DispatcherPriority.Background);
        }

        internal void PageShown()
        {
            Inspector.Select(null);
            RefreshRowMarks();
        }

        internal void ResetRows(List<OptionControl> rows)
        {
            foreach (OptionControl row in rows)
                SettingRowMenu.TargetOf(row)?.Apply();

            CheckChangesSoon();
        }

        internal void SelectRow(OptionControl row) => Inspector.Select(row);

        internal void ShowSetting(string name)
        {
            string header = SettingNames.HeaderOf(name);
            Type? page = SettingNames.PageOf(name);

            if (Search.SettingLink.FindEntry(header, page is null ? Array.Empty<Type>() : new[] { page }) is { } entry
                || (entry = Search.SettingLink.FindEntry(header, Array.Empty<Type>())!) is not null)
                Search.SettingsSearchNavigator.Reveal(RootNavigation, RootFrame, entry);
            else if (page is not null)
                Navigate(page);
        }

        #endregion

        #region Dock and title bar

        private void RefreshDockFacts()
        {
            int flags = App.FastFlags.Prop.Count;
            FlagsText.Text = flags == 0 ? "None" : flags.ToString(CultureInfo.CurrentCulture);

            string guid = App.PlayerState.IsSaved ? App.PlayerState.Prop.VersionGuid : "";
            VersionText.Text = guid.Length == 0 ? "Not installed" : guid.Replace("version-", "").Length > 8 ? guid.Replace("version-", "")[..8] : guid;
            VersionButton.ToolTip = guid.Length == 0 ? "Roblox is installed the first time you launch" : guid;

            _lastGame = PhasmaStrap.Integrations.PlayTimeStore.GetAll().OrderByDescending(game => game.LastPlayed).FirstOrDefault();
            LastGameText.Text = _lastGame?.Name ?? "Nothing yet";
            LastGameButton.IsEnabled = _lastGame is not null;
        }

        private void LastGameButton_Click(object sender, RoutedEventArgs e)
        {
            if (_lastGame is not { } game)
                return;

            Search.SettingsSearchNavigator.OpenPage(RootNavigation, RootFrame, typeof(Pages.HomePage), page =>
            {
                if (page.DataContext is HomeViewModel home)
                    home.OpenGame(game.UniverseId, game.PlaceId, game.Name, game.IconUrl);
            });
        }

        private void VersionButton_Click(object sender, RoutedEventArgs e) => Navigate(typeof(Pages.RobloxVersionsPage));

        private void FlagsButton_Click(object sender, RoutedEventArgs e) => Navigate(typeof(Pages.FastFlagEditorPage));

        private void LogButton_Click(object sender, RoutedEventArgs e) => Navigate(typeof(Pages.LogPage));

        private void Logger_ProblemsChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(new Action(RefreshLogCount), DispatcherPriority.Background);

        private void RefreshLogCount()
        {
            int errors = App.Logger.ErrorCount;
            LogCount.Text = errors.ToString(CultureInfo.CurrentCulture);
            LogCount.Visibility = errors > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        #endregion
    }
}
