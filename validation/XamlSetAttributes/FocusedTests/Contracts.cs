using System.Reflection;
using System.Windows.Markup;

public sealed class Contracts
{
    [Test]
    public void HandlerNamesStayOpaqueAndRetainIdentity()
    {
        string?[] names = [null, "", " ", "Handle", "missing.Type.Handler", "bad\0name", "日本語", new string('h', 4096)];
        foreach (var name in names)
        {
            var markup = new XamlSetMarkupExtensionAttribute(name);
            var converter = new XamlSetTypeConverterAttribute(name);
            Require(ReferenceEquals(name, markup.XamlSetMarkupExtensionHandler));
            Require(ReferenceEquals(name, converter.XamlSetTypeConverterHandler));
            Require(ReferenceEquals(name, markup.XamlSetMarkupExtensionHandler));
            Require(ReferenceEquals(name, converter.XamlSetTypeConverterHandler));
        }
    }

    [Test]
    public void AttributeUsageAndInheritance()
    {
        foreach (var type in new[] { typeof(XamlSetMarkupExtensionAttribute), typeof(XamlSetTypeConverterAttribute) })
        {
            var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
            Require(usage.ValidOn == AttributeTargets.Class && !usage.AllowMultiple && usage.Inherited && type.IsSealed);
        }
        Require(typeof(Derived).GetCustomAttribute<XamlSetMarkupExtensionAttribute>()!.XamlSetMarkupExtensionHandler == "BaseMarkup");
        Require(typeof(Derived).GetCustomAttribute<XamlSetTypeConverterAttribute>()!.XamlSetTypeConverterHandler == "BaseConverter");
        Require(typeof(Override).GetCustomAttribute<XamlSetMarkupExtensionAttribute>()!.XamlSetMarkupExtensionHandler == "OverrideMarkup");
        Require(typeof(Override).GetCustomAttribute<XamlSetTypeConverterAttribute>()!.XamlSetTypeConverterHandler == "OverrideConverter");
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Contract mismatch.");
    }

    [XamlSetMarkupExtension("BaseMarkup"), XamlSetTypeConverter("BaseConverter")]
    private class Base;
    private class Derived : Base;
    [XamlSetMarkupExtension("OverrideMarkup"), XamlSetTypeConverter("OverrideConverter")]
    private sealed class Override : Derived;
}
