using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Documents;

namespace FceNameServices.Cost;

// Genuine-reference allocation actor. Compile/freeze BEFORE the candidate product;
// reflection reports absent before methods rather than inventing a zero-cost result.
public static class Calls
{
    private const int Warmup = 1000;
    private const int Iterations = 10000;
    private static readonly object Payload = new();
    private static object? _sink;

    public static int Run()
    {
        var constructor = Measure(static () => _sink = new FrameworkContentElement());
        var self = new Paragraph();
        var child = new Run();
        var parent = new Paragraph(child);
        var selfScope = new NameScope();
        var parentScope = new NameScope();
        NameScope.SetNameScope(self, selfScope);
        NameScope.SetNameScope(parent, parentScope);
        selfScope.RegisterName("value", Payload);
        parentScope.RegisterName("value", Payload);
        var find = typeof(FrameworkContentElement).GetMethod(nameof(FrameworkContentElement.FindName), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            ?.CreateDelegate<Func<FrameworkContentElement, string?, object?>>();
        var register = typeof(FrameworkContentElement).GetMethod(nameof(FrameworkContentElement.RegisterName), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            ?.CreateDelegate<Action<FrameworkContentElement, string?, object?>>();
        var unregister = typeof(FrameworkContentElement).GetMethod(nameof(FrameworkContentElement.UnregisterName), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            ?.CreateDelegate<Action<FrameworkContentElement, string?>>();
        double? firstLookup = null;
        double? selfLookup = null;
        double? inheritedLookup = null;
        double? missingLookup = null;
        double? mutationPair = null;
        var found = true;
        if (find is not null)
        {
            var beforeFirst = GC.GetAllocatedBytesForCurrentThread();
            var first = find(child, "value");
            firstLookup = GC.GetAllocatedBytesForCurrentThread() - beforeFirst;
            found = ReferenceEquals(first, Payload);
            selfLookup = Measure(() => _sink = find(self, "value"));
            inheritedLookup = Measure(() => _sink = find(child, "value"));
            missingLookup = Measure(() => _sink = find(child, "missing"));
        }

        if (register is not null && unregister is not null)
        {
            mutationPair = Measure(() =>
            {
                register(child, "temporary", Payload);
                unregister(child, "temporary");
            });
        }

        var positive = Measure(static () => _sink = new byte[256]);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            constructor,
            firstLookup,
            selfLookup,
            inheritedLookup,
            missingLookup,
            mutationPair,
            positive,
            found,
            scope = "Same genuine-reference actor;1000warmups/10000operations, no scope-change subscribers, allocation-only, before missing methods are null",
            actualPresentationFramework = typeof(FrameworkContentElement).Assembly.Location,
            privatePresentationFramework = AssemblyLoadContext.GetLoadContext(typeof(FrameworkContentElement).Assembly) != AssemblyLoadContext.Default,
            actualCoreLibrary = typeof(object).Assembly.Location,
            runtimeVersion = Environment.Version.ToString(),
        }));
        GC.KeepAlive(_sink);
        return found && positive > 0 ? 31 : 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Measure(Action action)
    {
        for (var iteration = 0; iteration < Warmup; iteration++)
        {
            action();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            action();
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Iterations;
    }
}
