using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

using PhasmaStrap.UI.ViewModels;

using SettingsModel = PhasmaStrap.Models.Persistable.Settings;

namespace PhasmaStrap.UI.Elements.Settings.Workspace
{
    public sealed class SettingChange
    {
        public string Name { get; init; } = "";

        public string Header { get; init; } = "";

        public string Old { get; init; } = "";

        public string New { get; init; } = "";

        public string Summary => $"{Old} to {New}";

        internal string OldJson { get; init; } = "null";
    }

    internal static class SettingsChanges
    {
        private const string LOG_IDENT = "SettingsChanges";

        private static readonly Lazy<string> DefaultJson = new(() => JsonSerializer.Serialize(new SettingsModel()));

        private static readonly Dictionary<string, PropertyInfo> Properties = typeof(SettingsModel)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetMethod is not null && p.SetMethod is not null)
            .ToDictionary(p => p.Name);

        public static List<SettingChange> Diff(string oldJson, string newJson)
        {
            var changes = new List<SettingChange>();

            if (oldJson.Length == 0 || newJson.Length == 0 || oldJson == newJson)
                return changes;

            using JsonDocument before = JsonDocument.Parse(oldJson);
            using JsonDocument after = JsonDocument.Parse(newJson);

            foreach (JsonProperty property in after.RootElement.EnumerateObject())
            {
                if (SettingNames.IsInternal(property.Name))
                    continue;

                string now = property.Value.GetRawText();
                string then = before.RootElement.TryGetProperty(property.Name, out JsonElement old) ? old.GetRawText() : "null";

                if (now == then)
                    continue;

                changes.Add(new SettingChange
                {
                    Name = property.Name,
                    Header = SettingNames.HeaderOf(property.Name),
                    Old = Describe(old, property.Name),
                    New = Describe(property.Value, property.Name),
                    OldJson = then,
                });
            }

            return changes;
        }

        public static List<SettingChange> FromDefault(string currentJson) => Diff(DefaultJson.Value, currentJson);

        public static string DefaultOf(string name) => ValueOf(name, DefaultJson.Value);

        public static string ValueOf(string name, string json)
        {
            if (json.Length == 0)
                return "";

            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty(name, out JsonElement value) ? Describe(value, name) : "";
        }

        private static string Describe(JsonElement value, string name)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.True:
                    return "On";
                case JsonValueKind.False:
                    return "Off";
                case JsonValueKind.Number:
                    if (Properties.TryGetValue(name, out PropertyInfo? property) && property.PropertyType.IsEnum && value.TryGetInt32(out int number))
                        return Enum.GetName(property.PropertyType, number) ?? value.GetRawText();
                    return value.TryGetDouble(out double real) ? real.ToString("0.##", CultureInfo.CurrentCulture) : value.GetRawText();
                case JsonValueKind.String:
                    string text = value.GetString() ?? "";
                    return text.Length == 0 ? "Not set" : text.Length > 36 ? text[..35] + "…" : text;
                case JsonValueKind.Array:
                    int count = value.GetArrayLength();
                    return count == 0 ? "Empty" : count == 1 ? "1 item" : $"{count} items";
                case JsonValueKind.Object:
                    int fields = value.EnumerateObject().Count();
                    return fields == 0 ? "Empty" : "Edited";
                default:
                    return "Not set";
            }
        }

        public static void Restore(IEnumerable<SettingChange> changes, DependencyObject? page)
        {
            List<object> models = page is null ? new() : ModelsIn(page);
            bool look = false;

            foreach (SettingChange change in changes)
            {
                if (!Properties.TryGetValue(change.Name, out PropertyInfo? setting))
                    continue;

                try
                {
                    object? value = JsonSerializer.Deserialize(change.OldJson, setting.PropertyType);
                    Set(setting, value, models);
                    look |= change.Name.StartsWith("Theme", StringComparison.Ordinal)
                        || change.Name.StartsWith("GlobalBackground", StringComparison.Ordinal)
                        || change.Name is "CustomColorThemeEnabled" or "WindowBackdropStyle";
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Could not put {change.Name} back: {(ex.InnerException ?? ex).Message}");
                }
            }

            foreach (object model in models)
                (model as NotifyPropertyChangedViewModel)?.OnPropertyChanged("");

            if (page is not null)
                RefreshBindings(page);

            if (look)
            {
                Base.WpfUiWindow.ApplyThemeToAllOpenWindows();
                Base.WpfUiWindow.RefreshGlobalBackgroundOnAllWindows();
            }
        }

        private static void Set(PropertyInfo setting, object? value, List<object> models)
        {
            foreach (object model in models)
            {
                PropertyInfo? bound = null;
                try
                {
                    bound = model.GetType().GetProperty(setting.Name, BindingFlags.Public | BindingFlags.Instance);
                }
                catch (AmbiguousMatchException)
                {
                }

                if (bound?.GetSetMethod() is null || bound.PropertyType != setting.PropertyType || !Equals(bound.GetValue(model), setting.GetValue(App.Settings.Prop)))
                    continue;

                bound.SetValue(model, value);
                break;
            }

            if (!Equals(setting.GetValue(App.Settings.Prop), value))
                setting.SetValue(App.Settings.Prop, value);
        }

        private static List<object> ModelsIn(DependencyObject root)
        {
            var models = new HashSet<object>(ReferenceEqualityComparer.Instance);

            foreach (DependencyObject element in Tree(root))
            {
                if (element is FrameworkElement { DataContext: NotifyPropertyChangedViewModel model })
                    models.Add(model);
            }

            return models.ToList();
        }

        private static void RefreshBindings(DependencyObject root)
        {
            foreach (DependencyObject element in Tree(root).ToList())
            {
                var expressions = new List<BindingExpressionBase>();
                LocalValueEnumerator values = element.GetLocalValueEnumerator();

                while (values.MoveNext())
                {
                    if (BindingOperations.GetBindingExpressionBase(element, values.Current.Property) is BindingExpressionBase expression)
                        expressions.Add(expression);
                }

                foreach (BindingExpressionBase expression in expressions)
                    expression.UpdateTarget();
            }
        }

        internal static IEnumerable<DependencyObject> Tree(DependencyObject root)
        {
            var pending = new Stack<DependencyObject>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                DependencyObject current = pending.Pop();
                yield return current;

                if (current is not Visual and not System.Windows.Media.Media3D.Visual3D)
                    continue;

                int count = VisualTreeHelper.GetChildrenCount(current);
                for (int i = 0; i < count; i++)
                    pending.Push(VisualTreeHelper.GetChild(current, i));
            }
        }
    }
}
