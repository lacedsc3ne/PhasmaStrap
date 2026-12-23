namespace PhasmaStrap.UI.Elements.Settings.Workspace
{
    internal sealed class WorkspaceState
    {
        public List<string> Pins { get; set; } = new();

        public bool LiveViewHidden { get; set; }

        public bool PageListOnRight { get; set; }

        public bool SaveAsIGo { get; set; }

        private static WorkspaceState? _current;

        public static event EventHandler? Changed;

        private static string FilePath => Path.Combine(Paths.Base, "Workspace.json");

        public static WorkspaceState Current => _current ??= Load();

        private static WorkspaceState Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonSerializer.Deserialize<WorkspaceState>(File.ReadAllText(FilePath)) ?? new();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("WorkspaceState", $"Could not read the window layout: {ex.Message}");
            }

            return new();
        }

        public static void Save()
        {
            try
            {
                string temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(Current));
                File.Move(temporary, FilePath, true);
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("WorkspaceState", $"Could not save the window layout: {ex.Message}");
            }

            Changed?.Invoke(null, EventArgs.Empty);
        }

        public static bool IsPinned(string key) => Current.Pins.Contains(key);

        public static void TogglePin(string key)
        {
            if (!Current.Pins.Remove(key))
                Current.Pins.Add(key);

            Save();
        }
    }
}
