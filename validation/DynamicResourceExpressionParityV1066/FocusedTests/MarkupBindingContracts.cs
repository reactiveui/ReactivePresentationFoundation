using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

public class MarkupBindingContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "MarkupBindingValue", typeof(object), typeof(MarkupBindingContracts),
        new System.Windows.PropertyMetadata("metadata default"));

    [Test]
    public void MarkupConsumerAcceptsInstalledExpressionAndKeepsLiveSource()
    {
        var target = new FrameworkElement();
        var source = new ObservableSource();
        var definition = new Binding(nameof(ObservableSource.Value)) { Source = source, Mode = BindingMode.OneWay };
        var provided = definition.ProvideValue(new TargetServices(target, ValueProperty));
        Check(provided is BindingExpression);
        Check(ReferenceEquals(target.GetBindingExpression(ValueProperty), provided));
        Check(Equals(target.GetValue(ValueProperty), "initial"));
        Check(source.Subscribers == 1);

        target.SetValue(ValueProperty, provided);

        Check(ReferenceEquals(target.GetBindingExpression(ValueProperty), provided));
        Check(source.Subscribers == 1);
        source.Change("next");
        Check(Equals(target.GetValue(ValueProperty), "next"));
        target.ClearValue(ValueProperty);
        Check(source.Subscribers == 0);
        Check(target.GetBindingExpression(ValueProperty) is null);
        Check(Equals(target.GetValue(ValueProperty), "metadata default"));
    }

    [Test]
    public void SourceGetterClearCancelsConstructionAndPreservesPropertyDefault()
    {
        var target = new FrameworkElement();
        target.SetValue(ValueProperty, "previous local");
        var source = new ObservableSource { OnRead = () => target.ClearValue(ValueProperty) };
        var candidate = BindingOperations.SetBinding(target, ValueProperty,
            new Binding(nameof(ObservableSource.Value)) { Source = source, Mode = BindingMode.OneWay });

        Check(target.GetBindingExpression(ValueProperty) is null);
        Check(!BindingOperations.IsDataBound(target, ValueProperty));
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue));
        Check(Equals(target.GetValue(ValueProperty), ValueProperty.GetMetadata(target.GetType()).DefaultValue));
        Check(source.Subscribers == 0);
        source.Change("late source value");
        Check(Equals(target.GetValue(ValueProperty), "metadata default"));
        try { candidate.UpdateTarget(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException("Canceled binding candidate remained attached.");
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Markup binding consumer contract failed.");
    }

    private sealed class TargetServices(DependencyObject target, DependencyProperty property) : IServiceProvider, IProvideValueTarget
    {
        public object TargetObject => target;
        public object TargetProperty => property;
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) ? this : null;
    }

    public sealed class ObservableSource : INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _changed;
        private string _value = "initial";
        public Action? OnRead;
        public int Subscribers;
        public string Value
        {
            get
            {
                var callback = OnRead;
                OnRead = null;
                callback?.Invoke();
                return _value;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { _changed += value; Subscribers++; }
            remove { _changed -= value; Subscribers--; }
        }

        public void Change(string value)
        {
            _value = value;
            _changed?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }
}
