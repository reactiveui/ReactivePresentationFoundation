using System.Windows;
using System.Windows.Data;
using PropertyMetadata = System.Windows.PropertyMetadata;

public class FrameworkElementCoverageContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("ElementCoverageValue", typeof(object), typeof(FrameworkElementCoverageContracts), new PropertyMetadata("default"));
    private static readonly DependencyProperty OtherProperty = DependencyProperty.RegisterAttached("ElementCoverageOther", typeof(object), typeof(FrameworkElementCoverageContracts), new PropertyMetadata("other"));
    private static readonly DependencyProperty ReadOnlyProperty = DependencyProperty.RegisterAttachedReadOnly("ElementCoverageReadOnly", typeof(object), typeof(FrameworkElementCoverageContracts), new PropertyMetadata("readonly")).DependencyProperty;

    [Test]
    public void SerializationTracksUnresolvedLocalTemplateReservedAndDisposedBindings()
    {
        var target = new ProbeElement();
        Check(!target.Serialize(ValueProperty), "An untouched property has no local origin");
        var source = new CallbackSource();
        source.Read = () => Check(!target.Serialize(ValueProperty), "A construction reservation is not an expression");
        var binding = target.SetBinding(ValueProperty, new Binding(nameof(CallbackSource.Value)) { Source = source, Mode = BindingMode.OneWayToSource });
        Check(source.Read is null, "Binding construction must inspect the source while reserving the target");
        Check(target.Serialize(ValueProperty), "A source-writing local binding retains its local origin without a target transfer");
        binding.Dispose();
        Check(!target.Serialize(ValueProperty), "A disposed expression no longer supplies a local origin");
        Throws<InvalidOperationException>(() => binding.UpdateTarget());
        BindingOperations.ClearBinding(target, ValueProperty);
        var template = target.SetTemplateBinding(ValueProperty, new Binding { Source = "template", Mode = BindingMode.OneWay });
        Check(!target.Serialize(ValueProperty), "Template bindings do not serialize as local values");
        target.SetResourceReference(ValueProperty, "missing");
        Check(target.Serialize(ValueProperty), "An unresolved resource is a local expression");
        target.ClearValue(ValueProperty);
        Check(!target.Serialize(ValueProperty), "Clearing the local resource exposes the template origin");
        template.Dispose();
    }

    [Test]
    public void LocalAndTemplateBindingsRespectAcceptedLayerAndCurrentValueChanges()
    {
        var target = new ProbeElement();
        var source = new CallbackSource { Value = "bound" };
        var binding = target.SetBinding(ValueProperty, new Binding(nameof(CallbackSource.Value)) { Source = source, Mode = BindingMode.TwoWay });
        target.SetValue(ValueProperty, "assigned");
        Check(Equals(target.GetValue(ValueProperty), "assigned"), "A source-writing binding accepts a target assignment");
        Check(ReferenceEquals(target.GetBindingExpression(ValueProperty), binding), "A source-writing assignment preserves binding identity");
        target.Lower(ValueProperty, "style");
        Check(Equals(target.GetValue(ValueProperty), "assigned"), "Style remains below the binding");
        target.CoerceValue(ValueProperty);
        target.ClearValue(ValueProperty);
        Throws<InvalidOperationException>(() => binding.UpdateTarget());
        Check(Equals(target.GetValue(ValueProperty), "style"), "Clearing a local binding restores the style layer");
        var template = target.SetTemplateBinding(ValueProperty, new Binding { Source = "template", Mode = BindingMode.OneWay });
        target.SetTemplateValue(ValueProperty, "template override");
        Check(Equals(target.GetValue(ValueProperty), "template override"), "An accepted template write supersedes the current template request");
        target.Lower(ValueProperty, "lower");
        target.SetValue(ValueProperty, "local");
        target.CoerceValue(ValueProperty);
        Check(Equals(target.GetValue(ValueProperty), "local"), "Template and style updates cannot replace the local layer");
        target.ClearValue(ValueProperty);
        template.UpdateTarget();
        Check(Equals(target.GetValue(ValueProperty), "template"), "The preserved template binding can transfer again after local clear");
        BindingOperations.ClearBinding(target, ValueProperty);
    }

    [Test]
    public void ValueAndStylePreflightFailuresPreserveExistingLocalState()
    {
        var target = new ProbeElement();
        target.SetValue(ValueProperty, "local");
        Throws<ArgumentNullException>(() => target.SetValue((DependencyProperty)null!, "bad"));
        Throws<ArgumentNullException>(() => target.ClearValue((DependencyProperty)null!));
        Throws<InvalidOperationException>(() => target.SetValue(ReadOnlyProperty, "bad"));
        Throws<InvalidOperationException>(() => target.ClearValue(ReadOnlyProperty));
        Throws<ArgumentException>(() => target.SetValue(FrameworkElement.WidthProperty, "bad"));
        Check(Equals(target.GetValue(ValueProperty), "local"), "Rejected writes preserve unrelated local state");
        Check(Equals(target.GetValue(ReadOnlyProperty), "readonly"), "Rejected writes preserve read-only defaults");
        var style = new Style(typeof(ProbeElement));
        style.Setters.Add(new Setter(ValueProperty, "styled"));
        target.ClearValue(ValueProperty);
        target.SetValue(FrameworkElement.StyleProperty, style);
        Check(Equals(target.GetValue(ValueProperty), "styled"), "A local style supplies its setter");
        Throws<InvalidOperationException>(() => target.SetValue(FrameworkElement.StyleProperty, new Style(typeof(System.Windows.Controls.Button))));
        Check(ReferenceEquals(target.Style, style), "Rejected style target types preserve the active style");
        target.SetValue(FrameworkElement.StyleProperty, null!);
        Check(Equals(target.GetValue(ValueProperty), "default"), "An explicit null style removes its setters");
        target.ClearValue(FrameworkElement.StyleProperty);
    }

    [Test]
    public void ClearingEqualLocalDataContextPreservesInheritedContextAndBinding()
    {
        var parent = new System.Windows.Controls.Border { DataContext = "same" };
        var target = new ProbeElement();
        parent.Child = target;
        target.DataContext = "same";
        var binding = target.SetBinding(ValueProperty, new Binding { Mode = BindingMode.OneWay });
        target.ClearValue(FrameworkElement.DataContextProperty);
        Check(Equals(target.DataContext, "same") && Equals(target.GetValue(ValueProperty), "same"), "Equal local clear retains inherited context");
        parent.DataContext = "next";
        Check(Equals(target.GetValue(ValueProperty), "next"), "The preserved binding follows later inherited context changes");
        target.DataContext = "different";
        target.ClearValue(FrameworkElement.DataContextProperty);
        Check(Equals(target.GetValue(ValueProperty), "next"), "Unequal local clear transfers inherited context");
        target.ClearValue(FrameworkElement.DataContextProperty);
        Check(ReferenceEquals(target.GetBindingExpression(ValueProperty), binding), "Clearing absent context retains the binding");
        BindingOperations.ClearBinding(target, ValueProperty);
        parent.Child = null!;
    }

    [Test]
    public void MeasurementReusesCleanResourcesAndRefreshesUncacheableLocalResources()
    {
        var target = new ProbeElement();
        target.Measure(new Size(20, 20));
        target.Measure(new Size(20, 20));
        Check(target.Measures == 1, "Repeated clean measurement reuses layout");
        var resources = new CallbackDictionary { ["key"] = "resource" };
        target.Resources.MergedDictionaries.Add(resources);
        target.SetResourceReference(ValueProperty, "key");
        var expression = target.ReadLocalValue(ValueProperty);
        target.Measure(new Size(20, 20));
        Check(Equals(target.GetValue(ValueProperty), "resource"), "Measure resolves an uncacheable resource");
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), expression), "Measurement preserves expression identity");
        resources.CallbackKey = "key";
        resources.Callback = key =>
        {
            if (Equals(key, "key")) target.SetValue(ValueProperty, "winner");
        };
        target.Measure(new Size(20, 20));
        Check(resources.Callback is null, "Cached measurement still refreshes uncacheable resources");
        Check(Equals(target.GetValue(ValueProperty), "winner"), "A replacement during measurement survives resource traversal");
        target.ClearValue(ValueProperty);
    }

    [Test]
    public void TemplateLookupMutationAndStyleLookupMutationRestartResourceTraversal()
    {
        var target = new ProbeElement();
        var resources = new CallbackDictionary { ["template"] = "template", ["local"] = "local", [typeof(ProbeElement)] = new Style(typeof(ProbeElement)) };
        target.Resources.MergedDictionaries.Add(resources);
        target.SetResourceReference(ValueProperty, "local");
        target.SetTemplateResourceReference(OtherProperty, "template");
        resources.CallbackKey = "template";
        resources.Callback = key =>
        {
            if (Equals(key, "template")) target.SetValue(ValueProperty, "template callback winner");
        };
        target.Measure(new Size(10, 10));
        Check(resources.Callback is null, "Measurement must reach the template lookup callback");
        Check(Equals(target.GetValue(ValueProperty), "template callback winner"), "Template lookup may retire a local resource during traversal");
        Check(Equals(target.GetValue(OtherProperty), "template"), "A later pass completes the template transfer");
        resources.CallbackKey = typeof(ProbeElement);
        resources.Callback = key =>
        {
            if (Equals(key, typeof(ProbeElement))) target.SetResourceReference(ValueProperty, "local");
        };
        target.Measure(new Size(10, 10));
        Check(resources.Callback is null, "Measurement must reach the style lookup callback");
        Check(Equals(target.GetValue(ValueProperty), "local"), "Resource attachment during style lookup completes on the next pass");
        target.ClearValue(ValueProperty);
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    private sealed class ProbeElement : FrameworkElement
    {
        public int Measures;
        public bool Serialize(DependencyProperty property) => ShouldSerializeProperty(property);
        public void Lower(DependencyProperty property, object value) => SetStyleValue(property, value);
        protected override Size MeasureCore(Size availableSize)
        {
            Measures++;
            return new Size(1, 1);
        }
    }

    public sealed class CallbackSource
    {
        private object? _value;
        public Action? Read;
        public object? Value
        {
            get
            {
                var callback = Read;
                Read = null;
                callback?.Invoke();
                return _value;
            }
            set => _value = value;
        }
    }

    private sealed class CallbackDictionary : ResourceDictionary
    {
        public object? CallbackKey;
        public Action<object>? Callback;
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            var callback = Callback;
            if (callback is not null && Equals(key, CallbackKey))
            {
                // A lookup for another key must not consume the selected callback.
                Callback = null;
                callback(key);
            }

            canCache = false;
        }
    }
}
