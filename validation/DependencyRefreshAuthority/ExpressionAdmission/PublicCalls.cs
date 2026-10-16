using System.Windows;
using System.Windows.Data;

public static class RefreshAuthorityCalls
{
    public static object LowerStyleDuringGetter() => Run("style");
    public static object CoercedLowerStyleDuringGetter() => Run("coerced-style");
    public static object NewCurrentDuringGetter() => Run("current");
    public static object NewLocalDuringGetter() => Run("local");
    public static object LowerStyleDuringCoercion() => Run("coercion-style");
    public static object ThrowAfterLowerStyleDuringGetter() => Run("getter-throw");
    public static object ThrowAfterLowerStyleDuringCoercion() => Run("coercion-throw");

    private static object Run(string phase)
    {
        var owner = new Element();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Element.ValueProperty, new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay });
        owner.SetCurrentValue(Element.ValueProperty, 2);
        owner.Transitions.Clear();
        source.Value = 3;
        var callbacks = 0;
        var failure = new InvalidOperationException("Original pending expression source failure.");
        var errors = new List<Exception>();
        if (phase is "coercion-style" or "coercion-throw")
        {
            owner.Coercing = value => { callbacks++; owner.SetLowerStyle(4); if (phase == "coercion-throw") throw failure; return 99; };
        }
        else owner.Getting = () =>
        {
            callbacks++;
            if (phase == "current") owner.SetCurrentValue(Element.ValueProperty, 5);
            else if (phase == "local") owner.SetValue(Element.ValueProperty, 77);
            else
            {
                if (phase == "coerced-style") owner.Coercing = static _ => 6;
                owner.SetLowerStyle(4);
                if (phase == "getter-throw") throw failure;
            }
        };
        try { expression.UpdateTarget(); }
        catch (Exception exception) { errors.Add(exception); }
        var after = Snapshot(owner, expression);
        var transitions = owner.Transitions.ToArray();
        owner.CoerceValue(Element.ValueProperty);
        var fresh = Snapshot(owner, expression);
        BindingOperations.ClearBinding(owner, Element.ValueProperty);
        var cleared = Snapshot(owner, expression);
        return new { phase, callbacks, after, fresh, cleared, transitions, originalFailurePreserved = ReferenceEquals(errors.FirstOrDefault(), failure), error = errors.FirstOrDefault()?.GetType().FullName };
    }

    private static object Snapshot(Element owner, BindingExpressionBase original)
    {
        var raw = owner.ReadLocalValue(Element.ValueProperty);
        return new { raw = ReferenceEquals(raw, DependencyProperty.UnsetValue) ? "<UnsetValue>" : raw, effective = owner.GetValue(Element.ValueProperty), expressionPreserved = ReferenceEquals(original, BindingOperations.GetBindingExpression(owner, Element.ValueProperty)) };
    }

    private sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Element), new PropertyMetadata(0, static (owner, change) => ((Element)owner).Transitions.Add([change.OldValue, change.NewValue]), static (owner, value) => ((Element)owner).Coerce(value)));
        public Action? Getting { get; set; }
        public Func<object?, object?>? Coercing { get; set; }
        public List<object?[]> Transitions { get; } = [];
        public void SetLowerStyle(int value) => SetStyleValue(ValueProperty, value);
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var previous = base.GetValueCore(dp);
            if (ReferenceEquals(dp, ValueProperty))
            {
                var callback = Getting;
                Getting = null;
                callback?.Invoke();
            }
            return previous;
        }
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }

    private sealed class Source
    {
        public int Value { get; set; } = 1;
    }
}
