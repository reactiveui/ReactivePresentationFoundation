using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Markup;
using PropertyMetadata = System.Windows.PropertyMetadata;

// Resource notifications and weak subscriber pruning are process-global. Whole-scope
// publication must not interleave with another contract's current-value assertions.
[assembly: NotInParallel]

public class ResourceCoverageContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("ResourceCoverageValue", typeof(object), typeof(ResourceCoverageContracts), new PropertyMetadata("default"));

    [Test]
    public void MissingSchemaMetadataFallsBackToClrTargetValidation()
    {
        var extension = new DynamicResourceExtension("key");
        var receiver = new Receiver();
        var property = typeof(Receiver).GetProperty(nameof(Receiver.Value))!;
        foreach (var schema in new System.Xaml.XamlSchemaContext[] { new(), new EmptySchema(), new OtherSchema() })
        {
            Throws<XamlParseException>(() => extension.ProvideValue(new SchemaService(receiver, property, schema)));
            Check(receiver.Value is null, "Rejected markup must not write the CLR property");
        }
    }

    [Test]
    public void CompiledSourceReplacementAndResetRefreshOwnedExpressions()
    {
        var target = new FrameworkElement();
        target.Resources["key"] = "old";
        target.SetResourceReference(ValueProperty, "key");
        var expression = target.ReadLocalValue(ValueProperty);
        var source = new Uri("coverage/" + Guid.NewGuid() + ".xaml", UriKind.Relative);
        var merged = new ResourceDictionary { ["key"] = "merged" };
        ResourceDictionary.RegisterSource(source, () =>
        {
            var dictionary = new ResourceDictionary { ["other"] = "local" };
            dictionary.MergedDictionaries.Add(merged);
            return dictionary;
        });
        target.Resources.Source = source;
        Check(target.Resources.Source == source, "Source must retain its URI");
        Check(Equals(target.GetValue(ValueProperty), "merged"), "Loaded merged scopes must replace old local values");
        Check(Equals(target.Resources["other"], "local"), "Loaded local entries must be visible");
        target.SetCurrentValue(ValueProperty, "current");
        merged["key"] = "updated";
        Check(Equals(target.GetValue(ValueProperty), "updated"), "Loaded merged dictionaries must invalidate expressions");
        target.Resources.Source = null;
        Check(target.Resources.Source is null && target.Resources.Count == 0 && target.Resources.MergedDictionaries.Count == 0, "Reset must empty both scopes");
        Check(Equals(target.GetValue(ValueProperty), "default"), "Reset must resolve the default");
        Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)), "Source changes must preserve expression identity");
        Throws<KeyNotFoundException>(() => _ = target.Resources["other"]);
        target.Resources.BeginInit();
        target.Resources.Source = source;
        Check(Equals(target.GetValue(ValueProperty), "updated"), "Accepted source edits remain visible during initialization");
        target.Resources.Source = null;
        target.Resources.EndInit();
        Throws<InvalidOperationException>(() => target.Resources.EndInit());
        Check(Equals(target.GetValue(ValueProperty), "default"), "Initialization reset must retain the default");
        target.ClearValue(ValueProperty);
    }

    [Test]
    public void MergedScopeCyclesDoNotInvalidateAnUnrelatedCurrentValue()
    {
        var target = new FrameworkElement();
        target.Resources["key"] = "resource";
        // RefreshResources also looks up an implicit style. Resolve that key locally
        // so this test exercises cycle-safe scope membership, not a cyclic key miss.
        target.Resources[typeof(FrameworkElement)] = new Style(typeof(FrameworkElement));
        var first = new ResourceDictionary();
        var second = new ResourceDictionary();
        first.MergedDictionaries.Add(second);
        second.MergedDictionaries.Add(first);
        try
        {
            target.Resources.MergedDictionaries.Add(first);
            target.SetResourceReference(ValueProperty, "key");
            target.SetCurrentValue(ValueProperty, "current");
            new ResourceDictionary()["key"] = "unowned";
            Check(Equals(target.GetValue(ValueProperty), "current"), "Cycle traversal must reject an unowned dictionary");
            second["key"] = "shadowed";
            Check(Equals(target.GetValue(ValueProperty), "resource"), "An owned nested change must retire current even when shadowed");
        }
        finally
        {
            target.ClearValue(ValueProperty);
            second.MergedDictionaries.Clear();
        }
    }

    [Test]
    public void ScopeReplacementInvalidatesNonElementAndElementExpressions()
    {
        var target = new FrameworkElement();
        target.Resources["key"] = "resource";
        target.SetResourceReference(ValueProperty, "key");
        target.SetCurrentValue(ValueProperty, "current");
        var plain = new DependencyObject();
        plain.SetValue(ValueProperty, new DynamicResourceExtension("missing").ProvideValue(null!));
        plain.SetCurrentValue(ValueProperty, "current");
        try
        {
            // Construction does not activate Application.Current; this setter alone
            // publishes the whole-scope notification exercised by this contract.
            var application = new Application();
            application.Resources = new ResourceDictionary();
            Check(Equals(target.GetValue(ValueProperty), "resource"), "Whole-scope changes must refresh element resources");
            Check(Equals(plain.GetValue(ValueProperty), "default"), "Whole-scope changes must refresh non-element resources");
        }
        finally
        {
            target.ClearValue(ValueProperty);
            plain.ClearValue(ValueProperty);
        }
    }

    [Test]
    public void VisualBridgePreservesAncestorResourceScope()
    {
        var ancestor = new VisualOwner();
        var bridge = new VisualBridge();
        var target = new FrameworkElement();
        ancestor.Add(bridge);
        bridge.Add(target);
        ancestor.Resources["key"] = "ancestor";
        target.SetResourceReference(ValueProperty, "key");
        Check(Equals(target.GetValue(ValueProperty), "ancestor"), "Non-element visual ancestors must not terminate resource lookup");
        ancestor.Resources["key"] = "changed";
        Check(Equals(target.GetValue(ValueProperty), "changed"), "Scope capture must retain the element beyond a visual bridge");
        target.ClearValue(ValueProperty);
    }

    [Test]
    public void EarlierResourceCallbackCanDetachALaterSubscriber()
    {
        var first = new CoercingObject();
        first.SetValue(CoercingObject.Property, new DynamicResourceExtension("missing").ProvideValue(null!));
        var later = new DependencyObject();
        later.SetValue(ValueProperty, new DynamicResourceExtension("missing").ProvideValue(null!));
        try
        {
            first.Callback = () => later.SetValue(ValueProperty, "replacement");
            new Application().Resources = new ResourceDictionary();
            Check(first.Calls > 0, "Whole-scope invalidation must refresh the earlier subscriber");
            Check(Equals(later.ReadLocalValue(ValueProperty), "replacement") && Equals(later.GetValue(ValueProperty), "replacement"), "A queued retired subscriber must not overwrite its replacement");
        }
        finally
        {
            first.Callback = null;
            first.ClearValue(CoercingObject.Property);
            later.ClearValue(ValueProperty);
        }
    }

    [Test]
    public void WeakResourceSubscriptionsDoNotKeepTargetsAlive()
    {
        var element = AbandonedTarget(true);
        var plain = AbandonedTarget(false);
        for (var attempt = 0; attempt < 5 && (element.IsAlive || plain.IsAlive); attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        Check(!element.IsAlive && !plain.IsAlive, "Global resource events must not retain abandoned targets");
        // Both invalidation and change subscribers must safely prune expired weak owners.
        var dictionary = new ResourceDictionary();
        dictionary["key"] = "first";
        dictionary["key"] = "second";
        Check(Equals(dictionary["key"], "second"), "Publication must continue after expired subscribers are removed");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AbandonedTarget(bool element)
    {
        DependencyObject target = element ? new FrameworkElement() : new DependencyObject();
        target.SetValue(ValueProperty, new DynamicResourceExtension("key").ProvideValue(null!));
        Check(Equals(target.GetValue(ValueProperty), "default"), "An absent resource uses metadata default");
        return new WeakReference(target);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    private sealed class VisualOwner : FrameworkElement
    {
        public void Add(System.Windows.Media.Visual child) => AttachVisual(child);
    }

    private sealed class VisualBridge : System.Windows.Media.Visual
    {
        public void Add(System.Windows.Media.Visual child) => AttachVisual(child);
    }

    private sealed class CoercingObject : DependencyObject
    {
        public static readonly DependencyProperty Property = DependencyProperty.Register("CoverageCoerced", typeof(object), typeof(CoercingObject), new PropertyMetadata("default", null, (target, value) =>
        {
            var owner = (CoercingObject)target;
            var callback = owner.Callback;
            owner.Callback = null;
            if (callback is not null)
            {
                owner.Calls++;
                callback();
            }

            return value;
        }));
        public Action? Callback;
        public int Calls;
    }

    public sealed class Receiver { public object? Value { get; set; } }
    private sealed class EmptySchema : System.Xaml.XamlSchemaContext
    {
        public override System.Xaml.XamlType GetXamlType(Type type) => null!;
    }

    private sealed class OtherSchema : System.Xaml.XamlSchemaContext
    {
        public override System.Xaml.XamlType GetXamlType(Type type) => base.GetXamlType(typeof(object));
    }

    private sealed class SchemaService(object target, object property, System.Xaml.XamlSchemaContext schema) : IServiceProvider, IProvideValueTarget, System.Xaml.IXamlSchemaContextProvider
    {
        public object TargetObject => target;
        public object TargetProperty => property;
        public System.Xaml.XamlSchemaContext SchemaContext => schema;
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) || serviceType == typeof(System.Xaml.IXamlSchemaContextProvider) ? this : null;
    }
}
