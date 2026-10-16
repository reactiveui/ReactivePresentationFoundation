using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;

namespace XamlNamespaceContracts;

public static class Calls
{
    public static int Control() => typeof(IComponentConnector).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int StorageMatrix()
    {
        string?[] namespaces = [null, string.Empty, "urn:sample"];
        string?[] prefixes = [null, string.Empty, "sample"];
        foreach (var ns in namespaces)
        {
            foreach (var prefix in prefixes)
            {
                var declaration = ForwardNullable(ns: ns, prefix: prefix);
                var other = ForwardNullable(ns: ns, prefix: prefix);
                if (!ReferenceEquals(declaration.Namespace, ns) || !ReferenceEquals(declaration.Prefix, prefix)
                    || !declaration.Equals(declaration) || declaration.Equals(other)
                    || declaration.Equals(new object()) || declaration.GetHashCode() != declaration.GetHashCode()
                    || declaration.Equals(null)) return -1;
            }
        }

        return 31;
    }

    public static int Exchange()
    {
        const string xml = "<root xmlns='urn:root' xmlns:p='urn:outer'><p:child xmlns='urn:child-default' xmlns:p='urn:inner' xmlns:q='urn:extra'/></root>";
        using var reader = XmlReader.Create(new StringReader(xml));
        if (reader.MoveToContent() != XmlNodeType.Element || reader.LocalName != "root") return -1;
        var outer = new ReaderProvider(reader);
        if (!reader.Read() || reader.LocalName != "child" || reader.NamespaceURI != "urn:inner") return -1;
        var inner = new ReaderProvider(reader);
        var extension = new LookupExtension { Prefix = "p" };
        if (!Equals(extension.ProvideValue(serviceProvider: outer), "urn:outer")
            || !Equals(extension.ProvideValue(serviceProvider: inner), "urn:inner")) return -1;
        var mappings = Enumerate(inner)?.ToArray();
        if (mappings is null || mappings.Length < 4 || mappings.Any(item => Resolve(inner, prefix: item.Prefix) != item.Namespace)
            || Resolve(inner, prefix: string.Empty) != "urn:child-default"
            || Resolve(inner, prefix: "q") != "urn:extra" || Resolve(inner, prefix: null) is not null
            || Resolve(inner, prefix: "missing") is not null || Resolve(outer, prefix: "p") != "urn:outer") return -1;
        return 31;
    }

    public static int Unavailable()
    {
        using var reader = XmlReader.Create(new StringReader("<root/>"));
        reader.MoveToContent();
        var provider = new ReaderProvider(reader, enabled: false);
        return new LookupExtension { Prefix = "p" }.ProvideValue(provider) is null
            && provider.GetService(typeof(IXamlNamespaceResolver)) is null ? 31 : -1;
    }

    public static int DerivedAndThread()
    {
        var declaration = new DerivedDeclaration(ns: null, prefix: "sample");
        if (declaration.Namespace is not null || declaration.Prefix != "sample" || declaration.Tag != 17) return -1;
        var passed = false;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var created = ForwardNullable(ns: "urn:thread", prefix: null);
                passed = declaration.Namespace is null && declaration.Prefix == "sample"
                    && created.Namespace == "urn:thread" && created.Prefix is null;
            }
            catch (Exception observed) { error = observed; }
        });
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(5))) return -1;
        return passed && error is null ? 31 : -1;
    }

    public static NamespaceDeclaration ForwardNullable(string? ns, string? prefix) => new(ns: ns, prefix: prefix);
    public static string? Resolve(IXamlNamespaceResolver resolver, string? prefix) => resolver.GetNamespace(prefix: prefix);
    public static IEnumerable<NamespaceDeclaration>? Enumerate(IXamlNamespaceResolver resolver) => resolver.GetNamespacePrefixes();

    private sealed class DerivedDeclaration(string? ns, string? prefix) : NamespaceDeclaration(ns: ns, prefix: prefix)
    {
        public int Tag => 17;
    }

    private sealed class LookupExtension : MarkupExtension
    {
        public string? Prefix { get; init; }
        public override object? ProvideValue(IServiceProvider serviceProvider) =>
            (serviceProvider.GetService(typeof(IXamlNamespaceResolver)) as IXamlNamespaceResolver)?.GetNamespace(prefix: Prefix);
    }

    // This user-owned adapter snapshots an actual XmlReader scope. It is not a framework parser or provider.
    private sealed class ReaderProvider : IServiceProvider, IXamlNamespaceResolver
    {
        private readonly Dictionary<string, string> _scope;
        private readonly bool _enabled;
        public ReaderProvider(XmlReader reader, bool enabled = true)
        {
            _scope = new Dictionary<string, string>(((IXmlNamespaceResolver)reader).GetNamespacesInScope(XmlNamespaceScope.All));
            _enabled = enabled;
        }

        public object? GetService(Type serviceType) => _enabled && serviceType == typeof(IXamlNamespaceResolver) ? this : null;
        public string? GetNamespace(string? prefix) => prefix is not null && _scope.TryGetValue(prefix, out var value) ? value : null;
        public IEnumerable<NamespaceDeclaration> GetNamespacePrefixes() => _scope.Select(item => new NamespaceDeclaration(ns: item.Value, prefix: item.Key));
    }
}
