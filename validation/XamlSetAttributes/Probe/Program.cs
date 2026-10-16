using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

internal static class Program
{
    private static void Main(string[] args)
    {
        var path = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == "System.Xaml" ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        File.WriteAllText(args[1], JsonSerializer.Serialize(new { path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows = Observe() }, new JsonSerializerOptions { WriteIndented = true }));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object[] Observe()
    {
        var rows = new List<object>();
        string?[] names = [null, "", " ", "Handle", "missing.Type.Handle", "bad\0name", "日本語", new string('h', 4096)];
        foreach (var name in names)
        {
            var markup = new XamlSetMarkupExtensionAttribute(name);
            var converter = new XamlSetTypeConverterAttribute(name);
            rows.Add(new { kind = "names", input = name, markup.XamlSetMarkupExtensionHandler, converter.XamlSetTypeConverterHandler,
                markupIdentity = ReferenceEquals(name, markup.XamlSetMarkupExtensionHandler), converterIdentity = ReferenceEquals(name, converter.XamlSetTypeConverterHandler),
                repeatedReads = ReferenceEquals(markup.XamlSetMarkupExtensionHandler, markup.XamlSetMarkupExtensionHandler) && ReferenceEquals(converter.XamlSetTypeConverterHandler, converter.XamlSetTypeConverterHandler) });
        }
        foreach (var type in new[] { typeof(XamlSetMarkupExtensionAttribute), typeof(XamlSetTypeConverterAttribute) })
        {
            var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
            rows.Add(new { kind = "usage", type = type.FullName, validOn = usage.ValidOn.ToString(), usage.AllowMultiple, usage.Inherited });
        }
        rows.Add(new { kind = "inheritance", markup = typeof(Derived).GetCustomAttribute<XamlSetMarkupExtensionAttribute>()!.XamlSetMarkupExtensionHandler,
            converter = typeof(Derived).GetCustomAttribute<XamlSetTypeConverterAttribute>()!.XamlSetTypeConverterHandler,
            overrideMarkup = typeof(Override).GetCustomAttribute<XamlSetMarkupExtensionAttribute>()!.XamlSetMarkupExtensionHandler,
            overrideConverter = typeof(Override).GetCustomAttribute<XamlSetTypeConverterAttribute>()!.XamlSetTypeConverterHandler });
        return rows.ToArray();
    }

    [XamlSetMarkupExtension("BaseMarkup"), XamlSetTypeConverter("BaseConverter")]
    private class Base;
    private class Derived : Base;
    [XamlSetMarkupExtension("OverrideMarkup"), XamlSetTypeConverter("OverrideConverter")]
    private sealed class Override : Derived;
}
