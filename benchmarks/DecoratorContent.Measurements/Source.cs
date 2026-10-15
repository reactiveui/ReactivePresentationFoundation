using System.Diagnostics;
using Expression = System.Linq.Expressions.Expression;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private static object? _sink;

    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ArgumentException("Use <immutable-runtime-directory> <case-name>.");
        }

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
        var owner = new Border();
        var first = new Border { Width = 10, Height = 6 };
        var second = new Border { Width = 10, Height = 6 };
        var contextA = new object();
        var contextB = new object();
        var constraint = new Size(100, 100);
        var bounds = new Rect(0, 0, 100, 100);
        Action operation;
        Func<bool> coherent;
        switch (name)
        {
            case "framework-construction":
                operation = static () => _sink = new FrameworkElement();
                coherent = static () => _sink is FrameworkElement;
                break;
            case "border-construction":
                operation = static () => _sink = new Border();
                coherent = static () => _sink is Border;
                break;
            case "decorator-construction":
                var decorator = typeof(Border).Assembly.GetType("System.Windows.Controls.Decorator", throwOnError: false);
                if (decorator is null)
                {
                    Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, reason = "Type unavailable in this product closure." }));
                    return 0;
                }

                var factory = Expression.Lambda<Func<FrameworkElement>>(
                    Expression.Convert(Expression.New(decorator), typeof(FrameworkElement))).Compile();
                operation = () => _sink = factory();
                coherent = () => _sink?.GetType() == decorator;
                break;
            case "allocation-gc-positive-control":
                operation = static () => _sink = new byte[65536];
                coherent = static () => _sink is byte[] { Length: 65536 };
                break;
            case "warm-child-add-clear":
                operation = () => { owner.Child = first; owner.Child = null; };
                coherent = () => owner.Child is null && first.VisualParent is null && first.Parent is null;
                break;
            case "warm-child-replacement":
                owner.Child = first;
                operation = () => { owner.Child = second; owner.Child = first; };
                coherent = () => ReferenceEquals(owner.Child, first) && ReferenceEquals(first.VisualParent, owner)
                    && second.VisualParent is null && second.Parent is null;
                break;
            case "warm-owned-child-context":
                owner.Child = first;
                operation = () => { owner.DataContext = contextA; owner.DataContext = contextB; };
                coherent = () => ReferenceEquals(owner.Child, first) && ReferenceEquals(first.VisualParent, owner)
                    && ReferenceEquals(first.DataContext, contextB);
                break;
            case "warm-empty-context":
                operation = () => { owner.DataContext = contextA; owner.DataContext = contextB; };
                coherent = () => ReferenceEquals(owner.DataContext, contextB) && owner.Child is null;
                break;
            case "cached-measure-arrange":
            case "invalidated-measure-arrange":
                owner.Child = first;
                owner.Measure(constraint);
                owner.Arrange(bounds);
                operation = name == "cached-measure-arrange"
                    ? () => { owner.Measure(constraint); owner.Arrange(bounds); }
                    : () => { owner.InvalidateMeasure(); owner.Measure(constraint); owner.Arrange(bounds); };
                coherent = () => owner.IsMeasureValid && owner.IsArrangeValid && first.IsMeasureValid && first.IsArrangeValid
                    && first.DesiredSize.Width == 10 && first.DesiredSize.Height == 6;
                break;
            case "foreign-thread":
                return CheckForeignThread(owner, first);
            default:
                throw new ArgumentException("Unknown case: " + name);
        }

        for (var index = 0; index < Warmup; index++)
        {
            operation();
        }

        if (!coherent())
        {
            throw new InvalidOperationException("Warmup coherence failed: " + name);
        }

        var thread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        _ = Stopwatch.GetTimestamp();
        var bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++)
        {
            operation();
        }

        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;
        var collected0 = GC.CollectionCount(0) - gen0;
        var valid = coherent() && thread == Environment.CurrentManagedThreadId;
        if (name == "allocation-gc-positive-control")
        {
            valid &= allocated >= (long)Iterations * 65536 && collected0 > 0;
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            name, measured = true, warmup = Warmup, iterations = Iterations, allocatedBytes = allocated,
            bytesPerOperation = (double)allocated / Iterations, elapsedTicks = elapsed,
            stopwatchFrequency = Stopwatch.Frequency, gen0 = collected0,
            gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2,
            thread, coherent = valid,
            attachedLogicalParentIsOwner = ReferenceEquals(first.Parent, owner),
            result = valid ? 31 : 0
        }));
        GC.KeepAlive(owner);
        GC.KeepAlive(first);
        GC.KeepAlive(second);
        return valid ? 0 : 1;
    }

    private static int CheckForeignThread(Border owner, Border child)
    {
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                owner.Child = child;
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        var completed = worker.Join(TimeSpan.FromSeconds(10));
        var valid = completed && failure is InvalidOperationException && owner.Child is null && child.VisualParent is null;
        Console.WriteLine(JsonSerializer.Serialize(new { name = "foreign-thread", completed, rejected = failure?.GetType().FullName, coherent = valid, result = valid ? 31 : 0 }));
        return valid ? 0 : 1;
    }
}
