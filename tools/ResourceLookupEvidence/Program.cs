using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;

const int Reads = 200_000;
const int WarmReads = 50_000;
var observations = new List<object>();
var shared = new ResourceDictionary { ["occupancy"] = new object() };
var first = new ResourceDictionary();
var last = new ResourceDictionary();
first.MergedDictionaries.Add(shared);
last.MergedDictionaries.Add(shared);
var dag = new ResourceDictionary();
dag.MergedDictionaries.Add(first);
dag.MergedDictionaries.Add(last);
var key = new CountingKey();
var missing = dag.ContainsKey(key);
var missingVisits = key.Visits;
shared[key] = new object();
key.Visits = 0;
var present = dag.ContainsKey(key);
var hitVisits = key.Visits;
_ = shared.Remove(key);
shared.MergedDictionaries.Add(dag);
key.Visits = 0;
Exception? cycle = null;
try { _ = dag.ContainsKey(key); } catch (Exception failure) { cycle = failure; }
var cycleVisits = key.Visits;
if (missing || !present || missingVisits != 2 || hitVisits != 1 || cycleVisits != 1 ||
    cycle is not InvalidOperationException || cycle.Message != "Merged dictionaries contain a cycle.")
    throw new InvalidOperationException("The actual DAG/cycle visit contract changed.");
var releasedSuccess = ReleasedPath(false);
var releasedCycle = ReleasedPath(true);
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();
var retained = new { successRoot = releasedSuccess.Root.IsAlive, successLeaf = releasedSuccess.Leaf.IsAlive,
    cycleRoot = releasedCycle.Root.IsAlive, cycleLeaf = releasedCycle.Leaf.IsAlive, releasedSuccess.Failed, cycleFailed = releasedCycle.Failed };
if (retained.successRoot || retained.successLeaf || retained.cycleRoot || retained.cycleLeaf || retained.Failed || !retained.cycleFailed)
    throw new InvalidOperationException("Completed traversal retained a dictionary or changed its exit outcome.");
foreach (var edges in new[] { 0, 1, 7, 8, 31 })
{
    var root = new ResourceDictionary { ["present"] = new object() };
    for (var index = 0; index < edges; index++)
    {
        var parent = new ResourceDictionary();
        parent.MergedDictionaries.Add(root);
        root = parent;
    }

    for (var index = 0; index < WarmReads; index++) _ = root.TryGetValue("present", out _);
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    var gen0Before = GC.CollectionCount(0);
    var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
    var started = Stopwatch.GetTimestamp();
    var hits = 0;
    for (var index = 0; index < Reads; index++) if (root.TryGetValue("present", out _)) hits++;
    var elapsed = Stopwatch.GetTimestamp() - started;
    var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    observations.Add(new { edges, reads = Reads, hits, allocated, bytesPerLookup = allocated / Reads,
        elapsedTicks = elapsed, nanosecondsPerLookup = elapsed * (1_000_000_000d / Stopwatch.Frequency) / Reads,
        gen0Collections = GC.CollectionCount(0) - gen0Before });
    if (hits != Reads) throw new InvalidOperationException("The actual merged lookup lost its value.");
}

var assembly = typeof(ResourceDictionary).Assembly;
Console.WriteLine(JsonSerializer.Serialize(new
{
    framework = RuntimeInformation.FrameworkDescription, architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "default",
    assembly = assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))),
    visits = new { missingVisits, hitVisits, cycleVisits, cycleType = cycle.GetType().FullName, cycle.Message }, retained,
    observations,
    scope = "Current-thread managed allocations and bounded single-process elapsed samples after warmup. Paired process order is recorded separately; no general speed claim."
}, new JsonSerializerOptions { WriteIndented = true }));

[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
static (WeakReference Root, WeakReference Leaf, bool Failed) ReleasedPath(bool fail)
{
    var leaf = new ResourceDictionary { ["present"] = new object() };
    var root = leaf;
    for (var index = 1; index < 32; index++)
    {
        var parent = new ResourceDictionary();
        parent.MergedDictionaries.Add(root);
        root = parent;
    }
    if (fail) leaf.MergedDictionaries.Add(root);
    var failed = false;
    try { _ = root.ContainsKey(fail ? "missing" : "present"); }
    catch (InvalidOperationException) { failed = true; }
    return (new(root), new(leaf), failed);
}

sealed class CountingKey
{
    public int Visits { get; set; }
    public override bool Equals(object? obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() { Visits++; return 1; }
}
