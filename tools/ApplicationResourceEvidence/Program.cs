using System.Reflection;
using System.Text.Json;
using System.Windows;

if (args.Length == 1) return Reentry(args[0]);

const int Reads = 100_000;
const string Key = "measured-width";
var application = new Application();
application.Resources[Key] = 42d;
var element = new FrameworkElement();
element.SetResourceReference(FrameworkElement.WidthProperty, Key);
for (var index = 0; index < Reads; index++)
{
    _ = element.Width;
    _ = application.FindResource(Key);
    _ = application.TryFindResource(Key);
}
var start = GC.GetAllocatedBytesForCurrentThread();
double widths = 0;
for (var index = 0; index < Reads; index++) widths += element.Width;
var dynamicBytes = GC.GetAllocatedBytesForCurrentThread() - start;
start = GC.GetAllocatedBytesForCurrentThread();
for (var index = 0; index < Reads; index++) _ = application.FindResource(Key);
var findBytes = GC.GetAllocatedBytesForCurrentThread() - start;
start = GC.GetAllocatedBytesForCurrentThread();
for (var index = 0; index < Reads; index++) _ = application.TryFindResource(Key);
var tryBytes = GC.GetAllocatedBytesForCurrentThread() - start;

var parent = new ResourceDictionary();
var child = new ResourceDictionary { [Key] = 1d };
parent.MergedDictionaries.Add(child);
var failures = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
Parallel.For(0, 4, worker =>
{
    try
    {
        for (var iteration = 0; iteration < 10_000; iteration++)
        {
            if (worker == 0) child[Key] = (double)iteration;
            else if (worker == 1)
            {
                parent.MergedDictionaries.Add(new ResourceDictionary());
                parent.MergedDictionaries.RemoveAt(1);
            }
            else
            {
                if (application.FindResource(Key) is not double || !parent.TryGetValue(Key, out var result) || result is not double)
                    throw new InvalidOperationException("A genuine concurrent lookup lost its stored value.");
                foreach (var entry in child) _ = entry.Value;
                _ = child.Keys;
                _ = child.Values;
            }
        }
    }
    catch (Exception failure) { failures.Enqueue(failure); }
});

var fields = typeof(FrameworkElement).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
    .Where(field => field.Name.Contains("resource", StringComparison.OrdinalIgnoreCase))
    .Select(field => new { field.Name, type = field.FieldType.FullName }).ToArray();
application.Shutdown();
Console.WriteLine(JsonSerializer.Serialize(new
{
    reads = Reads, widths, dynamicBytes, findBytes, tryBytes,
    concurrentWorkers = 4, iterationsPerWorker = 10_000,
    concurrentFailures = failures.Select(failure => failure.ToString()).ToArray(), fields,
    scope = "Managed allocations on the current owner thread after warmup; actual declared field types only, not object size or timing."
}, new JsonSerializerOptions { WriteIndented = true }));
return dynamicBytes == 0 && findBytes == 0 && tryBytes == 0 && failures.IsEmpty && widths == Reads * 42d ? 0 : 1;

static int Reentry(string mode)
{
    const string Key = "callback-key";
    const string Other = "callback-other";
    var application = new Application { Resources = new ResourceDictionary { [Key] = 10d } };
    var second = new ResourceDictionary { [Key] = 20d, [Other] = 30d };
    var third = new ResourceDictionary { [Key] = 30d };
    var element = new FrameworkElement();
    element.SetResourceReference(FrameworkElement.WidthProperty, Key);
    var callbackRan = false;
    using var observation = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new ValueObserver(value =>
    {
        if (callbackRan || value is not double width || width != 20d) return;
        callbackRan = true;
        if (mode == "owner") application.Resources = third;
        else if (mode == "foreign")
        {
            Exception? failure = null;
            var worker = new Thread(() => { try { application.Resources = third; } catch (Exception error) { failure = error; } });
            worker.Start();
            if (!worker.Join(TimeSpan.FromSeconds(30))) throw new TimeoutException("Foreign callback replacement blocked.");
            if (failure is not null) throw failure;
        }
        else element.SetResourceReference(mode == "add" ? FrameworkElement.HeightProperty : FrameworkElement.WidthProperty, Other);
    }));
    Exception? actual = null;
    try { application.Resources = second; } catch (Exception error) { actual = error; }
    var width = element.Width;
    var height = element.Height;
    var expectedWidth = mode == "add" ? 20d : 30d;
    var correct = callbackRan && actual is null && width == expectedWidth && (mode != "add" || height == 30d);
    Console.WriteLine(JsonSerializer.Serialize(new { mode, callbackRan, error = actual?.ToString(), width, height = double.IsNaN(height) ? (double?)null : height,
        latestLookup = application.FindResource(Key), expectedWidth, correct }, new JsonSerializerOptions { WriteIndented = true }));
    application.Shutdown();
    return correct ? 0 : 1;
}

sealed class ValueObserver(Action<object?> next) : IObserver<object?>
{
    public void OnNext(object? value) => next(value);
    public void OnError(Exception error) => throw error;
    public void OnCompleted() { }
}
