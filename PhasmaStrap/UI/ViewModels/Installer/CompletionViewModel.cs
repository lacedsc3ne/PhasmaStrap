using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

using PhasmaStrap.Resources;

using Microsoft.Win32;

namespace PhasmaStrap.UI.ViewModels.Installer
{
    public class CompletionViewModel
    {
        public ICommand LaunchSettingsCommand => new RelayCommand(LaunchSettings);

        public ICommand LaunchRobloxCommand => new RelayCommand(LaunchRoblox);

        private static readonly string[] TextParts = Strings.Installer_Completion_Text.Replace("\r\n", "\n").Split("\n\n", 2);

        public string Headline => TextParts[0].Trim();

        public string Notes => TextParts.Length > 1 ? TextParts[1].Trim() : "";

        public event EventHandler<NextAction>? CloseWindowRequest;

        private void LaunchSettings() => CloseWindowRequest?.Invoke(this, NextAction.LaunchSettings);

        private void LaunchRoblox() => CloseWindowRequest?.Invoke(this, NextAction.LaunchRoblox);
    }
}
