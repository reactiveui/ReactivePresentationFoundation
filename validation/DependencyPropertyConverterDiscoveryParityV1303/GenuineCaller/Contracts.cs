using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

public static class DependencyPropertyConverterDiscoveryReferenceCaller
{
    private const string CanonicalConverter = "System.Windows.Markup.DependencyPropertyConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null";

    public static void Verify()
    {
        var attribute = (TypeConverterAttribute?)TypeDescriptor.GetAttributes(typeof(DependencyProperty))[typeof(TypeConverterAttribute)];
        Check(attribute?.ConverterTypeName == CanonicalConverter, "canonical converter metadata");
        Check(Type.GetType(CanonicalConverter, throwOnError: true) == typeof(DependencyPropertyConverter), "canonical assembly-qualified binding");
        var converter = TypeDescriptor.GetConverter(typeof(DependencyProperty));
        Check(converter.GetType() == typeof(DependencyPropertyConverter), "TypeDescriptor discovers real converter");
        var context = new Context();
        var expected = Owner.Token;
        var actual = converter.ConvertFrom(context, CultureInfo.InvariantCulture, "  test:Owner.Token  ");
        Check(ReferenceEquals(actual, expected), "discovered converter resolves registered identity");
        Check(context.ServiceRequests == 1 && context.ResolveCalls == 1 && context.Requested == "test:Owner", "real XAML type resolver context");
    }

    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
    }

    public sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty Token = DependencyProperty.Register("Token", typeof(int), typeof(Owner));
    }

    private sealed class Context : ITypeDescriptorContext, IXamlTypeResolver
    {
        internal int ServiceRequests;
        internal int ResolveCalls;
        internal string? Requested;
        public IContainer? Container => null;
        public object? Instance => null;
        public PropertyDescriptor? PropertyDescriptor => null;
        public object? GetService(Type serviceType)
        {
            Check(serviceType == typeof(IXamlTypeResolver), "requested IXamlTypeResolver");
            ServiceRequests++;
            return this;
        }
        public Type Resolve(string qualifiedTypeName)
        {
            Requested = qualifiedTypeName;
            ResolveCalls++;
            return typeof(Owner);
        }
        public void OnComponentChanged() { }
        public bool OnComponentChanging() => true;
    }
}
