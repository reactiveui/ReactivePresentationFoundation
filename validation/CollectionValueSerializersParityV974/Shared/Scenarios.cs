using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Converters;
using System.Windows.Media.Media3D;
using System.Windows.Media.Media3D.Converters;

public static class Scenarios
{
    public static string[] Run()
    {
        var rows = new List<string>();
        void Record(string name, Func<object?> action, bool diagnostic = false)
        {
            try { rows.Add(name + "=" + (action()?.ToString() ?? "null")); }
            catch (Exception error)
            {
                rows.Add(name + "=!" + error.GetType().FullName);
                if (diagnostic)
                    rows.Add(name + ":diagnostic=" + System.Text.Json.JsonSerializer.Serialize(new
                    {
                        Type = error.GetType().FullName,
                        error.Message,
                        ParamName = (error as ArgumentException)?.ParamName,
                    }));
            }
        }
        var old = CultureInfo.CurrentCulture;
        var oldUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            var cases = new (ValueSerializer Serializer, Type Type, string Valid, Func<string, object> Parse)[]
            {
                (new PointCollectionValueSerializer(), typeof(PointCollection), "1.5,2.5 3,4", s => PointCollection.Parse(s)),
                (new Point3DCollectionValueSerializer(), typeof(Point3DCollection), "1.5,2.5,3.5 4,5,6", s => Point3DCollection.Parse(s)),
                (new Vector3DCollectionValueSerializer(), typeof(Vector3DCollection), "1.5,2.5,3.5 4,5,6", s => Vector3DCollection.Parse(s)),
            };
            foreach (var entry in cases)
            {
                var serializer = entry.Serializer;
                var prefix = entry.Type.Name + ":";
                Record(prefix + "discovery", () => ValueSerializer.GetSerializerFor(entry.Type)?.GetType() == serializer.GetType());
                foreach (string? input in new string?[] { null, "", "  \u2003\t", entry.Valid, "1\u20032\u20033\u20034\u20035\u20036", "1,2,3,4,5,6", ",1,2,3", "1,,2", "1, ,2", "1,2,", "1,2,3,", "1", "1,2", "1,2,3,4", "abc", "1;2", "1e2,2,3,4,5,6", "NaN,Infinity,-Infinity,0,1,2" })
                {
                    var label = input ?? "<null>";
                    Record(prefix + "canfrom:" + label, () => serializer.CanConvertFromString(input!, null!));
                    Record(prefix + "from:" + label, () => serializer.ConvertToString(serializer.ConvertFromString(input!, null!), null!));
                    Record(prefix + "parse:" + label, () => serializer.ConvertToString(entry.Parse(input!), null!));
                }
                var value = (Freezable)serializer.ConvertFromString(entry.Valid, null!);
                foreach (var candidate in new object?[] { null, "wrong", 1, new object(), value })
                {
                    Record(prefix + "canto:" + (candidate?.GetType().Name ?? "null"), () => serializer.CanConvertToString(candidate!, null!));
                    Record(prefix + "to:" + (candidate?.GetType().Name ?? "null"), () => serializer.ConvertToString(candidate!, null!));
                }
                Record(prefix + "mutable", () => serializer.ConvertToString(value, null!));
                Record(prefix + "mutable-thread", () => OnThread(() => serializer.ConvertToString(value, null!)));
                value.Freeze();
                Record(prefix + "frozen", () => serializer.ConvertToString(value, null!));
                Record(prefix + "frozen-thread", () => OnThread(() => serializer.ConvertToString(value, null!)));
                Record(prefix + "empty", () => serializer.ConvertToString(Activator.CreateInstance(entry.Type)!, null!));
                // Restrict exact localized message replay to the collection tokenizer resource scope.
                foreach (var culture in new[] { "", "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    foreach (var input in new[] { ",1,2,3", "1,,2", "1, ,2", "1,2,", "1,2,3,", "1", "1 " })
                    {
                        var label = prefix + "tokenizer:" + culture + ":" + input;
                        Record(label + ":parse", () => entry.Parse(input), diagnostic: true);
                        Record(label + ":from", () => serializer.ConvertFromString(input, null!), diagnostic: true);
                    }
                }
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            }
        }
        finally { CultureInfo.CurrentCulture = old; CultureInfo.CurrentUICulture = oldUi; }
        return rows.ToArray();
    }

    private static string OnThread(Func<string> action)
    {
        string? result = null;
        Exception? error = null;
        var thread = new Thread(() => { try { result = action(); } catch (Exception caught) { error = caught; } });
        thread.Start(); thread.Join();
        if (error is not null) throw error;
        return result!;
    }
}
