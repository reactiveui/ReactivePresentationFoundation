using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Controls.Ribbon;

public static class Scenarios
{
    public static string Run()
    {
        var converter = new StringCollectionConverter();
        var baseline = new TypeConverter();
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(StringCollection), typeof(InstanceDescriptor) })
        {
            Equal(converter.CanConvertFrom(null, type!), type == typeof(string) || baseline.CanConvertFrom(null, type!));
            Equal(converter.CanConvertTo(null, type), type == typeof(string) || baseline.CanConvertTo(null, type));
        }
        var custom = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        custom.TextInfo.ListSeparator = "|!";
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("en-US"), CultureInfo.GetCultureInfo("fr-FR"), custom })
        {
            char separator = culture?.TextInfo.ListSeparator[0] ?? ',';
            foreach (var text in new[] { "", " \t\r\n", "alpha", $"  alpha{separator} beta{separator}{separator}gamma  ", $"{separator}", $"{separator}x{separator}", "\u2003a\u2003", "a|!b", "a,b;c" })
            {
                var result = (StringCollection?)converter.ConvertFrom(null, culture, text);
                string trimmed = text.Trim();
                if (trimmed.Length == 0) Equal(result, null);
                else
                {
                    string[] expected = trimmed.Split(separator);
                    Equal(result!.Count, expected.Length);
                    for (int i = 0; i < expected.Length; i++) Equal(result[i], expected[i]);
                    Equal(converter.ConvertTo(null, culture, result, typeof(string)), string.Join(separator, expected));
                }
            }
            foreach (var entries in new string?[][] { [], ["a"], [null], ["a", null, " b", ""], ["", ""] })
            {
                var collection = new StringCollection();
                foreach (var entry in entries) collection.Add(entry);
                Equal(converter.ConvertTo(null, culture, collection, typeof(string)), string.Join(separator, entries));
                Equal(Outcome(() => converter.ConvertTo(null, culture, collection, typeof(int))),
                    Outcome(() => baseline.ConvertTo(null, culture, collection, typeof(int))));
            }
        }
        foreach (var value in new object?[] { null, 1, new object(), new StringCollection() })
            Equal(Outcome(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!)),
                Outcome(() => baseline.ConvertFrom(null, CultureInfo.InvariantCulture, value!)));
        foreach (var value in new object[] { 1, "hello", new object() })
        foreach (var destination in new[] { typeof(string), typeof(int), typeof(InstanceDescriptor) })
            Equal(Outcome(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, destination)),
                Outcome(() => baseline.ConvertTo(null, CultureInfo.InvariantCulture, value, destination)));
        Equal(Outcome(() => converter.ConvertTo(null, null, null, null!)), "System.ArgumentNullException:value");
        Equal(Outcome(() => converter.ConvertTo(null, null, null, typeof(string))), "System.ArgumentNullException:value");
        Equal(Outcome(() => converter.ConvertTo(null, null, new StringCollection(), null!)), "System.ArgumentNullException:destinationType");
        var empty = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        empty.TextInfo.ListSeparator = "";
        Equal(converter.ConvertFrom(null, empty, " "), null);
        Equal(Outcome(() => converter.ConvertFrom(null, empty, "x")), "System.IndexOutOfRangeException:");
        Equal(Outcome(() => converter.ConvertTo(null, empty, new StringCollection(), typeof(string))), "System.IndexOutOfRangeException:");
        return "ribbon-string-collection-contract-ok";
    }

    private static object? Outcome(Func<object?> action)
    {
        try { return action(); }
        catch (Exception exception) { return exception.GetType().FullName + ":" + (exception as ArgumentException)?.ParamName; }
    }

    private static void Equal(object? actual, object? expected)
    {
        if (!Equals(actual, expected)) throw new InvalidOperationException($"Expected '{expected}', received '{actual}'.");
    }
}
