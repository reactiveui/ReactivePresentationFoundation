// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using RPF.WindowsBase.Tests.XamlNsConflict;
using RPF.WindowsBase.Tests.XamlNsNested;
using RPF.WindowsBase.Tests.XamlNsRegistered;
using RPF.WindowsBase.Tests.XamlNsUnregistered;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that schema lookup reads registered namespace declarations and manifests while reflection discovery is off.</summary>
[NotInParallel]
public sealed class XamlSchemaRegisteredNamespaceTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The XML namespace the test registers.</summary>
    private const string RegisteredXmlNamespace = "urn:rpf:tests:xamlns1:registered";

    /// <summary>The XML namespace that nothing registers.</summary>
    private const string UnmappedXmlNamespace = "urn:rpf:tests:xamlns1:unmapped";

    /// <summary>The CLR namespace of the registered fixture types.</summary>
    private const string RegisteredClrNamespace = "RPF.WindowsBase.Tests.XamlNsRegistered";

    /// <summary>The CLR namespace of the fixture types that no manifest covers.</summary>
    private const string UnregisteredClrNamespace = "RPF.WindowsBase.Tests.XamlNsUnregistered";

    /// <summary>The CLR namespace of the fixture types whose manifest is registered with different contents.</summary>
    private const string ConflictClrNamespace = "RPF.WindowsBase.Tests.XamlNsConflict";

    /// <summary>The presentation XML namespace the framework assemblies map.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The preferred prefix the test registers.</summary>
    private const string RegisteredPrefix = "xr";

    /// <summary>The number of types in the registered fixture namespace.</summary>
    private const int RegisteredTypeCount = 2;

    /// <summary>The type name of the fixture that the manifest lists.</summary>
    private const string AlphaName = nameof(RegisteredAlpha);

    /// <summary>The definition and prefix attributes of the fixture namespace.</summary>
    private static readonly Attribute[] FixtureAttributes =
    [
        new XmlnsDefinitionAttribute(RegisteredXmlNamespace, RegisteredClrNamespace),
        new XmlnsPrefixAttribute(RegisteredXmlNamespace, RegisteredPrefix),
    ];

    /// <summary>With reflection off, a type is found through the registered definition and manifest.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredDefinitionAndManifestResolveATypeWithoutReflection()
    {
        RegisterFixture();
        await WithReflection(false, static async () =>
        {
            var type = Lookup(new(), RegisteredXmlNamespace, AlphaName);

            await Assert.That(type).IsNotNull();
            await Assert.That(type!.UnderlyingType).IsEqualTo(typeof(RegisteredAlpha));
        });
    }

    /// <summary>With reflection off, the types of a XAML namespace come from the manifests of its mappings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllTypesOfARegisteredNamespaceComeFromTheManifest()
    {
        RegisterFixture();
        await WithReflection(false, static async () =>
        {
            var types = new XamlSchemaContext().GetAllXamlTypes(RegisteredXmlNamespace);

            await Assert.That(types.Count).IsEqualTo(RegisteredTypeCount);
            await Assert.That(HasType(types, typeof(RegisteredAlpha))).IsTrue();
            await Assert.That(HasType(types, typeof(RegisteredBeta<>))).IsTrue();
        });
    }

    /// <summary>With reflection off, the namespace list and the preferred prefix come from the registered declarations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamespaceListAndPrefixComeFromTheRegisteredDeclarations()
    {
        RegisterFixture();
        await WithReflection(false, static async () =>
        {
            var context = new XamlSchemaContext();

            await Assert.That(Contains(context.GetAllXamlNamespaces(), RegisteredXmlNamespace)).IsTrue();
            await Assert.That(context.GetPreferredPrefix(RegisteredXmlNamespace)).IsEqualTo(RegisteredPrefix);
            await Assert.That(context.TryGetCompatibleXamlNamespace(RegisteredXmlNamespace, out var compatible)).IsTrue();
            await Assert.That(compatible).IsEqualTo(RegisteredXmlNamespace);
        });
    }

    /// <summary>With reflection off, a generic type closes over a registered identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericTypeResolvesThroughTheRegisteredClosedIdentity()
    {
        RegisterFixture();
        XamlSchemaTypeRegistration<RegisteredBeta<int>>.Register();
        await WithReflection(false, static async () =>
        {
            var context = new XamlSchemaContext();
            var argument = new XamlTypeName(context.GetXamlType(typeof(int)));
            var type = context.GetXamlType(new XamlTypeName(RegisteredXmlNamespace, "RegisteredBeta", [argument]));

            await Assert.That(type).IsNotNull();
            await Assert.That(type!.UnderlyingType).IsEqualTo(typeof(RegisteredBeta<int>));
        });
    }

    /// <summary>With reflection off, the framework namespaces resolve through the manifests that the registration generator emitted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task FrameworkTypesResolveThroughGeneratedRegistrations() =>
        WithReflection(false, static async () =>
        {
            var context = new XamlSchemaContext();
            var type = Lookup(context, PresentationNamespace, nameof(DependencyObject));
            var all = context.GetAllXamlTypes(PresentationNamespace);

            await Assert.That(type).IsNotNull();
            await Assert.That(type!.UnderlyingType).IsEqualTo(typeof(DependencyObject));
            await Assert.That(HasType(all, typeof(DependencyObject))).IsTrue();
            await Assert.That(Contains(context.GetAllXamlNamespaces(), PresentationNamespace)).IsTrue();
        });

    /// <summary>With reflection off, an XML namespace that nothing registered is reported by name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task UnmappedXmlNamespaceIsReportedByName() =>
        WithReflection(false, static async () =>
        {
            var context = new XamlSchemaContext();
            await Assert.That(() => Lookup(context, UnmappedXmlNamespace, AlphaName)).Throws<XamlSchemaException>().WithMessageContaining(UnmappedXmlNamespace);
            await Assert.That(() => context.GetAllXamlTypes(UnmappedXmlNamespace)).Throws<XamlSchemaException>().WithMessageContaining(UnmappedXmlNamespace);
            await Assert.That(context.TryGetCompatibleXamlNamespace(UnmappedXmlNamespace, out _)).IsFalse();
        });

    /// <summary>With reflection off, a CLR namespace without a registered manifest is reported by name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClrNamespaceWithoutManifestIsReportedByName()
    {
        RegisterFixture();
        await WithReflection(false, static async () =>
        {
            var uri = $"clr-namespace:{UnregisteredClrNamespace};assembly={typeof(XamlSchemaRegisteredNamespaceTests).Assembly.GetName().Name}";
            await Assert.That(() => Lookup(new(), uri, nameof(UnregisteredGamma))).Throws<XamlSchemaException>().WithMessageContaining(UnregisteredClrNamespace);
        });
    }

    /// <summary>With reflection on, the same lookups scan the loaded assemblies and ignore what is registered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionModeScansAssembliesAndFindsUnregisteredNamespaces()
    {
        RegisterFixture();
        await WithReflection(true, static async () =>
        {
            var context = new XamlSchemaContext();
            var uri = $"clr-namespace:{UnregisteredClrNamespace};assembly={typeof(XamlSchemaRegisteredNamespaceTests).Assembly.GetName().Name}";
            var scanned = Lookup(context, uri, nameof(UnregisteredGamma));
            var unmapped = Lookup(context, UnmappedXmlNamespace, AlphaName);

            await Assert.That(scanned!.UnderlyingType).IsEqualTo(typeof(UnregisteredGamma));
            await Assert.That(unmapped).IsNull();
            await Assert.That(Lookup(context, PresentationNamespace, nameof(DependencyObject))!.UnderlyingType).IsEqualTo(typeof(DependencyObject));
        });
    }

    /// <summary>A repeated registration of the same declarations is accepted and a manifest with other contents is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedRegistrationIsIdempotentAndConflictsAreRefused()
    {
        RegisterFixture();
        RegisterFixture();
        Assembly assembly = typeof(ConflictFirst).Assembly;
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, ConflictClrNamespace, typeof(ConflictFirst));
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, ConflictClrNamespace, typeof(ConflictFirst));

        await Assert.That(static () => XamlSchemaTypeRegistry.RegisterNamespace(typeof(ConflictFirst).Assembly, ConflictClrNamespace, typeof(ConflictFirst), typeof(ConflictSecond)))
            .Throws<InvalidOperationException>();
        await Assert.That(static () => XamlSchemaTypeRegistry.RegisterXmlnsAttributes(typeof(RegisteredAlpha).Assembly, new ObsoleteAttribute()))
            .Throws<ArgumentException>();
    }

    /// <summary>A manifest lists types nested in nested types, and the schema finds them by their nested names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManifestListsTypesNestedInNestedTypes()
    {
        var assembly = typeof(NestedManifestOuter).Assembly;
        var clrNamespace = typeof(NestedManifestOuter).Namespace!;
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, clrNamespace, typeof(NestedManifestOuter), typeof(NestedManifestOuter.Middle), typeof(NestedManifestOuter.Middle.Inner));
        await WithReflection(false, static async () =>
        {
            var uri = $"clr-namespace:{typeof(NestedManifestOuter).Namespace};assembly={typeof(NestedManifestOuter).Assembly.GetName().Name}";
            var inner = Lookup(new(), uri, "NestedManifestOuter+Middle+Inner");

            await Assert.That(inner).IsNotNull();
            await Assert.That(inner!.UnderlyingType).IsEqualTo(typeof(NestedManifestOuter.Middle.Inner));
        });
    }

    /// <summary>Looks up a type by its XAML namespace and name.</summary>
    /// <param name="context">The schema context.</param>
    /// <param name="xamlNamespace">The XAML namespace.</param>
    /// <param name="name">The type name.</param>
    /// <returns>The type, or null.</returns>
    private static XamlType Lookup(XamlSchemaContext context, string xamlNamespace, string name) => context.GetXamlType(new XamlTypeName(xamlNamespace, name));

    /// <summary>Checks whether a collection of XAML types holds the CLR type.</summary>
    /// <param name="types">The XAML types.</param>
    /// <param name="type">The CLR type.</param>
    /// <returns>Whether a XAML type wraps the CLR type.</returns>
    private static bool HasType(IEnumerable<XamlType> types, Type type)
    {
        foreach (var item in types)
        {
            if (item.UnderlyingType == type)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a sequence of strings holds the value.</summary>
    /// <param name="values">The strings.</param>
    /// <param name="value">The string to find.</param>
    /// <returns>Whether the value is present.</returns>
    private static bool Contains(IEnumerable<string> values, string value)
    {
        foreach (var item in values)
        {
            if (item == value)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Registers the declarations and the manifest of the fixture namespace.</summary>
    private static void RegisterFixture()
    {
        Assembly assembly = typeof(RegisteredAlpha).Assembly;
        XamlSchemaTypeRegistry.RegisterXmlnsAttributes(assembly, FixtureAttributes);
        XamlSchemaTypeRegistry.RegisterNamespace(assembly, RegisteredClrNamespace, static () => [typeof(RegisteredAlpha), typeof(RegisteredBeta<>)]);
    }

    /// <summary>Runs the body with the reflection switch set and restores it afterwards.</summary>
    /// <param name="enabled">The value of the switch.</param>
    /// <param name="body">The assertions to run.</param>
    /// <returns>The asynchronous run.</returns>
    private static async Task WithReflection(bool enabled, Func<Task> body)
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, enabled);
        try
        {
            await body();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }
}
