using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media.Animation;

public static class RefreshAuthorityCalls
{
    private static object? _sink;
    public static object Measure(string mode)
    {
        var owner = new Owner();
        var clock = Animation().CreateClock();
        var held = new DoubleAnimation { BeginTime = null };
        var owners = new List<Owner>();
        var half = false;
        var inHook = false;
        void Seek() { half = !half; clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(half ? 500 : 0), TimeSeekOrigin.BeginTime); }
        if (mode.Contains("public32", StringComparison.Ordinal))
            for (var index = 0; index < 32; index++) clock.CurrentTimeInvalidated += static (_, _) => { };
        var count = mode.EndsWith("16", StringComparison.Ordinal) ? 16 : mode.EndsWith("1", StringComparison.Ordinal) ? 1 : 0;
        for (var index = 0; index < count; index++) { var participant = index == 0 ? owner : new Owner(); participant.ApplyAnimationClock(Owner.ValueProperty, clock); owners.Add(participant); }
        if (mode.StartsWith("active-", StringComparison.Ordinal)) owner.Hook = () => { if (inHook) return; inHook = true; try { Seek(); } finally { inHook = false; } };
        if (mode is "apply" or "hold" or "clone" or "clone-current") owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        if (mode == "cached-read") owner.SetValue(Owner.ValueProperty, Owner.Cached);
        Action action = mode switch
        {
            "construction" => () => _sink = new Owner(),
            "clock-construction" => () => _sink = Animation().CreateClock(),
            "default-read" or "cached-read" => () => _sink = owner.GetValue(Owner.ValueProperty),
            "tick" or "tick-public32" or "tick-1" or "tick-16" => Seek,
            "active-public32" or "active-16" => () => owner.CoerceValue(Owner.ValueProperty),
            "apply" => () => owner.ApplyAnimationClock(Owner.ValueProperty, clock),
            "begin" => () => owner.BeginAnimation(Owner.ValueProperty, Animation()),
            "hold" => () => owner.BeginAnimation(Owner.ValueProperty, held),
            "clone" => () => _sink = owner.Clone(),
            "clone-current" => () => _sink = owner.CloneCurrentValue(),
            "freeze" => () => { var fresh = new Owner(); fresh.Freeze(); _sink = fresh; },
            "allocation-control" => () => _sink = new byte[4096],
            _ => throw new ArgumentException("Unknown measurement", nameof(mode)),
        };
        for (var index = 0; index < 128; index++) action();
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < 2048; index++) action();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        var result = new { mode, warmups = 128, iterations = 2048, bytes, bytesPerOperation = bytes / 2048d, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, sameThread = thread == Environment.CurrentManagedThreadId, rawOwnerBytes = Shallow(typeof(Owner)), rawClockBytes = Shallow(typeof(AnimationClock)), ownerFields = typeof(Animatable).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.NonPublic).Length, clockFields = typeof(Clock).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.NonPublic).Length };
        owner.Hook = null;
        GC.KeepAlive(clock); GC.KeepAlive(owners); GC.KeepAlive(_sink);
        return result;
    }
    private static DoubleAnimation Animation() => new(0D, 100D, TimeSpan.FromSeconds(1));
    private static long Shallow(Type type)
    {
        for (var index = 0; index < 16; index++) _sink = RuntimeHelpers.GetUninitializedObject(type);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 128; index++) _sink = RuntimeHelpers.GetUninitializedObject(type);
        return (GC.GetAllocatedBytesForCurrentThread() - before) / 128;
    }
    private sealed class Owner : Animatable
    {
        internal static readonly object Cached = 30D;
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("AnimationCostValue", typeof(double), typeof(Owner), new PropertyMetadata(10D, null, static (target, value) => { ((Owner)target).Hook?.Invoke(); return value; }));
        internal Action? Hook { get; set; }
        protected override Freezable CreateInstanceCore() => new Owner();
    }
}
