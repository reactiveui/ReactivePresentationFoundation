using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
return Run();

[MethodImpl(MethodImplOptions.NoInlining)]
static int Run()
{
    const int iterations = 10000;
    var rows = new List<object>();
    var hasFeature = typeof(RelativeSource).BaseType?.FullName == "System.Windows.Markup.MarkupExtension";
    Measure("positive-object-control", static () => GC.KeepAlive(new object()));
    Measure("ordinary-items-control-construction", static () => GC.KeepAlive(new ItemsControl()));
    var observer = typeof(Binding).Assembly.GetType("System.Windows.Data.BindingValueObserver", true)!;
    Measure("observer-storage", () => GC.KeepAlive(RuntimeHelpers.GetUninitializedObject(observer)));
    var ownership = new List<object>();
    if (hasFeature) Feature(rows, ownership);
    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, hasFeature, rows, ownership, owner = typeof(Binding).Assembly.Location, scope = "Own managed allocation/lifetime controls; relative feature-only rows have no operational before counterpart. Shared-host elapsed ticks are deliberately omitted." }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;

    void Measure(string name, Action action)
    {
        for (var index = 0; index < 1000; index++) action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < iterations; index++) action();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        rows.Add(new { name, iterations, bytes, bytesPerOperation = (double)bytes / iterations });
    }
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Feature(List<object> rows, List<object> ownership)
{
    const int iterations = 1000;
    var registerMethod = typeof(ItemsControl).GetMethod("RegisterRelativeSource", BindingFlags.NonPublic | BindingFlags.Instance)!;
    var notifyMethod = typeof(ItemsControl).GetMethod("NotifyRelativeSourceContextChanged", BindingFlags.NonPublic | BindingFlags.Instance)!;
    EventHandler handler = static (_, _) => { };
    var warmOwner = new ItemsControl();
    var register = registerMethod.CreateDelegate<Func<EventHandler, IDisposable>>(warmOwner);
    using var warmRegistration = register(handler);
    var notify = notifyMethod.CreateDelegate<Action>(warmOwner);
    for (var index = 0; index < iterations; index++) notify();
    var warmBefore = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < iterations; index++) notify();
    var warmBytes = GC.GetAllocatedBytesForCurrentThread() - warmBefore;
    rows.Add(new { name = "warm-private-committed-delivery", iterations, bytes = warmBytes });
    var owners = new ItemsControl[iterations];
    var factories = new Func<EventHandler, IDisposable>[iterations];
    var subscriptions = new IDisposable[iterations];
    for (var index = 0; index < iterations; index++)
    {
        owners[index] = new();
        factories[index] = registerMethod.CreateDelegate<Func<EventHandler, IDisposable>>(owners[index]);
    }
    var firstBefore = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < iterations; index++) subscriptions[index] = factories[index](handler);
    var firstBytes = GC.GetAllocatedBytesForCurrentThread() - firstBefore;
    rows.Add(new { name = "first-private-registration", iterations, bytes = firstBytes, bytesPerOperation = (double)firstBytes / iterations });
    for (var index = 0; index < iterations; index++) subscriptions[index].Dispose();
    var helper = typeof(Binding).Assembly.GetType("System.Windows.Data.BindingValueObserver+RelativeContextSubscription", true)!;
    for (var index = 0; index < iterations; index++) GC.KeepAlive(RuntimeHelpers.GetUninitializedObject(helper));
    var helperBefore = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < iterations; index++) GC.KeepAlive(RuntimeHelpers.GetUninitializedObject(helper));
    var helperBytes = GC.GetAllocatedBytesForCurrentThread() - helperBefore;
    rows.Add(new { name = "relative-context-helper-storage", iterations, bytes = helperBytes });
    var (owner, target) = BoundPreviousTarget();
    Collect();
    var positiveAlive = target.IsAlive;
    owner.Items.RemoveAt(1);
    owner.Measure(new(200, 200));
    Collect();
    var removedAlive = target.IsAlive;
    GC.KeepAlive(owner);
    if (!positiveAlive || removedAlive) throw new InvalidOperationException("Actual previous-data target lifetime control failed.");
    ownership.Add(new { mode = "actual-previous-data-target", positiveAttachedAlive = positiveAlive, removedTargetAlive = removedAlive });
    GC.KeepAlive(owners);
}

[MethodImpl(MethodImplOptions.NoInlining)]
static (ItemsControl Owner, WeakReference Target) BoundPreviousTarget()
{
    var target = new Border();
    var owner = new ItemsControl();
    owner.Items.Add(new Border { Width = 17 });
    owner.Items.Add(target);
    owner.Measure(new(200, 200));
    target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width)) { RelativeSource = RelativeSource.PreviousData });
    return (owner, new(target));
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Collect()
{
    for (var index = 0; index < 3; index++)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
