using System.Collections.ObjectModel;
using System.Windows;

namespace PhasmaStrap.UI.Elements.Settings.Workspace
{
    public partial class ReviewChangesDialog
    {
        private readonly ObservableCollection<SettingChange> _changes;

        public event EventHandler<SettingChange>? PutBack;

        public ReviewChangesDialog(IEnumerable<SettingChange> changes)
        {
            _changes = new ObservableCollection<SettingChange>(changes);
            InitializeComponent();
            List.ItemsSource = _changes;
            RefreshLead();
        }

        private void RefreshLead() => Lead.Text = _changes.Count switch
        {
            0 => "No settings have changed. Edits to FastFlags, mods or shortcuts are waiting to be saved.",
            1 => "1 setting is different from what is saved.",
            _ => $"{_changes.Count} settings are different from what is saved.",
        };

        private void PutBack_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not SettingChange change)
                return;

            _changes.Remove(change);
            PutBack?.Invoke(this, change);
            RefreshLead();
        }

        private void Save_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
