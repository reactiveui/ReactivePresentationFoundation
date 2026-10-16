using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

public static class CurrentChangingCosts
{
    private const int Iterations = 10_000;
    private const int Warmup = 128;
    private const int PositiveBytes = 4_096;
    private static object? _escape;

    // No static field references a missing CurrentChanging type, so this entry
    // can run on the before closure using the exact same physical actor binary.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Retained()
    {
        var rows = new List<Metric>();
        var value = new TwoBooleanControl(true);
        var owner = new DependencyObject();
        var property = DependencyProperty.Register("CurrentChangingCost", typeof(int), typeof(CurrentChangingCosts), new PropertyMetadata(19));
        rows.Add(Measure("PrivateTwoBoolConstructor", static () => { _escape = new TwoBooleanControl(true); return 1; }));
        rows.Add(Measure("PrivateTwoBoolRead", () => value.IsCancelable && !value.Cancel ? 1 : 0));
        rows.Add(Measure("PrivateTwoBoolSetPair", () => { value.Cancel = true; value.Cancel = false; return value.Cancel ? 0 : 1; }));
        rows.Add(Measure("DependencyObjectConstructor", static () => { _escape = new DependencyObject(); return 1; }));
        rows.Add(Measure("DependencyObjectGetValue", () => owner.GetValue(property) is int number && number == 19 ? 1 : 0));
        rows.Add(Measure("EscapingObjectPositive", static () => { _escape = new object(); return 1; }));
        rows.Add(Measure("EscapingArrayPositive", static () => { _escape = new byte[PositiveBytes]; return 1; }));
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Same-actor retained comparable private two-bool control and existing RPF allocation controls; no WPF execution or native-equivalence claim", rows }));
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Current()
    {
        var rows = new List<Metric>();
        var value = new CurrentChangingEventArgs();
        var nonCancelable = new CurrentChangingEventArgs(false);
        CurrentChangingEventHandler handler = static (_, e) => e.Cancel = true;
        rows.Add(Measure("CurrentChangingDefaultConstructor", static () => { _escape = new CurrentChangingEventArgs(); return 1; }));
        rows.Add(Measure("CurrentChangingTrueConstructor", static () => { _escape = new CurrentChangingEventArgs(isCancelable: true); return 1; }));
        rows.Add(Measure("CurrentChangingFalseConstructor", static () => { _escape = new CurrentChangingEventArgs(isCancelable: false); return 1; }));
        rows.Add(Measure("CurrentChangingIsCancelable", () => value.IsCancelable ? 1 : 0));
        rows.Add(Measure("CurrentChangingCancelRead", () => value.Cancel ? 0 : 1));
        rows.Add(Measure("CurrentChangingSetPair", () => { value.Cancel = true; value.Cancel = false; return value.Cancel ? 0 : 1; }));
        rows.Add(Measure("NonCancelableFalsePortablePolicy", () => { nonCancelable.Cancel = false; return nonCancelable.Cancel ? 0 : 1; }));
        rows.Add(Measure("CurrentChangingDelegateInvoke", () => { handler(sender: null, e: value); return value.Cancel ? 1 : 0; }));
        rows.Add(Measure("EscapingObjectPositive", static () => { _escape = new object(); return 1; }));
        rows.Add(Measure("EscapingArrayPositive", static () => { _escape = new byte[PositiveBytes]; return 1; }));
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Post-only actual RPF primitive costs; false setter is an explicit native-unverified portable policy", rows }));
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Metric Measure(string name, Func<int> operation)
    {
        for (var index = 0; index < Warmup; index++) if (operation() != 1) throw new InvalidOperationException("Warmup behavior failed: " + name);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var observed = 0;
        for (var index = 0; index < Iterations; index++) observed += operation();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (observed != Iterations) throw new InvalidOperationException("Measured behavior failed: " + name);
        return new Metric(name, Iterations, Warmup, allocated, (double)allocated / Iterations, observed);
    }

    private sealed record Metric(string Name, int Iterations, int Warmup, long AllocatedBytes, double BytesPerOperation, int Observed);

    private sealed class TwoBooleanControl
    {
        private readonly bool _isCancelable;
        private bool _cancel;
        public TwoBooleanControl(bool isCancelable) => _isCancelable = isCancelable;
        public bool IsCancelable => _isCancelable;
        public bool Cancel
        {
            get => _cancel;
            set
            {
                if (value && !_isCancelable) throw new InvalidOperationException("Control cancellation is not permitted.");
                _cancel = value;
            }
        }
    }
}
