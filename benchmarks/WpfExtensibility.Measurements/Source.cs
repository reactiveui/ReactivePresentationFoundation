using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using RPF.Presentation;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private static object? _sink;

    private static int Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Use <immutable-runtime> <case>.");
        var runtime = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            var path = Path.Combine(runtime, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        return Run(args[1]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(string name)
    {
        var source = "Observed Family";
        var family = new FontFamily(source);
        var equal = new FontFamily("observed family");
        var different = new FontFamily("Different Family");
        var comparer = EqualityComparer<FontFamily>.Default;
        var visual = new DrawingVisual();
        var replay = new DrawingVisual();
        var brush = new SolidColorBrush(Colors.Black);
        brush.Freeze();
        var rectangle = new Rect(1, 2, 3, 4);
        var coherent = true;
        Action operation;
        switch (name)
        {
            case "font-construction":
                operation = () => { var value = new FontFamily(source); _sink = value; coherent &= ReferenceEquals(value.Source, source); };
                break;
            case "font-canonical-source-binding":
                operation = () => { coherent &= CanonicalFontBinding.Equal(family, equal) && !CanonicalFontBinding.Equal(family, different) && !CanonicalFontBinding.Equal(family, null); _sink = family; };
                break;
            case "font-object-equality":
                operation = () => { coherent &= ((object)family).Equals(equal) && !((object)family).Equals(different) && !((object)family).Equals(null); _sink = family; };
                break;
            case "font-default-comparer":
                operation = () => { coherent &= comparer.Equals(family, equal) && !comparer.Equals(family, different) && !comparer.Equals(family, null); _sink = comparer; };
                break;
            case "drawing-open-empty-dispose":
                operation = () => { var context = visual.RenderOpen(); coherent &= ((DrawingRecorder)context).Commands.Count == 0; ((IDisposable)context).Dispose(); ((IDisposable)context).Dispose(); _sink = context; };
                break;
            case "drawing-retained-commit-replay":
                operation = () =>
                {
                    var context = visual.RenderOpen();
                    context.DrawRectangle(brush, null, rectangle);
                    ((IDisposable)context).Dispose();
                    ((IDisposable)context).Dispose();
                    var output = replay.RenderOpen();
                    visual.RenderDrawing(output);
                    coherent &= ((DrawingRecorder)output).Commands.Count == 1 && ((DrawingRecorder)output).Commands[0] is RectangleDrawCommand command && ReferenceEquals(command.Brush, brush) && command.Rect == rectangle;
                    ((IDisposable)output).Dispose();
                    ((IDisposable)output).Dispose();
                    _sink = output;
                };
                break;
            case "allocation-gc-positive-control":
                operation = static () => _sink = new byte[65536];
                break;
            default:
                throw new ArgumentException("Unknown case: " + name);
        }
        for (var index = 0; index < Warmup; index++) operation();
        if (!coherent) throw new InvalidOperationException("Warmup coherence failed.");
        var thread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) operation();
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        coherent &= thread == Environment.CurrentManagedThreadId;
        if (name == "drawing-open-empty-dispose")
        {
            using var output = replay.RenderOpen();
            visual.RenderDrawing(output);
            coherent &= ((DrawingRecorder)output).Commands.Count == 0;
        }
        if (name == "allocation-gc-positive-control") coherent &= _sink is byte[] { Length: 65536 } && allocated >= (long)Iterations * 65536 && GC.CollectionCount(0) > gen0;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, warmup = Warmup, iterations = Iterations, allocatedBytes = allocated, bytesPerOperation = (double)allocated / Iterations, gen0 = GC.CollectionCount(0) - gen0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2, elapsedTicks = ticks, stopwatchFrequency = Stopwatch.Frequency, ownerThread = thread, comparerType = comparer.GetType().FullName, coherent, result = coherent ? 31 : 0 }));
        GC.KeepAlive(visual);
        GC.KeepAlive(replay);
        GC.KeepAlive(brush);
        GC.KeepAlive(_sink);
        return coherent ? 0 : 1;
    }
}
