using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 3) throw new ArgumentException("Use <runtime> <frozen-fixture.dll> <method>.");
var methodName = args[2] switch
{
    "Dictionary" => "Dictionary",
    "Attached" => "Attached",
    "CreateElement" => "CreateElement",
    "CreateScope" => "CreateScope",
    _ => throw new ArgumentException("Unknown fixture method.")
};
var runtime = Path.GetFullPath(args[0]);
var fixturePath = Path.GetFullPath(args[1]);
var context = new AssemblyLoadContext("NameScopePrivate", true);
context.Resolving += (_, name) => File.Exists(Path.Combine(runtime, name.Name + ".dll")) ? context.LoadFromAssemblyPath(Path.Combine(runtime, name.Name + ".dll")) : null;
var before = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixturePath)));
try
{
    var fixture = context.LoadFromAssemblyPath(fixturePath);
    var method = fixture.GetType("NameScopes.ReferenceFixture.Calls", true)!.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)!;
    object? result;
    if (methodName.StartsWith("Create", StringComparison.Ordinal))
    {
        var factory = method.CreateDelegate<Func<object>>();
        for (var index = 0; index < 128; index++) GC.KeepAlive(factory());
        var thread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < 4096; index++) GC.KeepAlive(factory());
        var elapsed = Stopwatch.GetTimestamp() - started;
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        result = new { iterations = 4096, allocatedBytes = allocated, bytesPerOperation = (double)allocated / 4096, elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, gen0 = GC.CollectionCount(0) - gen0, ownerThread = thread };
    }
    else result = method.Invoke(null, null);
    Console.WriteLine(JsonSerializer.Serialize(new { method = methodName, supported = true, result, fixtureSha256 = before, unchanged = before == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixturePath))), loaded = context.Assemblies.Select(assembly => new { assembly.FullName, assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))) }) }));
    return result is int marker && marker != 31 ? 1 : 0;
}
catch (Exception error)
{
    while (error is TargetInvocationException { InnerException: { } inner }) error = inner;
    Console.WriteLine(JsonSerializer.Serialize(new { method = methodName, supported = false, errorType = error.GetType().FullName, error.Message, fixtureSha256 = before }));
    return 2;
}
