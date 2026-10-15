using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

if (args.Length > 0 && args[0] == "--metadata")
{
    return AncestryMetadata.Run(args[1..]);
}

if (args.Length == 1 && args[0] == "--allocations")
{
    return ObserveAllocations();
}

if (args.Length != 2 || args[1] is not ("original" or "proposed"))
{
    throw new ArgumentException("Supply the exact Microsoft-WPF-compiled fixture DLL and original/proposed label, or --allocations.");
}

var fixture = Path.GetFullPath(args[0]);
var before = Hash(fixture);
Exception? failure = null;
int? result = null;
try
{
    result = RPF.Wpf.Compatibility.WpfCompatibilityHost.Run(fixture, "WpfApplicationOwner.Entry", "Run");
}
catch (Exception error)
{
    failure = error;
}

var after = Hash(fixture);
var constraintFailure = failure is System.Security.VerificationException &&
    failure.Message.Contains("WpfApplicationOwner.Entry.RequireDispatcherObject", StringComparison.Ordinal) &&
    failure.Message.Contains("System.Windows.Application", StringComparison.Ordinal) &&
    failure.Message.Contains("constraint", StringComparison.OrdinalIgnoreCase);
var passed = before == after && (args[1] == "original" ? constraintFailure : failure is null && result == 23);
Console.WriteLine(JsonSerializer.Serialize(new
{
    label = args[1],
    passed,
    fixture,
    fixtureSha256Before = before,
    fixtureSha256After = after,
    actualReturn = result,
    constraintFailure,
    actualFailureType = failure?.GetType().FullName,
    actualFailure = failure?.ToString(),
    compatibilityRuntime = Loaded(typeof(RPF.Wpf.Compatibility.WpfCompatibilityHost).Assembly),
    dispatcherRuntime = Loaded(typeof(Dispatcher).Assembly),
    loadedAssemblies = AssemblyLoadContext.All.SelectMany(static context => context.Assemblies)
        .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
        .OrderBy(static assembly => assembly.Location, StringComparer.Ordinal).Select(Loaded).ToArray(),
    scope = "Same precompiled Microsoft WPF fixture through the genuine portable loader; no fixture rewriting, synthetic Application, native GUI or WPF runtime execution",
}, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

static int ObserveAllocations()
{
    var owner = Dispatcher.CurrentDispatcher;
    _ = new ResourceDictionary();
    _ = new WindowCollection();
    _ = GC.GetAllocatedBytesForCurrentThread();
    var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
    var application = new Application();
    var constructorBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    var exactCurrent = ReferenceEquals(application, Application.Current);
    var fields = new List<string>();
    for (Type? type = typeof(Application); type is not null; type = type.BaseType)
    {
        var declaringType = type.FullName;
        fields.AddRange(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Where(static field => field.FieldType == typeof(Dispatcher)).Select(field => declaringType + "." + field.Name));
    }

    application.Shutdown();
    GC.KeepAlive(application);
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        scope = "One actual singleton constructor; owner dispatcher and shared resource/collection infrastructure initialized before the interval. Current-thread managed bytes only; no elapsed-time, native-memory, object-size or speed claim.",
        constructorBytes,
        exactCurrent,
        ownerThread = Environment.CurrentManagedThreadId,
        ownerDispatcherPreserved = ReferenceEquals(owner, Dispatcher.CurrentDispatcher),
        dispatcherReferenceFields = fields,
        applicationRuntime = Loaded(typeof(Application).Assembly),
        dispatcherRuntime = Loaded(typeof(Dispatcher).Assembly),
        coreRuntime = Loaded(typeof(RPF.Core.ReactivePropertyStore).Assembly),
    }, new JsonSerializerOptions { WriteIndented = true }));
    return exactCurrent && fields.Count == 1 ? 0 : 1;
}

static object Loaded(Assembly assembly) => new { name = assembly.GetName().FullName, path = assembly.Location,
    loadContext = AssemblyLoadContext.GetLoadContext(assembly)?.GetType().FullName, sha256 = Hash(assembly.Location) };
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
