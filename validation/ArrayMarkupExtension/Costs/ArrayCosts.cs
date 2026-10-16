using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

namespace ArrayMarkupCosts;

// NEW post-proposal, pre-candidate-build SOURCE actor. Public canonical calls; no private reflection.
public static class Entry
{
    private const int Warmup = 128;
    private const int Samples = 512;
    private const int PositiveLength = 4096;
    private const int Number = 31;
    private static readonly object Reference = new();
    private static readonly object BoxedNumber = Number;
    private static readonly object[] CopySource = [Reference];
    private static object? Escape;

    public static int Run()
    {
        var owner = typeof(ArrayExtension).Assembly;
        var path = Path.GetFullPath(owner.Location);
        var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        var context = AssemblyLoadContext.GetLoadContext(owner);
        if (path != Path.GetFullPath(Required("RPF_ARRAY_SX_PATH")) || hash != Required("RPF_ARRAY_SX_SHA")
            || context is null || context == AssemblyLoadContext.Default)
        {
            throw new InvalidDataException("Require selected private implementation path/hash/context.");
        }

        var mode = Required("RPF_ARRAY_COST_MODE");
        var warm = new Work(mode, Warmup);
        for (var index = 0; index < Warmup; index++) Escape = warm.Invoke();
        warm.Verify(Warmup);
        var measured = new Work(mode, Samples);
        _ = GC.GetAllocatedBytesForCurrentThread();
        _ = Stopwatch.GetTimestamp();
        // Setup, reflection, input arrays/owners/preboxing and serialization are outside measurement.
        var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
        var beforeTicks = Stopwatch.GetTimestamp();
        for (var index = 0; index < Samples; index++) Escape = measured.Invoke();
        var ticks = Stopwatch.GetTimestamp() - beforeTicks;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
        measured.Verify(Samples);
        var kept = Escape;
        Console.WriteLine(JsonSerializer.Serialize(new { mode, samples = Samples, warmup = Warmup,
            bytes, bytesPerOperation = (double)bytes / Samples, ticks, frequency = Stopwatch.Frequency,
            physicalThread = Environment.CurrentManagedThreadId, path, sha256 = hash, context = context.Name,
            measured.Calls, measured.FreshChecks, escaped = kept is not null, outcomeValid = true,
            scope = "Post-only RPF allocation observation; setup excluded; ticks diagnostic; no absent-API speedup/cold-start claim." }));
        GC.KeepAlive(kept);
        return Number;
    }

    private static string Required(string name) => Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidDataException("Missing fixed input: " + name);

    private sealed class Work
    {
        private readonly string _mode;
        private readonly ArrayExtension _empty;
        private readonly ArrayExtension _reference;
        private readonly ArrayExtension _value;
        private readonly ArrayExtension[] _owners;

        public Work(string mode, int count)
        {
            if (mode is not ("ctor-default" or "ctor-type" or "ctor-copy" or "first-items" or "warm-items"
                or "first-add-child" or "provide-empty" or "provide-reference" or "provide-value"
                or "two-fresh-results" or "positive-escape")) throw new InvalidDataException("Unreviewed mode.");
            _mode = mode;
            _empty = new ArrayExtension(typeof(object));
            _ = _empty.Items;
            _reference = new ArrayExtension(typeof(object));
            _reference.AddChild(Reference);
            _value = new ArrayExtension(typeof(int));
            _value.AddChild(BoxedNumber);
            _owners = mode is "first-items" or "first-add-child" ? new ArrayExtension[count] : [];
            for (var index = 0; index < _owners.Length; index++) _owners[index] = new ArrayExtension(typeof(object));
        }

        public int Calls { get; private set; }
        public int FreshChecks { get; private set; }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public object Invoke()
        {
            var index = Calls++;
            switch (_mode)
            {
                case "ctor-default": return new ArrayExtension();
                case "ctor-type": return new ArrayExtension(typeof(object));
                case "ctor-copy": return new ArrayExtension(CopySource);
                case "first-items": return _owners[index].Items;
                case "warm-items": return _empty.Items;
                case "first-add-child": _owners[index].AddChild(Reference); return _owners[index];
                case "provide-empty": return _empty.ProvideValue(null!);
                case "provide-reference": return _reference.ProvideValue(null!);
                case "provide-value": return _value.ProvideValue(null!);
                case "two-fresh-results":
                    var first = _reference.ProvideValue(null!);
                    var second = _reference.ProvideValue(null!);
                    if (ReferenceEquals(first, second)) throw new InvalidDataException("API reused a result array.");
                    FreshChecks++;
                    GC.KeepAlive(first);
                    return second;
                case "positive-escape": return new byte[PositiveLength];
                default: throw new InvalidDataException("Unreviewed mode.");
            }
        }

        public void Verify(int count)
        {
            if (Calls != count || (_mode == "two-fresh-results" && FreshChecks != count))
                throw new InvalidDataException("Actual operation count differs.");
            if (_mode == "first-items")
            {
                foreach (var owner in _owners)
                    if (owner.Items.Count != 0) throw new InvalidDataException("First Items changed list count.");
            }
            if (_mode == "first-add-child")
            {
                foreach (var owner in _owners)
                    if (owner.Items.Count != 1 || !ReferenceEquals(owner.Items[0], Reference))
                        throw new InvalidDataException("Actual AddChild count/identity differs.");
            }
            if (_mode == "ctor-default" && Escape is not ArrayExtension { Type: null })
                throw new InvalidDataException("Default constructor result differs.");
            if (_mode == "ctor-type" && (Escape is not ArrayExtension typed || typed.Type != typeof(object)))
                throw new InvalidDataException("Typed constructor result differs.");
            if (_mode == "ctor-copy" && (Escape is not ArrayExtension copy
                || copy.Items.Count != 1 || !ReferenceEquals(copy.Items[0], Reference)))
                throw new InvalidDataException("Copy constructor snapshot differs.");
            if (_mode == "provide-empty" && Escape is not object[] { Length: 0 })
                throw new InvalidDataException("Empty result differs.");
            if (_mode is "provide-reference" or "two-fresh-results"
                && (Escape is not object[] { Length: 1 } references || !ReferenceEquals(references[0], Reference)))
                throw new InvalidDataException("Reference result differs.");
            if (_mode == "provide-value" && (Escape is not int[] { Length: 1 } values || values[0] != Number))
                throw new InvalidDataException("Value result differs.");
            if (_mode == "positive-escape" && Escape is not byte[] { Length: PositiveLength })
                throw new InvalidDataException("Positive allocation/escape differs.");
        }
    }
}
