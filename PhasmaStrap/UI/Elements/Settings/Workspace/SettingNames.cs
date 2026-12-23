namespace PhasmaStrap.UI.Elements.Settings.Workspace
{
    internal static partial class SettingNames
    {
        private static readonly HashSet<string> Internal = new()
        {
            "ThemeCycleLastUtc", "ThemeLookVersion", "LowEndBackupSettings", "LowEndBackupFlags", "RojoLastProjectPath",
            "GameChatWindowWidth", "GameChatWindowHeight", "GameChatRobloxUserId", "PinnedNavItems", "HomepageBackgroundGradientAngle",
        };

        private static readonly Dictionary<string, string> Nicer = new()
        {
            ["ThemeAccent"] = "Accent colour", ["ThemePanelColor"] = "Panel colour", ["ThemePanelOpacity"] = "Panel opacity",
            ["ThemeCornerRadius"] = "Corner roundness", ["ThemeWindowTintOpacity"] = "Window opacity", ["BootstrapperStyle"] = "Launcher window style",
            ["BootstrapperIcon"] = "Launcher icon", ["SelectedCustomTheme"] = "Custom launcher theme", ["HotkeyBindings"] = "Hotkeys",
            ["CustomIntegrations"] = "Programs that start with Roblox", ["UseFastFlagManager"] = "Allow PhasmaStrap to manage FastFlags",
            ["RobloxVersionMode"] = "Which Roblox version to use", ["CrosshairActive"] = "Crosshair design", ["CrosshairLibrary"] = "Saved crosshairs",
        };

        private static readonly (string Prefix, string Page)[] Prefixes =
        {
            ("Theme", "Appearance"), ("GlobalBackground", "Appearance"), ("HomepageBackground", "Appearance"), ("AppFont", "Appearance"),
            ("Bootstrapper", "BootstrapperStyle"), ("SelectedCustomTheme", "BootstrapperStyle"),
            ("OverlayHud", "OverlaysHud"), ("OverlayPlace", "OverlaysHud"), ("Crosshair", "OverlaysCrosshair"), ("StreamSafe", "OverlaysStream"),
            ("Notification", "Notifications"), ("InGameResolution", "RenderingResolution"), ("GameChat", "GameChat"), ("Hotkey", "Hotkeys"),
            ("Matchmaker", "Bootstrapper"), ("RobloxPinned", "RobloxVersions"), ("RobloxVersion", "RobloxVersions"), ("RobloxPriority", "RenderingBoost"),
            ("AssetWarp", "AssetWarp"), ("Engine", "AssetEngine"), ("ClassicClient", "ClassicClient"), ("ClassicDownload", "ClassicClient"),
            ("FastFlagPlace", "FastFlagGames"), ("FrameGen", "RenderingFrameRate"), ("LowEnd", "RenderingLowEnd"), ("Party", "Party"),
            ("DeveloperMode", "DeveloperTools"), ("PreferredExternalEditor", "DeveloperTools"), ("UseFastFlagManager", "FastFlags"), ("AntiAliasing", "RenderingFrameRate"),
            ("CrashAnalyzer", "Diagnostics"), ("DebugDisable", "Bootstrapper"), ("ConfirmLaunches", "Bootstrapper"), ("WPFSoftwareRender", "Bootstrapper"),
            ("BackgroundUpdates", "Bootstrapper"), ("RobloxBackgroundApp", "Bootstrapper"), ("RobloxAppTheme", "Bootstrapper"), ("Cleaner", "Bootstrapper"),
            ("AutoRejoin", "Bootstrapper"), ("ShowServer", "Bootstrapper"), ("JoinServerPicker", "Bootstrapper"), ("DisableRobloxCrashHandler", "Bootstrapper"),
            ("RobloxTitle", "Bootstrapper"), ("CycleTitle", "Bootstrapper"), ("UseGameIcon", "Bootstrapper"), ("OptimizeRoblox", "Bootstrapper"),
            ("RobloxEfficiency", "Bootstrapper"), ("ReduceMemory", "Bootstrapper"), ("SelectedCpuPriority", "Bootstrapper"), ("LauncherMemory", "Bootstrapper"),
            ("SettingsWindowOnLaunch", "Bootstrapper"), ("AskAccountOnLaunch", "Bootstrapper"), ("ConfirmWebsite", "Bootstrapper"), ("FullscreenOnLaunch", "Bootstrapper"),
            ("InstantReplay", "CaptureReplay"), ("NetworkingProxy", "Networking"), ("Extension", "Extensions"), ("RPC", "Integrations"), ("CustomIntegrations", "Integrations"),
        };

        private static readonly Dictionary<string, Type?> PageTypes = new();

        public static bool IsInternal(string name) => Internal.Contains(name);

        public static string HeaderOf(string name)
        {
            if (Known.TryGetValue(name, out var known))
                return known.Header;

            if (Nicer.TryGetValue(name, out string? nicer))
                return nicer;

            string words = Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])", " ").ToLowerInvariant();
            return words.Length == 0 ? name : char.ToUpperInvariant(words[0]) + words[1..];
        }

        public static Type? PageOf(string name)
        {
            string page = Known.TryGetValue(name, out var known) ? known.Page : "";

            if (page.Length == 0)
            {
                foreach ((string prefix, string target) in Prefixes)
                {
                    if (name.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        page = target;
                        break;
                    }
                }
            }

            if (page.Length == 0)
                return null;

            if (!PageTypes.TryGetValue(page, out Type? type))
            {
                type = typeof(Pages.SettingsPage).Assembly.GetType($"{typeof(Pages.SettingsPage).Namespace}.{page}Page");

                if (type is not null && !SectionHosts.IsSection(type))
                    type = page == "Bootstrapper" ? typeof(Pages.BehaviourPage) : page == "AssetEngine" ? typeof(Pages.RenderingBoostPage) : type;

                PageTypes[page] = type;
            }

            return type;
        }
    }
}
