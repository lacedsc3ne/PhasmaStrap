using System.Security.Cryptography;

namespace PhasmaStrap.Utility
{
    public static class AppUpdater
    {
        private const string LOG_IDENT = "AppUpdater";

        private static readonly TimeSpan CheckEvery = TimeSpan.FromHours(6);
        private static readonly TimeSpan DownloadLimit = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan RetryAfter = TimeSpan.FromHours(1);

        private static string ReadyFile => Path.Combine(Paths.TempUpdates, "ready.json");
        private static string AttemptFile => Path.Combine(Paths.TempUpdates, "attempt.txt");

        private static volatile ReadyUpdate? _ready;
        private static volatile bool _handedOver;
        private static int _exitHooked;

        private sealed class ReadyUpdate
        {
            public string Version { get; set; } = "";
            public string Channel { get; set; } = "";
            public string FileName { get; set; } = "";
            public string Sha256 { get; set; } = "";

            [JsonIgnore]
            public string FullPath => Path.Combine(Paths.TempUpdates, Path.GetFileName(FileName));
        }

        private static bool Enabled
        {
            get
            {
#if DEBUG || QA_BUILD
                return false;
#else
                return App.Settings.Prop.CheckForUpdates
                    && Environment.GetEnvironmentVariable("PHASMASTRAP_UITEST_BACKGROUND") != "1"
                    && File.Exists(Paths.Application)
                    && (string.Equals(Paths.Process, Paths.Application, StringComparison.OrdinalIgnoreCase)
                        || Paths.Process.StartsWith(Paths.TempUpdates + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
#endif
            }
        }

        private static bool OpenedByUser
        {
            get
            {
                LaunchSettings launch = App.LaunchSettings;

                if (launch.UpgradeFlag.Active || launch.QuietFlag.Active || launch.RestartFlag.Active || launch.UninstallFlag.Active
                    || launch.WatcherFlag.Active || launch.BackgroundFlag.Active || launch.BackgroundUpdaterFlag.Active
                    || launch.SwitchAccountFlag.Active || launch.DiscordJoinFlag.Active || launch.EditClipFlag.Active)
                    return false;

                return launch.Args.Length == 0 || launch.MenuFlag.Active || launch.LinkFlag.Active || launch.RobloxLaunchMode != LaunchMode.None;
            }
        }

        public static bool IsNewer(string? version)
        {
            try
            {
                return !string.IsNullOrEmpty(version) && Utilities.CompareVersions(App.Version, version) == VersionComparison.LessThan;
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not read the version '{version}': {ex.Message}");
                return false;
            }
        }

        public static void HandOver() => _handedOver = true;

        public static bool InstallOnLaunch()
        {
            try
            {
                if (!Enabled || !OpenedByUser || !File.Exists(ReadyFile))
                    return false;

                ReadyUpdate? update = JsonSerializer.Deserialize<ReadyUpdate>(File.ReadAllText(ReadyFile));

                if (update is null || update.Channel != App.Settings.Prop.AppUpdateChannel || !IsNewer(update.Version) || TriedRecently(update.Version))
                    return false;

                if (!File.Exists(update.FullPath) || !string.Equals(HashOf(update.FullPath), update.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    App.Logger.WriteLine(LOG_IDENT, $"The downloaded {update.Version} is missing or damaged, it will be downloaded again");
                    File.Delete(ReadyFile);
                    return false;
                }

                using (var updaterLock = new InterProcessLock("AutoUpdater"))
                {
                    if (!updaterLock.IsAcquired)
                        return false;
                }

                App.Logger.WriteLine(LOG_IDENT, $"Installing {update.Version} before opening");
                NoteAttempt(update.Version);

                return Start(update.FullPath, App.LaunchSettings.Args.Append("-upgrade"));
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, "Could not install the downloaded update, opening this version");
                App.Logger.WriteException(LOG_IDENT, ex);
                return false;
            }
        }

        public static void StartChecking()
        {
            if (!Enabled)
                return;

            var thread = new Thread(() =>
            {
                while (!CheckNow(DownloadLimit))
                    Thread.Sleep(CheckEvery);
            })
            {
                IsBackground = true,
                Name = "App updater",
                Priority = ThreadPriority.BelowNormal
            };

            thread.Start();
        }

        public static bool CheckNow(TimeSpan limit)
        {
            try
            {
                if (!Enabled)
                    return false;

                GithubRelease? release = App.GetLatestRelease().GetAwaiter().GetResult();

                if (release is null || !IsNewer(release.TagName))
                    return false;

                using var updaterLock = new InterProcessLock("AutoUpdater");

                if (!updaterLock.IsAcquired)
                {
                    App.Logger.WriteLine(LOG_IDENT, "Another PhasmaStrap is already updating");
                    return false;
                }

                if (Interlocked.Exchange(ref _exitHooked, 1) == 0)
                    AppDomain.CurrentDomain.ProcessExit += (_, _) => InstallOnExit();

                using var timeout = new CancellationTokenSource(limit);
                DownloadAsync(release, timeout.Token).GetAwaiter().GetResult();

                App.Logger.WriteLine(LOG_IDENT, $"{release.TagName} is ready and installs when this closes");
                return true;
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Update check failed: {ex.Message}");
                return false;
            }
        }

        private static void InstallOnExit()
        {
            try
            {
                ReadyUpdate? update = _ready;

                if (update is null || _handedOver || !Enabled || update.Channel != App.Settings.Prop.AppUpdateChannel || TriedRecently(update.Version))
                    return;

                App.Logger.WriteLine(LOG_IDENT, $"Installing {update.Version} on the way out");
                NoteAttempt(update.Version);

                Start(update.FullPath, new[] { "-upgrade", "-quiet" });
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not install the update on exit: {ex.Message}");
            }
        }

        private static bool Start(string executable, IEnumerable<string> arguments)
        {
            var startInfo = new ProcessStartInfo { FileName = executable };

            foreach (string argument in arguments)
                startInfo.ArgumentList.Add(argument);

            using Process? started = Process.Start(startInfo);
            return started is not null;
        }

        public static async Task<string> DownloadAsync(GithubRelease release, CancellationToken token = default)
        {
            GithubReleaseAsset asset = release.Assets?.FirstOrDefault(a => a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException($"Release {release.TagName} has no .exe to download");

            string channel = App.Settings.Prop.AppUpdateChannel;
            string location = Path.Combine(Paths.TempUpdates, Path.GetFileName(asset.Name));

            Directory.CreateDirectory(Paths.TempUpdates);

            if (File.Exists(location) && !IsComplete(location, asset))
            {
                App.Logger.WriteLine(LOG_IDENT, $"Discarding an incomplete earlier download of {asset.Name}");
                File.Delete(location);
            }

            if (!File.Exists(location))
            {
                App.Logger.WriteLine(LOG_IDENT, $"Downloading {release.TagName} ({asset.Size / 1024 / 1024} MB)...");

                string partial = location + ".part";

                using (var response = await App.HttpClient.GetAsync(asset.BrowserDownloadUrl, HttpCompletionOption.ResponseHeadersRead, token))
                {
                    response.EnsureSuccessStatusCode();

                    await using var file = new FileStream(partial, FileMode.Create, FileAccess.Write);
                    await response.Content.CopyToAsync(file, token);
                }

                if (!IsComplete(partial, asset))
                {
                    File.Delete(partial);
                    throw new InvalidDataException($"The download of {asset.Name} was incomplete or corrupted");
                }

                File.Move(partial, location, true);
            }

            var ready = new ReadyUpdate { Version = release.TagName, Channel = channel, FileName = asset.Name, Sha256 = HashOf(location) };

            _ready = ready;
            File.WriteAllText(ReadyFile, JsonSerializer.Serialize(ready));

            DeleteOlderDownloads(location);

            return location;
        }

        private static void DeleteOlderDownloads(string keep)
        {
            foreach (string file in Directory.EnumerateFiles(Paths.TempUpdates, "PhasmaStrap*.exe*"))
            {
                if (string.Equals(file, keep, StringComparison.OrdinalIgnoreCase) || string.Equals(file, Paths.Process, StringComparison.OrdinalIgnoreCase))
                    continue;

                try { File.Delete(file); }
                catch (Exception) { }
            }
        }

        private static bool IsComplete(string path, GithubReleaseAsset asset)
        {
            var info = new FileInfo(path);

            if (!info.Exists || info.Length == 0 || (asset.Size > 0 && info.Length != asset.Size))
                return false;

            if (asset.Digest is { } digest && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                return string.Equals(HashOf(path), digest["sha256:".Length..], StringComparison.OrdinalIgnoreCase);

            return true;
        }

        private static string HashOf(string path)
        {
            using var stream = File.OpenRead(path);
            using var sha = SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(stream));
        }

        private static bool TriedRecently(string version)
        {
            try
            {
                string[] parts = File.ReadAllText(AttemptFile).Split('|');

                if (parts.Length != 2 || parts[0] != version || !long.TryParse(parts[1], out long ticks))
                    return false;

                TimeSpan age = DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc);
                return age >= TimeSpan.Zero && age < RetryAfter;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void NoteAttempt(string version) => File.WriteAllText(AttemptFile, $"{version}|{DateTime.UtcNow.Ticks}");
    }
}
