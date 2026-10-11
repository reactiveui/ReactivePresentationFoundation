// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using XamlParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Presentation.Tests;

/// <summary>Verifies visibility rules for ordinary readers and mapper-owned XAML types.</summary>
public sealed class XamlTypeVisibilityTests
{
    /// <summary>The explicit test namespace used for mapper type resolution.</summary>
    private const string FixtureNamespace = "urn:rpf:visibility";

    /// <summary>The XML namespace used for ordinary CLR namespace reflection.</summary>
    private const string OrdinaryNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The reflection name for the mapper's schema context property.</summary>
    private const string SchemaContextPropertyName = "SchemaContext";

    /// <summary>The reflection name for the type visibility method.</summary>
    private const string IsVisibleToMethodName = nameof(IsVisibleTo);

    /// <summary>The reflection flags for internal instance members.</summary>
    private const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>The denied mapper policy should be consulted once for a cached internal root.</summary>
    private const int ExpectedDeniedPolicyCalls = 1;

    /// <summary>The hook count for one schema admission and one legacy lookup.</summary>
    private const int ExpectedAllowedPolicyCalls = 2;

    /// <summary>The string value assigned to the internal object by XAML.</summary>
    private const string ExpectedAssignedValue = "mapped";

    /// <summary>Verifies local assembly visibility and public type resolution in a standard reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandardReaderUsesLocalAssemblyForInternalRoots()
    {
        XamlType internalWithoutLocalAssembly = ReadRootType(
            CreateMarkup(OrdinaryNamespace, nameof(VisibilityInternalRoot)),
            new(),
            new());
        XamlType internalWithLocalAssembly = ReadRootType(
            CreateMarkup(OrdinaryNamespace, nameof(VisibilityInternalRoot)),
            new(),
            new() { LocalAssembly = typeof(VisibilityInternalRoot).Assembly });
        XamlType publicType = ReadRootType(
            CreateMarkup(OrdinaryNamespace, nameof(VisibilityPublicFixture)),
            new(),
            new());

        await Assert.That(internalWithoutLocalAssembly.IsUnknown).IsTrue();
        await Assert.That(internalWithLocalAssembly.IsUnknown).IsFalse();
        await Assert.That(publicType.IsUnknown).IsFalse();
    }

    /// <summary>Verifies an allowed internal type keeps its identity through mapper lookup and object writing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MapperCanExposeAnInternalTypeToTheXamlPipeline()
    {
        VisibilityTypeMapper mapper = new(static type => type == typeof(VisibilityInternalRoot));
        VisibilityInternalRoot expected = new() { Value = ExpectedAssignedValue };
        XamlSchemaContext context = GetSchemaContext(mapper);
        XamlType directType = context.GetXamlType(typeof(VisibilityInternalRoot));
        XamlType namedType = context.GetXamlType(new XamlTypeName(FixtureNamespace, nameof(VisibilityInternalRoot)));
        string markup = CreateMarkup(FixtureNamespace, nameof(VisibilityInternalRoot), $"Value=\"{ExpectedAssignedValue}\"");
        Type legacyType = mapper.GetType(FixtureNamespace, nameof(VisibilityInternalRoot));

        using var reader = new XamlXmlReader(new StringReader(markup), context, new XamlXmlReaderSettings());
        using var writer = new XamlObjectWriter(context);
        XamlServices.Transform(reader, writer);

        VisibilityInternalRoot result = writer.Result as VisibilityInternalRoot
            ?? throw new InvalidOperationException("The mapper did not create the internal XAML root.");
        await Assert.That(directType.IsPublic).IsTrue();
        await Assert.That(namedType).IsSameReferenceAs(directType);
        await Assert.That(legacyType).IsEqualTo(typeof(VisibilityInternalRoot));
        await Assert.That(result.Value).IsEqualTo(expected.Value);
        await Assert.That(mapper.PolicyCallCount).IsEqualTo(ExpectedAllowedPolicyCalls);
    }

    /// <summary>Verifies denied internal types are cached as non-public descriptors and read as unknown nodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MapperCachesDeniedTypesAndReaderKeepsThemUnknown()
    {
        VisibilityTypeMapper mapper = new(static _ => false);
        XamlSchemaContext context = GetSchemaContext(mapper);
        XamlType firstLookup = context.GetXamlType(typeof(VisibilityInternalRoot));
        XamlType secondLookup = context.GetXamlType(new XamlTypeName(FixtureNamespace, nameof(VisibilityInternalRoot)));
        XamlType xmlType = ReadRootType(
            CreateMarkup(FixtureNamespace, nameof(VisibilityInternalRoot)),
            context,
            new());

        await Assert.That(firstLookup.IsPublic).IsFalse();
        await Assert.That(secondLookup).IsSameReferenceAs(firstLookup);
        await Assert.That(xmlType.IsUnknown).IsTrue();
        await Assert.That(mapper.PolicyCallCount).IsEqualTo(ExpectedDeniedPolicyCalls);
        await Assert.That(() => mapper.GetType(FixtureNamespace, nameof(VisibilityInternalRoot))).Throws<XamlParseException>();
    }

    /// <summary>Verifies nested inaccessible and constructed types cannot be admitted through the mapper hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MapperHookDoesNotAdmitInaccessibleNestedOrConstructedTypes()
    {
        VisibilityTypeMapper mapper = new(static _ => true);
        XamlSchemaContext context = GetSchemaContext(mapper);
        XamlType privateNested = context.GetXamlType(VisibilityPublicFixture.PrivateNestedType);
        XamlType protectedNested = context.GetXamlType(VisibilityPublicFixture.ProtectedNestedType);
        XamlType genericInternal = context.GetXamlType(typeof(List<>).MakeGenericType(typeof(VisibilityInternalRoot)));
        XamlType arrayInternal = context.GetXamlType(typeof(VisibilityInternalRoot[]));
        Assembly localAssembly = typeof(VisibilityInternalRoot).Assembly;
        bool privateVisibleToLocal = IsVisibleTo(privateNested, localAssembly);
        bool protectedVisibleToLocal = IsVisibleTo(protectedNested, localAssembly);
        bool genericVisibleToFramework = IsVisibleTo(genericInternal, typeof(FrameworkElement).Assembly);
        bool arrayVisibleToFramework = IsVisibleTo(arrayInternal, typeof(FrameworkElement).Assembly);

        await Assert.That(privateNested.IsPublic).IsFalse();
        await Assert.That(protectedNested.IsPublic).IsFalse();
        await Assert.That(privateVisibleToLocal).IsFalse();
        await Assert.That(protectedVisibleToLocal).IsFalse();
        await Assert.That(mapper.PolicyCallCount).IsEqualTo(0);
        await Assert.That(genericVisibleToFramework).IsFalse();
        await Assert.That(arrayVisibleToFramework).IsFalse();
    }

    /// <summary>Verifies runtime type wrappers are rejected before the mapper policy can observe them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MapperRejectsTypeDelegatorsBeforeCallingPolicy()
    {
        VisibilityTypeMapper mapper = new(static _ => true);
        XamlSchemaContext context = GetSchemaContext(mapper);

        await Assert.That(() => context.GetXamlType(new TypeDelegator(typeof(VisibilityInternalRoot)))).Throws<ArgumentException>();
        await Assert.That(mapper.PolicyCallCount).IsEqualTo(0);
    }

    /// <summary>Creates the root markup used by reader and mapper tests.</summary>
    /// <param name="xmlNamespace">The declared XML namespace.</param>
    /// <param name="localName">The root type name.</param>
    /// <param name="attributes">Optional root attributes.</param>
    /// <returns>The one-element XAML document.</returns>
    private static string CreateMarkup(string xmlNamespace, string localName, string attributes = "") =>
        $"<local:{localName} xmlns:local=\"{xmlNamespace}\" {attributes} />";

    /// <summary>Reads the first object type from an XML reader.</summary>
    /// <param name="markup">The XAML source.</param>
    /// <param name="context">The schema context to use.</param>
    /// <param name="settings">The reader settings.</param>
    /// <returns>The root node's XAML type.</returns>
    private static XamlType ReadRootType(string markup, XamlSchemaContext context, XamlXmlReaderSettings settings)
    {
        using var reader = new XamlXmlReader(new StringReader(markup), context, settings);
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                return reader.Type;
            }
        }

        throw new InvalidOperationException("The XAML reader did not produce a root object node.");
    }

    /// <summary>Gets the schema context created and cached by a mapper.</summary>
    /// <param name="mapper">The mapper whose context is requested.</param>
    /// <returns>The mapper's schema context.</returns>
    private static XamlSchemaContext GetSchemaContext(XamlTypeMapper mapper)
    {
        PropertyInfo property = typeof(XamlTypeMapper).GetProperty(SchemaContextPropertyName, NonPublicInstance)
            ?? throw new InvalidOperationException("The mapper schema context property was not found.");
        return (XamlSchemaContext)(property.GetValue(mapper)
            ?? throw new InvalidOperationException("The mapper schema context was null."));
    }

    /// <summary>Checks a descriptor's assembly-aware visibility rule.</summary>
    /// <param name="type">The descriptor being checked.</param>
    /// <param name="assembly">The assembly attempting to read the type.</param>
    /// <returns>Whether the type is visible to the supplied assembly.</returns>
    private static bool IsVisibleTo(XamlType type, Assembly assembly)
    {
        MethodInfo method = typeof(XamlType).GetMethod(IsVisibleToMethodName, NonPublicInstance)
            ?? throw new InvalidOperationException("The XAML type visibility check was not found.");
        return (bool)(method.Invoke(type, [assembly])
            ?? throw new InvalidOperationException("The XAML type visibility check returned no result."));
    }

    /// <summary>A mapper test double that records calls to the protected type admission hook.</summary>
    private sealed class VisibilityTypeMapper : XamlTypeMapper
    {
        /// <summary>The CLR namespace used by the visibility fixtures.</summary>
        private const string FixtureClrNamespace = "RPF.Presentation.Tests";

        /// <summary>The selected policy for each internal type.</summary>
        private readonly Func<Type, bool> _policy;

        /// <summary>Initializes a new instance of the <see cref="VisibilityTypeMapper"/> class.</summary>
        /// <param name="policy">The policy applied to internal types.</param>
        internal VisibilityTypeMapper(Func<Type, bool> policy)
            : base([], [new NamespaceMapEntry(FixtureNamespace, typeof(VisibilityInternalRoot).Assembly.GetName().Name!, FixtureClrNamespace)])
        {
            _policy = policy;
        }

        /// <summary>Gets the total policy callback count.</summary>
        internal int PolicyCallCount { get; private set; }

        /// <summary>Applies the selected policy and records that the mapper hook was reached.</summary>
        /// <param name="type">The internal candidate type.</param>
        /// <returns>The configured admission result.</returns>
        protected override bool AllowInternalType(Type type)
        {
            PolicyCallCount++;
            return _policy(type);
        }
    }
}
