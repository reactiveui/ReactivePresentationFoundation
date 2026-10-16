using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Tmds.DBus.Protocol;
using RpfBus = RPF.Linux.DBus.DBusConnection;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

internal static partial class Program
{
    private const int Warmup = 128;
    private const int Samples = 256;
    private const int Pairs = 3;
    private const int PositiveBytes = 4096;
    private static object? Escape;

    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 2 || args[0] is not ("throughput" or "lifetime")) throw new ArgumentException("throughput NEW_OUTPUT.json");
        var output = args[1];
        if (File.Exists(output)) throw new IOException("Output must be new.");
        var owners = new[] { Pin(typeof(RpfBus).Assembly, "RPF_DBUS_TRANSPORT"), Pin(typeof(ProtocolBus).Assembly, "RPF_DBUS_PROTOCOL") };
        var root = "/dev/shm/rpf-dbus-performance/run-" + Guid.NewGuid().ToString("N")[..8];
        await using var daemon = await PrivateBus.StartAsync(root).ConfigureAwait(false);
        if (args[0] == "lifetime")
        {
            var lifetime = await LifetimeAsync(daemon.Address).ConfigureAwait(false);
            File.WriteAllText(output, JsonSerializer.Serialize(new { owners, daemon.Pid, daemon.Address, runtime = RuntimeInformation.FrameworkDescription, lifetime }, new JsonSerializerOptions { WriteIndented = true }));
            return (bool)lifetime.GetType().GetProperty("passed")!.GetValue(lifetime)! ? 0 : 1;
        }
        using var connection = await RpfBus.ConnectAsync(daemon.Address).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        var raw = connection.ProtocolConnection; // Borrowed; wrapper remains the sole disposer.
        var expected = await connection.GetIdAsync().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        if (string.IsNullOrEmpty(expected)) throw new InvalidDataException("Real daemon returned empty id.");
        for (var index = 0; index < Warmup; index++)
        {
            if (await RawGetId(raw).ConfigureAwait(false) != expected || await connection.GetIdAsync().ConfigureAwait(false) != expected)
                throw new InvalidDataException("Warmup returned a different real bus id.");
        }
        _ = Stopwatch.GetTimestamp();
        _ = GC.GetTotalAllocatedBytes(precise: true);
        var rows = new List<object>();
        for (var pair = 0; pair < Pairs; pair++)
        {
            var modes = pair % 2 == 0 ? new[] { false, true } : new[] { true, false };
            foreach (var wrapper in modes)
                rows.Add(await MeasureAsync(pair, wrapper, connection, raw, expected).ConfigureAwait(false));
        }
        var positive = Positive();
        File.WriteAllText(output, JsonSerializer.Serialize(new { passed = true, runtime = RuntimeInformation.FrameworkDescription,
            daemonPid = daemon.Pid, daemon.Address, connection.UniqueName, owners, pairs = Pairs, warmupPerPath = Warmup,
            samplesPerRow = Samples, rows, positive,
            scope = "Same real PRIVATE daemon and SAME connection, wrapper versus equivalent direct mature-library GetId. Process-total managed allocation includes receive-loop/background noise. Setup excluded, timings diagnostic only; no public-bus/native-WPF/accessibility claim." },
            new JsonSerializerOptions { WriteIndented = true }));
        GC.KeepAlive(Escape);
        return 0;
    }

    private static async Task<object> MeasureAsync(int pair, bool wrapper, RpfBus owner, ProtocolBus raw, string expected)
    {
        // Force this probe's async frame allocation before either managed counter.
        await Task.Yield();
        var startThread = Environment.CurrentManagedThreadId;
        var before = GC.GetTotalAllocatedBytes(precise: true);
        var start = Stopwatch.GetTimestamp();
        var calls = 0;
        for (var index = 0; index < Samples; index++)
        {
            var value = await (wrapper ? owner.GetIdAsync() : RawGetId(raw)).ConfigureAwait(false);
            if (value != expected) throw new InvalidDataException("Actual real-bus reply differs.");
            Escape = value;
            calls++;
        }
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - before;
        if (calls != Samples) throw new InvalidDataException("Operation count differs.");
        return new { pair, mode = wrapper ? "rpf-wrapper" : "direct-library", calls, allocated,
            bytesPerOperation = (double)allocated / calls, ticks, frequency = Stopwatch.Frequency,
            nanosecondsPerOperation = (double)ticks * 1_000_000_000 / Stopwatch.Frequency / calls,
            startThread, endThread = Environment.CurrentManagedThreadId, allRepliesMatched = true };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Task<string> RawGetId(ProtocolBus connection)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(destination: "org.freedesktop.DBus", path: "/org/freedesktop/DBus",
            @interface: "org.freedesktop.DBus", member: "GetId", signature: null);
        return connection.CallMethodAsync(writer.CreateMessage(), static (message, _) => message.GetBodyReader().ReadString());
    }

    private static object Positive()
    {
        for (var index = 0; index < Warmup; index++) Escape = new byte[PositiveBytes];
        var before = GC.GetTotalAllocatedBytes(precise: true);
        for (var index = 0; index < Samples; index++) Escape = new byte[PositiveBytes];
        var bytes = GC.GetTotalAllocatedBytes(precise: true) - before;
        if (Escape is not byte[] { Length: PositiveBytes } || bytes < (long)Samples * PositiveBytes)
            throw new InvalidDataException("Actual allocation/escape calibration failed.");
        return new { samples = Samples, bytes, bytesPerOperation = (double)bytes / Samples, escapedLength = PositiveBytes };
    }

    private static object Pin(Assembly assembly, string variable)
    {
        var path = Path.GetFullPath(assembly.Location);
        var sha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        if (sha != Environment.GetEnvironmentVariable(variable + "_SHA")
            || path != Path.GetFullPath(Environment.GetEnvironmentVariable(variable + "_PATH") ?? throw new InvalidDataException("Missing selected owner path."))) throw new InvalidDataException("Loaded dependency differs: " + path);
        return new { identity = assembly.FullName, path, sha256 = sha };
    }
}
