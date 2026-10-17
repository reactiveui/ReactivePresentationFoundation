using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

public static class PointCollectionConverterReferenceCalls
{
    public static string Availability() => Capture(true);
    public static string Run() => Capture(false);
    static string Capture(bool availability)
    {
        var rows = new List<object>();
        void Add(string id, Func<object?> action)
        {
            try { rows.Add(new { id, result = Observe(action()), error = (object?)null }); }
            catch (Exception e) { rows.Add(new { id, result = (object?)null, error = Error(e) }); }
        }
        var c = new PointCollectionConverter();
        Add("construct", () => c.GetType().FullName);
        Add("parse", () => c.ConvertFrom(context: null, culture: CultureInfo.InvariantCulture, value: "1,2 3,4"));
        Add("format", () => c.ConvertTo(context: null, culture: CultureInfo.InvariantCulture, value: Points(), destinationType: typeof(string)));
        if (availability) return JsonSerializer.Serialize(rows);
        Add("discovery", () => TypeDescriptor.GetConverter(typeof(PointCollection)).GetType().FullName);
        Type?[] types = [null, typeof(string), typeof(object), typeof(int), typeof(PointCollection), typeof(Point[]), typeof(InstanceDescriptor)];
        CultureInfo?[] cultures = [null, CultureInfo.InvariantCulture, new("en-US"), new("fr-FR"), new("de-DE"), new("ar-SA")];
        var custom = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        custom.NumberFormat.NegativeSign = "~";
        custom.NumberFormat.NumberDecimalSeparator = ":";
        cultures = [.. cultures, custom];
        string?[] inputs = [null, "", " \t\r\n", "1,2", "1.5,-2.75 3,4", "1", "1,2,3", "bad,2", "1e999,2", "NaN,Infinity", ",", "1,,2", "1;2", "~1,2"];
        foreach (var hostile in new[] { false, true })
        {
            ITypeDescriptorContext? context = hostile ? new Hostile() : null;
            foreach (var type in types)
            {
                Add($"can-from/{hostile}/{type}", () => c.CanConvertFrom(context, type!));
                Add($"can-to/{hostile}/{type}", () => c.CanConvertTo(context, type));
            }
            foreach (var culture in cultures)
            {
                foreach (var input in inputs)
                    Add($"from/{hostile}/{culture?.Name}/{input}", () => c.ConvertFrom(context, culture, input!));
                foreach (var type in types)
                foreach (var kind in new[] { "points", "empty", "null", "wrong", "text" })
                    Add($"to/{hostile}/{culture?.Name}/{type}/{kind}", () => c.ConvertTo(context, culture, kind switch { "points" => Points(), "empty" => new PointCollection(), "null" => null, "wrong" => 42, _ => "text" }, type!));
            }
            foreach (var name in new[] { nameof(Text), nameof(Number), nameof(Nothing), nameof(Points), nameof(Fail) })
            foreach (var complete in new[] { false, true })
                Add($"descriptor/{hostile}/{name}/{complete}", () => c.ConvertFrom(context, custom, new InstanceDescriptor(typeof(PointCollectionConverterReferenceCalls).GetMethod(name), Array.Empty<object>(), complete)));
            Add($"wrong-from/{hostile}", () => c.ConvertFrom(context, null, 42));
        }
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new("fr-FR");
            Add("current-culture-format", () => c.ConvertTo(null, null, Points(), typeof(string)));
            Add("current-culture-parse", () => c.ConvertFrom(null, null, "1.5,2.5"));
        }
        finally { CultureInfo.CurrentCulture = previous; }
        return JsonSerializer.Serialize(rows);
    }
    public static PointCollection Points() => new(new[] { new Point(1.5, -2.75), new Point(3, 4) });
    public static string Text() => "1,2";
    public static int Number() => 42;
    public static object? Nothing() => null;
    public static object Fail() => throw new InvalidOperationException("descriptor failure");
    static object? Observe(object? value) => value is PointCollection p ? new { values = p.Select(x => new { X = x.X.ToString("R", CultureInfo.InvariantCulture), Y = x.Y.ToString("R", CultureInfo.InvariantCulture) }).ToArray(), p.Count } : value;
    static object Error(Exception e) => new { type = e.GetType().FullName, e.Message, e.HResult, parameter = (e as ArgumentException)?.ParamName, e.StackTrace, inner = e.InnerException is null ? null : Error(e.InnerException) };
    sealed class Hostile : ITypeDescriptorContext
    {
        public IContainer? Container => throw new InvalidOperationException("context");
        public object? Instance => throw new InvalidOperationException("context");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("context");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("context");
        public void OnComponentChanged() => throw new InvalidOperationException("context");
        public bool OnComponentChanging() => throw new InvalidOperationException("context");
    }
}
