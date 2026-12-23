using System.Windows;
using System.Windows.Input;
using PhasmaStrap.UI.Elements.About;
using CommunityToolkit.Mvvm.Input;

namespace PhasmaStrap.UI.ViewModels.Settings
{
    public class MainWindowViewModel : NotifyPropertyChangedViewModel
    {
        public ICommand OpenAboutCommand => new RelayCommand(OpenAbout);

        public ICommand SaveSettingsCommand => new RelayCommand(() => SaveSettings());

        public ICommand SaveAndLaunchCommand => new RelayCommand(SaveAndLaunch);

        public ICommand RestartCommand => new RelayCommand(Restart);

        public ICommand DiscardCommand => new RelayCommand(Discard);

        public ICommand CloseWindowCommand => new RelayCommand(CloseWindow);

        public EventHandler? RequestSaveNoticeEvent;

        public EventHandler? RequestCloseWindowEvent;

        public bool LaunchAfterClose { get; private set; }

        public bool RestartAfterClose { get; private set; }

        public bool TestModeEnabled
        {
            get => App.LaunchSettings.TestModeFlag.Active;
            set
            {
                if (value)
                {
                    var result = Frontend.ShowMessageBox(Strings.Menu_TestMode_Prompt, MessageBoxImage.Information, MessageBoxButton.YesNo);

                    if (result != MessageBoxResult.Yes)
                        return;
                }

                App.LaunchSettings.TestModeFlag.Active = value;
            }
        }

        private void OpenAbout() => new MainWindow().ShowDialog();

        private void CloseWindow() => RequestCloseWindowEvent?.Invoke(this, EventArgs.Empty);

        public void SaveSettings(bool notify = true)
        {
            const string LOG_IDENT = "MainWindowViewModel::SaveSettings";

            App.Settings.Save();
            App.State.Save();
            App.FastFlags.Save();
            App.FlagProfiles.Save();

            PhasmaStrap.Utility.AccountGuard.ApplyStartup();
            PhasmaStrap.Utility.AccountGuard.StartBackgroundIfWanted();

            foreach (var pair in App.PendingSettingTasks)
            {
                var task = pair.Value;

                if (task.Changed)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Executing pending task '{task}'");

                    try
                    {
                        task.Execute();
                    }
                    catch (Exception ex)
                    {
                        App.Logger.WriteLine(LOG_IDENT, $"Pending task '{task}' failed: {ex.Message}");
                        App.Logger.WriteException(LOG_IDENT, ex);
                    }
                }
            }

            App.PendingSettingTasks.Clear();

            if (notify)
                RequestSaveNoticeEvent?.Invoke(this, EventArgs.Empty);

            _ = PhasmaStrap.Utility.PhasmaAccount.MaybeAutoBackUpAsync();
        }

        private void SaveAndLaunch()
        {
            string mode = App.Settings.Prop.SettingsWindowOnLaunch;

            if (mode is "Tray" or "KeepOpen" && !App.LaunchSettings.TestModeFlag.Active)
            {
                SaveSettings();

                try
                {
                    Process.Start(Paths.Process, "-player");
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine("MainWindowViewModel::SaveAndLaunch", $"Could not start Roblox: {ex.Message}");
                    Frontend.ShowMessageBox($"Could not start Roblox: {ex.Message}", MessageBoxImage.Error);
                    return;
                }

                if (mode == "Tray")
                    Application.Current?.Windows.OfType<PhasmaStrap.UI.Elements.Settings.MainWindow>().FirstOrDefault()?.HideToTray();

                return;
            }

            SaveSettings();
            LaunchAfterClose = true;
            CloseWindow();
        }

        private void Restart()
        {
            SaveSettings();
            RestartAfterClose = true;
            CloseWindow();
        }

        private void Discard()
        {
            const string LOG_IDENT = "MainWindowViewModel::Discard";

            var result = Frontend.ShowMessageBox(
                "Throw away the changes you have not saved? PhasmaStrap reopens with your last saved settings.",
                MessageBoxImage.Warning,
                MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
                return;

            App.Logger.WriteLine(LOG_IDENT, "Throwing away unsaved changes and reopening from the saved settings");

            App.Settings.Load(false);
            App.FastFlags.Load(false);
            App.FlagProfiles.Load(false);
            App.PendingSettingTasks.Clear();

            RestartAfterClose = true;
            CloseWindow();
        }
    }
}
