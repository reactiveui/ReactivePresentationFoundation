using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

public static class RefreshAuthorityCalls
{
    public static object GetterAdmissionOneWay() => Run("getter-admission", BindingMode.OneWay);
    public static object GetterAdmissionOneTime() => Run("getter-admission", BindingMode.OneTime);
    public static object GetterAttachedOneTime() => Run("getter-attached", BindingMode.OneTime);
    public static object ConverterOneWay() => Run("converter", BindingMode.OneWay);
    public static object ConverterOneTime() => Run("converter", BindingMode.OneTime);
    public static object ValidatorOneWay() => Run("validator", BindingMode.OneWay);
    public static object ValidatorOneTime() => Run("validator", BindingMode.OneTime);

    private static object Run(string phase, BindingMode mode)
    {
        var target = new Element();
        var source = new Source();
        var reentryStates = new List<string>();
        var reentered = false;
        Action reenter = () =>
        {
            if (reentered) return;
            var expression = BindingOperations.GetBindingExpression(target, Element.ValueProperty);
            if (phase == "getter-attached" && expression is null) return;
            reentered = true;
            reentryStates.Add(expression is null ? "reservation" : "installed-expression");
            target.SetCurrentValue(dp: Element.ValueProperty, value: "current");
        };
        var binding = new Binding(nameof(Source.Text)) { Source = source, Mode = mode };
        if (phase.StartsWith("getter", StringComparison.Ordinal)) source.Getting = reenter;
        if (phase == "converter") binding.Converter = new Converter(reenter);
        if (phase == "validator") Element.Validating = reenter;
        BindingExpressionBase original;
        try { original = BindingOperations.SetBinding(target, Element.ValueProperty, binding); }
        finally { Element.Validating = null; source.Getting = null; }
        var initial = Snapshot(target, source, original);
        var style = new Style(typeof(Element));
        style.Setters.Add(new Setter(Element.ValueProperty, "style"));
        target.Style = style;
        var afterStyle = Snapshot(target, source, original);
        target.Style = null;
        var afterStyleClear = Snapshot(target, source, original);
        target.CoerceValue(dp: Element.ValueProperty);
        var afterCoerce = Snapshot(target, source, original);
        source.Text = "source-next";
        var afterSourceChange = Snapshot(target, source, original);
        BindingOperations.ClearBinding(target, Element.ValueProperty);
        var afterBindingClear = Snapshot(target, source, original);
        return new { phase, mode = mode.ToString(), reentered, reentryStates, initial, afterStyle, afterStyleClear, afterCoerce, afterSourceChange, afterBindingClear };
    }

    private static object Snapshot(Element target, Source source, BindingExpressionBase original)
    {
        var raw = target.ReadLocalValue(Element.ValueProperty);
        return new
        {
            effective = target.GetValue(Element.ValueProperty),
            raw = ReferenceEquals(raw, DependencyProperty.UnsetValue) ? "<UnsetValue>" : raw is BindingExpressionBase ? "<BindingExpression>" : raw,
            expressionPreserved = ReferenceEquals(original, BindingOperations.GetBindingExpression(target, Element.ValueProperty)),
            sourceReads = source.Reads,
        };
    }

    private sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(Element), new PropertyMetadata("default"), static value => Validate());
        public static Action? Validating { get; set; }
        private static bool Validate()
        {
            var callback = Validating;
            Validating = null;
            callback?.Invoke();
            return true;
        }
    }

    private sealed class Source : INotifyPropertyChanged
    {
        private string _text = "source-initial";
        public event PropertyChangedEventHandler? PropertyChanged;
        public Action? Getting { get; set; }
        public int Reads { get; private set; }
        public string Text
        {
            get { Reads++; Getting?.Invoke(); return _text; }
            set { _text = value; PropertyChanged?.Invoke(this, new(nameof(Text))); }
        }
    }

    private sealed class Converter(Action reenter) : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) { reenter(); return value; }
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
