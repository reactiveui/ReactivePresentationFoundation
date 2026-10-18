using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;

#nullable disable annotations

// Compiled only against the pinned Microsoft SDK. Instances come from the host.
public static class MarkupPrimitivesContractReferenceCallerV1859
{
    public static void VerifyObject(MarkupObject item, Type type, object instance, AttributeCollection attributes)
    {
        Require(ReferenceEquals(item.ObjectType, type), "ObjectType identity");
        Require(ReferenceEquals(item.Instance, instance), "Instance identity");
        Require(ReferenceEquals(item.Attributes, attributes), "object Attributes identity");
    }

    public static IEnumerable<MarkupProperty> Properties(MarkupObject item) => item.Properties;

    public static void AssignRootContext(MarkupObject item, IValueSerializerContext context) => item.AssignRootContext(context);

    public static void VerifyProperty(MarkupProperty property, string name, Type type, object value, string text,
        IEnumerable<Type> references, IEnumerable<MarkupObject> items, AttributeCollection attributes)
    {
        Require(ReferenceEquals(property.Name, name), "Name identity");
        Require(ReferenceEquals(property.PropertyType, type), "PropertyType identity");
        Require(ReferenceEquals(property.Value, value), "Value identity");
        Require(ReferenceEquals(property.StringValue, text), "StringValue identity");
        Require(ReferenceEquals(property.TypeReferences, references), "TypeReferences identity");
        Require(ReferenceEquals(property.Items, items), "Items identity");
        Require(ReferenceEquals(property.Attributes, attributes), "property Attributes identity");
    }

    public static void VerifyDefaults(MarkupProperty property)
    {
        Require(property.PropertyDescriptor is null, "default PropertyDescriptor is null");
        Require(property.DependencyProperty is null, "default DependencyProperty is null");
        Require(!property.IsAttached, "default IsAttached is false");
        Require(!property.IsConstructorArgument, "default IsConstructorArgument is false");
        Require(!property.IsValueAsString, "default IsValueAsString is false");
        Require(!property.IsContent, "default IsContent is false");
        Require(!property.IsKey, "default IsKey is false");
        Require(!property.IsComposite, "default IsComposite is false");
    }

    public static void VerifyOverrides(MarkupProperty property, PropertyDescriptor descriptor, DependencyProperty dependencyProperty)
    {
        Require(ReferenceEquals(property.PropertyDescriptor, descriptor), "PropertyDescriptor override identity");
        Require(ReferenceEquals(property.DependencyProperty, dependencyProperty), "DependencyProperty override identity");
        Require(property.IsAttached && property.IsConstructorArgument && property.IsValueAsString &&
            property.IsContent && property.IsKey && property.IsComposite, "all six virtual bool overrides");
    }

    public static void VerifyOwners()
    {
        Require(typeof(MarkupObject).Assembly.GetName().Name == "WindowsBase", "MarkupObject canonical owner");
        Require(typeof(MarkupProperty).Assembly == typeof(MarkupObject).Assembly, "MarkupProperty canonical owner");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
