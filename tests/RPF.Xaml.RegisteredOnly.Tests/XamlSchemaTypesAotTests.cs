// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Runtime.CompilerServices;
using System.Xaml;
using System.Xaml.Schema;
using RPF;
using ReflectionAssembly = System.Reflection.Assembly;

namespace RPF.XamlSchemaTypesAot.Tests;

/// <summary>Checks registered schema type identities in a source-project consumer.</summary>
[NotInParallel]
public sealed class XamlSchemaTypesAotTests
{
    /// <summary>The generic fixture name.</summary>
    private const string SampleName = "Sample";

    /// <summary>The vector fixture name.</summary>
    private const string SampleVectorName = "Sample[]";

    /// <summary>A namespace whose manifest is registered during a test.</summary>
    private const string EmptyNamespace = "RPF.XamlSchemaTypesAot.Empty";

    /// <summary>An XML namespace that only generated registration maps.</summary>
    private const string GeneratedXmlNamespace = "urn:rpf:schema-aot-mapped";

    /// <summary>The schema dynamic-construction fallback switch.</summary>
    private const string DynamicFallbackSwitch = "RPF.XamlSchemaDynamicCodeFallbackEnabled";

    /// <summary>The schema CLR-name reflection fallback switch.</summary>
    private const string ReflectionFallbackSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>Resolves exact registered generic and array identities through the protected schema lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredGenericAndArrayTypesResolve()
    {
        await Assert.That(AppContext.TryGetSwitch(DynamicFallbackSwitch, out var enabled) && !enabled).IsTrue();
        RegisterNamespaces();
        XamlSchemaTypeRegistration<Sample<int>>.Register();
        XamlSchemaTypeRegistration<Sample<int>[]>.Register();
        XamlSchemaTypeRegistration<Sample<int>[][]>.Register();
        XamlSchemaTypeRegistration<Sample<int>[, ]>.Register();
        var context = new ExposedSchemaContext();
        var argument = context.GetXamlType(typeof(int));

        await Assert.That(context.Resolve(SampleName, argument)?.UnderlyingType).IsEqualTo(typeof(Sample<int>));
        await Assert.That(context.Resolve(SampleVectorName, argument)?.UnderlyingType).IsEqualTo(typeof(Sample<int>[]));
        await Assert.That(context.Resolve("Sample[][]", argument)?.UnderlyingType).IsEqualTo(typeof(Sample<int>[][]));
        await Assert.That(context.Resolve("Sample[,]", argument)?.UnderlyingType).IsEqualTo(typeof(Sample<int>[, ]));
        await Assert.That(() => context.Resolve("Sample[,,]", argument)).Throws<InvalidOperationException>();
    }

    /// <summary>Registers and resolves nongeneric vectors, jagged arrays, and rectangular arrays.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredNongenericArraysResolve()
    {
        RegisterNamespaces();
        XamlSchemaTypeRegistration<Plain[][]>.Register();
        XamlSchemaTypeRegistration<Plain[, ]>.Register();
        var context = new ExposedSchemaContext();
        await Assert.That(context.ResolvePlain("Plain[]")?.UnderlyingType).IsEqualTo(typeof(Plain[]));
        await Assert.That(context.ResolvePlain("Plain[][]")?.UnderlyingType).IsEqualTo(typeof(Plain[][]));
        await Assert.That(context.ResolvePlain("Plain[, ]")?.UnderlyingType).IsEqualTo(typeof(Plain[, ]));
        await Assert.That(context.ResolvePlain("Plain[]x")).IsNull();
        await Assert.That(() => context.ResolvePlain("Plain[,,]")).Throws<InvalidOperationException>();
        await Assert.That(context.ResolveDirect("Marker[]")?.UnderlyingType).IsEqualTo(typeof(Direct.Marker[]));
    }

    /// <summary>Registers nested generic arguments and their array shapes with the outer type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedGenericArgumentsAreRegistered()
    {
        RegisterNamespaces();
        XamlSchemaTypeRegistration<Sample<Sample<short>[, ]>>.Register();
        var context = new ExposedSchemaContext();
        var argument = context.GetXamlType(typeof(short));
        var inner = context.Resolve("Sample[,]", argument);
        await Assert.That(inner?.UnderlyingType).IsEqualTo(typeof(Sample<short>[, ]));
        await Assert.That(context.Resolve(SampleName, inner)?.UnderlyingType).IsEqualTo(typeof(Sample<Sample<short>[, ]>));
    }

    /// <summary>Uses generated registration before the direct Type lookup has run.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectTypeLookupGeneratesNestedRegistrations()
    {
        RegisterNamespaces();
        var context = new ExposedSchemaContext();
        var argument = context.GetXamlType(typeof(byte));
        var nested = context.Resolve(SampleVectorName, argument);
        await Assert.That(nested?.UnderlyingType).IsEqualTo(typeof(Sample<byte>[]));
        await Assert.That(context.Resolve("Generated[,]", nested)?.UnderlyingType).IsEqualTo(typeof(Generated<Sample<byte>[]>[, ]));

        // The generator finds this direct call even though the earlier lookups execute first.
        _ = context.GetXamlType(typeof(Generated<Sample<byte>[]>[, ]));
    }

    /// <summary>Uses generated registration before a direct XamlType constructor executes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectXamlTypeConstructorGeneratesNestedRegistrations()
    {
        RegisterNamespaces();
        var context = new ExposedSchemaContext();
        var argument = context.GetXamlType(typeof(uint));
        var nested = context.Resolve(SampleVectorName, argument);
        await Assert.That(nested?.UnderlyingType).IsEqualTo(typeof(Sample<uint>[]));
        await Assert.That(context.Resolve("ConstructorGenerated[,]", nested)?.UnderlyingType).IsEqualTo(typeof(ConstructorGenerated<Sample<uint>[]>[, ]));

        // The generator discovers the constructor although the name lookups occur first.
        _ = new XamlType(typeof(ConstructorGenerated<Sample<uint>[]>[, ]), context);
    }

    /// <summary>Checks registered array shapes when CLR name reflection remains enabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NongenericArrayLookupSupportsMixedFallbacks()
    {
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            Skip.Test("This fixture changes a runtime feature switch only on managed runtimes.");
            return;
        }

        RegisterNamespaces();
        XamlSchemaTypeRegistration<Plain[]>.Register();
        XamlSchemaTypeRegistration<Plain[, , , ]>.Register();
        var nonVector = typeof(Plain).MakeArrayType(1);
        XamlSchemaTypeRegistry.Register(nonVector);
        AppContext.SetSwitch(ReflectionFallbackSwitch, true);
        try
        {
            var context = new ExposedSchemaContext();
            await Assert.That(context.ResolvePlain("Plain[]")?.UnderlyingType).IsEqualTo(typeof(Plain[]));
            await Assert.That(context.ResolvePlain("Plain[,,,]")?.UnderlyingType).IsEqualTo(typeof(Plain[, , , ]));
            await Assert.That(context.ResolvePlain("Plain[ * ]")?.UnderlyingType).IsEqualTo(nonVector);
            await Assert.That(context.ResolvePlain("Plain[*,]")).IsNull();
            await Assert.That(() => context.ResolvePlain("Plain[,,,,]")).Throws<InvalidOperationException>();
            AppContext.SetSwitch(ReflectionFallbackSwitch, false);
            await Assert.That(context.ResolvePlain("Plain[*]")?.UnderlyingType).IsEqualTo(nonVector);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionFallbackSwitch, false);
        }
    }

    /// <summary>Checks runtime array construction when CLR names use a registered manifest.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NongenericArrayLookupSupportsRegisteredNamesWithDynamicConstruction()
    {
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            Skip.Test("This fixture changes a runtime feature switch only on managed runtimes.");
            return;
        }

        RegisterNamespaces();
        var nonVector = typeof(Plain).MakeArrayType(1);
        AppContext.SetSwitch(DynamicFallbackSwitch, true);
        try
        {
            var context = new ExposedSchemaContext();
            await Assert.That(context.ResolvePlain("Plain[,,]")?.UnderlyingType).IsEqualTo(typeof(Plain[, , ]));
            await Assert.That(context.ResolvePlain("Plain[*]")?.UnderlyingType).IsEqualTo(nonVector);
        }
        finally
        {
            AppContext.SetSwitch(DynamicFallbackSwitch, false);
        }
    }

    /// <summary>Unregistered constructed identities fail explicitly when dynamic construction is disabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredConstructedTypesThrow()
    {
        RegisterNamespaces();
        XamlSchemaTypeRegistration<Sample<long>>.Register();
        var context = new ExposedSchemaContext();
        var registeredArgument = context.GetXamlType(typeof(long));
        var missingArgument = context.GetXamlType(typeof(Guid));
        await Assert.That(() => context.Resolve(SampleName, missingArgument)).Throws<InvalidOperationException>();
        await Assert.That(() => context.Resolve(SampleVectorName, registeredArgument)).Throws<InvalidOperationException>();

        XamlSchemaTypeRegistration<Sample<Guid>>.Register();
        XamlSchemaTypeRegistration<Sample<long>[]>.Register();
        var resolved = context.Resolve(SampleName, missingArgument);
        await Assert.That(resolved?.UnderlyingType).IsEqualTo(typeof(Sample<Guid>));
        await Assert.That(context.Resolve(SampleName, missingArgument)).IsSameReferenceAs(resolved);
        await Assert.That(context.Resolve(SampleVectorName, registeredArgument)?.UnderlyingType).IsEqualTo(typeof(Sample<long>[]));
    }

    /// <summary>An unregistered first definition must not fall through to a later registered definition.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredFirstDefinitionDoesNotSelectLaterMapping()
    {
        RegisterNamespaces();
        XamlSchemaTypeRegistration<Second.Priority<int>>.Register();
        var context = new ExposedSchemaContext();
        var argument = context.GetXamlType(typeof(int));
        await Assert.That(() => context.ResolveMapped("Priority", argument)).Throws<InvalidOperationException>();

        XamlSchemaTypeRegistration<First.Priority<int>>.Register();
        await Assert.That(context.ResolveMapped("Priority", argument)?.UnderlyingType).IsEqualTo(typeof(First.Priority<int>));
    }

    /// <summary>Missing manifests fail explicitly and published manifests cannot be replaced.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamespaceManifestsAreRequiredAndImmutable()
    {
        RegisterNamespaces();
        var context = new ExposedSchemaContext();
        var assembly = typeof(Sample<>).Assembly;
        await Assert.That(() => context.ResolveEmpty()).Throws<XamlSchemaException>().WithMessageContaining(EmptyNamespace);
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, EmptyNamespace);
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, EmptyNamespace);
        await Assert.That(context.ResolveEmpty()).IsNull();
        XamlSchemaTypeRegistry.RegisterNamespace(
            assembly,
            typeof(Sample<>).Namespace!,
            typeof(ExposedSchemaContext),
            typeof(Sample<>),
            typeof(Plain),
            typeof(Generated<>),
            typeof(ConstructorGenerated<>),
            typeof(XamlSchemaTypesAotTests));
        await Assert.That(() => XamlSchemaTypeRegistry.RegisterNamespace(assembly, typeof(Sample<>).Namespace!, typeof(Sample<>))).Throws<InvalidOperationException>();
        await Assert.That(() => XamlSchemaTypeRegistry.RegisterNamespace(
            assembly,
            typeof(Sample<>).Namespace!,
            typeof(Sample<>),
            typeof(Sample<int>),
            typeof(Plain),
            typeof(Generated<>),
            typeof(ConstructorGenerated<>),
            typeof(ExposedSchemaContext))).Throws<InvalidOperationException>();
        await Assert.That(() => XamlSchemaTypeRegistry.RegisterNamespace(assembly, EmptyNamespace, typeof(string))).Throws<ArgumentException>();
        await Assert.That(() => XamlSchemaTypeRegistry.RegisterNamespace(assembly, typeof(Sample<>).Namespace!, typeof(Sample<>), typeof(Sample<>))).Throws<ArgumentException>();
        await Assert.That(static () => XamlSchemaTypeRegistry.Register(typeof(Sample<>))).Throws<ArgumentException>();
    }

    /// <summary>The generated module initializer registers the declarations and manifest of a mapped namespace without manual registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedRegistrationMapsAnXmlNamespaceWithoutManualRegistration()
    {
        await Assert.That(AppContext.TryGetSwitch(ReflectionFallbackSwitch, out var enabled) && !enabled).IsTrue();
        var context = new ExposedSchemaContext();
        var type = context.ResolveGenerated();

        await Assert.That(type?.UnderlyingType).IsEqualTo(typeof(Mapped.MappedSample));
        await Assert.That(context.GetPreferredPrefix(GeneratedXmlNamespace)).IsEqualTo("mapped");
        await Assert.That(context.GetAllXamlTypes(GeneratedXmlNamespace).Count).IsEqualTo(1);
        await Assert.That(() => context.GetXamlType(new XamlTypeName("urn:rpf:schema-aot-unmapped", "MappedSample"))).Throws<XamlSchemaException>();
    }

    /// <summary>Assembly manifests can include types forwarded to another assembly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamespaceManifestCanResolveForwardedType()
    {
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            Skip.Test("This fixture checks a runtime-loaded forwarding assembly on managed runtimes.");
            return;
        }

        var facade = ReflectionAssembly.Load("System.Runtime");
        await Assert.That(facade).IsNotEqualTo(typeof(string).Assembly);
        XamlSchemaTypeRegistry.RegisterNamespace(facade, "System", typeof(string));
        var context = new ExposedSchemaContext(facade);
        await Assert.That(context.ResolveForwarded()?.UnderlyingType).IsEqualTo(typeof(string));
    }

    /// <summary>Registers the fixture's tested namespace definitions.</summary>
    private static void RegisterNamespaces()
    {
        var assembly = typeof(Sample<>).Assembly;
        XamlSchemaTypeRegistry.RegisterNamespace(
            assembly,
            typeof(Sample<>).Namespace!,
            typeof(Sample<>),
            typeof(Plain),
            typeof(Generated<>),
            typeof(ConstructorGenerated<>),
            typeof(XamlSchemaTypesAotTests),
            typeof(ExposedSchemaContext));
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, typeof(First.Priority<>).Namespace!, typeof(First.Priority<>));
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, typeof(Second.Priority<>).Namespace!, typeof(Second.Priority<>));
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, typeof(Direct.Marker).Namespace!, typeof(Direct.Marker), typeof(Direct.Marker[]));
    }

    /// <summary>Exposes the protected schema name lookup against this fixture's assembly.</summary>
    private sealed class ExposedSchemaContext : XamlSchemaContext
    {
        /// <summary>Initializes a new instance of the <see cref="ExposedSchemaContext"/> class.</summary>
        internal ExposedSchemaContext()
            : base([typeof(Sample<>).Assembly])
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ExposedSchemaContext"/> class for one assembly.</summary>
        /// <param name="assembly">The assembly to search.</param>
        internal ExposedSchemaContext(ReflectionAssembly assembly)
            : base([assembly])
        {
        }

        /// <summary>Resolves a type name with one supplied type argument.</summary>
        /// <param name="name">The XAML name.</param>
        /// <param name="argument">The generic argument.</param>
        /// <returns>The resolved descriptor, or null.</returns>
        internal XamlType Resolve(string name, XamlType argument) =>
            GetXamlType($"clr-namespace:{typeof(Sample<>).Namespace};assembly={typeof(Sample<>).Assembly.GetName().Name}", name, argument);

        /// <summary>Resolves a nongeneric name in the fixture's CLR namespace.</summary>
        /// <param name="name">The XAML name.</param>
        /// <returns>The resolved descriptor, or null.</returns>
        internal XamlType ResolvePlain(string name) =>
            GetXamlType($"clr-namespace:{typeof(Sample<>).Namespace};assembly={typeof(Sample<>).Assembly.GetName().Name}", name);

        /// <summary>Resolves a name from a namespace with a directly manifested array type.</summary>
        /// <param name="name">The XAML name.</param>
        /// <returns>The resolved descriptor, or null.</returns>
        internal XamlType ResolveDirect(string name) =>
            GetXamlType($"clr-namespace:{typeof(Direct.Marker).Namespace};assembly={typeof(Direct.Marker).Assembly.GetName().Name}", name);

        /// <summary>Resolves a name in two ordered XML namespace mappings.</summary>
        /// <param name="name">The XAML name.</param>
        /// <param name="argument">The generic argument.</param>
        /// <returns>The resolved descriptor, or null.</returns>
        internal XamlType ResolveMapped(string name, XamlType argument) => GetXamlType("urn:rpf:schema-aot-priority", name, argument);

        /// <summary>Resolves a type of the namespace that only generated registration maps.</summary>
        /// <returns>The resolved descriptor, or null.</returns>
        internal XamlType ResolveGenerated() => GetXamlType(GeneratedXmlNamespace, nameof(Mapped.MappedSample));

        /// <summary>Resolves a name in a separately registered empty namespace.</summary>
        /// <returns>The descriptor, or null.</returns>
        internal XamlType ResolveEmpty() => GetXamlType($"clr-namespace:{EmptyNamespace};assembly={typeof(Sample<>).Assembly.GetName().Name}", "Absent");

        /// <summary>Resolves a framework type through its forwarding assembly.</summary>
        /// <returns>The resolved descriptor, or null.</returns>
        internal XamlType ResolveForwarded() => GetXamlType("clr-namespace:System;assembly=System.Runtime", nameof(String));
    }
}
