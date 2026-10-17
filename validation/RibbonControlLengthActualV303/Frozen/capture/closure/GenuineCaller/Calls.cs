using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Controls.Ribbon;

public static class RibbonControlLengthReferenceCalls
{
    public static string Availability()
    {
        var rows = new List<object>();
        Add(rows, "default", () => default(RibbonControlLength));
        Add(rows, "auto", () => RibbonControlLength.Auto);
        Add(rows, "pixel", () => new RibbonControlLength(1.5));
        Add(rows, "item", () => new RibbonControlLength(2.5, RibbonControlLengthUnitType.Item));
        Add(rows, "star", () => new RibbonControlLength(1.5, RibbonControlLengthUnitType.Star));
        Add(rows, "converter", () => new RibbonControlLengthConverter().GetType().FullName);
        Add(rows, "parse", () => new RibbonControlLengthConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "2items"));
        Add(rows, "format", () => new RibbonControlLengthConverter().ConvertTo(null, CultureInfo.InvariantCulture, new RibbonControlLength(2.5, RibbonControlLengthUnitType.Star), typeof(string)));
        Add(rows, "descriptor", () => new RibbonControlLengthConverter().ConvertTo(null, CultureInfo.InvariantCulture, RibbonControlLength.Auto, typeof(InstanceDescriptor)));
        return JsonSerializer.Serialize(rows);
    }

    public static string Run()
    {
        var rows = new List<object>();
        Add(rows, "enum", () => Enum.GetValues<RibbonControlLengthUnitType>().Select(x => new { name = x.ToString(), value = (int)x }).ToArray());
        Add(rows, "default", () => default(RibbonControlLength));
        Add(rows, "auto", () => RibbonControlLength.Auto);
        double[] numbers = [0d, -0d, 1d, -1d, 1.5d, -1.5d, double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue,
            int.MaxValue, (double)int.MaxValue + 1, (double)int.MinValue - 1, double.NaN, double.PositiveInfinity, double.NegativeInfinity,
            Math.BitIncrement(1d), Math.BitDecrement(1d), 1d + 1e-14, 1d - 1e-14];
        int[] units = [0, 1, 2, 3, -1, 4, int.MinValue, int.MaxValue];
        foreach (var number in numbers)
        {
            Add(rows, "ctor/pixel/" + Bits(number), () => new RibbonControlLength(number));
            foreach (var unit in units)
                Add(rows, $"ctor/unit/{unit}/{Bits(number)}", () => new RibbonControlLength(number, (RibbonControlLengthUnitType)unit));
        }

        var samples = new List<(string id, RibbonControlLength value)> { ("default", default), ("auto", RibbonControlLength.Auto) };
        foreach (var number in numbers.Where(x => !double.IsNaN(x)))
            foreach (var unit in new[] { RibbonControlLengthUnitType.Auto, RibbonControlLengthUnitType.Pixel, RibbonControlLengthUnitType.Item, RibbonControlLengthUnitType.Star })
                if (unit != RibbonControlLengthUnitType.Star || !double.IsInfinity(number))
                    samples.Add(($"{unit}/{Bits(number)}", new RibbonControlLength(number, unit)));

        foreach (var sample in samples)
        {
            var a = sample.value;
            Add(rows, "properties/" + sample.id, () => a);
            Add(rows, "hash/" + sample.id, () => a.GetHashCode());
            Add(rows, "equals-null/" + sample.id, () => a.Equals(null));
            Add(rows, "equals-double/" + sample.id, () => a.Equals((object)a.Value));
            Add(rows, "equals-string/" + sample.id, () => a.Equals((object)"Auto"));
            Add(rows, "tostring/" + sample.id, () => a.ToString());
            foreach (var other in samples)
            {
                var b = other.value;
                Add(rows, $"equality/{sample.id}/{other.id}", () => new
                {
                    typed = a.Equals(b), boxed = a.Equals((object)b), contract = ((IEquatable<RibbonControlLength>)a).Equals(b),
                    equal = a == b, unequal = a != b, hashEqual = a.GetHashCode() == b.GetHashCode(),
                });
            }
        }

        TypeConverter converter = new RibbonControlLengthConverter();
        Type?[] types = [null, typeof(string), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
            typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(DateTime),
            typeof(object), typeof(InstanceDescriptor), typeof(RibbonControlLength), typeof(RibbonControlLengthUnitType), typeof(int?)];
        foreach (var type in types)
        {
            Add(rows, "can-from/" + (type?.FullName ?? "null"), () => converter.CanConvertFrom(null, type!));
            Add(rows, "can-to/" + (type?.FullName ?? "null"), () => converter.CanConvertTo(null, type));
        }
        Add(rows, "type-descriptor", () => TypeDescriptor.GetConverter(typeof(RibbonControlLength)).GetType().FullName);
        object?[] values = [null, new object(), true, false, '3', DBNull.Value, (byte)3, (sbyte)-3, (short)-3, (ushort)3,
            -3, 3u, -3L, 3UL, 3.5f, 3.5d, 3.5m, -0d, double.NaN, float.NaN, double.PositiveInfinity, double.NegativeInfinity,
            decimal.MaxValue, ulong.MaxValue, DayOfWeek.Wednesday, new DateTime(2000, 1, 1), RibbonControlLength.Auto];
        for (var i = 0; i < values.Length; i++)
        {
            var value = values[i];
            Add(rows, "from-object/" + i, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!));
            foreach (var type in types)
                Add(rows, $"object-to/{i}/{type?.FullName ?? "null"}", () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
        }
        string[] strings = ["", " ", "Auto", "auto", "AUTO", " auto ", "1auto", "NaN", "nan", "Infinity", "-Infinity", "∞", "-∞",
            "0", "-0", "1", "-1", "1.5", "1,5", "1,234.5", "1.234,5", "1e2", "1e309", "1e-400", "1e+", "0x10",
            "*", "1*", "1.0000000000000002*", "0*", "-0*", "-1*", "1.5*", "1,5*", "NaN*", "Infinity*", "-Infinity*", "**", "2 *",
            "px", "1px", "-1px", "1.5PX", " 2 px ", "NaNpx", "Infinitypx", "items", "item", "1item", "1items", "2ITEMS", "2 items", "-0items", "-1items", "1.5items", "1,5items", "NaNitems", "Infinityitems",
            "in", "1in", "2.54cm", "72pt", "-1in", "1.5cm", "1,5cm", "1e308in", "0in", "1 mm", "1dip", "1%", "1;2", "1,2,3", "1\tpx", "1\u00a0items", "1\u202f500px"];
        foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), null })
        {
            var label = culture?.Name ?? "null";
            foreach (var text in strings)
                Add(rows, $"parse/{label}/{text}", () => converter.ConvertFrom(null, culture, text));
            for (var i = 0; i < values.Length; i++)
            {
                var value = values[i];
                Add(rows, $"numeric-culture/{label}/{i}", () => converter.ConvertFrom(null, culture, value!));
            }
            foreach (var sample in samples)
                foreach (var type in new Type?[] { typeof(string), typeof(InstanceDescriptor), typeof(double), null })
                    Add(rows, $"format/{label}/{sample.id}/{type?.FullName ?? "null"}", () => converter.ConvertTo(null, culture, sample.value, type!));
        }
        var previous = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "fr-FR", "de-DE" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                Add(rows, "current-parse/" + culture, () => converter.ConvertFrom(null, null, "1,5items"));
                Add(rows, "current-format/" + culture, () => converter.ConvertTo(null, null, new RibbonControlLength(1.5, RibbonControlLengthUnitType.Item), typeof(string)));
                Add(rows, "current-tostring/" + culture, () => new RibbonControlLength(1.5, RibbonControlLengthUnitType.Item).ToString());
            }
        }
        finally { CultureInfo.CurrentCulture = previous; }
        return JsonSerializer.Serialize(rows);
    }

    static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    static string Bits(double value) => unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16", CultureInfo.InvariantCulture);
    static object? Observe(object? value)
    {
        if (value is RibbonControlLength length)
            return new { type = typeof(RibbonControlLength).FullName, value = N(length.Value), bits = Bits(length.Value), unit = (int)length.RibbonControlLengthUnitType,
                unitName = length.RibbonControlLengthUnitType.ToString(), absolute = length.IsAbsolute, auto = length.IsAuto, star = length.IsStar };
        if (value is InstanceDescriptor descriptor)
            return new { type = typeof(InstanceDescriptor).FullName, member = descriptor.MemberInfo?.ToString(), declaringType = descriptor.MemberInfo?.DeclaringType?.FullName,
                complete = descriptor.IsComplete, arguments = descriptor.Arguments.Cast<object?>().Select(Argument).ToArray(), invocation = Attempt(() => descriptor.Invoke()) };
        if (value is double number) return new { type = typeof(double).FullName, value = N(number), bits = Bits(number) };
        return value;
    }
    static object Argument(object? value) => new { type = value?.GetType().FullName, value = value is double number ? N(number) : Convert.ToString(value, CultureInfo.InvariantCulture), bits = value is double d ? Bits(d) : null };
    static object Diagnostic(Exception exception) => new
    {
        type = exception.GetType().AssemblyQualifiedName, message = exception.Message, hresult = exception.HResult,
        parameter = (exception as ArgumentException)?.ParamName, stack = exception.StackTrace,
        inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
        loaderExceptions = exception is ReflectionTypeLoadException load ? load.LoaderExceptions.Select(e => e is null ? null : Diagnostic(e)).ToArray() : null,
        aggregateExceptions = exception is AggregateException aggregate ? aggregate.InnerExceptions.Select(Diagnostic).ToArray() : null,
    };
    static object Attempt(Func<object?> action)
    {
        try { return new { result = Observe(action()), error = (object?)null }; }
        catch (Exception exception) { return new { result = (object?)null, error = Diagnostic(exception) }; }
    }
    static void Add(List<object> rows, string id, Func<object?> action) => rows.Add(new { id, observation = Attempt(action) });
}
