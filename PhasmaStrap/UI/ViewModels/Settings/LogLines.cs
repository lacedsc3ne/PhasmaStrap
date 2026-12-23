using System.Windows.Media;

namespace PhasmaStrap.UI.ViewModels.Settings
{
    internal static class LogLines
    {
        private static readonly Regex Line = new(
            @"^(?<time>\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2})(?:\.\d+)?Z(?:,\S*)?\s+\[(?<source>[^\]]+)\]\s?(?<message>.*)$",
            RegexOptions.Compiled);

        private static readonly Regex NotAProblem = new(
            @"\bERROR_SUCCESS\b|\b(?:not|no|0|zero|without|never)\s+(?:a\s+|an\s+|any\s+)?(?:crash(?:es|ed)?|errors?|fail(?:ed|ures?)|exceptions?|warnings?)\b|\b(?:errors?|failures?|warnings?|crashes)\s*[:=]\s*0\b|\bcrash(?:pad|[ _-]?(?:handler|report(?:er|ing)?|analy[sz]er))\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex ErrorWord = new(
            @"\b(?:\w*exception|errors?|failed|failure|fatal|crash(?:ed)?|unhandled)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex WarningWord = new(
            @"\b(?:warn(?:ing)?|could not|couldn't|cannot|can't|timed out|timeout|retry(?:ing)?|not found|denied|skipped)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex StackFrame = new(@"^\s*(?:at\s+\S+[(.]|---|-->)", RegexOptions.Compiled);

        private static Brush Theme(string key, string fallback) =>
            System.Windows.Application.Current?.TryFindResource(key) as Brush ?? Frozen(fallback);

        private static Brush Frozen(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        public static LogRow Parse(string line)
        {
            string trimmed = line.TrimEnd();

            if (trimmed.StartsWith("===", StringComparison.Ordinal))
            {
                return new LogRow
                {
                    Message = trimmed.Trim('=', ' '),
                    Level = LogRowLevel.Header,
                    SourceBrush = Theme("TextFillColorPrimaryBrush", "#F1F3F4"),
                };
            }

            Match match = Line.Match(trimmed);

            if (!match.Success)
            {
                LogRowLevel plainLevel = LevelOf("", trimmed);
                return new LogRow
                {
                    Message = trimmed,
                    Level = plainLevel,
                    SourceBrush = BrushFor(plainLevel),
                };
            }

            string time = match.Groups["time"].Value;
            if (DateTime.TryParse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime utc))
                time = utc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);

            string source = ShortSource(match.Groups["source"].Value);
            string message = match.Groups["message"].Value;
            LogRowLevel level = LevelOf(match.Groups["source"].Value, message);

            return new LogRow
            {
                Time = time,
                Source = source,
                Message = message,
                Level = level,
                SourceBrush = BrushFor(level),
            };
        }

        private static string ShortSource(string source)
        {
            string[] parts = source.Split("::", StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                return source;

            if (parts.Length > 1 && parts[0].EndsWith("Log", StringComparison.Ordinal))
                return parts[1];

            return parts[0];
        }

        private static LogRowLevel LevelOf(string source, string message)
        {
            if (source.Contains("Error", StringComparison.OrdinalIgnoreCase))
                return LogRowLevel.Error;

            if (source.Contains("Warn", StringComparison.OrdinalIgnoreCase))
                return LogRowLevel.Warning;

            if (StackFrame.IsMatch(message))
                return LogRowLevel.Info;

            string text = NotAProblem.Replace(message, "");

            if (ErrorWord.IsMatch(text))
                return LogRowLevel.Error;

            if (WarningWord.IsMatch(text))
                return LogRowLevel.Warning;

            return LogRowLevel.Info;
        }

        private static Brush BrushFor(LogRowLevel level)
        {
            return level switch
            {
                LogRowLevel.Error => Theme("PhasmaBadBrush", "#F09A90"),
                LogRowLevel.Warning => Theme("PhasmaWarnBrush", "#E3BD78"),
                _ => Theme("TextFillColorSecondaryBrush", "#C5CACE"),
            };
        }
    }
}
