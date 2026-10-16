using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization;
using System.Text.Json;

var assemblyPath = Path.GetFullPath(args[0]);
var context = new AssemblyLoadContext("XamlExceptionOracle", true);
var assembly = context.LoadFromAssemblyPath(assemblyPath);
var type = assembly.GetType("System.Xaml.XamlException", true)!;
var cases = new List<object>();
foreach (var cultureName in new[] { "en-US", "fr-FR", "ar-SA" })
{
    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
    foreach (var message in new string?[] { null, "", "problem", "problem.", "hello\nthere", "{0}" })
    {
        cases.Add(new { cultureName, kind = "default", result = Describe(Activator.CreateInstance(type)!) });
        cases.Add(new { cultureName, kind = "message", message, result = Describe(Activator.CreateInstance(type, new object?[] { message })!) });
        cases.Add(new { cultureName, kind = "inner", message, result = Describe(Activator.CreateInstance(type, new object?[] { message, new InvalidOperationException("inner") })!) });
        foreach (var line in new[] { -1, 0, 1, 12345 })
        {
            foreach (var position in new[] { -1, 0, 1, 54321 })
            {
                var value = Activator.CreateInstance(type, new object?[] { message, new InvalidOperationException("inner"), line, position })!;
                cases.Add(new { cultureName, kind = "coordinates", message, line, position, result = Describe(value) });
            }
        }
    }
}
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
var sample = (Exception)Activator.CreateInstance(type, new object?[] { "problem", new InvalidOperationException("inner"), 3, 5 })!;
var info = new SerializationInfo(type, new FormatterConverter());
object serialized;
try
{
    sample.GetObjectData(info, new StreamingContext(StreamingContextStates.All));
    var entries = new List<object>();
    foreach (var entry in info) entries.Add(new { entry.Name, type = entry.ObjectType.FullName, value = entry.Value?.ToString() });
    var constructor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(SerializationInfo), typeof(StreamingContext) }, null)!;
    object restored;
    try { restored = Describe(constructor.Invoke(new object?[] { info, new StreamingContext(StreamingContextStates.All) })); }
    catch (Exception error) { restored = Failure(error); }
    serialized = new { entries, restored };
}
catch (Exception error) { serialized = Failure(error); }
var edges = new List<object>();
var ctor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(SerializationInfo), typeof(StreamingContext) }, null)!;
Record("nullSerialization", () => sample.GetObjectData(null!, default));
Record("nullDeserialization", () => _ = ctor.Invoke(new object?[] { null, default(StreamingContext) }));
foreach (var missing in new[] { "Line", "Offset", "Message", "ClassName" })
{
    var copy = new SerializationInfo(type, new FormatterConverter());
    foreach (var entry in info) if (entry.Name != missing) copy.AddValue(entry.Name, entry.Value, entry.ObjectType);
    Record("missing" + missing, () => _ = ctor.Invoke(new object?[] { copy, default(StreamingContext) }));
}
var mutable = Activator.CreateInstance(type, new object?[] { "problem" })!;
var stages = new List<object>();
stages.Add(Describe(mutable));
type.GetProperty("LineNumber")!.SetValue(mutable, 7);
stages.Add(Describe(mutable));
type.GetProperty("LinePosition")!.SetValue(mutable, 9);
stages.Add(Describe(mutable));
type.GetProperty("LineNumber")!.SetValue(mutable, 0);
stages.Add(Describe(mutable));
var customCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
customCulture.NumberFormat.NegativeSign = "minus";
CultureInfo.CurrentCulture = customCulture;
var custom = Describe(Activator.CreateInstance(type, new object?[] { "problem", null, -1, -2 })!);
void Record(string name, Action action)
{
    try { action(); edges.Add(new { name, success = true }); } catch (Exception error) { edges.Add(new { name, result = Failure(error) }); }
}
Console.WriteLine(JsonSerializer.Serialize(new { assembly = assembly.FullName, cases, serialized, edges, stages, custom }, new JsonSerializerOptions { WriteIndented = false }));
object Describe(object value)
{
    var error = (Exception)value;
    return new { error.Message, error.HResult, inner = error.InnerException?.Message, line = type.GetProperty("LineNumber")!.GetValue(value), position = type.GetProperty("LinePosition")!.GetValue(value) };
}
static object Failure(Exception error)
{
    while (error is TargetInvocationException && error.InnerException is not null) error = error.InnerException;
    return new { failure = error.GetType().FullName, error.Message };
}
