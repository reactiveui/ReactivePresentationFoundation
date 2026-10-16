using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var beforeDirectory, var afterDirectory, var fixturePath, var outputPath])
{
    throw new ArgumentException("Use BEFORE-RUNTIME AFTER-RUNTIME UNCHANGED-BEFORE-ACTOR NEW-REPORT.json");
}

if (Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") != "0")
{
    throw new InvalidOperationException("Use DOTNET_TieredCompilation=0 before starting this process.");
}

var before = new BenchmarkContext("before", beforeDirectory, fixturePath);
var after = new BenchmarkContext("after", afterDirectory, fixturePath);
var noiseBefore = new BenchmarkContext("noise-before", beforeDirectory, fixturePath);
var noiseAfter = new BenchmarkContext("noise-after", beforeDirectory, fixturePath);
var contexts = new[] { before, after, noiseBefore, noiseAfter };
var observations = new List<object>();
var warmups = contexts.Select(context => context.Warm()).ToArray();
var cases = BenchmarkContext.Requests().Where(Selected).ToArray();
if (cases.Length != 5) throw new InvalidOperationException("Expected exactly five admitted targeted modes.");
const int Batches = 9;
for (var batch = 0; batch < Batches; batch++)
{
    foreach (var request in cases)
    {
        var epochs = batch % 2 == 0
            ? new[] { before, after, noiseBefore, noiseAfter }
            : new[] { noiseAfter, noiseBefore, after, before };
        foreach (var epoch in epochs) observations.Add(epoch.Sample(batch + 1, request));
    }
}

var clocks = contexts.Select(context => context.Calibration()).ToArray();
foreach (var context in contexts) context.VerifyInputs();
using var report = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
JsonSerializer.Serialize(report, new
{
    scope = "Targeted wrapper only; SAME frozen SOURCE005 RPF actor and unchanged participant invocation code. Noise contexts use identical BEFORE runtime.",
    warmups, clocks, observations,
    runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
    tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
    clockPolicy = "Unadjusted operation intervals; empty clock pairs reported separately, never subtracted.",
    contexts = contexts.Select(context => context.Inputs()).ToArray(),
}, new JsonSerializerOptions { WriteIndented = true });
report.Flush(true);
return 0;

static bool Selected(Request request) => request.Method switch
{
    "ForeignSample" => (int)request.Arguments[0] == 4096 && (int)request.Arguments[1] == 4,
    "StateFailureSample" => (int)request.Arguments[1] == 4 || ((string)request.Arguments[0] == "Completed" && (int)request.Arguments[1] == 0),
    _ => false,
};

/// <summary>Identifies a measured existing-API entrypoint and its setup parameters.</summary>
/// <param name="Method">The unchanged actor entrypoint.</param>
/// <param name="Arguments">The setup parameters.</param>
internal sealed record Request(string Method, object[] Arguments);

/// <summary>Loads one immutable actor over one private framework closure.</summary>
internal sealed class BenchmarkContext : AssemblyLoadContext
{
    /// <summary>Requires enough actual API attempts even for physical queue size one.</summary>
    private const int SampleAttempts = 4096;
    /// <summary>Bounds one fresh owner observation.</summary>
    private const int TimeoutSeconds = 60;
    /// <summary>Stores the actual private runtime directory.</summary>
    private readonly string _runtime;
    /// <summary>Stores the unchanged before-compiled actor.</summary>
    private readonly string _fixture;
    /// <summary>Guards that actor across both closures.</summary>
    private readonly string _fixtureHash;
    /// <summary>Guards the actual three-family base closure, optional complete higher families and all private DLL dependencies.</summary>
    private readonly Dictionary<string, string> _products;
    /// <summary>Stores the actual private actor entrypoints.</summary>
    private readonly Type _calls;

    /// <summary>Loads the exact same physical before-compiled actor for either product epoch.</summary>
    /// <param name="name">The observation label.</param>
    /// <param name="runtime">The actual guarded runtime directory.</param>
    /// <param name="fixture">The immutable before-compiled existing-API actor.</param>
    internal BenchmarkContext(string name, string runtime, string fixture)
        : base(name, isCollectible: true)
    {
        _runtime = Path.GetFullPath(runtime);
        _fixture = Path.GetFullPath(fixture);
        _fixtureHash = Hash(_fixture);
        _products = ProductFiles().Distinct(StringComparer.Ordinal).ToDictionary(path => path, Hash, StringComparer.Ordinal);
        _calls = LoadFromAssemblyPath(_fixture).GetType("DispatcherPriorityMeasure.PublicCalls", throwOnError: true)!;
    }

    /// <summary>Lists owner and foreign pending/failed controls without undersampling queue size one.</summary>
    internal static IEnumerable<Request> Requests()
    {
        foreach (var failed in new[] { false, true })
        {
            foreach (var size in new[] { 1, 64, 4096 })
            {
                yield return new("OwnerSample", [size, failed]);
            }
    
            foreach (var size in new[] { 64, 4096 })
            {
                foreach (var workers in new[] { 1, 2, 4 })
                {
                    yield return new("ForeignSample", [size, workers, failed]);
                }
            }
        }

        foreach (var state in new[] { "Completed", "Executing" })
        {
            foreach (var workers in new[] { 0, 1, 2, 4 })
            {
                yield return new("StateFailureSample", [state, workers]);
            }
        }
    }

    /// <summary>Warms before sampling on a separate background owner thread.</summary>
    /// <returns>The actual warmup thread and actor result.</returns>
    internal object Warm() => InvokeFresh("Warmup", []);

    /// <summary>Observes timer overhead on a fresh thread, without latency subtraction.</summary>
    /// <returns>The calibration observation.</returns>
    internal object Calibration() => InvokeFresh("ClockPairs", []);

    /// <summary>Runs every sample on a newly constructed background owner thread.</summary>
    /// <param name="batch">The interleaved before/after batch.</param>
    /// <param name="request">The exact sample parameters.</param>
    /// <returns>The validated current-thread and counter observation.</returns>
    internal object Sample(int batch, Request request)
    {
        var observation = InvokeFresh(request.Method, request.Arguments);
        var result = observation.Result;
        var stateControl = request.Method == "StateFailureSample";
        var failed = stateControl || (bool)request.Arguments[^1];
        Require(result.GetProperty("attempts").GetInt32() == SampleAttempts, "Sample attempt count differs.");
        Require(result.GetProperty("wins").GetInt32() == (failed ? 0 : SampleAttempts), "Sample positive winner control failed.");
        Require(result.GetProperty("ownerThread").GetInt32() == observation.Thread, "Actor owner thread differs from the fresh runner thread.");
        Require(result.GetProperty("physicalCountChecked").GetBoolean(), "Physical queue count was not checked.");
        if (stateControl)
        {
            Require(result.GetProperty("state").GetString() == (string)request.Arguments[0], "The actual failed operation state differs.");
            Require(result.GetProperty("physicalQueueCount").GetInt32() == 0, "The failed-state physical queue was not empty.");
            Require(result.GetProperty("aliasesSingleOperation").GetBoolean(), "Failed-state operation alias policy differs.");
        }
        return new { batch, epoch = Name, request.Method, request.Arguments, observation.Thread, result };
    }

    /// <summary>Rechecks all source-independent runtime and actor file hashes after sampling.</summary>
    internal void VerifyInputs()
    {
        Require(Hash(_fixture) == _fixtureHash, "The unchanged before actor was modified.");
        foreach (var pair in _products)
        {
            Require(Hash(pair.Key) == pair.Value, "A product changed during measurement.");
        }
    }

    /// <summary>Returns actual product and loaded private-assembly provenance.</summary>
    /// <returns>The guarded input identities.</returns>
    internal object Inputs() => new
    {
        epoch = Name, fixture = _fixture, fixtureHash = _fixtureHash, products = _products,
        loaded = Assemblies.Select(assembly => new
        {
            assembly.FullName, assembly.Location, sha256 = Hash(assembly.Location),
            targetFramework = assembly.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()?.FrameworkName,
        }).ToArray(),
    };

    /// <inheritdoc/>
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (assemblyName.Name != "System.Xaml" &&
            (assemblyName.Name is "mscorlib" or "netstandard" or "System" || assemblyName.Name?.StartsWith("System.", StringComparison.Ordinal) == true))
        {
            return null;
        }

        var path = Path.Combine(_runtime, assemblyName.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    /// <summary>Creates a new owner thread rather than reusing a warm or previous dispatcher.</summary>
    /// <param name="method">The unchanged actor method.</param>
    /// <param name="arguments">Its setup parameters.</param>
    /// <returns>The real thread and serialized outside-clock result.</returns>
    private Observation InvokeFresh(string method, object[] arguments)
    {
        Observation? observation = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var member = _calls.GetMethod(method, BindingFlags.Public | BindingFlags.Static)
                    ?? throw new MissingMethodException(_calls.FullName, method);
                var result = member.Invoke(null, arguments) ?? throw new InvalidOperationException("The actor returned null.");
                observation = new(Environment.CurrentManagedThreadId, JsonSerializer.SerializeToElement(result, result.GetType()));
            }
            catch (Exception failure)
            {
                error = failure is TargetInvocationException { InnerException: { } inner } ? inner : failure;
            }
        }) { IsBackground = true };
        thread.Start();
        Require(thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)), "A fresh sample owner thread did not finish.");
        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }

        return observation ?? throw new InvalidOperationException("No sample observation was produced.");
    }

    /// <summary>Guards the actual required base closure, every present complete optional family and all runtime DLL dependencies.</summary>
    /// <returns>Nine required product paths plus all optional product paths and private DLL dependencies.</returns>
    private IEnumerable<string> ProductFiles()
    {
        foreach (var family in new[] { "RPF.Core", "RPF.WindowsBase", "System.Xaml", "WindowsBase", "PresentationCore", "PresentationFramework" })
        {
            var optional = family is "WindowsBase" or "PresentationCore" or "PresentationFramework";
            if (optional && !new[] { "dll", "pdb", "xml" }.Any(extension => File.Exists(Path.Combine(_runtime, family + "." + extension))))
            {
                continue;
            }

            foreach (var extension in new[] { "dll", "pdb", "xml" })
            {
                yield return Path.Combine(_runtime, family + "." + extension);
            }
        }

        foreach (var dependency in Directory.EnumerateFiles(_runtime, "*.dll"))
        {
            yield return dependency;
        }
    }

    /// <summary>Reads a hash outside every sampling window.</summary>
    /// <param name="path">The guarded ordinary input.</param>
    /// <returns>The lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    }

    /// <summary>Rejects setup or sample control failures.</summary>
    /// <param name="condition">The required observation.</param>
    /// <param name="message">The failed check.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Contains only actual runner thread identity and outside-clock serialized data.</summary>
    /// <param name="Thread">The real newly created sampling thread.</param>
    /// <param name="Result">The actor observation.</param>
    private sealed record Observation(int Thread, JsonElement Result);
}
