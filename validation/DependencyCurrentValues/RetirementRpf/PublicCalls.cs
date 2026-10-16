using System.Windows;

public static class RefreshAuthorityCalls
{
    public static object LocalRetirementThenGetterFailure() => Run("local");
    public static object StyleRetirementThenGetterFailure() => Run("style");
    public static object HiddenStyleFailureControl() => Run("hidden-style");
    public static object RejectedValidationControl() => Run("rejected");

    private static object Run(string origin)
    {
        var owner = new Owner();
        if (origin == "style") owner.SetStyle(1);
        else owner.SetValue(Owner.ValueProperty, 1);
        owner.SetCurrentValue(Owner.ValueProperty, 2);
        var before = owner.GetValue(Owner.ValueProperty);
        var failure = new InvalidOperationException("Original post-retirement getter failure.");
        var failures = new List<Exception>();
        owner.Coercing = value =>
        {
            owner.GetterFailure = failure;
            try
            {
                if (origin is "style" or "hidden-style") owner.SetStyle(3);
                else owner.SetValue(Owner.ValueProperty, origin == "rejected" ? -1 : 3);
            }
            catch (Exception exception) { failures.Add(exception); }
            finally { owner.GetterFailure = null; }
            return 99;
        };
        owner.CoerceValue(Owner.ValueProperty);
        var after = owner.GetValue(Owner.ValueProperty);
        var raw = owner.ReadLocalValue(Owner.ValueProperty);
        owner.CoerceValue(Owner.ValueProperty);
        return new
        {
            origin,
            before,
            rawUnset = ReferenceEquals(raw, DependencyProperty.UnsetValue),
            raw = ReferenceEquals(raw, DependencyProperty.UnsetValue) ? null : raw,
            effectiveAfterOuter = after,
            effectiveAfterFreshCoercion = owner.GetValue(Owner.ValueProperty),
            caught = failures.FirstOrDefault()?.GetType().FullName,
            originalGetterFailurePreserved = ReferenceEquals(failures.FirstOrDefault(), failure),
        };
    }

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new PropertyMetadata(0, null, static (owner, value) => ((Owner)owner).Coerce(value)), static value => value is int number && number >= 0);
        public Exception? GetterFailure { get; set; }
        public Func<object?, object?>? Coercing { get; set; }
        public void SetStyle(int value) => SetStyleValue(ValueProperty, value);
        protected override object? GetValueCore(DependencyProperty dp)
        {
            if (GetterFailure is { } failure) throw failure;
            return base.GetValueCore(dp);
        }
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }
}
