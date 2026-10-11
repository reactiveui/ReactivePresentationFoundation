// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using NodeReader = System.Xaml.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks the internal restrictive node filter independently of production loading.</summary>
public sealed class RestrictiveXamlNodeReaderTests
{
    /// <summary>Counts nested objects, members and get-object scopes while skipping a forbidden object.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForbiddenObjectSkipsNestedScopesAndPreservesFollowingSibling()
    {
        XamlSchemaContext schema = new();
        XamlNodeList nodes = new(schema);
        XamlWriter writer = nodes.Writer;
        writer.WriteStartObject(schema.GetXamlType(typeof(string)));
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteStartObject(schema.GetXamlType(typeof(int)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteStartObject(schema.GetXamlType(typeof(int)));
        writer.WriteEndObject();
        writer.Close();
        using NodeReader reader = Create(nodes.GetReader());

        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.NodeType).IsEqualTo(XamlNodeType.StartObject);
        await Assert.That(reader.Type.UnderlyingType).IsEqualTo(typeof(int));
        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.NodeType).IsEqualTo(XamlNodeType.EndObject);
        await Assert.That(reader.Read()).IsFalse();
    }

    /// <summary>Removes forbidden directive values while retaining the following permitted directive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForbiddenDirectiveSkipsValueAndPreservesAllowedDirective()
    {
        XamlNodeList nodes = new(new());
        nodes.Writer.WriteStartMember(XamlLanguage.FactoryMethod);
        nodes.Writer.WriteValue("MustNotEscape");
        nodes.Writer.WriteEndMember();
        nodes.Writer.WriteStartMember(XamlLanguage.Key);
        nodes.Writer.WriteValue("Retained");
        nodes.Writer.WriteEndMember();
        nodes.Writer.Close();
        using NodeReader reader = Create(nodes.GetReader());

        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.Member).IsEqualTo(XamlLanguage.Key);
        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.Value).IsEqualTo("Retained");
        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.Read()).IsFalse();
    }

    /// <summary>Exercises the exact explicit and implicit WPF type allow lists.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypePolicyPreservesWpfAllowedTypesAndRejectsOrdinaryClrTypes()
    {
        Type[] types = [typeof(string), typeof(decimal), typeof(DependencyObject), typeof(int), typeof(Grid), typeof(ResourceDictionary), typeof(System.Windows.Documents.LinkTarget)];
        XamlSchemaContext schema = new();
        XamlNodeList nodes = new(schema);
        foreach (Type type in types)
        {
            nodes.Writer.WriteStartObject(schema.GetXamlType(type));
            nodes.Writer.WriteEndObject();
        }

        nodes.Writer.Close();
        using NodeReader reader = Create(nodes.GetReader());
        List<Type> actual = [];
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                actual.Add(reader.Type.UnderlyingType);
            }
        }

        await Assert.That(actual.ToArray()).IsEquivalentTo(new[] { typeof(int), typeof(Grid), typeof(ResourceDictionary), typeof(System.Windows.Documents.LinkTarget) });
    }

    /// <summary>Checks non-XAML directive passthrough and overlap rejection for mixed namespace sets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnyXamlNamespaceOverlapTriggersDirectiveFiltering()
    {
        XamlDirective foreign = new("urn:foreign", "FactoryMethod");
        XamlDirective overlapping = new(["urn:foreign", XamlLanguage.Xaml2006Namespace], "FactoryMethod", XamlLanguage.String, null!, System.Xaml.Schema.AllowedMemberLocations.Any);
        XamlNodeList nodes = new(new());
        foreach (XamlDirective directive in new[] { overlapping, foreign, XamlLanguage.Items, XamlLanguage.Name, XamlLanguage.PositionalParameters })
        {
            nodes.Writer.WriteStartMember(directive);
            nodes.Writer.WriteEndMember();
        }

        nodes.Writer.Close();
        using NodeReader reader = Create(nodes.GetReader());
        List<XamlMember> actual = [];
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember)
            {
                actual.Add(reader.Member);
            }
        }

        await Assert.That(actual.ToArray()).IsEquivalentTo(new XamlMember[] { foreign, XamlLanguage.Items, XamlLanguage.Name, XamlLanguage.PositionalParameters });
    }

    /// <summary>Checks that trusted configuration is snapshotted rather than shared with the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TrustedConfigurationIsCopiedAtConstruction()
    {
        XamlNodeList nodes = new(new());
        nodes.Writer.WriteStartObject(XamlLanguage.String);
        nodes.Writer.WriteEndObject();
        nodes.Writer.Close();
        List<string> names = [];
        using NodeReader reader = Create(nodes.GetReader(), names);
        names.Add("*");

        await Assert.That(reader.Read()).IsFalse();
    }

    /// <summary>Checks trusted additional types are copied and accepted by the filter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TrustedAdditionalTypesAreCopiedAtConstruction()
    {
        XamlNodeList nodes = new(new());
        nodes.Writer.WriteStartObject(XamlLanguage.String);
        nodes.Writer.WriteEndObject();
        nodes.Writer.Close();
        List<Type> allowed = [typeof(string)];
        using NodeReader reader = Create(nodes.GetReader(), safeTypes: allowed);
        allowed.Clear();

        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.Read()).IsFalse();
    }

    /// <summary>Checks configured full type names and the trusted global opt-out.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TrustedConfigurationAllowsNamedTypesAndWildcardAllowsDirectives()
    {
        XamlNodeList nodes = new(new());
        nodes.Writer.WriteStartObject(XamlLanguage.String);
        nodes.Writer.WriteStartMember(XamlLanguage.FactoryMethod);
        nodes.Writer.WriteValue("Configured");
        nodes.Writer.WriteEndMember();
        nodes.Writer.WriteEndObject();
        nodes.Writer.Close();
        using NodeReader named = Create(nodes.GetReader(), [typeof(string).FullName!]);
        using NodeReader wildcard = Create(nodes.GetReader(), ["*"]);

        await Assert.That(named.Read()).IsTrue();
        await Assert.That(named.NodeType).IsEqualTo(XamlNodeType.StartObject);
        await Assert.That(named.Read()).IsTrue();
        await Assert.That(named.NodeType).IsEqualTo(XamlNodeType.EndObject);
        await Assert.That(named.Read()).IsFalse();
        await Assert.That(wildcard.Read()).IsTrue();
        await Assert.That(wildcard.Read()).IsTrue();
        await Assert.That(wildcard.Member).IsEqualTo(XamlLanguage.FactoryMethod);
    }

    /// <summary>Preserves schema, namespace, source coordinates and EOF while filtering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForwardingPreservesSourceIdentityAndCoordinates()
    {
        const int lineNumber = 17;
        const int linePosition = 9;
        XamlSchemaContext schema = new();
        XamlNodeList nodes = new(schema);
        ((IXamlLineInfoConsumer)nodes.Writer).SetLineInfo(lineNumber, linePosition);
        NamespaceDeclaration declaration = new("urn:retained", "p");
        nodes.Writer.WriteNamespace(declaration);
        nodes.Writer.Close();
        using NodeReader reader = Create(nodes.GetReader());
        IXamlLineInfo lineInfo = (IXamlLineInfo)reader;

        await Assert.That(reader.SchemaContext).IsSameReferenceAs(schema);
        await Assert.That(reader.IsEof).IsFalse();
        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.NodeType).IsEqualTo(XamlNodeType.NamespaceDeclaration);
        await Assert.That(reader.Namespace).IsSameReferenceAs(declaration);
        await Assert.That(lineInfo.HasLineInfo).IsTrue();
        await Assert.That(lineInfo.LineNumber).IsEqualTo(lineNumber);
        await Assert.That(lineInfo.LinePosition).IsEqualTo(linePosition);
        await Assert.That(reader.Read()).IsFalse();
        await Assert.That(reader.IsEof).IsTrue();
    }

    /// <summary>Supplies default coordinates without line information and closes the composed input.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingLineInformationDefaultsAndDisposalClosesInput()
    {
        using EmptyReader input = new();
        NodeReader reader = Create(input);
        IXamlLineInfo lineInfo = (IXamlLineInfo)reader;
        await Assert.That(lineInfo.HasLineInfo).IsFalse();
        await Assert.That(lineInfo.LineNumber).IsEqualTo(0);
        await Assert.That(lineInfo.LinePosition).IsEqualTo(0);
        await Assert.That(input.Closed).IsFalse();
        reader.Close();
        await Assert.That(input.Closed).IsTrue();
    }

    /// <summary>Rejects a missing composed input through the internal factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryRejectsNullInput()
    {
        TargetInvocationException? failure = null;
        try
        {
            using NodeReader reader = Create(null!);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.InnerException).IsTypeOf<ArgumentNullException>();
        await Assert.That((failure?.InnerException as ArgumentNullException)?.ParamName).IsEqualTo("reader");
    }

    /// <summary>Creates the internal reader through its factory around a test node stream.</summary>
    /// <param name="input">The node stream to filter.</param>
    /// <param name="names">The configured allowed type names.</param>
    /// <param name="safeTypes">Additional trusted types.</param>
    /// <returns>The filtering reader.</returns>
    private static NodeReader Create(NodeReader input, IEnumerable<string>? names = null, IEnumerable<Type>? safeTypes = null)
    {
        Type type = typeof(System.Windows.Markup.XamlReader).Assembly.GetType("System.Windows.Markup.RestrictiveXamlNodeReader", true)!;
        MethodInfo factory = type.GetMethod(nameof(Create), BindingFlags.Static | BindingFlags.NonPublic)!;
        return (NodeReader)factory.Invoke(null, [input, safeTypes, names])!;
    }

    /// <summary>Represents an input with no source-coordinate interface and observable disposal.</summary>
    private sealed class EmptyReader : NodeReader
    {
        /// <summary>Gets a value indicating whether this input was closed.</summary>
        public bool Closed { get; private set; }

        /// <inheritdoc/>
        public override XamlNodeType NodeType => XamlNodeType.None;

        /// <inheritdoc/>
        public override bool IsEof => true;

        /// <inheritdoc/>
        public override NamespaceDeclaration Namespace => null!;

        /// <inheritdoc/>
        public override XamlType Type => null!;

        /// <inheritdoc/>
        public override object Value => null!;

        /// <inheritdoc/>
        public override XamlMember Member => null!;

        /// <inheritdoc/>
        public override XamlSchemaContext SchemaContext { get; } = new();

        /// <inheritdoc/>
        public override bool Read() => false;

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            Closed = disposing;
            base.Dispose(disposing);
        }
    }
}
