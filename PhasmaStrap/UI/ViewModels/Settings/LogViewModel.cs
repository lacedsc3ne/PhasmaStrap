using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

namespace PhasmaStrap.UI.ViewModels.Settings
{
    public sealed class LogSource
    {
        public string Name { get; init; } = "";

        public string? Path { get; init; }

        public override string ToString() => Name;
    }

    public sealed class LogProblem
    {
        public string Title { get; init; } = "";

        public string Advice { get; init; } = "";

        public string Where { get; init; } = "";

        public bool IsError { get; init; }

        public string Raw { get; init; } = "";

        public string Part { get; init; } = "";
    }

    public class LogViewModel : NotifyPropertyChangedViewModel
    {
        private const string LOG_IDENT = "LogViewModel";
        private const string AllParts = "All parts";
        private const int MaxChars = 600_000;
        private const int MaxRows = 6000;
        private const int MaxProblems = 6;

        private static readonly (Regex Match, string Title, string Advice)[] Known =
        {
            (new(@"no such host|name resolution|could not be resolved|unreachable|SocketException", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Could not reach the internet", "Check your connection, VPN or DNS. PhasmaStrap tries again the next time you launch."),
            (new(@"timed? ?out|TaskCanceled|OperationCanceled", RegexOptions.IgnoreCase | RegexOptions.Compiled), "A server took too long to answer", "Usually passes by itself. Try again in a minute."),
            (new(@"\b(401|403)\b|unauthori[sz]ed\b(?!Access)|forbidden", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Roblox refused a request", "Your Roblox sign-in may have run out. Open Accounts and sign in again."),
            (new(@"\b429\b|too many requests|rate limit", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Too many requests in a short time", "Roblox slows you down for a bit. Wait a few minutes."),
            (new(@"\b(500|502|503|504)\b", RegexOptions.Compiled), "A Roblox service had a problem", "Nothing to fix on your side. Check status.roblox.com if it keeps happening."),
            (new(@"being used by another process|sharing violation|0x80070020", RegexOptions.IgnoreCase | RegexOptions.Compiled), "A file was in use", "Close Roblox and any program that opened the file, then try again."),
            (new(@"UnauthorizedAccess|access to the path|access is denied|0x80070005", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Windows blocked access to a file", "Check that the folder is not read-only and that your antivirus allows PhasmaStrap."),
            (new(@"not enough space|disk full|0x80070070", RegexOptions.IgnoreCase | RegexOptions.Compiled), "The disk is full", "Free some space, then launch again."),
            (new(@"JsonException|invalid start of a value|is an invalid", RegexOptions.IgnoreCase | RegexOptions.Compiled), "A settings file could not be read", "Restore a backup from Account and backup if settings look wrong."),
            (new(@"FileNotFound|DirectoryNotFound|could not find (?:a part of|file)", RegexOptions.IgnoreCase | RegexOptions.Compiled), "A file is missing", "Launch Roblox once so PhasmaStrap can put it back."),
        };

        private readonly List<LogRow> _all = new();
        private int _loadId;

        public ObservableCollection<LogSource> Sources { get; } = new();

        public ObservableCollection<string> Parts { get; } = new() { AllParts };

        public IReadOnlyList<LogRow> Rows { get; private set; } = Array.Empty<LogRow>();

        public IReadOnlyList<LogProblem> Problems { get; private set; } = Array.Empty<LogProblem>();

        public Visibility ProblemsVisibility => Problems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility EmptyVisibility => Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        public string EmptyText => _all.Count == 0 ? "This log is empty." : "No lines match. Clear the search or pick All.";

        public string CountText { get; private set; } = "";

        public string ErrorsLabel { get; private set; } = "Errors";

        public string WarningsLabel { get; private set; } = "Warnings";

        public string Status { get; private set; } = "";

        private LogSource? _source;
        public LogSource? Source
        {
            get => _source;
            set
            {
                if (value is null || ReferenceEquals(_source, value))
                    return;

                _source = value;
                OnPropertyChanged(nameof(Source));
                _ = LoadAsync();
            }
        }

        private string _part = AllParts;
        public string Part
        {
            get => _part;
            set
            {
                if (value is null || _part == value)
                    return;

                _part = value;
                OnPropertyChanged(nameof(Part));
                ApplyFilter();
            }
        }

        private string _search = "";
        public string Search
        {
            get => _search;
            set
            {
                _search = value ?? "";
                OnPropertyChanged(nameof(Search));
                ApplyFilter();
            }
        }

        private string _level = "all";
        public bool ShowAll { get => _level == "all"; set => SetLevel("all", value); }
        public bool ShowErrors { get => _level == "errors"; set => SetLevel("errors", value); }
        public bool ShowWarnings { get => _level == "warnings"; set => SetLevel("warnings", value); }

        public ICommand RefreshCommand => new RelayCommand(Reload);
        public ICommand CopyCommand => new RelayCommand(Copy);
        public ICommand CopyProblemCommand => new RelayCommand<LogProblem>(problem => CopyText(problem?.Raw, "Copied the error."));
        public ICommand ShowProblemCommand => new RelayCommand<LogProblem>(ShowProblem);
        public ICommand OpenFolderCommand => new RelayCommand(OpenFolder);
        public ICommand ClearProblemsCommand => new RelayCommand(() => App.Logger.ClearProblems());

        private void SetLevel(string level, bool on)
        {
            if (!on || _level == level)
                return;

            _level = level;
            OnPropertyChanged(nameof(ShowAll));
            OnPropertyChanged(nameof(ShowErrors));
            OnPropertyChanged(nameof(ShowWarnings));
            ApplyFilter();
        }

        public void Reload()
        {
            string? keep = _source?.Path;
            bool hadSource = _source is not null;

            Sources.Clear();
            Sources.Add(new LogSource { Name = "PhasmaStrap, this session" });

            try
            {
                if (Directory.Exists(Paths.RobloxLogs))
                {
                    foreach (FileInfo file in new DirectoryInfo(Paths.RobloxLogs).GetFiles("*.log").OrderByDescending(f => f.LastWriteTimeUtc).Take(3))
                        Sources.Add(new LogSource { Name = $"Roblox, {file.LastWriteTime:d MMM HH:mm}", Path = file.FullName });
                }

                if (Directory.Exists(Paths.Logs))
                {
                    foreach (FileInfo file in new DirectoryInfo(Paths.Logs).GetFiles("*.log").OrderByDescending(f => f.LastWriteTimeUtc)
                        .Where(f => !string.Equals(f.FullName, App.Logger.FileLocation, StringComparison.OrdinalIgnoreCase)).Take(8))
                        Sources.Add(new LogSource { Name = $"PhasmaStrap, {file.LastWriteTime:d MMM HH:mm}", Path = file.FullName });
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Listing the logs did not work: {ex.Message}");
            }

            _source = (hadSource ? Sources.FirstOrDefault(s => s.Path == keep) : null) ?? Sources[0];
            OnPropertyChanged(nameof(Source));
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            int id = ++_loadId;
            string? path = _source?.Path;

            try
            {
                List<LogRow> rows = await Task.Run(() => Read(path));
                if (id != _loadId)
                    return;

                _all.Clear();
                _all.AddRange(rows);
                Status = "";
            }
            catch (Exception ex)
            {
                if (id != _loadId)
                    return;

                _all.Clear();
                Status = "Could not read this log: " + ex.Message;
            }

            foreach (string part in Parts.Skip(1).ToList())
                Parts.Remove(part);

            foreach (string part in _all.Select(r => r.Source).Where(s => s.Length > 0).Distinct().OrderBy(s => s, StringComparer.OrdinalIgnoreCase))
                Parts.Add(part);

            _part = AllParts;

            Problems = FindProblems();
            int errors = _all.Count(r => r.Level == LogRowLevel.Error), warnings = _all.Count(r => r.Level == LogRowLevel.Warning);
            ErrorsLabel = errors == 0 ? "Errors" : $"Errors ({errors})";
            WarningsLabel = warnings == 0 ? "Warnings" : $"Warnings ({warnings})";

            foreach (string name in new[] { nameof(Part), nameof(Problems), nameof(ProblemsVisibility), nameof(ErrorsLabel), nameof(WarningsLabel), nameof(Status) })
                OnPropertyChanged(name);

            ApplyFilter();
        }

        private static List<LogRow> Read(string? path)
        {
            string text;

            if (path is null)
            {
                text = App.Logger.AsDocument;
            }
            else
            {
                using FileStream stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                long start = Math.Max(0, stream.Length - MaxChars);
                stream.Seek(start, SeekOrigin.Begin);
                using var reader = new StreamReader(stream);
                if (start > 0)
                    reader.ReadLine();
                text = reader.ReadToEnd();
            }

            string[] lines = text.Split('\n');
            var rows = new List<LogRow>(Math.Min(lines.Length, MaxRows));

            foreach (string line in lines.Skip(Math.Max(0, lines.Length - MaxRows)))
            {
                if (!string.IsNullOrWhiteSpace(line))
                    rows.Add(LogLines.Parse(line));
            }

            return rows;
        }

        private List<LogProblem> FindProblems()
        {
            var problems = new List<LogProblem>();

            foreach (var group in _all.Where(r => r.Level == LogRowLevel.Error)
                .GroupBy(r => (r.Source, Title: TitleOf(r.Message)))
                .OrderByDescending(g => g.Last().Time, StringComparer.Ordinal)
                .Take(MaxProblems))
            {
                LogRow last = group.Last();
                var known = Known.FirstOrDefault(k => k.Match.IsMatch(last.Message));
                int count = group.Count();
                string times = count == 1 ? "once" : $"{count} times";

                problems.Add(new LogProblem
                {
                    Title = group.Key.Title,
                    Advice = known.Advice ?? Shorten(last.Message, 180),
                    Where = (last.Source.Length > 0 ? last.Source + ", " : "") + times + (last.Time.Length > 0 ? ", last at " + last.Time : ""),
                    IsError = true,
                    Raw = $"{last.Time} [{last.Source}] {last.Message}",
                    Part = last.Source,
                });
            }

            return problems;
        }

        private static string TitleOf(string message)
        {
            var known = Known.FirstOrDefault(k => k.Match.IsMatch(message));
            if (known.Title is not null)
                return known.Title;

            string text = Regex.Replace(message, @"^\(0x[0-9A-Fa-f]{8}\)\s*", "");
            text = Regex.Replace(text, @"^(?:[A-Za-z_]\w*\.)+(\w+Exception):\s*", "");
            return Shorten(text, 90);
        }

        private static string Shorten(string text, int length) => text.Length > length ? text[..(length - 1)].TrimEnd() + "…" : text;

        private void ApplyFilter()
        {
            string query = _search.Trim();

            Rows = _all.Where(row =>
                (_level == "all" || (_level == "errors" ? row.Level == LogRowLevel.Error : row.Level == LogRowLevel.Warning))
                && (_part == AllParts || row.Source == _part)
                && (query.Length == 0 || row.Message.Contains(query, StringComparison.OrdinalIgnoreCase) || row.Source.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .Reverse()
                .ToList();

            CountText = Rows.Count == _all.Count ? $"{Rows.Count:N0} lines, newest first" : $"{Rows.Count:N0} of {_all.Count:N0} lines";
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(CountText));
            OnPropertyChanged(nameof(EmptyVisibility));
            OnPropertyChanged(nameof(EmptyText));
        }

        private void ShowProblem(LogProblem? problem)
        {
            if (problem is null)
                return;

            Search = "";
            if (Parts.Contains(problem.Part))
                Part = problem.Part;
            ShowErrors = true;
        }

        private void Copy() => CopyText(string.Join(Environment.NewLine, Rows.Reverse().Select(r => $"{r.Time} [{r.Source}] {r.Message}")), $"Copied {Rows.Count:N0} lines.");

        private void CopyText(string? text, string done)
        {
            if (string.IsNullOrEmpty(text))
                return;

            try
            {
                Clipboard.SetDataObject(text, true);
                Status = done;
            }
            catch (Exception ex)
            {
                Status = "The clipboard is busy. Try again.";
                App.Logger.WriteLine(LOG_IDENT, $"Copying did not work: {ex.Message}");
            }

            OnPropertyChanged(nameof(Status));
        }

        private void OpenFolder()
        {
            string? folder = _source?.Path is string path ? Path.GetDirectoryName(path) : Paths.Logs;
            if (folder is not null && Directory.Exists(folder))
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }
    }
}
