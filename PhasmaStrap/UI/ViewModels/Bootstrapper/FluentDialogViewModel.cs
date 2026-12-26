using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using Wpf.Ui.Appearance;

namespace PhasmaStrap.UI.ViewModels.Bootstrapper
{
    public class FluentDialogViewModel : BootstrapperDialogViewModel
    {
        public BackgroundType WindowBackdropType { get; set; } = BackgroundType.Acrylic;

        public SolidColorBrush BackgroundColourBrush { get; set; } = new SolidColorBrush(Colors.Black);

        public string Game { get; set; } = App.LaunchSettings.StudioFlag.Active ? "Roblox Studio" : "Roblox";

        public string DownloadText { get; set; } = "";

        public string ProgressText => ProgressIndeterminate || ProgressMaximum <= 0
            ? ""
            : DownloadText.Length > 0 ? DownloadText : $"{ProgressValue * 100L / ProgressMaximum}%";

        public double EdgeRadius => !_aero && Environment.OSVersion.Version.Build >= 22000 ? 8 : 0;

        private readonly bool _aero;

        [Obsolete("Do not use this! This is for the designer only.", true)]
        public FluentDialogViewModel() : base()
        { }

        public FluentDialogViewModel(IBootstrapperDialog dialog, bool aero) : base(dialog)
        {
            const int alpha = 128;

            _aero = aero;

            // Mica is skipped quietly where Windows lacks it; Acrylic throws below build 22523
            WindowBackdropType = aero ? BackgroundType.Aero
                : Elements.Base.WpfUiWindow.AcrylicSupported ? BackgroundType.Acrylic
                : BackgroundType.Mica;

            if (aero)
            {
                BackgroundColourBrush = App.Settings.Prop.Theme.GetFinal() == Enums.Theme.Light ?
                    new SolidColorBrush(Color.FromArgb(alpha, 225, 225, 225)) :
                    new SolidColorBrush(Color.FromArgb(alpha, 30, 30, 30));
            }
            else if (App.Settings.Prop.Theme.GetFinal() == Enums.Theme.Light)
            {
                BackgroundColourBrush = new SolidColorBrush(Color.FromRgb(0xEC, 0xEE, 0xF0));
            }
        }
    }
}
