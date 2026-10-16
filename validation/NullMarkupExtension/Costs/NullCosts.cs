using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

namespace NullMarkupCosts;

// NEW post-proposal actor. Public genuine-reference compilation, selected private RPF runtime only.
public static class Entry
{
    private const int Warmup = 128;
    private const int Samples = 512;
    private const int PositiveLength = 4096;
    private static object? Escape;

    public static int Run()
    {
        var assembly = typeof(NullExtension).Assembly;
        var path = Path.GetFullPath(assembly.Location);
        var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        var context = AssemblyLoadContext.GetLoadContext(assembly);
        if (path != Path.GetFullPath(Required("RPF_NULL_SX_PATH")) || hash != Required("RPF_NULL_SX_SHA")
            || context is null || context == AssemblyLoadContext.Default)
            throw new InvalidDataException("Require selected private SX path/hash/owner.");
        var mode = Required("RPF_NULL_COST_MODE");
        var warm = new Work(mode);
        for (var index = 0; index < Warmup; index++) Escape = warm.Invoke();
        warm.Verify(Warmup);
        var measured = new Work(mode);
        _ = GC.GetAllocatedBytesForCurrentThread();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Samples; index++) Escape = measured.Invoke();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        measured.Verify(Samples);
        Console.WriteLine(JsonSerializer.Serialize(new { mode, samples = Samples, warmup = Warmup, bytes,
            bytesPerOperation = (double)bytes / Samples, measured.Calls, measured.ProviderCalls,
            thread = Environment.CurrentManagedThreadId, path, sha256 = hash, context = context.Name, valid = true,
            scope = "Post-only RPF allocation; NEW actor after proposal; setup/warmup excluded; no WPF speedup or cold-start claim." }));
        GC.KeepAlive(Escape);
        return 31;
    }

    private static string Required(string name) => Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidDataException("Missing fixed input: " + name);

    private sealed class Work(string mode)
    {
        private readonly NullExtension _extension = new();
        private readonly Provider _provider = new();
        public int Calls { get; private set; }
        public int ProviderCalls => _provider.Calls;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public object? Invoke()
        {
            Calls++;
            return mode switch
            {
                "ctor-escape" => new NullExtension(),
                "warm-provide" => _extension.ProvideValue(_provider),
                "positive-escape" => new byte[PositiveLength],
                _ => throw new InvalidDataException("Only three reviewed modes are allowed."),
            };
        }

        public void Verify(int count)
        {
            if (Calls != count || ProviderCalls != 0) throw new InvalidDataException("Public-operation/provider count differs.");
            if (mode == "warm-provide" && Escape is not null) throw new InvalidDataException("Null result differs.");
            if (mode == "ctor-escape" && Escape is not NullExtension) throw new InvalidDataException("Constructed escape missing.");
            if (mode == "positive-escape" && Escape is not byte[] { Length: PositiveLength }) throw new InvalidDataException("Positive escape missing.");
        }
    }

    private sealed class Provider : IServiceProvider
    {
        public int Calls { get; private set; }
        public object? GetService(Type serviceType)
        {
            Calls++;
            throw new InvalidOperationException(serviceType.FullName);
        }
    }
}
