using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;

    private static int Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Use <immutable-runtime-directory> <content|user>-<fe|hidden-fce>-context.");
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
        if (name is not ("content-fe-context" or "user-fe-context" or "content-hidden-fce-context" or "user-hidden-fce-context"))
            throw new ArgumentException("Unknown context case: " + name);
        var logicalHookAvailable = typeof(ContentControl).GetMethod("OnContentChanged", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(object), typeof(object)]) is not null;
        var nonvisual = name.Contains("hidden-fce", StringComparison.Ordinal);
        if (nonvisual && !logicalHookAvailable)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, reason = "Logical content hook absent; template-hidden FCE inheritance is unavailable in this baseline." }));
            return 0;
        }
        ContentControl owner = name.StartsWith("user-", StringComparison.Ordinal) ? new UserControl() : new ContentControl();
        DependencyObject child = nonvisual ? new FrameworkContentElement() : new FrameworkElement();
        if (nonvisual) owner.ContentTemplate = new DataTemplate();
        owner.Content = child;
        var contextA = new object();
        var contextB = new object();
        var coherent = true;
        void Operation()
        {
            owner.DataContext = contextA;
            coherent &= ReferenceEquals(child.GetValue(FrameworkElement.DataContextProperty), contextA);
            owner.DataContext = contextB;
            coherent &= ReferenceEquals(child.GetValue(FrameworkElement.DataContextProperty), contextB);
        }
        for (var index = 0; index < Warmup; index++) Operation();
        if (!coherent) throw new InvalidOperationException("Retained content context failed during warmup.");
        var ownerThread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) Operation();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var logicalParent = child is FrameworkElement element ? element.Parent : ((FrameworkContentElement)child).Parent;
        var visualOwned = child is Visual visual && ReferenceEquals(VisualTreeHelper.GetParent(visual), owner);
        coherent &= ReferenceEquals(owner.Content, child) && ReferenceEquals(owner.DataContext, contextB)
            && ReferenceEquals(child.GetValue(FrameworkElement.DataContextProperty), contextB) && ownerThread == Environment.CurrentManagedThreadId;
        coherent &= nonvisual ? logicalHookAvailable && ReferenceEquals(logicalParent, owner) : visualOwned;
        if (logicalHookAvailable) coherent &= ReferenceEquals(logicalParent, owner);
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, ownerType = owner.GetType().FullName, childType = child.GetType().FullName, logicalHookAvailable, logicalParentIsOwner = ReferenceEquals(logicalParent, owner), visualOwned, templateHidden = nonvisual, warmup = Warmup, iterations = Iterations, allocatedBytes = allocated, bytesPerPair = (double)allocated / Iterations, gen0 = GC.CollectionCount(0) - gen0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2, elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, ownerThread, coherent, result = coherent ? 31 : 0 }));
        GC.KeepAlive(owner);
        GC.KeepAlive(child);
        return coherent ? 0 : 1;
    }
}
