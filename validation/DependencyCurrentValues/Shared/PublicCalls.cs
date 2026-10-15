using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Animation;

/// <summary>Unchanged WPF callers for source-preserving current values and allocation observations.</summary>
public static class DependencyCurrentValueCalls
{
    private static readonly object BaseValue = 10;
    private static readonly object CurrentValue = 20;
    private static readonly DependencyProperty[] Properties = Enumerable.Range(0, 256)
        .Select(index => DependencyProperty.RegisterAttached("AllocationValue" + index, typeof(int), typeof(DependencyCurrentValueCalls))).ToArray();
    private static object? _sink;

    public static int ExistingLocalControl()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, BaseValue);
        return Equals(owner.GetValue(Owner.ValueProperty), BaseValue) && Equals(owner.ReadLocalValue(Owner.ValueProperty), BaseValue) ? 31 : 1;
    }

    public static int LocalSourcePreserved()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, BaseValue);
        owner.SetCurrentValue(dp: Owner.ValueProperty, value: CurrentValue);
        return Equals(owner.GetValue(Owner.ValueProperty), CurrentValue) && Equals(owner.ReadLocalValue(Owner.ValueProperty), BaseValue) ? 31 : 1;
    }

    public static int StyleSourcePreserved()
    {
        var owner = new TextBlock { Style = new Style(typeof(TextBlock)) { Setters = { new Setter(TextBlock.TextProperty, "style") } } };
        owner.SetCurrentValue(dp: TextBlock.TextProperty, value: "current");
        return owner.Text == "current" && ReferenceEquals(owner.ReadLocalValue(TextBlock.TextProperty), DependencyProperty.UnsetValue) ? 31 : 1;
    }

    public static int DefaultSourcePreserved()
    {
        var owner = new Owner();
        owner.SetCurrentValue(dp: Owner.ValueProperty, value: CurrentValue);
        return Equals(owner.GetValue(Owner.ValueProperty), CurrentValue) && ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue)
            && owner.GetLocalValueEnumerator().Count == 0 && !owner.SerializeValue() ? 31 : 1;
    }

    public static int NullAndDefaultEqual()
    {
        var owner = new Owner();
        owner.SetCurrentValue(dp: Owner.ValueProperty, value: BaseValue);
        owner.SetCurrentValue(dp: Owner.ReferenceProperty, value: null);
        return Equals(owner.GetValue(Owner.ValueProperty), BaseValue) && owner.GetValue(Owner.ReferenceProperty) is null
            && owner.GetLocalValueEnumerator().Count == 0 && !owner.SerializeValue() ? 31 : 1;
    }

    public static int CloneOrigins()
    {
        var owner = new FrozenOwner();
        owner.SetValue(FrozenOwner.ValueProperty, BaseValue);
        owner.SetCurrentValue(dp: FrozenOwner.ValueProperty, value: CurrentValue);
        var clone = owner.Clone();
        var current = owner.CloneCurrentValue();
        var frozen = owner.GetAsFrozen();
        var frozenCurrent = owner.GetCurrentValueAsFrozen();
        return Equals(clone.GetValue(FrozenOwner.ValueProperty), BaseValue) && Equals(frozen.GetValue(FrozenOwner.ValueProperty), BaseValue)
            && Equals(current.GetValue(FrozenOwner.ValueProperty), CurrentValue) && Equals(frozenCurrent.GetValue(FrozenOwner.ValueProperty), CurrentValue)
            && frozen.IsFrozen && frozenCurrent.IsFrozen && !owner.IsFrozen ? 31 : 1;
    }

    public static int BindingIdentity()
    {
        var source = new Source { Text = "binding" };
        var target = new TextBlock();
        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(Source.Text)) { Source = source, Mode = BindingMode.OneTime });
        target.SetCurrentValue(dp: TextBlock.TextProperty, value: "current");
        source.Text = "silent";
        return target.Text == "current" && ReferenceEquals(expression, target.GetBindingExpression(TextBlock.TextProperty)) ? 31 : 1;
    }

    public static object ObserveAnimationBase()
    {
        var owner = new AnimatedOwner();
        owner.SetValue(AnimatedOwner.ValueProperty, 10d);
        owner.SetCurrentValue(dp: AnimatedOwner.ValueProperty, value: 20d);
        return new { effective = owner.GetValue(AnimatedOwner.ValueProperty), animationBase = owner.GetAnimationBaseValue(AnimatedOwner.ValueProperty), local = owner.ReadLocalValue(AnimatedOwner.ValueProperty) };
    }

    public static object ObserveCoercionFailure()
    {
        var owner = new ThrowingOwner();
        owner.SetValue(ThrowingOwner.ValueProperty, BaseValue);
        owner.Throw = true;
        string? failure = null;
        try { owner.SetCurrentValue(dp: ThrowingOwner.ValueProperty, value: CurrentValue); }
        catch (InvalidOperationException exception) { failure = exception.Message; }
        owner.Throw = false;
        var before = owner.GetValue(ThrowingOwner.ValueProperty);
        owner.CoerceValue(dp: ThrowingOwner.ValueProperty);
        return new { failure, before, after = owner.GetValue(ThrowingOwner.ValueProperty), local = owner.ReadLocalValue(ThrowingOwner.ValueProperty) };
    }

    public static object Measure(string name)
    {
        var warm = new Owner();
        warm.SetCurrentValue(Owner.ValueProperty, CurrentValue);
        var owner = new Owner();
        var count = name.StartsWith("first-modifier-", StringComparison.Ordinal) ? int.Parse(name["first-modifier-".Length..], System.Globalization.CultureInfo.InvariantCulture) : 0;
        if (count > 0) owner.SetValue(Owner.ValueProperty, BaseValue);
        for (var index = 1; index < count; index++) owner.SetValue(Properties[index], BaseValue);
        if (name is "get-value" or "warm-replacement") owner.SetValue(Owner.ValueProperty, BaseValue);
        if (name == "warm-replacement") owner.SetCurrentValue(Owner.ValueProperty, CurrentValue);
        Action action = name switch
        {
            "construction" => () => _sink = new DependencyObject(),
            "get-value" => () => _sink = owner.GetValue(Owner.ValueProperty),
            "warm-replacement" => () => owner.SetCurrentValue(Owner.ValueProperty, CurrentValue),
            "allocation-control" => () => _sink = new byte[4096],
            _ when name.StartsWith("first-modifier-", StringComparison.Ordinal) => () => owner.SetCurrentValue(Owner.ValueProperty, CurrentValue),
            _ => throw new ArgumentException("Unknown measurement.", nameof(name)),
        };
        var iterations = name.StartsWith("first-modifier-", StringComparison.Ordinal) ? 1 : 4096;
        if (iterations > 1) for (var index = 0; index < 128; index++) action();
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) action();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, iterations, bytes, bytesPerOperation = bytes / (double)iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null };
    }

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new PropertyMetadata(10));
        public static readonly DependencyProperty ReferenceProperty = DependencyProperty.Register("Reference", typeof(object), typeof(Owner), new PropertyMetadata("default"));
        public bool SerializeValue() => ShouldSerializeProperty(dp: ValueProperty);
    }

    private sealed class FrozenOwner : Freezable
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(FrozenOwner), new PropertyMetadata(10));
        protected override Freezable CreateInstanceCore() => new FrozenOwner();
    }

    private sealed class AnimatedOwner : Animatable
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(double), typeof(AnimatedOwner), new PropertyMetadata(10d));
        protected override Freezable CreateInstanceCore() => new AnimatedOwner();
    }

    private sealed class ThrowingOwner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(ThrowingOwner), new PropertyMetadata(10, null, static (owner, value) => ((ThrowingOwner)owner).Throw ? throw new InvalidOperationException("original coercion failure") : value));
        public bool Throw { get; set; }
    }

    private sealed class Source
    {
        public string Text { get; set; } = string.Empty;
    }
}
