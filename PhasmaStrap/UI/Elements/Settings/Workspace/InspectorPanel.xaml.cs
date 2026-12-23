using System.Windows;
using System.Windows.Controls;

using PhasmaStrap.UI.Elements.Controls;

namespace PhasmaStrap.UI.Elements.Settings.Workspace
{
    public sealed class InspectorRow
    {
        public string Name { get; init; } = "";

        public string Header { get; init; } = "";

        public string Value { get; init; } = "";
    }

    public partial class InspectorPanel : UserControl
    {
        private const int ShortList = 8;

        private List<SettingChange> _changed = new();
        private string _currentJson = "";
        private bool _showAll;
        private OptionControl? _selected;

        public event EventHandler? SettingChanged;

        public InspectorPanel()
        {
            InitializeComponent();
        }

        internal void Update(string currentJson, List<SettingChange> changed)
        {
            _currentJson = currentJson;
            _changed = changed;

            Preview.Refresh();

            var settings = App.Settings.Prop;
            PreviewText.Text = settings.Crosshair && settings.OverlayHudEnabled ? "Your crosshair and stats overlay, as they show in a game."
                : settings.Crosshair ? "Your crosshair, as it shows in a game."
                : settings.OverlayHudEnabled ? "Your stats overlay, as it shows in a game."
                : "No overlays are on.";

            FillPins();
            FillChanged();
            FillSelected();
        }

        private void FillPins()
        {
            List<string> pins = WorkspaceState.Current.Pins;
            PinsPanel.Visibility = pins.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            PinsList.ItemsSource = pins.Select(name => new InspectorRow
            {
                Name = name,
                Header = SettingNames.HeaderOf(name),
                Value = SettingsChanges.ValueOf(name, _currentJson),
            }).ToList();
        }

        private void FillChanged()
        {
            ChangedPanel.Visibility = _changed.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            ChangedTitle.Text = $"Changed from default ({_changed.Count})";
            ChangedList.ItemsSource = _changed.Take(_showAll ? int.MaxValue : ShortList)
                .Select(change => new InspectorRow { Name = change.Name, Header = change.Header, Value = change.New }).ToList();
            ChangedMore.Visibility = _changed.Count > ShortList ? Visibility.Visible : Visibility.Collapsed;
            ChangedMore.Content = _showAll ? "Show fewer" : $"Show all {_changed.Count}";
        }

        internal void Select(OptionControl? row)
        {
            _selected = row;
            FillSelected();
        }

        private void FillSelected()
        {
            SettingRowMenu.ResetTarget? target = _selected is { IsLoaded: true } ? SettingRowMenu.TargetOf(_selected) : null;

            if (_selected is null || target is null)
            {
                SelectedPanel.Visibility = Visibility.Collapsed;
                return;
            }

            SelectedPanel.Visibility = Visibility.Visible;
            SelectedTitle.Text = _selected.Header;
            SelectedText.Text = SettingRowMenu.PlainText(_selected.Description);
            SelectedText.Visibility = SelectedText.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            SelectedNow.Text = SettingsChanges.ValueOf(target.Name, _currentJson);
            SelectedDefault.Text = SettingsChanges.DefaultOf(target.Name);
            SelectedReset.IsEnabled = !target.IsDefault;
            SelectedPin.Content = WorkspaceState.IsPinned(target.Name) ? "Unpin" : "Pin";
        }

        private void SelectedReset_Click(object sender, RoutedEventArgs e)
        {
            if (_selected is null)
                return;

            SettingRowMenu.TargetOf(_selected)?.Apply();
            SettingChanged?.Invoke(this, EventArgs.Empty);
        }

        private void SelectedPin_Click(object sender, RoutedEventArgs e)
        {
            if (_selected is not null && SettingRowMenu.TargetOf(_selected) is { } target)
                WorkspaceState.TogglePin(target.Name);
        }

        private void ChangedMore_Click(object sender, RoutedEventArgs e)
        {
            _showAll = !_showAll;
            FillChanged();
        }

        private void Row_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is InspectorRow row)
                (Window.GetWindow(this) as MainWindow)?.ShowSetting(row.Name);
        }
    }
}
