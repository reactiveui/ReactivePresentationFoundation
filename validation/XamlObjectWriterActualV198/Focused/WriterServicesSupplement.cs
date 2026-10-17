using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;

// SOURCE-GUIDED supplemental public API assertions. These are independent of the
// 200 genuine-runtime frozen cases and make no claim to extend that oracle.
internal static class WriterServicesSupplement
{
    internal static void Run()
    {
        AmbientAndServices();
        RootServices();
        Fixups(false);
        Fixups(true);
        foreach (bool register in new[] { false, true })
            foreach (bool external in new[] { false, true }) Names(register, external);
        Console.WriteLine("writer: SOURCE-GUIDED service supplements passed (separate from 200 genuine frozen cases)");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("SOURCE-GUIDED writer services: " + message);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("SOURCE-GUIDED expected " + typeof(T).Name);
    }

    private static void ThrowsArgument(Action action, string parameter)
    {
        try { action(); }
        catch (ArgumentException error) when (error.GetType() == typeof(ArgumentException))
        {
            Require(error.ParamName == parameter, "ambient validation parameter");
            return;
        }
        throw new InvalidOperationException("SOURCE-GUIDED expected exact ArgumentException");
    }

    private static void Set(XamlObjectWriter writer, XamlMember member, object value)
    {
        writer.WriteStartMember(member);
        writer.WriteValue(value);
        writer.WriteEndMember();
    }

    private static void Extension(XamlObjectWriter writer, Func<IServiceProvider, object> inspect)
    {
        ServiceSupplementExtension.Inspect = inspect;
        try
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ServiceSupplementExtension)));
            writer.WriteEndObject();
        }
        finally { ServiceSupplementExtension.Inspect = null; }
    }

    private static T Service<T>(IServiceProvider provider) where T : class =>
        provider.GetService(typeof(T)) as T ?? throw new InvalidOperationException("Missing " + typeof(T).Name);

    private static void AmbientAndServices()
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings { SourceBamlUri = new Uri("initial.xaml", UriKind.Relative) };
        using var writer = new XamlObjectWriter(schema, settings);
        var node = schema.GetXamlType(typeof(ServiceSupplementNode));
        var theme = node.GetMember(nameof(ServiceSupplementNode.Theme));
        var plain = node.GetMember(nameof(ServiceSupplementNode.Plain));
        writer.WriteNamespace(new NamespaceDeclaration(XamlLanguage.Xaml2006Namespace, "x"));
        writer.WriteNamespace(new NamespaceDeclaration("urn:supplement", "s"));
        writer.WriteStartObject(node);
        Set(writer, theme, "outer");
        writer.WriteStartMember(node.GetMember(nameof(ServiceSupplementNode.Child)));
        writer.WriteStartObject(node);
        Set(writer, theme, "inner");
        writer.WriteStartMember(node.GetMember(nameof(ServiceSupplementNode.Value)));
        IServiceProvider? captured = null;
        int completed = 0, removed = 0;
        Extension(writer, provider =>
        {
            captured = provider;
            Throws<ArgumentNullException>(() => provider.GetService(null!));
            Require(provider.GetService(typeof(IDisposable)) is null, "unknown service");
            Require(ReferenceEquals(provider.GetService(typeof(IServiceProvider)), provider), "provider service identity");
            var target = Service<IProvideValueTarget>(provider);
            Require(target.TargetObject is ServiceSupplementNode { Theme: "inner" }, "target instance");
            Require((target.TargetProperty as System.Reflection.PropertyInfo)?.Name == nameof(ServiceSupplementNode.Value), "target member");
            Require(Service<IRootObjectProvider>(provider).RootObject is ServiceSupplementNode { Theme: "outer" }, "root instance");
            Require(ReferenceEquals(Service<IXamlSchemaContextProvider>(provider).SchemaContext, schema), "schema identity");
            Require(Service<IDestinationTypeProvider>(provider).GetDestinationType() == typeof(object), "destination type");
            var context = Service<ITypeDescriptorContext>(provider);
            Require(context.Container is null && ReferenceEquals(context.Instance, target.TargetObject), "descriptor context target");
            Require(context.PropertyDescriptor?.Name == nameof(ServiceSupplementNode.Value), "property descriptor");
            Require(context.OnComponentChanging(), "component changing permitted");
            context.OnComponentChanged();
            var uri = Service<IUriContext>(provider);
            Require(uri.BaseUri is null, "initial context URI is independent of SourceBamlUri");
            uri.BaseUri = new Uri("changed.xaml", UriKind.Relative);
            Require(uri.BaseUri.OriginalString == "changed.xaml", "URI update");
            var factory = Service<IXamlObjectWriterFactory>(provider);
            Require(!ReferenceEquals(factory, provider), "factory separated");
            var copy = factory.GetParentSettings();
            Require(copy.SourceBamlUri.OriginalString == "initial.xaml", "factory settings retain SourceBamlUri independently of context URI");
            copy.SourceBamlUri = new Uri("copy.xaml", UriKind.Relative);
            Require(factory.GetParentSettings().SourceBamlUri.OriginalString == "initial.xaml", "settings copy isolation");
            using (var child = factory.GetXamlObjectWriter(new XamlObjectWriterSettings { SourceBamlUri = new Uri("child.xaml", UriKind.Relative) }))
            {
                Require(ReferenceEquals(child.SchemaContext, schema), "child schema");
                child.WriteStartObject(node);
                child.WriteStartMember(node.GetMember(nameof(ServiceSupplementNode.Value)));
                Extension(child, childProvider =>
                {
                    Require(Service<IUriContext>(childProvider).BaseUri.OriginalString == "changed.xaml", "child inherits captured context URI");
                    Require(Service<IXamlObjectWriterFactory>(childProvider).GetParentSettings().SourceBamlUri.OriginalString == "child.xaml", "child retains supplied settings independently of captured URI");
                    return "child inspected";
                });
                child.WriteEndMember();
                child.WriteEndObject();
                Require(child.Result is ServiceSupplementNode, "factory child constructs graph");
            }
            var ns = Service<IXamlNamespaceResolver>(provider);
            Throws<ArgumentNullException>(() => ns.GetNamespace(null!));
            Require(ns.GetNamespace("missing") is null && ns.GetNamespace("s") == "urn:supplement", "namespace lookup");
            Require(ns.GetNamespacePrefixes().Any(p => p.Prefix == "s" && p.Namespace == "urn:supplement"), "namespace enumeration");
            var types = Service<IXamlTypeResolver>(provider);
            Throws<ArgumentNullException>(() => types.Resolve(null!));
            Require(types.Resolve("x:String") == typeof(string), "qualified type resolution");
            Throws<XamlObjectWriterException>(() => types.Resolve("x:SupplementMissingType"));
            var names = Service<IXamlNameResolver>(provider);
            Require(names.IsFixupTokenAvailable, "active frame permits token");
            Throws<ArgumentNullException>(() => names.Resolve(null!));
            Throws<ArgumentNullException>(() => names.GetFixupToken(null!));
            Throws<ArgumentNullException>(() => names.GetFixupToken(null!, true));
            Require(names.Resolve("absent", out bool initialized) is null && !initialized, "unresolved name state");
            Require(names.GetFixupToken(new[] { "later" }) is not null, "deferred token");
            Require(names.GetFixupToken(new[] { "later" }, true) is not null, "direct token");
            EventHandler retained = (_, _) => completed++;
            EventHandler discarded = (_, _) => removed++;
            names.OnNameScopeInitializationComplete += retained;
            names.OnNameScopeInitializationComplete += discarded;
            names.OnNameScopeInitializationComplete -= discarded;
            var ambient = Service<IAmbientProvider>(provider);
            Throws<ArgumentNullException>(() => ambient.GetAllAmbientValues((XamlType[])null!));
            Throws<ArgumentNullException>(() => ambient.GetFirstAmbientValue((XamlType[])null!));
            Throws<ArgumentNullException>(() => ambient.GetAllAmbientValues(null, (XamlMember[])null!));
            Throws<ArgumentNullException>(() => ambient.GetFirstAmbientValue(null, (XamlMember[])null!));
            Throws<ArgumentNullException>(() => ambient.GetAllAmbientValues(null, false, null, (XamlMember[])null!));
            Require(!ambient.GetAllAmbientValues(Array.Empty<XamlType>()).Any(), "empty object query");
            Require(ambient.GetFirstAmbientValue(Array.Empty<XamlType>()) is null, "empty object first");
            Require(!ambient.GetAllAmbientValues(null, Array.Empty<XamlMember>()).Any(), "empty member query");
            Require(ambient.GetFirstAmbientValue(null, Array.Empty<XamlMember>()) is null, "empty member first");
            ThrowsArgument(() => ambient.GetAllAmbientValues(schema.GetXamlType(typeof(string))).ToArray(), "types");
            ThrowsArgument(() => ambient.GetFirstAmbientValue(schema.GetXamlType(typeof(string))), "types");
            ThrowsArgument(() => ambient.GetAllAmbientValues(null, plain).ToArray(), "properties");
            ThrowsArgument(() => ambient.GetFirstAmbientValue(null, plain), "properties");
            ThrowsArgument(() => ambient.GetAllAmbientValues(null, false, null, plain).ToArray(), "properties");
            Require(!ambient.GetAllAmbientValues(schema.GetXamlType(typeof(ServiceSupplementUnmatchedAmbient))).Any(), "unmatched ambient object query");
            var objects = ambient.GetAllAmbientValues(node).ToArray();
            Require(objects.Length == 2 && ReferenceEquals(objects[0], target.TargetObject), "ambient objects inner first");
            Require(ReferenceEquals(ambient.GetFirstAmbientValue(node), objects[0]), "first object query");
            var properties = ambient.GetAllAmbientValues(null, theme).ToArray();
            Require(properties.Length == 2 && Equals(properties[0].Value, "inner") && Equals(properties[1].Value, "outer"), "ambient property order");
            Require(properties.All(p => ReferenceEquals(p.RetrievedProperty, theme)), "ambient property metadata");
            Require(Equals(ambient.GetFirstAmbientValue(null, theme)?.Value, "inner"), "first property query");
            foreach (bool liveOnly in new[] { false, true })
            {
                var mixed = ambient.GetAllAmbientValues(Array.Empty<XamlType>(), liveOnly, new[] { node }, theme).ToArray();
                Require(mixed.Length == 4 && mixed[0].RetrievedProperty is null && ReferenceEquals(mixed[0].Value, objects[0]), "mixed ambient object metadata");
                var ceiling = ambient.GetAllAmbientValues(new[] { node }, liveOnly, new[] { node }, theme).ToArray();
                Require(ceiling.Length == 2 && Equals(ceiling[1].Value, "inner"), "inclusive nearest ceiling");
                Require(ambient.GetAllAmbientValues(new[] { schema.GetXamlType(typeof(string)) }, liveOnly, null, theme).Count() == 2, "unmatched ceiling permits ancestors");
            }
            return "inspected";
        });
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        Require(completed == 1 && removed == 0, "scope completion subscriptions");
        Require(!Service<IXamlNameResolver>(captured!).IsFixupTokenAvailable, "completed graph has no active frame");
        Require(writer.Result is ServiceSupplementNode { Child: ServiceSupplementNode { Value: "inspected" } }, "extension value assigned");
        writer.Clear();
        Require(Service<IUriContext>(captured!).BaseUri.OriginalString == "changed.xaml", "Clear retains context URI");
    }

    private static void RootServices()
    {
        using var writer = new XamlObjectWriter(new XamlSchemaContext());
        Extension(writer, provider =>
        {
            var target = Service<IProvideValueTarget>(provider);
            Require(target.TargetObject is null && target.TargetProperty is null, "root extension has no destination");
            Require(Service<IDestinationTypeProvider>(provider).GetDestinationType() is null, "root destination type");
            var context = Service<ITypeDescriptorContext>(provider);
            Require(context.PropertyDescriptor is null && context.Instance is null, "root descriptor context");
            return "root provided";
        });
        Require(Equals(writer.Result, "root provided"), "root extension result");
    }

    private static void Fixups(bool direct)
    {
        using var writer = new XamlObjectWriter(new XamlSchemaContext());
        var node = writer.SchemaContext.GetXamlType(typeof(ServiceSupplementNode));
        writer.WriteStartObject(node);
        writer.WriteStartMember(node.GetMember(nameof(ServiceSupplementNode.Value)));
        int calls = 0;
        Extension(writer, provider =>
        {
            calls++;
            var names = Service<IXamlNameResolver>(provider);
            var found = names.Resolve("later");
            return found ?? names.GetFixupToken(new[] { "later" }, direct);
        });
        writer.WriteEndMember();
        writer.WriteStartMember(node.GetMember(nameof(ServiceSupplementNode.Child)));
        writer.WriteStartObject(node);
        Set(writer, XamlLanguage.Name, "later");
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var root = (ServiceSupplementNode)writer.Result;
        Require(root.Child is ServiceSupplementNode && ReferenceEquals(root.Value, root.Child), "forward name fixup assignment");
        Require(calls == (direct ? 1 : 2), "direct assignment versus extension reevaluation");
    }

    private static void Names(bool register, bool hasExternal)
    {
        var external = hasExternal ? new ServiceSupplementScope() : null;
        object externalValue = new();
        external?.RegisterName("external", externalValue);
        using var writer = new XamlObjectWriter(new XamlSchemaContext(), new XamlObjectWriterSettings
        { ExternalNameScope = external, RegisterNamesOnExternalNamescope = register });
        var node = writer.SchemaContext.GetXamlType(typeof(ServiceSupplementNode));
        writer.WriteStartObject(node);
        Set(writer, node.GetMember(nameof(ServiceSupplementNode.Theme)), "named");
        Set(writer, XamlLanguage.Name, "root");
        var scope = writer.RootNameScope;
        object local = new();
        scope.RegisterName("local", local);
        scope.RegisterName("local", local);
        Throws<ArgumentNullException>(() => scope.RegisterName(null!, local));
        Throws<ArgumentNullException>(() => scope.RegisterName("null", null!));
        Throws<ArgumentException>(() => scope.RegisterName("local", new object()));
        Require(ReferenceEquals(scope.FindName("local"), local), "local scope lookup");
        Require(ReferenceEquals(scope.FindName("external"), hasExternal ? externalValue : null), "external fallback");
        Require(scope.FindName("missing") is null, "scope missing name");
        Require(external?.FindName("local") == (hasExternal && register ? local : null), "external registration setting");
        scope.UnregisterName("local");
        scope.UnregisterName("missing");
        Require(scope.FindName("local") is null && external?.FindName("local") is null, "unregister propagation");
        writer.WriteStartMember(node.GetMember(nameof(ServiceSupplementNode.Value)));
        IXamlNameResolver? resolver = null;
        Extension(writer, provider =>
        {
            resolver = Service<IXamlNameResolver>(provider);
            Require(resolver.Resolve("root", out bool initialized) is null && !initialized, "active named root is unfinished");
            Require(ReferenceEquals(resolver.Resolve("external"), hasExternal ? externalValue : null), "service external resolution");
            Require(resolver.GetAllNamesAndValuesInScope().Any(p => p.Key == "root"), "local names enumeration");
            Require(!resolver.GetAllNamesAndValuesInScope().Any(p => p.Key == "external"), "external names stay external");
            return "names checked";
        });
        writer.WriteEndMember();
        writer.WriteEndObject();
        Require(ReferenceEquals(resolver!.Resolve("root", out bool done), writer.Result) && done, "completed named root resolution");
        Require(ReferenceEquals(scope.FindName("root"), writer.Result), "root registration retained");
    }
}

[Ambient]
public sealed class ServiceSupplementNode
{
    [Ambient] public string? Theme { get; set; }
    public string? Plain { get; set; }
    public object? Child { get; set; }
    public object? Value { get; set; }
}

[Ambient]
public sealed class ServiceSupplementUnmatchedAmbient { }

public sealed class ServiceSupplementExtension : MarkupExtension
{
    internal static Func<IServiceProvider, object>? Inspect { get; set; }
    private readonly Func<IServiceProvider, object>? _inspect = Inspect;
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        (_inspect ?? throw new InvalidOperationException("Supplement callback missing"))(serviceProvider);
}

public sealed class ServiceSupplementScope : INameScope
{
    private readonly Dictionary<string, object> _values = new(StringComparer.Ordinal);
    public object? FindName(string name) => _values.TryGetValue(name, out var value) ? value : null;
    public void RegisterName(string name, object scopedElement) => _values[name] = scopedElement;
    public void UnregisterName(string name) => _values.Remove(name);
}
