using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows.Threading;

AssemblyLoadContext.Default.Resolving += static (context, name) =>
{
    var path = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
var dispatcher = new Dispatcher();
if (args.Length >= 1)
{
    try
    {
        using var context = new FixtureContext();
        var ownerType = context.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "RPF.WindowsBase.dll")).GetType("System.Windows.Threading.Dispatcher", true)!;
        var owner = Activator.CreateInstance(ownerType)!;
        var fixture = context.LoadFromAssemblyPath(Path.GetFullPath(args[0])).GetType("GenuineOperations.CanonicalOperations", true)!;
        if (args.Length == 2 && args[1] == "measure")
        {
            var pump = ownerType.GetMethod("Pump")!.CreateDelegate<Action>(owner);
            Console.WriteLine((string)fixture.GetMethod("Measure")!.Invoke(null, [owner, pump])!);
            return 0;
        }

        var operation = fixture.GetMethod("Queue")!.Invoke(null, [owner]);
        ownerType.GetMethod("Pump")!.Invoke(owner, null);
        var marker = (int)fixture.GetMethod("Check")!.Invoke(null, [operation])!;
        Console.WriteLine(JsonSerializer.Serialize(new { marker }));
        return marker == 31 ? 0 : 1;
    }
    catch (Exception error)
    {
        var actual = error is TargetInvocationException invocation ? invocation.InnerException! : error;
        Console.WriteLine(JsonSerializer.Serialize(new { exception = actual.GetType().FullName, actual.Message }));
        return 2;
    }
}

const int warmup = 20000;
const int iterations = 200000;
Action action = static () => { };
for (var i = 0; i < warmup; i++)
{
    _ = dispatcher.InvokeAsync(action);
    dispatcher.Pump();
}

var allocated = GC.GetAllocatedBytesForCurrentThread();
var started = Stopwatch.GetTimestamp();
for (var i = 0; i < iterations; i++)
{
    _ = dispatcher.InvokeAsync(action);
    dispatcher.Pump();
}

var elapsed = Stopwatch.GetTimestamp() - started;
allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
Console.WriteLine(JsonSerializer.Serialize(new { scenario = "cached-action-queue-and-pump", iterations, allocated, bytesPerOperation = (double)allocated / iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency }));
return 0;

sealed class FixtureContext() : AssemblyLoadContext(true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    public void Dispose() => Unload();
}
