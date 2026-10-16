using System.Windows;
using System.Windows.Data;

public static class RefreshAuthorityCalls
{
    public static object Run(string mode)
    {
        var owner = new Element();
        var original = new Payload("original", "original");
        var incoming = new Payload("incoming", "incoming");
        var lower = new Payload("lower", "lower");
        var source = new Source(original);
        var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };
        var expression = mode == "higher" ? owner.SetTemplateBinding(Element.ValueProperty, binding) : BindingOperations.SetBinding(owner, Element.ValueProperty, binding);
        var coercerCallbacks = 0;
        var postwriteCallbacks = 0;
        owner.Coercing = candidate =>
        {
            coercerCallbacks++;
            original.Comparing = () =>
            {
                postwriteCallbacks++;
                if (mode == "local") owner.SetValue(Element.ValueProperty, new Payload("replacement", "replacement"));
                else if (mode == "current") owner.SetCurrentValue(Element.ValueProperty, new Payload("current", "current"));
                else if (mode == "higher") owner.SetHigher(new Payload("higher", "higher"));
                else
                {
                    if (mode == "distinct") owner.Coercing = _ => new Payload("equal-distinct", "original");
                    owner.SetHiddenTrigger(new Payload("hidden-trigger", "trigger"));
                }
            };
            owner.SetLowerStyle(lower);
            return candidate;
        };
        source.Value = incoming;
        expression.UpdateTarget();
        var after = Snapshot();
        owner.CoerceValue(Element.ValueProperty);
        return new { mode, coercerCallbacks, postwriteCallbacks, after, fresh = Snapshot() };
        object Snapshot() => new { local = Name(owner.ReadLocalValue(Element.ValueProperty)), effective = Name(owner.GetValue(Element.ValueProperty)), expressionPreserved = ReferenceEquals(expression, BindingOperations.GetBindingExpression(owner, Element.ValueProperty)) };
    }

    private static string Name(object? value) => ReferenceEquals(value, DependencyProperty.UnsetValue) ? "<Unset>" : value is Payload payload ? payload.Name : value is null ? "null" : "other";
    private sealed class Source(Payload value) { public Payload Value { get; set; } = value; }
    private sealed class Payload(string name, string group)
    {
        public string Name { get; } = name;
        public string Group { get; } = group;
        public Action? Comparing { get; set; }
        public override bool Equals(object? other) { var callback = Comparing; Comparing = null; callback?.Invoke(); return other is Payload payload && payload.Group == Group; }
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Group);
    }
    private sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("PostwritePriorityValue", typeof(Payload), typeof(Element), new PropertyMetadata(null, null, static (owner, value) => ((Element)owner).Coerce(value)));
        public Func<object?, object?>? Coercing { get; set; }
        public void SetLowerStyle(Payload value) => SetStyleValue(ValueProperty, value);
        public void SetHiddenTrigger(Payload value) => SetStyleTriggerValue(ValueProperty, value);
        public void SetHigher(Payload value) => SetParentTemplateTriggerValue(ValueProperty, value);
        private object? Coerce(object? value) { var callback = Coercing; Coercing = null; return callback is null ? value : callback(value); }
    }
}
