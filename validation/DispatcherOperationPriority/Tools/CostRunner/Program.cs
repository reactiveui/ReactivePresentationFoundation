using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
if (args is not [var beforeDirectory, var afterDirectory, var controlPath, var setterPath, var expectedFramework, var expectedVersion, var output])
    throw new ArgumentException("Use BEFORE AFTER CONTROL SETTER PRIVATE-TFM RUNTIME-VERSION NEW.json");
if (Environment.Version.ToString() != expectedVersion) throw new InvalidOperationException("Actual runtime version differs.");
var before = new Context("before", beforeDirectory, expectedFramework);
var after = new Context("after", afterDirectory, expectedFramework);
var controls = new[] { "action", "action-none", "generic", "legacy", "getter", "positive" };
var observations = new List<object>();
var first = new Dictionary<string, long>();
foreach (var context in new[] { before, after })
{
    context.LoadActor(controlPath);
    foreach (var mode in controls)
    {
        var row = context.Invoke(controlPath, "PriorityAdmissionCosts.PublicCalls", "Measure", [mode]);
        var result = row.Result;
        var allocated = result.GetProperty("allocated").GetInt64();
        var iterations = result.GetProperty("iterations").GetInt32();
        if (mode == "positive") Check(allocated >= 4096 && iterations == 1, "Allocation positive control differs.");
        else
        {
            Check(iterations == 4096, "Admission/getter iteration count differs.");
            if (context.Name == "before") first.Add(mode, allocated);
            else Check(first[mode] == allocated, "Existing API allocation changed: " + mode);
            if (mode == "getter") Check(allocated == 0 && result.GetProperty("stable").GetBoolean(), "Getter/task/result identity differs: " + result.GetRawText());
            else Check(result.GetProperty("callbacks").GetInt32() == 4096 && result.GetProperty("defaultTokenGateNull").GetBoolean() &&
                result.GetProperty("genericIdentity").GetBoolean(), "Admission callback/default token/typed Task controls differ.");
        }
        observations.Add(new { epoch = context.Name, kind = "existing-api", mode, row.Thread, result });
    }
}
Check(first["action"] == first["action-none"], "Explicit None differs from default cancellation admission.");
after.LoadActor(setterPath);
var cold = after.Invoke(setterPath, "PrioritySetterCosts.PublicCalls", "Cold", []);
observations.Add(new { epoch = "after", kind = "post-only-setter", mode = "cold", cold.Thread, result = cold.Result });
foreach (var mode in new[] { "ready", "delayed" })
{
    foreach (var size in new[] { 1, 64, 4096 })
    {
        var row = after.Invoke(setterPath, "PrioritySetterCosts.PublicCalls", "Measure", [mode, size]);
        Check(row.Result.GetProperty("callbacks").GetInt32() == size && row.Result.GetProperty("sequencePreserved").GetBoolean() &&
            row.Result.GetProperty("duePreserved").GetBoolean(), "Post-only queue/due/callback controls differ.");
        observations.Add(new { epoch = "after", kind = "post-only-setter", mode, size, row.Thread, result = row.Result });
    }
}
foreach (var state in new[] { "same", "completed", "aborted" })
{
    var row = after.Invoke(setterPath, "PrioritySetterCosts.PublicCalls", "Noop", [state]);
    Check(row.Result.GetProperty("unchanged").GetBoolean(), "Noop changed operation state.");
    observations.Add(new { epoch = "after", kind = "post-only-setter", mode = "noop", state, row.Thread, result = row.Result });
}
var invalid = after.Invoke(setterPath, "PrioritySetterCosts.PublicCalls", "Invalid", []);
Check(invalid.Result.GetProperty("errors").GetInt32() == 32 && invalid.Result.GetProperty("parameter").GetString() == "value" &&
    invalid.Result.GetProperty("unchanged").GetBoolean(), "Invalid priority/error admission differs.");
observations.Add(new { epoch = "after", kind = "post-only-setter", mode = "invalid", invalid.Thread, result = invalid.Result });
before.Verify(); after.Verify();
using var report = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
JsonSerializer.Serialize(report, new { passed = true, scope = "New probe authored after product proposal; SAME physical net8 existing-API actor over immutable before/after. Setter actor post-only; absent API has no speedup baseline.",
    runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription, runtimeVersion = Environment.Version.ToString(), expectedFramework,
    observations, contexts = new[] { before.Inputs(), after.Inputs() },
    timingQualification = "Ordinary concurrent-work environment; diagnostics only. Cold first-use includes JIT/static/pool effects. No Abort microloop or universal WPF CPU claim." }, new JsonSerializerOptions { WriteIndented = true });
report.Flush(true);
return 0;
static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
internal sealed record Observation(int Thread, JsonElement Result);
internal sealed class Context : AssemblyLoadContext
{
    private readonly string _directory;
    private readonly string _framework;
    private readonly Dictionary<string, string> _inputs;
    private readonly Dictionary<string, string> _actors = new();
    internal Context(string name, string directory, string framework) : base(name, isCollectible: true)
    {
        _directory = Path.GetFullPath(directory); _framework = framework;
        _inputs = Directory.GetFiles(_directory).ToDictionary(Path.GetFullPath, Hash);
        if (_inputs.Count != 12 || _inputs.Keys.Count(path => path.EndsWith(".dll", StringComparison.Ordinal)) != 6)
            throw new InvalidOperationException("Expected exact9base+3ReactiveUI closure.");
        foreach (var path in _inputs.Keys.Where(path => path.EndsWith(".dll", StringComparison.Ordinal))) _ = LoadFromAssemblyPath(path);
    }
    internal void LoadActor(string actor)
    {
        actor = Path.GetFullPath(actor);
        _actors.Add(actor, Hash(actor));
        _ = LoadFromAssemblyPath(actor);
    }
    internal Observation Invoke(string actor, string type, string method, object[] arguments)
    {
        Observation? observation = null; Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var assembly = Assemblies.Single(item => item.Location == Path.GetFullPath(actor));
                var member = assembly.GetType(type, true)!.GetMethod(method, BindingFlags.Public | BindingFlags.Static)!;
                var result = member.Invoke(null, arguments)!;
                var data = JsonSerializer.SerializeToElement(result, result.GetType());
                if (data.GetProperty("ownerThread").GetInt32() != Environment.CurrentManagedThreadId)
                    throw new InvalidOperationException("Actor owner differs from actual fresh thread.");
                observation = new(Environment.CurrentManagedThreadId, data);
            }
            catch (Exception error) { failure = error is TargetInvocationException { InnerException: { } inner } ? inner : error; }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(60))) throw new TimeoutException("Cost actor did not complete.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
        return observation ?? throw new InvalidOperationException("No cost observation.");
    }
    internal void Verify()
    {
        foreach (var input in _inputs.Concat(_actors)) if (Hash(input.Key) != input.Value) throw new InvalidOperationException("Pinned input changed.");
        foreach (var assembly in Assemblies)
        {
            var path = assembly.Location;
            var actor = _actors.TryGetValue(path, out var expected);
            if (!actor && !_inputs.TryGetValue(path, out expected)) throw new InvalidOperationException("Unexpected private owner: " + path);
            var framework = assembly.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()?.FrameworkName;
            if (Hash(path) != expected || framework != (actor ? ".NETCoreApp,Version=v8.0" : _framework))
                throw new InvalidOperationException("Actual owner hash/TFM mismatch: " + path);
        }
    }
    internal object Inputs() => new { epoch = Name, products = _inputs, actors = _actors,
        loaded = Assemblies.Select(assembly => new { assembly.Location, sha256 = Hash(assembly.Location),
            targetFramework = assembly.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()?.FrameworkName }).ToArray() };
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(_directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
    private static string Hash(string path) { using var file = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant(); }
}
