using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media.Converters;

public static class Scenarios
{
    public static string[] Run()
    {
        var rows = new List<string>();
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            foreach (var converter in new BaseIListConverter[] { new CharIListConverter(), new BoolIListConverter(), new DoubleIListConverter(), new UShortIListConverter(), new PointIListConverter() })
            {
                var name = converter.GetType().Name;
                void Record(string scenario, Func<object?> action)
                {
                    try { rows.Add(name + ":" + scenario + "=" + Format(action())); }
                    catch (Exception error) { rows.Add(name + ":" + scenario + "=!" + error.GetType().FullName + "|" + (error is ArgumentException argument ? argument.ParamName : "") + "|" + error.Message); }
                }
                foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(IList), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor) })
                {
                    Record("canfrom:" + type?.Name, () => converter.CanConvertFrom(null, type!));
                    Record("canto:" + type?.Name, () => converter.CanConvertTo(null, type));
                }
                foreach (var cultureName in new[] { "", "fr-FR", "tr-TR" })
                {
                    var culture = CultureInfo.GetCultureInfo(cultureName);
                    foreach (var value in new object?[] { null, 42, "", " \t\u2003", "1", "0 1", "1\t2", "1\t\t2", "1 \t2", "1\t 2", "  1 2", "1  2", "1 ", "1\t", "1\u2003", "1\u20032", "1 \t 2", "1\0", "'1'", "1,5", "-1", "65535", "65536", "2147483648", "true", "NaN", "Infinity", "1e309", "1,2 3,4", "1,2,3", "1;2", "\ud800\0\udfff" })
                        Record("from:" + cultureName + ":" + Escape(value?.ToString()), () => converter.ConvertFrom(null, culture, value!));
                    object valid = converter switch
                    {
                        CharIListConverter => new[] { 'a', '\0', '\ud800', ' ' },
                        BoolIListConverter => new[] { false, true, true },
                        DoubleIListConverter => new[] { 1.5, -2.0, double.NaN, double.PositiveInfinity },
                        UShortIListConverter => new ushort[] { 0, 65535 },
                        _ => new[] { new Point(1.5, 2.5), new Point(-3, 4) },
                    };
                    var elementType = valid.GetType().GetElementType()!;
                    object empty = Array.CreateInstance(elementType, 0);
                    foreach (var value in new object?[] { valid, empty, null, 42, "abc" })
                        foreach (var destination in new Type?[] { typeof(string), typeof(int), typeof(object), null })
                            Record("to:" + cultureName + ":" + (value is Array array ? "array" + array.Length : value?.ToString() ?? "null") + ":" + destination?.Name, () => converter.ConvertTo(null, culture, value, destination!));
                }
                Record("from-null-culture", () => converter.ConvertFrom(null, null, ""));
                Record("to-null-culture", () => converter.ConvertTo(null, null, EmptyFor(converter), typeof(string)));
                foreach (var language in new[] { "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    Record("localized-badtype:" + language, () => converter.ConvertFrom(42));
                    if (converter is not CharIListConverter) Record("localized-empty:" + language, () => converter.ConvertFrom("1  2"));
                }
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            }
            var copied = new CopyOnlyCharacters();
            rows.Add("CharCopyTo=" + new CharIListConverter().ConvertTo(copied, typeof(int)) + ":" + copied.Copied);
        }
        finally { CultureInfo.CurrentCulture = previous; CultureInfo.CurrentUICulture = previousUi; }
        return rows.ToArray();
    }

    private static object EmptyFor(BaseIListConverter converter) => converter switch
    {
        CharIListConverter => Array.Empty<char>(), BoolIListConverter => Array.Empty<bool>(),
        DoubleIListConverter => Array.Empty<double>(), UShortIListConverter => Array.Empty<ushort>(), _ => Array.Empty<Point>(),
    };

    private static string Format(object? value)
    {
        if (value is string text) return Escape(text);
        if (value is IEnumerable sequence) return value.GetType().FullName + "[" + string.Join(";", sequence.Cast<object>().Select(x => x is char c ? ((int)c).ToString("X4", CultureInfo.InvariantCulture) : x is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : x.ToString())) + "]";
        return value?.ToString() ?? "<null>";
    }

    private static string Escape(string? text) => text is null ? "<null>" : string.Concat(text.Select(c => c < ' ' || char.IsSurrogate(c) ? "\\u" + ((int)c).ToString("X4", CultureInfo.InvariantCulture) : c.ToString()));

    private sealed class CopyOnlyCharacters : IList<char>
    {
        public bool Copied { get; private set; }
        public int Count => 2;
        public bool IsReadOnly => true;
        public char this[int index] { get => throw new InvalidOperationException("Indexer must not be used."); set => throw new NotSupportedException(); }
        public void CopyTo(char[] array, int arrayIndex) { Copied = true; array[arrayIndex] = 'o'; array[arrayIndex + 1] = 'k'; }
        public IEnumerator<char> GetEnumerator() => throw new NotSupportedException();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public int IndexOf(char item) => throw new NotSupportedException();
        public void Insert(int index, char item) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
        public void Add(char item) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(char item) => throw new NotSupportedException();
        public bool Remove(char item) => throw new NotSupportedException();
    }
}
