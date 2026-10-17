using System.ComponentModel.Design.Serialization;
using System.Windows;
using System.Windows.Markup;
using PropertyMetadata = System.Windows.PropertyMetadata;

public class Contracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(object), typeof(Contracts), new PropertyMetadata("default"));
    private static readonly DependencyProperty NumberProperty = DependencyProperty.RegisterAttached("Number", typeof(int), typeof(Contracts), new PropertyMetadata(3));

    [Test]
    public void NullMissingReplacementAndClear()
    {
        var target = new FrameworkElement();
        var key = new object();
        target.SetResourceReference(ValueProperty, key);
        var expression = target.ReadLocalValue(ValueProperty);
        Check(expression is Expression);
        Check(Equals(target.GetValue(ValueProperty), "default"));
        target.Resources[key] = null!;
        Check(Equals(target.GetValue(ValueProperty), "default"));
        Check(target.FindResource(key) is null);
        target.Resources[key] = "present";
        Check(Equals(target.GetValue(ValueProperty), "present"));
        target.Resources.Remove(key);
        Check(Equals(target.GetValue(ValueProperty), "default"));
        Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)));
        target.SetCurrentValue(ValueProperty, "current");
        Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)));
        target.Resources[key] = "changed";
        Check(Equals(target.GetValue(ValueProperty), "changed"));
        target.SetValue(ValueProperty, "local");
        target.Resources[key] = "stale";
        Check(Equals(target.GetValue(ValueProperty), "local"));
        target.SetResourceReference(ValueProperty, key);
        target.ClearValue(ValueProperty);
        target.Resources[key] = "stale again";
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue));
    }

    [Test]
    public void ExtensionAndConverterContracts()
    {
        var empty = new DynamicResourceExtension();
        Check(empty.ResourceKey is null);
        Throws<InvalidOperationException>(() => empty.ProvideValue(null!));
        Throws<ArgumentNullException>(() => new DynamicResourceExtension(null!));
        Throws<ArgumentNullException>(() => empty.ResourceKey = null!);
        empty.ResourceKey = "key";
        var target = new FrameworkElement();
        var expression = empty.ProvideValue(new TargetService(target, ValueProperty));
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue));
        target.SetValue(ValueProperty, expression);
        target.SetValue(ValueProperty, expression);
        Throws<ArgumentException>(() => new FrameworkElement().SetValue(ValueProperty, expression));
        Throws<Exception>(() => empty.ProvideValue(new TargetService(target, typeof(FrameworkElement).GetProperty("Tag")!)));
        var converter = new DynamicResourceExtensionConverter();
        Check(converter.CanConvertTo(null, typeof(InstanceDescriptor)));
        Check(!converter.CanConvertTo(null, typeof(int)));
        Throws<ArgumentNullException>(() => converter.ConvertTo(null, null, null, typeof(InstanceDescriptor)));
        Throws<ArgumentException>(() => converter.ConvertTo(null, null, 5, typeof(InstanceDescriptor)));
        Throws<NotSupportedException>(() => converter.ConvertTo(null, null, empty, typeof(int)));
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, null, empty, typeof(InstanceDescriptor))!;
        Check(descriptor.Invoke() is DynamicResourceExtension restored && Equals(restored.ResourceKey, "key"));
    }

    [Test]
    public void TypeAndReadonlyValidation()
    {
        var target = new FrameworkElement();
        target.Resources["wrong"] = "text";
        Throws<InvalidOperationException>(() => target.SetResourceReference(NumberProperty, "wrong"));
        Throws<ArgumentException>(() => target.SetValue(NumberProperty, "text"));
        Check(Equals(target.GetValue(NumberProperty), 3));
        var readOnly = DependencyProperty.RegisterAttachedReadOnly("ReadOnly", typeof(object), typeof(Contracts), new PropertyMetadata(null));
        Throws<InvalidOperationException>(() => target.SetResourceReference(readOnly.DependencyProperty, "key"));
        Throws<ArgumentNullException>(() => target.SetResourceReference(null!, "key"));
        Throws<ArgumentNullException>(() => target.SetResourceReference(ValueProperty, null!));
    }

    [Test]
    public void AncestorReparentMergedAndBindingReplacement()
    {
        var left = new System.Windows.Controls.Border();
        var right = new System.Windows.Controls.Border();
        var target = new FrameworkElement();
        left.Resources["scope"] = "left";
        right.Resources["scope"] = "right";
        left.Child = target;
        target.SetResourceReference(ValueProperty, "scope");
        Check(Equals(target.GetValue(ValueProperty), "left"));
        left.Child = null!;
        right.Child = target;
        Check(Equals(target.GetValue(ValueProperty), "right"));
        var merged = new ResourceDictionary { ["scope"] = "merged" };
        target.Resources.MergedDictionaries.Add(merged);
        Check(Equals(target.GetValue(ValueProperty), "merged"));
        merged["scope"] = "updated";
        Check(Equals(target.GetValue(ValueProperty), "updated"));
        target.Resources.MergedDictionaries.Clear();
        Check(Equals(target.GetValue(ValueProperty), "right"));
        System.Windows.Data.BindingOperations.SetBinding(target, ValueProperty, new System.Windows.Data.Binding { Source = "binding", Mode = System.Windows.Data.BindingMode.OneWay });
        Check(Equals(target.GetValue(ValueProperty), "binding"));
        right.Resources["scope"] = "stale";
        Check(Equals(target.GetValue(ValueProperty), "binding"));
        target.SetResourceReference(ValueProperty, "scope");
        Check(Equals(target.GetValue(ValueProperty), "stale"));
        Check(!System.Windows.Data.BindingOperations.IsDataBound(target, ValueProperty));
    }

    [Test]
    public void MissingExpressionUsesMetadataDefaultOverStyle()
    {
        var target = new StyledTarget();
        target.SetLower("style");
        target.SetResourceReference(ValueProperty, "missing");
        var expression = target.ReadLocalValue(ValueProperty);
        Check(Equals(target.GetValue(ValueProperty), "default"));
        target.SetLower("style next");
        Check(Equals(target.GetValue(ValueProperty), "default"));
        target.Resources["missing"] = "resource";
        Check(Equals(target.GetValue(ValueProperty), "resource"));
        target.SetLower("hidden style");
        Check(Equals(target.GetValue(ValueProperty), "resource"));
        target.Resources.Remove("missing");
        Check(Equals(target.GetValue(ValueProperty), "default"));
        Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)));
    }

    [Test]
    public void ReentrantCoercionReplacementCannotPublishStaleResource()
    {
        var target = new CoercingTarget();
        target.Resources["key"] = "initial";
        target.SetResourceReference(CoercingTarget.Property, "key");
        target.Replace = true;
        target.Resources["key"] = "replace";
        Check(Equals(target.GetValue(CoercingTarget.Property), "winner"));
        Check(Equals(target.ReadLocalValue(CoercingTarget.Property), "winner"));
        target.Resources["key"] = "stale";
        Check(Equals(target.GetValue(CoercingTarget.Property), "winner"));
    }

    [Test]
    public void NonElementAttachmentAndBindingClearPreserveResourceIdentity()
    {
        var target = new DependencyObject();
        var expression = new DynamicResourceExtension("absent").ProvideValue(null!);
        target.SetValue(ValueProperty, expression);
        Check(Equals(target.GetValue(ValueProperty), "default"));
        System.Windows.Data.BindingOperations.ClearBinding(target, ValueProperty);
        Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)));
        new ResourceDictionary()["unrelated"] = 2;
        target.SetCurrentValue(ValueProperty, "current");
        new ResourceDictionary()["absent"] = "unrelated scope";
        Check(Equals(target.GetValue(ValueProperty), "current"));
        target.ClearValue(ValueProperty);
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue));
    }

    [Test]
    public void MarkupTargetsAndReceiverServices()
    {
        var extension = new DynamicResourceExtension("key");
        Check(extension.ProvideValue(new TargetService(null!, null!)) is Expression);
        Check(extension.ProvideValue(new EmptyService()) is Expression);
        Check(extension.ProvideValue(new TargetService(new MarkupReceiver(), typeof(MarkupReceiver).GetProperty(nameof(MarkupReceiver.Extension))!)) is Expression);
        Check(extension.ProvideValue(new TargetService(new MarkupReceiver(), typeof(MarkupReceiver).GetMethod(nameof(MarkupReceiver.SetExtension))!)) is Expression);
        Throws<System.Windows.Markup.XamlParseException>(() => extension.ProvideValue(new TargetService(new object(), null!)));
        Throws<System.Windows.Markup.XamlParseException>(() => extension.ProvideValue(new TargetService(new object(), new object())));
        Throws<System.Windows.Markup.XamlParseException>(() => extension.ProvideValue(new TargetService(new Setter(), typeof(Setter).GetProperty(nameof(Setter.Value))!)));
        Throws<System.Windows.Markup.XamlParseException>(() => extension.ProvideValue(new TargetService(new Trigger(), typeof(Trigger).GetProperty(nameof(Trigger.Value))!)));
        var receiver = new MarkupReceiver();
        var service = new ReceiverService(receiver, typeof(MarkupReceiver).GetProperty(nameof(MarkupReceiver.Value))!);
        Check(extension.ProvideValue(service) is Expression);
        Check(ReferenceEquals(receiver.Value, extension));
        receiver.Reject = true;
        Throws<System.Windows.Markup.XamlParseException>(() => extension.ProvideValue(service));
    }

    [Test]
    public void MissingResourceUsesMetadataDefaultOverInheritance()
    {
        var parent = new System.Windows.Controls.Border { DataContext = "first" };
        var target = new FrameworkElement();
        parent.Child = target;
        target.SetResourceReference(FrameworkElement.DataContextProperty, "missing context");
        var expression = target.ReadLocalValue(FrameworkElement.DataContextProperty);
        Check(target.DataContext is null);
        parent.DataContext = "second";
        Check(target.DataContext is null);
        target.Resources["missing context"] = "local context";
        parent.DataContext = "third";
        Check(Equals(target.DataContext, "local context"));
        target.Resources.Remove("missing context");
        Check(target.DataContext is null);
        Check(ReferenceEquals(target.ReadLocalValue(FrameworkElement.DataContextProperty), expression));
    }

    [Test]
    public void LookupCallbackReplacementRetiresPendingRequest()
    {
        var target = new FrameworkElement();
        var key = "callback resource";
        var dictionary = new CallbackDictionary { [key] = "resource" };
        target.Resources.MergedDictionaries.Add(dictionary);
        target.SetResourceReference(ValueProperty, key);
        dictionary.Callback = () => target.SetValue(ValueProperty, "winner");
        dictionary[key] = "invalidate";
        Check(Equals(target.GetValue(ValueProperty), "winner"));
        Check(Equals(target.ReadLocalValue(ValueProperty), "winner"));
    }

    [Test]
    public void CurrentOverlaySurvivesUnrelatedChangesAndRetiresOnMatchingSameValue()
    {
        var target = new FrameworkElement();
        var resource = new object();
        target.Resources["key"] = resource;
        target.SetResourceReference(ValueProperty, "key");
        var expression = target.ReadLocalValue(ValueProperty);
        target.SetCurrentValue(ValueProperty, "current");
        target.Resources["other"] = "unrelated key";
        Check(Equals(target.GetValue(ValueProperty), "current"));
        var unrelated = new ResourceDictionary { ["key"] = resource };
        Check(Equals(target.GetValue(ValueProperty), "current"));
        unrelated.Clear();
        Check(Equals(target.GetValue(ValueProperty), "current"));
        target.SetValue(NumberProperty, 7);
        target.ClearValue(NumberProperty);
        Check(Equals(target.GetValue(ValueProperty), "current"));
        target.Resources["key"] = resource;
        Check(ReferenceEquals(target.GetValue(ValueProperty), resource));
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), expression));
    }

    [Test]
    public void CurrentOverlayTracksMergedScopeAndMatchingRemovals()
    {
        var target = new FrameworkElement();
        var merged = new ResourceDictionary { ["key"] = "resource" };
        target.Resources.MergedDictionaries.Add(merged);
        target.SetResourceReference(ValueProperty, "key");
        target.SetCurrentValue(ValueProperty, "current");
        merged["other"] = "unrelated";
        Check(Equals(target.GetValue(ValueProperty), "current"));
        merged["key"] = "resource";
        Check(Equals(target.GetValue(ValueProperty), "resource"));
        target.SetCurrentValue(ValueProperty, "current");
        merged.Remove("key");
        Check(Equals(target.GetValue(ValueProperty), "default"));
        target.SetCurrentValue(ValueProperty, "current");
        merged.Add("key", "added");
        Check(Equals(target.GetValue(ValueProperty), "added"));
        target.SetCurrentValue(ValueProperty, "current");
        merged.Clear();
        Check(Equals(target.GetValue(ValueProperty), "default"));
    }

    [Test]
    public void InitializationKeepsAcceptedEditsVisibleAndFailedRemovalKeepsCurrent()
    {
        var target = new FrameworkElement();
        target.Resources["key"] = "first";
        target.SetResourceReference(ValueProperty, "key");
        target.Resources.BeginInit();
        target.Resources["key"] = "during init";
        Check(Equals(target.GetValue(ValueProperty), "during init"));
        target.Resources.EndInit();
        target.SetCurrentValue(ValueProperty, "current");
        var entries = (ICollection<KeyValuePair<object, object>>)target.Resources;
        Check(!entries.Remove(new("key", "wrong value")));
        target.Resources["other"] = "force ordinary refresh";
        Check(Equals(target.GetValue(ValueProperty), "current"));
        Check(entries.Remove(new("key", "during init")));
        Check(Equals(target.GetValue(ValueProperty), "default"));
        target.SetCurrentValue(ValueProperty, "current");
        target.Resources.Remove("key");
        target.Resources["other"] = "refresh again";
        Check(Equals(target.GetValue(ValueProperty), "current"));
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Resource contract failed.");
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    private sealed class TargetService(object target, object property) : IServiceProvider, IProvideValueTarget
    {
        public object TargetObject => target;
        public object TargetProperty => property;
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) ? this : null;
    }

    private sealed class EmptyService : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }

    private sealed class CallbackDictionary : ResourceDictionary
    {
        public Action? Callback;
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            canCache = true;
        }
    }

    private sealed class ReceiverService(object target, object property) : IServiceProvider, IProvideValueTarget, System.Xaml.IXamlSchemaContextProvider
    {
        public object TargetObject => target;
        public object TargetProperty => property;
        public System.Xaml.XamlSchemaContext SchemaContext { get; } = new();
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) || serviceType == typeof(System.Xaml.IXamlSchemaContextProvider) ? this : null;
    }

    [XamlSetMarkupExtension(nameof(Receive))]
    public sealed class MarkupReceiver
    {
        public object? Value { get; set; }
        public MarkupExtension? Extension { get; set; }
        public bool Reject { get; set; }
        public static void SetExtension(object target, MarkupExtension extension) => ((MarkupReceiver)target).Extension = extension;
        public static void Receive(object target, XamlSetMarkupExtensionEventArgs arguments)
        {
            var receiver = (MarkupReceiver)target;
            if (receiver.Reject) return;
            receiver.Value = arguments.MarkupExtension;
            arguments.Handled = true;
        }
    }

    private sealed class StyledTarget : FrameworkElement
    {
        public void SetLower(object value) => SetStyleValue(ValueProperty, value);
    }

    private sealed class CoercingTarget : FrameworkElement
    {
        public static readonly DependencyProperty Property = DependencyProperty.Register("Coerced", typeof(object), typeof(CoercingTarget), new PropertyMetadata("default", null, Coerce));
        public bool Replace;
        private static object Coerce(DependencyObject owner, object value)
        {
            var target = (CoercingTarget)owner;
            if (target.Replace)
            {
                target.Replace = false;
                target.SetValue(Property, "winner");
            }

            return value;
        }
    }
}
