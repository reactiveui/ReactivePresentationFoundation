using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;

const int warmup = 20000;
const int iterations = 200000;
var product = typeof(DispatcherOperation).Assembly.Location;
var mode = args[0];
if (mode == "shape")
{
    var types = new List<Type> { typeof(DispatcherOperation), typeof(DispatcherOperation<int>) };
    var legacy = typeof(DispatcherOperation).Assembly.GetType("System.Windows.Threading.DispatcherDelegateOperation");
    if (legacy is not null) types.Add(legacy);
    var records = new List<object>();
    foreach (var type in types)
    {
        for (var i = 0; i < warmup; i++) GC.KeepAlive(RuntimeHelpers.GetUninitializedObject(type));
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++) GC.KeepAlive(RuntimeHelpers.GetUninitializedObject(type));
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        var property = type.GetProperty("Result", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        records.Add(new
        {
            type = type.FullName,
            allocationKind = "uninitialized-managed-instance-only",
            bytesPerInstance = (double)allocated / iterations,
            declaredFields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .OrderBy(static field => field.Name, StringComparer.Ordinal)
                .Select(static field => new { field.Name, type = field.FieldType.FullName, field.IsInitOnly }).ToArray(),
            result = property is null ? null : new
            {
                returnType = property.PropertyType.FullName,
                nullability = new NullabilityInfoContext().Create(property).ReadState.ToString(),
                virtualGetter = property.GetMethod!.IsVirtual,
                propertyAttributes = property.GetCustomAttributesData().Select(static attribute => attribute.ToString()).ToArray(),
                getterAttributes = property.GetMethod.GetCustomAttributesData().Select(static attribute => attribute.ToString()).ToArray(),
                returnAttributes = property.GetMethod.ReturnParameter.GetCustomAttributesData().Select(static attribute => attribute.ToString()).ToArray(),
            },
        });
    }

    Console.WriteLine(JsonSerializer.Serialize(new { product, sha256 = Hash(product), pointerBytes = IntPtr.Size, records }));
    return 0;
}

var dispatcher = new Dispatcher();
if (mode == "getter")
{
    var method = typeof(DispatcherOperation).GetProperty("Result", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)?.GetMethod;
    if (method is null)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { product, sha256 = Hash(product), available = false }));
        return 3;
    }

    var getter = method.CreateDelegate<Func<DispatcherOperation, object?>>();
    DispatcherOperation operation = dispatcher.InvokeAsync(static () => 42);
    dispatcher.Pump();
    var original = getter(operation);
    for (var i = 0; i < warmup; i++) _ = getter(operation);
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    var started = Stopwatch.GetTimestamp();
    var stableIdentity = true;
    for (var i = 0; i < iterations; i++) stableIdentity &= ReferenceEquals(original, getter(operation));
    var elapsedTicks = Stopwatch.GetTimestamp() - started;
    allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
    Console.WriteLine(JsonSerializer.Serialize(new { product, sha256 = Hash(product), available = true, iterations, bytesPerRead = (double)allocated / iterations, stableIdentity, value = original, elapsedTicks, frequency = Stopwatch.Frequency }));
    return stableIdentity && original is 42 && allocated == 0 ? 0 : 1;
}

if (mode == "legacy")
{
    var payload = new object();
    Func<object> callback = () => payload;
    for (var i = 0; i < warmup; i++)
    {
        _ = dispatcher.BeginInvoke((Delegate)callback);
        dispatcher.Pump();
    }

    var allocated = GC.GetAllocatedBytesForCurrentThread();
    var started = Stopwatch.GetTimestamp();
    for (var i = 0; i < iterations; i++)
    {
        _ = dispatcher.BeginInvoke((Delegate)callback);
        dispatcher.Pump();
    }

    var elapsedTicks = Stopwatch.GetTimestamp() - started;
    allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
    Console.WriteLine(JsonSerializer.Serialize(new { product, sha256 = Hash(product), scenario = "cached-legacy-delegate-queue-and-pump", iterations, bytesPerOperation = (double)allocated / iterations, elapsedTicks, frequency = Stopwatch.Frequency }));
    GC.KeepAlive(payload);
    return 0;
}

throw new ArgumentException("Unknown observer mode.");

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
