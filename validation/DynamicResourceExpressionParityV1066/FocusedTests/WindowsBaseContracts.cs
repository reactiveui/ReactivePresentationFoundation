using System.Windows;
using System.Windows.Data;
using PropertyMetadata = System.Windows.PropertyMetadata;

public class WindowsBaseContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "WindowsBaseValue", typeof(object), typeof(WindowsBaseContracts), new PropertyMetadata("default"));
    private static readonly DependencyProperty OtherProperty = DependencyProperty.RegisterAttached(
        "WindowsBaseOther", typeof(object), typeof(WindowsBaseContracts), new PropertyMetadata("other"));

    [Test]
    public void EveryExplicitLayerSuppressesInheritanceAndClearingRestoresEligibility()
    {
        var target = new LayerTarget();
        Check(!target.Above());
        target.Inherit("inherited");
        Check(!target.Above());
        Check(Equals(target.GetValue(ValueProperty), "inherited"));
        for (var layer = 0; layer < 5; layer++)
        {
            target.Put(layer, "layer");
            Check(target.Above());
            Check(Equals(target.GetValue(ValueProperty), "layer"));
            target.Remove(layer);
            Check(!target.Above());
            Check(Equals(target.GetValue(ValueProperty), "inherited"));
        }

        target.SetValue(ValueProperty, "local");
        Check(target.Above());
        target.ClearValue(ValueProperty);
        target.SetResourceReference(ValueProperty, "missing");
        Check(target.Above());
        Check(Equals(target.GetValue(ValueProperty), "default"));
        target.ClearValue(ValueProperty);
        Check(!target.Above());
    }

    [Test]
    public void TemplateSourceUpdatesRemainBelowLocalResourceAndParentTrigger()
    {
        var target = new LayerTarget();
        target.Resources["key"] = "resource";
        target.SetResourceReference(ValueProperty, "key");
        var local = target.ReadLocalValue(ValueProperty);
        var template = target.SetTemplateBinding(ValueProperty, new Binding { Source = "template", Mode = BindingMode.OneWay });
        template.UpdateTarget();
        Check(Equals(target.GetValue(ValueProperty), "resource"));
        Check(ReferenceEquals(local, target.ReadLocalValue(ValueProperty)));
        target.ClearValue(ValueProperty);
        Check(Equals(target.GetValue(ValueProperty), "template"));
        target.Put(0, "trigger");
        template.UpdateTarget();
        Check(Equals(target.GetValue(ValueProperty), "trigger"));
        target.Remove(0);
        Check(Equals(target.GetValue(ValueProperty), "template"));
    }

    [Test]
    public void BindingExpressionCannotBeInstalledOnAnotherTargetOrPropertyOrAfterRemoval()
    {
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, ValueProperty, new Binding { Source = "bound", Mode = BindingMode.OneWay });
        Throws<ArgumentException>(() => new DependencyObject().SetValue(ValueProperty, expression));
        Throws<ArgumentException>(() => target.SetValue(OtherProperty, expression));
        Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)));
        Check(Equals(target.GetValue(ValueProperty), "bound"));
        BindingOperations.ClearBinding(target, ValueProperty);
        Throws<ArgumentException>(() => target.SetValue(ValueProperty, expression));
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue));
        Check(Equals(target.GetValue(ValueProperty), "default"));
    }

    [Test]
    public void GetterReplacementDuringResourcePublicationKeepsNewLocalWinner()
    {
        var target = new LayerTarget();
        target.Resources["key"] = "first";
        target.SetResourceReference(ValueProperty, "key");
        target.ReadCallback = () => target.SetValue(ValueProperty, "getter winner");
        target.Resources["key"] = "obsolete";
        Check(Equals(target.GetValue(ValueProperty), "getter winner"));
        Check(Equals(target.ReadLocalValue(ValueProperty), "getter winner"));
        target.Resources["key"] = "still obsolete";
        Check(Equals(target.GetValue(ValueProperty), "getter winner"));
    }

    [Test]
    public void EffectiveInvalidationDuringResourcePublicationReevaluatesOwnedBase()
    {
        var target = new LayerTarget();
        target.Resources["key"] = "first";
        target.SetResourceReference(ValueProperty, "key");
        var local = target.ReadLocalValue(ValueProperty);
        target.EvaluateCallback = () =>
        {
            target.Refresh();
            target.EvaluateCallback = () => target.Refresh();
        };
        target.Resources["key"] = "second";
        Check(Equals(target.GetValue(ValueProperty), "second"));
        Check(ReferenceEquals(local, target.ReadLocalValue(ValueProperty)));
        target.Resources["key"] = "third";
        Check(Equals(target.GetValue(ValueProperty), "third"));
    }

    [Test]
    public void ParentTriggerAcceptedDuringTemplatePublicationKeepsHigherWinner()
    {
        var target = new LayerTarget();
        var template = target.SetTemplateBinding(ValueProperty, new Binding { Source = "template", Mode = BindingMode.OneWay });
        target.EvaluateCallback = () => target.Put(0, "trigger winner");
        template.UpdateTarget();
        Check(Equals(target.GetValue(ValueProperty), "trigger winner"));
        target.Remove(0);
        Check(Equals(target.GetValue(ValueProperty), "template"));
    }

    private static void Check(bool value)
    {
        if (!value) throw new InvalidOperationException("WindowsBase resource integration contract failed.");
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    private sealed class LayerTarget : FrameworkElement
    {
        public Action? ReadCallback;
        public Action? EvaluateCallback;
        public bool Above() => HasValueAboveInheritance(ValueProperty);
        public void Inherit(object value) => SetInheritedValue(ValueProperty, value);
        public void Refresh() => InvalidateEffectiveValue(ValueProperty);
        public void Put(int layer, object value)
        {
            switch (layer)
            {
                case 0: SetParentTemplateTriggerValue(ValueProperty, value); break;
                case 1: SetTemplateBinding(ValueProperty, new Binding { Source = value, Mode = BindingMode.OneWay }); break;
                case 2: SetStyleTriggerValue(ValueProperty, value); break;
                case 3: SetTemplateTriggerValue(ValueProperty, value); break;
                case 4: SetStyleValue(ValueProperty, value); break;
            }
        }

        public void Remove(int layer)
        {
            switch (layer)
            {
                case 0: ClearParentTemplateTriggerValue(ValueProperty); break;
                case 1: ClearBinding(ValueProperty); break;
                case 2: ClearStyleTriggerValue(ValueProperty); break;
                case 3: ClearTemplateTriggerValue(ValueProperty); break;
                case 4: ClearStyleValue(ValueProperty); break;
            }
        }

        protected override object GetValueCore(DependencyProperty property)
        {
            if (property == ValueProperty)
            {
                var callback = ReadCallback;
                ReadCallback = null;
                callback?.Invoke();
            }

            return base.GetValueCore(property);
        }

        protected override object? EvaluateEffectiveValue(DependencyProperty property, object? value)
        {
            if (property == ValueProperty)
            {
                var callback = EvaluateCallback;
                EvaluateCallback = null;
                callback?.Invoke();
            }

            return base.EvaluateEffectiveValue(property, value);
        }
    }
}
