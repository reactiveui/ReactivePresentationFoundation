using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

namespace ResourceObserver;
public static class Entry
{
    private const int Warmup = 128;
    private const int Samples = 512;
    private static object?[] _escaped = Array.Empty<object>();
    public static int Run()
    {
        var fixturePath = Required("RPF_RESOURCE_FIXTURE");
        var expectedHash = Required("RPF_RESOURCE_FIXTURE_SHA256");
        var mode = Required("RPF_RESOURCE_MODE");
        var output = Required("RPF_RESOURCE_OUTPUT");
        var actualHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixturePath)));
        if (actualHash != expectedHash) throw new InvalidDataException("Fixture hash mismatch.");
        var context = AssemblyLoadContext.GetLoadContext(typeof(Entry).Assembly) ?? throw new InvalidOperationException("Context missing.");
        var fixture = context.LoadFromAssemblyPath(Path.GetFullPath(fixturePath));
        var calls = fixture.GetType("ResourceProperty.PublicCalls", true)!;
        var setMode = Method(calls, "SetMode").CreateDelegate<Action<string>>();
        setMode("calibration");
        var calibration = Method(calls, "Calibrate").CreateDelegate<Func<object>>()();
        var calibrationJson = JsonSerializer.SerializeToElement(calibration);
        var calibrationValid = calibrationJson.GetProperty("initiallyActive").GetBoolean() && calibrationJson.GetProperty("duplicateRejected").GetBoolean() &&
            calibrationJson.GetProperty("BeginAttempts").GetInt32() == 2 && calibrationJson.GetProperty("Acquired").GetInt32() == 1 &&
            calibrationJson.GetProperty("EndAttempts").GetInt32() == 1 && !calibrationJson.GetProperty("endedActive").GetBoolean();
        setMode(mode);
        object result;
        if (mode.StartsWith("cost-", StringComparison.Ordinal)) result = Cost(calls, mode);
        else if (mode.StartsWith("lifetime-", StringComparison.Ordinal)) result = Lifetime(calls, mode == "lifetime-held");
        else if (mode == "template-late") result = Method(calls, "TemplateLate").CreateDelegate<Func<object>>()();
        else
        {
            var construct = Method(calls, "Construct").CreateDelegate<Func<object>>();
            var snapshot = Method(calls, "Snapshot").CreateDelegate<Func<Exception?, object>>();
            Exception? first = null;
            try { _ = construct(); } catch (Exception error) { first = error; }
            result = snapshot(first);
        }
        var record = new { mode, fixturePath = Path.GetFullPath(fixturePath), fixtureSha256 = actualHash,
            observerPath = typeof(Entry).Assembly.Location, observerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(Entry).Assembly.Location))),
            runtime = Environment.Version.ToString(), thread = Environment.CurrentManagedThreadId, calibrationValid, calibration, result };
        using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, record, new JsonSerializerOptions { WriteIndented = true });
        // Observational BEFORE: no guessed getter/storage/error predicate is represented as a passing feature gate.
        return calibrationValid && Environment.CurrentManagedThreadId == 1 ? 31 : -1;
    }
    private static object Cost(Type calls, string mode)
    {
        var reset = Method(calls, "ResetCounters").CreateDelegate<Action>();
        var counters = Method(calls, "Counters").CreateDelegate<Func<object>>();
        Func<object> create = mode switch
        {
            "cost-owner" => Method(calls, "CreateOwner").CreateDelegate<Func<object>>(),
            "cost-template" => Method(calls, "PrepareFactory").CreateDelegate<Func<Func<object>>>()(),
            "cost-positive" => static () => new byte[4096],
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
        reset();
        _escaped = new object?[Samples];
        for (var index = 0; index < Warmup; index++) _escaped[index] = create();
        reset();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var index = 0; index < Samples; index++) _escaped[index] = create();
        var end = System.Diagnostics.Stopwatch.GetTimestamp();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        var retained = 0;
        foreach (var value in _escaped) if (value is not null) retained++;
        var observedCounters = counters();
        GC.KeepAlive(_escaped);
        return new { warmup = Warmup, samples = Samples, bytes, bytesPerObject = (double)bytes / Samples,
            ticks = end - start, frequency = System.Diagnostics.Stopwatch.Frequency, retained, counters = observedCounters };
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object Lifetime(Type calls, bool held)
    {
        var capture = Method(calls, "Lifetime").CreateDelegate<Func<bool, object[]>>();
        var state = capture(held);
        var weak = (WeakReference)state[2];
        var initiallyAlive = ReadAlive(weak);
        var collections = 0;
        for (; collections < 8; collections++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            if (!ReadAlive(weak)) break;
        }
        var alive = ReadAlive(weak);
        var ownerType = state[0].GetType().FullName;
        var templateType = state[1].GetType().FullName;
        var positiveHeldReference = state[3] is not null;
        GC.KeepAlive(state);
        return new { held, initiallyAlive, aliveAfterCollections = alive, collections = Math.Min(collections + 1, 8),
            positiveHeldReference, ownerType, templateType, ownerAndTemplateKeptAlive = true };
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ReadAlive(WeakReference weak) => weak.IsAlive;
    private static string Required(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException(name);
    private static MethodInfo Method(Type type, string name) => type.GetMethod(name, BindingFlags.Public | BindingFlags.Static) ??
        throw new MissingMethodException(type.FullName, name);
}
