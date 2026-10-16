using System.Windows;
using System.Windows.Data;

public static class RefreshAuthorityCalls
{
    public static object Run(string kind)
    {
        var owner = new Element();
        var original = new Payload("original", "original");
        var incoming = new Payload("incoming", "incoming");
        var lower = new Payload("lower", "lower");
        var secondarySource = new Source(new Payload("template-old", "template-old"));
        BindingExpressionBase? secondary = null;
        if (kind is "hidden-template-raw" or "hidden-template-unset") secondary = owner.SetTemplateBinding(Element.ValueProperty, new Binding(nameof(Source.Value)) { Source = secondarySource, Mode = BindingMode.OneWay });
        if (kind == "hidden-clear") owner.SetLowerStyle(lower);
        var source = new Source(original);
        var template = kind == "higher-template";
        var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };
        var expression = template ? owner.SetTemplateBinding(Element.ValueProperty, binding) : BindingOperations.SetBinding(owner, Element.ValueProperty, binding);
        var callbacks = 0;
        owner.Coercing = candidate =>
        {
            callbacks++;
            if (kind == "hidden-clear") owner.ClearLowerStyle();
            else if (kind is "hidden-template-raw" or "hidden-template-unset")
            {
                secondarySource.Value = new Payload("template-new", "template-new");
                if (kind == "hidden-template-unset") owner.Coercing = static _ => DependencyProperty.UnsetValue;
                (secondary ?? throw new InvalidOperationException("The real template expression was not installed.")).UpdateTarget();
            }
            else if (kind == "unrelated") owner.SetValue(Element.OtherProperty, lower);
            else if (kind == "higher-template") owner.SetHigher(new Payload("higher", "higher"));
            else
            {
                if (kind == "equal-distinct") owner.Coercing = _ => new Payload("equal-distinct", "original");
                else if (kind == "effective-distinct") owner.Coercing = _ => new Payload("effective-distinct", "different");
                owner.SetLowerStyle(lower);
            }

            return candidate;
        };
        source.Value = incoming;
        expression.UpdateTarget();
        var after = Snapshot();
        owner.CoerceValue(Element.ValueProperty);
        return new { kind, callbacks, after, fresh = Snapshot() };
        object Snapshot() => new { local = Name(owner.ReadLocalValue(Element.ValueProperty)), effective = Name(owner.GetValue(Element.ValueProperty)), expressionPreserved = ReferenceEquals(expression, BindingOperations.GetBindingExpression(owner, Element.ValueProperty)) };
    }

    private static string Name(object? value) => ReferenceEquals(value, DependencyProperty.UnsetValue) ? "<Unset>" : value is Payload payload ? payload.Name : value is null ? "null" : "other";
    private sealed class Source(Payload value) { public Payload Value { get; set; } = value; }
    private sealed class Payload(string name, string group)
    {
        public string Name { get; } = name;
        public string Group { get; } = group;
        public override bool Equals(object? other) => other is Payload payload && payload.Group == Group;
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Group);
    }
    private sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("PriorityValue", typeof(Payload), typeof(Element), new PropertyMetadata(null, null, static (owner, value) => ((Element)owner).Coerce(value)));
        public static readonly DependencyProperty OtherProperty = DependencyProperty.Register("PriorityOther", typeof(Payload), typeof(Element));
        public Func<object?, object?>? Coercing { get; set; }
        public void SetLowerStyle(Payload value) => SetStyleValue(ValueProperty, value);
        public void ClearLowerStyle() => ClearStyleValue(ValueProperty);
        public void SetHigher(Payload value) => SetParentTemplateTriggerValue(ValueProperty, value);
        private object? Coerce(object? value) { var callback = Coercing; Coercing = null; return callback is null ? value : callback(value); }
    }
}
