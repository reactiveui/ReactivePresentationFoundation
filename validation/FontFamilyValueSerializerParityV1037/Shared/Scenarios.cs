using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;

public static class Scenarios
{
    public static string[] Run()
    {
        var rows = new List<string>();
        void Record(string name, Func<object?> action)
        {
            try { rows.Add(name + "=" + (action()?.ToString() ?? "<null>")); }
            catch (Exception error)
            {
                rows.Add(name + "=!" + error.GetType().FullName + ":" + (error as ArgumentException)?.ParamName + ":" + error.Message);
            }
        }

        var serializer = new FontFamilyValueSerializer();
        Record("discovery", () => ValueSerializer.GetSerializerFor(typeof(FontFamily))?.GetType() == typeof(FontFamilyValueSerializer));
        var old = CultureInfo.CurrentCulture;
        var oldUi = CultureInfo.CurrentUICulture;
        try
        {
            // Keep exception resource language stable; exercise conversion cultures separately.
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            foreach (var culture in new[] { "", "en-US", "fr-FR", "tr-TR", "ja-JP" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                foreach (var input in new string?[] { null, "", " ", "\t\r\n", "Arial", "  Arial  ", "Arial, Times New Roman", "A,,B", "日本語 字体", "İıßé😀", "./fonts/#Family%20Name", "#", "\0" })
                {
                    var key = culture + ":" + System.Text.Json.JsonSerializer.Serialize(input);
                    Record(key + ":canfrom", () => serializer.CanConvertFromString(input!, null!));
                    Record(key + ":from", () => ((FontFamily)serializer.ConvertFromString(input!, null!)).Source);
                    Record(key + ":ctor", () => new FontFamily(input!).Source);
                    if (input is null) continue;
                    var family = new FontFamily(input);
                    Record(key + ":canto", () => serializer.CanConvertToString(family, null!));
                    Record(key + ":to", () => serializer.ConvertToString(family, null!));
                }
            }
            foreach (var value in new object?[] { null, "Arial", 42, new object(), new DerivedFamily("Derived") })
            {
                var key = "value:" + (value?.GetType().Name ?? "null");
                Record(key + ":canto", () => serializer.CanConvertToString(value!, null!));
                Record(key + ":to", () => serializer.ConvertToString(value!, null!));
            }
            var context = new RejectingContext();
            Record("context:canfrom", () => serializer.CanConvertFromString("Arial", context));
            Record("context:from", () => ((FontFamily)serializer.ConvertFromString("Arial", context)).Source);
            Record("context:canto", () => serializer.CanConvertToString(new FontFamily("Arial"), context));
            Record("context:to", () => serializer.ConvertToString(new FontFamily("Arial"), context));
            Record("base:type-references", () => serializer.TypeReferences(new FontFamily("Arial"), context).Cast<object>().Count());
        }
        finally { CultureInfo.CurrentCulture = old; CultureInfo.CurrentUICulture = oldUi; }
        return rows.ToArray();
    }

    private sealed class DerivedFamily(string name) : FontFamily(name);
    private sealed class RejectingContext : IValueSerializerContext
    {
        public System.ComponentModel.IContainer? Container => throw new InvalidOperationException("Context was accessed");
        public object Instance => throw new InvalidOperationException("Context was accessed");
        public System.ComponentModel.PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Context was accessed");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Context was accessed");
        public bool OnComponentChanging() => throw new InvalidOperationException("Context was accessed");
        public void OnComponentChanged() => throw new InvalidOperationException("Context was accessed");
        public ValueSerializer? GetValueSerializerFor(Type type) => throw new InvalidOperationException("Context was accessed");
        public ValueSerializer? GetValueSerializerFor(System.ComponentModel.PropertyDescriptor descriptor) => throw new InvalidOperationException("Context was accessed");
    }
}
