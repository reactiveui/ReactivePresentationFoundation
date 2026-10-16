using System.Globalization;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Xaml;

var cases = new List<object>();
var serialization = new List<object>();
foreach (var type in new[] { typeof(XamlInternalException), typeof(XamlObjectWriterException), typeof(XamlSchemaException) })
{
    foreach (var culture in new[] { "en-US", "fr-FR", "ar-SA" })
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        cases.Add(new { type = type.FullName, culture, kind = "default", result = Describe(Create(type, 0, null, null), null) });
        foreach (var message in new string?[] { null, "", "error", "'error'\n{0}" })
        {
            foreach (var chained in new[] { false, true })
            {
                foreach (var inner in new Exception?[] { null, new InvalidOperationException("cause") })
                {
                    var value = Create(type, chained ? 2 : 1, message, inner);
                    cases.Add(new { type = type.FullName, culture, kind = "construction", message, chained, hasCause = inner is not null, result = Describe(value, chained ? inner : null) });
                    value.Source = "source.xaml";
                    value.HelpLink = "help";
                    value.Data["key"] = "value";
                    foreach (var line in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
                    {
                        foreach (var position in new[] { -1, 0, 1 })
                        {
                            typeof(XamlException).GetProperty("LineNumber")!.SetValue(value, line);
                            typeof(XamlException).GetProperty("LinePosition")!.SetValue(value, position);
                            cases.Add(new { type = type.FullName, culture, kind = "coordinates", message, chained, line, position, result = Describe(value, chained ? inner : null) });
                        }
                    }
                }
            }
        }
    }
    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
    var sample = Create(type, 2, "error", new InvalidOperationException("cause"));
    typeof(XamlException).GetProperty("LineNumber")!.SetValue(sample, 3);
    typeof(XamlException).GetProperty("LinePosition")!.SetValue(sample, 5);
    sample.Source = "source.xaml";
    sample.HelpLink = "help";
    sample.Data["key"] = "value";
    var info = new SerializationInfo(type, new FormatterConverter());
    sample.GetObjectData(info, default);
    var entries = new List<object>();
    foreach (var entry in info) entries.Add(new { entry.Name, type = entry.ObjectType.FullName, value = entry.Value?.ToString() });
    var ctor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(SerializationInfo), typeof(StreamingContext) }, null)!;
    var restored = Describe((XamlException)ctor.Invoke(new object[] { info, default(StreamingContext) }), sample.InnerException);
    var edges = new List<object>();
    Record("nullOutput", () => sample.GetObjectData(null!, default));
    Record("nullInput", () => _ = ctor.Invoke(new object?[] { null, default(StreamingContext) }));
    foreach (var key in new[] { "Line", "Offset", "Message", "ClassName" })
    {
        var incomplete = new SerializationInfo(type, new FormatterConverter());
        foreach (var entry in info) if (entry.Name != key) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
        Record("missing" + key, () => _ = ctor.Invoke(new object[] { incomplete, default(StreamingContext) }));
    }
    serialization.Add(new { type = type.FullName, entries, restored, edges });
    void Record(string name, Action action)
    {
        try { action(); edges.Add(new { name, success = true }); }
        catch (Exception error)
        {
            while (error is TargetInvocationException && error.InnerException is not null) error = error.InnerException;
            edges.Add(new { name, failure = error.GetType().FullName, error.Message });
        }
    }
}
Console.WriteLine(JsonSerializer.Serialize(new { assembly = typeof(XamlException).Assembly.FullName, cases, serialization }));

static XamlException Create(Type type, int kind, string? message, Exception? inner)
{
    if (type == typeof(XamlInternalException)) return kind switch { 0 => new XamlInternalException(), 1 => new XamlInternalException(message), _ => new XamlInternalException(message, inner) };
    if (type == typeof(XamlObjectWriterException)) return kind switch { 0 => new XamlObjectWriterException(), 1 => new XamlObjectWriterException(message), _ => new XamlObjectWriterException(message, inner) };
    return kind switch { 0 => new XamlSchemaException(), 1 => new XamlSchemaException(message), _ => new XamlSchemaException(message, inner) };
}

static object Describe(XamlException error, Exception? expectedInner) => new
{
    error.Message, error.HResult, error.Source, error.HelpLink, inner = error.InnerException?.Message,
    innerIdentity = ReferenceEquals(error.InnerException, expectedInner), dataCount = error.Data.Count,
    dataValue = error.Data["key"], dataIdentity = ReferenceEquals(error.Data, error.Data), line = error.LineNumber, position = error.LinePosition,
};
