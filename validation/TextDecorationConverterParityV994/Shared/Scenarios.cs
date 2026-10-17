using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;

public static class Scenarios
{
    public static string Run()
    {
        var converter = new TextDecorationCollectionConverter();
        var baseline = new TypeConverter();
        foreach (Type? type in new Type?[] { null, typeof(string), typeof(int), typeof(InstanceDescriptor), typeof(TextDecorationCollection) })
        {
            Equal(converter.CanConvertFrom(null, type!), type == typeof(string));
            Equal(converter.CanConvertTo(null, type), type == typeof(InstanceDescriptor));
        }
        Equal(TextDecorationCollectionConverter.ConvertFromString(null!), null);
        foreach (string text in new[] { "", " \t\r\n", "None", " none ", "\u2003NoNe\u2003" })
            Equal(TextDecorationCollectionConverter.ConvertFromString(text).Count, 0);
        string[] names = ["Overline", "Baseline", "Underline", "Strikethrough"];
        TextDecorationLocation[] locations = [TextDecorationLocation.OverLine, TextDecorationLocation.Baseline, TextDecorationLocation.Underline, TextDecorationLocation.Strikethrough];
        foreach (CultureInfo culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("tr-TR"), CultureInfo.GetCultureInfo("fr-FR") })
        {
            for (int mask = 1; mask < 16; mask++)
            {
                int[] chosen = Enumerable.Range(0, 4).Where(i => (mask & (1 << i)) != 0).Reverse().ToArray();
                string text = " \t" + string.Join(" , \u2003", chosen.Select(i => names[i].ToUpperInvariant())) + " \r\n";
                var result = (TextDecorationCollection)converter.ConvertFrom(null, culture, text)!;
                Equal(result.Count, chosen.Length);
                for (int i = 0; i < chosen.Length; i++) Equal(result[i].Location, locations[chosen[i]]);
                var descriptor = (InstanceDescriptor)converter.ConvertTo(null, culture, result, typeof(InstanceDescriptor))!;
                Equal(descriptor.IsComplete, true);
                Equal(descriptor.MemberInfo, typeof(TextDecorationCollection).GetConstructor([typeof(IEnumerable<TextDecoration>)]));
                Equal(descriptor.Arguments.Cast<object>().Single(), result);
                var copied = (TextDecorationCollection)descriptor.Invoke()!;
                Equal(copied.Count, result.Count);
                for (int i = 0; i < result.Count; i++) Equal(ReferenceEquals(copied[i], result[i]), true);
            }
        }
        foreach (string text in new[] { ",", "Underline,", ",Underline", "Underline,,Baseline", "None,Underline", "Underline,None", "unknown", "Under line", "Underline;Baseline" }.Concat(names.Select(n => n + "," + n.ToLowerInvariant())))
        {
            var error = Throws<ArgumentException>(() => TextDecorationCollectionConverter.ConvertFromString(text));
            Equal(error.ParamName, null);
            Equal(error.Message, $"The requested TextDecorationCollection string is not valid: '{text}'.");
        }
        Throws<NotSupportedException>(() => converter.ConvertFrom(null, null, null!));
        foreach (object input in new object[] { 1, new object(), new TextDecorationCollection() })
        {
            var error = Throws<ArgumentException>(() => converter.ConvertFrom(null, null, input));
            Equal(error.ParamName, "input");
            Equal(error.Message.StartsWith("The object passed to 'ConvertFrom' is not a valid type.", StringComparison.Ordinal), true);
        }
        foreach (object? value in new object?[] { null, 1, "x", new object(), new TextDecorationCollection() })
        foreach (Type? destination in new Type?[] { null, typeof(string), typeof(int), typeof(InstanceDescriptor) })
        {
            if (value is TextDecorationCollection && destination == typeof(InstanceDescriptor)) continue;
            Equal(Outcome(() => converter.ConvertTo(null, null, value, destination!)), Outcome(() => baseline.ConvertTo(null, null, value, destination!)));
        }
        IEnumerable<TextDecoration> iterator = Yield(TextDecorations.Underline[0]);
        var iterableDescriptor = (InstanceDescriptor)converter.ConvertTo(iterator, typeof(InstanceDescriptor))!;
        Equal(((TextDecorationCollection)iterableDescriptor.Invoke()!).Count, 1);
        foreach (int capacity in new[] { int.MinValue, -1, 0, 1, 4, 7 }) Equal(new TextDecorationCollection(capacity).Count, 0);
        Equal(Throws<ArgumentNullException>(() => new TextDecorationCollection(null!)).ParamName, "collection");
        foreach (IEnumerable<TextDecoration> items in new IEnumerable<TextDecoration>[] { Array.Empty<TextDecoration>(), new List<TextDecoration>(), Yield(TextDecorations.Baseline[0]), new[] { TextDecorations.OverLine[0] } })
            Equal(new TextDecorationCollection(items).Count, items.Count());
        foreach (IEnumerable<TextDecoration> items in new IEnumerable<TextDecoration>[] { new TextDecoration[] { null! }, Yield(null!) })
        {
            var error = Throws<ArgumentException>(() => new TextDecorationCollection(items));
            Equal(error.ParamName, null);
            Equal(error.Message, "Cannot add null to the collection.");
        }
        return "text-decoration-contract-ok";
    }
    private static IEnumerable<TextDecoration> Yield(TextDecoration item) { yield return item; }
    private static object? Outcome(Func<object?> action)
    {
        try { return action(); }
        catch (Exception e) { return e.GetType().FullName + ":" + (e as ArgumentException)?.ParamName; }
    }
    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T exception) { return exception; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
    private static void Equal(object? actual, object? expected)
    {
        if (!Equals(actual, expected)) throw new InvalidOperationException($"Expected '{expected}', received '{actual}'.");
    }
}
