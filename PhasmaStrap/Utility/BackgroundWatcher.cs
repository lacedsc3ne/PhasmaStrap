using Microsoft.Win32;

namespace PhasmaStrap.Utility
{
    public static class BackgroundWatcher
    {
        private const string LOG_IDENT = "BackgroundWatcher";

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        private const string RunValueName = "PhasmaStrap Background";

        private const string MutexName = @"Local\PhasmaStrapBackground";
        private const string StopEventName = @"Local\PhasmaStrapBackgroundStop";

        private static readonly string[] LegacyRunValueNames = { "PhasmaStrapParty", "PhasmaStrapAccountGuard" };

        private static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(5);

        private static readonly Lazy<bool> _installedCopyIsThisBuild = new(InstalledCopyIsThisBuild);

        private static Mutex? _mutex;

        private static bool Wanted => PartyBackground.Wanted || AccountGuard.BackgroundWanted;

        private static bool InstalledCopyIsThisBuild()
        {
            try
            {
                if (string.Equals(Paths.Process, Paths.Application, StringComparison.OrdinalIgnoreCase))
                    return true;

                return File.Exists(Paths.Application) && MD5Hash.FromFile(Paths.Process) == MD5Hash.FromFile(Paths.Application);
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not compare this build with the installed one: {ex.Message}");
                return false;
            }
        }

        private static bool IsDisabledByUser(string valueName)
        {
            using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath);
            return approved?.GetValue(valueName) is byte[] { Length: > 0 } state && (state[0] & 1) == 1;
        }

        public static void ApplyStartup()
        {
            try
            {
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath);

                bool settingsStartItAnyway = key.GetValue(App.ProjectName) is not null && !IsDisabledByUser(App.ProjectName);

                if (!Wanted || settingsStartItAnyway)
                {
                    key.DeleteValue(RunValueName, false);
                }
                else
                {
                    if (!_installedCopyIsThisBuild.Value)
                    {
                        App.Logger.WriteLine(LOG_IDENT, "The installed copy is a different build, leaving the start-up entries alone");
                        return;
                    }

                    KeepDisabledChoice(key);
                    key.SetValue(RunValueName, $"\"{Paths.Application}\" -background");
                }

                RemoveLegacyEntries(key);
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not update the start-up entry: {ex.Message}");
            }
        }

        private static void KeepDisabledChoice(RegistryKey runKey)
        {
            List<string> legacy = LegacyRunValueNames.Where(name => runKey.GetValue(name) is not null).ToList();

            if (legacy.Count == 0 || !legacy.All(IsDisabledByUser))
                return;

            using RegistryKey approved = Registry.CurrentUser.CreateSubKey(ApprovedKeyPath);

            if (approved.GetValue(RunValueName) is null && approved.GetValue(legacy[0]) is byte[] state)
                approved.SetValue(RunValueName, state, RegistryValueKind.Binary);
        }

        private static void RemoveLegacyEntries(RegistryKey runKey)
        {
            using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, writable: true);

            foreach (string name in LegacyRunValueNames)
            {
                runKey.DeleteValue(name, false);
                approved?.DeleteValue(name, false);
            }
        }

        private static void MigrateLegacyEntries()
        {
            bool found;

            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath))
                found = key is not null && LegacyRunValueNames.Any(name => key.GetValue(name) is not null);

            if (!found)
                return;

            App.Logger.WriteLine(LOG_IDENT, "Replacing the separate party and account guard start-up entries with one");
            ApplyStartup();
        }

        public static void RemoveStartup()
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, writable: true);

            foreach (string name in LegacyRunValueNames.Append(RunValueName).Append(App.ProjectName))
            {
                key?.DeleteValue(name, false);
                approved?.DeleteValue(name, false);
            }
        }

        private static bool IsHeld(string mutexName)
        {
            if (!Mutex.TryOpenExisting(mutexName, out Mutex? existing))
                return false;

            existing.Dispose();
            return true;
        }

        public static void StartIfWanted()
        {
            if (App.LaunchSettings.BackgroundFlag.Active || App.LaunchSettings.UninstallFlag.Active)
                return;

            try
            {
                MigrateLegacyEntries();

                bool somethingToRun = (PartyBackground.Wanted && !IsHeld(PartyBackground.MutexName))
                    || (AccountGuard.BackgroundWanted && !IsHeld(AccountGuard.MutexName));

                if (!somethingToRun || IsHeld(MutexName))
                    return;

                if (!_installedCopyIsThisBuild.Value)
                {
                    App.Logger.WriteLine(LOG_IDENT, "The installed copy is a different build, not starting the background watcher from it");
                    return;
                }

                App.Logger.WriteLine(LOG_IDENT, "Starting the background watcher");
                StartInstalled();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not start the background watcher: {ex.Message}");
            }
        }

        public static void StartInstalled()
        {
            using Process? started = Process.Start(Paths.Application, "-background");
        }

        public static bool StopForUpgrade()
        {
            if (!IsHeld(MutexName))
                return false;

            App.Logger.WriteLine(LOG_IDENT, "Restarting the background watcher so it runs the new version");
            RequestStop();

            for (int i = 0; i < 50 && IsHeld(MutexName); i++)
                Thread.Sleep(100);

            return true;
        }

        public static void RequestStop()
        {
            if (!EventWaitHandle.TryOpenExisting(StopEventName, out EventWaitHandle? stop))
                return;

            using (stop)
                stop.Set();
        }

        public static void Run()
        {
            _mutex = new Mutex(false, MutexName, out bool createdNew);

            if (!createdNew)
            {
                App.Logger.WriteLine(LOG_IDENT, "The background watcher is already running");
                App.Terminate();
                return;
            }

            App.Logger.WriteLine(LOG_IDENT, "Background watcher started");

            MemoryReport.Start(trimWhenIdle: true);

            var stop = new EventWaitHandle(false, EventResetMode.AutoReset, StopEventName);

            var thread = new Thread(() => Loop(stop)) { IsBackground = true, Name = "Background watcher" };
            thread.Start();
        }

        private static void Loop(EventWaitHandle stop)
        {
            try
            {
                MigrateLegacyEntries();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not tidy the start-up entries: {ex.Message}");
            }

            string shownAs = "";

            while (Wanted)
            {
                try
                {
                    PartyBackground.Sync();
                    AccountGuard.SyncBackground();

                    string name = DisplayName();
                    if (name != shownAs)
                    {
                        ProcessName.Set(name);
                        shownAs = name;
                    }
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Background check failed: {ex.Message}");
                }

                if (stop.WaitOne(CheckEvery))
                {
                    App.Logger.WriteLine(LOG_IDENT, "Asked to stop");
                    break;
                }
            }

            App.Logger.WriteLine(LOG_IDENT, "Background watcher closing");

            PartyBackground.Stop();
            AccountGuard.StopBackground();
            _mutex?.Dispose();

            App.Current.Dispatcher.Invoke(() => App.Terminate());
        }

        private static string DisplayName()
        {
            var jobs = new List<string>();

            if (PartyBackground.Running)
                jobs.Add("Party");

            if (AccountGuard.BackgroundRunning)
                jobs.Add("Account Guard");

            return jobs.Count == 0 ? "PhasmaStrap Background" : $"PhasmaStrap Background ({string.Join(", ", jobs)})";
        }
    }
}
