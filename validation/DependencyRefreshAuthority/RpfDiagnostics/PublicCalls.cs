using System.Windows;

public static class RefreshAuthorityCalls
{
    public static object ProtectedRefreshNestedLocalSet()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.Refresh();
        return Snapshot(owner);
    }

    public static object EvaluateNestedLocalSet()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Evaluating = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.CoerceValue(Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object ResolveNestedLocalSet()
    {
        var owner = new Owner();
        owner.CoerceValue(Owner.ValueProperty);
        owner.DefaultGetting = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.CoerceValue(Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object InitialStorageResolveNestedLocalSet()
    {
        var owner = new Owner();
        owner.DefaultGetting = () => owner.SetValue(Owner.ValueProperty, 2);
        _ = owner.ObserveChanges(Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object InitialStorageCoercionNestedLocalSet()
    {
        var owner = new Owner();
        owner.Coercing = () => owner.SetValue(Owner.ValueProperty, 2);
        _ = owner.ObserveChanges(Owner.ValueProperty);
        return Snapshot(owner);
    }

    public static object OlderRawWriteAfterGetterControl()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 0);
        owner.Getting = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.SetValue(Owner.ValueProperty, 1);
        return Snapshot(owner);
    }

    public static object OlderLowerLayerRetainedUnderNewCurrentControl()
    {
        var owner = new Owner();
        owner.Getting = () => owner.SetCurrentValue(Owner.ValueProperty, 2);
        owner.SetStyle(1);
        owner.SetInherited(7);
        var beforeClear = Snapshot(owner);
        owner.ClearStyle();
        return new { beforeClear, afterClear = Snapshot(owner) };
    }

    private static object Snapshot(Owner owner) => new
    {
        rawUnset = ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue),
        raw = ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue) ? null : owner.ReadLocalValue(Owner.ValueProperty),
        effective = owner.GetValue(Owner.ValueProperty),
    };

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new PropertyMetadata(0, null, static (owner, value) => ((Owner)owner).Coerce(value)));
        public Action? Coercing { get; set; }
        public Action? Evaluating { get; set; }
        public Action? DefaultGetting { get; set; }
        public Action? Getting { get; set; }
        public void Refresh() => InvalidateEffectiveValue(ValueProperty);
        public void SetStyle(int value) => SetStyleValue(ValueProperty, value);
        public void ClearStyle() => ClearStyleValue(ValueProperty);
        public void SetInherited(int value) => SetInheritedValue(ValueProperty, value);
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var callback = Getting;
            Getting = null;
            callback?.Invoke();
            return base.GetValueCore(dp);
        }
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            var callback = Evaluating;
            Evaluating = null;
            callback?.Invoke();
            return baseValue;
        }
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            var callback = DefaultGetting;
            DefaultGetting = null;
            callback?.Invoke();
            value = 1;
            return true;
        }
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            callback?.Invoke();
            return value;
        }
    }
}
