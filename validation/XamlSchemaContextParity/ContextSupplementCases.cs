using System.ComponentModel;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

// Supplemental assertions are compiled by the root actual-DLL runner. The frozen
// canonical caller remains the behavioral comparison fixture.
public static class ContextSupplementCases
{
    public static Dictionary<string, object> Run()
    {
        var rows = new Dictionary<string, object>();
        void Check(string name, bool condition)
        {
            if (!condition) throw new InvalidOperationException("Context supplement failed: " + name);
            rows[name] = true;
        }

        var context = new ContextAccess();
        var descriptors = new XamlType[128];
        Parallel.For(0, descriptors.Length, i => descriptors[i] = context.GetXamlType(typeof(ContextSupplementFixture.Widget)));
        Check("parallel.type.publication", descriptors.All(t => ReferenceEquals(t, descriptors[0])));
        var converters = new XamlValueConverter<TypeConverter>[128];
        Parallel.For(0, converters.Length, i => converters[i] = context.Converter(typeof(StringConverter), descriptors[0]));
        Check("parallel.converter.publication", converters.All(v => ReferenceEquals(v, converters[0])));
        string clr = "clr-namespace:ContextSupplementFixture;assembly=" + typeof(ContextSupplementFixture.Widget).Assembly.GetName().Name;
        var collections = new ICollection<XamlType>[128];
        Parallel.For(0, collections.Length, i => collections[i] = context.GetAllXamlTypes(clr));
        Check("parallel.enumeration.content.equal", collections.All(v => v.SequenceEqual(collections[0])));
        Check("enumeration.cached", ReferenceEquals(context.GetAllXamlTypes(clr), context.GetAllXamlTypes(clr)));
        Check("parallel.enumeration.content", collections[0].Any(t => t.UnderlyingType == typeof(ContextSupplementFixture.Widget)));
        var namespaceContext = new XamlSchemaContext([typeof(ContextSupplementFixture.Widget).Assembly]);
        var namespaces = new IEnumerable<string>[128];
        Parallel.For(0, namespaces.Length, i => namespaces[i] = namespaceContext.GetAllXamlNamespaces());
        Check("parallel.namespaces.contents.equal", namespaces.All(v => v.SequenceEqual(namespaces[0])));
        Check("namespaces.cached", ReferenceEquals(namespaceContext.GetAllXamlNamespaces(), namespaceContext.GetAllXamlNamespaces()));

        var retry = new ContextAccess { FailResolve = true };
        var name = new XamlTypeName(clr, "Widget");
        bool failed = false;
        try { _ = retry.GetXamlType(name); } catch (InvalidOperationException) { failed = true; }
        Check("resolve.exception", failed);
        Check("resolve.failed.publication.retry", retry.GetXamlType(name).UnderlyingType == typeof(ContextSupplementFixture.Widget));

        string target = "urn:context:supplement:target";
        string old = "urn:context:supplement:old";
        Assembly assembly = CreateMappingAssembly("ContextSupplementCompatibility", target, ["a", "long", "z", "A"], old);
        var scoped = new XamlSchemaContext([assembly]);
        bool duplicateFailed = false;
        try { _ = scoped.TryGetCompatibleXamlNamespace(old, out _); } catch (XamlSchemaException) { duplicateFailed = true; }
        Check("compat.duplicate.identical.rejected", duplicateFailed);
        Assembly firstMapping = CreateMappingAssembly("ContextSupplementFirstMapping", target, ["f"], old, false);
        Assembly secondMapping = CreateMappingAssembly("ContextSupplementSecondMapping", target, ["s"], old, false);
        var equal = new XamlSchemaContext([firstMapping, secondMapping]);
        Check("compat.across.assemblies.identical", equal.TryGetCompatibleXamlNamespace(old, out string mapped) && mapped == target);
        Check("compat.default.invalid.assembly.skipped", !context.TryGetCompatibleXamlNamespace("urn:context:supplement:absent", out _));
        Check("prefix.shortest.ordinal", scoped.GetPreferredPrefix(target) == "A");
        Check("prefix.cached", scoped.GetPreferredPrefix(target) == "A");

        foreach (bool badImage in new[] { false, true })
        {
            string missing = badImage ? "ContextSupplementBadImage" : "ContextSupplementFileLoad";
            Assembly Resolver(AssemblyLoadContext _, AssemblyName requested)
            {
                if (requested.Name != missing) return null;
                throw badImage ? new BadImageFormatException("Fixture image failure") : new FileLoadException("Fixture load failure");
            }

            AssemblyLoadContext.Default.Resolving += Resolver;
            try { Check("assembly.failure." + missing, context.Resolve(missing) is null); }
            finally { AssemblyLoadContext.Default.Resolving -= Resolver; }
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var weakContext = new XamlSchemaContext();
        _ = weakContext.GetAllXamlNamespaces();
        WeakReference first = DiscoverTransient(weakContext, "ContextSupplementCollectibleA");
        for (int i = 0; first.IsAlive && i < 20; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        Check("namespace.snapshot.collectible", !first.IsAlive);
        Assembly replacement = CreateMappingAssembly("ContextSupplementCollectibleB", "urn:context:supplement:collectible", ["c"], null);
        Check("namespace.snapshot.replacement", weakContext.GetAllXamlNamespaces().Contains("urn:context:supplement:collectible"));
        GC.KeepAlive(replacement);
        GC.KeepAlive(scoped);
        GC.KeepAlive(equal);
        GC.KeepAlive(context);

        WeakReference disposable = CreateFinalizableContext();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Check("context.finalizer.collectible", !disposable.IsAlive);
        foreach (var row in ContextArrayCases.Run()) rows.Add("array." + row.Key, row.Value);
        foreach (var row in LanguageLookupCases.Run()) rows.Add("language." + row.Key, row.Value);
        return rows;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference DiscoverTransient(XamlSchemaContext context, string name)
    {
        Assembly assembly = CreateMappingAssembly(name, "urn:context:supplement:collectible", ["c"], null);
        if (!context.GetAllXamlNamespaces().Contains("urn:context:supplement:collectible")) throw new InvalidOperationException("Missing transient namespace");
        Assembly loaded = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == name);
        return new WeakReference(loaded);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateFinalizableContext() => new(new XamlSchemaContext());

    private static Assembly CreateMappingAssembly(string name, string target, string[] prefixes, string old, bool duplicate = true)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.RunAndCollect);
        assembly.SetCustomAttribute(new CustomAttributeBuilder(typeof(XmlnsDefinitionAttribute).GetConstructor([typeof(string), typeof(string)]), [target, "ContextSupplementFixture"]));
        foreach (string prefix in prefixes)
            assembly.SetCustomAttribute(new CustomAttributeBuilder(typeof(XmlnsPrefixAttribute).GetConstructor([typeof(string), typeof(string)]), [target, prefix]));
        if (old is not null)
        {
            var compatible = new CustomAttributeBuilder(typeof(XmlnsCompatibleWithAttribute).GetConstructor([typeof(string), typeof(string)]), [old, target]);
            if (duplicate) assembly.SetCustomAttribute(compatible);
            assembly.SetCustomAttribute(compatible);
        }

        assembly.DefineDynamicModule("Main");
        return assembly;
    }

    private sealed class ContextAccess : XamlSchemaContext
    {
        public bool FailResolve;
        public XamlValueConverter<TypeConverter> Converter(Type implementation, XamlType target) => GetValueConverter<TypeConverter>(implementation, target);
        public Assembly Resolve(string name) => OnAssemblyResolve(name);
        protected override Assembly OnAssemblyResolve(string name)
        {
            if (FailResolve) { FailResolve = false; throw new InvalidOperationException("Fixture resolution failure"); }
            return base.OnAssemblyResolve(name);
        }
    }
}

namespace ContextSupplementFixture
{
    public sealed class Widget { }
}
