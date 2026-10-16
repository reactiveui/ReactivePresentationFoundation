using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

public static class RefreshAuthorityCalls
{
    public static object HiddenLowerStyleDuringBindingCoercion()
    {
        var target = new Element();
        var source = new Source();
        var expression = BindingOperations.SetBinding(target, Element.ValueProperty, new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay });
        target.Armed = true;
        source.Value = 3;
        var beforeExplicitRefresh = Snapshot();
        target.CoerceValue(Element.ValueProperty);
        var fresh = Snapshot();
        BindingOperations.ClearBinding(target, Element.ValueProperty);
        return new { target.Callbacks, target.Nested, beforeExplicitRefresh, fresh, cleared = Snapshot(), transitions = target.Transitions.ToArray() };
        object Snapshot() => new { effective = target.GetValue(Element.ValueProperty), local = Local(target.ReadLocalValue(Element.ValueProperty)), expressionPreserved = ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, Element.ValueProperty)) };
    }

    private static object? Local(object? value) => ReferenceEquals(value, DependencyProperty.UnsetValue) ? "<UnsetValue>" : value is BindingExpressionBase ? "<BindingExpression>" : value;

    private sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("StylePublicationValue", typeof(int), typeof(Element), new PropertyMetadata(0, static (owner, change) => ((Element)owner).Transitions.Add([change.OldValue, change.NewValue]), static (owner, value) => ((Element)owner).Coerce(value)));
        public bool Armed { get; set; }
        public int Callbacks { get; private set; }
        public object? Nested { get; private set; }
        public List<object?[]> Transitions { get; } = [];
        private object Coerce(object value)
        {
            if (Armed)
            {
                Armed = false;
                Callbacks++;
                var before = new { effective = GetValue(ValueProperty), local = Local(ReadLocalValue(ValueProperty)) };
                Style = new Style { Setters = { new Setter(ValueProperty, 4) } };
                Nested = new { before, after = new { effective = GetValue(ValueProperty), local = Local(ReadLocalValue(ValueProperty)) } };
            }

            return value;
        }
    }

    private sealed class Source : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public int Value
        {
            get;
            set { field = value; PropertyChanged?.Invoke(this, new(nameof(Value))); }
        } = 1;
    }
}
