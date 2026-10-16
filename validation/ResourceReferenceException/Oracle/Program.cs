using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization;
using System.Text.Json;

if (args.Length == 4 && args[0] == "--compare")
{
    using var official = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var candidate = JsonDocument.Parse(File.ReadAllText(args[2]));
    var selected = new[] { "empty", "observations", "edges" };
    var passed = selected.All(name => official.RootElement.GetProperty(name).GetRawText() == candidate.RootElement.GetProperty(name).GetRawText());
    File.WriteAllText(args[3], JsonSerializer.Serialize(new { passed, scope = "Unchanged public/protected managed exception observations only. FrameworkElement native probe excluded from equivalence; its failure is retained in the official result.", selected, reference = args[1], candidate = args[2] }));
    Environment.ExitCode = passed ? 0 : 1;
    return;
}

var path = Path.GetFullPath(args[0]);
var context = new AssemblyLoadContext("OfficialManagedOracle", true);
context.Resolving += (_, name) => File.Exists(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) ? context.LoadFromAssemblyPath(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) : null;
var assembly = context.LoadFromAssemblyPath(path);
var type = assembly.GetType("System.Windows.ResourceReferenceKeyNotFoundException", true)!;
var observations = new List<object>();
foreach (var message in new string?[] { null, "", "problem", "{0}", "line\nbreak" })
{
    foreach (var key in new object?[] { null, "missing", 42, new InvalidOperationException("key-error"), new object() })
    {
        var error = (Exception)Activator.CreateInstance(type, [message, key])!;
        var info = new SerializationInfo(type, new FormatterConverter());
        error.GetObjectData(info, default);
        var entries = new List<object>();
        foreach (var entry in info) entries.Add(new { entry.Name, type = entry.ObjectType.FullName, value = entry.Value?.ToString(), sameKey = ReferenceEquals(entry.Value, key) });
        var ctor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(SerializationInfo), typeof(StreamingContext)], null)!;
        object restored;
        try { restored = Describe((Exception)ctor.Invoke([info, default(StreamingContext)]), key); } catch (Exception e) { restored = Failure(e); }
        observations.Add(new { message, key = key?.ToString(), result = Describe(error, key), entries, restored });
    }
}
var empty = (Exception)Activator.CreateInstance(type)!;
var edges = new List<object>();
Record("nullOutput", () => empty.GetObjectData(null!, default));
var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(SerializationInfo), typeof(StreamingContext)], null)!;
Record("nullInput", () => _ = constructor.Invoke([null, default(StreamingContext)]));
var complete = new SerializationInfo(type, new FormatterConverter());
empty.GetObjectData(complete, default);
foreach (var missing in new[] { "Key", "ResourceKey", "Message" })
{
    var incomplete = new SerializationInfo(type, new FormatterConverter());
    foreach (var entry in complete) if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
    Record("missing:" + missing, () => _ = constructor.Invoke([incomplete, default(StreamingContext)]));
}
object elementProbe;
try
{
    var elementType = assembly.GetType("System.Windows.FrameworkElement", true)!;
    var element = Activator.CreateInstance(elementType)!;
    elementProbe = elementType.GetMethod("FindResource")!.Invoke(element, ["missing"])!;
}
catch (Exception error) { elementProbe = error.ToString(); }
Console.WriteLine(JsonSerializer.Serialize(new { path, assembly = assembly.FullName, empty = Describe(empty, null), observations, edges, elementProbe }));
void Record(string name, Action action) { try { action(); edges.Add(new { name, success = true }); } catch (Exception e) { edges.Add(new { name, error = Failure(e) }); } }
object Describe(Exception error, object? key) => new { error.Message, error.HResult, inner = error.InnerException?.Message, key = type.GetProperty("Key")!.GetValue(error)?.ToString(), sameKey = ReferenceEquals(type.GetProperty("Key")!.GetValue(error), key) };
static object Failure(Exception error) { while (error is TargetInvocationException && error.InnerException is not null) error = error.InnerException; return new { failure = error.GetType().FullName, error.Message, parameter = (error as ArgumentException)?.ParamName }; }
