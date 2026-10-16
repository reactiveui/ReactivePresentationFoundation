using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization;
using System.Text.Json;

var assembly = new AssemblyLoadContext("ParseOracle", true).LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var type = assembly.GetType("System.Xaml.XamlParseException", true)!;
var cases = new List<object>();
foreach (var culture in new[] { "en-US", "fr-FR", "ar-SA" })
{
    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
    cases.Add(new { culture, kind = "default", result = Describe(Activator.CreateInstance(type)!) });
    foreach (var message in new string?[] { null, "", "parse", "'parse'\n{0}" })
    {
        foreach (var chained in new[] { false, true })
        {
            var value = Activator.CreateInstance(type, chained ? new object?[] { message, new InvalidOperationException("cause") } : new object?[] { message })!;
            cases.Add(new { culture, kind = chained ? "chained" : "message", message, result = Describe(value) });
            foreach (var line in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
            {
                foreach (var position in new[] { -1, 0, 1 })
                {
                    type.GetProperty("LineNumber")!.SetValue(value, line);
                    type.GetProperty("LinePosition")!.SetValue(value, position);
                    cases.Add(new { culture, kind = "inheritedCoordinates", message, chained, line, position, result = Describe(value) });
                }
            }
        }
    }
}
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
var sample = (Exception)Activator.CreateInstance(type, new object?[] { "parse", new InvalidOperationException("cause") })!;
type.GetProperty("LineNumber")!.SetValue(sample, 3);
type.GetProperty("LinePosition")!.SetValue(sample, 5);
var info = new SerializationInfo(type, new FormatterConverter());
sample.GetObjectData(info, default);
var entries = new List<object>();
foreach (var entry in info) entries.Add(new { entry.Name, type = entry.ObjectType.FullName, value = entry.Value?.ToString() });
var ctor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(SerializationInfo), typeof(StreamingContext) }, null)!;
var restored = Describe(ctor.Invoke(new object[] { info, default(StreamingContext) }));
var edges = new List<object>();
Record("nullOutput", () => sample.GetObjectData(null!, default));
Record("nullInput", () => _ = ctor.Invoke(new object?[] { null, default(StreamingContext) }));
foreach (var key in new[] { "Line", "Offset", "Message", "ClassName" })
{
    var incomplete = new SerializationInfo(type, new FormatterConverter());
    foreach (var entry in info) if (entry.Name != key) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
    Record("missing" + key, () => _ = ctor.Invoke(new object[] { incomplete, default(StreamingContext) }));
}
Console.WriteLine(JsonSerializer.Serialize(new { assembly = assembly.FullName, cases, entries, restored, edges }));
object Describe(object value)
{
    var error = (Exception)value;
    return new { error.Message, error.HResult, inner = error.InnerException?.Message, line = type.GetProperty("LineNumber")!.GetValue(value), position = type.GetProperty("LinePosition")!.GetValue(value) };
}
void Record(string name, Action action)
{
    try { action(); edges.Add(new { name, success = true }); }
    catch (Exception error)
    {
        while (error is TargetInvocationException && error.InnerException is not null) error = error.InnerException;
        edges.Add(new { name, failure = error.GetType().FullName, error.Message });
    }
}
