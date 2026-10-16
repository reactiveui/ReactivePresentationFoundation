using System.Windows;

public static class RefreshAuthorityCalls
{
    public static object CoerceNestedLocalSet()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.CoerceValue(dp: Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object CoerceNestedLocalClear()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = () => owner.ClearValue(dp: Owner.ValueProperty);
        owner.CoerceValue(dp: Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object RawSetNestedLocalSetDuringCoercion()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 0);
        owner.Coercing = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.SetValue(dp: Owner.ValueProperty, value: 1);
        return Snapshot(owner);
    }

    public static object FirstSetNestedLocalSetDuringInitialization()
    {
        var owner = new Owner();
        owner.Coercing = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.SetValue(dp: Owner.ValueProperty, value: 1);
        return Snapshot(owner);
    }

    public static object AcceptedRawWriteAfterNestedValidationControl()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 0);
        Owner.Validating = () => owner.SetValue(Owner.ValueProperty, 2);
        try { owner.SetValue(dp: Owner.ValueProperty, value: 1); }
        finally { Owner.Validating = null; }
        return Snapshot(owner);
    }

    public static object RejectedNestedRequestControl()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = () => Reject(owner);
        owner.CoerceValue(dp: Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object AcceptedThenRejectedNestedRequests()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = () => { owner.SetValue(Owner.ValueProperty, 2); Reject(owner); };
        owner.CoerceValue(dp: Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object UnrelatedTargetControl()
    {
        var owner = new Owner();
        var other = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = () => other.SetValue(Owner.ValueProperty, 2);
        owner.CoerceValue(dp: Owner.ValueProperty);
        return new { owner = Snapshot(owner), other = Snapshot(other) };
    }

    public static object UnrelatedPropertyControl()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = () => owner.SetValue(Owner.OtherProperty, 2);
        owner.CoerceValue(dp: Owner.ValueProperty);
        return new { primary = Snapshot(owner), other = owner.GetValue(Owner.OtherProperty) };
    }

    public static object NestedFirstExceptionControl()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        var original = new InvalidOperationException("Original accepted nested callback failure.");
        owner.Changed = () => throw original;
        owner.Coercing = () => owner.SetValue(Owner.ValueProperty, 2);
        Exception? failure = null;
        try { owner.CoerceValue(dp: Owner.ValueProperty); }
        catch (InvalidOperationException exception) { failure = exception; }
        return new { firstExceptionPreserved = ReferenceEquals(failure, original), state = Snapshot(owner) };
    }

    public static object EqualityNestedLocalSet()
    {
        var owner = new EqualityOwner();
        var previous = new Value("previous");
        var requested = new Value("requested");
        var winner = new Value("nested-winner");
        owner.SetValue(EqualityOwner.ValueProperty, previous);
        previous.Equaling = () => owner.SetValue(EqualityOwner.ValueProperty, winner);
        owner.SetValue(EqualityOwner.ValueProperty, requested);
        return new { raw = ((Value?)owner.ReadLocalValue(EqualityOwner.ValueProperty))?.Name, effective = ((Value?)owner.GetValue(EqualityOwner.ValueProperty))?.Name };
    }

    private static object Snapshot(Owner owner) => new
    {
        rawUnset = ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue),
        raw = ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue) ? null : owner.ReadLocalValue(Owner.ValueProperty),
        effective = owner.GetValue(Owner.ValueProperty),
        transitions = owner.Transitions.ToArray(),
    };

    private static void Reject(Owner owner)
    {
        try { owner.SetValue(Owner.ValueProperty, -1); }
        catch (ArgumentException) { }
    }

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(int), typeof(Owner),
            new PropertyMetadata(0, static (owner, change) => ((Owner)owner).OnChanged(change), static (owner, value) => ((Owner)owner).Coerce(value)),
            static value => Validate(value));
        public static readonly DependencyProperty OtherProperty = DependencyProperty.Register("Other", typeof(int), typeof(Owner), new PropertyMetadata(0));
        public static Action? Validating { get; set; }
        public Action? Coercing { get; set; }
        public Action? Changed { get; set; }
        public List<object?[]> Transitions { get; } = [];
        private static bool Validate(object? value)
        {
            var callback = Validating;
            Validating = null;
            callback?.Invoke();
            return value is int integer && integer >= 0;
        }
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            callback?.Invoke();
            return value;
        }
        private void OnChanged(DependencyPropertyChangedEventArgs change)
        {
            Transitions.Add([change.OldValue, change.NewValue]);
            var callback = Changed;
            Changed = null;
            callback?.Invoke();
        }
    }

    private sealed class EqualityOwner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(Value), typeof(EqualityOwner), new PropertyMetadata(null));
    }

    private sealed class Value(string name)
    {
        public string Name { get; } = name;
        public Action? Equaling { get; set; }
        public override bool Equals(object? other)
        {
            var callback = Equaling;
            Equaling = null;
            callback?.Invoke();
            return ReferenceEquals(this, other);
        }
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
}
