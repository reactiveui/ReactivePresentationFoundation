using System.ComponentModel.Design.Serialization;
using System.Windows;

public static class ExactGenuineCaller
{
    public static void Verify()
    {
        var key = new object();
        var extension = new DynamicResourceExtension(key);
        Require(ReferenceEquals(extension.ResourceKey, key));
        var first = extension.ProvideValue(null!);
        Require(first is Expression && !ReferenceEquals(first, extension.ProvideValue(null!)));
        var converter = new DynamicResourceExtensionConverter();
        Require(converter.CanConvertTo(null, typeof(InstanceDescriptor)));
        var descriptor = converter.ConvertTo(null, null, extension, typeof(InstanceDescriptor)) as InstanceDescriptor
            ?? throw new InvalidOperationException("Dynamic resource converter must return an instance descriptor.");
        var reconstructed = descriptor.Invoke() as DynamicResourceExtension
            ?? throw new InvalidOperationException("Dynamic resource descriptor must reconstruct the extension.");
        Require(ReferenceEquals(reconstructed.ResourceKey, key));
        var target = new FrameworkElement();
        var property = DependencyProperty.RegisterAttached("ResourceProbe", typeof(object), typeof(ExactGenuineCaller), new PropertyMetadata("default"));
        target.SetValue(property, first);
        Require(ReferenceEquals(target.ReadLocalValue(property), first));
        Require(Equals(target.GetValue(property), "default"));
        target.Resources[key] = "resolved";
        Require(Equals(target.GetValue(property), "resolved"));
        target.Resources[key] = null!;
        Require(Equals(target.GetValue(property), "default"));
        Require(target.FindResource(key) is null);
        target.Resources.Remove(key);
        Require(Equals(target.GetValue(property), "default"));
        target.SetCurrentValue(property, "current");
        Require(ReferenceEquals(target.ReadLocalValue(property), first));
        target.Resources[key] = "next";
        Require(Equals(target.GetValue(property), "next"));
        target.ClearValue(property);
        Require(ReferenceEquals(target.ReadLocalValue(property), DependencyProperty.UnsetValue));
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Dynamic resource reference contract failed.");
    }
}
