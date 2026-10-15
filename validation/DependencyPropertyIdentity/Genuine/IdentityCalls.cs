using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;

/// <summary>Calls compiled against the actual Microsoft public reference assemblies.</summary>
public static class IdentityCalls
{
    private static object? _sink;
    private static int _registration;

    public static int Common()
    {
        var property = DependencyProperty.Register("Control", typeof(int), typeof(DependencyObject), new PropertyMetadata(0));
        var owner = new DependencyObject();
        owner.SetValue(property, 7);
        return Equals(owner.GetValue(property), 7) && property.IsValidValue(7) && !property.IsValidValue("7") ? 31 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Index()
    {
        var first = DependencyProperty.Register("First", typeof(int), typeof(DependencyObject));
        var second = DependencyProperty.Register("Second", typeof(int), typeof(DependencyObject));
        var index = first.GlobalIndex;
        var alias = first.AddOwner(typeof(AdditionalOwner));
        first.OverrideMetadata(typeof(DerivedOwner), new PropertyMetadata(2));
        var additional = new AdditionalOwner();
        additional.SetValue(alias, 3);
        return index == first.GlobalIndex && index == alias.GlobalIndex && index != second.GlobalIndex && Equals(new DerivedOwner().GetValue(first), 2) && Equals(additional.GetValue(first), 3) ? 31 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int TypeOnly()
    {
        var calls = 0;
        var property = DependencyProperty.Register("Checked", typeof(int), typeof(DependencyObject), new PropertyMetadata(0), value => { Interlocked.Increment(ref calls); return (int)value >= 0; });
        Interlocked.Exchange(ref calls, 0);
        var validType = property.IsValidType(-1);
        var wrongType = property.IsValidType("1");
        var noCallbacks = Volatile.Read(ref calls) == 0;
        var validValue = property.IsValidValue(-1);
        return validType && !wrongType && noCallbacks && !validValue && Volatile.Read(ref calls) == 1 ? 31 : 1;
    }

    public static int Representations()
    {
        var property = DependencyProperty.Register("Representation", typeof(object), typeof(DependencyObject));
        object boxed = property;
        return property.ToString() == property.Name && boxed.ToString() == property.Name && property.GetHashCode() == boxed.GetHashCode() ? 31 : 1;
    }

    public static object Measure(string name)
    {
        var property = DependencyProperty.Register("Observed", typeof(int), typeof(DependencyObject), new PropertyMetadata(0), value => (int)value >= 0);
        var owner = new DependencyObject();
        owner.SetValue(property, 7);
        object seven = 7;
        Action operation = name switch
        {
            "object-construction" => () => _sink = new DependencyObject(),
            "get-value" => () => _sink = owner.GetValue(property),
            "valid-value" => () => _sink = property.IsValidValue(seven) ? property : null,
            "registration" => () => _sink = DependencyProperty.Register("Observed" + _registration++, typeof(int), typeof(DependencyObject), new PropertyMetadata(0)),
            "type-only" => () => _sink = property.IsValidType(seven) ? property : null,
            "index" => () => { if (property.GlobalIndex < 0) throw new InvalidOperationException(); _sink = property; },
            "representations" => () => { _ = property.GetHashCode(); _sink = property.ToString(); },
            "allocation-control" => () => _sink = new byte[4096],
            _ => throw new ArgumentException("Unknown measurement.", nameof(name)),
        };
        const int iterations = 4096;
        for (var index = 0; index < 128; index++) operation();
        var thread = Environment.CurrentManagedThreadId;
        var generation = GC.CollectionCount(0);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) operation();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        return new { name, iterations, bytes, bytesPerOperation = bytes / (double)iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, generation0Collections = GC.CollectionCount(0) - generation, sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null };
    }

    private class DerivedOwner : DependencyObject;
    private sealed class AdditionalOwner : DependencyObject;
}
