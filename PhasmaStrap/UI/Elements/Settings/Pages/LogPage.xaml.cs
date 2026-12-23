using System.Windows.Controls;

using PhasmaStrap.UI.ViewModels.Settings;

namespace PhasmaStrap.UI.Elements.Settings.Pages
{
    public partial class LogPage
    {
        private readonly LogViewModel _log = new();

        public LogPage()
        {
            DataContext = _log;
            InitializeComponent();
            Loaded += (_, _) => _log.Reload();
        }
    }
}
