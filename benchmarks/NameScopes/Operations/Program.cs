using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 3) throw new ArgumentException("Use <runtime> <genuine-fixture.dll> <case>.");
var runtime = Path.GetFullPath(args[0]);
var context = new AssemblyLoadContext("NameScopeOperations", true);
context.Resolving += (_, name) => File.Exists(Path.Combine(runtime, name.Name + ".dll")) ? context.LoadFromAssemblyPath(Path.Combine(runtime, name.Name + ".dll")) : null;
var fixture = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
try
{
    var useElement = args[2].StartsWith("element-", StringComparison.Ordinal);
    var factory = fixture.GetType("NameScopes.ReferenceFixture.Calls", true)!.GetMethod(useElement ? "CreateElement" : "CreateScope")!.CreateDelegate<Func<object>>();
    var owner = factory();
    var register = owner.GetType().GetMethod("RegisterName")!.CreateDelegate<Action<string, object>>(owner);
    var find = owner.GetType().GetMethod("FindName")!.CreateDelegate<Func<string, object?>>(owner);
    var unregister = owner.GetType().GetMethod("UnregisterName")!.CreateDelegate<Action<string>>(owner);
    var value = new object();
    var coherent = true;
    Action operation;
    if (args[2].EndsWith("read", StringComparison.Ordinal))
    {
        register("Source", value);
        operation = () => coherent &= ReferenceEquals(find("Source"), value);
    }
    else if (args[2].EndsWith("register-remove", StringComparison.Ordinal))
    {
        operation = () => { register("Source", value); coherent &= ReferenceEquals(find("Source"), value); unregister("Source"); coherent &= find("Source") is null; };
    }
    else throw new ArgumentException("Unknown case.");
    for (var index = 0; index < 128; index++) operation();
    var thread = Environment.CurrentManagedThreadId;
    var gen0 = GC.CollectionCount(0);
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    var started = Stopwatch.GetTimestamp();
    for (var index = 0; index < 4096; index++) operation();
    var elapsed = Stopwatch.GetTimestamp() - started;
    allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
    Console.WriteLine(JsonSerializer.Serialize(new { name = args[2], supported = true, iterations = 4096, allocatedBytes = allocated, bytesPerOperation = (double)allocated / 4096, elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, gen0 = GC.CollectionCount(0) - gen0, ownerThread = thread, coherent, observerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Assembly.GetExecutingAssembly().Location))), loaded = context.Assemblies.Select(assembly => new { assembly.FullName, assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))) }) }));
    return coherent ? 0 : 1;
}
catch (Exception error)
{
    while (error is TargetInvocationException { InnerException: { } inner }) error = inner;
    Console.WriteLine(JsonSerializer.Serialize(new { name = args[2], supported = false, errorType = error.GetType().FullName, error.Message }));
    return 2;
}
