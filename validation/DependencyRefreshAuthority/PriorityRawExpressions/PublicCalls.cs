using System.Windows;

// Internal RPF integration protocol: this does not assert installed FE multi-binding ownership or native WPF APIs.
public static class RefreshAuthorityCalls
{
    public static object Run(string mode)
    {
        var owner = new Owner();
        var local = new Expression(owner);
        var template = new Expression(owner);
        owner.SetExpressionValue(Owner.ValueProperty, 1, local, local.BeginValueRequest(), false);
        owner.SetExpressionValue(Owner.ValueProperty, 4, template, template.BeginValueRequest(), true);
        var callbacks = 0;
        owner.Coercing = candidate =>
        {
            callbacks++;
            if (mode == "unset") owner.Coercing = static _ => DependencyProperty.UnsetValue;
            owner.SetExpressionValue(Owner.ValueProperty, 7, template, template.BeginValueRequest(), true);
            return candidate;
        };
        owner.SetExpressionValue(Owner.ValueProperty, 3, local, local.BeginValueRequest(), false);
        var after = new { local = owner.ReadLocalValue(Owner.ValueProperty), effective = owner.GetValue(Owner.ValueProperty) };
        owner.CoerceValue(Owner.ValueProperty);
        return new { mode, callbacks, after, fresh = owner.GetValue(Owner.ValueProperty) };
    }
    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("RawPriorityValue", typeof(int), typeof(Owner), new PropertyMetadata(0, null, static (owner, value) => ((Owner)owner).Coerce(value)));
        public Func<object?, object?>? Coercing { get; set; }
        private object? Coerce(object? value) { var callback = Coercing; Coercing = null; return callback is null ? value : callback(value); }
    }
}
