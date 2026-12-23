using System.Windows;
using System.Windows.Media;

namespace PhasmaStrap.UI.ViewModels.Settings
{
    public static class InitialsTile
    {
        private static readonly (string From, string To)[] Palette =
        {
            ("#4A5056", "#33383D"),
            ("#3F464C", "#2B3035"),
            ("#565C61", "#3C4146"),
            ("#454B52", "#2F3439"),
        };

        private static readonly Dictionary<string, Brush> Cache = new(StringComparer.OrdinalIgnoreCase);

        public static string Initials(string? name)
        {
            string[] words = (name ?? "")
                .Split(new[] { ' ', '-', '_', '.', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => char.IsLetterOrDigit(w[0]))
                .ToArray();

            if (words.Length == 0)
                return "?";

            if (words.Length > 1)
                return $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}";

            string word = words[0];
            char first = char.ToUpperInvariant(word[0]);

            char second = word.Skip(1).FirstOrDefault(c => char.IsLetter(c) && "aeiouAEIOU".IndexOf(c) < 0);
            if (second == default)
                second = word.Length > 1 ? word[1] : default;

            return second == default ? first.ToString() : $"{first}{char.ToUpperInvariant(second)}";
        }

        public static Brush BrushFor(string? name)
        {
            string key = name ?? "";

            lock (Cache)
            {
                if (Cache.TryGetValue(key, out Brush? cached))
                    return cached;

                int hash = 0;
                foreach (char c in key.ToLowerInvariant())
                    hash = unchecked(hash * 31 + c);

                var (from, to) = Palette[(hash & 0x7FFFFFFF) % Palette.Length];

                var brush = new LinearGradientBrush(
                    (Color)ColorConverter.ConvertFromString(from),
                    (Color)ColorConverter.ConvertFromString(to),
                    new Point(0, 0),
                    new Point(1, 1));
                brush.Freeze();

                Cache[key] = brush;
                return brush;
            }
        }
    }
}
