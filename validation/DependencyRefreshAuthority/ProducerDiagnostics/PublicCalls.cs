using System.Windows;
using System.Windows.Data;

public static class RefreshAuthorityCalls
{
    public static object LayerFailure(string layer)
    {
        var owner = new Owner();
        owner.Assign(layer, 1);
        owner.SetCurrentValue(Owner.ValueProperty, 2);
        var failure = new InvalidOperationException("Original accepted raw layer coercion failure.");
        var errors = new List<Exception>();
        owner.Coercing = value =>
        {
            owner.Coercing = _ => throw failure;
            try { owner.Assign(layer, 3); }
            catch (Exception exception) { errors.Add(exception); }
            return 99;
        };
        owner.CoerceValue(Owner.ValueProperty);
        var effective = owner.GetValue(Owner.ValueProperty);
        var raw = owner.ReadLocalValue(Owner.ValueProperty);
        owner.CoerceValue(Owner.ValueProperty);
        return new { layer, raw = ReferenceEquals(raw, DependencyProperty.UnsetValue) ? "<UnsetValue>" : raw, effective, fresh = owner.GetValue(Owner.ValueProperty), originalFailurePreserved = ReferenceEquals(errors.FirstOrDefault(), failure) };
    }

    public static object CurrentFailure()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        var failure = new InvalidOperationException("Original accepted current coercion failure.");
        var errors = new List<Exception>();
        owner.Coercing = value =>
        {
            owner.Coercing = _ => throw failure;
            try { owner.SetCurrentValue(Owner.ValueProperty, 3); }
            catch (Exception exception) { errors.Add(exception); }
            return 99;
        };
        owner.CoerceValue(Owner.ValueProperty);
        var effective = owner.GetValue(Owner.ValueProperty);
        var raw = owner.ReadLocalValue(Owner.ValueProperty);
        owner.CoerceValue(Owner.ValueProperty);
        return new { raw, effective, fresh = owner.GetValue(Owner.ValueProperty), originalFailurePreserved = ReferenceEquals(errors.FirstOrDefault(), failure) };
    }

    public static object LocalExpressionRawOnly() => ExpressionRawOnly(false);
    public static object TemplateExpressionRawOnly() => ExpressionRawOnly(true);

    private static object ExpressionRawOnly(bool template)
    {
        var source = new Source();
        var owner = new Element();
        var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };
        var expression = template ? owner.SetTemplateBinding(Element.ValueProperty, binding) : BindingOperations.SetBinding(owner, Element.ValueProperty, binding);
        owner.SetCurrentValue(Element.ValueProperty, 2);
        owner.Coercing = value =>
        {
            source.Value = 3;
            owner.Coercing = static _ => DependencyProperty.UnsetValue;
            expression.UpdateTarget();
            return 99;
        };
        owner.CoerceValue(Element.ValueProperty);
        var effective = owner.GetValue(Element.ValueProperty);
        var raw = owner.ReadLocalValue(Element.ValueProperty);
        owner.CoerceValue(Element.ValueProperty);
        return new { template, raw = ReferenceEquals(raw, DependencyProperty.UnsetValue) ? "<UnsetValue>" : raw, effective, fresh = owner.GetValue(Element.ValueProperty), expressionPreserved = ReferenceEquals(expression, BindingOperations.GetBindingExpression(owner, Element.ValueProperty)) };
    }

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new PropertyMetadata(0, null, static (owner, value) => ((Owner)owner).Coerce(value)));
        public Func<object?, object?>? Coercing { get; set; }
        public void Assign(string layer, int value)
        {
            Action<int> assign = layer switch
            {
                "local" => candidate => SetValue(ValueProperty, candidate),
                "parent-template-trigger" => candidate => SetParentTemplateTriggerValue(ValueProperty, candidate),
                "template" => candidate => SetTemplateValue(ValueProperty, candidate),
                "style-trigger" => candidate => SetStyleTriggerValue(ValueProperty, candidate),
                "template-trigger" => candidate => SetTemplateTriggerValue(ValueProperty, candidate),
                "style" => candidate => SetStyleValue(ValueProperty, candidate),
                "inherited" => candidate => SetInheritedValue(ValueProperty, candidate),
                _ => throw new ArgumentException("Unknown layer.", nameof(layer)),
            };
            assign(value);
        }
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }

    private sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Element), new PropertyMetadata(0, null, static (owner, value) => ((Element)owner).Coerce(value)));
        public Func<object?, object?>? Coercing { get; set; }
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
