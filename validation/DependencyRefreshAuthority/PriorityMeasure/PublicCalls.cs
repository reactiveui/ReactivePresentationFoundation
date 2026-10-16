using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;

public static class RefreshAuthorityCalls
{
    private static readonly object One = 1;
    private static readonly object Two = 2;
    private static object? _sink;

    public static object Measure(string name)
    {
        var owner = new Owner();
        var other = new Owner();
        owner.SetValue(Owner.ValueProperty, One);
        other.SetValue(Owner.ValueProperty, One);
        if (name == "current") owner.SetCurrentValue(Owner.ValueProperty, Two);
        if (name == "style-unmasked") owner.ClearValue(Owner.ValueProperty);
        var depth = name.StartsWith("depth-", StringComparison.Ordinal) ? int.Parse(name[6..], System.Globalization.CultureInfo.InvariantCulture) : 1;
        Action action = name switch
        {
            "construction" => () => _sink = new DependencyObject(),
            "get-value" => () => _sink = owner.GetValue(Owner.ValueProperty),
            "set-value" or "equal" => () => owner.SetValue(Owner.ValueProperty, One),
            "clear-pair" => () => { owner.SetValue(Owner.ValueProperty, One); owner.ClearValue(Owner.ValueProperty); },
            "style-set" or "style-unmasked" => () => owner.SetStyle(Two),
            "style-clear-pair" => () => { owner.SetStyle(Two); owner.ClearStyle(); },
            "template-set" => () => owner.SetTemplate(Two),
            "inherited-set" => () => owner.SetInherited(Two),
            "current" => () => owner.SetCurrentValue(Owner.ValueProperty, Two),
            "coerce" => () => owner.CoerceValue(Owner.ValueProperty),
            "initialize" => () => { var fresh = new Owner(); fresh.SetValue(Owner.ValueProperty, One); _sink = fresh; },
            "unrelated-owner" => () => { owner.NestedOwner = other; owner.CoerceValue(Owner.ValueProperty); },
            "unrelated-property" => () => { owner.NestedProperty = true; owner.CoerceValue(Owner.ValueProperty); },
            "allocation-control" => () => _sink = new byte[4096],
            _ when name.StartsWith("depth-", StringComparison.Ordinal) => () => { owner.Remaining = depth - 1; owner.CoerceValue(Owner.ValueProperty); },
            _ => throw new ArgumentException("Unknown measurement.", nameof(name)),
        };
        for (var index = 0; index < 128; index++) action();
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < 4096; index++) action();
        var ticks = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, iterations = 4096, bytes, bytesPerOperation = bytes / 4096d, elapsedTicks = ticks, frequency = Stopwatch.Frequency, sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null, publicationStackBytes = StackSize("ValuePublication"), sourceStampStackBytes = StackSize("CurrentValueSourceStamp"), currentRequestShallowBytes = Size("CurrentValueRequest"), frameShallowBytes = Size("ValuePublicationPhase") };
    }

    private static int? StackSize(string name)
    {
        var type = typeof(DependencyObject).Assembly.GetType("System.Windows.DependencyObject+" + name);
        return type is null ? null : (int)typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf))!.MakeGenericMethod(type).Invoke(null, null)!;
    }

    private static long? Size(string name)
    {
        var type = typeof(DependencyObject).Assembly.GetType("System.Windows.DependencyObject+" + name);
        if (type is null) return null;
        var warm = RuntimeHelpers.GetUninitializedObject(type);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var instance = RuntimeHelpers.GetUninitializedObject(type);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(instance);
        GC.KeepAlive(warm);
        return bytes;
    }

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new PropertyMetadata(0, null, static (owner, value) => ((Owner)owner).Coerce(value)));
        public static readonly DependencyProperty OtherProperty = DependencyProperty.Register("Other", typeof(int), typeof(Owner), new PropertyMetadata(0));
        public void SetStyle(object value) => SetStyleValue(ValueProperty, value);
        public void ClearStyle() => ClearStyleValue(ValueProperty);
        public void SetTemplate(object value) => SetTemplateValue(ValueProperty, value);
        public void SetInherited(object value) => SetInheritedValue(ValueProperty, value);
        public int Remaining { get; set; }
        public Owner? NestedOwner { get; set; }
        public bool NestedProperty { get; set; }
        private object? Coerce(object? value)
        {
            if (Remaining > 0) { Remaining--; CoerceValue(ValueProperty); }
            if (NestedOwner is { } other) { NestedOwner = null; other.CoerceValue(ValueProperty); }
            if (NestedProperty) { NestedProperty = false; CoerceValue(OtherProperty); }
            return value;
        }
    }
}
