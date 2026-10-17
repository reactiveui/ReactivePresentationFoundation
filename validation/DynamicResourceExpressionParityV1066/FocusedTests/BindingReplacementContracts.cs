using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

public class BindingReplacementContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "BindingReplacementValue", typeof(object), typeof(BindingReplacementContracts), new System.Windows.PropertyMetadata("default"));

    [Test]
    public void AcceptedResourceRetiresBindingAndItsSourceSubscription()
    {
        var target = new FrameworkElement();
        var source = new CallbackSource();
        var binding = BindingOperations.SetBinding(target, ValueProperty, Bind(source));
        Check(source.Subscribers == 1);
        target.Resources["key"] = "resource";
        target.SetResourceReference(ValueProperty, "key");
        var resource = target.ReadLocalValue(ValueProperty);
        Check(source.Subscribers == 0);
        Check(!BindingOperations.IsDataBound(target, ValueProperty));
        Check(target.GetBindingExpression(ValueProperty) is null);
        Detached(binding);
        source.Change("stale");
        BindingOperations.ClearBinding(target, ValueProperty);
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), resource));
        Check(Equals(target.GetValue(ValueProperty), "resource"));
    }

    [Test]
    public void ResourceAdmissionCancelsBindingConstructionReservation()
    {
        var target = new FrameworkElement();
        target.Resources["key"] = "resource";
        var source = new CallbackSource { OnRead = () => target.SetResourceReference(ValueProperty, "key") };
        var superseded = BindingOperations.SetBinding(target, ValueProperty, Bind(source));
        Detached(superseded);
        Check(source.Subscribers == 0);
        Check(!BindingOperations.IsDataBound(target, ValueProperty));
        Check(Equals(target.GetValue(ValueProperty), "resource"));
    }

    [Test]
    public void BindingInstalledByRetirementCallbackSurvivesResourceAdmission()
    {
        var target = new FrameworkElement();
        var source = new CallbackSource();
        var previous = BindingOperations.SetBinding(target, ValueProperty, Bind(source));
        BindingExpressionBase? replacement = null;
        source.OnRemove = () => replacement = BindingOperations.SetBinding(target, ValueProperty,
            new Binding { Source = "winner", Mode = BindingMode.OneWay });
        target.Resources["key"] = "resource";
        target.SetResourceReference(ValueProperty, "key");
        Detached(previous);
        Check(replacement is not null);
        Check(ReferenceEquals(BindingOperations.GetBindingExpressionBase(target, ValueProperty), replacement));
        Check(Equals(target.GetValue(ValueProperty), "winner"));
        target.Resources["key"] = "stale";
        Check(Equals(target.GetValue(ValueProperty), "winner"));
    }

    [Test]
    public void LocalResourcePreservesUnderlyingTemplateBinding()
    {
        var target = new FrameworkElement();
        var source = new CallbackSource();
        var template = target.SetTemplateBinding(ValueProperty, Bind(source));
        target.Resources["key"] = "resource";
        target.SetResourceReference(ValueProperty, "key");
        Check(source.Subscribers == 1);
        Check(ReferenceEquals(target.GetBindingExpression(ValueProperty), template));
        source.Change("template next");
        Check(Equals(target.GetValue(ValueProperty), "resource"));
        target.ClearValue(ValueProperty);
        Check(Equals(target.GetValue(ValueProperty), "template next"));
    }

    private static Binding Bind(CallbackSource source) => new(nameof(CallbackSource.Value))
    {
        Source = source,
        Mode = BindingMode.OneWay,
    };

    private static void Detached(BindingExpressionBase expression)
    {
        try { expression.UpdateTarget(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException("Replaced binding remained attached.");
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Resource binding replacement contract failed.");
    }

    public sealed class CallbackSource : INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _changed;
        private string _value = "binding";
        public Action? OnRead;
        public Action? OnRemove;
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
            remove
            {
                _changed -= value;
                Subscribers--;
                var callback = OnRemove;
                OnRemove = null;
                callback?.Invoke();
            }
        }

        public void Change(string value)
        {
            _value = value;
            _changed?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }
}
