using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Windows;

/// <summary>Ordinary WPF sealing queries shared unchanged by genuine and source-SDK builds.</summary>
public static class DependencyObjectSealingCalls
{
    private static object? _sink;

    public static int ExistingFreeze()
    {
        var owner = new Node();
        owner.Freeze();
        return owner.IsFrozen ? 31 : 1;
    }

    public static int OrdinaryAndFrozenState()
    {
        var ordinary = new DependencyObject();
        var owner = new Node();
        DependencyObject asBase = owner;
        if (ordinary.IsSealed || owner.IsSealed || asBase.IsSealed) return 1;
        owner.Freeze();
        return owner.IsSealed && asBase.IsSealed && owner.IsFrozen ? 31 : 1;
    }

    public static int CloneStates()
    {
        var owner = new Node();
        owner.SetValue(Node.ValueProperty, 1);
        owner.Freeze();
        var mutable = owner.Clone();
        var mutableCurrent = owner.CloneCurrentValue();
        var frozen = mutable.GetAsFrozen();
        var frozenCurrent = mutableCurrent.GetCurrentValueAsFrozen();
        return !mutable.IsSealed && !mutableCurrent.IsSealed && frozen.IsSealed && frozenCurrent.IsSealed && owner.IsSealed ? 31 : 1;
    }

    public static int FailedFreezeState()
    {
        var owner = new RefusingNode();
        try
        {
            owner.Freeze();
            return 1;
        }
        catch (InvalidOperationException)
        {
            owner.SetValue(Node.ValueProperty, 1);
            return !owner.IsSealed && !owner.IsFrozen && Equals(owner.GetValue(Node.ValueProperty), 1) ? 31 : 1;
        }
    }

    public static int ForeignFrozenState()
    {
        var owner = new Node();
        owner.Freeze();
        var sealedState = false;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { sealedState = ((DependencyObject)owner).IsSealed; }
            catch (Exception exception) { failure = exception; }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(5))) throw new TimeoutException("Foreign sealing query did not finish.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
        return sealedState && failure is null ? 31 : 1;
    }

    public static object Measure(string name)
    {
        var ordinary = new DependencyObject();
        ordinary.SetValue(Node.ValueProperty, 1);
        var frozen = new Node();
        frozen.Freeze();
        Action action = name switch
        {
            "construction" => () => _sink = new DependencyObject(),
            "get-value" => () => _sink = ordinary.GetValue(Node.ValueProperty),
            "ordinary-status" => () => _sink = ordinary.IsSealed ? null : ordinary,
            "frozen-status" => () => _sink = frozen.IsSealed ? frozen : null,
            "allocation-control" => () => _sink = new byte[4096],
            _ => throw new ArgumentException("Unknown measurement.", nameof(name)),
        };
        for (var index = 0; index < 128; index++) action();
        const int Iterations = 4096;
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) action();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, iterations = Iterations, bytes, bytesPerOperation = bytes / (double)Iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null };
    }

    private class Node : Freezable
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Node));
        protected override Freezable CreateInstanceCore() => new Node();
    }

    private sealed class RefusingNode : Node
    {
        protected override Freezable CreateInstanceCore() => new RefusingNode();
        protected override bool FreezeCore(bool isChecking) => false;
    }
}
