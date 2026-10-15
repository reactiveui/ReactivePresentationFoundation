using System.Reflection;
using System.Text.Json;
using System.Windows;

const int Count = 1000;
for (var index = 0; index < Count; index++) GC.KeepAlive(new FrameworkElement());
var before = GC.GetAllocatedBytesForCurrentThread();
for (var index = 0; index < Count; index++) GC.KeepAlive(new FrameworkElement());
var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
const int Reads = 100_000;
var local = new ResourceDictionary { ["warm"] = 42d };
var merged = new ResourceDictionary();
merged.MergedDictionaries.Add(local);
for (var index = 0; index < Reads; index++)
{
    _ = local.TryGetValue("warm", out _);
    _ = merged.TryGetValue("warm", out _);
}
before = GC.GetAllocatedBytesForCurrentThread();
var localHits = 0;
for (var index = 0; index < Reads; index++) if (local.TryGetValue("warm", out _)) localHits++;
var localReadBytes = GC.GetAllocatedBytesForCurrentThread() - before;
before = GC.GetAllocatedBytesForCurrentThread();
var mergedHits = 0;
for (var index = 0; index < Reads; index++) if (merged.TryGetValue("warm", out _)) mergedHits++;
var mergedReadBytes = GC.GetAllocatedBytesForCurrentThread() - before;
before = GC.GetAllocatedBytesForCurrentThread();
for (var index = 0; index < Count; index++) GC.KeepAlive(new ResourceDictionary());
var dictionaryBytes = GC.GetAllocatedBytesForCurrentThread() - before;
var fields = typeof(FrameworkElement).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
    .Where(field => field.Name.Contains("resource", StringComparison.OrdinalIgnoreCase))
    .Select(field => new { field.Name, type = field.FieldType.FullName }).ToArray();
var dictionaryFields = typeof(ResourceDictionary).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
    .Select(field => new { field.Name, type = field.FieldType.FullName }).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new { count = Count, bytes, bytesPerConstructor = bytes / Count, fields,
    dictionaryBytes, dictionaryBytesPerConstructor = dictionaryBytes / Count, dictionaryFields,
    reads = Reads, localHits, mergedHits, localReadBytes, mergedReadBytes,
    scope = "Actual FrameworkElement construction with owned child infrastructure, after warmup. Current-thread managed bytes, not object size, field offset, timing or general performance." },
    new JsonSerializerOptions { WriteIndented = true }));
return localHits == Reads && mergedHits == Reads ? 0 : 1;
