using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

public static class RefreshAuthorityCalls
{
    public static object LocalCoercionFailure() => Run(false, "coercion");
    public static object TemplateCoercionFailure() => Run(true, "coercion");
    public static object LocalValidationFailure() => Run(false, "validation");
    public static object TemplateValidationFailure() => Run(true, "validation");
    public static object LocalNewerCurrent() => Run(false, "newer");
    public static object TemplateNewerCurrent() => Run(true, "newer");
    public static object LocalPendingWrapper() => Run(false, "pending");
    public static object TemplatePendingWrapper() => Run(true, "pending");
    public static object TemplateHiddenLowerControl() => Run(true, "hidden");
    public static object LocalUnsetObservation() => Run(false, "unset");
    public static object TemplateUnsetObservation() => Run(true, "unset");

    private static object Run(bool template, string phase)
    {
        var source = new Source();
        var pair = Attach(source, template);
        var target = pair.Target;
        var expression = pair.Expression;
        if (phase == "hidden") target.SetValue(Element.ValueProperty, 10);
        target.SetCurrentValue(Element.ValueProperty, 20);
        var initial = Snapshot(target, expression);
        source.Value = 30;
        var failure = new InvalidOperationException("Original failed expression preparation.");
        var inputs = new List<object?>();
        var errors = new List<Exception>();
        if (phase == "validation") Element.Validating = () => throw failure;
        if (phase == "pending") Element.Validating = expression.UpdateTarget;
        if (phase is "coercion" or "newer" or "unset" or "hidden")
        {
            target.Coercing = value =>
            {
                inputs.Add(value);
                if (phase == "coercion") throw failure;
                if (phase == "newer") target.SetCurrentValue(Element.ValueProperty, 40);
                return phase == "unset" ? DependencyProperty.UnsetValue : value;
            };
        }
        try
        {
            if (phase == "pending") target.SetCurrentValue(Element.ValueProperty, 50);
            else expression.UpdateTarget();
        }
        catch (Exception exception) { errors.Add(exception); }
        finally { Element.Validating = null; target.Coercing = null; }
        var after = Snapshot(target, expression);
        target.CoerceValue(Element.ValueProperty);
        var afterFreshCoercion = Snapshot(target, expression);
        object? revealed = null;
        if (phase == "hidden")
        {
            target.ClearValue(Element.ValueProperty);
            revealed = target.GetValue(Element.ValueProperty);
        }
        GC.KeepAlive(pair.Host);
        return new { template, phase, initial, after, afterFreshCoercion, revealed, coercionInputs = inputs, originalFailurePreserved = ReferenceEquals(errors.FirstOrDefault(), failure), error = errors.FirstOrDefault()?.GetType().FullName };
    }

    private static (Element Target, BindingExpressionBase Expression, object? Host) Attach(Source source, bool template)
    {
        var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };
        var target = new Element();
        var expression = template ? target.SetTemplateBinding(Element.ValueProperty, binding) : BindingOperations.SetBinding(target, Element.ValueProperty, binding);
        return (target, expression, null);
    }

    private static object Snapshot(Element target, BindingExpressionBase original)
    {
        var raw = target.ReadLocalValue(Element.ValueProperty);
        return new { effective = target.GetValue(Element.ValueProperty), raw = ReferenceEquals(raw, DependencyProperty.UnsetValue) ? "<UnsetValue>" : raw is BindingExpressionBase ? "<BindingExpression>" : raw, expressionPreserved = ReferenceEquals(original, BindingOperations.GetBindingExpression(target, Element.ValueProperty)) };
    }

    public sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Element), new PropertyMetadata(10, null, static (owner, value) => ((Element)owner).Coerce(value)), static _ => Validate());
        public static Action? Validating { get; set; }
        public Func<object?, object?>? Coercing { get; set; }
        private static bool Validate()
        {
            var callback = Validating;
            Validating = null;
            callback?.Invoke();
            return true;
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
        public int Value { get; set; } = 10;
    }
}
